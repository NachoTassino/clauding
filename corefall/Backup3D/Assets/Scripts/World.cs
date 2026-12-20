using System;
using System.Collections.Generic;
using UnityEngine;

public enum Mat : byte { Air, Rock, Regolith, Metal, Hull, Ice, Fungus, Crystal, Ore, Tank, Sand, Water, Oil, Acid, Lava, Blood, Sludge, Fire, Smoke, Steam }
public enum Kind { Empty, Solid, Powder, Liquid, Gas, Fire }

public struct MatInfo
{
    public Kind kind; public Color color; public int durability; public bool flammable; public float density, glow;
    public MatInfo(Kind k, float r, float g, float b, float a = 1, int dur = 0, bool flam = false, float den = 0, float glow = 0)
    { kind = k; color = new Color(r, g, b, a); durability = dur; flammable = flam; density = den; this.glow = glow; }
}

// Voxel world: terrain, falling powder, flowing liquids, gases, fire and their reactions.
public partial class World
{
    public const float S = 0.25f;         // metres per voxel
    public const int K = 2;               // voxels per half-metre design unit used by level layout
    public const int CH = 16;

    public static readonly MatInfo[] Info = {
        new MatInfo(Kind.Empty, 0,0,0,0),
        new MatInfo(Kind.Solid, .23f,.22f,.29f, dur:2),          // rock
        new MatInfo(Kind.Solid, .31f,.22f,.27f, dur:1),          // regolith
        new MatInfo(Kind.Solid, .66f,.66f,.70f, dur:3),          // metal
        new MatInfo(Kind.Solid, .15f,.15f,.19f, dur:99),         // hull
        new MatInfo(Kind.Solid, .72f,.80f,.93f, dur:1),          // ice
        new MatInfo(Kind.Solid, .70f,.03f,.44f, dur:1, flam:true, glow:.12f),
        new MatInfo(Kind.Solid, .75f,.99f,.02f, dur:2, glow:1.6f),   // crystal
        new MatInfo(Kind.Solid, 1f,.72f,.10f, dur:2, glow:.5f),  // ore
        new MatInfo(Kind.Solid, 1f,.33f,0f, dur:1, flam:true, glow:.12f),   // fuel tank
        new MatInfo(Kind.Powder, .82f,.78f,.68f, dur:1, den:5),
        new MatInfo(Kind.Liquid, .06f,.30f,1f, .55f, den:2),
        new MatInfo(Kind.Liquid, .09f,.05f,.07f, .93f, flam:true, den:1.5f),
        new MatInfo(Kind.Liquid, .72f,1f,.02f, .72f, den:2.5f),
        new MatInfo(Kind.Liquid, 1f,.30f,.01f, den:4, glow:2.4f),
        new MatInfo(Kind.Liquid, .42f,.01f,.05f, .86f, den:2.1f),
        new MatInfo(Kind.Liquid, .36f,.48f,.10f, .85f, den:2.2f),
        new MatInfo(Kind.Fire, 1f,.42f,.04f, .85f),
        new MatInfo(Kind.Gas, .22f,.20f,.27f, .30f),
        new MatInfo(Kind.Gas, .80f,.84f,.92f, .24f),
    };

    public readonly int W, H, D;
    readonly Mat[] cells;
    readonly byte[] life;
    readonly bool[] queued;
    List<int> active = new List<int>(), next = new List<int>();
    readonly System.Random rng;
    public Action<Vector3> TankLit;
    public int Destroyed;

    readonly int cx, cy, cz;
    readonly byte[] dirty;                 // per chunk: 1 solid surface, 2 fluids

    public World(int w, int h, int d, int seed)
    {
        W = w; H = h; D = d;
        cells = new Mat[w * h * d]; life = new byte[cells.Length]; queued = new bool[cells.Length];
        rng = new System.Random(seed);
        cx = (w + CH - 1) / CH; cy = (h + CH - 1) / CH; cz = (d + CH - 1) / CH;
        dirty = new byte[cx * cy * cz];
    }

