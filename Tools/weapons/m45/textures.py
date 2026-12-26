# bk_col/orm/nrm.png (bake.py) -> Resources/PH/Tex/m45_{d,n}.jpg and m45_m.png (R metal, G occlusion, A smoothness)
# usage: python3 textures.py <folder of the bakes> <Resources/PH/Tex>
import sys, numpy as np
from PIL import Image
Image.MAX_IMAGE_PIXELS=None; A,O=sys.argv[1:3]
c=Image.open(A+'/bk_col.png').convert('RGB').resize((2048,2048),Image.LANCZOS); c.save(O+'/m45_d.jpg',quality=95,subsampling=0)
o=np.asarray(Image.open(A+'/bk_orm.png').convert('RGB').resize((1024,1024),Image.BOX))
e=np.asarray(c.resize((1024,1024),Image.BOX)).max(2)==0          # empty atlas: rough, never a mirror
o=o.copy(); o[e]=(0,0,255)
Image.fromarray(np.dstack([o[...,0],o[...,1],0*o[...,0],255-o[...,2]])).save(O+'/m45_m.png',optimize=True)
n=np.asarray(Image.open(A+'/bk_nrm.png').convert('RGB')).astype('f4'); n[n.sum(2)==0]=(127.5,127.5,255); n=n/127.5-1; n=n.reshape(2048,2,2048,2,3).mean((1,3)); n/=np.maximum(np.linalg.norm(n,axis=2,keepdims=True),1e-6)
Image.fromarray(np.clip((n+1)*127.5+.5,0,255).astype('u1')).save(O+'/m45_n.jpg',quality=96,subsampling=0)
