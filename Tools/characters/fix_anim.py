"""Retarget calibration of the CMU mocap clips (TLCA) for the MakeHuman game skeleton.

The original conversion carried constant rest-pose offsets of the source skeleton into the upper spine,
neck, head and clavicles (chest ~16 deg backwards, head ~35 deg down, shoulders dropped ~30 deg in every
clip) and never pinned the feet (walk/run floated 6-18 cm). This tool, run once on the source clips:
  * removes those offsets per clip so the mean posture reaches natural targets (chest/head pitch),
    keeping every frame's motion relative to that mean;
  * raises the clavicles back toward rest while keeping the arms' world orientation frame by frame
    (so hand positions, aiming and gestures are unchanged);
  * pins the lowest ankle to its rest height every frame (root height), for the standing/locomotion clips;
  * gives the fingers (absent from the CMU data) a relaxed natural flexion, axis taken from each finger's rest direction.
usage: python3 fix_anim.py <src_dir> <dst_dir> <skeleton.bytes>
"""
import sys, struct, numpy as np
sys.path.insert(0, __import__('os').path.dirname(__file__))
import mhbase as M

def qm(a, b):
    x1, y1, z1, w1 = a; x2, y2, z2, w2 = b
    return np.array([w1*x2+x1*w2+y1*z2-z1*y2, w1*y2-x1*z2+y1*w2+z1*x2, w1*z2+x1*y2-y1*x2+z1*w2, w1*w2-x1*x2-y1*y2-z1*z2])
def qv(q, v):
    u = q[:3]; w = q[3]; return 2*np.dot(u, v)*u + (w*w - np.dot(u, u))*v + 2*w*np.cross(u, v)
def qinv(q): return np.array([-q[0], -q[1], -q[2], q[3]])
def qx(deg): a = np.radians(deg) / 2; return np.array([np.sin(a), 0, 0, np.cos(a)])
def qavg(Q):
    Q = Q.copy(); Q[Q[:, 3] < 0] *= -1
    w, v = np.linalg.eigh(Q.T @ Q); q = v[:, -1]; return q if q[3] > 0 else -q
def slerpI(q, t):
    q = q if q[3] >= 0 else -q
    a = np.arccos(min(1, q[3]))
    if a < 1e-6: return np.array([0, 0, 0, 1.])
    ax = q[:3] / np.sin(a); return np.concatenate([ax*np.sin(a*t), [np.cos(a*t)]])

def read(path):
    b = open(path, 'rb').read(); assert b[:4] == b'TLCA'
    ver, nb, nf, fps, fl, sp = struct.unpack('<iiifif', b[4:28]); o = 28
    root = np.zeros((nf, 3)); rot = np.zeros((nf, nb, 4))
    for f in range(nf):
        root[f] = struct.unpack('<3f', b[o:o+12]); o += 12
        rot[f] = np.frombuffer(b[o:o+8*nb], dtype='<i2').reshape(nb, 4) / 32767.; o += 8*nb
    return dict(ver=ver, nb=nb, nf=nf, fps=fps, fl=fl, sp=sp, root=root, rot=rot)

def write(path, c):
    out = bytearray(b'TLCA') + struct.pack('<iiifif', c['ver'], c['nb'], c['nf'], c['fps'], c['fl'], c['sp'])
    for f in range(c['nf']):
        out += struct.pack('<3f', *c['root'][f])
        q = c['rot'][f] / np.linalg.norm(c['rot'][f], axis=1, keepdims=True)
        out += np.clip(np.round(q * 32767), -32767, 32767).astype('<i2').tobytes()
    open(path, 'wb').write(bytes(out))

class Skel:
    def __init__(self, path):
        ch = M.read_tlcc(path)
        self.names = [b[0] for b in ch['bones']]; self.par = [b[1] for b in ch['bones']]
        self.heads = np.array([b[2] for b in ch['bones']]); self.I = {n: i for i, n in enumerate(self.names)}
    def fk(self, rot):
        n = len(self.names); G = [None]*n; P = np.zeros((n, 3))
        for i in range(n):
            q = rot[i] / np.linalg.norm(rot[i]) if i < len(rot) else np.array([0, 0, 0, 1.])
            p = self.par[i]
            if p < 0: G[i] = q; P[i] = self.heads[i]
            else: G[i] = qm(G[p], q); P[i] = P[p] + qv(G[p], self.heads[i] - self.heads[p])
        return P, G

def axis_angle(ax, deg):
    ax = ax / np.linalg.norm(ax); a = np.radians(deg) / 2; return np.concatenate([ax * np.sin(a), [np.cos(a)]])

