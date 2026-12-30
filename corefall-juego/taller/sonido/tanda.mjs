// node tanda.mjs <folder> [module]: each sound of a module alone, all as loud as each other
import { loud, limit, save, db } from './base.mjs'; const { WAYS } = await import('./' + (process.argv[3] || 'cinco') + '.mjs');
for (const [id, w] of Object.entries(WAYS)) { const s = w.shot(5), g = db(-16 - loud(s)), n = s[0].length, f = limit(s.map(c => c.map((v, i) => v * g * Math.min(1, (n - i) / 2400)))); save(`${process.argv[2]}/${id}.wav`, f); if (f[0].some(v => !isFinite(v))) console.log(id, 'NaN'); }
