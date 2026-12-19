// node build-wide.js -> nullspeed-wide.ttf + .css : an original heavy extended grotesque, drawn from rectangles and superellipse arcs.
const fs = require('fs'), path = require('path'), assert = require('assert');
const ttf = require('./ttf.js');

const V = 175, H = 145, v = 165, h = 122; // stem / bar weight: capitals, lowercase
const area = p => p.reduce((s, [x, y], i) => { const [a, b] = p[(i + 1) % p.length]; return s + x * b - a * y; }, 0);
// solids run clockwise, counters counter-clockwise, so overlapping parts simply merge
const orient = (p, hole) => (area(p) > 0) === hole ? p : [...p].reverse();
const solid = p => [orient(p, false)];
const rect = (x0, y0, x1, y1) => solid([[x0, y0], [x0, y1], [x1, y1], [x1, y0]]);
const se = (x0, y0, x1, y1, a0, a1) => {
  const n = Math.max(6, Math.ceil(Math.abs(a1 - a0) / 4)), rx = (x1 - x0) / 2, ry = (y1 - y0) / 2;
  const f = t => Math.sign(t) * Math.abs(t) ** .78; // squarer than an ellipse
  return Array.from({length: n + 1}, (_, i) => { const a = (a0 + (a1 - a0) * i / n) * Math.PI / 180;
    return [x0 + rx + rx * f(Math.cos(a)), y0 + ry + ry * f(Math.sin(a))]; });
};
// an arc end is an angle (radial cut) or right(y) / left(y): a flat horizontal cut at height y
const angleAt = (y, y0, y1) => { const t = Math.max(-1, Math.min(1, (2 * y - y0 - y1) / (y1 - y0))); return Math.asin(Math.sign(t) * Math.abs(t) ** (1 / .78)) * 180 / Math.PI; };
const right = (y, turns = 0) => (y0, y1) => turns + angleAt(y, y0, y1);
const left = (y, turns = 0) => (y0, y1) => turns + 180 - angleAt(y, y0, y1);
const arc = (x0, y0, x1, y1, a0, a1, tv = V, th = H) => {
  const at = (a, lo, hi) => typeof a === 'function' ? a(lo, hi) : a;
  return solid([...se(x0, y0, x1, y1, at(a0, y0, y1), at(a1, y0, y1)),
    ...se(x0 + tv, y0 + th, x1 - tv, y1 - th, at(a1, y0 + th, y1 - th), at(a0, y0 + th, y1 - th))]);
};
const ring = (x0, y0, x1, y1, tv = V, th = H) => [orient(se(x0, y0, x1, y1, 0, 360).slice(1), false), orient(se(x0 + tv, y0 + th, x1 - tv, y1 - th, 0, 360).slice(1), true)];
// flat left edge, round right side
const bowl = (x0, y0, x1, y1, rx) => {
  const side = (a, b, c, d, r) => [[a, b], ...se(c - 2 * r, b, c, d, -90, 90), [a, d]];
  return [orient(side(x0, y0, x1, y1, rx), false), orient(side(x0 + V, y0 + H, x1 - V, y1 - H, Math.max(60, rx - V * .7)), true)];
};
const flipX = (w, parts) => parts.map(p => p.map(([x, y]) => [w - x, y]).reverse());
const turn = (w, ht, parts) => parts.map(p => p.map(([x, y]) => [w - x, ht - y]));

const G = {}; // char -> [width, contours, sidebearing]
const g = (ch, w, parts, sb = 45) => G[ch] = [w, parts.flat(1), sb && sb + 10]; // +10 keeps neighbours apart

