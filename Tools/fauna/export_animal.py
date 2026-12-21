"""
THE LAST COUNTY - fauna exporter (Blender 4.x, run headless):

    blender -b --python Tools/fauna/export_animal.py -- <animal> <source dir> <out dir>

Reads a CC0 rigged animal (FBX), bakes its clips (the model's own ones and gaits made here from the skeleton) and
writes Resources/Fauna/<animal>.bytes in the game's own little format (read by Scripts/World/FaunaModels.cs):

  int ver(1), nb, nv, nsub, nclips; float height
  bones: name, parent, rest pos (3), rest rot (4)          model space, Unity axes, metres, feet at y = 0
  verts: pos (3), normal (3), uv (2), 4 x bone (int16), 4 x weight (float)
  subs : texture name, colour (4), smoothness, index count, indices
  clips: name, fps, frames, loop, then frames x bones x (pos 3, rot 4)

Bones are written flat (each in model space), so the game only has to copy poses: no hierarchy maths at runtime.
Blender is right-handed Z-up with the animal facing -Y; Unity is left-handed Y-up facing +Z: u = (-x, z, -y).
"""
import bpy, sys, os, math, struct, shutil
from mathutils import Matrix, Quaternion, Vector

ANIMALS = {
    # cdmir "Deer Female" (opengameart.org/content/deer-female), CC0: mesh + idle, run, die
    'deer': dict(mesh='deer-female-mesh.fbx', height=1.55, root='Main',
                 clips=[('idle', 'deer-female-anim-idle.fbx', True), ('run', 'deer-female-anim-run.fbx', True),
                        ('die', 'deer-female-anim-die.fbx', False)],
                 synth=['walk', 'graze', 'alert'],
                 legs=dict(FL=['Frontleg_L', 'Frontleg_L.001', 'Frontleg_L.002'], FR=['Frontleg_R', 'Frontleg_R.001', 'Frontleg_R.002'],
                           HL=['Backleg_L', 'Backleg_L.001', 'Backleg_L.002'], HR=['Backleg_R', 'Backleg_R.001', 'Backleg_R.002']),
                 spine=['Backbone', 'Backbone.001'], neck=['Backbone.002'], head='Head', tail=[], jaw=None, hip='Hip'),
    # newdlc "3D wolf" (opengameart.org/content/3d-wolf), CC0: rigged, no animation: every clip is made here
    'wolf': dict(mesh='dog2.FBX', height=0.92, root='b_Root',
                 clips=[], synth=['idle', 'walk', 'run', 'attack', 'die', 'sniff'],
                 legs=dict(FL=['b_LeftUpperArm', 'b_LeftForeArm', 'b_LeftHand01'], FR=['b_RightUpperArm', 'b_RightForeArm', 'b_RightHand01'],
                           HL=['b_LeftLeg01', 'b_LeftLeg02', 'b_LeftFoot01'], HR=['b_RightLeg01', 'b_RightLeg02', 'b_RightFoot01']),
                 spine=['b_Spine01', 'b_Spine02', 'b_Spine03'], neck=['b_Neck'], head='b_Head',
                 tail=['b_Tail01', 'b_Tail02', 'b_Tail03', 'b_Tail04'], jaw='b_Jaw', hip='b_Hip'),
    # Quaternius "Farm Animals" (opengameart.org/content/lowpoly-animated-farm-animal-pack), CC0: rigged and animated
    # (a 4th item names the take when it differs from the clip)
    'horse': dict(mesh='Horse.fbx', height=2.2, root='root',
                  clips=[('idle', 'Horse.fbx', True, 'Idle'), ('walk', 'Horse.fbx', True, 'WalkSlow'), ('trot', 'Horse.fbx', True, '|Walk'),
                         ('run', 'Horse.fbx', True, 'Run'), ('die', 'Horse.fbx', False, 'Death')],
                  synth=[], legs={}, spine=[], neck=[], head='Head', tail=[], jaw=None, hip='Hips'),
}

C = Matrix(((-1, 0, 0), (0, 0, 1), (0, -1, 0)))   # Blender -> Unity axes (a reflection)


def U(v):
    return C @ Vector(v)


def URot(m3):
    r = C @ m3 @ C.transposed()
    return r.to_quaternion()


