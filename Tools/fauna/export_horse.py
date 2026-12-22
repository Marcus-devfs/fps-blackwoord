"""Canela: converts "Bay Horse" by vinish.dev (https://vinish.dev/free-3d-models/, CC BY 4.0) to the game's fauna format.

  python3 export_horse.py <bay-horse.glb> <Assets/TheLastCounty/Resources/Fauna>      (numpy, scipy, pillow, fast_simplification, xatlas)

Changes to the original: the coat is decimated (46.7k -> ~15k triangles) and its vertex colours, fur texture and fur normals are
baked into one 2048 px texture set; every lock of mane and tail is thinned; the clips are resampled in model space.
Writes horse2.bytes + horse2_*.png and prints the ground speed each gait was made for (HorseMotion.cs uses them).
"""
import sys, json, struct, io, numpy as np, fast_simplification, xatlas
from PIL import Image, ImageFilter
from scipy.spatial import cKDTree
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
SRC, OUT = sys.argv[1], sys.argv[2]
b = open(SRC, 'rb').read(); n = struct.unpack_from('<I', b, 12)[0]; J = json.loads(b[20:20 + n]); B = b[28 + n:]
T = {5126: '<f4', 5123: '<u2', 5121: 'u1', 5125: '<u4'}; W = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4, 'MAT4': 16}
def A(i):
    a = J['accessors'][i]; v = J['bufferViews'][a['bufferView']]; o = v.get('byteOffset', 0) + a.get('byteOffset', 0); t = np.dtype(T[a['componentType']]); w = W[a['type']]; s = v.get('byteStride')
    if s and s != t.itemsize * w: return np.stack([np.frombuffer(B, t, w, o + k * s) for k in range(a['count'])])
    return np.frombuffer(B, t, a['count'] * w, o).reshape(-1, w)
def tex(ti):
    v = J['bufferViews'][J['images'][J['textures'][ti]['source']]['bufferView']]; o = v.get('byteOffset', 0); return np.asarray(Image.open(io.BytesIO(B[o:o + v['byteLength']])).convert('RGB'), np.float32) / 255
lin = lambda c: np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4); srgb = lambda c: np.where(c <= 0.0031308, c * 12.92, 1.055 * np.maximum(c, 1e-9) ** (1 / 2.4) - 0.055)
def unit(v): return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-9)
def samp(t, uv):
    h, w = t.shape[:2]; x = (uv[..., 0] % 1) * w - 0.5; y = (uv[..., 1] % 1) * h - 0.5; x0 = np.floor(x).astype(int); y0 = np.floor(y).astype(int); fx = (x - x0)[..., None]; fy = (y - y0)[..., None]
    g = lambda a, c: t[c % h, a % w]; return (g(x0, y0) * (1 - fx) + g(x0 + 1, y0) * fx) * (1 - fy) + (g(x0, y0 + 1) * (1 - fx) + g(x0 + 1, y0 + 1) * fx) * fy
prims = []
for p in J['meshes'][0]['primitives']:
    a = p['attributes']; d = dict(P=A(a['POSITION']).astype(float), N=unit(A(a['NORMAL']).astype(float)), I=A(p['indices']).reshape(-1, 3).astype(np.int64), JN=A(a['JOINTS_0']).astype(int), W=A(a['WEIGHTS_0']).astype(float), m=p['material'])
    if d['W'].max() > 1.5: d['W'] /= 255 if d['W'].max() < 256 else 65535
    d['UV'] = A(a['TEXCOORD_0']).astype(float) if 'TEXCOORD_0' in a else np.zeros((len(d['P']), 2))
    if 'COLOR_0' in a: c = A(a['COLOR_0']).astype(float); d['C'] = c[:, :3] / (1 if c.max() <= 1.01 else 255 if c.max() < 256 else 65535)
    prims.append(d)
SK = J['skins'][0]; JT = SK['joints']; NB = len(JT)
def dense(d): w = np.zeros((len(d['P']), NB)); [np.add.at(w, (np.arange(len(w)), d['JN'][:, k]), d['W'][:, k]) for k in range(4)]; return w

