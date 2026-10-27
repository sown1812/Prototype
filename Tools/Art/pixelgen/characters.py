"""30 tướng + 3 quái PvE, 48x48, quay phải. Thân chibi có tham số + vài dáng riêng (rồng, cây, sói, golem)."""
from .core import *

STEEL, IRON, DIRON = E['grey_lt'], E['grey'], E['grey_dk']
GOLD, BRONZE = E['gold'], hx('c07a3a')
WOOD, WOOD_DK = E['brown_lt'], E['brown']
BONE, GHOST = hx('e9e2c8'), hx('8ff0a4')
LEATHER = hx('8a5a3c')
CLOTH_W = hx('f2eee2')


# ---------------- vũ khí (h = bàn tay, ang độ: 0 = phải, -90 = lên) ----------------

def P(p):
    return int(round(p[0])), int(round(p[1]))


def w_sword(cv, h, ang, L=10, blade=STEEL, guard=GOLD, w=2):
    cv.paint(line(*polar(*h, ang, -3), *h, 1), WOOD_DK, rim=False)
    cv.paint(line(*polar(*h, ang, 2), *polar(*h, ang, L), w), blade)
    g = polar(*h, ang, 1.5)
    cv.paint(line(*polar(*g, ang + 90, 2.6), *polar(*g, ang - 90, 2.6), 1), guard, shade=False)


def w_greatsword(cv, h, ang, glow=E['pink_dk']):
    w_sword(cv, h, ang, L=17, blade=hx('4a4d6a'), guard=hx('6b5a8e'), w=3)
    for d in (6, 10, 14):
        cv.put(*P(polar(*h, ang, d)), glow)


def w_axe(cv, h, ang, L=9, head=hx('b06a4a')):
    cv.paint(line(*polar(*h, ang, -2), *polar(*h, ang, L), 2), WOOD)
    a, b = polar(*h, ang, L - 4), polar(*h, ang, L)
    cv.paint(poly([a, polar(*a, ang + 90, 4), polar(*b, ang + 90, 5), b]), head)


def w_hammer(cv, h, ang, L=10, head=IRON, big=False):
    cv.paint(line(*polar(*h, ang, -3), *polar(*h, ang, L), 2), WOOD)
    t = polar(*h, ang, L)
    r = 4 if big else 3
    cv.paint(poly([polar(*polar(*t, ang + 90, r), ang, -2), polar(*polar(*t, ang + 90, r), ang, 2 + big),
                   polar(*polar(*t, ang - 90, r), ang, 2 + big), polar(*polar(*t, ang - 90, r), ang, -2)]), head, band=True)


def w_mace(cv, h, ang, L=8):
    cv.paint(line(*polar(*h, ang, -2), *polar(*h, ang, L), 2), WOOD)
    t = polar(*h, ang, L + 2)
    for a in range(0, 360, 60):
        cv.paint(line(*t, *polar(*t, ang + a, 4), 1), STEEL, shade=False)
    cv.paint(ell(*t, 2.2, 2.2), IRON)


def w_spear(cv, h, ang, L=17, tip=STEEL):
    cv.paint(line(*polar(*h, ang, -7), *polar(*h, ang, L - 3), 1), WOOD, shade=False)
    t = polar(*h, ang, L)
    cv.paint(poly([t, polar(*polar(*h, ang, L - 4), ang + 90, 2), polar(*polar(*h, ang, L - 4), ang - 90, 2)]), tip)


def w_dagger(cv, h, ang, blade=STEEL, curve=False):
    cv.paint(line(*h, *polar(*h, ang, 2), 1), WOOD_DK, rim=False, shade=False)
    if curve:
        cv.paint(arc(*polar(*h, ang, 1), 5, 5, ang - 60, ang + 30, 1), blade, shade=False)
    else:
        cv.paint(line(*polar(*h, ang, 2), *polar(*h, ang, 7), 1), blade, shade=False)


def w_claws(cv, h, ang, col=STEEL):
    for o in (-2, 0, 2):
        a = polar(*h, ang + 90, o * 0.7)
        cv.paint(line(*a, *polar(*a, ang, 4), 1), col, shade=False)


def w_bow(cv, h, drawn, wood=WOOD, string=CLOTH_W, arrow=True, big=8):
    cx, cy = h[0] - 5, h[1]
    a0, a1 = -72, 72
    cv.paint(arc(cx, cy, 6, big, a0, a1, 2), wood)
    top, bot = polar(cx, cy, a0, 0), None
    top = (cx + math.cos(math.radians(a0)) * 6, cy + math.sin(math.radians(a0)) * big)
    bot = (cx + math.cos(math.radians(a1)) * 6, cy + math.sin(math.radians(a1)) * big)
    pull = (h[0] - 7, h[1]) if drawn else (top[0], cy)
    cv.flat(line(*top, *pull, 1) | line(*pull, *bot, 1), string)
    if drawn and arrow:
        cv.flat(line(pull[0] + 1, cy, h[0] + 5, cy, 1), WOOD_DK)
        cv.flat({(h[0] + 5, cy), (h[0] + 6, cy), (h[0] + 5, cy - 1), (h[0] + 5, cy + 1)}, STEEL)
        cv.flat({(pull[0], cy - 1), (pull[0], cy + 1)}, E['red'])
    return pull


def w_staff(cv, h, ang=-82, up=13, down=7, top='orb', col=E['cyan'], wood=WOOD, glow=False):
    cv.paint(line(*polar(*h, ang, -down), *polar(*h, ang, up), 2), wood)
    t = polar(*h, ang, up + 2)
    if top == 'orb':
        cv.paint(ell(*t, 2.2 + glow, 2.2 + glow), col)
        cv.put(int(t[0]) - 1, int(t[1]) - 1, E['white'])
    elif top == 'crystal':
        cv.paint(poly([(t[0], t[1] - 4 - glow), (t[0] + 2 + glow, t[1]), (t[0], t[1] + 3), (t[0] - 2 - glow, t[1])]), col)
        cv.put(int(t[0]), int(t[1]) - 2, E['white'])
    elif top == 'skull':
        cv.paint(rrect(t[0] - 2, t[1] - 3, t[0] + 2, t[1] + 1, 1), BONE)
        cv.flat({P((t[0] - 1, t[1] - 1)), P((t[0] + 1, t[1] - 1))}, GHOST)
    elif top == 'sun':
        for a in range(0, 360, 45):
            cv.flat(line(*t, *polar(*t, a, 4 + glow), 1), GOLD)
        cv.paint(ell(*t, 2, 2), E['yellow'])
    elif top == 'seed':
        for a in (-150, -30, 90):
            cv.flat(arc(*polar(*t, a, 2), 2, 2, a, a + 180, 1), E['green_dk'])
        cv.paint(ell(*t, 1.6 + glow, 2 + glow), E['green'])
        cv.put(int(t[0]), int(t[1]) - 1, E['yellow'])
    elif top == 'totem':
        cv.paint(rrect(t[0] - 2, t[1] - 4, t[0] + 2, t[1] + 1, 1), WOOD_DK)
        cv.flat({P((t[0] - 1, t[1] - 2)), P((t[0] + 1, t[1] - 2))}, E['red'])
        cv.flat(line(t[0] + 2, t[1] + 1, t[0] + 3, t[1] + 4, 1), BONE)
    return t


# ---------------- khiên ----------------

