"""Khung UI 9-slice, ô bàn cờ, nền 960x540 và avatar 32x32."""
import random
from PIL import Image, ImageDraw
from .core import *
from .characters import humanoid, STEEL, IRON, DIRON, GOLD, BRONZE, WOOD, WOOD_DK, BONE, GHOST, LEATHER, CLOTH_W

PANEL_IN = hx('232a45')
GOLD_DK = hx('b5752a')


def frame(w, h, layers, fill, corner=2):
    """layers: danh sách màu từ ngoài vào trong (mỗi màu 1 px); góc vát `corner` px."""
    cv = Canvas(w, h)
    def inset(i):
        return rrect(i, i, w - 1 - i, h - 1 - i, max(0, corner - i))
    for i, c in enumerate(layers):
        cv.flat(inset(i), c)
    if fill is not None:
        cv.flat(inset(len(layers)), fill)
    else:
        cv.erase(inset(len(layers)))
    return cv


def bevel(cv, x0, y0, x1, y1, hi, lo):
    cv.flat(rect(x0, y0, x1, y0) | rect(x0, y0, x0, y1), hi)
    cv.flat(rect(x0, y1, x1, y1) | rect(x1, y0, x1, y1), lo)


def rivets(cv, pts, c=GOLD):
    for x, y in pts:
        cv.put(x, y, c)
        cv.put(x + 1, y, light(c, 0.4))
        cv.put(x, y + 1, dark(c, 0.3))
        cv.put(x + 1, y + 1, dark(c, 0.15))


def _corner_ornament(cv, w, h):
    """Giá góc vàng + ngọc xanh ở 4 góc. Toàn bộ nằm trong 12 px mép (= spriteBorder 24 ở mật độ 2), nên 9-slice
    kéo khung to nhỏ thế nào ornament vẫn nguyên: hai nhánh L dài 10 px bám cạnh, ngọc 3x3 ở đỉnh góc."""
    bright, mid, deep = E['yellow'], GOLD, hx('8a5220')
    gem, gem_hi, gem_lo = hx('3a86d8'), hx('9fd4ff'), hx('1c4a8c')
    for sx, sy in ((0, 0), (1, 0), (0, 1), (1, 1)):
        def X(x): return x if sx == 0 else w - 1 - x
        def Y(y): return y if sy == 0 else h - 1 - y
        # nhánh L: dải sáng 2 px dày + bóng 1 px (bám cạnh trong của viền vàng)
        for i in range(2, 11):
            cv.put(X(i), Y(2), bright); cv.put(X(i), Y(3), mid)
            cv.put(X(2), Y(i), bright); cv.put(X(3), Y(i), mid)
        for i in range(4, 11):
            cv.put(X(i), Y(4), deep); cv.put(X(4), Y(i), deep)
        # ngọc: khối 3x3 viền tối, lõi xanh, điểm sáng
        for dx in range(2, 7):
            for dy in range(2, 7):
                if abs(dx - 4) + abs(dy - 4) <= 3:
                    cv.put(X(dx), Y(dy), E['navy'])
        for dx in range(3, 6):
            for dy in range(3, 6):
                cv.put(X(dx), Y(dy), gem)
        cv.put(X(3), Y(3), gem_hi); cv.put(X(5), Y(5), gem_lo)


def ui_panel():
    cv = frame(48, 48, [E['navy'], GOLD, GOLD_DK, WOOD_DK, E['navy']], PANEL_IN, 3)
    bevel(cv, 5, 5, 42, 42, hx('2f3858'), hx('1b2036'))
    bevel(cv, 1, 1, 46, 46, E['yellow'], hx('8a5220'))
    # Vạch dát vàng mảnh bên trong khung (dưới bevel xanh): cho cảm giác viền kép như khung tranh.
    inlay = hx('6e5a3a')
    cv.flat(rect(7, 7, 40, 7) | rect(7, 40, 40, 40) | rect(7, 7, 7, 40) | rect(40, 7, 40, 40), inlay)
    _corner_ornament(cv, 48, 48)
    return cv


def ui_panel_lite():
    """Panel nhẹ cho ô con (hàng người chơi, thẻ cẩm nang, bảng nhỏ): khung vàng-gỗ như ui_panel nhưng KHÔNG có giá
    góc/ngọc – lặp 8 hàng ngọc trong một danh sách thì rối mắt, ornament chỉ dành cho khung lớn."""
    cv = frame(48, 48, [E['navy'], GOLD, GOLD_DK, WOOD_DK, E['navy']], PANEL_IN, 3)
    bevel(cv, 5, 5, 42, 42, hx('2f3858'), hx('1b2036'))
    bevel(cv, 1, 1, 46, 46, E['yellow'], hx('8a5220'))
    rivets(cv, [(3, 3), (43, 3), (3, 43), (43, 43)], E['grey_lt'])
    return cv


def ui_frame():
    # Khung vàng-gỗ rỗng ruột, đặt chồng lên panel giấy (ParchmentPanel).
    cv = ui_panel()
    cv.erase(rrect(6, 6, 41, 41, 0))
    return cv


def ui_button():
    cv = frame(48, 24, [E['navy'], GOLD, GOLD_DK], WOOD, 2)
    cv.flat(rect(3, 3, 44, 4), light(WOOD, 0.3))
    cv.flat(rect(3, 18, 44, 20), WOOD_DK)
    for x in (16, 32):
        cv.flat(rect(x, 6, x, 16), dark(WOOD, 0.25))
    bevel(cv, 1, 1, 46, 22, E['yellow'], hx('8a5220'))
    return cv


