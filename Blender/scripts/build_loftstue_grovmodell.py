"""Bygger grovmodellen (steg 1) av loftstua og lagrer Blender/loftstue_grovmodell.blend.

Kjør fra prosjektmappen:
  /Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup -P Blender/scripts/build_loftstue_grovmodell.py

Koordinater i meter: dørveggen (vinskapene) ligger i Y=0, rommet går mot -Y,
X er positiv mot høyre når man ser mot dørveggen, gulvet er Z=0.
Målene er anslag beregnet fra bildene, se docs/romoversikt.md.
"""
import math
import os
import bpy

# --- Rom -------------------------------------------------------------------
HALF = 1.53          # halv rombredde
LENGTH = 4.50        # dørvegg til motsatt gavl
KNEE = 1.18          # høyde på lave sidevegger
CEIL = 2.00          # høyde til flatt tak
FLAT = 0.24          # halv bredde på flatt takfelt
T = 0.05             # tykkelse på vegger og tak (kun teknisk)
FLOOR_T = 0.05
# --- Dører -----------------------------------------------------------------
DOOR_HALF, DOOR_H = 0.33, 1.83      # lysåpning
TRIM_HALF, TRIM_H = 0.40, 1.895     # utvendig listverk
# --- Trappesjakt -----------------------------------------------------------
SHAFT_X = -0.08                     # kanten ved trappetoppen
SHAFT_Y0, SHAFT_Y1 = -1.91, -2.85   # nær og fjern langside
NICHE_TOP, NICHE_DEPTH = 1.01, 0.20 # nisjedybden er antatt
SHAFT_DEPTH = 0.30                  # synlig sjaktkant, resten hører til gangen
RAIL_H = 0.83

scene = bpy.context.scene
for o in list(bpy.data.objects):
    bpy.data.objects.remove(o, do_unlink=True)
for c in list(bpy.data.collections):
    bpy.data.collections.remove(c)
scene.unit_settings.system = 'METRIC'
scene.unit_settings.scale_length = 1.0

COLORS = {
    'Vegg': (0.62, 0.52, 0.47), 'Tak': (0.55, 0.45, 0.40), 'Gulv': (0.72, 0.57, 0.46),
    'List': (0.68, 0.63, 0.55), 'Dor': (0.80, 0.74, 0.64), 'Rekkverk': (0.51, 0.46, 0.38),
    'Svart': (0.015, 0.014, 0.016), 'Stal': (0.36, 0.28, 0.26), 'Hvit': (0.80, 0.80, 0.80),
    'Glass': (0.20, 0.18, 0.16), 'Tekstil': (0.52, 0.45, 0.38), 'Lys': (1.0, 0.95, 0.85),
    'Morkt_panel': (0.02, 0.011, 0.010),
}


def material(name):
    m = bpy.data.materials.get('M_' + name)
    if m is None:
        m = bpy.data.materials.new('M_' + name)
        m.diffuse_color = (*COLORS[name], 1.0)
        m.use_nodes = True
        b = next((n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None)
        if b:
            b.inputs['Base Color'].default_value = (*COLORS[name], 1.0)
            b.inputs['Roughness'].default_value = 0.6
    return m


def coll(name):
    c = bpy.data.collections.get(name)
    if c is None:
        c = bpy.data.collections.new(name)
        scene.collection.children.link(c)
    return c


def mesh(name, verts, faces, mat, group):
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts, [], faces)
    me.validate()
    me.update()
    import bmesh
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()
    me.materials.append(material(mat))
    ob = bpy.data.objects.new(name, me)
    coll(group).objects.link(ob)
    return ob


def box(name, x, y, z, mat, group):
    x, y, z = sorted(x), sorted(y), sorted(z)
    v = [(a, b, c) for a in x for b in y for c in z]
    f = [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]
    return mesh(name, v, f, mat, group)


def prism(name, poly, axis, a, b, mat, group):
    """Ekstruderer et konvekst polygon. axis='y': punkter (x,z). axis='x': punkter (y,z)."""
    def p(q, t):
        return (q[0], t, q[1]) if axis == 'y' else (t, q[0], q[1])
    n = len(poly)
    v = [p(q, a) for q in poly] + [p(q, b) for q in poly]
    f = [tuple(range(n)), tuple(range(2 * n - 1, n - 1, -1))]
    f += [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)]
    return mesh(name, v, f, mat, group)


def slope_z(x):
    return CEIL if abs(x) <= FLAT else CEIL - (abs(x) - FLAT) * (CEIL - KNEE) / (HALF - FLAT)


# --- Gulv, vegger, tak -----------------------------------------------------
R = 'Rom'
box('Gulv_foran', (-HALF, HALF), (0, SHAFT_Y0), (-FLOOR_T, 0), 'Gulv', R)
box('Gulv_trappetopp', (SHAFT_X, HALF), (SHAFT_Y0, SHAFT_Y1), (-FLOOR_T, 0), 'Gulv', R)
box('Gulv_bak', (-HALF, HALF), (SHAFT_Y1, -LENGTH), (-FLOOR_T, 0), 'Gulv', R)

