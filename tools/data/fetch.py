#!/usr/bin/env python3
"""Downloads the real Dar es Salaam from Overture Maps (which carries OpenStreetMap) and writes
data/dar-ways.json (the races), data/dar-roads.geojson and data/dar-town.json. Run it again only to refresh the town:

    pip install duckdb shapely rasterio pyproj
    python3 tools/data/fetch.py <empty work folder>

With SAME_WAYS=1 before it, the races stay as they are and only the town is downloaded, for a new stretch in area.json.

Overture has no lane counts and no bus lanes, so those come from OpenStreetMap: the lane counts by asking
for the main roads by number, the bus lanes from data/dar-busways.geojson. Few buildings have a height either:
where Overture has none it is measured from Google's Open Buildings 2.5D Temporal (2023, CC BY 4.0).
How high the ground lies comes from the Copernicus DEM GLO-30, one height every 30 metres.
"""
import json, math, os, subprocess, sys, time, urllib.error, urllib.parse, urllib.request
from concurrent.futures import ThreadPoolExecutor
from multiprocessing import Pool
import duckdb, numpy as np, rasterio
from pyproj import Transformer
from rasterio.windows import Window
from shapely.geometry import LineString, MultiLineString, Point, Polygon, box, shape
from shapely.ops import unary_union
from shapely.prepared import prep

RELEASE = 's3://overturemaps-us-west-2/release/2026-12-16.0/'
WEST, EAST, SOUTH, NORTH = 39.085, 39.36, -6.945, -6.66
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

# ---- roads: all of them first, then the ways of each race, then only the roads near those ways ----------------
# The road's own number in OpenStreetMap. A numbered road such as Morogoro Road (T1) names its route first, so take the source that stands for the road itself.
OSM = "[x.record_id for x in sources if coalesce(x.property, '') = ''][1] as rid"
KEEP = {'trunk', 'primary', 'secondary', 'tertiary', 'residential', 'unclassified'}; BIG = {'trunk', 'primary', 'secondary', 'tertiary'}
# Kivukoni: the open map calls the streets to the State House, the fish market and the Kigamboni ferry "service" roads, like the lanes inside a yard, but everybody drives there.
# Their numbers in OpenStreetMap: Luthuli Street, Magogoni Street, Kivukoni Front, Barack Obama Drive at the fish market, the ferry's loop, Madaraka Street, and the ramp in Kigamboni.
STREETS = {'w' + n for n in '23363328 370433128 25929298 445961688 445961683 23331865 302916092 306215063 27514573 889330901 1138454517'.split()}
def street(r):
    if r['class'] != 'service' or (r['rid'] or '').split('@')[0] not in STREETS: return r
    r['class'] = 'unclassified'
    for a in r['access_restrictions'] or []:
        # the sea road in front of the State House is only for people with a permit: the game has the part north of it, up to the gate
        if a['access_type'] == 'allowed' and a['between']: r['g']['coordinates'] = [q for q in r['g']['coordinates'] if q[1] > -6.8122]
    r['access_restrictions'] = [a for a in r['access_restrictions'] or [] if not a['between']]
    return r
roads = [r for r in map(street, layer('theme=transportation/type=segment', 'id, names.primary as name, class, subclass, subtype, access_restrictions, road_flags, level_rules, ' + OSM)) if r['subtype'] == 'road' and r['class'] in KEEP]
# Roads closed for building work are left out, so the races take the way round, as people do. In December 2026 that is the old Morogoro Road
# across Jangwani, which the open map expects back in March 2027. To drive the old road again, set this to True and run fetch.py and `npm run map`.
OPEN_CLOSED_ROADS = False
if not OPEN_CLOSED_ROADS: roads = [r for r in roads if not any('is_under_construction' in f['values'] for f in r['road_flags'] or [])]
def bridges(r):
    """[floor, from, to] for every part of a road on a bridge, as shares of its length. Floor 2 is a bridge over a bridge."""
    out = []
    for f in r['road_flags'] or []:
        if 'is_bridge' not in f['values']: continue
        a, b = f['between'] or (0, 1); level = max([v['value'] for v in r['level_rules'] or [] if (v['between'] or (0, 1))[0] < b and (v['between'] or (0, 1))[1] > a] or [1]); out.append([max(1, level), round(a, 4), round(b, 4)])
    return out
