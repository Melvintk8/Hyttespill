"""Bygger loftstua (rom, vinskap, møbler og pynt) -> Blender/loftstue.blend.

Kjør lag_teksturer.py først, deretter:
  /Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup -P Blender/scripts/build_loftstue_rom.py

Mål og hjelpefunksjoner kommer fra build_loftstue_grovmodell.py. Kjøring overskriver loftstue.blend.
"""
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
sys.dont_write_bytecode = True
import bpy
import bmesh
from mathutils import Vector
import build_loftstue_grovmodell as g
from build_loftstue_grovmodell import HALF, LENGTH, KNEE, CEIL, FLAT, SHAFT_X, SHAFT_Y0, SHAFT_Y1, RAIL_H, NICHE_TOP

ROOT = os.path.dirname(HERE)
TEX = os.path.join(ROOT, 'teksturer')

# --- Rydd bort det som får ferdig versjon --------------------------------------
for ob in list(bpy.data.objects):
    n = ob.name
    if n.startswith(('Dorlist_', 'Terskel_', 'Dorblad_', 'Rekkverk_', 'Sjakt_', 'Ovnsror', 'Takspot_', 'Panelovn')):
        bpy.data.objects.remove(ob, do_unlink=True)


# --- Materialer -----------------------------------------------------------------
def srgb(h):
    c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple(v / 12.92 if v <= .04045 else ((v + .055) / 1.055) ** 2.4 for v in c)


def new_mat(name, color, rough, metal=0.0, tex=None, emit=0.0):
    m = bpy.data.materials.new('M_' + name)
    m.diffuse_color = (*srgb(color), 1)
    m.use_nodes = True
    nt = m.node_tree
    b = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
    b.inputs['Base Color'].default_value = (*srgb(color), 1)
    b.inputs['Roughness'].default_value = rough
    b.inputs['Metallic'].default_value = metal
    if emit:
        b.inputs['Emission Color'].default_value = (*srgb(color), 1)
        b.inputs['Emission Strength'].default_value = emit
    if tex:
        for kind in ('farge', 'normal'):
            t = nt.nodes.new('ShaderNodeTexImage')
            t.image = bpy.data.images.load(os.path.join(TEX, f'{tex}_{kind}.jpg'), check_existing=True)
            if kind == 'farge':
                nt.links.new(t.outputs['Color'], b.inputs['Base Color'])
            else:
                t.image.colorspace_settings.name = 'Non-Color'
                nm = nt.nodes.new('ShaderNodeNormalMap')
                nm.inputs['Strength'].default_value = 1.0
                nt.links.new(t.outputs['Color'], nm.inputs['Color'])
                nt.links.new(nm.outputs['Normal'], b.inputs['Normal'])
    return m


MAT = {
    'panel_vegg': new_mat('Panel_vegg', 'CFC0B9', .55, tex='panel_vegg'),
    'panel_tak': new_mat('Panel_tak', 'CDBEB4', .55, tex='panel_tak'),
    'gulv': new_mat('Gulv_furu', 'DBC5B4', .42, tex='gulv'),
    'mork': new_mat('Panel_mork', '3A2D2A', .6, tex='panel_mork'),
    'list': new_mat('Malt_list', 'DAD2C6', .38),
    'dor': new_mat('Malt_dor', 'E6DFD2', .35),
    'rekk': new_mat('Malt_rekkverk', 'BDB5A7', .38),
    'eik': new_mat('Terskel_eik', '94754F', .45),
    'furu': new_mat('Trappetrinn_furu', 'C08A55', .35),
    'stal': new_mat('Dorvrider_stal', '77716C', .35, 1.0),
    'skrue': new_mat('Skrue', '8A7F70', .4, 1.0),
    'svart': new_mat('Ovnsror_svart', '1B1A1B', .55),
    'plast': new_mat('Hvit_plast', 'EFECE6', .35),
    'hull': new_mat('Hull_svart', '0A0A0A', .9),
    'lys': new_mat('Spot_lys', 'FFF4E6', .5, emit=12.0),
}


