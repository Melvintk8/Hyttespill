"""Det svarte vinskapet: to soner, sju trehyller, to rader flasker i dybden, 96 plasser.

Kjøres ikke alene: build_loftstue_rom.py kaller build() og setter skapet på plass.

Lokale mål i meter: X mot høyre sett forfra, Y innover i skapet (Y=0 er fronten på kroppen), Z opp.
- 'Vinskap_svart'   tomt rotobjekt, alt annet er barn av dette
- 'Svart_dor'       origo i hengselen, åpnes med positiv rotasjon rundt Z
- 'Plass_svart_<hylle>_<foran|bak>_<nr>'
      hylle 1 er øverst, nr 1 er lengst til venstre. Hylle 7 har også 7-12, laget oppå 1-6.
Hver plass har origo i flaskens bunn, lokal Z mot halsen og lokal X opp (etikettsiden).
Flaskene foran har bunnen mot døra, flaskene bak har halsen mot døra, og halsene går mellom hverandre.
"""
import math
import bpy
from mathutils import Vector, Matrix
from build_vinskap_samsung import BOT_R, BOT_L, add_text, rounded

GROUP = 'Vinskap_svart'
W2, H, D = .2875, 1.010, .580                   # kropp uten dør
IN_X, IN_BACK, IN_BOT, IN_TOP = .2565, .558, .045, .973
BAR_TOP = (.825, .715, .605, .450, .364, .2765, .095)      # overkant trefront, beregnet fra bildene
BAR_H, BAR_X = .026, .246
SEAT = .014                                     # flaskene ligger så mye lavere enn overkanten av trefronten
PITCH, SHIFT = .079, .01975
Y_FRONT, Y_BACK = .036, .556                    # flaskebunnene i fremre og bakre rad
DOOR_F, DOOR_B = -.052, -.008
DOOR_X, DOOR_Z = .289, (.022, 1.005)
HINGE = (.272, -.032)


def slots():
    """[(navn, hylle, rad, lag, nr, bunnposisjon, retning mot halsen)]"""
    out = []
    dz = math.sqrt((2 * BOT_R + .0006) ** 2 - (2 * SHIFT) ** 2)
    for s, top in enumerate(BAR_TOP, 1):
        z = top - SEAT + BOT_R + .0004
        for row, y, d in (('foran', Y_FRONT, 1), ('bak', Y_BACK, -1)):
            for layer in range(2 if s == 7 else 1):
                shift = SHIFT * (-d if layer == 0 else d)
                for p in range(6):
                    nr = layer * 6 + p + 1
                    out.append((f'Plass_svart_{s}_{row}_{nr}', str(s), row, layer + 1, nr,
                                ((p - 2.5) * PITCH + shift, y, z + layer * dz), (0, d, 0)))
    return out


