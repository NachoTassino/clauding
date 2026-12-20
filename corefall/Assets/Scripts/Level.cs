using System.Collections.Generic;
using UnityEngine;

public enum Pick { Gold, Heart, Restore, Emitter, Spell, Perk, Portal, CoreHeart }

public partial class Game
{
    class Pickup
    {
        public Pick type; public Vector3 pos, vel; public GameObject go; public int price, value; public float life = 1e9f;
        public Emitter emitter; public Spell spell; public string perk;
        public float age;
    }
    class Particle { public GameObject go; public Vector3 vel; public float life; }
    class Popup { public Vector3 pos; public string text; public float t; public bool mine; }

    readonly List<Pickup> pickups = new List<Pickup>();
    readonly List<Particle> particles = new List<Particle>();
    readonly Stack<GameObject> spare = new Stack<GameObject>();
    readonly List<Popup> popups = new List<Popup>();
    Light flash; float flashLeft;
    Transform levelRoot;
    readonly List<(Vector2 a, Vector2 b, float reach, string name)> scenery = new List<(Vector2, Vector2, float, string)>();
    Vector3 exitPos;
    public Vector3 ExitPos => exitPos;
    float startY;
    float surface;                                 // above this line (in cells) is open sky; 0 underground
    World.Style style;
    Pickup near;

    public static readonly string[] LayerNames = { "Frost Crust", "Dead Refinery", "Bloom Hollows", "Molten Heart" };

    public static readonly (string id, string name, string text)[] Perks = {
        ("fireproof", "Thermal Weave", "Fire and lava cannot hurt you"),
        ("acidproof", "Corrosion Seal", "Acid and sludge cannot hurt you"),
        ("blastproof", "Blast Padding", "Explosions cannot hurt you"),
        ("tinker", "Field Bench", "Rearrange spells anywhere"),
        ("tank", "Twin Tanks", "Twice the jet fuel"),
        ("vampire", "Hemovore", "Nearby kills restore health"),
        ("spare", "Spare Life", "Survive one death"),
        ("greed", "Salvage Rights", "Double credits"),
        ("infinite", "Endless Charge", "Limited spells never run out"),
    };

    // ---------- level building ----------
    void Clear()
    {
        foreach (var e in enemies) Destroy(e.model);
        foreach (var s in shots) Destroy(s.go);
        foreach (var k in pickups) Destroy(k.go);
        foreach (var p in particles) { p.go.SetActive(false); spare.Push(p.go); }
        enemies.Clear(); shots.Clear(); pickups.Clear(); particles.Clear(); popups.Clear(); litTanks.Clear();
        near = null;
        if (levelRoot) Destroy(levelRoot.gameObject);
        world?.Destroy();
        lamps.Clear();
        levelRoot = new GameObject("Level").transform;
        scenery.Clear(); reserved.Clear();
    }

    int Rand(int a, int b) => rng.Next(a, b);

    void Ambience(Color fog, Color accent, int tune)
    {
        cam.backgroundColor = fog * .3f;
        var hue = fog / fog.maxColorComponent;
        style = new World.Style { accent = accent, tint = Color.Lerp(Color.white, hue, .12f), ambient = Color.Lerp(new Color(.24f, .25f, .28f), hue, .05f) * (inDeck ? 1.9f : 1), surface = surface, deck = inDeck };
        Shader.SetGlobalColor("_Accent", accent);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(.24f, .26f, .3f) + fog * .35f;
        RenderSettings.ambientEquatorColor = new Color(.15f, .16f, .19f) + fog * .2f;
        RenderSettings.ambientGroundColor = new Color(.1f, .09f, .11f) + fog * .2f;
        world.BuildView();
        track = tune;
    }

    // lights the models and, through the light map, the pixels around them
    void AddLight(Vector3 p, Color c, float range, float intensity = 1.7f)
    {
        float grey = (c.r + c.g + c.b) / 3;
        c = Color.Lerp(c, new Color(grey, grey, grey * 1.08f), .65f);            // lamps only hint at their colour
        var l = new GameObject("glow").AddComponent<Light>();
        l.transform.SetParent(levelRoot); l.transform.position = new Vector3(p.x, p.y, Plane - 1.5f);
        l.type = LightType.Point; l.color = c; l.range = range; l.intensity = intensity * .55f;           // models only need a tint
        lamps.Add(((Vector2)p, c * Mathf.Min(1.4f, intensity * .6f), range));
    }

