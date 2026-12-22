"""Broadleaf trees for the county, made offline from Poly Haven CC0 data and an own generator (space colonisation).

  python3 make_trees.py cards <ph_raw_dir> <work dir>          leaf-cluster atlas rendered from the leaves of tree_small_02
  python3 make_trees.py trees <work dir> <Resources/World>     trunks, branches and leaf cards at three levels of detail
  python3 make_trees.py preview <Resources/World> <out.jpg>

Trees/<name>.bytes uses the container of Tools/polyhaven/convert.py (TLCM); its parts are lod0, lod1 and lod2 and its
submeshes 0 = bark, 1 = leaves. The game reads them in Scripts/World/BroadleafTrees.cs.
"""
import sys, os, struct, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'polyhaven'))
from PIL import Image

def cards(RAW, WORK):
    sys.argv = ['x', RAW, WORK]
    src = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'make_cards.py')).read().split('\ndef finish')[0]
    ns = {'__file__': os.path.join(os.path.dirname(os.path.abspath(__file__)), 'make_cards.py')}; exec(compile(src, 'make_cards', 'exec'), ns)
    parts = ns['load']('tree_small_02')
    leaves = max(parts, key=lambda p: len(p[3])); P, N, UV, T, tex = leaves
    cen = P[T].mean(1); lo, hi = cen.min(0), cen.max(0); mid = (lo + hi) / 2
    rng = np.random.default_rng(4); tiles = []
    # dense clumps at the outside of the crown, each seen from outside
    d = np.linalg.norm((cen - mid) / (hi - lo), axis=1); cand = cen[d > np.quantile(d, 0.72)]
    picks = []
    while len(picks) < 4:
        c = cand[rng.integers(len(cand))]
        if any(np.linalg.norm(c - q) < 0.9 for q in picks): continue
        n = (np.linalg.norm(cen - c, axis=1) < 0.4).sum()
        if n < 30000: continue
        picks.append(c)
    R = 0.52; S = 1024
    for i, c in enumerate(picks):
        view = c - mid; view[1] *= 0.3; view /= np.linalg.norm(view); right = np.cross([0, 1, 0], view); right /= np.linalg.norm(right); up = np.cross(view, right)
        out = []
        for (p, n, uv, t, tx) in parts:
            q = p[t].mean(1) - c; x, y, z = q @ right, q @ up, q @ view
            a = np.arctan2(y, x); edge = R * (0.82 + 0.14 * np.sin(a * 3 + i) + 0.08 * np.sin(a * 7 + 2 * i))
            keep = (np.hypot(x, y) < edge) & (np.abs(z) < 0.45)
            if keep.any(): out.append((p, n, uv, t[keep], tx))
        proj = lambda p: (((p - c) @ right / (2 * R) + 0.5) * S, (0.5 - (p - c) @ up / (2 * R)) * S, (p - c) @ view)
        def shade(p, n):
            z = np.clip(((p - c) @ view + 0.45) / 0.9, 0, 1); y = np.clip(((p - c) @ up / R + 1) / 2, 0, 1)
            return (0.42 + 0.62 * z ** 1.2) * (0.78 + 0.3 * y) * (0.82 + 0.18 * np.abs(n @ (view * 0.6 + up * 0.8)))
        tiles.append(ns['raster'](out, proj, S, S, shade)); print('clump', i, (tiles[-1][..., 3] > 0).mean())
    # every card is a rounded bouquet: several sprigs turned round the centre, the ones behind darker
    clumps = []
    for i in range(4):
        cv = Image.new('RGBA', (S, S), (0, 0, 0, 0)); n = 11
        for j in range(n):
            t = tiles[(i + j * 3 + j // 4) % 4]; im = Image.fromarray((np.clip(t * np.array([1, 1, 1, 1]) , 0, 1) * 255).astype(np.uint8), 'RGBA')
            bb = im.getchannel('A').getbbox(); im = im.crop(bb); front = j / (n - 1); k = rng.uniform(0.5, 0.62) * S / max(im.size)
            im = im.resize((int(im.width * k), int(im.height * k)), Image.LANCZOS)
            a = j * 2.399 + i; r = S * (0.25 * (1 - front) ** 0.6 + 0.05) * rng.uniform(0.85, 1.1)
            im = im.rotate(rng.uniform(-50, 50), expand=True, resample=Image.BICUBIC); q = np.asarray(im, np.float32).copy(); q[..., :3] *= 0.62 + 0.5 * front; q[..., 3] = np.where(q[..., 3] > 110, 255, 0)
            im = Image.fromarray(np.clip(q, 0, 255).astype(np.uint8), 'RGBA'); x, y = S / 2 + np.cos(a) * r - im.width / 2, S / 2 + np.sin(a) * r - im.height / 2
            x = min(max(x, 14), S - 14 - im.width); y = min(max(y, 14), S - 14 - im.height)
            cv.alpha_composite(im, (max(0, int(x)), max(0, int(y))))
        c = np.asarray(cv, np.float32) / 255; c = c.copy(); c[..., :3] = np.clip(c[..., :3] * [1.75, 1.7, 1.5], 0, 1); clumps.append(c)
    img = np.vstack([np.hstack(clumps[:2]), np.hstack(clumps[2:])])
    np.save(os.path.join(WORK, 'leaf_atlas.npy'), img.astype(np.float32))
    ns2 = {}; code = 'import numpy as np\nfrom PIL import Image\ndef finish' + open(ns['__file__']).read().split('\ndef finish')[1].split('\nif __name__')[0].split('\n# ---')[0]
    code = code[:code.index("print('wrote'")] + "print('wrote', path)\n"
    exec(compile(code, 'finish', 'exec'), ns2)
    ns2['finish'](img, 1024, 1024, os.path.join(WORK, 'leaf_oak_d.png'), 1.0)

# ------------------------------------------------------------------ trees

def colonise(rng, H, clear, rx, n_attr, step, shape):
    """Space colonisation inside an ellipsoidal/ovoid crown. Returns nodes (N,3) and parents."""
    cy = (H + clear) / 2; ry = (H - clear) / 2; A = []
    while len(A) < n_attr:
        p = rng.uniform(-1, 1, 3); r = np.linalg.norm(p)
        if r > 1 or r < rng.uniform(0.15, 0.75): continue
        k = 1 - shape * p[1] * 0.5
        lob = 1 + 0.18 * np.sin(np.arctan2(p[2], p[0]) * 3 + shape * 9)
        A.append([p[0] * rx * k * lob, cy + p[1] * ry, p[2] * rx * k * lob])
    A = np.array(A); nodes = [np.zeros(3)]; par = [-1]; lean = rng.uniform(-0.05, 0.05, 2); y = 0
    while y < clear + ry * 0.35:
        y += step; nodes.append(np.array([lean[0] * y + 0.05 * np.sin(y * 1.3 + shape), y, lean[1] * y + 0.05 * np.cos(y * 1.1)])); par.append(len(nodes) - 2)
    kill, infl = step * 1.7, rx * 1.3; alive = np.ones(len(A), bool)
    for it in range(120):
        X = np.array(nodes); a = np.where(alive)[0]
        if len(a) == 0: break
        D = np.linalg.norm(A[a][:, None] - X[None], axis=2); near = D.argmin(1); dist = D.min(1)
        grow = {}
        for j, n, dd in zip(a, near, dist):
            if dd < infl: v = A[j] - X[n]; grow.setdefault(n, []).append(v / max(np.linalg.norm(v), 1e-6))
        if not grow: break
        added = 0
        for n, vs in grow.items():
            v = np.sum(vs, 0); L = np.linalg.norm(v)
            if L < 1e-3: continue
            v = v / L + rng.normal(0, 0.13, 3) + np.array([0, 0.06, 0]); p = X[n] + v / np.linalg.norm(v) * step
            if np.linalg.norm(np.array(nodes) - p, axis=1).min() < step * 0.35: continue
            nodes.append(p); par.append(int(n)); added += 1
        X = np.array(nodes); D = np.linalg.norm(A[:, None] - X[None], axis=2).min(1); alive = D > kill
        if not added: break
    return np.array(nodes), np.array(par)

def tubes(X, par, rad, segs, rmin, stride, H):
    """Chains of the skeleton as tapering tubes; uv in metres (u round the trunk, v along it)."""
    ch = {}; [ch.setdefault(p, []).append(i) for i, p in enumerate(par) if p >= 0]
    V, Nn, U, F = [], [], [], []; stack = [(0, -1)]
    while stack:
        s, frm = stack.pop(); chain = ([frm] if frm >= 0 else []) + [s]; c = s
        while c in ch:
            kids = sorted(ch[c], key=lambda k: -rad[k])
            for k in kids[1:]:
                if rad[k] >= rmin: stack.append((k, c))
            c = kids[0]
            if rad[c] < rmin: break
            chain.append(c)
        if len(chain) < 2: continue
        keep = [chain[0]] + chain[1:-1][stride - 1::stride] + [chain[-1]]
        P = X[keep].copy(); R = np.array([rad[k] for k in keep])
        if frm >= 0: R[0] = min(rad[frm] * 0.7, R[1] * 1.25)
        if frm < 0: P[0, 1] = -0.4; 
        n = max(3, int(round(segs * (0.6 if R[1 if len(R) > 1 else 0] < 0.09 else 1)))); base = len(V); along = 0; ref = np.array([1.0, 0, 0.13])
        for i in range(len(P)):
            t = P[min(i + 1, len(P) - 1)] - P[max(i - 1, 0)]; t /= np.linalg.norm(t); a = np.cross(t, ref); a /= np.linalg.norm(a); b = np.cross(t, a)
            if i: along += np.linalg.norm(P[i] - P[i - 1])
            for j in range(n + 1):
                th = 2 * np.pi * j / n; r = R[i]
                if frm < 0 and P[i, 1] < 1.2: r *= 1 + 0.55 * (1 - max(P[i, 1], 0) / 1.2) ** 2 * (1 + 0.35 * np.sin(th * 4 + 1))      # root flare
                d = np.cos(th) * a + np.sin(th) * b; V.append(P[i] + d * r); Nn.append(d); U.append([j / n * max(1, round(2 * np.pi * R[0] * 2)) * 0.5, along])
        for i in range(len(P) - 1):
            for j in range(n):
                p = base + i * (n + 1) + j; q = p + n + 1; F += [[p, p + 1, q], [p + 1, q + 1, q]]
    V, Nn, F = np.array(V), np.array(Nn), np.array(F)
    fn = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]); flip = (fn * Nn[F[:, 0]]).sum(1) < 0
    return V, Nn, np.array(U), F, flip

