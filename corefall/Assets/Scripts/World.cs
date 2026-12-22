using System;
using System.Collections.Generic;
using UnityEngine;

public enum Mat : byte { Air, Rock, Regolith, Metal, Hull, Ice, Fungus, Crystal, Ore, Tank, Sand, Water, Oil, Acid, Lava, Blood, Sludge, Fire, Smoke, Steam,
    Oxygen, Hydrogen, Methane, CO2, Plasma, Thermite, Cryo, Hydrazine, Lift, DryIce, MethaneIce, RadOre, O2Tank, CryoTank,
    Snow, Basalt, Obsidian, Rust, Scrap, Moss, Spores, Amber, Sulfur, Ash, Glass, Drum, Crate, Rubble, Bedrock, LooseRock }
public enum Kind { Empty, Solid, Powder, Liquid, Gas, Fire }
// What holds a solid up (Noita's solid_static_type). Fixed never falls and holds what touches it; Breaks holds until it is cut loose from
// fixed matter; Loose is a thing standing on something: only what is under it holds it.
public enum Support { Fixed, Breaks, Loose }

public struct MatInfo
{
    public Kind kind; public Color color; public int durability; public bool flammable; public float density, glow, hp;
    // hp: how much of a blast's energy a cell uses up; durability: what a tool must reach to break it at all (both as in Noita)
    public Support support; public bool brittle;      // brittle: a fast piece or a hard landing goes through it
    public MatInfo(Kind k, float r, float g, float b, float a = 1, int dur = 0, bool flam = false, float den = 0, float glow = 0, float hp = 1000, Support support = Support.Fixed, bool brittle = false)
    { kind = k; color = new Color(r, g, b, a); durability = dur; flammable = flam; density = den; this.glow = glow; this.hp = hp; this.support = support; this.brittle = brittle; }
}

// Cell world, one cell thick (z is always 0): terrain, falling powder, flowing liquids, gases, fire and their reactions.
// Space rules: flame needs an oxidiser (oxygen, or a fuel that carries its own), heat comes from plasma and slag, cold from cryo and ice.
public partial class World
{
    public const float S = 1f / 15;       // metres per cell: two screen pixels at the 360-line picture

