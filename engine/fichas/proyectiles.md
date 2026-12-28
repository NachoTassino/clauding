# Proyectiles

<!-- Lo escribe el juego: Corefall.exe --sheets fichas. Lo que está escrito a mano se cambia en notas.md -->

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


## Qué es cada campo (de `game/Sim/Weapons.cs`)

```
public int life, more;              // how long it flies: so much, give or take
public float falls, drag;           // what it gains downwards, and the share of its speed it loses, each step (less than nothing: it gains it)
public int harm;                    // to what has a life; `fades`: in proportion to the speed it has left
public int hole, digs;              // the radius of what it breaks off, and the toughest it can (see Material.tough)
public int splash;                  // the harm to what is within that radius but was not struck
public float blow, shoves;          // how hard it strikes what is brittle, in m/s (see Material.snaps), and pushes an object
public int bounces; public float keeps;      // times it comes back off what it strikes, and the share of its speed it keeps
public int count = 1;               // how many leave at once
public int triggers, timer;         // the slots it carries with it, and lets go where it strikes; or, with a timer, after so many steps
public float cuts;                  // a laser: it is there at once, and wipes out a clean strip this far to each side of it. What lives it goes through, and hurts; only what is too tough stops it
public int eats;                    // it goes through everything, and leaves nothing within this radius
public bool gnaws;                  // it breaks off its piece at every bounce, not only at the last
public int blast;                   // it goes off as a barrel does, with this radius: see Blast
public bool waits;                  // it lies where it stops until its time comes
public Mat frees;                   // the energy it lets go where it goes off...
public Mat spills; public int amount;    // ...and the matter
public bool pierces; public float homes, steady = 1, sees, turns; public Mat trails;      // as in Boost; `turns`: only so many radians a step, at the speed it has
public Twist twist;                 // what only a module gives it
public bool last;                   // what it carries goes when it ends, however it ends
public bool ghost;                  // it is not seen and goes through everything: only to carry
public float leaps;                 // it goes straight to some of what lives within so far, or stays where it is
public int field, every;            // it stays there and reaches so far, and does its own every so many steps: frees its energy, sucks or rains
public Kind sucks;                  // it takes all of that kind of matter in, and lets it go when it ends
public bool heaps;                  // what it spills only fills what is empty
public Act act; public int reach, tough = 10; public float much = 1; public Mat fills;      // what it does to the ground where it goes off, how far, to how tough, with what chance for each cell, and what it fills with: see Acts
public int band;                    // and also all along its way, so far to each side
public Projectile bits; public int parts; public float open;      // it comes apart into so many of those, opened so many degrees to each side
public float back;                  // it comes back: what it gains towards where it left from, each step
public int hums;                    // it throws sparks as it goes, to so far
public int feels;                   // lying, it goes off when something that lives comes so near
public bool sprays;                 // a ray that goes on for as long as the trigger is down
public enum Ray { Clean, Heat, Liquid, Frost, Arc, Dust } public Ray ray; public int thick = 1;      // of what is there at once: of what it looks made, and how wide
// how hard it pushes back who fires it, in cells a step
```

En total 205: 95 propios y 110 que son uno de esos con gatillo o temporizador.

## PROYECTILES (62)

