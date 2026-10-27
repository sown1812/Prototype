"""Lõi vẽ pixel: canvas thưa, mask hình học, tô bóng sáng trên-trái, viền ngoài."""
import math
from PIL import Image


def hx(s, a=255):
    s = s.lstrip('#')
    return (int(s[0:2], 16), int(s[2:4], 16), int(s[4:6], 16), a)


# Endesga 32 – cùng bảng màu với pixelize.py để art vẽ tay/ChatGPT sau này khớp tông.
E = {n: hx(v) for n, v in dict(
    rust='be4a2f', orange_dk='d77643', sand='ead4aa', tan='e4a672', brown_lt='b86f50', brown='733e39',
    brown_dk='3e2731', red_dk='a22633', red='e43b44', orange='f77622', gold='feae34', yellow='fee761',
    green='63c74d', green_dk='3e8948', green_dkr='265c42', teal_dk='193c3e', blue_dk='124e89', blue='0099db',
    cyan='2ce8f5', white='ffffff', grey_lt='c0cbdc', grey='8b9bb4', grey_dk='5a6988', slate='3a4466',
    slate_dk='262b44', navy='181425', magenta='ff0044', purple='68386c', pink_dk='b55088', pink='f6757a',
    skin='e8b796', skin_dk='c28569').items()}
OUTLINE = E['navy']
N4 = ((1, 0), (-1, 0), (0, 1), (0, -1))


def clamp(v):
    return max(0, min(255, int(round(v))))


def mul(c, f):
    return (clamp(c[0] * f), clamp(c[1] * f), clamp(c[2] * f), c[3])


def mix(a, b, t):
    return tuple(clamp(a[i] + (b[i] - a[i]) * t) for i in range(4))


def light(c, t=0.35):
    return mix(c, (255, 250, 230, c[3]), t)


def dark(c, t=0.3):
    # Bóng ngả tím lạnh như pixel art SNES thay vì chỉ tối đi.
    return mix(c, (40, 30, 70, c[3]), t)


# ---------- mask hình học (tập (x, y), y hướng xuống) ----------

def rect(x0, y0, x1, y1):
    x0, x1 = sorted((int(round(x0)), int(round(x1))))
    y0, y1 = sorted((int(round(y0)), int(round(y1))))
    return {(x, y) for x in range(x0, x1 + 1) for y in range(y0, y1 + 1)}


def rrect(x0, y0, x1, y1, r=1):
    m = rect(x0, y0, x1, y1)
    x0, x1 = sorted((int(round(x0)), int(round(x1))))
    y0, y1 = sorted((int(round(y0)), int(round(y1))))
    for i in range(r):
        for j in range(r - i):
            for x, y in ((x0 + i, y0 + j), (x1 - i, y0 + j), (x0 + i, y1 - j), (x1 - i, y1 - j)):
                m.discard((x, y))
    return m


def ell(cx, cy, rx, ry):
    out = set()
    for y in range(int(math.floor(cy - ry - 1)), int(math.ceil(cy + ry + 1)) + 1):
        for x in range(int(math.floor(cx - rx - 1)), int(math.ceil(cx + rx + 1)) + 1):
            if ((x - cx) / (rx + 0.5)) ** 2 + ((y - cy) / (ry + 0.5)) ** 2 <= 1.0:
                out.add((x, y))
    return out


def poly(pts):
    xs = [p[0] for p in pts]
    ys = [p[1] for p in pts]
    out = set()
    n = len(pts)
    for y in range(int(math.floor(min(ys))), int(math.ceil(max(ys))) + 1):
        for x in range(int(math.floor(min(xs))), int(math.ceil(max(xs))) + 1):
            px, py = x + 0.0, y + 0.0
            inside = False
            j = n - 1
            for i in range(n):
                xi, yi = pts[i]
                xj, yj = pts[j]
                if (yi > py) != (yj > py) and px < (xj - xi) * (py - yi) / (yj - yi + 1e-9) + xi:
                    inside = not inside
                j = i
            if inside:
                out.add((x, y))
    # Đỉnh nhọn của đa giác nhỏ hay bị mất: thêm chính các đỉnh.
    out |= {(int(round(x)), int(round(y))) for x, y in pts}
    return out


