"""Export independent HD scenery pieces; never crops a flattened background.

python Tools/Art/gen_scenery_components.py
All pieces use a 64px logical canvas / 128px HD texture / 96 PPU in Unity.
"""
import random
import sys
from pathlib import Path
from PIL import Image, ImageDraw

sys.dont_write_bytecode = True
from pixelgen import ui, detail
from pixelgen.core import E, hx

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'Assets/_Game/Art/Pixel/Resources/TftScenery'


def piece(name):
    image = Image.new('RGBA', (64,64))
    d = ImageDraw.Draw(image)
    if name == 'grass':
        ui._grass(image,random.Random(17),(0,0,63,63),hx('2e5a34'),[hx('346a3a'),hx('285030'),hx('3d7843')])
    elif name == 'stone':
        ui._stone_floor(d,random.Random(9),(0,0,63,63),hx('626474'),hx('30323e'),rows=16)
    elif name == 'tree': ui._pixel_tree(d,32,60,1)
    elif name == 'bush': ui._bush(d,32,48)
    elif name == 'rock': ui._rock(d,32,48,10)
    elif name == 'crate': ui._crate(d,24,48)
    elif name == 'barrel': ui._barrel(d,25,48)
    elif name == 'torch': ui._pillar_torch(d,32,60)
    elif name.startswith('flag_'): ui._banner(d,20,62,E['blue_dk'] if name.endswith('blue') else E['red_dk'])
    elif name == 'cloud':
        for x,y,r in ((16,36,10),(29,29,14),(43,35,12)):
            d.ellipse((x-r,y-r,x+r,y+r),fill=hx('b8bacb'))
        d.rectangle((13,36,47,44),fill=hx('969cb6'))
    elif name == 'castle':
        for x,height in ((7,29),(20,44),(35,36),(49,26)):
            d.rectangle((x,59-height,x+10,60),fill=hx('555c78'),outline=E['navy'])
            d.polygon(((x-2,59-height),(x+5,49-height),(x+12,59-height)),fill=E['blue_dk'],outline=E['navy'])
            for y in range(64-height,55,9): d.rectangle((x+4,y,x+6,y+4),fill=E['yellow'])
        d.rectangle((11,48,54,61),fill=hx('555c78'),outline=E['navy'])
        d.rectangle((30,52,36,63),fill=E['navy'])
    return detail.render(image,'scenery',name,2)


NAMES = ('grass','stone','tree','bush','rock','crate','barrel','torch','flag_blue','flag_red','cloud','castle')
if __name__ == '__main__':
    OUT.mkdir(parents=True,exist_ok=True)
    for name in NAMES:
        piece(name).save(OUT/(name+'.png'))
    print('Exported',len(NAMES),'independent 128px scenery components to',OUT)
