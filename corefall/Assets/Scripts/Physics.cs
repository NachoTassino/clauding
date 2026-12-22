using System;
using System.Collections.Generic;
using UnityEngine;

// How loose matter moves, and how whole pieces of terrain fall.
//
// Loose matter (World.Fall / Slide / Pour): every moving cell carries a fall speed (life) and a sideways speed (vx), and its
// material says how it behaves (Motions below): thin liquids splash, slosh and break into drops; thick ones hesitate, cling to
// walls and heap up; coarse powder holds steep slopes, fine powder puffs up when it lands.
//
// Rigid pieces (Chunk): when the cells that hold a piece of rock, metal or ice to the world are removed (a blast, acid, a drill),
// the piece is cut loose, falls and tumbles as one body, and either settles back into cells or crumbles to rubble on a hard hit.
public struct Motion
{
    public float visc;      // chance per step that a cell with somewhere to go goes: thick liquids hesitate
    public float keep;      // share of sideways speed kept each step: what makes a wave slosh or a heap not slump
    public float bounce;    // share of it that comes back off a wall
    public float spray;     // how readily it breaks into drops when falling free
    public float stick;     // chance per step to cling to a wall it hangs beside
    public float splash;    // how much of an impact turns into sideways speed and flung drops (powders: puffs of grains)
    public float slide;     // chance per step to slide off a slope
    public int reach;       // cells a step may take sideways
    public int terminal;    // cells per step, falling
    public int slump;       // how deep the drop beside a grain must be before it slides: 1 settles at 45 degrees, 2 holds steeper
}

public class Chunk
{
    public Mat[,] grid;                 // the piece's own picture, in cells
    public int w, h, count;
    public Vector2 com;                 // centre of mass inside the grid, in cells
    public Vector2[] edge;              // centres of its boundary cells, relative to com
    public Vector2 pos, vel;            // com in world cells, cells per second
    public float angle, omega, inertia, calm, age, touch = 9;
    public HashSet<object> struck = new HashSet<object>();     // what it has already hurt
    public float Speed => vel.magnitude * World.S;             // m/s
    public Vector2 Centre => pos * World.S;                    // metres
    public float Radius => Mathf.Max(w, h) * .6f * World.S;
}

public partial class World
{
    static readonly Motion[] Motions = MakeMotions();

    static Motion[] MakeMotions()
    {
        var t = new Motion[64];
        for (int i = 0; i < t.Length; i++) t[i] = new Motion { visc = 1, keep = .7f, bounce = .3f, spray = .25f, splash = .6f, slide = 1, reach = 5, terminal = 6, slump = 1 };
        void L(Mat m, float visc, float keep, float bounce, int reach, int term, float spray, float stick, float splash)
            => t[(int)m] = new Motion { visc = visc, keep = keep, bounce = bounce, reach = reach, terminal = term, spray = spray, stick = stick, splash = splash, slide = 1, slump = 1 };
        void P(Mat m, float slide, int slump, int term, float splash)
            => t[(int)m] = new Motion { visc = 1, keep = 0, slide = slide, slump = slump, terminal = term, splash = splash, reach = 1 };
        //                     visc  keep  bounce reach term spray stick splash
        L(Mat.Water,           1f,   .78f, .45f,  6,   6,   .18f, 0,    1f);
        L(Mat.Acid,            .92f, .76f, .35f,  6,   6,   .16f, 0,    .9f);
        L(Mat.Cryo,            .95f, .76f, .35f,  6,   6,   .16f, 0,    .9f);
        L(Mat.Hydrazine,       .8f,  .70f, .25f,  4,   5,   .12f, .05f, .8f);
        L(Mat.Oil,             .6f,  .55f, .15f,  3,   5,   .18f, .12f, .55f);
        L(Mat.Blood,           .5f,  .45f, .1f,   3,   4,   .12f, .3f,  .45f);
        L(Mat.Sludge,          .28f, .22f, 0f,    2,   3,   .04f, .45f, .25f);
        L(Mat.Lava,            .16f, .10f, 0f,    1,   2,   0f,   .55f, .15f);
        L(Mat.Lift,            1f,   .5f,  .2f,   3,   3,   .1f,  0,    .3f);
        //                     slide slump term splash
        P(Mat.Sand,            .9f,  1,   6,  .35f);
        P(Mat.Thermite,        .85f, 1,   6,  .15f);
        P(Mat.Sulfur,          .8f,  1,   5,  .3f);
        P(Mat.Scrap,           .7f,  2,   7,  .05f);
        P(Mat.Rubble,          .6f,  2,   7,  .12f);
        P(Mat.Snow,            .5f,  2,   3,  .7f);
        P(Mat.Ash,             .65f, 1,   3,  .8f);
        return t;
    }

