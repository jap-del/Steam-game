"""Bosses of stages 4-6: dusk hunter, sun giant, hungry shadow, endless night, first sun child, light self.

The first four are drawn here. The first sun child and the light self are the player's own drawing in other
colours (they are children with the same body), with the enemy clips picked out of the player's clips.
"""
import math
from px import Canvas, ramp, limb, preview, hexc, recolor, RAMPS
from hum import TAU
import enemies  # noqa: F401  (shared ramps)
import bosses  # noqa: F401  (shared ramps)
import player
from enemies import P

ramp('dusk', ['#1c0a10', '#341018', '#561a1e', '#7c2a22', '#a8432a', '#d26a36', '#f39a52'])
ramp('duskhood', ['#140a12', '#24121e', '#38192a', '#4e2436', '#683244'])
ramp('glow_dusk', ['#ff6a2a', '#ffb070', '#fff0d8'], emissive=True)
ramp('canyon', ['#1c0c0a', '#331612', '#4e241c', '#6e3626', '#924c34', '#b86a48', '#d99068'])
ramp('sunball', ['#ff5a14', '#ff9a2e', '#ffd46a', '#fff6d0'], emissive=True)
ramp('hunger', ['#05030a', '#0c0716', '#160d26', '#221438', '#301c4c', '#432866'])
ramp('glow_hunger', ['#a050ff', '#d8a8ff', '#ffffff'], emissive=True)
ramp('night', ['#04050e', '#090c1c', '#10162e', '#1a2244', '#263260', '#36467e'])
ramp('starlight', ['#7d9cff', '#cfdcff', '#ffffff'], emissive=True)


