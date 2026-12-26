// The mite of the hull, modelled in three dimensions: a figure in parts, a skeleton whose feet hold on to the ground, and what it does. x: forward, y: up, z: towards us.
// It is only the workshop: what the game reads are the pictures that come out of it
const V = (x, y, z) => new THREE.Vector3(x, y, z), lerp = (a, b, t) => a + (b - a) * t, clamp = (v, a = 0, b = 1) => Math.min(b, Math.max(a, v)), smooth = (a, b, v) => { v = clamp((v - a) / (b - a)); return v * v * (3 - 2 * v); }, TAU = Math.PI * 2;
function chance(seed) { return () => { seed = seed * 1664525 + 1013904223 >>> 0; return seed / 4294967296; }; }

// ---- what it is made of: one shader for all, that gives each its stains, its cracks and its light
const NOISE = `
float hash(vec3 p){ p=fract(p*.3183099+vec3(.1,.17,.13)); p*=17.; return fract(p.x*p.y*p.z*(p.x+p.y+p.z)); }
float noise(vec3 x){ vec3 i=floor(x), f=fract(x); f=f*f*(3.-2.*f); return mix(mix(mix(hash(i),hash(i+vec3(1,0,0)),f.x),mix(hash(i+vec3(0,1,0)),hash(i+vec3(1,1,0)),f.x),f.y),mix(mix(hash(i+vec3(0,0,1)),hash(i+vec3(1,0,1)),f.x),mix(hash(i+vec3(0,1,1)),hash(i+vec3(1,1,1)),f.x),f.y),f.z); }
float fbm(vec3 p){ return noise(p)*.52+noise(p*2.03+3.1)*.29+noise(p*4.1+7.7)*.19; }`;
const shared = { uWear: { value: 1 }, uGlow: { value: .35 }, uTime: { value: 0 }, uCalm: { value: 1 }, uBorn: { value: 0 }, uSmall: { value: 0 } };      // uCalm: how much of the grain is left; for so few cells as in the game, less. uBorn: where its stains fall, in each others; uSmall: seen as small as in the game, where only what is large is seen
const hex = c => new THREE.Color(c);
function paint(o) {
  return new THREE.ShaderMaterial({
    side: THREE.DoubleSide,
    uniforms: { ...shared, uBase: { value: hex(o.base) }, uDark: { value: hex(o.dark) }, uRust: { value: hex(o.rust || o.dark) }, uMoss: { value: hex(o.moss || o.base) }, uRim: { value: hex(o.rim || o.base) }, uFlesh: { value: hex(o.flesh || o.base) }, uSpec: { value: o.spec ?? .35 }, uBump: { value: o.bump ?? .5 }, uVein: { value: o.vein || 0 }, uShine: { value: o.shine || 0 }, uSeed: { value: o.seed || 0 }, uScale: { value: o.scale || 1 } },
    vertexShader: `attribute float aEdge, aGroove, aFlesh; varying vec3 vP, vN, vV; varying float vE, vG, vF, vZ; uniform float uSeed;
      void main(){ vP=position+uSeed*7.; vN=normalMatrix*normal; vec4 m=modelViewMatrix*vec4(position,1.); vV=-m.xyz; vE=aEdge; vG=aGroove; vF=aFlesh; vZ=(modelMatrix*vec4(position,1.)).z; gl_Position=projectionMatrix*m; }`,
    fragmentShader: NOISE + `varying vec3 vP, vN, vV; varying float vE, vG, vF, vZ; uniform vec3 uBase,uDark,uRust,uMoss,uRim,uFlesh; uniform float uWear,uGlow,uTime,uSpec,uBump,uVein,uShine,uScale; uniform mat3 normalMatrix; uniform float uCalm, uBorn, uSmall;
#define uTurn normalMatrix
      void main(){
        vec3 q=vP*uScale; float big=fbm(q*.55), mid=fbm(q*1.35+11.), fine=mix(.5,fbm(q*3.1+5.),uCalm);
        vec3 c=mix(uDark,uBase,smoothstep(.22,.62,big*.6+fine*.45)); vec3 at=vec3(uBorn*3.7,uBorn*1.9,uBorn*5.3); float wide=(uWear-1.)*.13+uSmall*.05, rust=fbm(q*mix(1.35,.7,uSmall)+11.+at), moss=fbm(q*mix(1.8,.85,uSmall)+31.+at*1.7), much=min(1.,uWear*1.3); c=mix(c,uRust*(1.-.12*uSmall),smoothstep(.5-wide,.62-wide,rust)*.9*much); c=mix(c,uMoss*(1.-.22*uSmall),smoothstep(.54-wide,.65-wide,moss*.8+fine*.2)*.85*much); c=mix(c,uFlesh*(.65+.7*fine),vF);
        c=mix(c,uRim*(.75+.5*fine),smoothstep(.3,.9,vE)*.9); c*=1.-.86*vG;
        #define RELIEF(p) (noise((p)*2.6+9.)*.55+noise((p)*6.3+2.)*.22)
        float h=RELIEF(q); vec2 k_=vec2(.05,0.); vec3 slope=vec3(RELIEF(q+k_.xyy)-h,RELIEF(q+k_.yxy)-h,RELIEF(q+k_.yyx)-h)/.05, n=normalize(normalize(gl_FrontFacing?vN:-vN)-uTurn*slope*.42*uBump*uCalm);
        vec3 v=normalize(vV), l=normalize(vec3(-.35,.85,.55)); float d=dot(n,l), key=smoothstep(-.25,.95,d); vec3 light=vec3(.16,.19,.25)+vec3(.92,.86,.78)*key*key+vec3(.16,.10,.20)*max(0.,dot(n,vec3(.6,-.5,.3)));
        c*=light; float s=pow(max(0.,dot(n,normalize(l+v))),uShine>0.?90.:22.)*uSpec*(.3+.9*fine); c+=s*vec3(.80,.88,.84); c+=pow(1.-max(0.,dot(n,v)),3.)*vec3(.13,.19,.21)*(.4+.6*max(0.,n.y));
        c*=mix(.5,1.,smoothstep(-3.6,-.2,vZ));
        if(uVein>0.){ float k=abs(fbm(vP*1.15+3.)-.47), w=smoothstep(.030+.07*uSmall,.004+.03*uSmall,k); c=mix(c,vec3(.72,1.,.22)*1.25,w*uGlow*uVein); c+=vec3(.35,.55,.08)*smoothstep(.13,.0,k)*uGlow*.55*uVein; }
        gl_FragColor=vec4(c,1.); }`
  });
}
const SHELL = { base: '#6f9b97', dark: '#33525a', rust: '#7d4f45', moss: '#8d8a3e', rim: '#b98a76', flesh: '#5e2f35' };
const MATS = {
  shell: paint({ ...SHELL, seed: 1 }), shield: paint({ ...SHELL, base: '#79a39c', seed: 2 }), leg: paint({ ...SHELL, base: '#6d9c96', rust: '#8a4f44', flesh: '#8c443f', scale: 1.5, seed: 3 }), helm: paint({ ...SHELL, base: '#86aca4', scale: 1.4, seed: 4, spec: .5 }),
  flesh: paint({ base: '#7c4442', dark: '#35191f', rust: '#9c5a4c', moss: '#6b4a3a', rim: '#b06a5a', spec: .55, scale: 1.7, seed: 5 }), belly: paint({ base: '#6b5148', dark: '#2b2029', rust: '#584050', moss: '#7c6a38', rim: '#8d6a5c', spec: .4, vein: 1, seed: 6 }),
  horn: paint({ base: '#d9b36a', dark: '#6d4526', rust: '#8b5a30', moss: '#e9d6a0', rim: '#f2e2b4', spec: .7, bump: .25, scale: 2.4, seed: 7 }), eye: paint({ base: '#0b0b10', dark: '#050508', spec: 2.6, bump: 0, shine: 1, seed: 8 }), socket: paint({ base: '#8f5638', dark: '#3d1d1e', rust: '#a86a40', rim: '#d29a5a', spec: .4, scale: 3, seed: 9 }),
  drool: new THREE.MeshBasicMaterial({ color: '#8fe23a', transparent: true, opacity: .92 })
};

