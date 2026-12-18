// "address" de Nominatim → líneas de texto. Omite lo que falte.
function formatearDireccion(a = {}) {
  const calle = a.road || a.pedestrian || a.footway;
  return [
    calle ? [calle, a.house_number].filter(Boolean).join(" ") : "Sin calle en este punto",
    [a.suburb || a.neighbourhood || a.city_district, a.postcode].filter(Boolean).join(", "),
  ].filter(Boolean);
}

// Lo guardado en el navegador puede estar corrupto: solo pasan puntos completos.
function leerPuntos(texto) {
  try {
    const lista = JSON.parse(texto);
    return Array.isArray(lista)
      ? lista.filter((p) => p && typeof p.nombre === "string" && Number.isFinite(p.lat) && Number.isFinite(p.lon))
      : [];
  } catch {
    return [];
  }
}

// Negro o blanco, el que más contraste con el fondo "#rrggbb"
function textoSobre(hex) {
  const [r, g, b] = [1, 3, 5].map((i) => {
    const c = parseInt(hex.slice(i, i + 2), 16) / 255;
    return c <= 0.04045 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4;
  });
  return 0.2126 * r + 0.7152 * g + 0.0722 * b > 0.179 ? "#000000" : "#ffffff";
}

// Color intermedio entre dos "#rrggbb", t de 0 a 1
const mezclar = (a, b, t) => "#" + [1, 3, 5].map((i) =>
  Math.round(parseInt(a.slice(i, i + 2), 16) * (1 - t) + parseInt(b.slice(i, i + 2), 16) * t).toString(16).padStart(2, "0")).join("");

// Número escrito a la argentina: "150.000", "1.500,50", "75,5" o "75.5". NaN si no es un número positivo.
// Un punto seguido de grupos de 3 cifras es separador de miles; si no, el punto es decimal
function leerNumero(texto) {
  const s = String(texto).replace(/\s|usd|u\$s|\$|m²|m2/gi, "");
  if (!/^\d[\d.,]*$/.test(s)) return NaN;
  const limpio = s.includes(",")
    ? s.replace(/\./g, "").replace(",", ".")
    : /^\d{1,3}(\.\d{3})+$/.test(s) ? s.replace(/\./g, "") : s;
  const n = Number(limpio);
  return n > 0 ? n : NaN;
}

// Puntos de miles mientras se escribe: "150000" → "150.000". La coma es el decimal (hasta 2 cifras)
function conMiles(texto) {
  const [entero, ...resto] = texto.replace(/[^\d,]/g, "").split(",");
  const miles = entero.replace(/^0+(?=\d)/, "").replace(/\B(?=(\d{3})+(?!\d))/g, ".");
  return resto.length ? (miles || "0") + "," + resto.join("").slice(0, 2) : miles;
}

// USD por m² de una propiedad y cuánto se aparta del promedio del barrio (0.1 = 10 % por encima)
function comparar(valor, metros, promedio) {
  const porM2 = valor / metros;
  return { porM2, dif: porM2 / promedio - 1 };
}

// Líneas de subte que combinan (un transbordo) con alguna de `lineas` y no están entre ellas, por orden alfabético.
// combinaciones: [estación, línea, estación, línea]
function combinan(lineas, combinaciones) {
  const otras = new Set();
  for (const [, a, , b] of combinaciones) {
    if (lineas.includes(a)) otras.add(b);
    if (lineas.includes(b)) otras.add(a);
  }
  return [...otras].filter((l) => !lineas.includes(l)).sort();
}

if (typeof module !== "undefined") module.exports = { formatearDireccion, leerPuntos, textoSobre, mezclar, leerNumero, conMiles, comparar, combinan };
