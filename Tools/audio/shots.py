#!/usr/bin/env python3
"""Gunshot mixer for The Last County.
Builds every shot from the CC0 recordings of the Free Firearm Sound Library (see docs/TECHNICAL/AUDIO_SOURCES.md):
  shot_NN  player, stereo, dry: crack of the gun + low body (thump) + action noise
  mid_NN   other men, mono, within ~40 m: the same gun recorded in front of the shooter
  dist_NN  other men, mono, far away: no crack, low-passed, long roll
  Tails/out_*, in_*  what the place answers: open valley or closed room (played on top of shot_NN)
  Whiz/*   bullet passing close; Foley/gun_drop_*  a gun hitting the ground
usage: python3 -I shots.py <Prepared SFX Library folder> <Resources/Audio folder>"""
import subprocess,sys,os
import numpy as np
from scipy.signal import butter,sosfilt,sosfiltfilt,fftconvolve,resample_poly
SR=48000; LIB,OUT=sys.argv[1],sys.argv[2]
def rd(p,ch=2):
    b=subprocess.run(['ffmpeg','-v','error','-i',p,'-f','f32le','-ac',str(ch),'-ar',str(SR),'-'],capture_output=True,check=True).stdout
    return np.frombuffer(b,np.float32).reshape(-1,ch).astype(np.float64)
def onsets(x,thr=.25,gap=.8):
    m=np.abs(x).max(1); on=[]; last=-1e9
    for i in np.flatnonzero(m>thr*m.max()):
        if i-last>gap*SR: on.append(i)
        last=i
    return on
cache={}
def shot(path,i,dur,pre=.0015):
    if path not in cache: x=rd(f'{LIB}/{path}'); cache[path]=(x,onsets(x))
    x,on=cache[path]; a=max(0,on[i%len(on)]-int(pre*SR)); s=x[a:a+int(dur*SR)].copy(); n=int(dur*SR)
    if len(s)<n: s=np.vstack([s,np.zeros((n-len(s),2))])
    return s/np.abs(s).max()
def flt(x,kind,f,o=2): return sosfilt(butter(o,f,kind,fs=SR,output='sos'),x,axis=0)
def env(n,a,d): t=np.arange(n)/SR; return (np.clip(t/a,0,1) if a>0 else 1)*np.exp(-t/d)
def fade(x,out): n=int(out*SR); x=x.copy(); x[-n:]*=(np.cos(np.linspace(0,np.pi,n))*.5+.5)[:,None]; return x
def speed(x,k):
    n=len(x); t=np.arange(int(n/k))*k; return np.stack([np.interp(t,np.arange(n),x[:,c]) for c in range(x.shape[1])],1)
def pad(x,n): return x[:n] if len(x)>=n else np.vstack([x,np.zeros((n-len(x),x.shape[1]))])
def delay(x,s): return np.vstack([np.zeros((int(s*SR),x.shape[1])),x])
def thump(n,f0,f1,d,seed):
    r=np.random.RandomState(seed); t=np.arange(n)/SR; f=f1+(f0-f1)*np.exp(-t/.022); ph=2*np.pi*np.cumsum(f)/SR+r.rand()*.3
    b=np.sin(ph)*env(n,.0012,d); nz=flt(r.randn(n,1),'lowpass',240)[:,0]; nz/=np.abs(nz).max(); return np.stack([b+.55*nz*env(n,.001,d*.8)]*2,1)
def drive(x,g): return np.tanh(x*g)/np.tanh(g)
def lufs(p):
    o=subprocess.run(['ffmpeg','-hide_banner','-i',p,'-af','apad=pad_dur=1,ebur128','-f','null','-'],capture_output=True,text=True).stderr
    return [l for l in o.splitlines() if ' I:' in l][-1].split()[1]
rep=[]
def save(name,x,peak=.93,mono=False):
    if mono: x=x.mean(1,keepdims=True)
    x=x/np.abs(x).max()*peak; p=f'{OUT}/{name}.ogg'; os.makedirs(os.path.dirname(p),exist_ok=True)
    subprocess.run(['ffmpeg','-y','-v','error','-f','f32le','-ac',str(x.shape[1]),'-ar',str(SR),'-i','-','-ar','44100','-c:a','libvorbis','-q:a','6',p],input=x.astype(np.float32).tobytes(),check=True)
    m=x.mean(1); s=np.abs(np.fft.rfft(m[:int(.25*SR)]))**2; f=np.fft.rfftfreq(int(min(.25*SR,len(m))),1/SR)[:len(s)]
    e=lambda a:20*np.log10(np.sqrt((x[int(a*SR):int((a+.05)*SR)]**2).mean())+1e-6) if a+.05<len(x)/SR else -99
    rep.append(f'{name:28s} {len(x)/SR:.2f}s {lufs(p):>6s} LUFS  <200 {s[f<200].sum()/s.sum():.2f} 200-2k {s[(f>=200)&(f<2000)].sum()/s.sum():.2f} >2k {s[f>=2000].sum()/s.sum():.2f}  0/100/300/800ms {e(0):.0f}/{e(.1):.0f}/{e(.3):.0f}/{e(.8):.0f} dB')