    readonly List<(Vector2 at, Color color, float range)> lamps = new List<(Vector2, Color, float)>();
    static float Plane => World.S * .5f;                  // the depth everything solid lives at
    static Vector3 P(float x, float y, float z = 0) => new Vector3(x, y, Plane + z);
    static int Cell(float metres) => Mathf.RoundToInt(metres / World.S);
    void Dig(Vector2 at, float radius, Mat m, System.Func<Mat, bool> only = null) => world.Ball(new Vector3Int(Cell(at.x), Cell(at.y), 0), Cell(radius), m, only);
    void Block(float x0, float y0, float x1, float y1, Mat m) => world.Fill(Cell(x0), Cell(y0), 0, Cell(x1) - 1, Cell(y1) - 1, 0, m);
    float Span(float a, float b) => a + (float)rng.NextDouble() * (b - a);

    public int rebuilds;                                   // levels thrown away because they had no way to the exit

    public void LoadLevel()
    {
        var kind = forceKind >= 0 ? (MapKind)forceKind : PickKind();
        for (int tries = 0; ; tries++)
        {
            BuildLevel(kind);
            if (tries == 5 || Reachable(player.pos, exitPos)) break;
            rebuilds++;
        }
    }

    void BuildLevel(MapKind kind)
    {
        Clear();
        Random.InitState(rng.Next());
        const float wide_ = 64, tall = 88;
        var w = world = new World(Cell(wide_), Cell(tall), 1, rng.Next());
        w.TankLit = p => litTanks.Add(p);
        w.Blast = (p, r) => blasts.Add((p, r));
        inDeck = false;
        float top = depth == 0 ? 74 : tall - 1;                 // the first layer opens onto space
        surface = depth == 0 ? Cell(top) - 6 : 0;

        mapKind = kind;
        bool rect = IsRect(mapKind);
        var spawn = new Vector2(0, depth == 0 ? top : tall - 8);
        var L = MakeLayout(spawn.y - 9, 12);
        spawn.x = Mathf.Clamp(L.at[L.path[0].x, 0].x, 8, wide_ - 8);       // the landing sits above the first room of the walk
        float inward = spawn.x < wide_ / 2 ? 1 : -1;
        var look = MapLook(mapKind);                               // the layer's materials, unless the kind brings its own
        Mat rock = palRock = look.rock, second = palSecond = look.second, low = look.low;
        Mat liquid = new[] { Mat.Water, Mat.Hydrazine, Mat.Acid, Mat.Lava }[depth];
        Mat liquid2 = new[] { Mat.Cryo, Mat.Water, Mat.Sludge, Mat.Cryo }[depth];
        Mat gas = new[] { Mat.CO2, Mat.Hydrogen, Mat.Methane, Mat.Hydrogen }[depth];       // sealed in the rock until something breaks it open
        Mat gas2 = new[] { Mat.Methane, Mat.Oxygen, Mat.CO2, Mat.Methane }[depth];

        float off = Rand(0, 1000);
        float N(float u, float v, float f) => Mathf.PerlinNoise(u * f + off, v * f + off * .7f);
        for (int X = 0; X < w.W; X++)
        {
            float x = X * World.S;
            float ground = depth == 0 ? top + (Mathf.PerlinNoise(x * .11f + off, 1) - .5f) * 7 + (Mathf.PerlinNoise(x * .6f, 2) - .5f) * .8f : tall;
            if (depth == 0) ground = Mathf.Lerp(top, ground, Mathf.Clamp01((Mathf.Abs(x - spawn.x) - 8) / 3));      // a level landing site
            for (int Y = 0; Y < w.H; Y++)
            {
                float y = Y * World.S;
                bool edge = x < .5f || x > wide_ - .6f || y < .5f || depth > 0 && y > tall - .6f;
                if (!edge && y > ground) continue;
                float n = N(x, y, .12f) + (N(y + 40, x, .45f) - .5f) * .16f;
                float m = N(x + 77, y, .24f) + (N(y, x + 9, 1.1f) - .5f) * .1f;
                var mat = edge ? Mat.Hull : n > look.cave && y < ground - 1.2f ? Mat.Air : m > .64f ? second : m < .33f ? low : rock;
                if (mat != Mat.Air) w.Fill(X, Y, 0, X, Y, 0, mat);
            }
            if (depth == 0 && X > 1 && X < w.W - 2)          // snow lies on the crust
            {
                int g = Scan(X, w.H - 1, -1, w.H);
                if (g > 0 && w.Get(X, g, 0) != Mat.Hull) w.Fill(X, g + 1, 0, X, g + Rand(1, 4), 0, Mat.Snow);
            }
        }

        if (mapKind == MapKind.Hollow) Cavity();

        // ore, sand and liquid pockets
        Vector2 Anywhere() => new Vector2(Span(3, wide_ - 3), Span(4, top - 6));
        for (int i = 0; i < 140; i++) Dig(Anywhere(), Span(.25f, .7f), Mat.Ore, m => m != Mat.Air);
        for (int i = 0; i < 40; i++) Dig(Anywhere(), Span(.6f, 1.6f), Mat.Sand, m => m != Mat.Air);
        for (int i = 0; i < 36; i++) Dig(Anywhere(), Span(.8f, 2.4f), i % 3 == 0 ? liquid2 : liquid, m => m != Mat.Air);
        for (int i = 0; i < 18; i++) Dig(Anywhere(), Span(.5f, 1.3f), i % 3 == 0 ? gas2 : gas, m => m != Mat.Air);
        for (int i = 0; i < 30; i++) Dig(Anywhere(), Span(.35f, 1f), i % 2 == 0 ? Mat.DryIce : Mat.MethaneIce, m => m != Mat.Air);
        for (int i = 0; i < 3 + depth * 3; i++) Dig(Anywhere(), Span(.3f, .6f), Mat.RadOre, m => m != Mat.Air);
        for (int i = 0; i < 4 + depth * 2; i++) Dig(Anywhere(), Span(.5f, 1.1f), Mat.Thermite, m => m != Mat.Air);
        for (int i = 0; i < 4; i++) Dig(Anywhere(), Span(.5f, 1f), Mat.Lift, m => m != Mat.Air);
        // each layer has its own deposits
        void Deposits(Mat m, int n, float a, float b) { for (int i = 0; i < n; i++) Dig(Anywhere(), Span(a, b), m, c => c != Mat.Air); }
        if (depth == 0) Deposits(Mat.Snow, 24, .8f, 2f);
        if (depth == 1) { Deposits(Mat.Scrap, 30, .5f, 1.2f); Deposits(Mat.Sulfur, 12, .4f, 1f); }
        if (depth == 2) { Deposits(Mat.Amber, 22, .3f, .8f); Deposits(Mat.Spores, 10, .6f, 1.4f); Deposits(Mat.Sulfur, 10, .4f, 1f); }
        if (depth == 3) { Deposits(Mat.Ash, 30, 1f, 2.4f); Deposits(Mat.Amber, 8, .3f, .7f); }
        KindDeposits(Deposits);

        // rooms on the walk first (in order), then the side rooms; the exit lies under the last room of the walk
        var rooms = new List<Vector2>();
        foreach (var p in L.path) rooms.Add(L.at[p.x, p.y]);
        foreach (var p in L.side) rooms.Add(L.at[p.x, p.y]);
        var last = L.at[L.path[L.path.Count - 1].x, Rows - 1];
        var exit = new Vector2(last.x, 4);
        for (int i = 0; i < rooms.Count; i++)
        {
            var c = rooms[i];
            float size = Span(3.8f, 5.2f), hw = 0, hh = 0, floorY;
            if (rect)
            {
                (hw, hh) = HallSize(i);
                Block(c.x - hw, c.y - hh, c.x + hw, c.y + hh, Mat.Air);
                reserved.Add(new Rect(c.x - hw - 1, c.y - hh - 1, hw * 2 + 2, hh * 2 + 2));
                size = Mathf.Min(hw, 5f); floorY = c.y - hh;
            }
            else if (mapKind == MapKind.Hollow) { Dig(c, 4, Mat.Air); Island(c); size = 4f; floorY = c.y - .2f; }      // cells outside the cavity still get a pocket
            else
            {
                Dig(c, size, Mat.Air); Dig(c + Vector2.right * size * .8f, size * .75f, Mat.Air); Dig(c + Vector2.left * size * .8f, size * .75f, Mat.Air);
                floorY = c.y - size + 1;
            }
            if (i % 2 == 0)
            {
                if (rect) Dig(new Vector2(c.x + Span(-hw * .5f, hw * .5f), c.y - hh), Span(1.5f, 2.4f), i % 4 == 0 ? liquid : liquid2, m => m != Mat.Air);
                else if (mapKind != MapKind.Hollow) Dig(c + Vector2.down * size, size * .7f, i % 4 == 0 ? liquid : liquid2, m => m != Mat.Air);
            }
            else
            {
                // a wrecked deck plate with fuel tanks on it
                float y = floorY;
                Block(c.x - 3, y, c.x + 3, y + .35f, Mat.Metal);
                for (int j = 0; j < (depth == 1 ? 3 : 1); j++) { float tx = c.x + Span(-2.6f, 1.8f); Block(tx, y + .35f, tx + .8f, y + 1.35f, new[] { Mat.Tank, Mat.O2Tank, Mat.CryoTank }[Rand(0, 3)]); }
                if (i % 4 == 1)      // a room that still holds its air
                {
                    if (rect) Plate(c.x - hw, c.y - hh, c.x + hw, c.y + hh, Mat.Oxygen);
                    else Dig(c + Vector2.up * .5f, size * .9f, Mat.Oxygen, m => m == Mat.Air);
                }
            }
            if (!rect && mapKind != MapKind.Hollow) for (int j = 0; j < 3; j++) Dig(c + Random.insideUnitCircle.normalized * (size + .25f), .35f, Mat.Crystal, m => m != Mat.Air);
            if (mapKind == MapKind.Asteroid) Dress(i, c, size); else Furnish(i, c, size, hw, hh, floorY);
            AddLight(P(c.x, c.y + 1.2f), LightColors[depth][i % 2], 12);
        }
        // the ways between rooms go in after the furniture, so a deck plate or a planter never plugs a shaft
        Tunnel(depth == 0 ? new Vector2(spawn.x + inward * 11, top - .5f) : spawn, rooms[0], true);
        foreach (var (a, b) in L.links) Tunnel(L.at[a.x, a.y], L.at[b.x, b.y]);
        Tunnel(last, exit + Vector2.up * 2, true);

        // landing site
        if (depth > 0)
        {
            Dig(spawn, 5, Mat.Air);
            Block(spawn.x - 4, spawn.y - 3, spawn.x + 4, spawn.y - 2.4f, rock);
            Block(spawn.x - 3.5f, spawn.y - 2.4f, spawn.x + 3.5f, spawn.y + 2.6f, Mat.Air);
            spawn.y -= 2.4f;
            for (float t = 0; t <= 1; t += .012f) Dig(Vector2.Lerp(spawn + new Vector2(2, 1), rooms[0], t), 2.1f, Mat.Air, m => true);
            AddLight(P(spawn.x, spawn.y + 2), new Color(.7f, .72f, 1f), 9);
        }
        else
        {
            Block(Mathf.Max(.5f, spawn.x - 7.5f), top - 3, Mathf.Min(wide_ - .5f, spawn.x + 7), top, rock);
            AddLight(P(spawn.x, spawn.y + 2), new Color(.7f, .72f, 1f), 9, 1.2f);
            for (float t = 0; t <= 1; t += .012f) Dig(Vector2.Lerp(new Vector2(spawn.x + inward * 11, top + 1), rooms[0], t), 2.1f, Mat.Air);
        }
        AddLight(P(spawn.x - 4, spawn.y + 1), LightColors[depth][1], 8);
        AddLight(P(spawn.x + 5, spawn.y + 1), LightColors[depth][0], 8);

        // exit chamber
        Dig(exit + Vector2.up * 2, depth == 3 ? 8 : 5, Mat.Air);
        Block(exit.x - 7, .5f, exit.x + 7, exit.y - .5f, Mat.Hull);
        Block(exit.x - 5, exit.y - .5f, exit.x + 5, exit.y + 1.5f, Mat.Air);
        exitPos = P(exit.x, exit.y + .7f);
        AddLight(exitPos + Vector3.up * 2, Acid, 8);

        // a sealed vault holding the heart cell, with a glass bar you can see it through; break the glass to get in
        if (mapKind == MapKind.Hollow) Plate(7, 9, 57, 15, liquid);              // the cave floods at the bottom
        Vector2 heartAt = Vector2.zero;
        var placed = new HashSet<int>();
        foreach (var (s, cell, door) in L.claimed)
            if (BuildStructure(s, L.at[cell.x, cell.y], door == null ? (Vector2?)null : L.at[door.Value.x, door.Value.y], ref heartAt)) placed.Add(s);
        for (int s = 0; s < Structures.Length; s++)
            if (Structures[s].required && !placed.Contains(s)) StructureFallback(s, rooms, ref heartAt);     // e.g. no room for a vault: a sealed crate in a hall

        w.WakeAll();
        Decorate(spawn, rooms);
        Ambience(new[] { new Color(.07f, .05f, .17f), new Color(.17f, .05f, .03f), new Color(.08f, .11f, .03f), new Color(.17f, .02f, .07f) }[depth],
                 new[] { Acid, Orng, Pink, Pink }[depth], depth);

        player.pos = P(spawn.x, spawn.y + .05f);
        player.vel = Vector3.zero; player.burning = 0; aimAt = player.pos + new Vector3(4, 1.2f);
        startY = player.pos.y;

        var pool = depth == 0 ? new[] { EnemyType.Mite, EnemyType.Drifter, EnemyType.Scav }
                 : depth == 1 ? new[] { EnemyType.Scav, EnemyType.Popper, EnemyType.Welder, EnemyType.Mite }
                 : depth == 2 ? new[] { EnemyType.Spitter, EnemyType.Drifter, EnemyType.Popper, EnemyType.Mite }
                 : new[] { EnemyType.Golem, EnemyType.Welder, EnemyType.Popper, EnemyType.Scav };
        // the same number of creatures as before (nine rooms' worth), spread over however many rooms this layout has; never in the first room
        for (int j = 0; j < 9 * (2 + (depth + 1) / 2); j++)
            Spawn(pool[Rand(0, pool.Length)], FloorNear(rooms[Rand(1, rooms.Count)] + new Vector2(Span(-3, 3), 0)), 1 + .25f * depth);
        if (depth == 0) Spawn(EnemyType.Mite, FloorNear(spawn + new Vector2(inward * 13, 2)), 1);

        AddPickup(Pick.Heart, FloorNear(heartAt) + Vector3.up * .8f);
        // loot favours side rooms, so straying off the walk pays
        var loot = new List<Vector2>(rooms.GetRange(L.path.Count, L.side.Count)); Shuffle(loot);
        var walk = rooms.GetRange(1, L.path.Count - 1); Shuffle(walk); loot.AddRange(walk);
        for (int i = 0; i < 4; i++)
        {
            var at = loot[i % loot.Count];
            if (i < 2) AddPickup(Pick.Emitter, FloorNear(at + Vector2.right * 1.6f) + Vector3.up * .8f, emitter: Emitter.Random(depth, rng));
            else AddPickup(Pick.Spell, FloorNear(at + Vector2.left * 1.6f) + Vector3.up * .8f, spell: Spells.All[Rand(0, Spells.All.Length)]);
        }

        if (depth == 3) Spawn(EnemyType.Warden, exitPos + Vector3.up * 3, 1);
        else AddPickup(Pick.Portal, exitPos);
        Say("Layer " + (depth + 1) + ": " + LayerNames[depth] + " - " + KindNames[(int)mapKind], 5);
    }

