"""Ảnh bìa Google Play (feature graphic) -> Store/feature_graphic.png.

1024 x 500, PNG không alpha (Play từ chối ảnh bìa có kênh trong suốt).
Brief: Docs/store/listing-vi.md mục 5.

Cách dựng, và vì sao:
  - Nền vẽ ở 256 x 125 rồi phóng NEAREST x4. Giữ pixel vuông, và dải chuyển màu
    thành từng bậc 4 px – đúng chất pixel art, không phải gradient mượt.
  - Tướng là sprite THẬT trong Assets/_Game/Art/Pixel/champions/ phóng NEAREST,
    không vẽ lại. Người xem ảnh bìa rồi cài game phải thấy đúng những con đó.
  - Tiêu đề dùng font bitmap 5x7 tự vẽ ở dưới (FONT), mỗi điểm font = TITLE_PX px.
    TITLE_PX = 13 cho chiều cao chữ hoa 91 px, thoả yêu cầu ">= 90 px" của brief
    (để khi Play thu ảnh còn 320 px ngang thì chữ vẫn cao ~28 px).
  - Dòng phụ tiếng Việt dùng Nunito-ExtraBold có sẵn trong Assets rồi NGƯỠNG hoá
    alpha. Font bitmap không có dấu tiếng Việt; ngưỡng hoá cho cạnh cứng nên chữ
    không bị mờ viền giữa nền pixel.

Chạy: python Tools/Art/gen_feature_graphic.py [--check]
"""
import argparse
import os
import sys

from PIL import Image, ImageDraw, ImageFilter, ImageFont

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

from pixelgen.core import hx  # noqa: E402

W, H = 1024, 500             # kích thước Play yêu cầu, cố định
BW, BH = W // 4, H // 4      # nền vẽ nhỏ rồi phóng x4
OUT = os.path.join('Store', 'feature_graphic.png')
CHAMP_DIR = os.path.join('Assets', '_Game', 'Art', 'Pixel', 'champions')
FONT_TTF = os.path.join('Assets', '_Game', 'Data', 'Resources', 'Fonts',
                        'Nunito-ExtraBold.ttf')

SKY_TOP = hx('11151c')       # đúng hai mã màu brief ghi
SKY_BOT = hx('1d2732')
HEX_IN = hx('18212b')        # lục giác chìm, chỉ hơn nền một bậc
GROUND = hx('222e3a')
GROUND_HI = hx('2d3b49')
GROUND_LO = hx('161e27')
GOLD = hx('e0b341')
GOLD_HI = hx('ffe08a')
INK = hx('07090d')           # viền tối quanh chữ
GLOW = hx('30405220')

TITLE = ['PIXEL', 'BEAST', 'TACTICS']
TAGLINE = 'Chọn AI. Xếp đội. Xem nó đánh.'
TITLE_PX = 13                # 1 điểm font = 13 px  ->  chữ hoa cao 7*13 = 91 px
TITLE_X, TITLE_Y = 36, 60
LINE_GAP = 26

# Ba tướng mặt tiền. Tên game là "Beast" nên chọn đúng ba con thú, không chọn
# hiệp sĩ người: ảnh bìa phải nói ngay game có gì.
CAST = [
    ('panther', 3, 0),        # (tên sprite, hệ số phóng, nâng lên bao nhiêu px)
    ('werewolf', 3, 22),      # con giữa nâng cao hơn – làm trọng tâm
    ('lion_king', 3, 0),
]
# Hệ số phóng để nguyên số chẵn: NEAREST với số lẻ làm pixel to nhỏ không đều.
CAST_CX = [628, 772, 892]     # tâm ngang từng con
GROUND_Y = 430                # chân tướng đứng trên đường này

# Font bitmap 5x7, chữ hoa. Mỗi chuỗi là một hàng, '1' = có điểm.
FONT = {
    'A': ['01110', '10001', '10001', '11111', '10001', '10001', '10001'],
    'B': ['11110', '10001', '10001', '11110', '10001', '10001', '11110'],
    'C': ['01110', '10001', '10000', '10000', '10000', '10001', '01110'],
    'D': ['11110', '10001', '10001', '10001', '10001', '10001', '11110'],
    'E': ['11111', '10000', '10000', '11110', '10000', '10000', '11111'],
    'F': ['11111', '10000', '10000', '11110', '10000', '10000', '10000'],
    'G': ['01110', '10001', '10000', '10111', '10001', '10001', '01111'],
    'H': ['10001', '10001', '10001', '11111', '10001', '10001', '10001'],
    'I': ['11111', '00100', '00100', '00100', '00100', '00100', '11111'],
    'J': ['00111', '00010', '00010', '00010', '00010', '10010', '01100'],
    'K': ['10001', '10010', '10100', '11000', '10100', '10010', '10001'],
    'L': ['10000', '10000', '10000', '10000', '10000', '10000', '11111'],
    'M': ['10001', '11011', '10101', '10101', '10001', '10001', '10001'],
    'N': ['10001', '11001', '10101', '10011', '10001', '10001', '10001'],
    'O': ['01110', '10001', '10001', '10001', '10001', '10001', '01110'],
    'P': ['11110', '10001', '10001', '11110', '10000', '10000', '10000'],
    'Q': ['01110', '10001', '10001', '10001', '10101', '10010', '01101'],
    'R': ['11110', '10001', '10001', '11110', '10100', '10010', '10001'],
    'S': ['01111', '10000', '10000', '01110', '00001', '00001', '11110'],
    'T': ['11111', '00100', '00100', '00100', '00100', '00100', '00100'],
    'U': ['10001', '10001', '10001', '10001', '10001', '10001', '01110'],
    'V': ['10001', '10001', '10001', '10001', '10001', '01010', '00100'],
    'W': ['10001', '10001', '10001', '10101', '10101', '11011', '10001'],
    'X': ['10001', '10001', '01010', '00100', '01010', '10001', '10001'],
    'Y': ['10001', '10001', '01010', '00100', '00100', '00100', '00100'],
    'Z': ['11111', '00001', '00010', '00100', '01000', '10000', '11111'],
    ' ': ['00000'] * 7,
}


