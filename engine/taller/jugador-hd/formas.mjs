// The shapes the player in high definition is carved from: each is the distance to a surface, in points of the reference (its front, side and back share one scale).
// x: outwards from the middle of the body; y: down; z: forwards. In the drawings x = 412 - (its x), z = (its x of the side one) - 400
export const rmax = (a, b, r) => { if (r <= 0) return Math.max(a, b); const u = Math.max(r + a, 0), v = Math.max(r + b, 0); return Math.min(-r, Math.max(a, b)) + Math.hypot(u, v); };
export const chamfer = (a, b, r) => Math.max(a, b, (a + b + r) * Math.SQRT1_2);
export const smin = (a, b, k) => { const h = Math.max(k - Math.abs(a - b), 0) / k; return Math.min(a, b) - h * h * k / 4; };
export const both = (r, ...f) => (x, y, z) => { let d = f[0](x, y, z); for (let i = 1; i < f.length; i++) d = rmax(d, f[i](x, y, z), r); return d; }, bevel = (r, ...f) => (x, y, z) => { let d = f[0](x, y, z); for (let i = 1; i < f.length; i++) d = chamfer(d, f[i](x, y, z), r); return d; };
export const any = (...f) => (x, y, z) => { let d = 1e9; for (const g of f) d = Math.min(d, g(x, y, z)); return d; }, melt = (k, ...f) => (x, y, z) => { let d = f[0](x, y, z); for (let i = 1; i < f.length; i++) d = smin(d, f[i](x, y, z), k); return d; };
export const less = (f, g, r = 1) => { const o = (x, y, z) => rmax(f(x, y, z), -g(x, y, z), r); o.box = f.box; o.dark = f.dark; return o; }, grow = (f, t) => (x, y, z) => f(x, y, z) - t, mid = f => (x, y, z) => f(Math.abs(x), y, z);
export const half = (f, side) => (x, y, z) => Math.max(f(x, y, z), side * z), beyond = (axis, at, sign = 1) => (x, y, z) => sign * (at - (axis === 'x' ? x : axis === 'y' ? y : z));

