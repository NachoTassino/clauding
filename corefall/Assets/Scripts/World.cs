using System;
using System.Collections.Generic;
using UnityEngine;

public enum Mat : byte { Air, Rock, Regolith, Metal, Hull, Ice, Fungus, Crystal, Ore, Tank, Sand, Water, Oil, Acid, Lava, Blood, Sludge, Fire, Smoke, Steam,
    Oxygen, Hydrogen, Methane, CO2, Plasma, Thermite, Cryo, Hydrazine, Lift, DryIce, MethaneIce, RadOre, O2Tank, CryoTank,
    Snow, Basalt, Obsidian, Rust, Scrap, Moss, Spores, Amber, Sulfur, Ash, Glass, Drum, Crate, Rubble, Bedrock }
public enum Kind { Empty, Solid, Powder, Liquid, Gas, Fire }

public struct MatInfo
{
    public Kind kind; public Color color; public int durability; public bool flammable; public float density, glow, hp;      // hp: how much of a blast's energy the cell uses up (1 normal; less is brittle)
    public MatInfo(Kind k, float r, float g, float b, float a = 1, int dur = 0, bool flam = false, float den = 0, float glow = 0, float hp = 1)
    { kind = k; color = new Color(r, g, b, a); durability = dur; flammable = flam; density = den; this.glow = glow; this.hp = hp; }
}

// Cell world, one cell thick in play (D == 1): terrain, falling powder, flowing liquids, gases, fire and their reactions.
// Space rules: flame needs an oxidiser (oxygen, or a fuel that carries its own), heat comes from plasma and slag, cold from cryo and ice.
public partial class World
{
    public const float S = 1f / 15;       // metres per cell: two screen pixels at the 360-line picture

    public static readonly MatInfo[] Info = {
        new MatInfo(Kind.Empty, 0,0,0,0),
        new MatInfo(Kind.Solid, .23f,.22f,.29f, dur:2),          // rock
        new MatInfo(Kind.Solid, .31f,.22f,.27f, dur:1),          // regolith
        new MatInfo(Kind.Solid, .66f,.66f,.70f, dur:3),          // metal
        new MatInfo(Kind.Solid, .15f,.15f,.19f, dur:99),         // hull
        new MatInfo(Kind.Solid, .72f,.80f,.93f, dur:1, hp:.5f),          // ice
        new MatInfo(Kind.Solid, .70f,.03f,.44f, dur:1, flam:true, glow:.12f),
        new MatInfo(Kind.Solid, .75f,.99f,.02f, dur:2, glow:1.6f),   // crystal
        new MatInfo(Kind.Solid, 1f,.72f,.10f, dur:2, glow:.5f),  // ore
        new MatInfo(Kind.Solid, 1f,.33f,0f, dur:1, flam:true, glow:.12f),   // hydrazine tank
        new MatInfo(Kind.Powder, .82f,.78f,.68f, dur:1, den:5),
        new MatInfo(Kind.Liquid, .06f,.30f,1f, .55f, den:2),
        new MatInfo(Kind.Liquid, .09f,.05f,.07f, .93f, flam:true, den:1.5f),
        new MatInfo(Kind.Liquid, .72f,1f,.02f, .72f, den:2.5f),
        new MatInfo(Kind.Liquid, 1f,.30f,.01f, den:4, glow:2.4f),   // molten slag
        new MatInfo(Kind.Liquid, .42f,.01f,.05f, .86f, den:2.1f),
        new MatInfo(Kind.Liquid, .36f,.48f,.10f, .85f, den:2.2f),
        new MatInfo(Kind.Fire, 1f,.42f,.04f, .85f),
        new MatInfo(Kind.Gas, .22f,.20f,.27f, .30f),
        new MatInfo(Kind.Gas, .80f,.84f,.92f, .24f),
        new MatInfo(Kind.Gas, .55f,.80f,1f, .14f, den:1f),                    // oxygen
        new MatInfo(Kind.Gas, .90f,.95f,1f, .08f, flam:true, den:.1f),        // hydrogen
        new MatInfo(Kind.Gas, .55f,.85f,.45f, .16f, flam:true, den:.5f),      // methane
        new MatInfo(Kind.Gas, .75f,.75f,.80f, .20f, den:1.6f),                // carbon dioxide
        new MatInfo(Kind.Gas, .72f,.50f,1f, .70f, den:.05f, glow:2f),         // plasma
        new MatInfo(Kind.Powder, .75f,.38f,.28f, dur:1, flam:true, den:6, glow:.1f),   // thermite
        new MatInfo(Kind.Liquid, .45f,.85f,1f, .62f, den:1.8f),               // cryo coolant
        new MatInfo(Kind.Liquid, .80f,.45f,.85f, .80f, flam:true, den:1.7f, glow:.3f), // hydrazine
        new MatInfo(Kind.Liquid, .55f,1f,.90f, .70f, den:-1f, glow:.4f),      // lift gel
        new MatInfo(Kind.Solid, .86f,.90f,.95f, dur:1),                       // dry ice
        new MatInfo(Kind.Solid, .62f,.80f,.70f, dur:1),                       // methane ice
        new MatInfo(Kind.Solid, .40f,.90f,.20f, dur:2, glow:1.2f),            // radioactive ore
        new MatInfo(Kind.Solid, .35f,.62f,.80f, dur:1),                       // oxygen tank
        new MatInfo(Kind.Solid, .70f,.85f,.95f, dur:1),                       // cryo tank
        new MatInfo(Kind.Powder, .90f,.94f,1f, dur:1, den:3),                 // snow: melts to water near heat
        new MatInfo(Kind.Solid, .19f,.15f,.18f, dur:3),                       // basalt: what slag sets into
        new MatInfo(Kind.Solid, .09f,.05f,.15f, dur:3, glow:.18f),            // obsidian: slag quenched by water
        new MatInfo(Kind.Solid, .55f,.27f,.13f, dur:1, hp:.5f),                       // rust: metal after acid
        new MatInfo(Kind.Powder, .50f,.44f,.40f, dur:1, den:6),               // scrap metal, conducts
        new MatInfo(Kind.Solid, .30f,.58f,.12f, dur:1, flam:true, glow:.10f), // moss
        new MatInfo(Kind.Gas, .85f,1f,.45f, .20f, flam:true, den:.6f, glow:.7f), // spores
        new MatInfo(Kind.Solid, 1f,.60f,.06f, dur:2, glow:.5f),               // amber
        new MatInfo(Kind.Powder, .95f,.88f,.16f, dur:1, flam:true, den:4, glow:.08f), // sulfur
        new MatInfo(Kind.Powder, .30f,.29f,.32f, dur:1, den:3),               // ash
        new MatInfo(Kind.Solid, .60f,.86f,.95f, dur:1, glow:.04f, hp:.5f),            // glass: sand that met heat
        new MatInfo(Kind.Solid, .45f,.60f,.72f, dur:1),                      // drum: a barrel's painted shell, any shot opens it
        new MatInfo(Kind.Solid, .50f,.47f,.26f, dur:2),                       // crate: olive cargo plating
        new MatInfo(Kind.Powder, .27f,.25f,.31f, dur:1, den:6),               // rubble: what a broken piece of rock falls to
        new MatInfo(Kind.Solid, .17f,.13f,.26f, dur:4, glow:.03f),            // bedrock: pressed hard rock, past every starting tool (power 3)
    };                                                                        // _MatCol holds 64

