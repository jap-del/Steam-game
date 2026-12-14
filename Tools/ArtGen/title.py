"""Main menu backdrop: a dusk land under the noon sun that never moves.

Three layers that drift a little for depth: the far range with the captive citadel and the stopped clock tower,
the mid hills with pines and ruins, and the near cliff the child stands on. Colours are final (not tinted).
Each layer is 32 px per unit. The game lines them up in PrototypeGame (TitleStage.cs), so keep the sizes and the
cliff-top row (NEAR_TOP) in step with it.
"""
import math
import numpy as np
from px import hexc, BAYER, poly_mask, preview

PPU = 32
FAR_W, FAR_H = 1216, 240
MID_W, MID_H = 1216, 224
NEAR_W, NEAR_H = 640, 160
NEAR_TOP = 40          # row of the cliff top the child stands on
SUN_X = 6.5            # world x of the sun (image centre is x = 0)


def col(h, a=255):
    return np.array(hexc(h, a), dtype=np.uint8)


def blank(w, h):
    return np.zeros((h, w, 4), dtype=np.uint8)


def ridge(w, base, waves, seed):
    rng = np.random.default_rng(seed)
    x = np.arange(w, dtype=float)
    y = np.full(w, float(base))
    for amp, period in waves:
        y += amp * np.sin(x / period * math.tau + rng.uniform(0, math.tau))
    return y


def fill_ridge(img, top, colors, bottom=None):
    """Fill every column from its ridge row down, with a dithered vertical blend through colors."""
    h, w = img.shape[:2]
    bottom = h if bottom is None else bottom
    stops = [np.array(hexc(c), dtype=float) for c in colors]
    for x in range(w):
        y0 = max(0, int(round(top[x])))
        for y in range(y0, bottom):
            t = (y - top.min()) / max(1.0, bottom - top.min())
            t = min(1.0, max(0.0, t + BAYER[y % 4, x % 4] * 0.18))
            k = t * (len(stops) - 1)
            i = min(len(stops) - 2, int(k))
            f = k - i
            # posterize to the nearest stop so the blend reads as pixel art, not a smooth gradient
            img[y, x] = stops[i] if f < 0.5 else stops[i + 1]


def rim(img, top, color_near, color_far, sun_px, reach):
    """Light the top pixel of a ridge on the side that faces the sun."""
    h, w = img.shape[:2]
    for x in range(1, w - 1):
        y = int(round(top[x]))
        if y < 0 or y >= h:
            continue
        d = abs(x - sun_px) / reach
        if d > 1.2:
            continue
        # only slopes that face the sun catch the light
        faces = (top[x + 1] - top[x - 1]) * (1 if x < sun_px else -1) > -0.6
        if not faces:
            continue
        img[y, x] = col(color_near if d < 0.55 else color_far)
        if d < 0.3 and y + 1 < h:
            img[y + 1, x] = col(color_far)


def rect(img, x0, y0, x1, y1, color):
    h, w = img.shape[:2]
    x0, x1 = max(0, int(x0)), min(w, int(x1))
    y0, y1 = max(0, int(y0)), min(h, int(y1))
    if x1 > x0 and y1 > y0:
        img[y0:y1, x0:x1] = color


def poly(img, pts, color):
    h, w = img.shape[:2]
    m = poly_mask(pts, w, h)
    img[m] = color


def disc(img, cx, cy, r, color):
    h, w = img.shape[:2]
    yy, xx = np.mgrid[0:h, 0:w]
    m = (xx + 0.5 - cx) ** 2 + (yy + 0.5 - cy) ** 2 <= r * r
    img[m] = color


def crenel(img, x0, x1, y, color, tooth=3):
    for x in range(int(x0), int(x1), tooth * 2):
        rect(img, x, y - tooth, x + tooth, y, color)


def window(img, x, y, lit):
    rect(img, x, y, x + 2, y + 3, col('#ffd98a') if lit else col('#4a2f5e'))
    if lit:
        img[int(y), int(x)] = col('#fff3c8')


# ---------------------------------------------------------------- far range

