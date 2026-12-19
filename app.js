const HOSPITAL = [-34.59182, -58.40197]; // Av. Pueyrredón 1640
const NOMBRES = ["departamentos", "casas", "PH"];
const $ = (id) => document.getElementById(id);
const tabs = [...document.querySelectorAll('[role="tab"]')];
const TIPOS = tabs.map((b) => b.textContent); // en alquiler las pestañas cambian de nombre y vuelven a estos
const css = (v) => getComputedStyle(document.documentElement).getPropertyValue(v).trim();
const usd = (n) => "USD " + Math.round(n).toLocaleString("es-AR");

// Movimiento: una sola curva (la de estilo.css) y nada si el sistema pide reducirlo
const quieto = matchMedia("(prefers-reduced-motion: reduce)");
const CURVA = css("--curva");
const suave = (t) => 1 - (1 - t) ** 3; // la misma curva, aproximada, para lo que se anima cuadro a cuadro
// Llama paso(0..1) en cada cuadro durante `ms`; devuelve con qué cortarla
function animar(ms, paso) {
  if (quieto.matches || ms <= 0) { paso(1); return () => {}; }
  const inicio = performance.now();
  let id;
  const cuadro = (ahora) => {
    const t = Math.min(1, Math.max(0, (ahora - inicio) / ms)); // el cuadro puede llevar una hora previa
    paso(suave(t));
    if (t < 1) id = requestAnimationFrame(cuadro);
  };
  paso(0);
  id = requestAnimationFrame(cuadro);
  return () => cancelAnimationFrame(id);
}
const moverEl = (el, cuadros, opciones) =>
  quieto.matches || !el ? null : el.animate(cuadros, { duration: 250, easing: CURVA, fill: "backwards", ...opciones });

let tipo = 0;
let resaltar = false; // el botón del colectivo: recorridos y rango a la vista
let punto = HOSPITAL;
let elegida = null; // línea destacada
let guardados = [];
let vistos = new Set(); // recorridos ya dibujados: solo los nuevos crecen desde el punto
let lineasVistas = new Set(); // ídem para las chapitas
let pararRutas = () => {}, pararCirculo = () => {}, pararBarrios = () => {}, pararPrecio = () => {};
let precioMostrado = 0;
let barrioPunto = null; // la calculadora sigue al barrio del punto hasta que se elija otro
let rango = 400; // metros; lo cambian el deslizador o el campo numérico
try { guardados = leerPuntos(localStorage.getItem("puntos")); } catch {}

const precio = (nombre, t = tipo) => {
  const [depto, casa, ph] = PRECIOS[nombre];
  return [depto, casa, ph ?? (depto + casa) / 2][t];
};
// modo alquiler: pesos por m² por mes; las pestañas pasan a ser 1, 2 y 3 ambientes. null: la fuente no tiene dato
let alquiler = false;
const AMBIENTES = ["1 ambiente", "2 ambientes", "3 ambientes"];
const cifra = (nombre) => (alquiler ? ALQUILERES[nombre]?.[tipo] ?? null : precio(nombre));
const plata = (v) => (alquiler ? "$ " + Math.round(v).toLocaleString("es-AR") : usd(v));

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
  paddingBottomRight: [0, celular ? innerHeight * 0.42 : 0],
}); // antes del círculo: su radio necesita una vista
new ResizeObserver(() => mapa.invalidateSize()).observe($("mapa"));
const rutas = L.layerGroup().addTo(mapa);
// Subte: en su propio panel, encima de los colectivos y debajo del punto. Se ve con el botón de transporte
mapa.createPane("subte").style.zIndex = 450;
const lienzoSubte = L.canvas({ pane: "subte" });
const subte = L.layerGroup();
// todas las líneas en cian; la elegida (con un clic en el mapa o en su chapita) toma su color oficial
const CIAN_SUBTE = "#01ffff";
// con una línea elegida, las demás (colectivo y subte) pasan a este magenta casi transparente y sin casco,
// para que se fundan con el mapa en vez de oscurecerlo
const ATENUADA = { color: "#ea027e", opacity: 0.15 };
// solo se ven las líneas con estaciones en el rango y, con el interruptor, las que combinan con ellas
let combinaciones = false;
const trazosSubte = {}, estacionesSubte = []; // trazosSubte: letra -> [casco, línea]
const gruposSubte = {}; // letra -> sus trazos y estaciones, para mostrarla u ocultarla entera
for (const [l, { tramos }] of Object.entries(SUBTE.lineas)) {
  gruposSubte[l] = L.layerGroup();
  const latlngs = tramos.map((t) => t.map(([x, y]) => [y, x]));
  // sin burbujear: el clic en la línea no mueve el punto
  const opciones = { pane: "subte", renderer: lienzoSubte, bubblingMouseEvents: false };
  const elegir = () => { elegida = elegida === l ? null : l; pintarRutas(); };
  // un casco del color del texto separa el cian de los barrios claros
  trazosSubte[l] = [L.polyline(latlngs, opciones), L.polyline(latlngs, opciones).bindTooltip(`Línea ${l} de subte`, { sticky: true })];
  trazosSubte[l].forEach((t) => t.on("click", elegir).addTo(gruposSubte[l]));
}
for (const [n, l, x, y] of SUBTE.estaciones)
  estacionesSubte.push(L.circleMarker([y, x], { pane: "subte", renderer: lienzoSubte, radius: 4, weight: 1.5, fillOpacity: 1 })
    .bindTooltip(`Estación ${n}, línea ${l}`).addTo(gruposSubte[l]));
