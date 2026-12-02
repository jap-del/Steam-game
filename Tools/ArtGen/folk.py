"""Villagers of the noon village: the old man who has not seen a shadow in ten years, and the people who
get their shadows back. Everyone dresses against a sun that never moves: wide straw hats, pale linen."""
import math
from px import Canvas, ramp, limb, preview, hexc
from hum import Pose, Rig, walk_pose, idle_pose, TAU

ramp('linen', ['#4a3f35', '#76664f', '#a08c70', '#c7b393', '#e6d8bc', '#fbf3e1'])
ramp('linen_b', ['#1e2c38', '#2f4656', '#466476', '#638597', '#8eabb8', '#c4d8de'])
ramp('skin', ['#4e2d20', '#7c4a33', '#a86c4d', '#cf9670', '#ecbf98'])
ramp('beard', ['#7d7873', '#a8a39c', '#cfcac1', '#efebe2', '#ffffff'])
ramp('sash', ['#40160f', '#6c2618', '#9a3d24', '#c65f35', '#e88c55'])
ramp('hatband', ['#1b2a2c', '#2c4447', '#43666a'])
ramp('hatstraw', ['#3e2c10', '#6a4c1c', '#987028', '#c29a3c', '#e6c466', '#fbe8a4'])
ramp('cane', ['#24160c', '#3d2716', '#5c3d22', '#7e5833', '#a27a4c'])
ramp('sandal', ['#22150d', '#3a2616', '#5a3c22', '#7c5634'])

W, H = 56, 66
GY = 63
CX = 26

ELDER = dict(thigh=8.0, shin=8.0, torso=14.0, head=6.5, shoulder_w=9, hip_w=5, upper=6.5, fore=6.0)
YOUNG = dict(thigh=8.5, shin=8.5, torso=14.0, head=6.5, shoulder_w=10, hip_w=5, upper=6.5, fore=6.5)


