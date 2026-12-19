// Live FLUX tile: glossy black blobs that drift, merge and break apart on their own paths.
// A wandering magnet ball never moves them; it only raises spikes on whatever surface faces it.
(() => {
const canvas = document.querySelector('canvas.flux');
const gl = canvas.getContext('webgl', {preserveDrawingBuffer: true});
if (!gl) return; // the canvas keeps the still render as its CSS background

const FS = `
precision highp float;
uniform vec2 R; uniform float T; uniform vec3 M; uniform vec4 B[6]; uniform float S[6];
#define ACID vec3(.753,.988,.016)
#define PINK vec3(.918,.008,.494)
#define VIOL vec3(.322,0.,1.)
#define INK vec3(.035,.035,.045)
float hash(vec2 p){return fract(sin(dot(p,vec2(12.9898,78.233)))*43758.5453);}
float smin(float a,float b,float k){float h=clamp(.5+.5*(b-a)/k,0.,1.);return mix(b,a,h)-k*h*(1.-h);}
// distance to the nearest point of a hexagonal lattice
float hex(vec2 q){ vec2 s=vec2(1.,1.732); vec2 a=mod(q,s)-s*.5, b=mod(q-s*.5,s)-s*.5; return min(length(a),length(b)); }
float drop(vec3 p, vec4 b, float pull){
  vec3 d=p-b.xyz; float l=length(d), reach=.55*pull;
  if(pull<=0.||l>b.w+reach+.6) return l-b.w-reach*.3;
  vec3 n=d/l, m=normalize(M-b.xyz), u=normalize(cross(m,vec3(0.,1.,.01))), v=cross(u,m);
  float ang=acos(clamp(dot(n,m),-1.,1.));
  vec2 q=vec2(dot(n,u),dot(n,v)); q*=ang/max(length(q),1e-4);   // unroll the sphere around the magnet axis
  float spike=pow(max(0.,1.-hex(q/.34)/.56),2.3);
  return l-b.w-reach*spike*smoothstep(1.5,.1,ang);
}
vec2 map(vec3 p){
  float d=9.;
  d=smin(d,drop(p,B[0],S[0]),.5); d=smin(d,drop(p,B[1],S[1]),.5); d=smin(d,drop(p,B[2],S[2]),.5);
  d=smin(d,drop(p,B[3],S[3]),.5); d=smin(d,drop(p,B[4],S[4]),.5); d=smin(d,drop(p,B[5],S[5]),.5);
  d+=.008*sin(p.x*14.)*sin(p.y*14.)*sin(p.z*14.);
  float ball=length(p-M)-.15;
  d*=.45;                                                  // spikes are steep: take short steps
  return ball<d ? vec2(ball,2.) : vec2(d,1.);
}
vec3 nrm(vec3 p){vec2 e=vec2(.003,-.003);
  return normalize(e.xyy*map(p+e.xyy).x+e.yyx*map(p+e.yyx).x+e.yxy*map(p+e.yxy).x+e.xxx*map(p+e.xxx).x);}
// studio environment: softboxes plus coloured walls
vec3 env(vec3 d){
  vec3 c=mix(VIOL*.25,vec3(.35),smoothstep(-.4,.8,d.y));
  c+=vec3(3.)*smoothstep(.86,.95,dot(d,normalize(vec3(-.5,.7,.5))));
  c+=PINK*2.*smoothstep(.55,.9,dot(d,normalize(vec3(1.,0.,.1))));
  c+=ACID*1.4*smoothstep(.7,.95,dot(d,normalize(vec3(-1.,-.3,0.))));
  c+=vec3(1.6)*smoothstep(.02,0.,abs(d.y-.25))*step(0.,d.z);
  return c;
}
vec3 bg(vec2 u){ vec3 c=INK; float r=length(u); c=mix(c,VIOL,smoothstep(.9,0.,r)*.8);
  if(abs(fract(r*11.-T*.3)-.5)<.04) c=mix(c,PINK,.8); return c; }
void main(){
  vec2 u=(gl_FragCoord.xy-.5*R)/min(R.x,R.y);
  vec3 ro=vec3(0,0,6.), rd=normalize(vec3(u,-1.75)), col=bg(u);
  float t=3.5, m=0.;
  for(int i=0;i<150;i++){ vec2 h=map(ro+rd*t); if(h.x<.0015){m=h.y;break;} t+=h.x; if(t>9.)break; }
  if(m>0.){
    vec3 p=ro+rd*t, n=nrm(p), l=normalize(vec3(-.5,.8,.6)), refl=env(reflect(rd,n));
    float fr=pow(1.-max(dot(n,-rd),0.),4.), occ=clamp(map(p+n*.14).x/.05,.35,1.);
    float spec=pow(max(dot(reflect(rd,n),l),0.),60.);
    if(m<1.5) col=vec3(.04)*(.28*occ+.85*max(dot(n,l),0.))+refl*(.05+.6*fr)*3.*mix(.4,1.,occ)+spec*2.1;
    else { col=refl*.8+fr*ACID+spec*2.; col=mix(col,ACID*1.2,smoothstep(.03,.018,abs(p.y-M.y))); }
  }
  col+=(hash(gl_FragCoord.xy+fract(T))-.5)*.05;            // film grain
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

// three blobs on slow looping paths, each shedding and reabsorbing a smaller droplet
function drops(t) {
  const mains = [0, 1, 2].map(f => [Math.sin(t * .5 + f * 2.4) * 1.2, Math.cos(t * .4 + f * 1.7) * .75, Math.sin(t * .3 + f * 4.1) * .6, .5 - f * .035]);
  return [...mains, ...mains.map(([x, y, z], f) => {
    const out = .55 + .42 * Math.sin(t * .7 + f * 2.1), a = t * (.55 + f * .12) + f * 2;
    return [x + Math.cos(a) * out, y + Math.sin(a) * out * .7, z + Math.sin(a * .7) * out * .5, .24 + f * .02];
  })];
}
// the magnet travels in straight lines and bounces off the edges of the tile
const SPEED = .75, Z = .9, BALL = .15;                     // units per second, depth, radius (matches the shader)
const rand = (a, b) => a + Math.random() * (b - a);
const heading = rand(.5, 1.05);                            // never close to flat or upright
const magnet = {x: rand(-1, 1), y: rand(-.6, .6), z: Z,
  vx: Math.cos(heading) * SPEED * (Math.random() < .5 ? -1 : 1), vy: Math.sin(heading) * SPEED * (Math.random() < .5 ? -1 : 1)};
let time = 1.3;
function step(dt) {
  time += dt;
  // half-size of what the camera sees at the ball's depth, minus the ball, so it touches the real edge
  const w = canvas.clientWidth || 1, h = canvas.clientHeight || 1, k = (6 - Z) * .5 / 1.75 / Math.min(w, h);
  for (const [p, v, size] of [['x', 'vx', w], ['y', 'vy', h]]) {
    const edge = size * k - BALL;
    magnet[p] += magnet[v] * dt;
    if (Math.abs(magnet[p]) > edge) { magnet[v] = -Math.sign(magnet[p]) * Math.abs(magnet[v]); magnet[p] = Math.sign(magnet[p]) * edge; }
  }
}
function draw() {
  const k = Math.min(devicePixelRatio, 1.5) * .8, w = Math.round(canvas.clientWidth * k), h = Math.round(canvas.clientHeight * k);
  if (canvas.width !== w || canvas.height !== h) { canvas.width = w; canvas.height = h; gl.viewport(0, 0, w, h); }
  const all = drops(time);
  gl.uniform2f(uR, w, h); gl.uniform1f(uT, time); gl.uniform3f(uM, magnet.x, magnet.y, magnet.z);
  gl.uniform4fv(uB, all.flat());
  gl.uniform1fv(uS, all.map(([x, y, z, r]) => { // spike strength: how close the magnet is to this surface
    const s = Math.max(0, Math.min(1, (1.7 - (Math.hypot(magnet.x - x, magnet.y - y, magnet.z - z) - r)) / 1.2));
    return s * s * (3 - 2 * s);
  }));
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