function estiloSubte(visibles) {
  for (const [l, grupo] of Object.entries(gruposSubte)) visibles.includes(l) ? subte.addLayer(grupo) : subte.removeLayer(grupo);
  for (const [l, [casco, linea]] of Object.entries(trazosSubte)) {
    const activa = l === elegida, atenuada = elegida && !activa;
    casco.setStyle({ color: css("--texto"), weight: activa ? 8 : 6, opacity: atenuada ? 0 : 1 });
    linea.setStyle(atenuada ? { ...ATENUADA, weight: 4 } : { color: activa ? SUBTE.lineas[l].color : CIAN_SUBTE, weight: activa ? 5 : 4, opacity: 1 });
    if (activa) { casco.bringToFront(); linea.bringToFront(); }
  }
  // las estaciones siempre arriba de las líneas; las de una línea atenuada se atenúan con ella
  estacionesSubte.forEach((e, i) => {
    const tenue = elegida && SUBTE.estaciones[i][1] !== elegida ? ATENUADA.opacity : 1;
    e.setStyle({ color: css("--texto"), fillColor: css("--fondo"), opacity: tenue, fillOpacity: tenue }).bringToFront();
  });
}

// Trenes: como el subte, solo las líneas con estaciones en el rango. Dibujo de vía (trazo del texto con
// durmientes del fondo) hasta que se elige una, que toma su color; debajo del subte
mapa.createPane("trenes").style.zIndex = 440;
const lienzoTrenes = L.canvas({ pane: "trenes" });
const trenes = L.layerGroup();
const trazosTrenes = {}, gruposTrenes = {}, estacionesTrenes = []; // trazosTrenes: línea -> [vía, durmientes]
for (const [l, { tramos }] of Object.entries(TRENES.lineas)) {
  gruposTrenes[l] = L.layerGroup();
  const latlngs = tramos.map((t) => t.map(([x, y]) => [y, x]));
  const opciones = { pane: "trenes", renderer: lienzoTrenes, bubblingMouseEvents: false };
  const elegir = () => { elegida = elegida === l ? null : l; pintarRutas(); };
  trazosTrenes[l] = [L.polyline(latlngs, opciones).bindTooltip(`Tren ${l}`, { sticky: true }), L.polyline(latlngs, { ...opciones, interactive: false })];
  trazosTrenes[l].forEach((t) => t.on("click", elegir).addTo(gruposTrenes[l]));
}
for (const [n, l, x, y] of TRENES.estaciones)
  estacionesTrenes.push(L.circleMarker([y, x], { pane: "trenes", renderer: lienzoTrenes, radius: 4, weight: 1.5, fillOpacity: 1 })
    .bindTooltip(`Estación ${n}, tren ${l}`).addTo(gruposTrenes[l]));
function estiloTrenes(visibles) {
  for (const [l, grupo] of Object.entries(gruposTrenes)) visibles.includes(l) ? trenes.addLayer(grupo) : trenes.removeLayer(grupo);
  for (const [l, [via, durmientes]] of Object.entries(trazosTrenes)) {
    const activa = l === elegida, atenuada = elegida && !activa;
    via.setStyle(atenuada ? { ...ATENUADA, weight: 4 } : { color: activa ? TRENES.lineas[l].color : css("--texto"), weight: activa ? 6 : 5, opacity: 1 });
    durmientes.setStyle({ color: css("--fondo"), weight: 2, dashArray: "6 6", opacity: atenuada ? 0 : 1 });
    if (activa) { via.bringToFront(); durmientes.bringToFront(); }
  }
  // al revés que las del subte: rellenas del texto, para distinguirlas
  estacionesTrenes.forEach((e, i) => {
    const tenue = elegida && TRENES.estaciones[i][1] !== elegida ? ATENUADA.opacity : 1;
    e.setStyle({ color: css("--fondo"), fillColor: css("--texto"), opacity: tenue, fillOpacity: tenue }).bringToFront();
  });
}

