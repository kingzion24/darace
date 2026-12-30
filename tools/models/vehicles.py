"""Turns the vehicles modelled in Blender (art/vehicles/*.glb) into what the game loads: Resources/Models/<name>.bytes, for the traffic also <name>_far.bytes, and their pictures.
python3 tools/models/vehicles.py ; needs numpy and Pillow. New files get their .meta too.

A .glb holds a vehicle in parts: <Name>_Body, _Load, _WheelFL ..., _Steer (the bars and the fork) and _Rider or _Driver. Every wheel's own middle is on its axle.
<name>.bytes: how many points and triangle corners; the points (place in metres with x to the right, y forward and up as minus z; direction; place on the picture); the triangles.
Then what turns, if anything does: the number of kinds of part; for each its axle (y, x and height, which is also its radius; 0 when it does not roll); the fork (a point y, height, and the way it points y, up);
the head lamp and the tail lamp (x, y, height); and for every point: which kind of part, how much it steers, how much it sways with the rider (as in Riding in Sway.cginc), and its tint.
A person has a picture of his own, which stands to the right of the vehicle's, so those pictures are twice as wide.
"""
import os, struct, sys, uuid, numpy as np
from PIL import Image
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE); from glb import read
ART = HERE + '/../../art/vehicles/'; OUT = HERE + '/../../unity/Assets/Resources/Models/'
BLUE, GREEN, YELLOW = (31, 98, 214), (47, 154, 85), (242, 181, 28)
# name in the game: model, size, head lamp, tail lamp (x, y, height, before the size counts), whose picture it wears (None: its own). Lamps at x = 0 are one lamp
LIST = {
    'daladala': ('Daladala', 1, (.90, 3.20, .96), (1.06, -3.17, .99), None),
    'traffic_daladala': ('Daladala', 1, (.90, 3.20, .96), (1.06, -3.17, .99), 'daladala'),
    'boda': ('Bodaboda', 1.08, (0, .64, .835), (0, -.99, .735), None),
    'traffic_boda': ('BodabodaLight', 1.08, (0, .64, .835), (0, -.99, .735), 'boda'),
    'bajaji': ('Bajaji', 1.04, (.43, 1.15, .60), (.56, -1.40, .65), None),
    'traffic_bajaji': ('BajajiYellow', 1.04, (.43, 1.15, .60), (.56, -1.40, .65), 'bajaji'),
    'traffic_bajaji_green': ('BajajiGreen', 1.04, (.43, 1.15, .60), (.56, -1.40, .65), 'bajaji'),
    'traffic_car_white': ('Suv', 1, (.69, 2.24, .87), (.79, -2.21, 1.08), None),
    'traffic_car_green': ('SuvGreen', 1, (.69, 2.24, .87), (.79, -2.21, 1.08), None),
    'traffic_car_silver': ('Saloon', 1, (.64, 2.10, .68), (.60, -2.14, .77), None),
    'traffic_taxi': ('Taxi', 1, (.64, 2.10, .68), (.60, -2.14, .77), None),
    'traffic_car_red': ('Minivan', 1, (.64, 2.14, .77), (.77, -2.20, 1.22), None),
    'traffic_car_blue': ('HatchbackBlue', 1, (.66, 1.88, .70), (.72, -1.92, .96), None),
    'traffic_car_pearl': ('Hatchback', 1, (.66, 1.88, .70), (.72, -1.92, .96), None),
    'traffic_truck': ('Lorry', 1, (.89, 0, 1.11), (.80, -4.23, .73), None),
    'traffic_truck_blue': ('LorryBlue', 1, (.89, 0, 1.11), (.80, -4.23, .73), None),
    'traffic_brt': ('Mwendokasi12', 1, (.95, 0, .56), (1.07, 0, .83), None),
    'police_car': ('PolicePickup', .97, (.70, 2.55, .83), (.82, -2.62, .81), None),
    'konda': ('KondaDoor', 1, None, None, None),
}
GRIP = {'boda': (.335, .64 - .43, 1.10), 'bajaji': (.305, .22 + .36, .98)}  # where a hand holds the bars: beside the middle, forward, height
SEAT = {'boda': .79, 'bajaji': .68}
ease = lambda t: (lambda u: u * u * (3 - 2 * u))(np.clip(t, 0, 1)); srgb = lambda c: np.where(c < .0031308, c * 12.92, 1.055 * np.maximum(c, 1e-9) ** (1 / 2.4) - .055)

def meta(file, like):
    """a new file gets the settings of one of its kind"""
    if os.path.exists(OUT + file + '.meta'): return
    s = open(OUT + like + '.meta').read().split('\n'); s[1] = 'guid: ' + uuid.uuid4().hex; open(OUT + file + '.meta', 'w').write('\n'.join(s))
