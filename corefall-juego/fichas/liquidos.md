# Líquidos

<!-- Lo escribe el juego: Corefall.exe --sheets fichas. Lo que está escrito a mano se cambia en notas.md -->

**Cómo funciona**
- Un líquido es una fila de `game/Sim/Materials.cs#public static readonly Material[] All`; se mueve en `game/Sim/Cells.cs#void Move(`: cae, corre de costado (`flow`) y se hunde en lo más liviano (`density`).
- Vasos comunicantes: el nivel se iguala aunque el paso sea por abajo (`game/Sim/Levels.cs#void Survey()`, `game/Sim/Levels.cs#void Even()`). No se crea ni se pierde líquido.
- Reacciones por contacto: `game/Sim/Reactions.cs#bool Reacts(`. Lava: `game/Sim/Heat.cs#bool Lava(`. Metales derretidos que se juntan: `game/Sim/Alloys.cs`.
- Los de las cuatro clases (de `Ichor` a `Venom`) hacen además lo que dice `CLASES.md`: en la grilla, `game/Sim/Places.cs#bool Spills_(`; al que mancha, `game/Sim/Stains.cs`.
- Los disparos van al 70 % bajo un líquido y lo salpican: `game/Sim/Weapons.cs#public void Plough(`.
- **Contacto** abajo de cada uno no sale del código: es lo que apareció al dejar los dos juntos 10 segundos en una caja chica. Lo que necesita más tiempo o más cantidad no figura.
- Uno nuevo: la fila, su textura en `game/Paint/`, el nombre en `texts/en.txt`, un lugar en `game/Room.cs` y su prueba en `game/MineralTest.cs`.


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

## Líquidos (49)

- **agua** `Water` density 4, flow 8, viscosity 0.06, cohesion 0.15, eaten 0.06, resists 5, hides 0.52. Mancha: Mojado
  - contacto: lo derretido → vapor + su polvo; fuego, plasma → vapor; líquido congelante, frío → hielo; lava → piedra + vapor; sal → salmuera; sodio → fuego + humo + vapor; ácido molecular → gas inflamable; tierra suelta → tierra; sebo → grasa
- **aceite** `Oil` density 1, flow 3, viscosity 0.3, cohesion 0.35, burns 60, catching 0.6, hides 0.8. Mancha: Aceitado
  - contacto: lo derretido, electricidad → fuego + humo; tierra suelta → tierra
- **lava** `Lava` density 6, flow 7, viscosity 0.6, cohesion 0.05, harm 100, hides 0.88, shines #b8400f
  - solo, con el tiempo: fuego + humo
  - contacto: metal, arena de metal, vidrio, oro, plata, cobre, polvo de oro, polvo de plata, polvo de cobre, estaño, zinc, plomo, níquel, bronce, latón, oro rosa, plata esterlina, electro, cuproníquel, soldadura, polvo de estaño, polvo de zinc, polvo de plomo, polvo de níquel, polvo de bronce, polvo de latón, polvo de oro rosa, polvo de plata esterlina, polvo de electro, polvo de cuproníquel, polvo de soldadura, escoria, polvo de escoria, chapa, chapa oxidada, vidrio de vacío, grasa → lo suyo derretido; vapor, líquido congelante, frío, arcilla → piedra; hielo, sangre, agua consagrada → piedra + agua + vapor; hongo, polvo de hongo → gas fungi; agua → piedra + vapor; madera → ceniza; salmuera → piedra + agua + vapor + sal; termita → metal derretido; ácido molecular → ácido + vapor ácido; tierra suelta → tierra; nieve → piedra + agua + vapor + obsidiana; azufre → vapor ácido
- **ácido** `Acid` density 2.9, flow 6, viscosity 0.1, cohesion 0.1, harm 35, resists 3, lasts 18, hides 0.36. Mancha: Intoxicado
  - solo, con el tiempo: gas inflamable
  - contacto: lo derretido, sodio → fuego + humo; mármol, nácar → gas pesado; electricidad → fuego; tierra suelta → tierra; ceniza → agua + salmuera + sal
