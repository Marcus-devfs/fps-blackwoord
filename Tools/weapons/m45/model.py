# M1911-style .45 modelled from scratch for The Last County (units: mm while modelling). x = muzzle, y = left, z = up.
import bpy,bmesh,math,sys
from mathutils import Vector,Matrix
bpy.ops.wm.read_factory_settings(use_empty=True)
COL=bpy.context.scene.collection
def link(me,n):
    o=bpy.data.objects.new(n,me); COL.objects.link(o); return o
def arc(cx,cz,r,a0,a1,n=8):
    return [(cx+r*math.cos(math.radians(a0+(a1-a0)*i/n)),cz+r*math.sin(math.radians(a0+(a1-a0)*i/n))) for i in range(n+1)]
def smooth(pts,it=2,keep=()):
    # Chaikin on a closed outline; points listed in keep stay sharp
    P=[(p,i in keep) for i,p in enumerate(pts)]
    for _ in range(it):
        Q=[];n=len(P)
        for i in range(n):
            (a,ka),(b,kb)=P[i],P[(i+1)%n]
            if ka: Q.append((a,True))
            else: Q.append(((a[0]*.75+b[0]*.25,a[1]*.75+b[1]*.25),False))
            if not kb: Q.append(((a[0]*.25+b[0]*.75,a[1]*.25+b[1]*.75),False))
        P=Q
    return [p for p,_ in P]
def prism(n,pts,y0,y1,bev=0,seg=4,bevtest=None,axis='y',clamp=True):
    """outline in (x,z) extruded along y, or (y,z) extruded along x"""
    bm=bmesh.new()
    f=(lambda p,h:(p[0],h,p[1])) if axis=='y' else (lambda p,h:(h,p[0],p[1]))
    a=[bm.verts.new(f(p,y0)) for p in pts]; b=[bm.verts.new(f(p,y1)) for p in pts]
    bm.faces.new(a); bm.faces.new(b[::-1]); N=len(pts)
    for i in range(N): bm.faces.new((a[i],b[i],b[(i+1)%N],a[(i+1)%N])[::-1])
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces)
    if bev:
        caps=[e for e in bm.edges if (abs(e.verts[0].co[1 if axis=='y' else 0]-e.verts[1].co[1 if axis=='y' else 0])<1e-6)]
        sel=[e for e in caps if (bevtest is None or bevtest((e.verts[0].co+e.verts[1].co)/2))]
        bmesh.ops.bevel(bm,geom=sel,offset=bev,segments=seg,profile=.5,affect='EDGES',clamp_overlap=clamp)
    me=bpy.data.meshes.new(n); bm.to_mesh(me); bm.free(); return link(me,n)
def cyl(n,p,axis,r,l,seg=40,r2=None):
    bm=bmesh.new(); bmesh.ops.create_cone(bm,cap_ends=True,segments=seg,radius1=r,radius2=r if r2 is None else r2,depth=l)
    m={'x':Matrix.Rotation(math.pi/2,4,'Y'),'y':Matrix.Rotation(-math.pi/2,4,'X'),'z':Matrix.Identity(4)}[axis]
    bm.transform(Matrix.Translation(p)@m); me=bpy.data.meshes.new(n); bm.to_mesh(me); bm.free(); return link(me,n)
def box(n,a,b):
    return prism(n,[(a[0],a[2]),(b[0],a[2]),(b[0],b[2]),(a[0],b[2])],a[1],b[1])
def boo(o,c,op='DIFFERENCE'):
    cs=c if isinstance(c,list) else [c]
    for k in cs:
        m=o.modifiers.new('b','BOOLEAN'); m.operation=op; m.solver='EXACT'; m.object=k
        bpy.context.view_layer.update(); dg=bpy.context.evaluated_depsgraph_get()
        me=bpy.data.meshes.new_from_object(o.evaluated_get(dg)); o.modifiers.clear(); old=o.data; o.data=me
        bpy.data.objects.remove(k)
    return o
def uni(*a):
    o=a[0]
    for k in a[1:]: boo(o,k,'UNION')
    return o
