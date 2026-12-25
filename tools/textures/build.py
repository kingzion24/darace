"""Paints the game's surface textures. Everything is made up here by code, brush stroke by brush stroke; no photos are needed.

python3 tools/textures/build.py [folder with the sky photo] ; needs numpy and Pillow. With the word ads in place of the folder it paints only the billboards, with the word iron only the sheets.
Each surface gets two pictures: name.jpg (colour, shade already in it) and name_m.png
(red, green: surface direction; blue: roughness; alpha, only on iron: how much is NOT bare metal). The sky is only made again if you give the folder with
kloofendal_48d_partly_cloudy_puresky.hdr from Poly Haven.
"""
import sys, os, numpy as np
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
def leaves():
    """One see-through sheet. Top left: a round spray of leaves. Bottom left: a tuft of grass, and under it a bunch of
    bougainvillea and a bunch of yellow flowers. Right: a palm frond."""
    S = 2; sheet = Image.new('RGBA', (N * S, N * S), (70, 100, 30, 0)); d = ImageDraw.Draw(sheet); r = np.random.default_rng(3)
    def leaf(x, y, ang, l, w, col, vein=1.16):
        """A pointed leaf from (x, y): one half lit, the other in shade."""
        a = np.radians(ang); ux, uy = np.cos(a), np.sin(a); t = np.linspace(0, 1, 9); wide = w / 2 * np.sin(np.pi * t ** .75); P = lambda k, e: ((x + ux * l * t[k] - uy * wide[k] * e) * S, (y + uy * l * t[k] + ux * wide[k] * e) * S)
        for e, g in ((1, vein), (-1, .86)): d.polygon([P(k, 0) for k in range(9)] + [P(k, e) for k in range(8, -1, -1)], fill=tuple(int(min(255, v * 255 * g)) for v in col) + (255,))
    ramp = [np.array(hexa(v)) for v in ('#2f5a1c', '#437522', '#5f932b', '#83b038', '#a9c94a', '#cbdc62')]; pick = lambda k: ramp[int(np.clip(k, 0, 4))] * (1 - k % 1) + ramp[int(np.clip(k + 1, 0, 5))] * (k % 1)
    for i in range(330): # outside and dark first, middle and light last
        k = i / 330; q = (1 - k) ** .55 * 172; a = r.uniform(0, 360); leaf(256 + np.cos(np.radians(a)) * q, 256 + np.sin(np.radians(a)) * q, a + r.uniform(-55, 55), r.uniform(48, 74), r.uniform(21, 29), pick(np.clip(.2 + k * 3.8 + r.uniform(-.8, .8), 0, 4.9)))
    for i in range(170): k = i / 170; x = r.uniform(70, 440); leaf(x, 764, -90 + (x - 256) * .16 + r.uniform(-16, 16), r.uniform(90, 225) * (1 - .5 * abs(x - 256) / 200), r.uniform(9, 15), pick(np.clip(1 + k * 3 + r.uniform(-.6, .6), 0, 4.9)))
    for x0, cols in ((128, ('#a91f6b', '#cf3485', '#e85aa2', '#f48cc0')), (384, ('#d98a12', '#efaa1e', '#f8c93a', '#fde27a'))):
        for i in range(70): a = r.uniform(0, 360); q = r.uniform(.2, 1) * 62; leaf(x0 + np.cos(np.radians(a)) * q, 896 + np.sin(np.radians(a)) * q, a + r.uniform(-40, 40), r.uniform(38, 54), r.uniform(17, 23), pick(r.uniform(.3, 3)))
        for i in range(62):
            a = r.uniform(0, 360); q = r.uniform(0, 1) ** .6 * 88; x, y, z = x0 + np.cos(np.radians(a)) * q, 896 + np.sin(np.radians(a)) * q, r.uniform(0, 360); c = np.array(hexa(cols[int(min(3, i / 62 * 3 + r.uniform(0, 1.2)))]))
            for t in range(4): leaf(x, y, z + t * 90, 21, 20, c * r.uniform(.93, 1.05), 1.08)
    for i in range(60):
        y = 990 - i * 15.2; l = min(236, 218 * np.sin(np.pi * min(1, (i + 5) / 62)) ** .55 + 20); d.line([(768 * S, (y + 20) * S), (768 * S, y * S)], fill=(150, 150, 70, 255), width=9 * S)
        for sd in (-1, 1): leaf(768, y, -90 + sd * (62 - i * .5), l, 21, pick(np.clip(r.uniform(1.2, 3.2) + (sd > 0) * .7, 0, 4.9)))
    arr = np.asarray(sheet.resize((N, N), Image.LANCZOS)).astype(np.float32); al = arr[..., 3:4] / 255; col = arr[..., :3] / 255; soft = blur(col * al, 6) / np.maximum(blur(np.repeat(al, 3, 2), 6), .02); col = np.where(al > .05, col, np.clip(soft, 0, 1)); Image.fromarray((np.clip(np.dstack([col, al]), 0, 1) * 255).astype(np.uint8)).save(f'{OUT}/leaves.png')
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
if __name__ == '__main__':
    if SRC == 'ads': ads(); sys.exit()   # only the billboards
    if SRC == 'iron': sheets(); sys.exit()
    road(); soil(); grass(); slabs(); tiles(); bark(); leaves(); wall = scan('plaster')
    if SRC: sky()
    simple('concrete', wall, '#d3c6ae'); sheets()
    flats('flats_cream', '#f0dcae', wall, balcony=True); flats('flats_teal', '#6fb3ab', wall, fins=True, band='#efe6d0'); flats('flats_clay', '#d98a5e', wall, balcony=True, bars=.8); flats('flats_white', '#ece6d8', wall, bars=.2)
    glass(); shops(); arches(); container(); ads(); print(sorted(f for f in os.listdir(OUT) if not f.endswith('.meta')))
