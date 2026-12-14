"""Villagers of the noon village: the old man who has not seen a shadow in ten years, and the people who
get their shadows back. Everyone dresses against a sun that never moves: wide straw hats, pale linen."""
import math
from px import Canvas, ramp, limb, preview, hexc, RAMPS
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
# more villagers: each person dresses a little differently
ramp('linen_g', ['#1e2a1a', '#33452a', '#4f633c', '#6e8452', '#93a872', '#c2d0a0'])
ramp('linen_r', ['#3a1810', '#5e2a1a', '#87422a', '#ad6040', '#cc8460', '#e8b090'])
ramp('linen_p', ['#2a1830', '#40284a', '#5c3c68', '#7c5688', '#9e78a8', '#c6a6cc'])
ramp('sash_y', ['#4a3008', '#7a5410', '#a8801c', '#d4aa30', '#f4d060'])
ramp('sash_t', ['#0c2626', '#14403e', '#1e5e58', '#2c8076', '#46a494'])
ramp('hair', ['#140c08', '#24160e', '#3a2416', '#563620', '#74502e'])
ramp('merch', ['#0e1a1e', '#18292e', '#243c42', '#32545a', '#467078', '#62929a'])
ramp('pack_w', ['#24160c', '#3d2716', '#5c3d22', '#7e5833', '#a27a4c', '#c49a68'])
ramp('rug', ['#3a0c18', '#5e1428', '#86203a', '#b0344e', '#d4586a'])
ramp('f_brass', ['#3a2508', '#6b4510', '#9a6a18', '#c99a2a', '#f0c850', '#fff0a0'])
ramp('lamp', ['#ffb040', '#ffe08a', '#fffbe0'], emissive=True)

W, H = 56, 66
GY = 63
CX = 26

ELDER = dict(thigh=8.0, shin=8.0, torso=14.0, head=6.5, shoulder_w=9, hip_w=5, upper=6.5, fore=6.0)
YOUNG = dict(thigh=8.5, shin=8.5, torso=14.0, head=6.5, shoulder_w=10, hip_w=5, upper=6.5, fore=6.5)


