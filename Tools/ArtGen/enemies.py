import math
from px import Canvas, ramp, limb, preview, hexc
from hum import TAU

# shared materials
ramp('iron', ['#151820', '#262b38', '#3c4456', '#5a667c', '#8593a8', '#c3cddb'])
ramp('steel', ['#141c2c', '#22314a', '#34507a', '#4c73a3', '#76a0cc', '#b7d6f0'])
ramp('leather', ['#1c110c', '#2f1d14', '#48301f', '#664530', '#8a6045'])
ramp('bone', ['#4a3b2c', '#7a6750', '#ad9a7b', '#ddcfb1', '#fff7e2'])
ramp('glow_w', ['#c9c2ff', '#ffffff'], emissive=True)
ramp('glow_o', ['#ff7a1a', '#ffc04a', '#fff3c0'], emissive=True)
ramp('glow_r', ['#ff3b3b', '#ff9a7a', '#ffe0d0'], emissive=True)
ramp('glow_g', ['#9dff5a', '#eaffb0'], emissive=True)
ramp('glow_p', ['#ff5ad7', '#ffc2f2'], emissive=True)
ramp('glow_c', ['#5ae8ff', '#d8ffff'], emissive=True)
ramp('glow_y', ['#ffc23a', '#ffe98a', '#fffbe0'], emissive=True)
ramp('dark', ['#07040c', '#0d0816', '#150d22'])

ramp('brute', ['#14060a', '#260b12', '#3d121b', '#581b24', '#77262e', '#9a3a3a', '#bd584c', '#d9806a'])
ramp('stone_o', ['#150f0c', '#241a14', '#38291e', '#4e3a2a', '#684e36', '#866844', '#a68656', '#c4a670'])
ramp('wood', ['#22140b', '#3a2414', '#573720', '#77502f', '#9a6c42', '#be8d5c'])
ramp('straw', ['#3e2c10', '#6a4c1c', '#987028', '#c29a3c', '#e6c466', '#fbe8a4'])
ramp('burlap', ['#2e2016', '#4c3624', '#6c5034', '#8f6e4a', '#b39168', '#d6b88e'])
ramp('goblin', ['#0a1209', '#121f10', '#1c3018', '#284420', '#365a2a', '#487236', '#628e48', '#82ac60'])
ramp('pack', ['#1e140c', '#33231a', '#4e3828', '#6e5038', '#93704e'])
ramp('bomb', ['#0c0c14', '#1a1a26', '#2c2c3e', '#45455c', '#6c6c88'])
ramp('imp', ['#120818', '#1e0e28', '#2e163c', '#402052', '#562c6a', '#6e3a84', '#8a4ea0', '#a86abc'])
ramp('wing', ['#0c0512', '#180a22', '#261234', '#361a48', '#48245c', '#5c3070'])
ramp('plume', ['#4a0c14', '#7a1420', '#a8202c', '#d23a3c', '#f07060'])
ramp('cloth_b', ['#0e1424', '#1a2540', '#283a5e', '#38517e'])
ramp('moss', ['#0e1c12', '#1a3220', '#2a4c2e', '#3e6a3c', '#5a8c4c', '#82b066'])
ramp('cap', ['#1e0a24', '#3a1240', '#5c1c5e', '#842a7c', '#ac3e96', '#d266b4', '#f0a0d8'])
ramp('ruff', ['#3a3430', '#5e5650', '#8a8078', '#b4aaa0', '#dcd4c8'])
ramp('crys', ['#5a4320', '#8a6a30', '#b8944a', '#e0c070', '#f6e2a0', '#fff8dc', '#ffffff'])


# Region look. variants.py fills this while it draws a region's version of a monster (see REGIONS there);
# the drawing functions read it through S(). Empty = the citadel look.
STYLE = {}


def S(key, default=None):
    return STYLE.get(key, default)


class P(dict):
    def __getattr__(self, k):
        return self.get(k, 0.0)


def legs2(cv, cx, gy, hip_y, spread, phase, stride, r, ramp_leg, ramp_foot, z_back, z_front, lift=2.0, foot=2.6, knee_out=1.0):
    """Short stubby legs: two capsules with feet; phase animates a walk."""
    for side, z in ((-1, z_back), (1, z_front)):
        s = math.sin(phase + (0 if side > 0 else math.pi))
        fx = cx + side * spread * 0.5 + s * stride
        fy = gy - max(0.0, math.cos(phase + (0 if side > 0 else math.pi))) * lift
        hx = cx + side * spread * 0.35
        kx = (hx + fx) / 2 + knee_out
        ky = (hip_y + fy) / 2
        cv.capsule(hx, hip_y, kx, ky, r, r * 0.9, ramp_leg, z=z, grp=20 + side)
        cv.capsule(kx, ky, fx, fy - 1.2, r * 0.9, r * 0.85, ramp_leg, z=z + 0.05, grp=20 + side)
        cv.ellipse(fx + foot * 0.35, fy - 1.2, foot, 1.8, ramp_foot, z=z + 0.1, grp=20 + side)


# ------------------------------------------------------------------ Brute
def brute(p):
    W, H, gy, cx = 60, 48, 45, 28
    cv = Canvas(W, H)
    lean = p.lean
    bob = p.bob
    hip_y = gy - 9 + bob
    legs2(cv, cx, gy, hip_y, 8, p.phase, p.stride, 2.6, 'brute', 'leather', 1, 4, lift=2.5, foot=3.0)
    # torso: big hunched ellipse
    tx = cx + 1 + lean * 9
    ty = hip_y - 10 + abs(lean) * 2
    # back arm
    shb = (tx - 4 + lean * 3, ty - 5)
    eb = limb(*shb, 7, p.armB)
    hb = limb(*eb, 7, p.armB + 0.4)
    cv.capsule(*shb, *eb, 3.2, 2.8, 'brute', z=1.5, grp=2, bias=-0.15)
    cv.capsule(*eb, *hb, 2.8, 2.6, 'brute', z=1.6, grp=2, bias=-0.15)
    cv.ellipse(hb[0], hb[1] + 1, 3.4, 3.0, 'brute', z=1.7, grp=2, bias=-0.1)
    # loincloth
    cv.poly([(cx - 3, hip_y - 2), (cx + 6, hip_y - 2), (cx + 5, hip_y + 6), (cx + 2, hip_y + 4.5), (cx - 1.5, hip_y + 6)], 'leather', z=3.2, grp=3, bevel=1)
    cv.ellipse(tx, ty, 11.5, 10.0, 'brute', z=3, grp=3, rot=lean * 0.6, bias=0.05)
    # belly highlight and chest scar
    cv.ellipse(tx + 3, ty + 3, 6.0, 5.5, 'brute', z=3.1, grp=3, bias=0.18, ao=False)
    cv.line(tx - 3, ty - 5, tx + 2, ty - 1, hexc('#44121c'))
    # belt
    cv.capsule(cx - 8, hip_y - 2.5, cx + 9, hip_y - 2.5, 1.6, 1.6, 'leather', z=3.3, grp=3)
    cv.rect(cx + 2, hip_y - 4, cx + 6, hip_y - 1, 'iron', z=3.4, grp=3)
    # head: low, forward
    hx = tx + 9 + lean * 5
    hy = ty - 3 + lean * 6 + p.headdy
    cv.ellipse(hx, hy, 6.2, 5.6, 'brute', z=7, grp=5, bias=0.1)
    # brow ridge
    cv.capsule(hx - 1, hy - 2.6, hx + 5, hy - 1.8, 1.4, 1.2, 'brute', z=7.1, grp=5, bias=-0.1)
    brute_headgear(cv, hx, hy, p)
    # eyes
    cv.px(hx + 2.5, hy - 1, hexc(S('eye', '#ffd8a0')), top=True)
    cv.px(hx + 3.5, hy - 1, hexc(S('eye2', '#ff5a32')), top=True)
    # jaw and tusks
    cv.ellipse(hx + 2.5, hy + 2.5, 3.6, 2.4, 'brute', z=7.3, grp=5, bias=-0.05)
    cv.px(hx + 4.5, hy + 1, hexc('#fff7e2'), top=True)
    cv.px(hx + 4.5, hy + 0, hexc('#ddcfb1'), top=True)
    cv.px(hx + 2.0, hy + 1, hexc('#ddcfb1'), top=True)
    if p.mouth:
        cv.px(hx + 3.5, hy + 3, hexc('#26080f'), top=True)
        cv.px(hx + 4.5, hy + 3, hexc('#26080f'), top=True)
    # iron pauldron
    shf = (tx + 1 + lean * 4, ty - 4)
    cv.ellipse(shf[0] - 2, shf[1] - 1.5, 5.0, 3.6, 'iron', z=6.5, grp=7, bias=0.1)
    cv.px(shf[0] - 3, shf[1] - 3, hexc('#c3cddb'), top=True)
    # front arm
    ef = limb(*shf, 7.5, p.armF)
    hf = limb(*ef, 7.5, p.armF + p.elb)
    cv.capsule(*shf, *ef, 3.4, 3.0, 'brute', z=6, grp=8)
    cv.capsule(*ef, *hf, 3.0, 2.8, 'brute', z=6.1, grp=8)
    cv.ellipse(hf[0], hf[1] + 0.5, 3.8, 3.4, 'brute', z=6.2, grp=8, bias=0.05)
    cv.capsule(ef[0] - 1, ef[1] + 1, ef[0] + 1.5, ef[1] + 3, 1.2, 1.2, 'leather', z=6.15, grp=8)
    if p.steam:
        for k in range(3):
            cv.px(hx + 6 + k, hy + 1 - k * 2, hexc('#ddd6ee'), top=True)
    brute_body_marks(cv, tx, ty, hx, hy, shf, ef, hf, p)
    return cv.render(polish=True)