// capitals
g('A', 900, [solid([[0,0],[325,700],[575,700],[900,0],[705,0],[643,140],[257,140],[195,0]]).concat([orient([[325,285],[575,285],[450,570]], true)])], 12);
g('B', 790, [bowl(0, 290, 755, 700, 270), bowl(0, 0, 790, 290 + H, 290)]);
g('C', 850, [arc(0, -10, 850, 710, right(430), right(270, 360))], 35);
g('D', 830, [bowl(0, 0, 830, 700, 400)]);
g('E', 660, [rect(0,0,V,700), rect(0,700-H,645,700), rect(0,282,605,420), rect(0,0,660,H)]);
g('F', 640, [rect(0,0,V,700), rect(0,700-H,640,700), rect(0,262,590,400)], 40);
g('G', 880, [arc(0, -10, 880, 710, right(475), right(330, 360)), rect(455, 260, 880, 390), rect(880 - V, -10, 880, 390)], 35);
g('H', 840, [rect(0,0,V,700), rect(840-V,0,840,700), rect(0,280,840,425)]);
g('I', 500, [rect(163,0,337,700), rect(0,0,500,H), rect(0,700-H,500,700)], 62);
g('J', 650, [rect(650-V,250,650,700), arc(0,-10,650,520,180,360)], 55);
g('K', 850, [rect(0,0,V,700), solid([[130,245],[580,700],[815,700],[260,135]]), solid([[270,345],[410,480],[850,0],[620,0]])], 25);
g('L', 630, [rect(0,0,V,700), rect(0,0,630,H)], 35);
g('M', 1020, [rect(0,0,V,700), rect(1020-V,0,1020,700), solid([[0,700],[220,700],[510,285],[800,700],[1020,700],[605,140],[415,140]])]);
g('N', 850, [rect(0,0,V,700), rect(850-V,0,850,700), solid([[0,700],[225,700],[850,0],[625,0]])]);
g('O', 920, [ring(0, -10, 920, 710)], 35);
g('P', 760, [rect(0,0,V,700), bowl(0, 235, 760, 700, 290)]);
g('Q', 920, [ring(0, -10, 920, 710), solid([[480,235],[690,235],[935,-30],[720,-30]])], 35);
g('R', 800, [rect(0,0,V,700), bowl(0, 260, 775, 700, 270), solid([[370,320],[575,320],[800,0],[590,0]])]);
g('S', 780, [arc(10,277,770,710,right(500),270), arc(0,-10,780,423,left(200,-360),90)], 35);
g('T', 730, [rect(0,700-H,730,700), rect(277,0,453,700)], 15);
g('U', 830, [rect(0,295,V,700), rect(830-V,295,830,700), arc(0,-10,830,600,180,360)]);
g('V', 890, [solid([[0,700],[210,700],[445,180],[680,700],[890,700],[560,0],[330,0]])], 8);
g('W', 1230, [solid([[0,700],[195,700],[355,205],[515,700],[715,700],[875,205],[1035,700],[1230,700],[990,0],[770,0],[615,460],[460,0],[240,0]])], 8);
g('X', 850, [solid([[0,0],[225,0],[840,700],[615,700]]), solid([[625,0],[850,0],[235,700],[10,700]])], 12);
g('Y', 860, [solid([[0,700],[230,700],[430,420],[630,700],[860,700],[518,265],[518,0],[342,0],[342,265]])], 8);
g('Z', 730, [rect(10,700-H,720,700), rect(0,0,730,H), solid([[0,0],[250,0],[720,700],[470,700]])], 30);

// figures
g('0', 730, [ring(0,-10,730,710)], 35);
g('1', 520, [solid([[0,575],[215,700],[390,700],[390,0],[215,0],[215,525],[0,425]]), rect(80,0,520,H)], 40);
g('2', 710, [arc(10,270,710,710,0,left(500)), solid([[0,0],[235,0],[710,420],[710,492],[535,492],[535,470],[0,95]]), rect(0,0,710,H)], 35);
const three = [arc(20,278,700,710,-90,left(500)), arc(0,-10,720,423,left(200,-360),90), rect(230,278,375,423)];
g('3', 720, three, 30);
g('4', 750, [rect(480,0,655,700), rect(0,140,750,280), solid([[0,280],[420,700],[655,700],[235,280]])], 30);
g('5', 720, [rect(55,700-H,675,700), solid([[55,700],[230,700],[215,330],[40,330]]), arc(0,-10,720,480,left(200,-360),142)], 35);
const six = [ring(0,-10,720,455), arc(0,-10,720,710,right(500),180), rect(0,220,V,355)];
g('6', 720, six, 35);
g('7', 700, [rect(0,700-H,700,700), solid([[180,0],[405,0],[700,590],[700,700],[510,700]])], 25);
g('8', 730, [ring(30,325,700,710,V-10,125), ring(0,-10,730,430,V,125)], 35);
g('9', 720, turn(720, 700, six.flat(1)).map(c => [c]), 35);