def draw_folk(p, elder=True, look=None):
    look = look or {}
    cv = Canvas(W, H)
    r = Rig(CX, GY, ELDER if elder else YOUNG, p)
    hx, hy = r.hip
    nx, ny = r.neck
    robe = look.get('robe', 'linen' if elder else 'linen_b')
    sash = look.get('sash', 'sash')
    head = 'elder' if elder else look.get('head', 'wrap')
    if head == 'merchant':
        merchant_pack(cv, nx, ny, hx, hy, p)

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
    fold = tuple(RAMPS[robe][2])
    cv.line(hx - 1.0, hy - 2, hx - 1.5 + sway * 0.4, hem - 1.5, fold)
    cv.line(hx + 2.5, hy + 1, hx + 3.0 + sway * 0.3, hem - 2.0, fold)
    # sash
    cv.capsule(hx - 5.0, hy - 2.5, hx + 5.6, hy - 2.8, 1.2, 1.2, sash, z=3.4, grp=3)
    cv.capsule(hx - 4.0, hy - 2.0, hx - 6.5 + sway, hy + 4.5, 1.0, 0.8, sash, z=3.35, grp=3)
    if head == 'merchant':
        # an apron with a coin pouch
        cv.poly([(hx - 3.5, hy - 1.5), (hx + 5.0, hy - 1.8), (hx + 5.5, hem - 2.5), (hx - 3.0, hem - 2.0)], 'linen', z=3.45, grp=3, bevel=1, flat=0.2)
        cv.ellipse(hx + 4.5, hy + 0.5, 1.8, 2.0, 'pack_w', z=3.5, grp=3, bias=0.1)
        cv.px(hx + 4.5, hy - 0.5, hexc('#f0c850'), top=True)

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

    # wide straw sun hat (the elder's is wider and frayed), or a cloth wrap, a smaller hat, a bun or a hood
    tilt = p.get('hat_tilt', 0.0) + p.headtilt * 0.6 + p.lean * 0.3
    if head == 'elder':
        cv.ellipse(hdx + 0.8, hdy - 3.6, 11.5, 2.2, 'hatstraw', z=6, grp=7, rot=tilt, flat=0.2, bias=0.05)
        cv.ellipse(hdx + 0.5, hdy - 5.6, 5.0, 3.6, 'hatstraw', z=6.1, grp=7, rot=tilt, bias=0.1)
        cv.capsule(hdx - 4.2, hdy - 4.3, hdx + 5.0, hdy - 4.6, 0.8, 0.8, 'hatband', z=6.15, grp=7)
        for k in range(-10, 12, 3):
            cv.px(hdx + 0.8 + k, hdy - 3.6 + 2.0 + abs(k) * 0.03 + tilt * k, hexc('#6a4c1c'))
    elif head == 'hat':
        cv.ellipse(hdx + 0.8, hdy - 3.4, 8.5, 1.8, 'hatstraw', z=6, grp=7, rot=tilt, flat=0.2, bias=0.05)
        cv.ellipse(hdx + 0.5, hdy - 5.2, 4.2, 3.0, 'hatstraw', z=6.1, grp=7, rot=tilt, bias=0.1)
        cv.capsule(hdx - 3.6, hdy - 4.0, hdx + 4.4, hdy - 4.3, 0.7, 0.7, sash, z=6.15, grp=7)
        cv.ellipse(hdx - 3.2, hdy - 1.0, 2.0, 2.6, 'hair', z=5.8, grp=7, bias=0.05)
    elif head == 'bun':
        # hair swept back from the face so the face reads from the side
        cv.ellipse(hdx - 2.0, hdy - 2.8, 4.2, 3.2, 'hair', z=5.6, grp=7, bias=0.05)
        cv.ellipse(hdx - 4.4, hdy - 4.4, 2.6, 2.4, 'hair', z=5.65, grp=7, bias=0.1)
        cv.capsule(hdx - 2.0, hdy + 0.5, hdx - 3.5, hdy + 4.5, 1.2, 0.9, 'hair', z=5.55, grp=7)
        cv.px(hdx - 2.8, hdy - 6.2, hexc('#f4d060'), top=True)
        cv.px(hdx - 3.8, hdy - 6.4, hexc('#e88c55'), top=True)
    elif head == 'hood':
        pts = [(hdx - 5.5, hdy + 5.5), (hdx - 5.8, hdy - 2.5), (hdx - 2.5, hdy - 6.2), (hdx + 2.5, hdy - 6.0), (hdx + 5.2, hdy - 3.0),
               (hdx + 2.0, hdy - 3.2), (hdx - 0.5, hdy + 0.5), (hdx - 1.5, hdy + 5.5)]
        cv.poly(pts, sash, z=6, grp=7, bevel=1, flat=0.15, vgrad=-0.3)
    elif head == 'merchant':
        # a wide traveller's hat with a feather
        cv.ellipse(hdx + 0.8, hdy - 3.6, 10.0, 2.0, 'merch', z=6, grp=7, rot=tilt, flat=0.2, bias=0.0)
        cv.ellipse(hdx + 0.3, hdy - 6.0, 4.6, 3.4, 'merch', z=6.1, grp=7, rot=tilt, bias=0.08)
        cv.capsule(hdx - 4.0, hdy - 4.4, hdx + 4.6, hdy - 4.7, 0.8, 0.8, 'f_brass', z=6.15, grp=7)
        cv.capsule(hdx - 3.0, hdy - 5.5, hdx - 8.5, hdy - 11.0, 1.2, 0.5, 'rug', z=6.05, grp=7, bias=0.15)
        # a short beard
        cv.ellipse(hdx + 2.5, hdy + 3.4, 2.8, 2.0, 'hair', z=5.2, grp=6, bias=0.1)
    else:
        cv.ellipse(hdx + 0.0, hdy - 2.4, 5.4, 4.2, sash, z=6, grp=7, bias=0.05)
        cv.capsule(hdx - 3.5, hdy - 1.0, hdx - 7.5 + sway, hdy + 4.0, 1.4, 0.9, sash, z=5.9, grp=7)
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
    return cv.render(polish=True)


