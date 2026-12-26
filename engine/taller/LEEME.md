# Taller de criaturas

Acá se modelan las criaturas en 3D con Three.js. No es parte del juego: lo que el juego lee son los PNG de `art/actors`.

- `acaro.js`: el modelo, su esqueleto y lo que hace. `pagina.html`: la página para mirarlo y cambiarle cosas, con la vista en pixel art al tamaño del juego.
- `python armar.py astronauta.png <salida.html>` junta todo en una sola página. Se abre con cualquier navegador (baja Three.js de internet).
- `python exportar.py <carpeta de la página> ../art/actors` la sirve y recibe los dibujos; en la consola del navegador, `await taller.saves(['acaro', 'acaro_acido', 'acaro_chispa'])`. Cada hoja tiene 16 filas, una por inclinación, y una de cómo muere. Salen 12 variantes por tipo; los rangos están en `BORN`, en `acaro.js`.
- `antes.png`: el ácaro anterior, para comparar.