- **Perno de energía** `Bolt` Dispara un perno de energía. slowest 750, fastest 850, life 40, more 7, falls 200, drag 0.0283, harm 3, hole 2, digs 8, blow 7.2, shoves 9, energy 5, delay 3, spread -1. [Flies, Steers, Stops, Strikes, Spent, Opens]
- **Perno con gatillo** `Trigger` Dispara un perno que dispara otra ranura al chocar. slowest 750, fastest 850, life 40, more 7, falls 200, drag 0.0283, harm 3, hole 2, digs 8, blow 7.2, shoves 9, triggers 1, energy 10, delay 3. [Flies, Steers, Stops, Strikes, Spent, Opens]
- **Perno con temporizador** `Timed` Dispara un perno que dispara otra ranura después de un momento. slowest 750, fastest 850, life 40, more 7, falls 200, drag 0.0283, harm 3, hole 2, digs 8, blow 7.2, shoves 9, triggers 1, timer 10, energy 10, delay 3. [Flies, Steers, Stops, Strikes, Spent, Opens]
- **Rebote** `Ball` Dispara una esfera que rebota. slowest 650, fastest 750, life 750, more 7, falls 250, drag 0.01, harm 3, fades, shoves 4, bounces 10, keeps 0.9, look Ball, size 3, energy 5, delay -2, spread -1. [Flies, Steers, Stops, Strikes, Spent, Opens] +gatillo+temporizador
- **Esfera de energía** `Sphere` Dispara una esfera de energía en arco. slowest 400, fastest 500, life 750, more 7, falls 250, drag 0.01, harm 10, fades, hole 2, digs 8, blow 7.2, shoves 14, bounces 5, keeps 0.5, look Ball, size 2, energy 20, delay 10. [Flies, Steers, Stops, Strikes, Spent, Opens] +gatillo+temporizador
- **Orbe de energía** `Orb` Dispara un orbe lento que explota. slowest 180, fastest 240, life 50, more 7, drag 0.0167, harm 12, hole 21, digs 11, splash 5, blow 9, shoves 40, look Ball, size 8, energy 30, delay 6, spread 3.6. [Flies, Steers, Stops, Strikes, Spent, Opens] +gatillo+temporizador
- **Perno pesado** `Heavy` Dispara un perno potente. slowest 600, fastest 750, life 30, more 7, falls 200, drag 0.005, harm 13, hole 6, digs 11, splash 3, blow 9, shoves 30, look Lance, size 3, energy 30, delay 7, spread 5. [Flies, Steers, Stops, Strikes, Spent, Opens] +gatillo+temporizador
- **Disco sierra** `Saw` Dispara un disco cortante. slowest 350, fastest 450, life 750, more 7, falls 250, drag 0.01, harm 20, fades, shoves 15, bounces 2, keeps 0.5, look Saw, size 4, energy 20, delay 10, spread 2. [Flies, Steers, Stops, Strikes, Spent, Opens] +gatillo+temporizador
- **Perdigones** `Pellets` Dispara 3 perdigones. slowest 500, fastest 600, life 120, more 7, falls 100, drag 0.0167, harm 5, hole 3, digs 8, blow 7.2, shoves 12, count 3, look Lance, energy 25, delay 8, spread 14. [Flies, Steers, Stops, Strikes, Spent, Opens] +gatillo+temporizador
- **Excavador** `Digger` Cava el terreno. life 2, hole 8, digs 10, splash 8, blow 9, shoves 6, delay 1, recharge -10. [Strikes, Spent, Opens] +gatillo
- **Excavador ancho** `Blaster` Cava el terreno en un área mayor. life 2, hole 12, digs 10, splash 3, blow 9, shoves 10, delay 1, recharge -10. [Strikes, Spent, Opens] +gatillo
- **Taladro luminoso** `Drill` Dispara un láser corto que corta el terreno. slowest 1400, fastest 1400, life 2, harm 10, digs 14, cuts 1.6, look Beam, energy 10, delay -35, recharge -10. [Flies, Stops, Strikes, Opens] +gatillo
- **Bola de fuego** `Fire` Dispara una bola que estalla en llamas. slowest 250, fastest 280, life 500, more 7, falls 300, harm 32, hole 10, digs 11, splash 20, blow 9, shoves 25, bounces 4, keeps 0.5, frees Fire, trails Fire, look Ball, size 3, energy 50, delay 30. [Flies, Steers, Stops, Strikes, Spent, Opens] +gatillo+temporizador
- **Misil** `Rocket` Dispara un misil que busca enemigos. slowest 80, fastest 80, life 100, more 7, drag -0.0333, harm 137, hole 17, digs 10, splash 60, blow 12, shoves 60, frees Fire, sees 200, turns 0.03, trails Smoke, look Solid, size 2, energy 70, delay 60. [Flies, Steers, Stops, Strikes, Spent, Opens] +gatillo+temporizador
- **Dinamita** `Dynamite` Lanza un cartucho que explota. slowest 230, fastest 250, life 50, falls 350, shoves 5, bounces 99, keeps 0.4, blast 39, waits, look Solid, size 2, energy 50, delay 50, spread 6. [Flies, Steers, Stops, Opens] +gatillo+temporizador
- **Bomba** `Bomb` Lanza una bomba que explota en un área grande. slowest 150, fastest 160, life 180, falls 350, shoves 10, bounces 99, keeps 0.35, blast 84, waits, look Solid, size 4, energy 25, delay 100. [Flies, Steers, Stops, Opens] +gatillo+temporizador
- **Bola de ácido** `Acid` Dispara una bola de ácido. slowest 90, fastest 108, life 330, falls 10, harm 6, hole 4, digs 8, splash 3, shoves 10, spills Acid, amount 90, look Blob, size 4, energy 20, delay 10. [Flies, Steers, Stops, Strikes, Spent, Opens] +gatillo+temporizador
- **Bola de hielo** `Ice` Dispara una bola que congela. slowest 160, fastest 170, life 80, falls 100, harm 12, hole 11, digs -1, splash 25, blow 9, shoves 15, frees Frost, look Shard, size 5, energy 90, delay 80, spread 8. [Flies, Steers, Stops, Strikes, Spent, Opens] +gatillo+temporizador
- **Rayo** `Lightning` Dispara un relámpago. slowest 5400, fastest 5400, life 3, harm 25, hole 5, digs 8, splash 25, blow 12, shoves 20, frees Spark, look Bolt, energy 70, delay 50. [Flies, Stops, Strikes, Spent, Opens] +gatillo
- **Agujero negro** `Void` Dispara un orbe lento que absorbe todo. slowest 40, fastest 40, life 120, more 7, drag -0.0033, eats 12, look Hole, size 12, energy 180, delay 80. [Flies, Steers] +temporizador
- **Rayo de calor** `HeatRay` Un rayo que derrite el terreno. slowest 1400, fastest 1400, life 10, harm 1, digs -1, cuts 0.5, act Melts, reach 5, tough 13, much 0.3, sprays, ray Heat, look Beam, energy 1, delay -15, recharge -30. [Flies, Stops, Strikes, Opens]
- **Rayo de lava** `LavaRay` Un rayo de lava. slowest 1400, fastest 1400, life 8, harm 1, digs -1, cuts 0.5, spills Lava, amount 6, sprays, ray Liquid, thick 3, look Beam, energy 1, delay -15, recharge -30. [Flies, Stops, Strikes, Opens]
- **Rayo congelante** `ColdRay` Un rayo que congela. slowest 1400, fastest 1400, life 10, harm 1, digs -1, cuts 0.5, act Freezes, reach 7, band 3, sprays, ray Frost, thick 2, look Beam, energy 1, delay -15, recharge -30. [Flies, Stops, Strikes, Opens]
- **Rayo de ácido** `AcidRay` Un rayo de ácido. slowest 1400, fastest 1400, life 10, harm 1, digs -1, cuts 0.5, spills Acid, amount 5, sprays, ray Liquid, thick 2, look Beam, energy 1, delay -15, recharge -30. [Flies, Stops, Strikes, Opens]
- **Arco voltaico** `ArcRay` Un rayo de electricidad. slowest 1400, fastest 1400, life 6, harm 2, digs -1, cuts 0.5, frees Spark, sprays, ray Arc, look Beam, energy 1, delay -15, recharge -30. [Flies, Stops, Strikes, Opens]
- **Rayo petrificador** `StoneRay` Un rayo que convierte líquidos y polvos en roca. slowest 1400, fastest 1400, life 10, digs -1, cuts 0.5, act Petrifies, reach 6, band 3, sprays, ray Dust, thick 3, look Beam, energy 1, delay -15, recharge -30. [Flies, Stops, Strikes, Opens]
- **Rayo cristalizador** `CrystalRay` Un rayo que convierte el terreno en cristal. slowest 1400, fastest 1400, life 10, digs -1, cuts 0.5, act Crystals, reach 4, tough 13, much 0.4, sprays, ray Frost, look Beam, energy 1, delay -15, recharge -30. [Flies, Stops, Strikes, Opens]
- **Rayo constructor** `EarthRay` Un rayo que crea tierra. slowest 1400, fastest 1400, life 7, digs -1, cuts 0.5, act Fills, reach 4, fills Dirt, sprays, ray Liquid, thick 2, look Beam, energy 1, delay -15, recharge -30. [Flies, Stops, Strikes, Opens]
- **Desintegrador** `Disintegrator` Dispara un láser que borra el terreno. slowest 1400, fastest 1400, life 8, harm 60, digs 16, cuts 5, thick 6, look Beam, energy 120, delay 70, recharge 40. [Flies, Stops, Strikes, Opens] +gatillo
- **Topo mecánico** `Mole` Dispara una máquina que abre un túnel. slowest 100, fastest 110, life 120, more 7, eats 6, look Bore, size 7, energy 60, delay 25. [Flies, Steers] +temporizador
- **Martillo sísmico** `Hammer` Un golpe que rompe el terreno a corta distancia. life 2, hole 18, digs 12, splash 18, blow 25, shoves 160, look None, energy 25, delay 15. [Strikes, Spent, Opens] +gatillo
- **Carga sísmica** `QuakeCharge` Lanza una carga que derrumba los techos. slowest 210, fastest 220, life 120, falls 350, splash 5, shoves 4, bounces 99, keeps 0.38, waits, act Quakes, reach 95, tough 13, look Canister, size 5, energy 60, delay 30. [Flies, Steers, Stops, Strikes, Spent, Opens] +gatillo+temporizador
- **Semilla de derrumbe** `Landslide` Dispara una semilla que derrumba el techo. slowest 260, fastest 280, life 300, falls 250, harm 8, hole 6, digs 10, shoves 10, act Quakes, reach 48, tough 13, look Star, size 5, energy 45, delay 25. [Flies, Steers, Stops, Strikes, Spent, Opens] +gatillo+temporizador
- **Bola de demolición** `WreckingBall` Dispara una bola pesada que rompe el terreno. slowest 300, fastest 320, life 260, falls 420, harm 45, hole 8, digs 12, blow 25, shoves 160, bounces 4, keeps 0.62, gnaws, look Solid, size 8, energy 70, delay 45. [Flies, Steers, Stops, Strikes, Spent, Opens] +gatillo+temporizador
- **Media luna** `Crescent` Dispara un filo que atraviesa criaturas. slowest 480, fastest 500, life 45, more 4, harm 16, hole 9, digs 10, blow 9, shoves 20, pierces, look Crescent, size 9, energy 35, delay 14. [Flies, Steers, Stops, Strikes, Spent, Opens] +gatillo+temporizador
- **Semilla de roca** `StoneSeed` Dispara una semilla que crea roca. slowest 280, fastest 300, life 120, falls 180, harm 5, shoves 10, spills Rock, act Fills, reach 13, fills Rock, look Blob, size 4, energy 30, delay 18. [Flies, Steers, Stops, Strikes, Spent, Opens]
- **Bola de tierra** `EarthBall` Dispara una bola que crea tierra. slowest 220, fastest 240, life 150, falls 220, shoves 8, spills Dirt, act Fills, reach 20, fills Dirt, look Blob, size 6, energy 25, delay 18. [Flies, Steers, Stops, Strikes, Spent, Opens]
- **Puente de piedra** `StoneBridge` Dispara un proyectil que deja un puente de roca. slowest 240, fastest 240, life 60, act Fills, reach 2, fills Rock, band 2, look Lance, size 5, energy 45, delay 30. [Flies, Steers, Stops, Strikes, Spent, Opens]
- **Puente de hielo** `IceBridge` Dispara un proyectil que deja un puente de hielo. slowest 300, fastest 300, life 80, act Fills, reach 2, fills Ice, band 2, look Shard, size 4, energy 30, delay 25. [Flies, Steers, Stops, Strikes, Spent, Opens]
- **Lluvia de picos** `PickRain` Dispara 6 picos que cavan. slowest 420, fastest 520, life 60, more 8, falls 260, harm 5, hole 5, digs 10, blow 9, shoves 8, count 6, look Shard, size 3, energy 40, delay 16, spread 30. [Flies, Steers, Stops, Strikes, Spent, Opens] +gatillo+temporizador
- **Disolvente** `Solvent` Dispara una bola que convierte el terreno en ácido. slowest 200, fastest 220, life 260, falls 160, harm 6, shoves 6, spills Molecular, act Corrodes, reach 15, look Blob, size 5, energy 60, delay 35. [Flies, Steers, Stops, Strikes, Spent, Opens] +gatillo+temporizador
- **Granada incendiaria** `FireGrenade` Lanza una granada de fuego. slowest 210, fastest 220, life 90, falls 350, hole 22, digs 11, splash 20, shoves 4, bounces 99, keeps 0.38, waits, frees Fire, spills Oil, amount 90, look Canister, size 4, energy 45, delay 30. [Flies, Steers, Stops, Strikes, Spent, Opens] +gatillo+temporizador
- **Granada criogénica** `CryoGrenade` Lanza una granada que congela. slowest 210, fastest 220, life 90, falls 350, hole 17, digs -1, splash 15, shoves 4, bounces 99, keeps 0.38, waits, frees Frost, spills Freezing, amount 40, act Freezes, reach 34, look Canister, size 4, energy 45, delay 30. [Flies, Steers, Stops, Strikes, Spent, Opens] +gatillo+temporizador
- **Granada tóxica** `ToxicGrenade` Lanza una granada de vapor ácido. slowest 210, fastest 220, life 90, falls 350, splash 4, shoves 4, bounces 99, keeps 0.38, waits, spills AcidVapour, amount 280, look Canister, size 4, energy 40, delay 30. [Flies, Steers, Stops, Strikes, Spent, Opens] +gatillo+temporizador
- **Granada asfixiante** `GasGrenade` Lanza una granada de gas pesado. slowest 210, fastest 220, life 90, falls 350, splash 2, shoves 4, bounces 99, keeps 0.38, waits, spills Heavy, amount 340, look Canister, size 4, energy 30, delay 30. [Flies, Steers, Stops, Strikes, Spent, Opens] +gatillo+temporizador
- **Granada eléctrica** `SparkGrenade` Lanza una granada de electricidad. slowest 210, fastest 220, life 90, falls 350, hole 34, digs -1, splash 30, shoves 4, bounces 99, keeps 0.38, waits, frees Spark, look Canister, size 4, energy 45, delay 30. [Flies, Steers, Stops, Strikes, Spent, Opens] +gatillo+temporizador
- **Granada de termita** `ThermiteGrenade` Lanza una granada de termita. slowest 210, fastest 220, life 90, falls 350, hole 7, digs -1, splash 10, shoves 4, bounces 99, keeps 0.38, waits, frees Fire, spills Thermite, amount 130, look Canister, size 4, energy 60, delay 30. [Flies, Steers, Stops, Strikes, Spent, Opens] +gatillo+temporizador
- **Granada radiactiva** `RadGrenade` Lanza una granada de radiación. slowest 210, fastest 220, life 90, falls 350, hole 25, digs -1, splash 10, shoves 4, bounces 99, keeps 0.38, waits, frees Radiation, look Canister, size 4, energy 50, delay 30. [Flies, Steers, Stops, Strikes, Spent, Opens] +gatillo+temporizador
- **Granada magnética** `MagnetGrenade` Lanza una granada que atrae metales. slowest 210, fastest 220, life 90, falls 350, hole 28, digs -1, splash 5, shoves 4, bounces 99, keeps 0.38, waits, frees Magnet, look Canister, size 4, energy 35, delay 30. [Flies, Steers, Stops, Strikes, Spent, Opens] +gatillo+temporizador
- **Petardo** `Bomblet` Lanza un explosivo chico. slowest 210, fastest 260, life 45, more 10, falls 350, shoves 3, bounces 99, keeps 0.45, blast 18, waits, look Solid, energy 12, delay 8. [Flies, Steers, Stops, Opens] +gatillo+temporizador
- **Granada de racimo** `Cluster` Lanza una granada que se divide en explosivos. slowest 210, fastest 220, life 90, falls 350, shoves 4, bounces 99, keeps 0.38, blast 22, waits, bits {slowest 210, fastest 260, life 45, more 10, falls 350, shoves 3, bounces 99, keeps 0.45, blast 18, waits, look Solid, energy 12, delay 8}, parts 7, open 180, look Canister, size 6, energy 90, delay 30. [Flies, Steers, Stops, Opens] +gatillo+temporizador
- **Mina de proximidad** `Mine` Lanza una mina que detecta criaturas. slowest 150, fastest 160, life 3600, falls 350, bounces 99, keeps 0.2, blast 48, waits, feels 34, look Ring, size 4, energy 45, delay 35. [Flies, Steers, Stops, Opens] +gatillo+temporizador
- **Lanza de luz** `LightLance` Dispara una lanza veloz que atraviesa criaturas. slowest 1100, fastest 1150, life 40, harm 22, hole 2, digs 8, blow 9, shoves 20, pierces, look Lance, size 7, energy 40, delay 16. [Flies, Steers, Stops, Strikes, Spent, Opens] +gatillo+temporizador
- **Agujas** `Needles` Dispara 2 agujas. slowest 850, fastest 950, life 32, more 4, harm 2, hole 1, digs 6, blow 5, shoves 3, count 2, look Lance, energy 3, delay -4, spread 4. [Flies, Steers, Stops, Strikes, Spent, Opens] +gatillo+temporizador
- **Estrella** `Starburst` Dispara una estrella que se divide en pernos. slowest 320, fastest 340, life 70, more 6, harm 12, hole 4, digs 8, blow 9, shoves 15, bits {slowest 750, fastest 850, life 40, more 7, falls 200, drag 0.0283, harm 3, hole 2, digs 8, blow 7.2, shoves 9, energy 5, delay 3, spread -1}, parts 8, open 180, look Star, size 7, energy 50, delay 22. [Flies, Steers, Stops, Strikes, Spent, Opens] +gatillo+temporizador
- **Enjambre** `Swarm` Dispara 5 luces que buscan enemigos. slowest 160, fastest 220, life 150, more 20, harm 7, hole 2, digs 8, blow 7.2, shoves 6, count 5, sees 190, turns 0.09, look Orbit, size 2, energy 55, delay 24, spread 40. [Flies, Steers, Stops, Strikes, Spent, Opens] +gatillo+temporizador
- **Aro que vuelve** `Hoop` Dispara un aro que vuelve. slowest 520, fastest 520, life 95, harm 14, shoves 15, bounces 6, keeps 0.9, pierces, back 0.19, look Ring, size 6, energy 25, delay 14. [Flies, Steers, Stops, Strikes, Spent, Opens] +temporizador
- **Esfera de tormenta** `StormSphere` Dispara una esfera lenta que lanza rayos. slowest 110, fastest 110, life 170, more 8, harm 20, hole 8, digs 11, splash 10, blow 12, shoves 20, frees Spark, hums 46, look Orbit, size 7, energy 95, delay 45. [Flies, Steers, Stops, Strikes, Spent, Opens] +gatillo+temporizador
- **Cometa** `Comet` Dispara un cometa que explota. slowest 330, fastest 350, life 260, falls 190, harm 30, shoves 20, blast 42, trails Fire, look Comet, size 5, energy 85, delay 50. [Flies, Steers, Stops, Opens] +gatillo+temporizador
- **Esquirlas de hielo** `IceDarts` Dispara 3 esquirlas que congelan. slowest 560, fastest 620, life 70, more 6, falls 80, harm 6, hole 1, digs 6, blow 7.2, shoves 8, count 3, frees Frost, act Freezes, reach 8, look Shard, size 2, energy 30, delay 12, spread 12. [Flies, Steers, Stops, Strikes, Spent, Opens] +gatillo+temporizador
- **Disco de plasma** `PlasmaDisc` Dispara un disco de plasma que rebota. slowest 420, fastest 440, life 220, more 8, harm 18, hole 5, digs 10, blow 9, shoves 10, bounces 8, keeps 1, gnaws, frees Plasma, look Ring, size 4, energy 65, delay 28. [Flies, Steers, Stops, Strikes, Spent, Opens] +gatillo+temporizador
- **Sierra gigante** `GreatSaw` Dispara una sierra que corta el terreno. slowest 330, fastest 350, life 300, falls 220, harm 40, hole 7, digs 10, blow 12, shoves 30, bounces 5, keeps 0.75, gnaws, look Saw, size 10, energy 60, delay 35. [Flies, Steers, Stops, Strikes, Spent, Opens] +gatillo+temporizador

