Lo que las tablas no dicen, a mano. Un tema por título; cada `archivo.cs#palabras` tiene que existir tal cual en ese archivo, o la prueba "Sheets" falla. En las tablas figura solo lo que cada fila tiene distinto de lo normal; lo normal está en la lista de campos.

# proyectiles

**Unidades:** velocidades en celdas por segundo y gravedad en celdas/s², como en Noita (en el código están por paso: 60 pasos por segundo). Tiempos en pasos. Una celda es un punto de la grilla; la pantalla mide 854 x 484 celdas.

**Cómo funciona**
- Un proyectil es una fila. Uno nuevo: la fila y su lugar en `Plain` (`game/Sim/Weapons.cs#static readonly Projectile[] Plain`), el ícono (`taller/iconos/iconos.js`, con el nombre del campo) y nombre y descripción en `texts/en.txt`.
- Con gatillo y con temporizador se hacen solos: `game/Sim/Weapons.cs#static Projectile[] Every()`.
- El arma arma el disparo en `game/Sim/Weapons.cs#public bool Fire(`: todo lo que sale junto comparte un estado; los módulos lo cambian con `game/Sim/Weapons.cs#public Projectile With(Boost b)`.
- No están en la grilla. Avanzan celda por celda en `game/Shots.cs#public void Step(`; primero se mueven todos y después golpean, para que los que llegan juntos peguen en lo mismo.
- Los que no vuelan (campos, muros, nubes) van por `game/Shots.cs#bool Stay(`; los láseres y rayos, enteros en un paso, por `game/Shots.cs#void Beam(`.
- El daño sale siempre de `game/Shots.cs#int Harm(`. A criaturas y jugador: `game/Actors.cs#public bool Struck(` y, alrededor, `game/Actors.cs#public void Splash(`. A objetos: `game/Shots.cs#public void Shot(`. Al terreno: `game/Sim/Weapons.cs#public void Chip(`; explosiones, `game/Sim/Blast.cs`.
- `act` es lo que le hace al suelo (derretir, congelar, rellenar...): `game/Sim/Acts.cs#public void Alter(`.
- `digs` se compara con `tough` del material: rompe lo que tiene `tough` igual o menor. Madera y hielo 0, piedra y vidrio 10, metal 12, granito 13, cristal de energía 15, diamante 16.
- Cómo se ven: `game/Shots.cs#public void Draw(` y `game/ShotLook.cs`.

**Reglas del usuario:** los disparos propios lastiman si vuelven; el agujero es tan grande como la explosión; romper terreno no deja escombros (salvo oro y hielo); nada de disparos de arena; textos cortos, directos y serios.

**Entre corchetes**, los atributos que se deducen de la fila y dicen qué módulos le sirven: Flies vuela, Steers se puede guiar, Stops choca, Strikes golpea, Spent se gasta al golpear, Opens rompe.

# modulos

**Cómo funciona**
- Un módulo cambia a todos los proyectiles de su disparo, no solo al siguiente, y saca una ranura más. Lo que se multiplica: velocidad, duración, rebote. El resto se suma.
- Qué va con qué lo dice `game/Sim/Weapons.cs#public Trait Needs`: solo actúa sobre los que tienen ese atributo; a los demás no les hace nada.
- `Boost`: lo que se suma a campos que el proyectil ya tiene. `Twist`: lo que ningún proyectil trae de fábrica (ondular, atravesar, pegarse). Se junta en `game/Sim/Weapons.cs#public void Add(Boost b)` y se aplica en `game/Sim/Weapons.cs#public Projectile With(Boost b)`; lo de `Twist` actúa en `game/Shots.cs#void Veer(`, `game/Shots.cs#int Harm(` y `game/Shots.cs#void Implode(`.
- Los múltiples, Dividir, Duplicar, Agregar gatillo y Fusión actúan al armar el disparo: `game/Sim/Weapons.cs#public bool Fire(`.
- Los pasivos actúan con el arma en la mano, sin disparar: `game/Passives.cs`.
- **Módulo fijo:** un arma puede nacer con uno que no se saca (`game/Sim/Weapons.cs#static readonly double[] Chance`).
- En el mapa se sortea primero la categoría y después cuál: `game/Sim/Weapons.cs#public static Module Found(`.
- Uno nuevo: la fila, su lugar en `All`, su opuesto en `Pairs`, qué hace, ícono, textos y su prueba en `game/TwistTest.cs`.

**Reglas del usuario:** cada modificador tiene su contraparte, que no cuenta en la cantidad pedida; los íconos que hablan de tiempo son relojes de agujas; la desventaja no se explica en el texto.

# enemigos