def tag(o,mat): o['mat']=mat; return o
G=math.radians(17.5); gd=Vector((-math.sin(G),-math.cos(G)))     # down the grip
# ------------------------------------------------------------------ slide
R=11.6; zc=12.4
sec=[(-R,0.15)]+[(-R,zc)]+[(R*math.cos(math.radians(180-i*180/28)),zc+R*math.sin(math.radians(i*180/28))) for i in range(1,28)]+[(R,zc),(R,.15)]
body=prism('Slide',sec,0,187,axis='x')
sw=[(121,40),(124,24)]+arc(152,28,27.5,188,262,12)+[(152,.2-.6),(200,-.6),(200,40)]
boo(body,prism('c',sw,-30,30))
front=uni(cyl('f1',(150,0,12.6),'x',10.0,74),prism('f2',[(-9.6,12),(-9.6,-6)]+[(9.6*math.cos(math.radians(a)),-6+8.2*math.sin(math.radians(a))) for a in range(190,351,16)]+[(9.6,-6),(9.6,12)],113,186.4,axis='x'))
boo(front,box('c',(100,-30,-30),(149.2,30,.15)))
uni(body,front)
# thumb-sized relief above the frame line on the front flats
boo(body,cyl('c',(125+62,0,12.6),'x',8.9,125*2-1,48))                    # barrel channel, breech at x=62.5
boo(body,cyl('c',(180,0,-5.6),'x',6.6,70,36))
# ejection port, right side and over the top
port=[(63,9.6),(102,9.6),(102,40),(63,40)]
boo(body,prism('c',smooth([(63,9.4),(102.5,9.4),(102.5,40),(63,40)],2,(2,3)),-30,2.2))
# rear serrations: 17 fine slanted grooves on both sides
for s in (-1,1):
    for i in range(15):
        x=7+i*2.35
        bm=bmesh.new(); vs=[]
        for y,dx in ((R+.8,-.95),(R+.8,.95),(R-.62,0)): 
            vs.append([bm.verts.new((x+dx-(0 if k==0 else -1.6),s*y,z)) for k,z in enumerate((2.0,15.2))])
        for a in range(3): bm.faces.new((vs[a][0],vs[a][1],vs[(a+1)%3][1],vs[(a+1)%3][0]))
        bm.faces.new([v[0] for v in vs]); bm.faces.new([v[1] for v in vs][::-1]); bmesh.ops.recalc_face_normals(bm,faces=bm.faces)
        me=bpy.data.meshes.new('g'); bm.to_mesh(me); bm.free(); boo(body,link(me,'g'))
