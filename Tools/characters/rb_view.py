"""Prototype review: renders a Microsoft Rocketbox avatar (MIT) in Blender, posed with THE LAST COUNTY's own clips.

  blender -b -P rb_view.py -- <avatar.fbx> <out.png> [face|body] [hdri] [yaw] [pose] [expr]

pose: 'tpose' | 'clip@t' (Resources/Characters/Anim/<clip>.bytes, t = cycle fraction) | 'armsup'
expr: comma list of blendshape=weight (Rocketbox *_facial.fbx: 15 visemes AA_VI_*, ARKit AK_*, FACS AU_*)

Retarget: our clips are local rotations over an identity rest in T-pose, so a bone's world rotation is the product
down its chain. Each mapped Bip01 bone gets  world = W_ours * T_rb, where T_rb is its rest rotation swung so the bone
points the way the matching MakeHuman bone does in the T-pose. Unmapped bones (face, eyes) follow their parents.
This is the same per-bone world-delta retarget a Unity runtime loader would do, so the review shows what the game would.
Review only: nothing here is shipped.
"""
import bpy, sys, os, math
import numpy as np
from mathutils import Matrix
argv = sys.argv[sys.argv.index('--') + 1:]
fbx, out = argv[0], argv[1]
mode = argv[2] if len(argv) > 2 else 'body'
hdri = argv[3] if len(argv) > 3 else ''
yaw = float(argv[4]) if len(argv) > 4 else 20.0
pose_name = argv[5] if len(argv) > 5 else 'tpose'
expr = argv[6] if len(argv) > 6 else ''
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import mhbase as M, pose as PO

bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
sc.render.engine = 'CYCLES'; sc.cycles.samples = int(os.environ.get('SPP', '48')); sc.cycles.use_denoising = False
sc.render.resolution_x, sc.render.resolution_y = (720, 900) if mode == 'face' else (700, 1100)
sc.render.resolution_percentage = int(os.environ.get('PCT', '100'))
sc.view_settings.view_transform = 'AgX'
bpy.ops.import_scene.fbx(filepath=fbx)
arm = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]
meshes = [o for o in bpy.data.objects if o.type == 'MESH']

# --- normalise: metres, facing +Y, transforms applied -------------------------------------------------------------
def wpos(n): return np.array(arm.matrix_world @ arm.data.bones[n].head_local)
fwd = (wpos('Bip01 LEye') + wpos('Bip01 REye')) / 2 - wpos('Bip01 Head'); fwd[2] = 0; fwd /= np.linalg.norm(fwd)
ang = math.atan2(fwd[1], fwd[0])
arm.matrix_world = Matrix.Rotation(math.pi / 2 - ang, 4, 'Z') @ arm.matrix_world
bpy.context.view_layer.update()
for o in meshes + [arm]:              # unparent (keep world), then bake each object's transform into its data
    mw = o.matrix_world.copy(); o.parent = None; o.matrix_world = mw
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
bpy.context.view_layer.update()
for o in meshes:
    for md in o.modifiers:
        if md.type == 'ARMATURE': md.object = arm
feet = min(wpos(n)[2] for n in ('Bip01 L Toe0', 'Bip01 R Toe0')) - 0.02
H = wpos('Bip01 Head')[2] + 0.12 - feet          # approx. stature for framing

# --- materials ---------------------------------------------------------------------------------------------------
TEXD = os.path.join(os.path.dirname(os.path.dirname(fbx)), 'Textures')
def tex(N, name, nonc=False):
    p = os.path.join(TEXD, name + '.tga')
    if not os.path.exists(p): return None
    t = N.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(p, check_existing=True)
    if nonc: t.image.colorspace_settings.name = 'Non-Color'
    return t
