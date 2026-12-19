// Live FLUX tile: a wandering magnet and three ferrofluid blobs that spike toward it, merge and split.
// The motion is simulated here in JS; the shader raymarches whatever positions it is given.
(() => {
const canvas = document.querySelector('canvas.flux');
const gl = canvas.getContext('webgl', {preserveDrawingBuffer: true});
if (!gl) return; // the canvas keeps the still render as its CSS background

const FS = `
precision highp float;
uniform vec2 R; uniform float T; uniform vec3 M; uniform vec4 B[3]; uniform float S[3];
#define PINK vec3(.918,.008,.494)
#define VIOL vec3(.322,0.,1.)
#define ACID vec3(.753,.988,.016)
float smin(float a,float b,float k){float h=clamp(.5+.5*(b-a)/k,0.,1.);return mix(b,a,h)-k*h*(1.-h);}
// distance to the nearest point of a hexagonal lattice
float hex(vec2 q){ vec2 s=vec2(1.,1.732); vec2 a=mod(q,s)-s*.5, b=mod(q-s*.5,s)-s*.5; return min(length(a),length(b)); }
float blob(vec3 p, vec4 b, float pull){
  vec3 d=p-b.xyz; float l=length(d), reach=.5*pull;
  if(l>b.w+reach+.55) return l-b.w-reach-.16;            // far away: cheap bounding sphere
  vec3 n=d/l, m=normalize(M-b.xyz), u=normalize(cross(m,vec3(.0,.0,1.))), v=cross(u,m);
  float c=dot(n,m), ang=acos(clamp(c,-1.,1.));
  vec2 q=vec2(dot(n,u),dot(n,v)); q*=ang/max(length(q),1e-4);   // unroll the sphere around the magnet axis
  float spike=pow(max(0.,1.-hex(q/.36)/.56),2.2);
  float h=reach*spike*smoothstep(1.7,.2,ang);
  float wobble=.025*sin(5.*n.x+T*2.1)*sin(5.*n.y-T*1.7)*sin(4.*n.z+T);
  float bulge=.16*pull*smoothstep(.2,1.,c);              // the whole drop leans toward the magnet
  return l-b.w-h-wobble-bulge;
}
vec2 map(vec3 p){
  float d=smin(smin(blob(p,B[0],S[0]),blob(p,B[1],S[1]),.34),blob(p,B[2],S[2]),.34);
  float ball=length(p-M)-.2;
  d*=.42;                                               // spikes are steep: take short steps
  return ball<d ? vec2(ball,2.) : vec2(d,1.);
}
vec3 nrm(vec3 p){vec2 e=vec2(.004,-.004);
  return normalize(e.xyy*map(p+e.xyy).x+e.yyx*map(p+e.yyx).x+e.yxy*map(p+e.yxy).x+e.xxx*map(p+e.xxx).x);}
float soft(vec3 d, vec3 to, float a, float b){ return smoothstep(a,b,dot(d,normalize(to))); }
vec3 env(vec3 d){
  vec3 c=mix(vec3(.01,0.,.05),VIOL*.35,smoothstep(-.6,.9,d.y));
  c+=PINK*2.6*soft(d,vec3(-1.,.45,.5),.72,.9);
  c+=VIOL*2.4*soft(d,vec3(1.,0.,.35),.6,.92);
  c+=ACID*1.8*soft(d,vec3(.7,.4,-.6),.82,.94);
  c+=vec3(2.4)*soft(d,vec3(-.1,1.,.3),.9,.97);
  c+=vec3(1.1)*soft(d,vec3(.35,.3,1.),.965,.99);
  return c;
}
vec3 bg(vec2 u){
  vec2 m=M.xy*(1.55/(6.-M.z));                            // magnet position on screen
  vec3 c=mix(vec3(.027,.016,.06),vec3(.2,.0,.62),smoothstep(1.05,0.,length(u)));
  float r=length(u-m), ring=smoothstep(.045,.02,abs(fract(r*9.-T*.45)-.5));
  return mix(c,PINK,ring*.55*smoothstep(1.2,.1,r));       // field lines radiate from the magnet
}
void main(){
  vec2 u=(gl_FragCoord.xy-.5*R)/min(R.x,R.y);
  vec3 ro=vec3(0,0,6.), rd=normalize(vec3(u,-1.55)), col=bg(u);
  float t=3.8, m=0.;
  for(int i=0;i<140;i++){ vec2 h=map(ro+rd*t); if(h.x<.0015){m=h.y;break;} t+=h.x; if(t>8.6)break; }
  if(m>0.){
    vec3 p=ro+rd*t, n=nrm(p), r=reflect(rd,n);
    float fr=pow(1.-max(dot(n,-rd),0.),3.), occ=clamp(map(p+n*.14).x/.045,.25,1.);
    if(m<1.5) col=env(r)*(.55+.6*fr)*occ+vec3(.008,.004,.02);
    else { col=env(r)*.9+fr*ACID; col=mix(col,ACID*1.2,smoothstep(.035,.02,abs(p.y-M.y))); }
  }
  gl_FragColor=vec4(col,1.);
}`;

const prog = gl.createProgram();
for (const [type, src] of [[gl.VERTEX_SHADER, 'attribute vec2 p;void main(){gl_Position=vec4(p,0.,1.);}'], [gl.FRAGMENT_SHADER, FS]]) {
  const s = gl.createShader(type); gl.shaderSource(s, src); gl.compileShader(s);
  if (!gl.getShaderParameter(s, gl.COMPILE_STATUS)) { console.error('flux', gl.getShaderInfoLog(s)); return; }
  gl.attachShader(prog, s);
}
gl.linkProgram(prog); gl.useProgram(prog);
gl.bindBuffer(gl.ARRAY_BUFFER, gl.createBuffer());
gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1, -1, 3, -1, -1, 3]), gl.STATIC_DRAW);
gl.enableVertexAttribArray(0); gl.vertexAttribPointer(0, 2, gl.FLOAT, false, 0, 0);
const at = n => gl.getUniformLocation(prog, n), uR = at('R'), uT = at('T'), uM = at('M'), uB = at('B'), uS = at('S');

