# Jugador

<!-- Lo escribe el juego: Corefall.exe --sheets fichas. Lo que está escrito a mano se cambia en notas.md -->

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


## Números

`game/Sim/Player.cs`

- `Wide = 10, Tall = 34, Low = 20` Low: his height with his knees bent
- `Weight = 3` per cell: more than oil, less than water, so it floats low in water and sinks in oil
- `Load = 1200` what it weighs on an object it stands on, against a crate of 32 x 32 at 2560
- `Run = 180f / 60, Jump = 150f / 60` cells a step: 6 body widths a second, and a jump of about its own height
- `Stair = 12` the highest step walked up
- `Lift = 4` cells it rises in one step of time while walking up: a stair takes a moment
- `Stroke = 100f / 60` speed of a swimming stroke, up or down
- `Full = 100`
- `Tank = 180, Tap = 7, Pause = 44` steps it lasts, steps of holding until it lights, steps in the air until it fills
- `Late = 8, Early = 6, Patience = 20` steps in which he can still jump after the ground ends, in which a jump asked for before it is there is kept, and of pushing in vain until he climbs over
- `Lasts = 20 * 60, Back = 8 * 60, Quick = 2 * 60` steps it lasts, that it takes to come back, and in oxygen
- `Head = 8` the rows of it, at the top
- `Rest = 120` steps from his death until he is back where he began
- `Least = .2f, Cost = .06f` with less than this it stops nothing; and what each point of harm takes from it (Noita)
- `Thrown = 3.5f` cells a step

`game/Sim/Stains.cs`

- `Burns = 200, Oily = 600, Stun = 40, Ice = 120`

`game/Kick.cs`

- `Kicks = 26, Foot = 15`
- `Kick_ = 900, Fastest_ = 42` steps from one to the next, cells it reaches; its force, against a crate of wood of 26; and m/s

## Manchas (`Stain.All`)

- **Mojado** No te prendés fuego. La electricidad te hace más daño. De: agua, salmuera, agua consagrada. Desde 1 %, shakes 1, no se prende fuego
- **Ensangrentado** No te prendés fuego. A veces un disparo tuyo pega cinco veces más. De: sangre, sangre vieja. Desde 1 %, shakes 1, no se prende fuego
- **Aceitado** Resbalás, y ardés el triple de tiempo. De: aceite, sebo, aceite votivo. Desde 20 %, shakes 1
- **Intoxicado** Perdés vida de a poco, nunca la última. De: ácido, mercurio, ácido molecular. Desde 15 %, shakes 1, no se prende fuego
- **Helado** Vas más lento. Si además estás mojado, te congelás. De: líquido congelante. Desde 1 %, shakes 3, dries 0.0009
- **Embarrado** Vas más lento. No te prendés fuego. De: cemento. Desde 1 %, shakes 1, no se prende fuego
- **Mareado** Izquierda y derecha están al revés. De: gas fungi, polen fungi, bilis. Desde 12 %, shakes 2, dries 0.0022
- **Marcado** Los del abismo te ven desde más lejos. De: icor negro. Desde 10 %, shakes 0.4
- **Velado** Te ven desde la mitad de distancia. De: baba de velo. Desde 25 %, shakes 0.8
- **Uno de ellos** Los del nido no te atacan, si no los atacás. De: feromona. Desde 15 %, shakes 1, dries 0.0004
- **Envenenado** Perdés vida hasta que se te vaya. De: veneno. Desde 5 %, shakes 0.3

## Mejoras (`Perk.All`, 35)

- **Traje ignífugo** `ignifugo` El fuego no te daña
- **Traje sellado** `sellado` Ni el ácido ni su vapor te dañan
- **Placa antiexplosiva** `antiexplosiva` Las explosiones no te dañan
- **Suela aislante** `aislante` La electricidad no te daña
- **Bobina viva** `bobina` La electricidad no te daña, y electrizás el metal y los líquidos que tenés cerca
- **Blindaje de contacto** `blindaje` Los golpes de cerca no te dañan
- **Campo repulsor** `repulsor` Desvía los proyectiles enemigos a menos de 50 celdas. Los que llegan te dañan 26 % más. Hasta 3 veces
- **Aire espeso** `espeso` Los proyectiles van a la mitad de velocidad cerca tuyo
- **Ancla** `ancla` Ni las criaturas ni las explosiones te empujan
- **Órgano extra** `organo` 50 más de vida máxima. Hasta 3 veces
- **Piernas hidráulicas** `piernas` Corrés 40 % más rápido. Hasta 2 veces
- **Tobera ancha** `tobera` Subís 75 % más rápido con el jetpack y caés 40 % más rápido. Hasta 2 veces
- **Tanque doble** `tanque` El jetpack dura 2x y tarda 2x en llenarse. Hasta 3 veces
- **Combustible de almas** `almas` Cada muerte cercana devuelve jetpack
- **Branquias** `branquias` No te falta nunca el aire, y nadás 20 % más rápido
- **Sobrecarga** `sobrecarga` Tus armas esperan y recargan 20 % menos, y ganan 30 de energía por segundo. Hasta 2 veces
- **Pulso guiado** `guiado` Tus disparos se curvan hacia el enemigo
- **Rebote** `rebote` Tus disparos rebotan 3 veces más y duran 1 s más
- **Acelerador lineal** `acelerador` Tus disparos van 75 % más rápido
- **Cañón ajustado** `ajustado` 25 grados menos de dispersión y 12 más de daño. Tus armas esperan un poco más entre disparos. Hasta 3 veces
- **Eco** `eco` La mitad de las veces el disparo sale doble. Los proyectiles te dañan 25 % más. Hasta 2 veces
- **Cosecha** `cosecha` Cada muerte cercana recarga tus armas
- **Punto débil** `debil` Uno de cada diez disparos hace 5x de daño. Hasta 3 veces
- **A quemarropa** `quemarropa` Con un enemigo a menos de 56 celdas, 40 % más de tus disparos hacen 5x de daño. Hasta 2 veces
- **Al límite** `limite` Con 25 de vida o menos, tus disparos hacen 3x de daño. Hasta 3 veces
- **Núcleo de vidrio** `vidrio` Tus disparos hacen 5x de daño y rompen más. Tu vida máxima baja a la mitad
- **Corona ardiente** `corona` Lastimás lo que te toca, más cuanto menos vida te queda
- **Represalia** `represalia` Cuando te hieren, una onda daña 150 a todos los que tenés cerca
- **Cadáveres inestables** `cadaveres` Los enemigos estallan al morir. A vos las explosiones no te dañan
- **Codicia** `codicia` El oro vale 2x. Hasta 2 veces
- **Imán de oro** `iman` El oro en polvo viene a vos desde más lejos. Hasta 3 veces
- **Apuesta** `apuesta` Dos mejoras al azar. Hasta 99 veces
- **Aliento helado** `helado` Los líquidos cercanos se congelan, y el fuego no te daña
- **Disolvente** `disolvente` Los polvos cercanos se deshacen, menos el de oro
- **Conductor** `conductor` Tus disparos electrizan el metal y los líquidos donde pegan
