"""Microsoft Rocketbox avatar (MIT, (c) 2020 Microsoft) -> THE LAST COUNTY character file (TLCC v2).

  blender -b -P rb_convert.py -- <Avatar_facial.fbx> <game_id> <meshes_dir> <tex_dir> [tex_size] [lead]

What it does, so every existing system keeps working on the new body:
  * the avatar is posed into the game's T-pose (the rest of every TLCA clip: identity local rotations) with the same
    retarget the Blender review used (rb_view.py), and the deformed mesh becomes the new bind pose;
  * the skin weights move from the 80 Biped bones onto the game's 77 MakeHuman bone NAMES and ORDER (root, spine05..01,
    upperarm01.L, wrist.R, finger2-1.L, eye.L, jaw ...), placed at the avatar's own joints. Clips, FpsArms, the player view,
    NPC rigs, look-at and hit reactions find the bones they already look up;
  * the facial blendshapes the game drives (15 visemes, 30 ARKit shapes: blinks, brows, smiles, frowns, jaw) are baked in
    the T-pose bind space and appended as a TLBS block (TLCC version 2). Older files (version 1) are unchanged;
  * textures: color -> <id>_<part>_d, normal -> _n, specular -> smoothness in the alpha of a _m mask (URP Lit), and the
    alpha-tested hair/lash sheet -> <id>_opacity_d.
Output names are prefixed "rb_" (rb_harper.bytes ...): the original characters stay in place as the fallback.
"""
import bpy, sys, os, math, struct
import numpy as np
from mathutils import Matrix
from PIL import Image

argv = sys.argv[sys.argv.index('--') + 1:]
fbx, gid, out_mesh, out_tex = argv[0], argv[1], argv[2], argv[3]
TEX = int(argv[4]) if len(argv) > 4 else 1024
LEAD = len(argv) > 5 and argv[5] == 'lead'
# materials left out of the game mesh (rb_cast.txt "drop=helmet+tools"): hard hats, caps and tool belts of the profession avatars
DROP = set(o for o in (argv[6] if len(argv) > 6 else '').split('+') if o and o != '-')
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import mhbase as M
OUT = 'rb_' + gid

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=fbx)
arm = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]
meshes = [o for o in bpy.data.objects if o.type == 'MESH']

# --- normalise: metres, facing +Y, transforms applied (as rb_view.py) ------------------------------------------------
def wpos(n): return np.array(arm.matrix_world @ arm.data.bones[n].head_local)
fwd = (wpos('Bip01 LEye') + wpos('Bip01 REye')) / 2 - wpos('Bip01 Head'); fwd[2] = 0; fwd /= np.linalg.norm(fwd)
ang = math.atan2(fwd[1], fwd[0])
arm.matrix_world = Matrix.Rotation(math.pi / 2 - ang, 4, 'Z') @ arm.matrix_world
bpy.context.view_layer.update()
for o in meshes + [arm]:
    mw = o.matrix_world.copy(); o.parent = None; o.matrix_world = mw
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
bpy.context.view_layer.update()
for o in meshes:
    for md in o.modifiers:
        if md.type == 'ARMATURE': md.object = arm

# --- game skeleton (names, order, parents and T-pose directions from the shipped Harper) ----------------------------
TL = M.read_tlcc(os.path.join(HERE, '../../Assets/TheLastCounty/Resources/Characters/Meshes/harper.bytes'))
NB = 77                                              # the clip skeleton (TLCA bone count); face units are not used
names = [b[0] for b in TL['bones'][:NB]]; parents = [b[1] for b in TL['bones'][:NB]]
mh = {b[0]: np.array(b[2]) for b in TL['bones'][:NB]}
def ub(v): return np.array([v[0], v[2], v[1]])        # unity <-> blender (y/z swap, its own inverse)
MAP = {'Bip01 Pelvis': 'root', 'Bip01 Spine': 'spine04', 'Bip01 Spine1': 'spine03', 'Bip01 Spine2': 'spine01',
       'Bip01 Neck': 'neck01', 'Bip01 Head': 'head'}