    public bool In(int x, int y, int z) => x >= 0 && y >= 0 && z >= 0 && x < W && y < H && z < D;
    int Id(int x, int y, int z) => (y * D + z) * W + x;
    public Mat Get(int x, int y, int z) => In(x, y, z) ? cells[Id(x, y, z)] : (y >= H ? Mat.Air : Mat.Hull);
    public static int C(float v) => Mathf.FloorToInt(v / S);
    public Mat At(Vector3 p) => Get(C(p.x), C(p.y), C(p.z));
    public bool Blocks(int x, int y, int z) { var k = Info[(int)Get(x, y, z)].kind; return k == Kind.Solid || k == Kind.Powder; }
    public bool Solid(Vector3 p) => Blocks(C(p.x), C(p.y), C(p.z));
    public static Vector3 Center(int x, int y, int z) => new Vector3((x + .5f) * S, (y + .5f) * S, (z + .5f) * S);

    public void Set(int x, int y, int z, Mat m)
    {
        if (!In(x, y, z)) return;
        int i = Id(x, y, z);
        int bits = Bits(cells[i]) | Bits(m);
        cells[i] = m;
        life[i] = m == Mat.Fire ? (byte)rng.Next(12, 45) : m == Mat.Smoke || m == Mat.Steam ? (byte)rng.Next(30, 90) : (byte)0;
        Touch(x, y, z, bits);
    }
    public void Put(Vector3 p, Mat m) { int x = C(p.x), y = C(p.y), z = C(p.z); if (In(x, y, z) && !Blocks(x, y, z)) Set(x, y, z, m); }

    void Wake(int x, int y, int z)
    {
        if (!In(x, y, z)) return;
        int i = Id(x, y, z);
        var k = Info[(int)cells[i]].kind;
        if (queued[i] || k == Kind.Empty || (k == Kind.Solid && cells[i] != Mat.Ice)) return;
        queued[i] = true; next.Add(i);
    }

    static readonly int[,] N6 = { { 1, 0, 0 }, { -1, 0, 0 }, { 0, 1, 0 }, { 0, -1, 0 }, { 0, 0, 1 }, { 0, 0, -1 } };

    static int Bits(Mat m) => m == Mat.Air ? 0 : Info[(int)m].color.a >= 1 ? 3 : 2;

    void Touch(int x, int y, int z, int bits)
    {
        for (int dx = -3; dx <= 3; dx += 6) for (int dy = -3; dy <= 3; dy += 6) for (int dz = -3; dz <= 3; dz += 6)
        {
            int X = x + dx, Y = y + dy, Z = z + dz;
            X = Mathf.Clamp(X, 0, W - 1); Y = Mathf.Clamp(Y, 0, H - 1); Z = Mathf.Clamp(Z, 0, D - 1);
            dirty[(Y / CH * cz + Z / CH) * cx + X / CH] |= (byte)bits;
        }
        Wake(x, y, z);
        for (int n = 0; n < 6; n++) Wake(x + N6[n, 0], y + N6[n, 1], z + N6[n, 2]);
    }

    public void Step()
    {
        var run = next; next = active; active = run; next.Clear();
        foreach (int i in run) queued[i] = false;
        foreach (int i in run)
        {
            int x = i % W, z = i / W % D, y = i / (W * D);
            Mat m = cells[i];
            switch (Info[(int)m].kind)
            {
                case Kind.Powder: if (TryMove(x, y, z, 0, -1, 0)) TryMove(x, y - 1, z, 0, -1, 0); else Slide(x, y, z); break;
                case Kind.Liquid: if (!React(x, y, z, m)) Flow(x, y, z, m); break;
                case Kind.Fire: Burn(x, y, z); break;
                case Kind.Gas: Rise(x, y, z); break;
                case Kind.Solid: if (m == Mat.Ice) Melt(x, y, z); break;
            }
        }
    }

