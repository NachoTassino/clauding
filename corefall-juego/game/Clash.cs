using System;
using System.Collections.Generic;
using Core;
using Engine;

// The player and the objects: who gives way to whom, by what each weighs. He is not in Box2D, where he would be something no wood can move and would
// drag whatever he stands on: here each object that touches him changes momentum with him, along the way its own outline faces him there
public partial class Bodies
{
    const float His = Player.Load / (Unit * Unit), Legs = 2 * His;      // what he weighs, and what he counts for on his feet against a push from the side
    const float Hop = 60 / Unit;               // a cell a step, in m/s
    const float Weighs = Gravity / 60;         // the speed that falling adds in a step
    const float Side = 216;                    // the blow his legs hold from a side (mass by m/s): a crate of 32 at 17 m/s
    const float Top = 4500;                    // and from above, by its energy: a crate of 32 from 50 cells over his head, one of 20 from 130
    const float Crushes = 95;                  // the mass that brings him down just by lying on him
    const float Bulk = 40;                     // of what is heavier than this they hold much less
    const float Carries = 34;                  // the most he bears on his head: a crate of 32 x 32 is 25.6
    const float Deep = 6;                      // cells of it inside him: it is on him, rather than against him
    const int Flat = 9;                        // how high he is when he lies
    const float Lifts = 3.5f;                   // m/s: how fast he lifts what lies on him
    readonly List<(Body b, int rows)> upon = new List<(Body b, int rows)>();
    float burden;                              // what he bears on his head, evened out

    Body bore; Vector2 within, was;           // what he stood on in the last step, and the point of it under him: in it, and where that was

    // how an object and his box meet, in cells of his: counted over the box and the cells round it
    struct Touch
    {
        public int n, left, right, over, feet, low, high; public float feetX; public Vector2 at; public float xx, yy, xy;
        public bool Any => n > 0 || over > 0;
    }

    void Meet(Player he)
    {
        if (he.Down) { LieUnder(he); return; }
        Body under = null; Vector2 sole = default; int most = 0; float bears = 0, pressed = 0;
        foreach (var b in list)
        {
            if (b.hung || !Near(b, he)) continue;                                   // (he passes before what is fixed to the terrain)
            var pose = Pose(b); var t = Scan(b, pose, he); var v = b.physics.linearVelocity;
            // what goes more than a cell in a step is met where it first touches him, not wherever it got to
            float hops = v.magnitude / Hop;
            if (!t.Any && hops > 1 && !b.Still)
                for (int k = 1, all = Mathf.CeilToInt(hops); k <= all && !t.Any; k++)
                {
                    var there = pose; there.p += v / Hop * k / all; t = Scan(b, there, he); if (!t.Any) continue;
                    if (Walled(b, there)) { t = default; break; }                       // (not through a wall)
                    b.physics.position = there.p / Unit; pose = there;
                }
            if (t.feet > most && t.high <= 3) { most = t.feet; under = b; sole = new Vector2(t.feetX / t.feet, he.Cy); }
            if (t.Any && !b.Still && !(b.age < 12 && b.prop?.item != null)) { Clash(b, t, pose, he, ref bears, ref pressed); if (he.Down) { burden = 0; if (under != null) he.Bed = he.Cy; return; } }
        }
        he.Alights(Sinks(under, sole)); if (he.Dead) return;
        burden += (Mathf.Min(bears, 60) - burden) * .12f;
        if (burden > Carries) { burden = 0; he.Fell(0); if (under != null) he.Bed = he.Cy; return; }
        if (under != null) Stand(under, sole, he, pressed); else bore = null;

        if (he.Push != 0)
        {
            var b = Holding(he.PushX, he.PushY);
            if (b != null && b != under && !b.Still && b.physics.linearVelocity.x * he.Push < ShoveSpeed)
                b.physics.ApplyForceToCenter(new Vector2(he.Push * Shove, 0), true);
        }
    }