# ---------------------------------------------------------------- 4-3 Dusk hunter
def duskhunter(p):
    W, H, gy, cx = 100, 84, 80, 46
    cv = Canvas(W, H)
    lean = p.lean
    hip_y = gy - 30 + p.bob + p.crouch
    # long cloak tail streaming behind
    tx = cx + lean * 14
    ty = hip_y - 15
    wave = p.wind
    tail = [(tx - 4, ty - 10), (tx - 14, ty + 2 + wave), (tx - 22, ty + 14 - wave), (tx - 30, ty + 24 + wave * 0.5)]
    cv.ribbon(tail, [14, 13, 11, 6], 'dusk', z=0.5, grp=1, bias=-0.15)
    # legs
    for side, z in ((-1, 1), (1, 4)):
        s = math.sin(p.phase + (0 if side > 0 else math.pi))
        la = p.stride * s + (p.legF if side > 0 else p.legB)
        bend = p.bend + max(0.0, -math.cos(p.phase + (0 if side > 0 else math.pi))) * p.stride * 0.9
        hx = cx + side * 3
        k = limb(hx, hip_y, 14, la)
        f = limb(*k, 14, la - bend)
        bias = -0.2 if side < 0 else 0
        cv.capsule(hx, hip_y, *k, 3.2, 2.8, 'leather', z=z, grp=20 + side, bias=bias)
        cv.capsule(*k, *f, 2.8, 2.6, 'leather', z=z + 0.04, grp=20 + side, bias=bias)
        cv.ellipse(f[0] + 2.2, f[1] - 1.6, 4, 2.2, 'duskhood', z=z + 0.1, grp=20 + side, bias=bias)
    # back arm (draws the string)
    shb = (tx - 6, ty - 10)
    eb = limb(*shb, 10, p.armB)
    hb = limb(*eb, 9, p.armB + p.elbB)
    cv.capsule(*shb, *eb, 2.8, 2.5, 'duskhood', z=1.5, grp=2, bias=-0.25)
    cv.capsule(*eb, *hb, 2.5, 2.3, 'duskhood', z=1.6, grp=2, bias=-0.25)
    # torso: wrapped coat with a sash
    cv.poly([(tx - 8, ty - 13), (tx + 8, ty - 13), (tx + 9, hip_y + 5), (tx - 9, hip_y + 5)], 'dusk', z=3, grp=3, bevel=2, flat=0.2, vgrad=-0.35)
    cv.poly([(tx - 9, ty + 1), (tx + 9, ty - 3), (tx + 9, ty + 1), (tx - 9, ty + 5)], 'duskhood', z=3.1, grp=3, bevel=1)
    # quiver
    cv.capsule(tx - 7, ty - 14, tx - 11, ty + 2, 2.6, 2.6, 'leather', z=2.5, grp=4)
    for k in range(3):
        cv.px(tx - 7 + k, ty - 17 - k, hexc('#f39a52'), top=True)
    # head: deep hood with a sun-mask
    hx, hy = tx + 2 + lean * 6, ty - 20 + p.headdy
    cv.ellipse(hx - 1, hy - 1, 7.5, 7.5, 'duskhood', z=5, grp=6, bias=0.05)
    cv.poly([(hx - 7, hy - 4), (hx - 14, hy - 9 - p.wind * 0.3), (hx - 6, hy - 7)], 'duskhood', z=4.9, grp=6, bevel=1)
    cv.ellipse(hx + 2.5, hy + 0.5, 4.5, 5, 'dark', z=5.1, grp=7, flat=1, ao=False)
    eye = '#fff0d8' if p.glow > 0.5 else '#ffb070'
    cv.px(hx + 3, hy, hexc(eye), top=True)
    cv.px(hx + 5, hy, hexc('#ff6a2a'), top=True)
    # front arm holding the long bow
    shf = (tx + 6, ty - 10)
    ef = limb(*shf, 10, p.armF)
    hf = limb(*ef, 9, p.armF + p.elbF)
    cv.capsule(*shf, *ef, 2.8, 2.5, 'duskhood', z=6, grp=10)
    cv.capsule(*ef, *hf, 2.5, 2.3, 'duskhood', z=6.06, grp=10)
    # bow: an arc through the hand, perpendicular to the aim
    aim = p.aim
    ax, ay = math.cos(aim), math.sin(aim)
    nx, ny = -ay, ax
    R = 17
    bend_back = 5 + p.draw * 4
    top = (hf[0] + nx * R - ax * bend_back, hf[1] + ny * R - ay * bend_back)
    bot = (hf[0] - nx * R - ax * bend_back, hf[1] - ny * R - ay * bend_back)
    pts = []
    for k in range(9):
        t = k / 8
        s = (t - 0.5) * 2
        bx = hf[0] + nx * R * s - ax * bend_back * s * s
        by = hf[1] + ny * R * s - ay * bend_back * s * s
        pts.append((bx, by))
    for a, b in zip(pts, pts[1:]):
        cv.capsule(a[0], a[1], b[0], b[1], 1.4, 1.4, 'wood', z=6.2, grp=11)
    # string pulled back toward the drawing hand
    pull = (hf[0] - ax * (bend_back + p.draw * 12), hf[1] - ay * (bend_back + p.draw * 12))
    cv.line(top[0], top[1], pull[0], pull[1], hexc('#ffd6b0'))
    cv.line(pull[0], pull[1], bot[0], bot[1], hexc('#ffd6b0'))
    if p.draw > 0.2:
        tip = (hf[0] + ax * 8, hf[1] + ay * 8)
        cv.capsule(pull[0], pull[1], tip[0], tip[1], 0.7, 0.7, 'wood', z=6.3, grp=12)
        cv.ellipse(tip[0], tip[1], 1.6, 1.6, 'glow_dusk', z=6.35, grp=12, flat=1, bias=0.3 + p.glow * 0.6)
    cv.ellipse(hf[0], hf[1], 2.4, 2.4, 'duskhood', z=6.4, grp=11)
    return cv.render(polish=True)


def duskhunter_frames():
    out = {k: [] for k in ('idle', 'walk', 'windup', 'attack', 'recover')}
    for i in range(4):
        ph = i / 4 * TAU
        out['idle'].append(duskhunter(P(bob=-0.6 - 0.6 * math.sin(ph), legF=0.15, legB=-0.15, bend=0.2, armF=-0.9, elbF=-0.5, armB=0.2, elbB=0.6, aim=0.9, draw=0, glow=0.3, wind=2 * math.sin(ph))))
    for i in range(4):
        ph = i / 4 * TAU
        out['walk'].append(duskhunter(P(phase=ph, stride=0.6, bob=-1.2 * abs(math.cos(ph)), lean=0.1, bend=0.3, armF=-0.8, elbF=-0.5, armB=0.4 * math.sin(ph), elbB=0.5, aim=1.0, glow=0.3, wind=3 * math.sin(ph))))
    for i in range(2):
        out['windup'].append(duskhunter(P(bob=-0.5, crouch=2, lean=-0.1, legF=0.45, legB=-0.45, bend=0.5, armF=-1.55, elbF=0.0, armB=-1.2, elbB=-0.4 - i * 0.3, aim=-0.1, draw=0.6 + i * 0.4, glow=0.6 + 0.4 * i, wind=2)))
    for i in range(2):
        out['attack'].append(duskhunter(P(bob=0, crouch=1, lean=0.2, legF=0.6, legB=-0.6, bend=0.3, armF=-1.6, elbF=0.0, armB=0.4 + i * 0.4, elbB=0.6, aim=-0.05, draw=0, glow=1.0, wind=-2 + i * 3)))
    for i in range(2):
        out['recover'].append(duskhunter(P(bob=1 + i, crouch=4, lean=0.25, legF=0.3, legB=-0.3, bend=0.6, armF=-0.2, elbF=0.2, armB=0.1, elbB=0.2, aim=1.4, glow=0.0, wind=0, headdy=3)))
    return out


