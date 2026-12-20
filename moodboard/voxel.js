// Tiny voxel engine: dense grids, triangle voxelizer, face-culled mesher with ambient occlusion. No dependencies.
export function grid(nx, ny, nz) {
  const data = new Uint16Array(nx * ny * nz);   // 0 = empty, otherwise a palette index
  const inside = (x, y, z) => x >= 0 && y >= 0 && z >= 0 && x < nx && y < ny && z < nz;
  return {nx, ny, nz, data,
    get: (x, y, z) => inside(x, y, z) ? data[x + nx * (y + ny * z)] : 0,
    set: (x, y, z, v) => { if (inside(x, y, z)) data[x + nx * (y + ny * z)] = v; }};
}

// tris: [{p: [ax,ay,az, bx,by,bz, cx,cy,cz], id, n?: the three vertex normals}]. Surface only; a glowing voxel is never painted over by a dull one.
export function voxelize(tris, size, palette) {
  const lo = [Infinity, Infinity, Infinity], hi = [-Infinity, -Infinity, -Infinity];
  for (const {p} of tris) for (let i = 0; i < 9; i++) { lo[i % 3] = Math.min(lo[i % 3], p[i]); hi[i % 3] = Math.max(hi[i % 3], p[i]); }
  const g = grid(...lo.map((v, k) => Math.floor((hi[k] - v) / size) + 1));
  if (tris[0]?.n) g.normals = new Float32Array(g.data.length * 3);   // the model's own surface direction, per voxel
  for (const {p, id, n: vn} of tris) {
    const edge = (i, j) => Math.hypot(p[i] - p[j], p[i + 1] - p[j + 1], p[i + 2] - p[j + 2]);
    const n = Math.max(1, Math.ceil(Math.max(edge(0, 3), edge(3, 6), edge(6, 0)) / (size * .5)));
    for (let i = 0; i <= n; i++) for (let j = 0; i + j <= n; j++) {
      const u = i / n, v = j / n, w = 1 - u - v;
      const [x, y, z] = [0, 1, 2].map(k => Math.floor((p[k] * w + p[3 + k] * u + p[6 + k] * v - lo[k]) / size));
      if (!palette[id].glow && palette[g.get(x, y, z)]?.glow) continue;
      g.set(x, y, z, id);
      if (vn) g.normals.set([0, 1, 2].map(k => vn[k] * w + vn[3 + k] * u + vn[6 + k] * v), 3 * (x + g.nx * (y + g.ny * z)));
    }
  }
  return g;
}

const FACES = [   // [normal, corners]; triangles 0-1-2, 2-1-3 face outward
  [[-1, 0, 0], [[0, 1, 0], [0, 0, 0], [0, 1, 1], [0, 0, 1]]], [[1, 0, 0], [[1, 1, 1], [1, 0, 1], [1, 1, 0], [1, 0, 0]]],
  [[0, -1, 0], [[1, 0, 1], [0, 0, 1], [1, 0, 0], [0, 0, 0]]], [[0, 1, 0], [[0, 1, 1], [1, 1, 1], [0, 1, 0], [1, 1, 0]]],
  [[0, 0, -1], [[1, 0, 0], [0, 0, 0], [1, 1, 0], [0, 1, 0]]], [[0, 0, 1], [[0, 0, 1], [1, 0, 1], [0, 1, 1], [1, 1, 1]]]];