- **metal derretido** `Molten` density 5, flow 5, viscosity 0.5, cohesion 0.2, harm 100, resists 1, lasts 138, life 150, spread 100, hides 0.88, shines #693a18, warms 0.6, sets Metal, quenched Filings
  - solo, con el tiempo: metal
  - contacto: lo derretido (menos metal derretido, vidrio derretido, acero derretido, aleación), carbón, estaño, zinc, plomo, soldadura, polvo de zinc, polvo de plomo, polvo de soldadura → aleación + escoria; aceite, ácido, gas inflamable, pólvora, termita, vapor ácido, costra, músculo, piel, piedra incubadora, seda compacta, guano petrificado, sebo → fuego + humo; hielo, nieve, sangre, agua consagrada → agua + vapor + arena de metal; polvo de estaño, acero derretido → aleación; hongo, polvo de hongo → fuego + humo + gas fungi; agua → vapor + arena de metal; madera → fuego + humo + ceniza; vapor → arena de metal; salmuera → agua + vapor + arena de metal + sal; ácido molecular → fuego + humo + ácido + vapor ácido; arcilla → piedra; tierra suelta → tierra; azufre → fuego + humo + vapor ácido; grasa → fuego + humo + lo suyo derretido
- **vidrio derretido** `MoltenGlass` density 5, flow 3, viscosity 0.7, cohesion 0.2, harm 100, life 150, spread 100, hides 0.88, shines #552c14, warms 0.6, sets Glass, quenched Sand
  - solo, con el tiempo: vidrio
  - contacto: aceite, madera, ácido, gas inflamable, pólvora, carbón, vapor ácido, costra, músculo, piel, piedra incubadora, seda compacta, guano petrificado, sebo → fuego + humo; estaño, zinc, plomo, soldadura, polvo de estaño, polvo de zinc, polvo de plomo, polvo de soldadura → lo suyo derretido; hielo, nieve, sangre, agua consagrada → arena + agua + vapor; hongo, polvo de hongo → fuego + humo + gas fungi; agua → arena + vapor; vapor → arena; salmuera → arena + agua + vapor + sal; termita → fuego + humo + metal derretido; ácido molecular → fuego + humo + ácido + vapor ácido; arcilla → piedra; tierra suelta → tierra; azufre → fuego + humo + vapor ácido; grasa → fuego + humo + lo suyo derretido
- **mercurio** `Mercury` density 13, flow 8, viscosity 0.03, cohesion 0.3, resists 1, lasts 138, hides 0.88. Mancha: Intoxicado
  - contacto: uranio → radiación; tierra suelta → tierra
- **líquido congelante** `Freezing` density 3, flow 8, viscosity 0.05, cohesion 0.1, hides 0.34. Mancha: Helado
  - solo, con el tiempo: frío
  - contacto: agua, vapor, sangre, agua consagrada → hielo; lava → piedra; tierra suelta → tierra; oro derretido → su polvo; sebo → grasa
- **cemento** `Cement` density 6, flow 3, viscosity 0.5, cohesion 0.2, eaten 0.02, life 236, spread 20, hides 0.88. Mancha: Embarrado
  - contacto: ácido molecular → gas inflamable; tierra suelta → tierra
- **salmuera** `Brine` density 4.2, flow 8, viscosity 0.06, cohesion 0.15, eaten 0.06, resists 2, lasts 48, hides 0.56. Mancha: Mojado
  - contacto: lo derretido → agua + vapor + sal + su polvo; fuego, plasma → agua + vapor + sal; lava → piedra + agua + vapor + sal; sodio → agua + fuego + humo + vapor + sal; ácido molecular → gas inflamable; tierra suelta → tierra; nieve → agua; sebo → grasa
- **ácido molecular** `Molecular` density 4.5, flow 4, viscosity 0.4, cohesion 0.3, harm 80, resists 3, lasts 18, hides 0.38. Mancha: Intoxicado
  - contacto: los sólidos (menos vidrio, cristal de energía, mármol, obsidiana, oro, diamante, oro rosa, cuproníquel, suelo vidriado, piedra del umbral, barrera de energía, vidrio de vacío, jade de ofrenda, nácar, oro vivo firme), arena, agua, vapor, pólvora, arena de metal, cemento, salmuera, sal, termita, grava, nieve, fósforo, polvo de plata, polvo de cobre, polvo de estaño, polvo de zinc, polvo de plomo, polvo de níquel, polvo de bronce, polvo de latón, polvo de plata esterlina, polvo de electro, polvo de soldadura, polvo de acero, polvo de escoria, polvo de hongo, sangre, sangre vieja, agua consagrada → gas inflamable; lo derretido → fuego + humo + ácido + vapor ácido; lava, fuego, plasma → ácido + vapor ácido; mármol, nácar → gas pesado; tierra suelta → gas inflamable + tierra; ceniza → agua + gas inflamable + salmuera + sal
