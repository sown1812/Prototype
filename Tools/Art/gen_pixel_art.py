#!/usr/bin/env python3
"""Sinh toàn bộ pixel art TFT bằng code, xuất thẳng vào Assets/_Game/Art/Pixel/<nhóm>/.

Tên file và kích thước theo ART_PROMPTS_PIXEL.md nên ArtAutoImporter tự gán như ảnh vẽ tay.
Muốn thay một ảnh bằng bản vẽ tay: chạy pixelize.py cho ảnh đó sau script này (ghi đè cùng tên).

    python Tools/Art/gen_pixel_art.py              # mọi nhóm + ArtRaw/_generated_preview.png
    python Tools/Art/gen_pixel_art.py champions ui # chỉ vài nhóm
"""
import argparse
import os
import sys

from PIL import Image

sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from pixelgen import characters, icons, ui, detail  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, 'Assets', '_Game', 'Art', 'Pixel')
PREVIEW = os.path.join(ROOT, 'ArtRaw', '_generated_preview.png')
DENSITY = 2


def save(group, name, img, density=None):
    folder = os.path.join(OUT, group)
    os.makedirs(folder, exist_ok=True)
    features = getattr(img, 'features', None)
    if hasattr(img, 'image'):
        img = img.image()
    img = detail.render(img, group, name, DENSITY if density is None else density, features)
    img.save(os.path.join(folder, name + '.png'))
    return img


def gen_champions():
    out = []
    for cid in characters.ROSTER:
        out.append(save('champions', cid, characters.champion(cid, False)))
        out.append(save('champions', cid + '_atk', characters.champion(cid, True)))
    return out


def gen_creeps():
    out = []
    for cid, fn in characters.CREEPS.items():
        out.append(save('creeps', cid, fn(False)))
        out.append(save('creeps', cid + '_atk', fn(True)))
    return out


def gen_traits():
    return [save('traits', 'trait_' + k, icons.icon(24, fn)) for k, fn in icons.TRAITS.items()]


def gen_items():
    return [save('items', 'item_' + k, icons.icon(32, fn)) for k, fn in icons.ITEMS.items()]


def gen_ui():
    out = [save('ui', k, icons.icon(24, fn)) for k, fn in icons.ICONS.items()]
    for name in ('ui_panel', 'ui_panel_lite', 'ui_frame', 'ui_button', 'ui_button_plain', 'ui_surface', 'ui_card_frame', 'ui_item_slot',
                 'ui_trait_badge', 'ui_banner', 'ui_bar'):
        out.append(save('ui', name, getattr(ui, name)()))
    return out


def gen_board():
    out = [
        # Nửa mình: cát ấm đậm hơn + viền nâu (bản cũ f0dca8 @96 viền gần đen trông bệt và nhợt trên sàn đá
        # sáng). Nửa địch: xanh đá rõ hơn. Cả hai thêm bóng đáy trong lòng ô (base_alpha).
        save('board', 'hex_tile', ui.hex_tile(ui.hx('e2c27e'), ui.hx('fff0c4'), ui.hx('5a3e2c'), 118, 150)),
        save('board', 'hex_tile_dark', ui.hex_tile(ui.hx('8ea6dc'), ui.hx('dce6ff'), ui.hx('222a52'), 112, 142)),
        save('board', 'hex_highlight', ui.hex_highlight()),
        save('board', 'bench_slot', ui.bench_slot()),
    ]
    # Nền 1200x720 neo gốc thế giới: giữ mật độ 1 cho vừa giới hạn texture 2048 và nhẹ bộ nhớ.
    save('board', 'arena_bg', ui.arena_bg(), density=1)
    save('board', 'menu_bg', ui.menu_bg())
    return out


def gen_fx():
    return [save('fx', k, fn()) for k, fn in icons.FX.items()]


def gen_avatars():
    return [save('avatars', 'avatar_' + k, ui.avatar(k)) for k in ui.AVATARS]


GROUPS = dict(champions=gen_champions, creeps=gen_creeps, traits=gen_traits, items=gen_items, ui=gen_ui,
              board=gen_board, fx=gen_fx, avatars=gen_avatars)


def preview(images, scale=2, cols=16):
    cell = 64 * DENSITY
    rows = (len(images) + cols - 1) // cols
    sheet = Image.new('RGBA', (cols * cell * scale, rows * cell * scale), (58, 68, 102, 255))
    for i, img in enumerate(images):
        big = img.resize((img.width * scale, img.height * scale), Image.NEAREST)
        if big.width > cell * scale or big.height > cell * scale:
            big.thumbnail((cell * scale, cell * scale), Image.NEAREST)
        sheet.alpha_composite(big, ((i % cols) * cell * scale, (i // cols) * cell * scale))
    os.makedirs(os.path.dirname(PREVIEW), exist_ok=True)
    sheet.save(PREVIEW)


def main():
    global DENSITY, OUT, PREVIEW
    ap = argparse.ArgumentParser()
    ap.add_argument('groups', nargs='*', default=[])
    ap.add_argument('--density', type=int, choices=(1, 2), default=2,
                    help='2: detailed HD pixels (default); 1: original source art')
    ap.add_argument('--out', help='Optional isolated output directory for review')
    args = ap.parse_args()
    DENSITY = args.density
    if args.out:
        OUT = os.path.abspath(args.out)
        PREVIEW = os.path.join(OUT, '_preview.png')
    unknown = set(args.groups) - GROUPS.keys()
    if unknown:
        ap.error('Unknown groups: ' + ', '.join(sorted(unknown)))
    images = []
    for g in args.groups or GROUPS:
        made = GROUPS[g]()
        images += made
        print(f'{g}: {len(made)} images')
    preview(images)
    print('preview:', PREVIEW)


if __name__ == '__main__':
    main()