def feature(r):
    one = any(a['access_type'] == 'denied' and a.get('when') and a['when'].get('heading') == 'backward' and not a['when'].get('mode') for a in r['access_restrictions'] or [])
    return {'type': 'Feature', 'properties': {'name': r['name'] or '', 'highway': r['class'] + ('_link' if r['subclass'] == 'link' else ''), 'one': int(one or r.get('ring', False)), **({'up': bridges(r)} if bridges(r) else {})}, 'geometry': {'type': 'LineString', 'coordinates': [[round(c[0], 6), round(c[1], 6)] for c in r['g']['coordinates']]}}
def circle(c):
    """Centre, radius and the angle turned through (clockwise is negative) of a line that is part of a circle, or None."""
    p = [metres(q) for q in c]; a = np.array([[x, y, 1] for x, y in p]); x, y, k = np.linalg.lstsq(2 * a * [1, 1, .5], np.array([x * x + y * y for x, y in p]), rcond=None)[0]
    r = math.sqrt(max(0, k + x * x + y * y)); turn = [math.atan2(q[1] - y, q[0] - x) for q in p]; return (x, y, r, sum((b - a + math.pi) % (2 * math.pi) - math.pi for a, b in zip(turn, turn[1:]))) if 6 < r < 45 and all(abs(math.dist(q, (x, y)) - r) < 1 for q in p) else None