    // The rest stop between layers: restore, shop, one perk, and a place to rebuild emitters.
    public void LoadDeck()
    {
        Clear();
        var w = world = new World(Cell(56), Cell(22), 1, rng.Next());
        inDeck = true; surface = 0;
        w.Fill(0, 0, 0, w.W - 1, w.H - 1, 0, Mat.Hull);
        Block(.6f, 3, 55.4f, 15, Mat.Air);
        Block(.6f, 2.6f, 55.4f, 3, Mat.Metal);
        for (float x = 4; x < 54; x += 9) { Block(x, 14.8f, x + 2, 15, Mat.Crystal); AddLight(P(x + 1, 12), (int)x % 2 == 0 ? Bone : Viol, 13, 1.6f); }
        AddLight(P(49, 4), Pink, 8);
        Ambience(new Color(.06f, .05f, .12f), Acid, 0);

        player.pos = P(4, 3.05f); player.vel = Vector3.zero; player.burning = 0; aimAt = player.pos + new Vector3(4, 1.2f);
        AddPickup(Pick.Restore, P(9, 3.9f));
        for (int i = 0; i < 3; i++) AddPickup(Pick.Emitter, P(14 + i * 2.8f, 3.9f), emitter: Emitter.Random(depth + 1, rng), price: 100 + depth * 60 + Rand(0, 60));
        for (int i = 0; i < 3; i++) { var s = Spells.All[Rand(0, Spells.All.Length)]; AddPickup(Pick.Spell, P(24 + i * 2.6f, 3.9f), spell: s, price: s.price); }
        var open = new List<(string id, string name, string text)>(Perks);
        open.RemoveAll(x => player.perks.Contains(x.id));
        for (int i = 0; i < 3 && open.Count > 0; i++)
        {
            int n = Rand(0, open.Count);
            AddPickup(Pick.Perk, P(34 + i * 3.6f, 3.9f), perk: open[n].id);
            open.RemoveAt(n);
        }
        AddPickup(Pick.Portal, P(49, 4.4f));
        Say("Safe deck. Rebuild your emitters with TAB, then take the lift down.", 7);
    }

