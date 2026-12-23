// Turns the real town (the files in data/) into the game map (unity/Assets/Resources/map.json).
// Run: npm run map
//
// Real: roads, lane counts, bus lanes and stations, buildings with their floors, coastline, trees, names (see tools/data/fetch.py).
// Made up: potholes, police, stalls, boats.
// SCALE squeezes distances evenly: every corner keeps its true angle and order, but a
// 13 km drive becomes 6.5 km so that a race lasts minutes.
import { readFileSync, writeFileSync } from 'node:fs';

const SCALE = 0.5, LON0 = 39.28, LAT0 = -6.86;
const KX = Math.cos(LAT0 * Math.PI / 180) * 111320 * SCALE, KY = 110574 * SCALE;
const P = ([lon, lat]) => [(lon - LON0) * KX, -(lat - LAT0) * KY];
const file = n => new URL(`../${n}`, import.meta.url), read = n => JSON.parse(readFileSync(file(n), 'utf8'));
const out = file('unity/Assets/Resources/map.json');

let seed = 20261222;
const rnd = () => { seed = (seed + 0x6D2B79F5) | 0; let t = Math.imul(seed ^ (seed >>> 15), 1 | seed); t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t; return ((t ^ (t >>> 14)) >>> 0) / 4294967296; };
const R = (a, b) => a + rnd() * (b - a);
const dist = (a, b) => Math.hypot(a[0] - b[0], a[1] - b[1]);

// Half the width of a road in game metres. Distances are halved but vehicles are not, so lanes stay full width.
const HALF = { residential: 3.6, unclassified: 3.8, trunk_link: 3.4, primary_link: 3.4, secondary_link: 3.4, tertiary_link: 3.4, busway: 1.75 };
const LANE = 3.8, EDGE = 0.4;
const RANK = ['unclassified', 'residential', 'tertiary_link', 'secondary_link', 'primary_link', 'trunk_link', 'tertiary', 'secondary', 'primary', 'trunk', 'busway'];
const road = f => {
  const c = f.properties.highway, one = f.properties.one, small = HALF[c] && c !== 'busway', known = !small && f.properties.lanes;
  // where nobody has counted: two lanes each way on divided roads, one each way on the others
  const ln = c === 'busway' ? (one ? 1 : 2) : c.endsWith('_link') ? 1 : known ? (one ? known : Math.max(2, known - known % 2)) : 2;
  return { n: f.properties.name, c, one, ln, hw: c === 'busway' ? HALF.busway * (one ? 1 : 2) : HALF[c] || (ln * LANE) / 2 + EDGE, p: f.geometry.coordinates.map(P) };
};
const town = read('data/dar-town.json'), T = v => P([v[0] / 1e6, v[1] / 1e6]), turned = (ux, uy) => { const l = Math.hypot(ux, uy); return [ux / l, -uy / l]; };
let ways = read('data/dar-roads.geojson').features.map(road);
let buses = read('data/dar-busways.geojson').features.map(road);

const segDist = (p, a, b) => {
  const dx = b[0] - a[0], dy = b[1] - a[1], l = dx * dx + dy * dy;
  const t = l ? Math.max(0, Math.min(1, ((p[0] - a[0]) * dx + (p[1] - a[1]) * dy) / l)) : 0;
  return Math.hypot(p[0] - a[0] - t * dx, p[1] - a[1] - t * dy);
};
const lineDist = (p, l) => { let m = 1e9; for (let i = 1; i < l.length; i++) m = Math.min(m, segDist(p, l[i - 1], l[i])); return m; };
const resample = (l, step) => {
  const o = [l[0]]; let need = step;
  for (let i = 1; i < l.length; i++) {
    let a = l[i - 1], d = dist(a, l[i]);
    while (d >= need) { a = [a[0] + (l[i][0] - a[0]) * need / d, a[1] + (l[i][1] - a[1]) * need / d]; o.push(a); d = dist(a, l[i]); need = step; }
    need -= d;
  }
  o.push(l.at(-1)); return o;
};
const offset = (l, k) => l.map((p, i) => {
  const a = l[Math.max(0, i - 1)], b = l[Math.min(l.length - 1, i + 1)], d = dist(a, b) || 1;
  return [p[0] - (b[1] - a[1]) / d * k, p[1] + (b[0] - a[0]) / d * k];
});

