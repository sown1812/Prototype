"""Icon trang bị 32x32, tộc/hệ 24x24, icon giao diện 24x24, hiệu ứng giao tranh."""
from .core import *
from .characters import STEEL, IRON, DIRON, GOLD, BRONZE, WOOD, WOOD_DK, BONE, GHOST, LEATHER, CLOTH_W, P


def icon(size, draw):
    cv = Canvas(size, size)
    draw(cv)
    cv.outline()
    return cv


def sword(cv, a, b, w=3, blade=STEEL, guard=GOLD, gw=4, grip=WOOD_DK):
    ang = math.degrees(math.atan2(b[1] - a[1], b[0] - a[0]))
    cv.paint(line(*polar(*a, ang, -4), *a, 2), grip)
    cv.paint(line(*polar(*a, ang, 2), *b, w), blade)
    cv.paint(ell(*polar(*a, ang, -5), 1.2, 1.2), guard, shade=False)
    g = polar(*a, ang, 1)
    cv.paint(line(*polar(*g, ang + 90, gw), *polar(*g, ang - 90, gw), 2), guard)


def bow(cv, c, r, wood=WOOD, string=CLOTH_W, ry=None):
    ry = ry or r
    cv.paint(arc(c[0] - r * 0.4, c[1] + r * 0.4, r, ry, -150 + 45, 30 + 45 - 90, 2), wood)


def diag_bow(cv, wood=WOOD):
    m = arc(9, 23, 15, 15, -90, 0, 3)
    cv.paint(m, wood)
    cv.flat(line(9, 8, 24, 23, 1), CLOTH_W)


def gem(cv, c, r, col):
    pts = [(c[0], c[1] - r), (c[0] + r, c[1] - r * 0.3), (c[0] + r * 0.6, c[1] + r), (c[0] - r * 0.6, c[1] + r), (c[0] - r, c[1] - r * 0.3)]
    cv.paint(poly(pts), col, band=True)
    cv.flat(line(c[0] - r * 0.6, c[1] - r * 0.3, c[0] + r * 0.6, c[1] - r * 0.3, 1), light(col, 0.5))
    cv.put(int(c[0] - r * 0.4), int(c[1] - r * 0.6), E['white'])


def bolt_shape(cv, x, y, s=1.0, col=E['yellow']):
    pts = [(x, y), (x + 4 * s, y), (x + 2 * s, y + 4 * s), (x + 5 * s, y + 4 * s), (x - 1 * s, y + 11 * s), (x + 1 * s, y + 6 * s), (x - 2 * s, y + 6 * s)]
    cv.paint(poly(pts), col)


def star(cv, c, r, col=GOLD, inner=0.45):
    pts = []
    for i in range(10):
        a = math.radians(-90 + i * 36)
        rr = r if i % 2 == 0 else r * inner
        pts.append((c[0] + math.cos(a) * rr, c[1] + math.sin(a) * rr))
    cv.paint(poly(pts), col)


def heart(cv, c, r, col=E['red']):
    m = ell(c[0] - r * 0.5, c[1] - r * 0.25, r * 0.55, r * 0.55) | ell(c[0] + r * 0.5, c[1] - r * 0.25, r * 0.55, r * 0.55)
    m |= poly([(c[0] - r * 1.05, c[1] - r * 0.1), (c[0] + r * 1.05, c[1] - r * 0.1), (c[0], c[1] + r)])
    cv.paint(m, col, band=True)
    cv.put(int(c[0] - r * 0.6), int(c[1] - r * 0.45), E['white'])


def coin(cv, c, r, col=GOLD):
    cv.paint(ell(*c, r * 0.85, r), dark(col, 0.25))
    cv.paint(ell(c[0] - 1, c[1], r * 0.85 - 1, r - 1), col, rim=False)
    cv.flat(rect(c[0] - 1, c[1] - r * 0.4, c[0] - 1, c[1] + r * 0.4), dark(col, 0.3))