- **oro derretido** `MoltenGold` density 14, flow 6, viscosity 0.3, cohesion 0.25, harm 100, resists 1, lasts 138, life 150, spread 100, hides 0.88, shines #694414, warms 0.6, sets Gold, quenched GoldDust
  - solo, con el tiempo: oro
  - contacto: lo derretido (menos vidrio derretido, oro derretido, aleación), estaño, zinc, plomo, soldadura, polvo de estaño, polvo de zinc, polvo de plomo, polvo de soldadura → aleación + escoria; aceite, ácido, gas inflamable, pólvora, carbón, vapor ácido, costra, músculo, piel, piedra incubadora, seda compacta, guano petrificado, sebo → fuego + humo; hielo, nieve, sangre, agua consagrada → agua + vapor + polvo de oro; vapor, líquido congelante → polvo de oro; hongo, polvo de hongo → fuego + humo + gas fungi; agua → vapor + polvo de oro; madera → fuego + humo + ceniza; salmuera → agua + vapor + sal + polvo de oro; termita → fuego + humo + aleación; ácido molecular → fuego + humo + ácido + vapor ácido; arcilla → piedra; tierra suelta → tierra; azufre → fuego + humo + vapor ácido; grasa → fuego + humo + lo suyo derretido
- **plata derretida** `MoltenSilver` density 9, flow 6, viscosity 0.3, cohesion 0.25, harm 100, resists 1, lasts 200, life 150, spread 100, hides 0.88, shines #604335, warms 0.6, sets Silver, quenched SilverDust
  - solo, con el tiempo: plata
  - contacto: lo derretido (menos vidrio derretido, plata derretida, aleación), estaño, zinc, plomo, soldadura, polvo de estaño, polvo de zinc, polvo de plomo, polvo de soldadura → aleación + escoria; aceite, ácido, gas inflamable, pólvora, carbón, vapor ácido, costra, músculo, piel, piedra incubadora, seda compacta, guano petrificado, sebo → fuego + humo; hielo, nieve, sangre, agua consagrada → agua + vapor + polvo de plata; agua → vapor + polvo de plata; madera → fuego + humo + ceniza; vapor → polvo de plata; salmuera → agua + vapor + sal + polvo de plata; termita → fuego + humo + metal derretido + aleación; ácido molecular → fuego + humo + ácido + vapor ácido; arcilla → piedra; tierra suelta → tierra; azufre → fuego + humo + vapor ácido; hongo → fuego + humo + ceniza + gas fungi; polvo de hongo → fuego + humo + gas fungi; grasa → fuego + humo + lo suyo derretido
- **cobre derretido** `MoltenCopper` density 8, flow 5, viscosity 0.4, cohesion 0.25, harm 100, resists 1, lasts 90, life 150, spread 100, hides 0.88, shines #652912, warms 0.6, sets Copper, quenched CopperDust
  - solo, con el tiempo: cobre
  - contacto: lo derretido (menos vidrio derretido, cobre derretido, aleación), estaño, zinc, plomo, soldadura, polvo de estaño, polvo de zinc, polvo de plomo, polvo de soldadura → aleación + escoria; aceite, madera, ácido, gas inflamable, pólvora, carbón, vapor ácido, costra, músculo, piel, piedra incubadora, seda compacta, guano petrificado, sebo → fuego + humo; hielo, nieve, sangre, agua consagrada → agua + vapor + polvo de cobre; hongo, polvo de hongo → fuego + humo + gas fungi; agua → vapor + polvo de cobre; vapor → polvo de cobre; salmuera → agua + vapor + sal + polvo de cobre; termita → fuego + humo + metal derretido + aleación; ácido molecular → fuego + humo + ácido + vapor ácido; arcilla → piedra; tierra suelta → tierra; azufre → fuego + humo + vapor ácido; grasa → fuego + humo + lo suyo derretido