// palette[id] = {color: [r,g,b] (linear), glow, metal}. Returns separate buffers for painted, glowing and metal voxels, centred on the grid.
export function mesh(g, palette, size = 1, from = [0, 0, 0], to = [g.nx, g.ny, g.nz]) {
  const out = () => ({position: [], normal: [], color: [], surface: [], index: []});
  const lit = out(), glow = out(), metal = out(), half = [g.nx / 2, g.ny / 2, g.nz / 2];
  const end = [g.nx, g.ny, g.nz].map((n, k) => Math.min(n, to[k]));
  for (let z = from[2]; z < end[2]; z++) for (let y = from[1]; y < end[1]; y++) for (let x = from[0]; x < end[0]; x++) {
    const id = g.get(x, y, z);
    if (!id) continue;
    const {color, glow: shines, metal: bare} = palette[id], b = shines ? glow : bare ? metal : lit, at = [x, y, z];
    const smooth = g.normals?.subarray(3 * (x + g.nx * (y + g.ny * z)), 3 * (x + g.nx * (y + g.ny * z)) + 3);
    for (const [n, corners] of FACES) {
      if (g.get(x + n[0], y + n[1], z + n[2])) continue;
      const first = b.position.length / 3, ao = [];
      // light the face mostly as the model's surface would be, unless that points away from it
      let lit3 = n;
      if (smooth && smooth[0] * n[0] + smooth[1] * n[1] + smooth[2] * n[2] > 0) {
        const mixed = n.map((q, k) => q * .2 + smooth[k] * .8), length = Math.hypot(...mixed);
        lit3 = mixed.map(q => q / length);
      }
      for (const c of corners) {
        const [s, t] = [0, 1, 2].filter(k => !n[k]);
        const solid = (ds, dt) => { const q = [x + n[0], y + n[1], z + n[2]]; q[s] += ds; q[t] += dt; return g.get(...q) ? 1 : 0; };
        const ds = c[s] * 2 - 1, dt = c[t] * 2 - 1, a = solid(ds, 0), d = solid(0, dt);
        const open = a && d ? 0 : 3 - a - d - solid(ds, dt);
        ao.push(open);
        const k = shines ? 1 : .4 + .2 * open;
        b.position.push(...c.map((v, i) => (at[i] + v - half[i]) * size));
        b.normal.push(...lit3);
        if (palette[id].surface) b.surface.push(...palette[id].surface);   // [roughness, metalness, texture kind]
        b.color.push(color[0] * k, color[1] * k, color[2] * k);
      }
      // split the quad along its brighter diagonal so the shading does not streak
      const tri = ao[0] + ao[3] > ao[1] + ao[2] ? [0, 1, 3, 0, 3, 2] : [0, 1, 2, 2, 1, 3];
      b.index.push(...tri.map(i => first + i));
    }
  }
  return {lit, glow, metal};
}

// Empties a ball (centre and radius in voxel units) and returns what was there.
export function carve(g, cx, cy, cz, r) {
  const removed = [];
  for (let z = Math.floor(cz - r); z <= cz + r; z++) for (let y = Math.floor(cy - r); y <= cy + r; y++) for (let x = Math.floor(cx - r); x <= cx + r; x++) {
    const id = g.get(x, y, z);
    if (!id || Math.hypot(x + .5 - cx, y + .5 - cy, z + .5 - cz) > r) continue;
    g.set(x, y, z, 0);
    removed.push({x, y, z, id});
  }
  return removed;
}

// Unit vector pointing out of the surface near a point (voxel units), or null where there is no clear side.
export function normal(g, cx, cy, cz) {
  const [x, y, z] = [cx, cy, cz].map(Math.floor), n = [0, 0, 0];
  for (let k = -2; k <= 2; k++) for (let j = -2; j <= 2; j++) for (let i = -2; i <= 2; i++)
    if (g.get(x + i, y + j, z + k)) { n[0] -= i; n[1] -= j; n[2] -= k; }
  const length = Math.hypot(...n);
  return length ? n.map(v => v / length) : null;
}

// smooth value noise in 0..1
export function noise(x, y, z) {
  const hash = (i, j, k) => { const s = Math.sin(i * 127.1 + j * 311.7 + k * 74.7) * 43758.5453; return s - Math.floor(s); };
  const i = Math.floor(x), j = Math.floor(y), k = Math.floor(z), ease = t => t * t * (3 - 2 * t), mix = (a, b, t) => a + (b - a) * t;
  const u = ease(x - i), v = ease(y - j), w = ease(z - k);
  const row = (dj, dk) => mix(hash(i, j + dj, k + dk), hash(i + 1, j + dj, k + dk), u);
  return mix(mix(row(0, 0), row(1, 0), v), mix(row(0, 1), row(1, 1), v), w);
}