def brute_headgear(cv, hx, hy, p):
    kind = S('horns', 'bone')
    if kind == 'bone':
        cv.capsule(hx - 3, hy - 3, hx - 7, hy - 9, 1.8, 0.8, 'bone', z=2.8, grp=4, bias=-0.2)
        cv.capsule(hx - 7, hy - 9, hx - 5, hy - 13, 0.9, 0.4, 'bone', z=2.8, grp=4, bias=-0.2)
        cv.capsule(hx + 1, hy - 3, hx + 1, hy - 9, 1.9, 0.9, 'bone', z=7.2, grp=6)
        cv.capsule(hx + 1, hy - 9, hx + 4, hy - 13, 0.9, 0.4, 'bone', z=7.2, grp=6)
    elif kind == 'halo':
        # a floating ring of light and a gold circlet: the light lord's jailer
        cv.ellipse(hx - 0.5, hy - 10 + p.headdy * 0.3, 6.5, 1.9, 'glow_y', z=7.6, grp=6, flat=1.0, bias=0.4, ao=False)
        cv.erase_ellipse(hx - 0.5, hy - 10 + p.headdy * 0.3, 4.6, 0.9)
        cv.capsule(hx - 5, hy - 3.2, hx + 4.5, hy - 4.2, 1.1, 1.1, 'iron', z=7.3, grp=6, bias=0.2)
        cv.ellipse(hx + 1.5, hy - 4.4, 1.3, 1.3, 'glow_y', z=7.4, grp=6, flat=1.0, bias=0.6)
    elif kind == 'pipes':
        # two exhaust pipes on the back of a brass head, puffing steam
        cv.capsule(hx - 3, hy - 3, hx - 5, hy - 11, 1.6, 1.4, 'iron', z=2.8, grp=4, bias=-0.1)
        cv.ellipse(hx - 5, hy - 11.5, 2.2, 1.0, 'iron', z=2.85, grp=4, flat=0.5, bias=0.2)
        cv.capsule(hx, hy - 4, hx + 0.5, hy - 9, 1.3, 1.2, 'iron', z=7.2, grp=6)
        cv.ellipse(hx + 0.5, hy - 9.4, 1.9, 0.9, 'iron', z=7.25, grp=6, flat=0.5, bias=0.2)
        for k, (dx, dy) in enumerate(((-6, -14), (-4, -16), (-7, -17), (0, -12), (1, -14))):
            cv.px(hx + dx + (p.bob * 0.5 if k % 2 else 0), hy + dy + p.bob, hexc('#e8e4f0' if k % 2 else '#b8b2c8'), top=True)
        # rivets along the jaw
        for k in range(3):
            cv.px(hx - 3 + k * 2.5, hy + 3.5, hexc('#f6d48a'), top=True)
    elif kind == 'bandana':
        cv.capsule(hx - 5, hy - 3.2, hx + 4.8, hy - 4.0, 1.7, 1.5, 'plume', z=7.3, grp=6, bias=0.1)
        cv.capsule(hx - 5, hy - 3.0, hx - 10, hy - 1 + p.bob * 0.5, 1.2, 0.7, 'plume', z=2.9, grp=4)
        cv.capsule(hx - 5, hy - 2.5, hx - 9, hy + 2.5 + p.bob * 0.5, 1.1, 0.6, 'plume', z=2.95, grp=4, bias=-0.15)
        for k in range(3):
            cv.px(hx - 3 + k * 3, hy - 4, hexc('#ffd0a0'), top=True)
    elif kind == 'antler':
        # branching antlers of dark wood, a tuft of moss on each
        for (x0, z, g) in ((-3, 2.8, 4), (1, 7.2, 6)):
            b = (hx + x0, hy - 4)
            m = (hx + x0 - 2.5, hy - 10)
            t = (hx + x0 - 1, hy - 15)
            cv.capsule(*b, *m, 1.4, 1.0, 'wood', z=z, grp=g, bias=-0.1 if z < 5 else 0.1)
            cv.capsule(*m, *t, 1.0, 0.5, 'wood', z=z, grp=g, bias=-0.1 if z < 5 else 0.1)
            cv.capsule(m[0], m[1], m[0] - 4, m[1] - 3, 0.8, 0.4, 'wood', z=z, grp=g)
            cv.capsule(m[0] + 0.5, m[1] + 2, m[0] + 3.5, m[1] - 1, 0.7, 0.4, 'wood', z=z, grp=g)
            cv.ellipse(m[0] + 0.5, m[1] + 1, 1.6, 1.0, 'moss', z=z + 0.05, grp=g, bias=0.1)
    elif kind == 'flame':
        f = p.bob * 0.8
        cv.poly([(hx - 6, hy - 1), (hx - 10, hy - 12 - f), (hx - 3, hy - 5)], 'glow_o', z=2.8, grp=4, bevel=0, flat=0.4)
        cv.poly([(hx - 4, hy - 4), (hx - 4, hy - 16 + f), (hx + 1, hy - 5)], 'glow_o', z=2.85, grp=4, bevel=0, flat=0.6)
        cv.poly([(hx - 1, hy - 5), (hx + 3, hy - 13 - f), (hx + 4, hy - 4)], 'glow_o', z=7.2, grp=6, bevel=0, flat=0.8)
        cv.poly([(hx - 3, hy - 5), (hx - 2, hy - 11 + f), (hx + 1, hy - 5)], 'glow_y', z=7.25, grp=6, bevel=0, flat=1.0)


