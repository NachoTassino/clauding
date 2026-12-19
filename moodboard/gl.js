// Raymarched "photo-real" plates, one program per scene.
const VS = 'attribute vec2 p;void main(){gl_Position=vec4(p,0.,1.);}';
const COMMON = `
precision highp float;
uniform vec2 R; uniform float T;
#define ACID vec3(.753,.988,.016)
#define PINK vec3(.918,.008,.494)
#define VIOL vec3(.322,0.,1.)
#define ORNG vec3(1.,.333,0.)
#define INK vec3(.035,.035,.045)
#define BONE vec3(.91,.90,.87)
mat2 rot(float a){float c=cos(a),s=sin(a);return mat2(c,-s,s,c);}
float hash(vec2 p){return fract(sin(dot(p,vec2(12.9898,78.233)))*43758.5453);}
float box(vec3 p,vec3 b,float r){vec3 q=abs(p)-b+r;return length(max(q,0.))+min(max(q.x,max(q.y,q.z)),0.)-r;}
float cyl(vec3 p,float r,float h,float e){vec2 d=vec2(length(p.xz)-r+e,abs(p.y)-h+e);return length(max(d,0.))+min(max(d.x,d.y),0.)-e;}
float smin(float a,float b,float k){float h=clamp(.5+.5*(b-a)/k,0.,1.);return mix(b,a,h)-k*h*(1.-h);}
`;
// each scene: vec2 map(p) -> (dist, material id); vec3 bg(uv); vec3 albedo(id,p,out gloss,out emit)
const SCENES = {
knot: `
vec2 map(vec3 p){
  p.xz*=rot(T*.35+.6); p.xy*=rot(T*.2+.3);
  vec2 q=vec2(length(p.xz)-1.05,p.y); float a=atan(p.z,p.x);
  q*=rot(a*1.5);
  q.x=abs(q.x)-.36;
  float d=length(q)-.27;
  d+=.022*sin(9.*p.x+4.*sin(5.*p.y))*sin(8.*p.z+3.*p.y);   // shrink-wrap creases
  return vec2(d*.6,1.);
}
vec3 bg(vec2 u){ float s=step(.5,fract((u.x+u.y)*5.-T*.2)); return u.y<-.28? mix(INK,ACID,s) : ACID; }
vec3 albedo(float m,vec3 p,out float g,out float e){g=1.;e=0.;return vec3(.85,.0,.33);}
`,
runner: `
vec2 U(vec2 a,vec2 b){return a.x<b.x?a:b;}
vec2 map(vec3 p){
  p.xz*=rot(.55+.25*sin(T*.5));
  vec3 h=p-vec3(0,.35,0);
  float head=length(h*vec3(1.08,.94,.96))-1.0;
  vec2 r=vec2(head,1.);
  float visor=max(length(h*vec3(1.08,.94,.96))-1.045, box(h-vec3(0,.05,.8),vec3(.85,.27,.7),.2));
  r=U(r,vec2(visor,2.));
  vec3 s=h; s.x=abs(s.x)-.99;
  r=U(r,vec2(cyl(s.yxz,.36,.14,.05),3.));
  r=U(r,vec2(cyl(s.yxz-vec3(0,.16,0),.15,.05,.02),4.));
  r=U(r,vec2(box(h-vec3(0,1.0,-.1),vec3(.1,.12,.7),.05),4.));
  r=U(r,vec2(box(h-vec3(0,-.62,.72),vec3(.42,.2,.28),.08),3.));
  r=U(r,vec2(cyl(p-vec3(0,-.85,-.1),.5,.4,.05)+.01*sin(p.y*60.),5.));
  float torso=box(p-vec3(0,-1.95,-.15),vec3(1.55,.75,.7),.45);
  torso+=.025*sin(p.x*7.+sin(p.y*9.))*sin(p.y*6.);
  r=U(r,vec2(torso,6.));
  return vec2(r.x*.85,r.y);
}
vec3 bg(vec2 u){ vec3 c=VIOL; vec2 g=abs(fract(u*9.)-.5); if(min(g.x,g.y)<.012) c=mix(c,BONE,.35);
  if(length(u-vec2(.05,.12))<.43) c=ORNG; return c; }
vec3 albedo(float m,vec3 p,out float g,out float e){
  g=.5;e=0.;
  if(m<1.5){ g=.7; vec3 c=BONE; if(abs(p.y-.95+p.x*.25)<.09) c=ACID; return c;}
  if(m<2.5){ g=1.6; return vec3(.01,.005,.03);}
  if(m<3.5){ return INK*2.;}
  if(m<4.5){ e=.6; return ACID;}
  if(m<5.5){ return INK;}
  g=.35; return mix(PINK,vec3(.6,0.,.35),step(.5,fract(p.x*1.3-p.y*.4)));
}
`,
device: `
vec2 U(vec2 a,vec2 b){return a.x<b.x?a:b;}
vec2 map(vec3 p){
  p.yz*=rot(-.95); p.xz*=rot(-.38+.08*sin(T*.6));
  vec2 r=vec2(box(p,vec3(1.7,.2,1.05),.07),1.);
  vec3 q=p-vec3(-.95,.21,-.25);
  vec2 id=clamp(floor(q.xz/.11+.5),-5.,5.); vec3 h=q; h.xz-=id*.11;
  r.x=max(r.x,-max(length(h.xz)-.034,abs(q.y)-.08));       // speaker grille
  r=U(r,vec2(box(p-vec3(.28,.2,-.55),vec3(.52,.025,.34),.02),2.));
  for(int i=0;i<4;i++){ float fi=float(i);
    vec3 k=p-vec3(-.02+fi*.45,.28,.05);
    k.xz*=rot(fi*1.3+T*(.3+fi*.15));
    float d=cyl(k,.16,.11,.03); d=max(d,-box(k-vec3(0,.11,.1),vec3(.018,.03,.08),.0));
    r=U(r,vec2(d,3.+fi)); }
  for(int i=0;i<12;i++){ float fi=float(i);
    vec3 k=p-vec3(-1.45+fi*.264,.22,.68);
    float press=.04*step(.9,fract(fi*.37+floor(T*4.)*.21));
    r=U(r,vec2(box(k+vec3(0,press,0),vec3(.11,.07,.22),.035),fi<1.?6.:8.)); }
  vec3 s=p-vec3(1.3,.25,-.55);
  r=U(r,vec2(cyl(s,.27,.06,.03),9.));
  return r;
}
vec3 bg(vec2 u){ vec3 c=ORNG; vec2 g=abs(fract(u*14.)-.5); if(max(g.x,g.y)>.47&&min(g.x,g.y)<.02||max(g.x,g.y)<.02) c=INK; return c; }
vec3 albedo(float m,vec3 p,out float g,out float e){
  g=.25;e=0.;
  if(m<1.5) return vec3(.72,.72,.70);
  if(m<2.5){ p.yz*=rot(-.95); p.xz*=rot(-.38+.08*sin(T*.6)); e=1.;
    float x=(p.x-.28)*14.; float bar=floor(x); float v=.1+.2*abs(sin(bar*1.7+T*3.)*cos(bar*.6+T));
    return (fract(x)<.7 && abs(p.z+.55)<v)? ACID : INK; }
  if(m<3.5) return ORNG; if(m<4.5) return VIOL; if(m<5.5) return PINK; if(m<6.5) return ACID;
  if(m<8.5) return BONE*.93;
  g=1.2; return INK;
}
`,
chrome: `
vec2 map(vec3 p){
  float d=9.;
  for(int i=0;i<7;i++){ float f=float(i);
    vec3 c=vec3(sin(T*.5+f*2.4)*1.1, cos(T*.4+f*1.7)*1.0, sin(T*.3+f*4.1)*.6);
    d=smin(d,length(p-c)-(.32+.2*fract(f*.618)),.55); }
  d+=.012*sin(p.x*14.)*sin(p.y*14.)*sin(p.z*14.);
  return vec2(d*.8,1.);
}
vec3 bg(vec2 u){ vec3 c=INK; float r=length(u); c=mix(c,VIOL,smoothstep(.9,0.,r)*.8);
  if(abs(fract(r*11.-T*.3)-.5)<.04) c=mix(c,PINK,.8); return c; }
vec3 albedo(float m,vec3 p,out float g,out float e){g=3.;e=0.;return vec3(.04);}
`,
craft: `
vec2 U(vec2 a,vec2 b){return a.x<b.x?a:b;}
vec2 map(vec3 p){
  p.y-=.06*sin(T*2.);
  p.xz*=rot(.75); p.yz*=rot(-.12); p.xy*=rot(.14*sin(T*.8));
  float w=clamp(.62-p.z*.3,.05,.9);
  float hull=box(p,vec3(w,.17-p.z*.05,1.7),.08)*.7;
  vec3 q=p; q.x=abs(q.x);
  hull=max(hull,-(length(q-vec3(.75,.05,1.0))-.45));
  vec2 r=vec2(hull,1.);
  r=U(r,vec2(length((p-vec3(0,.2,-.1))*vec3(1.6,2.2,.8))*.45-.19,2.));
  vec3 s=q-vec3(.95,-.05,-.75);
  r=U(r,vec2(box(s,vec3(.27,.2,.8),.1),3.));
  r=U(r,vec2(box(q-vec3(.6,-.05,-.8),vec3(.3,.05,.3),.02),4.));
  vec3 f=q-vec3(1.14,.3,-1.25); f.xy*=rot(-.4); f.z-=f.y*-.7;
  r=U(r,vec2(box(f,vec3(.04,.4,.25),.02)*.7,1.));
  vec3 n=s-vec3(0,0,-.82);
  r=U(r,vec2(cyl(n.xzy,.15,.07,.02),5.));
  return r;
}
vec3 bg(vec2 u){ float a=atan(u.y,u.x), r=length(u);
  float k=floor(a*38.); float h=hash(vec2(k,1.));
  float l=step(.55,h)*step(.55,fract(1./(r+.08)*.6+h*7.-T*2.5));
  vec3 c=mix(VIOL*.25,VIOL,smoothstep(.0,.8,r));
  vec3 s=h>.85?ACID:(h>.7?PINK:BONE);
  return mix(c,s,l*smoothstep(.12,.5,r)); }
vec3 albedo(float m,vec3 p,out float g,out float e){
  g=1.;e=0.;
  if(m<1.5){ p.y-=.06*sin(T*2.); p.xz*=rot(.75);
    vec3 c=ACID; if(abs(abs(p.x)-.2)<.07) c=INK; if(p.z<-.95&&p.z>-1.2) c=PINK; return c;}
  if(m<2.5){g=2.; return vec3(.01);}
  if(m<3.5){ return BONE;}
  if(m<4.5){ return INK;}
  e=1.6; return ORNG;
}
`};
const MAIN = `
vec3 nrm(vec3 p){vec2 e=vec2(.0015,-.0015);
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
float ao(vec3 p,vec3 n){float o=0.,s=1.;for(int i=1;i<6;i++){float h=.05*float(i);o+=(h-map(p+n*h).x)*s;s*=.75;}return clamp(1.-2.2*o,0.,1.);}
float shadow(vec3 p,vec3 l){float s=1.,t=.04;for(int i=0;i<32;i++){float h=map(p+l*t).x;s=min(s,9.*h/t);t+=clamp(h,.02,.2);if(h<.001||t>4.)break;}return clamp(s,.0,1.);}
void main(){
  vec2 u=(gl_FragCoord.xy-.5*R)/min(R.x,R.y);
  vec3 ro=vec3(0,0,6.), rd=normalize(vec3(u,-1.75));
  float t=0., m=0.;
  for(int i=0;i<130;i++){vec2 h=map(ro+rd*t); if(h.x<.001){m=h.y;break;} t+=h.x; if(t>12.)break;}
  vec3 col=bg(u);
  if(m>0.){
    vec3 p=ro+rd*t,n=nrm(p); float g,e; vec3 a=albedo(m,p,g,e);
    vec3 l=normalize(vec3(-.5,.8,.6));
    float dif=max(dot(n,l),0.)*shadow(p+n*.01,l), occ=ao(p,n);
    float fr=pow(1.-max(dot(n,-rd),0.),4.);
    vec3 refl=env(reflect(rd,n));
    col=a*(.28*occ+.85*dif+.15*max(dot(n,vec3(.8,-.2,.3)),0.));
    col+=refl*(.05+.6*fr)*g*mix(.4,1.,occ);
    col+=pow(max(dot(reflect(rd,n),l),0.),60.)*g*.7;
    col=mix(col,a*1.1,clamp(e,0.,1.))+a*max(e-1.,0.);
  }
  col+=(hash(gl_FragCoord.xy+fract(T))-.5)*.07;            // film grain
  gl_FragColor=vec4(col,1.);
}`;

