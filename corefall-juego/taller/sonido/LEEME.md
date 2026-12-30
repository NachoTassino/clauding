# Taller de sonido

Los sonidos se hacen por capas físicas, sin muestras de nadie: ruido que se apaga antes cuanto más agudo, cuerpos que resuenan en muchos modos, saturación sin dobleces y una cueva alrededor. Pedido (2026-12-29): nada pixelado ni infantil; impacto y anticipación.

- `base.mjs`: las piezas. `livianos.mjs`: el disparo básico, de cinco formas (`WAYS`), y cómo pega en la roca. `fftup.mjs`: el mismo, como lo pidió ("fftup"), con una cosa cambiada en cada una; sonó a madera, y `metal.mjs` es ese mismo de cinco metales. `bola.mjs`: una bola de metal que sale de un arma de aire o de plasma, más larga; es lo que pidió después. `zumbido.mjs`: esa misma sin nada que resuene ni se deslice, con un zumbido parejo detrás ("less twang, more droney"). `soplo.mjs`: hecha con el mismo texto que se le dio a ElevenLabs, seca y de cerca, con un solo tono. `pesados.mjs`: la primera tanda, demasiado para el básico, guardada para armas pesadas.
- `node muestras.mjs <carpeta> [cuáles] [livianos|fftup|metal|bola|zumbido|soplo|pesados]`: los `.wav` para escuchar y sus números.
- `node ver.mjs <salida.png> <segundos> <archivos.wav>`: cómo se ven, para revisarlos sin oírlos.
- `node pagina.mjs <módulo> <carpeta> <título> <texto> <anterior.wav> <anterior solo.wav> <su nombre>`: la página para compararlos.
- `node escuchar.mjs <sonidos> [-- "pregunta"]`: Gemini los escucha y dice qué oye. La clave va en `GEMINI_API_KEY` o en `.gemini-key` de tu carpeta de usuario, nunca acá.
- `cinco.mjs`: cinco proyectiles hechos desde su ficha; `node tanda.mjs <carpeta> [módulo]` los guarda. `node jurado.mjs <módulo> <carpeta A> <carpeta B>`: Gemini elige entre dos versiones.
- Qué vale de Gemini (2026-12-29): sus notas no (8 o 9 a todo) y su voto cambia con el orden. Sí vale preguntarle a ciegas qué parece: encontró que las brasas sonaban a gotas y la sierra a campana. Gratis: 20 pedidos por día por modelo, 5 por minuto.
