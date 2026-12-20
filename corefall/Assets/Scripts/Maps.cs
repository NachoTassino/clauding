using System.Collections.Generic;
using UnityEngine;

// The ten kinds of map. A layer still decides the palette, creatures and loot; the kind decides the bones:
// how the rock is laid out, how the rooms are shaped and joined, and what stands in them.
public enum MapKind { Asteroid, Derelict, Mine, Hollow, Reactor, Wreck, Comet, Biodome, Geode, Foundry }

public partial class Game
{
    public MapKind mapKind;
    public int forceKind = -1;                         // the self-test builds each kind on purpose
    readonly List<Rect> reserved = new List<Rect>();   // halls, corridors and caves that a vault must keep out of
    Mat palRock, palSecond;

    public static readonly string[] KindNames = { "Asteroid core", "Derelict station", "Mining outpost", "Hollow asteroid", "Reactor complex",
        "Freighter wreck", "Comet nucleus", "Biodome", "Crystal geode", "Foundry" };

    static readonly MapKind[][] Pools = {
        new[] { MapKind.Asteroid, MapKind.Comet, MapKind.Mine, MapKind.Derelict },
        new[] { MapKind.Derelict, MapKind.Wreck, MapKind.Reactor, MapKind.Mine, MapKind.Asteroid },
        new[] { MapKind.Biodome, MapKind.Geode, MapKind.Hollow, MapKind.Asteroid, MapKind.Mine },
        new[] { MapKind.Foundry, MapKind.Reactor, MapKind.Hollow, MapKind.Geode, MapKind.Asteroid },
    };

    MapKind PickKind() { var pool = Pools[depth]; return pool[rng.Next(pool.Length)]; }

    // stations and workings are built from straight halls and corridors; the rest is carved round
    static bool IsRect(MapKind k) => k == MapKind.Derelict || k == MapKind.Mine || k == MapKind.Reactor || k == MapKind.Wreck || k == MapKind.Biodome || k == MapKind.Foundry;

    // what the rock is made of, and how many natural caves it has (cave is a noise threshold: 2 means none)
    (Mat rock, Mat second, Mat low, float cave) MapLook(MapKind k)
    {
        Mat dr = new[] { Mat.Rock, Mat.Rock, Mat.Regolith, Mat.Basalt }[depth], ds = new[] { Mat.Ice, Mat.Metal, Mat.Moss, Mat.Obsidian }[depth], dl = new[] { Mat.Regolith, Mat.Rust, Mat.Fungus, Mat.Rock }[depth];
        switch (k)
        {
            case MapKind.Derelict: return (Mat.Metal, Mat.Rock, Mat.Rust, 2);
            case MapKind.Mine: return (dr, Mat.Regolith, dl, .62f);
            case MapKind.Hollow: return (dr, ds, dl, 2);
            case MapKind.Reactor: return (Mat.Metal, Mat.Basalt, Mat.Metal, 2);
            case MapKind.Wreck: return (Mat.Metal, Mat.Rust, Mat.Rock, 2);
            case MapKind.Comet: return (Mat.Ice, Mat.Rock, Mat.Regolith, .56f);
            case MapKind.Biodome: return (Mat.Metal, Mat.Regolith, Mat.Rust, 2);
            case MapKind.Geode: return (dr, Mat.Crystal, Mat.Amber, .5f);
            case MapKind.Foundry: return (Mat.Basalt, Mat.Obsidian, Mat.Metal, 2);
            default: return (dr, ds, dl, .52f);
        }
    }

    // the nine rooms, top to bottom
    Vector2 RoomAt(int i, float start, float floor)
    {
        float y = Mathf.Lerp(start, floor + 4, i / 8f);
        switch (mapKind)
        {
            case MapKind.Wreck: return new Vector2(32, y);
            case MapKind.Hollow: return new Vector2(32 + 15 * Mathf.Sin(i * 1.5f), y);
            case MapKind.Derelict: case MapKind.Mine: case MapKind.Reactor: case MapKind.Biodome: case MapKind.Foundry:
                return new Vector2((i % 2 == 0 ? 44 : 20) + Span(-1.5f, 1.5f), y);
            default: return new Vector2((i % 2 == 0 ? 44 : 18) + Span(-7, 9), y);
        }
    }

