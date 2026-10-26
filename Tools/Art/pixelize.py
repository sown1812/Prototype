"""Biến ảnh ChatGPT (1024 px, "giả pixel") thành pixel art thật cho game.

Đọc ArtRaw/<nhóm>/*.png, xuất Assets/_Game/Art/Pixel/<nhóm>/ (nhóm store xuất ra Store/).
Các bước: tách nền (nếu ảnh không có alpha) -> cắt theo alpha -> thu nhỏ BOX về lưới đích
-> alpha nhị phân -> ép về bảng màu Endesga 32. Kích thước từng nhóm: ART_PROMPTS_PIXEL.md.

    python Tools/Art/pixelize.py                  # mọi nhóm
    python Tools/Art/pixelize.py champions items  # vài nhóm
    python Tools/Art/pixelize.py --preview        # thêm ArtRaw/_preview.png để soát cả bộ
    python Tools/Art/pixelize.py --no-palette     # giữ màu gốc
    python Tools/Art/pixelize.py --outline        # thêm viền tối 1 px cho tướng/quái
"""
import argparse
import sys
from collections import deque
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
RAW = ROOT / "ArtRaw"
OUT = ROOT / "Assets" / "_Game" / "Art" / "Pixel"
STORE_OUT = ROOT / "Store"

# https://lospec.com/palette-list/endesga-32
ENDESGA32 = [
    "be4a2f", "d77643", "ead4aa", "e4a672", "b86f50", "733e39", "3e2731", "a22633",
    "e43b44", "f77622", "feae34", "fee761", "63c74d", "3e8948", "265c42", "193c3e",
    "124e89", "0099db", "2ce8f5", "ffffff", "c0cbdc", "8b9bb4", "5a6988", "3a4466",
    "262b44", "181425", "ff0044", "68386c", "b55088", "f6757a", "e8b796", "c28569",
]
OUTLINE = (0x18, 0x14, 0x25)

# mode: sprite = giữ tỉ lệ khung gốc (cỡ theo giá), chân sát đáy
#       icon   = cắt theo alpha, vừa khung, căn giữa
#       stretch= cắt theo alpha, kéo đúng kích thước (ô, khung 9-slice)
#       scene  = cắt giữa theo tỉ lệ rồi thu nhỏ (nền)
#       store  = như scene rồi phóng nearest theo `up`
GROUPS = {
    "champions": {"mode": "sprite", "size": (48, 48)},
    "creeps": {"mode": "sprite", "size": (48, 48)},
    "traits": {"mode": "icon", "size": (24, 24)},
    "items": {"mode": "icon", "size": (32, 32)},
    "ui": {"mode": "icon", "size": (24, 24), "files": {
        "ui_panel": {"mode": "stretch", "size": (48, 48)},
        "ui_button": {"mode": "stretch", "size": (48, 24)},
        "ui_card_frame": {"mode": "stretch", "size": (48, 64)},
        "ui_item_slot": {"mode": "stretch", "size": (32, 32)},
        "ui_trait_badge": {"mode": "icon", "size": (32, 32)},
        "ui_banner": {"mode": "stretch", "size": (96, 32)},
    }},
    "board": {"mode": "stretch", "size": (48, 48), "files": {
        "hex_tile": {"mode": "stretch", "size": (48, 56)},
        "hex_tile_dark": {"mode": "stretch", "size": (48, 56)},
        "hex_highlight": {"mode": "stretch", "size": (48, 56)},
        "arena_bg": {"mode": "scene", "size": (960, 540)},
        "menu_bg": {"mode": "scene", "size": (960, 540)},
    }},
    "fx": {"mode": "icon", "size": (16, 16), "files": {
        "fx_arrow": {"mode": "icon", "size": (16, 8)},
        "fx_fireball": {"mode": "icon", "size": (24, 16)},
        "fx_slash": {"mode": "icon", "size": (32, 32)},
        "fx_shield": {"mode": "icon", "size": (48, 48)},
        "fx_stun": {"mode": "icon", "size": (24, 12)},
        "fx_explosion": {"mode": "icon", "size": (32, 32)},
        "fx_lightning": {"mode": "icon", "size": (32, 16)},
        "fx_wave": {"mode": "icon", "size": (32, 16)},
        "fx_ring": {"mode": "icon", "size": (48, 48)},
        "fx_claw": {"mode": "icon", "size": (32, 32)},
        "fx_vines": {"mode": "icon", "size": (32, 32)},
        "fx_rune": {"mode": "icon", "size": (24, 24)},
        "fx_levelup": {"mode": "icon", "size": (32, 48)},
        "fx_loot_orb": {"mode": "icon", "size": (24, 24)},
    }},
    "avatars": {"mode": "icon", "size": (32, 32)},
    "abilities": {"mode": "icon", "size": (24, 24)},
    "store": {"mode": "store", "size": (128, 128), "up": 4, "files": {
        "feature_graphic": {"mode": "store", "size": (512, 250), "up": 2},
    }},
}