- **estaño derretido** `MoltenTin` density 6.86, flow 5, viscosity 0.3, cohesion 0.25, harm 100, resists 2, lasts 60, life 150, spread 100, hides 0.88, shines #5c4839, warms 0.6, sets Tin, quenched TinDust
  - solo, con el tiempo: estaño
  - contacto: lo derretido (menos vidrio derretido, estaño derretido, aleación) → aleación + escoria; aceite, madera, ácido, gas inflamable, pólvora, carbón, vapor ácido, costra, músculo, piel, piedra incubadora, seda compacta, guano petrificado, sebo → fuego + humo; hielo, nieve, sangre, agua consagrada → agua + vapor + polvo de estaño; hongo, polvo de hongo → fuego + humo + gas fungi; agua → vapor + polvo de estaño; vapor → polvo de estaño; salmuera → agua + vapor + sal + polvo de estaño; termita → fuego + humo + aleación; ácido molecular → fuego + humo + ácido + vapor ácido; arcilla → piedra; tierra suelta → tierra; azufre → fuego + humo + vapor ácido
- **zinc derretido** `MoltenZinc` density 6.67, flow 5, viscosity 0.3, cohesion 0.25, harm 100, resists 2, lasts 60, life 150, spread 100, hides 0.88, shines #584438, warms 0.6, sets Zinc, quenched ZincDust
  - solo, con el tiempo: zinc
  - contacto: lo derretido (menos vidrio derretido, zinc derretido, aleación) → aleación + escoria; aceite, madera, ácido, gas inflamable, pólvora, carbón, vapor ácido, costra, músculo, piel, piedra incubadora, seda compacta, guano petrificado, sebo → fuego + humo; hielo, nieve, sangre, agua consagrada → agua + vapor + polvo de zinc; hongo, polvo de hongo → fuego + humo + gas fungi; agua → vapor + polvo de zinc; vapor → polvo de zinc; salmuera → agua + vapor + sal + polvo de zinc; termita → fuego + humo + aleación; ácido molecular → fuego + humo + ácido + vapor ácido; arcilla → piedra; tierra suelta → tierra; azufre → fuego + humo + vapor ácido
- **plomo derretido** `MoltenLead` density 10.81, flow 5, viscosity 0.3, cohesion 0.25, harm 100, resists 3, lasts 40, life 150, spread 100, hides 0.88, shines #493022, warms 0.6, sets Lead, quenched LeadDust
  - solo, con el tiempo: plomo
  - contacto: lo derretido (menos vidrio derretido, plomo derretido, aleación) → aleación + escoria; aceite, madera, ácido, gas inflamable, pólvora, carbón, vapor ácido, costra, músculo, piel, piedra incubadora, seda compacta, guano petrificado, sebo → fuego + humo; hielo, nieve, sangre, agua consagrada → agua + vapor + polvo de plomo; hongo, polvo de hongo → fuego + humo + gas fungi; agua → vapor + polvo de plomo; vapor → polvo de plomo; salmuera → agua + vapor + sal + polvo de plomo; termita → fuego + humo + metal derretido + aleación; ácido molecular → fuego + humo + ácido + vapor ácido; arcilla → piedra; tierra suelta → tierra; azufre → fuego + humo + vapor ácido
- **níquel derretido** `MoltenNickel` density 8.27, flow 5, viscosity 0.3, cohesion 0.25, harm 100, resists 1, lasts 110, life 150, spread 100, hides 0.88, shines #653d1e, warms 0.6, sets Nickel, quenched NickelDust
  - solo, con el tiempo: níquel
  - contacto: lo derretido (menos vidrio derretido, níquel derretido, aleación), estaño, zinc, plomo, soldadura, polvo de zinc, polvo de plomo, polvo de soldadura → aleación + escoria; aceite, madera, ácido, gas inflamable, pólvora, carbón, vapor ácido, costra, músculo, piel, piedra incubadora, seda compacta, guano petrificado, sebo → fuego + humo; hielo, nieve, sangre, agua consagrada → agua + vapor + polvo de níquel; hongo, polvo de hongo → fuego + humo + gas fungi; agua → vapor + polvo de níquel; vapor → polvo de níquel; salmuera → agua + vapor + sal + polvo de níquel; termita → fuego + humo + metal derretido + aleación; ácido molecular → fuego + humo + ácido + vapor ácido; arcilla → piedra; tierra suelta → tierra; azufre → fuego + humo + vapor ácido; polvo de estaño → aleación + escoria + lo suyo derretido; grasa → fuego + humo + lo suyo derretido
