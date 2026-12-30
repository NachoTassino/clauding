// The same "fftup", of metal (2026-12-29: "it sounds like wood"). Wood: a few modes, low, whose highs die at once. Metal: many, none in tune with another, in pairs that beat, and the highs go on. Short all the same, and with no note that can be sung, or it would be a bell
import { said } from './fftup.mjs';
const pair = (r, f, life, g) => [[f, life, g], [f * (1.004 + r() * .007), life * (.7 + r() * .4), g * .8]], LEVEL = { loud: -21, after: -9 }, BASE = { ff: .040, gap: .007, hollow: -24, body: -7, top: 11000 };
// a sheet: modes at even steps, all of them; a bar or a tube: each much further than the one before; a block: few, all high
const sheet = (from, n, step, life, fall) => (r, k) => Array.from({ length: n }, (_, i) => pair(r, (from + step * i * (1 + (r() - .5) * .5)) * k, life * (1 + i) ** -fall, (.5 + r()) * (i < 2 ? .8 : 1))).flat(), bar = (f, life, more = []) => (r, k) => [...[1, 2.76, 5.40, 8.93, 13.3].map((q, i) => pair(r, f * q * (1 + (r() - .5) * .03) * k, life * [.9, .5, .55, .42, .3][i], [.8, .75, .9, .7, .5][i])).flat(), ...more.map(([q, l, g]) => [q * k, l, g])];
export const WAYS = {
  tubo: { ...LEVEL, ...said({ ...BASE, metal: [bar(730, .052, [[1310, .020, .5]]), 1, .55, .45] }), name: 'Tubo', head: 'Un caño de acero fino', text: 'El aire sale por un caño y el caño queda sonando apenas.' },
  chapa: { ...LEVEL, ...said({ ...BASE, metal: [sheet(690, 26, 270, .040, .12), 1, .45, .5] }), name: 'Chapa', head: 'Una lámina que recibe el golpe', text: 'Muchas resonancias juntas, áspero y sin nota.' },
  piston: { ...LEVEL, ...said({ ...BASE, low: 150, body: 0, metal: [sheet(430, 24, 230, .032, .16), 1, .22, .8] }), name: 'Pistón', head: 'Metal pesado que hace tope', text: 'El que conserva más del «up» redondo. Se cierra en seco.' },
  acero: { ...LEVEL, ...said({ ...BASE, t: -6, body: -10, metal: [bar(1750, .030, [[2600, .026, .8], [3900, .022, .8], [1130, .012, .5]]), 1, .55, .25] }), name: 'Acero', head: 'Una pieza chica y dura', text: 'Alto y filoso, como el seguro de un arma.' },
  camara: { ...LEVEL, ...said({ ...BASE, metal: [(r, k) => [...sheet(560, 17, 340, .075, .16)(r, k), [330 * k, .020, .5]], 1, .75, .6] }), name: 'Cámara', head: 'Metal hueco', text: 'Resuena un poco más largo, como adentro del arma.' }
};
