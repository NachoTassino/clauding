// Made to the words given to ElevenLabs (2026-12-29): "single shot from a small air-powered sci-fi gun launching a metal ball, soft breathy puff, short low electrical drone tail, dry, close, no music". So: no cave, and one pitch only, as several at once are a chord.
// The air is a tank that empties: how strong the hiss is, and how high, both follow the speed of what is still coming out; and the blow in it is how fast that flow changes, not a note
import { SR, sec, TAU, lerp, dice, zero, make, white, lay, times, filter, modes, press, wide } from './base.mjs'; import { WAYS as ZUM } from './zumbido.mjs';
const LONG = 1.2, soft = v => { v = Math.min(1, Math.max(0, v)); return v * v * (3 - 2 * v); }, both = (f, seed) => wide(f(dice(seed * 7 + 1)), f(dice(seed * 7 + 2)));
// a tube: what comes out of its mouth goes back in, upside down and duller, and out again
const tube = (b, metres, back) => { const n = Math.round(2 * metres / 343 * SR), o = new Float64Array(b.length); let l = 0; for (let i = 0; i < b.length; i++) { l += ((i >= n ? o[i - n] : 0) - l) * .45; o[i] = b[i] - back * l; } return o; };
function gun({ run = .034, rise = .005, empty = .095, high = 5200, tail = .30, hum = 54, barrel = .16, back = .5, lv = {} }) {
  const L = { click: -27, roll: -21, puff: 0, push: -3, ball: -13, drone: -8, spit: -24, ...lv }, P = .004 + run;
  return { pre: P, shot(seed) {
    const v = dice(seed), k = 1 + (v() - .5) * .05, fl = t => t < 0 ? 0 : soft(t / rise) * (1 + t / (empty * k)) ** -2.4, f0 = hum * (1 + (v() - .5) * .012), phase = v();
    return both(r => {
      const o = zero(LONG);
      // the valve, and the ball that rolls down the barrel
      lay(o, modes(make(LONG, t => t < .0006 ? r() * 2 - 1 : 0), [[870, .005, 1], [1620, .004, .8], [3300, .002, .5]]), .0005, L.click);
      lay(o, filter(modes(make(LONG, t => t < run && r() < .02 + .05 * t / run ? (r() * 2 - 1) * (t / run) : 0), [[1450, .006, 1], [2330, .006, .9], [3710, .005, .8], [5200, .004, .5]]), 'high', 700), .004, L.roll);
      // the puff: hiss whose middle goes down with the flow, uneven as breath is
      let slow = 0, fast = 0; const s = white(LONG - P, r); for (let i = 0; i < s.length; i++) { slow += (r() * 2 - 1 - slow) * .0025; fast += (r() * 2 - 1 - fast) * .03; s[i] *= Math.max(0, 1 + slow * 11 + fast * 2.2); }
      const airy = filter(filter(filter(s, 'low', t => 350 + high * fl(t) ** .7, .6), 'low', t => 900 + high * 1.6 * fl(t) ** .5, .6), 'high', 170, .7); lay(o, tube(times(airy, t => fl(t) ** 1.25), barrel, back), P, L.puff);
      const push = make(.25, t => fl(t + .0004) - fl(t)); lay(o, filter(filter(push, 'low', 420, .6), 'high', 45, .6), P, L.push);
      // the ball leaves: steel on steel, over before it can ring
      lay(o, modes(make(LONG, t => t < .0004 ? r() * 2 - 1 : 0), [[2140 * k, .011, 1], [3390 * k, .010, .9], [5230 * k, .007, .7], [7480 * k, .004, .4]]), P + .001, L.ball);
      // the coil: one low pitch, its shape sharp and never twice the same, and sparks at each of its peaks
      let ph = phase, w = 0, amp = 0; const buzz = zero(P + .75), arcs = zero(P + .75), hiss = filter(white(P + .75, r), 'band', 3100, .8); for (let i = 0; i < buzz.length; i++) { w += (r() * 2 - 1 - w) * .002; amp += (r() * 2 - 1 - amp) * .004; ph += f0 * (1 + w * .12) / SR; const a = Math.abs(Math.sin(Math.PI * 2 * ph)), g = Math.max(0, 1 + amp * 9); buzz[i] = ((1 - a) ** 3 - .25 + .15 * Math.sin(TAU * ph)) * g; arcs[i] = hiss[i] * a ** 14 * g ** 3; }
      const e = t => { t -= P; return t < 0 ? .22 * soft((t + P) / P) : (.22 + .78 * soft(t / .022)) * Math.exp(-((t / tail) ** 1.7)) * (1 - soft((t - .62) / .1)); };
      lay(o, times(filter(filter(press(buzz, 1.8, .1), 'low', t => t < P ? 700 : 780 + 1500 * Math.exp(-(t - P) / .16), .7), 'high', 105, .8), e), 0, L.drone); lay(o, times(arcs, e), 0, L.spit);
      // close: only the hand and the ground, two short returns
      const near = filter(filter(o, 'low', 2600), 'high', 200), d = [sec(.0031 + r() * .002), sec(.0088 + r() * .003)]; for (let i = o.length - 1; i >= d[1]; i--) o[i] += near[i - d[0]] * .13 + near[i - d[1]] * .08;
      return filter(filter(press(o, 1.1), 'low', 13000, .6), 'high', 40);
    }, seed); }, hit: ZUM.viento.hit };
}
const LEVEL = { loud: -20, after: -8 };
export const WAYS = {
  justo: { ...LEVEL, ...gun({}), name: 'As written', head: 'The prompt, word for word', text: 'Puff first, steel tick inside it, low buzz behind.' },
  suave: { ...LEVEL, ...gun({ rise: .010, empty: .150, high: 3600, lv: { ball: -18, drone: -10, push: -6 } }), name: 'Breathier', head: 'Softer and longer air', text: 'Almost no edge; the ball is barely there.' },
  bola: { ...LEVEL, ...gun({ rise: .0025, empty: .065, high: 6500, run: .05, barrel: .22, back: .62, lv: { ball: -7, roll: -14, drone: -10 } }), name: 'More ball', head: 'You hear it roll and leave', text: 'Shorter air, more steel, a longer barrel.' },
  bobina: { ...LEVEL, ...gun({ tail: .42, hum: 47, empty: .085, lv: { drone: -2, spit: -17 } }), name: 'More drone', head: 'The electrical tail in front', text: 'Lower and longer buzz, with small sparks in it.' }
};
