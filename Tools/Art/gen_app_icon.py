"""Icon ứng dụng (nhóm L) -> Store/app_icon.png.

Vẽ ở 128x128 rồi phóng NEAREST x4 = 512x512, đúng cách ART_PROMPTS_PIXEL.md mục L ghi,
để giữ pixel vuông sắc nét. Brief: Docs/store/listing-vi.md mục 6.
  - nền tràn khung, ĐỤC hoàn toàn (Play/Android tự bo góc, không tự bo ở đây)
  - một chủ thể duy nhất nhìn chính diện, chiếm ~70% khung
  - viền tối quanh chủ thể 2-3 px @128 (= 8-12 px @512)
  - KHÔNG chữ; phải nhận ra được khi thu còn 48x48

Chạy: python Tools/Art/gen_app_icon.py [--check]
"""
import argparse
import os
import sys

from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

from pixelgen.core import (Canvas, E, dark, ell, hx, light, mix, poly, rect,  # noqa: E402
                           rrect, shift)
from pixelgen.ui import hex_mask  # noqa: E402

S = 128                      # cạnh khi vẽ
SCALE = 4                    # 128 * 4 = 512
OUT = os.path.join('Store', 'app_icon.png')

BG_DEEP = hx('14301f')       # xanh rêu đậm – nền lục giác
BG_TILE = hx('1d4028')
BG_EDGE = hx('0d1f14')
PLUME = hx('3f7fd0')
PLUME_HI = hx('7fb4f0')
STEEL = hx('c2ccda')
STEEL_HI = hx('f2f6fb')
STEEL_LO = hx('6f7c8e')
GOLD = hx('e0b341')
GOLD_HI = hx('ffe08a')
GOLD_LO = hx('8a6420')
SHIELD = hx('2f6fb8')
SHIELD_HI = hx('5fa0e0')
INK = hx('0a1410')