def s_round(cv, c, r, col, rim=GOLD, boss=True):
    cv.paint(ell(*c, r, r + 1), rim)
    cv.paint(ell(*c, r - 1, r), col, rim=False)
    if boss:
        cv.paint(ell(*c, 1, 1), rim, shade=False)


def s_square(cv, c, col=IRON, rivet=BRONZE, w=4, h=5):
    m = rrect(c[0] - w, c[1] - h, c[0] + w - 1, c[1] + h, 1)
    cv.paint(m, col, band=True)
    for x, y in ((c[0] - w + 1, c[1] - h + 1), (c[0] + w - 2, c[1] - h + 1), (c[0] - w + 1, c[1] + h - 1), (c[0] + w - 2, c[1] + h - 1)):
        cv.put(x, y, rivet)


def s_kite(cv, c, col, rim=GOLD, emblem=None):
    x, y = c
    pts = [(x - 4, y - 5), (x + 4, y - 5), (x + 4, y + 1), (x, y + 7), (x - 4, y + 1)]
    cv.paint(poly(pts), rim)
    cv.paint(poly([(x - 3, y - 4), (x + 3, y - 4), (x + 3, y + 1), (x, y + 5), (x - 3, y + 1)]), col, rim=False)
    if emblem:
        cv.flat({(x, y - 2), (x - 1, y - 1), (x + 1, y - 1), (x, y), (x, y + 1)}, emblem)


def s_tower(cv, c, col=BRONZE, rim=GOLD):
    m = rrect(c[0] - 4, c[1] - 8, c[0] + 4, c[1] + 8, 2)
    cv.paint(m, rim)
    cv.paint(rrect(c[0] - 3, c[1] - 7, c[0] + 3, c[1] + 7, 2), col, rim=False, band=True)
    cv.flat(line(c[0], c[1] - 5, c[0], c[1] + 5, 1), rim)


# ---------------- thân người chibi ----------------

DEF = dict(H=33, bulk=1, skin=E['skin'], hair=WOOD_DK, top=E['blue_dk'], legs=LEATHER, boots=WOOD_DK,
           head='human', hat=None, beard=None, weapon=None, off=None, back=None, eye=E['navy'], arm=None,
           robe=None, belt=LEATHER, trim=None, float=0, glove=None)


