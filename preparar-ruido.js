// Genera ruido-dia.png, ruido-noche.png y ruido.js: node --max-old-space-size=4096 preparar-ruido.js <carpeta>
// La carpeta tiene medicion_de_ruido_diurno.geojson y medicion_de_ruido_nocturno.geojson, el Mapa de Ruido 2025
// de la Agencia de Protección Ambiental en data.buenosaires.gob.ar (CC BY 2.5 AR). Son ~190 MB de polígonos:
// se rasterizan a una grilla de PASO metros. Cada píxel guarda el piso de su franja en dBA (30, 35, ... 90); 0 es sin dato
const fs = require("fs");
const path = require("path");
const zlib = require("zlib");

const dir = process.argv[2];
if (!dir) throw new Error("Uso: node preparar-ruido.js <carpeta>");
const PASO = 10; // metros por píxel: las calles tienen 10 a 30 m de ancho
const OESTE = -58.54, ESTE = -58.33, SUR = -34.71, NORTE = -34.52;
const KY = 111320, KX = KY * Math.cos((-34.6 * Math.PI) / 180);
const dx = PASO / KX, dy = PASO / KY;
const ANCHO = Math.ceil((ESTE - OESTE) / dx), ALTO = Math.ceil((NORTE - SUR) / dy);

function rasterizar(archivo) {
  const grilla = new Uint8Array(ANCHO * ALTO);
  const { features } = JSON.parse(fs.readFileSync(path.join(dir, archivo), "utf8").replace(/^\uFEFF/, ""));
  for (const f of features) {
    if (!f.geometry) continue;
    const v = +f.properties.dba_low;
    const poligonos = f.geometry.type === "Polygon" ? [f.geometry.coordinates] : f.geometry.coordinates;
    for (const anillos of poligonos) {
      // par-impar por fila: los cruces de todos los anillos (los huecos restan solos)
      const cruces = new Map();
      for (const anillo of anillos)
        for (let i = 1; i < anillo.length; i++) {
          const [x1, y1] = anillo[i - 1], [x2, y2] = anillo[i];
          if (y1 === y2) continue;
          // filas cuyo centro (lat) queda entre y1 e y2
          const desde = Math.ceil((NORTE - Math.max(y1, y2)) / dy - 0.5), hasta = Math.floor((NORTE - Math.min(y1, y2)) / dy - 0.5);
          for (let r = Math.max(0, desde); r <= Math.min(ALTO - 1, hasta); r++) {
            const y = NORTE - (r + 0.5) * dy;
            if ((y1 > y) === (y2 > y)) continue; // el borde superior no cuenta dos veces
            const x = x1 + ((y - y1) / (y2 - y1)) * (x2 - x1);
            (cruces.get(r) ?? cruces.set(r, []).get(r)).push(x);
          }
        }
      for (const [r, xs] of cruces) {
        xs.sort((a, b) => a - b);
        for (let k = 0; k + 1 < xs.length; k += 2) {
          const c0 = Math.max(0, Math.ceil((xs[k] - OESTE) / dx - 0.5)), c1 = Math.min(ANCHO - 1, Math.floor((xs[k + 1] - OESTE) / dx - 0.5));
          for (let c = c0; c <= c1; c++) if (grilla[r * ANCHO + c] < v) grilla[r * ANCHO + c] = v;
        }
      }
    }
  }
  return grilla;
}

// PNG en escala de grises de 8 bits, sin dependencias
const CRC = Array.from({ length: 256 }, (_, n) => { for (let k = 0; k < 8; k++) n = n & 1 ? 0xedb88320 ^ (n >>> 1) : n >>> 1; return n >>> 0; });
const crc = (b) => { let c = 0xffffffff; for (const x of b) c = CRC[(c ^ x) & 255] ^ (c >>> 8); return (c ^ 0xffffffff) >>> 0; };
function trozo(tipo, datos) {
  const largo = Buffer.alloc(4), cola = Buffer.alloc(4), cuerpo = Buffer.concat([Buffer.from(tipo), datos]);
  largo.writeUInt32BE(datos.length);
  cola.writeUInt32BE(crc(cuerpo));
  return Buffer.concat([largo, cuerpo, cola]);
}
function png(grilla) {
  const cabecera = Buffer.alloc(13);
  cabecera.writeUInt32BE(ANCHO, 0);
  cabecera.writeUInt32BE(ALTO, 4);
  cabecera[8] = 8; // bits; tipo de color 0 (gris) y el resto en 0
  const filas = Buffer.alloc((ANCHO + 1) * ALTO);
  for (let r = 0; r < ALTO; r++) filas.set(grilla.subarray(r * ANCHO, (r + 1) * ANCHO), r * (ANCHO + 1) + 1);
  return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), trozo("IHDR", cabecera),
    trozo("IDAT", zlib.deflateSync(filas, { level: 9 })), trozo("IEND", Buffer.alloc(0))]);
}

for (const [archivo, salida] of [["medicion_de_ruido_diurno.geojson", "ruido-dia.png"], ["medicion_de_ruido_nocturno.geojson", "ruido-noche.png"]]) {
  const grilla = rasterizar(archivo);
  fs.writeFileSync(salida, png(grilla));
  const cuenta = {};
  for (const v of grilla) if (v) cuenta[v] = (cuenta[v] ?? 0) + 1;
  console.log(salida, `${ANCHO}x${ALTO}`, fs.statSync(salida).size, "bytes", cuenta);
}
fs.writeFileSync("ruido.js",
  "// Generado por preparar-ruido.js. Mapa de Ruido 2025, Agencia de Protección Ambiental, data.buenosaires.gob.ar (CC BY 2.5 AR)\n" +
  "// límites de ruido-dia.png y ruido-noche.png: cada píxel guarda el piso de su franja en dBA, 0 es sin dato\n" +
  `const RUIDO = ${JSON.stringify({ oeste: OESTE, este: ESTE, sur: SUR, norte: NORTE, ancho: ANCHO, alto: ALTO })};\n` +
  'if (typeof module !== "undefined") module.exports = RUIDO;\n');
