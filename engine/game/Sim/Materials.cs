// Every material is one row of the table. Numbers marked (Noita) come from Noita's materials.xml.
// The files in Sim/ use nothing of the engine, so the simulation can be tested and moved on its own.
namespace Core
{
    public enum Mat : byte { Air, Rock, Sand, Water, Oil, Actor, Wood, Lava, Fire, Smoke, Steam, Acid, Fumes, Gunpowder, Ice, Metal, Molten, Filings,
        Glass, Crystal, MoltenGlass, Mercury, Spark, Magnet,
        Freezing, Cement, Brine, Salt, Sodium, Frost,
        Coal, Thermite, Oxygen, Heavy, AcidVapour,
        Molecular,
        // terrain, what it crumbles into and other powders, molten metals, and energies
        Dirt, Clay, Granite, Marble, Obsidian, Gold, Silver, Copper, Diamond, Uranium,
        Soil, Gravel, Ash, Snow, Sulphur, Phosphorus, GoldDust, SilverDust, CopperDust, DiamondDust,
        MoltenGold, MoltenSilver, MoltenCopper, Plasma, Radiation,
        // more metals and what comes of mixing them molten: see Alloy
        Tin, Zinc, Lead, Nickel, Bronze, Brass, RoseGold, Sterling, Electrum, Cupronickel, Solder, Steel,
        TinDust, ZincDust, LeadDust, NickelDust, BronzeDust, BrassDust, RoseGoldDust, SterlingDust, ElectrumDust, CupronickelDust, SolderDust, SteelDust,
        MoltenTin, MoltenZinc, MoltenLead, MoltenNickel, MoltenBronze, MoltenBrass, MoltenRoseGold, MoltenSterling, MoltenElectrum, MoltenCupronickel, MoltenSolder, MoltenSteel,
        Alloy, Slag, SlagDust,
        // what grows in the dark
        Fungus, FungusDust, FungusGas,
        // what the structures are built of and grown over with
        Resin, Plating, Concrete, Rusted, Tile, Hewn, Glazed, Sill,
        // what comes out of who is hurt
        Blood,
        // force that stands: only gases go through it
        Barrier,
        // what the leviathan sheds: it comes down slowly, and where it lands mushrooms grow
        Pollen,
        // the four kinds of place that come after the first level (see CLASES.md, and Kinds.cs): stones of the abyss, of flesh, of the ancients and of the nests, and what pours in each
        EyeBasalt, Lightless, Folded, Singing, VoidGlass, StarIron, LivingRock, Muscle, Bone, Fat, Cartilage, Skin, Temple, Sacred, Rune, Procession, Jade, Hover, Hatchery, Chitin, Mud, Silk, Nacre, Guano,
        Ichor, Void, LiquidLight, Veil, Lymph, Bile, Tallow, OldBlood, Marrow, Gastric, Holy, LiveGold, Ink, Votive, SlowAmber, Brood, Moult, Hemolymph, Spit, Pheromone, Venom,
        GoldSet }

    public enum Kind : byte { Empty, Static, Powder, Liquid, Gas, Energy }

