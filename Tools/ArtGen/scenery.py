"""Region scenery: the exit gates, the painted walls and skylines behind each room, and the props on the floor.

Gates: every region has its own frame (Gate_<Look>) around the same arched opening, so one swirling portal
(GatePortal, grey, tinted by the game) and one portcullis (GateBars) fit all of them. The game lifts the bars and
lights the portal when the room is cleared. GATE_LIGHTS lists the lamps in each frame that the game makes glow.

Backs: a 16x13 unit strip (Back_<Look>) that tiles sideways and slides slower than the room (parallax). The bottom
half unit hides under the floor. Indoor regions fade out at the top into the far wall; outdoor regions leave the
sky clear (the game paints the sky).

Props: small things standing on the floor behind the fight (Prop_<Look>_<n>). PROP_LIGHTS lists glowing spots.
Colours are final (not tinted) and kept dim, so nothing behind the fight looks like an enemy or an attack.
"""
import math
import numpy as np
from px import Canvas, ramp, hexc, BAYER, poly_mask, preview

PPU = 32
LOOKS = ('Citadel', 'Sanctum', 'Clock', 'Canyon', 'Forest', 'Cradle')

# ---------------------------------------------------------------- palettes
ramp('sc_stone', ['#16151f', '#22212e', '#2e2e3e', '#3c3d50', '#4c4f64', '#5e6278', '#72778e'])
ramp('sc_ivy', ['#0c1612', '#14261e', '#1e382a', '#2c4c36', '#3c6244'])
ramp('sc_iron', ['#0e0d12', '#1a1820', '#28262f', '#3a3844', '#4e4c5a', '#666474'])
ramp('sc_fire', ['#ff7a1e', '#ffb040', '#ffe08a', '#fffbe0'], emissive=True)
ramp('sc_marble', ['#3e3a4c', '#544f64', '#6c667e', '#868098', '#a19bb2', '#bdb8cc', '#d8d4e2'])
ramp('sc_gold', ['#3a2508', '#5e3e10', '#8a6018', '#b48826', '#d8b040', '#f4d878'])
ramp('sc_halo', ['#ffd070', '#fff0b0', '#ffffff'], emissive=True)
ramp('sc_brass', ['#24160a', '#3e2810', '#5e3e18', '#82582a', '#a87a3a', '#c89a50'])
ramp('sc_wood', ['#140c08', '#22160e', '#342216', '#48301e', '#5e4028', '#765234'])
ramp('sc_dial', ['#4a4032', '#6a5c46', '#8c7c60', '#ae9e7e', '#cec0a0'])
ramp('sc_amber', ['#ff9a30', '#ffc860', '#fff0b0'], emissive=True)
ramp('sc_rock', ['#1c0e10', '#2c1618', '#3e2020', '#552c28', '#6e3a30', '#8a4c3a', '#a6603e'])
ramp('sc_bone', ['#4a4036', '#6c604e', '#8e8068', '#b0a286', '#d0c4a6'])
ramp('sc_cloth', ['#280c10', '#3e141a', '#581e22', '#76282a', '#943632'])
ramp('sc_bark', ['#0a0d0c', '#121816', '#1a2420', '#24302a', '#2e3e34', '#3a4c40'])
ramp('sc_leaf', ['#06100e', '#0c1c18', '#122a22', '#1a3a2c', '#244a36'])
ramp('sc_shroom', ['#60e0c0', '#a0ffe0', '#f0fff8'], emissive=True)
ramp('sc_ochre', ['#2a1e10', '#3e2c16', '#56401e', '#6e5428', '#886a34', '#a48242', '#c09c56'])
ramp('sc_sun', ['#ff8a20', '#ffc040', '#ffeb90', '#fffbe0'], emissive=True)
ramp('sc_red', ['#ff5040', '#ff9070', '#ffd0b0'], emissive=True)

# ---------------------------------------------------------------- gates
GATE_W, GATE_H = 72, 104
OPEN_CX, OPEN_HW, OPEN_SPRING, OPEN_BOTTOM = 36, 17, 40, 100
GATE_LIGHTS = {}


def opening_mask(w=GATE_W, h=GATE_H, grow=0):
    yy, xx = np.mgrid[0:h, 0:w] + 0.5
    r = OPEN_HW + grow
    straight = (np.abs(xx - OPEN_CX) <= r) & (yy >= OPEN_SPRING) & (yy < OPEN_BOTTOM + grow)
    arch = ((xx - OPEN_CX) ** 2 + (yy - OPEN_SPRING) ** 2 <= r * r) & (yy < OPEN_SPRING)
    return straight | arch


def finish_gate(img):
    """Cut the opening out of the frame and shade its inner edge so the frame has depth."""
    hole = opening_mask()
    ring1 = opening_mask(grow=1) & ~hole
    ring2 = opening_mask(grow=2) & ~hole & ~ring1
    for ring, k in ((ring1, 0.45), (ring2, 0.72)):
        sel = ring & (img[:, :, 3] > 0)
        img[sel, :3] = (img[sel, :3] * k).astype(np.uint8)
    img[hole] = 0
    return img


def arch_blocks(cv, rname, r_in, r_out, n, z=1.0, cy=OPEN_SPRING, seam='#0e0d14'):
    """A ring of wedge stones over the opening, with seams between them."""
    yy, xx = cv.yy, cv.xx
    d = np.sqrt((xx - OPEN_CX) ** 2 + (yy - cy) ** 2)
    ring = (d >= r_in) & (d <= r_out) & (yy < cy + 0.5)
    ang = np.arctan2(cy - yy, xx - OPEN_CX)          # 0 .. pi across the top
    k = np.clip((ang / math.pi * n).astype(int), 0, n - 1)
    shade = 0.15 + 0.25 * ((r_out - d) / max(1, r_out - r_in)) - 0.18 * (k % 2)
    cv.mask_shape(ring, shade, rname, z=z)
    for i in range(1, n):
        a = math.pi * i / n
        cv.line(OPEN_CX + math.cos(a) * r_in, cy - math.sin(a) * r_in,
                OPEN_CX + math.cos(a) * r_out, cy - math.sin(a) * r_out, hexc(seam))


def pillar(cv, x0, x1, y0, y1, rname, rows=12, z=1.0, seam='#0e0d14', jitter=0):
    cv.rect(x0, y0, x1, y1, rname, z=z, bevel=1, flat=0.1, vgrad=-0.25)
    y = y0 + rows
    k = 0
    while y < y1:
        cv.line(x0, y, x1 - 1, y, hexc(seam))
        mx = x0 + (x1 - x0) * (0.35 if k % 2 else 0.65) + jitter * ((k * 7) % 3 - 1)
        cv.line(mx, y - rows + 1, mx, y - 1, hexc(seam))
        y += rows
        k += 1


def torch(cv, x, y):
    cv.rect(x - 1, y, x + 2, y + 6, 'sc_iron', z=3, bevel=0)
    cv.rect(x - 2, y - 1, x + 3, y + 1, 'sc_iron', z=3.1, bevel=0)
    cv.ellipse(x + 0.5, y - 3, 2.2, 3.6, 'sc_fire', z=3.2, flat=0.5, bias=0.3, ao=False)
    cv.px(x, y - 4, hexc('#fffbe0'), top=True)


def gate_citadel():
    cv = Canvas(GATE_W, GATE_H)
    pillar(cv, 3, 20, 34, 100, 'sc_stone')
    pillar(cv, 52, 69, 34, 100, 'sc_stone')
    cv.rect(3, 34, 69, 44, 'sc_stone', z=0.9, bevel=1, flat=0.0)
    arch_blocks(cv, 'sc_stone', 17, 31, 9)
    # keystone with the sun mark the white-light lord carved over every door he took
    cv.poly([(31, 4), (41, 4), (40, 15), (32, 15)], 'sc_stone', z=1.5, bevel=1, flat=0.35)
    cv.ellipse(36, 9, 2.2, 2.2, 'sc_marble', z=1.6, flat=0.5, bias=0.3)
    # broken top corners and a crack
    cv.erase_ellipse(6, 30, 5, 4)
    cv.line(60, 50, 63, 58, hexc('#0e0d14'))
    cv.line(63, 58, 61, 64, hexc('#0e0d14'))
    # ivy creeping down the left side and over the top
    for (x, y, r) in ((8, 20, 3.5), (12, 16, 3), (18, 11, 3), (5, 40, 3), (6, 50, 2.6), (4, 62, 2.4), (7, 72, 2)):
        cv.ellipse(x, y, r, r * 0.8, 'sc_ivy', z=2, flat=0.2, dither=True)
    # torches on both pillars
    torch(cv, 11, 56)
    torch(cv, 60, 56)
    cv.rect(0, 98, 72, 104, 'sc_stone', z=2, bevel=1, flat=0.25)
    GATE_LIGHTS['Citadel'] = [(11.5, 52), (60.5, 52)]
    return finish_gate(cv.render())