    bool TryMove(int x, int y, int z, int dx, int dy, int dz)
    {
        int X = x + dx, Y = y + dy, Z = z + dz;
        if (!In(X, Y, Z)) return false;
        int a = Id(x, y, z), b = Id(X, Y, Z);
        var ma = Info[(int)cells[a]]; var mb = Info[(int)cells[b]];
        bool open = mb.kind == Kind.Empty || mb.kind == Kind.Gas || mb.kind == Kind.Fire;
        bool sink = dy < 0 && mb.kind == Kind.Liquid && ma.density > mb.density;
        if (!open && !sink) return false;
        int bits = Bits(cells[a]) | Bits(cells[b]);
        (cells[a], cells[b]) = (cells[b], cells[a]);
        (life[a], life[b]) = (life[b], life[a]);
        Touch(x, y, z, bits); Touch(X, Y, Z, bits);
        return true;
    }

    bool Slide(int x, int y, int z)
    {
        int s = rng.Next(4);
        for (int n = 0; n < 4; n++)
        {
            int k = (s + n) % 4, dx = k == 0 ? 1 : k == 1 ? -1 : 0, dz = k == 2 ? 1 : k == 3 ? -1 : 0;
            if (!Blocks(x + dx, y, z + dz) && TryMove(x, y, z, dx, -1, dz)) return true;
        }
        return false;
    }

    void Flow(int x, int y, int z, Mat m)
    {
        if (TryMove(x, y, z, 0, -1, 0)) { TryMove(x, y - 1, z, 0, -1, 0); return; }
        if (Slide(x, y, z)) return;
        if (m == Mat.Lava && rng.Next(4) != 0) { Wake(x, y, z); return; }
        int s = rng.Next(4);
        for (int n = 0; n < 4; n++)
        {
            int k = (s + n) % 4, dx = k == 0 ? 1 : k == 1 ? -1 : 0, dz = k == 2 ? 1 : k == 3 ? -1 : 0;
            // only spread towards a drop (or out from under more liquid), so flat pools come to rest
            bool pressed = Info[(int)Get(x, y + 1, z)].kind == Kind.Liquid;
            for (int r = 1; r <= 10; r++)
            {
                var there = Info[(int)Get(x + dx * r, y, z + dz * r)].kind;
                if (there != Kind.Empty && there != Kind.Gas) break;
                var under = Info[(int)Get(x + dx * r, y - 1, z + dz * r)].kind;
                if ((pressed || under == Kind.Empty || under == Kind.Gas) && TryMove(x, y, z, dx, 0, dz)) return;
            }
        }
    }

    bool React(int x, int y, int z, Mat m)
    {
        if (m != Mat.Lava && m != Mat.Acid) return false;
        for (int n = 0; n < 6; n++)
        {
            int X = x + N6[n, 0], Y = y + N6[n, 1], Z = z + N6[n, 2];
            Mat o = Get(X, Y, Z);
            if (m == Mat.Lava)
            {
                if (o == Mat.Water || o == Mat.Blood || o == Mat.Sludge) { Set(X, Y, Z, Mat.Steam); Set(x, y, z, Mat.Rock); return true; }
                if (Info[(int)o].flammable) Ignite(X, Y, Z);
                if (o == Mat.Ice) Set(X, Y, Z, Mat.Water);
                if (o == Mat.Air && rng.Next(300) == 0) Set(X, Y, Z, Mat.Fire);
            }
            else if (Info[(int)o].kind == Kind.Solid || Info[(int)o].kind == Kind.Powder)
            {
                if (o == Mat.Hull || o == Mat.Crystal) continue;
                if (rng.Next(14) == 0)
                {
                    Set(X, Y, Z, Mat.Air); Destroyed++;
                    if (rng.Next(3) == 0) Set(x, y, z, Mat.Smoke);
                    return true;
                }
                Wake(x, y, z);
            }
        }
        return false;
    }

    public void Ignite(int x, int y, int z)
    {
        Mat m = Get(x, y, z);
        if (!Info[(int)m].flammable) return;
        if (m == Mat.Tank) { Set(x, y, z, Mat.Fire); TankLit?.Invoke(Center(x, y, z)); }
        else Set(x, y, z, Mat.Fire);
    }

