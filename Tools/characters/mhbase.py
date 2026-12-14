"""Base-mesh helpers: MakeHuman base.obj, TLCC character files, proxy fitting onto a character body."""
import struct, json, numpy as np

def load_base(path):
    V, UV, faces = [], [], []
    group = None
    for line in open(path):
        p = line.split()
        if not p: continue
        if p[0] == 'v': V.append([float(x) for x in p[1:4]])
        elif p[0] == 'vt': UV.append([float(p[1]), float(p[2])])
        elif p[0] == 'g': group = p[1]
        elif p[0] == 'f':
            faces.append((group, [tuple(int(x) - 1 for x in c.split('/')[:2]) for c in p[1:]]))
    return np.array(V), np.array(UV), faces

def _s(f):
    n = f.read(1)[0]; return f.read(n).decode() if n else ''

def read_tlcc(path):
    f = open(path, 'rb'); assert f.read(4) == b'TLCC'
    ver, nv, nb, ns = struct.unpack('<4i', f.read(16)); h = struct.unpack('<f', f.read(4))[0]
    bones = []
    for i in range(nb):
        p = struct.unpack('<h', f.read(2))[0]; hd = struct.unpack('<3f', f.read(12)); bones.append([_s(f), p, hd])
    raw = np.frombuffer(f.read(nv * 40), dtype=np.dtype([('p', '<f4', 3), ('n', '<f4', 3), ('uv', '<f4', 2), ('b', 'u1', 4), ('w', 'u1', 4)]))
    subs = []
    for k in range(ns):
        kind, tex, ntex, mtex = _s(f), _s(f), _s(f), _s(f)
        col = struct.unpack('<4f', f.read(16)); sm, me = struct.unpack('<2f', f.read(8)); fl = f.read(1)[0]
        em = struct.unpack('<3f', f.read(12)); ni = struct.unpack('<i', f.read(4))[0]
        idx = np.frombuffer(f.read(ni * 4), dtype='<i4').reshape(-1, 3)
        subs.append(dict(kind=kind, tex=tex, ntex=ntex, mtex=mtex, col=col, sm=sm, me=me, fl=fl, em=em, tris=idx))
    return dict(ver=ver, h=h, bones=bones, P=raw['p'].astype(np.float64), N=raw['n'].astype(np.float64),
                UV=raw['uv'].astype(np.float64), B=raw['b'].astype(np.int32), W=raw['w'].astype(np.float64) / 255.0, subs=subs)

def _ws(f, s):
    b = s.encode(); f.write(bytes([len(b)])); f.write(b)

def write_tlcc(path, c):
    P, N, UV, B, W = c['P'], c['N'], c['UV'], c['B'], c['W']
    nv = len(P)
    with open(path, 'wb') as f:
        f.write(b'TLCC'); f.write(struct.pack('<4i', c['ver'], nv, len(c['bones']), len(c['subs']))); f.write(struct.pack('<f', c['h']))
        for name, p, hd in c['bones']:
            f.write(struct.pack('<h', p)); f.write(struct.pack('<3f', *hd)); _ws(f, name)
        rec = np.zeros(nv, dtype=np.dtype([('p', '<f4', 3), ('n', '<f4', 3), ('uv', '<f4', 2), ('b', 'u1', 4), ('w', 'u1', 4)]))
        rec['p'] = P; rec['n'] = N; rec['uv'] = UV; rec['b'] = B
        w = np.clip(np.round(W * 255), 0, 255).astype(np.int32)
        # make the 4 bytes sum to 255 exactly
        d = 255 - w.sum(1); top = np.argmax(w, 1); w[np.arange(nv), top] += d
        rec['w'] = w
        f.write(rec.tobytes())
        for s in c['subs']:
            for k in ('kind', 'tex', 'ntex', 'mtex'): _ws(f, s[k])
            f.write(struct.pack('<4f', *s['col'])); f.write(struct.pack('<2f', s['sm'], s['me'])); f.write(bytes([s['fl']]))
            f.write(struct.pack('<3f', *s['em']))
            t = np.asarray(s['tris'], dtype='<i4').reshape(-1)
            f.write(struct.pack('<i', len(t))); f.write(t.tobytes())