def shield_kite(cv, c, w, h, col, rim):
    x, y = c
    cv.paint(poly([(x - w, y - h), (x + w, y - h), (x + w, y + h * 0.2), (x, y + h), (x - w, y + h * 0.2)]), rim)
    cv.paint(poly([(x - w + 2, y - h + 2), (x + w - 2, y - h + 2), (x + w - 2, y + h * 0.2), (x, y + h - 3), (x - w + 2, y + h * 0.2)]), col, rim=False, band=True)


# ---------------- trang bị 32x32 ----------------

def it_sword(cv): sword(cv, (10, 22), (25, 7))
def it_bow(cv): diag_bow(cv)


def it_rod(cv):
    cv.paint(line(8, 25, 21, 12, 3), WOOD)
    cv.paint(ell(23, 9, 3.5, 3.5), E['pink_dk'])
    cv.put(22, 7, E['white'])


def it_flask(cv):
    cv.paint(ell(16, 20, 8, 7.5), E['grey_lt'])
    cv.paint(ell(16, 21, 6.5, 6) & rect(0, 18, 31, 31), E['blue'], rim=False)
    cv.paint(rect(13, 6, 18, 12), E['grey_lt'])
    cv.paint(rect(12, 4, 19, 6), WOOD)
    cv.flat({(12, 16), (12, 17), (13, 15)}, E['white'])


def it_vest(cv):
    m = poly([(8, 7), (13, 7), (16, 11), (19, 7), (24, 7), (27, 13), (24, 15), (24, 27), (8, 27), (8, 15), (5, 13)])
    cv.paint(m, IRON, band=True)
    cv.flat({(x, y) for x, y in m if (x + y) % 3 == 0 and 10 < y < 26 and 9 < x < 23}, DIRON)
    cv.flat(rect(8, 23, 24, 24), LEATHER)


def it_greatblade(cv): sword(cv, (9, 23), (26, 5), w=4, gw=5)


def it_windblade(cv):
    sword(cv, (8, 23), (24, 7), w=2, gw=3)
    sword(cv, (24, 23), (8, 7), w=2, gw=3)
    cv.flat(arc(16, 16, 13, 13, 200, 250, 1) | arc(16, 16, 11, 11, 20, 70, 1), E['green'])


def it_spellblade(cv):
    sword(cv, (10, 22), (25, 7), blade=E['pink_dk'], guard=E['purple'])
    cv.flat({(16, 15), (19, 12), (22, 9)}, E['white'])


def it_mana_edge(cv):
    cv.paint(line(8, 24, 12, 20, 2), WOOD_DK)
    cv.paint(line(10, 18, 14, 22, 2), GOLD)
    cv.paint(poly([(13, 18), (25, 6), (22, 14), (16, 20)]), E['blue'])
    cv.flat({(20, 11), (22, 9)}, E['cyan'])


def it_guardian_sword(cv):
    sword(cv, (9, 24), (26, 6), w=2)
    cv.paint(ell(13, 17, 7, 7), GOLD)
    cv.paint(ell(13, 17, 5, 5), E['blue'], rim=False)
    cv.paint(ell(13, 17, 1.5, 1.5), GOLD, shade=False)


def it_stormbow(cv):
    diag_bow(cv, wood=hx('6a5a8a'))
    bolt_shape(cv, 18, 2, 0.8)
    bolt_shape(cv, 25, 14, 0.6)


def it_arcane_crossbow(cv):
    cv.paint(rect(6, 15, 25, 18), WOOD, band=True)
    cv.paint(arc(21, 16, 4, 11, -90, 90, 2), DIRON)
    cv.flat(line(21, 5, 18, 16, 1) | line(18, 16, 21, 27, 1), CLOTH_W)
    cv.paint(line(10, 14, 28, 14, 1), E['pink_dk'], shade=False)
    cv.flat({(28, 13), (28, 15), (29, 14)}, E['pink'])


def it_swift_charm(cv):
    cv.flat(arc(16, 8, 8, 6, 200, 340, 1), GOLD)
    m = poly([(11, 11), (17, 11), (17, 19), (24, 21), (24, 25), (10, 25)])
    cv.paint(m, LEATHER, band=True)
    cv.paint(poly([(8, 13), (2, 9), (4, 15), (1, 17), (8, 18)]), CLOTH_W)


