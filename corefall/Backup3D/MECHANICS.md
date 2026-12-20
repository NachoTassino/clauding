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
| view | third person over the right shoulder  | *estimated* |
| field of view | 70 deg | *estimated* |
| mouse sensitivity (default) | 2 deg per count | *estimated* |
| camera distance | 3.4 m | *estimated* |

## controls

| name | value | source |
|---|---|---|
| move | WASD (A/D as in the original; W/S walk because the game is 3D)  | *estimated* |
| jet and jump | Space (the original uses W)  | *estimated* |
| crouch | hold C or Left Ctrl (the original uses S)  | *estimated* |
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
| Ember Spit / Acid Glob / Coolant Jet / Fuel Slick | 15 / 20 / 8 / 8 mana; leave fire, acid, water, oil  | *estimated* |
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
| Burning Trail | sets fire  | *estimated* |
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
| infighting | shots hurt other kinds of creature  | *estimated* |

## modes and scoring

| name | value | source |
|---|---|---|
| mode | one run: 4 layers, a safe deck between each, boss, Core Heart  | *estimated* |
| layer size | 32 x 44 x 32 m | *estimated* |
| safe deck | full heal and spell refill, 3 emitters and 3 spells for sale, pick 1 of 3 perks, rebuild emitters  | *estimated* |
| spell editing | only in safe decks, or with the Field Bench perk  | *estimated* |
| credits from a kill | 0.6 x creature hp, at least 5  | *estimated* |
| credits from ore | 5 per 0.5 m cube of ore | *estimated* |
| dropped credits vanish after | 15 s | *estimated* |
| timers | run time shown at the end; no time limit  | *estimated* |

## world

| name | value | source |
|---|---|---|
| block size | 0.25 m | *estimated* |
| material step | 0.033 s | *estimated* |
| blast strength | dirt 1, rock 2, metal 3, hull unbreakable  | *estimated* |
| reactions | lava+water=rock+steam; fire lights oil, fungus, fuel tanks; acid eats solids; water puts fire out; ice melts; sand and liquids fall  | *estimated* |
