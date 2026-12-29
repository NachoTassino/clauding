using System.Collections.Generic;
using Core;
using Engine;

// The projectiles in the air. They are not in the grid: each goes along its way cell by cell, and strikes the first thing that stands,
// terrain, powder or object. Gas and flames they go through, and liquid, which slows them and which they push aside. What each does is told by its row of the
// table, already changed by the modules of its shot: see Sim/Weapons
public partial class Shots
{
    public class Shot { public Vector2 at, speed, from; public int age, life, bounced; public float gone, began, left; public Projectile kind; public List<Thrown> then; public HashSet<object> through; public List<byte> bag; public List<int> built; public Actor by; internal bool left_, stuck; internal int held; internal float phased; internal int sprung; }      // by: whose it is; nobody, his; held, stuck, phased: see Twist; left_: his, it has gone out of him, and can hurt him
    struct Hit { public Shot s; public Vector2 at, way; public float fast; public int x, y; public Bodies.Body on; public bool ends; }
    public readonly List<Shot> list = new List<Shot>(); public System.Func<float, float, bool> veiled;      // where any of them ends, though nothing stands there: see App.Veiled
    readonly List<(Vector2 at, int r, int age, Color hue)> rings = new List<(Vector2, int, int, Color)>();      // of those that go off
    struct Flash { public Vector2 from, to; public int age; public Color hue; public Projectile of; public bool bent; }      // `of`: what it is one of, for its look; `bent`: crooked, as lightning
    readonly List<Flash> bolts = new List<Flash>();      // of those that are there at once
    void Lit(Vector2 from, Vector2 to, Projectile p, int age = 0) => bolts.Add(new Flash { from = from, to = to, age = age, hue = Hue(p), of = p.look == Projectile.Look.Beam ? p : null, bent = p.look != Projectile.Look.Beam || p.ray == Projectile.Ray.Arc });
    public readonly List<(Vector2 at, int wide)> struck = new List<(Vector2 at, int wide)>();      // in the last step, for whoever makes it heard
    public readonly List<(Vector2 a, Vector2 b, Shot s)> paths = new List<(Vector2, Vector2, Shot)>();      // where each went in this step: for what stands behind (see Volatile)
    public int Count => list.Count;
    public void Slide(Vector2 by, int W, int H)
    {
        foreach (var s in list) { s.at -= by; s.from -= by; if (s.built != null) { var on = new List<int>(); foreach (int i in s.built) { int X = i % W - (int)by.x, Y = i / W - (int)by.y; if (X >= 0 && Y >= 0 && X < W && Y < H) on.Add(Y * W + X); } s.built = on; } } for (int k = 0; k < rings.Count; k++) rings[k] = (rings[k].at - by, rings[k].r, rings[k].age, rings[k].hue); for (int k = 0; k < bolts.Count; k++) { var b = bolts[k]; b.from -= by; b.to -= by; bolts[k] = b; } for (int k = 0; k < struck.Count; k++) struck[k] = (struck[k].at - by, struck[k].wide);
    }
    public float Reached { get { float x = 0; foreach (var s in list) x = Mathf.Max(x, s.at.x); return x; } }      // the furthest to the right: for the self-test
    public float Height => list.Count == 0 ? 0 : list[0].at.y;
    public readonly List<(Vector2 at, Mat of)> met = new List<(Vector2, Mat)>();      // what of the ground they struck in this step (see Kinds.cs)
    const float Wet = .7f, Slow = .35f;                     // how much of its way it makes under a liquid; out of it, it goes on as before
    const int Fields = 12;
    const int Most = 400;                      // shortcut: past so many in the air no trigger lets go what it carries, raise it if chains that long are wanted

    public static bool Stops(Cells grid, float x, float y)
    {
        int X = Mathf.FloorToInt(x), Y = Mathf.FloorToInt(y); var kind = grid.KindAt(X, Y);
        return (kind == Kind.Static || kind == Kind.Powder) && grid.Get(X, Y) != Mat.Actor;
    }

    static bool Pool(Cells grid, int x, int y) { int n = 0; for (int v = -1; v <= 1; v++) for (int u = -1; u <= 1; u++) if (grid.KindAt(x + u, y + v) == Kind.Liquid) n++; return n >= 7; }

    // whether it is under a liquid: also in the hollow it, or one before it, has just made there
    static bool Under(Cells grid, Shot s)
    {
        int x = Mathf.FloorToInt(s.at.x), y = Mathf.FloorToInt(s.at.y), d = s.kind.size + 3, n = 0;
        if (grid.KindAt(x, y) == Kind.Liquid) return true;
        for (int v = -d; v <= d; v += d) for (int u = -d; u <= d; u += d) if (grid.KindAt(x + u, y + v) == Kind.Liquid) n++;
        return n >= 5;
    }

    public Vector2 aim; public float fit = 1;      // where he aims, and the share of his life he has left: for the shots of his that go by it

    // its harm where it is now, at that speed
    int Harm(Shot s, float fast)
    {
        var p = s.kind; var t = p.twist; float much = p.fades ? p.harm * fast / s.began : p.harm, far = (s.at - s.from).magnitude; if (t.far == 0 && t.swift == 0 && t.needy == 0) return p.fades ? Mathf.CeilToInt(much - .001f) : p.harm;
        if (t.far > 0) much *= Mathf.Lerp(.6f, 3, far / 350); else if (t.far < 0) much *= Mathf.Lerp(3, .5f, far / 150);
        if (t.swift > 0) much *= Mathf.Clamp(fast / 9, .5f, 4); else if (t.swift < 0) much *= Mathf.Clamp(8 / Mathf.Max(.5f, fast), .5f, 4);
        if (s.by == null) much *= t.needy > 0 ? 3 - 2.2f * fit : t.needy < 0 ? .5f + 1.5f * fit : 1; return Mathf.CeilToInt(much - .001f);
    }

