# Módulos

<!-- Lo escribe el juego: Corefall.exe --sheets fichas. Lo que está escrito a mano se cambia en notas.md -->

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


## Qué es cada campo (de `game/Sim/Weapons.cs`)

```
public float waves, spins, strays, leash;       // how much it turns as it goes: from side to side, all the time one way (radians a cell), at random, and after what he aims at
public bool straight;                           // nothing turns it, brings it down or slows it
public int far, swift, needy;                   // its harm goes with how far it has gone, how fast it goes and how little life he has left; less than nothing, the other way round
public int phases; public bool skims, sticks;   // the cells of ground it goes through; it strikes liquids too; it stays on what it strikes, and goes off later
public int holds, leads;                        // the steps it waits before it goes, and the cells it is ahead when it leaves
public float kicks; public bool hush, lures;    // how much more it pushes back who fires it; nobody hears it go; those about come to where it strikes
public int shine, implodes;                     // it gives more light, or none; all that is loose within so far comes to where it goes off
```

## Qué es cada campo (de `game/Sim/Weapons.cs`)

```
public float speed = 1;             // what it multiplies their speed by
public int harm, splash;            // what it adds to their harm, and to that round where they go off
public int bounces, life, wide;     // to the times they bounce, to how long they fly, and to the radius they break
public bool pierces;                // they go through what lives
public float homes, steady = 1, sees;    // they turn towards what lives and is no nearer to them than `sees`: see Shots
public Mat trails;                  // they leave this behind
public float falls, drags, lasts = 1, springs = 1; public int shoves, bores, parts;      // what it adds to what they gain downwards, to the speed they lose, to how hard they push, to how tough what they dig and to the pieces they come apart into; and what it multiplies their time and the speed they keep on bouncing by
public Mat frees; public Act act; public int reach;       // what they let go where they go off, and what they do to the ground there, how far
public bool blunt, fuses;           // they stop at the first that lives; all that go out together are one
```

## Qué es cada campo (de `game/Sim/Weapons.cs`)

```
public int draws = 1;               // how many slots it takes after it: more than one is a multiple shot
public float fan;                   // degrees to each side over which the shot opens, evenly; 180: all round
public int blood;                   // the life it takes from him
public Adds adds;                   // the next projectile gets a trigger, and lets go what comes after it
public int copies = 1;              // the next slot is fired so many times
public bool twice, again;           // all that has gone out in this shot goes out once more; it goes back to the first slot, with no recharge
// what a projectile must be like for this to do something to it. A module that does nothing to one does it no harm either
```

## MODIFICADORES (67): cambian a los proyectiles de su disparo