# --- Hjelpere --------------------------------------------------------------------
def setmat(ob, key):
    ob.data.materials.clear()
    ob.data.materials.append(MAT[key])
    return ob


def bevel(ob, w=.002, seg=2):
    m = ob.modifiers.new('Avrunding', 'BEVEL')
    m.width, m.segments, m.limit_method, m.angle_limit = w, seg, 'ANGLE', math.radians(40)
    m.harden_normals = True
    return ob


def box(name, x, y, z, key, group, b=.002):
    ob = setmat(g.box(name, x, y, z, 'Hvit', group), key)
    return bevel(ob, b) if b else ob


def prism(name, poly, axis, a, b, key, group, bv=.002):
    ob = setmat(g.prism(name, poly, axis, a, b, 'Hvit', group), key)
    return bevel(ob, bv) if bv else ob


def smooth(ob, angle=40):
    for p in ob.data.polygons:
        p.use_smooth = True
    ob.data.set_sharp_from_angle(angle=math.radians(angle))
    return ob


def lathe(name, origin, axis, profile, key, group, seg=32):
    """Dreid form. profile = [(radius, avstand langs axis)]."""
    ax = Vector(axis).normalized()
    q = Vector((0, 0, 1)).rotation_difference(ax)
    o = Vector(origin)
    v, f = [], []
    for r, h in profile:
        for i in range(seg):
            t = 2 * math.pi * i / seg
            v.append(tuple(o + q @ Vector((r * math.cos(t), r * math.sin(t), h))))
    for k in range(len(profile) - 1):
        for i in range(seg):
            j = (i + 1) % seg
            f.append((k * seg + i, k * seg + j, (k + 1) * seg + j, (k + 1) * seg + i))
    f.append(tuple(range(seg)))
    f.append(tuple(range((len(profile) - 1) * seg, len(profile) * seg)))
    return smooth(setmat(g.mesh(name, v, f, 'Hvit', group), key))


def panel_uv(ob, tile_w, tile_h, across, along):
    """UV i meter: bordene følger 'along'. Funksjonene får punkt og flatenormal."""
    me = ob.data
    uv = me.uv_layers.new(name='UVMap') if not me.uv_layers else me.uv_layers[0]
    for p in me.polygons:
        for li in p.loop_indices:
            co = me.vertices[me.loops[li].vertex_index].co
            uv.data[li].uv = (across(co, p.normal) / tile_w, along(co, p.normal) / tile_h)


# --- Overflater --------------------------------------------------------------------
P = .117
SL = math.hypot(HALF - FLAT, CEIL - KNEE) / (HALF - FLAT)      # lengde langs skråtaket per meter X
arc = lambda x: x if abs(x) <= FLAT else math.copysign(FLAT + (abs(x) - FLAT) * SL, x)
for ob in list(g.coll('Rom').objects):
    n = ob.name
    if n.startswith('Gulv'):
        setmat(ob, 'gulv')
        panel_uv(ob, 3.151, 4.72, lambda c, k: c.x - .02 + 12 * .137, lambda c, k: -c.y)
    elif n.startswith('Tak'):
        setmat(ob, 'panel_tak')
        panel_uv(ob, 2.34, 4.68, lambda c, k: arc(c.x) + FLAT + 20 * P, lambda c, k: -c.y)
    else:
        setmat(ob, 'panel_vegg')
        off = 5 * P if 'hoyre' in n else 11 * P
        panel_uv(ob, 2.34, 2.34, lambda c, k, o=off: (c.x - .41 + 20 * P) if abs(k.x) < .5 else (c.y + o + 40 * P),
                 lambda c, k: c.z if abs(k.z) < .5 else c.z + c.x + c.y)