def brute_body_marks(cv, tx, ty, hx, hy, shf, ef, hf, p):
    kind = S('chest')
    if kind == 'sigil':
        cv.ellipse(tx + 3, ty + 1, 2.2, 2.2, 'glow_y', z=3.25, grp=3, flat=1.0, bias=0.4, ao=False)
        for k in range(8):
            a = k / 8 * TAU
            cv.px(tx + 3 + math.cos(a) * 3.6, ty + 1 + math.sin(a) * 3.6, hexc('#ffe98a'), top=True)
    elif kind == 'gear':
        cv.ellipse(tx + 2, ty + 1, 3.6, 3.6, 'iron', z=3.25, grp=3, bias=0.2)
        for k in range(8):
            a = k / 8 * TAU + p.phase * 0.25
            cv.rect(tx + 2 + math.cos(a) * 4 - 0.8, ty + 1 + math.sin(a) * 4 - 0.8, tx + 2 + math.cos(a) * 4 + 0.8, ty + 1 + math.sin(a) * 4 + 0.8, 'iron', z=3.24, grp=3)
        cv.ellipse(tx + 2, ty + 1, 1.2, 1.2, 'glow_c', z=3.3, grp=3, flat=1.0, bias=0.5, ao=False)
        for (dx, dy) in ((-7, -4), (-8, 3), (5, -7), (-3, 7)):
            cv.px(tx + dx, ty + dy, hexc('#f6d48a'), top=True)
    elif kind == 'scarf':
        cv.capsule(tx + 4, ty - 7, tx + 10, ty - 5, 1.8, 1.6, 'plume', z=6.6, grp=7, bias=0.1)
        cv.capsule(tx + 4, ty - 6, tx + 1, ty + 1 + p.bob * 0.5, 1.4, 0.9, 'plume', z=6.55, grp=7, bias=-0.1)
    elif kind == 'moss':
        # glowing mushrooms growing on the back and moss on the shoulders
        for (dx, dy, r) in ((-9, -6, 2.4), (-11, -1, 1.8), (-6, -9, 1.6)):
            cv.capsule(tx + dx + 0.6, ty + dy + 2.2, tx + dx, ty + dy + 0.5, 0.6, 0.6, 'bone', z=2.95, grp=3)
            cv.ellipse(tx + dx, ty + dy, r, r * 0.65, 'glow_c', z=3.0, grp=3, flat=0.5, bias=0.3)
        cv.ellipse(shf[0] - 2, shf[1] - 2.5, 4.0, 1.6, 'moss', z=6.7, grp=7, bias=0.15)
        for k in range(4):
            cv.px(tx - 4 + k * 3, ty - 9 + (k % 2), hexc('#86b07a'), top=True)
    elif kind == 'cracks':
        # cooling lava rock: the cracks still glow
        for (x0, y0, x1, y1) in ((-5, -6, -1, -1), (-1, -1, -3, 4), (2, -4, 6, 1), (6, 1, 4, 6), (-7, 2, -4, 6)):
            cv.line(tx + x0, ty + y0, tx + x1, ty + y1, hexc('#ffb040'), top=True)
        cv.line(ef[0], ef[1], hf[0] + 1, hf[1] - 1, hexc('#ff7a1a'), top=True)
        cv.px(hx - 2, hy + 1, hexc('#ffc04a'), top=True)


def brute_frames():
    out = {'idle': [], 'walk': [], 'windup': [], 'attack': [], 'recover': []}
    for i in range(4):
        ph = i / 4 * TAU
        out['idle'].append(brute(P(phase=0, stride=0, bob=-0.6 - 0.6 * math.sin(ph), lean=0.05, armF=0.1 + 0.05 * math.sin(ph), armB=-0.05, elb=0.3, headdy=0.4 * math.sin(ph))))
    for i in range(4):
        ph = i / 4 * TAU
        out['walk'].append(brute(P(phase=ph, stride=3.0, bob=-1.0 * abs(math.sin(ph)), lean=0.12, armF=-0.45 * math.sin(ph), armB=0.45 * math.sin(ph), elb=0.4)))
    for i in range(2):
        out['windup'].append(brute(P(phase=0, stride=0, bob=-1 - i, lean=-0.18, armF=-2.4 - i * 0.2, armB=-1.6, elb=-0.8, headdy=-1, mouth=1, steam=1)))
    for i in range(2):
        out['attack'].append(brute(P(phase=i * 3.1, stride=4.5, bob=0.5, lean=0.55, armF=1.1, armB=-0.9, elb=0.4, headdy=2, mouth=1)))
    for i in range(2):
        out['recover'].append(brute(P(phase=0, stride=0, bob=1.5 + i * 0.5, lean=0.32, armF=0.05, armB=0.0, elb=0.1, headdy=3.0 + i * 0.5)))
    return out


# ------------------------------------------------------------------ Shooter (eye idol)
def shooter(p):
    W, H, gy, cx = 48, 44, 41, 23
    cv = Canvas(W, H)
    bob = p.bob
    hip_y = gy - 6 + bob
    legs2(cv, cx, gy, hip_y, 9, p.phase, p.stride, 2.2, 'stone_o', 'stone_o', 1, 4, lift=1.0, foot=2.4)
    by = hip_y - 10 + p.recoil * 0.5
    bx = cx - p.recoil
    # body: rounded block
    cv.ellipse(bx, by, 12.0, 11.0, 'stone_o', z=3, grp=3, bias=0.05)
    cv.ellipse(bx, by + 6, 10.5, 5.0, 'stone_o', z=3.05, grp=3, bias=-0.2, ao=False)
    shooter_crown(cv, bx, by, p)
    # runes
    for (rx, ry) in ((-8, 2), (-9, -2), (8, 3)):
        cv.px(bx + rx, by + ry, hexc(S('rune', '#ffc04a')), top=True)
    # eye socket
    cv.ellipse(bx + 2.0, by - 0.5, 6.8, 6.2, 'dark', z=3.3, grp=4, flat=0.8, ao=False)
    lid = p.lid
    er = 4.2 + p.eyegrow
    cv.ellipse(bx + 2.5, by - 0.5 + lid * 0.5, er, max(0.8, er - lid), 'glow_o', z=3.4, grp=5, flat=1.0, bias=0.55)
    cv.ellipse(bx + 3.2, by - 0.8 + lid * 0.5, er * 0.45, max(0.5, er * 0.5 - lid * 0.5), 'glow_o', z=3.5, grp=5, flat=1.0, bias=1.0)
    cv.px(bx + 4.0, by - 2.5, hexc('#ffffff'), top=True)
    if lid > 2:
        cv.line(bx - 3, by - 0.5, bx + 7, by - 0.5, hexc('#2a1408'), top=True)
    if p.crack:
        cv.line(bx - 6, by - 6, bx - 3, by - 2, hexc('#2a1408'))
        cv.line(bx - 3, by - 2, bx - 4, by + 2, hexc('#2a1408'))
    # charging sparks
    if p.charge:
        for k in range(6):
            a = k / 6 * TAU + p.charge
            rr = 9 - p.charge * 1.5
            cv.px(bx + 2.5 + math.cos(a) * rr, by - 0.5 + math.sin(a) * rr, hexc('#fff3c0' if k % 2 else '#ffc04a'), top=True)
    return cv.render(polish=True)


def shooter_crown(cv, bx, by, p):
    kind = S('crown', 'spikes')
    if kind == 'spikes':
        for k, (dx, hgt) in enumerate(((-7, 5), (-2.5, 7), (2.5, 7), (7, 5))):
            cv.poly([(bx + dx - 2.2, by - 8.5), (bx + dx + 2.2, by - 8.5), (bx + dx + 0.3, by - 9 - hgt)], 'stone_o', z=2.5, grp=2, bevel=1, flat=0.0)
    elif kind == 'halo':
        # a marble idol with a ring of light floating over it and gold bands
        y = by - 15 + p.bob * 0.6
        cv.ellipse(bx, y, 8.0, 2.2, 'glow_y', z=2.6, grp=2, flat=1.0, bias=0.4, ao=False)
        cv.erase_ellipse(bx, y, 6.0, 1.1)
        cv.poly([(bx - 3, by - 9), (bx + 3, by - 9), (bx, by - 13)], 'iron', z=2.5, grp=2, bevel=1, flat=0.2)
        cv.capsule(bx - 11, by + 4, bx + 11, by + 4, 1.0, 1.0, 'iron', z=3.2, grp=3, bias=0.2)
    elif kind == 'gear':
        # a brass turret: a half gear for a crown and a ring around the lens
        cv.ellipse(bx, by - 9, 7.5, 4.0, 'iron', z=2.5, grp=2, bias=0.1)
        for k in range(7):
            a = math.pi + (k + 0.5) / 7 * math.pi
            x, y = bx + math.cos(a) * 8.5, by - 9 + math.sin(a) * 5.5
            cv.rect(x - 1.2, y - 1.2, x + 1.2, y + 1.2, 'iron', z=2.45, grp=2)
        cv.ellipse(bx + 2.0, by - 0.5, 7.8, 7.2, 'iron', z=3.25, grp=4, bias=0.15)
        for (rx, ry) in ((-9, -5), (-10, 4), (9, -4), (6, 8)):
            cv.px(bx + rx, by + ry, hexc('#f6d48a'), top=True)
    elif kind == 'feathers':
        # a painted totem with a fan of feathers and a red stripe
        for k, dx in enumerate((-6, -2, 2, 6)):
            tip = (bx + dx * 1.5, by - 19 + abs(dx) * 0.6)
            cv.capsule(bx + dx, by - 8, *tip, 1.8, 1.0, 'plume', z=2.5 + k * 0.01, grp=2, bias=0.1 if k % 2 else -0.1)
            cv.px(tip[0], tip[1], hexc('#fff7e2'), top=True)
        cv.capsule(bx - 11, by + 2, bx + 11, by + 2, 1.0, 1.0, 'plume', z=3.2, grp=3)
    elif kind == 'leaves':
        # an old stump: leafy shoots on top and moss down the sides
        for k, (dx, hgt, lean) in enumerate(((-7, 6, -2), (-2, 9, -0.5), (3, 7, 1.5), (7, 5, 2.5))):
            cv.poly([(bx + dx - 2.2, by - 8), (bx + dx + 2.2, by - 8), (bx + dx + lean, by - 8 - hgt)], 'moss', z=2.5, grp=2, bevel=1, flat=0.1)
        cv.capsule(bx - 1, by - 9, bx - 2, by - 17, 0.6, 0.5, 'wood', z=2.4, grp=2)
        cv.ellipse(bx - 3.5, by - 17, 2.2, 1.3, 'moss', z=2.45, grp=2, bias=0.2)
        cv.ellipse(bx - 9, by + 4, 3.0, 4.0, 'moss', z=3.15, grp=3, bias=0.1)
        cv.ellipse(bx + 9, by + 5, 2.4, 3.0, 'moss', z=3.15, grp=3, bias=0.1)
    elif kind == 'crystal':
        # a prism of sunstone: shards rising off the top
        for k, (dx, hgt, w) in enumerate(((-7, 6, 2.2), (-2.5, 11, 2.8), (2.5, 9, 2.4), (7, 6, 2.0))):
            cv.poly([(bx + dx - w, by - 8), (bx + dx + w, by - 8), (bx + dx + w * 0.3, by - 8 - hgt), (bx + dx - w * 0.4, by - 9 - hgt * 0.8)],
                    'crys', z=2.5, grp=2, bevel=1, flat=0.3, edge=0.5)
            cv.px(bx + dx - 0.5, by - 9 - hgt * 0.5, hexc('#ffffff'), top=True)