for S in ('L', 'R'):
    MAP.update({f'Bip01 {S} Clavicle': f'shoulder01.{S}', f'Bip01 {S} UpperArm': f'upperarm01.{S}',
                f'Bip01 {S} Forearm': f'lowerarm01.{S}', f'Bip01 {S} Hand': f'wrist.{S}',
                f'Bip01 {S} Thigh': f'upperleg01.{S}', f'Bip01 {S} Calf': f'lowerleg01.{S}', f'Bip01 {S} Foot': f'foot.{S}'})
    for fi in range(5):
        for seg in range(3):
            MAP[f'Bip01 {S} Finger{fi}{"" if seg == 0 else seg}'] = f'finger{fi + 1}-{seg + 1}.{S}'
POSMAP = dict(MAP); POSMAP.update({'Bip01 LEye': 'eye.L', 'Bip01 REye': 'eye.R', 'Bip01 MJaw': 'jaw'})

DIRS = {}
for rb in MAP:
    kids = [b for b in arm.data.bones[rb].children if b.name in MAP]
    if rb.endswith('Clavicle'): kids = [arm.data.bones[rb.replace('Clavicle', 'UpperArm')]]
    if rb.endswith('Hand'): kids = [arm.data.bones[rb.replace('Hand', 'Finger2')]]
    if rb.endswith('Spine2'): kids = [arm.data.bones['Bip01 Neck']]
    limb = any(k in rb for k in ('Clavicle', 'Arm', 'Forearm', 'Hand', 'Finger', 'Thigh', 'Calf'))
    if len(kids) == 1 and limb: DIRS[rb] = (kids[0].name, MAP[kids[0].name])

def swing(a, b):
    a = a / np.linalg.norm(a); b = b / np.linalg.norm(b); v = np.cross(a, b); c = float(np.dot(a, b))
    if np.linalg.norm(v) < 1e-8: return np.eye(3)
    K = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]])
    return np.eye(3) + K + K @ K * (1 / (1 + c))

rest = {b.name: np.array(b.matrix_local) for b in arm.data.bones}
T = {}
for b in arm.data.bones:
    R = rest[b.name][:3, :3].copy()
    if b.name in DIRS:
        kid, ok = DIRS[b.name]
        d_rb = rest[kid][:3, 3] - rest[b.name][:3, 3]
        d_us = ub(mh[ok]) - ub(mh[MAP[b.name]])
        par = b.parent
        Gp = T[par.name] @ np.linalg.inv(rest[par.name][:3, :3]) if par is not None and par.name in T else np.eye(3)
        R = swing(Gp @ d_rb, d_us) @ Gp @ R
    elif b.parent is not None and b.parent.name in T:
        R = T[b.parent.name] @ np.linalg.inv(rest[b.parent.name][:3, :3]) @ R
    T[b.name] = R

# T-pose: every mapped bone at its swung rest; heads follow the parents
pb = arm.pose.bones; Mw = {}
for b in arm.data.bones:
    p = b.parent
    if p is None: head = rest[b.name][:3, 3]
    else: head = Mw[p.name][:3, 3] + Mw[p.name][:3, :3] @ np.linalg.inv(rest[p.name][:3, :3]) @ (rest[b.name][:3, 3] - rest[p.name][:3, 3])
    m = np.eye(4); m[:3, :3] = T[b.name]; m[:3, 3] = head; Mw[b.name] = m
for b in arm.data.bones:
    Rk = rest[b.name]
    Bm = np.linalg.inv(Rk) @ Mw[b.name] if b.parent is None else np.linalg.inv(Rk) @ rest[b.parent.name] @ np.linalg.inv(Mw[b.parent.name]) @ Mw[b.name]
    pb[b.name].matrix_basis = Matrix(Bm.tolist())
bpy.context.view_layer.update()

