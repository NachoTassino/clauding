# Corefall mechanics

Original game inspired by how Noita plays. Values marked *estimated* did not come from the program: the player, spell and creature numbers were not found in the functions decompiled (0xb8f040 and 0xb8ff30, character update; 0x45ed80, settings setup) and are presumably in the packed data (data.wak), which was not opened. Pixel-based originals are converted at about 10 px = 1 m.

## movement

| name | value | source |
|---|---|---|
| walk/run speed | 6 m/s | *estimated* |
| ground acceleration (share of gap closed per 1/60 s) | 0.15  | *estimated* |
| air acceleration (share per 1/60 s) | 0.1  | tools_modding/component_documentation.txt CharacterPlatformingComponent.accel_x_air |
| gravity | 35 m/s² | *estimated* |
| jump speed | 9.5 m/s | *estimated* |
| jet top climb speed | 9.5 m/s | *estimated* |
| max fall speed | 18 m/s | *estimated* |
| jet fuel | 3 s | *estimated* |
| jet recharge on ground | 6 s of fuel per s | *estimated* |
| jet recharge in air | 0.4 s of fuel per s | *estimated* |
| air recharge wait | 0.733 s | tools_modding/component_documentation.txt CharacterDataComponent.flying_in_air_wait_frames = 44 |
| crouch speed factor | 0.45 x | *estimated* |
| swim drag per 1/60 s | 0.95 x | tools_modding/component_documentation.txt swim_drag |
| buoyancy idle / jet / crouch | 1.2 / 0.9 / 0.7 x gravity | tools_modding/component_documentation.txt swim_*_buoyancy_coeff |
| fall damage for the astronaut | False  | *estimated* |

## camera

| name | value | source |
|---|---|---|
| view | 2D side view; follows the runner and leans toward the cursor | *estimated* |
| screen height | 18 m of height on screen | *estimated* |

## controls

| name | value | source |
|---|---|---|
| move | A / D (as in the original) | *estimated* |
| jet and jump | W or Space (as in the original, plus Space) | *estimated* |
| crouch | hold S (as in the original), C or Left Ctrl | *estimated* |
| fire / spray | left mouse  | README.txt keyboard list |
| throw flask | right mouse  | *estimated* |
| kick | F  | README.txt |
| use | E  | README.txt |
| inventory | Tab or I (does not pause)  | *estimated* |
| switch item | mouse wheel, 1-8  | README.txt |
| pause | Esc  | README.txt |

## health

| name | value | source |
|---|---|---|
| health | 100 hp | *estimated* |
| heart cell | 25 max hp, plus full heal | *estimated* |
| air in lungs | 5 s | tools_modding/component_documentation.txt air_in_lungs_max |
| suffocation damage | 5 hp/s | *estimated* |
| fire contact damage | 6 hp/s | *estimated* |
| burning damage | 3 hp/s | *estimated* |
| lava damage | 60 hp/s | *estimated* |
| acid damage | 12 hp/s | *estimated* |
| sludge damage | 4 hp/s | *estimated* |
| burn time / oiled burn time | 4 / 8 s | *estimated* |
| wet time | 8 s | *estimated* |
| oiled and bloody time | 10 s | *estimated* |
| critical chance while bloody | 0.15  | *estimated* |
| critical multiplier | 5 x | *estimated* |
| respawn | none: one life, new world each run  | *estimated* |

## weapons