def shooter_frames():
    out = {'idle': [], 'walk': [], 'windup': [], 'attack': [], 'recover': []}
    for i in range(4):
        ph = i / 4 * TAU
        out['idle'].append(shooter(P(bob=-0.5 - 0.5 * math.sin(ph), lid=1.5 if i == 2 else 0.0)))
    for i in range(4):
        ph = i / 4 * TAU
        out['walk'].append(shooter(P(phase=ph, stride=2.0, bob=-0.8 * abs(math.sin(ph)))))
    for i in range(2):
        out['windup'].append(shooter(P(bob=-1, eyegrow=0.8 + i * 0.6, charge=0.5 + i * 1.2)))
    for i in range(2):
        out['attack'].append(shooter(P(bob=0, eyegrow=1.0 - i * 0.6, recoil=2.5 - i)))
    for i in range(2):
        out['recover'].append(shooter(P(bob=1, lid=3.0 + i, crack=1)))
    return out


# ------------------------------------------------------------------ Shield knight
def shieldman(p):
    W, H, gy, cx = 60, 56, 53, 27
    cv = Canvas(W, H)
    bob = p.bob
    hip_y = gy - 14 + bob
    # legs (armoured)
    for side, z in ((-1, 1), (1, 3.5)):
        s = math.sin(p.phase + (0 if side > 0 else math.pi))
        fx = cx + side * 3 + s * p.stride
        fy = gy - max(0.0, math.cos(p.phase + (0 if side > 0 else math.pi))) * 2.0
        hx = cx + side * 2.2
        kx = (hx + fx) / 2 + 1.0
        ky = (hip_y + fy) / 2
        cv.capsule(hx, hip_y, kx, ky, 2.6, 2.3, 'steel', z=z, grp=20 + side, bias=-0.1 if side < 0 else 0)
        cv.ellipse(kx + 0.5, ky, 2.2, 2.0, 'iron', z=z + 0.05, grp=20 + side)
        cv.capsule(kx, ky, fx, fy - 1.3, 2.3, 2.2, 'steel', z=z + 0.04, grp=20 + side, bias=-0.1 if side < 0 else 0)
        cv.ellipse(fx + 1.0, fy - 1.4, 3.0, 1.9, 'iron', z=z + 0.1, grp=20 + side)
    lean = p.lean
    tx = cx + lean * 8
    ty = hip_y - 8
    # sword arm (back) holding a blade over the shoulder
    shb = (tx - 3, ty - 5)
    eb = limb(*shb, 6, p.armB)
    hb = limb(*eb, 6, p.armB + p.elbB)
    cv.capsule(*shb, *eb, 2.4, 2.2, 'steel', z=1.8, grp=2, bias=-0.15)
    cv.capsule(*eb, *hb, 2.2, 2.0, 'steel', z=1.9, grp=2, bias=-0.15)
    sa = p.sword
    sx, sy = hb[0] + math.cos(sa) * 13, hb[1] + math.sin(sa) * 13
    nxv, nyv = -math.sin(sa), math.cos(sa)
    cv.poly([(hb[0] + nxv * 1.3, hb[1] + nyv * 1.3), (sx + nxv * 0.8, sy + nyv * 0.8), (sx + math.cos(sa) * 2.0, sy + math.sin(sa) * 2.0), (sx - nxv * 0.8, sy - nyv * 0.8), (hb[0] - nxv * 1.3, hb[1] - nyv * 1.3)],
            'iron', z=1.7, grp=2, bevel=1, flat=0.4)
    cv.capsule(hb[0] - nxv * 2.5, hb[1] - nyv * 2.5, hb[0] + nxv * 2.5, hb[1] + nyv * 2.5, 0.9, 0.9, 'leather', z=1.95, grp=2)
    # tabard + torso
    cv.poly([(tx - 6, ty - 7), (tx + 6, ty - 7), (tx + 7, ty + 6), (tx - 7, ty + 6)], 'steel', z=3, grp=3, bevel=2, flat=0.2, vgrad=-0.4)
    cv.poly([(tx - 4, ty - 2), (tx + 4, ty - 2), (tx + 4.5, ty + 10), (tx, ty + 8), (tx - 4.5, ty + 10)], 'cloth_b', z=3.2, grp=4, bevel=1)
    cv.line(tx, ty - 1, tx, ty + 6, hexc(S('trim', '#b7d6f0')))
    cv.line(tx - 2, ty + 1, tx + 2, ty + 1, hexc(S('trim', '#b7d6f0')))
    cv.capsule(tx - 7, ty + 6, tx + 7, ty + 6, 1.3, 1.3, 'leather', z=3.3, grp=4)
    # helmet
    hx, hy = tx + 1 + lean * 4, ty - 13 + p.headdy
    shield_helm(cv, hx, hy, tx, ty, p)
    cv.ellipse(hx, hy, 6.0, 6.4, 'steel', z=5, grp=6, bias=0.1)
    cv.rect(hx - 0.5, hy - 1.5, hx + 6.5, hy + 0.5, 'dark', z=5.2, grp=7, bevel=0)
    vis = S('visor', '#b7d6f0') if not p.dim else S('visor_dim', '#4c73a3')
    cv.px(hx + 3, hy - 0.8, hexc(vis), top=True)
    cv.px(hx + 4, hy - 0.8, hexc(vis), top=True)
    cv.line(hx - 4, hy - 5.5, hx + 3, hy - 6.2, hexc(S('trim', '#b7d6f0')))
    # pauldron
    cv.ellipse(tx + 4, ty - 6, 4.0, 3.0, 'iron', z=5.5, grp=8, bias=0.1)
    # shield arm + shield in front
    shield_board(cv, tx + 9 + p.shieldx, ty + 1 + p.shieldy, p)
    return cv.render(polish=True)