    // the turns its modules give it as it goes
    void Veer(Shot s)
    {
        var t = s.kind.twist; float fast = s.speed.magnitude; if (fast < .01f) return; float turn = t.waves * Mathf.Cos(s.age * .6f) + Mathf.Clamp(t.spins * fast, -.5f, .5f); if (t.strays > 0) turn += Random.Range(-t.strays, t.strays);
        if (t.leash > 0 && s.by == null) { var to = aim - s.at; if (to.magnitude > 3) turn += Mathf.Clamp(Mathf.DeltaAngle(Mathf.Atan2(s.speed.y, s.speed.x) * Mathf.Rad2Deg, Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg) * Mathf.Deg2Rad, -t.leash, t.leash); }
        if (turn != 0) { float now = Mathf.Atan2(s.speed.y, s.speed.x) + turn; s.speed = new Vector2(Mathf.Cos(now), Mathf.Sin(now)) * fast; }
    }

    // all that is loose comes to the middle, and so do those about it
    void Implode(Vector2 at, int r, Cells grid, Bodies bodies)
    {
        actors?.Pull(at, r); bodies.Pull(at, r); int cx = Mathf.FloorToInt(at.x), cy = Mathf.FloorToInt(at.y); Ring(at, r, 0xa070ff);
        var bag = new List<byte>(); for (int y = cy - r; y <= cy + r; y++) for (int x = cx - r; x <= cx + r; x++)
            if ((x - cx) * (x - cx) + (y - cy) * (y - cy) < r * r && grid.In(x, y) && (grid.KindAt(x, y) is Kind.Powder or Kind.Liquid) && !grid.held[y * grid.W + x] && grid.Reaches(cx, cy, x, y, -1)) { bag.Add((byte)grid.Get(x, y)); grid.Set(x, y, Mat.Air); }
        grid.Heap(cx, cy, bag);
    }

    // from his shoulder to the muzzle first: with a wall in between, it strikes that
    public void Launch(Cells grid, Vector2 shoulder, Vector2 way, float muzzle, Projectile kind, float faster, List<Thrown> then = null, Actor by = null)
    {
        float far = 0; while (far < muzzle && (!Stops(grid, shoulder.x + way.x * (far + 1), shoulder.y + way.y * (far + 1)) || grid.Behind(Mathf.FloorToInt(shoulder.x + way.x * (far + 1)), Mathf.FloorToInt(shoulder.y + way.y * (far + 1))))) far++;
        for (int k = 0; k < kind.twist.leads; k++) { var to = shoulder + way * (far + 1); if (Stops(grid, to.x, to.y) || veiled != null && veiled(to.x, to.y)) break; far++; }
        float fast = Random.Range(kind.slowest, kind.fastest) * faster; var at = shoulder + way * far;
        // so many fields at once and no more, as each works and is drawn all the time: the oldest ends, as it would by itself
        if (kind.field > 0) { var there = list.FindAll(s => s.kind.field > 0 && s.age < s.life - 1); if (there.Count >= Fields) there[0].life = there[0].age + 1; }
        // (one with no speed of its own still faces somewhere)
        list.Add(new Shot { at = at, from = at, speed = way * Mathf.Max(fast, .001f), began = Mathf.Max(fast, .001f), life = Mathf.Max(1, kind.life + Random.Range(-kind.more, kind.more + 1)), kind = kind, then = then, by = by, held = kind.twist.holds });
    }

    // the same, turned as the shot says
    public void Launch(Cells grid, Vector2 from, float angle, float muzzle, Thrown t, Actor by = null) { float a = angle + t.turn * Mathf.Deg2Rad; Launch(grid, from, new Vector2(Mathf.Cos(a), Mathf.Sin(a)), muzzle, t.what, t.speed, t.then, by); }

    public Actors actors;                      // who may be struck; for the self-test of the shots alone, nobody
    public void Arc(Vector2 from, Vector2 to, uint hue) => bolts.Add(new Flash { from = from, to = to, age = 3, hue = new Color((hue >> 16) / 255f, (hue >> 8 & 255) / 255f, (hue & 255) / 255f), bent = true });
    public void Ring(Vector2 at, int r, uint hue) => rings.Add((at, r, 0, new Color((hue >> 16) / 255f, (hue >> 8 & 255) / 255f, (hue & 255) / 255f)));

