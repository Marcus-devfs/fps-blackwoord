"""Rebuilds THE LAST COUNTY characters (Resources/Characters/Meshes/*.bytes) with real garment geometry, card hair,
eyebrows, photographic MakeHuman skin and the MakeHuman facial rig, on top of the existing bodies and skeletons.

Inputs (all CC0):
  --mh      makehumancommunity/makehuman checkout (base.obj, default rig, joints, weights, face pose units)
  --proxies HumanGenWeb data/ folder (MakeHuman system asset proxies: fitting data + textures, and skins)
  --orig    folder with the ORIGINAL TLCC files (the script never reads its own output)
Usage: python3 build_characters.py --mh MH --proxies HGW/data --orig ORIG [ids...]
"""
import sys, os, json, argparse, numpy as np
from PIL import Image, ImageFilter
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import mhbase as M, shape as SH, skin_maps as SM
from outfits import OUTFITS, SKIN

ap = argparse.ArgumentParser(); ap.add_argument('--mh'); ap.add_argument('--proxies'); ap.add_argument('--orig'); ap.add_argument('--out', help='output Characters folder (default: the project)'); ap.add_argument('ids', nargs='*')
A = ap.parse_args()
ROOT = os.path.abspath(A.out or os.path.join(os.path.dirname(__file__), '../../Assets/TheLastCounty/Resources/Characters'))
for _d in ('/Meshes', '/Tex', '/Face'): os.makedirs(ROOT + _d, exist_ok=True)
MESH, TEX = ROOT + '/Meshes/', ROOT + '/Tex/'
MHD = A.mh + '/makehuman/data/'
baseV, baseUV, faces = M.load_base(MHD + '3dobjs/base.obj')
skel = json.load(open(MHD + 'rigs/default.mhskel'))
SH.init(A.mh)
mhw = json.load(open(MHD + 'rigs/default_weights.mhw'))['weights']

# ---------------- face rig: bones under the head, minus eyes/lids/tongue (lids come from the runtime FaceRig) ----------------
B = skel['bones']
def parent(n): return B[n].get('parent')
def under_head(n):
    p = parent(n)
    while p:
        if p == 'head': return True
        p = parent(p)
    return False
FACE = [n for n in B if under_head(n) and n not in ('jaw', 'eye.L', 'eye.R') and not n.startswith('tongue') and not n.startswith('orbicularis03') and not n.startswith('orbicularis04')]
def depth(n):
    d = 0
    while parent(n): n = parent(n); d += 1
    return d
FACE.sort(key=lambda n: (depth(n), n))

# BVH face pose units -> per-bone local rotations in our (identity-rest, Unity) convention
def load_units(mode='local'):
    lines = open(MHD + 'poseunits/face-poseunits.bvh').read().split('\n')
    joints, chans, stack, i = [], [], [], 0
    while not lines[i].strip().startswith('MOTION'):
        t = lines[i].split()
        if t and t[0] in ('ROOT', 'JOINT'): joints.append(t[1]); stack.append(t[1])
        elif t and t[0] == 'CHANNELS': chans.append((joints[-1], t[2:]))
        elif t and t[0] == 'End': stack.append(None)
        elif t and t[0] == '}': stack.pop()
        i += 1
    frames = [list(map(float, l.split())) for l in lines[i + 3:] if l.strip()]
    names = json.load(open(MHD + 'poseunits/face-poseunits.json'))['framemapping']
    C = np.array([[-1, 0, 0], [0, 0, 1], [0, -1, 0]], float)   # bvh (z-up) -> unity (y-up, x mirrored)
    def rx(a): c, s = np.cos(a), np.sin(a); return np.array([[1, 0, 0], [0, c, -s], [0, s, c]])
    def ry(a): c, s = np.cos(a), np.sin(a); return np.array([[c, 0, s], [0, 1, 0], [-s, 0, c]])
    def rz(a): c, s = np.cos(a), np.sin(a); return np.array([[c, -s, 0], [s, c, 0], [0, 0, 1]])
    R = {'Xrotation': rx, 'Yrotation': ry, 'Zrotation': rz}
    units = {}
    for fi, name in enumerate(names):
        if fi == 0 or fi >= len(frames): continue
        f, k, per = frames[fi], 0, {}
        for j, ch in chans:
            Rm = np.eye(3)
            for c in ch:
                v = f[k]; k += 1
                if c in R: Rm = Rm @ R[c](np.radians(v))
            if (j in FACE or j == 'jaw'):
                if mode == 'zup': Ru = C @ Rm @ C.T
                elif mode == 'yup': Ru = MX @ Rm @ MX
                else:
                    Rr = rest_rot(j); Ru = MX @ (Rr @ Rm @ Rr.T) @ MX
                ang = np.degrees(np.arccos(np.clip((np.trace(Ru) - 1) / 2, -1, 1)))
                if ang > 0.05: per[j] = mat2quat(Ru)
        if per: units[name] = per
    return units
