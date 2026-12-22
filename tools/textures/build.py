"""Builds the game's surface textures from CC0 photo scans (ambientCG, Poly Haven).

python3 tools/textures/build.py <folder with scans> ; needs numpy and Pillow.
Each surface gets two pictures: name.jpg (colour, shade already in it) and name_m.png
(red, green: surface direction; blue: roughness).
"""
import sys, os, numpy as np
from PIL import Image, ImageFilter, ImageDraw, ImageFont
SRC = sys.argv[1]; ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../..'); OUT = os.path.join(ROOT, 'unity/Assets/Resources/Surfaces'); os.makedirs(OUT, exist_ok=True)
FONT = os.path.join(ROOT, 'unity/Assets/Resources/Fonts/'); rng = np.random.default_rng(7); N = 1024

def load(n, size=N, grey=False):
    im = Image.open(os.path.join(SRC, n)); im = im.convert('L' if grey else 'RGB').resize((size, size), Image.LANCZOS); return np.asarray(im).astype(np.float32) / 255
def blur(a, r):
    """Gaussian blur that wraps at the edges, so the picture still tiles."""
    fy, fx = np.fft.fftfreq(a.shape[0])[:, None], np.fft.fftfreq(a.shape[1])[None]; k = np.exp(-2 * (np.pi * r) ** 2 * (fx ** 2 + fy ** 2))
    f = lambda c: np.real(np.fft.ifft2(np.fft.fft2(c) * k)).astype(np.float32); return f(a) if a.ndim == 2 else np.dstack([f(a[..., i]) for i in range(a.shape[2])])
def noise(r, seed, shape=(N, N), stretch=1):
    n = np.random.default_rng(seed).standard_normal(shape).astype(np.float32); fy, fx = np.fft.fftfreq(shape[0])[:, None] * stretch, np.fft.fftfreq(shape[1])[None]
    n = np.real(np.fft.ifft2(np.fft.fft2(n) * np.exp(-2 * (np.pi * r) ** 2 * (fx ** 2 + fy ** 2)))); return ((n - n.mean()) / n.std()).astype(np.float32)
def normal(h, px_per_m, strength=1):
    """Surface direction from a height map in metres (row 0 is the top)."""
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * px_per_m / 2 * strength; dy = (np.roll(h, 1, 0) - np.roll(h, -1, 0)) * px_per_m / 2 * strength; l = np.sqrt(dx * dx + dy * dy + 1); return np.dstack([-dx / l, -dy / l, 1 / l])
def save(name, col, nrm, rough, size=N, msize=512):
    c = Image.fromarray((np.clip(col, 0, 1) * 255).astype(np.uint8)); c.resize((size, size), Image.LANCZOS).save(f'{OUT}/{name}.jpg', quality=88)
    m = np.dstack([nrm[..., 0] * .5 + .5, nrm[..., 1] * .5 + .5, rough]); Image.fromarray((np.clip(m, 0, 1) * 255).astype(np.uint8)).resize((msize, msize), Image.LANCZOS).save(f'{OUT}/{name}_m.png')
def scan(n, ext='jpg', kind=None):
    if kind == 'ph': return load(f'{n}_diff.jpg'), load(f'{n}_nor_gl.jpg') * 2 - 1, load(f'{n}_rough.jpg', grey=True)
    a = load(f'{n}_Color.jpg'); ao = load(f'{n}_AmbientOcclusion.jpg', grey=True)[..., None] if os.path.exists(f'{SRC}/{n}_AmbientOcclusion.jpg') else 1; return a * ao, load(f'{n}_NormalGL.jpg') * 2 - 1, load(f'{n}_Roughness.jpg', grey=True)
def tint(a, rgb, keep=.35):
    """Recolours a scan, keeping its light and dark detail."""
    g = a.mean(2, keepdims=True); g = g / g.mean(); return np.clip(np.array(rgb, np.float32) * (g * (1 - keep) + a / a.mean((0, 1)) * keep), 0, 1)
hexa = lambda s: [int(s[i:i + 2], 16) / 255 for i in (1, 3, 5)]