    public void Step(Cells grid, Bodies bodies, Exhaust exhaust)
    {
        // all of them move before any of them breaks something, so that those that come together strike the same thing
        var hits = new List<Hit>(); var carried = new List<(Vector2 at, Vector2 way, List<Thrown> what, Actor by)>();
        void Last(Shot s) { if (s.kind.last && s.then != null) { carried.Add((s.at, s.speed.normalized, s.then, s.by)); s.then = null; } }      // it ends by itself
        paths.Clear(); met.Clear(); for (int i = list.Count - 1; i >= 0; i--)
        {
            var s = list[i]; var p = s.kind; var was = s.at;
            if (s.held > 0) { if (--s.held % 5 == 0) Burst(exhaust, s.at, 1, Hue(p)); continue; }
            if (!s.stuck) { s.speed *= 1 - p.drag; s.speed.y -= p.falls; if (p.drag < 0 && s.speed.magnitude > 40) s.speed = s.speed.normalized * 40; }
            if (p.timer > 0 && s.age == p.timer && s.then != null) { carried.Add((s.at, s.speed.normalized, s.then, s.by)); s.then = null; Burst(exhaust, s.at, 3, Hue(p)); }
            if (p.Stays) { if (!Stay(s, grid, bodies, exhaust)) { list.RemoveAt(i); Last(s); } continue; }
            if (!s.stuck) { if (p.homes != 0 || p.turns > 0) Seek(s, bodies, actors); if (p.twist != default) Veer(s); } if (p.back > 0) { var home = s.from - s.at; s.speed += home.normalized * p.back; if (s.age > 20 && home.magnitude < 14) s.life = s.age; }
            if (p.feels > 0 && s.age > 40 && (s.stuck || s.speed.magnitude < .6f) && Nearest(bodies, s.at, p.feels, null, actors, s.by) != null) s.life = s.age;
            if (p.hums > 0 && s.age % 9 == 4) Arcs(s, p, p.hums, grid, bodies);
            if (p.eats > 0) { bodies.Swallow(s.at, p.eats); actors?.Swallow(s.at, p.eats, s); grid.Devour(Mathf.FloorToInt(s.at.x), Mathf.FloorToInt(s.at.y), p.eats); s.at += s.speed * (Under(grid, s) ? Wet : 1); if (++s.age >= s.life || veiled != null && veiled(s.at.x, s.at.y)) { list.RemoveAt(i); rings.Add((s.at, p.eats, 0, Hue(p))); Last(s); } continue; }
            if (p.cuts > 0) { Beam(s, grid, bodies, hits); paths.Add((was, s.at, s)); list.RemoveAt(i); if (!hits.Exists(h => h.s == s && h.ends)) Last(s); continue; }
            Hit Now(int x, int y, Bodies.Body on, bool last) => new Hit { s = s, at = s.at, way = s.speed.normalized, fast = s.speed.magnitude * (Under(grid, s) ? Wet : 1), x = x, y = y, on = on, ends = last };

            // on what it struck: until its time comes, or someone goes by
            if (s.stuck)
            {
                bool met = false; actors?.Struck(s, s.at, s.speed.normalized, Harm(s, s.speed.magnitude), out met); if (!met && ++s.age < s.life) continue;
                var past = s.at + s.speed.normalized * 1.5f; list.RemoveAt(i); hits.Add(Now(Mathf.FloorToInt(past.x), Mathf.FloorToInt(past.y), bodies.Holding(Mathf.FloorToInt(past.x), Mathf.FloorToInt(past.y)), true)); continue;
            }

            int hops = Mathf.Max(1, Mathf.CeilToInt(s.speed.magnitude)); bool ends = false; float hop = s.speed.magnitude / hops;
            for (int k = 0; k < hops && !ends; k++)
            {
                bool under = Under(grid, s); float part = under ? grid.Get(Mathf.FloorToInt(s.at.x), Mathf.FloorToInt(s.at.y)) == Mat.SlowAmber ? Slow : Wet : 1; var to = s.at + s.speed / hops * part; int x = Mathf.FloorToInt(to.x), y = Mathf.FloorToInt(to.y);
                // a drop is one with the first pool it gets to; past loose ones, as those before it, it goes on
                if (p.look == Projectile.Look.Drop && s.gone > 2 && Pool(grid, x, y)) { ends = true; hits.Add(Now(x, y, null, true)); break; }
                // (what he stands before is behind the muzzle too)
                if (veiled != null && veiled(to.x, to.y)) { ends = true; Ring(to, 6, 0xc890ff); break; }
                bool wall = Stops(grid, to.x, to.y) && !(grid.Behind(x, y) && (to - s.from).sqrMagnitude < 144), wet = p.twist.skims && !wall && grid.KindAt(x, y) == Kind.Liquid && grid.KindAt(Mathf.FloorToInt(s.at.x), Mathf.FloorToInt(s.at.y)) != Kind.Liquid;
                // silk takes its strength from it, a little in each cell, until it stays there; off cartilage it springs
                if (wall && p.look != Projectile.Look.Drop && !grid.Holds(x, y))
                {
                    var of = grid.Get(x, y); if (of == Mat.Silk) { wall = false; s.speed *= .82f; if (s.speed.magnitude < s.began * .22f || s.speed.magnitude < .3f) { ends = true; if (p.blast > 0 || p.amount > 0 || p.act != Act.None) hits.Add(Now(x, y, null, true)); break; } }
                    else if (of == Mat.Cartilage && !p.waits && !p.twist.sticks && s.sprung < 4) { s.sprung++; s.speed = Off(grid, s.at, s.speed) * .92f; s.gone = 0; met.Add((s.at, of)); Burst(exhaust, s.at, 1, Hue(p)); continue; }
                }
                if (wall && s.phased < p.twist.phases && grid.Get(x, y) != Mat.Sill && bodies.Holding(x, y) is not { Lives: true }) { s.phased += hop * part; wall = false; }
                if (wall || wet)
                {
                    var on = bodies.Holding(x, y);
                    if (p.twist.sticks && !(on != null && on.Lives)) { s.stuck = true; s.gone = 0; if (!p.waits) s.life = s.age + 60; break; }
                    if (on != null && on.Lives && p.pierces)
                    {
                        // through it, and it hurts it once
                        object who = (object)on.barrel ?? on;
                        if ((s.through ??= new HashSet<object>()).Add(who)) hits.Add(Now(x, y, on, false));
                    }
                    else
                    {
                        // off what does not live it bounces, if it still can
                        // (what waits for its time bounces until then, and once it lies there it no longer strikes what is under it)
                        ends = !p.waits && s.bounced >= p.bounces || on != null && on.Still; if (ends || !p.waits || s.speed.magnitude > .5f) hits.Add(Now(x, y, on, ends));
                        if (ends) break;
                        s.bounced++; s.speed = Off(grid, s.at, s.speed, wet) * p.keeps; s.gone = 0; continue;
                    }
                }
                s.at = to; s.gone += hop * part; s.left += hop * part; if (p.band > 0 && s.gone > 12 && (int)s.gone % 2 == 0) { var past = s.at - s.speed.normalized * (p.band + 4) - new Vector2(0, p.act == Act.Fills ? 3 : 0); grid.Alter(Mathf.FloorToInt(past.x), Mathf.FloorToInt(past.y), p.band, p.act, p.tough, p.fills, p.much); }
                if (actors != null && actors.Struck(s, to, s.speed.normalized, Harm(s, s.speed.magnitude), out bool stops) && stops) { ends = true; hits.Add(Now(x, y, null, true)); break; }
                if (p.look != Projectile.Look.Drop && s.speed.magnitude > .5f) grid.Plough(x, y, p.size, s.speed.x, s.speed.y);
                if (p.trails != Mat.Air && !under && s.left >= 3 && grid.Get(x, y) == Mat.Air && s.gone > 6) { s.left = 0; grid.Set(x, y, p.trails); }
            }
            if (p.look != Projectile.Look.Drop && s.age > 0) paths.Add((was, s.at, s)); if (s.stuck) continue; bool still = s.speed.magnitude < .08f && s.life > 2 && !p.waits && p.back == 0;
            if (!ends && ++s.age < s.life && !still) continue;
            list.RemoveAt(i);
            if (p.look == Projectile.Look.Bolt) Lit(s.from, s.at, p);
            // out in the air: those that go off do so just the same
            if (!ends && (p.hole > 0 || p.blast > 0 || p.amount > 0 || p.act != Act.None || p.bits != null)) hits.Add(Now(Mathf.FloorToInt(s.at.x), Mathf.FloorToInt(s.at.y), null, true)); else if (!ends) Last(s);
        }
        foreach (var h in hits)
        {
            var p = h.s.kind; bool bites = h.ends || p.gnaws;
            bool drop = p.look == Projectile.Look.Drop; if (!drop && grid.In(h.x, h.y) && h.on == null) met.Add((h.at, grid.Get(h.x, h.y)));
            if (!drop && !p.sprays) struck.Add((h.at, bites ? p.hole : 0));
            if (p.blast == 0) Burst(exhaust, h.at, drop ? 0 : p.sprays ? 1 : bites ? 4 : 2, Hue(p));
            if (!drop && (!p.sprays || Random.value < .3f) && grid.In(h.x, h.y) && Stops(grid, h.x, h.y)) Burst(exhaust, h.at, 2, App.Colour((byte)grid.Get(h.x, h.y), 128));         // and of what it strikes
            if (bites && p.hole > 3) { rings.Add((h.at, p.hole, 0, Hue(p))); Burst(exhaust, h.at, 10, Hue(p)); }
            if (bites) actors?.Splash(h.at, p, h.s); bodies.Shot(h.at, h.x, h.y, h.way, p, Harm(h.s, h.fast), h.on, bites);
            if (!h.ends) continue;
            int cx = Mathf.FloorToInt(h.at.x), cy = Mathf.FloorToInt(h.at.y);
            if (p.blast > 0) grid.Detonate(cx, cy, p.blast, Mat.Air, 0, Mat.Fire);
            if (p.frees != Mat.Air) grid.Release(cx, cy, Mathf.Max(3, p.hole), p.frees, p.digs);
            if (p.heaps) { var heap = new List<byte>(); for (int k = 0; k < p.amount; k++) heap.Add((byte)p.spills); grid.Heap(cx, cy, heap); }
            else if (p.amount > 0) grid.Spill(cx, cy, p.spills, p.amount);
            if (p.act == Act.Quakes) bodies.Quake(cx, cy, p.reach, p.tough); else if (p.act != Act.None) grid.Alter(cx, cy, p.reach, p.act, p.tough, p.fills, p.much);
            if (p.twist.implodes > 0) Implode(h.at - h.way * 2, p.twist.implodes, grid, bodies); if (p.twist.lures) actors?.Noise(h.at, 3, null);
            if (p.bits != null) { var some = new List<Thrown>(); for (int k = 0; k < p.parts; k++) some.Add(new Thrown { what = p.bits, turn = (k + .5f) / p.parts * 2 * p.open - p.open, speed = Random.Range(.8f, 1.1f) }); carried.Add((h.at - h.way * 2, -h.way, some, h.s.by)); }
            if (h.s.then != null) { carried.Add((h.at, h.way, h.s.then, h.s.by)); h.s.then = null; }
        }
        foreach (var (at, way, what, by) in carried) foreach (var t in what) if (list.Count < Most) Launch(grid, at, Mathf.Atan2(way.y, way.x), 0, t, by);
        for (int i = rings.Count - 1; i >= 0; i--) { var g = rings[i]; g.age++; if (g.age > 9) rings.RemoveAt(i); else rings[i] = g; }
        for (int i = bolts.Count - 1; i >= 0; i--) { var g = bolts[i]; g.age++; if (g.age > 8) bolts.RemoveAt(i); else bolts[i] = g; }
    }