def foley(n): return rd(f'{OUT}/Foley/{n}.ogg')
# ---------------------------------------------------------------- the player's guns
#        crack takes (file, shot)                                              low source            f0  f1 decay lowG  bodyDur action
G=dict(
 Pistol=([('1911/A_42P.wav',0),('1911/A_42P.wav',1),('1911/A_42P.wav',0),('1911/A_42P.wav',1),('Bersa/F_47P.wav',0),('Bersa/F_47P.wav',1)],'Nova/O_21P.wav',165,68,.036,.72,.42,'slide_1'),
 Rifle=([('1917/B_24P.wav',0),('1917/B_24P.wav',1),('Tikka/W_29P.wav',0),('Tikka/W_29P.wav',1)],'Tikka/W_29P.wav',150,52,.055,.62,.60,None),
 Shotgun=([('Nova/O_21P.wav',0),('Nova/O_21P.wav',1),('CD/H_21P.wav',0),('CD/H_21P.wav',1)],'CD/H_16P.wav',140,48,.060,.66,.60,None))
MID=dict(Pistol=[('1911/A_34P.wav',0),('1911/A_34P.wav',1),('Smith & Wesson 642/V_22P.wav',0),('Smith & Wesson 642/V_22P.wav',1)],
 Rifle=[('1917/B_16P.wav',0),('1917/B_16P.wav',1),('Tikka/W_24P.wav',0),('Tikka/W_24P.wav',1)],Shotgun=[('Nova/O_17P.wav',0),('Nova/O_17P.wav',1),('CD/H_16P.wav',0),('CD/H_16P.wav',1)])
r=np.random.RandomState(7)
for g,(takes,low,f0,f1,dec,lg,dur,act) in G.items():
    n=int(dur*SR)
    for i,(p,k) in enumerate(takes):
        c=speed(shot(p,k,dur+.1),[1,1,.965,1.03,.93,.95][i])          # the Bersa .380 pitched down to sit with the .45
        c=pad(c,n); m=pad(speed(shot(*MID[g][i%4],dur+.1),.97),n)      # in-front take: the ground right after the crack
        lo=flt(pad(speed(shot(low,i,dur+.2),.9),n),'lowpass',320); lo/=np.abs(lo).max()
        x=.95*flt(c,'highpass',70)+.42*m*env(n,0,.16)[:,None]+lg*(.42*thump(n,f0,f1,dec*r.uniform(.92,1.1),20+i)+.55*lo*env(n,0,.12)[:,None])
        x+= .55*flt(flt(m,'highpass',350),'lowpass',2400)*env(n,0,.07)[:,None]              # presence of the blast
        x=drive(x,1.9)
        if act:
            a=flt(foley(act),'highpass',900); a=a/np.abs(a).max(); x+=pad(delay(a[:int(.12*SR)]*.16,.045+.004*(i%3)),n)
        save(f'Weapons/{g}/shot_{i+1:02d}',fade(x,.12))
    for i,(p,k) in enumerate(MID[g]):
        s=shot(p,k,1.6); s=drive(s+.45*pad(thump(int(.5*SR),f0,f1,dec,40+i),len(s)),1.5); save(f'Weapons/{g}/mid_{i+1:02d}',fade(s,.5),.92,True)
        d=shot(p,k,2.6); t=np.arange(len(d))/SR
        ir=flt(r.randn(int(1.5*SR),2),'lowpass',900)*env(int(1.5*SR),.03,.38)[:,None]; w=fftconvolve(d,ir,axes=0)[:len(d)]; w/=np.abs(w).max()
        d=flt(flt(d,'lowpass',950),'lowpass',1600); d/=np.abs(d).max()
        save(f'Weapons/{g}/dist_{i+1:02d}',fade(np.tanh(1.6*(.8*d+.75*w)),.8),.8,True)
