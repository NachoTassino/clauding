# Taller de criaturas

Acá se modelan las criaturas y el jugador en 3D con Three.js. No es parte del juego: lo que el juego lee son los PNG de `art/actors`.

- Un archivo por familia (`acaro.js`, `golem.js`, `soldado.js`…), con su modelo, lo que hace y sus controles (`IT`, al final). Cómo se hace uno: `CONTRATO.md`. `comun.js`: la pintura y las formas que comparten.
- `python armar.py <salida.html>` junta todas en una sola página, con una lista para elegir; `python armar.py <salida.html> golem ojo`, solo esas. Se abre con cualquier navegador (baja Three.js de internet).
- `node foto.mjs golem golem_magma <salida.png>` saca una lámina sin abrir ventanas (necesita Chrome). `node foto.mjs video golem golem <salida.png> atacar`: doce momentos.
- `node foto.mjs export golem ../art/actors` pasa al juego todas sus formas y variantes. Los rangos de las variantes están en `BORN`.
- `node foto.mjs pieces golem <carpeta>` saca las piezas en que queda cada una al morir, y sus articulaciones (`bodies.txt`). Nadie las corta a mano: lo que siempre se mueve junto es una pieza, y se une a otra donde menos se separan al caminar y atacar. Cuáles se desarman, cuántas piezas tiene cada una y cuánto dobla: `APART`, `MANY` y `CHAIN`, en `pagina.html`. Conviene una carpeta por archivo y después juntar todo en `art/bodies` (los `bodies.txt`, uno tras otro y ordenados). Si se toca un modelo, hay que volver a sacarlas.
- Un archivo puede seguir a otro: si empieza con `// with soldado until ...`, `armar.py` le pone antes todo lo de ese otro. Así están hechas las del segundo lote: `rangos.js` (Compañía), `maquinas.js`, `contagio.js` (plaga) y `orillas.js` (abismo). `node foto.mjs export contagio <carpeta> vector,gusano`: solo esas.
- `lamina.js`: las láminas; `lamina-jugador.js`, qué va en la del jugador.
- `antes/`: cómo era cada una antes, para comparar en la página. (`antes/sabueso.js`: el modelo entero del sabueso, que se dejó por el desbocado.)
- El cuerpo del jugador que se ve en el juego es el de `jugador-hd/` (ver su LEEME). `node foto.mjs body jugador ../art/actors/jugador.bin` pasa el de `jugador.js`, de donde salen los huesos, el arma y la roca: si se tocan, hay que correrlo y después `jugador-hd/juego.mjs`. Es el cuerpo, que lo dibuja a 34 celdas de alto (lo que mide su caja, `Player.Tall`). No va en láminas como las criaturas: van sus piezas con sus huesos, y el juego las mueve (`game/Figure.cs`), así apunta para cualquier lado, pisa el terreno y cae según lo que lo empuja. `astronauta.png` es cómo queda, para comparar en la página.