    public static readonly MatInfo[] Info = {
        new MatInfo(Kind.Empty, 0,0,0,0),
        new MatInfo(Kind.Solid, .23f,.22f,.29f, dur:10, hp:100000, support:Support.Fixed),      // rock
        new MatInfo(Kind.Solid, .31f,.22f,.27f, dur:10, hp:19000, support:Support.Fixed),      // regolith
        new MatInfo(Kind.Solid, .66f,.66f,.70f, dur:11, hp:130000, support:Support.Fixed),      // metal
        new MatInfo(Kind.Solid, .15f,.15f,.19f, dur:99, hp:1000000, support:Support.Fixed),      // hull
        new MatInfo(Kind.Solid, .72f,.80f,.93f, dur:0, hp:10000, support:Support.Breaks, brittle:true),      // ice
        new MatInfo(Kind.Solid, .70f,.03f,.44f, flam:true, glow:.12f, dur:0, hp:2000, support:Support.Breaks),
        new MatInfo(Kind.Solid, .75f,.99f,.02f, glow:1.6f, dur:10, hp:100000, support:Support.Breaks),      // crystal
        new MatInfo(Kind.Solid, 1f,.72f,.10f, glow:.5f, dur:10, hp:2000, support:Support.Fixed),      // ore
        new MatInfo(Kind.Solid, 1f,.33f,0f, flam:true, glow:.12f, dur:8, hp:5000, support:Support.Loose),      // hydrazine tank
        new MatInfo(Kind.Powder, .82f,.78f,.68f, den:6, dur:4, hp:800),
        new MatInfo(Kind.Liquid, .06f,.30f,1f, .55f, den:4),
        new MatInfo(Kind.Liquid, .09f,.05f,.07f, .93f, flam:true, den:1),
        new MatInfo(Kind.Liquid, .72f,1f,.02f, .72f, den:4.6f),
        new MatInfo(Kind.Liquid, 1f,.30f,.01f, den:6, glow:2.4f),   // molten slag
        new MatInfo(Kind.Liquid, .42f,.01f,.05f, .86f, den:4.1f),
        new MatInfo(Kind.Liquid, .36f,.48f,.10f, .85f, den:3),
        new MatInfo(Kind.Fire, 1f,.42f,.04f, .85f),
        new MatInfo(Kind.Gas, .22f,.20f,.27f, .30f),
        new MatInfo(Kind.Gas, .80f,.84f,.92f, .24f),
        new MatInfo(Kind.Gas, .55f,.80f,1f, .14f, den:1f),                    // oxygen
        new MatInfo(Kind.Gas, .90f,.95f,1f, .08f, flam:true, den:.1f),        // hydrogen
        new MatInfo(Kind.Gas, .55f,.85f,.45f, .16f, flam:true, den:.5f),      // methane
        new MatInfo(Kind.Gas, .75f,.75f,.80f, .20f, den:1.6f),                // carbon dioxide
        new MatInfo(Kind.Gas, .72f,.50f,1f, .70f, den:.05f, glow:2f),         // plasma
        new MatInfo(Kind.Powder, .75f,.38f,.28f, flam:true, den:6, glow:.1f, dur:0, hp:1000),      // thermite
        new MatInfo(Kind.Liquid, .45f,.85f,1f, .62f, den:1.1f),               // cryo coolant
        new MatInfo(Kind.Liquid, .80f,.45f,.85f, .80f, flam:true, den:4.05f, glow:.3f), // hydrazine
        new MatInfo(Kind.Liquid, .55f,1f,.90f, .70f, den:-1f, glow:.4f),      // lift gel
        new MatInfo(Kind.Solid, .86f,.90f,.95f, dur:0, hp:10000, support:Support.Breaks),      // dry ice
        new MatInfo(Kind.Solid, .62f,.80f,.70f, dur:0, hp:10000, support:Support.Breaks),      // methane ice
        new MatInfo(Kind.Solid, .40f,.90f,.20f, glow:1.2f, dur:10, hp:20000, support:Support.Fixed),      // radioactive ore
        new MatInfo(Kind.Solid, .35f,.62f,.80f, dur:8, hp:5000, support:Support.Loose),      // oxygen tank
        new MatInfo(Kind.Solid, .70f,.85f,.95f, dur:8, hp:5000, support:Support.Loose),      // cryo tank
        new MatInfo(Kind.Powder, .90f,.94f,1f, den:3.5f, dur:0, hp:1000),      // snow: melts to water near heat
        new MatInfo(Kind.Solid, .19f,.15f,.18f, dur:10, hp:200000, support:Support.Fixed),      // basalt: what slag sets into
        new MatInfo(Kind.Solid, .09f,.05f,.15f, glow:.18f, dur:11, hp:200000, support:Support.Fixed),      // obsidian: slag quenched by water
        new MatInfo(Kind.Solid, .55f,.27f,.13f, dur:8, hp:5000, support:Support.Breaks, brittle:true),      // rust: metal after acid
        new MatInfo(Kind.Powder, .50f,.44f,.40f, den:8, dur:8, hp:1000),      // scrap metal, conducts
        new MatInfo(Kind.Solid, .30f,.58f,.12f, flam:true, glow:.10f, dur:0, hp:200, support:Support.Breaks),      // moss
        new MatInfo(Kind.Gas, .85f,1f,.45f, .20f, flam:true, den:.6f, glow:.7f), // spores
        new MatInfo(Kind.Solid, 1f,.60f,.06f, flam:true, glow:.5f, dur:10, hp:30000, support:Support.Breaks),      // amber
        new MatInfo(Kind.Powder, .95f,.88f,.16f, flam:true, den:6, glow:.08f, dur:0, hp:1000),      // sulfur
        new MatInfo(Kind.Powder, .30f,.29f,.32f, den:3.5f, dur:0, hp:200),      // ash
        new MatInfo(Kind.Solid, .60f,.86f,.95f, glow:.04f, dur:0, hp:10000, support:Support.Breaks, brittle:true),      // glass: sand that met heat
        new MatInfo(Kind.Solid, .45f,.60f,.72f, dur:8, hp:5000, support:Support.Loose),      // drum: a barrel's painted shell, any shot opens it
        new MatInfo(Kind.Solid, .50f,.47f,.26f, flam:true, dur:9, hp:3000, support:Support.Loose),      // crate: olive cargo plating
        new MatInfo(Kind.Powder, .27f,.25f,.31f, den:8, dur:4, hp:2000),      // rubble: what a broken piece of rock falls to
        new MatInfo(Kind.Solid, .17f,.13f,.26f, glow:.03f, dur:12, hp:200000, support:Support.Fixed),      // bedrock: pressed hard rock, past every starting tool (durability 11)
        new MatInfo(Kind.Solid, .34f,.27f,.30f, dur:0, hp:15000, support:Support.Breaks),     // loose rock: holds until something breaks it, then falls
    };                                                                        // _MatCol holds 64