- **Acelerador** `Faster` Aumenta la velocidad del proyectil. speed 2.5, energy 3. [Flies]. Opuesto: Freno
- **Freno** `Slower` Reduce la velocidad del proyectil. speed 0.4, energy 3, delay -4. [Flies]. Opuesto: Acelerador
- **Teledirigido** `Homing` El proyectil acelera hacia los enemigos. homes 130, steady 0.86, sees 150, energy 70. [Steers]. Opuesto: Evasivo
- **Teledirigido corto** `Magnet` El proyectil gira hacia los enemigos cercanos. homes 480, steady 0.83, sees 60, energy 40. [Steers]. Opuesto: Evasivo
- **Perforante** `Pierce` El proyectil atraviesa a las criaturas. harm -15, pierces, energy 140. [Spent]. Opuesto: Contundente
- **Rebotador** `Bounce` El proyectil rebota. bounces 10. [Stops]. Opuesto: Pegajoso
- **Más daño** `Harder` Suma daño al siguiente disparo. harm 10, energy 5, delay 5. [Strikes]. Opuesto: Menos daño
- **Disparo pesado** `Heavy` Suma mucho daño al siguiente disparo y lo frena. speed 0.3, harm 44, energy 7, delay 10. [Flies, Strikes]. Opuesto: Disparo liviano
- **Recarga rápida** `Quick` Reduce el tiempo de recarga. energy 12, delay -10, recharge -20. Opuesto: Recarga lenta
- **Puntería** `Focus` Reduce la dispersión. energy 1, spread -60. Opuesto: Más dispersión
- **Más duración** `Longer` Aumenta la duración del proyectil. life 75, energy 40, delay 13. [Flies]. Opuesto: Menos duración
- **Carga explosiva** `Bursting` El proyectil explota. speed 0.75, splash 5, wide 21, energy 30, delay 40. [Flies, Opens]. Opuesto: Implosión
- **Batería extra** `Giver` Suma energía al arma. energy -30, delay 10. Opuesto: Consumo extra
- **Estela de fuego** `Burning` Deja un rastro de fuego. trails Fire, energy 5. [Flies]. Opuesto: Estela de escarcha
- **Estela de ácido** `Dripping` Deja un rastro de ácido. trails Acid, energy 15. [Flies]. Opuesto: Estela de cemento
- **Evasivo** `Away` El proyectil se aleja de los enemigos. homes -320, steady 0.86, sees 90, energy 10. [Steers]. Opuesto: Teledirigido, Teledirigido corto
- **Contundente** `Blunt` El proyectil golpea más y se frena en la primera criatura. harm 12, shoves 20, blunt, energy 20, delay 4. [Strikes]. Opuesto: Perforante
- **Pegajoso** `Sticky` El proyectil se pega a lo que toca y estalla después. twist {sticks}, energy 10. [Stops]. Opuesto: Rebotador
- **Menos daño** `Softer` Resta daño al siguiente disparo. harm -10, energy 1, delay -8, recharge -5. [Strikes]. Opuesto: Más daño
- **Disparo liviano** `Light` Resta daño al siguiente disparo y lo acelera. speed 2, harm -14, energy 3, delay -10. [Flies, Strikes]. Opuesto: Disparo pesado
- **Recarga lenta** `SlowCharge` Aumenta el tiempo de recarga y suma energía al arma. energy -25, recharge 25. Opuesto: Recarga rápida
- **Más dispersión** `Wider` Aumenta la dispersión. delay -8, spread 40. Opuesto: Puntería
- **Menos duración** `Shorter` Reduce la duración del proyectil. lasts 0.4, energy 5, delay -13. [Flies]. Opuesto: Más duración
- **Implosión** `Implode` El impacto atrae todo lo que hay alrededor. twist {implodes 48}, energy 30, delay 15. [Opens]. Opuesto: Carga explosiva
- **Consumo extra** `Drain` Gasta más energía y golpea más. harm 22, energy 60. [Strikes]. Opuesto: Batería extra
- **Estela de escarcha** `FrostTrail` Deja un rastro de frío. trails Frost, energy 8. [Flies]. Opuesto: Estela de fuego
- **Estela de cemento** `CementTrail` Deja un rastro de cemento. trails Cement, energy 15. [Flies]. Opuesto: Estela de ácido
- **Más gravedad** `Weighty` El proyectil cae más rápido. falls 576, energy 2, delay -3. [Steers]. Opuesto: Antigravedad
- **Antigravedad** `Rising` El proyectil cae hacia arriba. falls -576, energy 4. [Steers]. Opuesto: Más gravedad
- **Propulsión** `Thrust` El proyectil acelera en vuelo. drags -0.05, energy 12. [Steers]. Opuesto: Resistencia
- **Resistencia** `Fading` El proyectil pierde velocidad en vuelo. drags 0.05, energy 2, delay -5. [Steers]. Opuesto: Propulsión
- **Empuje** `Pusher` El impacto empuja con fuerza. shoves 70, energy 8. [Strikes]. Opuesto: Atracción
- **Atracción** `Puller` El impacto atrae hacia el disparo. shoves -70, energy 8. [Strikes]. Opuesto: Empuje
- **Ondulante** `Wavy` El proyectil avanza en ondas. twist {waves 0.4}, energy 2, delay -3. [Steers]. Opuesto: Línea recta
- **Línea recta** `Straight` El proyectil vuela derecho, sin caer ni frenarse. twist {straight}, energy 6. [Steers]. Opuesto: Ondulante
- **Giro antihorario** `SpinLeft` El proyectil gira en sentido antihorario. twist {spins 0.0143}, energy 3. [Steers]. Opuesto: Giro horario
- **Giro horario** `SpinRight` El proyectil gira en sentido horario. twist {spins -0.0143}, energy 3. [Steers]. Opuesto: Giro antihorario
- **Más retroceso** `Kick` El disparo empuja hacia atrás. twist {kicks 1}, energy 3. [Flies]. Opuesto: Sin retroceso
- **Sin retroceso** `NoKick` El disparo no empuja hacia atrás. twist {kicks -3}, energy 3. [Flies]. Opuesto: Más retroceso
- **Daño a distancia** `Distant` Más daño cuanto más lejos llega. twist {far 1}, energy 15. [Strikes]. Opuesto: Daño de cerca
- **Daño de cerca** `Near` Más daño cuanto más cerca golpea. twist {far -1}, energy 15. [Strikes]. Opuesto: Daño a distancia
- **Intangible** `Phasing` El proyectil atraviesa el terreno. twist {phases 90}, energy 45, delay 5. [Stops]. Opuesto: Tangible
- **Tangible** `Tangible` El proyectil choca también con los líquidos. twist {skims}, energy 3. [Stops]. Opuesto: Intangible
- **Impacto de fuego** `FireHit` El impacto suelta fuego. frees Fire, energy 15, delay 3. [Opens]. Opuesto: Impacto helado
- **Impacto helado** `FrostHit` El impacto congela. frees Frost, energy 15, delay 3. [Opens]. Opuesto: Impacto de fuego
- **Impacto fundente** `MeltHit` El impacto derrite el terreno. act Melts, reach 7, energy 60, delay 12. [Opens]. Opuesto: Impacto petrificante
- **Impacto petrificante** `StoneHit` El impacto convierte líquidos y polvos en piedra. act Petrifies, reach 12, energy 25, delay 8. [Opens]. Opuesto: Impacto fundente
- **Punta dura** `HardTip` El proyectil rompe materiales más duros. bores 4, energy 20, delay 3. [Strikes]. Opuesto: Punta blanda
- **Punta blanda** `SoftTip` El proyectil golpea más y no rompe el terreno. harm 5, bores -20, energy 2. [Strikes]. Opuesto: Punta dura
- **Estela de lava** `LavaTrail` Deja un rastro de lava. trails Lava, energy 35. [Flies]. Opuesto: Estela de agua
- **Estela de agua** `WaterTrail` Deja un rastro de agua. trails Water, energy 5. [Flies]. Opuesto: Estela de lava
- **Fragmentación** `Splinter` El impacto lanza esquirlas. parts 6, energy 25, delay 8. [Opens]. Opuesto: Fusión
- **Fusión** `Fuse` Une todos los proyectiles del disparo en uno. fuses, energy 15. Opuesto: Fragmentación
- **Lanzamiento retardado** `Delayed` El proyectil espera un momento antes de salir. twist {holds 45}, energy 3, delay -5. [Flies]. Opuesto: Lanzamiento adelantado
- **Lanzamiento adelantado** `Ahead` El proyectil aparece más adelante. twist {leads 70}, energy 10. [Flies]. Opuesto: Lanzamiento retardado
- **Último recurso** `Desperate` Más daño con poca vida. twist {needy 1}, energy 10. [Strikes]. Opuesto: Plena forma
- **Plena forma** `Healthy` Más daño con mucha vida. twist {needy -1}, energy 20. [Strikes]. Opuesto: Último recurso
- **Daño por velocidad** `Swift` Más daño cuanto más rápido va. twist {swift 1}, energy 15. [Strikes]. Opuesto: Daño por lentitud
- **Daño por lentitud** `Slowly` Más daño cuanto más lento va. twist {swift -1}, energy 15. [Strikes]. Opuesto: Daño por velocidad
- **Señuelo** `Lure` El impacto atrae a los enemigos. twist {lures}, energy 5. [Flies]. Opuesto: Silenciador
- **Silenciador** `Silent` Los enemigos no oyen el disparo. twist {hush}, energy 5. [Flies]. Opuesto: Señuelo
- **Luminoso** `Shiny` El proyectil ilumina mucho. twist {shine 1}, energy 2. [Steers]. Opuesto: Oscuro
- **Oscuro** `Dark` El proyectil no da luz. twist {shine -1}, delay -4. [Steers]. Opuesto: Luminoso
- **Guía manual** `Steered` El proyectil sigue la mira. twist {leash 0.14}, energy 25. [Steers]. Opuesto: Errático
- **Errático** `Stray` El proyectil cambia de rumbo al azar. twist {strays 0.35}, energy 1, delay -6. [Steers]. Opuesto: Guía manual
- **Rebote elástico** `Springy` El proyectil rebota y gana velocidad. bounces 4, springs 1.4, energy 10. [Stops]. Opuesto: Rebote amortiguado
- **Rebote amortiguado** `Damped` El proyectil rebota y pierde velocidad. bounces 4, springs 0.5, energy 1, delay -3. [Stops]. Opuesto: Rebote elástico