// ---- routes -------------------------------------------------------------------------------
const key = p => Math.round(p[0] * 2) + ',' + Math.round(p[1] * 2);
// For every race: search for the quickest road by driving time, then search again with the roads already
// found made slower, until there are three clearly different ways. The game suggests the MIDDLE one,
// so there is always a faster way for players who know the town. To add a race, add a line here.
const JOIN = [39.27668, -6.86385], END = [39.2703, -6.9150];        // south of here Kilwa Road is the only sensible road
const races = [
  { id: 'mbagala', from: 'Posta', to: 'Mbagala', a: [39.29175, -6.81775], b: JOIN, end: END },
  { id: 'kariakoo', from: 'Posta', to: 'Kariakoo', a: [39.29175, -6.81775], b: [39.2752, -6.8160] },
  { id: 'nyumbani', from: 'Kariakoo', to: 'Mbagala', a: [39.2752, -6.8160], b: JOIN, end: END },
];
const PACE = { trunk: 32, primary: 31, secondary: 27, tertiary: 26, residential: 19, unclassified: 20 }; // m/s a good driver averages
const net = new Map();
for (const w of ways) for (let i = 1; i < w.p.length; i++) {
  const a = w.p[i - 1], b = w.p[i], ka = key(a), kb = key(b), t = dist(a, b) / (PACE[w.c] || 20), mid = [(a[0] + b[0]) / 2, (a[1] + b[1]) / 2]; if (ka === kb) continue;
  for (const [k, p] of [[ka, a], [kb, b]]) if (!net.has(k)) net.set(k, { p, e: [], back: [] });
  net.get(ka).e.push({ to: kb, t, w, mid }); net.get(kb).back.push([ka, t]);
  if (!w.one) { net.get(kb).e.push({ to: ka, t, w, mid }); net.get(ka).back.push([kb, t]); }
}
// streets that lead nowhere are no use as a start or an end
const main = new Set(); { const go = (from, next) => { const seen = new Set([from]), q = [from]; while (q.length) for (const k of next(q.pop())) if (!seen.has(k)) { seen.add(k); q.push(k); } return seen; }, from = nearNode(P([39.2879, -6.8197]), () => true), f = go(from, k => net.get(k).e.map(e => e.to)), b = go(from, k => net.get(k).back.map(e => e[0])); for (const k of f) if (b.has(k)) main.add(k); console.log('crossings', net.size, 'connected', main.size); }
function nearNode(p, ok = k => main.has(k)) { let m = 1e9, k; for (const [q, v] of net) if (ok(q)) { const d = dist(p, v.p); if (d < m) m = d, k = q; } return k; }
class Heap { a = []; push(k, v) { const a = this.a; let i = a.push([v, k]) - 1; while (i) { const p = (i - 1) >> 1; if (a[p][0] <= a[i][0]) break; [a[p], a[i]] = [a[i], a[p]]; i = p; } } pop() { const a = this.a, r = a[0], l = a.pop(); if (a.length) { a[0] = l; for (let i = 0; ;) { let c = 2 * i + 1; if (c >= a.length) break; if (c + 1 < a.length && a[c + 1][0] < a[c][0]) c++; if (a[i][0] <= a[c][0]) break; [a[c], a[i]] = [a[i], a[c]]; i = c; } } return r; } }
const turn = (a, b, c) => { const ux = b[0] - a[0], uy = b[1] - a[1], vx = c[0] - b[0], vy = c[1] - b[1], d = (ux * vx + uy * vy) / (Math.hypot(ux, uy) * Math.hypot(vx, vy) || 1); return d > 0.75 ? 0 : d > -0.3 ? 2 : 9; };
// Kilwa Road has two sides: join and leave it on the one that goes south
const SOUTH = k => main.has(k) && net.get(k).e.some(e => e.w.one && net.get(e.to).p[1] - net.get(k).p[1] > 0.7 * dist(net.get(e.to).p, net.get(k).p)) && net.get(k).back.some(([q]) => net.get(k).p[1] - net.get(q).p[1] > 0.7 * dist(net.get(q).p, net.get(k).p));
const spot = c => nearNode(P(c), c === JOIN || c === END ? SOUTH : undefined);
function search(A, B, slow) {
  const s = spot(A), t = spot(B), D = new Map([[s, 0]]), real = new Map([[s, 0]]), prev = new Map(), open = new Heap(), done = new Set(); open.push(s, 0);
  while (open.a.length) {
    const [m, u] = open.pop(); if (done.has(u)) continue; if (u === t) break; done.add(u); const from = prev.get(u);
    for (const e of net.get(u).e) {
      const bend = from ? turn(net.get(from.k).p, net.get(u).p, net.get(e.to).p) : 0, c = m + e.t * slow(e.mid) + bend; if (c < (D.get(e.to) ?? 1e9)) { D.set(e.to, c); real.set(e.to, real.get(u) + e.t + bend); prev.set(e.to, { k: u, e }); open.push(e.to, c); }
    }
  }
  const p = [], used = []; for (let k = t; k; k = prev.get(k)?.k) { p.unshift(net.get(k).p); if (prev.get(k)) used.unshift(prev.get(k).e); } return { p, used, time: real.get(t) };
}
const routes = [];
for (const r of races) {
  const found = [], pace = new Map(), cellOf = p => Math.round(p[0] / 12) + ',' + Math.round(p[1] / 12), slow = mid => pace.get(cellOf(mid)) || 1;
  const share = (x, y) => { const near = new Set(resample(y.p, 6).flatMap(p => [-1, 0, 1].flatMap(i => [-1, 0, 1].map(j => cellOf([p[0] + i * 12, p[1] + j * 12]))))), f = resample(x.p, 6); return f.filter(p => near.has(cellOf(p))).length / f.length; };
  for (let n = 0; n < 40 && found.length < 3; n++) {
    const c = search(r.a, r.b, slow);
    if (found.every(f => share(c, f) < 0.62) && (!found.length || c.time < found[0].time * 1.75)) found.push(c);
    const hot = new Set(resample(c.p, 6).slice(8, -8).flatMap(p => [-1, 0, 1].flatMap(i => [-1, 0, 1].map(j => cellOf([p[0] + i * 12, p[1] + j * 12]))))); for (const k of hot) pace.set(k, Math.min(4, (pace.get(k) || 1) * 1.18));
  }
  found.sort((x, y) => x.time - y.time);
  const along = f => { const m = new Map(); for (const e of f.used) if (e.w.n) { const n = e.w.n.replace(/ (Road|Street|Drive|Avenue)$/, ''); m.set(n, (m.get(n) || 0) + e.t); } return [...m].sort((x, y) => y[1] - x[1]); };
  for (const f of found) {
    const other = found.filter(g => g !== f).flatMap(g => along(g).slice(0, 4).map(x => x[0])), mine = along(f), special = mine.filter(x => !other.includes(x[0])), name = (special.length ? special : mine).slice(0, 2).map(x => x[0]).join(' and ');
    let p = f.p, time = f.time; if (r.end) { const t = search(r.b, r.end, () => 1); p = [...p, ...t.p.slice(1)]; time += t.time; }
    routes.push({ race: r, name, time, p });
  }
  console.log(r.id, found.length, 'ways');
}