def _hex_badge(cv):
    """Nền tràn khung: huy hiệu lục giác vàng đặc trên nền navy (brief mục 6).

    Lục giác đặc đọc được ở 48 px tốt hơn hẳn sàn lát nhiều ô, và nền vàng làm viền
    tối quanh chủ thể nổi rõ – nền xanh rêu tối thì viền tối chìm mất.
    """
    cv.flat(rect(0, 0, S - 1, S - 1), BG_DEEP)
    # vài ô lục giác mờ cho đỡ phẳng, vẫn giữ nền tối
    w, h = 30, 36
    for row in range(-1, S // int(h * 0.75) + 2):
        for col in range(-1, S // w + 2):
            ox, oy = col * w + (w // 2 if row % 2 else 0), row * int(h * 0.75)
            for x, y in hex_mask(w, h, 1) - hex_mask(w, h, 2):
                px, py = ox + x, oy + y
                if 0 <= px < S and 0 <= py < S:
                    cv.put(px, py, BG_TILE)
    # huy hiệu lục giác vàng, đỉnh nhọn, chiếm gần trọn khung
    bw, bh = 116, 126
    ox, oy = (S - bw) // 2, (S - bh) // 2
    for x, y in hex_mask(bw, bh, 0):
        cv.put(ox + x, oy + y, GOLD)
    for x, y in hex_mask(bw, bh, 0) - hex_mask(bw, bh, 4):
        cv.put(ox + x, oy + y, GOLD_HI if (x - bw / 2) + (y - bh / 2) < 0 else GOLD_LO)
    for x, y in hex_mask(bw, bh, 6) - hex_mask(bw, bh, 8):
        cv.put(ox + x, oy + y, mix(GOLD, GOLD_LO, 0.5))


def _helmet(cv):
    """Mũ giáp hiệp sĩ nhìn chính diện – khối lớn, khe mắt chữ T."""
    cx = S // 2
    dome = ell(cx, 56, 27, 25) | rect(cx - 27, 56, cx + 26, 80)
    cv.flat(dome, STEEL)
    # chóp sáng trên-trái
    for x, y in dome:
        if (x - cx) + (y - 56) * 0.9 < -16:
            cv.put(x, y, STEEL_HI)
        elif (x - cx) + (y - 56) * 0.9 > 20:
            cv.put(x, y, STEEL_LO)
    # khe mắt chữ T
    cv.flat(rect(cx - 19, 54, cx + 18, 63), INK)
    cv.flat(rect(cx - 5, 63, cx + 4, 78), INK)
    cv.flat(rect(cx - 17, 56, cx + 16, 58), hx('2b6ea8'))
    # nẹp vàng ngang trán
    cv.flat(rect(cx - 27, 45, cx + 26, 50), GOLD)
    cv.flat(rect(cx - 27, 45, cx + 26, 46), GOLD_HI)
    cv.flat(rect(cx - 27, 49, cx + 26, 50), GOLD_LO)
    # chùm lông mũ
    plume = ell(cx, 22, 11, 16) | poly([(cx - 4, 30), (cx + 3, 30), (cx + 1, 44), (cx - 2, 44)])
    cv.flat(plume, PLUME)
    cv.flat(ell(cx - 4, 17, 5, 8), PLUME_HI)


def _shield(cv):
    """Khiên tròn viền vàng, đặt chếch trước ngực."""
    cx, cy, r = S // 2 + 22, 100, 21
    cv.flat(ell(cx, cy, r, r), GOLD)
    cv.flat(ell(cx, cy, r - 4, r - 4), SHIELD)
    cv.flat(ell(cx - 5, cy - 6, 7, 6), SHIELD_HI)
    cv.flat(ell(cx, cy, 6, 6), GOLD)
    cv.flat(ell(cx - 1, cy - 2, 3, 2), GOLD_HI)
    for x, y in ell(cx, cy, r, r) - ell(cx, cy, r - 2, r - 2):
        if (x - cx) + (y - cy) < -6:
            cv.put(x, y, GOLD_HI)


def _pauldrons(cv):
    cx = S // 2
    # Giữ bờ vai trong lòng huy hiệu lục giác: tràn ra nền navy trông như lỗi dựng hình.
    body = poly([(cx - 33, S), (cx - 29, 88), (cx + 28, 88), (cx + 32, S)])
    cv.flat(body, STEEL_LO)
    cv.flat(ell(cx - 29, 92, 13, 10), STEEL)
    cv.flat(ell(cx + 28, 92, 13, 10), STEEL)
    cv.flat(ell(cx - 30, 90, 5, 3), mix(STEEL_HI, STEEL, 0.55))
    cv.flat(rect(cx - 33, 86, cx + 32, 88), GOLD_LO)


def _ink_outline(cv, subject_keys):
    """Viền tối quanh chủ thể (2 px @128 = 8 px @512) để nổi trên mọi nền máy."""
    for _ in range(2):
        add = []
        for (x, y) in list(subject_keys):
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                n = (x + dx, y + dy)
                if n not in subject_keys and 0 <= n[0] < S and 0 <= n[1] < S:
                    add.append(n)
        for q in add:
            cv.put(*q, INK)
            subject_keys.add(q)


def build():
    bg = Canvas(S, S)
    _hex_badge(bg)

    fg = Canvas(S, S)
    _pauldrons(fg)
    _helmet(fg)
    _shield(fg)
    _ink_outline(fg, set(fg.p))

    bg.paste(fg)
    return bg.image()


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--check', action='store_true', help='chỉ in số đo, không ghi file')
    ap.add_argument('--out', default=OUT)
    args = ap.parse_args()

    small = build()
    big = small.resize((S * SCALE, S * SCALE), Image.NEAREST).convert('RGB')  # đục hoàn toàn

    opaque = small.split()[-1].getextrema() == (255, 255)
    print('vẽ %dx%d -> xuất %dx%d, nền đục: %s' % (S, S, big.width, big.height, 'có' if opaque else 'KHÔNG'))
    if not opaque:
        raise SystemExit('nền phải đục hoàn toàn (brief mục 6) – còn pixel trong suốt')

    if args.check:
        return
    os.makedirs(os.path.dirname(args.out), exist_ok=True)
    big.save(args.out)
    print('đã ghi', args.out)


if __name__ == '__main__':
    main()
