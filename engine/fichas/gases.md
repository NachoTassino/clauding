# Gases y energías

<!-- Lo escribe el juego: Corefall.exe --sheets fichas. Lo que está escrito a mano se cambia en notas.md -->

**Cómo funciona**
- **Gases:** no se mueven por peso, cada uno tiene su regla en `game/Sim/Heat.cs#void Drift(`: suben (también como burbujas por un líquido), salvo el oxígeno, que se reparte, y el gas pesado y el polen, que bajan. Todos se apagan con el tiempo (`life`): el vapor vuelve a ser agua, y el vapor ácido, ácido.
- Un gas espeso no se respira; el oxígeno llena el aire. Al jugador lo atraviesan.
- **Energías:** duran un momento y hacen lo suyo al tocar: fuego (`game/Sim/Heat.cs#void Flame(`), electricidad (`game/Sim/Energies.cs#void Spark(`), frío (`game/Sim/Energies.cs#void Frost(`), imán (`game/Sim/Energies.cs#void Attract()`), plasma (`game/Sim/Energies.cs#void Plasma(`), radiación (`game/Sim/Energies.cs#void Radiation(`).
- La barrera es energía parada: solo la cruzan los gases.
- **Contacto** abajo de cada uno: lo que apareció al dejar los dos juntos 10 segundos en una caja chica (las energías se renuevan cada segundo). Lo que necesita más tiempo o más cantidad no figura.

**Regla del usuario:** el fuego se ve como energía: brillante, borroso, sin grano ni colores oscuros.


## Qué es cada campo (de `game/Sim/Materials.cs`)

```
// the weight of one cell (Noita). Gravity pulls everything alike: what the weight changes is what sinks into what,
// how hard a landing shoves a liquid, and how far something dives into one
public readonly int flow;           // cells a liquid may run sideways in one step looking for somewhere lower
public readonly float viscosity;    // 0..1: how much a cell takes on the speed of its own kind around it, and drags
public readonly float cohesion;     // 0..1: how often a cell refuses to leave the rest of its liquid behind
public readonly uint color;         // 0xRRGGBB
public readonly int grain;          // how much the tone varies from cell to cell
public readonly int burns;          // 0: it does not burn; otherwise what there is of it to burn, about twice that many steps
public readonly float catching;     // how readily fire beside it takes hold
// what it does beyond moving. What a row leaves out is 0, or what is given in the constructor
public readonly int harm;           // health a second it takes from what touches it...
public readonly int alight;         // ...and when it burns
public readonly float eaten;        // how readily acid bites it
public readonly float stands;       // the share of an explosion's radius up to which the largest breaks it, if it is solid
public readonly Mat loosens;        // what it comes apart into, when it set by itself and nothing holds it, or in an explosion; Air: it does not
public readonly float snaps;        // the blow that breaks it, in m/s for something of middling weight; 0: no blow does
public readonly int tough;          // what a projectile must be able to dig to take a bite out of it (Noita's durability; there wood has a rock's)
public readonly int resists;        // what a charge loses in each cell of it; 0 when it does not conduct
public readonly byte lasts;         // steps it stays electrified
public readonly byte life, spread;  // what it begins with, for what fades or sets by itself: so much, and up to so much more
public readonly float hides;        // how much of what is inside it, or behind a gas, cannot be seen
public readonly uint shines;        // the light it gives, 0xRRGGBB
// heat: 0 is that of any flame, 1 of lava and molten metal, 2 of thermite, 3 of plasma
public readonly float warms;        // how well it carries heat: 1 is copper. See Warmth
public readonly Mat melts;          // what enough heat makes of it; Air: nothing does
public readonly int melting;        // how much heat that takes...
public readonly float ease;         // ...and how readily it goes, beside metal
public readonly Mat sets;           // of what is molten: what it sets into as it cools...
public readonly Mat quenched;       // ...and in water
public readonly bool magnetic;      // magnetism pulls it
public readonly bool mirror;        // a laser goes off it, and leaves it whole
// what is left of a cell of it that is dug, blown up or crushed: nothing, or the terrain would turn to sand. But gold leaves its dust, that is his, and ice its water
public readonly Mat fizzes;         // the gas that comes off when acid eats it
```

## Gases (8)

