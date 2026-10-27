"""Deterministic 2x pixel refinement: contours, material edges and fine surface marks.

The original drawing remains the silhouette/layout contract. New pixels carry narrow
specular edges, cloth folds, stone seams and grain rather than duplicating every texel.
No blur, bilinear interpolation or random changes to transparent silhouettes.
"""
from PIL import Image


def _blend(c, target, amount):
    return tuple(round(c[i] + (target[i] - c[i]) * amount) for i in range(3)) + (c[3],)


def _luma(c):
    return (c[0] * 3 + c[1] * 6 + c[2]) // 10


def _hash(x, y, seed):
    n = (x * 374761393 + y * 668265263 + seed * 1442695041) & 0xffffffff
    n = ((n ^ (n >> 13)) * 1274126177) & 0xffffffff
    return n ^ (n >> 16)


def _contours(source):
    """Scale2x diagonal reconstruction; retains palette, opacity and isolated details."""
    w, h = source.size
    result = source.resize((w * 2, h * 2), Image.Resampling.NEAREST)
    src, dst = source.load(), result.load()
    for y in range(1, h - 1):
        for x in range(1, w - 1):
            b, d, e, f, h_ = src[x,y-1], src[x-1,y], src[x,y], src[x+1,y], src[x,y+1]
            if b != h_ and d != f:
                # Do not grow/shrink silhouettes; only refine internal diagonal boundaries.
                values = (d if d == b else e, f if b == f else e,
                          d if d == h_ else e, f if h_ == f else e)
                for i, c in enumerate(values):
                    if c[3] == e[3]:
                        dst[x*2+i%2,y*2+i//2] = c
    return result


def render(source, group, name, density=2, features=None):
    source = source.convert('RGBA')
    if density == 1:
        return source
    if density != 2:
        raise ValueError('Art refinement currently supports density 1 or 2')
    output = _contours(source)
    src, dst = source.load(), output.load()
    w, h = source.size
    seed = sum((i+1)*ord(c) for i,c in enumerate(group+'/'+name))
    background = name in ('arena_bg', 'menu_bg')
    neutral_ui = name.startswith('ui_')
    for y in range(1, h-1):
        for x in range(1, w-1):
            c = src[x,y]
            if c[3] < 240 or _luma(c) < 38:
                continue
            r,g,b,_ = c
            n = _hash(x,y,seed)
            top, left, right, below = src[x,y-1],src[x-1,y],src[x+1,y],src[x,y+1]
            interior = top == left == right == below == c
            metallic = (_luma(c)>100 and max(r,g,b)-min(r,g,b) < 35) or (r > g*1.15 and g > b*1.3 and g>140)
            # A one-HD-pixel bevel replaces the broad source texel edge.
            if not background and not neutral_ui:
                if top[3] and _luma(top) < _luma(c)-18:
                    dst[2*x,2*y] = _blend(c,(255,248,225),.22 if metallic else .10)
                    dst[2*x+1,2*y] = _blend(c,(255,248,225),.15 if metallic else .07)
                elif below[3] and _luma(below) < _luma(c)-18:
                    dst[2*x+1,2*y+1] = _blend(c,(30,30,53),.20)
            if not interior:
                continue
            if background:
                # Fine flecks follow existing material colors; keep the playfield calm.
                if n % 41 == 0:
                    dst[2*x,2*y] = _blend(c,(220,220,192),.12)
                elif n % 53 == 0:
                    dst[2*x+1,2*y+1] = _blend(c,(20,25,38),.14)
            elif neutral_ui:
                # Tintable UI must remain neutral and low contrast at small sizes.
                pass
            elif metallic:
                if n % 13 == 0:
                    dst[2*x,2*y] = _blend(c,(255,249,224),.28)
                    dst[2*x+1,2*y+1] = _blend(c,(24,28,49),.12)
            elif r > g*1.18 and r > b*1.12:
                # Leather/wood: sparse directional grain, not per-pixel noise.
                if y % 3 == 0 and n % 7 == 0:
                    dst[2*x,2*y+1] = _blend(c,(35,24,33),.20)
                    dst[2*x+1,2*y+1] = _blend(c,(35,24,33),.14)
            elif n % 19 == 0:
                # Cloth, foliage and scales: short highlights inside color clusters.
                dst[2*x,2*y] = _blend(c,(221,231,224),.13)
    if features and group == 'champions':
        _character_details(output, source, *features)
    return output


def _character_details(image, source, geometry, spec):
    """Semantic one-pixel eyes, plate seams, stitches and robe embroidery at native HD."""
    p, src = image.load(), source.load()
    w,h = image.size

    def mark(x,y,color,allowed):
        x,y=round(x),round(y)
        if 0<=x<w and 0<=y<h and src[x//2,y//2] in allowed:
            p[x,y]=color

    def segment(x0,y0,x1,y1,color,allowed,dashed=False):
        count=max(abs(round(x1-x0)),abs(round(y1-y0)),1)
        for i in range(count+1):
            if not dashed or i%4<2:
                mark(x0+(x1-x0)*i/count,y0+(y1-y0)*i/count,color,allowed)

    # Iris/eyelid accents are placed only on visible source eyes (helmets stay intact).
    g,s=geometry,spec
    my=g['hy0']+g['hh']//2
    eye_y=my+(0 if s['head'] in ('beast','dragon') else 1)
    for ex in (g['hx1']-2,g['hx1']-6):
        if s['head'] in ('beast','dragon'):
            ex-=1
        mark(ex*2,eye_y*2,(229,240,240,255),{s['eye']})
        mark(ex*2+1,eye_y*2+2,_blend(s['eye'],(0,0,10),.3),{s['eye']})

    from .core import light, dark
    material=s['robe'] or s['top']
    allowed={material, light(material), dark(material)}
    x0,x1=g['tx0']*2,g['tx1']*2
    y0,y1=g['ty0']*2,g['ty1']*2
    hi,lo=light(material,.30),dark(material,.25)
    if s['robe']:
        # Long fold plus a stitched ornamental edge on robes.
        segment(x0+5,y0+7,x0+2,g['base']*2-5,hi,allowed)
        segment(x1-4,y0+8,x1+2,g['base']*2-5,lo,allowed)
        trim=s['trim']
        if trim:
            segment(x0,y0+8,x0-3,g['base']*2-6,trim,allowed,True)
    elif s['head'] not in ('beast','dragon','skull') and material!=s['skin']:
        # Chest plate facets / jacket seams, clipped so weapons and hands are preserved.
        segment(x0+3,y0+5,x1-3,y0+5,hi,allowed)
        segment(x0+4,y0+7,x0+4,y1-5,lo,allowed)
        segment(x1-4,y0+7,x1-4,y1-5,lo,allowed)
        for y in range(round(y0+9),round(y1-3),5):
            mark(x0+6,y,hi,allowed)
    elif s['head'] in ('beast','dragon'):
        # Small scale/fur clusters across the torso.
        for y in range(round(y0+7),round(y1-3),5):
            for x in range(round(x0+4),round(x1-2),6):
                mark(x+(y%2),y,hi,allowed)
                mark(x+(y%2)+1,y+1,lo,allowed)
