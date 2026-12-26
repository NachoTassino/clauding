// What every creature of the workshop is made with: paint, shapes and how each one is born different. x: forward, y: up, z: towards us
const V = (x, y, z) => new THREE.Vector3(x, y, z), lerp = (a, b, t) => a + (b - a) * t, clamp = (v, a = 0, b = 1) => Math.min(b, Math.max(a, v)), smooth = (a, b, v) => { v = clamp((v - a) / (b - a)); return v * v * (3 - 2 * v); }, TAU = Math.PI * 2;
function chance(seed) { return () => { seed = seed * 1664525 + 1013904223 >>> 0; return seed / 4294967296; }; }

// ---- what they are made of: one shader for all, that gives each its stains, its cracks and its light. `grain`: how fine along each axis, for streaks; `lit`: how much its bare flesh shines; `fine`: how much of its rims is lost when seen small; the attribute aOwn: where the stains of a part begin, for parts of the same shape
const NOISE = `
float hash(vec3 p){ p=fract(p*.3183099+vec3(.1,.17,.13)); p*=17.; return fract(p.x*p.y*p.z*(p.x+p.y+p.z)); }
float noise(vec3 x){ vec3 i=floor(x), f=fract(x); f=f*f*(3.-2.*f); return mix(mix(mix(hash(i),hash(i+vec3(1,0,0)),f.x),mix(hash(i+vec3(0,1,0)),hash(i+vec3(1,1,0)),f.x),f.y),mix(mix(hash(i+vec3(0,0,1)),hash(i+vec3(1,0,1)),f.x),mix(hash(i+vec3(0,1,1)),hash(i+vec3(1,1,1)),f.x),f.y),f.z); }
float fbm(vec3 p){ return noise(p)*.52+noise(p*2.03+3.1)*.29+noise(p*4.1+7.7)*.19; }`;
const shared = { uWear: { value: 1 }, uGlow: { value: .35 }, uTime: { value: 0 }, uCalm: { value: 1 }, uBorn: { value: 0 }, uSmall: { value: 0 }, uDead: { value: 0 }, uTint: { value: new THREE.Color(.72, 1, .22) } };      // uCalm: how much of the grain is left; for so few cells as in the game, less. uBorn: where its stains fall, in each others; uSmall: seen as small as in the game, where only what is large is seen; uDead: how far its colours are gone; uTint: of what the veins shine
const hex = c => new THREE.Color(c);
function paint(o) {
  return new THREE.ShaderMaterial({
    side: THREE.DoubleSide,
    uniforms: { ...shared, uBase: { value: hex(o.base) }, uDark: { value: hex(o.dark) }, uRust: { value: hex(o.rust || o.dark) }, uMoss: { value: hex(o.moss || o.base) }, uRim: { value: hex(o.rim || o.base) }, uFlesh: { value: hex(o.flesh || o.base) }, uFine: { value: o.fine || 0 }, uLit: { value: o.lit || 0 }, uSpec: { value: o.spec ?? .35 }, uBump: { value: o.bump ?? .5 }, uVein: { value: o.vein || 0 }, uShine: { value: o.shine || 0 }, uSeed: { value: o.seed || 0 }, uScale: { value: o.scale || 1 }, uGrain: { value: V(...(o.grain || [1, 1, 1])) } },
    vertexShader: `attribute float aEdge, aGroove, aFlesh; attribute vec3 aOwn, aHard; attribute float aCut; varying vec3 vD; varying float vC; varying vec3 vP, vN, vV; varying float vE, vG, vF, vZ; uniform float uSeed; uniform vec3 uGrain;
      void main(){ vP=(position+aOwn)*uGrain+uSeed*7.; vN=normalMatrix*normal; vec4 m=modelViewMatrix*vec4(position,1.); vV=-m.xyz; vD=aHard; vC=aCut; vE=aEdge; vG=aGroove; vF=aFlesh; vZ=(modelMatrix*vec4(position,1.)).z; gl_Position=projectionMatrix*m; }`,
    fragmentShader: NOISE + `varying vec3 vP, vN, vV; varying float vE, vG, vF, vZ, vC; varying vec3 vD; uniform vec3 uBase,uDark,uRust,uMoss,uRim,uFlesh; uniform float uWear,uGlow,uTime,uSpec,uBump,uVein,uShine,uScale; uniform mat3 normalMatrix; uniform float uCalm, uBorn, uSmall, uFine, uLit, uDead; uniform vec3 uTint;
#define uTurn normalMatrix
      void main(){
        vec3 q=vP*uScale; float big=fbm(q*.55), mid=fbm(q*1.35+11.), fine=mix(.5,fbm(q*3.1+5.),uCalm);
        vec3 c=mix(uDark,uBase,smoothstep(.22,.62,big*.6+fine*.45)); vec3 at=vec3(uBorn*3.7,uBorn*1.9,uBorn*5.3); float wide=(uWear-1.)*.13+uSmall*.05, rust=fbm(q*mix(1.35,.7,uSmall)+11.+at), moss=fbm(q*mix(1.8,.85,uSmall)+31.+at*1.7), much=min(1.,uWear*1.3); c=mix(c,uRust*(1.-.12*uSmall),smoothstep(.5-wide,.62-wide,rust)*.9*much); c=mix(c,uMoss*(1.-.22*uSmall),smoothstep(.54-wide,.65-wide,moss*.8+fine*.2)*.85*much); c=mix(c,uFlesh*(.65+.7*fine),vF);
        c=mix(c,uRim*(.75+.5*fine),smoothstep(.3,.9,vE)*.9*(1.-uFine*uSmall)); c*=1.-.86*vG;
        if(vC>.5) c=mix(c,uRim*(.85+.3*fine),(1.-smoothstep(.006,.034,min(vD.x,min(vD.y,vD.z))))*.62*(1.-uSmall));      // the edges between flat faces, worn to the metal
        #define RELIEF(p) (noise((p)*2.6+9.)*.55+noise((p)*6.3+2.)*.22)
        float h=RELIEF(q); vec2 k_=vec2(.05,0.); vec3 slope=vec3(RELIEF(q+k_.xyy)-h,RELIEF(q+k_.yxy)-h,RELIEF(q+k_.yyx)-h)/.05, n=normalize(normalize(gl_FrontFacing?vN:-vN)-uTurn*slope*.42*uBump*uCalm);
        vec3 v=normalize(vV), l=normalize(vec3(-.35,.85,.55)); float d=dot(n,l), key=smoothstep(-.25,.95,d); vec3 light=vec3(.16,.19,.25)+vec3(.92,.86,.78)*key*key+vec3(.16,.10,.20)*max(0.,dot(n,vec3(.6,-.5,.3)));
        c*=light; float s=pow(max(0.,dot(n,normalize(l+v))),uShine>0.?90.:22.)*uSpec*(.3+.9*fine); c+=s*vec3(.80,.88,.84); c+=pow(1.-max(0.,dot(n,v)),3.)*vec3(.13,.19,.21)*(.4+.6*max(0.,n.y));
        c*=mix(.5,1.,smoothstep(-3.6,-.2,vZ));
        if(uVein>0.){ float k=abs(fbm(vP*1.15+3.)-.47), w=smoothstep(.030+.07*uSmall,.004+.03*uSmall,k); c=mix(c,uTint*1.25,w*uGlow*uVein); c+=uTint*.5*smoothstep(.13,.0,k)*uGlow*.55*uVein; }
        c+=uFlesh*vF*uLit*uGlow; c=mix(c,dot(c,vec3(.35,.45,.2))*vec3(1.12,.90,.80),uDead);
        gl_FragColor=vec4(c,1.); }`
  });
}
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