const rand = (a, b) => a + Math.random() * (b - a);
let halfW = 2.1; const halfH = 1.85;                      // visible half-size of the z=0 plane
const body = (x, y, r) => ({x, y, z: 0, vx: rand(-.5, .5), vy: rand(-.5, .5), r, phase: rand(0, 6)});
const blobs = [body(-1.2, .5, .64), body(1.2, .4, .55), body(0, -.9, .48)];
const magnet = {...body(0, .3, .2), z: .45, tx: 1, ty: 0, next: 0};
const pairs = [[0, 1], [0, 2], [1, 2]].map(([a, b]) => ({a: blobs[a], b: blobs[b], stuck: 0, cool: 0}));
let time = 0;

function step(dt) {
  time += dt;
  // magnet: chase a new random point every second or two
  const m = magnet;
  if (time > m.next) { m.tx = rand(-.75, .75) * halfW; m.ty = rand(-.75, .75) * halfH; m.next = time + rand(.8, 2.2); }
  m.vx += ((m.tx - m.x) * 2.6 - m.vx * 1.8) * dt; m.vy += ((m.ty - m.y) * 2.6 - m.vy * 1.8) * dt;
  for (const b of blobs) {
    const dx = m.x - b.x, dy = m.y - b.y, d = Math.hypot(dx, dy) || .01;
    const pull = d > b.r + .65 ? 1.5 : -3.5 * (1 - d / (b.r + .65)) * 2; // follow, but never swallow the magnet
    b.vx += (dx / d * pull + Math.sin(time * .9 + b.phase) * .5) * dt;
    b.vy += (dy / d * pull + Math.cos(time * 1.1 + b.phase * 2) * .5) * dt;
    b.z = .3 * Math.sin(time * .6 + b.phase);
  }
  for (const p of pairs) {
    const {a, b} = p, dx = b.x - a.x, dy = b.y - a.y, d = Math.hypot(dx, dy) || .01, ux = dx / d, uy = dy / d, touch = a.r + b.r;
    let f = 0;                                             // positive pulls the pair together
    p.cool -= dt;
    if (p.stuck > 0) {
      p.stuck -= dt; f = (d - touch * .4) * 7;
      if (p.stuck <= 0) { p.cool = 1.6; a.vx -= ux * 1.9; a.vy -= uy * 1.9; b.vx += ux * 1.9; b.vy += uy * 1.9; } // burst apart
    } else if (d < touch * .98) {
      if (p.cool <= 0) p.stuck = rand(.7, 1.6); else f = (d - touch) * 5;
    }
    a.vx += ux * f * dt; a.vy += uy * f * dt; b.vx -= ux * f * dt; b.vy -= uy * f * dt;
  }
  for (const b of [...blobs, m]) {
    const edge = b === m ? .3 : b.r + .45, lx = Math.max(.1, halfW - edge), ly = Math.max(.1, halfH - edge);
    if (Math.abs(b.x) > lx) b.vx -= (b.x - Math.sign(b.x) * lx) * 22 * dt;
    if (Math.abs(b.y) > ly) b.vy -= (b.y - Math.sign(b.y) * ly) * 22 * dt;
    const drag = b === m ? 1 : Math.exp(-.8 * dt);
    b.vx *= drag; b.vy *= drag; b.x += b.vx * dt; b.y += b.vy * dt;
  }
}

function draw() {
  const k = Math.min(devicePixelRatio, 1.5) * .85, w = Math.round(canvas.clientWidth * k), h = Math.round(canvas.clientHeight * k);
  if (canvas.width !== w || canvas.height !== h) { canvas.width = w; canvas.height = h; gl.viewport(0, 0, w, h); }
  halfW = halfH * Math.max(1, w / h);
  gl.uniform2f(uR, w, h); gl.uniform1f(uT, time); gl.uniform3f(uM, magnet.x, magnet.y, magnet.z);
  gl.uniform4fv(uB, blobs.flatMap(b => [b.x, b.y, b.z, b.r]));
  gl.uniform1fv(uS, blobs.map(b => Math.max(0, Math.min(1, (2.9 - Math.hypot(magnet.x - b.x, magnet.y - b.y)) / 1.7))));
  gl.drawArrays(gl.TRIANGLES, 0, 3);
}

const run = seconds => { for (let i = 0; i < seconds * 60; i++) step(1 / 60); draw(); };
canvas.advance = run; // lets a test jump ahead in time
run(2);
if (matchMedia('(prefers-reduced-motion: reduce)').matches) return;
let seen = false, last;
new IntersectionObserver(e => seen = e[0].isIntersecting).observe(canvas);
requestAnimationFrame(function loop(ms) {
  if (seen && last) { step(Math.min(.033, (ms - last) / 1000)); draw(); }
  last = ms; requestAnimationFrame(loop);
});
})();
