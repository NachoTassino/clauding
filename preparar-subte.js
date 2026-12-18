// Genera subte.js: node preparar-subte.js <carpeta>
// La carpeta tiene red_subte.geojson y estaciones_de_subte.geojson (dataset "Subte: Estaciones") y
// routes.txt del GTFS del Subte, todo de data.buenosaires.gob.ar (CC BY 2.5 AR)
const fs = require("fs");
const path = require("path");

const dir = process.argv[2];
if (!dir) throw new Error("Uso: node preparar-subte.js <carpeta>");
const leer = (f) => fs.readFileSync(path.join(dir, f), "utf8").replace(/^\uFEFF/, "");
const redondear = ([x, y]) => [+x.toFixed(5), +y.toFixed(5)];

// colores oficiales: route_color del GTFS, solo las líneas de subte (route_type 1)
const [cabecera, ...filas] = leer("routes.txt").trim().split(/\r?\n/).map((f) => f.split(","));
const col = (n) => cabecera.indexOf(n);
const lineas = {};
for (const f of filas)
  if (f[col("route_type")] === "1")
    lineas[f[col("route_short_name")]] = { color: "#" + f[col("route_color")].toLowerCase(), tramos: [] };

for (const f of JSON.parse(leer("red_subte.geojson")).features) {
  const l = f.properties.nombre.replace(/^Linea /, "");
  if (!lineas[l]) throw new Error("Línea sin color en el GTFS: " + l);
  lineas[l].tramos.push(f.geometry.coordinates.map(redondear));
}
const estaciones = JSON.parse(leer("estaciones_de_subte.geojson")).features.map((f) =>
  [f.properties.estacion, f.properties.linea, ...redondear(f.geometry.coordinates)]);
for (const [, l] of estaciones) if (!lineas[l]) throw new Error("Estación de una línea desconocida: " + l);

fs.writeFileSync("subte.js",
  "// Generado por preparar-subte.js. Subterráneos de Buenos Aires, data.buenosaires.gob.ar (CC BY 2.5 AR)\n" +
  "// lineas: color oficial y tramos [lon, lat]; estaciones: [nombre, línea, lon, lat]\n" +
  `const SUBTE = ${JSON.stringify({ lineas, estaciones })};\n` +
  'if (typeof module !== "undefined") module.exports = SUBTE;\n');
console.log(Object.keys(lineas).join(" "), estaciones.length, "estaciones");