    public readonly int W, H, D;
    readonly Mat[] cells;
    readonly byte[] life;
    readonly sbyte[] vx;                   // sideways speed of a moving liquid, cells per step (life is the fall speed)
    readonly byte[] heat;                 // how long a slag cell stays molten (0 = permanently hot, like a lava lake)
    readonly bool[] queued;
    readonly int[] stamp; int tick;        // the step in which a cell last moved
    List<int> active = new List<int>(), next = new List<int>();
    readonly System.Random rng;
    public Action<Vector3> TankLit;
    public Action<Vector3, float> Blast;   // something detonated: centre and radius in metres
    public int Destroyed;
    public bool HasRad;                    // radioactive ore was placed somewhere
    readonly Dictionary<int, int> blastAt = new Dictionary<int, int>();

    readonly bool flat;                    // a single slice: every depth reads as that slice

    public World(int w, int h, int d, int seed)
    {
        W = w; H = h; D = d;
        cells = new Mat[w * h * d]; life = new byte[cells.Length]; vx = new sbyte[cells.Length]; heat = new byte[cells.Length]; queued = new bool[cells.Length]; stamp = new int[cells.Length];
        rng = new System.Random(seed);
        flat = d == 1;
        decor = new byte[w * h];
        anch = new byte[w * h * d];
    }

    // background decor: a picture behind the cells, never simulated and never in the way (0: none; ids are Game.DecorPalette's)
    readonly byte[] decor;
    public byte DecorAt(int x, int y) => x >= 0 && y >= 0 && x < W && y < H ? decor[y * W + x] : (byte)0;
    public void SetDecor(int x, int y, byte id) { if (x >= 0 && y >= 0 && x < W && y < H) decor[y * W + x] = id; }

    // ---------- gravity ----------
    // A planetoid pulls everything towards its core. The cell rules are written for "down = -y"; while a cell's rule runs, the frame
    // turns that rule's offsets by a quarter turn so its down points at the core. Which axis is down is picked per step from the
    // true direction (a step-wide dither, so a body moves as one), and over a few steps matter falls along the real radial.
    public bool radial;
    public Vector2 core;                   // in cells
    int ox, oy, rot;                       // the frame: origin and quarter turns (0: none; only set while a cell's rule runs)
    float dither;

    void Fr(ref int x, ref int y)
    {
        if (rot == 0) return;
        int a = x - ox, b = y - oy;
        if (rot == 1) { x = ox - b; y = oy + a; }          // down -> +x
        else if (rot == 2) { x = ox - a; y = oy - b; }     // down -> +y
        else { x = ox + b; y = oy - a; }                   // down -> -x
    }
    Vector2 Turn(Vector2 v) => rot == 0 ? v : rot == 1 ? new Vector2(-v.y, v.x) : rot == 2 ? -v : new Vector2(v.y, -v.x);
    void Frame(int x, int y)
    {
        ox = x; oy = y; rot = 0;
        if (!radial) return;
        float dx = x + .5f - core.x, dy = y + .5f - core.y, ax = Math.Abs(dx), ay = Math.Abs(dy);
        if (ax + ay < 1) return;
        rot = dither < ax / (ax + ay) ? (dx < 0 ? 1 : 3) : (dy > 0 ? 0 : 2);
    }
    // which way is down at a point (cells); straight down in a flat world
    public Vector2 Down(Vector2 cellPos) { if (!radial) return Vector2.down; var d = core - cellPos; return d.sqrMagnitude > 1e-4f ? d.normalized : Vector2.down; }
    // the grid step nearest to up at a cell, for scans that look "above" something
    public Vector2Int UpStep(int x, int y)
    {
        var u = -Down(new Vector2(x + .5f, y + .5f));
        return Math.Abs(u.x) > Math.Abs(u.y) ? new Vector2Int(Math.Sign(u.x), 0) : new Vector2Int(0, u.y < 0 ? -1 : 1);
    }
    Vector3 Pos(int x, int y, int z) { Fr(ref x, ref y); return Center(x, y, z); }

