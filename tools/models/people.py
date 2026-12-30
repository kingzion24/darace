"""Turns the people modelled in Blender (art/people/*.glb) into what the game loads: Resources/Models/people.bytes (the shapes) and Surfaces/people.jpg and peoplefar.jpg (their colours).
python3 tools/models/people.py ; needs numpy and Pillow.

Every .glb holds one person four times: <Name> close by, <Name>_mid across the street, <Name>_low and <Name>_far. Name-1.jpg, Name-2.jpg are the same person in other clothes and with other skin (and _low, _far of each).
people.bytes: how many shapes, then for each of the four versions: points, triangle corners; the points: place in 1/12000 m (x, y with the front at +y, z up), direction, place on their own picture, shine, limb; then the triangles.
Shine is the roughness; 1 to 15 is bare metal, as for every plain coloured thing. Limb is the number Walk in People.shader knows.
On people.jpg everybody has one of 6 x 5 squares, on peoplefar.jpg two of 8 x 8: first the _low picture, then the _far one.
"""
import os, struct, sys, numpy as np
from PIL import Image
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from glb import read
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../..'); ART = ROOT + '/art/people/'; OUT = ROOT + '/unity/Assets/Resources/'
# the order here is the order of Shapes and Wears in Sim/Passers.cs
SHAPES = ['Konda', 'KangaWoman', 'TeeMan', 'Mzee', 'PhoneLady', 'CheckMan', 'MangoSeller', 'Student', 'OfficeMan', 'HijabWoman', 'Machinga', 'Police', 'PoliceWatching', 'MamaLishe', 'CoffeeSeller', 'Trader']
WEARS = ['Konda', 'KangaWoman', 'TeeMan', 'Mzee', 'PhoneLady', 'CheckMan', 'MangoSeller', 'OfficeMan', 'HijabWoman', 'Machinga', 'Student', 'TeeMan-1', 'KangaWoman-1', 'OfficeMan-1', 'PhoneLady-1', 'Konda-1', 'Mzee-1', 'Student-1', 'CheckMan-1', 'KangaWoman-2', 'TeeMan-2', 'HijabWoman-1', 'Machinga-1', 'MangoSeller-1',
         'Police', 'PoliceWatching', 'MamaLishe', 'CoffeeSeller', 'Trader', 'Trader-1']
WIDE, HIGH, SHEET, EDGE = 6, 5, 2048, 4   # EDGE: dots round each square that repeat its rim, so that neighbours do not shine through from far away
FAR = 8; FARSHEET = 1024

def put(sheet, pic, col, row, cols, rows, edge):
    W, H = sheet.size; x0, x1, y0, y1 = round(col * W / cols), round((col + 1) * W / cols), round(row * H / rows), round((row + 1) * H / rows)
    a = np.asarray(pic.convert('RGB').resize((x1 - x0 - 2 * edge, y1 - y0 - 2 * edge), Image.LANCZOS)); sheet.paste(Image.fromarray(np.pad(a, ((edge, edge), (edge, edge), (0, 0)), 'edge')), (x0, y0))

people = {n: read(ART + n + '.glb') for n in SHAPES}; near = Image.new('RGB', (SHEET, SHEET)); far = Image.new('RGB', (FARSHEET, FARSHEET))
for i, w in enumerate(WEARS):
    n = w.split('-')[0]; own = lambda tail: people[n][n + tail]['colour'] if w == n else Image.open(f'{ART}{w}{tail}.jpg')
    put(near, own(''), i % WIDE, i // WIDE, WIDE, HIGH, EDGE)
    for j, tail in enumerate(('_low', '_far')): put(far, own(tail), (2 * i + j) % FAR, (2 * i + j) // FAR, FAR, FAR, 2)
near.save(OUT + 'Surfaces/people.jpg', quality=90); far.save(OUT + 'Surfaces/peoplefar.jpg', quality=90)

out = [struct.pack('<i', len(SHAPES))]; total = [0] * 4
for n in SHAPES:
    line = []
    for k, tail in enumerate(('', '_mid', '_low', '_far')):
        s = people[n][n + tail]; P, N, U, L, T = s['at'], s['turn'], s['uv'], s['limb'], s['tri'].reshape(-1, 3); edge = EDGE if k < 2 else 2; size = (SHEET / WIDE, SHEET / HIGH) if k < 2 else (FARSHEET / FAR,) * 2
        rough = np.full(len(P), 217); 
        if s['rough'] is not None:
            q = np.asarray(s['rough'].convert('RGB')).astype(float) / 255; h, w = q.shape[:2]; at = lambda u: q[np.clip((u[:, 1] * h).astype(int), 0, h - 1), np.clip((u[:, 0] * w).astype(int), 0, w - 1)]
            rough = np.clip(np.round(at(U)[:, 1] * 255), 16, 255); metal = at(U[T].mean(1))[:, 2] > .5   # a triangle is metal or not: no point may belong to both kinds
            if metal.any():
                both = np.intersect1d(T[metal], T[~metal]); copy = np.arange(len(P)); copy[both] = len(P) + np.arange(len(both)); T = T.copy(); T[metal] = copy[T[metal]]; P, N, U, L, rough = [np.concatenate([a, a[both]]) for a in (P, N, U, L, rough)]
                m = np.unique(T[metal]); rough[m] = np.clip(np.round(rough[m] / 17), 1, 15)
        r = np.zeros(len(P), np.dtype([('p', '<i2', 3), ('n', 'i1', 3), ('u', '<u2', 2), ('r', 'u1'), ('l', 'u1')]))
        r['p'] = np.round(np.clip(np.stack([-P[:, 0], P[:, 2], P[:, 1]], 1) * 12000, -32767, 32767)); r['n'] = np.round(np.clip(np.stack([-N[:, 0], N[:, 2], N[:, 1]], 1), -1, 1) * 127)
        r['u'] = np.round(np.clip(np.stack([(edge + U[:, 0] * (size[0] - 2 * edge)) / size[0], (edge + U[:, 1] * (size[1] - 2 * edge)) / size[1]], 1), 0, 1) * 65535); r['r'] = rough; r['l'] = np.round(L).ravel()
        T = T[:, ::-1]; out += [struct.pack('<ii', len(P), T.size), r.tobytes(), T.astype('<u2').tobytes()]; line.append(f'{len(T):5}'); total[k] += len(T)
    print(f'{n:16}', *line, 'triangles, high', round(float(people[n][n]['at'][:, 1].max()), 2))
b = b''.join(out); open(OUT + 'Models/people.bytes', 'wb').write(b); print('average', *[t // len(SHAPES) for t in total], ' file', len(b) // 1024, 'KB')