// Mapa de ruido 2025: dos PNG en gris donde cada píxel es el piso de su franja en dBA (0, sin dato).
// ruido-worker.js los convierte en mapas de calor violeta apenas abre la página, sin trabarla; el botón
// muestra la capa con un fundido y Día/Noche cruza una con la otra.
// Mientras se ve, los barrios pierden su relleno de precio y la escala pasa a ser la del ruido
mapa.createPane("ruido").style.zIndex = 390;
let ruido = false, periodo = "dia";
const valoresRuido = {}; // "dia" | "noche" -> Uint8Array, un dBA por píxel
const capasRuido = {}; // "dia" | "noche" -> L.imageOverlay, cuando el worker la termina
const COLOR_RUIDO = "#3601fb";
const FRANJAS_RUIDO = [[55, "Menos de 60 dBA"], [60, "60 a 65 dBA"], [65, "65 a 70 dBA"], [70, "70 a 75 dBA"], [75, "75 a 80 dBA"], [80, "80 dBA o más"]];
const textoRuido = (v) => (!v ? "sin medición" : v >= 80 ? "80 dBA o más" : `${v} a ${v + 5} dBA`);
const trabajadorRuido = new Worker("ruido-worker.js");
trabajadorRuido.onmessage = ({ data: { p, valores, png, error } }) => {
  if (error) {
    // sin conexión o sin datos: el botón queda apagado y sin uso
    ruido = false;
    $("ruido-icono").disabled = true;
    $("ruido-icono").setAttribute("aria-pressed", false);
    $("ruido-icono").removeAttribute("aria-busy");
    mostrarRuido();
    elegirTab(tipo);
    return;
  }
  valoresRuido[p] = valores;
  // al mapa ya, invisible y decodificada, para que el fundido empiece en el primer cuadro
  capasRuido[p] = L.imageOverlay(URL.createObjectURL(png), [[RUIDO.sur, RUIDO.oeste], [RUIDO.norte, RUIDO.este]], { pane: "ruido", interactive: false, opacity: 0 }).addTo(mapa);
  capasRuido[p].getElement().decode().catch(() => {});
  if (ruido && p === periodo) $("ruido-icono").removeAttribute("aria-busy");
  if (ruido) { mostrarRuido(); elegirTab(tipo); } // se lo estaba esperando; con las dos, el ruido del punto
};
trabajadorRuido.postMessage(COLOR_RUIDO);
// Lleva cada capa a su opacidad: 1 la del momento elegido si el ruido está prendido, 0 las demás, desde la que
// tengan por si se corta un fundido a la mitad. Nunca salen del mapa: así no hay que volver a decodificarlas
const fundidosRuido = new Map(); // capa -> Animation en curso
function mostrarRuido() {
  for (const [p, capa] of Object.entries(capasRuido)) {
    const hasta = ruido && p === periodo ? 1 : 0;
    if (capa.options.opacity === hasta) continue;
    const desde = +getComputedStyle(capa.getElement()).opacity;
    fundidosRuido.get(capa)?.cancel();
    capa.setOpacity(hasta);
    fundidosRuido.set(capa, moverEl(capa.getElement(), [{ opacity: desde }, { opacity: hasta }], { duration: 450 }));
  }
}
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
  const orden = Object.keys(PRECIOS).map((n) => [n, cifra(n)]).filter((x) => x[1] != null).sort((a, b) => b[1] - a[1]);
  const asc = orden.map((x) => x[1]).reverse();
  cortes = [1, 2, 3, 4].map((i) => asc[Math.floor((i * asc.length) / 5) - 1]);

  // Al cambiar de pestaña o de tema los barrios pasan de su color al nuevo
  const cambios = [];
  barrios.eachLayer((capa) => {
    const n = capa.feature.properties.nombre, v = cifra(n);
    // sin datos: sin relleno y con borde punteado, para no confundirse con un gris de la escala
    const destino = v == null ? css("--sin-color") : color(v);
    const desde = /^#[0-9a-f]{6}$/i.test(capa.options.fillColor ?? "") ? capa.options.fillColor : destino;
    capa.setStyle(v == null
      ? { fillOpacity: 0, color: css("--secundario"), weight: 1, dashArray: "4 4" }
      : { fillOpacity: ruido ? 0 : 0.7, color: css("--borde-barrio"), weight: 1, dashArray: null });
    capa.setTooltipContent(v == null ? `${n}<br>Sin datos de alquiler`
      : alquiler ? `${n}<br><b>${plata(v)}</b> por m² por mes, ${AMBIENTES[tipo]}`
      : `${n}<br><b>${usd(v)}</b> por m²${tipo === 2 && PRECIOS[n][2] == null ? " (estimado)" : ""}`);
    cambios.push([capa, desde, destino]);
  });
  pararBarrios();
  pararBarrios = animar(400, (t) => cambios.forEach(([capa, a, b]) => capa.setStyle({ fillColor: mezclar(a, b, t) })));

  const limites = [asc[0], ...cortes, asc.at(-1)];
  const sinDatos = Object.keys(PRECIOS).length - orden.length;
  $("periodo").hidden = !ruido;
  $("escala").querySelector("summary").textContent = ruido ? "Ruido" : "Escala de precios";
  if (ruido) {
    // la muestra con la misma opacidad que en el mapa
    $("leyenda").innerHTML = FRANJAS_RUIDO.map(([desde, t]) =>
      `<li><span class="muestra" style="background:color-mix(in srgb, ${COLOR_RUIDO} ${Math.round(alfaRuido(desde + 2.5) * 100)}%, transparent)"></span>${t}</li>`).join("");
    $("leyenda").setAttribute("aria-label", `Ruido de ${periodo === "dia" ? "día" : "noche"} en dBA`);
  } else {
    $("leyenda").innerHTML = [0, 1, 2, 3, 4].map((i) =>
      `<li><span class="muestra" style="background:var(--q${i + 1})"></span>${plata(limites[i])} a ${plata(limites[i + 1])}</li>`).join("");
    if (sinDatos) $("leyenda").innerHTML += '<li><span class="muestra" style="background:none;border:1px dashed var(--secundario)"></span>Sin datos</li>';
    $("leyenda").setAttribute("aria-label", alquiler ? "Escala en pesos por m² por mes" : "Escala en USD por m²");
  }
  $("rank-nota").textContent = alquiler ? `Pesos por m² por mes, ${AMBIENTES[tipo]}` : `USD por m², ${NOMBRES[tipo]}`;
  $("ranking").innerHTML = orden.map(([n, v]) =>
    `<li><span class="muestra" style="background:${color(v)}"></span>${n}<b>${plata(v)}</b></li>`).join("");
  $("nota").textContent = alquiler
    ? `Pesos por m² por mes publicados, departamentos usados de ${AMBIENTES[tipo]}. Sin datos en ${sinDatos} barrios con poca oferta`
    : tipo === 2
    ? "PH es una estimación: promedio entre departamento y casa de cada barrio. No es un dato de mercado"
    : `USD por m² publicado, ${NOMBRES[tipo]}`;
}