def import_fbx(path):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=path, automatic_bone_orientation=False)
    return [o for o in bpy.data.objects if o not in before]


def main():
    args = sys.argv[sys.argv.index('--') + 1:]
    name, src, out = args[0], args[1], args[2]
    cfg = ANIMALS[name]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    objs = import_fbx(os.path.join(src, cfg['mesh']))
    arm = next(o for o in objs if o.type == 'ARMATURE')
    meshes = [o for o in objs if o.type == 'MESH']
    mesh_actions = [a for a in bpy.data.actions]
    fps = bpy.context.scene.render.fps / bpy.context.scene.render.fps_base

    # clips of the model's own: the action from each file, put on our armature
    actions = {}
    for clip in cfg['clips']:
        cname, f, loop = clip[:3]
        take = (clip[3] if len(clip) > 3 else cname).lower()
        if f == cfg['mesh']:
            act = next((a for a in mesh_actions if a.name.lower().endswith(take.lstrip('|')) and (not take.startswith('|') or a.name.lower().endswith(take))), None)
        else:
            acts_before = set(bpy.data.actions)
            new = import_fbx(os.path.join(src, f))
            # a file may carry several takes: the one named after the clip
            fresh = [a for a in bpy.data.actions if a not in acts_before]
            act = next((a for a in fresh if cname.lower() in a.name.lower()), None)
            for o in new: bpy.data.objects.remove(o, do_unlink=True)
        if act is None: print('WARN no action for', cname); continue
        actions[cname] = (act, loop)

    if arm.animation_data is None: arm.animation_data_create()
    arm.animation_data.action = None
    bones = list(arm.data.bones)
    bidx = {b.name: i for i, b in enumerate(bones)}
    W = arm.matrix_world

    # ---- rest: geometry and bones in Unity axes, before scaling
    def world_pose(pb_matrix):
        loc, rot, _ = (W @ pb_matrix).decompose()
        return U(loc), URot(rot.to_matrix())

    rest = [world_pose(b.matrix_local) for b in bones]

    verts, subs = [], []
    texfiles = {}
    for mo in meshes:
        me = mo.data
        me.calc_loop_triangles()
        # Blender 4.0 leaves the loop normals at zero until they are computed (4.1+ does it by itself):
        # zero normals became NaN in the game's shader (a white bloom blob around each animal)
        if hasattr(me, 'calc_normals_split'): me.calc_normals_split()
        gnames = {g.index: g.name for g in mo.vertex_groups}
        uvl = me.uv_layers.active.data if me.uv_layers.active else None
        mw = mo.matrix_world; nw = mw.to_3x3().inverted().transposed()
        by_mat = {}
        cache = {}
        for tri in me.loop_triangles:
            ids = []
            for li in tri.loops:
                vi = me.loops[li].vertex_index
                uv = tuple(uvl[li].uv) if uvl else (0.0, 0.0)
                n = me.loops[li].normal if tri.use_smooth else tri.normal
                key = (vi, round(uv[0], 5), round(uv[1], 5), round(n[0], 3), round(n[1], 3), round(n[2], 3))
                if key not in cache:
                    v = me.vertices[vi]
                    ws = []
                    for g in v.groups:
                        bn = gnames.get(g.group)
                        if bn in bidx and g.weight > 1e-4: ws.append((g.weight, bidx[bn]))
                    ws.sort(reverse=True); ws = ws[:4]
                    if not ws:
                        # unweighted: follow the bone it is closest to
                        p = mw @ v.co
                        best = min(range(len(bones)), key=lambda i: ((W @ bones[i].head_local) - p).length)
                        ws = [(1.0, best)]
                    tot = sum(w for w, _ in ws)
                    ws = [(w / tot, i) for w, i in ws] + [(0.0, 0)] * (4 - len(ws))
                    cache[key] = len(verts)
                    nn = U(nw @ Vector(n))
                    if nn.length < 1e-6: nn = U(nw @ v.normal)
                    if nn.length < 1e-6: nn = Vector((0.0, 1.0, 0.0))
                    verts.append((U(mw @ v.co), nn.normalized(), uv, ws))
                ids.append(cache[key])
            by_mat.setdefault(tri.material_index, []).append(ids)
        for mi, tris in by_mat.items():
            mat = mo.material_slots[mi].material if mi < len(mo.material_slots) else None
            tex, col = '', (0.6, 0.55, 0.5, 1.0)
            if mat is not None:
                if mat.use_nodes:
                    for nd in mat.node_tree.nodes:
                        if nd.type == 'TEX_IMAGE' and nd.image is not None and not tex:
                            fn = os.path.basename(nd.image.filepath or nd.image.name)
                            if not os.path.exists(os.path.join(src, fn)):
                                cand = [f for f in os.listdir(src) if f.lower().endswith('.png') and 'color' in f.lower()]
                                fn = cand[0] if cand else fn
                            tex = name + '_' + os.path.splitext(fn)[0].lower().replace(' ', '_')
                            texfiles[tex] = os.path.join(src, fn)
                    bsdf = next((nd for nd in mat.node_tree.nodes if nd.type == 'BSDF_PRINCIPLED'), None)
                    if bsdf is not None: col = tuple(bsdf.inputs['Base Color'].default_value)
                else:
                    col = tuple(mat.diffuse_color)
            if not tex and mo.name.lower().startswith('eye'): col = (0.05, 0.04, 0.03, 1.0)
            idx = []
            for a, b, c in tris: idx += [a, c, b]   # reflection: flip the winding
            subs.append((tex, col, 0.25 if not mo.name.lower().startswith('eye') else 0.85, idx))

    ys = [v[0].y for v in verts]
    y0, y1 = min(ys), max(ys)
    s = cfg['height'] / (y1 - y0)
    def P(v): return Vector((v.x * s, (v.y - y0) * s, v.z * s))

    # ---- clips
    def sample():
        bpy.context.view_layer.update()
        return [world_pose(arm.pose.bones[b.name].matrix) for b in bones]

    def reset_pose():
        for pb in arm.pose.bones:
            pb.rotation_mode = 'QUATERNION'
            pb.rotation_quaternion = Quaternion(); pb.location = Vector(); pb.scale = Vector((1, 1, 1))
        # a wolf carries its tail low, not straight out: droop the first tail bone, curl the rest a little
        Wr = W.to_3x3().normalized().inverted()
        for j, tb in enumerate(cfg['tail']):
            pb = arm.pose.bones[tb]
            a = (pb.bone.matrix_local.to_3x3().inverted() @ (Wr @ Vector((1, 0, 0)))).normalized()
            pb.rotation_quaternion = Quaternion(a, math.radians(-42.0 if j == 0 else -6.0))

    clips = []
    root_i = bidx.get(cfg['root'], 0)

    def strip_root(frames, loop):
        # no root motion: the game moves the animal; keep the clip in place (height kept)
        if not frames: return frames
        r0 = rest[root_i][0]
        outf = []
        for fr in frames:
            d = fr[root_i][0] - r0; d = Vector((d.x, 0.0, d.z))
            outf.append([(p - d, q) for p, q in fr])
        return outf

    for cname, (act, loop) in actions.items():
        arm.animation_data.action = act
        f0, f1 = int(act.frame_range[0]), int(act.frame_range[1])
        frames = []
        for f in range(f0, f1 + 1):
            bpy.context.scene.frame_set(f)
            frames.append(sample())
        if loop and len(frames) > 2: frames = frames[:-1]   # last frame repeats the first
        cf = fps
        if len(frames) > 400: frames = frames[::2]; cf = fps / 2   # the long idle take (grazing, looking around)
        clips.append((cname, cf, strip_root(frames, loop), loop))
        print('clip', cname, len(frames), 'frames @', fps)
    arm.animation_data.action = None

    xs = [v[0].x for v in verts]
    half_w = (max(xs) - min(xs)) * 0.5 * 0.75
    for cname in cfg['synth']:
        frames, cfps, loop = synth(cfg, arm, cname, reset_pose, sample)
        if cname == 'die':
            n = len(frames)
            frames = [[(p + Vector((0.0, half_w * (i / (n - 1)) ** 1.5, 0.0)), q) for p, q in fr] for i, fr in enumerate(frames)]
        clips.append((cname, cfps, frames, loop))
        print('synth', cname, len(frames), 'frames')

    # ---- write
    os.makedirs(out, exist_ok=True)
    path = os.path.join(out, name + '.bytes')
    with open(path, 'wb') as f:
        def I(v): f.write(struct.pack('<i', v))
        def F(*v): f.write(struct.pack('<%df' % len(v), *v))
        def S(t): b = t.encode('ascii'); f.write(struct.pack('<B', len(b))); f.write(b)
        I(1); I(len(bones)); I(len(verts)); I(len(subs)); I(len(clips)); F(cfg['height'])
        for i, b in enumerate(bones):
            S(b.name); I(bidx[b.parent.name] if b.parent else -1)
            p, q = rest[i]; p = P(p); F(p.x, p.y, p.z); F(q.x, q.y, q.z, q.w)
        for pos, nrm, uv, ws in verts:
            p = P(pos); F(p.x, p.y, p.z); F(nrm.x, nrm.y, nrm.z); F(uv[0], uv[1])
            f.write(struct.pack('<4h', *[i for _, i in ws])); F(*[w for w, _ in ws])
        for tex, col, sm, idx in subs:
            S(tex); F(*col[:4]); F(sm); I(len(idx)); f.write(struct.pack('<%di' % len(idx), *idx))
        for cname, cfps, frames, loop in clips:
            S(cname); F(cfps); I(len(frames)); f.write(struct.pack('<B', 1 if loop else 0))
            for fr in frames:
                for p, q in fr:
                    p = P(p); F(p.x, p.y, p.z, q.x, q.y, q.z, q.w)
    for tex, fp in texfiles.items():
        shutil.copyfile(fp, os.path.join(out, tex + '.png'))
    print('WROTE', path, 'bones', len(bones), 'verts', len(verts), 'subs', len(subs), 'clips', [c[0] for c in clips], 'tex', list(texfiles), 'scale', s)


