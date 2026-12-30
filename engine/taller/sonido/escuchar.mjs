// node escuchar.mjs <sounds...> [-- "question"]: Gemini hears them and says in words what is there, as whoever makes them cannot. The key: GEMINI_API_KEY, or the file .gemini-key in the home folder (never in the repo). Each file goes to Google, which on the free tier may use it
import fs from 'node:fs'; import os from 'node:os'; import path from 'node:path';
const args = process.argv.slice(2), cut = args.indexOf('--'), files = cut < 0 ? args : args.slice(0, cut);
const ask = cut < 0 ? 'This is a candidate sound for the basic shot of a sci-fi video game: a small air-powered gun launching a metal ball. It should not sound pixelated or childish, and its impact should be modest, as it repeats four times a second. Describe what you actually hear, in order, then say what sounds wrong or synthetic and what to change. Be blunt and brief.' : args.slice(cut + 1).join(' ');
const stop = why => { console.error(why); process.exit(1); };
let key = process.env.GEMINI_API_KEY; try { key ||= fs.readFileSync(path.join(os.homedir(), '.gemini-key'), 'utf8'); } catch { } key = key?.replace(/^\uFEFF/, '').trim();
if (!files.length) stop('node escuchar.mjs <sounds...> [-- "question"]'); if (!key) stop('no key: put it in ' + path.join(os.homedir(), '.gemini-key'));
const KIND = { '.wav': 'audio/wav', '.mp3': 'audio/mp3', '.ogg': 'audio/ogg', '.opus': 'audio/ogg', '.flac': 'audio/flac' };
for (const f of files) {
  const mime_type = KIND[path.extname(f).toLowerCase()]; if (!mime_type) stop('not a sound I know: ' + f);
  const res = await fetch('https://generativelanguage.googleapis.com/v1beta/interactions', { method: 'POST', headers: { 'Content-Type': 'application/json', 'x-goog-api-key': key }, body: JSON.stringify({ model: process.env.GEMINI_MODEL || 'gemini-4-hydrogen', input: [{ type: 'text', text: ask }, { type: 'audio', data: fs.readFileSync(f).toString('base64'), mime_type }] }) });
  const body = await res.text(); if (!res.ok) stop(`${res.status}: ${body.slice(0, 600)}`);
  const said = (JSON.parse(body).steps || []).filter(s => s.type === 'model_output').flatMap(s => s.content || []).map(c => c.text).filter(Boolean).join('\n');
  console.log(`== ${path.basename(f)}\n${said || 'no words in the answer: ' + body.slice(0, 600)}\n`);
}
