// Makes the light versions of the traffic for cars far away: Resources/Models/<name>_far.bytes, from <name>.bytes. They share one picture.
//   npm install && node tools/models/far.mjs
import { MeshoptSimplifier } from 'meshoptimizer';
import { readFileSync, readdirSync, writeFileSync } from 'node:fs';
const dir = new URL('../../unity/Assets/Resources/Models/', import.meta.url), WANT = 1200; await MeshoptSimplifier.ready;
for (const f of readdirSync(dir).filter(f => /^traffic_\w+\.bytes$/.test(f) && !f.includes('_far'))) {
  const b = readFileSync(new URL(f, dir)), n = b.readInt32LE(0), t = b.readInt32LE(4), P = new Float32Array(n * 3), I = new Uint32Array(t);
  for (let i = 0; i < n; i++) for (let k = 0; k < 3; k++) P[3 * i + k] = b.readFloatLE(8 + i * 24 + 4 * k); for (let i = 0; i < t; i++) I[i] = b.readUInt16LE(8 + n * 24 + 2 * i);
  const A = new Float32Array(n * 5); for (let i = 0; i < n; i++) { for (let k = 0; k < 3; k++) A[5 * i + k] = b.readInt8(8 + i * 24 + 12 + k) / 127; A[5 * i + 3] = b.readFloatLE(8 + i * 24 + 16); A[5 * i + 4] = b.readFloatLE(8 + i * 24 + 20); }
  // 'Permissive' may join points across the seams of the picture, but minds where the picture goes. Without it cars look crumpled
  const [tri, error] = MeshoptSimplifier.simplifyWithAttributes(I, P, 3, A, 5, [0.05, 0.05, 0.05, 2, 2], null, WANT * 3, 0.5, ['Permissive', 'Prune']);
  const [map, m] = MeshoptSimplifier.compactMesh(tri), o = Buffer.alloc(8 + m * 24 + tri.length * 2); o.writeInt32LE(m, 0); o.writeInt32LE(tri.length, 4);
  for (let i = 0; i < n; i++) if (map[i] !== undefined && map[i] !== 0xffffffff) b.copy(o, 8 + map[i] * 24, 8 + i * 24, 8 + i * 24 + 24); tri.forEach((v, i) => o.writeUInt16LE(v, 8 + m * 24 + i * 2));
  writeFileSync(new URL(f.replace('.bytes', '_far.bytes'), dir), o); console.log(f, t / 3, 'to', tri.length / 3, 'triangles, error', error.toFixed(3));
}
