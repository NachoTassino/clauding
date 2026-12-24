using System.Collections.Generic;
using Core;
using Engine;

// The objects that have a life (see Prop.life) and hold something. What hurts the player hurts them, and so does losing cells,
// and a hard blow or a fall from high (see Bruise in Breaking.cs). Once hurt they go on losing life until none is left, and what they hold trickles out where they were hit;
// water stops it, unless they are nearly gone. With no life left they go off (see Sim/Blast.cs), with what they still hold.
public partial class Bodies
{
    public class Barrel
    {
        public int life; public float left;                                  // left: cells of what it holds
        internal int owed = Cells.Rest;                                      // see Cells.Due
        public bool hurt;                                                    // losing life by itself
        public readonly List<(float u, float v, int du, int dv)> holes = new List<(float, float, int, int)>();     // on the drawing, and which way each looks
        internal int since;                                                  // the damage since the last hole
        internal float goneU, goneV; internal int gone;                      // the pixels it has just lost: their sum, and how many
        internal int tick, fuse;                                             // fuse: steps from no life to the explosion, so that a pile goes one after another
        internal int was;                                                    // its life the step before, in sixtieths
        public float pace;                                                   // life a second it is losing, evened out
        public bool Sparking => hurt && life <= Sparks;
    }

    const int Bleed = 10;                      // life a second, once hurt: ten seconds for a whole one
    const int Smokes = 50, Safe = 30, Sparks = 10;      // the life at which it begins to smoke, below which water no longer saves it, and at which it throws sparks
    const int Holes = 3, Apart = 8;            // no more leaks than these, nor nearer to each other, in cells
    const int Again = 15;                      // the damage that opens another
    const float Jet = 1.9f, Rise = 1.5f;       // how fast it comes out of a hole, and how much of that goes up when the hole is at a side, in cells a step
    const float Doused = .25f;                 // the share of its outside that water has to touch to save it
    const int Enough = 10;                   // as many cells as this are enough for all the damage of what touches it


    void Barrels()
    {
        for (int i = list.Count - 1; i >= 0; i--)
        {
            var b = list[i]; var it = b.barrel;
            if (it == null) continue;
            int now = it.life * 60 - it.owed; it.pace = Mathf.Lerp(it.pace, it.was - now, .1f); it.was = now;
            if (it.life > 0) { Live(b, it); if (it.life == 0) it.fuse = Random.Range(3, 12); }
            else if (--it.fuse <= 0) { GoOff(b); Remove(b); }
        }
    }

