using System.Collections.Generic;
using Core;
using UnityEngine;

// The objects that have a life (see Prop.life) and hold something. What hurts the player hurts them, and so does losing cells, but
// not knocks or falls. Once hurt they go on losing life until none is left, and what they hold trickles out where they were hit;
// water stops it, unless they are nearly gone. With no life left they go off (see Sim/Blast.cs), with what they still hold.
public partial class Bodies
{
    public class Barrel
    {
        public float life, left;                                             // left: cells of what it holds
        public bool hurt;                                                    // losing life by itself
        public readonly List<(float u, float v, int du, int dv)> holes = new List<(float, float, int, int)>();     // on the drawing, and which way each looks
        internal float since;                                                // the damage since the last hole
        internal float goneU, goneV; internal int gone;                      // the pixels it has just lost: their sum, and how many
        internal int tick, fuse;                                             // fuse: steps from no life to the explosion, so that a pile goes one after another
        internal float was = 100;                                            // its life the step before
        public float pace;                                                   // life a second it is losing, evened out
        public bool Sparking => hurt && life <= Sparks;
    }

    const float Bleed = 10 / 60f;              // life a step, once hurt: ten seconds for a whole one
    const float Smokes = 50, Safe = 30, Sparks = 10;      // the life at which it begins to smoke, below which water no longer saves it, and at which it throws sparks
    const int Holes = 3, Apart = 8;            // no more leaks than these, nor nearer to each other, in cells
    const float Again = 15;                    // the damage that opens another
    const float Doused = .25f;                 // the share of its outside that water has to touch to save it
    const int Touching = 10;                   // as many cells as this are enough for all the damage of what touches it

    const int Radius = 32;                     // of the explosion, the same for all
    const float Shaken = 1.5f;                 // a big explosion hurts them this much more than him: those right beside it go too

    void Barrels()
    {
        for (int i = list.Count - 1; i >= 0; i--)
        {
            var b = list[i]; var it = b.barrel;
            if (it == null) continue;
            it.pace = Mathf.Lerp(it.pace, (it.was - it.life) * 60, .1f); it.was = it.life;
            if (it.life > 0) { Live(b, it); if (it.life == 0) it.fuse = Random.Range(3, 12); }
            else if (--it.fuse <= 0) { GoOff(b); Remove(b); }
        }
    }