// ---- shapes: a sheet bent as told, whose edges, grooves and bare flesh the paint knows about
function sheet(nu, nv, at) {
  const p = [], e = [], g = [], f = [], x = []; for (let i = 0; i <= nu; i++) for (let j = 0; j <= nv; j++) { const r = at(i / nu, j / nv); p.push(...r.p); e.push(r.e || 0); g.push(r.g || 0); f.push(r.f || 0); }
  for (let i = 0; i < nu; i++) for (let j = 0; j < nv; j++) { const a = i * (nv + 1) + j, b = a + nv + 1; x.push(a, b, a + 1, b, b + 1, a + 1); }
  const o = new THREE.BufferGeometry(); o.setAttribute('position', new THREE.Float32BufferAttribute(p, 3)); for (const [n, l] of [['aEdge', e], ['aGroove', g], ['aFlesh', f]]) o.setAttribute(n, new THREE.Float32BufferAttribute(l, 1)); o.setIndex(x); o.computeVertexNormals(); return o;
}
const curve = pts => t => { const n = pts.length - 1, k = Math.min(n - 1, Math.floor(clamp(t) * n)), u = clamp(t) * n - k, a = pts[Math.max(0, k - 1)], b = pts[k], c = pts[k + 1], d = pts[Math.min(n, k + 2)]; return .5 * (2 * b + (c - a) * u + (2 * a - 5 * b + 4 * c - d) * u * u + (3 * b - a - 3 * c + d) * u * u * u); };
// a thorn along x that bends upwards
const thorn = (long, r, bend = .5) => sheet(9, 7, (u, v) => { const a = v * TAU, w = r * Math.pow(1 - u, .8) + .004; return { p: [long * u * (1 - bend * u * .25), long * bend * u * u * .7 + Math.cos(a) * w, Math.sin(a) * w], e: u }; });
// a piece of a leg along x: narrow where it is joined, swollen, with a collar at its end
const joint = (long, a, b, bare) => sheet(18, 14, (u, v) => { const t = v * TAU, ridge = 1 + .10 * Math.pow(Math.max(0, Math.cos(t)), 6); let r = lerp(a, b, u) * (.66 + .46 * Math.pow(Math.sin(Math.PI * clamp(u * 1.02)), .7)) * ridge; r += lerp(a, b, u) * .24 * smooth(.76, .9, u) * (1 - smooth(.95, 1, u)); if (u === 0 || u === 1) r *= .25; return { p: [long * u, Math.cos(t) * r * 1.08, Math.sin(t) * r], e: smooth(.8, .9, u) * (1 - smooth(.93, 1, u)) * .8, g: smooth(.93, 1, u) * .7 + smooth(.12, 0, u) * .6, f: bare ? 1 : smooth(.2, .02, u) }; });
const orb = (rx, ry, rz, more) => sheet(26, 32, (u, v) => { const a = u * Math.PI, t = v * TAU, d = [Math.cos(a), Math.sin(a) * Math.cos(t), Math.sin(a) * Math.sin(t)], m = more ? more(...d, a, t) : {}; const k = m.k || 1; return { p: [d[0] * rx * k, d[1] * ry * k, d[2] * rz * k], e: m.e, g: m.g, f: m.f }; });