class Wall:
    """A piece of wall: paint things onto colour, height (metres) and roughness."""
    def __init__(s, scan_, colour, metres):
        c, n, r = scan_; s.c = tint(c, hexa(colour)); s.n = n; s.r = np.clip(r * .5 + .45, 0, 1); s.h = np.zeros((N, N), np.float32); s.k = N / metres; s.grime = np.zeros((N, N), np.float32)
    def box(s, x, y, w, h):  # metres from the left and from the bottom
        k = s.k; q = lambda v: min(N, max(0, int(round(v)))); return slice(q(N - (y + h) * k), q(N - y * k)), slice(q(x * k), q((x + w) * k))
    def put(s, x, y, w, h, colour=None, z=None, rough=None, mix=1.0):
        b = s.box(x, y, w, h)
        if colour is not None: s.c[b] = s.c[b] * (1 - mix) + np.array(hexa(colour) if isinstance(colour, str) else colour, np.float32) * mix
        if z is not None: s.h[b] = z
        if rough is not None: s.r[b] = rough
        return b
    def window(s, x, y, w, h, panes=2, frame='#d9d6cc', bars=False, deep=.16):
        s.put(x - .07, y - .07, w + .14, h + .14, None, .03); s.put(x, y, w, h, frame, -deep, .5); f = .05; pw = (w - f) / panes
        for i in range(panes):
            q = rng.random(); g = np.array([.035, .05, .06]) * rng.uniform(.7, 1.5); b = s.put(x + f + i * pw, y + f, pw - f, h - 2 * f, g, -deep - .03, .07)
            if q < .45: # curtain behind the glass
                cur = np.array(hexa(str(rng.choice(['#8e8577', '#6d7f86', '#9c6b52', '#7c7a55', '#a39a88'])))) * .55; top = rng.uniform(.3, 1); bb = s.box(x + f + i * pw, y + f + (h - 2 * f) * (1 - top), pw - f, (h - 2 * f) * top); fold = .8 + .2 * np.sin(np.arange(bb[1].stop - bb[1].start) * .55); s.c[bb] = cur * fold[None, :, None]; s.r[bb] = .16
        if bars:
            for i in range(int(w / .13)): s.put(x + .06 + i * .13, y, .022, h, '#3b3a38', .01, .55)
            s.put(x, y + h * .5, w, .025, '#3b3a38', .01, .55)
        s.put(x - .1, y - .13, w + .2, .09, '#bdb6a6', .09, .85); s.drip(x - .05, y - .13, w + .1, rng.uniform(.5, 1.5))
    def drip(s, x, y, w, l):
        b = s.box(x, y - l, w, l); hh, ww = b[0].stop - b[0].start, b[1].stop - b[1].start
        if hh > 2 and ww > 2: s.grime[b] += np.linspace(1, 0, hh)[:, None] ** 1.5 * np.clip(noise(1.5, int(rng.integers(1e6)), (1, ww)) * .5 + .35, 0, 1) * .75
    def ac(s, x, y):
        b = s.put(x, y, .8, .55, '#d8d6cd', .22, .5); cy, cx = (b[0].start + b[0].stop) / 2, b[1].start + .3 * s.k; Y, X = np.mgrid[b]; d = np.hypot(Y - cy, X - cx) / s.k
        s.c[b] = np.where((d < .21)[..., None], .12 + .1 * (np.sin(d * 140) > 0)[..., None], s.c[b]); s.drip(x + .2, y, .3, 1.8)
    def done(s, name, wear=.5, msize=1024):
        streak = np.clip(noise(5, 11, stretch=.08) * .5 + .1, 0, 1) * .3 * wear; low = np.clip(noise(40, 5) * .5 + .3, 0, 1) * .22 * wear; g = np.clip(s.grime * wear * 1.3 + streak + low, 0, .8)[..., None]
        flat = (s.r > .3)[..., None]; col = s.c * (1 - g * flat) + s.c * np.array([.33, .29, .24]) * g * flat
        shade = np.clip(1 + (s.h - blur(s.h, .22 * s.k)) * 2.6, .45, 1.12) * np.clip(1 + (s.h - blur(s.h, .07 * s.k)) * 3, .55, 1.08); over = np.clip(np.roll(blur(s.h, 2), int(.28 * s.k), 0) - s.h, 0, .5) * 1.3
        col = col * (shade * (1 - np.clip(over, 0, .5)))[..., None]; nn = normal(blur(s.h, 1.1), s.k, .55); m = flat.astype(np.float32); n = nn + np.dstack([s.n[..., 0], s.n[..., 1], np.zeros((N, N))]) * .6 * m; save(name, col, n, s.r, msize=msize)

