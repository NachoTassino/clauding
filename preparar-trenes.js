// Genera trenes.js: node preparar-trenes.js <carpeta>
// La carpeta tiene, del dataset "Estaciones de Ferrocarril" de data.buenosaires.gob.ar (CC BY 2.5 AR),
// red-de-ferrocarril.geojson y estaciones_ferroviarias.geojson; y ign-vias.json, las vías del IGN
// (WFS ign:lineas_de_transporte_ferroviario_AN010), porque la red de la Ciudad no trae la Urquiza ni la Belgrano Norte
const fs = require("fs");
const path = require("path");
const { simplificar } = require("./geo.js");

const dir = process.argv[2];
if (!dir) throw new Error("Uso: node preparar-trenes.js <carpeta>");
const leer = (f) => JSON.parse(fs.readFileSync(path.join(dir, f), "utf8").replace(/^\uFEFF/, "")).features;
const redondear = (l) => l.map(([x, y]) => [+x.toFixed(5), +y.toFixed(5)]);
// CABA más un margen de ~2 km, como los colectivos
const dentro = ([x, y]) => x > -58.55 && x < -58.32 && y > -34.73 && y < -34.51;
function recortar(linea) {
  const tramos = [];
  let t = [];
  linea.forEach((p, i) => {
    if (dentro(p) || (i && dentro(linea[i - 1])) || (i + 1 < linea.length && dentro(linea[i + 1]))) t.push(p);
    else if (t.length) { tramos.push(t); t = []; }
  });
  if (t.length) tramos.push(t);
  return tramos.filter((x) => x.length > 1).map((x) => redondear(simplificar(x, 8)));
}

// colores de OpenStreetMap (etiqueta colour de cada línea): Trenes Argentinos usa un solo celeste
const COLOR = { Urquiza: "#ef3e33", "Belgrano Norte": "#ff0000" };
const nombre = (n) => n.trim().replace("San Martin", "San Martín");
const lineas = {};
const agregar = (l, partes) => {
  lineas[l] ??= { color: COLOR[l] ?? "#37bbed", tramos: [] };
  lineas[l].tramos.push(...partes.flatMap(recortar));
};

// la Ciudad trae cada ramal en los dos sentidos sobre la misma vía: alcanza con uno
for (const f of leer("red-de-ferrocarril.geojson"))
  if (f.properties.sentido === 0) agregar(nombre(f.properties.linea_2), [f.geometry.coordinates]);
for (const f of leer("ign-vias.json")) {
  const l = ["Urquiza", "Belgrano Norte"].find((n) => f.properties.fna.includes(n));
  if (l) agregar(l, f.geometry.type === "LineString" ? [f.geometry.coordinates] : f.geometry.coordinates);
}
for (const [l, { tramos }] of Object.entries(lineas)) if (!tramos.length) delete lineas[l]; // ramales fuera de la Ciudad

// estaciones dentro de la Ciudad (las del conurbano no tienen barrio)
const estaciones = leer("estaciones_ferroviarias.geojson").filter((f) => f.properties.barrio).map((f) => {
  const l = nombre(f.properties.linea.split(",")[0]);
  if (!lineas[l]) throw new Error("Estación de una línea sin vías: " + l);
  return [f.properties.nombre.trim(), l, ...redondear([f.geometry.coordinates])[0]];
});

fs.writeFileSync("trenes.js",
  "// Generado por preparar-trenes.js. Estaciones y vías: data.buenosaires.gob.ar (CC BY 2.5 AR); vías de la Urquiza\n" +
  "// y la Belgrano Norte: Instituto Geográfico Nacional; colores: OpenStreetMap (ODbL)\n" +
  "// lineas: color y tramos [lon, lat]; estaciones: [nombre, línea, lon, lat]\n" +
  `const TRENES = ${JSON.stringify({ lineas, estaciones })};\n` +
  'if (typeof module !== "undefined") module.exports = TRENES;\n');
console.log(Object.keys(lineas).join(", "), "|", estaciones.length, "estaciones");