def it_thorn_mail(cv):
    m = poly([(8, 9), (24, 9), (25, 20), (16, 27), (7, 20)])
    cv.paint(m, IRON, band=True)
    for x, y, dx, dy in ((7, 9, -3, -3), (25, 9, 3, -3), (6, 16, -4, 0), (26, 16, 4, 0), (11, 24, -3, 3), (21, 24, 3, 3), (16, 9, 0, -4)):
        cv.paint(line(x, y, x + dx, y + dy, 1), STEEL, shade=False)
    cv.flat(line(16, 11, 16, 24, 1), DIRON)


def it_wizard_hat(cv):
    cv.paint(poly([(9, 23), (23, 23), (19, 4), (13, 2)]), E['purple'], band=True)
    cv.paint(ell(16, 24, 12, 3), dark(E['purple'], 0.1))
    cv.flat({(15, 12), (18, 17), (14, 19)}, GOLD)


def it_scepter(cv):
    cv.paint(line(8, 25, 20, 13, 2), GOLD)
    cv.paint(ell(22, 10, 4, 4), E['blue'])
    cv.put(21, 8, E['white'])
    cv.flat({(17, 15), (18, 16)}, E['red'])


def it_flame_cloak(cv):
    cv.paint(poly([(11, 5), (21, 5), (27, 25), (5, 25)]), E['red'], band=True)
    cv.paint(rect(10, 4, 22, 6), GOLD)
    for x in range(6, 27, 4):
        cv.paint(poly([(x - 2, 26), (x + 2, 26), (x, 20)]), E['orange'], shade=False)
        cv.put(x, 24, E['yellow'])


def it_origin_gem(cv):
    gem(cv, (16, 16), 11, E['cyan'])
    star(cv, (25, 6), 3, E['white'])


def it_amulet(cv):
    cv.flat(arc(16, 10, 9, 8, 180, 360, 1), GOLD)
    cv.paint(ell(16, 20, 6, 7), GOLD)
    cv.paint(ell(16, 20, 3.5, 4), E['green'], rim=False)
    cv.put(15, 18, E['white'])


def it_steel_shield(cv): shield_kite(cv, (16, 14), 10, 14, STEEL, BRONZE)


ITEMS = {k[3:]: v for k, v in globals().items() if k.startswith('it_')}


# ---------------- tộc/hệ 24x24 ----------------

def tr_kingdom(cv):
    shield_kite(cv, (12, 12), 9, 11, E['blue_dk'], GOLD)
    cv.paint(rect(8, 9, 16, 12) | {(8, 7), (12, 6), (16, 7), (8, 8), (12, 7), (12, 8), (16, 8)}, GOLD, shade=False)


def tr_sylvan(cv):
    cv.paint(poly([(4, 20), (6, 9), (14, 3), (20, 4), (19, 12), (12, 19)]), E['green'], band=True)
    cv.flat(line(5, 19, 17, 6, 1), E['yellow'])


def tr_undead(cv):
    cv.paint(rrect(4, 3, 19, 16, 4), BONE, band=True)
    cv.paint(rect(7, 15, 16, 20), BONE)
    cv.flat(rect(7, 9, 9, 11) | rect(13, 9, 15, 11), E['navy'])
    cv.flat({(8, 10), (14, 10)}, GHOST)
    cv.flat({(9, 18), (11, 18), (13, 18)}, E['navy'])


def tr_dragonkin(cv):
    cv.paint(line(8, 8, 3, 2, 2), GOLD)
    cv.paint(ell(9, 12, 6, 6), E['red'], band=True)
    cv.paint(rrect(11, 10, 21, 16, 2), E['red'], band=True)
    cv.flat({(9, 10), (9, 11)}, E['yellow'])
    cv.put(20, 11, E['navy'])
    cv.flat(rect(13, 15, 20, 15), E['red_dk'])


def tr_beastfolk(cv):
    cv.paint(ell(12, 15, 5, 4.5), WOOD, band=True)
    for x, y in ((5, 9), (9, 5), (15, 5), (19, 9)):
        cv.paint(ell(x, y, 2.2, 2.4), WOOD)
    cv.flat(line(9, 14, 15, 16, 1), E['red'])