## ESTÁTICOS (11)

- **Explosión** `Explosion` Una explosión a corta distancia. life 1, blast 34, look None, energy 80, delay 3. [Opens] +gatillo
- **Llamarada** `Blaze` Una explosión de fuego a corta distancia. life 1, hole 22, digs 11, splash 8, blow 9, shoves 20, frees Fire, look None, energy 10, delay 3. [Strikes, Spent, Opens] +gatillo
- **Campo congelante** `FreezeField` Un campo de frío. life 600, frees Frost, field 40, every 3, look Field, energy 50, delay 15. [None] +temporizador
- **Campo eléctrico** `SparkField` Un campo de electricidad. life 600, digs 8, splash 6, frees Spark, field 28, every 10, look Field, energy 60, delay 15. [None] +temporizador
- **Aspiradora de polvos** `DustVacuum` Un campo que atrae polvos. life 300, field 64, every 1, sucks Powder, look Field, energy 40, delay 10. [None] +temporizador
- **Aspiradora de líquidos** `LiquidVacuum` Un campo que atrae líquidos. life 300, field 64, every 1, sucks Liquid, look Field, energy 40, delay 10. [None] +temporizador
- **Nube de lluvia** `Cloud` Crea una lluvia de agua. life 600, field 33, every 3, rains Water, look Cloud, energy 30, delay 15. [None] +temporizador
- **Campo de calor** `HeatField` Un campo que derrite el terreno. life 480, field 38, every 2, act Melts, reach 5, tough 13, much 0.3, look Field, energy 90, delay 25. [None] +temporizador
- **Nube de ácido** `AcidCloud` Crea una lluvia de ácido. life 600, field 33, every 3, rains Acid, look Cloud, energy 70, delay 15. [None] +temporizador
- **Nube de aceite** `OilCloud` Crea una lluvia de aceite. life 600, field 33, every 3, rains Oil, look Cloud, energy 30, delay 15. [None] +temporizador
- **Nube volcánica** `LavaCloud` Crea una lluvia de lava. life 600, field 33, every 3, rains Lava, look Cloud, energy 120, delay 15. [None] +temporizador

