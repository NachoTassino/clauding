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

// Lo que llega a todos los puntos [lon, lat]: en colectivo tiene que ser el mismo ramal el que pase cerca de
// cada uno; en subte y tren, una estación de la misma línea
// shortcut: los ramales del Mitre y del Roca no se distinguen; si importa, las estaciones necesitan el ramal
function compartidas(recorridos, subte, trenes, puntos, metros) {
  const enTodos = (estaciones) => puntos
    .map((p) => new Set(estacionesCerca(estaciones, p, metros).map((e) => e[1])))
    .reduce((a, b) => new Set([...a].filter((l) => b.has(l))));
  return {
    subte: [...enTodos(subte)].sort(),
    trenes: [...enTodos(trenes)].sort((a, b) => a.localeCompare(b, "es")),
    recorridos: puntos.reduce((quedan, p) => cercanos(quedan, p, metros), recorridos),
  };
}

// Mapa de calor del ruido: la medición solo cubre calles, así que cada píxel toma el promedio de los dBA medidos
// a su alrededor, ponderado por cercanía (convolución normalizada con tres desenfoques de caja de radio `radio`,
// casi gaussiano). Devuelve el nivel suavizado en dBA (centro de franja) y el peso, la fracción de píxeles medidos
// cerca, que sirve para desvanecer el calor donde no hay calles medidas (plazas grandes, el río)
function calorRuido(valores, ancho, alto, radio) {
  const nivel = new Float32Array(ancho * alto), peso = new Float32Array(ancho * alto);
  // el resto de dividir por 5 es la marca de estimado (71 es 70 estimado), no parte del nivel
  for (let i = 0; i < valores.length; i++) if (valores[i]) { nivel[i] = valores[i] - (valores[i] % 5) + 2.5; peso[i] = 1; }
  const fila = new Float32Array(Math.max(ancho, alto));
  const caja = (a, n, paso, inicio) => {
    // promedio móvil de 2·radio+1 sobre una fila o columna, con los bordes repetidos
    for (let k = 0; k < n; k++) fila[k] = a[inicio + k * paso];
    let suma = fila[0] * radio;
    for (let k = 0; k <= radio; k++) suma += fila[Math.min(k, n - 1)];
    for (let k = 0; k < n; k++) {
      a[inicio + k * paso] = suma / (2 * radio + 1);
      suma += fila[Math.min(k + radio + 1, n - 1)] - fila[Math.max(k - radio, 0)];
    }
  };
  for (let pasada = 0; pasada < 3; pasada++)
    for (const a of [nivel, peso]) {
      for (let r = 0; r < alto; r++) caja(a, ancho, 1, r * ancho);
      for (let c = 0; c < ancho; c++) caja(a, alto, ancho, c);
    }
  for (let i = 0; i < nivel.length; i++) nivel[i] = peso[i] > 1e-4 ? nivel[i] / peso[i] : 0;
  return { nivel, peso };
}

// Opacidad del calor según los dBA: continua de 60 a 80, donde está casi toda la ciudad; la curva hace resaltar lo más ruidoso
function alfaRuido(dba) {
  return Math.min(1, Math.max(0, (dba - 60) / 20)) ** 1.6 * 0.92;
}

// La capa de calor lista para pintar (RGBA, un píxel por celda de la grilla) en el color [r, g, b].
// Dos escalas: radio 4 (40 m en tres pasadas, llega al centro de las manzanas) para las avenidas y radio 14
// (unos 400 m) para las zonas; se promedian, así se ve el barrio ruidoso y también su calle más ruidosa.
// El borde sale de la fina, para que el calor no se derrame sobre el río ni las plazas grandes
function capaCalor(valores, ancho, alto, [r, g, b]) {
  const fino = calorRuido(valores, ancho, alto, 4), zona = calorRuido(valores, ancho, alto, 14);
  const rgba = new Uint8ClampedArray(ancho * alto * 4);
  for (let i = 0; i < fino.nivel.length; i++) {
    const nivel = fino.nivel[i] && zona.nivel[i] ? (fino.nivel[i] + zona.nivel[i]) / 2 : fino.nivel[i] || zona.nivel[i];
    if (!nivel) continue;
    const borde = Math.min(1, Math.max(0, (fino.peso[i] - 0.02) / 0.18));
    rgba[i * 4] = r; rgba[i * 4 + 1] = g; rgba[i * 4 + 2] = b;
    rgba[i * 4 + 3] = Math.round(alfaRuido(nivel) * borde * borde * (3 - 2 * borde) * 255);
  }
  return rgba;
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

if (typeof module !== "undefined") module.exports = { distancia, cercanos, estacionesCerca, compartidas, ruidoCerca, calorRuido, alfaRuido, capaCalor, simplificar, barrioDe, mitades, recortar };