def tr_dwarf(cv):
    cv.paint(poly([(3, 12), (21, 12), (17, 16), (17, 20), (7, 20), (7, 16)]), BRONZE, band=True)
    cv.paint(line(8, 9, 18, 4, 2), WOOD)
    cv.paint(rect(5, 6, 9, 10), STEEL)


def tr_guardian(cv):
    cv.paint(rrect(5, 2, 18, 21, 2), IRON, band=True)
    cv.paint(rrect(7, 4, 16, 19, 1), STEEL, rim=False, band=True)
    cv.flat(line(11, 5, 11, 18, 1), DIRON)


def tr_brawler(cv):
    cv.paint(rrect(5, 6, 18, 17, 3), E['skin'], band=True)
    cv.paint(rrect(6, 15, 17, 21, 1), CLOTH_W, band=True)
    for x in (8, 11, 14):
        cv.flat(rect(x, 6, x, 9), E['skin_dk'])
    cv.paint(rrect(3, 9, 7, 14, 1), E['skin'])


def tr_ranger(cv):
    cv.paint(arc(7, 17, 13, 13, -90, 0, 2), WOOD)
    cv.flat(line(7, 4, 20, 17, 1), CLOTH_W)
    cv.paint(line(4, 20, 18, 6, 1), WOOD_DK, shade=False)
    cv.flat({(19, 5), (18, 5), (19, 6), (20, 4)}, STEEL)


def tr_mage(cv):
    cv.paint(line(6, 21, 13, 10, 2), WOOD)
    star(cv, (15, 7), 6, E['blue'])
    cv.put(15, 7, E['white'])


def tr_assassin(cv):
    cv.paint(arc(17, 17, 13, 13, 180, 260, 3), hx('4a4d6a'))
    cv.paint(line(15, 16, 20, 21, 2), WOOD_DK)
    cv.paint(line(13, 18, 17, 14, 1), E['purple'], shade=False)
    cv.flat({(5, 10), (7, 6)}, E['pink_dk'])


def tr_mystic(cv):
    cv.paint(ell(12, 12, 9, 9) - ell(12, 12, 6, 6), E['cyan'])
    cv.paint(ell(12, 12, 4, 2.5), E['white'])
    cv.paint(ell(12, 12, 1.5, 1.5), E['blue_dk'], shade=False)
    for a in (0, 90, 180, 270):
        cv.put(*P(polar(12, 12, a + 45, 7.5)), E['white'])


TRAITS = {k[3:]: v for k, v in globals().items() if k.startswith('tr_')}


# ---------------- icon giao diện 24x24 ----------------

def ic_gold(cv): coin(cv, (12, 12), 9)
def ic_hp(cv): heart(cv, (12, 13), 9)
def ic_star(cv): star(cv, (12, 12), 10)


def ic_xp(cv):
    cv.paint(poly([(2, 10), (11, 12), (11, 21), (2, 19)]), E['blue'], band=True)
    cv.paint(poly([(13, 12), (22, 10), (22, 19), (13, 21)]), E['blue'], band=True)
    cv.flat(line(12, 12, 12, 21, 1), E['blue_dk'])
    star(cv, (12, 5), 4.5, GOLD)


def ic_reroll(cv):
    cv.paint(arc(12, 12, 8, 8, 200, 340, 3), GOLD)
    cv.paint(arc(12, 12, 8, 8, 20, 160, 3), GOLD)
    cv.paint(poly([(18, 8), (23, 8), (21, 13)]), GOLD)
    cv.paint(poly([(6, 16), (1, 16), (3, 11)]), GOLD)


def _lock(cv, open_):
    cv.paint(arc(12 if not open_ else 16, 10, 5, 6, 180, 360, 2), STEEL)
    cv.paint(rrect(5, 10, 19, 21, 2), GOLD if not open_ else IRON, band=True)
    cv.flat({(12, 14), (12, 15), (12, 16)}, E['navy'])


def ic_lock(cv): _lock(cv, False)
def ic_unlock(cv): _lock(cv, True)


def ic_level(cv):
    cv.paint(poly([(3, 12), (12, 3), (21, 12), (16, 12), (16, 21), (8, 21), (8, 12)]), E['green'], band=True)