- **bronce derretido** `MoltenBronze` density 8.18, flow 5, viscosity 0.3, cohesion 0.25, harm 100, resists 1, lasts 90, life 150, spread 100, hides 0.88, shines #653816, warms 0.6, sets Bronze, quenched BronzeDust
  - solo, con el tiempo: bronce
  - contacto: lo derretido (menos vidrio derretido, bronce derretido, aleación), estaño, zinc, plomo, soldadura, polvo de estaño, polvo de zinc, polvo de plomo, polvo de soldadura → aleación + escoria; aceite, madera, ácido, gas inflamable, pólvora, carbón, vapor ácido, costra, músculo, piel, piedra incubadora, seda compacta, guano petrificado, sebo → fuego + humo; hielo, nieve, sangre, agua consagrada → agua + vapor + polvo de bronce; hongo, polvo de hongo → fuego + humo + gas fungi; agua → vapor + polvo de bronce; vapor → polvo de bronce; salmuera → agua + vapor + sal + polvo de bronce; termita → fuego + humo + aleación; ácido molecular → fuego + humo + ácido + vapor ácido; arcilla → piedra; tierra suelta → tierra; azufre → fuego + humo + vapor ácido; grasa → fuego + humo + lo suyo derretido
- **latón derretido** `MoltenBrass` density 7.99, flow 5, viscosity 0.3, cohesion 0.25, harm 100, resists 1, lasts 100, life 150, spread 100, hides 0.88, shines #653f19, warms 0.6, sets Brass, quenched BrassDust
  - solo, con el tiempo: latón
  - contacto: lo derretido (menos vidrio derretido, latón derretido, aleación), estaño, plomo, soldadura, polvo de estaño, polvo de zinc, polvo de plomo, polvo de soldadura → aleación + escoria; aceite, madera, ácido, gas inflamable, pólvora, carbón, vapor ácido, costra, músculo, piel, piedra incubadora, seda compacta, guano petrificado, sebo → fuego + humo; hielo, nieve, sangre, agua consagrada → agua + vapor + polvo de latón; hongo, polvo de hongo → fuego + humo + gas fungi; agua → vapor + polvo de latón; vapor → polvo de latón; salmuera → agua + vapor + sal + polvo de latón; termita → fuego + humo + aleación; ácido molecular → fuego + humo + ácido + vapor ácido; arcilla → piedra; tierra suelta → tierra; azufre → fuego + humo + vapor ácido; zinc → aleación; grasa → fuego + humo + lo suyo derretido
- **oro rosa derretido** `MoltenRoseGold` density 12.22, flow 5, viscosity 0.3, cohesion 0.25, harm 100, resists 1, lasts 130, life 150, spread 100, hides 0.88, shines #603424, warms 0.6, sets RoseGold, quenched RoseGoldDust
  - solo, con el tiempo: oro rosa
  - contacto: lo derretido (menos vidrio derretido, oro rosa derretido, aleación), estaño, zinc, plomo, soldadura, polvo de estaño, polvo de zinc, polvo de plomo, polvo de soldadura → aleación + escoria; aceite, madera, ácido, gas inflamable, pólvora, carbón, vapor ácido, costra, músculo, piel, piedra incubadora, seda compacta, guano petrificado, sebo → fuego + humo; hielo, nieve, sangre, agua consagrada → agua + vapor + polvo de oro rosa; agua → vapor + polvo de oro rosa; vapor → polvo de oro rosa; salmuera → agua + vapor + sal + polvo de oro rosa; termita → fuego + humo + metal derretido + aleación; ácido molecular → fuego + humo + ácido + vapor ácido; arcilla → piedra; tierra suelta → tierra; azufre → fuego + humo + vapor ácido; hongo → fuego + humo + ceniza + gas fungi; polvo de hongo → fuego + humo + gas fungi; grasa → fuego + humo + lo suyo derretido