def leafcards(rng, X, par, rad, H, clear, rx, count, size):
    ch = set(par.tolist()); tips = [i for i in range(len(X)) if (i not in ch or rad[i] < 0.035) and X[i][1] > clear * 0.85]
    cy = np.array([0, clear + (H - clear) * 0.42, 0]); V, N, U, F = [], [], [], []
    idx = rng.permutation(len(tips)); idx = np.resize(idx, count)
    for c, k in enumerate(idx):
        i = tips[k]; o = X[i] + rng.normal(0, 0.22, 3); out = o - cy; out /= np.linalg.norm(out) + 1e-6
        nrm = out + rng.normal(0, 0.55, 3); nrm /= np.linalg.norm(nrm); a = np.cross([0, 1, 0], nrm); a /= np.linalg.norm(a) + 1e-6; b = np.cross(nrm, a)
        s = size * rng.uniform(0.75, 1.25) * 0.5; t = rng.integers(4); u0, v0 = (t % 2) * 0.5, (t // 2) * 0.5; flip = rng.random() < 0.5
        roll = rng.uniform(-0.6, 0.6); a, b = a * np.cos(roll) + b * np.sin(roll), b * np.cos(roll) - a * np.sin(roll); base = len(V)
        for (x, y) in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
            p = o + a * x * s + b * y * s - nrm * s * 0.22 * (x * x + y * y); V.append(p)
            m = (p - cy) / np.array([rx, (H - clear) / 2, rx]); m = m / (np.linalg.norm(m) + 1e-6) + np.array([0, 0.45, 0]); N.append(m / np.linalg.norm(m))
            U.append([u0 + 0.004 + (0.492 if (x > 0) != flip else 0), v0 + 0.004 + (0.492 if y > 0 else 0)])
        # a bent quad (4 triangles round a raised centre) catches the light from two sides
        V.append(o); m = (o - cy) / np.array([rx, (H - clear) / 2, rx]); m = m / (np.linalg.norm(m) + 1e-6) + np.array([0, 0.45, 0]); N.append(m / np.linalg.norm(m)); U.append([u0 + 0.25, v0 + 0.25])
        F += [[base, base + 1, base + 4], [base + 1, base + 2, base + 4], [base + 2, base + 3, base + 4], [base + 3, base, base + 4]]
    return np.array(V), np.array(N), np.array(U), np.array(F)

# name: seed, height, clear trunk, crown radius, attractors, trunk radius, ovoid shape, leaf cards, card size
SPEC = {
 'oak_a': (3, 14.0, 3.0, 5.8, 620, 0.42, 0.25, 760, 1.75), 'oak_b': (8, 11.0, 2.5, 4.9, 480, 0.33, 0.1, 580, 1.6),
 'maple_a': (12, 12.5, 2.7, 4.2, 480, 0.28, 0.5, 600, 1.5), 'maple_b': (21, 9.0, 2.2, 3.3, 340, 0.21, 0.6, 420, 1.35),
 'birch_a': (30, 12.0, 3.4, 2.7, 330, 0.16, 0.45, 400, 1.25), 'young_a': (41, 5.5, 1.6, 1.7, 170, 0.085, 0.4, 210, 1.0),
}

def trees(WORK, OUT):
    os.makedirs(OUT + '/Trees', exist_ok=True)
    for name, (seed, H, clear, rx, na, tr, shape, nl, ls) in SPEC.items():
        rng = np.random.default_rng(seed); step = max(0.32, H * 0.036)
        X, par = colonise(rng, H, clear, rx, na, step, shape)
        w = np.zeros(len(X)); kids = np.zeros(len(X), int)
        for p in par[par >= 0]: kids[p] += 1
        w[kids == 0] = 1
        for i in range(len(X) - 1, 0, -1): w[par[i]] += w[i]
        rad = np.maximum(tr * (w / w[0]) ** 0.46, 0.012)
        blob = bytearray(b'TLCM') + struct.pack('<ii', 1, 3); info = []
        for l, (segs, rmin, stride, frac, big) in enumerate(((8, 0.085, 1, 1, 1), (5, 0.16, 2, 0.42, 1.42), (4, 0.32, 4, 0.085, 2.9))):
            bv, bn, bu, bf, flip = tubes(X, par, rad, segs, rmin * tr, stride, H); bf[flip] = bf[flip][:, [0, 2, 1]]
            lv, ln, lu, lf = leafcards(np.random.default_rng(seed + 5), X, par, rad, H, clear, rx, max(24, int(nl * frac)), ls * big)
            V = np.vstack([bv, lv]).astype('<f4'); N = np.vstack([bn, ln]).astype('<f4'); U = np.vstack([bu, lu]).astype('<f4')
            # Unity is left-handed: mirror x, flip the winding
            V[:, 0] *= -1; N[:, 0] *= -1; I = [bf[:, [0, 2, 1]], lf[:, [0, 2, 1]] + len(bv)]
            nb = b'lod%d' % l; blob += struct.pack('<i', len(nb)) + nb + struct.pack('<i', len(V)) + V.tobytes() + N.tobytes() + U.tobytes() + struct.pack('<i', 2)
            for mi, f in enumerate(I): blob += struct.pack('<ii', mi, f.size) + f.astype('<u4').tobytes()
            info.append(len(bf) + len(lf))
        open(f'{OUT}/Trees/{name}.bytes', 'wb').write(bytes(blob)); print(name, len(X), 'nodes; tris', info, len(blob) // 1024, 'KB')

def preview(RES, out):
    atlas = np.asarray(Image.open(RES + '/Tex/leaf_oak_d.png').convert('RGBA'), np.float32) / 255
    bark = np.asarray(Image.open(RES + '/Tex/w_bark_d.jpg').convert('RGB').resize((256, 256)), np.float32) / 255
    S = 420; rows = []
    L = np.array([0.45, 0.75, 0.48]); L /= np.linalg.norm(L)
    for name in SPEC:
        b = open(f'{RES}/Trees/{name}.bytes', 'rb').read(); o = 12; row = []
        for l in range(3):
            n = struct.unpack_from('<i', b, o)[0]; o += 4 + n; vc = struct.unpack_from('<i', b, o)[0]; o += 4
            V = np.frombuffer(b, '<f4', vc * 3, o).reshape(-1, 3); o += vc * 12; N = np.frombuffer(b, '<f4', vc * 3, o).reshape(-1, 3); o += vc * 12; U = np.frombuffer(b, '<f4', vc * 2, o).reshape(-1, 2); o += vc * 8
            sc = struct.unpack_from('<i', b, o)[0]; o += 4; img = np.zeros((S, S, 3), np.float32) + [0.62, 0.72, 0.82]; zb = np.full((S, S), 9e9)
            for s in range(sc):
                mi, ic = struct.unpack_from('<ii', b, o); o += 8; F = np.frombuffer(b, '<u4', ic, o).reshape(-1, 3); o += ic * 4; T = bark if mi == 0 else atlas
                k = S / 15.5; px = V[:, 0] * k + S / 2; py = S - 12 - V[:, 1] * k
                for f in F:
                    x, y, z = px[f], py[f], V[f, 2]; x0, x1, y0, y1 = int(max(0, x.min())), int(min(S - 1, x.max() + 1)), int(max(0, y.min())), int(min(S - 1, y.max() + 1))
                    if x1 <= x0 or y1 <= y0: continue
                    gx, gy = np.meshgrid(np.arange(x0, x1) + .5, np.arange(y0, y1) + .5); den = (y[1] - y[2]) * (x[0] - x[2]) + (x[2] - x[1]) * (y[0] - y[2])
                    if abs(den) < 1e-6: continue
                    a = ((y[1] - y[2]) * (gx - x[2]) + (x[2] - x[1]) * (gy - y[2])) / den; c = ((y[2] - y[0]) * (gx - x[2]) + (x[0] - x[2]) * (gy - y[2])) / den; d = 1 - a - c
                    m = (a >= 0) & (c >= 0) & (d >= 0); zz = a * z[0] + c * z[1] + d * z[2]; m &= zz < zb[y0:y1, x0:x1]
                    if not m.any(): continue
                    uv = a[..., None] * U[f[0]] + c[..., None] * U[f[1]] + d[..., None] * U[f[2]]
                    tx = T[((1 - uv[..., 1] % 1) * (T.shape[0] - 1)).astype(int), (uv[..., 0] % 1 * (T.shape[1] - 1)).astype(int)]
                    if mi == 1: m &= tx[..., 3] > 0.42
                    nn = (N[f].mean(0) * [1, 1, -1]) @ L; col = tx[..., :3] * (0.4 + 0.8 * max(0, nn)); w = img[y0:y1, x0:x1]; w[m] = col[m]; zb[y0:y1, x0:x1][m] = zz[m]
            row.append(img)
        rows.append(np.vstack(row))
    Image.fromarray((np.clip(np.hstack(rows), 0, 1) ** 0.85 * 255).astype(np.uint8)).save(out, quality=88)

if __name__ == '__main__': {'cards': cards, 'trees': trees, 'preview': preview}[sys.argv[1]](*sys.argv[2:4])
