"""Paints the calmer, hand-painted surfaces of the trial street in Kariakoo (see Sim/Painted.cs). python3 tools/textures/painted.py ; needs numpy and Pillow.

wall2   plaster, almost white so that the game can colour it: broad soft strokes, here and there a patch where the paint is thinner
panes2  sixteen squares: windows with teal glass, doors, the glass of towers, coolers, awnings, a shutter (which is where: CELLS)
road2, slabs2, soil2, grass2, leaves2, roof2, tiles2   the road, the paving, red earth, dusty grass, the leaves, flat concrete roofs and roof tiles, in the same calm style
"""
import sys, os; sys.argv = sys.argv[:1]; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np, build
from build import N, OUT, blur, noise, strokes, hexa, normal, shape, painterly
from PIL import Image, ImageDraw, ImageFilter

def keep(name, col, rough, h=None, metres=4, size=N, msize=256):
    """Colour, and a second picture: direction (from the height h in metres), roughness, and level everywhere (0.5)."""
    n = normal(h, N / metres) if h is not None else np.dstack([np.zeros((N, N)), np.zeros((N, N)), np.ones((N, N))])
    Image.fromarray((np.clip(col, 0, 1) * 255 + .5).astype(np.uint8)).resize((size, size), Image.LANCZOS).save(f'{OUT}/{name}.jpg', quality=90)
    m = np.dstack([n[..., 0] * .5 + .5, n[..., 1] * .5 + .5, np.broadcast_to(rough, (N, N)), np.full((N, N), .5)]); Image.fromarray((np.clip(m, 0, 1) * 255 + .5).astype(np.uint8)).resize((msize, msize), Image.LANCZOS).save(f'{OUT}/{name}_m.png')
def brushed(colours, n, length, width, seed, soft, angle=0, spread=3.2): return blur(strokes([hexa(c) for c in colours], n, length, width, seed, angle, spread), soft)
def step(x, a, b): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)

def wall():
    c = brushed(('#e6e2de', '#e9e6e2', '#edeae6', '#e7e3de'), 1200, 230, 90, 5, 16, 0, .5); thin = noise(26, 6) + noise(7, 7) * .35; patch = step(thin, 2.3, 2.45)[..., None]; rim = (step(thin, 2.18, 2.3) * (1 - step(thin, 2.45, 2.55)))[..., None]
    c = c * (1 - patch * .17 * np.array([.5, .85, 1.1])) * (1 + rim * .04); c *= 1 + noise(110, 8)[..., None] * .03; r = np.random.default_rng(9); run = np.zeros((N, N), np.float32)
    for i in range(46):   # rain has drawn soft streaks down the wall
        x, y, l, w = int(r.uniform(0, N)), int(r.uniform(0, N)), int(r.uniform(90, 330)), int(r.uniform(5, 26)); t = np.linspace(1, 0, l)[:, None] * r.uniform(.35, 1); run[np.ix_((y + np.arange(l)) % N, (x + np.arange(w)) % N)] += t
    c *= 1 - np.clip(blur(run, 5), 0, 1)[..., None] * .2 * np.array([.75, 1, 1.15]); spots = step(noise(30, 10) + noise(5, 14) * .3, 2.0, 2.25)[..., None]; c = c * (1 - spots * .3) + np.array(hexa('#c4ac94')) * spots * .3; keep('wall2', c, .88, size=512)
def road():
    c = brushed(('#484b52', '#4c4f56', '#50535a', '#45484f'), 900, 300, 110, 11, 22); v = noise(34, 12); c *= 1 + (step(v, .6, .8) * .045 - step(-v, .9, 1.05) * .05)[..., None]   # large patches, a little lighter or darker, with an edge you can just see
    lines = Image.new('L', (N, N), 0); d = ImageDraw.Draw(lines); r = np.random.default_rng(4)
    for i in range(5):   # a few long thin cracks
        x, y, a = r.uniform(150, 870), r.uniform(150, 870), r.uniform(0, 6.3); p = [(x, y)]
        for k in range(9): a += r.uniform(-.5, .5); x += np.cos(a) * 26; y += np.sin(a) * 26; p.append((x, y))
        d.line(p, fill=150, width=3, joint='curve')
    c *= 1 - blur(np.asarray(lines, np.float32) / 255, .8)[..., None] * .4; c *= 1 + noise(1.3, 13)[..., None] * .012; keep('road2', c, .93)
