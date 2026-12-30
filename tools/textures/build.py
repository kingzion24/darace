"""Paints the game's surface textures. Everything is made up here by code, brush stroke by brush stroke; no photos are needed.

python3 tools/textures/build.py [folder with the sky photo] ; needs numpy and Pillow. With the word ads in place of the folder it paints only the billboards, with the word iron only the sheets, with the word street only the pictures for the start streets, with the word relief only the depth in the second pictures.
Each surface gets two pictures: name.jpg (colour, shade already in it) and name_m.png
(red, green: surface direction; blue: roughness; alpha: the height, or on iron, rust and warehouse how much is NOT bare metal). The sky is only made again if you give the folder with
kloofendal_48d_partly_cloudy_puresky.hdr from Poly Haven.
"""
import sys, os, glob, numpy as np
from PIL import Image, ImageFilter, ImageDraw, ImageFont
SRC = sys.argv[1] if len(sys.argv) > 1 else ''; ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../..'); OUT = os.path.join(ROOT, 'unity/Assets/Resources/Surfaces'); os.makedirs(OUT, exist_ok=True)
FONT = os.path.join(ROOT, 'unity/Assets/Resources/Fonts/'); rng = np.random.default_rng(7); N = 1024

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
def save(name, col, nrm, rough, size=N, msize=512, brush=2, metal=None):
    c = Image.fromarray((np.clip(painterly(col.astype(np.float32), brush) if brush else col, 0, 1) * 255).astype(np.uint8)); c.resize((size, size), Image.LANCZOS).save(f'{OUT}/{name}.jpg', quality=88)
    m = np.dstack([nrm[..., 0] * .5 + .5, nrm[..., 1] * .5 + .5, rough] + ([] if metal is None else [1 - metal])); Image.fromarray((np.clip(m, 0, 1) * 255).astype(np.uint8)).resize((msize, msize), Image.LANCZOS).save(f'{OUT}/{name}_m.png')
def painterly(c, r=3):
    """Makes a picture look brushed: every point takes the calmest colour of the four patches around it."""
    def box(a):
        for ax in (0, 1): k = np.cumsum(np.concatenate([a[-r - 1:], a, a[:r]] if ax == 0 else [a[:, -r - 1:], a, a[:, :r]], ax), ax, dtype=np.float64); a = ((k[2 * r + 1:] - k[:-2 * r - 1]) if ax == 0 else (k[:, 2 * r + 1:] - k[:, :-2 * r - 1])) / (2 * r + 1)
        return a.astype(np.float32)
    m, v = box(c), box((c * c).sum(2, keepdims=True)); v = v - (m * m).sum(2, keepdims=True); best, out = np.full(v.shape, 9, np.float32), m
    for dy in (-r, r):
        for dx in (-r, r): vv = np.roll(v, (dy, dx), (0, 1)); k = vv < best; best = np.where(k, vv, best); out = np.where(k, np.roll(m, (dy, dx), (0, 1)), out)
    return out
def strokes(colours, n, length, width, seed, angle=0, spread=.5, back=None, size=N):
    """Fills a tile with n brush strokes. Which colour goes where follows slow noise, so tones gather in patches."""
    r = np.random.default_rng(seed); im = Image.new('RGB', (size, size), tuple(int(v * 255) for v in (back or colours[0]))); d = ImageDraw.Draw(im); tone = noise(55, seed + 1, (size, size)); cols = np.array(colours)
    x, y = r.uniform(0, size, n), r.uniform(0, size, n); t = np.clip(((tone[y.astype(int), x.astype(int)] * .75 + r.standard_normal(n) * .75) * .22 + .5) * len(cols), 0, len(cols) - 1).astype(int); a = angle + r.uniform(-spread, spread, n); l = length * r.uniform(.5, 1.3, n); f = r.uniform(.9, 1.1, n)
    for i in range(n):
        dx, dy = np.cos(a[i]) * l[i], np.sin(a[i]) * l[i]; c = tuple(int(min(255, v * f[i] * 255)) for v in cols[t[i]])
        for ox in (0, -size) if x[i] + dx > size or x[i] + dx < 0 else (0,):
            ox = -ox if x[i] + dx < 0 else ox
            for oy in (0, -size) if y[i] + dy > size or y[i] + dy < 0 else (0,): oy = -oy if y[i] + dy < 0 else oy; d.line([(x[i] + ox, y[i] + oy), (x[i] + dx + ox, y[i] + dy + oy)], fill=c, width=width)
    return np.asarray(im, np.float32) / 255