def closest(d, Q, k=10):
    """Closest surface point of mesh d for the points Q: triangle index and barycentrics."""
    P, I = d['P'], d['I']; tri = P[I]; kd = cKDTree(tri.mean(1)); bt = np.zeros(len(Q), int); bb = np.zeros((len(Q), 3)); bd = np.full(len(Q), 1e9)
    for c0 in range(0, len(Q), 200000):
        q = Q[c0:c0 + 200000]; _, cand = kd.query(q, k=k, workers=-1)
        for j in range(k):
            t = tri[cand[:, j]]; a, e0, e1 = t[:, 0], t[:, 1] - t[:, 0], t[:, 2] - t[:, 0]; v = q - a; d00 = (e0 * e0).sum(1); d01 = (e0 * e1).sum(1); d11 = (e1 * e1).sum(1); d20 = (v * e0).sum(1); d21 = (v * e1).sum(1); den = np.maximum(d00 * d11 - d01 * d01, 1e-14)
            y = (d11 * d20 - d01 * d21) / den; z = (d00 * d21 - d01 * d20) / den; w = np.clip(np.stack([1 - y - z, y, z], 1), 0, 1); w /= w.sum(1, keepdims=True); dd = np.linalg.norm((t * w[:, :, None]).sum(1) - q, axis=1); s = slice(c0, c0 + len(q)); m = dd < bd[s]
            bt[s] = np.where(m, cand[:, j], bt[s]); bb[s] = np.where(m[:, None], w, bb[s]); bd[s] = np.where(m, dd, bd[s])
    return bt, bb
def lerp(d, arr, bt, bb): return (arr[d['I'][bt]] * bb[:, :, None]).sum(1)

# ---- coat: decimate, unwrap, bake
def weld(P, I): q, inv = np.unique(P.round(5), axis=0, return_inverse=True); F = inv.ravel()[I]; F = F[(F[:, 0] != F[:, 1]) & (F[:, 1] != F[:, 2]) & (F[:, 0] != F[:, 2])]; return q, F
coat = prims[0]; q, F = weld(coat['P'], coat['I'])
sp, sf = fast_simplification.simplify(q.astype(np.float32), F.astype(np.int32), target_count=15000, agg=3); sp = sp.astype(float); sf = sf.astype(int)
bt, bb = closest(coat, sp); SN = unit(lerp(coat, coat['N'], bt, bb)); SW = lerp(coat, dense(coat), bt, bb)
at = xatlas.Atlas(); at.add_mesh(sp.astype(np.float32), sf.astype(np.uint32), SN.astype(np.float32)); po = xatlas.PackOptions(); po.resolution = 2048; po.padding = 6; po.bilinear = True; at.generate(pack_options=po); vm, sf, uv = at[0]; sf = sf.astype(int); sp, SN, SW = sp[vm], SN[vm], SW[vm]
R = 2048; print('coat', len(sp), 'verts', len(sf), 'tris; charts', at.chart_count, 'atlas', at.width, at.height)
pid = np.full((R, R), -1); bar = np.zeros((R, R, 3))
for f, t in enumerate(sf):
    u = uv[t] * R; x0, y0 = np.floor(u.min(0) - 1).astype(int); x1, y1 = np.ceil(u.max(0) + 1).astype(int); gx, gy = np.meshgrid(np.arange(max(x0, 0), min(x1, R)) + .5, np.arange(max(y0, 0), min(y1, R)) + .5)
    den = (u[1, 1] - u[2, 1]) * (u[0, 0] - u[2, 0]) + (u[2, 0] - u[1, 0]) * (u[0, 1] - u[2, 1])
    if abs(den) < 1e-9: continue
    a = ((u[1, 1] - u[2, 1]) * (gx - u[2, 0]) + (u[2, 0] - u[1, 0]) * (gy - u[2, 1])) / den; c = ((u[2, 1] - u[0, 1]) * (gx - u[2, 0]) + (u[0, 0] - u[2, 0]) * (gy - u[2, 1])) / den; e = 1 - a - c; m = (a >= -0.02) & (c >= -0.02) & (e >= -0.02)
    iy, ix = gy[m].astype(int), gx[m].astype(int); pid[iy, ix] = f; bar[iy, ix] = np.stack([a[m], c[m], e[m]], 1)
iy, ix = np.nonzero(pid >= 0); w = np.clip(bar[iy, ix], 0, 1); w /= w.sum(1, keepdims=True); t = sf[pid[iy, ix]]
Q = (sp[t] * w[:, :, None]).sum(1); QN = unit((SN[t] * w[:, :, None]).sum(1)); bt, bb = closest(coat, Q, 6)
fur, furn = tex(0), tex(1) * 2 - 1; ouv = lerp(coat, coat['UV'], bt, bb); col = lerp(coat, coat['C'], bt, bb) * lin(samp(fur, ouv)); k = lin(fur).reshape(-1, 3).mean(0); print('fur mean', k)
def tangents(P, N, UV, I):
    e1, e2 = P[I[:, 1]] - P[I[:, 0]], P[I[:, 2]] - P[I[:, 0]]; d1, d2 = UV[I[:, 1]] - UV[I[:, 0]], UV[I[:, 2]] - UV[I[:, 0]]; r = d1[:, 0] * d2[:, 1] - d2[:, 0] * d1[:, 1]; r = np.where(np.abs(r) < 1e-12, 1e-12, r)[:, None]; return (e1 * d2[:, 1:] - e2 * d1[:, 1:]) / r, (e2 * d1[:, :1] - e1 * d2[:, :1]) / r
