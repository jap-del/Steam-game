"""Region terrain: the ground the fight stands on, the walls, the raised blocks and the thin platforms.

Every region gets four pictures, all in their final colours (the game does not tint them):
  Terra_<Look>     64x64 seamless fill for the inside of the ground, walls and blocks (2x2 units).
  TerraTop_<Look>  64x24 strip that tiles sideways along every walkable top. Row TOP_SURFACE is the walking line:
                   the rows above it are grass, moss or trim that the feet sink into a little, the rows below are
                   the lip of the top course with moss or sand hanging over the fill.
  Plat_<Look>      64x16 one-way platform that tiles sideways (planks, a marble slab, a girder, a rock ledge,
                   a mossy log, a gilded slab). Its top row is the walking line.
  PlatEnd_<Look>   8x16 end piece for the right end of a platform (the game flips it for the left end).

The game darkens the ground towards the bottom (a fade into the pit colour), so the fill tile itself stays even.
Light comes from the upper left, like the characters.
"""
import math
import numpy as np
from px import BAYER

LOOKS = ('Citadel', 'Sanctum', 'Clock', 'Canyon', 'Forest', 'Cradle')
S = 64
TOP_W, TOP_H, TOP_SURFACE = 64, 24, 8
PLAT_W, PLAT_H = 64, 16
END_W = 8


def hx(h):
    h = h.lstrip('#')
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16))