def title_far():
    img = blank(FAR_W, FAR_H)
    sun_px = FAR_W / 2 + SUN_X * PPU
    back = ridge(FAR_W, 138, [(16, 420), (9, 170), (4, 61), (1.5, 23)], 3)
    fill_ridge(img, back, ['#4a2c60', '#58325f', '#6a3a5e'])
    rim(img, back, '#c08aa0', '#8e5f86', sun_px, 330)

    front = ridge(FAR_W, 176, [(10, 300), (6, 120), (2.5, 41), (1, 13)], 9)
    fill_ridge(img, front, ['#352049', '#42264f', '#4f2c55'])
    rim(img, front, '#a8708f', '#6e4570', sun_px, 300)

    keep = col('#2c1a40')
    # the captive citadel on a crag at the left: a keep, two towers and a broken one
    base = int(front[450]) - 6
    poly(img, [(364, FAR_H), (376, base + 10), (394, base + 4), (506, base + 4), (528, base + 12), (546, FAR_H)], keep)
    rect(img, 400, base - 58, 500, base + 8, keep)
    crenel(img, 400, 500, base - 58, keep)
    rect(img, 382, base - 82, 406, base + 8, keep)
    crenel(img, 382, 406, base - 82, keep, 2)
    poly(img, [(378, base - 82), (394, base - 104), (410, base - 82)], keep)
    rect(img, 490, base - 92, 516, base + 8, keep)
    poly(img, [(486, base - 92), (503, base - 122), (520, base - 92)], keep)
    rect(img, 502, base - 130, 504, base - 120, keep)
    # banner without a shadow, pale
    rect(img, 504, base - 130, 512, base - 125, col('#e8d9b8'))
    # broken tower: jagged top
    rect(img, 436, base - 78, 456, base - 50, keep)
    poly(img, [(436, base - 78), (440, base - 86), (445, base - 80), (450, base - 90), (456, base - 78)], keep)
    # gate
    poly(img, [(440, base + 8), (440, base - 14), (450, base - 22), (460, base - 14), (460, base + 8)], col('#1c1029'))
    for (x, y, lit) in ((390, base - 70, 1), (394, base - 50, 0), (412, base - 40, 1), (426, base - 30, 1), (472, base - 40, 0),
                        (484, base - 26, 1), (498, base - 78, 1), (506, base - 60, 1), (446, base - 66, 0)):
        window(img, x, y, lit)

    # the sanctum dome in the middle distance
    dbase = int(back[620]) + 10
    disc(img, 620, dbase - 18, 20, col('#3c2452'))
    rect(img, 600, dbase - 18, 640, dbase + 14, col('#3c2452'))
    rect(img, 618, dbase - 52, 622, dbase - 36, col('#3c2452'))
    for x in (606, 616, 626):
        rect(img, x, dbase - 10, x + 6, dbase + 14, col('#2e1b40'))

    # the stopped clock tower, black against the sun
    tower = col('#221433')
    tx = 872
    tbase = int(front[tx]) - 4
    poly(img, [(tx - 46, FAR_H), (tx - 34, tbase + 30), (tx - 26, tbase + 22), (tx - 20, tbase + 6), (tx + 18, tbase + 4),
               (tx + 24, tbase + 18), (tx + 34, tbase + 26), (tx + 50, FAR_H)], tower)
    rect(img, tx - 10, tbase - 96, tx + 10, tbase + 8, tower)
    rect(img, tx - 14, tbase - 100, tx + 14, tbase - 94, tower)
    rect(img, tx - 8, tbase - 120, tx + 8, tbase - 100, tower)
    poly(img, [(tx - 11, tbase - 120), (tx, tbase - 140), (tx + 11, tbase - 120)], tower)
    rect(img, tx - 1, tbase - 146, tx + 1, tbase - 138, tower)
    # clock face: a pale ring, hands stopped at noon
    cy = tbase - 78
    disc(img, tx, cy, 8.5, col('#d9b77a'))
    disc(img, tx, cy, 7, col('#3a2448'))
    rect(img, tx - 0.5, cy - 6, tx + 1, cy + 1, col('#f2dca8'))
    for k in range(12):
        a = k / 12 * math.tau
        img[int(cy + math.sin(a) * 6), int(tx + math.cos(a) * 6)] = col('#b89058')
    for (x, y, lit) in ((tx - 1, tbase - 56, 1), (tx - 1, tbase - 36, 0), (tx - 1, tbase - 112, 1)):
        window(img, x, y, lit)

    # a far town at the foot of the range
    rng = np.random.default_rng(21)
    for k in range(30):
        x = 560 + k * 5 + rng.integers(-1, 2)
        hgt = rng.integers(3, 7)
        y = int(front[min(FAR_W - 1, x)]) + 12
        rect(img, x, y - hgt, x + 4, y + 6, col('#2e1c40'))
        poly(img, [(x - 1, y - hgt), (x + 2, y - hgt - 3), (x + 5, y - hgt)], col('#2e1c40'))
        if rng.random() < 0.4:
            img[y - hgt + 2, x + 1] = col('#ffc870')
    return img