// ---- keep only streets near a route, then join them into long strips ------------------------
const spine = routes.flatMap(r => resample(r.p, 25)), SIDE = 110, FAR = 320;
const spineCells = new Map(); for (const q of spine) { const k = Math.floor(q[0] / FAR) + ',' + Math.floor(q[1] / FAR); (spineCells.get(k) || spineCells.set(k, []).get(k)).push(q); }
const fromSpine = p => { let m = 1e9; const x = Math.floor(p[0] / FAR), y = Math.floor(p[1] / FAR); for (let i = -1; i < 2; i++) for (let j = -1; j < 2; j++) for (const q of spineCells.get(x + i + ',' + (y + j)) || []) m = Math.min(m, dist(p, q)); return m; };
const minor = c => c === 'residential' || c === 'unclassified';
ways = ways.filter(w => w.p.some(p => fromSpine(p) < (minor(w.c) ? SIDE : FAR)));
buses = buses.filter(w => w.p.some(p => fromSpine(p) < FAR));
const near = (a, b) => dist(a, b) < 0.6;
function join(list) {
  const strips = [], used = new Set(), ends = new Map(), kk = p => Math.round(p[0]) + ',' + Math.round(p[1]);
  for (const w of list) for (const p of [w.p[0], w.p.at(-1)]) (ends.get(kk(p)) || ends.set(kk(p), []).get(kk(p))).push(w);
  const at = p => { const o = []; for (let i = -1; i < 2; i++) for (let j = -1; j < 2; j++) o.push(...(ends.get(Math.round(p[0]) + i + ',' + (Math.round(p[1]) + j)) || [])); return o; };
  const straight = (a, b, c) => { const l = dist(a, b) * dist(b, c); return !l || ((b[0] - a[0]) * (c[0] - b[0]) + (b[1] - a[1]) * (c[1] - b[1])) / l > 0.2; };
  for (const w of list) {
    if (used.has(w)) continue; used.add(w); let p = [...w.p];
    for (let go = true; go && p.length < 900;) {
      go = false;
      for (const v of [...at(p.at(-1)), ...at(p[0])]) {
        if (used.has(v) || v.c !== w.c || v.n !== w.n || v.hw !== w.hw || v.one !== w.one) continue; const r = [...v.p].reverse();
        if (near(p.at(-1), v.p[0]) && straight(p.at(-2), p.at(-1), v.p[1])) p.push(...v.p.slice(1));
        else if (near(v.p.at(-1), p[0]) && straight(v.p.at(-2), p[0], p[1])) p.unshift(...v.p.slice(0, -1));
        else if (!w.one && near(p.at(-1), r[0]) && straight(p.at(-2), p.at(-1), r[1])) p.push(...r.slice(1));
        else if (!w.one && near(p[0], r.at(-1)) && straight(r.at(-2), p[0], p[1])) p.unshift(...r.slice(0, -1));
        else continue;
        used.add(v); go = true; break;
      }
    }
    strips.push({ n: w.n, c: w.c, hw: w.hw, ln: w.ln, one: w.one, p });
  }
  return strips;
}
const rdp = (l, e) => {
  if (l.length < 3) return l; let m = 0, k = 0;
  for (let i = 1; i < l.length - 1; i++) { const d = segDist(l[i], l[0], l.at(-1)); if (d > m) m = d, k = i; }
  return m > e ? [...rdp(l.slice(0, k + 1), e).slice(0, -1), ...rdp(l.slice(k), e)] : [l[0], l.at(-1)];
};
const nearestOn = (p, l) => { let m = 1e9, o; for (let i = 1; i < l.length; i++) { const d = segDist(p, l[i - 1], l[i]); if (d < m) { m = d; const a = l[i - 1], b = l[i], L = dist(a, b) || 1; o = [(b[0] - a[0]) / L, (b[1] - a[1]) / L, a, b]; } } return [m, o]; };
const along = (l, i) => { const a = l[Math.max(0, i - 1)], b = l[Math.min(l.length - 1, i + 1)], L = dist(a, b) || 1; return [(b[0] - a[0]) / L, (b[1] - a[1]) / L]; };

// Kilwa Road's bus lanes are too new for the source: they run down its middle, so draw them half way between its two sides.
{
  const sides = join(ways).filter(s => s.one && s.c === 'trunk'), old = buses.map(b => b.p), made = [];
  for (const s of sides) if (/^(Kilwa Road|Gerezani Street)$/.test(s.n)) {
    let run = []; const flush = () => { if (run.length > 6) made.push({ n: '', c: 'busway', one: 1, ln: 1, hw: HALF.busway, p: run }); run = []; }, f = resample(s.p, 6);
    f.forEach((p, i) => {
      const t = along(f, i); let best = 22, q; for (const o of sides) if (o !== s) { const [d, v] = nearestOn(p, o.p); if (d < best && v[0] * t[0] + v[1] * t[1] < -0.8 && (v[2][0] - p[0]) * -t[1] + (v[2][1] - p[1]) * t[0] > 0) best = d, q = v; }
      if (q && old.every(l => lineDist(p, l) > 12)) run.push([p[0] - t[1] * (best / 2 - 0.4), p[1] + t[0] * (best / 2 - 0.4)]); else flush();   // the middle is on the right: people drive on the left
    }); flush();
  }
  buses.push(...made); console.log('bus lanes added', Math.round(made.reduce((s, b) => s + b.p.length * 6, 0)), 'm');
}
const strips = join([...ways, ...buses]);