# --- Listverk -----------------------------------------------------------------------
LI = 'Listverk'
W, TH = .062, .014
m = (CEIL - KNEE) / (HALF - FLAT)
drop = W * math.sqrt(1 + m * m)                               # loddrett høyde på skrålist
xi = FLAT - (drop - W) / m                                    # gjæring mellom flat og skrå list
for tag, y, s in (('vinskap', 0.0, -1), ('motsatt', -LENGTH, 1)):
    y2 = y + s * TH
    prism(f'Taklist_{tag}_flat', [(-FLAT, CEIL), (FLAT, CEIL), (xi, CEIL - W), (-xi, CEIL - W)], 'y', y, y2, 'list', LI)
    for side, k in (('hoyre', 1), ('venstre', -1)):
        prism(f'Taklist_{tag}_{side}', [(k * FLAT, CEIL), (k * HALF, KNEE), (k * HALF, KNEE - drop), (k * xi, CEIL - W)],
              'y', y, y2, 'list', LI)
        x0 = k * HALF
        a = y + s * .034
        box(f'Hjornelist_{tag}_{side}', (x0, x0 - k * .034), (y, a), (KNEE - .125, KNEE + .012), 'list', LI)
        lathe(f'Hjornelist_{tag}_{side}_knott', (x0 - k * .017, y + s * .017, KNEE - .125), (0, 0, -1),
              [(.019, 0), (.019, .006), (.013, .010), (.015, .017), (.009, .028), (.002, .033)], 'list', LI, 20)
        lo, hi = sorted((k * .402, k * HALF))
        box(f'Fotlist_{tag}_{side}', (lo, hi), (y, y + s * .012), (0, .062), 'list', LI)
for side, k in (('hoyre', 1), ('venstre', -1)):
    box(f'Vegglist_{side}', (k * HALF, k * (HALF - .016)), (-.034, -LENGTH + .034), (KNEE - .064, KNEE - .002), 'list', LI)
box('Fotlist_hoyre', (HALF, HALF - .012), (-.012, -LENGTH + .012), (0, .062), 'list', LI)
box('Fotlist_venstre_foran', (-HALF, -HALF + .012), (-.012, SHAFT_Y0), (0, .062), 'list', LI)
box('Fotlist_venstre_bak', (-HALF, -HALF + .012), (SHAFT_Y1, -LENGTH + .012), (0, .062), 'list', LI)
nx = g.nx
box('Fotlist_nisje', (nx, nx + .012), (SHAFT_Y0, SHAFT_Y1), (0, .062), 'list', LI)