def gate_sanctum():
    cv = Canvas(GATE_W, GATE_H)
    # tall marble pilasters with fluting and gold capitals
    for x0 in (4, 53):
        cv.rect(x0, 30, x0 + 15, 100, 'sc_marble', z=1, bevel=1, flat=0.15, vgrad=-0.2)
        for fx in (x0 + 4, x0 + 8, x0 + 11):
            cv.line(fx, 36, fx, 94, hexc('#544f64'))
        cv.rect(x0 - 1, 28, x0 + 16, 34, 'sc_gold', z=1.4, bevel=1, flat=0.2)
        cv.rect(x0 - 1, 94, x0 + 16, 100, 'sc_gold', z=1.4, bevel=1, flat=0.0)
    arch_blocks(cv, 'sc_marble', 17, 29, 7, seam='#3e3a4c')
    # gold band hugging the arch
    yy, xx = cv.yy, cv.xx
    d = np.sqrt((xx - OPEN_CX) ** 2 + (yy - OPEN_SPRING) ** 2)
    cv.mask_shape((d >= 29) & (d <= 31.5) & (yy < OPEN_SPRING + 0.5), 0.3, 'sc_gold', z=1.3)
    # sun crest with rays above the arch
    for k in range(9):
        a = math.pi * (0.1 + 0.8 * k / 8)
        cv.line(36 + math.cos(a) * 7, 8 - math.sin(a) * 4 + 4, 36 + math.cos(a) * 12, 8 - math.sin(a) * 8 + 4, hexc('#d8b040'))
    cv.ellipse(36, 10, 6, 6, 'sc_gold', z=2, flat=0.0, bias=0.1)
    cv.ellipse(36, 10, 3, 3, 'sc_halo', z=2.1, flat=0.4, bias=0.4, ao=False)
    cv.rect(0, 98, 72, 104, 'sc_marble', z=2, bevel=1, flat=0.3)
    GATE_LIGHTS['Sanctum'] = [(36, 10)]
    return finish_gate(cv.render())


def gate_clock():
    cv = Canvas(GATE_W, GATE_H)
    # brass-bound wooden frame with rivets
    for x0 in (4, 54):
        cv.rect(x0, 30, x0 + 14, 100, 'sc_wood', z=1, bevel=1, flat=0.1, vgrad=-0.2)
        cv.rect(x0, 30, x0 + 3, 100, 'sc_brass', z=1.2, bevel=1, flat=0.2)
        cv.rect(x0 + 11, 30, x0 + 14, 100, 'sc_brass', z=1.2, bevel=1, flat=0.2)
        for y in range(38, 98, 10):
            cv.px(x0 + 1, y, hexc('#c89a50'))
            cv.px(x0 + 12, y, hexc('#c89a50'))
    arch_blocks(cv, 'sc_wood', 17, 27, 8, seam='#0a0604')
    yy, xx = cv.yy, cv.xx
    d = np.sqrt((xx - OPEN_CX) ** 2 + (yy - OPEN_SPRING) ** 2)
    cv.mask_shape((d >= 27) & (d <= 30) & (yy < OPEN_SPRING + 0.5), 0.2, 'sc_brass', z=1.3)
    # half gear crown and a small stopped clock face
    ang = np.arctan2(yy - 13, xx - 36)
    gd = np.sqrt((xx - 36) ** 2 + (yy - 13) ** 2)
    teeth = 13 + 2.2 * (np.cos(ang * 10) > 0.2)
    cv.mask_shape((gd <= teeth) & (yy < 20), 0.25 - 0.4 * (gd > 12.5), 'sc_brass', z=1.8)
    cv.ellipse(36, 13, 9, 9, 'sc_dial', z=2, flat=0.5, bias=0.2)
    for k in range(12):
        a = k / 12 * math.tau
        cv.px(36 + math.cos(a) * 7.2, 13 + math.sin(a) * 7.2, hexc('#342216'))
    cv.line(36, 13, 36, 7, hexc('#140c08'))        # minute hand at twelve
    cv.line(36, 13, 32, 10, hexc('#140c08'))       # hour hand just before
    # a small hanging lamp on the right
    cv.line(62, 26, 62, 30, hexc('#3e2810'))
    cv.ellipse(62, 33, 2.6, 3.2, 'sc_amber', z=3, flat=0.4, bias=0.3, ao=False)
    cv.rect(59, 29, 66, 31, 'sc_brass', z=3.1, bevel=0)
    cv.rect(0, 98, 72, 104, 'sc_brass', z=2, bevel=1, flat=0.0)
    GATE_LIGHTS['Clock'] = [(62, 33), (36, 13)]
    return finish_gate(cv.render())


def gate_canyon():
    cv = Canvas(GATE_W, GATE_H)
    rng = np.random.default_rng(31)
    # stacked rough rocks on both sides
    for side in (0, 1):
        y = 100
        while y > 26:
            h = int(rng.integers(9, 15))
            w = int(rng.integers(14, 19))
            x0 = 3 + int(rng.integers(-2, 3)) if side == 0 else 69 - w + int(rng.integers(-2, 3))
            pts = [(x0 + 2, y - h), (x0 + w - 1, y - h + 1), (x0 + w, y - 2), (x0 + w - 2, y), (x0, y), (x0 - 1, y - h + 3)]
            cv.poly(pts, 'sc_rock', z=1 + rng.random() * 0.2, bevel=1, flat=0.05, vgrad=-0.3)
            y -= h - 1
    # wooden lintel lashed across the top
    cv.rect(0, 22, 72, 30, 'sc_wood', z=2, bevel=1, flat=0.15)
    cv.rect(6, 16, 66, 22, 'sc_wood', z=1.9, bevel=1, flat=0.05)
    for x in (10, 61):
        cv.rect(x, 15, x + 3, 31, 'sc_cloth', z=2.2, bevel=0, flat=0.1)
    # a beast skull on the lintel and two hanging feathers
    cv.ellipse(36, 13, 7, 5.5, 'sc_bone', z=3, flat=0.1)
    cv.capsule(29, 11, 22, 4, 1.6, 0.8, 'sc_bone', z=2.9)
    cv.capsule(43, 11, 50, 4, 1.6, 0.8, 'sc_bone', z=2.9)
    cv.px(33, 13, hexc('#1c0e10'), top=True)
    cv.px(39, 13, hexc('#1c0e10'), top=True)
    cv.px(34, 13, hexc('#1c0e10'), top=True)
    cv.px(38, 13, hexc('#1c0e10'), top=True)
    for x in (18, 54):
        cv.line(x, 30, x, 38, hexc('#48301e'))
        cv.capsule(x, 39, x, 46, 1.6, 0.6, 'sc_cloth', z=3)
    cv.rect(0, 98, 72, 104, 'sc_rock', z=2, bevel=1, flat=0.2)
    GATE_LIGHTS['Canyon'] = []
    return finish_gate(cv.render())


def gate_forest():
    cv = Canvas(GATE_W, GATE_H)
    # two twisted trunks that bend over into an arch of roots
    for side in (-1, 1):
        x = 36 + side * 26
        cv.capsule(x + side * 2, 100, x - side * 1, 60, 8, 6.5, 'sc_bark', z=1)
        cv.capsule(x - side * 1, 62, x - side * 2, 34, 6.5, 6, 'sc_bark', z=1.05)
        cv.capsule(x + side * 4, 100, x + side * 10, 104, 3, 2, 'sc_bark', z=1.1)
    arch_blocks(cv, 'sc_bark', 17, 30, 5, seam='#060807')
    for k in range(7):
        cv.line(20 + k * 5, 6 + (k % 3), 18 + k * 6, 16 + (k % 2) * 3, hexc('#24302a'))
    # leaves over the top, a few hanging strands
    for (x, y, r) in ((14, 12, 8), (26, 6, 8), (40, 5, 9), (54, 9, 8), (62, 18, 6), (9, 22, 6)):
        cv.ellipse(x, y, r, r * 0.75, 'sc_leaf', z=2, flat=0.1, dither=True)
    for x in (16, 30, 47, 58):
        cv.line(x, 14, x + 1, 26 + (x % 7), hexc('#1a3a2c'))
    # glowing mushrooms at the roots
    for (x, s) in ((8, 1.0), (14, 0.7), (63, 0.9)):
        cv.rect(x - 0.6, 100 - 6 * s, x + 0.6, 100, 'sc_bone', z=3, bevel=0)
        cv.ellipse(x, 100 - 6 * s, 3.4 * s, 2.2 * s, 'sc_shroom', z=3.1, flat=0.4, bias=0.2, ao=False)
    GATE_LIGHTS['Forest'] = [(8, 94), (63, 95)]
    return finish_gate(cv.render())


def gate_cradle():
    cv = Canvas(GATE_W, GATE_H)
    for x0 in (4, 53):
        cv.rect(x0, 32, x0 + 15, 100, 'sc_ochre', z=1, bevel=1, flat=0.15, vgrad=-0.25)
        cv.rect(x0 + 5, 40, x0 + 10, 92, 'sc_gold', z=1.2, bevel=1, flat=0.0)
        cv.rect(x0 - 1, 30, x0 + 16, 36, 'sc_gold', z=1.4, bevel=1, flat=0.25)
    arch_blocks(cv, 'sc_ochre', 17, 28, 7, seam='#2a1e10')
    # the big sun disc and its rays above the arch
    for k in range(16):
        a = k / 16 * math.tau
        r1 = 17 if k % 2 == 0 else 14
        cv.line(36 + math.cos(a) * 9, 14 + math.sin(a) * 9, 36 + math.cos(a) * r1, 14 + math.sin(a) * r1 * 0.85, hexc('#d8b040'))
    cv.ellipse(36, 14, 9, 9, 'sc_gold', z=2, flat=0.0, bias=0.15)
    cv.ellipse(36, 14, 4.5, 4.5, 'sc_sun', z=2.1, flat=0.3, bias=0.35, ao=False)
    cv.rect(0, 98, 72, 104, 'sc_ochre', z=2, bevel=1, flat=0.25)
    GATE_LIGHTS['Cradle'] = [(36, 14)]
    return finish_gate(cv.render())


