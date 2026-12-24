"""Bygger høyre hånd med genserarm, og eksporterer den til Assets/Loftstue/Modeller/Hand.fbx.

  /Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup -P Blender/scripts/build_hender.py

Hvilestillingen er avslappet. Formnøkkelen Grep lukker hånden om en vinflaske, og Strekk retter ut fingrene.
Venstre hånd er den samme, speilvendt i Unity. Akser her: fingrene langs +Y, tommelen mot -X, håndflaten mot -Z.
"""
import os
import sys
import bpy
import numpy as np
import openvdb

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
MODELS, TEX = (os.path.join(ROOT, 'Assets', 'Loftstue', d) for d in ('Modeller', 'Teksturer'))
VOX = .0016
FLASKE_R = .0375
bpy.ops.wm.read_factory_settings(use_empty=True)
A = np.array

# Knoke, lengder og radier for hver finger. Første ledd peker litt utover.
FINGRE = {
    'peke': dict(rot=(-.031, .094, .001), len=(.043, .026, .023), r=(.0098, .0086, .0078, .0066), ut=-.07),
    'lang': dict(rot=(-.009, .099, .003), len=(.047, .030, .024), r=(.0099, .0087, .0079, .0067), ut=-.01),
    'ring': dict(rot=(.013, .095, .001), len=(.043, .028, .024), r=(.0094, .0082, .0075, .0063), ut=.05),
    'lille': dict(rot=(.033, .085, -.003), len=(.033, .021, .021), r=(.0083, .0072, .0066, .0056), ut=.13),
}
TOMMEL = dict(p=[A((-.018, .022, -.010)), A((-.045, .056, -.020)), A((-.062, .087, -.024)), A((-.070, .114, -.024))], r=(.0165, .0118, .0104, .0078))


def rot(akse, v):
    a = A(akse, float) / np.linalg.norm(akse)
    K = A([[0, -a[2], a[1]], [a[2], 0, -a[0]], [-a[1], a[0], 0]])
    return np.eye(3) + np.sin(v) * K + (1 - np.cos(v)) * K @ K


kjeder = {}
for n, f in FINGRE.items():
    d = A((np.sin(f['ut']), np.cos(f['ut']), 0))
    p = [A(f['rot'])]
    for l in f['len']:
        p.append(p[-1] + d * l)
    kjeder[n] = dict(p=p, r=f['r'], akse=np.cross((0, 0, 1), d))
kjeder['tommel'] = dict(p=TOMMEL['p'], r=TOMMEL['r'], akse=A((.55, .25, -.80)))


# --- Formen som avstandsfelt --------------------------------------------------------------
def kapsel(P, a, b, ra, rb):
    ab = b - a
    t = np.clip(((P - a) @ ab) / (ab @ ab), 0, 1)
    return np.linalg.norm(P - a - t[..., None] * ab, axis=-1) - (ra + (rb - ra) * t)


def ellipsoide(P, c, r):
    q = (P - A(c)) / A(r)
    k = np.linalg.norm(q, axis=-1)
    return (k - 1) * min(r) * np.clip(k, .6, 1.6) ** .3


def smin(a, b, k):
    h = np.clip(.5 + .5 * (b - a) / k, 0, 1)
    return b + (a - b) * h - k * h * (1 - h)


def finger(P, k):
    d = None
    for i in range(3):
        s = kapsel(P, k['p'][i], k['p'][i + 1], k['r'][i], k['r'][i + 1])
        d = s if d is None else smin(d, s, .003)
    for i in (1, 2):                                                    # leddene er litt tykkere
        d = smin(d, np.linalg.norm(P - k['p'][i], axis=-1) - k['r'][i] * 1.04, .003)
    return d


def handflate(P):
    d = None
    for n in FINGRE:                                                    # mellomhåndsbein ut til hver knoke
        k = kjeder[n]
        s = kapsel(P, A((k['p'][0][0] * .55, .008, -.001)), k['p'][0], .0135, k['r'][0] * 1.10)
        d = s if d is None else smin(d, s, .010)
    d = smin(d, ellipsoide(P, (.001, .052, -.006), (.037, .050, .013)), .010)
    d = smin(d, ellipsoide(P, (-.026, .040, -.013), (.017, .032, .013)), .012)     # tommelballen
    d = smin(d, ellipsoide(P, (.026, .036, -.010), (.014, .034, .012)), .012)
    d = smin(d, kapsel(P * A((1, 1, 1.28)), A((0, -.06, -.002)), A((0, .012, -.002)), .0265, .0275), .014)    # håndledd
    return d