box('Sidevegg_hoyre', (HALF, HALF + T), (0, -LENGTH), (0, KNEE), 'Vegg', R)
box('Sidevegg_venstre_foran', (-HALF - T, -HALF), (0, SHAFT_Y0), (0, KNEE), 'Vegg', R)
box('Sidevegg_venstre_bak', (-HALF - T, -HALF), (SHAFT_Y1, -LENGTH), (0, KNEE), 'Vegg', R)
box('Sidevegg_venstre_over_nisje', (-HALF - T, -HALF), (SHAFT_Y0, SHAFT_Y1), (NICHE_TOP, KNEE), 'Vegg', R)
nx = -HALF - NICHE_DEPTH
box('Nisje_bakvegg', (nx - T, nx), (SHAFT_Y0, SHAFT_Y1), (0, NICHE_TOP), 'Vegg', R)
box('Nisje_side_foran', (nx, -HALF - T), (SHAFT_Y0, SHAFT_Y0 + T), (0, NICHE_TOP), 'Vegg', R)
box('Nisje_side_bak', (nx, -HALF - T), (SHAFT_Y1, SHAFT_Y1 - T), (0, NICHE_TOP), 'Vegg', R)
box('Nisje_tak', (nx, -HALF - T), (SHAFT_Y0, SHAFT_Y1), (NICHE_TOP, NICHE_TOP + T), 'Vegg', R)

box('Tak_flatt', (-FLAT, FLAT), (0, -LENGTH), (CEIL, CEIL + T), 'Tak', R)
for side, s in (('hoyre', 1), ('venstre', -1)):
    prism('Tak_skra_' + side, [(s * FLAT, CEIL), (s * HALF, KNEE), (s * HALF, KNEE + T), (s * FLAT, CEIL + T)],
          'y', 0, -LENGTH, 'Tak', R)


def gable(tag, y, out):
    """Gavl med døråpning. y = innsiden av veggen, out = retning ut av rommet."""
    y2 = y + out * T
    for side, s in (('hoyre', 1), ('venstre', -1)):
        prism(f'Gavl_{tag}_{side}',
              [(s * DOOR_HALF, 0), (s * HALF, 0), (s * HALF, KNEE), (s * DOOR_HALF, slope_z(DOOR_HALF))],
              'y', y, y2, 'Vegg', R)
    prism(f'Gavl_{tag}_over', [(-DOOR_HALF, DOOR_H), (DOOR_HALF, DOOR_H), (DOOR_HALF, slope_z(DOOR_HALF)),
                              (FLAT, CEIL), (-FLAT, CEIL), (-DOOR_HALF, slope_z(DOOR_HALF))],
          'y', y, y2, 'Vegg', R)
    t = y - out * 0.015
    for side, s in (('hoyre', 1), ('venstre', -1)):
        box(f'Dorlist_{tag}_{side}', (s * DOOR_HALF, s * TRIM_HALF), (t, y), (0, DOOR_H), 'List', R)
    box(f'Dorlist_{tag}_topp', (-TRIM_HALF, TRIM_HALF), (t, y), (DOOR_H, TRIM_H), 'List', R)
    box(f'Terskel_{tag}', (-DOOR_HALF, DOOR_HALF), (y, y2), (-0.01, 0.02), 'Stal', R)
    box(f'Dorblad_{tag}', (-DOOR_HALF, DOOR_HALF), (y + out * 0.02, y2 + out * 0.01), (0.02, DOOR_H), 'Dor', R)


gable('vinskap', 0.0, 1)
gable('motsatt', -LENGTH, -1)

# --- Trappesjakt og rekkverk ------------------------------------------------
S = 'Trappesjakt'
z = (-SHAFT_DEPTH, -FLOOR_T)
box('Sjakt_foran', (nx, SHAFT_X), (SHAFT_Y0, SHAFT_Y0 + 0.02), z, 'Morkt_panel', S)
box('Sjakt_bak', (nx, SHAFT_X), (SHAFT_Y1, SHAFT_Y1 - 0.02), z, 'Morkt_panel', S)
box('Sjakt_ende', (nx - 0.02, nx), (SHAFT_Y0, SHAFT_Y1), (-SHAFT_DEPTH, 0), 'Morkt_panel', S)
for tag, y0, n in (('naer', SHAFT_Y0 + 0.03, 11), ('fjern', SHAFT_Y1 - 0.03, 11)):
    box(f'Rekkverk_{tag}_handloper', (-HALF, SHAFT_X), (y0 - 0.02, y0 + 0.02), (RAIL_H - 0.09, RAIL_H), 'Rekkverk', S)
    for i in range(n):
        x0 = SHAFT_X - 0.025 - i * (HALF + SHAFT_X - 0.05) / (n - 1)
        box(f'Rekkverk_{tag}_spile_{i + 1:02d}', (x0 - 0.02, x0 + 0.02), (y0 - 0.02, y0 + 0.02),
            (0, RAIL_H - 0.09), 'Rekkverk', S)

