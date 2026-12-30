#!/usr/bin/env python3
"""Writes how wide the streets really are into data/dar-roads.geojson ("width", in metres), from OpenStreetMap.
fetch.py runs it at the end; it can also be run alone, to refresh only the widths:  python3 tools/data/widths.py

The widths were measured or estimated by mappers in Dar. What build-map.mjs makes of them, and which it does not believe, is written there.
"""
import collections, http.client, json, os, re, time, urllib.parse, urllib.request
SERVER = 'https://maps.mail.ru/osm/tools/overpass/api/interpreter'
file = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../data/dar-roads.geojson')
features = json.load(open(file))['features']
points = [c for f in features for c in f['geometry']['coordinates']]
box = ','.join(f'{v:.4f}' for v in (min(p[1] for p in points), min(p[0] for p in points), max(p[1] for p in points), max(p[0] for p in points)))
query = f'[out:json][timeout:150];way["highway"~"^(trunk|primary|secondary|tertiary|residential|unclassified)(_link)?$"]["width"]({box});out tags geom;'
for turn in range(5):
    try: ways = json.load(urllib.request.urlopen(urllib.request.Request(SERVER, urllib.parse.urlencode({'data': query}).encode(), {'User-Agent': 'game-map-tool/1.0'}), timeout=170))['elements']; break
    except (OSError, ValueError, http.client.HTTPException):
        if turn == 4: raise
        time.sleep(4 * 2 ** turn)
at = collections.defaultdict(set); wide = {}
for w in ways:
    m = re.fullmatch(r'\s*(\d+(?:\.\d+)?)\s*(m|metres|meters)?\s*', w['tags']['width'])
    if not m: continue
    wide[w['id']] = float(m[1])
    for g in w['geometry']: at[round(g['lon'], 5), round(g['lat'], 5)].add(w['id'])
found = 0
for f in features:
    c = f['geometry']['coordinates']; f['properties'].pop('width', None)
    on = collections.Counter(i for x, y in c for i in at.get((round(x, 5), round(y, 5)), ()))   # the same street has the same corners
    if not on: continue
    i, n = min(on.items(), key=lambda q: (-q[1], q[0]))
    if n >= max(2, .6 * len(c)): f['properties']['width'] = wide[i]; found += 1
with open(file, 'w') as f: f.write('{"type":"FeatureCollection","features":[\n' + ',\n'.join(json.dumps(x, ensure_ascii=False, separators=(',', ':')) for x in features) + '\n]}\n')
print(found, 'of', len(features), 'streets with a width')