    // One step of what does not go anywhere, or goes through everything; false when its time is over
    bool Stay(Shot s, Cells grid, Bodies bodies, Exhaust exhaust)
    {
        var p = s.kind; int cx = Mathf.FloorToInt(s.at.x), cy = Mathf.FloorToInt(s.at.y); bool first = s.age == 0, over = ++s.age >= s.life;
        if (p.ghost) s.at = new Vector2(Mathf.Clamp(s.at.x + s.speed.x, 5, grid.W - 6), Mathf.Clamp(s.at.y + s.speed.y, 13, grid.H - 6));
        if (p.leaps > 0 && first && Goal(s, bodies, p.leaps, actors) is Vector2 goal) { rings.Add((s.at, 6, 0, Hue(p))); s.at = goal; }
        if ((p.ghost || p.leaps > 0) && over) rings.Add((s.at, 6, 0, Hue(p)));
        if (p.wall.wide > 0)
        {
            // out of his way first: aimed down, a platform comes under his feet
            bool Him() { for (int y = 0; y < p.wall.tall; y++) for (int x = 0; x < p.wall.wide; x++) if (grid.Get(cx + x - p.wall.wide / 2, cy + y - p.wall.tall / 2) == Mat.Actor) return true; return false; }
            if (first) { var way = s.speed.normalized; for (int k = 0; k < 40 && Him(); k++) { s.at += way; cx = Mathf.FloorToInt(s.at.x); cy = Mathf.FloorToInt(s.at.y); } }
            // it comes out from its middle, grain by grain, and goes the same way. Only what is still there of it goes
            const int Comes = 34; int hw = p.wall.wide / 2, hh = p.wall.tall / 2; float When(int x, int y) => (.45f * Mathf.Max(Mathf.Abs(x - hw) / (float)hw, Mathf.Abs(y - hh) / (float)hh) + .55f * Skin.Hash(x, y, 71)) * Comes;
            for (int y = 0; y < p.wall.tall && s.age <= Comes + 1; y++) for (int x = 0; x < p.wall.wide; x++) { float at = When(x, y); if (at < s.age - 1 || at >= s.age) continue; int X = cx + x - hw, Y = cy + y - hh; if (grid.In(X, Y) && grid.KindAt(X, Y) is Kind.Empty or Kind.Gas or Kind.Energy or Kind.Liquid) { grid.Set(X, Y, Mat.Barrier); (s.built ??= new List<int>()).Add(Y * grid.W + X); } }
            int ends = s.life - s.age; if (ends < Comes && s.built != null) for (int k = s.built.Count - 1; k >= 0; k--) { int i = s.built[k], X = i % grid.W, Y = i / grid.W; if (!over && When(X - cx + hw, Y - cy + hh) < ends) continue; s.built.RemoveAt(k); if (grid.mat[i] != (byte)Mat.Barrier) continue; grid.Set(X, Y, Mat.Air); if (Random.value < .08f) Burst(exhaust, new Vector2(X, Y), 1, Hue(p)); }
        }
        if (p.rains != Mat.Air && first) for (int k = 0; k < 40 && !Stops(grid, s.at.x, s.at.y + 8); k++) s.at.y++;      // up to where it hangs, under what there is
        if (p.sucks != Kind.Empty)
        {
            s.bag ??= new List<byte>(); grid.Suck(cx, cy, p.field, p.sucks, Mathf.Min(p.sucks == Kind.Liquid ? 200 : 100, 10000 - s.bag.Count), s.bag);
            if (over) grid.Heap(cx, cy, s.bag);
        }
        if (s.age % Mathf.Max(1, p.every) != 0) return !over;
        if (p.rains != Mat.Air) for (int k = Random.Range(1, 5); k > 0; k--) { int x = cx + Random.Range(-p.field, p.field + 1), y = cy - 3; if (grid.Get(x, y) == Mat.Air) grid.Set(x, y, p.rains); }
        if (p.frees == Mat.Frost)
            for (int k = 0; k < 1200; k++) { var at = s.at + Random.insideUnitCircle * p.field; int x = Mathf.FloorToInt(at.x), y = Mathf.FloorToInt(at.y); if (!grid.Chill(x, y) && k < 2 && grid.Get(x, y) == Mat.Air) grid.Set(x, y, Mat.Frost); }
        if (p.frees == Mat.Spark)
        {
            Arcs(s, p, p.field, grid, bodies);
        }
        if (p.act != Act.None) { var at = s.at + Random.insideUnitCircle * p.field; grid.Alter(Mathf.FloorToInt(at.x), Mathf.FloorToInt(at.y), p.reach, p.act, p.tough, p.fills, p.much); }
        return !over;
    }
    // a spark from it, any way, as far as it reaches or until something stands
    void Arcs(Shot s, Projectile p, int reach, Cells grid, Bodies bodies)
    {
        var way = (Vector2)(Quaternion.Euler(0, 0, Random.Range(0, 360f)) * Vector2.right); var to = s.at; for (int d = 0; d < reach && !Stops(grid, to.x, to.y); d++) to += way;
        int x = Mathf.FloorToInt(to.x), y = Mathf.FloorToInt(to.y); Lit(s.at, to, p); grid.Electrify(x, y); grid.Ignite(x, y); if (p.hums == 0) bodies.Shot(to, x, y, Vector2.up, p, 0, null, true); s.through = null; actors?.Splash(to, p, s, true);
    }