def slabs():
    """Large sandy slabs, a metre each, with a lighter upper edge. The picture is 4 m wide."""
    e = N // 4; c = brushed(('#b8a386', '#c0ab8e', '#c7b395', '#b39d7f'), 1200, 150, 50, 31, 9); r = np.random.default_rng(32); Y, X = np.mgrid[0:N, 0:N]; row = Y // e; x = (X + row % 2 * e // 2) % N; tone = r.uniform(.95, 1.04, (4, 4))[row, x // e]
    f = np.minimum(x % e, e - 1 - x % e); g = np.minimum(Y % e, e - 1 - Y % e); edge = np.minimum(f, g) + noise(4, 33) * .8; joint = 1 - step(edge, 1.5, 4.5); lit = step(edge, 4, 6) * (1 - step(np.minimum(x % e, Y % e), 9, 15)); c = c * tone[..., None] * (1 + lit * .07 - joint * .26)[..., None]
    dust = np.clip(step(noise(60, 34) + noise(11, 35) * .35, .5, 1.6), 0, 1)[..., None] * .55; c = c * (1 - dust) + np.array(hexa('#b87e56')) * dust; c *= 1 - step(noise(22, 36), 1.1, 1.7)[..., None] * .13; keep('slabs2', c, .9)   # red dust blown over it, and darker worn places
def roof():
    c = brushed(('#9d958c', '#a69e94', '#aea69b', '#988f88'), 1100, 180, 60, 41, 10); v = noise(30, 42); c *= 1 - (step(v, .8, 1.2) * .08)[..., None]; keep('roof2', c, .92, size=512)
def tiles():
    """Flat tiles in rows, each with its own tone, a light lower lip and a soft shadow under it. Nearly white: the game colours them. 4 m wide."""
    r = np.random.default_rng(51); Y, X = np.mgrid[0:N, 0:N].astype(np.float32); rows, cols = 10, 10; v = (Y + noise(20, 53) * 2) / N * rows % rows; row = np.floor(v).astype(int) % rows; f = v % 1; u = (X / N * cols + row % 2 * .5) % cols; col = np.floor(u).astype(int) % cols; g = u % 1
    tone = r.uniform(.66, .94, (rows, cols))[row, col]; warm = r.uniform(-.05, .05, (rows, cols))[row, col]; c = tone * (.9 + .12 * f) * (1 - .42 * (1 - step(f, 0, .13))) * (1 + .16 * step(f, .84, .92)) * (1 - .3 * (1 - step(np.minimum(g, 1 - g), .012, .04)))
    keep('tiles2', c[..., None] * np.dstack([1 + warm, np.ones_like(warm), 1 - warm]), .8, blur(f * .03, 1.5))

CELLS = ('two panes', 'curtain', 'one side open', 'three panes', 'balcony door', 'balcony door, curtain', 'wooden door', 'louvres', 'tower', 'tower, blind', 'tower, bright', 'tower, dark', 'cooler', 'teal awning', 'red awning', 'shutter')
def earth():
    c = brushed(('#b3714a', '#bb7a51', '#c38459', '#ab6a45'), 1500, 120, 45, 81, 7); v = noise(24, 82); c *= 1 + (step(v, .7, 1.0) * .06 - step(-v, .8, 1.1) * .08)[..., None]; r = np.random.default_rng(83); im = Image.fromarray((c.clip(0, 1) * 255).astype(np.uint8)); d = ImageDraw.Draw(im)
    for i in range(130): x, y, q = r.uniform(8, N - 8), r.uniform(8, N - 8), r.uniform(2, 6); d.ellipse([x - q, y - q * .7 + 3, x + q, y + q * .7 + 3], fill='#8a5236'); d.ellipse([x - q, y - q * .7, x + q, y + q * .7], fill=str(r.choice(['#d3a07a', '#c9906a'])))
    keep('soil2', np.asarray(im, np.float32) / 255, .93, size=512)
def grass():
    """Dusty green tufts. In a full town most of the ground is bare: roughness here says where the earth shows, as in grass_m."""
    c = brushed(('#6f8a3a', '#7e9843', '#8fa64e', '#637d35'), 9000, 34, 9, 91, 1.2, 90, .8); keep('grass2', c, np.clip(.6 + noise(48, 34) * .16 + noise(14, 35) * .06, 0, 1), size=512)