    public bool In(int x, int y, int z) { Fr(ref x, ref y); return x >= 0 && y >= 0 && z >= 0 && x < W && y < H && z < D; }
    int Id(int x, int y, int z) { Fr(ref x, ref y); return (y * D + z) * W + x; }
    public Mat Get(int x, int y, int z) { if (flat) z = 0; return In(x, y, z) ? cells[Id(x, y, z)] : (radial || y >= H ? Mat.Air : Mat.Hull); }
    public static int C(float v) => Mathf.FloorToInt(v / S);
    public Mat At(Vector3 p) => Get(C(p.x), C(p.y), C(p.z));
    public bool Blocks(int x, int y, int z) { var k = Info[(int)Get(x, y, z)].kind; return k == Kind.Solid || k == Kind.Powder; }
    public bool Solid(Vector3 p) => Blocks(C(p.x), C(p.y), C(p.z));
    public static Vector3 Center(int x, int y, int z) => new Vector3((x + .5f) * S, (y + .5f) * S, (z + .5f) * S);

    // fuel that brings its own oxidiser burns anywhere; everything else flammable needs oxygen beside it
    static bool SelfOx(Mat m) => m == Mat.Hydrazine || m == Mat.Thermite || m == Mat.Tank;
    public static bool Conductive(Mat m) => m == Mat.Water || m == Mat.Blood || m == Mat.Sludge || m == Mat.Acid || m == Mat.Lava || m == Mat.Plasma || m == Mat.Metal || m == Mat.Scrap;

    public void Set(int x, int y, int z, Mat m)
    {
        if (flat) z = 0;
        if (!In(x, y, z)) return;
        int i = Id(x, y, z);
        cells[i] = m; heat[i] = 0; vx[i] = 0;
        if (anch[i] != 0 && !Hard(m)) Release(i, false);          // something hung from this cell (Mounts.cs)
        life[i] = m == Mat.Fire ? (byte)rng.Next(12, 45) : m == Mat.Smoke || m == Mat.Steam ? (byte)rng.Next(30, 90) : m == Mat.Plasma ? (byte)rng.Next(10, 26) : (byte)0;
        if (m == Mat.RadOre) HasRad = true;
        Touch(x, y, z);
    }
    public void Put(Vector3 p, Mat m) { int x = C(p.x), y = C(p.y), z = flat ? 0 : C(p.z); if (In(x, y, z) && !Blocks(x, y, z)) Set(x, y, z, m); }

    void Wake(int x, int y, int z)
    {
        if (!In(x, y, z)) return;
        int i = Id(x, y, z);
        var k = Info[(int)cells[i]].kind;
        if (queued[i] || k == Kind.Empty || (k == Kind.Solid && cells[i] != Mat.Ice && cells[i] != Mat.RadOre)) return;
        queued[i] = true; next.Add(i);
    }

    static readonly int[,] N6 = { { 1, 0, 0 }, { -1, 0, 0 }, { 0, 1, 0 }, { 0, -1, 0 }, { 0, 0, 1 }, { 0, 0, -1 } };
    static readonly int[,] D8 = { { 1, 0 }, { -1, 0 }, { 0, 1 }, { 0, -1 }, { 1, 1 }, { -1, 1 }, { 1, -1 }, { -1, -1 } };

    void Touch(int x, int y, int z)
    {
        Wake(x, y, z);
        for (int n = 0; n < 6; n++) Wake(x + N6[n, 0], y + N6[n, 1], z + N6[n, 2]);
        Wake(x - 1, y + 1, z); Wake(x + 1, y + 1, z);      // whatever could now slide in from above
    }

    public void Step()
    {
        var run = next; next = active; active = run; next.Clear();
        foreach (int i in run) queued[i] = false;
        if (radial) SortByCore(run);
        else run.Sort();     // index order is bottom row first, so a falling body moves together instead of tearing into spray
        tick++;
        dither = tick * .618034f % 1;                     // golden-ratio steps: the down axis alternates evenly, not in random runs
        foreach (int i in run)
        {
            if (stamp[i] == tick) continue;               // already moved this step
            int x = i % W, z = i / W % D, y = i / (W * D);
            Mat m = cells[i];
            Frame(x, y);
            switch (Info[(int)m].kind)
            {
                case Kind.Powder: if (!Fall(x, y, z, m)) Slide(x, y, z, m); break;
                case Kind.Liquid: if (m == Mat.Lift) Lift(x, y, z); else if (!React(x, y, z, m)) { if (flat) Pour(x, y, z, m); else Flow(x, y, z, m); } break;
                case Kind.Fire: Burn(x, y, z); break;
                case Kind.Gas: Drift(x, y, z, m); break;
                case Kind.Solid: if (m == Mat.Ice) Melt(x, y, z); else if (m == Mat.RadOre) Decay(x, y, z); break;
            }
        }
        rot = 0;
        Supports();
    }

    // on a planetoid "bottom row first" means nearest the core first
    long[] order = new long[0];
    void SortByCore(List<int> run)
    {
        if (order.Length < run.Count) order = new long[run.Count * 2];
        for (int n = 0; n < run.Count; n++)
        {
            int i = run[n]; float dx = i % W - core.x, dy = i / (W * D) - core.y;
            order[n] = (long)(dx * dx + dy * dy) << 32 | (uint)i;
        }
        Array.Sort(order, 0, run.Count);
        for (int n = 0; n < run.Count; n++) run[n] = (int)(order[n] & 0xffffffff);
    }

