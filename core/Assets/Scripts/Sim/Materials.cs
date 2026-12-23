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

        Material(string name, Kind kind, float density, int flow, float viscosity, float cohesion, uint color, int grain, int burns = 0, float catching = 0)
        {
            this.burns = burns; this.catching = catching;
            this.name = name; this.kind = kind; this.density = density; this.flow = flow;
            this.viscosity = viscosity; this.cohesion = cohesion; this.color = color; this.grain = grain;
        }

        public static readonly Material[] All =
        {
            //           name     kind          weight flow  visc  cohesion  colour    grain
            new Material("aire",   Kind.Empty,   0,     0,    0,    0,        0x14131a, 0),
            new Material("piedra",  Kind.Static,  10,    0,    0,    0,        0x5a5563, 22),
            new Material("arena",  Kind.Powder,  6,     0,    0,    0,        0xc9a86a, 26),
            new Material("agua", Kind.Liquid,  4,     8,    .06f, .15f,     0x2f6fd6, 8),
            new Material("aceite",   Kind.Liquid,  1,     3,    .3f,  .35f,     0x4a3420, 8, 60, .6f),
            new Material("jugador",Kind.Static,  3,     0,    0,    0,        0xf2efe6, 0),     // the cells the player stands on: see Player
            new Material("madera",  Kind.Static,  2.5f,  0,    0,    0,        0xa26b35, 30, 200, .25f),    // lighter than water, like ice: as an object it floats
            new Material("lava",  Kind.Liquid,  6,     7,    .6f,  .05f,      0xf2681c, 70),
            new Material("fuego",  Kind.Energy,    0,     0,    0,    0,        0xffa526, 120),
            new Material("humo", Kind.Gas,     0,     0,    0,    0,        0x4c484e, 16),
            new Material("vapor", Kind.Gas,     0,     0,    0,    0,        0xb9c6d4, 24),
            new Material("ácido",  Kind.Liquid,  2.9f,  6,    .1f,  .1f,      0x86e02e, 36),
            new Material("gas inflamable",   Kind.Gas,     0,     0,    0,    0,        0x93a84a, 30,  0,   1),      // flammable
            new Material("pólvora", Kind.Powder, 7,  0,    0,    0,        0x77716a, 70,  0,   1),
            new Material("hielo",   Kind.Static,  3.6f,     0,    0,    0,        0xaadcf2, 18),
            new Material("metal", Kind.Static,  8,     0,    0,    0,        0x93a3b5, 10),
            new Material("metal derretido", Kind.Liquid, 5, 5,  .5f,  .2f,      0xffc476, 56),
            new Material("arena de metal", Kind.Powder, 8, 0,    0,    0,        0x7d8b9a, 48),
            new Material("vidrio", Kind.Static,  6,     0,    0,    0,        0x86b8b0, 14),      // no acid touches it, and it does not conduct
            new Material("cristal de energía", Kind.Static, 5, 0, 0, 0,       0x5b4a9c, 34),      // fills with electricity, then lets it all go
            new Material("vidrio derretido", Kind.Liquid, 5, 3, .7f, .2f,     0xf59a5a, 40),
            new Material("mercurio", Kind.Liquid, 13,   8,    .03f, .3f,      0xc3c8d2, 44),      // the heaviest there is: metal and rock float on it
            new Material("electricidad", Kind.Energy, 0, 0,   0,    0,        0x9fd8ff, 110),
            new Material("magnetismo", Kind.Energy, 0,  0,    0,    0,        0xb44ad8, 90),
            new Material("líquido congelante", Kind.Liquid, 3, 8, .05f, .1f,  0x7ff0ea, 30),
            new Material("cemento", Kind.Liquid, 6,     3,    .5f,  .2f,      0x8f8d86, 16),      // sets into rock
            new Material("salmuera", Kind.Liquid, 4.2f, 8,    .06f, .15f,     0x3f93c4, 10),      // water with salt in it: a little heavier, and it does not freeze
            new Material("sal",    Kind.Powder,  5,     0,    0,    0,        0xe9e4dc, 26),
            new Material("sodio",  Kind.Powder,  3.8f,  0,    0,    0,        0xc9bfa0, 60),      // lies quiet, dry or in oil; goes off in water
            new Material("frío",   Kind.Energy,  0,     0,    0,    0,        0xd4f4ff, 70),
            new Material("carbón", Kind.Static,  6,     0,    0,    0,        0x37323c, 24, 250, .04f),      // slow to catch, and burns for long: see Burn
            new Material("termita", Kind.Powder, 7,     0,    0,    0,        0x9c5a48, 50, 100, .3f),       // melts metal, needs no air, and water does not put it out
            new Material("oxígeno", Kind.Gas,    0,     0,    0,    0,        0x5f86b8, 26),
            new Material("gas pesado", Kind.Gas, 0,     0,    0,    0,        0x6d6256, 18),                 // sinks, and smothers fire
            new Material("vapor ácido", Kind.Gas, 0,    0,    0,    0,        0xb7dc7a, 30),
            new Material("ácido molecular", Kind.Liquid, 4.5f, 4, .4f, .3f,        0xa39a1f, 44),      // eats faster than acid; hot, it gives off acid vapour
        };
    }
}
