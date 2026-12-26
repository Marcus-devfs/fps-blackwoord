# Converts Poly Haven glTF assets into TLC runtime meshes (.bytes) + URP texture sets.
import sys,os,re,json,struct,numpy as np
sys.path.insert(0,os.path.dirname(__file__))
from gltf import G
from PIL import Image
RAW=os.environ.get('PH_RAW','/home/user/ext/ph_raw'); OUT=sys.argv[1]   # argv[2] (optional): a spec .json with other models, e.g. spec_etapa2.json
MD=os.path.join(OUT,'Meshes'); TD=os.path.join(OUT,'Tex'); os.makedirs(MD,exist_ok=True); os.makedirs(TD,exist_ok=True)
# name: (asset, [parts: (partName, nodeRegex)], maxTrisPerPart, texRes, keepFrame)
S=lambda a,res=512,mx=12000,parts=None,keep=False:(a,parts or [('main','.*')],mx,res,keep)
SPEC={
 'pistol':S('service_pistol',1024,20000,[('frame','_pistol_a$'),('slide','_slide_a$'),('hammer','_hammer_a$'),('trigger','_trigger_a$'),('mag','_magazine_loaded$')],True),
 'stump':S('tree_stump_01',512,6000),'deadtrunk':S('dead_tree_trunk_02',1024,9000),'boulder':S('boulder_01',1024,7000),
 'rock':S('rock_moss_set_01',1024,3500,[('a','rock01'),('b','rock02'),('c','rock03'),('d','rock04'),('e','rock05'),('f','rock06')]),
 'shrub':S('shrub_02',512,9999,[('a','_a$'),('b','_b$'),('c','_c$'),('d','_d$')]),
 'fern':S('fern_02',512,9999,[('a','_a$'),('b','_b$'),('c','_c$'),('d','_d$')]),
 'lamp1':S('street_lamp_01',512,10000),'lamp2':S('street_lamp_02',512,10000),
 'hydrant':S('fire_hydrant',512,6000,[('main','^fire_hydrant(_cap_0\\d|_chain)?_aged$')]),
 'utilitybox':S('utility_box_01'),'trashcan':S('metal_trash_can',512,8000,[('main','^metal_trash_can_rust')]),
 'picnic':S('wooden_picnic_table'),'bench':S('painted_wooden_bench'),'chalkboard':S('standing_chalkboard_01'),
 'barstool':S('bar_chair_round_01',512,9000),'roundtable':S('round_wooden_table_01'),
 'wine':S('wine_bottles_01',512,3000,[('a','bordeaux'),('b','alsace'),('c','burgundy'),('d','champagne')]),
 'register':S('CashRegister_01',512,6000),'cagelight':S('caged_hanging_light',512,6000),
 'barrels':S('wooden_barrels_01',1024,8000,[('a','barrel01$')]),
 'officedesk':S('metal_office_desk',1024),'armchairmod':S('modern_arm_chair_01'),'radio':S('vintage_radio_transceiver',512,9000,[('main','^vintage_radio_transceiver(_dial|_speaker|_microphone|_cables)?$')]),
 'clipboard':S('clipboard',512,3000),'notepads':S('office_notepads'),'shelfsteel2':S('steel_frame_shelves_02'),
 'clock':S('wall_clock'),'binder':S('binder_notebook',512,3000,[('main','closed$')]),
 'sofa':S('Sofa_01',1024),'armchair':S('ArmChair_01'),'table':S('WoodenTable_01'),'bed':S('old_bed_frame',1024,12000),
 'nightstand':S('ClassicNightstand_01'),'bookshelf':S('wooden_bookshelf_worn',1024),'rocking':S('Rockingchair_01',512,8000),
 'oillamp':S('vintage_oil_lamp'),'cabinet':S('painted_wooden_cabinet',1024),'tv':S('Television_01'),'fan':S('ceiling_fan',512,8000),
 'diningtable':S('dining_table',1024),'diningchair':S('dining_chair_02',512,7000),
 'barrel':S('Barrel_01'),'barrel3':S('barrel_03'),'tyre':S('old_tyre'),'jerrycan':S('metal_jerrycan',512,5000),'toolcart':S('tool_cart',512,9000),
 'toolchest':S('metal_tool_chest',512,9000),'generator':S('portable_generator',512,9000),'propane':S('propane_tank'),'handtruck':S('hand_truck',512,10000),
 'rim':S('rusted_wheel_rim_01',512,6000),'coveredcar':S('covered_car',1024),'box':S('cardboard_box_01',512,2500),'oiltin':S('oil_tin'),
 'crate':S('wooden_crate_01'),'crate2':S('wooden_crate_02'),'bucket':S('wooden_bucket_01'),'axe':S('wooden_axe'),'ladder':S('wooden_ladder'),
 'wateringcan':S('watering_can_metal_01',512,6000),'basket':S('wicker_basket_01',512,6000),'hatchet':S('hatchet'),'firepit':S('stone_fire_pit'),
 'lantern':S('wooden_lantern_01'),'flashlight':S('vintage_flashlight',512,6000),
 'rifle':S('bolt_action_rifle_7_62',1024,16000,[('body','(_scope|_wrap|_7_62|_trigger)$'),('bolt','_bolt_[ab]$')],True),
 'drawercab':S('drawer_cabinet',512,6000),
'desklamp':S('desk_lamp_arm_01',512,5000),
}
if len(sys.argv)>2: SPEC={k:(v[0],[tuple(p) for p in v[1]] if v[1] else [('main','.*')],v[2],v[3],bool(v[4]) if len(v)>4 else False) for k,v in json.load(open(sys.argv[2])).items()}
texdone={}
def load(p): return Image.open(p) if p else None
def mk_tex(g,mi,res):
    m=g.mat(mi); key=re.sub(r'[^A-Za-z0-9_]','_',m['name']).lower()
    if (key,res) in texdone: return texdone[(key,res)]
    r=dict(key=key,color=m['color'],metal=m['metal'],rough=m['rough'],alpha=m['alpha'],cutoff=m['cutoff'],double=m['double'],d=None,n=None,m=None)
    base=load(m['base'])
    if base:
        cut=m['alpha']!='OPAQUE' and base.mode=='RGBA'
        im=base.convert('RGBA' if cut else 'RGB').resize((res,res),Image.LANCZOS)
        if cut: im.save(os.path.join(TD,key+'_d.png'),optimize=True); r['d']=key+'_d'
        else: im.save(os.path.join(TD,key+'_d.jpg'),quality=88); r['d']=key+'_d'
    nor=load(m['nor'])
    if nor:
        nor.convert('RGB').resize((res,res),Image.LANCZOS).save(os.path.join(TD,key+'_n.jpg'),quality=92); r['n']=key+'_n'
    mr=load(m['mr']); ao=load(m['ao'])
    if mr or ao:
        mres=min(res,512)
        mr=(mr.convert('RGB').resize((mres,mres)) if mr else None); ao=(ao.convert('RGB').resize((mres,mres)) if ao else None)
        A=np.asarray(mr,np.float32)/255 if mr is not None else None
        O=np.asarray(ao,np.float32)/255 if ao is not None else None
        metal=(A[...,2]*m['metal']) if A is not None else np.zeros((mres,mres))
        rough=(A[...,1]*m['rough']) if A is not None else np.full((mres,mres),m['rough'])
        occ=O[...,0] if O is not None else (A[...,0] if A is not None and m['mr']==m['ao'] else np.ones((mres,mres)))
        if O is None and m['ao'] is None: occ=np.ones((mres,mres))
        out=np.stack([metal,occ,np.zeros_like(metal),1-rough],-1)
        Image.fromarray((np.clip(out,0,1)*255).astype(np.uint8),'RGBA').save(os.path.join(TD,key+'_m.png'),optimize=True); r['m']=key+'_m'
    texdone[(key,res)]=r; return r