def ui_button_plain():
    """Nút trung tính để tô màu bằng code (Image.color nhân vào) – dạng khối nổi kiểu game pixel.

    Bản cũ chỉ có một dải sáng 2 px trên nền xám phẳng nên khi nhân màu xám-xanh ra một tấm phẳng, trông như
    nút mặc định. Nay: viền tối 1 px, mặt sáng có dải bóng 2 px ở trên + mép trái, mặt hơi tối dần xuống
    dưới, và một gờ dày 3 px ở đáy (mặt bên của khối) – nhìn ra nút bấm được. Mọi chi tiết nằm trong vùng
    9-slice (trái/phải 6 px, trên/dưới 5 px) nên kéo dãn không làm nhoè.
    """
    cv = frame(24, 16, [hx('15151f')], hx('dcdcdc'), 2)
    cv.flat(rect(2, 1, 21, 1), E['white'])                       # bóng sáng trên
    cv.flat(rect(2, 2, 21, 2), hx('f4f4f4'))
    cv.flat(rect(1, 2, 1, 10), hx('f0f0f0'))                     # mép trái sáng
    cv.flat(rect(2, 8, 21, 10), hx('cecece'))                    # mặt tối dần xuống dưới
    cv.flat(rect(22, 2, 22, 10), hx('b4b4b4'))                   # mép phải tối
    cv.flat(rect(1, 11, 22, 11), hx('5c5c5c'))                   # đường gãy giữa mặt và gờ
    cv.flat(rect(1, 12, 22, 14) & rrect(1, 1, 22, 14, 1), hx('8e8e8e'))  # gờ dưới (mặt bên khối)
    cv.flat(rect(2, 14, 21, 14), hx('747474'))
    return cv


def ui_surface():
    cv = frame(16, 16, [hx('ffffff', 255)], hx('f2f2f2'), 2)
    cv.flat(rect(2, 1, 13, 1), E['white'])
    cv.flat(rect(1, 14, 14, 14) & rrect(0, 0, 15, 15, 2), hx('c4c4c4'))
    cv.flat(rect(14, 2, 14, 13), hx('d6d6d6'))
    return cv


def ui_card_frame():
    """Khung thẻ cửa hàng, tô theo bậc giá bằng Image.color (nên vẽ bằng xám/trắng).

    Bản cũ là 4 vành phẳng mảnh + một vạch trắng giữa cạnh trên (bị kéo dãn theo 9-slice). Nay: viền kim loại
    dày 3 px có sáng trên-trái / tối dưới-phải, rãnh tối, mép trong sáng, và đinh kim cương ở 4 góc. Mọi chi tiết
    nằm trong 8 px mép (= spriteBorder 16 ở mật độ 2) nên kéo dãn không méo; lòng rỗng (code lót nền).
    """
    w, h = 48, 64
    cv = frame(w, h, [hx('15151f'), hx('f4f4f4'), hx('d4d4d4'), hx('a8a8a8'), hx('15151f'), hx('cfcfcf')], None, 3)
    # Kim loại 3 px (vành 1..3): cạnh trên + trái sáng, cạnh dưới + phải tối – như khối nổi.
    for i, (hi, lo) in enumerate(((E['white'], hx('8a8a8a')), (hx('ececec'), hx('9c9c9c')), (hx('dadada'), hx('b0b0b0')))):
        r = i + 1
        top, bottom = rect(r + 2, r, w - 1 - r - 2, r), rect(r + 2, h - 1 - r, w - 1 - r - 2, h - 1 - r)
        left, right = rect(r, r + 2, r, h - 1 - r - 2), rect(w - 1 - r, r + 2, w - 1 - r, h - 1 - r - 2)
        cv.flat(top | left, hi)
        cv.flat(bottom | right, lo)
    # Đinh kim cương ở góc: viền tối, lòng trắng, chấm bóng.
    for cx, cy in ((4, 4), (w - 5, 4), (4, h - 5), (w - 5, h - 5)):
        stud = poly([(cx, cy - 3), (cx + 3, cy), (cx, cy + 3), (cx - 3, cy)])
        cv.flat(stud, hx('15151f'))
        cv.flat(poly([(cx, cy - 2), (cx + 2, cy), (cx, cy + 2), (cx - 2, cy)]), E['white'])
        cv.put(cx, cy + 1, hx('9c9c9c'))
        cv.put(cx + 1, cy, hx('b8b8b8'))
    return cv


def ui_item_slot():
    cv = frame(32, 32, [E['navy'], BRONZE, dark(BRONZE, 0.4)], hx('1d1f30'), 2)
    bevel(cv, 3, 3, 28, 28, hx('141522'), hx('2c2f45'))
    rivets(cv, [(1, 1), (29, 1), (1, 29), (29, 29)], GOLD)
    return cv


def hex_mask(w, h, inset=0):
    t = h / 4.0
    pts = [(w / 2 - 0.5, inset), (w - 1 - inset, t + inset * 0.5), (w - 1 - inset, h - 1 - t - inset * 0.5),
           (w / 2 - 0.5, h - 1 - inset), (inset, h - 1 - t - inset * 0.5), (inset, t + inset * 0.5)]
    return poly(pts)


