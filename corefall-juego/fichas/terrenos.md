# Terrenos y polvos

<!-- Lo escribe el juego: Corefall.exe --sheets fichas. Lo que está escrito a mano se cambia en notas.md -->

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

## Sólidos (65)

- **piedra** `Rock` density 10, eaten 0.006, loosens Sand, tough 10, warms 0.1, melts Lava, melting 3, ease 0.3
  - contacto: ácido molecular → gas inflamable; plasma → lava; sangre vieja → costra; médula → piedra viva
- **madera** `Wood` density 2.5, burns 200, catching 0.25, eaten 0.03, warms 0.02
  - contacto: vidrio derretido, cobre derretido, estaño derretido, zinc derretido, plomo derretido, níquel derretido, bronce derretido, latón derretido, oro rosa derretido, cuproníquel derretido, soldadura derretida, acero derretido, aleación → fuego + humo; metal derretido, electricidad, oro derretido, plata derretida, plata esterlina derretida, electro derretido → fuego + humo + ceniza; lava, fuego, plasma → ceniza; ácido molecular, jugo gástrico → gas inflamable; sangre vieja → costra
- **hielo** `Ice` density 3.6, eaten 0.006, loosens Water, snaps 17, warms 0.1
  - contacto: lo derretido → agua + vapor + su polvo; fuego, fósforo, plasma → agua + vapor; lava → piedra + agua + vapor; sal → salmuera; ácido molecular → gas inflamable; radiación → agua; sebo → grasa; sangre vieja → costra
- **metal** `Metal` density 8, eaten 0.03, stands 0.25, loosens Filings, tough 12, resists 1, lasts 138, warms 0.5, melts Molten, magnetic
  - contacto: lava, plasma → metal derretido; ácido molecular → gas inflamable
- **vidrio** `Glass` density 6, loosens Sand, snaps 7, tough 10, warms 0.08, melts MoltenGlass
  - contacto: lava, plasma → vidrio derretido; sangre vieja → costra
- **cristal de energía** `Crystal` density 5, tough 15, warms 0.2
  - contacto: plasma → electricidad; sangre vieja → costra
- **carbón** `Coal` density 6, burns 250, catching 0.04, eaten 0.02, tough 10, warms 0.1
  - contacto: lo derretido (menos metal derretido, aleación), electricidad → fuego + humo; metal derretido → aleación + escoria; ácido molecular → gas inflamable; sangre vieja → costra
- **tierra** `Dirt` density 4.8, eaten 0.03, loosens Soil, warms 0.04
  - contacto: ácido molecular → gas inflamable; sangre vieja → costra; médula → piedra viva
- **arcilla** `Clay` density 5.2, eaten 0.002, loosens Soil, tough 6, warms 0.06
  - contacto: lo derretido, lava, fuego → piedra; ácido molecular → gas inflamable; plasma → piedra + lava; sangre vieja → costra; médula → piedra viva
- **granito** `Granite` density 11, eaten 0.002, stands 0.85, loosens Gravel, tough 13, warms 0.16, melts Lava, melting 3, ease 0.15
  - contacto: ácido molecular → gas inflamable; plasma → lava; sangre vieja → costra; médula → piedra viva
- **mármol** `Marble` density 7, eaten 0.05, loosens Gravel, snaps 19, tough 9, warms 0.16, melts Lava, melting 3, ease 0.3, fizzes Heavy
  - contacto: ácido, vapor ácido, ácido molecular → gas pesado; plasma → lava; sangre vieja → costra
- **obsidiana** `Obsidian` density 6.5, loosens Gravel, snaps 9, tough 11, warms 0.12, melts Lava, melting 2, ease 0.3
  - contacto: plasma → lava; sangre vieja → costra
- **oro** `Gold` density 15, stands 0.8, loosens GoldDust, tough 8, resists 1, lasts 138, warms 0.9, melts MoltenGold
  - contacto: lava, plasma → oro derretido; sangre vieja → costra
- **plata** `Silver` density 9.5, eaten 0.015, stands 0.4, loosens SilverDust, tough 9, resists 1, lasts 200, warms 1, melts MoltenSilver, mirror
  - contacto: lava, plasma → plata derretida; ácido molecular → gas inflamable; sangre vieja → costra
