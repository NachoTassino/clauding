# Las cuatro clases de los próximos mapas

Pedido y aprobado por el usuario el 2026-12-28. Seis piedras, seis líquidos y seis decorados por clase, para los mapas que siguen (no para el nivel 1). **Decorado** es una pieza anclada al piso, la pared o el techo. (A): solo aspecto. Entre comillas invertidas, su nombre en el código.

**Para una segunda tanda**, no hechos: A9 Marea inversa (líquido que cae hacia arriba), A12 Espejo quieto (te refleja un segundo tarde), T12 Licor del portal (lo que cae sale por otra fuente).

**Ya están en el juego**, pero en ningún mapa todavía: solo en la sala de pruebas, en cuatro salas sobre los estantes (`game/Halls.cs`). Falta decidir con el usuario en qué mapas van y cómo son.

**Dónde está cada cosa**
- La tabla de materiales: `game/Sim/Materials.cs`. Lo que hacen en la grilla: `game/Sim/Places.cs` (sangrar, secarse, convertir, digerir, cuajar). Lo que excede la grilla y cómo se ven: `game/Kinds.cs` (gritos, larvas, piel que cierra, piezas que flotan, linfa, ojos, runas, venas).
- Las manchas nuevas (marcado, velado, uno de ellos, envenenado): `game/Sim/Stains.cs`. Qué ven las criaturas: `game/Actors.cs`. La luz que se traga la piedra sin luz: `game/Glow.cs`. Seda y cartílago contra los disparos: `game/Shots.cs`.
- Los decorados que hacen algo: `game/Fixtures.cs`. De qué son cuando se caen: `game/Falling.cs`.
- Los ojos del basalto: `game/Eyes.cs`; su piedra se hace en `taller/ojos` (`python ojos.py ../../art/textures`).
- Las texturas: `game/Paint/Classes.cs`; los modelos: `taller/estructuras/clases.js`.
- Las pruebas: sección `Kinds`, en `game/KindsTest.cs`; con `--halls <carpeta>` y ventana, además saca fotos de las salas.

## Abismo
Negro violáceo, turquesa frío, blanco hueso; sin rojo. La piedra parece saber que estás ahí.

- **A1 Basalto de ojos** `EyeBasalt`: ojos separados, de cuatro tamaños, casi siempre cerrados: cerrado, el ojo es piedra con una sola línea. Cada tanto uno se abre, mira para un lado y para otro y se cierra, esté o no el jugador. Solo a 80 celdas de él lo ve (`Range`, en `game/Eyes.cs`): se abre, la pupila se achica a un hilo y tiembla, y lo sigue. El que lo ve alerta a sus vecinos, y esos a los suyos, en cadena. Mientras alguno lo tenga a la vista, los alertados ven cada vez más lejos, hasta un 300 % más (`Grows`: 320 celdas), y se siguen sumando. Termina recién cuando el jugador sale de la vista de todos. Dan luz: se los ve de lejos en la oscuridad. Diseño del usuario (2026-12-30): fondo y reborde negros, arterias violetas, hendidura negra con un hilo blanco y luz violeta que se deshilacha en el vacío, sin iris ni pestañas.
- **A2 Piedra sin luz** `Lightless`: se traga la luz de las lámparas cercanas; filo violeta.
- **A3 Piedra plegada** `Folded` (A): capas dobladas en ángulos imposibles. La roca común de la clase.
- **A4 Piedra cantora** `Singing`: agujeros de flauta; al romperla grita y atrae criaturas.
- **A5 Vidrio de vacío** `VoidGlass`: estrellas adentro que se mueven a otro ritmo; se parte de un golpe.
- **A6 Hierro de estrella muerta** `StarIron`: conduce, brilla violeta con carga. El metal de la clase.
- **A7 Icor negro** `Ichor`: mancha; las del abismo ven al manchado desde más lejos.
- **A8 Vacío líquido** `Void`: no se flota, todo se hunde.
- **A10 Luz líquida** `LiquidLight`: ilumina; con electricidad se vuelve plasma.
- **A11 Baba de velo** `Veil`: cubre; te ven desde la mitad de distancia. Contraparte de A7.
- **A13 Tentáculos de grieta** `tentaculos`: se mecen y se esconden si te acercás.
- **A14 Ojo enterrado** `ojo-enterrado`: pestañea y te sigue.
- **A15 Columna de leviatán** `vertebras` (A): cruza el techo de una caverna.
- **A16 Flor de manos** `flor-manos`: se cierra cuando pasa un disparo.
- **A17 Grieta al otro lado** `grieta-cielo`: otro cielo adentro; da luz.
- **A18 Absorbidos** `absorbidos` (A): siluetas humanas a medio hundir en la piedra.

## Carne
Rojo oscuro, rosa, marfil, amarillo grasa. El mapa es un cuerpo; cavarlo es lastimarlo.

