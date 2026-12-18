// Genera datos.js a partir de los GeoJSON originales: node preparar.js <carpeta>
const fs = require("fs");
const path = require("path");
const { simplificar } = require("./geo.js");

const dir = process.argv[2];
if (!dir) throw new Error("Uso: node preparar.js <carpeta con los geojson>");
const leer = (f) => JSON.parse(fs.readFileSync(path.join(dir, f), "utf8").replace(/^\uFEFF/, "")).features;
const redondear = (l) => l.map(([x, y]) => [+x.toFixed(5), +y.toFixed(5)]);
// CABA más un margen de ~2 km
const dentro = ([x, y]) => x > -58.55 && x < -58.32 && y > -34.73 && y < -34.51;

const barrios = leer("barrios_geojson.txt").map((f) => ({
  type: "Feature",
  properties: { nombre: f.properties.nombre },
  geometry: {
    type: f.geometry.type,
    coordinates: f.geometry.type === "Polygon"
      ? f.geometry.coordinates.map((r) => redondear(simplificar(r, 8)))
      : f.geometry.coordinates.map((p) => p.map((r) => redondear(simplificar(r, 8)))),
  },
}));

// Recorta a tramos con al menos un extremo dentro de CABA
function recortar(linea) {
  const tramos = [];
  let t = [];
  linea.forEach((p, i) => {
    if (dentro(p) || (i && dentro(linea[i - 1])) || (i + 1 < linea.length && dentro(linea[i + 1]))) t.push(p);
    else if (t.length) { tramos.push(t); t = []; }
  });
  if (t.length) tramos.push(t);
  return tramos;
}

const recorridos = new Map(); // fuente|línea|ramal -> { l, r, s: { sentido: tramos } }
const fuentes = ["recorrido-colectivos", "lineasbusrmbajurisdiccionnacional",
  "lineasbusrmbajurisdiccionprovincial", "lineasbusrmbajurisdiccionmunicipal"];
fuentes.forEach((fuente, n) => {
  for (const f of leer(fuente + ".geojson")) {
    if (!f.geometry) continue;
    const p = f.properties;
    const l = String(p.linea ?? p.LINEA).replace(/^0+/, "");
    const r = String(p.recorrido ?? p.RAMAL);
    const s = String(p.sentido ?? p.SENTIDO);
    const partes = f.geometry.type === "LineString" ? [f.geometry.coordinates] : f.geometry.coordinates;
    const tramos = partes.flatMap(recortar).map((t) => redondear(simplificar(t, 6)));
    if (!tramos.length) continue;
    const k = `${n}|${l}|${r}`;
    if (!recorridos.has(k)) recorridos.set(k, { l, r, s: {} });
    (recorridos.get(k).s[s] ||= []).push(...tramos);
  }
});

fs.writeFileSync(path.join(__dirname, "datos.js"),
  "const DATOS = " + JSON.stringify({ barrios, recorridos: [...recorridos.values()] }) +
  ";\nif (typeof module !== \"undefined\") module.exports = DATOS;\n");
console.log(`${barrios.length} barrios, ${recorridos.size} recorridos`);