- **cobre** `Copper` density 8.6, eaten 0.04, stands 0.35, loosens CopperDust, tough 10, resists 1, lasts 90, warms 1, melts MoltenCopper
  - contacto: lava, plasma → cobre derretido; ácido molecular, jugo gástrico → gas inflamable; electricidad → magnetismo; sangre vieja → costra
- **diamante** `Diamond` density 4.6, stands 0.15, loosens DiamondDust, tough 16, warms 1, melts Coal, melting 3, ease 0.1
  - contacto: plasma → carbón; sangre vieja → costra
- **uranio** `Uranium` density 12, harm 10, eaten 0.01, tough 11, shines #0c1906, warms 0.3
  - contacto: mercurio → radiación; ácido molecular → gas inflamable; nieve → agua; radiación → fuego + humo; sangre vieja → costra
- **estaño** `Tin` density 7.3, eaten 0.03, stands 0.55, loosens TinDust, tough 6, resists 2, lasts 60, warms 0.5, melts MoltenTin
  - contacto: metal derretido, oro derretido, plata derretida, cobre derretido, níquel derretido, bronce derretido, latón derretido, oro rosa derretido, plata esterlina derretida, cuproníquel derretido, acero derretido → aleación + escoria; lava, fuego, vidrio derretido, fósforo, plasma → estaño derretido; ácido molecular → gas inflamable; electro derretido → oro + aleación + escoria; sangre vieja → costra
- **zinc** `Zinc` density 7.1, eaten 0.08, stands 0.5, loosens ZincDust, tough 8, resists 2, lasts 60, warms 0.7, melts MoltenZinc
  - contacto: metal derretido, oro derretido, plata derretida, cobre derretido, níquel derretido, bronce derretido, oro rosa derretido, plata esterlina derretida, electro derretido, cuproníquel derretido, acero derretido → aleación + escoria; lava, fuego, vidrio derretido, fósforo, plasma → zinc derretido; ácido molecular → gas inflamable; latón derretido → aleación; sangre vieja → costra
- **plomo** `Lead` density 11.5, eaten 0.004, stands 0.6, loosens LeadDust, tough 5, resists 3, lasts 40, warms 0.35, melts MoltenLead
  - contacto: metal derretido, oro derretido, plata derretida, cobre derretido, níquel derretido, bronce derretido, latón derretido, oro rosa derretido, plata esterlina derretida, electro derretido, cuproníquel derretido → aleación + escoria; lava, fuego, vidrio derretido, fósforo, plasma → plomo derretido; ácido molecular → gas inflamable; acero derretido → metal + aleación + escoria; sangre vieja → costra
- **níquel** `Nickel` density 8.8, eaten 0.01, stands 0.3, loosens NickelDust, tough 12, resists 1, lasts 110, warms 0.6, melts MoltenNickel, magnetic
  - contacto: lava, plasma → níquel derretido; ácido molecular → gas inflamable; sangre vieja → costra
- **bronce** `Bronze` density 8.7, eaten 0.006, stands 0.25, loosens BronzeDust, tough 13, resists 1, lasts 90, warms 0.6, melts MoltenBronze
  - contacto: lava, plasma → bronce derretido; ácido molecular, jugo gástrico → gas inflamable; sangre vieja → costra
- **latón** `Brass` density 8.5, eaten 0.02, stands 0.35, loosens BrassDust, tough 11, resists 1, lasts 100, warms 0.7, melts MoltenBrass
  - contacto: lava, plasma → latón derretido; ácido molecular, jugo gástrico → gas inflamable; sangre vieja → costra
- **oro rosa** `RoseGold` density 13.6, stands 0.45, loosens RoseGoldDust, tough 10, resists 1, lasts 130, warms 0.8, melts MoltenRoseGold
  - contacto: lava, plasma → oro rosa derretido; sangre vieja → costra
- **plata esterlina** `Sterling` density 9.6, eaten 0.01, stands 0.35, loosens SterlingDust, tough 11, resists 1, lasts 200, warms 1, melts MoltenSterling, mirror
  - contacto: lava, plasma → plata esterlina derretida; ácido molecular → gas inflamable; sangre vieja → costra