**Unidades:** velocidad en celdas por segundo, tiempos en pasos (60 por segundo), distancias en celdas.

**Cómo funciona**
- Una criatura es una fila de `game/ActorTypes.cs#public static readonly ActorType[] All` y un modelo 3D en `taller/`, pasado a dibujos en `art/actors/<id>.png`.
- No están en la grilla: tienen una caja que choca con lo que está parado. Sienten lo mismo que el jugador (fuego, ácido, electricidad, frío, explosiones, ahogo, golpes): `game/Actors.cs#void Feels(`.
- Cada paso: sentir, mirar (`game/Actors.cs#void Looks(`), actuar (`game/ActorMoves.cs#void Acts(`). Descansan o pasean, van a ver lo que oyen, persiguen, y buscan donde vieron a alguien por última vez.
- Caminos: `game/Nav.cs`. Caminar, trepar, volar, nadar y cavar: `game/ActorMoves.cs#void Walk(`, `game/ActorMoves.cs#void Crawl(`, `game/ActorMoves.cs#void Fly(`, `game/ActorMoves.cs#void Swim(`, `game/ActorMoves.cs#void Dig(`.
- Disparan con `game/ActorMoves.cs#void Fires(`; sus proyectiles están arriba de la tabla, en el mismo archivo.
- Facciones: Carroñeros, Compañía, Máquinas, Plaga, Abismo, Piedras. Todas pelean con todas, salvo Plaga y Abismo entre sí; las Piedras no molestan a quien no las lastime.
- Lo que hace una sola o dos (escudo, atravesar roca, prenderse, levantar muertos...) es un campo de su fila y un método en `game/ActorTricks.cs#bool Tricks(Actor a)`, `game/ActorTricks.cs#bool Does(Actor a)` o `game/ActorTricks.cs#void Wants(`. Plan y lista: `CRIATURAS.md`.
- De qué es un golpe: `game/ActorTricks.cs#public static Proof Kind_(`. `proof` nada, `tough` la mitad, `weak` por `bane`; vale igual para disparos, explosiones y lo que toca. Todas las máquinas aguantan disparos y explosiones, son débiles a electricidad y plasma, y estallan.
- Quién pelea con quién, una por una: `game/ActorTricks.cs#public static bool Foes(`; `wild` es contra todos.
- Morir deja un cuerpo con física, que se puede seguir cortando: `game/Remains.cs`.
- Dónde aparecen: los grupos de `mapas.md`, las estructuras (`game/Level/Sites.cs`) y el obelisco (`game/Obelisk.cs`).

**Reglas del usuario:** tienen que poder llegar al jugador; todas sangran lo suyo; el estilo es el de las criaturas rediseñadas.

# mapas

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

# jugador

**Unidades:** celdas por paso, 60 pasos por segundo (`180f / 60` son 180 celdas por segundo). Tiempos en pasos.

**Cómo funciona**
- Una caja con control propio, no un cuerpo físico. Cada paso: `game/Sim/Player.cs#public void Step(`. Sus celdas en la grilla son `Mat.Actor`.
- Camina sobre la arena; en agua flota hundido, en aceite se hunde. El líquido le pasa entre las piernas; el polvo se frena.
- **Vida:** 100, no se recupera sola. El daño entra por `game/Sim/Player.cs#public void Struck(` (golpes, disparos) y `game/Sim/Player.cs#void Feel()` (lo que toca); baja en `game/Sim/Player.cs#void Lose(`. Al morir, la partida termina (`game/Run.cs`).
- **Jetpack:** mantener saltar. Dura 3 s; en el piso se llena en medio segundo.
- **Aire:** 20 s, por lo que rodea la cabeza: `game/Sim/Player.cs#void Breathe()`.
- **Agacharse** (S) baja a 20 celdas; **patear** (F), `game/Kick.cs`.
- **Manchas:** lo que toca lo cubre por porcentaje, hasta 100 % entre todas; el agua limpia: `game/Sim/Stains.cs#public void Step(`. Valen igual para las criaturas. Electrocutado: 0,7 s quieto. Congelado: 2 s.
- **Mejoras:** una fila en `game/Sim/Perks.cs`; lo que le pasa al cuerpo, en `Player`; el resto, en `game/Better.cs`. Se eligen en las cápsulas (`game/Pods.cs`), una por nivel.
- **Lo que lleva:** 4 armas, 4 ítems y mochila de 16 (`game/Sim/Pack.cs`); disparar, tirar y levantar, `game/Arms.cs#void Shoot()`.
- Cómo se ve: `game/Figure.cs`, con el cuerpo de `art/actors/jugador.bin`.