    bool TryMove(int x, int y, int z, int dx, int dy, int dz)
    {
        int X = x + dx, Y = y + dy, Z = z + dz;
        if (!In(X, Y, Z)) return false;
        int a = Id(x, y, z), b = Id(X, Y, Z);
        var ma = Info[(int)cells[a]]; var mb = Info[(int)cells[b]];
        bool open = mb.kind == Kind.Empty || mb.kind == Kind.Gas || mb.kind == Kind.Fire;
        // heavier things sink through lighter liquid; a liquid lighter than the one above it (lift gel) rises through it
        bool sink = mb.kind == Kind.Liquid && (dy < 0 ? ma.density > mb.density : dy > 0 && ma.kind == Kind.Liquid && ma.density < mb.density);
        if (!open && !sink) return false;
        (cells[a], cells[b]) = (cells[b], cells[a]);
        (life[a], life[b]) = (life[b], life[a]);
        (vx[a], vx[b]) = (vx[b], vx[a]);
        (heat[a], heat[b]) = (heat[b], heat[a]);
        stamp[a] = stamp[b] = tick;
        Touch(x, y, z); Touch(X, Y, Z);
        return true;
    }

    // liquid in a world with depth (the harness's small cubes); the game's one-slice worlds use Pour
    void Flow(int x, int y, int z, Mat m)
    {
        if (Fall(x, y, z, m)) return;
        if (Slide(x, y, z, m)) return;
        if (m == Mat.Lava && rng.Next(4) != 0) { Wake(x, y, z); return; }
        // how far it runs in one step: thin liquids level quickly, thick ones creep
        int reach = !flat || m == Mat.Lava ? 1 : m == Mat.Oil || m == Mat.Sludge || m == Mat.Blood ? 3 : 7;
        bool pressed = Info[(int)Get(x, y + 1, z)].kind == Kind.Liquid;
        int s = rng.Next(4);
        for (int n = 0; n < 4; n++)
        {
            int k = (s + n) % 4, dx = k == 0 ? 1 : k == 1 ? -1 : 0, dz = k == 2 ? 1 : k == 3 ? -1 : 0, go = 0;
            // only spread towards a drop (or out from under more liquid), so flat pools come to rest
            for (int r = 1, far = flat ? 64 : 10; r <= far; r++)
            {
                var there = Info[(int)Get(x + dx * r, y, z + dz * r)].kind;
                if (there != Kind.Empty && there != Kind.Gas) break;
                var under = Info[(int)Get(x + dx * r, y - 1, z + dz * r)].kind;
                bool drop = under == Kind.Empty || under == Kind.Gas;
                if (r <= reach && (pressed || drop)) go = r;
                if (drop) { if (go == 0) go = reach; break; }
            }
            if (go > 0 && TryMove(x, y, z, dx * go, 0, dz * go)) return;
        }
        // a cell at the edge of a step stays awake: the drop it needs may open further along
        bool Open(int X) { var k = Info[(int)Get(X, y, z)].kind; return k == Kind.Empty || k == Kind.Gas; }
        if (flat && (Open(x - 1) || Open(x + 1))) Wake(x, y, z);
    }

    // lift gel falls upward: it climbs through gas and heavier liquid and spreads out under a ceiling
    void Lift(int x, int y, int z)
    {
        if (TryMove(x, y, z, 0, 1, 0)) return;
        int s = rng.Next(2) * 2 - 1;
        if (!Blocks(x + s, y + 1, z) && TryMove(x, y, z, s, 1, 0)) return;
        if (!Blocks(x - s, y + 1, z) && TryMove(x, y, z, -s, 1, 0)) return;
        if (rng.Next(3) == 0 && Blocks(x + s, y + 1, z) && Info[(int)Get(x + s, y, z)].kind == Kind.Empty) TryMove(x, y, z, s, 0, 0);
    }

    // liquids with a reaction of their own; true when the cell changed and has nothing more to do
    bool React(int x, int y, int z, Mat m)
    {
        switch (m)
        {
            case Mat.Lava: return Slag(x, y, z);
            case Mat.Acid: return Corrode(x, y, z);
            case Mat.Cryo: return Chill(x, y, z);
        }
        return false;
    }

    bool Slag(int x, int y, int z)
    {
        int i = Id(x, y, z);
        bool molten = heat[i] > 0;              // slag from a thermite burn cools to rock; a lava lake never does
        if (molten) { if (--heat[i] == 0) { Set(x, y, z, Mat.Basalt); return true; } Wake(x, y, z); }
        for (int n = 0; n < 6; n++)
        {
            int X = x + N6[n, 0], Y = y + N6[n, 1], Z = z + N6[n, 2];
            Mat o = Get(X, Y, Z);
            if (o == Mat.Water || o == Mat.Blood || o == Mat.Sludge) { Set(X, Y, Z, Mat.Steam); Set(x, y, z, Mat.Obsidian); return true; }
            if (o == Mat.Sand) { if (rng.Next(12) == 0) Set(X, Y, Z, Mat.Glass); else Wake(x, y, z); }      // sand fuses
            if (o == Mat.Cryo) { Set(X, Y, Z, Mat.Steam); Set(x, y, z, Mat.Rock); return true; }      // quenched
            Hot(X, Y, Z, 1);
            if (o == Mat.Oxygen && rng.Next(8) == 0) Set(X, Y, Z, Mat.Fire);
            if (molten && o == Mat.Metal && rng.Next(40) == 0) HotSlag(X, Y, Z);      // a thermite burn eats through plating
            else if (molten && (o == Mat.Rock || o == Mat.Regolith) && rng.Next(120) == 0) HotSlag(X, Y, Z);
        }
        return false;
    }