- **electro** `Electrum` density 12.5, eaten 0.002, stands 0.45, loosens ElectrumDust, tough 9, resists 1, lasts 250, warms 0.9, melts MoltenElectrum, mirror
  - contacto: lava, plasma → electro derretido; ácido molecular → gas inflamable; sangre vieja → costra
- **cuproníquel** `Cupronickel` density 8.75, stands 0.3, loosens CupronickelDust, tough 12, resists 1, lasts 100, warms 0.4, melts MoltenCupronickel
  - contacto: lava, plasma → cuproníquel derretido; sangre vieja → costra
- **soldadura** `Solder` density 8.9, eaten 0.01, stands 0.55, loosens SolderDust, tough 6, resists 2, lasts 60, warms 0.45, melts MoltenSolder
  - contacto: metal derretido, oro derretido, plata derretida, cobre derretido, níquel derretido, bronce derretido, latón derretido, oro rosa derretido, plata esterlina derretida, electro derretido, acero derretido → aleación + escoria; lava, fuego, vidrio derretido, fósforo, plasma → soldadura derretida; ácido molecular → gas inflamable; cuproníquel derretido → cobre + aleación + escoria; sangre vieja → costra
- **acero** `Steel` density 8.1, eaten 0.008, stands 0.12, loosens SteelDust, tough 14, resists 1, lasts 138, warms 0.55, melts MoltenSteel, melting 2, magnetic
  - contacto: ácido molecular → gas inflamable; plasma → acero derretido; sangre vieja → costra
- **escoria** `Slag` density 7.5, eaten 0.1, loosens SlagDust, snaps 10, tough 8, resists 4, warms 0.25, melts Alloy
  - contacto: lava, plasma → aleación; ácido molecular → gas inflamable; sangre vieja → costra
- **hongo** `Fungus` density 2.5, burns 200, catching 0.25, eaten 0.03, loosens FungusDust, warms 0.02
  - contacto: lo derretido (menos plata derretida, oro rosa derretido) → fuego + humo + gas fungi; electricidad, plata derretida, oro rosa derretido → fuego + humo + ceniza + gas fungi; lava, fósforo → gas fungi; fuego, plasma → ceniza + gas fungi; ácido molecular, jugo gástrico → gas inflamable; sangre vieja → costra
- **costra** `Resin` density 3.4, burns 160, catching 0.12, eaten 0.04, loosens FungusDust, tough 5, warms 0.03
  - contacto: lo derretido, electricidad → fuego + humo; ácido molecular, jugo gástrico → gas inflamable
- **chapa** `Plating` density 7.8, eaten 0.02, stands 0.22, loosens Filings, tough 12, resists 1, lasts 138, warms 0.5, melts Molten, magnetic
  - contacto: lava, plasma → metal derretido; ácido molecular → gas inflamable; sangre vieja → costra
- **hormigón** `Concrete` density 9, eaten 0.0006, stands 0.7, loosens Gravel, tough 12, warms 0.08, melts Lava, melting 3, ease 0.2
  - contacto: ácido molecular → gas inflamable; plasma → lava; sangre vieja → costra
- **chapa oxidada** `Rusted` density 7.2, eaten 0.06, stands 0.5, loosens Filings, tough 9, resists 3, lasts 60, warms 0.35, melts Molten, magnetic
  - contacto: lava, plasma → metal derretido; ácido molecular → gas inflamable; sangre vieja → costra
- **azulejo** `Tile` density 6.4, eaten 0.001, loosens Gravel, tough 9, warms 0.06, melts Lava, melting 3, ease 0.3
  - contacto: ácido molecular → gas inflamable; plasma → lava; sangre vieja → costra
- **roca picada** `Hewn` density 10, eaten 0.006, loosens Gravel, tough 10, warms 0.1, melts Lava, melting 3, ease 0.3
  - contacto: ácido molecular → gas inflamable; plasma → lava; sangre vieja → costra; médula → piedra viva
- **suelo vidriado** `Glazed` density 6.5, loosens Gravel, tough 11, warms 0.12, melts Lava, melting 2, ease 0.3
  - contacto: plasma → lava; sangre vieja → costra
