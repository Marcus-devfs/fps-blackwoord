#!/usr/bin/env python3
"""Fish of the county (own work): six species as meshes (TLCM container, one part each, length 1 m, head to +Z) and painted skins.
  python3 make_fish.py <Resources/Fauna/Fish> [preview.jpg]
Texture: rows 0-0.75 (top of the image) the flank, u = tail..snout, v = back..belly, both sides the same; 0.75-1 the fins."""
import sys, struct, numpy as np
from PIL import Image, ImageFilter
from scipy.interpolate import PchipInterpolator as PC
OUT = sys.argv[1]; W, H, HB = 1024, 512, 384
# s: 0 snout .. 1 tail base (body is 82% of the length); top, bottom, half width in body lengths
SP = {
 'peixe_sol': dict(top=[(0,.0),(.06,.07),(.18,.18),(.4,.255),(.62,.2),(.85,.085),(1,.065)], bot=[(0,-.02),(.06,-.06),(.2,-.16),(.45,-.225),(.7,-.14),(.87,-.065),(1,-.06)], w=[(0,.012),(.1,.05),(.3,.085),(.6,.065),(1,.014)],
    dorsal=[(.28,.0),(.33,.09),(.45,.1),(.6,.09),(.66,.14),(.78,.13),(.86,.0)], anal=[(.55,.0),(.6,.09),(.72,.12),(.82,.09),(.87,0)], tail=(.17,.14,.35), pect=.2, eye=.026),
 'perca': dict(top=[(0,.0),(.08,.055),(.22,.115),(.38,.145),(.62,.115),(.86,.048),(1,.042)], bot=[(0,-.02),(.08,-.05),(.25,-.095),(.45,-.115),(.7,-.08),(.88,-.042),(1,-.04)], w=[(0,.012),(.12,.05),(.32,.072),(.6,.055),(1,.012)],
    dorsal=[(.27,0),(.31,.1),(.4,.12),(.52,.06),(.56,.015),(.6,.085),(.72,.065),(.8,0)], anal=[(.62,0),(.65,.075),(.74,.05),(.79,0)], tail=(.15,.12,.45), pect=.15, eye=.02),
 'robalo': dict(top=[(0,.005),(.08,.05),(.22,.105),(.38,.14),(.62,.115),(.86,.055),(1,.05)], bot=[(0,-.03),(.08,-.07),(.25,-.115),(.45,-.135),(.7,-.09),(.88,-.05),(1,-.048)], w=[(0,.025),(.12,.066),(.32,.085),(.6,.066),(1,.015)],
    dorsal=[(.33,0),(.38,.055),(.5,.05),(.56,.03),(.6,.1),(.7,.085),(.79,0)], anal=[(.62,0),(.66,.085),(.74,.07),(.8,0)], tail=(.16,.14,.35), pect=.15, eye=.018),
 'truta': dict(top=[(0,.0),(.08,.045),(.2,.08),(.4,.11),(.65,.09),(.88,.046),(1,.048)], bot=[(0,-.018),(.08,-.05),(.25,-.09),(.45,-.105),(.7,-.075),(.9,-.044),(1,-.046)], w=[(0,.014),(.12,.05),(.35,.066),(.65,.05),(1,.012)],
    dorsal=[(.42,0),(.45,.09),(.54,.055),(.58,0)], anal=[(.7,0),(.73,.07),(.79,.03),(.81,0)], tail=(.15,.13,.22), pect=.13, eye=.016, adipose=.84),
 'bagre': dict(top=[(0,.0),(.07,.045),(.2,.085),(.33,.115),(.6,.09),(.86,.05),(1,.046)], bot=[(0,-.03),(.07,-.06),(.2,-.085),(.42,-.115),(.68,-.075),(.88,-.044),(1,-.04)], w=[(0,.045),(.08,.088),(.2,.1),(.42,.08),(.7,.045),(1,.012)],
    dorsal=[(.33,0),(.355,.13),(.42,.07),(.45,0)], anal=[(.58,0),(.63,.075),(.78,.07),(.85,0)], tail=(.19,.16,.7), pect=.16, eye=.012, adipose=.85, barbels=True),
 'lucio': dict(top=[(0,.0),(.1,.016),(.2,.05),(.34,.075),(.62,.075),(.86,.042),(1,.036)], bot=[(0,-.018),(.1,-.034),(.22,-.058),(.42,-.08),(.68,-.068),(.88,-.038),(1,-.034)], w=[(0,.026),(.1,.034),(.25,.048),(.5,.052),(.78,.036),(1,.01)],
    dorsal=[(.72,0),(.75,.085),(.84,.085),(.89,0)], anal=[(.75,0),(.78,.08),(.86,.07),(.9,0)], tail=(.15,.12,.55), pect=.11, eye=.013),
}
BL = 0.84
rng = np.random.default_rng(11)
def noise(w, h, k, seed=0):
    r = np.random.default_rng(seed); a = Image.fromarray((r.random((max(2, h // k), max(2, w // k))) * 255).astype(np.uint8)); return np.asarray(a.resize((w, h), Image.BICUBIC), np.float32) / 255 - .5
def mix(a, b, t): t = np.clip(t, 0, 1)[..., None]; return a * (1 - t) + np.asarray(b, np.float32) * t
def paint(name, sp):
    u = np.linspace(0, 1, W)[None].repeat(HB, 0); s = 1 - u; v = np.linspace(0, 1, HB)[:, None].repeat(W, 1); n1, n2, n3 = noise(W, HB, 90, 1), noise(W, HB, 24, 2), noise(W, HB, 6, 3); vv = v + n1 * .06
    PAL = {'peixe_sol': ((.10,.15,.13), (.27,.33,.24), (.80,.52,.20)), 'perca': ((.16,.17,.07), (.62,.52,.16), (.88,.84,.70)), 'robalo': ((.10,.14,.07), (.36,.42,.22), (.88,.87,.76)), 'truta': ((.16,.21,.15), (.60,.63,.56), (.90,.89,.85)), 'bagre': ((.17,.19,.20), (.38,.41,.41), (.86,.85,.81)), 'lucio': ((.13,.16,.07), (.33,.37,.16), (.86,.83,.68))}[name]
    c = np.zeros((HB, W, 3), np.float32) + PAL[0]; c = mix(c, PAL[1], (vv - .12) / .3); c = mix(c, PAL[2], (vv - .56) / .26)
    if name == 'peixe_sol':
        for k in range(7): b = np.exp(-((s - .28 - k * .09 + n1 * .03) / .018) ** 2) * np.clip(1 - v / .75, 0, 1); c = mix(c, (.07,.11,.1), b * .6)
        c = mix(c, (.03,.03,.05), np.exp(-(((s - .245) / .022) ** 2 + ((v - .4) / .07) ** 2) ** 2) * .95); c = mix(c, (.2,.42,.6), np.exp(-((v - .62 - .06 * np.sin(s * 40)) / .03) ** 2) * (s < .22) * .75)
    if name == 'perca':
        for k in range(7): x = .25 + k * .108; b = np.exp(-((s - x + n1 * .03) / (.024 - .012 * v)) ** 2) * np.clip((.82 - v) / .22, 0, 1); c = mix(c, (.1,.13,.05), b * .85)
    if name == 'robalo':
        ln = np.exp(-((v - .46 + n2 * .11) / .055) ** 2) * np.clip(.55 + n2 * 2.4 + n1, 0, 1) * (s > .1); c = mix(c, (.06,.08,.04), ln * .9); c = mix(c, (.1,.13,.06), np.clip((n2 + n3 * .6 - .12) * 5, 0, 1) * np.clip((.4 - v) / .2, 0, 1) * .6)
    if name == 'truta': c = mix(c, (.80,.36,.38), np.exp(-((v - .47 + n1 * .05) / .085) ** 2) * .72 * np.clip(1.25 - np.abs(s - .5) * .8, 0, 1))
    if name in ('truta', 'bagre'):
        r = np.random.default_rng(5); sp_ = np.zeros((HB, W), np.float32); yy, xx = np.mgrid[0:HB, 0:W]
        for _ in range(420 if name == 'truta' else 60):
            cx, cy = r.random() * W * .92, r.random() ** (1.5 if name == 'truta' else 1) * HB * (.62 if name == 'truta' else .5); q = r.uniform(3, 6.2); x0, x1, y0, y1 = int(max(0, cx - 14)), int(min(W, cx + 14)), int(max(0, cy - 14)), int(min(HB, cy + 14)); sub = np.exp(-(((xx[y0:y1, x0:x1] - cx) ** 2 + (yy[y0:y1, x0:x1] - cy) ** 2) / q ** 2) ** 2); sp_[y0:y1, x0:x1] = np.maximum(sp_[y0:y1, x0:x1], sub)
        c = mix(c, (.06,.07,.06), sp_ * .85)
    if name == 'lucio':
        r = np.random.default_rng(8); yy, xx = np.mgrid[0:HB, 0:W]; m = np.zeros((HB, W), np.float32)
        for row in range(7):
            for k in range(24): cx = (k + .5 * (row % 2) + r.uniform(-.2, .2)) * W * .8 / 24; cy = HB * (.2 + row * .085) + r.uniform(-5, 5); a, b = r.uniform(9, 17), r.uniform(4.5, 7.5); m = np.maximum(m, np.exp(-(((xx - cx) / a) ** 2 + ((yy - cy) / b) ** 2) ** 2))
        c = mix(c, (.78,.74,.42), m * .8)
    # scales: rows of overlapping arcs, catching light on the free edge (none on the catfish or on the head)
    if name != 'bagre':
        kx, ky = {'lucio': (95, 38), 'truta': (120, 48)}.get(name, (64, 30)); a = s * kx; b = v * ky; b2 = b + .5 * (np.floor(a) % 2); fx, fy = a % 1, (b2 % 1) - .5; edge = np.abs(np.hypot(fx * .9, fy * 1.15) - .62); sc = np.exp(-(edge / .11) ** 2); body = np.clip((s - .24) / .05, 0, 1); c *= (1 - .20 * sc * body + .10 * (1 - fx) * body)[..., None]
    # head: gill cover, cheek sheen, mouth, eye
    g = np.exp(-((s - (.235 - .05 * ((v - .55) / .45) ** 2)) / .0065) ** 2) * (v > .16) * (v < .92); c = mix(c, c * .35, g); c = mix(c, (.75,.72,.55), np.exp(-(((s - .16) / .05) ** 2 + ((v - .56) / .16) ** 2)) * (.10 if name == 'bagre' else .28))
    ml = {'robalo': .13, 'lucio': .125, 'bagre': .055, 'truta': .085}.get(name, .055); mv = .56 + s / ml * .1; c = mix(c, (.12,.07,.05), np.exp(-((v - mv) / .012) ** 2) * (s < ml))
    ll = np.exp(-((v - (.36 + .06 * np.clip((s - .3) * 2, 0, 1))) / .006) ** 2) * (s > .26) * (.5 + .5 * np.sign(np.sin(s * 520))); c = mix(c, c * .55, ll * .7)
    c *= (1 + n3 * .10 + n2 * .10)[..., None]
    # fins
    fu = np.linspace(0, 1, W)[None].repeat(H - HB, 0); fv = np.linspace(0, 1, H - HB)[:, None].repeat(W, 1)
    fc = {'peixe_sol': (.24,.27,.2), 'perca': (.72,.40,.13), 'robalo': (.34,.38,.22), 'truta': (.56,.50,.42), 'bagre': (.33,.35,.35), 'lucio': (.56,.40,.18)}[name]; ray = .5 + .5 * np.cos(fu * W * 2 * np.pi / 13); f = np.zeros((H - HB, W, 3), np.float32) + fc; f *= (.72 + .38 * ray)[..., None]; f = mix(f, np.array(fc) * .35, np.clip(fv * 1.3 - .75, 0, 1))
    if name in ('lucio', 'truta'): f = mix(f, (.12,.1,.06), np.clip((noise(W, H - HB, 16, 9) - .14) * 7, 0, 1) * .8)
    img = np.vstack([c, f]); Image.fromarray((np.clip(img, 0, 1) * 255).astype(np.uint8)).save(f'{OUT}/{name}_d.png', optimize=True)
def build(name, sp):
    T, B, WD = (PC(*zip(*sp[k])) for k in ('top', 'bot', 'w')); V, U, I = [], [], []
    R, C = 34, 25; ss = np.linspace(0, 1, R) ** 1.15; z = lambda s: .5 - s * BL
    def add(P, uv, F): b = sum(len(x) for x in V); V.append(np.asarray(P, float)); U.append(np.asarray(uv, float)); I.append(np.asarray(F) + b)
    for side in (1, -1):
        th = np.linspace(0, np.pi, C); P, uv = [], []
        for s in ss:
            t, b, w = T(s), B(s), WD(s); cy, hy = (t + b) / 2, (t - b) / 2; ct, st = np.cos(th), np.sin(th); x = side * w * np.sign(st) * np.abs(st) ** .85; y = cy + hy * np.sign(ct) * np.abs(ct) ** .95
            for k in range(C): P.append((x[k], y[k], z(s))); uv.append((1 - s, .75 * k / (C - 1)))
        F = [];
        for i in range(R - 1):
            for k in range(C - 1): a, b_, c, d = i * C + k, i * C + k + 1, (i + 1) * C + k, (i + 1) * C + k + 1; F += [[a, b_, c], [b_, d, c]] if side > 0 else [[a, c, b_], [b_, c, d]]
        add(P, uv, F)
    def sheet(root, tip, n=14, m=4):
        """root, tip: functions 0..1 -> 3D; thin fin, both faces."""
        for fl in (0, 1):
            P, uv, F = [], [], []
            for i in range(n):
                a, b = np.array(root(i / (n - 1))), np.array(tip(i / (n - 1)))
                for j in range(m): q = j / (m - 1); P.append(a + (b - a) * q); uv.append((i / (n - 1), .76 + .23 * q))
            for i in range(n - 1):
                for j in range(m - 1): a, b, c, d = i * m + j, i * m + j + 1, (i + 1) * m + j, (i + 1) * m + j + 1; F += [[a, b, c], [b, d, c]] if fl else [[a, c, b], [b, c, d]]
            add(P, uv, F)
    def edge(pts, base, sg):
        f = PC(*zip(*pts)); a, b = pts[0][0], pts[-1][0]; r = lambda t: (0, base(a + (b - a) * t) - sg * .012, z(a + (b - a) * t)); return r, lambda t: (0.006 * np.sin(t * 9), base(a + (b - a) * t) + sg * max(0, f(a + (b - a) * t)) , z(a + (b - a) * t + .05 * f(a + (b - a) * t) * 8))
    sheet(*edge(sp['dorsal'], T, 1), n=26); sheet(*edge(sp['anal'], B, -1), n=14)
    if 'adipose' in sp: a = sp['adipose']; sheet(lambda t: (0, T(a + .04 * t) - .006, z(a + .04 * t)), lambda t: (0, T(a) + .035 * np.sin(np.pi * min(1, t + .1)), z(a + .035 + .035 * t)), n=6)
    L, hh, fork = sp['tail']
    def tr(t): return (0, (T(1) - .004) * (1 - t) + (B(1) + .004) * t, z(1) + .006)
    def tt(t): q = 2 * t - 1; return (0.008 * np.sin(q * 5), -hh * q * (1 - .12 * (1 - abs(q))), z(1) - L * (1 - fork * (1 - abs(q) ** 1.3)) + .02 * abs(q) ** 6)
    sheet(tr, tt, n=21, m=6)
    for e in (1, -1):
        sz = sp['pect']; s0 = .27; y0 = (T(s0) * .3 + B(s0) * .7); w = WD(s0) * .92
        sheet(lambda t: (e * w, y0 + .018 - .036 * t, z(s0)), lambda t: (e * (w + sz * .42), y0 + .02 - sz * (.05 + .62 * t), z(s0) - sz * (1 - .35 * t * t)), n=8)
        s1 = .47 if name in ('truta', 'lucio', 'bagre') else .32; sheet(lambda t: (e * WD(s1) * .35, B(s1 + .05 * t) + .008, z(s1 + .05 * t)), lambda t: (e * WD(s1) * .8, B(s1) - sz * .5 * (1 - .4 * t), z(s1 + .05 + .05 * t)), n=6)
        if sp.get('barbels'):
            for (s2, yk, ln, dr) in ((.02, .1, .2, .10), (.045, -.6, .1, .09), (.05, -.9, .08, .07)): sheet(lambda t: (e * WD(s2) * .9, (T(s2) if yk > 0 else B(s2)) * abs(yk) + .007 * t, z(s2)), lambda t: (e * (WD(s2) + ln * .8), B(s2) - dr + .006 * t, z(s2) - ln * .5 + .002 * t), n=2, m=6)
    nb = sum(len(x) for x in V)
    # eyes
    EV, EU, EI = [], [], []; r = sp['eye']; se = {'lucio': .15, 'bagre': .1, 'robalo': .105}.get(name, .095); ye = T(se) * .45 + (.0 if name != 'bagre' else .01)
    for e in (1, -1):
        c = np.array([e * (WD(se) * .86), ye, z(se)]); b = len(EV); n, m = 9, 14
        for i in range(n):
            p = i / (n - 1) * np.pi / 2
            for k in range(m + 1): q = k / m * 2 * np.pi; EV.append(c + r * np.array([e * np.cos(p) * .55, np.sin(p) * np.cos(q), np.sin(p) * np.sin(q)])); EU.append((.5 + .5 * np.sin(p) * np.cos(q), .5 + .5 * np.sin(p) * np.sin(q)))
        for i in range(n - 1):
            for k in range(m): a, b_, c_, d = b + i * (m + 1) + k, b + i * (m + 1) + k + 1, b + (i + 1) * (m + 1) + k, b + (i + 1) * (m + 1) + k + 1; EI += [[a, c_, b_], [b_, c_, d]] if e > 0 else [[a, b_, c_], [b_, d, c_]]
    P = np.vstack(V + [np.array(EV)]); UV = np.vstack(U + [np.array(EU)]); F0 = np.vstack(I); F1 = np.array(EI) + nb
    # winding: Unity is clockwise from outside; check on the body
    def fix(F):
        fn = np.cross(P[F[:, 1]] - P[F[:, 0]], P[F[:, 2]] - P[F[:, 0]]); return fn
    nbody = 2 * (R - 1) * (C - 1) * 2; cen = P[F0[:nbody]].mean(1); ax = np.stack([0 * cen[:, 0], (T(np.clip((.5 - cen[:, 2]) / BL, 0, 1)) + B(np.clip((.5 - cen[:, 2]) / BL, 0, 1))) / 2, cen[:, 2]], 1); o = (fix(F0[:nbody]) * (cen - ax)).sum(1)
    half = nbody // 2
    for a, b in ((0, half), (half, nbody)):
        if o[a:b].sum() < 0: F0[a:b] = F0[a:b][:, ::-1]
    m2 = len(F1) // 2
    for a, b, e in ((0, m2, 1), (m2, 2 * m2, -1)):
        if (fix(F1[a:b])[:, 0] * e).sum() < 0: F1[a:b] = F1[a:b][:, ::-1]
    N = np.zeros_like(P)
    for F in (F0, F1): fn = fix(F); [np.add.at(N, F[:, k], fn) for k in range(3)]
    # weld the seam normals along back and belly
    key = np.round(P[:2 * R * C] * 1e5).astype(int); _, inv = np.unique(key, axis=0, return_inverse=True); inv = inv.ravel(); acc = np.zeros((inv.max() + 1, 3)); np.add.at(acc, inv, N[:2 * R * C]); N[:2 * R * C] = acc[inv]; N /= np.linalg.norm(N, axis=1, keepdims=True) + 1e-12
    UV = UV.copy(); UV[:nb, 1] = 1 - UV[:nb, 1]
    return P, N, UV, F0, F1
blob = bytearray(b'TLCM') + struct.pack('<ii', 1, len(SP)); M = {}
for name, sp in SP.items():
    paint(name, sp); P, N, UV, F0, F1 = M[name] = build(name, sp); nm = name.encode(); blob += struct.pack('<i', len(nm)) + nm + struct.pack('<i', len(P)) + P.astype('<f4').tobytes() + N.astype('<f4').tobytes() + UV.astype('<f4').tobytes() + struct.pack('<i', 2)
    for mi, f in enumerate((F0, F1)): blob += struct.pack('<ii', mi, f.size) + f.astype('<u4').tobytes()
    print(name, len(P), 'v', len(F0) + len(F1), 't')
y, x = np.mgrid[0:64, 0:64] / 31.5 - 1; r = np.hypot(x, y); e = np.zeros((64, 64, 3)) + (.72, .58, .22); e[r > .8] = (.08, .07, .05); e[r < .48] = (.01, .01, .015); e[np.abs(r - .52) < .05] = (.85, .75, .4); Image.fromarray((e * 255).astype(np.uint8)).save(OUT + '/eye_d.png')
open(OUT + '/fish.bytes', 'wb').write(bytes(blob)); print(len(blob) // 1024, 'KB')
if len(sys.argv) > 2:
    S = 520; tiles = []; eye = np.asarray(Image.open(OUT + '/eye_d.png').convert('RGB'), float) / 255
    for name, (P, N, UV, F0, F1) in M.items():
        tex = np.asarray(Image.open(f'{OUT}/{name}_d.png').convert('RGB'), float) / 255; img = np.zeros((300, S, 3)) + [.55, .62, .66]; zb = np.full((300, S), 9e9); a = np.radians(68); Rm = np.array([[np.cos(a), 0, -np.sin(a)], [0, 1, 0], [np.sin(a), 0, np.cos(a)]]); Q = P @ Rm.T; NN = N @ Rm.T; X = S / 2 + Q[:, 0] * 480; Y = 150 - Q[:, 1] * 480; Z = Q[:, 2]; Ld = np.array([-.4, .75, -.55]); Ld /= np.linalg.norm(Ld)
        for F, tx in ((F0, tex), (F1, eye)):
            for t in F:
                xs, ys = X[t], Y[t]; den = (ys[1] - ys[2]) * (xs[0] - xs[2]) + (xs[2] - xs[1]) * (ys[0] - ys[2])
                if den <= 1e-9 and den >= -1e-9: continue
                # Unity front = clockwise on screen (y down here): keep only those
                if (xs[1] - xs[0]) * (ys[2] - ys[0]) - (xs[2] - xs[0]) * (ys[1] - ys[0]) <= 0: continue
                x0, x1, y0, y1 = int(max(0, xs.min())), int(min(S - 1, xs.max() + 1)), int(max(0, ys.min())), int(min(299, ys.max() + 1)); gx, gy = np.meshgrid(np.arange(x0, x1 + 1), np.arange(y0, y1 + 1)); l0 = ((ys[1] - ys[2]) * (gx - xs[2]) + (xs[2] - xs[1]) * (gy - ys[2])) / den; l1 = ((ys[2] - ys[0]) * (gx - xs[2]) + (xs[0] - xs[2]) * (gy - ys[2])) / den; l2 = 1 - l0 - l1; ok = (l0 >= -.001) & (l1 >= -.001) & (l2 >= -.001); d = l0 * Z[t[0]] + l1 * Z[t[1]] + l2 * Z[t[2]]; sub = zb[y0:y1 + 1, x0:x1 + 1]; ok &= d < sub
                if not ok.any(): continue
                sub[ok] = d[ok]; uv = l0[..., None] * UV[t[0]] + l1[..., None] * UV[t[1]] + l2[..., None] * UV[t[2]]; n = l0[..., None] * NN[t[0]] + l1[..., None] * NN[t[1]] + l2[..., None] * NN[t[2]]; h_, w_ = tx.shape[:2]; col = tx[np.clip(((1 - uv[..., 1]) * h_).astype(int), 0, h_ - 1), np.clip((uv[..., 0] * w_).astype(int), 0, w_ - 1)]; df = np.clip(n @ Ld, 0, 1); sh = (.42 + .7 * df)[..., None]; hv = Ld + [0, 0, -1]; hv = hv / np.linalg.norm(hv); spc = np.clip(n @ hv, 0, 1)[..., None] ** 40 * .5; img[y0:y1 + 1, x0:x1 + 1][ok] = (col * sh + spc)[ok]
        tiles.append(img)
    Image.fromarray((np.clip(np.vstack([np.hstack(tiles[:2]), np.hstack(tiles[2:4]), np.hstack(tiles[4:])]), 0, 1) * 255).astype(np.uint8)).save(sys.argv[2])