    void GoOff(Body b)
    {
        var (p, _, _) = Pose(b);
        grid.Detonate(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y), Radius, b.prop.holds, (int)b.barrel.left, b.prop.energy);
    }

    void Live(Body b, Barrel it)
    {
        // what touches it
        float sum = 0, worst = 0; int outside = 0, water = 0;
        (int x, int y, int dx, int dy) where = default;
        foreach (var (x, y) in b.cells)
            for (int k = 0; k < 4; k++)
            {
                int dx = k == 0 ? 1 : k == 1 ? -1 : 0, dy = k == 2 ? 1 : k == 3 ? -1 : 0;
                if (!grid.In(x + dx, y + dy)) continue;
                int i = (y + dy) * grid.W + x + dx;
                if (grid.held[i] && grid.charge[i] == 0) continue;
                if (!grid.held[i]) { outside++; if (grid.mat[i] == (byte)Mat.Water || grid.mat[i] == (byte)Mat.Brine) water++; }
                if (grid.mat[i] == (byte)b.prop.holds) { if (!grid.OnFire(i)) continue; }      // what it can hold does not hurt it
                float harm = grid.Harm(x + dx, y + dy);
                sum += harm;
                if (harm > worst) { worst = harm; where = (x, y, dx, dy); }
            }
        if (worst > 0) Hurt(b, it, Mathf.Min(worst, sum / Touching) / 60, Local(b, where.x + .5f, where.y + .5f), Facing(b, where.dx, where.dy));
        // what goes off near it
        foreach (var blast in grid.blasts)
        {
            var (x0, y0, x1, y1) = Around(b);
            float power = grid.Power(blast, x0, y0, x1, y1);
            if (power <= 0) continue;
            float x = Mathf.Clamp(blast.x, x0, x1) + .5f, y = Mathf.Clamp(blast.y, y0, y1) + .5f;
            Hurt(b, it, Cells.Blow(blast.big) * (blast.big ? Shaken : 1) * power, Local(b, x, y), Facing(b, blast.x + .5f - x, blast.y + .5f - y));
        }
        if (!it.hurt) return;

        if (water > 0 && water >= Doused * outside && it.life >= Safe) { it.hurt = false; it.holes.Clear(); it.since = 0; return; }
        it.life = Mathf.Max(0, it.life - Bleed);
        if (it.life == 0) return;
        it.tick++;
        if (it.holes.Count > 0 && it.left >= 1 && it.tick % 3 != 0) Leak(b, it);
        if (it.life <= Smokes && it.tick % 14 == 0 && grid.In((b.x0 + b.x1) / 2, b.y1 + 1))
        {
            int x = Random.Range(b.x0 + 3, b.x1 - 2);
            if (grid.Get(x, b.y1 + 1) == Mat.Air) grid.Set(x, b.y1 + 1, Mat.Smoke);
        }
    }

    // `at` is on the drawing, and (du, dv) is the way out from there
    void Hurt(Body b, Barrel it, float much, Vector2 at, (int du, int dv) way)
    {
        it.hurt = true;
        it.life = Mathf.Max(0, it.life - much);
        it.since += much;
        if (it.holes.Count >= Holes || it.holes.Count > 0 && it.since < Again) return;
        foreach (var h in it.holes) if ((new Vector2(h.u, h.v) - at).magnitude < Apart) return;
        it.holes.Add((at.x, at.y, way.du, way.dv)); it.since = 0;
        // the mark it leaves
        for (int v = -1; v <= 1; v++)
            for (int u = -1; u <= 1; u++)
            {
                int U = Mathf.FloorToInt(at.x) + u, V = Mathf.FloorToInt(at.y) + v;
                if (b.shape.Has(U, V) && (u == 0 || v == 0)) b.shape.tone[V * b.shape.W + U] = Prop.Soot;
            }
        for (int k = 0; k < b.cells.Count; k++) grid.shade[b.cells[k].y * grid.W + b.cells[k].x] = b.shape.tone[b.pixels[k]];       // seen even if it lies still
    }

    // a thin stream without much behind it: two cells every three steps, from one hole after another
    void Leak(Body b, Barrel it)
    {
        var h = it.holes[it.tick / 3 % it.holes.Count];
        var pose = Pose(b);
        for (int k = 0; k < b.shape.W + b.shape.H; k++)
        {
            float u = h.u + h.du * k, v = h.v + h.dv * k;
            if (b.shape.Has(Mathf.FloorToInt(u), Mathf.FloorToInt(v))) continue;
            var at = World(pose, b.shape, u, v);
            int x = Mathf.FloorToInt(at.x), y = Mathf.FloorToInt(at.y);
            if (b.cells.Contains((x, y))) continue;                          // the edge of the drawing falls in the middle of a cell
            var out_ = new Vector2(pose.cos * h.du - pose.sin * h.dv, pose.sin * h.du + pose.cos * h.dv) * Random.Range(.6f, .7f) + b.physics.linearVelocity * Unit / 60;
            if (grid.Spout(x, y, b.prop.holds, out_.x, out_.y)) it.left--;
            return;
        }
    }

    // where a leak is, for the sparks; the top of it when it has none
    public Vector2 Wound(Body b)
    {
        if (b.barrel.holes.Count == 0) return new Vector2((b.x0 + b.x1) * .5f, b.y1 + 1);
        var h = b.barrel.holes[0];
        return World(Pose(b), b.shape, h.u + h.du, h.v + h.dv);
    }

    // a point of the room, on the drawing
    static Vector2 Local(Body b, float x, float y)
    {
        var (p, cos, sin) = Pose(b);
        float dx = x - p.x, dy = y - p.y;
        return new Vector2(cos * dx + sin * dy + b.shape.Mx, cos * dy - sin * dx + b.shape.My);
    }

    // a way in the room as one of the four of the drawing
    static (int, int) Facing(Body b, float dx, float dy)
    {
        var (_, cos, sin) = Pose(b);
        return Main(cos * dx + sin * dy, cos * dy - sin * dx);
    }
    static (int, int) Main(float u, float v) => Mathf.Abs(u) >= Mathf.Abs(v) ? (u < 0 ? -1 : 1, 0) : (0, v < 0 ? -1 : 1);

    // it has lost pixels and is about to be made again: each counts as a point of damage, and it leaks from there
    void Torn(Body b)
    {
        var it = b.barrel;
        if (it == null || it.gone == 0) return;
        if (it.life > 0)
        {
            var at = new Vector2(it.goneU, it.goneV) / it.gone;
            Hurt(b, it, it.gone, at, Main(at.x - b.shape.Mx, at.y - b.shape.My));
        }
        it.goneU = it.goneV = it.gone = 0;
    }

    static void Lose(Body b, int u, int v)
    {
        b.shape.Remove(u, v);
        if (b.barrel != null) { b.barrel.goneU += u + .5f; b.barrel.goneV += v + .5f; b.barrel.gone++; }
    }
}
