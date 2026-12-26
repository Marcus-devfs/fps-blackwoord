import sys,struct,json,numpy as np
from PIL import Image,ImageDraw
R='/home/user/fps-blackwoord/Assets/TheLastCounty/Resources/PH'
man={a['name']:a for a in json.load(open(R+'/ph_manifest.json'))['assets']}
def read(name):
    b=open(f'{R}/Meshes/{name}.bytes','rb').read(); o=12; parts=[]
    _,n=struct.unpack_from('<ii',b,4)
    for _ in range(n):
        l=struct.unpack_from('<i',b,o)[0];o+=4;pn=b[o:o+l].decode();o+=l
        vc=struct.unpack_from('<i',b,o)[0];o+=4
        V=np.frombuffer(b,'<f4',vc*3,o).reshape(-1,3);o+=vc*12
        N=np.frombuffer(b,'<f4',vc*3,o).reshape(-1,3);o+=vc*12
        U=np.frombuffer(b,'<f4',vc*2,o).reshape(-1,2);o+=vc*8
        sc=struct.unpack_from('<i',b,o)[0];o+=4;subs=[]
        for s in range(sc):
            mi,ic=struct.unpack_from('<ii',b,o);o+=8
            subs.append((mi,np.frombuffer(b,'<u4',ic,o).reshape(-1,3)));o+=ic*4
        parts.append((pn,V,N,U,subs))
    return parts
texc={}
def tex(k):
    if k not in texc:
        import glob
        f=[x for x in glob.glob(f'{R}/Tex/{k}.*') if not x.endswith('.meta')]; texc[k]=np.asarray(Image.open(f[0]).convert('RGB').resize((128,128))) if f else None
    return texc[k]
def render(name,yaw,S=220):
    a=man[name]; img=Image.new('RGB',(S,S),(40,40,48)); d=ImageDraw.Draw(img)
    polys=[]
    pn,V,N,U,subs=read(name)[0]
    c,s=np.cos(np.radians(yaw)),np.sin(np.radians(yaw))
    # rotate model by yaw (unity: x'=x c + z s, z'=-x s + z c); camera at +Z... looking -Z => screen x = -x
    X=V[:,0]*c+V[:,2]*s; Z=-V[:,0]*s+V[:,2]*c; Y=V[:,1]
    NX=N[:,0]*c+N[:,2]*s; NZ=-N[:,0]*s+N[:,2]*c
    ext=max(np.ptp(X),np.ptp(Y))*1.1; cx=(X.max()+X.min())/2; cy=(Y.max()+Y.min())/2
    sx=lambda x:(-(x-cx)/ext+0.5)*S; sy=lambda y:(0.5-(y-cy)/ext)*S
    L=np.array([0.4,0.6,0.7]);L/=np.linalg.norm(L)
    for mi,F in subs:
        md=a['mats'][mi]; t=tex(md['d']) if md['d'] else None
        col=np.array(md['color'][:3])*255
        for f in F[::max(1,len(F)//6000)]:
            z=Z[f].mean(); n=np.array([NX[f].mean(),N[f,1].mean(),NZ[f].mean()]); sh=0.35+0.65*max(0,n@L)
            if t is not None:
                uv=U[f].mean(0); px=t[int((1-uv[1]%1)*127),int((uv[0]%1)*127)]; cc=px*col/255
            else: cc=col
            polys.append((z,[(sx(X[i]),sy(Y[i])) for i in f],tuple(int(min(255,v*sh)) for v in cc)))
    polys.sort(key=lambda p:p[0])
    for z,pts,cc in polys: d.polygon(pts,fill=cc)
    d.text((4,4),f'{name} yaw{yaw}',fill=(255,255,0))
    return img
if __name__!="__main__": raise SystemExit
names=sys.argv[2:]; out=sys.argv[1]; views=[0,90]
sheet=Image.new('RGB',(220*len(views)*2,220*((len(names)+1)//2)))
for i,n in enumerate(names):
    for j,v in enumerate(views):
        sheet.paste(render(n,v),((i%2)*440+j*220,(i//2)*220))
sheet.save(out)