def ic_timer(cv):
    cv.paint(rect(5, 2, 19, 4) | rect(5, 20, 19, 22), BRONZE)
    cv.paint(poly([(6, 5), (18, 5), (13, 12), (18, 19), (6, 19), (11, 12)]), E['sand'])
    cv.flat(poly([(9, 16), (15, 16), (17, 19), (7, 19)]) | rect(11, 13, 12, 15), E['gold'])


def ic_sell(cv):
    coin(cv, (10, 13), 8)
    cv.paint(rect(16, 5, 22, 7) | rect(18, 3, 20, 9), E['green'])


def st_ad(cv): sword(cv, (12, 19), (12, 2), w=2, gw=3)


def st_ap(cv):
    star(cv, (12, 12), 10, E['pink_dk'])
    cv.put(11, 10, E['white'])


def st_as(cv):
    cv.paint(line(3, 21, 18, 6, 1), WOOD, shade=False)
    cv.paint(poly([(20, 3), (21, 10), (14, 4)]), STEEL)
    cv.paint(poly([(3, 21), (2, 15), (5, 17)]) | poly([(3, 21), (9, 22), (7, 19)]), CLOTH_W)


def st_armor(cv): it_vest_small(cv)


def it_vest_small(cv):
    cv.paint(poly([(4, 4), (9, 4), (12, 7), (15, 4), (20, 4), (22, 9), (19, 10), (19, 20), (5, 20), (5, 10), (2, 9)]), STEEL, band=True)
    cv.flat(line(12, 8, 12, 19, 1), IRON)


def st_mr(cv):
    cv.paint(poly([(8, 3), (16, 3), (21, 21), (3, 21)]), E['blue'], band=True)
    cv.flat({(12, 9), (11, 10), (13, 10), (12, 11), (9, 16), (15, 16)}, E['cyan'])


def st_hp(cv): cv.paint(rect(9, 3, 15, 21) | rect(3, 9, 21, 15), E['green'])


def st_mana(cv):
    cv.paint(ell(12, 15, 7, 6.5) | poly([(12, 2), (18, 13), (6, 13)]), E['blue'], band=True)
    cv.flat({(9, 13), (9, 14), (10, 12)}, E['white'])


def st_range(cv):
    for r, c in ((10, E['red']), (7, CLOTH_W), (4, E['red']), (1.5, CLOTH_W)):
        cv.paint(ell(12, 12, r, r), c, rim=False)


def st_crit(cv):
    star(cv, (12, 12), 11, E['red'], inner=0.35)
    star(cv, (12, 12), 5, E['yellow'], inner=0.4)


def st_speed(cv):
    cv.paint(poly([(9, 3), (15, 3), (15, 13), (21, 15), (21, 20), (8, 20)]), LEATHER, band=True)
    cv.flat(line(1, 8, 6, 8, 1) | line(2, 12, 6, 12, 1) | line(1, 16, 6, 16, 1), CLOTH_W)


def ic_pvp(cv):
    sword(cv, (6, 19), (20, 4), w=2, gw=3)
    sword(cv, (18, 19), (4, 4), w=2, gw=3)


def ic_pve(cv):
    cv.paint(ell(12, 14, 9, 7) & rect(0, 0, 23, 20) | rect(4, 18, 20, 20), E['green'], band=True)
    cv.flat({(9, 13), (9, 14), (15, 13), (15, 14)}, E['navy'])
    cv.flat(rect(6, 9, 7, 10), E['white'])


def ic_settings(cv):
    m = ell(12, 12, 8, 8)
    for a in range(0, 360, 45):
        m |= rect(*P(polar(12, 12, a, 9)), *P(polar(12, 12, a, 9))) | ell(*polar(12, 12, a, 9), 1.5, 1.5)
    cv.paint(m - ell(12, 12, 3, 3), STEEL, band=True)


def _speaker(cv):
    cv.paint(rect(3, 9, 7, 15) | poly([(7, 9), (13, 3), (13, 21), (7, 15)]), STEEL, band=True)


def ic_sound_on(cv):
    _speaker(cv)
    cv.flat(arc(13, 12, 4, 4, -50, 50, 1) | arc(13, 12, 8, 8, -50, 50, 1), CLOTH_W)


