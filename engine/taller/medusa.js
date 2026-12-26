// The jellyfish of the void: a bell of glass over lobes that glow, arms like torn ribbons, and threads with a light at each end. It swims in pushes: the bell closes, it goes up and on, and sinks until the next.
// What hangs from it is drawn where the body was a moment ago, the longer ago the farther down: so it trails after it, and any moment can be drawn without the ones before
const MATS = {
  bell: paint({ base: '#d0489a', dark: '#6d2264', rust: '#b23a8c', moss: '#d95a9c', rim: '#a9c4dc', flesh: '#ffb060', spec: .55, bump: .35, scale: .8, lit: .30, seed: 1 }), under: paint({ base: '#5e1f3c', dark: '#26101f', rust: '#74304a', moss: '#4a1a38', rim: '#8d5068', spec: .5, bump: .5, seed: 2 }), stalk: paint({ base: '#6f6d92', dark: '#33304f', rust: '#7d5578', moss: '#58789a', rim: '#a3a8c4', spec: .4, seed: 3 }),
  ring: paint({ base: '#8fe0de', dark: '#4f9fa8', rim: '#c8fbf4', flesh: '#7fe6e0', spec: .8, bump: .1, lit: .35, seed: 4 }), thread: paint({ base: '#7fc3cf', dark: '#3f7d95', rust: '#6b9cc0', moss: '#8fd4c8', flesh: '#d9805a', spec: .5, bump: .2, lit: .12, seed: 5 }), warm: paint({ base: '#f59a4c', dark: '#d9773a', flesh: '#f7a456', spec: .4, bump: 0, lit: .38, seed: 6 }), cool: paint({ base: '#cfdcff', dark: '#a9bdf0', flesh: '#c4d6ff', spec: .4, bump: 0, lit: .4, seed: 7 }),
  arm0: paint({ base: '#d07a54', dark: '#7d3d34', rust: '#b8604a', moss: '#e09a68', rim: '#f0b48a', spec: .4, seed: 8 }), arm1: paint({ base: '#4fa294', dark: '#1f5560', rust: '#3c8490', moss: '#6fc0a4', rim: '#a4e0cc', spec: .4, seed: 9 }), arm2: paint({ base: '#8f74a8', dark: '#4a3866', rust: '#7a5a90', moss: '#a88abc', rim: '#cdb4dc', spec: .4, seed: 10 }), arm3: paint({ base: '#5a84a8', dark: '#29425f', rust: '#4a6a94', moss: '#74a4bc', rim: '#a8cce0', spec: .4, seed: 11 }),
  bolt: new THREE.MeshBasicMaterial({ color: '#b4f4ff', side: THREE.DoubleSide }),
  glass: new THREE.ShaderMaterial({ transparent: true, depthWrite: false, uniforms: { uDead: shared.uDead, uGlow: shared.uGlow }, vertexShader: 'varying vec3 n,v;void main(){vec4 m=modelViewMatrix*vec4(position,1.);n=normalMatrix*normal;v=-m.xyz;gl_Position=projectionMatrix*m;}',
    fragmentShader: 'varying vec3 n,v;uniform float uDead,uGlow;void main(){vec3 a=normalize(n),b=normalize(v);float d=abs(dot(a,b)),e=pow(1.-d,2.);float s=pow(max(0.,dot(a,normalize(normalize(vec3(-.45,.8,.6))+b))),60.);vec3 c=mix(vec3(.42,.82,.84),vec3(.5,.55,.55),uDead)*(.85+.4*uGlow*(1.-uDead));gl_FragColor=vec4(c+s,clamp(.05+.85*e+s*.9,0.,.95));}' })
};
const SKINS = { medusa: {} };
// from where to where each setting goes
const BORN = { size: [38, 48], legs: [.9, 1.25], arms: [.75, 1.25], glow: [.6, 1.5], tone: [0, .8] };
const TONES = [['#d0489a', '#6d2264', '#b23a8c', '#d95a9c'], ['#8a56cc', '#3a2470', '#7446b4', '#a468cc']].map(l => l.map(hex));
function Jelly() {
  const R = 3.3, H = 3.1, LOBES = 11, rig = new THREE.Group(), body = new THREE.Group(), meshes = [], dice = chance(5); rig.add(body); body.rotation.order = 'ZXY';
  const add = (to, geo, mat, id) => { const m = new THREE.Mesh(geo, MATS[mat]); m.userData.id = id; m.frustumCulled = false; meshes.push(m); to.add(m); return m; };
  // ---- the bell: from its top, at 0, to its rim, at 1; the middle of it a little over the rim
  const wave = a => .13 * Math.cos(a * LOBES), dome = (u, a, k, more = 0) => { const s = u * 1.66, r = Math.sin(Math.min(s, 1.57)) * R * k - Math.max(0, s - 1.57) * .9; return [Math.cos(a) * r, Math.cos(s) * H * k + more - (u > .9 ? wave(a) * (u - .9) * 10 : 0), Math.sin(a) * r]; };
  add(body, sheet(30, 132, (u, v) => { const a = v * TAU, l = Math.abs(((v * LOBES) % 1) - .5) * 2, seam = Math.exp(-Math.pow((1 - l) / .13, 2)) * smooth(.12, .3, u), k = .90 + .05 * (1 - l * l) * smooth(.1, .5, u) - .05 * seam, top = smooth(.22, .05, u); return { p: dome(u * .985, a, k), e: seam * .85, g: top * .55 + smooth(.86, 1, u) * .35, f: Math.exp(-Math.pow((u - .60) / .20, 2) - Math.pow(l / .55, 2)) }; }), 'bell', 10);
  add(body, sheet(18, 132, (u, v) => { const a = v * TAU, fold = Math.sin(a * LOBES) * .5 + .5; return { p: dome(u, a, .84 + .03 * fold, -.05), g: fold * .5 + .4 * (1 - u), e: smooth(.94, 1, u) * .6 }; }), 'under', 11);
  const glass = add(body, sheet(34, 132, (u, v) => ({ p: dome(u, v * TAU, 1.02) })), 'glass', 12); glass.renderOrder = 5;
  add(body, sheet(132, 8, (u, v) => { const a = u * TAU, b = v * TAU, p = dome(1, a, 1.02), r = .115; return { p: [p[0] + Math.cos(a) * Math.cos(b) * r, p[1] + Math.sin(b) * r, p[2] + Math.sin(a) * Math.cos(b) * r], e: .3, f: .5 }; }), 'ring', 13);
  // what hangs in the middle: a stalk that opens in points
  add(body, sheet(16, 60, (u, v) => { const a = v * TAU, points = Math.pow(.5 + .5 * Math.cos(a * 5), 1.5), r = lerp(.75, .55, smooth(0, .4, u)) + smooth(.4, 1, u) * (.35 + .85 * points), y = 1.2 - u * 2.1 - smooth(.6, 1, u) * points * .55; return { p: [Math.cos(a) * r, y, Math.sin(a) * r], e: smooth(.9, 1, u), g: (.5 + .5 * Math.cos(a * 10)) * .3 }; }), 'stalk', 14);

  // ---- strands: a band about a line that changes from one moment to the next. `wide` and `thick`: half of it at each height; `turns`: how much it is twisted
  function strand(n, sides, mat, id, wide, thick, turns, warm) {
    const geo = sheet(n, sides, (u, v) => ({ p: [0, 0, 0], f: warm ? warm(u) : 0, e: mat.startsWith('arm') ? Math.pow(Math.abs(Math.cos(v * TAU)), 4) * .8 : 0 })), mesh = add(rig, geo, mat, id), P = Array.from({ length: n + 1 }, () => V(0, 0, 0)), at = geo.attributes.position, T = V(0, 0, 0), A = V(0, 0, 0), B = V(0, 0, 0), off = dice() * 9;
    return { mesh, P, n, lay(fat = 1) {
      for (let i = 0; i <= n; i++) {
        const s = i / n; T.subVectors(P[Math.min(n, i + 1)], P[Math.max(0, i - 1)]).normalize(); A.set(.2, .1, 1).addScaledVector(T, -(.2 * T.x + .1 * T.y + T.z)).normalize(); B.crossVectors(T, A); const w = off + s * turns, c = Math.cos(w), q = Math.sin(w), a = wide(s), b = thick(s) * fat;
        for (let j = 0; j <= sides; j++) { const v = j / sides * TAU, x = Math.cos(v) * a(v) * fat, y = Math.sin(v) * b, X = x * c - y * q, Y = x * q + y * c; at.setXYZ(i * (sides + 1) + j, P[i].x + A.x * X + B.x * Y, P[i].y + A.y * X + B.y * Y, P[i].z + A.z * X + B.z * Y); }
      } at.needsUpdate = true; geo.computeVertexNormals();
    } };
  }
  const threads = [], arms = [], THREADS = 22;
  for (let i = 0; i < THREADS; i++) {
    const hot = i % 2 === 0, a = (i + dice() * .5) / THREADS * TAU, long = hot ? 6.6 + dice() * 1.5 : 4.4 + dice() * 1.4, bead = s => .075 * (1 - .35 * s) * (1 + .30 * Math.sin(s * long * 11)); const o = strand(44, 6, 'thread', 20 + i, s => () => bead(s), bead, 0, hot ? s => smooth(.25, .95, s) : null);
    const light = add(rig, orb(hot ? .30 : .17, hot ? .24 : .14, hot ? .24 : .14, () => ({ f: 1 })), hot ? 'warm' : 'cool', hot ? 47 : 46); threads.push({ ...o, i, a, hot, long, light, root: V(Math.cos(a) * R * .99, 0, Math.sin(a) * R * .99), odd: dice() * 9 });
  }
  for (let i = 0; i < 7; i++) { const a = (i + dice() * .4) / 7 * TAU, long = 5.2 + dice() * 1.6, o = strand(48, 8, 'arm' + i % 4, 50 + i, s => { const w = .36 * Math.pow(1 - s, .55) * smooth(-.05, .08, s) + .02; return v => w * (1 + .42 * Math.sin(s * long * 7.5 + (Math.cos(v) > 0 ? 0 : 2)) ); }, s => .10 * (1 - s * .7), 3.2 + dice() * 2); arms.push({ ...o, i, a, long, root: V(Math.cos(a) * .85, -.75, Math.sin(a) * .85), odd: dice() * 9 }); }
  // ---- and the discharge: broken lines that jump from the ends of the threads
  const bolts = Array.from({ length: 9 }, () => { const geo = sheet(9, 1, () => ({ p: [0, 0, 0] })); return add(rig, geo, 'bolt', 48); });
  const dot = document.createElement('canvas'); dot.width = dot.height = 128; { const g = dot.getContext('2d'), f = g.createRadialGradient(64, 64, 8, 64, 64, 64); f.addColorStop(0, 'rgba(150,120,220,.55)'); f.addColorStop(.5, 'rgba(70,130,170,.16)'); f.addColorStop(1, 'rgba(0,0,0,0)'); g.fillStyle = f; g.fillRect(0, 0, 128, 128); } const halo = new THREE.Sprite(new THREE.SpriteMaterial({ map: new THREE.CanvasTexture(dot), blending: THREE.AdditiveBlending, depthWrite: false, transparent: true })); rig.add(halo);

  const ground = (x, rough) => rough * (.55 * Math.sin(x * .4) + .3 * Math.sin(x * .93 + 1.2) + .12 * Math.sin(x * 2.6 + .4)), UP = 9.4;
  // a push: how closed the bell is, how much of the way it has gone, and how high it is, at that part of the beat
  const closed = p => smooth(0, .16, p) * (1 - smooth(.2, .78, p)), goes = p => p < .1 ? p * .25 : .025 + .975 * (1 - Math.pow(1 - (p - .1) / .9, 2.4)), height = p => p < .1 ? -.12 * Math.sin(p / .1 * Math.PI) : p < .48 ? 1 - Math.pow(1 - (p - .1) / .38, 2.2) : 1 - Math.pow((p - .48) / .52, 1.7);
  // where the body is at that moment, how it leans and how closed it is. x: along the room
  function where(what, t) {
    if (what === 'atacar') { const k = ((t % 2.8) + 2.8) % 2.8, up = smooth(.1, .7, k) * (1 - smooth(2.0, 2.7, k)), zap = smooth(.8, .95, k) * (1 - smooth(1.8, 2.0, k)); return { x: up * 1.2 - 1.2, y: UP + .5 * Math.sin(k / 2.8 * TAU) + up * .8, lean: up * .80, shut: smooth(0, .16, k) * (1 - smooth(.2, .6, k)) + zap * (.35 + .12 * Math.sin(k * 55)), up, zap, flat: 0 }; }
    if (what === 'morir') { const k = Math.min(t, 3.6), fall = clamp((k - .25) / 1.0), flat = smooth(1.05, 1.75, k); return { x: 0, y: lerp(UP, 1.7, fall * fall) - flat * 1.35, lean: .5 * Math.sin(fall * 3.1) * (1 - flat) - .06 * flat, shut: k < .5 ? .8 * Math.sin(clamp(k / .5) * Math.PI) : 0, up: 0, zap: 0, flat }; }
    const swims = what === 'caminar', beat = swims ? 1.35 : 1.9, n = Math.floor(t / beat), p = t / beat - n; return { x: swims ? (n + goes(p)) * 4.4 : 0, y: UP - 1 + height(p) * (swims ? 2.5 : 1.7), lean: swims ? -.30 - .34 * closed(p) + .10 * height(p) : .05 * Math.sin(t * .9), shut: closed(p), up: 0, zap: 0, flat: 0 };
  }
  // the same, evened out: a thread does not follow every jerk, and less so towards its end
  const soft = (what, t, s) => { const a = where(what, t - .13 * s), b = where(what, t), c = where(what, t + .13 * s), o = {}; for (const k in b) o[k] = (a[k] + 2 * b[k] + c[k]) / 4; return o; };
  const rot = (v, a) => { const c = Math.cos(a), s = Math.sin(a), x = v.x * c - v.y * s; v.y = v.x * s + v.y * c; v.x = x; return v; };
  function pose(what, t, o) {
    if (what === 'morir') t = t % 4.8; const now = where(what, t), gone = now.x, at = x => ground(x + (what === 'caminar' ? gone : 0), what === 'morir' ? 0 : o.rough), x0 = what === 'caminar' ? gone : 0, dead = what === 'morir' ? smooth(.4, 2.2, t) : 0;
    const wideAt = w => 1 - .30 * w.shut + .32 * w.flat, tallAt = w => 1 + .20 * w.shut - .74 * w.flat; body.position.set(now.x - x0, now.y, 0); body.rotation.set(0, t * .05, now.lean); body.scale.set(wideAt(now), tallAt(now), wideAt(now) * (1 - .16 * now.flat));
    const fat = o.wide ? 1.75 : 1, tips = [];
    function run(l, long, lag, stiff) {
      for (let j = 0; j <= l.n; j++) {
        const s = j / l.n, w = soft(what, t - lag * s, s), p = l.P[j], out = 1 + .16 * Math.sin(s * 3.3) * (l.light ? 1 : .6) - .10 * s; p.set(l.root.x * wideAt(w) * out, l.root.y * tallAt(w), l.root.z * wideAt(w) * out); const d = V(0, -long * s, 0); rot(p, w.lean); rot(d, w.lean * lerp(1, .55, s)); p.add(d); p.x += w.x - x0; p.y += w.y;
        const sway = (.12 + .26 * s) * smooth(0, .2, s) * stiff; p.x += Math.sin(s * 5.2 - t * 2.3 + l.odd) * sway; p.z += Math.cos(s * 4.6 - t * 1.9 + l.odd * 1.7) * sway;
        if (now.up > 0) { const u = now.up * smooth(0, .35, s) * (l.light ? 1 : .55), a = l.a, far = long * s * (l.light ? 1.12 : .95), e = V(0, 0, 0).copy(l.root).multiplyScalar(wideAt(now)); rot(e, now.lean); e.x += now.x + far * .95; e.y += now.y - (l.light ? 1.2 : 2.4) * Math.sin(s * 1.6) - s * (1.2 + 1.8 * Math.sin(l.odd)) + Math.sin(s * 7 - t * 9 + l.odd) * .3 * s; e.z = e.z * (1 - .55 * s) + Math.cos(s * 6 - t * 7 + l.odd) * .3 * s; p.lerp(e, u); }
        if (what === 'morir') { const f = smooth(.9 + .3 * s, 1.7 + .5 * s, t), r = R * 1.28 + long * s * .78, a = l.a + .55 * Math.sin(s * 5 + l.odd) * s, e = V(Math.cos(a) * r, .12 + (l.light ? 0 : .10), Math.sin(a) * r * .8); if (!l.light) e.multiplyScalar(lerp(.75, .86, s)).setY(.14); p.y = Math.max(p.y, .12); p.lerp(e, f); } else p.y = Math.max(p.y, at(p.x) + .12);
      } l.lay(fat);
    }
    for (const l of threads) { const seen = !o.wide || l.i % 4 < 2 && l.i < 20; l.mesh.visible = l.light.visible = seen; if (!seen) continue; run(l, l.long * o.legs, .62, 1); const e = l.P[l.n], b = l.P[l.n - 2]; l.light.position.copy(e); l.light.quaternion.setFromUnitVectors(V(1, 0, 0), V(0, 0, 0).subVectors(e, b).normalize()); l.light.scale.setScalar((o.wide ? 1.45 : 1) * (1 + .12 * Math.sin(t * 3 + l.odd))); tips.push(e); }
    for (const l of arms) { l.mesh.visible = !o.wide || l.i < 5; if (l.mesh.visible) run(l, l.long * o.arms, .5, .8); }
    // each bolt goes from the end of a thread, breaking at random, and is another twenty times a second
    bolts.forEach((m, n) => { m.visible = now.zap > .3; if (!m.visible) return; const r = chance(Math.floor(t * 20) * 31 + n * 977 + 5); for (let k = 0; k < 4; k++) r(); const from = tips[Math.floor(r() * tips.length)], g = m.geometry.attributes.position, far = 2.2 + r() * 2.6, dir = V(1, (r() - .5) * 1.5, (r() - .5) * .8).normalize(), p = from.clone(); for (let j = 0; j <= 9; j++) { const w = (o.wide ? .15 : .085) * (1 - j / 12); g.setXYZ(j * 2, p.x, p.y - w, p.z); g.setXYZ(j * 2 + 1, p.x + w * .6, p.y + w, p.z); p.addScaledVector(dir, far / 9); p.y += (r() - .5) * .62; p.x += (r() - .5) * .3; p.z += (r() - .5) * .3; } g.needsUpdate = true; });
    halo.visible = !o.wide; halo.position.set(now.x - x0, now.y + .6, 0); halo.scale.setScalar(17 + now.zap * 3); halo.material.opacity = (1 - dead) * (.55 + .35 * now.shut) * o.glow;
    const T = clamp(o.tone); ['uBase', 'uDark', 'uRust', 'uMoss'].forEach((u, i) => MATS.bell.uniforms[u].value.copy(TONES[0][i]).lerp(TONES[1][i], T)); shared.uDead.value = dead * .8; shared.uGlow.value = o.glow * (.55 + .5 * now.shut + now.zap * .3) * (1 - dead * .85); shared.uWear.value = .8; shared.uBorn.value = o.born || 0; shared.uTime.value = t; return { gone: x0, at };
  }
  return { rig, meshes, pose, ground };
}
const PC = v => Math.round(v * 100) + ' %', TALL = v => v.toLocaleString('es-AR', { maximumFractionDigits: 1 }) + ' celdas de alto';
const IT = {
  name: 'Medusa de vacío', make: Jelly, born: BORN, skins: SKINS, skinned: [], first: 'medusa', span: 24, unit: 11.4, high: per => Math.round(per * 8), old: [26, 32, 31], fast: 1, best: 7, thumb: [60, 60, 32], acts: { 'Quieta': 'quieto', 'Nadar': 'caminar', 'Atacar': 'atacar', 'Morir': 'morir' },
  extra: ['#2c1030', '#5a1c52', '#8f2f78', '#c4468f', '#e873a4', '#f7a48c', '#ffd08a', '#fff0c0', '#5a3a94', '#8a5cc8', '#b48ae0', '#4fb0b8', '#8fe4e0', '#c8fbf4', '#cfdcff', '#6f86c0'], wet: [190, 246, 255], shines: (id, q) => id === 46 || id === 47 || id === 13 || id === 12 && q[0] + q[1] + q[2] > 330,
  look: act => ({ far: act === 'morir' ? 30 : 29, at: act === 'morir' ? [0, 4.5] : [act === 'atacar' ? 2 : 0, 7.2] }),
  knobs: [['size', 'Tamaño en el juego', 26, 70, 1, 42, TALL], ['legs', 'Largo de los hilos', .5, 1.4, .05, 1, PC], ['arms', 'Largo de los brazos', .4, 1.5, .05, 1, PC], ['glow', 'Brillo', 0, 2, .1, 1, PC], ['tone', 'Color: de rosa a violeta', 0, 1, .05, 0, PC], ['rough', 'Terreno irregular', 0, 1.5, .1, 1, PC], ['speed', 'Velocidad', 0, 1.5, .1, 1, PC]]
};