def draw_folk(p, elder=True):
    cv = Canvas(W, H)
    r = Rig(CX, GY, ELDER if elder else YOUNG, p)
    hx, hy = r.hip
    nx, ny = r.neck
    robe = 'linen' if elder else 'linen_b'

    # cane in the back hand, planted on the ground a little ahead
    if elder:
        bx, by = r.handB
        tip = (bx + 2.0 + p.get('cane_dx', 0.0), GY - 0.5)
        cv.capsule(bx, by - 3.0, tip[0], tip[1], 1.0, 0.9, 'cane', z=0.5, grp=1)
        cv.ellipse(bx - 0.3, by - 3.4, 1.6, 1.3, 'cane', z=0.6, grp=1, bias=0.1)
    # back arm
    cv.capsule(*r.shB, *r.elbB, 1.9, 1.7, robe, z=1, grp=1, bias=-0.2)
    cv.capsule(*r.elbB, *r.handB, 1.7, 1.4, robe, z=1.05, grp=1, bias=-0.2)
    cv.ellipse(r.handB[0], r.handB[1], 1.5, 1.5, 'skin', z=1.1, grp=1, bias=-0.1)

    # feet in sandals below the hem
    for foot, z in ((r.footB, 1.5), (r.footF, 4.5)):
        cv.ellipse(foot[0] + 1.2, foot[1] - 1.0, 2.6, 1.4, 'sandal', z=z, grp=2 if z < 3 else 4)
        cv.capsule(foot[0] - 0.5, foot[1] - 4.5, foot[0] + 0.3, foot[1] - 1.5, 1.4, 1.3, 'skin', z=z - 0.1, grp=2 if z < 3 else 4)

    # long robe from the shoulders to the ankles; the hem follows the legs a little when walking
    sway = p.get('sway', 0.0)
    hem = GY - (4.5 if elder else 6.5) - p.get('hem_up', 0.0)
    kf = r.footF[0] - hx
    kb = r.footB[0] - hx
    front = max(kf, kb) + 3.5
    back = min(kf, kb) - 3.5
    pts = [
        (nx - 3.5, ny - 0.5), (nx + 3.5, ny - 0.5), (nx + 5.5, ny + 3.0),
        (hx + 5.5 + sway * 0.3, hy - 1.0),
        (hx + front + sway * 0.4, hem - 0.5),
        (hx + (front + back) * 0.5 + 1.0, hem + 0.6 + math.sin(p.phase * 2) * 0.4),
        (hx + back - 0.5 + sway, hem - 0.2),
        (hx - 5.5 + sway * 0.5, hy - 1.5),
        (nx - 5.5, ny + 3.0),
    ]
    cv.poly(pts, robe, z=3, grp=3, bevel=2, flat=0.15, edge=0.4, vgrad=-0.45, hgrad=-0.15)
    # folds
    cv.line(hx - 1.0, hy - 2, hx - 1.5 + sway * 0.4, hem - 1.5, RAMP_DARK[robe])
    cv.line(hx + 2.5, hy + 1, hx + 3.0 + sway * 0.3, hem - 2.0, RAMP_DARK[robe])
    # sash
    cv.capsule(hx - 5.0, hy - 2.5, hx + 5.6, hy - 2.8, 1.2, 1.2, 'sash', z=3.4, grp=3)
    cv.capsule(hx - 4.0, hy - 2.0, hx - 6.5 + sway, hy + 4.5, 1.0, 0.8, 'sash', z=3.35, grp=3)

    # head
    hdx, hdy = r.head
    cv.ellipse(hdx + 0.5, hdy + 0.5, 4.6, 5.0, 'skin', z=5, grp=5, bias=0.08)
    cv.ellipse(hdx + 4.8, hdy + 1.2, 1.2, 1.0, 'skin', z=5.05, grp=5, bias=0.2)  # nose
    if elder:
        # white beard down the chest
        bpts = [(hdx - 1.5, hdy + 1.5), (hdx + 4.5, hdy + 2.0), (hdx + 4.0 + p.get('beard', 0), hdy + 9.5),
                (hdx + 1.5 + p.get('beard', 0), hdy + 12.5), (hdx - 0.5, hdy + 8.0)]
        cv.poly(bpts, 'beard', z=5.3, grp=6, bevel=1, flat=0.25, edge=0.35)
        cv.capsule(hdx + 1.0, hdy + 2.4, hdx + 4.6, hdy + 2.4, 0.9, 0.9, 'beard', z=5.35, grp=6, bias=0.2)  # moustache
        cv.capsule(hdx + 1.5, hdy - 0.6, hdx + 3.5, hdy - 0.9, 0.6, 0.6, 'beard', z=5.36, grp=6, bias=0.25)  # brow
    # eye
    ey = hdy - 0.2 + p.get('eyedy', 0)
    if p.get('shut', 0):
        cv.line(hdx + 2.2, ey + 0.5, hdx + 3.4, ey + 0.5, hexc('#2a1810'), top=True)
    else:
        cv.px(hdx + 2.8, ey, hexc('#1a0e08'), top=True)
        cv.px(hdx + 2.8, ey + 1, hexc('#3b2418'), top=True)
    if p.get('mouth', 0) and not elder:
        cv.px(hdx + 3.5, hdy + 3.0, hexc('#5a2a1c'), top=True)
    elif p.get('mouth', 0):
        cv.px(hdx + 3.6, hdy + 3.4, hexc('#3b2418'), top=True)

    # wide straw sun hat (the elder's is wider and frayed), or a cloth wrap for the young one
    tilt = p.get('hat_tilt', 0.0) + p.headtilt * 0.6 + p.lean * 0.3
    if elder:
        cv.ellipse(hdx + 0.8, hdy - 3.6, 11.5, 2.2, 'hatstraw', z=6, grp=7, rot=tilt, flat=0.2, bias=0.05)
        cv.ellipse(hdx + 0.5, hdy - 5.6, 5.0, 3.6, 'hatstraw', z=6.1, grp=7, rot=tilt, bias=0.1)
        cv.capsule(hdx - 4.2, hdy - 4.3, hdx + 5.0, hdy - 4.6, 0.8, 0.8, 'hatband', z=6.15, grp=7)
        for k in range(-10, 12, 3):
            cv.px(hdx + 0.8 + k, hdy - 3.6 + 2.0 + abs(k) * 0.03 + tilt * k, hexc('#6a4c1c'))
    else:
        cv.ellipse(hdx + 0.0, hdy - 2.4, 5.4, 4.2, 'sash', z=6, grp=7, bias=0.05)
        cv.capsule(hdx - 3.5, hdy - 1.0, hdx - 7.5 + sway, hdy + 4.0, 1.4, 0.9, 'sash', z=5.9, grp=7)
        cv.capsule(hdx - 4.5, hdy - 1.2, hdx + 4.8, hdy - 1.8, 0.8, 0.8, 'hatband', z=6.05, grp=7)

    # front arm
    cv.capsule(*r.shF, *r.elbF, 2.0, 1.8, robe, z=7, grp=8)
    cv.capsule(*r.elbF, *r.handF, 1.8, 1.5, robe, z=7.05, grp=8)
    hfx, hfy = r.handF
    cv.ellipse(hfx, hfy, 1.6, 1.6, 'skin', z=7.1, grp=8, bias=0.1)
    if p.get('finger', 0):
        ang = p.armF + p.elbF
        cv.capsule(hfx, hfy, hfx + math.sin(ang) * 3.0, hfy + math.cos(ang) * 3.0, 0.7, 0.6, 'skin', z=7.2, grp=8, bias=0.15)
    if p.get('open', 0):
        cv.capsule(hfx + 0.3, hfy + 0.4, hfx + 0.6, hfy - 2.8, 1.3, 1.1, 'skin', z=7.2, grp=8, bias=0.15)
    return cv.render()