# ---------------------------------------------------------------- 4-6 Giant holding the sun
def sungiant(p):
    W, H, gy, cx = 150, 136, 132, 70
    cv = Canvas(W, H)
    lean = p.lean
    hip_y = gy - 34 + p.bob
    tx = cx + lean * 16
    ty = hip_y - 26
    # the sun on its shoulders, behind everything
    sx, sy = tx - 12 + p.sunx, ty - 32 + p.suny
    sr = 22 + p.glow * 3
    cv.ellipse(sx, sy, sr, sr, 'sunball', z=0.2, grp=1, flat=0.6, bias=0.2 + p.glow * 0.5)
    cv.ellipse(sx + 4, sy - 5, sr * 0.45, sr * 0.45, 'sunball', z=0.25, grp=1, flat=1, bias=1.0)
    # legs: thick stone columns
    for side, z in ((-1, 1), (1, 4)):
        s = math.sin(p.phase + (0 if side > 0 else math.pi))
        fx = cx + side * 13 + s * p.stride
        fy = gy - max(0.0, math.cos(p.phase + (0 if side > 0 else math.pi))) * 3.0
        hx = cx + side * 10
        b = -0.2 if side < 0 else 0.0
        cv.poly([(hx - 9, hip_y), (hx + 9, hip_y), (fx + 9, fy - 7), (fx - 9, fy - 7)], 'canyon', z=z, grp=20 + side, bevel=2, bias=b, vgrad=-0.2)
        cv.rect(fx - 11, fy - 8, fx + 12, fy, 'canyon', z=z + 0.1, grp=20 + side, bevel=2, bias=b - 0.1)
    # back arm reaching up to the sun
    shb = (tx - 20, ty - 14)
    eb = limb(*shb, 18, p.armB)
    hb = limb(*eb, 17, p.armB + p.elbB)
    cv.capsule(*shb, *eb, 8, 7, 'canyon', z=1.5, grp=2, bias=-0.25)
    cv.capsule(*eb, *hb, 7, 8, 'canyon', z=1.6, grp=2, bias=-0.25)
    cv.ellipse(hb[0], hb[1], 8.5, 8, 'canyon', z=1.7, grp=2, bias=-0.15)
    # torso: hunched rock mass with glowing cracks
    cv.poly([(tx - 26, ty - 16), (tx + 18, ty - 20), (tx + 22, hip_y + 4), (tx - 22, hip_y + 6)], 'canyon', z=3, grp=3, bevel=3, flat=0.2, vgrad=-0.4)
    cv.ellipse(tx - 6, ty - 14, 22, 10, 'canyon', z=3.05, grp=3, bias=0.15)
    crack = [(tx - 12, ty - 6), (tx - 6, ty + 2), (tx - 9, ty + 10), (tx - 2, ty + 18)]
    for a, b in zip(crack, crack[1:]):
        cv.capsule(a[0], a[1], b[0], b[1], 0.9 + p.glow * 0.4, 0.9 + p.glow * 0.4, 'sunball', z=3.2, grp=4)
    crack2 = [(tx + 8, ty - 10), (tx + 4, ty - 2), (tx + 10, ty + 6)]
    for a, b in zip(crack2, crack2[1:]):
        cv.capsule(a[0], a[1], b[0], b[1], 0.8, 0.8, 'sunball', z=3.2, grp=4)
    # head: heavy brow, sunk forward between the shoulders under the weight of the sun
    hx, hy = tx + 6 + lean * 6, ty - 22 + p.headdy
    cv.ellipse(hx, hy, 9, 8.5, 'canyon', z=6.5, grp=6, bias=0.12)
    cv.poly([(hx - 6, hy - 5), (hx + 10, hy - 4), (hx + 9, hy - 1), (hx - 5, hy - 2)], 'canyon', z=6.55, grp=6, bevel=1, bias=0.25)
    cv.rect(hx, hy - 1, hx + 9, hy + 2, 'dark', z=6.6, grp=7, bevel=0)
    eye = '#fff6d0' if p.glow > 0.5 else '#ffd46a'
    cv.px(hx + 3, hy, hexc(eye), top=True)
    cv.px(hx + 7, hy, hexc(eye), top=True)
    cv.rect(hx - 2, hy + 4, hx + 7, hy + 6, 'canyon', z=6.58, grp=6, bevel=0, bias=-0.2)
    # front arm: huge fist
    shf = (tx + 16, ty - 14)
    ef = limb(*shf, 18, p.armF)
    hf = limb(*ef, 17, p.armF + p.elbF)
    cv.capsule(*shf, *ef, 8, 7, 'canyon', z=6, grp=10)
    cv.capsule(*ef, *hf, 7, 8.5, 'canyon', z=6.06, grp=10)
    cv.ellipse(hf[0], hf[1], 10, 9, 'canyon', z=6.2, grp=10, bias=0.05)
    for k in range(3):
        cv.px(hf[0] - 4 + k * 4, hf[1] - 3, hexc('#d99068'), top=True)
    if p.dust:
        for k in range(5):
            dx = (k - 2) * 9
            cv.ellipse(hf[0] + dx, gy - 3 - abs(dx) * 0.05, 4, 3, 'canyon', z=8, grp=30 + k, bias=0.3)
    return cv.render(polish=True)


