"""Offline look-dev of a TLCC character in Blender (Cycles), with materials set up like Humans.cs builds them in URP.

  blender -b -P blender_view.py -- <cid> <out.png> [face|body|bust] [hdri.hdr] [yaw] [meshdir]

Only a review tool: the game renders with URP, so this is close to (not identical with) what the player sees.
Skin: base map, normal map, mask map (A = smoothness, scaled 0.36 like the runtime), tiled detail albedo x2 and pores.
"""
import bpy, sys, os, struct, math
import numpy as np
argv = sys.argv[sys.argv.index('--') + 1:]
cid, out = argv[0], argv[1]
mode = argv[2] if len(argv) > 2 else 'face'
hdri = argv[3] if len(argv) > 3 else ''
yaw = float(argv[4]) if len(argv) > 4 else 18.0
HERE = os.path.dirname(os.path.abspath(__file__))
R = os.path.abspath(os.environ.get('TLC_CHARS') or os.path.join(HERE, '../../Assets/TheLastCounty/Resources/Characters')) + '/'
MESH = argv[5] if len(argv) > 5 else R + 'Meshes/'
TEX = R + 'Tex/'
PTEX = os.path.abspath(os.path.join(HERE, '../../Assets/TheLastCounty/Resources/Characters/Tex')) + '/'
sys.path.insert(0, HERE)
import mhbase as M

c = M.read_tlcc(os.path.join(MESH, cid + '.bytes'))
if os.environ.get('POSE'):
    import pose as PO
    c['P'] = PO.pose_named(c, os.environ['POSE'])
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
sc.render.engine = 'CYCLES'; sc.cycles.samples = int(os.environ.get('SPP', '64')); sc.cycles.use_denoising = False
sc.render.resolution_x, sc.render.resolution_y = (720, 900) if mode == 'face' else (700, 1100) if mode == 'body' else (800, 900)
sc.render.resolution_percentage = int(os.environ.get('PCT', '100'))
sc.view_settings.view_transform = 'AgX' if 'AgX' in [v.identifier for v in bpy.types.ColorManagedViewSettings.bl_rna.properties['view_transform'].enum_items] else 'Filmic'

def img(name):
    if not name: return None
    p = TEX + name + '.png'
    if not os.path.exists(p): p = TEX + name + '.jpg'      # converted Rocketbox colour maps
    if not os.path.exists(p): p = PTEX + name + '.png'   # shared textures stay in the project
    if not os.path.exists(p): return None
    im = bpy.data.images.load(p, check_existing=True); return im

