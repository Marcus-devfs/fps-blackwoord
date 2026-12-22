"""Body and face shape of a character from MakeHuman's CC0 morph targets.

A target is a sparse list of base-mesh vertex offsets (MakeHuman space). The Fitter maps base vertices into the
character's space with y = s * (sign * x) + t, so an offset d in base space becomes s * sign * d there.

  estimate(fitter)   -> least-squares macro weights that explain the ORIGINAL body (gender/age/weight/muscle)
  delta(spec)        -> (nbase, 3) offset in base space for a dict {target_path: weight}
"""
import os, numpy as np

TD = None          # <makehuman>/makehuman/data/targets/
_cache = {}

def init(mh_root):
    global TD
    TD = os.path.join(mh_root, 'makehuman', 'data', 'targets') + '/'

def load(name, nv):
    """name relative to targets/, without .target"""
    if name in _cache: return _cache[name]
    d = np.zeros((nv, 3))
    for line in open(TD + name + '.target'):
        if not line or line[0] == '#': continue
        p = line.split()
        if len(p) == 4: d[int(p[0])] = (float(p[1]), float(p[2]), float(p[3]))
    _cache[name] = d
    return d

def delta(spec, nv):
    out = np.zeros((nv, 3))
    for name, w in spec.items():
        if abs(w) < 1e-6: continue
        out += load(name, nv) * w
    return out

# ---- bipolar face/body sliders: name -> (negative target, positive target)
def slider(name):
    """'nose-hump' -> ('nose/nose-hump-decr', 'nose/nose-hump-incr') when both exist; also l-/r- pairs."""
    raise NotImplementedError

def macro_names(gender, age, muscle='averagemuscle', weight='averageweight', race='caucasian'):
    return ['macrodetails/universal-%s-%s-%s-%s' % (gender, age, muscle, weight), 'macrodetails/%s-%s-%s' % (race, gender, age)]

def estimate(f, baseV):
    """Which macro mix explains the original body best? Least squares over a small dictionary (body verts only)."""
    nv = len(baseV)
    kb = f.kb
    # character -> base space
    Yb = (f.P[kb] - f.t) / f.s * f.sign
    D = (Yb - baseV[kb]).reshape(-1)
    names = []
    for g in ('female', 'male'):
        for a in ('young', 'old'):
            names += ['macrodetails/universal-%s-%s-averagemuscle-averageweight' % (g, a), 'macrodetails/caucasian-%s-%s' % (g, a)]
        for mw in ('maxmuscle-averageweight', 'averagemuscle-maxweight', 'minmuscle-averageweight', 'averagemuscle-minweight'):
            names.append('macrodetails/universal-%s-young-%s' % (g, mw))
    A = np.stack([load(n, nv)[kb].reshape(-1) for n in names], 1)
    w, *_ = np.linalg.lstsq(A, D, rcond=None)
    r0 = np.abs(D).mean(); r1 = np.abs(D - A @ w).mean()
    return dict(zip(names, w)), r0, r1

# ---------------- transfer onto a fitted character ----------------
PAIRS = [('incr', 'decr'), ('up', 'down'), ('out', 'in'), ('forward', 'backward'), ('convex', 'concave'),
         ('uncompress', 'compress'), ('incr', 'decr')]

def resolve(spec):
    """{'nose/nose-hump': 0.5, 'cheek/*-cheek-bones': -0.3, 'nose/nose-greek-incr': 1} -> {target: weight}.
    A name without its suffix is bipolar: positive picks incr/up/out/forward/convex/uncompress, negative the
    opposite. '*' expands to l and r (symmetric)."""
    out = {}
    for name, v in spec.items():
        if name.startswith('_'): continue   # _height, _head: handled by apply()
        sides = [name.replace('*', s) for s in ('l', 'r')] if '*' in name else [name]
        for n in sides:
            if os.path.exists(TD + n + '.target'):
                out[n] = out.get(n, 0) + v; continue
            for a, b in PAIRS:
                pa, pb = TD + n + '-' + a + '.target', TD + n + '-' + b + '.target'
                if os.path.exists(pa) and os.path.exists(pb):
                    k = n + '-' + (a if v > 0 else b); out[k] = out.get(k, 0) + abs(v); break
            else:
                raise KeyError('no target for ' + n)
    return out

def local_frames(f, baseV, k=12):
    """Per base vertex: rotation taking the (sign-mirrored) base neighbourhood onto the character's (T-pose)
    neighbourhood. Targets are authored in MakeHuman's A-pose, so arm offsets must turn with the arm."""
    from mhbase import knn
    X = baseV[f.kb] * f.sign; Y = f.P[f.kb]
    _, nb = knn(X, X, k)
    A = X[nb] - X[nb].mean(1, keepdims=True); B = Y[nb] - Y[nb].mean(1, keepdims=True)
    H = np.einsum('nki,nkj->nij', A, B)
    U, S, Vt = np.linalg.svd(H)
    d = np.sign(np.linalg.det(np.einsum('nij,njk->nik', Vt.transpose(0, 2, 1), U.transpose(0, 2, 1))))
    D = np.tile(np.eye(3), (len(d), 1, 1)); D[:, 2, 2] = d
    R = np.einsum('nij,njk,nkl->nil', Vt.transpose(0, 2, 1), D, U.transpose(0, 2, 1))
    Rall = np.tile(np.eye(3), (len(baseV), 1, 1)); Rall[f.kb] = R
    unknown = np.setdiff1d(np.arange(len(baseV)), f.kb)
    if len(unknown):
        _, i = knn(X, baseV[unknown] * f.sign, 1); Rall[unknown] = R[i[:, 0]]
    return Rall

