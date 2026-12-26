# side-projected detail maps (x -30..190, z -125..35 mm, 16 px/mm): R engraving left, G engraving right, B checkering height
import numpy as np, math
from PIL import Image, ImageDraw, ImageFont, ImageFilter
S=16; X0,X1,Z0,Z1=-30,190,-125,35; Wd,Hg=(X1-X0)*S,(Z1-Z0)*S
F='/usr/share/fonts/truetype/dejavu/'
def eng(items,flip):
    im=Image.new('L',(Wd,Hg),0)
    for txt,x,z,h,f in items:
        ft=ImageFont.truetype(F+f,int(h*S*1.35)); b=ft.getbbox(txt); t=Image.new('L',(b[2]+8,b[3]+8),0); ImageDraw.Draw(t).text((2,2),txt,font=ft,fill=255)
        if not flip: t=t.transpose(Image.FLIP_LEFT_RIGHT)      # left side is seen with x running right to left
        w,hh=t.size; im.paste(t,(int((x-X0)*S-w/2),int((Z1-z)*S-hh/2)),t)
    return np.asarray(im.filter(ImageFilter.GaussianBlur(1.2)),np.float32)/255
L=eng([('BLACKWOOD ARMS CO.',93,10.2,2.5,'DejaVuSerif-Bold.ttf'),('CAL. .45 AUTO',93,6.2,2.1,'DejaVuSerif-Bold.ttf')],False)
R=eng([('PROPERTY OF ASHFORD COUNTY',120,-6.8,1.9,'DejaVuSans-Bold.ttf'),('No 70428',38,-8.6,2.2,'DejaVuSans-Bold.ttf')],True)
zz,xx=np.mgrid[0:Hg,0:Wd].astype(np.float32); x=X0+xx/S; z=Z1-zz/S
G=math.radians(17.5); dx=x-50.5; dz=z+33
t=-math.sin(G)*dx-math.cos(G)*dz; s=math.cos(G)*dx-math.sin(G)*dz
p=1.25; a=math.radians(30); u=(s*math.cos(a)+t*math.sin(a))/p; v=(s*math.cos(a)-t*math.sin(a))/p
tri=lambda q: 1-2*np.abs(q-np.floor(q)-.5)
h=np.minimum(tri(u),tri(v))
def dia(t0,s0,ht,hs): return np.abs(t-t0)/ht+np.abs(s-s0)/hs
ins=(t>0.5)&(t<77.6-3)&(s<-9.6)&(s>-41.0)&(s+ -0*t< -9.6)
ins&=(t> 3+ (np.abs(s+25.3)/15.7)**3*6)
b=np.minimum(dia(7.5,-25.3,13,9.5),dia(70,-25.3,13,9.5)); ins&=b>1
m=Image.fromarray((ins*255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(2)); m=np.asarray(m,np.float32)/255
B=.35*(1-m)+m*(.05+.95*h)
Image.fromarray((np.stack([L,R,B],-1)*255).astype(np.uint8)).save('side.png'); Image.fromarray((m*255).astype(np.uint8)).save('chk.png')