def ui_trait_badge():
    cv = Canvas(32, 32)
    cv.flat(hex_mask(32, 32), E['navy'])
    cv.flat(hex_mask(32, 32, 1), hx('8c8c94'))
    cv.paint(hex_mask(32, 32, 3), hx('d8d8dc'), hi=E['white'], lo=hx('a8a8b0'), rim=False)
    return cv


def ui_banner():
    cv = Canvas(96, 32)
    body = rect(10, 4, 85, 25)
    tails = poly([(0, 8), (12, 8), (12, 29), (0, 29), (5, 18)]) | poly([(95, 8), (83, 8), (83, 29), (95, 29), (90, 18)])
    cv.flat(tails, hx('a0a0a0'))
    cv.flat(body, hx('f4f4f4'))
    cv.flat(rect(10, 4, 85, 5), E['white'])
    cv.flat(rect(10, 23, 85, 25), hx('c8c8c8'))
    cv.outline()
    return cv


def ui_bar():
    # Thanh máu/EXP: rãnh tối viền đậm, 9-slice 3px.
    return frame(12, 8, [E['navy']], hx('3a3a3a'), 1)


# ---------------- bàn cờ ----------------

# Phải là 0: hex lấp kín canvas 48x56 thì mới khít lưới. Lưới cần ô cao 4/3 bước hàng
# (ROW_SPACING 0.875 đơn vị = 56 px art), nên mỗi px thụt vào theo trục y phá vỡ độ khít
# gấp 4/3 lần và lưới 7x8 hiện ra các lỗ hình thoi (trông như vảy cá). Tách ô bằng viền
# 1 px sáng/tối của chính ô, không bằng khoảng hở.
TILE_GAP = 0


def hex_tile(fill, rim_hi, rim_lo, alpha=64, base_alpha=None):
    """Ô rời kiểu auto-battler: lòng mờ đục vừa phải, viền sáng trên-trái / tối dưới-phải.

    Cố ý KHÔNG vẽ bóng đổ ra ngoài `outer`: hàng trên và hàng dưới xen kẽ nửa ô nên
    bóng tràn sẽ nằm đè lên ô bên cạnh, cả lưới trông như vảy cá thay vì tổ ong.
    Bóng tiếp đất vẽ hẳn bên trong lòng ô ở cạnh dưới.
    """
    w, h, g = 48, 56, TILE_GAP
    cv = Canvas(w, h)
    outer = hex_mask(w, h, g)
    inner = hex_mask(w, h, g + 1)
    cv.flat(inner, (*fill[:3], alpha))
    # Bóng đáy NẰM TRONG lòng ô (không tràn ra ngoài – xem docstring): 1/4 dưới của ô đậm hơn một nấc, cho cảm
    # giác viên đá hơi nổi lên thay vì một mảng màu bệt. Chỉ đổi độ đục, không thêm vành, nên không ra vảy cá.
    if base_alpha is not None:
        for x, y in inner:
            if y >= h * 0.72:
                cv.put(x, y, (*dark(fill, 0.18)[:3], base_alpha))
    # Viền 1 px: sáng ở nửa trên-trái, đậm ở nửa dưới-phải. Chỉ một vành, cố ý không
    # vát nhiều lớp – thêm vành đồng tâm thì 7x8 ô cạnh nhau đọc thành vảy cá.
    cx, cy = w / 2, h / 2
    for x, y in outer - inner:
        lit = (x - cx) + (y - cy) * 0.8 < 0
        cv.put(x, y, (*rim_hi[:3], 235) if lit else (*rim_lo[:3], 215))
    return cv


def hex_highlight():
    """Ô đang nhắm: lòng sáng mờ + viền trắng 1 px, nhiều ô sáng cạnh nhau vẫn tách bạch."""
    cv = Canvas(48, 56)
    g = TILE_GAP
    cv.flat(hex_mask(48, 56, g + 1), (*E['white'][:3], 64))
    cv.flat(hex_mask(48, 56, g) - hex_mask(48, 56, g + 1), (*E['white'][:3], 255))
    return cv


def bench_slot():
    # Cùng chất liệu với hex_tile nửa mình (cát ấm, viền nâu – gen_board) để hàng chờ liền một bộ với sân.
    cv = Canvas(48, 48)
    fill, hi, lo = hx('e2c27e'), hx('fff0c4'), hx('5a3e2c')
    cv.flat(rrect(4, 6, 43, 45, 3) - rrect(4, 4, 43, 43, 3), (10, 8, 20, 110))
    cv.flat(rrect(4, 4, 43, 43, 3) - rrect(5, 5, 42, 42, 2), (*lo[:3], 225))
    for x, y in rrect(5, 5, 42, 42, 2) - rrect(6, 6, 41, 41, 1):
        cv.put(x, y, (*hi[:3], 240) if x + y < 47 else (*mix(hi, lo, 0.45)[:3], 210))
    cv.flat(rrect(6, 6, 41, 41, 1), (*fill[:3], 96))
    cv.flat(rrect(6, 6, 41, 41, 1) - rrect(8, 8, 39, 39, 1), (*fill[:3], 128))
    cv.flat(rect(7, 32, 40, 40) & rrect(6, 6, 41, 41, 1), (*dark(fill, 0.18)[:3], 140))   # bóng đáy như ô lục giác
    return cv


# ---------------- nền (PIL, 960x540) ----------------

def _bands(d, w, h, stops):
    for y in range(h):
        t = y / (h - 1)
        for i in range(len(stops) - 1):
            if stops[i][0] <= t <= stops[i + 1][0]:
                a, b = stops[i], stops[i + 1]
                k = (t - a[0]) / (b[0] - a[0] + 1e-9)
                k = round(k * 5) / 5  # dải màu bậc thang kiểu pixel, không gradient mượt
                d.line([(0, y), (w, y)], fill=mix(a[1], b[1], k))
                break


