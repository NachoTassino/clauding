# Mapas

<!-- Lo escribe el juego: Corefall.exe --sheets fichas. Lo que está escrito a mano se cambia en notas.md -->

**Unidades:** un punto son 8 x 8 celdas. El nivel 1 mide 13.824 x 9.728 celdas, unas 16 x 20 pantallas. La profundidad va de 0 (superficie) a 1 (abajo).

**Cómo se arma el nivel 1**, todo desde una semilla (`game/Level/Map.cs#bool Make()`; si no se puede recorrer, prueba otra vez):
1. La superficie: `game/Level/Map.cs#void Land()`.
2. Galerías largas y caídas por escalones: `game/Level/Map.cs#void Galleries()`.
3. Cavernas anchas: `game/Level/Map.cs#void Caverns()`. Rincones con ConvChain: `game/Level/Map.cs#void Porous()`.
4. Las mega-estructuras (`game/Level/Map.cs#bool Megas()`), las estructuras (`game/Level/Map.cs#void Structures()`) y la sala del portal, abajo del todo (`game/Level/Map.cs#void Threshold(`).
5. Todo queda unido (`game/Level/Map.cs#void Joined()`) y se comprueba caminando y volando como el jugador (`game/Level/Map.cs#public float[] Reach(`).
6. Altares, encuentros, y al final criaturas, decoración y luces (`game/Level/Layers.cs`).

**Al jugar**
- En memoria hay una ventana de 8 x 7 zonas de 512 celdas que sigue al jugador (`game/Level/Level.cs`, `game/Level/World.cs#void Move(`). Lo que guarde una posición de un paso a otro se corre ahí.
- Punto por punto a celda por celda: `game/Level/Map.cs#public byte[] Detail(`.
- Lo que hay en cada lugar se pone la primera vez que entra en la ventana: `game/Level/Sites.cs#sealed partial class Furnisher`.
- La sala del portal es de piedra que nada rompe, con velos que frenan criaturas y disparos: `game/Level/World.cs#public bool Veiled(`.
- Ver mapas: `Corefall.exe -batchmode --maps <carpeta> --seed 1 --many 10`. Jugar uno: `Corefall.exe --seed 7`.

**Reglas del usuario:** los próximos mapas no van a tener la estructura de este: preguntar cómo es cada uno. ConvChain entero está en `taller/convchain`. Todo plan contempla ancho y alto.


## Estructuras: `Map.Rules` (least: mínimo; more: chance de cada una de más; from, to: profundidad, 0 arriba y 1 abajo; w, h: medio tamaño, en puntos)

- **mina** more 0.75 0.35, from 0.06, to 0.66, w 108, h 34
- **nido** least 2, more 0.6 0.4, from 0.14, to 0.95, w 82, h 34
- **laboratorio** more 0.65, from 0.45, to 0.95, w 74, h 14
- **deposito** more 0.75 0.35, from 0.25, to 0.92, w 58, h 22
- **taller** least 2, more 0.3 0.12, from 0.08, to 0.94, w 40, h 18
- **puesto** least 1, more 0.6, from 0.18, to 0.9, w 56, h 18
- **campamento** least 1, more 0.65 0.4, from 0.05, to 0.8, w 56, h 18
- **derrumbe** least 1, more 0.7 0.5, from 0.05, to 0.9, w 50, h 18

## Mega-estructuras: `Map.Large` (clase, medio ancho, alto, cuántas a lo largo, desde, hasta)

- **mina** (mina 95 40 2 0.12 0.7)
- **nido** (nido 86 34 2 0.2 0.92)
- **laboratorio** (laboratorio 64 26 3 0.45 0.92)
- **deposito** (deposito 54 30 3 0.25 0.9)
- **puesto** (puesto 48 30 4 0.18 0.88)
- **campamento** (campamento 56 26 4 0.1 0.8)

## Encuentros: `Map.Encounters` (cada pieza de bits: qué hace, cualquiera de of, entre qué partes del lugar de -1 a 1; sin does, apoyada en el piso)

