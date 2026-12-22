// Turns real road coordinates (data/dar-roads.geojson) into the game map (unity/Assets/Resources/map.json).
// Run: npm run map
//
// Roads are real. Buildings, trees and the shoreline are generated/approximate for now.
// SCALE squeezes distances evenly: every corner keeps its true angle and order, but a
// 13 km drive becomes 6.5 km so that a race lasts minutes.
import { readFileSync, writeFileSync } from 'node:fs';

const SCALE = 0.5, LON0 = 39.28, LAT0 = -6.86;
const KX = Math.cos(LAT0 * Math.PI / 180) * 111320 * SCALE, KY = 110574 * SCALE;
const P = ([lon, lat]) => [(lon - LON0) * KX, -(lat - LAT0) * KY];
const src = new URL('../data/dar-roads.geojson', import.meta.url);
const out = new URL('../unity/Assets/Resources/map.json', import.meta.url);

let seed = 20261222;
const rnd = () => { seed = (seed + 0x6D2B79F5) | 0; let t = Math.imul(seed ^ (seed >>> 15), 1 | seed); t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t; return ((t ^ (t >>> 14)) >>> 0) / 4294967296; };
const R = (a, b) => a + rnd() * (b - a);
const dist = (a, b) => Math.hypot(a[0] - b[0], a[1] - b[1]);

// half width in game metres, and whether OSM draws it as one line per direction
const CLASS = {
  trunk: [5, 1], primary: [5, 1], secondary: [5.5, 0], tertiary: [5.5, 0], trunk_link: [4, 1], primary_link: [4, 1],
  secondary_link: [4, 1], residential: [4.2, 0], unclassified: [4.2, 0], construction: [4.2, 0], service: [3.4, 0], busway: [2.4, 1],
};
const RANK = ['service', 'construction', 'unclassified', 'residential', 'secondary_link', 'primary_link', 'trunk_link', 'tertiary', 'secondary', 'primary', 'trunk', 'busway'];

const feats = JSON.parse(readFileSync(src, 'utf8')).features;
const corridor = feats.find(f => f.properties.highway === 'corridor').geometry.coordinates.map(P);
let ways = feats.filter(f => CLASS[f.properties.highway]).map(f => ({ n: f.properties.name, c: f.properties.highway, p: f.geometry.coordinates.map(P) }));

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

// The source has no carriageways for part of Kilwa Road, only its centre line: rebuild both sides there.
{
  const main = ways.filter(w => w.c !== 'busway' && w.c !== 'service');
  const fine = resample(corridor, 6); let run = [];
  const flush = () => {
    if (run.length > 8) {
      ways.push({ n: 'Kilwa Road', c: 'trunk', p: offset(run, -3.6) });
      ways.push({ n: 'Kilwa Road', c: 'trunk', p: offset(run, 3.6).reverse() });
      console.log('filled gap', Math.round(run.length * 6), 'm');
    }
    run = [];
  };
  fine.forEach((p, i) => {
    if (main.some(w => lineDist(p, w.p) < 14)) flush();
    else { if (!run.length) run.push(...fine.slice(Math.max(0, i - 3), i)); run.push(p); }
  });
  flush();
}

// Roundabouts are missing from the source, which leaves streets ending a few metres apart: join those ends.
{
  const deg = new Map(), kk = p => Math.round(p[0] * 2) + ',' + Math.round(p[1] * 2);
  for (const w of ways) w.p.forEach((p, i) => deg.set(kk(p), (deg.get(kk(p)) || 0) + (i && i < w.p.length - 1 ? 2 : 1)));
  const ends = ways.filter(w => w.c !== 'service' && w.c !== 'busway').flatMap(w => [w.p[0], w.p.at(-1)].filter(p => deg.get(kk(p)) === 1).map(p => ({ w, p }))); let n = 0;
  ends.forEach((a, i) => { for (const b of ends.slice(i + 1)) if (a.w !== b.w && dist(a.p, b.p) < 24) { ways.push({ n: a.w.n, c: 'unclassified', p: [a.p, b.p] }); n++; } });
  console.log('joined', n, 'street ends');
}

