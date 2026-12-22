using System;
using System.Collections.Generic;
using UnityEngine;

// Prototype of a physical material simulation, to try in its own room before it replaces the cell rules (Sim.cs).
// What makes matter feel alive here: every particle keeps a velocity and a temperature; a coarse grid of air carries pressure
// and wind that particles push on and are pushed by; and freezing, boiling, melting and burning follow from temperature.
// One particle per cell, y up, one step is 1/60 s.
public class Matter
{
    public const int Air = 4;                       // an air cell is Air x Air particle cells
    const float Ambient = 20, Fastest = 4;          // degrees; cells per step

    struct Stuff
    {
        public Kind kind; public float gravity, wind, drag, loss, spread, conduct, density, heat;
        public int reach;
    }

    static Stuff Of(Mat m)
    {
        var s = new Stuff { kind = World.Info[(int)m].kind, gravity = .12f, wind = .08f, drag = .03f, loss = .985f, conduct = .15f, density = World.Info[(int)m].density, heat = Ambient };
        switch (m)
        {
            case Mat.Water: s.conduct = .45f; s.reach = 28; break;
            case Mat.Oil: s.conduct = .2f; s.reach = 16; s.loss = .97f; break;
            case Mat.Lava: s.conduct = .3f; s.reach = 2; s.loss = .86f; s.wind = .02f; s.heat = 1150; break;
            case Mat.Sand: s.conduct = .25f; s.wind = .05f; break;
            case Mat.Snow: s.conduct = .2f; s.gravity = .05f; s.wind = .2f; s.loss = .95f; s.heat = -10; break;
            case Mat.Smoke: s.gravity = -.035f; s.wind = .25f; s.drag = .006f; s.loss = .92f; s.spread = .25f; s.heat = 60; break;
            case Mat.Steam: s.gravity = -.055f; s.wind = .25f; s.drag = .006f; s.loss = .92f; s.spread = .3f; s.heat = 125; break;
            case Mat.Fire: s.gravity = -.07f; s.wind = .25f; s.drag = .01f; s.loss = .9f; s.spread = .35f; s.conduct = .5f; s.heat = 900; break;
            case Mat.Ice: s.conduct = .35f; s.heat = -25; break;
            case Mat.Hull: s.conduct = 0; break;
        }
        return s;
    }

    static readonly Stuff[] table = MakeTable();
    static Stuff[] MakeTable() { var t = new Stuff[64]; for (int i = 0; i < World.Info.Length; i++) t[i] = Of((Mat)i); return t; }

    public readonly int W, H;
    public readonly Mat[] type;
    readonly float[] vx, vy, fx, fy, temp;
    readonly byte[] life, stamp;
    byte tick;
    readonly int aw, ah;
    readonly float[] p, u, v, p2, u2, v2;
    readonly bool[] blocked;
    readonly System.Random rng;

    public Matter(int w, int h, int seed)
    {
        W = w; H = h; int n = w * h;
        type = new Mat[n]; vx = new float[n]; vy = new float[n]; fx = new float[n]; fy = new float[n]; temp = new float[n]; life = new byte[n]; stamp = new byte[n];
        aw = w / Air + 2; ah = h / Air + 2;
        p = new float[aw * ah]; u = new float[aw * ah]; v = new float[aw * ah]; p2 = new float[aw * ah]; u2 = new float[aw * ah]; v2 = new float[aw * ah];
        blocked = new bool[aw * ah];
        rng = new System.Random(seed);
        for (int i = 0; i < n; i++) temp[i] = Ambient;
    }

    bool In(int x, int y) => x >= 0 && y >= 0 && x < W && y < H;
    public Mat Get(int x, int y) => In(x, y) ? type[y * W + x] : Mat.Hull;
    public float Temperature(int x, int y) => In(x, y) ? temp[y * W + x] : Ambient;
    public float Pressure(int x, int y) => p[AirAt(x, y)];
    public int Count(Mat m) { int n = 0; foreach (var t in type) if (t == m) n++; return n; }
    int AirAt(int x, int y) => (y / Air + 1) * aw + x / Air + 1;
    float Rand() => (float)rng.NextDouble() - .5f;

    public void Set(int x, int y, Mat m, float speedX = 0, float speedY = 0)
    {
        if (!In(x, y)) return;
        int i = y * W + x;
        type[i] = m; vx[i] = speedX; vy[i] = speedY; fx[i] = fy[i] = 0;
        temp[i] = m == Mat.Air ? Ambient : table[(int)m].heat;
        life[i] = m == Mat.Fire ? (byte)rng.Next(30, 90) : m == Mat.Smoke ? (byte)rng.Next(120, 250) : (byte)0;
    }