def ic_sound_off(cv):
    _speaker(cv)
    cv.paint(line(16, 8, 22, 15, 2) | line(22, 8, 16, 15, 2), E['red'])


def ic_speed(cv):
    cv.paint(poly([(2, 4), (12, 12), (2, 20)]) | poly([(12, 4), (22, 12), (12, 20)]), GOLD)


def ic_skip(cv):
    cv.paint(poly([(3, 4), (15, 12), (3, 20)]) | rect(17, 4, 20, 20), GOLD)


def ic_back(cv):
    cv.paint(arc(13, 13, 7, 7, -90, 120, 3), STEEL)
    cv.paint(poly([(3, 6), (11, 1), (11, 11)]), STEEL)


def ic_eye(cv):
    cv.paint(ell(12, 12, 10, 6), CLOTH_W)
    cv.paint(ell(12, 12, 4, 4), E['blue'], rim=False)
    cv.paint(ell(12, 12, 1.5, 1.5), E['navy'], shade=False)
    cv.put(10, 10, E['white'])


def ic_crown(cv):
    cv.paint(poly([(2, 7), (7, 12), (12, 4), (17, 12), (22, 7), (20, 19), (4, 19)]), GOLD, band=True)
    cv.flat({(7, 16), (12, 15), (17, 16)}, E['red'])


def ic_eliminated(cv):
    cv.paint(rrect(4, 3, 19, 16, 4) | rect(7, 15, 16, 20), IRON, band=True)
    cv.flat(rect(7, 9, 9, 11) | rect(13, 9, 15, 11), E['navy'])
    cv.flat(line(12, 3, 10, 8, 1), DIRON)


def ic_language(cv):
    cv.paint(ell(12, 12, 10, 10), E['blue'], band=True)
    cv.paint(ell(9, 9, 4, 3) | ell(15, 16, 3, 3), E['green'], rim=False)


def ai_rule(cv):
    cv.paint(rect(5, 4, 19, 20), E['sand'], band=True)
    cv.paint(rect(3, 2, 21, 4) | rect(3, 20, 21, 22), E['tan'])
    for y in (8, 12, 16):
        cv.flat(rect(8, y, 16, y), E['brown'])


def ai_utility(cv):
    cv.paint(rect(11, 4, 12, 20) | rect(6, 20, 17, 21), BRONZE)
    cv.flat(line(3, 7, 20, 7, 1), BRONZE)
    cv.paint(arc(5, 11, 3, 3, 0, 180, 2) | arc(18, 11, 3, 3, 0, 180, 2), GOLD)


def ai_rl(cv):
    cv.paint(ell(8, 12, 6, 7) | ell(15, 12, 6, 7), E['pink'], band=True)
    cv.flat(line(12, 6, 12, 18, 1) | arc(8, 12, 3, 3, 90, 270, 1), E['pink_dk'])
    cv.flat({(20, 3), (21, 4), (3, 20), (22, 18)}, E['cyan'])


def ic_debug(cv):
    cv.paint(line(14, 14, 21, 21, 3), BRONZE)
    cv.paint(ell(9, 9, 7, 7), STEEL)
    cv.paint(ell(9, 9, 5, 5), E['blue'], rim=False)
    cv.put(7, 7, E['white'])


ICONS = {}
for k, v in list(globals().items()):
    if k.startswith('ic_'):
        ICONS['icon_' + k[3:]] = v
    elif k.startswith('st_'):
        ICONS['stat_' + k[3:]] = v
    elif k.startswith('ai_') and callable(v):
        ICONS[k] = v
ICONS['icon_heart'] = ic_hp
ICONS['icon_trophy'] = ic_crown


# ---------------- hiệu ứng ----------------

def fx_arrow():
    cv = Canvas(16, 8)
    cv.flat(line(1, 4, 12, 4, 1), WOOD)
    cv.flat({(13, 4), (14, 4), (13, 3), (13, 5), (12, 3), (12, 5)}, STEEL)
    cv.flat({(1, 3), (2, 3), (1, 5), (2, 5)}, CLOTH_W)
    return cv


