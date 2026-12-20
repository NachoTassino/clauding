# Map generation research

**Why:** levels felt linear (a fixed zigzag of rooms joined in order) and not random. Researched 2026-12-20 from public sources plus the user's own Steam installs (read-only: Terraria.exe metadata, Noita `data.wak`). We take techniques only, never content.

## What each game does

| Game | Fixed part (always there) | Random part | Guarantee |
|---|---|---|---|
| **Noita** | Hand-painted biome map, 70×48 pixels, one pixel = one 512×512 chunk. Same main column every seed, with a hub between layers. 93 set pieces at absolute coordinates (`_pixel_scenes.xml`). | Each biome region filled with herringbone Wang tiles (2:1 bricks, corner-matched, hand-drawn PNGs). Marker colours in tiles call Lua spawn functions (enemies, weighted random set pieces, altars, chests). Per-seed biome modifiers. | Corner matching lines passages up; a pathfinder checks each biome and regenerates on failure. |
| **Terraria** | Relationships, not positions: one left/right roll puts jungle+desert on one side, snow+dungeon on the other; spawn at centre. | ~110 ordered passes: terrain → many random-walk carvers (`TileRunner`: blob size × steps) → paint biomes over caves → big structures → chests/ores → cleanup. Shipped `Configuration.json` gives counts as Min/Max scaled by world width or area (e.g. 35–40 cave houses). | Random spot → validity check → retry → looser fallback zone. A claimed-rectangle map (StructureMap) stops overlaps. Per-pass reseed. |
| **Spelunky** | 4×4 room grid, entrance top row, exit bottom row. | Random walk for the solution path (left/right 4/5, down 1/5; bounce at walls). Off-path cells become optional side rooms. Templates per room type, mirrored, with chunk slots and per-tile dice. | The path is built first, so the exit is always reachable. Pity rule for shops. |
| **Dead Cells** | Hand-made world map and per-biome concept graph. | Graph nodes filled with random hand-made rooms that match their exits. | Entrance, exit and special rooms placed first, filler after; monster budget per room. |
| **Brogue** | — | Rooms accreted onto a tree. | `addLoops`: turn a wall into a door when the two sides are more than 20 steps apart by path. Reward rooms go behind chokepoints. Lakes only where a flood fill still reaches everything. |
| **Unexplored** | Start, goal and a loop between them. | Graph rewrite rules add cycles, locks/keys, dead ends. | Two routes entrance→goal by construction. |
| **Starbound** | Per-layer weighted dungeon lists with count ranges. | Noise terrain; prefabs grow from an anchor via typed connectors; "fill with local block" markers blend them in. | Microdungeons only where ground/air anchors match. |

## Common recipe
1. Abstract layout first (grid, graph or layers), with the required pieces placed before the filler.
2. Fill with hand-made modules that have random slots and dice.
3. Add loops deliberately or by overlapping walkers.
4. Validate reachability on the final map; reroll the failed part.

## Proposal for Corefall (level is 64×88 m)
- **Phase 1 — layout (done 2026-12-20):** a 4×5 grid of ~16×17 m cells. Random walk from the landing cell (top) to the exit cell (bottom), biased sideways. Off-path cells become optional rooms, caves or pockets, never solid rock. Move the harness `Reach` check into generation and reroll on failure.
- **Phase 2 — anchors and loops:** required pieces first (landing, exit gate, the heart vault behind a chokepoint off the path, one signature structure per map kind), then filler. Brogue-style loop pass between cells far apart by path, often through breakable material so the player can choose to dig.
- **Phase 3 — variety:** room templates per kind with chunk slots and dice; natural kinds carved by random walkers inside cells; per-seed modifiers (flooded, depressurised, dark, low gravity).
