"""Reads the shapes and pictures out of a .glb (tools/models/people.py, vehicles.py)."""
import io, json, struct, numpy as np
from PIL import Image
KIND = {5120: 'i1', 5121: 'u1', 5122: '<i2', 5123: '<u2', 5125: '<u4', 5126: '<f4'}; WIDE = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4}

def read(path):
    """name -> at, turn, uv, limb, tint (red, green, blue, linear; both None where the file has none), tri, the pictures colour and rough (or None), and place: where the part stands"""
    b = open(path, 'rb').read(); n = struct.unpack('<I', b[12:16])[0]; j = json.loads(b[20:20 + n]); raw = b[28 + n:]
    def get(i):
        a = j['accessors'][i]; v = j['bufferViews'][a['bufferView']]; t = np.dtype(KIND[a['componentType']]); w = WIDE[a['type']]; at = v.get('byteOffset', 0) + a.get('byteOffset', 0); step = v.get('byteStride', t.itemsize * w)
        o = np.ndarray((a['count'], w), t, raw, at, (step, t.itemsize)).astype(np.float64); return o / np.iinfo(t).max if a.get('normalized') else o
    def pic(t):
        if not t: return None
        v = j['bufferViews'][j['images'][j['textures'][t['index']]['source']]['bufferView']]; o = v.get('byteOffset', 0); return Image.open(io.BytesIO(raw[o:o + v['byteLength']])).convert('RGB')
    over = {c: o for o in j['nodes'] for c in o.get('children', [])}; name = lambda o: j['nodes'].index(o)
    def place(o):
        t = np.array(o.get('translation', [0, 0, 0]), float); up = over.get(name(o)); return t if up is None else t + place(up)
    out = {}
    for o in j['nodes']:
        if 'mesh' not in o: continue
        p = j['meshes'][o['mesh']]['primitives'][0]; a = p['attributes']; q = j['materials'][p['material']]['pbrMetallicRoughness']
        out[o['name']] = dict(at=get(a['POSITION']), turn=get(a['NORMAL']), uv=get(a['TEXCOORD_0']), limb=get(a['_LIMB']) if '_LIMB' in a else None, tint=get(a['COLOR_0'])[:, :3] if 'COLOR_0' in a else None, place=place(o), tri=get(p['indices']).astype(int).ravel(), colour=pic(q.get('baseColorTexture')), rough=pic(q.get('metallicRoughnessTexture')))
    return out