lo, hi = A((-.095, -.055, -.050)), A((.060, .215, .035))
n = np.ceil((hi - lo) / VOX).astype(int)
G = np.stack(np.meshgrid(*[lo[i] + VOX * np.arange(n[i]) for i in range(3)], indexing='ij'), -1).astype(np.float32)
fing = np.min([finger(G, kjeder[k]) for k in FINGRE], axis=0)
felt = smin(smin(handflate(G), fing, .007), finger(G, kjeder['tommel']), .011)
grid = openvdb.FloatGrid(background=1.0)
grid.copyFromArray(felt.astype(np.float32))
V, F = grid.convertToQuads(isovalue=0.0)
V = lo + V.astype(float) * VOX
F = F[:, ::-1]
me = bpy.data.meshes.new('Hud')
me.from_pydata(V.tolist(), [], F.tolist())
ob = bpy.data.objects.new('Hud', me)
bpy.context.scene.collection.objects.link(ob)
bpy.context.view_layer.objects.active = ob
ob.select_set(True)
m = ob.modifiers.new('glatt', 'SMOOTH')
m.factor, m.iterations = .5, 3
m = ob.modifiers.new('faerre', 'DECIMATE')
m.ratio = .45
bpy.ops.object.convert(target='MESH')
me = ob.data
co = np.zeros(len(me.vertices) * 3)
me.vertices.foreach_get('co', co)
V = co.reshape(-1, 3)
vol = sum(np.dot(V[p.vertices[0]], np.cross(V[p.vertices[i]], V[p.vertices[i + 1]])) for p in me.polygons for i in range(1, len(p.vertices) - 1))
if vol < 0:
    me.flip_normals()

# --- Negler -------------------------------------------------------------------------------
NV, NF, NK = [], [], []
for navn, k in kjeder.items():
    a, b = k['p'][2], k['p'][3]
    y = (b - a) / np.linalg.norm(b - a)
    opp = A((0, 0, 1.)) if navn != 'tommel' else A((-.62, .05, .78))
    z = opp - y * (opp @ y)
    z /= np.linalg.norm(z)
    x = np.cross(y, z)
    r = k['r'][3]
    br, le = r * .80, r * 1.02
    c = b + y * r * .12
    start = len(NV)
    nu, nv = 13, 13
    for i in range(nu):
        for j in range(nv):
            u, v = 2 * i / (nu - 1) - 1, 2 * j / (nv - 1) - 1
            # Fra firkant til avrundet negl
            s = max(abs(u), abs(v)) / max((abs(u) ** 3.2 + abs(v) ** 3.2) ** (1 / 3.2), 1e-6) if (u or v) else 1
            uu, vv = u * s, v * s
            kant = max(abs(u), abs(v))
            h = r * (1.085 - .42 * uu * uu - .16 * max(vv, 0) ** 2 - .10 * max(-vv, 0) ** 2) - r * .13 * max(0, kant - .8) / .2
            NV.append(c + x * br * uu + y * le * vv + z * h)
            NK.append(navn)
    for i in range(nu - 1):
        for j in range(nv - 1):
            q = start + i * nv + j
            NF.append((q, q + nv, q + nv + 1, q + 1))
nm = bpy.data.meshes.new('Negler')
nm.from_pydata([tuple(p) for p in NV], [], NF)
no = bpy.data.objects.new('Negler', nm)
bpy.context.scene.collection.objects.link(no)

# --- Genserarm ----------------------------------------------------------------------------
SV, SF = [], []
RUNDT, prof = 40, []
for i in range(92):                                                     # fra mansjetten og bakover
    y = -.012 - .0065 * i          # langt nok til å gå ut av bildet når armen strekkes
    if i < 9:
        rr = .0345 + (.0013 if i % 2 else 0) + (.0022 if i == 0 else 0)
    else:
        rr = .0375 + .017 * (1 - np.exp(-(i - 9) / 9)) + .0016 * np.sin(i * 1.15) * np.exp(-(i - 9) / 16)
    prof.append((y, rr))
