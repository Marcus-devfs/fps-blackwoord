import bpy,sys,math
from mathutils import Vector
bpy.ops.wm.open_mainfile(filepath=sys.argv[1]); out=sys.argv[2]; clay=len(sys.argv)>3 and sys.argv[3]=='clay'
if len(sys.argv)>3 and sys.argv[3]=='shade':
    sys.path.insert(0,__import__('os').path.dirname(__import__('os').path.abspath(__file__))); import mat
    for m in bpy.data.objects['M45'].data.materials: mat.build(m,'shade')
if clay:
    cols=dict(slide=(.35,.45,.6),frame=(.5,.5,.5),steel=(.6,.55,.5),grip=(.4,.2,.1),control=(.7,.7,.3),sight=(.1,.1,.1),dot=(1,1,.8),barrel=(.7,.7,.7),mag=(.3,.5,.35),brass=(.8,.55,.2),screw=(.8,.8,.8))
    for k,v in cols.items():
        m=bpy.data.materials.new(k); m.use_nodes=True; b=m.node_tree.nodes['Principled BSDF']; b.inputs[0].default_value=(*v,1); b.inputs['Roughness'].default_value=.45
        for o in bpy.data.objects:
            for i,q in enumerate(o.data.materials):
                if q.name==k: o.data.materials[i]=m
s=bpy.context.scene; s.render.engine='CYCLES'; s.cycles.samples=32; s.cycles.use_denoising=False; s.render.resolution_x=1300; s.render.resolution_y=900; s.view_settings.view_transform='AgX' if not clay else 'Standard'
w=bpy.data.worlds.new('w'); s.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.6,.68,.8,1); w.node_tree.nodes['Background'].inputs[1].default_value=.7
for e,r in ((3,(50,20,0)),(1.5,(-55,-20,0))):
    l=bpy.data.objects.new('s',bpy.data.lights.new('s','SUN')); l.data.energy=e; l.rotation_euler=[math.radians(x) for x in r]; s.collection.objects.link(l)
cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); s.collection.objects.link(cam); s.camera=cam; cam.data.clip_start=.1; cam.data.clip_end=5000
def shot(i,c,d,dist,lens):
    c=Vector(c); d=Vector(d).normalized(); cam.data.lens=lens; cam.location=c+d*dist; cam.rotation_euler=(-d).to_track_quat('-Z','Y').to_euler(); s.render.filepath=f'{out}_{i}.png'; bpy.ops.render.render(write_still=True)
V=[((80,0,-42),(0,1,0),600,80),((80,0,-42),(0,-1,0),600,80),((60,0,-20),(-1,.55,.55),420,70),((90,0,-10),(.9,-.8,.45),420,70),((20,0,0),(-1,.35,.35),190,60),((90,0,5),(-.15,-1,.7),260,70)]
for i in ([int(x) for x in sys.argv[4].split(',')] if len(sys.argv)>4 else range(len(V))): shot(i,*V[i])