- **plata esterlina derretida** `MoltenSterling` density 9.02, flow 5, viscosity 0.3, cohesion 0.25, harm 100, resists 1, lasts 200, life 150, spread 100, hides 0.88, shines #604437, warms 0.6, sets Sterling, quenched SterlingDust
  - solo, con el tiempo: plata esterlina
  - contacto: lo derretido (menos vidrio derretido, plata esterlina derretida, aleación), estaño, zinc, plomo, soldadura, polvo de estaño, polvo de zinc, polvo de plomo, polvo de soldadura → aleación + escoria; aceite, ácido, gas inflamable, pólvora, carbón, vapor ácido, costra, músculo, piel, piedra incubadora, seda compacta, guano petrificado, sebo → fuego + humo; hielo, nieve, sangre, agua consagrada → agua + vapor + polvo de plata esterlina; hongo, polvo de hongo → fuego + humo + gas fungi; agua → vapor + polvo de plata esterlina; madera → fuego + humo + ceniza; vapor → polvo de plata esterlina; salmuera → agua + vapor + sal + polvo de plata esterlina; termita → fuego + humo + metal derretido + aleación; ácido molecular → fuego + humo + ácido + vapor ácido; arcilla → piedra; tierra suelta → tierra; azufre → fuego + humo + vapor ácido; grasa → fuego + humo + lo suyo derretido
- **electro derretido** `MoltenElectrum` density 11.75, flow 5, viscosity 0.3, cohesion 0.25, harm 100, resists 1, lasts 250, life 150, spread 100, hides 0.88, shines #634d27, warms 0.6, sets Electrum, quenched ElectrumDust
  - solo, con el tiempo: electro
  - contacto: lo derretido (menos vidrio derretido, electro derretido, aleación), zinc, plomo, soldadura, polvo de estaño, polvo de zinc, polvo de plomo, polvo de soldadura → aleación + escoria; aceite, ácido, gas inflamable, pólvora, carbón, vapor ácido, costra, músculo, piel, piedra incubadora, seda compacta, guano petrificado, sebo → fuego + humo; hielo, nieve, sangre, agua consagrada → agua + vapor + polvo de electro; hongo, polvo de hongo → fuego + humo + gas fungi; agua → vapor + polvo de electro; madera → fuego + humo + ceniza; vapor → polvo de electro; salmuera → agua + vapor + sal + polvo de electro; termita → fuego + humo + metal derretido + aleación; ácido molecular → fuego + humo + ácido + vapor ácido; arcilla → piedra; tierra suelta → tierra; azufre → fuego + humo + vapor ácido; estaño → oro + aleación + escoria; grasa → fuego + humo + lo suyo derretido
- **cuproníquel derretido** `MoltenCupronickel` density 8.22, flow 5, viscosity 0.3, cohesion 0.25, harm 100, resists 1, lasts 100, life 150, spread 100, hides 0.88, shines #603823, warms 0.6, sets Cupronickel, quenched CupronickelDust
  - contacto: lo derretido (menos vidrio derretido, cuproníquel derretido, aleación), estaño, zinc, plomo, polvo de estaño, polvo de zinc, polvo de plomo, polvo de soldadura → aleación + escoria; aceite, madera, ácido, gas inflamable, pólvora, carbón, vapor ácido, costra, músculo, piel, piedra incubadora, seda compacta, guano petrificado, sebo → fuego + humo; hielo, nieve, sangre, agua consagrada → agua + vapor + polvo de cuproníquel; hongo, polvo de hongo → fuego + humo + gas fungi; agua → vapor + polvo de cuproníquel; vapor → polvo de cuproníquel; salmuera → agua + vapor + sal + polvo de cuproníquel; termita → fuego + humo + metal derretido + aleación; ácido molecular → fuego + humo + ácido + vapor ácido; arcilla → piedra; tierra suelta → tierra; azufre → fuego + humo + vapor ácido; soldadura → cobre + aleación + escoria; grasa → fuego + humo + lo suyo derretido
- **soldadura derretida** `MoltenSolder` density 8.37, flow 5, viscosity 0.3, cohesion 0.25, harm 100, resists 2, lasts 60, life 150, spread 100, hides 0.88, shines #523a2c, warms 0.6, sets Solder, quenched SolderDust
  - solo, con el tiempo: soldadura
  - contacto: lo derretido (menos vidrio derretido, soldadura derretida, aleación) → aleación + escoria; aceite, madera, ácido, gas inflamable, pólvora, carbón, vapor ácido, costra, músculo, piel, piedra incubadora, seda compacta, guano petrificado, sebo → fuego + humo; hielo, nieve, sangre, agua consagrada → agua + vapor + polvo de soldadura; hongo, polvo de hongo → fuego + humo + gas fungi; agua → vapor + polvo de soldadura; vapor → polvo de soldadura; salmuera → agua + vapor + sal + polvo de soldadura; termita → fuego + humo + aleación; ácido molecular → fuego + humo + ácido + vapor ácido; arcilla → piedra; tierra suelta → tierra; azufre → fuego + humo + vapor ácido