    // feet position on the first floor below a point, or above it if the point is buried
    Vector3 FloorNear(Vector2 at)
    {
        int x = Mathf.Clamp(Cell(at.x), 10, world.W - 11), y = Mathf.Clamp(Cell(at.y), 10, world.H - 30);
        bool Ground(int Y) => world.Blocks(x, Y, 0) || World.Info[(int)world.Get(x, Y, 0)].kind == Kind.Liquid;
        while (y > 10 && !Ground(y - 1)) y--;
        bool Stuck() { for (int i = 0; i < 16; i++) if (world.Blocks(x, y + i, 0)) return true; return false; }
        while (y < world.H - 30 && Stuck()) y++;
        return P((x + .5f) * World.S, y * World.S + .02f);
    }

    // ---------- set pieces built into the rock ----------
    // y (cells) of the first solid cell from (x, y) going up (dir 1) or down (dir -1); -1 when there is none within the limit
    int Scan(int x, int y, int dir, int limit = 200)
    {
        for (int k = 0; k < limit; k++) { int Y = y + dir * k; if (Y < 0 || Y >= world.H) break; if (world.Blocks(x, Y, 0)) return Y; }
        return -1;
    }
    float Floor(float x, float y) { int g = Scan(Cell(x), Cell(y), -1); return g < 0 ? y : (g + 1) * World.S; }
    void Plate(float x0, float y0, float x1, float y1, Mat m) { for (int X = Cell(x0); X < Cell(x1); X++) for (int Y = Cell(y0); Y < Cell(y1); Y++) if (world.Get(X, Y, 0) == Mat.Air) world.Set(X, Y, 0, m); }
    // a pillar from the floor to the ceiling at x, if the cave there is not too tall
    void Column(float x, float y, Mat m, float half)
    {
        int cx = Cell(x), lo = Scan(cx, Cell(y), -1), hi = Scan(cx, Cell(y), 1);
        if (lo < 0 || hi < 0 || hi - lo > Cell(9)) return;
        world.Fill(cx - Cell(half), lo + 1, 0, cx + Cell(half), hi - 1, 0, m);
    }