- **piedra del umbral** `Sill` density 14, tough 1000
  - contacto: sangre vieja → costra
- **barrera de energía** `Barrier` density 14, tough 1000, shines #a050f0, mirror
  - contacto: sangre vieja → costra
- **basalto de ojos** `EyeBasalt` density 10.5, eaten 0.004, tough 11, warms 0.1, melts Lava, melting 3, ease 0.3
  - contacto: ácido molecular → gas inflamable; plasma → lava; sangre vieja → costra
- **piedra sin luz** `Lightless` density 11, eaten 0.002, tough 12, warms 0.1, melts Lava, melting 3, ease 0.2
  - contacto: ácido molecular → gas inflamable; plasma → lava; sangre vieja → costra
- **piedra plegada** `Folded` density 10, eaten 0.006, tough 10, warms 0.1, melts Lava, melting 3, ease 0.3
  - contacto: ácido molecular → gas inflamable; plasma → lava; sangre vieja → costra; médula → piedra viva
- **piedra cantora** `Singing` density 7, eaten 0.008, tough 9, warms 0.1, melts Lava, melting 3, ease 0.3
  - contacto: ácido molecular → gas inflamable; plasma → lava; sangre vieja → costra
- **vidrio de vacío** `VoidGlass` density 6, snaps 7, tough 10, warms 0.08, melts MoltenGlass
  - contacto: lava, plasma → vidrio derretido; sangre vieja → costra
- **hierro de estrella** `StarIron` density 8.4, eaten 0.004, stands 0.2, tough 13, resists 1, lasts 220, warms 0.4, melts MoltenSteel, melting 2, magnetic
  - contacto: ácido molecular → gas inflamable; plasma → acero derretido; sangre vieja → costra
- **piedra viva** `LivingRock` density 8, eaten 0.02, tough 8, warms 0.1
  - contacto: ácido molecular, jugo gástrico → gas inflamable; sangre vieja → costra
- **músculo** `Muscle` density 4.6, burns 140, catching 0.06, eaten 0.04, tough 3, warms 0.1
  - contacto: lo derretido, electricidad → fuego + humo; ácido molecular, jugo gástrico → gas inflamable; sangre vieja → costra
- **hueso macizo** `Bone` density 9, eaten 0.012, stands 0.85, snaps 24, tough 13, warms 0.1
  - contacto: ácido molecular → gas inflamable; sangre vieja → costra
- **grasa** `Fat` density 2.6, eaten 0.03, tough 1, warms 0.05, melts Tallow
  - contacto: metal derretido, vidrio derretido, oro derretido, plata derretida, cobre derretido, níquel derretido, bronce derretido, latón derretido, oro rosa derretido, plata esterlina derretida, electro derretido, cuproníquel derretido, acero derretido → fuego + humo + sebo; lava, fuego, fósforo, plasma → sebo; ácido molecular, jugo gástrico → gas inflamable; sangre vieja → costra
- **cartílago** `Cartilage` density 5, eaten 0.02, tough 9, warms 0.1
  - contacto: ácido molecular, jugo gástrico → gas inflamable; sangre vieja → costra
- **piel** `Skin` density 4.8, burns 90, catching 0.05, eaten 0.03, tough 2, warms 0.1
  - contacto: lo derretido, electricidad → fuego + humo; ácido molecular, jugo gástrico → gas inflamable; sangre vieja → costra
- **piedra de templo** `Temple` density 10, eaten 0.003, stands 0.8, tough 12, warms 0.1, melts Lava, melting 3, ease 0.2
  - contacto: ácido molecular → gas inflamable; plasma → lava; sangre vieja → costra
- **piedra sagrada** `Sacred` density 7.5, eaten 0.01, tough 11, warms 0.1, melts Lava, melting 3, ease 0.2
  - contacto: ácido molecular → gas inflamable; plasma → lava; sangre vieja → costra
- **piedra de obelisco** `Rune` density 11, eaten 0.001, stands 0.7, tough 13, warms 0.1, melts Lava, melting 3, ease 0.15
  - contacto: ácido molecular → gas inflamable; plasma → lava; sangre vieja → costra
