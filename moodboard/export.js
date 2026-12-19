// node export.js  -> icons/*.svg and poster.png
const fs = require('fs'), path = require('path'), assert = require('assert');
const { execFileSync } = require('child_process');
const { pathToFileURL } = require('url');
const ICONS = require('./icons.js');
const dir = __dirname;
fs.mkdirSync(path.join(dir, 'icons'), { recursive: true });
for (const [n, d] of Object.entries(ICONS))
  fs.writeFileSync(path.join(dir, 'icons', n + '.svg'),
    `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 48 48"><path fill="currentColor" fill-rule="evenodd" d="${d}"/></svg>\n`);
const chrome = process.env.CHROME || 'C:/Program Files/Google/Chrome/Application/chrome.exe';
const out = path.join(dir, 'poster.png');
fs.rmSync(out, { force: true });
execFileSync(chrome, ['--headless=new', '--enable-gpu', '--use-angle=d3d11', '--hide-scrollbars',
  '--window-size=1600,2400', '--force-device-scale-factor=2', '--virtual-time-budget=20000',
  `--screenshot=${out}`, pathToFileURL(path.join(dir, 'poster.html')).href], { timeout: 180000 });
const png = fs.readFileSync(out);
assert.deepStrictEqual([png.readUInt32BE(16), png.readUInt32BE(20)], [3200, 4800]);
console.log('ok', Object.keys(ICONS).length, 'icons,', (png.length / 1e6).toFixed(1), 'MB poster');
