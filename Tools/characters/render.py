"""Tiny numpy software rasterizer for offline checks of TLCC characters (textured, lambert, z-buffer)."""
import numpy as np
from PIL import Image

def render(parts, W=360, H=640, yaw=0.0, center=None, height=None, light=(0.4, 0.6, 0.7), zoom=1.0):
    """parts: list of (P[n,3], tris[m,3], UV[n,2] or None, tex PIL RGBA or None, color rgb)"""
    allp = np.concatenate([p[0] for p in parts])
    c = np.cos(np.radians(yaw)); s = np.sin(np.radians(yaw))
    R = np.array([[c, 0, -s], [0, 1, 0], [s, 0, c]])
    lo, hi = allp.min(0), allp.max(0)
    if center is None: center = (lo + hi) / 2
    if height is None: height = (hi - lo)[1] * 1.05
    sc = H / height * zoom
    img = np.full((H, W, 3), 0.55); zb = np.full((H, W), -1e9)
    L = np.array(light); L = L / np.linalg.norm(L)
    for P, T, UV, tex, col in parts:
        Q = (P - center) @ R.T
        X = -Q[:, 0] * sc + W / 2; Y = H / 2 - Q[:, 1] * sc; Z = Q[:, 2]
        ta = np.asarray(tex.convert('RGBA'), dtype=np.float64) / 255 if tex is not None else None
        for t in T:
            a, b, cc = t
            x0, y0, x1, y1, x2, y2 = X[a], Y[a], X[b], Y[b], X[cc], Y[cc]
            den = (y1 - y2) * (x0 - x2) + (x2 - x1) * (y0 - y2)
            if abs(den) < 1e-9: continue
            minx, maxx = int(max(0, np.floor(min(x0, x1, x2)))), int(min(W - 1, np.ceil(max(x0, x1, x2))))
            miny, maxy = int(max(0, np.floor(min(y0, y1, y2)))), int(min(H - 1, np.ceil(max(y0, y1, y2))))
            if minx > maxx or miny > maxy: continue
            gx, gy = np.meshgrid(np.arange(minx, maxx + 1) + .5, np.arange(miny, maxy + 1) + .5)
            l0 = ((y1 - y2) * (gx - x2) + (x2 - x1) * (gy - y2)) / den
            l1 = ((y2 - y0) * (gx - x2) + (x0 - x2) * (gy - y2)) / den
            l2 = 1 - l0 - l1
            m = (l0 >= 0) & (l1 >= 0) & (l2 >= 0)
            if not m.any(): continue
            z = l0 * Z[a] + l1 * Z[b] + l2 * Z[cc]
            sub = zb[miny:maxy + 1, minx:maxx + 1]
            m &= z > sub
            if not m.any(): continue
            n = np.cross(Q[b] - Q[a], Q[cc] - Q[a]); nl = np.linalg.norm(n)
            n = n / nl if nl > 0 else n
            sh = 0.35 + 0.65 * abs(n @ L)
            if ta is not None and UV is not None:
                u = l0 * UV[a, 0] + l1 * UV[b, 0] + l2 * UV[cc, 0]; v = l0 * UV[a, 1] + l1 * UV[b, 1] + l2 * UV[cc, 1]
                ty = ((1 - v % 1.0) * (ta.shape[0] - 1)).astype(int); tx = ((u % 1.0) * (ta.shape[1] - 1)).astype(int)
                px = ta[ty, tx]
                m &= px[..., 3] > 0.5
                rgb = px[..., :3] * np.array(col)
            else:
                rgb = np.broadcast_to(np.array(col), m.shape + (3,))
            sub[m] = z[m]
            img[miny:maxy + 1, minx:maxx + 1][m] = (rgb * sh)[m]
    return Image.fromarray((np.clip(img, 0, 1) * 255).astype(np.uint8))