    public readonly int W, H;
    readonly Mat[] cells;
    readonly byte[] life;
    readonly sbyte[] vx;                   // sideways speed of a moving liquid, cells per step (life is the fall speed)
    readonly byte[] heat;                 // how long a slag cell stays molten (0 = permanently hot, like a lava lake)
    readonly int[] stamp; int tick;        // the step in which a cell last moved
    readonly System.Random rng;
    public Action<Vector3> TankLit;
    public Action<Vector3, float> Blast;   // something detonated: centre and radius in metres
    public int Destroyed;
    public bool HasRad;                    // radioactive ore was placed somewhere
    readonly Dictionary<int, int> blastAt = new Dictionary<int, int>();

    public World(int w, int h, int seed)
    {
        W = w; H = h;
        cells = new Mat[w * h]; life = new byte[cells.Length]; vx = new sbyte[cells.Length]; heat = new byte[cells.Length]; stamp = new int[cells.Length];
        rng = new System.Random(seed);
        BuildReactions();
        decor = new byte[w * h];
        anch = new byte[w * h];
        BuildSim(seed);
    }

    // background decor: a picture behind the cells, never simulated and never in the way (0: none; ids are Game.DecorPalette's)
    readonly byte[] decor;
    public byte DecorAt(int x, int y) { if (wrap) x = Wx(x); return x >= 0 && y >= 0 && x < W && y < H ? decor[y * W + x] : (byte)0; }
    public void SetDecor(int x, int y, byte id) { if (wrap) x = Wx(x); if (x >= 0 && y >= 0 && x < W && y < H) decor[y * W + x] = id; }

    // ---------- the cylinder ----------
    // The world is a strip with gravity straight down; with `wrap` its two sides are one: x repeats every W cells, so walking off one
    // edge is walking in from the other. Every access goes through In/Id, which fold x back; anything that walks raw indices must call Wx.
    public bool wrap;
    public int Wx(int x) { if ((uint)x < (uint)W) return x; x %= W; return x < 0 ? x + W : x; }
    // the shortest signed distance from a to b along x, in cells
    public int Dx(int a, int b) { int d = b - a; if (!wrap) return d; d %= W; return d > W / 2 ? d - W : d < -W / 2 ? d + W : d; }

    public bool In(int x, int y, int z) { if (wrap) x = Wx(x); return x >= 0 && y >= 0 && z == 0 && x < W && y < H; }
    int Id(int x, int y, int z) { if (wrap) x = Wx(x); return y * W + x; }
    public Mat Get(int x, int y, int z) { z = 0; return In(x, y, z) ? cells[Id(x, y, z)] : (y >= H ? Mat.Air : Mat.Hull); }
    public static int C(float v) => Mathf.FloorToInt(v / S);
    public Mat At(Vector3 p) => Get(C(p.x), C(p.y), C(p.z));
    public bool Blocks(int x, int y, int z) { var k = Info[(int)Get(x, y, z)].kind; return k == Kind.Solid || k == Kind.Powder; }
    public bool Solid(Vector3 p) => Blocks(C(p.x), C(p.y), C(p.z));
    public static Vector3 Center(int x, int y, int z) => new Vector3((x + .5f) * S, (y + .5f) * S, (z + .5f) * S);

    // fuel that brings its own oxidiser burns anywhere; everything else flammable needs oxygen beside it
    static bool SelfOx(Mat m) => m == Mat.Hydrazine || m == Mat.Thermite || m == Mat.Tank;
    public static bool Conductive(Mat m) => m == Mat.Water || m == Mat.Blood || m == Mat.Sludge || m == Mat.Acid || m == Mat.Lava || m == Mat.Plasma || m == Mat.Metal || m == Mat.Scrap;

    public void Put(Vector3 p, Mat m) { int x = C(p.x), y = C(p.y), z = 0; if (In(x, y, z) && !Blocks(x, y, z)) Set(x, y, z, m); }