- **piedra de procesión** `Procession` density 10, eaten 0.003, stands 0.8, tough 12, warms 0.1, melts Lava, melting 3, ease 0.2
  - contacto: ácido molecular → gas inflamable; plasma → lava; sangre vieja → costra
- **jade de ofrenda** `Jade` density 5.5, snaps 8, tough 9, warms 0.1
  - contacto: sangre vieja → costra
- **piedra suspendida** `Hover` density 9, eaten 0.004, tough 11, warms 0.1, melts Lava, melting 3, ease 0.2
  - contacto: ácido molecular → gas inflamable; plasma → lava
- **piedra incubadora** `Hatchery` density 4, burns 120, catching 0.08, eaten 0.04, tough 4, warms 0.1
  - contacto: lo derretido, electricidad → fuego + humo; ácido molecular, jugo gástrico → gas inflamable; sangre vieja → costra
- **quitina** `Chitin` density 5.5, eaten 0.004, stands 0.3, tough 12, warms 0.05
  - contacto: ácido molecular → gas inflamable; sangre vieja → costra
- **barro masticado** `Mud` density 4.6, eaten 0.03, tough 2, warms 0.04
  - contacto: ácido molecular → gas inflamable; sangre vieja → costra; médula → piedra viva
- **seda compacta** `Silk` density 1.4, burns 40, catching 1, eaten 0.05, tough 2, warms 0.02
  - contacto: lo derretido, electricidad → fuego + humo; ácido molecular, jugo gástrico → gas inflamable; sangre vieja → costra
- **nácar** `Nacre` density 5, eaten 0.06, snaps 12, tough 11, warms 0.1, mirror, fizzes Heavy
  - contacto: ácido, vapor ácido, ácido molecular → gas pesado; sangre vieja → costra
- **guano petrificado** `Guano` density 6, eaten 0.02, tough 5, warms 0.1
  - contacto: lo derretido, electricidad → fuego + humo; ácido molecular → gas inflamable; sangre vieja → costra
- **oro vivo firme** `GoldSet` density 13, tough 10, warms 0.9
  - contacto: sangre vieja → costra

## Polvos (30)

- **arena** `Sand` density 6, eaten 0.02, hides 1, warms 0.06, melts MoltenGlass, melting 2, ease 0.5
  - contacto: electricidad → vidrio; ácido molecular → gas inflamable; tierra suelta → tierra; plasma → vidrio derretido
- **pólvora** `Gunpowder` density 7, catching 1, eaten 0.02, hides 1, warms 0.06
  - contacto: lo derretido, electricidad → fuego + humo; ácido molecular → gas inflamable; tierra suelta → tierra
- **arena de metal** `Filings` density 8, eaten 0.03, resists 1, lasts 138, hides 1, warms 0.25, melts Molten, magnetic
  - contacto: lava, plasma → metal derretido; ácido molecular → gas inflamable; tierra suelta → tierra
- **sal** `Salt` density 5, eaten 0.02, hides 0.75, warms 0.06
  - contacto: agua, vapor, hielo, nieve → salmuera; ácido molecular → gas inflamable; tierra suelta → tierra
- **sodio** `Sodium` density 3.8, hides 1, warms 0.06
  - contacto: vapor, ácido, vapor ácido → fuego + humo; sangre, agua consagrada → agua + fuego + humo + vapor; agua → fuego + humo + vapor; salmuera → agua + fuego + humo + vapor + sal; tierra suelta → tierra
- **termita** `Thermite` density 7, burns 100, catching 0.3, alight 80, eaten 0.02, hides 1, warms 0.06
  - contacto: plata derretida, cobre derretido, plomo derretido, níquel derretido, oro rosa derretido, plata esterlina derretida, electro derretido, cuproníquel derretido → fuego + humo + metal derretido + aleación; oro derretido, estaño derretido, zinc derretido, bronce derretido, latón derretido, soldadura derretida, acero derretido → fuego + humo + aleación; lava, fuego, plasma → metal derretido; vidrio derretido, electricidad, aleación → fuego + humo + metal derretido; metal derretido → fuego + humo; ácido molecular → gas inflamable; tierra suelta → tierra