// Squeezed to half size, roads that run side by side overlap. Push them apart until the two directions, the bus
// lanes and the bus stations between them each have their own space.
const stations = town.stations.map(s => { const [ux, uy] = turned(s[3], s[4]), [x, y] = T([s[1], s[2]]); return { n: s[0], x, y, ux, uy, w: Math.max(9, s[5] / 10 * SCALE), d: 1.5 }; })
  .filter(s => fromSpine([s.x, s.y]) < FAR && strips.some(b => b.c === 'busway' && lineDist([s.x, s.y], b.p) < 7));
{
  const G = 24, grid = new Map(), cellOf = p => Math.floor(p[0] / G) + ',' + Math.floor(p[1] / G), big = strips.filter(s => s.p.length > 1);
  for (const s of big) {
    s.f = resample(s.p, 7); s.o = s.f; s.dir = s.f.map((_, i) => { let x = 0, y = 0; for (let k = -1; k <= 1; k++) if (s.f[i + k]) { const t = along(s.f, i + k); x += t[0]; y += t[1]; } const l = Math.hypot(x, y) || 1; return [x / l, y / l]; }); s.m = s.f.map(() => 0);
    s.ends = [s.p[0], s.p.at(-1)].filter(p => strips.some(o => o !== s && lineDist(p, o.p) < 0.8));
  }
  for (let turnNo = 0; turnNo < 90; turnNo++) {
    grid.clear(); for (const s of big) s.f.forEach((p, i) => { const k = cellOf(p), c = grid.get(k) || grid.set(k, new Map()).get(k); (c.get(s) || c.set(s, []).get(s)).push(i); });
    let worst = 0; const moves = big.map(s => s.f.map((p, i) => {
      if (s.c.endsWith('_link')) return 0; const t = s.dir[i], seen = new Map(), x = Math.floor(p[0] / G), y = Math.floor(p[1] / G); let mv = 0;
      for (let a = -1; a < 2; a++) for (let b = -1; b < 2; b++) for (const [o, l] of grid.get(x + a + ',' + (y + b)) || []) if (o !== s && !o.c.endsWith('_link') && !(minor(s.c) && minor(o.c))) seen.set(o, [...(seen.get(o) || []), ...l]);
      for (const [o, l] of seen) {
        let k = l[0]; for (const j of l) if (dist(o.f[j], p) < dist(o.f[k], p)) k = j; const u = o.dir[k], dot = u[0] * t[0] + u[1] * t[1]; if (Math.abs(dot) < 0.85 || k === 0 || k === o.f.length - 1) continue;
        // which side the other road is on comes from the real map, so roads never change places. Positive: on our right.
        const bus = s.c === 'busway' && o.c === 'busway', apart = (a, b) => -(b[0] - a[0]) * t[1] + (b[1] - a[1]) * t[0], was = apart(s.o[i], o.o[k]), side = was >= 0 ? 1 : -1, d = apart(p, o.f[k]) * side; if (Math.abs(was) < 0.15) continue;
        let need = s.hw + o.hw + (bus ? 0.2 : s.c === 'busway' || o.c === 'busway' ? 0.4 : s.one && o.one && dot < 0 ? 1.4 : 0.8);
        if (bus && dot < 0 && stations.some(z => Math.abs((p[0] - z.x) * z.ux + (p[1] - z.y) * z.uy) < z.w + 10 && dist(p, [z.x, z.y]) < z.w + 24)) need = Math.max(need, 2 * HALF.busway + 3.4);
        for (const e of [...s.ends, ...o.ends]) need *= Math.min(1, dist(s.o[i], e) / 26 + 0.05); if (d < need) mv -= side * (need - d) * 0.3;
      }
      worst = Math.max(worst, Math.abs(mv)); return Math.max(-1, Math.min(1, mv));
    }));
    big.forEach((s, j) => {
      const m = s.m.map((v, i) => Math.max(-13, Math.min(13, v + moves[j][i]))); s.m = m.map((_, i) => { let q = 0, n = 0; for (let k = -3; k <= 3; k++) if (m[i + k] !== undefined) { const w = 4 - Math.abs(k); q += m[i + k] * w; n += w; } return q / n; });
      s.f = s.o.map((p, i) => [p[0] - s.dir[i][1] * s.m[i], p[1] + s.dir[i][0] * s.m[i]]);
    });
    if (turnNo === 89) console.log('widest squeeze left', worst.toFixed(2), 'm a step');
  }
  for (const s of big) { s.p = s.f; for (const k of ['f', 'o', 'dir', 'm', 'ends']) delete s[k]; }
  // a station stands exactly between its two bus lanes
  for (const z of stations) {
    const side = [1, -1].map(e => { let m = 12, r; for (const b of strips) if (b.c === 'busway') { const [d, v] = nearestOn([z.x, z.y], b.p); if (d < m && (v[0] * z.ux + v[1] * z.uy) * e > 0.8) { m = d; r = v; } } if (!r) return null; const u = (z.x - r[2][0]) * r[0] + (z.y - r[2][1]) * r[1]; return [r[2][0] + r[0] * u, r[2][1] + r[1] * u, r[0] * e, r[1] * e]; });
    z.gap = side[0] && side[1] ? dist(side[0], side[1]) : 0; if (!z.gap) continue; z.x = (side[0][0] + side[1][0]) / 2; z.y = (side[0][1] + side[1][1]) / 2; const l = Math.hypot(side[0][2] + side[1][2], side[0][3] + side[1][3]); z.ux = (side[0][2] + side[1][2]) / l; z.uy = (side[0][3] + side[1][3]) / l; z.d = Math.min(1.7, z.gap / 2 - HALF.busway - 0.05);
  }
  console.log('stations', stations.map(z => (z.n || '?') + ' ' + z.gap.toFixed(1)).join(', '));
}
{
  // the suggested route should follow the correct (left) side, not the bus lane in the middle
  for (const r of routes) {
    const f = resample(r.p, 6), snap = f.map((p, i) => {
      const a = f[Math.max(0, i - 2)], b = f[Math.min(f.length - 1, i + 2)], L = dist(a, b) || 1, t = [(b[0] - a[0]) / L, (b[1] - a[1]) / L]; let best = 24, q = p;
      for (const s of strips) if (s.c !== 'service' && s.c !== 'busway') { const [d, v] = nearestOn(p, s.p), dot = v[0] * t[0] + v[1] * t[1]; if ((s.one ? dot : Math.abs(dot)) > 0.75 && d + (s.c.endsWith('link') ? 8 : 0) < best) { best = d; const L2 = dist(v[2], v[3]) || 1, u = Math.max(0, Math.min(L2, (p[0] - v[2][0]) * v[0] + (p[1] - v[2][1]) * v[1])); q = [v[2][0] + v[0] * u, v[2][1] + v[1] * u]; } }
      return q;
    });
    r.p = snap.map((_, i) => { let x = 0, y = 0, n = 0; for (let k = -2; k <= 2; k++) if (snap[i + k]) x += snap[i + k][0], y += snap[i + k][1], n++; return [x / n, y / n]; });
  }
}
for (const s of strips) s.p = rdp(s.p, 0.25);
for (const s of strips) if (s.p.length < 2) throw 'short strip';
strips.sort((a, b) => RANK.indexOf(a.c) - RANK.indexOf(b.c));

// ---- round islands with a monument on them are too small once halved: open them up ----------------
const MONUMENTS = [['landmark_askari', [39.28956, -6.81663]], ['landmark_clocktower', [39.28325, -6.82148]]].map(([n, p]) => {
  let q = P(p), c = null; for (const s of strips) if (s.c !== 'busway') for (let i = 0; i < s.p.length; i++) for (let j = i + 3; j < Math.min(s.p.length, i + 40); j++) if (dist(s.p[i], s.p[j]) < 1 && dist(s.p[i], q) < 40) { const l = s.p.slice(i, j), m = [l.reduce((a, v) => a + v[0], 0) / l.length, l.reduce((a, v) => a + v[1], 0) / l.length]; if (!c || dist(m, q) < dist(c, q)) c = m; }
  if (c) q = c; else console.log('no island at', n); return { n, p: q };
});
for (const { p: c } of MONUMENTS) for (const s of strips) if (s.p.some(p => dist(p, c) < 16) || lineDist(c, s.p) < 9) {
  s.p = s.p.flatMap((p, i) => i && Math.min(dist(p, c), dist(s.p[i - 1], c)) < 24 ? resample([s.p[i - 1], p], 1.5).slice(1) : [p]).map(p => { const d = dist(p, c), r = 9; return d < r && d > 0.01 ? [c[0] + (p[0] - c[0]) / d * r, c[1] + (p[1] - c[1]) / d * r] : p; });
  s.p = s.p.filter((p, i) => !i || dist(p, s.p[i - 1]) > 0.05);
}
for (const s of strips) s.p = rdp(s.p, 0.2);
for (const r of routes) for (const { p: c } of MONUMENTS) r.p = r.p.map(p => { const d = dist(p, c); return d < 9 && d > 0.01 ? [c[0] + (p[0] - c[0]) / d * 9, c[1] + (p[1] - c[1]) / d * 9] : p; });

const CELL = 24, segs = new Map(), blds = new Map(), cell = (x, y) => Math.floor(x / CELL) + ',' + Math.floor(y / CELL);
const put = (m, x, y, v) => { const k = cell(x, y); (m.get(k) || m.set(k, new Set()).get(k)).add(v); };
for (const s of strips) for (let i = 1; i < s.p.length; i++) { const g = [s.p[i - 1], s.p[i], s.hw, s]; for (const q of resample([g[0], g[1]], 8)) put(segs, q[0], q[1], g); }
const around = (m, x, y, far = 1) => { const o = new Set(); for (let i = -far; i <= far; i++) for (let j = -far; j <= far; j++) for (const v of m.get(cell(x + i * CELL, y + j * CELL)) || []) o.add(v); return o; };
const road1 = p => { let m = 99, r = null; for (const g of around(segs, p[0], p[1])) { const d = segDist(p, g[0], g[1]) - g[2]; if (d < m) m = d, r = g; } return [m, r]; }, roadGap = p => road1(p)[0];
const inPoly = (p, g) => { let c = false; for (let i = 0, j = g.length - 1; i < g.length; j = i++) if ((g[i][1] > p[1]) !== (g[j][1] > p[1]) && p[0] < (g[j][0] - g[i][0]) * (p[1] - g[i][1]) / (g[j][1] - g[i][1]) + g[i][0]) c = !c; return c; };