MX = np.diag([-1.0, 1.0, 1.0])
def jpos(name): return baseV[skel['joints'][name]].mean(0)
def rest_rot(n):
    b = B[n]; h, t = jpos(b['head']), jpos(b['tail'])
    planes = b['rotation_plane'] if isinstance(b['rotation_plane'], list) else [b['rotation_plane']]
    nrm = np.zeros(3)
    for pl in planes:
        j1, j2, j3 = skel['planes'][pl]; p1, p2, p3 = jpos(j1), jpos(j2), jpos(j3)
        pv = (p2 - p1) / np.linalg.norm(p2 - p1); yv = (p3 - p2) / np.linalg.norm(p3 - p2)
        c = np.cross(yv, pv); nrm += c / max(np.linalg.norm(c), 1e-9)
    y = (t - h) / np.linalg.norm(t - h); nrm /= max(np.linalg.norm(nrm), 1e-9)
    z = np.cross(nrm, y); z /= np.linalg.norm(z); x = np.cross(y, z); x /= np.linalg.norm(x)
    return np.stack([x, y, z], 1)
def mat2quat(m):
    w = np.sqrt(max(0, 1 + m[0, 0] + m[1, 1] + m[2, 2])) / 2
    x = np.sqrt(max(0, 1 + m[0, 0] - m[1, 1] - m[2, 2])) / 2
    y = np.sqrt(max(0, 1 - m[0, 0] + m[1, 1] - m[2, 2])) / 2
    z = np.sqrt(max(0, 1 - m[0, 0] - m[1, 1] + m[2, 2])) / 2
    x = np.copysign(x, m[2, 1] - m[1, 2]); y = np.copysign(y, m[0, 2] - m[2, 0]); z = np.copysign(z, m[1, 0] - m[0, 1])
    return (x, y, z, w)

def write_units(units):
    """Resources/Characters/Face/units.bytes + expressions.json (MakeHuman expression presets as unit weights)"""
    import struct
    os.makedirs(ROOT + '/Face', exist_ok=True)
    with open(ROOT + '/Face/units.bytes', 'wb') as f:
        f.write(b'TLFU'); f.write(struct.pack('<i', len(units)))
        for name, per in units.items():
            M._ws(f, name); f.write(struct.pack('<i', len(per)))
            for b, q in per.items(): M._ws(f, b); f.write(struct.pack('<4f', *q))
    return units

# ---------------- texture helpers ----------------
def load_rgba(p): return np.asarray(Image.open(p).convert('RGBA'), dtype=np.float64) / 255.0
def save(arr, name, size=None, rgb=False):
    im = Image.fromarray((np.clip(arr, 0, 1) * 255).astype(np.uint8))
    if rgb: im = im.convert('RGB')
    if size and im.size[0] > size: im = im.resize((size, size), Image.LANCZOS)
    im.save(TEX + name + '.png', optimize=True)

