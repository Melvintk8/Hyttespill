"""Møbler og pynt i loftstua: spillhylle, bokhylle, skrivebord, stol, lysestaker, plante, lampe, veske.

Kjøres ikke alene: build_loftstue_rom.py kaller build().
Hyllene bygges lokalt (X mot høyre sett forfra, Y innover, Z opp) og settes på plass med et tomt rotobjekt.
Spillene er fargede esker med enkle titler, ikke kopier av de ekte forsidene.
"""
import math
import random
import bpy
from mathutils import Vector, Matrix
from build_vinskap_samsung import add_text, add_wires

SHELF_X, SHELF_H, SHELF_D = 1.135, 1.060, .375
P = .018
H1, H2 = .695, .330                               # overkant av hyllebordene
DESK_X, DESK_Y, DESK_H = (-1.380, -.180), (-1.845, -1.405), .720


def build(r):
    M = r.MAT

    def mat(key, color, rough=.55, metal=0.0):
        if key not in M:
            M[key] = r.new_mat(key.capitalize(), color, rough, metal)
        return key

    def ink(color):
        return mat('farge_' + color.lower(), color, .5)

    mat('hvit_mobel', 'E9E7E3', .4)
    mat('morkt_tre', '2E2724', .5)
    mat('stoff', '988E85', .95)
    mat('filt', '9C9B9D', .95)
    mat('lakk_rod', '8E1216', .25)
    mat('lys_rod', '98102A', .45)
    mat('blad', '27472C', .45)
    mat('gren', '5F4C3A', .85)
    mat('potte', '6E605A', .55)
    mat('jord', '17130F', .95)
    mat('skinn', '5A2A1A', .38)
    mat('lampe', 'D9D3CB', .45)

    def move(obs, m):
        for o in obs:
            o.data.transform(m)

    def empty(name, G):
        o = bpy.data.objects.new(name, None)
        o.empty_display_size = .1
        r.g.coll(G).objects.link(o)
        return o

    # --- Hyller ---------------------------------------------------------------------------
    def shelf(tag, y0, widths):
        G = tag
        before = set(bpy.data.objects)
        W = sum(widths)
        r.box(f'{tag}_topp', (0, W), (0, SHELF_D), (SHELF_H - .020, SHELF_H), 'hvit_mobel', G, .001)
        edges = [0]
        for w in widths:
            edges.append(edges[-1] + w)
        cols = []
        for i, e in enumerate(edges):
            a = 0 if i == 0 else W - P if i == len(widths) else e - P / 2
            r.box(f'{tag}_vange_{i + 1}', (a, a + P), (0, SHELF_D), (0, SHELF_H - .020), 'hvit_mobel', G, .001)
            if i:
                cols.append((prev, a))
            prev = a + P
        for i, (a, b) in enumerate(cols, 1):
            for k, z in ((1, H1), (2, H2)):
                r.box(f'{tag}_bord_{i}_{k}', (a, b), (.004, SHELF_D), (z - .020, z), 'hvit_mobel', G, .001)
            r.box(f'{tag}_skuff_{i}', (a, b), (.030, .036), (.02, H2 - .020), 'hull', G, 0)
            a, b, w, top, n = a + .002, b - .002, b - a - .004, H2 - .024, 24
            poly = [(a, .018), (b, .018), (b, top)]
            for q in range(n + 1):                       # bølget grep i overkant
                t = 1 - q / n
                poly.append((a + w * (.10 + .80 * t), top - .030 * math.sin(math.pi * t) ** 2))
            poly.append((a, top))
            r.prism(f'{tag}_front_{i}', poly, 'y', .002, .020, 'hvit_mobel', G, 0)
        return G, cols, before

    def place(tag, before, y0):
        root = empty(tag, tag)
        for o in set(bpy.data.objects) - before:
            if o is not root and o.parent is None:
                o.parent = root
        root.location, root.rotation_euler = (SHELF_X, y0, 0), (0, 0, math.radians(-90))

    def game(G, name, title, color, tcol, u, z, w, h, d=.27, front=.03, rot=0, size=.5):
        obs = [r.box(f'Spill_{name}', (u, u + w), (front, front + d), (z + .0003, z + h - .0003), ink(color), G, .0012)]
        if title:
            s = h * size
            tw = min(.62 * s * len(title), w * .82)
            obs.append(add_text(r, G, f'Spill_{name}_tittel', title, u + w / 2, z + h / 2, front - .0004, s, ink(tcol), width=tw))
        c = Vector((u + w / 2, front + d / 2, 0))
        move(obs, Matrix.Translation(c) @ Matrix.Rotation(math.radians(rot), 4, 'Z') @ Matrix.Translation(-c))

    def stack(G, z, items):
        for it in items:
            game(G, it[0], it[1], it[2], it[3], it[4], z, it[5], it[6], **(it[7] if len(it) > 7 else {}))
            z += it[6]

    G, c, before = shelf('Spillhylle', -.775, (.46, .48, .44))
    u = [q[0] for q in c]
    stack(G, H1, [('rummikub', 'RUMMIKUB', 'B01E33', 'F2E3C6', u[0] + .055, .365, .060),
                  ('diamanten', 'DEN FORSVUNNE DIAMANTEN', 'A81C34', 'F0E6DA', u[0] + .035, .385, .032),
                  ('where_was_it', 'WHERE WAS IT?', '4A2C78', 'F0D9A0', u[0] + .025, .400, .068),
                  ('sjakk', 'SJAKK', '1F1A1C', 'C9574F', u[0] + .040, .380, .034),
                  ('stigespill', 'STIGESPILL', 'B23A50', '6FB9C4', u[0] + .070, .350, .035),
                  ('junior_alias', 'JUNIOR ALIAS', 'E0B62A', 'A3246A', u[0] + .072, .350, .070)])
    stack(G, H2, [('norge_rundt', 'NORGE RUNDT', '2A5CA6', 'F4F4F0', u[0] + .015, .275, .078, dict(rot=-4)),
                  ('bandu', 'BANDU', '17171C', 'E8E4DA', u[0] + .025, .270, .075, dict(rot=2)),
                  ('tegn_og_spill', 'TEGN OG SPILL', 'BE2C35', 'F0E6DA', u[0] + .025, .185, .042),
                  ('puslespill', '500', 'DAD9D6', '37558F', u[0] + .030, .215, .045, dict(rot=-9, d=.20))])
    stack(G, H1, [('brun_eske', '', '8A7358', 'FFFFFF', u[1] + .030, .340, .046),
                  ('ryktet_gar', 'RYKTET GÅR', '2A2C70', 'EE8A5A', u[1] + .055, .290, .075, dict(front=.045)),
                  ('liten_bla', '', '7DB7DD', 'FFFFFF', u[1] + .110, .110, .020, dict(d=.12, rot=8, front=.05)),
                  ('liten_gul', '', 'D8CE8C', 'FFFFFF', u[1] + .070, .140, .022, dict(d=.10, rot=-5, front=.06))])
    stack(G, H2, [('stor_i_kjeften', 'STOR I KJEFTEN', 'D0633A', 'F6D9B0', u[1] + .025, .290, .072),
                  ('morkt_spill', '', '3A2A2A', 'FFFFFF', u[1] + .010, .330, .028, dict(rot=3)),
                  ('monopol', 'MONOPOL', '7DB692', 'B0243A', u[1] + .025, .290, .055),
                  ('sequence', 'SEQUENCE', '245043', '8FC0A8', u[1] + .015, .285, .040),
                  ('bezzerwizzer', 'BEZZERWIZZER', 'E4E1DC', 'B0673A', u[1] + .010, .290, .085, dict(size=.28))])
    # Gult spill på høykant
    x0 = c[1][1] - .108
    obs = [r.box('Spill_dummeste', (x0, x0 + .085), (.03, .30), (H2 + .0003, H2 + .290), ink('D9A528'), G, .0012)]
    t = [add_text(r, G, 'Spill_dummeste_tittel', 'DUMMESTE', 0, 0, .0296, .040, ink('3A2A16'), width=.185),
         add_text(r, G, 'Spill_dummeste_tittel2', 'NORGES', 0, .031, .0296, .016, ink('3A2A16'), width=.055)]
    move(t, Matrix.Translation((x0 + .040, 0, H2 + .155)) @ Matrix.Rotation(math.radians(90), 4, 'Y'))
    stack(G, H1, [('sort_eske', '', '14151C', 'FFFFFF', u[2] + .012, .395, .050),
                  ('fantasi', 'FANTASI', '1F4F9C', 'E6EEF6', u[2] + .012, .390, .105, dict(size=.4)),
                  ('gront_spill', '', '8FAE7C', 'FFFFFF', u[2] + .010, .390, .040),
                  ('blatt_spill', '', '235FA8', 'FFFFFF', u[2] + .012, .385, .062),
                  ('morkt_fantasyspill', '', '2B2733', 'FFFFFF', u[2] + .015, .385, .062)])
    stack(G, H2, [('electrolab', 'ELECTROLAB', '232C66', 'E8E8EE', u[2] + .006, .395, .066),
                  ('spillmagasin', 'SPILLMAGASIN', 'B02A4E', 'E8B83A', u[2] + .015, .385, .048),
                  ('trivial_pursuit', 'TRIVIAL PURSUIT', '43305E', 'E9E4EE', u[2] + .010, .390, .052),
                  ('spik_trappan', 'SPIK TRAPPAN', '3E6A78', 'EAF0F0', u[2] + .010, .390, .058),
                  ('gratt_spill', '', '8E8784', 'FFFFFF', u[2] + .012, .180, .072),])
    game(G, 'geni', 'GENI', '8E2440', 'E8D8DC', u[2] + .205, H2 + .224, .190, .072)
    place(G, before, -.775)

    G, c, before = shelf('Bokhylle', -2.155, (.465, .48, .49))
    rnd = random.Random(7)

    def books(name, x, z, items):
        for i, (col, th, h) in enumerate(items, 1):
            d = .135 + rnd.random() * .02
            r.box(f'Bok_{name}_{i:02d}', (x, x + th - .0006), (.035 + rnd.random() * .012, .035 + d), (z + .0003, z + h), ink(col), G, .0015)
            x += th
        return x

    books('oppe', c[0][0] + .010, H1, [('D9D5D0', .030, .235), ('2A262A', .026, .220), ('CFC8C2', .024, .225), ('A9B4B8', .046, .262),
                                      ('3C474F', .018, .230), ('8F9A9C', .016, .235), ('23272E', .022, .232), ('5F8494', .024, .262),
                                      ('3F7C99', .010, .235), ('7A2C3C', .032, .268)])
    x = books('nede', c[0][0] + .006, H2, [('8C8358', .026, .245), ('2B2E40', .020, .225), ('8E2738', .034, .232), ('231F22', .022, .240),
                                          ('2F2B2C', .020, .228), ('C2B49C', .034, .238), ('8E6D80', .012, .240)])
    lean = r.box('Bok_nede_skra', (x, x + .034), (.035, .175), (H2, H2 + .225), ink('B4714C'), G, .0015)
    piv = Vector((x + .034, 0, H2 + .0004))
    move([lean], Matrix.Translation(piv + Vector((.012, 0, 0))) @ Matrix.Rotation(math.radians(24), 4, 'Y') @ Matrix.Translation(-piv))
    books('midt', c[1][0] + .006, H2, [('26304A', .018, .225), ('1D1D20', .034, .232), ('27292B', .032, .236), ('2E3B38', .030, .238),
                                      ('4A3438', .028, .240), ('8A7C70', .014, .225), ('1F1D20', .034, .238)])
    # Innrammet bilde, lent mot vangen
    fx = c[1][0] + .030
    fr = [r.box('Bilderamme', (fx, fx + .200), (.10, .115), (H1, H1 + .250), mat('ramme_sort', '161416', .35), G, .002),
          r.box('Bilderamme_passepartout', (fx + .018, fx + .182), (.0985, .10), (H1 + .018, H1 + .232), mat('papir', 'E6E2DC', .8), G, 0),
          r.box('Bilderamme_bilde', (fx + .055, fx + .145), (.0975, .0985), (H1 + .085, H1 + .165), ink('6E6878'), G, 0)]
    piv = Vector((fx, .115, H1 + .001))
    move(fr, Matrix.Translation(piv) @ Matrix.Rotation(math.radians(-10), 4, 'X') @ Matrix.Translation(-piv + Vector((0, 0, .003))))
    a = c[2][0]
    r.box('Oppbevaringsboks', (a + .020, a + .320), (.03, .33), (H2 + .0003, H2 + .205), mat('boksstoff', 'A7A09C', .8), G, .006)
    r.box('Oppbevaringsboks_lokk', (a + .014, a + .326), (.024, .336), (H2 + .180, H2 + .245), mat('boksstoff'  , 'A7A09C'), G, .006)
    # Sammenrullet rød paraply oppå hylla
    ux, uy, uz = .10, .16, SHELF_H
    r.lathe('Paraply', (ux, uy, uz + .0185), (1, -.12, 0), [(.004, -.05), (.012, -.035), (.016, 0), (.018, .12), (.017, .25), (.012, .28)], ink('A81E3C'), G, 20)
    r.lathe('Paraply_band', (ux + .150, uy - .018, uz + .0185), (1, -.12, 0), [(.0181, 0), (.0181, .018)], ink('1A1A1C'), G, 20)
    r.lathe('Paraply_band2', (ux + .168, uy - .020, uz + .0185), (1, -.12, 0), [(.0181, 0), (.0181, .016)], ink('E6E2DC'), G, 20)
    place(G, before, -2.155)

    # --- Skrivebord -----------------------------------------------------------------------------
    G = 'Skrivebord'
    (x0, x1), (y0, y1), h = DESK_X, DESK_Y, DESK_H
    r.box('Skrivebord_plate', (x0, x1), (y0, y1), (h - .018, h), 'hvit_mobel', G, .0015)
    r.box('Skrivebord_sarg', (x0 + .004, x1 - .004), (y0 + .004, y1 - .004), (h - .102, h - .018), 'hvit_mobel', G, .001)
    r.box('Skrivebord_bunn', (x0, x1), (y0, y1), (h - .110, h - .102), 'hvit_mobel', G, .001)
    ym = (y0 + y1) / 2
    for i, x in enumerate((x1 - .10, x0 + .10), 1):
        paths = [[(x, ym + s * .150, h - .110), (x, ym + s * .205, .001)] for s in (-1, 1)]
        zc = .20
        yy = .150 + .055 * (1 - zc / (h - .110))
        paths.append([(x, ym - yy, zc), (x, ym + yy, zc)])
        add_wires(r, G, f'Skrivebord_bukk_{i}', paths, .0155, 14, 'hvit_mobel')
    r.box('Filtmatte', (x0 + .06, -.370), (y0 + .030, y1 - .022), (h, h + .003), 'filt', G, .001)
    ob = r.g.mesh('Stolunderlag', [(-1.25, -1.84, .0012), (-.385, -1.84, .0012)] +
                  [(-.385 - .06 + .06 * math.cos(t), -.845 - .06 + .06 * math.sin(t), .0012) for t in [i * math.pi / 16 for i in range(9)]] +
                  [(-1.25 + .06 + .06 * math.cos(t), -.845 - .06 + .06 * math.sin(t), .0012) for t in [math.pi / 2 + i * math.pi / 16 for i in range(9)]],
                  [tuple(range(20))], 'Hvit', G)
    if 'underlag' not in M:
        M['underlag'] = r.new_mat('Stolunderlag_plast', 'A08E84', .3)
        next(n for n in M['underlag'].node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Alpha'].default_value = .28
    r.setmat(ob, 'underlag')

    # --- Stol: vendt mot skrivebordet -----------------------------------------------------------------
    G = 'Stol'
    cx, w, ys = -.840, .450, -1.365                       # ys = forkant av ryggen ved setet
    r.box('Stol_sete', (cx - w / 2, cx + w / 2), (ys - .430, ys + .060), (.400, .490), 'stoff', G, .022)
    back = [r.box('Stol_rygg', (cx - w / 2, cx + w / 2), (0, .085), (0, .560), 'stoff', G, .020)]
    rows = [(.480, (-.09, .09)), (.385, (0,)), (.290, (-.09, .09)), (.195, (0,))]
    k = 0
    for z, xs in rows:
        for x in xs:
            k += 1
            back.append(r.lathe(f'Stol_knapp_{k}', (cx + x, .002, z), (0, -1, 0), [(.0125, 0), (.0115, .004), (.006, .0065)], 'stoff', G, 20))
    move(back, Matrix.Translation((0, ys, .450)) @ Matrix.Rotation(math.radians(-10), 4, 'X'))
    for i, (sx, y, dy) in enumerate(((-1, ys - .385, -.01), (1, ys - .385, -.01), (-1, ys + .020, .05), (1, ys + .020, .05)), 1):
        x = cx + sx * (w / 2 - .035)
        v = [(x + a * q, y + b * q + e, z) for z, q, e in ((.402, .019, 0), (.0015, .013, dy)) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
        r.setmat(r.g.mesh(f'Stol_ben_{i}', v, [(0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)], 'Hvit', G), 'morkt_tre')

    # --- Lysestaker ---------------------------------------------------------------------------------------
    G = 'Pynt'

    def candlestick(tag, px, py, pz, rot):
        def flat(name, pts, x, th, key):
            """Flat figur i YZ-planet."""
            return r.prism(name, pts, 'x', x - th / 2, x + th / 2, key, G, 0)
        obs = [r.lathe(f'{tag}_fot', (0, 0, 0), (0, 0, 1), [(.070, 0), (.071, .006), (.066, .012), (.058, .015), (.050, .021), (.020, .026), (.013, .034),
                                                       (.017, .060), (.018, .080), (.011, .112), (.010, .128), (.015, .136), (.015, .146), (.009, .150)], 'lakk_rod', G, 40)]
        gront, sort, hvit = ink('56683A'), ink('20261F'), ink('E9E2CC')
        for s in (-1, 1):
            # Arm: buet bånd som vokser utover og ender i en rund krøll
            ctr, n = [], 18
            for i in range(n + 1):
                q = i / n
                ctr.append((s * (.004 + .108 * q), .150 + .082 * math.sin(q * math.pi / 2), .007 + .013 * q))
            for lag, (key, extra, th) in enumerate(((sort, .0055, .010), (gront, 0, .0125))):
                up = [(y, z + ww + extra) for y, z, ww in ctr]
                dn = [(y, z - ww - extra) for y, z, ww in ctr]
                obs.append(flat(f'{tag}_arm{lag}_{"h" if s > 0 else "v"}', up + dn[::-1], 0, th, key))
                obs.append(r.lathe(f'{tag}_kroll{lag}_{"h" if s > 0 else "v"}', (-th / 2 - .0002, s * .114, .222), (1, 0, 0),
                                   [(.024 + extra, 0), (.024 + extra, th + .0004)], key, G, 28))
                L = [(0, .150), (.016, .185), (.017, .215), (.003, .252), (-.013, .215), (-.012, .185)]
                cc, ss = math.cos(s * .42), math.sin(s * .42)
                e = 1 + extra * 12
                obs.append(flat(f'{tag}_blad{lag}_{"h" if s > 0 else "v"}', [(s * .006 + (y * cc * e + (z - .150) * ss * e), .150 + (z - .150) * cc * e - y * ss * e) for y, z in L], 0, th, key))
            dots = []
            for y, z, ww in ctr[2::2]:
                dots.append((y, z - ww - .001))
            for i in range(9):
                t = -math.pi * .75 + i * math.pi / 5.2
                dots.append((s * (.114 + .0235 * math.cos(t)), .222 + .0235 * math.sin(t)))
            for i, (y, z) in enumerate(dots):
                obs.append(r.lathe(f'{tag}_prikk_{"h" if s > 0 else "v"}_{i}', (-.0072, y, z), (1, 0, 0), [(.0034, 0), (.0034, .0144)], hvit, G, 10))
        obs.append(r.lathe(f'{tag}_tulipan', (0, 0, .200), (0, 0, 1), [(.004, 0), (.015, .010), (.020, .026), (.017, .044), (.010, .058)], ink('6E1B26'), G, 24))
        for i in range(6):                                 # lyse kronblader malt på tulipanen
            t = i * math.pi / 3
            obs.append(r.lathe(f'{tag}_kronblad_{i}', (.0152 * math.cos(t), .0152 * math.sin(t), .208), (0, 0, 1), [(.001, 0), (.0045, .014), (.0035, .028), (.0005, .040)], ink('D9B7A4'), G, 8))
        for i, (y, z) in enumerate(((0, .256), (-.114, .243), (.114, .243)), 1):
            obs.append(r.lathe(f'{tag}_kopp_{i}', (0, y, z), (0, 0, 1), [(.008, 0), (.013, .004), (.012, .012), (.016, .022), (.016, .030), (.012, .031)], 'lakk_rod', G, 24))
            obs.append(r.lathe(f'{tag}_lys_{i}', (0, y, z + .028), (0, 0, 1), [(.0108, 0), (.0100, .10), (.0078, .225), (.0055, .238), (.001, .243)], 'lys_rod', G, 20))
            obs.append(r.lathe(f'{tag}_veke_{i}', (0, y, z + .270), (.35, .1, 1), [(.0010, 0), (.0008, .013)], hvit, G, 6))
        move(obs, Matrix.Translation((px, py, pz)) @ Matrix.Rotation(rot, 4, 'Z'))

    top = DESK_H + .0032
    candlestick('Lysestake_1', -.520, -1.620, top, math.radians(-8))
    candlestick('Lysestake_2', -.735, -1.665, top, math.radians(-8))

    # --- Plante -----------------------------------------------------------------------------------------------
    px, py, pz = -.295, -1.745, DESK_H + .0003
    r.lathe('Potte', (px, py, pz), (0, 0, 1), [(.060, 0), (.068, .006), (.073, .025), (.074, .150), (.072, .153), (.068, .150), (.067, .118), (.001, .118)], 'potte', G, 48)
    r.lathe('Potte_jord', (px, py, pz + .1185), (0, 0, 1), [(.0665, 0), (.0665, .004)], 'jord', G, 32)
    for s in (-1, 1):
        r.box(f'Potte_ore_{"h" if s > 0 else "v"}', (px + s * .073, px + s * .087), (py - .011, py + .011), (pz + .118, pz + .146), 'potte', G, .003)
    rnd = random.Random(11)
    lv, lf, grein = [], [], []

    def leaf(base, d, L):
        d = d.normalized()
        side = d.cross(Vector((0, 0, 1)))
        side = side.normalized() if side.length > .05 else Vector((1, 0, 0))
        nrm = side.cross(d)
        prof = [(0, .08), (.22, .30), (.50, .47), (.75, .48), (.93, .28), (1, .02)]
        b = len(lv)
        for q, ww in prof:
            cup = .10 * L * q * q
            for k in range(8):
                t = 2 * math.pi * k / 8
                lv.append(tuple(base + d * (q * L) + side * (math.cos(t) * ww * L * .62) + nrm * (math.sin(t) * ww * L * .09 + cup)))
        for i in range(len(prof) - 1):
            for k in range(8):
                j = (k + 1) % 8
                lf.append((b + i * 8 + k, b + i * 8 + j, b + (i + 1) * 8 + j, b + (i + 1) * 8 + k))
        lf.append(tuple(b + k for k in reversed(range(8))))
        lf.append(tuple(b + (len(prof) - 1) * 8 + k for k in range(8)))

    for ang, reach, hgt in ((.3, .085, .100), (1.7, .070, .145), (2.9, .095, .105), (4.2, .060, .165), (5.3, .085, .120)):
        a = Vector((px + .012 * math.cos(ang), py + .012 * math.sin(ang), pz + .120))
        mid = a + Vector((math.cos(ang) * reach * .55, math.sin(ang) * reach * .55, hgt * .45))
        end = a + Vector((math.cos(ang) * reach, math.sin(ang) * reach, hgt))
        grein.append([tuple(a), tuple((a + mid) / 2 + Vector((0, 0, -.004))), tuple(mid), tuple(end)])
        tips = [(end, Vector((math.cos(ang) * .5, math.sin(ang) * .5, 1)))]
        for s in (-1, 1):
            q = ang + s * .9
            e2 = mid + Vector((math.cos(q) * .035, math.sin(q) * .035, hgt * .32))
            grein.append([tuple(mid), tuple(e2)])
            tips.append((e2, Vector((math.cos(q), math.sin(q), .8))))
        for t, ax in tips:
            ax.normalize()
            o = ax.orthogonal().normalized()
            o2 = ax.cross(o)
            ph = rnd.random() * 6
            for i in range(11):
                th = ph + i * 2.4
                up = .15 + .10 * i
                leaf(t + ax * (.0025 * i - .010), o * math.cos(th) + o2 * math.sin(th) + ax * up, .040 + rnd.random() * .010 - .0016 * i)
    add_wires(r, G, 'Plante_grener', grein, .0040, 8, 'gren')
    r.smooth(r.setmat(r.g.mesh('Plante_blader', lv, lf, 'Hvit', G), 'blad'), 60)

    # --- Bordlampe og skinnveske innerst på bordet --------------------------------------------------------------
    lx, ly = -1.060, -1.775
    r.lathe('Bordlampe_fot', (lx, ly, top), (0, 0, 1), [(.075, 0), (.075, .008), (.068, .014), (.012, .018)], 'lampe', G, 40)
    add_wires(r, G, 'Bordlampe_stang', [[(lx, ly, top + .012), (lx, ly, top + .360), (lx + .004, ly + .003, top + .400), (lx + .016, ly + .010, top + .425)]], .0065, 12, 'lampe')
    r.lathe('Bordlampe_skjerm', (lx - .012, ly - .006, top + .490), (.42, .28, -1), [(.020, 0), (.030, .012), (.040, .055), (.066, .165), (.063, .165), (.028, .020)], 'lampe', G, 40)
    bag = [r.box('Skinnveske', (-.035, .035), (-.180, .180), (0, .265), 'skinn', G, .016),
           r.box('Skinnveske_lomme', (.034, .046), (-.150, .150), (.020, .165), 'skinn', G, .006),
           r.box('Skinnveske_glidelas', (.0345, .0365), (-.150, .150), (.200, .205), mat('messing', '8F7A55', .35, 1.0), G, 0)]
    for i, x in enumerate((-.018, .018)):
        pts = [(x, .070 * math.cos(math.pi * q / 14), .258 + .075 * math.sin(math.pi * q / 14)) for q in range(15)]
        bag.append(add_wires(r, G, f'Skinnveske_hank_{i + 1}', [pts], .0055, 10, 'skinn'))
    move(bag, Matrix.Translation((-1.310, -1.560, top)) @ Matrix.Rotation(math.radians(-8), 4, 'Y'))
