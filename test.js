// node test.js
const assert = require("assert");
const { distancia, cercanos, estacionesCerca, compartidas, ruidoCerca, calorRuido, alfaRuido, capaCalor, simplificar, barrioDe, mitades, recortar } = require("./geo.js");
const SUBTE = require("./subte.js");
const TRENES = require("./trenes.js");
const RUIDO = require("./ruido.js");
const DATOS = require("./datos.js");
const PRECIOS = require("./precios.js");
const { formatearDireccion, leerPuntos, textoSobre, mezclar, leerNumero, conMiles, comparar, combinan } = require("./puntos.js");
const { elegir } = require("./colores-osm.js");
const COLORES = require("./colores.js");

assert.strictEqual(textoSobre("#f2c200"), "#000000");
assert.strictEqual(textoSobre("#1f4fa3"), "#ffffff");
assert.strictEqual(mezclar("#000000", "#ffffff", 0.5), "#808080");
for (const [texto, n] of [["150.000", 150000], ["1.500.000", 1500000], ["1.500,50", 1500.5], ["75,5", 75.5], ["75.5", 75.5],
  ["60", 60], ["USD 120.000", 120000], ["45 m²", 45]])
  assert.strictEqual(leerNumero(texto), n, texto);
for (const texto of ["", "abc", "0", "-5", "1,2,3", "12a"]) assert(Number.isNaN(leerNumero(texto)), texto);
for (const [entra, sale] of [["150000", "150.000"], ["1500000", "1.500.000"], ["150.0000", "1.500.000"], ["999", "999"],
  ["62,5", "62,5"], ["1500,567", "1.500,56"], [",5", "0,5"], ["007", "7"], ["12a3", "123"], ["", ""], ["1,2,3", "1,23"]])
  assert.strictEqual(conMiles(entra), sale, entra);
for (const t of ["150.000", "1.500,56", "62,5"]) assert.strictEqual(conMiles(t), t); // ya formateado no cambia
assert.strictEqual(leerNumero(conMiles("1500000")), 1500000);
assert.deepStrictEqual(comparar(150000, 60, 2500), { porM2: 2500, dif: 0 });
assert(Math.abs(comparar(120000, 60, 2500).dif + 0.2) < 1e-12);
assert.strictEqual(mezclar("#00804a", "#2ecc71", 0), "#00804a");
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
// estaciones: solo las del rango, ordenadas por distancia
const cerca = estacionesCerca([["Lejos", "A", p[0], p[1] + 0.005], ["Cerca", "B", p[0], p[1] + 0.001], ["Medio", "C", p[0] + 0.002, p[1]]], p, 400);
assert.deepStrictEqual(cerca.map((e) => e[0]), ["Cerca", "Medio"]);
assert(Math.abs(cerca[0][2] - 111) < 1);
// en común: dos puntos a ~900 m; solo vale el ramal (o la línea) que llega a los dos
const q = [p[0] + 0.01, p[1]];
const larga = [[[-58.41, -34.599], [-58.38, -34.599]]], corta = [[[-58.401, -34.599], [-58.399, -34.599]]];
const comun = compartidas(
  [{ l: "1", s: { IDA: larga, VUELTA: larga } }, { l: "2", s: { IDA: corta, VUELTA: corta } }],
  [["a", "D", p[0], p[1]], ["b", "D", q[0], q[1]], ["c", "H", p[0], p[1]]],
  [["d", "Mitre", q[0], q[1]]], [p, q], 400);
