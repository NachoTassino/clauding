# Taller de criaturas

Acá se modelan las criaturas en 3D con Three.js. No es parte del juego: lo que el juego lee son los PNG de `art/actors`.

- `acaro.js`, `ciempies.js`, `medusa.js`, `jugador.js`: cada criatura, con su modelo, su esqueleto, lo que hace y los controles de su página (`IT`, al final). `comun.js`: la pintura y las formas que comparten. `pagina.html`: la página para mirarlas y cambiarles cosas, con la vista en pixel art al tamaño del juego.
- `python armar.py acaro <salida.html>` (o `ciempies`, `medusa`, `jugador`) junta todo en una sola página. Se abre con cualquier navegador (baja Three.js de internet).
- `python exportar.py <carpeta de la página> ../art/actors` la sirve y recibe los dibujos; en la consola del navegador, `await taller.saves(['acaro', 'acaro_acido', 'acaro_chispa'])`. Cada hoja tiene 16 filas, una por inclinación, y una de cómo muere. Salen 12 variantes por tipo; los rangos están en `BORN`, en `acaro.js`.
- `antes-acaro.png`, `antes-ciempies.png`: los dibujos anteriores, para comparar.
- El ciempiés, la medusa y el jugador todavía no están en el juego.
- `lamina.js`: arma una lámina (vistas, detalles y poses, con tinta) de la criatura que esté en la página; `lamina-jugador.js` dice qué va en la del jugador. Se copian junto a la página servida por `exportar.py` y, en la consola, `(await import("./lamina-jugador.js")).make()`.
- `calco.js`: pone cada vista del jugador al lado del dibujo del que se calcó, a la misma escala (los dibujos, de `shots/referencias`, van en una carpeta `ref` junto a la página).