    bool Corrode(int x, int y, int z)
    {
        for (int n = 0; n < 6; n++)
        {
            int X = x + N6[n, 0], Y = y + N6[n, 1], Z = z + N6[n, 2];
            Mat o = Get(X, Y, Z);
            if (o == Mat.Hydrazine) { Ignite(X, Y, Z); continue; }          // the two light on contact
            if (o == Mat.O2Tank || o == Mat.CryoTank) { if (rng.Next(14) == 0) { Rupture(X, Y, Z); return true; } Wake(x, y, z); continue; }
            if (Info[(int)o].kind == Kind.Solid || Info[(int)o].kind == Kind.Powder)
            {
                if (o == Mat.Hull || o == Mat.Bedrock || o == Mat.Crystal || o == Mat.Glass || o == Mat.Obsidian || o == Mat.Drum) continue;     // drums are lined: acid ships in them
                if (o == Mat.Metal) { if (rng.Next(14) == 0) Set(X, Y, Z, Mat.Rust); else Wake(x, y, z); continue; }      // plating rusts before it dissolves
                if (rng.Next(14) == 0)
                {
                    Set(X, Y, Z, Mat.Air); Destroyed++; NoteRemoved(X, Y);
                    if (rng.Next(3) == 0) Set(x, y, z, Mat.Smoke);
                    return true;
                }
                Wake(x, y, z);
            }
        }
        return false;
    }

    // cryo coolant freezes what it touches and is used up doing it
    bool Chill(int x, int y, int z)
    {
        for (int n = 0; n < 6; n++)
        {
            int X = x + N6[n, 0], Y = y + N6[n, 1], Z = z + N6[n, 2];
            Mat o = Get(X, Y, Z);
            if (o == Mat.Water || o == Mat.Blood) { if (rng.Next(2) == 0) { Set(X, Y, Z, Mat.Ice); if (rng.Next(3) == 0) { Set(x, y, z, Mat.Air); return true; } } Wake(x, y, z); }
            else if (o == Mat.Lava) { Set(X, Y, Z, Mat.Rock); Set(x, y, z, Mat.Steam); return true; }
            else if (o == Mat.Fire || o == Mat.Plasma) { Set(X, Y, Z, Mat.Air); if (rng.Next(3) == 0) { Set(x, y, z, Mat.Steam); return true; } }
        }
        return false;
    }

    // heat reaching a neighbour: thaws and sublimates ice, lights fuel, boils off coolant
    void Hot(int X, int Y, int Z, int chance)
    {
        Mat o = Get(X, Y, Z);
        if (chance > 1 && rng.Next(chance) != 0) return;
        switch (o)
        {
            case Mat.Ice: case Mat.Snow: Set(X, Y, Z, Mat.Water); break;
            case Mat.DryIce: Set(X, Y, Z, Mat.CO2); break;
            case Mat.MethaneIce: Set(X, Y, Z, Mat.Methane); break;
            case Mat.Cryo: Set(X, Y, Z, Mat.Steam); break;
            default: if (Info[(int)o].flammable) Ignite(X, Y, Z); break;
        }
    }

    // a cell turns to hot slag that stays molten for a few seconds, then sets as rock
    void HotSlag(int x, int y, int z) { Set(x, y, z, Mat.Lava); heat[Id(x, y, flat ? 0 : z)] = (byte)rng.Next(140, 250); }

    bool Oxidized(int x, int y, int z)
    {
        for (int n = 0; n < 6; n++) if (Get(x + N6[n, 0], y + N6[n, 1], z + N6[n, 2]) == Mat.Oxygen) return true;
        return false;
    }

    // one detonation per patch of the level per second or so, so a burning pool is a chain of blasts rather than thousands
    void Boom(int x, int y, int z, float radius)
    {
        int key = x / 20 * 4096 + y / 20;
        if (blastAt.TryGetValue(key, out int t) && tick - t < 20) return;
        blastAt[key] = tick;
        Blast?.Invoke(Pos(x, y, z), radius);
    }

    public void Ignite(int x, int y, int z)
    {
        Mat m = Get(x, y, z);
        if (!Info[(int)m].flammable) return;
        switch (m)
        {
            case Mat.Tank: Set(x, y, z, Mat.Fire); TankLit?.Invoke(Pos(x, y, z)); return;
            case Mat.Thermite: HotSlag(x, y, z); return;
            case Mat.Hydrazine:
                Set(x, y, z, Mat.Fire); life[Id(x, y, flat ? 0 : z)] = (byte)rng.Next(40, 90); Boom(x, y, z, .9f); return;
            case Mat.Hydrogen:
                if (!Oxidized(x, y, z)) return;
                Set(x, y, z, rng.Next(2) == 0 ? Mat.Steam : Mat.Fire); Boom(x, y, z, 1.6f); return;
            default: if (Oxidized(x, y, z)) Set(x, y, z, Mat.Fire); return;      // oil, fungus and methane need an atmosphere
        }
    }

    static int Spread(Mat o) => o == Mat.Oil ? 3 : o == Mat.Hydrogen || o == Mat.Methane || o == Mat.Hydrazine || o == Mat.Thermite ? 2 : 14;

    void Burn(int x, int y, int z)
    {
        int i = Id(x, y, z);
        if (life[i] == 0) { Set(x, y, z, rng.Next(3) == 0 ? Mat.Smoke : Mat.Air); return; }
        life[i]--;
        bool fed = false;                       // oxygen beside it, or fuel that carries its own
        for (int n = 0; n < 6; n++)
        {
            int X = x + N6[n, 0], Y = y + N6[n, 1], Z = z + N6[n, 2];
            Mat o = Get(X, Y, Z);
            if (o == Mat.Water) { Set(x, y, z, Mat.Steam); return; }
            if (o == Mat.Cryo || o == Mat.CO2) { Set(x, y, z, Mat.Air); return; }      // smothered or frozen out
            if (o == Mat.Oxygen) { fed = true; if (rng.Next(3) == 0) Set(X, Y, Z, Mat.Fire); continue; }      // the whole atmosphere goes up
            if (SelfOx(o)) fed = true;
            if (o == Mat.Ice) { if (rng.Next(10) == 0) Set(X, Y, Z, Mat.Water); }
            else if (Info[(int)o].flammable && rng.Next(Spread(o)) == 0) Ignite(X, Y, Z);
        }
        if (!fed) life[i] = (byte)(life[i] > 7 ? life[i] - 7 : 0);      // in vacuum a flame is a flash
        if (rng.Next(18) == 0) TryMove(x, y, z, 0, 1, 0);
        Wake(x, y, z);
    }

