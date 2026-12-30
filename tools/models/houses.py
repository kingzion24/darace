"""Turns the houses modelled in Blender (art/houses/*.glb) into what the game loads: Resources/Models/houses.bytes and houses_far.bytes (the shapes), Surfaces/houses.jpg and housesfar.jpg with their _m.png (colours; direction, roughness, not metal).
python3 tools/models/houses.py ; needs numpy and Pillow.

A .bytes file: how many houses, then for each: points, triangle corners, half width and half depth of its walls (metres);
the points: place in 2 mm steps (x to the right seen from the street, y out to the street, z up), direction, colour (shade, and in the last part what the game paints: 255 wall, 128 awning or roof, 0 nothing), place on the picture; then the triangles.
"""
import io, json, os, struct, numpy as np
from PIL import Image
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../..'); OUT = ROOT + '/unity/Assets/Resources/'
# the order here is the order of Kit in Sim/Houses.cs
ORDER = ['CornerFlats', 'DukaRow', 'KariakooShophouse', 'MarketStalls', 'MasakiHouse', 'Mosque', 'PostaOldHouse', 'PostaTower', 'RedRoofHouse', 'SlabFlats', 'SwahiliHouse', 'Unfinished', 'YellowShop', 'FlatsTower', 'GlassTower', 'OfficeBlock']
KIND = {5120: 'i1', 5121: 'u1', 5122: '<i2', 5123: '<u2', 5125: '<u4', 5126: '<f4'}; WIDE = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4}
srgb = lambda c: np.where(c <= .0031308, c * 12.92, 1.055 * np.maximum(c, 0) ** (1 / 2.4) - .055)

def read(path):
    b = open(path, 'rb').read(); n = struct.unpack('<I', b[12:16])[0]; j = json.loads(b[20:20 + n]); raw = b[28 + n:]
    def get(i):
        a = j['accessors'][i]; v = j['bufferViews'][a['bufferView']]; t = np.dtype(KIND[a['componentType']]); w = WIDE[a['type']]; at = v.get('byteOffset', 0) + a.get('byteOffset', 0); step = v.get('byteStride', t.itemsize * w)
        o = np.ndarray((a['count'], w), t, raw, at, (step, t.itemsize)).astype(np.float64); return o / np.iinfo(t).max if a.get('normalized') else o
    pics = [Image.open(io.BytesIO(raw[(v := j['bufferViews'][i['bufferView']]).get('byteOffset', 0):][:v['byteLength']])).convert('RGB') for i in j['images']]
    shapes = {}
    for o in j['nodes']:
        if 'mesh' in o: p = j['meshes'][o['mesh']]['primitives'][0]; a = p['attributes']; shapes[o['name']] = [get(a[k]) for k in ('POSITION', 'NORMAL', 'COLOR_0', 'TEXCOORD_0')] + [get(p['indices']).astype(np.uint16).ravel()]
    m = j['materials'][0]; pick = lambda t: pics[j['textures'][t['index']]['source']] if t else None; q = m['pbrMetallicRoughness']; return shapes, pick(q['baseColorTexture']), pick(m.get('normalTexture')), pick(q.get('metallicRoughnessTexture'))

def write(name, shapes, tail, walls):
    out = [struct.pack('<i', len(ORDER))]
    for k in ORDER:
        P, N, C, U, T = shapes[k + tail]
        if k not in walls:   # the walls are what the game paints, close to the ground; awnings and balconies stand out from them
            low = P[(P[:, 1] < 3) & (P[:, 1] > .5)] if not (C[:, 3] > .9).any() else P[(C[:, 3] > .9) & (P[:, 1] < 6)]; walls[k] = [float(np.percentile(np.abs(low[:, 0]), 90)), float(-low[:, 2].min())]
        r = np.zeros(len(P), np.dtype([('p', '<i2', 3), ('n', 'i1', 3), ('c', 'u1', 4), ('u', '<f4', 2)])); r['p'] = np.round(np.stack([P[:, 0], P[:, 2], P[:, 1]], 1) * 500); r['n'] = np.round(np.clip(np.stack([N[:, 0], N[:, 2], N[:, 1]], 1), -1, 1) * 127)
        r['c'][:, :3] = np.round(np.clip(srgb(C[:, :3]), 0, 1) * 255); r['c'][:, 3] = np.where(C[:, 3] > .75, 255, np.where(C[:, 3] > .25, 128, 0)); r['u'] = np.stack([U[:, 0], 1 - U[:, 1]], 1)
        out += [struct.pack('<iiff', len(P), len(T), *walls[k]), r.tobytes(), T.astype('<u2').tobytes()]; print(f"{k + tail:24}{len(P):6} points {len(T) // 3:5} triangles  walls {walls[k][0]:.2f} x {walls[k][1]:.2f}  high {P[:, 1].max():.1f}")
    open(f'{OUT}Models/{name}.bytes', 'wb').write(b''.join(out))

walls = {}; near, colour, bump, rough = read(ROOT + '/art/houses/DarHouses.glb'); write('houses', near, '', walls); far, small, _, _ = read(ROOT + '/art/houses/DarHouses_far.glb'); write('houses_far', far, '_far', walls)
colour.resize((1024, 1024), Image.LANCZOS).save(OUT + 'Surfaces/houses.jpg', quality=90); b = np.asarray(bump.resize((512, 512))); r = np.asarray(rough.resize((512, 512))); Image.fromarray(np.dstack([b[..., 0], b[..., 1], np.maximum(r[..., 1], 28), 255 - r[..., 2] * (r[..., 2] > 60)]).astype(np.uint8)).save(OUT + 'Surfaces/houses_m.png')
c = np.asarray(small).astype(np.float32); teal = (c[..., 0] < 95) & (c[..., 1] > 85) & (c[..., 2] > 85) & (abs(c[..., 1] - c[..., 2]) < 45); m = np.full((*c.shape[:2], 4), 255, np.uint8); m[..., :2] = 128; m[..., 2] = np.where(teal, 30, 215)   # glass is smooth, so that rooms light up at night
ink = c.max(2, keepdims=True) < 8; from PIL import ImageFilter
soft = Image.fromarray(np.where(ink, 150, c).astype(np.uint8)).filter(ImageFilter.GaussianBlur(5)); Image.fromarray(np.where(ink, np.asarray(soft), c).astype(np.uint8)).save(OUT + 'Surfaces/housesfar.jpg', quality=88); Image.fromarray(m).resize((512, 512), Image.BOX).save(OUT + 'Surfaces/housesfar_m.png')
