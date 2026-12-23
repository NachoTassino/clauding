// Every material is one row of the table. Numbers marked (Noita) come from Noita's materials.xml.
// The files in Sim/ use nothing from Unity, so the simulation can be tested and moved on its own.
namespace Core
{
    public enum Mat : byte { Air, Rock, Sand, Water, Oil, Actor, Wood, Lava, Fire, Smoke, Steam, Acid, Fumes, Gunpowder, Ice, Metal, Molten, Filings,
        Glass, Crystal, MoltenGlass, Mercury, Spark, Magnet,
        Freezing, Cement, Brine, Salt, Sodium, Frost,
        Coal, Thermite, Oxygen, Heavy, AcidVapour,
        Molecular }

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
        public readonly float harm;         // health a second it takes from what touches it...
        public readonly float alight;       // ...and when it burns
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

        Material(string name, Kind kind, float density, int flow, float viscosity, float cohesion, uint color, int grain, int burns = 0, float catching = 0,
            float harm = 0, float alight = 25, float eaten = 0, float stands = 1, Mat loosens = Mat.Air, float snaps = 0, int resists = 0, byte lasts = 10, byte life = 0, byte spread = 0, float hides = -1, uint shines = 0, int tough = 0)
        {
            this.burns = burns; this.catching = catching;
            this.name = name; this.kind = kind; this.density = density; this.flow = flow;
            this.viscosity = viscosity; this.cohesion = cohesion; this.color = color; this.grain = grain;
            this.harm = harm; this.alight = alight; this.eaten = eaten; this.stands = stands; this.loosens = loosens; this.snaps = snaps; this.resists = resists; this.lasts = lasts;
            this.life = life; this.spread = spread; this.shines = shines; this.tough = tough;
            this.hides = hides >= 0 ? hides : kind == Kind.Liquid ? .58f : kind == Kind.Powder ? 1 : kind == Kind.Gas ? .7f : 0;
        }