    // what makes each layer read at a glance: frost has snow and ice pillars, the refinery catwalks and fuel pipes, the hollows moss and spores, the heart lava and obsidian
    void Dress(int i, Vector2 c, float size)
    {
        float Side() => Span(-size, size);
        switch (depth)
        {
            case 0:
            {
                for (int j = 0; j < 3; j++) { float x = c.x + Side(); Dig(new Vector2(x, Floor(x, c.y) + .1f), Span(.5f, 1.2f), Mat.Snow, m => m == Mat.Air); }
                for (int j = 0; j < 2; j++) Column(c.x + Side() * .9f, c.y, Mat.Ice, Span(.25f, .45f));
                break;
            }
            case 1:
            {
                float y = c.y - size * .3f, x0 = c.x - size * .5f, x1 = c.x + size * .5f;
                Plate(x0, y, x1, y + .3f, Mat.Metal);                                              // catwalk on posts
                for (float px = x0; px <= x1; px += size * .5f) Plate(px, Floor(px, y), px + .25f, y, Mat.Metal);
                int a = Cell(c.x - size * .8f), b = Cell(c.x + size * .8f);                        // fuel pipe under the ceiling
                for (int X = a; X <= b; X++)
                {
                    int ceil = Scan(X, Cell(c.y), 1); if (ceil < 0) continue;
                    for (int k = 1; k <= 7; k++)
                        if (world.Get(X, ceil - k, 0) == Mat.Air) world.Set(X, ceil - k, 0, k == 1 || k == 7 || X == a || X == b ? Mat.Metal : i % 2 == 0 ? Mat.Hydrazine : Mat.Water);
                }
                break;
            }
            case 2:
            {
                for (int j = 0; j < 3; j++) { float x = c.x + Side(); Dig(new Vector2(x, Floor(x, c.y) + .05f), Span(.6f, 1.3f), Mat.Moss, m => m == Mat.Air); }
                Dig(c + Random.insideUnitCircle * size * .4f + Vector2.up * .8f, Span(.9f, 1.5f), Mat.Spores, m => m == Mat.Air);
                break;
            }
            default:
            {
                float x = c.x + Span(-size * .5f, size * .5f);
                if (i % 2 == 0)
                {
                    Dig(new Vector2(x, Floor(x, c.y)), Span(1.1f, 1.7f), Mat.Lava, m => m == Mat.Air);
                    Column(x - 2.4f, c.y, Mat.Obsidian, .25f); Column(x + 2.4f, c.y, Mat.Obsidian, .25f);
                }
                float ax = c.x + Side();
                Dig(new Vector2(ax, Floor(ax, c.y) + .05f), Span(.8f, 1.6f), Mat.Ash, m => m == Mat.Air);
                break;
            }
        }
    }

