"""The travelling merchant's stall in the shop room: a striped awning on two posts, a curtain with shelves of wares,
hanging lanterns, little display stands for the goods and a rug. Final colours (not tinted): the merchant carries the
stall from region to region, so it looks the same everywhere.
"""
import math
import numpy as np
from px import Canvas, ramp, hexc, preview

ramp('st_wood', ['#1e120a', '#33200f', '#4e3218', '#6c4824', '#8e6234', '#b0804a'])
ramp('st_red', ['#3a0c14', '#5c1420', '#82202e', '#a83240', '#c84c54'])
ramp('st_cream', ['#6a5a44', '#8e7c60', '#b4a282', '#d6c6a4', '#f0e4c8'])
ramp('st_curtain', ['#120c1e', '#1c1430', '#271c42', '#342656', '#43326a'])
ramp('st_brass', ['#3a2508', '#6b4510', '#9a6a18', '#c99a2a', '#f0c850', '#fff0a0'])
ramp('st_glow', ['#ffb040', '#ffe08a', '#fffbe0'], emissive=True)
ramp('st_cloth', ['#1e0c2a', '#30144a', '#46206a', '#5e2e8a', '#7a42a8'])
ramp('st_jar_g', ['#0c2a1e', '#16443a', '#22665a', '#36907e', '#5ab8a0'])
ramp('st_jar_b', ['#0e1a3a', '#182c5e', '#244486', '#3a62b0', '#5c88d4'])
ramp('st_jar_r', ['#3a0a10', '#5e121c', '#86202a', '#ae3a3c', '#d66458'])
ramp('st_paper', ['#5a4a30', '#86704a', '#b09a6a', '#d6c290', '#f2e4b8'])

STALL_W, STALL_H = 480, 200
LANTERNS = (96, 240, 384)     # x of the hanging lanterns in the stall picture (the game lights them)


