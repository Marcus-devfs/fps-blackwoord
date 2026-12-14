import json,os,numpy as np
CT={5120:np.int8,5121:np.uint8,5122:np.int16,5123:np.uint16,5125:np.uint32,5126:np.float32}
NC={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4,'MAT4':16}
def q2m(q):
    x,y,z,w=q
    return np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
class G:
    def __init__(s,path):
        s.dir=os.path.dirname(path); s.j=json.load(open(path))
        s.bufs=[open(os.path.join(s.dir,b['uri']),'rb').read() for b in s.j['buffers']]
    def acc(s,i):
        a=s.j['accessors'][i]; bv=s.j['bufferViews'][a['bufferView']]
        dt=CT[a['componentType']]; n=NC[a['type']]
        off=bv.get('byteOffset',0)+a.get('byteOffset',0)
        stride=bv.get('byteStride',0); isz=np.dtype(dt).itemsize*n
        buf=s.bufs[bv['buffer']]
        if stride and stride!=isz:
            raw=np.frombuffer(buf,np.uint8,a['count']*stride,off).reshape(a['count'],stride)[:,:isz]
            arr=np.frombuffer(raw.tobytes(),dt).reshape(a['count'],n)
        else: arr=np.frombuffer(buf,dt,a['count']*n,off).reshape(a['count'],n)
        arr=arr.astype(np.float64 if dt==np.float32 else np.int64)
        if a.get('normalized'):
            arr=arr/ {np.uint8:255,np.uint16:65535,np.int8:127,np.int16:32767}[dt]
        return arr
    def nodes(s):
        """yield (nodeName, worldMatrix4, meshIndex)"""
        out=[]
        def rec(ni,M):
            n=s.j['nodes'][ni]
            if 'matrix' in n: L=np.array(n['matrix']).reshape(4,4).T
            else:
                L=np.eye(4); R=q2m(n.get('rotation',[0,0,0,1])); S=np.diag(n.get('scale',[1,1,1]))
                L[:3,:3]=R@S; L[:3,3]=n.get('translation',[0,0,0])
            W=M@L
            if 'mesh' in n: out.append((n.get('name','node%d'%ni),W,n['mesh']))
            for c in n.get('children',[]): rec(c,W)
        sc=s.j['scenes'][s.j.get('scene',0)]
        for r in sc['nodes']: rec(r,np.eye(4))
        return out
    def prims(s,mi):
        for p in s.j['meshes'][mi]['primitives']:
            at=p['attributes']
            pos=s.acc(at['POSITION']); nor=s.acc(at['NORMAL']) if 'NORMAL' in at else None
            uv=s.acc(at['TEXCOORD_0']) if 'TEXCOORD_0' in at else np.zeros((len(pos),2))
            idx=s.acc(p['indices']).reshape(-1) if 'indices' in p else np.arange(len(pos))
            yield pos,nor,uv,idx,p.get('material',-1)
    def mat(s,i):
        m=s.j['materials'][i]; pb=m.get('pbrMetallicRoughness',{})
        def tex(t):
            if not t: return None
            im=s.j['images'][s.j['textures'][t['index']]['source']]
            return os.path.join(s.dir,im['uri'])
        return dict(name=m.get('name','mat%d'%i),base=tex(pb.get('baseColorTexture')),mr=tex(pb.get('metallicRoughnessTexture')),
            nor=tex(m.get('normalTexture')),ao=tex(m.get('occlusionTexture')),color=pb.get('baseColorFactor',[1,1,1,1]),
            metal=pb.get('metallicFactor',1.0),rough=pb.get('roughnessFactor',1.0),alpha=m.get('alphaMode','OPAQUE'),cutoff=m.get('alphaCutoff',0.5),double=m.get('doubleSided',False))