for o in meshes:
    for slot in o.material_slots:
        m = slot.material; base = m.name.split('.')[0]; m.use_nodes = True
        nt = m.node_tree; N = nt.nodes; L = nt.links
        for n in list(N): N.remove(n)
        outn = N.new('ShaderNodeOutputMaterial'); b = N.new('ShaderNodeBsdfPrincipled'); L.new(b.outputs[0], outn.inputs[0])
        part = base.split('_', 1)[1] if '_' in base else base      # body | head | opacity | equipment ...
        c = tex(N, base + '_color'); n_ = tex(N, base + '_normal', True); s = tex(N, base + '_specular', True)
        if c: L.new(c.outputs['Color'], b.inputs['Base Color'])
        if part == 'opacity' and c:
            L.new(c.outputs['Alpha'], b.inputs['Alpha']); m.blend_method = 'HASHED'
            b.inputs['Roughness'].default_value = 0.55
        elif s:
            # Max specular level map -> roughness (bright = glossy), same remap the URP import would use for smoothness
            sep = N.new('ShaderNodeSeparateColor'); L.new(s.outputs['Color'], sep.inputs[0])
            mr = N.new('ShaderNodeMapRange'); mr.inputs[3].default_value = 0.78; mr.inputs[4].default_value = 0.42
            L.new(sep.outputs[0], mr.inputs[0]); L.new(mr.outputs[0], b.inputs['Roughness'])
        if n_:
            nm = N.new('ShaderNodeNormalMap'); nm.inputs['Strength'].default_value = 1.0
            L.new(n_.outputs['Color'], nm.inputs['Color']); L.new(nm.outputs[0], b.inputs['Normal'])
        if part == 'head':
            # URP has no SSS: the game would use the same lit shader; a small Cycles SSS is shown only as a reference
            b.inputs['Subsurface Weight'].default_value = float(os.environ.get('SSS', '0.0'))
            b.inputs['Subsurface Radius'].default_value = (0.9, 0.35, 0.2); b.inputs['Subsurface Scale'].default_value = 0.006
        b.inputs['Specular IOR Level'].default_value = 0.5

# --- facial blendshapes ----------------------------------------------------------------------------------------------
for kv in [e for e in expr.split(',') if '=' in e]:
    k, v = kv.split('=')
    for o in meshes:
        kb = o.data.shape_keys.key_blocks.get(k) if o.data.shape_keys else None
        if kb: kb.value = float(v)

# --- retarget one frame of a game clip -------------------------------------------------------------------------------
TL = M.read_tlcc(os.path.join(HERE, '../../Assets/TheLastCounty/Resources/Characters/Meshes/harper.bytes'))
names = [b[0] for b in TL['bones']]
def ub(v): return np.array([v[0], v[2], v[1]])        # unity -> blender (as blender_view.py)
P_ = np.array([[1, 0, 0], [0, 0, 1], [0, 1, 0]], float)
MAP = {'Bip01 Pelvis': 'root', 'Bip01 Spine': 'spine04', 'Bip01 Spine1': 'spine03', 'Bip01 Spine2': 'spine01',
       'Bip01 Neck': 'neck01', 'Bip01 Head': 'head'}
for S, s in (('L', 'L'), ('R', 'R')):
    MAP.update({f'Bip01 {S} Clavicle': f'shoulder01.{s}', f'Bip01 {S} UpperArm': f'upperarm01.{s}',
                f'Bip01 {S} Forearm': f'lowerarm01.{s}', f'Bip01 {S} Hand': f'wrist.{s}',
                f'Bip01 {S} Thigh': f'upperleg01.{s}', f'Bip01 {S} Calf': f'lowerleg01.{s}', f'Bip01 {S} Foot': f'foot.{s}'})
    for fi in range(5):
        for seg in range(3):
            MAP[f'Bip01 {S} Finger{fi}{"" if seg == 0 else seg}'] = f'finger{fi + 1}-{seg + 1}.{s}'
# direction pairs (rb child, ours child) used to swing each rb bone onto the T-pose direction
DIRS = {}
for rb, ours in MAP.items():
    kids = [b for b in arm.data.bones[rb].children if b.name in MAP] if rb in arm.data.bones else []
    if rb.endswith('Clavicle'): kids = [arm.data.bones[rb.replace('Clavicle', 'UpperArm')]]
    if rb.endswith('Hand'): kids = [arm.data.bones[rb.replace('Hand', 'Finger2')]]
    if rb.endswith('Spine2'): kids = [arm.data.bones['Bip01 Neck']]
    if rb.endswith('Pelvis') or rb.endswith('Spine') and not kids: kids = []
    limb = any(k in rb for k in ('Clavicle', 'Arm', 'Hand', 'Finger', 'Thigh', 'Calf'))   # spine/neck keep their own rest curve
    if len(kids) == 1 and limb:
        DIRS[rb] = (kids[0].name, MAP[kids[0].name])

