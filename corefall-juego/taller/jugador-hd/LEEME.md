# El jugador en alta definición

Es el cuerpo del jugador en el juego desde el 2026-12-28. Acá está entero, quieto; `juego.mjs` lo aliviana y pone cada pieza en su hueso. Los huesos, el arma, la roca y las pinturas siguen saliendo de `../jugador.js`.

- `formas.mjs`: las formas (cascos por filas, placas por puntos, contornos calcados, discos, líneas de panel). `piezas.mjs`: el jugador, pieza por pieza, con las medidas tomadas de las referencias (`shots/referencias`; frente, costado y espalda comparten escala).
- `node esculpir.mjs <salida.bin> 0.95 160`: lo pasa a triángulos con la luz que llega a cada punto; las piezas chicas van más finas. Con 2.6, la versión para la página.
- `node foto.mjs <carpeta del .bin> <salida> nombre:ancho:alto:view=front&clay=1`: fotos sin abrir ventanas. `node pagina.mjs <carpeta> <salida>`: la página para girarlo.
- **Pasarlo al juego:** `node esculpir.mjs <carpeta>/jugador.bin 2.6` y `node juego.mjs <carpeta>/jugador.bin` (escribe `art/actors/jugador.bin`: unos 23 mil triángulos; saca lo que a 34 celdas es solo ruido, `OUT`, y agranda las franjas del visor). Una pieza nueva necesita su lugar en `ON`.
- Las líneas de panel y las franjas del visor no son triángulos: las dibuja `ver.js` por píxel, así son nítidas con cualquier definición.
