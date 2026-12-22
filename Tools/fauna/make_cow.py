"""The cow of the county's pastures: "Cow" by Realtime Ranchers / OpenGameArt (CC0) had no skeleton. This makes one (weights by distance to
the bones, smoothed over the surface) and its clips: idle (chewing, tail swishing), walk, graze, alert, run and die.

  python3 make_cow.py <cow dir> <Assets/TheLastCounty/Resources/Fauna>        (numpy, pillow, scipy)
"""
import sys, os, struct, numpy as np
from PIL import Image
from scipy.ndimage import distance_transform_edt
SRC, OUT = sys.argv[1], sys.argv[2]; H = 1.48
V, T, corners, cur, mats = [], [], [], '', []
for l in open(os.path.join(SRC, 'cowTM08New00RTime02.obj')):
    p = l.split()
    if not p: continue
    if p[0] == 'v': V.append([float(x) for x in p[1:4]])
    elif p[0] == 'vt': T.append([float(x) for x in p[1:3]])
    elif p[0] == 'usemtl': cur = p[1]
    elif p[0] == 'f':
        c = [tuple(int(k or 0) for k in (q + '//').split('/')[:2]) for q in p[1:]]
        for i in range(1, len(c) - 1): corners.append((c[0], c[i], c[i + 1])); mats.append(cur)
V = np.array(V); T = np.array(T); eyev = V[:112].copy()
# model: y up, facing -z. Game: facing +z (turn about y), feet on the ground
V = V * [-1, 1, -1]; y0 = V[:, 1].min(); S = H / (2.72 - y0); V[:, 1] -= y0; V *= S
L = lambda x, y, z: np.array([x, y - y0, -z]) * S
B = [('Raiz', -1, L(0, 1.4, 3.0)), ('Lombo', 0, L(0, 1.5, 1.4)), ('Peito', 1, L(0, 1.3, -.6)), ('Pescoco', 2, L(0, 1.35, -2.05)), ('Pescoco2', 3, L(0, 1.65, -2.8)), ('Cabeca', 4, L(0, 1.95, -3.35)), ('Queixo', 5, L(0, 1.15, -3.45)),
     ('Rabo', 0, L(0, 2.1, 4.55)), ('Rabo2', 7, L(0, 1.1, 4.8)), ('Rabo3', 8, L(0, 0.1, 4.8))]; TIP = {5: L(0, .8, -4.7), 6: L(0, .75, -4.55), 9: L(0, -1.2, 4.7)}
for sd, n in ((1, 'E'), (-1, 'D')):
    k = len(B); B += [('Ombro' + n, 2, L(-sd * .95, .35, -1.6)), ('Antebraco' + n, k, L(-sd * 1.0, -.75, -1.0)), ('Canela' + n, k + 1, L(-sd * 1.02, -1.95, -1.08)), ('Casco' + n, k + 2, L(-sd * 1.05, -2.72, -1.18)),
                          ('Coxa' + n, 0, L(-sd * .85, .9, 3.5)), ('Perna' + n, k + 4, L(-sd * .85, -.45, 3.0)), ('Jarrete' + n, k + 5, L(-sd * .6, -1.45, 4.2)), ('CascoT' + n, k + 6, L(-sd * .62, -2.68, 3.95))]
    TIP[k + 3] = L(-sd * 1.1, -3.19, -1.6); TIP[k + 7] = L(-sd * .64, -3.19, 3.5)
NB = len(B); HP = np.array([b[2] for b in B]); PAR = [b[1] for b in B]; ID = {b[0]: i for i, b in enumerate(B)}
END = np.array([TIP.get(i, next((HP[j] for j in range(NB) if PAR[j] == i), HP[i])) for i in range(NB)]); END[0] = HP[7]; END[2] = HP[3]
RAD = {0: 1.35, 1: 1.55, 2: 1.45, 3: 1.05, 4: .95, 5: .8, 6: .3, 7: .3, 8: .3, 9: .3}
def seg(P, a, b): d = b - a; t = np.clip(((P - a) @ d) / max(d @ d, 1e-9), 0, 1); return np.linalg.norm(P - a - t[:, None] * d, axis=1)
o = V / S; yy = o[:, 1] + y0; zz = -o[:, 2]; w = np.zeros((len(V), NB))
for i in range(NB):
    r = RAD.get(i, .62 if B[i][0][:5] in ('Ombro', 'Coxa' + B[i][0][-1]) else .34); d = seg(V, HP[i], END[i]) / S / r; w[:, i] = 1 / (d ** 4 + .02)
    if i >= 10: w[:, i] *= np.sign(HP[i][0]) * V[:, 0] > .1 * S
    if B[i][0].startswith('Ombro') or B[i][0].startswith('Coxa'): w[:, i] *= np.clip((1.15 - yy) / 1.3, 0, 1) ** 1.5 * np.clip((np.abs(o[:, 0]) - .3) / .5, 0, 1)
    elif i >= 10: w[:, i] *= np.clip((-.35 - yy) / .4, 0, 1)
    if 7 <= i <= 9: w[:, i] *= (np.abs(o[:, 0]) < .33) & (zz > 4.42)