    // A laser is all there in one step, as far as it would have flown. It cuts whatever is before it, and goes through what lives, which it
    // hurts once and leaves whole. Only what is too tough stops it; with bounces left, it goes on from there another way
    void Beam(Shot s, Cells grid, Bodies bodies, List<Hit> hits)
    {
        var p = s.kind; var way = s.speed.normalized; float left = Mathf.Min(1500, s.speed.magnitude * s.life);
        int mirrors = 0;
        for (int turn = 0; turn <= p.bounces + mirrors && left > 1; turn++)
        {
            var from = s.at; bool stopped = false; int x = 0, y = 0;
            for (float d = .5f; d <= left && !stopped; d += .5f)
            {
                var to = from + way * d; x = Mathf.FloorToInt(to.x); y = Mathf.FloorToInt(to.y);
                if (veiled != null && veiled(to.x, to.y)) { Lit(from, to, p, p.sprays ? 6 : 0); Ring(to, 6, 0xc890ff); return; }
                if (p.twist.skims && grid.KindAt(x, y) == Kind.Liquid && grid.KindAt(Mathf.FloorToInt(s.at.x), Mathf.FloorToInt(s.at.y)) != Kind.Liquid) { stopped = true; break; }
                if (Stops(grid, to.x, to.y))
                {
                    var on = bodies.Holding(x, y);
                    if (on != null && on.Still) { if ((s.through ??= new HashSet<object>()).Add(on)) hits.Add(new Hit { s = s, at = s.at, way = way, fast = s.began, x = x, y = y, on = on }); }
                    else if (Core.Material.All[(int)grid.Get(x, y)].mirror && mirrors < 12) { stopped = true; mirrors++; break; }      // as off a mirror, which is left whole
                    else if (Core.Material.All[(int)grid.Get(x, y)].tough > p.digs) { if (s.phased >= p.twist.phases || grid.Get(x, y) == Mat.Sill) { stopped = true; break; } s.phased += .5f; }
                }
                s.at = to; if (d % 2 < .4f && actors != null && actors.Struck(s, to, way, Harm(s, s.began), out bool halt) && halt) { left = 0; break; }
            }
            left -= (s.at - from).magnitude;
            grid.Slice(from.x, from.y, s.at.x, s.at.y, p.cuts, p.digs); bodies.Slice(from, s.at, p.cuts, p.digs);
            // (one that goes on is there again in the next step: each is seen for no more than three)
            Lit(from, s.at, p, p.sprays ? 6 : 0); if (p.band > 0) for (float d = 4; d < (s.at - from).magnitude; d += p.band) grid.Alter(Mathf.FloorToInt(from.x + way.x * d), Mathf.FloorToInt(from.y + way.y * d), p.band, p.act, p.tough, p.fills, p.much);
            if (p.trails != Mat.Air) for (float d = 6; d < (s.at - from).magnitude; d += 3) { int tx = Mathf.FloorToInt(from.x + way.x * d), ty = Mathf.FloorToInt(from.y + way.y * d); if (grid.Get(tx, ty) == Mat.Air) grid.Set(tx, ty, p.trails); }
            bool last = !stopped || turn == p.bounces + mirrors;
            if (stopped || p.hole > 0) hits.Add(new Hit { s = s, at = s.at, way = way, fast = s.began, x = x, y = y, ends = last });
            if (last) break;
            way = Off(grid, s.at, way).normalized;
        }
    }

