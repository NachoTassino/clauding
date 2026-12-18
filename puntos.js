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

if (typeof module !== "undefined") module.exports = { formatearDireccion, leerPuntos };
