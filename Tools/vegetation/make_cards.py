"""Bakes alpha-tested foliage card textures from Poly Haven CC0 models (offline, orthographic software render).

  python3 make_cards.py <ph_raw_dir> <out_tex_dir>

ph_raw_dir holds the glTF downloads made by Tools/polyhaven/ph_fetch.py (fir_sapling, grass_medium_02).
Writes veg_fir_top_d.png (a branch whorl seen from above) and veg_grass_d.png (a dense strip of grass clumps) into out_tex_dir (Assets/TheLastCounty/Resources/PH/Tex).
The game builds its pines/firs and grass from these cards (Scripts/World/Vegetation.cs).
"""
import sys, os, numpy as np
from PIL import Image, ImageFilter
sys.path.insert(0, os.path.join(os.path.dirname(__file__), '..', 'polyhaven'))
from gltf import G

RAW, OUT = sys.argv[1], sys.argv[2]

def load(asset, node_rx=None):
    import re
    g = G(f'{RAW}/{asset}/{asset}.gltf'); out = []
    for nm, W, mi in g.nodes():
        if node_rx and not re.search(node_rx, nm): continue
        Nm = np.linalg.inv(W[:3, :3]).T
        for pos, nor, uv, idx, m in g.prims(mi):
            p = (W[:3, :3] @ pos.T).T + W[:3, 3]
            n = (Nm @ nor.T).T if nor is not None else np.tile([0, 1, 0], (len(p), 1)).astype(float)
            n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9)
            tex = np.asarray(Image.open(g.mat(m)['base']).convert('RGB'), dtype=np.float32) / 255
            out.append((p, n, uv, idx.reshape(-1, 3), tex))
    return out

