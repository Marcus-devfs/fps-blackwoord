"""World texture set (Etapa 2). Usage:
     python3 -I make_world_textures.py <raw dir> <Assets/TheLastCounty/Resources/World/Tex>
Downloads 1K maps from Poly Haven (CC0) into <raw dir> and writes w_<key>_d.jpg / _n.jpg / _m.png
(mask: R metal, G occlusion, A smoothness). Clapboard siding, asphalt shingles, wallpapers, rugs and the framed
pictures are synthesised here (own work; the pictures are filtered crops of CC0 Poly Haven HDRI previews)."""
import json, os, sys, urllib.request, io, concurrent.futures as cf
import numpy as np
from PIL import Image, ImageFilter, ImageDraw, ImageEnhance, ImageOps
from scipy import ndimage as nd
RAW, OUT = sys.argv[1], sys.argv[2]
UA = {'User-Agent': 'asset-fetcher/1.0'}
os.makedirs(OUT, exist_ok=True)

# key: (poly haven id, saturation, target mean luminance or None)
SETS = {
 'asphalt': ('asphalt_02', .6, .30), 'sidewalk': ('asphalt_04', .5, .60), 'concrete': ('concrete_floor_worn_001', .4, .56), 'concrete_old': ('concrete_wall_006', .6, .42),
 'brick': ('red_brick_03', 1.0, .36), 'brick_orange': ('brick_wall_006', .8, .42), 'brick_painted': ('painted_brick', .06, .72),
 'plaster': ('painted_plaster_wall', .15, .78), 'plaster_old': ('white_plaster_02', .5, .66),
 'floor': ('wood_floor', .95, .36), 'floor_light': ('laminate_floor_02', .9, .50), 'floor_dark': ('old_wood_floor', .9, .24), 'floor_worn': ('wood_floor_worn', .85, .36),
 'tile_check': ('floor_tiles_06', .5, .52), 'tile_beige': ('interior_tiles', .8, .60), 'tile_white': ('long_white_tiles', .4, .78),
 'plank': ('weathered_planks', .9, .36), 'plank_grey': ('brown_planks_03', .7, .42), 'boards': ('white_planks_clean', .05, .74),
 'metal_roof': ('corrugated_iron', .2, .62), 'metal_rust': ('rusty_corrugated_iron', .9, .28), 'metal_worn': ('worn_corrugated_iron', .5, .42),
 'stone': ('stacked_stone_wall', .7, .36), 'bark': ('bark_brown_02', .7, .34), 'wood_dark': ('wood_table_001', .75, .20), 'wood_light': ('oak_veneer_01', .9, .52),
 'leather': ('fabric_leather_02', .9, .36),
 't_grass': ('grass_ground', 1.05, .30), 't_dirt': ('forest_ground_04', .9, .33), 't_forest': ('forest_leaves_02', .75, .27), 't_rock': ('rock_face_03', .55, .38),
}
PICS = ['kloofendal_48d_partly_cloudy_puresky', 'lilienstein', 'autumn_forest_04', 'the_sky_is_on_fire', 'lakeside', 'rural_landscape', 'qwantani_puresky', 'snowy_park_01', 'meadow', 'spruit_sunrise']

def get(u): return urllib.request.urlopen(urllib.request.Request(u, headers=UA), timeout=60).read()
def fetch(i):
    d = f'{RAW}/{i}'; os.makedirs(d, exist_ok=True); fj = d + '/files.json'
    if not os.path.exists(fj): open(fj, 'wb').write(get('https://api.polyhaven.com/files/' + i))
    f = json.load(open(fj))
    for m in ('Diffuse', 'nor_gl', 'arm', 'Rough', 'AO', 'Metal'):
        p = f'{d}/{m}_1k.jpg'
        if m in f and not os.path.exists(p) and (m != 'Rough' and m != 'AO' and m != 'Metal' or 'arm' not in f): open(p, 'wb').write(get(f[m]['1k']['jpg']['url']))