def spec_for(group, stem):
    g = GROUPS[group]
    files = g.get("files", {})
    if stem in files:
        return files[stem]
    if stem.endswith("_atk") and stem[:-4] in files:
        return files[stem[:-4]]
    return g


def remove_background(img, tol=40):
    """Ảnh không có alpha: loang từ mép, xoá các màu giống màu mép (nền trắng hoặc caro)."""
    w, h = img.size
    px = img.load()
    border = [px[x, y][:3] for x in range(w) for y in (0, h - 1)] + \
             [px[x, y][:3] for y in range(h) for x in (0, w - 1)]
    bg = []
    for c in border:
        if all(sum(abs(a - b) for a, b in zip(c, k)) > tol for k in bg):
            bg.append(c)
        if len(bg) >= 4:
            break

    def is_bg(c):
        return any(sum(abs(a - b) for a, b in zip(c[:3], k)) <= tol for k in bg)

    seen = bytearray(w * h)
    q = deque((x, y) for x in range(w) for y in (0, h - 1))
    q.extend((x, y) for y in range(h) for x in (0, w - 1))
    while q:
        x, y = q.popleft()
        i = y * w + x
        if seen[i] or not is_bg(px[x, y]):
            continue
        seen[i] = 1
        px[x, y] = (0, 0, 0, 0)
        for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
            if 0 <= nx < w and 0 <= ny < h and not seen[ny * w + nx]:
                q.append((nx, ny))
    return img


def has_transparency(img):
    lo, _ = img.getchannel("A").getextrema()
    return lo < 250


def shrink(img, size):
    """Thu nhỏ BOX trên ảnh nhân sẵn alpha để viền không ám màu nền, rồi alpha 0/255."""
    small = img.convert("RGBa").resize(size, Image.BOX).convert("RGBA")
    a = small.getchannel("A").point(lambda v: 255 if v >= 128 else 0)
    small.putalpha(a)
    clear = Image.new("RGBA", size, (0, 0, 0, 0))
    return Image.composite(small, clear, a)


def fit(w, h, box_w, box_h):
    s = min(box_w / w, box_h / h)
    return max(1, round(w * s)), max(1, round(h * s))


