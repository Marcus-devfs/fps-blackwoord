"""Costume touches on converted Rocketbox textures (run after rb_convert.py; idempotent from the source TGA).

  python3 rb_costume.py <meshes_dir> <tex_dir> <game_id> <rocketbox_textures_dir>

ash_guard (Police_Male_01): the foreign flag and police crest on the sleeves become a plain county-sheriff shoulder patch
    (khaki shield, gold border and star; no text, no real agency).
ruth (Female_Adult_09): a gold sheriff's star on the left breast of the cardigan, metallic in the mask.
The UV spot of a 3D point is looked up on the converted mesh, so the badge lands on the body where intended.
"""
import os, sys, math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import mhbase as M

mesh_dir, tex_dir, gid, src_tex = sys.argv[1:5]
GOLD, GOLD_D = (201, 166, 70), (120, 92, 30)

def star(d, cx, cy, r, fill, outline=None, w=1):
    pts = []
    for k in range(10):
        a = -math.pi / 2 + k * math.pi / 5; rr = r if k % 2 == 0 else r * 0.45
        pts.append((cx + rr * math.cos(a), cy + rr * math.sin(a)))
    d.polygon(pts, fill=fill, outline=outline, width=w)
    return pts

def shield(img, box):
    """County patch: khaki shield with a gold rim and star, drawn upright into box (pixels)."""
    x0, y0, x1, y1 = box; w, h = x1 - x0, y1 - y0
    S = 4; L = Image.new('RGBA', (w * S, h * S), (0, 0, 0, 0)); d = ImageDraw.Draw(L)
    W, H = w * S, h * S
    poly = [(W * 0.08, H * 0.06), (W * 0.92, H * 0.06), (W * 0.92, H * 0.55), (W * 0.5, H * 0.96), (W * 0.08, H * 0.55)]
    d.polygon(poly, fill=GOLD + (255,))
    inner = [(W * 0.16, H * 0.13), (W * 0.84, H * 0.13), (W * 0.84, H * 0.52), (W * 0.5, H * 0.86), (W * 0.16, H * 0.52)]
    d.polygon(inner, fill=(126, 104, 66, 255))
    star(d, W * 0.5, H * 0.44, min(W, H) * 0.2, GOLD + (255,), GOLD_D + (255,), S)
    L = L.resize((w, h), Image.LANCZOS)
    img.alpha_composite(L, (x0, y0))

def uv_at(c, p, sub_tex):
    """UV of the surface point nearest p (unity metres) on the submesh using sub_tex, and texels per metre there."""
    s = [s for s in c['subs'] if s['tex'] == sub_tex][0]
    vi = np.unique(s['tris']); P = c['P'][vi]
    k = vi[np.argmin(((P - p) ** 2).sum(1))]
    tri = s['tris'][np.any(s['tris'] == k, axis=1)][0]
    a, b, cc = tri
    du = np.linalg.norm(c['UV'][b] - c['UV'][a]) + np.linalg.norm(c['UV'][cc] - c['UV'][a])
    dp = np.linalg.norm(c['P'][b] - c['P'][a]) + np.linalg.norm(c['P'][cc] - c['P'][a])
    return c['UV'][k], du / max(dp, 1e-6), c['P'][k]

def load_d(name):
    p = os.path.join(tex_dir, name + '.jpg')
    return Image.open(p).convert('RGBA'), p

if gid == 'ash_guard':
    img, p = load_d('rb_ash_guard_body_d'); N = img.size[0]
    for box in ((0.108, 0.494, 0.184, 0.556), (0.814, 0.488, 0.884, 0.561)):
        x0, y0, x1, y1 = (int(round(v * N)) for v in box)
        # cover the old insignia with the cloth just below it, then put the county patch on top
        patch = img.crop((x0, y1 + 6, x1, y1 + 6 + (y1 - y0)))
        img.paste(patch, (x0, y0))
        cx, cy = (x0 + x1) // 2, (y0 + y1) // 2; hw = int((x1 - x0) * 0.42); hh = int((y1 - y0) * 0.56)
        shield(img, (cx - hw, cy - hh, cx + hw, cy + hh))
    img.convert('RGB').save(p, quality=92, optimize=True, subsampling=0)
    print('costume ash_guard: sleeve patches replaced')

if gid == 'ruth':
    c = M.read_tlcc(os.path.join(mesh_dir, 'rb_ruth.bytes'))
    hh = c['h']
    # wearer's left breast (unity -x), front of the cardigan
    body = [s for s in c['subs'] if s['tex'] == 'rb_ruth_body_d'][0]
    vi = np.unique(body['tris']); P = c['P'][vi]
    band = P[(np.abs(P[:, 1] - hh * 0.735) < 0.03) & (P[:, 0] < -0.06) & (P[:, 0] > -0.12)]
    front = band[np.argmax(band[:, 2])]
    uv, tpm, at = uv_at(c, front, 'rb_ruth_body_d')
    img, p = load_d('rb_ruth_body_d'); N = img.size[0]
    r = 0.028 * tpm * N                         # 5.6 cm star
    cx, cy = uv[0] * N, (1 - uv[1]) * N
    S = 4; L = Image.new('RGBA', (int(r * 2.6) * S,) * 2, (0, 0, 0, 0)); d = ImageDraw.Draw(L); R = L.size[0] / 2
    # five-point star badge with ball tips (the classic county sheriff star), shaded
    d.ellipse((R - r * 0.42 * S, R - r * 0.42 * S, R + r * 0.42 * S, R + r * 0.42 * S), fill=GOLD + (255,))
    pts = star(d, R, R, r * S, GOLD + (255,), GOLD_D + (255,), S)
    for k in range(0, 10, 2):
        x, y = pts[k]; d.ellipse((x - r * 0.13 * S, y - r * 0.13 * S, x + r * 0.13 * S, y + r * 0.13 * S), fill=GOLD + (255,), outline=GOLD_D + (255,), width=S)
    star(d, R, R, r * 0.45 * S, (226, 196, 110, 255))
    L = L.resize((L.size[0] // S,) * 2, Image.LANCZOS)
    img.alpha_composite(L, (int(cx - L.size[0] / 2), int(cy - L.size[1] / 2)))
    img.convert('RGB').save(p, quality=92, optimize=True, subsampling=0)
    # metallic, glossy in the mask (R = metallic, A = smoothness / 0.6)
    mp = os.path.join(tex_dir, 'rb_ruth_body_m.png'); m = Image.open(mp).convert('RGBA'); n = m.size[0]
    Lm = L.split()[3].resize((max(1, int(L.size[0] * n / N)),) * 2, Image.LANCZOS)
    arr = np.array(m); a = np.asarray(Lm, dtype=np.float64) / 255.0
    ox, oy = int(cx * n / N - Lm.size[0] / 2), int(cy * n / N - Lm.size[1] / 2)
    sub = arr[oy:oy + Lm.size[1], ox:ox + Lm.size[0]]
    sub[..., 0] = np.maximum(sub[..., 0], a * 230).astype(np.uint8); sub[..., 3] = np.maximum(sub[..., 3], a * 255 * 0.95).astype(np.uint8)
    Image.fromarray(arr, 'RGBA').save(mp, optimize=True)
    print('costume ruth: star at uv', np.round(uv, 3), 'point', np.round(at, 3), 'radius px', round(r, 1))