def spray():
    """The round spray of a tree crown, in the top left of leaves2: broad rounded leaves in rosettes, dark ones below, light ones on top, with a soft lumpy outline instead of spikes."""
    S = 3; e = N // 2; im = Image.new('RGBA', (e * S, e * S), (58, 88, 48, 0)); d = ImageDraw.Draw(im); r = np.random.default_rng(97); ramp = [np.array(hexa(v)) for v in ('#2b4b34', '#3b6137', '#54783a', '#769440', '#9bb04c', '#c0c863')]
    def leaf(x, y, a, l, w, k):
        k = float(np.clip(k, 0, 4.99)); c = ramp[int(k)] * (1 - k % 1) + ramp[int(k) + 1] * (k % 1); t = np.linspace(0, 1, 12); wide = w / 2 * np.sqrt(np.clip(np.sin(np.pi * t ** .85), 0, 1)); ux, uy = np.cos(a), np.sin(a)
        for side, g in ((1, 1.07), (-1, .93)): d.polygon([((x + ux * l * q) * S, (y + uy * l * q) * S) for q in t] + [((x + ux * l * q - uy * v * side) * S, (y + uy * l * q + ux * v * side) * S) for q, v in zip(t[::-1], wide[::-1])], fill=tuple(int(min(255, v * 255 * g)) for v in c) + (255,))
    n = 88
    for i in range(n):   # rosettes from the outside in
        k = i / n; q = (1 - k) ** .6 * 172; b = i * 2.39996; x, y = e / 2 + np.cos(b) * q, e / 2 + np.sin(b) * q; turn = r.uniform(0, 6.3); tone = .3 + 3.4 * k + r.uniform(-.7, .7)
        for j in range(7): leaf(x, y, turn + j * .9 + r.uniform(-.15, .15), r.uniform(38, 50), r.uniform(21, 27), tone + r.uniform(-.35, .35))
        for j in range(4): leaf(x, y, turn + .4 + j * 1.57, 27, 17, tone + .75)
    a = np.asarray(im.resize((e, e), Image.LANCZOS)).astype(np.float32); p = f'{OUT}/leaves2.png'; all = np.asarray(Image.open(p).convert('RGBA')).copy(); soft = blur(a[..., :3] * (a[..., 3:] / 255), 6) / np.maximum(blur(np.repeat(a[..., 3:] / 255, 3, 2), 6), .02); a[..., :3] = np.where(a[..., 3:] > 12, a[..., :3], np.clip(soft, 0, 255)); all[:e, :e] = a.astype(np.uint8); Image.fromarray(all).save(p)
