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

if (typeof module !== "undefined") module.exports = { formatearDireccion, leerPuntos, textoSobre, mezclar };