def sungiant_frames():
    out = {k: [] for k in ('idle', 'walk', 'windup', 'attack', 'recover')}
    for i in range(4):
        ph = i / 4 * TAU
        out['idle'].append(sungiant(P(bob=-1 - math.sin(ph), armF=0.3, elbF=0.1, armB=-2.4, elbB=-0.6, glow=0.4 + 0.2 * math.sin(ph), suny=math.sin(ph), headdy=0.5 * math.sin(ph))))
    for i in range(4):
        ph = i / 4 * TAU
        out['walk'].append(sungiant(P(phase=ph, stride=6, bob=-2 * abs(math.sin(ph)), lean=0.06, armF=-0.3 * math.sin(ph) + 0.2, elbF=0.2, armB=-2.4, elbB=-0.6, glow=0.4, suny=-1.5 * abs(math.sin(ph)))))
    for i in range(2):
        out['windup'].append(sungiant(P(bob=-3 - i, lean=-0.12, armF=-2.6, elbF=-0.4, armB=-2.7, elbB=-0.4, glow=0.8 + 0.2 * i, suny=-4 - i, sunx=2, headdy=-1)))
    for i in range(2):
        out['attack'].append(sungiant(P(bob=4, lean=0.28, armF=0.7 + 0.4 * i, elbF=0.2, armB=-2.2, elbB=-0.5, glow=1.0, suny=3, sunx=-2, dust=i, headdy=2)))
    for i in range(2):
        out['recover'].append(sungiant(P(bob=6 + i, lean=0.2, armF=0.1, elbF=0.1, armB=-1.6, elbB=-0.3, glow=0.0, suny=6, headdy=4)))
    return out