# ---------------------------------------------------------------- mid hills

def pine(img, x, y, hgt, color):
    w = hgt * 0.36
    for k in range(4):
        t = k / 4
        top = y - hgt + t * hgt * 0.75
        half = w * (0.45 + t * 0.55)
        poly(img, [(x - half, top + hgt * 0.32), (x, top), (x + half, top + hgt * 0.32)], color)
    rect(img, x - 1, y - hgt * 0.2, x + 1, y + 2, color)


def dead_tree(img, x, y, hgt, color, seed):
    rng = np.random.default_rng(seed)
    rect(img, x - 1, y - hgt, x + 2, y + 2, color)
    for k in range(4):
        by = y - hgt * (0.45 + k * 0.14)
        side = 1 if k % 2 else -1
        ln = rng.integers(5, 10)
        for s in range(ln):
            img[int(by - s * 0.6), int(x + side * s)] = color


def title_mid():
    img = blank(MID_W, MID_H)
    sun_px = MID_W / 2 + SUN_X * PPU
    top = ridge(MID_W, 50, [(12, 380), (6, 140), (2, 47), (1, 17)], 15)
    fill_ridge(img, top, ['#24163a', '#1c1130', '#150c25', '#110a1d'])
    rim(img, top, '#7a4a78', '#4e3060', sun_px, 260)
    c = col('#1f1334')
    rng = np.random.default_rng(5)
    x = 8
    while x < MID_W - 8:
        y = int(top[int(x)]) + 3
        if 470 < x < 600:
            x += 14
            continue
        if rng.random() < 0.18:
            dead_tree(img, x, y, int(rng.integers(14, 24)), c, int(x))
        else:
            pine(img, x, y, int(rng.integers(14, 34)), c)
        x += int(rng.integers(6, 22))
    # ruins: broken columns of an old colonnade, tops snapped off
    y = int(top[530]) + 4
    for (x0, hgt, cut) in ((494, 26, 1), (516, 18, -1), (540, 30, 1), (562, 12, -1)):
        rect(img, x0, y - hgt, x0 + 6, y + 4, c)
        rect(img, x0 - 2, y - 2, x0 + 8, y + 4, c)
        poly(img, [(x0, y - hgt), (x0 + 6, y - hgt), (x0 + (6 if cut > 0 else 0), y - hgt - 4)], c)
    rect(img, 506, y - 3, 524, y + 4, c)
    return img


# ---------------------------------------------------------------- near cliff

