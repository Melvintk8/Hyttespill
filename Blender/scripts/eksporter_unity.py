"""Eksporterer loftstua til Unity: Assets/Loftstue/Modeller/*.fbx, teksturer og materialer.json.

Kjør etter build_loftstue_rom.py:
  /Applications/Blender.app/Contents/MacOS/Blender -b Blender/loftstue.blend -P Blender/scripts/eksporter_unity.py

.blend-filen endres ikke. Delene slås sammen per gruppe så Unity får få objekter å tegne.
Eksempelflaskene eksporteres ikke, bare én flaskemodell.
"""
import json
import os
import shutil
import bpy
import bmesh
from mathutils import Matrix, Vector

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, 'Assets', 'Loftstue')
MODELS, TEX = os.path.join(OUT, 'Modeller'), os.path.join(OUT, 'Teksturer')
os.makedirs(MODELS, exist_ok=True)
os.makedirs(TEX, exist_ok=True)
scene = bpy.context.scene
D = bpy.data.objects
CENTER = Vector((0, -2.25, 1.0))


def srgb(c):
    return [round(12.92 * v if v <= .0031308 else 1.055 * v ** (1 / 2.4) - .055, 4) for v in c]


# --- Materialer som data ------------------------------------------------------------------
mats = []
for m in bpy.data.materials:
    if not m.use_nodes or not m.name.startswith('M_'):
        continue
    b = next((n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None)
    if b is None:
        continue
    tex = [n.image for n in m.node_tree.nodes if n.type == 'TEX_IMAGE']
    e = dict(navn=m.name, farge=srgb(b.inputs['Base Color'].default_value[:3]), alfa=round(b.inputs['Alpha'].default_value, 3),
             ruhet=round(b.inputs['Roughness'].default_value, 3), metall=round(b.inputs['Metallic'].default_value, 3),
             lys=round(b.inputs['Emission Strength'].default_value, 3), farge_tekstur='', normal_tekstur='')
    for im in tex:
        src = bpy.path.abspath(im.filepath)
        shutil.copyfile(src, os.path.join(TEX, os.path.basename(src)))
        e['normal_tekstur' if 'normal' in os.path.basename(src) else 'farge_tekstur'] = os.path.basename(src)
    mats.append(e)
json.dump(dict(materialer=mats), open(os.path.join(OUT, 'materialer.json'), 'w'), indent=1, ensure_ascii=False)

# --- Gjør alt til rene mesh ------------------------------------------------------------------
# Rødvinsskapet er likt det svarte, så Unity trenger bare å vite hvor det står
rodvin = D['Vinskap_rodvin'].matrix_world.copy()
for o in [D['Vinskap_rodvin']] + list(D['Vinskap_rodvin'].children_recursive):
    D.remove(o, do_unlink=True)
bottle = bpy.data.meshes['Flaske_bordeaux'].copy()
for o in [o for o in D if o.name.startswith('Eksempelflaske_')]:
    D.remove(o, do_unlink=True)


def select(obs, active=None):
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = active or obs[0]


groups = {c.name: [o for o in c.objects if o.type == 'MESH'] for c in bpy.data.collections}
allmesh = [o for o in D if o.type == 'MESH']
select(allmesh)
bpy.ops.object.make_single_user(object=True, obdata=True)
bpy.ops.object.convert(target='MESH')
flipped = 0
for o in allmesh:                                     # Unity tegner bare forsiden av flatene
    bm = bmesh.new()
    bm.from_mesh(o.data)
    if all(e.is_manifold for e in bm.edges):
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    else:
        for f in bm.faces:
            c = o.matrix_world @ f.calc_center_median()
            n = o.matrix_world.to_3x3() @ f.normal
            bad = False
            if o.name in {q.name for q in groups.get('Rom', [])}:
                bad = n.dot(CENTER - c) < 0
            elif o.name.startswith('Svart_symbol'):
                bad = f.normal.y > 0
            elif o.name == 'Stolunderlag':
                bad = f.normal.z < 0
            elif o.name == 'Ovnsror':
                bad = n.dot(Vector((c.x - D['Ovnsror_gulvplate'].bound_box[0][0] - .28, c.y - D['Ovnsror_gulvplate'].bound_box[0][1] - .28, 0))) < 0
            if bad:
                f.normal_flip()
                flipped += 1
    bm.to_mesh(o.data)
    bm.free()


def join(obs, name, active=None):
    act = active or next((o for o in obs if o.matrix_local == Matrix()), obs[0])
    select(obs, act)
    if len(obs) > 1:
        bpy.ops.object.join()
    act.name = name
    act.data.name = name
    return act


def empty(name, m, coll=scene.collection):
    o = D.new(name, None)
    o.empty_display_size = .1
    coll.objects.link(o)
    o.matrix_world = m
    return o


room = [empty('Anker_Vinskap_rodvin', rodvin)]
# Dørbladene beholder origo i hengselen
for tag in ('vinskap', 'motsatt'):
    leaf = D['Dorblad_' + tag]
    room.append(join([leaf] + list(leaf.children), leaf.name, leaf))
used = {o.name for o in room}
cab = ('Vinskap_svart', 'Vinskap_rodvin')
for cname, obs in groups.items():
    if cname in cab or cname == 'Eksempelflasker':
        continue
    obs = [o for o in bpy.data.collections[cname].objects if o.type == 'MESH' and o.name not in used]
    if not obs:
        continue
    select(obs)
    bpy.ops.object.parent_clear(type='CLEAR_KEEP_TRANSFORM')
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    room.append(join(obs, cname + '_mesh'))

pieces = {}
for root, door, pre in (('Vinskap_svart', 'Svart_dor', 'Svart'),):
    R, H = D[root], D[door]
    room.append(empty('Anker_' + root, R.matrix_world.copy()))
    R.matrix_world = Matrix()
    bpy.context.view_layer.update()
    body = [o for o in R.children if o.type == 'MESH']
    select(body)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    b = join(body, pre + '_kropp')
    d = join([o for o in H.children if o.type == 'MESH'], pre + '_dorblad')
    pieces[root] = [R, H, b, d] + [o for o in R.children if o.name.startswith('Plass_')]
for i in (1, 2, 3):
    room.append(empty(f'Anker_lys_{i}', Matrix.Translation(D[f'Lys_spot_{i}'].location)))
room.append(empty('Anker_spiller', Matrix.Translation((.30, -1.55, 0))))

bo = D.new('Flaske_bordeaux', bottle)
scene.collection.objects.link(bo)


def export(name, obs):
    select(obs)
    bpy.ops.export_scene.fbx(filepath=os.path.join(MODELS, name + '.fbx'), use_selection=True, object_types={'MESH', 'EMPTY'},
                             apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', use_mesh_modifiers=True,
                             mesh_smooth_type='OFF', use_tspace=False, add_leaf_bones=False, bake_anim=False, use_custom_props=True)


export('Loftstue_rom', room)
for k, v in pieces.items():
    export(k, v)
export('Flaske_bordeaux', [bo])
print('EKSPORT rom', len(room), 'snudde flater', flipped, 'materialer', len(mats),
      'trekanter', sum(len(p.vertices) - 2 for o in room if o.type == 'MESH' for p in o.data.polygons))