tg, bg = tangents(coat['P'], coat['N'], coat['UV'], coat['I']); on = unit(lerp(coat, coat['N'], bt, bb)); nt = samp(furn, ouv); TT = unit(tg[bt] - on * (tg[bt] * on).sum(1, keepdims=True)); BB = unit(bg[bt] - on * (bg[bt] * on).sum(1, keepdims=True))
wn = unit(TT * nt[:, :1] * 0.8 - BB * nt[:, 1:2] * 0.8 + on * nt[:, 2:])
VV = uv * [1, -1]; tg, bg = tangents(sp, SN, VV, sf); f = pid[iy, ix]; T2 = unit(tg[f] - QN * (tg[f] * QN).sum(1, keepdims=True)); B2 = np.cross(QN, T2) * np.sign((np.cross(QN, T2) * bg[f]).sum(1, keepdims=True))
nn = np.stack([(wn * T2).sum(1), (wn * B2).sum(1), np.maximum((wn * QN).sum(1), 0.05)], 1); nn = unit(nn)
def dil(img, mask, it=8):
    for _ in range(it):
        s = np.zeros_like(img); c = np.zeros(mask.shape)
        for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)): s += np.roll(img * mask[..., None], (dy, dx), (0, 1)); c += np.roll(mask, (dy, dx), (0, 1))
        nw = (~mask) & (c > 0); img[nw] = s[nw] / c[nw][:, None]; mask = mask | nw
    return img
D = np.zeros((R, R, 3)); D[iy, ix] = srgb(np.clip(col * 1.15, 0, 1)); Nm = np.zeros((R, R, 3)); Nm[iy, ix] = nn * 0.5 + 0.5; mk = pid >= 0; mean = D[mk].mean(0); D = dil(D, mk.copy()); Nm = dil(Nm, mk.copy()); out = D.sum(2) == 0; D[out] = mean; Nm[Nm.sum(2) == 0] = [.5, .5, 1]
save = lambda a, nme, s: Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).resize((s, s), Image.LANCZOS).save(f'{OUT}/{nme}', optimize=True); save(D, 'horse2_coat.png', 2048); save(Nm, 'horse2_coat_n.png', 2048)
hc = prims[1]['C'].mean(0); h = tex(2); hl = lin(h) * hc * 1.9; save(srgb(np.clip(hl, 0, 1)), 'horse2_hair.png', 512); save(tex(3), 'horse2_hair_n.png', 512); save(tex(4), 'horse2_hoof.png', 256); save(tex(8), 'horse2_eye.png', 256)
parts = [dict(P=sp, N=SN, UV=VV + [0, 1], W=SW, I=sf, tex='horse2_coat', col=(1, 1, 1), sm=0.42)]

# ---- mane and tail: every lock on its own
hd = prims[1]; HW = dense(hd); q, inv = np.unique(hd['P'].round(5), axis=0, return_inverse=True); inv = inv.ravel(); F = inv[hd['I']]; nc, lab = connected_components(coo_matrix((np.ones(len(F) * 2), (np.r_[F[:, 0], F[:, 1]], np.r_[F[:, 1], F[:, 2]])), shape=(len(q),) * 2), directed=False)
vl = lab[inv]; tl = lab[F[:, 0]]; hp = dict(P=[], N=[], UV=[], W=[], I=[]); base = 0
for c in range(nc):
    vi = np.nonzero(vl == c)[0]; tri = hd['I'][tl == c]; rm = np.full(len(hd['P']), -1); rm[vi] = np.arange(len(vi)); P = hd['P'][vi]; I = rm[tri]
    s, sfc = fast_simplification.simplify(P.astype(np.float32), I.astype(np.int32), target_count=56, agg=2)
    if len(sfc) < 12: s, sfc = P, I
    _, j = cKDTree(P).query(s); hp['P'].append(np.asarray(s, float)); hp['N'].append(hd['N'][vi][j]); hp['UV'].append(hd['UV'][vi][j]); hp['W'].append(HW[vi][j]); hp['I'].append(np.asarray(sfc, int) + base); base += len(s)