def shield_helm(cv, hx, hy, tx, ty, p):
    kind = S('helm', 'plume')
    if kind == 'plume':
        cv.capsule(hx - 2, hy - 4, hx - 8 - p.plume, hy - 6 + p.plume * 0.5, 2.0, 1.2, 'plume', z=4.8, grp=5)
        cv.capsule(hx - 8 - p.plume, hy - 6 + p.plume * 0.5, hx - 11 - p.plume * 1.5, hy - 2, 1.2, 0.8, 'plume', z=4.8, grp=5)
    elif kind == 'crest':
        # a fan of rays standing up from the helmet
        for k in range(5):
            a = -math.pi / 2 + (k - 2) * 0.32
            ln = 7 if k == 2 else 5.5
            cv.capsule(hx, hy - 4, hx + math.cos(a) * ln, hy - 4 + math.sin(a) * ln, 1.0, 0.5, 'plume', z=4.8, grp=5, bias=0.2)
    elif kind == 'turban':
        cv.ellipse(hx - 0.5, hy - 3.5, 6.8, 4.2, 'plume', z=5.3, grp=7, bias=0.1)
        cv.line(hx - 6, hy - 4, hx + 5, hy - 2, hexc(S('turban_fold', '#8a6045')))
        cv.capsule(hx - 5, hy - 2, hx - 10, hy + 5 + p.plume * 0.4, 1.4, 0.8, 'plume', z=4.8, grp=5)
    elif kind == 'leaf':
        for k, (dx, dy) in enumerate(((-6, -8), (-9, -5), (-3, -10))):
            cv.ellipse(hx + dx - p.plume * 0.5, hy + dy + 2, 2.6, 1.4, 'plume', z=4.8, grp=5, rot=-0.6 + k * 0.4, bias=0.1)
        cv.capsule(hx - 1, hy - 5, hx - 7, hy - 8, 0.6, 0.4, 'wood', z=4.75, grp=5)
    elif kind == 'key':
        # clockwork soldier: a wind-up key turns in its back
        kx, ky = tx - 8, ty - 2
        cv.capsule(tx - 4, ty - 2, kx, ky, 1.0, 1.0, 'iron', z=1.6, grp=2)
        turn = math.sin(p.phase + p.bob)
        cv.ellipse(kx - 1.5, ky - 3 * abs(turn) - 1, 2.2, 1.0 + 1.6 * abs(turn), 'iron', z=1.65, grp=2, bias=0.15)
        cv.ellipse(kx - 1.5, ky + 3 * abs(turn) + 1, 2.2, 1.0 + 1.6 * abs(turn), 'iron', z=1.65, grp=2, bias=0.15)
        cv.capsule(hx, hy - 6, hx, hy - 8, 1.2, 0.8, 'iron', z=5.05, grp=6)


def shield_board(cv, shx, shy, p):
    shape = S('shield', 'tower')
    if p.lowered:
        pts = [(shx - 2, shy + 2), (shx + 6, shy + 6), (shx + 3, shy + 20), (shx - 5, shy + 16)]
        cv.poly(pts, 'steel', z=7, grp=9, bevel=2, flat=0.25, edge=0.4, vgrad=-0.3)
        return
    if shape == 'round':
        cv.ellipse(shx, shy, 7.6, 9.1, 'iron', z=6.95, grp=9, bias=0.1)
        cv.ellipse(shx, shy, 6.6, 8.1, S('shield_ramp', 'wood'), z=7, grp=9, bias=0.05, flat=0.3)
        # rim: a ring of metal around the boards
        for k in range(20):
            a = k / 20 * TAU
            cv.px(shx + math.cos(a) * 6.4, shy + math.sin(a) * 7.9, hexc(S('rim', '#8593a8')), top=True)
        for dx in (-3, 0, 3):
            cv.line(shx + dx, shy - 7, shx + dx, shy + 7, hexc(S('plank', '#3a2414')))
        cv.ellipse(shx + 0.3, shy - 0.5, 2.0, 2.2, 'iron', z=7.2, grp=9, bias=0.15)
    else:
        sh_h, sh_w = 17, 6
        pts = [(shx - sh_w * 0.5, shy - sh_h * 0.55), (shx + sh_w * 0.5, shy - sh_h * 0.6), (shx + sh_w * 0.55, shy + sh_h * 0.35),
               (shx, shy + sh_h * 0.55), (shx - sh_w * 0.55, shy + sh_h * 0.35)]
        cv.poly(pts, 'steel', z=7, grp=9, bevel=2, flat=0.25, edge=0.4, vgrad=-0.3)
        cv.ellipse(shx + 0.3, shy - 1, 2.0, 2.4, 'iron', z=7.2, grp=9, bias=0.15)
        cv.line(shx - 1, shy - sh_h * 0.45, shx - 1, shy + sh_h * 0.4, hexc(S('shield_line', '#76a0cc')))
    emblem = S('emblem')
    if emblem == 'sun':
        cv.ellipse(shx + 0.3, shy - 1, 1.8, 1.8, 'glow_y', z=7.3, grp=9, flat=1.0, bias=0.5, ao=False)
        for k in range(8):
            a = k / 8 * TAU
            cv.px(shx + 0.3 + math.cos(a) * 3.2, shy - 1 + math.sin(a) * 3.6, hexc('#ffe98a'), top=True)
    elif emblem == 'gear':
        for k in range(6):
            a = k / 6 * TAU
            cv.px(shx + 0.3 + math.cos(a) * 3.0, shy - 1 + math.sin(a) * 3.4, hexc('#f6d48a'), top=True)
        cv.px(shx + 0.3, shy - 1, hexc('#5ae8ff'), top=True)
    elif emblem == 'leaf':
        cv.ellipse(shx - 2, shy + 3, 2.4, 1.4, 'moss', z=7.25, grp=9, rot=0.6, bias=0.1)
        cv.ellipse(shx + 2, shy - 5, 1.8, 1.1, 'moss', z=7.25, grp=9, rot=-0.4, bias=0.1)


def shield_frames():
    out = {'idle': [], 'walk': [], 'windup': [], 'attack': [], 'recover': []}
    for i in range(4):
        ph = i / 4 * TAU
        out['idle'].append(shieldman(P(bob=-0.5 - 0.5 * math.sin(ph), armB=-0.4, elbB=-1.6, sword=-1.9, plume=0.5 * math.sin(ph))))
    for i in range(4):
        ph = i / 4 * TAU
        out['walk'].append(shieldman(P(phase=ph, stride=3.0, bob=-0.9 * abs(math.sin(ph)), lean=0.06, armB=-0.4, elbB=-1.6, sword=-1.9, plume=1.0, shieldy=0.6 * math.sin(ph))))
    for i in range(2):
        out['windup'].append(shieldman(P(bob=-1, lean=-0.12, armB=-2.6, elbB=-0.5, sword=-2.9 - i * 0.2, shieldx=-2, shieldy=-1 - i, plume=-0.5)))
    for i in range(2):
        out['attack'].append(shieldman(P(phase=1.5, stride=3, bob=0, lean=0.3, armB=-0.6, elbB=-0.2, sword=-0.6, shieldx=4 - i, shieldy=-1, plume=2)))
    for i in range(2):
        out['recover'].append(shieldman(P(bob=1.0 + i * 0.5, lean=-0.1, armB=0.3, elbB=0.2, sword=1.2, lowered=1, headdy=1.5, dim=1)))
    return out


