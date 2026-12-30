// Turns the real town (the files in data/) into the maps of the game, one for each race (unity/Assets/StreamingAssets/Maps, packed with gzip; the list for the menu is Resources/Maps/races.json).
// Run: npm run map            all races, side by side
//      npm run map mbagala    only this one
// The races and their three ways are found by tools/data/ways.mjs.
//
// Real: roads, lane counts, bus lanes and stations, buildings with their floors, coastline, trees, names (see tools/data/fetch.py).
// Made up: potholes, police, stalls, boats.
// SCALE squeezes distances evenly: every corner keeps its true angle and order, but a
// 13 km drive becomes 6.5 km so that a race lasts minutes.
import { existsSync, mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { gzipSync } from 'node:zlib';
import { createHash } from 'node:crypto';
import { spawn } from 'node:child_process';
import { fileURLToPath } from 'node:url';

const SCALE = 0.5, LON0 = 39.28, LAT0 = -6.86;
const KX = Math.cos(LAT0 * Math.PI / 180) * 111320 * SCALE, KY = 110574 * SCALE;
const P = ([lon, lat]) => [(lon - LON0) * KX, -(lat - LAT0) * KY];
const hyp = (a, b) => Math.sqrt(a * a + b * b); // quicker than Math.hypot
const dist = (a, b) => hyp(a[0] - b[0], a[1] - b[1]);
const file = n => new URL(`../${n}`, import.meta.url), read = n => JSON.parse(readFileSync(file(n), 'utf8'));
const all = read('data/dar-ways.json'), only = process.argv[2];
if (!only) {
  // the menu needs only the names, so that a phone loads one map and not all of them
  writeFileSync(file('unity/Assets/Resources/Maps/races.json'), JSON.stringify({ races: all.map(r => { const km = r.ways.map(w => Math.round(w.p.slice(1).reduce((l, q, i) => l + dist(P(w.p[i]), P(q)), 0) / SCALE / 100)); return { id: r.id, from: r.from, to: r.to, area: r.area, near: Math.min(...km), far: Math.max(...km) }; }) }));
  const codes = await Promise.all(all.map(r => new Promise(done => { let said = ''; const p = spawn(process.execPath, [fileURLToPath(import.meta.url), r.id]); p.stdout.on('data', d => said += d); p.stderr.on('data', d => said += d); p.on('close', c => { console.log('==== ' + r.id + '\n' + said); done(c); }); })));
  process.exit(Math.max(...codes));
}
const races = all.filter(r => r.id === only), name = `unity/Assets/StreamingAssets/Maps/${only}.pack`, out = file(name); if (!races.length) throw `no race called ${only}`;

let seed = 20261222;
const rnd = () => { seed = (seed + 0x6D2B79F5) | 0; let t = Math.imul(seed ^ (seed >>> 15), 1 | seed); t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t; return ((t ^ (t >>> 14)) >>> 0) / 4294967296; };
const R = (a, b) => a + rnd() * (b - a);

// How wide the roads are, in real metres. Distances are halved but vehicles are not, so widths stay full size. README.md ("What is real") says where each number comes from.
// LANE and BUSLANE: TANROADS' design for the mwendokasi, December 2023. EDGE: the strip between the outer lane and the kerb. MEDIAN: how much of the real strip between
// the two directions the game keeps; the least is for places where the open map draws both directions as good as together, the most because distances are halved.
const LANE = 3.5, BUSLANE = 3.5, EDGE = 0.4, MEDIAN = [1.4, 5], BESIDE_BUS = 0.5;
// Streets without marked lanes: as measured by mappers (tools/data/widths.py), or where nobody has measured, the middle one of those that were. Never narrower than PASS,
// or two daladalas (2.3 m) could not pass each other: at 5.5 m they got stuck for minutes in Kariakoo, where people walk in the street too. Never wider than two full lanes: the 10, 15 or 20 m that some streets have on the open map go from fence to fence.
const PASS = 6.4, USUAL = { residential: 5, unclassified: 6 }, WIDEST = 2 * (LANE + EDGE);
const HALF = { busway: BUSLANE / 2 };
const RANK = ['unclassified', 'residential', 'tertiary_link', 'secondary_link', 'primary_link', 'trunk_link', 'tertiary', 'secondary', 'primary', 'trunk', 'busway'];
// What the user, who drives these roads, says about them (23 December 2026): Morogoro Road has three lanes each way from the Ubungo flyover on; the open map says two
// between Baruti and Kimara. Kilwa Road at Kurasini has two and a third one for turning, on both sides; the open map has it on one side. West, east, south, north, lanes.
const TOLD = [['Morogoro Road', 39.100, 39.2076, -7, -6, 3], ['Kilwa Road', 39.27, 39.30, -6.8517, -6.8406, 3]];
const road = f => {
  const l = f.geometry.coordinates, at = l[l.length >> 1], told = TOLD.find(q => q[0] === f.properties.name && at[0] > q[1] && at[0] < q[2] && at[1] > q[3] && at[1] < q[4] && f.properties.one); if (told) f.properties.lanes = told[5];
  const c = f.properties.highway, one = f.properties.one, small = USUAL[c], known = !small && f.properties.lanes, wide = f.properties.width;
  // where nobody has counted: two lanes each way on divided roads, one each way on the others
  const ln = c === 'busway' ? (one ? 1 : 2) : c.endsWith('_link') ? known || 1 : known ? (one ? known : Math.max(2, known - known % 2)) : 2;
  // a two-way street with one lane each way can be narrower than two full lanes; roads with more lanes have marked ones
  const street = small || !one && ln === 2 && wide < WIDEST, full = c.endsWith('_link') && ln === 1 ? PASS : ln * LANE + 2 * EDGE;
  return { n: f.properties.name, up: f.properties.up, c, one, ln, hw: c === 'busway' ? HALF.busway * (one ? 1 : 2) : (street ? Math.max(PASS, Math.min(WIDEST, wide || small)) : full) / 2, p: f.geometry.coordinates.map(P) };
};
const town = read('data/dar-town.json'), T = v => P([v[0] / 1e6, v[1] / 1e6]), turned = (ux, uy) => { const l = hyp(ux, uy); return [ux / l, -uy / l]; };
let ways = read('data/dar-roads.geojson').features.map(road);
let buses = read('data/dar-busways.geojson').features.map(road);

const segDist = (p, a, b) => {
  const dx = b[0] - a[0], dy = b[1] - a[1], l = dx * dx + dy * dy;
  const t = l ? Math.max(0, Math.min(1, ((p[0] - a[0]) * dx + (p[1] - a[1]) * dy) / l)) : 0;
  return hyp(p[0] - a[0] - t * dx, p[1] - a[1] - t * dy);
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
// every bridge in the source: which road it carries, on which floor, and where
const OVER = [[39.11506, -6.78466]].map(P);   // smaller roads that cross over a big one: at Mbezi
const spans = ways.filter(w => /trunk|primary/.test(w.c) || / Bridge$/.test(w.n) || w.up && OVER.some(q => lineDist(q, w.p) < 6)).flatMap(w => (w.up || []).map(([floor, a, b]) => { const f = resample(w.p, 3), n = f.length - 1; return { n: w.n, c: w.c, floor, p: f.slice(Math.floor(a * n), Math.ceil(b * n) + 1) }; })).filter(s => s.p.length > 1);
const offset = (l, k) => l.map((p, i) => {
  const a = l[Math.max(0, i - 1)], b = l[Math.min(l.length - 1, i + 1)], d = dist(a, b) || 1;
  return [p[0] - (b[1] - a[1]) / d * k, p[1] + (b[0] - a[0]) / d * k];
});

// ---- routes -------------------------------------------------------------------------------
const key = p => Math.round(p[0] * 2) + ',' + Math.round(p[1] * 2);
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
const routes = races.flatMap(r => r.ways.map(w => ({ race: r, name: w.name, time: w.secs, p: w.p.map(P) })));

// ---- keep only streets near a route, then join them into long strips ------------------------
const spine = routes.flatMap(r => resample(r.p, 25)), SIDE = 110, FAR = 200;
const spineCells = new Map(); for (const q of spine) { const k = Math.floor(q[0] / FAR) + ',' + Math.floor(q[1] / FAR); (spineCells.get(k) || spineCells.set(k, []).get(k)).push(q); }
const fromSpine = p => { let m = 1e9; const x = Math.floor(p[0] / FAR), y = Math.floor(p[1] / FAR); for (let i = -1; i < 2; i++) for (let j = -1; j < 2; j++) for (const q of spineCells.get(x + i + ',' + (y + j)) || []) m = Math.min(m, dist(p, q)); return m; };
const minor = c => c === 'residential' || c === 'unclassified';
ways = ways.filter(w => w.p.some(p => fromSpine(p) < (minor(w.c) ? SIDE : FAR)));
// A one-way street that ends in nothing, close to the race: the open map goes on there as a yard or a footpath, which the game leaves out. Its cars would queue at the end for ever, so it goes too, and then what led only into it.
{
  const cut = []; for (let go = true; go;) { go = false; for (const w of ways) { const e = w.p.at(-1); if (!w.one || /^(trunk|primary|secondary)$/.test(w.c) || fromSpine(e) > SIDE || ways.some(o => o !== w && lineDist(e, o.p) < o.hw + 3) || routes.some(r => lineDist(e, r.p) < 3) || dist(e, w.p[0]) < 3) continue; cut.push(w.n || w.c); ways = ways.filter(o => o !== w); go = true; break; } }
  if (cut.length) console.log('one-way streets into nothing, left out:', cut.join(', '));
}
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
const len = l => l.slice(1).reduce((s, p, i) => s + dist(l[i], p), 0);
const nearestOn = (p, l) => { let m = 1e9, o; for (let i = 1; i < l.length; i++) { const d = segDist(p, l[i - 1], l[i]); if (d < m) { m = d; const a = l[i - 1], b = l[i], L = dist(a, b) || 1; o = [(b[0] - a[0]) / L, (b[1] - a[1]) / L, a, b]; } } return [m, o]; };
const along = (l, i) => { const a = l[Math.max(0, i - 1)], b = l[Math.min(l.length - 1, i + 1)], L = dist(a, b) || 1; return [(b[0] - a[0]) / L, (b[1] - a[1]) / L]; };

// The source has the bus lanes of only a part of the roads with mwendokasi. On the others they run down the middle, so draw them half way between the two sides, all the way.
// At Jangwani the bus lanes take the new road round the bridge works too (told by the user, 23 December 2026), down its middle, with concrete blocks beside them.
// The open map still has them on the old road, so there they are cut out. The valley is open land: no houses are made up in it.
const [WX, NY] = P([39.2650, -6.8060]), [EX, SY] = P([39.2720, -6.8160]), jangwani = p => p[0] > WX && p[0] < EX && p[1] > NY && p[1] < SY;
buses = buses.flatMap(b => { if (!b.p.some(jangwani)) return [b]; const out = []; let run = []; for (const p of resample(b.p, 4)) if (jangwani(p)) { if (run.length > 1) out.push({ ...b, p: run }); run = []; } else run.push(p); if (run.length > 1) out.push({ ...b, p: run }); return out; });
// Ali Hassan Mwinyi and Bagamoyo Road (phase 4) were about two thirds built in October 2026 and are drawn as if finished: two lanes for cars each way, as in TANROADS'
// design of December 2023, and one bus lane each way in the middle. To take the bus lanes out again, take PHASE4 out of the test below.
const PHASE4 = /^(Ali Hassan Mwinyi Road|(New )?Bagamoyo Road)$/;
const MWENDOKASI = /^(Kilwa Road|Gerezani Street|Morogoro Road|Nyerere Road|Mfugale flyover|Bibi Titi Mohamed Road|Nkurumah Street|Uhuru Road|Uhuru Street|Chang'ombe Road|Kawawa Road|Msimbazi Street|Sokoine Drive)$/;
{
  const big = /^(trunk|primary|secondary|tertiary)$/, sides = join(ways).filter(s => s.one && big.test(s.c)), old = buses.map(b => b.p), made = [];
  for (const s of sides) if (MWENDOKASI.test(s.n) || PHASE4.test(s.n)) {
    const f = resample(s.p, 6), half = f.map((p, i) => {
      const t = along(f, i); let best = 34, q; for (const o of sides) if (o !== s) { const [d, v] = nearestOn(p, o.p); if (d < best && v[0] * t[0] + v[1] * t[1] < -0.8 && (v[2][0] - p[0]) * -t[1] + (v[2][1] - p[1]) * t[0] > 0) best = d, q = v; }
      return q ? best / 2 - 0.4 : null;
    });
    // where the other side is out of sight for a moment, at a crossing or a bridge, the lane goes on
    for (let i = 0; i < half.length; i++) if (half[i] === null) { let a = i - 1, b = i; while (b < half.length && half[b] === null) b++; if (a >= 0 && b < half.length && b - a < 18) for (let k = i; k < b; k++) half[k] = half[a] + (half[b] - half[a]) * (k - a) / (b - a); i = b; }
    let run = []; const flush = () => { if (run.length > 3) made.push({ n: '', c: 'busway', one: 1, ln: 1, hw: HALF.busway, p: run }); run = []; };
    f.forEach((p, i) => { const t = along(f, i), q = half[i] === null ? null : [p[0] - t[1] * half[i], p[1] + t[0] * half[i]]; if (q && old.every(l => lineDist(p, l) > 12)) run.push(q); else flush(); }); flush();   // the middle is on the right: people drive on the left
  }
  // a lane that stops just short of the next one runs on into it
  const lanes = [...buses, ...made]; for (const m of made) for (const [end, i] of [[1, m.p.length - 1], [0, 0]]) {
    const e = m.p[i], t = along(m.p, i); let pick; for (const o of lanes) if (o !== m) { const q = end ? o.p[0] : o.p.at(-1), d = dist(e, q), k = end ? 1 : -1; if (d > 0.6 && d < 70 && ((q[0] - e[0]) * t[0] + (q[1] - e[1]) * t[1]) * k / d > 0.8 && (!pick || d < pick.d)) pick = { d, q }; const [g, v] = nearestOn(e, o.p); if (g > 0.6 && g < 16 && v[0] * t[0] + v[1] * t[1] > 0.8 && (!pick || g < pick.d)) { const L = dist(v[2], v[3]), u = Math.max(0, Math.min(L, (e[0] - v[2][0]) * v[0] + (e[1] - v[2][1]) * v[1] + 14 * k)); pick = { d: g, q: [v[2][0] + v[0] * u, v[2][1] + v[1] * u] }; } }
    if (pick) end ? m.p.push(pick.q) : m.p.unshift(pick.q);
  }
  buses.push(...made); console.log('bus lanes added', Math.round(made.reduce((s, b) => s + b.p.length * 6, 0)), 'm');
}
// Road works on Morogoro Road between Kimara Mwisho and Stop Over (told by the user, 23 December 2026; the exact ends are an estimate): the lanes to town are dug up,
// and everybody going to town drives on the bus lane beside them. So that side of the road becomes one lane, moved over onto the bus lane, and the old lanes are drawn as earth.
const DUG = [39.1480, 39.1650].map(x => P([x, 0])[0]), TAPER = 45;
{
  const [W, E] = DUG, in1 = p => p[0] > W && p[0] < E, toTown = w => w.one && w.p.at(-1)[0] > w.p[0][0], lane = buses.filter(b => toTown(b) && b.p.some(in1)).map(b => b.p), old = ways.filter(w => w.n === 'Morogoro Road' && w.c === 'trunk' && toTown(w) && w.p.some(in1));
  const moved = p => { let best = 40, q = p; for (const l of lane) { const [d, v] = nearestOn(p, l); if (d < best) { best = d; const u = (p[0] - v[2][0]) * v[0] + (p[1] - v[2][1]) * v[1]; q = [v[2][0] + v[0] * u, v[2][1] + v[1] * u]; } } const t = Math.max(0, Math.min(1, (p[0] - W) / TAPER, (E - p[0]) / TAPER)), k = t * t * (3 - 2 * t); return [p[0] + (q[0] - p[0]) * k, p[1] + (q[1] - p[1]) * k]; };
  if (old.length && lane.length) {
    const lines = old.map(w => w.p), others = ways.filter(w => !old.includes(w)), fresh = [];
    for (const w of old) { let run = []; const flush = on => { if (run.length > 1) fresh.push(on ? { ...w, ln: 1, hw: LANE / 2 + EDGE, p: run } : { ...w, p: run }); }; const f = []; for (let i = 1; i < w.p.length; i++) { const a = w.p[i - 1], b = w.p[i]; f.push(a); const cuts = [W, E].filter(x => a[0] < x && b[0] > x).map(x => [x, a[1] + (b[1] - a[1]) * (x - a[0]) / (b[0] - a[0])]); const parts = [a, ...cuts, b]; for (let k = 1; k < parts.length; k++) f.push(...resample([parts[k - 1], parts[k]], 6).slice(1)); }
      f.push(w.p.at(-1)); let on = null; for (const p of f) { const now = p[0] >= W && p[0] <= E, edge = p[0] === W || p[0] === E, q = now ? moved(p) : p; if (on === null) on = now && !edge; if (edge && run.length) { run.push(q); flush(on); run = [q]; on = !on; continue; } if (edge) on = p[0] === W; run.push(q); } flush(on); }
    for (const w of others) for (const end of [0, 1]) { const p = end ? w.p.at(-1) : w.p[0], before = end ? w.p.at(-2) : w.p[1]; if (!in1(p) || !lines.some(l => lineDist(p, l) < 1)) continue; const q = moved(p); if (dist(p, q) < 0.6) continue; if (dist(before, q) < dist(before, p)) { if (end) w.p[w.p.length - 1] = q; else w.p[0] = q; } else if (end) w.p.push(q); else w.p.unshift(q); }
    ways = [...others, ...fresh]; buses = buses.flatMap(b => { if (!toTown(b) || !b.p.some(in1)) return [b]; const out = []; let run = []; for (const p of resample(b.p, 4)) if (in1(p)) { if (run.length > 1) out.push({ ...b, p: run }); run = []; } else run.push(p); if (run.length > 1) out.push({ ...b, p: run }); return out; });
    console.log('road works', fresh.map(w => w.ln + ':' + Math.round(len(w.p))).join(' '));
  }
}
const strips = join([...ways, ...buses]), meeting = [];

// Squeezed to half size, roads that run side by side overlap. Push them apart until the two directions, the bus
// lanes and the bus stations between them each have their own space.
const SAY = { 'Mwenge bus old station': 'Mwenge', 'Tegeta kwa ndevu': 'Tegeta Kwa Ndevu', Skanskaa: 'Skanska', 'Ubalozi Kituoni': 'Ubalozi', 'Kituoni cha Selander darajani': 'Selander', Corner: 'Kona', Butcher: 'Bucha', Korogwe: 'Kimara Korogwe', 'Ubungo maji Terminal': 'Ubungo Maji', 'Morocco Bus Stand': 'Morocco' };
// Station names from DART's own lists, by place, because the open map has none there or another one.
const CALLED = [[39.28202, -6.84893, 'Jitegemee'], [39.28362, -6.84403, 'Polisi Ufundi'], [39.28563, -6.83804, 'Mivinjeni'], [39.28643, -6.83209, 'Bendera Tatu'], [39.28509, -6.83058, 'Bandari'], [39.23546, -6.79946, 'Manzese'],
  [39.27023, -6.91349, 'Zakhem'], [39.26975, -6.90736, 'Maturubai'], [39.26937, -6.90240, 'Kizuiani'], [39.26791, -6.89588, 'Mbagala Sabasaba'], [39.26808, -6.89142, 'Mission'], [39.26859, -6.88420, 'Mtoni Mtongani'], [39.27065, -6.87610, 'Msikitini'], [39.27447, -6.86918, 'Kwa Aziz Ali']];   // the last three go against the open map
// Likely, but nobody has confirmed them. To undo one, take its line out. No name: there is no station there.
const LIKELY = [[39.25586, -6.81043], [39.27717, -6.85061, 'JKT Mgulani'], [39.27347, -6.84533, 'DUCE'], [39.27211, -6.83855], [39.26074, -6.82365], [39.25462, -6.81309], [39.26783, -6.83022], [39.2672, -6.8289], [39.27789, -6.86071], [39.17260, -6.78718], [39.26415, -6.80969], [39.2639, -6.8253, 'Ilala Boma'], [39.25804, -6.82174, 'Msimbazi Center'], [39.25633, -6.80955, 'Magomeni Mikumi'], [39.2703, -6.8351, 'VETA'], [39.2804, -6.8184, 'Peacock'], [39.28180, -6.81471, 'CBE'], [39.28294, -6.81368], [39.28382, -6.81290], [39.2781, -6.8286, 'Kamata'], [39.25081, -6.84151, 'Sigara'], [39.24930, -6.83081, 'Buguruni Malapa']];
const LAST = P([39.1652, 0])[0];   // the bus lanes go on to Mbezi, the stations end at Kimara Mwisho
const stations = town.stations.map(s => { const [ux, uy] = turned(s[3], s[4]), [x, y] = T([s[1], s[2]]); return { n: SAY[s[0]] || s[0], x, y, ux, uy, w: Math.max(9, s[5] / 10 * SCALE), d: 1.5 }; })
  .filter(s => fromSpine([s.x, s.y]) < FAR && strips.some(b => { if (b.c !== 'busway') return false; const [d, v] = nearestOn([s.x, s.y], b.p); return d < 7 || d < 16 && Math.abs(v[0] * s.ux + v[1] * s.uy) > 0.95; }));
{
  // The source has few of the newer stations. Where a long stretch of bus lane has none, put one in, with the name of the bus stop there.
  const lanes = strips.filter(s => s.c === 'busway'), before = stations.length, taken = new Set(stations.map(s => s.n)), called = town.stops.map(s => ({ n: SAY[s[0]] || s[0].replace(/ ?(bus|brt|daladala)? ?(stop|stand|station|terminal)$/i, '').replace(/ (bus station|station) and.*$/i, '').trim(), p: T([s[1], s[2]]) })).filter(s => !/^(buses going|taxi|uda$|bus$|dullah stationery)/i.test(s.n));
  for (const s of lanes) {
    const f = resample(s.p, 5), good = f.map((p, i) => { const t = along(f, i), other = lanes.some(o => { if (o === s) return false; const [d, v] = nearestOn(p, o.p); return d < 12 && v[0] * t[0] + v[1] * t[1] < -0.9; });
      return other && !strips.some(o => { if (o.c === 'busway') return false; const [d, v] = nearestOn(p, o.p); return d < 15 && (Math.abs(v[0] * t[0] + v[1] * t[1]) < 0.9 || /link/.test(o.c)); }) && !spans.some(o => lineDist(p, o.p) < 45); });
    for (let i = 4; i < f.length - 4; i++) {
      if (!good.slice(i - 4, i + 5).every(Boolean) || f[i][0] < LAST || fromSpine(f[i]) > FAR || stations.some(z => dist([z.x, z.y], f[i]) < 215)) continue;
      // the nearest named stop a little further on decides the exact place
      let pick = i, name = ''; let low = 95; for (let k = i; k < Math.min(f.length - 4, i + 24); k++) if (good.slice(k - 4, k + 5).every(Boolean)) for (const c of called) if (c.n && !taken.has(c.n)) { const d = dist(c.p, f[k]); if (d < low) { low = d; pick = k; name = c.n; } }
      if (!name && strips.some(o => PHASE4.test(o.n) && lineDist(f[i], o.p) < 20)) continue;   // nobody has published where these stations are: only at a bus stop with a name
      const t = along(f, pick); taken.add(name); stations.push({ n: name.slice(0, 22), x: f[pick][0], y: f[pick][1], ux: t[0], uy: t[1], w: 13, d: 1.5 });
    }
  }
  for (const [x, y, n] of [...CALLED, ...LIKELY]) { const p = P([x, y]); let k = -1; stations.forEach((z, i) => { const d = dist([z.x, z.y], p); if (d < 30 && (k < 0 || d < dist([stations[k].x, stations[k].y], p))) k = i; }); if (k < 0) continue; if (n) stations[k].n = n; else stations.splice(k, 1); }
  console.log('stations added', stations.length - before, stations.slice(before).map(z => z.n || '?').join(', '));
}
{
  const G = 24, grid = new Map(), cellOf = p => Math.floor(p[0] / G) + ',' + Math.floor(p[1] / G), big = strips.filter(s => s.p.length > 1);
  for (const s of big) {
    s.f = resample(s.p, 7); s.o = s.f; s.dir = s.f.map((_, i) => { let x = 0, y = 0; for (let k = -1; k <= 1; k++) if (s.f[i + k]) { const t = along(s.f, i + k); x += t[0]; y += t[1]; } const l = hyp(x, y) || 1; return [x / l, y / l]; }); s.m = s.f.map(() => 0);
    s.ends = [s.p[0], s.p.at(-1)].filter(p => strips.some(o => o !== s && lineDist(p, o.p) < 0.8));
  }
  // which floor each piece is on, and where streets really meet: both are read before anything moves. A bus lane is on the floor of the road round it.
  const meets = new Map(); for (const s of big) { s.floor = s.f.map((p, i) => Math.max(0, ...spans.filter(q => q.n === s.n && q.c === s.c && (([d, v]) => d < 0.8 && Math.abs(v[0] * s.dir[i][0] + v[1] * s.dir[i][1]) > 0.9)(nearestOn(p, q.p))).map(q => q.floor))); for (const p of s.p) { const k = key(p), l = meets.get(k) || meets.set(k, []).get(k); if (!l.some(q => q[0] === s)) l.push([s, p]); } }
  for (const s of big) if (s.c === 'busway') s.floor = s.f.map((p, i) => Math.max(0, ...spans.filter(q => /trunk|primary/.test(q.c) && !/link/.test(q.c) && (([d, v]) => d < 13 && Math.abs(v[0] * s.dir[i][0] + v[1] * s.dir[i][1]) > 0.95)(nearestOn(p, q.p))).map(q => q.floor)));
  for (const s of big) s.deck = s.floor.some(v => v);   // slip roads beside a flyover need their own space too
  for (const l of meets.values()) if (l.length > 1) meeting.push(l.map(([s, p]) => [s, s.f.reduce((b, q, i) => dist(q, p) < dist(s.f[b], p) ? i : b, 0)]));
  for (let turnNo = 0; turnNo < 90; turnNo++) {
    grid.clear(); for (const s of big) s.f.forEach((p, i) => { const k = cellOf(p), c = grid.get(k) || grid.set(k, new Map()).get(k); (c.get(s) || c.set(s, []).get(s)).push(i); });
    let worst = 0; const moves = big.map(s => s.f.map((p, i) => {
      const link = s.c.endsWith('_link'), deck = s.deck; const t = s.dir[i], seen = new Map(), x = Math.floor(p[0] / G), y = Math.floor(p[1] / G); let mv = 0;
      for (let a = -1; a < 2; a++) for (let b = -1; b < 2; b++) for (const [o, l] of grid.get(x + a + ',' + (y + b)) || []) if (o !== s && !(link && !o.deck) && !(o.c.endsWith('_link') && !deck) && !(minor(s.c) && minor(o.c))) seen.set(o, [...(seen.get(o) || []), ...l]);
      for (const [o, l] of seen) {
        let k = l[0]; for (const j of l) if (dist(o.f[j], p) < dist(o.f[k], p)) k = j; const u = o.dir[k], dot = u[0] * t[0] + u[1] * t[1]; if (Math.abs(dot) < 0.85 || k === 0 || k === o.f.length - 1) continue;
        // which side the other road is on comes from the real map, so roads never change places. Positive: on our right.
        const bus = s.c === 'busway' && o.c === 'busway', apart = (a, b) => -(b[0] - a[0]) * t[1] + (b[1] - a[1]) * t[0], was = apart(s.o[i], o.o[k]), side = was >= 0 ? 1 : -1, d = apart(p, o.f[k]) * side; if (Math.abs(was) < 0.15) continue;
        let need = s.hw + o.hw + (s.c === 'busway' || o.c === 'busway' ? BESIDE_BUS : s.one && o.one && dot < 0 ? Math.max(MEDIAN[0], Math.min(MEDIAN[1], Math.abs(was) / SCALE - s.hw - o.hw)) : 0.8);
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
  for (const s of big) { s.p = s.full = s.f; s.real = s.o; for (const k of ['f', 'o', 'dir', 'm', 'ends']) delete s[k]; }
  // a station stands exactly between its two bus lanes
  for (const z of stations) {
    const side = [1, -1].map(e => { let m = 12, r; for (const b of strips) if (b.c === 'busway') { const [d, v] = nearestOn([z.x, z.y], b.p); if (d < m && (v[0] * z.ux + v[1] * z.uy) * e > 0.8) { m = d; r = v; } } if (!r) return null; const u = (z.x - r[2][0]) * r[0] + (z.y - r[2][1]) * r[1]; return [r[2][0] + r[0] * u, r[2][1] + r[1] * u, r[0] * e, r[1] * e]; });
    z.gap = side[0] && side[1] ? dist(side[0], side[1]) : 0; if (!z.gap) continue; z.x = (side[0][0] + side[1][0]) / 2; z.y = (side[0][1] + side[1][1]) / 2; const l = hyp(side[0][2] + side[1][2], side[0][3] + side[1][3]); z.ux = (side[0][2] + side[1][2]) / l; z.uy = (side[0][3] + side[1][3]) / l; z.d = Math.min(1.7, z.gap / 2 - HALF.busway - 0.05);
  }
  console.log('stations', stations.map(z => (z.n || '?') + ' ' + z.gap.toFixed(1)).join(', '));
}
{
  // the suggested route should follow the correct (left) side, not the bus lane in the middle
  for (const r of routes) {
    const f = resample(r.p, 6), snap = f.map((p, i) => {
      const a = f[Math.max(0, i - 2)], b = f[Math.min(f.length - 1, i + 2)], L = dist(a, b) || 1, t = [(b[0] - a[0]) / L, (b[1] - a[1]) / L]; let best = 24, q = p;
      // the route was found on the real streets, so look up which street this is and where that street went: on a slip road, not on the flyover beside it
      let low = 1.5; for (const s of strips) if (s.real && s.c !== 'busway') for (let k = 1; k < s.real.length; k++) { const a = s.real[k - 1], b = s.real[k]; if (Math.abs(a[0] - p[0]) > 12 || Math.abs(a[1] - p[1]) > 12) continue; const d = segDist(p, a, b), L = dist(a, b) || 1, dot = ((b[0] - a[0]) * t[0] + (b[1] - a[1]) * t[1]) / L; if ((s.one ? dot : Math.abs(dot)) < 0.6 || d >= low) continue; low = d; const u = Math.max(0, Math.min(1, ((p[0] - a[0]) * (b[0] - a[0]) + (p[1] - a[1]) * (b[1] - a[1])) / L / L)), e = s.full[k - 1], f = s.full[k]; q = [e[0] + (f[0] - e[0]) * u, e[1] + (f[1] - e[1]) * u]; }
      if (low < 1.5) return q;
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
const MONUMENTS = [['landmark_askari', [39.28956, -6.81663]], ['landmark_clocktower', [39.28325, -6.82148]]].filter(([, p]) => fromSpine(P(p)) < 190).map(([n, p]) => {
  let q = P(p), c = null; for (const s of strips) if (s.c !== 'busway') for (let i = 0; i < s.p.length; i++) for (let j = i + 3; j < Math.min(s.p.length, i + 40); j++) if (dist(s.p[i], s.p[j]) < 1 && dist(s.p[i], q) < 40) { const l = s.p.slice(i, j), m = [l.reduce((a, v) => a + v[0], 0) / l.length, l.reduce((a, v) => a + v[1], 0) / l.length]; if (!c || dist(m, q) < dist(c, q)) c = m; }
  if (c) q = c; else console.log('no island at', n); return { n, p: q };
});
for (const { p: c } of MONUMENTS) for (const s of strips) if (s.p.some(p => dist(p, c) < 16) || lineDist(c, s.p) < 9) {
  s.p = s.p.flatMap((p, i) => i && Math.min(dist(p, c), dist(s.p[i - 1], c)) < 24 ? resample([s.p[i - 1], p], 1.5).slice(1) : [p]).map(p => { const d = dist(p, c), r = 9; return d < r && d > 0.01 ? [c[0] + (p[0] - c[0]) / d * r, c[1] + (p[1] - c[1]) / d * r] : p; });
  s.p = s.p.filter((p, i) => !i || dist(p, s.p[i - 1]) > 0.05);
}
for (const s of strips) s.p = rdp(s.p, 0.2);
for (const r of routes) for (const { p: c } of MONUMENTS) r.p = r.p.map(p => { const d = dist(p, c); return d < 9 && d > 0.01 ? [c[0] + (p[0] - c[0]) / d * 9, c[1] + (p[1] - c[1]) / d * 9] : p; });

const CELL = 24, segs = new Map(), blds = new Map(), cellKey = (i, j) => (i + 1e5) * 2e5 + j + 1e5, cell = (x, y) => cellKey(Math.floor(x / CELL), Math.floor(y / CELL));
const put = (m, x, y, v) => { const k = cell(x, y); (m.get(k) || m.set(k, new Set()).get(k)).add(v); };
for (const s of strips) for (let i = 1; i < s.p.length; i++) { const g = [s.p[i - 1], s.p[i], s.hw, s]; for (const q of resample([g[0], g[1]], 8)) put(segs, q[0], q[1], g); }
const around = (m, x, y, far = 1) => { const o = new Set(), cx = Math.floor(x / CELL), cy = Math.floor(y / CELL); for (let i = -far; i <= far; i++) for (let j = -far; j <= far; j++) { const c = m.get(cellKey(cx + i, cy + j)); if (c) for (const v of c) o.add(v); } return o; };
const road1 = p => { let m = 99, r = null; for (const g of around(segs, p[0], p[1])) { const d = segDist(p, g[0], g[1]) - g[2]; if (d < m) m = d, r = g; } return [m, r]; }, roadGap = p => road1(p)[0];
// A platform is straight and its road may bend, and side streets pass its ends: move, turn or shorten each one until no part of it lies on a road.
for (const z of stations) if (z.gap) {
  let best = null; const half = z.w, reach = half + 8;
  for (let d = z.d; d > 0.75; d -= 0.1) for (const from of [0, -8, 8]) for (let turn = -4; turn <= 4; turn++) for (let off = -0.8; off < 0.9; off += 0.2) {
    const a = turn * Math.PI / 360, ux = z.ux * Math.cos(a) - z.uy * Math.sin(a), uy = z.uy * Math.cos(a) + z.ux * Math.sin(a), at = s => [z.x + ux * s - uy * off, z.y + uy * s + ux * off], clear = s => { const [x, y] = at(s); return [-d, 0, d].every(b => roadGap([x - uy * b, y + ux * b]) > 0.02); };
    if (!clear(from)) continue; let lo = from, hi = from; while (hi < reach && clear(hi + 0.5)) hi += 0.5; while (lo > -reach && clear(lo - 0.5)) lo -= 0.5;
    const w = (hi - lo) / 2, score = Math.min(w, half) - (z.d - d) * 12 - Math.abs(off) - Math.abs(turn) * 0.2 - Math.abs(from) * 0.2; if (w >= 6 && (!best || score > best.score)) best = { score, w: Math.min(w, half), p: at(lo + Math.max(Math.min(w, half), Math.min(2 * w - Math.min(w, half), -lo))), ux, uy, d };
  }
  if (!best) { console.log('no room for station', z.n || '?', Math.round(z.x), Math.round(z.y)); z.gap = 0; continue; }
  if (best.w < half - 3 || z.d - best.d > 0.3) console.log('station', z.n || '?', 'made smaller:', half.toFixed(0), 'to', best.w.toFixed(0), 'long,', z.d.toFixed(1), 'to', best.d.toFixed(1), 'wide (half)');
  [z.x, z.y] = best.p; z.ux = best.ux; z.uy = best.uy; z.w = best.w; z.d = best.d;
}
const inPoly = (p, g) => { let c = false; for (let i = 0, j = g.length - 1; i < g.length; j = i++) if ((g[i][1] > p[1]) !== (g[j][1] > p[1]) && p[0] < (g[j][0] - g[i][0]) * (p[1] - g[i][1]) / (g[j][1] - g[i][1]) + g[i][0]) c = !c; return c; };

// ---- the real coastline, kept off the widened roads ----------------------------------------------------
const EDGES = [0, 1].flatMap(i => [[i, 1, Math.min(...spine.map(p => p[i])) - 900], [i, -1, -Math.max(...spine.map(p => p[i])) - 900]]);
const cut = (l, [i, k, min]) => l.flatMap((p, n) => { const q = l[(n + 1) % l.length], a = p[i] * k - min, b = q[i] * k - min, m = a / (a - b), x = [p[0] + (q[0] - p[0]) * m, p[1] + (q[1] - p[1]) * m]; return a >= 0 ? b >= 0 ? [p] : [p, x] : b >= 0 ? [x] : []; });
let shore = EDGES.reduce(cut, town.sea[0].map(T)); if (shore.length < 3) shore = [[1e5, 1e5], [1e5 + 9, 1e5], [1e5, 1e5 + 9]]; shore = resample([...shore, shore[0]], 6).slice(0, -1);
for (let k = 0; k < 6; k++) shore = shore.map(p => { const [g, r] = road1(p); if (g > 3.5 || !r) return p; const [, v] = nearestOn(p, [r[0], r[1]]), s = -(p[0] - v[2][0]) * v[1] + (p[1] - v[2][1]) * v[0]; return [p[0] - v[1] * Math.sign(s || 1) * (3.8 - g), p[1] + v[0] * Math.sign(s || 1) * (3.8 - g)]; });
const water = [rdp(shore, 1)], wetCells = new Map(), beach = new Set(); for (const p of resample([...water[0], water[0][0]], 8)) for (let i = -1; i < 2; i++) for (let j = -1; j < 2; j++) beach.add(cell(p[0] + i * CELL, p[1] + j * CELL));
// is it sea? Away from the beach the answer is the same for a whole square
const wet = p => { const k = cell(p[0], p[1]); if (beach.has(k)) return inPoly(p, water[0]); if (!wetCells.has(k)) wetCells.set(k, inPoly(p, water[0])); return wetCells.get(k); };
{ let n = 0; for (const s of strips) for (const p of resample(s.p, 5)) if (wet(p)) n++; console.log('shore points', water[0].length, 'road points in water', n); }

// ---- hills: the real height of the ground, on a grid ------------------------------------------------------
// Heights keep their real size while distances are halved, so slopes are twice as steep as in life. That makes Dar's long, gentle hills something you feel.
const GROUND = 32, ground = (() => {
  const src = read('data/dar-heights.json'), real = p => { const x = (p[0] / KX + LON0 - src.west) * 111320 * Math.cos(LAT0 * Math.PI / 180) / src.step, y = (-p[1] / KY + LAT0 - src.south) * 110574 / src.step, n = src.across, m = src.heights.length / n, i = Math.max(0, Math.min(n - 2, Math.floor(x))), j = Math.max(0, Math.min(m - 2, Math.floor(y))), u = Math.max(0, Math.min(1, x - i)), v = Math.max(0, Math.min(1, y - j)), h = (a, b) => src.heights[(j + b) * n + i + a] / 10; return (h(0, 0) * (1 - u) + h(1, 0) * u) * (1 - v) + (h(0, 1) * (1 - u) + h(1, 1) * u) * v; };
  let x0 = 1e9, y0 = 1e9, x1 = -1e9, y1 = -1e9; for (const s of strips) for (const p of s.p) { x0 = Math.min(x0, p[0]); y0 = Math.min(y0, p[1]); x1 = Math.max(x1, p[0]); y1 = Math.max(y1, p[1]); }
  x0 = Math.floor(x0 / GROUND - 13) * GROUND; y0 = Math.floor(y0 / GROUND - 13) * GROUND; const cols = Math.ceil((x1 - x0) / GROUND) + 14, rows = Math.ceil((y1 - y0) / GROUND) + 14, edge = resample([...water[0], water[0][0]], 12), B = 320, near = new Map(); for (const q of edge) { const k = Math.floor(q[0] / B) + ',' + Math.floor(q[1] / B); (near.get(k) || near.set(k, []).get(k)).push(q); }
  const h = []; for (let j = 0; j < rows; j++) for (let i = 0; i < cols; i++) {
    const p = [x0 + i * GROUND, y0 + j * GROUND]; let d = B; for (let a = -1; a < 2; a++) for (let b = -1; b < 2; b++) for (const q of near.get(Math.floor(p[0] / B) + a + ',' + (Math.floor(p[1] / B) + b)) || []) d = Math.min(d, dist(p, q));
    h.push(Math.round(100 * (d < 60 && wet(p) ? 0 : d >= B ? wet(p) ? 0 : Math.max(0, real(p)) : wet(p) ? 0 : Math.max(0, Math.min(real(p), (d - 46) * 0.07))))); // down to the sea at the shore
  }
  // no slope steeper than a loaded daladala can climb: what is too steep gives a little on both sides
  const most = 7 * GROUND; for (let turn = 0; turn < 60; turn++) for (const by of [1, cols]) for (let k = 0; k + by < h.length; k++) { if (by === 1 && k % cols === cols - 1) continue; const more = Math.abs(h[k + by] - h[k]) - most; if (more <= 0) continue; const up = h[k + by] > h[k] ? k + by : k, low = up === k ? k + by : k; if (h[low] === 0) h[up] -= more; else { h[up] -= more / 2; h[low] += more / 2; } }
  return { x: x0, y: y0, step: GROUND, cols, rows, h: h.map(Math.round) };
})();
// the same two triangles in each square as World.Ground
const heightAt = p => { const g = ground, x = Math.max(0, Math.min(g.cols - 1.001, (p[0] - g.x) / g.step)), y = Math.max(0, Math.min(g.rows - 1.001, (p[1] - g.y) / g.step)), i = Math.floor(x), j = Math.floor(y), u = x - i, v = y - j, k = j * g.cols + i, a = g.h[k], b = g.h[k + 1], c = g.h[k + g.cols], d = g.h[k + g.cols + 1]; return (u + v < 1 ? a + (b - a) * u + (c - a) * v : d + (c - d) * (1 - u) + (b - d) * (1 - v)) / 100; };

// ---- bridges: how high each road runs above the ground --------------------------------------------------
// A road that crosses another on a higher floor climbs over it, and what is joined to it climbs along. Small culverts stay flat.
const FLOOR = 5.8, RAMP = 0.085;
// Rivers. Where a race crosses one on a real bridge, the road rises a little so that the water passes under it. Longitude, latitude, name on the sign.
const rivers = town.rivers.map(([n, big, l]) => ({ n, hw: /Msimbazi|Kizinga/.test(n) ? 3.6 : big ? 2.1 : 1.2, p: Array.from({ length: l.length / 2 }, (_, i) => T([l[2 * i], l[2 * i + 1]])) })).filter(r => r.p.some(p => fromSpine(p) < 190));
const CROSSINGS = [[39.28138, -6.79621, 'Selander Bridge'], [39.2653, -6.8106, 'Mto Msimbazi'], [39.2704, -6.8126, ''], [39.2557, -6.8184, 'Mto Msimbazi'], [39.2691, -6.8817, 'Mto Kizinga'], [39.2689, -6.8829, 'Mto Kizinga'], [39.2167, -6.7360, 'Lugalo'], [39.2262, -6.7602, 'Mlalakuwa'], [39.2405, -6.7475, 'Mlalakuwa'], [39.2283, -6.8212, 'Mto Tenge'], [39.2398, -6.8178, 'Mto Kibangu'], [39.23241, -6.72758, 'Malecela Bridge'], [39.2291, -6.7119, ''], [39.2197, -6.7017, 'Africana Bridge'], [39.2093, -6.7104, ''], [39.2428, -6.7900, "Mto Ng'ombe"], [39.2365, -6.8295, 'Mto Msimbazi']].map(([x, y, n]) => ({ n, p: P([x, y]), at: [] }));
{
  const all = strips.filter(s => s.full), info = new Map(all.map(s => { const f = resample(s.p, 6), S = [0]; for (let i = 1; i < f.length; i++) S.push(S[i - 1] + dist(f[i - 1], f[i])); return [s, { f, S, h: f.map(() => 0), links: f.map(() => []), floor: f.map(p => { let b = 0; for (let i = 0; i < s.full.length; i++) if (dist(s.full[i], p) < dist(s.full[b], p)) b = i; return s.floor[b]; }) }]; }));
  const spot = (s, p) => { const f = info.get(s).f; let b = 0; for (let i = 0; i < f.length; i++) if (dist(f[i], p) < dist(f[b], p)) b = i; return b; };
  for (const l of meeting) { const at = l.filter(([s]) => info.has(s)).map(([s, i]) => [s, spot(s, s.full[i])]); for (const a of at) for (const b of at) if (a !== b) info.get(a[0]).links[a[1]].push(b); }
  // a road that must be this high here pulls everything joined to it up, less and less with distance
  const raise = (s, at, need) => { const D = need * 1.5 / RAMP, best = new Map(), open = new Heap(); open.push([s, at], 0); while (open.a.length) { const [d, [r, i]] = open.pop(), q = info.get(r), seen = best.get(r) || best.set(r, new Set()).get(r); if (seen.has(i)) continue; seen.add(i); const t = Math.max(0, d - 5) / D; if (t >= 1) continue; q.h[i] = Math.max(q.h[i], need * (1 - t * t * (3 - 2 * t))); for (const k of [i - 1, i + 1]) if (q.f[k]) open.push([r, k], d + dist(q.f[k], q.f[i])); for (const b of q.links[i]) open.push(b, d + 0.1); } };
  const inside = (a, b, c, d) => { const x = (p, q, r) => (q[0] - p[0]) * (r[1] - p[1]) - (q[1] - p[1]) * (r[0] - p[0]); return x(a, b, c) * x(a, b, d) < 0 && x(c, d, a) * x(c, d, b) < 0; };
  for (const level of [1, 2]) {
    const need = []; for (const s of all) { const q = info.get(s); if (!q.floor.includes(level)) continue; const box = [Math.min(...q.f.map(p => p[0])), Math.min(...q.f.map(p => p[1])), Math.max(...q.f.map(p => p[0])), Math.max(...q.f.map(p => p[1]))];
      for (const o of all) if (o !== s) { const e = info.get(o); if (!e.f.some(p => p[0] > box[0] - 8 && p[0] < box[2] + 8 && p[1] > box[1] - 8 && p[1] < box[3] + 8)) continue;
        for (let i = 1; i < q.f.length; i++) if (q.floor[i] === level || q.floor[i - 1] === level) for (let j = 1; j < e.f.length; j++) if (Math.max(e.floor[j], e.floor[j - 1]) < level && inside(q.f[i - 1], q.f[i], e.f[j - 1], e.f[j])) {
          if (/service|residential|unclassified/.test(o.c) || o.n && o.n === s.n && level === 1) continue; const top = Math.max(e.h[j], e.h[j - 1]) + FLOOR; for (const w of [-1, 1]) for (let k = w < 0 ? i - 1 : i; q.f[k] && lineDist(q.f[k], e.f.slice(Math.max(0, j - 6), j + 6)) < s.hw + o.hw + 1; k += w) need.push([s, k, top]); need.push([s, i, top], [s, i - 1, top]); console.log('floor', level, s.n || s.c, 'over', o.n || o.c, 'at', q.f[i].map(Math.round).join(), 'up', top.toFixed(1));
        } }
      if (level === 1 && / Bridge$/.test(s.n)) { const w = q.f.map((p, i) => wet(p) ? i : -1).filter(i => i >= 0); if (w.length > 8) for (const i of w) need.push([s, i, s.n === 'Nyerere Bridge' ? 7 : s.n === 'Tanzanite Bridge' ? 4.4 : 3]); } }
    if (level === 1) for (const c of CROSSINGS) for (const s of all) { const q = info.get(s); for (let i = 1; i < q.f.length; i++) { if (dist(q.f[i], c.p) > 42) continue; for (const v of rivers) for (let j = 1; j < v.p.length; j++) if (inside(q.f[i - 1], q.f[i], v.p[j - 1], v.p[j])) { for (let k = 0; k < q.f.length; k++) if (dist(q.f[k], q.f[i]) < 40 && lineDist(q.f[k], v.p) < v.hw + 4) need.push([s, k, 1.8]); need.push([s, i, 1.8], [s, i - 1, 1.8]); c.at.push([s, q.f[i]]); } } }
    for (const [s, i, h] of need.sort((a, b) => b[2] - a[2])) if (info.get(s).h[i] < h - 0.05) raise(s, i, h);
  }
  // where a raised road is still beside one it has left: is there room?
  for (const s of all) { const q = info.get(s); if (!q.h.some(h => h > 0.02)) continue; s.lift = p => { const v = q.f.reduce((b, r, i) => dist(r, p) < dist(q.f[b], p) ? i : b, 0); let best = 1e9, h = 0; for (const i of [v, v + 1]) if (i > 0 && q.f[i]) { const d = segDist(p, q.f[i - 1], q.f[i]); if (d < best) { best = d; const l = dist(q.f[i - 1], q.f[i]) || 1, t = Math.max(0, Math.min(1, ((p[0] - q.f[i - 1][0]) * (q.f[i][0] - q.f[i - 1][0]) + (p[1] - q.f[i - 1][1]) * (q.f[i][1] - q.f[i - 1][1])) / l / l)); h = q.h[i - 1] + (q.h[i] - q.h[i - 1]) * t; } } return h; };
    // short pieces where the road climbs, so that the climb is smooth
    s.high = []; for (let i = 0; i < s.p.length; i++) { if (i) { const a = s.p[i - 1], b = s.p[i], n = Math.ceil(dist(a, b) / 6), mid = Array.from({ length: n - 1 }, (_, k) => [a[0] + (b[0] - a[0]) * (k + 1) / n, a[1] + (b[1] - a[1]) * (k + 1) / n]); if (s.lift(a) > 0.02 || s.lift(b) > 0.02 || mid.some(p => s.lift(p) > 0.02)) s.high.push(...mid); } s.high.push(s.p[i]); }
    for (const o of all) if (o !== s) { const e = info.get(o); let bad = 0, at; q.f.forEach((p, i) => { if (q.h[i] < 0.4) return; e.f.forEach((r, j) => { const gap = dist(p, r) - s.hw - o.hw; if (gap < -0.3 && Math.abs(q.h[i] - e.h[j]) > 0.4 && Math.abs(q.h[i] - e.h[j]) < 4.4 && gap < bad) { bad = gap; at = [...p.map(Math.round), q.h[i].toFixed(1), e.h[j].toFixed(1)]; } }); }); if (bad) console.log('tight', s.n || s.c, o.n || o.c, bad.toFixed(1), at.join()); }
    console.log('raised', s.n || s.c, Math.max(...q.h).toFixed(1), 'm', q.h.filter(h => h > 0.02).length * 6, 'long');
  }
  for (const r of routes) { let up = 0, down = 0, steep = 0; const f = resample(r.p, 20), z = f.map(heightAt); for (let i = 1; i < z.length; i++) { const d = z[i] - z[i - 1]; if (d > 0) up += d; else down -= d; steep = Math.max(steep, Math.abs(d) / 20); } console.log('hills', r.name, 'up', Math.round(up), 'down', Math.round(down), 'steepest', (steep * 100).toFixed(1) + '%'); }
}

console.log('river bridges', CROSSINGS.filter(c => c.at.length).map(c => (c.n || '?') + ' ' + c.at.length).join(', '), '| none:', CROSSINGS.filter(c => !c.at.length && fromSpine(c.p) < 60).map(c => c.n || '?').join(', '));
const onBridge = p => strips.some(s => s.high && lineDist(p, s.p) < s.hw + 3 && s.lift(p) > 0.05);

// the lanes that are dug up, on the left of the lane that carries the traffic now
const TORN = 3 * LANE / 2, torn = strips.filter(s => s.n === 'Morogoro Road' && s.c === 'trunk' && s.ln === 1).map(s => { const f = resample(s.p, 5), k = Math.round(TAPER / 5); return offset(f.slice(k, -k), -(s.hw + 1.2 + TORN)); }).filter(l => l.length > 3);
// places where nothing can be built: water, and the road works
const riverCells = new Map(); for (const r of rivers) for (const p of resample(r.p, 3)) put(riverCells, p[0], p[1], [p, r.hw]); for (const l of torn) for (const p of resample(l, 3)) put(riverCells, p[0], p[1], [p, TORN + 0.5]);
const spots = CROSSINGS.flatMap(c => c.at.map(q => q[1])); for (const s of strips) if (s.lift) for (const p of resample(s.p, 3)) if (spots.some(q => dist(p, q) < 75) && s.lift(p) > 0.02) put(riverCells, p[0], p[1], [p, s.hw + 2.6]);   // no house squeezed against a bridge
const soaked = p => { for (const [q, w] of around(riverCells, p[0], p[1])) if (dist(p, q) < w + 1) return true; return wet(p); };

// ---- traffic lights --------------------------------------------------------------------------------------
// Only where the open map has them. The one exception is Kilwa Road: TANROADS (11 September 2024) says its mwendokasi has them at the junctions and at both ends of every station,
// for people who cross to it, and the open map does not show those yet. To add a junction, put its place in TOLD_LIGHTS: [[39.2434, -6.8335]]. A light: junction, strip, which way its traffic goes (1 along the
// strip, -1 against it), metres along the strip to the stop line, group (0 the main road, 1 the road across, 2 a crossing for people), and how far to the side its pole stands.
const TOLD_LIGHTS = [].map(P), lights = [];
{
  const ground = (s, p) => !s.lift || s.lift(p) < 0.3, street = s => !/link|service|busway/.test(s.c), near = p => fromSpine(p) < 70;
  const lines = strips.map(s => { const p = (s.high || s.p).map(q => [Math.round(q[0] * 10) / 10, Math.round(q[1] * 10) / 10]), S = [0]; for (let i = 1; i < p.length; i++) S.push(S[i - 1] + dist(p[i - 1], p[i])); return { s, p, S, len: S.at(-1) }; });
  // every place where two roads cross on the ground
  const meet = [], slips = []; for (let i = 0; i < lines.length; i++) if (lines[i].s.c !== 'service') for (let j = i + 1; j < lines.length; j++) if (lines[j].s.c !== 'service') {
    const a = lines[i], b = lines[j]; if (a.s.c === 'busway' && b.s.c === 'busway' || minor(a.s.c) && minor(b.s.c)) continue; a.box ||= [0, 1].flatMap(k => [Math.min(...a.p.map(p => p[k])), Math.max(...a.p.map(p => p[k]))]); b.box ||= [0, 1].flatMap(k => [Math.min(...b.p.map(p => p[k])), Math.max(...b.p.map(p => p[k]))]);
    if (a.box[0] > b.box[1] + 2 || b.box[0] > a.box[1] + 2 || a.box[2] > b.box[3] + 2 || b.box[2] > a.box[3] + 2) continue;
    for (let k = 1; k < a.p.length; k++) for (let l = 1; l < b.p.length; l++) {
      const [p, q, u, v] = [a.p[k - 1], a.p[k], b.p[l - 1], b.p[l]]; if (Math.max(p[0], q[0]) + 2 < Math.min(u[0], v[0]) || Math.max(u[0], v[0]) + 2 < Math.min(p[0], q[0]) || Math.max(p[1], q[1]) + 2 < Math.min(u[1], v[1]) || Math.max(u[1], v[1]) + 2 < Math.min(p[1], q[1])) continue;
      const A = dist(p, q), B = dist(u, v), x = (q[0] - p[0]) / A, y = (q[1] - p[1]) / A, z = (v[0] - u[0]) / B, w = (v[1] - u[1]) / B, turn = x * w - y * z; if (Math.abs(turn) < 0.5) continue;
      const m = ((u[0] - p[0]) * w - (u[1] - p[1]) * z) / turn, n = ((u[0] - p[0]) * y - (u[1] - p[1]) * x) / turn; if (m < -1.5 || m > A + 1.5 || n < -1.5 || n > B + 1.5) continue; const at = [p[0] + x * m, p[1] + y * m];
      if (near(at) && ground(a.s, at) && ground(b.s, at)) (/link/.test(a.s.c + b.s.c) ? slips : meet).push({ at, a: i, b: j, sa: a.S[k - 1] + m, sb: b.S[l - 1] + n, big: !minor(a.s.c) && !minor(b.s.c), bus: a.s.c === 'busway' || b.s.c === 'busway' });
    }
  }
  // under a flyover the roads that meet are slip roads, as at TAZARA: they count where the open map has a light and no other junction is near
  const mapped = (town.lights || []).map(T).filter(near); meet.push(...slips.filter(m => !minor(lines[m.a].s.c) && !minor(lines[m.b].s.c)).filter(m => mapped.some(p => dist(p, m.at) < 16 && !meet.some(q => dist(q.at, p) < 42))));
  const seen = [...(town.lights || []).map(T), ...TOLD_LIGHTS].filter(near).map(p => { const l = meet.map(m => [dist(m.at, p), m]).filter(([d]) => d < 42).sort((a, b) => a[0] - b[0]); const pick = l.find(([d, m]) => m.big && !m.bus && d < l[0][0] + 14) || l[0]; return pick ? pick[1].at : null; }), alone = (town.lights || []).map(T).filter((p, i) => near(p) && !meet.some(m => dist(m.at, p) < 42));
  const kilwa = strips.filter(s => s.n === 'Kilwa Road'), from = [...seen.filter(Boolean), ...meet.filter(m => m.bus && m.big && kilwa.some(s => lineDist(m.at, s.p) < 14)).map(m => m.at)], groups = [];
  for (const p of from) { const hit = groups.filter(g => g.some(q => dist(q, p) < 26)); const g = [p, ...hit.flat()]; for (const h of hit) groups.splice(groups.indexOf(h), 1); groups.push(g); }
  const add = (junction, i, dir, at, group) => {
    const { s, p, S, len } = lines[i]; if (at < 1 || at > len - 1 || lights.some(q => q.i === i && q.dir === dir && Math.abs(q.at - at) < 14)) return; let k = 1; while (k < S.length - 1 && S[k] < at) k++; const L = S[k] - S[k - 1] || 1, u = [(p[k][0] - p[k - 1][0]) / L, (p[k][1] - p[k - 1][1]) / L], c = [p[k - 1][0] + u[0] * (at - S[k - 1]), p[k - 1][1] + u[1] * (at - S[k - 1])];
    let side = 0; for (const o of [s.hw + 0.9, s.hw + 0.6, -s.hw - 0.9, -s.hw - 0.6, s.hw + 0.35, -s.hw - 0.35, s.hw + 0.2, -s.hw - 0.2]) { const q = [c[0] + u[1] * dir * o, c[1] - u[0] * dir * o]; if (roadGap(q) > (Math.abs(o) > s.hw + 0.4 ? 0.3 : 0.08) && !soaked(q)) { side = -o; break; } }   // on the left if there is room; positive is to the right of the traffic
    lights.push({ junction, i, dir, at, group, side, p: c, u: [u[0] * dir, u[1] * dir] });
  };
  let n = 0; for (const g of groups) {
    const mid = g.reduce((t, p) => [t[0] + p[0] / g.length, t[1] + p[1] / g.length], [0, 0]), all = meet.filter(m => g.some(q => dist(q, m.at) < 22) && dist(m.at, mid) < 50), all1 = all.some(m => m.big) ? all.filter(m => m.big || g.some(q => dist(q, m.at) < 8)) : all; if (!all1.length) continue;
    const arms = new Map(); for (const m of all1) for (const [i, o, at] of [[m.a, m.b, m.sa], [m.b, m.a, m.sb]]) (arms.get(i) || arms.set(i, []).get(i)).push([at, lines[o].s.hw]);
    // Where roads cross at a slant, one crossing can lie too far from the others to be found above. A stop line on it, or just past it, would keep the waiting cars in the way of the road across.
    for (const [i, l] of arms) for (let go = true; go;) { go = false; const from = Math.min(...l.map(([at, hw]) => at - Math.max(12, hw + 3.5))), to = Math.max(...l.map(([at, hw]) => at + Math.max(12, hw + 3.5)));
      for (const m of meet) if (m.big) for (const [k, o, at] of [[m.a, m.b, m.sa], [m.b, m.a, m.sb]]) if (k === i && !l.some(q => Math.abs(q[0] - at) < 0.5) && at > from - lines[o].s.hw - 6 && at < to + lines[o].s.hw + 6) { l.push([at, lines[o].s.hw]); go = true; } }
    const way = (i, at) => { const { p, S } = lines[i]; let k = 1; while (k < S.length - 1 && S[k] < at) k++; const L = S[k] - S[k - 1] || 1; return [(p[k][0] - p[k - 1][0]) / L, (p[k][1] - p[k - 1][1]) / L]; };
    const main = [...arms].filter(([i]) => lines[i].s.c !== 'busway').sort((a, b) => RANK.indexOf(lines[b[0]].s.c) - RANK.indexOf(lines[a[0]].s.c) || lines[b[0]].s.ln - lines[a[0]].s.ln)[0], axis = way(main[0], main[1][0][0]), before = lights.length;
    for (const [i, l] of arms) { const { s, len } = lines[i], t = way(i, l[0][0]), group = Math.abs(t[0] * axis[0] + t[1] * axis[1]) > 0.7 ? 0 : 1, a = Math.min(...l.map(([at, hw]) => Math.min(at - hw - 3.5, at - 12))), b = Math.max(...l.map(([at, hw]) => Math.max(at + hw + 3.5, at + 12)));
      // a road that begins inside the junction has no light: its traffic has passed one already
      const first = Math.min(...l.map(q => q[0])), last = Math.max(...l.map(q => q[0])); if (first > 13) add(n, i, 1, Math.max(3, a), group); if (!s.one && len - last > 13) add(n, i, -1, Math.min(len - 3, b), group); }
    if (!lights.slice(before).some(q => lines[q.i].s.c !== 'busway')) lights.length = before;   // only buses would wait there, for nobody
    if (lights.length > before) n++;
  }
  // people crossing: where the open map has a light away from any junction, and at the stations on Kilwa Road
  const cross = (p, u) => { let any = false; lines.forEach(({ s, p: l, S }, i) => { if (/link|service/.test(s.c) || minor(s.c)) return; for (let k = 1; k < l.length; k++) { const L = S[k] - S[k - 1] || 1, v = [(l[k][0] - l[k - 1][0]) / L, (l[k][1] - l[k - 1][1]) / L], dot = v[0] * u[0] + v[1] * u[1]; if (Math.abs(dot) < 0.9) continue; const m = ((p[0] - l[k - 1][0]) * u[0] + (p[1] - l[k - 1][1]) * u[1]) / dot; if (m < 0 || m >= L) continue; const q = [l[k - 1][0] + v[0] * m, l[k - 1][1] + v[1] * m]; if (dist(p, q) > 24 || !ground(s, q)) continue; for (const dir of s.one ? [1] : [1, -1]) { add(n, i, dir, S[k - 1] + m - dir * 2.2, 2); any = true; } } }); if (any) n++; };
  for (const p of alone) { let b; for (const { s, p: l } of lines) if (street(s) && !minor(s.c)) { const [d, v] = nearestOn(p, l); if (d < 12 && (!b || d < b[0])) b = [d, v]; } if (b) cross(p, b[1]); }
  const before = n; for (const z of stations) if (z.gap && strips.some(s => s.n === 'Kilwa Road' && lineDist([z.x, z.y], s.p) < 24)) for (const e of [-1, 1]) { const p = [z.x + z.ux * (z.w + 1.5) * e, z.y + z.uy * (z.w + 1.5) * e]; if (!lights.some(q => q.group < 2 && dist(q.p, p) < 30)) cross(p, [z.ux, z.uy]); }
  console.log('traffic lights', lights.length, 'at', before, 'junctions and', n - before, 'station crossings, without a pole', lights.filter(q => !q.side).length);
  if (process.env.LIGHTS) for (let k = 0; k < n; k++) { const l = lights.filter(q => q.junction === k), p = l[0]?.p; if (p) console.log(k, (p[0] / KX + LON0).toFixed(5) + ',' + (-p[1] / KY + LAT0).toFixed(5), l.map(q => `${strips[q.i].n || strips[q.i].c}${q.dir > 0 ? '+' : '-'}g${q.group}${q.side ? '' : '!'}`).join(' | ')); }
}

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
const free = (b, pad, own) => { const cells = new Set(), seen = new Set(); for (const p of cellsOf(b)) { const cx = Math.floor(p[0] / CELL), cy = Math.floor(p[1] / CELL); for (let i = -1; i < 2; i++) for (let j = -1; j < 2; j++) cells.add(cellKey(cx + i, cy + j)); } for (const k of cells) { const c = blds.get(k); if (c) for (const o of c) if (!seen.has(o)) { seen.add(o); if (o.own !== own && hit(b, o, pad)) return false; } } return true; };
const stand = b => { buildings.push(b); for (const p of cellsOf(b)) put(blds, p[0], p[1], b); };
const MOSQUE = 12, CHURCH = 13, NONE = 10, HOUSE = 9, STATION = 8, ARCHES = 7, WAREHOUSE = 5, SHOP = 4;
for (const z of stations) if (z.gap) stand({ x: z.x, y: z.y, ux: z.ux, uy: z.uy, w: z.w, d: z.d, h: 4.2, k: STATION, own: -2 });
for (const m of MONUMENTS) stand({ x: m.p[0], y: m.p[1], ux: 1, uy: 0, w: 2.2, d: 2.2, h: 5, k: NONE, own: -3 });
const raw = town.buildings.map((b, i) => { const [ux, uy] = turned(b[2], b[3]), [x, y] = T(b); return { i, x, y, ux, uy, w: b[4] / 10 * SCALE, d: b[5] / 10 * SCALE, f: b[6], kind: b[7], parts: b[8], own: i }; });
{ let n = 0; for (let i = 0; i < raw.length; i += raw[i].parts) { for (let k = 0; k < raw[i].parts; k++) raw[i + k].own = n; n++; } }
for (const b of raw) if (fromSpine([b.x, b.y]) > 300) b.gone = true;

// Kivukoni with the harbour, and the coast from Oyster Bay to Masaki: here every big building the open map names gets a model of its own, and billboards stay plain until somebody gives them a picture.
const ASKED = [[39.2912, -6.8340, 39.3065, -6.7985], [39.2855, -6.8065, 39.2912, -6.7985], [39.2715, -6.7985, 39.2920, -6.7330]].map(([a, b, c, d]) => [P([a, d]), P([c, b])]), asked = p => ASKED.some(([a, b]) => p[0] > a[0] && p[0] < b[0] && p[1] > a[1] && p[1] < b[1]);
// places people steer by, each with its own model in Models.cs. w and d are half sizes in game metres.
// The Askari points his bayonet at the harbour.
const landmarks = MONUMENTS.map(m => { let t = [0, -1]; if (m.n === 'landmark_askari') { const s = resample(water[0], 5).reduce((a, p) => dist(p, m.p) < dist(a, m.p) ? p : a), l = dist(s, m.p); t = [(s[0] - m.p[0]) / l, (s[1] - m.p[1]) / l]; } return { n: m.n, x: m.p[0], y: m.p[1], tx: t[0], ty: t[1], w: 2.2, d: 2.2 }; });
// The last value, where there is one: a point on the road the front looks at.
// w and d: half its length along the way it faces, and half its width. 'long': the front is a short side. 'wide': the front is a long side.
const LAND = [['landmark_stjoseph', [39.28792, -6.8192], 15, 7.5, 'long'], ['landmark_azania', [39.29120, -6.81760], 13, 7, 'long'], ['landmark_uhuru', [39.27955, -6.81845], 2.6, 2.6], ['landmark_kariakoo', [39.27490, -6.81966], 15, 10], ['landmark_stadium', [39.27385, -6.85365], 66, 54],
  ['landmark_askaricentre', [39.28915, -6.81625], 6, 9, 'wide'], ['landmark_mkapatowers', [39.28794, -6.81536], 5.5, 6.5, 'wide'], ['landmark_pssf', [39.28572, -6.82088], 6, 7, 'wide'], ['landmark_pssf', [39.28604, -6.82124], 6, 7, 'wide'], ['landmark_tpa', [39.28643, -6.82213], 7, 9, 'wide'], ['landmark_jubilee', [39.28922, -6.81383], 7, 9, 'wide'],
  ['landmark_sgr', [39.28298, -6.82496], 15, 17, 'wide'], ['landmark_tazara', [39.24518, -6.84605], 8, 24, 'wide'], ['landmark_airport', [39.2134, -6.8620], 16, 46, 'wide', [39.21305, -6.86009]], ['landmark_millennium', [39.24440, -6.77530], 11, 13, 'wide'], ['landmark_magufuli', [39.10818, -6.78517], 13, 30, 'wide'], ['landmark_stpeter', [39.27537, -6.77964], 11, 6, 'long'],
  ['landmark_eaclc', [39.2112, -6.79171], 25, 49, 'wide', [39.2105, -6.7934]], ['landmark_mlimani', [39.21926, -6.77282], 27, 80, 'wide', [39.2219, -6.7742]], ['landmark_mwenge', [39.23017, -6.76599], 15, 30, 'wide'], ['landmark_oldstation', [39.284558, -6.822714], 7, 13, 'wide'],
  ['landmark_oceanroad', [39.29640, -6.81106], 7.5, 17, 'wide', [39.29560, -6.81060]], ['landmark_agakhan', [39.28789, -6.80341], 8, 13, 'wide', [39.28850, -6.80310]], ['landmark_seacliff', [39.28440, -6.73959], 11, 26, 'wide', [39.28400, -6.74060]], ['landmark_slipway', [39.27262, -6.75240], 9, 18, 'wide', [39.27400, -6.75330]], ['landmark_coco', [39.28210, -6.76720], 8, 11, 'wide', [39.28155, -6.76720]],
  ['landmark_ferry', [39.29754, -6.81984], 6.5, 13, 'wide', [39.2982, -6.8193]], ['landmark_harbourtower', [39.29809, -6.81923], 6, 8], ['landmark_fishmarket', [39.30026, -6.81810], 8.5, 15, 'wide', [39.29960, -6.81830]], ['landmark_ikulu', [39.29840, -6.81582], 9.5, 21, 'wide', [39.29660, -6.81490]],
  ['landmark_jnicc', [39.29219, -6.81095], 15, 32, 'wide', [39.29310, -6.81010]], ['landmark_hyatt', [39.29315, -6.81664], 11.5, 21.5, 'wide', [39.29310, -6.81770]],
  ['landmark_boma', [39.28720, -6.82047], 3.9, 6.3, 'wide'], ['landmark_cityhall', [39.28664, -6.82070], 5.6, 11, 'wide'], ['landmark_oldpost', [39.28952, -6.81816], 4.8, 14.1, 'wide', [39.28998, -6.81882]], ['landmark_atiman', [39.28901, -6.81877], 4.8, 6.6, 'wide'], ['landmark_rita', [39.28797, -6.81669], 8.2, 8.6, 'wide'],
  ['landmark_rotana', [39.28705, -6.81990], 8.2, 11, 'wide'], ['landmark_harbourview', [39.28590, -6.82022], 6, 8, 'wide'], ['landmark_zanzibar', [39.28844, -6.82033], 5.2, 14, 'wide'], ['landmark_nbc', [39.29003, -6.81769], 8, 13.3, 'wide'], ['landmark_newafrica', [39.29045, -6.81716], 9, 12.5, 'wide']];
// who has a restaurant or a shop in Mlimani City, along its front: the open map has them all at the same spot
const MALL = [['KFC', 0xC8102E], ['Marrybrown', 0xD2232A], ['Subway', 0x00793A], ['Samaki Samaki', 0x15508C], ['Century Cinemax', 0x23262B], ['Mr Price', 0xB3161D], ['Vodacom', 0xE60000], ['Airtel', 0xD71920], ['Yas', 0x1B2A6B]];
// ---- the big bridge ----
{
  const mid = strips.filter(s => s.n === 'Nyerere Bridge').flatMap(s => resample(s.p, 4)).filter(wet);
  if (mid.length > 20) {
    let a = mid[0], b = a; for (const p of mid) for (const q of mid) if (dist(p, q) > dist(a, b)) a = p, b = q; if (a[0] > b[0]) [a, b] = [b, a];
    const l = dist(a, b), u = [(b[0] - a[0]) / l, (b[1] - a[1]) / l], c = mid.reduce((t, p) => [t[0] + p[0] / mid.length, t[1] + p[1] / mid.length], [0, 0]), wide = Math.max(...mid.map(p => Math.abs(-(p[0] - c[0]) * u[1] + (p[1] - c[1]) * u[0])));
    landmarks.push({ n: 'landmark_nyerere', x: c[0], y: c[1], tx: u[0], ty: u[1], w: l / 2, d: wide + 7.2 }); console.log('Nyerere Bridge', Math.round(l), 'm, half', wide.toFixed(1));
    const on = strips.filter(s => /Nyerere Bridge|Kigamboni|Kibada/.test(s.n) || !s.n).flatMap(s => resample(s.p, 3)).filter(p => { const e = (p[0] - b[0]) * u[0] + (p[1] - b[1]) * u[1]; return e > 40 && e < 46 && Math.abs(-(p[0] - b[0]) * u[1] + (p[1] - b[1]) * u[0]) < 30; });
    if (on.length) { const q = on.reduce((t, p) => [t[0] + p[0] / on.length, t[1] + p[1] / on.length], [0, 0]); landmarks.push({ n: 'landmark_toll', x: q[0], y: q[1], tx: -u[0], ty: -u[1], w: 3, d: wide + 9 }); named.push({ n: 'DARAJA LA NYERERE', x: q[0] - u[0] * 1.8, y: q[1] - u[1] * 1.8, tx: u[0], ty: u[1], z: 8.1, w: 14, d: 5 }, { n: 'DARAJA LA NYERERE', x: q[0] + u[0] * 1.8, y: q[1] + u[1] * 1.8, tx: -u[0], ty: -u[1], z: 8.1, w: 14, d: 5 }); }
  }
  // The Tanzanite Bridge: five forks, evenly spaced on its middle, each with a prong on both sides of the road. They follow the bend of the bridge. The named one is in the middle.
  {
    const sides = strips.filter(s => s.n === 'Tanzanite Bridge').map(s => ({ s, f: resample(s.p, 2).filter(p => wet(p) && s.lift(p) > 2) })).filter(q => q.f.length > 40).sort((a, b) => b.f.length - a.f.length), APART = 62;
    if (sides.length > 1) {
      const [{ s, f }, { s: o }] = sides; let built = 0; for (let k = -2; k <= 2; k++) {
        const i = (f.length >> 1) + k * APART / 2; if (!f[i - 1] || !f[i + 1]) continue; const t = along(f, i), [, v] = nearestOn(f[i], o.p), u = (f[i][0] - v[2][0]) * v[0] + (f[i][1] - v[2][1]) * v[1], q = [v[2][0] + v[0] * u, v[2][1] + v[1] * u];
        landmarks.push({ n: k ? 'bridge_fork' : 'landmark_tanzanite', x: (f[i][0] + q[0]) / 2, y: (f[i][1] + q[1]) / 2, tx: t[0], ty: t[1], w: APART / 2, d: dist(f[i], q) / 2 + s.hw + 0.9 }); built++;
      }
      console.log('Tanzanite Bridge', f.length * 2, 'm over water, forks', built);
    }
  }
  // cranes along the quay, seen from Kilwa Road, Bandari and the bridge
  for (const at of [[39.2885, -6.8328], [39.2893, -6.8346], [39.2902, -6.8364], [39.2912, -6.8384]]) { const c = P(at); if (fromSpine(c) > 420) continue; const p = resample(water[0], 6).reduce((a, q) => dist(q, c) < dist(a, c) ? q : a); if (dist(p, c) > 160 || roadGap(p) < 14) continue; const f = resample(water[0], 6), i = f.indexOf(f.reduce((a, q) => dist(q, p) < dist(a, p) ? q : a)), u = along(f, i); const side = wet([p[0] - u[1] * 12, p[1] + u[0] * 12]) ? 1 : -1; landmarks.push({ n: 'landmark_crane', x: p[0] + u[1] * 7 * side, y: p[1] - u[0] * 7 * side, tx: -u[1] * side, ty: u[0] * side, w: 8, d: 6 }); }
}
// ---- the port beside Kivukoni: its real sheds, and on the quay cranes, boxes and a ship. Nobody but its lorries drives there, so it has no streets in the game. The boat to Kigamboni lies at its landing and another is on its way. ----
{
  const away = p => Math.min(...routes.map(r => lineDist(p, r.p))), edge = resample(water[0], 3), quay = q => { const c = P(q), i = edge.reduce((a, p, j) => dist(p, c) < dist(edge[a], c) ? j : a, 0), u = along(edge, i); return { p: edge[i], u, side: wet([edge[i][0] - u[1] * 8, edge[i][1] + u[0] * 8]) ? 1 : -1, far: dist(edge[i], c) > 60 }; }; // far: the harbour is not in this town, and the nearest shore is some other one
  const place = (n, p, t, w, d, more = {}) => { const b = { x: p[0], y: p[1], ux: t[0], uy: t[1], w, d, h: 9, k: NONE, own: -11 }; if (pts(b).some(q => roadGap(q) < 2 || soaked(q)) || !free(b, 0.5, -11)) return false; for (const o of raw) if (!o.gone && hit(b, o, 0.3)) o.gone = true; stand(b); landmarks.push({ n, x: p[0], y: p[1], tx: t[0], ty: t[1], w, d, ...more }); return true; };
  let sheds = 0, boxes = 0, cranes = 0;
  for (const q of [[39.29055, -6.82930], [39.29105, -6.82975], [39.29185, -6.83045], [39.29150, -6.83010]]) { const { p, u, side, far } = quay(q), t = [-u[1] * side, u[0] * side], c = [p[0] - t[0] * 7.5, p[1] - t[1] * 7.5]; if (!far && away(p) < 680 && !landmarks.some(l => l.n === 'landmark_crane' && dist([l.x, l.y], c) < 14) && place('landmark_crane', c, t, 6, 6)) cranes++; }
  for (const b of raw.filter(b => !b.gone && b.w * b.d > 200).sort((a, b) => b.w * b.d - a.w * a.d)) { const x = b.x / KX + LON0, y = LAT0 - b.y / KY; if (x < 39.2868 || x > 39.2935 || y < -6.8380 || y > -6.8272 || away([b.x, b.y]) > 680 || roadGap([b.x, b.y]) < 24) continue; b.gone = true; if (place('harbour_shed', [b.x, b.y], [-b.uy, b.ux], b.d, b.w, { c: [0xD9D2C2, 0xC9D3D6, 0xE0D3B4][sheds % 3] })) sheds++; }
  for (const q of [[39.29085, -6.82985], [39.29035, -6.82950], [39.29125, -6.83055], [39.29060, -6.83010], [39.29160, -6.83090], [39.28985, -6.82930]]) { const { u } = quay(q), c = P(q); if (away(c) < 680) for (const size of [1, 0.7]) if (place('harbour_boxes', c, u, 10 * size, 7 * size)) { boxes++; break; } }
  const afloat = (n, p, t, w, d) => { if (away(p) < 720 && [[1, 1], [1, -1], [-1, 1], [-1, -1], [0, 0]].every(([a, c]) => wet([p[0] + t[0] * w * a - t[1] * d * c, p[1] + t[1] * w * a + t[0] * d * c]))) { landmarks.push({ n, x: p[0], y: p[1], tx: t[0], ty: t[1], w, d }); return 1; } return 0; };
  { const { p, u, side, far } = quay([39.29150, -6.83010]), t = [-u[1] * side, u[0] * side]; let done = +far; for (const o of [11, 14, 18, 24]) for (const k of [0, 12, -12, 24, -24]) done ||= afloat('harbour_ship', [p[0] + t[0] * o + u[0] * k, p[1] + t[1] * o + u[1] * k], u, 44, 7.5); console.log('port: sheds', sheds, 'cranes', cranes, 'boxes', boxes, 'ship', far ? 0 : done); }
  const from = P([39.29735, -6.82015]), to = P([39.30135, -6.82142]), L = dist(from, to), t = [(to[0] - from[0]) / L, (to[1] - from[1]) / L], N = [-t[1], t[0]]; let boats = 0; for (const [k, o] of [[17, 0], [21, 0], [26, 0], [32, 0]]) if (!boats) boats += afloat('harbour_ferry', [from[0] + t[0] * k, from[1] + t[1] * k], t, 17, 5.6); boats += afloat('harbour_ferry', [from[0] + t[0] * L * 0.62 + N[0] * 9, from[1] + t[1] * L * 0.62 + N[1] * 9], [-t[0], -t[1]], 17, 5.6); console.log('ferries', boats);
}
const within = (l, q) => l.every((a, i) => { const b = l[(i + 1) % l.length]; return (b[0] - a[0]) * (q[1] - a[1]) - (b[1] - a[1]) * (q[0] - a[0]) >= 0; });
const yards = [], inYard = q => yards.some(y => { if (y.poly) return within(y.poly, q); const dx = q[0] - y.x, dy = q[1] - y.y, a = dx * y.ux + dy * y.uy; return a > (y.back ?? 0) && a < y.w + (y.deep ?? 75) && Math.abs(dx * -y.uy + dy * y.ux) < y.d + (y.side ?? 6); }); // the car parks in front of Mlimani City and the EAC building stay open, so that you see them from the road
const hullOf = p => { const q = [...p].sort((a, b) => a[0] - b[0] || a[1] - b[1]), half = l => { const o = []; for (const c of l) { while (o.length > 1 && (o.at(-1)[0] - o.at(-2)[0]) * (c[1] - o.at(-2)[1]) - (o.at(-1)[1] - o.at(-2)[1]) * (c[0] - o.at(-2)[0]) <= 0) o.pop(); o.push(c); } o.pop(); return o; }; return [...half(q), ...half(q.reverse())]; };
const SIGHT = { landmark_airport: [[39.21486, -6.85926], [39.21160, -6.86076]], landmark_magufuli: [[39.10955, -6.78640], [39.11385, -6.78480]] }; // seen from this stretch of the main road: no trees and no houses between it and the landmark. The four-floor block beside the terminal goes too: the model has the parts of the terminal closer together than in life
// how deep and how wide the model of a landmark is (half of it, as in Kinds in Stations.cs), and the names on it: words, height, how far in front of the middle, letter size in hundredths, colour of the board (-1: none), how far right
const FRONT = {
  landmark_kariakoo: [16, 11, ['SOKO KUU LA KARIAKOO', 4.3, 14.72, 26, 0x1F6B3A], ['KARIAKOO MARKET', 4.3, 9.92, 26, 0x1F6B3A, 0, 1], ['KARIAKOO MARKET', 4.3, 9.92, 26, 0x1F6B3A, 0, -1]],
  landmark_boma: [4.4, 7, ['OLD BOMA', 3.55, 4.05, 14, 0x5A3A24, -1.2]], landmark_cityhall: [6.2, 12.2, ['CITY HALL', 4.35, 4.75, 17, 0x1B3F8B]], landmark_oldpost: [5, 14.7, ['POSTA YA ZAMANI', 4.2, 4.15, 16, 0x8C1D18]], landmark_atiman: [5.4, 7.4, ['ATIMAN HOUSE', 3.95, 4.95, 14, 0x23262B]],
  landmark_rita: [9, 9.4, ['RITA TOWER', 5.0, 8.4, 24, 0x5A2E22]], landmark_rotana: [9.2, 12.2, ['JOHARI ROTANA', 5.0, 9.2, 20, 0x23262B]], landmark_harbourview: [7.2, 9.6, ['HARBOUR VIEW', 4.5, 5.95, 18, 0x15508C]], landmark_zanzibar: [6.2, 16, ['ZANZIBAR FERRY TERMINAL', 6.0, 4.55, 17, 0x1B3F8B]],
  landmark_nbc: [7.8, 13, ['NBC HOUSE', 5.4, 6.5, 24, 0x15396F]], landmark_newafrica: [10.4, 14.4, ['NEW AFRICA HOTEL', 4.35, 8.85, 16, 0x23305A, -0.4]],
  landmark_airport: [16, 46, ['JULIUS NYERERE INTERNATIONAL AIRPORT', 11, 14.4, 50, -1]], landmark_eaclc: [25, 49, ['EACLC', 14.15, 22.75, 37, 0xB3282D]], landmark_mlimani: [27, 80, ['MLIMANI CITY', 8.5, 24.75, 36, 0x16305A]],
  landmark_oceanroad: [8.6, 18.3, ['OCEAN ROAD CANCER INSTITUTE', 1.35, 8.3, 20, 0x7A1F1C]], landmark_seacliff: [12, 27, ['HOTEL SEA CLIFF', 4.05, 11.65, 22, 0x5A3A24]], landmark_slipway: [10, 20, ['THE SLIPWAY', 14.1, 4.95, 40, 0x2C7C92, -6.75]], landmark_coco: [6.6, 8.6, ['COCO BEACH', 3.1, 6.3, 22, 0x1E7FA0]],
  landmark_ferry: [9, 18, ['KIVUKO CHA KIGAMBONI', 5.1, 8.45, 18, 0x1C6FA8]], landmark_fishmarket: [11, 19, ['SOKO LA SAMAKI', 5.3, 10.72, 17, 0x1E7FA0]], landmark_jnicc: [18.2, 31, ['JULIUS NYERERE CONVENTION CENTRE', 9.95, 17.4, 21, -1]], landmark_hyatt: [15, 27.8, ['HYATT REGENCY', 5.45, 12.75, 20, 0x23305A]],
  // the camera looks down on the road, so a name up under the roof is out of the picture close by: it is written low down too, and on both ends, which people coming from the bridge and from Ocean Road see first
  landmark_agakhan: [9.6, 14.2, ['THE AGA KHAN HOSPITAL', 15.85, 4.2, 22, 0x2B6B4F, -2.2], ['AGA KHAN HOSPITAL', 1.6, 8.4, 28, 0x2B6B4F, -5.8], ['AGA KHAN HOSPITAL', 15.9, 13.65, 21, 0x2B6B4F, -2.3, -1], ['AGA KHAN HOSPITAL', 5.6, 13.65, 21, 0x2B6B4F, -2.3, -1], ['AGA KHAN HOSPITAL', 15.6, 13.2, 13, 0x2B6B4F, -0.3, 1], ['AGA KHAN HOSPITAL', 5.6, 13.2, 13, 0x2B6B4F, -0.3, 1]],
};
const TREELESS = { landmark_fishmarket: [[39.29787, -6.81737], [39.29957, -6.81823]] }; // the same, but only the trees make way
const OPEN = { landmark_oceanroad: 8, landmark_agakhan: 4, landmark_seacliff: 8, landmark_slipway: 6, landmark_coco: 45, landmark_magufuli: 12, landmark_mwenge: 4, landmark_ferry: 6, landmark_ikulu: 2, landmark_jnicc: 2, landmark_fishmarket: 0, landmark_hyatt: 2, landmark_airport: 2, landmark_stpeter: 2, landmark_boma: 1, landmark_cityhall: 1, landmark_oldpost: 1, landmark_atiman: 0, landmark_zanzibar: 3, landmark_nbc: 0, landmark_newafrica: 0, landmark_rotana: 0, landmark_harbourview: 0 }; // these stand free up to their road, and this far on both sides: no made-up houses, and the small real ones in between are left out
for (let [n, at, w, d, long, face] of LAND) {
  const c = P(at); if (fromSpine(c) > 300) continue; const old = raw.filter(b => hyp(b.x - c[0], b.y - c[1]) < Math.min(w, d) * 0.9 + (long === 'wide' ? 2 : Math.abs(w - d) * 0.9)), like = old.filter(b => long).sort((a, b) => b.w * b.d - a.w * a.d)[0];
  let b = { x: like && dist([like.x, like.y], c) < 12 ? like.x : c[0], y: like && dist([like.x, like.y], c) < 12 ? like.y : c[1], ux: like?.ux ?? 1, uy: like?.uy ?? 0, w, d, h: 12, k: NONE, own: -4 };
  if (!like) { const r = road1(c)[1]; if (r) { const l = dist(r[0], r[1]) || 1; b.ux = (r[1][0] - r[0][0]) / l; b.uy = (r[1][1] - r[0][1]) / l; } }
  for (let t = 0; t < 60; t++) { const low = pts(b).map(p => [...road1(p), p]).sort((p, q) => p[0] - q[0])[0]; if (low[0] > 1.6) break; const [, v] = nearestOn(low[2], [low[1][0], low[1][1]]), s = Math.sign(-(b.x - v[2][0]) * v[1] + (b.y - v[2][1]) * v[0]) || 1; b.x -= v[1] * s * 0.8; b.y += v[0] * s * 0.8; }
  // the front looks at the nearest road
  let tx = b.ux, ty = b.uy; if (long === 'long') { const e = [1, -1].map(k => roadGap([b.x + b.ux * (w + 3) * k, b.y + b.uy * (w + 3) * k])); if (e[1] < e[0]) { tx = -tx; ty = -ty; } }
  if (long === 'wide') {
    // the long front looks at the biggest road close by; turn the outline until it does
    let best; for (const [fx, fy] of [[b.ux, b.uy], [-b.ux, -b.uy], [-b.uy, b.ux], [b.uy, -b.ux]]) for (let e = 6; e < (face ? 160 : 70); e += 3) { const [g, r] = road1([b.x + fx * e, b.y + fy * e]); if (g > 0 || !r) continue; const l = face && dist(P(face), c), score = e + (minor(r[3].c) ? 25 : 0) + (face ? 200 * (1 - ((P(face)[0] - c[0]) * fx + (P(face)[1] - c[1]) * fy) / l) : 0); if (!best || score < best.score) best = { score, fx, fy }; break; }
    if (best) { b.ux = best.fx; b.uy = best.fy; } tx = b.ux; ty = b.uy; const home = { ...b }; let spot;
    // the nearest place with room, a little smaller if it must be
    for (const size of [1, 0.88, 0.76, 0.66]) for (let r = 0; r <= 12 && !spot; r += 1.5) for (let k = 0; k < (r ? 16 : 1) && !spot; k++) { const t = { ...home, x: home.x + Math.cos(k * Math.PI / 8) * r, y: home.y + Math.sin(k * Math.PI / 8) * r, w: w * size, d: d * size }; if (free(t, 0, -4) && !pts(t).some(p => roadGap(p) < 1.6 || soaked(p)) && roadGap([t.x, t.y]) > Math.min(t.w, t.d)) spot = t; }
    if (!spot) { console.log(n, 'has no room'); continue; } b = spot; w = b.w; d = b.d;
  }
  for (const o of old) { o.gone = true; if (/ikulu|hyatt|harbourtower|jnicc|fishmarket|cityhall|oldpost|zanzibar|newafrica|rotana|harbourview/.test(n) && o.parts > 1) for (const q of raw) if (q.own === o.own) q.gone = true; } for (const o of raw) if (!o.gone && hit(b, o, 0)) o.gone = true; console.log(n, Math.round(b.x), Math.round(b.y), 'gap', Math.min(...pts(b).map(roadGap)).toFixed(1));
  stand(b); landmarks.push({ n, x: b.x, y: b.y, tx, ty, w, d }); if (/mlimani|eaclc/.test(n)) { yards.push({ x: b.x, y: b.y, ux: tx, uy: ty, w, d }); console.log(n, 'real houses in front', raw.filter(q => !q.gone && inYard([q.x, q.y])).map(q => `${Math.round(q.w * 2)}x${Math.round(q.d * 2)} f${q.f}`).join(', ')); }
  if (n === 'landmark_coco') {   // the sand from Bravo to Wavuvi Kempu is open: palms, bars and huts. The small outlines there are those huts, not houses
    const [x0, y0] = P([39.28168, -6.7626]), [, y1] = P([39.2830, -6.7701]); let huts = 0; yards.push({ x: x0, y: (y0 + y1) / 2, ux: 1, uy: 0, w: 0, back: 0, deep: 130, d: (y1 - y0) / 2, side: 0 });
    for (const q of raw) if (!q.gone && q.f <= 2 && q.x > x0 && q.y > y0 && q.y < y1) { q.gone = true; huts++; } console.log('Coco Beach: small outlines on the sand left out', huts);
  }
  if (TREELESS[n]) yards.push({ poly: hullOf([...TREELESS[n].map(P), ...[[w, d], [w, -d], [-w, d], [-w, -d]].map(([f, g]) => [b.x + tx * f - ty * g, b.y + ty * f + tx * g])]) });
  if (OPEN[n]) {
    let deep = 1; while (deep < 90 && roadGap([b.x + tx * (w + deep), b.y + ty * (w + deep)]) > 0) deep++; const yard = { x: b.x, y: b.y, ux: tx, uy: ty, w, d, deep, side: OPEN[n], back: n === 'landmark_coco' ? -40 : 0 }; yards.push(yard); let out = 0;
    if (SIGHT[n]) { const m = SIGHT[n].map(P), e = [[w, d], [w, -d], [-w, d], [-w, -d]].map(([f, g]) => [b.x + tx * f - ty * g, b.y + ty * f + tx * g]); yards.push({ poly: hullOf([...m, ...e]) }); }
    for (const q of raw) if (!q.gone && (q.f <= 2 || q.w * q.d < 12 || n in SIGHT)) { const dx = q.x - b.x, dy = q.y - b.y, a = dx * tx + dy * ty; if (a > yard.back && a < w + deep + 4 && Math.abs(dx * -ty + dy * tx) < d + 3 || n in SIGHT && inYard([q.x, q.y])) { q.gone = true; out++; } } console.log(n, 'open for', deep, 'm in front, small houses left out', out);
  }
  // the names people read on the front: words, height above the ground, how far in front, letter size in hundredths; then the colour of the board (-1: letters without one), its width, and how far right of the middle
  const say = { landmark_sgr: ['STESHENI YA SGR', 5.6, -0.05, 32, 0, 0, 4], landmark_tazara: ['TAZARA DAR ES SALAAM', 14.2, -2.75, 21, -1], landmark_magufuli: ['KITUO KIKUU CHA MABASI', 12.9, -0.8, 14, -1, 0, -20], landmark_askaricentre: ['ASKARI CENTRE', 3.75, 0.35, 15], landmark_mwenge: ['KITUO CHA MABASI MWENGE', 12.4, -13.98, 15, -1], landmark_oldstation: ['CENTRAL RAILWAY STATION', 3.68, -0.05, 20, 0, 0, 6.6] }[n];
  if (say) for (const [text, z] of n === 'landmark_magufuli' ? [[say[0], say[1]], ['CHA MAGUFULI', say[1] - 0.9]] : [[say[0], say[1]]]) named.push({ n: text, x: b.x + tx * (w + say[2]) + ty * (say[6] || 0), y: b.y + ty * (w + say[2]) - tx * (say[6] || 0), tx: -tx, ty: -ty, z, w: d * (say[5] || 0.8), d: say[3] / 10, ...(say[4] ? { c: say[4] } : {}) });
  // on the models in art/landmarks: the same, but measured on the model from its middle, so the names stay on their boards when a model is made smaller. Side -1 or 1: on the left or right end instead of the front
  if (FRONT[n]) {
    const [D, W, ...names] = FRONT[n], k = (w / D + d / W) / 2; if (n === 'landmark_mlimani') MALL.forEach(([shop, c], i) => names.push([shop, 5.85, 23.75, Math.min(24, 290 / 1.35 / shop.length), c, [-44.2, -36.25, -28.3, -20.35, -12.1, 12.1, 20.35, 28.3, 36.25][i]]));
    for (const [text, z, out, size, c, right = 0, side = 0] of names) {
      const f = (side ? right : out) * w / D, r = (side ? side * out : right) * d / W, fx = side ? ty * side : tx, fy = side ? -tx * side : ty;
      named.push({ n: text, x: b.x + tx * f + ty * r, y: b.y + ty * f - tx * r, tx: -fx, ty: -fy, z: z * k, w: 60, d: size * k / 10, ...(c ? { c } : {}) });
    }
  }
}

// ---- building sites: the new bridge at Jangwani, on the line of the old road, and the road works at Kimara ----
const site = (n, p, t, w, d, h = 3) => { const b = { x: p[0], y: p[1], ux: t[0], uy: t[1], w, d, h, k: NONE, own: -8 }; if (pts(b).some(q => roadGap(q) < 1.2)) return false; for (const o of raw) if (!o.gone && hit(b, o, 0.4)) o.gone = true; if (h) stand(b); landmarks.push({ n, x: p[0], y: p[1], tx: t[0], ty: t[1], w, d }); return true; };
{
  const line = resample([[39.26495, -6.80995], [39.26570, -6.81022], [39.26742, -6.81085], [39.26932, -6.81153], [39.27050, -6.81196], [39.27212, -6.81253]].map(P), 20); let built = 0;
  if (fromSpine(line[line.length >> 1]) < 200) line.forEach((p, i) => { const t = along(line, i); if (!site('works_pier', p, t, 1.2, 5, 8)) return; if (built++ < 5 && line[i + 1]) landmarks.push({ n: 'works_deck', x: p[0], y: p[1], tx: t[0], ty: t[1], w: 20.4, d: 5.4 }); if (i % 5 === 3) site('works_crane', [p[0] + t[1] * 11, p[1] - t[0] * 11], t, 1.6, 1.6, 20); if (i % 3 === 1) site(['works_digger', 'works_heap', 'works_huts'][i / 3 % 3 | 0], [p[0] - t[1] * 11, p[1] + t[0] * 11], t, 3, 2.4); });
  let n = 0; for (const l of torn) { const f = resample(l, 34); for (let i = 1; i < f.length - 1; i++) { const t = along(f, i), g = seedOf(i * 7 + 2) * 3 - 1.5; if (site(['works_digger', 'works_heap', 'works_roller', 'works_pipes'][i % 4], [f[i][0] - t[1] * g, f[i][1] + t[0] * g], t, 3, 1.7)) n++; } }
  console.log('building sites: piers', built, 'machines at Kimara', n);
}

// ---- universities and colleges: a gate with the name where the road passes them. The places are from the open map, the gates are made up. ----
// name on the gate, place, and the kind of gate (its colour is in Campus in KnownBuildings.cs). A place further than 75 metres from every way of a race is left out.
const CAMPUS = [['UNIVERSITY OF DAR ES SALAAM', 39.21864, -6.76933, 'udsm'], ['UNIVERSITY OF DAR ES SALAAM', 39.20833, -6.79235, 'udsm'], ['UDSM - CoICT', 39.23978, -6.77144, 'coict'], ['INSTITUTE OF SOCIAL WORK', 39.23745, -6.77209, 'isw'], ['DAR ES SALAAM INSTITUTE OF TECHNOLOGY', 39.28008, -6.81495, 'dit'], ['COLLEGE OF BUSINESS EDUCATION', 39.28152, -6.81446, 'cbe'],
  ['INSTITUTE OF ADULT EDUCATION', 39.28381, -6.8120, 'iae'], ['MZUMBE UNIVERSITY', 39.27758, -6.81345, 'mzumbe'], ['DUCE', 39.27438, -6.84992, 'duce'], ['TANZANIA INSTITUTE OF ACCOUNTANCY', 39.27999, -6.85896, 'tia'], ['CENTRE FOR FOREIGN RELATIONS', 39.28148, -6.85342, 'cfr'], ['POLICE COLLEGE', 39.28313, -6.84875, 'police'], ['DAR ES SALAAM MARITIME INSTITUTE', 39.28763, -6.82062, 'dmi'], ['MUHIMBILI UNIVERSITY', 39.27812, -6.80044, 'muhas'],
  ['INSTITUTE OF FINANCE MANAGEMENT', 39.29355, -6.8140, 'ifm'], ['OPEN UNIVERSITY OF TANZANIA', 39.26401, -6.78376, 'out'], ['OPEN UNIVERSITY OF TANZANIA', 39.14562, -6.79137, 'out'], ['VETA', 39.27057, -6.83479, 'veta'], ['VETA KIPAWA', 39.21118, -6.8569, 'veta'], ['ESAMI', 39.25967, -6.82842, 'esami'], ['INSTITUTE OF TAX ADMINISTRATION', 39.23915, -6.76007, 'ita'], ['INSTITUTE OF LANDS', 39.19669, -6.69295, 'lands']];
{
  const built = [], none = []; for (const [n, lon, lat, kind] of CAMPUS) {
    const c = P([lon, lat]); if (fromSpine(c) > 85) continue; const near = []; for (const g of around(segs, c[0], c[1], 4)) if (!/busway|link|service/.test(g[3].c) && !(g[3].lift && g[3].lift(g[0]) > 0.3)) { const d = segDist(c, g[0], g[1]) - g[2]; if (d < 88) near.push([d + (minor(g[3].c) ? 40 : 0) + 0.6 * Math.min(60, fromSpine([(g[0][0] + g[1][0]) / 2, (g[0][1] + g[1][1]) / 2])), g]); }
    near.sort((a, b) => a[0] - b[0]); let done = false; search: for (const [, g] of near.slice(0, 24)) {
      const [, v] = nearestOn(c, [g[0], g[1]]), side = Math.sign(-(c[0] - v[2][0]) * v[1] + (c[1] - v[2][1]) * v[0]) || 1, out = [-v[1] * side, v[0] * side], L = dist(v[2], v[3]), e = Math.max(0, Math.min(L, (c[0] - v[2][0]) * v[0] + (c[1] - v[2][1]) * v[1]));
      for (const step of [0, 7, -7, 14, -14, 22, -22, 30, -30]) for (const d of [9, 7]) for (const more of [2.2, 4]) {
        const w = 1.7, o = g[2] + more + w, b = { x: v[2][0] + v[0] * (e + step) + out[0] * o, y: v[2][1] + v[1] * (e + step) + out[1] * o, ux: -out[0], uy: -out[1], w, d, h: 5, k: NONE, own: -10 };
        if (pts(b).some(p => roadGap(p) < 1.7 || soaked(p)) || !free(b, 0.4, -10)) continue; for (const q of raw) if (!q.gone && hit(b, q, 0.4)) q.gone = true; stand(b); landmarks.push({ n: 'campus_' + kind, x: b.x, y: b.y, tx: b.ux, ty: b.uy, w, d });
        named.push({ n, x: b.x + b.ux * 0.42, y: b.y + b.uy * 0.42, tx: -b.ux, ty: -b.uy, z: 5.0, w: d * 0.62, d: 4.5, c: { udsm: 0x1B3F8B, coict: 0x1B3F8B, dit: 0x7A1F1C, cbe: 0x14532D, duce: 0x1B3F8B, veta: 0x0F4C81, police: 0x14213D, muhas: 0x0B6E4F }[kind] || 0x16305A }); built.push(n); done = true; break search;
      }
    }
    if (!done) none.push(n);
  }
  console.log('universities', built.join(', ') || 'none', '| no room:', none.join(', ') || 'none');
}

// petrol stations: a roof over the pumps in the colours of the company, a small shop, and a price board by the road
const BRANDS = [[/total|gapco/i, 'total', 'TotalEnergies'], [/puma/i, 'puma', 'Puma'], [/engen/i, 'engen', 'Engen'], [/\bgbp\b/i, 'gbp', 'GBP'], [/lake/i, 'lake', 'Lake Oil'], [/camel/i, 'camel', 'Camel Oil'], [/oilcom/i, 'oilcom', 'Oilcom'], [/meru/i, 'meru', 'Mount Meru']], FUEL = 11, totems = [];
const pumps = [...town.named.filter(n => /petrol|filling|service station|oil station|puma|camel oil|oilcom|gapco|total (fuel|petro)/i.test(n[0])).map(n => [n[0], T([n[1], n[2]])]), ...town.places.filter(p => p[1] === 'gas_station').map(p => [p[0], T([p[4], p[5]])])]; let fuel = 0, tried = 0;
for (const [name, c] of pumps) {
  if (fromSpine(c) > 90 || landmarks.some(l => /fuel/.test(l.n) && dist([l.x, l.y], c) < 45)) continue; let best; for (const g of around(segs, c[0], c[1], 2)) if (g[3].c !== 'busway' && !/link/.test(g[3].c)) { const d = segDist(c, g[0], g[1]) - g[2] + (minor(g[3].c) ? 8 : 0); if (!best || d < best.d) best = { d, g }; } if (!best || best.d > 34) continue; tried++;
  const [, v] = nearestOn(c, [best.g[0], best.g[1]]), side = Math.sign(-(c[0] - v[2][0]) * v[1] + (c[1] - v[2][1]) * v[0]) || 1, out = [-v[1] * side, v[0] * side], e = Math.max(0, Math.min(dist(v[2], v[3]), (c[0] - v[2][0]) * v[0] + (c[1] - v[2][1]) * v[1])); let done = false;
  for (const size of [1, 0.8, 0.65]) for (const step of [0, 6, -6, 12, -12, 18, -18, 25, -25, 32, -32]) for (const more of [2.4, 5]) {
    if (done) continue; const w = 6.2 * size, d = 8 * size, o = best.g[2] + more + w, b = { x: v[2][0] + v[0] * (e + step) + out[0] * o, y: v[2][1] + v[1] * (e + step) + out[1] * o, ux: -out[0], uy: -out[1], w, d, h: 5, k: NONE, own: -7 };
    if (pts(b).some(p => roadGap(p) < 1.7 || soaked(p)) || !free(b, 0.5, -7)) continue; done = true; const [, kind, brand] = BRANDS.find(x => x[0].test(name)) || [0, 'other', name.replace(/ ?(petrol|petro|filling|fuel|service|gas)? ?(station)$/i, '').slice(0, 18) || 'Petrol'];
    for (const q of raw) if (!q.gone && hit(b, q, 0.4)) q.gone = true; stand(b); landmarks.push({ n: 'fuel_' + kind, x: b.x, y: b.y, tx: b.ux, ty: b.uy, w, d }); named.push({ n: brand, x: b.x + b.ux * w * 6.66 / 8.5, y: b.y + b.uy * w * 6.66 / 8.5, tx: -b.ux, ty: -b.uy, z: 5.27 * (w / 8.5 + d / 11) / 2, w: d * 0.75, d: 1.7 * (w / 8.5 + d / 11) / 2, c: -1 }); fuel++; totems.push([brand, [b.x, b.y], { total: 0xD8262C, puma: 0xC4161C, engen: 0x1C3F94, gbp: 0x1F7A3A, lake: 0x1B62B0, camel: 0x9A6A00, meru: 0x1E7A3C, oilcom: 0x1E5C3A }[kind] || 0x2F7D4C]);
  }
}
console.log('petrol stations', fuel, 'of', tried);
// ---- restaurants and big companies that everybody knows, where the open map has them. Their names only: no logos. ----
// pattern, name on the board, its colour, and 'food' for a chain that gets a restaurant of its own where it does not share a building
const KNOWN = [[/\bkfc\b/i, 'KFC', 0xC8102E, 'food'], [/marry ?brown/i, 'Marrybrown', 0xD2232A, 'food'], [/pizza hut/i, 'Pizza Hut', 0xB5121B, 'food'], [/^subway/i, 'Subway', 0x00793A, 'food'], [/^steers/i, 'Steers', 0x8C1D18, 'food'], [/real burger/i, 'Real Burger', 0xB8461B, 'food'], [/samaki samaki/i, 'Samaki Samaki', 0x15508C, 'food'], [/azam ice cream/i, 'Azam Ice Cream', 0x1557A0, 'food'],
  [/vodacom/i, 'Vodacom', 0xE60000], [/^airtel (tanzania|house)/i, 'Airtel', 0xD71920], [/^(tigo|yas)\b/i, 'Yas', 0x1B2A6B], [/halotel tanzania/i, 'Halotel', 0xE8671B], [/^ttcl/i, 'TTCL', 0x1B4F9C], [/\bcrdb\b/i, 'CRDB Bank', 0x1E7A3C], [/\bnmb\b/i, 'NMB Bank', 0x0B4EA2], [/^nbc\b/i, 'NBC', 0x15396F], [/^stanbic/i, 'Stanbic Bank', 0x0A3A8C], [/^absa/i, 'Absa', 0xAF144B], [/^exim bank/i, 'Exim Bank', 0x1B3F7A], [/^equity bank/i, 'Equity Bank', 0x8A2A1C], [/^azania bank/i, 'Azania Bank', 0x1D5B3A],
  [/bakhresa (group|opp)/i, 'Bakhresa', 0x1557A0], [/azam tv head/i, 'Azam TV', 0x1557A0], [/^coca.?cola kwanza/i, 'Coca-Cola', 0xD5121A], [/^serengeti brew/i, 'Serengeti Breweries', 0x7A1F1C], [/^toyota tanzania/i, 'Toyota', 0xC4161C], [/^itv/i, 'ITV', 0x1B3F7A], [/^clouds media/i, 'Clouds Media', 0x23262B], [/wazo hill/i, 'Twiga Cement', 0x1E6A3C], [/^shoppers plaza/i, 'Shoppers Plaza', 0x1F5FA8], [/^shoppers supermarket/i, 'Shoppers Supermarket', 0x1F5FA8], [/^quality cent(er|re) mall/i, 'Quality Centre', 0x7A1F1C], [/^dar free market/i, 'Dar Free Market', 0x14532D], [/^msasani city mall/i, 'Msasani City Mall', 0x16305A], [/^mikocheni plaza/i, 'Mikocheni Plaza', 0x16305A], [/^palm village$/i, 'Palm Village', 0x1E6A3C], [/^c and g plaza/i, 'C&G Plaza', 0x7A1F1C], [/^classic mall/i, 'Classic Mall', 0x7A1F1C], [/^ubungo plaza/i, 'Ubungo Plaza', 0x15396F], [/^vijana mall/i, 'Vijana Mall', 0x14532D], [/^simba supermarket/i, 'Simba Supermarket', 0xB3161D], [/^mr discount/i, 'Mr Discount', 0xC8102E], [/^t\.?m\.? supermarket/i, 'TM Supermarket', 0x15508C], [/^tsn supermarket/i, 'TSN Supermarket', 0xB3161D], [/^maisha supermarket/i, 'Maisha Supermarket', 0x1E7A3C], [/^american supermarket/i, 'American Supermarket', 0x15396F], [/^village supermarket/i, 'Village Supermarket', 0x2F7D4C], [/^gsm mall/i, 'GSM Mall', 0x23262B], [/^nssf (tanzania|waterfront)/i, 'NSSF', 0x1E7A3C]];
const known = []; for (const p of town.places.slice().sort((a, b) => b[3] - a[3])) {
  const k = p[3] >= 50 && !/wakala|agent|foundation|insurance|\batm\b/i.test(p[0]) && KNOWN.find(q => q[0].test(p[0])), c = k && T([p[4], p[5]]); if (!k || fromSpine(c) > 110 || known.some(q => q.n === k[1] && dist(q.p, c) < 60) || landmarks.some(l => /mlimani/.test(l.n) && dist([l.x, l.y], c) < 95)) continue;
  known.push({ n: k[1], c: k[2], food: k[3] === 'food', p: c });
}
// in the parts of town the user asked for: every hospital and the hotels the open map is sure of
for (const p of town.places.slice().sort((a, b) => b[3] - a[3])) if (/^(hospital|hotel)$/.test(p[1]) && p[3] >= (p[1] === 'hotel' ? 90 : 80) && p[0].length < 36 && !/aga khan|ocean road|sea cliff|slipway|hyatt|limited$/i.test(p[0])) { const c = T([p[4], p[5]]); if (!asked(c) || fromSpine(c) > 110 || known.some(q => dist(q.p, c) < 10)) continue; known.push({ n: p[0].replace(/ (Dar es Salaam|DSM|Tanzania|Limited|Ltd\.?)( .*)?$/i, '').slice(0, 32), c: p[1] === 'hotel' ? 0x5A3A24 : 0x1F6E8C, food: false, p: c }); }
let grills = 0; for (const q of known) if (q.food && !raw.some(b => !b.gone && (b.f > 1 || b.w * b.d > 60) && dist([b.x, b.y], q.p) < Math.max(b.w, b.d) + 5)) {
  const c = q.p; let best; for (const g of around(segs, c[0], c[1], 2)) if (g[3].c !== 'busway' && !/link/.test(g[3].c)) { const d = segDist(c, g[0], g[1]) - g[2]; if (!best || d < best.d) best = { d, g }; } if (!best || best.d > 34) continue;
  const [, v] = nearestOn(c, [best.g[0], best.g[1]]), side = Math.sign(-(c[0] - v[2][0]) * v[1] + (c[1] - v[2][1]) * v[0]) || 1, out = [-v[1] * side, v[0] * side], e = Math.max(0, Math.min(dist(v[2], v[3]), (c[0] - v[2][0]) * v[0] + (c[1] - v[2][1]) * v[1]));
  spot: for (const step of [0, 5, -5, 10, -10, 15, -15]) for (const size of [1, 0.8]) for (const more of [2.4, 5]) {
    const w = 5 * size, d = 6.5 * size, o = best.g[2] + more + w, b = { x: v[2][0] + v[0] * (e + step) + out[0] * o, y: v[2][1] + v[1] * (e + step) + out[1] * o, ux: -out[0], uy: -out[1], w, d, h: 5, k: NONE, own: -7 }; if (pts(b).some(p => roadGap(p) < 1.7 || soaked(p)) || !free(b, 0.5, -7)) continue;
    for (const o of raw) if (!o.gone && hit(b, o, 0.4)) o.gone = true; stand(b); landmarks.push({ n: 'food_' + q.n.toLowerCase().replace(/ /g, ''), x: b.x, y: b.y, tx: b.ux, ty: b.uy, w, d }); named.push({ n: q.n, x: b.x + b.ux * (w - 0.9), y: b.y + b.uy * (w - 0.9), tx: -b.ux, ty: -b.uy, z: 4.35, w: d * 0.8, d: 5, c: q.c }); for (const e of [1, -1]) named.push({ n: q.n, x: b.x - b.uy * (d + 0.3) * e, y: b.y + b.ux * (d + 0.3) * e, tx: b.uy * e, ty: -b.ux * e, z: 4.35, w: w * 0.7, d: 5, c: q.c }); q.done = true; grills++; break spot;
  }
}
// ---- the bars on Coco Beach and in Masaki, by their real names and places from the open map: open huts under palm leaves. How each looks is our guess. ----
const BARS = [['Wavuvi Kempu', 39.28187, -6.76941, 0x1C6FA8, 1], ['The Reef', 39.28182, -6.76905, 0x1E7F78, 1], ['Coco Beach Mishkaki', 39.28202, -6.76898, 0xB3282D, 0.85], ['Pantaleo Barbeque', 39.28182, -6.76891, 0x8A4A1E, 0.85], ['Bravo Coco Beach', 39.28225, -6.76386, 0xC4501E, 1.6], ['Jeshini Mishkake', 39.28195, -6.76081, 0x2F7D4C, 0.85], ["O'Donovan's Reggae Bar", 39.28130, -6.75425, 0x1E6A3C, 1], ['Tango', 39.28091, -6.73751, 0x7A1F4C, 1], ['The Deck', 39.28047, -6.73773, 0x23466E, 1], ['Santorini Garden', 39.28024, -6.73790, 0x2467B0, 0.85]];
{
  const built = [], none = []; for (const [n, lon, lat, col, much] of BARS) {
    const c = P([lon, lat]); if (fromSpine(c) > 230) continue; let best; for (const g of around(segs, c[0], c[1], 3)) if (!/busway|link|service/.test(g[3].c)) { const d = segDist(c, g[0], g[1]) - g[2]; if (!best || d < best.d) best = { d, g }; } if (!best) { none.push(n); continue; }
    const s = best.g[3], f = resample(s.p, 2), i0 = f.reduce((b, p, i) => dist(p, c) < dist(f[b], c) ? i : b, 0), u0 = along(f, i0), side = Math.sign(-(c[0] - f[i0][0]) * u0[1] + (c[1] - f[i0][1]) * u0[0]) || 1; let done = false;
    spot: for (const size of [much, much * 0.8, 0.65]) for (let k = 0; k <= 22; k++) for (const e of k ? [1, -1] : [1]) for (const more of [2.6, 5, 9, 14]) {
      const i = i0 + k * e; if (i < 2 || i > f.length - 3) continue; const u = along(f, i), out = [-u[1] * side, u[0] * side], w = 5.2 * size, d = 6 * size, o = s.hw + more + w, b = { x: f[i][0] + out[0] * o, y: f[i][1] + out[1] * o, ux: -out[0], uy: -out[1], w, d, h: 5, k: NONE, own: -12 }; if (pts(b).some(p => roadGap(p) < 1.7 || soaked(p)) || !free(b, 0.6, -13)) continue;
      for (const o of raw) if (!o.gone && hit(b, o, 0.4)) o.gone = true; stand(b); landmarks.push({ n: 'beach_bar', x: b.x, y: b.y, tx: b.ux, ty: b.uy, w, d, c: col }); const big = (w / 6.6 + d / 8.6) / 2; named.push({ n, x: b.x + b.ux * w * 0.955, y: b.y + b.uy * w * 0.955, tx: -b.ux, ty: -b.uy, z: 3.1 * big, w: d * 0.8, d: 2.2 * big, c: col }); built.push(n); done = true; break spot;
    }
    if (!done) none.push(n);
  }
  console.log('beach bars', built.join(', ') || 'none', '| no room:', none.join(', ') || 'none');
}
const posta = P([39.2885, -6.8165]), kkoo = P([39.276, -6.819]), busy = p => dist(p, posta) < 560 || dist(p, kkoo) < 430;
const famous = new Map(town.named.map(n => [n[5], n])), STYLE = [[/Pension Fund|TPA One|RITA|Golden Jubilee|Mkapa Towers|Garden Avenue|Exim Tower|Central Railway Station/i, 3], [/Kilimanjaro|Social Security/i, 3], [/^Old Central Railway/i, ARCHES], [/Karimjee|Museum|Post Office/i, ARCHES]];
const first = new Map(); for (const b of raw) if (!first.has(b.own)) first.set(b.own, b.i);
for (const b of raw) b.gap = roadGap([b.x, b.y]);
const order = raw.filter(b => !b.gone && (b.gap < 26 || b.f >= 8 && fromSpine([b.x, b.y]) < 420)).sort((a, b) => b.f - a.f || a.gap - b.gap); let dropped = 0; const done = new Map(), bigs = [];
for (const b of order) {
  const name = famous.get(first.get(b.own)), r = road1([b.x, b.y])[1], major = r && !minor(r[3].c), h = seedOf(b.i), town1 = busy([b.x, b.y]), area = 4 * b.w * b.d;
  const f = b.f || (town1 && b.kind !== 'h' ? 2 + Math.floor(h * 3) : 1); let k;
  if (b.kind === 'm' || b.kind === 'c') k = b.i === first.get(b.own) ? b.kind === 'm' ? MOSQUE : CHURCH : ARCHES; else if (f >= 11) k = h < 0.45 ? 3 : Math.floor(h * 40) % 3; else if (f > 1) k = Math.floor(h * 40) % 4; else if (b.kind === 'i' || area > 260) k = WAREHOUSE; else if (b.kind === 'm' || b.kind === 'c') k = b.parts === 1 || b.i === first.get(b.own) ? b.kind === 'm' ? MOSQUE : CHURCH : ARCHES; else if (b.kind === 'b' || b.gap < 12 && (major || town1)) k = SHOP; else k = HOUSE;
  if (name) for (const [re, s] of STYLE) if (re.test(name[0])) k = s;
  b.k = k; b.h = f > 1 ? 3.6 + 3.2 * (f - 1) : k === WAREHOUSE ? 5 + 2 * h : k === ARCHES ? 5 : 2.9 + h * 0.9; if (k === ARCHES && f > 1) b.h = 6.4 * Math.ceil(f / 2); if (k === MOSQUE || k === CHURCH) b.h = k === MOSQUE ? 5.2 : 6;
  // halved outlines look mean next to a full size bus, so each one grows into the free ground around it
  let ok = false; const w0 = b.w, d0 = b.d, x0 = b.x, y0 = b.y;
  for (const grow of b.parts > 1 ? [1, 0.9] : [1.55, 1.35, 1.15, 1, 0.85]) {
    b.w = Math.max(1.6, w0 * grow); b.d = Math.max(1.6, d0 * grow); b.x = x0; b.y = y0;
    for (let t = 0; t < 14 && !ok; t++) {
      let low = 99, v; for (const p of pts(b)) { const [g, q] = road1(p); if (g < low) low = g, v = [q, p]; }
      if (low >= 1.7) { ok = free(b, 0.35, b.own); break; }
      const [, u] = nearestOn(v[1], [v[0][0], v[0][1]]), s = Math.sign(-(b.x - u[2][0]) * u[1] + (b.y - u[2][1]) * u[0]) || 1, m = 1.75 - low; b.x -= u[1] * s * m; b.y += u[0] * s * m; if (hyp(b.x - x0, b.y - y0) > 11) break;
    }
    if (ok) break;
  }
  if (!ok || pts(b).some(p => soaked(p))) { dropped++; continue; }
  stand(b);
  if (name && b.i === first.get(b.own) && asked([b.x, b.y]) && !/m|c/.test(b.kind) && (name[7] > 480 || f >= 6 || /hospital|clinic|hotel/i.test(name[0])) && !/school|college|universit|toilet|garage|proposed/i.test(name[0])) {
    const kind = /hospital|clinic|medical|dispensary/i.test(name[0]) ? 'hospital' : /hotel|\binn\b|sheraton|hyatt|tulip|southern sun|hilton|marriott|ramada|resort/i.test(name[0]) ? 'hotel' : /apartment|residen|flats|villa/i.test(name[0]) || b.kind === 'a' ? 'flats' : /plaza|mall|shopping|market|walk|centre$/i.test(name[0]) && f < 7 ? 'shops' : 'office';
    let best = null; for (const [nx, ny, w, dp] of [[-b.uy, b.ux, b.w, b.d], [b.uy, -b.ux, b.w, b.d], [b.ux, b.uy, b.d, b.w], [-b.ux, -b.uy, b.d, b.w]]) { const g = roadGap([b.x + nx * (dp + 1), b.y + ny * (dp + 1)]) - w * 0.3; if (!best || g < best.g) best = { g, nx, ny, w, dp }; }
    if (best.w > 2.6 && best.dp > 2.6) {
      const top = b.h = Math.max(4.4, 4.2 + 3.2 * (f - 1)), col = { hospital: [0x2F7F92, 0x3C7A5E], hotel: [0xEAD9B8, 0xE8CDB4], flats: [0xEBE3D2, 0xD9E0DC, 0xEAD6C4], shops: [0xD9A25E, 0x8FB0B8], office: [0xDFE6EA] }[kind]; b.k = NONE; done.set(b.own, 1); bigs.push([name[0], kind, f]);
      landmarks.push({ n: 'big_' + kind, x: b.x, y: b.y, tx: best.nx, ty: best.ny, w: best.dp, d: best.w, z: top, c: col[b.i % col.length] }); named.push({ n: name[0].replace(/ \[?\(?\d+\)?\]?$/, '').replace(/ Dar es Salaam$/i, '').slice(0, 36), x: b.x + best.nx * (best.dp - 0.9), y: b.y + best.ny * (best.dp - 0.9), tx: -best.nx, ty: -best.ny, z: Math.min(4.75, top + 0.4), w: Math.min(9, best.w * 0.8), d: 6, c: kind === 'hospital' ? 0x1F6E8C : kind === 'hotel' ? 0x5A3A24 : 0x1B3F5F }); continue;
    }
  }
  if (name && !done.has(b.own) && b.gap < 24 && (k !== HOUSE || /shop|hotel|bar|pharm|bank|hospital|police/i.test(name[0])) && name[0].length < 34 && !/toilet|residen|school|house$|guest/i.test(name[0])) {
    done.set(b.own, 1); let best = null; for (const [nx, ny, w, dp] of [[-b.uy, b.ux, b.w, b.d], [b.uy, -b.ux, b.w, b.d], [b.ux, b.uy, b.d, b.w], [-b.ux, -b.uy, b.d, b.w]]) { const g = roadGap([b.x + nx * (dp + 1), b.y + ny * (dp + 1)]); if (!best || g < best.g) best = { g, nx, ny, w, dp }; }
    if (best.g < 14) named.push({ n: name[0], x: b.x + best.nx * (best.dp + 0.25), y: b.y + best.ny * (best.dp + 0.25), tx: -best.nx, ty: -best.ny, z: b.h > 5 ? 3.75 : Math.min(b.h - 0.35, 3.3), w: best.w });
  }
}
console.log('big buildings by name', bigs.length, bigs.map(q => q.join(' ')).join(', '));
// the others put a big board in their colour on the building they are in; on a tower it hangs near the top
{
  const lost = []; for (const q of known) if (!q.done) {
    let best; for (const b of buildings) if (b.own >= 0 && b.gap < 40 && !b.board) { const d = Math.max(0, hyp(b.x - q.p[0], b.y - q.p[1]) - Math.min(b.w, b.d)) + (b.gap > 18 ? 6 : 0) - (b.h > 12 ? 4 : 0); if (d < 26 && (!best || d < best.d)) best = { d, b }; } if (!best) { lost.push(q.n); continue; }
    const b = best.b; let f; for (const [nx, ny, w, dp] of [[-b.uy, b.ux, b.w, b.d], [b.uy, -b.ux, b.w, b.d], [b.ux, b.uy, b.d, b.w], [-b.ux, -b.uy, b.d, b.w]]) { const e = roadGap([b.x + nx * (dp + 1), b.y + ny * (dp + 1)]) - w * 0.2; if (!f || e < f.e) f = { e, nx, ny, w, dp }; }
    const tall = b.h > 12, d = tall ? 11 : 4.5; b.board = true; if (b.k === HOUSE) b.k = SHOP; done.set(b.own, 1); q.done = true;
    for (let i = named.length - 1; i >= 0; i--) if (!tall && !named[i].c && hyp(named[i].x - b.x, named[i].y - b.y) < Math.max(b.w, b.d) + 0.4) named.splice(i, 1);
    named.push({ n: q.n, x: b.x + f.nx * (f.dp + (tall ? 0.7 : 0.3)), y: b.y + f.ny * (f.dp + (tall ? 0.7 : 0.3)), tx: -f.nx, ty: -f.ny, z: tall ? b.h - 2 : Math.max(3.9, Math.min(b.h - 0.2, 4.4)), w: f.w, d, c: q.c });
  }
  console.log('known names', known.map(q => q.n).join(', '), '| own restaurants', grills, '| no building', lost.join(', ') || 'none');
}
// real shops, banks, hotels and offices put their names on the front building closest to them
{
  const fronts = buildings.filter(b => b.own >= 0 && b.k !== HOUSE && b.gap < 18 && !done.has(b.own)), G = 40, g = new Map(), used = new Set(), names = new Set(); for (const b of fronts) { const k = Math.floor(b.x / G) + ',' + Math.floor(b.y / G); (g.get(k) || g.set(k, []).get(k)).push(b); }
  const SKIP = /religious|place_of_worship|gas_station|professional|corporate|home_service|real_estate|event|travel_service|media|design|b2b|civic|social|beach|bus_|transit|attorney|historic|building_or|supplier|family|technical|personal_care/; let n = 0;
  for (const p of town.places.slice().sort((a, b) => b[3] - a[3])) {
    if (p[3] < 70 || SKIP.test(p[1]) || p[0].length > 26 || p[0].length < 3 || !/^[\p{Script=Latin}0-9 &'’.,()+-]+$/u.test(p[0]) || /tanzania ltd|limited|online|dar es salaam$|\.(com|tz)|_|@/i.test(p[0]) || names.has(p[0].toLowerCase())) continue;
    const c = T([p[4], p[5]]); if (fromSpine(c) > 60) continue; let best; const x = Math.floor(c[0] / G), y = Math.floor(c[1] / G); for (let i = -1; i < 2; i++) for (let j = -1; j < 2; j++) for (const b of g.get(x + i + ',' + (y + j)) || []) if (!used.has(b)) { const d = hyp(b.x - c[0], b.y - c[1]) - Math.min(b.w, b.d); if (d < 14 && (!best || d < best.d)) best = { d, b }; }
    if (!best) continue; const b = best.b; let f = null; for (const [nx, ny, w, dp] of [[-b.uy, b.ux, b.w, b.d], [b.uy, -b.ux, b.w, b.d], [b.ux, b.uy, b.d, b.w], [-b.ux, -b.uy, b.d, b.w]]) { const e = roadGap([b.x + nx * (dp + 1), b.y + ny * (dp + 1)]); if (!f || e < f.e) f = { e, nx, ny, w, dp }; }
    if (f.e > 12 || f.w < 1.8) continue; used.add(b); names.add(p[0].toLowerCase()); n++; named.push({ n: p[0], x: b.x + f.nx * (f.dp + 0.25), y: b.y + f.ny * (f.dp + 0.25), tx: -f.nx, ty: -f.ny, z: b.h > 5 ? 3.75 : Math.min(b.h - 0.35, 3.3), w: f.w });
  }
  console.log('shop names', n);
}
// ---- tall signs at the road for petrol stations, restaurants and big shops, and billboards along the big roads --------------
// A sign carries the name of what stands there. A billboard shows one of the six wide pictures in ads.jpg, all made up; where the user wants it plain for now its number is -1. Neither may touch a building, a landmark or a road.
const boards = [];
{
  const box = (p, u, w, d) => ({ x: p[0], y: p[1], ux: u[0], uy: u[1], w, d }), clash = (p, u, half, low) => { for (const b of around(blds, p[0], p[1])) { if (hit(b, box(p, u, 0.4, 0.4), 0.3)) return true; if ((b.k === NONE || b.h > low - 1.2) && hit(b, box(p, u, 0.4, half), 0.3)) return true; } return false; };
  const put1 = (g, at, side, u, half, low, inner) => { const o = g[2] + inner + half, [a] = g, p = [a[0] + u[0] * at - u[1] * side * o, a[1] + u[1] * at + u[0] * side * o]; if (roadGap(p) < 1.9 || soaked(p) || onBridge(p) || clash(p, u, half, low) || boards.some(b => dist([b.x, b.y], p) < 7 + half) || lights.some(q => dist(q.p, p) < 6)) return null; for (const e of [-1, 1]) if (roadGap([p[0] - u[1] * half * e, p[1] + u[0] * half * e]) < 0.4) return null; return p; };
  let n = 0; const missing = []; for (const [name, c, col] of [...totems, ...landmarks.filter(l => l.n === 'landmark_ferry').map(l => ['Kigamboni Ferry', [l.x, l.y], 0x1C6FA8]), ...known.filter(q => q.done && q.food || (/mall|plaza|supermarket|centre|free market|village|discount/i.test(q.n))).map(q => [q.n, q.p, q.c])]) {
    let best; for (const g of around(segs, c[0], c[1], 2)) if (!/busway|link|service/.test(g[3].c)) { const d = segDist(c, g[0], g[1]) - g[2] + (minor(g[3].c) ? 14 : 0); if (!best || d < best.d) best = { d, g }; } if (!best || best.d > 44) continue;
    const g = best.g, L = dist(g[0], g[1]) || 1, u = [(g[1][0] - g[0][0]) / L, (g[1][1] - g[0][1]) / L], side = Math.sign(-(c[0] - g[0][0]) * u[1] + (c[1] - g[0][1]) * u[0]) || 1, at = Math.max(0, Math.min(L, (c[0] - g[0][0]) * u[0] + (c[1] - g[0][1]) * u[1])), half = Math.max(1.3, Math.min(2.5, 0.2 * name.length)), low = 5.2; let p;
    for (const inner of [0.7, 2]) for (const step of [9, -9, 6, -6, 13, -13, 17, -17, 3, -3, 21, -21]) p ||= put1(g, at + step, side, u, half, low, inner); if (!p) { missing.push(name); continue; }
    boards.push({ n: 'pylon', x: p[0], y: p[1], tx: u[0], ty: u[1], w: half, d: 0.95, z: low, c: col }); for (const e of [1, -1]) named.push({ n: name, x: p[0] + u[0] * 0.3 * e, y: p[1] + u[1] * 0.3 * e, tx: -u[0] * e, ty: -u[1] * e, z: low + 0.95, w: half, d: 3.6, c: col }); n++;
  }
  // a shop or a bank the open map has at the place of one of our landmarks carries the same name a second time, on the house next door
{ const SAME = { landmark_nbc: /^NBC/, landmark_rotana: /rotana/i, landmark_harbourview: /^harbour view/i, landmark_newafrica: /new africa|four points/i, landmark_boma: /^old boma/i, landmark_atiman: /^atiman/i, landmark_rita: /^rita/i, landmark_oldpost: /post office/i, landmark_zanzibar: /zanzibar ferry|azam (marine|sea)/i }; for (const l of landmarks) if (SAME[l.n]) for (let i = named.length; i--;) if (SAME[l.n].test(named[i].n) && named[i].n !== FRONT[l.n][2][0] && hyp(named[i].x - l.x, named[i].y - l.y) < 70) named.splice(i, 1); }
console.log('roadside signs', n, '| no room:', missing.join(', ') || 'none'); n = 0; let plain = 0;
  for (const s of strips) if (/^(trunk|primary|secondary)$/.test(s.c) && s.ln * s.hw > 7 || /^(Toure Drive|Kivukoni Front|Obama Road|Barack Obama Drive|Magogoni Street|Haile Selassie Road|Chole Road)$/.test(s.n) && s.p.some(asked)) { const f = resample(s.p, 4); for (let i = 14; i < f.length - 10; i++) {
    if (fromSpine(f[i]) > 14 || boards.some(b => b.n === 'billboard' && dist([b.x, b.y], f[i]) < (asked(f[i]) ? 0.55 : 1) * (170 + 190 * seedOf(Math.round(b.x) + 3 * Math.round(b.y))))) continue; const u = along(f, i), g = [f[i], f[i + 1], s.hw];
    for (const side of [-1, 1]) { const p = put1(g, 0, side, u, 4.6, 6.2, 0.9); if (!p) continue; if (s.one && side > 0 && strips.some(o => o !== s && o.c === 'busway' && lineDist(p, o.p) < 9)) continue; const back = side < 0 ? 1 : -1; boards.push({ n: 'billboard', x: p[0], y: p[1], tx: -u[0] * back, ty: -u[1] * back, w: 4.6, d: 2.3, z: 6.2, c: asked(p) ? (plain++, -1) : n++ % 6 }); break; }
  } }
  console.log('billboards', n, 'and plain ones', plain);
}

// ---- the second and third rows behind: real outlines further back, then made-up houses where the map shows none. Style + BACK means it is
// only looked at: no details, and nobody can drive into it.
const BACK = 20, DEEP = 95; let real = 0, madeUp = 0;
const wideGap = b => { let m = 99; for (const g of around(segs, b.x, b.y, 4)) m = Math.min(m, segDist([b.x, b.y], g[0], g[1]) - g[2]); return m; };
const placeBack = (b, f, h) => {
  if (!free(b, 0.5, -9) || pts(b).some(p => roadGap(p) < 2.2 || soaked(p))) return false;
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
    if (jangwani(q) || inYard(q) || roadGap(q) < 11 || fromSpine(q) > 260 || [...around(blds, q[0], q[1])].some(e => hyp(e.x - q[0], e.y - q[1]) < 5)) continue;
    if (placeBack({ x: q[0], y: q[1], ux: u[0], uy: u[1], w: 3.6 + g * 3, d: 3 + h * 1.6 }, busy(q) ? 2 + Math.floor(g * 3) : g > 0.86 ? 2 : 1, h)) madeUp++;
  }
}
console.log('row behind: real', real, 'made up', madeUp);
function seedOf(i) { const v = Math.sin(i * 12.9898) * 43758.5453; return v - Math.floor(v); }
{ const c = {}; for (const b of buildings) c[b.k] = (c[b.k] || 0) + 1; console.log('buildings', buildings.length, 'no room for', dropped, c, 'names', named.length); }

// ---- the real trees; which are mangoes and which are palms is a guess. Stalls and boats are made up. ----
const coast = p => { const x = Math.floor(p[0] / 100), y = Math.floor(p[1] / 100); let m = 100; for (let i = -1; i < 2; i++) for (let j = -1; j < 2; j++) for (const q of sands.get(x + i + ',' + (y + j)) || []) m = Math.min(m, dist(p, q)); return m; }, sands = new Map(), okTree = (t, g) => roadGap(t) > g && !soaked(t);
for (const p of resample([...water[0], water[0][0]], 5)) { const k = Math.floor(p[0] / 100) + ',' + Math.floor(p[1] / 100); (sands.get(k) || sands.set(k, []).get(k)).push(p); }
for (const v of town.trees) { const t = T(v); if (fromSpine(t) > 150) continue; const g = roadGap(t); if (g > 60) continue; if (g > 1.8 && !soaked(t)) trees.push([...t, R(1.9, 3.7), rnd() < (coast(t) < 60 ? 0.8 : 0.28) ? 1 : 0]); }
for (const s of strips) if (s.c !== 'busway') for (const side of [-1, 1]) { const line = resample(s.p, 2); for (let i = 3; i < line.length - 2; i += Math.floor(R(8, minor(s.c) ? 34 : 18))) { const u = along(line, i), o = side * (s.hw + 3.5), t = [line[i][0] - u[1] * o, line[i][1] + u[0] * o]; if (okTree(t, 1.7) && fromSpine(t) < 60) trees.push([...t, R(1.2, 1.6), rnd() < 0.5 ? 2 : 3]); } }
// the map has few trees, the city has many: shade along the streets and between the houses
const treeCells = new Map(); for (const t of trees) put(treeCells, t[0], t[1], t);
for (const s of strips) if (s.c !== 'busway' && s.c !== 'service') for (const side of [-1, 1]) { const line = resample(s.p, 2); for (let i = 4; i < line.length - 3; i += 3) {
  const h = seedOf(i * 17 + side * 5 + Math.round(line[i][1])), g = seedOf(h * 733 + i); if (h > 0.62) continue; const u = along(line, i), o = side * (s.hw + 2.6 + g * g * 34), t = [line[i][0] - u[1] * o, line[i][1] + u[0] * o], r = 1.7 + 1.7 * seedOf(g * 511);
  if (!okTree(t, 2.4) || fromSpine(t) > 90 || [...around(treeCells, t[0], t[1])].some(e => e[3] < 2 ? Math.abs(e[0] - t[0]) < 4.5 && Math.abs(e[1] - t[1]) < 4.5 : dist(e, t) < 3)) continue; const e = [...t, r, h < 0.13 || coast(t) < 80 ? 1 : 0]; trees.push(e); put(treeCells, t[0], t[1], e); } }
for (let i = 0; i < 600; i++) { const q = [posta[0] + R(-250, 1000), posta[1] + R(-100, 1300)]; if (wet(q) && coast(q) > 6 && i % 6 === 0) trees.push([...q, 3.2, 4]); }
for (const p of resample(water[0], 11)) { const q = [p[0] + R(-3, 3), p[1] + R(-3, 3)]; if (fromSpine(p) < 140 && okTree(q, 1.8)) trees.push([...q, R(2.4, 3.6), 1]); }
{ const open = yards.filter(y => y.poly), kept = open.length ? trees.filter(t => !open.some(y => within(y.poly, t))) : trees; if (kept.length < trees.length) { console.log('trees out of the line of sight', trees.length - kept.length); trees.splice(0, trees.length, ...kept); } }
// ---- daladala stops: where the open map has a bus stop, on the kerb of the nearest street. Where there is room a shelter with a bench, else only the sign. ----
// Their names and places are real; which of them have a shelter is not known, so room decides.
const waits = [];   // tx, ty: towards the street; w, d: half its depth and half its length
{
  const NAMELESS = /^(uda|bus|taxi|stop|stand|kituo|bus stand|bus stop|daladala|dullah stationery|buses going.*)$/i, seen = []; let signsOnly = 0;
  for (const q of town.stops) {
    const c = T([q[1], q[2]]); if (fromSpine(c) > 60) continue; if (/\bbrt\b|mwendokasi|\budart\b|express|coach|buses|kimbinyiko|office/i.test(q[0])) continue;   // the last ones are offices of long-distance coaches
    let best; for (const g of around(segs, c[0], c[1], 2)) if (!/busway|link|service/.test(g[3].c)) { const d = Math.abs(segDist(c, g[0], g[1]) - g[2]) + (minor(g[3].c) ? 5 : 0); if (!best || d < best.d) best = { d, g }; } if (!best || best.d > 24) continue;
    const s = best.g[3], f = resample(s.p, 2), i0 = f.reduce((b, p, i) => dist(p, c) < dist(f[b], c) ? i : b, 0), u0 = along(f, i0), was = Math.sign(-(c[0] - f[i0][0]) * u0[1] + (c[1] - f[i0][1]) * u0[0]) || -1, side = s.one ? -1 : was;   // people drive on the left, so the kerb of a divided road is the left one
    if (seen.some(o => dist(o.c, c) < 45 && o.s === s && o.side === side)) continue;
    let name = (SAY[q[0]] || q[0]).replace(/\(Nyerere\)/, 'Nyerere').replace(/ *\(.*$/, '').replace(/ ?(bus|daladala)? ?(stops?|stands?|station)( and.*)?$/i, '').trim().replace(/(^| )[a-z]/g, v => v.toUpperCase()).slice(0, 22); name = { African: 'Africana', Science: 'Sayansi', Drai: 'Drive In' }[name] || name;   // one stop, written in two ways
    // every sort of place along 30 m of kerb: first with room for a shelter, then for the sign alone
    const look = (half, deep, backs) => { for (const back of backs) for (let k = 0; k <= 15; k++) for (const e of k ? [1, -1] : [1]) {
      const i = i0 + k * e; if (i < 4 || i > f.length - 5) continue; const u = along(f, i), o = side * (s.hw + back), p = [f[i][0] - u[1] * o, f[i][1] + u[0] * o], b = { x: p[0], y: p[1], ux: u[0], uy: u[1], w: half, d: deep };
      if (Math.abs(along(f, i - 3)[0] * u[0] + along(f, i - 3)[1] * u[1]) < 0.995 || Math.abs(along(f, i + 3)[0] * u[0] + along(f, i + 3)[1] * u[1]) < 0.995) continue;   // a straight piece
      if (pts(b).some(z => roadGap(z) < back - deep - 0.25 || soaked(z)) || !free(b, 0.25, -7) || onBridge(p) || s.lift?.(f[i]) > 0.05 || routes.some(r => dist(r.p[0], p) < 26 || dist(r.p.at(-1), p) < 14)) continue;
      if (boards.some(z => dist([z.x, z.y], p) < half + 1.8) || lights.some(z => dist(z.p, p) < half + 4) || landmarks.some(l => dist([l.x, l.y], p) < Math.min(l.w, l.d) + 3) || waits.some(z => dist([z.x, z.y], p) < 30)) continue;
      return { x: p[0], y: p[1], tx: u[1] * side, ty: -u[0] * side, w: deep, d: half };
    } };
    const spot = look(minor(s.c) ? 3 : 4.4, 1.2, [2.9, 2.4, 2]) || look(0.4, 0.2, [0.75]); if (!spot) continue; if (spot.d < 1) signsOnly++;
    seen.push({ c, s, side }); waits.push({ n: NAMELESS.test(name) ? '' : name, ...spot });
  }
  console.log('daladala stops', waits.length, 'of them only a sign', signsOnly, '|', waits.map(z => z.n || '?').join(', '));
}
const clear = trees.filter(t => { if (dist(t, routes[0].p[0]) < 26) return false; // room for the camera to circle the start
  if (landmarks.some(l => dist([l.x, l.y], t) < Math.max(l.w, l.d) + 7)) return false; // keep the landmarks in view
  for (const b of boards) { const dx = t[0] - b.x, dy = t[1] - b.y, far = Math.abs(dx * b.tx + dy * b.ty), off = Math.abs(-dx * b.ty + dy * b.tx); if (far < (b.n === 'pylon' ? 14 : 30) && off < b.w + 1.5 && t[3] < 2 || far < 2.5 && off < 2.5) return false; } // signs can be read from the road
  if (waits.some(z => dist([z.x, z.y], t) < z.d + (t[3] < 2 ? 1.6 : 2.2))) return false;
  for (const b of around(blds, t[0], t[1])) if (hit(b, { x: t[0], y: t[1], ux: 1, uy: 0, w: 1, d: 1 }, 0)) return false; return true; });

// ---- road conditions: pothole stretches, placed by distance along a route -----
const at = (r, km) => { const f = resample(r.p, 2), i = Math.min(f.length - 3, Math.round(km * 1000 * SCALE / 2)); const a = f[i], b = f[i + 2], L = dist(a, b); return { p: a, t: [(b[0] - a[0]) / L, (b[1] - a[1]) / L] }; };
const blocks = [];
for (const s of strips) if (s.c === 'busway' && s.p.some(jangwani)) { const f = resample(s.p, 2.1); for (let i = 1; i < f.length - 1; i++) { const u = along(f, i), o = s.hw + 0.2, p = [f[i][0] + u[1] * o, f[i][1] - u[0] * o]; if (jangwani(p) && strips.every(q => q === s || q.c === 'busway' && lineDist(p, q.p) > q.hw + 0.1 || q.c !== 'busway' && lineDist(p, q.p) > q.hw - 0.5) && !onBridge(p)) blocks.push([p[0], p[1], u[0] * 100, u[1] * 100]); } }
for (const l of torn) { const f = resample(offset(l, TORN + 0.75), 3.1); for (let i = 0; i < f.length; i++) { const u = along(f, i); if (roadGap(f[i]) > 0.05) blocks.push([...f[i], u[0] * 100, u[1] * 100]); } }
console.log('concrete blocks', blocks.length);
const holes = [];
// each way has a few bad stretches, on the smaller roads if it has any: the big ones are kept well
const bad = routes.flatMap((r, ri) => { const km = len(r.p) / SCALE / 1000, f = []; for (let k = 0.6; k < km - 0.8; k += 0.4) { const big = /trunk|primary/.test(road1(at(r, k).p)[1]?.[3].c); f.push([ri, k, k + 0.22 + 0.3 * seedOf(k * 91 + ri), seedOf(k * 37 + ri * 5) + (big ? 1 : 0)]); } return f.sort((x, y) => x[3] - y[3]).slice(0, Math.round(km / 4)); });
for (const [ri, from, to] of bad)
  for (let km = from; km < to; km += 0.011) { const { p, t } = at(routes[ri], km), o = R(-4.6, 4.6), h = [p[0] - t[1] * o, p[1] + t[0] * o, R(0.6, 1.25)]; if (holes.every(q => dist(q, h) > 2.6) && !onBridge(h)) holes.push(h); }
// ---- traffic police: each one is a spot on a road and the way its traffic goes. World finds the kerb he stands on. ----
const police = [], post = (p, t, apart) => { if (police.every(q => dist(q, p) > apart) && !onBridge(p)) police.push([p[0], p[1], t[0] * 100, t[1] * 100]); };
for (const r of routes) { const km = r.p.slice(1).reduce((s, p, i) => s + dist(r.p[i], p), 0) / SCALE / 1000; for (const f of [0.14, 0.38, 0.62, 0.86]) { const { p, t } = at(r, km * f); post(p, t, 190); } }
// some one-way streets are watched near the end where wrong-way drivers would come in, the others are not
for (const s of strips) if (s.one && s.c !== 'busway' && !/link|service/.test(s.c)) { const f = resample(s.p, 2); if (f.length < 60) continue; const i = f.length - 22, p = f[i]; if (routes.some(r => lineDist(p, r.p) < 120)) post(p, along(f, i), 240); }
console.log('police', police.length);

// ---- neighbourhood names (approximate centres, please correct) ----------------------------------
const places = [['Posta', 39.2895, -6.8172], ['Kivukoni', 39.2950, -6.8180], ['Ferry', 39.2985, -6.8196], ['Magogoni', 39.2975, -6.8165], ['Stesheni', 39.2852, -6.8225], ['Gerezani', 39.2815, -6.8268], ['Bandari', 39.2845, -6.8309], ['Kurasini', 39.2856, -6.8385], ['Mgulani', 39.2823, -6.8480], ['Sabasaba', 39.2788, -6.8575], ['Mtoni', 39.2755, -6.8685], ['Kwa Aziz Ali', 39.2698, -6.8785], ['Mtongani', 39.2695, -6.8880], ['Mission', 39.2682, -6.8965], ['Zakhem', 39.2696, -6.9050], ['Rangi Tatu', 39.2704, -6.9160], ['Mnazi Mmoja', 39.2812, -6.8195], ['Kisutu', 39.2835, -6.8135], ['Kariakoo', 39.2755, -6.8175], ['Fire', 39.2780, -6.8150], ['Upanga', 39.2820, -6.8060], ['Selander', 39.2814, -6.7965], ['Oysterbay', 39.2760, -6.7800], ['Morocco', 39.2632, -6.7779], ['Victoria', 39.2540, -6.7786], ['Makumbusho', 39.2466, -6.7770], ['Mwenge', 39.2290, -6.7690], ['Lugalo', 39.2230, -6.7520], ['Kawe', 39.2330, -6.7330], ['Mikocheni', 39.2520, -6.7640], ['Tangi Bovu', 39.2150, -6.7290], ['Mbezi Beach', 39.2085, -6.7060], ['Goba', 39.1800, -6.7450], ['Mlimani City', 39.2212, -6.7735], ['Makongo', 39.2060, -6.7580], ['Africana', 39.2090, -6.7100], ['Kunduchi', 39.2030, -6.6890], ['Tegeta', 39.1900, -6.6690],
  ['Jangwani', 39.2690, -6.8112], ['Magomeni', 39.2590, -6.8075], ['Usalama', 39.2536, -6.8056], ['Mwembechai', 39.2491, -6.8040], ['Kagera', 39.2445, -6.8024], ['Manzese', 39.2350, -6.7990], ['Tip Top', 39.2298, -6.7979], ['Urafiki', 39.2241, -6.7969], ['Shekilango', 39.2180, -6.7953], ['Ubungo', 39.2084, -6.7924], ['Kibo', 39.1968, -6.7904], ['Bucha', 39.1821, -6.7890], ['Korogwe', 39.1768, -6.7870], ['Kimara', 39.1665, -6.7868], ['Mbezi Mwisho', 39.1127, -6.7857], ['Kigogo', 39.2500, -6.8180], ['Mabibo', 39.2250, -6.8080],
  ['Kamata', 39.2745, -6.8290], ['Keko', 39.2690, -6.8360], ["Chang'ombe", 39.2620, -6.8400], ['Buguruni', 39.2460, -6.8340], ['Tazara', 39.2448, -6.8450], ['Vingunguti', 39.2330, -6.8490], ['Kipawa', 39.2180, -6.8570], ['Airport', 39.2060, -6.8640], ['Banana', 39.1893, -6.8714], ['Ukonga', 39.1785, -6.8745], ['Tabata', 39.2300, -6.8290], ['Ilala', 39.2580, -6.8240], ['Uhasibu', 39.2795, -6.8600], ['Darajani', 39.2965, -6.8589], ['Kigamboni', 39.3030, -6.8245], ['Tungi', 39.3080, -6.8400],
  ['Ocean Road', 39.2945, -6.8074], ['Coco Beach', 39.2816, -6.7700], ['Masaki', 39.2820, -6.7490], ['Msasani', 39.2706, -6.7640], ['Kinondoni', 39.2680, -6.7906], ['Tabata Relini', 39.2310, -6.8253], ['Tabata Bima', 39.2211, -6.8305], ['Kimanga', 39.2050, -6.8281]].map(([n, x, y]) => [n, ...P([x, y]).map(v => Math.round(v))]).filter(p => fromSpine([p[1], p[2]]) < 130);

// ---- how many people are on each street: people per 100 metres of it, both sides together, every CROWD_STEP metres ----
// Kariakoo rests on published figures: more than 200,000 people a day (Kariakoo Market Corporation, told to TRT Afrika) and 13,000 to 15,000 vendors
// (The Citizen, 3 March 2026). Nobody has published a count for one street. PACKED are the streets that reports name.
// Everywhere else the open map ranks the streets: shops, malls, offices, schools and bus stops close by. How many people that makes is our own scale.
// The open map knows few shops in some places that everybody in Dar knows as busy. HEARD gives those a floor, and is our estimate too.
const CROWD_STEP = 40, MARKET = P([39.27498, -6.8198]), FULL = 230, THIN = 380, PACKED = /[CK]ongo|Nyamwezi|Sik?uk?uk?uu|Mchikichi|Agg?rey/i;
const HEARD = { Posta: [25, 260], 'Mnazi Mmoja': [30, 170], Kisutu: [25, 150], Gerezani: [28, 140], Kamata: [20, 120], 'Rangi Tatu': [36, 190], 'Kwa Aziz Ali': [28, 150], Mtoni: [20, 120], Manzese: [36, 200], 'Tip Top': [34, 150], Magomeni: [25, 150], Shekilango: [20, 130], Ubungo: [34, 180], Kimara: [30, 150], 'Mbezi Mwisho': [36, 220], Buguruni: [36, 180], Ilala: [30, 150], Vingunguti: [20, 130], Banana: [25, 130], Ukonga: [25, 170], Mwenge: [36, 190], Makumbusho: [28, 160], 'Mlimani City': [30, 170], Tegeta: [30, 170], 'Coco Beach': [20, 150], Kivukoni: [24, 150], Ferry: [36, 130], 'Tabata Relini': [28, 140], 'Tabata Bima': [28, 150] };
const draws = [...town.places.map(p => [T([p[4], p[5]]), /store|shopping|restaurant|eatery|cafe|bar$|beauty|bank|printing/.test(p[1]) ? 1 : /mall|market|transit/.test(p[1]) ? 3 : /college|hospital|government|learning/.test(p[1]) ? 1 : 0.3]), ...town.stops.map(s => [T([s[1], s[2]]), 2.5]), ...stations.map(z => [[z.x, z.y], 3])];
const drawn = new Map(); for (const d of draws) { const k = Math.floor(d[0][0] / 80) + ',' + Math.floor(d[0][1] / 80); drawn.set(k, [...drawn.get(k) || [], d]); }
function crowd(p, s) {
  if (s.c === 'busway' || s.c === 'service' || /_link/.test(s.c)) return 0; let pull = 0; const i = Math.floor(p[0] / 80), j = Math.floor(p[1] / 80);
  for (let a = i - 1; a <= i + 1; a++) for (let b = j - 1; b <= j + 1; b++) for (const [q, w] of drawn.get(a + ',' + b) || []) pull += w * Math.max(0, 1 - dist(p, q) / 80);
  let most = Math.max(/trunk|primary/.test(s.c) ? 3 : 5, Math.min(36, 3 + 2.6 * pull)); for (const [n, x, y] of places) if (HEARD[n]) most = Math.max(most, HEARD[n][0] * Math.min(1, 1.6 * Math.max(0, 1 - dist(p, [x, y]) / HEARD[n][1])));
  const d = dist(p, MARKET); if (d < THIN) most = Math.max(most, (PACKED.test(s.n) || d < 90 ? 170 : 75) * Math.min(1, (THIN - d) / (THIN - FULL))); return Math.round(most);
}
for (const s of strips) { const L = s.p.slice(1).reduce((a, p, i) => a + dist(s.p[i], p), 0), f = resample(s.p, 2); s.crowd = Array.from({ length: Math.floor(L / CROWD_STEP) + 2 }, (_, k) => crowd(f[Math.min(f.length - 1, k * CROWD_STEP / 2)], s)); }
{ const at = places.map(([n, x, y]) => [n, Math.max(0, ...strips.flatMap(s => s.p.filter(p => dist(p, [x, y]) < 60).map(p => crowd(p, s))))]).filter(q => q[1]).sort((a, b) => b[1] - a[1]); console.log('people per 100 m:', at.map(q => q.join(' ')).join(', ')); }

// ---- how many seconds of driving are left to each finish, from points along every street -------------
const left = [];
{
  const back = races.map(r => {
    // search outwards from the finish, against the direction of travel
    const e = routes.find(q => q.race === r).p.at(-1), t = nearNode(e), D = new Map([[t, 0]]), open = new Heap(), done = new Set(); open.push(t, 0);
    while (open.a.length) { const [d, u] = open.pop(); if (done.has(u)) continue; done.add(u); for (const [k, c] of net.get(u).back) if (d + c < (D.get(k) ?? 1e9)) { D.set(k, d + c); open.push(k, d + c); } }
    const G = 40, g = new Map(); for (const [k, v] of net) if (D.has(k)) { const q = Math.floor(v.p[0] / G) + ',' + Math.floor(v.p[1] / G); (g.get(q) || g.set(q, []).get(q)).push([v.p, D.get(k)]); }
    return p => { let b = 1e9; const x = Math.floor(p[0] / G), y = Math.floor(p[1] / G); for (let i = -3; i < 4; i++) for (let j = -3; j < 4; j++) for (const [q, d] of g.get(x + i + ',' + (y + j)) || []) { const e = dist(p, q); if (e < 110) b = Math.min(b, d + e / 14 * 1.2); } return b > 1e8 ? -1 : b; };
  });
  const seen = new Set(); for (const s of strips) for (const p of resample(s.p, 40)) { const k = Math.round(p[0] / 25) + ',' + Math.round(p[1] / 25); if (seen.has(k)) continue; seen.add(k); const v = back.map(f => Math.round(f(p))); if (v.every(x => x >= 0)) left.push(Math.round(p[0]), Math.round(p[1]), ...v); }
}

// ---- street signs where two differently named streets meet, on the corner --------------------------
// A sign stands on the corner that the three roads of the races stay away from most, because a driver cuts the corner he turns at. Close to those roads there is never a wall right behind it, where a vehicle would get stuck between the two. Against a wall it stands close to the kerb, elsewhere further back.
const paths = new Map(); for (const r of routes) for (const p of resample(r.p, 3)) put(paths, p[0], p[1], p);
const passed = q => { let m = CELL; for (const p of around(paths, q[0], q[1])) m = Math.min(m, dist(p, q)); return m; };
const signs = []; for (const c of CROSSINGS) if (c.n && c.at.length) { const [s, m] = c.at.find(([s]) => /trunk|primary|secondary/.test(s.c)) || c.at[0], f = resample(s.p, 2), i = f.reduce((b, p, k) => dist(p, m) < dist(f[b], m) ? k : b, 0); for (let k = Math.max(1, i - 20); k > 1; k--) { const t = along(f, k), q = [f[k][0] + t[1] * (s.hw + 1.4), f[k][1] - t[0] * (s.hw + 1.4)]; if (s.lift?.(f[k]) > 0.05 || roadGap(q) < 0.3) continue; signs.push({ n: c.n, q, t }); break; } }
for (const [i, a] of strips.entries()) if (a.n && a.c !== 'service') for (const b of strips.slice(i + 1)) if (b.n && b.n !== a.n && b.c !== 'service') {
  let hit; for (const p of resample(a.p, 3)) { const d = lineDist(p, b.p); if (d < 2.5 && (!hit || d < hit.d)) hit = { d, p }; } if (!hit) continue;
  for (const [s, o] of [[a, b], [b, a]]) {
    const f = resample(s.p, 3); let k = 0; f.forEach((p, j) => { if (dist(p, hit.p) < dist(f[k], hit.p)) k = j; }); const u = f[Math.max(0, k - 2)], v = f[Math.min(f.length - 1, k + 2)], L = dist(u, v) || 1, t = [(v[0] - u[0]) / L, (v[1] - u[1]) / L];
    let spot; for (const e of [1, -1]) for (const c of [1, -1]) for (const back of [2.4, 1.4]) { const q = [hit.p[0] + t[0] * e * (o.hw + 7) - t[1] * c * (s.hw + back), hit.p[1] + t[1] * e * (o.hw + 7) + t[0] * c * (s.hw + back)], far = passed(q); if (roadGap(q) > (back > 2 ? 2 : 0.3) && free({ x: q[0], y: q[1], ux: 1, uy: 0, w: 0.2, d: 0.2 }, far > 6 ? 0.3 : 1.8) && (!spot || far > spot.far) && signs.every(z => dist(z.q, q) > 9 && (z.n !== names0(s) || dist(z.q, q) > 45))) spot = { q, far }; }
    if (spot) signs.push({ n: names0(s), q: spot.q, t });
  }
}
function names0(s) { return s.n; }
const I = v => Math.round(v * 10), flat = l => l.flatMap(p => [I(p[0]), I(p[1])]);
const names = [...new Set(strips.map(s => s.n))];
// Plain arrays of integers in decimetres, so Unity's JsonUtility and the server can both read it.
const map = {
  attribution: 'Map © OpenStreetMap contributors, Overture Maps (ODbL)', names,
  roads: strips.map(s => ({ n: names.indexOf(s.n), c: s.c, hw: I(s.hw), one: s.one, ln: s.ln, p: flat(s.high || s.p), up: s.high ? s.high.map(p => Math.round(s.lift(p) * 100)) : [], cr: s.crowd })),
  ground: { ...ground, x: I(ground.x), y: I(ground.y), step: I(ground.step) },
  routes: races.map(r => ({ id: r.id, from: r.from, to: r.to, suggest: r.suggest, ways: routes.filter(q => q.race === r).map(q => ({ name: q.name, km: Math.round(len(q.p) / SCALE / 100) / 10, secs: Math.round(q.time), p: flat(rdp(q.p, 0.3)) })) })),
  buildings: buildings.flatMap(b => [I(b.x), I(b.y), Math.round(b.ux * 1000), Math.round(b.uy * 1000), I(b.w), I(b.d), I(b.h), b.k]),
  trees: clear.flatMap(t => [I(t[0]), I(t[1]), I(t[2]), t[3]]), water: flat(water[0]), rivers: rivers.map(v => ({ hw: I(v.hw), p: flat(rdp(v.p, 0.3)) })), works: torn.map(l => ({ hw: I(TORN), p: flat(rdp(l, 0.2)) })),
  lights: lights.flatMap(q => [q.junction, q.i, q.dir, I(q.at), q.group, I(q.side)]),
  blocks: blocks.flatMap(b => b.map(I)), holes: holes.flatMap(h => h.map(I)), police: police.flatMap(h => h.map(I)),
  landmarks: landmarks.map(l => ({ n: l.n, x: I(l.x), y: I(l.y), tx: Math.round(l.tx * 1000), ty: Math.round(l.ty * 1000), w: I(l.w), d: I(l.d), ...(l.z ? { z: I(l.z) } : {}), ...(l.c ? { c: l.c } : {}) })), left,
  boards: boards.map(b => ({ n: b.n, x: I(b.x), y: I(b.y), tx: Math.round(b.tx * 1000), ty: Math.round(b.ty * 1000), w: I(b.w), d: I(b.d), z: I(b.z), c: b.c })),
  waits: waits.filter(z => ![...Array(police.length).keys()].some(i => dist(police[i], [z.x, z.y]) < 13) && !signs.some(q => dist(q.q, [z.x, z.y]) < z.d + 1)).map(z => ({ n: z.n, x: I(z.x), y: I(z.y), tx: Math.round(z.tx * 1000), ty: Math.round(z.ty * 1000), w: I(z.w), d: I(z.d) })),
  stops: stations.filter(z => z.gap).map(z => ({ n: z.n, x: I(z.x), y: I(z.y), tx: Math.round(z.ux * 1000), ty: Math.round(z.uy * 1000), w: I(z.w), d: I(z.d) })),
  named: named.map(z => ({ n: z.n, x: I(z.x), y: I(z.y), tx: Math.round(z.tx * 1000), ty: Math.round(z.ty * 1000), z: I(z.z), w: I(z.w), d: I(z.d || 0), ...(z.c ? { c: z.c } : {}) })), signs: signs.map(z => ({ n: z.n, x: I(z.q[0]), y: I(z.q[1]), tx: Math.round(z.t[0] * 100), ty: Math.round(z.t[1] * 100) })),
  places: places.map(([n, x, y]) => ({ n, x, y })),
};
mkdirSync(new URL('.', out), { recursive: true }); writeFileSync(out, gzipSync(JSON.stringify(map), { level: 9 }));
if (!existsSync(file(name + '.meta'))) writeFileSync(file(name + '.meta'), `fileFormatVersion: 2\nguid: ${createHash('md5').update(name).digest('hex')}\n`); // Unity wants one beside every file
console.log({ strips: strips.length, buildings: buildings.length, trees: clear.length, routes: map.routes.map(r => r.id + ': ' + r.ways.map(w => `${w.name} ${w.km}km ${w.secs}s`).join(', ')) });
if (process.env.MAP_DEBUG) writeFileSync(process.env.MAP_DEBUG, JSON.stringify({ strips, stations, water: water[0], b: buildings.map(b => [b.x, b.y, b.ux, b.uy, b.w, b.d, b.h, b.k]) }));