def _tree(d, x, y, s, leaf=E['green_dkr'], trunk=WOOD_DK):
    d.rectangle([x - 2 * s, y - 8 * s, x + 2 * s, y], fill=trunk)
    for dx, dy, r in ((0, -18, 10), (-7, -12, 8), (7, -12, 8), (0, -26, 7)):
        d.ellipse([x + (dx - r) * s, y + (dy - r) * s, x + (dx + r) * s, y + (dy + r) * s], fill=leaf, outline=E['navy'])
    d.ellipse([x - 5 * s, y - 28 * s, x - 1 * s, y - 24 * s], fill=light(leaf, 0.2))


def _torch(d, x, y):
    d.rectangle([x - 2, y - 22, x + 2, y], fill=WOOD_DK, outline=E['navy'])
    d.ellipse([x - 6, y - 34, x + 6, y - 20], fill=E['orange'])
    d.ellipse([x - 3, y - 30, x + 3, y - 22], fill=E['yellow'])


def _ruin(d, x, y, w, h):
    d.rectangle([x, y - h, x + w, y], fill=hx('5d6178'), outline=E['navy'])
    for yy in range(y - h + 8, y, 10):
        d.line([(x + 1, yy), (x + w - 1, yy)], fill=hx('474a5e'))
    d.rectangle([x, y - h, x + w, y - h + 3], fill=hx('7a7f96'))
    for xx in range(x + 2, x + w - 3, 9):
        d.rectangle([xx, y - h - 6, xx + 5, y - h], fill=hx('5d6178'), outline=E['navy'])


def _banner(d, x, y, col):
    d.line([(x, y), (x, y - 70)], fill=WOOD_DK, width=3)
    d.polygon([(x + 2, y - 68), (x + 26, y - 68), (x + 26, y - 30), (x + 14, y - 38), (x + 2, y - 30)], fill=col, outline=E['navy'])
    d.rectangle([x + 2, y - 68, x + 26, y - 64], fill=GOLD)


# Toạ độ vẽ nền: khung 960x540 quanh gốc thế giới, camera ở gốc, 48 px/đơn vị, y hướng xuống.
# Các hằng dưới đây phải khớp Assets/_Game/Scripts/View/Tft/HexLayout.cs và TftRules;
# đổi ở đó thì đổi đây rồi chạy lại `python Tools/Art/gen_pixel_art.py board`.
PPU_BG = 48.0
HEX_ORIGIN = (-3.25, -2.55)        # HexLayout.origin
CELL_W = 1.0                       # HexLayout.CellWidth
CELL_H = 56.0 / 48.0               # HexLayout.CellHeight
ROW_SPACING = 0.875                # HexLayout.RowSpacing
BOARD_COLS, COMBAT_ROWS = 7, 8     # TftRules.BoardCols / CombatRows
BENCH_SIZE, BENCH_Y_GAP = 9, 1.05  # TftRules.BenchSize / HexLayout.benchYGap


def _world_to_px(x, y):
    """Toạ độ thế giới → pixel trong khung vẽ 960x540."""
    return (480.0 + x * PPU_BG, 270.0 - y * PPU_BG)


def _board_px_box():
    """(x0, y0, x1, y1) bao trọn lưới 7x8 ô, kể cả nửa ô lệch của hàng lẻ."""
    ox, oy = HEX_ORIGIN
    x0, y1 = _world_to_px(ox - CELL_W / 2, oy - CELL_H / 2)
    x1, y0 = _world_to_px(ox + (BOARD_COLS - 1 + 0.5) * CELL_W + CELL_W / 2,
                          oy + (COMBAT_ROWS - 1) * ROW_SPACING + CELL_H / 2)
    return (round(x0), round(y0), round(x1), round(y1))


def _bench_px_box():
    """(x0, y0, x1, y1) bao trọn 9 ô hàng chờ (ô vuông 1x1 đơn vị)."""
    ox, oy = HEX_ORIGIN
    cx = ox + (BOARD_COLS - 1) / 2.0 * CELL_W + 0.25   # HexLayout.boardCenterX
    x0, y0 = _world_to_px(cx - BENCH_SIZE / 2.0 * CELL_W, oy - BENCH_Y_GAP + CELL_W / 2)
    x1, y1 = _world_to_px(cx + BENCH_SIZE / 2.0 * CELL_W, oy - BENCH_Y_GAP - CELL_W / 2)
    return (round(x0), round(y0), round(x1), round(y1))


def _mid_row_px():
    """Pixel y của ranh giới giữa hàng 3 và hàng 4 (nửa mình / nửa địch)."""
    return round(_world_to_px(0, HEX_ORIGIN[1] + (COMBAT_ROWS / 2 - 0.5) * ROW_SPACING)[1])


BOARD_BOX = _board_px_box()
BENCH_BOX = _bench_px_box()