    // towards the nearest of what lives and is there to be shot at. As in Noita: each step it loses some of its speed and gains so much that
    // way; or it only turns, no more than so far
    static void Seek(Shot s, Bodies bodies, Actors actors)
    {
        var p = s.kind; var goal = Goal(s, bodies, p.sees, actors);
        if (goal == null) return;
        var way = (goal.Value - s.at).normalized;
        if (p.homes != 0) { s.speed = s.speed * p.steady + way * p.homes / 60; return; }
        float now = Mathf.Atan2(s.speed.y, s.speed.x), turn = Mathf.Clamp(Mathf.DeltaAngle(now * Mathf.Rad2Deg, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg) * Mathf.Deg2Rad, -p.turns, p.turns);
        s.speed = new Vector2(Mathf.Cos(now + turn), Mathf.Sin(now + turn)) * s.speed.magnitude;
    }
    static Vector2? Goal(Shot s, Bodies bodies, float least, Actors actors) => Nearest(bodies, s.at, least, s.through, actors, s.by);
    public static Vector2? Nearest(Bodies bodies, Vector2 from, float least, HashSet<object> but = null, Actors actors = null, Actor by = null)
    {
        var goal = actors?.Nearest(from, least, but, by); if (by != null) return goal; if (goal != null) least = (goal.Value - from).magnitude;
        foreach (var b in bodies.list)
        {
            if (!b.Still || b.Lit || b.cells.Count == 0 || but != null && but.Contains(b)) continue;
            var middle = new Vector2((b.x0 + b.x1 + 1) * .5f, (b.y0 + b.y1 + 1) * .5f); float far = (middle - from).magnitude;
            if (far < least) (least, goal) = (far, middle);
        }
        return goal;
    }

    // the way it goes on after striking what is before it: which way that faces is told by the cells round it that stand
    static Vector2 Off(Cells grid, Vector2 at, Vector2 speed, bool wet = false)
    {
        int x = Mathf.FloorToInt(at.x), y = Mathf.FloorToInt(at.y); var faces = Vector2.zero;
        for (int v = -3; v <= 3; v++) for (int u = -3; u <= 3; u++) if (u * u + v * v <= 10 && (Stops(grid, x + u, y + v) || wet && grid.KindAt(x + u, y + v) == Kind.Liquid)) faces -= new Vector2(u, v);
        faces = faces.normalized; float into = Vector2.Dot(speed, faces);
        return faces == Vector2.zero || into >= 0 ? -speed : speed - 2 * into * faces;
    }

    static Color Hue(Projectile p) => new Color((p.colour >> 16) / 255f, (p.colour >> 8 & 255) / 255f, (p.colour & 255) / 255f);
    static void Burst(Exhaust exhaust, Vector2 at, int sparks, Color hue) { for (int k = 0; k < sparks; k++) exhaust.Spark(at, hue, hue * .4f); }

