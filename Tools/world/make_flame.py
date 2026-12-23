"""Textura das chamas do jogo (Resources/World/Tex/fx_flame.png): 16 quadros de ruído deformado, feita do zero. Uso: make_flame.py saida.png"""
import sys
import numpy as np
from PIL import Image
from scipy.ndimage import map_coordinates
# 4x4 quadros de uma língua de fogo (ruído com deformação, subindo), 256 px cada; cor pronta para mistura aditiva
rng=np.random.default_rng(7); N=256
def lattice(p): return rng.random((p,p))
def noise(L,x,y):
    p=L.shape[0]; return map_coordinates(L,[ (y%p), (x%p)],order=3,mode='grid-wrap')
Ls=[lattice(8) for _ in range(6)]
def fbm(x,y,k): return sum(noise(Ls[(k+i)%6],x*2**i,y*2**i)*.5**i for i in range(4))/1.875
v,u=np.mgrid[0:N,0:N]/(N-1); y=1-v; x=(u-.5)*2     # y: 0 base, 1 ponta
out=np.zeros((N*4,N*4,4),np.uint8)
for q in range(16):
    t=q/16*8;
    wx=(fbm(x*1.6+3.1,y*2.2-t*.5,1)-.5)*(.25+1.05*y)
    wy=(fbm(x*2.1+9,y*2.0-t*.5+4,2)-.5)*.35
    X=x+wx; Y=np.clip(y+wy*y,0,1.2)
    larg=.62*np.clip(Y/.10,0,1)**.5*np.clip(1-Y,0,1)**.62*(1.05)+1e-3
    forma=1-np.abs(X)/larg
    n=fbm(x*2.6+wx,y*1.7-t*.5,3)
    f=np.clip(forma*1.15+(n-.5)*(1.1+1.9*y)-.32*y,0,None)
    f*=np.clip((1-np.abs(x))/.12,0,1)*np.clip(y/.05,0,1)*np.clip((1-y)/.10,0,1)
    d=fbm(x*4.2+wx*2+5,y*2.6-t*.5,4)
    f=np.clip(f*1.1,0,1)*np.clip(.35+1.5*(d-.18),.25,1.1)*np.clip(y/.30,0,1)**.8; f=np.clip(f,0,1)
    r=np.clip(f*1.9,0,1); g=np.clip(f*1.05-.06,0,1)**1.5; b=np.clip(f*.8-.35,0,1)**1.6
    a=np.clip(f*1.8,0,1)
    im=(np.dstack([r,g,b,a])*255).astype(np.uint8)
    out[(q//4)*N:(q//4+1)*N,(q%4)*N:(q%4+1)*N]=im
Image.fromarray(out,'RGBA').save(sys.argv[1],optimize=True)
