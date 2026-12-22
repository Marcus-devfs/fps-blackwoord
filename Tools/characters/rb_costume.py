"""Costume touches on converted Rocketbox textures (run after rb_convert.py; idempotent from the source TGA).

  python3 rb_costume.py <meshes_dir> <tex_dir> <game_id> <rocketbox_textures_dir> [ops]

ops (comma list, from rb_cast.txt), so one Rocketbox face can serve two minor characters without looking like twins:
    grey      hair, brows and lashes (the _opacity texture) turned grey-white: an older version of the same person.
    hue=N     clothes turned N degrees round the colour wheel (skin, and greys/blacks/whites, are left alone).
    val=N     clothes made N times as bright (0.8 = darker).
    cap=x0:y0:x1:y1:RRGGBB   a rectangle of the head texture (UV 0-1, top-left origin) recoloured, keeping its shading:
              the red beret of Police_Male_04 turned into a plain dark cap for a private security guard.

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
OPS = dict((o.split('=') + [''])[:2] for o in (sys.argv[5] if len(sys.argv) > 5 else '').split(',') if o and o != '-')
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


def rgb_to_hsv(a):
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    mx = a.max(-1); mn = a.min(-1); d = mx - mn
    h = np.zeros_like(mx)
    m = d > 1e-6
    rr = m & (mx == r); gg = m & (mx == g) & ~rr; bb = m & ~rr & ~gg
    h[rr] = ((g - b)[rr] / d[rr]) % 6; h[gg] = (b - r)[gg] / d[gg] + 2; h[bb] = (r - g)[bb] / d[bb] + 4
    return h * 60.0, np.where(mx > 1e-6, d / np.maximum(mx, 1e-6), 0), mx

def hsv_to_rgb(h, s, v):
    c = v * s; hp = (h % 360) / 60.0; x = c * (1 - np.abs(hp % 2 - 1)); z = np.zeros_like(h)
    i = np.floor(hp).astype(int) % 6
    r = np.choose(i, [c, x, z, z, x, c]); g = np.choose(i, [x, c, c, x, z, z]); b = np.choose(i, [z, z, x, c, c, x])
    m = v - c
    return np.stack([r + m, g + m, b + m], -1)

if 'grey' in OPS:
    p = os.path.join(tex_dir, 'rb_%s_opacity_d.png' % gid)
    if os.path.exists(p):
        im = Image.open(p).convert('RGBA'); a = np.asarray(im).astype(np.float64) / 255.0
        lum = a[..., :3] @ np.array([0.3, 0.59, 0.11])
        g = 0.52 + 0.42 * lum                                   # silver-grey, keeping the strand shading
        grey = np.stack([g * 0.98, g * 0.98, g], -1)
        a[..., :3] = a[..., :3] * 0.12 + grey * 0.88
        Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8), 'RGBA').save(p, optimize=True)
        print('costume %s: grey hair' % gid)

if 'hue' in OPS or 'val' in OPS:
    dh = float(OPS.get('hue') or 0); kv = float(OPS.get('val') or 1)
    for part in ('body', 'equipment'):
        p = os.path.join(tex_dir, 'rb_%s_%s_d.jpg' % (gid, part))
        if not os.path.exists(p): continue
        a = np.asarray(Image.open(p).convert('RGB')).astype(np.float64) / 255.0
        h, sat, v = rgb_to_hsv(a)
        skin = (((h < 52) | (h > 340)) & (sat > 0.10) & (sat < 0.72) & (v > 0.22))
        cloth = ~skin
        # soft edge so the boundary between skin and cloth does not show a seam
        w = np.asarray(Image.fromarray((cloth * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.2))).astype(np.float64) / 255.0
        out = hsv_to_rgb(h + dh * (sat > 0.06), sat, np.clip(v * kv, 0, 1))
        a = a * (1 - w[..., None]) + out * w[..., None]
        Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8), 'RGB').save(p, quality=92, optimize=True, subsampling=0)
        print('costume %s: %s hue %+g val %g (%.0f%% of texels)' % (gid, part, dh, kv, 100 * cloth.mean()))

if 'cap' in OPS:
    x0, y0, x1, y1, col = OPS['cap'].split(':')
    p = os.path.join(tex_dir, 'rb_%s_head_d.jpg' % gid)
    im = Image.open(p).convert('RGB'); W, H = im.size
    a = np.asarray(im).astype(np.float64) / 255.0
    bx = (int(float(x0) * W), int(float(y0) * H), int(float(x1) * W), int(float(y1) * H))
    reg = a[bx[1]:bx[3], bx[0]:bx[2]]
    lum = reg @ np.array([0.3, 0.59, 0.11]); m = lum[lum > 0.03].mean() if (lum > 0.03).any() else 1.0
    c = np.array([int(col[i:i + 2], 16) for i in (0, 2, 4)]) / 255.0
    rec = np.clip(c[None, None, :] * (lum / m)[..., None], 0, 1)
    keep = (lum <= 0.03)[..., None]                     # the black gutter between UV islands stays black
    a[bx[1]:bx[3], bx[0]:bx[2]] = np.where(keep, reg, rec)
    Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8), 'RGB').save(p, quality=92, optimize=True, subsampling=0)
    print('costume %s: cap recoloured #%s' % (gid, col))