def raster_uv(tris, uv, vals, size):
    """Rasterises per-vertex scalar vals over the UV layout -> (size,size) image (max blend)."""
    out = np.zeros((size, size))
    X = uv[:, 0] * size; Y = (1 - uv[:, 1]) * size
    for a, b, c in tris:
        va, vb, vc = vals[a], vals[b], vals[c]
        if va <= 0 and vb <= 0 and vc <= 0: continue
        x0, y0, x1, y1, x2, y2 = X[a], Y[a], X[b], Y[b], X[c], Y[c]
        den = (y1 - y2) * (x0 - x2) + (x2 - x1) * (y0 - y2)
        if abs(den) < 1e-9: continue
        mnx, mxx = int(max(0, np.floor(min(x0, x1, x2)))), int(min(size - 1, np.ceil(max(x0, x1, x2))))
        mny, mxy = int(max(0, np.floor(min(y0, y1, y2)))), int(min(size - 1, np.ceil(max(y0, y1, y2))))
        if mnx > mxx or mny > mxy: continue
        gx, gy = np.meshgrid(np.arange(mnx, mxx + 1) + .5, np.arange(mny, mxy + 1) + .5)
        l0 = ((y1 - y2) * (gx - x2) + (x2 - x1) * (gy - y2)) / den
        l1 = ((y2 - y0) * (gx - x2) + (x0 - x2) * (gy - y2)) / den
        l2 = 1 - l0 - l1
        m = (l0 >= -0.02) & (l1 >= -0.02) & (l2 >= -0.02)
        v = l0 * va + l1 * vb + l2 * vc
        sub = out[mny:mxy + 1, mnx:mxx + 1]
        sub[m] = np.maximum(sub[m], v[m])
    return out

def hsv_sat(rgb):
    mx = rgb.max(-1); mn = rgb.min(-1); return np.where(mx > 1e-4, (mx - mn) / np.maximum(mx, 1e-4), 0)

def inpaint(img, mask, it=40):
    """fills masked pixels from their neighbours (iterative dilation)"""
    img = img.copy(); m = mask.copy()
    for _ in range(it):
        if not m.any(): break
        acc = np.zeros_like(img); cnt = np.zeros(m.shape)
        for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1), (2, 0), (-2, 0), (0, 2), (0, -2)):
            sh = np.roll(np.roll(img, dy, 0), dx, 1); sm = ~np.roll(np.roll(m, dy, 0), dx, 1)
            acc += sh * sm[..., None]; cnt += sm
        fill = m & (cnt > 0)
        img[fill] = acc[fill] / cnt[fill][:, None]; m = m & ~fill
    return img

# ---------------- shared skin relief / gloss per MakeHuman skin (reference bodies keep it independent of build order)
_SKN = {}
def skin_maps(skin_name):
    name = 'skn_' + skin_name
    if name in _SKN or (os.path.exists(TEX + name + '_n.png') and not os.environ.get('TLC_SKN_REBUILD')): return name
    male = '_male' in skin_name
    age = 'old' if skin_name.startswith('old') else 'mid' if skin_name.startswith('middle') else 'young'
    ref = M.read_tlcc(os.path.join(A.orig, 'hank.bytes' if male else 'ruth.bytes'))
    alb = load_rgba(os.path.join(A.proxies, 'skins', skin_name + '.jpg'))[..., :3]
    alb = np.asarray(Image.fromarray((alb * 255).astype(np.uint8)).resize((2048, 2048), Image.LANCZOS), dtype=np.float64) / 255
    nrm, msk = SM.shared_maps(dict(P=ref['P'], UV=ref['UV'], tris=ref['subs'][0]['tris'], bones=ref['bones'], names=[b[0] for b in ref['bones']]),
                              2048, age, male, alb)
    Image.fromarray(nrm, 'RGB').save(TEX + name + '_n.png', optimize=True)
    Image.fromarray(msk, 'RGBA').resize((1024, 1024), Image.LANCZOS).save(TEX + name + '_m.png', optimize=True)
    print('  shared skin maps', name)
    _SKN[name] = 1
    return name