legs = np.clip((-1.0 - yy) / .3, 0, 1); w[:, :7] *= (1 - legs)[:, None]
face = np.clip((-zz - 3.0) / .5, 0, 1); w[:, 5:7] *= face[:, None]; w[:, 0:3] *= np.clip((3.0 + zz) / .8, 0, 1)[:, None]; jaw = (yy < .95) & (zz < -3.3) & (yy < .95 - .1 * (zz + 3.3) * 0); w[:, 6] *= jaw
tail = (np.abs(o[:, 0]) < .3) & (zz > 4.6) & (yy < 1.6); w[tail, :7] *= .02
w[:112] = 0; w[:112, 5] = 1; w /= np.maximum(w.sum(1, keepdims=True), 1e-9)
# smooth over the (welded) surface
q, inv = np.unique(V.round(4), axis=0, return_inverse=True); inv = inv.ravel(); Wq = np.zeros((len(q), NB)); np.add.at(Wq, inv, w); Wq /= Wq.sum(1, keepdims=True); E = np.array([[inv[a[0] - 1] for a in t] for t in corners]); e = np.concatenate([E[:, [0, 1]], E[:, [1, 2]], E[:, [2, 0]]]); e = np.concatenate([e, e[:, ::-1]])
for _ in range(5):
    s = np.zeros_like(Wq); np.add.at(s, e[:, 0], Wq[e[:, 1]]); c = np.bincount(e[:, 0], minlength=len(q))[:, None]; Wq = Wq * .4 + .6 * np.where(c > 0, s / np.maximum(c, 1), Wq)
w = Wq[inv]; w[:112] = 0; w[:112, 5] = 1
FN = np.cross(q[E[:, 1]] - q[E[:, 0]], q[E[:, 2]] - q[E[:, 0]]); NQ = np.zeros_like(q); [np.add.at(NQ, E[:, k], FN) for k in range(3)]; NQ /= np.maximum(np.linalg.norm(NQ, axis=1, keepdims=True), 1e-9)
# ---- vertices per (position, uv)
key, vp, vu, sub = {}, [], [], {'corpo': [], 'olho': []}
for t, m in zip(corners, mats):
    ids = []
    for a, b in t:
        k = (a - 1, b - 1)
        if k not in key: key[k] = len(vp); vp.append(a - 1); vu.append(T[b - 1])
        ids.append(key[k])
    sub['olho' if 'Eye' in m else 'corpo'] += [ids[0], ids[2], ids[1]]
vp = np.array(vp); vu = np.array(vu); w = w[vp]; top = np.argsort(-w, 1)[:, :4]; tw = np.take_along_axis(w, top, 1); tw /= tw.sum(1, keepdims=True); P = V[vp]; N = NQ[inv[vp]]
chk = np.array(sub['corpo']).reshape(-1, 3); g = np.cross(P[chk[:, 2]] - P[chk[:, 0]], P[chk[:, 1]] - P[chk[:, 0]]); flip = (g * N[chk[:, 0]]).sum() < 0; print('verts', len(P), 'tris', len(corners), 'flip', flip)
# ---- poses
def Rm(ax, deg): a = np.radians(deg); c, s = np.cos(a), np.sin(a); return {'x': np.array([[1, 0, 0], [0, c, -s], [0, s, c]]), 'y': np.array([[c, 0, s], [0, 1, 0], [-s, 0, c]]), 'z': np.array([[c, -s, 0], [s, c, 0], [0, 0, 1]])}[ax]
def pose(rots, shift={}, root=np.zeros(3)):
    M = [None] * NB; O = np.zeros((NB, 3))
    for i in range(NB):
        R = np.eye(3)
        for ax, d in rots.get(B[i][0], []): R = R @ Rm(ax, d)
        j = PAR[i]
        if j < 0: M[i] = R; O[i] = HP[i] + root
        else: M[i] = M[j] @ R; O[i] = O[j] + M[j] @ (HP[i] - HP[j] + shift.get(B[i][0], np.zeros(3)))
    return np.array(M), O