- **acero derretido** `MoltenSteel` density 7.61, flow 5, viscosity 0.3, cohesion 0.25, harm 100, resists 1, lasts 138, life 150, spread 100, hides 0.88, shines #693f1e, warms 0.6, sets Steel, quenched SteelDust
  - solo, con el tiempo: acero
  - contacto: lo derretido (menos metal derretido, vidrio derretido, acero derretido, aleación), estaño, zinc, soldadura, polvo de estaño, polvo de zinc, polvo de plomo, polvo de soldadura → aleación + escoria; aceite, madera, ácido, gas inflamable, pólvora, carbón, vapor ácido, costra, músculo, piel, piedra incubadora, seda compacta, guano petrificado, sebo → fuego + humo; hielo, nieve, sangre, agua consagrada → agua + vapor + polvo de acero; hongo, polvo de hongo → fuego + humo + gas fungi; agua → vapor + polvo de acero; vapor → polvo de acero; metal derretido → aleación; salmuera → agua + vapor + sal + polvo de acero; termita → fuego + humo + aleación; ácido molecular → fuego + humo + ácido + vapor ácido; arcilla → piedra; tierra suelta → tierra; azufre → fuego + humo + vapor ácido; plomo → metal + aleación + escoria; grasa → fuego + humo + lo suyo derretido
- **aleación** `Alloy` density 9, flow 5, viscosity 0.3, cohesion 0.25, harm 100, resists 2, lasts 60, hides 0.88, shines #5c391f, warms 0.6, sets Slag, quenched SlagDust
  - solo, con el tiempo: escoria
  - contacto: aceite, madera, ácido, gas inflamable, pólvora, vapor ácido, costra, músculo, piel, piedra incubadora, seda compacta, guano petrificado, sebo → fuego + humo; hielo, nieve, sangre, agua consagrada → agua + vapor + polvo de escoria; agua → vapor + polvo de escoria; vapor → polvo de escoria; salmuera → agua + vapor + sal + polvo de escoria; termita → fuego + humo + metal derretido; ácido molecular → fuego + humo + ácido + vapor ácido; arcilla → piedra; tierra suelta → tierra; azufre → fuego + humo + gas inflamable + vapor ácido; hongo → fuego + humo + gas fungi; polvo de hongo → fuego + humo + polvo de escoria + gas fungi
- **sangre** `Blood` density 4.1, flow 6, viscosity 0.12, cohesion 0.3, eaten 0.06, resists 4, hides 0.8. Mancha: Ensangrentado
  - contacto: lo derretido → agua + vapor + su polvo; fuego, plasma → agua + vapor; líquido congelante, frío → hielo; ácido molecular, jugo gástrico → gas inflamable; lava → piedra + agua + vapor; sodio → agua + fuego + humo + vapor; tierra suelta → tierra; nieve → agua
- **icor negro** `Ichor` density 3.6, flow 6, viscosity 0.15, cohesion 0.3, hides 0.9. Mancha: Marcado
  - contacto: tierra suelta → tierra
- **vacío líquido** `Void` density 0.5, flow 6, viscosity 0.05, cohesion 0.1, hides 1
  - contacto: tierra suelta → tierra
- **luz líquida** `LiquidLight` density 3.2, flow 8, viscosity 0.04, cohesion 0.1, resists 2, lasts 60, hides 0.5, shines #b8a8f0
  - contacto: electricidad → fuego + humo + plasma; tierra suelta → tierra
- **baba de velo** `Veil` density 2.8, flow 3, viscosity 0.7, cohesion 0.4, hides 0.3. Mancha: Velado
  - contacto: tierra suelta → tierra
- **linfa** `Lymph` density 4.2, flow 6, viscosity 0.1, cohesion 0.2, resists 5, hides 0.5
  - contacto: tierra suelta → tierra
- **bilis** `Bile` density 4.3, flow 5, viscosity 0.3, cohesion 0.3, resists 4, hides 0.8. Mancha: Mareado
  - contacto: tierra suelta → tierra
