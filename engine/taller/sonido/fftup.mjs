// The basic projectile as he said it: "fftup" (2026-12-29, from Silenciado). Said slowly: air that comes through a narrow place and grows (ff); it is cut (a few thousandths of nothing); it opens at a point (t); a round little blow, hollow (u), that is shut before it has died (p).
// All five are the same sound with one thing changed
import { sec, TAU, lerp, dice, zero, make, white, lay, times, filter, modes, press, cave, wide, mixed, put } from './base.mjs';
const LONG = .7, vary = (r, k) => 1 + (r() - .5) * k, knock = (s, r, ms = 1.2) => make(s, t => t < ms / 1000 ? (r() * 2 - 1) * (1 - t * 1000 / ms) : 0), both = (f, seed) => wide(f(dice(seed * 7 + 1)), f(dice(seed * 7 + 2))).map(c => filter(filter(c, 'high', 95, .8), 'low', 6200, .6)), inside = (dry, much, dark = 1900) => put(put(mixed(LONG), dry), cave(filter(dry[0].map((v, i) => (v + dry[1][i]) / 2), 'high', 300), { size: .34, life: .30, dark }), 0, much);
function said({ ff = .050, air = -9, tone = 2300, gap = .007, t = -9, low = 165, life = .026, shut = .046, up = 0, body = 3 }) {
  return { pre: ff + gap, shot(seed) {
    const P = ff + gap, v = dice(seed), k = vary(v, .07), long = vary(v, .12); return inside(both(r => {
      const o = zero(LONG), src = white(ff, r), grow = x => (x / ff) ** 1.5 * (1 - Math.max(0, (x - ff + .003) / .003)); let slow = 0; const breath = times(src, x => { slow += (r() - .5 - slow) * .01; return grow(x) * (1 + 5 * slow); });
      lay(o, filter(breath, 'band', x => lerp(tone * .75, tone * 1.15, x / ff) * k, .55), 0, air); lay(o, filter(breath, 'band', 620 * k, 1.2), 0, air - 9);
      lay(o, filter(times(white(.02, r), x => Math.exp(-x / .0022)), 'band', 2900 * k, .8), P, t);
      // the round of it: what is hollow, moved by a soft blow and by a note that falls; and then the mouth shuts
      let ph = 0; const note = make(LONG, x => { ph += TAU * (low + low * .9 * Math.exp(-x / .010)) * k; const y = ph / 48000; return Math.sin(y) * (1 - Math.exp(-x / .0012)) * Math.exp(-x / (life * long)); }), hollow = modes(knock(LONG, r, 2.4), [[430 * k, life * .62, 1.1], [760 * k, life * .5, 1], [1240 * k, life * .3, .55]]), puff = filter(times(white(LONG, r), x => (1 - Math.exp(-x / .001)) * Math.exp(-x / (life * .6))), 'low', x => 520 + 900 * Math.exp(-x / .009), .9), S = shut * long, mouth = x => x < S ? 1 : Math.exp(-(x - S) / .0022), all = zero(LONG);
      lay(all, note, 0, -4 + body); lay(all, hollow, 0, -4); lay(all, puff, 0, -5); lay(o, times(press(all, 1.3), mouth), P, up); lay(o, filter(times(white(.03, r), x => (1 - Math.exp(-x / .001)) * Math.exp(-x / .006)), 'low', 480, .8), P + S + .006, -21); return o; }, seed), .07); },
    hit(seed) { return inside(both(r => { const o = zero(LONG); lay(o, modes(knock(LONG, r, 1.2), [[520, .009, 1], [930, .007, .9], [1580, .005, .6], [2300, .003, .3]]), 0, -4); lay(o, filter(times(white(.1, r), x => Math.exp(-x / .009)), 'low', 1900), 0, -8); for (let i = 0; i < 3; i++) lay(o, modes(knock(LONG, r, .5), [[1000 + 1500 * r(), .003, 1]]), .035 + r() * .11, -19 - i * 3); return o; }, seed), .13); } };
}
const LEVEL = { loud: -21, after: -9 };
export const WAYS = {
  justo: { ...LEVEL, ...said({}), name: 'Justo', head: 'El «fftup» tal cual', text: 'Aire de 50 milésimas, corte, y el golpecito que se cierra.' },
  corto: { ...LEVEL, ...said({ ff: .026, air: -8 }), name: 'Corto', head: '«ftup»', text: 'La mitad de aire. Es el que responde más rápido al clic.' },
  largo: { ...LEVEL, ...said({ ff: .085, air: -8, gap: .009 }), name: 'Largo', head: '«ffftup»', text: 'Más aire antes. Tiene la anticipación más clara, y el golpe llega más tarde.' },
  hondo: { ...LEVEL, ...said({ tone: 1900, low: 118, life: .036, shut: .062, body: 5, t: -13 }), name: 'Hondo', head: '«ffdum»', text: 'El golpe es más grave y redondo, con menos punta.' },
  seco: { ...LEVEL, ...said({ tone: 2700, gap: .009, t: -4, low: 205, life: .017, shut: .030, body: -4 }), name: 'Seco', head: '«fftk»', text: 'Más punta en la «t» y casi nada de cuerpo. El que menos ocupa.' }
};