RAMP_DARK = {'linen': hexc('#a08c70'), 'linen_b': hexc('#466476')}


def stand(i, n, elder, **kw):
    p = idle_pose(i, n, breath=0.8)
    if elder:
        p.update(lean=0.24, headtilt=-0.32, armB=0.55, elbB=-0.2, armF=0.15, elbF=0.5)
    else:
        p.update(lean=0.04, headtilt=-0.04, armB=-0.08, elbB=0.3, armF=0.1, elbF=0.35)
    p['sway'] = 0.4 * math.sin(p.phase)
    p.update(kw)
    return p


def folk_frames(elder):
    out = {}
    out['idle'] = [draw_folk(stand(i, 4, elder, shut=1 if i == 3 else 0), elder) for i in range(4)]
    walk = []
    for i in range(4):
        p = walk_pose(i, 4, stride=0.35 if elder else 0.45, bob=0.8, arm=0.35, lean=0.24 if elder else 0.06)
        if elder:
            p.update(headtilt=-0.32, armB=0.55 + 0.15 * math.sin(p.phase), elbB=-0.2, cane_dx=1.5 * math.sin(p.phase))
        p['sway'] = -1.0
        walk.append(draw_folk(p, elder))
    out['walk'] = walk
    # talking: the free hand moves with the words
    out['talk'] = [draw_folk(stand(1, 4, elder, armF=a, elbF=e, mouth=m, open=1), elder)
                   for a, e, m in ((0.6, 0.9, 1), (0.9, 0.5, 0), (0.7, 0.8, 1), (1.0, 0.4, 0))]
    # pointing far ahead with the whole arm
    out['point'] = [draw_folk(stand(i, 2, elder, armF=1.85 + 0.05 * i, elbF=0.05, finger=1, mouth=1, lean=(0.16 if elder else 0.08)), elder) for i in range(2)]
    # a deep bow of thanks
    out['bow'] = [draw_folk(stand(1, 4, elder, lean=l, headtilt=0.25, armF=0.25, armB=0.1, shut=1, crouch=c), elder)
                  for l, c in ((0.3, 0.3), (0.52, 1.0))]
    return out


ALL = {
    'Elder': (lambda: folk_frames(True), (CX, GY)),
    'Villager': (lambda: folk_frames(False), (CX, GY)),
}

if __name__ == '__main__':
    allf = []
    for elder in (True, False):
        fr = folk_frames(elder)
        for k in ('idle', 'walk', 'talk', 'point', 'bow'):
            allf += fr[k]
    preview(allf, scale=4, cols=16, path='prev_folk.png')