hp = {k: np.concatenate(v) for k, v in hp.items()}; hp['UV'] = hp['UV'] * [1, -1]; print('hair', len(hp['P']), len(hp['I'])); parts.append(dict(hp, tex='horse2_hair', col=(1, 1, 1), sm=0.45))
for i, tx, sm in ((2, 'horse2_hoof', .5), (3, 'horse2_hoof', .5), (4, '', .1), (5, '', .7), (6, '', .3), (7, 'horse2_eye', .95)):
    d = prims[i]; I = d['I']; P, N, UVv, Wt = d['P'], d['N'], d['UV'] * [1, -1], dense(d); c = J['materials'][d['m']]['pbrMetallicRoughness'].get('baseColorFactor', [1, 1, 1])[:3]
    if i in (5, 6): Wt = dense(d)
    parts.append(dict(P=P, N=N, UV=UVv, W=Wt, I=I, tex=tx, col=tuple(srgb(np.array(c))), sm=sm))

# ---- tack (own work): blanket, western saddle, girth, stirrups, bridle and reins laid over the decimated coat, skinned like it
TRI = sp[sf]; E1, E2 = TRI[:, 1] - TRI[:, 0], TRI[:, 2] - TRI[:, 0]
def cast(o, d):
    """Outermost hit of rays from inside the body."""
    o = np.broadcast_to(np.asarray(o, float), d.shape); r = np.zeros(len(d))
    for i in range(len(d)):
        pv = np.cross(d[i], E2); det = (E1 * pv).sum(1); ok = np.abs(det) > 1e-12; inv_ = 1 / np.where(ok, det, 1); tv = o[i] - TRI[:, 0]; u = (tv * pv).sum(1) * inv_; qv = np.cross(tv, E1); v = (d[i] * qv).sum(1) * inv_; t = (E2 * qv).sum(1) * inv_
        m = ok & (u >= -1e-6) & (v >= -1e-6) & (u + v <= 1 + 1e-6) & (t > 0); r[i] = t[m].max() if m.any() else 0
    return r
KD = cKDTree(sp)
def bindw(P): dd, j = KD.query(P, k=6); w = 1 / (dd + 0.02); w /= w.sum(1, keepdims=True); return (SW[j] * w[:, :, None]).sum(1)
def grid(P, uvs, double=True, closed=False):
    """rows x cols x 3 sheet with smooth normals (two-sided copies so it can be seen from below)."""
    r, c = P.shape[:2]; idx = np.arange(r * c).reshape(r, c); I = []
    for i in range(r - 1):
        for j in range(c - 1): a, b_, d, e = idx[i, j], idx[i, j + 1], idx[i + 1, j], idx[i + 1, j + 1]; I += [[a, b_, d], [b_, e, d]]
    I = np.array(I); V = P.reshape(-1, 3); fn = np.cross(V[I[:, 1]] - V[I[:, 0]], V[I[:, 2]] - V[I[:, 0]]); N = np.zeros_like(V); [np.add.at(N, I[:, k], fn) for k in range(3)]; N = unit(N)
    if closed: N = N.reshape(r, c, 3); m_ = unit(N[:, 0] + N[:, -1]); N[:, 0] = N[:, -1] = m_; N = N.reshape(-1, 3)
    return [V, N, uvs.reshape(-1, 2), I]
def orient(g, out):
    f = (np.cross(g[0][g[3][:, 1]] - g[0][g[3][:, 0]], g[0][g[3][:, 2]] - g[0][g[3][:, 0]]) * out(g[0][g[3]].mean(1))).sum()
    if f < 0: g[3] = g[3][:, ::-1]; g[1] = -g[1]
    return g
def tube(pts, r, seg=8, flat=1.0, up=(0, 1, 0), vs=6.0):
    pts = np.asarray(pts, float); t = unit(np.gradient(pts, axis=0)); P = np.zeros((len(pts), seg + 1, 3)); L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(pts, axis=0), axis=1))]
    a = unit(np.cross(t, np.asarray(up, float) + 1e-4)); b_ = np.cross(a, t); th = np.linspace(0, 2 * np.pi, seg + 1); r = np.broadcast_to(r, (len(pts),))
    P[:] = pts[:, None] + (a[:, None] * np.cos(th)[None, :, None] * flat + b_[:, None] * np.sin(th)[None, :, None]) * r[:, None, None]
    U_ = np.stack(np.broadcast_arrays(th[None] / 6.28, L[:, None] * vs), -1); g = grid(P, U_, closed=True); c = np.repeat(pts, seg + 1, 0); f = (g[1] * (g[0] - c)).sum()
    if f < 0: g[1] = -g[1]; g[3] = g[3][:, ::-1]
    return g