## MÚLTIPLES (7): varias ranuras juntas

- **Doble** `Two` Dispara 2 ranuras a la vez. draws 2
- **Triple** `Three` Dispara 3 ranuras a la vez. draws 3, energy 2
- **Cuádruple** `Four` Dispara 4 ranuras a la vez. draws 4, energy 5
- **Ráfaga de ocho** `Eight` Dispara 8 ranuras a la vez. draws 8, energy 30
- **Adelante y atrás** `Both` Dispara 2 ranuras: adelante y atrás. draws 2, fan 180, spread -5
- **Tridente** `Trident` Dispara 3 ranuras en tridente. draws 3, fan 20, energy 3, spread -5
- **Hexágono** `Hexagon` Dispara 6 ranuras en hexágono. draws 6, fan 180, energy 6, spread -15

## UTILIDAD (2): desde dónde o con qué se dispara

- **Magia de sangre** `BloodMagic` Suma energía a cambio de vida. blood 4, energy -100, delay -20, recharge -20
- **Reinicio** `Again` Vuelve a la primera ranura. draws 0, again, energy 20, recharge -25

## OTROS (5): cambian la ranura que sigue

- **Agregar gatillo** `AddTrigger` El siguiente proyectil dispara otra ranura al chocar. adds Trigger, energy 10
- **Agregar temporizador** `AddTimer` El siguiente proyectil dispara otra ranura después de un momento. adds Timer, energy 20
- **Duplicar** `Twice` Repite el disparo. twice, energy 250, delay 20, recharge 20
- **Dividir en dos** `Halves` Dispara 2 copias más débiles de la siguiente ranura. fan 5, copies 2, harm -5, wide -5, energy 35, delay 20. [Strikes, Opens]
- **Dividir en cuatro** `Quarters` Dispara 4 copias mucho más débiles de la siguiente ranura. fan 5, copies 4, harm -15, wide -20, energy 70, delay 50. [Strikes, Opens]

## PASIVOS (5): actúan sin disparar

- **Antorcha** `Torch` Ilumina el entorno y enciende lo que toca. 
- **Antorcha eléctrica** `SparkTorch` Ilumina el entorno y electrifica lo que toca. 
- **Escudo de energía** `Shield` Un escudo que absorbe explosiones. energy 10
- **Escudo frontal** `FrontShield` Un escudo que absorbe explosiones de frente. energy 10
- **Dron ayudante** `Ghost` Un dron que dispara a los enemigos. 