def beside(pics, size, colour):
    """the vehicle's picture, and to its right the person's"""
    s = Image.new('RGB', (size * len(pics), size), colour); s.paste(pics[0].resize((size, size), Image.LANCZOS), (0, 0))
    if len(pics) > 1: s.paste(pics[1].resize((size // 2, size // 2), Image.LANCZOS), (size, 0))
    return s

def pack(name, model, size, head, tail, wears, far):
    parts = read(ART + (model.replace('Light', '') + '_far' if far else model) + '.glb'); parts = {k: v for k, v in parts.items() if not k.endswith('_Glass')}; kind = 'boda' if 'boda' in name else 'bajaji' if 'bajaji' in name else ''
    man = lambda k: '_Rider' in k or '_Driver' in k; order = sorted(parts, key=man); two = any(map(man, parts)); own = lambda k: k.replace('_far', '').split('_')[-1]
    kinds = [(0, 0, 0)]; P, N, U, W, T, base = [], [], [], [], [], 0; fork = (0, 0, 0, 0)
    if kind and not far:
        w, s = (next(v['place'] for k, v in parts.items() if own(k) == p) for p in ('WheelF', 'Steer')); d = np.array([s[2] - w[2], s[1] - w[1]]); d /= np.hypot(*d); fork = (w[2] * size, w[1] * size, *d)
    for k in order:
        v = parts[k]; at = v['at'] + v['place']; p = np.stack([-at[:, 0], at[:, 2], at[:, 1]], 1) * size; n = np.stack([-v['turn'][:, 0], v['turn'][:, 2], -v['turn'][:, 1]], 1); u = v['uv'].copy(); m = len(p); me = own(k); q = np.zeros((m, 6)); q[:, 2] = 255; q[:, 3:] = 255
        if two: u = u * [.25, .5] + [.5, 0] if man(k) else u * [.5, 1]
        if v['tint'] is not None: q[:, 3:] = np.round(srgb(v['tint']) * 255)
        if not far:
            if me.startswith('Wheel'): c = v['place'] * size; kinds.append((c[2], -c[0], c[1])); q[:, 0] = len(kinds) - 1
            if me == 'Steer' or me.startswith('WheelF'): q[:, 1] = 255
            if man(k):
                g = np.array(GRIP[kind]) * size; hold = 1 - ease((np.linalg.norm(np.stack([np.abs(p[:, 0]) - g[0], p[:, 1] - g[1], p[:, 2] - g[2]], 1), axis=1) - .10) / .30); q[:, 1] = np.round(255 * hold)
                body = ease((p[:, 2] / size - SEAT[kind] - .08) / .35) * (1 - hold); foot = ease((.62 * size - p[:, 2]) / .25) * (p[:, 0] < 0) * (kind == 'boda'); q[:, 2] = np.where(body > .01, 125 * (1 - body), np.where(foot > .01, 252 - 122 * foot, 255)).round()
        P.append(p); N.append(n); U.append(u); W.append(q); T.append(v['tri'].reshape(-1, 3)[:, ::-1] + base); base += m
    P, N, U, W, T = map(np.concatenate, (P, N, U, W, T)); assert len(P) < 65536
    r = np.zeros(len(P), np.dtype([('p', '<f4', 3), ('n', 'i1', 4), ('u', '<f4', 2)])); r['p'] = P * [1, 1, -1]; r['n'][:, :3] = np.round(np.clip(N, -1, 1) * 127); r['u'] = np.stack([U[:, 0], 1 - U[:, 1]], 1)
    b = struct.pack('<ii', len(P), T.size) + r.tobytes() + T.astype('<u2').tobytes(); front, back = P[:, 1].max(), P[:, 1].min()
    if not far and head: b += struct.pack('<i', len(kinds)) + np.array(kinds, '<f4').tobytes() + struct.pack('<4f', *fork) + struct.pack('<6f', head[0] * size, head[1] * size or front + .03, head[2] * size, tail[0] * size, tail[1] * size or back - .03, tail[2] * size) + W.astype('u1').tobytes()
    elif W[:, 3:].min() < 255: raise SystemExit(name + ' has a tint that would be lost')
    f = name + ('_far' if far else ''); open(OUT + f + '.bytes', 'wb').write(b); meta(f + '.bytes', 'soldier.bytes'); line = f'{f:26} {len(T):6} triangles  {P[:, 0].max() - P[:, 0].min():5.2f} x {front - back:5.2f} x {P[:, 2].max():4.2f} m  {len(kinds) - 1} wheels'
    if not wears or far:
        pics = [next(v for k, v in parts.items() if man(k) == who and v['colour']) for who in ((False, True) if two else (False,))]; beside([v['colour'] for v in pics], 256 if far else 1024, (128, 128, 128)).save(OUT + f + '.jpg', quality=90)
        meta(f + '.jpg', 'police_car.jpg')
        if not far: # red and green: flat; blue: roughness; alpha: what is not bare metal
            m = np.asarray(beside([v['rough'] for v in pics], 512, (0, 255, 0))); Image.fromarray(np.dstack([np.full_like(m[:, :, 0], 128), np.full_like(m[:, :, 0], 128), np.maximum(m[:, :, 1], 20), 255 - m[:, :, 2]])).save(OUT + f + '_m.png'); meta(f + '_m.png', 'police_car_m.png')
    print(line)

if __name__ == '__main__':
    for name, a in LIST.items():
        if len(sys.argv) > 1 and name not in sys.argv[1:]: continue
        pack(name, *a, False)
        if name.startswith('traffic_'): pack(name, *a, True)