# --- Dører ---------------------------------------------------------------------------
def handle(tag, x, y, d, lever, group):
    """Vrider på langskilt. d = retning ut fra dørbladet (langs Y), lever = retning på vrideren (langs X)."""
    box(f'Dorskilt_{tag}', (x - .021, x + .021), (y, y + d * .009), (.80, 1.05), 'stal', group, .0025)
    lathe(f'Nokkelhull_{tag}', (x, y + d * .0085, .872), (0, d, 0), [(.0065, 0), (.0065, .001)], 'hull', group, 20)
    for i, z in enumerate((.822, 1.026), 1):
        lathe(f'Skiltskrue_{tag}_{i}', (x, y + d * .0085, z), (0, d, 0), [(.004, 0), (.004, .0012), (.002, .0018)], 'skrue', group, 14)
    lathe(f'Vriderhals_{tag}', (x, y + d * .008, .965), (0, d, 0), [(.011, 0), (.010, .012), (.010, .046)], 'stal', group, 20)
    cu = bpy.data.curves.new('tmp', 'CURVE')
    cu.dimensions, cu.bevel_depth, cu.bevel_resolution, cu.use_fill_caps = '3D', .0095, 5, True
    sp = cu.splines.new('POLY')
    n = 16
    sp.points.add(n)
    for i in range(n + 1):
        t = i / n
        sp.points[i].co = (x + lever * (-.022 + .137 * t), y + d * .050, .957 + .014 * math.sin(math.pi * min(1, t * 1.15)), 1)
        sp.points[i].radius = .92 + .16 * t
    tmp = bpy.data.objects.new('tmp', cu)
    bpy.context.scene.collection.objects.link(tmp)
    bpy.context.view_layer.update()
    me = bpy.data.meshes.new_from_object(tmp.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    bpy.data.objects.remove(tmp, do_unlink=True)
    ob = bpy.data.objects.new(f'Vrider_{tag}', me)
    g.coll(group).objects.link(ob)
    smooth(setmat(ob, 'stal'))


def door(tag, y, out, leaf0, leaf1, hinge, seen):
    """y = veggflaten, out = ut av rommet. leaf0/leaf1 = dørbladets for- og bakside målt utover fra veggen.
    hinge = side (fortegn X) for hengslene. seen = om hengslene vises fra rommet."""
    G = 'Dor_' + tag
    s = -out
    J, top = .315, 1.805
    for side, k in (('hoyre', 1), ('venstre', -1)):
        box(f'Gerikt_{tag}_{side}', (k * .336, k * .400), (y, y + s * .018), (0, 1.832), 'list', G)
        box(f'Karmprofil1_{tag}_{side}', (k * .326, k * .336), (y + out * .10, y + s * .012), (0, 1.822), 'list', G, .0015)
        box(f'Karmprofil2_{tag}_{side}', (k * J, k * .326), (y + out * .10, y + s * .004), (0, 1.812), 'list', G, .0015)
    box(f'Gerikt_{tag}_topp', (-.400, .400), (y, y + s * .018), (1.832, 1.895), 'list', G)
    box(f'Karmprofil1_{tag}_topp', (-.336, .336), (y + out * .10, y + s * .012), (1.822, 1.832), 'list', G, .0015)
    box(f'Karmprofil2_{tag}_topp', (-.326, .326), (y + out * .10, y + s * .004), (top, 1.822), 'list', G, .0015)
    box(f'Terskel_{tag}', (-J, J), (y + out * .10, y + s * .006), (0, .024), 'eik', G)
    # Dørblad med tre innfelte speil, origo i hengselen slik at det kan åpnes senere
    a, b = y + out * leaf0, y + out * leaf1
    lx, z0, z1, st = J - .003, .028, top - .003, .108
    parts = [((-lx, -lx + st), (z0, z1)), ((lx - st, lx), (z0, z1))]
    parts += [((-lx + st, lx - st), r) for r in ((z0, .170), (.570, .700), (1.140, 1.250), (1.700, z1))]
    leaf = []
    for i, (xx, zz) in enumerate(parts):
        leaf.append(box(f'_del{i}', xx, (a, b), zz, 'dor', G, 0))
    leaf.append(box('_speil', (-lx + st - .005, lx - st + .005), (a + out * .010, b - out * .010), (.165, 1.705), 'dor', G, 0))
    pivot = Vector((hinge * lx, a if seen else b, 0))
    bm = bmesh.new()
    for ob in leaf:
        bm.from_mesh(ob.data)
        bpy.data.objects.remove(ob, do_unlink=True)
    bmesh.ops.translate(bm, verts=bm.verts, vec=-pivot)
    me = bpy.data.meshes.new(f'Dorblad_{tag}')
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new(f'Dorblad_{tag}', me)
    ob.location = pivot
    g.coll(G).objects.link(ob)
    bevel(setmat(ob, 'dor'), .0018)
    before = set(bpy.data.objects)
    handle(tag + '_inne', -hinge * (lx - .045), a, s, hinge, G)
    handle(tag + '_ute', -hinge * (lx - .045), b, out, hinge, G)
    bpy.context.view_layer.update()
    for o in set(bpy.data.objects) - before:                  # vrideren følger dørbladet
        o.parent = ob
        o.matrix_parent_inverse = ob.matrix_world.inverted()
    if seen:
        for i, z in enumerate((.27, 1.55), 1):
            lathe(f'Hengsel_{tag}_{i}', (hinge * (lx + .004), a + s * .006, z - .045), (0, 0, 1),
                  [(.003, -.004), (.007, 0), (.007, .09), (.003, .094)], 'stal', G, 16)


door('vinskap', 0.0, 1, .055, .095, 1, False)                  # slår ut i soverommet, hengslet til høyre
door('motsatt', -LENGTH, -1, .002, .042, 1, True)              # hengslet til venstre sett fra rommet

# --- Trappeåpning og rekkverk ------------------------------------------------------------
S = 'Trappesjakt'
E0, E1 = SHAFT_Y0 - .040, SHAFT_Y1 + .025                      # synlig kant på åpningen
zz = (-.30, -.004)
for name, x, y in (('foran', (nx, SHAFT_X), (E0, E0 + .05)), ('bak', (nx, SHAFT_X), (E1, E1 - .05)),
                   ('ende', (nx - .02, nx), (SHAFT_Y0, SHAFT_Y1))):
    ob = box('Sjakt_' + name, x, y, zz, 'mork', S, 0)
    panel_uv(ob, 1.17, 1.17, lambda c, k: c.z + 1.17, lambda c, k: c.x if abs(k.y) > .5 else c.y)
box('Trappetopp_bord', (SHAFT_X - .02, SHAFT_X + .10), (E0, E1), (-.04, .0015), 'furu', S, .004)
pts = [(SHAFT_X - .022 - i * .136, i) for i in range(11)]
for tag, edge, d in (('naer', E0, 1), ('fjern', E1, -1)):      # d = retning bort fra åpningen
    sill = edge + d * .092
    box(f'Svill_{tag}', (-HALF, SHAFT_X), (edge + d * .014, sill), (0, .012), 'rekk', S)
    box(f'Svill_{tag}_kant', (nx + .012, SHAFT_X), (edge, edge + d * .014), (-.045, .022), 'list', S)
    post0, post1 = edge + d * .012, edge + d * .050            # spilene står mot åpningen
    box(f'Handloper_{tag}', (-HALF, SHAFT_X + .04), (post1, post1 + d * .034), (RAIL_H - .100, RAIL_H), 'rekk', S, .005)
    for x, i in pts:
        prism(f'Spile_{tag}_{i + 1:02d}', [(post0, .012), (post1, .012), (post1, RAIL_H - .012), (post0 + d * .010, RAIL_H - .016),
                                          (post0, RAIL_H - .030)], 'x', x - .018, x + .018, 'rekk', S, .003)
        lathe(f'Spileskrue_{tag}_{i + 1:02d}', (x, post0 + d * .0005, RAIL_H - .055), (0, -d, 0),
              [(.0055, 0), (.0055, .0012), (.003, .0018)], 'skrue', S, 14)

# --- Ovnsrør -----------------------------------------------------------------------------------
F = 'Fast'
PX, PY, PR, PL = g.PX, g.PY, g.PR, g.PL
seg = 64
c = [(PX + PR * math.cos(2 * math.pi * i / seg), PY + PR * math.sin(2 * math.pi * i / seg)) for i in range(seg)]
smooth(setmat(g.mesh('Ovnsror', [(a, b, .004) for a, b in c] + [(a, b, g.slope_z(a)) for a, b in c],
                     [(i, (i + 1) % seg, seg + (i + 1) % seg, seg + i) for i in range(seg)], 'Hvit', F), 'svart'))
box('Ovnsror_gulvplate', (PX - PL, PX + PL), (PY - PL, PY + PL), (.0005, .004), 'svart', F, .001)
lathe('Ovnsror_gulvring', (PX, PY, .004), (0, 0, 1), [(PR + .012, 0), (PR + .010, .008), (PR, .012)], 'svart', F, 64)
za, zb = g.slope_z(PX - PL), g.slope_z(PX + PL)
prism('Ovnsror_takplate', [(PX - PL, za), (PX + PL, zb), (PX + PL, zb - .005), (PX - PL, za - .005)], 'y', PY - PL, PY + PL, 'svart', F, .001)

# --- Takspotter, bryter, stikk, panelovn -----------------------------------------------------------
for i, y in enumerate((-.76, -2.18, -3.77), 1):
    lathe(f'Takspot_{i}_ring', (.05, y, CEIL + .001), (0, 0, -1), [(.046, 0), (.046, .003), (.042, .006), (.033, .006), (.031, .003)], 'plast', F, 40)
    lathe(f'Takspot_{i}_lys', (.05, y, CEIL - .001), (0, 0, -1), [(.031, 0), (.030, .004)], 'lys', F, 40)
    ld = bpy.data.lights.new(f'Lys_spot_{i}', 'SPOT')
    ld.energy, ld.color, ld.spot_size, ld.spot_blend, ld.shadow_soft_size = 46, (1, .925, .835), math.radians(150), 1.0, .03
    lo = bpy.data.objects.new(f'Lys_spot_{i}', ld)
    lo.location = (.05, y, CEIL - .02)
    g.coll('Lys').objects.link(lo)
box('Bryter_ramme', (-.562, -.480), (0, -.010), (1.125, 1.207), 'plast', F, .003)
lathe('Bryter_hjul', (-.521, -.0095, 1.166), (0, -1, 0), [(.026, 0), (.025, .012), (.022, .015)], 'plast', F, 40)
box('Stikk_ramme', (-.565, -.485), (0, -.010), (.080, .225), 'plast', F, .003)
for i, z in enumerate((.117, .188), 1):
    lathe(f'Stikk_{i}', (-.525, -.0102, z), (0, -1, 0), [(.021, 0), (.021, .0004)], 'hull', F, 32)
    lathe(f'Stikk_{i}_bunn', (-.525, -.0104, z), (0, -1, 0), [(.0185, 0), (.0185, .0006)], 'plast', F, 32)
box('Panelovn', (-HALF + .025, -HALF + .075), (-.72, -1.25), (.10, .44), 'plast', F, .006)
for i in range(22):
    y = -.745 - i * .022
    box(f'Panelovn_rist_{i + 1:02d}', (-HALF + .035, -HALF + .065), (y, y - .010), (.4395, .4405), 'hull', F, 0)

# --- Samsung-skapet (steg 3) -----------------------------------------------------------------------------
import build_vinskap_samsung as samsung
for ob in list(bpy.data.objects):
    if ob.name.startswith('Vinskap_samsung'):
        bpy.data.objects.remove(ob, do_unlink=True)
rot = samsung.build(sys.modules[__name__], (-HALF + .52, -.278, 0), math.radians(90))
samsung.sample_bottles(sys.modules[__name__], rot)

# --- Det svarte skapet (steg 4) ---------------------------------------------------------------------------
import build_vinskap_svart as svart
for ob in list(bpy.data.objects):
    if ob.name.startswith('Vinskap_svart'):
        bpy.data.objects.remove(ob, do_unlink=True)
rot = svart.build(sys.modules[__name__], (.932, -.353, 0), math.radians(-90))
samsung.sample_bottles(sys.modules[__name__], rot)

# --- Møbler og pynt (steg 5) ----------------------------------------------------------------------------------
import build_mobler as mobler
for ob in list(bpy.data.collections['Mobler'].objects):        # plassholderne fra grovmodellen
    bpy.data.objects.remove(ob, do_unlink=True)
mobler.build(sys.modules[__name__])

for coll in list(bpy.data.collections):
    if not coll.objects:
        bpy.data.collections.remove(coll)
bpy.data.orphans_purge(do_recursive=True)

sc = bpy.context.scene
w = bpy.data.worlds.new('Verden')
sc.world = w
w.use_nodes = True
next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND').inputs[1].default_value = 0.0

if __name__ == '__main__':
    out = os.path.join(ROOT, 'loftstue.blend')
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=out)
    bpy.ops.file.make_paths_relative()
    bpy.ops.wm.save_mainfile()
    print('LAGRET', out, 'objekter:', len(bpy.data.objects))