// Precio del barrio donde cae el punto, grande en el cartel
function pintarValor(lonlat) {
  const barrio = barrioDe(lonlat, DATOS.barrios);
  const fuerte = document.createElement("b");
  const detalle = document.createElement("span");
  pararPrecio();
  const v = barrio ? cifra(barrio) : null;
  if (v != null) {
    // la cifra cuenta desde la anterior hasta la nueva
    const desde = precioMostrado, hasta = (precioMostrado = v);
    pararPrecio = animar(desde === hasta ? 0 : 500, (t) => (fuerte.textContent = plata(desde + (hasta - desde) * t)));
  } else fuerte.textContent = barrio ? "Sin datos" : "Sin precio";
  detalle.textContent = !barrio ? "El punto está fuera de los barrios de CABA"
    : alquiler ? (v == null ? `No hay suficientes avisos de ${AMBIENTES[tipo]} en ${barrio}` : `por m² por mes, ${AMBIENTES[tipo]} en ${barrio}`)
    : `por m² de ${["departamento", "casa", "PH (estimado)"][tipo]} en ${barrio}`;
  if (barrio && !alquiler && tipo === 2 && PRECIOS[barrio][2] != null) detalle.textContent = `por m² de PH en ${barrio}`;
  $("valor").replaceChildren(fuerte, detalle);
  // ruido a 60 m o menos (6 píxeles, media cuadra): el punto suele caer dentro de la manzana y la medición va por la calle
  $("ruido-punto").hidden = !(ruido && valoresRuido.dia && valoresRuido.noche);
  if (!$("ruido-punto").hidden) {
    const [dia, noche] = [valoresRuido.dia, valoresRuido.noche].map((v) => ruidoCerca(v, RUIDO, lonlat, 6));
    $("ruido-punto").textContent = dia || noche ? `Ruido: ${textoRuido(dia)} de día, ${textoRuido(noche)} de noche` : "Ruido: sin medición a menos de 60 m";
  }
  if (barrio && barrio !== barrioPunto) $("calc-barrio").value = barrioPunto = barrio;
  calcular();
}

// Calculadora: ¿la propiedad está por encima o por debajo del promedio del barrio?
$("calc-barrio").replaceChildren(...Object.keys(PRECIOS).sort((a, b) => a.localeCompare(b, "es")).map((n) => new Option(n, n)));
function calcular() {
  const barrio = $("calc-barrio").value;
  const promedio = cifra(barrio);
  const textoValor = $("calc-valor").value.trim(), textoM2 = $("calc-m2").value.trim();
  const valor = leerNumero(textoValor), m2 = leerNumero(textoM2);
  const malo = (textoValor && Number.isNaN(valor)) || (textoM2 && Number.isNaN(m2));
  const listo = textoValor && textoM2 && !malo && promedio != null;
  $("calc-error").textContent = malo ? "Escribí solo números, por ejemplo 150.000 o 62,5"
    : promedio == null ? `Sin datos de alquiler de ${AMBIENTES[tipo]} en ${barrio}` : "";
  $("calc-resultado").hidden = !listo;
  if (!listo) return;

  const { porM2, dif } = comparar(valor, m2, promedio);
  const pct = Math.round(Math.abs(dif) * 100) + " %";
  $("calc-por-m2").textContent = plata(porM2) + (alquiler ? " por m² por mes" : " por m²");
  $("calc-veredicto").textContent = Math.abs(dif) < 0.01 ? "En el promedio del barrio"
    : `${pct} ${dif < 0 ? "por debajo" : "por encima"} del promedio de ${alquiler ? AMBIENTES[tipo] : NOMBRES[tipo]} en ${barrio}`;
  $("calc-base").textContent = alquiler ? `Promedio: ${plata(promedio)} por m²`
    : `Promedio${tipo === 2 && PRECIOS[barrio][2] == null ? " estimado" : ""}: ${usd(promedio)}`;
  const tope = Math.max(porM2, promedio);
  $("barra-propia").style.transform = `scaleX(${porM2 / tope})`;
  $("barra-prom").style.transform = `scaleX(${promedio / tope})`;
}
// Calculadora, ranking y guardados comparten lugar: abrir una cierra la que estaba
const VENTANAS = { "calc-icono": "calculadora", "rank-icono": "ventana-ranking", "guard-icono": "ventana-guardados" };
let abierta = null; // el botón cuya ventana está a la vista
function ventana(boton, enfocar = true) {
  const previa = abierta;
  if (previa) {
    $(VENTANAS[previa]).hidden = true;
    $(previa).setAttribute("aria-expanded", false);
  }
  abierta = boton === previa ? null : boton;
  if (!abierta) return enfocar && $(previa).focus();
  const v = $(VENTANAS[abierta]);
  v.hidden = false;
  $(abierta).setAttribute("aria-expanded", true);
  moverEl(v, [{ opacity: 0, transform: "translateY(-8px)" }, { opacity: 1, transform: "none" }]);
  (abierta === "calc-icono" ? $("calc-valor") : v.querySelector(".cerrar")).focus();
}
for (const [boton, id] of Object.entries(VENTANAS)) {
  $(boton).onclick = () => ventana(boton);
  $(id).querySelector(".cerrar").onclick = () => ventana(boton);
  $(id).onkeydown = (e) => { if (e.key === "Escape") ventana(boton); };
}
// Los campos se formatean al escribir (150.000; 62,5) sin que el cursor salte
for (const campo of [$("calc-valor"), $("calc-m2")]) {
  campo.addEventListener("input", (e) => {
    // el punto ya separa miles: escribirlo se toma como la coma decimal (si no hay otra)
    if (e.data === ".") {
      const i = campo.selectionStart - 1, coma = campo.value.includes(",") ? "" : ",";
      campo.value = campo.value.slice(0, i) + coma + campo.value.slice(i + 1);
      campo.setSelectionRange(i + coma.length, i + coma.length);
    }
    const pegado = e.inputType === "insertFromPaste" ? leerNumero(campo.value) : NaN; // "62.5" pegado es decimal
    const cifrasAntes = campo.value.slice(0, campo.selectionStart).replace(/[^\d,]/g, "").length;
    campo.value = conMiles(Number.isNaN(pegado) ? campo.value : String(pegado).replace(".", ","));
    let pos = 0;
    for (let vistas = 0; pos < campo.value.length && vistas < cifrasAntes; pos++) if (/[\d,]/.test(campo.value[pos])) vistas++;
    campo.setSelectionRange(pos, pos);
  });
}
$("calc").oninput = calcular;
$("calc").onsubmit = (e) => e.preventDefault();