def scan(kind):
    """A plain painted material: colour, direction, roughness."""
    Y, X = np.mgrid[0:N, 0:N].astype(np.float32); flat = np.dstack([np.zeros((N, N)), np.zeros((N, N)), np.ones((N, N))]).astype(np.float32); rough = np.full((N, N), .85, np.float32); seed = sum(map(ord, kind))
    if kind == 'plaster': c = 1 + noise(5, seed) * .015 + noise(16, seed + 1) * .025 + noise(60, seed + 2) * .035; return np.repeat(c[..., None], 3, 2) * .8, flat, rough
    if kind == 'iron': # corrugated sheets, ridges running up and down
        w = np.cos(X / N * 2 * np.pi * 16); lap = (Y % (N // 2)) < 7; c = .74 + .16 * w + noise(2.5, seed, stretch=12) * .03 + noise(50, seed + 1) * .04 - lap * .22; return np.repeat(c[..., None], 3, 2), np.dstack([np.sin(X / N * 2 * np.pi * 16) * .42, np.zeros((N, N)), np.full((N, N), .9)]).astype(np.float32), np.full((N, N), .5, np.float32)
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
    def window(s, x, y, w, h, panes=2, frame='#f6f0e2', bars=False, deep=.16):
        s.put(x - .07, y - .07, w + .14, h + .14, None, .03); s.put(x, y, w, h, frame, -deep, .5); f = .05; pw = (w - f) / panes
        for i in range(panes):
            q = rng.random(); b = s.put(x + f + i * pw, y + f, pw - f, h - 2 * f, (0, 0, 0), -deep - .03, .07); hh, ww = b[0].stop - b[0].start, b[1].stop - b[1].start; v = np.linspace(1, 0, hh)[:, None] * .7 + np.linspace(0, .3, ww)[None]; s.c[b] = (np.array([.12, .19, .27]) + v[..., None] * np.array([.17, .23, .25])) * rng.uniform(.8, 1.15)
            if q < .45: # curtain behind the glass
                cur = np.array(hexa(str(rng.choice(['#e8d9b8', '#9fc0c8', '#d99a72', '#c9c07a', '#f0e6d2'])))) * .72; top = rng.uniform(.3, 1); bb = s.box(x + f + i * pw, y + f + (h - 2 * f) * (1 - top), pw - f, (h - 2 * f) * top); fold = .8 + .2 * np.sin(np.arange(bb[1].stop - bb[1].start) * .55); s.c[bb] = cur * fold[None, :, None]; s.r[bb] = .16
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
    def done(s, name, wear=.4, msize=1024, brush=2):
        streak = np.clip(noise(2.5, 11, stretch=14) * .5 + .1, 0, 1) * .3 * wear; low = np.clip(noise(40, 5) * .5 + .3, 0, 1) * .22 * wear; g = np.clip(s.grime * wear * 1.3 + streak + low, 0, .8)[..., None]
        flat = (s.r > .3)[..., None]; col = s.c * (1 - g * flat) + s.c * np.array([.62, .5, .4]) * g * flat
        shade = np.clip(1 + (s.h - blur(s.h, .22 * s.k)) * 2.6, .45, 1.12) * np.clip(1 + (s.h - blur(s.h, .07 * s.k)) * 3, .55, 1.08); over = np.clip(np.roll(blur(s.h, 2), int(.28 * s.k), 0) - s.h, 0, .5) * 1.3
        col = col * (shade * (1 - np.clip(over, 0, .5)))[..., None]; nn = normal(blur(s.h, 1.1), s.k, .55); m = flat.astype(np.float32); n = nn + np.dstack([s.n[..., 0], s.n[..., 1], np.zeros((N, N))]) * .6 * m; save(name, col, n, s.r, msize=msize, brush=brush)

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
                w.put(x + .3, y + .3, 2.6, 2.6, None, -.55); b_ = w.box(x + .3, y + .3, 2.6, 2.6); w.c[b_] *= .74; w.window(x + .6, y + .35, .95, 2.15, 1, deep=.62); w.window(x + 1.75, y + 1.1, .9, 1.35, 1, deep=.62); w.h[w.box(x + 1.68, y + .3, .06, 2.5)] = -.55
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
    c, n, r = scan('plaster'); sh, sn, sr = scan('iron'); W = Wall((c, n, r), '#d8cdb4', 12.8)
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
    W.done('shops', brush=0)

def arches():
    w = Wall(scan('plaster'), '#e9e2d0', 12.8); Y, X = np.mgrid[0:N, 0:N]; X = X / w.k; Yb = (N - Y) / w.k
    for f in range(2):
        y = f * 6.4; w.put(0, y + 5.95, 12.8, .3, '#f3eee1', .16, .8); w.put(0, y, 12.8, .4, '#a99f8c', .05, .9)
        for b in range(4):
            cx = b * 3.2 + 1.6
            for y0, h, r in ((y + .4, 2.1, .95), (y + 4.0, .9, .62)):
                ins = ((abs(X - cx) < r) & (Yb > y0) & (Yb < y0 + h)) | ((np.hypot(X - cx, Yb - y0 - h) < r) & (Yb >= y0 + h)); ring = (((abs(X - cx) < r + .13) & (Yb > y0) & (Yb < y0 + h)) | ((np.hypot(X - cx, Yb - y0 - h) < r + .13) & (Yb >= y0 + h))) & ~ins; w.h[ring] = .06; w.h[ins] = -.4
                lou = .75 + .25 * np.sin(Yb * 52); w.c[ins] = (np.array(hexa('#4f8a6d')) * .8 * lou[..., None])[ins]; w.r[ins] = .6; mid = ins & (abs(X - cx) < .03); w.c[mid] = .05
            w.put(b * 3.2 - .16, y + .4, .32, 5.5, None, .1)
    w.done('arches', .7)

def simple(name, sc, colour=None, size=N, m=512, gain=1, metal=None):
    c, n, r = sc; save(name, (tint(c, hexa(colour)) if colour else c) * gain, n, r, size, m, metal=metal)
def sheets():
    """Mabati: new-looking iron, the same on warehouse walls, and rusty. Rain leaves dull streaks down the sheets, where they mirror less; rust does not mirror at all."""
    c, n, r = scan('iron'); dull = np.clip(noise(5, 72, stretch=9) * .3 + noise(45, 73) * .25 + .4, 0, 1); worn = .4 + .3 * dull
    simple('iron', (c, n, worn), '#c9cbc9', m=256, metal=.8 - .3 * dull); simple('warehouse', (c, n, worn), '#bccad0', m=256, metal=.55 - .25 * dull)
    k = np.clip(noise(12, 71, stretch=3) * .4 + .35, 0, 1); simple('rust', (tint(c, hexa('#a8582f')) * k[..., None] + tint(c, hexa('#c08a5c')) * (1 - k[..., None]), n, .6 + .3 * k), m=256, metal=np.clip(.5 - k, 0, 1) * .7)
def glass():
    w = Wall(scan('plaster'), '#8d979c', 12.8)
    for f in range(4):
        w.put(0, f * 3.2, 12.8, .85, '#6f97a5', .0, .22)
        for b in range(8):
            w.put(b * 1.6 + .04, f * 3.2 + .9, 1.52, 2.25, (0, 0, 0), -.05, .05); q = w.box(b * 1.6 + .04, f * 3.2 + .9, 1.52, 2.25); w.c[q] = (np.array([.13, .25, .33]) + np.linspace(1, 0, q[0].stop - q[0].start)[:, None, None] * np.array([.14, .24, .26])) * rng.uniform(.8, 1.2)
        w.put(0, f * 3.2 + .82, 12.8, .08, '#e6e8e2', .05, .35)
    for b in range(9): w.put(b * 1.6 - .04, 0, .08, 12.8, '#e6e8e2', .07, .35)
    w.done('glass', .25)
def container():
    c, n, r = scan('iron'); parts = []; W = [None] * 3; k = N // 2
    for i, col in enumerate(['#8f3a2d', '#2c5878', '#a8752c', '#4d6b52']):
        x = tint(c, hexa(col)); rust = np.clip(noise(5, 40 + i, stretch=.35) * .45 - .55 + noise(30, 50 + i) * .25, 0, 1)[..., None]; W_ = x * (1 - rust) + np.array([.28, .13, .07]) * rust; parts.append(np.asarray(Image.fromarray((np.clip(W_, 0, 1) * 255).astype(np.uint8)).crop((0, i * N // 4, N, (i + 1) * N // 4))).astype(np.float32) / 255)
    col = np.vstack(parts); e = N // 4
    for i in range(4): col[i * e:i * e + 9] *= .45; col[(i + 1) * e - 9:(i + 1) * e] *= .5
    save('container', col, np.dstack([n[..., 0], n[..., 1] * .3, n[..., 2]]), np.full((N, N), .55, np.float32))

UP = np.dstack([np.zeros((N, N)), np.zeros((N, N)), np.ones((N, N))]).astype(np.float32)
def shape(h, metres, strength=1):
    n = normal(h, N / metres, strength); return n
def road():
    """Smooth tarmac, a little purple in the shade and brown where it has dried, with a few patches."""
    c = strokes([hexa(v) for v in ('#5b5458', '#625a5c', '#6a615f', '#716762', '#5f585c')], 9000, 60, 9, 11, 0, 3.2); c = blur(c, 6) * (1 + noise(1.1, 12)[..., None] * .028) * (1 + noise(80, 13)[..., None] * .035)
    save('road', c, shape(noise(2, 14) * .0014, 8), .86 + .05 * noise(30, 15))
def soil():
    c = strokes([hexa(v) for v in ('#b98a55', '#c49862', '#cfa670', '#d9b27c', '#b3804c')], 16000, 26, 7, 21, .3, 1.6); r = np.random.default_rng(22); im = Image.fromarray((blur(c, 1.2) * 255).clip(0, 255).astype(np.uint8)); d = ImageDraw.Draw(im)
    for i in range(420): x, y, q = r.uniform(8, N - 8), r.uniform(8, N - 8), r.uniform(2, 5); d.ellipse([x - q, y - q * .7 + 2, x + q, y + q * .7 + 2], fill='#94693f'); d.ellipse([x - q, y - q * .7, x + q, y + q * .7], fill=str(r.choice(['#dcc09a', '#cfae84', '#e4cda9'])))
    save('soil', np.asarray(im, np.float32) / 255, shape(noise(9, 23) * .012, 7), .92 + 0 * noise(30, 24))
def grass():
    """Short blades in clumps: dark at the root, yellow-green at the tip. The blue of grass_m says where bare earth shows through."""
    c = strokes([hexa(v) for v in ('#4f7a27', '#5c8a2d', '#6b9a34', '#7daa3d', '#92b648', '#a8c257')], 60000, 26, 4, 31, -np.pi / 2, .7, hexa('#466d22')); save('grass', c, shape(noise(5, 33) * .012, 7), np.clip(.5 + noise(48, 34) * .2 + noise(14, 35) * .06, 0, 1))
def slabs():
    """Pale paving slabs, half a metre each, every one a slightly different tone. The picture is 4 m wide."""
    r = np.random.default_rng(41); e = N // 8; c = np.zeros((N, N, 3), np.float32); h = np.zeros((N, N), np.float32); tones = [hexa(v) for v in ('#ddcdb0', '#d5c4a6', '#e4d6bb', '#cfbd9f', '#dacbb4', '#d8c2a2')]
    for j in range(8):
        for i in range(8):
            ox = e // 2 if j % 2 else 0; xs = (np.arange(e) + i * e + ox) % N; ys = np.arange(e) + j * e; t = np.array(tones[int(r.integers(6))]) * r.uniform(.95, 1.04); Y, X = np.mgrid[0:e, 0:e]; edge = np.minimum(np.minimum(X, e - 1 - X), np.minimum(Y, e - 1 - Y)); k = np.clip((edge - 2) / 4, 0, 1)
            light = 1 + .06 * np.clip(1 - np.minimum(X, Y) / 14, 0, 1) - .07 * np.clip(1 - np.minimum(e - 1 - X, e - 1 - Y) / 14, 0, 1); c[np.ix_(ys, xs)] = (np.array(hexa('#8d7f68')) * (1 - k[..., None]) + t * k[..., None] * light[..., None]); h[np.ix_(ys, xs)] = k * .012
    c *= 1 + (noise(9, 42) * .02 + noise(60, 43) * .025)[..., None]; save('slabs', c, shape(blur(h, 1.5), 4), .82 + 0 * h)
def tiles():
    """Curved roof tiles in rows, almost white so that the game can colour them. The picture is 4 m wide."""
    r = np.random.default_rng(51); Y, X = np.mgrid[0:N, 0:N].astype(np.float32); rows, cols = 10, 14; v = Y / N * rows; row = np.floor(v); f = v - row; u = X / N * cols + (row % 2) * .5; col = np.floor(u) % cols; g = u - np.floor(u); tone = r.uniform(.78, 1.04, (rows, cols))[row.astype(int), col.astype(int)]; hue = r.uniform(-.05, .05, (rows, cols))[row.astype(int), col.astype(int)]
    curve = np.sin(g * np.pi); light = (.62 + .38 * curve ** .6) * (.8 + .24 * f) * (1 - .5 * np.clip((.1 - f) / .1, 0, 1)); c = (.86 * tone * light)[..., None] * np.dstack([1 + hue, np.ones_like(hue), 1 - hue]) * (1 + noise(3, 52) * .02)[..., None]
    save('tiles', c, shape(blur(curve * .035 + f * .03, 1.5), 4), np.full((N, N), .72, np.float32))
def bark():
    c = strokes([hexa(v) for v in ('#6d4f3a', '#7f5f45', '#937255', '#a68565', '#5c4231')], 5000, 80, 9, 61, np.pi / 2, .12); save('bark', c, shape(noise(5, 62, stretch=.2) * .03, 1.5), np.full((N, N), .9, np.float32), 512, 256)
def leaves(name='leaves', greens=('#2f5a1c', '#437522', '#5f932b', '#83b038', '#a9c94a', '#cbdc62'), big=1):
    """One see-through sheet. Top left: a round spray of leaves. Bottom left: a tuft of grass, and under it a bunch of
    bougainvillea and a bunch of yellow flowers. Right: a palm frond."""
    S = 2; sheet = Image.new('RGBA', (N * S, N * S), (70, 100, 30, 0)); d = ImageDraw.Draw(sheet); r = np.random.default_rng(3)
    def leaf(x, y, ang, l, w, col, vein=1.16):
        """A pointed leaf from (x, y): one half lit, the other in shade."""
        a = np.radians(ang); ux, uy = np.cos(a), np.sin(a); t = np.linspace(0, 1, 9); wide = w / 2 * np.sin(np.pi * t ** .75); P = lambda k, e: ((x + ux * l * t[k] - uy * wide[k] * e) * S, (y + uy * l * t[k] + ux * wide[k] * e) * S)
        for e, g in ((1, vein), (-1, .86)): d.polygon([P(k, 0) for k in range(9)] + [P(k, e) for k in range(8, -1, -1)], fill=tuple(int(min(255, v * 255 * g)) for v in col) + (255,))
    ramp = [np.array(hexa(v)) for v in greens]; pick = lambda k: ramp[int(np.clip(k, 0, 4))] * (1 - k % 1) + ramp[int(np.clip(k + 1, 0, 5))] * (k % 1)
    for i in range(330): # outside and dark first, middle and light last
        k = i / 330; q = (1 - k) ** .55 * 172; a = r.uniform(0, 360); leaf(256 + np.cos(np.radians(a)) * q, 256 + np.sin(np.radians(a)) * q, a + r.uniform(-55, 55), r.uniform(48, 74) * big, r.uniform(21, 29) * big, pick(np.clip(.2 + k * 3.8 + r.uniform(-.8, .8), 0, 4.9)))
    for i in range(170): k = i / 170; x = r.uniform(70, 440); leaf(x, 764, -90 + (x - 256) * .16 + r.uniform(-16, 16), r.uniform(90, 225) * (1 - .5 * abs(x - 256) / 200), r.uniform(9, 15), pick(np.clip(1 + k * 3 + r.uniform(-.6, .6), 0, 4.9)))
    for x0, cols in ((128, ('#a91f6b', '#cf3485', '#e85aa2', '#f48cc0')), (384, ('#d98a12', '#efaa1e', '#f8c93a', '#fde27a'))):
        for i in range(70): a = r.uniform(0, 360); q = r.uniform(.2, 1) * 62; leaf(x0 + np.cos(np.radians(a)) * q, 896 + np.sin(np.radians(a)) * q, a + r.uniform(-40, 40), r.uniform(38, 54), r.uniform(17, 23), pick(r.uniform(.3, 3)))
        for i in range(62):
            a = r.uniform(0, 360); q = r.uniform(0, 1) ** .6 * 88; x, y, z = x0 + np.cos(np.radians(a)) * q, 896 + np.sin(np.radians(a)) * q, r.uniform(0, 360); c = np.array(hexa(cols[int(min(3, i / 62 * 3 + r.uniform(0, 1.2)))]))
            for t in range(4): leaf(x, y, z + t * 90, 21, 20, c * r.uniform(.93, 1.05), 1.08)
    for i in range(60):
        y = 990 - i * 15.2; l = min(236, 218 * np.sin(np.pi * min(1, (i + 5) / 62)) ** .55 + 20); d.line([(768 * S, (y + 20) * S), (768 * S, y * S)], fill=(150, 150, 70, 255), width=9 * S)
        for sd in (-1, 1): leaf(768, y, -90 + sd * (62 - i * .5), l, 21, pick(np.clip(r.uniform(1.2, 3.2) + (sd > 0) * .7, 0, 4.9)))
    arr = np.asarray(sheet.resize((N, N), Image.LANCZOS)).astype(np.float32); al = arr[..., 3:4] / 255; col = arr[..., :3] / 255; soft = blur(col * al, 6) / np.maximum(blur(np.repeat(al, 3, 2), 6), .02); col = np.where(al > .05, col, np.clip(soft, 0, 1)); Image.fromarray((np.clip(np.dstack([col, al]), 0, 1) * 255).astype(np.uint8)).save(f'{OUT}/{name}.png')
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
def ads():
    """What hangs on billboards (six wide pictures) and on light poles (six tall ones in the bottom row). All made up: our own game, and goods that no real company sells. To show a
    real one, draw it into its square here, or paint over ads.jpg: every wide square is 512 x 256, every tall one 170 x 256."""
    S = 2; im = Image.new('RGB', (N * S, N * S)); big = lambda s: ImageFont.truetype(FONT + 'Bungee.ttf', int(s * S)); text = lambda s: ImageFont.truetype(FONT + 'BarlowCondensed-Bold.ttf', int(s * S))
    def sky(w, h, top, low):
        t = np.linspace(0, 1, h * S, dtype=np.float32)[:, None, None]; a = (np.array(hexa(top)) * (1 - t) + np.array(hexa(low)) * t) * 255; return Image.fromarray(np.broadcast_to(a, (h * S, w * S, 3)).astype(np.uint8).copy())
    def card(w, h, top, low, draw):
        p = sky(w, h, top, low); d = ImageDraw.Draw(p); s = lambda *v: [q * S for q in v]
        class Pen:
            dot = lambda _, x, y, r, c: d.ellipse(s(x - r, y - r, x + r, y + r), fill=c)
            oval = lambda _, x, y, a, b, c: d.ellipse(s(x - a, y - b, x + a, y + b), fill=c)
            box = lambda _, x0, y0, x1, y1, c, r=0: d.rounded_rectangle(s(x0, y0, x1, y1), r * S, fill=c)
            poly = lambda _, c, *v: d.polygon(s(*v), fill=c)
            line = lambda _, c, wide, *v: d.line(s(*v), fill=c, width=int(wide * S), joint='curve')
            def say(_, x, y, words, font, c, most=9999, at='lm'):
                while d.textlength(words, font) > most * S: font = font.font_variant(size=font.size - 2)
                d.text((x * S, y * S), words, font=font, fill=c, anchor=at)
        draw(Pen(), w, h); return p
    def waves(p, w, h, y, colours):
        for i, c in enumerate(colours):
            l = []; [l.extend((x, y + i * 13 + 4 * np.sin(x / 17 + i * 1.9))) for x in range(0, w + 9, 8)]; p.poly(c, *l, w, h, 0, h)
    def dhow(p, x, y, k): p.poly('#5b3320', x - 46 * k, y, x + 50 * k, y - 4 * k, x + 34 * k, y + 15 * k, x - 32 * k, y + 15 * k); p.line('#3f2416', 3 * k, x - 4 * k, y, x - 4 * k, y - 74 * k); p.poly('#fbf3df', x - 40 * k, y - 10 * k, x + 34 * k, y - 84 * k, x + 38 * k, y - 8 * k)
    def palm(p, x, y, k):
        p.line('#4c3423', 6 * k, x, y, x + 6 * k, y - 40 * k, x + 3 * k, y - 78 * k)
        for a in range(0, 360, 45): c, s = np.cos(np.radians(a)), np.sin(np.radians(a)); p.line('#2f7a3a', 6 * k, x + 3 * k, y - 78 * k, x + 3 * k + 20 * k * c, y - 86 * k + 14 * k * s, x + 3 * k + 36 * k * c, y - 72 * k + 18 * k * s)
    def cup(p, x, y, k):
        p.oval(x, y + 40 * k, 58 * k, 12 * k, '#e9dcc3'); p.box(x - 36 * k, y - 26 * k, x + 36 * k, y + 36 * k, '#fff8ea', 16 * k); p.oval(x, y - 24 * k, 36 * k, 10 * k, '#4a2613'); p.line('#fff8ea', 9 * k, x + 34 * k, y - 10 * k, x + 54 * k, y - 4 * k, x + 50 * k, y + 16 * k, x + 32 * k, y + 20 * k)
        for i in (-14, 6): p.line('#f0d9b5', 4 * k, x + i * k, y - 42 * k, x + (i + 9) * k, y - 54 * k, x + i * k, y - 66 * k, x + (i + 9) * k, y - 80 * k)
    def mango(p, x, y, r): p.oval(x, y, r, r * 1.15, '#f39a1e'); p.oval(x - r * .3, y - r * .3, r * .5, r * .62, '#fbc04a'); p.oval(x + r * .5, y - r * 1.15, r * .55, r * .22, '#3f8f3a')
    def glass(p, x, y, k): p.poly('#ffffff', x - 30 * k, y - 56 * k, x + 30 * k, y - 56 * k, x + 23 * k, y + 52 * k, x - 23 * k, y + 52 * k); p.poly('#f79b1f', x - 26 * k, y - 38 * k, x + 26 * k, y - 38 * k, x + 20 * k, y + 48 * k, x - 20 * k, y + 48 * k); p.line('#d6322c', 6 * k, x + 4 * k, y - 20 * k, x + 24 * k, y - 84 * k)
    def phone(p, x, y, k, c): p.box(x - 32 * k, y - 60 * k, x + 32 * k, y + 60 * k, '#16181d', 10 * k); p.box(x - 27 * k, y - 52 * k, x + 27 * k, y + 52 * k, c, 5 * k); [p.box(x - 20 * k + i * 14 * k, y + 24 * k - i * 14 * k, x - 10 * k + i * 14 * k, y + 34 * k, '#ffffff', 2 * k) for i in range(3)]
    def bajaji(p, x, y, k):
        p.poly('#1d63b5', x - 56 * k, y + 20 * k, x - 50 * k, y - 34 * k, x + 22 * k, y - 38 * k, x + 50 * k, y - 4 * k, x + 58 * k, y + 20 * k); p.poly('#f3c22b', x - 56 * k, y - 28 * k, x - 48 * k, y - 48 * k, x + 24 * k, y - 48 * k, x + 34 * k, y - 28 * k); p.poly('#cfe8f2', x + 6 * k, y - 26 * k, x + 24 * k, y - 26 * k, x + 40 * k, y - 4 * k, x + 6 * k, y - 4 * k); p.box(x - 40 * k, y - 26 * k, x - 4 * k, y + 6 * k, '#17202b', 3 * k)
        for q in (-34, 40): p.dot(x + q * k, y + 22 * k, 13 * k, '#191919'); p.dot(x + q * k, y + 22 * k, 6 * k, '#b9bcc0')
    def karibu(p, w, h): p.dot(380, 92, 46, '#ffe9a8'); waves(p, w, h, 178, ['#1d8a94', '#16747f', '#0f5c68']); dhow(p, 392, 186, 1.1); palm(p, 474, 214, 1.15); p.say(26, 74, 'KARIBU', big(56), '#ffffff', 300); p.say(28, 126, 'DAR ES SALAAM', big(34), '#ffe08a', 300); p.say(30, 226, 'Bandari ya salama', text(27), '#dff4f2')
    def game(p, w, h): p.poly('#2b2f36', 0, 256, 512, 256, 512, 196, 0, 214); [p.poly('#f5e7bd', x, 234 - x * .03, x + 44, 233 - x * .03, x + 42, 239 - x * .03, x - 3, 240 - x * .03) for x in range(20, 500, 88)]; bajaji(p, 416, 172, 1.35); p.say(24, 62, 'DO YOU', big(46), '#ffffff', 280); p.say(24, 112, 'KNOW DAR?', big(46), '#ffd23c', 310); p.say(26, 162, 'Powered by Hareha Labs', text(29), '#ffffff', 290)
    def juice(p, w, h): mango(p, 330, 170, 44); mango(p, 398, 186, 38); glass(p, 456, 150, 1.25); p.say(26, 76, 'JUISI YA', big(44), '#ffffff', 280); p.say(26, 128, 'EMBE', big(66), '#fff1a6', 290); p.say(28, 214, 'Baridi. Tamu. Ya nyumbani.', text(30), '#ffffff', 270)
    def coffee(p, w, h): cup(p, 404, 146, 1.5); p.say(26, 78, 'KAHAWA', big(58), '#ffe3b0', 290); p.say(28, 136, 'ya asubuhi', text(48), '#ffffff', 280); p.say(28, 212, 'Kikombe kimoja, siku nzima', text(28), '#e9cfa6', 290)
    def simu(p, w, h): phone(p, 424, 128, 1.75, '#f2b92e'); p.say(26, 78, 'SIMU POA', big(52), '#ffffff', 310); p.say(28, 142, 'Ongea sana. Lipa kidogo.', text(38), '#c9f2d8', 310); p.box(28, 188, 236, 228, '#f2b92e', 8); p.say(132, 208, 'INTANETI KILA MAHALI', text(24), '#0d3b2a', 196, 'mm')
    def safe(p, w, h): p.box(0, 0, 512, 22, '#1b1b1d'); [p.poly('#f4c430', x, 0, x + 26, 0, x + 6, 22, x - 20, 22) for x in range(0, 540, 52)]; p.dot(424, 146, 74, '#ffffff'); p.dot(424, 146, 64, '#d42a22'); p.dot(424, 146, 50, '#ffffff'); p.say(424, 150, '50', big(50), '#17181b', 99, 'mm'); p.say(26, 82, 'ENDESHA', big(50), '#17181b', 310); p.say(26, 136, 'KWA USALAMA', big(38), '#17181b', 310); p.say(28, 206, 'Nyumbani wanakusubiri', text(34), '#17181b', 310)
    wide = [('#f08a3c', '#f9c56a', karibu), ('#c8332b', '#7d1c2a', game), ('#f6a821', '#e2571f', juice), ('#5a2f1a', '#341a10', coffee), ('#0f6b48', '#0a4231', simu), ('#ffd84d', '#f7b52a', safe)]
    for i, (a, b, f) in enumerate(wide): im.paste(card(512, 256, a, b, f), (i % 2 * 512 * S, i // 2 * 256 * S))
    def t1(p, w, h): bajaji(p, 85, 190, 1.05); p.say(85, 40, 'DO YOU', big(28), '#ffffff', 150, 'mm'); p.say(85, 74, 'KNOW', big(34), '#ffd23c', 150, 'mm'); p.say(85, 112, 'DAR?', big(42), '#ffd23c', 150, 'mm')
    def t2(p, w, h): glass(p, 104, 180, .95); mango(p, 54, 206, 27); p.say(85, 40, 'JUISI YA', text(34), '#ffffff', 150, 'mm'); p.say(85, 80, 'EMBE', big(44), '#fff1a6', 150, 'mm')
    def t3(p, w, h): waves(p, w, h, 196, ['#1d8a94', '#16747f', '#0f5c68']); dhow(p, 86, 200, 1.05); p.say(85, 44, 'KARIBU', big(34), '#ffffff', 152, 'mm'); p.say(85, 82, 'DAR', big(48), '#fff3c9', 150, 'mm')
    def t4(p, w, h): phone(p, 85, 168, 1.12, '#f2b92e'); p.say(85, 36, 'SIMU', big(36), '#ffffff', 150, 'mm'); p.say(85, 74, 'POA', big(40), '#f2b92e', 150, 'mm')
    def t5(p, w, h): cup(p, 80, 188, .95); p.say(85, 40, 'KAHAWA', big(32), '#ffe3b0', 150, 'mm'); p.say(85, 78, 'ya asubuhi', text(32), '#ffffff', 150, 'mm')
    def t6(p, w, h): p.box(38, 128, 132, 224, '#ffffff', 10); p.box(38, 128, 132, 152, '#0a2f63', 8); p.say(85, 188, 'TSh', big(36), '#1a59a8', 84, 'mm'); p.say(85, 38, 'BENKI', big(34), '#ffffff', 150, 'mm'); p.say(85, 78, 'MKONONI', big(28), '#bfe0ff', 152, 'mm')
    tall = [('#c8332b', '#7d1c2a', t1), ('#f6a821', '#e2571f', t2), ('#f08a3c', '#f9c56a', t3), ('#0f6b48', '#0a4231', t4), ('#5a2f1a', '#341a10', t5), ('#1a59a8', '#0f3a78', t6)]
    for i, (a, b, f) in enumerate(tall): x0, x1 = round(i * N / 6), round((i + 1) * N / 6); im.paste(card(171, 256, a, b, f).resize(((x1 - x0) * S, 256 * S), Image.LANCZOS), (x0 * S, 768 * S))
    im.resize((N, N), Image.LANCZOS).save(f'{OUT}/ads.jpg', quality=90); Image.new('RGB', (64, 64), (128, 128, 190)).save(f'{OUT}/ads_m.png')
def street():
    """Close-up pictures for the start streets at Posta and Kariakoo (StreetKit.cs): signs.jpg, sixteen painted shop signs; stock.jpg, what is inside each of those shops, in the same order;
    kit.jpg, cloth, posters, awning edges, hanging signs, crates and sacks; grime.png, stains that darken a wall. No real companies."""
    S = 2; r = np.random.default_rng(31); pick = lambda a: a[int(r.integers(len(a)))]; big = lambda s: ImageFont.truetype(FONT + 'Bungee.ttf', int(s * S)); text = lambda s: ImageFont.truetype(FONT + 'BarlowCondensed-Bold.ttf', int(s * S)); U = lambda a, b: float(r.uniform(a, b))
    class Pen:
        def __init__(s, w, h, back): s.w, s.h = w, h; s.im = Image.new('RGB', (w * S, h * S), back); s.d = ImageDraw.Draw(s.im)
        def q(s, v): return [k * S for k in v]
        def box(s, x0, y0, x1, y1, c, k=0): s.d.rounded_rectangle(s.q((x0, y0, max(x0, x1), max(y0, y1))), k * S, fill=c)
        def oval(s, x, y, a, b, c): s.d.ellipse(s.q((x - a, y - b, x + a, y + b)), fill=c)
        def ring(s, x, y, a, c, w): s.d.ellipse(s.q((x - a, y - a, x + a, y + a)), outline=c, width=int(w * S))
        def poly(s, c, *v): s.d.polygon(s.q(v), fill=c)
        def line(s, c, w, *v): s.d.line(s.q(v), fill=c, width=max(1, int(w * S)), joint='curve')
        def say(s, x, y, words, font, c, most=9999, at='lm', shade=None, off=2.5):
            while s.d.textlength(words, font) > most * S: font = font.font_variant(size=font.size - 2)
            if shade: s.d.text(((x + off) * S, (y + off) * S), words, font=font, fill=shade, anchor=at)
            s.d.text((x * S, y * S), words, font=font, fill=c, anchor=at)
        def shade(s, x0, y0, x1, y1, top, low):
            """Darker towards the top or the bottom, as in a room."""
            x0, y0, x1, y1 = [int(k * S) for k in (x0, y0, x1, y1)]; a = np.asarray(s.im.crop((x0, y0, x1, y1)), np.float32) * np.linspace(top, low, y1 - y0)[:, None, None]; s.im.paste(Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)), (x0, y0))
    dark = lambda c, k: '#%02x%02x%02x' % tuple(int(min(1, v * k) * 255) for v in hexa(c)); bright = ['#d6402f', '#f0b52c', '#2f7fc1', '#3f9a55', '#f2ead6', '#e87a2c', '#8a4fa3', '#e8609a', '#2aa39a']
    def shirt(p, x, y, w, h, c): p.poly(c, x - w * .28, y, x + w * .28, y, x + w * .62, y + h * .2, x + w * .5, y + h * .38, x + w * .34, y + h * .3, x + w * .34, y + h, x - w * .34, y + h, x - w * .34, y + h * .3, x - w * .5, y + h * .38, x - w * .62, y + h * .2); p.oval(x, y, w * .13, h * .06, dark(c, .55)); p.line(dark(c, .8), 1, x + w * .12, y + h * .35, x + w * .1, y + h)
    def shoe(p, x, y, k, c): p.poly(c, x - 20 * k, y - 11 * k, x - 6 * k, y - 11 * k, x + 6 * k, y - 3 * k, x + 20 * k, y + 1 * k, x + 21 * k, y + 7 * k, x - 20 * k, y + 7 * k); p.box(x - 21 * k, y + 6 * k, x + 22 * k, y + 10 * k, '#f4efe2', 1)
    def phone(p, x, y, k, c='#2aa39a'): p.box(x - 11 * k, y - 21 * k, x + 11 * k, y + 21 * k, '#16181d', 3 * k); p.box(x - 9 * k, y - 17 * k, x + 9 * k, y + 15 * k, c)
    def pot(p, x, y, k, c): p.box(x - 20 * k, y - 12 * k, x + 20 * k, y + 14 * k, c, 5 * k); p.box(x - 23 * k, y - 15 * k, x + 23 * k, y - 11 * k, dark(c, 1.25), 1); p.box(x - 4 * k, y - 20 * k, x + 4 * k, y - 15 * k, '#2a2a2c', 1)
    def fruit(p, x, y, k, c): p.oval(x, y, 12 * k, 13 * k, c); p.oval(x - 4 * k, y - 4 * k, 4 * k, 5 * k, dark(c, 1.3)); p.oval(x + 5 * k, y - 14 * k, 6 * k, 2.6 * k, '#3f8f3a')
    def bulb(p, x, y, k): p.oval(x, y - 4 * k, 13 * k, 13 * k, '#fff0a0'); p.box(x - 6 * k, y + 8 * k, x + 6 * k, y + 19 * k, '#8d9296', 1)
    def bag(p, x, y, k, c): p.box(x - 18 * k, y - 8 * k, x + 18 * k, y + 18 * k, c, 5 * k); p.d.arc(p.q((x - 9 * k, y - 20 * k, x + 9 * k, y + 2 * k)), 180, 360, fill=dark(c, .6), width=int(3 * k * S)); p.box(x - 18 * k, y + 2 * k, x + 18 * k, y + 5 * k, dark(c, .7))
    def cup(p, x, y, k): p.box(x - 15 * k, y - 10 * k, x + 11 * k, y + 14 * k, '#ffffff', 5 * k); p.ring(x + 13 * k, y, 7 * k, '#ffffff', 3 * k); p.oval(x - 2 * k, y - 9 * k, 11 * k, 3 * k, '#5a2f1a'); [p.line('#ffffff', 1.6 * k, x - 8 * k + i * 6 * k, y - 15 * k, x - 6 * k + i * 6 * k, y - 20 * k, x - 8 * k + i * 6 * k, y - 25 * k) for i in range(3)]
    def scissors(p, x, y, k, c='#ffffff'): p.line(c, 3 * k, x - 10 * k, y - 20 * k, x + 6 * k, y + 6 * k); p.line(c, 3 * k, x + 10 * k, y - 20 * k, x - 6 * k, y + 6 * k); p.ring(x - 9 * k, y + 13 * k, 8 * k, c, 3 * k); p.ring(x + 9 * k, y + 13 * k, 8 * k, c, 3 * k)
    def cross(p, x, y, k, c='#ffffff'): p.box(x - 6 * k, y - 19 * k, x + 6 * k, y + 19 * k, c, 1); p.box(x - 19 * k, y - 6 * k, x + 19 * k, y + 6 * k, c, 1)
    def camera(p, x, y, k): p.box(x - 21 * k, y - 11 * k, x + 21 * k, y + 15 * k, '#17191d', 4 * k); p.box(x - 8 * k, y - 17 * k, x + 8 * k, y - 10 * k, '#17191d', 2 * k); p.oval(x, y + 2 * k, 10 * k, 10 * k, '#e8eef0'); p.oval(x, y + 2 * k, 7 * k, 7 * k, '#2f6f9a')
    def book(p, x, y, k, c): p.poly('#f8f2e2', x, y - 10 * k, x - 24 * k, y - 16 * k, x - 24 * k, y + 13 * k, x, y + 18 * k, x + 24 * k, y + 13 * k, x + 24 * k, y - 16 * k); p.line(c, 2.5 * k, x, y - 10 * k, x, y + 18 * k)
    def drum(p, x, y, k): p.poly('#8a4a22', x - 15 * k, y - 16 * k, x + 15 * k, y - 16 * k, x + 8 * k, y + 20 * k, x - 8 * k, y + 20 * k); p.oval(x, y - 16 * k, 15 * k, 5 * k, '#f3e3c0'); p.line('#f0c25a', 2 * k, x - 14 * k, y - 8 * k, x - 4 * k, y + 14 * k, x + 4 * k, y - 8 * k, x + 9 * k, y + 14 * k)
    def spool(p, x, y, k): p.box(x - 12 * k, y - 18 * k, x + 12 * k, y - 13 * k, '#e2c48a', 1); p.box(x - 12 * k, y + 13 * k, x + 12 * k, y + 18 * k, '#e2c48a', 1); [p.box(x - 9 * k, y - 13 * k + i * 4.4 * k, x + 9 * k, y - 10 * k + i * 4.4 * k, '#f26a8d' if i % 2 else '#ffd0dc') for i in range(6)]
    def cloth(p, x0, y0, x1, y1, kind):
        """A printed kanga or kitenge: border, middle field, one big figure."""
        a, b, c = [('#c9252c', '#f7e8c4', '#17191d'), ('#f2b01e', '#1f5fa8', '#fff4d8'), ('#1d7f74', '#f6d14b', '#f4efe2'), ('#6a2c8c', '#f39a2b', '#f7e6ef'), ('#f4efe2', '#1e6fb5', '#d6402f'), ('#e4572e', '#3a1d14', '#ffd98a'), ('#17457a', '#e8e2d0', '#f0b52c'), ('#2f8f46', '#ffe37a', '#c8332b')][kind % 8]; w, h = x1 - x0, y1 - y0
        p.box(x0, y0, x1, y1, a); n = 5; g = w / n
        for i in range(n):
            for j in range(int(h / g) + 1):
                x, y = x0 + (i + .5) * g, y0 + (j + .5) * g
                if y + g / 2 > y1: continue
                if kind % 3 == 0: p.oval(x, y, g * .36, g * .36, b); p.oval(x, y, g * .2, g * .2, a); p.oval(x, y, g * .09, g * .09, c)
                elif kind % 3 == 1: p.poly(b, x, y - g * .44, x + g * .44, y, x, y + g * .44, x - g * .44, y); p.poly(c, x, y - g * .2, x + g * .2, y, x, y + g * .2, x - g * .2, y)
                else: [p.oval(x + np.cos(t) * g * .2, y + np.sin(t) * g * .2, g * .15, g * .15, b) for t in np.arange(5) * 1.2566]; p.oval(x, y, g * .1, g * .1, c)
        for e in (0, 1): yy = y0 if e == 0 else y1 - h * .12; p.box(x0, yy, x1, yy + h * .12, c); [p.poly(a, x0 + i * w / 8, yy + h * .115, x0 + (i + .5) * w / 8, yy + h * .02, x0 + (i + 1) * w / 8, yy + h * .115) for i in range(8)]
    # ---- signs: painted by hand, with a small picture of what is sold ----
    SHOP = [('VITENGE NA KANGA', '#7a1f4d', '#ffe08a', lambda p, x, y: cloth(p, x - 26, y - 32, x + 26, y + 32, 1)), ('NGUO ZA WATOTO', '#f6c21c', '#b3261e', lambda p, x, y: shirt(p, x, y - 28, 44, 58, '#2f7fc1')), ('VIATU JUMLA', '#1b4f9c', '#ffffff', lambda p, x, y: shoe(p, x, y, 1.5, '#d6402f')), ('VYOMBO VYA JIKONI', '#f4efe2', '#1d6b3f', lambda p, x, y: pot(p, x, y, 1.4, '#b9c0c4')),
            ('SIMU NA VIFAA', '#101418', '#ffd23c', lambda p, x, y: (phone(p, x - 12, y, 1.3), phone(p, x + 18, y + 4, 1.1, '#e87a2c'))), ('VIUNGO NA NAFAKA', '#d9762b', '#fff6df', lambda p, x, y: (p.oval(x, y + 14, 30, 13, '#5b3a20'), p.poly('#f0b52c', x - 25, y + 12, x, y - 24, x + 25, y + 12))), ('MBOGA NA MATUNDA', '#2f8f46', '#fff3c4', lambda p, x, y: (fruit(p, x - 16, y + 6, 1.2, '#f39a1e'), fruit(p, x + 14, y + 8, 1.2, '#d6402f'), fruit(p, x, y - 8, 1.2, '#8fbf3a'))), ('VIFAA VYA UMEME', '#c8261f', '#ffffff', lambda p, x, y: bulb(p, x, y, 1.6)),
            ('FUNDI CHEREHANI', '#25757c', '#ffffff', lambda p, x, y: spool(p, x, y, 1.6)), ('MIFUKO NA MABEGI', '#efe3c6', '#5b2a78', lambda p, x, y: bag(p, x, y, 1.6, '#c8332b')), ('VITABU NA KALAMU', '#214a35', '#f7e6b0', lambda p, x, y: book(p, x, y, 1.4, '#214a35')), ('KAHAWA NA CHAI', '#5a2f1a', '#ffdf9e', lambda p, x, y: cup(p, x, y + 6, 1.5)),
            ('PICHA NA KOPI', '#f2f4f5', '#b3261e', lambda p, x, y: camera(p, x, y, 1.4)), ('SANAA NA ZAWADI', '#c98a2b', '#2a1408', lambda p, x, y: drum(p, x, y, 1.6)), ('SALUNI NA UREMBO', '#d8487e', '#ffffff', lambda p, x, y: scissors(p, x, y, 1.3)), ('FAMASI YA MTAA', '#0f7a58', '#ffffff', lambda p, x, y: cross(p, x, y, 1.6))]
    im = Image.new('RGB', (N * S, N * S))
    for i, (words, back, ink, draw) in enumerate(SHOP):
        p = Pen(512, 128, back); edge = ink if i % 3 else dark(back, .6)
        if i % 4 == 1: [p.poly(dark(back, .93), x, 0, x + 40, 0, x - 20, 128, x - 60, 128) for x in range(0, 640, 80)]
        if i % 4 == 2: p.shade(0, 0, 512, 128, 1.15, .72)
        p.box(0, 0, 512, 6, edge); p.box(0, 122, 512, 128, edge); left = i % 2 == 0; px = 58 if left else 454; p.oval(px, 64, 50, 50, dark(back, 1.18) if sum(hexa(back)) < 1.8 else dark(back, .88)); draw(p, px, 64); f = big(62) if i % 3 == 0 else text(98); a, b = words.rsplit(' ', 1) if len(words) > 12 and i % 3 == 0 else (words, ''); x = 118 if left else 14
        if b: p.say(x, 38, a, big(44), ink, 380, shade=dark(back, .5)); p.say(x, 90, b, big(50), ink, 380, shade=dark(back, .5))
        else: p.say(x, 56, words, f, ink, 380, shade=dark(back, .5)); p.say(x + 2, 104, pick(['BEI NAFUU', 'JUMLA NA REJAREJA', 'KARIBU MTEJA', 'WAZI KILA SIKU']), text(26), ink, 380)
        im.paste(p.im, (i % 2 * 512 * S, i // 2 * 128 * S))
    a = np.asarray(im.resize((N, N), Image.LANCZOS), np.float32) / 255; worn = np.clip(noise(1.6, 91) * .5 + noise(18, 92) * .55 - 1.05, 0, 1)[..., None]; a = a * (1 - worn * .7) + np.array([.62, .55, .46]) * worn * .7; a *= (1 + noise(3, 93, stretch=8) * .025 + noise(40, 94) * .04)[..., None]; Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).save(f'{OUT}/signs.jpg', quality=90)
    # ---- the rooms behind the open doors ----
    im = Image.new('RGB', (N * S, N * S))
    def shelves(p, rows, fill, back='#3a2c20'):
        p.box(0, 0, 256, 256, back); h = 214 / rows
        for k in range(rows): y = 26 + (k + 1) * h; fill(p, y - h, y - 5, k); p.box(0, y - 5, 256, y, '#8a6843'); p.box(0, y, 256, y + 5, dark(back, .5))
    def row(p, y0, y1, k, draw, step): x = 8 + U(0, 5); [draw(x + i * step, y0, y1) for i in range(int(252 / step))]
    def tins(p, y0, y1, k):
        x = 4
        while x < 246: w = U(9, 20); t = U(.45, .9); c = pick(bright); p.box(x, y1 - (y1 - y0) * t, x + w, y1, c, 1.5); p.box(x, y1 - (y1 - y0) * t * .7, x + w, y1 - (y1 - y0) * t * .35, '#f4efe2'); x += w + U(1, 4)
    def boxes(p, y0, y1, k): row(p, y0, y1, k, lambda x, a, b: (p.box(x, b - (b - a) * .72, x + 27, b, pick(['#f4efe2', '#d6402f', '#2f7fc1', '#f0b52c', '#c49a62']), 1), p.box(x + 4, b - (b - a) * .55, x + 20, b - (b - a) * .35, '#22252a')), 30)
    def rolls(p, y0, y1, k): row(p, y0, y1, k, lambda x, a, b: cloth(p, x, a + 6, x + 23, b, int(r.integers(8))), 25)
    def rack(p, y0, y1, k): p.line('#b9bec2', 3, 0, y0 + 5, 256, y0 + 5); row(p, y0, y1, k, lambda x, a, b: shirt(p, x + 10, a + 7, 26, (b - a) * .85, pick(bright)), 17)
    def shoes(p, y0, y1, k): row(p, y0, y1, k, lambda x, a, b: shoe(p, x + 18, b - 10, .85, pick(bright + ['#2a2a2c', '#6b4226'])), 40)
    def pots(p, y0, y1, k): row(p, y0, y1, k, lambda x, a, b: pot(p, x + 18, b - 14, .85, pick(['#b9c0c4', '#b9c0c4', '#d6402f', '#2f7fc1', '#3f9a55'])), 40)
    def phones(p, y0, y1, k): p.box(0, y0 + 5, 256, y1, '#e6eef2'); row(p, y0, y1, k, lambda x, a, b: phone(p, x + 10, (a + b) / 2 + 2, .85, pick(bright)), 24)
    def fruits(p, y0, y1, k): c = [['#f39a1e', '#e8c52a'], ['#d6402f', '#3f9a55'], ['#8fbf3a', '#f39a1e'], ['#7a4a9c', '#d6402f']][k % 4]; [fruit(p, x + U(-2, 2), y1 - 9 - q * 11, .78, c[x // 90 % 2]) for q in range(3) for x in range(10, 252, 15)]
    def heaps(p, y0, y1, k): row(p, y0, y1, k, lambda x, a, b: (p.box(x, b - 22, x + 44, b, '#c9b48a', 5), p.oval(x + 22, b - 22, 21, 9, pick(['#c9421f', '#e0a020', '#f4ead0', '#7a4a24', '#5f7a2c']))), 50)
    def lamps(p, y0, y1, k): (row(p, y0, y1, k, lambda x, a, b: bulb(p, x + 14, (a + b) / 2, .8), 32) if k % 2 == 0 else row(p, y0, y1, k, lambda x, a, b: (p.ring(x + 18, (a + b) / 2, 17, pick(['#d6402f', '#2f7fc1', '#f0b52c', '#1b1b1e']), 7)), 40))
    def bags(p, y0, y1, k): row(p, y0, y1, k, lambda x, a, b: bag(p, x + 18, b - 18, .95, pick(bright + ['#2a2a2c', '#6b4226'])), 42)
    def books(p, y0, y1, k):
        x = 3
        while x < 250: w = U(5, 11); p.box(x, y1 - (y1 - y0) * U(.6, .9), x + w, y1, pick(bright + ['#5b3a20', '#23456b'])); x += w + .6
    def carved(p, y0, y1, k): row(p, y0, y1, k, lambda x, a, b: drum(p, x + 16, b - 20, .85) if r.random() < .5 else (p.oval(x + 16, b - 28, 9, 12, '#3a1f12'), p.box(x + 11, b - 18, x + 21, b, '#3a1f12'), p.oval(x + 13, b - 30, 1.6, 2.4, '#f0d9a0'), p.oval(x + 19, b - 30, 1.6, 2.4, '#f0d9a0')), 36)
    def cafe(p): p.box(0, 0, 256, 256, '#e9c48c'); p.box(0, 150, 256, 256, '#8a4f2a'); p.box(14, 24, 150, 92, '#1f2a26', 3); p.say(24, 40, 'CHAI   500', text(20), '#ffffff'); p.say(24, 60, 'KAHAWA   700', text(20), '#ffffff'); p.say(24, 80, 'MAANDAZI   300', text(20), '#ffd98a'); p.box(0, 146, 256, 156, '#c98a4e'); [cup(p, x, 134, .8) for x in (40, 84, 196)]; p.box(120, 108, 168, 146, '#b9c0c4', 6); [p.oval(x, 206, 26, 7, '#f4efe2') for x in (60, 190)]; [p.box(x - 3, 206, x + 3, 256, '#3a2418') for x in (60, 190)]; [p.line('#3a2a1c', 1.5, x, 0, x, 20) for x in (180, 226)]; [p.oval(x, 28, 13, 9, '#fff0b8') for x in (180, 226)]
    def photo(p): p.box(0, 0, 256, 256, '#dfe7ea'); [p.box(10 + i % 6 * 41, 26 + i // 6 * 46, 44 + i % 6 * 41, 64 + i // 6 * 46, pick(bright)) or p.oval(27 + i % 6 * 41, 42 + i // 6 * 46, 7, 9, '#5a3826') for i in range(12)]; p.box(0, 170, 256, 256, '#3f6f9a'); p.box(24, 132, 120, 170, '#c9ced2', 4); p.box(24, 126, 120, 134, '#4a4f55', 2); camera(p, 190, 150, 1.0)
    def salon(p): p.box(0, 0, 256, 256, '#f3c6d4'); [(p.box(x - 32, 40, x + 32, 130, '#f7f2ea', 5), p.box(x - 27, 45, x + 27, 125, '#a9c6cf', 4), p.box(x - 27, 45, x - 12, 125, '#cfe2e6', 4)) for x in (52, 128, 204)]; p.box(0, 140, 256, 148, '#8a4f6a'); [p.box(x, 122, x + 7, 140, pick(bright), 1) for x in range(6, 250, 11)]; [(p.box(x - 18, 164, x + 18, 214, '#2a2a30', 6), p.box(x - 22, 210, x + 22, 222, '#2a2a30', 4), p.box(x - 3, 222, x + 3, 250, '#b9bec2')) for x in (52, 128, 204)]
    def chemist(p, y0, y1, k): p.box(0, y0, 256, y1, '#eef4f0'); row(p, y0, y1, k, lambda x, a, b: (p.box(x, b - U(20, 34), x + 11, b, pick(['#ffffff', '#0f7a58', '#2f7fc1', '#d6402f', '#f0b52c']), 1), p.box(x + 2, b - 14, x + 9, b - 6, '#cfd8dc')), 14)
    for i, f in enumerate([rolls, rack, shoes, pots, phones, heaps, fruits, lamps, None, bags, books, None, None, carved, None, chemist]):
        p = Pen(256, 256, '#2a211a')
        if f: shelves(p, 3 if f in (rolls, rack) else 5 if f in (phones, books, chemist) else 4, f, '#4a3626')
        elif i == 8: [cloth(p, 6 + k * 36, 30, 38 + k * 36, 150, k) for k in range(7)]; p.box(0, 150, 256, 256, '#4a3626'); [(p.box(x - 40, 186, x + 40, 194, '#a87a4c'), p.box(x - 34, 194, x - 30, 250, '#22252a'), p.box(x + 30, 194, x + 34, 250, '#22252a'), p.box(x - 24, 180, x + 24, 187, '#17191d', 2), p.box(x + 10, 160, x + 24, 182, '#17191d', 2), p.box(x - 24, 158, x + 20, 166, '#17191d', 3)) for x in (62, 192)]
        elif i == 11: cafe(p)
        elif i == 12: photo(p)
        else: salon(p)
        if f and i in (4, 7, 15): p.box(0, 176, 256, 256, '#a9c3cc'); p.box(0, 172, 256, 179, '#e8eef0'); [phone(p, x, 212, .8, pick(bright)) if i == 4 else tins(p, 192, 238, 0) if x == 14 else None for x in range(14, 250, 24)]
        p.shade(0, 0, 256, 256, .5, 1); p.box(0, 0, 256, 20, '#17120d'); p.box(0, 248, 256, 256, '#6f665a'); im.paste(p.im, (i % 4 * 256 * S, i // 4 * 256 * S))
    im = im.resize((N, N), Image.LANCZOS); im.save(f'{OUT}/stock.jpg', quality=88)
    # ---- kit.jpg: rows from the top: 8 cloths, 8 posters, 4 awning edges, 8 hanging signs, 4 things to put goods in ----
    im = Image.new('RGB', (N * S, N * S)); at = lambda p, x, y: im.paste(p.im, (x * S, y * S))
    for i in range(8): p = Pen(128, 256, '#ffffff'); cloth(p, 0, 0, 128, 256, i); a = np.asarray(p.im, np.float32) * (1 + .1 * np.sin(np.linspace(0, 6 * np.pi, 128 * S)))[None, :, None]; p.im = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)); at(p, i * 128, 0)
    def heads(p): p.say(64, 22, 'MITINDO', text(34), '#b3261e', 116, 'mm'); [(p.oval(24 + k % 3 * 40, 74 + k // 3 * 56, 14, 18, '#6b4226'), p.poly('#17120d', *[q for t in np.linspace(3.3, 6.1, 9) for q in (24 + k % 3 * 40 + np.cos(t) * (15 + k % 4), 70 + k // 3 * 56 + np.sin(t) * (18 + k % 3 * 3))])) for k in range(9)]
    def dance(p): p.shade(0, 0, 128, 256, .6, 1.2); p.say(64, 34, 'TAMASHA', big(24), '#ffffff', 116, 'mm'); p.say(64, 62, 'LA MUZIKI', text(28), '#ffe08a', 116, 'mm'); [p.oval(64, 142, 46 - k * 9, 46 - k * 9, bright[k]) for k in range(4)]; p.say(64, 216, 'JUMAMOSI', text(32), '#ffffff', 116, 'mm'); p.say(64, 240, 'KIINGILIO BURE', text(18), '#ffffff', 116, 'mm')
    def match(p): p.box(0, 0, 128, 60, '#17191d'); p.say(64, 30, 'MPIRA LEO', text(36), '#ffd23c', 116, 'mm'); p.oval(64, 130, 40, 40, '#ffffff'); [p.oval(64 + np.cos(t) * 24, 130 + np.sin(t) * 24, 7, 7, '#17191d') for t in np.arange(5) * 1.2566]; p.oval(64, 130, 9, 9, '#17191d'); p.say(64, 200, 'SAA 10', big(26), '#ffffff', 116, 'mm'); p.say(64, 232, 'JIONI', text(28), '#ffffff', 116, 'mm')
    def rent(p): p.say(64, 50, 'CHUMBA', big(26), '#b3261e', 116, 'mm'); p.say(64, 86, 'KINAPANGISHWA', text(28), '#17191d', 116, 'mm'); [p.box(16, 120 + k * 18, 112 - k * 9, 126 + k * 18, '#6a6f75') for k in range(5)]; p.box(16, 216, 112, 242, '#f0b52c')
    def english(p): p.say(64, 34, 'JIFUNZE', text(32), '#ffffff', 116, 'mm'); p.say(64, 66, 'KOMPYUTA', big(22), '#ffe08a', 116, 'mm'); p.box(24, 96, 104, 156, '#17191d', 4); p.box(30, 102, 98, 148, '#7fc3d8'); p.box(54, 156, 74, 170, '#17191d'); p.say(64, 200, 'MIEZI 3', text(34), '#ffffff', 116, 'mm'); p.say(64, 232, 'CHETI', text(28), '#ffffff', 116, 'mm')
    def soda(p): p.box(46, 80, 82, 200, '#c8332b', 10); p.box(55, 52, 73, 90, '#c8332b', 4); p.box(54, 44, 74, 54, '#f0b52c', 2); p.box(46, 124, 82, 160, '#ffffff'); p.say(64, 142, 'BARIDI', text(20), '#c8332b', 34, 'mm'); p.say(64, 24, 'BURUDIKA', big(20), '#17191d', 116, 'mm'); p.say(64, 230, 'TSh 600', text(30), '#17191d', 116, 'mm')
    def price(p): p.say(64, 40, 'PUNGUZO', big(24), '#ffffff', 116, 'mm'); p.oval(64, 126, 54, 54, '#ffe14a'); p.say(64, 126, '50%', big(40), '#c8332b', 100, 'mm'); p.say(64, 214, 'WIKI HII', text(38), '#ffffff', 116, 'mm')
    def paper(p): p.say(64, 24, 'HABARI', big(26), '#17191d', 116, 'mm'); p.box(8, 42, 120, 45, '#17191d'); p.box(10, 54, 78, 120, '#8d9296'); [p.box(84, 54 + k * 9, 118, 58 + k * 9, '#7c8186') for k in range(7)]; [p.box(10, 130 + k * 9, 118 - k % 3 * 12, 134 + k * 9, '#7c8186') for k in range(13)]
    for i, (c, f) in enumerate([('#f4e2c0', heads), ('#5b2a78', dance), ('#1f7a4c', match), ('#f7f2e6', rent), ('#1b4f9c', english), ('#ffd23c', soda), ('#c8332b', price), ('#ece6d6', paper)]): p = Pen(128, 256, c); f(p); at(p, i * 128, 256)
    for i, (a, b) in enumerate([('#c8332b', '#f7f0de'), ('#1b6fb5', '#f7f0de'), ('#2f8f46', '#ffe37a'), ('#e87a2c', '#fff2d2')]):
        p = Pen(256, 128, '#8a8378'); [p.box(k * 32, 0, k * 32 + 32, 100, a if k % 2 else b) or p.oval(k * 32 + 16, 100, 16, 24, a if k % 2 else b) for k in range(8)]; p.box(0, 0, 256, 8, dark(a, .7)); at(p, i * 256, 512)
    def tooth(p, x, y): p.poly('#ffffff', x - 26, y - 22, x - 8, y - 26, x, y - 20, x + 8, y - 26, x + 26, y - 22, x + 22, y + 8, x + 14, y + 34, x + 6, y + 10, x - 6, y + 10, x - 14, y + 34, x - 22, y + 8)
    def key(p, x, y): p.ring(x - 18, y, 17, '#17191d', 7); p.box(x - 3, y - 4, x + 38, y + 4, '#17191d'); p.box(x + 22, y, x + 28, y + 15, '#17191d'); p.box(x + 32, y, x + 38, y + 12, '#17191d')
    for i, (c, words, f) in enumerate([('#0f7a58', 'FAMASI', lambda p, x, y: cross(p, x, y, 1.7)), ('#2f7fc1', 'MENO', tooth), ('#d8487e', 'SALUNI', lambda p, x, y: scissors(p, x, y, 1.6)), ('#f0b52c', 'FUNGUO', key), ('#f2f4f5', 'PICHA', lambda p, x, y: camera(p, x, y, 1.7)), ('#5a2f1a', 'CHAI', lambda p, x, y: cup(p, x, y + 6, 1.7)), ('#1b4f9c', 'VIATU', lambda p, x, y: shoe(p, x, y, 2, '#f0b52c')), ('#101418', 'SIMU', lambda p, x, y: phone(p, x, y, 1.7))]):
        p = Pen(128, 128, dark(c, .55)); p.box(5, 5, 123, 123, c, 6); f(p, 64, 50); p.say(64, 106, words, big(20), '#17191d' if sum(hexa(c)) > 1.9 or i == 3 else '#ffffff', 108, 'mm'); at(p, i * 128, 640)
    p = Pen(256, 256, '#3a2718'); [p.box(0, 6 + k * 63, 256, 56 + k * 63, dark('#b98a55', U(.85, 1.12)), 2) for k in range(4)]; [p.line(dark('#8a6238', U(.8, 1.2)), 1.4, 0, y, 256, y + U(-4, 4)) for y in r.uniform(6, 250, 40)]; [p.box(x, 0, x + 26, 256, dark('#a87a48', U(.9, 1.1))) for x in (0, 230)]; [p.oval(x + 13, 20 + k * 63 + e, 2.4, 2.4, '#3a2718') for x in (0, 230) for k in range(4) for e in (0, 22)]; at(p, 0, 768)
    p = Pen(256, 256, '#7a5228'); [p.box(x * 16 + 1, y * 16 + 1 + (x % 2) * 3, x * 16 + 15, y * 16 + 12 + (x % 2) * 3, dark('#d2a35c' if (x + y) % 2 else '#b9853f', U(.88, 1.1)), 3) for x in range(16) for y in range(16)]; at(p, 256, 768)
    p = Pen(256, 256, '#e6d9b8'); [p.line(dark('#cdbd94', U(.9, 1.1)), 1.2, k, 0, k, 256) for k in range(0, 256, 5)]; [p.line(dark('#d8c9a2', U(.9, 1.1)), 1.2, 0, k, 256, k) for k in range(0, 256, 5)]; p.box(30, 60, 226, 74, '#1f7a4c'); p.box(30, 182, 226, 196, '#1f7a4c'); p.say(128, 108, 'MCHELE', big(44), '#b3261e', 190, 'mm'); p.say(128, 154, 'KILO 25', text(44), '#1f7a4c', 190, 'mm'); at(p, 512, 768)
    p = Pen(256, 256, '#c49a62'); p.shade(0, 0, 256, 256, 1.06, .92); p.box(0, 118, 256, 138, '#dcc08a'); p.line('#8a6438', 2, 0, 128, 256, 128); [p.line('#5b3f22', 4, x, 224, x, 186) or p.poly('#5b3f22', x - 9, 194, x, 178, x + 9, 194) for x in (196, 222)]; p.say(26, 78, 'BIDHAA', text(46), '#5b3f22', 200); p.say(26, 206, 'DAR ES SALAAM', text(28), '#5b3f22', 150); p.box(0, 0, 3, 256, '#8a6438'); p.box(0, 0, 256, 3, '#8a6438'); at(p, 768, 768)
    a = np.asarray(im.resize((N, N), Image.LANCZOS), np.float32) / 255 * (1 + noise(2, 95) * .02 + noise(26, 96) * .03)[..., None]; Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).save(f'{OUT}/kit.jpg', quality=88)
    # ---- grime.png: 4 x 2 squares that fade to white at their edges; the game multiplies the wall by them ----
    n = 256; Y, X = np.mgrid[0:n, 0:n] / n; g = np.ones((2 * n, 4 * n, 3), np.float32); soft = lambda v, a, b: np.clip((v - a) / (b - a), 0, 1) ** 2 * (3 - 2 * np.clip((v - a) / (b - a), 0, 1)); side = soft(X, .02, .2) * soft(1 - X, .02, .2); brown, soot, bare = np.array([.42, .33, .25]), np.array([.3, .28, .27]), np.array([.62, .55, .47])
    def lay(i, k, colour): g[i // 4 * n:(i // 4 + 1) * n, i % 4 * n:(i % 4 + 1) * n] = 1 - np.clip(k, 0, 1)[..., None] * (1 - colour)
    for i in (0, 1): runs = np.clip(noise(1.6 + i * 2, 97 + i, (1, n)) * .5 + .35, 0, 1) * np.ones((n, 1)); reach = .35 + .3 * (noise(5, 99 + i, (1, n)) * .5 + 1); lay(i, runs * side * np.clip(1 - Y / np.clip(reach, .15, 1), 0, 1) ** .8 * soft(Y, 0, .02) * .85, brown if i else soot)     # rain runs down from a sill, or from the edge of a roof
    lay(2, np.clip(soft(Y + noise(14, 101, (n, n)) * .07, .35, 1) * .8 + noise(3, 102, (n, n)) * .05 * soft(Y, .5, 1), 0, 1), np.array([.55, .38, .26]))                                                                            # red dust splashed up from the street; runs on sideways
    for i in (3, 4): v = noise(13, 103 + i, (n, n)) * .35 + noise(4, 105 + i, (n, n)) * .16 + 1.1 - np.hypot((X - .5) * 2.4, (Y - .5) * 2.4) * 1.1; hole = soft(v, .32, .36); rim = soft(v, .27, .32) * (1 - hole); lay(i, hole * (.75 + noise(2, 107 + i, (n, n)) * .08) + rim * .4, bare)                          # paint gone, plaster showing
    lay(5, soft(1 - np.hypot((X - .5) * 2.1, (Y - .5) * 2.1) + noise(9, 109, (n, n)) * .08, .05, .9) * .7, soot)                                                                                                                 # soot
    x = np.cumsum(np.random.default_rng(110).normal(0, .012, n)) + .5; crack = sum(np.exp(-((X - x[:, None] - b * np.clip(Y - .4, 0, 1)) / .006) ** 2) * (1 if b == 0 else soft(Y, .4, .45)) for b in (0, .5, -.35)); lay(6, np.clip(crack, 0, 1) * soft(Y, .02, .1) * soft(1 - Y, .02, .15) * .8, soot)    # a crack that parts in two
    p = Image.new('L', (n, n), 0); d = ImageDraw.Draw(p); [d.polygon([(x0 + r.uniform(-6, 6), y0), (x0 + 58, y0 + r.uniform(-5, 5)), (x0 + 60, y0 + 74), (x0 + r.uniform(20, 40), y0 + 60 + r.uniform(0, 26)), (x0, y0 + 78)], fill=int(r.uniform(60, 130))) for x0, y0 in ((18, 20), (92, 34), (166, 16), (30, 128), (108, 140), (176, 122))]; lay(7, blur(np.asarray(p, np.float32) / 255, .8) * (1 + noise(2, 111, (n, n)) * .3), np.array([.7, .66, .6]))   # what is left of old posters
    Image.fromarray((np.clip(g, 0, 1) * 255).astype(np.uint8)).save(f'{OUT}/grime.png')
def relief():
    """Adds depth to the second pictures: their last part becomes the height of each spot (0.5 is level), worked out from the directions that are already in them. Surfaces with bare metal keep that part for the metal.
    Pictures that had no second one (shop signs, goods, small things) get one, from their light and dark. Prints how deep each surface is, for Relief in Art.cs."""
    for name in ('kit', 'signs', 'stock'):
        g = np.asarray(Image.open(f'{OUT}/{name}.jpg').convert('L').resize((512, 512), Image.LANCZOS), np.float32) / 255; h = blur(g, .8) - blur(g, 9); n = normal(h, 1, 2.2)
        Image.fromarray((np.clip(np.dstack([n[..., 0] * .5 + .5, n[..., 1] * .5 + .5, np.clip((.62 if name == 'signs' else .8) - h * .5, .3, 1)]), 0, 1) * 255).astype(np.uint8)).save(f'{OUT}/{name}_m.png')
    for path in sorted(glob.glob(f'{OUT}/*_m.png')):
        name = os.path.basename(path)[:-6]
        if name in ('iron', 'rust', 'warehouse'): continue
        m = np.asarray(Image.open(path).convert('RGB'), np.float32) / 255; s = m.shape[0]; x, y = m[..., 0] * 2 - 1, m[..., 1] * 2 - 1; z = np.sqrt(np.clip(1 - x * x - y * y, .04, 1)); dx, dy = -x / z, y / z # how it climbs to the right and, in rows, downwards
        fx, fy = np.fft.fftfreq(s)[None] * 2 * np.pi, np.fft.fftfreq(s)[:, None] * 2 * np.pi; k = fx * fx + fy * fy; k[0, 0] = 1; h = np.real(np.fft.ifft2((-1j * fx * np.fft.fft2(dx - dx.mean()) - 1j * fy * np.fft.fft2(dy - dy.mean())) / k)); h -= blur(h.astype(np.float32), s / 14)
        deep = 2 * np.percentile(abs(h), 98); a = np.clip(h / max(deep, 1e-3) + .5, 0, 1); Image.fromarray((np.clip(np.dstack([m, a]), 0, 1) * 255 + .5).astype(np.uint8)).save(path); print(name, round(float(deep / s), 4))

if __name__ == '__main__':
    if SRC == 'relief': relief(); sys.exit()   # only the depth
    if SRC == 'street': street(); relief(); sys.exit()   # only the start streets
    if SRC == 'ads': ads(); relief(); sys.exit()   # only the billboards
    if SRC == 'iron': sheets(); sys.exit()
    road(); soil(); grass(); slabs(); tiles(); bark(); leaves(); wall = scan('plaster')
    if SRC: sky()
    simple('concrete', wall, '#d3c6ae'); sheets()
    flats('flats_cream', '#f0dcae', wall, balcony=True); flats('flats_teal', '#6fb3ab', wall, fins=True, band='#efe6d0'); flats('flats_clay', '#d98a5e', wall, balcony=True, bars=.8); flats('flats_white', '#ece6d8', wall, bars=.2)
    glass(); shops(); arches(); container(); ads(); street(); relief(); print(sorted(f for f in os.listdir(OUT) if not f.endswith('.meta')))
