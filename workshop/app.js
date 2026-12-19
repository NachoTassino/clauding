// NULLSPEED workshop: browse, build and tweak Sculta models in the browser.
import * as THREE from 'three';
import {OrbitControls} from 'three/addons/controls/OrbitControls.js';
import {GLTFLoader} from 'three/addons/loaders/GLTFLoader.js';

const ORIGINALS = ['helmet', 'synth', 'craft', 'turbine'];   // sources live with the moodboard build: ../moodboard/forma-v3/*.sculta
const KEY = 'nullspeed-workshop';
const TEMPLATE = `# Z is up. Edits rebuild on their own; Ctrl+Enter builds now.
size = 1
height = 0.4  # [0.1..1]
body = box(size,size*0.6,height) | bevel(vertical,0.05,3) | mat("body",color=(0.17,0.18,0.2),metallic=0.9,roughness=0.3)
glow = torus(size*0.32,0.012,segs=96) | move(0,0,height/2+0.01) | mat("glow",color=(0.32,0,1),emissive=(0.4,0,1))
`;
const $ = s => document.querySelector(s);
const store = JSON.parse(localStorage.getItem(KEY) || '{}');   // {name: source}; for an original it is the edited draft
const save = () => localStorage.setItem(KEY, JSON.stringify(store));
const originals = {};
let current = null, lastGlb = null, firstFrame = true;

// ---------- viewer ----------
const canvas = $('#view'), gl = new THREE.WebGLRenderer({canvas, antialias: true, alpha: true});
gl.toneMapping = THREE.ACESFilmicToneMapping; gl.toneMappingExposure = 1.05; gl.setClearColor(0, 0);
const scene = new THREE.Scene(), camera = new THREE.PerspectiveCamera(28, 1, .01, 500);
const controls = new OrbitControls(camera, canvas); controls.enableDamping = true;
let model = null, radius = 1, light = 'helmet';
const envs = {};
function environment(name) {
  if (!envs[name]) { const c = NS.SET[name]; envs[name] = NS.studio(THREE, c, c.dir, 512, 256); }
  scene.environment = envs[name]; canvas.parentElement.style.background = NS.wash(NS.SET[name]);
}
function frame() {
  const c = NS.SET[light];
  camera.position.set(...c.dir).normalize().multiplyScalar(radius / Math.sin(THREE.MathUtils.degToRad(14)) * 1.1 / Math.min(1, camera.aspect));
  controls.target.set(0, 0, 0); controls.update();
}
function resize() {
  const w = canvas.clientWidth, h = canvas.clientHeight;
  gl.setPixelRatio(Math.min(devicePixelRatio, 2)); gl.setSize(w, h, false);
  camera.aspect = w / h; camera.updateProjectionMatrix();
}
new ResizeObserver(resize).observe(canvas);
gl.setAnimationLoop(() => { controls.update(); gl.render(scene, camera); });
canvas.ondblclick = frame;

async function show(glb) {
  const g = (await new GLTFLoader().parseAsync(glb.buffer.slice(0), '')).scene;
  let tris = 0;
  g.traverse(o => { if (!o.isMesh) return;
    if (o.material.emissive?.getHex()) o.material.emissiveIntensity = 2.2;
    tris += (o.geometry.index ? o.geometry.index.count : o.geometry.attributes.position.count) / 3; });
  g.rotation.x = NS.SET[current]?.turn || 0; g.updateMatrixWorld(true);
  const box = new THREE.Box3().setFromObject(g);
  if (box.isEmpty()) throw Error('nothing to show: assign at least one part');
  const pivot = new THREE.Group(); pivot.add(g); g.position.sub(box.getCenter(new THREE.Vector3()));
  const hidden = new Set([...document.querySelectorAll('#parts input:not(:checked)')].map(i => i.value));
  if (model) scene.remove(model);
  scene.add(model = pivot);
  radius = box.getSize(new THREE.Vector3()).length() / 2 || 1;
  if (firstFrame) { frame(); firstFrame = false; }
  // parts: hiding is a view toggle, the source keeps them
  const parts = g.children.filter(o => o.name);
  $('#parts').replaceChildren(...parts.map(o => {
    const l = document.createElement('label'), i = Object.assign(document.createElement('input'), {type: 'checkbox', value: o.name, checked: !hidden.has(o.name)});
    o.visible = i.checked; i.onchange = () => o.visible = i.checked;
    l.append(i, o.name); return l;
  }));
  return tris;
}

