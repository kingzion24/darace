// Finds the races: three clearly different real ways for each, quickest first. fetch.py runs this between
// getting the roads and getting the buildings, so that only the town along these ways is downloaded.
//   node tools/data/ways.mjs <all roads.geojson> <where to write dar-ways.json>
//
// For every race: search for the quickest road by driving time, then search again with the roads already
// found made slower, until there are three clearly different ways. The game suggests the MIDDLE one,
// so there is always a faster way for players who know the town.
// A race with 'via' does not search: each of its three ways is the quickest road through the points given for it.
// To add a race, add a line here, then `npm run ways` and `npm run map`. Where it goes beyond the roads of tools/data/area.json, add them there and run fetch.py instead.
import { readFileSync, writeFileSync } from 'node:fs';

// The trips: from one place everybody knows to another, 3 to 5 minutes for a fair driver on the quicker roads. That is five to nine real kilometres, less where
// the streets are full. The first thing you see tells you where you are, so every start is right beside its landmark.
// suggest: the road the game suggests, 1 to 3, where the usual one would be the quickest once there is traffic; it must never be that.
// quiet: the finish is on a small street. The others end on a big road, on the side that goes towards the finish.
// area: the part of town it is listed under in the menu. stop: the finish, where it is not at a point of the road: on the last stretch before b. join: from here to the end there is only one sensible road, so the ways differ before it.
const ASKARI = [39.28985, -6.81690], KARIAKOO = [39.274604, -6.819732], OCEAN_ROAD = [39.29565, -6.8105], STADIUM = [39.27158, -6.8532], MILLENNIUM = [39.2446, -6.7760], MLIMANI = [39.22109, -6.77396], UBUNGO = [39.2115, -6.7921], TAZARA = [39.2445, -6.8455], NYERERE_BRIDGE = [39.3027, -6.85935], TABATA = [39.2310, -6.8253], KIMARA = [39.166879, -6.787253];
const races = [
  { id: 'posta-stadium', area: 'Town', from: 'Posta', to: 'Mkapa Stadium', a: ASKARI, b: STADIUM },
  { id: 'posta-bridge', area: 'Town', from: 'Posta', to: 'Nyerere Bridge', a: ASKARI, join: [39.2940, -6.8586], b: NYERERE_BRIDGE },
  { id: 'ocean-kariakoo', area: 'Town', from: 'Ocean Road', to: 'Kariakoo', a: OCEAN_ROAD, b: KARIAKOO },
  { id: 'ocean-coco', area: 'Coast', from: 'Ocean Road', to: 'Coco Beach', a: OCEAN_ROAD, b: [39.28155, -6.7670] },
  { id: 'slipway-posta', area: 'Coast', from: 'Slipway', to: 'Posta', a: [39.27365, -6.75255], b: ASKARI, suggest: 3, via: [[[39.292369, -6.806014], [39.295625, -6.810165]]] }, // one road past the Aga Khan Hospital and Ocean Road
  { id: 'seacliff-millennium', area: 'Coast', from: 'Sea Cliff', to: 'Millennium Towers', a: [39.2840, -6.7406], b: MILLENNIUM },
  { id: 'kariakoo-coco', area: 'Coast', from: 'Kariakoo', to: 'Coco Beach', a: [39.27475, -6.81919], b: [39.28155, -6.7670] },
  { id: 'stpeter-mwenge', area: 'Bagamoyo', from: "St Peter's", to: 'Mwenge', a: [39.2749, -6.7816], b: [39.2308, -6.76573] },
  { id: 'millennium-kawe', area: 'Bagamoyo', from: 'Millennium Towers', to: 'Kawe', a: MILLENNIUM, b: [39.2290, -6.7330] },
  { id: 'millennium-mbezi', area: 'Bagamoyo', from: 'Millennium Towers', to: 'Mbezi Beach', a: MILLENNIUM, b: [39.2071, -6.7008],
    via: [[], [[39.2348, -6.7742], [39.2282, -6.7674]], [[39.2375, -6.7427], [39.2297, -6.7171]]] },
  { id: 'mlimani-kimara', area: 'Ubungo', from: 'Mlimani City', to: 'Kimara', a: MLIMANI, join: [39.1980, -6.79085], b: KIMARA }, // over the hills of Morogoro Road: Kibo, Baruti, Bucha
  { id: 'kimara-magufuli', area: 'Ubungo', from: 'Kimara', to: 'Magufuli Terminal', a: KIMARA, join: [39.110137, -6.786567], b: [39.105538, -6.788245], stop: [39.107999, -6.787344] }, // opposite the terminal. Its own road is reached by a flyover with two tight roundabouts, too hard to drive as a finish
  { id: 'ubungo-tabata', area: 'Ubungo', from: 'Ubungo', to: 'Tabata', a: UBUNGO, b: TABATA },
  { id: 'ocean-tabata', area: 'South', from: 'Ocean Road', to: 'Tabata', a: OCEAN_ROAD, b: TABATA },
  { id: 'sgr-mbagala', area: 'South', from: 'SGR Station', to: 'Mbagala', a: [39.2835, -6.8245], b: [39.26937, -6.90084] },
  { id: 'stadium-airport', area: 'South', from: 'Mkapa Stadium', to: 'Airport', a: STADIUM, b: [39.2125, -6.8635] },
  { id: 'tazara-bridge', area: 'South', from: 'TAZARA', to: 'Nyerere Bridge', a: TAZARA, b: NYERERE_BRIDGE },
  { id: 'coco-kivukoni', area: 'Coast', from: 'Coco Beach', to: 'Kivukoni Ferry', a: [39.28165, -6.7628], b: [39.29815, -6.81995], quiet: true, suggest: 2, // to the ferry for Kigamboni: over Selander, or past the Aga Khan Hospital and then through Posta or along Ocean Road
    via: [[], [[39.287953, -6.8026]], [[39.292369, -6.806014], [39.295625, -6.810165]]] },
  { id: 'kariakoo-kivukoni', area: 'Town', from: 'Kariakoo', to: 'Kivukoni Ferry', a: [39.27475, -6.81919], b: [39.29815, -6.81995], quiet: true, suggest: 3, // two roads along Sokoine Drive, past City Hall, the Old Boma and the old post office: one turns off to the sea, the other goes on past the New Africa Hotel
    via: [[[39.286389, -6.821391], [39.290472, -6.817621]], [[39.286389, -6.821391], [39.291981, -6.816382], [39.295556, -6.813278]]] },
];
// names on the menu, where the longest street is not what people would call the road
const CALL = { 'kariakoo-kivukoni': ['Bibi Titi and Azikiwe', 'Sokoine and Kivukoni Front', 'Sokoine and Luthuli'], 'millennium-mbezi': ['Bagamoyo', 'Sayansi and Sam Nujoma', 'Old Bagamoyo'], 'posta-bridge': ['Nelson Mandela', 'Kilwa', "Chang'ombe and Nyerere"], 'millennium-kawe': ['Garden and Mwai Kibaki', 'Senga and Serengeti', 'Chwaku and Mwai Kibaki'], 'kimara-magufuli': ['Morogoro', 'Kwa Yusufu', 'Morogoro Road ya Zamani'], 'mlimani-kimara': ['Sam Nujoma', 'Manet and Shekilango', 'Mori and Shekilango'] };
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
const main = new Set(), reach = new Set(); { const go = (from, next) => { const seen = new Set([from]), q = [from]; while (q.length) for (const k of next(q.pop())) if (!seen.has(k)) { seen.add(k); q.push(k); } return seen; }, from = nearNode(P([39.2879, -6.8197]), () => true), f = go(from, k => net.get(k).e.map(e => e.to)), b = go(from, k => net.get(k).back); for (const k of f) { reach.add(k); if (b.has(k)) main.add(k); } console.log('crossings', net.size, 'connected', main.size); }
class Heap { a = []; push(k, v) { const a = this.a; let i = a.push([v, k]) - 1; while (i) { const p = (i - 1) >> 1; if (a[p][0] <= a[i][0]) break; [a[p], a[i]] = [a[i], a[p]]; i = p; } } pop() { const a = this.a, r = a[0], l = a.pop(); if (a.length) { a[0] = l; for (let i = 0; ;) { let c = 2 * i + 1; if (c >= a.length) break; if (c + 1 < a.length && a[c + 1][0] < a[c][0]) c++; if (a[i][0] <= a[c][0]) break; [a[c], a[i]] = [a[i], a[c]]; i = c; } } return r; } }
const turn = (a, b, c) => { const ux = b[0] - a[0], uy = b[1] - a[1], vx = c[0] - b[0], vy = c[1] - b[1], d = (ux * vx + uy * vy) / (Math.hypot(ux, uy) * Math.hypot(vx, vy) || 1); return d > 0.75 ? 0 : d > -0.3 ? 2 : 9; };
// a big road has two sides: join and leave it on the one that goes towards the finish
const heading = (at, to) => { const l = dist(at, to), u = [(to[0] - at[0]) / l, (to[1] - at[1]) / l], on = (a, b) => ((b[0] - a[0]) * u[0] + (b[1] - a[1]) * u[1]) / dist(a, b) > 0.5; return k => reach.has(k) && net.get(k).e.some(e => /trunk|primary|secondary|tertiary/.test(e.w.c) && on(net.get(k).p, net.get(e.to).p)) && net.get(k).back.some(q => on(net.get(q).p, net.get(k).p)); };
function search(s, t, slow) {
  const D = new Map([[s, 0]]), real = new Map([[s, 0]]), prev = new Map(), open = new Heap(), done = new Set(); open.push(s, 0);
  while (open.a.length) {
    const [m, u] = open.pop(); if (done.has(u)) continue; if (u === t) break; done.add(u); const from = prev.get(u);
    for (const e of net.get(u).e) { const bend = from ? turn(net.get(from.k).p, net.get(u).p, net.get(e.to).p) : 0, c = m + e.t * slow(e.mid) + bend; if (c < (D.get(e.to) ?? 1e9)) { D.set(e.to, c); real.set(e.to, real.get(u) + e.t + bend); prev.set(e.to, { k: u, e }); open.push(e.to, c); } }
  }
  const p = [], used = []; for (let k = t; k; k = prev.get(k)?.k) { p.unshift(net.get(k).p); if (prev.get(k)) used.unshift(prev.get(k).e); } return { p, used, time: real.get(t) };
}
// a way that leaves a road only to come back to it a little further on is no other way: where the straight road between two of its points, up to 40 seconds apart, takes hardly more than half as long, it takes that
function straighten(f, s) {
  for (let i = 0; i < f.used.length; i++) for (const reach of [40, 20, 10]) {
    let j = i, was = 0; while (j < f.used.length && was + f.used[j].t <= reach) was += f.used[j++].t; if (j - i < 3 || was < reach / 2) continue;
    const c = search(i ? f.used[i - 1].to : s, f.used[j - 1].to, () => 1); if (c.time > was * 0.55) continue;
    f.p.splice(i, j - i + 1, ...c.p); f.used.splice(i, j - i, ...c.used); f.time += c.time - was;
  }
  return f;
}
const cellOf = p => Math.round(p[0] / 12) + ',' + Math.round(p[1] / 12), around = p => [-1, 0, 1].flatMap(i => [-1, 0, 1].map(j => cellOf([p[0] + i * 12, p[1] + j * 12]))), out = [];
const some = process.argv.slice(4); // give the names of trips to look at only those
for (const r of races.filter(r => !some.length || some.includes(r.id))) {
  const A = P(r.a), B = P(r.b), J = r.join && P(r.join), s = nearNode(A, k => main.has(k)), t = nearNode(B, r.quiet ? k => main.has(k) : heading(J || A, B)), j = J ? nearNode(J, heading(J, B)) : t;
  const found = (r.via || []).map(l => {
    const at = [s, ...l.map(p => nearNode(P(p), k => main.has(k) && net.get(k).e.some(e => /trunk|primary|secondary|tertiary/.test(e.w.c)))), t], o = { p: [net.get(s).p], used: [], time: 0 };
    for (let i = 1; i < at.length; i++) { const c = search(at[i - 1], at[i], () => 1); o.p.push(...c.p.slice(1)); o.used.push(...c.used); o.time += c.time; } return o;
  }), pace = new Map(), slow = mid => pace.get(cellOf(mid)) || 1, share = (x, y) => { const near = new Set(resample(y.p, 6).flatMap(around)), f = resample(x.p, 6); return f.filter(p => near.has(cellOf(p))).length / f.length; };
  // first three roads that differ much; where the town has no three such roads, they may share more and take longer
  for (const [alike, longer] of [[0.62, 1.6], [0.75, 1.9], [0.86, 2.2]]) for (let n = (pace.clear(), 0); n < 60 && found.length < 3; n++) {
    const c = straighten(search(s, j, slow), s);
    if (found.every(f => share(c, f) < alike) && (!found.length || c.time < found[0].time * longer)) found.push(c);
    const hot = new Set(resample(c.p, 6).slice(8, -8).flatMap(around)); for (const k of hot) pace.set(k, Math.min(4, (pace.get(k) || 1) * 1.18));
  }
  if (process.env.WAYS) for (const f of found) { let was; for (const e of f.used) if (e.w.n !== was) console.log('   ', was = e.w.n, back(e.mid).join()); const twice = new Set(), seen = new Set(); for (const p of f.p) { const k = key(p); if (seen.has(k)) twice.add(back(p).join()); seen.add(k); } console.log('  -- driven twice', [...twice].join(' '), 'shares', found.filter(g => g !== f).map(g => share(f, g).toFixed(2)).join()); }
  found.sort((x, y) => x.time - y.time);
  const along = (f, worth) => { const m = new Map(); for (const e of f.used) if (e.w.n) { const n = e.w.n.replace(/ (Road|Street|Drive|Avenue|road)$/, ''); m.set(n, (m.get(n) || 0) + e.t * worth(e)); } return [...m].sort((x, y) => y[1] - x[1]); };
  const ways = found.map(f => {
    // named after the streets that only this way takes; the part it shares with another counts little
    const near = new Set(found.filter(g => g !== f).flatMap(g => resample(g.p, 6).flatMap(around))), mine = along(f, e => near.has(cellOf(e.mid)) ? 0.25 : 1), name = mine.filter((x, i) => i < 1 || i < 2 && x[1] > mine[0][1] * 0.3).map(x => x[0]).join(' and ');
    let { p, time } = f; if (J) { const t2 = search(j, t, () => 1); p = [...p, ...t2.p.slice(1)]; time += t2.time; }
    if (r.stop) { const S = P(r.stop), a = p.at(-2), b = p.at(-1), k = ((S[0] - a[0]) * (b[0] - a[0]) + (S[1] - a[1]) * (b[1] - a[1])) / dist(a, b) ** 2; if (k <= 0 || k > 1) throw new Error(r.id + ': stop is not on the last stretch'); time -= dist(a, b) * (1 - k) / (PACE[f.used.at(-1).w.c] || 20); p = [...p.slice(0, -1), [a[0] + (b[0] - a[0]) * k, a[1] + (b[1] - a[1]) * k]]; }
    return { name, secs: Math.round(time), p: p.map(back) };
  });
  ways.forEach((w, i) => { w.name = CALL[r.id]?.[i] || w.name; }); out.push({ id: r.id, from: r.from, to: r.to, area: r.area, suggest: r.suggest, ways }); console.log(r.id, ways.map(w => `${w.name} ${(resample(w.p.map(P), 5).length * 5 / 500).toFixed(1)}km ${w.secs}s ${w.p.length}`));
}
writeFileSync(process.argv[3], '[\n' + out.map(r => JSON.stringify(r)).join(',\n') + '\n]\n');
