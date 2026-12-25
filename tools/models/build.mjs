// Turns free CC0 models from mint.gg into what the game loads: Resources/Models/<name>.bytes (the shape) and
// <name>.jpg / <name>_m.png (colours; direction, roughness and, in alpha, what is not bare metal). Downloads what is missing into the work folder.
//   npm install && node tools/models/build.mjs <work folder> [name ...]
import { NodeIO } from '@gltf-transform/core';
import { ALL_EXTENSIONS } from '@gltf-transform/extensions';
import { MeshoptSimplifier } from 'meshoptimizer';
import sharp from 'sharp';
import { wear } from './wear.mjs';
import { existsSync, mkdirSync, readFileSync, writeFileSync } from 'node:fs';

// name in the game, model at mint.gg/free-3d-models/, length in metres, triangles, new colours: [from hue, to hue, how far around it, more or less colour, lighter or darker, make pale windows dark], height, [width, height] to squeeze it to
const LIST = [
  ['daladala', 'passenger-minibus', 6.3, 9000],
  ['boda', 'motorcycle-taxi-with-rider', 2.35, 9000],
  ['bajaji', 'auto-rickshaw', 3.0, 8000, [135, 215, 60, 0.95, 1.05]],
  ['traffic_daladala', 'turkish-dolmus-minibus', 6.2, 5000],
  ['traffic_boda', 'motorcycle-taxi-with-rider', 2.35, 5500, [18, 75, 22, 0.9, 1.1]],
  ['traffic_bajaji', 'auto-rickshaw', 3.0, 5000, [135, 4, 60, 0.95, 1.0]],
  ['traffic_car_white', 'white-suv', 4.5, 4500],
  ['traffic_car_silver', '1990s-family-sedan', 4.35, 4500, [160, 210, 80, 0.12, 1.65, true]],
  ['traffic_car_red', '1990s-minivan', 4.5, 4500, [190, 357, 50, 1.25, 1.3]],
  ['traffic_car_blue', 'blue-hatchback-car', 4.1, 4500],
  ['traffic_taxi', 'white-taxi-sedan', 4.3, 4500],
  ['traffic_truck', 'cargo-lorry', 8.4, 6000, null, 0, [2.9, 3.5]],
  ['traffic_brt', 'blue-city-bus', 12, 5000, null, 0, [2.95, 3.35]],
  ['police_car', 'police-pickup-truck', 5.1, 4500],
  ['soldier', 'world-war-i-soldier', 0, 5000, null, 2.6],
];
// the daladala comes with a bare back: a window and tail lights, on the part of its picture where the back is (its roof side is on the left)
const BACK = `<svg xmlns="http://www.w3.org/2000/svg" width="1024" height="1024"><defs><linearGradient id="g"><stop offset="0" stop-color="#1b2228"/><stop offset="0.55" stop-color="#3d4850"/><stop offset="1" stop-color="#232a30"/></linearGradient></defs>
  <rect x="746" y="806" width="84" height="178" rx="12" fill="#15181b"/><rect x="750" y="810" width="76" height="170" rx="9" fill="url(#g)"/><rect x="750" y="893" width="76" height="4" fill="#15181b"/>
  <rect x="884" y="790" width="22" height="20" rx="3" fill="#b3170f"/><rect x="884" y="811" width="22" height="9" rx="2" fill="#e08a1c"/><rect x="884" y="980" width="22" height="20" rx="3" fill="#b3170f"/><rect x="884" y="970" width="22" height="9" rx="2" fill="#e08a1c"/></svg>`;
const [work, ...only] = process.argv.slice(2), out = new URL('../../unity/Assets/Resources/Models/', import.meta.url); mkdirSync(out, { recursive: true }); mkdirSync(work, { recursive: true });
const io = new NodeIO().registerExtensions(ALL_EXTENSIONS); await MeshoptSimplifier.ready;

// years on the road: how much dust, scratches and rust, and which colours are paint, as [red, green, blue] 0..1 of the picture
const white = (r, g, b) => Math.min(r, g, b) > 0.72 || (r > 0.55 && r - g > 0.3), strong = (r, g, b) => Math.max(r, g, b) - Math.min(r, g, b) > 0.3;
const WORN = { daladala: [1, white], boda: [1, () => false], bajaji: [1, strong], traffic_daladala: [0.8, (r, g, b) => white(r, g, b) || strong(r, g, b)], traffic_boda: [0.8, () => false], traffic_bajaji: [0.8, strong] };

