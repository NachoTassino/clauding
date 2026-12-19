// Minimal TrueType writer. glyphs[0] is .notdef; each is {cps: [codepoints], adv, contours: [[{x, y, on}]]}.
const be = (...f) => Buffer.concat(f.map(([n, v]) => { const b = Buffer.alloc(n); n === 4 ? b.writeUInt32BE(v >>> 0) : b.writeUInt16BE(v & 0xffff); return b; }));
const u16 = v => [2, v], u32 = v => [4, v];
const pad = b => Buffer.concat([b, Buffer.alloc((4 - b.length % 4) % 4)]);
const sum = b => { const p = pad(b); let s = 0; for (let i = 0; i < p.length; i += 4) s = (s + p.readUInt32BE(i)) >>> 0; return s; };

function glyph(contours) {
  if (!contours.length) return {buf: Buffer.alloc(0), pts: 0, n: 0, box: [0, 0, 0, 0]};
  const pts = contours.flat(), xs = pts.map(p => p.x), ys = pts.map(p => p.y);
  const box = [Math.min(...xs), Math.min(...ys), Math.max(...xs), Math.max(...ys)];
  let px = 0, py = 0, end = -1;
  const dx = pts.map(p => { const d = p.x - px; px = p.x; return u16(d); }), dy = pts.map(p => { const d = p.y - py; py = p.y; return u16(d); });
  const buf = pad(Buffer.concat([be(u16(contours.length), ...box.map(u16), ...contours.map(c => u16(end += c.length)), u16(0)),
    Buffer.from(pts.map((p, i) => (p.on ? 1 : 0) | (i ? 0 : 0x40))), be(...dx, ...dy)]));
  return {buf, pts: pts.length, n: contours.length, box};
}

module.exports = function ttf({family, style, weight, glyphs: defs, asc, desc, capHeight, xHeight, mono}) {
  const bold = style === 'Bold';
  const glyphs = defs.map(d => ({...glyph(d.contours), adv: d.adv}));
  const map = new Map(defs.flatMap((d, i) => (d.cps || []).map(c => [c, i])));

  // cmap format 4, one segment per code point
  const codes = [...map.keys()].sort((a, b) => a - b), seg = codes.length + 1, es = Math.floor(Math.log2(seg));
  const sub = be(u16(4), u16(16 + seg * 8), u16(0), u16(seg * 2), u16(2 * 2 ** es), u16(es), u16(seg * 2 - 2 * 2 ** es),
    ...codes.map(u16), u16(0xffff), u16(0), ...codes.map(u16), u16(0xffff),
    ...codes.map(c => u16(map.get(c) - c)), u16(1), ...Array(seg).fill(u16(0)));
  const cmap = Buffer.concat([be(u16(0), u16(1), u16(3), u16(1), u32(12)), sub]);

  const names = [[1, family], [2, style], [3, `${family} ${style} 1.0`], [4, `${family} ${style}`], [5, 'Version 1.0'], [6, `${family.replace(/ /g, '')}-${style}`]];
  let off = 0;
  const strs = names.map(([, s]) => Buffer.from(s, 'utf16le').swap16());
  const name = Buffer.concat([be(u16(0), u16(names.length), u16(6 + names.length * 12),
    ...names.flatMap(([id], i) => { const rec = [u16(3), u16(1), u16(0x409), u16(id), u16(strs[i].length), u16(off)]; off += strs[i].length; return rec; })), ...strs]);

  const xMin = Math.min(0, ...glyphs.map(g => g.box[0])), xMax = Math.max(...glyphs.map(g => g.box[2]));
  const yMin = Math.min(0, ...glyphs.map(g => g.box[1])), yMax = Math.max(...glyphs.map(g => g.box[3]));
  const maxAdv = Math.max(...glyphs.map(g => g.adv)), avg = Math.round(glyphs.reduce((s, g) => s + g.adv, 0) / glyphs.length);
  let at = 0;
  const loca = be(...glyphs.map(g => { const v = u32(at); at += g.buf.length; return v; }), u32(at));
  const tables = {
    'OS/2': be(u16(4), u16(avg), u16(weight), u16(5), u16(0),
      ...[650, 600, 0, 75, 650, 600, 0, 350, 50, 300, 0].map(u16), ...Array(5).fill(u16(0)), ...Array(4).fill(u32(0)), u32(0x4e4c5344),
      u16(bold ? 0x20 : 0x40), u16(32), u16(Math.max(...codes)), u16(asc), u16(desc), u16(0), u16(asc), u16(-desc), u32(1), u32(0),
      u16(xHeight), u16(capHeight), u16(0), u16(32), u16(0)),
    cmap, glyf: Buffer.concat(glyphs.map(g => g.buf)),
    head: be(u32(0x10000), u32(0x10000), u32(0), u32(0x5f0f3cf5), u16(3), u16(1000), u32(0), u32(0), u32(0), u32(0),
      u16(xMin), u16(yMin), u16(xMax), u16(yMax), u16(bold ? 1 : 0), u16(8), u16(2), u16(1), u16(0)),
    hhea: be(u32(0x10000), u16(asc), u16(desc), u16(0), u16(maxAdv), u16(xMin), u16(0), u16(xMax), u16(1), u16(0), u16(0),
      u16(0), u16(0), u16(0), u16(0), u16(0), u16(glyphs.length)),
    hmtx: be(...glyphs.flatMap(g => [u16(g.adv), u16(g.box[0])])),
    loca,
    maxp: be(u32(0x10000), u16(glyphs.length), u16(Math.max(...glyphs.map(g => g.pts))), u16(Math.max(...glyphs.map(g => g.n))),
      u16(0), u16(0), u16(2), ...Array(8).fill(u16(0))),
    name,
    post: be(u32(0x30000), u32(0), u16(-100), u16(50), u32(mono ? 1 : 0), u32(0), u32(0), u32(0), u32(0)),
  };
  const tags = Object.keys(tables).sort(), n = tags.length, e = Math.floor(Math.log2(n));
  let pos = 12 + n * 16, headAt;
  const dir = tags.map(t => { const b = tables[t]; if (t === 'head') headAt = pos;
    const rec = Buffer.concat([Buffer.from(t), be(u32(sum(b)), u32(pos), u32(b.length))]); pos += pad(b).length; return rec; });
  const out = Buffer.concat([be(u32(0x10000), u16(n), u16(16 * 2 ** e), u16(e), u16(16 * (n - 2 ** e))), ...dir, ...tags.map(t => pad(tables[t]))]);
  out.writeUInt32BE((0xb1b0afba - sum(out)) >>> 0, headAt + 8);
  return out;
};