- **humo** `Smoke` life 50, spread 70, hides 0.7
- **vapor** `Steam` life 110, spread 100, hides 0.7
  - solo, con el tiempo: agua
  - contacto: lo derretido → su polvo; líquido congelante, frío → hielo; lava → piedra; sal → salmuera; sodio → fuego + humo; ácido molecular → gas inflamable; tierra suelta → tierra; sebo → grasa
- **gas inflamable** `Fumes` catching 1, life 200, spread 56, hides 0.7
  - contacto: lo derretido, electricidad → fuego + humo
- **oxígeno** `Oxygen` life 200, spread 56, hides 0.7
  - contacto: electricidad → fuego + plasma
- **gas pesado** `Heavy` life 200, spread 56, hides 0.7
- **vapor ácido** `AcidVapour` harm 15, life 110, spread 100, hides 0.7
  - solo, con el tiempo: ácido + gas inflamable
  - contacto: lo derretido, sodio → fuego + humo; mármol, nácar → gas pesado; tierra suelta → tierra; ceniza → agua + vapor + salmuera + sal
- **gas fungi** `FungusGas` life 200, spread 56, hides 0.7. Mancha: Mareado
- **polen fungi** `Pollen` life 200, spread 56, hides 0.8, shines #2a1e08. Mancha: Mareado

## Energías (6)

- **fuego** `Fire` harm 25, life 12, spread 24, shines #ffb450
  - solo, con el tiempo: humo
  - contacto: estaño, zinc, plomo, soldadura, polvo de estaño, polvo de zinc, polvo de plomo, polvo de soldadura, grasa → lo suyo derretido; hielo, nieve, sangre, agua consagrada → agua + vapor; ácido molecular, azufre → ácido + vapor ácido; agua → vapor; madera → ceniza; salmuera → agua + vapor + sal; termita → metal derretido; arcilla → piedra; hongo → ceniza + gas fungi; polvo de hongo → gas fungi
- **electricidad** `Spark` harm 40, life 12, spread 14, shines #5a9cc0
  - contacto: aceite, gas inflamable, pólvora, carbón, costra, músculo, piel, piedra incubadora, seda compacta, guano petrificado, sebo → fuego + humo; arena → vidrio; madera → fuego + humo + ceniza; ácido → fuego; termita → fuego + humo + metal derretido; oxígeno → fuego + plasma; cobre → magnetismo; azufre → fuego + humo + ácido + vapor ácido; hongo → fuego + humo + ceniza + gas fungi; polvo de hongo → fuego + humo + gas fungi; luz líquida → fuego + humo + plasma; oro vivo → oro vivo firme
- **magnetismo** `Magnet` life 20, spread 30, shines #54206a
- **frío** `Frost` life 120, spread 80
  - contacto: agua, vapor, sangre, agua consagrada → hielo; lava → piedra; sebo → grasa
- **plasma** `Plasma` harm 120, life 24, spread 24, shines #8f42b8
  - solo, con el tiempo: fuego + humo
  - contacto: piedra, arena, metal, arena de metal, vidrio, granito, mármol, obsidiana, oro, plata, cobre, diamante, grava, polvo de oro, polvo de plata, polvo de cobre, polvo de diamante, estaño, zinc, plomo, níquel, bronce, latón, oro rosa, plata esterlina, electro, cuproníquel, soldadura, acero, polvo de estaño, polvo de zinc, polvo de plomo, polvo de níquel, polvo de bronce, polvo de latón, polvo de oro rosa, polvo de plata esterlina, polvo de electro, polvo de cuproníquel, polvo de soldadura, polvo de acero, escoria, polvo de escoria, chapa, hormigón, chapa oxidada, azulejo, roca picada, suelo vidriado, basalto de ojos, piedra sin luz, piedra plegada, piedra cantora, vidrio de vacío, hierro de estrella, grasa, piedra de templo, piedra sagrada, piedra de obelisco, piedra de procesión, piedra suspendida → lo suyo derretido; hielo, nieve, sangre, agua consagrada → agua + vapor; ácido molecular, azufre → ácido + vapor ácido; agua → vapor; madera → ceniza; cristal de energía → electricidad; salmuera → agua + vapor + sal; termita → metal derretido; arcilla → piedra + lava; hongo → ceniza + gas fungi; polvo de hongo → gas fungi
- **radiación** `Radiation` harm 30, life 16, spread 14, shines #31661a
  - contacto: hielo, nieve → agua; uranio → fuego + humo
