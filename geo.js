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

if (typeof module !== "undefined") module.exports = { distancia, cercanos, simplificar, barrioDe };
