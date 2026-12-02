"""Props for the story scenes: the noon village (clay houses, the far citadel with its bell, the sun that
never sets), the dark blot of a shadow on the ground, and the clockwork knight's winding key.
These are drawn in colour; the game shows them with a white tint (the Blot is white and takes its tint)."""
import math
import numpy as np
from px import Canvas, ramp, preview, hexc

ramp('clay', ['#6b4a35', '#93694a', '#b98d64', '#d7b085', '#ecd0a6', '#faead0'])
ramp('clay_w', ['#7a6a5c', '#a39282', '#c7b8a6', '#e2d6c6', '#f5eee2', '#fffbf3'])
ramp('beam', ['#2a1a10', '#45301e', '#664a30', '#8a6844'])
ramp('cloth_r', ['#4a1418', '#7a2228', '#a8363a', '#cf5a52'])
ramp('cloth_t', ['#0f3a3a', '#1a5a58', '#2a807a', '#4aa89c'])
ramp('hole', ['#140c10', '#22161a', '#33232a'])
ramp('pot', ['#4a2416', '#743a22', '#9c5534', '#c27a4e'])
ramp('far', ['#7e8aa8', '#93a0bb', '#a9b5cc', '#bfc9dc', '#d4dcea', '#e8eef7'])
ramp('far_d', ['#5f6a8a', '#6f7a98', '#808ba7'])
ramp('far_bell', ['#9a8a5a', '#b8a670', '#d6c48a', '#f0e2a8'])
ramp('hill', ['#a7a98a', '#b9bb9b', '#cacbab', '#dadbbd', '#e8e9cf'])
ramp('keybrass', ['#3a2410', '#6a4418', '#9a6a26', '#c8963c', '#ebc266', '#fff0b0'])
ramp('sun', ['#fff0a0', '#fffbe0', '#ffffff'], emissive=True)
ramp('sun_halo', ['#ffe27a', '#fff2b8'], emissive=True)
ramp('white', ['#ffffff'])


def house(tall=False):
    # walls stay low next to the door so a person at the door looks the right size (the game draws these at 2x)
    w, h = (88, 98) if tall else (100, 62)
    cv = Canvas(w, h)
    top = 30 if tall else 12
    # wall block with soft rounded corners (adobe)
    cv.poly([(6, top + 2), (8, top), (w - 8, top), (w - 6, top + 2), (w - 4, h), (4, h)], 'clay_w' if tall else 'clay', z=1,
            bevel=2, flat=0.2, edge=0.35, vgrad=-0.25, hgrad=-0.2)
    wall_dark = hexc('#b98d64') if not tall else hexc('#c7b8a6')
    # plaster cracks
    for (x0, y0, x1, y1) in ((14, top + 10, 18, top + 18), (w - 20, top + 24, w - 16, top + 30), (30, h - 14, 34, h - 10)):
        cv.line(x0, y0, x1, y1, wall_dark)
    # parapet and roof beams sticking out
    cv.rect(4, top - 4, w - 4, top + 2, 'clay_w' if tall else 'clay', z=1.5, bevel=1, flat=0.45)
    for k in range(5):
        bx = 12 + k * (w - 24) / 4
        cv.rect(bx - 2, top + 3, bx + 2, top + 7, 'beam', z=1.6, bevel=1, flat=0.3)
    if tall:
        # upper floor: small terrace with a hanging cloth
        cv.poly([(16, 6), (w - 26, 6), (w - 24, top - 2), (14, top - 2)], 'clay_w', z=1.2, bevel=2, flat=0.25, vgrad=-0.2)
        cv.rect(14, 2, w - 24, 7, 'clay_w', z=1.3, bevel=1, flat=0.5)
        cv.ellipse(w / 2 - 6, 15, 4.0, 5.0, 'hole', z=1.4, flat=0.6, bias=-0.2, ao=False)
        cv.rect(w / 2 - 10, 15, w / 2 - 2, 21, 'hole', z=1.4, bevel=0, flat=0.5, ao=False)
        cv.poly([(w - 22, top + 2), (w - 8, top + 2), (w - 10, top + 20), (w - 20, top + 18)], 'cloth_t', z=2.2, bevel=1, flat=0.2)
    # doorway: arched, dark, with a cloth curtain half drawn
    dx = w * 0.36
    dw, dh = 16, 30
    cv.ellipse(dx, h - dh + 2, dw / 2, 7, 'hole', z=2, flat=0.6, bias=-0.3, ao=False)
    cv.rect(dx - dw / 2, h - dh + 2, dx + dw / 2, h, 'hole', z=2, bevel=0, flat=0.6, bias=-0.3, ao=False)
    cv.poly([(dx - dw / 2, h - dh - 2), (dx + 1, h - dh - 2), (dx - 1, h - 2), (dx - dw / 2, h)], 'cloth_r', z=2.3, bevel=1, flat=0.15)
    cv.line(dx - 5, h - dh, dx - 6, h - 4, hexc('#7a2228'))
    cv.capsule(dx - dw / 2 - 1, h - dh - 3, dx + dw / 2 + 1, h - dh - 3, 1.2, 1.2, 'beam', z=2.4)
    # window with wooden shutters
    wx, wy = w * 0.72, top + (30 if tall else 20)
    cv.rect(wx - 6, wy - 6, wx + 6, wy + 5, 'hole', z=2, bevel=0, flat=0.6, ao=False)
    cv.rect(wx - 11, wy - 7, wx - 6, wy + 6, 'beam', z=2.2, bevel=1, flat=0.3)
    cv.rect(wx + 6, wy - 7, wx + 11, wy + 6, 'beam', z=2.2, bevel=1, flat=0.3)
    cv.rect(wx - 8, wy + 5, wx + 8, wy + 7, 'beam', z=2.3, bevel=0, flat=0.4)
    # clay pots by the wall
    for px_, s in ((w - 16, 1.0), (w - 24, 0.75)):
        cv.ellipse(px_, h - 5 * s, 5 * s, 5.5 * s, 'pot', z=3, bias=0.05)
        cv.rect(px_ - 2.5 * s, h - 11 * s, px_ + 2.5 * s, h - 9 * s, 'pot', z=3.1, bevel=0, flat=0.3)
    return cv.render()