    // steam and smoke rise and thin out; steam turns back to water on anything cold
    void Rise(int x, int y, int z)
    {
        int i = Id(x, y, z);
        if (life[i] == 0) { Set(x, y, z, Mat.Air); return; }
        life[i]--;
        if (cells[i] == Mat.Steam)
            for (int n = 0; n < 4; n++)
            {
                Mat o = Get(x + N6[n, 0], y + N6[n, 1], z);
                if (o == Mat.Cryo || o == Mat.Ice || o == Mat.DryIce) { Set(x, y, z, Mat.Water); return; }
            }
        if (!TryMove(x, y, z, 0, 1, 0)) { int k = rng.Next(4); TryMove(x, y, z, k == 0 ? 1 : k == 1 ? -1 : 0, 0, k == 2 ? 1 : k == 3 ? -1 : 0); }
        Wake(x, y, z);
    }

    // gas: spreads into empty space (hydrogen and methane upwards, carbon dioxide down), and sleeps once nothing around it is free
    void Drift(int x, int y, int z, Mat m)
    {
        if (m == Mat.Smoke || m == Mat.Steam) { Rise(x, y, z); return; }
        if (m == Mat.Plasma) { Glow(x, y, z); return; }
        float lean = m == Mat.Hydrogen ? .75f : m == Mat.Methane ? .5f : m == Mat.CO2 ? -.6f : 0;
        if (lean != 0 && rng.NextDouble() < Math.Abs(lean))
        {
            int dy = lean > 0 ? 1 : -1, s = rng.Next(3) - 1;
            for (int n = 0; n < 3; n++) if (Roam(x, y, z, (s + n + 1) % 3 - 1, dy)) return;
        }
        int start = rng.Next(8);
        for (int n = 0; n < 8; n++) if (Roam(x, y, z, D8[(start + n) % 8, 0], D8[(start + n) % 8, 1])) return;
    }

    bool Roam(int x, int y, int z, int dx, int dy)
    {
        Mat self = Get(x, y, z), to = Get(x + dx, y + dy, z);
        var k = Info[(int)to].kind;
        if (k == Kind.Gas && to != self && to != Mat.Smoke && to != Mat.Steam)      // lighter gas rises through heavier, heavier sinks through lighter
        {
            float d = Info[(int)to].density - Info[(int)self].density;
            if (!(dy > 0 && d > .3f || dy < 0 && d < -.3f)) return false;
        }
        else if (k != Kind.Empty) return false;
        return TryMove(x, y, z, dx, dy, 0);
    }

    // plasma: a short-lived burst of heat that lights fuel, melts plating and ice, and is quenched by water and coolant
    void Glow(int x, int y, int z)
    {
        int i = Id(x, y, z);
        if (life[i] == 0) { Set(x, y, z, Mat.Air); return; }
        life[i]--;
        for (int n = 0; n < 6; n++)
        {
            int X = x + N6[n, 0], Y = y + N6[n, 1], Z = z + N6[n, 2];
            Mat o = Get(X, Y, Z);
            if (o == Mat.Water || o == Mat.Blood || o == Mat.Sludge || o == Mat.Cryo) { Set(X, Y, Z, Mat.Steam); Set(x, y, z, Mat.Air); return; }
            if (o == Mat.Oxygen) { if (rng.Next(3) == 0) Set(X, Y, Z, Mat.Fire); continue; }      // ionised air burns
            if (o == Mat.Metal) { if (rng.Next(60) == 0) HotSlag(X, Y, Z); continue; }
            if (o == Mat.Regolith) { if (rng.Next(80) == 0) HotSlag(X, Y, Z); continue; }
            if (o == Mat.Sand) { if (rng.Next(30) == 0) Set(X, Y, Z, Mat.Glass); continue; }
            if (o == Mat.Rock) { if (rng.Next(150) == 0) HotSlag(X, Y, Z); continue; }
            Hot(X, Y, Z, 4);
        }
        int k = rng.Next(4);
        if (!Roam(x, y, z, k == 0 ? 1 : k == 1 ? -1 : 0, k >= 2 ? 1 : 0)) Roam(x, y, z, 0, 1);
        Wake(x, y, z);
    }

    void Melt(int x, int y, int z)
    {
        for (int n = 0; n < 6; n++)
        {
            var o = Get(x + N6[n, 0], y + N6[n, 1], z + N6[n, 2]);
            if ((o == Mat.Fire || o == Mat.Lava) && rng.Next(8) == 0) { Set(x, y, z, Mat.Water); return; }
        }
    }

    // radioactive ore gives off heat: it thaws ice and boils coolant beside it
    void Decay(int x, int y, int z)
    {
        bool near = false;
        for (int n = 0; n < 6; n++)
        {
            int X = x + N6[n, 0], Y = y + N6[n, 1], Z = z + N6[n, 2];
            Mat o = Get(X, Y, Z);
            if (o != Mat.Ice && o != Mat.DryIce && o != Mat.MethaneIce && o != Mat.Cryo) continue;
            near = true;
            if (rng.Next(50) == 0) Hot(X, Y, Z, 1);
        }
        if (near) Wake(x, y, z);
    }