    // half width and half height of a hall
    (float hw, float hh) HallSize(int i)
    {
        switch (mapKind)
        {
            case MapKind.Wreck: return (26f, 2.6f);
            case MapKind.Reactor: return (7.5f, 3f);
            case MapKind.Foundry: return (8f, 2.8f);
            case MapKind.Mine: return (6f, 2.4f);
            case MapKind.Biodome: return (i == 4 ? 11f : 7f, 2.8f);
            default: return (7f, 2.6f);
        }
    }

    void Corridor(float x0, float y0, float x1, float y1) { Block(x0, y0, x1, y1, Mat.Air); reserved.Add(new Rect(x0, y0, x1 - x0, y1 - y0)); }

    // idx 0 is the way from the landing to the first room, idx 9 from the last room to the exit gate
    void Tunnel(Vector2 a, Vector2 b, int idx, int count)
    {
        bool first = idx == 0, last = idx == count - 1;
        if (mapKind == MapKind.Hollow && !first && !last) return;           // the cave is one open space
        if (!IsRect(mapKind) || first || last)
        {
            for (float t = 0; t <= 1; t += .012f) Dig(Vector2.Lerp(a, b, t) + Random.insideUnitCircle * .35f, 2.1f, Mat.Air);
            return;
        }
        float h = mapKind == MapKind.Mine ? 1.5f : 1.7f;
        if (mapKind == MapKind.Wreck) { float sx = idx % 2 == 1 ? 55 : 9; Corridor(sx - h, Mathf.Min(a.y, b.y) - h, sx + h, Mathf.Max(a.y, b.y) + h); return; }      // a shaft at alternate ends of the ship
        Corridor(Mathf.Min(a.x, b.x) - h, a.y - h, Mathf.Max(a.x, b.x) + h, a.y + h);                   // along, then down
        Corridor(b.x - h, Mathf.Min(a.y, b.y) - h, b.x + h, Mathf.Max(a.y, b.y) + h);
    }

    // the hollow asteroid: one huge open cave inside a thick shell, with islands to cross
    void Cavity()
    {
        var c = new Vector2(32, 46); float rx = 23, ry = 35, o = Rand(0, 1000);
        for (int X = Cell(c.x - rx - 2); X <= Cell(c.x + rx + 2); X++)
            for (int Y = Cell(c.y - ry - 2); Y <= Cell(c.y + ry + 2); Y++)
            {
                float u = (X * World.S - c.x) / rx, v = (Y * World.S - c.y) / ry, wob = (Mathf.PerlinNoise(X * .035f + o, Y * .035f) - .5f) * .35f;
                if (u * u + v * v < 1 + wob && world.Get(X, Y, 0) != Mat.Hull) world.Fill(X, Y, 0, X, Y, 0, Mat.Air);
            }
        reserved.Add(new Rect(c.x - rx, c.y - ry, rx * 2, ry * 2));
    }

    void Island(Vector2 c) => Dig(c + new Vector2(0, -4.4f), 4.2f, palRock, m => m == Mat.Air);

    // a sealed cargo crate in the fourth room, for the maps with no space for a vault
    Vector2 BuildCrate(Vector2 room)
    {
        float x = room.x + 3.5f, f = Floor(x, room.y);
        Block(x - 1.9f, f, x + 1.9f, f + 2.5f, Mat.Metal);
        Block(x - 1.5f, f + .4f, x + 1.5f, f + 2.1f, Mat.Air);
        Block(x - .6f, f + 2.1f, x + .6f, f + 2.5f, Mat.Glass);
        return new Vector2(x, f + 1.2f);
    }

    // a post in a hall that leaves the corridor band through its middle open, and a skylight kept off the shaft that enters from above
    void Post(float x, Vector2 c, float hh, float floorY, Mat m, float half)
    {
        Plate(x - half, floorY, x + half, c.y - 1.8f, m);
        Plate(x - half, c.y + 1.8f, x + half, c.y + hh, m);
    }
    static float Skylight(int i, float hw) => (i % 2 == 0 ? -1 : 1) * hw * .55f;