    // what is drawn at an empty cell: a free-falling drop below it is drawn stretched up over as many cells as it fell last step,
    // so a stream reads as a stream and not as dots
    public Mat Streak(int x, int y)
    {
        // read-only, so the survey can call it from many threads at once
        int cx = wrap ? Wx(x) : x;
        Mat Raw(int k) { int Y = y - k; return cx >= 0 && Y >= 0 && cx < W && Y < H ? cells[Y * W + cx] : (Y >= H ? Mat.Air : Mat.Hull); }
        var found = Mat.Air;
        for (int d = 1; d <= 6; d++)
        {
            var under = Raw(d);
            if (under == Mat.Air) continue;
            if (Info[(int)under].kind == Kind.Liquid)
            {
                var beyond = Info[(int)Raw(d + 1)].kind;
                if ((beyond == Kind.Empty || beyond == Kind.Gas || beyond == Kind.Fire) && d <= Math.Max(2, (int)life[(y - d) * W + cx])) found = under;
            }
            break;
        }
        return found;
    }

    // ---------- rigid pieces ----------
    public readonly List<Chunk> Chunks = new List<Chunk>();
    public const int MostChunks = 24, AnchorSize = 6000;
    public Action<Chunk, float> Thud;                       // a piece hit something hard: the piece and its speed in m/s
    readonly HashSet<int> check = new HashSet<int>();       // cells beside something that was just removed
    int[] mark; int markId;
    readonly List<int> flood = new List<int>();
    Vector2 lastBlast; float lastBlastRadius;

    public static bool NoDrops;                              // the harness switches flung drops off to see what they change

    static bool Rigid(Mat m) => Info[(int)m].kind == Kind.Solid && Info[(int)m].support != Support.Fixed;
    static bool Firm(Mat m) => Info[(int)m].kind == Kind.Solid && Info[(int)m].support == Support.Fixed;      // never falls, and holds what touches it

    // what a rigid cell turns into when its piece breaks up
    public static Mat Rubble_(Mat m)
    {
        switch (m)
        {
            case Mat.Metal: case Mat.Rust: case Mat.Drum: case Mat.Crate: case Mat.Tank: case Mat.O2Tank: case Mat.CryoTank: return Mat.Scrap;
            case Mat.Ice: case Mat.DryIce: case Mat.MethaneIce: return Mat.Snow;
            case Mat.Glass: case Mat.Crystal: return Mat.Sand;
            case Mat.Moss: case Mat.Fungus: return Mat.Ash;
            default: return Mat.Rubble;
        }
    }

    void NoteRemoved(int x, int y) { if (In(x, y, 0)) check.Add(y * W + Wx(x)); }

    // after the step: any group of breakable or loose solids beside a removed cell that fixed matter or the world's frame no longer holds is cut loose
    void Supports()
    {
        if (check.Count == 0) return;
        if (mark == null) mark = new int[cells.Length];
        markId++;
        var seeds = new List<int>(check); check.Clear();
        foreach (int s in seeds)
        {
            int sx = s % W, sy = s / W;
            for (int n = 0; n < 8; n++)
            {
                int x = Wx(sx + D8[n, 0]), y = sy + D8[n, 1];
                if (!In(x, y, 0)) continue;
                int start = y * W + x;
                if (!Rigid(cells[start]) || mark[start] == markId || mark[start] == -markId) continue;
                flood.Clear(); flood.Add(start); mark[start] = markId;
                bool anchored = false;
                for (int h = 0; h < flood.Count && !anchored; h++)
                {
                    int c = flood[h], cx = c % W, cy = c / W;
                    if (cy == 0 || cy == H - 1) { anchored = true; break; }      // the floor and the lid hold; the sides are the seam
                    for (int k = 0; k < 8; k++)
                    {
                        int j = (cy + D8[k, 1]) * W + Wx(cx + D8[k, 0]);
                        if (mark[j] == markId) continue;
                        // a loose thing is held only from below; anything else by whatever fixed matter touches it
                        if (mark[j] == -markId || Firm(cells[j]) && (Info[(int)cells[c]].support != Support.Loose || D8[k, 1] < 0)) { anchored = true; break; }
                        if (!Rigid(cells[j])) continue;
                        mark[j] = markId; flood.Add(j);
                    }
                    if (flood.Count > AnchorSize) anchored = true;
                }
                if (anchored) foreach (int c in flood) mark[c] = -markId;
                else Detach(flood);
            }
        }
    }