| name | value | source |
|---|---|---|
| emitter slots | 4  | *estimated* |
| flask slots | 4  | *estimated* |
| spell bag | 16  | *estimated* |
| Spark Wand | 2x Spark Dart, capacity 3, cast delay 0.12 s, recharge 0.45 s, mana 120 (+40/s), spread 0  | *estimated* |
| Charge Wand | Frag Charge, capacity 1, cast delay 0.05 s, recharge 0.3 s, mana 90 (+20/s)  | *estimated* |
| Spark Dart | 5 mana, 3 damage, 48 m/s, 0.8 s life  | *estimated* |
| Trigger Dart | 10 mana, 3 damage, casts next spell on impact  | *estimated* |
| Pinball Orb | 5 mana, 3 damage, 8 bounces  | *estimated* |
| Rail Needle | 30 mana, 18 damage, 80 m/s  | *estimated* |
| Frag Charge | 25 mana, 90 damage, 3.2 m blast, 3 uses, +1.67 s delay  | *estimated* |
| Comet Rocket | 60 mana, 45 damage, 2.2 m blast, 10 uses  | *estimated* |
| Bore Beam | 1 mana, digs rock and metal  | *estimated* |
| Plasma Spit / Acid Glob / Coolant Jet / Hydrazine Slick | 15 / 20 / 8 / 8 mana; leave plasma, acid, cryo coolant, hydrazine  | *estimated* |
| Thermite Pellet / Lift Gel / Oxygen Vent / Hydrogen Vent | 20 / 12 / 6 / 6 mana; leave thermite, lift gel, oxygen, hydrogen  | *estimated* |
| Arc Lash | 55 mana, 26 damage, electrifies water  | *estimated* |
| Phase Dart | 35 mana, teleports you  | *estimated* |
| Null Sphere | 120 mana, eats terrain, 3 uses  | *estimated* |
| Heavy Charge | +8 damage  | *estimated* |
| Overdrive | 2.2x speed  | *estimated* |
| Focus Lens | -15 deg spread  | *estimated* |
| Seeker Core | homing, 40 mana  | *estimated* |
| Quick Cycle | -0.17 s cast delay, -0.33 s recharge  | *estimated* |
| Blast Core | +1.2 m blast  | *estimated* |
| Ricochet | +10 bounces  | *estimated* |
| Plasma Trail | leaves plasma  | *estimated* |
| Split x2 / x3 | casts 2 / 3 spells at once  | *estimated* |
| casting rules | slots drawn in order (or shuffled); modifiers affect their cast; unaffordable spells are skipped; recharge when the deck ends  | *estimated* |
| kick | 3 damage, knocks back, breaks soft blocks  | *estimated* |
| flask | 100 units, sprays 40/s, scoops liquid while held  | *estimated* |

## enemies

| name | value | source |
|---|---|---|
| detection range | 16 m | *estimated* |
| forget range | 28 m | *estimated* |
| think interval | 0.4 s | *estimated* |
| ranged attack keeps distance | 5 to 11 m | *estimated* |
| melee interval | 0.9 s | *estimated* |
| Hull Mite | 8 hp, 10 melee, crawls  | *estimated* |
| Drifter | 15 hp, 12 melee, flies  | *estimated* |
| Scavver | 22 hp, shoots 8 damage every 1.4 s  | *estimated* |
| Popper Drone | 10 hp, explodes (30 damage, 2 m)  | *estimated* |
| Welder Bot | 45 hp, fire shots, fireproof  | *estimated* |
| Bloom Spitter | 40 hp, acid globs, acidproof  | *estimated* |
| Slag Golem | 110 hp, 30 melee, rockets  | *estimated* |
| Core Warden (boss) | 900 hp, 3 shots, 7 below half health  | *estimated* |
| health growth per layer | 0.25 x | *estimated* |
| unlocked from | Mite, Drifter, Scavver layer 1; Popper, Welder layer 2; Spitter layer 3; Golem and the Warden layer 4 (`EnemyType.minLayer`) | *estimated* |
| creatures per level | 18 on layer 1, 27 on layers 2 and 3, 36 on layer 4, drawn from the map kind's fauna cut down to what the layer has unlocked | *estimated* |
| infighting | shots hurt other kinds of creature  | *estimated* |

## modes and scoring

| name | value | source |
|---|---|---|
| mode | one run: 4 layers, a safe deck between each, boss, Core Heart  | *estimated* |
| layer size | 64 x 88 m | *estimated* |
| safe deck | full heal and spell refill, 3 emitters and 3 spells for sale, pick 1 of 3 perks, rebuild emitters  | *estimated* |
| spell editing | only in safe decks, or with the Field Bench perk  | *estimated* |
| credits from a kill | 0.6 x creature hp, at least 5  | *estimated* |
| credits from ore | 5 per 40 ore cells | *estimated* |
| dropped credits vanish after | 15 s | *estimated* |
| timers | run time shown at the end; no time limit  | *estimated* |

## world