def knn(src, q, k):
    """brute-force k nearest (chunked) -> (dist, idx)"""
    out_i = np.empty((len(q), k), np.int64); out_d = np.empty((len(q), k))
    for a in range(0, len(q), 2048):
        d = ((q[a:a + 2048, None, :] - src[None, :, :]) ** 2).sum(-1)
        i = np.argpartition(d, k, axis=1)[:, :k]
        dd = np.take_along_axis(d, i, 1); o = np.argsort(dd, 1)
        out_i[a:a + 2048] = np.take_along_axis(i, o, 1); out_d[a:a + 2048] = np.sqrt(np.take_along_axis(dd, o, 1))
    return out_d, out_i

class Fitter:
    """Places every base-mesh vertex (body + helpers) in the character's space and gives each a skin weight."""
    def __init__(self, baseV, baseUV, faces, ch):
        self.baseV = baseV
        body = ch['subs'][0]; assert body['kind'] == 'body'
        bverts = np.unique(body['tris'])
        cor = [(vi, ti) for g, cs in faces if g == 'body' for vi, ti in cs]
        cuv = np.array([baseUV[t] for v, t in cor]); cv = np.array([v for v, t in cor])
        d, i = knn(cuv, ch['UV'][bverts], 1)
        tl2base = -np.ones(len(ch['P']), np.int64)
        ok = d[:, 0] < 1e-4
        tl2base[bverts[ok]] = cv[i[ok, 0]]
        miss = int((~ok).sum())
        # seam duplicates whose UV did not match: same position as a matched vertex
        bad = np.array([v for v in bverts if tl2base[v] < 0])
        if len(bad):
            good = np.array([v for v in bverts if tl2base[v] >= 0])
            d, i = knn(ch['P'][good], ch['P'][bad], 1)
            ok = d[:, 0] < 1e-4
            tl2base[bad[ok]] = tl2base[good[i[ok, 0]]]
            miss = int((~ok).sum())
        self.tl2base = tl2base
        known = {}
        for v in bverts:
            if tl2base[v] >= 0: known[tl2base[v]] = v
        kb = np.array(sorted(known)); kt = np.array([known[b] for b in kb])
        X = baseV[kb]; Y = ch['P'][kt]
        # similarity with axis signs: y = s * (sign * x) + t
        best = None
        for sx in (1, -1):
            for sz in (1, -1):
                sg = np.array([sx, 1, sz]); Xs = X * sg
                xm, ym = Xs.mean(0), Y.mean(0)
                s = ((Xs - xm) * (Y - ym)).sum() / ((Xs - xm) ** 2).sum()
                r = np.abs(s * (Xs - xm) + ym - Y).mean()
                if best is None or r < best[0]: best = (r, sg, s, ym - s * xm)
        self.res, self.sign, self.s, self.t = best
        # character positions for every base vertex: known ones exact, the rest via displacement of nearest known
        T = lambda x: self.s * (x * self.sign) + self.t
        P = T(baseV.copy())
        disp = Y - T(X)
        unknown = np.setdiff1d(np.arange(len(baseV)), kb)
        d, i = knn(X, baseV[unknown], 6)
        w = 1.0 / (d + 1e-4); w /= w.sum(1, keepdims=True)
        P[unknown] += (disp[i] * w[..., None]).sum(1)
        P[kb] = Y
        self.P = P
        # weights per base vertex (dense over bones)
        nb = len(ch['bones'])
        Wd = np.zeros((len(baseV), nb))
        Wk = np.zeros((len(kb), nb))
        np.add.at(Wk, (np.repeat(np.arange(len(kb)), 4), ch['B'][kt].reshape(-1)), ch['W'][kt].reshape(-1))
        Wd[kb] = Wk
        Wd[unknown] = (Wk[i] * w[..., None]).sum(1)
        self.Wd = Wd; self.kb = kb; self.kt = kt; self.miss = miss
        self.base2tl = {int(b): int(t) for b, t in zip(kb, kt)}

    def fit_proxy(self, data):
        fit = np.array(data['fit'])
        v = fit[:, :3].astype(np.int64); w = fit[:, 3:6]; off = fit[:, 6:9]
        sc = np.ones(3)
        for ax, (a, b, ref) in data['scale'].items():
            k = 'xyz'.index(ax)
            sc[k] = abs(self.P[a][k] - self.P[b][k]) / (self.s * ref) if ref else 1
        pos = (self.P[v] * w[..., None]).sum(1) + self.s * (off * self.sign) * sc
        Wp = (self.Wd[v] * w[..., None]).sum(1)
        return pos, Wp

def top4(Wd):
    i = np.argsort(-Wd, 1)[:, :4]
    w = np.take_along_axis(Wd, i, 1); w = np.maximum(w, 0)
    s = w.sum(1, keepdims=True); s[s == 0] = 1
    return i.astype(np.int32), w / s