    static bool Movable(Kind k) => k == Kind.Powder || k == Kind.Liquid || k == Kind.Gas || k == Kind.Fire;
    static bool Fluid(Kind k) => k == Kind.Gas || k == Kind.Fire;

    // may the particle of matter `m` take the place of what is at j?
    bool Yields(Mat m, int j, int dy)
    {
        var t = type[j];
        if (t == Mat.Air) return true;
        var there = table[(int)t].kind; var here = table[(int)m].kind;
        if (Fluid(there)) return !Fluid(here) || (dy > 0 && table[(int)m].gravity < table[(int)t].gravity);
        if (there != Kind.Liquid || Fluid(here)) return Fluid(here) && there == Kind.Liquid && dy > 0;      // bubbles rise
        float heavier = table[(int)m].density - table[(int)t].density;
        return (dy < 0 && heavier > 0 || dy > 0 && heavier < 0) && rng.Next(3) == 0;
    }

    void Swap(int a, int b)
    {
        (type[a], type[b]) = (type[b], type[a]); (vx[a], vx[b]) = (vx[b], vx[a]); (vy[a], vy[b]) = (vy[b], vy[a]);
        (fx[a], fx[b]) = (fx[b], fx[a]); (fy[a], fy[b]) = (fy[b], fy[a]); (temp[a], temp[b]) = (temp[b], temp[a]); (life[a], life[b]) = (life[b], life[a]);
        stamp[a] = stamp[b] = tick;
    }

    public void Step()
    {
        tick++;
        Wind();
        bool leftward = (tick & 1) == 0;
        for (int y = 0; y < H; y++)                       // bottom up, so a falling body stays together
            for (int k = 0; k < W; k++)
            {
                int x = leftward ? W - 1 - k : k, i = y * W + x;
                var m = type[i];
                if (m == Mat.Air || stamp[i] == tick) continue;
                stamp[i] = tick;
                if (!Change(x, y, i)) continue;
                m = type[i];
                if (Movable(table[(int)m].kind)) Move(x, y, i);
            }
    }

    // ---------- air: wind runs from high pressure to low, and where wind gathers the pressure rises ----------
    void Wind()
    {
        if (tick % 8 == 1)
            for (int ay = 1; ay < ah - 1; ay++)
                for (int ax = 1; ax < aw - 1; ax++)
                {
                    int solid = 0, x0 = (ax - 1) * Air, y0 = (ay - 1) * Air;
                    for (int y = y0; y < y0 + Air; y++) for (int x = x0; x < x0 + Air; x++) if (!In(x, y) || table[(int)type[y * W + x]].kind == Kind.Solid) solid++;
                    blocked[ay * aw + ax] = solid > Air * Air / 2;
                }
        for (int ay = 0; ay < ah; ay++) { blocked[ay * aw] = true; blocked[ay * aw + aw - 1] = true; }
        for (int ax = 0; ax < aw; ax++) { blocked[ax] = true; blocked[(ah - 1) * aw + ax] = true; }
        for (int i = aw + 1; i < aw * (ah - 1) - 1; i++)
        {
            if (blocked[i]) { u[i] = v[i] = 0; continue; }
            float here = p[i];
            u[i] = (u[i] + ((blocked[i - 1] ? here : p[i - 1]) - (blocked[i + 1] ? here : p[i + 1])) * .2f) * .98f;
            v[i] = (v[i] + ((blocked[i - aw] ? here : p[i - aw]) - (blocked[i + aw] ? here : p[i + aw])) * .2f) * .98f;
        }
        for (int i = aw + 1; i < aw * (ah - 1) - 1; i++)
        {
            if (blocked[i]) continue;
            p[i] = (p[i] + (u[i - 1] - u[i + 1] + v[i - aw] - v[i + aw]) * .2f) * .98f;
        }
        Smooth(p, p2); Smooth(u, u2); Smooth(v, v2);
    }

    void Smooth(float[] a, float[] into)
    {
        for (int i = aw + 1; i < aw * (ah - 1) - 1; i++)
        {
            if (blocked[i]) { into[i] = 0; continue; }
            float c = a[i];
            float around = (blocked[i - 1] ? c : a[i - 1]) + (blocked[i + 1] ? c : a[i + 1]) + (blocked[i - aw] ? c : a[i - aw]) + (blocked[i + aw] ? c : a[i + aw]);
            into[i] = Mathf.Clamp(c * .8f + around * .05f, -100, 100);
        }
        Array.Copy(into, a, a.Length);
    }

