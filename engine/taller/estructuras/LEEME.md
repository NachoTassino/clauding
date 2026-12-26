# Estructuras del nivel 1 (borrador, no está en el juego)

Aprobadas por el usuario el 2026-12-26 para probar cómo se ven; el altar quedó afuera. Nada de esta carpeta se compila ni se carga.

- `objetos.js`: los objetos y decoraciones en 3D, una unidad por celda, con sus versiones. `node objetos.mjs objetos` los pasa a píxeles (necesita Chrome): un PNG cada uno y `objetos.txt` con nombre, tamaño y dónde apoya. Alfa 254: ese píxel da luz.
- `Hechas.cs`: las recetas de las siete texturas nuevas, para `game/Paint/`. Cada una necesita su material (hoy ninguna lo tiene; en las capturas ocuparon el lugar de otros).
- `Sitios.cs`: cómo se arma cada estructura, con sus números al azar. Hoy cava en la grilla, dibuja los objetos y pone lámparas, cajas, barriles y criaturas de verdad. Para el juego falta: que los objetos sean cuerpos, que el mapa les reserve lugar y que se pueblen al acercarse.
- `lamina.mjs` y `montaje.mjs`: las láminas de `shots/estructuras`.
