using System.Collections.Generic;
using Core;
using Engine;

// What is brittle breaks when it is struck hard enough: an object that lands or is hit, or a pane that is part of the room. The
// cracks run from where the blow fell, with small shards there and large ones further off, along ragged lines and never straight
// ones; what is out of its reach stays in one piece. How hard is hard enough is `snaps` in the table of materials.
public partial class Bodies
{
    const float Least = 3;                     // m/s: a contact slower than this is no blow
    const float Heft = 12;                     // the mass that strikes with just its speed: a lighter thing with less, a heavier one with more
    const int Whole = 90;                      // cells: a shard smaller than this does not break again
    const int Fresh = 12;                      // steps a new shard is safe from the ones it came apart from
    const int Breaks = 4, Crowd = 160;         // that break in one step, and objects there may be for more to

    static bool Brittle(Mat m) => Core.Material.All[(int)m].snaps > 0;

    // the blows of the step just simulated, gathered before anything in the world changes
    public readonly List<Vector2> shattered = new List<Vector2>();      // where, for whoever makes it heard
    void Struck()
    {
        var blows = new List<(Body a, Body b, Vector2 at, float speed, float mass)>();
        foreach (var e in App.Physics.contactHitEvents)
        {
            if (!e.shapeA.isValid || !e.shapeB.isValid) continue;
            PhysicsBody pa = e.shapeA.body, pb = e.shapeB.body;
            Body a = list.Find(b => b.physics == pa), c = list.Find(b => b.physics == pb);
            if (a == null) (a, c) = (c, a);
            if (a == null) continue;
            // (the weight is asked now: by its second blow of the step a body may be in pieces. What never moves is as good as the ground)
            float mass = c == null || c.Still ? a.physics.mass : a.Still ? c.physics.mass : a.physics.mass * c.physics.mass / (a.physics.mass + c.physics.mass);
            // of all the points in which two things meet, the hardest
            int known = blows.FindIndex(k => k.a == a && k.b == c || k.a == c && k.b == a);
            var blow = (a, c, e.point * Unit, e.approachSpeed, mass);
            if (known < 0) blows.Add(blow); else if (blows[known].speed < e.approachSpeed) blows[known] = blow;
        }
        // (before anything breaks, or what struck would be gone)
        foreach (var (a, b, at, speed, _) in blows) { Bruise(a, b, at, speed); if (b != null) Bruise(b, a, at, speed); }
        blows.Sort((p, q) => q.speed.CompareTo(p.speed));
        int broken = 0;
        foreach (var (a, b, at, speed, mass) in blows)
        {
            if (broken >= Breaks || list.Count > Crowd) break;
            float blow = speed * Mathf.Clamp(Mathf.Sqrt(mass / Heft), .35f, 1.25f);
            bool one = Snap(a, at, blow), other = b != null ? Snap(b, at, blow) : SnapRoom(a.before, at, blow);
            if (one) broken++; if (other) broken++; if (one || other) shattered.Add(at);
            // what breaks gives way: the other goes on with most of the speed it had
            if (other && !one && list.Contains(a)) a.physics.linearVelocity = Vector2.Lerp(a.physics.linearVelocity, a.before, .65f);
            if (one && !other && b != null && list.Contains(b)) b.physics.linearVelocity = Vector2.Lerp(b.physics.linearVelocity, b.before, .65f);
        }
    }

    // What an object does to a dummy or a barrel that it strikes, or that falls. A blow a barrel stands is as if there had been none, as it
    // would go off some seconds after the least harm: it can be pushed, stacked, loaded and fall from the height of six of him
    const int Dents = 18;
    readonly System.Runtime.CompilerServices.ConditionalWeakTable<object, Sore> sores = new System.Runtime.CompilerServices.ConditionalWeakTable<object, Sore>();
    void Bruise(Body b, Body by, Vector2 at, float speed)
    {
        if (b.Lit) { Knock(b, by, speed); return; }
        if (!b.Lives) return;
        // by what strikes it; against the ground, or something heavier that was not coming at it, by what it weighs itself
        float own = b.physics.mass, mass = by == null || by.Still ? own : by.physics.mass;
        if (!b.Still && by != null && b.before.sqrMagnitude > by.before.sqrMagnitude) mass = Mathf.Min(own, mass);
        int harm = Blows.Harm(mass, speed);
        if (harm == 0 || b.barrel != null && harm < Dents || (harm = sores.GetOrCreateValue((object)b.barrel ?? b).Take(harm, grid.Now)) == 0) return;
        if (b.barrel == null) { Tell(b, harm); return; }
        // it leaks to that side, as over it is what struck it and under it the ground
        var local = Local(b, at.x, at.y);
        Hurt(b, b.barrel, harm, new Vector2(Mathf.Clamp(local.x, .5f, b.shape.W - .5f), Mathf.Clamp(local.y, .5f, b.shape.H - .5f)), Facing(b, at.x - Pose(b).p.x, 0));
    }

