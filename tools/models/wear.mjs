// Years on the roads of Dar, painted onto the pictures of a vehicle by build.mjs: red dust from below and on top, long scratches
// along the sides down to the metal, chipped and rusty lower edges, paint faded by the sun. Everything is worked out from where a
// point is on the vehicle, not where it is in the picture, so nothing breaks at the seams of the picture.
const mix = (a, b, t) => a + (b - a) * t, clamp = t => Math.max(0, Math.min(1, t)), ease = (a, b, v) => { const t = clamp((v - a) / (b - a)); return t * t * (3 - 2 * t); };
const rnd = (x, y, z) => { let h = Math.imul(x, 374761393) ^ Math.imul(y, 668265263) ^ Math.imul(z, 2147483647 - 1640531527); h = Math.imul(h ^ (h >>> 13), 1274126177); return ((h ^ (h >>> 16)) >>> 0) / 4294967296; };
function noise(x, y, z) { // smooth, 0..1, one lump per unit
  const a = Math.floor(x), b = Math.floor(y), c = Math.floor(z), q = t => t * t * (3 - 2 * t), u = q(x - a), v = q(y - b), w = q(z - c), r = (i, j, k) => rnd(a + i, b + j, c + k);
  return mix(mix(mix(r(0, 0, 0), r(1, 0, 0), u), mix(r(0, 1, 0), r(1, 1, 0), u), v), mix(mix(r(0, 0, 1), r(1, 0, 1), u), mix(r(0, 1, 1), r(1, 1, 1), u), v), w);
}
const DUST = [178, 124, 78], RUST = [112, 58, 32], IRON = [150, 150, 148];

