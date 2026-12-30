// Turns the free CC0 soldier from mint.gg into the statue of the Askari Monument: Resources/Models/soldier.bytes. Downloads him into the work folder if he is missing.
// The vehicles are our own, see vehicles.py; the people people.py; the houses houses.py.
//   npm install && node tools/models/build.mjs <work folder>
import { NodeIO } from '@gltf-transform/core';
import { ALL_EXTENSIONS } from '@gltf-transform/extensions';
import { MeshoptSimplifier } from 'meshoptimizer';
import { existsSync, mkdirSync, readFileSync, writeFileSync } from 'node:fs';

const [work] = process.argv.slice(2), out = new URL('../../unity/Assets/Resources/Models/', import.meta.url); mkdirSync(out, { recursive: true }); mkdirSync(work, { recursive: true });
const io = new NodeIO().registerExtensions(ALL_EXTENSIONS); await MeshoptSimplifier.ready;

const [name, slug, want, height] = ['soldier', 'world-war-i-soldier', 5000, 2.6]; {
  const file = `${work}/${slug}.glb`;
  if (!existsSync(file)) { const r = await fetch('https://mint.gg/free-3d-models/download/' + slug); if (!r.ok) throw new Error(slug + ' ' + r.status); writeFileSync(file, Buffer.from(await r.arrayBuffer())); }
  const doc = await io.readBinary(new Uint8Array(readFileSync(file))), prim = doc.getRoot().listMeshes()[0].listPrimitives()[0];
  const P = Float32Array.from(prim.getAttribute('POSITION').getArray()), N = new Float32Array(P.length), U = new Float32Array(P.length / 3 * 2), e = [];
  for (let i = 0; i < P.length / 3; i++) { prim.getAttribute('NORMAL').getElement(i, e); N.set(e.slice(0, 3), 3 * i); prim.getAttribute('TEXCOORD_0').getElement(i, e); U.set(e.slice(0, 2), 2 * i); }
  const A = new Float32Array(P.length / 3 * 5); for (let i = 0; i < P.length / 3; i++) A.set([N[3 * i], N[3 * i + 1], N[3 * i + 2], U[2 * i], U[2 * i + 1]], 5 * i);
  // fewer triangles, minding the pictures on them
  let [tri, error] = MeshoptSimplifier.simplifyWithAttributes(Uint32Array.from(prim.getIndices().getArray()), P, 3, A, 5, [0.3, 0.3, 0.3, 0.6, 0.6], null, want * 3, 0.03);
  if (tri.length > want * 3 * 1.15) [tri, error] = MeshoptSimplifier.simplifyWithAttributes(Uint32Array.from(prim.getIndices().getArray()), P, 3, A, 5, [0.1, 0.1, 0.1, 0.2, 0.2], null, want * 3, 0.2);
  const [map, n] = MeshoptSimplifier.compactMesh(tri); let lo = [9, 9, 9], hi = [-9, -9, -9]; for (let i = 0; i < P.length; i++) { lo[i % 3] = Math.min(lo[i % 3], P[i]); hi[i % 3] = Math.max(hi[i % 3], P[i]); }
  const s = height / (hi[1] - lo[1]), mx = (lo[0] + hi[0]) / 2, mz = (lo[2] + hi[2]) / 2, buf = Buffer.alloc(8 + n * 24 + tri.length * 2); if (n > 65535) throw new Error('too many points');
  buf.writeInt32LE(n, 0); buf.writeInt32LE(tri.length, 4);
  for (let i = 0; i < P.length / 3; i++) {
    const j = map[i]; if (j === undefined || j === 0xffffffff) continue; const o = 8 + j * 24;
    // the game looks along +y with x to the right and up towards -z
    [-(P[3 * i] - mx) * s, (P[3 * i + 2] - mz) * s, -(P[3 * i + 1] - lo[1]) * s].forEach((v, k) => buf.writeFloatLE(v, o + 4 * k));
    [-N[3 * i], N[3 * i + 2], -N[3 * i + 1]].forEach((v, k) => buf.writeInt8(Math.max(-127, Math.min(127, Math.round(v * 127))), o + 12 + k)); buf.writeFloatLE(U[2 * i], o + 16); buf.writeFloatLE(1 - U[2 * i + 1], o + 20);
  }
  tri.forEach((v, i) => buf.writeUInt16LE(v, 8 + n * 24 + i * 2)); writeFileSync(new URL(name + '.bytes', out), buf);
  console.log(name, n, 'points', tri.length / 3, 'triangles, error', error.toFixed(4)); // all bronze, so he needs no picture
}