// ---------- builder ----------
const worker = new Worker('worker.js', {type: 'module'});
let busy = false, queued = null, seq = 0;
function build(code = $('#code').value) {
  if (busy) { queued = code; return; }
  busy = true; status('building…');
  worker.postMessage({id: ++seq, code});
}
worker.onmessage = async ({data: r}) => {
  busy = false;
  if (queued !== null) { const q = queued; queued = null; build(q); return; }   // a newer edit is waiting: skip this result
  if (!r.ok) return status(r.error, 'err');
  try {
    const tris = await show(r.glb); lastGlb = r.glb;
    status(`${Math.round(r.ms)} ms · ${(tris / 1000).toFixed(1)}k tris` + (r.warnings.length ? ` · ${r.warnings.length} warning${r.warnings.length > 1 ? 's' : ''}` : ''), r.warnings.length ? 'warn' : '', r.warnings.join('\n'));
  } catch (e) { status(e.message, 'err'); }
};
worker.onerror = e => status('engine failed to load: ' + (e.message || 'check the console'), 'err');
function status(text, kind = '', title = '') { const s = $('#status'); s.textContent = text; s.className = kind; s.title = title; }

// ---------- tweaks, read from and written back into the source ----------
const NUM = String.raw`-?\d*\.?\d+(?:e-?\d+)?`;
const round = v => +(+v).toFixed(3);
// top-level `name = 0.5` lines become sliders; `# [a..b]` after the number sets the range
function params(src) {
  return [...src.matchAll(new RegExp(String.raw`^([A-Za-z]\w*)[ \t]*=[ \t]*(${NUM})[ \t]*(?:#(?:[^\n]*?\[(${NUM})\.\.(${NUM})\])?[^\n]*)?$`, 'gm'))]
    .map(m => { const v = +m[2], a = m[3] !== undefined ? +m[3] : v < 0 ? 3 * v : 0, b = m[4] !== undefined ? +m[4] : v < 0 ? -3 * v : Math.max(1, 3 * v); return {name: m[1], v, a, b}; });
}
function setParam(name, v) {
  edit(src => src.replace(new RegExp(String.raw`^(${name}[ \t]*=[ \t]*)${NUM}`, 'm'), `$1${round(v)}`));
}
// mat("name", ...) calls: the text span of each, args split at depth 0
function mats(src) {
  const out = [];
  for (const m of src.matchAll(/\bmat\(\s*"([^"]+)"/g)) {
    let i = m.index + 3, d = 0;
    for (; i < src.length; i++) { if (src[i] === '(') d++; else if (src[i] === ')' && !--d) break; }
    const body = src.slice(m.index, i + 1), f = {};
    for (const k of ['color', 'emissive']) { const t = new RegExp(String.raw`\b${k}\s*=\s*\(\s*(${NUM})\s*,\s*(${NUM})\s*,\s*(${NUM})`).exec(body); if (t) f[k] = [+t[1], +t[2], +t[3]]; }
    for (const k of ['metallic', 'roughness']) { const t = new RegExp(String.raw`\b${k}\s*=\s*(${NUM})\b`).exec(body); if (t) f[k] = +t[1]; }
    out.push({name: m[1], ...f});
  }
  return [...new Map(out.map(o => [o.name, o])).values()];
}
function setMat(name, key, value) {
  const text = Array.isArray(value) ? `${key}=(${value.map(round).join(',')})` : `${key}=${round(value)}`;
  edit(src => {
    let out = '', at = 0;
    for (const m of src.matchAll(new RegExp(String.raw`\bmat\(\s*"${name.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')}"`, 'g'))) {
      let i = m.index + 3, d = 0;
      for (; i < src.length; i++) { if (src[i] === '(') d++; else if (src[i] === ')' && !--d) break; }
      let body = src.slice(m.index, i + 1);
      const re = Array.isArray(value) ? new RegExp(String.raw`\b${key}\s*=\s*\([^)]*\)`) : new RegExp(String.raw`\b${key}\s*=\s*${NUM}\b`);
      body = re.test(body) ? body.replace(re, text) : body.slice(0, -1) + ',' + text + ')';
      out += src.slice(at, m.index) + body; at = i + 1;
    }
    return out + src.slice(at);
  });
}
const toHex = c => '#' + new THREE.Color().setRGB(...c, THREE.LinearSRGBColorSpace).getHexString();
const fromHex = h => { const c = new THREE.Color(h); return [c.r, c.g, c.b]; };