def flats(name, colour, sc, balcony=False, fins=False, band='#c9c2b2', bars=.4):
    """Four floors by four bays of 3.2 m. Repeats up and along a building."""
    w = Wall(sc, colour, 12.8)
    for f in range(4):
        y = f * 3.2; w.put(0, y, 12.8, .3, band, .07, .85); w.drip(0, y, 12.8, .9)
        for b in range(4):
            x = b * 3.2
            if fins:
                w.window(x + .35, y + 1.05, 2.5, 1.55, 3)
                for i in range(6): w.put(x + .3 + i * .5, y + .3, .09, 2.9, band, .3, .85)
            elif balcony and b % 2 == 0:
                w.put(x + .3, y + .3, 2.6, 2.6, None, -.55); b_ = w.box(x + .3, y + .3, 2.6, 2.6); w.c[b_] *= .62; w.window(x + .6, y + .35, .95, 2.15, 1, deep=.62); w.window(x + 1.75, y + 1.1, .9, 1.35, 1, deep=.62); w.h[w.box(x + 1.68, y + .3, .06, 2.5)] = -.55
                w.put(x + .2, y + .25, 2.8, .12, band, .12, .8)
                for i in range(20): w.put(x + .28 + i * .137, y + .37, .028, .92, '#4a4845', .08, .5)
                w.put(x + .22, y + 1.27, 2.76, .06, '#4a4845', .1, .45)
                if rng.random() < .6: # washing on the line
                    for i in range(4): w.put(x + .5 + i * .52, y + 1.3, .4, rng.uniform(.4, .8), str(rng.choice(['#b5423a', '#d8d4c8', '#36618f', '#c9a23c', '#5e7d4f'])), .02, .95, .85)
            else:
                w.window(x + .85, y + 1.05, 1.5, 1.4, 2, bars=rng.random() < bars)
                if rng.random() < .45: w.ac(x + 2.42, y + .5)
    w.done(name)

SIGNS = [('DUKA LA DAWA', '#1f7a4c', '#ffffff'), ('SALUNI YA KIUME', '#b3261e', '#ffe9b0'), ('MGAHAWA', '#d99a1c', '#3a1a08'), ('FUNDI SIMU', '#17518f', '#ffffff'), ('NYAMA CHOMA', '#8c1f1a', '#ffffff'), ('VIFAA VYA UJENZI', '#e0b01d', '#101010'), ('MAMA NTILIE', '#2a7f86', '#ffffff'), ('NGUO NA VIATU', '#5b2a78', '#ffffff')]
def shops():
    """A row of eight shopfronts, 25.6 m long, 3.6 m high (two rows of four in the picture)."""
    c, n, r = scan('plaster015'); sh, sn, sr = scan('corr009'); W = Wall((c, n, r), '#d8cdb4', 12.8)
    cols = ['#d9b23f', '#4f9f9a', '#d8d2c2', '#cf7452', '#6f93b8', '#e3ddcc', '#8fae6a', '#c65f4e']
    for i in range(8):
        x, y = i % 4 * 3.2, (0 if i < 4 else 6.4); W.put(x, y, 3.2, 6.4, None); b = W.box(x, y, 3.2, 3.6); W.c[b] = tint(c[b], hexa(cols[i]))
        W.put(x, y, 3.2, .35, '#7f776a', .04, .9); W.put(x + .02, y, .16, 3.6, None, .08); W.put(x + 3.02, y, .16, 3.6, None, .08)
        kind = i % 3; bb = W.box(x + .3, y + .12, 2.6, 2.35); hh, ww = bb[0].stop - bb[0].start, bb[1].stop - bb[1].start
        if kind == 0: # roller shutter down
            W.c[bb] = tint(sh, hexa(['#8f9699', '#3f6f9a', '#8f9699'][i % 3]))[:hh, :ww] * .9; W.h[bb] = -.1 + .025 * np.sin(np.arange(hh) * 2 * np.pi / 7)[:, None]; W.r[bb] = .42
        else: # open, with goods inside
            W.c[bb] = np.linspace(.13, .035, hh)[::-1][:, None, None] * np.array([1, .9, .75]); W.h[bb] = -.5; W.r[bb] = .9
            for s in range(4):
                for g in range(13): W.put(x + .42 + g * .185, y + .3 + s * .5, .15, rng.uniform(.18, .36), np.array(hexa(str(rng.choice(['#a83a2c', '#c79a2e', '#3f6f9a', '#d9d4c6', '#4f7f4a', '#c46a2a'])))) * rng.uniform(.3, .75), -.4, .7)
                W.put(x + .36, y + .24 + s * .5, 2.48, .05, '#5b4632', -.36, .8)
            if kind == 1: W.put(x + .3, y + .12, 1.5, .85, '#6d5136', -.05, .75)
        im = Image.new('RGB', (int(2.9 * W.k), int(.72 * W.k)), SIGNS[i][1]); d = ImageDraw.Draw(im); z = 60
        while True:
            f = ImageFont.truetype(FONT + 'BarlowCondensed-Bold.ttf', z); q = d.textbbox((0, 0), SIGNS[i][0], font=f)
            if q[2] - q[0] < im.width - 18: break
            z -= 1
        d.text((im.width / 2, im.height / 2), SIGNS[i][0], font=f, fill=SIGNS[i][2], anchor='mm'); sb = W.box(x + .15, y + 2.72, 2.9, .72); a = np.asarray(im, np.float32) / 255; hh, ww = sb[0].stop - sb[0].start, sb[1].stop - sb[1].start; W.c[sb] = np.asarray(im.resize((ww, hh)), np.float32) / 255 * (.86 + .1 * c[sb].mean(2, keepdims=True)); W.h[sb] = .1; W.r[sb] = .5
    W.done('shops')