def lum(a): return a @ np.array([.2126, .7152, .0722])
def save(key, d, n, m):
    Image.fromarray(np.clip(d * 255, 0, 255).astype('uint8')).save(f'{OUT}/w_{key}_d.jpg', quality=90)
    if n is not None: Image.fromarray(np.clip(n * 255, 0, 255).astype('uint8')).save(f'{OUT}/w_{key}_n.jpg', quality=92)
    if m is not None: Image.fromarray(np.clip(m * 255, 0, 255).astype('uint8'), 'RGBA').resize((512, 512), Image.BOX).save(f'{OUT}/w_{key}_m.png', optimize=True)
def conv(key):
    i, sat, target = SETS[key]; fetch(i); d = f'{RAW}/{i}'
    a = np.asarray(Image.open(d + '/Diffuse_1k.jpg').convert('RGB').resize((1024, 1024)), float) / 255
    L = lum(a)[..., None]; a = L + (a - L) * sat
    if target: a = np.clip(a * (target / max(L.mean(), 1e-3)), 0, 1)
    n = np.asarray(Image.open(d + '/nor_gl_1k.jpg').convert('RGB').resize((1024, 1024)), float) / 255
    if os.path.exists(d + '/arm_1k.jpg'): arm = np.asarray(Image.open(d + '/arm_1k.jpg').convert('RGB').resize((1024, 1024)), float) / 255
    else:
        g = lambda f, v: np.asarray(Image.open(f'{d}/{f}_1k.jpg').convert('L').resize((1024, 1024)), float) / 255 if os.path.exists(f'{d}/{f}_1k.jpg') else np.full((1024, 1024), v)
        arm = np.stack([g('AO', 1), g('Rough', .8), g('Metal', 0)], -1)
    metal = arm[..., 2] * (.5 if 'metal' in key else .0)
    save(key, a, n, np.stack([metal, arm[..., 0], np.zeros_like(metal), 1 - arm[..., 1]], -1)); return key

rng = np.random.default_rng(7)
def tile_noise(sig, seed=0, shape=(1024, 1024)):
    r = np.random.default_rng(seed).normal(size=shape); r = nd.gaussian_filter(r, sig, mode='wrap'); return (r - r.mean()) / r.std()
def normal(h, s):
    gx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * s; gy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * s
    v = np.stack([-gx, gy, np.ones_like(h)], -1); v /= np.linalg.norm(v, axis=-1, keepdims=True); return v * .5 + .5
Y, X = np.mgrid[0:1024, 0:1024]