// ---- the real coastline, kept off the widened roads ----------------------------------------------------
let shore = resample([...town.sea[0].map(T), T(town.sea[0][0])], 6).slice(0, -1).filter(p => p[0] < 2200 && p[1] < 2600);
for (let k = 0; k < 6; k++) shore = shore.map(p => { const [g, r] = road1(p); if (g > 3.5 || !r) return p; const [, v] = nearestOn(p, [r[0], r[1]]), s = -(p[0] - v[2][0]) * v[1] + (p[1] - v[2][1]) * v[0]; return [p[0] - v[1] * Math.sign(s || 1) * (3.8 - g), p[1] + v[0] * Math.sign(s || 1) * (3.8 - g)]; });
const water = [rdp(shore, 1)]; { let wet = 0; for (const s of strips) for (const p of resample(s.p, 5)) if (inPoly(p, water[0])) wet++; console.log('shore points', water[0].length, 'road points in water', wet); }

// ---- the real buildings ------------------------------------------------------------------------------------
const pts = b => { const o = [], n = Math.max(1, Math.ceil(b.w / 5)), m = Math.max(1, Math.ceil(b.d / 5)); for (let i = -n; i <= n; i++) for (let j = -m; j <= m; j++) if (Math.abs(i) === n || Math.abs(j) === m) o.push([b.x + b.ux * b.w * i / n - b.uy * b.d * j / m, b.y + b.uy * b.w * i / n + b.ux * b.d * j / m]); return o; };
const hit = (a, b, pad = 0.5) => {
  const dx = b.x - a.x, dy = b.y - a.y;
  for (const [ux, uy] of [[a.ux, a.uy], [-a.uy, a.ux], [b.ux, b.uy], [-b.uy, b.ux]]) {
    const r = o => o.w * Math.abs(o.ux * ux + o.uy * uy) + o.d * Math.abs(-o.uy * ux + o.ux * uy);
    if (Math.abs(dx * ux + dy * uy) > r(a) + r(b) + pad) return false;
  }
  return true;
};
const buildings = [], trees = [], named = [];
const cellsOf = b => { const o = []; const r = Math.ceil(b.w / CELL), q = Math.ceil(b.d / CELL); for (let i = -2 * r; i <= 2 * r; i++) for (let j = -2 * q; j <= 2 * q; j++) o.push([b.x + b.ux * b.w * i / 2 / r - b.uy * b.d * j / 2 / q, b.y + b.uy * b.w * i / 2 / r + b.ux * b.d * j / 2 / q]); return o; };
const free = (b, pad, own) => { const near = new Set(cellsOf(b).flatMap(p => [...around(blds, p[0], p[1])])); for (const o of near) if (o.own !== own && hit(b, o, pad)) return false; return true; };
const stand = b => { buildings.push(b); for (const p of cellsOf(b)) put(blds, p[0], p[1], b); };
const NONE = 10, HOUSE = 9, STATION = 8, ARCHES = 7, WAREHOUSE = 5, SHOP = 4;
for (const z of stations) if (z.gap) stand({ x: z.x, y: z.y, ux: z.ux, uy: z.uy, w: z.w, d: z.d, h: 4.2, k: STATION, own: -2 });
for (const m of MONUMENTS) stand({ x: m.p[0], y: m.p[1], ux: 1, uy: 0, w: 2.2, d: 2.2, h: 5, k: NONE, own: -3 });
const raw = town.buildings.map((b, i) => { const [ux, uy] = turned(b[2], b[3]), [x, y] = T(b); return { i, x, y, ux, uy, w: b[4] / 10 * SCALE, d: b[5] / 10 * SCALE, f: b[6], kind: b[7], parts: b[8], own: i }; });
{ let n = 0; for (let i = 0; i < raw.length; i += raw[i].parts) { for (let k = 0; k < raw[i].parts; k++) raw[i + k].own = n; n++; } }

// places people steer by, each with its own model in Models.cs. w and d are half sizes in game metres.
// The Askari points his bayonet at the harbour.
const landmarks = MONUMENTS.map(m => { let t = [0, -1]; if (m.n === 'landmark_askari') { const s = resample(water[0], 5).reduce((a, p) => dist(p, m.p) < dist(a, m.p) ? p : a), l = dist(s, m.p); t = [(s[0] - m.p[0]) / l, (s[1] - m.p[1]) / l]; } return { n: m.n, x: m.p[0], y: m.p[1], tx: t[0], ty: t[1], w: 2.2, d: 2.2 }; });
const LAND = [['landmark_stjoseph', [39.28792, -6.8192], 15, 7.5, 'long'], ['landmark_azania', [39.29120, -6.81760], 13, 7, 'long'], ['landmark_uhuru', [39.27955, -6.81845], 2.6, 2.6], ['landmark_kariakoo', [39.27490, -6.81966], 15, 10], ['landmark_stadium', [39.27385, -6.85365], 66, 54]];
for (const [n, at, w, d, long] of LAND) {
  const c = P(at), old = raw.filter(b => Math.hypot(b.x - c[0], b.y - c[1]) < Math.max(w, d) * 0.9), like = old.filter(b => long).sort((a, b) => b.w * b.d - a.w * a.d)[0];
  let b = { x: like && dist([like.x, like.y], c) < 12 ? like.x : c[0], y: like && dist([like.x, like.y], c) < 12 ? like.y : c[1], ux: like?.ux ?? 1, uy: like?.uy ?? 0, w, d, h: 12, k: NONE, own: -4 };
  if (!like) { const r = road1(c)[1]; if (r) { const l = dist(r[0], r[1]) || 1; b.ux = (r[1][0] - r[0][0]) / l; b.uy = (r[1][1] - r[0][1]) / l; } }
  for (let t = 0; t < 60; t++) { const low = pts(b).map(p => [...road1(p), p]).sort((p, q) => p[0] - q[0])[0]; if (low[0] > 1.6) break; const [, v] = nearestOn(low[2], [low[1][0], low[1][1]]), s = Math.sign(-(b.x - v[2][0]) * v[1] + (b.y - v[2][1]) * v[0]) || 1; b.x -= v[1] * s * 0.8; b.y += v[0] * s * 0.8; }
  // the front looks at the nearest road
  let tx = b.ux, ty = b.uy; if (long) { const e = [1, -1].map(k => roadGap([b.x + b.ux * (w + 3) * k, b.y + b.uy * (w + 3) * k])); if (e[1] < e[0]) { tx = -tx; ty = -ty; } }
  for (const o of old) o.gone = true; for (const o of raw) if (!o.gone && hit(b, o, 0)) o.gone = true; console.log(n, Math.round(b.x), Math.round(b.y), 'gap', Math.min(...pts(b).map(roadGap)).toFixed(1));
  stand(b); landmarks.push({ n, x: b.x, y: b.y, tx, ty, w, d });
}

