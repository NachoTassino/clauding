const HOSPITAL = [-34.59182, -58.40197]; // Av. Pueyrredón 1640
const NOMBRES = ["departamentos", "casas", "PH"];
const $ = (id) => document.getElementById(id);
const tabs = [...document.querySelectorAll('[role="tab"]')];
const css = (v) => getComputedStyle(document.documentElement).getPropertyValue(v).trim();
const usd = (n) => "USD " + Math.round(n).toLocaleString("es-AR");

let tipo = 0;
const resaltar = [false, false, false]; // una opción por pestaña
let punto = HOSPITAL;
let elegida = null; // línea destacada
let guardados = [];
try { guardados = leerPuntos(localStorage.getItem("puntos")); } catch {}

const precio = (nombre, t = tipo) => {
  const [depto, casa, ph] = PRECIOS[nombre];
  return [depto, casa, ph ?? (depto + casa) / 2][t];
};

const mapa = L.map("mapa", { preferCanvas: true, zoomControl: false });
L.control.zoom({ position: "topright" }).addTo(mapa);
const fondo = L.tileLayer("", {
  attribution: "Mapa base &copy; Esri, OpenStreetMap",
  maxNativeZoom: 16, maxZoom: 19,
}).addTo(mapa);
const barrios = L.geoJSON(DATOS.barrios, {
  onEachFeature: (f, capa) => capa.bindTooltip("", { sticky: true }),
}).addTo(mapa);
// deja libre lo que tapan la tarjeta (a la izquierda) o la hoja (abajo, en celular)
const celular = innerWidth <= 760;
mapa.fitBounds(barrios.getBounds(), {
  paddingTopLeft: [celular ? 0 : 372, 72],
  paddingBottomRight: [0, celular ? innerHeight * 0.48 : 0],
}); // antes del círculo: su radio necesita una vista
new ResizeObserver(() => mapa.invalidateSize()).observe($("mapa"));
const rutas = L.layerGroup().addTo(mapa);
const circulo = L.circle(punto, { radius: 400, interactive: false }).addTo(mapa);
const marcador = L.marker(punto, {
  draggable: true,
  title: "Punto de interés",
  icon: L.divIcon({ className: "", iconSize: [20, 20], html: '<div class="marca-punto"></div>' }),
}).addTo(mapa);

// Como control de Leaflet queda apilada sobre la atribución y no propaga clics al mapa
const escala = L.control({ position: "bottomright" });
escala.onAdd = () => {
  L.DomEvent.disableClickPropagation($("escala"));
  return $("escala");
};
escala.addTo(mapa);

// Quintiles: cada color agrupa la misma cantidad de barrios
let cortes = [];
const color = (v) => css("--q" + (1 + cortes.filter((c) => v > c).length));

function pintarPrecios() {
  const orden = Object.keys(PRECIOS).map((n) => [n, precio(n)]).sort((a, b) => b[1] - a[1]);
  const asc = orden.map((x) => x[1]).reverse();
  cortes = [1, 2, 3, 4].map((i) => asc[Math.floor((i * asc.length) / 5) - 1]);

  barrios.eachLayer((capa) => {
    const n = capa.feature.properties.nombre;
    capa.setStyle({ fillColor: color(precio(n)), fillOpacity: 0.7, color: css("--borde-barrio"), weight: 1 });
    capa.setTooltipContent(`${n}<br><b>${usd(precio(n))}</b> por m²${tipo === 2 && PRECIOS[n][2] == null ? " (estimado)" : ""}`);
  });

  const limites = [asc[0], ...cortes, asc.at(-1)];
  $("leyenda").innerHTML = [0, 1, 2, 3, 4].map((i) =>
    `<li><span class="muestra" style="background:var(--q${i + 1})"></span>${usd(limites[i])} a ${usd(limites[i + 1])}</li>`).join("");
  $("ranking").innerHTML = orden.map(([n, v]) =>
    `<li><span class="muestra" style="background:${color(v)}"></span>${n}<b>${usd(v)}</b></li>`).join("");
  $("nota").textContent = tipo === 2
    ? "PH es una estimación: promedio entre departamento y casa de cada barrio. No es un dato de mercado"
    : `USD por m² publicado, ${NOMBRES[tipo]}`;
}

// Precio del barrio donde cae el punto, grande en el cartel
function pintarValor(lonlat) {
  const barrio = barrioDe(lonlat, DATOS.barrios);
  const fuerte = document.createElement("b");
  const detalle = document.createElement("span");
  fuerte.textContent = barrio ? usd(precio(barrio)) : "Sin precio";
  detalle.textContent = barrio
    ? `por m² de ${["departamento", "casa", "PH (estimado)"][tipo]} en ${barrio}`
    : "El punto está fuera de los barrios de CABA";
  if (barrio && tipo === 2 && PRECIOS[barrio][2] != null) detalle.textContent = `por m² de PH en ${barrio}`;
  $("valor").replaceChildren(fuerte, detalle);
}

