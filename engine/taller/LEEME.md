# Taller de criaturas

Acá se modelan las criaturas y el jugador en 3D con Three.js. No es parte del juego: lo que el juego lee son los PNG de `art/actors`.

- Un archivo por familia (`acaro.js`, `golem.js`, `soldado.js`…), con su modelo, lo que hace y sus controles (`IT`, al final). Cómo se hace uno: `CONTRATO.md`. `comun.js`: la pintura y las formas que comparten.
- `python armar.py <salida.html>` junta todas en una sola página, con una lista para elegir; `python armar.py <salida.html> golem ojo`, solo esas. Se abre con cualquier navegador (baja Three.js de internet).
- `node foto.mjs golem golem_magma <salida.png>` saca una lámina sin abrir ventanas (necesita Chrome). `node foto.mjs video golem golem <salida.png> atacar`: doce momentos.
- `node foto.mjs export golem ../art/actors` pasa al juego todas sus formas y variantes. Los rangos de las variantes están en `BORN`.
- `lamina.js`: las láminas; `lamina-jugador.js`, qué va en la del jugador.
- `antes/`: cómo era cada una antes, para comparar en la página.
- `node foto.mjs body jugador ../art/actors/jugador.bin` pasa al juego el cuerpo del jugador, que lo dibuja a 34 celdas de alto (lo que mide su caja, `Player.Tall`). No va en láminas como las criaturas: van sus piezas con sus huesos, y el juego las mueve (`game/Figure.cs`), así apunta para cualquier lado, pisa el terreno y cae según lo que lo empuja. `astronauta.png` es cómo queda, para comparar en la página.
