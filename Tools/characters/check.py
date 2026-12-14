"""Offline preview of a built character: full body (3 views) + face neutral and with face pose units."""
import sys, os, struct, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import mhbase as M, render
from PIL import Image
R = os.path.abspath(os.path.join(os.path.dirname(__file__), '../../Assets/TheLastCounty/Resources/Characters')) + '/'

def units():
    f = open(R + 'Face/units.bytes', 'rb'); assert f.read(4) == b'TLFU'
    n = struct.unpack('<i', f.read(4))[0]; out = {}
    for _ in range(n):
        name = M._s(f); k = struct.unpack('<i', f.read(4))[0]
        out[name] = {M._s(f): struct.unpack('<4f', f.read(16)) for _ in range(k)}
    return out

def qmat(q):
    x, y, z, w = q
    return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])

def pose(c, rots):
    nb = len(c['bones']); W = [None] * nb; Pp = [None] * nb
    for i, (n, p, h) in enumerate(c['bones']):
        l = rots.get(n, np.eye(3)); h = np.array(h)
        if p < 0: W[i] = l; Pp[i] = h
        else: W[i] = W[p] @ l; Pp[i] = Pp[p] + W[p] @ (h - np.array(c['bones'][p][2]))
    out = np.zeros_like(c['P'])
    for k in range(4):
        bi = c['B'][:, k]; w = c['W'][:, k]
        for b in np.unique(bi):
            m = bi == b
            if not m.any(): continue
            v = (c['P'][m] - np.array(c['bones'][b][2])) @ W[b].T + Pp[b]
            out[m] += v * w[m, None]
    return out

def parts(c, P):
    ps = []
    for s in c['subs']:
        tex = None
        if s['tex']:
            p = R + 'Tex/' + s['tex'] + ('' if s['tex'].endswith('_d') else '_d') + '.png'
            if os.path.exists(p): tex = Image.open(p)
        col = s['col'][:3] if s['kind'] != 'body' else (1, 1, 1)
        if s['kind'] == 'eyes': tex = None; col = (0.85, 0.85, 0.85)
        ps.append((P, s['tris'], c['UV'], tex, col))
    return ps

if __name__ == '__main__':
    cid = sys.argv[1]; out = sys.argv[2]
    c = M.read_tlcc(R + 'Meshes/' + cid + '.bytes'); U = units()
    h = c['h']
    def unitrots(ws):
        r = {}
        for u, w in ws.items():
            for b, q in U[u].items():
                q = np.array(q); ang = 2 * np.arccos(np.clip(q[3], -1, 1)); ax = q[:3] / max(np.linalg.norm(q[:3]), 1e-9)
                a = ang * w; qq = np.concatenate([ax * np.sin(a / 2), [np.cos(a / 2)]])
                r[b] = r.get(b, np.eye(3)) @ qmat(qq)
        return r
    P0 = c['P']
    smile = pose(c, unitrots({'MouthLeftPullUp': 0.8, 'MouthRightPullUp': 0.8, 'LeftCheekUp': 0.5, 'RightCheekUp': 0.5}))
    angry = pose(c, unitrots({'LeftBrowDown': 1, 'RightBrowDown': 1, 'MouthLeftPullDown': 0.6, 'MouthRightPullDown': 0.6, 'NoseWrinkler': 0.5}))
    hc = np.array([0, h * 0.925, 0.02])
    ims = [render.render(parts(c, P0), yaw=y, W=280, H=520) for y in (20, 160)]
    ims += [render.render(parts(c, P), yaw=15, W=260, H=260, center=hc, height=0.3) for P in (P0, smile, angry)]
    sheet = Image.new('RGB', (560 + 780, 520), 'black')
    sheet.paste(ims[0], (0, 0)); sheet.paste(ims[1], (280, 0))
    for i in range(3): sheet.paste(ims[2 + i], (560 + i * 260, 0))
    sheet.save(out)