def arches():
    w = Wall(scan('plaster017'), '#e9e2d0', 12.8); Y, X = np.mgrid[0:N, 0:N]; X = X / w.k; Yb = (N - Y) / w.k
    for f in range(2):
        y = f * 6.4; w.put(0, y + 5.95, 12.8, .3, '#f3eee1', .16, .8); w.put(0, y, 12.8, .4, '#a99f8c', .05, .9)
        for b in range(4):
            cx = b * 3.2 + 1.6
            for y0, h, r in ((y + .4, 2.1, .95), (y + 4.0, .9, .62)):
                ins = ((abs(X - cx) < r) & (Yb > y0) & (Yb < y0 + h)) | ((np.hypot(X - cx, Yb - y0 - h) < r) & (Yb >= y0 + h)); ring = (((abs(X - cx) < r + .13) & (Yb > y0) & (Yb < y0 + h)) | ((np.hypot(X - cx, Yb - y0 - h) < r + .13) & (Yb >= y0 + h))) & ~ins; w.h[ring] = .06; w.h[ins] = -.4
                lou = .75 + .25 * np.sin(Yb * 52); w.c[ins] = (np.array(hexa('#40584b')) * .8 * lou[..., None])[ins]; w.r[ins] = .6; mid = ins & (abs(X - cx) < .03); w.c[mid] = .05
            w.put(b * 3.2 - .16, y + .4, .32, 5.5, None, .1)
    w.done('arches', .7)

def simple(name, sc, colour=None, size=N, m=512, gain=1):
    c, n, r = sc; save(name, (tint(c, hexa(colour)) if colour else c) * gain, n, r, size, m)
def glass():
    w = Wall(scan('plaster017'), '#8d979c', 12.8)
    for f in range(4):
        w.put(0, f * 3.2, 12.8, .85, '#54656e', .0, .22)
        for b in range(8): w.put(b * 1.6 + .04, f * 3.2 + .9, 1.52, 2.25, np.array([.05, .085, .1]) * rng.uniform(.75, 1.35), -.05, .05)
        w.put(0, f * 3.2 + .82, 12.8, .08, '#b8bfc2', .05, .35)
    for b in range(9): w.put(b * 1.6 - .04, 0, .08, 12.8, '#b8bfc2', .07, .35)
    w.done('glass', .25)