def apply(f, ch, baseV, skel, spec, keep_height=True, log=print):
    """Reshapes the character in place: Fitter positions (every base vertex, so proxies and face bones follow),
    the body vertices, the other original parts (eyes, teeth, lashes, hat: rigid per piece), and the body bones
    (their MakeHuman joint groups). Height is kept by default (cameras, doors, first-person arms rely on it)."""
    from mhbase import knn
    tg = resolve(spec)
    if not tg and '_height' not in spec and '_head' not in spec: return
    nv = len(baseV)
    dB = delta(tg, nv)
    R = local_frames(f, baseV)
    dC = f.s * np.einsum('nij,nj->ni', R, dB * f.sign)
    P0 = f.P.copy()
    f.P = P0 + dC
    body = ch['subs'][0]; bv = np.unique(body['tris'])
    tl = np.where(f.tl2base >= 0)[0]
    newP = ch['P'].copy()
    newP[tl] = f.P[f.tl2base[tl]]
    # other parts: rigid per connected piece, moved by the deltas of the nearest base vertices (before the change)
    for s in ch['subs'][1:]:
        v = np.unique(s['tris'])
        if not len(v): continue
        par = {int(x): int(x) for x in v}
        def find(x):
            while par[x] != x: par[x] = par[par[x]]; x = par[x]
            return x
        for t in s['tris']:
            a, b, c = find(int(t[0])), find(int(t[1])), find(int(t[2])); par[b] = a; par[find(c)] = a
        comp = np.array([find(int(x)) for x in v])
        for cpt in np.unique(comp):
            vv = v[comp == cpt]
            d, i = knn(P0, ch['P'][vv].mean(0)[None], 8)
            w = 1 / (d[0] + 1e-4); w /= w.sum()
            newP[vv] += (dC[i[0]] * w[:, None]).sum(0)
    # bones: head joint groups of the MakeHuman rig, root unchanged
    B = skel['bones']; J = skel['joints']
    bones = ch['bones']
    for bi, (name, p, hd) in enumerate(bones):
        if p < 0 or name not in B: continue
        j = J[B[name]['head']]
        bones[bi] = [name, p, tuple(np.array(hd) + dC[j].mean(0))]
    names = [bb[0] for bb in bones]
    hs = spec.get('_head', 1.0)
    if hs != 1.0:
        # whole head (skull, face, eyes, teeth, hair-to-be) about the head joint, fading out over the neck
        hc = np.array(bones[names.index('head')][2]); ylo = np.array(bones[names.index('neck02')][2])[1]
        def hsc(q):
            q = np.atleast_2d(q); w = np.clip((q[:, 1] - ylo) / max(hc[1] - ylo, 1e-3), 0, 1)
            w = w * w * (3 - 2 * w)
            return q + (hs - 1) * w[:, None] * (q - hc)
        newP = hsc(newP); f.P = hsc(f.P)
        for bi, (name, p, hd) in enumerate(bones): bones[bi] = [name, p, tuple(hsc(np.array(hd))[0])]
    h0 = ch['P'][bv, 1].max() - ch['P'][bv, 1].min(); h1 = newP[bv, 1].max() - newP[bv, 1].min()
    want = spec.get('_height', h0 if keep_height else h1)
    k = want / h1; y0 = ch['P'][bv, 1].min()
    sc = lambda q: np.stack([q[..., 0] * k, (q[..., 1] - y0) * k + y0, q[..., 2] * k], -1)
    newP = sc(newP); f.P = sc(f.P)
    for bi, (name, p, hd) in enumerate(bones):
        bones[bi] = [name, p, tuple(sc(np.array(hd)))]
    if '_height' in spec: ch['h'] = ch['h'] * k
    log('  shape: %d targets, head x%.2f, height %.3f -> %.3f m' % (len(tg), hs, h0, want))
    ch['P'] = newP
    # normals of the body from the new surface (area weighted, welded by position so seams stay closed)
    T = body['tris']; Pn = newP
    fn = np.cross(Pn[T[:, 1]] - Pn[T[:, 0]], Pn[T[:, 2]] - Pn[T[:, 0]])
    key = np.round(Pn[bv] * 1e5).astype(np.int64)
    _, inv = np.unique(key, axis=0, return_inverse=True)
    acc = np.zeros((inv.max() + 1, 3)); lut = -np.ones(len(Pn), np.int64); lut[bv] = inv.reshape(-1)
    for c in range(3): np.add.at(acc, lut[T[:, c]], fn)
    n = acc[lut[bv]]; n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9)
    # TLCC triangles are wound for Unity (mirrored): keep the original normal's side
    flip = (n * ch['N'][bv]).sum(1) < 0
    if flip.mean() > 0.5: n = -n
    ch['N'] = ch['N'].copy(); ch['N'][bv] = n