- **C1 Piedra viva** `LivingRock`: venas que laten; sangra al romperse. La base de la clase.
- **C2 Músculo** `Muscle`: se contrae con los disparos; blando, se quema.
- **C3 Hueso macizo** `Bone`: duro como el granito.
- **C4 Grasa** `Fat`: con calor se derrite en sebo.
- **C5 Cartílago** `Cartilage`: los disparos rebotan.
- **C6 Piel** `Skin`: los agujeros cicatrizan de a poco; nunca se cierra encima del jugador.
- **C7 Linfa** `Lymph`: cura de a poco y se gasta.
- **C8 Bilis** `Bile`: mancha y marea.
- **C9 Sebo** `Tallow`: arde mucho tiempo; al enfriarse vuelve a ser grasa.
- **C10 Sangre vieja** `OldBlood`: se seca y forma costra.
- **C11 Médula** `Marrow`: convierte tierra y piedra en piedra viva, hasta gastarse.
- **C12 Jugo gástrico** `Gastric`: disuelve cadáveres, carne y madera, no piedra; larga gas inflamable.
- **C13 Corazón de pared** `corazon`: late y da luz; si se rompe, las venas cercanas se apagan.
- **C14 Dentadura** `dentadura` (A): muelas y colmillos en piso y techo.
- **C15 Válvula** `valvula`: puerta de carne que se abre al acercarse y se cierra detrás.
- **C16 Costillar** `costillar` (A): arcos a lo largo de un pasillo.
- **C17 Pulmones** `pulmones`: se inflan y largan vapor.
- **C18 Venas colgantes** `venas`: cortadas, chorrean sangre.

## Antiguos
Piedra azul grisácea, negro pulido, oro y la luz violeta del obelisco. Todo es exacto, tallado y con propósito.

- **T1 Piedra de templo** `Temple` (A): bloques perfectos, guardas talladas. La base de la clase.
- **T2 Piedra sagrada** `Sacred`: daña a las del abismo que la pisan.
- **T3 Piedra de obelisco** `Rune`: runas que se encienden al acercarse o dispararle.
- **T4 Piedra de procesión** `Procession` (A): figuras que caminan todas hacia el mismo lado; podrían señalar el portal.
- **T5 Jade de ofrenda** `Jade`: deja pasar la luz; se parte como vidrio.
- **T6 Piedra suspendida** `Hover`: el pedazo que se corta queda flotando.
- **T7 Agua consagrada** `Holy`: limpia todas las manchas; daña a la plaga.
- **T8 Oro vivo** `LiveGold`: con electricidad se endurece y forma piso (`GoldSet`) por algo más de diez segundos, y vuelve a ser líquido. No vale dinero.
- **T9 Tinta de runas** `Ink`: donde se seca quedan signos que brillan.
- **T10 Aceite votivo** `Votive`: llama violeta que alumbra y no quema.
- **T11 Ámbar lento** `SlowAmber`: adentro todo va a media velocidad, también los disparos.
- **T13 Coloso enterrado** `coloso` (A): una cara de piedra de un cuarto de pantalla.
- **T14 Anillos astronómicos** `anillos`: todavía giran.
- **T15 Brasero votivo** `brasero`: se enciende cuando llegás.
- **T16 Mural** `mural` (A): cuenta qué pasó ahí.
- **T17 Arco roto** `arco-roto`: sus pedazos flotan donde estaban.
- **T18 Puerta ciega** `puerta-ciega`: portal sellado, con las cinco luces de la tableta.

## Criaturas espaciales
Verde petróleo, violeta amoratado, seda blanca, nácar y luz verde enferma. Todo lo hizo alguien que puede volver. **Nada de abejas** (usuario, 2026-12-28): ni panales, ni miel, ni colmenas.

- **N1 Piedra incubadora** `Hatchery`: cámaras bajo una piel traslúcida con algo que crece adentro; al romperlas, algunas largan baba de cría y otras una larva.
- **N2 Quitina** `Chitin`: dura como metal, no conduce.
- **N3 Barro masticado** `Mud` (A): blando. La base de la clase.
- **N4 Seda compacta** `Silk`: frena los disparos; se prende enseguida.
- **N5 Nácar** `Nacre`: refleja láseres.
- **N6 Guano petrificado** `Guano`: se enciende y estalla.
- **N7 Baba de cría** `Brood`: frena y atrae ácaros y larvas.
- **N8 Suero de muda** `Moult`: la larva que la toca se vuelve ácaro.
- **N9 Hemolinfa** `Hemolymph`: conduce muy bien; brilla con carga.
- **N10 Saliva de seda** `Spit`: al rato se endurece en seda.
- **N11 Feromona** `Pheromone`: las del nido toman al cubierto por una de ellas.
- **N12 Veneno** `Venom`: sigue dañando mientras dura la mancha.
- **N13 Saco madre** `saco-madre`: cuelga del techo, del tamaño de una habitación; a contraluz se ve lo que crece adentro. La tercera versión ya eclosionó.
- **N14 Torre de termitero** `termitero`: por los agujeros asoma algo.
- **N15 Caparazón gigante** `caparazon` (A): criatura muerta y hueca, se pasa por ella.
- **N16 Despensa** `despensa`: presas envueltas en seda; una todavía se mueve.
- **N17 Criadero luminoso** `criadero`: se apaga al acercarse.
- **N18 Embudo de seda** `embudo`: una boca de tela con un túnel detrás.