    // a pressure tank bursts: the whole tank becomes its contents, and some of it is thrown clear
    void Rupture(int x, int y, int z)
    {
        Mat tank = Get(x, y, z), content = tank == Mat.O2Tank ? Mat.Oxygen : Mat.Cryo;
        Fr(ref x, ref y); int keep = rot; rot = 0;          // works in world cells (it walks raw indices)
        var todo = new Stack<int>(); todo.Push(Id(x, y, flat ? 0 : z));
        int count = 0;
        while (todo.Count > 0 && count < 500)
        {
            int i = todo.Pop();
            if (cells[i] != tank) continue;
            int cx = i % W, cy = i / (W * D);
            Set(cx, cy, 0, content); count++;
            todo.Push(Id(Math.Max(0, cx - 1), cy, 0)); todo.Push(Id(Math.Min(W - 1, cx + 1), cy, 0));
            todo.Push(Id(cx, Math.Max(0, cy - 1), 0)); todo.Push(Id(cx, Math.Min(H - 1, cy + 1), 0));
        }
        for (int n = 0; n < count / 2; n++)
        {
            int px = x + rng.Next(-7, 8), py = y + rng.Next(-7, 8);
            if (Get(px, py, 0) == Mat.Air) Set(px, py, 0, content);
        }
        rot = keep;
    }

    // ---------- electricity ----------
    // every cell joined to p by something that conducts: water and other liquids, plasma, metal
    public HashSet<int> Conduct(Vector3 p, int limit)
    {
        var set = new HashSet<int>(); var queue = new Queue<int>();
        void Try(int x, int y) { if (!In(x, y, 0)) return; int i = Id(x, y, 0); if (set.Contains(i) || !Conductive(cells[i])) return; set.Add(i); queue.Enqueue(i); }
        int x0 = C(p.x), y0 = C(p.y);
        Try(x0, y0);
        if (set.Count == 0) for (int n = 0; n < 4; n++) Try(x0 + D8[n, 0], y0 + D8[n, 1]);
        while (queue.Count > 0 && set.Count < limit)
        {
            int i = queue.Dequeue(), x = i % W, y = i / (W * D);
            for (int n = 0; n < 8; n++) Try(x + D8[n, 0], y + D8[n, 1]);
        }
        return set;
    }

    public bool Wired(HashSet<int> set, Vector3 p) => In(C(p.x), C(p.y), 0) && set.Contains(Id(C(p.x), C(p.y), 0));

    // a spark lights whatever gas or fuel is beside the conductor
    public void Arc(IEnumerable<int> cellsHit)
    {
        foreach (int i in cellsHit)
        {
            int x = i % W, y = i / (W * D);
            for (int n = 0; n < 4; n++) Ignite(x + D8[n, 0], y + D8[n, 1], 0);
        }
    }

    public void SparkAt(Vector3 p)
    {
        int x0 = C(p.x), y0 = C(p.y);
        for (int x = x0 - 1; x <= x0 + 1; x++) for (int y = y0 - 1; y <= y0 + 1; y++) Ignite(x, y, 0);
    }

    // how many cells of one material lie around a point, sampled every `step` cells
    public int Near(Vector3 p, Mat m, int r, int step)
    {
        int n = 0, cx = C(p.x), cy = C(p.y);
        for (int x = cx - r; x <= cx + r; x += step) for (int y = cy - r; y <= cy + r; y += step) if (Get(x, y, 0) == m) n++;
        return n;
    }

    // Breaks what a blast reaches; returns the number of ore voxels freed. As in Noita a blast is a fan of rays: each carries energy and pays
    // a cell's toughness (MatInfo.hp) to pass, so brittle matter (ice, glass, rust) breaks farther out, a hard layer shadows what is behind
    // it, and the edge is ragged: not a ball. A cell the tool is too weak for stops the ray. brittleOnly: a crush, which breaks only brittle matter.
    public int Carve(Vector3 p, float radius, int power, float fireChance = 0, bool brittleOnly = false)
    {
        int ore = 0, r = Mathf.CeilToInt(radius / S), x0 = C(p.x), y0 = C(p.y), z0 = C(p.z);
        if (r >= 3) { lastBlast = new Vector2(p.x, p.y) / S; lastBlastRadius = r; }          // pieces this cuts loose are shoved away from here
        if (flat) { Rays(p, radius, power, brittleOnly); foreach (int i in broken) ore += Shatter(i % W, i / W, 0, fireChance); }
        for (int x = x0 - r; x <= x0 + r; x++) for (int y = y0 - r; y <= y0 + r; y++) for (int z = Mathf.Max(0, z0 - r); z <= Mathf.Min(D - 1, z0 + r); z++)
        {
            if (!In(x, y, z) || (Center(x, y, z) - p).sqrMagnitude > radius * radius) continue;
            var m = Get(x, y, z); var info = Info[(int)m];
            if (info.kind == Kind.Solid || info.kind == Kind.Powder)
            {
                if (flat || brittleOnly || info.durability > power) continue;          // a flat world broke its solids with the rays above
                ore += Shatter(x, y, z, fireChance);
            }
            else if (info.flammable && fireChance > 0) Ignite(x, y, z);
            else if (m == Mat.Air && rng.NextDouble() < fireChance * .4f) Set(x, y, z, Mat.Fire);
        }
        return (ore + (flat ? 39 : 7)) / (flat ? 40 : 8);      // nuggets, not cells
    }

    readonly HashSet<int> broken = new HashSet<int>();

    // the cells a blast breaks: rays out to twice the radius (the reach in the softest matter), half a cell a step, each spending its energy
    void Rays(Vector3 p, float radius, int power, bool brittleOnly)
    {
        broken.Clear();
        float R = radius / S, px = p.x / S, py = p.y / S;
        int n = Mathf.Max(8, Mathf.CeilToInt(R * 16));
        for (int i = 0; i < n; i++)
        {
            float a = (i + (float)rng.NextDouble()) * 2 * Mathf.PI / n, dx = Mathf.Cos(a) * .5f, dy = Mathf.Sin(a) * .5f, e = R * (.9f + .2f * (float)rng.NextDouble()), x = px, y = py;
            for (int s = 0; e > 0 && s < 4000; s++)
            {
                x += dx; y += dy;
                int X = Mathf.FloorToInt(x), Y = Mathf.FloorToInt(y);
                if (!In(X, Y, 0)) break;
                var info = Info[(int)Get(X, Y, 0)];
                bool hard = info.kind == Kind.Solid || info.kind == Kind.Powder;
                if (hard && (info.durability > power || brittleOnly && info.hp >= 1)) break;
                e -= .5f * (hard ? info.hp : 1);
                if (e >= 0 && hard) broken.Add(Y * W + X);
            }
        }
    }