const posta = P([39.2885, -6.8165]), kkoo = P([39.276, -6.819]), busy = p => dist(p, posta) < 560 || dist(p, kkoo) < 430;
const famous = new Map(town.named.map(n => [n[5], n])), STYLE = [[/Pension Fund|TPA One|RITA|Golden Jubilee|Mkapa Towers|Garden Avenue|Exim Tower|Central Railway Station/i, 3], [/Kilimanjaro|Social Security/i, 3], [/^Old Central Railway/i, ARCHES], [/Karimjee|Museum|Post Office/i, ARCHES]];
const first = new Map(); for (const b of raw) if (!first.has(b.own)) first.set(b.own, b.i);
for (const b of raw) b.gap = roadGap([b.x, b.y]);
const order = raw.filter(b => !b.gone && (b.gap < 26 || b.f >= 8 && fromSpine([b.x, b.y]) < 420)).sort((a, b) => b.f - a.f || a.gap - b.gap); let dropped = 0; const done = new Map();
for (const b of order) {
  const name = famous.get(first.get(b.own)), r = road1([b.x, b.y])[1], major = r && !minor(r[3].c), h = seedOf(b.i), town1 = busy([b.x, b.y]), area = 4 * b.w * b.d;
  const f = b.f || (town1 && b.kind !== 'h' ? 2 + Math.floor(h * 3) : 1); let k;
  if (f >= 11) k = h < 0.45 ? 3 : Math.floor(h * 40) % 3; else if (f > 1) k = Math.floor(h * 40) % 4; else if (b.kind === 'i' || area > 260) k = WAREHOUSE; else if (b.kind === 'm' || b.kind === 'c') k = ARCHES; else if (b.kind === 'b' || b.gap < 12 && (major || town1)) k = SHOP; else k = HOUSE;
  if (name) for (const [re, s] of STYLE) if (re.test(name[0])) k = s;
  b.k = k; b.h = f > 1 ? 3.6 + 3.2 * (f - 1) : k === WAREHOUSE ? 5 + 2 * h : k === ARCHES ? 5 : 2.9 + h * 0.9; if (k === ARCHES && f > 1) b.h = 6.4 * Math.ceil(f / 2);
  // halved outlines look mean next to a full size bus, so each one grows into the free ground around it
  let ok = false; const w0 = b.w, d0 = b.d, x0 = b.x, y0 = b.y;
  for (const grow of b.parts > 1 ? [1, 0.9] : [1.55, 1.35, 1.15, 1, 0.85]) {
    b.w = Math.max(1.6, w0 * grow); b.d = Math.max(1.6, d0 * grow); b.x = x0; b.y = y0;
    for (let t = 0; t < 14 && !ok; t++) {
      let low = 99, v; for (const p of pts(b)) { const [g, q] = road1(p); if (g < low) low = g, v = [q, p]; }
      if (low >= 1.7) { ok = free(b, 0.35, b.own); break; }
      const [, u] = nearestOn(v[1], [v[0][0], v[0][1]]), s = Math.sign(-(b.x - u[2][0]) * u[1] + (b.y - u[2][1]) * u[0]) || 1, m = 1.75 - low; b.x -= u[1] * s * m; b.y += u[0] * s * m; if (Math.hypot(b.x - x0, b.y - y0) > 11) break;
    }
    if (ok) break;
  }
  if (!ok || pts(b).some(p => inPoly(p, water[0]))) { dropped++; continue; }
  stand(b);
  if (name && !done.has(b.own) && b.gap < 24 && k !== HOUSE && name[0].length < 34 && !/toilet|residen|school|house$|guest/i.test(name[0])) {
    done.set(b.own, 1); let best = null; for (const [nx, ny, w, dp] of [[-b.uy, b.ux, b.w, b.d], [b.uy, -b.ux, b.w, b.d], [b.ux, b.uy, b.d, b.w], [-b.ux, -b.uy, b.d, b.w]]) { const g = roadGap([b.x + nx * (dp + 1), b.y + ny * (dp + 1)]); if (!best || g < best.g) best = { g, nx, ny, w, dp }; }
    if (best.g < 14) named.push({ n: name[0], x: b.x + best.nx * (best.dp + 0.25), y: b.y + best.ny * (best.dp + 0.25), tx: -best.nx, ty: -best.ny, z: b.h > 5 ? 3.75 : Math.min(b.h - 0.35, 3.3), w: best.w });
  }
}
// ---- the second and third rows behind: real outlines further back, then made-up houses where the map shows none. Style + BACK means it is
// only looked at: no details, and nobody can drive into it.
const BACK = 20, DEEP = 95; let real = 0, madeUp = 0;
const wideGap = b => { let m = 99; for (const g of around(segs, b.x, b.y, 4)) m = Math.min(m, segDist([b.x, b.y], g[0], g[1]) - g[2]); return m; };
const placeBack = (b, f, h) => {
  if (!free(b, 0.5, -9) || pts(b).some(p => roadGap(p) < 2.2 || inPoly(p, water[0]))) return false;
  b.h = f > 1 ? 3.6 + 3.2 * (f - 1) : 3 + h * 1.1; b.k = BACK + (f > 1 ? Math.floor(h * 40) % 4 : HOUSE); b.own = -9; stand(b); return true;
};
for (const b of raw) if (b.gap >= 26) b.gap = wideGap(b);
for (const b of raw.filter(b => !b.gone && b.k === undefined && b.gap >= 26 && b.gap < DEEP && b.w * b.d > (b.gap < 50 ? 2 : 3)).sort((p, q) => q.w * q.d - p.w * p.d)) {
  const h = seedOf(b.i), f = b.f || (busy([b.x, b.y]) ? 2 + Math.floor(h * 3) : 1), w0 = b.w, d0 = b.d;
  for (const grow of [1.45, 1.1, 0.85]) { b.w = Math.min(16, Math.max(2.2, w0 * grow)); b.d = Math.min(16, Math.max(2.2, d0 * grow)); if (placeBack(b, f, h)) { real++; break; } }
}
for (const s of strips) if (s.c !== 'busway' && s.c !== 'service') for (const side of [-1, 1]) {
  const line = resample(s.p, 3); for (let i = 2, n = 0; i < line.length - 2; i++) for (const back of [21, 33, 46]) {
    const u = along(line, i), h = seedOf(i * 31 + back + side * 7 + Math.round(line[i][0])), g = seedOf(h * 977 + n++), o = side * (s.hw + back + h * 5), q = [line[i][0] - u[1] * o, line[i][1] + u[0] * o];
    if (roadGap(q) < 11 || fromSpine(q) > 260 || [...around(blds, q[0], q[1])].some(e => Math.hypot(e.x - q[0], e.y - q[1]) < 5)) continue;
    if (placeBack({ x: q[0], y: q[1], ux: u[0], uy: u[1], w: 3.6 + g * 3, d: 3 + h * 1.6 }, busy(q) ? 2 + Math.floor(g * 3) : g > 0.86 ? 2 : 1, h)) madeUp++;
  }
}
console.log('row behind: real', real, 'made up', madeUp);
function seedOf(i) { const v = Math.sin(i * 12.9898) * 43758.5453; return v - Math.floor(v); }
{ const c = {}; for (const b of buildings) c[b.k] = (c[b.k] || 0) + 1; console.log('buildings', buildings.length, 'no room for', dropped, c, 'names', named.length); }

