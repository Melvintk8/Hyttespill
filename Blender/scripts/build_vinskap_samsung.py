"""Samsung-vinskapet (RW33EBSS) med dør, fem trådhyller, bunnkurv og 33 flaskeplasser.

Kjøres ikke alene: build_loftstue_rom.py kaller build() og setter skapet på plass.

Lokale mål i meter: X mot høyre sett forfra, Y innover i skapet (Y=0 er fronten på kroppen), Z opp.
- 'Vinskap_samsung'       tomt rotobjekt, alt annet er barn av dette
- 'Samsung_dor'           origo i hengselen, åpnes med rotasjon rundt Z fra 0 til +90 grader
- 'Plass_samsung_<hylle>_<nr>'  hylle 1 er øverst, nr 1 er lengst til venstre
- 'Plass_samsung_bunn_<nr>'     1-4 nederste lag forfra og bakover, 5-8 laget oppå
Hver plass har origo i flaskens bunn og lokal Z mot flaskehalsen.
"""
import math
import bpy
import bmesh
from mathutils import Vector, Matrix

GROUP = 'Vinskap_samsung'
W2, H, D = .2525, .85, .50                 # halv bredde, høyde og dybde på kroppen uten dør
IN_X, IN_TOP, IN_BOT, IN_BACK = .228, .787, .030, .445
SHELF_Z = (.704, .607, .518, .429, .343)   # beregnet fra bildene
PITCH, AMP, WIRE = .084, .006, .0017
WAVE_Y = (.045, .130, .215, .300, .385)
BOT_R, BOT_L = .0375, .300                 # standard bordeauxflaske
DOOR_F, DOOR_B = -.055, -.008
HINGE = (.2355, -.030)
BASKET_Z = .040


def wave(x):
    return -AMP * math.cos(2 * math.pi * x / PITCH)


def rest_height():
    """Høyden på flaskens midtakse over hyllens nullnivå når den hviler på bølgetråden."""
    r = BOT_R + WIRE
    xs = [i * r / 400 for i in range(400)]
    return max(wave(x) + math.sqrt(r * r - x * x) for x in xs)


def slots():
    """[(navn, hylle, nr, posisjon for flaskebunn, retning mot halsen)]"""
    out = []
    dz = rest_height() + .0004
    for s, z in enumerate(SHELF_Z, 1):
        for p in range(5):
            out.append((f'Plass_samsung_{s}_{p + 1}', str(s), p + 1, ((p - 2) * PITCH, .338, z + dz), (0, -1, 0)))
    z1 = BASKET_Z + WIRE + BOT_R + .0004
    z2 = z1 + math.sqrt((2 * BOT_R + .0006) ** 2 - .04 ** 2)
    for i in range(8):
        y = .092 + (i % 4) * .080 + (.040 if i > 3 else 0)
        out.append((f'Plass_samsung_bunn_{i + 1}', 'bunn', i + 1, (-.200, y, z2 if i > 3 else z1), (1, 0, 0)))
    return out