# --- evaluate the T-posed mesh (and every exported blendshape) --------------------------------------------------------
VIS = ['AA_VI_%02d_%s' % (i, n) for i, n in enumerate(['Sil', 'PP', 'FF', 'TH', 'DD', 'KK', 'CH', 'SS', 'nn', 'RR', 'aa', 'E', 'I', 'O', 'U'])][1:]
AK = ['BrowDownLeft', 'BrowDownRight', 'BrowInnerUp', 'BrowOuterUpLeft', 'BrowOuterUpRight', 'CheekSquintLeft', 'CheekSquintRight',
      'EyeBlinkLeft', 'EyeBlinkRight', 'EyeLookDownLeft', 'EyeLookDownRight', 'EyeLookUpLeft', 'EyeLookUpRight', 'EyeSquintLeft', 'EyeSquintRight',
      'EyeWideLeft', 'EyeWideRight', 'JawOpen', 'MouthFrownLeft', 'MouthFrownRight', 'MouthFunnel', 'MouthLowerDownLeft', 'MouthLowerDownRight',
      'MouthPressLeft', 'MouthPressRight', 'MouthPucker', 'MouthSmileLeft', 'MouthSmileRight', 'MouthStretchLeft', 'MouthStretchRight',
      'MouthUpperUpLeft', 'MouthUpperUpRight', 'NoseSneerLeft', 'NoseSneerRight', 'MouthClose', 'MouthRollLower', 'CheekPuff']

def evaluate(o):
    dg = bpy.context.evaluated_depsgraph_get()
    ev = o.evaluated_get(dg); me = ev.to_mesh()
    me.calc_normals_split()
    co = np.empty(len(me.vertices) * 3); me.vertices.foreach_get('co', co)
    ln = np.empty(len(me.loops) * 3); me.loops.foreach_get('normal', ln)
    ev.to_mesh_clear()
    return co.reshape(-1, 3), ln.reshape(-1, 3)

def to_unity(a): return a[:, [0, 2, 1]]

parts = []          # per mesh object: unity verts, tris per material, shapes
for o in meshes:
    me = o.data
    kb = me.shape_keys.key_blocks if me.shape_keys else None
    if kb:
        for k in kb: k.value = 0.0
    bpy.context.view_layer.update()
    P0, N0 = evaluate(o)
    shapes = {}
    if kb:
        full = {k.name.split('_', 2)[-1] if k.name.startswith('AK_') else k.name: k.name for k in kb}
        for want in VIS + AK:
            kn = full.get(want)
            if kn is None: print('RBC missing shape', want); continue
            kb[kn].value = 1.0; bpy.context.view_layer.update()
            P1, N1 = evaluate(o); kb[kn].value = 0.0
            shapes['AK_' + want if want in AK else want] = (P1 - P0, N1 - N0)
        bpy.context.view_layer.update()
    # unity vertices: one per (vertex, uv, normal)
    me.calc_loop_triangles()
    uvl = me.uv_layers.active.data
    uv = np.empty(len(me.loops) * 2); uvl.foreach_get('uv', uv); uv = uv.reshape(-1, 2)
    lv = np.empty(len(me.loops), dtype=np.int64); me.loops.foreach_get('vertex_index', lv)
    key = {}; first_loop = []; vtx = []
    loop_to_u = np.empty(len(me.loops), dtype=np.int64)
    for li in range(len(me.loops)):
        k = (int(lv[li]), round(uv[li, 0], 5), round(uv[li, 1], 5), tuple(np.round(N0[li], 3)))
        u = key.get(k)
        if u is None: u = key[k] = len(vtx); vtx.append(int(lv[li])); first_loop.append(li)
        loop_to_u[li] = u
    vtx = np.array(vtx); first_loop = np.array(first_loop)
    tris = {}
    for t in me.loop_triangles:
        l = t.loops
        tris.setdefault(t.material_index, []).append((loop_to_u[l[0]], loop_to_u[l[2]], loop_to_u[l[1]]))   # mirrored space flips winding
    # weights onto game bones
    gname = {g.index: g.name for g in o.vertex_groups}
    def target(bn):
        b = arm.data.bones.get(bn)
        while b is not None:
            if b.name in ('Bip01 LEye', 'Bip01 REye', 'Bip01 MJaw'): return POSMAP[b.name]
            if b.name.endswith('Toe0'): return MAP[b.name.replace('Toe0', 'Foot')]
            if b.name in MAP: return MAP[b.name]
            b = b.parent
        return 'root'
    tcache = {}
    W = np.zeros((len(me.vertices), NB))
    for v in me.vertices:
        for g in v.groups:
            if g.weight <= 0: continue
            n = gname.get(g.group)
            if n is None: continue
            if n not in tcache: tcache[n] = names.index(target(n))
            W[v.index, tcache[n]] += g.weight
    parts.append(dict(o=o, P=to_unity(P0[vtx]), N=to_unity(N0[first_loop]), UV=uv[first_loop], W=W[vtx], tris=tris,
                      shapes={k: (to_unity(d[0][vtx]), to_unity(d[1][first_loop])) for k, d in shapes.items()},
                      mats=[m.name for m in me.materials]))