def container():
    c, n, r = scan('corr002'); parts = []; W = [None] * 3; k = N // 2
    for i, col in enumerate(['#8f3a2d', '#2c5878', '#a8752c', '#4d6b52']):
        x = tint(c, hexa(col)); rust = np.clip(noise(5, 40 + i, stretch=.35) * .45 - .55 + noise(30, 50 + i) * .25, 0, 1)[..., None]; W_ = x * (1 - rust) + np.array([.28, .13, .07]) * rust; parts.append(np.asarray(Image.fromarray((np.clip(W_, 0, 1) * 255).astype(np.uint8)).crop((0, i * N // 4, N, (i + 1) * N // 4))).astype(np.float32) / 255)
    col = np.vstack(parts); e = N // 4
    for i in range(4): col[i * e:i * e + 9] *= .45; col[(i + 1) * e - 9:(i + 1) * e] *= .5
    save('container', col, np.dstack([n[..., 0], n[..., 1] * .3, n[..., 2]]), np.full((N, N), .55, np.float32))

def road():
    a, b = scan('road3'), scan('road'); k = np.clip(noise(70, 3) * .8 - .1, 0, 1)[..., None]; c = a[0] / a[0].mean() * (1 - k) + b[0] / b[0].mean() * k; save('road', c * .4 * (1 + .1 * noise(50, 9)[..., None]), a[1] * (1 - k) + b[1] * k, (a[2] * (1 - k[..., 0]) + b[2] * k[..., 0]) * .9)
def leaves():
    """Left: a spray of mango-like leaves. Right: a palm frond. Both built from scanned leaves, with see-through background."""
    c = Image.open(f'{SRC}/leaf_Color.jpg').convert('RGB'); o = Image.open(f'{SRC}/leaf_Opacity.jpg').convert('L').resize(c.size); c.putalpha(o); w, h = c.size; a = np.asarray(o) > 128; bits = []
    cols = np.where(a.any(0))[0]; rows = np.where(a.any(1))[0]; cut = lambda v: np.split(v, np.where(np.diff(v) > 6)[0] + 1)
    for r in cut(rows):
        for q in cut(np.where(a[r[0]:r[-1]].any(0))[0]):
            if len(q) > 40 and len(r) > 80: bits.append(c.crop((q[0], r[0], q[-1], r[-1])))
    print(len(bits), 'leaves'); sheet = Image.new('RGBA', (1024, 1024), (52, 74, 28, 0)); r = np.random.default_rng(3)
    def leaf(x, y, ang, length, wide, shade):
        im = bits[int(r.integers(len(bits)))].resize((max(2, int(wide)), int(length)), Image.LANCZOS); big = Image.new('RGBA', (int(length * 2), int(length * 2))); big.paste(im, (int(length - wide / 2), 0)); big = big.rotate(-ang, Image.BICUBIC)
        q = np.asarray(big).astype(np.float32); q[..., :3] *= shade * np.array([.86, .93, .62]); big = Image.fromarray(np.clip(q, 0, 255).astype(np.uint8)); sheet.alpha_composite(big, (max(0, int(x - length)), max(0, int(y - length)))) if x - length >= 0 and y - length >= 0 else None
    for layer in range(3):
        for i in range(64):
            d = r.uniform(0, 1) ** .75 * 135; t = r.uniform(0, 2 * np.pi); leaf(256 + np.cos(t) * d, 512 + np.sin(t) * d * 1.75, np.degrees(t) + 90 + r.uniform(-45, 45), r.uniform(80, 118), r.uniform(24, 34), .45 + .28 * layer + r.uniform(-.08, .1))
    d = ImageDraw.Draw(sheet); d.line([(768, 1020), (768, 30)], fill=(120, 128, 60, 255), width=9)
    for i in range(64):
        y = 985 - i * 14.6; l = 215 * np.sin(np.pi * min(1, (i + 5) / 62)) ** .55 + 20
        for sd in (-1, 1): leaf(768, y, sd * (62 - i * .5) , min(l, 236), 17, r.uniform(.6, 1.05))
    arr = np.asarray(sheet).astype(np.float32); al = arr[..., 3:4] / 255; col = arr[..., :3] / 255; soft = blur(col * al, 6) / np.maximum(blur(np.repeat(al, 3, 2), 6), .02); col = col * al + np.clip(soft, 0, 1) * (1 - al); Image.fromarray((np.clip(np.dstack([col, al]), 0, 1) * 255).astype(np.uint8)).save(f'{OUT}/leaves.png')
def hdr(path):
    f = open(path, 'rb'); 
    while f.readline().strip(): pass
    q = f.readline().split(); h, w = int(q[1]), int(q[3]); d = np.frombuffer(f.read(), np.uint8); o = np.zeros((h, w, 4), np.uint8); p = 0
    for y in range(h):
        p += 4
        for ch in range(4):
            x = 0
            while x < w:
                n = int(d[p])
                if n > 128: o[y, x:x + n - 128, ch] = d[p + 1]; x += n - 128; p += 2
                else: o[y, x:x + n, ch] = d[p + 1:p + 1 + n]; x += n; p += n + 1
    return o[..., :3].astype(np.float32) * np.exp2(o[..., 3:4].astype(np.float32) - 136)
def sky():
    """The sky picture, plus sky.bytes: light from every direction, sharp to blurry, for reflections."""
    s = hdr(f'{SRC}/kloofendal_48d_partly_cloudy_puresky.hdr'); h, w = s.shape[:2]; lum = s.mean(2); y, x = np.unravel_index(lum.argmax(), lum.shape); az, el = (x + .5) / w * 2 * np.pi - np.pi, np.pi / 2 - (y + .5) / h * np.pi; print('sun azimuth', round(np.degrees(az), 1), 'height', round(np.degrees(el), 1)); s = np.minimum(s, 6)
    s *= .62 / s[:h // 2].mean(); haze = s[int(h * .47):int(h * .495)].mean((0, 1)); ground = np.array([.30, .24, .18]) * .9; t = np.clip((np.arange(h) / h - .5) * 24, 0, 1)[:, None, None]; s = np.where(np.arange(h)[:, None, None] < h // 2, s, haze * (1 - t) + ground * t).astype(np.float32); print('haze', haze.round(3), 'zenith', s[:h // 6].mean((0, 1)).round(3))
    Image.fromarray((np.sqrt(np.clip(s[:h // 2] / 4, 0, 1)) * 255).astype(np.uint8)).save(f'{OUT}/skydome.jpg', quality=92)
    small = np.asarray(s).reshape(h // 8, 8, w // 8, 8, 3).mean((1, 3)); sh, sw = small.shape[:2]; th = (np.arange(sh) + .5) / sh * np.pi; ph = (np.arange(sw) + .5) / sw * 2 * np.pi - np.pi; T, P = np.meshgrid(th, ph, indexing='ij'); D = np.stack([np.sin(T) * np.sin(P), np.sin(T) * np.cos(P), -np.cos(T)], -1).reshape(-1, 3); C = small.reshape(-1, 3); A = np.sin(T).reshape(-1)
    face = [lambda u, v: (1, -v, -u), lambda u, v: (-1, -v, u), lambda u, v: (u, 1, v), lambda u, v: (u, -1, -v), lambda u, v: (u, -v, 1), lambda u, v: (-u, -v, -1)]; out = []; size = 64; power = [0, 900, 160, 40, 12, 4, 1.5]
    for m in range(7):
        n = size >> m; g = (np.arange(n) + .5) / n * 2 - 1; U, V = np.meshgrid(g, g)
        for fc in face:
            d = np.stack([np.broadcast_to(np.float32(c), U.shape) for c in fc(U, V)], -1).astype(np.float32); d /= np.linalg.norm(d, axis=-1, keepdims=True); d = d.reshape(-1, 3)
            if m == 0: yy = np.clip((np.arccos(np.clip(-d[:, 2], -1, 1)) / np.pi * h).astype(int), 0, h - 1); xx = ((np.arctan2(d[:, 0], d[:, 1]) / 2 / np.pi + .5) * w).astype(int) % w; q = s[yy, xx]
            else: W = np.maximum(d @ D.T, 0) ** power[m] * A; q = (W @ C) / W.sum(1, keepdims=True)
            out.append(np.column_stack([q, np.ones(len(q))]).astype(np.float16).tobytes())
    open(f'{OUT}/sky.bytes', 'wb').write(b''.join(out)); 
    for nm, v in (('up', (0, 0, -1)), ('side', (1, 0, 0)), ('down', (0, 0, 1))): W = np.maximum(D @ np.array(v), 0) * A; print('ambient', nm, ((W @ C) / W.sum()).round(3))
road(); leaves(); sky(); b = scan('bark'); simple('bark', b, '#7d6a55', 512, 256); simple('soil', scan('dirt_aerial_03', kind='ph'), '#a98660', gain=1.05); simple('concrete', scan('plaster006'), '#a8a297'); simple('iron', scan('corr003'), '#a9aaa6'); simple('rust', scan('corr007C')); simple('warehouse', scan('corr005'), '#b3bcc0')
p17, p15 = scan('plaster017'), scan('plaster015'); flats('flats_cream', '#e2d5b8', p15, balcony=True); flats('flats_teal', '#8fb5b1', p17, fins=True, band='#d9d5c8'); flats('flats_clay', '#c98f6c', p15, balcony=True, bars=.8); flats('flats_white', '#dcdad2', p17, bars=.2)
glass(); shops(); arches(); container(); print(sorted(os.listdir(OUT)))
