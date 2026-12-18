// Genera subte.js: node preparar-subte.js <carpeta>
// La carpeta tiene red_subte.geojson y estaciones_de_subte.geojson (dataset "Subte: Estaciones") y
// routes, trips, stop_times, stops y transfers (.txt) del GTFS del Subte, todo de data.buenosaires.gob.ar (CC BY 2.5 AR)
const fs = require("fs");
const path = require("path");
const { distancia } = require("./geo.js");

const dir = process.argv[2];
if (!dir) throw new Error("Uso: node preparar-subte.js <carpeta>");
const leer = (f) => fs.readFileSync(path.join(dir, f), "utf8").replace(/^\uFEFF/, "");
const redondear = ([x, y]) => [+x.toFixed(5), +y.toFixed(5)];
// CSV del GTFS como objetos por columna; admite campos entre comillas
const tabla = (f) => {
  const [cabecera, ...filas] = leer(f).trim().split(/\r?\n/)
    .map((l) => [...l.matchAll(/("(?:[^"]|"")*"|[^,]*)(,|$)/g)].slice(0, -1).map((m) => m[1].replace(/^"|"$/g, "").replace(/""/g, '"')));
  return filas.map((v) => Object.fromEntries(cabecera.map((c, i) => [c, v[i] ?? ""])));
};

// colores oficiales: route_color del GTFS, solo las líneas de subte (route_type 1)
const lineas = {};
for (const r of tabla("routes.txt"))
  if (r.route_type === "1") lineas[r.route_short_name] = { color: "#" + r.route_color.toLowerCase(), tramos: [] };

for (const f of JSON.parse(leer("red_subte.geojson")).features) {
  const l = f.properties.nombre.replace(/^Linea /, "");
  if (!lineas[l]) throw new Error("Línea sin color en el GTFS: " + l);
  lineas[l].tramos.push(f.geometry.coordinates.map(redondear));
}
const estaciones = JSON.parse(leer("estaciones_de_subte.geojson")).features.map((f) =>
  [f.properties.estacion, f.properties.linea, ...redondear(f.geometry.coordinates)]);
for (const [, l] of estaciones) if (!lineas[l]) throw new Error("Estación de una línea desconocida: " + l);

// combinaciones: los transbordos del GTFS entre andenes de dos líneas de subte, con los nombres del GeoJSON.
// El andén se lleva a la estación más cercana de su línea (los dos archivos no comparten ids)
const lineaDeViaje = Object.fromEntries(tabla("trips.txt").map((t) => [t.trip_id, t.route_id]));
const lineaDeAnden = {};
for (const s of tabla("stop_times.txt")) lineaDeAnden[s.stop_id] ??= lineaDeViaje[s.trip_id];
const andenes = Object.fromEntries(tabla("stops.txt").map((s) => [s.stop_id, [+s.stop_lon, +s.stop_lat]]));
const estacionDe = (id) => {
  const l = Object.keys(lineas).find((k) => lineaDeAnden[id] === "Linea" + k);
  if (!l) return null; // premetro u otro servicio
  const [d, nombre] = estaciones.filter((e) => e[1] === l)
    .map((e) => [distancia(andenes[id], [[e.slice(2), e.slice(2)]]), e[0]]).sort((a, b) => a[0] - b[0])[0];
  if (d > 150) throw new Error(`El andén ${id} queda a ${Math.round(d)} m de la estación más cercana de la ${l}`);
  return [nombre, l];
};
const vistas = new Set();
const combinaciones = [];
for (const t of tabla("transfers.txt")) {
  const a = estacionDe(t.from_stop_id), b = estacionDe(t.to_stop_id);
  if (!a || !b || a[1] === b[1]) continue;
  const par = [a, b].sort((x, y) => x[1].localeCompare(y[1])).flat();
  if (vistas.has(par.join("|"))) continue;
  vistas.add(par.join("|"));
  combinaciones.push(par);
}

fs.writeFileSync("subte.js",
  "// Generado por preparar-subte.js. Subterráneos de Buenos Aires, data.buenosaires.gob.ar (CC BY 2.5 AR)\n" +
  "// lineas: color oficial y tramos [lon, lat]; estaciones: [nombre, línea, lon, lat];\n" +
  "// combinaciones: [estación, línea, estación, línea] por cada transbordo entre dos líneas\n" +
  `const SUBTE = ${JSON.stringify({ lineas, estaciones, combinaciones })};\n` +
  'if (typeof module !== "undefined") module.exports = SUBTE;\n');
console.log(Object.keys(lineas).join(" "), estaciones.length, "estaciones,", combinaciones.length, "combinaciones");