// ---- routes -------------------------------------------------------------------------------
const key = p => Math.round(p[0] * 2) + ',' + Math.round(p[1] * 2);
// For every race: search for the quickest road by driving time, then search again with the roads already
// found made slower, until there are three clearly different ways. The game suggests the MIDDLE one,
// so there is always a faster way for players who know the town. To add a race, add a line here.
const JOIN = [39.2775, -6.8615];         // Kilwa Road south of here is one road, taken from the corridor line
const races = [
  { id: 'mbagala', from: 'Posta', to: 'Mbagala', a: [39.29175, -6.81775], b: JOIN, tail: corridor },
  { id: 'kariakoo', from: 'Posta', to: 'Kariakoo', a: [39.29175, -6.81775], b: [39.2752, -6.8160] },
  { id: 'nyumbani', from: 'Kariakoo', to: 'Mbagala', a: [39.2752, -6.8160], b: JOIN, tail: corridor },
];
const PACE = { trunk: 32, primary: 31, secondary: 27, tertiary: 26, residential: 21, unclassified: 21, construction: 14, service: 13, busway: 12 }; // m/s a good driver averages
const net = new Map();
for (const w of ways) for (let i = 1; i < w.p.length; i++) {
  const a = w.p[i - 1], b = w.p[i], ka = key(a), kb = key(b), t = dist(a, b) / (PACE[w.c] || 20), mid = [(a[0] + b[0]) / 2, (a[1] + b[1]) / 2];
  for (const [k, p] of [[ka, a], [kb, b]]) if (!net.has(k)) net.set(k, { p, e: [] });
  net.get(ka).e.push({ to: kb, t, w, mid }); net.get(kb).e.push({ to: ka, t: t * (CLASS[w.c][1] ? 3 : 1), w, mid });
}
const turn = (a, b, c) => { const ux = b[0] - a[0], uy = b[1] - a[1], vx = c[0] - b[0], vy = c[1] - b[1], d = (ux * vx + uy * vy) / (Math.hypot(ux, uy) * Math.hypot(vx, vy) || 1); return d > 0.75 ? 0 : d > -0.3 ? 2 : 9; };
function search(A, B, slow) {
  const near = p => { let m = 1e9, k; for (const [q, v] of net) if (v.e.some(e => e.w.c !== 'busway')) { const d = dist(p, v.p); if (d < m) m = d, k = q; } return k; };
  const s = near(P(A)), t = near(P(B)), D = new Map([[s, 0]]), real = new Map([[s, 0]]), prev = new Map(), open = new Set([s]);
  while (open.size) {
    let u, m = 1e9; for (const k of open) if (D.get(k) < m) m = D.get(k), u = k; if (u === t) break; open.delete(u); const from = prev.get(u);
    for (const e of net.get(u).e) {
      const bend = from ? turn(net.get(from.k).p, net.get(u).p, net.get(e.to).p) : 0, c = m + e.t * slow(e.mid) + bend; if (c < (D.get(e.to) ?? 1e9)) { D.set(e.to, c); real.set(e.to, real.get(u) + e.t + bend); prev.set(e.to, { k: u, e }); open.add(e.to); }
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
    let p = f.p, time = f.time; if (r.tail) { const e = p.at(-1), k = r.tail.reduce((m, q, i) => dist(q, e) < dist(r.tail[m], e) ? i : m, 0), t = r.tail.slice(k + 1); p = [...p, ...t]; for (let i = 1; i < t.length; i++) time += dist(t[i - 1], t[i]) / PACE.trunk; }
    routes.push({ race: r, name, time, p });
  }
  console.log(r.id, found.length, 'ways');
}

// ---- keep only streets near a route, then join them into long strips ------------------------
const spine = routes.flatMap(r => resample(r.p, 40));
ways = ways.filter(w => w.p.some(p => spine.some(q => dist(p, q) < 420)));
const strips = []; const used = new Set();
const near = (a, b) => dist(a, b) < 0.6;
for (const w of ways) {
  if (used.has(w)) continue; used.add(w); let p = [...w.p];
  for (let go = true; go;) {
    go = false;
    for (const v of ways) {
      if (used.has(v) || v.c !== w.c || v.n !== w.n) continue;
      const one = CLASS[w.c][1];
      if (near(p.at(-1), v.p[0])) p.push(...v.p.slice(1));
      else if (near(v.p.at(-1), p[0])) p.unshift(...v.p.slice(0, -1));
      else if (!one && near(p.at(-1), v.p.at(-1))) p.push(...[...v.p].reverse().slice(1));
      else if (!one && near(p[0], v.p[0])) p.unshift(...[...v.p].reverse().slice(0, -1));
      else continue;
      used.add(v); go = true;
    }
  }
  strips.push({ n: w.n, c: w.c, hw: CLASS[w.c][0], one: CLASS[w.c][1], p });
}
const rdp = (l, e) => {
  if (l.length < 3) return l; let m = 0, k = 0;
  for (let i = 1; i < l.length - 1; i++) { const d = segDist(l[i], l[0], l.at(-1)); if (d > m) m = d, k = i; }
  return m > e ? [...rdp(l.slice(0, k + 1), e).slice(0, -1), ...rdp(l.slice(k), e)] : [l[0], l.at(-1)];
};
// Squeezed to half size, the two sides of a divided road overlap. Push them apart so that oncoming lanes
// never share space, leaving room for the bus lanes where there are some.
{
  const big = strips.filter(s => s.c === 'trunk' || s.c === 'primary'), bus = strips.filter(s => s.c === 'busway');
  const nearestOn = (p, l) => { let m = 1e9, o; for (let i = 1; i < l.length; i++) { const d = segDist(p, l[i - 1], l[i]); if (d < m) { m = d; const a = l[i - 1], b = l[i], L = dist(a, b) || 1; o = [(b[0] - a[0]) / L, (b[1] - a[1]) / L, a, b]; } } return [m, o]; };
  for (const s of big) s.f = resample(s.p, 8);
  const moved = big.map(s => {
    const push = s.f.map((p, i) => {
      const a = s.f[Math.max(0, i - 1)], b = s.f[Math.min(s.f.length - 1, i + 1)], L = dist(a, b) || 1, t = [(b[0] - a[0]) / L, (b[1] - a[1]) / L]; let best = 99;
      for (const o of big) if (o !== s) { const [d, v] = nearestOn(p, o.f); if (d < best && v[0] * t[0] + v[1] * t[1] < -0.6) best = d; }
      const want = bus.some(q => lineDist(p, q.p) < 9) ? 17 : 11.5; return best < want ? (want - best) / 2 : 0;
    });
    const soft = push.map((_, i) => { let q = 0, n = 0; for (let k = -4; k <= 4; k++) if (push[i + k] !== undefined) q += push[i + k], n++; return q / n; });
    return s.f.map((p, i) => { const a = s.f[Math.max(0, i - 1)], b = s.f[Math.min(s.f.length - 1, i + 1)], L = dist(a, b) || 1; return [p[0] + (b[1] - a[1]) / L * soft[i], p[1] - (b[0] - a[0]) / L * soft[i]]; }); // to the left
  });
  big.forEach((s, i) => { s.p = moved[i]; delete s.f; });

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
strips.sort((a, b) => RANK.indexOf(a.c) - RANK.indexOf(b.c));

// ---- shoreline: hand placed from memory, not surveyed ----------------------------------------
const water = [[[39.2990, -6.8203], [39.2975, -6.8204], [39.2966, -6.8189], [39.2950, -6.8183], [39.2935, -6.8181], [39.2918, -6.8185], [39.2905, -6.8192], [39.2899, -6.8203], [39.2903, -6.8232], [39.2925, -6.8262], [39.2951, -6.8300], [39.2958, -6.8340], [39.2962, -6.8420], [39.3080, -6.8420], [39.3080, -6.8290], [39.2960, -6.8285], [39.2945, -6.8262], [39.2965, -6.8243], [39.3020, -6.8245], [39.3090, -6.8240], [39.3090, -6.8050], [39.3003, -6.8050], [39.3001, -6.8120], [39.3012, -6.8150], [39.3012, -6.8185]].map(P)];
const inPoly = (p, g) => { let c = false; for (let i = 0, j = g.length - 1; i < g.length; j = i++) if ((g[i][1] > p[1]) !== (g[j][1] > p[1]) && p[0] < (g[j][0] - g[i][0]) * (p[1] - g[i][1]) / (g[j][1] - g[i][1]) + g[i][0]) c = !c; return c; };
{ let wet = 0; for (const s of strips) for (const p of resample(s.p, 5)) if (inPoly(p, water[0])) wet++; console.log('road points in water:', wet); }

// ---- buildings along the streets ---------------------------------------------------------------
const CELL = 24, segs = new Map(), blds = new Map(), cell = (x, y) => Math.floor(x / CELL) + ',' + Math.floor(y / CELL);
const put = (m, x, y, v) => { const k = cell(x, y); (m.get(k) || m.set(k, new Set()).get(k)).add(v); };
for (const s of strips) for (let i = 1; i < s.p.length; i++) { const g = [s.p[i - 1], s.p[i], s.hw]; for (const q of resample([g[0], g[1]], 8)) put(segs, q[0], q[1], g); }
const around = (m, x, y) => { const o = new Set(); for (let i = -1; i < 2; i++) for (let j = -1; j < 2; j++) for (const v of m.get(cell(x + i * CELL, y + j * CELL)) || []) o.add(v); return o; };
const roadGap = p => { let m = 99; for (const g of around(segs, p[0], p[1])) m = Math.min(m, segDist(p, g[0], g[1]) - g[2]); return m; };
const pts = b => { const o = []; for (const i of [-1, -0.33, 0.33, 1]) for (const j of [-1, 0, 1]) o.push([b.x + b.ux * b.w * i - b.uy * b.d * j, b.y + b.uy * b.w * i + b.ux * b.d * j]); return o; };
const hit = (a, b, pad = 0.6) => {
  const dx = b.x - a.x, dy = b.y - a.y;
  for (const [ux, uy] of [[a.ux, a.uy], [-a.uy, a.ux], [b.ux, b.uy], [-b.uy, b.ux]]) {
    const r = o => o.w * Math.abs(o.ux * ux + o.uy * uy) + o.d * Math.abs(-o.uy * ux + o.ux * uy);
    if (Math.abs(dx * ux + dy * uy) > r(a) + r(b) + pad) return false;
  }
  return true;
};
const posta = P([39.2895, -6.8165]), kkoo = P([39.276, -6.819]), port = P([39.2885, -6.828]);
const zone = p => dist(p, posta) < 420 ? 'cbd' : dist(p, port) < 330 ? 'port' : dist(p, kkoo) < 420 ? 'kkoo' : 'low';
// Landmarks people steer by. Positions come from the streets they stand on; add more here with a sprite of the same name.
const clock = strips.filter(s => s.n === 'Clock Tower').flatMap(s => s.p), mid = l => [l.reduce((s, p) => s + p[0], 0) / l.length, l.reduce((s, p) => s + p[1], 0) / l.length];
const landmarks = [['landmark_clocktower', mid(clock)], ['landmark_askari', P([39.28945, -6.81655])]];
// stand each one on the nearest free corner
for (const l of landmarks) spot: for (let r = 0; r < 40; r += 1.5) for (let a = 0; a < 6.28; a += 0.3) { const q = [l[1][0] + Math.cos(a) * r, l[1][1] + Math.sin(a) * r]; if (roadGap(q) > 3) { l[1] = q; break spot; } }

const buildings = [], trees = [];
const tryAdd = b => {
  const q = pts(b);
  if (landmarks.some(l => dist(l[1], [b.x, b.y]) < 5 + Math.max(b.w, b.d)) || q.some(p => roadGap(p) < 1.6 || inPoly(p, water[0]))) return false;
  for (const o of around(blds, b.x, b.y)) if (hit(b, o)) return false;
  buildings.push(b); for (const p of q) put(blds, p[0], p[1], b); return true;
};
for (const row of [0, 1]) for (const s of [...strips].reverse()) if (s.c !== 'busway') for (const side of [-1, 1]) {
  const line = resample(s.p, 2); let i = Math.floor(R(1, 4));
  while (i < line.length - 2) {
    const p = line[i], q = line[i + 1], l = dist(p, q) || 1, ux = (q[0] - p[0]) / l, uy = (q[1] - p[1]) / l, z = zone(p);
    let w, d, h, k; // half width, half depth, height, style
    if (z === 'cbd') { w = R(5, 9); d = R(5, 8); h = rnd() < 0.3 ? R(24, 36) : R(9, 20); k = Math.floor(R(0, 4)); }
    else if (z === 'kkoo') { w = R(4, 7); d = R(4, 7); h = R(7, 17); k = Math.floor(R(0, 4)); }
    else if (z === 'port') { if (rnd() < 0.45) { w = R(9, 15); d = R(6, 9); h = R(5, 7); k = 5; } else { w = 6; d = 1.3; h = [2.6, 5.2, 7.8][Math.floor(R(0, 3))]; k = 6; } }
    else { w = R(3, 7); d = R(3, 5); h = R(2.8, 4.6); k = 4; if (rnd() < 0.12) { h = R(7, 11); k = Math.floor(R(0, 4)); } }
    const o = side * (s.hw + 3.2 + (z === 'low' ? R(0.5, 4) : 0) + d + row * R(13, 17));
    if (rnd() < (z === 'low' ? 0.72 : 0.92)) tryAdd({ x: p[0] + ux * w - uy * o, y: p[1] + uy * w + ux * o, ux, uy, w, d, h, k });
    else if (!row && z !== 'port' && rnd() < 0.5) { const o2 = side * (s.hw + 3.4), t = [p[0] - uy * o2, p[1] + ux * o2]; if (roadGap(t) > 1.6 && !inPoly(t, water[0])) trees.push([...t, R(1.2, 1.6), rnd() < 0.5 ? 2 : 3]); }
    else if (!row) { const t = [p[0] - uy * o * 0.8, p[1] + ux * o * 0.8]; if (roadGap(t) > 2 && !inPoly(t, water[0])) trees.push([...t, R(2, 3.8), rnd() < 0.35 ? 1 : 0]); }
    i += Math.max(2, Math.ceil((2 * w + R(0.8, 3.5)) / 2));
  }
}
// a few boats in the harbour
for (let i = 0; i < 400; i++) { const q = [posta[0] + R(-50, 900), posta[1] + R(0, 1300)]; if (inPoly(q, water[0]) && i % 9 === 0) trees.push([...q, 3.2, 4]); }
// palms on the waterfront, scattered shade trees elsewhere
for (const p of resample(water[0], 11)) if (roadGap(p) > 1 && spine.some(q => dist(p, q) < 200)) { const q = [p[0] + R(-3, 3), p[1] + R(-3, 3)]; if (!inPoly(q, water[0]) && roadGap(q) > 1.5) trees.push([...q, R(2.4, 3.6), 1]); }
for (const q of spine) for (let i = 0; i < 9; i++) { const t = [q[0] + R(-70, 70), q[1] + R(-70, 70)]; if (roadGap(t) > 2.5 && !inPoly(t, water[0])) trees.push([...t, R(1.8, 4), rnd() < 0.3 ? 1 : 0]); }
const clear = trees.filter(t => { for (const b of around(blds, t[0], t[1])) if (hit(b, { x: t[0], y: t[1], ux: 1, uy: 0, w: 1, d: 1 }, 0)) return false; return true; });

// ---- road conditions: pothole stretches and police speed zones, placed by distance along a route -----
const at = (r, km) => { const f = resample(r.p, 2), i = Math.min(f.length - 3, Math.round(km * 1000 * SCALE / 2)); const a = f[i], b = f[i + 2], L = dist(a, b); return { p: a, t: [(b[0] - a[0]) / L, (b[1] - a[1]) / L] }; };
const holes = [], police = [];
for (const [ri, from, to] of [[0, 2.8, 3.1], [0, 5.6, 6.0], [0, 8.4, 9.0], [0, 11.0, 11.5], [1, 1.1, 1.4], [1, 5.0, 5.4], [2, 5.4, 6.2], [3, 1.4, 1.65], [4, 2.0, 2.2], [5, 1.3, 1.5]])
  for (let km = from; km < to; km += 0.011) { const { p, t } = at(routes[ri], km), o = R(-4.6, 4.6), h = [p[0] - t[1] * o, p[1] + t[0] * o, R(0.6, 1.25)]; if (holes.every(q => dist(q, h) > 2.6)) holes.push(h); }
for (const [ri, km] of [[0, 1.7], [0, 7.6], [0, 10.0], [1, 4.0], [2, 7.0], [3, 0.8], [4, 1.5]]) { const { p, t } = at(routes[ri], km); police.push([p[0], p[1], t[0] * 100, t[1] * 100]); }

// ---- neighbourhood names (approximate centres, please correct) ----------------------------------
const places = [['Posta', 39.2895, -6.8172], ['Kivukoni', 39.2950, -6.8180], ['Stesheni', 39.2852, -6.8225], ['Gerezani', 39.2815, -6.8268], ['Bandari', 39.2845, -6.8309], ['Kurasini', 39.2856, -6.8385], ['Mgulani', 39.2823, -6.8480], ['Sabasaba', 39.2788, -6.8575], ['Mtoni', 39.2755, -6.8685], ['Kwa Aziz Ali', 39.2698, -6.8785], ['Mtongani', 39.2695, -6.8880], ['Mission', 39.2682, -6.8965], ['Zakhem', 39.2696, -6.9050], ['Rangi Tatu', 39.2704, -6.9160], ['Mnazi Mmoja', 39.2812, -6.8195], ['Kisutu', 39.2835, -6.8135], ['Kariakoo', 39.2755, -6.8175], ['Fire', 39.2780, -6.8150]].map(([n, x, y]) => [n, ...P([x, y]).map(v => Math.round(v))]);

// ---- how many seconds of driving are left to each finish, from points along every street -------------
const left = [];
{
  const back = races.map(r => {
    // search outwards from the finish, against the direction of travel
    const inn = new Map([...net.keys()].map(k => [k, []])); for (const [k, v] of net) for (const e of v.e) inn.get(e.to).push([k, e.t]);
    let t, m = 1e9; for (const [q, v] of net) { const d = dist(P(r.b), v.p); if (d < m) m = d, t = q; } const D = new Map([[t, 0]]), open = new Set([t]);
    while (open.size) { let u, b = 1e9; for (const k of open) if (D.get(k) < b) b = D.get(k), u = k; open.delete(u); for (const [k, c] of inn.get(u)) if (b + c < (D.get(k) ?? 1e9)) { D.set(k, b + c); open.add(k); } }
    const tail = r.tail ? resample(r.tail.slice(r.tail.reduce((q, p, i) => dist(p, P(r.b)) < dist(r.tail[q], P(r.b)) ? i : q, 0)), 10) : null, extra = tail ? tail.length * 10 / PACE.trunk : 0;
    return p => {
      if (tail) { let k = 0, b = 1e9; tail.forEach((q, i) => { const d = dist(p, q); if (d < b) b = d, k = i; }); if (b < 40) return (tail.length - k) * 10 / PACE.trunk; }
      let b = 1e9; for (const [k, v] of net) if (D.has(k)) { const d = dist(p, v.p); if (d < 140) b = Math.min(b, D.get(k) + d / 14 * 1.2); } return b > 1e8 ? -1 : b + extra;
    };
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
  attribution: 'Roads © OpenStreetMap contributors (ODbL)', names,
  roads: strips.map(s => ({ n: names.indexOf(s.n), c: s.c, hw: I(s.hw), one: s.one, p: flat(s.p) })),
  routes: races.map(r => ({ id: r.id, from: r.from, to: r.to, ways: routes.filter(q => q.race === r).map(q => ({ name: q.name, km: Math.round(len(q.p) / SCALE / 100) / 10, secs: Math.round(q.time), p: flat(rdp(q.p, 0.3)) })) })),
  buildings: buildings.flatMap(b => [I(b.x), I(b.y), Math.round(b.ux * 1000), Math.round(b.uy * 1000), I(b.w), I(b.d), I(b.h), b.k]),
  trees: clear.flatMap(t => [I(t[0]), I(t[1]), I(t[2]), t[3]]), water: flat(water[0]),
  holes: holes.flatMap(h => h.map(I)), police: police.flatMap(h => h.map(I)),
  landmarks: landmarks.map(([n, p]) => ({ n, x: I(p[0]), y: I(p[1]) })), left, signs: signs.map(z => ({ n: z.n, x: I(z.q[0]), y: I(z.q[1]), tx: Math.round(z.t[0] * 100), ty: Math.round(z.t[1] * 100) })),
  places: places.map(([n, x, y]) => ({ n, x, y })),
};
writeFileSync(out, JSON.stringify(map));
console.log({ strips: strips.length, buildings: buildings.length, trees: clear.length, routes: map.routes.map(r => r.id + ': ' + r.ways.map(w => `${w.name} ${w.km}km ${w.secs}s`).join(', ')) });
