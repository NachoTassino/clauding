// node test.js
const assert = require("assert");
const { distancia, cercanos, simplificar, barrioDe } = require("./geo.js");
const DATOS = require("./datos.js");
const PRECIOS = require("./precios.js");
const { formatearDireccion, leerPuntos, textoSobre } = require("./puntos.js");
const { elegir } = require("./colores-osm.js");
const COLORES = require("./colores.js");

assert.strictEqual(textoSobre("#f2c200"), "#000000");
assert.strictEqual(textoSobre("#1f4fa3"), "#ffffff");
const rel = (ref, colour) => ({ tags: { ref, colour } });
assert.deepStrictEqual(elegir([rel("39-1", "brown"), rel("41", "yellow"), rel("41A", "red"), rel("7", "no-es-color")]),
  { 39: "#7a4a24", 41: "#f2c200" });
assert(Object.values(COLORES).every((c) => /^#[0-9a-f]{6}$/.test(c)));

assert.deepStrictEqual(formatearDireccion({ road: "Juncal", house_number: "2300", suburb: "Recoleta" }), ["Juncal 2300", "Recoleta"]);
assert.deepStrictEqual(formatearDireccion(), ["Sin calle en este punto"]);
assert.deepStrictEqual(leerPuntos("no es json"), []);
assert.deepStrictEqual(leerPuntos(null), []);
assert.strictEqual(leerPuntos('[{"nombre":"a","lat":1,"lon":2},{"nombre":"b"},null]').length, 1);

const p = [-58.4, -34.6];
const calle = (dLat) => [[[-58.41, -34.6 + dLat], [-58.39, -34.6 + dLat]]];
assert(Math.abs(distancia(p, calle(0.001)) - 111) < 1);
const ida = calle(0.001), lejos = calle(0.01);
assert.strictEqual(cercanos([{ s: { IDA: ida, VUELTA: ida } }], p, 400).length, 1);
assert.strictEqual(cercanos([{ s: { IDA: ida, VUELTA: lejos } }], p, 400).length, 0);
assert.strictEqual(cercanos([{ s: { IDA: ida } }], p, 400).length, 0);
assert.strictEqual(simplificar([[0, 0], [0.001, 0], [0.002, 0]], 5).length, 2);

assert.strictEqual(DATOS.barrios.length, 48);
assert.strictEqual(barrioDe([-58.40197, -34.59182], DATOS.barrios), "Recoleta");
assert.strictEqual(barrioDe([0, 0], DATOS.barrios), undefined);
for (const b of DATOS.barrios) assert(PRECIOS[b.properties.nombre], "sin precio: " + b.properties.nombre);
const hosp = cercanos(DATOS.recorridos, [-58.40197, -34.59182], 400);
assert(hosp.length > 0);
console.log("ok. Líneas a 400 m del Hospital Alemán:",
  [...new Set(hosp.map((r) => r.l))].sort((a, b) => a - b).join(" "));