function pintarRutas() {
  const metros = +$("rango").value;
  const lonlat = [punto[1], punto[0]];
  rutas.clearLayers();
  circulo.setLatLng(punto).setRadius(metros).setStyle({ color: css("--texto"), weight: 1.5, fillOpacity: 0.08 });
  $("rango-valor").textContent = metros + " m";

  pintarValor(lonlat);
  $("lineas").replaceChildren();
  $("resumen").textContent = "";
  if (!resaltar[tipo]) return;

  const cerca = cercanos(DATOS.recorridos, lonlat, metros);
  const lineas = [...new Set(cerca.map((r) => r.l))].sort((a, b) => a.localeCompare(b, "es", { numeric: true }));
  if (!lineas.includes(elegida)) elegida = null;
  $("resumen").textContent = lineas.length
    ? `${lineas.length} ${lineas.length === 1 ? "línea" : "líneas"} a ${metros} m o menos, ida y vuelta`
    : "Ninguna línea tiene ida y vuelta en este rango. Probá ampliarlo";

  // La línea elegida se dibuja al final para quedar arriba
  for (const r of [...cerca].sort((a) => (a.l === elegida ? 1 : -1))) {
    const tramos = Object.values(r.s).flat().map((t) => t.map(([x, y]) => [y, x]));
    const activa = r.l === elegida;
    const opacidad = elegida && !activa ? 0.25 : 1;
    // Borde debajo de la elegida: los amarillos y grises no se pierden en el mapa
    if (activa) L.polyline(tramos, { color: css("--texto"), weight: 8, interactive: false }).addTo(rutas);
    L.polyline(tramos, { color: activa ? COLORES[r.l] ?? css("--sin-color") : css("--recorrido"), weight: activa ? 5 : 2.5, opacity: opacidad }).bindTooltip(`Línea ${r.l}, ramal ${r.r}`, { sticky: true }).addTo(rutas);
  }

  for (const l of lineas) {
    const b = document.createElement("button");
    b.type = "button";
    b.textContent = l;
    if (COLORES[l]) {
      b.style.setProperty("--chapa", COLORES[l]);
      b.style.setProperty("--sobre-chapa", textoSobre(COLORES[l]));
    } else b.title = "Sin color cargado";
    b.setAttribute("aria-pressed", l === elegida);
    b.setAttribute("aria-label", "Destacar línea " + l);
    b.onclick = () => {
      elegida = elegida === l ? null : l;
      pintarRutas();
      [...$("lineas").children].find((x) => x.textContent === l).focus();
    };
    const li = document.createElement("li");
    li.append(b);
    $("lineas").append(li);
  }
}

function elegirTab(t) {
  tipo = t;
  tabs.forEach((b, i) => {
    b.setAttribute("aria-selected", i === t);
    b.tabIndex = i === t ? 0 : -1;
  });
  $("panel").setAttribute("aria-labelledby", "tab-" + t);
  $("resaltar").checked = resaltar[t];
  pintarPrecios();
  pintarRutas();
}

function aplicarTema(tema) {
  document.documentElement.dataset.tema = tema;
  $("tema").textContent = tema === "claro" ? "Modo oscuro" : "Modo claro";
  fondo.setUrl(`https://server.arcgisonline.com/ArcGIS/rest/services/Canvas/World_${tema === "claro" ? "Light" : "Dark"}_Gray_Base/MapServer/tile/{z}/{y}/{x}`);
  try { localStorage.setItem("tema", tema); } catch {}
  elegirTab(tipo);
}

const direcciones = new Map(); // caché: el mismo punto no se consulta dos veces
let espera;

// Nominatim admite como mucho 1 consulta por segundo
function ubicar() {
  clearTimeout(espera);
  const [lat, lon] = punto.map((v) => v.toFixed(5));
  const clave = lat + "," + lon;
  const mostrar = (lineas) => $("direccion").replaceChildren(...lineas.map((t) => {
    const p = document.createElement("p");
    p.textContent = t;
    return p;
  }));
  if (direcciones.has(clave)) return mostrar(direcciones.get(clave));
  mostrar(["Buscando la dirección…"]);
  espera = setTimeout(async () => {
    const vigente = () => clave === punto.map((v) => v.toFixed(5)).join(",");
    try {
      const r = await fetch(`https://nominatim.openstreetmap.org/reverse?format=jsonv2&zoom=18&accept-language=es&lat=${lat}&lon=${lon}`);
      if (!r.ok) throw new Error(r.status);
      const lineas = formatearDireccion((await r.json()).address);
      direcciones.set(clave, lineas);
      if (vigente()) mostrar(lineas);
    } catch {
      if (vigente()) mostrar(["No se pudo obtener la dirección"]);
    }
  }, 1000);
}