boo(body,box('c',(-1,-12,-1),(1.1,-9.2,8)))                             # extractor notch at the rear
boo(body,prism('c',[(-1,3),(1.2,3),(1.2,19),(-1,19)],-4.6,4.6))          # firing pin stop
uni(body,prism('c',[(.2,3.4),(1.4,3.4),(1.4,18.6),(.2,18.6)],-4.2,4.2))
boo(body,cyl('c',(0,0,12.6),'x',1.3,2,16))
tag(body,'slide')
# sights
rs=prism('RearSight',[(4,20.2),(17.5,20.2),(16.6,25.2),(8.2,30.2),(4.4,30.2)],-8.0,8.0,.8,2,lambda c:c.z>24)
boo(rs,prism('c',[(-1.55,25.9),(1.55,25.9),(1.55,40),(-1.55,40)],-10,40,axis='x')); tag(rs,'sight')
fs=prism('FrontSight',[(168,21.6),(181.5,21.6),(180.6,30.1),(178.4,30.1)],-1.45,1.45); tag(fs,'sight')
dots=[]
for y in (-4.6,4.6): dots.append(tag(cyl('Dot',(4.35,y,27.4),'x',1.0,.5,20),'dot'))
d=cyl('Dot',(0,0,0),'x',.95,.5,20); d.data.transform(Matrix.Translation((175.4,0,27.65))@Matrix.Rotation(math.radians(-129.3),4,'Y')); dots.append(tag(d,'dot'))
bush=cyl('Bushing',(185.6,0,12.6),'x',9.0,4.2,48); boo(bush,cyl('c',(185,0,12.6),'x',7.45,20,40))
uni(bush,prism('c',[(-5.6,4.5),(5.6,4.5),(6.4,-2),(-6.4,-2)],185.4,187.3,axis='x')); boo(bush,cyl('c',(185,0,12.6),'x',7.45,20,40)); boo(bush,cyl('c',(185,0,-5.6),'x',5.4,20,32)); tag(bush,'steel')
plug=cyl('Plug',(180,0,-5.6),'x',6.2,13,36); boo(plug,cyl('c',(187,0,-5.6),'x',3.2,2.4,20)); tag(plug,'steel')
extr=prism('Extractor',[(1.0,6.4),(60,6.4),(63,7.2),(63,11.5),(60,11.8),(48,10.6),(46,9.4),(1.0,9.4)],-R-.12,-R+1.2); 
boo(extr,box('c',(-1,-20,0),(45.5,20,20))); tag(extr,'steel')
# ------------------------------------------------------------------ barrel (stays with the frame)
bar=cyl('Barrel',(126,0,12.6),'x',7.35,128,48); uni(bar,cyl('c',(83,0,12.6),'x',8.55,42,48)); uni(bar,box('c',(57,-4.4,14),(66,4.4,20.9)))
boo(bar,cyl('c',(170,0,12.6),'x',5.75,60,40)); boo(bar,cyl('c',(190.2,0,12.6),'x',6.7,1.4,40,5.75)); tag(bar,'barrel')
# ------------------------------------------------------------------ frame
W=9.5
fr=prism('Frame',[(1,.0),(149,0),(149,-13.6),(96,-13.6),(92,-15.4),(50,-15.4),(44,-34),(-3,-20),(-7.4,-9.5),(-6.6,-3.2),(-4,-.2)],-W,W,1.6,3,lambda c:c.z<-10 and c.x>90)
def gp(t,s): p=Vector((50.5,-33))+gd*t+Vector((math.cos(G),-math.sin(G)))*s; return (p.x,p.y)
L=80
strap=[gp(-18,-4),gp(0,0),gp(3,.2),gp(14,-.6),gp(34,0),gp(L-3,0),gp(L,-1.2),gp(L,-50.5),gp(L-3,-52.6),gp(50,-55.2),gp(36,-54.4),gp(24,-50.6),gp(18,-49.6),gp(13,-51.6),gp(6,-50),(-6,-24.5),(-13,-19.4),(-19.5,-15.6),(-23.4,-14.4),(-25,-12),(-23.4,-9.9),(-18,-9.7),(-10,-10.6),(-4,-9),(10,-6)]
st=smooth(strap,2,(0,6,7,24))
grip=prism('gripf',st,-W,W,3.6,5,lambda c:(Vector((c.x,c.z))-Vector((50.5,-33))).dot(gd)>6 and (Vector((c.x,c.z))-Vector((50.5,-33))).dot(gd)<L-3.2,clamp=False)
uni(fr,grip)
# mag well
def tilt(o,c=(50.5,-33)): o.data.transform(Matrix.Translation((c[0],0,c[1]))@Matrix.Rotation(G,4,'Y')@Matrix.Translation((0,0,0))); return o
well=tilt(box('c',(-44,-7.4,-140),(-7,7.4,12))); boo(fr,well)
# trigger guard
go=smooth([(98,-13),(95,-22),(92,-33),(84,-39.6),(70,-41),(58,-39.6),(50,-36),(46,-30),(46,-13)],2,(0,8))
gi=smooth([(91,-15.2),(90.6,-24),(87.4,-32),(80,-36.4),(70,-37.4),(60,-36.2),(55.4,-31),(54.6,-22),(55,-15.2)],2,(0,8))
gu=prism('guard',go,-5.6,5.6,1.8,3,lambda c:c.z<-14); uni(fr,gu); boo(fr,prism('c',gi,-20,20))
# hammer slot and trigger bow slot
boo(fr,box('c',(-30,-4.3,-9.6),(1.5,4.3,5)))
tag(fr,'frame')
# finger grooves behind the trigger (A1 clearance cuts)
for s in (-1,1):
    c=cyl('c',(54,s*13.6,-24),'z',7.2,26,32); c.data.transform(Matrix.Translation((54,0,-24))@Matrix.Rotation(G*.8,4,'Y')@Matrix.Translation((-54,0,24))); boo(fr,c)
