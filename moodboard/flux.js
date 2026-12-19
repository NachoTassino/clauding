// Live FLUX tile: ferrofluid as a real particle fluid. Three pools drift around, collide, merge and tear apart,
// while a wandering magnet drags them and raises spikes. Solver: double density relaxation (Clavet et al. 2005).
(() => {
const canvas = document.querySelector('canvas.flux');
const gl = canvas.getContext('webgl2', {preserveDrawingBuffer: true, antialias: false});
if (!gl || !gl.getExtension('EXT_color_buffer_float')) return; // the canvas keeps the still render as its CSS background

// ---------- simulation (units: 1 = the particle interaction radius) ----------
const H = .16, HALF_H = 1.8 / H, PER_BLOB = 250, N = PER_BLOB * 3;
const REST = 3.9, STIFF = .014, NEAR = .03, VISC_L = .06, VISC_Q = .08;
let halfW = HALF_H * 1.28;
const x = new Float32Array(N), y = new Float32Array(N), vx = new Float32Array(N), vy = new Float32Array(N), px = new Float32Array(N), py = new Float32Array(N);
const rand = (a, b) => a + Math.random() * (b - a);

const wanderer = (ax, ay, every, spring) => ({x: ax, y: ay, vx: 0, vy: 0, tx: ax, ty: ay, next: 0, every, spring});
const anchors = [wanderer(-7, 3, 2.2, 2), wanderer(7, 3, 2.7, 2), wanderer(0, -5, 3.2, 2)];
const magnet = wanderer(0, 1, 1.5, 3);
anchors.forEach((a, k) => {
  for (let i = k * PER_BLOB; i < (k + 1) * PER_BLOB; i++) {
    const r = 3.4 * Math.sqrt((i % PER_BLOB + .5) / PER_BLOB), t = i * 2.399963; // even disc
    x[i] = a.x + r * Math.cos(t); y[i] = a.y + r * Math.sin(t);
  }
});

function wander(w, dt, time, reach) {
  if (time > w.next) { w.tx = rand(-reach, reach) * halfW; w.ty = rand(-reach, reach) * HALF_H; w.next = time + rand(.6, 1.4) * w.every; }
  w.vx += ((w.tx - w.x) * w.spring - w.vx * 1.9) * dt; w.vy += ((w.ty - w.y) * w.spring - w.vy * 1.9) * dt;
  w.x += w.vx * dt; w.y += w.vy * dt;
}

// uniform grid for neighbour search
const GW = 80, GH = 40, head = new Int32Array(GW * GH), link = new Int32Array(N);
const cell = (cx, cy) => Math.min(GH - 1, Math.max(0, cy)) * GW + Math.min(GW - 1, Math.max(0, cx));
const near = new Int32Array(96), nq = new Float32Array(96), nx = new Float32Array(96), ny = new Float32Array(96);
let count = 0;
function neighbours(i) {
  count = 0;
  const cx = Math.floor(x[i]) + GW / 2, cy = Math.floor(y[i]) + GH / 2;
  for (let oy = -1; oy <= 1; oy++) for (let ox = -1; ox <= 1; ox++)
    for (let j = head[cell(cx + ox, cy + oy)]; j >= 0; j = link[j]) {
      const dx = x[j] - x[i], dy = y[j] - y[i], d2 = dx * dx + dy * dy;
      if (j === i || d2 >= 1 || count === 96) continue;
      const d = Math.sqrt(d2) || 1e-4;
      near[count] = j; nq[count] = 1 - d; nx[count] = dx / d; ny[count] = dy / d; count++;
    }
}
function fillGrid() {
  head.fill(-1);
  for (let i = 0; i < N; i++) { const c = cell(Math.floor(x[i]) + GW / 2, Math.floor(y[i]) + GH / 2); link[i] = head[c]; head[c] = i; }
}

let time = 0;
function step() {
  const dt = 1 / 60;
  time += dt;
  anchors.forEach(a => wander(a, dt, time, .72));
  wander(magnet, dt, time, .7);

  // outside forces: each pool drifts toward its own anchor, the magnet pulls whatever is close
  for (let i = 0; i < N; i++) {
    const a = anchors[i / PER_BLOB | 0];
    let dx = a.x - x[i], dy = a.y - y[i], d = Math.hypot(dx, dy) || 1;
    let k = .0014 * Math.min(d, 6) / d;
    vx[i] += dx * k; vy[i] += dy * k;
    dx = magnet.x - x[i]; dy = magnet.y - y[i]; d = Math.hypot(dx, dy) || 1;
    k = (.0026 * Math.exp(-d * d / 22) - (d < 2 ? .007 * (2 - d) : 0)) / d; // the ball itself stays clear
    vx[i] += dx * k; vy[i] += dy * k;
    const lx = halfW - 1.6, ly = HALF_H - 1.6;
    if (Math.abs(x[i]) > lx) vx[i] -= (x[i] - Math.sign(x[i]) * lx) * .004;
    if (Math.abs(y[i]) > ly) vy[i] -= (y[i] - Math.sign(y[i]) * ly) * .004;
  }

  // viscosity: damp approaching neighbours
  fillGrid();
  for (let i = 0; i < N; i++) {
    neighbours(i);
    for (let n = 0; n < count; n++) {
      const j = near[n]; if (j < i) continue;
      const u = (vx[i] - vx[j]) * nx[n] + (vy[i] - vy[j]) * ny[n]; if (u <= 0) continue;
      const imp = .5 * nq[n] * (VISC_L * u + VISC_Q * u * u);
      vx[i] -= imp * nx[n]; vy[i] -= imp * ny[n]; vx[j] += imp * nx[n]; vy[j] += imp * ny[n];
    }
  }

  for (let i = 0; i < N; i++) {
    const s = Math.hypot(vx[i], vy[i]);
    if (s > .4) { vx[i] *= .4 / s; vy[i] *= .4 / s; }
    px[i] = x[i]; py[i] = y[i]; x[i] += vx[i] *= .992; y[i] += vy[i] *= .992;
  }

  // pressure relaxation: what makes it behave like a liquid with surface tension
  fillGrid();
  for (let i = 0; i < N; i++) {
    neighbours(i);
    let rho = 0, rhoNear = 0;
    for (let n = 0; n < count; n++) { const q2 = nq[n] * nq[n]; rho += q2; rhoNear += q2 * nq[n]; }
    const p = STIFF * (rho - REST), pn = NEAR * rhoNear;
    for (let n = 0; n < count; n++) {
      const j = near[n], m = .5 * (p * nq[n] + pn * nq[n] * nq[n]);
      x[j] += m * nx[n]; y[j] += m * ny[n]; x[i] -= m * nx[n]; y[i] -= m * ny[n];
    }
  }
  const wx = halfW - .5, wy = HALF_H - .5;
  for (let i = 0; i < N; i++) { // hard walls, so no droplet can leave the tile
    x[i] = Math.max(-wx, Math.min(wx, x[i])); y[i] = Math.max(-wy, Math.min(wy, y[i]));
    vx[i] = x[i] - px[i]; vy[i] = y[i] - py[i];
  }
}

// ---------- rendering: splat particles into a thickness field, then shade it as a glossy 3D surface ----------
const SPLAT_VS = `#version 300 es
in vec2 p; uniform vec2 half_; uniform float size;
void main(){ gl_Position=vec4(p/half_,0.,1.); gl_PointSize=size; }`;
const SPLAT_FS = `#version 300 es
precision mediump float; out vec4 o;
void main(){ vec2 d=gl_PointCoord*2.-1.; float w=max(0.,1.-dot(d,d)); o=vec4(w*w*w,0.,0.,1.); }`;
const VS = `#version 300 es
in vec2 p; void main(){ gl_Position=vec4(p,0.,1.); }`;
const FS = `#version 300 es
precision highp float;
uniform sampler2D F; uniform vec2 R; uniform vec3 M; uniform float T;
out vec4 o;
#define PINK vec3(.918,.008,.494)
#define VIOL vec3(.322,0.,1.)
#define ACID vec3(.753,.988,.016)
#define ISO 1.25
const float HY=1.8;
vec2 halfSize(){ return vec2(HY*R.x/R.y, HY); }
float raw(vec2 p){ return texture(F, p/halfSize()*.5+.5).r; }
float spikeStrength(vec2 p){ return smoothstep(2.1,.55,length(p-M.xy)); }
// liquid amount at p, with needles stretched along the field lines toward the magnet
float field(vec2 p){
  float f=raw(p), s=spikeStrength(p);
  if(s<=0.) return f;
  vec2 to=M.xy-p; float d=length(to), ang=atan(to.y,to.x);
  float tooth=pow(1.-abs(fract(ang*4.138+sin(d*3.-T*2.)*.1)-.5)*2.,2.2);   // 26 teeth around the magnet
  return max(f, raw(p-to/max(d,1e-3)*s*.42*tooth)*.97);
}
float height(vec2 p){
  float f=field(p); if(f<=ISO) return 0.;
  float h=.46*sqrt(1.-exp(-(f-ISO)*.34));                                     // rounded meniscus
  float s=spikeStrength(p); s*=s;
  vec2 to=p-M.xy; float d=length(to), a=atan(to.y,to.x)*5.093;                     // 32 columns
  float col=floor(a), u=fract(a)-.5, v=fract(d/.3+.5*mod(col,2.)+.13*col);
  float width=.5*smoothstep(0.,.85,v);                                            // v=0 is the tip, nearest the magnet
  float thorn=pow(max(0.,1.-abs(u)/max(width,1e-3)),1.4)*(1.-smoothstep(.55,1.,v));
  return h+thorn*s*.15*smoothstep(ISO+.2,ISO+2.2,f);
}
float soft(vec3 d, vec3 to, float a, float b){ return smoothstep(a,b,dot(d,normalize(to))); }
vec3 env(vec3 d){
  vec3 c=mix(vec3(.008,0.,.035),vec3(.07,0.,.24),smoothstep(-.6,.9,d.y));
  c+=PINK*2.2*soft(d,vec3(-1.,.35,.25),.55,.93);
  c+=VIOL*2.2*soft(d,vec3(1.,-.05,.3),.55,.95);
  c+=ACID*1.5*soft(d,vec3(.45,-.85,.12),.7,.96);
  c+=vec3(2.6)*soft(d,vec3(-.28,.62,.72),.955,.985);
  c+=vec3(.7)*soft(d,vec3(.55,.5,.66),.975,.995);
  c+=VIOL*.3*soft(d,vec3(-.35,.5,.8),.86,1.);                // faint sheen across the flats
  return c;
}
void main(){
  vec2 p=(gl_FragCoord.xy/R*2.-1.)*halfSize();
  // backdrop: violet glow and field lines radiating from the magnet
  vec3 col=mix(vec3(.027,.016,.06),vec3(.2,0.,.62),smoothstep(2.7,0.,length(p)));
  float r=length(p-M.xy), ring=smoothstep(.05,.02,abs(fract(r*3.4-T*.45)-.5));
  col=mix(col,PINK,ring*.55*smoothstep(3.,.3,r));
  col*=1.-.55*smoothstep(.2,3.,raw(p-vec2(.1,-.14)))*1.;                       // soft cast shadow
  float e=1.6*2.*HY/R.y, f=field(p);
  float cover=smoothstep(ISO-.12,ISO+.12,f);
  if(cover>0.){
    float h=height(p);
    vec3 n=normalize(vec3(height(p-vec2(e,0.))-height(p+vec2(e,0.)), height(p-vec2(0.,e))-height(p+vec2(0.,e)), 2.*e));
    vec3 refl=reflect(vec3(0.,0.,-1.),n);
    float fr=pow(1.-n.z,2.);
    vec3 liquid=env(refl)*(.75+.7*fr)+vec3(.006,.003,.016)+PINK*.12*smoothstep(.3,0.,h);
    col=mix(col,liquid,cover);
  }
  // the magnet: a small polished ball with an acid band
  vec2 q=(p-M.xy)/.17; float q2=dot(q,q);
  if(q2<1.){ vec3 n=vec3(q,sqrt(1.-q2)); vec3 c=env(reflect(vec3(0.,0.,-1.),n))+pow(1.-n.z,3.)*ACID;
    c=mix(c,ACID*1.2,smoothstep(.2,.12,abs(n.y))); col=mix(col,c,smoothstep(1.,.86,q2)); }
  o=vec4(col,1.);
}`;

const program = (vs, fs) => {
  const pr = gl.createProgram();
  for (const [type, src] of [[gl.VERTEX_SHADER, vs], [gl.FRAGMENT_SHADER, fs]]) {
    const s = gl.createShader(type); gl.shaderSource(s, src); gl.compileShader(s);
    if (!gl.getShaderParameter(s, gl.COMPILE_STATUS)) console.error('flux', gl.getShaderInfoLog(s));
    gl.attachShader(pr, s);
  }
  gl.bindAttribLocation(pr, 0, 'p'); gl.linkProgram(pr);
  return pr;
};
const splat = program(SPLAT_VS, SPLAT_FS), shade = program(VS, FS);
const points = new Float32Array(N * 2), pointBuf = gl.createBuffer(), quadBuf = gl.createBuffer();
gl.bindBuffer(gl.ARRAY_BUFFER, quadBuf); gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1, -1, 3, -1, -1, 3]), gl.STATIC_DRAW);
gl.enableVertexAttribArray(0);
const tex = gl.createTexture(), fbo = gl.createFramebuffer();
gl.bindTexture(gl.TEXTURE_2D, tex);
for (const [k, v] of [[gl.TEXTURE_MIN_FILTER, gl.LINEAR], [gl.TEXTURE_MAG_FILTER, gl.LINEAR], [gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE], [gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE]]) gl.texParameteri(gl.TEXTURE_2D, k, v);
const loc = (pr, n) => gl.getUniformLocation(pr, n);
let fw = 0, fh = 0;