    void BuildVault(Vector2 v, Vector2? room, float side)
    {
        Block(v.x - 4.2f, v.y - 2.8f, v.x + 4.2f, v.y + 2.8f, Mat.Metal);
        Block(v.x - 3.6f, v.y - 2.2f, v.x + 3.6f, v.y + 2.2f, Mat.Air);
        if (room != null)
        {
            float xa = room.Value.x + side * 5.2f, xb = v.x - side * 3.6f;
            Block(Mathf.Min(xa, xb), v.y - .7f, Mathf.Max(xa, xb), v.y + .7f, Mat.Glass);
        }
        else Block(v.x - 4.2f, v.y - .7f, v.x - 3.6f, v.y + .7f, Mat.Glass);      // only a porthole: dig in
        AddLight(P(v.x, v.y), Orng, 7);
    }

    static readonly Color[][] LightColors = { new[] { new Color(.322f, 0f, 1f), new Color(.4f, .75f, 1f) }, new[] { new Color(1f, .333f, 0f), new Color(.918f, .008f, .494f) },
        new[] { new Color(.753f, .988f, .016f), new Color(.918f, .008f, .494f) }, new[] { new Color(.918f, .008f, .494f), new Color(1f, .333f, 0f) } };

    // shortcut: scenery is not solid and outlives explosions; give it cell footprints if that shows
    void Decorate(Vector2 spawn, List<Vector2> rooms)
    {
        for (int i = 0; i < rooms.Count; i++)
        {
            var c = rooms[i];
            BuildBeacon(FloorNear(c + new Vector2(Span(-2.5f, 2.5f), 0)) + Vector3.forward * .7f, LightColors[depth][i % 2]);
            var top = P(c.x, c.y);
            while (!world.Solid(top) && top.y < c.y + 5) top.y += .2f;
            BuildCable(top + new Vector3(-2, 0, 1), top + new Vector3(2, -.1f, 1), 1.1f, i % 2 == 0 ? Ink : LightColors[depth][0]);
        }
        var landing = P(spawn.x, spawn.y);
        if (depth == 0)
        {
            BuildCraft(landing + new Vector3(-4.6f, 1.3f, 1.6f), 74);
        }
        foreach (float x in new[] { -2.4f, 2.6f }) BuildBeacon(landing + new Vector3(x, 0, .7f), x < 0 ? Pink : Acid);
    }