def swing(a, b):
    a = a / np.linalg.norm(a); b = b / np.linalg.norm(b); v = np.cross(a, b); c = float(np.dot(a, b))
    if np.linalg.norm(v) < 1e-8: return np.eye(3)
    K = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]])
    return np.eye(3) + K + K @ K * (1 / (1 + c))

def ours_world(L):
    W = [None] * len(TL['bones'])
    for i, (n, p, h) in enumerate(TL['bones']): W[i] = L[i] if p < 0 else W[p] @ L[i]
    return W

rest = {b.name: np.array(b.matrix_local) for b in arm.data.bones}
T = {}
for b in arm.data.bones:              # T-pose rest rotation per rb bone (parent swing inherited down the chain)
    R = rest[b.name][:3, :3].copy()
    if b.name in DIRS:
        kid, ok = DIRS[b.name]
        d_rb = rest[kid][:3, 3] - rest[b.name][:3, 3]
        d_us = ub(TL['bones'][names.index(ok)][2]) - ub(TL['bones'][names.index(MAP[b.name])][2])
        # the A-pose -> T-pose swing must be measured on the already-swung parent chain
        par = b.parent
        Gp = T[par.name] @ np.linalg.inv(rest[par.name][:3, :3]) if par is not None and par.name in T else np.eye(3)
        R = swing(Gp @ d_rb, d_us) @ Gp @ R
    elif b.parent is not None and b.parent.name in T:
        R = T[b.parent.name] @ np.linalg.inv(rest[b.parent.name][:3, :3]) @ R
    T[b.name] = R

def apply_pose(Wb, root_off):
    pb = arm.pose.bones; Mw = {}
    for b in arm.data.bones:          # parents first (bones are stored in hierarchy order)
        p = b.parent
        if p is None: head = rest[b.name][:3, 3] + root_off
        else:
            Rp = Mw[p.name][:3, :3]          # offset is fixed in the parent's frame (A-pose rest frame == swung frame)
            head = Mw[p.name][:3, 3] + Rp @ np.linalg.inv(T[p.name]) @ T[p.name] @ np.linalg.inv(rest[p.name][:3, :3]) @ (rest[b.name][:3, 3] - rest[p.name][:3, 3])
        if b.name in MAP and MAP[b.name] in names:
            R = Wb[names.index(MAP[b.name])] @ T[b.name]
        elif p is not None:
            R = Mw[p.name][:3, :3] @ np.linalg.inv(T[p.name]) @ T[b.name]
        else: R = T[b.name]
        m = np.eye(4); m[:3, :3] = R; m[:3, 3] = head; Mw[b.name] = m
    global Mw_dbg; Mw_dbg = Mw
    for b in arm.data.bones:          # matrix_basis from wanted armature-space matrices
        Rk = rest[b.name]
        if b.parent is None: Bm = np.linalg.inv(Rk) @ Mw[b.name]
        else:
            Rp = rest[b.parent.name]
            Bm = np.linalg.inv(Rk) @ Rp @ np.linalg.inv(Mw[b.parent.name]) @ Mw[b.name]
        pb[b.name].matrix_basis = Matrix(Bm.tolist())

hipH = rest['Bip01 Pelvis'][2, 3] - feet
if pose_name == 'rest':
    Mw_dbg = {b.name: rest[b.name] for b in arm.data.bones}
elif pose_name == 'tpose':
    Wb = [np.eye(3)] * len(names); apply_pose(Wb, np.zeros(3))
else:
    if pose_name == 'armsup':
        L, ro = PO.local_rots(TL, None, 0, PO.arms_up(TL))
    else:
        clip, _, t = pose_name.partition('@'); L, ro = PO.local_rots(TL, clip, float(t or 0))
    ro = ro / TL['bones'][0][2][1]                    # back to hip heights
    Wu = ours_world(L)
    if os.environ.get('FACEFWD'):      # face close-ups: head and neck level, facing forward (no look-around in the shot)
        for n in ('neck01', 'neck02', 'neck03', 'head'): Wu[names.index(n)] = np.eye(3)
    Wb = [P_ @ w @ P_ for w in Wu]
    apply_pose(Wb, np.array([0, 0, ro[1] * hipH]))   # in place (no forward travel), like the other review sheets