function pintarRutas() {
  const metros = rango;
  const lonlat = [punto[1], punto[0]];
  pararRutas();
  rutas.clearLayers();
  // el rango solo se dibuja con los colectivos encendidos
  circulo.setLatLng(punto).setStyle({ color: css("--texto"), weight: 1.5, opacity: +resaltar, fillOpacity: resaltar ? 0.08 : 0 });
  const r0 = circulo.getRadius();
  pararCirculo();
  pararCirculo = animar(r0 === metros ? 0 : 350, (t) => circulo.setRadius(r0 + (metros - r0) * t));

  pintarValor(lonlat);
  $("lineas").replaceChildren();
  $("resumen").textContent = "";
  for (const capa of [subte, trenes]) resaltar ? capa.addTo(mapa) : capa.remove();
  const estaciones = pintarEstaciones(lonlat, metros);
  if (!resaltar) {
    vistos = new Set();
    lineasVistas = new Set();
    return;
  }

  const cerca = cercanos(DATOS.recorridos, lonlat, metros);
  const lineas = [...new Set(cerca.map((r) => r.l))].sort((a, b) => a.localeCompare(b, "es", { numeric: true }));
  // líneas de subte con alguna estación en el rango y, con el interruptor, las que combinan con ellas:
  // van primero en las chapitas
  const subteCerca = [...new Set(estaciones.subte.map((e) => e[1]))].sort();
  const subteCombina = combinaciones ? combinan(subteCerca, SUBTE.combinaciones) : [];
  const subteVisible = [...subteCerca, ...subteCombina];
  const trenVisible = [...new Set(estaciones.trenes.map((e) => e[1]))].sort((a, b) => a.localeCompare(b, "es"));
  if (![...lineas, ...subteVisible, ...trenVisible].includes(elegida)) elegida = null;
  estiloSubte(subteVisible);
  estiloTrenes(trenVisible);
  const cuenta = (n, que) => `${n} ${n === 1 ? "línea" : "líneas"} de ${que}`;
  const partes = [
    subteCerca.length && cuenta(subteCerca.length, "subte") + (subteCombina.length ? ` (${subteCombina.length} más por combinación)` : ""),
    trenVisible.length && cuenta(trenVisible.length, "tren"),
    lineas.length && cuenta(lineas.length, "colectivo") + " con ida y vuelta",
  ].filter(Boolean);
  $("resumen").textContent = partes.length ? `${partes.slice(0, -1).join(", ")}${partes.length > 1 ? " y " : ""}${partes.at(-1)} a ${metros} m o menos`
    : "Ninguna línea de subte, tren ni colectivo en este rango. Probá ampliarlo";

  // La línea elegida se dibuja al final para quedar arriba
  const nuevas = [];
  const casco = css("--casco-recorrido");
  for (const r of [...cerca].sort((a) => (a.l === elegida ? 1 : -1))) {
    const crudos = Object.values(r.s).flat();
    const tramos = crudos.map((t) => t.map(([x, y]) => [y, x]));
    const activa = r.l === elegida;
    const nueva = !vistos.has(r);
    const atenuada = elegida && !activa;
    const capas = [];
    // Borde debajo de la elegida: los amarillos y grises no se pierden en el mapa
    if (activa) capas.push(L.polyline(nueva ? [] : tramos, { color: css("--texto"), weight: 8, interactive: false }).addTo(rutas));
    // en claro el lima necesita un casco oscuro para verse sobre los barrios claros
    else if (casco !== "none" && !atenuada) capas.push(L.polyline(nueva ? [] : tramos, { color: casco, weight: 4.5, interactive: false }).addTo(rutas));
    capas.push(L.polyline(nueva ? [] : tramos, atenuada ? { ...ATENUADA, weight: 2.5 }
      : { color: activa ? COLORES[r.l] ?? css("--sin-color") : css("--recorrido"), weight: activa ? 5 : 2.5, opacity: 1 }).bindTooltip(`Línea ${r.l}, ramal ${r.r}`, { sticky: true }).addTo(rutas));
    if (nueva) nuevas.push({ capas, mitades: mitades(crudos, lonlat) });
  }
  vistos = new Set(cerca);
  // Los recorridos nuevos salen del punto y avanzan a lo largo de su trazado
  if (nuevas.length) {
    const lejos = Math.max(...nuevas.flatMap((n) => n.mitades.map((m) => m.at(-1).d)));
    pararRutas = animar(1400, (t) => {
      for (const n of nuevas) {
        const visibles = n.mitades.map((m) => recortar(m, t * lejos).map(([x, y]) => [y, x]));
        n.capas.forEach((c) => c.setLatLngs(visibles));
      }
    });
  }

  const previas = lineasVistas;
  const chapas = [...subteVisible, ...trenVisible, ...lineas]; // subte, tren y colectivo
  lineasVistas = new Set(chapas);
  let orden = 0;

  chapas.forEach((l, i) => {
    const esSubte = i < subteVisible.length, porCombinacion = esSubte && i >= subteCerca.length;
    const esTren = !esSubte && i < subteVisible.length + trenVisible.length;
    const color = esSubte ? SUBTE.lineas[l].color : esTren ? TRENES.lineas[l].color : COLORES[l];
    const b = document.createElement("button");
    b.type = "button";
    b.textContent = l;
    b.dataset.linea = l;
    if (esSubte) b.className = porCombinacion ? "subte combina" : "subte";
    if (esTren) b.className = "tren";
    // dónde se combina: la estación de la línea cercana en cada transbordo
    if (porCombinacion) b.title = "Combina en " + SUBTE.combinaciones.flatMap(([ea, a, eb, bb]) =>
      a === l && subteCerca.includes(bb) ? [`${eb} (${bb})`] : bb === l && subteCerca.includes(a) ? [`${ea} (${a})`] : []).join(" y ");
    if (color) {
      b.style.setProperty("--chapa", color);
      b.style.setProperty("--sobre-chapa", textoSobre(color));
    } else b.title = "Sin color cargado";
    b.setAttribute("aria-pressed", l === elegida);
    b.setAttribute("aria-label", esTren ? `Destacar tren ${l}` : `Destacar línea ${l}${esSubte ? " de subte" : ""}${porCombinacion ? ", " + b.title.toLowerCase() : ""}`);
    b.onclick = () => {
      elegida = elegida === l ? null : l;
      pintarRutas();
      $("lineas").querySelector(`[data-linea="${l}"]`)?.focus();
    };
    const li = document.createElement("li");
    li.append(b);
    $("lineas").append(li);
    if (!previas.has(l))
      moverEl(li, [{ opacity: 0, transform: "scale(0.8)" }, { opacity: 1, transform: "none" }], { delay: 40 * orden++ });
  });
}

