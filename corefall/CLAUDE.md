# Corefall: where things are

Unity 6000.7.1f1, 2D side-view space game inspired by Noita. Real path `C:\claudio-corefall\corefall`; `C:\claudiogames\app` is a junction to it. Git branch `corefall`, local only: the remote is public, do not push without the user's OK.

Everything is code: no art, sound or model files. Models are built in `Models.cs` and `Forge.cs`, sounds in `Sound.cs`, icons in `Icons.cs`. Docs: `README.md` (controls), `MECHANICS.md` (every number; update it when a rule changes), `mechanics.json` (older export of the same, not kept in sync), `CREDITS.md`, `MAPGEN-RESEARCH.md` (how other games generate maps, and the plan for ours).

## Source: `Assets/Scripts/` (all C#, one namespace-less project)

`Game` is one `partial class` spread over `Game.cs`, `Level.cs`, `Hud.cs` and `Models.cs`; `World` is one `partial class` over `World.cs` and `WorldView.cs`.

| File | What is in it |
|---|---|
| `World.cs` | The cell simulation. `enum Mat`, `Info[]` (colour, kind, density per material, same order as the enum), `Step()`, `Fall/Flow/Slide/Lift/Drift`, reactions (`Slag`, `Corrode`, `Chill`, `Hot`, `Ignite`, `Burn`, `Glow` = plasma, `Decay`, `Rupture`), `Conduct` (electricity), `Carve` (explosions/digging), `Throw/Fly/Flyers` (loose sand and liquid flung by a blast, flying under gravity until it lands back as cells), `Fill/Ball/WakeAll` (generation) |
| `WorldView.cs` | Draws the world: `BuildView`, `Survey` (cells to textures), `Shine` (glowing materials), `Paint` (per frame). Shader material palette `_MatCol[48]` is filled here |
| `Game.cs` | Main loop `Update/Tick`, `UpdatePlayer`, `Environment` (liquids, fire, plasma, cold, radiation, gel on bodies), `Hurt/Kill/Explode`, projectiles (`Fire/Advance/Impact/Splash/Shock`), enemy AI `UpdateEnemies`, camera `PlaceCamera` |
| `Level.cs` | `LoadLevel` (terrain, pockets, rooms, tanks, spawns), `LoadDeck` (safe deck), `Perks`, pickups (`AddPickup/UpdatePickups/Use`), particles and flashes `UpdateEffects` |
| `Planet.cs` | Every level is a planetoid (radius 100 m x `Game.Scale`; `--scale 0.5` for quick tests). Gravity pulls to the core (`World.radial`), the camera rolls so the core is down. Ground `ShapeGround`, rock `LayRock`, hard rock `LayHardRock` (`Mat.Bedrock`, durability 4: no starting tool breaks it), what is buried where by depth `Strata[]` and `LayStrata` (a row per material), rings of caves `Rings`, station gate `BuildGate`, hollow cavity `Cavity`, radial `FloorNear`, and the room frame `InRoom/Fw/Fc` (rooms are built facing the core, in quarter turns). Exit gate at the core; arrival gate (cyan, closes after 4 s) from layer 2 |
| `Rules.cs` | A map kind's identity as a table (`Rules`, `RulesOf`): which layer it may appear on, its creatures and how many, wake range, cave style, tunnel height, hill height, darkness, loot, pools, lava pits, strata. The build order is identity -> ground and rock -> rooms and tunnels -> strata -> hazards and set pieces -> creatures and loot; a kind with no row uses the defaults. The virgin asteroid (layer 1 only, never again) is the first row, the brittle asteroid (ice, glass and rust, only drifters, little bedrock and only near the core, metal ledges, a plug of ice in shortcuts) the second |
| `Caves.cs` | The cave toolkit, the reference for every kind: domain warping and ridged passages (read in `LayRock`, `Planet.cs`), worms `Worm` (noise-steered tunnels with a breathing radius), low uneven chambers `Chamber`, cellular smoothing and weathering `SmoothWalls`, `LavaPits`, loose heaps `Scatter`, the dug entrance `DugEntrance`, the brittle map's metal ledges and glass-capsule trap `Ledges`. Breaking is Noita's: `World.Carve` fires rays that pay each cell's `MatInfo.hp` (brittle matter 0.5, so it breaks twice as far; bedrock stops the ray), and fast landings and falling pieces crush brittle cells (`brittleOnly`) |
| `Maps.cs` | The ten map kinds (`MapKind`), any on any layer (`PickKind`): per-kind rock, liquids, gases, colours and creatures `Themes` (creatures are cut down by `EnemyType.minLayer` in `Fauna`), layout cells and random walk `Layout/Grid/Walk` (a town of halls under the landing for built kinds, rings of caves for all), set pieces `Structures` (flag `required` to make one appear in every level) with `BuildStructure/StructureFallback`, path check `Reachable`, halls `HallSize`, joins `Tunnel`, per-kind room contents `Furnish`, hollow cave `Cavity/Island`, `BuildCrate`. `LoadLevel` in `Level.cs` calls them; the kind is the place, the layer only the difficulty (which creatures are unlocked, how many, how tough, buried hazards, loot tier, music, the Warden). `Game.forceKind` builds one on purpose |
| `Magic.cs` | `Spell`, `Spells` table (every spell and its numbers), `Fx` flags, `Emitter` (wand: draw order, mana, delay, `Cast`, `Random`) |
| `Actors.cs` | `Controls`, `Actor` (movement and collision), `Player` (movement constants), `EnemyType` (all creature stats), `Enemy` |
| `Hud.cs` | `OnGUI` interface, inventory, `Under` (name under the cursor), material names `MatName`, debug panel `DebugPanel/DebugJump` (F1, toggled in `Game.ReadInput`) |
| `Models.cs` | Procedural 3D models: runner `BuildAstronaut`, creatures `Build*`, `BuildPickup`, scenery `BuildCraft/Beacon/Cable`, particles `Spark` |
| `Forge.cs` | Mesh toolkit the models use (box, loft, lathe, tube, skinned parts); everything it builds goes on `Pixels.Layer` |
| `Pixels.cs` | Draws all models pixelated: one art pixel per world cell (`Pixels.Cell`), on the rock's grid, with a 1 px outline (`Pixels.shader`). Light steps and colours of models are in `Thing.shader`, which uses the terrain's light map so models share the level's lamps and shadows |
| `Props.cs` | Level furniture drawn as character pictures. `Props` (barrels, crates, canisters, fuel tank, ore cart, drill rig, reactor cell): stamped into the world as cells via `Legend` (char -> `Mat`), so they break, spill and explode; `contents` fills `~`. `Decor` (wall panels, pipes, blast doors, creature eggs, stalactites): painted on `World` decor layer behind the cells, never in the way, colours from `DecorPalette` (rock and accent come from the level's theme). Each entry has `kinds`, `minLayer`, `weight`; `PlaceProps`/`PlaceDecor` put them in rooms |
| `Vfx.cs` | Pixel effects. `Recipes` (by name: muzzle, hit, hurt, death, kick, shock, explosion) are lists of `Emitter`s (count, speed, life, size in art pixels, spread, gravity, drag, light or matter, streak, colour ramp); `Play(name, at, dir, tint, scale)` fires one, `Cell` draws one pixel of thrown matter for a frame. Light particles add, matter is dithered solid; drawn on `Pixels.FxLayer` |
| `Rig.cs` | Skeleton animation `Rig`, `Limb`, `Spring`, and `Corpse` |
| `Icons.cs` | Spell, perk and status icons drawn from distance functions; add a drawing here for every new spell tag |
| `Sound.cs` | Synthesised effects and music; `Sound.Cast(spell)` picks a cast sound by `Fx` |
| `Look.cs` | Camera post effect (bloom, tone) |
| `Variety.cs` | Map phases 2 and 3 as tables: `Landmarks[]` (each kind's required set piece, built by `BuildLandmark`/`Vessel`; a row per kind, the heart vault is the other required structure), `Shortcut` (plugged second way between rooms the walk only joins the long way round), `PartsOf`/`Shape` (hall parts per kind), `Wander` (cave rooms carved by a walker), `Mods[]` (flooded, blackout, low gravity, tremors, each with its first layer; `forceMod` pins one) |
| `Physics.cs` | How matter moves (part of `World`). `Motions[]` table per material (viscosity, momentum kept, bounce, spray, cling, splash, heap slump): tune feel there. `Fall` (terminal speed, spray only off a body's sides, a cell that catches up with its own falling body rides along instead of landing, impact `Land`/`Drop`), `Streak` (an empty cell above a free-falling drop is drawn as that liquid, as far as it fell last step: used by `WorldView.Survey` and the lab), `Slide` (heap angle), `Pour` (per-cell sideways velocity `vx`: sloshing, thick liquids hesitate). Rigid pieces: `Supports` finds terrain cut loose after a removal (anything not connected to the border/Hull, over `AnchorSize` counts as anchored), `Detach` makes a `Chunk`, `Roll` moves it (gravity, contacts, friction), `Settle` stamps it back as cells, hard hits `Crumble` it into `Rubble`. `Game.UpdateChunks` draws chunks and crushes actors |
| `Lab.cs` | `--physics <png>`: small worlds (streams, slabs, heaps, falling terrain) drawn as frame strips; the self-test reuses `Lab.Basin/Heap/Slabfall` |
| `Harness.cs` | `--screenshot`, `--lineup <folder>` (every model in `Game.Lineup()` photographed close, side and three-quarter, plus all at play scale) and `--self-test`; `SelfTest` has one `Add(...)` per check (add a check for each new rule); the `maps` step builds every kind 4 times, checks a walkable path to the exit and that seeds differ, and writes `Logs/map-K-name.png`, `maps-overview.png` and `maps-variety.png` (one column per kind, four seeds) |
| `Temp.cs` | Empty on purpose |

Editor: `Assets/Editor/CraftBuild.cs` (`CraftBuild.Build`, makes `Assets/Scenes/Main.unity` and builds).

## Shaders: `Assets/Resources/`
`Terrain.shader` + `Terrain.cginc` (the world, flat: one pixel per cell, material texture by world position, lit top edges, dimmed wall behind; liquids and gas cell by cell; materials are looked up by the numeric `Mat` id, special cases for ids 1-9, 12-14, 17), `TerrainLight.shader` (light map), `TerrainMirror.shader` (reflections), `Drop.shader` (falling liquid), `Post.shader` (camera effect), `Thing.shader` (models: level light map, hard light steps, no Unity lights), `Pixels.shader` (lays the models' low-res picture over the world, 1 px outline), `Glow.shader` (projectiles, particles), `Text.shader`. Fonts in `Resources/Fonts/`.

## Not source
`Build/` built game (`Game.exe`, ignored by git). `Library/ Logs/ UserSettings/ shots/ ref/` ignored by git (`ref/moodboard` is the art reference). `Backup3D/` the earlier 3D version, its own copy of sources and build. `Logs/before-*` are manual snapshots of old source. `ProjectSettings/ Packages/` Unity config.

## Where to look for...
- A material or reaction: `World.cs` (`Mat`, `Info`, then the method named above). Its look: `WorldView.cs` `Shine`, `Terrain.shader`. Its effect on bodies: `Game.cs` `Environment`.
- A spell: `Magic.cs` `Spells` (numbers), `Game.cs` `Impact`/`Advance` (what it does in the world), `Icons.cs`, `Sound.cs` `Cast`.
- A creature: stats `Actors.cs` `EnemyType`, model `Models.cs`, behaviour `Game.cs` `UpdateEnemies`.
- Level layout and loot: `Level.cs` `LoadLevel`; per-layer room dressing `Dress`; the heart-cell vault `BuildVault` (placed through `Structures` in `Maps.cs`). Perks: `Level.cs` `Perks` and `Use`. Player movement numbers: `Actors.cs` `Player`.
- UI text and layout: `Hud.cs`.

## Build and test (no editor window; the Unity terms dialog blocks the GUI)
```
"C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe" -batchmode -nographics -quit -projectPath C:\claudio-corefall\corefall -executeMethod CraftBuild.Build -logFile Logs\build.log
Build\Game.exe --self-test Logs\selftest.json
```
Every step in the JSON should say `passed: true`. `CraftBuild.Build` rewrites `Assets/Scenes/Main.unity`; `git checkout` it if that is the only scene change. Commit before and after changes.