    static readonly int[,] N6 = { { 1, 0, 0 }, { -1, 0, 0 }, { 0, 1, 0 }, { 0, -1, 0 }, { 0, 0, 1 }, { 0, 0, -1 } };
    static readonly int[,] D8 = { { 1, 0 }, { -1, 0 }, { 0, 1 }, { 0, -1 }, { 1, 1 }, { -1, 1 }, { 1, -1 }, { -1, -1 } };

    // a cell turns to hot slag that stays molten for a few seconds, then sets as rock
    void HotSlag(int x, int y, int z) { Set(x, y, z, Mat.Lava); if (In(x, y, 0)) heat[Id(x, y, 0)] = (byte)rng.Next(140, 250); }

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
        Blast?.Invoke(Center(x, y, z), radius);
    }

    // open above: vacuum, flame, smoke or oxygen in one of the three cells over it
    bool Vented(int x, int y)
    {
        for (int dx = -1; dx <= 1; dx++) { var o = Get(x + dx, y + 1, 0); if (o == Mat.Air || o == Mat.Fire || o == Mat.Smoke || o == Mat.Oxygen) return true; }
        return false;
    }

    public void Ignite(int x, int y, int z)
    {
        Mat m = Get(x, y, z);
        if (!Info[(int)m].flammable) return;
        switch (m)
        {
            case Mat.Tank: LightTank(x, y); return;
            case Mat.Thermite: HotSlag(x, y, z); return;
            case Mat.Hydrazine:
                Set(x, y, z, Mat.Fire); life[Id(x, y, 0)] = (byte)rng.Next(40, 90); Boom(x, y, z, .9f); return;
            case Mat.Hydrogen:
                if (!Oxidized(x, y, z)) return;
                Set(x, y, z, rng.Next(2) == 0 ? Mat.Steam : Mat.Fire); Boom(x, y, z, 1.6f); return;
            default: if (Oxidized(x, y, z) || m == Mat.Oil && Vented(x, y)) Set(x, y, z, Mat.Fire); return;      // oil burns off an open top; the rest needs oxygen
        }
    }

    static int Spread(Mat o) => o == Mat.Oil ? 3 : o == Mat.Hydrogen || o == Mat.Methane || o == Mat.Hydrazine || o == Mat.Thermite ? 2 : 14;

    // a fuel tank goes up whole, as one blast where it was lit (a blast for every cell of it froze the game)
    void LightTank(int x, int y)
    {
        var todo = new Stack<int>(); todo.Push(Id(x, y, 0));
        void Push(int X, int Y) { if (In(X, Y, 0)) todo.Push(Id(X, Y, 0)); }
        while (todo.Count > 0)
        {
            int i = todo.Pop();
            if (cells[i] != Mat.Tank) continue;
            int cx = i % W, cy = i / W;
            Set(cx, cy, 0, Mat.Fire);
            Push(cx - 1, cy); Push(cx + 1, cy); Push(cx, cy - 1); Push(cx, cy + 1);
        }
        TankLit?.Invoke(Center(x, y, 0));
    }

    // a pressure tank bursts: the whole tank becomes its contents, and some of it is thrown clear
    void Rupture(int x, int y, int z)
    {
        Mat tank = Get(x, y, z), content = tank == Mat.O2Tank ? Mat.Oxygen : Mat.Cryo;
        var todo = new Stack<int>(); todo.Push(Id(x, y, 0));
        void Push(int X, int Y) { if (In(X, Y, 0)) todo.Push(Id(X, Y, 0)); }
        int count = 0;
        while (todo.Count > 0 && count < 500)
        {
            int i = todo.Pop();
            if (cells[i] != tank) continue;
            int cx = i % W, cy = i / W;
            Set(cx, cy, 0, content); count++;
            Push(cx - 1, cy); Push(cx + 1, cy); Push(cx, cy - 1); Push(cx, cy + 1);
        }
        for (int n = 0; n < count / 2; n++)
        {
            int px = x + rng.Next(-7, 8), py = y + rng.Next(-7, 8);
            if (Get(px, py, 0) == Mat.Air) Set(px, py, 0, content);
        }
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
            int i = queue.Dequeue(), x = i % W, y = i / W;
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
            int x = i % W, y = i / W;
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

    // Breaks what a blast reaches; returns the number of ore voxels freed. As in Noita a blast is a fan of rays: each goes as far as the radius
    // and pays every cell's hp out of its energy, so soft matter gives way where rock stops it, a hard layer shadows what is behind it and the
    // edge is ragged. A cell whose durability is over the tool's `power` stops the ray. brittleOnly: a crush, which breaks only brittle matter.
    public const float CellsPerNoitaPixel = 1.5f;      // Noita's hp is per pixel of its world; our cells are smaller
    public int Carve(Vector3 p, float radius, int power, float fireChance = 0, bool brittleOnly = false, float energy = 4e6f)
    {
        int ore = 0, r = Mathf.CeilToInt(radius / S), x0 = C(p.x), y0 = C(p.y);
        if (r >= 3) { lastBlast = new Vector2(p.x, p.y) / S; lastBlastRadius = r; }          // pieces this cuts loose are shoved away from here
        Rays(p, radius, power, brittleOnly, energy); foreach (int i in broken) ore += Shatter(i % W, i / W, 0, fireChance);      // the solids
        for (int x = x0 - r; x <= x0 + r; x++) for (int y = y0 - r; y <= y0 + r; y++)      // the rest: what a blast lights
        {
            const int z = 0;
            if (!In(x, y, z) || (Center(x, y, z) - p).sqrMagnitude > radius * radius) continue;
            var m = Get(x, y, z); var info = Info[(int)m];
            if (info.kind == Kind.Solid || info.kind == Kind.Powder) continue;
            if (info.flammable && fireChance > 0) Ignite(x, y, z);
            else if (m == Mat.Air && rng.NextDouble() < fireChance * .4f) Set(x, y, z, Mat.Fire);
        }
        return (ore + 39) / 40;      // nuggets, not cells
    }

    readonly HashSet<int> broken = new HashSet<int>();

    // the cells a blast breaks: rays out to the radius, half a cell a step, each spending its energy on the solids it enters
    void Rays(Vector3 p, float radius, int power, bool brittleOnly, float energy)
    {
        broken.Clear();
        float R = radius / S, px = p.x / S, py = p.y / S;
        int n = Mathf.Max(8, Mathf.CeilToInt(R * 16));
        for (int i = 0; i < n; i++)
        {
            float a = (i + (float)rng.NextDouble()) * 2 * Mathf.PI / n, dx = Mathf.Cos(a) * .5f, dy = Mathf.Sin(a) * .5f, reach = R * (.9f + .2f * (float)rng.NextDouble()), e = energy, x = px, y = py;
            int last = -1;
            for (int s = 0; reach > 0 && s < 4000; s++, reach -= .5f)
            {
                x += dx; y += dy;
                int X = Mathf.FloorToInt(x), Y = Mathf.FloorToInt(y);
                if (!In(X, Y, 0)) break;
                int at = Id(X, Y, 0);
                if (at == last) continue;
                last = at;
                var info = Info[(int)Get(X, Y, 0)];
                if (info.kind != Kind.Solid && info.kind != Kind.Powder) continue;
                if (info.durability > power || brittleOnly && !info.brittle) break;
                broken.Add(at);                                // the last cell a ray can pay for in part still breaks
                e -= info.hp / CellsPerNoitaPixel;
                if (e <= 0) break;
            }
        }
    }

    // one solid or powder cell broken: what it leaves depends on what it was
    int Shatter(int x, int y, int z, float fireChance)
    {
        var m = Get(x, y, z); var kind = Info[(int)m].kind;
        if (kind != Kind.Solid && kind != Kind.Powder) return 0;          // an earlier break in this blast (a tank letting go) already changed it
        Destroyed++; NoteRemoved(x, y);
        if (m == Mat.Tank) LightTank(x, y);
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
            Flyers.Add(new Flyer { pos = c, vel = (dir + Vector2.up * .6f).normalized * push, m = m });
            Set(x, y, 0, Mat.Air);
        }
    }

    public void Fly(float dt)
    {
        for (int i = Flyers.Count - 1; i >= 0; i--)
        {
            var f = Flyers[i];
            f.age += dt; f.vel += Vector2.down * FlyGravity * dt;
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
            for (int up = 0; up < 16 && !put; up++)
                foreach (int dx in new[] { 0, 1, -1, 2, -2 })
                {
                    int X = fx + dx, Y = fy + up;      // straight up, a little to either side
                    if (!In(X, Y, 0)) continue;
                    var k = Info[(int)Get(X, Y, 0)].kind;
                    if (k == Kind.Empty || k == Kind.Gas) { Set(X, Y, 0, f.m); put = true; break; }
                }
            Flyers[i] = Flyers[Flyers.Count - 1]; Flyers.RemoveAt(Flyers.Count - 1);
        }
    }

    // the cylinder: whatever the world carries in metres (thrown matter, loose pieces) is moved to the image nearest x
    public void Localize(float x)
    {
        float lap = W * S, cells = W;
        for (int i = 0; i < Flyers.Count; i++) { var f = Flyers[i]; f.pos.x += Mathf.Round((x - f.pos.x) / lap) * lap; Flyers[i] = f; }
        foreach (var k in Chunks) k.pos.x += Mathf.Round((x / S - k.pos.x) / cells) * cells;
    }

    // ---------- generation ----------
    // How much room there is: metres from each block to the nearest one holding a solid cell
    public float[] Clearance(int step, out int gw, out int gh) => Distance(step, m => Info[(int)m].kind == Kind.Solid, out gw, out gh);

    // On a grid of step x step blocks: metres from each block to the nearest one holding a cell `to` says yes to (0 for those).
    // Two sweeps each way of a chamfer distance, round the cylinder.
    public float[] Distance(int step, Func<Mat, bool> to, out int gw, out int gh)
    {
        int w = gw = W / step, h = gh = H / step;
        var d = new float[w * h];
        for (int i = 0; i < d.Length; i++) d[i] = 1e4f;
        for (int y = 0; y < h * step; y++) for (int x = 0; x < w * step; x++)
            if (to(cells[y * W + x])) d[y / step * w + x / step] = 0;
        void Near(int x, int y, int dx, int dy, float cost)
        {
            int X = x + dx, Y = y + dy;
            if (wrap) X = (X + w) % w; else if (X < 0 || X >= w) return;
            if (Y >= 0 && Y < h && d[Y * w + X] + cost < d[y * w + x]) d[y * w + x] = d[Y * w + X] + cost;
        }
        for (int again = 0; again < 2; again++)
        {
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { Near(x, y, -1, 0, 1); Near(x, y, 0, -1, 1); Near(x, y, -1, -1, 1.41f); Near(x, y, 1, -1, 1.41f); }
            for (int y = h - 1; y >= 0; y--) for (int x = w - 1; x >= 0; x--) { Near(x, y, 1, 0, 1); Near(x, y, 0, 1, 1); Near(x, y, 1, 1, 1.41f); Near(x, y, -1, 1, 1.41f); }
        }
        for (int i = 0; i < d.Length; i++) if (d[i] > 0) d[i] = (d[i] - .5f) * step * S;
        return d;
    }

    // a tremor: the solids in the ball come down as rubble (plating, hull and hard rock stay)
    public void Shake(Vector3 p, float radius)
    {
        int r = Mathf.CeilToInt(radius / S), cx = C(p.x), cy = C(p.y);
        for (int x = cx - r; x <= cx + r; x++) for (int y = cy - r; y <= cy + r; y++)
        {
            var m = Get(x, y, 0);
            if ((x - cx) * (x - cx) + (y - cy) * (y - cy) > r * r || Info[(int)m].kind != Kind.Solid || Info[(int)m].durability > 10) continue;
            Destroyed++; NoteRemoved(x, y); Set(x, y, 0, Rubble_(m));
        }
    }

    public void Fill(int x0, int y0, int z0, int x1, int y1, int z1, Mat m)
    {
        if (m == Mat.RadOre) HasRad = true;
        for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) for (int z = z0; z <= z1; z++)
            if (In(x, y, z)) cells[Id(x, y, z)] = m;
    }

    public void Ball(Vector3Int c, int r, Mat m, Func<Mat, bool> only = null)
    {
        if (m == Mat.RadOre) HasRad = true;
        for (int x = c.x - r; x <= c.x + r; x++) for (int y = c.y - r; y <= c.y + r; y++) for (int z = 0; z < 1; z++)
        {
            if (!In(x, y, z) || (x - c.x) * (x - c.x) + (y - c.y) * (y - c.y) + (z - c.z) * (z - c.z) > r * r) continue;
            var cur = cells[Id(x, y, z)];
            if (cur != Mat.Hull && (only == null || only(cur))) cells[Id(x, y, z)] = m;
        }
    }

    // Called once after generation so loose material settles and reacts from the start.
    public void WakeAll()
    {
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) Wake(x, y, 0);
    }
}