def skin(M, O): r = np.zeros_like(P); [np.add(r, tw[:, k:k + 1] * (np.einsum('nij,nj->ni', M[top[:, k]], P - HP[top[:, k]]) + O[top[:, k]]), out=r) for k in range(4)]; return r
hoof = np.isin(top[:, 0], [i for i in range(NB) if B[i][0].startswith('Casco')])
def ground(M, O): d = skin(M, O)[hoof][:, 1].min(); O = O.copy(); O[:, 1] -= d; return M, O
X = 'x'
def leg(r, front, n, sw, lift):
    # x+ turns the nose of +z down: a leg swings forward with a negative angle
    if front: r['Ombro' + n] = [(X, -sw * .55)]; r['Antebraco' + n] = [(X, -sw * .5 - lift * 28)]; r['Canela' + n] = [(X, lift * 62)]; r['Casco' + n] = [(X, sw * .7 + lift * 38)]
    else: r['Coxa' + n] = [(X, -sw * .75 - lift * 12)]; r['Perna' + n] = [(X, -sw * .1 + lift * 26)]; r['Jarrete' + n] = [(X, -sw * .1 - lift * 34)]; r['CascoT' + n] = [(X, sw * .7 + lift * 55)]
def gait(p, duty, amp):
    p %= 1
    if p < duty: return amp - 2 * amp * p / duty, 0
    u = (p - duty) / (1 - duty); return -amp + 2 * amp * u * u * (3 - 2 * u), np.sin(np.pi * u)
def tailr(r, t, a=10, f=1): r['Rabo'] = [('z', a * .5 * np.sin(t * f)), (X, 0)]; r['Rabo2'] = [('z', a * np.sin(t * f - .7))]; r['Rabo3'] = [('z', a * 1.5 * np.sin(t * f - 1.4))]
clips = []; fps = 24.; s3 = lambda x: x * x * (3 - 2 * x)
def add(n, sec, fn, loop=1, plant=True):
    k = int(round(sec * fps)); fr = []
    for i in range(k): M, O = fn(i / (k if loop else k - 1)); fr.append(ground(M, O) if plant else (M, O))
    clips.append((n, fr, loop))
pi2 = 2 * np.pi
def idle(t):
    r = {}; a = pi2 * t; look = 16 * np.sin(a) + 8 * np.sin(2 * a + 1); r['Pescoco'] = [('y', look * .4), (X, 2 * np.sin(a))]; r['Pescoco2'] = [('y', look * .3)]; r['Cabeca'] = [('y', look * .4), (X, 3 * np.sin(3 * a))]
    r['Queixo'] = [(X, 3.5 + 3.5 * np.sin(a * 9)), ('y', 4 * np.cos(a * 9))]; r['Lombo'] = [(X, .5 * np.sin(a * 3))]; tailr(r, a, 13, 4); return pose(r)
def walk(t):
    r = {}; a = pi2 * t
    for n, f, h in (('E', .25, 0.), ('D', .75, .5)): leg(r, True, n, *gait(t + f, .64, 17)); leg(r, False, n, *gait(t + h, .64, 17))
    r['Pescoco'] = [(X, 9 + 3 * np.sin(2 * a))]; r['Cabeca'] = [(X, -3 * np.sin(2 * a))]; r['Lombo'] = [('y', 1.5 * np.sin(a)), ('z', 1.2 * np.sin(a))]; tailr(r, a, 9, 1); return pose(r)
def run(t):
    r = {}; a = pi2 * t
    for n, f, h in (('E', .5, 0.), ('D', .62, .12)): leg(r, True, n, *gait(t + f, .42, 27)); leg(r, False, n, *gait(t + h, .42, 27))
    r['Raiz'] = [(X, 4 * np.sin(a))]; r['Pescoco'] = [(X, 4 - 6 * np.sin(a))]; r['Cabeca'] = [(X, -6)]; tailr(r, a, 14, 1); r['Rabo'] = [(X, -35)]; M, O = pose(r); return M, O