function slider(label, v, a, b, on) {
  const row = document.createElement('label'), r = Object.assign(document.createElement('input'), {type: 'range', min: a, max: b, step: 'any', value: v}), out = document.createElement('output');
  out.textContent = round(v); r.oninput = () => { out.textContent = round(r.value); on(+r.value); };
  row.append(Object.assign(document.createElement('span'), {textContent: label}), r, out); return row;
}
function swatch(label, c, on) {
  const row = document.createElement('label'), i = Object.assign(document.createElement('input'), {type: 'color', value: toHex(c)});
  i.oninput = () => on(fromHex(i.value));
  row.append(Object.assign(document.createElement('span'), {textContent: label}), i); return row;
}
function panel() {
  const src = $('#code').value;
  const ps = params(src);
  $('#params').replaceChildren(...ps.map(p => slider(p.name, p.v, p.a, p.b, v => setParam(p.name, v))));
  $('#params-box').hidden = !ps.length;
  $('#mats').replaceChildren(...mats(src).map(m => {
    const g = document.createElement('fieldset');
    g.append(Object.assign(document.createElement('legend'), {textContent: m.name}));
    if (m.color) g.append(swatch('colour', m.color, v => setMat(m.name, 'color', v)));
    g.append(swatch('glow', m.emissive || [0, 0, 0], v => setMat(m.name, 'emissive', v)));
    g.append(slider('metal', m.metallic ?? 0, 0, 1, v => setMat(m.name, 'metallic', v)));
    g.append(slider('rough', m.roughness ?? .5, 0, 1, v => setMat(m.name, 'roughness', v)));
    return g;
  }));
}

// ---------- editing, library ----------
let timer;
function edit(fn) {   // a tweak: rewrite the source, keep the panel (it already shows the new value)
  const code = $('#code'); code.value = fn(code.value); changed(false);
}
function changed(redraw = true) {
  const src = $('#code').value;
  if (ORIGINALS.includes(current) && src === originals[current]) delete store[current]; else store[current] = src;
  save(); list();
  if (redraw) { clearTimeout(timer); timer = setTimeout(panel, 300); }
  clearTimeout(build.t); build.t = setTimeout(build, redraw ? 600 : 120);
}
$('#code').oninput = () => changed();
$('#code').onkeydown = e => {
  if (e.key === 'Enter' && (e.ctrlKey || e.metaKey)) { e.preventDefault(); clearTimeout(build.t); build(); }
  if (e.key === 'Tab') { e.preventDefault(); document.execCommand('insertText', false, '  '); }
};

async function open(name) {
  current = name; firstFrame = true; lastGlb = null;
  if (ORIGINALS.includes(name) && !(name in originals)) {
    status('loading…');
    originals[name] = await (await fetch(`../moodboard/forma-v3/${name}.sculta`)).text();
  }
  $('#code').value = store[name] ?? originals[name] ?? TEMPLATE;
  light = NS.SET[name] ? name : light; $('#light').value = light; environment(light);
  $('#parts').replaceChildren(); history.replaceState(null, '', '#' + name);
  list(); panel(); build();
}
function list() {
  const names = [...ORIGINALS, ...Object.keys(store).filter(n => !ORIGINALS.includes(n)).sort()];
  $('#lib').replaceChildren(...names.map(n => {
    const b = Object.assign(document.createElement('button'), {textContent: n, onclick: () => open(n)});
    if (n === current) b.setAttribute('aria-current', 'true');
    if (ORIGINALS.includes(n) && n in store) b.dataset.mark = 'edited';
    else if (!ORIGINALS.includes(n)) b.dataset.mark = 'local';
    return b;
  }));
  const orig = ORIGINALS.includes(current);
  $('#revert').hidden = !(orig && current in store); $('#delete').hidden = orig;
}
function ask(msg, def = '') {
  const n = (prompt(msg, def) || '').trim().toLowerCase().replace(/[^a-z0-9-]+/g, '-').replace(/^-+|-+$/g, '');
  if (!n) return null;
  if (ORIGINALS.includes(n) || n in store) { alert(`"${n}" already exists`); return null; }
  return n;
}
$('#new').onclick = () => { const n = ask('Name for the new model'); if (n) { store[n] = TEMPLATE; save(); open(n); } };
$('#copy').onclick = () => { const n = ask('Name for the copy', current + '-2'); if (n) { store[n] = $('#code').value; save(); open(n); } };
$('#revert').onclick = () => { if (confirm(`Throw away your edits to ${current}?`)) { delete store[current]; save(); open(current); } };
$('#delete').onclick = () => { if (confirm(`Delete ${current}? This can't be undone.`)) { delete store[current]; save(); open('helmet'); } };
const download = (data, file) => { const a = Object.assign(document.createElement('a'), {href: URL.createObjectURL(new Blob([data])), download: file}); a.click(); setTimeout(() => URL.revokeObjectURL(a.href), 1000); };
$('#get-src').onclick = () => download($('#code').value, current + '.sculta');
$('#get-glb').onclick = () => lastGlb ? download(lastGlb, current + '.glb') : status('nothing built yet', 'err');
$('#frame').onclick = frame;
$('#light').append(...Object.keys(NS.SET).filter(k => !NS.SET[k].only).map(k => new Option(NS.SET[k].name, k)));
$('#light').onchange = e => { light = e.target.value; environment(light); };

const start = decodeURIComponent(location.hash.slice(1));
open(ORIGINALS.includes(start) || start in store ? start : 'helmet');
