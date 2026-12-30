// The borer of the spine: a centipede of bone under plates of blue metal. Its body is a row of segments along a line, and what it does is where that line goes; the legs find their own way to the ground
const BONE = { base: '#e6d3ab', dark: '#a58560', rust: '#b98a63', moss: '#d6bd90', rim: '#f1e2bd', spec: .3, bump: .55 };
const MATS = {
  plate: paint({ base: '#3f8b94', dark: '#17456e', rust: '#76505a', moss: '#5f9f92', rim: '#dd7636', fine: .8, spec: .45, bump: .7, scale: 1.1, grain: [.45, 1.5, 1.5], seed: 1 }), bulb: paint({ ...BONE, base: '#d3b48c', dark: '#7d5a44', bump: 1.1, scale: 1.7, seed: 2 }), leg: paint({ ...BONE, scale: 2, seed: 3 }), spine: paint({ ...BONE, base: '#dcc59c', dark: '#7a5a44', scale: 1.8, seed: 4 }),
  skull: paint({ ...BONE, base: '#e6d5b0', scale: 1.5, seed: 5, spec: .4 }), claw: paint({ ...BONE, base: '#ead9b4', dark: '#9a744c', spec: .6, bump: .3, scale: 1.4, seed: 6 }), hole: paint({ base: '#120d10', dark: '#050406', spec: 1.6, bump: 0, shine: 1, seed: 7 })
};
// from where to where each setting goes
const BORN = { size: [70, 80], legs: [.9, 1.1], thorns: [.7, 1.3], jaws: [.85, 1.2], feelers: [.8, 1.2], wear: [.2, 1.4] };
function Centipede() {
  const N = 22, rig = new THREE.Group(), meshes = [], dice = chance(11), wide = curve([1.28, 1.5, 1.66, 1.68, 1.6, 1.46, 1.28, 1.05, .8, .62]), tall = .66;
  const add = (to, geo, mat, id, own) => { if (own !== undefined) { const n = geo.attributes.position.count, l = new Float32Array(n * 3); for (let i = 0; i < n; i++) l[i * 3] = own * 2.9; geo.setAttribute('aOwn', new THREE.BufferAttribute(l, 3)); } const m = new THREE.Mesh(geo, MATS[mat]); m.userData.id = id; meshes.push(m); to.add(m); return m; };
  const group = to => { const o = new THREE.Group(); to.add(o); return o; }, loose = () => { const o = group(rig); o.matrixAutoUpdate = false; return o; };
  // a thorn from a place, along one way, that bends towards another
  const horn = (to, at, way, to_, long, r, bend, mat, id, own) => { const m = add(to, thorn(long, r, bend), mat, id, own), x = way.clone().normalize(), y = to_.clone().addScaledVector(x, -to_.dot(x)).normalize(); m.quaternion.setFromRotationMatrix(new THREE.Matrix4().makeBasis(x, y, V(0, 0, 0).crossVectors(x, y))); m.position.copy(at); return m; };

  // ---- the segments, from the neck to the tail
  const parts = [], legs = [], spines = []; let far = 0;
  for (let i = 0; i < N; i++) {
    const s = i / (N - 1), w = wide(s), h = w * tall, long = .74 * w + .06, o = loose(), first = i === 0; far += long / 2; parts.push({ o, w, h, long, d: far, P: V(0, 0, 0), T: V(1, 0, 0), U: V(0, 1, 0), Z: V(0, 0, 1) }); far += long / 2;
    // its plate: over the next one behind, with the rim lifted and bitten, and a corner that points backwards
    const jag = Array.from({ length: 12 }, () => dice()), bite = v => { const a = v * 11, k = Math.floor(a); return lerp(jag[k], jag[Math.min(11, k + 1)], a - k); };
    add(o, sheet(12, 40, (u, v) => {
      const a = v * 2 - 1, t = a * 1.72, back = smooth(.55, 1, Math.abs(a)), L = long * (first ? 1.75 : 1.42), x = long * (first ? 1.05 : .56) - u * L - u * (back * .32 + bite(v) * .16 - .08) * w * .5 + (first ? .1 * Math.cos(t) : 0), rim = Math.max(smooth(.76, .93, u), smooth(.93, .98, Math.abs(a))), keel = Math.exp(-Math.pow(a / .05, 2)), fold = Math.exp(-Math.pow((Math.abs(a) - .5) / .03, 2)), k = .92 + .25 * Math.pow(u, 1.8) + .04 * rim + .03 * keel - .035 * fold + (first ? .08 : 0) - (u === 1 ? .05 : 0);
      return { p: [x, h * k * Math.cos(t) * 1.06 + .12 * h, w * k * Math.sin(t)], e: rim, g: clamp(fold * .55 + smooth(.22, 0, u) * .9) };
    }), 'plate', 10 + i, i);
    // the bulb under it, wrinkled, and the pale skin that joins it to the next
    const b = add(o, orb(long * .74, h * .86, w * .80, (x, y, z, a, t) => ({ k: 1 + .035 * Math.sin(t * 9 + i) * Math.sin(a) + .03 * Math.sin(a * 11), g: smooth(.62, .98, Math.abs(x)) * .85 + .12 * (.5 + .5 * Math.sin(t * 9 + i)) })), 'bulb', 40, i); b.position.y = -h * .34;
    // the spine on its back, longest behind the shoulders
    const l = (1.0 + 1.25 * smooth(0, .14, s) * (1 - .62 * smooth(.35, 1, s))) * (.9 + dice() * .2); spines.push(horn(o, V(-long * .1, h * 1.08, 0), V(-.62, 1, (dice() - .5) * .16), V(-1, -.25, 0), l, .19 * Math.sqrt(w), .5, 'spine', 45, i));
    // and a leg on each side
    for (const side of [-1, 1]) {
      const k = lerp(1.02, .62, smooth(.25, 1, s)) * (i < 2 ? .8 : 1), L = [1.6 * k, 1.95 * k, 1.6 * k], id = 90 + i * 2 + (side > 0 ? 1 : 0), p = [loose(), loose(), loose()]; const r = .25 * Math.sqrt(k);
      const hip = add(o, orb(.26 * w, .24 * w, .26 * w), 'bulb', id, i); hip.position.set(0, -h * .28, side * w * .74);
      add(p[0], joint(L[0], r * 1.05, r * 1.1), 'leg', id, i); add(p[1], joint(L[1], r, r * .85), 'leg', id, i + 7); add(p[2], thorn(L[2], r * .95, -.28), 'claw', id, i);
      legs.push({ i, side, L, p, hip: V(0, -h * .28, side * w * .74), foot: V(0, 0, 0), out: w * .74 + 2.35 * k });
    }
  }
  const TOTAL = far;
  // for the game it goes in pieces, one after another along its way (see taller.links): which segments are of each, and which meshes of which segment
  const PIECES = [[0, 2], [3, 5], [6, 8], [9, 11], [12, 14], [15, 17], [18, 21]], own = new Map(), mine = (m, i) => m.traverse(k => k.isMesh && own.set(k, i)); parts.forEach((p, i) => mine(p.o, i)); for (const l of legs) for (const p of l.p) mine(p, l.i);

  // ---- the head: a skull with holes for eyes, the great pincers, what it chews with and the feelers
  const head = loose(); add(head, orb(1.12, .84, 1.0, (x, y, z) => { const mid = Math.exp(-Math.pow(z / .05, 2)) * (y > 0 ? 1 : 0), brow = smooth(.16, 0, Math.abs(y - .22 - .3 * Math.max(0, x - .4))) * smooth(0, .4, x), cheek = smooth(.3, 0, Math.hypot(x - .35, y + .1)) * Math.abs(z); return { k: 1 - .03 * mid + .07 * brow - .05 * cheek - .08 * smooth(.6, 1, -y), e: brow * .6, g: mid * .6 + cheek * .5 + smooth(-.5, -.95, y) * .4 }; }), 'skull', 41, 1).position.x = .55;
  for (const side of [-1, 1]) for (const [x, y, z, r] of [[1.18, .34, .66, .15], [.92, .30, .82, .13], [1.06, .10, .80, .10]]) add(head, orb(r, r, r), 'hole', 44).position.set(x, y, side * z);
  const jaws = [], feelers = [];
  for (const side of [-1, 1]) {
    const jaw = group(head); jaw.position.set(.55, -.36, side * .72); const base = add(jaw, joint(1.15, .42, .44), 'claw', 47, 2); base.rotation.y = -side * .62; base.rotation.z = -.08; const tip = group(jaw); tip.position.set(.86, -.08, side * .62);
    const fang = horn(tip, V(0, 0, 0), V(1, -.02, side * .10), V(0, -.55, -side), 3.1, .35, 1.0, 'claw', 47, 3); horn(tip, V(1.0, -.1, -side * .12), V(.7, -.2, -side), V(1, 0, 0), .5, .11, .3, 'claw', 47, 4); jaws.push({ jaw, tip, fang, side });
    for (const [x, y, z, l] of [[1.42, -.42, .14, .62], [1.34, -.48, .36, .72], [1.12, -.52, .56, .56]]) horn(head, V(x, y, side * z), V(.35, -1, side * .1), V(-.3, 0, -side), l, .1, .5, 'claw', 46, x * 9);
    const chain = []; let to = group(head); to.position.set(1.32, .48, side * .42); for (let k = 0; k < 11; k++) { const q = lerp(.62, .5, k / 10), r = lerp(.105, .028, k / 10); add(to, joint(q, r, r * .92), 'claw', 49, k); chain.push(to); to = group(to); to.position.x = q * .96; } feelers.push({ chain, side });
  }
  // ---- and the tail: two long hooks and some hairs
  const tail = loose(), hooks = []; for (const side of [-1, 1]) { const o = group(tail); o.position.set(-.1, 0, side * .26); const a = add(o, joint(1.55, .2, .27), 'claw', 50 + side, 5), two = group(o); two.position.x = 1.5; const c = add(two, thorn(2.7, .26, -.42), 'claw', 50 + side, 6); hooks.push({ o, two, side }); for (let k = 0; k < 4; k++) horn(tail, V(-.1, -.05 + k * .05, side * .15), V(-1, -.12 + k * .02 - dice() * .3, side * (.1 + k * .14)), V(0, -1, 0), 1.1 + dice() * .7, .035, .4, 'claw', 52, k); }

  mine(head, 0); mine(tail, N - 1);
  const middle = k => (parts[PIECES[k][0]].d + parts[PIECES[k][1]].d) / 2;
  const X = V(0, 0, 0), Y = V(0, 0, 0), Q = V(0, 0, 0); function lay(o, a, b, aside) { X.subVectors(b, a).normalize(); Q.copy(aside).addScaledVector(X, -aside.dot(X)).normalize(); Y.crossVectors(Q, X); o.matrix.makeBasis(X, Y, Q); o.matrix.setPosition(a); }
  const spot = (o, x, y, z) => V(0, 0, 0).copy(o.P).addScaledVector(o.T, x).addScaledVector(o.U, y).addScaledVector(o.Z, z);
  // from the hip to the foot: up and outwards to the knee, and then down
  function reach(leg, long, fat) {
    const o = parts[leg.i], hip = spot(o, leg.hip.x, leg.hip.y, leg.hip.z), L = leg.L.map(l => l * long), up = o.U, away = V(0, 0, 0).subVectors(leg.foot, hip); away.addScaledVector(up, -away.dot(up)); if (away.lengthSq() < .01) away.copy(o.Z).multiplyScalar(leg.side); away.normalize(); const aside = V(0, 0, 0).crossVectors(away, up).normalize();
    const heel = leg.foot.clone().addScaledVector(up, L[2] * .93).addScaledVector(away, -L[2] * .2), d = V(0, 0, 0).subVectors(heel, hip); let l = d.length(); const most = L[0] + L[1] - .03; if (l > most) { heel.copy(hip).addScaledVector(d, most / l); d.subVectors(heel, hip); l = most; } l = Math.max(l, Math.abs(L[0] - L[1]) + .12);
    const w = d.clone().normalize(), out = up.clone().addScaledVector(away, .6); out.addScaledVector(w, -out.dot(w)).normalize(); const x = (L[0] * L[0] + l * l - L[1] * L[1]) / (2 * l), knee = hip.clone().addScaledVector(w, x).addScaledVector(out, Math.sqrt(Math.max(0, L[0] * L[0] - x * x))), tip = heel.clone().addScaledVector(V(0, 0, 0).subVectors(leg.foot, heel).normalize(), L[2]);
    lay(leg.p[0], hip, knee, aside); lay(leg.p[1], knee, heel, aside); lay(leg.p[2], heel, tip, aside); for (const p of leg.p) p.matrix.scale(V(long, fat, fat));
  }

  const ground = (x, rough) => rough * (.62 * Math.sin(x * .42) + .36 * Math.sin(x * .93 + 1.2) + .12 * Math.sin(x * 2.6 + .4));
  function pose(what, t, o) {
    for (const m of own.keys()) m.visible = true;
    const long = o.legs, fat = o.wide ? 1.6 : 1, rough = what === 'morir' ? 0 : o.rough, walks = what === 'caminar' || what === 'trepar', beat = 1.9, held = .6, step = 1.75 * long, gone = walks ? t * beat * step / held : 0, at = x => ground(x + gone, rough), soft = x => (at(x - 1.1) + at(x) * 2 + at(x + 1.1)) / 4;
    let up = 0, hit = 0, dead = 0, lies = 0, open = .30 + .10 * Math.sin(t * 1.7), wave = o.piece !== undefined ? 0 : walks ? .42 : .3, ahead = 0, k = 0;
    if (what === 'atacar') { k = t % 2.0; up = smooth(0, .62, k) * (1 - smooth(1.35, 1.95, k)); hit = smooth(.92, 1.06, k) * (1 - smooth(1.2, 1.7, k)); ahead = hit * 1.6 - up * .8; open = .3 + up * .75 - hit * 1.05 + Math.sin(k * 40) * .06 * up; wave = .3 + up * .75; }
    if (what === 'morir') { k = Math.min(t % 4.6, 3.6); dead = smooth(.35, 2.1, k); lies = smooth(.2, 1.1, k) * .95; open = .3 + .7 * smooth(0, .3, k) * (1 - dead * .5); }
    // where the line of its back goes
    const mid = TOTAL / 2, neck = 9, pitch = [];
    parts.forEach((p, i) => { const s = i / (N - 1), x = mid - p.d + ahead; p.P.set(x, soft(x) + (.95 + p.h * .95) * (.55 + .45 * long) + (o.piece !== undefined ? 0 : 1.15) * Math.pow(1 - smooth(0, .3, s), 1.5) + Math.sin(t * 2 - i * .3) * .04, wave * Math.sin(p.d * .42 - (walks ? gone * .42 : t * .7)) * smooth(0, .12, s) * 1.6); });
    if (up > 0) for (let i = neck - 1; i >= 0; i--) { const a = parts[i], b = parts[i + 1], u = (neck - i) / neck, way = Math.atan2(a.P.y - b.P.y, a.P.x - b.P.x); pitch[i] = lerp(0, lerp(1.95 * smooth(0, .38, u) - 2.25 * smooth(.48, 1, u), 1.0 * smooth(0, .35, u) - 1.25 * smooth(.4, 1, u), hit), up) + (1 - up) * .12; }
    if (up > 0) for (let i = neck - 1; i >= 0; i--) { const a = parts[i], b = parts[i + 1], l = a.d - b.d; a.P.set(b.P.x - l * Math.cos(pitch[i]), b.P.y - l * Math.sin(pitch[i]), lerp(a.P.z, b.P.z * .9, up)); }
    if (dead || what === 'morir') {      // it writhes, and rolls up around its own belly with the tail inside
      const fight = Math.sin(clamp(k / 1.9) * Math.PI), from = Math.floor(N * .6), turns = i => { const v = 1 - i / (N - 1); return 5.0 - 8.4 * (1 - Math.pow(1 - v, 1.22)); }, a = i => lerp(fight * .75 * Math.sin(i * .55 - k * 11), turns(i), dead), P0 = parts[from].P; P0.set(0, 0, 0);
      for (let i = from - 1; i >= 0; i--) { const l = parts[i + 1].d - parts[i].d, q = a(i + .5); parts[i].P.copy(parts[i + 1].P).add(V(Math.cos(q) * l, Math.sin(q) * l, .16 * dead)); } for (let i = from + 1; i < N; i++) { const l = parts[i].d - parts[i - 1].d, q = a(i - .5); parts[i].P.copy(parts[i - 1].P).add(V(-Math.cos(q) * l, -Math.sin(q) * l, -.16 * dead)); }
      const c = V(0, 0, 0); for (const p of parts) c.addScaledVector(p.P, 1 / N); for (const p of parts) p.P.sub(c).applyAxisAngle(V(1, 0, 0), -lies);      // and lies down
      const nose = parts[0].P.y + (parts[0].P.y - parts[2].P.y) * 1.6 - 1.5 * (1 - dead * .4); let low = nose, x0 = 1e9, x1 = -1e9; for (const p of parts) { low = Math.min(low, p.P.y - lerp(1.75 * (.55 + .45 * long), p.h * 1.1 + .45, dead)); x0 = Math.min(x0, p.P.x); x1 = Math.max(x1, p.P.x); } for (const p of parts) { p.P.y -= low; p.P.x -= (x0 + x1) / 2; }
    }
    parts.forEach((p, i) => {
      const a = parts[Math.max(0, i - 1)].P, b = parts[Math.min(N - 1, i + 1)].P; p.T.subVectors(a, b).normalize(); p.Z.set(0, Math.sin(lies), Math.cos(lies)).addScaledVector(p.T, -p.T.dot(p.Z)).normalize(); p.U.crossVectors(p.Z, p.T);
      const roll = dead * lerp(1.05, -.25, smooth(.1, .75, i / (N - 1))) + up * (i < neck ? .28 * Math.sin((neck - i) / neck * Math.PI) : 0); if (roll) { const u = p.U.clone(), z = p.Z.clone(), c = Math.cos(roll), s = Math.sin(roll); p.U.copy(u).multiplyScalar(c).addScaledVector(z, -s); p.Z.copy(z).multiplyScalar(c).addScaledVector(u, s); }
      p.o.matrix.makeBasis(p.T, p.U, p.Z); if (o.wide) p.o.matrix.scale(V(1, 1.3, 1.3)); p.o.matrix.setPosition(p.P);      // (seen as small as in the game, it is a little stouter and has half the spines and legs, or it would be all lines)
     
    });
    // the legs: a wave that runs along the body; those that are in the air beat it
    for (const leg of legs) {
      const p = parts[leg.i], { side, i, foot: f } = leg, free = i < neck ? up * smooth(neck, neck - 2.5, i) : 0, u = (t * beat + i * .135 + (side > 0 ? .42 : 0)) % 1; let dx = 0, dy = 0;
      if (walks) { if (u < held) dx = lerp(.5, -.5, u / held) * step; else { const v = (u - held) / (1 - held); dx = lerp(-.5, .5, smooth(0, 1, v)) * step; dy = Math.sin(v * Math.PI) * .75; } } else dx = .45 * Math.sin(i * .95 + side) + .08 * Math.sin(t * 3 + i);
      const x = p.P.x + dx, z = p.P.z + side * leg.out * (.5 + .5 * long); f.set(x, at(x) + dy, z);
      if (free > 0) { const beat_ = Math.sin(t * 15 + i * .9 + side) * .28; f.lerp(spot(p, .55 + beat_, -1.35 * long + beat_ * .5, side * (leg.out + .35 * long)), free); }
      if (what === 'morir') { const j = Math.sin(t * 27 + i * 1.7 + side) * .22 * (1 - smooth(1.8, 3.2, k)); f.lerp(spot(p, .3 + j, -p.h * .7 - lerp(1.6, .95, dead) * long + j, side * lerp(leg.out, p.w * .55, dead)), smooth(0, .3, k)); }
      reach(leg, long, fat);
    }
    // the head goes on from the neck; it looks at what is before it
    const n = parts[0], turn = new THREE.Matrix4().makeRotationFromEuler(new THREE.Euler(0, .10 * Math.sin(t * .9) * (1 - dead), .0 - .22 * (1 - up) + .1 * Math.sin(t * 1.3) * (1 - dead) - dead * .35, 'YZX')); head.matrix.makeBasis(n.T, n.U, n.Z).multiply(turn); head.matrix.setPosition(spot(n, n.long * .85, -.10, 0));
    const e = parts[N - 1]; tail.matrix.makeBasis(e.T, e.U, e.Z); tail.matrix.setPosition(spot(e, -e.long * .55, .05, 0));
    for (const { jaw, side } of jaws) { jaw.rotation.y = -side * (open - .28) * .75; jaw.rotation.z = .1 * up - .05; jaw.scale.setScalar(o.jaws); }
    for (const { chain, side } of feelers) chain.forEach((c, j) => { const w = Math.sin(t * 3.1 - j * .55 + side) * .05; if (!j) c.rotation.set(0, -side * (.30 + .1 * up), .95 - .75 * up + w - dead * .9); else c.rotation.set(0, -side * .02, lerp(j < 4 ? -.02 : .17, .13, up) + w - dead * .22); const f = o.wide ? 1.9 : 1; c.children[0].scale.set(1, f, f); if (!j) c.scale.setScalar(o.feelers); });
    for (const { o: h, two, side } of hooks) { const w = Math.sin(t * 1.9 + side) * .07; h.rotation.set(0, Math.PI + side * (.34 + w + up * .25), .04 + up * .45 + dead * .3); two.rotation.set(0, -side * .5, -.05); }
    spines.forEach((m, i) => { m.visible = !o.wide || i % 2 === 1; const q = Math.max(.001, o.thorns), f = o.wide ? 1.7 : 1; m.scale.set(q, (.6 + .4 * q) * f, (.6 + .4 * q) * f); }); for (const l of legs) for (const p of l.p) p.visible = !o.wide || l.i % 2 === (l.side > 0 ? 0 : 1);
    if (o.piece !== undefined) { const [a, b] = PIECES[o.piece]; for (const [m, i] of own) m.visible = m.visible && i >= a && i <= b; rig.position.x = middle(o.piece) - mid; } else rig.position.x = 0;
    shared.uWear.value = o.wear; shared.uBorn.value = o.born || 0; shared.uTime.value = t; return { gone, at };
  }
  return { rig, meshes, pose, ground, links: { many: PIECES.length, at: k => middle(k) - middle(0) } };
}
const IT = {
  name: 'Ciempiés de veta', side: 'Plaga', level: 3, make: Centipede, born: BORN, forms: { ciempies: {} }, cycle: 1 / 1.9, when: { atacar: [.3, .7, .95, 1.1, 1.5], morir: [.1, .5, .9, 1.3, 1.7, 2.1, 2.6, 3.5] }, span: 42, unit: 32, high: per => Math.round(per * 6), fast: 1, extra: ['#14314a', '#1f4f70', '#2f7391', '#4596a4', '#b85a2a', '#dc8246', '#d8c39a', '#f0e2c0'], thumb: [84, 44, 20],
  look: act => ({ far: act === 'atacar' ? 50 : act === 'morir' ? 38 : act === 'trepar' ? 68 : 45, at: act === 'trepar' ? [-2, 0] : [act === 'atacar' ? 1 : 0, act === 'atacar' ? 5 : act === 'morir' ? 2.5 : 3] }),
  knobs: [['size', 'Tamaño en el juego', 50, 110, 1, 75, CELLS], ['legs', 'Largo de las patas', .6, 1.4, .05, 1, PC], ['thorns', 'Púas', 0, 2, .1, 1, PC], ['jaws', 'Pinzas', .6, 1.6, .05, 1, PC], ['feelers', 'Antenas', .4, 1.6, .1, 1, PC], ['wear', 'Óxido', 0, 1.4, .1, .8, PC], ['rough', 'Terreno irregular', 0, 1.5, .1, 1, PC], ['speed', 'Velocidad', 0, 1.5, .1, 1, PC]]
};
