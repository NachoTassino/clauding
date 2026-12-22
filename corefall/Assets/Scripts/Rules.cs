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
        public Stratum[] strata;                   // what is buried where; null: built from the theme (Planet.cs Palette)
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
                strata = new[] {
                    Row(Mat.Regolith, Lie.Skin,   0,    .5f,  8,  .5f, 0,    .9f),
                    Row(Mat.Snow,     Lie.Skin,   0,    .15f, 7,  .5f, 0,    .5f),
                    Row(Mat.Ice,      Lie.Mass,   0,    .35f, 22, .5f, 1.5f, 3.5f),
                    Row(Mat.Sand,     Lie.Pocket, .05f, .5f,  13, .7f, .7f,  1.6f),          // to dig under and bring down
                    Row(Mat.Water,    Lie.Pool,   .05f, .7f,  14, .8f, 1.4f, 2.8f),
                    Row(Mat.Oil,      Lie.Pool,   .35f, .8f,  22, .6f, 1.2f, 2),
                    Row(Mat.Methane,  Lie.Pocket, .1f,  .6f,  24, .5f, .7f,  1.2f),
                    Row(Mat.Lava,     Lie.Pocket, .6f,  .95f, 20, .5f, .9f,  1.8f),          // the lava pits are in the floors; these are buried ones
                    Row(Mat.Ore,      Lie.Vein,   .1f,  .95f, 12, .7f, .25f, .55f),          // shines: light in the dark
                    Row(Mat.Crystal,  Lie.Vein,   .1f,  .95f, 20, .6f, .2f,  .45f),
                    Row(Mat.Basalt,   Lie.Mass,   .7f,  1,    20, .5f, 1.5f, 4),
                },
            };
            // The brittle asteroid: an open one, burnt by volatile gases until its rock held heat but not force. Mostly ice, glass and rust
            // (they break at a touch, in chains); hard rock is rare and only near the core, so metal ledges and that rock are what to trust.
            // Only drifters: things that fly stay clear of what falls.
            ruleList[(int)MapKind.Brittle] = new Rules
            {
                fauna = new[] { EnemyType.Drifter }, deck = false, plug = Mat.Ice, bore = 2f, warp = 16,
                hardFrom = .7f, hardReach = .3f, hardAmount = .4f,
            };
        }
        return ruleList[(int)k];
    }
}