- **sebo** `Tallow` density 1.1, flow 3, viscosity 0.5, cohesion 0.4, burns 240, catching 0.3, hides 0.85. Mancha: Aceitado
  - contacto: lo derretido, electricidad → fuego + humo; agua, vapor, hielo, líquido congelante, salmuera, frío, nieve, agua consagrada → grasa; tierra suelta → tierra
- **sangre vieja** `OldBlood` density 4.4, flow 3, viscosity 0.55, cohesion 0.45, eaten 0.04, resists 5, hides 0.92. Mancha: Ensangrentado
  - contacto: los sólidos (menos metal, costra, piedra suspendida) → costra; ácido molecular, jugo gástrico → gas inflamable; tierra suelta → tierra
- **médula** `Marrow` density 4.6, flow 3, viscosity 0.5, cohesion 0.4, hides 0.85
  - contacto: piedra, tierra, arcilla, granito, grava, roca picada, piedra plegada, barro masticado → piedra viva; tierra suelta → tierra + piedra viva
- **jugo gástrico** `Gastric` density 3.4, flow 6, viscosity 0.08, cohesion 0.1, harm 10, resists 3, lasts 18, hides 0.5
  - contacto: madera, cobre, bronce, latón, hongo, polvo de hongo, costra, sangre, piedra viva, músculo, grasa, cartílago, piel, piedra incubadora, seda compacta, sangre vieja → gas inflamable; tierra suelta → tierra
- **agua consagrada** `Holy` density 4, flow 8, viscosity 0.06, cohesion 0.15, eaten 0.06, resists 5, hides 0.45, shines #0c2a34. Mancha: Mojado
  - contacto: lo derretido → agua + vapor + su polvo; fuego, plasma → agua + vapor; líquido congelante, frío → hielo; lava → piedra + agua + vapor; sodio → agua + fuego + humo + vapor; ácido molecular → gas inflamable; tierra suelta → tierra; nieve → agua; sebo → grasa
- **oro vivo** `LiveGold` density 13, flow 6, viscosity 0.1, cohesion 0.35, resists 1, lasts 60, hides 0.92
  - contacto: electricidad → oro vivo firme; tierra suelta → tierra
- **tinta de runas** `Ink` density 3.8, flow 6, viscosity 0.12, cohesion 0.25, hides 0.85, shines #100620
  - contacto: tierra suelta → tierra
- **aceite votivo** `Votive` density 1.2, flow 4, viscosity 0.2, cohesion 0.3, burns 250, catching 0.8, hides 0.6. Mancha: Aceitado
  - contacto: tierra suelta → tierra
- **ámbar lento** `SlowAmber` density 5.4, flow 2, viscosity 0.85, cohesion 0.5, hides 0.6
  - contacto: tierra suelta → tierra
- **baba de cría** `Brood` density 4.5, flow 2, viscosity 0.8, cohesion 0.5, hides 0.8
  - contacto: tierra suelta → tierra
- **suero de muda** `Moult` density 4.1, flow 6, viscosity 0.1, cohesion 0.2, hides 0.5, shines #142c28
  - contacto: tierra suelta → tierra
- **hemolinfa** `Hemolymph` density 4.1, flow 7, viscosity 0.08, cohesion 0.2, resists 1, lasts 200, hides 0.6
  - contacto: tierra suelta → tierra
- **saliva de seda** `Spit` density 3.6, flow 4, viscosity 0.4, cohesion 0.4, life 200, spread 50, hides 0.7
  - contacto: tierra suelta → tierra
- **feromona** `Pheromone` density 3.2, flow 7, viscosity 0.06, cohesion 0.15, hides 0.55. Mancha: Uno de ellos
  - contacto: tierra suelta → tierra
- **veneno** `Venom` density 3.7, flow 7, viscosity 0.06, cohesion 0.15, harm 6, hides 0.5. Mancha: Envenenado
  - contacto: tierra suelta → tierra

## Aleaciones (`Alloy.All`), de lo derretido

- 7 de cobre + 1 de estaño → bronce
- 2 de cobre + 1 de zinc → latón
- 3 de oro + 1 de cobre → oro rosa
- 12 de plata + 1 de cobre → plata esterlina
- 3 de oro + 2 de plata → electro
- 3 de cobre + 1 de níquel → cuproníquel
- 3 de estaño + 2 de plomo → soldadura
- 49 de metal + 1 de carbón → acero
