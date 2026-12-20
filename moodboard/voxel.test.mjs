// node voxel.test.mjs
import assert from 'node:assert';
import {grid, voxelize, mesh} from './voxel.js';

const palette = [null, {color: [1, 1, 1]}, {color: [1, 0, 0], glow: true}];
const faces = b => b.index.length / 6;

const g = grid(3, 3, 3);
g.set(1, 1, 1, 1);
assert.equal(faces(mesh(g, palette).lit), 6);
g.set(2, 1, 1, 1);
assert.equal(faces(mesh(g, palette).lit), 10, 'the shared face is culled');

const {position: p, normal: n, index} = mesh(g, palette).lit;
for (let i = 0; i < index.length; i += 3) {
  const [a, b, c] = [0, 1, 2].map(k => p.slice(index[i + k] * 3, index[i + k] * 3 + 3));
  const u = b.map((v, k) => v - a[k]), v = c.map((q, k) => q - a[k]);
  const cross = [u[1] * v[2] - u[2] * v[1], u[2] * v[0] - u[0] * v[2], u[0] * v[1] - u[1] * v[0]];
  assert(cross.reduce((s, q, k) => s + q * n[index[i] * 3 + k], 0) > 0, 'triangles face outward');
}

const flat = [0, 0, 0, 4, 0, 0, 0, 4, 0];
const v = voxelize([{p: flat, id: 2}, {p: flat, id: 1}], 1, palette);
assert.deepEqual([v.nx, v.ny, v.nz], [5, 5, 1]);
assert.equal(v.get(1, 1, 0), 2, 'glow survives being painted over');
assert.equal(v.get(4, 4, 0), 0);
console.log('voxel ok');