def line(x0, y0, x1, y1, w=1):
    out = set()
    x0, y0, x1, y1 = (int(round(v)) for v in (x0, y0, x1, y1))
    dx, dy = abs(x1 - x0), -abs(y1 - y0)
    sx, sy = (1 if x0 < x1 else -1), (1 if y0 < y1 else -1)
    err = dx + dy
    while True:
        out.add((x0, y0))
        if x0 == x1 and y0 == y1:
            break
        e2 = 2 * err
        if e2 >= dy:
            err += dy
            x0 += sx
        if e2 <= dx:
            err += dx
            y0 += sy
    if w > 1:
        thick = set()
        lo, hi = -((w - 1) // 2), w // 2
        for x, y in out:
            for ox in range(lo, hi + 1):
                for oy in range(lo, hi + 1):
                    thick.add((x + ox, y + oy))
        out = thick
    return out


def arc(cx, cy, rx, ry, a0, a1, w=1, steps=48):
    out = set()
    pts = []
    for i in range(steps + 1):
        a = math.radians(a0 + (a1 - a0) * i / steps)
        pts.append((cx + math.cos(a) * rx, cy + math.sin(a) * ry))
    for i in range(len(pts) - 1):
        out |= line(*pts[i], *pts[i + 1], w)
    return out


def shift(m, dx, dy):
    return {(x + dx, y + dy) for x, y in m}


def mirror_x(m, w):
    return {(w - 1 - x, y) for x, y in m}


def polar(x, y, ang, dist):
    a = math.radians(ang)
    return x + math.cos(a) * dist, y + math.sin(a) * dist


def bbox(m):
    xs = [p[0] for p in m]
    ys = [p[1] for p in m]
    return min(xs), min(ys), max(xs), max(ys)


class Canvas:
    def __init__(self, w, h):
        self.w, self.h = w, h
        self.p = {}

    def inside(self, x, y):
        return 0 <= x < self.w and 0 <= y < self.h

    def put(self, x, y, c):
        if c is not None and self.inside(x, y):
            self.p[(x, y)] = c

    def flat(self, mask, c):
        for x, y in mask:
            self.put(x, y, c)

    def erase(self, mask):
        for q in mask:
            self.p.pop(q, None)

    def paint(self, mask, base, hi=None, lo=None, rim=True, shade=True, band=False):
        """Tô một mảng: mép trên-trái sáng, dưới-phải tối, viền tối nơi chạm mảng đã vẽ trước."""
        mask = {q for q in mask if self.inside(*q)}
        if not mask:
            return mask
        hi = hi or light(base)
        lo = lo or dark(base)
        rimc = dark(base, 0.62)
        edge = set()
        if rim:
            for x, y in mask:
                for dx, dy in N4:
                    n = (x + dx, y + dy)
                    if n not in mask and n in self.p:
                        edge.add((x, y))
                        break
        for q in mask:
            self.p[q] = base
        if shade:
            x0, y0, x1, y1 = bbox(mask)
            wdt = x1 - x0 + 1
            for x, y in mask:
                if band and wdt >= 6 and x >= x0 + wdt * 0.68:
                    self.p[(x, y)] = mix(base, lo, 0.55)
                if (x + 1, y) not in mask or (x, y + 1) not in mask:
                    self.p[(x, y)] = lo
            for x, y in mask:
                if ((x - 1, y) not in mask or (x, y - 1) not in mask) and ((x + 1, y) in mask or wdt <= 1):
                    self.p[(x, y)] = hi
        for q in edge:
            self.p[q] = rimc
        return mask

    def outline(self, c=OUTLINE, inner=False):
        add = []
        for (x, y) in list(self.p):
            for dx, dy in N4:
                n = (x + dx, y + dy)
                if n not in self.p and self.inside(*n):
                    add.append(n)
        for q in add:
            self.p[q] = c

    def opaque(self):
        return set(self.p)

    def image(self):
        img = Image.new('RGBA', (self.w, self.h), (0, 0, 0, 0))
        px = img.load()
        for (x, y), c in self.p.items():
            px[x, y] = c
        return img

    def paste(self, other, ox=0, oy=0):
        for (x, y), c in other.p.items():
            self.put(x + ox, y + oy, c)

    def flip(self):
        c = Canvas(self.w, self.h)
        for (x, y), v in self.p.items():
            c.p[(self.w - 1 - x, y)] = v
        return c