// Estaciones de subte y de tren en el rango, de la más cercana a la más lejana, con su línea y la distancia
function pintarEstaciones(lonlat, metros) {
  $("subte-resumen").textContent = "";
  $("estaciones").replaceChildren();
  if (!resaltar) return { subte: [], trenes: [] };
  const cerca = { subte: estacionesCerca(SUBTE.estaciones, lonlat, metros), trenes: estacionesCerca(TRENES.estaciones, lonlat, metros) };
  const de = (n, que) => n && `${n} ${n === 1 ? "estación" : "estaciones"} de ${que}`;
  const partes = [de(cerca.subte.length, "subte"), de(cerca.trenes.length, "tren")].filter(Boolean);
  $("subte-resumen").textContent = partes.length ? `${partes.join(" y ")} a ${metros} m o menos` : "Ninguna estación de subte ni de tren en este rango";
  const todas = [...cerca.subte.map((e) => [...e, false]), ...cerca.trenes.map((e) => [...e, true])].sort((a, b) => a[2] - b[2]);
  $("estaciones").replaceChildren(...todas.map(([n, l, d, tren]) => {
    const li = document.createElement("li");
    // la línea: letra en un círculo para el subte, nombre en un rectángulo para el tren
    const linea = document.createElement("span");
    linea.className = tren ? "letra-tren" : "letra-subte";
    linea.textContent = l;
    linea.setAttribute("aria-label", tren ? "Tren " + l : "Línea " + l);
    const color = (tren ? TRENES : SUBTE).lineas[l].color;
    linea.style.setProperty("--chapa", color);
    linea.style.setProperty("--sobre-chapa", textoSobre(color));
    const metrosTxt = document.createElement("b");
    metrosTxt.textContent = Math.round(d / 10) * 10 + " m";
    li.append(linea, n, metrosTxt);
    return li;
  }));
  return cerca;
}

function elegirTab(t) {
  tipo = t;
  tabs.forEach((b, i) => {
    b.setAttribute("aria-selected", i === t);
    b.tabIndex = i === t ? 0 : -1;
  });
  $("panel").setAttribute("aria-labelledby", "tab-" + t);
  pintarPrecios();
  pintarRutas();
}