    public readonly struct Material
    {
        public readonly string name; public readonly Kind kind;
        // the weight of one cell (Noita). Gravity pulls everything alike: what the weight changes is what sinks into what,
        // how hard a landing shoves a liquid, and how far something dives into one
        public readonly float density;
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
        public static Mat Rubble(Mat m) => m is Mat.Gold or Mat.Ice ? All[(int)m].loosens : Mat.Air;
        public readonly Mat fizzes;         // the gas that comes off when acid eats it

        Material(string name, Kind kind, float density, int flow, float viscosity, float cohesion, uint color, int grain, int burns = 0, float catching = 0,
            int harm = 0, int alight = 25, float eaten = 0, float stands = 1, Mat loosens = Mat.Air, float snaps = 0, int resists = 0, byte lasts = 10, byte life = 0, byte spread = 0, float hides = -1, uint shines = 0, int tough = 0,
            Mat melts = Mat.Air, int melting = 1, float ease = 1, Mat sets = Mat.Air, Mat quenched = Mat.Air, Mat fizzes = Mat.Fumes, bool magnetic = false, bool mirror = false, float warms = -1)
        {
            this.burns = burns; this.catching = catching; this.melts = melts; this.melting = melting; this.ease = ease; this.sets = sets; this.quenched = quenched; this.fizzes = fizzes; this.magnetic = magnetic; this.mirror = mirror;
            this.warms = warms >= 0 ? warms : kind == Kind.Static ? .1f : kind == Kind.Powder ? .06f : 0;
            this.name = name; this.kind = kind; this.density = density; this.flow = flow;
            this.viscosity = viscosity; this.cohesion = cohesion; this.color = color; this.grain = grain;
            this.harm = harm; this.alight = alight; this.eaten = eaten; this.stands = stands; this.loosens = loosens; this.snaps = snaps; this.resists = resists; this.lasts = lasts;
            this.life = life; this.spread = spread; this.shines = shines; this.tough = tough;
            this.hides = hides >= 0 ? hides : kind == Kind.Liquid ? .58f : kind == Kind.Powder ? 1 : kind == Kind.Gas ? .7f : 0;
        }

        public static readonly Material[] All =
        {
            //           name     kind          weight flow  visc  cohesion  colour    grain
            new Material("aire",   Kind.Empty,   0,     0,    0,    0,        0x0d0e10, 0),
            new Material("piedra",  Kind.Static,  10,    0,    0,    0,        0x5a5563, 22, eaten: .006f, loosens: Mat.Sand, tough: 10, melts: Mat.Lava, melting: 3, ease: .3f),
            new Material("arena",  Kind.Powder,  6,     0,    0,    0,        0xc9a86a, 26, eaten: .02f, melts: Mat.MoltenGlass, melting: 2, ease: .5f),
            new Material("agua", Kind.Liquid,  4,     8,    .06f, .15f,     0x2f4f4a, 2, eaten: .06f, resists: 5, hides: .52f),
            new Material("aceite",   Kind.Liquid,  1,     3,    .3f,  .35f,     0x8c7226, 2, 60, .6f, hides: .8f),
            new Material("jugador",Kind.Static,  3,     0,    0,    0,        0xf2efe6, 0),     // the cells the player stands on: see Player
            new Material("madera",  Kind.Static,  2.5f,  0,    0,    0,        0xa26b35, 30, 200, .25f, eaten: .03f, warms: 0.02f),    // lighter than water, like ice: as an object it floats
            new Material("lava",  Kind.Liquid,  6,     7,    .6f,  .05f,      0xf2681c, 70, harm: 100, hides: .88f, shines: 0xb8400f),
            new Material("fuego",  Kind.Energy,    0,     0,    0,    0,        0xffa526, 120, harm: 25, life: 12, spread: 24, shines: 0xffb450),
            new Material("humo", Kind.Gas,     0,     0,    0,    0,        0x2c2b2b, 12, life: 50, spread: 70),
            new Material("vapor", Kind.Gas,     0,     0,    0,    0,        0x7f8a8d, 14, life: 110, spread: 100),
            new Material("ácido",  Kind.Liquid,  2.9f,  6,    .1f,  .1f,      0x8fee0a, 4, harm: 35, resists: 3, lasts: 18, hides: .36f),
            new Material("gas inflamable",   Kind.Gas,     0,     0,    0,    0,        0x59602c, 16,  0,   1, life: 200, spread: 56),      // flammable
            new Material("pólvora", Kind.Powder, 7,  0,    0,    0,        0x77716a, 70,  0,   1, eaten: .02f),
            new Material("hielo",   Kind.Static,  3.6f,     0,    0,    0,        0xaadcf2, 18, eaten: .006f, loosens: Mat.Water, snaps: 17, warms: 0.1f),
            new Material("metal", Kind.Static,  8,     0,    0,    0,        0x93a3b5, 10, eaten: .03f, stands: .25f, loosens: Mat.Filings, resists: 1, lasts: 138, tough: 12, melts: Mat.Molten, magnetic: true, warms: 0.5f),
            new Material("metal derretido", Kind.Liquid, 5, 5,  .5f,  .2f,      0xffc476, 6, harm: 100, resists: 1, lasts: 138, life: 150, spread: 100, hides: .88f, shines: 0x693a18, sets: Mat.Metal, quenched: Mat.Filings, warms: .6f),
            new Material("arena de metal", Kind.Powder, 8, 0,    0,    0,        0x7d8b9a, 48, eaten: .03f, resists: 1, lasts: 138, melts: Mat.Molten, magnetic: true, warms: .25f),
            new Material("vidrio", Kind.Static,  6,     0,    0,    0,        0x86b8b0, 14, loosens: Mat.Sand, snaps: 7, tough: 10, melts: Mat.MoltenGlass, warms: 0.08f),      // no acid touches it, and it does not conduct
            new Material("cristal de energía", Kind.Static, 5, 0, 0, 0,       0x5b4a9c, 34, tough: 15, warms: 0.2f),      // fills with electricity, then lets it all go
            new Material("vidrio derretido", Kind.Liquid, 5, 3, .7f, .2f,     0xf59a5a, 5, harm: 100, life: 150, spread: 100, hides: .88f, shines: 0x552c14, sets: Mat.Glass, quenched: Mat.Sand, warms: .6f),
            new Material("mercurio", Kind.Liquid, 13,   8,    .03f, .3f,      0xc3c8d2, 44, resists: 1, lasts: 138, hides: .88f),      // the heaviest there is: metal and rock float on it
            new Material("electricidad", Kind.Energy, 0, 0,   0,    0,        0x9fd8ff, 110, harm: 40, life: 12, spread: 14, shines: 0x5a9cc0),
            new Material("magnetismo", Kind.Energy, 0,  0,    0,    0,        0xb44ad8, 90, life: 20, spread: 30, shines: 0x54206a),
            new Material("líquido congelante", Kind.Liquid, 3, 8, .05f, .1f,  0x14cdf2, 3, hides: .34f),
            new Material("cemento", Kind.Liquid, 6,     3,    .5f,  .2f,      0x8f8d86, 4, eaten: .02f, life: 236, spread: 20, hides: .88f),      // sets into rock
            new Material("salmuera", Kind.Liquid, 4.2f, 8,    .06f, .15f,     0x4a6a5f, 2, eaten: .06f, resists: 2, lasts: 48, hides: .56f),      // water with salt in it: a little heavier, and it does not freeze
            new Material("sal",    Kind.Powder,  5,     0,    0,    0,        0xe9e4dc, 26, eaten: .02f, hides: .75f),
            new Material("sodio",  Kind.Powder,  3.8f,  0,    0,    0,        0xc9bfa0, 60),      // lies quiet, dry or in oil; goes off in water
            new Material("frío",   Kind.Energy,  0,     0,    0,    0,        0xd4f4ff, 70, life: 120, spread: 80),
            new Material("carbón", Kind.Static,  6,     0,    0,    0,        0x37323c, 24, 250, .04f, eaten: .02f, tough: 10),      // slow to catch, and burns for long: see Burn
            new Material("termita", Kind.Powder, 7,     0,    0,    0,        0x9c5a48, 50, 100, .3f, eaten: .02f, alight: 80),       // melts metal, needs no air, and water does not put it out
            new Material("oxígeno", Kind.Gas,    0,     0,    0,    0,        0x3a5266, 14, life: 200, spread: 56),
            new Material("gas pesado", Kind.Gas, 0,     0,    0,    0,        0x3b342b, 12, life: 200, spread: 56),                 // sinks, and smothers fire
            new Material("vapor ácido", Kind.Gas, 0,    0,    0,    0,        0x6c7a35, 18, harm: 15, life: 110, spread: 100),
            new Material("ácido molecular", Kind.Liquid, 4.5f, 4, .4f, .3f,        0xdcd416, 4, harm: 80, resists: 3, lasts: 18, hides: .38f),      // eats faster than acid; hot, it gives off acid vapour

            new Material("tierra", Kind.Static,  4.8f,  0,    0,    0,        0x5d4030, 22, eaten: .03f, loosens: Mat.Soil, warms: 0.04f),      // any shot digs it
            new Material("arcilla", Kind.Static, 5.2f,  0,    0,    0,        0x9a5f45, 14, eaten: .002f, loosens: Mat.Soil, tough: 6, warms: 0.06f),      // fire bakes it into stone; acid hardly bites it
            new Material("granito", Kind.Static, 11,    0,    0,    0,        0x7f7478, 26, eaten: .002f, stands: .85f, loosens: Mat.Gravel, tough: 13, melts: Mat.Lava, melting: 3, ease: .15f, warms: 0.16f),
            new Material("mármol", Kind.Static,  7,     0,    0,    0,        0xd3d0cc, 14, eaten: .05f, loosens: Mat.Gravel, snaps: 19, tough: 9, melts: Mat.Lava, melting: 3, ease: .3f, fizzes: Mat.Heavy, warms: 0.16f),      // with acid it froths, and what comes off smothers fire
            new Material("obsidiana", Kind.Static, 6.5f, 0,   0,    0,        0x1c1826, 12, loosens: Mat.Gravel, snaps: 9, tough: 11, melts: Mat.Lava, melting: 2, ease: .3f, warms: 0.12f),      // hard to dig, easy to crack; no acid touches it
            new Material("oro",    Kind.Static,  15,    0,    0,    0,        0xe0a92e, 16, stands: .8f, loosens: Mat.GoldDust, resists: 1, lasts: 138, tough: 8, melts: Mat.MoltenGold, warms: 0.9f),      // soft, and no acid touches it
            new Material("plata",  Kind.Static,  9.5f,  0,    0,    0,        0xc6ccd6, 14, eaten: .015f, stands: .4f, loosens: Mat.SilverDust, resists: 1, lasts: 200, tough: 9, melts: Mat.MoltenSilver, mirror: true, warms: 1),      // a mirror for lasers
            new Material("cobre",  Kind.Static,  8.6f,  0,    0,    0,        0xb8663a, 14, eaten: .04f, stands: .35f, loosens: Mat.CopperDust, resists: 1, lasts: 90, tough: 10, melts: Mat.MoltenCopper, warms: 1),      // electrified, it makes magnetism
            new Material("diamante", Kind.Static, 4.6f, 0,    0,    0,        0xa8e4ee, 14, stands: .15f, loosens: Mat.DiamondDust, tough: 16, melts: Mat.Coal, melting: 3, ease: .1f, warms: 1),      // nothing digs it; radiation makes it shine
            new Material("uranio", Kind.Static,  12,    0,    0,    0,        0x4d6a34, 18, eaten: .01f, tough: 11, harm: 10, shines: 0x0c1906, warms: 0.3f),      // gives off radiation, and too much of it sets it off

            new Material("tierra suelta", Kind.Powder, 5, 0,  0,    0,        0x6a4a36, 34, eaten: .03f),      // in water it packs into earth
            new Material("grava",  Kind.Powder,  7,     0,    0,    0,        0x837c84, 60, eaten: .004f, melts: Mat.Lava, melting: 3, ease: .3f),
            new Material("ceniza", Kind.Powder,  1.6f,  0,    0,    0,        0x8d8884, 40),      // undoes acid
            new Material("nieve",  Kind.Powder,  2,     0,    0,    0,        0xe8f0f6, 16, eaten: .05f, hides: .8f),
            new Material("azufre", Kind.Powder,  4.6f,  0,    0,    0,        0xd8c330, 40, 70, .35f, alight: 30),      // its smoke is acid
            new Material("fósforo", Kind.Powder, 5.2f,  0,    0,    0,        0xdcd8b4, 24, 60, 1, alight: 40, eaten: .02f),      // catches fire by itself in the air; under water it keeps
            new Material("polvo de oro", Kind.Powder, 14, 0,  0,    0,        0xd89c28, 50, resists: 1, lasts: 138, melts: Mat.MoltenGold, warms: .25f),
            new Material("polvo de plata", Kind.Powder, 9, 0, 0,    0,        0xb4bbc6, 50, eaten: .015f, resists: 1, lasts: 200, melts: Mat.MoltenSilver, warms: .25f),
            new Material("polvo de cobre", Kind.Powder, 8.2f, 0, 0, 0,        0xa85c34, 50, eaten: .04f, resists: 1, lasts: 90, melts: Mat.MoltenCopper, warms: .25f),
            new Material("polvo de diamante", Kind.Powder, 4.4f, 0, 0, 0,     0xb4e2ec, 60, melts: Mat.Ash, melting: 3, ease: .5f),

            new Material("oro derretido", Kind.Liquid, 14, 6, .3f,  .25f,     0xffcf4a, 6, harm: 100, resists: 1, lasts: 138, life: 150, spread: 100, hides: .88f, shines: 0x694414, sets: Mat.Gold, quenched: Mat.GoldDust, warms: .6f),
            new Material("plata derretida", Kind.Liquid, 9, 6, .3f, .25f,     0xffe6d8, 6, harm: 100, resists: 1, lasts: 200, life: 150, spread: 100, hides: .88f, shines: 0x604335, sets: Mat.Silver, quenched: Mat.SilverDust, warms: .6f),
            new Material("cobre derretido", Kind.Liquid, 8, 5, .4f, .25f,     0xff8a4a, 6, harm: 100, resists: 1, lasts: 90, life: 150, spread: 100, hides: .88f, shines: 0x652912, sets: Mat.Copper, quenched: Mat.CopperDust, warms: .6f),
            new Material("plasma", Kind.Energy,  0,     0,    0,    0,        0xe07cff, 120, harm: 120, life: 24, spread: 24, shines: 0x8f42b8),      // the hottest there is: it melts stone
            new Material("radiación", Kind.Energy, 0,   0,    0,    0,        0x9dff4a, 70, harm: 30, life: 16, spread: 14, shines: 0x31661a),      // goes straight on, and through what is not metal

            new Material("estaño", Kind.Static, 7.3f, 0, 0, 0, 0xc9cdc9, 14, eaten: 0.03f, stands: 0.55f, loosens: Mat.TinDust, resists: 2, lasts: 60, tough: 6, melts: Mat.MoltenTin, melting: 0, warms: 0.5f),      // any flame melts it
            new Material("zinc", Kind.Static, 7.1f, 0, 0, 0, 0x9fb0ba, 14, eaten: 0.08f, stands: 0.5f, loosens: Mat.ZincDust, resists: 2, lasts: 60, tough: 8, melts: Mat.MoltenZinc, melting: 0, warms: 0.7f),      // acid is quick with it
            new Material("plomo", Kind.Static, 11.5f, 0, 0, 0, 0x5d6370, 14, eaten: 0.004f, stands: 0.6f, loosens: Mat.LeadDust, resists: 3, lasts: 40, tough: 5, melts: Mat.MoltenLead, melting: 0, warms: 0.35f),      // soft and heavy; any flame melts it
            new Material("níquel", Kind.Static, 8.8f, 0, 0, 0, 0xb9b39c, 14, eaten: 0.01f, stands: 0.3f, loosens: Mat.NickelDust, resists: 1, lasts: 110, tough: 12, melts: Mat.MoltenNickel, melting: 1, magnetic: true, warms: 0.6f),      // a magnet pulls it
            new Material("bronce", Kind.Static, 8.7f, 0, 0, 0, 0xa9772f, 14, eaten: 0.006f, stands: 0.25f, loosens: Mat.BronzeDust, resists: 1, lasts: 90, tough: 13, melts: Mat.MoltenBronze, melting: 1, warms: 0.6f),      // copper with an eighth of tin: harder than either
            new Material("latón", Kind.Static, 8.5f, 0, 0, 0, 0xd2b04c, 14, eaten: 0.02f, stands: 0.35f, loosens: Mat.BrassDust, resists: 1, lasts: 100, tough: 11, melts: Mat.MoltenBrass, melting: 1, warms: 0.7f),      // copper with a third of zinc
            new Material("oro rosa", Kind.Static, 13.6f, 0, 0, 0, 0xdf9a7c, 14, stands: 0.45f, loosens: Mat.RoseGoldDust, resists: 1, lasts: 130, tough: 10, melts: Mat.MoltenRoseGold, melting: 1, warms: 0.8f),      // gold with a quarter of copper
            new Material("plata esterlina", Kind.Static, 9.6f, 0, 0, 0, 0xd6dae2, 14, eaten: 0.01f, stands: 0.35f, loosens: Mat.SterlingDust, resists: 1, lasts: 200, tough: 11, melts: Mat.MoltenSterling, melting: 1, mirror: true, warms: 1),      // silver with a little copper: a mirror as it is, and harder
            new Material("electro", Kind.Static, 12.5f, 0, 0, 0, 0xe2d58c, 14, eaten: 0.002f, stands: 0.45f, loosens: Mat.ElectrumDust, resists: 1, lasts: 250, tough: 9, melts: Mat.MoltenElectrum, melting: 1, mirror: true, warms: 0.9f),      // gold and silver: nothing keeps a charge longer, and a mirror too
            new Material("cuproníquel", Kind.Static, 8.75f, 0, 0, 0, 0xb4aaa0, 14, stands: 0.3f, loosens: Mat.CupronickelDust, resists: 1, lasts: 100, tough: 12, melts: Mat.MoltenCupronickel, melting: 1, warms: 0.4f),      // copper with a quarter of nickel: no acid touches it
            new Material("soldadura", Kind.Static, 8.9f, 0, 0, 0, 0xa0a6ac, 14, eaten: 0.01f, stands: 0.55f, loosens: Mat.SolderDust, resists: 2, lasts: 60, tough: 6, melts: Mat.MoltenSolder, melting: 0, warms: 0.45f),      // tin and lead: the first to melt
            new Material("acero", Kind.Static, 8.1f, 0, 0, 0, 0x7d8894, 14, eaten: 0.008f, stands: 0.12f, loosens: Mat.SteelDust, resists: 1, lasts: 138, tough: 14, melts: Mat.MoltenSteel, melting: 2, magnetic: true, warms: 0.55f),      // iron with a breath of coal: as hard as obsidian, and it does not crack
            new Material("polvo de estaño", Kind.Powder, 7, 0, 0, 0, 0xb6bab6, 50, eaten: 0.03f, resists: 2, lasts: 60, melts: Mat.MoltenTin, melting: 0, warms: .25f),
            new Material("polvo de zinc", Kind.Powder, 6.8f, 0, 0, 0, 0x8fa0aa, 50, eaten: 0.08f, resists: 2, lasts: 60, melts: Mat.MoltenZinc, melting: 0, warms: .25f),
            new Material("polvo de plomo", Kind.Powder, 11, 0, 0, 0, 0x565c68, 50, eaten: 0.004f, resists: 3, lasts: 40, melts: Mat.MoltenLead, melting: 0, warms: .25f),
            new Material("polvo de níquel", Kind.Powder, 8.4f, 0, 0, 0, 0xa8a28c, 50, eaten: 0.01f, resists: 1, lasts: 110, melts: Mat.MoltenNickel, melting: 1, magnetic: true, warms: .25f),
            new Material("polvo de bronce", Kind.Powder, 8.4f, 0, 0, 0, 0x976a2a, 50, eaten: 0.006f, resists: 1, lasts: 90, melts: Mat.MoltenBronze, melting: 1, warms: .25f),
            new Material("polvo de latón", Kind.Powder, 8.2f, 0, 0, 0, 0xbd9d42, 50, eaten: 0.02f, resists: 1, lasts: 100, melts: Mat.MoltenBrass, melting: 1, warms: .25f),
            new Material("polvo de oro rosa", Kind.Powder, 12.5f, 0, 0, 0, 0xcc8a6e, 50, resists: 1, lasts: 130, melts: Mat.MoltenRoseGold, melting: 1, warms: .25f),
            new Material("polvo de plata esterlina", Kind.Powder, 9.2f, 0, 0, 0, 0xc2c7d0, 50, eaten: 0.01f, resists: 1, lasts: 200, melts: Mat.MoltenSterling, melting: 1, warms: .25f),
            new Material("polvo de electro", Kind.Powder, 12, 0, 0, 0, 0xcfc27c, 50, eaten: 0.002f, resists: 1, lasts: 250, melts: Mat.MoltenElectrum, melting: 1, warms: .25f),
            new Material("polvo de cuproníquel", Kind.Powder, 8.4f, 0, 0, 0, 0xa29990, 50, resists: 1, lasts: 100, melts: Mat.MoltenCupronickel, melting: 1, warms: .25f),
            new Material("polvo de soldadura", Kind.Powder, 8.5f, 0, 0, 0, 0x90969c, 50, eaten: 0.01f, resists: 2, lasts: 60, melts: Mat.MoltenSolder, melting: 0, warms: .25f),
            new Material("polvo de acero", Kind.Powder, 7.8f, 0, 0, 0, 0x6c7682, 50, eaten: 0.008f, resists: 1, lasts: 138, melts: Mat.MoltenSteel, melting: 2, magnetic: true, warms: .25f),
            new Material("estaño derretido", Kind.Liquid, 6.86f, 5, .3f, .25f, 0xe9e4da, 6, harm: 100, resists: 2, lasts: 60, life: 150, spread: 100, hides: .88f, shines: 0x5c4839, sets: Mat.Tin, quenched: Mat.TinDust, warms: .6f),
            new Material("zinc derretido", Kind.Liquid, 6.67f, 5, .3f, .25f, 0xd8dee0, 6, harm: 100, resists: 2, lasts: 60, life: 150, spread: 100, hides: .88f, shines: 0x584438, sets: Mat.Zinc, quenched: Mat.ZincDust, warms: .6f),
            new Material("plomo derretido", Kind.Liquid, 10.81f, 5, .3f, .25f, 0xa9a6a8, 6, harm: 100, resists: 3, lasts: 40, life: 150, spread: 100, hides: .88f, shines: 0x493022, sets: Mat.Lead, quenched: Mat.LeadDust, warms: .6f),
            new Material("níquel derretido", Kind.Liquid, 8.27f, 5, .3f, .25f, 0xffd890, 6, harm: 100, resists: 1, lasts: 110, life: 150, spread: 100, hides: .88f, shines: 0x653d1e, sets: Mat.Nickel, quenched: Mat.NickelDust, warms: .6f),
            new Material("bronce derretido", Kind.Liquid, 8.18f, 5, .3f, .25f, 0xffb050, 6, harm: 100, resists: 1, lasts: 90, life: 150, spread: 100, hides: .88f, shines: 0x653816, sets: Mat.Bronze, quenched: Mat.BronzeDust, warms: .6f),
            new Material("latón derretido", Kind.Liquid, 7.99f, 5, .3f, .25f, 0xffd66a, 6, harm: 100, resists: 1, lasts: 100, life: 150, spread: 100, hides: .88f, shines: 0x653f19, sets: Mat.Brass, quenched: Mat.BrassDust, warms: .6f),
            new Material("oro rosa derretido", Kind.Liquid, 12.22f, 5, .3f, .25f, 0xffb48a, 6, harm: 100, resists: 1, lasts: 130, life: 150, spread: 100, hides: .88f, shines: 0x603424, sets: Mat.RoseGold, quenched: Mat.RoseGoldDust, warms: .6f),
            new Material("plata esterlina derretida", Kind.Liquid, 9.02f, 5, .3f, .25f, 0xffeadc, 6, harm: 100, resists: 1, lasts: 200, life: 150, spread: 100, hides: .88f, shines: 0x604437, sets: Mat.Sterling, quenched: Mat.SterlingDust, warms: .6f),
            new Material("electro derretido", Kind.Liquid, 11.75f, 5, .3f, .25f, 0xfff0a8, 6, harm: 100, resists: 1, lasts: 250, life: 150, spread: 100, hides: .88f, shines: 0x634d27, sets: Mat.Electrum, quenched: Mat.ElectrumDust, warms: .6f),
            new Material("cuproníquel derretido", Kind.Liquid, 8.22f, 5, .3f, .25f, 0xffc8a0, 6, harm: 100, resists: 1, lasts: 100, life: 150, spread: 100, hides: .88f, shines: 0x603823, sets: Mat.Cupronickel, quenched: Mat.CupronickelDust, warms: .6f),
            new Material("soldadura derretida", Kind.Liquid, 8.37f, 5, .3f, .25f, 0xd8d4d2, 6, harm: 100, resists: 2, lasts: 60, life: 150, spread: 100, hides: .88f, shines: 0x523a2c, sets: Mat.Solder, quenched: Mat.SolderDust, warms: .6f),
            new Material("acero derretido", Kind.Liquid, 7.61f, 5, .3f, .25f, 0xffd08a, 6, harm: 100, resists: 1, lasts: 138, life: 150, spread: 100, hides: .88f, shines: 0x693f1e, sets: Mat.Steel, quenched: Mat.SteelDust, warms: .6f),
            // any metals together: see Alloy
            new Material("aleación", Kind.Liquid, 9, 5, .3f, .25f,          0xffa860, 6, harm: 100, resists: 2, lasts: 60, hides: .88f, shines: 0x5c391f, sets: Mat.Slag, quenched: Mat.SlagDust, warms: .6f),
            new Material("escoria", Kind.Static, 7.5f, 0, 0, 0,             0x4a4038, 18, eaten: .1f, loosens: Mat.SlagDust, snaps: 10, resists: 4, tough: 8, melts: Mat.Alloy, warms: 0.25f),
            new Material("polvo de escoria", Kind.Powder, 7.2f, 0, 0, 0,    0x453b34, 44, eaten: .1f, resists: 4, melts: Mat.Alloy, warms: .25f),

            // for now it is as wood in everything, but for what comes off as it burns (see Burn)
            new Material("hongo", Kind.Static, 2.5f, 0, 0, 0,               0x5b5246, 26, 200, .25f, eaten: .03f, loosens: Mat.FungusDust, warms: 0.02f),
            new Material("polvo de hongo", Kind.Powder, 2.2f, 0, 0, 0,      0x6f654f, 44, 70, .3f, eaten: .03f, warms: 0.02f),
            new Material("gas fungi", Kind.Gas, 0, 0, 0, 0,                 0x46574a, 14, life: 200, spread: 56),

            new Material("costra", Kind.Static, 3.4f, 0, 0, 0,              0x7b4a30, 24, 160, .12f, eaten: .04f, loosens: Mat.FungusDust, tough: 5, warms: 0.03f),      // what the mites cover the rock with: it burns, and any shot goes through it
            new Material("chapa", Kind.Static, 7.8f, 0, 0, 0,               0x4a6078, 14, eaten: .02f, stands: .22f, loosens: Mat.Filings, resists: 1, lasts: 138, tough: 12, melts: Mat.Molten, magnetic: true, warms: 0.5f),      // the Company's: metal, painted
            new Material("hormigón", Kind.Static, 9, 0, 0, 0,               0x6b716d, 18, eaten: .0006f, stands: .7f, loosens: Mat.Gravel, tough: 12, melts: Mat.Lava, melting: 3, ease: .2f, warms: 0.08f),
            new Material("chapa oxidada", Kind.Static, 7.2f, 0, 0, 0,       0x925838, 22, eaten: .06f, stands: .5f, loosens: Mat.Filings, resists: 3, lasts: 60, tough: 9, melts: Mat.Molten, magnetic: true, warms: 0.35f),      // years of damp: it gives sooner than metal
            new Material("azulejo", Kind.Static, 6.4f, 0, 0, 0,             0x98a8a2, 16, eaten: .001f, loosens: Mat.Gravel, tough: 9, melts: Mat.Lava, melting: 3, ease: .3f, warms: 0.06f),
            new Material("roca picada", Kind.Static, 10, 0, 0, 0,           0x535660, 22, eaten: .006f, loosens: Mat.Gravel, tough: 10, melts: Mat.Lava, melting: 3, ease: .3f),
            new Material("suelo vidriado", Kind.Static, 6.5f, 0, 0, 0,      0x34303a, 16, loosens: Mat.Gravel, tough: 11, melts: Mat.Lava, melting: 2, ease: .3f, warms: 0.12f),      // ground that melted under a fall and set again
            new Material("piedra del umbral", Kind.Static, 14, 0, 0, 0,     0x565063, 20, stands: 0, tough: 1000, warms: 0),      // about the way out: nothing here digs it, breaks it, melts it nor eats it
            new Material("sangre", Kind.Liquid, 4.1f, 6, .12f, .3f,         0x7a1014, 3, eaten: .06f, resists: 4, hides: .8f),      // water in all it does, but thicker
            new Material("barrera de energía", Kind.Static, 14, 0, 0, 0,    0xd070ff, 34, stands: 0, tough: 1000, mirror: true, shines: 0xa050f0, warms: 0),      // of a projectile, for as long as it lasts: lasers come back off it
            new Material("polen fungi", Kind.Gas, 0, 0, 0, 0,               0xd9b45a, 60, life: 200, spread: 56, hides: .8f, shines: 0x2a1e08),
            // the abyss. What each does besides is in Places.cs, Kinds.cs and Actors
            new Material("basalto de ojos", Kind.Static, 10.5f, 0, 0, 0,    0x3c3850, 14, eaten: .004f, tough: 11, melts: Mat.Lava, melting: 3, ease: .3f),
            new Material("piedra sin luz", Kind.Static, 11, 0, 0, 0,        0x08070d, 4, eaten: .002f, tough: 12, melts: Mat.Lava, melting: 3, ease: .2f),      // no light goes far beside it: see Glow
            new Material("piedra plegada", Kind.Static, 10, 0, 0, 0,        0x3c4c5a, 20, eaten: .006f, tough: 10, melts: Mat.Lava, melting: 3, ease: .3f),
            new Material("piedra cantora", Kind.Static, 7, 0, 0, 0,         0x98969a, 16, eaten: .008f, tough: 9, melts: Mat.Lava, melting: 3, ease: .3f),      // broken it cries out, and who hears it comes
            new Material("vidrio de vacío", Kind.Static, 6, 0, 0, 0,        0x141d4a, 10, snaps: 7, tough: 10, melts: Mat.MoltenGlass, warms: 0.08f),
            new Material("hierro de estrella", Kind.Static, 8.4f, 0, 0, 0,  0x686c78, 16, eaten: .004f, stands: .2f, resists: 1, lasts: 220, tough: 13, melts: Mat.MoltenSteel, melting: 2, magnetic: true, warms: 0.4f),
            // flesh
            new Material("piedra viva", Kind.Static, 8, 0, 0, 0,            0x7a5450, 18, eaten: .02f, tough: 8),      // it bleeds where it is broken
            new Material("músculo", Kind.Static, 4.6f, 0, 0, 0,             0x8a2826, 16, 140, .06f, eaten: .04f, tough: 3),
            new Material("hueso macizo", Kind.Static, 9, 0, 0, 0,           0xc4b8a0, 14, eaten: .012f, stands: .85f, snaps: 24, tough: 13),
            new Material("grasa", Kind.Static, 2.6f, 0, 0, 0,               0xd4b67c, 14, eaten: .03f, tough: 1, melts: Mat.Tallow, melting: 0, warms: 0.05f),      // any flame melts it
            new Material("cartílago", Kind.Static, 5, 0, 0, 0,              0x9aa6b0, 12, eaten: .02f, tough: 9),      // shots go off it
            new Material("piel", Kind.Static, 4.8f, 0, 0, 0,                0xa8745c, 14, 90, .05f, eaten: .03f, tough: 2),      // it closes again, but for what fire took
            // the ancients
            new Material("piedra de templo", Kind.Static, 10, 0, 0, 0,      0x56626f, 14, eaten: .003f, stands: .8f, tough: 12, melts: Mat.Lava, melting: 3, ease: .2f),
            new Material("piedra sagrada", Kind.Static, 7.5f, 0, 0, 0,      0xc8bca6, 12, eaten: .01f, tough: 11, melts: Mat.Lava, melting: 3, ease: .2f),      // it burns those of the abyss
            new Material("piedra de obelisco", Kind.Static, 11, 0, 0, 0,    0x1c1928, 10, eaten: .001f, stands: .7f, tough: 13, melts: Mat.Lava, melting: 3, ease: .15f),
            new Material("piedra de procesión", Kind.Static, 10, 0, 0, 0,   0x4e565c, 16, eaten: .003f, stands: .8f, tough: 12, melts: Mat.Lava, melting: 3, ease: .2f),
            new Material("jade de ofrenda", Kind.Static, 5.5f, 0, 0, 0,     0x267a4e, 12, snaps: 8, tough: 9),      // light goes through it
            new Material("piedra suspendida", Kind.Static, 9, 0, 0, 0,      0x6a7078, 14, eaten: .004f, tough: 11, melts: Mat.Lava, melting: 3, ease: .2f),      // what is cut loose of it stays in the air
            // the nests
            new Material("piedra incubadora", Kind.Static, 4, 0, 0, 0,      0x5a4864, 18, 120, .08f, eaten: .04f, tough: 4),
            new Material("quitina", Kind.Static, 5.5f, 0, 0, 0,             0x1f5458, 16, eaten: .004f, stands: .3f, tough: 12, warms: 0.05f),
            new Material("barro masticado", Kind.Static, 4.6f, 0, 0, 0,     0x6a4c32, 22, eaten: .03f, tough: 2, warms: 0.04f),
            new Material("seda compacta", Kind.Static, 1.4f, 0, 0, 0,       0xa8a498, 14, 40, 1, eaten: .05f, tough: 2, warms: 0.02f),      // shots lose their strength in it
            new Material("nácar", Kind.Static, 5, 0, 0, 0,                  0x9a929c, 12, eaten: .06f, snaps: 12, tough: 11, mirror: true, fizzes: Mat.Heavy),
            new Material("guano petrificado", Kind.Static, 6, 0, 0, 0,      0x8a8c72, 18, eaten: .02f, tough: 5),      // it goes off, a piece at a time

            new Material("icor negro", Kind.Liquid, 3.6f, 6, .15f, .3f,     0x08080d, 3, hides: .9f),
            new Material("vacío líquido", Kind.Liquid, .5f, 6, .05f, .1f,   0x010103, 1, hides: 1),      // nothing floats in it
            new Material("luz líquida", Kind.Liquid, 3.2f, 8, .04f, .1f,    0xccc0f4, 4, resists: 2, lasts: 60, hides: .5f, shines: 0xb8a8f0),      // charged, it is plasma
            new Material("baba de velo", Kind.Liquid, 2.8f, 3, .7f, .4f,    0x3c7872, 3, hides: .3f),
            new Material("linfa", Kind.Liquid, 4.2f, 6, .1f, .2f,           0xc49838, 3, resists: 5, hides: .5f),
            new Material("bilis", Kind.Liquid, 4.3f, 5, .3f, .3f,           0x7e8018, 4, resists: 4, hides: .8f),
            new Material("sebo", Kind.Liquid, 1.1f, 3, .5f, .4f,            0xdcc692, 3, 240, .3f, hides: .85f),
            new Material("sangre vieja", Kind.Liquid, 4.4f, 3, .55f, .45f,  0x30090c, 3, eaten: .04f, resists: 5, hides: .92f),
            new Material("médula", Kind.Liquid, 4.6f, 3, .5f, .4f,          0xc07068, 4, hides: .85f),
            new Material("jugo gástrico", Kind.Liquid, 3.4f, 6, .08f, .1f,  0xbc5c10, 4, harm: 10, resists: 3, lasts: 18, hides: .5f),
            new Material("agua consagrada", Kind.Liquid, 4, 8, .06f, .15f,  0x3a8ea6, 3, eaten: .06f, resists: 5, hides: .45f, shines: 0x0c2a34),      // water in all it does; it washes off everything, and burns the plague
            new Material("oro vivo", Kind.Liquid, 13, 6, .1f, .35f,         0xc48c26, 6, resists: 1, lasts: 60, hides: .92f),      // charged, it stands for a while. It is not gold
            new Material("tinta de runas", Kind.Liquid, 3.8f, 6, .12f, .25f, 0x281644, 3, hides: .85f, shines: 0x100620),
            new Material("aceite votivo", Kind.Liquid, 1.2f, 4, .2f, .3f,   0xa898ac, 3, 250, .8f, alight: 0, hides: .6f),      // its flame gives light, and burns nobody
            new Material("ámbar lento", Kind.Liquid, 5.4f, 2, .85f, .5f,    0x964c10, 3, hides: .6f),      // in it everything goes at half its pace
            new Material("baba de cría", Kind.Liquid, 4.5f, 2, .8f, .5f,    0x6a5e74, 3, hides: .8f),
            new Material("suero de muda", Kind.Liquid, 4.1f, 6, .1f, .2f,   0x74a69a, 3, hides: .5f, shines: 0x142c28),
            new Material("hemolinfa", Kind.Liquid, 4.1f, 7, .08f, .2f,      0x1e4eb0, 3, resists: 1, lasts: 200, hides: .6f),
            new Material("saliva de seda", Kind.Liquid, 3.6f, 4, .4f, .4f,  0xbec0ba, 3, life: 200, spread: 50, hides: .7f),      // it sets into silk
            new Material("feromona", Kind.Liquid, 3.2f, 7, .06f, .15f,      0xb83286, 3, hides: .55f),
            new Material("veneno", Kind.Liquid, 3.7f, 7, .06f, .15f,        0x50a01a, 3, harm: 6, hides: .5f),
            new Material("oro vivo firme", Kind.Static, 13, 0, 0, 0,        0xe0ac40, 12, tough: 10, warms: 0.9f),      // living gold while its charge lasts
        };
    }
}