// `facet`: with flat faces, and one more across each corner, the nearer to it the larger the number (2: none)
// a body told by rows [y, x from, x to, z from, z to]: smooth between them, its section between an ellipse (n = 2) and a box
export function loft(rows, { n = 2, r = 3, straight = false, facet = 0, soft = 4 } = {}) {
  const y0 = rows[0][0], y1 = rows[rows.length - 1][0], N = Math.ceil((y1 - y0) * 2) + 1, T = [1, 2, 3, 4].map(c => {
    const o = new Float64Array(N), h = [], s = [], m = []; for (let i = 0; i < rows.length - 1; i++) { h[i] = rows[i + 1][0] - rows[i][0]; s[i] = (rows[i + 1][c] - rows[i][c]) / h[i]; }
    for (let i = 0; i < rows.length; i++) m[i] = i === 0 ? s[0] : i === rows.length - 1 ? s[i - 1] : s[i - 1] * s[i] <= 0 ? 0 : (s[i - 1] + s[i]) / 2;
    for (let k = 0, i = 0; k < N; k++) { const y = Math.min(y1, y0 + k / 2); while (i < rows.length - 2 && y > rows[i + 1][0]) i++; const t = (y - rows[i][0]) / h[i], a = rows[i][c], b = rows[i + 1][c]; o[k] = straight ? a + (b - a) * t : (2 * t ** 3 - 3 * t * t + 1) * a + (t ** 3 - 2 * t * t + t) * h[i] * m[i] + (3 * t * t - 2 * t ** 3) * b + (t ** 3 - t * t) * h[i] * m[i + 1]; } return o; });
  const at = (a, y) => { const k = Math.max(0, Math.min(N - 1.001, (y - y0) * 2)), i = k | 0, f = k - i; return a[i] * (1 - f) + a[i + 1] * f; };
  const f = (x, y, z) => {
    const xa = at(T[0], y), xb = at(T[1], y), za = at(T[2], y), zb = at(T[3], y), w = Math.max(.5, (xb - xa) / 2), d = Math.max(.5, (zb - za) / 2), a = Math.abs(x - (xa + xb) / 2) / w, b = Math.abs(z - (za + zb) / 2) / d;
    if (facet) return rmax(rmax(rmax((a - 1) * w, (b - 1) * d, soft), (a + b - facet) / Math.hypot(1 / w, 1 / d), soft), Math.max(y0 - y, y - y1), r);
    const F = Math.pow(a, n) + Math.pow(b, n), g = Math.pow(F, 1 / n); let s; if (g < .35) s = (g - 1) * Math.min(w, d); else { const k = Math.pow(F, 1 / n - 1); s = (g - 1) / Math.hypot(k * Math.pow(a, n - 1) / w, k * Math.pow(b, n - 1) / d); s = Math.max(s, -Math.min(w, d)); }
    return rmax(s, Math.max(y0 - y, y - y1), r); };
  f.box = [Math.min(...rows.map(q => q[1])), y0, Math.min(...rows.map(q => q[3])), Math.max(...rows.map(q => q[2])), y1, Math.max(...rows.map(q => q[4]))]; return f;
}
// the plate with flat faces that goes through those points, with its edges bevelled
export function hull(pts, r = 4) {
  const P = [], n = pts.length, c = [0, 1, 2].map(k => pts.reduce((a, p) => a + p[k], 0) / n);
  for (let i = 0; i < n; i++) for (let j = i + 1; j < n; j++) for (let k = j + 1; k < n; k++) {
    const a = pts[i], b = pts[j], d = pts[k], u = [b[0] - a[0], b[1] - a[1], b[2] - a[2]], v = [d[0] - a[0], d[1] - a[1], d[2] - a[2]]; let q = [u[1] * v[2] - u[2] * v[1], u[2] * v[0] - u[0] * v[2], u[0] * v[1] - u[1] * v[0]]; const l = Math.hypot(...q); if (l < 1e-6) continue; q = q.map(t => t / l);
    let e = q[0] * a[0] + q[1] * a[1] + q[2] * a[2]; if (q[0] * c[0] + q[1] * c[1] + q[2] * c[2] > e) { q = q.map(t => -t); e = -e; } if (pts.some(p => q[0] * p[0] + q[1] * p[1] + q[2] * p[2] > e + 1e-4)) continue; if (P.some(p => p[0] * q[0] + p[1] * q[1] + p[2] * q[2] > .9995 && Math.abs(p[3] - e) < .3)) continue; P.push([...q, e]); }
  // (faces that hardly turn from one to the next are one, that bends; where they do turn there is an edge, a little round)
  const k = r * .62, f = (x, y, z) => { let a = -1e9; for (const p of P) { const d = p[0] * x + p[1] * y + p[2] * z - p[3]; if (d > a) a = d; } let s = 0; for (const p of P) { const d = p[0] * x + p[1] * y + p[2] * z - p[3] - a; if (d > -6 * k) s += Math.exp(d / k); } return a + k * Math.log(s) - k * .35; };
  f.box = [0, 1, 2].map(k => Math.min(...pts.map(p => p[k]))).concat([0, 1, 2].map(k => Math.max(...pts.map(p => p[k])))); return f;
}
// an outline drawn over one of the views, that goes through the whole body. round: how much its corners are
export function faces(list, c, r, box) {
  const P = list.map(([a, b, d]) => { const u = [b[0] - a[0], b[1] - a[1], b[2] - a[2]], v = [d[0] - a[0], d[1] - a[1], d[2] - a[2]]; let q = norm([u[1] * v[2] - u[2] * v[1], u[2] * v[0] - u[0] * v[2], u[0] * v[1] - u[1] * v[0]]), e = q[0] * a[0] + q[1] * a[1] + q[2] * a[2]; if (q[0] * c[0] + q[1] * c[1] + q[2] * c[2] > e) { q = q.map(t => -t); e = -e; } return [...q, e]; });
  const f = (x, y, z) => { let a = -1e9, b = -1e9; for (const p of P) { const d = p[0] * x + p[1] * y + p[2] * z - p[3]; if (d > a) { b = a; a = d; } else if (d > b) b = d; } return rmax(a, (a + b + r) * Math.SQRT1_2, r * .6); }; f.box = box; return f;
}
export function outline(view, pts, round = 0) {
  const q = pts.map(([a, y]) => [view === 's' ? a - 400 : 412 - a, y]), n = q.length;
  return (x, y, z) => { const p = view === 's' ? z : x; let d = 1e18, s = 1; for (let i = 0, j = n - 1; i < n; j = i++) { const [ax, ay] = q[i], [bx, by] = q[j], ex = bx - ax, ey = by - ay, wx = p - ax, wy = y - ay, t = Math.max(0, Math.min(1, (wx * ex + wy * ey) / (ex * ex + ey * ey))), dx = wx - ex * t, dy = wy - ey * t; d = Math.min(d, dx * dx + dy * dy); const c1 = y >= ay, c2 = y < by, c3 = ex * wy > ey * wx; if (c1 === c2 && c2 === c3) s = -s; } return s * Math.sqrt(d) - round; };
}
const norm = v => { const l = Math.hypot(...v); return v.map(t => t / l); };
// a round thing: where its face is, which way it looks, its radius and how deep it goes. rim: a ring about a sunken face; steps: rings cut in it
export function disc([cx, cy, cz], axis, R, deep, { rim = 0, sunk = 0, r = 2.2, rings = [], oval = 1 } = {}) {
  const [ax, ay, az] = norm(axis);
  const f = (x, y, z) => { const dx = x - cx, dy = y - cy, dz = z - cz, h = dx * ax + dy * ay + dz * az, q = Math.sqrt(Math.max(0, dx * dx + dy * dy + dz * dz - h * h)); let d = rmax(q - R, Math.max(h, -h - deep), r); if (rim) d = rmax(d, -rmax(q - (R - rim), -h - sunk, .8), 1); for (const [a, w, k] of rings) { const m = Math.abs(q - a) / (w * 2.2); if (m < 1 && h > -k - 2) d += k * .55 * (1 - m * m) ** 2; } return d; }; if (rings.length) f.dark = (x, y, z) => { const dx = x - cx, dy = y - cy, dz = z - cz, h = dx * ax + dy * ay + dz * az, q = Math.sqrt(Math.max(0, dx * dx + dy * dy + dz * dz - h * h)); let k_ = 0; for (const [a, w, k] of rings) if (h > -k - 2) k_ = Math.max(k_, 1 - Math.abs(q - a) / (w * 2)); return k_ * .9; };
  const e = R + deep; f.box = [cx - e, cy - e, cz - e, cx + e, cy + e, cz + e]; return f;
}
export function rod(a, b, ra, rb = ra) { const u = [b[0] - a[0], b[1] - a[1], b[2] - a[2]], l = u[0] ** 2 + u[1] ** 2 + u[2] ** 2, f = (x, y, z) => { const px = x - a[0], py = y - a[1], pz = z - a[2], t = Math.max(0, Math.min(1, (px * u[0] + py * u[1] + pz * u[2]) / l)); return Math.hypot(px - u[0] * t, py - u[1] * t, pz - u[2] * t) - ra - (rb - ra) * t; }; const m = Math.max(ra, rb); f.box = [0, 1, 2].map(k => Math.min(a[k], b[k]) - m).concat([0, 1, 2].map(k => Math.max(a[k], b[k]) + m)); return f; }
// a box from one place to another, so wide (along `side`) and so thick, thinner to its end
export function beam(a, b, wide, thick, { side = [0, 0, 1], r = 3, end = 1, cut = 0 } = {}) {
  const u = norm([b[0] - a[0], b[1] - a[1], b[2] - a[2]]), l = Math.hypot(b[0] - a[0], b[1] - a[1], b[2] - a[2]), k = side[0] * u[0] + side[1] * u[1] + side[2] * u[2], s = norm(side.map((t, i) => t - u[i] * k)), t = [u[1] * s[2] - u[2] * s[1], u[2] * s[0] - u[0] * s[2], u[0] * s[1] - u[1] * s[0]];
  const f = (x, y, z) => { const p = [x - a[0], y - a[1], z - a[2]], h = p[0] * u[0] + p[1] * u[1] + p[2] * u[2], m = 1 + (end - 1) * Math.max(0, Math.min(1, h / l)), A = Math.abs(p[0] * s[0] + p[1] * s[1] + p[2] * s[2]) - wide / 2 * m, B = Math.abs(p[0] * t[0] + p[1] * t[1] + p[2] * t[2]) - thick / 2 * m, C = Math.max(-h, h - l); let d = rmax(A, B, r); if (cut) d = chamfer(A, B, cut); return rmax(d, C, r); };
  const e = Math.max(wide, thick); f.box = [0, 1, 2].map(k => Math.min(a[k], b[k]) - e).concat([0, 1, 2].map(k => Math.max(a[k], b[k]) + e)); return f;
}
// lines cut in a piece, as drawn over a view: only on the face that looks that way
export function lined(f, view, lines, w = .7, deep = 2.2, centre = null) {
  const L = lines.map(l => l.map(([a, y]) => [view === 's' ? a - 400 : 412 - a, y])), b = f.box, c = centre ?? (view === 's' ? (b[0] + b[3]) / 2 : (b[2] + b[5]) / 2);
  const g = (x, y, z) => { const d = f(x, y, z); if (Math.abs(d) > deep + 3 || (view === 's' ? x < c : view === 'f' ? z < c : z > c)) return d; const p = view === 's' ? z : x; let m = 1e9; for (const l of L) for (let i = 0; i < l.length - 1; i++) { const [ax, ay] = l[i], [bx, by] = l[i + 1], ex = bx - ax, ey = by - ay, wx = p - ax, wy = y - ay, t = Math.max(0, Math.min(1, (wx * ex + wy * ey) / (ex * ex + ey * ey))); m = Math.min(m, Math.hypot(wx - ex * t, wy - ey * t)); } m /= w * 1.55; return m < 1 ? d + deep * .8 * (1 - m * m) ** 2 : d; }; g.box = b; const was = f.dark; g.dark = (x, y, z) => { const a = was ? was(x, y, z) : 0, k = Math.max(0, Math.min(1, (g(x, y, z) - f(x, y, z)) / (deep * .55))); return Math.max(a, k); }; return g;
}
export const boxed = (f, ...b) => { const g = (x, y, z) => f(x, y, z); g.box = b; return g; };