    // ---- how they look
    static readonly Color White = new Color(1, .97f, .9f);
    // with the dark, only what he sees of them, and of where they went off what he knows
    public void Draw(Canvas pixels, Cells grid, Glow glow, Sight sight = null)
    {
        bool struck = false, shines = true; float bright = 1; float Seen(int x, int y) => sight == null ? 1 : struck ? sight.Known(x, y) : sight.Seen(x, y, shines);
        // laid over what is there; what stands is before it
        void Dot(int x, int y, Color c, float much, bool over = false) { if (!grid.In(x, y) || !over && Stops(grid, x, y)) return; int i = y * grid.W + x; pixels[i] = Color32.Lerp(pixels[i], c, much * Seen(x, y)); }
        void Lamp(Vector2 at, Color hue, float much) { int x = Mathf.FloorToInt(at.x), y = Mathf.FloorToInt(at.y); if (grid.In(x, y)) glow.Lamp(x, y, new Vector3(hue.r, hue.g, hue.b) * (much * bright)); }      // (its light is seen even where it is not)
        foreach (var s in list)
        {
            var p = s.kind; var hue = Hue(p); int size = p.size, cx = Mathf.FloorToInt(s.at.x), cy = Mathf.FloorToInt(s.at.y); var look = p.look; bright = 1; if (p.twist.shine > 0) Lamp(s.at, White, 7); else if (p.twist.shine < 0) bright = 0;
            shines = look is not (Projectile.Look.Solid or Projectile.Look.Saw or Projectile.Look.Drop or Projectile.Look.Cloud or Projectile.Look.Canister or Projectile.Look.Bore) && !(look == Projectile.Look.Blob && !Glows(p));
            if (p.wall.wide > 0 && s.built != null)
            {
                // currents that go through it, and white where two of them meet
                for (int n = 0; n < s.built.Count; n++) { int X = s.built[n] % grid.W, Y = s.built[n] / grid.W; if (grid.Get(X, Y) != Mat.Barrier) continue; float a = Mathf.Sin(X * .55f + Y * .21f + s.age * .16f), b = Mathf.Sin(Y * .47f - X * .3f - s.age * .11f), t = .5f + .25f * (a + b) + .28f * (Skin.Hash(X, Y, s.age / 4) - .5f); Dot(X, Y, t > .86f ? Color.white : t > .5f ? Color.Lerp(hue, White, (t - .5f) * 1.7f) : Color.Lerp(hue * .7f, hue, t * 2), 1, true); if (n % 9 == 0) Lamp(new Vector2(X, Y), hue, .8f); } continue;
            }
            if (look == Projectile.Look.Bolt || look == Projectile.Look.Beam || look == Projectile.Look.None) continue;                  // seen once they are there
            if (look == Projectile.Look.Field)
            {
                // a ring of strokes that go round, thinner as it ends; what sucks shows it in rings that close in
                float left = Mathf.Min(1, (s.life - s.age) / 40f) * Mathf.Min(1, (s.age + 4) / 12f);
                for (int v = -p.field - 1; v <= p.field + 1; v++)
                    for (int u = -p.field - 1; u <= p.field + 1; u++)
                    {
                        float far = Mathf.Sqrt(u * u + v * v); if (far > p.field + .5f) continue;
                        bool stroke = far > p.field - 1.2f && Mathf.Repeat(Mathf.Atan2(v, u) / (2 * Mathf.PI) * 14 + s.age * .02f, 1) < .6f;
                        bool wave = p.sucks != Kind.Empty && Mathf.Repeat(far + s.age * .7f, 21) < 1.2f;
                        Dot(cx + u, cy + v, hue, (stroke ? .85f : wave ? .4f * (1 - far / p.field) + .06f : .05f) * left, stroke);
                    }
                for (int k = 0; k < 6; k++) Lamp(s.at + new Vector2(Mathf.Cos(k * 1.047f), Mathf.Sin(k * 1.047f)) * p.field * .7f, hue, .5f * left);
                Lamp(s.at, hue, .9f * left); continue;
            }
            if (look == Projectile.Look.Cloud)
            {
                float left = Mathf.Min(1, (s.life - s.age) / 40f) * Mathf.Min(1, (s.age + 2) / 25f);
                for (int v = -4; v <= 11; v++)
                    for (int u = -p.field - 5; u <= p.field + 5; u++)
                    {
                        // seven puffs side by side, the middle ones larger, that breathe
                        float full = -1; for (int k = -3; k <= 3; k++) { float r = 11 - Mathf.Abs(k) * 1.7f + Mathf.Sin(s.age * .03f + k * 2) * .8f, dx = u - k * p.field / 3.2f, dy = (v - 1) * 1.15f; full = Mathf.Max(full, 1 - (dx * dx + dy * dy) / (r * r)); }
                        if (full > 0 && v > -3) Dot(cx + u, cy + v, Color.Lerp(hue * .55f, Color.Lerp(hue, Color.white, .45f), (v + 3) / 14f), Mathf.Min(.93f, full * 4) * left);
                    }
                continue;
            }
            if (look >= Projectile.Look.Lance) { Shape(s, p, hue, (u, v, c, much) => Dot(cx + u, cy + v, c, much, look == Projectile.Look.Bore)); Wink(s, p, size, Dot, Lamp); if (shines) Lamp(s.at, hue, size > 4 ? 2.4f : 1.4f); continue; }
            for (int v = -size - 2; v <= size + 2 && look != Projectile.Look.Streak; v++)
                for (int u = -size - 2; u <= size + 2; u++)
                {
                    float far = Mathf.Sqrt(u * u + v * v);
                    if (look == Projectile.Look.Drop) { if (far <= 1.5f) Dot(cx + u, cy + v, App.Colour((byte)p.spills, (byte)(u * 31 + v * 57 + s.age * 13)), 1); }
                    else if (look == Projectile.Look.Ball)
                    {
                        // a large one is a shell with a heart that beats, and currents between them
                        if (size > 5) { float beat = size * (.36f + .05f * Mathf.Sin(s.age * .4f)), swirl = Mathf.Sin(Mathf.Atan2(v, u) * 3 + far * .7f - s.age * .25f); if (far <= size + 2) Dot(cx + u, cy + v, far < beat ? Color.Lerp(Color.white, hue, far / beat * .5f) : far > size - 1.4f ? Color.Lerp(hue, Color.white, .55f) : Color.Lerp(hue * .55f, hue, .5f + .5f * swirl), far < beat ? 1 : far > size + .4f ? .3f : far > size - 1.4f ? .95f : .5f + .25f * swirl); }
                        else if (far <= size + 2) Dot(cx + u, cy + v, Color.Lerp(Color.white, hue, far / size), far <= size ? 1 : .35f);
                    }
                    else if (look == Projectile.Look.Solid) { if (far <= size + .3f) Dot(cx + u, cy + v, hue * (1.1f + .12f * (v - u)), 1); }
                    else if (look == Projectile.Look.Saw)
                    {
                        // teeth that go round
                        float edge = size + (Mathf.Repeat(Mathf.Atan2(v, u) * 6 / (2 * Mathf.PI) + s.age * .23f, 1) < .5f ? .4f : -.9f);
                        if (far <= edge) Dot(cx + u, cy + v, far < 1.2f ? new Color(.2f, .2f, .25f) : far > size - 1.2f ? Color.white : hue * .8f, 1);
                    }
                    else if (far <= size + 1)
                    {
                        // nothing in the middle, and round it what it is swallowing
                        float turn = Mathf.Repeat(Mathf.Atan2(v, u) / (2 * Mathf.PI) * 3 + s.age * .08f + far * .12f, 1);
                        Dot(cx + u, cy + v, far > size - 2.5f ? Color.Lerp(hue, Color.white, turn * .6f) : new Color(.02f, 0, .04f), far > size - 2.5f ? .35f + .6f * turn : .96f, true);
                    }
                }
            bool dark = look == Projectile.Look.Solid || look == Projectile.Look.Saw || look == Projectile.Look.Hole || look == Projectile.Look.Drop;
            if (!dark)
            {
                var back = -s.speed.normalized; float tail = Mathf.Min(s.gone, 5 + s.speed.magnitude * 1.3f); bool round = look == Projectile.Look.Ball;
                for (int side = -1; side <= 1; side++)
                    for (float d = round ? size : 0; d <= tail; d++)
                    {
                        if (side != 0 && (round || d > 5)) break;                                             // the head is three wide
                        var q = s.at + back * d + new Vector2(-back.y, back.x) * side;
                        Dot(Mathf.FloorToInt(q.x), Mathf.FloorToInt(q.y), side == 0 ? Color.Lerp(White, hue, d / 7) : hue, side == 0 ? 1 - .85f * d / tail : .7f - d * .1f);
                    }
            }
            // a charge winks, the faster the nearer its time is
            if (Wink(s, p, size, Dot, Lamp)) { }
            else if (!dark || look == Projectile.Look.Hole) Lamp(s.at, hue, look == Projectile.Look.Hole ? 1.4f : size > 1 ? 1.8f : .9f);
        }
        shines = true; bright = 1;
        foreach (var b in bolts) Rayed(b, Dot, Lamp);
        struck = true;
        foreach (var (at, r, age, hue) in rings)
        {
            // a disc that opens to where it reaches, and thins out
            float edge = r * Mathf.Sqrt((age + 1) / 10f), old = age / 10f; int cx = Mathf.FloorToInt(at.x), cy = Mathf.FloorToInt(at.y);
            for (int v = -r; v <= r; v++)
                for (int u = -r; u <= r; u++)
                {
                    float far = Mathf.Sqrt(u * u + v * v);
                    if (far <= edge) Dot(cx + u, cy + v, Color.Lerp(hue, Color.white, far > edge - 2 ? .6f : 0), (far > edge - 2 ? .9f : .45f) * (1 - old));
                }
            Lamp(at, hue, 5 * (1 - old));
        }
    }
}

