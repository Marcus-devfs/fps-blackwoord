#!/usr/bin/env python3
"""Muzzle blast sheet (Resources/World/Tex/fx_muzzle.png, 1024x1024, 4x4, black = nothing, drawn additively).
Rows 0-1: eight blasts seen from the front; rows 2-3: eight seen from the side (barrel on the left edge). Own work, no source image."""
import numpy as np,sys
from PIL import Image
from scipy.ndimage import gaussian_filter,map_coordinates
N=256; r=np.random.RandomState(11)
def fbm(n,o=5,b=4):
    a=np.zeros((n,n))
    for i in range(o):
        g=r.rand(b*2**i+3,b*2**i+3); y,x=np.mgrid[0:n,0:n]/n*(b*2**i); a+=map_coordinates(g,[y,x],order=3)*.55**i
    return (a-a.min())/(a.max()-a.min())
def ramp(v):
    v=np.clip(v,0,1)[...,None]; c=np.array([[0,0,0],[.30,.05,.01],[.95,.34,.07],[1,.72,.30],[1,.95,.80]]); p=v*4; i=np.clip(p.astype(int),0,3)[...,0]; f=p-i[...,None]; return c[i]*(1-f)+c[i+1]*f
def front(k):
    y,x=np.mgrid[0:N,0:N]/(N/2)-1; w=fbm(N,4,3)-.5; w2=fbm(N,4,3)-.5; x=x+w*.35; y=y+w2*.35; R=np.hypot(x,y); a=np.arctan2(y,x)
    n=[3,4,5,5,6,4,5,3][k]; ph=r.rand()*6.28; am=r.uniform(.55,1,n); L=np.zeros_like(R)
    for j in range(n):
        d=np.angle(np.exp(1j*(a-ph-j*6.283/n-r.uniform(-.25,.25)))); L=np.maximum(L,am[j]*np.exp(-(d/.30)**2))
    core=np.exp(-(R/.20)**2)*1.15; ball=np.exp(-(R/.34)**2)*.62*(.45+.9*fbm(N,5,5)); lob=L*np.exp(-(R/.46)**1.7)*1.25*(.35+1.1*fbm(N,5,6))*np.clip(1.08-R,0,1)
    return core+ball+lob
def side(k):
    y,x=np.mgrid[0:N,0:N]/N; y=(y-.5)*2; w=fbm(N,5,4)-.5; ln=r.uniform(.62,.9); u=x/ln; y2=y+w*(.10+.55*x)
    half=(.05+.42*np.clip(u,0,1)**.62*np.clip(1.02-u,0,1)**.55); body=np.exp(-(y2/np.maximum(half,.02))**2*1.6)*np.clip(1.05-u,0,1)**.7*(.35+1.0*fbm(N,5,6))
    jet=np.exp(-(y/(.05+.05*x))**2)*np.exp(-x/.22)*1.25; ball=np.exp(-((x-.30*ln)**2/.020+y2**2/.060))*.55
    return (body*.95+jet+ball)*np.clip(x/.02,0,1)*np.clip((1-x)/.08,0,1)*np.clip((1-np.abs(y))/.1,0,1)
im=np.zeros((4*N,4*N,3))
for k in range(16):
    v=gaussian_filter(front(k) if k<8 else side(k-8),.8); im[k//4*N:(k//4+1)*N,k%4*N:(k%4+1)*N]=ramp(v*(1.0 if k<8 else .95))
    b=2; s=im[k//4*N:(k//4+1)*N,k%4*N:(k%4+1)*N]; s[:b]=s[-b:]=0; s[:,-b:]=0
    if k<8: s[:,:b]=0
im[...,1]=np.maximum(im[...,1],im[...,0]*.58); im[...,2]=np.maximum(im[...,2],im[...,0]*.26)   # the thin edge stays orange, never pink against the sky
Image.fromarray((im*255).astype(np.uint8)).save(sys.argv[1])