prof = [(-.030, .0285), (-.018, .0300), (-.0125, .0318)] + prof         # innsiden av mansjetten
for y, rr in prof:
    for j in range(RUNDT):
        a = 2 * np.pi * j / RUNDT
        fold = 1 + (.018 * np.sin(3 * a + y * 60) if y < -.075 else 0)
        SV.append((rr * fold * np.cos(a) * 1.02, y, rr * fold * np.sin(a) * .92 - .003 + (y + .012) * .05))
for i in range(len(prof) - 1):
    for j in range(RUNDT):
        a, b = i * RUNDT + j, i * RUNDT + (j + 1) % RUNDT
        SF.append((a, b, b + RUNDT, a + RUNDT))
sm = bpy.data.meshes.new('Genser')
sm.from_pydata(SV, [], SF)
so = bpy.data.objects.new('Genser', sm)
bpy.context.scene.collection.objects.link(so)


# --- Materialer og teksturer --------------------------------------------------------------
def mat(navn, farge, ruhet):
    m = bpy.data.materials.new(navn)
    m.use_nodes = True
    b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = (*farge, 1)
    b.inputs['Roughness'].default_value = ruhet
    return m, b


hud, hb = mat('M_Hud', (.62, .36, .25), .55)
negl, _ = mat('M_Negl', (.70, .42, .34), .32)
genser, _ = mat('M_Genser', (.045, .060, .085), .95)
me.materials.append(hud)
nm.materials.append(negl)
sm.materials.append(genser)
for q in (me, nm, sm):
    for p in q.polygons:
        p.use_smooth = True