// a body of flat faces: rings of points, one after another, each joined to the next and the ends closed. Where two faces meet at more than an angle the edge stays sharp and is worn; `soft`: the cosine under which it does
function faceted(rings, soft = .86) {
  const N = rings[0].length, faces = [], mean = r => r.reduce((a, p) => [a[0] + p[0] / N, a[1] + p[1] / N, a[2] + p[2] / N], [0, 0, 0]); for (let k = 0; k + 1 < rings.length; k++) for (let i = 0; i < N; i++) { const j = (i + 1) % N, a = rings[k][i], b = rings[k][j], c = rings[k + 1][j], d = rings[k + 1][i]; faces.push([a, b, c, d]); }
  for (const [r, turn] of [[rings[0], 1], [rings[rings.length - 1], 0]]) { const m = mean(r); for (let i = 0; i < N; i++) { const j = (i + 1) % N; faces.push(turn ? [m, r[j], r[i]] : [m, r[i], r[j]]); } }
  const v = p => new THREE.Vector3(...p), key = p => p.map(x => Math.round(x * 2000)).join(), tris = []; faces.forEach((f, q) => { for (let i = 1; i + 1 < f.length; i++) { const p = [f[0], f[i], f[i + 1]], n = v(p[1]).sub(v(p[0])).cross(v(p[2]).sub(v(p[0]))), area = n.length(); if (area > 1e-7) tris.push({ p, q, n: n.normalize(), area, k: p.map(key) }); } });
  const middle = v([0, 1, 2].map(i => rings.reduce((a, r) => a + mean(r)[i], 0) / rings.length)); if (tris.reduce((a, t) => a + t.area * t.n.dot(v(t.p[0]).add(v(t.p[1])).add(v(t.p[2])).divideScalar(3).sub(middle)), 0) < 0) for (const t of tris) { t.n.negate(); t.p.reverse(); t.k.reverse(); }
  const at = new Map(), edges = new Map(), edge = (a, b) => a < b ? a + '|' + b : b + '|' + a; for (const t of tris) for (let i = 0; i < 3; i++) { (at.get(t.k[i]) || at.set(t.k[i], []).get(t.k[i])).push(t); const e = edge(t.k[i], t.k[(i + 1) % 3]); (edges.get(e) || edges.set(e, []).get(e)).push(t); }
  const pos = [], nor = [], hard = []; for (const t of tris) {
    const far = [0, 1, 2].map(i => { const a = i, b = (i + 1) % 3, l = v(t.p[a]).distanceTo(v(t.p[b])), sharp = (edges.get(edge(t.k[a], t.k[b])) || []).some(o => o !== t && o.q !== t.q && o.n.dot(t.n) < soft); return sharp ? t.area / Math.max(l, 1e-5) : null; });
    for (let i = 0; i < 3; i++) { const n = new THREE.Vector3(); for (const o of at.get(t.k[i])) if (o.n.dot(t.n) >= soft) n.addScaledVector(o.n, o.area); n.normalize(); pos.push(...t.p[i]); nor.push(n.x, n.y, n.z); hard.push(...[0, 1, 2].map(e => far[e] === null ? 9 : (e + 2) % 3 === i ? far[e] : 0)); }
  }
  const o = new THREE.BufferGeometry(), n = pos.length / 3; o.setAttribute('position', new THREE.Float32BufferAttribute(pos, 3)); o.setAttribute('normal', new THREE.Float32BufferAttribute(nor, 3)); o.setAttribute('aHard', new THREE.Float32BufferAttribute(hard, 3)); o.setAttribute('aCut', new THREE.Float32BufferAttribute(new Float32Array(n).fill(1), 1)); for (const a of ['aEdge', 'aGroove', 'aFlesh']) o.setAttribute(a, new THREE.Float32BufferAttribute(new Float32Array(n), 1)); return o;
}
// a strand: a band about a line that changes from one moment to the next; `P`, its points, are set and then it is laid. `wide` and `thick`: half of it at each height; `turns`: how much it is twisted; `warm`: how much of its other colour; `edged`: lighter along its edges
function hanging(put, off, n, sides, wide, thick, turns, warm, edged) {
  const geo = sheet(n, sides, (u, v) => ({ p: [0, 0, 0], f: warm ? warm(u) : 0, e: edged ? Math.pow(Math.abs(Math.cos(v * TAU)), 4) * .8 : 0 })), mesh = put(geo), P = Array.from({ length: n + 1 }, () => V(0, 0, 0)), at = geo.attributes.position, T = V(0, 0, 0), A = V(0, 0, 0), B = V(0, 0, 0);
  return { mesh, P, n, lay(fat = 1) {
    for (let i = 0; i <= n; i++) {
      const s = i / n; T.subVectors(P[Math.min(n, i + 1)], P[Math.max(0, i - 1)]).normalize(); A.set(.2, .1, 1).addScaledVector(T, -(.2 * T.x + .1 * T.y + T.z)).normalize(); B.crossVectors(T, A); const w = off + s * turns, c = Math.cos(w), q = Math.sin(w), a = wide(s), b = thick(s) * fat;
      for (let j = 0; j <= sides; j++) { const v = j / sides * TAU, x = Math.cos(v) * a(v) * fat, y = Math.sin(v) * b, X = x * c - y * q, Y = x * q + y * c; at.setXYZ(i * (sides + 1) + j, P[i].x + A.x * X + B.x * Y, P[i].y + A.y * X + B.y * Y, P[i].z + A.z * X + B.z * Y); }
    } at.needsUpdate = true; geo.computeVertexNormals();
  } };
}
// How each one is born: from where to where every setting goes. `variants`: so many, that share out each range among them in an order of its own, so that no two are alike and the ends are all there
const born = (BORN, dice) => { const o = {}; for (const k in BORN) o[k] = lerp(...BORN[k], dice()); o.born = Math.floor(dice() * 99); return o; };
function variants(BORN, n) { const dice = chance(20), all = Array.from({ length: n }, () => ({})); for (const k in BORN) { const order = all.map((_, i) => i); for (let i = n - 1; i > 0; i--) { const j = Math.floor(dice() * (i + 1)); [order[i], order[j]] = [order[j], order[i]]; } order.forEach((at, i) => all[at][k] = lerp(...BORN[k], i / (n - 1))); } all.forEach((o, i) => o.born = i * 7 % 13); return all; }
const PC = v => Math.round(v * 100) + ' %', CELLS = v => v.toLocaleString('es-AR', { maximumFractionDigits: 1 }) + ' celdas de largo', TALL = v => v.toLocaleString('es-AR', { maximumFractionDigits: 1 }) + ' celdas de alto';