| name | value | source |
|---|---|---|
| cell size | 0.067 m | *estimated* |
| material step | 0.033 s | *estimated* |
| blast strength | dirt 1, rock 2, metal 3, hull unbreakable  | *estimated* |
| reactions | lava+water=obsidian+steam; acid eats solids (metal rusts first, glass and obsidian resist) and water thins it away; water rarely puts a flame out; ice melts; sand and liquids fall. The full liquid list is in `REACCIONES.md`  | *estimated* |
| falling | each material has its support: fixed (never falls), breaks (falls when cut loose from fixed matter), loose (held only from below) | Noita's `solid_static_type` |
| digging | a blast ray spends each cell's hp out of the weapon's energy and stops at a durability over the weapon's; spark darts do not dig rock, frag charges do | Noita's numbers |
| liquid weight | slag, acid, blood, hydrazine, water, sludge, cryo, oil: heaviest first; snow floats on water  | *estimated* |
| flame | needs oxygen beside it or a fuel that carries its own (hydrazine, thermite, hydrazine tanks); in vacuum a flame lasts a few steps. Oil also burns with nothing but vacuum above it; fungus and methane only light next to oxygen, except against slag | *estimated* |
| oxygen | fills the odd rooms of each layer; a flame in it eats the whole atmosphere; with hydrogen it detonates  | *estimated* |
| hydrazine | burns anywhere and detonates; acid lights it on contact  | *estimated* |
| thermite | powder; once lit becomes molten slag that melts plating and lights its neighbours, then sets to rock  | *estimated* |
| cryo coolant | freezes water and blood, quenches slag and plasma, boils away on heat; chills creatures (half speed, 1.5 hp/s, 4 hp/s when wet)  | *estimated* |
| plasma | short-lived hot gas: lights fuel, melts ice, sublimes dry ice and methane ice, melts thin rock and plating; water and coolant quench it (steam); 14 hp/s  | *estimated* |
| slag | slag from thermite cools to basalt after 4 to 8 s, is not quenched by water, and burns only a few cells into rock or plating; level lava never cools; sand beside slag or plasma fuses to glass  | *estimated* |
| snow | powder that lies on the surface of an asteroid or comet on layer 1; melts to water near plasma or slag  | *estimated* |
| kind materials | each kind has its own rock, liquids, gases and deposits (`Themes` and `KindDeposits` in `Maps.cs`); e.g. derelict: metal, hydrazine, hydrogen, scrap; foundry: basalt, lava, ash; a plain asteroid rolls one of four looks per level: frost, refinery, bloom or molten  | *estimated* |
| map kinds | each level is one of ten kinds, any of them on any layer, never the same twice in a row: asteroid core, derelict station, mining outpost, hollow asteroid, reactor complex, freighter wreck, comet nucleus, biodome, crystal geode, foundry; stations and workings are straight halls joined by corridors, the rest is carved round  | *estimated* |
| kind vs layer | the kind is the place: rock, liquids, gases, fog and lamp colours, creature list; the layer is the difficulty: creatures unlocked, how many and how tough, buried radioactive ore (3 + 3 per layer) and thermite (4 + 2 per layer), loot tier, music tension, the Warden on layer 4 | *estimated* |
| layout | a 4×5 grid of cells; a random walk from the landing (top row) to the exit (bottom row) is the main path, 2 in 5 left, 2 in 5 right, 1 in 5 down; each cell off the path has a 55% chance per pass (3 passes) of becoming a side room joined to a neighbour, 30% of those get a second way in (a loop); the rest stays rock; a level with no walkable way to the exit is rebuilt (up to 6 tries) | *estimated* |
| structures | set pieces in `Structures` (`Maps.cs`); a required one claims a rock cell beside the path before side rooms grow, so every level has it; optional ones roll their chance; today: heart vault (required) | *estimated* |
| loot spread | the same number of creatures as nine rooms used to hold, spread over all rooms but the first; emitters and spells go to side rooms first | *estimated* |
| vault | each layer hides one sealed metal vault holding the heart cell, in its own cell beside the main path; a glass bar runs from the room to it, break the glass to get in; if its cell is taken (a hall or the hollow cave) a sealed crate in a room holds the heart instead  | *estimated* |
| exit marker | the HUD shows the exit gate (the core on layer 4), its distance and direction  | *estimated* |
| volatile ice | dry ice gives carbon dioxide (smothers flame), methane ice gives methane (burns with oxygen)  | *estimated* |
| lift gel | liquid that rises through gas and water and spreads under ceilings; lifts creatures with 52 m/s² upward  | *estimated* |
| radioactive ore | glows, hurts anything within about 1.3 m (up to 6 hp/s), thaws ice and boils coolant beside it  | *estimated* |
| pressure tanks | oxygen and cryo tanks burst into their contents when broken; hydrazine tanks still explode  | *estimated* |
| electricity | arcs follow water, other liquids, plasma and metal cell by cell; everything touching hurts (x1.5 when wet) and gas beside the path is lit  | *estimated* |
