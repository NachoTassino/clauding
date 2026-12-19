// node build-font.js -> nullspeed-dot.ttf (Regular) and nullspeed-dot-bold.ttf
// Dot-matrix type on a 5x9 grid: every lit cell is a round dot, wider than the pitch so strokes fuse into beads.
const fs = require('fs'), path = require('path'), assert = require('assert');
const ttf = require('./ttf.js');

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

const P = 80, R = 52, ADV = 560, X0 = 120, ASC = 900, DESC = -200;
// 8 off-curve points per dot: TrueType implies the on-curve midpoints, giving a clockwise circle
const circle = (cx, cy) => Array.from({length: 8}, (_, k) => {
  const a = -(k + .5) * Math.PI / 4, d = R / Math.cos(Math.PI / 8);
  return {x: Math.round(cx + d * Math.cos(a)), y: Math.round(cy + d * Math.sin(a)), on: false};
});
function font(style, offsets) {
  const dots = rows => rows.flatMap((r, j) => [...r].flatMap((c, i) => c === '#' ? offsets.map(o => circle(X0 + i * P + o, R + (8 - j) * P)) : []));
  const notdef = ['#####', ...Array(7).fill('#...#'), '#####'];
  const glyphs = [{contours: dots(notdef)}, {cps: [32, 160], contours: []}, ...G.map(([ch, rows]) => {
    const cps = [...new Set([ch.codePointAt(0), ch.toLowerCase().codePointAt(0)])];
    if (ch === "'") cps.push(0x2019); if (ch === 'X') cps.push(0x00d7);
    return {cps, contours: dots(rows)};
  })].map(g => ({...g, adv: ADV}));
  return ttf({family: 'Nullspeed Dot', style, weight: style === 'Bold' ? 700 : 400, glyphs, asc: ASC, desc: DESC, capHeight: 744, xHeight: 744, mono: true});
}

fs.writeFileSync(path.join(__dirname, 'nullspeed-dot.ttf'), font('Regular', [0]));
// Bold: each cell is a pair of dots, so every stroke reads as a cluster
fs.writeFileSync(path.join(__dirname, 'nullspeed-dot-bold.ttf'), font('Bold', [-22, 22]));
// same fonts inlined as data URIs, so pages opened straight from disk can load them
const face = (file, weight) => `@font-face{font-family:'Nullspeed Dot';font-weight:${weight};src:url(data:font/ttf;base64,${fs.readFileSync(path.join(__dirname, file)).toString('base64')}) format('truetype')}\n`;
fs.writeFileSync(path.join(__dirname, 'nullspeed-dot.css'), face('nullspeed-dot.ttf', 400) + face('nullspeed-dot-bold.ttf', 700));
console.log('ok', G.length, 'drawn glyphs, 2 weights');