trg=prism('Trigger',smooth([(56,-15.6),(66.4,-15.2),(68.2,-19),(66.6,-24),(67.4,-29.4),(69.4,-32.8),(66.4,-32.6),(63.2,-28.8),(62,-23.6),(58,-23)],2,(0,1)),-3.4,3.4,1.0,3); tag(trg,'steel')
hm=prism('Hammer',smooth([(-2.4,-9.5),(3.2,-8),(4.2,-3),(1.2,1.6),(-3.4,6.2),(-8.6,9.4),(-14.4,13),(-18.4,13.4),(-18.8,11.2),(-14.8,8.4),(-10.4,4.6),(-7.6,-.4),(-6,-6)],2),-3.9,3.9,.7,2); tag(hm,'steel')
for i in range(5):
    pass
# ------------------------------------------------------------------ controls (left side)
ss=prism('SlideStop',smooth([(89,-9.4),(89,-1.6),(82,-1.2),(66,1.6),(63.5,4.2),(58.4,4.2),(57,1),(57,-2.6),(63,-5.6),(76,-5.8),(82,-9.6)],2),W-.2,W+2.4,.6,2); uni(ss,cyl('c',(85.4,0,-5.4),'y',3.3,2*W+6.2,28))
boo(ss,prism('c',[(56,1.0),(64,1.0),(64,1.5),(56,1.5)],W+1.7,W+4)); boo(ss,prism('c',[(56,2.2),(64,2.2),(64,2.7),(56,2.7)],W+1.7,W+4)); tag(ss,'control')
ts=prism('ThumbSafety',smooth([(-3.4,-9.8),(1.4,-13.4),(7,-11.4),(12,-7.4),(27.5,-5.2),(29.4,-2.6),(27.6,.2),(12,-.2),(4,1.2),(-2.6,-1.6)],2),W-.2,W+2.2,.6,2); uni(ts,prism('c',smooth([(13,-6.6),(28,-5),(29,-2.6),(27.4,-.2),(13,-1)],2),W+1.5,W+5,.8,2)); uni(ts,cyl('c',(-.2,0,-6.2),'y',2.6,2*W+5.2,24)); tag(ts,'control')
mr=cyl('MagRelease',(51.2,W+.6,-25.4),'y',4.0,5.4,32); boo(mr,cyl('c',(51.2,W+4.2,-25.4),'y',2.6,2.6,24)); uni(mr,cyl('c',(51.2,-W-.2,-25.4),'y',3.0,1.6,24)); tag(mr,'control')
pins=[]
for x,z,r in ((9.4,-9.4,1.7),(5.2,-19.2,1.7)): pins.append(tag(cyl('Pin',(x,0,z),'y',r,2*W+.7,20),'steel'))
p=gp(66,-47.5); pins.append(tag(cyl('Pin',(p[0],0,p[1]),'y',1.7,2*W+.6,20),'steel'))
# ------------------------------------------------------------------ grips
gr=[]
gpan=[gp(-4,-13.4),gp(1.8,-7.6),gp(9,-7.2),gp(L-2.4,-7.2),gp(L-2.4,-43.4),gp(9,-43.4),gp(3.4,-42.2),gp(-2.8,-37.6),gp(-9.6,-31),gp(-9.9,-21)]
for s in (-1,1):
    a,b=(W-.1,W+6.0) if s>0 else (-W-6.0,-W+.1)
    g=prism('Grip'+('L' if s>0 else 'R'),smooth(gpan,2,(3,4)),a,b,4.8,6,lambda c,s=s:abs(c.y)>W+3,clamp=False)
    for t,sx in ((7.5,-25.3),(L-10,-25.3)):
        q=gp(t,sx); boo(g,cyl('c',(q[0],s*(W+6.0),q[1]),'y',3.9,3.2,28))
        sc=cyl('Screw',(q[0],s*(W+5.0),q[1]),'y',3.6,1.9,28); boo(sc,box('c',(q[0]-5,s*(W+5.95)-.6,q[1]-.45),(q[0]+5,s*(W+5.95)+.6,q[1]+.45))); sc.data.transform(Matrix.Translation((q[0],0,q[1]))@Matrix.Rotation(.5*s+t*.03,4,'Y')@Matrix.Translation((-q[0],0,-q[1]))); gr.append(tag(sc,'screw'))
    gr.append(tag(g,'grip'))
