using UnityEngine;

// What makes a kind of map itself, as a table the generator reads. The build runs in this order:
//   identity (the kind and its Rules) -> ground and rock (silhouette, caves) -> rooms and tunnels -> what is buried where (the rules'
//   strata) -> hazards and set pieces -> creatures and loot.
// A kind that has no row of its own uses the defaults, which are the behaviour every kind had before rules existed.
public partial class Game
{
    class Rules
    {
        public int onlyLayer = -1;                 // the one layer a kind may appear on (0-based); -1 any. Layer 1 is always the asteroid
        public EnemyType[] fauna;                  // null: the theme's creatures, cut down to what the layer has unlocked; else exactly these
        public int creatures = -1;                 // how many; -1: by layer and size
        public float wakeRange = 13;               // metres at which a creature that sees you wakes (they never start awake)
        public float passage;                      // > 0: natural caves are winding passages (ridges of noise of this half width), else blobs
        public float warp = 10;                    // metres noise pushes the lookup point before caves are read: no straight or round edges
        public float tunnel;                       // > 0: rooms and tunnels are worms of this half height (m); 0: halls and rounded blobs
        public float groundAmp = 7;                // height of the hills on the surface (m): the silhouette
        public float ambient = 1;                  // light with no lamp: the dark of the level
        public bool roomLamps = true;
        public int emittersMin = 2, emittersMax = 2;
        public bool looseSpells = true;
        public bool dugEntrance;                   // the landing has a way in somebody already dug
        public int radOre;                         // pockets of radioactive ore placed on purpose (a special find)
        public int lavaPits;                       // pits of lava sunk in the floors of side rooms
        public Mat[] pools;                        // what the pools in room floors hold, by room; null: the theme's liquids
        public Stratum[] strata;                   // what is buried where; null: the shared Strata table
        public float bore;                         // > 0: the tunnels between open rooms are worms of this half height (m) and the walls are smoothed and weathered
        public bool deck = true;                   // a wrecked deck plate and a room that still holds its air on every other floor
        public float hardFrom = .55f;              // bedrock boulders lie between this depth (0 ground, 1 goal line) and .9
        public float hardReach = .45f;             // bedrock veins reach up this far from the goal line, as a share of the depth
        public float hardAmount = .6f;             // how much bedrock there is, against the usual
        public Mat plug = Mat.Regolith;            // what fills a shortcut: whatever is easiest to break here
    }

    Rules rules = new Rules();                     // the current level's
    float wakeRange = 13;
    static Rules[] ruleList;

    static Rules RulesOf(MapKind k)
    {
        if (ruleList == null)                      // built on first use: static initialisers in a partial class run in no fixed order
        {
            ruleList = new Rules[System.Enum.GetValues(typeof(MapKind)).Length];
            for (int i = 0; i < ruleList.Length; i++) ruleList[i] = new Rules();
            // The virgin asteroid: always the first level, never again. The easy, quiet one that teaches the materials: low winding
            // passages in the dark, lit by what shines in the rock (crystal and ore, with a little radioactive ore as a find); a few
            // sleeping low-level creatures as an encounter; water, oil, sand, a pocket of methane and some lava pits to play with.
            ruleList[(int)MapKind.Asteroid] = new Rules
            {
                onlyLayer = 0,
                fauna = new[] { EnemyType.Mite, EnemyType.Drifter, EnemyType.Spitter }, creatures = 5, wakeRange = 6,
                passage = .05f, warp = 12, tunnel = 1.5f, groundAmp = 12, ambient = .5f, roomLamps = false, deck = false,
                emittersMin = 3, emittersMax = 5, looseSpells = false, dugEntrance = true, radOre = 2, lavaPits = 2,
                pools = new[] { Mat.Water, Mat.Oil },
                strata = new[] {
                    Row(Mat.Ice,      0,   .3f,  3,   .4f, .9f, vein: true),
                    Row(Mat.Regolith, 0,   .25f, 4,   .6f, 1.4f),
                    Row(Mat.Snow,     0,   .2f,  2,   .5f, 1.2f),
                    Row(Mat.Sand,     .05f, .5f, 6,   .6f, 1.6f),                           // powders to dig under and bring down
                    Row(Mat.Air,      .1f, .6f,  4,   .8f, 2.2f, source: Source.Liquid),   // water
                    Row(Mat.Oil,      .2f, .7f,  2.5f, .6f, 1.5f),
                    Row(Mat.Air,      .1f, .6f,  1.2f, .5f, 1.1f, source: Source.Gas2),    // a sealed pocket of methane
                    Row(Mat.Lava,     .55f, .95f, 1.2f, .9f, 1.8f),                        // the lava pits are in the floors; these are buried ones
                    Row(Mat.Ore,      .2f, .95f, 5,   .25f, .6f, vein: true),              // shines: light in the dark
                    Row(Mat.Crystal,  .1f, .95f, 2,   .2f, .5f),
                    Row(Mat.Basalt,   .7f, 1,    2,   1f, 2.2f),
                },
            };
            // The brittle asteroid: an open one, burnt by volatile gases until its rock held heat but not force. Mostly ice, glass and rust
            // (they break at a touch, in chains); hard rock is rare and only near the core, so metal ledges and that rock are what to trust.
            // Only drifters: things that fly stay clear of what falls.
            ruleList[(int)MapKind.Brittle] = new Rules
            {
                fauna = new[] { EnemyType.Drifter }, deck = false, plug = Mat.Ice, bore = 2f, warp = 16,
                hardFrom = .7f, hardReach = .3f, hardAmount = .4f,
                strata = new[] {
                    Row(Mat.Glass,   0,    1,    4,   .5f, 1.4f),                             // lumps of glass and rust in the ice
                    Row(Mat.Rust,    .1f,  1,    3,   .5f, 1.3f),
                    Row(Mat.Air,     .1f,  .7f,  3,   .8f, 2f,   source: Source.Gas),         // methane sealed in the ice
                    Row(Mat.Air,     .3f,  .9f,  2,   .6f, 1.5f, source: Source.Gas2),        // hydrogen
                    Row(Mat.Air,     .1f,  .6f,  3,   .8f, 2f,   source: Source.Liquid),      // water that thaws out
                    Row(Mat.Oil,     .2f,  .8f,  1.5f, .6f, 1.4f),
                    Row(Mat.Sand,    .05f, .5f,  3,   .6f, 1.4f),
                    Row(Mat.Ore,     .2f,  .95f, 4,   .25f, .6f, vein: true),
                    Row(Mat.Crystal, .3f,  1,    2,   .2f, .5f),
                    Row(Mat.RadOre,  .6f,  1,    .4f, .3f, .6f, vein: true, perLayer: .4f),
                    Row(Mat.Lava,    .8f,  .97f, 1.5f, 1f, 2f),
                },
            };
        }
        return ruleList[(int)k];
    }
}