def glatt(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


normal = np.zeros(len(V) * 3)
me.vertices.foreach_get('normal', normal)
normal = normal.reshape(-1, 3)
rod = np.zeros(len(V))
for k in kjeder.values():
    for i in range(4):
        rod += np.exp(-(np.linalg.norm(V - k['p'][i], axis=1) / .012) ** 2) * (.55 if i else .30)
flate = glatt(.1, -.7, normal[:, 2])
farge = A((.60, .345, .235)) + np.outer(np.clip(rod, 0, 1), (.03, -.075, -.055)) + np.outer(flate, (.05, .015, .005))
ca = me.color_attributes.new('Farge', 'FLOAT_COLOR', 'POINT')
ca.data.foreach_set('color', np.c_[np.clip(farge, 0, 1), np.ones(len(V))].astype(np.float32).ravel())

bpy.ops.object.select_all(action='DESELECT')
ob.select_set(True)
bpy.context.view_layer.objects.active = ob
bpy.ops.object.mode_set(mode='EDIT')
bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.uv.smart_project(angle_limit=1.15, island_margin=.006)
bpy.ops.object.mode_set(mode='OBJECT')

nt = hud.node_tree
N, L = nt.nodes, nt.links
att = N.new('ShaderNodeAttribute')
att.attribute_name = 'Farge'
stoy = N.new('ShaderNodeTexNoise')
stoy.inputs['Scale'].default_value = 90
stoy.inputs['Detail'].default_value = 5
geo = N.new('ShaderNodeTexCoord')
L.new(geo.outputs['Object'], stoy.inputs['Vector'])
bland = N.new('ShaderNodeMix')
bland.data_type, bland.blend_type = 'RGBA', 'OVERLAY'
bland.inputs['Factor'].default_value = .28
L.new(att.outputs['Color'], bland.inputs[6])
L.new(stoy.outputs['Fac'], bland.inputs[7])
L.new(bland.outputs[2], hb.inputs['Base Color'])
celle = N.new('ShaderNodeTexVoronoi')
celle.feature = 'DISTANCE_TO_EDGE'
celle.inputs['Scale'].default_value = 750
L.new(geo.outputs['Object'], celle.inputs['Vector'])
# Rynker på tvers over leddene
rynke = N.new('ShaderNodeAttribute')
rynke.attribute_name = 'Rynke'
ry = np.zeros(len(V))
for navn, k in kjeder.items():
    for i in (1, 2):
        d = (k['p'][i + 1] - k['p'][i - 1])
        d /= np.linalg.norm(d)
        s = (V - k['p'][i]) @ d
        naer = np.linalg.norm(V - k['p'][i], axis=1) < k['r'][i] * 1.5
        ry -= naer * sum(np.exp(-((s - o) / .0009) ** 2) for o in (-.0032, 0, .0032))
ra = me.attributes.new('Rynke', 'FLOAT', 'POINT')
ra.data.foreach_set('value', ry.astype(np.float32))
sum_ = N.new('ShaderNodeMath')
sum_.operation = 'MULTIPLY_ADD'
sum_.inputs[1].default_value = .35
L.new(celle.outputs['Distance'], sum_.inputs[0])
L.new(rynke.outputs['Fac'], sum_.inputs[2])
bump = N.new('ShaderNodeBump')
bump.inputs['Strength'].default_value = .35
bump.inputs['Distance'].default_value = .0006
L.new(sum_.outputs[0], bump.inputs['Height'])
L.new(bump.outputs['Normal'], hb.inputs['Normal'])
sc = bpy.context.scene
sc.render.engine = 'CYCLES'
sc.cycles.samples = 4
sc.render.bake.margin = 8
for navn, type_ in (('hud_farge', 'DIFFUSE'),):
    im = bpy.data.images.new(navn, 1024, 1024, alpha=False)
    if type_ == 'NORMAL':
        im.colorspace_settings.name = 'Non-Color'
    t = N.new('ShaderNodeTexImage')
    t.image = im
    N.active = t
    kw = dict(pass_filter={'COLOR'}) if type_ == 'DIFFUSE' else {}
    bpy.ops.object.bake(type=type_, **kw)
    px = np.empty(1024 * 1024 * 4, np.float32)                          # svart bakgrunn ville blødd inn langs skjøtene
    im.pixels.foreach_get(px)
    px = px.reshape(-1, 4)
    tom = px[:, :3].sum(1) < .3
    px[tom, :3] = np.median(px[~tom, :3], axis=0)
    im.pixels.foreach_set(px.ravel())
    im.filepath_raw = os.path.join(TEX, navn + '.png')
    im.file_format = 'PNG'
    im.save()
    N.remove(t)

# --- Stillinger ---------------------------------------------------------------------------
ALLE = np.concatenate([V, A(NV), A(SV)])
eier = ['']*len(V) + NK + ['arm'] * len(SV)
dk = {k: finger(V, kjeder[k]) for k in kjeder}
dp = handflate(V)
vekt = {}
for k in kjeder:
    andre = np.min([dk[o] for o in kjeder if o != k], axis=0)
    w = glatt(-.004, .004, np.minimum(andre, dp + .002) - dk[k])
    if k != 'tommel':                                                   # knoken bøyer mykt mot håndbaken
        d = (kjeder[k]['p'][1] - kjeder[k]['p'][0]) / np.linalg.norm(kjeder[k]['p'][1] - kjeder[k]['p'][0])
        s = (V - kjeder[k]['p'][0]) @ d
        w = np.where(dk[k] <= andre, glatt(-.010, .012, s), 0) * np.where(dk[k] < .004, 1, 0)
    else:
        d = (kjeder[k]['p'][1] - kjeder[k]['p'][0]) / np.linalg.norm(kjeder[k]['p'][1] - kjeder[k]['p'][0])
        w = np.where(dk[k] <= andre, glatt(-.004, .030, (V - kjeder[k]['p'][0]) @ d) * glatt(.008, .001, dk[k]), 0)
    vekt[k] = np.concatenate([w, [1. if e == k else 0. for e in eier[len(V):]]])

# Glatt vektene over flaten, så overgangene ikke får skarpe kanter
kant = np.zeros(len(me.edges) * 2, int)
me.edges.foreach_get('vertices', kant)
kant = kant.reshape(-1, 2)
grad = np.bincount(kant.ravel(), minlength=len(V)).clip(1)
for k in kjeder:
    w = vekt[k][:len(V)]
    for _ in range(10):
        s = np.bincount(kant[:, 0], w[kant[:, 1]], len(V)) + np.bincount(kant[:, 1], w[kant[:, 0]], len(V))
        w = .4 * w + .6 * s / grad
    vekt[k][:len(V)] = w


def ledd(k, vinkler, spre=0.):
    """Posisjon og rotasjon for hvert ledd når det bøyes mot håndflaten."""
    K = kjeder[k]
    R, p, ut = np.eye(3), K['p'][0].copy(), []
    if spre:
        R = rot((0, 0, 1), spre)
    for i in range(3):
        R = R @ rot(K['akse'], vinkler[i])
        ut.append((R.copy(), p.copy()))
        p = p + R @ (K['p'][i + 1] - K['p'][i])
    return ut, p


def still(vinkler):
    ny = ALLE.copy()
    for k, v in vinkler.items():
        T, _ = ledd(k, v)
        K = kjeder[k]
        w = vekt[k]
        sel = w > 1e-4
        P = ALLE[sel]
        deler = [P @ np.eye(3)] * 0
        for i in range(3):
            deler.append((P - K['p'][i]) @ T[i][0].T + T[i][1])
        ut = deler[0]
        for i in (1, 2):
            d = K['p'][i + 1] - K['p'][i - 1]
            d /= np.linalg.norm(d)
            t = glatt(-K['r'][i] * .7, K['r'][i] * .7, (P - K['p'][i]) @ d)[:, None]
            ut = ut * (1 - t) + deler[i] * t
        ny[sel] += (ut - P) * w[sel][:, None]
    return ny


test = rot(kjeder['peke']['akse'], .5) @ A((0, 1, 0))
tegn = 1 if test[2] < 0 else -1
g = np.radians
AVSLAPPET = {k: tegn * g(v) for k, v in dict(peke=(16, 24, 12), lang=(21, 30, 15), ring=(26, 34, 18), lille=(30, 36, 20)).items()}
STREKK = {k: tegn * g(v) for k, v in dict(peke=(4, 8, 4), lang=(8, 14, 8), ring=(14, 20, 12), lille=(20, 26, 14)).items()}

# Grepet regnes ut, så hvert ledd legger seg mot flasken. Aksen til flasken ligger langs X.
C = A((0, .073, -.0165 - FLASKE_R))
GREP = {}
for k in FINGRE:
    v = [0, 0, 0]
    for i in range(3):
        best = None
        for a in np.radians(np.arange(0, 100, 1.)):
            v[i] = tegn * a
            T, tupp = ledd(k, v)
            e = T[i + 1][1] if i < 2 else tupp
            avst = np.hypot(e[1] - C[1], e[2] - C[2]) - (FLASKE_R + kjeder[k]['r'][i + 1])
            if best is None or abs(avst) < best[0]:
                best = (abs(avst), v[i])
            if avst < 0:
                break
        v[i] = best[1]
    GREP[k] = A(v)
    print('GREP', k, np.degrees(v).round(), 'avvik mm', round(best[0] * 1000, 1))
# Tommelen svinges rundt på den andre siden. Aksen velges så tuppen treffer flasken.
best = None
for ax in np.linspace(-1, 1, 9):
    for ay in np.linspace(-1, 1, 9):
        for az in (-1, -.5, 0, .5, 1):
            if abs(ax) + abs(ay) + abs(az) < .5:
                continue
            for a in np.radians((10, 20, 30, 40, 50, 60)):
                R = rot((ax, ay, az), a)
                p = [kjeder['tommel']['p'][0] + R @ (q - kjeder['tommel']['p'][0]) for q in kjeder['tommel']['p']]
                av = [np.hypot(q[1] - C[1], q[2] - C[2]) - FLASKE_R - r for q, r in zip(p[1:], TOMMEL['r'][1:])]
                kost = sum(abs(x) for x in av) + 2 * sum(max(0, -x) for x in av) + .010 * a + .25 * max(0, p[3][1] - .075) + .3 * max(0, -.075 - p[3][0]) + .1 * abs(p[3][0] + .055)
                if best is None or kost < best[0]:
                    best = (kost, (ax, ay, az), a, av)
print('TOMMEL', best)
tommelakse, tommelvinkel = best[1], best[2]


def med_tommel(ny, akse, vinkel):
    w = vekt['tommel'][:, None]
    c = kjeder['tommel']['p'][0]
    return ny + ((ALLE - c) @ rot(akse, vinkel).T + c - ALLE) * w


hvile = still(AVSLAPPET)


def glatt_folder(P):
    """Jevner ut huden der tommelen svinger, så den ikke folder seg inn i håndflaten."""
    w = vekt['tommel'][:len(V)]
    m = glatt(.01, .12, w) * glatt(.995, .85, w)
    for _ in range(12):                                                 # la også naboene følge med
        m = np.maximum(m, .85 * (np.bincount(kant[:, 0], m[kant[:, 1]], len(V)) + np.bincount(kant[:, 1], m[kant[:, 0]], len(V))) / grad)
    Q = P[:len(V)].copy()
    for _ in range(45):
        s = np.stack([np.bincount(kant[:, 0], Q[kant[:, 1], i], len(V)) + np.bincount(kant[:, 1], Q[kant[:, 0], i], len(V)) for i in range(3)], 1)
        Q += (s / grad[:, None] - Q) * (.6 * m)[:, None]
    ut = P.copy()
    ut[:len(V)] = Q
    return ut


former = {'Grep': glatt_folder(med_tommel(still(GREP), tommelakse, tommelvinkel)), 'Strekk': still(STREKK)}

# --- Slå sammen og legg på formnøkler -----------------------------------------------------
bpy.ops.object.select_all(action='DESELECT')
for o in (ob, no, so):
    o.select_set(True)
bpy.context.view_layer.objects.active = ob
bpy.ops.object.join()
ob.name = me.name = 'Hand'
assert len(me.vertices) == len(ALLE)
me.vertices.foreach_set('co', hvile.ravel())
ob.shape_key_add(name='Basis')
for navn, P in former.items():
    ob.shape_key_add(name=navn).data.foreach_set('co', P.ravel())
me.update()
print('HAND punkter', len(me.vertices), 'trekanter', sum(len(p.vertices) - 2 for p in me.polygons))
bpy.ops.object.select_all(action='DESELECT')
ob.select_set(True)
bpy.ops.export_scene.fbx(filepath=os.path.join(MODELS, 'Hand.fbx'), use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL',
                         axis_forward='-Z', axis_up='Y', use_mesh_modifiers=False, mesh_smooth_type='OFF', add_leaf_bones=False, bake_anim=False)

# --- Prøvebilder, bare når en mappe er oppgitt --------------------------------------------
if '--' in sys.argv:
    ut = sys.argv[sys.argv.index('--') + 1]
    from mathutils import Vector
    bpy.ops.mesh.primitive_cylinder_add(radius=FLASKE_R, depth=.2, location=(-.02, C[1], C[2]), rotation=(0, np.pi / 2, 0), vertices=64)
    fl = bpy.context.object
    fl.data.materials.append(mat('fl', (.02, .06, .03), .2)[0])
    for p in fl.data.polygons:
        p.use_smooth = len(p.vertices) == 4
    w = bpy.data.worlds.new('w')
    w.use_nodes = True
    w.node_tree.nodes['Background'].inputs[0].default_value = (.5, .5, .5, 1)
    w.node_tree.nodes['Background'].inputs[1].default_value = .6
    sc.world = w
    l = bpy.data.objects.new('l', bpy.data.lights.new('l', 'AREA'))
    l.data.energy, l.data.size = 4, .3
    l.location = (-.3, .1, .6)
    l.rotation_euler = (Vector((0, .08, 0)) - l.location).to_track_quat('-Z', 'Y').to_euler()
    sc.collection.objects.link(l)
    cam = bpy.data.objects.new('c', bpy.data.cameras.new('c'))
    cam.data.lens = 50
    sc.collection.objects.link(cam)
    sc.camera = cam
    sc.render.resolution_x, sc.render.resolution_y = 640, 640
    sc.cycles.samples = 24
    for navn, pos, grep, strekk in (('rygg', (-.05, -.02, .62), 0, 0), ('flate', (-.05, .0, -.62), 0, 0), ('fps', (-.30, -.36, .30), 0, 0), ('grep_over', (-.52, -.12, .22), 1, 0), ('grep_under', (-.15, .32, -.48), 1, 0), ('strekk', (-.30, -.36, .30), 0, 1)):
        me.shape_keys.key_blocks['Grep'].value, me.shape_keys.key_blocks['Strekk'].value = grep, strekk
        fl.hide_render = not grep
        cam.location = pos
        cam.rotation_euler = (Vector((-.01, .06, -.01)) - cam.location).to_track_quat('-Z', 'Y').to_euler()
        sc.render.filepath = os.path.join(ut, 'h_' + navn + '.png')
        bpy.ops.render.render(write_still=True)
