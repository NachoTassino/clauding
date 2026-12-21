using System.Collections.Generic;
using UnityEngine;

public enum Pick { Gold, Heart, Restore, Emitter, Spell, Perk, Portal, CoreHeart, Arrival }

public partial class Game
{
    class Pickup
    {
        public Pick type; public Vector3 pos, vel; public GameObject go; public int price, value; public float life = 1e9f;
        public Emitter emitter; public Spell spell; public string perk;
        public float age;
    }
    class Popup { public Vector3 pos; public string text; public float t; public bool mine; }

    readonly List<Pickup> pickups = new List<Pickup>();
    readonly List<Popup> popups = new List<Popup>();
    Vfx vfx;                                       // every particle effect: recipes in Vfx.cs
    public Vfx Effects => vfx;
    public List<Vector2> Rooms { get; private set; } = new List<Vector2>();   // this level's room centres, walk first
    (Vector2 at, Color color, float range) flash; float flashLeft;          // a blast's light, for a quarter second
    Transform levelRoot;
    readonly List<(Vector2 a, Vector2 b, float reach, string name)> scenery = new List<(Vector2, Vector2, float, string)>();
    Vector3 exitPos;
    public Vector3 ExitPos => exitPos;
    float surface;                                 // above this line (in cells) is open sky; 0 underground
    World.Style style;
    Pickup near;