    // he weighs on what he stands on, with what he bears, and goes where it goes
    void Stand(Body b, Vector2 sole, Player he, float more)
    {
        if (b.Still) return;
        // (as far as it really went: how fast it goes now is not yet what the ground leaves of that)
        if (bore == b && he.Vy <= 0) he.Ride((b.physics.GetWorldPoint(within) * Unit - was).x);
        bore = b; within = b.physics.GetLocalPoint(sole / Unit); was = sole;
        b.physics.ApplyForce(new Vector2(0, -His * Gravity - Mathf.Min(more * 60, 4 * Carries * Gravity)), sole / Unit, true);
    }

    // how fast a point of it goes down, in cells a step
    static float Sinks(Body b, Vector2 at) => b == null ? 0 : Mathf.Max(0, -b.physics.GetWorldPointVelocity(at / Unit).y / Hop);

    // one object against him, on his feet or in the air. `bears`: what lies on his head, by its mass; `pressed`: what goes through him to what he stands on
    void Clash(Body b, Touch t, (Vector2 p, float cos, float sin) pose, Player he, ref float bears, ref float pressed)
    {
        bool stands = (he.Grounded || he.HitY < 0) && he.Vy <= 0; float mass = b.physics.mass, inertia = b.physics.inertia; var centre = pose.p;
        // what comes up under his feet lifts him, and throws him when it comes fast; unless something over him holds him down
        bool within = t.n > .7f * b.shape.Count; float foot = within ? centre.x : t.feet > 0 ? t.feetX / t.feet : 0;
        bool rises = t.n > 0 && (t.feet > 0 || within && stands) && t.high <= (mass < His ? 11 : 3), held = false;      // (something small that is nearly all in him he steps on)
        if (rises)
        {
            var sole = new Vector2(foot, he.Cy) / Unit; float up = b.physics.GetWorldPointVelocity(sole).y;
            if (he.Raise(Mathf.Min(t.high + 1, 3)))
            {
                if (up < 3 || up / Hop <= he.Vy) return;
                float lever = sole.x - centre.x / Unit, throws = (up - he.Vy * Hop) / (1 / mass + lever * lever / inertia + 1 / His); he.Vy += throws / His / Hop;
                b.physics.linearVelocity -= Vector2.up * (throws / mass); b.physics.angularVelocity -= lever * throws / inertia * Mathf.Rad2Deg; return;
            }
            if (up <= 0) return;
            held = true;
        }

        // the way out is where his outline is covered (the sum of the normals of the object's own outline inside him is the same, the other way round); if it goes right
        // through him, or is all in him, by the nearest end of him
        var n = new Vector2(t.right - t.left, t.over - t.feet); float length = n.magnitude, deep;
        // (of something fast the first touch is all there is to go by, and that is often the corner of his head: its own outline there says it)
        if (!rises && t.n <= 2 && b.physics.linearVelocity.magnitude > 4) { var its = Inwards(b, pose, t.at); if (its != Vector2.zero) { n = its * 2; length = 2; } }
        if (rises) { n = Vector2.down; deep = t.high + 1; }
        else if (length >= 2) { n /= length; deep = t.n / length; }
        else
        {
            var off = t.at - new Vector2(he.Cx + Player.Wide * .5f, he.Cy + Player.Tall * .5f); bool upwards = Mathf.Abs(off.y) * Player.Wide > Mathf.Abs(off.x) * Player.Tall;
            n = upwards ? new Vector2(0, Mathf.Sign(off.y)) : new Vector2(Mathf.Sign(off.x), 0); deep = upwards ? off.y > 0 ? Player.Tall - t.low : t.high + 1 : Player.Wide * .5f;
        }
        if (stands && n.y < 0 && !held) { n = new Vector2(n.x == 0 ? Mathf.Sign(centre.x - he.Cx - Player.Wide * .5f) : Mathf.Sign(n.x), 0); }        // (never out through the ground)

        // the point: under its centre of mass if it touches him there, or else the end of where it does. So what is balanced stays, and what is not tips
        var way = new Vector2(-n.y, n.x); float half = Mathf.Sqrt(Mathf.Max(0, 3 * (way.x * way.x * t.xx + 2 * way.x * way.y * t.xy + way.y * way.y * t.yy)));
        float along = Vector2.Dot(centre - t.at, way), clamped = Mathf.Clamp(along, -half, half); var at = t.at + way * clamped; bool balanced = along == clamped;
        var arm = (at - centre) / Unit; float turns = arm.x * n.y - arm.y * n.x;

        // how fast each goes along it. On his feet he does not run into what comes: his legs only hold
        var speed = b.physics.GetWorldPointVelocity(at / Unit); var his = new Vector2(he.Vx, he.HitY > 0 ? he.Hit : stands ? 0 : he.Vy) * Hop;
        if (stands && his.x * n.x > 0) his.x = 0;
        float comes = -Vector2.Dot(speed, n), goes = -Vector2.Dot(his, n), closing = comes - goes;
        // what each gives: held up by the ground, or against a wall, he gives nothing
        int back = n.x > 0 ? -1 : 1; bool backed = Mathf.Abs(n.x) > .3f && he.Backed(back);
        float sideways = backed ? 0 : n.x * n.x / (stands ? Legs : His), upright = stands || held ? 0 : n.y * n.y / His;
        float gives = 1 / mass + turns * turns / inertia, lets = sideways + upright;
        float apart = Mathf.Min(.2f * Mathf.Max(0, deep - (n.y > .7f ? 1 : 0)), .25f) * Hop + (stands && n.y > 0 && t.n > 0 ? Weighs * n.y : 0);      // it comes out of him little by little, and what lies on his head does not fall (what only touches it may lie on something else)
        float blow = (closing + apart) / (gives + lets), hit = closing / (gives + lets);
        if (blow <= 0) { if (deep > Deep && mass > His) he.Fell(back); return; }

        int harm = within ? 0 : Blows.Harm(mass, comes - Mathf.Max(0, goes));      // (what is all in him came out of his hands)
        if (harm > 0) he.Strike(harm);
        if (he.Dead) return;

        // beyond what his legs hold he goes down, and it goes on over him with all but what they took
        float less = Mathf.Min(1, Bulk * Bulk / (mass * mass)), side = Mathf.Max(48, Side * less);
        bool falls = deep > Deep && mass > His || stands && (hit * Mathf.Abs(n.x) > side || n.y > 0 && (.5f * hit * closing * n.y > Top * less || mass > Crushes && blow * n.y > Weighs * Crushes));
        if (falls) blow = Mathf.Min(blow, side);
        b.physics.linearVelocity += n * (blow / mass); b.physics.angularVelocity += turns * blow / inertia * Mathf.Rad2Deg; b.physics.awake = true;
        if (balanced && !falls) b.physics.angularVelocity *= .85f;                 // (it rubs against him)
        if (falls) { he.Vx -= backed ? 0 : .5f * Mathf.Max(0, hit) * n.x / Legs / Hop; he.Fell(Mathf.Abs(n.x) > .1f ? back : 0); return; }

        if (stands) { bears += Mathf.Max(0, blow * n.y) / Weighs; pressed += Mathf.Max(0, blow * n.y); if (his.x == 0 && he.Vx * n.x > 0 && comes > 1) he.Vx = 0; }
        else if (!held) he.Vy = (his.y - blow * n.y / His) / Hop;
        if (!backed) he.Shove(-blow * n.x / (stands ? Legs : His) / Hop, 0);
    }

