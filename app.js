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
const comparados = new Set(); // guardados marcados: con dos o más, el transporte muestra lo que tienen en común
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
const zonas = L.layerGroup().addTo(mapa); // los puntos que se comparan, cada uno con su rango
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
// muestra la capa con una ola que sale del punto, y Día/Noche la vuelve a lanzar con la capa del otro momento.
// Mientras se ve, los barrios pierden su relleno de precio y la escala pasa a ser la del ruido
mapa.createPane("ruido").style.zIndex = 390;
let ruido = false, periodo = "dia";
const valoresRuido = {}; // "dia" | "noche" -> Uint8Array, un dBA por píxel
const capasRuido = {}; // "dia" | "noche" -> L.imageOverlay, cuando el worker la termina
const COLOR_RUIDO = "#3601fb";
const FRANJAS_RUIDO = [[55, "Menos de 60 dBA"], [60, "60 a 65 dBA"], [65, "65 a 70 dBA"], [70, "70 a 75 dBA"], [75, "75 a 80 dBA"], [80, "80 dBA o más"]];
// v es un píxel de ruido-*.png: el piso de la franja (el resto de dividir por 5 no es parte del nivel)
const textoRuido = (v) => {
  if (!v) return "sin medición";
  const dba = v - (v % 5);
  return dba >= 80 ? "80 dBA o más" : `${dba} a ${dba + 5} dBA`;
};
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
  // al mapa ya, invisible y decodificada, para que la ola empiece en el primer cuadro
  capasRuido[p] = L.imageOverlay(URL.createObjectURL(png), [[RUIDO.sur, RUIDO.oeste], [RUIDO.norte, RUIDO.este]], { pane: "ruido", interactive: false, opacity: 0, className: "capa-ruido" }).addTo(mapa);
  capasRuido[p].getElement().decode().catch(() => {});
  if (ruido && p === periodo) $("ruido-icono").removeAttribute("aria-busy");
  if (ruido) { mostrarRuido(); elegirTab(tipo); } // se lo estaba esperando; con las dos, el ruido del punto
};
trabajadorRuido.postMessage(COLOR_RUIDO);
// Muestra la capa del momento elegido si el ruido está prendido y oculta las demás, con una ola que sale del
// punto: la que entra crece en círculo desde él, la que sale se cierra hacia él. Las capas nunca salen del mapa,
// así no hay que volver a decodificarlas
const olasRuido = new Map(); // capa -> Animation en curso
function mostrarRuido() {
  const nueva = ruido ? capasRuido[periodo] : null;
  const viejas = Object.values(capasRuido).filter((c) => c !== nueva && (c.options.opacity === 1 || olasRuido.has(c)));
  if (!nueva) return viejas.forEach((c) => olaRuido(c, false)); // apagado: todas se cierran hacia el punto
  // cambio de momento: las viejas se desvanecen rápido y la nueva vuelve a abrirse desde el punto, con la ola entera
  for (const c of viejas) {
    olasRuido.get(c)?.cancel();
    olasRuido.delete(c);
    const img = c.getElement(), desde = +getComputedStyle(img).opacity;
    img.classList.remove("ola");
    c.setOpacity(0);
    moverEl(img, [{ opacity: desde }, { opacity: 0 }], { duration: 300 });
  }
  if (nueva.options.opacity !== 1 || olasRuido.has(nueva)) olaRuido(nueva, true);
}
// la que entra recorre la pantalla a ritmo parejo y frena al final; la que sale se cierra rápido, con la curva de siempre
const OLA = { entra: { ms: 2600, curva: "cubic-bezier(0.3, 0.15, 0.35, 1)" }, sale: { ms: 1300, curva: CURVA } };
function olaRuido(capa, entra) {
  const img = capa.getElement();
  const corriendo = olasRuido.get(capa);
  // si había una ola a mitad de camino, la nueva sigue desde ese radio
  const radioActual = corriendo ? parseFloat(getComputedStyle(img).getPropertyValue("--ola")) : null;
  corriendo?.cancel();
  olasRuido.delete(capa);
  if (quieto.matches || (!entra && capa.options.opacity === 0)) {
    img.classList.remove("ola");
    return capa.setOpacity(entra ? 1 : 0);
  }
  // el centro en píxeles de la imagen y el radio que llega a la esquina más lejana de la pantalla
  const centro = mapa.latLngToLayerPoint(punto).subtract(L.DomUtil.getPosition(img));
  const enPantalla = mapa.latLngToContainerPoint(punto), { x: w, y: h } = mapa.getSize();
  const lejos = Math.hypot(Math.max(enPantalla.x, w - enPantalla.x), Math.max(enPantalla.y, h - enPantalla.y)) / 0.9 + 40;
  const desde = radioActual ?? (entra ? 0 : lejos), hasta = entra ? lejos : 0;
  img.style.setProperty("--ola-x", centro.x + "px");
  img.style.setProperty("--ola-y", centro.y + "px");
  img.classList.add("ola");
  capa.setOpacity(1);
  const { ms, curva } = entra ? OLA.entra : OLA.sale;
  const duracion = ms * Math.abs(hasta - desde) / lejos;
  const ola = img.animate([{ "--ola": desde + "px" }, { "--ola": hasta + "px" }], { duration: duracion, easing: curva, fill: "forwards" });
  olasRuido.set(capa, ola);
  ola.onfinish = () => {
    olasRuido.delete(capa);
    ola.cancel();
    img.classList.remove("ola"); // sin máscara cuando está quieta, para no pagarla al mover el mapa
    if (!entra) capa.setOpacity(0);
  };
  if (entra && desde === 0) crestaRuido(lejos, duracion, curva);
}
// El frente de la ola, en el mismo panel: un anillo que crece con la misma curva y el mismo tiempo que la
// máscara, así va siempre en su borde, y se apaga al final. Va dentro de un marco con la silueta de CABA,
// para que no pase de los límites de la ciudad
function crestaRuido(lejos, duracion, curva) {
  const esquina = mapa.latLngToLayerPoint([RUIDO.norte, RUIDO.oeste]), opuesta = mapa.latLngToLayerPoint([RUIDO.sur, RUIDO.este]);
  const marco = L.DomUtil.create("div", "marco-ola", mapa.getPane("ruido"));
  const mascara = `url(${siluetaCABA()})`;
  Object.assign(marco.style, {
    left: esquina.x + "px", top: esquina.y + "px", width: opuesta.x - esquina.x + "px", height: opuesta.y - esquina.y + "px",
    maskImage: mascara, webkitMaskImage: mascara,
  });
  const anillo = L.DomUtil.create("div", "cresta-ruido", marco);
  const centro = mapa.latLngToLayerPoint(punto).subtract(esquina);
  Object.assign(anillo.style, { width: 2 * lejos + "px", height: 2 * lejos + "px", left: centro.x - lejos + "px", top: centro.y - lejos + "px" });
  const tiempo = { duration: duracion, fill: "both" };
  const crece = anillo.animate([{ transform: "scale(0.001)" }, { transform: "scale(1)" }], { ...tiempo, easing: curva });
  anillo.animate([{ opacity: 1 }, { opacity: 1, offset: 0.55 }, { opacity: 0 }], tiempo);
  const quitar = () => marco.remove();
  crece.onfinish = quitar;
  mapa.once("zoomstart", quitar); // con el zoom el anillo quedaría corrido; la capa sigue sola
}
// Silueta de CABA (los barrios rellenos) sobre la grilla del mapa de ruido, a mitad de resolución. Se arma una vez
let urlSilueta = null;
function siluetaCABA() {
  if (urlSilueta) return urlSilueta;
  const ancho = Math.round(RUIDO.ancho / 2), alto = Math.round(RUIDO.alto / 2);
  const lienzo = Object.assign(document.createElement("canvas"), { width: ancho, height: alto });
  const ctx = lienzo.getContext("2d");
  ctx.fillStyle = ctx.strokeStyle = "#000";
  const xy = ([x, y]) => [((x - RUIDO.oeste) / (RUIDO.este - RUIDO.oeste)) * ancho, ((RUIDO.norte - y) / (RUIDO.norte - RUIDO.sur)) * alto];
  for (const { geometry: g } of DATOS.barrios)
    for (const poligono of g.type === "Polygon" ? [g.coordinates] : g.coordinates) {
      ctx.beginPath();
      for (const anillo of poligono) anillo.forEach((p, i) => ctx[i ? "lineTo" : "moveTo"](...xy(p)));
      ctx.fill("evenodd");
      ctx.stroke(); // el trazo cierra las juntas entre barrios vecinos
    }
  return (urlSilueta = lienzo.toDataURL());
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
// Los botones chicos de las ventanas: la misma placa que las herramientas, con su dibujo
const placa = (dibujo, marco = 'class="trazo-acento"') =>
  `<svg viewBox="0 0 48 48" aria-hidden="true"><path d="M0 0H40L48 8V48H0Z" fill="#0a0a0a"/><path ${marco} d="M3 3H39L45 9V45H3Z" fill="none" stroke-width="2"/>${dibujo}</svg>`;
const EQUIS = "M13 17L17 13L24 20L31 13L35 17L28 24L35 31L31 35L24 28L17 35L13 31L20 24Z";
const LAPIZ = '<path d="M29 10L38 19L22 35H13V26Z" fill="#f5f5f5"/><path class="relleno-acento" d="M13 29L19 35H13Z"/><path d="M25 14L34 23" stroke="#0a0a0a" stroke-width="2"/>';
document.querySelectorAll(".cerrar").forEach((b) => (b.innerHTML = placa(`<path d="${EQUIS}" fill="#f5f5f5"/>`)));
// cancelar, en el magenta de las líneas sin elegir; aceptar, en el acento
$("editar-cancelar").innerHTML = placa(`<path d="${EQUIS}" fill="${ATENUADA.color}"/>`, `stroke="${ATENUADA.color}"`);
$("editar-aceptar").innerHTML = placa('<path class="relleno-acento" d="M9 25L14 20L21 27L34 14L39 19L21 37Z"/>');

// Calculadora, ranking, guardados y fuentes comparten lugar: abrir una cierra la que estaba
const VENTANAS = { "calc-icono": "calculadora", "rank-icono": "ventana-ranking", "guard-icono": "ventana-guardados", "info-icono": "ventana-info" };
let abierta = null; // el botón cuya ventana está a la vista
function ventana(boton, enfocar = true) {
  const previa = abierta;
  if (previa) {
    cerrarVentana(previa);
    $(previa).setAttribute("aria-expanded", false);
  }
  abierta = boton === previa ? null : boton;
  if (!abierta) return enfocar && $(previa).focus();
  const v = $(VENTANAS[abierta]);
  v.getAnimations().forEach((a) => a.cancel()); // si se estaba yendo
  v.inert = false;
  v.hidden = false;
  $(abierta).setAttribute("aria-expanded", true);
  moverEl(v, [{ opacity: 0, transform: "translateY(-8px)" }, { opacity: 1, transform: "none" }]);
  (abierta === "calc-icono" ? $("calc-valor") : v.querySelector(".cerrar")).focus({ preventScroll: true });
}
// Se va por donde entró; al terminar, guardados vuelve a la lista
function cerrarVentana(boton) {
  const v = $(VENTANAS[boton]);
  const fin = () => {
    v.hidden = true;
    v.getAnimations().forEach((a) => a.cancel());
    if (boton === "guard-icono") terminarEdicion(false);
  };
  v.inert = true;
  const salida = moverEl(v, [{ opacity: 1, transform: "none" }, { opacity: 0, transform: "translateY(-8px)" }], { duration: 180, fill: "forwards" });
  salida ? salida.finished.then(fin, () => {}) : fin(); // cancelada: se volvió a abrir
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

// Con dos o más puntos marcados: las líneas que llegan a todos, escritas en la ventana de guardados. null si no
function pintarComun(metros) {
  const juntos = comparados.size >= 2;
  const comun = juntos ? compartidas(DATOS.recorridos, SUBTE.estaciones, TRENES.estaciones, [...comparados].map((g) => [g.lon, g.lat]), metros) : null;
  if (!juntos) {
    $("comun").textContent = !guardados.length ? "" : guardados.length < 2 ? "Con dos puntos guardados o más podés ver qué líneas comparten"
      : "Marcá dos o más para ver las líneas que comparten";
    return null;
  }
  comun.lineas = [...new Set(comun.recorridos.map((r) => r.l))].sort((a, b) => a.localeCompare(b, "es", { numeric: true }));
  const partes = [["Subte", comun.subte], ["Tren", comun.trenes], ["Colectivo", comun.lineas]]
    .filter(([, l]) => l.length).map(([que, l]) => `${que} ${l.join(", ")}`);
  $("comun").textContent = partes.length ? `En común a ${metros} m o menos: ${partes.join(" · ")}`
    : `Ninguna línea llega a todos a ${metros} m o menos. Probá ampliar el rango`;
  return comun;
}

function pintarRutas() {
  const metros = rango;
  const lonlat = [punto[1], punto[0]];
  const comun = pintarComun(metros);
  // los recorridos nuevos salen del punto elegido o, al comparar, del primero marcado
  const [primero] = comparados;
  const origen = comun ? [primero.lon, primero.lat] : lonlat;
  pararRutas();
  rutas.clearLayers();
  // el rango solo se dibuja con los colectivos encendidos
  const rodeado = resaltar && !comun;
  circulo.setLatLng(punto).setStyle({ color: css("--texto"), weight: 1.5, opacity: +rodeado, fillOpacity: rodeado ? 0.08 : 0 });
  zonas.clearLayers();
  if (resaltar && comun) for (const g of comparados) {
    const nombre = document.createElement("span"); // como texto: el nombre lo escribió el usuario
    nombre.textContent = g.nombre;
    L.circle([g.lat, g.lon], { radius: metros, color: css("--texto"), weight: 1.5, fillOpacity: 0.08, interactive: false }).addTo(zonas);
    L.circleMarker([g.lat, g.lon], { radius: 6, color: css("--fondo"), weight: 2, fillColor: css("--texto"), fillOpacity: 1, interactive: false })
      .bindTooltip(nombre, { permanent: true, direction: "top", offset: [0, -6] }).addTo(zonas);
  }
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

  const cerca = comun ? comun.recorridos : cercanos(DATOS.recorridos, lonlat, metros);
  const lineas = comun ? comun.lineas : [...new Set(cerca.map((r) => r.l))].sort((a, b) => a.localeCompare(b, "es", { numeric: true }));
  // líneas de subte con alguna estación en el rango y, con el interruptor, las que combinan con ellas:
  // van primero en las chapitas
  const subteCerca = comun ? comun.subte : [...new Set(estaciones.subte.map((e) => e[1]))].sort();
  const subteCombina = combinaciones && !comun ? combinan(subteCerca, SUBTE.combinaciones) : [];
  const subteVisible = [...subteCerca, ...subteCombina];
  const trenVisible = comun ? comun.trenes : [...new Set(estaciones.trenes.map((e) => e[1]))].sort((a, b) => a.localeCompare(b, "es"));
  if (![...lineas, ...subteVisible, ...trenVisible].includes(elegida)) elegida = null;
  estiloSubte(subteVisible);
  estiloTrenes(trenVisible);
  const cuenta = (n, que) => `${n} ${n === 1 ? "línea" : "líneas"} de ${que}`;
  const partes = [
    subteCerca.length && cuenta(subteCerca.length, "subte") + (subteCombina.length ? ` (${subteCombina.length} más por combinación)` : ""),
    trenVisible.length && cuenta(trenVisible.length, "tren"),
    lineas.length && cuenta(lineas.length, "colectivo") + " con ida y vuelta",
  ].filter(Boolean);
  const lista = (l) => `${l.slice(0, -1).join(", ")}${l.length > 1 ? " y " : ""}${l.at(-1)}`;
  const entre = comun ? ` en común entre ${lista([...comparados].map((g) => g.nombre))},` : "";
  $("resumen").textContent = partes.length ? `${lista(partes)}${entre} a ${metros} m o menos`
    : comun ? `Ninguna línea llega a ${lista([...comparados].map((g) => g.nombre))} a ${metros} m o menos. Probá ampliar el rango`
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
    if (nueva) nuevas.push({ capas, mitades: mitades(crudos, origen) });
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
  // al comparar no hay estaciones: la distancia es desde un solo punto
  $("dejar").hidden = comparados.size < 2;
  $("combinaciones").parentElement.hidden = comparados.size >= 2;
  if (!resaltar || comparados.size >= 2) return { subte: [], trenes: [] };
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
const claveDe = (p) => p.map((v) => v.toFixed(5)).join(",");

// Las líneas de la dirección de [lat, lon]; con error de red, lanza
async function consultarDireccion(p) {
  const clave = claveDe(p);
  if (!direcciones.has(clave)) {
    const [lat, lon] = clave.split(",");
    const r = await fetch(`https://nominatim.openstreetmap.org/reverse?format=jsonv2&zoom=18&accept-language=es&lat=${lat}&lon=${lon}`);
    if (!r.ok) throw new Error(r.status);
    direcciones.set(clave, formatearDireccion((await r.json()).address));
  }
  return direcciones.get(clave);
}

// Nominatim admite como mucho 1 consulta por segundo
function ubicar() {
  clearTimeout(espera);
  const clave = claveDe(punto);
  const mostrar = (lineas) => $("direccion").replaceChildren(...lineas.map((t) => {
    const p = document.createElement("p");
    p.textContent = t;
    return p;
  }));
  if (direcciones.has(clave)) return mostrar(direcciones.get(clave));
  mostrar(["Buscando la dirección…"]);
  const pedido = punto;
  espera = setTimeout(async () => {
    const vigente = () => clave === claveDe(punto);
    try {
      const lineas = await consultarDireccion(pedido);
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

// Al marcar o desmarcar: con dos o más se enciende el transporte y el mapa encuadra los puntos
function compararPuntos() {
  if (comparados.size < 2) return pintarRutas();
  if (resaltar) pintarRutas();
  else $("bus-icono").click();
  encuadrar([...comparados].map((g) => [g.lat, g.lon]), 15);
}
$("dejar").onclick = () => {
  comparados.clear();
  pintarGuardados();
  pintarRutas();
};

const crearBoton = (texto, accion) => {
  const b = document.createElement("button");
  b.type = "button";
  b.textContent = texto;
  if (accion) b.onclick = accion;
  return b;
};
let editando = null; // el guardado que está en la vista de edición
let elegido = null; // {texto, lat, lon}: la ubicación que va a quedar si se acepta
let vistaPrevia = null; // marca en el mapa de una dirección elegida y todavía no guardada
const partesEditor = { boton: $("editar-direccion").querySelector("button"), estado: $("editar-estado"), lista: $("editar-resultados") };

// Las dos vistas de la ventana de guardados: la nueva entra de costado y empuja a la otra; la ventana acompaña el alto
function deslizar(aEditar, animado = true) {
  const [entra, sale] = aEditar ? [$("vista-editar"), $("vista-lista")] : [$("vista-lista"), $("vista-editar")];
  const caja = entra.parentElement;
  caja.getAnimations({ subtree: true }).forEach((a) => a.cancel());
  const antes = caja.offsetHeight;
  sale.hidden = true;
  entra.hidden = false;
  entra.inert = false;
  if (!animado) return;
  const despues = caja.offsetHeight;
  sale.hidden = false;
  sale.inert = true;
  const lado = aEditar ? 100 : -100;
  const tiempo = { duration: 320, fill: "both" };
  const alto = moverEl(caja, [{ height: antes + "px" }, { height: despues + "px" }], tiempo);
  moverEl(sale, [{ transform: "none" }, { transform: `translateX(${-lado}%)` }], tiempo);
  moverEl(entra, [{ transform: `translateX(${lado}%)` }, { transform: "none" }], tiempo);
  const fin = () => {
    sale.hidden = true;
    caja.getAnimations({ subtree: true }).forEach((a) => a.cancel());
  };
  alto ? alto.finished.then(fin, () => {}) : fin(); // cancelada: manda la que la reemplazó
}

function abrirEdicion(g) {
  editando = g;
  elegido = { texto: g.direccion ?? "", lat: g.lat, lon: g.lon };
  $("editar-campo-nombre").value = g.nombre;
  $("editar-campo-direccion").value = elegido.texto;
  $("editar-estado").textContent = "";
  $("editar-aviso-pendiente").hidden = true;
  $("editar-resultados").replaceChildren();
  deslizar(true);
  $("editar-cancelar").focus({ preventScroll: true }); // no en un campo: en el celular abriría el teclado
  if (elegido.texto) return;
  // sin dirección guardada: la del punto, salvo que mientras tanto se haya escrito otra cosa
  const pedido = elegido;
  consultarDireccion([g.lat, g.lon]).then((lineas) => {
    if (elegido !== pedido || $("editar-campo-direccion").value) return;
    $("editar-campo-direccion").value = pedido.texto = lineas.join(", ");
  }).catch(() => {});
}

// Vuelve a la lista (si no se guardó, no cambió nada) y deja el foco en el lápiz de la fila
function terminarEdicion(animado = true) {
  if (!editando) return;
  const g = editando;
  editando = elegido = null;
  vistaPrevia?.remove();
  pintarGuardados();
  deslizar(false, animado);
  if (animado) $("guardados").children[guardados.indexOf(g)]?.querySelector(".editar").focus({ preventScroll: true });
}

// lo que la tarjeta y la ventana (o la hoja, en el celular) dejan libre del mapa
function encuadrar(puntos, zoom) {
  mapa.fitBounds(L.latLngBounds(puntos), {
    paddingTopLeft: [celular ? 120 : 740, 110],
    paddingBottomRight: [70, celular ? innerHeight * 0.42 + 40 : 60],
    maxZoom: zoom,
  });
}

function buscarParaEditar() {
  const g = editando;
  buscarDirecciones($("editar-campo-direccion").value, partesEditor, (lugar) => {
    if (editando !== g) return;
    elegido = lugar;
    $("editar-aviso-pendiente").hidden = true;
    $("editar-campo-direccion").value = lugar.texto;
    $("editar-resultados").replaceChildren();
    vistaPrevia?.remove();
    vistaPrevia = L.circleMarker([lugar.lat, lugar.lon], { radius: 7, color: css("--texto"), weight: 2, fillColor: css("--accion"), fillOpacity: 1, interactive: false }).addTo(mapa);
    encuadrar([[lugar.lat, lugar.lon]], 16);
  });
}

function guardarEdicion() {
  const g = editando;
  if (!g) return;
  const escrito = $("editar-campo-direccion").value.trim();
  if (escrito && escrito !== elegido.texto) {
    // se escribió una dirección y no se eligió: no se guarda a ciegas
    buscarParaEditar();
    $("editar-aviso-pendiente").hidden = false;
    return;
  }
  const antes = g.nombre, eraElPunto = punto[0] === g.lat && punto[1] === g.lon;
  const mudado = elegido.lat !== g.lat || elegido.lon !== g.lon;
  g.nombre = $("editar-campo-nombre").value.trim() || antes;
  if (elegido.texto) g.direccion = elegido.texto;
  [g.lat, g.lon] = [elegido.lat, elegido.lon];
  persistir();
  if (mudado && eraElPunto) mover({ lat: g.lat, lng: g.lon }, g.nombre);
  else {
    if ($("punto").textContent === antes) $("punto").textContent = g.nombre;
    pintarRutas(); // los nombres y rangos de la comparación
  }
  terminarEdicion();
}

$("editar-cancelar").onclick = () => terminarEdicion();
$("editar-aceptar").onclick = guardarEdicion;
$("editar-nombre").onsubmit = (e) => {
  e.preventDefault();
  guardarEdicion();
};
$("editar-direccion").onsubmit = (e) => {
  e.preventDefault();
  buscarParaEditar();
};
$("editar-campo-direccion").oninput = () => ($("editar-aviso-pendiente").hidden = true);
$("vista-editar").onkeydown = (e) => {
  if (e.key !== "Escape") return;
  e.preventDefault(); // en el campo de búsqueda, Escape lo vaciaría
  e.stopPropagation(); // sale de la edición sin cerrar la ventana
  terminarEdicion();
};
$("editar-borrar").onclick = () => {
  const g = editando;
  if (!g || !confirm(`¿Borrar "${g.nombre}"?`)) return;
  guardados.splice(guardados.indexOf(g), 1);
  comparados.delete(g);
  persistir();
  pintarRutas();
  terminarEdicion();
};

function pintarGuardados() {
  $("guardados").replaceChildren(...guardados.map((g) => {
    const ir = crearBoton(g.nombre, () => {
      mover({ lat: g.lat, lng: g.lon }, g.nombre);
      mapa.panTo(punto);
      if (celular) ventana(abierta, false); // en el celular la ventana tapa el mapa
    });
    const marca = document.createElement("input");
    marca.type = "checkbox";
    marca.checked = comparados.has(g);
    marca.setAttribute("aria-label", "Comparar " + g.nombre);
    marca.onchange = () => {
      marca.checked ? comparados.add(g) : comparados.delete(g);
      compararPuntos();
    };
    const caja = document.createElement("label");
    caja.className = "marca-comparar";
    caja.append(marca);
    const editar = crearBoton("", () => abrirEdicion(g));
    editar.className = "editar icono chico";
    editar.innerHTML = placa(LAPIZ);
    editar.title = "Editar";
    editar.setAttribute("aria-label", "Editar " + g.nombre);
    const li = document.createElement("li");
    li.append(caja, ir, editar);
    return li;
  }));
  pintarComun(rango);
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

// Búsqueda de direcciones en CABA, para el buscador y para el editor de lugares: `elegir` recibe {texto, lat, lon}.
// Solo al enviar: Nominatim no permite autocompletar mientras se escribe
async function buscarDirecciones(consulta, { boton, estado, lista }, elegir) {
  const q = consulta.trim();
  if (!q) return;
  boton.disabled = true;
  lista.replaceChildren();
  estado.textContent = "Buscando…";
  try {
    const r = await fetch("https://nominatim.openstreetmap.org/search?format=jsonv2&addressdetails=1&limit=5&accept-language=es&countrycodes=ar&bounded=1&viewbox=-58.532,-34.526,-58.335,-34.706&q=" + encodeURIComponent(q));
    if (!r.ok) throw new Error(r.status);
    const lugares = await r.json();
    estado.textContent = lugares.length ? "" : "Sin resultados. Probá con calle y altura";
    lista.replaceChildren(...lugares.map((l) => {
      const texto = [...new Set([l.name, ...formatearDireccion(l.address)].filter(Boolean))].join(", ");
      const li = document.createElement("li");
      li.append(crearBoton(texto, () => elegir({ texto, lat: +l.lat, lon: +l.lon })));
      return li;
    }));
  } catch {
    estado.textContent = "No se pudo buscar. Revisá la conexión y probá de nuevo";
  } finally {
    boton.disabled = false;
  }
}
const partesBuscador = { boton: $("buscador").querySelector("button"), estado: $("estado"), lista: $("resultados") };
$("buscador").onsubmit = (e) => {
  e.preventDefault();
  buscarDirecciones($("consulta").value, partesBuscador, ({ texto, lat, lon }) => {
    mover({ lat, lng: lon }, texto);
    mapa.setView(punto, 16);
    cerrarBusqueda();
  });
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
$("periodo").onclick = () => barrerInterruptor($("periodo"), ["Día", "Noche"], () => {
  periodo = periodo === "dia" ? "noche" : "dia";
  $("periodo").setAttribute("aria-checked", periodo === "noche");
  mostrarRuido();
  pintarPrecios();
});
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
const pestaña = [0, 1]; // la pestaña de cada modo; alquiler arranca en 2 ambientes, la columna más completa
// Interruptor de dos palabras: `cambiar` pasa al otro estado (y con él, a los colores nuevos del botón).
// Una franja inclinada con el estado nuevo tapa la palabra vieja, que conserva sus colores hasta el final.
// Hacia la segunda palabra entra por la izquierda; de vuelta, por la derecha (el interruptor va y vuelve).
// El borde tiene la misma inclinación en los dos sentidos: arriba está 40% más a la derecha que abajo
async function barrerInterruptor(boton, [primera, segunda], cambiar) {
  const [texto, barrido] = boton.children;
  const n = (boton.giro = (boton.giro ?? 0) + 1); // cada clic invalida el barrido anterior si todavía no terminó
  boton.getAnimations({ subtree: true }).forEach((a) => a.cancel());
  const haciaSegunda = boton.getAttribute("aria-checked") !== "true";
  texto.textContent = haciaSegunda ? primera : segunda; // por si se cortó un barrido a mitad
  const { backgroundColor, borderColor, color } = getComputedStyle(boton);
  const antes = { backgroundColor, borderColor, color };
  cambiar();
  const palabra = haciaSegunda ? segunda : primera;
  barrido.textContent = palabra;
  barrido.hidden = false;
  const recorrido = haciaSegunda
    ? ["polygon(-40% 0, 0% 0, -40% 100%, -40% 100%)", "polygon(-40% 0, 140% 0, 100% 100%, -40% 100%)"]
    : ["polygon(140% 0, 140% 0, 140% 100%, 100% 100%)", "polygon(0% 0, 140% 0, 140% 100%, -40% 100%)"];
  // la franja tiene los colores del estado nuevo (estilo.css); el botón sostiene los viejos mientras dura
  const barrer = moverEl(barrido, recorrido.map((clipPath) => ({ clipPath })),
    { duration: 500, fill: "both", easing: "ease-in-out" }); // pareja, para que se lea la reescritura
  moverEl(boton, [antes, antes], { duration: 500, fill: "forwards" });
  if (barrer) await barrer.finished.catch(() => {}); // cancelarlo lo rechaza
  if (n !== boton.giro) return;
  texto.textContent = palabra;
  barrido.hidden = true;
  boton.getAnimations({ subtree: true }).forEach((a) => a.cancel());
}
// modo alquiler: acento naranja, pesos por m² por mes, pestañas por cantidad de ambientes
$("modo").onclick = () => barrerInterruptor($("modo"), ["Venta", "Alquiler"], () => {
  pestaña[+alquiler] = tipo;
  alquiler = !alquiler;
  tipo = pestaña[+alquiler];
  $("modo").setAttribute("aria-checked", alquiler);
  document.documentElement.dataset.modo = alquiler ? "alquiler" : "venta";
  pintarModo();
});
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
