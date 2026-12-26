// Finds the races: three clearly different real ways for each, quickest first. fetch.py runs this between
// getting the roads and getting the buildings, so that only the town along these ways is downloaded.
//   node tools/data/ways.mjs <all roads.geojson> <where to write dar-ways.json>
//
// For every race: search for the quickest road by driving time, then search again with the roads already
// found made slower, until there are three clearly different ways. The game suggests the MIDDLE one,
// so there is always a faster way for players who know the town.
// A race with 'via' does not search: each of its three ways is the quickest road through the points given for it.
// To add a race, add a line here, run fetch.py and then `npm run map`.
import { readFileSync, writeFileSync } from 'node:fs';

// Every race starts beside something everybody knows, so that the first thing you see tells you where you are. From Posta that is the Askari Monument.
const ASKARI = [39.28985, -6.81690];
// join: from here to the end there is only one sensible road, so the ways differ before it
const races = [
  { id: 'mbezibeach', from: 'Posta', to: 'Mbezi Beach', a: ASKARI, b: [39.20735, -6.7027] },
  { id: 'mbezi', from: 'Posta', to: 'Mbezi Kimara', a: ASKARI, join: [39.1980, -6.79085], b: [39.110137, -6.786567] },
  { id: 'mbagala', from: 'Posta', to: 'Mbagala', a: ASKARI, join: [39.27668, -6.86385], b: [39.2703, -6.9150] },
  { id: 'ukonga', from: 'Posta', to: 'Ukonga', a: ASKARI, b: [39.1779, -6.8747] },
  { id: 'kigamboni', from: 'Posta', to: 'Kigamboni', a: ASKARI, join: [39.2940, -6.8586], b: [39.3029, -6.8238] },
  // the one race that does not start at Posta: right beside Kariakoo market
  { id: 'kariakoo', from: 'Kariakoo', to: 'Mbagala', a: [39.274604, -6.819732], join: [39.27668, -6.86385], b: [39.2703, -6.9150] },
  // two that stay out of town: from Mwenge past Mlimani City and Ubungo, and up Bagamoyo Road from Millennium Towers
  { id: 'mwenge', from: 'Mwenge', to: 'Mbezi Mwisho', a: [39.2308, -6.76573], b: [39.110137, -6.786567] },
  { id: 'tegeta', from: 'Makumbusho', to: 'Tegeta', a: [39.2446, -6.7760], b: [39.1885, -6.6690] },
];
// names on the menu, where the longest street is not what people would call the road
const CALL = { mwenge: ['Mlimani City and Ubungo', 'Makongo and Goba', 'Bagamoyo and Goba'], tegeta: ['Bagamoyo', 'Kawe and Mwai Kibaki', 'Twalib Ngoma and Bagamoyo'] };
const PACE = { trunk: 32, primary: 31, secondary: 27, tertiary: 26, residential: 17, unclassified: 18 }; // game metres a second a good driver averages
const SCALE = 0.5, LON0 = 39.28, LAT0 = -6.86, KX = Math.cos(LAT0 * Math.PI / 180) * 111320 * SCALE, KY = 110574 * SCALE;
const P = ([lon, lat]) => [(lon - LON0) * KX, -(lat - LAT0) * KY], back = p => [+(p[0] / KX + LON0).toFixed(6), +(LAT0 - p[1] / KY).toFixed(6)];
const dist = (a, b) => Math.hypot(a[0] - b[0], a[1] - b[1]);
const resample = (l, step) => { const o = [l[0]]; let need = step; for (let i = 1; i < l.length; i++) { let a = l[i - 1], d = dist(a, l[i]); while (d >= need) { a = [a[0] + (l[i][0] - a[0]) * need / d, a[1] + (l[i][1] - a[1]) * need / d]; o.push(a); d = dist(a, l[i]); need = step; } need -= d; } o.push(l.at(-1)); return o; };