    // he lies: what is under him bears him, and the rest goes over him and weighs on him
    void LieUnder(Player he)
    {
        he.Pressed = 0; he.Bed = -1; Body under = null; Vector2 sole = default; upon.Clear(); float weigh = 0;
        foreach (var b in list)
        {
            if (b.Still || !Near(b, he)) continue;
            var t = Scan(b, Pose(b), he);
            if (t.feet > 0 && t.high <= 3) { if (he.Cy + t.high + 1 > he.Bed) { he.Bed = he.Cy + t.high + 1; under = b; sole = new Vector2(t.feetX / t.feet, he.Cy); } }
            else if (t.Any) { upon.Add((b, t.n > 0 ? Player.Tall - t.low : 0)); weigh += b.physics.mass; if (t.n > 0 && t.low < Flat) he.Pressed += b.physics.mass; }
        }
        // what he bears on his head he also gets up under: he heaves it off, or anything light would hold him down for good
        he.Heaves = upon.Count > 0 && he.Fallen > Player.Lies && weigh <= Carries;
        if (he.Heaves)
        {
            float left = 1.7f * Carries * Weighs;       // (more than that lies on those, and he cannot)
            foreach (var (b, rows) in upon)
            {
                var p = b.physics; float push = Mathf.Clamp((Weighs + Mathf.Min(Lifts, .6f * rows) - p.linearVelocity.y) * p.mass, 0, left); left -= push;
                p.linearVelocity += Vector2.up * (push / p.mass); p.angularVelocity *= .85f; p.awake = true;      // (with both hands: it does not turn, nor go up from them)
            }
        }
        if (under != null) Stand(under, sole, he, 0); else bore = null;
        he.Alights(Sinks(under, sole)); he.Ache(Blows.Press(he.Pressed) / 60);
    }