- **lago de aceite** from 0.04, to 0.9, doors 0.9, wide (56 74), high (13 17), deep (5 8), pool (0.34 0.74), liquid Oil, bits {does Lamp, of Lámpara de mina, from 0.05, to 0.75, most 2, low 60, pool} {of fogata, from -0.72, to -0.55} {of chatarra carpa, from -0.95, to -0.75} {does Arm, of , from 0.72, to 0.86, rare 0.35} {of ingeniero, from 0.62, to 0.72, chance 0.6} {does Walks, of carronero saqueador, from -0.9, to -0.5, most 2} {does Thing, of Barril explosivo, from 0.8, to 0.95, least 0} {does Hangs, of trapos, from -0.8, to -0.4, chance 0.6}
- **islote** from 0.1, islet 7, wide (54 70), high (13 18), deep (6 9), pool (0.2 0.8), liquid Acid, bits {of ingeniero, looks 0 3 7, from 0.44, to 0.46, pool} {does Arm, of , from 0.55, to 0.57, rare 0.6, pool} {does Hangs, of estalactita, from 0.1, to 0.9, most 3, pool} {does Walks, of acaro_acido, from -0.95, to -0.7, most 2} {of mochila, from 0.75, to 0.9, chance 0.6} {does Hangs, of musgo-luz, looks 0 3, from 0.2, to 0.8, most 2}
- **techo vencido** from 0.03, to 0.85, often 1.2, wide (42 56), high (17 21), bits {does Beam, from -1.2, to 1.2, low 58, high 46, mat Gravel} {of puntal, looks 0 1 2 3, from -0.6, to -0.3} {of puntal, looks 0 1 2 3, from 0.25, to 0.6} {of derrumbe, from 0.75, to 0.9, chance 0.7} {of cartel-mina, looks 0 3, from -0.95, to -0.8} {does Parts, of , from -0.1, to 0.1, rare 0.3, most 2} {of ingeniero, from -0.05, to 0.15, chance 0.5} {of herramienta, looks 0 1 2, from -0.8, to 0.8, most 2} {does Lamp, of Farol portátil, from -0.75, to -0.6, chance 0.7}
- **caja fuerte** from 0.08, doors 0.3, wide (34 44), high (11 13), wall Plating, bits {does Chest, of cofre, from 0.5, to 0.7, rare 0.8} {does Walks, of torreta, from 0.25, to 0.35} {does Walks, of torreta, from 0.85, to 0.93, chance 0.5} {does Thing, of Barril explosivo, from 0.1, to 0.3, most 2} {does Lamp, of Luz de emergencia, from -0.98, to -0.9, low 48} {of ingeniero, from -0.5, to -0.2, most 2} {of taquilla, from -0.1, to 0.1, chance 0.5} {does Thing, of Barricada, from -0.75, to -0.5, chance 0.5}
- **las estatuas** from 0.45, often 0.8, wide (48 64), high (14 18), bits {of guardian, from -0.75, to -0.6} {of guardian, from 0.55, to 0.75} {does Walks, of golem golem_hielo golem_cristal, from -0.1, to 0.1} {of pilar, from -0.45, to -0.3} {of pilar, from 0.3, to 0.42} {of losa, from -0.9, to 0.9, most 2} {of ofrenda, from -0.25, to 0.25, most 2} {does Parts, of , from 0.16, to 0.24, rare 0.6, most 2}
- **cápsula tomada** from 0.04, to 0.8, wide (54 68), high (14 18), bits {of capsula, looks 0 2, from -0.1, to 0.15} {of huevos, looks 1 2 3, from -0.8, to 0.85, least 3, most 5} {does Hangs, of saco-luz, from -0.6, to 0.6, most 2} {does Hangs, of tela, looks 2 3 4, from -0.7, to 0.7, most 3} {of ingeniero, from 0.4, to 0.55} {does Arm, of , from 0.5, to 0.7, rare 0.4} {does Walks, of larva, from -0.8, to 0.8, least 2, most 4} {does Walks, of acaro, from -0.6, to 0.6, most 3} {of asiento, from -0.5, to -0.3, chance 0.6} {of resto, from -0.9, to 0.9, most 3}
- **la veta** from 0.2, doors 0, wide (44 58), high (12 15), vein Gold, bits {of perforadora, from 0.42, to 0.6, chance 0.9, faces} {of ingeniero, from -0.2, to 0.1} {of herramienta, from -0.6, to 0.1, most 2} {of pila-mineral, looks 0 3 4, from -0.9, to -0.6} {does Lamp, of Lámpara de mina, from -0.6, to 0.2, low 40} {of caja-herramientas, from -0.5, chance 0.6} {does Walks, of minero, from -0.7, to -0.5, chance 0.2}
- **fuga de frío** from 0.25, wide (52 68), high (13 17), deep (6 8), pool (0.38 0.82), liquid Water, bits {of tanque-frio, from -0.6, to -0.42} {does Thing, of Barril congelante, from -0.95, to -0.65, most 2} {of ingeniero, looks 1 2 6, from 0.4, to 0.6, pool} {does Parts, of , from 0.45, to 0.55, rare 0.5, most 2, pool} {does Fill, from -0.95, to -0.3, high 3, mat Snow} {does Flies, of dron_hielo, from -0.2, to 0.5, chance 0.7} {does Hangs, of cristal-techo, looks 0 3, to 0.8} {does Fill, to 1, low -11, high 1, mat Ice, pool}
- **reactor enterrado** from 0.4, doors 0.35, wide (38 48), high (12 14), wall Concrete, bits {of reactor, from 0.1, to 0.3} {does Fill, from 0.02, to 0.4, high 4, mat Uranium} {does Chest, of cofre, from 0.72, to 0.85, rare 1} {does Parts, of , from 0.55, to 0.65, rare 0.6, most 2} {of ingeniero, from -0.7, to -0.2, most 2} {does Lamp, of Luz de emergencia, from -0.98, to -0.9, low 48} {does Walks, of infectado_blindado hinchado, from -0.3, to 0.7, most 2} {of generador tablero, from -0.6, to -0.3, chance 0.6}
- **obelisco** from 0.3, often 0.12, doors 1, plinth 11, wide (108 120), high (40 47), bits {of obelisco} {of tableta, from 0.14, to 0.15} {of losa, from -0.8, to -0.4, most 2} {of ofrenda, from -0.3, to -0.2} {of ofrenda, from 0.25, to 0.35} {of ingeniero, looks 4 6 7, from 0.45, to 0.7} {of estela, from 0.6, to 0.85} {of pilar, from -0.9, to -0.65} {of huesos, from -0.9, to 0.9, most 2}
- **pozo inundado** from 0.12, wide (30 38), high (11 14), deep (24 34), pool (0.24 0.76), liquid Water, bits {of ingeniero, looks 1 2 6, from 0.3, to 0.7, pool} {does Arm, of , from 0.4, to 0.6, chance 0.7, rare 0.5, pool} {does Parts, of , from 0.3, to 0.7, rare 0.5, most 2, pool} {of cristal-vivo, looks 0 6, from 0.2, to 0.8, pool} {does Flies, of medusa, to 0.4, chance 0.8} {of escalera, from -0.7, to -0.6, chance 0.4}
- **jardín** from 0.03, to 0.95, often 1.3, wide (50 76), high (16 21), bits {of seta, looks 0 1 2, from -0.6, to 0.6, least 2, most 3} {of seta, looks 3 4 5 6, from -0.9, to 0.9, least 2, most 4} {of hongo, from -0.9, to 0.9, least 2, most 4} {does Fill, from -0.7, to -0.2, high 2, mat FungusDust} {does Hangs, of hilos, from -0.6, to 0.6, most 2} {does Walks, of larva, from -0.8, to 0.8, most 3} {does Walks, of hinchado infectado, from -0.5, to 0.5, chance 0.6} {of ingeniero, looks 4 6 7, from -0.7, to 0.7, chance 0.6} {does Parts, of , from -0.6, to 0.6, chance 0.4, rare 0.3}
- **fumarola** from 0.62, often 1.3, wide (50 68), high (14 18), deep (4 6), pool (0.3 0.66), liquid Lava, bits {of respiradero, from -0.9, to -0.5, most 2} {of respiradero, from 0.5, to 0.9} {of huesos, from -0.8, to 0.8} {does Parts, of , from 0.75, to 0.9, chance 0.6, rare 0.5, most 2} {does Walks, of infectado_ardiente golem, from 0.4, to 0.8, chance 0.5} {does Hangs, of estalactita, looks 6 7 8, from -0.8, to 0.8, most 3}
- **bolsa de gas** from 0.04, to 0.85, often 1.2, wide (34 48), high (10 14), shut, bits {does Fill, from -1.25, to 1.25, high 160, mat Fumes} {of ingeniero, looks 0 1 2 3 5, from -0.5, to 0.5, least 2, most 3} {does Parts, of , from -0.3, to 0.5, rare 0.4, most 2} {does Arm, of , from 0.2, to 0.6, chance 0.5, rare 0.4} {of herramienta, looks 0 1 2, from -0.5, to 0.5} {of cartel-mina, looks 2, from -0.1, to 0.1, chance 0.5}
- **estante de sodio** from 0.2, to 0.95, often 0.9, doors 0.6, wide (32 42), high (12 14), deep (3 4), pool (0.25 0.75), liquid Water, wall Tile, bits {does Beam, from -1.1, to 1.1, low 62, high 6, mat Sodium} {of consola taquilla, from -0.9, to -0.65} {of tubo, looks 3 4, from 0.6, to 0.7, chance 0.7} {does Parts, of , from 0.78, to 0.88, rare 0.5, most 2} {does Lamp, of Panel de techo, from -0.9, to -0.7, chance 0.8, low 40} {does Walks, of infectado, from -0.9, to 0.9, most 2}
- **charca de ácido** from 0.08, often 1.2, doors 0.95, wide (34 50), high (10 14), deep (3 5), pool (0.22 0.78), liquid Acid, bits {does Hangs, of saco, from -0.5, to 0.5, most 3} {of huesos, from -0.9, to 0.9} {of huevos, looks 0 1 2, from 0.72, to 0.92} {does Parts, of , from 0.8, to 0.92, chance 0.5, rare 0.3} {does Hangs, of estalactita, from -0.8, to 0.8, most 3}
- **grieta de lava** from 0.35, often 1.2, doors 0.95, wide (32 46), high (12 16), deep (14 20), pool (0.32 0.68), liquid Lava, bits {of respiradero, from -0.92, to -0.6} {of respiradero, from 0.6, to 0.92} {does Hangs, of estalactita, from -0.7, to 0.7, least 2, most 4} {does Flies, of dron_fuego deriva, from -0.3, to 0.3, chance 0.4}
- **polvorín** from 0.1, often 1.1, wide (34 46), high (10 13), wall Rusted, bits {does Thing, of Barril explosivo, from -0.8, to 0.8, least 3, most 5} {does Fill, from -0.6, to 0.5, high 2, mat Gunpowder} {does Crates, of , from 0.5, to 0.7, least 2, most 4} {of generador, from -0.9, to -0.7} {does Lamp, of Luz de emergencia, from -0.98, to -0.9, low 48} {does Walks, of torreta petardo infectado, from 0.3, to 0.8} {does Parts, of , from 0.75, to 0.9, rare 0.5, most 2}
- **sala inundada** from 0.15, wide (40 54), high (11 14), deep (3 4), pool (0.15 0.85), liquid Water, wall Tile, bits {of generador, from 0.3, to 0.6, pool} {does Flies, of medusa, from -0.3, to 0.3, chance 0.6} {does Walks, of acaro_chispa, from -0.95, to -0.8, most 2} {does Lamp, of Tubo de techo, from -0.9, to 0.9, most 2, low 40} {does Parts, of , from 0.86, to 0.95, rare 0.4, most 2}
- **criadero de esporas** from 0.08, often 1.2, wide (40 58), high (14 19), bits {of seta, looks 0 1 2, from -0.8, to 0.8, least 3, most 5} {does Hangs, of saco-luz, from -0.7, to 0.7, least 2, most 4} {of hongo, from -0.9, to 0.9, least 3, most 6} {does Fill, from -0.6, to 0.6, low 2, high 26, mat FungusGas} {does Walks, of hinchado larva, from -0.6, to 0.6, most 2} {does Parts, of , from -0.3, to 0.3, rare 0.4}
- **la celda** from 0.35, wide (28 36), high (11 13), wall Concrete, shut, bits {of ingeniero, looks 4 6 7, from -0.6, to -0.3} {of huesos, from -0.2, to 0.8, least 2, most 3} {does Walks, of segador acechador acechador_velo, from 0.5, to 0.8} {does Parts, of , from -0.1, to 0.2, rare 0.7, most 2} {of camilla, from 0.1, to 0.3, chance 0.6} {of ofrenda, looks 1 4, from -0.8, to -0.6}
- **techo de agujas** from 0.04, often 1.6, wide (30 46), high (9 99), open, bits {does Hangs, of estalactita, from -0.9, to 0.9, least 6, most 10} {of huesos, from -0.6, to 0.6, most 2} {of ingeniero, from -0.4, to 0.4, chance 0.4}
- **respiraderos** from 0.3, often 1.5, wide (30 44), high (8 99), open, bits {of respiradero, from -0.9, to 0.9, least 3, most 4} {of huesos, from -0.5, to 0.5, chance 0.6}
- **paso cerrado** from 0.08, often 1.2, wide (32 44), high (7 99), open, bits {does Thing, of Barricada, from -0.6, to -0.4} {does Thing, of Barril explosivo, from -0.2, to 0.6, least 2, most 3} {of generador, from 0.6, to 0.85} {does Walks, of torreta, from 0.85, to 0.95} {of cartel-mina, looks 0 3, from -0.95, to -0.8}
- **ejecución** from 0.05, wide (34 46), high (8 99), open, bits {of atado, from -0.7, to 0.3, least 2, most 4} {of bandera, from 0.7, to 0.85} {does Thing, of Bolsas de arena, from 0.45, to 0.65, chance 0.7} {of ingeniero, looks 1 2, from -0.8, to 0.2, least 0, most 2} {does Lamp, of Reflector de obra, from 0.85, to 0.98, chance 0.8} {of linterna, from -0.2, to 0.5, chance 0.5}
- **tumbas** to 0.9, often 1.2, wide (32 48), high (6 99), open, bits {of tumba, from -0.9, to 0.9, least 3, most 5} {of ofrenda, from -0.5, to 0.5, chance 0.5} {does Parts, of , from -0.6, to 0.6, chance 0.35, rare 0.2} {of herramienta, looks 1 2, from -0.9, to 0.9} {of ingeniero, looks 4 5, from 0.5, to 0.9, chance 0.4}
- **combate** from 0.06, often 1.5, wide (40 56), high (7 99), open, bits {does Walks, of recluta soldado, from -0.95, to -0.6, least 2, most 3} {does Walks, of infectado sabueso acaro, from 0.55, to 0.95, least 2, most 4} {does Thing, of Barricada, from -0.5, to -0.35} {of ingeniero, from -0.3, to 0.5, most 2} {does Lamp, of Barra luminosa, from -0.3, to 0.2, most 2} {of mochila, from -0.9, to -0.6, chance 0.5} {does Parts, of , from -0.3, to 0.3, chance 0.4, rare 0.25}
- **osario** from 0.3, wide (36 50), high (8 99), open, bits {of osamenta, from -0.6, to -0.2} {of osamenta, from 0.3, to 0.7, chance 0.8} {of huesos, from -0.9, to 0.9, least 2, most 4} {does Walks, of acechador, from -0.3, to 0.5, chance 0.7} {of muda, from -0.6, to 0.8, chance 0.5} {does Parts, of , from -0.2, to 0.2, chance 0.4, rare 0.4}
- **campamento muerto** from 0.03, to 0.85, often 1.2, wide (34 46), high (7 99), open, bits {of carpa, from -0.75, to -0.45} {of ingeniero, from -0.3, to 0.6, most 3} {of mochila, from -0.4, to 0.6, most 2} {does Lamp, of Farol portátil, from -0.2, to 0.3, chance 0.7} {of botin, from 0.4, to 0.75, chance 0.6} {does Parts, of , to 0.6, chance 0.7, rare 0.2, most 2} {of basura, from -0.8, to 0.8, most 2} {does Walks, of infectado, from 0.5, to 0.9, chance 0.5}
- **chatarreros** to 0.7, often 1.2, wide (34 48), high (7 99), open, bits {of tobera chatarra, from -0.5, to -0.1} {of chatarra, from 0.1, to 0.6} {of resto, from -0.8, to 0.8, most 3} {does Walks, of carronero, from -0.7, to 0.7, most 2} {does Walks, of saqueador, from -0.7, to 0.7, chance 0.6} {of botin, from 0.6, to 0.8} {does Crates, of , from -0.8, to -0.6, most 2} {of fogata, looks 1, from -0.2, to 0.1} {does Parts, of , from -0.4, to 0.4, chance 0.6, rare 0.3}
- **puesta** from 0.15, often 1.2, wide (28 40), high (6 99), open, bits {of huevos, looks 1 2 3, from -0.8, to 0.8, least 3, most 4} {of capullo, looks 3 4, from -0.6, to 0.6} {does Hangs, of saco tela, from -0.6, to 0.6, most 2} {does Walks, of acaro acaro acaro_acido, from -0.9, to 0.9, most 2} {does Hangs, of saco-luz, from -0.4, to 0.4, chance 0.6} {does Parts, of , from -0.3, to 0.3, chance 0.6, rare 0.4}
- **medición** from 0.4, often 0.8, wide (28 40), high (7 99), open, bits {of sensor, from -0.6, to -0.3} {of sensor, from 0.3, to 0.6, chance 0.7} {of mesa, from -0.1, to 0.1} {of estela, from 0.7, to 0.85} {does Lamp, of Barra luminosa, from -0.2, to 0.3} {of ingeniero, looks 0 5, from 0.1, to 0.5, chance 0.6} {does Parts, of , from -0.1, to 0.2, chance 0.5, rare 0.5} {does Flies, of deriva vigia, from -0.5, to 0.5, chance 0.6}