def add_text(r, G, name, s, x, z, y, size, key, align='CENTER', width=None):
    cu = bpy.data.curves.new('tmp', 'FONT')
    cu.body, cu.size, cu.align_x, cu.align_y, cu.resolution_u = s, size, align, 'CENTER', 3
    cu.space_line = .8
    cu.offset = .0005 if name.endswith('logo') else 0
    tmp = bpy.data.objects.new('tmp', cu)
    bpy.context.scene.collection.objects.link(tmp)
    bpy.context.view_layer.update()
    me = bpy.data.meshes.new_from_object(tmp.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    bpy.data.objects.remove(tmp, do_unlink=True)
    xs = [q.co.x for q in me.vertices]
    k = width / (max(xs) - min(xs)) if width else 1
    for q in me.vertices:
        q.co = (x + q.co.x * k, y, z + q.co.y)
    me.name = name
    ob = bpy.data.objects.new(name, me)
    r.g.coll(G).objects.link(ob)
    return r.setmat(ob, key)


def rounded(poly, idx, rad, n=6):
    """Runder av hjørnene med indeks i idx."""
    out = []
    for i, p in enumerate(poly):
        if i not in idx:
            out.append(p)
            continue
        p, a, b = Vector(p), Vector(poly[i - 1]), Vector(poly[(i + 1) % len(poly)])
        p0, p1 = p + (a - p).normalized() * rad, p + (b - p).normalized() * rad
        for k in range(n + 1):
            t = k / n
            out.append(tuple((1 - t) ** 2 * p0 + 2 * t * (1 - t) * p + t * t * p1))
    return out


def add_wires(r, G, name, paths, rad=WIRE, sides=6, key='trad'):
    """Tråder som ett mesh. Åpne polylinjer med tverrsnitt som følger banen."""
    v, f = [], []
    for path in paths:
        pts = [Vector(p) for p in path]
        base = len(v)
        ref = None
        for i, p in enumerate(pts):
            t = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
            if ref is None:
                ref = t.orthogonal().normalized()
            ref = (ref - t * ref.dot(t)).normalized()
            b = t.cross(ref)
            for k in range(sides):
                a = 2 * math.pi * k / sides
                v.append(tuple(p + rad * (math.cos(a) * ref + math.sin(a) * b)))
        for i in range(len(pts) - 1):
            for k in range(sides):
                j = (k + 1) % sides
                f.append((base + i * sides + k, base + i * sides + j, base + (i + 1) * sides + j, base + (i + 1) * sides + k))
        f.append(tuple(base + k for k in range(sides)))
        f.append(tuple(base + (len(pts) - 1) * sides + k for k in range(sides)))
    return r.smooth(r.setmat(r.g.mesh(name, v, f, 'Hvit', G), key), 60)


def build(r, location, angle):
    """r = modulen build_loftstue_rom (materialer og hjelpere)."""
    G = GROUP
    M = r.MAT
    M.setdefault('s_svart', r.new_mat('Samsung_svart', '0E0E10', .22))
    M.setdefault('s_side', r.new_mat('Samsung_side', '171617', .45))
    M.setdefault('s_inne', r.new_mat('Samsung_innside', '08080A', .18))
    M.setdefault('s_stal', r.new_mat('Samsung_borstet_stal', 'BDBAB7', .32, 1.0))
    M.setdefault('trad', r.new_mat('Trad_krom', 'D8D6D2', .16, 1.0))
    M.setdefault('s_tekst', r.new_mat('Samsung_tekst', 'DDDDDD', .5))
    M.setdefault('s_led', r.new_mat('Samsung_display', '12E61A', .5, emit=1.6))
    glass = r.new_mat('Samsung_glass', '3A3835', .03)
    next(n for n in glass.node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Alpha'].default_value = .22
    M['s_glass'] = glass
    before = set(bpy.data.objects)
    door = []

    def wires(*a, **k):
        return add_wires(r, G, *a, **k)

    def text(*a, **k):
        return add_text(r, G, *a, **k)

    # --- Kropp -------------------------------------------------------------------------
    for k, n in ((-1, 'venstre'), (1, 'hoyre')):
        r.box(f'Samsung_side_{n}', (k * IN_X, k * W2), (.004, D), (.012, .806), 's_side', G)
        r.box(f'Samsung_ramme_{n}', (k * IN_X, k * W2), (0, .004), (.012, .806), 's_svart', G, 0)
        for s, z in enumerate(SHELF_Z, 1):
            r.box(f'Samsung_skinne_{s}_{n}', (k * (IN_X - .012), k * IN_X), (.03, .425), (z - .009, z - .0025), 's_inne', G, .001)
        for y in (.04, .46):
            r.lathe(f'Samsung_fot_{n}_{"foran" if y < .1 else "bak"}', (k * .215, y, .0125), (0, 0, -1),
                    [(.014, 0), (.016, .0122)], 's_svart', G, 16)
        r.box(f'Samsung_innside_{n}', (k * (IN_X - .0015), k * IN_X), (.003, IN_BACK), (IN_BOT, IN_TOP), 's_inne', G, 0)
    r.box('Samsung_topp', (-W2, W2), (0, D), (.806, H), 's_svart', G, .003)
    r.box('Samsung_innertak', (-IN_X, IN_X), (0, IN_BACK), (IN_TOP, .806), 's_inne', G, 0)
    r.box('Samsung_bunn', (-IN_X, IN_X), (0, D), (.012, IN_BOT), 's_inne', G, 0)
    r.box('Samsung_bakvegg', (-IN_X, IN_X), (IN_BACK, D), (IN_BOT, .806), 's_inne', G, 0)
    # Betjeningspanel
    r.prism('Samsung_panel', rounded([(-.178, .846), (.178, .846), (.178, .809), (-.178, .809)], (2, 3), .014),
            'y', -.044, 0, 's_svart', G, .003)
    fy = -.0444
    for i, (x, t) in enumerate(((-.076, 'Light\nOn/Off'), (-.053, 'Lock'), (.035, 'Temp.\nDown'), (.059, 'Temp.\nUp')), 1):
        r.lathe(f'Samsung_knapp_{i}', (x, -.0438, .8245), (0, -1, 0), [(.0052, 0), (.0050, .0008), (.0040, .0012)], 's_side', G, 20)
        text(f'Samsung_knappetekst_{i}', t, x, .8375, fy, .0052, 's_tekst')
    r.box('Samsung_w', (-.0315, -.0245), (-.0436, -.0444), (.8215, .8285), 's_led', G, 0)
    text('Samsung_w_tekst', 'W', -.028, .825, -.0446, .0065, 's_svart')
    text('Samsung_grader', '°C', .0165, .8215, fy, .0055, 's_led')
    seg = {'a': (0, 1, 'h'), 'g': (0, .5, 'h'), 'd': (0, 0, 'h'), 'f': (0, .75, 'v'), 'b': (1, .75, 'v'), 'e': (0, .25, 'v'), 'c': (1, .25, 'v')}
    sw, sh, th = .0065, .0145, .0009
    for d, (x0, on) in enumerate(((-.0065, 'bc'), (.0045, 'abged')), 1):     # viser 12 som på bildene
        for q in on:
            a, b, o = seg[q]
            cx, cz = x0 + a * sw, .8175 + b * sh
            if o == 'h':
                X, Z = (x0 + .0009, x0 + sw - .0009), (cz - th, cz + th)
            else:
                X, Z = (cx - th, cx + th), (cz - sh / 4 + .0007, cz + sh / 4 - .0007)
            r.box(f'Samsung_siffer_{d}_{q}', X, (-.0436, -.0444), Z, 's_led', G, 0)
    r.box('Samsung_laasetunge', (.004, .034), (-.030, .002), (.0070, .0110), 's_svart', G, .001)

    # --- Hyller ------------------------------------------------------------------------
    n = 40
    e = .212
    paths = [[(-e + 2 * e * i / n, y, wave(-e + 2 * e * i / n)) for i in range(n + 1)] for y in WAVE_Y]
    for x in (-e, e):
        paths.append([(x, WAVE_Y[0], wave(x)), (x, .418, wave(x)), (x, .424, wave(x) + .028)])
    paths.append([(-e, .424, wave(e) + .028), (e, .424, wave(e) + .028)])
    first = None
    for s, z in enumerate(SHELF_Z, 1):
        if first is None:
            ob = first = wires(f'Samsung_hylle_{s}', paths)
        else:
            ob = bpy.data.objects.new(f'Samsung_hylle_{s}', first.data)
            r.g.coll(G).objects.link(ob)
        ob.location.z = z

    # --- Bunnkurv ----------------------------------------------------------------------
    b0, b1, y0, y1, x1 = BASKET_Z, .122, .046, .430, .214
    p = [[(-x1, y, b0), (x1, y, b0)] for y in (y0, .142, .238, .334, y1)]
    p += [[(x, y0, b0 - .0034), (x, y1, b0 - .0034)] for x in (-.128, -.043, .043, .128)]
    p += [[(-x1, y0, b1), (x1, y0, b1)]]
    for k in (-1, 1):
        p.append([(k * x1, y0, b1 + .030), (k * x1, y0, b0), (k * x1, y1, b0), (k * x1, y1, b1 + .030)])
        c = k * .088
        p.append([(c - .043, y0 - .0034, b0), (c - .043, y0 - .0034, b1 + .014), (c - .038, y0 - .0034, b1 + .019),
                  (c + .038, y0 - .0034, b1 + .019), (c + .043, y0 - .0034, b1 + .014), (c + .043, y0 - .0034, b0)])
    wires('Samsung_bunnkurv', p)

    # --- Dør ---------------------------------------------------------------------------
    f, b = DOOR_F, DOOR_B
    X1 = .2555
    for k, nme in ((-1, 'venstre'), (1, 'hoyre')):
        poly = rounded([(k * .211, f), (k * X1, f), (k * X1, b), (k * .211, b)], (1,), .008)
        m = len(poly)
        o = r.g.mesh(f'Samsung_dor_stal_{nme}', [(x, y, .012) for x, y in poly] + [(x, y, .847) for x, y in poly],
                     [tuple(range(m)), tuple(range(m, 2 * m))] + [(i, (i + 1) % m, m + (i + 1) % m, m + i) for i in range(m)], 'Hvit', G)
        door.append(r.smooth(r.setmat(o, 's_stal'), 30))
        door.append(r.box(f'Samsung_dor_horn_{nme}', (k * .188, k * .211), (f + .003, b), (.800, .847), 's_svart', G, .002))
        door.append(r.box(f'Samsung_dor_lokk_{nme}', (k * .188, k * X1), (f + .001, b), (.847, .850), 's_svart', G, .001))
        door.append(r.box(f'Samsung_dor_karm_{nme}', (k * .196, k * .211), (f + .005, b), (.080, .768), 's_svart', G, .001))
    door.append(r.box('Samsung_dor_topp', (-.211, .211), (f + .003, b), (.768, .800), 's_svart', G, .002))
    door.append(r.box('Samsung_dor_bunn', (-.211, .211), (f + .003, b), (.014, .080), 's_svart', G, .002))
    door.append(r.box('Samsung_dor_glass', (-.196, .196), (f + .005, f + .010), (.080, .768), 's_glass', G, 0))
    door.append(text('Samsung_dor_logo', 'SAMSUNG', 0, .682, f + .0046, .0155, 's_tekst', width=.067))
    door.append(r.box('Samsung_dor_laas', (-.004, .018), (f + .002, f + .006), (.020, .038), 's_side', G, .002))

    # --- Rotobjekt, dørhengsel, plasser -----------------------------------------------
    def empty(name, loc, size, kind='PLAIN_AXES'):
        ob = bpy.data.objects.new(name, None)
        ob.empty_display_size, ob.empty_display_type, ob.location = size, kind, loc
        r.g.coll(G).objects.link(ob)
        return ob

    piv = empty('Samsung_dor', (*HINGE, 0), .05)
    for ob in door:
        ob.data.transform(Matrix.Translation((-HINGE[0], -HINGE[1], 0)))
        ob.parent = piv
    for name, shelf, nr, pos, ax in slots():
        ob = empty(name, pos, .03, 'SINGLE_ARROW')
        ob.rotation_euler = Vector((0, 0, 1)).rotation_difference(Vector(ax)).to_euler()
        ob['skap'], ob['hylle'], ob['plass'] = 'samsung', shelf, nr
    root = empty('Vinskap_samsung', (0, 0, 0), .1)
    for ob in set(bpy.data.objects) - before:
        if ob is not root and ob.parent is None:
            ob.parent = root
    root.location, root.rotation_euler = location, (0, 0, angle)
    return root


# --- Flaske ----------------------------------------------------------------------------
def bottle_mesh(r):
    """Nøytral flaske med tre materialplasser: 0 glass, 1 kapsel, 2 etikett. Origo i bunnen, Z mot halsen."""
    if 'Flaske_bordeaux' in bpy.data.meshes:
        return bpy.data.meshes['Flaske_bordeaux']
    R = BOT_R
    prof = [(0, .012, 0), (.020, .008, 0), (.030, .001, 0), (R - .002, .001, 0), (R, .004, 0), (R, .055, 0), (R, .055, 2), (R, .145, 2),
            (R, .145, 0), (R, .188, 0), (R - .003, .199, 0), (.028, .211, 0), (.019, .222, 0), (.0150, .234, 0),
            (.0148, .245, 0), (.0152, .245, 1), (.0152, .284, 1), (.0154, .285, 1), (.0154, .298, 1), (.0142, BOT_L, 1), (0, BOT_L, 1)]
    seg = 28
    v, f, mt = [], [], []
    for rad, z, _ in prof:
        v += [(rad * math.cos(2 * math.pi * i / seg), rad * math.sin(2 * math.pi * i / seg), z) for i in range(seg)]
    for k in range(len(prof) - 1):
        for i in range(seg):
            j = (i + 1) % seg
            f.append((k * seg + i, k * seg + j, (k + 1) * seg + j, (k + 1) * seg + i))
            lab = prof[k][2] if prof[k][2] == prof[k + 1][2] else 0
            # etiketten dekker litt over halve omkretsen
            mt.append(0 if lab == 2 and not (i < seg * .30 or i >= seg * .70) else lab)
    me = bpy.data.meshes.new('Flaske_bordeaux')
    me.from_pydata(v, [], f)
    bm = bmesh.new()
    bm.from_mesh(me)
    for face, q in zip(bm.faces, mt):
        face.material_index = q
        face.smooth = True
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()
    me.set_sharp_from_angle(angle=math.radians(35))
    return me


def sample_bottles(r, root, group='Eksempelflasker'):
    """Nøytrale flasker på alle plasser. Bare for å vise og kontrollere plassene, ikke dere sin samling."""
    M = r.MAT
    M.setdefault('fl_glass', r.new_mat('Flaske_glass', '0B0F0A', .06))
    M.setdefault('fl_etikett', r.new_mat('Flaske_etikett', 'E9E3D6', .7))
    for n, c in (('rod', '8E1B27'), ('gull', 'A98443'), ('hvit', 'DEDCD6'), ('sort', '17171A')):
        M.setdefault('fl_' + n, r.new_mat('Kapsel_' + n, c, .35))
    me = bottle_mesh(r)
    if not me.materials:
        for k in ('fl_glass', 'fl_rod', 'fl_etikett'):
            me.materials.append(M[k])
    colors = {'1': 'gull', '3': 'sort', '4': 'hvit'}
    for s in [o for o in root.children if o.name.startswith('Plass_')]:
        ob = bpy.data.objects.new(s.name.replace('Plass_', 'Eksempelflaske_'), me)
        r.g.coll(group).objects.link(ob)
        ob.parent = s
        ob.material_slots[1].link = 'OBJECT'
        ob.material_slots[1].material = M['fl_' + colors.get(s['hylle'], 'rod')]
        if s['hylle'] == 'bunn':
            ob.rotation_euler.z = math.radians(-135)       # etikettene peker opp og fram, som på bildene