    // He breaks what he runs, jumps or falls into, if it is thin: glass as thick as he is wide does not give, nor ice of less than
    // half that, as it stands so much more. The thicker the faster he has to come; just standing or leaning on it does nothing
    void Smash(Player he)
    {
        if (he.Hit == 0) return;
        // what grows gives way to him when he runs into it
        if (he.HitX != 0 && he.Hit > Player.Run * .6f) for (int k = 0; k < Player.Tall; k++) { var b = Holding(he.HitX > 0 ? he.Cx + Player.Wide : he.Cx - 1, he.Cy + k); if (b != null && b.Lit && b.prop.grown != null) { Tell(b, b.hp); break; } }
        // the brittle cells that stopped him, and how thick it is behind each
        int touched = 0; float deep = 0; var at = Vector2.zero; Mat mat = Mat.Air; Body of = null;
        for (int k = 0; k < (he.HitX != 0 ? Player.Tall : Player.Wide); k++)
        {
            int x = he.HitX > 0 ? he.Cx + Player.Wide : he.HitX < 0 ? he.Cx - 1 : he.Cx + k, y = he.HitY > 0 ? he.Cy + Player.Tall : he.HitY < 0 ? he.Cy - 1 : he.Cy + k;
            var m = grid.Get(x, y);
            if (!Brittle(m) || mat != Mat.Air && m != mat) continue;
            mat = m; of ??= Holding(x, y); touched++; at += new Vector2(x + .5f, y + .5f);
            for (int d = 0; d < Player.Wide && grid.Get(x + he.HitX * d, y + he.HitY * d) == m; d++) deep++;
        }
        if (touched == 0) return;
        at /= touched; deep /= touched;
        float snaps = Core.Material.All[(int)mat].snaps, most = Player.Wide * Core.Material.All[(int)Mat.Glass].snaps / snaps;
        if (deep >= most || he.Hit < Player.Run * (.35f + .6f * deep / most)) return;
        var speed = new Vector2(he.HitX, he.HitY) * he.Hit * 60 / Unit; float blow = snaps * (1.5f + .25f * he.Hit / Player.Run);
        int before = list.Count;
        if (!(of != null ? Snap(of, at, blow) : SnapRoom(speed * 2, at, blow))) return;
        // it gives way before him, and he goes on
        for (int i = before - (of != null ? 1 : 0); i < list.Count; i++) list[i].physics.linearVelocity += speed * .5f;
        if (he.HitX != 0) he.Vx = he.HitX * he.Hit * .85f; else he.Vy = he.HitY * he.Hit * .7f;
    }

    // how far from the blow the cracks reach, in cells; 0 when it holds
    static float Cracks(Mat m, float blow) { float over = blow / Core.Material.All[(int)m].snaps; return over < 1 ? 0 : 9 + 26 * (over - 1); }

    bool Snap(Body b, Vector2 at, float blow)
    {
        // (a barrel has its own life, and knocks do not touch it)
        if (!Brittle(b.mat) || b.barrel != null || b.hung || b.age < Fresh || b.shape.Count < Whole || !list.Contains(b)) return false;
        float reach = Cracks(b.mat, blow);
        if (reach == 0) return false;
        var pose = Pose(b); var s = b.shape;
        var local = Local(b, at.x, at.y);
        var shards = Shards(s, new Vector2(Mathf.Clamp(local.x, 0, s.W), Mathf.Clamp(local.y, 0, s.H)), reach, out var dust);
        if (dust.Count == 0) return false;
        var turn = b.physics.rotation; float spin = b.physics.angularVelocity;
        Lift(b); list.Remove(b);
        foreach (var (part, x, y) in shards)
        {
            var centre = World(pose, s, x + part.Mx, y + part.My);
            var shard = Create(part, b.mat, centre, turn, b.physics.GetWorldPointVelocity(centre / Unit), spin, b.prop); shard.dead = b.dead; Scatter(shard, centre - at, reach, blow);
        }
        foreach (int i in dust) { var p = World(pose, s, i % s.W + .5f, i / s.W + .5f); Crumble(b.mat, p, p - at, blow, s.made[i]); }
        b.physics.Destroy();
        return true;
    }

