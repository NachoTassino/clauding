// node build-font.js -> nullspeed-dot.ttf (Regular) and nullspeed-dot-bold.ttf
// Dot-matrix type on a 5x9 grid: every lit cell is a round dot, wider than the pitch so strokes fuse into beads.
const fs = require('fs'), path = require('path'), assert = require('assert');

const G = `
A .###. #...# #...# #...# ##### #...# #...# #...# #...#
B ####. #...# #...# #...# ####. #...# #...# #...# ####.
C .###. #...# #.... #.... #.... #.... #.... #...# .###.
D ####. #...# #...# #...# #...# #...# #...# #...# ####.
E ##### #.... #.... #.... ####. #.... #.... #.... #####
F ##### #.... #.... #.... ####. #.... #.... #.... #....
G .###. #...# #.... #.... #.### #...# #...# #...# .###.
H #...# #...# #...# #...# ##### #...# #...# #...# #...#
I .###. ..#.. ..#.. ..#.. ..#.. ..#.. ..#.. ..#.. .###.
J ..### ...#. ...#. ...#. ...#. ...#. #..#. #..#. .##..
K #...# #...# #..#. #.#.. ##... #.#.. #..#. #...# #...#
L #.... #.... #.... #.... #.... #.... #.... #.... #####
M #...# ##.## #.#.# #.#.# #...# #...# #...# #...# #...#
N #...# #...# ##..# ##..# #.#.# #..## #..## #...# #...#
O .###. #...# #...# #...# #...# #...# #...# #...# .###.
P ####. #...# #...# #...# ####. #.... #.... #.... #....
Q .###. #...# #...# #...# #...# #...# #.#.# #..#. .##.#
R ####. #...# #...# #...# ####. #.#.. #..#. #...# #...#
S .###. #...# #.... #.... .###. ....# ....# #...# .###.
T ##### ..#.. ..#.. ..#.. ..#.. ..#.. ..#.. ..#.. ..#..
U #...# #...# #...# #...# #...# #...# #...# #...# .###.
V #...# #...# #...# #...# #...# #...# .#.#. .#.#. ..#..
W #...# #...# #...# #...# #...# #.#.# #.#.# ##.## #...#
X #...# #...# .#.#. .#.#. ..#.. .#.#. .#.#. #...# #...#
Y #...# #...# #...# .#.#. ..#.. ..#.. ..#.. ..#.. ..#..
Z ##### ....# ....# ...#. ..#.. .#... #.... #.... #####
0 .###. #...# #...# #..## #.#.# ##..# #...# #...# .###.
1 ..#.. .##.. #.#.. ..#.. ..#.. ..#.. ..#.. ..#.. #####
2 .###. #...# ....# ....# ...#. ..#.. .#... #.... #####
3 .###. #...# ....# ....# ..##. ....# ....# #...# .###.
4 ...#. ..##. ..##. .#.#. .#.#. #..#. ##### ...#. ...#.
5 ##### #.... #.... ####. ....# ....# ....# #...# .###.
6 .###. #...# #.... #.... ####. #...# #...# #...# .###.
7 ##### ....# ....# ...#. ...#. ..#.. ..#.. ..#.. ..#..
8 .###. #...# #...# #...# .###. #...# #...# #...# .###.
9 .###. #...# #...# #...# .#### ....# ....# #...# .###.
. ..... ..... ..... ..... ..... ..... ..... ..... ..#..
, ..... ..... ..... ..... ..... ..... ..... ..#.. .#...
: ..... ..... ..#.. ..... ..... ..... ..#.. ..... .....
; ..... ..... ..#.. ..... ..... ..... ..#.. ..#.. .#...
! ..#.. ..#.. ..#.. ..#.. ..#.. ..#.. ..... ..... ..#..
? .###. #...# ....# ....# ...#. ..#.. ..#.. ..... ..#..
- ..... ..... ..... ..... .###. ..... ..... ..... .....
– ..... ..... ..... ..... ##### ..... ..... ..... .....
— ..... ..... ..... ..... ##### ..... ..... ..... .....
_ ..... ..... ..... ..... ..... ..... ..... ..... #####
+ ..... ..... ..#.. ..#.. ##### ..#.. ..#.. ..... .....
= ..... ..... ..... ##### ..... ##### ..... ..... .....
/ ....# ....# ...#. ...#. ..#.. .#... .#... #.... #....
' ..#.. ..#.. ..... ..... ..... ..... ..... ..... .....
" .#.#. .#.#. ..... ..... ..... ..... ..... ..... .....
( ...#. ..#.. .#... .#... .#... .#... .#... ..#.. ...#.
) .#... ..#.. ...#. ...#. ...#. ...#. ...#. ..#.. .#...
* ..... ..#.. #.#.# .###. #.#.# ..#.. ..... ..... .....
# ..... .#.#. ##### .#.#. .#.#. .#.#. ##### .#.#. .....
% ##..# ##..# ...#. ...#. ..#.. .#... .#... #..## #..##
& .##.. #..#. #..#. .##.. .#... #.#.# #..#. #..#. .##.#
· ..... ..... ..... ..... ..#.. ..... ..... ..... .....
▸ ..... #.... ##... ###.. ####. ###.. ##... #.... .....
`.trim().split('\n').map(l => { const [ch, ...rows] = l.split(' '); return [ch, rows]; });