**Reglas del usuario:** no hay daño por caída; sin textos de controles en pantalla.

# liquidos

**Cómo funciona**
- Un líquido es una fila de `game/Sim/Materials.cs#public static readonly Material[] All`; se mueve en `game/Sim/Cells.cs#void Move(`: cae, corre de costado (`flow`) y se hunde en lo más liviano (`density`).
- Vasos comunicantes: el nivel se iguala aunque el paso sea por abajo (`game/Sim/Levels.cs#void Survey()`, `game/Sim/Levels.cs#void Even()`). No se crea ni se pierde líquido.
- Reacciones por contacto: `game/Sim/Reactions.cs#bool Reacts(`. Lava: `game/Sim/Heat.cs#bool Lava(`. Metales derretidos que se juntan: `game/Sim/Alloys.cs`.
- Los de las cuatro clases (de `Ichor` a `Venom`) hacen además lo que dice `CLASES.md`: en la grilla, `game/Sim/Places.cs#bool Spills_(`; al que mancha, `game/Sim/Stains.cs`.
- Los disparos van al 70 % bajo un líquido y lo salpican: `game/Sim/Weapons.cs#public void Plough(`.
- **Contacto** abajo de cada uno no sale del código: es lo que apareció al dejar los dos juntos 10 segundos en una caja chica. Lo que necesita más tiempo o más cantidad no figura.
- Uno nuevo: la fila, su textura en `game/Paint/`, el nombre en `texts/en.txt`, un lugar en `game/Room.cs` y su prueba en `game/MineralTest.cs`.

# terrenos

**Cómo funciona**
- **Sólidos:** quietos en la grilla. No se caen solos; una explosión o un golpe los rompe según `tough`, `stands` y `snaps`. **Polvos:** caen y se amontonan.
- Un pedazo suelto puede ser un objeto con física (`game/Bodies.cs`): esas celdas son suyas (`held`) y la grilla no las toca.
- Romper no deja escombros, salvo oro y hielo: `game/Sim/Materials.cs#public static Mat Rubble(`.
- **Calor:** cada celda tiene temperatura y la pasa a las de al lado (`game/Sim/Warmth.cs#void Warm()`); `melts` y `melting` dicen en qué se derrite y con cuánto: 0 cualquier llama, 1 lava o metal derretido, 2 termita, 3 plasma.
- **Fuego:** `game/Sim/Heat.cs#void Burn(`. **Electricidad:** corre por lo que tiene `resists` (menos es mejor): `game/Sim/Energies.cs#public bool Electrify(`. **Imán:** atrae lo `magnetic`.
- **Uranio:** pasada cierta cantidad de radiación estalla todo lo que está unido: `game/Sim/Energies.cs#void Split()`.
- Los de las cuatro clases de los próximos mapas (de `EyeBasalt` a `Guano`) hacen además lo que dice `CLASES.md`: al romperse, en `game/Sim/Places.cs#Mat Broken(`; lo demás, en `game/Kinds.cs#void Settles()`.
- Texturas: `game/Paint/`, a `art/textures`.
- **Contacto** abajo de cada uno: lo que apareció al dejar los dos juntos 10 segundos en una caja chica, no lo que dice el código. Lo que necesita más tiempo o más cantidad no figura.

**Reglas del usuario:** nada cae despacio; nada de derrumbes de arena al romper.

# gases

**Cómo funciona**
- **Gases:** no se mueven por peso, cada uno tiene su regla en `game/Sim/Heat.cs#void Drift(`: suben (también como burbujas por un líquido), salvo el oxígeno, que se reparte, y el gas pesado y el polen, que bajan. Todos se apagan con el tiempo (`life`): el vapor vuelve a ser agua, y el vapor ácido, ácido.
- Un gas espeso no se respira; el oxígeno llena el aire. Al jugador lo atraviesan.
- **Energías:** duran un momento y hacen lo suyo al tocar: fuego (`game/Sim/Heat.cs#void Flame(`), electricidad (`game/Sim/Energies.cs#void Spark(`), frío (`game/Sim/Energies.cs#void Frost(`), imán (`game/Sim/Energies.cs#void Attract()`), plasma (`game/Sim/Energies.cs#void Plasma(`), radiación (`game/Sim/Energies.cs#void Radiation(`).
- La barrera es energía parada: solo la cruzan los gases.
- **Contacto** abajo de cada uno: lo que apareció al dejar los dos juntos 10 segundos en una caja chica (las energías se renuevan cada segundo). Lo que necesita más tiempo o más cantidad no figura.

**Regla del usuario:** el fuego se ve como energía: brillante, borroso, sin grano ni colores oscuros.