bpy.context.view_layer.update()
if os.environ.get('RBDEBUG'):
    dg = bpy.context.evaluated_depsgraph_get(); ob = meshes[0]; ev = ob.evaluated_get(dg); me = ev.to_mesh()
    gi = {g.name: g.index for g in ob.vertex_groups}
    for gname in ['Bip01 R Hand', 'Bip01 L Hand', 'Bip01 R Forearm']:
        vs = [v.index for v in ob.data.vertices if any(g.group == gi[gname] and g.weight > 0.9 for g in v.groups)]
        P = np.array([me.vertices[i].co[:] for i in vs]); P0 = np.array([ob.data.vertices[i].co[:] for i in vs])
        print('DBGV', gname, len(vs), 'posed mean', np.round(P.mean(0), 3), 'rest mean', np.round(P0.mean(0), 3), 'obj', ob.matrix_world.to_translation()[:], ob.parent)
    for n in ['Bip01 R Clavicle', 'Bip01 R UpperArm', 'Bip01 R Forearm', 'Bip01 R Hand', 'Bip01 Spine2', 'Bip01 Neck']:
        pbn = arm.pose.bones[n]; got = np.array(pbn.matrix)
        print('DBG', n, 'want', np.round(Mw_dbg[n][:3, 3], 3), np.round(Mw_dbg[n][:3, 1], 2), 'got', np.round(got[:3, 3], 3), np.round(got[:3, 1], 2),
              'restY', np.round(rest[n][:3, 1], 2), 'T_Y', np.round(T[n][:, 1], 2))

# bake the deformed mesh (pose + blendshapes) into a static copy, so the render shows exactly the evaluated result
dg = bpy.context.evaluated_depsgraph_get()
for o in list(meshes):
    me2 = bpy.data.meshes.new_from_object(o.evaluated_get(dg), preserve_all_data_layers=True, depsgraph=dg)
    o2 = bpy.data.objects.new(o.name + '_posed', me2); sc.collection.objects.link(o2)
    bpy.data.objects.remove(o)
meshes = [o for o in sc.collection.objects if o.type == 'MESH']
arm.hide_render = True

# --- light, camera ---------------------------------------------------------------------------------------------------
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True
if hdri and os.path.exists(hdri):
    env = w.node_tree.nodes.new('ShaderNodeTexEnvironment'); env.image = bpy.data.images.load(hdri)
    mp = w.node_tree.nodes.new('ShaderNodeMapping'); tc = w.node_tree.nodes.new('ShaderNodeTexCoord')
    mp.inputs['Rotation'].default_value = (0, 0, math.radians(110))
    w.node_tree.links.new(tc.outputs['Generated'], mp.inputs['Vector']); w.node_tree.links.new(mp.outputs['Vector'], env.inputs['Vector'])
    w.node_tree.links.new(env.outputs['Color'], w.node_tree.nodes['Background'].inputs['Color'])
    w.node_tree.nodes['Background'].inputs['Strength'].default_value = 0.9
sun = bpy.data.lights.new('sun', 'SUN'); sun.energy = 2.6; sun.angle = math.radians(3)
so = bpy.data.objects.new('sun', sun); sc.collection.objects.link(so); so.rotation_euler = (math.radians(55), 0, math.radians(-35))
cam = bpy.data.cameras.new('cam'); co = bpy.data.objects.new('cam', cam); sc.collection.objects.link(co); sc.camera = co
eyes = (np.array(arm.matrix_world @ arm.pose.bones['Bip01 LEye'].head) + np.array(arm.matrix_world @ arm.pose.bones['Bip01 REye'].head)) / 2
if mode == 'face': tgt = (eyes[0], eyes[1], eyes[2] - 0.05); dist = 0.75; cam.lens = 85
else: tgt = (0, 0, feet + H * 0.5); dist = 3.0; cam.lens = 50
a = math.radians(yaw)
co.location = (tgt[0] + math.sin(a) * dist, tgt[1] + math.cos(a) * dist, tgt[2] + (0.02 if mode == 'face' else 0.1))
d = np.array(tgt) - np.array(co.location); d /= np.linalg.norm(d)
co.rotation_euler = (math.atan2(math.hypot(d[0], d[1]), -d[2]), 0, math.atan2(d[1], d[0]) - math.pi / 2)
sc.render.filepath = out
print('RB', os.path.basename(fbx), 'verts', sum(len(o.data.vertices) for o in meshes), 'tris', sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in meshes), 'H', round(H, 3), 'hip', round(hipH, 3))
bpy.ops.render.render(write_still=True)