def humanoid(spec, atk):
    s = dict(DEF)
    s.update(spec)
    cv = Canvas(48, 48)
    H, bulk = s['H'], s['bulk']
    base = 46 - s['float']
    top = base - H + 1
    hh = round(H * 0.40)
    hw = hh + 1 + s.get('headw', 0)
    lean = 2 if atk else 0
    cx = 21 + s.get('cx', 0)
    th = round(H * 0.30)
    tw = round(hw * 0.70) + bulk * 2
    tx0 = cx - tw // 2 + (lean + 1) // 2
    tx1 = tx0 + tw - 1
    hx0 = cx - hw // 2 + 1 + lean
    hx1 = hx0 + hw - 1
    hy0, hy1 = top, top + hh - 1
    ty0 = hy1 - 1
    ty1 = min(base - 3, ty0 + th)
    g = dict(cx=cx, hx0=hx0, hx1=hx1, hy0=hy0, hy1=hy1, hh=hh, hw=hw, tx0=tx0, tx1=tx1, ty0=ty0, ty1=ty1,
             base=base, atk=atk, lean=lean, th=th)
    arm = s['arm'] or s['top']
    glove = s['glove'] or s['skin']

    # tay
    bs, fs = (tx0 + 1, ty0 + 2), (tx1 - 1, ty0 + 2)
    bh = (tx0 - 2, ty0 + th - 3)
    fh = (tx1 + 2, ty0 + th - 3) if not atk else (tx1 + 4, ty0 + 3)
    wpn, off = s['weapon'], s['off']
    if off and wpn not in (None, 'bow'):
        bh = (tx0 - 1, ty0 + 3) if not atk else (tx0 + 2, ty0 - 1)
    if wpn == 'bow':
        fh = (tx1 + 4, ty0 + 4)
        bh = (fh[0] - 7, fh[1]) if atk else (tx0 - 1, ty0 + th - 2)
    if 'fh' in s:
        fh = (fh[0] + s['fh'][0], fh[1] + s['fh'][1])
    g.update(bh=bh, fh=fh)
    cv.features = (g, s)

    # sau lưng
    back = s['back'] or ()
    if isinstance(back, str):
        back = (back,)
    for b in back:
        BACK[b](cv, g, s)

    # tay sau + vũ khí tay sau (khi tay trước cầm khiên)
    back_weapon = off is not None and wpn not in (None, 'bow')
    if back_weapon:
        draw_weapon(cv, wpn, bh, s, g, back=True)
    cv.paint(line(*bs, *bh, 3), dark(arm, 0.2))
    cv.paint(ell(*bh, 1, 1), dark(glove, 0.15))

    # chân
    if not s['robe']:
        lw = max(3, (tw - 1) // 2)
        stride = 1 if atk else 0
        for i, (lx0, col) in enumerate(((tx0 + 1 - stride, dark(s['legs'], 0.25)), (tx1 - lw + stride, s['legs']))):
            cv.paint(rect(lx0, ty1, lx0 + lw - 1, base), col)
            cv.paint(rect(lx0, base - 2, lx0 + lw - 1 + (i == 1), base), s['boots'] if i else dark(s['boots'], 0.2))

    # thân
    if s['robe']:
        rb = s['robe']
        pts = [(tx0, ty0), (tx1, ty0), (tx1 + 3, base), (tx0 - 3, base)]
        m = cv.paint(poly(pts), rb, band=True)
        hem = {(x, y) for x, y in m if y >= base - 1}
        if s.get('tatter'):
            cv.erase({(x, y) for x, y in hem if (x + y) % 3 == 0} | {(x, base - 2) for x in range(0, 48) if x % 4 == 1 and (x, base - 2) in m and (x, base - 1) not in cv.p})
        elif s['trim']:
            cv.flat(hem, s['trim'])
    else:
        cv.paint(rrect(tx0, ty0, tx1, ty1, 1), s['top'], band=True)
    if s['trim'] and not s['robe']:
        cv.flat(rect((tx0 + tx1) // 2 + 1, ty0 + 1, (tx0 + tx1) // 2 + 2, ty1), s['trim'])
    if s['belt'] and not s['robe']:
        cv.flat(rect(tx0, ty1 - 1, tx1, ty1 - 1), s['belt'])
        cv.put((tx0 + tx1) // 2 + 1, ty1 - 1, GOLD)
    if 'chest' in s:
        s['chest'](cv, g, s)

    draw_head(cv, g, s)

    # tay trước + vũ khí
    if wpn == 'bow':
        pull = w_bow(cv, fh, atk, wood=s.get('bowc', WOOD))
    elif wpn and not back_weapon:
        draw_weapon(cv, wpn, fh, s, g, back=False)
    cv.paint(line(*fs, *fh, 3), arm)
    cv.paint(ell(*fh, 1, 1), glove)
    if wpn in ('claws',) and not back_weapon:
        w_claws(cv, (fh[0] + 1, fh[1]), -10 if atk else 30)
    if off:
        OFF[off](cv, g, s)
    if 'extra' in s:
        s['extra'](cv, g, s)
    cv.outline()
    return cv


def draw_weapon(cv, kind, h, s, g, back):
    atk = g['atk']
    if kind == 'sword':
        w_sword(cv, h, (-50 if atk else -120) if back else (-10 if atk else -60), L=s.get('blade', 10))
    elif kind == 'greatsword':
        w_greatsword(cv, h, -20 if atk else 95)
    elif kind == 'axe':
        w_axe(cv, h, (-40 if atk else -115) if back else (-30 if atk else -75))
    elif kind == 'hammer':
        w_hammer(cv, h, (-30 if atk else -110) if back else (10 if atk else -70), big=s.get('bighammer', False),
                 head=s.get('hammerc', IRON))
    elif kind == 'mace':
        w_mace(cv, h, (-50 if atk else -115) if back else (-70 if atk else -60))
    elif kind == 'spear':
        w_spear(cv, h, (-15 if atk else -80))
    elif kind == 'dagger2':
        w_dagger(cv, h, -10 if atk else 40, curve=True)
        w_dagger(cv, (g['bh'][0], g['bh'][1]), 170 if not atk else -30, curve=True)
    elif kind == 'claws':
        pass
    elif kind == 'bomb':
        c = (h[0] + 2, h[1] - 2) if not atk else (h[0] + 4, h[1] - 3)
        cv.paint(ell(*c, 2.4, 2.4), E['slate_dk'])
        cv.put(c[0] - 1, c[1] - 1, E['grey'])
        cv.flat(line(c[0] + 1, c[1] - 3, c[0] + 2, c[1] - 4, 1), WOOD)
        cv.flat({(c[0] + 3, c[1] - 5), (c[0] + 2, c[1] - 6), (c[0] + 4, c[1] - 6)}, E['yellow'])
        cv.put(c[0] + 3, c[1] - 6, E['orange'])
    elif kind in ('staff', 'lstaff'):
        w_staff(cv, h, -80 if not atk else -55, top=s.get('stafftop', 'orb'), col=s.get('orb', E['cyan']),
                glow=atk, up=s.get('up', 13))
    elif kind == 'wand':
        t = polar(*h, -60 if not atk else -10, 6)
        cv.paint(line(*h, *t, 1), E['green_dk'], shade=False)
        cv.paint(ell(*t, 1.6 + atk, 1.6 + atk), E['white'])
        cv.put(int(t[0]), int(t[1]), E['yellow'])
    elif kind == 'tablet':
        c = (h[0] + 1, h[1] - (6 if atk else 4))
        cv.paint(rrect(c[0] - 3, c[1] - 4, c[0] + 3, c[1] + 3, 1), IRON, band=True)
        cv.flat({(c[0], c[1] - 2), (c[0] - 1, c[1] - 1), (c[0] + 1, c[1] - 1), (c[0], c[1]), (c[0], c[1] + 1)},
                E['cyan'] if not atk else E['white'])
    elif kind == 'fist':
        col = E['orange'] if atk else s.get('wrap', CLOTH_W)
        cv.paint(ell(h[0] + 1, h[1], 2, 2), col)
        if atk:
            cv.flat({(h[0] + 3, h[1] - 2), (h[0] + 4, h[1]), (h[0] + 2, h[1] - 3)}, E['yellow'])


def draw_head(cv, g, s):
    hx0, hx1, hy0, hy1, hh, hw = g['hx0'], g['hx1'], g['hy0'], g['hy1'], g['hh'], g['hw']
    kind = s['head']
    skin = s['skin']
    if s.get('mane'):
        cv.paint(ell((hx0 + hx1) / 2 - 2, (hy0 + hy1) / 2 + 1, hw / 2 + 3, hh / 2 + 3), s['mane'])
        cv.flat({(hx0 - 3 + i * 3, hy1 + 2 - (i % 2)) for i in range(4)}, GOLD)
    if kind == 'elf' or s.get('ear') == 'elf':
        cv.paint(poly([(hx0 + 2, hy0 + hh * 0.42), (hx0 - 3, hy0 + 1), (hx0 + 3, hy0 + hh * 0.62)]), skin)
    if kind in ('beast', 'dragon', 'owl'):
        ears = s.get('ears', 'point')
        if ears == 'point':
            for ex in (hx0 + 1, hx0 + hw // 2 - 1):
                cv.paint(poly([(ex, hy0 + 2), (ex + 1, hy0 - 3), (ex + 4, hy0 + 1)]), dark(skin, 0.1))
                cv.put(ex + 1, hy0, s.get('earin', E['pink']))
        elif ears == 'round':
            for ex in (hx0 + 2, hx0 + hw // 2 + 1):
                cv.paint(ell(ex, hy0, 1.5, 1.5), dark(skin, 0.1))
        elif ears == 'horns':
            hc = s.get('hornc', BONE)
            cv.paint(line(hx0 + 2, hy0 + 2, hx0 - 2, hy0 - 2, 2) | {(hx0 - 3, hy0 - 3)}, hc)
            cv.paint(line(hx0 + 5, hy0 + 1, hx0 + 3, hy0 - 3, 2) | {(hx0 + 2, hy0 - 4)}, hc)
    head = rrect(hx0, hy0, hx1, hy1, 3)
    cv.paint(head, skin, band=True)
    my = hy0 + hh // 2
    eyes = [hx1 - 2, hx1 - 6]
    if kind in ('beast', 'dragon'):
        sl = s.get('snout', 3)
        muz = s.get('muzzle', light(skin, 0.3))
        cv.paint(rrect(hx1 - 2, my, hx1 + sl, my + 3, 1), muz)
        cv.put(hx1 + sl, my, E['navy'])
        if g['atk'] or s.get('fangs'):
            cv.flat({(hx1 + 1, my + 3), (hx1 + sl - 1, my + 3)}, E['white'])
        eyes = [hx1 - 3, hx1 - 7]
    if kind == 'owl':
        cv.paint(ell(hx1 - 3, my - 1, 2, 2), light(skin, 0.5), rim=False)
        cv.paint(ell(hx1 - 8, my - 1, 2, 2), light(skin, 0.5), rim=False)
        cv.flat({(hx1 + 1, my + 1), (hx1 + 1, my + 2), (hx1 + 2, my + 2)}, GOLD)
        cv.flat({(hx1 - 3, my - 1), (hx1 - 8, my - 1)}, E['navy'])
        eyes = []
    if kind == 'skull':
        for ex in eyes:
            cv.flat(rect(ex - 1, my - 1, ex, my + 1), E['navy'])
            cv.put(ex, my, s['eye'])
        cv.flat({(x, hy1 - 1) for x in range(hx1 - 6, hx1) if x % 2 == 0}, E['navy'])
        cv.put(hx1, my + 2, E['navy'])
    elif eyes:
        ey = my + (0 if kind in ('beast', 'dragon') else 1)
        for ex in eyes:
            cv.flat({(ex, ey), (ex, ey + 1)}, s['eye'])
        if s.get('blush'):
            cv.put(hx1 - 1, ey + 3, E['pink'])
    if 'paint' in s:
        cv.flat({(hx1 - 5, my + 2), (hx1 - 4, my + 3), (hx1 - 6, my + 3)}, s['paint'])
    if s.get('mask'):
        cv.paint(rect(hx1 - 7, my + 2, hx1 + 1, hy1), s['mask'])
    if s['beard']:
        long = s.get('beardlen', 3)
        m = poly([(hx0 + hw * 0.32, my + 1), (hx1 + 1, my + 2), (hx1, hy1 + long - 1), (hx0 + hw * 0.62, hy1 + long + 1),
                  (hx0 + hw * 0.3, hy1 + 1)])
        cv.paint(m, s['beard'])
        cv.flat({(hx1 - 3, my + 3), (hx1 - 2, my + 3)}, dark(s['beard'], 0.35))
    if s['hair'] and s['hat'] not in ('helm_full', 'hood', 'helm_round') and kind in ('human', 'elf', 'dwarf'):
        m = rect(hx0, hy0, hx1, hy0 + 2) | rect(hx0, hy0, hx0 + 3, hy0 + hh * 0.72) | {(hx1 - 1, hy0 + 3), (hx0 + 4, hy0 + 3)}
        cv.paint(m & rrect(hx0 - 1, hy0, hx1, hy1, 3) | rect(hx0 + 1, hy0 - 1, hx1 - 2, hy0 - 1), s['hair'])
    if s['hat']:
        HATS[s['hat']](cv, g, s)


# ---------------- mũ ----------------

def hat_helm_open(cv, g, s):
    hx0, hx1, hy0, hh = g['hx0'], g['hx1'], g['hy0'], g['hh']
    col = s.get('helmc', STEEL)
    m = rrect(hx0 - 1, hy0 - 1, hx1 + 1, hy0 + hh * 0.42, 3) | rect(hx0 - 1, hy0 + 2, hx0 + 3, g['hy1'] - 2)
    cv.paint(m, col, band=True)
    if s.get('plume'):
        cv.paint(arc(hx0 + 3, hy0 + 2, 5, 5, 180, 290, 2), s['plume'])
    if s.get('crest'):
        cv.paint(arc(hx0 + hw_(g) // 2, hy0 + 3, 5, 5, 200, 340, 2), s['crest'])
    if s.get('horned'):
        hc = s.get('hornc', BONE)
        cv.paint(line(hx0 + 1, hy0, hx0 - 3, hy0 - 4, 2), hc)
        cv.paint(line(hx1 - 1, hy0, hx1 + 1, hy0 - 4, 2), hc)


def hw_(g):
    return g['hw']


def hat_helm_full(cv, g, s):
    hx0, hx1, hy0, hy1, hh = g['hx0'], g['hx1'], g['hy0'], g['hy1'], g['hh']
    col = s.get('helmc', STEEL)
    cv.paint(rrect(hx0 - 1, hy0 - 1, hx1 + 1, hy1, 3), col, band=True)
    my = hy0 + hh // 2
    cv.flat(rect(hx1 - 7, my, hx1 + 1, my + 1), E['navy'])
    if s.get('visor'):
        cv.flat({(hx1 - 2, my), (hx1 - 6, my)}, s['visor'])
    if s.get('horned'):
        hc = s.get('hornc', BONE)
        cv.paint(line(hx0 + 1, hy0 + 1, hx0 - 3, hy0 - 4, 2) | {(hx0 - 3, hy0 - 6)}, hc)
        cv.paint(line(hx1 - 2, hy0, hx1 + 1, hy0 - 5, 2) | {(hx1 + 2, hy0 - 6)}, hc)
    if s.get('plume'):
        cv.paint(arc(hx0 + 3, hy0 + 2, 5, 5, 180, 290, 2), s['plume'])


def hat_helm_round(cv, g, s):
    hx0, hx1, hy0, hh = g['hx0'], g['hx1'], g['hy0'], g['hh']
    col = s.get('helmc', IRON)
    cv.paint(rrect(hx0, hy0 - 2, hx1, hy0 + hh * 0.38, 4), col, band=True)
    cv.paint(rect(hx0 - 1, hy0 + hh * 0.38, hx1 + 1, hy0 + hh * 0.38 + 1), dark(col, 0.2))
    cv.put((hx0 + hx1) // 2, hy0 - 2, BRONZE)


def hat_halfhelm(cv, g, s):
    hx0, hx1, hy0 = g['hx0'], g['hx1'], g['hy0']
    cv.paint(rrect(hx0, hy0 - 1, hx1 - 3, hy0 + 3, 2), s.get('helmc', hx('9a6a4a')), band=True)


def hat_cap(cv, g, s):
    hx0, hx1, hy0 = g['hx0'], g['hx1'], g['hy0']
    col = s.get('capc', E['blue_dk'])
    cv.paint(rrect(hx0 - 1, hy0 - 2, hx1 + 2, hy0 + 2, 2), col, band=True)
    cv.paint(arc(hx0 - 1, hy0 + 1, 6, 5, 200, 280, 2), s.get('feather', E['red']))


def hat_hood(cv, g, s):
    hx0, hx1, hy0, hy1, hh = g['hx0'], g['hx1'], g['hy0'], g['hy1'], g['hh']
    col = s.get('hoodc', E['green_dk'])
    outer = rrect(hx0 - 2, hy0 - 2, hx1 + 1, hy1 + 1, 4) | poly([(hx0 - 2, hy0 + 2), (hx0 - 6, hy0 + hh * 0.5), (hx0 - 2, hy1)])
    face = rrect(hx0 + hh * 0.42, hy0 + 2, hx1 + 2, hy1, 2)
    cv.paint(outer - face, col, band=True)
    if s.get('shadowface'):
        cv.flat(face & rect(hx0, hy0, hx1, hy1), E['slate_dk'])
        my = hy0 + hh // 2 + 1
        cv.flat({(hx1 - 2, my), (hx1 - 5, my)}, s['eye'])


def hat_wizard(cv, g, s):
    hx0, hx1, hy0 = g['hx0'], g['hx1'], g['hy0']
    col = s.get('hatc', E['blue_dk'])
    cv.paint(poly([(hx0 - 1, hy0 + 2), (hx1 + 2, hy0 + 2), (hx0 + 4, hy0 - 10), (hx0 - 2, hy0 - 12)]), col, band=True)
    cv.paint(rect(hx0 - 3, hy0 + 2, hx1 + 3, hy0 + 3), dark(col, 0.15))
    cv.flat({(hx0 + 4, hy0 - 3), (hx0 + 2, hy0 - 7), (hx0 + 7, hy0)}, GOLD)


def hat_crown(cv, g, s):
    hx0, hx1, hy0 = g['hx0'], g['hx1'], g['hy0']
    col = s.get('crownc', GOLD)
    m = rect(hx0 + 1, hy0 - 1, hx1 - 1, hy0 + 1)
    for x in range(hx0 + 1, hx1, 3):
        m |= {(x, hy0 - 2), (x, hy0 - 3)}
    cv.paint(m, col)
    cv.put((hx0 + hx1) // 2, hy0, s.get('gem', E['red']))


def hat_circlet(cv, g, s):
    hx0, hx1, hy0 = g['hx0'], g['hx1'], g['hy0']
    cv.flat(rect(hx0 + 1, hy0 + 2, hx1, hy0 + 2), GOLD)
    cv.put(hx1 - 2, hy0 + 2, E['cyan'])


def hat_antlers(cv, g, s):
    hx0, hx1, hy0, hy1, hh = g['hx0'], g['hx1'], g['hy0'], g['hy1'], g['hh']
    for bx, d in ((hx0 + 2, -1), (hx1 - 3, 1)):
        cv.paint(line(bx, hy0 + 1, bx + d * 4, hy0 - 7, 2), WOOD)
        cv.paint(line(bx + d * 2, hy0 - 3, bx + d * 6, hy0 - 4, 1), WOOD, shade=False)
        cv.paint(line(bx + d * 3, hy0 - 5, bx + d * 1, hy0 - 9, 1), WOOD, shade=False)
    mask = rrect(hx0 + 2, hy0 + 1, hx1 + 1, hy1 - 1, 3)
    cv.paint(mask, hx('d9b483'), band=True)
    my = hy0 + hh // 2
    cv.flat({(hx1 - 2, my), (hx1 - 6, my), (hx1 - 2, my + 1), (hx1 - 6, my + 1)}, E['green'])


def hat_goggles(cv, g, s):
    hx0, hx1, hy0 = g['hx0'], g['hx1'], g['hy0']
    cv.paint(rrect(hx0 - 1, hy0 - 1, hx1, hy0 + 2, 2), LEATHER)
    for gx in (hx1 - 2, hx1 - 6):
        cv.paint(ell(gx, hy0 + 1, 1.4, 1.4), BRONZE)
        cv.put(gx, hy0 + 1, E['cyan'])


def hat_bonecrown(cv, g, s):
    hx0, hx1, hy0 = g['hx0'], g['hx1'], g['hy0']
    m = rect(hx0 + 1, hy0, hx1 - 1, hy0 + 1)
    for x in range(hx0 + 1, hx1, 2):
        m.add((x, hy0 - 1 - (x % 4 == 1) * 2))
        m.add((x, hy0 - 1))
    cv.paint(m, BONE)


HATS = dict(helm_open=hat_helm_open, helm_full=hat_helm_full, helm_round=hat_helm_round, halfhelm=hat_halfhelm,
            cap=hat_cap, hood=hat_hood, wizard=hat_wizard, crown=hat_crown, circlet=hat_circlet,
            antlers=hat_antlers, goggles=hat_goggles, bonecrown=hat_bonecrown)


# ---------------- sau lưng ----------------

def b_cape(cv, g, s):
    col = s.get('capec', E['red_dk'])
    tx0, ty0, base = g['tx0'], g['ty0'], g['base']
    flare = 3 if g['atk'] else 0
    pts = [(tx0 + 1, ty0), (tx0 + 5, ty0), (tx0 + 3, base - 1), (tx0 - 5 - flare, base - 1), (tx0 - 2 - flare, ty0 + 6)]
    m = cv.paint(poly(pts), col, band=True)
    if s.get('tatter'):
        cv.erase({(x, y) for x, y in m if y >= base - 2 and x % 3 == 0})
    if s.get('collar'):
        cv.paint(poly([(tx0, ty0 + 1), (tx0 - 2, ty0 - 5), (tx0 + 3, ty0 - 1)]), col)


def b_quiver(cv, g, s):
    tx0, ty0 = g['tx0'], g['ty0']
    cv.paint(line(tx0 - 1, ty0 + 8, tx0 + 2, ty0 - 2, 3), LEATHER)
    cv.flat({(tx0 + 2, ty0 - 4), (tx0 + 3, ty0 - 3), (tx0 + 4, ty0 - 4), (tx0 + 1, ty0 - 3)}, s.get('fletch', CLOTH_W))


def b_tail(cv, g, s):
    tx0, ty1, base = g['tx0'], g['ty1'], g['base']
    col = s.get('tailc', s['skin'])
    w = s.get('tailw', 3)
    up = s.get('tailup', 0) or (4 if g['atk'] and s.get('tailflick') else 0)
    m = arc(tx0 - 1, ty1 - 3 - up, 6, 6 + up, 60, 200, w)
    cv.paint(m, col)
    if s.get('tailtip'):
        tip = arc(tx0 - 1, ty1 - 3 - up, 6, 6 + up, 175, 200, w)
        cv.paint(tip, s['tailtip'])


def b_wings_leaf(cv, g, s):
    tx0, ty0 = g['tx0'], g['ty0']
    spread = 2 if g['atk'] else 0
    col = s.get('wingc', E['green'])
    cv.paint(ell(tx0 - 3 - spread, ty0 - 2 - spread, 3, 5), col)
    cv.paint(ell(tx0 - 1, ty0 + 4, 2, 3), dark(col, 0.2))


def b_wings_blade(cv, g, s):
    tx0, ty0 = g['tx0'], g['ty0']
    col = s.get('wingc', E['purple'])
    sp = 4 if g['atk'] else 0
    cv.paint(poly([(tx0 + 2, ty0 + 2), (tx0 - 6 - sp, ty0 - 9 - sp), (tx0 - 3, ty0 + 1), (tx0 - 8 - sp, ty0 - 3)]), col)
    cv.paint(poly([(tx0 + 3, ty0 + 2), (tx0 - 2, ty0 - 10 - sp), (tx0 + 1, ty0 - 1)]), dark(col, 0.25))


def b_wings_small(cv, g, s):
    tx0, ty0 = g['tx0'], g['ty0']
    col = s.get('wingc', E['red'])
    cv.paint(poly([(tx0 + 1, ty0 + 1), (tx0 - 5, ty0 - 5), (tx0 - 4, ty0 + 3)]), col)


BACK = dict(cape=b_cape, quiver=b_quiver, tail=b_tail, wings_leaf=b_wings_leaf, wings_blade=b_wings_blade,
            wings_small=b_wings_small)


# ---------------- tay trước cầm ----------------

def o_round(cv, g, s):
    c = (g['tx1'] + (3 if g['atk'] else 1), g['ty0'] + g['th'] // 2 + 1)
    s_round(cv, c, s.get('shr', 4), s.get('shc', E['blue']), s.get('shrim', GOLD))


def o_square(cv, g, s):
    c = (g['tx1'] + (3 if g['atk'] else 1), g['ty0'] + g['th'] // 2 + 1)
    s_square(cv, c, s.get('shc', IRON))


def o_kite(cv, g, s):
    c = (g['tx1'] + (3 if g['atk'] else 1), g['ty0'] + g['th'] // 2)
    s_kite(cv, c, s.get('shc', E['red']), s.get('shrim', GOLD), s.get('emblem'))


def o_tower(cv, g, s):
    c = (g['tx1'] + (3 if g['atk'] else 1), g['ty0'] + g['th'] // 2 + 1)
    s_tower(cv, c, s.get('shc', BRONZE))


def o_buckler(cv, g, s):
    c = (g['tx1'] + (2 if g['atk'] else 0), g['ty0'] + g['th'] // 2 + 2)
    s_round(cv, c, 3, s.get('shc', BRONZE), GOLD)


def o_book(cv, g, s):
    c = (g['tx1'] + 1, g['ty0'] + g['th'] // 2 + 1)
    cv.paint(rrect(c[0] - 2, c[1] - 3, c[0] + 3, c[1] + 2, 1), E['red_dk'])
    cv.flat(rect(c[0] - 1, c[1] - 2, c[0] + 2, c[1] - 2), GOLD)


OFF = dict(round=o_round, square=o_square, kite=o_kite, tower=o_tower, buckler=o_buckler, book=o_book)


# ---------------- dáng riêng ----------------

def dragon(atk, scale, body, belly, horn=GOLD, wing=None, mane=None, pearl=False, eye=E['navy'], sit=False):
    cv = Canvas(48, 48)
    s = scale
    base = 46
    cx = 20
    wing = wing or dark(body, 0.25)
    # đuôi
    cv.paint(arc(cx - 6 * s, base - 6 * s, 7 * s, 5 * s, 60, 200, max(2, int(3 * s))), body)
    # cánh
    sp = 3 if atk else 0
    cv.paint(poly([(cx - 1, base - 13 * s), (cx - 9 * s - sp, base - 22 * s - sp), (cx - 5 * s, base - 12 * s),
                   (cx - 11 * s - sp, base - 15 * s)]), wing)
    # thân
    by = base - 8 * s
    cv.paint(ell(cx, by, 7 * s, 8 * s), body, band=True)
    cv.paint(ell(cx + 3 * s, by + 1 * s, 3.5 * s, 6 * s), belly, rim=False)
    for y in range(int(by - 4 * s), int(by + 6 * s), 2):
        cv.put(int(cx + 3 * s), y, dark(belly, 0.25))
    # chân
    for lx in (cx - 4 * s, cx + 3 * s):
        cv.paint(rrect(lx - 1.5 * s, base - 3 * s, lx + 1.5 * s, base, 1), dark(body, 0.12))
    # đầu
    hx, hy = cx + 5 * s + (2 if atk else 0), base - 18 * s
    if mane:
        cv.paint(ell(hx - 3 * s, hy + 1, 5 * s, 6 * s), mane)
    cv.paint(line(hx - 2 * s, hy - 3 * s, hx - 6 * s, hy - 8 * s, 2) | {P((hx - 7 * s, hy - 9 * s))}, horn)
    cv.paint(line(hx + 1 * s, hy - 4 * s, hx - 1 * s, hy - 9 * s, 2), horn)
    cv.paint(ell(hx, hy, 5 * s, 4.5 * s), body, band=True)
    cv.paint(rrect(hx + 2 * s, hy - 1 * s, hx + 8 * s, hy + 3 * s, 2), body, band=True)
    if atk:
        cv.paint(rect(hx + 3 * s, hy + 2 * s, hx + 8 * s, hy + 3 * s), E['red_dk'], shade=False)
    cv.put(int(hx + 7 * s), int(hy - 1 * s + 1), E['navy'])
    cv.flat({P((hx + 1 * s, hy - 1 * s)), P((hx + 1 * s, hy - 1 * s + 1))}, eye)
    if mane:
        cv.flat(line(hx + 7 * s, hy + 2 * s, hx + 12 * s, hy + 5 * s, 1), mane)
    # tay trước
    ah = (cx + 6 * s + (3 if atk else 0), by - 1 * s - (3 if atk and pearl else 0))
    cv.paint(line(cx + 2 * s, by - 3 * s, *ah, max(2, int(2 * s))), body)
    if pearl:
        cv.paint(ell(ah[0] + 1, ah[1] - 2, 2 + atk, 2 + atk), E['white'], hi=E['white'], lo=E['grey_lt'])
    cv.outline()
    if atk and not pearl:
        c = (hx + 11 * s, hy + 2 * s)
        cv.flat(ell(*c, 2.5, 2), E['orange'])
        cv.flat(ell(c[0] + 1, c[1], 1.4, 1.2), E['yellow'])
        cv.flat({P((c[0] - 3, c[1])), P((c[0] - 4, c[1] - 1))}, E['orange'])
    return cv


def treant(atk):
    cv = Canvas(48, 48)
    bark, bark_dk, moss = hx('8a5a3a'), hx('5e3a28'), E['green_dk']
    base = 46
    for lx in (15, 24):
        cv.paint(poly([(lx, base - 8), (lx + 5, base - 8), (lx + 6, base), (lx - 1, base)]), bark_dk)
    cv.paint(line(14, 22, 9 if not atk else 11, 34, 4), bark_dk)
    cv.paint(ell(9 if not atk else 11, 35, 2.5, 2.5), bark_dk)
    cv.paint(rrect(12, 16, 30, 39, 4), bark, band=True)
    for y in (22, 27, 32):
        cv.flat(line(16, y, 19, y + 1, 1), bark_dk)
    cv.flat(line(25, 24, 27, 30, 1), bark_dk)
    cv.paint(ell(15, 16, 5, 3) | ell(28, 16, 4, 3), moss)
    cv.paint(ell(21, 11, 6, 4) | ell(16, 10, 3, 3) | ell(26, 9, 3, 3), E['green'])
    cv.put(19, 9, E['yellow'])
    cv.flat({(25, 22), (25, 23), (21, 22), (21, 23)}, GOLD)
    fist = (35, 28) if not atk else (40, 22)
    cv.paint(line(28, 21, *fist, 4), bark)
    cv.paint(ell(fist[0] + 1, fist[1], 3, 3), bark, band=True)
    cv.outline()
    return cv


def wolf(atk, fur=hx('8b8f9e')):
    cv = Canvas(48, 48)
    base = 46
    lunge = 3 if atk else 0
    cv.paint(arc(10, 30, 6, 6, 150, 260, 3), dark(fur, 0.1))
    for lx, d in ((13, -lunge), (17, 0), (28, lunge), (32, lunge)):
        cv.paint(rect(lx + d // 2, 34, lx + 2 + d // 2, base), dark(fur, 0.18 if lx in (17, 32) else 0.05))
    cv.paint(ell(22 + lunge // 2, 31, 11, 5.5), fur, band=True)
    cv.flat({(x, 26) for x in range(14, 28, 3)} | {(x, 27) for x in range(15, 28, 3)}, dark(fur, 0.3))
    hx_, hy = 34 + lunge, 26 - (2 if atk else 0)
    cv.paint(poly([(hx_ - 4, hy - 2), (hx_ - 3, hy - 7), (hx_ - 1, hy - 3)]), dark(fur, 0.15))
    cv.paint(ell(hx_, hy, 4.5, 4), fur, band=True)
    cv.paint(rrect(hx_ + 2, hy, hx_ + 8, hy + 3, 1), light(fur, 0.15))
    cv.put(hx_ + 8, hy, E['navy'])
    cv.put(hx_ + 1, hy - 1, E['yellow'])
    if atk:
        cv.flat(rect(hx_ + 3, hy + 3, hx_ + 8, hy + 4), E['red_dk'])
        cv.flat({(hx_ + 4, hy + 3), (hx_ + 7, hy + 3)}, E['white'])
    cv.outline()
    return cv


def slime(atk):
    cv = Canvas(48, 48)
    g, base = E['green'], 46
    if atk:
        m = ell(26, base - 9, 11, 7)
    else:
        m = ell(23, base - 11, 11, 11) & rect(0, 0, 47, base)
        m |= rect(13, base - 3, 33, base) & ell(23, base - 6, 12, 7)
    cv.paint(m, g, band=True)
    x0, y0, x1, y1 = bbox(m)
    cv.flat(rect(x0 + 3, y0 + 2, x0 + 5, y0 + 3), E['white'])
    ey = (y0 + y1) // 2
    cv.flat({(x1 - 4, ey), (x1 - 4, ey + 1), (x1 - 8, ey), (x1 - 8, ey + 1)}, E['navy'])
    cv.flat({(x1 - 7, ey + 3), (x1 - 6, ey + 4), (x1 - 5, ey + 3)}, E['green_dkr'])
    cv.outline()
    return cv


def golem(atk):
    cv = Canvas(48, 48)
    st, st_dk, moss, glow = hx('9a9a8e'), hx('6c6c66'), E['green_dk'], E['cyan']
    base = 46
    cv.paint(rrect(13, 36, 19, base, 2) | rrect(25, 36, 31, base, 2), st_dk, band=True)
    lf = (7, 30) if not atk else (9, 8)
    cv.paint(line(14, 18, *lf, 5), st_dk)
    cv.paint(rrect(lf[0] - 4, lf[1] - 3, lf[0] + 3, lf[1] + 4, 2), st_dk, band=True)
    cv.paint(rrect(9, 13, 35, 38, 5), st, band=True)
    cv.paint(ell(14, 15, 4, 2) | ell(30, 34, 3, 2), moss)
    cv.flat(line(20, 22, 24, 30, 1) | line(24, 30, 22, 35, 1), glow)
    cv.paint(rrect(19, 3, 33, 14, 3), st, band=True)
    cv.paint(ell(22, 4, 3, 1.5), moss)
    cv.flat(line(28, 8, 31, 8, 1) | line(23, 8, 25, 8, 1), glow)
    rf = (40, 27) if not atk else (36, 6)
    cv.paint(line(32, 18, *rf, 5), st)
    cv.paint(rrect(rf[0] - 4, rf[1] - 3, rf[0] + 4, rf[1] + 4, 2), st, band=True)
    cv.outline()
    return cv


def gunner(atk):
    cv = humanoid(dict(H=32, bulk=3, head='dwarf', headw=1, hat='goggles', beard=STEEL, beardlen=6, top=BRONZE,
                       arm=BRONZE, legs=LEATHER, cx=-4, fh=(1, 2)), atk)
    base = 46
    cv.paint(ell(31, base - 3, 3, 3) | ell(40, base - 3, 3, 3), WOOD_DK)
    cv.put(31, base - 3, BRONZE)
    cv.put(40, base - 3, BRONZE)
    cv.paint(rect(28, base - 8, 43, base - 6), WOOD)
    rec = -1 if atk else 0
    cv.paint(poly([(27 + rec, base - 15), (44 + rec, base - 17), (45 + rec, base - 11), (28 + rec, base - 9)]), hx('c9a14a'), band=True)
    cv.flat(line(32 + rec, base - 16, 32 + rec, base - 9, 1) | line(39 + rec, base - 17, 39 + rec, base - 10, 1), BRONZE)
    cv.outline()
    if atk:
        cv.flat(ell(46, base - 14, 1.5, 3), E['yellow'])
        cv.put(46, base - 14, E['white'])
    return cv


# ---------------- danh sách tướng ----------------

def chest_ribs(cv, g, s):
    tx0, tx1, ty0, ty1 = g['tx0'], g['tx1'], g['ty0'], g['ty1']
    for y in range(ty0 + 2, ty1 - 1, 2):
        cv.flat(rect(tx0 + 1, y, tx1 - 1, y), dark(BONE, 0.45))
    cv.flat(rect((tx0 + tx1) // 2, ty0 + 1, (tx0 + tx1) // 2, ty1), dark(BONE, 0.3))


def chest_necklace(cv, g, s):
    for i, x in enumerate(range(g['tx0'] + 2, g['tx1'] - 1, 2)):
        cv.put(x, g['ty0'] + 2 + (i % 2), BONE)


def chest_sash(cv, g, s):
    cv.flat(line(g['tx0'] + 1, g['ty0'] + 1, g['tx1'] - 1, g['ty1'] - 2, 2), E['blue'])


def chest_apron(cv, g, s):
    cv.paint(rect(g['tx0'] + 2, g['ty0'] + 3, g['tx1'] - 1, g['ty1'] + 2), LEATHER, band=True)
    cv.flat({(g['tx0'] + 3, g['ty1'] - 1), (g['tx1'] - 2, g['ty1'] - 1)}, GOLD)


def chest_runes(cv, g, s):
    cv.flat({(g['tx0'] + 2, g['ty0'] + 3), (g['tx1'] - 2, g['ty0'] + 5), (g['tx0'] + 3, g['ty1'] - 3)}, E['pink_dk'])


def chest_stars(cv, g, s):
    cv.flat({(g['tx0'] + 1, g['ty0'] + 4), (g['tx1'], g['ty0'] + 8), (g['tx0'] + 3, g['ty1'] + 4)}, GOLD)


def extra_smoke(cv, g, s):
    pass


def extra_wisp(cv, g, s):
    x, y = g['fh'][0] + 5, g['fh'][1] - 12 - (2 if g['atk'] else 0)
    r = 2.2 if g['atk'] else 1.5
    cv.paint(ell(x, y, r, r), E['cyan'], hi=E['white'])


def extra_vines(cv, g, s):
    cv.flat({(g['tx1'] + 1, g['ty0'] + 4), (g['tx1'] + 2, g['ty0'] + 5), (g['tx0'] - 2, g['ty0'] + 6)}, E['green'])
    if g['atk']:
        cv.flat(arc(g['cx'], g['ty0'] + 6, 12, 9, 200, 340, 1), E['green'])


def extra_runeglow(cv, g, s):
    if g['atk']:
        x, y = g['fh']
        cv.flat({(x + 6, y - 1), (x + 7, y + 1), (x + 5, y + 2), (x + 8, y - 2)}, E['orange'])


def extra_lichcast(cv, g, s):
    if g['atk']:
        x, y = g['fh']
        cv.flat(ell(x + 4, y - 1, 1.5, 1.5) | {(x + 7, y - 2), (x + 8, y)}, GHOST)


def extra_claws_back(cv, g, s):
    w_claws(cv, (g['bh'][0] - 1, g['bh'][1]), 120 if not g['atk'] else 10)


ROSTER = {
    'shield_knight': dict(H=33, bulk=1, top=STEEL, arm=STEEL, trim=E['blue'], legs=IRON, boots=DIRON, hat='helm_open',
                          plume=E['blue'], hair=None, weapon='sword', off='round', shc=E['blue'], glove=IRON),
    'royal_archer': dict(H=33, top=E['blue_dk'], trim=GOLD, legs=LEATHER, hat='cap', hair=WOOD, weapon='bow',
                         back='quiver', arm=LEATHER),
    'sprite': dict(H=25, float=5, bulk=0, top=E['pink'], robe=E['pink'], trim=E['white'], hair=E['green'],
                   weapon='wand', back='wings_leaf', blush=True, ear='elf'),
    'skeleton': dict(H=33, skin=BONE, head='skull', eye=E['pink_dk'], top=BONE, arm=BONE, legs=BONE, boots=BONE, belt=None,
                     hat='halfhelm', weapon='axe', off='round', shc=WOOD, shrim=WOOD_DK, chest=chest_ribs, hair=None, glove=BONE),
    'whelp': None,
    'panther': dict(H=34, skin=hx('3a3550'), head='beast', top=hx('3a3550'), arm=hx('3a3550'), legs=LEATHER,
                    boots=hx('3a3550'), muzzle=hx('504866'), eye=E['yellow'], paint=E['red'], belt=E['red_dk'],
                    weapon='claws', chest=chest_necklace, extra=extra_claws_back, back='tail', tailw=2, hair=None),
    'dwarf_guard': dict(H=30, bulk=3, head='dwarf', headw=1, hat='helm_round', beard=E['orange_dk'], beardlen=5,
                        top=IRON, arm=IRON, legs=LEATHER, weapon='hammer', off='square', hair=None),
    'saboteur': dict(H=30, bulk=2, head='dwarf', headw=1, hat='goggles', beard=E['slate_dk'], beardlen=2, top=LEATHER,
                     arm=E['skin'], legs=hx('5a4a3a'), weapon='bomb', chest=chest_apron, hair=None),
    'court_mage': dict(H=36, bulk=1, robe=E['blue_dk'], top=E['blue_dk'], trim=GOLD, hat='wizard', beard=E['white'],
                       beardlen=6, hair=None, weapon='staff', stafftop='crystal', orb=E['cyan'], chest=chest_stars),
    'elf_ranger': dict(H=36, head='elf', hat='hood', hoodc=E['green_dk'], top=E['green_dkr'], arm=E['green_dkr'],
                       legs=LEATHER, weapon='bow', bowc=hx('c08a4a'), hair=E['yellow'], back='cape', capec=E['green_dk']),
    'treant': None,
    'bone_archer': dict(H=34, skin=BONE, head='skull', eye=GHOST, hat='hood', hoodc=E['purple'], top=BONE, arm=BONE,
                        legs=BONE, boots=BONE, belt=None, chest=chest_ribs, weapon='bow', bowc=BONE, back='quiver',
                        fletch=BONE, glove=BONE),
    'drake_knight': dict(H=35, bulk=2, top=E['red'], arm=E['red'], legs=E['red_dk'], boots=DIRON, hat='helm_open',
                         helmc=E['red_dk'], horned=True, hornc=GOLD, hair=None, weapon='spear', off='kite',
                         shc=E['red'], emblem=GOLD, back='tail', tailc=E['red']),
    'werewolf': dict(H=37, bulk=3, skin=hx('8b8f9e'), head='beast', top=hx('8b8f9e'), arm=hx('8b8f9e'), legs=LEATHER,
                     boots=hx('6c707e'), eye=E['yellow'], fangs=True, weapon='claws', extra=extra_claws_back,
                     back='tail', tailw=4, belt=None, hair=None, snout=4),
    'rune_priest': dict(H=33, bulk=2, head='dwarf', headw=1, robe=IRON, top=IRON, beard=E['white'], beardlen=7,
                        hair=E['white'], weapon='tablet', trim=BRONZE),
    'gladiator': dict(H=38, bulk=3, top=E['skin'], arm=E['skin'], chest=chest_sash, legs=LEATHER, hat='helm_open',
                      helmc=BRONZE, crest=E['red'], hair=None, weapon='mace', off='buckler'),
    'night_blade': dict(H=37, head='elf', top=E['green_dkr'], arm=E['green_dkr'], legs=E['teal_dk'], boots=E['slate_dk'],
                        mask=E['slate'], hair=STEEL, weapon='dagger2', belt=STEEL, back='cape', capec=E['teal_dk']),
    'vampire': dict(H=38, skin=hx('dcd4e4'), top=E['navy'], arm=E['navy'], legs=E['navy'], boots=E['slate_dk'],
                    hair=E['navy'], eye=E['red'], trim=E['red_dk'], back='cape', capec=E['red_dk'], collar=True,
                    weapon='claws', belt=None),
    'dragonborn': dict(H=38, bulk=3, skin=E['red'], head='dragon', ears='horns', hornc=GOLD, top=E['red'], arm=E['red'],
                       muzzle=E['tan'], legs=E['red_dk'], boots=E['red_dk'], weapon='fist', back='tail',
                       tailc=E['red'], belt=GOLD, hair=None),
    'fox_archer': dict(H=36, skin=E['orange'], head='beast', top=LEATHER, arm=E['orange'], legs=LEATHER,
                       muzzle=E['white'], trim=E['green'], weapon='bow', back='tail', tailc=E['orange'], tailw=4,
                       tailtip=E['white'], tailflick=True, hair=None),
    'shaman': dict(H=37, skin=hx('9a7656'), head='owl', ears=None, robe=hx('7a5236'), top=hx('7a5236'), trim=BONE,
                   weapon='staff', stafftop='totem', extra=extra_wisp, hair=None, up=15),
    'high_priestess': dict(H=40, robe=CLOTH_W, top=CLOTH_W, trim=GOLD, hair=E['yellow'], hat='circlet', back='cape',
                           capec=E['blue_dk'], weapon='staff', stafftop='sun', off='book', up=15),
    'death_knight': dict(H=41, bulk=3, top=hx('4a4d6a'), arm=hx('4a4d6a'), legs=hx('3a3d58'), boots=E['slate_dk'],
                         hat='helm_full', helmc=hx('4a4d6a'), visor=GHOST, horned=True, hornc=BONE,
                         back='cape', capec=E['purple'], tatter=True, weapon='greatsword', chest=chest_runes,
                         hair=None, glove=hx('4a4d6a'), belt=E['purple']),
    'lich': dict(H=40, float=3, skin=BONE, head='skull', eye=GHOST, robe=E['purple'], top=E['purple'], tatter=True,
                 hat='bonecrown', weapon='staff', stafftop='skull', extra=extra_lichcast, hair=None, glove=BONE),
    'shadow_drake': dict(H=40, bulk=2, skin=hx('3d2f5a'), head='dragon', ears='horns', hornc=E['pink_dk'],
                         top=hx('3d2f5a'), arm=hx('3d2f5a'), legs=hx('3d2f5a'), boots=hx('2a2040'),
                         muzzle=hx('5a4a7a'), eye=E['magenta'], weapon='claws', extra=extra_claws_back,
                         back=('tail', 'wings_blade'), tailc=hx('3d2f5a'), belt=None, hair=None, snout=4),
    'runesmith': dict(H=38, bulk=3, head='dwarf', headw=2, beard=WOOD_DK, beardlen=6, top=E['skin'], arm=E['skin'],
                      chest=chest_apron, legs=LEATHER, weapon='hammer', bighammer=True, hammerc=DIRON,
                      extra=extra_runeglow, hair=WOOD_DK),
    'archdruid': dict(H=44, robe=E['green_dkr'], top=E['green_dkr'], trim=WOOD, hat='antlers', hair=None,
                      weapon='staff', stafftop='seed', extra=extra_vines, up=16),
    'elder_dragon': None,
    'lion_king': dict(H=44, bulk=3, skin=E['tan'], head='beast', ears='round', mane=E['orange_dk'], top=BRONZE, arm=BRONZE,
                      legs=BRONZE, boots=WOOD_DK, hat='crown', back='cape', capec=E['red'], weapon='spear',
                      off='tower', hair=None, muzzle=E['sand']),
    'gunner': None,
}

SPECIAL = {
    'whelp': lambda atk: dragon(atk, 1.0, E['orange'], E['sand'], horn=E['sand'], wing=E['rust']),
    'treant': treant,
    'elder_dragon': lambda atk: dragon(atk, 1.55, GOLD, E['sand'], horn=E['sand'], wing=E['orange_dk'],
                                       mane=hx('3fae8a'), pearl=True),
    'gunner': gunner,
}

CREEPS = {'slime': slime, 'dire_wolf': wolf, 'stone_golem': golem}


def champion(cid, atk):
    if cid in SPECIAL:
        return SPECIAL[cid](atk)
    return humanoid(ROSTER[cid], atk)