def decimate(P,N,U,F,target):
    """Collapse with Blender on the welded surface, texture coordinates on the face corners. (The first converter simplified the
    mesh split at its texture seams: every seam opened and boards, tubes and lids came out in tatters.)"""
    if len(F)<=target: return P,N,U,F
    import bpy
    size=np.ptp(P,axis=0).max(); W,inv=np.unique(np.round(P/size,6),axis=0,return_inverse=True); inv=inv.reshape(-1); f=inv[F]
    ok=(f[:,0]!=f[:,1])&(f[:,1]!=f[:,2])&(f[:,2]!=f[:,0]); f=f[ok]; c=F[ok]
    me=bpy.data.meshes.new('d'); me.from_pydata((W*size).tolist(),[],f.tolist())
    uv=me.uv_layers.new(name='uv'); uv.data.foreach_set('uv',U[c].astype('f4').reshape(-1)); me.update()
    o=bpy.data.objects.new('d',me); bpy.context.scene.collection.objects.link(o)
    m=o.modifiers.new('d','DECIMATE'); m.ratio=target/len(f); m.use_collapse_triangulate=True
    e=o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); e.calc_loop_triangles()
    n=len(e.loop_triangles); tl=np.empty(n*3,'i4'); e.loop_triangles.foreach_get('loops',tl); tv=np.empty(n*3,'i4'); e.loop_triangles.foreach_get('vertices',tv)
    co=np.empty(len(e.vertices)*3,'f4'); e.vertices.foreach_get('co',co); co=co.reshape(-1,3).astype('f8')
    u=np.empty(len(e.loops)*2,'f4'); e.uv_layers[0].data.foreach_get('uv',u); u=u.reshape(-1,2)[tl]
    bpy.data.objects.remove(o); tv=tv.reshape(-1,3)
    a=np.cross(co[tv[:,1]]-co[tv[:,0]],co[tv[:,2]]-co[tv[:,0]]); l=np.linalg.norm(a,axis=1); k=l>1e-14; u=u.reshape(-1,3,2)[k]; tv=tv[k]; a=a[k]; fn=a/l[k][:,None]
    # corner normals: the faces around the vertex that turn less than 40 degrees from this one, weighted by area
    around=[[] for _ in co]
    for t,q in enumerate(tv):
        for v in q: around[v].append(t)
    cn=np.empty((len(tv),3,3))
    for t,q in enumerate(tv):
        for h,v in enumerate(q):
            r=np.array(around[v]); r=r[fn[r]@fn[t]>.766]; x=a[r].sum(0); cn[t,h]=x/max(np.linalg.norm(x),1e-12)
    key=np.c_[tv.reshape(-1),np.round(u.reshape(-1,2)*8192),np.round(cn.reshape(-1,3)*64)]
    _,first,back=np.unique(key,axis=0,return_index=True,return_inverse=True)
    return co[tv.reshape(-1)[first]],cn.reshape(-1,3)[first],u.reshape(-1,2)[first].astype('f8'),back.reshape(-1,3)