def convert(img, spec):
    mode, (tw, th) = spec["mode"], spec["size"]
    if mode in ("scene", "store"):
        img = img.convert("RGBA")
        w, h = img.size
        aspect = tw / th
        cw, ch = (w, round(w / aspect)) if w / h < aspect else (round(h * aspect), h)
        left, top = (w - cw) // 2, (h - ch) // 2
        out = shrink(img.crop((left, top, left + cw, top + ch)), (tw, th))
        out.putalpha(255)
        return out

    bbox = img.getchannel("A").getbbox()
    if not bbox:
        raise ValueError("ảnh trống sau khi tách nền")
    part = img.crop(bbox)
    bw, bh = part.size
    canvas = Image.new("RGBA", (tw, th), (0, 0, 0, 0))

    if mode == "stretch":
        return shrink(part, (tw, th))
    if mode == "icon":
        sw, sh = fit(bw, bh, tw - 2, th - 2)
        canvas.alpha_composite(shrink(part, (sw, sh)), ((tw - sw) // 2, (th - sh) // 2))
        return canvas

    # sprite: giữ tỉ lệ khung gốc để cỡ theo giá tướng không bị san bằng
    s = tw / img.width
    sw, sh = max(1, round(bw * s)), max(1, round(bh * s))
    if sw > tw - 2 or sh > th - 1:
        sw, sh = fit(bw, bh, tw - 2, th - 1)
    x = min(max(1, round(bbox[0] * s)), tw - 1 - sw)
    canvas.alpha_composite(shrink(part, (sw, sh)), (x, th - 1 - sh))
    return canvas


def to_palette(img, palette):
    px = img.load()
    cache = {}
    for y in range(img.height):
        for x in range(img.width):
            r, g, b, a = px[x, y]
            if a == 0:
                continue
            c = cache.get((r, g, b))
            if c is None:
                # khoảng cách "redmean" – gần cảm nhận mắt hơn RGB thẳng
                def d(p):
                    rm = (r + p[0]) / 2
                    return (2 + rm / 256) * (r - p[0]) ** 2 + 4 * (g - p[1]) ** 2 + (2 + (255 - rm) / 256) * (b - p[2]) ** 2
                c = cache[(r, g, b)] = min(palette, key=d)
            px[x, y] = (*c, 255)
    return img


def add_outline(img):
    px = img.load()
    w, h = img.size
    edge = [(x, y) for y in range(h) for x in range(w) if px[x, y][3] == 0 and any(
        0 <= nx < w and 0 <= ny < h and px[nx, ny][3] > 0
        for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)))]
    for x, y in edge:
        px[x, y] = (*OUTLINE, 255)
    return img


def preview(outputs, path, zoom=4, cols=10):
    cell = 64 * zoom
    rows = (len(outputs) + cols - 1) // cols
    sheet = Image.new("RGBA", (cols * cell, rows * cell), (58, 68, 102, 255))
    for i, img in enumerate(outputs):
        big = img.resize((img.width * zoom, img.height * zoom), Image.NEAREST)
        big.thumbnail((cell - 8, cell - 8), Image.NEAREST)
        x, y = (i % cols) * cell, (i // cols) * cell
        sheet.alpha_composite(big, (x + (cell - big.width) // 2, y + cell - 4 - big.height))
    sheet.save(path)


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("groups", nargs="*", help="nhóm cần xử lý (mặc định: tất cả)")
    ap.add_argument("--no-palette", action="store_true")
    ap.add_argument("--outline", action="store_true")
    ap.add_argument("--preview", action="store_true")
    ap.add_argument("--raw", type=Path, default=RAW, help="thư mục ảnh gốc")
    ap.add_argument("--out", type=Path, default=None, help="thư mục xuất (mặc định Assets/... và Store/)")
    args = ap.parse_args()

    unknown = [g for g in args.groups if g not in GROUPS]
    if unknown:
        sys.exit(f"nhóm không có: {unknown}. Có: {list(GROUPS)}")
    palette = [tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) for h in ENDESGA32]
    done, failed, outputs = 0, [], []

    for group in args.groups or list(GROUPS):
        src_dir = args.raw / group
        if not src_dir.is_dir():
            continue
        if args.out:
            dst_dir = args.out / group
        else:
            dst_dir = STORE_OUT if group == "store" else OUT / group
        dst_dir.mkdir(parents=True, exist_ok=True)
        for src in sorted(src_dir.glob("*.png")):
            spec = spec_for(group, src.stem)
            try:
                img = Image.open(src).convert("RGBA")
                if spec["mode"] not in ("scene", "store") and not has_transparency(img):
                    img = remove_background(img)
                out = convert(img, spec)
                if not args.no_palette:
                    out = to_palette(out, palette)
                if args.outline and group in ("champions", "creeps"):
                    out = add_outline(out)
                if "up" in spec:
                    out = out.resize((out.width * spec["up"], out.height * spec["up"]), Image.NEAREST)
                out.save(dst_dir / src.name)
                outputs.append(out)
                done += 1
            except Exception as e:  # một ảnh lỗi không chặn cả bộ
                failed.append(f"{group}/{src.name}: {e}")

    if args.preview and outputs:
        preview(outputs, args.raw / "_preview.png")
    print(f"xong {done} ảnh" + (f", lỗi {len(failed)}:" if failed else ""))
    for f in failed:
        print("  " + f)
    sys.exit(1 if failed else 0)


if __name__ == "__main__":
    main()
