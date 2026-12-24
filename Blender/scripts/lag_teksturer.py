"""Lager trepanel- og gulvteksturene til loftstua (fargekart + normalkart) i Blender/teksturer/.

Kjør:  /Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup -P Blender/scripts/lag_teksturer.py
Teksturene er beregnet, ikke klippet fra bildene. Bordene går loddrett i bildet og flisene er sømløse.
"""
import os
import bpy
import numpy as np

OUT = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'teksturer')
os.makedirs(OUT, exist_ok=True)


def hexc(h):
    return np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)], np.float32) / 255


def noise1(rng, n, cells):
    """Periodisk, glatt 1D-støy i [-1, 1]."""
    g = rng.uniform(-1, 1, cells)
    t = np.arange(n) * cells / n
    i = t.astype(int)
    f = t - i
    f = f * f * (3 - 2 * f)
    return (g[i % cells] * (1 - f) + g[(i + 1) % cells] * f).astype(np.float32)


def noise2(rng, h, w, ch, cw):
    """Glatt 2D-støy, periodisk i høyden."""
    g = rng.uniform(-1, 1, (ch, cw + 2)).astype(np.float32)
    ty, tx = np.arange(h) * ch / h, np.arange(w) * cw / w
    iy, ix = ty.astype(int), tx.astype(int)
    fy, fx = (ty - iy)[:, None], (tx - ix)[None]
    fy, fx = fy * fy * (3 - 2 * fy), fx * fx * (3 - 2 * fx)
    a = g[iy % ch][:, ix] * (1 - fx) + g[iy % ch][:, ix + 1] * fx
    b = g[(iy + 1) % ch][:, ix] * (1 - fx) + g[(iy + 1) % ch][:, ix + 1] * fx
    return (a * (1 - fy) + b * fy).astype(np.float32)