/** colour: rgb, size x size. m: direction, roughness, not-metal, half x half. at: metres for every point of the model. painted(r, g, b): is this colour paint? */
export function wear({ colour, size, m, half, at, uv, tri, long, much, painted, seed }) {
  // where on the vehicle each point of the picture is, and which way it faces
  const place = new Float32Array(size * size * 3), face = new Float32Array(size * size * 2), known = new Uint8Array(size * size);
  for (let t = 0; t < tri.length; t += 3) {
    const [a, b, c] = [tri[t], tri[t + 1], tri[t + 2]], X = [a, b, c].map(i => uv[2 * i] * size - 0.5), Y = [a, b, c].map(i => uv[2 * i + 1] * size - 0.5), area = (X[1] - X[0]) * (Y[2] - Y[0]) - (X[2] - X[0]) * (Y[1] - Y[0]); if (Math.abs(area) < 1e-9) continue;
    const p = k => [at[3 * b + k] - at[3 * a + k], at[3 * c + k] - at[3 * a + k]], [x1, x2] = p(0), [y1, y2] = p(1), [z1, z2] = p(2), nx = y1 * z2 - z1 * y2, ny = z1 * x2 - x1 * z2, nz = x1 * y2 - y1 * x2, l = Math.hypot(nx, ny, nz) || 1;
    for (let y = Math.max(0, Math.floor(Math.min(...Y) - 1)); y <= Math.min(size - 1, Math.max(...Y) + 1); y++) for (let x = Math.max(0, Math.floor(Math.min(...X) - 1)); x <= Math.min(size - 1, Math.max(...X) + 1); x++) {
      const v = ((x - X[0]) * (Y[2] - Y[0]) - (X[2] - X[0]) * (y - Y[0])) / area, w = ((X[1] - X[0]) * (y - Y[0]) - (x - X[0]) * (Y[1] - Y[0])) / area, u = 1 - v - w, inside = u >= -1e-4 && v >= -1e-4 && w >= -1e-4, i = y * size + x;
      if (known[i] === 2 || (!inside && known[i])) continue; if (!inside && Math.min(u, v, w) * Math.abs(area) < -1.5 * Math.max(Math.hypot(X[1] - X[0], Y[1] - Y[0]), Math.hypot(X[2] - X[0], Y[2] - Y[0]), Math.hypot(X[2] - X[1], Y[2] - Y[1]))) continue;
      known[i] = inside ? 2 : 1; for (let k = 0; k < 3; k++) place[3 * i + k] = u * at[3 * a + k] + v * at[3 * b + k] + w * at[3 * c + k]; face[2 * i] = Math.abs(nx) / l; face[2 * i + 1] = nz / l;
    }
  }
  // scratches: [side, from, to, height, slope, width], from walls, other buses and handcarts, mostly at the height of a bumper
  const lines = []; for (let k = 0; k < long * 7; k++) { const r = j => rnd(seed, k, j), y = (r(1) - 0.5) * long * 1.05; lines.push([r(0) < 0.5 ? -1 : 1, y, y + 0.12 + r(2) * r(2) * 1.1, 0.35 + 0.95 * r(3) * r(4) + 0.25 * r(5), (r(6) - 0.5) * 0.12, 0.005 + 0.006 * r(7)]); }
  const grown = new Float32Array(half * half * 3), step = size / half; // how much metal, dust and rust there is on each point of the smaller picture
  for (let i = 0; i < size * size; i++) {
    if (!known[i]) continue; const [x, y, z] = place.subarray(3 * i, 3 * i + 3), side = face[2 * i], top = Math.abs(face[2 * i + 1]), c = [0, 1, 2].map(k => colour[3 * i + k]), s = seed * 13.7;
    const slow = noise(x * 1.7 + s, y * 1.7, z * 1.7), mid = noise(x * 7 + s, y * 7, z * 7), fine = noise(x * 31 + s, y * 31, z * 31), paint = painted(c[0] / 255, c[1] / 255, c[2] / 255) ? 1 : 0;
    if (paint) { const pale = much * (0.05 + 0.13 * slow * ease(0.8, 2, z)), grey = (c[0] + c[1] + c[2]) / 3; for (let k = 0; k < 3; k++) c[k] = mix(c[k], mix(grey, 215, 0.35), pale); }
    let bare = 0, rust = 0;
    if (paint) {
      if (side > 0.6) for (const [e, a, b, h, q, w] of lines) { if (e * x < 0 || y < a || y > b) continue; const off = Math.abs(z - h - (y - a) * q - 0.006 * (noise(y * 9, h * 50, 1) - 0.5)); bare = Math.max(bare, (1 - ease(w * 0.6, w * 1.5, off)) * ease(a, a + 0.06, y) * (1 - ease(b - 0.15, b, y)) * (0.6 + 0.4 * mid)); }
      const low = 1 - ease(0.38, 0.85, z), chip = ease(0.7 - 0.09 * low, 0.77 - 0.09 * low, 0.5 * fine + 0.35 * mid + 0.15 * slow); rust = chip * low * 0.9; bare = Math.max(bare, ease(0.73, 0.79, 0.5 * fine + 0.35 * mid + 0.15 * slow) * 0.7);
    }
    bare *= much; rust *= much; for (let k = 0; k < 3; k++) c[k] = mix(mix(c[k], IRON[k], bare), RUST[k] * (0.8 + 0.5 * fine), rust);
    // dust: thrown up by the wheels, washed into streaks by rain, and lying on what faces up
    const streak = noise(x * 16 + s, y * 16, z * 1.6), below = (1 - ease(0.15, 0.95 + 0.35 * slow, z)) * (0.45 + 0.4 * streak + 0.3 * mid), above = ease(0.75, 0.98, top) * ease(1.5, 1.9, z) * (0.1 + 0.3 * slow * mid), dark = (c[0] + c[1] + c[2]) / 3 < 60 ? 0.62 : 1, dust = clamp(much * Math.max(below * 0.46 * dark, above)); // on black rubber and shoes a little dust shows a lot
    for (let k = 0; k < 3; k++) colour[3 * i + k] = Math.round(mix(c[k], DUST[k] * (0.88 + 0.2 * fine), dust));
    const j = Math.floor(Math.floor(i / size) / step) * half + Math.floor((i % size) / step); grown[3 * j] += bare * (1 - rust) * (1 - dust) / step / step; grown[3 * j + 1] += dust / step / step; grown[3 * j + 2] += rust / step / step;
  }
  for (let j = 0; j < half * half; j++) {
    const [bare, dust, rust] = grown.subarray(3 * j, 3 * j + 3); let rough = m[4 * j + 2] / 255, metal = 1 - m[4 * j + 3] / 255;
    rough = mix(mix(mix(rough, 0.42, bare), 0.9, rust), 0.92, dust); metal = Math.max(metal, bare) * (1 - rust) * (1 - dust); m[4 * j + 2] = Math.round(rough * 255); m[4 * j + 3] = Math.round((1 - metal) * 255);
  }
}