    void Burn(int x, int y, int z)
    {
        int i = Id(x, y, z);
        if (life[i] == 0) { Set(x, y, z, rng.Next(3) == 0 ? Mat.Smoke : Mat.Air); return; }
        life[i]--;
        for (int n = 0; n < 6; n++)
        {
            int X = x + N6[n, 0], Y = y + N6[n, 1], Z = z + N6[n, 2];
            Mat o = Get(X, Y, Z);
            if (o == Mat.Water) { Set(x, y, z, Mat.Steam); return; }
            if (o == Mat.Ice && rng.Next(10) == 0) Set(X, Y, Z, Mat.Water);
            else if (Info[(int)o].flammable && rng.Next(o == Mat.Oil ? 3 : 14) == 0) Ignite(X, Y, Z);
        }
        if (rng.Next(18) == 0) TryMove(x, y, z, 0, 1, 0);
        Wake(x, y, z);
    }

    void Rise(int x, int y, int z)
    {
        int i = Id(x, y, z);
        if (life[i] == 0) { Set(x, y, z, Mat.Air); return; }
        life[i]--;
        if (!TryMove(x, y, z, 0, 1, 0)) { int k = rng.Next(4); TryMove(x, y, z, k == 0 ? 1 : k == 1 ? -1 : 0, 0, k == 2 ? 1 : k == 3 ? -1 : 0); }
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

    // Removes every breakable voxel in a ball; returns the number of ore voxels freed.
    public int Carve(Vector3 p, float radius, int power, float fireChance = 0)
    {
        int ore = 0, r = Mathf.CeilToInt(radius / S), x0 = C(p.x), y0 = C(p.y), z0 = C(p.z);
        for (int x = x0 - r; x <= x0 + r; x++) for (int y = y0 - r; y <= y0 + r; y++) for (int z = z0 - r; z <= z0 + r; z++)
        {
            if (!In(x, y, z) || (Center(x, y, z) - p).sqrMagnitude > radius * radius) continue;
            var m = Get(x, y, z); var info = Info[(int)m];
            if (info.kind == Kind.Solid || info.kind == Kind.Powder)
            {
                if (info.durability > power) continue;
                if (m == Mat.Ore) ore++;
                Destroyed++;
                if (m == Mat.Tank) { Set(x, y, z, Mat.Fire); TankLit?.Invoke(Center(x, y, z)); }
                else Set(x, y, z, rng.NextDouble() < fireChance ? Mat.Fire : Mat.Air);
            }
            else if (m == Mat.Oil && fireChance > 0) Ignite(x, y, z);
            else if (m == Mat.Air && rng.NextDouble() < fireChance * .4f) Set(x, y, z, Mat.Fire);
        }
        return (ore + 7) / 8;
    }

    // ---------- generation ----------
    public void Fill(int x0, int y0, int z0, int x1, int y1, int z1, Mat m)
    {
        for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) for (int z = z0; z <= z1; z++)
            if (In(x, y, z)) cells[Id(x, y, z)] = m;
    }

    public void Ball(Vector3Int c, int r, Mat m, Func<Mat, bool> only = null)
    {
        for (int x = c.x - r; x <= c.x + r; x++) for (int y = c.y - r; y <= c.y + r; y++) for (int z = c.z - r; z <= c.z + r; z++)
        {
            if (!In(x, y, z) || (x - c.x) * (x - c.x) + (y - c.y) * (y - c.y) + (z - c.z) * (z - c.z) > r * r) continue;
            var cur = cells[Id(x, y, z)];
            if (cur != Mat.Hull && (only == null || only(cur))) cells[Id(x, y, z)] = m;
        }
    }

    // the same shapes in half-metre design units
    public void FillU(int x0, int y0, int z0, int x1, int y1, int z1, Mat m) => Fill(x0 * K, y0 * K, z0 * K, x1 * K + K - 1, y1 * K + K - 1, z1 * K + K - 1, m);
    public void BallU(Vector3Int c, int r, Mat m, Func<Mat, bool> only = null) => Ball(c * K + Vector3Int.one, r * K, m, only);

    // Called once after generation so loose material settles and reacts from the start.
    public void WakeAll()
    {
        for (int y = 0; y < H; y++) for (int z = 0; z < D; z++) for (int x = 0; x < W; x++) Wake(x, y, z);
    }
}