def mat_for(s):
    kind = s['kind']; m = bpy.data.materials.new(kind + '_' + (s['tex'] or 'flat')); m.use_nodes = True
    nt = m.node_tree; N = nt.nodes; L = nt.links; bsdf = N['Principled BSDF']
    col = s['col']; smooth = s['sm']; cut = (s['fl'] & 8) != 0
    tname = s['tex'] if not s['tex'] or s['tex'].endswith('_d') else s['tex'] + '_d'
    if kind == 'eyes': tname = s['tex'] + '_d' if s['tex'] and not s['tex'].endswith('_d') else s['tex']
    bt = img(tname)
    base_out = None
    if bt is not None:
        t = N.new('ShaderNodeTexImage'); t.image = bt
        if kind == 'body':
            base_out = t.outputs['Color']
            da = img('fab_skinmottle_d')
            if da is not None:
                uvn = N.new('ShaderNodeUVMap'); mp = N.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value = (12, 12, 1)
                L.new(uvn.outputs['UV'], mp.inputs['Vector'])
                dt = N.new('ShaderNodeTexImage'); dt.image = da; L.new(mp.outputs['Vector'], dt.inputs['Vector'])
                mx = N.new('ShaderNodeMixRGB'); mx.blend_type = 'MULTIPLY'; mx.inputs['Fac'].default_value = 1
                two = N.new('ShaderNodeMixRGB'); two.blend_type = 'MULTIPLY'; two.inputs['Fac'].default_value = 1; two.inputs[2].default_value = (4.59, 4.59, 4.59, 1)   # URP linear: unity_ColorSpaceDouble
                L.new(dt.outputs['Color'], two.inputs[1]); L.new(t.outputs['Color'], mx.inputs[1]); L.new(two.outputs['Color'], mx.inputs[2])
                base_out = mx.outputs['Color']
        else:
            tint = N.new('ShaderNodeMixRGB'); tint.blend_type = 'MULTIPLY'; tint.inputs['Fac'].default_value = 1
            tint.inputs[2].default_value = (col[0], col[1], col[2], 1); L.new(t.outputs['Color'], tint.inputs[1]); base_out = tint.outputs['Color']
        L.new(base_out, bsdf.inputs['Base Color'])
        if cut:
            L.new(t.outputs['Alpha'], bsdf.inputs['Alpha'])
    else:
        bsdf.inputs['Base Color'].default_value = (col[0], col[1], col[2], 1) if kind != 'eyes' else (0.9, 0.9, 0.9, 1)
    rough = 1 - min(smooth, 0.3 if kind == 'hair' else 0.15 if kind == 'brows' else smooth)
    mt = img(s['mtex'])
    if mt is not None:
        mt.colorspace_settings.name = 'Non-Color'
        t = N.new('ShaderNodeTexImage'); t.image = mt
        k = 0.36 if kind == 'body' else 0.6
        mm = N.new('ShaderNodeMath'); mm.operation = 'MULTIPLY'; mm.inputs[1].default_value = k
        inv = N.new('ShaderNodeMath'); inv.operation = 'SUBTRACT'; inv.inputs[0].default_value = 1
        L.new(t.outputs['Alpha'], mm.inputs[0]); L.new(mm.outputs[0], inv.inputs[1]); L.new(inv.outputs[0], bsdf.inputs['Roughness'])
    else:
        bsdf.inputs['Roughness'].default_value = rough
    nt_ = img(s['ntex'])
    if nt_ is not None:
        nt_.colorspace_settings.name = 'Non-Color'
        t = N.new('ShaderNodeTexImage'); t.image = nt_
        nm = N.new('ShaderNodeNormalMap'); nm.inputs['Strength'].default_value = 1.15 if kind == 'body' else 0.6
        L.new(t.outputs['Color'], nm.inputs['Color']); L.new(nm.outputs['Normal'], bsdf.inputs['Normal'])
    if kind == 'eyes':
        bsdf.inputs['Roughness'].default_value = 0.05
    if 'Specular IOR Level' in bsdf.inputs: bsdf.inputs['Specular IOR Level'].default_value = 0.5
    return m

# mesh (Unity y-up, left handed -> Blender z-up: (x, y, z) -> (-x, z, y)... TLCC is already mirrored for Unity, flip x)
P = c['P']; V = np.stack([P[:, 0], P[:, 2], P[:, 1]], 1)   # unity (x, y, z) -> blender (x, z, y): mirror keeps the front side
me = bpy.data.meshes.new(cid); faces, fmat = [], []
for si, s in enumerate(c['subs']):
    for t in s['tris']: faces.append((int(t[0]), int(t[1]), int(t[2]))); fmat.append(si)
me.from_pydata(V.tolist(), [], faces); me.update()
uvl = me.uv_layers.new(name='UV'); loops = np.array([l.vertex_index for l in me.loops]); uvl.data.foreach_set('uv', c['UV'][loops].reshape(-1))
for s in c['subs']: me.materials.append(mat_for(s))
me.polygons.foreach_set('material_index', fmat); me.polygons.foreach_set('use_smooth', [True] * len(faces))
ob = bpy.data.objects.new(cid, me); sc.collection.objects.link(ob)

# world light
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

h = c['h']
cam = bpy.data.cameras.new('cam'); co = bpy.data.objects.new('cam', cam); sc.collection.objects.link(co); sc.camera = co
if mode == 'face': tgt = (0, 0.02, h * 0.93); dist = 0.75; cam.lens = 85
elif mode == 'bust': tgt = (0, 0, h * 0.84); dist = 1.55; cam.lens = 70
else: tgt = (0, 0, h * 0.5); dist = 3.0; cam.lens = 50
a = math.radians(yaw)
co.location = (tgt[0] + math.sin(a) * dist, tgt[1] + math.cos(a) * dist, tgt[2] + (0.02 if mode == 'face' else 0.1))
d = np.array(tgt) - np.array(co.location); d /= np.linalg.norm(d)
co.rotation_euler = (math.atan2(math.hypot(d[0], d[1]), -d[2]), 0, math.atan2(d[1], d[0]) - math.pi / 2)
sc.render.film_transparent = False
sc.render.filepath = out
bpy.ops.render.render(write_still=True)