# ---------------------------------------------------------------- 5-3 Hungry shadow
def hungryshadow(p):
    W, H, gy, cx = 116, 76, 72, 54
    cv = Canvas(W, H)
    by = gy - 24 + p.bob
    bx = cx + p.lean * 10
    # tendril legs
    for k in range(6):
        side = -1 if k < 3 else 1
        j = k % 3
        a = side * (0.5 + 0.35 * j) + math.sin(p.phase + k * 1.3) * p.stride * 0.15
        root = (bx + side * (6 + j * 7), by + 10)
        knee = (root[0] + math.sin(a) * 12, root[1] + 6 - abs(math.sin(p.phase + k)) * 2)
        foot = (knee[0] + side * 4, gy - 1)
        z = 1 + j * 0.1 if side < 0 else 4 + j * 0.1
        cv.capsule(*root, *knee, 3.2, 2.4, 'hunger', z=z, grp=20 + k, bias=-0.1)
        cv.capsule(*knee, *foot, 2.4, 1.4, 'hunger', z=z + 0.05, grp=20 + k, bias=-0.1)
    # body: a heaving dark mass with a ragged top
    cv.ellipse(bx, by, 30 + p.swell, 18 + p.swell * 0.5, 'hunger', z=3, grp=3, bias=-0.05)
    for k in range(7):
        t = k / 6
        x = bx - 26 + t * 52
        h = 6 + 5 * math.sin(k * 2.1 + p.phase)
        cv.poly([(x - 4, by - 12), (x + 4, by - 12), (x + 1 + math.sin(k) * 2, by - 16 - h)], 'hunger', z=2.9, grp=3, bevel=1, bias=-0.1)
    # stolen-shadow eyes scattered over the body
    for k, (ex, ey) in enumerate(((-16, -6), (-6, -10), (8, -8), (18, -3), (-20, 3))):
        cv.ellipse(bx + ex, by + ey, 2.2, 1.6, 'glow_hunger', z=3.3, grp=5 + k, flat=1, bias=0.2 + 0.6 * p.glow)
    # the maw at the front, opening with jaw
    mx, my = bx + 20, by + 2
    jaw = 3 + p.jaw * 9
    cv.ellipse(mx, my, 11, jaw, 'dark', z=3.5, grp=8, flat=1, ao=False)
    for k in range(5):
        tx_ = mx - 8 + k * 4
        cv.poly([(tx_ - 1.5, my - jaw + 0.5), (tx_ + 1.5, my - jaw + 0.5), (tx_, my - jaw + 4)], 'bone', z=3.6, grp=9, bevel=0)
        cv.poly([(tx_ - 1.5, my + jaw - 0.5), (tx_ + 1.5, my + jaw - 0.5), (tx_, my + jaw - 4)], 'bone', z=3.6, grp=9, bevel=0)
    if p.jaw > 0.5:
        cv.ellipse(mx + 1, my, 4, jaw * 0.4, 'glow_hunger', z=3.55, grp=8, flat=1, bias=0.4)
    return cv.render(polish=True)


def hungryshadow_frames():
    out = {k: [] for k in ('idle', 'walk', 'windup', 'attack', 'recover')}
    for i in range(4):
        ph = i / 4 * TAU
        out['idle'].append(hungryshadow(P(bob=-math.sin(ph), swell=math.sin(ph), jaw=0.15 + 0.1 * math.sin(ph), glow=0.3, phase=ph * 0.5, stride=0.5)))
    for i in range(4):
        ph = i / 4 * TAU
        out['walk'].append(hungryshadow(P(phase=ph, stride=2, bob=-1.5 * abs(math.sin(ph)), lean=0.1, swell=0.5, jaw=0.2, glow=0.3)))
    for i in range(2):
        out['windup'].append(hungryshadow(P(bob=-2 - i, lean=-0.2, swell=2 + i, jaw=0.6 + 0.3 * i, glow=0.8 + 0.2 * i)))
    for i in range(2):
        out['attack'].append(hungryshadow(P(bob=1, lean=0.35, swell=-1, jaw=1.0 - 0.4 * i, glow=1.0, phase=i * 1.5, stride=2)))
    for i in range(2):
        out['recover'].append(hungryshadow(P(bob=4 + i, lean=0.1, swell=-2, jaw=0.05, glow=0.0)))
    return out