    public static readonly string[] LayerNames = { "Outer Shell", "Mantle", "Deep Mantle", "Core" };      // depth only; the map kind is the place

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
        vfx.Clear();
        enemies.Clear(); shots.Clear(); pickups.Clear(); popups.Clear(); litTanks.Clear();
        near = null;
        if (levelRoot) Destroy(levelRoot.gameObject);
        world?.Destroy();
        lamps.Clear();
        levelRoot = new GameObject("Level").transform;
        scenery.Clear(); reserved.Clear();
        mod = Mod.None; lightScale = gravScale = 1; landmark = null; shortcuts = 0;
    }

    int Rand(int a, int b) => rng.Next(a, b);

    void Ambience(Color fog, Color accent, int tune, float dark = 1)
    {
        cam.backgroundColor = fog * .3f;
        var hue = fog / fog.maxColorComponent;
        style = new World.Style { accent = accent, tint = Color.Lerp(Color.white, hue, .12f), ambient = Color.Lerp(new Color(.24f, .25f, .28f), hue, .05f) * (inDeck ? 1.9f : 1) * dark, surface = surface, deck = inDeck };
        Shader.SetGlobalColor("_Accent", accent);
        world.BuildView();
        track = tune;
    }

    // a lamp in the light map, which lights the rock and the models alike
    void AddLight(Vector3 p, Color c, float range, float intensity = 1.7f)
    {
        p = Fw(p);
        float grey = (c.r + c.g + c.b) / 3;
        c = Color.Lerp(c, new Color(grey, grey, grey * 1.08f), .65f);            // lamps only hint at their colour
        lamps.Add(((Vector2)p, c * Mathf.Min(1.4f, intensity * .6f) * lightScale, range));
    }

    readonly List<(Vector2 at, Color color, float range)> lamps = new List<(Vector2, Color, float)>();
    static float Plane => World.S * .5f;                  // the depth everything solid lives at
    static Vector3 P(float x, float y, float z = 0) => new Vector3(x, y, Plane + z);
    static int Cell(float metres) => Mathf.RoundToInt(metres / World.S);
    void Dig(Vector2 at, float radius, Mat m, System.Func<Mat, bool> only = null) { at = Fw(at); world.Ball(new Vector3Int(Cell(at.x), Cell(at.y), 0), Cell(radius), m, only); }
    void Block(float x0, float y0, float x1, float y1, Mat m) => FillCells(Cell(x0), Cell(y0), Cell(x1) - 1, Cell(y1) - 1, m);
    // a box of cells in the room's frame (turned onto the world by quarter turns, so it stays a box)
    void FillCells(int x0, int y0, int x1, int y1, Mat m)
    {
        var a = Fc(x0, y0); var b = Fc(x1, y1);
        world.Fill(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), 0, Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y), 0, m);
    }
    float Span(float a, float b) => a + (float)rng.NextDouble() * (b - a);

    public string note;
    static int Count(World c, Mat m) { int n = 0; for (int gx = 0; gx < c.W; gx++) for (int gy = 0; gy < c.H; gy++) if (c.Get(gx, gy, 0) == m) n++; return n; }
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
        mapKind = kind;
        rules = RulesOf(kind); wakeRange = rules.wakeRange;
        StartMod();
        bool rect = IsRect(mapKind);
        var look = theme = Themes[(int)mapKind];
        PaintDecor();
        dressStyle = Rand(0, 4);
        Mat rock = palRock = look.rock, second = palSecond = look.second, low = look.low;
        Mat liquid = look.liquid, liquid2 = look.liquid2;

        // the body (Planet.cs): a disk in open space, the landing on top, the exit at the core
        radius = 100 * Scale;
        float side = 2 * (radius + 26);
        var w = world = new World(Cell(side), Cell(side), 1, rng.Next());
        core = new Vector2(w.W / 2, w.H / 2) * World.S;
        w.radial = true; w.core = core / World.S;
        w.TankLit = p => litTanks.Add(p);
        w.Blast = (p, r) => blasts.Add((p, r));
        w.Thud = (k, v) => PlayAt(v > 8 ? Sound.Boom : Sound.Hit, new Vector3(k.Centre.x, k.Centre.y, Plane));
        inDeck = false;
        ShapeGround(90 * Mathf.Deg2Rad, rect ? 11 : 8, rules.groundAmp);
        float top = core.y + radius;                                  // the landing's ground: level there
        surface = Cell(radius) - 6;                                   // on a planetoid, the radius where open sky begins
        ceilingR = Cell(groundMax + 9);
        var spawn = new Vector2(core.x, top);

        LayRock(rock, second, low);
        if (mapKind == MapKind.Hollow) Cavity();
        LayHardRock();
        LayStrata();

        // the layout: a station's town of halls under the landing, then rings of caves round and down to the core
        var L = new Layout();
        float coreRoom = depth == 3 ? 9 : 6;
        Rect town = default; int start = -1; int[] townFloor = null;
        if (rect)
        {
            int cols = radius >= 70 ? 3 : 2, rows = radius >= 70 ? 3 : 2;
            float t0 = top - 9, t1 = t0 - (rows - 1) * 12;
            var id = Grid(L, core.x, t0, t1, cols, rows);
            town = new Rect(core.x - cols * 8 - 7, t1 - 8, cols * 16 + 14, top - t1 + 12);
            start = id[rng.Next(cols), 0];
            townFloor = new int[cols]; for (int c = 0; c < cols; c++) townFloor[c] = id[c, rows - 1];
        }
        var rings = Rings(L, radius - 11, coreRoom + 6, 15, p => rect && town.Contains(p));
        int Nearest(System.Func<int, bool> ok, Vector2 p) { int best = -1; float bd = float.MaxValue; for (int c = 0; c < L.at.Count; c++) if (ok(c)) { float d = (L.at[c] - p).sqrMagnitude; if (d < bd) { bd = d; best = c; } } return best; }
        if (rect)                                                     // the town's lowest halls lead on into the first free ring below it
            foreach (int c in townFloor) L.down[c] = Nearest(k => !L.hall[k] && L.use[k] == CellUse.Rock && L.at[k].y < town.yMin + 4 && Vector2.Distance(L.at[k], core) < Vector2.Distance(L.at[c], core) - 6, L.at[c]);
        else start = Nearest(k => rings.Count > 0 && rings[0].Contains(k), spawn);
        if (start < 0) start = L.Add(spawn + Vector2.down * 10, false, true);      // a body too small for any ring: one room under the landing
        Walk(L, start);

        // rooms on the walk first (in order), then the side rooms; the exit lies past the last room of the walk
        var rooms = Rooms = new List<Vector2>(); var cellOf = new List<int>();
        foreach (int c in L.path) { rooms.Add(L.at[c]); cellOf.Add(c); }
        foreach (int c in L.side) { rooms.Add(L.at[c]); cellOf.Add(c); }
        int last = L.path[L.path.Count - 1];
        var furnish = new List<(Vector2 c, float hw, float hh, bool hall)>();      // each room's centre and half size, for its props and decor
        void Room(int i, Vector2 c, bool hall)
        {
            float size = Span(3.8f, 5.2f), hw = 0, hh = 0, floorY;
            if (hall)
            {
                (hw, hh) = HallSize(i);
                Block(c.x - hw, c.y - hh, c.x + hw, c.y + hh, Mat.Air);
                reserved.Add(new Rect(c.x - hw - 1, c.y - hh - 1, hw * 2 + 2, hh * 2 + 2));
                size = Mathf.Min(hw, 5f); floorY = c.y - hh;
                Shape(i, c, hw, hh, floorY);
            }
            else if (mapKind == MapKind.Hollow) { Dig(c, 4, Mat.Air); Island(c); size = 4f; floorY = c.y - .2f; }      // cells outside the cavity still get a pocket
            else if (rules.tunnel > 0) { size = 3.2f; Chamber(c, size); floorY = Floor(c.x, c.y); }               // low, wide, uneven
            else
            {
                if (rng.NextDouble() < .6) { Wander(c, size); floorY = Floor(c.x, c.y); }
                else
                {
                    Dig(c, size, Mat.Air); Dig(c + Vector2.right * size * .8f, size * .75f, Mat.Air); Dig(c + Vector2.left * size * .8f, size * .75f, Mat.Air);
                    floorY = c.y - size + 1;
                }
            }
            if (i % 2 == 0)
            {
                if (hall) Dig(new Vector2(c.x + Span(-hw * .5f, hw * .5f), c.y - hh), Span(1.5f, 2.4f), i % 4 == 0 ? liquid : liquid2, m => m != Mat.Air);
                else if (rules.pools != null) Dig(new Vector2(c.x + Span(-size, size) * .6f, floorY + .1f), Span(.9f, 1.5f), rules.pools[(i / 2) % rules.pools.Length], m => m != Mat.Air);      // a pool sunk in the floor
                else if (mapKind != MapKind.Hollow) Dig(c + Vector2.down * size, size * .7f, i % 4 == 0 ? liquid : liquid2, m => m != Mat.Air);
            }
            else if (rules.tunnel <= 0)
            {
                Block(c.x - 3, floorY, c.x + 3, floorY + .35f, Mat.Metal);          // a wrecked deck plate (the props go on it below)
                if (i % 4 == 1)      // a room that still holds its air
                {
                    if (hall) Plate(c.x - hw, c.y - hh, c.x + hw, c.y + hh, Mat.Oxygen);
                    else Dig(c + Vector2.up * .5f, size * .9f, Mat.Oxygen, m => m == Mat.Air);
                }
            }
            if (!hall && mapKind != MapKind.Hollow) for (int j = 0, n = rules.tunnel > 0 ? (rng.Next(3) == 0 ? 1 : 0) : 3; j < n; j++) Dig(c + Random.insideUnitCircle.normalized * (size + .25f), .35f, Mat.Crystal, m => m != Mat.Air);
            if (mapKind == MapKind.Asteroid) { if (rules.tunnel > 0) Scatter(c, size); else Dress(i, c, size); } else Furnish(i, c, size, hw, hh, floorY);
            furnish.Add((c, hall ? hw : size, hall ? hh : size, hall));
            if (rules.roomLamps) AddLight(P(c.x, c.y + 1.2f), Lamp(i), 12);
        }
        for (int i = 0; i < rooms.Count; i++) { int k = i; var c = rooms[k]; bool hall = rect && L.hall[cellOf[k]]; InRoom(c, () => Room(k, c, hall)); }

        // the landing (a pad on the surface) or a station's gate; a bore or a shaft leads down to the first room
        var exit = core;
        float inward = rooms[0].x < spawn.x ? -1 : 1;
        if (rect) spawn = BuildGate(spawn, rooms[0]);
        else
        {
            Block(spawn.x - 7.5f, top - 3, spawn.x + 7, top, rock);
            if (rules.dugEntrance) DugEntrance(spawn.x + inward * 11, rooms[0]);
            else for (float t = 0; t <= 1; t += .012f) Dig(Vector2.Lerp(new Vector2(spawn.x + inward * 11, top + 1), rooms[0], t), 2.1f, Mat.Air);
        }
        AddLight(P(spawn.x, spawn.y + 2), new Color(.7f, .72f, 1f), 9, 1.2f);
        AddLight(P(spawn.x - 4, spawn.y + 1), Lamp(1), 8);
        AddLight(P(spawn.x + 5, spawn.y + 1), Lamp(0), 8);

        // the ways between rooms go in after the furniture, so a deck plate or a planter never plugs a shaft
        foreach (var (a, b) in L.links) Tunnel(L.at[a], L.at[b], !(L.hall[a] && L.hall[b]));
        var lastAt = L.at[last];
        Tunnel(lastAt, core + (lastAt - core).normalized * (coreRoom - 1), true);
        if (mapKind != MapKind.Hollow) foreach (var (a, b) in L.shortcuts) Shortcut(L.at[a], L.at[b], !(L.hall[a] && L.hall[b]));

        // the exit chamber round the core: a small sphere of plating at its heart, the gate standing on top of it
        Dig(core, coreRoom, Mat.Air);
        Dig(core, 2.4f, Mat.Hull);
        if (mapKind == MapKind.Hollow) Dig(core, 3.6f, liquid, m => m == Mat.Air);       // the cave drains to the core: a pool round the sphere
        exitPos = P(core.x, core.y + 2.4f + 1.3f);
        AddLight(exitPos + Vector3.up * 2, Acid, 8);
        AddLight(P(core.x, core.y - 4), Lamp(0), 7);
        if (rules.passage > 0) SmoothWalls(2, 3);                                     // before props and pits go on the floors
        if (rules.lavaPits > 0) LavaPits(rooms, L.path.Count, L.side.Count, rules.lavaPits);

        // props and decor after the tunnels, so no tunnel cuts one in half (a prop never stands over a gap, so it plugs nothing)
        foreach (var (c, hw, hh, hall) in furnish)
            InRoom(c, () => { PlaceProps(c, hw, hall ? Rand(2, 4) : Rand(1, 3)); PlaceDecor(c, hw, hh, Rand(2, 5), hall); });

        // a sealed vault holding the heart cell, with a glass bar you can see it through; break the glass to get in
        Vector2 heartAt = Vector2.zero;
        var placed = new HashSet<int>();
        foreach (var (s, cell, door) in L.claimed)
            if (BuildStructure(s, L.at[cell], door < 0 ? (Vector2?)null : L.at[door], ref heartAt)) placed.Add(s);
        for (int s = 0; s < Structures.Length; s++)
            if (Applies(s) && Structures[s].required && !placed.Contains(s)) StructureFallback(s, rooms, ref heartAt);     // e.g. no room for a vault: a sealed crate in a hall
        ApplyMod(furnish.ConvertAll(f => (f.c, f.hw, f.hh)));
        int glass = 0; for (int gx = 0; gx < w.W; gx++) for (int gy = 0; gy < w.H; gy++) if (w.Get(gx, gy, 0) == Mat.Glass) glass++;
        note = "vault " + placed.Contains(0) + ", rooms " + rooms.Count + ", claimed " + L.claimed.Count + ", heart at " + heartAt + ", glass " + glass + ", metal " + Count(w, Mat.Metal);

        w.WakeAll();
        Decorate(spawn, rooms);
        Ambience(theme.fog, theme.accent, depth, rules.ambient);                // the music is the layer's: it grows tenser with depth

        player.pos = P(spawn.x, spawn.y + .05f);
        player.vel = Vector3.zero; player.burning = 0; aimAt = player.pos + new Vector3(4, 1.2f);
        player.Orient(world); camRoll = 0;
        // from the second layer on you arrive through a gate that closes behind you; on the first the hauler sets you down
        if (depth > 0) { var gate = AddPickup(Pick.Arrival, player.pos + player.up * 1.3f - player.right * 1.8f); gate.life = 4; }

        // the kind says which creatures live here, the layer which of them are unlocked, how many and how tough
        var pool = Fauna();
        int creatures = rules.creatures >= 0 ? rules.creatures : Mathf.RoundToInt(9 * (2 + (depth + 1) / 2) * Mathf.Max(1, rooms.Count / 20f));
        for (int j = 0; j < creatures && rooms.Count > 1; j++)                 // spread over all rooms but the first
            Spawn(pool[Rand(0, pool.Count)], FloorNear(rooms[Rand(1, rooms.Count)] + Random.insideUnitCircle * 3), 1 + .25f * depth);
        if (depth == 0 && rules.creatures < 0) Spawn(pool[0], FloorNear(spawn + new Vector2(inward * 13, 2)), 1);            // a first, mild one near the landing

        AddPickup(Pick.Heart, FloorNear(heartAt) + UpAt(heartAt) * .8f);
        // loot favours side rooms, so straying off the walk pays
        var loot = new List<Vector2>(rooms.GetRange(L.path.Count, L.side.Count)); Shuffle(loot);
        var walk = rooms.GetRange(1, L.path.Count - 1); Shuffle(walk); loot.AddRange(walk);
        if (loot.Count == 0) loot.Add(rooms[0]);
        int emitters = Rand(rules.emittersMin, rules.emittersMax + 1);
        for (int i = 0, total = emitters + (rules.looseSpells ? 2 : 0); i < total; i++)
        {
            var at = loot[i % loot.Count];
            if (i < emitters) AddPickup(Pick.Emitter, FloorNear(at + Vector2.right * 1.6f) + UpAt(at) * .8f, emitter: Emitter.Random(depth, rng));
            else AddPickup(Pick.Spell, FloorNear(at + Vector2.left * 1.6f) + UpAt(at) * .8f, spell: Spells.All[Rand(0, Spells.All.Length)]);
        }

        if (depth == 3) Spawn(EnemyType.Warden, exitPos + Vector3.up * 3, 1);
        else AddPickup(Pick.Portal, exitPos);
        Say("Layer " + (depth + 1) + ": " + LayerNames[depth] + " - " + KindNames[(int)mapKind] + (mod == Mod.None ? "" : " (" + ModName + ")"), 5);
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

    // ---------- set pieces built into the rock ----------
    // y (cells) of the first solid cell from (x, y) going up (dir 1) or down (dir -1); -1 when there is none within the limit
    int Scan(int x, int y, int dir, int limit = 200)
    {
        for (int k = 0; k < limit; k++) { int Y = y + dir * k; var w = Fc(x, Y); if (!world.In(w.x, w.y, 0)) break; if (world.Blocks(w.x, w.y, 0)) return Y; }
        return -1;
    }
    float Floor(float x, float y) { int g = Scan(Cell(x), Cell(y), -1); return g < 0 ? y : (g + 1) * World.S; }
    void Plate(float x0, float y0, float x1, float y1, Mat m) { for (int X = Cell(x0); X < Cell(x1); X++) for (int Y = Cell(y0); Y < Cell(y1); Y++) { var w = Fc(X, Y); if (world.Get(w.x, w.y, 0) == Mat.Air) world.Set(w.x, w.y, 0, m); } }
    // a pillar from the floor to the ceiling at x, if the cave there is not too tall
    void Column(float x, float y, Mat m, float half)
    {
        int cx = Cell(x), lo = Scan(cx, Cell(y), -1), hi = Scan(cx, Cell(y), 1);
        if (lo < 0 || hi < 0 || hi - lo > Cell(9)) return;
        FillCells(cx - Cell(half), lo + 1, cx + Cell(half), hi - 1, m);
    }

    // a plain asteroid comes in one of four looks, rolled per level: frost (snow and ice pillars), refinery (catwalks and fuel pipes),
    // bloom (moss and spores) or molten (lava and obsidian)
    int dressStyle;
    void Dress(int i, Vector2 c, float size)
    {
        float Side() => Span(-size, size);
        switch (dressStyle)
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
                    {
                        var w = Fc(X, ceil - k);
                        if (world.Get(w.x, w.y, 0) == Mat.Air) world.Set(w.x, w.y, 0, k == 1 || k == 7 || X == a || X == b ? Mat.Metal : i % 2 == 0 ? Mat.Hydrazine : Mat.Water);
                    }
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

    Color Lamp(int i) => i % 2 == 0 ? theme.lightA : theme.lightB;           // the kind's two lamp colours, alternating

    // shortcut: scenery is not solid and outlives explosions; give it cell footprints if that shows
    void Decorate(Vector2 spawn, List<Vector2> rooms)
    {
        for (int i = 0; i < rooms.Count; i++)
        {
            var c = rooms[i];
            if (Mathf.Abs(Vector2.SignedAngle(Vector2.up, c - core)) > 35) continue;      // 3D scenery stands upright: only rooms near the top
            BuildBeacon(FloorNear(c + new Vector2(Span(-2.5f, 2.5f), 0)) + Vector3.forward * .7f, Lamp(i));
            var top = P(c.x, c.y);
            while (!world.Solid(top) && top.y < c.y + 5) top.y += .2f;
            BuildCable(top + new Vector3(-2, 0, 1), top + new Vector3(2, -.1f, 1), 1.1f, i % 2 == 0 ? Ink : Lamp(0));
        }
        var landing = P(spawn.x, spawn.y);
        if (depth == 0)
        {
            BuildCraft(landing + new Vector3(-4.6f, .78f, 1.6f), 74);
        }
        foreach (float x in new[] { -2.4f, 2.6f }) BuildBeacon(landing + new Vector3(x, 0, .7f), x < 0 ? Pink : Acid);
    }

    Enemy Spawn(EnemyType t, Vector3 p, float scale)
    {
        var e = new Enemy { type = t, pos = p, hp = t.hp * scale, maxHp = t.hp * scale, half = Mathf.Min(.7f, t.size * .8f), height = t.height, flies = t.flies };
        p.z = Plane; e.pos = p; e.think = Random.value; e.model = BuildEnemy(t); e.model.transform.position = p;
        e.Orient(world);
        e.model.transform.rotation = Upright(e.up) * Quaternion.Euler(0, Facing(t, Random.value < .5f ? -1 : 1), 0);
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
        p = Fw(p);                                         // dropped by a room's builder: that room's frame
        int n = Mathf.Clamp(value / 5, 1, 8);
        for (int i = 0; i < n; i++)
        {
            var k = AddPickup(Pick.Gold, p + Random.insideUnitSphere * .2f);
            k.value = Mathf.Max(1, value / n); k.life = 15;
            k.vel = Random.insideUnitSphere * 3 + UpAt(p) * 3;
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
                else k.vel -= UpAt(k.pos) * 18 * dt;
                var next = k.pos + k.vel * dt;
                var u = UpAt(k.pos); float into = Vector3.Dot(k.vel, u);
                if (world.Solid(next)) k.vel = (k.vel - u * into) * .4f - u * into * .3f; else k.pos = next;
                k.pos.z = Plane; k.vel.z = 0;
                k.go.transform.rotation = Upright(u) * Quaternion.Euler(0, k.age * 420, 0);
                if (d < .7f) { player.gold += k.value * (player.perks.Contains("greed") ? 2 : 1); Play(Sound.Coin, .5f); Remove(k); continue; }
                if (k.life <= 0) { Remove(k); continue; }
                k.go.transform.position = k.pos;
                continue;
            }
            var up = UpAt(k.pos);
            k.go.transform.position = k.pos + up * Mathf.Sin(runTime * 2 + k.pos.x) * .12f;
            if (k.type == Pick.Arrival)          // the gate you came through: it shrinks away and closes behind you
            {
                k.life -= dt;
                k.go.transform.SetPositionAndRotation(k.pos, Upright(up));
                k.go.transform.localScale = Vector3.one * Mathf.Min(grown, Mathf.Clamp01(k.life / .6f));
                if (k.life <= 0) Remove(k);
                continue;
            }
            if (k.type == Pick.Portal) k.go.transform.SetPositionAndRotation(k.pos, Upright(up));
            else k.go.transform.rotation = Upright(up) * Quaternion.Euler(0, Mathf.Sin(runTime * 1.2f + k.pos.z) * 40, Mathf.Sin(runTime * 1.7f + k.pos.x) * 5);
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
        if (a.burning > 0 && Random.value < .4f) Spark(a.Mid + Random.insideUnitSphere * .4f, Orng, a.up * 1.5f, .3f, .1f);
        var drip = a.wet > 0 ? new Color(.1f, .25f, .8f) : a.oiled > 0 ? new Color(.12f, .06f, .03f) : a.bloody > 0 ? new Color(.4f, .01f, .02f) : Color.clear;
        if (drip.a > 0 && !a.inLiquid && Random.value < .15f) Spark(a.Mid + Random.insideUnitSphere * .35f, drip, -a.up * 2, .4f, .07f);
    }

    void Number(Vector3 p, float amount, bool mine) => popups.Add(new Popup { pos = p + Random.insideUnitSphere * .3f, text = Mathf.CeilToInt(amount).ToString(), t = .9f, mine = mine });

    void Flash(Vector3 p, Color c, float range)
    {
        flash = ((Vector2)p, c, range); flashLeft = .25f;
    }

    void UpdateEffects(float dt)
    {
        for (int i = popups.Count - 1; i >= 0; i--) { popups[i].t -= dt; popups[i].pos += UpAt(popups[i].pos) * dt; if (popups[i].t <= 0) popups.RemoveAt(i); }
        flashLeft = Mathf.Max(0, flashLeft - dt);
    }
}
