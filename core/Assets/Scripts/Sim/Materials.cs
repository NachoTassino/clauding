// Every material is one row of the table. Numbers marked (Noita) come from Noita's materials.xml.
// The files in Sim/ use nothing from Unity, so the simulation can be tested and moved on its own.
namespace Core
{
    public enum Mat : byte { Air, Rock, Sand, Water, Oil }

    public enum Kind : byte { Empty, Static, Powder, Liquid }

    public readonly struct Material
    {
        public readonly string name; public readonly Kind kind;
        public readonly float density;      // heavier sinks into lighter (Noita)
        public readonly float gravity;      // how fast it picks up speed falling (Noita's liquid_gravity)
        public readonly int flow;           // cells a liquid may run sideways in one step
        public readonly uint color;         // 0xRRGGBB
        public readonly int grain;          // how much the tone varies from cell to cell

        Material(string name, Kind kind, float density, float gravity, int flow, uint color, int grain)
        { this.name = name; this.kind = kind; this.density = density; this.gravity = gravity; this.flow = flow; this.color = color; this.grain = grain; }

        public static readonly Material[] All =
        {
            new Material("air",   Kind.Empty,  0,  0,     0, 0x14131a, 0),
            new Material("rock",  Kind.Static, 10, 0,     0, 0x5a5563, 22),
            new Material("sand",  Kind.Powder, 6,  .9f,   0, 0xc9a86a, 26),
            new Material("water", Kind.Liquid, 4,  1.5f,  8, 0x2f6fd6, 8),
            new Material("oil",   Kind.Liquid, 1,  .5f,   3, 0x4a3420, 8),
        };
    }
}