def raster(parts, proj, W, H, shade):
    """proj(P)->(x_px, y_px, depth) ; shade(P, N)->per-vertex light factor. Returns RGBA float image (closest = max depth)."""
    pix_all, z_all, col_all = [], [], []
    for P, N, UV, T, tex in parts:
        X, Y, Z = proj(P); L = shade(P, N)
        th, tw = tex.shape[:2]
        x0, x1, x2 = X[T[:, 0]], X[T[:, 1]], X[T[:, 2]]
        y0, y1, y2 = Y[T[:, 0]], Y[T[:, 1]], Y[T[:, 2]]
        den = (y1 - y2) * (x0 - x2) + (x2 - x1) * (y0 - y2)
        ok = np.abs(den) > 1e-12
        mnx = np.floor(np.minimum(np.minimum(x0, x1), x2)).astype(int); mny = np.floor(np.minimum(np.minimum(y0, y1), y2)).astype(int)
        size = np.maximum(np.ceil(np.maximum(np.maximum(x0, x1), x2)) - mnx, np.ceil(np.maximum(np.maximum(y0, y1), y2)) - mny).astype(int)
        lo = 0
        for K in (1, 2, 3, 4, 6, 8, 12, 16, 24, 32, 64, 128):
            sel = np.where(ok & (size <= K) & (size > lo))[0]; lo = K
            if len(sel) == 0: continue
            for c0 in range(0, len(sel), max(1, 4_000_000 // (K * K))):
                s = sel[c0:c0 + max(1, 4_000_000 // (K * K))]
                oy, ox = np.mgrid[0:K + 1, 0:K + 1]; ox = ox.ravel(); oy = oy.ravel()
                gx = mnx[s, None] + ox[None] + 0.5; gy = mny[s, None] + oy[None] + 0.5
                d = den[s, None]
                l0 = ((y1[s, None] - y2[s, None]) * (gx - x2[s, None]) + (x2[s, None] - x1[s, None]) * (gy - y2[s, None])) / d
                l1 = ((y2[s, None] - y0[s, None]) * (gx - x2[s, None]) + (x0[s, None] - x2[s, None]) * (gy - y2[s, None])) / d
                l2 = 1 - l0 - l1
                ins = (l0 >= 0) & (l1 >= 0) & (l2 >= 0) & (gx >= 0) & (gx < W) & (gy >= 0) & (gy < H)
                if not ins.any(): continue
                ti, si = np.nonzero(ins)
                a, b, c = T[s[ti], 0], T[s[ti], 1], T[s[ti], 2]
                w0, w1, w2 = l0[ti, si], l1[ti, si], l2[ti, si]
                u = UV[a, 0] * w0 + UV[b, 0] * w1 + UV[c, 0] * w2; v = UV[a, 1] * w0 + UV[b, 1] * w1 + UV[c, 1] * w2
                z = Z[a] * w0 + Z[b] * w1 + Z[c] * w2; lt = L[a] * w0 + L[b] * w1 + L[c] * w2
                tx = (np.mod(u, 1) * (tw - 1)).astype(int); ty = (np.mod(v, 1) * (th - 1)).astype(int)
                col = tex[ty, tx] * lt[:, None]
                pix_all.append(gy[ti, si].astype(int) * W + gx[ti, si].astype(int)); z_all.append(z); col_all.append(col)
    pix = np.concatenate(pix_all); z = np.concatenate(z_all); col = np.concatenate(col_all)
    order = np.argsort(-z, kind='stable')                 # closest first
    upix, first = np.unique(pix[order], return_index=True)
    img = np.zeros((H * W, 4), np.float32)
    img[upix, :3] = col[order][first]; img[upix, 3] = 1
    return img.reshape(H, W, 4)

def finish(img, w, h, path, gamma=1.0):
    """Downsample the supersampled render, bleed colour into transparent texels (clean mip edges), save RGBA PNG."""
    im = Image.fromarray((np.clip(img, 0, 1) * 255).astype(np.uint8), 'RGBA')
    a = np.asarray(im.resize((w, h), Image.BOX), dtype=np.float32) / 255
    pm = Image.fromarray((np.clip(img[..., :3] * img[..., 3:], 0, 1) * 255).astype(np.uint8)).resize((w, h), Image.BOX)
    rgb = np.asarray(pm, dtype=np.float32) / 255 / np.maximum(a[..., 3:], 1e-3)
    alpha = a[..., 3]
    filled = alpha > 0.01; cur = np.where(filled[..., None], rgb, 0)
    for _ in range(24):
        if filled.all(): break
        acc = np.zeros_like(cur); cnt = np.zeros(alpha.shape)
        for dy in (-1, 0, 1):
            for dx in (-1, 0, 1):
                acc += np.roll(np.roll(cur * filled[..., None], dy, 0), dx, 1); cnt += np.roll(np.roll(filled, dy, 0), dx, 1)
        new = ~filled & (cnt > 0); cur[new] = acc[new] / cnt[new][:, None]; filled |= new
    cur[~filled] = cur[filled].mean(0)
    cur = np.clip(cur ** gamma, 0, 1)
    out = np.dstack([cur, np.clip(alpha * 1.15, 0, 1)])
    Image.fromarray((out * 255).astype(np.uint8), 'RGBA').save(path, optimize=True)
    print('wrote', path, w, h, 'coverage %.2f' % (alpha > 0.5).mean())

SS = 2
light = np.array([0.35, 0.85, 0.4]); light /= np.linalg.norm(light)

# ---- fir: whorl seen from above (centred on the trunk) and the whole young tree from the side
fir = load('fir_sapling', '_a$')
allp = np.vstack([p[0] for p in fir]); cx, cz = (allp[:, 0].min() + allp[:, 0].max()) / 2, (allp[:, 2].min() + allp[:, 2].max()) / 2
y0, y1 = allp[:, 1].min(), allp[:, 1].max()
R = max(np.abs(allp[:, 0] - cx).max(), np.abs(allp[:, 2] - cz).max()) * 1.02
def shade_fir(P, N):
    lam = np.clip(N @ light, -1, 1) * 0.5 + 0.5
    hgt = (P[:, 1] - y0) / (y1 - y0)
    rad = np.hypot(P[:, 0] - cx, P[:, 2] - cz) / R
    return (0.45 + 0.55 * lam) * (0.55 + 0.45 * np.clip(rad * 1.3, 0, 1)) * (0.8 + 0.25 * hgt)
N = 512 * SS
top = raster(fir, lambda P: ((P[:, 0] - cx) / R * N / 2 + N / 2, (P[:, 2] - cz) / R * N / 2 + N / 2, P[:, 1]), N, N, shade_fir)
finish(top, 512, 512, os.path.join(OUT, 'veg_fir_top_d.png'))
# ---- grass: the five clumps scattered several times (random offset / scale / mirror) into one dense strip
src = load('grass_medium_02')
rng = np.random.default_rng(7)
gr = []
for P, Nn, UV, T, tex in src:
    c = (P.min(0) + P.max(0)) / 2; base = P - [c[0], P[:, 1].min(), c[2]]
    for k in range(4):
        sc = rng.uniform(1.1, 1.9); fl = rng.choice([-1, 1])
        Q = base * [sc * fl, sc * rng.uniform(0.9, 1.25), sc] + [rng.uniform(0.08, 0.92), 0, rng.uniform(-0.1, 0.1)]
        gr.append((Q, Nn * [fl, 1, 1], UV, T, np.clip(tex * [1.12, 1.08, 0.86], 0, 1)))
gp = np.vstack([p[0] for p in gr]); gy1 = np.percentile(gp[:, 1], 99.5) * 1.02
gw, gh = 512 * SS, 256 * SS
grass = raster(gr, lambda P: (P[:, 0] * gw, gh - P[:, 1] / gy1 * gh, P[:, 2]), gw, gh,
               lambda P, Nn: (0.6 + 0.4 * (np.clip(Nn @ light, -1, 1) * 0.5 + 0.5)) * (0.6 + 0.4 * np.clip(P[:, 1] / gy1 * 1.6, 0, 1)))
finish(grass, 512, 256, os.path.join(OUT, 'veg_grass_d.png'), 0.9)
print('grass strip 1.0 x', round(gy1, 3))