function plate(canvas, opt = {}) {
  const gl = canvas.getContext('webgl', { preserveDrawingBuffer: true });
  if (!gl) return;
  const pr = gl.createProgram();
  for (const [type, src] of [[gl.VERTEX_SHADER, VS], [gl.FRAGMENT_SHADER, COMMON + SCENES[canvas.dataset.scene] + MAIN]]) {
    const s = gl.createShader(type);
    gl.shaderSource(s, src); gl.compileShader(s);
    if (!gl.getShaderParameter(s, gl.COMPILE_STATUS)) { console.error(canvas.dataset.scene, gl.getShaderInfoLog(s)); document.title = 'SHADER ERROR'; return; }
    gl.attachShader(pr, s);
  }
  gl.linkProgram(pr); gl.useProgram(pr);
  gl.bindBuffer(gl.ARRAY_BUFFER, gl.createBuffer());
  gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1, -1, 3, -1, -1, 3]), gl.STATIC_DRAW);
  gl.enableVertexAttribArray(0); gl.vertexAttribPointer(0, 2, gl.FLOAT, false, 0, 0);
  const R = gl.getUniformLocation(pr, 'R'), T = gl.getUniformLocation(pr, 'T');
  const t0 = +canvas.dataset.t || 1.3, scale = opt.scale || .8;
  const draw = t => {
    const w = Math.round(canvas.clientWidth * scale), h = Math.round(canvas.clientHeight * scale);
    if (canvas.width !== w || canvas.height !== h) { canvas.width = w; canvas.height = h; gl.viewport(0, 0, w, h); }
    gl.uniform2f(R, w, h); gl.uniform1f(T, t); gl.drawArrays(gl.TRIANGLES, 0, 3);
  };
  draw(t0);
  if (opt.still || matchMedia('(prefers-reduced-motion: reduce)').matches) return;
  let seen = false;
  new IntersectionObserver(e => seen = e[0].isIntersecting).observe(canvas);
  const loop = ms => { if (seen) draw(t0 + ms / 1000); requestAnimationFrame(loop); };
  requestAnimationFrame(loop);
}
function icon(name) {
  return `<svg class="ic" viewBox="0 0 48 48" role="img" aria-label="${name}"><path fill="currentColor" fill-rule="evenodd" d="${ICONS[name]}"/></svg>`;
}
