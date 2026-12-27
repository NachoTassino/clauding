# Objetos y decoraciones de las estructuras

`objetos.js`: cada objeto en 3D, una unidad por celda, con todas sus versiones. `node objetos.mjs ../../art/decor [tipos]` los pasa a píxeles (necesita Chrome): un PNG cada uno y su línea en `decor.txt` (nombre, tamaño, dónde apoya). Alfa 254: ese píxel da luz. Uno nuevo es una fila ahí. `node lamina.mjs ../../art/decor lamina.png 3 1900 [de quién]` hace la lámina.

El juego los lee en `game/Decor.cs`; dónde va cada uno, en `game/Level/Sites.cs`. Los que además son objetos que se empujan están en `Prop.Made`.
