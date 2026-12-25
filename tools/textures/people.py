# The cloth that the people in the street wear, drawn from nothing: python3 tools/textures/people.py
# One picture of 4 by 4 squares. Each square repeats sideways; kanga also has its border at the bottom and top. Our own patterns, no real ones. See Sim/Walking.cs for who wears what.
import math, os, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
N, S = 256, 4; OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../unity/Assets/Resources/Surfaces/people.jpg'); G = N * S

class Cloth:
    """A square of cloth. Whatever crosses a side comes back in on the other."""
    def __init__(s, back): s.im = Image.new('RGB', (G, G), back); s.d = ImageDraw.Draw(s.im)
    def poly(s, c, pts, x=0, y=0, turn=0, k=1.0):
        a, b = math.cos(turn) * k, math.sin(turn) * k
        for ox in (-1, 0, 1):
            for oy in (-1, 0, 1): s.d.polygon([((x + ox + p * a - q * b) * G, (y + oy + p * b + q * a) * G) for p, q in pts], fill=c)
    def dot(s, c, x, y, r): s.poly(c, [(math.cos(i * math.pi / 16) * r, math.sin(i * math.pi / 16) * r) for i in range(32)], x, y)
    def ring(s, c, x, y, r, inner, back): s.dot(c, x, y, r); s.dot(back, x, y, inner)
    def band(s, c, y0, y1): s.d.rectangle([0, y0 * G, G, y1 * G], fill=c)
    def bar(s, c, x0, x1): s.d.rectangle([x0 * G, 0, x1 * G, G], fill=c)
    def done(s, grain=.05, seed=1):
        a = np.asarray(s.im.resize((N, N), Image.LANCZOS), np.float32) / 255; r = np.random.default_rng(seed); w = np.indices((N, N)); thread = ((w[0] % 2) ^ (w[1] % 2)) * .6 + r.random((N, N)) * .8 - .7; return np.clip(a * (1 + grain * thread)[..., None], 0, 1)

LEAF = [(math.cos(t) * .5, math.sin(t) * .19 * (1 - .35 * math.cos(t))) for t in np.linspace(0, 2 * math.pi, 28)]
CASHEW = [(.5 * math.cos(t) * (1 - .3 * math.sin(t)), .3 * math.sin(t) + .22 * math.cos(t) ** 2) for t in np.linspace(0, 2 * math.pi, 36)]
PETAL = [(.5 + .5 * math.cos(t), .2 * math.sin(t)) for t in np.linspace(0, 2 * math.pi, 20)]

def plain(): return Cloth('#ffffff').done(.045)
def denim():
    a = Cloth('#ffffff').done(.02); w = np.indices((N, N)); r = np.random.default_rng(3); return np.clip(a * (1 + (((w[0] + w[1]) % 4 < 2) * .16 - .1 + r.random((N, N)) * .12 - .06)[..., None]), 0, 1)
def check():
    c = np.ones((N, N, 3), np.float32); w = np.indices((N, N)) / N
    for ax in (0, 1):
        t = w[ax] * 2 % 1; c *= np.where(t < .34, .52, np.where((t > .62) & (t < .68), .7, 1))[..., None]
    return np.clip(c * (1 + .04 * np.random.default_rng(4).random((N, N)))[..., None], 0, 1)
def stripe():
    c = Cloth('#ffffff')
    for i in range(6): c.bar('#8f98a6', (i + .3) / 6, (i + .48) / 6); c.bar('#d3d7dd', (i + .62) / 6, (i + .66) / 6)
    return c.done(.03)
def kanga(back, main, border, motif, sheet):
    c = Cloth(back)
    if motif == 'cashew':
        for x, y, t in ((.25, .42, .5), (.75, .42, 2.6), (0, .66, 1.2), (.5, .66, -.6)): c.poly(main, CASHEW, x, y, t, .3); c.poly(sheet, CASHEW, x, y, t, .17); c.dot(main, x, y, .022)
    elif motif == 'sun':
        for x, y in ((.25, .42), (.75, .42), (0, .68), (.5, .68)):
            for i in range(10): c.poly(main, PETAL, x, y, i * math.pi / 5, .15)
            c.dot(sheet, x, y, .055); c.dot(border, x, y, .028)
    else:
        for i in range(4):
            for j in range(3): c.poly(main, LEAF, (i + .5 * (j % 2)) / 4, .38 + j * .135, .8 if (i + j) % 2 else 2.3, .19)
        for i in range(8): c.dot(sheet, i / 8 + .06, .31, .012); c.dot(sheet, i / 8, .74, .012)
    for a, b in ((.78, 1), (0, .16)): c.band(border, a, b); c.band(sheet, a - .012 if a else b, a + .006 if a else b + .014)
    for i in range(8):
        for y in (.88, .08): c.poly(back if i % 2 else main, [(0, -.055), (.045, 0), (0, .055), (-.045, 0)], (i + .5) / 8, y)
    for i in range(16): c.dot(sheet, i / 16, .955, .012); c.dot(sheet, i / 16, .81, .012)
    return c.done(.05)