HEAD = [nodes_['name'] for nodes_ in (J['nodes'][i] for i in JT)].index('Head')
def rigid(g): return np.repeat(bindw(np.array([[0, 1.62, -0.09]])), len(g[0]), 0)      # saddle and stirrups move as one piece
def onhead(g): w = np.zeros((len(g[0]), NB)); w[:, HEAD] = 1; return w
def merge(gs, tx, col=(1, 1, 1), sm=0.4, W_=None):
    P, N, U_, I, b0 = [], [], [], [], 0
    for g in gs: P.append(g[0]); N.append(g[1]); U_.append(g[2]); I.append(g[3] + b0); b0 += len(g[0])
    P = np.concatenate(P); parts.append(dict(P=P, N=np.concatenate(N), UV=np.concatenate(U_), W=bindw(P) if W_ is None else W_, I=np.concatenate(I), tex=tx, col=col, sm=sm))
CY = 1.28
def shell(zs, ths, off):
    d = np.stack([np.sin(ths), np.cos(ths), 0 * ths], 1); P = np.zeros((len(zs), len(ths), 3))
    for i, z in enumerate(zs): r = cast([0, CY, z], d); P[i] = [0, CY, z] + d * (r + off[i])[:, None]
    return P
outw = lambda c: c * [1, 1, 0] - [0, CY, 0]
zs = np.linspace(-0.40, 0.20, 13); ths = np.radians(np.linspace(-98, 98, 33)); off = np.full((13, 33), 0.016); off[[0, -1]] = 0.004; off[:, [0, -1]] = 0.004
P = shell(zs, ths, off); top = P[:, 16, 1]; print('back height', top.round(3)); uvb = np.stack(np.meshgrid(np.linspace(0, 3, 33), np.linspace(0, 1, 13)), -1); merge([orient(grid(P, uvb), outw)], 'horse2_blanket', sm=0.1)
# saddle: skirt + seat with pommel and cantle
zs = np.linspace(-0.33, 0.15, 17); ths = np.radians(np.linspace(-74, 74, 33)); u = (zs - zs[0]) / (zs[-1] - zs[0]); prof = 0.05 + 0.115 * np.clip(1 - u / 0.22, 0, 1) ** 1.3 + 0.085 * np.clip((u - 0.74) / 0.26, 0, 1) ** 1.2
side = np.clip(1 - np.abs(ths) / np.radians(40), 0, 1) ** 0.55; off = 0.026 + prof[:, None] * side[None]; ed = np.minimum(np.minimum(u, 1 - u) * 14, 1)[:, None]; off = 0.018 + (off - 0.018) * np.clip(ed + 0.35, 0, 1)
P = shell(zs, ths, off); skirt = np.abs(ths) > np.radians(38); P[:, skirt, 2] = -0.09 + (P[:, skirt, 2] + 0.09) * (1 + 0.10 * np.sin((np.abs(ths[skirt]) - np.radians(38)) / np.radians(36) * np.pi)); seat = P[:, 16]; uvs = np.stack(np.meshgrid(np.linspace(0, 4, 33), np.linspace(0, 2, 17)), -1); L = [orient(grid(P, uvs), outw)]; n_s = None
sy = seat[8, 1]; print('seat', seat[8], 'pommel', seat[-2], 'cantle', seat[1])
# rolled cantle edge, horn
L.append(tube(P[1, 9:24], 0.014, 8)); L.append(tube(P[0, 2:31], 0.007, 6)); L.append(tube(P[-1, 2:31], 0.007, 6)); L.append(tube([seat[-2] + [0, -.02, 0], seat[-2] + [0, .045, .012], seat[-2] + [0, .085, .02]], np.array([.026, .018, .017]), 10, up=(0, 0, 1))); L.append(tube([seat[-2] + [0, .082, .02], seat[-2] + [0, .088, .02], seat[-2] + [0, .10, .02], seat[-2] + [0, .106, .02]], np.array([.004, .036, .034, .003]), 12, up=(0, 0, 1)))
n_s = len(L)
# girth
th = np.linspace(np.radians(62), np.radians(298), 40); d = np.stack([np.sin(th), np.cos(th), 0 * th], 1); G = np.zeros((2, 40, 3))
for i, z in enumerate((0.03, 0.12)): G[i] = [0, 1.18, z] + d * (cast([0, 1.18, z], d) + 0.012)[:, None]
g = grid(G, np.stack(np.meshgrid(np.linspace(0, 8, 40), [0, .6]), -1)); L.append(orient(g, lambda c: c * [1, 1, 0] - [0, 1.18, 0]))
# fenders and stirrup leathers, stirrups
S_ = []; stir = {}
for e in (1, -1):
    ys = np.linspace(1.42, 0.80, 9); x = np.array([cast([0, y, -0.02], np.array([[e, 0., 0]]))[0] for y in ys]); x = np.maximum.accumulate(x) + 0.034; w_ = np.array([.055, .07, .085, .09, .085, .07, .05, .03, .025]); F_ = np.stack([np.stack([e * x, ys, -0.02 + s * w_], 1) for s in (-1, -.5, 0, .5, 1)], 1); F_[:, 2, 0] += e * 0.006; F_[:, :, 1] = 1.42 - (1.42 - F_[:, :, 1]) * (.40 / .62)   # leathers cut to the length of Harper's legs
    g = orient(grid(F_, np.stack(np.meshgrid(np.linspace(0, .7, 5), np.linspace(0, 2.4, 9)), -1)), lambda c: np.tile([e, 0, 0], (len(c), 1))); L.append(g); L.append([g[0] - [e * .008, 0, 0], -g[1], g[2], g[3][:, ::-1]])
    c = np.array([e * x[-1], 0.94, -0.02]); a_ = np.linspace(-2.45, 2.45, 17) ; S_.append(tube(np.stack([0 * a_ + c[0], c[1] + np.cos(a_) * .085, c[2] + np.sin(a_) * .066], 1), 0.012, 8, up=(1, 0, 0))); S_.append(tube([c + [0, -.066, -.052], c + [0, -.066, .052]], 0.034, 10, flat=.28, up=(0, 1, 0))); stir[e] = c + [0, -.055, 0]