## Grupos de criaturas: `Map.Kinds` (of: quién, de cuántos a cuántos)

- **acaros** of (acaro 2 4), to 1, often 3, near nido
- **larvas** of (larva 3 6), to 1, often 2, stone Dirt, near nido
- **infectados** of (infectado 1 3), from 0.03, to 0.9, often 2.4, room 3, near derrumbe capsula taller
- **jauria** of (sabueso 2 3), from 0.08, to 0.85, often 1.6, room 5
- **carroneros** of (carronero 1 2) (saqueador 0 1), to 0.75, often 1.6, room 4, near campamento
- **reclutas** of (recluta 1 3), from 0.1, to 0.7, often 1.3, room 4, near puesto deposito
- **vigias** of (vigia 1 2), from 0.05, to 0.9, often 1, room 4, flies, near puesto deposito mina
- **derivas** of (deriva 1 3), from 0.15, to 1, often 1.4, room 5, flies, near portal laboratorio
- **patrulla** of (soldado 1 2) (recluta 0 2) (soldado_escopeta 0 1) (cabo 0 1), from 0.38, to 1, often 1.4, room 5, near puesto laboratorio
- **quimicos** of (soldado_quimico 1 2), from 0.5, to 1, often 0.5, room 5, near laboratorio
- **petardos** of (petardo 1 3), from 0.3, to 1, often 0.9, room 4, flies, near deposito
- **torreta** of (torreta 1 1), from 0.25, to 1, often 0.8, room 4, near puesto deposito
- **soldadores** of (soldador 1 1), from 0.25, to 1, often 0.7, room 4, near taller mina
- **drones** of (dron_fuego 0 1) (dron_hielo 1 1), from 0.4, to 1, often 0.7, room 5, flies, near deposito
- **acechador** of (acechador 1 1), from 0.22, to 1, often 1.3, room 4
- **corrosivos** of (acaro_acido 1 2) (acaro 1 2), from 0.35, to 1, often 1, near nido
- **chispas** of (acaro_chispa 1 3), from 0.35, to 1, often 0.9
- **hinchado** of (hinchado 1 1) (infectado 0 2), from 0.4, to 1, often 0.9, room 4, near nido
- **caidos** of (infectado_blindado 1 2) (infectado 0 1), from 0.5, to 1, often 0.9, room 4, near derrumbe puesto
- **ardiente** of (infectado_ardiente 1 2), from 0.55, to 1, often 0.6, room 4
- **medusas** of (medusa 1 2), from 0.4, to 1, often 0.7, room 6, flies
- **golem frio** of (golem_hielo 1 1), from 0.5, to 1, often 0.6, room 7, stone Granite
- **golem** of (golem 1 1), from 0.62, to 1, often 0.9, room 7, stone Granite
- **golem claro** of (golem_cristal 1 1), from 0.7, to 1, often 0.6, room 7, stone Obsidian
- **ciempies** of (ciempies 1 1), from 0.55, to 1, often 0.6, room 3, stone Dirt
- **escupidores** of (escupidor 1 1) (larva 0 3), from 0.7, to 1, often 0.6, room 5, near nido
- **segador** of (segador 1 1), from 0.78, to 1, often 0.6, room 5
- **jauria grande** of (sabueso_alfa 1 1) (sabueso 2 3), from 0.75, to 1, often 0.6, room 6
- **minero** of (minero 1 1), from 0.45, to 1, often 0.3, room 6, near mina
- **coro** of (coro 1 1), from 0.8, to 1, often 0.6, room 7, flies, near portal
- **enjambre** of (enjambre 1 2), from 0.03, to 0.9, often 0.9, room 4, flies, near nido
- **garrapatas** of (garrapata 2 4), from 0.05, to 1, often 1.1, near nido
- **esporados** of (esporado 1 2), from 0.06, to 0.9, often 0.9, room 4
- **rodadores** of (rodador 1 2), from 0.06, to 0.95, often 0.9, room 4, near taller deposito
- **escuadra** of (cabo 1 1) (soldado 1 2) (escudero 0 1) (medico 0 1) (recluta 0 1), from 0.4, to 1, often 0.9, room 6, near puesto laboratorio
- **avanzada** of (escudero 1 1) (soldado 1 2), from 0.45, to 1, often 0.6, room 5, near puesto
- **zapadores** of (zapador 1 1) (recluta 0 1), from 0.4, to 1, often 0.5, room 5, near mina derrumbe
- **vectores** of (vector 1 2), from 0.4, to 1, often 0.7, room 4, near laboratorio
- **sembrador** of (sembrador 1 1), from 0.35, to 1, often 0.6, room 4, near nido
- **cangrejos** of (cangrejo 1 1) (reparador 0 2), from 0.35, to 1, often 0.7, room 5, near taller deposito
- **bobinas** of (bobina 2 2), from 0.4, to 1, often 0.6, room 6, near laboratorio taller
- **ponedoras** of (ponedora 1 1), from 0.35, to 1, often 0.5, room 5, near mina
- **asalto** of (asalto 3 3), from 0.7, to 1, often 0.5, room 8, flies, near puesto
- **adiestrador** of (adiestrador 1 1), from 0.65, to 1, often 0.5, room 5, near puesto
- **portador** of (portador 1 1) (soldado 0 2), from 0.72, to 1, often 0.4, room 5, near portal laboratorio
- **fusilero** of (fusilero_grieta 1 1), from 0.75, to 1, often 0.4, room 5, near portal laboratorio
- **gravitador** of (gravitador 1 1) (soldado 0 1), from 0.7, to 1, often 0.4, room 6, near laboratorio
- **ausente** of (ausente 1 1), from 0.7, to 1, often 0.5, room 5, near portal
- **geometria** of (geometria 1 1), from 0.78, to 1, often 0.5, room 8, flies, stone Obsidian
- **nudo** of (nudo 1 1), from 0.75, to 1, often 0.5, room 7, flies, near portal
- **senuelo** of (senuelo 1 1), from 0.6, to 1, often 0.7, room 3, near derrumbe mina
- **heredero** of (heredero 1 1) (infectado 0 2), from 0.65, to 1, often 0.6, room 4
- **fabulador** of (fabulador 1 1), from 0.7, to 1, often 0.5, room 5
- **compactador** of (compactador 1 1), from 0.65, to 1, often 0.3, room 7, near mina deposito
- **nodo** of (nodo 1 1) (vigia 1 2) (dron_hielo 0 1), from 0.65, to 1, often 0.5, room 6, flies, near deposito
- **prisma** of (prisma 1 1), from 0.8, to 1, often 0.6, room 8, flies, stone Obsidian