# ---------------------------------------------------------------- 5-6 Endless night
def endlessnight(p):
    W, H, gy, cx = 112, 118, 114, 52
    cv = Canvas(W, H)
    lean = p.lean
    hover = 6 + p.bob
    hem_y = gy - hover
    tx = cx + lean * 12
    ty = hem_y - 58
    # cloak: a tall falling night sky, frayed at the hem
    sway = p.sway
    cv.poly([(tx - 10, ty - 6), (tx + 10, ty - 6), (tx + 22 + sway, hem_y), (tx - 24 + sway, hem_y)], 'night', z=2, grp=3, bevel=2, flat=0.2, vgrad=-0.5)
    for k in range(7):
        x = tx - 22 + sway + k * 7
        cv.poly([(x - 3, hem_y - 1), (x + 3, hem_y - 1), (x + 0.5 + sway * 0.3, hem_y + 4 + (k % 2) * 3)], 'night', z=1.9, grp=3, bevel=0, bias=-0.2)
    # stars inside the cloak
    for k, (sx, sy) in enumerate(((-12, 14), (6, 22), (-4, 34), (12, 40), (-16, 46), (2, 50), (16, 54), (-8, 24))):
        x = tx + sx * (1 + sy / 120) + sway * sy / 60
        y = ty + sy
        lit = '#ffffff' if (k + int(p.twinkle)) % 3 == 0 else '#cfdcff'
        cv.px(x, y, hexc(lit), top=True)
    # arms hidden in long sleeves
    for side, z in ((-1, 1.5), (1, 6)):
        sh = (tx + side * 9, ty + 2)
        arm = p.armF if side > 0 else p.armB
        el = limb(*sh, 14, arm)
        hd = limb(*el, 13, arm + (p.elbF if side > 0 else p.elbB))
        cv.capsule(*sh, *el, 5, 5.5, 'night', z=z, grp=10 + side, bias=-0.2 if side < 0 else 0)
        cv.capsule(*el, *hd, 5.5, 6.5, 'night', z=z + 0.05, grp=10 + side, bias=-0.2 if side < 0 else 0)
        cv.ellipse(hd[0], hd[1] + 2, 2.2, 2.2, 'starlight', z=z + 0.1, grp=10 + side, flat=1, bias=0.2 + 0.6 * p.glow)
    # hood with an empty face and two star eyes
    hx, hy = tx + 2 + lean * 4, ty - 12 + p.headdy
    cv.ellipse(hx, hy, 10, 11, 'night', z=4, grp=6, bias=0.05)
    cv.ellipse(hx + 3, hy + 2, 6, 7, 'dark', z=4.1, grp=7, flat=1, ao=False)
    cv.px(hx + 2, hy + 1, hexc('#ffffff'), top=True)
    cv.px(hx + 6, hy + 1, hexc('#cfdcff'), top=True)
    # black crescent moon crown
    cx_, cy_ = hx - 1, hy - 15
    cv.ellipse(cx_, cy_, 8, 8, 'starlight', z=3.5, grp=8, flat=0.6, bias=-0.4 + 0.5 * p.glow)
    cv.erase_ellipse(cx_ + 4, cy_ - 2, 7, 7, zmax=3.55)
    return cv.render(polish=True)


def endlessnight_frames():
    out = {k: [] for k in ('idle', 'walk', 'windup', 'attack', 'recover')}
    for i in range(4):
        ph = i / 4 * TAU
        out['idle'].append(endlessnight(P(bob=2 * math.sin(ph), armF=0.4, elbF=-0.3, armB=-0.3, elbB=0.3, glow=0.3, sway=math.sin(ph) * 2, twinkle=i)))
    for i in range(4):
        ph = i / 4 * TAU
        out['walk'].append(endlessnight(P(bob=2 * math.sin(ph), lean=0.1, armF=0.6, elbF=-0.3, armB=0.2, elbB=0.3, glow=0.3, sway=-3 + math.sin(ph), twinkle=i)))
    for i in range(2):
        out['windup'].append(endlessnight(P(bob=4 + i, lean=-0.1, armF=-2.6, elbF=-0.3, armB=-2.4, elbB=-0.4, glow=0.8 + 0.2 * i, sway=2, twinkle=i, headdy=-1)))
    for i in range(2):
        out['attack'].append(endlessnight(P(bob=0, lean=0.2, armF=1.4, elbF=0.0, armB=1.1, elbB=0.1, glow=1.0, sway=-4, twinkle=i + 1)))
    for i in range(2):
        out['recover'].append(endlessnight(P(bob=-3 - i, lean=0.1, armF=0.1, elbF=0.1, armB=0.0, elbB=0.1, glow=0.0, sway=0, headdy=3)))
    return out


# ---------------------------------------------------------------- 6-3 / 6-6 the two children of light
def _palette(dst):
    """Player ramps -> new colours, ramp by ramp, plus the non-ramp outline colours."""
    mapping = {}
    for name, colors in dst.items():
        for a, b in zip(RAMPS[name], colors):
            mapping[a] = hexc(b)
    return mapping