LW = [rigid(g) if i != n_s else bindw(g[0]) for i, g in enumerate(L)]; merge(S_, 'horse2_leather', (0.62, 0.5, 0.42), .4, np.concatenate([rigid(g) for g in S_])); print('stirrups', stir)
# bridle: rings round the head, cheek straps, bit and reins
hb = np.array([0, 2.038 - .0, 1.137]); ax = unit(np.array([0, -0.62, 0.78])); upv = np.cross(ax, [1, 0, 0]); upv *= np.sign(upv[1])
def ring(t, tilt, width, rng_=(0, 360), n=32, off=0.007, cdn=0.0):
    a_ = ax * np.cos(tilt) + upv * np.sin(tilt); u_ = np.cross(a_, [1, 0, 0]); u_ *= np.sign(u_[1]); c = hb + ax * t + upv * cdn; th = np.radians(np.linspace(*rng_, n)); d = np.sin(th)[:, None] * np.array([1., 0, 0]) + np.cos(th)[:, None] * u_; rows = []
    for s in (-.5, .5): o = c + a_ * s * width; r_ = cast(o, d); md = np.median(r_[r_ > 0]); r_ = np.interp(np.arange(n), np.flatnonzero((r_ > 0) & (r_ < md * 1.7)), r_[(r_ > 0) & (r_ < md * 1.7)]); rows.append(o + d * (r_ + off)[:, None])   # rays that miss the head and meet the chest are bridged
    return orient(grid(np.array(rows), np.stack(np.meshgrid(np.linspace(0, 3, n), [0, .2]), -1)), lambda q_: q_ - c), rows