## Decoración: `Map.Growths`

- **estalactita** hangs, sorts, from 0.02, to 1, often 5, room 7
- **liana** hangs, to 0.7, often 7, room 9, stone Dirt
- **tela** hangs, from 0.15, to 1, often 0.5, room 6
- **estalagmita** sorts, from 0.02, to 1, often 3, room 7
- **piedras** sorts, from -1, to 1, often 5, room 3
- **musgo** to 0.7, often 7, room 3, stone Dirt
- **hongo** from 0.04, to 1, often 1.6, room 4
- **geoda** from 0.3, to 1, often 2.6, room 4, stone Granite
- **geoda** from 0.5, to 1, often 3, room 4, stone Obsidian
- **huesos** from 0.05, to 1, often 0.5, room 3
- **osamenta** from 0.1, to 1, often 0.3, room 8
- **basura** from -1, to 0.8, often 0.6, room 3
- **estela** from 0.5, to 1, often 0.5, room 8

## Luces: `Map.Glows`

- **seta** from 0.08, to 0.95, often 3, room 11, looks 0 1 2, small 3 4 5 6
- **seta** to 0.8, often 3, room 4, looks 3 4 5 6, small 3 4 5 6
- **musgo-luz** hangs, to 0.75, often 4, room 4, stone Dirt
- **musgo-luz** hangs, from 0.2, to 1, often 1.4, room 4
- **hilos** hangs, from 0.06, to 1, often 3.4, room 10
- **saco-luz** hangs, from 0.3, to 1, often 1.8, room 9
- **cristal-vivo** from 0.04, to 0.6, often 2.4, room 8, looks 0 1, small 0
- **cristal-vivo** from 0.3, to 0.9, often 2.4, room 8, looks 2 3, small 2, stone Granite
- **cristal-vivo** from 0.55, to 1, often 3, room 8, looks 4 5, small 4, stone Obsidian
- **cristal-vivo** from 0.2, to 1, often 1.8, room 8, looks 6 7, small 6
- **cristal-techo** hangs, from 0.04, to 0.7, often 2, room 9, looks 0 3, small 0
- **cristal-techo** hangs, from 0.5, to 1, often 2.6, room 9, looks 1 4, small 1, stone Obsidian
- **cristal-techo** hangs, from 0.3, to 0.9, often 1.8, room 9, looks 2 5, small 2, stone Granite
- **respiradero** from 0.45, to 1, often 6, room 6, small 1 4
- **Lámpara de mina** hangs, lamp, to 0.75, often 1.6, room 6
- **Farol portátil** lamp, to 0.85, often 1.6, room 4
- **Barra luminosa** lamp, from 0.08, to 1, often 1.2, room 4
- **Baliza de aterrizaje** lamp, from 0.2, to 0.9, often 0.6, room 5
- **Celda de plasma** lamp, from 0.55, to 1, often 0.6, room 5