# ------------------------------------------------------------------ Bomber (goblin sapper)
def bomber(p):
    W, H, gy, cx = 56, 48, 45, 26
    cv = Canvas(W, H)
    bob = p.bob
    hip_y = gy - 7 + bob
    legs2(cv, cx, gy, hip_y, 6, p.phase, p.stride, 1.8, 'goblin', 'leather', 1, 4, lift=2.0, foot=2.4)
    lean = p.lean
    tx = cx + lean * 6
    ty = hip_y - 6
    # backpack with bombs
    px_, py_ = tx - 6.5, ty - 4
    cv.rect(px_ - 3, py_ - 5, px_ + 3, py_ + 4, 'pack', z=1.5, grp=2, bevel=1)
    cv.ellipse(px_ - 1, py_ - 8, 3.0, 3.0, 'bomb', z=1.4, grp=2)
    cv.ellipse(px_ - 4.5, py_ - 6.5, 2.4, 2.4, 'bomb', z=1.3, grp=2)
    cv.line(px_ - 1, py_ - 11, px_ + 0.5, py_ - 12.5, hexc('#8a6045'))
    # back arm
    shb = (tx - 2, ty - 4)
    eb = limb(*shb, 4.5, p.armB)
    hb = limb(*eb, 4.5, p.armB + 0.5)
    cv.capsule(*shb, *eb, 1.6, 1.4, 'goblin', z=1.8, grp=3, bias=-0.15)
    cv.capsule(*eb, *hb, 1.4, 1.3, 'goblin', z=1.9, grp=3, bias=-0.15)
    # body
    cv.ellipse(tx, ty, 6.5, 7.5, 'goblin', z=3, grp=4, bias=0.05)
    cv.poly([(tx - 6, ty - 2), (tx + 6, ty - 2), (tx + 6.5, ty + 7), (tx - 6.5, ty + 7)], 'leather', z=3.1, grp=5, bevel=1, vgrad=-0.3)
    cv.capsule(tx - 6, ty - 1, tx + 5, ty + 5, 1.1, 1.1, 'pack', z=3.2, grp=5)
    for k in range(3):
        cv.ellipse(tx - 3.5 + k * 3.2, ty + 0.5 + k * 1.9, 1.3, 1.3, 'bomb', z=3.3, grp=5)
    # head: big ears, goggles
    hx, hy = tx + 3 + lean * 4, ty - 10 + p.headdy
    head = S('head', 'ears')
    if head in ('ears', 'tinker', 'scarf', 'flame'):
        cv.poly([(hx - 3, hy - 1), (hx - 12, hy - 4 + p.ear), (hx - 3, hy + 2)], 'goblin', z=4.8, grp=6, bevel=1, flat=0.0)
    cv.ellipse(hx, hy, 5.8, 5.2, 'goblin', z=5, grp=7, bias=0.1)
    if head in ('ears', 'tinker', 'scarf', 'flame'):
        cv.poly([(hx + 1, hy - 1), (hx + 9, hy - 6 + p.ear * 0.6), (hx + 3, hy + 2)], 'goblin', z=5.05, grp=7, bevel=1, flat=0.05)
    # nose
    cv.ellipse(hx + 5.5, hy + 1.5, 2.2, 1.6, 'goblin', z=5.3, grp=7, bias=0.15)
    if head in ('hood', 'mushroom'):
        # no goggles: two small glowing eyes
        lens = S('lens', ('#fff3a0', '#ffc23a'))
        ey = hy + (0.2 if head == 'mushroom' else -1.5)
        cv.px(hx + 2.5, ey, hexc(lens[0]), top=True)
        cv.px(hx + 4.5, ey, hexc(lens[1]), top=True)
    else:
        # goggles strap + lenses
        big = 0.6 if head == 'tinker' else 0.0
        cv.capsule(hx - 5, hy - 2.5, hx + 4, hy - 2.5, 1.1, 1.1, 'leather', z=5.2, grp=8)
        cv.ellipse(hx + 2.5, hy - 2.2, 2.2 + big, 2.0 + big, 'iron', z=5.4, grp=8)
        lens = S('lens', ('#eaffb0', '#9dff5a'))
        cv.px(hx + 2.5, hy - 2.5, hexc(lens[0]), top=True)
        cv.px(hx + 3.5, hy - 2.5, hexc(lens[1]), top=True)
    # grin
    cv.line(hx + 1.5, hy + 3, hx + 4.5, hy + 3.5, hexc(S('mouth', '#10200c')))
    cv.px(hx + 3, hy + 3, hexc('#fff7e2'), top=True)
    bomber_headgear(cv, hx, hy, tx, ty, p, head)
    # front arm + held bomb
    shf = (tx + 2, ty - 4)
    ef = limb(*shf, 4.5, p.armF)
    hf = limb(*ef, 4.5, p.armF + p.elb)
    cv.capsule(*shf, *ef, 1.7, 1.5, 'goblin', z=6, grp=9)
    cv.capsule(*ef, *hf, 1.5, 1.4, 'goblin', z=6.05, grp=9)
    if p.hold:
        bx, by = hf[0] + 0.5, hf[1] - 2.5
        cv.ellipse(bx, by, 3.2, 3.2, 'bomb', z=6.2, grp=10, bias=0.05)
        cv.px(bx - 1, by - 1.5, hexc('#6c6c88'), top=True)
        cv.line(bx + 1, by - 3, bx + 2.5, by - 5, hexc('#be8d5c'), top=True)
        if p.fuse:
            cv.px(bx + 3, by - 6, hexc('#fff3c0'), top=True)
            cv.px(bx + 2, by - 6.5, hexc('#ffc04a'), top=True)
            cv.px(bx + 4, by - 6, hexc('#ff7a1a'), top=True)
            cv.px(bx + 3, by - 7.2, hexc('#ff7a1a'), top=True)
    cv.ellipse(hf[0], hf[1], 1.7, 1.7, 'goblin', z=6.3, grp=9, bias=0.05)
    return cv.render(polish=True)


def bomber_headgear(cv, hx, hy, tx, ty, p, head):
    if head == 'hood':
        # an acolyte of the sanctum under a deep white hood
        pts = [(hx - 7.5, hy + 5), (hx - 7.5, hy - 3), (hx - 4, hy - 7.5), (hx + 2, hy - 7.8), (hx + 6.2, hy - 4.5), (hx + 6.4, hy - 3),
               (hx + 1.5, hy - 3.6), (hx - 1, hy + 0), (hx - 2.5, hy + 5)]
        cv.poly(pts, 'leather', z=5.6, grp=8, bevel=1, flat=0.15, vgrad=-0.3)
        cv.capsule(hx - 3, hy - 7, hx + 5.5, hy - 4.6, 0.6, 0.6, 'iron', z=5.65, grp=8, bias=0.2)
    elif head == 'tinker':
        # a wind-up key turning in the back
        kx, ky = tx - 11, ty - 9
        cv.capsule(tx - 8, ty - 6, kx, ky, 0.9, 0.9, 'iron', z=1.45, grp=2)
        turn = abs(math.sin(p.phase + p.bob * 2))
        cv.ellipse(kx - 1.2, ky - 1.5 - 1.5 * turn, 1.8, 0.8 + 1.2 * turn, 'iron', z=1.5, grp=2, bias=0.15)
        cv.ellipse(kx - 1.2, ky + 1.5 + 1.5 * turn, 1.8, 0.8 + 1.2 * turn, 'iron', z=1.5, grp=2, bias=0.15)
        cv.px(hx - 1, hy + 2, hexc('#f6d48a'), top=True)
    elif head == 'scarf':
        cv.capsule(hx + 0.5, hy + 2.6, hx + 7.0, hy + 2.2, 2.0, 1.8, 'plume', z=5.45, grp=7, bias=0.1)
        cv.capsule(hx - 1, hy + 2.6, hx - 6, hy + 5 + p.bob * 0.6, 1.3, 0.8, 'plume', z=4.9, grp=6)
        cv.capsule(hx - 4.5, hy - 3.6, hx + 4.5, hy - 4.4, 1.0, 1.0, 'leather', z=5.35, grp=7)
    elif head == 'mushroom':
        # a mushroom folk: a wide cap with glowing spots instead of ears
        cv.ellipse(hx - 0.5, hy - 4.6, 8.2, 3.8, 'cap', z=5.6, grp=8, bias=0.1, flat=0.1)
        cv.line(hx - 7, hy - 1.0, hx + 6, hy - 1.0, hexc(S('gill', '#d8c8e8')))
        for (dx, dy) in ((-4, -5), (0, -6.5), (3.5, -4.5), (-6.5, -2.5)):
            cv.px(hx + dx, hy + dy, hexc('#a8f0ff'), top=True)
            cv.px(hx + dx + 1, hy + dy, hexc('#5ae8ff'), top=True)
    elif head == 'flame':
        f = p.bob * 0.7 + p.ear * 0.3
        cv.poly([(hx - 5, hy - 2), (hx - 8, hy - 11 - f), (hx - 2, hy - 5)], 'glow_o', z=4.85, grp=6, bevel=0, flat=0.5)
        cv.poly([(hx - 3, hy - 4), (hx - 1, hy - 13 + f), (hx + 2, hy - 4.5)], 'glow_o', z=5.5, grp=8, bevel=0, flat=0.7)
        cv.poly([(hx - 1.5, hy - 4.5), (hx - 0.5, hy - 9 + f), (hx + 1, hy - 4.5)], 'glow_y', z=5.55, grp=8, bevel=0, flat=1.0)
        cv.capsule(hx + 2.5, hy - 4, hx + 4, hy - 7, 0.8, 0.4, 'bone', z=5.5, grp=8)