const SKINS = { acaro: {}, acaro_acido: { base: '#8a9a5a', dark: '#3c4a24', rust: '#6b5a2a', moss: '#b6c23e', glow: '#b8ff3a' }, acaro_chispa: { base: '#6a86a8', dark: '#26344e', rust: '#5a4a6a', moss: '#57b6c8', glow: '#6fe6ff' } };
// How each one is born: from where to where every setting goes. `variants`: so many, that share out each range among them in an order of its own, so that no two are alike and the ends are all there
const BORN = { size: [24, 28], legs: [.75, .75], thorns: [.75, 1.5], eyes: [.75, .75], drool: [.3, .3], wear: [0, 1.4], glow: [0, 2] };
const born = dice => { const o = {}; for (const k in BORN) o[k] = lerp(...BORN[k], dice()); o.born = Math.floor(dice() * 99); return o; };
function variants(n) { const dice = chance(20), all = Array.from({ length: n }, () => ({})); for (const k in BORN) { const order = all.map((_, i) => i); for (let i = n - 1; i > 0; i--) { const j = Math.floor(dice() * (i + 1)); [order[i], order[j]] = [order[j], order[i]]; } order.forEach((at, i) => all[at][k] = lerp(...BORN[k], i / (n - 1))); } all.forEach((o, i) => o.born = i * 7 % 13); return all; }
function Mite() {
  const rig = new THREE.Group(), body = new THREE.Group(), rear = new THREE.Group(), head = new THREE.Group(), meshes = [], thorns = [], eyes = []; rig.add(body); body.add(rear, head); body.matrixAutoUpdate = true; const dice = chance(7);
  const add = (to, geo, mat, id) => { const m = new THREE.Mesh(geo, MATS[mat]); m.userData.id = id; meshes.push(m); to.add(m); return m; };
  const stick = (to, at, way, long, r, bend, id) => { const m = add(to, thorn(long, r, bend), 'horn', id); m.position.copy(at); m.quaternion.setFromUnitVectors(V(1, 0, 0), way.clone().normalize()); thorns.push(m); return m; };

  // the belly end: rings of plates, each over the next, that go up behind the shield and down to a point
  const cy = curve([.72, 1.0, 1.02, .68, .1, -.5]), ry = curve([1.8, 2.0, 1.98, 1.68, 1.1, .2]), rz = curve([2.1, 2.35, 2.35, 2.0, 1.3, .22]), cx = s => .2 - 6.6 * s, on = (s, t, k = 1) => V(cx(s) - (Math.cos(t) * .0), cy(s) + ry(s) * k * Math.cos(t), rz(s) * k * Math.sin(t)); rear.position.set(-.6, 0, 0);
  const rings = []; for (let n = 0; n < 7; n++) {
    const s0 = n / 7 - .02, s1 = Math.min(1, (n + 1) / 7 + .035), ring = new THREE.Group(); rear.add(ring); rings.push(ring);
    add(ring, sheet(16, 56, (u, v) => {
      const lobe = 1 - .12 * Math.pow(u - .55, 2) * 4, t = (v * 2 - 1) * (1.80 * lobe + .06 * Math.sin(u * 5)), s = lerp(s0, s1, u), a = Math.abs(t); const seam = Math.exp(-Math.pow((a - .42) / .035, 2)) + Math.exp(-Math.pow((a - 1.18) / .035, 2)), hump = .045 * Math.max(Math.cos(clamp(t / .42, -1, 1) * 1.57), Math.sin(clamp((a - .42) / .76) * Math.PI) * 1.25, Math.sin(clamp((a - 1.18) / .62) * Math.PI));
      const rim = Math.max(smooth(.80, .93, u), smooth(.955, .985, Math.abs(v * 2 - 1))), k = u === 1 ? .88 : .94 + .17 * Math.pow(u, 1.5) + hump * 1.3 - seam * .05 + .035 * rim; const p = on(s, t, k); return { p: [p.x, p.y, p.z], e: rim, g: clamp(seam + smooth(.3, .02, u) * .95 + (u === 1 ? .9 : 0)) };
    }), 'shell', 10 + n);
    for (const [t, l] of [[.18, .75], [.74, 1.05], [1.28, .8], [1.7, .6]]) for (const side of [-1, 1]) { if (dice() < .2 || n > 5 && l < .8) continue; const s = lerp(s0, s1, .8), at = on(s, side * t, 1.1), out = V(-.9 - dice() * .4, Math.cos(t) * 1.1, Math.sin(side * t) * 1.1); stick(ring, at, out, l * (.75 + dice() * .5) * (1 - n * .05), .11, .5, 60 + n); }
  }
  // what is under them, soft and with something that shines inside
  add(rear, sheet(44, 40, (u, v) => { const t = Math.PI + (v * 2 - 1) * 2.0, wave = .5 + .5 * Math.cos(u * 9 * TAU), k = .86 + .05 * wave, p = on(u, t, k); return { p: [p.x, p.y, p.z], g: (1 - wave) * .5 }; }), 'belly', 20);

  // the shield over its shoulders, with a boss on each side
  const shield = add(body, sheet(34, 72, (u, v) => {
    const t = (v * 2 - 1) * (1.95 - .25 * Math.pow(u - .4, 2) * 4), a = Math.abs(t), x = lerp(-1.6, 1.55, u) + .25 * Math.cos(t) * u, y = lerp(.75, .25, u), H = lerp(1.72, 1.12, Math.pow(u, 1.5)), Z = lerp(2.4, 1.7, Math.pow(u, 1.6));
    const bx = (u - .5) / .13, bt = (a - 1.02) / .2, far = Math.hypot(bx, bt), star = .5 + .5 * Math.cos(Math.atan2(bt, bx) * 8), boss = .13 * Math.exp(-far * far * 1.2) + .05 * star * Math.exp(-Math.pow(far - 1.1, 2) * 5), pit = Math.exp(-Math.pow(far - .75, 2) * 14);
    const seam = Math.exp(-Math.pow((a - .38 - .25 * (1 - u)) / .03, 2)) * smooth(.98, .7, u), rim = Math.max(smooth(.12, .03, u), smooth(.9, .97, u), smooth(.93, .97, Math.abs(v * 2 - 1))), k = 1.02 + boss + .05 * rim + .05 * Math.sin(clamp(a / 1.9) * Math.PI) - .03 * seam - (u === 0 || u === 1 ? .16 : 0);
    return { p: [x, y + H * k * Math.cos(t), Z * k * Math.sin(t)], e: Math.max(rim, Math.exp(-far * far * 4) * .8), g: clamp(seam * .7 + pit * .45 + (u === 0 || u === 1 ? .9 : 0)) };
  }), 'shield', 30);
  for (const side of [-1, 1]) for (let n = 0; n < 6; n++) { const u = .06 + n * .17, t = side * 1.72; stick(body, V(lerp(-1.6, 1.55, u), lerp(.75, .25, u) + 1.5 * Math.cos(t), lerp(2.4, 1.7, u) * 1.06 * Math.sin(t)), V(-.35 + n * .12, -.25, side), .5 + dice() * .3, .1, .3, 61); }
  for (const [x, t, l] of [[-1.2, .3, .9], [-1.2, -.3, .9], [.3, .75, .6], [.3, -.75, .6], [-1.3, .95, .8], [-1.3, -.95, .8]]) stick(body, V(x, .6 + 1.72 * Math.cos(t), 2.2 * Math.sin(t)), V(-.7, Math.cos(t), Math.sin(t)), l, .11, .5, 61);
  // its trunk, where the legs come out
  add(body, orb(2.4, .95, 1.3, (x, y, z, a) => ({ k: 1 + .05 * Math.sin(a * 14), g: .25 + .25 * Math.sin(a * 14) })), 'flesh', 21).position.set(-.2, -.15, 0);

  // ---- the head: a helmet, a face under it with ten eyes, fangs and feelers
  head.position.set(1.75, -.1, 0); head.scale.setScalar(1.3);
  add(head, orb(1.45, 1.12, 1.25, (x, y, z, a, t) => { const mid = Math.exp(-Math.pow(z / .05, 2)) * (y > 0 ? 1 : 0), side = Math.exp(-Math.pow((Math.abs(z) - .5 + x * .22) / .045, 2)) * (y > .1 ? 1 : 0), brow = smooth(.1, .0, Math.abs(y - .12 - .25 * Math.max(0, x - .3))) * smooth(-.1, .3, x); return { k: 1 - .03 * (mid + side) + .06 * brow, g: (mid + side) * .75, e: brow, f: y < .1 ? smooth(.1, -.1, y) : 0 }; }), 'helm', 40);
  add(head, orb(1.32, .82, 1.12, (x, y, z) => ({ k: 1 + .04 * Math.sin(z * 14) * Math.max(0, x), g: smooth(-.2, -.9, y) * .6 })), 'flesh', 41).position.set(.22, -.34, 0);
  for (const [az, el, r] of [[24, 6, .33], [50, 16, .29], [12, 24, .19], [36, 35, .18], [66, 0, .2], [70, 27, .15], [34, -17, .15]]) for (const side of [-1, 1]) {
    const a = az * Math.PI / 180 * side, b = el * Math.PI / 180, d = V(Math.cos(b) * Math.cos(a), Math.sin(b), Math.cos(b) * Math.sin(a)), at = V(d.x * 1.44 + .1, d.y * 1.12 - .02, d.z * 1.22), spot = new THREE.Group(); spot.position.copy(at); spot.quaternion.setFromUnitVectors(V(1, 0, 0), d); head.add(spot); eyes.push(spot);
    add(spot, orb(r * .62, r * 1.42, r * 1.42, () => ({ e: .5 })), 'socket', 42); add(spot, orb(r, r, r), 'eye', 43).position.x = r * .32; }
  const jaws = [], feelers = []; for (const side of [-1, 1]) {
    const jaw = new THREE.Group(); jaw.position.set(1.18, -.6, side * .3); head.add(jaw); jaws.push([jaw, side]); const base = add(jaw, joint(.62, .27, .23, true), 'flesh', 44); base.rotation.z = -.95; const tip = new THREE.Group(); tip.position.set(.34, -.47, 0); jaw.add(tip); const fang = add(tip, thorn(.62, .13, -.8), 'horn', 45); fang.rotation.z = -1.15; for (let k = 0; k < 3; k++) { const s = stick(jaw, V(.12 + k * .11, -.36 - k * .06, -side * .16), V(.2, -1, -side * .5), .2, .045, 0, 45); s.userData.keep = 1; }
    const feel = new THREE.Group(); feel.position.set(.75, -.75, side * .85); head.add(feel); const a = add(feel, joint(1.05, .22, .2, true), 'flesh', 46), two = new THREE.Group(); two.position.x = 1; feel.add(two); add(two, joint(1.05, .19, .15), 'leg', 46); const three = new THREE.Group(); three.position.x = 1; two.add(three); add(three, thorn(.95, .15, -.45), 'horn', 47); feel.scale.setScalar(.72); feelers.push([feel, two, three, side]);
  }
  const drool = [-.3, .28, .02].map((z, k) => { const o = new THREE.Group(); o.position.set(1.5 - k * .12, -1.02, z); head.add(o); const line = add(o, new THREE.CylinderGeometry(.02, .034, 1, 6), 'drool', 48), drop = add(o, orb(.13, .1, .1), 'drool', 48), falls = add(o, orb(.12, .085, .085), 'drool', 48); drop.rotation.z = falls.rotation.z = Math.PI / 2; return { o, line, drop, falls }; });

  // ---- eight legs. Where each foot rests, and the lengths of its bones: the front ones are sickles
  const legs = []; [[1.15, 6.0, 3.0, 1.1], [.45, 2.2, 3.9, .94], [-.45, -2.5, 3.9, .96], [-1.2, -6.0, 3.2, 1.1]].forEach(([hx, fx, fz, size], n) => { for (const side of [-1, 1]) {
    const L = [2.35 * size, 2.5 * size, 1.95 * size], parts = [], id = 80 + n * 10 + (side > 0 ? 5 : 0), g = i => { const o = new THREE.Group(); o.matrixAutoUpdate = false; rig.add(o); parts.push(o); return o; };
    const hip = add(body, orb(.5, .42, .42), 'flesh', id); hip.position.set(hx, n ? -.45 : -.8, side * 1.15);
    const a = g(), b = g(), c = g(), k = g(); add(a, joint(L[0], .36 * size, .37 * size), 'leg', id + 1); add(k, orb(.29 * size, .26 * size, .26 * size, () => ({ g: .1 })), 'flesh', id); add(b, joint(L[1], .34 * size, .27 * size), 'leg', id + 2); add(c, joint(L[2] * .62, .23 * size, .17 * size, true), 'flesh', id + 3); const claw = add(c, thorn(L[2] * (n ? .5 : .72), .17 * size, n ? -.5 : -.75), 'horn', id + 4); claw.position.x = L[2] * .56;
    for (const [to, long, r, many] of [[a, L[0], .4 * size, 4], [b, L[1], .32 * size, 5], [c, L[2] * .6, .2 * size, 3]]) for (let i = 0; i < many; i++) { const u = .25 + i / many * .7, up = i % 2 ? 1 : -1; stick(to, V(long * u, up * r * .85, (dice() - .5) * r), V(.55, up, (dice() - .5) * .8), (.24 + dice() * .22) * size, .05 * size, .2, id + 4); }
    legs.push({ n, side, L, hip: V(hx, n ? -.45 : -.8, side * 1.15), rest: V(fx, 0, side * fz), parts, foot: V(0, 0, 0), phase: ((n + (side > 0 ? 1 : 0)) % 2) * .5 });
  } });

  const X = V(0, 0, 0), Y = V(0, 0, 0), Z = V(0, 0, 0); function lay(o, a, b, aside) { X.subVectors(b, a).normalize(); Z.copy(aside).addScaledVector(X, -aside.dot(X)).normalize(); Y.crossVectors(Z, X); o.matrix.makeBasis(X, Y, Z); o.matrix.setPosition(a); }
  // from the hip to the foot: the last piece comes down nearly straight, and the knee goes up and outwards
  function reach(leg, foot, long) {
    const hip = leg.hip.clone().applyMatrix4(body.matrix), L = leg.L.map(l => l * long), away = V(foot.x - hip.x, 0, foot.z - hip.z).normalize(), own = V(0, 1, 0).applyQuaternion(body.quaternion), up = own.y < .2 ? V(0, 1, 0) : own.lerp(V(0, 1, 0), .5).normalize(), aside = V(0, 0, 0).crossVectors(away, V(0, 1, 0)).normalize();
    const heel = foot.clone().addScaledVector(up, L[2] * .93).addScaledVector(away, -L[2] * (leg.n ? .22 : -.12)), d = V(0, 0, 0).subVectors(heel, hip); let far = d.length(); const most = L[0] + L[1] - .04; if (far > most) { heel.copy(hip).addScaledVector(d, most / far); d.subVectors(heel, hip); far = most; } far = Math.max(far, Math.abs(L[0] - L[1]) + .15);
    const w = d.clone().normalize(), out = up.clone().multiplyScalar(leg.n || body.rotation.z > .2 ? 1 : .45).addScaledVector(away, .75); out.addScaledVector(w, -out.dot(w)).normalize(); const x = (L[0] * L[0] + far * far - L[1] * L[1]) / (2 * far), knee = hip.clone().addScaledVector(w, x).addScaledVector(out, Math.sqrt(Math.max(0, L[0] * L[0] - x * x)));
    const [a, b, c, k] = leg.parts; lay(a, hip, knee, aside); lay(b, knee, heel, aside); lay(c, heel, foot, aside); lay(k, knee, heel, aside); if (long !== 1) for (const o of [a, b, c]) o.matrix.scale(V(long, 1, 1));
  }

  const ground = (x, rough) => rough * (.55 * Math.sin(x * .62) + .38 * Math.sin(x * 1.37 + 1.2) + .16 * Math.sin(x * 3.1 + .4));
  // how it stands at that moment. `t`: seconds; `o`: what the page asks for. What its belly shines with comes back
  function pose(what, t, o) {
    const long = o.legs, rough = what === 'morir' ? 0 : o.rough, walks = what === 'caminar' || what === 'trepar', pace = 1.55, stride = 3.4 * Math.min(1.1, long), gone = walks ? t * pace * stride * 2 : 0, at = x => ground(x + gone, rough);
    let lift = 2.6 + 1.5 * (long - 1), lean = 0, ahead = 0, bob = Math.sin(t * 2.1) * .07, glow = .28 + .1 * Math.sin(t * 2), bite = .15 + .12 * Math.sin(t * 5.3) * Math.sin(t * 1.7), tail = Math.sin(t * 2.1 - .8) * .025, curl = 0, over = 0, raise = 0, wild = 0;
    if (walks) { const a = t * pace * TAU * 2; bob = Math.sin(a) * .1; tail = Math.sin(a - 1.2) * .035; lean = Math.sin(a * .5) * .018; }
    if (what === 'atacar') { const k = t % 1.9; const up = smooth(0, .55, k) * (1 - smooth(.86, 1.0, k)), hit = smooth(.86, 1.0, k) * (1 - smooth(1.12, 1.6, k)); lean = up * .82 - hit * .16; ahead = -up * 1.1 + hit * 2.5; lift += up * 1.0 - hit * .7; raise = up; glow = .3 + up * .9 + hit * .5; bite = .2 + up * .75 + hit * .75 * Math.abs(Math.sin(k * 26)); tail = -up * .22 + hit * .1; wild = up * .06 * Math.sin(k * 60); }
    if (what === 'morir') { const k = Math.min(t % 4.2, 3.2); over = smooth(.15, .95, k); curl = smooth(.5, 1.7, k); lift = lerp(lift, 2.75, over) + Math.sin(clamp((k - .15) / .8) * Math.PI) * 1.9; glow = .35 * (1 - smooth(.8, 2.6, k)) + .5 * Math.max(0, Math.sin(k * 30)) * (1 - smooth(.2, 1.4, k)); bite = .8 * (1 - curl * .5); bob = 0; tail = curl * .16; }
    const a = at(2.6), b = at(-3.6); body.position.set(ahead, lift + bob + (a + b) * .5 + wild, 0); body.rotation.set(over * Math.PI, 0, lean + Math.atan2(a - b, 6.2) * .85, 'ZXY'); body.updateMatrix();
    rear.rotation.z = tail; rings.forEach((r, k) => { r.position.x = -Math.sin(t * 2.1 - k * .5) * .035 * k * .4; r.rotation.z = tail * .22 * k; });
    head.rotation.z = -.05 - lean * .62 + Math.sin(t * 1.3) * .05 + raise * .1; head.rotation.y = Math.sin(t * .8) * .08 * (walks ? .5 : 1);
    for (const [jaw, side] of jaws) { jaw.rotation.y = -side * bite * .5; jaw.rotation.z = bite * .32; }
    for (const [f, two, three, side] of feelers) { const w = Math.sin(t * 4.4 + side) * .12; f.rotation.set(0, -side * (.32 + raise * .4), -.1 + w + raise * .7); two.rotation.z = -.95 - w * 1.4; three.rotation.z = -.8 + w; }
    drool.forEach((d, k) => {
      const u = (t * .42 + k * .37) % 1, wet = 1 - over, l = (.3 + .4 * smooth(.25, .72, u) * (1 - smooth(.72, .78, u)) + raise * .2) * (k ? .55 : o.wide ? 1.9 : 1.25) * o.drool * wet + .001, fall = clamp((u - .74) / .26); d.o.rotation.z = -head.rotation.z - body.rotation.z - (o.tilt ?? (what === 'trepar' ? Math.PI / 2 : 0)); d.o.visible = wet > .1 && o.drool > 0 && (k === 0 || !o.wide && (k === 1 || raise > .3));
      d.line.scale.set(o.wide || 1, l, o.wide || 1); d.line.position.y = -l / 2; d.drop.position.y = -l; d.drop.scale.setScalar((.35 + .5 * smooth(.2, .7, u)) * (o.wide ? 1.2 : 1)); d.falls.visible = fall > 0; d.falls.position.y = -.8 - fall * fall * 1.3; d.falls.scale.setScalar(o.wide ? 1.1 : .75); });
    for (const leg of legs) {
      const { n, side, rest, phase } = leg, f = leg.foot; let x = rest.x * (.55 + .45 * long), z = rest.z * (.6 + .4 * long), y;
      if (walks) { const k = (t * pace * 2 + phase) % 1, on_ = .62; if (k < on_) { x += lerp(.5, -.5, k / on_) * stride * 1.24; y = at(x); } else { const u = (k - on_) / (1 - on_); x += lerp(-.5, .5, smooth(0, 1, u)) * stride * 1.24; y = at(x) + Math.sin(u * Math.PI) * 1.05; } }
      else { y = at(x); if (what === 'quieto' && n === 0) { const tap = Math.max(0, Math.sin(t * 1.9 + side * 1.4)) ** 6; y += tap * .9; x += tap * .3; } }
      if (what === 'atacar') { const w = n === 0 ? raise : n === 1 ? raise * .45 : 0, shake = Math.sin(t * 17 + side * 2) * .12 * w; x = lerp(x, n === 0 ? 4.4 : 4.3, w) + (n < 2 ? Math.max(0, ahead) * .9 : 0); y = lerp(y, (n === 0 ? 9.6 : 5.6) + shake * 2, w); z = lerp(z, side * (n === 0 ? 2.9 : 3.6), w); }
      if (over > 0) { const c = V(rest.x * lerp(.75, .22, curl), lerp(.4, 3.1 + (n % 2) * .35, over) + (1 - curl) * over * 1.1, -side * lerp(3, .75 + .2 * n, curl)); const twitch = Math.sin(t * 23 + n * 2 + side) * .1 * over * (1 - smooth(1.6, 2.8, t % 4.2)); x = lerp(x, c.x + body.position.x, over); y = lerp(y, c.y + .4 + twitch, over); z = lerp(z, c.z, over); }
      f.set(x, y, z); reach(leg, f, long);
    }
    for (const m of thorns) { const k = m.userData.keep ? 1 : Math.max(.001, o.thorns); m.scale.set(k, .6 + .4 * k, .6 + .4 * k); } for (const e of eyes) e.scale.setScalar(o.eyes); shared.uWear.value = o.wear; shared.uBorn.value = o.born || 0; shared.uGlow.value = glow * o.glow * 1.6; shared.uTime.value = t; return { gone, at };
  }
  return { rig, meshes, pose, ground };
}