# --- merge, feet on the ground ---------------------------------------------------------------------------------------
P = np.concatenate([p['P'] for p in parts]); feet = P[:, 1].min(); P[:, 1] -= feet
N = np.concatenate([p['N'] for p in parts]); N /= np.maximum(np.linalg.norm(N, axis=1, keepdims=True), 1e-9)
UV = np.concatenate([p['UV'] for p in parts]); Wf = np.concatenate([p['W'] for p in parts])
order = np.argsort(-Wf, axis=1)[:, :4]
B = order.astype(np.int32); W4 = np.take_along_axis(Wf, order, 1)
s = W4.sum(1, keepdims=True); W4 = np.where(s > 1e-9, W4 / np.maximum(s, 1e-9), np.array([[1, 0, 0, 0]]))
B[s[:, 0] <= 1e-9] = 0
print('RBC unweighted verts', int((s[:, 0] <= 1e-9).sum()))

# bone heads: mapped bones at the avatar's T-pose joints, the rest in between as on the game skeleton
heads = {}
for rb, ours in POSMAP.items():
    if rb in Mw: heads[ours] = ub(Mw[rb][:3, 3]) - np.array([0, feet, 0])
kids = {n: [names[i] for i in range(NB) if parents[i] == names.index(n)] for n in names}
def mapped_desc(n):
    for k in kids[n]:
        if k in heads: return k
        d = mapped_desc(k)
        if d: return d
    return None
for n in names:              # parents come first in the file order
    if n in heads: continue
    a = names[parents[names.index(n)]]; d = mapped_desc(n)
    if d is None: heads[n] = heads[a] + (mh[n] - mh[a]); continue
    seg = mh[d] - mh[a]; t = float(np.clip(np.dot(mh[n] - mh[a], seg) / max(np.dot(seg, seg), 1e-9), 0, 1))
    heads[n] = heads[a] + (heads[d] - heads[a]) * t
bones = [[n, parents[i], tuple(float(x) for x in heads[n])] for i, n in enumerate(names)]
height = float(P[:, 1].max())

# --- materials and textures ----------------------------------------------------------------------------------------
TEXD = os.path.join(os.path.dirname(os.path.dirname(fbx)), 'Textures')
os.makedirs(out_tex, exist_ok=True); os.makedirs(out_mesh, exist_ok=True)
def load(name):
    for suffix in ('', '_a'):              # a few avatars ship variant sheets only (Chef_Female_01: head_color_a)
        p = os.path.join(TEXD, name + suffix + '.tga')
        if os.path.exists(p): return Image.open(p)
    return None
def save_tex(img, name, size, mode, fmt='png'):
    img = img.convert(mode)
    if img.size[0] != size: img = img.resize((size, size), Image.LANCZOS)
    path = os.path.join(out_tex, name + '.' + fmt)
    if fmt == 'jpg': img.save(path, quality=92, optimize=True, subsampling=0)
    else: img.save(path, optimize=True)
    return name