    // what stands in each room of a map that is not a plain asteroid
    void Furnish(int i, Vector2 c, float size, float hw, float hh, float floorY)
    {
        float Side() => Span(-size, size);
        switch (mapKind)
        {
            case MapKind.Derelict:       // dead bunk rooms, a dark skylight, wreckage on the floor
            {
                float x = c.x + Span(-4, 4);
                Plate(x - 2.2f, floorY + 1.3f, x + 2.2f, floorY + 1.6f, Mat.Metal);
                Plate(x - 2.2f, floorY, x - 1.9f, floorY + 1.3f, Mat.Metal); Plate(x + 1.9f, floorY, x + 2.2f, floorY + 1.3f, Mat.Metal);
                Plate(c.x + Skylight(i, hw) - 3, c.y + hh - .35f, c.x + Skylight(i, hw) + 3, c.y + hh, Mat.Glass);
                Dig(new Vector2(c.x + Span(-hw * .8f, hw * .8f), floorY + .2f), Span(.5f, 1f), i % 2 == 0 ? Mat.Scrap : Mat.Rust, m => m == Mat.Air);
                break;
            }
            case MapKind.Mine:           // rails, props, ore in the walls and a crate of blasting charge
            {
                Plate(c.x - hw, floorY, c.x + hw, floorY + .12f, Mat.Metal);
                Post(c.x - hw * .5f, c, hh, floorY, Mat.Metal, .2f); Post(c.x + hw * .5f, c, hh, floorY, Mat.Metal, .2f);
                for (int k = 0; k < 3; k++) Dig(new Vector2(c.x + (Rand(0, 2) * 2 - 1) * (hw + .4f), c.y + Span(-hh, hh)), Span(.6f, 1.4f), Mat.Ore, m => m != Mat.Air);
                if (i % 3 == 0) Block(c.x + Span(-3, 3), floorY, c.x + 3.9f, floorY + .9f, Mat.Thermite);
                break;
            }
            case MapKind.Hollow:         // an island with a few growths on it
            {
                Dig(new Vector2(c.x + Span(-2.5f, 2.5f), c.y - .1f), Span(.5f, 1f), palSecond, m => m == Mat.Air);
                Dig(new Vector2(c.x + Span(-3, 3), c.y + .2f), .4f, Mat.Crystal, m => m == Mat.Air);
                break;
            }
            case MapKind.Reactor:        // a cased core and coolant on one floor, plasma and coolant leaks on the next
            {
                if (i % 2 == 0)
                {
                    Block(c.x - 1.6f, floorY, c.x + 1.6f, floorY + 3.4f, Mat.Metal);
                    Block(c.x - 1f, floorY + .6f, c.x + 1f, floorY + 2.8f, Mat.RadOre);
                    Plate(c.x - 5.5f, floorY, c.x - 3.5f, floorY + .8f, Mat.Cryo);
                }
                else
                {
                    Dig(new Vector2(c.x + Span(-3, 3), floorY), 1.4f, Mat.Cryo, m => m == Mat.Air);
                    Dig(c + Vector2.up * 1.2f, .9f, Mat.Plasma, m => m == Mat.Air);
                }
                Post(c.x - hw * .7f, c, hh, floorY, Mat.Hull, .3f);
                break;
            }
            case MapKind.Wreck:          // cargo containers with whatever the ship was carrying
            {
                for (int k = 0; k < 4; k++)
                {
                    float x = c.x + Span(-hw + 2, hw - 2), h = Rand(0, 2) == 0 ? 1.6f : 2.4f;
                    Mat cargo = new[] { Mat.Scrap, Mat.Sulfur, Mat.Thermite, Mat.Ore, Mat.Water, Mat.Hydrazine, Mat.Oil }[Rand(0, 7)];
                    Block(x - 1.3f, floorY, x + 1.3f, floorY + h, Mat.Metal);
                    Block(x - 1f, floorY + .3f, x + 1f, floorY + h - .3f, cargo);
                }
                break;
            }
            case MapKind.Comet:          // ice pillars, pockets of frozen gas and a pool of coolant
            {
                for (int j = 0; j < 2; j++) Column(c.x + Side() * .9f, c.y, Mat.Ice, Span(.25f, .45f));
                Dig(c + Random.insideUnitCircle.normalized * (size + .2f), Span(.5f, 1f), Rand(0, 2) == 0 ? Mat.DryIce : Mat.MethaneIce, m => m != Mat.Air);
                if (i % 2 == 0) Dig(new Vector2(c.x + Side() * .5f, Floor(c.x, c.y)), 1.3f, Mat.Cryo, m => m == Mat.Air);
                break;
            }
            case MapKind.Biodome:        // planter beds, a skylight, spores and a glass water tank
            {
                float x = c.x + Span(-hw * .6f, hw * .6f);
                Plate(x - 2.5f, floorY, x + 2.5f, floorY + .5f, Mat.Regolith); Plate(x - 2.5f, floorY + .5f, x + 2.5f, floorY + .9f, Mat.Moss);
                Plate(c.x + Skylight(i, hw) - 4, c.y + hh - .35f, c.x + Skylight(i, hw) + 4, c.y + hh, Mat.Glass);
                if (i % 2 == 1) { float tx = c.x + Span(-hw * .7f, hw * .7f); Block(tx - 1.3f, floorY, tx + 1.3f, floorY + 1.9f, Mat.Glass); Block(tx - 1f, floorY + .3f, tx + 1f, floorY + 1.6f, Mat.Water); }
                Dig(c + new Vector2(Span(-3, 3), 1f), 1.1f, Mat.Spores, m => m == Mat.Air);
                break;
            }
            case MapKind.Geode:          // crystal lining the walls and spires on the floor
            {
                for (int j = 0; j < 8; j++) Dig(c + Random.insideUnitCircle.normalized * (size + .1f), Span(.25f, .55f), j % 3 == 0 ? Mat.Amber : Mat.Crystal, m => m != Mat.Air);
                for (int j = 0; j < 2; j++) { float x = c.x + Side(), f = Floor(x, c.y); for (int k = 0; k < 4; k++) Dig(new Vector2(x, f + .3f + k * .35f), .5f - k * .1f, Mat.Crystal, m => m == Mat.Air); }
                break;
            }
            case MapKind.Foundry:        // a ladle of slag, obsidian pillars, ash and a charge crate
            {
                float x = c.x + Span(-hw * .5f, hw * .5f);
                Dig(new Vector2(x, floorY), Span(1.5f, 2.2f), Mat.Lava, m => m == Mat.Air);
                Post(c.x - hw * .6f, c, hh, floorY, Mat.Obsidian, .3f); Post(c.x + hw * .6f, c, hh, floorY, Mat.Obsidian, .3f);
                Dig(new Vector2(c.x + Span(-hw * .8f, hw * .8f), floorY + .1f), Span(.8f, 1.4f), Mat.Ash, m => m == Mat.Air);
                if (i % 3 == 1) Block(c.x + 3, floorY, c.x + 3.9f, floorY + .9f, Mat.Thermite);
                break;
            }
        }
    }

    // extra deposits that go with the kind
    void KindDeposits(System.Action<Mat, int, float, float> put)
    {
        switch (mapKind)
        {
            case MapKind.Mine: put(Mat.Ore, 70, .5f, 1.4f); put(Mat.Sulfur, 10, .4f, 1f); put(Mat.Thermite, 6, .5f, 1f); put(Mat.RadOre, 4, .3f, .6f); break;
            case MapKind.Comet: put(Mat.DryIce, 20, .5f, 1.4f); put(Mat.MethaneIce, 20, .5f, 1.4f); put(Mat.Cryo, 14, .6f, 1.4f); put(Mat.Snow, 20, .8f, 1.8f); break;
            case MapKind.Geode: put(Mat.Crystal, 40, .3f, .8f); put(Mat.Amber, 20, .3f, .8f); break;
        }
    }
}
