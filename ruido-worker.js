// Arma las dos capas del mapa de calor del ruido fuera del hilo de la página, apenas abre, para que el
// botón las muestre al instante. Recibe el color; devuelve, por momento del día, los dBA crudos (para el
// ruido del punto) y la capa ya pintada como PNG
importScripts("ruido.js", "geo.js");
onmessage = async ({ data: color }) => {
  const rgb = color.match(/[0-9a-f]{2}/gi).map((h) => parseInt(h, 16));
  const { ancho, alto } = RUIDO;
  for (const p of ["dia", "noche"]) {
    try {
      const respuesta = await fetch(`ruido-${p}.png`);
      if (!respuesta.ok) throw new Error(respuesta.status);
      // sin conversión de color: el gris del PNG es el dato, tiene que llegar tal cual
      const imagen = await createImageBitmap(await respuesta.blob(), { colorSpaceConversion: "none", premultiplyAlpha: "none" });
      const lienzo = new OffscreenCanvas(ancho, alto);
      const ctx = lienzo.getContext("2d", { willReadFrequently: true });
      ctx.drawImage(imagen, 0, 0);
      const gris = ctx.getImageData(0, 0, ancho, alto).data;
      const valores = new Uint8Array(ancho * alto);
      for (let i = 0; i < valores.length; i++) valores[i] = gris[i * 4];
      ctx.putImageData(new ImageData(capaCalor(valores, ancho, alto, rgb), ancho, alto), 0, 0);
      const png = await lienzo.convertToBlob();
      postMessage({ p, valores, png }, [valores.buffer]);
    } catch (e) {
      postMessage({ p, error: String(e) });
    }
  }
};