def castle():
    """The broken citadel far away on its hill, washed pale by the noon haze. The bell hangs in the middle tower."""
    w, h = 220, 160
    cv = Canvas(w, h)
    # hill
    cv.ellipse(w / 2, h + 40, 150, 78, 'hill', z=0, flat=0.55, bias=0.1, ao=False)
    base = 112
    # curtain walls with crenellations, one side broken
    cv.rect(30, base - 26, w - 30, base + 10, 'far', z=1, bevel=1, flat=0.3, vgrad=-0.2)
    for x in range(30, w - 30, 8):
        if 140 < x < 168:
            continue
        cv.rect(x, base - 31, x + 5, base - 26, 'far', z=1.1, bevel=0, flat=0.4)
    cv.poly([(140, base - 26), (168, base - 26), (162, base - 12), (152, base - 18), (146, base - 8)], 'hill', z=1.2, bevel=0, flat=0.6)
    # side towers (the right one has lost its top)
    for tx, th, broken in ((44, 70, False), (w - 50, 56, True)):
        cv.rect(tx - 10, base - th, tx + 10, base + 10, 'far', z=2, bevel=1, flat=0.25, hgrad=-0.3)
        if broken:
            cv.poly([(tx - 10, base - th), (tx - 4, base - th - 7), (tx + 1, base - th - 2), (tx + 6, base - th - 9), (tx + 10, base - th)], 'far', z=2.1, bevel=0, flat=0.25)
        else:
            cv.poly([(tx - 13, base - th), (tx, base - th - 22), (tx + 13, base - th)], 'far_d', z=2.1, bevel=1, flat=0.2, hgrad=-0.4)
        for k in range(3):
            cv.rect(tx - 2, base - th + 12 + k * 16, tx + 2, base - th + 18 + k * 16, 'far_d', z=2.2, bevel=0, flat=0.0)
    # keep and bell tower in the middle
    kx = w / 2 - 6
    cv.rect(kx - 20, base - 58, kx + 20, base + 10, 'far', z=3, bevel=1, flat=0.3, hgrad=-0.25)
    cv.rect(kx - 9, base - 104, kx + 9, base - 56, 'far', z=3.5, bevel=1, flat=0.3, hgrad=-0.3)
    cv.poly([(kx - 13, base - 104), (kx, base - 132), (kx + 13, base - 104)], 'far_d', z=3.6, bevel=1, flat=0.2, hgrad=-0.4)
    # belfry opening and the bell
    cv.ellipse(kx, base - 90, 6, 6, 'far_d', z=3.7, flat=0.5, bias=-0.3, ao=False)
    cv.rect(kx - 6, base - 90, kx + 6, base - 80, 'far_d', z=3.7, bevel=0, flat=0.4, bias=-0.3, ao=False)
    cv.poly([(kx - 2, base - 93), (kx + 2, base - 93), (kx + 4.5, base - 83), (kx - 4.5, base - 83)], 'far_bell', z=3.8, bevel=1, flat=0.2)
    cv.ellipse(kx, base - 82.5, 1.0, 1.0, 'far_bell', z=3.9, flat=0.5)
    # gate
    cv.ellipse(kx, base - 6, 7, 6, 'far_d', z=3.7, flat=0.5, bias=-0.3, ao=False)
    cv.rect(kx - 7, base - 6, kx + 7, base + 10, 'far_d', z=3.7, bevel=0, flat=0.4, bias=-0.3, ao=False)
    # banner of the white lord
    cv.line(kx, base - 132, kx, base - 144, hexc('#808ba7'))
    cv.poly([(kx + 1, base - 144), (kx + 12, base - 141), (kx + 1, base - 137)], 'clay_w', z=4, bevel=0, flat=0.5)
    # road winding down the hill towards the village (left)
    pts = [(kx - 4, base + 10), (kx + 4, base + 10), (kx - 10, base + 26), (kx - 60, base + 40), (kx - 110, h), (kx - 128, h), (kx - 76, base + 38), (kx - 24, base + 24)]
    cv.poly(pts, 'hill', z=0.5, bevel=0, flat=0.85, ao=False)
    return cv.render(outline='#6f7a98')