    void Detach(List<int> idx)
    {
        if (idx.Count < 14 || Chunks.Count >= MostChunks)
        {
            foreach (int c in idx) { Destroyed++; Set(c % W, c / W, 0, Rubble_(cells[c])); }       // crumbs fall as powder
            return;
        }
        int rx = idx[0] % W, x0 = int.MaxValue, y0 = H, x1 = int.MinValue, y1 = 0;
        int Ux(int c) => rx + Dx(rx, c % W);                     // the cell's x next to the first one's: a piece may straddle the seam
        foreach (int c in idx) { int x = Ux(c), y = c / W; x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y); }
        var k = new Chunk { w = x1 - x0 + 1, h = y1 - y0 + 1, count = idx.Count };
        k.grid = new Mat[k.w, k.h];
        Vector2 sum = Vector2.zero;
        foreach (int c in idx) { int gx = Ux(c) - x0, gy = c / W - y0; k.grid[gx, gy] = cells[c]; sum += new Vector2(gx + .5f, gy + .5f); }
        k.com = sum / k.count;
        var edge = new List<Vector2>();
        for (int gx = 0; gx < k.w; gx++) for (int gy = 0; gy < k.h; gy++)
        {
            if (k.grid[gx, gy] == Mat.Air) continue;
            Vector2 o = new Vector2(gx + .5f, gy + .5f) - k.com;
            k.inertia += o.sqrMagnitude + .17f;
            bool rim = gx == 0 || gy == 0 || gx == k.w - 1 || gy == k.h - 1 || k.grid[gx - 1, gy] == Mat.Air || k.grid[gx + 1, gy] == Mat.Air || k.grid[gx, gy - 1] == Mat.Air || k.grid[gx, gy + 1] == Mat.Air;
            if (rim) edge.Add(o);
        }
        k.edge = edge.ToArray();
        k.pos = new Vector2(x0, y0) + k.com;
        // a blast shoves the pieces it cut loose
        var away = k.pos - lastBlast; float dist = away.magnitude;
        if (lastBlastRadius > 0 && dist < lastBlastRadius * 3) k.vel = (dist > .01f ? away / dist : Vector2.up) * (60 + 40 * lastBlastRadius / 20f) / (1 + dist / lastBlastRadius);
        k.omega = ((float)rng.NextDouble() - .5f) * 6;          // a little tumble, so nothing balances on a point
        foreach (int c in idx) { Destroyed++; Set(c % W, c / W, 0, Mat.Air); }
        Chunks.Add(k);
    }

    // the cells a piece covers at its current pose (the same raster is drawn and, on settling, stamped into the world)
    public void Raster(Chunk k, float angle, List<(int x, int y, Mat m)> into)
    {
        into.Clear();
        float c = Mathf.Cos(angle), s = Mathf.Sin(angle), ex = float.MaxValue, ey = float.MaxValue, fx = -ex, fy = -ey;
        foreach (var corner in new[] { new Vector2(0, 0), new Vector2(k.w, 0), new Vector2(0, k.h), new Vector2(k.w, k.h) })
        {
            var r = corner - k.com; var q = new Vector2(c * r.x - s * r.y, s * r.x + c * r.y);
            ex = Mathf.Min(ex, q.x); fx = Mathf.Max(fx, q.x); ey = Mathf.Min(ey, q.y); fy = Mathf.Max(fy, q.y);
        }
        for (int py = Mathf.FloorToInt(k.pos.y + ey); py <= Mathf.FloorToInt(k.pos.y + fy); py++)
            for (int px = Mathf.FloorToInt(k.pos.x + ex); px <= Mathf.FloorToInt(k.pos.x + fx); px++)
            {
                float rx = px + .5f - k.pos.x, ry = py + .5f - k.pos.y;
                int gx = Mathf.FloorToInt(k.com.x + c * rx + s * ry), gy = Mathf.FloorToInt(k.com.y - s * rx + c * ry);
                if (gx >= 0 && gy >= 0 && gx < k.w && gy < k.h && k.grid[gx, gy] != Mat.Air) into.Add((px, py, k.grid[gx, gy]));
            }
    }

    readonly List<(Vector2 r, Vector2 n)> contacts = new List<(Vector2, Vector2)>();
    readonly List<Vector2> smash = new List<Vector2>();         // brittle cells a fast piece is driving through this step
    readonly List<(int x, int y, Mat m)> scratch = new List<(int, int, Mat)>();
    const float Gravity = FlyGravity / S;       // cells per second squared

    // moves every piece by dt seconds: gravity, then contacts with the cells around it, solved as impulses
    public void Roll(float dt)
    {
        for (int i = Chunks.Count - 1; i >= 0; i--)
        {
            var k = Chunks[i]; k.age += dt;
            int sub = Mathf.Clamp(Mathf.CeilToInt((k.vel.magnitude + Mathf.Abs(k.omega) * Mathf.Max(k.w, k.h) * .5f) * dt / .5f), 1, 12);
            float h = dt / sub, hit = 0; bool touching = false;
            for (int s = 0; s < sub; s++)
            {
                k.vel += Vector2.down * Gravity * h;
                if (Info[(int)Get(Mathf.FloorToInt(k.pos.x), Mathf.FloorToInt(k.pos.y), 0)].kind == Kind.Liquid) { k.vel *= 1 - 2.5f * h; k.omega *= 1 - 3 * h; }
                k.pos += k.vel * h; k.angle += k.omega * h;
                float cs = Mathf.Cos(k.angle), sn = Mathf.Sin(k.angle);
                contacts.Clear(); smash.Clear();
                bool fast = k.vel.magnitude * S > 5;
                foreach (var e in k.edge)
                {
                    var r = new Vector2(cs * e.x - sn * e.y, sn * e.x + cs * e.y); var q = k.pos + r;
                    int cx = Mathf.FloorToInt(q.x), cy = Mathf.FloorToInt(q.y);
                    if (!Blocks(cx, cy, 0)) continue;
                    if (fast && Info[(int)Get(cx, cy, 0)].brittle) { smash.Add(new Vector2(cx, cy)); continue; }      // brittle: it gives way instead of stopping the piece
                    var n = Vector2.zero;
                    for (int d = 0; d < 8; d++) if (!Blocks(cx + D8[d, 0], cy + D8[d, 1], 0)) n += new Vector2(D8[d, 0], D8[d, 1]);
                    if (n.sqrMagnitude < .01f) n = k.vel.sqrMagnitude > 1 ? -k.vel : Vector2.up;
                    contacts.Add((r, n.normalized));
                    if (contacts.Count >= 64) break;
                }
                if (smash.Count > 0)
                {
                    float spd = k.vel.magnitude * S;
                    foreach (var sm in smash) Carve(Center((int)sm.x, (int)sm.y, 0), .6f + spd * .04f, 8, 0, true);
                    k.vel *= .85f; k.omega *= .9f;
                }
                if (contacts.Count == 0) continue;
                touching = true;
                var avg = Vector2.zero; foreach (var c in contacts) avg += c.n;
                if (avg.sqrMagnitude > .01f) k.pos += avg.normalized * .3f;
                for (int it = 0; it < 4; it++)
                    foreach (var (r, n) in contacts)
                    {
                        var v = k.vel + k.omega * new Vector2(-r.y, r.x); float vn = Vector2.Dot(v, n);
                        if (vn >= 0) continue;
                        if (it == 0) hit = Mathf.Max(hit, -vn);
                        float rn = r.x * n.y - r.y * n.x, e = it == 0 && -vn > 60 ? .2f : 0;
                        float j = -(1 + e) * vn / (1f / k.count + rn * rn / k.inertia);
                        k.vel += n * j / k.count; k.omega += rn * j / k.inertia;
                        v = k.vel + k.omega * new Vector2(-r.y, r.x);
                        var t = new Vector2(-n.y, n.x); float rt = r.x * t.y - r.y * t.x;
                        float jt = Mathf.Clamp(-Vector2.Dot(v, t) / (1f / k.count + rt * rt / k.inertia), -.6f * j, .6f * j);
                        k.vel += t * jt / k.count; k.omega += rt * jt / k.inertia;
                    }
                k.omega *= 1 - 4 * h;
            }
            if (hit * S > 8 + k.count / 150f && k.count > 20) { Thud?.Invoke(k, hit * S); Crumble(k); Chunks.RemoveAt(i); continue; }
            if (hit * S > 3) Thud?.Invoke(k, hit * S);
            k.touch = touching ? 0 : k.touch + dt;            // a piece resting on rock bobs a little: touching within the last moments counts
            k.calm = k.touch < .25f && k.vel.magnitude < 22 && Mathf.Abs(k.omega) < 1.6f ? k.calm + dt : 0;
            if (k.calm > .35f || k.age > 25) { Settle(k); Chunks.RemoveAt(i); }
        }
    }

    // a hard landing: the piece breaks up into powder where it hit, and some of it jumps
    void Crumble(Chunk k)
    {
        Raster(k, k.angle, scratch);
        int thrown = 0;
        var upv = Vector2.up;
        foreach (var (x, y, m) in scratch)
        {
            for (int up = 0; up < 6; up++)
            {
                int X = x, Y = y + up;
                if (!In(X, Y, 0) || Blocks(X, Y, 0)) continue;
                if (thrown < 40 && rng.Next(12) == 0 && Flyers.Count < MostFlyers)
                {
                    thrown++;
                    var side = new Vector2(upv.y, -upv.x); float along = Vector2.Dot(k.vel, side), rise = Vector2.Dot(k.vel, upv);
                    Flyers.Add(new Flyer { pos = Center(X, Y, 0), vel = side * (along * S * .4f + ((float)rng.NextDouble() - .5f) * 5) + upv * (Mathf.Abs(rise) * S * .3f + (float)rng.NextDouble() * 3), m = Rubble_(m) });
                }
                else Set(X, Y, 0, Rubble_(m));
                break;
            }
        }
    }

    // at rest: square up to the grid and stamp the piece back in as cells
    void Settle(Chunk k)
    {
        float angle = Mathf.Round(k.angle / (Mathf.PI / 2)) * Mathf.PI / 2;
        float cs = Mathf.Cos(angle), sn = Mathf.Sin(angle);
        var first = new Vector2(.5f, .5f) - k.com; var p0 = k.pos + new Vector2(cs * first.x - sn * first.y, sn * first.x + cs * first.y);
        k.pos += new Vector2(Mathf.Floor(p0.x) + .5f - p0.x, Mathf.Floor(p0.y) + .5f - p0.y);        // cell centres land on cell centres
        Raster(k, angle, scratch);
        bool Clear(int d) { foreach (var (x, y, _) in scratch) if (!In(x, y + d, 0) || Blocks(x, y + d, 0)) return false; return true; }
        int lift = 0;                                           // the nudge that puts it right on the rock: down to touch, or up to clear it
        if (Clear(0)) while (lift > -4 && Clear(lift - 1)) lift--;
        else { lift = 1; while (lift < 6 && !Clear(lift)) lift++; }
        foreach (var (x0, y0, m) in scratch)
        {
            int x = x0, y = y0 + lift;
            if (!In(x, y, 0) || Blocks(x, y, 0)) { if (In(x, y, 0)) Set(x, y, 0, Rubble_(m)); continue; }
            Set(x, y, 0, m);
        }
    }

    // loose matter that rock or a piece fell onto, for the harness: how many chunks are still in the air
    public int Loose => Chunks.Count;
}