R1, nose = ring(0.27, 0, 0.022); R2, crown = ring(-0.015, 1.15, 0.022, cdn=-.02); R3, brow = ring(0.075, 0.25, 0.02, (-88, 88), 20, cdn=0.0); L += [R1, R2, R3]; LW += [onhead(g) for g in (R1, R2, R3)]
bits = {}
for e in (1, -1):
    pts = []
    for t in np.linspace(0.02, 0.33, 10): o = hb + ax * t + upv * -0.035; d = np.array([[e, 0., 0]]); pts.append(o + d[0] * (cast(o, d)[0] + 0.007))
    pts = np.array(pts); L.append(tube(pts, 0.0105, 6, flat=.35, up=(e, 0, 0))); LW.append(onhead(L[-1])); bit = pts[-1] + ax * .012; bits[e] = bit; a_ = np.linspace(0, 6.283, 15); S_ = tube(np.stack([0 * a_ + bit[0] + e * .008, bit[1] + np.cos(a_) * .028, bit[2] + np.sin(a_) * .028], 1), .0045, 6, up=(1, 0, 0)); L.append(S_); LW.append(onhead(S_))
    # rein: from the bit along the neck to the hand, outside the neck
    k_ = np.linspace(0, 1, 26); hand = np.array([e * 0.03, sy + 0.115, 0.15]); Q_ = bit * (1 - k_)[:, None] + hand * k_[:, None]; Q_[:, 1] -= np.sin(k_ * np.pi) * 0.10
    for i, qv in enumerate(Q_):
        if qv[2] < 1.2: r = cast([0, qv[1], qv[2]], np.array([[e, 0., 0]]))[0]; Q_[i, 0] = e * max(abs(qv[0]), r + 0.018 if r > 0 else 0)
    for _ in range(3): Q_[1:-1] = (Q_[:-2] + Q_[1:-1] * 2 + Q_[2:]) / 4
    g = tube(Q_, 0.0085, 6, flat=.4); L.append(g); kk = np.repeat(k_, 7)[:, None]; LW.append(onhead(g) * (1 - kk) + rigid(g) * kk)
