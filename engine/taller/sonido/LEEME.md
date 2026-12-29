# Taller de sonido

Los sonidos se hacen por capas físicas, sin muestras de nadie: ruido que se apaga antes cuanto más agudo, cuerpos que resuenan en muchos modos, saturación sin dobleces y una cueva alrededor. Pedido (2026-12-29): nada pixelado ni infantil; impacto y anticipación.

- `base.mjs`: las piezas. `livianos.mjs`: el disparo básico, de cinco formas (`WAYS`), y cómo pega en la roca. `pesados.mjs`: la primera tanda, demasiado para el básico, guardada para armas pesadas.
- `node muestras.mjs <carpeta> [cuáles] [livianos|pesados]`: los `.wav` para escuchar y sus números.
- `node ver.mjs <salida.png> <segundos> <archivos.wav>`: cómo se ven, para revisarlos sin oírlos.
- `node pagina.mjs <carpeta> <pesado.wav> <pesado solo.wav>`: la página para compararlos.
