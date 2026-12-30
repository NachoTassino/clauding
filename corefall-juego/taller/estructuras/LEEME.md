# Objetos y decoraciones de las estructuras

`objetos.js`: cada objeto en 3D, una unidad por celda, con todas sus versiones. `node objetos.mjs ../../art/decor [tipos]` los pasa a píxeles (necesita Chrome): un PNG cada uno y su línea en `decor.txt` (nombre, tamaño, dónde apoya). Alfa 254: ese píxel da luz. Uno nuevo es una fila ahí. `node lamina.mjs ../../art/decor lamina.png 3 1900 [de quién]` hace la lámina.

El juego los lee en `game/Decor.cs`; dónde va cada uno, en `game/Level/Sites.cs`. Los que además son objetos que se empujan están en `Prop.Made`.

`clases.js`, que va después: los 24 decorados de las cuatro clases de los próximos mapas (`../../CLASES.md`), y con qué se esculpen: `sculpt` hace una sola piel de formas que se funden, `worm` un tentáculo, una vena o una costilla por puntos. Todavía no están en `art/decor`: `node objetos.mjs <carpeta> corazon,coloso` los saca.