def graze(t):
    r = {}; a = pi2 * t; g = 5 * np.sin(a); r['Peito'] = [(X, 7)]; r['Pescoco'] = [(X, 46 + 1.5 * np.sin(2 * a)), ('y', g)]; r['Pescoco2'] = [(X, 24), ('y', g)]; r['Cabeca'] = [(X, -27 + 5 * np.sin(6 * a)), ('y', g)]; r['Queixo'] = [(X, 4 + 4 * np.sin(12 * a))]
    leg(r, True, 'E', 11, 0); leg(r, True, 'D', -9, 0); leg(r, False, 'D', 6, 0); tailr(r, a, 14, 3); st = np.array([0, .06, .55]) * S; return pose(r, {'Pescoco2': st, 'Cabeca': st * .9})
def alert(t): r = {}; a = pi2 * t; r['Pescoco'] = [(X, -9), ('y', 7 * np.sin(a))]; r['Pescoco2'] = [(X, -5)]; r['Cabeca'] = [(X, 9), ('y', 7 * np.sin(a))]; tailr(r, a, 4, 2); return pose(r)
def die(t):
    r = {}; u = s3(min(1, t * 1.25))
    for n in 'ED': leg(r, True, n, 14 * u, .3 * u); leg(r, False, n, -10 * u, .25 * u)
    r['Raiz'] = [('z', 84 * u)]; r['Pescoco'] = [(X, 16 * u)]; r['Queixo'] = [(X, 8 * u)]; M, O = pose(r); d = skin(M, O)[:, 1].min(); O[:, 1] -= d; return M, O
add('idle', 8, idle); add('walk', 1.5, walk); add('graze', 6, graze); add('alert', 4, alert); add('run', .62, run); add('die', 1.3, die, 0, False)
def quat(m):
    t = np.trace(m)
    if t > 0: s = np.sqrt(t + 1) * 2; q = [(m[2, 1] - m[1, 2]) / s, (m[0, 2] - m[2, 0]) / s, (m[1, 0] - m[0, 1]) / s, s / 4]
    else:
        i = int(np.argmax(np.diag(m))); j = (i + 1) % 3; k = (i + 2) % 3; s = np.sqrt(max(1e-9, 1 + m[i, i] - m[j, j] - m[k, k])) * 2; q = [0] * 4; q[i] = s / 4; q[j] = (m[j, i] + m[i, j]) / s; q[k] = (m[k, i] + m[i, k]) / s; q[3] = (m[k, j] - m[j, k]) / s
    return q
# the mesh above is right-handed data in a left-handed game: mirror x (points, normals; rotations flip y and z)
mx = np.array([-1, 1, 1])
with open(os.path.join(OUT, 'cow.bytes'), 'wb') as f:
    I = lambda v: f.write(struct.pack('<i', v)); F = lambda *v: f.write(struct.pack('<%df' % len(v), *v))
    def Sx(t): b = t.encode(); f.write(struct.pack('<B', len(b))); f.write(b)
    I(1); I(NB); I(len(P)); I(2); I(len(clips)); F(H)
    for i in range(NB): Sx(B[i][0]); I(PAR[i]); F(*(HP[i] * mx)); F(0, 0, 0, 1)
    for i in range(len(P)): F(*(P[i] * mx)); F(*(N[i] * mx)); F(*vu[i]); f.write(struct.pack('<4h', *top[i])); F(*tw[i])
    for n, t, sm in (('corpo', 'cow_tex', .25), ('olho', 'cow_eye', .9)): Sx(t); F(1, 1, 1, 1); F(sm); I(len(sub[n])); f.write(struct.pack('<%di' % len(sub[n]), *sub[n]))
    for n, fr, lp in clips:
        Sx(n); F(fps); I(len(fr)); f.write(struct.pack('<B', lp))
        for M, O in fr:
            for i in range(NB): q_ = quat(M[i]); F(*(O[i] * mx), q_[0], -q_[1], -q_[2], q_[3])
# the coat: colour bled into the transparent parts, 1024 px
im = np.asarray(Image.open(os.path.join(SRC, 'colorOpacityCow.png')).convert('RGBA')); a = im[..., 3] > 128; ix = distance_transform_edt(~a, return_distances=False, return_indices=True); Image.fromarray(im[..., :3][ix[0], ix[1]]).resize((1024, 1024), Image.LANCZOS).save(os.path.join(OUT, 'cow_tex.png'))
Image.open(os.path.join(SRC, 'colorOpacityCowNorm.png')).convert('RGB').resize((1024, 1024), Image.LANCZOS).save(os.path.join(OUT, 'cow_tex_n.png')); Image.open(os.path.join(SRC, 'cowEye.png')).convert('RGB').resize((128, 128), Image.LANCZOS).save(os.path.join(OUT, 'cow_eye.png'))
print('cow', [(n, len(f)) for n, f, _ in clips])
