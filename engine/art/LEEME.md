# Ícono

- `icon.png`, 256 × 256: el de la ventana.
- `icon.ico`, con 16, 32, 48 y 256: el del programa.

Sin ellos el juego anda igual, con el de Windows. Lo que se ve en el título sale de `game/Front.cs`; las imágenes de la tienda se suben en Steamworks, no van acá.

## Proyectiles y módulos

- `icons.png`: todos, de 40 x 40, en el orden de `icons.txt`. Los pinta `taller/iconos/iconos.js`; si retocás la imagen a mano, no vuelvas a correrlo o se pierde.

## Texturas y fondos

- `textures/<Material>.png`: una por material, de 512 x 512, sin transparencia. Los bordes se encuentran: si la retocás, corréla 255 en horizontal y en vertical y mirá que no quede ningún corte.
- `backdrops/<nombre>-far.png` (el cielo y lo lejano) y `-near.png` (el suelo cercano; lo transparente deja ver el cielo): 1024 x 512. Se encuentran a los costados.

El juego las lee al empezar. Para ver un cambio en el juego publicado, reemplazá el archivo en la carpeta `art` que está al lado de `Corefall.exe`.
