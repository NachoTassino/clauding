// Runs Sculta off the main thread: source text in, GLB bytes out.
import {loadSculta} from './sculta/edge.mjs';
const engine = fetch('./sculta/sculta.wasm').then(r => r.arrayBuffer()).then(loadSculta);

onmessage = async ({data: {id, code}}) => {
  let s;
  try {
    s = (await engine).createSession();
    const o = s.eval(code);
    if (!o.ok) throw Error(o.text || o.warnings.join('\n') || 'build failed');
    const glb = s.exportSceneBytes('glb').slice();
    postMessage({id, ok: true, glb, ms: o.elapsed_ms, warnings: o.warnings}, [glb.buffer]);
  } catch (e) {
    postMessage({id, ok: false, error: String(e.message || e)});
  } finally { s?.free(); }
};