- **tierra suelta** `Soil` density 5, eaten 0.03, hides 1, warms 0.06
  - contacto: lo derretido, los polvos (menos tierra suelta), agua, aceite, lava, vapor, ácido, mercurio, líquido congelante, cemento, salmuera, vapor ácido, sangre, icor negro, vacío líquido, luz líquida, baba de velo, linfa, bilis, sebo, sangre vieja, jugo gástrico, agua consagrada, oro vivo, tinta de runas, aceite votivo, ámbar lento, baba de cría, suero de muda, hemolinfa, saliva de seda, feromona, veneno → tierra; ácido molecular → gas inflamable + tierra; médula → tierra + piedra viva
- **grava** `Gravel` density 7, eaten 0.004, hides 1, warms 0.06, melts Lava, melting 3, ease 0.3
  - contacto: ácido molecular → gas inflamable; tierra suelta → tierra; plasma → lava; médula → piedra viva
- **ceniza** `Ash` density 1.6, hides 1, warms 0.06
  - contacto: ácido → agua + salmuera + sal; vapor ácido → agua + vapor + salmuera + sal; ácido molecular → agua + gas inflamable + salmuera + sal; tierra suelta → tierra
- **nieve** `Snow` density 2, eaten 0.05, hides 0.8, warms 0.06
  - contacto: lo derretido → agua + vapor + su polvo; salmuera, uranio, radiación, sangre, agua consagrada → agua; fuego, plasma → agua + vapor; lava → piedra + agua + vapor + obsidiana; sal → salmuera; ácido molecular → gas inflamable; tierra suelta → tierra; sebo → grasa
- **azufre** `Sulphur` density 4.6, burns 70, catching 0.35, alight 30, hides 1, warms 0.06
  - contacto: lo derretido (menos aleación) → fuego + humo + vapor ácido; fuego, plasma → ácido + vapor ácido; lava → vapor ácido; electricidad → fuego + humo + ácido + vapor ácido; tierra suelta → tierra; aleación → fuego + humo + gas inflamable + vapor ácido
- **fósforo** `Phosphorus` density 5.2, burns 60, catching 1, alight 40, eaten 0.02, hides 1, warms 0.06
  - solo, con el tiempo: fuego + humo
  - contacto: estaño, zinc, plomo, soldadura, grasa → lo suyo derretido; hongo, polvo de hongo → gas fungi; hielo → agua + vapor; ácido molecular → gas inflamable; tierra suelta → tierra
- **polvo de oro** `GoldDust` density 14, resists 1, lasts 138, hides 1, warms 0.25, melts MoltenGold
  - contacto: lava, plasma → oro derretido; tierra suelta → tierra
- **polvo de plata** `SilverDust` density 9, eaten 0.015, resists 1, lasts 200, hides 1, warms 0.25, melts MoltenSilver
  - contacto: lava, plasma → plata derretida; ácido molecular → gas inflamable; tierra suelta → tierra
- **polvo de cobre** `CopperDust` density 8.2, eaten 0.04, resists 1, lasts 90, hides 1, warms 0.25, melts MoltenCopper
  - contacto: lava, plasma → cobre derretido; ácido molecular → gas inflamable; tierra suelta → tierra
- **polvo de diamante** `DiamondDust` density 4.4, hides 1, warms 0.06, melts Ash, melting 3, ease 0.5
  - contacto: tierra suelta → tierra; plasma → ceniza
- **polvo de estaño** `TinDust` density 7, eaten 0.03, resists 2, lasts 60, hides 1, warms 0.25, melts MoltenTin
  - contacto: oro derretido, plata derretida, cobre derretido, bronce derretido, latón derretido, oro rosa derretido, plata esterlina derretida, electro derretido, cuproníquel derretido, acero derretido → aleación + escoria; lava, fuego, vidrio derretido, plasma → estaño derretido; metal derretido → aleación; ácido molecular → gas inflamable; tierra suelta → tierra; níquel derretido → estaño derretido + aleación + escoria
- **polvo de zinc** `ZincDust` density 6.8, eaten 0.08, resists 2, lasts 60, hides 1, warms 0.25, melts MoltenZinc
  - contacto: metal derretido, oro derretido, plata derretida, cobre derretido, níquel derretido, bronce derretido, latón derretido, oro rosa derretido, plata esterlina derretida, electro derretido, cuproníquel derretido, acero derretido → aleación + escoria; lava, fuego, vidrio derretido, plasma → zinc derretido; ácido molecular → gas inflamable; tierra suelta → tierra