subs = []; offs = 0; done = {}
for p in parts:
    for mi, tl in sorted(p['tris'].items()):
        mname = p['mats'][mi].split('.')[0].replace('_A_', '_')   # variant material (f110_A_head) uses <prefix>_head_color_a
        part = mname.split('_', 1)[1] if '_' in mname else mname
        if part in DROP: print('RBC dropped material', mname); continue
        tri = np.array(tl, dtype=np.int64) + offs
        # cut-out parts: hair/lashes ("<prefix>_opacity") and see-through extras such as glasses ("_glasses_opacity_color")
        cut = part == 'opacity' or (load(mname + '_color') is None and load(mname + '_opacity_color') is not None)
        kind = 'hair' if cut else 'body' if part == 'head' else 'cloth'
        tname = OUT + '_' + part
        size = TEX if (part in ('head', 'body') or LEAD) else min(TEX, 1024)
        if cut: size = min(size, 1024)
        if tname not in done:
            c = load(mname + '_color'); n_ = load(mname + '_normal'); sp = load(mname + '_specular')
            if cut:
                save_tex(c if c is not None else load(mname + '_opacity_color'), tname + '_d', size, 'RGBA'); done[tname] = ('', '')
            elif c is None:
                raise SystemExit('RBC error: no colour texture for material ' + mname)
            else:
                save_tex(c, tname + '_d', size, 'RGB', 'jpg')
                nt = save_tex(n_, tname + '_n', size, 'RGB') if n_ is not None else ''
                mt = ''
                if sp is not None:
                    # Max specular level (bright = glossy) -> URP smoothness (0.22..0.58), divided by the material's gloss scale
                    sv = np.asarray(sp.convert('L').resize((min(size, 512),) * 2, Image.LANCZOS), dtype=np.float64) / 255.0
                    smooth = 0.22 + 0.36 * sv
                    scale = 0.36 if kind == 'body' else 0.6
                    a = np.clip(smooth / scale, 0, 1)
                    mk = np.zeros(sv.shape + (4,), np.uint8); mk[..., 1] = 255; mk[..., 3] = np.round(a * 255)
                    Image.fromarray(mk, 'RGBA').save(os.path.join(out_tex, tname + '_m.png'), optimize=True); mt = tname + '_m'
                done[tname] = (nt, mt)
        nt, mt = done[tname]
        subs.append(dict(kind=kind, tex=tname + '_d', ntex=nt, mtex=mt, col=(1, 1, 1, 1), sm=0.3, me=0.0,
                         fl=(1 | 8) if kind == 'hair' else 0, em=(0, 0, 0), tris=tri.reshape(-1, 3)))
    offs += len(p['P'])

# vertices no triangle uses any more (a dropped hard hat or tool belt) leave the mesh, and the height is measured without them
used = np.unique(np.concatenate([s_['tris'].reshape(-1) for s_ in subs]))
remap = -np.ones(len(P), np.int64); remap[used] = np.arange(len(used))
for s_ in subs: s_['tris'] = remap[s_['tris']]
P, N, UV, B, W4 = P[used], N[used], UV[used], B[used], W4[used]
height = float(P[:, 1].max())
path = os.path.join(out_mesh, OUT + '.bytes')
M.write_tlcc(path, dict(ver=2, h=height, bones=bones, P=P, N=N, UV=UV, B=B, W=W4, subs=subs))

# --- TLBS: sparse blendshape deltas (bind space, unity axes) -----------------------------------------------------------
keys = list(parts[0]['shapes'].keys()) if parts else []
with open(path, 'ab') as f:
    f.write(b'TLBS'); f.write(struct.pack('<i', len(keys)))
    for k in keys:
        dP = np.concatenate([p['shapes'][k][0] if k in p['shapes'] else np.zeros_like(p['P']) for p in parts])
        dN = np.concatenate([p['shapes'][k][1] if k in p['shapes'] else np.zeros_like(p['P']) for p in parts])
        dP, dN = dP[used], dN[used]
        idx = np.nonzero((np.abs(dP).max(1) > 2e-5) | (np.abs(dN).max(1) > 2e-3))[0]
        M._ws(f, k); f.write(struct.pack('<i', len(idx)))
        f.write(idx.astype('<i4').tobytes()); f.write(dP[idx].astype('<f4').tobytes()); f.write(dN[idx].astype('<f4').tobytes())
print('RBC', OUT, 'verts', len(P), 'tris', sum(len(s['tris']) for s in subs), 'subs', [(s['kind'], s['tex']) for s in subs],
      'height', round(height, 3), 'hip', round(heads['root'][1], 3), 'shapes', len(keys), 'bytes', os.path.getsize(path))