merge(L, 'horse2_leather', sm=.55, W_=np.concatenate(LW)); print('bit', bits)
rs = np.random.default_rng(2); nz = lambda n_, k: np.asarray(Image.fromarray((rs.random((n_, n_)) * 255).astype(np.uint8)).resize((256, 256), Image.BICUBIC), np.float32) / 255 - .5
lt = np.array([.30, .165, .09])[None, None] * (1 + .5 * nz(8, 0) + .35 * nz(48, 0) + .3 * nz(160, 0))[..., None]; save(lt, 'horse2_leather.png', 256)
bl = np.zeros((256, 256, 3)); v_ = np.arange(256) / 256; base_ = np.array([.36, .07, .06]); cols = [((.0, .07), (.75, .68, .54)), ((.11, .14), (.75, .68, .54)), ((.2, .3), (.08, .11, .2)), ((.33, .36), (.72, .5, .2)), ((.64, .67), (.72, .5, .2)), ((.7, .8), (.08, .11, .2)), ((.86, .89), (.75, .68, .54)), ((.93, 1), (.75, .68, .54))]
bl[:] = base_; [bl.__setitem__(((v_ >= a_[0]) & (v_ < a_[1])), c_) for a_, c_ in cols]; X_, Y_ = np.meshgrid(np.arange(256), np.arange(256)); dia = np.abs(((X_ / 32) % 1) - .5) * 2 + np.abs((Y_ / 256 - .5) * 9); bl[(dia < .8)] = (.75, .68, .54); bl *= (0.86 + .28 * ((X_ // 2 + Y_ // 2) % 2) * .5 + .35 * nz(128, 0))[..., None]; save(bl, 'horse2_blanket.png', 256)

# ---- skeleton and clips (model space, mirrored to Unity: x -> -x)
nodes = J['nodes']; par = {c: i for i, nd in enumerate(nodes) for c in nd.get('children', [])}
def qmul(a, b): x1, y1, z1, w1 = np.moveaxis(a, -1, 0); x2, y2, z2, w2 = np.moveaxis(b, -1, 0); return np.stack([w1 * x2 + x1 * w2 + y1 * z2 - z1 * y2, w1 * y2 - x1 * z2 + y1 * w2 + z1 * x2, w1 * z2 + x1 * y2 - y1 * x2 + z1 * w2, w1 * w2 - x1 * x2 - y1 * y2 - z1 * z2], -1)
def qrot(q, v): u = q[..., :3]; t = 2 * np.cross(u, v); return v + q[..., 3:] * t + np.cross(u, t)
def world(tr, ro):
    P, Q = {}, {}
    def go(i):
        if i in P: return
        t, r = tr[i], ro[i]
        if i in par: go(par[i]); P[i] = P[par[i]] + qrot(Q[par[i]], t); Q[i] = qmul(Q[par[i]], r)
        else: P[i], Q[i] = t, r
    [go(i) for i in JT]; return np.stack([P[i] for i in JT], -2), np.stack([Q[i] for i in JT], -2)
tr0 = {i: np.array(nd.get('translation', [0, 0, 0]), float) for i, nd in enumerate(nodes)}; ro0 = {i: np.array(nd.get('rotation', [0, 0, 0, 1]), float) for i, nd in enumerate(nodes)}
RP, RQ = world(tr0, ro0); ibm = A(SK['inverseBindMatrices']).reshape(-1, 4, 4).transpose(0, 2, 1); bindP = np.linalg.inv(ibm)[:, :3, 3]; print('rest vs bind', np.abs(bindP - RP).max(), 'rot id', np.abs(ibm[:, :3, :3] - np.eye(3)).max(), np.abs(RQ[:, :3]).max())
names = [nodes[i]['name'] for i in JT]; pidx = [JT.index(par[i]) if par.get(i) in JT else -1 for i in JT]
mir = lambda p: p * [-1, 1, 1]; mq = lambda q: q * [1, -1, -1, 1]
blob = bytearray(); st = lambda s: struct.pack('B', len(s)) + s.encode()
CL = [('Idle', 'idle', 24), ('Walk', 'walk', 40), ('Trot', 'trot', 50), ('Gallop', 'gallop', 60), ('Graze', 'graze', 24), ('Rear', 'rear', 30)]
nv = sum(len(p['P']) for p in parts); blob += struct.pack('<iiiiif', 1, NB, nv, len(parts), len(CL), 2.3)
for i in range(NB): blob += st(names[i]) + struct.pack('<i', pidx[i]) + mir(RP[i]).astype('<f4').tobytes() + mq(RQ[i]).astype('<f4').tobytes()
for p in parts:
    o = np.argsort(-p['W'], 1)[:, :4]; w = np.take_along_axis(p['W'], o, 1); w /= w.sum(1, keepdims=True); rec = np.zeros(len(o), dtype=[('p', '<f4', 3), ('n', '<f4', 3), ('u', '<f4', 2), ('b', '<i2', 4), ('w', '<f4', 4)])
    rec['p'] = mir(p['P']); rec['n'] = mir(unit(p['N'])); rec['u'] = p['UV']; rec['b'] = o; rec['w'] = w; blob += rec.tobytes()
base = 0
for p in parts: blob += st(p['tex']) + struct.pack('<4ff', *p['col'], 1.0, p['sm']) + struct.pack('<i', p['I'].size) + (p['I'][:, ::-1] + base).astype('<i4').tobytes(); base += len(p['P'])
hoof = [names.index(f'{a}_Hoof_{s}') for a in ('Front', 'Hind') for s in 'LR']
for src, dst, fps in CL:
    an = next(a for a in J['animations'] if a['name'] == src); L = max(A(s['input']).max() for s in an['samplers']); fr = int(round(L * fps)); loop = src != 'Rear'; tm = np.arange(fr) / fr * L if loop else np.arange(fr) / (fr - 1) * L
    tr = {i: np.repeat(tr0[i][None], fr, 0) for i in tr0}; ro = {i: np.repeat(ro0[i][None], fr, 0) for i in ro0}
    for ch in an['channels']:
        s = an['samplers'][ch['sampler']]; ti = A(s['input']).ravel().astype(float); v = A(s['output']).astype(float); nd = ch['target']['node']; pth = ch['target']['path']
        if s.get('interpolation') == 'CUBICSPLINE': v = v.reshape(len(ti), 3, -1)[:, 1]
        if pth == 'rotation':
            for k in range(1, len(v)):
                if (v[k] * v[k - 1]).sum() < 0: v[k] = -v[k]
        if pth in ('rotation', 'translation'): r = np.stack([np.interp(tm, ti, v[:, k]) for k in range(v.shape[1])], 1); (ro if pth == 'rotation' else tr)[nd] = unit(r) if pth == 'rotation' else r
    P, Q = world(tr, ro); data = np.concatenate([mir(P), mq(Q)], -1).astype('<f4'); blob += st(dst) + struct.pack('<fiB', fps, fr, loop) + data.tobytes()
    # ground speed: how fast a hoof on the ground slides back
    vel = []
    for hf in hoof:
        y = P[:, hf, 1]; z = P[:, hf, 2]; dz = (np.roll(z, -1) - z) * fps; on = y < y.min() + 0.02; vel += list(-dz[on & (dz < 0)])
    print(dst, 'len %.2f' % L, 'frames', fr, 'ground speed %.2f m/s' % (np.median(vel) if vel else 0), 'hoof min', [round(P[:, h, 1].min(), 3) for h in hoof], 'lands at', [round(float(np.argmax((P[:, h, 1] < P[:, h, 1].min() + .02) & ~(np.roll(P[:, h, 1], 1) < P[:, h, 1].min() + .02)) / fr), 2) for h in hoof])
open(OUT + '/horse2.bytes', 'wb').write(bytes(blob)); print('horse2.bytes', len(blob) // 1024, 'KB', nv, 'verts', sum(len(p['I']) for p in parts), 'tris')