for (const [ch, rows] of G) assert(rows.length === 9 && rows.every(r => /^[.#]{5}$/.test(r)), 'bad glyph ' + ch);
assert.strictEqual(new Set(G.map(g => g[0])).size, G.length, 'duplicate glyph');

const UPM = 1000, P = 80, R = 52, ADV = 560, X0 = 120, ASC = 900, DESC = -200;
const be = (...f) => Buffer.concat(f.map(([n, v]) => { const b = Buffer.alloc(n); n === 4 ? b.writeUInt32BE(v >>> 0) : b.writeUInt16BE(v & 0xffff); return b; }));
const u16 = v => [2, v], u32 = v => [4, v];

function font(style, offsets) {
  const bold = style === 'Bold';
  // 8 off-curve points per dot: TrueType implies the on-curve midpoints, giving a clockwise circle
  const circle = (cx, cy) => Array.from({length: 8}, (_, k) => {
    const a = -(k + .5) * Math.PI / 4, d = R / Math.cos(Math.PI / 8);
    return [Math.round(cx + d * Math.cos(a)), Math.round(cy + d * Math.sin(a))];
  });
  const glyph = rows => {
    const dots = [];
    rows.forEach((r, j) => [...r].forEach((c, i) => c === '#' && offsets.forEach(o => dots.push(circle(X0 + i * P + o, R + (8 - j) * P)))));
    if (!dots.length) return {buf: Buffer.alloc(0), pts: 0, n: 0, box: [0, 0, 0, 0]};
    const pts = dots.flat(), xs = pts.map(p => p[0]), ys = pts.map(p => p[1]);
    const box = [Math.min(...xs), Math.min(...ys), Math.max(...xs), Math.max(...ys)];
    let px = 0, py = 0;
    const dx = pts.map(p => { const d = p[0] - px; px = p[0]; return u16(d); }), dy = pts.map(p => { const d = p[1] - py; py = p[1]; return u16(d); });
    let buf = Buffer.concat([be(u16(dots.length), ...box.map(u16), ...dots.map((_, i) => u16(i * 8 + 7)), u16(0)),
      Buffer.from(pts.map((_, i) => i ? 0 : 0x40)), be(...dx, ...dy)]);
    if (buf.length % 4) buf = Buffer.concat([buf, Buffer.alloc(4 - buf.length % 4)]);
    return {buf, pts: pts.length, n: dots.length, box};
  };

  const blank = Array(9).fill('.....');
  const notdef = ['#####', ...Array(7).fill('#...#'), '#####'];
  const glyphs = [glyph(notdef), glyph(blank), ...G.map(g => glyph(g[1]))];
  const map = new Map([[32, 1], [160, 1]]);
  G.forEach(([ch], i) => { map.set(ch.codePointAt(0), i + 2); map.set(ch.toLowerCase().codePointAt(0), i + 2); });
  map.set(0x2019, map.get(39)); map.set(0x00d7, map.get(88));

  // cmap format 4, one segment per code point
  const codes = [...map.keys()].sort((a, b) => a - b), seg = codes.length + 1, es = Math.floor(Math.log2(seg));
  const sub = be(u16(4), u16(16 + seg * 8), u16(0), u16(seg * 2), u16(2 * 2 ** es), u16(es), u16(seg * 2 - 2 * 2 ** es),
    ...codes.map(u16), u16(0xffff), u16(0), ...codes.map(u16), u16(0xffff),
    ...codes.map(c => u16(map.get(c) - c)), u16(1), ...Array(seg).fill(u16(0)));
  const cmap = Buffer.concat([be(u16(0), u16(1), u16(3), u16(1), u32(12)), sub]);

  const family = 'Nullspeed Dot';
  const names = [[1, family], [2, style], [3, `${family} ${style} 1.0`], [4, `${family} ${style}`], [5, 'Version 1.0'], [6, `NullspeedDot-${style}`]];
  let off = 0;
  const strs = names.map(([, s]) => Buffer.from(s, 'utf16le').swap16());
  const name = Buffer.concat([be(u16(0), u16(names.length), u16(6 + names.length * 12),
    ...names.flatMap(([id], i) => { const rec = [u16(3), u16(1), u16(0x409), u16(id), u16(strs[i].length), u16(off)]; off += strs[i].length; return rec; })), ...strs]);

  const xMax = Math.max(...glyphs.map(g => g.box[2])), yMax = Math.max(...glyphs.map(g => g.box[3]));
  let at = 0;
  const loca = be(...glyphs.map(g => { const v = u32(at); at += g.buf.length; return v; }), u32(at));
  const tables = {
    'OS/2': be(u16(4), u16(ADV), u16(bold ? 700 : 400), u16(5), u16(0),
      ...[650, 600, 0, 75, 650, 600, 0, 350, 50, 300, 0].map(u16), ...Array(5).fill(u16(0)), ...Array(4).fill(u32(0)), u32(0x4e4c5344),
      u16(bold ? 0x20 : 0x40), u16(32), u16(0x25b8), u16(ASC), u16(DESC), u16(0), u16(ASC), u16(-DESC), u32(1), u32(0),
      u16(744), u16(744), u16(0), u16(32), u16(0)),
    cmap, glyf: Buffer.concat(glyphs.map(g => g.buf)),
    head: be(u32(0x10000), u32(0x10000), u32(0), u32(0x5f0f3cf5), u16(3), u16(UPM), u32(0), u32(0), u32(0), u32(0),
      u16(0), u16(0), u16(xMax), u16(yMax), u16(bold ? 1 : 0), u16(8), u16(2), u16(1), u16(0)),
    hhea: be(u32(0x10000), u16(ASC), u16(DESC), u16(0), u16(ADV), u16(0), u16(0), u16(xMax), u16(1), u16(0), u16(0),
      u16(0), u16(0), u16(0), u16(0), u16(0), u16(glyphs.length)),
    hmtx: be(...glyphs.flatMap(g => [u16(ADV), u16(g.box[0])])),
    loca,
    maxp: be(u32(0x10000), u16(glyphs.length), u16(Math.max(...glyphs.map(g => g.pts))), u16(Math.max(...glyphs.map(g => g.n))),
      u16(0), u16(0), u16(2), ...Array(8).fill(u16(0))),
    name,
    post: be(u32(0x30000), u32(0), u16(-100), u16(50), u32(1), u32(0), u32(0), u32(0), u32(0)),
  };
  const pad = b => Buffer.concat([b, Buffer.alloc((4 - b.length % 4) % 4)]);
  const sum = b => { const p = pad(b); let s = 0; for (let i = 0; i < p.length; i += 4) s = (s + p.readUInt32BE(i)) >>> 0; return s; };
  const tags = Object.keys(tables).sort(), n = tags.length, e = Math.floor(Math.log2(n));
  let pos = 12 + n * 16, headAt;
  const dir = tags.map(t => { const b = tables[t]; if (t === 'head') headAt = pos;
    const rec = Buffer.concat([Buffer.from(t), be(u32(sum(b)), u32(pos), u32(b.length))]); pos += pad(b).length; return rec; });
  const out = Buffer.concat([be(u32(0x10000), u16(n), u16(16 * 2 ** e), u16(e), u16(16 * (n - 2 ** e))), ...dir, ...tags.map(t => pad(tables[t]))]);
  out.writeUInt32BE((0xb1b0afba - sum(out)) >>> 0, headAt + 8);
  return out;
}

fs.writeFileSync(path.join(__dirname, 'nullspeed-dot.ttf'), font('Regular', [0]));
// Bold: each cell is a pair of dots, so every stroke reads as a cluster
fs.writeFileSync(path.join(__dirname, 'nullspeed-dot-bold.ttf'), font('Bold', [-22, 22]));
// same fonts inlined as data URIs, so pages opened straight from disk can load them
const face = (file, weight) => `@font-face{font-family:'Nullspeed Dot';font-weight:${weight};src:url(data:font/ttf;base64,${fs.readFileSync(path.join(__dirname, file)).toString('base64')}) format('truetype')}\n`;
fs.writeFileSync(path.join(__dirname, 'nullspeed-dot.css'), face('nullspeed-dot.ttf', 400) + face('nullspeed-dot-bold.ttf', 700));
console.log('ok', G.length, 'drawn glyphs, 2 weights');