## MATERIA (17)

- **Chorro de agua** `WaterJet` Un chorro de agua. slowest 123, fastest 135, life 360, more 7, falls 400, spills Water, amount 6, look Drop, delay -15, recharge -30. [Flies, Steers, Stops, Strikes, Spent, Opens]
- **Chorro de aceite** `OilJet` Un chorro de aceite. slowest 123, fastest 135, life 360, more 7, falls 400, spills Oil, amount 6, look Drop, delay -15, recharge -30. [Flies, Steers, Stops, Strikes, Spent, Opens]
- **Chorro de ácido** `AcidJet` Un chorro de ácido. slowest 123, fastest 135, life 360, more 7, falls 400, spills Acid, amount 6, look Drop, delay -15, recharge -30. [Flies, Steers, Stops, Strikes, Spent, Opens]
- **Chorro de cemento** `CementJet` Un chorro de cemento. slowest 123, fastest 135, life 360, more 7, falls 400, spills Cement, amount 6, look Drop, delay -15, recharge -30. [Flies, Steers, Stops, Strikes, Spent, Opens]
- **Chorro de lava** `LavaJet` Un chorro de lava. slowest 123, fastest 135, life 360, more 7, falls 400, spills Lava, amount 6, look Drop, delay -15, recharge -30. [Flies, Steers, Stops, Strikes, Spent, Opens]
- **Chorro de pólvora** `PowderJet` Un chorro de pólvora. slowest 123, fastest 135, life 360, more 7, falls 400, spills Gunpowder, amount 6, look Drop, delay -15, recharge -30. [Flies, Steers, Stops, Strikes, Spent, Opens]
- **Montón de arena** `SandHeap` Crea un montón de arena. life 1, spills Sand, amount 500, heaps, look None, energy 5. [None]
- **Globo de lava** `LavaGlobe` Lanza un globo de lava. slowest 190, fastest 210, life 300, falls 170, harm 4, shoves 12, spills Lava, amount 170, look Blob, size 7, energy 55, delay 20. [Flies, Steers, Stops, Strikes, Spent, Opens] +gatillo+temporizador
- **Globo de aceite** `OilGlobe` Lanza un globo de aceite. slowest 190, fastest 210, life 300, falls 170, harm 4, shoves 12, spills Oil, amount 260, look Blob, size 7, energy 15, delay 20. [Flies, Steers, Stops, Strikes, Spent, Opens] +gatillo+temporizador
- **Globo de agua** `WaterGlobe` Lanza un globo de agua. slowest 190, fastest 210, life 300, falls 170, harm 4, shoves 12, spills Water, amount 320, look Blob, size 7, energy 10, delay 20. [Flies, Steers, Stops, Strikes, Spent, Opens] +gatillo+temporizador
- **Globo de mercurio** `MercuryGlobe` Lanza un globo de mercurio. slowest 190, fastest 210, life 300, falls 170, harm 4, shoves 12, spills Mercury, amount 170, look Blob, size 7, energy 40, delay 20. [Flies, Steers, Stops, Strikes, Spent, Opens] +gatillo+temporizador
- **Globo de ácido molecular** `MolecularGlobe` Lanza un globo de ácido molecular. slowest 190, fastest 210, life 300, falls 170, harm 4, shoves 12, spills Molecular, amount 90, look Blob, size 7, energy 70, delay 20. [Flies, Steers, Stops, Strikes, Spent, Opens] +gatillo+temporizador
- **Globo criogénico** `CryoGlobe` Lanza un globo de líquido criogénico. slowest 190, fastest 210, life 300, falls 170, harm 4, shoves 12, spills Freezing, amount 170, look Blob, size 7, energy 40, delay 20. [Flies, Steers, Stops, Strikes, Spent, Opens] +gatillo+temporizador
- **Globo de cemento** `CementGlobe` Lanza un globo de cemento. slowest 190, fastest 210, life 300, falls 170, harm 4, shoves 12, spills Cement, amount 240, look Blob, size 7, energy 20, delay 20. [Flies, Steers, Stops, Strikes, Spent, Opens] +gatillo+temporizador
- **Chorro criogénico** `CryoJet` Un chorro de líquido criogénico. slowest 123, fastest 135, life 360, more 7, falls 400, spills Freezing, amount 6, look Drop, delay -15, recharge -30. [Flies, Steers, Stops, Strikes, Spent, Opens]
- **Chorro de ácido molecular** `MolecularJet` Un chorro de ácido molecular. slowest 123, fastest 135, life 360, more 7, falls 400, spills Molecular, amount 6, look Drop, delay -15, recharge -30. [Flies, Steers, Stops, Strikes, Spent, Opens]
- **Chorro de mercurio** `MercuryJet` Un chorro de mercurio. slowest 123, fastest 135, life 360, more 7, falls 400, spills Mercury, amount 6, look Drop, delay -15, recharge -30. [Flies, Steers, Stops, Strikes, Spent, Opens]

## UTILIDAD (5)

- **Disparo lejano** `FarCast` La siguiente ranura se dispara a distancia. slowest 1800, fastest 1800, life 4, triggers 1, last, ghost, look None, delay -5. [Flies]
- **Disparo en el objetivo** `LeapCast` La siguiente ranura se dispara desde un enemigo cercano. life 2, triggers 1, last, leaps 96, look None, energy 100, delay 20, spread 24. [None]
- **Muro de energía** `Wall` Crea una barrera de energía vertical. life 300, wall (8 32), look None, energy 40, delay 40. [None]
- **Plataforma de energía** `Platform` Crea una barrera de energía horizontal. life 300, wall (32 8), look None, energy 30, delay 40. [None]
- **Columna de energía** `Pillar` Crea una barrera de energía alta. life 600, wall (10 72), look None, energy 50, delay 40. [None]