# ------------------------------------------------------------------ gaits made from the skeleton

def synth(cfg, arm, kind, reset_pose, sample):
    """Poses set per frame on the pose bones (rotations about armature axes), sampled like a clip."""
    W = arm.matrix_world
    pbs = arm.pose.bones
    X = Vector((1, 0, 0)); Z = Vector((0, 0, 1)); Y = Vector((0, 1, 0))

    Wr = W.to_3x3().normalized().inverted()   # world axes -> armature axes (the wolf's armature is rotated)

    def rot(bname, axis, deg):
        if bname is None or bname not in pbs: return
        pb = pbs[bname]
        a_local = (pb.bone.matrix_local.to_3x3().inverted() @ (Wr @ axis)).normalized()
        pb.rotation_quaternion = pb.rotation_quaternion @ Quaternion(a_local, math.radians(deg))

    legs = cfg['legs']
    deer = cfg['root'] == 'Main'

    def leg(chain, swing, lift, front):
        # swing > 0 = foot forward (toward -Y). lift: 0..1 flexes the joints to raise the foot
        rot(chain[0], X, -swing)
        if front:
            rot(chain[1], X, lift * 45.0)     # carpus folds back
            rot(chain[2], X, lift * 30.0)
        else:
            rot(chain[1], X, -lift * 30.0)    # stifle/hock: cannon swings under
            rot(chain[2], X, lift * 50.0)

    def gait(p, duty, amp):
        # stance: forward -> back linearly; swing: back -> forward eased, with lift
        if p < duty: return amp - 2 * amp * (p / duty), 0.0
        q = (p - duty) / (1 - duty)
        e = q * q * (3 - 2 * q)
        return -amp + 2 * amp * e, math.sin(math.pi * q)

    frames = []
    fps = 30.0
    if kind in ('walk', 'run'):
        if kind == 'walk':
            period = 1.15 if deer else 0.95
            ph = dict(HL=0.0, FL=0.25, HR=0.5, FR=0.75); duty = 0.66; amp = 15.0 if deer else 17.0; bob = 0.015
        else:   # the wolf's run: a fast trot, diagonal pairs
            period = 0.5
            ph = dict(FL=0.0, HR=0.0, FR=0.5, HL=0.5); duty = 0.45; amp = 30.0; bob = 0.04
        n = int(round(period * fps))
        for i in range(n):
            t = i / n
            reset_pose()
            for k, chain in legs.items():
                sw, lf = gait((t + ph[k]) % 1.0, duty, amp)
                leg(chain, sw, lf * (1.0 if kind == 'run' else 0.8), k[0] == 'F')
            for sb in cfg['spine']: rot(sb, Y, math.sin(2 * math.pi * t) * 1.5)
            nod = math.sin(4 * math.pi * t) * (3.0 if kind == 'walk' else 4.0)
            for nb in cfg['neck']: rot(nb, X, nod * 0.5 + (8.0 if kind == 'run' and not deer else 0.0))
            rot(cfg['head'], X, -nod * 0.5)
            for j, tb in enumerate(cfg['tail']): rot(tb, Z, math.sin(2 * math.pi * t - j * 0.6) * (6 + 3 * j))
            fr = sample()
            frames.append(fr)
        return frames, fps, True
    if kind in ('idle', 'graze', 'alert', 'sniff'):
        dur = {'idle': 6.0, 'graze': 4.0, 'alert': 3.0, 'sniff': 3.0}[kind]
        n = int(dur * fps)
        for i in range(n):
            t = i / n; w = 2 * math.pi * t
            reset_pose()
            for sb in cfg['spine']: rot(sb, X, math.sin(w * 3) * 0.8)
            if kind == 'idle':
                rot(cfg['head'], Z, math.sin(w) * 18.0)
                for nb in cfg['neck']: rot(nb, Z, math.sin(w) * 8.0)
                if cfg['jaw']: rot(cfg['jaw'], X, 4.0 + math.sin(w * 12) * 3.0)
            elif kind == 'graze':
                down = 78.0 if deer else 40.0
                rot(cfg['spine'][-1], X, 12.0 if deer else 6.0)
                for nb in cfg['neck']: rot(nb, X, down + math.sin(w * 4) * 2.0)
                rot(cfg['head'], X, (40.0 if deer else 25.0) + math.sin(w * 8) * 4.0)
                for k in ('FL', 'FR'): leg(legs[k], 8.0, 0.15, True)
            elif kind == 'alert':
                for nb in cfg['neck']: rot(nb, X, -12.0)
                rot(cfg['head'], Z, math.sin(w) * 30.0)
            else:   # sniff: nose to the ground, moving
                for nb in cfg['neck']: rot(nb, X, 50.0)
                rot(cfg['head'], X, -22.0); rot(cfg['head'], Z, math.sin(w * 2) * 15.0)
            for j, tb in enumerate(cfg['tail']): rot(tb, Z, math.sin(w * 2 - j * 0.5) * (4 + 2 * j))
            frames.append(sample())
        return frames, fps, True
    if kind == 'attack':
        n = int(0.8 * fps)
        for i in range(n):
            t = i / (n - 1)
            reset_pose()
            crouch = math.sin(math.pi * min(1.0, t / 0.35)) if t < 0.35 else 0.0
            lunge = math.sin(math.pi * (t - 0.3) / 0.7) if t > 0.3 else 0.0
            for k in ('FL', 'FR'): leg(legs[k], -10 * crouch + 25 * lunge, 0.5 * crouch, True)
            for k in ('HL', 'HR'): leg(legs[k], 10 * crouch - 20 * lunge, 0.4 * crouch, False)
            for nb in cfg['neck']: rot(nb, X, 20 * crouch - 25 * lunge)
            rot(cfg['head'], X, -15 * lunge)
            if cfg['jaw']: rot(cfg['jaw'], X, 6 + 30 * lunge)
            frames.append(sample())
        return frames, fps, False
    if kind == 'die':
        n = int(1.1 * fps)
        root = pbs[cfg['root']]
        for i in range(n):
            t = i / (n - 1); e = t * t * (3 - 2 * t)
            reset_pose()
            for k, chain in legs.items(): leg(chain, (6 if k[0] == 'F' else -6) * e, 0.25 * e, k[0] == 'F')
            for nb in cfg['neck']: rot(nb, X, 25 * e)
            if cfg['jaw']: rot(cfg['jaw'], X, 12 * e)
            # roll onto the side about the body's long axis (the flank is lifted onto the ground by main())
            bpy.context.view_layer.update()
            m = root.matrix.copy()
            root.matrix = Matrix.Rotation(math.radians(88 * e), 4, (Wr @ Y).normalized()) @ m
            frames.append(sample())
        return frames, fps, False
    raise ValueError(kind)


if __name__ == '__main__':
    main()