## Números

`game/Level/Map.cs`

- `Point = 8, Wide = 27 * Core.Cells.Zone, High = 19 * Core.Cells.Zone` (whole zones: a little over 16 x 20 windows of 854 x 484)
- `W = Wide / Point, H = High / Point`
- `Screen_ = 854 / Point, Row = 484 / Point`
- `Edge = 14` points of rock all round it, but over it
- `Surface = H - 5 * Row / 2`
- `Cx = 6, Cy = 5, w = W / Cx, h = H / Cy`
- `GapX = 88, GapY = 44`
- `MegasLeast = 2, MegaWide = 340` how many there are at the least; how wide each, in points; and that what is being made is a part of one, with a way out at both ends, and where it begins
- `PodsWide = 45` points that the three of them take up
- `Begins = (int)(8.5f * Screen_)`
- `HisH = 5`
- `Tank = 150, Up = 3.2f, Along = 1.1f`
- `Turns = 10`
- `AltarsNear = 34` points between any two, at the least
- `N = Core.Cells.Zone, P = N / Point`
- `N = Core.Cells.Zone`

`game/Level/Level.cs`

- `Across = 8, Down = 7, W = Across * Cells.Zone, H = Down * Cells.Zone, ZonesWide = Map.Wide / Cells.Zone, ZonesHigh = Map.High / Cells.Zone`
- `All = Cells.Zone * Cells.Zone`

`game/Level/World.cs`

- `Z = Cells.Zone`
- `Keeps = 1536, Holds = 1280` cells there always are on each side of him, along and up, where there is level
- `Thick = 6`
- `Uneasy = 420`
- `Round = 120`
- `Rx = 17, Ry = 31`

`game/Level/Layers.cs`

- `HerdsNear = 24, Calm = 62` points between any two; and with nobody, about where he begins
- `GlowsNear = .56f` of a window, between any two
- `GrowthsNear = 5` points between two of the same side
- `Herds_ = 2000, Growths_ = 10000, Lights_ = 30000` herded: for the tests that want nobody in the caves

`game/Level/Encounters.cs`

- `NearX = 20, NearY = 12` from any of them to whatever else is built, in points
- `MeetsNear = 58`
- `Meets_ = 4000`

`game/Level/Sites.cs`

- `Altars_ = 1000` for the tests that want only the ground of a level
- `P = Map.Point`
- `h = 61`