- **polvo de plomo** `LeadDust` density 11, eaten 0.004, resists 3, lasts 40, hides 1, warms 0.25, melts MoltenLead
  - contacto: metal derretido, oro derretido, plata derretida, cobre derretido, níquel derretido, bronce derretido, latón derretido, oro rosa derretido, plata esterlina derretida, electro derretido, cuproníquel derretido, acero derretido → aleación + escoria; lava, fuego, vidrio derretido, plasma → plomo derretido; ácido molecular → gas inflamable; tierra suelta → tierra
- **polvo de níquel** `NickelDust` density 8.4, eaten 0.01, resists 1, lasts 110, hides 1, warms 0.25, melts MoltenNickel, magnetic
  - contacto: lava, plasma → níquel derretido; ácido molecular → gas inflamable; tierra suelta → tierra
- **polvo de bronce** `BronzeDust` density 8.4, eaten 0.006, resists 1, lasts 90, hides 1, warms 0.25, melts MoltenBronze
  - contacto: lava, plasma → bronce derretido; ácido molecular → gas inflamable; tierra suelta → tierra
- **polvo de latón** `BrassDust` density 8.2, eaten 0.02, resists 1, lasts 100, hides 1, warms 0.25, melts MoltenBrass
  - contacto: lava, plasma → latón derretido; ácido molecular → gas inflamable; tierra suelta → tierra
- **polvo de oro rosa** `RoseGoldDust` density 12.5, resists 1, lasts 130, hides 1, warms 0.25, melts MoltenRoseGold
  - contacto: lava, plasma → oro rosa derretido; tierra suelta → tierra
- **polvo de plata esterlina** `SterlingDust` density 9.2, eaten 0.01, resists 1, lasts 200, hides 1, warms 0.25, melts MoltenSterling
  - contacto: lava, plasma → plata esterlina derretida; ácido molecular → gas inflamable; tierra suelta → tierra
- **polvo de electro** `ElectrumDust` density 12, eaten 0.002, resists 1, lasts 250, hides 1, warms 0.25, melts MoltenElectrum
  - contacto: lava, plasma → electro derretido; ácido molecular → gas inflamable; tierra suelta → tierra
- **polvo de cuproníquel** `CupronickelDust` density 8.4, resists 1, lasts 100, hides 1, warms 0.25, melts MoltenCupronickel
  - contacto: lava, plasma → cuproníquel derretido; tierra suelta → tierra
- **polvo de soldadura** `SolderDust` density 8.5, eaten 0.01, resists 2, lasts 60, hides 1, warms 0.25, melts MoltenSolder
  - contacto: metal derretido, oro derretido, plata derretida, cobre derretido, níquel derretido, bronce derretido, latón derretido, oro rosa derretido, plata esterlina derretida, electro derretido, cuproníquel derretido, acero derretido → aleación + escoria; lava, fuego, vidrio derretido, plasma → soldadura derretida; ácido molecular → gas inflamable; tierra suelta → tierra
- **polvo de acero** `SteelDust` density 7.8, eaten 0.008, resists 1, lasts 138, hides 1, warms 0.25, melts MoltenSteel, melting 2, magnetic
  - contacto: ácido molecular → gas inflamable; tierra suelta → tierra; plasma → acero derretido
- **polvo de escoria** `SlagDust` density 7.2, eaten 0.1, resists 4, hides 1, warms 0.25, melts Alloy
  - contacto: lava, plasma → aleación; ácido molecular → gas inflamable; tierra suelta → tierra
- **polvo de hongo** `FungusDust` density 2.2, burns 70, catching 0.3, eaten 0.03, hides 1, warms 0.02
  - contacto: lo derretido (menos aleación), electricidad → fuego + humo + gas fungi; lava, fuego, fósforo, plasma → gas fungi; ácido molecular, jugo gástrico → gas inflamable; tierra suelta → tierra; aleación → fuego + humo + gas fungi + su polvo