# ---------------- per character ----------------
def build(cid, units):
    spec = OUTFITS[cid]
    ch = M.read_tlcc(os.path.join(A.orig, spec.get('base', cid) + '.bytes'))
    f = M.Fitter(baseV, baseUV, faces, ch)
    import outfits as OF
    SH.apply(f, ch, baseV, skel, dict(spec.get('shape') or OF.face_spec(cid), **OF.body_spec(cid)))
    old_bones = [b[0] for b in ch['bones']]
    # skeleton: existing bones + MakeHuman face bones (heads from the rig's joint vertex groups, in character space)
    names = old_bones + FACE
    idx = {n: i for i, n in enumerate(names)}
    heads = [tuple(b[2]) for b in ch['bones']]
    bones = [list(b) for b in ch['bones']]
    for n in FACE:
        j = skel['joints'][B[n]['head']]
        h = f.P[j].mean(0)
        p = parent(n)
        bones.append([n, idx[p], tuple(h)])
    nb = len(bones)
    # dense weights over the new skeleton for every base vertex: keep the existing ones, replace the head region with
    # MakeHuman's own weights (face bones included); bones we lack map to their nearest kept ancestor
    Wd = np.zeros((len(baseV), nb)); Wd[:, :len(old_bones)] = f.Wd
    def keep_anc(n):
        while n not in idx: n = parent(n)
        return idx[n]
    Wmh = np.zeros((len(baseV), nb))
    for bn, lst in mhw.items():
        if bn not in B: continue
        k = keep_anc(bn)
        a = np.array(lst)
        np.add.at(Wmh, (a[:, 0].astype(int), np.full(len(a), k)), a[:, 1])
    headset = [idx[n] for n in FACE] + [idx['jaw'], idx['head']] + [idx[n] for n in ('eye.L', 'eye.R') if n in idx]
    region = Wmh[:, headset].sum(1) > 0.5 * np.maximum(Wmh.sum(1), 1e-9)
    region &= Wmh.sum(1) > 0
    if os.environ.get('TLC_MHW'):
        region = Wmh.sum(1) > 0      # experiment: MakeHuman's own weight painting over the whole body
    Wd[region] = Wmh[region] / Wmh[region].sum(1, keepdims=True)
    f.Wd = Wd

    P, N, UV = ch['P'].copy(), ch['N'].copy(), ch['UV'].copy()
    Bi, Bw = ch['B'].copy(), ch['W'].copy()
    # re-weight body vertices of the head region
    tl = np.where(f.tl2base >= 0)[0]
    rb = tl[region[f.tl2base[tl]]]
    bi, bw = M.top4(Wd[f.tl2base[rb]]); Bi[rb] = bi; Bw[rb] = bw
    verts = dict(P=[P], N=[N], UV=[UV], B=[Bi], W=[Bw]); nv = len(P)
    subs = []
    body = ch['subs'][0]
    hide = set()

    def add_proxy(kind, name, offset):
        nonlocal nv
        d = json.load(open(os.path.join(A.proxies, 'proxies', kind, name + '.json')))
        pos, Wp = f.fit_proxy(d)
        for a, b in zip(d['hide'][::2], d['hide'][1::2]): hide.update(range(a, b + 1))
        mp = np.array(d['map']); q = np.array(d['quads']).reshape(-1, 4)
        T = np.concatenate([q[:, [0, 1, 2]], q[:, [0, 2, 3]]])
        T = T[(T[:, 0] != T[:, 1]) & (T[:, 1] != T[:, 2]) & (T[:, 0] != T[:, 2])]
        T = T[:, [0, 2, 1]]   # mirrored space flips winding
        Pp = pos[mp]
        # smooth normals (area weighted) over fit-vertex identity so seams stay closed
        Nf = np.zeros_like(pos)
        fn = np.cross(Pp[T[:, 1]] - Pp[T[:, 0]], Pp[T[:, 2]] - Pp[T[:, 0]])
        for c in range(3): np.add.at(Nf, mp[T[:, c]], fn)
        Nf /= np.maximum(np.linalg.norm(Nf, axis=1, keepdims=True), 1e-9)
        Np = Nf[mp]
        Pp = Pp + Np * offset
        bi, bw = M.top4(Wp[mp])
        uv = np.array(d['uv']).reshape(-1, 2)
        verts['P'].append(Pp); verts['N'].append(Np); verts['UV'].append(uv); verts['B'].append(bi); verts['W'].append(bw)
        T = T + nv; nv += len(Pp)
        return d, T, mp, Pp, Wp[mp]

    # --- garments
    garments = []
    for gi, g in enumerate(spec['clothes']):
        name = g[0]; tints = g[1] if len(g) > 1 else None
        d, T, mp, Pp, Wv = add_proxy('clothes', name, 0.0025 + 0.0015 * gi)
        src = load_rgba(os.path.join(A.proxies, 'proxies', 'clothes', name + '.webp'))
        size = 1024 if src.shape[0] >= 1024 else src.shape[0]
        src = np.asarray(Image.fromarray((src * 255).astype(np.uint8)).resize((size, size), Image.LANCZOS), dtype=np.float64) / 255
        rgb = src[..., :3]
        if g[0] in ('female_casualsuit01', 'female_casualsuit02', 'male_casualsuit02', 'male_casualsuit04', 'male_casualsuit06'):
            # remove the MakeHuman logo print (saturated orange / white on the chest)
            sat = hsv_sat(rgb); hue_or = (rgb[..., 0] > rgb[..., 2] + 0.15) & (rgb[..., 0] > 0.35)
            logo = (sat > 0.45) & hue_or
            logo = np.asarray(Image.fromarray(logo.astype(np.uint8) * 255).filter(ImageFilter.MaxFilter(7))) > 0
            rgb = inpaint(rgb, logo, 80)
            # the grey ring around the logo: thin pixels much less saturated than the cloth around them
            sat = hsv_sat(rgb)
            bs = np.asarray(Image.fromarray((sat * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(size / 80)), dtype=np.float64) / 255
            ring = (sat < bs - 0.18) & (bs > 0.38) & (rgb.max(2) > 0.25)
            ring = np.asarray(Image.fromarray(ring.astype(np.uint8) * 255).filter(ImageFilter.MaxFilter(5))) > 0
            rgb = inpaint(rgb, ring, 60)
        if tints:
            # regions by connected piece: big pieces low on the body = bottom, big upper pieces = top, small ones keep their colour
            T0 = T - (nv - len(Pp))
            uvv = verts['UV'][-1]
            par = np.arange(len(Pp))
            def find(x):
                while par[x] != x: par[x] = par[par[x]]; x = par[x]
                return x
            fitid = mp
            first = {}
            for rv, fv in enumerate(fitid):
                if fv in first: par[find(rv)] = find(first[fv])
                else: first[fv] = rv
            for t in T0:
                ra, rb_, rc = find(t[0]), find(t[1]), find(t[2]); par[rb_] = ra; par[find(rc)] = ra
            comp = np.array([find(x) for x in range(len(Pp))])
            labels = np.zeros(len(Pp))   # 0 keep, 1 top, 2 bottom
            for cpt in np.unique(comp):
                m_ = comp == cpt
                if m_.sum() < 0.04 * len(Pp): continue
                labels[m_] = 2 if Pp[m_, 1].mean() < 0.58 * ch['h'] else 1
            size_ = size
            topm = raster_uv(T0, uvv, (labels == 1).astype(float), size_) > 0.5
            botm = raster_uv(T0, uvv, (labels == 2).astype(float), size_) > 0.5
            grow = lambda z: np.asarray(Image.fromarray(z.astype(np.uint8) * 255).filter(ImageFilter.MaxFilter(5))) > 0
            topm, bottom = grow(topm), grow(botm)
            covered = topm | bottom
            topm &= ~bottom
            lum = rgb @ np.array([0.3, 0.59, 0.11])
            for reg, col in (('top', tints[0]), ('bottom', tints[1] if len(tints) > 1 else None)):
                if col is None: continue
                m = bottom if reg == 'bottom' else topm
                if not m.any(): continue
                mean = np.median(lum[m]) + 1e-4
                detail = np.clip(lum / mean, 0, 2.2) ** 0.85
                new = np.array(col)[None, None, :] * detail[..., None]
                rgb = np.where(m[..., None], new, rgb)
        out = np.concatenate([rgb, src[..., 3:4]], -1)
        tname = '%s_c%d_d' % (cid, gi)
        save(out[..., :3], tname, rgb=True)
        ntex = ''
        nsrc = os.path.join(A.proxies, 'proxies', 'clothes', name + '_normal.webp')
        if d.get('normal') and os.path.exists(nsrc):
            ntex = 'clo_' + name + '_n'
            if not os.path.exists(TEX + ntex + '.png'):
                Image.open(nsrc).convert('RGB').resize((min(1024, size), min(1024, size)), Image.LANCZOS).save(TEX + ntex + '.png', optimize=True)
        alpha_needed = (src[..., 3] < 0.5).mean() > 0.002 and name.startswith('fedora') is False
        subs.append(dict(kind='cloth', tex=tname, ntex=ntex, mtex='', col=(1, 1, 1, 1), sm=g[2] if len(g) > 2 else 0.25, me=0.0, fl=0 | (1 if name.startswith('fedora') else 0), em=(0, 0, 0), tris=T))

    # --- hair (shared grey card texture, tinted per character), eyebrows
    hair_mask_verts = None
    for kind, name, col, off in ([('hair', spec['hair'], spec['hair_col'], 0.0015)] if spec.get('hair') else []) + [('eyebrows', spec.get('brows', 'eyebrow001'), spec.get('brow_col', spec['hair_col']), 0.0006)]:
        d, T, mp, Pp, Wv = add_proxy(kind, name, off)
        tname = 'hp_' + name + '_d'
        if not os.path.exists(TEX + tname + '.png'):
            im = load_rgba(os.path.join(A.proxies, 'proxies', kind, name + '.webp'))
            lum = im[..., :3] @ np.array([0.3, 0.59, 0.11]); a = im[..., 3]
            mean = np.median(lum[a > 0.5]) + 1e-4
            g = np.clip(lum / mean * 0.62, 0, 1)
            out = np.stack([g, g, g, a], -1)
            sz = min(1024, im.shape[0]) if kind == 'hair' else min(256, im.shape[0])
            Image.fromarray((out * 255).astype(np.uint8), 'RGBA').resize((sz, sz), Image.LANCZOS).save(TEX + tname + '.png', optimize=True)
        k = 'hair' if kind == 'hair' else 'brows'
        subs.append(dict(kind=k, tex=tname, ntex='', mtex='', col=tuple(np.array(col) / 0.62) + (1,), sm=0.32 if kind == 'hair' else 0.1, me=0.0, fl=1 | 8, em=(0, 0, 0), tris=T))
        if kind == 'hair': hair_mask_verts = Pp

    # --- eyelashes (alpha strands, lids still rigged at runtime by kind 'lashes') and teeth with gums
    for kind, name, k, col, fl, sz in (('eyelashes', spec.get('lashes', 'eyelashes01'), 'lashes', spec.get('lash_col', (0.05, 0.04, 0.035)), 1 | 8, 512),
                                       ('teeth', 'teeth_base', 'teeth', (1, 1, 1), 0, 512)):
        d, T, mp, Pp, Wv = add_proxy(kind, name, 0.0)
        tname = 'hp_' + name + '_d'
        if not os.path.exists(TEX + tname + '.png'):
            im = Image.open(os.path.join(A.proxies, 'proxies', kind, name + '.webp')).convert('RGBA')
            if kind == 'eyelashes':
                a_ = np.asarray(im, dtype=np.float64)[..., 3] / 255
                im = Image.fromarray((np.dstack([np.ones_like(a_)] * 3 + [a_]) * 255).astype(np.uint8), 'RGBA')
            else:
                im = im.convert('RGB')
            im.resize((sz, sz), Image.LANCZOS).save(TEX + tname + '.png', optimize=True)
        subs.append(dict(kind=k, tex=tname, ntex='', mtex='', col=tuple(col) + (1,), sm=0.2 if k == 'lashes' else 0.55, me=0.0, fl=fl, em=(0, 0, 0), tris=T))

    # --- body: hide covered faces, new skin texture (tone matched, scalp under the hair, beard/stubble)
    bt = body['tris']
    hv = np.array([(f.tl2base[v] in hide) if f.tl2base[v] >= 0 else False for v in range(len(P))])
    keep = hv[bt].sum(1) < 2
    skin = load_rgba(os.path.join(A.proxies, 'skins', SKIN[cid][0] + '.jpg'))[..., :3]
    skin = np.asarray(Image.fromarray((skin * 255).astype(np.uint8)).resize((2048, 2048), Image.LANCZOS), dtype=np.float64) / 255
    h = ch['h']
    bv = np.unique(bt)
    cheek = bv[(P[bv, 1] > h * 0.87) & (P[bv, 1] < h * 0.95) & (P[bv, 2] > 0.05)]
    if len(cheek):
        cu = UV[cheek]; px = skin[((1 - cu[:, 1]) * 2047).astype(int), (cu[:, 0] * 2047).astype(int)].mean(0)
        target = np.array(SKIN[cid][1])
        gain = np.clip((target / np.maximum(px, 1e-3)), 0.4, 1.8) ** 0.9
        print('  skin', np.round(px, 2), 'gain', np.round(gain, 2))
        skin = np.clip(skin * gain, 0, 1)
    head_y = P[bv, 1]
    if hair_mask_verts is not None:
        # body verts close to (under) the hair -> scalp tint
        hd, hi = M.knn(hair_mask_verts, P[bv], 1)
        eye = np.array(bones[old_bones.index('eye.L')][2])
        # soft hairline: fades in over ~2 cm above the brows instead of a hard painted edge
        above = np.maximum(np.clip((P[bv, 1] - eye[1] - 0.035) / 0.025, 0, 1),
                           np.clip((eye[2] - 0.06 - P[bv, 2]) / 0.03, 0, 1) * np.clip((P[bv, 1] - eye[1] + 0.07) / 0.03, 0, 1))
        sc = np.zeros(len(P)); sc[bv] = np.clip(1 - (hd[:, 0] - 0.006) / 0.016, 0, 1) * above
        m = raster_uv(bt, UV, sc, 2048)
        m = np.asarray(Image.fromarray((m * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(6)), dtype=np.float64)[..., None] / 255
        hc = np.array(spec['hair_col'])
        skin = skin * (1 - 0.8 * m) + (skin * 0.4 + 0.6 * hc) * 0.8 * m
    skin_name = SKIN[cid][0]
    male = '_male' in skin_name
    age = 'old' if skin_name.startswith('old') else 'mid' if skin_name.startswith('middle') else 'young'
    face = SM.Face(bones, [b[0] for b in bones])
    skin = SM.albedo_pass(skin, face, P, UV, bt, 2048, male, age, spec.get('beard', 0.0),
                          spec.get('beard_col', spec['hair_col']), sum(map(ord, cid)))
    save(skin, cid + '_d', rgb=True)
    skn = skin_maps(skin_name)
    subs.insert(0, dict(body, tris=bt[keep], tex=cid + '_d', ntex=skn + '_n', mtex=skn + '_m'))
    for s in ch['subs'][1:]:
        if s['kind'] == 'eyes': subs.append(dict(s, tex=spec.get('eyes', s['tex']), em=(0, 0, 0), fl=s['fl'] & ~2))
        elif s['kind'] in ('teeth', 'lashes'): pass   # replaced by the MakeHuman proxies (alpha lashes, textured teeth and gums)
        elif s['kind'] == 'hat' and spec.get('keep_hat'):
            s2 = dict(s); subs.append(s2)
            # nudge the old hat out a little so the new hair stays inside it
            hv_ = np.unique(s['tris']); c = P[hv_].mean(0); c[1] -= 0.06
            verts['P'][0][hv_] = c + (P[hv_] - c) * 1.04
    out = dict(ver=ch['ver'], h=ch['h'], bones=bones,
               P=np.concatenate(verts['P']), N=np.concatenate(verts['N']), UV=np.concatenate(verts['UV']),
               B=np.concatenate(verts['B']), W=np.concatenate(verts['W']), subs=subs)
    M.write_tlcc(MESH + cid + '.bytes', out)
    print(cid, 'verts', len(out['P']), 'bones', nb, 'hidden', (~keep).sum(), 'miss', f.miss)
    return out

if __name__ == '__main__':
    units = write_units(load_units(os.environ.get('UNITMODE', 'zup')))
    print('face units', len(units), 'face bones', len(FACE))
    if A.ids == ['units']: sys.exit(0)
    for cid in (A.ids or list(OUTFITS)):
        build(cid, units)
