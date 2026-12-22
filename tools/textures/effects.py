"""Draws the smoke, spark and tyre-mark pictures used by RaceView. Run: python3 tools/textures/effects.py (needs numpy, Pillow)."""
import os, numpy as np
from PIL import Image
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../unity/Assets/Resources/Sprites'); rng = np.random.default_rng(11)

def cloud(n, power=1.7):
    """Billowy noise: many sizes of blur added up."""
    f = np.hypot(np.fft.fftfreq(n)[:, None], np.fft.fftfreq(n)[None]); f[0, 0] = 1; a = np.real(np.fft.ifft2(np.fft.fft2(rng.standard_normal((n, n))) / f ** power)); return (a - a.min()) / (a.max() - a.min())
def save(name, rgb, a): Image.fromarray((np.clip(np.dstack([rgb, a]), 0, 1) * 255).astype(np.uint8)).save(f'{OUT}/{name}.png')

n = 128; y, x = np.mgrid[0:n, 0:n] / (n - 1) * 2 - 1; r = np.hypot(x, y); c = cloud(n); edge = r + (cloud(n) - .5) * .7
body = np.clip((.82 - edge) / .6, 0, 1); a = body ** 1.3 * (.35 + .75 * c) * np.clip((1 - r) * 5, 0, 1); lit = .72 + .28 * np.clip(.5 + (c - np.roll(c, 5, 0)) * 5 - y * .35, 0, 1) # brighter on top, darker below
save('dust', np.repeat(lit[..., None], 3, 2), a * .8)

n = 64; y, x = np.mgrid[0:n, 0:n] / (n - 1) * 2 - 1; core = np.exp(-(x / .07) ** 2) * np.clip(1 - np.abs(y), 0, 1) ** .6; glow = np.exp(-(x / .25) ** 2) * np.clip(1 - np.abs(y) * 1.05, 0, 1) ** 1.5 * .45; a = np.clip(core + glow, 0, 1); k = np.clip(core, 0, 1)[..., None]
save('spark', np.array([1, .45, .1]) * (1 - k) + np.array([1, .93, .7]) * k, a) # a thin hot streak

n = 32; y, x = np.mgrid[0:n, 0:n] / (n - 1) * 2 - 1; ribs = .75 + .25 * np.cos(x * 22); a = np.clip((.66 - np.abs(x)) * 7, 0, 1) * ribs * (.45 + .4 * cloud(n)); save('skid', np.full((n, n, 3), .045), a)
