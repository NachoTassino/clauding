// Distancias en metros sobre una proyección local, suficiente para la escala de CABA.
const KY = 111320;
const KX = KY * Math.cos((-34.6 * Math.PI) / 180);

function distSegmento([px, py], [ax, ay], [bx, by]) {
  const x = (px - ax) * KX, y = (py - ay) * KY;
  const dx = (bx - ax) * KX, dy = (by - ay) * KY;
  const t = dx || dy ? Math.max(0, Math.min(1, (x * dx + y * dy) / (dx * dx + dy * dy))) : 0;
  return Math.hypot(x - t * dx, y - t * dy);
}

// Distancia mínima del punto [lon, lat] a un conjunto de tramos
function distancia(p, tramos) {
  let min = Infinity;
  for (const t of tramos)
    for (let i = 1; i < t.length; i++) min = Math.min(min, distSegmento(p, t[i - 1], t[i]));
  return min;
}

// Ramales cuya ida Y vuelta pasan a `metros` o menos del punto.
// Un ramal con un solo sentido en los datos no califica.
function cercanos(recorridos, punto, metros) {
  return recorridos.filter((r) => {
    const sentidos = Object.values(r.s);
    return sentidos.length >= 2 && sentidos.every((t) => distancia(punto, t) <= metros);
  });
}

// Estaciones [nombre, línea, lon, lat] a `metros` o menos del punto, de la más cercana a la más lejana,
// como [nombre, línea, distancia en metros]
function estacionesCerca(estaciones, punto, metros) {
  return estaciones.map(([n, l, x, y]) => [n, l, distSegmento(punto, [x, y], [x, y])])
    .filter((e) => e[2] <= metros).sort((a, b) => a[2] - b[2]);
}

// Ruido cerca de [lon, lat] en una grilla de ruido-*.png: el piso de franja (dBA) más alto a `celdas` píxeles o menos,
// porque la medición sigue las calles y una dirección queda a unos metros de la suya. 0 si no hay medición
function ruidoCerca(valores, { oeste, este, sur, norte, ancho, alto }, [x, y], celdas) {
  const c = Math.floor(((x - oeste) / (este - oeste)) * ancho), r = Math.floor(((norte - y) / (norte - sur)) * alto);
  let max = 0;
  for (let i = Math.max(0, r - celdas); i <= Math.min(alto - 1, r + celdas); i++)
    for (let j = Math.max(0, c - celdas); j <= Math.min(ancho - 1, c + celdas); j++)
      if ((i - r) ** 2 + (j - c) ** 2 <= celdas ** 2) max = Math.max(max, valores[i * ancho + j]);
  return max;
}

// Nombre del barrio que contiene [lon, lat] (regla par-impar, respeta huecos), o undefined
function barrioDe([x, y], barrios) {
  return barrios.find(({ geometry: g }) => {
    let dentro = false;
    for (const anillo of (g.type === "Polygon" ? g.coordinates : g.coordinates.flat()))
      for (let i = 0, j = anillo.length - 1; i < anillo.length; j = i++) {
        const [ax, ay] = anillo[i], [bx, by] = anillo[j];
        if ((ay > y) !== (by > y) && x < ((bx - ax) * (y - ay)) / (by - ay) + ax) dentro = !dentro;
      }
    return dentro;
  })?.properties.nombre;
}

// Douglas-Peucker con tolerancia en metros
function simplificar(l, tol) {
  if (l.length < 3) return l;
  let max = 0, idx = 0;
  for (let i = 1; i < l.length - 1; i++) {
    const d = distSegmento(l[i], l[0], l[l.length - 1]);
    if (d > max) { max = d; idx = i; }
  }
  if (max <= tol) return [l[0], l[l.length - 1]];
  return simplificar(l.slice(0, idx + 1), tol).slice(0, -1).concat(simplificar(l.slice(idx), tol));
}

// Para que un recorrido crezca desde el punto: cada tramo se parte en dos mitades que salen de su vértice
// más cercano, y cada vértice lleva la distancia [m] que hay que recorrer desde el punto para llegar a él
function mitades(tramos, centro) {
  const metros = ([ax, ay], [bx, by]) => Math.hypot((bx - ax) * KX, (by - ay) * KY);
  return tramos.flatMap((t) => {
    const d = t.map((p) => metros(centro, p));
    const k = d.indexOf(Math.min(...d));
    return [t.slice(k), t.slice(0, k + 1).reverse()].filter((m) => m.length > 1).map((m) => {
      let acum = d[k];
      return m.map((p, i) => ({ p, d: i ? (acum += metros(m[i - 1], p)) : acum }));
    });
  });
}

// Los puntos de una mitad hasta `alcance` metros, cortando el último segmento donde corresponde
function recortar(mitad, alcance) {
  const fuera = mitad.findIndex((v) => v.d > alcance);
  if (fuera === -1) return mitad.map((v) => v.p);
  if (fuera === 0) return [];
  const a = mitad[fuera - 1], b = mitad[fuera], f = (alcance - a.d) / (b.d - a.d);
  return [...mitad.slice(0, fuera).map((v) => v.p), a.p.map((c, i) => c + (b.p[i] - c) * f)];
}

if (typeof module !== "undefined") module.exports = { distancia, cercanos, estacionesCerca, ruidoCerca, simplificar, barrioDe, mitades, recortar };
