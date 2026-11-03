"""Chọn bộ ảnh chụp cho Google Play từ ảnh TftPreviewTests xuất ra.

Nguồn: .utmp/tft-screens/1920x1080/<vi|en>-<trạng thái>.png  (chạy TftPreviewTests mà có)
Đích:  Store/screenshots/<vi|en>/NN-<trạng thái>.png

Vì sao cần script chứ không chép tay: Play xếp ảnh theo đúng thứ tự tải lên, và hai
ngôn ngữ phải cùng một thứ tự thì trang mới nhất quán. Đánh số sẵn trong tên tệp.

KHÔNG chọn `menu` và `splash`: hai màn đó in tiêu đề game, mà ảnh trong .utmp được
chụp TRƯỚC khi đổi tên sang "PIXEL BEAST TACTICS" (2026-11-03) nên còn tên cũ
"ĐẤU TRƯỜNG CHIẾN THUẬT" – chính cái tên vi phạm nhãn hiệu phải tránh. Muốn dùng hai
màn đó thì chạy lại TftPreviewTests rồi thêm vào SHOTS.

Chạy: python Tools/Art/pick_store_screenshots.py [--check]
"""
import argparse
import os
import shutil
import sys

from PIL import Image

SRC = os.path.join('.utmp', 'tft-screens', '1920x1080')
DST = os.path.join('Store', 'screenshots')
LANGS = ('vi', 'en')

# Thứ tự là thứ tự hiện trên Play. Hai tấm đầu quan trọng nhất: phần lớn người xem
# chỉ lướt qua chúng. Chú thích để đè lên ảnh khi dựng bản có khung (chưa làm).
SHOTS = [
    ('combat',          'Rồi xem đội bạn tự đánh'),
    ('prep-mid',        'Mua, xếp đội, ghép trang bị'),
    ('drag-champion',   'Kéo thả để xếp đội hình'),
    ('bubble-champion', 'Xem chỉ số và kỹ năng từng tướng'),
    ('combat-details',  'Soi sát thương từng tướng sau trận'),
    ('result',          '8 người chơi, một người thắng'),
    ('banner-pve',      'Thắng vòng, nhận trang bị và vàng'),
    ('spectate',        'Xem bàn của đối thủ bất cứ lúc nào'),
]

# Giới hạn Play cho ảnh chụp điện thoại.
MIN_SIDE, MAX_SIDE, MAX_BYTES = 320, 3840, 8 * 1024 * 1024


def pick():
    for lang in LANGS:
        out = os.path.join(DST, lang)
        os.makedirs(out, exist_ok=True)
        for i, (state, _) in enumerate(SHOTS, 1):
            src = os.path.join(SRC, '%s-%s.png' % (lang, state))
            if not os.path.exists(src):
                print('  THIẾU %s – chạy lại TftPreviewTests' % src)
                continue
            shutil.copy2(src, os.path.join(out, '%02d-%s.png' % (i, state)))
        print('Đã ghi', out)


def check():
    ok = True
    for lang in LANGS:
        out = os.path.join(DST, lang)
        files = sorted(f for f in os.listdir(out)) if os.path.isdir(out) else []
        n = len(files)
        good = 4 <= n <= 8
        print(('  OK   ' if good else '  LỖI  ') + '%s: %d ảnh (Play cần 4–8)' % (lang, n))
        ok = ok and good
        for f in files:
            p = os.path.join(out, f)
            im = Image.open(p)
            w, h = im.size
            bad = []
            if min(w, h) < MIN_SIDE or max(w, h) > MAX_SIDE:
                bad.append('cỡ %dx%d ngoài khoảng %d–%d' % (w, h, MIN_SIDE, MAX_SIDE))
            if w <= h:
                bad.append('không phải ảnh ngang')
            if os.path.getsize(p) > MAX_BYTES:
                bad.append('nặng %.1f MB (hạn 8 MB)' % (os.path.getsize(p) / 1048576))
            if bad:
                print('  LỖI  %s/%s: %s' % (lang, f, '; '.join(bad)))
                ok = False
    return ok


if __name__ == '__main__':
    ap = argparse.ArgumentParser()
    ap.add_argument('--check', action='store_true', help='chỉ soát bộ đã chọn')
    args = ap.parse_args()
    if not args.check:
        pick()
    sys.exit(0 if check() else 1)
