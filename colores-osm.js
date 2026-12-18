// Genera colores.js con el color de cada línea según OpenStreetMap: node colores-osm.js
const fs = require("fs");
const path = require("path");

const HEX = { red: "#c8102e", blue: "#1f4fa3", green: "#2e8b3d", yellow: "#f2c200", gray: "#8a8d8f",
  teal: "#00838a", black: "#1a1a1a", white: "#ffffff", brown: "#7a4a24", orange: "#e8710a",
  khaki: "#c3b56b", lightblue: "#8cc8ea" };
const aHex = (c) => (/^#[0-9a-f]{6}$/i.test(c) ? c.toLowerCase() : HEX[c.trim().toLowerCase()]);

// "39-1", "195C" → línea base; manda la ref exacta y, si no está, el color más repetido entre variantes
function elegir(relaciones) {
  const exactas = new Map(), variantes = new Map();
  for (const { tags } of relaciones) {
    const color = aHex((tags.colour || tags.color || "").split(/[\/;]/)[0]);
    const base = /^\d+/.exec(tags.ref || "")?.[0];
    if (!color || !base) continue;
    const destino = tags.ref === base ? exactas : variantes;
    const cuenta = destino.get(base) || destino.set(base, {}).get(base);
    cuenta[color] = (cuenta[color] || 0) + 1;
  }
  return Object.fromEntries([...new Map([...variantes, ...exactas])]
    .map(([l, cuenta]) => [l, Object.entries(cuenta).sort((a, b) => b[1] - a[1])[0][0]]));
}

async function main() {
  const r = await fetch("https://overpass-api.de/api/interpreter", {
    method: "POST",
    headers: { "User-Agent": "mapa-caba-local" },
    body: new URLSearchParams({ data: "[out:json][timeout:80];relation[route=bus](-34.71,-58.54,-34.52,-58.33);out tags;" }),
  });
  if (!r.ok) throw new Error("Overpass respondió " + r.status);
  const colores = elegir((await r.json()).elements);
  if (Object.keys(colores).length < 100) throw new Error("Respuesta incompleta, no se sobrescribe colores.js");
  fs.writeFileSync(path.join(__dirname, "colores.js"),
    "// Generado por colores-osm.js. Datos © OpenStreetMap contributors (ODbL)\n" +
    "const COLORES = " + JSON.stringify(colores) + ";\nif (typeof module !== \"undefined\") module.exports = COLORES;\n");
  console.log(Object.keys(colores).length + " líneas con color");
}

if (require.main === module) main();
module.exports = { elegir };
