// Tiny voxel engine: dense grids, triangle voxelizer, face-culled mesher with ambient occlusion. No dependencies.
export function grid(nx, ny, nz) {
  const data = new Uint16Array(nx * ny * nz);   // 0 = empty, otherwise a palette index
  const inside = (x, y, z) => x >= 0 && y >= 0 && z >= 0 && x < nx && y < ny && z < nz;
  return {nx, ny, nz, data,
    get: (x, y, z) => inside(x, y, z) ? data[x + nx * (y + ny * z)] : 0,
    set: (x, y, z, v) => { if (inside(x, y, z)) data[x + nx * (y + ny * z)] = v; }};
}

// tris: [{p: [ax,ay,az, bx,by,bz, cx,cy,cz], id}]. Surface only; a glowing voxel is never painted over by a dull one.
export function voxelize(tris, size, palette) {
  const lo = [Infinity, Infinity, Infinity], hi = [-Infinity, -Infinity, -Infinity];
  for (const {p} of tris) for (let i = 0; i < 9; i++) { lo[i % 3] = Math.min(lo[i % 3], p[i]); hi[i % 3] = Math.max(hi[i % 3], p[i]); }
  const g = grid(...lo.map((v, k) => Math.floor((hi[k] - v) / size) + 1));
  for (const {p, id} of tris) {
    const edge = (i, j) => Math.hypot(p[i] - p[j], p[i + 1] - p[j + 1], p[i + 2] - p[j + 2]);
    const n = Math.max(1, Math.ceil(Math.max(edge(0, 3), edge(3, 6), edge(6, 0)) / (size * .5)));
    for (let i = 0; i <= n; i++) for (let j = 0; i + j <= n; j++) {
      const u = i / n, v = j / n, w = 1 - u - v;
      const [x, y, z] = [0, 1, 2].map(k => Math.floor((p[k] * w + p[3 + k] * u + p[6 + k] * v - lo[k]) / size));
      if (palette[id].glow || !palette[g.get(x, y, z)]?.glow) g.set(x, y, z, id);
    }
  }
  return g;
}

const FACES = [   // [normal, corners]; triangles 0-1-2, 2-1-3 face outward
  [[-1, 0, 0], [[0, 1, 0], [0, 0, 0], [0, 1, 1], [0, 0, 1]]], [[1, 0, 0], [[1, 1, 1], [1, 0, 1], [1, 1, 0], [1, 0, 0]]],
  [[0, -1, 0], [[1, 0, 1], [0, 0, 1], [1, 0, 0], [0, 0, 0]]], [[0, 1, 0], [[0, 1, 1], [1, 1, 1], [0, 1, 0], [1, 1, 0]]],
  [[0, 0, -1], [[1, 0, 0], [0, 0, 0], [1, 1, 0], [0, 1, 0]]], [[0, 0, 1], [[0, 0, 1], [1, 0, 1], [0, 1, 1], [1, 1, 1]]]];

// palette[id] = {color: [r,g,b] (linear), glow}. Returns separate buffers for lit and glowing voxels, centred on the grid.
export function mesh(g, palette, size = 1) {
  const out = () => ({position: [], normal: [], color: [], index: []});
  const lit = out(), glow = out(), half = [g.nx / 2, g.ny / 2, g.nz / 2];
  for (let z = 0; z < g.nz; z++) for (let y = 0; y < g.ny; y++) for (let x = 0; x < g.nx; x++) {
    const id = g.get(x, y, z);
    if (!id) continue;
    const {color, glow: shines} = palette[id], b = shines ? glow : lit, at = [x, y, z];
    for (const [n, corners] of FACES) {
      if (g.get(x + n[0], y + n[1], z + n[2])) continue;
      const first = b.position.length / 3, ao = [];
      for (const c of corners) {
        const [s, t] = [0, 1, 2].filter(k => !n[k]);
        const solid = (ds, dt) => { const q = [x + n[0], y + n[1], z + n[2]]; q[s] += ds; q[t] += dt; return g.get(...q) ? 1 : 0; };
        const ds = c[s] * 2 - 1, dt = c[t] * 2 - 1, a = solid(ds, 0), d = solid(0, dt);
        const open = a && d ? 0 : 3 - a - d - solid(ds, dt);
        ao.push(open);
        const k = shines ? 1 : .4 + .2 * open;
        b.position.push(...c.map((v, i) => (at[i] + v - half[i]) * size));
        b.normal.push(...n);
        b.color.push(color[0] * k, color[1] * k, color[2] * k);
      }
      // split the quad along its brighter diagonal so the shading does not streak
      const tri = ao[0] + ao[3] > ao[1] + ao[2] ? [0, 1, 3, 0, 3, 2] : [0, 1, 2, 2, 1, 3];
      b.index.push(...tri.map(i => first + i));
    }
  }
  return {lit, glow};
}

// smooth value noise in 0..1
export function noise(x, y, z) {
  const hash = (i, j, k) => { const s = Math.sin(i * 127.1 + j * 311.7 + k * 74.7) * 43758.5453; return s - Math.floor(s); };
  const i = Math.floor(x), j = Math.floor(y), k = Math.floor(z), ease = t => t * t * (3 - 2 * t), mix = (a, b, t) => a + (b - a) * t;
  const u = ease(x - i), v = ease(y - j), w = ease(z - k);
  const row = (dj, dk) => mix(hash(i, j + dj, k + dk), hash(i + 1, j + dj, k + dk), u);
  return mix(mix(row(0, 0), row(1, 0), v), mix(row(0, 1), row(1, 1), v), w);
}