const key = p => Math.round(p[0] * 2) + ',' + Math.round(p[1] * 2), net = new Map();
for (const f of JSON.parse(readFileSync(process.argv[2], 'utf8')).features) {
  const w = { n: f.properties.name, c: f.properties.highway, one: f.properties.one, p: f.geometry.coordinates.map(P) };
  for (let i = 1; i < w.p.length; i++) {
    const a = w.p[i - 1], b = w.p[i], ka = key(a), kb = key(b), t = dist(a, b) / (PACE[w.c] || 20), mid = [(a[0] + b[0]) / 2, (a[1] + b[1]) / 2]; if (ka === kb) continue;
    for (const [k, p] of [[ka, a], [kb, b]]) if (!net.has(k)) net.set(k, { p, e: [], back: [] });
    net.get(ka).e.push({ to: kb, t, w, mid }); net.get(kb).back.push(ka);
    if (!w.one) { net.get(kb).e.push({ to: ka, t, w, mid }); net.get(ka).back.push(kb); }
  }
}
// streets that lead nowhere are no use as a start or an end
const nearNode = (p, ok) => { let m = 1e9, k; for (const [q, v] of net) { const d = dist(p, v.p); if (d < m && ok(q)) m = d, k = q; } return k; };
const main = new Set(); { const go = (from, next) => { const seen = new Set([from]), q = [from]; while (q.length) for (const k of next(q.pop())) if (!seen.has(k)) { seen.add(k); q.push(k); } return seen; }, from = nearNode(P([39.2879, -6.8197]), () => true), f = go(from, k => net.get(k).e.map(e => e.to)), b = go(from, k => net.get(k).back); for (const k of f) if (b.has(k)) main.add(k); console.log('crossings', net.size, 'connected', main.size); }
class Heap { a = []; push(k, v) { const a = this.a; let i = a.push([v, k]) - 1; while (i) { const p = (i - 1) >> 1; if (a[p][0] <= a[i][0]) break; [a[p], a[i]] = [a[i], a[p]]; i = p; } } pop() { const a = this.a, r = a[0], l = a.pop(); if (a.length) { a[0] = l; for (let i = 0; ;) { let c = 2 * i + 1; if (c >= a.length) break; if (c + 1 < a.length && a[c + 1][0] < a[c][0]) c++; if (a[i][0] <= a[c][0]) break; [a[c], a[i]] = [a[i], a[c]]; i = c; } } return r; } }
const turn = (a, b, c) => { const ux = b[0] - a[0], uy = b[1] - a[1], vx = c[0] - b[0], vy = c[1] - b[1], d = (ux * vx + uy * vy) / (Math.hypot(ux, uy) * Math.hypot(vx, vy) || 1); return d > 0.75 ? 0 : d > -0.3 ? 2 : 9; };
// a big road has two sides: join and leave it on the one that goes towards the finish
const heading = (at, to) => { const l = dist(at, to), u = [(to[0] - at[0]) / l, (to[1] - at[1]) / l], on = (a, b) => ((b[0] - a[0]) * u[0] + (b[1] - a[1]) * u[1]) / dist(a, b) > 0.5; return k => main.has(k) && net.get(k).e.some(e => /trunk|primary|secondary|tertiary/.test(e.w.c) && on(net.get(k).p, net.get(e.to).p)) && net.get(k).back.some(q => on(net.get(q).p, net.get(k).p)); };
function search(s, t, slow) {
  const D = new Map([[s, 0]]), real = new Map([[s, 0]]), prev = new Map(), open = new Heap(), done = new Set(); open.push(s, 0);
  while (open.a.length) {
    const [m, u] = open.pop(); if (done.has(u)) continue; if (u === t) break; done.add(u); const from = prev.get(u);
    for (const e of net.get(u).e) { const bend = from ? turn(net.get(from.k).p, net.get(u).p, net.get(e.to).p) : 0, c = m + e.t * slow(e.mid) + bend; if (c < (D.get(e.to) ?? 1e9)) { D.set(e.to, c); real.set(e.to, real.get(u) + e.t + bend); prev.set(e.to, { k: u, e }); open.push(e.to, c); } }
  }
  const p = [], used = []; for (let k = t; k; k = prev.get(k)?.k) { p.unshift(net.get(k).p); if (prev.get(k)) used.unshift(prev.get(k).e); } return { p, used, time: real.get(t) };
}
const cellOf = p => Math.round(p[0] / 12) + ',' + Math.round(p[1] / 12), around = p => [-1, 0, 1].flatMap(i => [-1, 0, 1].map(j => cellOf([p[0] + i * 12, p[1] + j * 12]))), out = [];
for (const r of races) {
  const A = P(r.a), B = P(r.b), J = r.join && P(r.join), s = nearNode(A, k => main.has(k)), t = nearNode(B, heading(J || A, B)), j = J ? nearNode(J, heading(J, B)) : t;
  const found = (r.via || []).map(l => {
    const at = [s, ...l.map(p => nearNode(P(p), k => main.has(k) && net.get(k).e.some(e => /trunk|primary|secondary|tertiary/.test(e.w.c)))), t], o = { p: [net.get(s).p], used: [], time: 0 };
    for (let i = 1; i < at.length; i++) { const c = search(at[i - 1], at[i], () => 1); o.p.push(...c.p.slice(1)); o.used.push(...c.used); o.time += c.time; } return o;
  }), pace = new Map(), slow = mid => pace.get(cellOf(mid)) || 1, share = (x, y) => { const near = new Set(resample(y.p, 6).flatMap(around)), f = resample(x.p, 6); return f.filter(p => near.has(cellOf(p))).length / f.length; };
  for (let n = 0; n < 60 && found.length < 3; n++) {
    const c = search(s, j, slow);
    if (found.every(f => share(c, f) < 0.62) && (!found.length || c.time < found[0].time * 1.6)) found.push(c);
    const hot = new Set(resample(c.p, 6).slice(8, -8).flatMap(around)); for (const k of hot) pace.set(k, Math.min(4, (pace.get(k) || 1) * 1.18));
  }
  if (process.env.WAYS) for (const f of found) { let was; for (const e of f.used) if (e.w.n !== was) console.log('   ', was = e.w.n, back(e.mid).join()); const twice = new Set(), seen = new Set(); for (const p of f.p) { const k = key(p); if (seen.has(k)) twice.add(back(p).join()); seen.add(k); } console.log('  -- driven twice', [...twice].join(' '), 'shares', found.filter(g => g !== f).map(g => share(f, g).toFixed(2)).join()); }
  found.sort((x, y) => x.time - y.time);
  const along = (f, worth) => { const m = new Map(); for (const e of f.used) if (e.w.n) { const n = e.w.n.replace(/ (Road|Street|Drive|Avenue|road)$/, ''); m.set(n, (m.get(n) || 0) + e.t * worth(e)); } return [...m].sort((x, y) => y[1] - x[1]); };
  const ways = found.map(f => {
    // named after the streets that only this way takes; the part it shares with another counts little
    const near = new Set(found.filter(g => g !== f).flatMap(g => resample(g.p, 6).flatMap(around))), mine = along(f, e => near.has(cellOf(e.mid)) ? 0.25 : 1), name = mine.filter((x, i) => i < 1 || i < 2 && x[1] > mine[0][1] * 0.3).map(x => x[0]).join(' and ');
    let { p, time } = f; if (J) { const t2 = search(j, t, () => 1); p = [...p, ...t2.p.slice(1)]; time += t2.time; }
    return { name, secs: Math.round(time), p: p.map(back) };
  });
  ways.forEach((w, i) => { w.name = CALL[r.id]?.[i] || w.name; }); out.push({ id: r.id, from: r.from, to: r.to, ways }); console.log(r.id, ways.map(w => `${w.name} ${(resample(w.p.map(P), 5).length * 5 / 500).toFixed(1)}km ${w.secs}s ${w.p.length}`));
}
writeFileSync(process.argv[3], '[\n' + out.map(r => JSON.stringify(r)).join(',\n') + '\n]\n');
