// node escuchar.mjs <sounds...> [-- "question"] (a.wav+b.wav: both at once, to choose): Gemini hears them and says in words what is there, as whoever makes them cannot. The key: GEMINI_API_KEY, or the file .gemini-key in the home folder (never in the repo). Each file goes to Google, which on the free tier may use it
import fs from 'node:fs'; import os from 'node:os'; import path from 'node:path';
const args = process.argv.slice(2), cut = args.indexOf('--'), files = cut < 0 ? args : args.slice(0, cut);
const ask = cut < 0 ? 'This is a candidate sound for the basic shot of a sci-fi video game: a small air-powered gun launching a metal ball. It should not sound pixelated or childish, and its impact should be modest, as it repeats four times a second. Describe what you actually hear, in order, then say what sounds wrong or synthetic and what to change. Be blunt and brief.' : args.slice(cut + 1).join(' ');
const stop = why => { console.error(why); process.exit(1); };
let key = process.env.GEMINI_API_KEY; try { key ||= fs.readFileSync(path.join(os.homedir(), '.gemini-key'), 'utf8'); } catch { } key = key?.replace(/^\uFEFF/, '').trim();
if (!files.length) stop('node escuchar.mjs <sounds...> [-- "question"]'); if (!key) stop('no key: put it in ' + path.join(os.homedir(), '.gemini-key'));
const KIND = { '.wav': 'audio/wav', '.mp3': 'audio/mp3', '.ogg': 'audio/ogg', '.opus': 'audio/ogg', '.flac': 'audio/flac' };
for (const f of files) {
  const heard = f.split('+').map(one => { const mime_type = KIND[path.extname(one).toLowerCase()]; if (!mime_type) stop('not a sound I know: ' + one); return { type: 'audio', data: fs.readFileSync(one).toString('base64'), mime_type }; });
  let res, body; for (let n = 0; n < 5; n++) { if (n) await new Promise(r => setTimeout(r, 13000)); res = await fetch('https://generativelanguage.googleapis.com/v1beta/interactions', { method: 'POST', headers: { 'Content-Type': 'application/json', 'x-goog-api-key': key }, body: JSON.stringify({ model: process.env.GEMINI_MODEL || 'gemini-3.8-flash', input: [{ type: 'text', text: ask }, ...heard] }) }); body = await res.text(); if (res.status !== 503 && res.status !== 429 || /per day/.test(body)) break; }      // busy: again in a while
  if (!res.ok) { console.error(`${path.basename(f)}: ${res.status}: ${body.slice(0, 600)}`); process.exitCode = 1; break; }
  const said = (JSON.parse(body).steps || []).filter(s => s.type === 'model_output').flatMap(s => s.content || []).map(c => c.text).filter(Boolean).join('\n');
  console.log(`== ${f.split('+').map(o => path.basename(o)).join(' + ')}\n${said || 'no words in the answer: ' + body.slice(0, 600)}\n`);
}