public partial class Bodies
{
    // A projectile strikes at the cell (x, y), of the object `on` or of the terrain, or goes off there in the air. It pushes the object, and
    // takes life from what has it. If it `bites`, and does not go on or bounce, what is brittle cracks and what is soft enough loses a
    // piece; one that goes off does it to all within its reach
    public void Shot(Vector2 at, int x, int y, Vector2 way, Projectile p, int harm, Body on, bool bites)
    {
        int cx = Mathf.FloorToInt(at.x), cy = Mathf.FloorToInt(at.y);
        void Wound(Body b, int much, float px, float py, float fx, float fy) { if (much <= 0) return; if (b.barrel != null) Hurt(b, b.barrel, much, Local(b, px, py), Facing(b, fx, fy)); else if (b.Lives) Tell(b, much); }
        if (p.splash > 0 && bites)
            foreach (var b in list)
            {
                if (b == on) continue;
                var (x0, y0, x1, y1) = Around(b); int nx = Mathf.Clamp(cx, x0, x1), ny = Mathf.Clamp(cy, y0, y1); float far = new Vector2(nx - cx, ny - cy).magnitude;
                if (far < Mathf.Max(3, p.hole) && b.cells.Count > 0) { (nx, ny) = Nearest(b, cx, cy); far = new Vector2(nx - cx, ny - cy).magnitude; }
                if (far >= Mathf.Max(3, p.hole) || !grid.Reaches(cx, cy, nx, ny, p.digs)) continue;
                if (!b.Still) { b.physics.linearVelocity += (Pose(b).p - at).normalized * Mathf.Clamp(p.shoves * (1 - far / Mathf.Max(3, p.hole)) / b.physics.mass, -5, 5); b.physics.awake = true; }
                Wound(b, p.splash, nx + .5f, ny + .5f, cx - nx, cy - ny);
            }
        bool cracked = false;
        if (on != null && list.Contains(on))
        {
            if (!on.Still) { on.physics.linearVelocity += way * Mathf.Clamp(p.shoves / on.physics.mass, -5, 5); on.physics.awake = true; }
            if (on.Lives) Wound(on, harm + (bites ? p.splash : 0), x + .5f, y + .5f, -way.x, -way.y);
            else cracked = bites && p.blow > 0 && Snap(on, at, p.blow);
        }
        else if (on == null && bites && p.blow > 0) cracked = Pane(x, y) && SnapRoom(way * 6, at, p.blow);
        if (!bites || p.hole == 0 || p.hole <= 3 && (cracked || on != null && on.Lives)) return;
        // (a wide one from the last free cell, as from inside the wall it would reach nothing)
        if (p.hole > 3) (x, y) = (cx, cy);
        grid.Chip(x, y, p, way.x, way.y);
        Cut(new Vector2(x + .5f, y + .5f), p.hole, p.digs, true);
    }

    // a laser goes through the objects: each loses what the strip covers, and what is no longer joined goes its own way. A barrel too, which is
    // hurt by it and spills; but not what lives
    public void Slice(Vector2 a, Vector2 b, float wide, int digs)
    {
        for (int i = list.Count - 1; i >= 0; i--)
        {
            var it = list[i]; var shape = it.shape; var pose = Pose(it);
            if (it.Still || Cells.Proof((byte)it.mat, digs)) continue;
            var along = b - a; float t = Mathf.Clamp01(Vector2.Dot(pose.p - a, along) / Mathf.Max(.01f, along.sqrMagnitude));
            if ((pose.p - a - along * t).magnitude > Reach(shape) + wide) continue;
            bool cut = false;
            for (int v = 0; v < shape.H; v++)
                for (int u = 0; u < shape.W; u++)
                {
                    if (!shape.Has(u, v)) continue;
                    var c = World(pose, shape, u + .5f, v + .5f);
                    if (Cells.Away(c.x, c.y, a.x, a.y, b.x, b.y) > wide) continue;
                    Lose(it, u, v); cut = true;
                }
            if (cut) Remake(i);
        }
    }

    // those within it are drawn to a place, once
    public void Pull(Vector2 at, float r) { foreach (var b in list) { if (b.Still) continue; var d = at - Pose(b).p; float far = d.magnitude; if (far >= r || far < 1) continue; b.physics.linearVelocity += d / far * (14 * (1 - .6f * far / r)); b.physics.awake = true; } }

    // a hole that swallows: objects lose what is within it and are pulled to it from further off, and what lives is hurt
    public void Swallow(Vector2 at, int r)
    {
        const float Pull = 100; const int Bite = 30;      // the second, life a second
        foreach (var b in list)
        {
            var (x0, y0, x1, y1) = Around(b); var near = new Vector2(Mathf.Clamp(at.x, x0, x1 + 1), Mathf.Clamp(at.y, y0, y1 + 1)); float far = (near - at).magnitude;
            if (b.Lives && far < r) { if (b.barrel != null) Hurt(b, b.barrel, Cells.Due(ref b.barrel.owed, Bite), Local(b, near.x, near.y), Facing(b, at.x - near.x, at.y - near.y)); else Tell(b, Cells.Due(ref b.owed, Bite)); }
            if (b.Still || far > Pull) continue;
            b.physics.linearVelocity += (at - Pose(b).p).normalized * 1.1f * (1 - far / Pull); b.physics.awake = true;
        }
        Cut(at, r, 99);
    }
}