def roundabouts(roads):
    """Some roundabouts are mapped as if you could go round them both ways. Make them one way, clockwise, because Tanzania drives on the left."""
    near = {}; done = 0
    for r in roads:
        for x, y in {(int(x // 100), int(y // 100)) for x, y in map(metres, r['g']['coordinates'])}: near.setdefault((x, y), []).append(r)
    for r in roads:
        c = r['g']['coordinates']; ring = circle(c) if 4 <= len(c) < 40 and not r.get('ring') and not feature(r)['properties']['one'] else None
        if not ring or abs(ring[3]) < 0.7: continue
        x, y, size, _ = ring; parts = {}
        for i in (-1, 0, 1):
            for j in (-1, 0, 1):
                for q in near.get((int(x // 100) + i, int(y // 100) + j), []):
                    if all(abs(math.dist(metres(v), (x, y)) - size) < 1.5 for v in q['g']['coordinates']): parts[q['id']] = q
        def turned(q): t = [math.atan2(v[1] - y, v[0] - x) for v in map(metres, q['g']['coordinates'])]; return sum((b - a + math.pi) % (2 * math.pi) - math.pi for a, b in zip(t, t[1:]))
        if sum(abs(turned(q)) for q in parts.values()) < 5.8 or any(q['road_flags'] for q in parts.values()): continue
        done += 1
        for q in parts.values():
            q['ring'] = True
            if turned(q) > 0: q['g']['coordinates'].reverse()
    print(done, 'roundabouts made one way')
roundabouts(roads)
every = os.path.join(work, 'all-roads.geojson'); json.dump({'features': [feature(r) for r in roads]}, open(every, 'w'))
if not os.environ.get('SAME_WAYS'): subprocess.run(['node', os.path.join(data, '../tools/data/ways.mjs'), every, os.path.join(data, 'dar-ways.json')], check=True)
# Which part of the town is downloaded: round the ways of the races, and round the lines in area.json, so that races can change without a new download.
area = json.load(open(os.path.join(data, '../tools/data/area.json')))
ways = MultiLineString([[metres(c) for c in l] for l in [w['p'] for r in json.load(open(os.path.join(data, 'dar-ways.json'))) for w in r['ways']] + area])
CELL = 20
def cells(shape, far):
    """The squares of the map within so many metres of a line: quicker to ask than the line itself."""
    out = set(); area = unary_union([g.buffer(far) for g in getattr(shape, 'geoms', [shape])]); near = prep(area)
    for part in getattr(area, 'geoms', [area]):
        x0, y0, x1, y1 = part.bounds
        for i in range(int(x0 // 500), int(x1 // 500) + 1):
            for j in range(int(y0 // 500), int(y1 // 500) + 1):
                if not near.intersects(box(i * 500, j * 500, i * 500 + 500, j * 500 + 500)): continue
                out.update((x, y) for x in range(i * 25, i * 25 + 25) for y in range(j * 25, j * 25 + 25) if near.contains(Point((x + .5) * CELL, (y + .5) * CELL)))
    return out
def within(where, c): x, y = metres(c); return (int(x // CELL), int(y // CELL)) in where
wide, close = cells(ways, 700), cells(ways, 260)
roads = [r for r in roads if any(within(wide if r['class'] in BIG else close, c) for c in r['g']['coordinates'])]
def number(r): return r['rid'].split('@')[0][1:] if r['rid'] and r['rid'][0] == 'w' else None
file = os.path.join(work, 'lanes.json'); lanes = json.load(open(file)) if os.path.exists(file) else {}
def ask(ids):
    try:
        q = urllib.request.Request('https://api.openstreetmap.org/api/0.6/ways.json?ways=' + ','.join(ids), headers={'User-Agent': 'game-map-tool/1.0'})
        for i in ids: lanes[i] = None
        for e in json.load(urllib.request.urlopen(q, timeout=60))['elements']: lanes[str(e['id'])] = e.get('tags', {}).get('lanes')
    except urllib.error.HTTPError as e:
        if e.code != 404: raise
        if len(ids) > 1: ask(ids[:len(ids) // 2]); ask(ids[len(ids) // 2:])   # one of them was deleted since
ids = sorted({number(r) for r in roads if number(r) and r['class'] != 'residential'} - set(lanes))
for i in range(0, len(ids), 250): ask(ids[i:i + 250]); json.dump(lanes, open(file, 'w')); time.sleep(1)
features = []
for r in roads:
    f = feature(r); n = lanes.get(number(r) or '')
    if n and n.isdigit(): f['properties']['lanes'] = int(n)
    features.append(f)
features.sort(key=lambda f: (f['properties']['highway'], f['properties']['name'], f['geometry']['coordinates'][0]))
with open(os.path.join(data, 'dar-roads.geojson'), 'w') as f: f.write('{"type":"FeatureCollection","features":[\n' + ',\n'.join(json.dumps(x, ensure_ascii=False, separators=(',', ':')) for x in features) + '\n]}\n')
print(len(features), 'roads,', sum('lanes' in f['properties'] for f in features), 'with a lane count')
subprocess.run([sys.executable, os.path.join(data, '../tools/data/widths.py')], check=True)

# ---- how high the ground lies: one height every 50 metres --------------------------------------------------
# The satellite sees roofs and trees too, so take a low value from the neighbourhood and smooth it.
file = os.path.join(work, 'dem.tif')
if not os.path.exists(file): urllib.request.urlretrieve('https://copernicus-dem-30m.s3.amazonaws.com/Copernicus_DSM_COG_10_S07_00_E039_00_DEM/Copernicus_DSM_COG_10_S07_00_E039_00_DEM.tif', file)
def blur(a, sigma):
    k = np.exp(-np.arange(-8, 9) ** 2 / (2 * sigma * sigma)); k /= k.sum()
    for axis in (0, 1): a = np.apply_along_axis(lambda v: np.convolve(np.pad(v, 8, 'edge'), k, 'valid'), axis, a)
    return a
with rasterio.open(file) as t:
    (r0, c0), (r1, c1) = t.index(WEST - .02, NORTH + .02), t.index(EAST + .02, SOUTH - .02); z = t.read(1, window=Window(c0, r0, c1 - c0, r1 - r0)).astype(float)
    low = np.percentile(np.stack([np.roll(z, (i, j), (0, 1)) for i in range(-2, 3) for j in range(-2, 3)]), 25, axis=0); z = blur(low, 2.2)
    STEP = 50; x0, y0 = metres((WEST, SOUTH)); x1, y1 = metres((EAST, NORTH)); nx, ny = int((x1 - x0) / STEP) + 1, int((y1 - y0) / STEP) + 1; rows = []
    for j in range(ny):
        for i in range(nx):
            fx, fy = ((x0 + i * STEP) / KX + LON0 - t.bounds.left) / t.res[0] - c0 - .5, (t.bounds.top - (y0 + j * STEP) / KY - LAT0) / t.res[1] - r0 - .5; a, b = int(fx), int(fy); u, v = fx - a, fy - b
            rows.append(round(float((z[b, a] * (1 - u) + z[b, a + 1] * u) * (1 - v) + (z[b + 1, a] * (1 - u) + z[b + 1, a + 1] * u) * v) * 10))
with open(os.path.join(data, 'dar-heights.json'), 'w') as f: json.dump({'source': 'Copernicus DEM GLO-30, (c) DLR e.V. 2010-2014 and (c) Airbus Defence and Space GmbH 2014-2018, provided under COPERNICUS by the European Union and ESA', 'west': WEST, 'south': SOUTH, 'step': STEP, 'across': nx, 'heights': rows}, f, separators=(',', ':'))
print('heights', nx, 'x', ny, 'from', min(rows) / 10, 'to', max(rows) / 10)

# ---- buildings: every outline becomes one box, or a few when it is L- or U-shaped ----------------------
# deep beside the ways themselves, one row beside the other big roads nearby, and all of Posta and Kariakoo
town = cells(ways, 230) | cells(unary_union([LineString([metres(c) for c in r['g']['coordinates']]) for r in roads if r['class'] in BIG]), 60) | cells(Point(*metres((39.2885, -6.8165))), 700) | cells(Point(*metres((39.2752, -6.8190))), 500)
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
# heights seen from satellites, one value a metre; the picture is wide, so only the squares with town in them are fetched
utm = Transformer.from_crs(4326, 32737, always_xy=True); tall = os.path.join(work, 'heights.npz'); S = 500
TILES = {(498300, 9241212): '2xuenu9gALk', (510800, 9253712): '4_ElXPilLsQ', (510800, 9241212): '8AF5QgEIeRM', (498300, 9253712): 'DjhThVl10WI', (535800, 9266212): 'Hko5UMfhWE4', (523300, 9241212): 'Jw3z5VsfxcY',
         (498300, 9266212): 'QJbVt3vnJnk', (535800, 9241212): 'Rt5APD2nA8g', (510800, 9266212): 'g7_cmCtPLRY', (523300, 9266212): 'itPRsQm2_3M', (523300, 9253712): 'j3wgS2F4weQ', (535800, 9253712): 'k2eLPgKfqw8'}   # west and north edge
def corner(c): return utm.transform(c[0] * CELL / KX + LON0, c[1] * CELL / KY + LAT0)
if not os.path.exists(tall):
    want = {}
    for x, y in {(int((x - 498300) // S), int((9266212 - y) // S)) for x, y in map(corner, town)}: want.setdefault((498300 + x // 25 * 12500, 9266212 - y // 25 * 12500), []).append((x, y))
    def fetch(job):
        at, squares = job; out = {}
        with rasterio.open(f'https://storage.googleapis.com/open-buildings-temporal-data/v1/geotiffs/185c4_2023_06_30/tile_{TILES[at]}.tif') as t:
            for x, y in squares:
                h, seen = t.read((2, 3), window=Window(x % 25 * S * 2, y % 25 * S * 2, S * 2, S * 2), out_shape=(2, S, S)); out[f'{x},{y}'] = np.where(seen > .35, h.clip(.1, 100), 0).astype(np.float16)
        return out
    jobs = [(at, l[i:i + 12]) for at, l in want.items() for i in range(0, len(l), 12)]; print('downloading heights,', sum(map(len, want.values())), 'squares'); every = {}
    with ThreadPoolExecutor(16) as pool:
        for o in pool.map(fetch, jobs): every.update(o)
    np.savez_compressed(tall, **every)
tall = dict(np.load(tall))
def floors_seen(poly):
    """Floors by the height in the middle of the outline, 0 where nothing was seen."""
    p = poly.centroid; x, y = utm.transform(p.x / KX + LON0, p.y / KY + LAT0); q = tall.get(f'{int((x - 498300) // S)},{int((9266212 - y) // S)}'); r = max(1, int(min(math.sqrt(poly.area) * .35, 12))); i, j = int((x - 498300) % S), int((9266212 - y) % S)
    if q is None: return 0
    q = q[max(0, j - r):j + r + 1, max(0, i - r):i + r + 1]; ok = q[q > 0]; return max(1, round(float(np.percentile(ok.astype(np.float32), 70)) / 3.3)) if ok.size > 3 else 0
def build(b):
    out = []
    for ring in ([b['g']['coordinates'][0]] if b['g']['type'] == 'Polygon' else [q[0] for q in b['g']['coordinates']]):
        poly = Polygon([metres(c) for c in ring])
        if not poly.is_valid: poly = poly.buffer(0)
        if poly.geom_type != 'Polygon' or poly.is_empty: continue
        c = poly.centroid
        if (int(c.x // CELL), int(c.y // CELL)) not in town: continue
        floors = b['num_floors'] or (round(b['height'] / 3.2) if b['height'] else floors_seen(poly)); parts = boxes(poly)
        if parts: out.append((b['name'], *degrees(c.x, c.y), floors, KIND.get(b['class'], 'h'), round(poly.area), [(*degrees(x, y), round(ux * 1000), round(uy * 1000), round(l * 10), round(w * 10)) for x, y, ux, uy, l, w in parts]))
    return out
def first(b):
    c = b['g']['coordinates']
    while isinstance(c[0], list): c = c[0]
    return c
rows, named = [], []; around = {(x + i, y + j) for x, y in town for i in (-2, 0, 2) for j in (-2, 0, 2)}
with Pool() as pool:
    for made in pool.imap(build, (b for b in layer('theme=buildings/type=building', 'id, names.primary as name, height, num_floors, class') if within(around, first(b))), 500):
        for name, x, y, floors, kind, area, parts in made:
            if name: named.append([name.strip().replace('SalaamCity', 'Salaam City'), x, y, floors, kind, len(rows), len(parts), area])
            for p in parts: rows.append([*p, floors, kind, len(parts)])
print(len(rows), 'boxes,', len(named), 'names')

# ---- shops, petrol stations, mosques and so on: what people steer by ---------------------------------------
known = []
for p in layer('theme=places/type=place', 'names.primary as name, basic_category as kind, brand.names.primary as brand, confidence, sources[1].dataset as source'):
    if p['name'] and p['confidence'] > 0.5 and p['kind'] and within(town, p['g']['coordinates']): known.append([p['name'].strip(), p['kind'], p['brand'] or '', round(p['confidence'] * 100), *degrees(*metres(p['g']['coordinates']))])
print(len(known), 'places')

# ---- coast, trees, bus stations ------------------------------------------------------------------------
def rings(g): return [g['coordinates']] if g['type'] == 'Polygon' else g['coordinates'] if g['type'] == 'MultiPolygon' else []
sea = unary_union([Polygon([metres(c) for c in p[0]], [[metres(c) for c in h] for h in p[1:]]).buffer(0) for w in layer('theme=base/type=water', 'names.primary as name, subtype, class') if w['subtype'] == 'ocean' for p in rings(w['g'])])
sea = sea.intersection(box(*metres((WEST, SOUTH)), *metres((EAST + .02, NORTH + .015)))); parts = list(sea.geoms) if hasattr(sea, 'geoms') else [sea]; parts.sort(key=lambda p: -p.area); print('sea', [round(p.area) for p in parts[:5]])
# rivers and streams near the races, for the water under the bridges
near_ways = unary_union([g.buffer(330) for g in ways.geoms]); rivers = []
for w in layer('theme=base/type=water', 'names.primary as name, subtype, class'):
    if w['class'] not in ('river', 'stream') or w['g']['type'] != 'LineString': continue
    line = LineString([metres(c) for c in w['g']['coordinates']]).intersection(near_ways)
    for part in getattr(line, 'geoms', [line]):
        if part.geom_type == 'LineString' and part.length > 20: rivers.append([w['name'] or '', int(w['class'] == 'river'), [v for c in part.simplify(1.5).coords for v in degrees(*c)]])
rivers.sort(key=lambda r: (r[0], r[2])); print(len(rivers), 'pieces of river')
sea = [[list(degrees(*c)) for c in parts[0].simplify(3).exterior.coords[:-1]]]
trees = [degrees(*metres(t['g']['coordinates'])) for t in layer('theme=base/type=land', 'subtype, class, names.primary as name') if t['class'] == 'tree' and t['g']['type'] == 'Point']
trees = [list(t) for t in trees if within(town, (t[0] / 1e6, t[1] / 1e6))]
stops = [[s['name'], *degrees(*metres(s['g']['coordinates']))] for s in layer('theme=base/type=infrastructure', 'names.primary as name, subtype, class') if s['class'] in ('bus_stop', 'bus_station') and s['g']['type'] == 'Point' and s['name'] and within(town, s['g']['coordinates'])]
# traffic lights as the open map has them today, also the ones where only people cross: Overture does not say which crossings have lights, so ask OpenStreetMap itself
file = os.path.join(work, 'lights.json')
if not os.path.exists(file):
    area = f'({SOUTH},{WEST},{NORTH},{EAST})'
    q = urllib.request.Request('https://maps.mail.ru/osm/tools/overpass/api/interpreter', urllib.parse.urlencode({'data': f'[out:json][timeout:90];(node[highway=traffic_signals]{area};node[crossing=traffic_signals]{area};);out;'}).encode(), {'User-Agent': 'game-map-tool/1.0'})
    with urllib.request.urlopen(q, timeout=120) as a: found = json.load(a)
    if not found['elements']: raise SystemExit('the open map sent no traffic lights: try again later')
    json.dump(found, open(file, 'w'))
lights = [list(degrees(*metres((e['lon'], e['lat'])))) for e in sorted(json.load(open(file))['elements'], key=lambda e: e['id']) if within(town, (e['lon'], e['lat']))]
stations = []
for s in layer('theme=base/type=infrastructure', 'names.primary as name, subtype, class'):
    if s['class'] not in ('platform', 'bus_stop', 'bus_station') or s['g']['type'] != 'Polygon': continue
    p = Polygon([metres(c) for c in s['g']['coordinates'][0]]); q = boxes(p)
    if q and 15 < q[0][4] * 2 < 190 and q[0][5] * 2 < 14: stations.append([s['name'] or '', *degrees(q[0][0], q[0][1]), round(q[0][2] * 1000), round(q[0][3] * 1000), round(q[0][4] * 10), round(q[0][5] * 10)])
print(len(trees), 'trees', len(lights), 'traffic lights', len(stations), 'long platforms', [s[0] for s in stations])
with open(os.path.join(data, 'dar-town.json'), 'w') as f:
    f.write('{"source":"Overture Maps, OpenStreetMap contributors and others, ODbL; places: Overture Maps, CDLA Permissive 2.0; heights: Google Open Buildings 2.5D Temporal, CC BY 4.0",\n' + ',\n'.join(f'"{k}":[\n' + ',\n'.join(json.dumps(r, ensure_ascii=False, separators=(',', ':')) for r in v) + ']' for k, v in (('buildings', rows), ('named', named), ('sea', sea), ('trees', trees), ('stations', stations), ('stops', stops), ('places', known), ('rivers', rivers), ('lights', lights))) + '}\n')