for (const [name, slug, length, want, paint, height, fit] of LIST) {
  if (only.length && !only.includes(name)) continue; const file = `${work}/${slug}.glb`;
  if (!existsSync(file)) { const r = await fetch('https://mint.gg/free-3d-models/download/' + slug); if (!r.ok) throw new Error(slug + ' ' + r.status); writeFileSync(file, Buffer.from(await r.arrayBuffer())); }
  const doc = await io.readBinary(new Uint8Array(readFileSync(file))), prim = doc.getRoot().listMeshes()[0].listPrimitives()[0], mat = prim.getMaterial();
  const P = Float32Array.from(prim.getAttribute('POSITION').getArray()), N = new Float32Array(P.length), U = new Float32Array(P.length / 3 * 2), e = [];
  for (let i = 0; i < P.length / 3; i++) { prim.getAttribute('NORMAL').getElement(i, e); N.set(e.slice(0, 3), 3 * i); prim.getAttribute('TEXCOORD_0').getElement(i, e); U.set(e.slice(0, 2), 2 * i); }
  const A = new Float32Array(P.length / 3 * 5); for (let i = 0; i < P.length / 3; i++) A.set([N[3 * i], N[3 * i + 1], N[3 * i + 2], U[2 * i], U[2 * i + 1]], 5 * i);
  // fewer triangles, minding the pictures on them
  let [tri, error] = MeshoptSimplifier.simplifyWithAttributes(Uint32Array.from(prim.getIndices().getArray()), P, 3, A, 5, [0.3, 0.3, 0.3, 0.6, 0.6], null, want * 3, 0.03);
  if (tri.length > want * 3 * 1.15) [tri, error] = MeshoptSimplifier.simplifyWithAttributes(Uint32Array.from(prim.getIndices().getArray()), P, 3, A, 5, [0.1, 0.1, 0.1, 0.2, 0.2], null, want * 3, 0.2);
  const [map, n] = MeshoptSimplifier.compactMesh(tri); let lo = [9, 9, 9], hi = [-9, -9, -9]; for (let i = 0; i < P.length; i++) { lo[i % 3] = Math.min(lo[i % 3], P[i]); hi[i % 3] = Math.max(hi[i % 3], P[i]); }
  const s = height ? height / (hi[1] - lo[1]) : length / (hi[2] - lo[2]), mx = (lo[0] + hi[0]) / 2, mz = (lo[2] + hi[2]) / 2, sx = fit ? fit[0] / (hi[0] - lo[0]) : s, sy = fit ? fit[1] / (hi[1] - lo[1]) : s, buf = Buffer.alloc(8 + n * 24 + tri.length * 2); if (n > 65535) throw new Error('too many points');
  buf.writeInt32LE(n, 0); buf.writeInt32LE(tri.length, 4);
  for (let i = 0; i < P.length / 3; i++) {
    const j = map[i]; if (j === undefined || j === 0xffffffff) continue; const o = 8 + j * 24;
    // the game looks along +y with x to the right and up towards -z
    [-(P[3 * i] - mx) * sx, (P[3 * i + 2] - mz) * s, -(P[3 * i + 1] - lo[1]) * sy].forEach((v, k) => buf.writeFloatLE(v, o + 4 * k));
    [-N[3 * i], N[3 * i + 2], -N[3 * i + 1]].forEach((v, k) => buf.writeInt8(Math.max(-127, Math.min(127, Math.round(v * 127))), o + 12 + k)); buf.writeFloatLE(U[2 * i], o + 16); buf.writeFloatLE(1 - U[2 * i + 1], o + 20);
  }
  tri.forEach((v, i) => buf.writeUInt16LE(v, 8 + n * 24 + i * 2)); writeFileSync(new URL(name + '.bytes', out), buf);
  if (name === 'soldier') continue; // the Askari statue is all bronze, so it needs no picture

  const size = 1024, { data } = await sharp(Buffer.from(mat.getBaseColorTexture().getImage())).resize(size, size).removeAlpha().raw().toBuffer({ resolveWithObject: true });
  const soft = paint?.[5] && await sharp(data, { raw: { width: size, height: size, channels: 3 } }).blur(5).raw().toBuffer();
  // pale windows, found by their slightly warm grey; the finds are speckled, so close the gaps between them and drop the lone ones
  const pane = soft && new Uint8Array(size * size); if (pane) {
    for (let k = 0, i = 0; k < pane.length; k++, i += 3) { const top = Math.max(data[i], data[i + 1], data[i + 2]), c = top - Math.min(data[i], data[i + 1], data[i + 2]); pane[k] = top > 64 && c / top < 0.3 && soft[i] - soft[i + 2] > 1 && soft[i] >= soft[i + 1] ? 1 : 0; }
    const near = (from, r, share) => { const sum = new Uint32Array((size + 1) * (size + 1)); for (let y = 0; y < size; y++) for (let x = 0, row = 0; x < size; x++) { row += from[y * size + x]; sum[(y + 1) * (size + 1) + x + 1] = sum[y * (size + 1) + x + 1] + row; }
      return from.map((_, k) => { const x = k % size, y = Math.floor(k / size), a = Math.max(0, x - r), b = Math.min(size, x + r + 1), c = Math.max(0, y - r), d = Math.min(size, y + r + 1), n = sum[d * (size + 1) + b] - sum[c * (size + 1) + b] - sum[d * (size + 1) + a] + sum[c * (size + 1) + a]; return n > share * (b - a) * (d - c) ? 1 : 0; }); };
    pane.set(near(near(pane, 7, 0.3), 5, 0.5));
  }
  if (paint) for (let i = 0; i < data.length; i += 3) {
    const r = data[i] / 255, g = data[i + 1] / 255, b = data[i + 2] / 255, top = Math.max(r, g, b), c = top - Math.min(r, g, b); if (pane?.[i / 3]) { for (let k = 0; k < 3; k++) data[i + k] = [22, 27, 32][k] + data[i + k] * 0.05; continue; } if (c < 0.05) { if (pane && top > 0.25 && top < 0.6) for (let k = 0; k < 3; k++) data[i + k] = Math.min(255, data[i + k] * paint[4]); continue; }
    const h = 60 * (top === r ? ((g - b) / c + 6) % 6 : top === g ? (b - r) / c + 2 : (r - g) / c + 4), away = Math.abs(((h - paint[0] + 540) % 360) - 180); if (away > paint[2]) continue;
    const sat = Math.min(1, c / top * paint[3]), v = Math.min(1, top * paint[4]), q = k => { const t = (k + paint[1] / 60) % 6; return 255 * (v - v * sat * Math.max(0, Math.min(1, t, 4 - t))); }; data[i] = q(5); data[i + 1] = q(3); data[i + 2] = q(1);
  }
  const colour = await sharp(data, { raw: { width: size, height: size, channels: 3 } }).composite(name === 'daladala' ? [{ input: Buffer.from(BACK) }] : []).removeAlpha().raw().toBuffer();
  const half = 512, bump = await sharp(Buffer.from(mat.getNormalTexture().getImage())).resize(half, half).removeAlpha().raw().toBuffer(), rough = await sharp(Buffer.from(mat.getMetallicRoughnessTexture().getImage())).resize(half, half).removeAlpha().raw().toBuffer(), m = Buffer.alloc(half * half * 4);
  // the models call everything a little bit metal, also cloth and rubber; only what is clearly metal counts
  for (let i = 0, k = 0; i < m.length; i += 4, k += 3) { m[i] = bump[k]; m[i + 1] = bump[k + 1]; m[i + 2] = Math.max(20, rough[k + 1]); m[i + 3] = 255 - Math.round(255 * Math.max(0, Math.min(1, (rough[k + 2] / 255 - 0.3) / 0.4))); }
  if (WORN[name]) { // where every point of the picture is on the vehicle, in metres: x to the right, y forward, z up
    const at = new Float32Array(P.length); for (let i = 0; i < P.length / 3; i++) at.set([-(P[3 * i] - mx) * sx, (P[3 * i + 2] - mz) * s, (P[3 * i + 1] - lo[1]) * sy], 3 * i);
    wear({ colour, size, m, half, at, uv: U, tri: prim.getIndices().getArray(), long: length, much: WORN[name][0], painted: WORN[name][1], seed: name.length * 7 });
  }
  await sharp(colour, { raw: { width: size, height: size, channels: 3 } }).jpeg({ quality: 88 }).toFile(new URL(name + '.jpg', out).pathname);
  await sharp(m, { raw: { width: half, height: half, channels: 4 } }).png().toFile(new URL(name + '_m.png', out).pathname);
  console.log(name.padEnd(20), slug.padEnd(30), n, 'points', tri.length / 3, 'triangles', 'error', error.toFixed(4), 'size', [(hi[0] - lo[0]) * sx, (hi[2] - lo[2]) * s, (hi[1] - lo[1]) * sy].map(v => v.toFixed(2)).join(' x '));
}