function draw() {
  const k = Math.min(devicePixelRatio, 2), w = Math.round(canvas.clientWidth * k), h = Math.round(canvas.clientHeight * k);
  if (!w || !h) return;
  if (canvas.width !== w || canvas.height !== h) {
    canvas.width = w; canvas.height = h; fw = Math.ceil(w / 2); fh = Math.ceil(h / 2);
    gl.bindTexture(gl.TEXTURE_2D, tex); gl.texImage2D(gl.TEXTURE_2D, 0, gl.R16F, fw, fh, 0, gl.RED, gl.HALF_FLOAT, null);
    gl.bindFramebuffer(gl.FRAMEBUFFER, fbo); gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, tex, 0);
  }
  halfW = HALF_H * w / h;
  for (let i = 0; i < N; i++) { points[2 * i] = x[i] * H; points[2 * i + 1] = y[i] * H; }

  gl.bindFramebuffer(gl.FRAMEBUFFER, fbo); gl.viewport(0, 0, fw, fh); gl.clearColor(0, 0, 0, 0); gl.clear(gl.COLOR_BUFFER_BIT);
  gl.enable(gl.BLEND); gl.blendFunc(gl.ONE, gl.ONE);
  gl.useProgram(splat);
  gl.uniform2f(loc(splat, 'half_'), 1.8 * w / h, 1.8); gl.uniform1f(loc(splat, 'size'), 2 * H * 1.15 * fh / 3.6);
  gl.bindBuffer(gl.ARRAY_BUFFER, pointBuf); gl.bufferData(gl.ARRAY_BUFFER, points, gl.DYNAMIC_DRAW); gl.vertexAttribPointer(0, 2, gl.FLOAT, false, 0, 0);
  gl.drawArrays(gl.POINTS, 0, N);

  gl.bindFramebuffer(gl.FRAMEBUFFER, null); gl.viewport(0, 0, w, h); gl.disable(gl.BLEND);
  gl.useProgram(shade); gl.bindTexture(gl.TEXTURE_2D, tex);
  gl.uniform2f(loc(shade, 'R'), w, h); gl.uniform3f(loc(shade, 'M'), magnet.x * H, magnet.y * H, 0); gl.uniform1f(loc(shade, 'T'), time);
  gl.bindBuffer(gl.ARRAY_BUFFER, quadBuf); gl.vertexAttribPointer(0, 2, gl.FLOAT, false, 0, 0);
  gl.drawArrays(gl.TRIANGLES, 0, 3);
}

const run = seconds => { for (let i = 0; i < seconds * 60; i++) step(); draw(); };
canvas.advance = run; // lets a test jump ahead in time
halfW = HALF_H * ((canvas.clientWidth / canvas.clientHeight) || 1.28);
run(2);
if (matchMedia('(prefers-reduced-motion: reduce)').matches) return;
let seen = false, last, owed = 0;
new IntersectionObserver(e => seen = e[0].isIntersecting).observe(canvas);
requestAnimationFrame(function loop(ms) {
  if (seen && last) { // fixed 60 Hz physics whatever the display refresh
    owed = Math.min(owed + (ms - last) * .06, 3);
    if (owed >= 1) { for (; owed >= 1; owed--) step(); draw(); }
  }
  last = ms; requestAnimationFrame(loop);
});
})();