// lowercase
const bw = 630;
g('o', 630, [ring(0,-10,630,540,v,h)], 30);
g('c', 600, [arc(0,-10,600,540,right(335),right(195,360),v,h)], 30);
g('e', 620, [arc(0,-10,620,540,0,right(145,360),v,h), rect(60,212,618,320)], 30);
g('a', 600, [arc(25,230,600,540,0,left(400),v,h), rect(600-v,0,600,390), ring(0,-10,570,350,v,108)], 30);
const b = [rect(0,0,v,750), ring(0,-10,bw,540,v,h)];
g('b', bw, b, 40);
g('d', bw, b.map(p => flipX(bw, p)), 40);
const p = [rect(0,-200,v,530), ring(0,-10,bw,540,v,h)];
g('p', bw, p, 40);
g('q', bw, p.map(c => flipX(bw, c)), 40);
g('n', 610, [rect(0,0,v,530), arc(0,100,610,540,0,180,v,h), rect(610-v,0,610,320)]);
g('h', 610, [rect(0,0,v,750), arc(0,100,610,540,0,180,v,h), rect(610-v,0,610,320)]);
g('m', 900, [rect(0,0,v,530), arc(0,100,532,540,0,180,v,h), rect(367,0,532,320), arc(367,100,900,540,0,180,v,h), rect(900-v,0,900,320)]);
g('r', 440, [rect(0,0,v,530), arc(0,100,560,540,right(400),180,v,h)], 40);
g('u', 610, [rect(0,210,v,530), rect(610-v,0,610,530), arc(0,-10,610,430,180,360,v,h)]);
g('f', 430, [rect(75,0,75+v,640), arc(75,520,485,760,55,180,v,h), rect(0,408,400,530)], 20);
g('t', 440, [rect(75,135,75+v,660), arc(75,-10,495,290,180,298,v,h), rect(0,408,410,530)], 20);
g('g', 630, [ring(0,-10,630,540,v,h), rect(630-v,-45,630,530), arc(35,-215,630,120,left(-75),360,v,h)], 35);
g('i', v, [rect(0,0,v,530), rect(0,600,v,750)], 50);
g('j', 310, [rect(145,-45,310,530), arc(-90,-215,310,120,245,360,v,h), rect(145,600,310,750)], 30);
g('l', v, [rect(0,0,v,750)], 50);
g('k', 630, [rect(0,0,v,750), solid([[130,175],[400,530],[610,530],[250,95]]), solid([[220,270],[345,385],[630,0],[425,0]])], 30);
g('s', 580, [arc(10,208,570,540,right(385),270,v,h), arc(0,-10,580,330,left(145,-360),90,v,h)], 30);
g('v', 670, [solid([[0,530],[195,530],[335,145],[475,530],[670,530],[440,0],[230,0]])], 10);
g('w', 940, [solid([[0,530],[175,530],[275,165],[390,530],[550,530],[665,165],[765,530],[940,530],[760,0],[585,0],[470,345],[355,0],[180,0]])], 10);
g('x', 640, [solid([[0,0],[205,0],[630,530],[425,530]]), solid([[435,0],[640,0],[215,530],[10,530]])], 15);
g('y', 670, [solid([[0,530],[195,530],[435,0],[240,0]]), solid([[475,530],[670,530],[365,-200],[170,-200]])], 10);
g('z', 560, [rect(5,530-h,555,530), rect(0,0,560,h), solid([[0,0],[225,0],[550,530],[325,530]])], 30);