def kitenge(back, one, two, three, kind):
    c = Cloth(back)
    if kind == 'rings':
        for x, y in ((.25, .25), (.75, .75)):
            for i in range(20): c.poly(three, [(.19, -.012), (.24, 0), (.19, .012)], x, y, i * math.pi / 10)
            c.ring(one, x, y, .19, .15, back); c.ring(two, x, y, .125, .085, back); c.dot(one, x, y, .05)
        for x, y in ((.75, .25), (.25, .75)):
            for i in range(8): c.poly(two if i % 2 else one, PETAL, x, y, i * math.pi / 4, .2)
            c.dot(three, x, y, .045)
    elif kind == 'leaves':
        r = random.Random(5)
        for i in range(5):
            for j in range(5): x, y = (i + .5 * (j % 2)) / 5, j / 5; t = r.random() * 6; k = one if (i + j) % 3 == 0 else two if (i + j) % 3 == 1 else three; c.poly(k, LEAF, x, y, t, .27); c.poly(back, [(-.4, -.012), (.4, 0), (-.4, .012)], x, y, t, .27)
    elif kind == 'fans':
        for j in range(4):
            for i in range(4):
                x, y = (i + .5 * (j % 2)) / 4, (j + 1) / 4
                for r, k in ((.15, three), (.125, one), (.095, back), (.07, two), (.035, three)): c.poly(k, [(math.cos(t) * r, -math.sin(t) * r * 1.35) for t in np.linspace(0, math.pi, 20)], x, y)
    else:
        for j in range(4):
            y = j / 4; c.poly(one, [(i / 8 , (.03 if i % 2 else .11)) for i in range(9)] + [(i / 8, (.0 if i % 2 else .07) - .02) for i in range(8, -1, -1)], 0, y); c.band(two, y + .15, y + .17)
            for i in range(8): c.poly(three, [(0, -.028), (.02, 0), (0, .028), (-.02, 0)], (i + .5) / 8, y + .205)
    return c.done(.05)
def basket():
    c = np.zeros((N, N, 3), np.float32); w = np.indices((N, N)); a = (w[0] // 16 + w[1] // 16) % 2; f = np.where(a, (w[0] % 16) / 16, (w[1] % 16) / 16); s = np.sin(f * math.pi) * .4 + .6; return np.clip(c + (s * (.92 + .08 * a))[..., None], 0, 1)
def curls():
    r = np.random.default_rng(8).random((N, N)).astype(np.float32); im = Image.fromarray((np.tile(r, (3, 3)) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.8)); a = np.asarray(im, np.float32)[N:2 * N, N:2 * N] / 255; a = (a - a.min()) / (a.max() - a.min()); return np.repeat((.35 + a * .95).clip(0, 1)[..., None], 3, 2)

TILES = [plain(), denim(), check(), stripe(),
    kanga('#a51f22', '#f0e6d2', '#16161c', 'cashew', '#f0e6d2'), kanga('#1d4f8c', '#f2c53a', '#f1ead9', 'sun', '#1b2a55'), kanga('#e9b32d', '#1f6b43', '#7c1c22', 'leaf', '#fbf3df'), kitenge('#1c2b57', '#ef8a1d', '#f6e3b8', '#c8332b', 'rings'),
    kitenge('#0f5f55', '#f4c332', '#e8552d', '#f3ead0', 'leaves'), kitenge('#d9711c', '#5a1a3f', '#f8dc8c', '#1e3f5f', 'fans'), kitenge('#6c1f58', '#f2b632', '#3fa6a0', '#f7ead2', 'zigzag'), basket(),
    curls(), kitenge('#f1e8d6', '#2d5fa0', '#5fa3c9', '#1d3866', 'rings'), kitenge('#1f1c22', '#d2392f', '#e9b435', '#3f8f56', 'fans'), Cloth('#ffffff').done(0)]
if __name__ == '__main__': Image.fromarray((np.vstack([np.hstack(TILES[i * 4:i * 4 + 4]) for i in range(4)]) * 255).astype(np.uint8)).save(OUT, quality=88)