function mover(latlng, nombre) {
  punto = latlng ? [latlng.lat, latlng.lng] : HOSPITAL;
  marcador.setLatLng(punto);
  const titulo = nombre ?? (latlng ? "Punto elegido" : "Hospital Alemán");
  $("punto").textContent = titulo;
  $("nombre").value = "";
  pintarRutas();
  ubicar();
}

function persistir() {
  try {
    localStorage.setItem("puntos", JSON.stringify(guardados));
    $("aviso").textContent = "";
  } catch {
    $("aviso").textContent = "El navegador no deja guardar: los puntos se pierden al cerrar la página";
  }
  pintarGuardados();
}

function pintarGuardados() {
  $("guardados").replaceChildren(...guardados.map((g, i) => {
    const ir = document.createElement("button");
    ir.type = "button";
    ir.textContent = g.nombre;
    ir.onclick = () => { mover({ lat: g.lat, lng: g.lon }, g.nombre); mapa.panTo(punto); };
    const borrar = document.createElement("button");
    borrar.type = "button";
    borrar.textContent = "Borrar";
    borrar.setAttribute("aria-label", "Borrar " + g.nombre);
    borrar.onclick = () => {
      if (!confirm(`¿Borrar "${g.nombre}"?`)) return;
      guardados.splice(i, 1);
      persistir();
    };
    const li = document.createElement("li");
    li.append(ir, borrar);
    return li;
  }));
  if (!guardados.length) $("guardados").innerHTML = '<li class="secundario">Todavía no guardaste ningún punto</li>';
}

$("guardar").onsubmit = (e) => {
  e.preventDefault();
  const calle = direcciones.get(punto.map((v) => v.toFixed(5)).join(","))?.[0];
  const nombre = $("nombre").value.trim() || calle || $("punto").textContent;
  guardados.push({ nombre, lat: punto[0], lon: punto[1] });
  $("nombre").value = "";
  persistir();
};

// Solo al enviar: Nominatim no permite autocompletar mientras se escribe
$("buscador").onsubmit = async (e) => {
  e.preventDefault();
  const q = $("consulta").value.trim();
  if (!q) return;
  const boton = e.target.querySelector("button");
  boton.disabled = true;
  $("resultados").replaceChildren();
  $("estado").textContent = "Buscando…";
  try {
    const r = await fetch("https://nominatim.openstreetmap.org/search?format=jsonv2&addressdetails=1&limit=5&accept-language=es&countrycodes=ar&bounded=1&viewbox=-58.532,-34.526,-58.335,-34.706&q=" + encodeURIComponent(q));
    if (!r.ok) throw new Error(r.status);
    const lugares = await r.json();
    $("estado").textContent = lugares.length ? "" : "Sin resultados. Probá con calle y altura";
    $("resultados").replaceChildren(...lugares.map((l) => {
      const b = document.createElement("button");
      b.type = "button";
      b.textContent = [...new Set([l.name, ...formatearDireccion(l.address)].filter(Boolean))].join(", ");
      b.onclick = () => {
        mover({ lat: +l.lat, lng: +l.lon }, b.textContent);
        mapa.setView(punto, 16);
        cerrarBusqueda();
      };
      const li = document.createElement("li");
      li.append(b);
      return li;
    }));
  } catch {
    $("estado").textContent = "No se pudo buscar. Revisá la conexión y probá de nuevo";
  } finally {
    boton.disabled = false;
  }
};
function cerrarBusqueda() {
  $("resultados").replaceChildren();
  $("estado").textContent = "";
}
$("buscador").onkeydown = (e) => { if (e.key === "Escape") cerrarBusqueda(); };

tabs.forEach((b, i) => {
  b.onclick = () => elegirTab(i);
  b.onkeydown = (e) => {
    const paso = { ArrowRight: 1, ArrowLeft: -1 }[e.key];
    if (!paso) return;
    const sig = (i + paso + tabs.length) % tabs.length;
    elegirTab(sig);
    tabs[sig].focus();
  };
});
$("resaltar").onchange = (e) => { resaltar[tipo] = e.target.checked; pintarRutas(); };
$("rango").oninput = pintarRutas;
$("tema").onclick = () => aplicarTema(document.documentElement.dataset.tema === "claro" ? "oscuro" : "claro");
mapa.on("click", (e) => mover(e.latlng));
marcador.on("dragend", () => mover(marcador.getLatLng()));

let guardado = "claro";
try { guardado = localStorage.getItem("tema") === "oscuro" ? "oscuro" : "claro"; } catch {}
aplicarTema(guardado);
pintarGuardados();
mover();