    // ---------- heat, and what it does ----------
    bool Change(int x, int y, int i)
    {
        var m = type[i]; var s = table[(int)m];
        int d = rng.Next(4), X = x + (d == 0 ? 1 : d == 1 ? -1 : 0), Y = y + (d == 2 ? 1 : d == 3 ? -1 : 0);
        if (In(X, Y))
        {
            int j = Y * W + X;
            if (type[j] == Mat.Air) temp[i] += (Ambient - temp[i]) * .002f;
            else
            {
                float flow = (temp[j] - temp[i]) * .5f * Mathf.Min(s.conduct, table[(int)type[j]].conduct);
                temp[i] += flow; temp[j] -= flow;
                if (m == Mat.Fire && type[j] == Mat.Water) { Become(i, Mat.Smoke); return true; }       // doused
            }
        }
        float t = temp[i];
        switch (m)
        {
            case Mat.Water:
                if (t >= 100) { Become(i, Mat.Steam, Mathf.Max(t, 115)); p[AirAt(x, y)] += .8f; }
                else if (t <= 0) Become(i, Mat.Ice, t);
                break;
            case Mat.Ice: case Mat.Snow: if (t > 2) Become(i, Mat.Water, t); break;
            case Mat.Steam: if (t < 95 && rng.Next(60) == 0) Become(i, Mat.Water, t); break;
            case Mat.Lava: if (t < 700) Become(i, Mat.Basalt, t); break;
            case Mat.Basalt: if (t > 950) Become(i, Mat.Lava, t); break;
            case Mat.Oil: if (t > 220) Become(i, Mat.Fire); break;
            case Mat.Fire:
                temp[i] = s.heat;
                if (life[i] == 0) { if (rng.Next(3) == 0) Become(i, Mat.Smoke); else Become(i, Mat.Air); }
                else life[i]--;
                p[AirAt(x, y)] += .02f;
                break;
            case Mat.Smoke: if (life[i] == 0) Become(i, Mat.Air); else if (tick % 2 == 0) life[i]--; break;
        }
        return type[i] != Mat.Air;
    }

    void Become(int i, Mat m, float? keep = null)
    {
        type[i] = m;
        temp[i] = m == Mat.Air ? Ambient : keep ?? table[(int)m].heat;
        life[i] = m == Mat.Fire ? (byte)rng.Next(30, 90) : m == Mat.Smoke ? (byte)rng.Next(120, 250) : (byte)0;
    }

    // ---------- movement: velocity, gravity and wind carry a particle; what stops it takes part of its speed ----------
    void Move(int x, int y, int i)
    {
        var m = type[i]; var s = table[(int)m]; int a = AirAt(x, y);
        float sx = vx[i] * s.loss + u[a] * s.wind, sy = vy[i] * s.loss + v[a] * s.wind - s.gravity;
        if (s.spread > 0) { sx += Rand() * s.spread; sy += Rand() * s.spread; }
        sx = Mathf.Clamp(sx, -Fastest, Fastest); sy = Mathf.Clamp(sy, -Fastest, Fastest);
        u[a] += (sx - u[a]) * s.drag / Air; v[a] += (sy - v[a]) * s.drag / Air;
        vx[i] = sx; vy[i] = sy;

        float px = fx[i] + sx, py = fy[i] + sy;
        int mx = Mathf.RoundToInt(px), my = Mathf.RoundToInt(py);
        fx[i] = px - mx; fy[i] = py - my;
        int steps = Mathf.Max(Mathf.Abs(mx), Mathf.Abs(my));
        if (steps == 0) return;
        int at = i, cx = x, cy = y;
        for (int k = 1; k <= steps; k++)
        {
            int nx = x + Mathf.RoundToInt(mx * k / (float)steps), ny = y + Mathf.RoundToInt(my * k / (float)steps);
            if (In(nx, ny) && Yields(m, ny * W + nx, ny - cy)) { int j = ny * W + nx; Swap(at, j); at = j; cx = nx; cy = ny; continue; }
            Hit(at, cx, cy, nx, ny, s);
            return;
        }
    }

