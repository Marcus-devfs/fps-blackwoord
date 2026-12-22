"""Tileable skin micro-detail for THE LAST COUNTY's characters (procedural, no external input; CC0 by construction).
Writes Resources/Characters/Tex/fab_skinpores_n.png (detail normal: pores, fine creases, micro bumps) and
fab_skinmottle_d.png (detail albedo around 0.5 gray: x2 multiply in URP Lit, i.e. +-6% tone variation)."""
import os, numpy as np
from PIL import Image
OUT = os.path.abspath(os.path.join(os.path.dirname(__file__), '../../Assets/TheLastCounty/Resources/Characters/Tex'))
N = 512; rng = np.random.default_rng(20261222)
f = np.fft.fftfreq(N)[:, None], np.fft.fftfreq(N)[None, :]
R = np.sqrt(f[0] ** 2 + f[1] ** 2)
def band(lo, hi, aniso=1.0):
    w = rng.standard_normal((N, N))
    fy, fx = f[0] * aniso, f[1]
    r = np.sqrt(fx ** 2 + fy ** 2)
    k = np.exp(-((r - (lo + hi) / 2) / ((hi - lo) / 2)) ** 2)
    x = np.real(np.fft.ifft2(np.fft.fft2(w) * k)); return x / (x.std() + 1e-9)
# pores: sparse pits, slightly elongated, blurred (periodic)
pits = np.zeros((N, N))
for _ in range(5200):
    y, x = rng.integers(0, N, 2); pits[y, x] -= rng.uniform(0.6, 1.0)
g = np.exp(-(R * N / 2.2) ** 2 * 0.5)
pits = np.real(np.fft.ifft2(np.fft.fft2(pits) * g)); pits /= np.abs(pits).max()
h = 1.0 * pits + 0.35 * band(0.08, 0.2) + 0.25 * band(0.02, 0.06, aniso=3.0) + 0.12 * band(0.25, 0.45)
h -= h.mean()
dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * 0.5; dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * 0.5
s = 2.2
n = np.dstack([-dx * s, -dy * s, np.ones_like(h)]); n /= np.linalg.norm(n, axis=2, keepdims=True)
Image.fromarray(((n * 0.5 + 0.5) * 255).round().astype(np.uint8), 'RGB').save(OUT + '/fab_skinpores_n.png', optimize=True)
# mottle: low-frequency blotches + pores a touch darker, centred on 0.5 (neutral for the x2 detail multiply)
m = 0.55 * band(0.004, 0.02) + 0.3 * band(0.02, 0.05) + 0.5 * pits
m = 0.5 + 0.03 * m / np.abs(m).max() * 2
rgb = np.dstack([m + 0.004 * band(0.01, 0.03), m, m - 0.003])   # blotches lean warm
Image.fromarray((np.clip(rgb, 0, 1) * 255).round().astype(np.uint8), 'RGB').save(OUT + '/fab_skinmottle_d.png', optimize=True)
print('ok', os.path.getsize(OUT + '/fab_skinpores_n.png'), os.path.getsize(OUT + '/fab_skinmottle_d.png'))