class Tex:
    """A picture built from materials: every pixel has a material (a colour ramp) and a level 0..1 on that ramp."""

    def __init__(self, w, h):
        self.w, self.h = w, h
        self.lv = np.zeros((h, w))
        self.mat = np.full((h, w), -1, dtype=int)
        self.alpha = np.ones((h, w))
        self.mats = []
        yy, xx = np.mgrid[0:h, 0:w]
        self.yy, self.xx = yy, xx

    def material(self, colors, dither=0.35):
        self.mats.append(([hx(c) for c in colors], dither))
        return len(self.mats) - 1

    def put(self, mask, mat, lv, alpha=1.0):
        self.mat[mask] = mat
        self.lv[mask] = lv[mask] if isinstance(lv, np.ndarray) else lv
        self.alpha[mask] = alpha

    def add(self, mask, delta):
        self.lv[mask] += delta[mask] if isinstance(delta, np.ndarray) else delta

    def render(self):
        out = np.zeros((self.h, self.w, 4), dtype=np.uint8)
        bayer = np.tile(BAYER, (self.h // 4 + 1, self.w // 4 + 1))[:self.h, :self.w]
        for i, (cols, dither) in enumerate(self.mats):
            m = self.mat == i
            if not m.any():
                continue
            n = len(cols)
            f = np.clip(self.lv, 0, 1) * (n - 1) + bayer * dither
            idx = np.clip(np.round(f), 0, n - 1).astype(int)
            arr = np.array(cols, dtype=np.uint8)
            out[m, :3] = arr[idx[m]]
            out[m, 3] = np.clip(self.alpha[m] * 255 + 0.5, 0, 255).astype(np.uint8)
        return out


# ---------------------------------------------------------------- helpers

def vnoise(w, h, cell, rng, wrap=True):
    """Value noise in 0..1 that tiles when w and h are multiples of cell."""
    gx, gy = max(1, w // cell), max(1, h // cell)
    g = rng.rand(gy, gx)
    yy, xx = np.mgrid[0:h, 0:w]
    fx, fy = xx / cell, yy / cell
    x0 = np.floor(fx).astype(int)
    y0 = np.floor(fy).astype(int)
    tx = fx - x0
    ty = fy - y0
    tx = tx * tx * (3 - 2 * tx)
    ty = ty * ty * (3 - 2 * ty)
    x0 %= gx
    y0 %= gy
    x1 = (x0 + 1) % gx
    y1 = (y0 + 1) % gy
    a = g[y0, x0] * (1 - tx) + g[y0, x1] * tx
    b = g[y1, x0] * (1 - tx) + g[y1, x1] * tx
    return a * (1 - ty) + b * ty


def fbm(w, h, rng, cells=(16, 8, 4), weights=(0.55, 0.3, 0.15)):
    v = np.zeros((h, w))
    for c, k in zip(cells, weights):
        v += vnoise(w, h, c, rng) * k
    return v


def wrect(t, x0, y0, w, h):
    """Mask of a rectangle that wraps around the tile edges."""
    xs = (t.xx - x0) % t.w
    ys = (t.yy - y0) % t.h
    return (xs < w) & (ys < h), xs, ys


def wellipse(t, cx, cy, rx, ry):
    dx = ((t.xx - cx + t.w / 2) % t.w) - t.w / 2 + 0.5
    dy = ((t.yy - cy + t.h / 2) % t.h) - t.h / 2 + 0.5
    nx, ny = dx / rx, dy / ry
    d2 = nx * nx + ny * ny
    return d2 <= 1.0, nx, ny, d2


def sphere_shade(nx, ny, d2):
    nz = np.sqrt(np.clip(1 - d2, 0, 1))
    L = np.array([-0.5, -0.62, 0.6])
    L = L / np.linalg.norm(L)
    return nx * L[0] + ny * L[1] + nz * L[2]


def block(t, mat, x0, y0, w, h, base, rng, noise, bevel=(0.26, 0.14, -0.22, -0.16), chip=True, pillow=0.1, tex=0.12):
    """A dressed stone: lighter top and left edges, darker bottom and right, a soft rounded face, grain."""
    m, xs, ys = wrect(t, x0, y0, w, h)
    lv = np.full((t.h, t.w), base)
    lv += (noise - 0.5) * tex
    # rounded face: a little brighter towards the upper middle
    cx = (xs - (w - 1) / 2) / max(1, w / 2)
    cy = (ys - (h - 1) / 2) / max(1, h / 2)
    lv += pillow * (1 - np.clip(cx * cx * 0.6 + (cy + 0.3) ** 2 * 0.8, 0, 1))
    top, left, bot, right = bevel
    lv = np.where(ys == 0, lv + top, lv)
    lv = np.where((ys == 1) & (h > 6), lv + top * 0.45, lv)
    lv = np.where(xs == 0, lv + left, lv)
    lv = np.where(ys == h - 1, lv + bot, lv)
    lv = np.where(xs == w - 1, lv + right, lv)
    t.put(m, mat, lv)
    if chip:
        for (cx_, cy_) in ((0, 0), (w - 1, 0), (0, h - 1), (w - 1, h - 1)):
            if rng.rand() < 0.55:
                mm, xs2, ys2 = wrect(t, x0 + cx_, y0 + cy_, 1, 1)
                t.mat[mm] = -2  # mortar, filled later
    return m


def fill_mortar(t, mat, lv=0.12):
    m = (t.mat == -1) | (t.mat == -2)
    t.put(m, mat, lv)


def crack(t, mat, x, y, steps, rng, lv=0.05, drift=(1, 1)):
    for _ in range(steps):
        xx, yy = int(x) % t.w, int(y) % t.h
        t.mat[yy, xx] = mat
        t.lv[yy, xx] = lv
        x += rng.choice([0, drift[0], drift[0]])
        y += rng.choice([0, drift[1], drift[1], 1])


def course_rows(heights, total):
    rows, y = [], 0
    for h in heights:
        rows.append((y, h))
        y += h
    assert y == total, (y, total)
    return rows


def split_widths(total, lo, hi, rng):
    out, left = [], total
    while left > 0:
        w = int(rng.randint(lo, hi + 1))
        if left - w < lo:
            w = left
        out.append(w)
        left -= w
    return out


# ---------------------------------------------------------------- fills (64x64, seamless)

def fill_citadel():
    rng = np.random.RandomState(11)
    t = Tex(S, S)
    stone = t.material(['#121220', '#1a1a2a', '#232435', '#2d2f42', '#383b51', '#454a61', '#545a73', '#666d86'], 0.3)
    mortar = t.material(['#08080f', '#0e0e18', '#15151f'], 0.0)
    moss = t.material(['#0c1e1a', '#133026', '#1c4434', '#285a44', '#357054'], 0.35)
    noise = fbm(S, S, rng, (16, 8, 4))
    rows = course_rows([17, 15, 16, 16], S)
    for ri, (y0, h) in enumerate(rows):
        off = int(rng.randint(0, S))
        x = off
        for w in split_widths(S, 18, 30, rng):
            base = 0.42 + rng.uniform(-0.1, 0.08)
            m = block(t, stone, x + 1, y0 + 1, w - 1, h - 1, base, rng, noise)
            # moss creeps over some stones from the top seam
            if rng.rand() < 0.35:
                mx = x + 1 + int(rng.randint(0, max(1, w - 8)))
                for k in range(int(rng.randint(4, 9))):
                    depth = int(rng.randint(1, 4))
                    mm, xs, ys = wrect(t, mx + k, y0 + 1, 1, depth)
                    t.put(mm & m, moss, 0.35 + 0.15 * (depth > 1) + rng.uniform(0, 0.25))
            if rng.rand() < 0.3:
                crack(t, -2, x + 3 + rng.randint(0, max(1, w - 6)), y0 + 2, int(rng.randint(3, 7)), rng, drift=(rng.choice([-1, 1]), 1))
            x += w
    fill_mortar(t, mortar, 0.5)
    return t.render()


def fill_sanctum():
    rng = np.random.RandomState(12)
    t = Tex(S, S)
    marble = t.material(['#231f33', '#2e2942', '#3a3452', '#474062', '#554e73', '#655e85', '#787199', '#8e87ad'], 0.25)
    seam = t.material(['#100d18', '#17131f'], 0.0)
    gold = t.material(['#4a300c', '#7a5216', '#a87a24', '#d4a83a', '#f0d070', '#fff2b8'], 0.0)
    noise = fbm(S, S, rng, (32, 16, 8), (0.5, 0.3, 0.2))
    rows = course_rows([21, 22, 21], S)
    for ri, (y0, h) in enumerate(rows):
        x = (ri * 21) % S
        for w in (32, 32):
            base = 0.5 + rng.uniform(-0.07, 0.07)
            block(t, marble, x + 1, y0 + 1, w - 1, h - 1, base, rng, noise, bevel=(0.26, 0.12, -0.22, -0.12), chip=False, pillow=0.12, tex=0.1)
            # one soft pale vein drifting across the slab
            vx, vy = x + rng.randint(3, w - 3), y0 + 2
            drift = rng.choice([-1, 1]) * rng.uniform(0.3, 0.8)
            for k in range(int(h * 1.4)):
                vx += drift + math.sin(k * 0.5) * 0.4
                vy += 0.7
                if vy >= y0 + h - 1:
                    break
                xi, yi = int(vx) % S, int(vy) % S
                if t.mat[yi, xi] == marble:
                    t.lv[yi, xi] += 0.14
            x += w
    fill_mortar(t, seam, 0.5)
    # a gold inlay line along every other horizontal seam, with studs where slabs meet
    for ri, (y0, h) in enumerate(rows):
        if ri % 2 == 0:
            m = t.yy == y0
            t.put(m, gold, 0.55)
            t.put(t.yy == (y0 + 1) % S, gold, 0.2)
    for (sx, sy) in ((0, 0), (32, 0), (21, 21), (53, 21), (10, 43), (42, 43)):
        m, _, _, d2 = wellipse(t, sx, sy, 1.6, 1.6)
        t.put(m, gold, 0.85 - d2 * 0.4)
    return t.render()


def fill_clock():
    rng = np.random.RandomState(13)
    t = Tex(S, S)
    plate = t.material(['#120e0d', '#1b1513', '#251d19', '#30261f', '#3d3027', '#4b3c30', '#5b4a3b', '#6c5a48'], 0.3)
    seam = t.material(['#070504', '#0d0a08'], 0.0)
    brass = t.material(['#2c1a0a', '#4a2e12', '#6c461c', '#925f28', '#b8803a', '#d8a456', '#f2cc80'], 0.0)
    rust = t.material(['#3a1a0e', '#56281a', '#723822'], 0.4)
    noise = fbm(S, S, rng, (16, 8, 4))
    for (x0, y0, w, h) in ((0, 0, 32, 32), (32, 0, 32, 20), (32, 20, 32, 12), (0, 32, 20, 32), (20, 32, 44, 32)):
        base = 0.42 + rng.uniform(-0.08, 0.08)
        block(t, plate, x0 + 1, y0 + 1, w - 1, h - 1, base, rng, noise, bevel=(0.2, 0.12, -0.24, -0.16), chip=False, pillow=0.05, tex=0.14)
        # rivets in the corners and along long edges
        xs_ = [x0 + 3, x0 + w - 3] + ([x0 + w // 2] if w > 36 else [])
        ys_ = [y0 + 3, y0 + h - 3] + ([y0 + h // 2] if h > 26 else [])
        for rx in xs_:
            for ry in ys_:
                m, nx, ny, d2 = wellipse(t, rx, ry, 1.5, 1.5)
                t.put(m, brass, 0.35 + sphere_shade(nx, ny, d2) * 0.55)
        # rust streaks running down from the top rivets
        for rx in xs_[:2]:
            if rng.rand() < 0.6:
                n = int(rng.randint(5, 12))
                m, _, _ = wrect(t, rx, y0 + 5, 1, n)
                t.put(m & (t.mat == plate), rust, 0.5)
    fill_mortar(t, seam, 0.5)
    # an embossed gear on the big lower plate
    gx, gy, R = 44, 48, 9
    dx = t.xx - gx + 0.5
    dy = t.yy - gy + 0.5
    r = np.hypot(dx, dy)
    a = np.arctan2(dy, dx)
    teeth = (np.cos(a * 8) > 0.3)
    ring = ((r <= R) & (r >= R - 2.5)) | ((r > R) & (r <= R + 2) & teeth)
    hub = r <= 2.5
    spokes = (r < R - 2) & (r > 2.5) & ((np.abs(np.sin(a * 2)) < 0.22))
    g = (ring | hub | spokes) & (t.mat == plate)
    t.lv[g] += 0.12
    edge = g & ~np.roll(g, 1, axis=0)
    t.lv[edge] += 0.1
    under = g & ~np.roll(g, -1, axis=0)
    t.lv[under] -= 0.18
    return t.render()


def fill_canyon():
    rng = np.random.RandomState(14)
    t = Tex(S, S)
    rock = t.material(['#1d0d0e', '#2b1416', '#3c1d1e', '#512826', '#68352e', '#814636', '#9c5a3e', '#b87048'], 0.35)
    band = t.material(['#2e1a12', '#43261a', '#5c3722', '#784a2c', '#955e36', '#b07642'], 0.35)
    pebble = t.material(['#2a1a18', '#45302a', '#64483c', '#86664e', '#a88664'], 0.0)
    seam = t.material(['#120708', '#1a0b0c'], 0.0)
    noise = fbm(S, S, rng, (16, 8, 4))
    # strata: wavy horizontal bands that tile (waves have whole periods across 64 px)
    xs = np.arange(S)
    edges = []
    for k, y in enumerate((0, 13, 24, 39, 50)):
        wave = 1.6 * np.sin(xs / S * 2 * math.pi * (1 + k % 2) + k) + 0.8 * np.sin(xs / S * 2 * math.pi * 3 + k * 2)
        edges.append(y + wave)
    for k in range(len(edges)):
        top = edges[k]
        bot = edges[(k + 1) % len(edges)] + (S if k == len(edges) - 1 else 0)
        yy = t.yy + 0.0
        yy2 = np.where(yy < top[None, :] - 4, yy + S, yy)
        m = (yy2 >= top[None, :]) & (yy2 < bot[None, :])
        mat = band if k % 2 else rock
        depth = (yy2 - top[None, :]) / np.maximum(1, bot[None, :] - top[None, :])
        lv = 0.48 + (k % 3) * 0.05 + (noise - 0.5) * 0.22 - depth * 0.18
        lv = np.where(yy2 - top[None, :] < 1.0, lv + 0.22, lv)
        t.put(m, mat, lv)
        # dark seam under each band
        sm = (np.abs(yy2 - top[None, :]) < 0.6) & m
        t.put(sm, seam, 0.5)
    # vertical cracks and embedded pebbles
    for _ in range(5):
        crack(t, seam, rng.randint(0, S), rng.randint(0, S), int(rng.randint(4, 10)), rng, lv=0.5, drift=(rng.choice([-1, 0, 1]), 1))
    for _ in range(11):
        cx, cy = rng.randint(0, S), rng.randint(0, S)
        rx, ry = rng.uniform(1.4, 3.2), rng.uniform(1.0, 2.2)
        m, nx, ny, d2 = wellipse(t, cx, cy, rx, ry)
        t.put(m, pebble, 0.4 + sphere_shade(nx, ny, d2) * 0.45)
    return t.render()


def fill_forest():
    rng = np.random.RandomState(15)
    t = Tex(S, S)
    soil = t.material(['#060808', '#0b0f0e', '#111816', '#17201d', '#1e2a25', '#26352e'], 0.45)
    stone = t.material(['#10161a', '#192127', '#232d35', '#2f3b45', '#3d4a55', '#4d5b66'], 0.0)
    root = t.material(['#140e0a', '#22170f', '#332316', '#46311e', '#5a4028'], 0.0)
    glow = t.material(['#2a8a7a', '#5fd8c0', '#b0fff0'], 0.0)
    noise = fbm(S, S, rng, (16, 8, 4))
    t.put(np.ones((S, S), bool), soil, 0.42 + (noise - 0.5) * 0.5)
    # rounded stones half buried in the soil
    for _ in range(9):
        cx, cy = rng.randint(0, S), rng.randint(0, S)
        rx, ry = rng.uniform(3, 6.5), rng.uniform(2.2, 4.2)
        m, nx, ny, d2 = wellipse(t, cx, cy, rx + 0.8, ry + 0.8)
        t.put(m, soil, 0.08)
        m, nx, ny, d2 = wellipse(t, cx, cy, rx, ry)
        t.put(m, stone, 0.38 + sphere_shade(nx, ny, d2) * 0.5 + rng.uniform(-0.08, 0.06))
    # roots: wandering threads that wrap around the tile
    for _ in range(5):
        x, y = rng.uniform(0, S), rng.uniform(0, S)
        ang = rng.uniform(0, 2 * math.pi)
        width = rng.choice([1, 1, 2])
        for k in range(int(rng.randint(30, 60))):
            ang += rng.uniform(-0.35, 0.35)
            x += math.cos(ang) * 0.9
            y += abs(math.sin(ang)) * 0.6 + 0.25
            for wx in range(width):
                xi, yi = int(x + wx) % S, int(y) % S
                if t.mat[yi, xi] == soil:
                    t.mat[yi, xi] = root
                    t.lv[yi, xi] = 0.45 + (0.3 if wx == 0 else 0.0)
                    yd = (yi + 1) % S
                    if t.mat[yd, xi] == soil:
                        t.lv[yd, xi] = 0.05
    # a few faint glowing fungus specks
    for _ in range(7):
        x, y = rng.randint(0, S), rng.randint(0, S)
        t.put(wrect(t, x, y, 1, 1)[0], glow, rng.uniform(0.2, 0.6))
    return t.render()


def fill_cradle():
    rng = np.random.RandomState(16)
    t = Tex(S, S)
    sand = t.material(['#2e2216', '#3e2e1e', '#523e28', '#685034', '#806440', '#987a4e', '#b2925e', '#caa872'], 0.3)
    seam = t.material(['#160f08', '#21170d'], 0.0)
    gold = t.material(['#4a300c', '#7a5216', '#a87a24', '#d4a83a', '#f0d070', '#fff2b8'], 0.0)
    noise = fbm(S, S, rng, (16, 8, 4))
    rows = course_rows([22, 20, 22], S)
    glyph_done = False
    for ri, (y0, h) in enumerate(rows):
        x = int(rng.randint(0, S))
        for w in split_widths(S, 20, 34, rng):
            base = 0.45 + rng.uniform(-0.08, 0.08)
            m = block(t, sand, x + 1, y0 + 1, w - 1, h - 1, base, rng, noise, bevel=(0.24, 0.14, -0.22, -0.14), pillow=0.12)
            # one stone carries a carved sun: a gilded disc with rays
            if not glyph_done and w >= 22 and ri == 1:
                glyph_done = True
                cx, cy = x + 1 + (w - 1) / 2.0, y0 + 1 + (h - 1) / 2.0
                dx = ((t.xx - cx + S / 2) % S) - S / 2 + 0.5
                dy = ((t.yy - cy + S / 2) % S) - S / 2 + 0.5
                r = np.hypot(dx, dy)
                a = np.arctan2(dy, dx)
                rays = (r > 4.2) & (r < 7.6) & (np.cos(a * 8) > 0.55) & m
                t.lv[rays] -= 0.2
                disc, nx, ny, d2 = wellipse(t, cx - 0.5, cy - 0.5, 3.4, 3.4)
                t.put(disc & m, gold, 0.4 + sphere_shade(nx, ny, d2) * 0.5)
            x += w
    fill_mortar(t, seam, 0.5)
    for _ in range(3):
        crack(t, seam, rng.randint(0, S), rng.randint(0, S), int(rng.randint(3, 7)), rng, lv=0.5, drift=(rng.choice([-1, 1]), 1))
    return t.render()


FILLS = {
    'Citadel': fill_citadel, 'Sanctum': fill_sanctum, 'Clock': fill_clock,
    'Canyon': fill_canyon, 'Forest': fill_forest, 'Cradle': fill_cradle,
}


# ---------------------------------------------------------------- top strips (64x24)
# Row TOP_SURFACE (8) is the walking line. Everything above it is decoration the feet stand in front of.

def blades(t, mat, rng, count, height=(2, 6), lv=(0.4, 0.95), xs=None):
    """Grass blades standing up from the walking line, leaning a little."""
    for i in range(count):
        x = xs[i] if xs is not None else rng.randint(0, t.w)
        hgt = int(rng.randint(height[0], height[1] + 1))
        lean = rng.choice([-1, 0, 0, 1])
        for k in range(hgt):
            xi = int(x + (lean if k >= hgt * 0.6 else 0)) % t.w
            yi = TOP_SURFACE - 1 - k
            if yi < 0:
                break
            t.put(wrect(t, xi, yi, 1, 1)[0], mat, lv[0] + (lv[1] - lv[0]) * (k / max(1, hgt - 1)))


def drips(t, mat, rng, y0, count, length=(2, 7), lv=0.3, width=(1, 3)):
    """Moss or roots hanging over the lip, longest in the middle of each drip."""
    for _ in range(count):
        x = rng.randint(0, t.w)
        w = int(rng.randint(width[0], width[1] + 1))
        L = int(rng.randint(length[0], length[1] + 1))
        for k in range(w):
            ll = L - abs(k - (w - 1) / 2.0) * 2
            m, xs, ys = wrect(t, x + k, y0, 1, max(1, int(ll)))
            m &= t.yy >= y0
            t.put(m, mat, lv + 0.12 * (ys == 0))


def under_shadow(t, y, alpha=0.55, mat=None):
    """A soft dark row under the lip so the top course seems to stick out over the fill."""
    m = (t.yy == y) & (t.mat == -1)
    t.put(m, mat, 0.0, alpha)
    m = (t.yy == y + 1) & (t.mat == -1)
    t.put(m, mat, 0.0, alpha * 0.45)


def top_citadel():
    rng = np.random.RandomState(21)
    t = Tex(TOP_W, TOP_H)
    stone = t.material(['#141422', '#1d1e2e', '#28293b', '#34364a', '#41455b', '#50556d', '#626881', '#767d96'], 0.25)
    moss = t.material(['#0b1c18', '#11291f', '#173a2b', '#1f4e39', '#2a6448', '#377a57', '#4a9268', '#62aa7c'], 0.35)
    dark = t.material(['#05050a'], 0.0)
    noise = fbm(TOP_W, TOP_H, rng, (8, 4), (0.6, 0.4))
    # capstones: 8 px tall slabs right under the walking line
    x = 0
    for w in (22, 20, 22):
        block(t, stone, x + 1, TOP_SURFACE, w - 1, 8, 0.5 + rng.uniform(-0.06, 0.06), rng, noise,
              bevel=(0.3, 0.12, -0.3, -0.15), chip=False, pillow=0.06, tex=0.1)
        m, _, _ = wrect(t, x, TOP_SURFACE, 1, 8)
        t.put(m, dark, 0.0)
        x += w
    under_shadow(t, TOP_SURFACE + 8, 0.6, dark)
    # moss carpet lying on the stones, a lumpy line 2-3 px over the walking line
    xs = np.arange(TOP_W)
    lump = 2.2 + 0.9 * np.sin(xs / TOP_W * 2 * math.pi * 3) + 0.7 * np.sin(xs / TOP_W * 2 * math.pi * 7 + 1)
    for x in range(TOP_W):
        top = TOP_SURFACE - int(round(lump[x]))
        for y in range(top, TOP_SURFACE + 2):
            k = (y - top) / max(1, TOP_SURFACE + 2 - top)
            t.put(wrect(t, x, y, 1, 1)[0], moss, 0.78 - k * 0.55 + rng.uniform(-0.06, 0.06))
    blades(t, moss, rng, 16, (2, 5), (0.45, 0.98))
    drips(t, moss, rng, TOP_SURFACE + 2, 9, (2, 9), 0.25)
    return t.render()


def top_sanctum():
    rng = np.random.RandomState(22)
    t = Tex(TOP_W, TOP_H)
    marble = t.material(['#272236', '#332d46', '#403958', '#4f476a', '#5f577d', '#716a92', '#8781a8', '#a19bc0'], 0.2)
    gold = t.material(['#3c260a', '#664214', '#94681e', '#c0922e', '#e0b648', '#f6da7c', '#fff4c4'], 0.0)
    dark = t.material(['#0c0a12'], 0.0)
    # gold rim on the walking line, a marble cornice with dentils below
    for y in range(TOP_SURFACE - 1, TOP_SURFACE + 3):
        lvl = {TOP_SURFACE - 1: 0.95, TOP_SURFACE: 0.75, TOP_SURFACE + 1: 0.5, TOP_SURFACE + 2: 0.22}[y]
        t.put(t.yy == y, gold, lvl)
    for y in range(TOP_SURFACE + 3, TOP_SURFACE + 9):
        k = (y - TOP_SURFACE - 3) / 5.0
        t.put(t.yy == y, marble, 0.78 - k * 0.42)
    # dentils: small blocks hanging under the cornice
    for x0 in range(0, TOP_W, 8):
        m, xs, ys = wrect(t, x0 + 1, TOP_SURFACE + 9, 5, 4)
        lv = 0.5 + 0.2 * (ys == 0) - 0.18 * (xs == 4) + 0.1 * (xs == 0)
        t.put(m, marble, lv)
    # little gold studs on the rim, a gem every 32 px
    for x0 in range(4, TOP_W, 16):
        t.put(wrect(t, x0, TOP_SURFACE + 1, 1, 1)[0], gold, 1.0)
    under_shadow(t, TOP_SURFACE + 13, 0.55, dark)
    m = (t.yy == TOP_SURFACE + 9) & (t.mat == -1)
    t.put(m, dark, 0.0, 0.5)
    return t.render()


def top_clock():
    rng = np.random.RandomState(23)
    t = Tex(TOP_W, TOP_H)
    brass = t.material(['#24160a', '#3e2810', '#5e3e18', '#82582a', '#a87a3a', '#cc9c52', '#ecc47a', '#fff0b8'], 0.0)
    iron = t.material(['#0e0b0a', '#1a1513', '#28201c', '#372c26', '#473a31', '#584a3e'], 0.2)
    dark = t.material(['#050403'], 0.0)
    # a polished brass rail on the walking line
    rail = {TOP_SURFACE - 2: 0.55, TOP_SURFACE - 1: 0.98, TOP_SURFACE: 0.8, TOP_SURFACE + 1: 0.6, TOP_SURFACE + 2: 0.38, TOP_SURFACE + 3: 0.18}
    for y, lvl in rail.items():
        t.put(t.yy == y, brass, lvl)
    # rivets along the rail
    for x0 in range(3, TOP_W, 8):
        m, nx, ny, d2 = wellipse(t, x0, TOP_SURFACE + 1, 1.3, 1.3)
        t.put(m, brass, 0.6 + sphere_shade(nx, ny, d2) * 0.5)
    # dark iron band with a toothed lower edge (like a rack gear)
    for y in range(TOP_SURFACE + 4, TOP_SURFACE + 9):
        t.put(t.yy == y, iron, 0.5 - (y - TOP_SURFACE - 4) * 0.08)
    for x0 in range(0, TOP_W, 4):
        m, xs, ys = wrect(t, x0, TOP_SURFACE + 9, 2, 2)
        t.put(m, iron, 0.35 - 0.15 * (ys == 1))
    under_shadow(t, TOP_SURFACE + 11, 0.55, dark)
    m = (t.yy == TOP_SURFACE + 9) & (t.mat == -1)
    t.put(m, dark, 0.0, 0.6)
    return t.render()


def top_canyon():
    rng = np.random.RandomState(24)
    t = Tex(TOP_W, TOP_H)
    sand = t.material(['#4a2214', '#6a3220', '#8c4628', '#b05e32', '#cc7a40', '#e29a56', '#f2bc78'], 0.35)
    crust = t.material(['#2a1210', '#3e1c18', '#542820', '#6c362a', '#864634'], 0.3)
    grass = t.material(['#3a1c10', '#5a3018', '#7e4a22', '#a66a30', '#c88a40'], 0.0)
    pebble = t.material(['#3c2620', '#5e4232', '#806048', '#a48264'], 0.0)
    dark = t.material(['#0e0506'], 0.0)
    xs = np.arange(TOP_W)
    surface = TOP_SURFACE - (1.0 + 0.7 * np.sin(xs / TOP_W * 2 * math.pi * 4) + 0.5 * np.sin(xs / TOP_W * 2 * math.pi * 9 + 2))
    noise = fbm(TOP_W, TOP_H, rng, (8, 4), (0.6, 0.4))
    for x in range(TOP_W):
        top = int(round(surface[x]))
        for y in range(top, TOP_SURFACE + 5):
            k = (y - top) / max(1, TOP_SURFACE + 5 - top)
            t.put(wrect(t, x, y, 1, 1)[0], sand, 0.86 - k * 0.6 + (noise[y, x] - 0.5) * 0.2)
        # cracked crust under the sand
        bottom = TOP_SURFACE + 5 + int(2 + 2 * math.sin(x * 0.7) + (x % 5 == 0))
        for y in range(TOP_SURFACE + 5, bottom):
            t.put(wrect(t, x, y, 1, 1)[0], crust, 0.55 - (y - TOP_SURFACE - 5) * 0.12)
    for x0 in (5, 18, 29, 44, 57):
        m, xs2, ys2 = wrect(t, x0, TOP_SURFACE + 4, 1, 5)
        t.put(m & (t.mat >= 0), dark, 0.0)
    for _ in range(6):
        cx, cy = rng.randint(0, TOP_W), TOP_SURFACE - 1
        m, nx, ny, d2 = wellipse(t, cx, cy, rng.uniform(1.2, 2.2), rng.uniform(0.9, 1.4))
        t.put(m, pebble, 0.4 + sphere_shade(nx, ny, d2) * 0.45)
    blades(t, grass, rng, 9, (2, 5), (0.35, 0.95))
    under_shadow(t, TOP_SURFACE + 9, 0.45, dark)
    return t.render()


def top_forest():
    rng = np.random.RandomState(25)
    t = Tex(TOP_W, TOP_H)
    grass = t.material(['#08140f', '#0d1f17', '#132c20', '#1a3c2b', '#224e37', '#2c6244', '#397854', '#4c9068', '#64aa80'], 0.35)
    soil = t.material(['#060807', '#0c100e', '#131a16'], 0.3)
    root = t.material(['#140e0a', '#24180f', '#382618', '#4c3622'], 0.0)
    flower = t.material(['#5a7ab0', '#90b4e8', '#d8ecff'], 0.0)
    glow = t.material(['#3aa894', '#7ae8d0', '#d0fff4'], 0.0)
    xs = np.arange(TOP_W)
    lump = 2.6 + 1.0 * np.sin(xs / TOP_W * 2 * math.pi * 3 + 0.5) + 0.8 * np.sin(xs / TOP_W * 2 * math.pi * 8)
    for x in range(TOP_W):
        top = TOP_SURFACE - int(round(lump[x]))
        bottom = TOP_SURFACE + 4 + int(1.5 + 1.5 * math.sin(x * 0.55))
        for y in range(top, bottom):
            k = (y - top) / max(1, bottom - top)
            t.put(wrect(t, x, y, 1, 1)[0], grass, 0.82 - k * 0.7 + rng.uniform(-0.07, 0.07))
        for y in range(bottom, bottom + 2):
            t.put(wrect(t, x, y, 1, 1)[0], soil, 0.3)
    blades(t, grass, rng, 26, (2, 7), (0.45, 1.0))
    # roots hanging out under the turf
    for _ in range(6):
        x = rng.randint(0, TOP_W)
        y = TOP_SURFACE + 5
        for k in range(int(rng.randint(4, 12))):
            x += rng.choice([-1, 0, 0, 1])
            y += 1
            if y >= TOP_H:
                break
            t.put(wrect(t, x, y, 1, 1)[0], root, 0.55 - k * 0.03)
    drips(t, grass, rng, TOP_SURFACE + 5, 6, (2, 6), 0.2)
    for x0 in (11, 37, 52):
        y0 = TOP_SURFACE - 4 - rng.randint(0, 2)
        t.put(wrect(t, x0, y0 + 1, 1, 3)[0], grass, 0.6)
        t.put(wrect(t, x0, y0, 1, 1)[0], flower, 0.9)
        t.put(wrect(t, x0 - 1, y0, 1, 1)[0], flower, 0.4)
        t.put(wrect(t, x0 + 1, y0, 1, 1)[0], flower, 0.4)
    for x0 in (25, 60):
        t.put(wrect(t, x0, TOP_SURFACE + 2, 1, 1)[0], glow, 0.8)
    return t.render()


def top_cradle():
    rng = np.random.RandomState(26)
    t = Tex(TOP_W, TOP_H)
    sand = t.material(['#3a2c1c', '#4e3c26', '#645032', '#7c6640', '#967e50', '#b09862', '#cab27a', '#e2cc96'], 0.2)
    gold = t.material(['#3c260a', '#664214', '#94681e', '#c0922e', '#e0b648', '#f6da7c', '#fff4c4'], 0.0)
    dark = t.material(['#120c06'], 0.0)
    # gilded rim with a running sun pattern, a sandstone fascia under it
    for y, lvl in {TOP_SURFACE - 1: 0.9, TOP_SURFACE: 0.7, TOP_SURFACE + 1: 0.45}.items():
        t.put(t.yy == y, gold, lvl)
    for y in range(TOP_SURFACE + 2, TOP_SURFACE + 10):
        k = (y - TOP_SURFACE - 2) / 7.0
        t.put(t.yy == y, sand, 0.72 - k * 0.4)
    for x0 in range(8, TOP_W, 16):
        cx, cy = x0, TOP_SURFACE + 5.5
        dx = t.xx - cx + 0.5
        dy = t.yy - cy + 0.5
        r = np.hypot(dx, dy)
        a = np.arctan2(dy, dx)
        rays = (r > 2.2) & (r < 4.4) & (np.cos(a * 6) > 0.5) & (t.mat == sand)
        t.put(rays, gold, 0.5)
        m, nx, ny, d2 = wellipse(t, cx - 0.5, cy - 0.5, 1.8, 1.8)
        t.put(m, gold, 0.5 + sphere_shade(nx, ny, d2) * 0.45)
    for x0 in range(0, TOP_W, 16):
        t.put(wrect(t, x0, TOP_SURFACE + 2, 1, 8)[0], dark, 0.0, 0.6)
    under_shadow(t, TOP_SURFACE + 10, 0.55, dark)
    return t.render()


TOPS = {
    'Citadel': top_citadel, 'Sanctum': top_sanctum, 'Clock': top_clock,
    'Canyon': top_canyon, 'Forest': top_forest, 'Cradle': top_cradle,
}


# ---------------------------------------------------------------- platforms (64x16) and their ends (8x16)

def plat_citadel(end=False):
    rng = np.random.RandomState(31)
    w = END_W if end else PLAT_W
    t = Tex(w, PLAT_H)
    wood = t.material(['#140c08', '#22160e', '#342216', '#48301e', '#5e4028', '#765234', '#8e6642'], 0.25)
    iron = t.material(['#0e0d12', '#1c1a22', '#2c2a34', '#403e4a', '#5a5866', '#7a788a'], 0.0)
    moss = t.material(['#11291f', '#1f4e39', '#377a57', '#4a9268'], 0.0)
    noise = fbm(w, PLAT_H, rng, (8, 4), (0.6, 0.4)) if not end else rng.rand(PLAT_H, w) * 0.3 + 0.35
    if not end:
        # two thick planks, grain running sideways, an iron band every 32 px
        for (y0, h) in ((0, 7), (7, 6)):
            m, xs, ys = wrect(t, 0, y0, w, h)
            lv = 0.5 + (noise - 0.5) * 0.35 + 0.25 * (ys == 0) - 0.3 * (ys == h - 1)
            lv += 0.08 * np.sin(t.xx * 0.9 + t.yy * 3)
            t.put(m, wood, lv)
        for x0 in (6, 38):
            m, xs, ys = wrect(t, x0, 0, 4, 13)
            t.put(m, iron, 0.45 + 0.3 * (xs == 0) - 0.25 * (xs == 3))
            t.put(wrect(t, x0 + 1, 3, 2, 1)[0] | wrect(t, x0 + 1, 9, 2, 1)[0], iron, 0.95)
        for x0 in (20, 52):
            t.put(wrect(t, x0, 7, 9, 1)[0], wood, 0.05)
        for x in range(0, w, 1):
            if rng.rand() < 0.35:
                t.put(wrect(t, x, 0, 1, 1)[0], moss, rng.uniform(0.3, 1.0))
        t.put(wrect(t, 0, 13, w, 1)[0], iron, 0.0, 0.5)
    else:
        # the cut end of the planks with an iron cap
        m, xs, ys = wrect(t, 0, 0, 5, 13)
        t.put(m, wood, 0.42 + 0.2 * (ys == 0) - 0.2 * (xs == 4) + noise * 0.1)
        m, xs, ys = wrect(t, 5, 0, 2, 13)
        t.put(m, iron, 0.4 + 0.3 * (xs == 0))
        t.put(wrect(t, 0, 7, 5, 1)[0], wood, 0.05)
    return t.render()


def plat_sanctum(end=False):
    w = END_W if end else PLAT_W
    t = Tex(w, PLAT_H)
    marble = t.material(['#272236', '#332d46', '#403958', '#4f476a', '#5f577d', '#716a92', '#8781a8', '#a19bc0'], 0.2)
    gold = t.material(['#3c260a', '#664214', '#94681e', '#c0922e', '#e0b648', '#f6da7c', '#fff4c4'], 0.0)
    for y, lvl in {0: 0.95, 1: 0.7, 2: 0.4}.items():
        t.put(t.yy == y, gold, lvl)
    for y in range(3, 10):
        t.put((t.yy == y), marble, 0.8 - (y - 3) * 0.07)
    for y in range(10, 13):
        t.put((t.yy == y) & (t.xx % 8 >= (1 if y == 12 else 0)) & (t.xx % 8 <= (6 if y < 12 else 5)), marble, 0.4 - (y - 10) * 0.1)
    if not end:
        for x0 in range(8, w, 16):
            m, nx, ny, d2 = wellipse(t, x0, 6, 1.6, 1.6)
            t.put(m, gold, 0.5 + sphere_shade(nx, ny, d2) * 0.45)
    else:
        m = t.xx >= w - 2
        t.mat[m & (t.mat >= 0)] = -1
        t.put((t.xx == w - 3) & (t.yy < 10), gold, 0.3)
    return t.render()


def plat_clock(end=False):
    w = END_W if end else PLAT_W
    t = Tex(w, PLAT_H)
    iron = t.material(['#0e0b0a', '#1a1513', '#28201c', '#372c26', '#473a31', '#584a3e', '#6c5c4c'], 0.15)
    brass = t.material(['#24160a', '#3e2810', '#5e3e18', '#82582a', '#a87a3a', '#cc9c52', '#ecc47a'], 0.0)
    # an I-beam: top flange, web with round lightening holes, bottom flange
    t.put(t.yy == 0, brass, 0.9)
    t.put(t.yy == 1, brass, 0.6)
    t.put((t.yy >= 2) & (t.yy <= 3), iron, 0.6)
    t.put((t.yy >= 4) & (t.yy <= 10), iron, 0.36)
    t.put((t.yy >= 11) & (t.yy <= 12), iron, 0.5)
    t.put(t.yy == 13, iron, 0.2)
    if not end:
        for x0 in range(8, w, 16):
            m, nx, ny, d2 = wellipse(t, x0, 7.5, 3.2, 2.6)
            t.mat[m] = -1
            ring = wellipse(t, x0, 7.5, 4.0, 3.4)[0] & ~m
            t.lv[ring & (t.yy < 8)] -= 0.15
            t.lv[ring & (t.yy >= 8)] += 0.12
        for x0 in range(0, w, 16):
            for yy in (2, 12):
                m, nx, ny, d2 = wellipse(t, x0 + 0.5, yy + 0.5, 1.1, 1.1)
                t.put(m, brass, 0.55 + sphere_shade(nx, ny, d2) * 0.4)
    else:
        t.put((t.xx >= w - 3) & (t.yy <= 13), iron, 0.25)
        t.put((t.xx == w - 3) & (t.yy <= 13), iron, 0.5)
    return t.render()


def plat_canyon(end=False):
    rng = np.random.RandomState(34)
    w = END_W if end else PLAT_W
    t = Tex(w, PLAT_H)
    rock = t.material(['#1d0d0e', '#2b1416', '#3c1d1e', '#512826', '#68352e', '#814636', '#9c5a3e', '#b87048'], 0.35)
    sand = t.material(['#6a3220', '#8c4628', '#b05e32', '#cc7a40', '#e29a56'], 0.3)
    noise = rng.rand(PLAT_H, w)
    xs = np.arange(w)
    if not end:
        bottom = 10 + 2.0 * np.sin(xs / w * 2 * math.pi * 3) + 1.5 * np.sin(xs / w * 2 * math.pi * 7 + 1)
    else:
        bottom = 11 - xs * 1.3
    for x in range(w):
        b = int(round(bottom[x]))
        for y in range(0, max(1, b)):
            k = y / max(1, b)
            t.put(wrect(t, x, y, 1, 1)[0], rock, 0.62 - k * 0.45 + (noise[y, x] - 0.5) * 0.15)
        for y in range(0, 2):
            t.put(wrect(t, x, y, 1, 1)[0], sand, 0.85 - y * 0.35)
    return t.render()


def plat_forest(end=False):
    rng = np.random.RandomState(35)
    w = END_W if end else PLAT_W
    t = Tex(w, PLAT_H)
    bark = t.material(['#0a0c0b', '#131714', '#1c221e', '#262e28', '#313b33', '#3d4a40', '#4a5a4c'], 0.2)
    ring_ = t.material(['#2a1e12', '#4a3622', '#6a5034', '#8a6c48'], 0.0)
    moss = t.material(['#0d1f17', '#1a3c2b', '#2c6244', '#4c9068', '#64aa80'], 0.3)
    glow = t.material(['#3aa894', '#7ae8d0'], 0.0)
    # a round log lying on its side: shaded like a cylinder, bark furrows, moss on top
    for y in range(1, 13):
        ny = (y - 6.5) / 6.0
        shade = 0.55 - ny * 0.35 - (ny * ny) * 0.25
        t.put(t.yy == y, bark, shade)
    if not end:
        for _ in range(9):
            x = rng.randint(0, w)
            y = rng.randint(3, 11)
            t.put(wrect(t, x, y, int(rng.randint(3, 8)), 1)[0], bark, 0.12)
        for x in range(w):
            top = int(-0.5 + 1.2 * math.sin(x * 0.4) + (rng.rand() < 0.3))
            for y in range(max(0, top), 3):
                t.put(wrect(t, x, y, 1, 1)[0], moss, 0.85 - y * 0.25 + rng.uniform(-0.1, 0.1))
        for x0 in (14, 47):
            t.put(wrect(t, x0, 10, 1, 1)[0], glow, 0.6)
    else:
        # cut face of the log: rings
        cx, cy = 3.5, 6.5
        dx = t.xx - cx
        dy = t.yy - cy
        r = np.hypot(dx * 1.6, dy)
        m = r < 6.2
        t.put(m, ring_, 0.55 - (np.sin(r * 1.8) > 0.4) * 0.25 - (r > 5.2) * 0.3)
        t.mat[(t.xx > 6)] = -1
    return t.render()


def plat_cradle(end=False):
    w = END_W if end else PLAT_W
    t = Tex(w, PLAT_H)
    sand = t.material(['#3a2c1c', '#4e3c26', '#645032', '#7c6640', '#967e50', '#b09862', '#cab27a', '#e2cc96'], 0.2)
    gold = t.material(['#3c260a', '#664214', '#94681e', '#c0922e', '#e0b648', '#f6da7c', '#fff4c4'], 0.0)
    for y, lvl in {0: 0.9, 1: 0.6}.items():
        t.put(t.yy == y, gold, lvl)
    for y in range(2, 10):
        t.put(t.yy == y, sand, 0.78 - (y - 2) * 0.06)
    for y in range(10, 12):
        t.put(t.yy == y, gold, 0.35 - (y - 10) * 0.15)
    if not end:
        # little gilded tassels hanging under the slab
        for x0 in range(4, w, 12):
            t.put(wrect(t, x0, 12, 1, 2)[0], gold, 0.5)
            t.put(wrect(t, x0, 14, 1, 1)[0], gold, 0.85)
        for x0 in range(10, w, 12):
            m, nx, ny, d2 = wellipse(t, x0, 5.5, 1.6, 1.6)
            t.put(m, gold, 0.5 + sphere_shade(nx, ny, d2) * 0.45)
    else:
        t.mat[(t.xx >= w - 2)] = -1
        t.put((t.xx == w - 3) & (t.yy < 12), gold, 0.3)
    return t.render()


PLATS = {
    'Citadel': plat_citadel, 'Sanctum': plat_sanctum, 'Clock': plat_clock,
    'Canyon': plat_canyon, 'Forest': plat_forest, 'Cradle': plat_cradle,
}


def all_terrain():
    """name -> (image, pivot) for build.py. Fills and tops are tiled, so their pivot is the centre."""
    out = {}
    for look in LOOKS:
        out['Terra_' + look] = FILLS[look]()
        out['TerraTop_' + look] = TOPS[look]()
        out['Plat_' + look] = PLATS[look](False)
        out['PlatEnd_' + look] = PLATS[look](True)
    return out


# ---------------------------------------------------------------- preview

def preview_scene(path, scale=3):
    """A strip of ground with a raised block, a gap, a platform and a wall for every region, as the game lays them."""
    from PIL import Image
    imgs = all_terrain()
    W, H = 320, 150
    sheets = []
    for look in LOOKS:
        canvas = Image.new('RGBA', (W, H), (16, 14, 22, 255))
        fill = Image.fromarray(imgs['Terra_' + look], 'RGBA')
        top = Image.fromarray(imgs['TerraTop_' + look], 'RGBA')
        plat = Image.fromarray(imgs['Plat_' + look], 'RGBA')
        end = Image.fromarray(imgs['PlatEnd_' + look], 'RGBA')
        ground_y = 96

        def tile_fill(x0, y0, x1, y1):
            for ty in range(y0, y1, S):
                for tx in range(x0, x1, S):
                    crop = fill.crop((0, 0, min(S, x1 - tx), min(S, y1 - ty)))
                    canvas.alpha_composite(crop, (tx, ty))

        def tile_top(x0, x1, y):
            for tx in range(x0, x1, TOP_W):
                crop = top.crop((0, 0, min(TOP_W, x1 - tx), TOP_H))
                canvas.alpha_composite(crop, (tx, y - TOP_SURFACE))

        tile_fill(0, ground_y, 190, H)
        tile_fill(226, ground_y, W, H)
        tile_fill(0, 0, 16, ground_y)
        tile_fill(110, ground_y - 40, 160, ground_y)
        # depth fade
        arr = np.array(canvas).astype(float)
        for y in range(ground_y, H):
            k = min(1.0, max(0.0, (y - ground_y - 18) / 50.0)) ** 1.3 * 0.9
            arr[y, :, :3] *= (1 - k)
        canvas = Image.fromarray(arr.astype(np.uint8), 'RGBA')
        tile_top(16, 110, ground_y)
        tile_top(110, 160, ground_y - 40)
        tile_top(160, 190, ground_y)
        tile_top(226, W, ground_y)
        for tx in range(196, 196 + 96, PLAT_W):
            canvas.alpha_composite(plat.crop((0, 0, min(PLAT_W, 292 - tx), PLAT_H)), (tx, ground_y - 56))
        canvas.alpha_composite(end, (292, ground_y - 56))
        canvas.alpha_composite(end.transpose(Image.FLIP_LEFT_RIGHT), (196 - END_W, ground_y - 56))
        sheets.append(canvas.resize((W * scale, H * scale), Image.NEAREST))
    out = Image.new('RGBA', (W * scale * 2 + 8, (H * scale + 8) * 3), (0, 0, 0, 255))
    for i, s in enumerate(sheets):
        out.alpha_composite(s, ((i % 2) * (W * scale + 8), (i // 2) * (H * scale + 8)))
    out.save(path)
    return path


if __name__ == '__main__':
    import sys
    preview_scene(sys.argv[1] if len(sys.argv) > 1 else 'terrain_preview.png')