    Enemy Spawn(EnemyType t, Vector3 p, float scale)
    {
        var e = new Enemy { type = t, pos = p, hp = t.hp * scale, maxHp = t.hp * scale, half = Mathf.Min(.7f, t.size * .8f), height = t.height, flies = t.flies };
        p.z = Plane; e.pos = p; e.think = Random.value; e.model = BuildEnemy(t); e.model.transform.position = p;
        e.model.transform.rotation = Quaternion.Euler(0, Facing(t, Random.value < .5f ? -1 : 1), 0);
        e.rig = e.model.GetComponent<Rig>();
        enemies.Add(e);
        return e;
    }

    void OpenCore()
    {
        AddPickup(Pick.CoreHeart, exitPos);
        Say("The Warden falls. The Core Heart is exposed.", 8);
    }

    // ---------- pickups ----------
    Pickup AddPickup(Pick type, Vector3 pos, Emitter emitter = null, Spell spell = null, string perk = null, int price = 0)
    {
        pos.z = Plane;
        var k = new Pickup { type = type, pos = pos, emitter = emitter, spell = spell, perk = perk, price = price };
        var go = k.go = BuildPickup(type, spell, perk, emitter);
        go.transform.position = pos;
        go.transform.localScale = Vector3.zero;
        pickups.Add(k);
        return k;
    }

    void DropGold(Vector3 p, int value)
    {
        int n = Mathf.Clamp(value / 5, 1, 8);
        for (int i = 0; i < n; i++)
        {
            var k = AddPickup(Pick.Gold, p + Random.insideUnitSphere * .2f);
            k.value = Mathf.Max(1, value / n); k.life = 15;
            k.vel = Random.insideUnitSphere * 3 + Vector3.up * 3;
        }
    }

    void UpdatePickups(float dt)
    {
        near = null;
        float best = 1.8f;
        foreach (var k in pickups.ToArray())
        {
            if (!k.go) continue;                               // removed earlier in this pass
            float d = Vector3.Distance(k.pos, player.Mid);
            k.age += dt;
            float grown = Mathf.Min(1, k.age * 3.5f);
            k.go.transform.localScale = Vector3.one * (grown + Mathf.Sin(grown * Mathf.PI) * .25f);      // pops in with an overshoot
            if (k.type == Pick.Gold)
            {
                k.life -= dt;
                if (d < 2.5f) k.vel = (player.Mid - k.pos).normalized * 9;
                else k.vel.y -= 18 * dt;
                var next = k.pos + k.vel * dt;
                if (world.Solid(next)) k.vel = new Vector3(k.vel.x * .4f, -k.vel.y * .3f, k.vel.z * .4f); else k.pos = next;
                k.pos.z = Plane; k.vel.z = 0;
                k.go.transform.rotation = Quaternion.Euler(0, k.age * 420, 0);
                if (d < .7f) { player.gold += k.value * (player.perks.Contains("greed") ? 2 : 1); Play(Sound.Coin, .5f); Remove(k); continue; }
                if (k.life <= 0) { Remove(k); continue; }
                k.go.transform.position = k.pos;
                continue;
            }
            k.go.transform.position = k.pos + Vector3.up * Mathf.Sin(runTime * 2 + k.pos.x) * .12f;
            if (k.type == Pick.Portal) k.go.transform.position = k.pos;
            else k.go.transform.rotation = Quaternion.Euler(0, Mathf.Sin(runTime * 1.2f + k.pos.z) * 40, Mathf.Sin(runTime * 1.7f + k.pos.x) * 5);
            if (d < best) { best = d; near = k; }
            if (d < 1.1f && k.type == Pick.Heart) { player.maxHp += 25; player.hp = player.maxHp; Say("Heart cell: +25 maximum health, fully healed."); Play(Sound.Pickup); Remove(k); }
            else if (d < 1.1f && k.type == Pick.Restore)
            {
                player.hp = player.maxHp;
                foreach (var e in player.emitters) if (e != null) foreach (var s in e.slots) if (s != null) s.uses = s.spell.uses;
                foreach (var s in player.bag) if (s != null) s.uses = s.spell.uses;
                Say("Restored: full health, spells recharged."); Play(Sound.Pickup); Remove(k);
            }
        }
        if (near != null && input.interact) Use(near);
    }