function aplicarTema(tema) {
  document.documentElement.dataset.tema = tema;
  const otro = tema === "claro" ? "Modo oscuro" : "Modo claro";
  $("tema").setAttribute("aria-label", otro);
  $("tema").title = otro;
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
  moverEl(marcador.getElement()?.firstChild, [{ transform: "scale(0.3)" }, { transform: "scale(1.15)", offset: 0.6 }, { transform: "none" }], { duration: 350 });
  circulo.setRadius(0); // el rango se abre desde el punto
  vistos = new Set();
  lineasVistas = new Set();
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
  $("guardados").replaceChildren(...guardados.map((g) => {
    const ir = document.createElement("button");
    ir.type = "button";
    ir.textContent = g.nombre;
    ir.onclick = () => {
      mover({ lat: g.lat, lng: g.lon }, g.nombre);
      mapa.panTo(punto);
      if (celular) ventana(abierta, false); // en el celular la ventana tapa el mapa
    };
    const borrar = document.createElement("button");
    borrar.type = "button";
    borrar.textContent = "Borrar";
    borrar.setAttribute("aria-label", "Borrar " + g.nombre);
    borrar.onclick = async () => {
      if (!confirm(`¿Borrar "${g.nombre}"?`)) return;
      await moverEl(li, [{ opacity: 1 }, { opacity: 0, transform: "translateX(16px)" }], { duration: 200, fill: "forwards" })?.finished;
      guardados.splice(guardados.indexOf(g), 1);
      persistir();
    };
    const li = document.createElement("li");
    li.append(ir, borrar);
    return li;
  }));
  if (!guardados.length) $("guardados").innerHTML = '<li class="secundario">Todavía no guardaste ningún punto. Elegí uno en el mapa y guardalo desde el panel</li>';
}

