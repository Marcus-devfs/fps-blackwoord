"""Poses a TLCC character with the game's own clips (Resources/Characters/Anim/*.bytes), the way HumanAnimator does:
local bone rotations over an identity rest, root offset in hip heights, linear blend skinning with 4 weights.
Used by the offline renders to judge deformation (shoulders, elbows, knees, hips) in real motion."""
import os, struct, numpy as np

ANIM = os.path.abspath(os.path.join(os.path.dirname(__file__), '../../Assets/TheLastCounty/Resources/Characters/Anim')) + '/'

def read_clip(name):
    b = open(ANIM + name + '.bytes', 'rb').read(); assert b[:4] == b'TLCA'
    ver, nb, nf, fps, fl, sp = struct.unpack('<iiifif', b[4:28]); o = 28
    root = np.zeros((nf, 3)); rot = np.zeros((nf, nb, 4))
    for f in range(nf):
        root[f] = struct.unpack('<3f', b[o:o + 12]); o += 12
        rot[f] = np.frombuffer(b[o:o + 8 * nb], dtype='<i2').reshape(nb, 4) / 32767.; o += 8 * nb
    return dict(nb=nb, nf=nf, fps=fps, root=root, rot=rot)

def qmat(q):
    q = np.asarray(q, float); q = q / np.linalg.norm(q); x, y, z, w = q
    return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
                     [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                     [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])

def axis(ax, deg):
    ax = np.asarray(ax, float); ax /= np.linalg.norm(ax); a = np.radians(deg)
    K = np.array([[0, -ax[2], ax[1]], [ax[2], 0, -ax[0]], [-ax[1], ax[0], 0]])
    return np.eye(3) + np.sin(a) * K + (1 - np.cos(a)) * K @ K

def local_rots(ch, clip=None, t=0.0, extra=None):
    """-> list of local 3x3 rotations per bone, root offset (metres)"""
    nb = len(ch['bones']); L = [np.eye(3)] * nb; ro = np.zeros(3)
    if clip:
        c = read_clip(clip); x = (t % 1.0) * c['nf']; f0 = int(x) % c['nf']
        for j in range(min(c['nb'], nb)): L[j] = qmat(c['rot'][f0, j])
        ro = c['root'][f0] * ch['bones'][0][2][1]
    names = [b[0] for b in ch['bones']]
    for n, R in (extra or {}).items():
        if n in names: i = names.index(n); L[i] = L[i] @ R
    return L, ro

def skin(ch, L, ro):
    bones = ch['bones']; nb = len(bones)
    W = [None] * nb; Pp = [None] * nb
    for i, (n, p, h) in enumerate(bones):
        h = np.array(h)
        if p < 0: W[i] = L[i]; Pp[i] = h + ro
        else: W[i] = W[p] @ L[i]; Pp[i] = Pp[p] + W[p] @ (h - np.array(bones[p][2]))
    out = np.zeros_like(ch['P'])
    for k in range(4):
        bi = ch['B'][:, k]; w = ch['W'][:, k]
        for b in np.unique(bi):
            m = bi == b
            out[m] += ((ch['P'][m] - np.array(bones[b][2])) @ W[b].T + Pp[b]) * w[m, None]
    return out, Pp, W

def arms_up(ch, deg=80):
    """Raises both arms above the T-pose by deg (shoulder test), elbows slightly bent."""
    names = [b[0] for b in ch['bones']]
    out = {}
    for side, s in (('L', 1), ('R', -1)):
        sh = np.array(ch['bones'][names.index('upperarm01.' + side)][2])
        # T-pose arm points along +-x; rotating about z by the sign that lifts the hand
        sgn = 1 if sh[0] > 0 else -1
        out['upperarm01.' + side] = axis((0, 0, 1), sgn * deg)
        out['lowerarm01.' + side] = axis((0, 0, 1), sgn * 15)
    return out

def pose_named(ch, name):
    """'tpose', 'idle', 'walk@0.25', 'run@0.1', 'armsup', 'kneel@0.6' ..."""
    if name == 'tpose': return ch['P'].copy()
    if name == 'armsup': L, ro = local_rots(ch, 'idle', 0.0, None); L2, _ = local_rots(ch, None, 0, arms_up(ch)); L = L2; return skin(ch, L, ro)[0]
    clip, _, t = name.partition('@')
    L, ro = local_rots(ch, clip, float(t or 0))
    return skin(ch, L, np.array([0, ro[1], 0]))[0]   # keep it in place (no forward travel)