def bomber_frames():
    out = {'idle': [], 'walk': [], 'windup': [], 'attack': [], 'recover': []}
    for i in range(4):
        ph = i / 4 * TAU
        out['idle'].append(bomber(P(bob=-0.4 - 0.5 * math.sin(ph), armF=0.3, elb=-1.2, armB=-0.2, hold=1, ear=0.8 * math.sin(ph))))
    for i in range(4):
        ph = i / 4 * TAU
        out['walk'].append(bomber(P(phase=ph, stride=2.5, bob=-1.0 * abs(math.sin(ph)), lean=0.1, armF=0.3, elb=-1.2, armB=0.5 * math.sin(ph), hold=1, ear=1.5)))
    for i in range(2):
        out['windup'].append(bomber(P(bob=-1, lean=-0.15, armF=-2.6, elb=-0.3, armB=0.6, hold=1, fuse=1, ear=-1 - i, headdy=-0.5)))
    for i in range(2):
        out['attack'].append(bomber(P(bob=0, lean=0.25, armF=1.4 - i * 0.3, elb=0.2, armB=-0.8, hold=0, ear=2)))
    for i in range(2):
        out['recover'].append(bomber(P(bob=0.5, lean=0.0, armF=-2.2, elb=-1.8, armB=0.1, hold=0, ear=2.5, headdy=1)))
    return out


# ------------------------------------------------------------------ Flyer (bat imp)
def flyer(p):
    W, H, gy, cx = 60, 40, 30, 30
    cv = Canvas(W, H)
    by = gy - 10 + p.bob
    bx = cx + p.dx
    tilt = p.tilt
    flap = p.flap  # -1 up .. 1 down
    up = -flap
    wings = S('wings', 'membrane')
    for side, z in ((-1, 1), (1, 5)):
        sp = p.span
        sx, sy = bx + side * 3, by - 2
        wrist = (bx + side * 8 * sp, by - 6 - 5 * up)
        tip = (bx + side * 15 * sp, by - 3 - 6 * up)
        s1 = (bx + side * 12.5 * sp, by + 2.5 - up * 2.5)
        f2 = (bx + side * 10 * sp, by + 0.5 - up * 3)
        s2 = (bx + side * 7.5 * sp, by + 4.5 - up * 1.5)
        f3 = (bx + side * 5.5 * sp, by + 2.5 - up * 1.5)
        body = (bx + side * 3, by + 4)
        flat = 0.05 if side > 0 else -0.25
        bone = hexc(S('bone_f', '#9a3a86') if side > 0 else S('bone_b', '#77276c'))
        if wings == 'membrane':
            pts = [(sx, sy), wrist, tip, s1, f2, s2, f3, body]
            cv.poly(pts, 'wing', z=z, grp=10 + side, bevel=1, flat=flat, vgrad=-0.35)
            cv.line(sx, sy, wrist[0], wrist[1], bone)
            cv.line(wrist[0], wrist[1], tip[0], tip[1], bone)
            cv.line(wrist[0], wrist[1], f2[0], f2[1], bone)
            cv.line(wrist[0], wrist[1], f3[0], f3[1], bone)
        elif wings in ('feather', 'flame'):
            # long flight feathers: a serrated trailing edge, one tip per feather
            pts = [(sx, sy), wrist, tip]
            n = 5
            tips = []
            for j in range(1, n + 1):
                f = j / (n + 0.5)
                base = (tip[0] + (body[0] - tip[0]) * f, tip[1] + (body[1] - tip[1]) * f)
                drop = (3.6 if wings == 'feather' else 4.2) * (1 - f * 0.5) - up * 1.2
                if wings == 'flame':
                    drop += (p.bob + j) % 2 * 1.4
                ft = (base[0] + side * 0.8, base[1] + drop)
                notch = (tip[0] + (body[0] - tip[0]) * (f + 0.09), tip[1] + (body[1] - tip[1]) * (f + 0.09) + 0.6)
                pts += [ft, notch]
                tips.append(ft)
            pts.append(body)
            rname = 'glow_o' if wings == 'flame' else 'wing'
            cv.poly(pts, rname, z=z, grp=10 + side, bevel=1, flat=flat + (0.4 if wings == 'flame' else 0.0), vgrad=-0.35)
            cv.line(sx, sy, wrist[0], wrist[1], bone)
            cv.line(wrist[0], wrist[1], tip[0], tip[1], bone)
            for ft in tips[::2]:
                cv.line(wrist[0], wrist[1], ft[0], ft[1] - 1, bone)
        elif wings == 'mech':
            # riveted brass plates with straight edges
            pts = [(sx, sy), wrist, tip, (tip[0] - side * 2.5, tip[1] + 3.5), (wrist[0] - side * 0.5, wrist[1] + 7.5 + up), body]
            cv.poly(pts, 'wing', z=z, grp=10 + side, bevel=1, flat=flat + 0.15, vgrad=-0.25, edge=0.45)
            cv.line(sx, sy, tip[0], tip[1], bone)
            cv.line(wrist[0], wrist[1], wrist[0] - side * 0.5, wrist[1] + 7 + up, bone)
            for t in (0.3, 0.6, 0.85):
                cv.px(sx + (tip[0] - sx) * t, sy + (tip[1] - sy) * t + 1.5, hexc('#f6d48a'), top=True)
        elif wings == 'moth':
            # soft rounded wings with a glowing eye spot on each
            uc = (bx + side * 8.5 * sp, by - 3.5 - up * 3.5)
            lc = (bx + side * 5.5 * sp, by + 3.5 - up * 1.5)
            cv.ellipse(*lc, 4.6 * sp, 3.4, 'wing', z=z - 0.05, grp=10 + side, rot=side * (0.5 + up * 0.2), bias=flat)
            cv.ellipse(*uc, 7.2 * sp, 4.8, 'wing', z=z, grp=10 + side, rot=side * (-0.35 - up * 0.25), bias=flat)
            cv.ellipse(uc[0] + side * 1.5, uc[1], 2.0, 1.8, 'dark', z=z + 0.02, grp=10 + side, flat=0.6)
            cv.ellipse(uc[0] + side * 1.5, uc[1], 1.2, 1.1, 'glow_c', z=z + 0.03, grp=10 + side, flat=1.0, bias=0.5, ao=False)
            cv.line(bx + side * 3, by - 1, uc[0] + side * 6, uc[1] - 2, bone)
    # body
    cv.ellipse(bx, by, 6.0, 6.5, S('body', 'imp'), z=3, grp=3, rot=tilt, bias=0.05)

    head = S('head', 'imp')
    ex = bx + 2.5
    ey = by - 1.5
    if head == 'imp':
        # ears
        cv.poly([(bx - 3, by - 4), (bx - 5 - p.ear, by - 11), (bx - 0.5, by - 5.5)], 'imp', z=2.9, grp=2, bevel=1, flat=-0.1)
        cv.poly([(bx + 1, by - 5.5), (bx + 4 + p.ear, by - 12), (bx + 4, by - 4)], 'imp', z=3.2, grp=4, bevel=1, flat=0.1)
    if head == 'halo':
        cv.ellipse(bx + 1, by - 13 + p.bob * 0.3, 4.6, 1.3, 'glow_y', z=3.4, grp=5, flat=1.0, bias=0.4, ao=False)
        cv.erase_ellipse(bx + 1, by - 13 + p.bob * 0.3, 3.0, 0.5)
    elif head == 'lens':
        # one big glass eye and a pair of antenna rods
        cv.capsule(bx - 2, by - 5, bx - 4, by - 11, 0.5, 0.5, 'iron', z=2.9, grp=2)
        cv.capsule(bx + 2, by - 5, bx + 4, by - 11, 0.5, 0.5, 'iron', z=3.2, grp=4)
        cv.px(bx - 4, by - 12, hexc('#5ae8ff'), top=True)
        cv.px(bx + 4, by - 12, hexc('#5ae8ff'), top=True)
        cv.ellipse(ex, ey, 3.2, 3.0, 'iron', z=3.3, grp=5, bias=0.2)
        cv.ellipse(ex, ey, 2.0, 1.8 if not p.dizzy else 0.6, 'glow_c', z=3.35, grp=5, flat=1.0, bias=0.4, ao=False)
        cv.px(ex + 0.5, ey - 1, hexc('#ffffff'), top=True)
    elif head == 'vulture':
        # a bare red head on a long neck, a hooked beak and a ruff of feathers
        nx, ny = bx + 7.5, by - 6.5 + p.ear * 0.4
        cv.ellipse(bx + 2.5, by - 4, 4.6, 3.0, 'ruff', z=5.4, grp=6, bias=0.1)
        cv.capsule(bx + 3, by - 4, nx, ny, 1.4, 1.2, 'imp', z=5.5, grp=7)
        cv.ellipse(nx + 0.5, ny, 2.6, 2.3, 'imp', z=5.6, grp=7, bias=0.15)
        cv.poly([(nx + 2.5, ny - 1), (nx + 6, ny - 0.5), (nx + 6, ny + 2), (nx + 4.5, ny + 1.2), (nx + 2.5, ny + 1)], 'bone', z=5.7, grp=7, bevel=1, flat=0.2)
        if p.dizzy:
            cv.line(nx, ny - 1.5, nx + 1.5, ny, hexc('#fff7e2'), top=True)
        else:
            cv.px(nx + 1, ny - 0.8, hexc('#fff3c0'), top=True)
    elif head == 'moth':
        for side in (-1, 1):
            cv.line(bx + side * 1.5, by - 5, bx + side * 4, by - 11 - p.ear * 0.5, hexc(S('antenna', '#d8c8a8')))
            cv.px(bx + side * 4 + side, by - 12 - p.ear * 0.5, hexc('#a8f0ff'), top=True)
        for exx in (ex - 2.5, ex + 0.5):
            cv.px(exx, ey, hexc('#0d0816'), top=True)
            cv.px(exx + 1, ey, hexc('#0d0816'), top=True)
            cv.px(exx, ey - 1, hexc('#a8f0ff'), top=True)
        # fuzz
        for (dx, dy) in ((-4, -3), (-5, 1), (4, 2), (-2, 5)):
            cv.px(bx + dx, by + dy, hexc(S('fuzz', '#f4ead0')), top=True)
    elif head == 'wisp':
        f = p.bob * 0.8
        cv.poly([(bx - 4, by - 3), (bx - 6, by - 12 - f), (bx - 1, by - 5)], 'glow_o', z=2.9, grp=2, bevel=0, flat=0.5)
        cv.poly([(bx - 1.5, by - 5), (bx + 1, by - 14 + f), (bx + 3.5, by - 5)], 'glow_o', z=3.2, grp=4, bevel=0, flat=0.7)
        cv.poly([(bx - 0.5, by - 5), (bx + 0.8, by - 10 + f), (bx + 2, by - 5)], 'glow_y', z=3.25, grp=4, bevel=0, flat=1.0)
    if head in ('imp', 'halo', 'wisp'):
        # eyes
        eye = S('eye', ('#ffffff', '#ffc2f2', '#ff5ad7'))
        if p.dizzy:
            cv.line(ex - 1, ey - 1, ex + 1, ey + 1, hexc(eye[1]), top=True)
            cv.line(ex - 1, ey + 1, ex + 1, ey - 1, hexc(eye[1]), top=True)
        else:
            for exx in (ex - 2.5, ex + 0.5):
                cv.px(exx, ey, hexc(eye[0]), top=True)
                cv.px(exx + 1, ey, hexc(eye[1]), top=True)
                cv.px(exx, ey + 1, hexc(eye[2]), top=True)
    if head == 'imp':
        # mouth + fangs
        cv.line(ex - 2, ey + 3, ex + 2, ey + 3, hexc('#2a0828'))
        cv.px(ex - 1, ey + 4, hexc('#fff7e2'), top=True)
        cv.px(ex + 1, ey + 4, hexc('#fff7e2'), top=True)
    elif head == 'halo':
        cv.line(ex - 1, ey + 3, ex + 1, ey + 3, hexc(S('mouth', '#5a3a10')))
    # little feet / tail
    cv.capsule(bx - 3, by + 4, bx - 7, by + 7 + p.tail, 1.0, 0.6, 'imp', z=2.5, grp=2)
    cv.capsule(bx, by + 5.5, bx + 0.5, by + 8, 0.9, 0.9, S('feet', 'imp'), z=3.3, grp=3)
    cv.capsule(bx + 3, by + 5, bx + 3.5, by + 7.5, 0.9, 0.9, S('feet', 'imp'), z=3.3, grp=3)
    return cv.render(polish=True)