ONLY=set(os.environ.get('PH_ONLY','').split()); SPEC={k:v for k,v in SPEC.items() if not ONLY or k in ONLY}   # PH_ONLY="a b c": just these
manifest={}
for name,(asset,parts,mx,res,keep) in SPEC.items():
    g=G(f'{RAW}/{asset}/{asset}.gltf'); info=json.load(open(f'{RAW}/{asset}/info.json'))
    nodes=g.nodes(); matmap={}; mats=[]; outparts=[]
    allP=[]
    for pname,rx in parts:
        groups={}  # matIndex -> lists
        for nm,W,mi in nodes:
            if not re.search(rx,nm): continue
            Nm=np.linalg.inv(W[:3,:3]).T
            for pos,nor,uv,idx,m in g.prims(mi):
                p=(W[:3,:3]@pos.T).T+W[:3,3]
                n=(Nm@nor.T).T if nor is not None else np.zeros_like(p)
                n/=np.maximum(np.linalg.norm(n,axis=1,keepdims=True),1e-9)
                groups.setdefault(m,[]).append((p,n,uv,idx.reshape(-1,3)))
        if not groups: print('!! no nodes',name,pname); continue
        tot=sum(len(f) for gl in groups.values() for _,_,_,f in gl)
        subs=[]
        for m,gl in groups.items():
            P=[];Nn=[];U=[];F=[];o=0
            for p,n,uv,f in gl: P.append(p);Nn.append(n);U.append(uv);F.append(f+o);o+=len(p)
            P=np.vstack(P);Nn=np.vstack(Nn);U=np.vstack(U);F=np.vstack(F)
            tgt=int(mx*len(F)/tot) if tot>mx else len(F)
            if tgt<len(F) and g.mat(m)['alpha']!='MASK': P,Nn,U,F=decimate(P,Nn,U,F,max(tgt,200))
            if m not in matmap:
                matmap[m]=len(mats); mats.append(mk_tex(g,m,res))
            subs.append((matmap[m],P,Nn,U,F))
        outparts.append((pname,subs))
    # unity conversion: x -> -x, flip winding, v -> 1-v; recenter (bottom-center) unless keep
    blob=bytearray(b'TLCM'); blob+=struct.pack('<ii',1,len(outparts)); pinfo=[]
    for pname,subs in outparts:
        P=np.vstack([s[1] for s in subs])*[-1,1,1]
        mn,mxb=P.min(0),P.max(0)
        off=np.zeros(3) if keep else np.array([-(mn[0]+mxb[0])/2,-mn[1],-(mn[2]+mxb[2])/2])
        vs=[];ns=[];us=[];sub=[];o=0
        for mi,Pp,Nn,U,F in subs:
            vs.append(Pp*[-1,1,1]+off); ns.append(Nn*[-1,1,1]); us.append(np.c_[U[:,0],1-U[:,1]])
            sub.append((mi,(F[:,[0,2,1]]+o).reshape(-1))); o+=len(Pp)
        V=np.vstack(vs).astype('<f4');Nn=np.vstack(ns).astype('<f4');U=np.vstack(us).astype('<f4')
        nb=pname.encode(); blob+=struct.pack('<i',len(nb))+nb+struct.pack('<i',len(V))
        blob+=V.tobytes()+Nn.tobytes()+U.tobytes()+struct.pack('<i',len(sub))
        for mi,I in sub: blob+=struct.pack('<ii',mi,len(I))+I.astype('<u4').tobytes()
        b0=V.min(0);b1=V.max(0)
        pinfo.append(dict(name=pname,min=b0.round(4).tolist(),max=b1.round(4).tolist(),tris=int(sum(len(I) for _,I in sub)//3)))
    open(os.path.join(MD,name+'.bytes'),'wb').write(bytes(blob))
    manifest[name]=dict(source=asset,authors=list(info.get('authors',{}).keys()),parts=pinfo,mats=mats)
    print(name,[(p['name'],p['tris'],[round(x,2) for x in np.subtract(p['max'],p['min'])]) for p in pinfo])
json.dump(manifest,open(os.path.join(OUT,'manifest.json'),'w'),indent=0)