def stall():
    cv = Canvas(STALL_W, STALL_H)
    # curtain at the back with soft vertical folds
    cv.rect(22, 52, STALL_W - 22, STALL_H, 'st_curtain', z=0, bevel=0, flat=-0.1, vgrad=-0.5)
    for x in range(34, STALL_W - 22, 22):
        cv.rect(x, 56, x + 5, STALL_H, 'st_curtain', z=0.1, bevel=1, flat=0.3)
    # shelves of wares on the curtain
    rng = np.random.default_rng(4)
    for sy in (104, 146):
        cv.rect(40, sy, STALL_W - 40, sy + 5, 'st_wood', z=1, bevel=1, flat=0.2)
        x = 46
        while x < STALL_W - 52:
            kind = rng.integers(0, 5)
            if kind == 0:
                r = rng.choice(['st_jar_g', 'st_jar_b', 'st_jar_r'])
                h = int(rng.integers(10, 16))
                cv.rect(x, sy - h, x + 9, sy, r, z=1.2, bevel=1, flat=0.0)
                cv.rect(x + 2, sy - h - 3, x + 7, sy - h, 'st_wood', z=1.25, bevel=0, flat=0.2)
                cv.px(x + 2, sy - h + 2, hexc('#ffffff'), top=True)
                x += 13
            elif kind == 1:
                r = rng.choice(['st_jar_g', 'st_jar_b', 'st_jar_r'])
                cv.ellipse(x + 5, sy - 6, 5.5, 6, r, z=1.2, flat=0.0)
                cv.rect(x + 3, sy - 15, x + 7, sy - 11, r, z=1.25, bevel=0)
                cv.px(x + 3, sy - 9, hexc('#ffffff'), top=True)
                x += 14
            elif kind == 2:
                # a stack of books
                for k in range(int(rng.integers(2, 4))):
                    col = rng.choice(['st_red', 'st_jar_b', 'st_jar_g', 'st_cloth'])
                    cv.rect(x - k, sy - 5 * (k + 1), x + 16 - k, sy - 5 * k, col, z=1.2 + k * 0.01, bevel=1, flat=0.1)
                x += 22
            elif kind == 3:
                # rolled scrolls
                for k in range(3):
                    cv.capsule(x + k * 5, sy - 3, x + k * 5 + 2, sy - 13 + k, 2.2, 2.2, 'st_paper', z=1.2 + k * 0.01, bias=0.1)
                x += 18
            else:
                # a small chest with brass corners
                cv.rect(x, sy - 11, x + 16, sy, 'st_wood', z=1.2, bevel=1, flat=0.1)
                cv.rect(x, sy - 13, x + 16, sy - 9, 'st_wood', z=1.25, bevel=1, flat=0.4)
                cv.rect(x + 6, sy - 9, x + 10, sy - 5, 'st_brass', z=1.3, bevel=0, flat=0.5)
                x += 22
    # posts
    for px0 in (14, STALL_W - 26):
        cv.rect(px0, 30, px0 + 12, STALL_H, 'st_wood', z=3, bevel=2, flat=0.15)
        cv.rect(px0 - 2, STALL_H - 8, px0 + 14, STALL_H, 'st_wood', z=3.1, bevel=1, flat=0.3)
    # awning: stripes with a scalloped hem, a beam along the top
    stripe = 32
    for i in range(STALL_W // stripe):
        x0 = i * stripe
        r = 'st_red' if i % 2 == 0 else 'st_cream'
        cv.poly([(x0, 18), (x0 + stripe, 18), (x0 + stripe, 50), (x0, 50)], r, z=4, bevel=1, flat=0.1, vgrad=0.4)
        cv.ellipse(x0 + stripe / 2, 50, stripe / 2, 8, r, z=4.05, flat=0.3, bias=-0.1)
    cv.rect(0, 10, STALL_W, 20, 'st_wood', z=4.2, bevel=1, flat=0.3)
    for x in range(8, STALL_W, 40):
        cv.ellipse(x, 15, 1.6, 1.6, 'st_brass', z=4.3, flat=0.8)
    # the merchant's sign: a brass disc with a coin on it, hanging over the middle
    cx = STALL_W / 2
    sy = 36
    cv.ellipse(cx, sy, 15, 13, 'st_wood', z=4.5, flat=0.3)
    cv.ellipse(cx, sy, 11.5, 10, 'st_brass', z=4.6, flat=0.2, bias=0.1)
    cv.ellipse(cx, sy, 6, 6, 'st_brass', z=4.7, flat=0.6, bias=0.3)
    cv.line(cx - 2, sy - 3, cx + 2, sy - 3, hexc('#6b4510'))
    cv.line(cx, sy - 5, cx, sy + 5, hexc('#6b4510'))
    cv.line(cx - 2, sy + 3, cx + 2, sy + 3, hexc('#6b4510'))
    # hanging lanterns
    for lx in LANTERNS:
        cv.line(lx, 56, lx, 70, hexc('#24160c'))
        cv.poly([(lx - 6, 72), (lx + 6, 72), (lx + 4, 68), (lx - 4, 68)], 'st_brass', z=5, bevel=0, flat=0.3)
        cv.rect(lx - 5, 72, lx + 5, 86, 'st_brass', z=5, bevel=1, flat=0.1)
        cv.rect(lx - 3, 74, lx + 3, 84, 'st_glow', z=5.1, bevel=0, flat=0.6, ao=False)
        cv.rect(lx - 6, 86, lx + 6, 89, 'st_brass', z=5, bevel=0, flat=0.3)
    # a string of small lights across the front of the awning
    for k in range(int(STALL_W / 20)):
        x = 10 + k * 20
        y = 62 + 5 * math.sin(k / 24 * math.pi * 2 * 4) ** 2
        cv.px(x, y, hexc(['#ffe08a', '#ffb0d0', '#a8f0ff'][k % 3]), top=True)
    return cv.render()


def stand():
    cv = Canvas(40, 28)
    cv.rect(6, 6, 34, 28, 'st_wood', z=1, bevel=1, flat=0.1)
    cv.rect(2, 2, 38, 8, 'st_wood', z=1.2, bevel=1, flat=0.4)
    # a velvet cloth with a gold hem hanging over the front
    cv.poly([(4, 5), (36, 5), (34, 20), (28, 17), (20, 21), (12, 17), (6, 20)], 'st_cloth', z=1.4, bevel=1, flat=0.15, vgrad=-0.3)
    for x in range(6, 35, 3):
        cv.px(x, 6, hexc('#f0c850'), top=True)
    cv.line(20, 7, 20, 18, hexc('#f0c850'))
    return cv.render()


def rug():
    cv = Canvas(448, 10)
    cv.rect(0, 0, 448, 10, 'st_red', z=1, bevel=1, flat=0.2)
    for x in range(4, 444, 12):
        cv.poly([(x, 5), (x + 4, 2), (x + 8, 5), (x + 4, 8)], 'st_brass', z=1.1, bevel=0, flat=0.4)
    return cv.render(outline=None)


ALL = {'ShopStall': stall, 'ShopStand': stand, 'ShopRug': rug}

if __name__ == '__main__':
    from PIL import Image
    for name, fn in ALL.items():
        img = fn()
        Image.fromarray(img, 'RGBA').resize((img.shape[1] * 3, img.shape[0] * 3), Image.NEAREST).save('/tmp/artmock/%s.png' % name)
