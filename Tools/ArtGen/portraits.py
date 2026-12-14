"""Dialogue portraits: the head and shoulders of everyone who speaks in a cutscene (Portrait_<Sheet>).

Each portrait is cut from the character's own first idle drawing, so it always matches the sprite. It sits on a
transparent 48x48 canvas; the game draws it big inside the dialogue box. A small dark vignette is painted behind the
figure so light characters (the light lord, the light self) still read against the box.
"""
import numpy as np

SIZE = 48

# Where the face is, as a fraction of the drawing's bounding box (x, y from the top-left), and how much of the
# drawing's height the portrait shows. Characters not listed are cut from the top centre.
FOCUS = {
    'Player': (None, None, 0.5),
    'Elder': (None, None, 0.42),
    'Villager': (None, None, 0.42),
    'Villager2': (None, None, 0.42),
    'Villager3': (None, None, 0.42),
    'Villager4': (None, None, 0.42),
    'Merchant': (None, None, 0.42),
    'MidBoss': (0.58, 0.22, 0.5),
    'Boss': (None, 0.25, 0.42),
    'TwinSun': (0.48, 0.18, 0.42),
    'TwinMoon': (0.68, 0.13, 0.42),
    'LightLord': (0.52, 0.2, 0.36),
    'ClockKnight': (0.5, 0.2, 0.42),
    'ClockMaster': (0.5, 0.2, 0.38),
    'DuskHunter': (0.66, 0.1, 0.42),
    'SunGiant': (0.64, 0.3, 0.4),
    'HungryShadow': (0.8, 0.55, 0.7),
    'EndlessNight': (0.5, 0.2, 0.36),
    'FirstChild': (None, None, 0.5),
    'LightSelf': (None, None, 0.5),
}


def portrait(frame, name):
    a = frame[..., 3] > 0
    ys = np.where(a.any(axis=1))[0]
    xs = np.where(a.any(axis=0))[0]
    y0, y1 = ys.min(), ys.max() + 1
    x0, x1 = xs.min(), xs.max() + 1
    H, W = y1 - y0, x1 - x0
    fx, fy, share = FOCUS.get(name, (None, None, 0.5))
    L = int(round(min(SIZE - 4, max(14, H * share))))
    if 23 < L <= 32:
        # a little closer on the face, so the cut can be drawn at twice the size
        L = 23
    if fy is None:
        top = y0 - 2
    else:
        top = int(round(y0 + H * fy - L * 0.42))
    if fx is None:
        rows = a[max(0, top):max(0, top) + L]
        cols = np.where(rows.any(axis=0))[0]
        weights = rows.sum(axis=0)
        cx = (np.arange(a.shape[1]) * weights).sum() / max(1, weights.sum()) if cols.size else (x0 + x1) / 2
    else:
        cx = x0 + W * fx
    left = int(round(cx - L / 2))
    out = np.zeros((SIZE, SIZE, 4), dtype=np.uint8)
    off = (SIZE - L) // 2
    for yy in range(L):
        sy = top + yy
        if sy < 0 or sy >= frame.shape[0]:
            continue
        for xx in range(L):
            sx = left + xx
            if sx < 0 or sx >= frame.shape[1]:
                continue
            out[off + yy, off + xx] = frame[sy, sx]
    # stretch small cuts up by a whole number so the pixels stay square
    k = max(1, (SIZE - 2) // L)
    if k > 1:
        inner = out[off:off + L, off:off + L]
        big = np.repeat(np.repeat(inner, k, axis=0), k, axis=1)
        out = np.zeros((SIZE, SIZE, 4), dtype=np.uint8)
        o = (SIZE - L * k) // 2
        # keep the figure sitting on the bottom edge rather than floating in the middle
        ob = SIZE - L * k
        out[ob:ob + L * k, o:o + L * k] = big
    return out


def all_portraits():
    import player
    import enemies
    import bosses
    import realms
    import folk
    out = {}
    out['Portrait_Player'] = portrait(player.frames()['idle'][0], 'Player')
    for name, (fn, _) in list(bosses.ALL.items()) + list(realms.ALL.items()) + list(folk.ALL.items()):
        if name in FOCUS:
            out['Portrait_' + name] = portrait(fn()['idle'][0], name)
    return out


if __name__ == '__main__':
    import sys
    from PIL import Image
    ps = all_portraits()
    S = 3
    keys = sorted(ps)
    im = Image.new('RGBA', (len(keys) * (SIZE * S + 6), SIZE * S + 6), (30, 26, 44, 255))
    for i, k in enumerate(keys):
        p = Image.fromarray(ps[k], 'RGBA').resize((SIZE * S, SIZE * S), Image.NEAREST)
        im.alpha_composite(p, (3 + i * (SIZE * S + 6), 3))
    im.save(sys.argv[1] if len(sys.argv) > 1 else 'portraits.png')
    print(keys)