    void GoOff(Body b)
    {
        var (p, _, _) = Pose(b);
        grid.Detonate(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y), Cells.Largest, b.prop.holds, (int)b.barrel.left, b.prop.energy);
    }

    // what touches it: the harm it does in a second, where the worst of it is, and how much of its outside is wet
    (int second, int outside, int water, (int x, int y, int dx, int dy) where) Touching(Body b, Mat holds)
    {
        int sum = 0, worst = 0, outside = 0, water = 0;
        (int x, int y, int dx, int dy) where = default;
        foreach (var (x, y) in b.cells)
            for (int k = 0; k < 4; k++)
            {
                int dx = k == 0 ? 1 : k == 1 ? -1 : 0, dy = k == 2 ? 1 : k == 3 ? -1 : 0;
                if (!grid.In(x + dx, y + dy)) continue;
                int i = (y + dy) * grid.W + x + dx;
                if (grid.held[i] && grid.charge[i] == 0) continue;
                if (!grid.held[i]) { outside++; if (grid.mat[i] == (byte)Mat.Water || grid.mat[i] == (byte)Mat.Brine) water++; }
                if (grid.mat[i] == (byte)holds) { if (!grid.OnFire(i)) continue; }      // what it can hold does not hurt it
                if (b.barrel != null && grid.mat[i] == (byte)Mat.Radiation) continue;      // it goes through what it holds and does it nothing
                int harm = grid.Harm(x + dx, y + dy);
                sum += harm;
                if (harm > worst) { worst = harm; where = (x, y, dx, dy); }
            }
        return (Mathf.Min(worst, (sum + Enough - 1) / Enough), outside, water, where);
    }

    // the dummies: what would hurt anybody hurts them, and they never have less life for it
    void Dummies()
    {
        foreach (var b in list)
        {
            if (!b.Still || b.Lit) continue;
            Tell(b, Cells.Due(ref b.owed, Touching(b, Mat.Air).second));
            var (x0, y0, x1, y1) = Around(b);
            foreach (var blast in grid.blasts) { float power = grid.Power(blast, x0, y0, x1, y1); if (power > 0) Tell(b, Cells.Blow(blast.force, power)); }
        }
    }

    // the number over it. A barrel is told by its life, as the object is another each time it loses a piece
    void Tell(Body b, int much)
    {
        if (much > 0) { if (b.Lit) Wear(b, much); else Told(b, much); }
    }
    void Told(Body b, int much)      // (apart: what it asks later takes memory, also when there is nothing to tell)
    {
        object who = (object)b.barrel ?? b;
        harms.Add(who, much, () => { var on = list.Find(o => o == who || o.barrel != null && o.barrel == who); if (on == null || on.cells.Count == 0) return null; return new Vector2((on.x0 + on.x1 + 1) * .5f, on.y1 + 1); });
    }

    void Live(Body b, Barrel it)
    {
        var (second, outside, water, where) = Touching(b, b.prop.holds);
        if (second > 0) Hurt(b, it, Cells.Due(ref it.owed, second), Local(b, where.x + .5f, where.y + .5f), Facing(b, where.dx, where.dy));
        // what goes off near it
        foreach (var blast in grid.blasts)
        {
            var (x0, y0, x1, y1) = Around(b);
            float power = grid.Power(blast, x0, y0, x1, y1);
            if (power <= 0) continue;
            float x = Mathf.Clamp(blast.x, x0, x1) + .5f, y = Mathf.Clamp(blast.y, y0, y1) + .5f;
            Hurt(b, it, Cells.Blow(blast.force, power), Local(b, x, y), Facing(b, blast.x + .5f - x, blast.y + .5f - y));
        }
        if (!it.hurt) return;

        if (water > 0 && water >= Doused * outside && it.life >= Safe) { it.hurt = false; it.holes.Clear(); it.since = 0; return; }
        it.life = Mathf.Max(0, it.life - Cells.Due(ref it.owed, Bleed));
        if (it.life == 0) return;
        it.tick++;
        if (it.holes.Count > 0 && it.left >= 1) Leak(b, it);
        if (it.life <= Smokes && it.tick % 14 == 0 && grid.In((b.x0 + b.x1) / 2, b.y1 + 1))
        {
            int x = Random.Range(b.x0 + 3, b.x1 - 2);
            if (grid.Get(x, b.y1 + 1) == Mat.Air) grid.Set(x, b.y1 + 1, Mat.Smoke);
        }
    }

    // `at` is on the drawing, and (du, dv) is the way out from there
    void Hurt(Body b, Barrel it, int much, Vector2 at, (int du, int dv) way)
    {
        it.hurt = true; Tell(b, much);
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

    // a jet, as what is inside is under pressure: a cell every step, from one hole after another. Out of a side it goes up too, and
    // draws an arc some twelve cells high and fifty long
    void Leak(Body b, Barrel it)
    {
        if (Outlet(b, it.holes[it.tick / 3 % it.holes.Count], out var at, out var speed) && grid.Spout(Mathf.FloorToInt(at.x), Mathf.FloorToInt(at.y), b.prop.holds, speed.x, speed.y)) it.left--;
    }

    // where a hole lets out what is inside, past the edge of the drawing, and at what speed, in cells a step
    bool Outlet(Body b, (float u, float v, int du, int dv) h, out Vector2 at, out Vector2 speed)
    {
        var pose = Pose(b);
        var way = new Vector2(pose.cos * h.du - pose.sin * h.dv, pose.sin * h.du + pose.cos * h.dv);
        speed = (way * Jet + new Vector2(0, Rise * (1 - Mathf.Abs(way.y)))) * Random.Range(.98f, 1.02f) + b.physics.linearVelocity * Unit / 60;
        at = default;
        for (int k = 0; k < b.shape.W + b.shape.H; k++)
        {
            float u = h.u + h.du * k, v = h.v + h.dv * k;
            if (b.shape.Has(Mathf.FloorToInt(u), Mathf.FloorToInt(v))) continue;
            at = World(pose, b.shape, u, v);
            if (!b.cells.Contains((Mathf.FloorToInt(at.x), Mathf.FloorToInt(at.y)))) return true;       // (the edge of the drawing falls in the middle of a cell)
        }
        return false;
    }

    // what is drawn of them: the jet of every hole, and the sparks of those about to go
    public void Show(Exhaust exhaust)
    {
        foreach (var b in list)
        {
            var it = b.barrel;
            if (it == null || !it.hurt || b.cells.Count == 0) continue;
            if (it.left >= 1) foreach (var h in it.holes) if (Outlet(b, h, out var at, out var speed)) exhaust.Jet(at, speed, b.prop.holds);
            if (it.Sparking) for (int k = 0; k < 2; k++) exhaust.Spark(Wound(b), b.prop.spark, b.prop.dying);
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