    // the same for a pane, a wall or a sheet of ice that is no object: what the cracks reach comes off it
    bool SnapRoom(Vector2 striker, Vector2 at, float blow)
    {
        // the cell of it that was struck: the point given lies between the two surfaces
        int cx = Mathf.FloorToInt(at.x), cy = Mathf.FloorToInt(at.y), near = int.MaxValue, fx = 0, fy = 0;
        for (int v = -4; v <= 4; v++)
            for (int u = -4; u <= 4; u++)
                if (Pane(cx + u, cy + v) && u * u + v * v < near) { near = u * u + v * v; fx = cx + u; fy = cy + v; }
        if (near == int.MaxValue) return false;
        var mat = grid.Get(fx, fy); float reach = Mathf.Min(Cracks(mat, blow), 60);
        if (reach == 0) return false;
        // all of it that is joined to that cell, as far as the cracks go
        int size = Mathf.CeilToInt(reach * 1.3f) + 1; var piece = new Shape(2 * size + 1, 2 * size + 1); float bend = Random.value * 100;
        var todo = new Stack<(int x, int y)>(); todo.Push((fx, fy));
        while (todo.Count > 0)
        {
            var (x, y) = todo.Pop(); int u = x - fx, v = y - fy;
            if (Mathf.Abs(u) > size || Mathf.Abs(v) > size || piece.Has(u + size, v + size) || !Pane(x, y) || grid.Get(x, y) != mat) continue;
            float angle = Mathf.Atan2(v, u);
            if (u * u + v * v > 2 && Mathf.Sqrt(u * u + v * v) > reach * (.6f + .8f * Mathf.PerlinNoise(bend + Mathf.Cos(angle) * 2.5f, bend + Mathf.Sin(angle) * 2.5f))) continue;
            piece.Add(u + size, v + size, Skin.At((int)mat, x, y)); piece.made[(v + size) * piece.W + u + size] = grid.made[y * grid.W + x]; piece.warmth[(v + size) * piece.W + u + size] = grid.warmth[y * grid.W + x];
            todo.Push((x + 1, y)); todo.Push((x - 1, y)); todo.Push((x, y + 1)); todo.Push((x, y - 1));
        }
        var shards = Shards(piece, new Vector2(size + .5f, size + .5f), reach * 3, out var dust);
        for (int v = 0; v < piece.H; v++) for (int u = 0; u < piece.W; u++) if (piece.Has(u, v)) grid.Set(fx + u - size, fy + v - size, Mat.Air);
        foreach (var (part, x, y) in shards)
        {
            var centre = new Vector2(fx - size + x + part.Mx, fy - size + y + part.My);
            Scatter(Create(part, mat, centre, PhysicsRotate.identity, striker * .4f, 0), centre - at, reach, blow);
        }
        Hanging(mat, fx, fy, size, striker * .1f);
        foreach (int i in dust) { var p = new Vector2(fx - size + i % piece.W + .5f, fy - size + i / piece.W + .5f); Crumble(mat, p, p - at, blow, piece.made[i]); }
        return true;
    }
    // what is left of the pane round the hole falls too, if it no longer touches anything else that stands
    void Hanging(Mat mat, int fx, int fy, int size, Vector2 speed)
    {
        var seen = new HashSet<(int, int)>();
        for (int v = -size - 1; v <= size + 1; v++)
            for (int u = -size - 1; u <= size + 1; u++)
            {
                if (seen.Contains((fx + u, fy + v)) || !Pane(fx + u, fy + v) || grid.Get(fx + u, fy + v) != mat) continue;
                var cells = new List<(int x, int y)> { (fx + u, fy + v) }; seen.Add(cells[0]); bool held = false; int x0 = fx + u, x1 = x0, y0 = fy + v, y1 = y0;
                for (int n = 0; n < cells.Count && cells.Count < Slab; n++)
                    for (int k = 0; k < 4; k++)
                    {
                        int x = cells[n].x + (k == 0 ? 1 : k == 1 ? -1 : 0), y = cells[n].y + (k == 2 ? 1 : k == 3 ? -1 : 0);
                        if (Pane(x, y) && grid.Get(x, y) == mat) { if (seen.Add((x, y))) { cells.Add((x, y)); x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y); } }
                        else if (!grid.In(x, y) || !grid.Holds(x, y) && grid.KindAt(x, y) == Kind.Static && grid.Get(x, y) != Mat.Actor) held = true;
                    }
                if (held || cells.Count >= Slab) continue;
                var whole = new Shape(x1 - x0 + 1, y1 - y0 + 1);
                foreach (var (x, y) in cells) { whole.Add(x - x0, y - y0, Skin.At((int)mat, x, y)); whole.made[(y - y0) * whole.W + x - x0] = grid.made[y * grid.W + x]; whole.warmth[(y - y0) * whole.W + x - x0] = grid.warmth[y * grid.W + x]; grid.Set(x, y, Mat.Air); }
                if (cells.Count < Crumb) continue;
                whole.Weigh();
                Create(whole, mat, new Vector2(x0 + whole.Mx, y0 + whole.My), PhysicsRotate.identity, speed, 0);
            }
    }
    const int Slab = 6000;                     // cells: what is larger stays up, whatever it hangs from

    bool Pane(int x, int y) => grid.In(x, y) && !grid.held[y * grid.W + x] && Brittle(grid.Get(x, y));

    // Cuts a drawing up. Points are strewn over what the cracks reach, thick near the blow, and each pixel goes with the nearest;
    // but the pixels are looked up through a wobble, so that the lines between are ragged. Parts too small to be objects, and what
    // lay along the cracks, are dust
    public static List<(Shape part, int x, int y)> Shards(Shape s, Vector2 at, float reach, out List<int> dust)
    {
        var inside = new List<int>(); dust = new List<int>();
        float bend = Random.value * 1000;
        float Wobble(float x, float y, float more) => (Mathf.PerlinNoise(bend + more + x * .16f, bend + y * .16f) - .5f) * 7 + (Mathf.PerlinNoise(bend + more + x * .5f, bend - more + y * .5f) - .5f) * 3;
        var owner = new int[s.W * s.H];
        for (int v = 0; v < s.H; v++)
            for (int u = 0; u < s.W; u++)
            {
                if (!s.Has(u, v)) continue;
                var p = new Vector2(u + .5f + Wobble(u, v, 0), v + .5f + Wobble(u, v, 300));
                owner[v * s.W + u] = 0;                             // 0: out of reach, all one
                if ((p - at).magnitude <= reach) inside.Add(v * s.W + u);
            }
        var sites = new List<Vector2>(); int count = inside.Count < 8 ? 0 : Mathf.Clamp(inside.Count / (inside.Count < 900 ? 50 : 120), 2, 15);
        for (int tries = 0; sites.Count < count && tries < 400; tries++)
        {
            int i = inside[Random.Range(0, inside.Count)]; var p = new Vector2(i % s.W + .5f, i / s.W + .5f);
            if (Random.value < 1 - .75f * Mathf.Min(1, (p - at).magnitude / Mathf.Max(reach, 1))) sites.Add(p);
        }
        foreach (int i in inside)
        {
            int u = i % s.W, v = i / s.W; var p = new Vector2(u + .5f + Wobble(u, v, 600), v + .5f + Wobble(u, v, 900)); float near = float.MaxValue;
            for (int k = 0; k < sites.Count; k++) { float d = (sites[k] - p).sqrMagnitude; if (d < near) { near = d; owner[i] = k + 1; } }
        }
        var found = new List<(Shape, int, int)>();
        for (int k = 0; k <= sites.Count; k++)
        {
            var one = new Shape(s.W, s.H);
            for (int i = 0; i < owner.Length; i++)
            {
                if (!s.full[i] || owner[i] != k) continue;
                int u = i % s.W, v = i / s.W;
                // a crack is a cell wide: with none between them they would hold together like a puzzle
                bool crack = s.Has(u + 1, v) && owner[i + 1] != k || s.Has(u, v + 1) && owner[i + s.W] != k;
                if (crack) { dust.Add(i); continue; }
                one.Add(u, v, s.tone[i]); one.burn[i] = s.burn[i]; one.charge[i] = s.charge[i]; one.made[i] = s.made[i]; one.warmth[i] = s.warmth[i];
            }
            if (one.Count == 0) continue;
            foreach (var (part, x, y) in one.Parts())
                if (part.Count >= Crumb) found.Add((part, x, y));
                else for (int v = 0; v < part.H; v++) for (int u = 0; u < part.W; u++) if (part.Has(u, v)) dust.Add((y + v) * s.W + x + u);
        }
        return found;
    }

    // away from the blow, the nearer the faster, and turning
    static void Scatter(Body b, Vector2 from, float reach, float blow)
    {
        float near = Mathf.Clamp01(1.2f - from.magnitude / Mathf.Max(reach, 20));
        b.physics.linearVelocity += (from.normalized * Random.Range(.15f, .42f) + new Vector2(Random.Range(-.1f, .1f), Random.Range(.02f, .14f))) * blow * near;
        b.physics.angularVelocity += Random.Range(-22f, 22f) * blow * near;
    }

    void Crumble(Mat m, Vector2 at, Vector2 from, float blow, byte made)
    {
        // most of it is too fine to see
        int x = Mathf.FloorToInt(at.x), y = Mathf.FloorToInt(at.y);
        if (Random.value > .35f || grid.Get(x, y) != Mat.Air) return;
        var v = (from.normalized + new Vector2(Random.Range(-.4f, .4f), Random.Range(0f, .7f))) * Mathf.Min(blow * .06f, 1.8f) * Random.value;
        grid.Spout(x, y, Core.Material.All[(int)m].loosens, v.x, v.y);
        if (made != 0) grid.Recall(x, y, (Mat)made);
    }
}