FIRST_CHILD = {
    'cloak': ['#3a2a12', '#5e4620', '#8a6c34', '#b8964c', '#dcc076', '#f6e6ac'],
    'cloak_in': ['#1a1208', '#2a1e0e', '#3a2a14'],
    'pants': ['#2a1e10', '#40301a', '#5a4628', '#766038'],
    'boot': ['#2c1e10', '#46301a', '#644628', '#866038', '#a87e4c'],
    'glove': ['#3a2a14', '#5c4422', '#806034', '#a8824a'],
    'scarf': ['#6a3a08', '#9c5a10', '#d08418', '#f0ac2e', '#ffd46a', '#fff4c8'],
    'eye': ['#ffb83a', '#ffe08a', '#fffbe0'],
    'blade': ['#5a4220', '#8a6c34', '#c4a45a', '#ecd690', '#fff8dc'],
    'belt': ['#3a2410', '#5a3a1a', '#7c5426', '#a07034'],
    'buckle': ['#7a4a10', '#b87c1c', '#f0b83a', '#fff0b0'],
    'lining': ['#5a2a08', '#7c3c10', '#a0541c'],
}
FIRST_CHILD_EXTRA = {'#241d45': '#5e4620', '#342f66': '#8a6c34', '#6668ad': '#dcc076', '#7defff': '#ffe08a',
                     '#e8ffff': '#fffbe0', '#2fb7c9': '#ffb83a', '#f1f6ff': '#fff8dc'}

LIGHT_SELF = {
    'cloak': ['#8c8670', '#b2ac94', '#d2ccb4', '#e8e4d0', '#f6f3e6', '#ffffff'],
    'cloak_in': ['#ffe9b0', '#fff4d0', '#fffbe8'],
    'pants': ['#9a947c', '#b6b098', '#d0cab2', '#e6e2cc'],
    'boot': ['#9a947c', '#b6b098', '#d0cab2', '#e6e2cc', '#f6f3e6'],
    'glove': ['#a8a28a', '#c4bea6', '#ddd8c2', '#f2efe0'],
    'scarf': ['#d8a830', '#f0c444', '#ffd860', '#ffe88e', '#fff4c4', '#ffffff'],
    'eye': ['#ffe27a', '#fff6c8', '#ffffff'],
    'blade': ['#c8b678', '#e2d29a', '#f4e8c0', '#fffae6', '#ffffff'],
    'belt': ['#b0a27a', '#c8bc94', '#ddd2ae', '#efe6c8'],
    'buckle': ['#d8a830', '#f0c444', '#ffe88e', '#ffffff'],
    'lining': ['#d8c690', '#e8d8a8', '#f4ead0'],
}
LIGHT_SELF_EXTRA = {'#241d45': '#b2ac94', '#342f66': '#d2ccb4', '#6668ad': '#f6f3e6', '#7defff': '#fff6c8',
                    '#e8ffff': '#ffffff', '#2fb7c9': '#ffe27a', '#f1f6ff': '#ffffff'}


def child_frames(ramps, extra):
    mapping = _palette(ramps)
    for a, b in extra.items():
        mapping[hexc(a)] = hexc(b)
    pf = player.frames()

    def rc(frames):
        return [recolor(f, mapping) for f in frames]
    return {
        'idle': rc(pf['idle']),
        'walk': rc(pf['run']),
        # winding up: the crouch at the start of the dash, held
        'windup': rc(pf['dash'][:1] * 2),
        'attack': rc(pf['attack']),
        'recover': rc(pf['hurt']),
    }


ALL = {
    'DuskHunter': (duskhunter_frames, (46, 80)),
    'SunGiant': (sungiant_frames, (70, 132)),
    'HungryShadow': (hungryshadow_frames, (54, 72)),
    'EndlessNight': (endlessnight_frames, (52, 114)),
    'FirstChild': (lambda: child_frames(FIRST_CHILD, FIRST_CHILD_EXTRA), (player.CX, player.GY)),
    'LightSelf': (lambda: child_frames(LIGHT_SELF, LIGHT_SELF_EXTRA), (player.CX, player.GY)),
}

if __name__ == '__main__':
    import sys
    names = sys.argv[1:] or list(ALL)
    for n in names:
        fr = ALL[n][0]()
        allf = []
        for k in ('idle', 'walk', 'windup', 'attack', 'recover'):
            allf += fr.get(k, [])
        preview(allf, scale=3, cols=6, path='/tmp/prev_%s.png' % n)
        print(n, len(allf))
