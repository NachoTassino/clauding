# El jugador en alta definición

Muestra de cuánta definición se puede alcanzar. **No es el modelo del juego** (ese es `../jugador.js`): es una escultura quieta, sin huesos.

- `formas.mjs`: las formas (cascos por filas, placas por puntos, contornos calcados, discos, líneas de panel). `piezas.mjs`: el jugador, pieza por pieza, con las medidas tomadas de las referencias (`shots/referencias`; frente, costado y espalda comparten escala).
- `node esculpir.mjs <salida.bin> 0.95 160`: lo pasa a triángulos con la luz que llega a cada punto; las piezas chicas van más finas. Con 2.6, la versión para la página.
- `node foto.mjs <carpeta del .bin> <salida> nombre:ancho:alto:view=front&clay=1`: fotos sin abrir ventanas. `node pagina.mjs <carpeta> <salida>`: la página para girarlo.
- Las líneas de panel y las franjas del visor no son triángulos: las dibuja `ver.js` por píxel, así son nítidas con cualquier definición.