def _lerp(a, b, t):
    return tuple(round(a[i] + (b[i] - a[i]) * t) for i in range(3))


def _background():
    """Nền ở cỡ nhỏ: trời chuyển màu, lục giác chìm, sàn đá, ánh sáng bên phải."""
    img = Image.new('RGB', (BW, BH), SKY_TOP[:3])
    d = ImageDraw.Draw(img)
    gy = GROUND_Y // 4
    for y in range(BH):
        t = min(1.0, y / max(1, gy))
        d.line([(0, y), (BW, y)], fill=_lerp(SKY_TOP[:3], SKY_BOT[:3], t))

    # Lục giác chìm dưới nền: chỉ vẽ viền, không tô đặc, để không tranh chấp với tướng.
    hw, hh = 14, 16
    for row in range(-1, BH // (hh * 3 // 4) + 2):
        for col in range(-1, BW // hw + 2):
            ox = col * hw + (hw // 2 if row % 2 else 0)
            oy = row * (hh * 3 // 4)
            pts = [(ox + hw // 2, oy), (ox + hw, oy + hh // 4),
                   (ox + hw, oy + hh * 3 // 4), (ox + hw // 2, oy + hh),
                   (ox, oy + hh * 3 // 4), (ox, oy + hh // 4)]
            d.polygon(pts, outline=HEX_IN[:3])

    # Sàn đá: một dải phẳng, viền sáng trên và tối dưới cho ra khối.
    d.rectangle([0, gy, BW, BH], fill=GROUND[:3])
    d.line([(0, gy), (BW, gy)], fill=GROUND_HI[:3])
    d.line([(0, gy + 1), (BW, gy + 1)], fill=GROUND_HI[:3])
    d.line([(0, BH - 1), (BW, BH - 1)], fill=GROUND_LO[:3])
    for x in range(0, BW, 13):      # mạch vữa, thưa thôi
        d.line([(x, gy + 3), (x, BH)], fill=GROUND_LO[:3])

    img = img.resize((W, H), Image.NEAREST)

    # Quầng sáng mé phải – vùng Play hay cắt, brief yêu cầu để trống chỉ có ánh sáng.
    glow = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    for i in range(26):
        a = 5 + i // 3
        gd.ellipse([W - 150 - i * 11, 120 - i * 7, W + 60 + i * 5, 430 + i * 7],
                   fill=(70, 95, 130, a))
    return Image.alpha_composite(img.convert('RGBA'), glow).convert('RGB')


def _glyph_cells(text):
    """Trả về các ô (cx, cy) có điểm, toạ độ tính theo ô font, gốc trái-trên."""
    cells, pen = set(), 0
    for ch in text:
        rows = FONT.get(ch.upper())
        if rows is None:
            raise KeyError('Font bitmap 5x7 không có ký tự %r' % ch)
        for cy, row in enumerate(rows):
            for cx, bit in enumerate(row):
                if bit == '1':
                    cells.add((pen + cx, cy))
        pen += 6                      # 5 ô chữ + 1 ô cách
    return cells, pen - 1


def _draw_title(img):
    d = ImageDraw.Draw(img)
    y = TITLE_Y
    widest = 0
    for line in TITLE:
        cells, cols = _glyph_cells(line)
        widest = max(widest, cols * TITLE_PX)
        # Viền tối trước: nở ô ra 8 phía rồi tô, nên viền luôn dày đúng 1 ô font.
        halo = {(cx + dx, cy + dy) for (cx, cy) in cells
                for dx in (-1, 0, 1) for dy in (-1, 0, 1)} - cells
        for cx, cy in halo:
            x0, y0 = TITLE_X + cx * TITLE_PX, y + cy * TITLE_PX
            d.rectangle([x0, y0, x0 + TITLE_PX - 1, y0 + TITLE_PX - 1], fill=INK[:3])
        for cx, cy in cells:
            x0, y0 = TITLE_X + cx * TITLE_PX, y + cy * TITLE_PX
            # Hàng trên cùng của mỗi chữ sáng hơn: giả ánh sáng rọi từ trên.
            c = GOLD_HI[:3] if cy <= 1 else GOLD[:3]
            d.rectangle([x0, y0, x0 + TITLE_PX - 1, y0 + TITLE_PX - 1], fill=c)
        y += 7 * TITLE_PX + LINE_GAP
    return y, widest


def _draw_tagline(img, y):
    """Dòng phụ: dựng riêng ở ảnh alpha rồi ngưỡng hoá, để cạnh chữ cứng như pixel."""
    if not os.path.exists(FONT_TTF):
        print('  (bỏ dòng phụ: không thấy %s)' % FONT_TTF)
        return
    font = ImageFont.truetype(FONT_TTF, 38)
    mask = Image.new('L', (W, 90), 0)
    ImageDraw.Draw(mask).text((TITLE_X + 4, 8), TAGLINE, font=font, fill=255)
    mask = mask.point(lambda v: 255 if v >= 128 else 0)     # cạnh cứng, không khử răng cưa
    halo = mask.filter(ImageFilter.MaxFilter(5))      # viền tối quanh dòng phụ
    img.paste(Image.new('RGB', mask.size, INK[:3]), (0, y), halo)
    img.paste(Image.new('RGB', mask.size, GOLD_HI[:3]), (0, y), mask)


def _draw_cast(img):
    for (name, scale, lift), cx in zip(CAST, CAST_CX):
        path = os.path.join(CHAMP_DIR, name + '.png')
        sprite = Image.open(path).convert('RGBA')
        sprite = sprite.crop(sprite.getbbox())              # bỏ viền trong suốt
        sw, sh = sprite.size[0] * scale, sprite.size[1] * scale
        sprite = sprite.resize((sw, sh), Image.NEAREST)
        x, y = cx - sw // 2, GROUND_Y - lift - sh

        # Bóng đổ hình bầu dục dưới chân, nếu không tướng như đang bay.
        sd = ImageDraw.Draw(img, 'RGBA')
        sd.ellipse([cx - sw // 3, GROUND_Y - lift - 14, cx + sw // 3, GROUND_Y - lift + 14],
                   fill=(0, 0, 0, 110))

        # Viền tối quanh tướng: dán bản bóng lệch 4 phía trước khi dán bản thật.
        silhouette = Image.new('RGBA', sprite.size, INK[:3] + (255,))
        alpha = sprite.getchannel('A').point(lambda v: 255 if v >= 128 else 0)
        for dx, dy in ((-4, 0), (4, 0), (0, -4), (0, 4), (-3, -3), (3, -3), (-3, 3), (3, 3)):
            img.paste(silhouette, (x + dx, y + dy), alpha)
        img.paste(sprite, (x, y), sprite)


def build():
    img = _background()
    # Tướng vẽ TRƯỚC chữ: chữ "TACTICS" dài tới x~570 còn con trái bắt đầu ~556, nên
    # chúng chồng nhau một dải hẹp. Để chữ nằm trên thì phần chồng đọc như lớp sau,
    # còn vẽ ngược lại thì mất hẳn chữ S cuối.
    _draw_cast(img)
    y, _ = _draw_title(img)
    _draw_tagline(img, y - LINE_GAP + 10)
    return img


def check(path):
    """Soát đúng các điều kiện Play từ chối ảnh bìa, và điều kiện đọc được của brief."""
    im = Image.open(path)
    ok = True

    def say(good, msg):
        nonlocal ok
        print(('  OK   ' if good else '  LỖI  ') + msg)
        ok = ok and good

    say(im.size == (W, H), 'kích thước %s (cần %dx%d)' % (im.size, W, H))
    say(im.mode == 'RGB', 'chế độ màu %s (Play từ chối ảnh có alpha)' % im.mode)
    say(os.path.getsize(path) <= 15 * 1024 * 1024,
        'nặng %.0f KB (hạn 15 MB)' % (os.path.getsize(path) / 1024))
    say(7 * TITLE_PX >= 90, 'chữ hoa tiêu đề cao %d px (brief cần >= 90)' % (7 * TITLE_PX))

    # Thu còn 320 px ngang – đúng cỡ Play hay hiển thị – rồi đo tương phản vùng chữ.
    small = im.resize((320, 156), Image.LANCZOS).convert('L')
    box = small.crop((int(TITLE_X * 320 / W), int(TITLE_Y * 320 / W),
                      int(560 * 320 / W), int((TITLE_Y + 300) * 320 / W)))
    lo, hi = box.getextrema()
    say(hi - lo >= 110, 'tương phản vùng tiêu đề khi thu còn 320 px: %d (cần >= 110)' % (hi - lo))
    return ok


if __name__ == '__main__':
    ap = argparse.ArgumentParser()
    ap.add_argument('--check', action='store_true', help='chỉ soát tệp đã có, không vẽ lại')
    args = ap.parse_args()
    if not args.check:
        os.makedirs(os.path.dirname(OUT), exist_ok=True)
        build().save(OUT)
        print('Đã ghi', OUT)
    print('Soát', OUT)
    sys.exit(0 if check(OUT) else 1)