def siding():
    rows = 16; bh = 1024 / rows; row = (Y // bh).astype(int); t = (Y % bh) / bh        # t: 0 top of the board .. 1 bottom edge
    r = np.random.default_rng(3); h = t * 1.0; gap = np.zeros((1024, 1024))
    for k in range(rows):
        for x in r.uniform(0, 1024, 1): gap[(row == k) & (np.abs((X - x + 512) % 1024 - 512) < 1.6)] = 1
    grain = tile_noise((.7, 26), 1) * .5 + tile_noise((1.5, 60), 2) * .5; dirt = tile_noise(70, 4); bd = r.normal(0, .018, rows)[row]
    wear = np.clip(tile_noise((3, 11), 5) + .8 * (t - .55) + .45 * dirt - 2.35, 0, 1)
    shadow = np.exp(-t / .055) * .42                                                    # under the lap of the board above
    L = .80 + bd + grain * .012 + dirt * .018 - shadow - gap * .3 - .05 * (t > .97)
    d = np.stack([L, L * .985, L * .95], -1); wood = np.stack([.42 + grain * .05, .35 + grain * .045, .28 + grain * .04], -1)
    w = np.clip(wear * 2.2, 0, 1)[..., None]; d = d * (1 - w) + wood * w
    H = h * 5 + grain * .12 - gap * 2.5 - w[..., 0] * .3
    save('siding', d, normal(H, .42), np.stack([H * 0, np.clip(1 - shadow * 1.5 - gap * .5, 0, 1), H * 0, .34 - w[..., 0] * .22 + grain * .015], -1))
def shingles():
    rows = 14; bh = 1024 / rows; row = (Y // bh).astype(int); t = (Y % bh) / bh; tabs = 7; tw = 1024 / tabs
    r = np.random.default_rng(9); xs = X + (row % 2) * tw / 2 + r.normal(0, 5, rows)[row]; col = (xs // tw).astype(int) % tabs; u = (xs % tw) / tw
    tone = r.normal(0, .055, (rows, tabs))[row, col]; tint = r.normal(0, .02, (rows, tabs))[row, col]
    slot = (np.minimum(u, 1 - u) * tw < 2.6) & (t > .08); g = r.normal(0, 1, (1024, 1024)); gr = nd.gaussian_filter(g, .8, mode='wrap'); gr /= gr.std(); age = tile_noise(60, 12)
    shadow = np.exp(-t / .07) * .35
    L = .55 + tone + gr * .055 + age * .035 - shadow - slot * .3
    d = np.stack([L * (1 + tint), L, L * (1 - tint)], -1); H = t * 3.2 + gr * .22 - slot * 2.5
    save('shingles', d, normal(H, .5), np.stack([H * 0, np.clip(1 - shadow * 1.7 - slot * .5, 0, 1), H * 0, np.full_like(H, .12)], -1))
def wallpapers():
    base = tile_noise((40, 3), 21) * .006 + tile_noise(1.0, 22) * .006
    def flower(img, cx, cy, s, c1, c2):
        for k in range(5):
            a = k * 2 * np.pi / 5; img.ellipse([cx + np.cos(a) * s - s * .72, cy + np.sin(a) * s - s * .72, cx + np.cos(a) * s + s * .72, cy + np.sin(a) * s + s * .72], fill=c1)
        img.ellipse([cx - s * .45, cy - s * .45, cx + s * .45, cy + s * .45], fill=c2)
    def leafs(img, cx, cy, s, c):
        for a in (.6, 2.5, 4.3): img.polygon([(cx + np.cos(a) * s, cy + np.sin(a) * s), (cx + np.cos(a + .28) * s * 2, cy + np.sin(a + .28) * s * 2), (cx + np.cos(a) * s * 2.9, cy + np.sin(a) * s * 2.9), (cx + np.cos(a - .28) * s * 2, cy + np.sin(a - .28) * s * 2)], fill=c)
    for key, bg, st, c1, c2, lf in (('wall_floral', (221, 212, 188), (212, 201, 174), (176, 112, 104), (222, 186, 110), (128, 142, 108)), ('wall_red', (128, 52, 46), (116, 44, 40), (166, 98, 74), (190, 142, 92), (92, 38, 34)), ('wall_green', (176, 188, 170), (166, 180, 160), (228, 224, 208), (206, 186, 128), (120, 142, 116))):
        im = Image.new('RGB', (2048, 2048), bg); q = ImageDraw.Draw(im)
        for x in range(0, 2048, 256): q.rectangle([x, 0, x + 127, 2048], fill=st)
        for ix in range(8):
            for iy in range(8):
                cx, cy = ix * 256 + 192 - 128 * (iy % 2), iy * 256 + 128
                for ox in (0, -2048, 2048): leafs(q, cx + ox, cy, 26, lf); flower(q, cx + ox, cy, 22, c1, c2)
        a = np.asarray(im.resize((1024, 1024), Image.LANCZOS), float) / 255 + base[..., None]; save(key, a, None, None)
def rugs():
    for key, A, B, C in (('rug_red', (112, 28, 30), (28, 38, 66), (206, 176, 124)), ('rug_blue', (42, 62, 92), (120, 40, 36), (214, 200, 164)), ('rug_green', (62, 82, 62), (122, 84, 48), (216, 204, 170))):
        W, Hh = 1024, 720; im = Image.new('RGB', (W, Hh), A); q = ImageDraw.Draw(im)
        for i, (m, c) in enumerate(((0, C), (10, B), (62, C), (70, A), (84, C), (90, A))): q.rectangle([m, m, W - m, Hh - m], fill=c)
        for x in range(40, W - 30, 46): 
            for y in (36, Hh - 36): q.polygon([(x - 15, y), (x, y - 15), (x + 15, y), (x, y + 15)], fill=C); q.polygon([(x - 7, y), (x, y - 7), (x + 7, y), (x, y + 7)], fill=A)
        for y in range(82, Hh - 60, 46):
            for x in (36, W - 36): q.polygon([(x - 15, y), (x, y - 15), (x + 15, y), (x, y + 15)], fill=C); q.polygon([(x - 7, y), (x, y - 7), (x + 7, y), (x, y + 7)], fill=A)
        cx, cy = W / 2, Hh / 2
        for s, c in ((1, C), (.94, B), (.72, C), (.67, A), (.42, C), (.36, B), (.15, C)):
            pts = []
            for k in range(96): a = k * 2 * np.pi / 96; rr = 1 + .10 * np.cos(a * 12); pts.append((cx + np.cos(a) * 330 * s * rr, cy + np.sin(a) * 205 * s * rr))
            q.polygon(pts, fill=c)
        for sx in (-1, 1):
            for sy in (-1, 1):
                for j in range(4): x, y = cx + sx * (375 - j * 34), cy + sy * (235 - (j % 2) * 24); q.ellipse([x - 13, y - 13, x + 13, y + 13], fill=C); q.ellipse([x - 7, y - 7, x + 7, y + 7], fill=B)
        a = np.asarray(im.filter(ImageFilter.GaussianBlur(1.2)).resize((1024, 1024)), float) / 255; w = np.random.default_rng(1).normal(0, 1, (1024, 1024)); w = nd.gaussian_filter(w, (.4, 1.6)); w /= w.std()
        a = a * (1 + w[..., None] * .07 + tile_noise(60, 31)[..., None] * .05); save(key, a, normal(w * .5 + np.sin(Y * np.pi / 3) * .3, .5), None)
def pictures():
    ims = []
    for i in PICS:
        p = f'{RAW}/pic_{i}.jpg'
        if not os.path.exists(p):
            try: f = json.loads(get('https://api.polyhaven.com/files/' + i)); open(p, 'wb').write(get(f['tonemapped']['url']))
            except Exception as e: print('pic', i, e); continue
        ims.append(p)
    W = Image.new('RGB', (1024, 1024)); k = 0
    for p in ims[:8]:
        im = Image.open(p).convert('RGB'); w, h = im.size; cw = int(w * .22); ch = int(cw * .66); x = int(w * (.12 + .07 * k)); y = int(h * .5 - ch * .62)
        c = im.crop((x, y, x + cw, y + ch)).resize((512, 256), Image.LANCZOS)
        if k % 3 != 2: c = ImageEnhance.Color(c.filter(ImageFilter.ModeFilter(5)).filter(ImageFilter.SMOOTH)).enhance(1.15)
        else: c = ImageOps.colorize(c.convert('L'), (38, 26, 16), (236, 222, 196))
        W.paste(c, ((k % 2) * 512, (k // 2) * 256)); k += 1
    W.save(f'{OUT}/w_pictures_d.jpg', quality=90); print('pictures', k)
def water():
    h = tile_noise((26, 40), 51) * 2.2 + tile_noise((12, 16), 52) * 1.0 + tile_noise((5, 6), 53) * .3
    Image.fromarray((normal(h, 1.6) * 255).astype('uint8')).save(f'{OUT}/w_water_n.jpg', quality=92)
only = sys.argv[3:]
with cf.ThreadPoolExecutor(6) as ex:
    for k in ex.map(conv, [k for k in SETS if not only or k in only]): print(k, end=' ', flush=True)
for f in (siding, shingles, wallpapers, rugs, pictures, water):
    if not only or f.__name__ in only: f()