// ---- the real trees; which are mangoes and which are palms is a guess. Stalls and boats are made up. ----
const coast = p => lineDist(p, water[0]), okTree = (t, g) => roadGap(t) > g && !inPoly(t, water[0]);
for (const v of town.trees) { const t = T(v), g = roadGap(t); if (g > 60) continue; if (g > 1.8 && !inPoly(t, water[0])) trees.push([...t, R(1.9, 3.7), rnd() < (coast(t) < 60 ? 0.8 : 0.28) ? 1 : 0]); }
for (const s of strips) if (s.c !== 'busway') for (const side of [-1, 1]) { const line = resample(s.p, 2); for (let i = 3; i < line.length - 2; i += Math.floor(R(8, minor(s.c) ? 34 : 18))) { const u = along(line, i), o = side * (s.hw + 3.5), t = [line[i][0] - u[1] * o, line[i][1] + u[0] * o]; if (okTree(t, 1.7) && fromSpine(t) < 60) trees.push([...t, R(1.2, 1.6), rnd() < 0.5 ? 2 : 3]); } }
// the map has few trees, the city has many: shade along the streets and between the houses
for (const s of strips) if (s.c !== 'busway' && s.c !== 'service') for (const side of [-1, 1]) { const line = resample(s.p, 2); for (let i = 4; i < line.length - 3; i += 3) {
  const h = seedOf(i * 17 + side * 5 + Math.round(line[i][1])), g = seedOf(h * 733 + i); if (h > 0.62) continue; const u = along(line, i), o = side * (s.hw + 2.6 + g * g * 34), t = [line[i][0] - u[1] * o, line[i][1] + u[0] * o], r = 1.7 + 1.7 * seedOf(g * 511);
  if (!okTree(t, 2.4) || fromSpine(t) > 90 || trees.some(e => e[3] < 2 && Math.abs(e[0] - t[0]) < 4.5 && Math.abs(e[1] - t[1]) < 4.5) || trees.some(e => e[3] > 1 && dist(e, t) < 3)) continue; trees.push([...t, r, coast(t) < 80 || h < 0.13 ? 1 : 0]); } }
for (let i = 0; i < 600; i++) { const q = [posta[0] + R(-250, 1000), posta[1] + R(-100, 1300)]; if (inPoly(q, water[0]) && coast(q) > 6 && i % 6 === 0) trees.push([...q, 3.2, 4]); }
for (const p of resample(water[0], 11)) { const q = [p[0] + R(-3, 3), p[1] + R(-3, 3)]; if (spine.some(s => dist(p, s) < 140) && okTree(q, 1.8)) trees.push([...q, R(2.4, 3.6), 1]); }
const clear = trees.filter(t => { if (landmarks.some(l => dist([l.x, l.y], t) < Math.max(l.w, l.d) + 7)) return false; // keep the landmarks in view
  for (const b of around(blds, t[0], t[1])) if (hit(b, { x: t[0], y: t[1], ux: 1, uy: 0, w: 1, d: 1 }, 0)) return false; return true; });

// ---- road conditions: pothole stretches, placed by distance along a route -----
const at = (r, km) => { const f = resample(r.p, 2), i = Math.min(f.length - 3, Math.round(km * 1000 * SCALE / 2)); const a = f[i], b = f[i + 2], L = dist(a, b); return { p: a, t: [(b[0] - a[0]) / L, (b[1] - a[1]) / L] }; };
const holes = [];
for (const [ri, from, to] of [[0, 2.8, 3.1], [0, 5.6, 6.0], [0, 8.4, 9.0], [0, 10.6, 11.1], [1, 1.1, 1.4], [1, 5.0, 5.4], [2, 5.4, 6.2], [3, 1.4, 1.65], [4, 2.0, 2.2], [5, 1.3, 1.5]])
  for (let km = from; km < to; km += 0.011) { const { p, t } = at(routes[ri], km), o = R(-4.6, 4.6), h = [p[0] - t[1] * o, p[1] + t[0] * o, R(0.6, 1.25)]; if (holes.every(q => dist(q, h) > 2.6)) holes.push(h); }
// ---- traffic police: each one is a spot on a road and the way its traffic goes. World finds the kerb he stands on. ----
const police = [], post = (p, t, apart) => { if (police.every(q => dist(q, p) > apart)) police.push([p[0], p[1], t[0] * 100, t[1] * 100]); };
for (const r of routes) { const km = r.p.slice(1).reduce((s, p, i) => s + dist(r.p[i], p), 0) / SCALE / 1000; for (const f of [0.14, 0.38, 0.62, 0.86]) { const { p, t } = at(r, km * f); post(p, t, 190); } }
// some one-way streets are watched near the end where wrong-way drivers would come in, the others are not
for (const s of strips) if (s.one && s.c !== 'busway' && !/link|service/.test(s.c)) { const f = resample(s.p, 2); if (f.length < 60) continue; const i = f.length - 22, p = f[i]; if (routes.some(r => lineDist(p, r.p) < 120)) post(p, along(f, i), 240); }
console.log('police', police.length);