def merchant_pack(cv, nx, ny, hx, hy, p):
    """A tall frame pack of wares on the merchant's back: a rolled rug, pots, a little lantern that glows."""
    bx = nx - 7.5
    top = ny - 9 + p.get('bob', 0) * 0.3
    cv.rect(bx - 5, top, bx + 4, hy + 3, 'pack_w', z=0.3, grp=0, bevel=1, flat=0.1)
    cv.line(bx - 5, top + 6, bx + 4, top + 6, hexc('#24160c'))
    cv.line(bx - 5, top + 13, bx + 4, top + 13, hexc('#24160c'))
    cv.capsule(bx - 6.5, top - 1.5, bx + 5.5, top - 1.5, 2.2, 2.2, 'rug', z=0.4, grp=0, bias=0.1)
    cv.ellipse(bx - 6.5, top + 9, 2.4, 2.8, 'f_brass', z=0.35, grp=0, bias=0.15)
    cv.ellipse(bx - 6.0, top + 15, 2.0, 2.2, 'sash_t', z=0.35, grp=0, bias=0.1)
    # lantern hanging from the frame
    lx, ly = bx + 5.5, top + 2
    cv.line(lx, ly - 2, lx, ly, hexc('#24160c'))
    cv.rect(lx - 1.5, ly, lx + 1.5, ly + 4, 'f_brass', z=0.45, grp=0, bevel=0)
    cv.px(lx, ly + 2, hexc('#fffbe0'), top=True)
    cv.px(lx - 0.5, ly + 1, hexc('#ffe08a'), top=True)



LOOKS = {
    'Villager2': dict(robe='linen_g', sash='sash', head='hat'),
    'Villager3': dict(robe='linen_r', sash='sash_y', head='bun'),
    'Villager4': dict(robe='linen', sash='linen_p', head='hood'),
    'Merchant': dict(robe='merch', sash='sash_y', head='merchant'),
}


def stand(i, n, elder, **kw):
    p = idle_pose(i, n, breath=0.8)
    if elder:
        p.update(lean=0.24, headtilt=-0.32, armB=0.55, elbB=-0.2, armF=0.15, elbF=0.5)
    else:
        p.update(lean=0.04, headtilt=-0.04, armB=-0.08, elbB=0.3, armF=0.1, elbF=0.35)
    p['sway'] = 0.4 * math.sin(p.phase)
    p.update(kw)
    return p


def folk_frames(elder, look=None):
    out = {}
    out['idle'] = [draw_folk(stand(i, 4, elder, shut=1 if i == 3 else 0), elder, look) for i in range(4)]
    walk = []
    for i in range(4):
        p = walk_pose(i, 4, stride=0.35 if elder else 0.45, bob=0.8, arm=0.35, lean=0.24 if elder else 0.06)
        if elder:
            p.update(headtilt=-0.32, armB=0.55 + 0.15 * math.sin(p.phase), elbB=-0.2, cane_dx=1.5 * math.sin(p.phase))
        p['sway'] = -1.0
        walk.append(draw_folk(p, elder, look))
    out['walk'] = walk
    # talking: the free hand moves with the words
    out['talk'] = [draw_folk(stand(1, 4, elder, armF=a, elbF=e, mouth=m, open=1), elder, look)
                   for a, e, m in ((0.6, 0.9, 1), (0.9, 0.5, 0), (0.7, 0.8, 1), (1.0, 0.4, 0))]
    # pointing far ahead with the whole arm
    out['point'] = [draw_folk(stand(i, 2, elder, armF=1.85 + 0.05 * i, elbF=0.05, finger=1, mouth=1, lean=(0.16 if elder else 0.08)), elder, look) for i in range(2)]
    # a deep bow of thanks
    out['bow'] = [draw_folk(stand(1, 4, elder, lean=l, headtilt=0.25, armF=0.25, armB=0.1, shut=1, crouch=c), elder, look)
                  for l, c in ((0.3, 0.3), (0.52, 1.0))]
    return out


ALL = {
    'Elder': (lambda: folk_frames(True), (CX, GY)),
    'Villager': (lambda: folk_frames(False), (CX, GY)),
    'Villager2': (lambda: folk_frames(False, LOOKS['Villager2']), (CX, GY)),
    'Villager3': (lambda: folk_frames(False, LOOKS['Villager3']), (CX, GY)),
    'Villager4': (lambda: folk_frames(False, LOOKS['Villager4']), (CX, GY)),
    'Merchant': (lambda: folk_frames(False, LOOKS['Merchant']), (CX, GY)),
}

if __name__ == '__main__':
    allf = []
    for name, (fn, _) in ALL.items():
        fr = fn()
        for k in ('idle', 'walk', 'talk', 'bow'):
            allf += fr[k][:2]
    preview(allf, scale=4, cols=8, path='/tmp/artmock/prev_folk.png')
