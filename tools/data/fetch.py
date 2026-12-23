#!/usr/bin/env python3
"""Downloads the real Dar es Salaam from Overture Maps (which carries OpenStreetMap) and writes
data/dar-roads.geojson and data/dar-town.json. Run it again only to refresh the town:

    pip install duckdb shapely rasterio pyproj
    python3 tools/data/fetch.py <empty work folder>

Overture has no lane counts and no bus lanes, so those come from OpenStreetMap: the lane counts by asking
for the main roads by number, the bus lanes from data/dar-busways.geojson. Few buildings have a height either:
where Overture has none it is measured from Google's Open Buildings 2.5D Temporal (2023, CC BY 4.0).
"""
import json, math, os, re, sys, time, urllib.error, urllib.request
import duckdb
from shapely.geometry import LineString, Point, Polygon, box, shape
from shapely.ops import unary_union
from shapely.strtree import STRtree

RELEASE = 's3://overturemaps-us-west-2/release/2026-12-16.0/'
WEST, EAST, SOUTH, NORTH = 39.262, 39.304, -6.922, -6.800
work = sys.argv[1]; data = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../data')
LON0, LAT0 = 39.28, -6.86; KX, KY = math.cos(math.radians(LAT0)) * 111320, 110574
def metres(c): return ((c[0] - LON0) * KX, (c[1] - LAT0) * KY)
def degrees(x, y): return round((x / KX + LON0) * 1e6), round((y / KY + LAT0) * 1e6)

for key in ('AWS_ACCESS_KEY_ID', 'AWS_SECRET_ACCESS_KEY'): os.environ.pop(key, None)   # a public bucket: ask as nobody
os.environ['AWS_SHARED_CREDENTIALS_FILE'] = os.devnull
db = duckdb.connect(); db.execute("install httpfs; load httpfs; install spatial; load spatial; set s3_region='us-west-2'")
def layer(path, columns):
    file = os.path.join(work, path.split('=')[-1] + '.json')
    if not os.path.exists(file):
        print('downloading', path)
        db.execute(f"""copy (select {columns}, ST_AsGeoJSON(geometry) as g from read_parquet('{RELEASE}{path}/*', hive_partitioning=1)
            where bbox.xmin < {EAST} and bbox.xmax > {WEST} and bbox.ymin < {NORTH} and bbox.ymax > {SOUTH}) to '{file}' (format json)""")
    out = []
    for line in open(file):
        o = json.loads(line); o['g'] = o['g'] if isinstance(o['g'], dict) else json.loads(o['g']); out.append(o)
    return out

