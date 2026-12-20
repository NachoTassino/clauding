// node voxel.test.mjs
import assert from 'node:assert';
import {grid, voxelize, mesh, carve, normal} from './voxel.js';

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
const slab = grid(6, 6, 6);
for (let x = 0; x < 6; x++) for (let y = 0; y < 3; y++) for (let z = 0; z < 6; z++) slab.set(x, y, z, 1);
assert.deepEqual(normal(slab, 3, 2.5, 3), [0, 1, 0], 'points out of the top of a slab');
const whole = faces(mesh(slab, palette).lit);
const halves = [[0, 3], [3, 6]].reduce((s, [a, b]) => s + faces(mesh(slab, palette, 1, [a, 0, 0], [b, 6, 6]).lit), 0);
assert.equal(halves, whole, 'chunks add up to the whole mesh, with no inner walls');
assert.equal(carve(slab, 2.5, 2.5, 2.5, 1).length, 6);
assert.equal(slab.get(2, 2, 2), 0);
assert.equal(carve(slab, 2.5, 2.5, 2.5, 1).length, 0);
const shiny = grid(2, 1, 1);
shiny.set(0, 0, 0, 1); shiny.set(1, 0, 0, 3);
const split = mesh(shiny, [...palette, {color: [1, 1, 1], metal: true}]);
assert.equal(faces(split.lit) + faces(split.metal), 10, 'metal voxels get their own buffer');
assert.equal(faces(split.metal), 5);
const tilted = [null, {color: [1, 1, 1], surface: [.3, 1, 2]}];
const up = [0, .6, .8, 0, .6, .8, 0, .6, .8];
const curved = mesh(voxelize([{p: flat, id: 1, n: up}], 1, tilted), tilted).lit;
assert.equal(curved.surface.length, curved.position.length, 'every vertex carries its material');
const normals = Array.from({length: curved.normal.length / 3}, (_, i) => curved.normal.slice(i * 3, i * 3 + 3));
assert(normals.some(q => q[1] > .3 && q[2] > .7), 'faces take the model normal');
assert(normals.some(q => q[1] === -1), 'faces pointing away keep their own');
console.log('voxel ok');