# --- Ovnsrør og takspotter ---------------------------------------------------
F = 'Fast'
PX, PY, PR, PL = -0.81, -3.36, 0.135, 0.28
seg = 32
vs = [(PX + PR * math.cos(2 * math.pi * i / seg), PY + PR * math.sin(2 * math.pi * i / seg)) for i in range(seg)]
mesh('Ovnsror', [(a, b, 0) for a, b in vs] + [(a, b, slope_z(a)) for a, b in vs],
     [(i, (i + 1) % seg, seg + (i + 1) % seg, seg + i) for i in range(seg)], 'Svart', F)
box('Ovnsror_gulvplate', (PX - PL, PX + PL), (PY - PL, PY + PL), (0, 0.006), 'Svart', F)
prism('Ovnsror_takplate', [(PX - PL, slope_z(PX - PL)), (PX + PL, slope_z(PX + PL)),
                          (PX + PL, slope_z(PX + PL) - 0.01), (PX - PL, slope_z(PX - PL) - 0.01)],
      'y', PY - PL, PY + PL, 'Svart', F)
for i, y in enumerate((-0.76, -2.18, -3.77), 1):
    box(f'Takspot_{i}', (0.01, 0.09), (y - 0.04, y + 0.04), (CEIL - 0.008, CEIL), 'Lys', F)

# --- Vinskap (enkle bokser, detaljeres i steg 3 og 4) -------------------------
V = 'Vinskap'
box('Vinskap_svart', (0.90, 1.51), (-0.02, -0.65), (0.01, 1.02), 'Svart', V)
box('Vinskap_svart_glass', (0.88, 0.90), (-0.08, -0.59), (0.08, 0.96), 'Glass', V)
box('Vinskap_samsung', (-1.51, -0.98), (-0.02, -0.531), (0.01, 0.85), 'Svart', V)
box('Vinskap_samsung_glass', (-0.98, -0.96), (-0.08, -0.471), (0.08, 0.76), 'Glass', V)
for tag, y in (('v', -0.471), ('h', -0.02)):
    box('Vinskap_samsung_list_' + tag, (-0.98, -0.955), (y, y - 0.06), (0.02, 0.84), 'Stal', V)

# --- Møbler -------------------------------------------------------------------
M = 'Mobler'
SX, SH, P = 1.17, 1.02, 0.018


def shelf(tag, y0, widths):
    y = y0
    total = sum(widths)
    box(f'{tag}_topp', (SX, HALF), (y0, y0 - total), (SH - P, SH), 'Hvit', M)
    for k, zz in enumerate((0.36, 0.69)):
        box(f'{tag}_hylle_{k + 1}', (SX + 0.005, HALF), (y0, y0 - total), (zz, zz + P), 'Hvit', M)
    for i in range(len(widths) + 1):
        yy = y0 - sum(widths[:i])
        c = yy - P if i == 0 else yy + P if i == len(widths) else yy - P / 2
        a, b = sorted((yy, c)) if i in (0, len(widths)) else (yy - P / 2, yy + P / 2)
        box(f'{tag}_vange_{i + 1}', (SX, HALF), (a, b), (0, SH - P), 'Hvit', M)
    for i, w in enumerate(widths):
        box(f'{tag}_front_{i + 1}', (SX, SX + P), (y - P, y - w + P), (0.02, 0.33), 'Hvit', M)
        y -= w


shelf('Spillhylle', -0.76, (0.46, 0.48, 0.44))
shelf('Bokhylle', -2.14, (0.48, 0.50, 0.50))

DX, DY = (-1.38, -0.20), (-1.85, -1.45)
box('Skrivebord_plate', DX, DY, (0.62, 0.70), 'Hvit', M)
for i, (x, y) in enumerate(((DX[0] + .05, DY[0] + .05), (DX[1] - .05, DY[0] + .05),
                            (DX[0] + .05, DY[1] - .05), (DX[1] - .05, DY[1] - .05)), 1):
    box(f'Skrivebord_ben_{i}', (x - .015, x + .015), (y - .015, y + .015), (0, 0.62), 'Hvit', M)
box('Stol_sete', (-1.02, -0.61), (-1.42, -0.98), (0.38, 0.48), 'Tekstil', M)
box('Stol_rygg', (-1.02, -0.61), (-0.98, -0.90), (0.38, 0.98), 'Tekstil', M)
box('Panelovn', (-1.53, -1.46), (-0.72, -1.25), (0.08, 0.42), 'Hvit', F)

if __name__ == '__main__':
    root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    out = os.path.join(root, 'loftstue_grovmodell.blend')
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=out)
    print('LAGRET', out, 'objekter:', len(bpy.data.objects))