def sun():
    w = h = 80
    cv = Canvas(w, h)
    c = w / 2
    for k in range(12):
        a = k / 12 * math.tau
        L = 36 if k % 2 == 0 else 30
        x1, y1 = c + math.cos(a) * L, c + math.sin(a) * L
        cv.capsule(c, c, x1, y1, 3.0 if k % 2 == 0 else 2.2, 0.6, 'sun_halo', z=0, bias=0.2, ao=False)
    cv.ellipse(c, c, 22, 22, 'sun_halo', z=1, flat=0.6, bias=0.3, ao=False)
    cv.ellipse(c, c, 17, 17, 'sun', z=2, flat=0.8, bias=0.6, ao=False)
    return cv.render(outline=None)


def blot():
    """A shadow lying on the ground, seen from the side: a flat ellipse with a dithered rim. Tinted at runtime."""
    w, h = 48, 12
    img = np.zeros((h, w, 4), dtype=np.uint8)
    for y in range(h):
        for x in range(w):
            dx = (x + 0.5 - w / 2) / (w / 2)
            dy = (y + 0.5 - h / 2) / (h / 2)
            d = dx * dx + dy * dy
            if d <= 0.55 or (d <= 1.0 and (x + y) % 2 == 0):
                img[y, x] = (255, 255, 255, 255)
    return img


def windkey():
    """The clockwork knight's winding key, brass, standing on its tip."""
    w, h = 24, 36
    cv = Canvas(w, h)
    # bow: two lobes
    cv.ellipse(7.5, 7, 5.5, 5, 'keybrass', z=1, bias=0.1)
    cv.ellipse(16.5, 7, 5.5, 5, 'keybrass', z=1, bias=0.1)
    cv.erase_ellipse(7.5, 7, 2.2, 2.0)
    cv.erase_ellipse(16.5, 7, 2.2, 2.0)
    cv.ellipse(12, 12, 3, 2.5, 'keybrass', z=1.1, bias=0.15)
    # shaft and collar
    cv.capsule(12, 13, 12, 32, 1.8, 1.6, 'keybrass', z=1.2, bias=0.1)
    cv.rect(9, 16, 15, 18, 'keybrass', z=1.3, bevel=1, flat=0.4)
    # bit (square socket)
    cv.rect(9.5, 29, 14.5, 35, 'keybrass', z=1.4, bevel=1, flat=0.2)
    cv.px(10, 9, hexc('#fff0b0'), top=True)
    cv.px(14, 9, hexc('#fff0b0'), top=True)
    return cv.render()


ALL = {
    'House': lambda: house(False),
    'HouseTall': lambda: house(True),
    'Castle': castle,
    'Sun': sun,
    'Blot': blot,
    'WindKey': windkey,
}

if __name__ == '__main__':
    from PIL import Image
    ims = [fn() for fn in ALL.values()]
    mh = max(i.shape[0] for i in ims)
    W = sum(i.shape[1] + 6 for i in ims)
    canvas = Image.new('RGBA', (W, mh), (120, 170, 210, 255))
    x = 0
    for a in ims:
        canvas.alpha_composite(Image.fromarray(a, 'RGBA'), (x, mh - a.shape[0]))
        x += a.shape[1] + 6
    canvas.resize((W * 3, mh * 3), Image.NEAREST).save('prev_village.png')