    void Hit(int i, int x, int y, int nx, int ny, Stuff s)
    {
        if (In(nx, ny))
        {
            int j = ny * W + nx;
            if (Movable(table[(int)type[j]].kind)) { vx[j] += vx[i] * .35f; vy[j] += vy[i] * .35f; }      // momentum passes on: waves
        }
        var m = type[i]; int side = rng.Next(2) * 2 - 1;
        if (Fluid(s.kind)) { Try(m, i, x, y, side, rng.Next(2)); vx[i] *= .5f; vy[i] *= .5f; return; }
        float impact = Mathf.Abs(vy[i]);
        // down a slope, one way or the other
        if (Try(m, i, x, y, side, -1) || Try(m, i, x, y, -side, -1)) { vx[i] *= .8f; vy[i] *= .7f; return; }
        if (s.kind == Kind.Powder) { vx[i] *= .5f; vy[i] = 0; fy[i] = 0; return; }

        // a liquid runs sideways, looking for somewhere lower; a hard landing turns fall into sideways speed
        int dir = Mathf.Abs(vx[i]) > .3f ? (vx[i] > 0 ? 1 : -1) : side;
        if (impact > 1.2f) { vx[i] += dir * impact * .45f; vy[i] = impact * .12f; }
        else vy[i] = 0;
        for (int turn = 0; turn < 2; turn++, dir = -dir)
        {
            int far = 0; bool drop = false;
            for (int k = 1; k <= s.reach; k++)
            {
                if (!In(x + dir * k, y) || !Yields(m, y * W + x + dir * k, 0)) break;
                far = k;
                if (In(x + dir * k, y - 1) && type[(y - 1) * W + x + dir * k] == Mat.Air) { drop = true; break; }
            }
            if (far == 0) { vx[i] *= -.3f; continue; }
            bool pressed = y + 1 < H && type[(y + 1) * W + x] == m;
            if (!drop && !pressed && rng.Next(4) != 0) continue;
            int go = Mathf.Min(far, drop ? 6 : 4), t = y * W + x + dir * go;
            Swap(i, t);
            vx[t] = vx[t] * .6f + dir * .4f;
            return;
        }
        vx[i] *= .6f;
    }

    bool Try(Mat m, int i, int x, int y, int dx, int dy)
    {
        if (!In(x + dx, y + dy)) return false;
        int j = (y + dy) * W + x + dx;
        if (!Yields(m, j, dy)) return false;
        Swap(i, j);
        return true;
    }

    // ---------- what acts on it from outside ----------
    // A body in the box (cells, inclusive) moving at bx, by cells per step shoves loose matter out of its way, the more the faster it
    // goes; nothing is lost. Returns the mean speed of the matter around it, so that a current can carry the body.
    public Vector2 Body(int x0, int y0, int x1, int y1, float bx, float by)
    {
        float share = Mathf.Clamp01((Mathf.Sqrt(bx * bx + by * by) - .2f) / 1.5f), cx = (x0 + x1) / 2f;
        var drift = Vector2.zero; int met = 0;
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                if (!In(x, y)) continue;
                int i = y * W + x;
                if (!Movable(table[(int)type[i]].kind)) continue;
                drift.x += vx[i]; drift.y += vy[i]; met++;
                if ((float)rng.NextDouble() > share) continue;
                int out_ = x >= cx ? 1 : -1, to = Room(x, y, out_, x0, y0, x1, y1);
                if (to < 0) continue;
                Swap(i, to);
                vx[to] = bx * .6f + out_ * (.6f + Mathf.Abs(by) * .5f) + Rand();
                vy[to] = Mathf.Abs(by) * .7f + Mathf.Abs(bx) * .25f + (float)rng.NextDouble();
                int a = AirAt(x, y); u[a] += bx * .1f; v[a] += by * .1f;
            }
        return met > 0 ? drift / met : Vector2.zero;
    }

    // the nearest empty cell outside the box: out to the side, or up
    int Room(int x, int y, int side, int x0, int y0, int x1, int y1)
    {
        for (int r = 1; r <= 40; r++)
            for (int k = 0; k < 3; k++)
            {
                int X = k == 1 ? x : x + side * r, Y = k == 0 ? y : y + r;
                if (In(X, Y) && (X < x0 || X > x1 || Y < y0 || Y > y1) && type[Y * W + X] == Mat.Air) return Y * W + X;
            }
        return -1;
    }

    // a blast: a spike of pressure and heat that throws what is loose and breaks brittle matter to sand
    public void Blast(int x, int y, int radius)
    {
        for (int Y = y - radius; Y <= y + radius; Y++)
            for (int X = x - radius; X <= x + radius; X++)
            {
                float d = Mathf.Sqrt((X - x) * (X - x) + (Y - y) * (Y - y));
                if (!In(X, Y) || d > radius) continue;
                float f = 1 - d / radius; int i = Y * W + X;
                if ((X - x) % Air == 0 && (Y - y) % Air == 0) p[AirAt(X, Y)] += 25 * f;
                var m = type[i];
                if (m == Mat.Basalt || m == Mat.Ice) { if (d < radius * .6f) Become(i, m == Mat.Ice ? Mat.Snow : Mat.Sand); else continue; }
                m = type[i];
                if (m == Mat.Air) { if (d < radius * .35f && rng.Next(3) == 0) Become(i, Mat.Fire); continue; }
                if (!Movable(table[(int)m].kind)) continue;
                var dir = d > .5f ? new Vector2(X - x, Y - y) / d : Vector2.up;
                vx[i] += dir.x * f * 5 + Rand(); vy[i] += dir.y * f * 5 + f * 1.5f + Rand();
                temp[i] += 120 * f;
            }
    }
}