def gate_portal():
    """The swirl inside the opening, grey so the game can tint it: dark while sealed, bright when open."""
    img = np.zeros((GATE_H, GATE_W, 4), dtype=np.uint8)
    hole = opening_mask()
    yy, xx = np.mgrid[0:GATE_H, 0:GATE_W] + 0.5
    cx, cy = OPEN_CX, 62
    dx, dy = (xx - cx) / OPEN_HW, (yy - cy) / 40.0
    r = np.sqrt(dx * dx + dy * dy)
    a = np.arctan2(dy, dx)
    swirl = 0.5 + 0.5 * np.sin(a * 3 + r * 9)
    v = 0.42 + 0.42 * np.clip(1 - r, 0, 1) + 0.2 * swirl
    bayer = np.tile(BAYER, (GATE_H // 4 + 1, GATE_W // 4 + 1))[:GATE_H, :GATE_W]
    v = np.clip(np.round((v + bayer * 0.12) * 5) / 5, 0.3, 1.0)
    edge = opening_mask() & ~opening_mask(grow=-1)
    v[edge] *= 0.75
    g = (v * 255).astype(np.uint8)
    img[hole, 0] = g[hole]
    img[hole, 1] = g[hole]
    img[hole, 2] = g[hole]
    img[hole, 3] = 255
    return img


def gate_bars():
    """The portcullis that seals the gate until the room is cleared, with a glowing lock."""
    cv = Canvas(GATE_W, GATE_H)
    hole = opening_mask()
    bars = np.zeros_like(hole)
    for cx in (22, 29, 36, 43, 50):
        bars |= (np.abs(cv.xx - cx) <= 1.1) & (cv.yy < 96)
        tip = (cv.yy >= 96) & (cv.yy < 100) & (np.abs(cv.xx - cx) <= 1.1 - (cv.yy - 96) * 0.3)
        bars |= tip
    for cy in (52, 78):
        bars |= (np.abs(cv.yy - cy) <= 1.2)
    bars &= hole
    shade = 0.25 - 0.35 * ((cv.xx % 7) > 3)
    cv.mask_shape(bars, shade, 'sc_iron', z=1)
    # lock plate with a red seal rune
    cv.rect(31, 60, 41, 72, 'sc_iron', z=2, bevel=1, flat=0.3)
    cv.ellipse(36, 66, 2.8, 2.8, 'sc_red', z=2.2, flat=0.3, bias=0.2, ao=False)
    cv.px(36, 66, hexc('#fff0e0'), top=True)
    img = cv.render(outline='#08070c')
    img[~opening_mask(grow=1)] = 0
    return img


GATES = {
    'Citadel': gate_citadel, 'Sanctum': gate_sanctum, 'Clock': gate_clock,
    'Canyon': gate_canyon, 'Forest': gate_forest, 'Cradle': gate_cradle,
}


def all_gates():
    out = {}
    for look, fn in GATES.items():
        out['Gate_' + look] = fn()
    out['GatePortal'] = gate_portal()
    out['GateBars'] = gate_bars()
    return out



# ---------------------------------------------------------------- backs (walls and skylines behind each room)
BACK_W, BACK_H = 512, 416
FLOOR_Y = 400          # rows below this hide under the floor
_YY, _XX = np.mgrid[0:BACK_H, 0:BACK_W] + 0.5
_BAYER = np.tile(BAYER, (BACK_H // 4 + 1, BACK_W // 4 + 1))[:BACK_H, :BACK_W]


def pal(colors):
    return np.array([hexc(c) for c in colors], dtype=np.uint8)


def fill(img, mask, value, colors, dither=0.5):
    """Paint mask with colors chosen by value (0..1 or a field), dithered between steps."""
    p = pal(colors)
    v = value if isinstance(value, np.ndarray) else np.full((BACK_H, BACK_W), float(value))
    k = np.clip(np.round(v * (len(p) - 1) + _BAYER * dither), 0, len(p) - 1).astype(int)
    img[mask] = p[k[mask]]


def solid(img, mask, color):
    img[mask] = np.array(hexc(color), dtype=np.uint8)


def wrap_dx(x0):
    """Horizontal distance from x0 on the tile, wrapping around the edges."""
    d = _XX - x0
    return (d + BACK_W / 2) % BACK_W - BACK_W / 2


def wpoly(pts):
    """Polygon mask drawn three times so shapes that cross an edge come back on the other side."""
    m = np.zeros((BACK_H, BACK_W), dtype=bool)
    for off in (-BACK_W, 0, BACK_W):
        m |= poly_mask([(x + off, y) for x, y in pts], BACK_W, BACK_H)
    return m


def wline(img, x0, y0, x1, y1, color, width=1):
    n = int(max(abs(x1 - x0), abs(y1 - y0))) + 1
    c = np.array(hexc(color), dtype=np.uint8)
    for i in range(n + 1):
        t = i / max(n, 1)
        x = int(math.floor(x0 + (x1 - x0) * t)) % BACK_W
        y = int(math.floor(y0 + (y1 - y0) * t))
        for k in range(width):
            if 0 <= y + k < BACK_H:
                img[y + k, x] = c


def masonry(img, mask, row_h, widths, colors, seam, rng, offset_rows=True, bevel=True):
    """Stone blocks in rows that tile sideways; every block gets its own tone."""
    p = pal(colors)
    s = np.array(hexc(seam), dtype=np.uint8)
    for r, y0 in enumerate(range(0, BACK_H, row_h)):
        x = (rng.integers(0, 40) if offset_rows else (row_h * r) % 64)
        edges = []
        total = 0
        while total < BACK_W:
            w = int(rng.integers(widths[0], widths[1] + 1))
            if BACK_W - total - w < widths[0]:
                w = BACK_W - total
            edges.append((total, w))
            total += w
        for (bx, w) in edges:
            tone = rng.random()
            xs = (np.arange(bx, bx + w) + x) % BACK_W
            y1 = min(BACK_H, y0 + row_h)
            for yy in range(y0, y1):
                for xi, xx in enumerate(xs):
                    if not mask[yy, xx]:
                        continue
                    if yy == y0 or xi == 0:
                        img[yy, xx] = s
                        continue
                    v = tone * 0.55 + 0.15
                    if bevel and yy == y0 + 1:
                        v += 0.3
                    if bevel and yy == y1 - 1:
                        v -= 0.25
                    v += _BAYER[yy % 4, xx % 4] * 0.25
                    img[yy, xx] = p[int(np.clip(round(v * (len(p) - 1)), 0, len(p) - 1))]


def darken(img, mask, k):
    sel = mask & (img[:, :, 3] > 0)
    img[sel, :3] = (img[sel, :3] * k).astype(np.uint8)


def floor_shadow(img, start=330):
    """The wall gets darker toward the floor, so the fight in front stands out."""
    for y in range(start, BACK_H):
        t = (y - start) / (BACK_H - start)
        k = 1 - 0.35 * t
        row = img[y]
        sel = row[:, 3] > 0
        row[sel, :3] = (row[sel, :3] * k).astype(np.uint8)


def top_fade(img, length=72):
    """Indoor walls melt into the dark far wall above them (dithered, so the edge stays pixel art)."""
    for y in range(length):
        t = y / length
        keep = (t + _BAYER[y % 4, np.arange(BACK_W) % 4] * 0.5) > 0.5
        img[y, ~keep] = 0


def cracks(img, rng, n, color, area=(0, 60, BACK_W, 380)):
    for _ in range(n):
        x = rng.uniform(area[0], area[2])
        y = rng.uniform(area[1], area[3])
        for _ in range(int(rng.integers(4, 8))):
            nx = x + rng.uniform(-6, 6)
            ny = y + rng.uniform(3, 9)
            wline(img, x, y, nx, ny, color)
            x, y = nx, ny


def ivy(img, rng, x, length, leaf_colors, vine='#101a16'):
    y = 0.0
    p = pal(leaf_colors)
    while y < length:
        nx = x + rng.uniform(-2.5, 2.5)
        ny = y + rng.uniform(4, 8)
        wline(img, x, y, nx, ny, vine)
        for _ in range(2):
            lx = int(nx + rng.uniform(-5, 5)) % BACK_W
            ly = int(ny + rng.uniform(-3, 3))
            r = rng.uniform(1.6, 3.2)
            m = (wrap_dx(lx) ** 2 + (_YY - ly) ** 2) <= r * r
            img[m] = p[int(rng.integers(0, len(p)))]
        x, y = nx, ny


def round_arch(cx, hw, top, bottom):
    spring = top + hw
    dx = wrap_dx(cx)
    return ((np.abs(dx) <= hw) & (_YY >= spring) & (_YY < bottom)) | ((dx ** 2 + (_YY - spring) ** 2 <= hw * hw) & (_YY < spring))


def pointed_arch(cx, hw, top, bottom):
    spring = top + int(hw * 1.7)
    dx = wrap_dx(cx)
    r = hw * 2
    pointed = ((dx + hw) ** 2 + (_YY - spring) ** 2 <= r * r) & ((dx - hw) ** 2 + (_YY - spring) ** 2 <= r * r) & (_YY < spring)
    return ((np.abs(dx) <= hw) & (_YY >= spring) & (_YY < bottom)) | (pointed & (np.abs(dx) <= hw))


def ring(mask, grow):
    out = mask.copy()
    for _ in range(grow):
        m = out.copy()
        m[1:] |= out[:-1]
        m[:-1] |= out[1:]
        m |= np.roll(out, 1, axis=1) | np.roll(out, -1, axis=1)
        out = m
    return out & ~mask


def back_citadel():
    rng = np.random.default_rng(101)
    img = np.zeros((BACK_H, BACK_W, 4), dtype=np.uint8)
    every = np.ones((BACK_H, BACK_W), dtype=bool)
    masonry(img, every, 26, (36, 64), ['#121320', '#161825', '#1b1d2b', '#202332', '#252939'], '#0c0d15', rng)
    cracks(img, rng, 7, '#0a0b12')
    for cx in (128, 384):
        win = round_arch(cx, 30, 96, 300)
        reveal = ring(win, 6)
        fill(img, reveal, 0.4, ['#0d0e16', '#12131d', '#171925'])
        # the never-ending noon outside: pale light with far battlements
        sky = np.clip((_YY - 96) / 204, 0, 1)
        fill(img, win, 0.25 + sky * 0.7, ['#353248', '#433d55', '#524862', '#5f526a', '#6a5a6c'], dither=0.7)
        far = win & (_YY > 262 - 10 * (np.abs(np.sin(_XX / 7)) > 0.6) - 18 * (np.abs(wrap_dx(cx + 12)) < 6))
        solid(img, far, '#2a2638')
        bars = win & ((np.abs(wrap_dx(cx)) <= 1.5) | (np.abs(_YY - 196) <= 1.5))
        solid(img, bars, '#0f1018')
        sill = (np.abs(wrap_dx(cx)) <= 38) & (_YY >= 300) & (_YY < 308)
        fill(img, sill, 0.6 + 0.4 * (_YY < 302), ['#1b1d2b', '#262a3a', '#30354a'], dither=0)
        # a pale wash of light spilling down the wall under the window
        spill = (np.abs(wrap_dx(cx) + (_YY - 308) * 0.25) <= 30 - (_YY - 308) * 0.12) & (_YY >= 308) & (_YY < 400)
        spill &= (_BAYER[_YY.astype(int) % 4, _XX.astype(int) % 4] + 0.47) < 0.55 - (_YY - 308) / 200
        img[spill, :3] = np.minimum(255, img[spill, :3].astype(int) + 9).astype(np.uint8)
    for cx in (0, 256):
        rod = (np.abs(wrap_dx(cx)) <= 22) & (_YY >= 54) & (_YY < 58)
        solid(img, rod, '#3a3020')
        dx = wrap_dx(cx)
        torn = 232 + 10 * np.abs(np.sin(dx * 0.55)) + 6 * (np.abs(dx) < 4)
        banner = (np.abs(dx) <= 17) & (_YY >= 58) & (_YY < torn)
        fold = 0.55 + 0.35 * np.sin(dx * 0.45)
        fill(img, banner, fold, ['#24101a', '#2e1420', '#3a1826', '#46202c'])
        emblem = (np.abs(np.sqrt(dx ** 2 + (_YY - 112) ** 2) - 8) <= 1.4) | ((dx ** 2 + (_YY - 112) ** 2) <= 9)
        solid(img, emblem & banner, '#6a4a3e')
        hole = ((dx - 6) ** 2 + (_YY - 170) ** 2 <= 9)
        darken(img, hole & banner, 0.55)
    for x in (40, 170, 300, 470):
        ivy(img, rng, x, rng.uniform(80, 170), ['#14221c', '#1a2c22', '#22382a'])
    # rubble along the foot of the wall
    for _ in range(40):
        x = rng.uniform(0, BACK_W)
        r = rng.uniform(3, 9)
        m = (wrap_dx(x) ** 2 / (r * r) + (_YY - 398) ** 2 / (r * r * 0.5)) <= 1
        fill(img, m, rng.uniform(0.2, 0.8), ['#14151f', '#1b1d29', '#23263a'])
    floor_shadow(img)
    top_fade(img)
    return img


def stained_glass(img, win, cx, top, rng):
    """Leaded glass in a symmetric pattern: warm gold in the arch, blue and rose diamonds below, kept dim."""
    gold, rose, blue, green, pale = '#5a4c30', '#4a2c3c', '#26384e', '#2c4232', '#56526a'
    gx = np.floor((_XX - cx) / 9).astype(int)
    gy = ((_YY + np.abs(gx + 0.5) * 4) // 13).astype(int)
    u = np.abs(gx + 0.5).astype(int)
    keyarr = gx * 1000 + gy
    for key in np.unique(keyarr[win]):
        m = win & (keyarr == key)
        ys = np.nonzero(m)[0]
        y_mid = ys.mean()
        uu = int(np.abs(key // 1000 + 0.5))
        vv = int(key % 1000)
        if y_mid < top + 50:
            c = gold if (uu + vv) % 2 == 0 else pale
        elif y_mid > 290:
            c = green if uu % 2 == 0 else gold
        else:
            c = (blue, rose, blue, gold)[(uu + vv) % 4] if uu > 0 else (gold if vv % 2 == 0 else rose)
        base = np.array(hexc(c), dtype=float)
        light = np.clip(1.05 - (_YY - top) / 700, 0.78, 1.05)
        out = base[None, None, :3] * light[..., None] + _BAYER[..., None] * 12
        img[m, :3] = np.clip(out[m], 0, 255).astype(np.uint8)
        img[m, 3] = 255
    lead = win & (((_XX - cx) % 9 < 1) | ((_YY + np.abs(np.floor((_XX - cx) / 9) + 0.5) * 4) % 13 < 1))
    solid(img, lead, '#15131c')


def back_sanctum():
    rng = np.random.default_rng(202)
    img = np.zeros((BACK_H, BACK_W, 4), dtype=np.uint8)
    every = np.ones((BACK_H, BACK_W), dtype=bool)
    masonry(img, every, 48, (56, 80), ['#242230', '#2a2838', '#312e40', '#383448', '#3e3a50'], '#1c1a26', rng)
    # pale veins in the marble
    for _ in range(7):
        x, y = rng.uniform(0, BACK_W), rng.uniform(40, 360)
        for _ in range(5):
            nx, ny = x + rng.uniform(-9, 9), y + rng.uniform(2, 8)
            wline(img, x, y, nx, ny, '#47425a')
            x, y = nx, ny
    for cx in (128, 384):
        win = pointed_arch(cx, 26, 60, 310)
        fill(img, ring(win, 4), 0.5, ['#4a3c1e', '#6a5628', '#8a7034'])
        stained_glass(img, win, cx, 60, rng)
        sill = (np.abs(wrap_dx(cx)) <= 32) & (_YY >= 310) & (_YY < 316)
        fill(img, sill, 0.6, ['#3a374c', '#4a465e', '#5a5670'], dither=0)
    # rose window between them
    dx, dy = wrap_dx(256), _YY - 112
    r = np.sqrt(dx ** 2 + dy ** 2)
    rose = r <= 38
    fill(img, ring(rose, 4), 0.5, ['#4a3c1e', '#6a5628', '#8a7034'])
    ang = np.arctan2(dy, dx)
    petal = (np.cos(ang * 12) * 0.5 + 0.5)
    tone = np.where(r < 10, 0.9, np.where(r < 26, 0.3 + 0.5 * petal, 0.6 * petal))
    fill(img, rose, tone, ['#26344a', '#3a2e48', '#4e3a40', '#64543a', '#7a6a48'], dither=0.3)
    spokes = rose & ((np.abs(np.sin(ang * 6)) < 0.08 * 38 / np.maximum(r, 1)) | (np.abs(r - 10) < 1) | (np.abs(r - 26) < 1))
    solid(img, spokes, '#15131c')
    # pilaster split over the tile edge, with gold capital and base
    pil = (np.abs(wrap_dx(0)) <= 16) & (_YY >= 40)
    fill(img, pil, 0.55 + 0.35 * np.cos(wrap_dx(0) / 16 * 1.6), ['#2c2a3a', '#3a3750', '#4a4664', '#5a5676'])
    for fx in (-8, 0, 8):
        solid(img, pil & (np.abs(wrap_dx(fx)) < 1), '#26242f')
    fill(img, (np.abs(wrap_dx(0)) <= 20) & (_YY >= 34) & (_YY < 48), 0.6, ['#4a3c1e', '#6a5628', '#8a7034', '#a88a44'], dither=0.2)
    # gold band and darker panels below it
    fill(img, (_YY >= 330) & (_YY < 337), 0.5 + 0.4 * (_YY < 332), ['#4a3c1e', '#6a5628', '#8a7034'], dither=0)
    panels = (_YY >= 346) & (_YY < 392) & (np.abs(((_XX + 32) % 64) - 32) < 26)
    darken(img, panels, 0.8)
    floor_shadow(img)
    top_fade(img)
    return img


def back_clock():
    rng = np.random.default_rng(303)
    img = np.zeros((BACK_H, BACK_W, 4), dtype=np.uint8)
    every = np.ones((BACK_H, BACK_W), dtype=bool)
    masonry(img, every, 14, (28, 36), ['#110c0a', '#150f0c', '#1a130f', '#1f1712', '#241b15'], '#0b0706', rng)
    # timber beams and braces
    for cx in (0, 256):
        beam = np.abs(wrap_dx(cx)) <= 11
        fill(img, beam, 0.5 + 0.3 * np.sin(_YY * 0.7) * (np.abs(wrap_dx(cx)) < 8), ['#170f0a', '#1e150e', '#261a12', '#2f2117'], dither=0.3)
        solid(img, beam & (np.abs(np.abs(wrap_dx(cx)) - 11) < 1), '#0e0906')
        for s in (-1, 1):
            br = wpoly([(cx + s * 10, 140), (cx + s * 96, 300), (cx + s * 96, 316), (cx + s * 10, 160)])
            fill(img, br, 0.5, ['#170f0a', '#1e150e', '#261a12'])
    # the big stopped clock
    dx, dy = wrap_dx(384), _YY - 186
    r = np.sqrt(dx ** 2 + dy ** 2)
    fill(img, r <= 96, 0.45, ['#22180e', '#2e2214', '#3c2c1a'], dither=0.3)
    fill(img, (r <= 90) & (r > 84), 0.5 + 0.4 * (dy < 0), ['#2e2214', '#3e2e1a', '#4c3a22', '#5a4628'])
    dial = r <= 84
    fill(img, dial, 0.75 - r / 84 * 0.6, ['#1e1a16', '#26211b', '#2e2820', '#363026', '#3e372c'])
    ang = np.arctan2(dy, dx)
    ticks = (r > 66) & (r < 78) & (np.abs(((ang / math.tau * 12) + 0.5) % 1 - 0.5) < 0.045 * 84 / np.maximum(r, 1) * 1.6)
    solid(img, ticks, '#5a4a32')
    mins = (np.abs(r - 80) < 1.2) & (np.abs(((ang / math.tau * 60) + 0.5) % 1 - 0.5) < 0.12)
    solid(img, mins, '#4a3c2a')
    for (a_deg, length, width) in ((-90 - 12, 70, 2.5), (-90 - 2, 46, 4)):
        a = math.radians(a_deg)
        hx, hy = math.cos(a), math.sin(a)
        t = dx * hx + dy * hy
        perp = np.abs(-dx * hy + dy * hx)
        hand = (t > -10) & (t < length) & (perp < width * (1 - np.clip(t / length, 0, 1) * 0.6))
        solid(img, hand, '#0c0907')
    solid(img, r <= 6, '#4c3a22')
    wline(img, 330, 130, 352, 170, '#100c0a')
    wline(img, 352, 170, 346, 205, '#100c0a')
    # pipes
    pipe = (_YY >= 318) & (_YY < 332)
    fill(img, pipe, 0.85 - np.abs(_YY - 323) / 9, ['#1a120c', '#2a1e12', '#3a2a1a', '#4a3822'], dither=0.2)
    for fx in range(32, BACK_W, 96):
        fl = (np.abs(wrap_dx(fx)) <= 3) & (_YY >= 315) & (_YY < 335)
        fill(img, fl, 0.6, ['#2a1e12', '#3a2a1a', '#4a3822'])
    vp = (np.abs(wrap_dx(96)) <= 6) & (_YY < 320)
    fill(img, vp, 0.85 - np.abs(wrap_dx(96)) / 7, ['#1a120c', '#2a1e12', '#3a2a1a', '#4a3822'], dither=0.2)
    gdx, gdy = wrap_dx(96), _YY - 240
    gr = np.sqrt(gdx ** 2 + gdy ** 2)
    fill(img, gr <= 11, 0.5, ['#2a1e12', '#4a3822', '#5a4628'])
    fill(img, gr <= 8, 0.6, ['#2e2820', '#3e372c', '#4e4636'])
    wline(img, 96, 240, 101, 235, '#0c0907')
    # porthole with warm light behind
    pdx, pdy = wrap_dx(180), _YY - 110
    pr = np.sqrt(pdx ** 2 + pdy ** 2)
    fill(img, pr <= 20, 0.5, ['#2a1e12', '#3e2e1a', '#4c3a22'])
    fill(img, pr <= 15, 0.8 - pr / 30, ['#3a2410', '#4e3216', '#62401c', '#764e22'], dither=0.6)
    solid(img, (pr <= 15) & ((np.abs(pdx) < 1) | (np.abs(pdy) < 1)), '#1a120c')
    floor_shadow(img)
    top_fade(img)
    return img


def mesa_profile(specs, base):
    """Skyline made of flat-topped buttes (cx, half width, top row), wrapped round the tile."""
    x = np.arange(BACK_W) + 0.5
    top = np.full(BACK_W, float(base))
    for (cx, hw, ty, slope) in specs:
        d = np.abs((x - cx + BACK_W / 2) % BACK_W - BACK_W / 2)
        h = np.where(d <= hw, ty, ty + (d - hw) * slope)
        top = np.minimum(top, h)
    return top


def back_canyon():
    rng = np.random.default_rng(404)
    img = np.zeros((BACK_H, BACK_W, 4), dtype=np.uint8)
    x = np.arange(BACK_W)
    far_top = mesa_profile([(60, 46, 168, 2.6), (232, 70, 150, 3.0), (404, 38, 188, 2.2)], 262)
    far_top += np.sin(x / BACK_W * math.tau * 8) * 1.5
    far = _YY >= far_top[None, :]
    strata = (np.sin(_YY * 0.62 + np.sin(_XX * 0.05) * 1.2) > 0.6)
    fill(img, far, 0.35 + 0.25 * strata + 0.2 * ((_YY - far_top[None, :]) < 6), ['#3a1c28', '#44222e', '#4e2834', '#5c2e38'], dither=0.3)
    rim = far & ((_YY - far_top[None, :]) < 2)
    solid(img, rim, '#9a5438')
    # near buttes, a spire and a natural arch
    near_top = mesa_profile([(150, 30, 226, 3.2), (468, 44, 240, 2.6), (318, 6, 236, 6.0), (360, 8, 250, 5.0)], 324)
    near_top += np.sin(x / BACK_W * math.tau * 13) * 2
    near = _YY >= near_top[None, :]
    span = (np.abs(wrap_dx(339)) <= 26) & (_YY >= 246) & (_YY < 262)
    hole = (wrap_dx(339) ** 2 / 400 + (_YY - 290) ** 2 / 900) <= 1
    near = (near | span) & ~(hole & (_YY < 324) & (_YY > 255))
    strata2 = (np.sin(_YY * 0.5 + np.sin(_XX * 0.07)) > 0.7)
    fill(img, near, 0.3 + 0.3 * strata2, ['#1c0d13', '#241118', '#2c151d', '#341a22'], dither=0.3)
    nrim = near & ~np.roll(near, 1, axis=0) & (_YY < 330)
    solid(img, nrim, '#6a3428')
    # dark ground with dead brush
    ground_top = 352 + 6 * np.sin(x / BACK_W * math.tau * 5)
    ground = _YY >= ground_top[None, :]
    solid(img, ground, '#130a0e')
    for _ in range(9):
        bx = rng.uniform(0, BACK_W)
        by = 352 + 6 * math.sin(bx / BACK_W * math.tau * 5)
        for _ in range(5):
            a = rng.uniform(-2.4, -0.7)
            l = rng.uniform(6, 14)
            wline(img, bx, by, bx + math.cos(a) * l, by + math.sin(a) * l, '#130a0e')
    return img


def back_forest():
    rng = np.random.default_rng(505)
    img = np.zeros((BACK_H, BACK_W, 4), dtype=np.uint8)
    # far pines: tiered cones, lit on the moon side
    far = np.zeros((BACK_H, BACK_W), dtype=bool)
    lit = np.zeros((BACK_H, BACK_W), dtype=bool)
    x = 0.0
    while x < BACK_W:
        top = rng.uniform(118, 196)
        spread = rng.uniform(0.36, 0.5)
        dx = wrap_dx(x)
        d = np.clip(_YY - top, 0, None)
        tier = (d % 16) / 16
        half = d * spread * (0.55 + 0.45 * tier) + 0.6
        m = (_YY >= top) & (_YY < 270) & (np.abs(dx) <= half)
        far |= m | ((np.abs(dx) <= 1.5) & (_YY >= top + 40))
        lit |= m & (dx < -half + 2) & (tier > 0.4)
        x += rng.uniform(16, 30)
    far |= _YY >= 262
    solid(img, far, '#0e1a24')
    solid(img, lit & (_YY < 262), '#1a2c3a')
    # mist between the layers
    mist = (_YY >= 250) & (_YY < 286) & ((_BAYER[_YY.astype(int) % 4, _XX.astype(int) % 4] + 0.47) < 0.55 - np.abs(_YY - 268) / 40)
    solid(img, mist, '#203440')
    # near broad-leaved trees: lumpy crowns, rimmed by moonlight on the upper left
    near = np.zeros((BACK_H, BACK_W), dtype=bool)
    for cx in (30, 128, 222, 318, 420):
        cx += rng.uniform(-14, 14)
        crown_y = rng.uniform(222, 250)
        near |= (np.abs(wrap_dx(cx)) <= rng.uniform(4, 7)) & (_YY >= crown_y)
        for _ in range(18):
            px_, py_ = cx + rng.normal(0, 24), crown_y - 10 + rng.normal(0, 14)
            r = rng.uniform(10, 19)
            near |= (wrap_dx(px_) ** 2 + (_YY - py_) ** 2) <= r * r
    shifted = np.zeros_like(near)
    shifted[3:, :] = near[:-3, :]
    shifted = np.roll(shifted, 3, axis=1)
    edge = near & ~shifted
    near |= _YY >= 340
    bush = np.zeros_like(near)
    for _ in range(30):
        bx, r = rng.uniform(0, BACK_W), rng.uniform(8, 18)
        bush |= (wrap_dx(bx) ** 2 + (_YY - 340) ** 2) <= r * r
    near |= bush
    solid(img, near, '#060b0f')
    solid(img, edge & near & (_YY < 300), '#0d171d')
    for _ in range(14):
        fx, fy = int(rng.uniform(0, BACK_W)), int(rng.uniform(230, 330))
        img[fy, fx] = np.array(hexc('#a8d878'), dtype=np.uint8)
    return img


def back_cradle():
    """The sun's cradle: a colonnade of dark warm stone with gold trim, open to a dusk sky with far domes in haze.
    Kept darker and cooler than the gold enemies so they stand out."""
    rng = np.random.default_rng(606)
    img = np.zeros((BACK_H, BACK_W, 4), dtype=np.uint8)
    haze = ['#2e2440', '#3a2c4a', '#463454', '#523c5c']
    # far domes and spires in violet haze, lit from above
    far = np.zeros((BACK_H, BACK_W), dtype=bool)
    for (cx, hw, top, kind) in ((40, 26, 214, 'dome'), (112, 5, 176, 'spire'), (186, 34, 228, 'dome'), (262, 6, 190, 'spire'),
                                (330, 22, 222, 'dome'), (402, 4, 200, 'spire'), (462, 30, 232, 'dome')):
        dx = wrap_dx(cx)
        if kind == 'spire':
            body = (_YY >= top) & (np.abs(dx) <= 1 + (_YY - top) * hw / 46)
        else:
            body = ((dx ** 2 / (hw * hw) + (_YY - top - hw) ** 2 / (hw * hw * 0.9)) <= 1) & (_YY <= top + hw)
            body |= (np.abs(dx) <= hw) & (_YY > top + hw)
            body |= (np.abs(dx) <= 1.5) & (_YY >= top - 10) & (_YY < top)
        far |= body
    far |= _YY >= 300
    depth = np.clip((_YY - 170) / 220, 0, 1)
    fill(img, far, 0.15 + 0.6 * depth, haze, dither=0.5)
    rim = far & ~np.roll(far, 1, axis=0)
    solid(img, rim & (_YY < 300), '#8a6a6e')
    stone = ['#1a1216', '#24181c', '#302022', '#3e2a2a', '#4e3632', '#60443a']
    gold = ['#5a3e16', '#7a5820', '#a07a2c', '#c8a040', '#e8c860']
    # entablature: cornice, frieze with sun discs, architrave
    fill(img, (_YY >= 34) & (_YY < 46), 0.85 - 0.5 * (_YY >= 43), stone, dither=0.2)
    fill(img, (_YY >= 46) & (_YY < 49), 0.5, gold, dither=0)
    fill(img, (_YY >= 49) & (_YY < 70), 0.3, stone)
    dent = (_YY >= 49) & (_YY < 53) & ((_XX % 8) < 4)
    fill(img, dent, 0.55, stone, dither=0)
    fill(img, (_YY >= 70) & (_YY < 73), 0.55, gold, dither=0)
    fill(img, (_YY >= 73) & (_YY < 86), 0.5 - 0.35 * (_YY >= 83), stone, dither=0.2)
    for fx in range(32, BACK_W, 64):
        dx, dy = wrap_dx(fx), _YY - 60
        rr = np.sqrt(dx ** 2 + dy ** 2)
        ang = np.arctan2(dy, dx)
        fill(img, (rr <= 9) & (np.cos(ang * 8) > 0.3), 0.3, gold, dither=0)
        fill(img, rr <= 5.5, 0.9 - rr / 9, gold, dither=0.2)
    # columns: round shafts, lit from the upper left, gold bands
    for cx in (64, 192, 320, 448):
        dx = wrap_dx(cx)
        shaft = (np.abs(dx) <= 13) & (_YY >= 100) & (_YY < 372)
        cyl = 0.62 - dx / 13 * 0.42 - (np.abs(dx) > 11) * 0.15
        fill(img, shaft, cyl, stone, dither=0.35)
        flute = shaft & (((dx + 13) % 6) < 1)
        darken(img, flute, 0.8)
        solid(img, shaft & (np.abs(dx + 11) < 1), '#7a5a3e')
        cap = (np.abs(dx) <= 20 - (_YY - 86) * 0.4) & (_YY >= 86) & (_YY < 100)
        fill(img, cap, 0.75 - (_YY - 86) / 30, stone, dither=0.2)
        fill(img, cap & (_YY < 89), 0.6, gold, dither=0)
        for by in (132, 330):
            band = (np.abs(dx) <= 14) & (np.abs(_YY - by) <= 1.5)
            fill(img, band, 0.6 - dx / 30, gold, dither=0)
        base = (np.abs(dx) <= 18) & (_YY >= 372) & (_YY < 388)
        fill(img, base, 0.65 - (_YY - 372) / 40, stone)
    # hanging sun medallions between the columns, on fine chains
    for mx in (128, 256, 384, 0):
        dx = wrap_dx(mx)
        solid(img, (np.abs(dx) < 1) & (_YY >= 86) & (_YY < 116) & ((_YY.astype(int) % 3) != 0), '#5a3e16')
        rr = np.sqrt(dx ** 2 + (_YY - 128) ** 2)
        ang = np.arctan2(_YY - 128, dx)
        fill(img, (rr <= 14) & (rr > 9) & (np.cos(ang * 8) > 0.35), 0.4, gold, dither=0)
        fill(img, rr <= 8, 0.95 - rr / 12, gold, dither=0.25)
    # low balustrade and the floor
    rail = (_YY >= 340) & (_YY < 372) & ((np.abs((_XX % 14) - 7) < 2.6) | (_YY < 345) | (_YY >= 367))
    fill(img, rail, 0.42 + 0.3 * (_YY < 345), stone, dither=0.2)
    fill(img, _YY >= 388, 0.25, stone)
    floor_shadow(img, 300)
    return img


BACKS = {
    'Citadel': back_citadel, 'Sanctum': back_sanctum, 'Clock': back_clock,
    'Canyon': back_canyon, 'Forest': back_forest, 'Cradle': back_cradle,
}

# Sky colours behind the outdoor backs, top to bottom. The game paints these as bands (StageBuilder.SkyBands).
SKIES = {
    'Canyon': ['#1a0c1e', '#2a1226', '#3e1a2a', '#582430', '#7a3434', '#a04a38', '#c4683e'],
    'Forest': ['#04050c', '#060912', '#080d18', '#0b121f', '#0f1826', '#131f2e'],
    'Cradle': ['#141428', '#1e1c3a', '#2e2648', '#4a3452', '#6e4656', '#946052'],
}


def all_backs():
    return {'Back_' + look: fn() for look, fn in BACKS.items()}



# ---------------------------------------------------------------- props on the floor
PROP_LIGHTS = {}


def _prop(name, cv, lights=()):
    PROP_LIGHTS[name] = list(lights)
    return cv.render()


def prop_brazier():
    cv = Canvas(28, 40)
    for (x0, x1) in ((6, 10), (22, 18), (14, 14)):
        cv.capsule(x0, 39, x1, 20, 1.3, 1.1, 'sc_iron', z=1)
    cv.ellipse(14, 19, 11, 5, 'sc_iron', z=2, flat=0.1)
    cv.rect(3, 14, 25, 19, 'sc_iron', z=2.1, bevel=1, flat=0.2)
    for (x, h) in ((9, 9), (14, 13), (19, 8), (12, 7), (17, 10)):
        cv.ellipse(x, 14 - h * 0.45, 2.6, h * 0.55, 'sc_fire', z=3, flat=0.5, bias=0.25 + h * 0.02, ao=False)
    return _prop('Citadel_0', cv, [(14, 9)])


def prop_statue():
    cv = Canvas(36, 60)
    cv.rect(4, 50, 32, 60, 'sc_stone', z=1, bevel=1, flat=0.2)
    cv.rect(7, 46, 29, 51, 'sc_stone', z=1.1, bevel=1, flat=0.3)
    cv.capsule(13, 46, 13, 32, 3.2, 3.6, 'sc_stone', z=2)
    cv.capsule(22, 46, 22, 32, 3.2, 3.6, 'sc_stone', z=2)
    cv.poly([(9, 18), (27, 18), (25, 34), (11, 34)], 'sc_stone', z=2.2, bevel=1, flat=0.1, vgrad=-0.3)
    cv.ellipse(18, 18, 9, 4, 'sc_stone', z=2.3, flat=0.2)
    cv.erase_ellipse(18, 12, 4, 5)                       # the head broke off long ago
    cv.rect(17, 30, 19, 50, 'sc_marble', z=3, bevel=0, flat=0.1)   # sword point down
    cv.rect(13, 28, 23, 31, 'sc_stone', z=3.1, bevel=1, flat=0.3)
    cv.poly([(26, 20), (33, 22), (32, 36), (28, 40), (25, 35)], 'sc_stone', z=2.6, bevel=1, flat=0.0)
    cv.line(10, 22, 14, 30, hexc('#16151f'))
    cv.ellipse(6, 50, 4, 2.4, 'sc_ivy', z=4, dither=True)
    return _prop('Citadel_1', cv)


def prop_rubble_flag():
    cv = Canvas(40, 44)
    rng = np.random.default_rng(7)
    for _ in range(9):
        x, y = rng.uniform(5, 35), rng.uniform(33, 41)
        r = rng.uniform(3, 6)
        cv.poly([(x - r, y + r * 0.6), (x - r * 0.6, y - r * 0.7), (x + r * 0.5, y - r * 0.8), (x + r, y + r * 0.6)],
                'sc_stone', z=1 + rng.random() * 0.5, bevel=1, flat=0.05, vgrad=-0.4)
    cv.rect(0, 40, 40, 44, 'sc_stone', z=1.6, bevel=1, flat=-0.2)
    cv.capsule(22, 38, 25, 3, 0.9, 0.8, 'sc_wood', z=2)
    cv.ribbon([(25, 5), (32, 7), (37, 6), (39, 10)], [6, 7, 6, 4], 'sc_cloth', z=2.2)
    cv.ribbon([(25, 11), (31, 13), (35, 16)], [5, 4, 2], 'sc_cloth', z=2.1)
    return _prop('Citadel_2', cv)


def prop_candelabra():
    cv = Canvas(26, 52)
    cv.ellipse(13, 49, 8, 3, 'sc_gold', z=1, flat=0.2)
    cv.rect(12, 18, 14, 48, 'sc_gold', z=1.2, bevel=0, flat=0.1)
    cv.ellipse(13, 34, 2.6, 2, 'sc_gold', z=1.3)
    cv.capsule(4, 18, 13, 26, 1, 1, 'sc_gold', z=1.25)
    cv.capsule(22, 18, 13, 26, 1, 1, 'sc_gold', z=1.25)
    for x in (4, 13, 22):
        top = 10 if x == 13 else 13
        cv.rect(x - 1.6, top, x + 1.6, 19, 'sc_marble', z=2, bevel=1, flat=0.3)
        cv.ellipse(x, top - 3, 1.6, 2.6, 'sc_fire', z=3, flat=0.5, bias=0.4, ao=False)
    return _prop('Sanctum_0', cv, [(4, 10), (13, 7), (22, 10)])


def prop_praying():
    cv = Canvas(30, 56)
    cv.rect(3, 47, 27, 56, 'sc_marble', z=1, bevel=1, flat=0.2)
    cv.poly([(9, 16), (21, 16), (25, 47), (5, 47)], 'sc_marble', z=2, bevel=1, flat=0.1, vgrad=-0.3)
    for x in (10, 15, 20):
        cv.line(x, 22, x - (15 - x) * 0.25, 46, hexc('#6c667e'))
    cv.ellipse(15, 12, 6, 6.5, 'sc_marble', z=2.4, flat=0.1)       # hood
    cv.ellipse(15, 14, 3.4, 3.6, 'sc_stone', z=2.5, flat=0.5, bias=-0.2)
    cv.capsule(12, 24, 15, 20, 2, 1.6, 'sc_marble', z=2.6)
    cv.capsule(18, 24, 15, 20, 2, 1.6, 'sc_marble', z=2.6)
    yy, xx = cv.yy, cv.xx
    d = np.sqrt((xx - 15) ** 2 + (yy - 10) ** 2)
    cv.mask_shape((np.abs(d - 9) < 0.9) & (yy < 15), 0.3, 'sc_gold', z=1.5)
    return _prop('Sanctum_1', cv)


def prop_crystal():
    cv = Canvas(30, 40)
    cv.rect(5, 34, 25, 40, 'sc_marble', z=1, bevel=1, flat=0.2)
    for (x, h, w, lean) in ((15, 30, 5, 0), (9, 18, 4, -3), (21, 21, 4, 3), (12, 12, 3, -1)):
        pts = [(x - w, 35), (x - w + lean * 0.3, 35 - h * 0.75), (x + lean, 35 - h), (x + w + lean * 0.3, 35 - h * 0.75), (x + w, 35)]
        cv.poly(pts, 'sc_halo', z=2 + h * 0.01, bevel=1, flat=0.15 + (h % 3) * 0.25, edge=0.5, ao=False)
        cv.line(x + lean * 0.5, 35 - h + 2, x, 34, hexc('#e8b850'))
    return _prop('Sanctum_2', cv, [(15, 18)])


def gear_mask(cv, cx, cy, r, teeth, hole):
    yy, xx = cv.yy, cv.xx
    a = np.arctan2(yy - cy, xx - cx)
    d = np.sqrt((xx - cx) ** 2 + (yy - cy) ** 2)
    outer = r + 1.8 * (np.cos(a * teeth) > 0.1)
    return (d <= outer) & (d >= hole)


def prop_gears():
    cv = Canvas(44, 30)
    for (cx, cy, r, t, z) in ((14, 18, 11, 9, 1), (31, 21, 8, 7, 1.2), (24, 9, 6, 6, 1.4)):
        m = gear_mask(cv, cx, cy, r, t, r * 0.28)
        cv.mask_shape(m, 0.15 - 0.3 * ((cv.yy - cy) / r), 'sc_brass', z=z)
        ring = gear_mask(cv, cx, cy, r * 0.62, 1, r * 0.5) & m
        cv.mask_shape(ring, -0.3, 'sc_brass', z=z + 0.01)
    return _prop('Clock_0', cv)


def prop_lamp():
    cv = Canvas(20, 64)
    cv.rect(6, 58, 14, 64, 'sc_brass', z=1, bevel=1, flat=0.2)
    cv.rect(9, 16, 11, 58, 'sc_iron', z=1.1, bevel=0, flat=0.1)
    cv.capsule(10, 20, 15, 16, 0.8, 0.8, 'sc_iron', z=1.2)
    cv.rect(4, 6, 16, 8, 'sc_brass', z=2, bevel=0, flat=0.3)
    cv.rect(5, 8, 15, 18, 'sc_amber', z=2, bevel=0, flat=0.4, ao=False)
    cv.rect(4, 18, 16, 20, 'sc_brass', z=2.1, bevel=0, flat=0.1)
    cv.line(10, 8, 10, 17, hexc('#5e3e18'))
    cv.poly([(6, 6), (10, 1), (14, 6)], 'sc_brass', z=2.2, bevel=1, flat=0.2)
    return _prop('Clock_1', cv, [(10, 13)])


def prop_crates():
    cv = Canvas(40, 36)
    for (x0, y0, x1, y1, z) in ((2, 18, 22, 36, 1), (20, 22, 38, 36, 1.1), (8, 4, 24, 19, 1.2)):
        cv.rect(x0, y0, x1, y1, 'sc_wood', z=z, bevel=1, flat=0.1)
        cv.line(x0 + 1, y0 + 1, x1 - 2, y1 - 2, hexc('#22160e'))
        for (cx, cy) in ((x0, y0), (x1 - 3, y0), (x0, y1 - 3), (x1 - 3, y1 - 3)):
            cv.rect(cx, cy, cx + 3, cy + 3, 'sc_brass', z=z + 0.05, bevel=0, flat=0.3)
    return _prop('Clock_2', cv)


def prop_rocks():
    cv = Canvas(44, 26)
    for (x, y, rx, ry, z) in ((14, 16, 12, 9, 1), (30, 18, 10, 7, 1.1), (23, 9, 7, 6, 1.2), (39, 22, 5, 4, 1.3)):
        cv.ellipse(x, y, rx, ry, 'sc_rock', z=z, flat=0.1)
    cv.rect(0, 23, 44, 26, 'sc_rock', z=1.5, bevel=0, flat=-0.4)
    return _prop('Canyon_0', cv)


def prop_deadtree():
    cv = Canvas(44, 64)
    cv.capsule(22, 64, 21, 30, 4.5, 3, 'sc_wood', z=1)
    cv.capsule(21, 32, 10, 14, 2.4, 1.2, 'sc_wood', z=1.1)
    cv.capsule(21, 30, 34, 10, 2.2, 1, 'sc_wood', z=1.1)
    cv.capsule(13, 18, 6, 12, 1.2, 0.6, 'sc_wood', z=1.2)
    cv.capsule(29, 17, 38, 20, 1.2, 0.6, 'sc_wood', z=1.2)
    cv.capsule(21, 34, 26, 24, 1.4, 0.7, 'sc_wood', z=1.2)
    cv.capsule(17, 64, 9, 62, 2, 1, 'sc_wood', z=1.3)
    cv.capsule(26, 64, 35, 63, 2, 1, 'sc_wood', z=1.3)
    cv.ribbon([(34, 10), (36, 15), (35, 20)], [3, 3, 1], 'sc_cloth', z=2)
    return _prop('Canyon_1', cv)


def prop_skull():
    cv = Canvas(48, 32)
    cv.ellipse(22, 20, 13, 10, 'sc_bone', z=1, flat=0.1)
    cv.ellipse(34, 25, 9, 6, 'sc_bone', z=1.1, flat=0.1)
    cv.capsule(14, 14, 4, 4, 3, 1, 'sc_bone', z=0.9)
    cv.capsule(4, 4, 8, 1, 1, 0.6, 'sc_bone', z=0.9)
    cv.capsule(26, 12, 32, 2, 2.6, 0.8, 'sc_bone', z=0.8)
    cv.ellipse(20, 19, 3.2, 3, 'sc_rock', z=2, flat=0.6, bias=-0.6)
    cv.ellipse(29, 19, 2.6, 2.4, 'sc_rock', z=2, flat=0.6, bias=-0.6)
    for x in range(30, 42, 3):
        cv.px(x, 28, hexc('#4a4036'))
    cv.rect(0, 29, 48, 32, 'sc_rock', z=0.5, bevel=0, flat=-0.4)
    return _prop('Canyon_2', cv)


def prop_shrooms():
    cv = Canvas(36, 34)
    for (x, h, r, z) in ((10, 20, 7, 1), (22, 26, 8, 1.2), (30, 12, 4.5, 1.4), (16, 10, 4, 1.5)):
        cv.capsule(x, 34, x + 1, 34 - h, 1.8, 1.4, 'sc_bone', z=z)
        cv.ellipse(x + 1, 34 - h, r, r * 0.55, 'sc_shroom', z=z + 0.1, flat=0.3, bias=0.1, ao=False)
        cv.ellipse(x + 1, 34 - h + r * 0.35, r * 0.8, r * 0.18, 'sc_bark', z=z + 0.05, flat=0.5)
    cv.rect(0, 31, 36, 34, 'sc_leaf', z=2, bevel=0, flat=0.0)
    return _prop('Forest_0', cv, [(23, 8), (11, 14)])


def prop_stump():
    cv = Canvas(40, 30)
    cv.rect(10, 10, 30, 30, 'sc_bark', z=1, bevel=1, flat=0.1, hgrad=-0.6)
    cv.ellipse(20, 10, 10, 3.2, 'sc_wood', z=1.2, flat=0.3, bias=0.3)
    cv.ellipse(20, 10, 6, 1.8, 'sc_wood', z=1.3, flat=0.6, bias=-0.1)
    cv.capsule(10, 28, 3, 30, 2.4, 1, 'sc_bark', z=1.1)
    cv.capsule(30, 28, 37, 30, 2.4, 1, 'sc_bark', z=1.1)
    for (x, a) in ((6, -0.5), (33, 0.4), (27, 0.9)):
        for k in range(5):
            cv.line(x, 30, x + math.sin(a + k * 0.35 - 0.7) * 9, 30 - math.cos(a + k * 0.35 - 0.7) * 11, hexc('#244a36'))
    return _prop('Forest_1', cv)


def prop_flowers():
    cv = Canvas(28, 40)
    for (x, h, lean) in ((7, 26, -3), (14, 34, 1), (21, 22, 3)):
        cv.line(x, 40, x + lean, 40 - h, hexc('#1a3a2c'))
        cv.ellipse(x + lean, 40 - h - 2, 2.6, 3, 'sc_shroom', z=2, flat=0.3, bias=0.2, ao=False)
        cv.ellipse(x + lean * 0.5 + 2, 40 - h * 0.5, 2.6, 1.2, 'sc_leaf', z=1.5, flat=0.2)
    return _prop('Forest_2', cv, [(15, 6), (4, 13), (24, 16)])


def prop_suncrystal():
    cv = Canvas(30, 44)
    for (x, h, w, lean) in ((15, 36, 5, 1), (8, 22, 4, -4), (22, 26, 4, 4), (12, 14, 3, -1), (19, 12, 3, 1)):
        pts = [(x - w, 42), (x - w + lean * 0.3, 42 - h * 0.75), (x + lean, 42 - h), (x + w + lean * 0.3, 42 - h * 0.75), (x + w, 42)]
        cv.poly(pts, 'sc_sun', z=2 + h * 0.01, bevel=1, flat=0.1 + (h % 4) * 0.22, edge=0.5, ao=False)
        cv.line(x + lean * 0.5, 42 - h + 2, x, 41, hexc('#d86a10'))
    cv.rect(2, 40, 28, 44, 'sc_ochre', z=3, bevel=1, flat=0.0)
    return _prop('Cradle_0', cv, [(15, 20)])


def prop_urn():
    cv = Canvas(26, 34)
    cv.ellipse(13, 21, 10, 10, 'sc_gold', z=1, flat=0.0)
    cv.rect(8, 4, 18, 12, 'sc_gold', z=1.1, bevel=1, flat=0.1)
    cv.ellipse(13, 4, 7, 2, 'sc_gold', z=1.2, flat=0.3)
    cv.rect(9, 30, 17, 34, 'sc_gold', z=1.1, bevel=1, flat=0.0)
    cv.rect(4, 19, 22, 21, 'sc_ochre', z=1.3, bevel=0, flat=0.2)
    cv.capsule(4, 12, 2, 20, 1, 1, 'sc_gold', z=0.9)
    cv.capsule(22, 12, 24, 20, 1, 1, 'sc_gold', z=0.9)
    return _prop('Cradle_1', cv)


def prop_obelisk():
    cv = Canvas(24, 64)
    cv.rect(2, 56, 22, 64, 'sc_ochre', z=1, bevel=1, flat=0.2)
    cv.poly([(6, 56), (8, 12), (16, 12), (18, 56)], 'sc_ochre', z=1.1, bevel=1, flat=0.1, hgrad=-0.4)
    cv.poly([(8, 12), (12, 4), (16, 12)], 'sc_gold', z=1.2, bevel=1, flat=0.3)
    cv.ellipse(12, 22, 4, 4, 'sc_sun', z=1.3, flat=0.3, bias=0.3, ao=False)
    for k in range(4):
        cv.line(10, 32 + k * 6, 14, 32 + k * 6, hexc('#3e2c16'))
    return _prop('Cradle_2', cv, [(12, 22)])


PROPS = {
    'Citadel': (prop_brazier, prop_statue, prop_rubble_flag),
    'Sanctum': (prop_candelabra, prop_praying, prop_crystal),
    'Clock': (prop_gears, prop_lamp, prop_crates),
    'Canyon': (prop_rocks, prop_deadtree, prop_skull),
    'Forest': (prop_shrooms, prop_stump, prop_flowers),
    'Cradle': (prop_suncrystal, prop_urn, prop_obelisk),
}


def all_props():
    out = {}
    for look, fns in PROPS.items():
        for k, fn in enumerate(fns):
            out['Prop_%s_%d' % (look, k)] = fn()
    return out


def _over(dst, layer):
    a = layer[..., 3:4] / 255.0
    dst[..., :3] = (dst[..., :3] * (1 - a) + layer[..., :3] * a).astype(np.uint8)
    dst[..., 3] = np.maximum(dst[..., 3], layer[..., 3])


def _preview_backs(path):
    from PIL import Image
    rows = []
    for look, fn in BACKS.items():
        img = fn()
        bg = np.zeros((BACK_H, BACK_W * 2, 4), dtype=np.uint8)
        sky = SKIES.get(look)
        if sky:
            for y in range(BACK_H):
                c = hexc(sky[min(len(sky) - 1, int(y / BACK_H * len(sky)))])
                bg[y, :] = c
        else:
            bg[:, :] = hexc({'Citadel': '#1b1d2a', 'Sanctum': '#29263a', 'Clock': '#1f1816'}[look])
        _over(bg, np.concatenate([img, img], axis=1))
        rows.append(bg)
    sheet = np.concatenate(rows, axis=0)
    Image.fromarray(sheet, 'RGBA').resize((BACK_W * 2, BACK_H * len(rows)), Image.NEAREST).save(path)
    return path


if __name__ == '__main__':
    import sys
    mode = sys.argv[1] if len(sys.argv) > 1 else 'gates'
    out = sys.argv[2] if len(sys.argv) > 2 else '/tmp/artmock/%s.png' % mode
    if mode == 'backs':
        print(_preview_backs(out))
    elif mode == 'props':
        imgs = list(all_props().values())
        hmax = max(im.shape[0] for im in imgs)
        wmax = max(im.shape[1] for im in imgs)
        padded = []
        for im in imgs:
            p = np.zeros((hmax, wmax, 4), dtype=np.uint8)
            p[hmax - im.shape[0]:, :im.shape[1]] = im
            padded.append(p)
        print(preview(padded, scale=4, cols=9, path=out))
    elif mode == 'gates':
        gates = all_gates()
        frames = []
        portal = gates['GatePortal']
        bars = gates['GateBars']
        for look in LOOKS:
            f = gates['Gate_' + look]
            closed = np.zeros_like(f)
            p = portal.copy()
            p[..., :3] = (p[..., :3] * np.array([0.16, 0.12, 0.2])).astype(np.uint8)
            for layer in (p, bars, f):
                _over(closed, layer)
            opened = np.zeros_like(f)
            p = portal.copy()
            p[..., :3] = (p[..., :3] * np.array([0.5, 1.0, 0.8])).astype(np.uint8)
            for layer in (p, f):
                _over(opened, layer)
            frames += [closed, opened]
        print(preview(frames, scale=4, cols=6, path=out))