# lanyard loop left out; magazine
mg=tilt(prism('Mag',smooth([(-42.6,-34+20),(-8.4,-34+22),(-8.4,-118+2),(-42.6,-118+2)],0),-6.6,6.6,2.6,3)); mg.data.transform(Matrix.Translation((0,0,0)))
# magazine in grip axes: s across, t down the axis; origin at gp(0,0)
bpy.data.objects.remove(mg)
mg=tilt(prism('Mag',[(-43.4,8),(-8,8),(-8,-L-1.5),(-43.4,-L-1.5)],-6.6,6.6,2.4,3,lambda c:True))
fp=tilt(prism('c',smooth([(-46.6,-L-1.2),(-4.6,-L-1.2),(-4.2,-L-3.6),(-46.2,-L-3.6)],0),-8.0,8.0,1.0,2)); uni(mg,fp)
for t in range(5):
    c=tilt(cyl('c',(-36,0,-16-t*13.5),'y',1.6,40,18)); boo(mg,c)
tag(mg,'mag')
rd=cyl('Round',(0,0,0),'x',5.7,23,24); uni(rd,cyl('c',(14.3,0,0),'x',5.5,6,24,3.4)); q=gp(-11,-25.7); rd.data.transform(Matrix.Translation((q[0]+2,0,q[1]))@Matrix.Rotation(math.radians(-4),4,'Y')); tag(rd,'brass')
SL=[body,rs,fs,bush,plug,extr]+dots
for o in SL: o['part']='slide'
for o in [mg,rd]: o['part']='mag'
hm['part']='hammer'; trg['part']='trigger'
for o in bpy.data.objects:
    if 'part' not in o: o['part']='frame'
# bevel + normals
for o in bpy.data.objects:
    bm=bmesh.new(); bm.from_mesh(o.data); bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=.012); bmesh.ops.dissolve_limit(bm,angle_limit=math.radians(.6),verts=bm.verts,edges=bm.edges); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bm.to_mesh(o.data); bm.free()
    w={'grip':.35,'dot':0,'slide':.28,'frame':.35,'brass':.15,'screw':.18}.get(o['mat'],.25)
    if w:
        m=o.modifiers.new('bv','BEVEL'); m.width=w; m.segments=2; m.limit_method='ANGLE'; m.angle_limit=math.radians(32); m.use_clamp_overlap=True; m.miter_outer='MITER_ARC'; m.harden_normals=False
    for p in o.data.polygons: p.use_smooth=True
    m=o.modifiers.new('w','WEIGHTED_NORMAL'); m.keep_sharp=True; m.weight=60
bpy.context.view_layer.update(); dg=bpy.context.evaluated_depsgraph_get(); tot=0
for o in list(bpy.data.objects):
    me=bpy.data.meshes.new_from_object(o.evaluated_get(dg)); o.modifiers.clear(); o.data=me; me.calc_loop_triangles(); tot+=len(me.loop_triangles); print('%-12s %-8s %-8s %6d'%(o.name,o['part'],o['mat'],len(me.loop_triangles)))
print('tris',tot)
MN=['slide','frame','steel','control','sight','dot','barrel','mag','brass','screw','grip']; PN=['frame','slide','mag','hammer','trigger']
for n in MN: bpy.data.materials.new(n)
bpy.ops.object.select_all(action='DESELECT')
for o in list(bpy.data.objects):
    o.data.materials.clear(); o.data.materials.append(bpy.data.materials[o['mat']]); a=o.data.attributes.new('part','INT','FACE'); a.data.foreach_set('value',[PN.index(o['part'])]*len(o.data.polygons))
    for p in o.data.polygons: p.material_index=0
    o.select_set(True)
bpy.context.view_layer.objects.active=body; bpy.ops.object.join(); body.name='M45'
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.uv.smart_project(angle_limit=math.radians(60),island_margin=.0015,area_weight=.3,correct_aspect=True,scale_to_bounds=False)
try: bpy.ops.uv.pack_islands(rotate=True,margin=.0022,shape_method='AABB')
except Exception as e: print(e)
bpy.ops.object.mode_set(mode='OBJECT'); print([m.name for m in body.data.materials])
bpy.ops.wm.save_as_mainfile(filepath=sys.argv[1])
