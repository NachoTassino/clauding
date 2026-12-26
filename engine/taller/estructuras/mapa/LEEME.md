# El mapa por capas (borrador, esperando el visto bueno del usuario)

`Map.cs` reemplaza a `game/Level/Map.cs` cuando se apruebe; esta carpeta no se compila.

Orden: superficie; gusanos de Perlin (galerías a lo ancho, ramas y caídas); cavernas de ruido de Perlin; ConvChain (mxgmn, licencia MIT: al publicar hay que incluir su aviso; el dibujo de muestra es nuestro) en las paredes y en zonas porosas; bordes y uniones; y recién entonces las estructuras (`Rules`: mínimo, chances, profundidad), con `GapX`/`GapY` libres alrededor, y sus accesos.

Falta para pasarlo al juego: que `Detail` ponga los materiales y el fondo de cada estructura, poblarlas (`../Sitios.cs`), la sala del portal (todavía simétrica), adaptar `LevelTest.cs` (ya no hay salas `lugar`) y `Save` (un mapa guardado sale de su semilla: con otro generador, las partidas viejas no coinciden).

`plano.mjs`: las láminas con nombres. `PASOS=1` guarda cada paso.