assert.deepStrictEqual(comun.recorridos.map((r) => r.l), ["1"]);
assert.deepStrictEqual(comun.subte, ["D"]);
assert.deepStrictEqual(comun.trenes, []);
// subte.js: seis líneas con color y tramos; cada estación es de una línea conocida
assert.deepStrictEqual(Object.keys(SUBTE.lineas), ["A", "B", "C", "D", "E", "H"]);
for (const { color, tramos } of Object.values(SUBTE.lineas)) assert(/^#[0-9a-f]{6}$/.test(color) && tramos.length);
assert.strictEqual(SUBTE.estaciones.length, 90);
for (const [n, l, x, y] of SUBTE.estaciones) assert(n && SUBTE.lineas[l] && x < -58.3 && x > -58.6 && y < -34.5 && y > -34.7, n);
// combinaciones: cada una une estaciones reales de dos líneas distintas
const existe = (n, l) => SUBTE.estaciones.some((e) => e[0] === n && e[1] === l);
assert.strictEqual(SUBTE.combinaciones.length, 14);
for (const [ea, a, eb, b] of SUBTE.combinaciones) assert(a !== b && existe(ea, a) && existe(eb, b), ea + " " + eb);
// un transbordo, no la red entera: la C no combina con la H
assert.deepStrictEqual(combinan(["D", "H"], SUBTE.combinaciones), ["A", "B", "C", "E"]);
assert.deepStrictEqual(combinan(["H"], SUBTE.combinaciones), ["A", "B", "D", "E"]);
assert.deepStrictEqual(combinan(["C"], SUBTE.combinaciones), ["A", "B", "D", "E"]);
assert.deepStrictEqual(combinan([], SUBTE.combinaciones), []);
// trenes: siete líneas con vías; las estaciones son de la Ciudad y de una línea conocida
assert.deepStrictEqual(Object.keys(TRENES.lineas).sort(), ["Belgrano Norte", "Belgrano Sur", "Mitre", "Roca", "San Martín", "Sarmiento", "Urquiza"]);
for (const { color, tramos } of Object.values(TRENES.lineas)) assert(/^#[0-9a-f]{6}$/.test(color) && tramos.length);
assert.strictEqual(TRENES.estaciones.length, 43);
for (const [n, l, x, y] of TRENES.estaciones) assert(n && TRENES.lineas[l] && x < -58.33 && x > -58.54 && y < -34.52 && y > -34.71, n);
// ruido: el más alto dentro del radio, en celdas; fuera de la grilla no falla
const chica = { oeste: 0, este: 5, sur: 0, norte: 5, ancho: 5, alto: 5 };
const grilla = new Uint8Array(25);
grilla[2 * 5 + 2] = 60; // centro
grilla[0] = 80; // esquina, a más de 2 celdas del centro
assert.strictEqual(ruidoCerca(grilla, chica, [2.5, 2.5], 0), 60);
assert.strictEqual(ruidoCerca(grilla, chica, [2.5, 2.5], 2), 60);
assert.strictEqual(ruidoCerca(grilla, chica, [0.5, 4.5], 1), 80);
assert.strictEqual(ruidoCerca(grilla, chica, [4.5, 0.5], 1), 0);
assert.strictEqual(ruidoCerca(grilla, chica, [40, 40], 1), 0);
// calor: una calle de 70 dBA y otra de 60, separadas por una manzana sin medir de 10 píxeles
const anchoC = 30, altoC = 20, calles = new Uint8Array(anchoC * altoC);
for (let r = 0; r < altoC; r++) { calles[r * anchoC + 5] = 70; calles[r * anchoC + 16] = 60; }
const { nivel, peso } = calorRuido(calles, anchoC, altoC, 3);
const en = (c) => nivel[10 * anchoC + c];
assert(Math.abs(en(5) - 72.5) < 0.6 && Math.abs(en(16) - 62.5) < 0.6, "las calles conservan su nivel");
assert(en(5) > en(10) && en(10) > en(16), "la manzana pasa de una calle a la otra");
assert(en(10) > 62.5 && en(10) < 72.5);
assert(peso[10 * anchoC + 29] < peso[10 * anchoC + 10] && peso[10 * anchoC + 29] < 0.01, "lejos de las calles el peso se apaga");
assert(calorRuido(new Uint8Array(4), 2, 2, 1).nivel.every((x) => x === 0), "sin medición no hay calor");
// un 71 (70 estimado) cuenta como 70: la marca no sube el nivel
assert.strictEqual(calorRuido(new Uint8Array([71]), 1, 1, 0).nivel[0], 72.5);
assert(alfaRuido(60) === 0 && alfaRuido(85) === alfaRuido(80) && alfaRuido(75) > alfaRuido(70));
// la capa: violeta sobre las calles, más opaca en la de 70, y transparente lejos de ellas
const capa = capaCalor(calles, anchoC, altoC, [54, 1, 251]);
assert.strictEqual(capa.length, anchoC * altoC * 4);
const opaco = (c) => capa[(10 * anchoC + c) * 4 + 3];
assert(capa[(10 * anchoC + 5) * 4 + 2] === 251 && opaco(5) > opaco(16) && opaco(16) > 0);
assert(RUIDO.ancho > 1000 && RUIDO.alto > 1000 && RUIDO.oeste < -58.5 && RUIDO.norte > -34.53);
assert.strictEqual(simplificar([[0, 0], [0.001, 0], [0.002, 0]], 5).length, 2);
// un tramo recto que cruza el punto: dos mitades que salen de él, recortables por distancia
const cruce = mitades([[[-58.41, -34.6], [-58.4, -34.6], [-58.39, -34.6]]], p);
assert.strictEqual(cruce.length, 2);
assert(cruce.every((m) => m[0].d === 0 && Math.abs(m[1].d - 917) < 2));
const medio = recortar(cruce[0], cruce[0][1].d / 2);
assert.strictEqual(medio.length, 2);
assert(Math.abs(medio[1][0] + 58.395) < 1e-9);
assert.deepStrictEqual(recortar(cruce[0], -1), []);
assert.strictEqual(recortar(cruce[0], Infinity).length, 2);

assert.strictEqual(DATOS.barrios.length, 48);
assert.strictEqual(barrioDe([-58.40197, -34.59182], DATOS.barrios), "Recoleta");
assert.strictEqual(barrioDe([0, 0], DATOS.barrios), undefined);
for (const b of DATOS.barrios) assert(PRECIOS[b.properties.nombre], "sin precio: " + b.properties.nombre);
// alquileres: cada nombre es un barrio del mapa, con [1, 2, 3 ambientes] en pesos por m² por mes creíbles o null
const ALQUILERES = require("./alquileres.js");
for (const [n, v] of Object.entries(ALQUILERES)) {
  assert(PRECIOS[n], "alquiler de un barrio que no existe: " + n);
  assert.strictEqual(v.length, 3, "faltan columnas en " + n);
  for (const x of v) assert(x === null || (x > 5000 && x < 60000), "alquiler raro en " + n + ": " + x);
}
assert.strictEqual(Object.keys(ALQUILERES).length, 36);
// Palermo, 2 ambientes: 871.765 por unidad de 43 m² en el cuadro
assert.strictEqual(ALQUILERES.Palermo[1], Math.round(871765 / 43));
const hosp = cercanos(DATOS.recorridos, [-58.40197, -34.59182], 400);
assert(hosp.length > 0);
console.log("ok. Líneas a 400 m del Hospital Alemán:",
  [...new Set(hosp.map((r) => r.l))].sort((a, b) => a - b).join(" "));
