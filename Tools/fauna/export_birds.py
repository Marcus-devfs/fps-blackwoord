"""Chicken, rooster (Cestmir Dammer, CC0) and raven (CC0) from OpenGameArt to the game's fauna format (see export_animal.py).

  python3 export_birds.py <chicken|rooster|raven> <file.blend> <Assets/TheLastCounty/Resources/Fauna>       (needs the bpy module)
"""
import bpy, sys, os, struct, math
from mathutils import Matrix, Vector
CFG = {
    'chicken': dict(h=0.40, meshes=['Chicken', 'Eyes'], tex='UV-Texture.png', eye='Eyes', root='Main', step=2, clips=[('idle', 'Idle', 1), ('walk', 'Walk', 1), ('peck', 'Eating', 1), ('die', 'Dying', 0)]),
    'rooster': dict(h=0.52, meshes=['Rooster', 'Eyes'], tex='UV', eye='Eyes', root='Main', step=2, clips=[('idle', 'Idle', 1), ('walk', 'Walking', 1), ('peck', 'Pecking.001', 1), ('crow', 'Screaming', 0), ('die', 'Dying', 0)]),
    'raven': dict(h=0.30, meshes=['raven_mesh'], tex='raven', eye=None, root='ROOT', step=1, clips=[('fly', 'fly', 1), ('stand', 'stand', 1)]),
}
name, src, out = sys.argv[1:4]; cfg = CFG[name]
bpy.ops.wm.open_mainfile(filepath=src, use_scripts=False, load_ui=False)
C = Matrix(((-1, 0, 0), (0, 0, 1), (0, -1, 0)))
if name == 'raven': C = Matrix(((1, 0, 0), (0, 0, 1), (0, 1, 0)))      # this one looks the other way
U = lambda v: C @ Vector(v)
UR = lambda m: (C @ m @ C.transposed()).to_quaternion()
arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE'); sc = bpy.context.scene; fps = sc.render.fps / sc.render.fps_base; W = arm.matrix_world.copy(); bones = list(arm.data.bones); bi = {b.name: i for i, b in enumerate(bones)}
def wp(m): l, r, _ = (W @ m).decompose(); return U(l), UR(r.to_matrix())
rest = [wp(b.matrix_local) for b in bones]
arm.data.pose_position = 'REST'; bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); verts, subs = [], []
for mn in cfg['meshes']:
    mo = bpy.data.objects[mn]; me = bpy.data.meshes.new_from_object(mo.evaluated_get(dg), preserve_all_data_layers=True, depsgraph=dg); me.calc_loop_triangles(); gn = {g.index: g.name for g in mo.vertex_groups}; uv = me.uv_layers.active.data if me.uv_layers.active else None; mw = mo.matrix_world; nw = mw.to_3x3().inverted().transposed(); cache, idx = {}, []; nl = me.corner_normals
    for t in me.loop_triangles:
        ids = []
        for li in t.loops:
            vi = me.loops[li].vertex_index; u = tuple(uv[li].uv) if uv else (0., 0.); n = nl[li].vector; k = (vi, round(u[0], 5), round(u[1], 5), round(n[0], 2), round(n[1], 2), round(n[2], 2))
            if k not in cache:
                v = me.vertices[vi]; ws = sorted([(g.weight, bi[gn[g.group]]) for g in v.groups if gn.get(g.group) in bi and g.weight > 1e-4], reverse=True)[:4]; p = mw @ v.co
                if not ws: ws = [(1., min(range(len(bones)), key=lambda i: ((W @ bones[i].head_local) - p).length))]
                s = sum(w for w, _ in ws); ws = [(w / s, i) for w, i in ws] + [(0., 0)] * (4 - len(ws)); cache[k] = len(verts); q = U(nw @ Vector(n)); q = q.normalized() if q.length > 1e-6 else Vector((0, 1, 0)); verts.append((U(p), q, u, ws))
            ids.append(cache[k])
        idx += [ids[0], ids[2], ids[1]]
    subs.append(('', (.02, .015, .01, 1), .85, idx) if mn == cfg['eye'] else (name + '_tex', (1, 1, 1, 1), .25, idx))
arm.data.pose_position = 'POSE'
xs = [v[0] for v in verts]; y0 = min(p.y for p in xs); y1 = max(p.y for p in xs); s = cfg['h'] / (y1 - y0); print(name, 'size', [round((max(p[i] for p in xs) - min(p[i] for p in xs)) * s, 2) for i in range(3)], 'verts', len(verts))
P = lambda v: Vector((v.x * s, (v.y - y0) * s, v.z * s))
clips = []; ri = bi[cfg['root']]
for cn, an, loop in cfg['clips']:
    a = bpy.data.actions[an]; ad = arm.animation_data or arm.animation_data_create(); ad.action = a
    if hasattr(ad, 'action_slot') and a.slots: ad.action_slot = a.slots[0]
    f0, f1 = map(int, a.frame_range); f1 = min(f1, f0 + 400); st = cfg['step'] if f1 - f0 > 60 else 1; fr = []
    for f in range(f0, f1 + 1, st): sc.frame_set(f); bpy.context.view_layer.update(); fr.append([wp(arm.pose.bones[b.name].matrix) for b in bones])
    if loop and len(fr) > 2: fr = fr[:-1]
    r0 = rest[ri][0]; o2 = []
    for x in fr: d = x[ri][0] - r0; d = Vector((d.x, 0, d.z)); o2.append([(p - d, q) for p, q in x])
    clips.append((cn, fps / st, o2, loop)); print('clip', cn, len(o2), fps / st)
with open(os.path.join(out, name + '.bytes'), 'wb') as f:
    I = lambda v: f.write(struct.pack('<i', v)); F = lambda *v: f.write(struct.pack('<%df' % len(v), *v))
    def Sx(t): b = t.encode(); f.write(struct.pack('<B', len(b))); f.write(b)
    I(1); I(len(bones)); I(len(verts)); I(len(subs)); I(len(clips)); F(cfg['h'])
    for i, b in enumerate(bones): Sx(b.name); I(bi[b.parent.name] if b.parent else -1); p, q = rest[i]; F(*P(p)); F(q.x, q.y, q.z, q.w)
    for p, n, u, ws in verts: F(*P(p)); F(*n); F(*u); f.write(struct.pack('<4h', *[i for _, i in ws])); F(*[w for w, _ in ws])
    for t, c, sm, ix in subs: Sx(t); F(*c); F(sm); I(len(ix)); f.write(struct.pack('<%di' % len(ix), *ix))
    for cn, cf, fr, lp in clips:
        Sx(cn); F(cf); I(len(fr)); f.write(struct.pack('<B', lp))
        for x in fr:
            for p, q in x: F(*P(p), q.x, q.y, q.z, q.w)
im = bpy.data.images[cfg['tex']]; open(os.path.join(out, name + '_tex.png'), 'wb').write(im.packed_file.data)