def panes():
    """Four by four squares, the first one at the bottom left. Glass is the only smooth part: at night the shader lights rooms behind smooth spots."""
    S = 3; E = 256; im = Image.new('RGB', (N * S, N * S), '#8a8580'); ro = Image.new('L', (N * S, N * S), 215)
    ink, frame, lit = '#2b3a40', '#d9d4c8', '#f4efe2'
    for i, kind in enumerate(CELLS):
        tile = Image.new('RGB', (E * S, E * S), frame); rough = Image.new('L', (E * S, E * S), 190); d, q = ImageDraw.Draw(tile), ImageDraw.Draw(rough); s = lambda *v: [k * S for k in v]; r = np.random.default_rng(60 + i)
        def glass(x0, y0, x1, y1, top='#4ba595', low='#23605c', shine=True, curtain=None, dull=32):
            w, h = int((x1 - x0) * S), int((y1 - y0) * S); t = np.linspace(0, 1, h)[:, None, None]; a = np.array(hexa(top)) * (1 - t) + np.array(hexa(low)) * t; a = np.repeat(a, w, 1); g = Image.fromarray((a * 255).astype(np.uint8)); p = ImageDraw.Draw(g, 'RGBA')
            if curtain:
                for k in range(5): x = w * (.0 + k * .11); p.polygon([(x, 0), (x + w * .11, 0), (x + w * (.09 - k * .012), h), (x - k * w * .03, h)], fill=curtain + ('e0' if k % 2 else 'c0'))
            if shine:   # the sky in the glass: two slanting bands of light, and a pale top
                p.polygon([(w * .12, h), (w * .42, h), (w * .95, 0), (w * .62, 0)], fill='#a9e2dc50'); p.polygon([(w * .55, h), (w * .64, h), (w * 1.18, 0), (w * 1.08, 0)], fill='#c9f1ea58')
            p.rectangle([0, 0, w, h * .045], fill='#12303a90'); p.rectangle([0, 0, w * .03, h], fill='#12303a70'); tile.paste(g, (int(x0 * S), int(y0 * S))); q.rectangle(s(x0, y0, x1, y1), fill=dull)
        def pane(x0, y0, x1, y1, **k): d.rectangle(s(x0 - 5, y0 - 5, x1 + 5, y1 + 5), fill=ink); glass(x0, y0, x1, y1, **k); d.line(s(x0 - 5, y1 + 6, x1 + 5, y1 + 6), fill=lit, width=3 * S)
        if i in (0, 1, 2):
            pane(16, 16, 122, 240, curtain='#e9dcc0' if i == 1 else None); pane(134, 16, 240, 240, **(dict(top='#22363c', low='#141f26', shine=False) if i == 2 else dict(curtain='#d8b08a') if i == 1 else {}))
        elif i == 3: [pane(12 + k * 80, 16, 84 + k * 80, 240, top=('#4ba595', '#57b3a1', '#419887')[k]) for k in range(3)]
        elif i in (4, 5): [(pane(16 + k * 118, 14, 122 + k * 118, 178, curtain='#e9dcc0' if i == 5 else None), d.rectangle(s(16 + k * 118, 190, 122 + k * 118, 246), fill='#b9b2a4'), d.rectangle(s(22 + k * 118, 196, 116 + k * 118, 240), fill='#cbc4b6')) for k in (0, 1)]
        elif i == 6:
            d.rectangle(s(0, 0, E, E), fill='#5b3f30'); d.rectangle(s(12, 10, 244, E), fill='#8a5f45')
            for x in (28, 138): [(d.rectangle(s(x, y, x + 90, y + 98), fill='#6d4836'), d.rectangle(s(x + 8, y + 10, x + 90, y + 98), fill='#94694d')) for y in (24, 138)]
            d.ellipse(s(118, 126, 132, 140), fill='#e6c77a'); q.rectangle(s(0, 0, E, E), fill=170)
        elif i == 7:
            for x in (12, 134):
                d.rectangle(s(x, 12, x + 110, 244), fill='#355a55'); [d.polygon(s(x + 7, y + 13, x + 103, y + 13, x + 103, y, x + 7, y), fill='#6fa394' if k % 2 else '#669a8c') for k, y in enumerate(range(20, 232, 19))]
        elif i in (8, 9, 10, 11):
            d.rectangle(s(0, 0, E, E), fill='#c9d3cf'); tone = {8: ('#5cb0a4', '#33776f'), 9: ('#50a397', '#2f6e68'), 10: ('#74c4b5', '#46998c'), 11: ('#458f86', '#285f5b')}[i]
            for k in (0, 1): glass(5 + k * 125, 5, 125 + k * 126, 251, *tone, shine=i == 8 and k == 0, dull=46)
            if i == 9: d.rectangle(s(5, 5, 125, 96), fill='#cfd6c8'); [d.line(s(5, y, 125, y), fill='#a9b5ab', width=2 * S) for y in range(12, 96, 9)]; q.rectangle(s(5, 5, 125, 96), fill=140)
        elif i == 12:
            d.rounded_rectangle(s(2, 2, 254, 254), 14 * S, fill='#dedbd6'); d.rectangle(s(8, 8, 248, 22), fill='#f3f1ec'); d.ellipse(s(18, 34, 206, 222), fill='#6d6880'); d.ellipse(s(28, 44, 196, 212), fill='#4c475f'); [d.pieslice(s(34, 50, 190, 206), a, a + 48, fill='#8a86a0') for a in range(10, 360, 90)]; d.ellipse(s(94, 110, 130, 146), fill='#d9d6e0')
            [d.ellipse(s(112 - k, 128 - k, 112 + k, 128 + k), outline='#b5b1bf', width=2 * S) for k in (40, 62, 82)]; [d.line(s(216, y, 244, y), fill='#a9a59f', width=4 * S) for y in range(44, 130, 14)]; q.rectangle(s(0, 0, E, E), fill=150)
        elif i in (13, 14):
            a, b, c = ('#3f8f8a', '#d7e6dc', '#2f716e') if i == 13 else ('#c4493c', '#f3e2cd', '#99352d')
            for k in range(8): d.rectangle(s(k * 32, 0, k * 32 + 32, E), fill=a if k % 2 == 0 else b); d.rectangle(s(k * 32, 0, k * 32 + 4, E), fill=c if k % 2 == 0 else '#c3cfc4' if i == 13 else '#dcc8b2')
            q.rectangle(s(0, 0, E, E), fill=220)
        else:
            d.rectangle(s(0, 0, E, E), fill='#8f8b86')
            for y in range(0, 236, 13): d.rectangle(s(4, y, 252, y + 8), fill='#a9a59e'); d.rectangle(s(4, y, 252, y + 2), fill='#c1bdb5')
            d.rectangle(s(4, 236, 252, 254), fill='#6f6b68'); d.rectangle(s(112, 240, 144, 248), fill='#c9b56a'); q.rectangle(s(0, 0, E, E), fill=165)
        at = (i % 4 * E * S, (3 - i // 4) * E * S); im.paste(tile, at); ro.paste(rough, at)
    c = np.asarray(im.resize((N, N), Image.LANCZOS), np.float32) / 255; c = c * (1 + noise(18, 71)[..., None] * .02); keep('panes2', c, np.asarray(ro.resize((N, N), Image.LANCZOS), np.float32) / 255, msize=512)

if __name__ == '__main__':
    wall(); road(); slabs(); roof(); tiles(); earth(); grass(); panes()
    build.leaves('leaves2', ('#2a4a33', '#375c34', '#4f7236', '#728f3c', '#9aad49', '#bfc55c'), big=1.18); spray()