    // one solid or powder cell broken: what it leaves depends on what it was
    int Shatter(int x, int y, int z, float fireChance)
    {
        var m = Get(x, y, z); var kind = Info[(int)m].kind;
        if (kind != Kind.Solid && kind != Kind.Powder) return 0;          // an earlier break in this blast (a tank letting go) already changed it
        Destroyed++; NoteRemoved(x, y);
        if (m == Mat.Tank) { Set(x, y, z, Mat.Fire); TankLit?.Invoke(Center(x, y, z)); }
        else if (m == Mat.O2Tank || m == Mat.CryoTank) Rupture(x, y, z);
        else if (m == Mat.Thermite && fireChance > 0) HotSlag(x, y, z);
        else Set(x, y, z, rng.NextDouble() < fireChance ? Mat.Fire : Mat.Air);
        return m == Mat.Ore ? 1 : 0;
    }

    // ---------- thrown matter ----------
    // loose matter a blast throws leaves the grid, flies under gravity, and lands back as cells where it hits (as in Noita)
    public struct Flyer { public Vector2 pos, vel; public Mat m; public float age; }
    public readonly List<Flyer> Flyers = new List<Flyer>();
    const int MostFlyers = 1500;
    public const float FlyGravity = 20;

    // throws whatever loose matter (powder, liquid) lies in the ball outwards from its centre; solid cells stay for Carve
    public void Throw(Vector3 p, float radius, float speed)
    {
        int r = Mathf.CeilToInt(radius / S), x0 = C(p.x), y0 = C(p.y);
        for (int x = x0 - r; x <= x0 + r; x++) for (int y = y0 - r; y <= y0 + r; y++)
        {
            if (Flyers.Count >= MostFlyers) return;
            var c = Center(x, y, 0); Vector2 d = c - p;
            if (!In(x, y, 0) || d.sqrMagnitude > radius * radius) continue;
            var m = Get(x, y, 0); var k = Info[(int)m].kind;
            if ((k != Kind.Powder && k != Kind.Liquid) || rng.Next(3) == 0) continue;
            float push = speed * (1.15f - d.magnitude / radius) * (.6f + (float)rng.NextDouble() * .8f);
            var dir = d.sqrMagnitude > 1e-6f ? d.normalized : Vector2.up;
            Flyers.Add(new Flyer { pos = c, vel = (dir - Down((Vector2)c / S) * .6f).normalized * push, m = m });
            Set(x, y, 0, Mat.Air);
        }
    }

    public void Fly(float dt)
    {
        for (int i = Flyers.Count - 1; i >= 0; i--)
        {
            var f = Flyers[i];
            f.age += dt; f.vel += Down(f.pos / S) * FlyGravity * dt;
            var step = f.vel * dt; int n = Mathf.Max(1, Mathf.CeilToInt(step.magnitude / S));
            bool landed = false;
            for (int s = 0; s < n && !landed; s++)
            {
                var next = f.pos + step / n;
                var k = Info[(int)Get(C(next.x), C(next.y), 0)].kind;
                if (k == Kind.Solid || k == Kind.Powder || k == Kind.Liquid || f.age > 4) landed = true;
                else f.pos = next;
            }
            if (!landed) { Flyers[i] = f; continue; }
            // lands in the free cell it reached, or the nearest free one above it; a flyer with nowhere to go is lost
            int fx = C(f.pos.x), fy = C(f.pos.y); bool put = false;
            var u = UpStep(fx, fy);
            for (int up = 0; up < 16 && !put; up++)
                foreach (int dx in new[] { 0, 1, -1, 2, -2 })
                {
                    int X = fx + u.x * up + u.y * dx, Y = fy + u.y * up - u.x * dx;      // up the radial, a little to either side
                    if (!In(X, Y, 0)) continue;
                    var k = Info[(int)Get(X, Y, 0)].kind;
                    if (k == Kind.Empty || k == Kind.Gas) { Set(X, Y, 0, f.m); put = true; break; }
                }
            Flyers[i] = Flyers[Flyers.Count - 1]; Flyers.RemoveAt(Flyers.Count - 1);
        }
    }

    // ---------- generation ----------
    public void Fill(int x0, int y0, int z0, int x1, int y1, int z1, Mat m)
    {
        if (m == Mat.RadOre) HasRad = true;
        for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) for (int z = z0; z <= z1; z++)
            if (In(x, y, z)) cells[Id(x, y, z)] = m;
    }

    public void Ball(Vector3Int c, int r, Mat m, Func<Mat, bool> only = null)
    {
        if (m == Mat.RadOre) HasRad = true;
        for (int x = c.x - r; x <= c.x + r; x++) for (int y = c.y - r; y <= c.y + r; y++) for (int z = Mathf.Max(0, c.z - r); z <= Mathf.Min(D - 1, c.z + r); z++)
        {
            if (!In(x, y, z) || (x - c.x) * (x - c.x) + (y - c.y) * (y - c.y) + (z - c.z) * (z - c.z) > r * r) continue;
            var cur = cells[Id(x, y, z)];
            if (cur != Mat.Hull && (only == null || only(cur))) cells[Id(x, y, z)] = m;
        }
    }

    // Called once after generation so loose material settles and reacts from the start.
    public void WakeAll()
    {
        for (int y = 0; y < H; y++) for (int z = 0; z < D; z++) for (int x = 0; x < W; x++) Wake(x, y, z);
    }
}
