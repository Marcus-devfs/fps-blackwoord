# m.blend (one joined object, face attribute "part") -> TLCM container used by PH.cs, plus the manifest entry.
# usage: python3 export.py m.blend <Resources/PH>
import bpy, sys, struct, json, os
import numpy as np
PN=['frame','slide','mag','hammer','trigger']
bpy.ops.wm.open_mainfile(filepath=sys.argv[1]); PHD=sys.argv[2]
src=bpy.data.objects['M45']
def part_mesh(i, ratio):
    o=src.copy(); o.data=src.data.copy(); bpy.context.collection.objects.link(o)
    import bmesh
    bm=bmesh.new(); bm.from_mesh(o.data); la=bm.faces.layers.int['part']
    bmesh.ops.delete(bm,geom=[f for f in bm.faces if f[la]!=i],context='FACES')
    bm.to_mesh(o.data); bm.free()
    if ratio<1:
        d=o.modifiers.new('d','DECIMATE'); d.ratio=ratio; d.use_collapse_triangulate=True
        w=o.modifiers.new('w','WEIGHTED_NORMAL'); w.keep_sharp=True; w.weight=60
    me=bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    me.calc_loop_triangles(); nl=len(me.loops)
    co=np.empty(len(me.vertices)*3,'f4'); me.vertices.foreach_get('co',co); co=co.reshape(-1,3)
    vi=np.empty(nl,'i4'); me.loops.foreach_get('vertex_index',vi)
    no=np.array([c.vector[:] for c in me.corner_normals],'f4'); uv=np.empty(nl*2,'f4'); me.uv_layers.active.data.foreach_get('uv',uv); uv=uv.reshape(-1,2)
    tr=np.empty(len(me.loop_triangles)*3,'i4'); me.loop_triangles.foreach_get('loops',tr); tr=tr.reshape(-1,3)
    p=co[vi]; P=np.stack([-p[:,1],p[:,2],p[:,0]],1)*.001; N=np.stack([-no[:,1],no[:,2],no[:,0]],1)
    if i==0 or i==1:                                       # inside of the bore: dark, whatever the sky reflects (empty, black part of the atlas)
        R=np.hypot(p[:,1],p[:,2]-12.6); q=(R[tr]<5.79).all(1)&(p[tr][:,:,0]>100).all(1); uv[tr[q].ravel()]=(.33,.30); print('bore faces',int(q.sum()))
    key=np.concatenate([np.round(P*1e6),np.round(N*400),np.round(uv*20000)],1).astype('i4')
    _,first,inv=np.unique(key,axis=0,return_index=True,return_inverse=True); inv=inv.ravel()
    T=inv[tr][:,[0,2,1]]                                   # the mapping mirrors: wind the other way
    T=T[(T[:,0]!=T[:,1])&(T[:,1]!=T[:,2])&(T[:,0]!=T[:,2])]
    bpy.data.objects.remove(o); P,N,uv=P[first],N[first],uv[first]
    fn=np.cross(P[T[:,1]]-P[T[:,0]],P[T[:,2]]-P[T[:,0]]); print('winding agrees with normals', float(((fn*N[T[:,0]]).sum(1)>0).mean()))
    return P.astype('f4'),N.astype('f4'),uv.astype('f4'),T.astype('u4')
out=bytearray(b'TLCM'+struct.pack('<ii',1,len(PN)*2)); parts=[]
for lod,ratio in (('',1.0),('_l',.22)):
    for i,n in enumerate(PN):
        P,N,U,T=part_mesh(i,ratio); nm=n+lod
        out+=struct.pack('<i',len(nm))+nm.encode()+struct.pack('<i',len(P))+P.tobytes()+N.tobytes()+U.tobytes()+struct.pack('<iii',1,0,T.size)+T.tobytes()
        parts.append(dict(name=nm,min=[float(x) for x in P.min(0)],max=[float(x) for x in P.max(0)],tris=len(T))); print(nm,len(P),len(T),P.min(0),P.max(0))
open(os.path.join(PHD,'Meshes','pistol45.bytes'),'wb').write(out)
mf=os.path.join(PHD,'ph_manifest.json'); raw=open(mf).read(); m=json.loads(raw)
m['assets']=[a for a in m['assets'] if a['name']!='pistol45']+[dict(name='pistol45',source='m45',authors=['The Last County'],parts=parts,mats=[dict(key='m45',color=[1,1,1,1],metal=1.0,rough=1.0,blend=False,cutout=False,cutoff=.5,d='m45_d',n='m45_n',m='m45_m')])]
json.dump(m,open(mf,'w'),ensure_ascii=False,**({'indent':1} if raw.count('\n')>50 else {}))