    void Remove(Pickup k) { k.go.SetActive(false); Destroy(k.go); k.go = null; pickups.Remove(k); if (near == k) near = null; }

    void Use(Pickup k)
    {
        if (player.gold < k.price) { Say("Not enough credits."); return; }
        switch (k.type)
        {
            case Pick.Emitter:
                int slot = System.Array.IndexOf(player.emitters, null);
                if (slot < 0) slot = player.selected < 4 ? player.selected : 0;
                var old = player.emitters[slot];
                player.gold -= k.price; player.emitters[slot] = k.emitter; player.selected = slot;
                Remove(k);
                if (old != null) AddPickup(Pick.Emitter, player.Mid + Forward * 1.2f, emitter: old);
                break;
            case Pick.Spell:
                int free = player.bag.IndexOf(null);
                if (free < 0) { Say("Spell bag is full."); return; }
                player.gold -= k.price; player.bag[free] = new Slot(k.spell); Remove(k);
                Say(k.spell.name + " added to your spell bag (TAB).");
                break;
            case Pick.Perk:
                player.perks.Add(k.perk);
                if (k.perk == "tank") { player.flightMax *= 2; player.flight = player.flightMax; }
                Say(System.Array.Find(Perks, p => p.id == k.perk).text);
                foreach (var other in pickups.ToArray()) if (other.type == Pick.Perk) Remove(other);
                break;
            case Pick.Portal:
                Play(Sound.Portal);
                if (inDeck) { depth++; LoadLevel(); } else LoadDeck();
                return;
            case Pick.CoreHeart:
                state = State.Won; Play(Sound.Portal);
                return;
            default: return;
        }
        Play(Sound.Pickup);
    }

    // drips and flames on anyone who is wet, oiled, bloody or burning
    void UpdateStatusModel(Actor a)
    {
        if (a.burning > 0 && Random.value < .4f) Spark(a.Mid + Random.insideUnitSphere * .4f, Orng, Vector3.up * 1.5f, .3f, .1f);
        var drip = a.wet > 0 ? new Color(.1f, .25f, .8f) : a.oiled > 0 ? new Color(.12f, .06f, .03f) : a.bloody > 0 ? new Color(.4f, .01f, .02f) : Color.clear;
        if (drip.a > 0 && !a.inLiquid && Random.value < .15f) Spark(a.Mid + Random.insideUnitSphere * .35f, drip, Vector3.down * 2, .4f, .07f);
    }

    void Number(Vector3 p, float amount, bool mine) => popups.Add(new Popup { pos = p + Random.insideUnitSphere * .3f, text = Mathf.CeilToInt(amount).ToString(), t = .9f, mine = mine });

    void Flash(Vector3 p, Color c, float range)
    {
        if (!flash) { flash = new GameObject("flash").AddComponent<Light>(); flash.type = LightType.Point; }
        flash.transform.position = p; flash.color = c; flash.range = range; flashLeft = .25f;
    }

    void UpdateEffects(float dt)
    {
        for (int i = particles.Count - 1; i >= 0; i--)
        {
            var p = particles[i];
            p.life -= dt; p.vel.y -= 9 * dt;
            if (p.life <= 0) { p.go.SetActive(false); spare.Push(p.go); particles.RemoveAt(i); continue; }
            p.go.transform.position += p.vel * dt;
        }
        for (int i = popups.Count - 1; i >= 0; i--) { popups[i].t -= dt; popups[i].pos += Vector3.up * dt; if (popups[i].t <= 0) popups.RemoveAt(i); }
        if (flash) { flashLeft = Mathf.Max(0, flashLeft - dt); flash.intensity = flashLeft * 12; }
    }
}