$("guardar").onsubmit = (e) => {
  e.preventDefault();
  const calle = direcciones.get(punto.map((v) => v.toFixed(5)).join(","))?.[0];
  const nombre = $("nombre").value.trim() || calle || $("punto").textContent;
  guardados.push({ nombre, lat: punto[0], lon: punto[1] });
  $("nombre").value = "";
  persistir();
  // la fila nueva entra desde arriba con un fondo del acento que se apaga
  moverEl($("guardados").lastElementChild, [
    { opacity: 0, transform: "translateY(-8px)", backgroundColor: css("--accion") + "80" },
    { opacity: 1, transform: "none", backgroundColor: css("--accion") + "80", offset: 0.4 },
    { backgroundColor: css("--accion") + "00" },
  ], { duration: 900 });
  // el ícono de guardados salta para mostrar adónde fue
  moverEl($("guard-icono"), [{ transform: "none" }, { transform: "translateY(-6px)", offset: 0.4 }, { transform: "none" }], { duration: 400 });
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
$("ruido-icono").onclick = () => {
  ruido = !ruido;
  $("ruido-icono").setAttribute("aria-pressed", ruido);
  // si el worker todavía no terminó, el botón espera atenuado y la capa entra cuando llega
  if (ruido && !capasRuido[periodo]) $("ruido-icono").setAttribute("aria-busy", true);
  else $("ruido-icono").removeAttribute("aria-busy");
  mostrarRuido();
  elegirTab(tipo); // barrios sin relleno, escala del ruido y ruido del punto
};
for (const b of $("periodo").querySelectorAll("button"))
  b.onclick = () => {
    periodo = b.dataset.periodo;
    $("periodo").querySelectorAll("button").forEach((x) => x.setAttribute("aria-pressed", x === b));
    mostrarRuido();
    pintarPrecios();
  };
$("combinaciones").onclick = () => {
  combinaciones = !combinaciones;
  $("combinaciones").setAttribute("aria-checked", combinaciones);
  pintarRutas();
};
$("bus-icono").onclick = () => {
  resaltar = !resaltar;
  $("bus-icono").setAttribute("aria-pressed", resaltar);
  $("colectivos").hidden = !resaltar;
  if (resaltar) {
    circulo.setRadius(0); // el rango se abre desde el punto
    moverEl($("colectivos"), [{ opacity: 0, transform: "translateY(-4px)" }, { opacity: 1, transform: "none" }]);
  }
  pintarRutas();
};
// El campo acepta cualquier metro entre 100 y 1500; mientras se escribe solo aplica valores válidos
const fijarRango = (n) => {
  rango = n;
  $("rango").value = $("rango-num").value = n;
  pintarRutas();
};
$("rango").oninput = (e) => fijarRango(+e.target.value);
$("rango-num").oninput = (e) => {
  const n = Math.round(+e.target.value);
  if (e.target.value !== "" && n >= 100 && n <= 1500 && n !== rango) fijarRango(n);
};
$("rango-num").onchange = (e) => {
  const n = Math.round(+e.target.value);
  fijarRango(e.target.value === "" || !Number.isFinite(n) ? rango : Math.min(1500, Math.max(100, n)));
};
// ocultar la tarjeta deja todo el mapa libre; un botón grande la vuelve a abrir
async function verTarjeta(ver) {
  const t = $("tarjeta");
  $("ocultar").setAttribute("aria-expanded", ver);
  $("mostrar").setAttribute("aria-expanded", ver);
  // en el celular la hoja baja entera; en la compu la tarjeta sale entera por la izquierda (100% + su margen)
  const fuera = celular ? { transform: "translateY(100%)" } : { transform: "translateX(calc(-100% - 16px))" };
  // el círculo entra y sale por el mismo borde que la tarjeta
  const circuloFuera = celular ? "translateY(80px) scale(0.3)" : "translateX(-80px) scale(0.3)";
  const circuloRebote = celular ? "translateY(-6px) scale(1.15)" : "translateX(6px) scale(1.15)";
  if (ver) {
    // el círculo se va por el borde mientras la tarjeta vuelve
    await moverEl($("mostrar"), [{ transform: "none" }, { opacity: 0, transform: circuloFuera }], { duration: 150, fill: "forwards" })?.finished;
    $("mostrar").getAnimations().forEach((a) => a.cancel());
    t.hidden = false;
    $("mostrar").hidden = true;
    moverEl(t, [fuera, { opacity: 1, transform: "none" }], { duration: 300 });
    if (!celular) moverEl($("herramientas"), [{ opacity: 0, transform: "translateX(-24px)" }, { opacity: 1, transform: "none" }], { duration: 200, delay: 200 });
    $("ocultar").focus();
  } else {
    // en la compu las herramientas (y su ventana) se van con la tarjeta; en el celular quedan junto al buscador
    if (!celular) {
      if (abierta) ventana(abierta, false);
      moverEl($("herramientas"), [{ opacity: 1, transform: "none" }, { opacity: 0, transform: "translateX(-24px)" }], { duration: 150, fill: "forwards" });
    }
    await moverEl(t, [{ opacity: 1, transform: "none" }, fuera], { duration: 250, fill: "forwards" })?.finished;
    t.hidden = true;
    t.getAnimations().forEach((a) => a.cancel());
    $("herramientas").getAnimations().forEach((a) => a.cancel());
    $("mostrar").hidden = false;
    // aparece con el mismo rebote que el punto
    moverEl($("mostrar"), [{ opacity: 0, transform: circuloFuera }, { opacity: 1, transform: circuloRebote, offset: 0.6 }, { transform: "none" }], { duration: 350 });
    $("mostrar").focus();
  }
}
$("ocultar").onclick = () => verTarjeta(false);
$("mostrar").onclick = () => verTarjeta(true);
$("tema").onclick = () => aplicarTema(document.documentElement.dataset.tema === "claro" ? "oscuro" : "claro");
// modo alquiler: acento naranja, pesos por m² por mes, pestañas por cantidad de ambientes
let giro = 0; // cada clic invalida el barrido anterior si todavía no terminó
const pestaña = [0, 1]; // la pestaña de cada modo; alquiler arranca en 2 ambientes, la columna más completa
$("modo").onclick = async () => {
  const boton = $("modo"), barrido = $("modo-barrido"), n = ++giro;
  boton.getAnimations({ subtree: true }).forEach((a) => a.cancel());
  $("modo-texto").textContent = alquiler ? "Alquiler" : "Venta"; // por si se cortó un barrido a mitad
  const antes = { backgroundColor: css("--accion"), borderColor: css("--borde-accion") };
  pestaña[+alquiler] = tipo;
  alquiler = !alquiler;
  tipo = pestaña[+alquiler];
  const palabra = alquiler ? "Alquiler" : "Venta";
  boton.setAttribute("aria-checked", alquiler);
  document.documentElement.dataset.modo = alquiler ? "alquiler" : "venta";
  pintarModo();
  // una franja inclinada del acento nuevo tapa la palabra vieja, que conserva su color hasta el final.
  // Hacia Alquiler entra por la izquierda; hacia Venta, por la derecha (el interruptor va y vuelve).
  // El borde tiene la misma inclinación en los dos sentidos: arriba está 40% más a la derecha que abajo
  barrido.textContent = palabra;
  barrido.hidden = false;
  const recorrido = alquiler
    ? ["polygon(-40% 0, 0% 0, -40% 100%, -40% 100%)", "polygon(-40% 0, 140% 0, 100% 100%, -40% 100%)"]
    : ["polygon(140% 0, 140% 0, 140% 100%, 100% 100%)", "polygon(0% 0, 140% 0, 140% 100%, -40% 100%)"];
  const barrer = moverEl(barrido, recorrido.map((clipPath) => ({ clipPath })),
    { duration: 500, fill: "both", easing: "ease-in-out" }); // pareja, para que se lea la reescritura
  moverEl(boton, [antes, antes], { duration: 500, fill: "forwards" });
  if (barrer) await barrer.finished.catch(() => {}); // cancelarlo lo rechaza
  if (n !== giro) return;
  $("modo-texto").textContent = palabra;
  barrido.hidden = true;
  boton.getAnimations({ subtree: true }).forEach((a) => a.cancel());
};
function pintarModo() {
  document.querySelector("h1").textContent = alquiler ? "Alquiler del m² en CABA" : "Precio del m² en CABA";
  tabs.forEach((b, i) => (b.textContent = alquiler ? AMBIENTES[i] : TIPOS[i]));
  document.querySelector('[role="tablist"]').setAttribute("aria-label", alquiler ? "Cantidad de ambientes" : "Tipo de inmueble");
  $("calc-intro").textContent = alquiler
    ? "Compara el alquiler por m² de una propiedad con el promedio del barrio, para los ambientes de la pestaña elegida"
    : "Compara el USD por m² de una propiedad con el promedio del barrio, para el tipo de la pestaña elegida";
  $("calc-valor").labels[0].textContent = alquiler ? "Alquiler por mes, en pesos" : "Valor de la propiedad, en USD";
  $("calc-valor").placeholder = alquiler ? "850.000" : "150.000";
  $("calc-valor").value = ""; // el número escrito era en la otra moneda
  elegirTab(tipo); // repinta barrios, cartel, calculadora y recorridos (con el acento nuevo)
}
mapa.on("click", (e) => mover(e.latlng));
marcador.on("dragend", () => mover(marcador.getLatLng()));

let guardado = "claro";
try { guardado = localStorage.getItem("tema") === "oscuro" ? "oscuro" : "claro"; } catch {}
aplicarTema(guardado);
pintarGuardados();
mover();
if (celular) $("escala").open = false; // en el celular la escala tapa demasiado mapa
