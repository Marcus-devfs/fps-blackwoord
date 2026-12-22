"""Face-aware skin layers for THE LAST COUNTY characters (procedural, CC0 by construction).

Everything is placed in 3D, relative to the face (eye centres, interocular distance d, mouth height), and then
written into the shared MakeHuman UV layout through a per-pixel position map. So the same code puts forehead lines,
crow's feet and nasolabial folds in the right place on any body.

  shared_maps(...)  -> skn_<skin>_n / skn_<skin>_m: wrinkles and relief for that skin's age (normal map) plus
                       smoothness (oily T-zone, lips, drier cheeks) and cavity occlusion (mask map: G = AO, A = gloss)
  albedo_pass(...)  -> per-character colour: blood under the skin (nose, cheeks, ears), darker eye sockets,
                       follicle stubble with a real beard line, soft hairline
"""
import numpy as np
from PIL import Image, ImageFilter

def raster_vec(tris, uv, vals, size):
    """Per-pixel interpolation of per-vertex vectors over the UV layout (last write wins). -> (img, covered)"""
    k = vals.shape[1]
    out = np.zeros((size, size, k)); cov = np.zeros((size, size), bool)
    X = uv[:, 0] * size; Y = (1 - uv[:, 1]) * size
    for a, b, c in tris:
        x0, y0, x1, y1, x2, y2 = X[a], Y[a], X[b], Y[b], X[c], Y[c]
        den = (y1 - y2) * (x0 - x2) + (x2 - x1) * (y0 - y2)
        if abs(den) < 1e-12: continue
        mnx, mxx = int(max(0, np.floor(min(x0, x1, x2)))), int(min(size - 1, np.ceil(max(x0, x1, x2))))
        mny, mxy = int(max(0, np.floor(min(y0, y1, y2)))), int(min(size - 1, np.ceil(max(y0, y1, y2))))
        if mnx > mxx or mny > mxy: continue
        gx, gy = np.meshgrid(np.arange(mnx, mxx + 1) + .5, np.arange(mny, mxy + 1) + .5)
        l0 = ((y1 - y2) * (gx - x2) + (x2 - x1) * (gy - y2)) / den
        l1 = ((y2 - y0) * (gx - x2) + (x0 - x2) * (gy - y2)) / den
        l2 = 1 - l0 - l1
        m = (l0 >= -0.01) & (l1 >= -0.01) & (l2 >= -0.01)
        if not m.any(): continue
        v = l0[..., None] * vals[a] + l1[..., None] * vals[b] + l2[..., None] * vals[c]
        sub = out[mny:mxy + 1, mnx:mxx + 1]; sub[m] = v[m]
        cov[mny:mxy + 1, mnx:mxx + 1] |= m
    return out, cov

def dilate(img, cov, it=6):
    """Pushes covered pixels outwards so mip levels and bilinear filtering do not pull in garbage at UV seams."""
    img = img.copy(); m = cov.copy()
    for _ in range(it):
        acc = np.zeros_like(img); cnt = np.zeros(m.shape)
        for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            acc += np.roll(np.roll(img * m[..., None], dy, 0), dx, 1); cnt += np.roll(np.roll(m, dy, 0), dx, 1)
        new = (~m) & (cnt > 0)
        img[new] = acc[new] / cnt[new][:, None]; m |= new
    return img, m

class Face:
    """Head frame of a character: origin between the eyes, unit = interocular distance, +Y up, +Z out of the face."""
    def __init__(self, bones, names):
        g = lambda n: np.array(bones[names.index(n)][2])
        eL, eR = g('eye.L'), g('eye.R')
        self.O = (eL + eR) / 2; self.d = abs(eL[0] - eR[0])
        try: self.mouth = ((g('oris05')[1] + g('oris01')[1]) / 2 - self.O[1]) / self.d
        except ValueError: self.mouth = -1.35
        self.neck_y = (g('neck01')[1] - self.O[1]) / self.d if 'neck01' in names else -3.4

    def local(self, P):
        q = (P - self.O) / self.d
        return np.abs(q[..., 0]), q[..., 1], q[..., 2]

def blur(img, sigma):
    """separable gaussian on a float array (wraps at the borders, which only touches empty texture space)"""
    r = max(1, int(np.ceil(sigma * 3))); k = np.exp(-0.5 * (np.arange(-r, r + 1) / sigma) ** 2); k /= k.sum()
    out = sum(w * np.roll(img, i - r, 0) for i, w in enumerate(k))
    return sum(w * np.roll(out, i - r, 1) for i, w in enumerate(k))