def title_near():
    img = blank(NEAR_W, NEAR_H)
    edge = 476
    top = np.full(NEAR_W, np.nan)
    x = np.arange(NEAR_W, dtype=float)
    flat = NEAR_TOP + 1.2 * np.sin(x / 37.0) + 0.8 * np.sin(x / 11.0 + 1)
    flat[380:edge] = NEAR_TOP          # where the child walks: level ground
    top[:edge] = flat[:edge]
    # the cliff drops away in steps of broken rock
    for i in range(edge, NEAR_W):
        t = (i - edge) / 30.0
        top[i] = NEAR_TOP + t * t * 26 + 6 * max(0.0, t - 1.0) ** 1.5 * 6
    top = np.where(top > NEAR_H, NEAR_H + 1, top)
    fill_ridge(img, np.nan_to_num(top, nan=NEAR_H + 1), ['#140c22', '#0e0918', '#0a0612', '#07040d'])
    # rim light from the sun on the right
    for i in range(1, NEAR_W - 1):
        y = int(round(top[i]))
        if y >= NEAR_H:
            continue
        d = (NEAR_W - i) / NEAR_W
        img[y, i] = col('#5e4380' if d < 0.4 else '#3a2a55')
        if i > edge - 40 and y + 1 < NEAR_H:
            img[y + 1, i] = col('#3a2a55')
    # rocks on the drop
    rng = np.random.default_rng(11)
    for k in range(9):
        rx = edge + rng.integers(-10, 120)
        if rx >= NEAR_W:
            continue
        ry = int(top[min(NEAR_W - 1, rx)]) + rng.integers(0, 4)
        r = rng.integers(3, 7)
        disc(img, rx, ry, r, col('#0f0a1a'))
        img[max(0, ry - r), rx] = col('#4a3466')
    # grass blades along the top
    for i in range(0, edge + 20, 2):
        if i >= NEAR_W:
            break
        y = int(round(top[i]))
        hgt = rng.integers(1, 6)
        lean = rng.choice([-1, 0, 0, 1])
        for s in range(hgt):
            yy = y - 1 - s
            xx = i + (lean if s > hgt // 2 else 0)
            if 0 <= yy < NEAR_H and 0 <= xx < NEAR_W:
                img[yy, xx] = col('#140c22' if s < hgt - 1 else ('#4b3866' if i > 300 else '#2a1d40'))
    # small night flowers that glow faintly
    for k in range(14):
        fx = int(rng.integers(10, edge - 10))
        fy = int(round(top[fx])) - int(rng.integers(2, 5))
        c = col(['#b48cff', '#8fd0ff', '#ffd27a'][k % 3])
        img[fy, fx] = c
        img[fy + 1, fx] = col('#2a1d40')
    # a banner pole stuck in the ground, its cloth torn
    px_ = 120
    py_ = int(round(top[px_]))
    rect(img, px_, py_ - 58, px_ + 2, py_ + 2, col('#1a1028'))
    poly(img, [(px_ + 2, py_ - 56), (px_ + 26, py_ - 52), (px_ + 20, py_ - 46), (px_ + 27, py_ - 40), (px_ + 16, py_ - 38),
               (px_ + 22, py_ - 30), (px_ + 2, py_ - 34)], col('#3a2058'))
    poly(img, [(px_ + 2, py_ - 56), (px_ + 26, py_ - 52), (px_ + 24, py_ - 50), (px_ + 2, py_ - 53)], col('#5a3a80'))
    # a ring of old standing stones
    for (sx, sh) in ((40, 18), (58, 26), (210, 14)):
        sy = int(round(top[sx]))
        poly(img, [(sx - 4, sy + 2), (sx - 3, sy - sh), (sx + 1, sy - sh - 3), (sx + 4, sy - sh + 1), (sx + 4, sy + 2)], col('#120b1e'))
        img[sy - sh - 2, sx] = col('#3a2a55')
    return img


ALL = {
    'TitleFar': title_far,
    'TitleMid': title_mid,
    'TitleNear': title_near,
}

if __name__ == '__main__':
    from PIL import Image
    far, mid, near = title_far(), title_mid(), title_near()
    W, H = 1216, 416
    sky = np.zeros((H, W, 4), np.uint8)
    for y in range(H):
        t = y / H
        a = np.array(hexc('#0b0718'), float) * (1 - t) + np.array(hexc('#b45a5a'), float) * t
        sky[y] = a.astype(np.uint8)
    out = Image.fromarray(sky, 'RGBA')
    sun = Image.new('RGBA', (300, 300))
    out.alpha_composite(Image.fromarray(far, 'RGBA'), (0, 208 - 83))
    out.alpha_composite(Image.fromarray(mid, 'RGBA'), (0, 208 + 19))
    out.alpha_composite(Image.fromarray(near, 'RGBA'), (0, 208 + 85))
    out = out.resize((W, H * 1), Image.NEAREST)
    out.save('prev_title.png')