        public static readonly Material[] All =
        {
            //           name     kind          weight flow  visc  cohesion  colour    grain
            new Material("aire",   Kind.Empty,   0,     0,    0,    0,        0x14131a, 0),
            new Material("piedra",  Kind.Static,  10,    0,    0,    0,        0x5a5563, 22, eaten: .006f, stands: .62f, loosens: Mat.Sand, tough: 10),
            new Material("arena",  Kind.Powder,  6,     0,    0,    0,        0xc9a86a, 26, eaten: .02f),
            new Material("agua", Kind.Liquid,  4,     8,    .06f, .15f,     0x2f4f4a, 2, eaten: .06f, resists: 5, hides: .52f),
            new Material("aceite",   Kind.Liquid,  1,     3,    .3f,  .35f,     0x8c7226, 2, 60, .6f, hides: .8f),
            new Material("jugador",Kind.Static,  3,     0,    0,    0,        0xf2efe6, 0),     // the cells the player stands on: see Player
            new Material("madera",  Kind.Static,  2.5f,  0,    0,    0,        0xa26b35, 30, 200, .25f, eaten: .03f),    // lighter than water, like ice: as an object it floats
            new Material("lava",  Kind.Liquid,  6,     7,    .6f,  .05f,      0xf2681c, 70, harm: 100, hides: .88f, shines: 0xe65914),
            new Material("fuego",  Kind.Energy,    0,     0,    0,    0,        0xffa526, 120, harm: 25, life: 12, spread: 24, shines: 0xff9933),
            new Material("humo", Kind.Gas,     0,     0,    0,    0,        0x4c484e, 16, life: 50, spread: 70),
            new Material("vapor", Kind.Gas,     0,     0,    0,    0,        0xb9c6d4, 24, life: 110, spread: 100),
            new Material("ácido",  Kind.Liquid,  2.9f,  6,    .1f,  .1f,      0x8fee0a, 4, harm: 35, resists: 3, lasts: 18, hides: .36f),
            new Material("gas inflamable",   Kind.Gas,     0,     0,    0,    0,        0x93a84a, 30,  0,   1, life: 200, spread: 56),      // flammable
            new Material("pólvora", Kind.Powder, 7,  0,    0,    0,        0x77716a, 70,  0,   1, eaten: .02f),
            new Material("hielo",   Kind.Static,  3.6f,     0,    0,    0,        0xaadcf2, 18, eaten: .006f, loosens: Mat.Water, snaps: 17),
            new Material("metal", Kind.Static,  8,     0,    0,    0,        0x93a3b5, 10, eaten: .03f, stands: .25f, loosens: Mat.Filings, resists: 1, lasts: 138, tough: 12),
            new Material("metal derretido", Kind.Liquid, 5, 5,  .5f,  .2f,      0xffc476, 6, harm: 100, resists: 1, lasts: 138, life: 150, spread: 100, hides: .88f, shines: 0xff9e47),
            new Material("arena de metal", Kind.Powder, 8, 0,    0,    0,        0x7d8b9a, 48, eaten: .03f, resists: 1, lasts: 138),
            new Material("vidrio", Kind.Static,  6,     0,    0,    0,        0x86b8b0, 14, loosens: Mat.Sand, snaps: 7, tough: 10),      // no acid touches it, and it does not conduct
            new Material("cristal de energía", Kind.Static, 5, 0, 0, 0,       0x5b4a9c, 34, tough: 10),      // fills with electricity, then lets it all go
            new Material("vidrio derretido", Kind.Liquid, 5, 3, .7f, .2f,     0xf59a5a, 5, harm: 100, life: 150, spread: 100, hides: .88f, shines: 0xcc6629),
            new Material("mercurio", Kind.Liquid, 13,   8,    .03f, .3f,      0xc3c8d2, 44, resists: 1, lasts: 138, hides: .88f),      // the heaviest there is: metal and rock float on it
            new Material("electricidad", Kind.Energy, 0, 0,   0,    0,        0x9fd8ff, 110, harm: 40, life: 12, spread: 14, shines: 0x73bfff),
            new Material("magnetismo", Kind.Energy, 0,  0,    0,    0,        0xb44ad8, 90, life: 20, spread: 30, shines: 0x73268c),
            new Material("líquido congelante", Kind.Liquid, 3, 8, .05f, .1f,  0x14cdf2, 3, hides: .34f),
            new Material("cemento", Kind.Liquid, 6,     3,    .5f,  .2f,      0x8f8d86, 4, eaten: .02f, life: 236, spread: 20, hides: .88f),      // sets into rock
            new Material("salmuera", Kind.Liquid, 4.2f, 8,    .06f, .15f,     0x4a6a5f, 2, eaten: .06f, resists: 2, lasts: 48, hides: .56f),      // water with salt in it: a little heavier, and it does not freeze
            new Material("sal",    Kind.Powder,  5,     0,    0,    0,        0xe9e4dc, 26, eaten: .02f, hides: .75f),
            new Material("sodio",  Kind.Powder,  3.8f,  0,    0,    0,        0xc9bfa0, 60),      // lies quiet, dry or in oil; goes off in water
            new Material("frío",   Kind.Energy,  0,     0,    0,    0,        0xd4f4ff, 70, life: 120, spread: 80),
            new Material("carbón", Kind.Static,  6,     0,    0,    0,        0x37323c, 24, 250, .04f, eaten: .02f, tough: 10),      // slow to catch, and burns for long: see Burn
            new Material("termita", Kind.Powder, 7,     0,    0,    0,        0x9c5a48, 50, 100, .3f, eaten: .02f, alight: 80),       // melts metal, needs no air, and water does not put it out
            new Material("oxígeno", Kind.Gas,    0,     0,    0,    0,        0x5f86b8, 26, life: 200, spread: 56),
            new Material("gas pesado", Kind.Gas, 0,     0,    0,    0,        0x6d6256, 18, life: 200, spread: 56),                 // sinks, and smothers fire
            new Material("vapor ácido", Kind.Gas, 0,    0,    0,    0,        0xb7dc7a, 30, harm: 15, life: 110, spread: 100),
            new Material("ácido molecular", Kind.Liquid, 4.5f, 4, .4f, .3f,        0xdcd416, 4, harm: 80, resists: 3, lasts: 18, hides: .38f),      // eats faster than acid; hot, it gives off acid vapour
        };
    }
}