def flyer_frames():
    out = {'idle': [], 'walk': [], 'windup': [], 'attack': [], 'recover': []}
    flaps = [-1.0, -0.2, 0.9, 0.2]
    for i in range(4):
        out['idle'].append(flyer(P(flap=flaps[i], span=1.0, bob=[-1, 0, 1, 0][i], ear=0.5 * math.sin(i * 1.6), tail=[0, 1, 1, 0][i])))
    out['walk'] = list(out['idle'])
    for i in range(2):
        out['windup'].append(flyer(P(flap=-1.25, span=1.1, bob=-2 - i, tilt=0.3, ear=-1, tail=-1)))
    for i in range(2):
        out['attack'].append(flyer(P(flap=0.6, span=0.65, bob=1, tilt=0.6, dx=2, ear=2, tail=2)))
    for i in range(2):
        out['recover'].append(flyer(P(flap=1.0, span=0.85, bob=3 + i, tilt=-0.2, ear=1.5, dizzy=1, tail=1)))
    return out


# ------------------------------------------------------------------ Dummy
def dummy(p):
    W, H, gy, cx = 48, 64, 61, 24
    cv = Canvas(W, H)
    sway = p.sway
    cv.rect(cx - 7, gy - 3, cx + 7, gy, 'wood', z=0.5, grp=1, bevel=1)
    cv.rect(cx - 1.6, gy - 40, cx + 1.6, gy - 2, 'wood', z=1, grp=1, bevel=1)
    top = gy - 54
    # crossbar arms
    ax, ay = cx + sway * 2, gy - 38
    cv.capsule(ax - 13, ay + sway, ax + 13, ay - sway, 1.5, 1.5, 'wood', z=1.5, grp=2)
    for e in (-13, 13):
        cv.ellipse(ax + e, ay + (sway if e < 0 else -sway) + 1, 2.2, 2.6, 'straw', z=1.6, grp=2)
    # sack body
    bx = cx + sway * 3
    cv.ellipse(bx, gy - 30, 9.5, 12.0, 'burlap', z=3, grp=3, bias=0.05, rot=sway * 0.1)
    cv.capsule(bx - 9, gy - 21, bx + 9, gy - 21, 1.2, 1.2, 'leather', z=3.2, grp=3)
    # target on chest
    cv.ellipse(bx + 1, gy - 31, 5.0, 5.0, 'plume', z=3.3, grp=4, flat=0.6)
    cv.ellipse(bx + 1, gy - 31, 3.2, 3.2, 'bone', z=3.4, grp=4, flat=0.6)
    cv.ellipse(bx + 1, gy - 31, 1.4, 1.4, 'plume', z=3.5, grp=4, flat=0.6)
    # head sack
    hx, hy = cx + sway * 4, top + 6
    cv.ellipse(hx, hy, 7.0, 6.5, 'burlap', z=4, grp=5, bias=0.1)
    cv.capsule(hx - 5, hy + 5, hx + 5, hy + 5, 1.0, 1.0, 'straw', z=4.1, grp=5)
    for k in range(4):
        cv.px(hx - 4 + k * 2.6, hy + 7.2, hexc('#e6c466'), top=True)
    # stitched face
    cv.line(hx + 1, hy - 2, hx + 3, hy, hexc('#2e2016'))
    cv.line(hx + 1, hy, hx + 3, hy - 2, hexc('#2e2016'))
    cv.line(hx + 4.5, hy - 2, hx + 6, hy, hexc('#2e2016'))
    cv.line(hx + 4.5, hy, hx + 6, hy - 2, hexc('#2e2016'))
    cv.line(hx + 1, hy + 2.5, hx + 6, hy + 2.5, hexc('#2e2016'))
    # straw tuft on top
    for k in range(5):
        cv.line(hx - 3 + k * 1.5, hy - 6, hx - 4 + k * 2, hy - 9 - (k % 2), hexc('#e6c466'))
    return cv.render(polish=True)


def dummy_frames():
    out = {'idle': [dummy(P(sway=0)), dummy(P(sway=0.3)), dummy(P(sway=0)), dummy(P(sway=-0.3))]}
    return out


ALL = {
    'Brute': (brute_frames, (28, 45)),
    'Shooter': (shooter_frames, (23, 41)),
    'Shield': (shield_frames, (27, 53)),
    'Bomber': (bomber_frames, (26, 45)),
    'Flyer': (flyer_frames, (30, 30)),
    'Dummy': (dummy_frames, (24, 61)),
}

if __name__ == '__main__':
    import sys
    names = sys.argv[1:] or list(ALL)
    for n in names:
        fr = ALL[n][0]()
        allf = []
        for k in ('idle', 'walk', 'windup', 'attack', 'recover'):
            allf += fr.get(k, [])
        preview(allf, scale=5, cols=7, path='prev_%s.png' % n)
        print(n, len(allf))