# ---- roads -------------------------------------------------------------------------------------------
KEEP = {'trunk', 'primary', 'secondary', 'tertiary', 'residential', 'unclassified'}
roads = [r for r in layer('theme=transportation/type=segment', 'id, names.primary as name, class, subclass, subtype, access_restrictions, sources[1].record_id as rid') if r['subtype'] == 'road' and r['class'] in KEEP]
def number(r): return r['rid'].split('@')[0][1:] if r['rid'] and r['rid'][0] == 'w' else None
file = os.path.join(work, 'lanes.json')
if not os.path.exists(file):
    lanes = {}
    def ask(ids):
        try:
            q = urllib.request.Request('https://api.openstreetmap.org/api/0.6/ways.json?ways=' + ','.join(ids), headers={'User-Agent': 'game-map-tool/1.0'})
            for e in json.load(urllib.request.urlopen(q, timeout=60))['elements']: lanes[str(e['id'])] = e.get('tags', {}).get('lanes')
        except urllib.error.HTTPError as e:
            if e.code != 404: raise
            if len(ids) > 1: ask(ids[:len(ids) // 2]); ask(ids[len(ids) // 2:])   # one of them was deleted since
    ids = sorted({number(r) for r in roads if number(r) and r['class'] != 'residential'})
    for i in range(0, len(ids), 250): ask(ids[i:i + 250]); time.sleep(1)
    json.dump(lanes, open(file, 'w'))
lanes = json.load(open(file)); features = []
for r in roads:
    one = any(a['access_type'] == 'denied' and a.get('when') and a['when'].get('heading') == 'backward' and not a['when'].get('mode') for a in r['access_restrictions'] or [])
    n = lanes.get(number(r) or ''); p = {'name': r['name'] or '', 'highway': r['class'] + ('_link' if r['subclass'] == 'link' else ''), 'one': int(one)}
    if n and n.isdigit(): p['lanes'] = int(n)
    features.append({'type': 'Feature', 'properties': p, 'geometry': {'type': 'LineString', 'coordinates': [[round(c[0], 6), round(c[1], 6)] for c in r['g']['coordinates']]}})
features.sort(key=lambda f: (f['properties']['highway'], f['properties']['name'], f['geometry']['coordinates'][0]))
with open(os.path.join(data, 'dar-roads.geojson'), 'w') as f: f.write('{"type":"FeatureCollection","features":[\n' + ',\n'.join(json.dumps(x, ensure_ascii=False, separators=(',', ':')) for x in features) + '\n]}\n')
print(len(features), 'roads,', sum('lanes' in f['properties'] for f in features), 'with a lane count')

# ---- buildings: every outline becomes one box, or a few when it is L- or U-shaped ----------------------
main = unary_union([LineString([metres(c) for c in r['g']['coordinates']]).buffer(230) for r in roads if r['class'] in ('trunk', 'primary', 'secondary', 'tertiary')] + [Point(*metres(c)).buffer(r) for c, r in (((39.2885, -6.8165), 1300), ((39.2752, -6.8190), 1000))])  # and all of Posta and Kariakoo
KIND = {'mosque': 'm', 'church': 'c', 'cathedral': 'c', 'industrial': 'i', 'warehouse': 'i', 'hangar': 'i', 'school': 's', 'university': 's', 'college': 's', 'hospital': 's', 'public': 's', 'government': 's', 'commercial': 'b', 'retail': 'b', 'office': 'b', 'hotel': 'b', 'supermarket': 'b', 'apartments': 'a', 'roof': 'r', 'kiosk': 'b', 'train_station': 's'}
def boxes(poly):
    rect = poly.minimum_rotated_rectangle
    if rect.geom_type != 'Polygon' or rect.area < 12: return []
    c = list(rect.exterior.coords); a, b = math.dist(c[0], c[1]), math.dist(c[1], c[2]); i = 0 if a >= b else 1; l, w = max(a, b), min(a, b)
    ux, uy = (c[i + 1][0] - c[i][0]) / l, (c[i + 1][1] - c[i][1]) / l; mx, my = rect.centroid.x, rect.centroid.y
    if poly.area / rect.area > 0.8 or poly.area < 350: k = math.sqrt(max(0.6, poly.area / rect.area)); return [(mx, my, ux, uy, l * k / 2, w * k / 2)]
    # lay a grid over it and keep cutting out the biggest full rectangle
    s = max(2.5, l / 40); nx, ny = max(1, int(l / s)), max(1, int(w / s)); sx, sy = l / nx, w / ny; grid = [[poly.contains(Point(mx + ux * u - uy * v, my + uy * u + ux * v)) for u in ((i + .5) * sx - l / 2 for i in range(nx))] for v in ((j + .5) * sy - w / 2 for j in range(ny))]
    total = sum(map(sum, grid)); left = total; out = []
    while left > total * 0.12 and len(out) < 7:
        best = (0,); high = [0] * nx
        for j in range(ny):
            for i in range(nx): high[i] = high[i] + 1 if grid[j][i] else 0
            for i in range(nx):
                low = 10 ** 9
                for e in range(i, nx):
                    low = min(low, high[e])
                    if not low: break
                    if low * (e - i + 1) > best[0]: best = (low * (e - i + 1), i, e, j - low + 1, j)
        n, i0, i1, j0, j1 = best
        if n * sx * sy < 40: break
        for j in range(j0, j1 + 1):
            for i in range(i0, i1 + 1): grid[j][i] = False
        left -= n; u, v = (i0 + i1 + 1) / 2 * sx - l / 2, (j0 + j1 + 1) / 2 * sy - w / 2; out.append((mx + ux * u - uy * v, my + uy * u + ux * v, ux, uy, (i1 - i0 + 1) * sx / 2, (j1 - j0 + 1) * sy / 2))
    return out
# heights seen from satellites, one value every half metre; the picture is wide, so only this part of it is fetched
import numpy as np, rasterio
from pyproj import Transformer
from rasterio.windows import from_bounds
utm = Transformer.from_crs(4326, 32737, always_xy=True); tall = os.path.join(work, 'heights.npz')
if not os.path.exists(tall):
    a, b = utm.transform(WEST, SOUTH), utm.transform(EAST, NORTH); parts = []; print('downloading heights')
    for tile, top in (('j3wgS2F4weQ', 9253712), ('Jw3z5VsfxcY', 9241212)):
        with rasterio.open(f'https://storage.googleapis.com/open-buildings-temporal-data/v1/geotiffs/185c4_2023_06_30/tile_{tile}.tif') as t:
            parts.append(t.read((2, 3), window=from_bounds(a[0], max(a[1], top - 12500), b[0], min(b[1], top), t.transform).round_offsets().round_lengths()))
    np.savez_compressed(tall, h=np.concatenate([p[0] for p in parts]).clip(0, 100).astype(np.float16), seen=(np.concatenate([p[1] for p in parts]).clip(0, 1) * 255).astype(np.uint8), at=[a[0], b[1]])
tall = np.load(tall); high, seen, (west, north) = tall['h'], tall['seen'], tall['at']
def floors_seen(poly):
    """Floors by the height in the middle of the outline, 0 where nothing was seen."""
    p = poly.centroid; lon, lat = p.x / KX + LON0, p.y / KY + LAT0; x, y = utm.transform(lon, lat); r = max(2, int(min(math.sqrt(poly.area) * .35, 12) * 2)); i, j = int((x - west) * 2), int((north - y) * 2)
    q = (slice(max(0, j - r), j + r + 1), slice(max(0, i - r), i + r + 1)); ok = seen[q] > 90; return max(1, round(float(np.percentile(high[q][ok].astype(np.float32), 70)) / 3.3)) if ok.sum() > 8 else 0
rows, named = [], []; area = box(*metres((WEST, SOUTH)), *metres((EAST, NORTH)))
from shapely.prepared import prep
near, inside = prep(main), prep(area)
for b in layer('theme=buildings/type=building', 'id, names.primary as name, height, num_floors, class'):
    for ring in ([b['g']['coordinates'][0]] if b['g']['type'] == 'Polygon' else [q[0] for q in b['g']['coordinates']]):
        poly = Polygon([metres(c) for c in ring])
        if not poly.is_valid: poly = poly.buffer(0)
        if poly.geom_type != 'Polygon' or poly.is_empty or not inside.contains(poly.centroid) or not near.contains(poly.centroid): continue
        floors = b['num_floors'] or (round(b['height'] / 3.2) if b['height'] else floors_seen(poly)); kind = KIND.get(b['class'], 'h'); parts = boxes(poly)
        if not parts: continue
        if b['name']: named.append([b['name'].strip(), *degrees(poly.centroid.x, poly.centroid.y), floors, kind, len(rows), len(parts), round(poly.area)])
        for x, y, ux, uy, l, w in parts: rows.append([*degrees(x, y), round(ux * 1000), round(uy * 1000), round(l * 10), round(w * 10), floors, kind, len(parts)])
print(len(rows), 'boxes,', len(named), 'names')

# ---- coast, trees, bus stations ------------------------------------------------------------------------
def rings(g): return [g['coordinates']] if g['type'] == 'Polygon' else g['coordinates'] if g['type'] == 'MultiPolygon' else []
sea = unary_union([Polygon([metres(c) for c in p[0]], [[metres(c) for c in h] for h in p[1:]]).buffer(0) for w in layer('theme=base/type=water', 'names.primary as name, subtype, class') if w['subtype'] == 'ocean' for p in rings(w['g'])])
sea = sea.intersection(box(*metres((WEST, SOUTH)), *metres((39.325, -6.785)))); parts = list(sea.geoms) if hasattr(sea, 'geoms') else [sea]; parts.sort(key=lambda p: -p.area); print('sea', [round(p.area) for p in parts[:5]])
sea = [[list(degrees(*c)) for c in parts[0].simplify(3).exterior.coords[:-1]]]
trees = [degrees(*metres(t['g']['coordinates'])) for t in layer('theme=base/type=land', 'subtype, class, names.primary as name') if t['class'] == 'tree' and t['g']['type'] == 'Point']
trees = [list(t) for t in trees if near.contains(Point(*metres((t[0] / 1e6, t[1] / 1e6))))]
stops = [(s['name'], Point(*metres(s['g']['coordinates']))) for s in layer('theme=base/type=infrastructure', 'names.primary as name, subtype, class') if s['class'] in ('bus_stop', 'bus_station') and s['g']['type'] == 'Point' and s['name']]
stations = []
for s in layer('theme=base/type=infrastructure', 'names.primary as name, subtype, class'):
    if s['class'] not in ('platform', 'bus_stop', 'bus_station') or s['g']['type'] != 'Polygon': continue
    p = Polygon([metres(c) for c in s['g']['coordinates'][0]]); q = boxes(p)
    if q and 20 < q[0][4] * 2 < 160 and q[0][5] * 2 < 14: stations.append([s['name'] or '', *degrees(q[0][0], q[0][1]), round(q[0][2] * 1000), round(q[0][3] * 1000), round(q[0][4] * 10), round(q[0][5] * 10)])
print(len(trees), 'trees', len(stations), 'long platforms', [s[0] for s in stations])
with open(os.path.join(data, 'dar-town.json'), 'w') as f:
    f.write('{"source":"Overture Maps, OpenStreetMap contributors and others, ODbL; heights: Google Open Buildings 2.5D Temporal, CC BY 4.0",\n' + ',\n'.join(f'"{k}":[\n' + ',\n'.join(json.dumps(r, ensure_ascii=False, separators=(',', ':')) for r in v) + ']' for k, v in (('buildings', rows), ('named', named), ('sea', sea), ('trees', trees), ('stations', stations))) + '}\n')