def _g(x, s): return np.exp(-0.5 * (x / s) ** 2)

def _seg_dist(X, Y, pts):
    """distance from (X, Y) to a polyline"""
    best = np.full(X.shape, 1e9)
    for (ax, ay), (bx, by) in zip(pts[:-1], pts[1:]):
        vx, vy = bx - ax, by - ay; L2 = vx * vx + vy * vy
        t = np.clip(((X - ax) * vx + (Y - ay) * vy) / L2, 0, 1)
        best = np.minimum(best, np.hypot(X - ax - t * vx, Y - ay - t * vy))
    return best

def features(face, P, age, male, rng):
    """Height (metres, negative = groove), extra occlusion and gloss over positions P (..., 3)."""
    X, Y, Z = face.local(P); d = face.d
    front = np.clip((Z + 0.9) / 0.6, 0, 1)                 # face front (not the back of the head)
    A = {'young': 0.25, 'mid': 0.65, 'old': 1.0}[age]
    H = np.zeros(X.shape); occ = np.zeros(X.shape)
    noise = lambda f: np.sin(X * f * 1.7 + rng.uniform(0, 6)) * np.sin(Y * f + rng.uniform(0, 6)) * 0.5 + 0.5
    # forehead lines (broken, slightly curved, fading at the temples)
    for k, y0 in enumerate((0.78, 0.98, 1.2)):
        yy = Y - (y0 + 0.07 * X ** 2 + 0.02 * k)
        line = _g(yy, 0.022) * np.clip(1 - X / 0.95, 0, 1) * (0.55 + 0.45 * noise(9))
        H -= line * 0.00032 * A * (1.0 if k < 2 or age == 'old' else 0.5) * front
    # glabella (frown lines between the brows)
    gl = _g(X - 0.09, 0.022) * np.clip((Y - 0.22) / 0.1, 0, 1) * np.clip((0.62 - Y) / 0.1, 0, 1)
    H -= gl * 0.00035 * A * (1.2 if male else 0.8) * front
    # crow's feet: rays out of the outer eye corner
    cx, cy = X - 0.86, Y + 0.02
    r = np.hypot(cx, cy); th = np.arctan2(cy, cx)
    rays = np.zeros(X.shape)
    for a0 in (-0.55, -0.2, 0.15, 0.45):
        rays = np.maximum(rays, _g(th - a0, 0.07))
    H -= rays * np.clip((r - 0.06) / 0.05, 0, 1) * np.clip((0.36 - r) / 0.12, 0, 1) * (cx > -0.02) * 0.00028 * A
    # lower lid fold / tear trough
    tt = _g(Y - (-0.30 - 0.18 * (X - 0.5) ** 2), 0.04) * np.clip(1 - np.abs(X - 0.5) / 0.38, 0, 1)
    H -= tt * (0.00018 + 0.00025 * A) * front; occ += tt * (0.10 + 0.12 * A) * front
    # nasolabial fold: groove from the nose wing to past the mouth corner, cheek bulging over it
    m = face.mouth
    pts = [(0.30 + 0.17 * t + 0.07 * np.sin(np.pi * t), -0.86 + (m - 0.22 + 0.86) * t) for t in np.linspace(0, 1, 8)]
    dn = _seg_dist(X, Y, pts)
    side = X > np.interp(Y, [p[1] for p in pts][::-1], [p[0] for p in pts][::-1])
    nl = _g(dn, 0.035) * (Y > m - 0.32) * (Y < -0.8)
    H -= nl * (0.00025 + 0.0006 * A) * front
    H += _g(dn - 0.07, 0.05) * side * (Y < -0.8) * (Y > m - 0.3) * 0.00025 * (0.5 + A) * front
    occ += nl * (0.12 + 0.18 * A) * front
    # marionette lines (older faces) and chin crease
    if age != 'young':
        mpts = [(0.45, m - 0.05), (0.47, m - 0.35), (0.42, m - 0.6)]
        H -= _g(_seg_dist(X, Y, mpts), 0.03) * 0.0004 * (A - 0.3) * front
    H -= _g(Y - (m - 0.42), 0.03) * np.clip(1 - X / 0.35, 0, 1) * 0.00025 * front
    # lips: vertical fine lines, a crisp vermilion border
    lips = np.clip(1 - X / 0.42, 0, 1) * _g(Y - m, 0.09)
    H -= lips * (0.5 + 0.5 * np.sin(X * 140.0)) * 0.00006 * (0.4 + A) * front
    # nostrils and nose wings: deep occlusion, alar groove
    nw = _g(np.hypot(X - 0.27, Y + 0.95), 0.06)
    H -= nw * 0.0003; occ += nw * 0.35 * front
    occ += _g(np.hypot(X - 0.12, Y + 1.02), 0.05) * 0.45 * front          # under the nose tip (nostril openings)
    occ += _g(np.hypot(X - 0.43, Y - m), 0.05) * 0.35 * front            # mouth corners
    occ += _g(np.hypot(X - 0.22, Y + 0.02), 0.07) * 0.25 * front         # inner eye corners
    # neck rings
    if age != 'young':
        for y0 in (face.neck_y + 0.45, face.neck_y + 0.85):
            H -= _g(Y - y0 - 0.05 * X, 0.03) * np.clip(1 - X / 1.1, 0, 1) * 0.0003 * A
    # gloss: oily T-zone (forehead centre, nose), moist lips; drier cheeks
    tz = np.clip(1 - X / 0.55, 0, 1) * ((Y > 0.4) & (Y < 1.5)) + _g(X, 0.2) * ((Y > -1.05) & (Y < 0.1))
    gloss = 0.5 + 0.38 * np.clip(tz, 0, 1) * front + 0.4 * lips * front - 0.08 * _g(np.hypot(X - 0.8, Y + 0.6), 0.35)
    return H, np.clip(occ, 0, 0.6), np.clip(gloss, 0, 1)

