// Five projectiles, each made from its own line in fichas/proyectiles.md (2026-12-29). What was learnt from the sample the user liked: something small is heard about a tenth of a second before the blow; there is as much above 6 kHz as a real thing has; and what is low never holds still
import { SR, sec, TAU, lerp, clamp, dice, zero, make, white, add, lay, times, filter, blast, thump, modes, plate, press, cave, wide, mixed, put } from './base.mjs';
const soft = v => { v = clamp(v); return v * v * (3 - 2 * v); }, knock = (s, r, ms) => make(s, t => t < ms / 1000 ? (r() * 2 - 1) * (1 - t * 1000 / ms) : 0);
const both = (f, seed) => wide(f(dice(seed * 7 + 1), dice(seed)), f(dice(seed * 7 + 2), dice(seed))), room = (dry, much, size = .4, life = .4) => put(put(mixed(dry[0].length / SR), dry), cave(filter(dry[0].map((v, i) => (v + dry[1][i]) / 2), 'high', 200), { size, life, dark: 3000 }), 0, much);
// a number that wanders about 1: how much, and how fast in hertz
const drift = (s, r, much, hz) => { const n = filter(filter(white(s, r), 'low', hz), 'low', hz); let m = 1e-9; for (const v of n) m = Math.max(m, Math.abs(v)); return n.map(v => 1 + much * v / m); };
// a voice whose pitch is a function of time, from round to torn
const voice = (s, r, pitch, { edge = .4, shake = .03, hz = 14 } = {}) => { const d = drift(s, r, shake, hz); let ph = r(); return make(s, (t, i) => { ph += pitch(t) * d[i] / SR; const x = (ph % 1) * 2 - 1; return lerp(Math.sin(Math.PI * x), Math.tanh(3 * Math.sin(Math.PI * x + 1.6 * Math.sin(TAU * ph * .5))), edge); }); };
// weight without a note in it: a note that falls is what gives a synthesizer away
const weight = (s, r, top, life) => { const d = drift(s, r, .5, 40); return filter(filter(times(white(s, r), (t, i) => d[i] * (1 - Math.exp(-t / .0015)) * Math.exp(-t / life)), 'low', t => top * (.45 + .55 * Math.exp(-t / .03)), .9), 'high', 38); };
// embers: clicks with no note in them; with one they were taken for drops of water
const embers = (s, r, rate, gain) => { const o = zero(s); let t = 0; while ((t += -Math.log(1 - r()) / rate(t)) < s - .02) { const w = .0004 + r() ** 2 * .003, g = gain(t) * r() ** 3; add(o, make(w * 4, u => (r() * 2 - 1) * Math.exp(-u / w)), t, g); } return filter(filter(o, 'high', 900), 'low', 9000); };
const sound = (long, much, f, size, life) => seed => room(both((r, v) => { const o = zero(long); f(o, r, v, long); return filter(press(o, 1.25), 'high', 32); }, seed), much, size, life);
export const WAYS = {
  pesado: { name: 'Perno pesado', text: 'a heavy bolt of energy fired by a powerful sci-fi weapon', pre: .085, shot: sound(1.2, .16, (o, r, v, L) => {
    const P = .085, k = 1 + (v() - .5) * .05;
    lay(o, modes(knock(L, r, .6), [[1240, .006, 1], [2710, .005, 1], [5900, .003, .9]]), .002, -13); lay(o, times(filter(white(P, r), 'band', 1900, .7), t => (t / P) ** 3), 0, -18);
    lay(o, blast(.5, r, { long: .13, short: .030, tilt: -1.6, to: 15000, attack: .0003, rough: .5 }), P, 0); lay(o, weight(.5, r, 190, .13), P, 0); lay(o, press(filter(times(white(.1, r), t => Math.exp(-t / .012)), 'high', 3500), 2), P, -7);
    lay(o, filter(times(voice(.8, r, t => (71 + 14 * Math.exp(-t / .2)) * k, { edge: .35, shake: .2, hz: 30 }), t => soft(t / .02) * Math.exp(-t / .19)), 'low', t => 420 + 1500 * Math.exp(-t / .09)), P, -12);
    lay(o, modes(knock(L, r, .8), plate(r, 620 * k, 14, .55, .05)), P + .004, -9);
    const f = drift(.9, r, 1, 28); lay(o, filter(white(.9, r), 'band', 5200, .6).map((x, i) => x * Math.max(0, f[i] - .7) * soft(i / SR / .05) * Math.exp(-i / SR / .2)), P, -15); }) },
  fuego: { name: 'Bola de fuego', text: 'a ball of fire being launched, which later bursts into flames', pre: .11, shot: sound(1.7, .13, (o, r, v, L) => {
    const P = .11, d = drift(1.5, r, .75, 17), e = drift(1.5, r, .5, 5);
    lay(o, times(filter(white(P + .02, r), 'high', 2600), t => (t / P) ** 1.4), 0, -17); lay(o, embers(P, r, () => 90, () => 1), 0, -19);
    const roar = f => { const s = white(1.5, r); for (let i = 0; i < s.length; i++) s[i] *= Math.max(0, d[i] * e[i]); return f(s); }, body = t => soft(t / .035) * Math.exp(-((t / .42) ** 1.2));
    lay(o, times(roar(s => filter(filter(s, 'low', (() => { const w = drift(1.5, r, .3, 8); return t => (300 + 1400 * soft(t / .06) * Math.exp(-t / .26)) * w[Math.min(w.length - 1, sec(t))]; })(), .75), 'high', 45)), body), P - .01, 0); lay(o, times(roar(s => filter(s, 'band', t => 1700 + 2600 * Math.exp(-t / .1), .5)), t => body(t) * (.35 + .65 * Math.exp(-t / .12))), P - .01, -8); lay(o, times(roar(s => filter(s, 'high', 6000)), t => body(t) * Math.exp(-t / .3)), P, -17);
    lay(o, weight(.8, r, 120, .24), P, -1); lay(o, embers(1.3, r, t => 150 * Math.exp(-t / .5) + 30, t => Math.exp(-t / .7)), P + .03, -9); }, .5, .5) },
  rayo: { name: 'Rayo', text: 'a bolt of lightning fired at once', pre: .07, shot: sound(1.6, .2, (o, r, v, L) => {
    const P = .07; for (const [t, g] of [[.004, -14], [.021, -18], [.036, -13], [.052, -16]]) lay(o, filter(times(white(.03, r), t => Math.exp(-t / .0016)), 'high', 1800), t + r() * .004, g);
    const crack = zero(.4); let t = 0; for (let k = 0; k < 34; k++) { const w = .0006 + r() * .0016, g = Math.exp(-t / .06) * (.3 + 1.2 * r() ** 2), s = r() < .5 ? -1 : 1; add(crack, make(w * 2, u => s * (1 - u / w)), t, g); t += .0012 + r() ** 2 * .014; }
    lay(o, press(filter(crack, 'high', 130), 2.2), P, 0); lay(o, blast(.7, r, { long: .30, short: .022, tilt: -1.8, to: 16000, attack: .0002, rough: .8 }), P, -2); lay(o, weight(.5, r, 140, .16), P + .004, -4);
    const g = drift(1.2, r, .9, 11), d = drift(1.2, r, .16, 9); let ph = 0; const z = filter(white(1.2, r), 'band', 3400, .5), arc = make(1.2, (t, i) => { ph += 104 * d[i] / SR; return (z[i] * Math.abs(Math.sin(Math.PI * ph)) ** 9 + .12 * Math.sign(Math.sin(TAU * ph))) * Math.max(0, g[i]) * Math.exp(-t / .24); }); lay(o, filter(arc, 'high', 180), P + .03, -10);
    const roll = drift(1.4, r, .8, 7); lay(o, filter(filter(white(1.4, r), 'low', 170), 'high', 35).map((v, i) => v * Math.max(0, roll[i]) * soft(i / SR / .06) * Math.exp(-i / SR / .5)), P, -4); }, .8, .9) },
  sierra: { name: 'Disco sierra', text: 'a spinning circular saw blade launched through the air', pre: .08, shot: sound(1.5, .12, (o, r, v, L) => {
    const P = .08, k = 1 + (v() - .5) * .05, spin = t => 21 + 30 * Math.exp(-t / .35), turn = (s, much) => { let ph = 0; return make(s, t => { ph += spin(t) / SR; return 1 - much + much * Math.max(0, Math.sin(TAU * ph)) ** 2; }); };
    lay(o, modes(knock(L, r, .7), [[760, .010, 1], [1530, .008, 1], [4100, .005, 1]]), .002, -10); lay(o, times(filter(white(P, r), 'band', t => 1500 + 5000 * t / P, 1.4), t => (t / P) ** 2), 0, -15);
    lay(o, blast(.3, r, { long: .05, short: .015, tilt: -1.5, attack: .0004 }), P, -5); lay(o, weight(.25, r, 210, .07), P, -1);
    const ring = filter(modes((() => { const a = turn(1.3, .95); return white(1.3, r).map((x, i) => x * a[i] ** 2 * Math.exp(-i / SR / .26) + (i < 24 ? 14 * x : 0)); })(), plate(r, 690 * k, 26, .41, .045, .35).map(([f, l, g]) => [f, l, g * (900 / (900 + f)) ** 1.5])), 'low', 9000), a = turn(1.3, .45); lay(o, ring.map((x, i) => x * a[i]), P, 0);
    const b = turn(1.3, .8); lay(o, filter(white(1.3, r), 'band', t => 1300 + 3400 * Math.exp(-t / .3), .8).map((x, i) => x * b[i] * soft(i / SR / .02) * Math.exp(-i / SR / .28)), P, -10); }, .4, .5) },
  orbe: { name: 'Orbe de energía', text: 'a large, slow orb of energy leaving the weapon', pre: .13, shot: sound(1.7, .2, (o, r, v, L) => {
    const P = .13, k = 1 + (v() - .5) * .04; lay(o, times(filter(white(P, r), 'band', t => 300 + 3200 * (t / P) ** 2, 1.1), t => (t / P) ** 2.2), 0, -10); lay(o, modes(knock(L, r, .6), [[880, .008, 1], [2300, .006, 1]]), .003, -17);
    lay(o, times(weight(1.5, r, 150, .5), t => .55 + .45 * Math.cos(TAU * (4.2 * t - 1.1 * t * t)) ** 2), P, 0); lay(o, blast(.6, r, { long: .2, short: .03, tilt: -3, attack: .003, rough: .6 }), P, -5);
    const two = zero(1.4); for (const [f, g] of [[1, 1], [1.09, .8], [2.03, .35]]) add(two, voice(1.4, r, t => f * k * (70 + 10 * Math.exp(-t / .3)), { edge: .4, shake: .12, hz: 12 }), 0, g); lay(o, filter(times(two, t => soft(t / .03) * Math.exp(-((t / .6) ** 1.3)) * (.6 + .4 * Math.cos(TAU * (4.2 * t - 1.1 * t * t)) ** 2)), 'low', t => 420 + 2200 * Math.exp(-t / .2), .8), P, -5);
    const w = drift(1.4, r, .8, 13); lay(o, filter(white(1.4, r), 'band', t => 2400 + 3500 * Math.exp(-t / .25), .7).map((x, i) => x * Math.max(0, w[i]) * soft(i / SR / .02) * Math.exp(-i / SR / .4)), P, -10); }, .8, .7) }
};