def make(name, px_w, px_h, boards, pitch, height_m, c, seed):
    rng = np.random.default_rng(seed)
    width_m = boards * pitch
    col = np.zeros((px_h, px_w, 3), np.float32)
    hgt = np.zeros((px_h, px_w), np.float32)
    edges = np.round(np.linspace(0, px_w, boards + 1)).astype(int)
    y = (np.arange(px_h) + .5) * height_m / px_h
    prev_joint = 0.0
    for b in range(boards):
        x0, x1 = edges[b], edges[b + 1]
        w = x1 - x0
        x = ((np.arange(w) + .5) / w - .5) * pitch
        joints = []
        if c['joints']:
            j = (prev_joint + rng.uniform(.9, 2.2)) % height_m
            joints = [j] if rng.random() < .55 else [j, (j + height_m * rng.uniform(.4, .6)) % height_m]
            prev_joint = j
        seg = np.zeros(px_h, int)
        for j in joints:
            seg += y > j
        nseg = max(len(joints), 1)
        for s in range(nseg):
            rows = np.where(seg % nseg == s)[0]
            if not len(rows):
                continue
            # Årringer: avstand fra stokkens marg, snittet varierer langs bordet
            depth = .035 + .03 * noise1(rng, px_h, 3) + .008 * noise1(rng, px_h, 11)
            cx = rng.uniform(-.02, .02) + .006 * noise1(rng, px_h, 4)
            X = x[None] - cx[:, None]
            r = np.sqrt(X ** 2 + depth[:, None] ** 2)
            r += .0012 * noise2(rng, px_h, w, 40, 6)
            knots = np.zeros((px_h, w), np.float32)
            core = np.zeros((px_h, w), np.float32)
            for _ in range(rng.poisson(c['knots'] * height_m)):
                kx, ky = rng.uniform(-.46, .46) * pitch, rng.uniform(0, height_m)
                size = rng.uniform(*c['knot_size'])
                a = size * rng.uniform(.7, 1.0)
                bb = size * rng.uniform(1.0, 1.7)
                tilt = rng.uniform(-.5, .5)
                dy = (y - ky + height_m / 2) % height_m - height_m / 2
                sel = np.where(np.abs(dy) < bb * 7)[0]
                dx = x[None] - kx
                d = dy[sel][:, None]
                u, v = dx + tilt * d, d - tilt * dx
                q = np.sqrt((u / a) ** 2 + (v / bb) ** 2)
                r[sel] += size * .55 * np.exp(-(u / (a * 2.0)) ** 2 - (v / (bb * 2.4)) ** 2)
                k = np.clip(1.25 - q, 0, 1) ** .7 * rng.uniform(.55, 1)
                rings = .82 + .18 * np.cos(q * 9)
                knots[sel] = np.maximum(knots[sel], k * rings)
                if rng.random() < .35:
                    core[sel] = np.maximum(core[sel], np.exp(-((u / (a * .8)) ** 2 + (v / (bb * .13)) ** 2) * 2))
            ph = (r / c['ring']) % 1.0
            line = ph ** 3 * np.clip((1 - ph) * 9, 0, 1)            # mørk senved
            fine = noise2(rng, px_h, w, 90, max(4, w // 3))
            streak = noise2(rng, px_h, w, 5, 7)
            sap = np.clip((np.abs(x) - pitch * .36) / (pitch * .05), 0, 1)[None] * (rng.random() < c['sap'])
            base = hexc(c['base']) * (1 + rng.normal(0, c['var']))
            base = base * (1 + np.array([1, 0, -1], np.float32) * rng.normal(0, c['var'] * .18))
            img = np.broadcast_to(base, (px_h, w, 3)).copy()
            img += (hexc(c['sapwood']) - base) * sap[..., None] * .7
            img *= (1 + c['streak'] * streak + c['fine'] * fine)[..., None]
            img += (hexc(c['line']) - img) * (line * c['grain'])[..., None]
            img += (hexc(c['knot']) - img) * (knots * c['knot_a'])[..., None]
            img += (hexc(c['core']) - img) * (core * .75)[..., None]
            h = -line * c['relief'] + fine * .00002 - core * .0004
            col[rows, x0:x1] = img[rows]
            hgt[rows, x0:x1] = h[rows]
        # Fuge mellom bordene
        e = np.minimum(np.arange(w) + .5, w - np.arange(w) - .5) * pitch / w
        g = np.clip(1 - e / c['gap'], 0, 1)
        bev = np.clip(1 - e / c['bevel'], 0, 1)
        col[:, x0:x1] *= (1 - .25 * bev * (g == 0))[None, :, None] if c['dark_bevel'] else 1
        col[:, x0:x1] += (hexc(c['gapc']) - col[:, x0:x1]) * (np.minimum(g * 1.8, 1) * c['gap_a'])[None, :, None]
        hgt[:, x0:x1] -= (bev * c['bevel'] * .5 + g * .0015)[None]
        for j in joints:
            dy = np.abs((y - j + height_m / 2) % height_m - height_m / 2)
            g = np.clip(1 - dy / .0011, 0, 1)
            col[:, x0:x1] += (hexc(c['gapc']) - col[:, x0:x1]) * (np.minimum(g * 1.8, 1) * c['gap_a'] * .85)[:, None, None]
            hgt[:, x0:x1] -= (g * .001)[:, None]
    gx = (np.roll(hgt, -1, 1) - np.roll(hgt, 1, 1)) / (2 * width_m / px_w)
    gy = (np.roll(hgt, -1, 0) - np.roll(hgt, 1, 0)) / (2 * height_m / px_h)
    n = np.dstack([-gx, -gy, np.ones_like(gx)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    save(name + '_farge', col, 'sRGB')
    save(name + '_normal', n * .5 + .5, 'Non-Color')
    print('TEKSTUR', name, px_w, px_h, f'{width_m:.3f} x {height_m:.3f} m', 'snitt',
          (col.astype(np.float64).mean((0, 1)) * 255).astype(int))


def save(name, a, space):
    h, w = a.shape[:2]
    im = bpy.data.images.new(name, w, h, alpha=False)
    im.colorspace_settings.name = space
    px = np.ones((h, w, 4), np.float32)
    px[..., :3] = np.clip(a, 0, 1)
    im.pixels.foreach_set(px.ravel())
    im.filepath_raw = os.path.join(OUT, name + '.jpg')
    im.file_format = 'JPEG'
    im.save(quality=95)


PANEL = dict(base='CAC3C1', line='ABA19D', knot='78706D', core='3E3633', sapwood='D2CAC6', gapc='6B5850',
             var=.018, streak=.022, fine=.012, grain=.20, relief=.00004, ring=.0055, knots=3.0, knot_size=(.004, .010),
             knot_a=.80, sap=.8, gap=.0011, gap_a=.8, bevel=.0022, dark_bevel=False, joints=False)
FLOOR = dict(base='CFBDB2', line='94827A', knot='6A6260', core='3A3230', sapwood='DACBBF', gapc='6E5A4E',
             var=.022, streak=.03, fine=.018, grain=.62, relief=.00012, ring=.0048, knots=2.2, knot_size=(.008, .021),
             knot_a=.88, sap=.7, gap=.0011, gap_a=.8, bevel=.0018, dark_bevel=False, joints=True)
DARK = dict(PANEL, base='3A2D2A', line='1E1513', knot='17100E', core='0A0605', sapwood='463733', gapc='0C0706',
            var=.07, streak=.10, fine=.05, grain=.7, knots=2.0)

make('panel_vegg', 2048, 2048, 20, .117, 2.34, PANEL, 11)
make('panel_tak', 2048, 4096, 20, .117, 4.68, dict(PANEL, joints=True, base='C7C2C0', knots=4.2), 23)
make('gulv', 4096, 4096, 23, .137, 4.72, FLOOR, 37)
make('panel_mork', 1024, 1024, 10, .117, 1.17, DARK, 51)
