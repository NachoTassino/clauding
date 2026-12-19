// node build.js <path to sculta package> [--render] [?spp=500&only=helmet&w=1600&h=1200&bare]  (bare writes ../renders/<only>.jpg)
// .sculta -> GLB -> ../models/*.js -> studio.png (path traced in headless Chrome)
const {execFileSync, spawn} = require('child_process'), fs = require('fs'), path = require('path'), os = require('os');
const pkg = path.resolve(process.argv[2]), here = __dirname, names = ['helmet','synth','craft','turbine'];
if (!process.argv.includes('--render')) {
  for (const n of names) {
    try {
      execFileSync('node', ['--permission', `--allow-fs-read=${pkg}${path.sep}*`, `--allow-fs-read=${here}${path.sep}*`, `--allow-fs-write=${here}${path.sep}*`,
        path.join(pkg,'bin','sculta.mjs'), 'eval', '--scene', '-o', `${n}.glb`, `${n}.sculta`], {cwd: here, encoding: 'utf8', maxBuffer: 1e8, stdio: ['ignore','pipe','pipe']});
    } catch (e) { console.log(n, 'FAILED\n', (e.stdout + e.stderr).slice(-2500)); process.exit(1); }
    const b = fs.readFileSync(path.join(here, n+'.glb')), j = JSON.parse(b.subarray(20, 20 + b.readUInt32LE(12)));
    const tris = j.meshes.flatMap(m => m.primitives).reduce((s,p) => s + j.accessors[p.indices ?? p.attributes.POSITION].count/3, 0);
    console.log(n, Math.round(tris), 'triangles');
  }
  fs.mkdirSync(path.join(here,'../models'), {recursive: true}); // script files, so the board also works from disk
  for (const n of names) fs.writeFileSync(path.join(here,`../models/${n}.js`), `(window.M=window.M||{}).${n}="${fs.readFileSync(path.join(here,n+'.glb')).toString('base64')}";\n`);
}
(async () => {
  const prof = fs.mkdtempSync(path.join(os.tmpdir(), 'studio-'));
  const chrome = spawn('C:/Program Files/Google/Chrome/Application/chrome.exe', ['--headless=new','--enable-gpu','--use-angle=d3d11','--hide-scrollbars','--remote-debugging-port=0',`--user-data-dir=${prof}`,'about:blank']);
  try {
    const port = await new Promise((ok, no) => { chrome.stderr.on('data', d => { const m = /127\.0\.0\.1:(\d+)/.exec(d); if (m) ok(m[1]); }); setTimeout(no, 20000, Error('no devtools')).unref(); });
    const tab = (await (await fetch(`http://127.0.0.1:${port}/json`)).json()).find(t => t.type === 'page');
    const ws = new WebSocket(tab.webSocketDebuggerUrl); await new Promise(r => ws.onopen = r);
    let id = 0; const wait = {};
    ws.onmessage = e => { const m = JSON.parse(e.data);
      if (m.method === 'Runtime.exceptionThrown') console.log('page:', m.params.exceptionDetails.exception?.description?.slice(0,600));
      if (m.method === 'Runtime.consoleAPICalled') console.log('page:', m.params.args.map(a => a.value ?? a.description).join(' ').slice(0,300));
      wait[m.id]?.(m.result); };
    const send = (method, params={}) => new Promise(r => { wait[++id] = r; ws.send(JSON.stringify({id, method, params})); });
    await send('Runtime.enable');
    const q = process.argv.find(a => a.startsWith('?')) || '', p = new URLSearchParams(q), one = p.get('only'), plate = p.has('bare');
    await send('Emulation.setDeviceMetricsOverride', {width: one ? +p.get('w') || 1600 : 3204, height: one ? +p.get('h') || 1600 : 3204, deviceScaleFactor: 1, mobile: false});
    await send('Page.navigate', {url: require('url').pathToFileURL(path.join(here,'studio.html')).href + q});
    const t0 = Date.now();
    for (;;) {
      await new Promise(r => setTimeout(r, 2000));
      if ((await send('Runtime.evaluate', {expression: 'window.done===true'})).result.value) break;
      if (Date.now() - t0 > 560000) throw Error('render timeout');
    }
    const shot = await send('Page.captureScreenshot', plate ? {format: 'jpeg', quality: 92} : {format: 'png'});
    const file = plate ? `../renders/${one}.jpg` : 'studio.png';
    fs.mkdirSync(path.join(here,'../renders'), {recursive: true});
    fs.writeFileSync(path.join(here,file), Buffer.from(shot.data, 'base64'));
    console.log(file, ((Date.now()-t0)/1000).toFixed(0)+'s'); ws.close();
  } finally { chrome.kill(); }
})().catch(e => { console.log(e.message); process.exitCode = 1; });