# ---------------------------------------------------------------- what the place answers
for i,(p,k,kk) in enumerate([('1911/A_34P.wav',0,1.0),('1911/A_34P.wav',1,1.0),('Tikka/W_24P.wav',0,.92),('CD/H_16P.wav',0,.9)]):
    n=int(2.6*SR); s=pad(speed(shot(p,k,2.8),kk),n); t=np.arange(n)/SR
    ir=np.zeros((int(1.9*SR),2)); nz=r.randn(len(ir),2); ir+=flt(nz,'lowpass',1500)*env(len(ir),.05,.42)[:,None]*.9
    for dl,a in ((.21,.9),(.37,.6),(.58,.42),(.86,.25)):                # tree line and hills answering, slightly off centre
        j=int((dl+r.uniform(-.02,.02))*SR); w=int(.05*SR); pan=r.uniform(.35,.65); ir[j:j+w]+=flt(r.randn(w,2),'lowpass',1100)*env(w,.004,.018)[:,None]*a*5*np.array([pan,1-pan])*2
    w=fftconvolve(s[:int(.09*SR)],ir,axes=0)[:n]; w=pad(w,n); w/=np.abs(w).max()
    s=s*np.clip((t-.012)/.05,0,1)[:,None]                               # its own natural decay without a second crack
    x=.6*s/np.abs(s).max()+.62*w; save(f'Weapons/Tails/out_{i+1:02d}',fade(flt(x,'highpass',55),1.0),.62)
for i,(p,k) in enumerate([('1911/A_42P.wav',0),('1911/A_42P.wav',1),('Bersa/F_47P.wav',0)]):
    n=int(.95*SR); ir=np.zeros((int(.8*SR),2)); nz=flt(flt(r.randn(len(ir),2),'lowpass',4200),'highpass',110); ir+=nz*env(len(ir),.004,.105)[:,None]*.5
    for dl in (.0062,.0091,.0137,.0181,.0236,.0312,.0405): ir[int(dl*SR*r.uniform(.94,1.06)),:]+=r.uniform(.5,1,2)*np.exp(-dl/.03)*14*r.choice([-1,1])
    x=pad(fftconvolve(shot(p,k,.12),ir,axes=0),n); save(f'Weapons/Tails/in_{i+1:02d}',fade(drive(x/np.abs(x).max(),1.6),.3),.7)
# ---------------------------------------------------------------- bullets passing by
for i in range(5):
    n=int(.34*SR); t=np.arange(n)/SR; q=np.random.RandomState(60+i); t0=.055+.012*q.rand()
    snap=np.zeros(n); j=int(t0*SR); m=int(.0009*SR); snap[j:j+m]=np.linspace(1,-1,m)                    # N-wave of a supersonic round
    h=flt(q.randn(n,1),'highpass',1800)[:,0]*np.exp(-np.abs(t-t0)/.0016)
    fw=np.where(t<t0,5200,2300+2900*np.exp(-(t-t0)/.03)); ph=2*np.pi*np.cumsum(fw)/SR; nz=flt(q.randn(n,1),'lowpass',420)[:,0]; nz/=np.abs(nz).max()
    wh=np.sin(ph+2.5*nz)*np.where(t<t0,np.exp((t-t0)/.014),np.exp(-(t-t0)/(.045+.02*q.rand())))
    air=flt(flt(q.randn(n,1),'highpass',900),'lowpass',5200)[:,0]; air/=np.abs(air).max(); air*=np.where(t<t0,np.exp((t-t0)/.02),np.exp(-(t-t0)/.05))
    x=(.9*snap+.55*h/np.abs(h).max()+.16*wh+.55*air)[:,None]; save(f'Weapons/Whiz/whiz_{i+1:02d}',fade(np.repeat(x,2,1),.08),.8,True)
# ---------------------------------------------------------------- a gun hitting the ground
for i,(a,b) in enumerate((('mag_in_1','mag_out_1'),('mag_in_2','slide_2'),('mag_in_3','mag_out_1'))):
    n=int(.55*SR); x=np.zeros((n,2))
    for dl,s,g in ((0,a,1),(.085+.02*i,b,.5),(.15+.03*i,a,.24)):
        q=foley(s); q=speed(q/np.abs(q).max(),.78+.05*i)[:int(.2*SR)]; q=fade(q,.06) if len(q)>int(.06*SR) else q; x+=g*pad(delay(flt(q,'lowpass',5200),dl),n)
        x+=g*.8*pad(delay(thump(int(.12*SR),170,85,.022,70+i),dl),n)
    save(f'Foley/gun_drop_{i+1}',fade(drive(x,1.4),.1),.8,True)
print('\n'.join(rep))