// punctuation and symbols
const dot = (x, y) => rect(x, y, x + 170, y + 155);
const comma = (x, y) => solid([[x,y+155],[x+170,y+155],[x+170,y+25],[x+90,y-120],[x,y-120],[x+55,y],[x,y]]);
g('.', 170, [dot(0,0)]);
g(',', 170, [comma(0,0)]);
g(':', 170, [dot(0,0), dot(0,375)]);
g(';', 170, [comma(0,0), dot(0,375)]);
g('!', 170, [solid([[0,700],[175,700],[150,215],[25,215]]), dot(0,0)], 55);
g('?', 560, [arc(0,330,560,710,-90,left(540)), rect(195,215,370,420), dot(197,0)], 30);
g("'", 140, [rect(0,455,140,700)], 45);
g('"', 360, [rect(0,455,140,700), rect(220,455,360,700)], 45);
g('-', 320, [rect(0,255,320,385)]);
g('–', 560, [rect(0,255,560,385)], 30);
g('—', 900, [rect(0,255,900,385)], 30);
g('_', 600, [rect(0,-140,600,-20)], 0);
g('·', 170, [dot(0,270)]);
g('/', 460, [solid([[0,-60],[175,-60],[460,750],[285,750]])], 10);
g('\\', 460, [solid([[285,-60],[460,-60],[175,750],[0,750]])], 10);
g('(', 250, [arc(0,-160,520,800,122,238,145,110)], 30);
g(')', 250, [flipX(250, arc(0,-160,520,800,122,238,145,110))], 30);
g('[', 270, [rect(0,-100,150,750), rect(0,640,270,750), rect(0,-100,270,10)], 40);
g(']', 270, [rect(120,-100,270,750), rect(0,640,270,750), rect(0,-100,270,10)], 40);
g('+', 500, [rect(0,255,500,385), rect(185,70,315,570)]);
g('=', 500, [rect(0,160,500,285), rect(0,375,500,500)]);
g('×', 440, [solid([[0,200],[310,510],[440,510],[440,450],[130,140],[0,140]]), solid([[0,450],[0,510],[130,510],[440,200],[440,140],[310,140]])]);
g('*', 420, [rect(150,350,270,700), solid([[0,465],[40,585],[420,510],[380,390]]), solid([[0,510],[380,585],[420,465],[40,390]])]);
g('#', 720, [rect(0,160,720,280), rect(0,420,720,540), solid([[110,0],[240,0],[360,700],[230,700]]), solid([[360,0],[490,0],[610,700],[480,700]])], 30);
g('%', 920, [ring(0,350,390,710,115,95), ring(530,-10,920,350,115,95), solid([[180,0],[350,0],[740,700],[570,700]])], 30);
g('&', 770, [ring(80,360,540,710,150,115), ring(0,-10,630,440,V,130), solid([[175,380],[385,400],[770,0],[545,0]])], 30);
g('▸', 520, [solid([[0,60],[0,640],[520,350]])], 40);

const notdef = ring(0, 0, 600, 700, 100, 100);
const glyph = (contours, sb, cps, w) => ({cps, adv: w + 2 * sb,
  contours: contours.map(c => c.map(([x, y]) => ({x: Math.round(x + sb), y: Math.round(y), on: true})))});
const glyphs = [glyph(notdef, 50, [], 600), glyph([], 0, [32, 160], 270), ...Object.entries(G).map(([ch, [w, contours, sb]]) => {
  const cps = [ch.codePointAt(0)]; if (ch === "'") cps.push(0x2018, 0x2019); if (ch === '"') cps.push(0x201c, 0x201d);
  return glyph(contours, sb, cps, w);
})];
for (const c of 'ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789') assert(G[c], 'missing ' + c);
assert(glyphs.every(q => q.contours.every(c => c.every(pt => Number.isFinite(pt.x) && Number.isFinite(pt.y)))), 'bad coordinate');

const file = ttf({family: 'Nullspeed Wide', style: 'Regular', weight: 900, glyphs, asc: 920, desc: -250, capHeight: 700, xHeight: 530});
fs.writeFileSync(path.join(__dirname, 'nullspeed-wide.ttf'), file);
// inlined as a data URI so pages opened straight from disk can load it
fs.writeFileSync(path.join(__dirname, 'nullspeed-wide.css'), `@font-face{font-family:'Nullspeed Wide';font-weight:100 900;src:url(data:font/ttf;base64,${file.toString('base64')}) format('truetype')}\n`);
console.log('ok', glyphs.length, 'glyphs');