def finger_flex(S):
    """bone index -> relaxed flexion (local), palms down in the rest T-pose"""
    out = {}
    for s in 'LR':
        for k in range(1, 6):
            for j in range(1, 4):
                n = 'finger%d-%d.%s' % (k, j, s)
                if n not in S.I: continue
                i = S.I[n]; nxt = S.I.get('finger%d-%d.%s' % (k, j + 1, s))
                d = (S.heads[nxt] - S.heads[i]) if nxt is not None else (S.heads[i] - S.heads[S.par[i]])
                ax = np.cross(d / np.linalg.norm(d), np.array([0, -1.0, 0]))
                deg = (8, 10, 8)[j - 1] if k == 1 else ((16, 26, 14)[j - 1] + (k - 2) * 4)
                out[i] = axis_angle(ax, deg)
    return out

def pitch_stats(S, c):
    hp, cp = [], []
    for f in range(0, c['nf'], max(1, c['nf'] // 40)):
        P, G = S.fk(c['rot'][f])
        fw = qv(G[S.I['head']], np.array([0, 0, 1.])); hp.append(np.degrees(np.arcsin(-fw[1])))
        up = qv(G[S.I['spine01']], np.array([0, 1, 0.])); cp.append(np.degrees(np.arctan2(up[2], up[1])))
    return np.mean(cp), np.mean(hp)

# target mean (chest pitch forward, head pitch down) per clip; None = only the systematic offset
TARGETS = {'idle': (2, 4), 'idle2': (2, 4), 'talk': (2, 3), 'talk2': (2, 3), 'walk': (3, 2), 'walkslow': (3, 3),
           'run': (8, 5), 'run2': (8, 5), 'scared': (2, 2), 'aim': (0, 6)}
SYSTEMATIC = (17.0, -30.0)
PIN = {'idle', 'idle2', 'talk', 'talk2', 'walk', 'walkslow', 'run', 'run2', 'scared', 'aim', 'look', 'prowl'}
STAND = ['idle', 'idle2', 'talk', 'talk2', 'walk', 'walkslow']

def fix(S, c, name, clav_means, clav=0.25):
    oc, oh = pitch_stats(S, c)
    if name in TARGETS:
        tc, th = TARGETS[name]; chest = np.clip(tc - oc, 0, 30); head = np.clip(th - oh - chest, -50, 10)
    else: chest, head = SYSTEMATIC
    r = c['rot'].copy(); root = c['root'].copy(); hip = S.heads[0][1]; ankle0 = S.heads[S.I['foot.L']][1]
    for f in range(c['nf']):
        P0, G0 = S.fk(c['rot'][f])
        for n in ('spine02', 'spine01'): r[f, S.I[n]] = qm(r[f, S.I[n]], qx(chest / 2))
        for n, w in (('neck01', 0.25), ('neck02', 0.15), ('neck03', 0.15), ('head', 0.45)): r[f, S.I[n]] = qm(r[f, S.I[n]], qx(head * w))
        for s in 'LR':
            j = S.I['clavicle.' + s]; r[f, j] = qm(r[f, j], slerpI(qinv(clav_means[j]), clav))
        for i, q in FLEX.items(): r[f, i] = qm(r[f, i], q)
        P1, G1 = S.fk(r[f])
        for s in 'LR':      # arms keep their world orientation
            j = S.I['shoulder01.' + s]; r[f, j] = qm(qinv(G1[S.par[j]]), G0[j])
        if name in PIN:
            low = min(P1[S.I['foot.L']][1], P1[S.I['foot.R']][1])
            root[f, 1] = (ankle0 - low) / hip
    if name in PIN:   # light smoothing of the pinned height (keeps contact, removes jitter)
        k = np.array([0.25, 0.5, 0.25]); y = root[:, 1]
        yy = np.convolve(np.concatenate([y[:1], y, y[-1:]]), k, 'valid') if c['fl'] & 1 == 0 else np.convolve(np.concatenate([y[-1:], y, y[:1]]), k, 'valid')
        root[:, 1] = yy
    d = dict(c); d['rot'] = r; d['root'] = root
    nc, nh = pitch_stats(S, d)
    print('%-9s chest %5.1f -> %5.1f  head %5.1f -> %5.1f  (offsets %.0f / %.0f)' % (name, oc, nc, oh, nh, chest, head))
    return d

if __name__ == '__main__':
    import os, glob
    src, dst, skel = sys.argv[1:4]
    S = Skel(skel)
    FLEX = finger_flex(S)
    cl = {os.path.basename(p)[:-6]: read(p) for p in glob.glob(os.path.join(src, '*.bytes'))}
    nb = cl['idle']['nb']
    clav_means = {j: qavg(np.concatenate([cl[n]['rot'][:, j] for n in STAND])) for j in (S.I['clavicle.L'], S.I['clavicle.R'])}
    for name, c in sorted(cl.items()):
        write(os.path.join(dst, name + '.bytes'), fix(S, c, name, clav_means))
