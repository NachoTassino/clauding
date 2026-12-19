// lighting and framing shared by the path tracer (studio.html) and the live viewer (../viewer.js)
(() => {
const ACID='#c0fc04', PINK='#ea027e', VIOLET='#5200ff', ORANGE='#ff5500';
// each panel: background wash + key / fill / rim lights, all from the board's accents
const SET = {
  helmet:  {accent:ACID,  key:PINK,   fill:VIOLET, rim:ACID,   dir:[-.62,.1,1],  fit:1.02, name:'NS-07', sub:'PRESSURE HELMET', code:'CERAMIC / GRAPHITE'},
  synth:   {accent:ORANGE,key:ORANGE, fill:VIOLET, rim:PINK,   dir:[.22,1,.82],  fit:1.02, name:'NS-4', sub:'SEQUENCE SYNTHESIZER', code:'MILLED ALUMINIUM'},
  craft:   {accent:VIOLET,key:VIOLET, fill:PINK,   rim:ACID,   dir:[1,.75,.75],  fit:.98,  name:'KAIROS', sub:'ANTI-GRAVITY INTERCEPTOR', code:'CARBON / BONE'},
  turbine: {accent:PINK,  key:PINK,   fill:VIOLET, rim:ORANGE, dir:[.42,.2,1],   fit:1.02, turn:Math.PI/2, name:'TC-34', sub:'INTAKE CORE', code:'TITANIUM / 34 BLADE'},
  flux:    {accent:ACID,  key:PINK,   fill:VIOLET, rim:ACID,   dir:[0,.2,1],     fit:.66,   name:'FLUX', sub:'FERROFLUID', code:'BLACK CHROME', only:true}};
// HDR equirect studio built by hand: coloured softboxes on near-black
function studio(THREE, c, view, W=1024, H=512) {
  const d = new Float32Array(W*H*4);
  const v = new THREE.Vector3(...view).normalize(), side = new THREE.Vector3().crossVectors(new THREE.Vector3(0,1,0), v).normalize(), up = new THREE.Vector3().crossVectors(v, side);
  const at = (s,u,f) => new THREE.Vector3().addScaledVector(side,s).addScaledVector(up,u).addScaledVector(v,f).normalize();
  // [direction, half-width, half-height (radians), colour, intensity]  s = camera right, u = up, f = toward camera
  const L = [
    [at(-1,.55,.55), .42,.55, c.key, 7],
    [at(1,.05,.45),  .3,.8,   c.fill, 8],
    [at(.75,.45,-.8), .12,.7, c.rim, 11],
    [at(-.85,.1,-.7), .09,.6, c.fill, 8],
    [at(.15,1,.25),  .5,.3,   '#ffffff', 4.5],
    [at(-.15,.15,1), .5,.4,   '#fff1e6', 1.1],
    [at(0,-1,.2),    .9,.6,   c.fill, .5]];
  const boxes = L.map(([n,w,h,col,k]) => { const x = new THREE.Vector3().crossVectors(Math.abs(n.y)>.95?new THREE.Vector3(1,0,0):new THREE.Vector3(0,1,0), n).normalize();
    return {n,w,h,x,y:new THREE.Vector3().crossVectors(n,x),c:new THREE.Color(col).multiplyScalar(k)}; });
  const p = new THREE.Vector3(), ss = (a,b,t) => { t = Math.min(1,Math.max(0,(t-a)/(b-a))); return t*t*(3-2*t); };
  for (let j=0;j<H;j++) for (let i=0;i<W;i++) {
    const lat = ((j+.5)/H-.5)*Math.PI, lon = ((i+.5)/W-.5)*2*Math.PI;
    p.set(Math.cos(lat)*Math.cos(lon), Math.sin(lat), Math.cos(lat)*Math.sin(lon));
    let r=.012,g=.012,b=.018;
    for (const o of boxes) { const f = p.dot(o.n); if (f<=0) continue;
      const a = ss(o.w*1.35, o.w*.65, Math.abs(Math.atan2(p.dot(o.x),f))) * ss(o.h*1.35, o.h*.65, Math.abs(Math.atan2(p.dot(o.y),f)));
      r+=o.c.r*a; g+=o.c.g*a; b+=o.c.b*a; }
    d.set([r,g,b,1], (j*W+i)*4);
  }
  const t = new THREE.DataTexture(d,W,H,THREE.RGBAFormat,THREE.FloatType);
  t.mapping = THREE.EquirectangularReflectionMapping; t.minFilter = t.magFilter = THREE.LinearFilter; t.needsUpdate = true;
  return t;
}
// the backdrop wash behind each model
const wash = c => `radial-gradient(90% 75% at 8% 100%,${c.fill}55,transparent 70%),radial-gradient(70% 60% at 100% 6%,${c.key}3a,transparent 70%),linear-gradient(#0c0b12,#050507)`;
window.NS = {SET, studio, wash, PINK, VIOLET};
})();