def fx_bolt():
    cv = Canvas(16, 16)
    cv.flat(ell(8, 8, 6, 6), (120, 200, 255, 140))
    cv.flat(ell(8, 8, 4, 4), E['cyan'])
    cv.flat(ell(8, 8, 2, 2), E['white'])
    return cv


def fx_fireball():
    cv = Canvas(24, 16)
    cv.flat(poly([(2, 8), (12, 2), (12, 14)]), E['red'])
    cv.flat(ell(15, 8, 6, 6), E['orange'])
    cv.flat(ell(16, 8, 3.5, 3.5), E['yellow'])
    cv.flat(ell(17, 7, 1.5, 1.5), E['white'])
    return cv


def fx_slash():
    cv = Canvas(32, 32)
    cv.flat(arc(10, 16, 18, 14, -70, 70, 3) - arc(8, 16, 18, 14, -70, 70, 1), E['white'])
    cv.flat(arc(10, 16, 18, 14, -50, 50, 1), E['grey_lt'])
    return cv


def burst(size, col=E['white'], r=None):
    cv = Canvas(size, size)
    c = (size // 2, size // 2)
    star(cv, c, r or size // 2 - 1, col, inner=0.35)
    cv.p = {k: col for k in cv.p}
    return cv


def fx_heal():
    cv = Canvas(16, 16)
    cv.flat(rect(6, 2, 9, 13) | rect(2, 6, 13, 9), E['white'])
    cv.flat({(1, 1), (14, 2), (13, 14)}, E['white'])
    return cv


def fx_shield():
    cv = Canvas(48, 48)
    cv.flat(ell(24, 24, 22, 22) - ell(24, 24, 20, 20), E['white'])
    cv.flat(arc(24, 24, 17, 17, 200, 250, 1), E['white'])
    return cv


def fx_stun():
    cv = Canvas(24, 12)
    for x in (4, 12, 20):
        star(cv, (x, 6), 4, E['yellow'])
    cv.outline()
    return cv


def fx_burn():
    cv = Canvas(16, 16)
    cv.flat(poly([(8, 1), (13, 9), (11, 14), (5, 14), (3, 9), (6, 6)]), E['white'])
    return cv


def fx_bomb():
    cv = icon(16, lambda c: (c.paint(ell(7, 9, 5, 5), E['slate_dk']), c.flat(line(10, 5, 12, 2, 1), WOOD)))
    cv.flat({(13, 1), (14, 2), (12, 0)}, E['yellow'])
    return cv


def fx_explosion():
    cv = Canvas(32, 32)
    for a in range(0, 360, 50):
        cv.flat(ell(*polar(16, 16, a, 11), 4, 4), E['grey_dk'])
    cv.flat(ell(16, 16, 11, 11), E['orange'])
    star(cv, (16, 16), 10, E['yellow'], 0.5)
    cv.flat(ell(16, 16, 3, 3), E['white'])
    return cv


def fx_lightning():
    cv = Canvas(32, 16)
    pts = [(1, 8), (8, 3), (12, 10), (19, 4), (23, 11), (30, 7)]
    for a, b in zip(pts, pts[1:]):
        cv.flat(line(*a, *b, 2), E['white'])
    return cv


def fx_wave():
    cv = Canvas(32, 16)
    cv.flat(arc(4, 8, 24, 7, -80, 80, 3) - arc(1, 8, 24, 7, -80, 80, 2), E['white'])
    return cv


def fx_ring():
    cv = Canvas(48, 48)
    cv.flat(ell(24, 24, 22, 12) - ell(24, 24, 20, 10), E['white'])
    return cv


def fx_claw():
    cv = Canvas(32, 32)
    for o in (-6, 0, 6):
        cv.flat(line(6 + o, 4, 24 + o, 27, 2), E['white'])
    return cv


def fx_vines():
    cv = Canvas(32, 32)
    cv.paint(arc(12, 20, 6, 10, 90, 300, 2) | arc(20, 18, 6, 12, -120, 90, 2), E['green'])
    cv.flat({(8, 12), (23, 9), (14, 6)}, E['green_dk'])
    cv.outline(E['green_dkr'])
    return cv


def fx_rune():
    cv = Canvas(24, 24)
    cv.flat(ell(12, 12, 11, 11) - ell(12, 12, 9, 9), E['white'])
    cv.flat(poly([(12, 4), (19, 16), (5, 16)]) - poly([(12, 7), (17, 15), (7, 15)]), E['white'])
    return cv


def fx_poison():
    cv = Canvas(16, 16)
    for c, r in (((5, 11), 3), ((10, 6), 2.5), ((12, 13), 2)):
        cv.paint(ell(*c, r, r), E['green'])
    cv.outline(E['green_dkr'])
    return cv


def fx_lifesteal():
    cv = icon(16, lambda c: c.paint(ell(8, 10, 5, 5) | poly([(8, 1), (13, 9), (3, 9)]), E['red']))
    cv.put(6, 9, E['white'])
    return cv


def fx_taunt():
    cv = Canvas(16, 16)
    for a in (45, 135, 225, 315):
        x, y = polar(8, 8, a, 4)
        cv.flat(arc(x, y, 3, 3, a + 90, a + 270, 2), E['red'])
    return cv


def fx_slow():
    cv = Canvas(16, 16)
    cv.flat(line(2, 3, 8, 8, 2) | line(8, 8, 14, 3, 2) | line(2, 9, 8, 14, 2) | line(8, 14, 14, 9, 2), E['white'])
    return cv


def fx_sparkle():
    cv = Canvas(16, 16)
    star(cv, (8, 8), 7, E['white'], 0.25)
    cv.p = {k: E['white'] for k in cv.p}
    return cv


_BAYER4 = ((0, 8, 2, 10), (12, 4, 14, 6), (3, 11, 1, 9), (15, 7, 13, 5))


def fx_levelup():
    """Tia sáng lên cấp: sáng dần từ đỉnh xuống chân, alpha nhị phân + dither Bayer 4x4.

    Bản cũ tả độ sáng bằng dải alpha liên tục (`int(220 * y / 47)`) nên ảnh có 73 mức
    alpha – đó là gradient, không phải pixel art, và lạc tông với 23 ảnh fx còn lại
    (vd `fx_shield` chỉ 2 mức). Pixel art tả độ sáng bằng mật độ điểm, nên ở đây là
    dither có thứ tự: mọi pixel đều đục hoàn toàn hoặc trong suốt hoàn toàn.
    """
    cv = Canvas(32, 48)
    for y in range(48):
        t = y / 47.0                       # 0 ở đỉnh tia, 1 ở chân
        for x in range(10, 22):
            core = 11 <= x <= 20           # lõi sáng; hai cột rìa thưa hơn
            if (t if core else t * 0.5) * 16 > _BAYER4[y % 4][x % 4]:
                cv.put(x, y, E['white'])
    cv.flat({(5, 20), (26, 12), (6, 36), (25, 30)}, E['white'])
    return cv


def fx_loot_orb():
    cv = Canvas(24, 24)
    cv.flat(ell(12, 12, 10, 10), E['grey_lt'])
    cv.flat(ell(12, 12, 7, 7), E['white'])
    cv.flat({(8, 7), (9, 7), (8, 8)}, E['white'])
    cv.outline(E['grey_dk'])
    return cv


FX = {
    'fx_arrow': fx_arrow, 'fx_bolt': fx_bolt, 'fx_fireball': fx_fireball, 'fx_slash': fx_slash,
    'fx_hit': lambda: burst(16), 'fx_heal': fx_heal, 'fx_shield': fx_shield, 'fx_stun': fx_stun, 'fx_burn': fx_burn,
    'fx_bomb': fx_bomb, 'fx_explosion': fx_explosion, 'fx_lightning': fx_lightning, 'fx_wave': fx_wave,
    'fx_ring': fx_ring, 'fx_claw': fx_claw, 'fx_vines': fx_vines, 'fx_rune': fx_rune, 'fx_poison': fx_poison,
    'fx_lifesteal': fx_lifesteal, 'fx_taunt': fx_taunt, 'fx_slow': fx_slow, 'fx_sparkle': fx_sparkle,
    'fx_levelup': fx_levelup, 'fx_loot_orb': fx_loot_orb,
}
