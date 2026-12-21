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

    public static readonly string[] KindNames = { "Virgin asteroid", "Derelict station", "Mining outpost", "Hollow asteroid", "Reactor complex",
        "Freighter wreck", "Comet nucleus", "Biodome", "Crystal geode", "Foundry" };

    // Any kind can come up on any layer (never the same kind twice in a row). The kind is the place: its rock, liquids, gases,
    // light and creatures. The layer is how hard it is: how many creatures, how tough, which ones are unlocked
    // (EnemyType.minLayer), how much hazard is buried, the loot tier, the music's tension and the Warden on the last layer.
    MapKind PickKind()
    {
        if (depth == 0) return MapKind.Asteroid;                          // the first level, always; it leaves the rotation after
        int k;
        do k = rng.Next(KindNames.Length); while (k == (int)mapKind || RulesOf((MapKind)k).onlyLayer == 0);
        return (MapKind)k;
    }

    // stations and workings are built from straight halls and corridors; the rest is carved round
    static bool IsRect(MapKind k) => k == MapKind.Derelict || k == MapKind.Mine || k == MapKind.Reactor || k == MapKind.Wreck || k == MapKind.Biodome || k == MapKind.Foundry;

    // cave is a noise threshold for natural caves (2 means none); fauna is listed mildest first, and only what the layer has unlocked spawns
    class Theme
    {
        public Mat rock, second, low; public float cave;
        public Mat liquid, liquid2, gas, gas2;                 // gases are sealed in the rock until something breaks it open
        public Color fog, accent, lightA, lightB;
        public EnemyType[] fauna;
    }

    static readonly Theme[] Themes = {
        new Theme { rock = Mat.Rock, second = Mat.Ice, low = Mat.Regolith, cave = .52f, liquid = Mat.Water, liquid2 = Mat.Cryo, gas = Mat.CO2, gas2 = Mat.Methane,               // asteroid
            fog = new Color(.07f, .05f, .17f), accent = Acid, lightA = new Color(.322f, 0f, 1f), lightB = new Color(.4f, .75f, 1f),
            fauna = new[] { EnemyType.Mite, EnemyType.Drifter, EnemyType.Scav, EnemyType.Popper, EnemyType.Spitter, EnemyType.Golem } },
        new Theme { rock = Mat.Metal, second = Mat.Rock, low = Mat.Rust, cave = 2, liquid = Mat.Hydrazine, liquid2 = Mat.Water, gas = Mat.Hydrogen, gas2 = Mat.Oxygen,        // derelict station
            fog = new Color(.17f, .05f, .03f), accent = Orng, lightA = new Color(1f, .333f, 0f), lightB = new Color(.918f, .008f, .494f),
            fauna = new[] { EnemyType.Scav, EnemyType.Mite, EnemyType.Popper, EnemyType.Welder, EnemyType.Golem } },
        new Theme { rock = Mat.Rock, second = Mat.Regolith, low = Mat.Rust, cave = .62f, liquid = Mat.Water, liquid2 = Mat.Sludge, gas = Mat.Methane, gas2 = Mat.CO2,          // mining outpost
            fog = new Color(.13f, .08f, .02f), accent = Orng, lightA = new Color(1f, .6f, .1f), lightB = new Color(.95f, .85f, .55f),
            fauna = new[] { EnemyType.Scav, EnemyType.Mite, EnemyType.Welder, EnemyType.Popper, EnemyType.Golem } },
        new Theme { rock = Mat.Regolith, second = Mat.Moss, low = Mat.Fungus, cave = 2, liquid = Mat.Water, liquid2 = Mat.Sludge, gas = Mat.Methane, gas2 = Mat.CO2,           // hollow asteroid
            fog = new Color(.08f, .11f, .03f), accent = Pink, lightA = new Color(.753f, .988f, .016f), lightB = new Color(.918f, .008f, .494f),
            fauna = new[] { EnemyType.Drifter, EnemyType.Mite, EnemyType.Popper, EnemyType.Spitter, EnemyType.Golem } },
        new Theme { rock = Mat.Metal, second = Mat.Basalt, low = Mat.Metal, cave = 2, liquid = Mat.Cryo, liquid2 = Mat.Acid, gas = Mat.Hydrogen, gas2 = Mat.Oxygen,            // reactor complex
            fog = new Color(.02f, .1f, .12f), accent = Acid, lightA = new Color(.1f, .95f, .85f), lightB = new Color(.753f, .988f, .016f),
            fauna = new[] { EnemyType.Drifter, EnemyType.Scav, EnemyType.Welder, EnemyType.Popper, EnemyType.Golem } },
        new Theme { rock = Mat.Metal, second = Mat.Rust, low = Mat.Rock, cave = 2, liquid = Mat.Hydrazine, liquid2 = Mat.Oil, gas = Mat.Hydrogen, gas2 = Mat.CO2,              // freighter wreck
            fog = new Color(.1f, .07f, .05f), accent = Orng, lightA = new Color(1f, .45f, .1f), lightB = new Color(.6f, .75f, 1f),
            fauna = new[] { EnemyType.Scav, EnemyType.Mite, EnemyType.Popper, EnemyType.Welder, EnemyType.Golem } },
        new Theme { rock = Mat.Ice, second = Mat.Rock, low = Mat.Regolith, cave = .56f, liquid = Mat.Cryo, liquid2 = Mat.Water, gas = Mat.CO2, gas2 = Mat.Methane,             // comet nucleus
            fog = new Color(.03f, .08f, .17f), accent = Acid, lightA = new Color(.4f, .75f, 1f), lightB = new Color(.9f, .95f, 1f),
            fauna = new[] { EnemyType.Drifter, EnemyType.Mite, EnemyType.Scav, EnemyType.Spitter, EnemyType.Golem } },
        new Theme { rock = Mat.Metal, second = Mat.Regolith, low = Mat.Rust, cave = 2, liquid = Mat.Sludge, liquid2 = Mat.Water, gas = Mat.Methane, gas2 = Mat.Oxygen,         // biodome
            fog = new Color(.05f, .12f, .06f), accent = Pink, lightA = new Color(.753f, .988f, .016f), lightB = new Color(1f, .8f, .4f),
            fauna = new[] { EnemyType.Mite, EnemyType.Drifter, EnemyType.Popper, EnemyType.Spitter, EnemyType.Golem } },
        new Theme { rock = Mat.Basalt, second = Mat.Crystal, low = Mat.Amber, cave = .5f, liquid = Mat.Acid, liquid2 = Mat.Water, gas = Mat.CO2, gas2 = Mat.Hydrogen,          // crystal geode
            fog = new Color(.11f, .03f, .17f), accent = Pink, lightA = new Color(.45f, .16f, 1f), lightB = new Color(.2f, .9f, 1f),
            fauna = new[] { EnemyType.Drifter, EnemyType.Mite, EnemyType.Welder, EnemyType.Spitter, EnemyType.Golem } },
        new Theme { rock = Mat.Basalt, second = Mat.Obsidian, low = Mat.Metal, cave = 2, liquid = Mat.Lava, liquid2 = Mat.Cryo, gas = Mat.Hydrogen, gas2 = Mat.Methane,        // foundry
            fog = new Color(.17f, .02f, .07f), accent = Pink, lightA = new Color(.918f, .008f, .494f), lightB = new Color(1f, .333f, 0f),
            fauna = new[] { EnemyType.Scav, EnemyType.Mite, EnemyType.Welder, EnemyType.Popper, EnemyType.Golem } },
    };

    Theme theme;                                       // the current level's
    public List<EnemyType> LevelCreatures() => enemies.ConvertAll(e => e.type);

    // the creatures this level can hold: the kind's fauna, cut down to what the layer has unlocked
    List<EnemyType> Fauna() => rules.fauna != null ? new List<EnemyType>(rules.fauna) : new List<EnemyType>(theme.fauna).FindAll(t => t.minLayer <= depth);

    // ---------- layout: cells joined to their neighbours, with a random walk down them, the way Spelunky lays out a level ----------
    // A station's town is a grid of halls under the landing; round the core lie rings of caves (Planet.cs). "Down" is a row or a ring
    // nearer the core, "sideways" is along it. The walk is the main path from the landing to the core; it drifts sideways far more
    // than it drops. Cells off the path become side rooms grown from rooms already joined (some joined twice, which makes loops),
    // claimed structures, or plain rock to dig through.
    enum CellUse { Rock, Path, Side, Structure, Town }

    class Layout
    {
        public List<Vector2> at = new List<Vector2>();
        public List<int> left = new List<int>(), right = new List<int>(), down = new List<int>(), up = new List<int>();     // -1: none
        public List<CellUse> use = new List<CellUse>();
        public List<bool> hall = new List<bool>();         // a town hall (straight walls); otherwise a cave
        public List<bool> upright = new List<bool>();      // the ground there is level with the world's axes, so a built set piece may stand
        public List<int> path = new List<int>(), side = new List<int>();
        public List<(int a, int b)> links = new List<(int, int)>(), shortcuts = new List<(int, int)>();
        public List<(int structure, int cell, int door)> claimed = new List<(int, int, int)>();      // door -1: none
        public int Add(Vector2 p, bool isHall, bool level)
        {
            at.Add(p); left.Add(-1); right.Add(-1); down.Add(-1); up.Add(-1); use.Add(CellUse.Rock); hall.Add(isHall); upright.Add(level);
            return at.Count - 1;
        }
        public bool Next(int a, int b) => left[a] == b || right[a] == b || down[a] == b || up[a] == b;
    }

    // a grid of halls, `cols` across centred on cx, rows from top down to bottom; returns the cells row by row
    int[,] Grid(Layout L, float cx, float top, float bottom, int cols, int rows)
    {
        var id = new int[cols, rows];
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
                id[c, r] = L.Add(new Vector2(cx + (c - (cols - 1) / 2f) * 16 + Span(-2, 2), Mathf.Lerp(top, bottom, rows == 1 ? 0 : r / (rows - 1f)) + Span(-1, 1)), true, true);
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
            {
                int i = id[c, r];
                if (c > 0) L.left[i] = id[c - 1, r];
                if (c < cols - 1) L.right[i] = id[c + 1, r];
                if (r > 0) L.up[i] = id[c, r - 1];
                if (r < rows - 1) L.down[i] = id[c, r + 1];
            }
        return id;
    }

    // the walk from `start`, then structures, side rooms and shortcuts
    void Walk(Layout L, int start)
    {
        int cur = start, sideways = 0;
        L.use[cur] = CellUse.Path; L.path.Add(cur);
        while (true)
        {
            int roll = rng.Next(5);                                // 2 in 5 one way, 2 in 5 the other, 1 in 5 down; a wall or a used cell means down
            int next = roll < 2 ? L.left[cur] : L.right[cur];
            if (roll == 4 || sideways >= 4 || next < 0 || L.use[next] != CellUse.Rock)
            {
                next = L.down[cur];
                if (next < 0 || L.use[next] != CellUse.Rock) break;          // the bottom (or nothing free below): the exit is under here
                sideways = 0;
            }
            else sideways++;
            L.use[next] = CellUse.Path; L.links.Add((cur, next)); L.path.Add(next); cur = next;
        }

        // required structures claim their cells first, so they are always there; a cell beside the path is best, so it can show through glass
        var rock = new List<int>();
        for (int i = 0; i < L.at.Count; i++) if (L.use[i] == CellUse.Rock) rock.Add(i);
        int PathBeside(int p) { foreach (int n in new[] { L.left[p], L.right[p] }) if (n >= 0 && L.use[n] == CellUse.Path) return n; return -1; }
        for (int s = 0; s < Structures.Length; s++)
        {
            if (!Applies(s) || !Structures[s].required && rng.NextDouble() >= Structures[s].chance) continue;
            var level = rock.FindAll(p => L.upright[p]);
            if (level.Count == 0) break;
            var pick = level.FindAll(p => PathBeside(p) >= 0);
            var from = pick.Count > 0 ? pick : level;
            int cell = from[rng.Next(from.Count)];
            rock.Remove(cell); L.use[cell] = CellUse.Structure;
            L.claimed.Add((s, cell, PathBeside(cell)));
        }

        // side rooms grow off rooms already joined; three passes in a random order let them chain into branches
        for (int pass = 0; pass < 3; pass++)
        {
            Shuffle(rock);
            foreach (int p in rock.ToArray())
            {
                var joined = new List<int>();
                foreach (int n in new[] { L.left[p], L.right[p], L.up[p], L.down[p] }) if (n >= 0 && (L.use[n] == CellUse.Path || L.use[n] == CellUse.Side)) joined.Add(n);
                if (joined.Count == 0 || rng.NextDouble() > .55) continue;
                Shuffle(joined);
                L.use[p] = CellUse.Side; L.side.Add(p); rock.Remove(p);
                L.links.Add((joined[0], p));
                if (joined.Count > 1 && rng.NextDouble() < .3) L.links.Add((joined[1], p));       // a second way in: a loop
            }
        }
        // shortcuts: two path rooms side by side that the walk only joins the long way round get a second, plugged way
        for (int i = 0; i < L.path.Count; i++)
            for (int j = i + 3; j < L.path.Count; j++)
                if (L.Next(L.path[i], L.path[j]) && rng.NextDouble() < .75) L.shortcuts.Add((L.path[i], L.path[j]));
    }

    void Shuffle<T>(List<T> list) { for (int i = list.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (list[i], list[j]) = (list[j], list[i]); } }

    // ---------- structures ----------
    // Set pieces a level holds (the list is in Variety.cs: the heart vault, and each kind's landmark). A required one claims a cell
    // off the main path before any side room is grown, so every level has it; the others take a free cell when their chance comes up.
    // To make a structure mandatory, set required.

    // builds structure s in its cell; false when the spot is taken (a cave or a hall is there), so the fallback runs instead
    bool BuildStructure(int s, Vector2 at, Vector2? door, ref Vector2 heartAt)
    {
        float away = door == null ? 0 : Mathf.Sign(at.x - door.Value.x);
        if (door != null) at.y = door.Value.y;                            // level with the room beside it
        for (int k = 0; ; k++)                                            // slide away from that room until clear of its hall
        {
            var box = new Rect(at.x - 5f, at.y - 3.5f, 10, 7);
            if (!reserved.Exists(r => r.Overlaps(box))) break;
            if (away == 0 || k == 14) return false;
            at.x += away * .5f;
        }
        if (Structures[s].name == "heart vault")
        {
            BuildVault(at, door, door == null ? 0 : Mathf.Sign(at.x - door.Value.x));
            heartAt = at; return true;
        }
        BuildLandmark(System.Array.Find(Landmarks, l => l.name == Structures[s].name), at, door, door == null ? 0 : Mathf.Sign(at.x - door.Value.x));
        landmark = Structures[s].name; return true;
    }

    // where a required structure goes when its cell could not take it: the heart in a crate, a landmark's vessel loose in a side room
    void StructureFallback(int s, List<Vector2> rooms, ref Vector2 heartAt)
    {
        var room = rooms[rng.Next(1, rooms.Count)];
        if (Structures[s].name == "heart vault") { var at = Vector2.zero; InRoom(room, () => at = BuildCrate(room)); heartAt = at; return; }
        InRoom(room, () => { float x = room.x - 3.5f; Vessel(System.Array.Find(Landmarks, l => l.name == Structures[s].name), x, Floor(x, room.y)); });
        landmark = Structures[s].name + " (loose)";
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
            if (rules.tunnel > 0) Worm(a, b, rules.tunnel * .9f, rules.tunnel * 1.25f);
            else for (float t = 0; t <= 1; t += .012f) Dig(Vector2.Lerp(a, b, t) + Random.insideUnitCircle * .35f, 2.1f, Mat.Air);
            return;
        }
        float h = mapKind == MapKind.Mine ? 1.5f : 1.7f;
        Corridor(Mathf.Min(a.x, b.x) - h, a.y - h, Mathf.Max(a.x, b.x) + h, a.y + h);                   // along, then down
        Corridor(b.x - h, Mathf.Min(a.y, b.y) - h, b.x + h, Mathf.Max(a.y, b.y) + h);
    }

    void Island(Vector2 c) => Dig(c + new Vector2(0, -4.4f), 4.2f, palRock, m => m == Mat.Air);

    // a sealed cargo crate in the fourth room, for the maps with no space for a vault
    Vector2 BuildCrate(Vector2 room)
    {
        float x = room.x + 3.5f, f = Floor(x, room.y);
        Block(x - 1.9f, f, x + 1.9f, f + 2.5f, Mat.Metal);
        Block(x - 1.5f, f + .4f, x + 1.5f, f + 2.1f, Mat.Air);
        Block(x - .6f, f + 2.1f, x + .6f, f + 2.5f, Mat.Glass);
        return Fw(new Vector2(x, f + 1.2f));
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
            case MapKind.Asteroid: put(Mat.Snow, 16, .8f, 2f); put(Mat.Amber, 6, .3f, .7f); break;
            case MapKind.Derelict: put(Mat.Scrap, 30, .5f, 1.2f); put(Mat.Sulfur, 12, .4f, 1f); break;
            case MapKind.Mine: put(Mat.Ore, 70, .5f, 1.4f); put(Mat.Sulfur, 10, .4f, 1f); put(Mat.Thermite, 6, .5f, 1f); put(Mat.RadOre, 4, .3f, .6f); break;
            case MapKind.Hollow: put(Mat.Amber, 22, .3f, .8f); put(Mat.Spores, 10, .6f, 1.4f); break;
            case MapKind.Reactor: put(Mat.Scrap, 12, .5f, 1.2f); put(Mat.Ash, 10, .8f, 1.8f); break;
            case MapKind.Wreck: put(Mat.Scrap, 30, .5f, 1.2f); put(Mat.Sulfur, 8, .4f, 1f); break;
            case MapKind.Comet: put(Mat.DryIce, 20, .5f, 1.4f); put(Mat.MethaneIce, 20, .5f, 1.4f); put(Mat.Cryo, 14, .6f, 1.4f); put(Mat.Snow, 20, .8f, 1.8f); break;
            case MapKind.Biodome: put(Mat.Spores, 10, .6f, 1.4f); put(Mat.Amber, 10, .3f, .8f); put(Mat.Sulfur, 6, .4f, 1f); break;
            case MapKind.Geode: put(Mat.Crystal, 40, .3f, .8f); put(Mat.Amber, 20, .3f, .8f); break;
            case MapKind.Foundry: put(Mat.Ash, 30, 1f, 2.4f); put(Mat.Sulfur, 10, .4f, 1f); break;
        }
    }
}
