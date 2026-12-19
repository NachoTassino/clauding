// Turns the still renders into live models: drag (or arrow keys) to rotate, double-click to reset.
// The still stays until its model is ready, and for good if WebGL or the CDN is unavailable.
(async () => {
const imgs = document.querySelectorAll('img.render[data-model]');
const [THREE, {GLTFLoader}] = await Promise.all([import('three'), import('three/addons/loaders/GLTFLoader.js')]);
const gl = new THREE.WebGLRenderer({alpha: true, antialias: true});   // one context, shared by every tile
gl.toneMapping = THREE.ACESFilmicToneMapping; gl.toneMappingExposure = 1.05; gl.setClearColor(0, 0);

const script = src => new Promise((ok, no) => document.head.append(Object.assign(document.createElement('script'), {src, onload: ok, onerror: no})));
function environment(c) {
  const t = NS.studio(THREE, c, c.dir, 512, 256);
  t.image.data = Uint16Array.from(t.image.data, THREE.DataUtils.toHalfFloat); t.type = THREE.HalfFloatType; // phones can't filter full floats
  return t;
}

async function show(img) {
  const name = img.dataset.model, c = NS.SET[name];
  await script(`models/${name}.js`);
  const glb = await new GLTFLoader().parseAsync(Uint8Array.from(atob(M[name]), ch => ch.charCodeAt(0)).buffer, '');
  const model = glb.scene, scene = new THREE.Scene(), pivot = new THREE.Group();
  model.traverse(o => { if (o.isMesh && o.material.emissive.getHex()) o.material.emissiveIntensity = 2.2; });
  model.rotation.x = c.turn || 0; model.updateMatrixWorld(true);
  const box = new THREE.Box3().setFromObject(model), mid = box.getCenter(new THREE.Vector3()), radius = box.getSize(new THREE.Vector3()).length() / 2;
  model.position.sub(mid); pivot.add(model); scene.add(pivot); scene.environment = environment(c);
  const camera = new THREE.PerspectiveCamera(18, 1, .1, 200);

  const canvas = document.createElement('canvas'), ctx = canvas.getContext('2d');
  canvas.className = 'model'; canvas.tabIndex = 0; canvas.style.background = NS.wash(c);
  canvas.setAttribute('role', 'img'); canvas.setAttribute('aria-label', img.alt + ', drag or use arrow keys to rotate');

  let queued = false;
  const draw = () => queued ||= !!requestAnimationFrame(() => {
    queued = false;
    const k = Math.min(devicePixelRatio, 2), w = Math.round(canvas.clientWidth * k), h = Math.round(canvas.clientHeight * k);
    if (!w || !h) return;
    canvas.width = w; canvas.height = h; gl.setSize(w, h, false);
    camera.aspect = w / h; camera.zoom = Math.max(1, w / h / (4 / 3)); camera.updateProjectionMatrix(); // framed like the 4:3 stills under object-fit: cover
    camera.position.set(...c.dir).normalize().multiplyScalar(radius / Math.sin(THREE.MathUtils.degToRad(9)) * c.fit / Math.min(1, w / h));
    camera.lookAt(0, 0, 0);
    gl.render(scene, camera); ctx.drawImage(gl.domElement, 0, 0);
  });
  // turn the model about the screen's own axes, so it always follows the finger
  const axis = new THREE.Vector3(), spin = new THREE.Quaternion();
  const rotate = (dx, dy) => {
    for (const [v, angle] of [[[0, 1, 0], dx], [[1, 0, 0], dy]]) pivot.quaternion.premultiply(spin.setFromAxisAngle(axis.set(...v).applyQuaternion(camera.quaternion), angle));
    draw();
  };
  let from;
  canvas.onpointerdown = e => { if (e.button) return; from = e; canvas.setPointerCapture(e.pointerId); };
  canvas.onpointermove = e => { if (!from) return; rotate((e.clientX - from.clientX) * .01, (e.clientY - from.clientY) * .01); from = e; };
  canvas.onpointerup = canvas.onpointercancel = () => from = null;
  canvas.ondblclick = () => { pivot.quaternion.identity(); draw(); };
  canvas.onkeydown = e => {
    const d = {ArrowLeft: [-.2, 0], ArrowRight: [.2, 0], ArrowUp: [0, -.2], ArrowDown: [0, .2]}[e.key];
    if (d) { e.preventDefault(); rotate(...d); }
  };
  img.after(canvas); img.hidden = true;
  new ResizeObserver(draw).observe(canvas);
}

// models are a few MB each: fetch one only when its tile comes near the screen
const near = new IntersectionObserver(entries => entries.forEach(e => {
  if (!e.isIntersecting) return;
  near.unobserve(e.target); show(e.target).catch(err => console.error('viewer', err));
}), {rootMargin: '300px'});
imgs.forEach(i => near.observe(i));
})();