// ---- neighbourhood names (approximate centres, please correct) ----------------------------------
const places = [['Posta', 39.2895, -6.8172], ['Kivukoni', 39.2950, -6.8180], ['Stesheni', 39.2852, -6.8225], ['Gerezani', 39.2815, -6.8268], ['Bandari', 39.2845, -6.8309], ['Kurasini', 39.2856, -6.8385], ['Mgulani', 39.2823, -6.8480], ['Sabasaba', 39.2788, -6.8575], ['Mtoni', 39.2755, -6.8685], ['Kwa Aziz Ali', 39.2698, -6.8785], ['Mtongani', 39.2695, -6.8880], ['Mission', 39.2682, -6.8965], ['Zakhem', 39.2696, -6.9050], ['Rangi Tatu', 39.2704, -6.9160], ['Mnazi Mmoja', 39.2812, -6.8195], ['Kisutu', 39.2835, -6.8135], ['Kariakoo', 39.2755, -6.8175], ['Fire', 39.2780, -6.8150]].map(([n, x, y]) => [n, ...P([x, y]).map(v => Math.round(v))]);

// ---- how many seconds of driving are left to each finish, from points along every street -------------
const left = [];
{
  const back = races.map(r => {
    // search outwards from the finish, against the direction of travel
    const t = spot(r.end || r.b), D = new Map([[t, 0]]), open = new Heap(), done = new Set(); open.push(t, 0);
    while (open.a.length) { const [d, u] = open.pop(); if (done.has(u)) continue; done.add(u); for (const [k, c] of net.get(u).back) if (d + c < (D.get(k) ?? 1e9)) { D.set(k, d + c); open.push(k, d + c); } }
    const G = 40, g = new Map(); for (const [k, v] of net) if (D.has(k)) { const q = Math.floor(v.p[0] / G) + ',' + Math.floor(v.p[1] / G); (g.get(q) || g.set(q, []).get(q)).push([v.p, D.get(k)]); }
    return p => { let b = 1e9; const x = Math.floor(p[0] / G), y = Math.floor(p[1] / G); for (let i = -3; i < 4; i++) for (let j = -3; j < 4; j++) for (const [q, d] of g.get(x + i + ',' + (y + j)) || []) { const e = dist(p, q); if (e < 110) b = Math.min(b, d + e / 14 * 1.2); } return b > 1e8 ? -1 : b; };
  });
  const seen = new Set(); for (const s of strips) for (const p of resample(s.p, 40)) { const k = Math.round(p[0] / 25) + ',' + Math.round(p[1] / 25); if (seen.has(k)) continue; seen.add(k); const v = back.map(f => Math.round(f(p))); if (v.every(x => x >= 0)) left.push(Math.round(p[0]), Math.round(p[1]), ...v); }
}

// ---- street signs where two differently named streets meet, on the corner --------------------------
const signs = [];
for (const [i, a] of strips.entries()) if (a.n && a.c !== 'service') for (const b of strips.slice(i + 1)) if (b.n && b.n !== a.n && b.c !== 'service') {
  let hit; for (const p of resample(a.p, 3)) { const d = lineDist(p, b.p); if (d < 2.5 && (!hit || d < hit.d)) hit = { d, p }; } if (!hit) continue;
  for (const [s, o] of [[a, b], [b, a]]) {
    const f = resample(s.p, 3); let k = 0; f.forEach((p, j) => { if (dist(p, hit.p) < dist(f[k], hit.p)) k = j; }); const u = f[Math.max(0, k - 2)], v = f[Math.min(f.length - 1, k + 2)], L = dist(u, v) || 1, t = [(v[0] - u[0]) / L, (v[1] - u[1]) / L];
    spot: for (const e of [1, -1]) for (const c of [1, -1]) { const q = [hit.p[0] + t[0] * e * (o.hw + 7) - t[1] * c * (s.hw + 1.4), hit.p[1] + t[1] * e * (o.hw + 7) + t[0] * c * (s.hw + 1.4)]; if (roadGap(q) > 0.3 && signs.every(z => dist(z.q, q) > 9 && (z.n !== names0(s) || dist(z.q, q) > 45))) { signs.push({ n: names0(s), q, t }); break spot; } }
  }
}
function names0(s) { return s.n; }
const I = v => Math.round(v * 10), flat = l => l.flatMap(p => [I(p[0]), I(p[1])]), len = l => l.slice(1).reduce((s, p, i) => s + dist(l[i], p), 0);
const names = [...new Set(strips.map(s => s.n))];
// Plain arrays of integers in decimetres, so Unity's JsonUtility and the server can both read it.
const map = {
  attribution: 'Map © OpenStreetMap contributors, Overture Maps (ODbL)', names,
  roads: strips.map(s => ({ n: names.indexOf(s.n), c: s.c, hw: I(s.hw), one: s.one, ln: s.ln, p: flat(s.p) })),
  routes: races.map(r => ({ id: r.id, from: r.from, to: r.to, ways: routes.filter(q => q.race === r).map(q => ({ name: q.name, km: Math.round(len(q.p) / SCALE / 100) / 10, secs: Math.round(q.time), p: flat(rdp(q.p, 0.3)) })) })),
  buildings: buildings.flatMap(b => [I(b.x), I(b.y), Math.round(b.ux * 1000), Math.round(b.uy * 1000), I(b.w), I(b.d), I(b.h), b.k]),
  trees: clear.flatMap(t => [I(t[0]), I(t[1]), I(t[2]), t[3]]), water: flat(water[0]),
  holes: holes.flatMap(h => h.map(I)), police: police.flatMap(h => h.map(I)),
  landmarks: landmarks.map(l => ({ n: l.n, x: I(l.x), y: I(l.y), tx: Math.round(l.tx * 1000), ty: Math.round(l.ty * 1000), w: I(l.w), d: I(l.d) })), left,
  stops: stations.filter(z => z.gap).map(z => ({ n: z.n, x: I(z.x), y: I(z.y), tx: Math.round(z.ux * 1000), ty: Math.round(z.uy * 1000), w: I(z.w), d: I(z.d) })),
  named: named.map(z => ({ n: z.n, x: I(z.x), y: I(z.y), tx: Math.round(z.tx * 1000), ty: Math.round(z.ty * 1000), z: I(z.z), w: I(z.w) })), signs: signs.map(z => ({ n: z.n, x: I(z.q[0]), y: I(z.q[1]), tx: Math.round(z.t[0] * 100), ty: Math.round(z.t[1] * 100) })),
  places: places.map(([n, x, y]) => ({ n, x, y })),
};
writeFileSync(out, JSON.stringify(map));
console.log({ strips: strips.length, buildings: buildings.length, trees: clear.length, routes: map.routes.map(r => r.id + ': ' + r.ways.map(w => `${w.name} ${w.km}km ${w.secs}s`).join(', ')) });
if (process.env.MAP_DEBUG) writeFileSync(process.env.MAP_DEBUG, JSON.stringify({ strips, stations, water: water[0], b: buildings.map(b => [b.x, b.y, b.ux, b.uy, b.w, b.d, b.h, b.k]) }));