    // from a point of its edge, the way to the inside of it: across its outline there
    static Vector2 Inwards(Body b, (Vector2 p, float cos, float sin) pose, Vector2 at)
    {
        var (p, cos, sin) = pose; var s = b.shape; var sum = Vector2.zero;
        for (int v = -5; v <= 5; v++)
            for (int u = -5; u <= 5; u++)
            {
                float dx = at.x + u - p.x, dy = at.y + v - p.y;
                if (u * u + v * v <= 30 && s.Has(Mathf.FloorToInt(cos * dx + sin * dy + s.Mx), Mathf.FloorToInt(cos * dy - sin * dx + s.My))) sum += new Vector2(u, v);
            }
        return sum.sqrMagnitude < 25 ? Vector2.zero : sum.normalized;
    }

    static bool Near(Body b, Player he)
    {
        var p = b.physics.position * Unit; var v = b.physics.linearVelocity / Hop; float reach = Reach(b.shape) + 1;
        return p.x + reach + Mathf.Max(0, v.x) > he.Cx && p.x - reach + Mathf.Min(0, v.x) < he.Cx + Player.Wide && p.y + reach + Mathf.Max(0, v.y) > he.Cy && p.y - reach + Mathf.Min(0, v.y) < he.Cy + Player.Tall;
    }

    static Touch Scan(Body b, (Vector2 p, float cos, float sin) pose, Player he)
    {
        var t = new Touch { low = int.MaxValue, high = -1 }; var (p, cos, sin) = pose; var s = b.shape; int all = 0;
        for (int v = -1; v <= Player.Tall; v++)
            for (int u = -1; u <= Player.Wide; u++)
            {
                bool aside = u < 0 || u == Player.Wide, beyond = v < 0 || v == Player.Tall; if (aside && beyond) continue;
                float dx = he.Cx + u + .5f - p.x, dy = he.Cy + v + .5f - p.y;
                if (!s.Has(Mathf.FloorToInt(cos * dx + sin * dy + s.Mx), Mathf.FloorToInt(cos * dy - sin * dx + s.My))) continue;
                if (u < 0) { t.left++; continue; } if (aside) { t.right++; continue; }
                if (v < 0) { t.feet++; t.feetX += he.Cx + u + .5f; continue; }
                if (beyond) t.over++; else { t.n++; t.low = Mathf.Min(t.low, v); t.high = Mathf.Max(t.high, v); }
                all++; t.at += new Vector2(u, v); t.xx += u * u; t.yy += v * v; t.xy += u * v;
            }
        if (all == 0) return t;
        t.at /= all; t.xx = t.xx / all - t.at.x * t.at.x; t.yy = t.yy / all - t.at.y * t.at.y; t.xy = t.xy / all - t.at.x * t.at.y; t.at += new Vector2(he.Cx + .5f, he.Cy + .5f);
        return t;
    }

    bool Walled(Body b, (Vector2 p, float cos, float sin) pose) { int n = 0; foreach (var (x, y, _) in Cover(b.shape, pose)) if (solid[y * grid.W + x]) n++; return n > 3; }
}