def _grass(img, rnd, box, base, shades):
    d = ImageDraw.Draw(img)
    x0, y0, x1, y1 = box
    d.rectangle(box, fill=base)
    for _ in range((x1 - x0) * (y1 - y0) // 26):
        x, y = rnd.randrange(x0, x1), rnd.randrange(y0, y1)
        w = rnd.choice((1, 2, 2, 3))
        d.rectangle([x, y, x + w, y], fill=rnd.choice(shades))
    for _ in range((x1 - x0) * (y1 - y0) // 900):
        x, y = rnd.randrange(x0, x1), rnd.randrange(y0, y1)
        d.point([(x, y), (x - 1, y + 1), (x + 1, y + 1), (x, y - 1)], fill=shades[-1])


def _stone_floor(d, rnd, box, base, mortar, rows=12):
    x0, y0, x1, y1 = box
    d.rectangle(box, fill=mortar)
    y, r = y0 + 2, 0
    while y < y1 - 2:
        h = rows
        x = x0 + 2 + (r % 2) * rows
        if r % 2:
            d.rectangle([x0 + 2, y, x - 2, min(y1 - 2, y + h - 2)], fill=mix(base, mortar, rnd.uniform(0, 0.25)))
        while x < x1 - 2:
            w = rnd.choice((18, 22, 26, 30))
            c = mix(base, (255, 240, 210, 255), rnd.uniform(-0.05, 0.12)) if rnd.random() < 0.85 else mix(base, mortar, 0.3)
            bx1, by1 = min(x1 - 2, x + w - 2), min(y1 - 2, y + h - 2)
            d.rectangle([x, y, bx1, by1], fill=c)
            d.line([(x, y), (bx1, y)], fill=light(c, 0.18))
            d.line([(x, by1), (bx1, by1)], fill=dark(c, 0.2))
            if rnd.random() < 0.12:
                cx = rnd.randrange(x, max(x + 1, bx1))
                d.line([(cx, y + 2), (cx + 2, by1 - 1)], fill=dark(c, 0.35))
            x += w
        y += h
        r += 1


def _pixel_tree(d, x, y, s=1, leaf=hx('2f6b3a')):
    lo, hi = dark(leaf, 0.3), light(leaf, 0.25)
    d.ellipse([x - 13 * s, y - 4 * s, x + 13 * s, y + 4 * s], fill=(10, 20, 15, 255))
    d.rectangle([x - 3 * s, y - 14 * s, x + 2 * s, y], fill=WOOD_DK, outline=E['navy'])
    d.ellipse([x - 15 * s, y - 40 * s, x + 15 * s, y - 8 * s], fill=E['navy'])
    for dx, dy, r, c in ((0, -24, 14, lo), (-9, -18, 9, lo), (9, -18, 9, lo), (0, -27, 12, leaf), (-6, -31, 7, leaf), (5, -21, 8, leaf)):
        d.ellipse([x + (dx - r) * s, y + (dy - r) * s, x + (dx + r) * s, y + (dy + r) * s], fill=c)
    for dx, dy in ((-5, -33), (-2, -35), (3, -31), (-8, -27)):
        d.rectangle([x + dx * s, y + dy * s, x + dx * s + 2 * s, y + dy * s + 1 * s], fill=hi)


def _bush(d, x, y, c=hx('3a7a40')):
    for dx, r in ((-6, 6), (5, 6), (0, 8)):
        d.ellipse([x + dx - r, y - r - 4, x + dx + r, y + r - 4], fill=c, outline=E['navy'])
    d.point([(x - 2, y - 10), (x + 4, y - 8)], fill=E['pink'])


def _rock(d, x, y, r):
    d.polygon([(x - r, y), (x - r + 2, y - r + 1), (x + r - 2, y - r), (x + r, y - 1), (x + r - 1, y + 2), (x - r + 1, y + 2)],
              fill=hx('7a7f96'), outline=E['navy'])
    d.line([(x - r + 3, y - r + 2), (x + r - 4, y - r + 1)], fill=hx('a8adc2'))


def _crate(d, x, y):
    d.rectangle([x, y - 16, x + 16, y], fill=WOOD, outline=E['navy'])
    d.rectangle([x + 2, y - 14, x + 14, y - 2], outline=WOOD_DK)
    d.line([(x + 2, y - 14), (x + 14, y - 2)], fill=WOOD_DK)


def _barrel(d, x, y):
    d.ellipse([x, y - 20, x + 14, y], fill=hx('8a5a3a'), outline=E['navy'])
    d.line([(x + 1, y - 14), (x + 13, y - 14)], fill=IRON)
    d.line([(x + 1, y - 6), (x + 13, y - 6)], fill=IRON)
    d.ellipse([x + 2, y - 21, x + 12, y - 16], fill=hx('a0704a'), outline=E['navy'])


def _pillar_torch(d, x, y):
    d.rectangle([x - 6, y - 30, x + 6, y], fill=hx('6b6f86'), outline=E['navy'])
    d.rectangle([x - 8, y - 34, x + 8, y - 30], fill=hx('8a8fa6'), outline=E['navy'])
    d.line([(x - 5, y - 20), (x + 5, y - 20)], fill=hx('4f536a'))
    d.polygon([(x - 5, y - 35), (x, y - 50), (x + 5, y - 35)], fill=E['orange'])
    d.polygon([(x - 2, y - 35), (x, y - 44), (x + 2, y - 35)], fill=E['yellow'])


def _flagstones(d, rnd, box, base, var):
    """Đá lát lớn tương phản thấp: lưới ô lục giác vẽ đè lên vẫn là thứ nổi nhất."""
    x0, y0, x1, y1 = box
    mortar = dark(base, 0.28)
    d.rectangle(box, fill=mortar)
    y = y0
    while y <= y1:
        hgt = rnd.choice((24, 28, 32))
        x = x0 - rnd.randrange(0, 30)
        while x <= x1:
            wdt = rnd.choice((34, 42, 50, 58))
            c = mix(base, (255, 245, 220, 255), rnd.uniform(-var, var)) if rnd.random() < 0.5 else mix(base, (20, 20, 40, 255), rnd.uniform(0, var))
            ax0, ay0, ax1, ay1 = max(x0, x + 1), max(y0, y + 1), min(x1, x + wdt - 1), min(y1, y + hgt - 1)
            if ax1 > ax0 and ay1 > ay0:
                d.rectangle([ax0, ay0, ax1, ay1], fill=c)
                d.line([(ax0, ay0), (ax1, ay0)], fill=light(c, 0.08))
                if rnd.random() < 0.25:
                    px, py = rnd.randrange(ax0, ax1 + 1), rnd.randrange(ay0, ay1 + 1)
                    d.point([(px, py), (px + 1, py)], fill=dark(c, 0.12))
            x += wdt
        y += hgt


def _stone_rim(d, rnd, box, thick, base):
    """Viền đá khối có vát quanh sân: sáng mép trên-trái, tối mép dưới-phải."""
    x0, y0, x1, y1 = box
    d.rectangle(box, fill=dark(base, 0.35))
    for side in range(4):
        pos = x0 if side < 2 else y0
        end = x1 if side < 2 else y1
        while pos < end:
            ln = rnd.choice((18, 24, 30))
            c = mix(base, (255, 245, 220, 255), rnd.uniform(-0.06, 0.08))
            a, b = pos + 1, min(end, pos + ln) - 1
            if side == 0:
                r = [a, y0 + 1, b, y0 + thick - 1]
            elif side == 1:
                r = [a, y1 - thick + 1, b, y1 - 1]
            elif side == 2:
                r = [x0 + 1, a, x0 + thick - 1, b]
            else:
                r = [x1 - thick + 1, a, x1 - 1, b]
            d.rectangle(r, fill=c)
            d.line([(r[0], r[1]), (r[2], r[1])], fill=light(c, 0.2))
            d.line([(r[0], r[3]), (r[2], r[3])], fill=dark(c, 0.25))
            pos += ln


# Nền neo vào gốc thế giới (0,0), không theo camera. Toạ độ vẽ vẫn tính theo khung 960x540 quanh gốc
# (48 px/đơn vị); ảnh thật rộng hơn ARENA_PAD mỗi phía để camera dời (canh HUD, màn rộng) không lộ mép.
ARENA_PAD = (120, 90)
ARENA_SIZE = (960 + 2 * ARENA_PAD[0], 540 + 2 * ARENA_PAD[1])


class _Shifted:
    """Bọc ImageDraw, cộng offset vào mọi toạ độ để code vẽ giữ hệ toạ độ 960x540 cũ."""

    def __init__(self, draw, ox, oy):
        self._d, self._o = draw, (ox, oy)

    def _xy(self, xy):
        ox, oy = self._o
        if xy and isinstance(xy[0], (tuple, list)):
            return [(p[0] + ox, p[1] + oy) for p in xy]
        if isinstance(xy, tuple) and len(xy) == 2:
            return (xy[0] + ox, xy[1] + oy)
        return [v + (ox if i % 2 == 0 else oy) for i, v in enumerate(xy)]

    def __getattr__(self, name):
        fn = getattr(self._d, name)
        return lambda xy, *a, **k: fn(self._xy(xy), *a, **k)


def arena_bg():
    W, H = ARENA_SIZE
    OX, OY = ARENA_PAD
    rnd = random.Random(3)
    img = Image.new('RGBA', (W, H))
    _grass(img, rnd, (0, 0, W - 1, H - 1), hx('2e5a34'), [hx('346a3a'), hx('285030'), hx('3d7843'), hx('4f8a4a')])
    raw = ImageDraw.Draw(img)
    d = _Shifted(raw, OX, OY)
    dirt = hx('7a5a3e')
    rx = BOARD_BOX[2] + 32                      # mép phải sàn đá + lề
    by = BENCH_BOX[3] + 10                      # ngay dưới gờ hàng chờ
    d.polygon([(rx, 250), (960 + OX, 195), (960 + OX, 262), (rx, 300)], fill=dirt)
    d.polygon([(410, by), (460, by), (520, 540 + OY), (340, 540 + OY)], fill=dirt)
    for _ in range(6000):
        x, y = rnd.randrange(W), rnd.randrange(H)
        if img.getpixel((x, y)) == dirt:
            raw.point((x, y), fill=hx('8f6c4a') if rnd.random() < .5 else hx('664a32'))
    d.ellipse([10, 10, 170, 110], fill=hx('2a4e6a'), outline=E['navy'])
    d.ellipse([24, 20, 156, 98], fill=hx('3a6a8a'))
    for x, y in ((60, 50), (110, 70), (90, 40)):
        d.line([(x, y), (x + 10, y)], fill=hx('8ac0d8'))
    # ---- sân đấu: sàn liền khối dưới lưới lục giác (ô bán trong suốt phủ lên) ----
    gx0, gy0, gx1, gy1 = BOARD_BOX                  # lưới ô thật, suy từ HexLayout
    sx0, sy0, sx1, sy1 = gx0 - 6, gy0 - 6, gx1 + 6, gy1 + 6   # lòng sân nới 6 px quanh lưới
    mid = _mid_row_px()                              # ranh giới hàng 3/4
    d.rectangle([sx0 - 6, sy0 + 2, sx1 + 18, sy1 + 22], fill=(10, 18, 14, 255))
    d.rectangle([sx0 - 14, sy0 - 14, sx1 + 14, sy1 + 14], fill=E['navy'])
    _stone_rim(d, rnd, (sx0 - 13, sy0 - 13, sx1 + 13, sy1 + 13), 11, hx('9a9284'))
    _flagstones(d, rnd, (sx0, sy0, sx1, mid - 1), hx('4c5672'), 0.06)
    _flagstones(d, rnd, (sx0, mid, sx1, sy1), hx('8c8068'), 0.06)
    d.rectangle([sx0 - 2, sy0 - 2, sx1 + 2, sy1 + 2], outline=hx('c9a25a'), width=2)
    d.rectangle([sx0, sy0, sx1, sy1], outline=E['navy'])
    d.rectangle([sx0, mid - 2, sx1, mid + 1], fill=hx('c9a25a'))
    d.line([(sx0, mid - 1), (sx1, mid - 1)], fill=hx('fff0b0'))
    for x, y in ((sx0 - 8, sy0 - 8), (sx1 + 8, sy0 - 8), (sx0 - 8, sy1 + 8), (sx1 + 8, sy1 + 8), (sx0 - 8, mid), (sx1 + 8, mid)):
        d.polygon([(x, y - 5), (x + 5, y), (x, y + 5), (x - 5, y)], fill=GOLD, outline=E['navy'])
        d.point([(x - 1, y - 2)], fill=E['yellow'])
    # gờ hàng chờ phía trước sân
    ex0, ey0, ex1, ey1 = BENCH_BOX                  # 9 ô hàng chờ, suy từ HexLayout
    bx0, by0, bx1, by1 = ex0 - 8, ey0 - 7, ex1 + 8, ey1 + 7
    d.rectangle([bx0 + 4, by0 + 6, bx1 + 8, by1 + 8], fill=(10, 18, 14, 255))
    d.rectangle([bx0, by0, bx1, by1], fill=E['navy'])
    _stone_rim(d, rnd, (bx0 + 1, by0 + 1, bx1 - 1, by1 - 1), 6, hx('9a9284'))
    d.rectangle([bx0 + 7, by0 + 7, bx1 - 7, by1 - 7], fill=hx('5e4634'))
    for x in range(bx0 + 7, bx1 - 7, 16):
        d.line([(x, by0 + 7), (x, by1 - 7)], fill=hx('4e3a2c'))
    d.line([(bx0 + 7, by0 + 7), (bx1 - 7, by0 + 7)], fill=hx('7a5c44'))
    d.rectangle([bx0 + 6, by0 + 6, bx1 - 6, by1 - 6], outline=hx('c9a25a'))
    x0, y0, x1, y1 = sx0 - 14, sy0 - 14, sx1 + 14, by1
    for x, y in ((x0 - 4, sy0 + 20), (x1 + 4, sy0 + 20), (bx0 - 6, by1), (bx1 + 6, by1)):
        _pillar_torch(d, x, y)
    trees = ((745, 120, 2), (790, 470, 2), (640, 560, 1), (130, 540, 2), (60, 300, 2), (920, 150, 1),
             (-60, 90, 2), (-80, 420, 2), (1010, 60, 2), (1030, 380, 2), (880, 600, 2), (-30, 610, 1),
             (300, -40, 1), (520, 620, 1), (1050, 600, 1), (850, -30, 1))
    for x, y, s in trees:
        _pixel_tree(d, x, y, s, leaf=rnd.choice((hx('2f6b3a'), hx('3a7a3a'), hx('2a5e44'))))
    for x, y in ((722, 360), (766, 318), (120, 180), (170, 430), (820, 400), (-40, 230), (990, 470), (60, 590), (700, 620)):
        _bush(d, x, y)
    for x, y in ((726, 176), (742, 414), (95, 395), (160, 150), (812, 230), (40, 470), (-70, 520), (1000, 260), (240, 620)):
        _rock(d, x, y, rnd.randint(4, 8))
    _crate(d, 726, 466)
    _crate(d, 742, 451)
    _barrel(d, 762, 467)
    for x, col in ((700, E['blue_dk']), (746, E['red_dk'])):
        _banner(d, x, 300, col)
    for _ in range(110):
        x, y = rnd.randrange(-OX, 960 + OX), rnd.randrange(-OY, 540 + OY)
        if x0 - 10 < x < x1 + 10 and y0 - 10 < y < y1 + 20:
            continue
        d.point([(x, y)], fill=rnd.choice((E['yellow'], E['white'], E['pink'])))
    return img


def menu_bg():
    w, h = 960, 540
    img = Image.new('RGBA', (w, h))
    d = ImageDraw.Draw(img)
    _bands(d, w, h, [(0, hx('241838')), (0.3, hx('5a2a52')), (0.5, hx('c45a4a')), (0.58, hx('f0a050')), (1, hx('f0a050'))])
    rnd = random.Random(9)
    for _ in range(70):
        x, y = rnd.randrange(w), rnd.randrange(int(h * 0.3))
        d.point((x, y), fill=E['white'] if rnd.random() < 0.4 else hx('c0b0e0'))
    d.ellipse([700, 190, 780, 270], fill=hx('ffd27a'))
    # núi xa
    pts = [(0, 330)] + [(x, 300 - 60 * abs(math.sin(x / 120.0)) - 20 * abs(math.sin(x / 37.0))) for x in range(0, w + 1, 12)] + [(w, 330)]
    d.polygon(pts + [(w, h), (0, h)], fill=hx('5a3a62'))
    pts = [(x, 345 - 30 * abs(math.sin(x / 90.0 + 1))) for x in range(0, w + 1, 10)]
    d.polygon(pts + [(w, h), (0, h)], fill=hx('3e2e55'))
    # đồi + lâu đài phải
    d.ellipse([560, 300, 1060, 520], fill=hx('2c4a3c'))
    cx, cy = 790, 300
    col, edge = hx('4a4d6a'), E['navy']
    d.rectangle([cx - 60, cy - 40, cx + 60, cy + 20], fill=col, outline=edge)
    for tx, th in ((-70, 90), (-20, 120), (40, 100), (75, 80)):
        d.rectangle([cx + tx, cy - th + 20, cx + tx + 22, cy + 20], fill=col, outline=edge)
        d.polygon([(cx + tx - 3, cy - th + 20), (cx + tx + 11, cy - th - 8), (cx + tx + 25, cy - th + 20)], fill=E['blue_dk'], outline=edge)
        for wy in range(cy - th + 34, cy + 10, 18):
            d.rectangle([cx + tx + 8, wy, cx + tx + 13, wy + 6], fill=E['yellow'])
    # cỏ trước + đường đất
    d.rectangle([0, 400, w, h], fill=hx('2f5a3a'))
    d.polygon([(560, 400), (640, 400), (520, h), (300, h)], fill=hx('8a6a48'))
    for _ in range(900):
        x, y = rnd.randrange(w), rnd.randrange(400, h)
        d.point((x, y), fill=hx('3f7a48') if rnd.random() < 0.6 else hx('244a30'))
    for i, c in enumerate((E['blue_dk'], E['green_dk'], E['purple'], E['rust'], WOOD, E['grey_dk'])):
        _banner(d, 470 + i * 70, 420 + (i % 2) * 6, c)
    # ô lục giác đá ở tiền cảnh phải
    for k, (x, y) in enumerate(((560, 500), (640, 520), (720, 495), (820, 515), (900, 490))):
        tile = hex_tile(hx('c8b890'), hx('fff0c8'), hx('2a2030'), 255).image().resize((72, 84), Image.NEAREST)
        tile = tile.resize((72, 42), Image.NEAREST)
        img.alpha_composite(tile, (x - 36, y - 21))
    for x, y, s in ((940, 420, 2), (20, 430, 1)):
        _tree(d, x, y, s)
    return img


# ---------------- avatar 32x32 ----------------

AVATARS = {
    'knight': (dict(H=44, hat='helm_open', plume=GOLD, top=E['blue_dk'], hair=None), E['blue']),
    'elf': (dict(H=60, head='elf', hair=E['yellow'], hat='circlet', top=E['green_dk']), E['green_dk']),
    'necro': (dict(H=60, hat='hood', hoodc=E['purple'], shadowface=True, eye=GHOST, top=E['purple']), E['purple']),
    'dragon': (dict(H=60, skin=E['red'], head='dragon', ears='horns', hornc=GOLD, muzzle=E['tan'], top=E['red_dk']), E['rust']),
    'beast': (dict(H=60, skin=E['orange'], head='beast', muzzle=E['white'], paint=E['white'], top=LEATHER), E['orange_dk']),
    # Râu/tóc cam thay vì trắng và nền teal thay vì xám: bản cũ là avatar duy nhất
    # dùng nền trung tính (bão hoà 0.34 so với 0.48–1.00 của 7 cái kia) và chủ thể
    # sáng nhất bộ (L=192 so với 96–159), nên đứng trong lưới 4x2 ở Cài đặt thì bạc màu.
    'dwarf': (dict(H=60, head='dwarf', headw=2, beard=E['orange_dk'], beardlen=6, hat='crown', crownc=GOLD, top=IRON, hair=E['orange_dk']), E['teal_dk']),
    'witch': (dict(H=60, hat='wizard', hatc=E['pink_dk'], hair=E['purple'], top=E['pink_dk'], blush=True), E['pink']),
    'captain': (dict(H=60, hat='cap', capc=WOOD_DK, feather=GOLD, hair=E['navy'], beard=E['brown_dk'], beardlen=2, top=LEATHER), hx('8a6a30')),
}


def avatar(key):
    spec, bg = AVATARS[key]
    spec = dict(spec, H=44)
    big = humanoid_canvas(spec)
    hw = round(44 * 0.40) + 1 + spec.get('headw', 0)
    head_cx = 21 - hw // 2 + 1 + hw / 2
    top = 76 - 44 + 1
    ox, oy = int(round(head_cx - 16)), top - 7
    cv = frame(32, 32, [E['navy'], GOLD], bg, 3)
    inner = rrect(2, 2, 29, 29, 1)
    for (x, y), c in big.p.items():
        q = (x - ox, y - oy)
        if q in inner:
            cv.p[q] = c
    return cv


def humanoid_canvas(spec):
    """Vẽ chân dung lớn trên canvas 80x80 (đẩy nhân vật xuống để chỉ lấy đầu + vai)."""
    from . import characters
    orig = characters.Canvas

    class Big(orig):
        def __init__(self, w, h):
            super().__init__(80, 80)
    characters.Canvas = Big
    try:
        s = dict(spec)
        s['float'] = -30
        cv = humanoid(s, False)
    finally:
        characters.Canvas = orig
    return cv