def build(r, location, angle):
    """r = modulen build_loftstue_rom (materialer og hjelpere)."""
    G, M = GROUP, r.MAT
    M.setdefault('v_kropp', r.new_mat('Vinskap_svart', '0C0C0D', .5))
    M.setdefault('v_blank', r.new_mat('Vinskap_svart_blank', '0B0A0C', .08))
    M.setdefault('v_inne', r.new_mat('Vinskap_svart_innside', '09090A', .35))
    M.setdefault('bok', r.new_mat('Hylle_bok', 'DDB48C', .42))
    M.setdefault('bok_mork', r.new_mat('Hylle_bok_sprosse', 'A5774F', .55))
    M.setdefault('knapp', r.new_mat('Knapp_metall', 'D9D6D0', .22, 1.0))
    M.setdefault('v_led', r.new_mat('Vinskap_display', '2F7BFF', .5, emit=3.0))
    M.setdefault('v_vindu', r.new_mat('Vinskap_displayvindu', '15171C', .1))
    M.setdefault('s_tekst', r.new_mat('Symboltekst', 'DDDDDD', .5))
    glass = r.new_mat('Vinskap_svart_glass', '35383A', .03)
    next(n for n in glass.node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Alpha'].default_value = .22
    M['v_glass'] = glass
    before = set(bpy.data.objects)
    door = []

    # --- Kropp -------------------------------------------------------------------------
    for k, n in ((-1, 'venstre'), (1, 'hoyre')):
        r.box(f'Svart_side_{n}', (k * IN_X, k * W2), (0, D), (.018, H), 'v_kropp', G)
        for i, top in enumerate(BAR_TOP, 1):
            r.box(f'Svart_skinne_{i}_{n}', (k * .2475, k * IN_X), (.03, .54), (top - .026, top - .016), 'v_inne', G, .001)
        for y in (.05, .52):
            r.lathe(f'Svart_fot_{n}_{"foran" if y < .1 else "bak"}', (k * .24, y, .0185), (0, 0, -1),
                    [(.015, 0), (.018, .0182)], 'v_kropp', G, 16)
    r.box('Svart_topp', (-IN_X, IN_X), (0, D), (IN_TOP, H), 'v_kropp', G)
    r.box('Svart_bunn', (-IN_X, IN_X), (0, D), (.018, IN_BOT), 'v_kropp', G)
    r.box('Svart_bakvegg', (-IN_X, IN_X), (IN_BACK, D), (IN_BOT, IN_TOP), 'v_inne', G, 0)
    r.box('Svart_skille', (-IN_X, IN_X), (.012, IN_BACK), (.522, .568), 'v_inne', G, .001)
    for tag, z0, z1 in (('oppe', .922, .973), ('nede', .522, .568)):
        r.box(f'Svart_panel_{tag}', (-IN_X, IN_X), (.004, .012), (z0, z1), 'v_blank', G, .001)
        z = .946 if tag == 'oppe' else .547
        for i, x in enumerate((-.073, -.043, .034, .063), 1):
            r.lathe(f'Svart_knapp_{tag}_{i}', (x, .0042, z), (0, -1, 0),
                    [(.0074, 0), (.0072, .0025), (.0055, .0042), (.0025, .0050)], 'knapp', G, 24)
        r.box(f'Svart_display_{tag}', (-.021, .010), (.0034, .0042), (z - .009, z + .009), 'v_vindu', G, 0)
        # Viser 9 grader, som på bildene
        x0, zb, w, h, t = -.0045, z - .0065, .0062, .0135, .00065
        for q, X, Z in (('a', (0, w), (h - t, h + t)), ('g', (0, w), (h / 2 - t, h / 2 + t)), ('d', (0, w), (-t, t)),
                        ('f', (-t, t), (h / 2, h)), ('b', (w - t, w + t), (h / 2, h)), ('c', (w - t, w + t), (0, h / 2))):
            r.box(f'Svart_siffer_{tag}_{q}', (x0 + X[0], x0 + X[1]), (.0028, .0034), (zb + Z[0], zb + Z[1]), 'v_led', G, 0)
        add_text(r, G, f'Svart_grader_{tag}', '°', x0 + w + .0028, z + .0035, .0030, .008, 'v_led')
        zs = z - .0145
        for i, x, d in ((1, -.073, 1), (2, -.043, -1)):
            r.setmat(r.g.mesh(f'Svart_symbol_{tag}_{i}', [(x - .0022, .0038, zs - d * .0016), (x + .0022, .0038, zs - d * .0016), (x, .0038, zs + d * .0020)],
                     [(0, 1, 2)], 'Hvit', G), 's_tekst')
        for i, x in ((3, .034), (4, .063)):              # lys- og av/på-symbol
            r.lathe(f'Svart_symbol_{tag}_{i}', (x, .0040, zs), (0, -1, 0), [(.0021, 0), (.0021, .0002), (.0016, .0002), (.0016, 0)], 's_tekst', G, 20)
            r.box(f'Svart_symbol_{tag}_{i}_strek', (x - .0003, x + .0003), (.0035, .0040),
                  (zs + .0004, zs + .0032) if i == 4 else (zs - .0034, zs - .0021), 's_tekst', G, 0)
    r.box('Svart_laasetunge', (-.209, -.179), (-.045, .02), (.0125, .0175), 'v_kropp', G, .001)
    r.box('Svart_hengselfeste', (.235, .287), (-.050, .040), (H, H + .014), 'v_kropp', G, .004)

    # --- Hyller: trefront og sprosser ------------------------------------------------------
    parts = [((-BAR_X, BAR_X), (.010, .030), (-BAR_H, 0), 'bok', .004)]
    parts += [((k * .205, k * .225), (.030, .545), (-SEAT - .008, -SEAT - .0045), 'bok_mork', .0005) for k in (-1, 1)]
    parts += [((-BAR_X, BAR_X), (y, y + .030), (-SEAT - .0045, -SEAT), 'bok_mork', .001) for y in (.045, .125, .215, .350, .440, .515)]
    first = []
    for i, top in enumerate(BAR_TOP, 1):
        for j, (X, Y, Z, key, bv) in enumerate(parts):
            name = f'Svart_hylle_{i}' + ('_front' if j == 0 else f'_del{j}')
            if i == 1:
                ob = r.box(name, X, Y, Z, key, G, bv)
                first.append(ob)
            else:                                        # samme mesh på alle hyllene
                ob = bpy.data.objects.new(name, first[j].data)
                r.g.coll(G).objects.link(ob)
                r.bevel(ob, bv)
            ob.location.z = top

    # --- Dør --------------------------------------------------------------------------------
    f, b = DOOR_F, DOOR_B
    gx, g0, g1 = .237, .090, .954
    z0, z1 = DOOR_Z
    for tag, X, Z in (('venstre', (-DOOR_X, -gx), (z0, z1)), ('hoyre', (gx, DOOR_X), (z0, z1)),
                      ('topp', (-gx, gx), (g1, z1)), ('bunn', (-gx, gx), (z0, g0))):
        door.append(r.box(f'Svart_dor_blank_{tag}', X, (f, f + .004), Z, 'v_blank', G, 0))
        door.append(r.box(f'Svart_dor_ramme_{tag}', X, (f + .004, b), Z, 'v_kropp', G, 0))
    door.append(r.box('Svart_dor_glass', (-gx, gx), (f + .001, f + .004), (g0, g1), 'v_glass', G, 0))
    door.append(r.lathe('Svart_dor_laas', (-.180, f, .055), (0, -1, 0), [(.0085, 0), (.0085, .002), (.0070, .003)], 'knapp', G, 24))
    door.append(r.lathe('Svart_dor_laas_hull', (-.180, f - .003, .055), (0, -1, 0), [(.0028, 0), (.0028, .0003)], 'v_inne', G, 16))
    door.append(r.box('Svart_dor_beslag', (.195, .262), (f + .004, b - .004), (.017, .022), 'knapp', G, .001))
    # Buet håndtak: ytre og indre bue i YZ-planet
    n, h0, h1 = 24, .335, .782
    arc = lambda t, sag, e: (f - sag * math.sin(math.pi * t), h0 + e + (h1 - h0 - 2 * e) * t)
    poly = [arc(i / n, .062, 0) for i in range(n + 1)] + [arc(1 - i / n, .040, .034) for i in range(n + 1)]
    m = len(poly)
    hx = (-.268, -.246)
    faces = []
    for k in range(n):                                   # endeflatene deles i firkanter mellom buene
        a0, a1, c0, c1 = k, k + 1, m - 1 - k, m - 2 - k
        faces += [(a0, a1, c1, c0), (m + a0, m + c0, m + c1, m + a1)]
    faces += [(i, (i + 1) % m, m + (i + 1) % m, m + i) for i in range(m)]
    ob = r.g.mesh('Svart_dor_haandtak', [(hx[0], y, z) for y, z in poly] + [(hx[1], y, z) for y, z in poly], faces, 'Hvit', G)
    door.append(r.bevel(r.smooth(r.setmat(ob, 'v_kropp'), 35), .002))

    # --- Rotobjekt, dørhengsel, plasser ------------------------------------------------------
    def empty(name, loc, size, kind='PLAIN_AXES'):
        o = bpy.data.objects.new(name, None)
        o.empty_display_size, o.empty_display_type, o.location = size, kind, loc
        r.g.coll(G).objects.link(o)
        return o

    piv = empty('Svart_dor', (*HINGE, 0), .05)
    for ob in door:
        ob.data.transform(Matrix.Translation((-HINGE[0], -HINGE[1], 0)))
        ob.parent = piv
    for name, shelf, row, layer, nr, pos, ax in slots():
        ob = empty(name, pos, .03, 'SINGLE_ARROW')
        zax, xax = Vector(ax), Vector((0, 0, 1))
        ob.rotation_euler = Matrix((xax, zax.cross(xax), zax)).transposed().to_euler()
        ob['skap'], ob['hylle'], ob['rad'], ob['lag'], ob['plass'] = 'svart', shelf, row, layer, nr
    root = empty('Vinskap_svart', (0, 0, 0), .1)
    for ob in set(bpy.data.objects) - before:
        if ob is not root and ob.parent is None:
            ob.parent = root
    root.location, root.rotation_euler = location, (0, 0, angle)
    return root


def copy(r, root, tag, location, angle):
    """Et likt skap et annet sted, med egne navn på delene og plassene. Deler mesh med det første."""
    new = {}
    for o in [root] + list(root.children_recursive):
        c = o.copy()
        c.name = o.name.replace('svart', tag).replace('Svart', tag.capitalize())
        if 'skap' in c:
            c['skap'] = tag
        r.g.coll('Vinskap_' + tag).objects.link(c)
        new[o] = c
    for o, c in new.items():
        if o.parent in new:
            c.parent = new[o.parent]
            c.matrix_parent_inverse = o.matrix_parent_inverse.copy()
    new[root].location, new[root].rotation_euler = location, (0, 0, angle)
    return new[root]
