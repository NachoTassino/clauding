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

    // ---------- layout: a grid of cells with a random walk down it, the way Spelunky lays out a level ----------
    // The walk is the main path from the landing (top row) to the exit (bottom row); it drifts sideways far more than it drops.
    // Cells off the path become side rooms grown from rooms already joined (some joined twice, which makes loops), claimed
    // structures, or plain rock to dig through.
    const int Cols = 4, Rows = 5;
    enum CellUse { Rock, Path, Side, Structure }

    class Layout
    {
        public CellUse[,] use = new CellUse[Cols, Rows];
        public Vector2[,] at = new Vector2[Cols, Rows];
        public List<Vector2Int> path = new List<Vector2Int>(), side = new List<Vector2Int>();
        public List<(Vector2Int a, Vector2Int b)> links = new List<(Vector2Int, Vector2Int)>();
        public List<(int structure, Vector2Int cell, Vector2Int? door)> claimed = new List<(int, Vector2Int, Vector2Int?)>();
    }

    Layout MakeLayout(float start, float bottom)
    {
        var L = new Layout();
        for (int c = 0; c < Cols; c++)
            for (int r = 0; r < Rows; r++)
                L.at[c, r] = new Vector2(Mathf.Clamp(8 + 16 * c + Span(-3, 3), 9.5f, 54.5f), Mathf.Lerp(start, bottom, r / (Rows - 1f)) + Span(-1.5f, 1.5f));
        bool In(Vector2Int p) => p.x >= 0 && p.y >= 0 && p.x < Cols && p.y < Rows;
        var dirs = new[] { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down };   // up and down are rows here: y counts downwards

        var cur = new Vector2Int(rng.Next(Cols), 0);
        L.use[cur.x, 0] = CellUse.Path; L.path.Add(cur);
        while (true)
        {
            int roll = rng.Next(5);                                // 2 in 5 left, 2 in 5 right, 1 in 5 down; a wall or a used cell means down
            var next = cur + (roll < 2 ? Vector2Int.left : Vector2Int.right);
            if (roll == 4 || !In(next) || L.use[next.x, next.y] != CellUse.Rock)
            {
                if (cur.y == Rows - 1) break;
                next = cur + Vector2Int.up;
            }
            L.use[next.x, next.y] = CellUse.Path; L.links.Add((cur, next)); L.path.Add(next); cur = next;
        }

        // required structures claim their cells first, so they are always there; a cell beside the path is best, so it can show through glass
        var rock = new List<Vector2Int>();
        for (int c = 0; c < Cols; c++) for (int r = 0; r < Rows; r++) if (L.use[c, r] == CellUse.Rock) rock.Add(new Vector2Int(c, r));
        Vector2Int? PathBeside(Vector2Int p)
        {
            foreach (var d in new[] { Vector2Int.left, Vector2Int.right }) { var n = p + d; if (In(n) && L.use[n.x, n.y] == CellUse.Path) return n; }
            return null;
        }
        for (int s = 0; s < Structures.Length; s++)
        {
            if (!Structures[s].required && rng.NextDouble() >= Structures[s].chance) continue;
            if (rock.Count == 0) break;
            var pick = rock.FindAll(p => PathBeside(p) != null);
            var cell = (pick.Count > 0 ? pick : rock)[rng.Next(pick.Count > 0 ? pick.Count : rock.Count)];
            rock.Remove(cell); L.use[cell.x, cell.y] = CellUse.Structure;
            L.claimed.Add((s, cell, PathBeside(cell)));
        }

        // side rooms grow off rooms already joined; three passes in a random order let them chain into branches
        for (int pass = 0; pass < 3; pass++)
        {
            Shuffle(rock);
            foreach (var p in rock.ToArray())
            {
                var joined = new List<Vector2Int>();
                foreach (var d in dirs) { var n = p + d; if (In(n) && (L.use[n.x, n.y] == CellUse.Path || L.use[n.x, n.y] == CellUse.Side)) joined.Add(n); }
                if (joined.Count == 0 || rng.NextDouble() > .55) continue;
                Shuffle(joined);
                L.use[p.x, p.y] = CellUse.Side; L.side.Add(p); rock.Remove(p);
                L.links.Add((joined[0], p));
                if (joined.Count > 1 && rng.NextDouble() < .3) L.links.Add((joined[1], p));       // a second way in: a loop
            }
        }
        return L;
    }

    void Shuffle<T>(List<T> list) { for (int i = list.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (list[i], list[j]) = (list[j], list[i]); } }

    // ---------- structures ----------
    // Set pieces a level holds. A required one claims a cell off the main path before any side room is grown, so every
    // level has it; the others take a free cell when their chance comes up. To make a structure mandatory, set required.
    static readonly (string name, bool required, float chance)[] Structures = {
        ("heart vault", true, 1f),
    };

    // builds structure s in its cell; false when the spot is taken (a cave or a hall is there), so the fallback runs instead
    bool BuildStructure(int s, Vector2 at, Vector2? door, ref Vector2 heartAt)
    {
        float away = door == null ? 0 : Mathf.Sign(at.x - door.Value.x);
        if (door != null) at.y = door.Value.y;                            // level with the room beside it
        for (int k = 0; ; k++)                                            // slide away from that room until clear of its hall
        {
            var box = new Rect(at.x - 5f, at.y - 3.5f, 10, 7);
            if (at.x > 5.5f && at.x < 58.5f && !reserved.Exists(r => r.Overlaps(box))) break;
            if (away == 0 || k == 14) return false;
            at.x += away * .5f;
        }
        switch (Structures[s].name)
        {
            case "heart vault":
                BuildVault(at, door, door == null ? 0 : Mathf.Sign(at.x - door.Value.x));
                heartAt = at; return true;
        }
        return false;
    }

    // where a required structure goes when its cell could not take it
    void StructureFallback(int s, List<Vector2> rooms, ref Vector2 heartAt)
    {
        if (Structures[s].name == "heart vault") heartAt = BuildCrate(rooms[rng.Next(1, rooms.Count)]);
    }

    // a walkable way between two points (feet positions), through cells that do not block
    public bool Reachable(Vector3 a, Vector3 b)
    {
        var w = world;
        int[] dx = { 1, -1, 0, 0 }, dy = { 0, 0, 1, -1 };
        int sx = World.C(a.x), sy = World.C(a.y + .1f), tx = World.C(b.x), ty = World.C(b.y + .1f);
        var seen = new bool[w.W * w.H]; var queue = new Queue<int>();
        queue.Enqueue(sy * w.W + sx); seen[sy * w.W + sx] = true;
        while (queue.Count > 0)
        {
            int i = queue.Dequeue(), cx = i % w.W, cy = i / w.W;
            if (Mathf.Abs(cx - tx) <= 2 && Mathf.Abs(cy - ty) <= 2) return true;
            for (int n = 0; n < 4; n++)
            {
                int nx = cx + dx[n], ny = cy + dy[n];
                if (nx < 0 || ny < 0 || nx >= w.W || ny >= w.H || seen[ny * w.W + nx] || w.Blocks(nx, ny, 0)) continue;
                seen[ny * w.W + nx] = true; queue.Enqueue(ny * w.W + nx);
            }
        }
        return false;
    }

    // half width and half height of a hall
    (float hw, float hh) HallSize(int i)
    {
        switch (mapKind)
        {
            case MapKind.Wreck: return (8.3f, 2.6f);           // wide enough that halls side by side merge into one deck
            case MapKind.Reactor: return (7.5f, 3f);
            case MapKind.Foundry: return (8f, 2.8f);
            case MapKind.Mine: return (6f, 2.4f);
            case MapKind.Biodome: return (i == 4 ? 11f : 7f, 2.8f);
            default: return (7f, 2.6f);
        }
    }

    void Corridor(float x0, float y0, float x1, float y1) { Block(x0, y0, x1, y1, Mat.Air); reserved.Add(new Rect(x0, y0, x1 - x0, y1 - y0)); }

    // joins two neighbouring rooms: a straight corridor in stations and workings, a rough bore everywhere else (and always when dug is set)
    void Tunnel(Vector2 a, Vector2 b, bool dug = false)
    {
        if (dug || !IsRect(mapKind))
        {
            for (float t = 0; t <= 1; t += .012f) Dig(Vector2.Lerp(a, b, t) + Random.insideUnitCircle * .35f, 2.1f, Mat.Air);
            return;
        }
        float h = mapKind == MapKind.Mine ? 1.5f : 1.7f;
        Corridor(Mathf.Min(a.x, b.x) - h, a.y - h, Mathf.Max(a.x, b.x) + h, a.y + h);                   // along, then down
        Corridor(b.x - h, Mathf.Min(a.y, b.y) - h, b.x + h, Mathf.Max(a.y, b.y) + h);
    }

    // the hollow asteroid: one huge open cave inside a thick shell, with islands to cross
    void Cavity()
    {
        var c = new Vector2(32 + Span(-4, 4), 47 + Span(-3, 3)); float rx = Span(18, 24), ry = Span(26, 34), o = Rand(0, 1000);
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
