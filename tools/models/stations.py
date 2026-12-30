"""Turns the stations and stops modelled in Blender (art/stations/*.glb) into what the game loads: Resources/Models/stations.bytes and stations_far.bytes (the shapes, written like houses.bytes, see houses.py),
and in Surfaces one picture for each big building, "stops" for the mwendokasi station and the daladala stop, "stationsfar" for all the light versions, each with its _m.png (roughness only).
python3 tools/models/stations.py ; needs numpy and Pillow.
"""
import gzip, hashlib, io, json, os, struct, numpy as np
from PIL import Image
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../..'); OUT = ROOT + '/unity/Assets/Resources/'
# the order here is the order of Kinds in Sim/Stations.cs: file, its picture, its light version, its square in the picture of the light ones
ORDER = [('MwendoEntrance', 'stops', 1, 0), ('MwendoBay', 'stops', 1, 0), ('DaladalaStop', 'stops', 1, 0), ('StopSign', 'stops', 1, 0), ('StopSeller', 'stops', 1, 0), ('StopBench', 'stops', 0, 0),
         ('OldStation', 'oldstation', 1, 1), ('SgrStation', 'sgr', 1, 2), ('TazaraStation', 'tazara', 1, 3), ('MagufuliTerminal', 'magufuli', 1, 4), ('MwengeTerminal', 'mwenge', 1, 5)]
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
        if 'mesh' in o: p = j['meshes'][o['mesh']]['primitives'][0]; a = p['attributes']; shapes[o['name']] = [get(a['POSITION']), get(a['NORMAL']), get(a['COLOR_0']) if 'COLOR_0' in a else np.ones((j['accessors'][a['POSITION']]['count'], 4)), get(a['TEXCOORD_0'])] + [get(p['indices']).astype(np.uint16).ravel()]
    m = j['materials'][0]; pick = lambda t: pics[j['textures'][t['index']]['source']] if t else None; q = m['pbrMetallicRoughness']; return shapes, pick(q['baseColorTexture']), pick(m.get('normalTexture')), pick(q.get('metallicRoughnessTexture'))


def pack(P, N, C, U, T, painted=0):   # painted: 255 where the game paints a colour of its own over the picture
    r = np.zeros(len(P), np.dtype([('p', '<i2', 3), ('n', 'i1', 3), ('c', 'u1', 4), ('u', '<f4', 2)])); r['p'] = np.round(np.stack([P[:, 0], P[:, 2], P[:, 1]], 1) * 500); r['n'] = np.round(np.clip(np.stack([N[:, 0], N[:, 2], N[:, 1]], 1), -1, 1) * 127)
    r['c'][:, :3] = np.round(np.clip(srgb(C[:, :3]), 0, 1) * 255); r['c'][:, 3] = painted; r['u'] = np.stack([U[:, 0], 1 - U[:, 1]], 1)
    return struct.pack('<iiff', len(P), len(T), np.abs(P[:, 0]).max(), np.abs(P[:, 2]).max()) + r.tobytes() + T.astype('<u2').tobytes()
def flat(g):   # only the roughness counts; glass is smooth, and that is where rooms light up at night
    m = np.full((*g.shape, 4), 255, np.uint8); m[..., :2] = 128; m[..., 2] = np.maximum(g, 28); return Image.fromarray(m)
def rough(g, name): flat(g).save(f'{OUT}Surfaces/{name}_m.png')
def meta(path):   # Unity wants one beside every file; the same name always gets the same number
    if not os.path.exists(path + '.meta'): open(path + '.meta', 'w').write('fileFormatVersion: 2\nguid: ' + hashlib.md5(os.path.relpath(path, ROOT).replace(os.sep, '/').encode()).hexdigest() + '\n')
def stream(shape, colour, orm, picture):
    """One landmark in a file of its own, which the game fetches when you come near it: shape, picture, roughness, each after its length. Read by Landmarks in Packs.cs."""
    a, b = io.BytesIO(), io.BytesIO(); colour.resize((512, 512), Image.LANCZOS).save(a, 'JPEG', quality=86); flat(np.asarray(orm.resize((256, 256)))[..., 1]).save(b, 'PNG', optimize=True)
    folder = ROOT + '/unity/Assets/StreamingAssets/Landmarks'; os.makedirs(folder, exist_ok=True); path = f'{folder}/{picture}.pack'; open(path, 'wb').write(gzip.compress(b''.join(struct.pack('<i', len(q)) + q for q in (shape, a.getvalue(), b.getvalue())), 9, mtime=0)); meta(path)

def build(order, art, far_picture, wide, high, streamed=False):
    """Writes the shapes (file and file_far are named after art) and the pictures. far_picture is cut in squares of 256, wide by high. streamed: every full version gets a file of its own instead, see stream."""
    near, far, done = [], [], set(); sheet = np.full((high * 256, wide * 256, 3), 150, np.uint8)
    for name, picture, light, at in order:
        shapes, colour, _, orm = read(f'{ROOT}/art/{art}/{name}.glb'); s = next(iter(shapes.values())); near.append(pack(*s)); print(f'{name:20}{len(s[4]) // 3:5} triangles', end='')
        if streamed: stream(near[-1], colour, orm, picture)
        elif picture not in done: done.add(picture); z = 1024; colour.resize((z, z), Image.LANCZOS).save(f'{OUT}Surfaces/{picture}.jpg', quality=88); rough(np.asarray(orm.resize((z // 2, z // 2)))[..., 1], picture)
        if not light: far.append(struct.pack('<iiff', 0, 0, 0, 0)); print(); continue
        shapes, colour, _, _ = read(f'{ROOT}/art/{art}/{name}_far.glb'); s = next(iter(shapes.values())); side = 256 if isinstance(at, int) else 128; x, y = int(at * 256 % (wide * 256)) // 256 * 256, int(at) // wide * 256   # 5.25 is the second quarter of square 5
        if side == 128: q = int(at * 4) % 4; x += q % 2 * 128; y += q // 2 * 128
        u = np.clip(s[3], 0.004, 0.996); s[3] = np.stack([(u[:, 0] * side + x) / wide / 256, (u[:, 1] * side + y) / high / 256], 1); sheet[y:y + side, x:x + side] = np.asarray(colour.resize((side, side))); far.append(pack(*s)); print(f'{len(s[4]) // 3:6} far')
    for name, all in ((art, near), (art + '_far', far))[streamed:]: open(f'{OUT}Models/{name}.bytes', 'wb').write(struct.pack('<i', len(all)) + b''.join(all))
    sheet = np.asarray(Image.fromarray(sheet).resize((wide * 256, 2 ** round(np.log2(high * 256))), Image.LANCZOS))   # the sides must be powers of two
    c = sheet.astype(int); glass = (c[..., 2] > c[..., 0] + 12) & (c.max(2) < 120); Image.fromarray(sheet).save(f'{OUT}Surfaces/{far_picture}.jpg', quality=88); rough(np.where(glass, 40, 215).astype(np.uint8), far_picture)


if __name__ == '__main__': build(ORDER, 'stations', 'stationsfar', 4, 2)