def shared_maps(ref, size, age, male, albedo, rng_seed=7):
    """ref: dict(P, UV, tris, bones, names) of a reference body. albedo: the skin's (size, size, 3) texture.
    Returns (normal rgb uint8, mask rgba uint8)."""
    P, UV, T = ref['P'], ref['UV'], ref['tris']
    face = Face(ref['bones'], ref['names'])
    pm, cov = raster_vec(T, UV, P, size)
    pm, cov2 = dilate(pm, cov, 8)
    rng = np.random.default_rng(rng_seed)
    H, occ, gloss = features(face, pm, age, male, rng)
    H *= cov2; occ *= cov2
    # micro relief from the photograph itself (its own pores and creases), a touch
    lum = albedo @ np.array([0.3, 0.59, 0.11])
    hp = lum - np.asarray(Image.fromarray((lum * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(size / 680)), dtype=np.float64) / 255
    H += np.clip(hp, -0.15, 0.15) * 0.0006
    # metres per pixel from the position map
    dpx = np.linalg.norm(np.roll(pm, -1, 1) - np.roll(pm, 1, 1), axis=2) / 2
    dpy = np.linalg.norm(np.roll(pm, -1, 0) - np.roll(pm, 1, 0), axis=2) / 2
    mpp = np.clip(np.where(cov2, (dpx + dpy) / 2, 1.0 / size), 1e-5, 0.01)
    mpp = blur(mpp, 2.0)
    Hs = blur(H, 0.6)
    gx = (np.roll(Hs, -1, 1) - np.roll(Hs, 1, 1)) / 2 / mpp
    gy = (np.roll(Hs, -1, 0) - np.roll(Hs, 1, 0)) / 2 / mpp
    gx = np.clip(gx, -1.2, 1.2) * cov2; gy = np.clip(gy, -1.2, 1.2) * cov2
    n = np.dstack([-gx, gy, np.ones_like(gx)]); n /= np.linalg.norm(n, axis=2, keepdims=True)
    nrm = ((n * 0.5 + 0.5) * 255).round().astype(np.uint8)
    # mask: R metallic 0, G occlusion (wrinkle valleys + cavities), B 0, A gloss (scaled by the material's smoothness)
    valley = np.clip(-H / 0.0006, 0, 1)
    ao = 1 - np.clip(occ + 0.35 * valley, 0, 0.7)
    ao = np.asarray(Image.fromarray((ao * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.2)), dtype=np.float64) / 255
    body_gloss = np.where(cov2, gloss, 0.45) - 0.15 * valley
    mask = np.dstack([np.zeros_like(ao), ao, np.zeros_like(ao), np.clip(body_gloss, 0, 1)])
    return nrm, (mask * 255).round().astype(np.uint8)

def albedo_pass(skin, face, P, UV, tris, size, male, age, beard, beard_col, rng_seed):
    """Per-character colour layers on the (size, size, 3) skin texture (0..1)."""
    pm, cov = raster_vec(tris, UV, P, size)
    pm, cov = dilate(pm, cov, 8)
    X, Y, Z = face.local(pm); front = np.clip((Z + 0.9) / 0.6, 0, 1) * cov
    rng = np.random.default_rng(rng_seed)
    out = skin.copy()
    # one person: MakeHuman skins paint the face a different tone from the body. Match the body (neck, torso, arms,
    # hands) to the face, blending across the neck, so the hands and neck belong to the same face.
    facem = cov & (Y > -1.3) & (Y < 0.5) & (Z > -0.2) & (X < 0.9)
    bodym = cov & (Y < face.neck_y - 0.6)
    if facem.sum() > 100 and bodym.sum() > 100:
        F = np.median(skin[facem], 0); Bm = np.median(skin[bodym], 0)
        gain = np.clip(F / np.maximum(Bm, 1e-3), 0.75, 1.3) ** 0.85
        t = np.clip((Y - (face.neck_y - 0.6)) / 1.4, 0, 1); t = t * t * (3 - 2 * t)
        g = gain[None, None, :] * (1 - t[..., None]) + t[..., None]
        out = np.where(cov[..., None], out * g, out)
    # blood under the skin: nose tip, cheeks, ears, chin; a cooler, darker eye socket
    red = (0.9 * _g(np.hypot(X - 0.05, Y + 0.85), 0.22) + 0.7 * _g(np.hypot(X - 0.78, Y + 0.62), 0.38)
           + 0.5 * _g(np.hypot(X - 0.1, Y - (face.mouth - 0.55)), 0.3)) * front
    ears = np.clip((X - 1.25) / 0.15, 0, 1) * (Y < 0.3) * (Y > -1.3) * cov
    red = np.clip(red + 0.8 * ears, 0, 1) * (0.10 if male else 0.08) * (1.2 if age == 'old' else 1.0)
    out *= 1 + red[..., None] * np.array([0.55, -0.35, -0.38])
    sock = _g(np.hypot((X - 0.5) * 0.9, Y + 0.17), 0.2) * (Y < 0.05) * front * (0.16 if age != 'young' else 0.1)
    out *= 1 - sock[..., None] * np.array([0.32, 0.42, 0.30])
    if beard:
        # where a beard grows: jaw, chin and upper lip, a cheek line from the sideburn to the mouth, under the jaw
        cheek_line = -0.35 - 0.55 * np.clip((1.25 - X) / 0.85, 0, 1)
        zone = (np.clip((cheek_line - Y) / 0.28, 0, 1) * np.clip((X - 0.0) / 0.05 + 1, 0, 1)
                * np.clip((Y - (face.neck_y + 0.6)) / 0.35, 0, 1))
        zone = np.maximum(zone, np.clip((Y - (face.mouth + 0.06)) / 0.05, 0, 1) * np.clip((-0.98 - Y) / 0.05, 0, 1) * np.clip((0.48 - X) / 0.06, 0, 1))
        lip = np.clip(1 - X / 0.44, 0, 1) * (np.abs(Y - face.mouth) < 0.11)
        zone = zone * (1 - lip) * np.clip((Z + 1.3) / 0.3, 0, 1) * cov
        zone = np.asarray(Image.fromarray((zone * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(size / 900)), dtype=np.float64) / 255
        # follicles: dark specks (hair cut at the skin), denser and longer with a heavier beard
        f = rng.random((size, size))
        dots = np.clip((f - (0.86 - 0.22 * beard)) / 0.1, 0, 1)
        dots = np.asarray(Image.fromarray((dots * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(0.55)), dtype=np.float64) / 255
        # regrowth under the skin reads as a soft blue-grey shadow, not a brown patch
        shade = zone * (0.10 + 0.32 * beard)
        grey = np.array(beard_col) * 0.5 + np.array([0.20, 0.21, 0.23]) * 0.5
        out = out * (1 - shade[..., None] * 0.6) + grey * (shade[..., None] * 0.45)
        k = np.clip(zone * dots * (0.25 + 0.6 * beard), 0, 0.85)[..., None]
        out = out * (1 - k) + np.array(beard_col) * k
    return np.clip(out, 0, 1)
