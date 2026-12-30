using System;
using System.Collections.Generic;
using Core;
using Engine;
using Random = Engine.Random;

// How what gives light comes to be on the terrain. It is made for maps: given any terrain, Plant looks which way the surface faces at a point, turns the
// thing to it, draws it cell by cell as it is at that angle, and takes from it what the ground covers and adds what its base lacks to touch it, so that all of
// its base is on something. Where that cannot be, there is nothing: never one in the air, nor set as if the ground were level. And then, what befalls them
public partial class Bodies
{
    // the ground that things are fixed to: what stands, and is not an object nor him
    bool Fast(int x, int y) => grid.In(x, y) && grid.KindAt(x, y) == Kind.Static && !grid.held[y * grid.W + x] && grid.Get(x, y) != Mat.Actor;

    // which way the ground faces there: away from the middle of what of it is within so many cells
    Vector2 Faces(int x, int y, int r)
    {
        int sx = 0, sy = 0; for (int v = -r; v <= r; v++) for (int u = -r; u <= r; u++) if (u * u + v * v <= r * r && Fast(x + u, y + v)) { sx -= u; sy -= v; }
        return new Vector2(sx, sy).normalized;
    }

    // one of them with its foot at the free cell (x, y), which has ground beside it; null when that is no place for it
    public Body Plant(Prop p, int look, bool turned, int x, int y)
    {
        if (!grid.In(x, y) || grid.KindAt(x, y) == Kind.Static) return null;
        var rows = p.looks[look].Split('/'); int w = rows[0].Length, h = rows.Length; bool ceiling = p.mount == Prop.Mount.Ceiling, wall = p.mount == Prop.Mount.Wall, grown = p.grown != null;
        // the points of its base, in its own measures: from the middle of the base, and with (0, 1) out of the ground, or (0, -1) from a ceiling, or (1, 0) from a wall
        var foot = new List<(Vector2 at, char c)>(); var into = ceiling ? new Vector2(0, 1) : wall ? new Vector2(turned ? 1 : -1, 0) : new Vector2(0, -1); float m = turned ? -1 : 1;
        char Drawn(float u, float v)
        {
            u *= m; if (grown) return Mathf.Abs(u) > 16 || v > 16 || v < -4 ? '.' : p.grown(look, u, v);
            int i = Mathf.FloorToInt(wall ? u : u + w * .5f), j = Mathf.FloorToInt(ceiling ? -v : wall ? h * .5f - v : h - v); return i < 0 || j < 0 || i >= w || j >= h ? '.' : rows[j][i];
        }
        if (wall) for (int j = 0; j < h; j++) { if (rows[j][0] != '.') foot.Add((new Vector2(0, h * .5f - j - .5f), rows[j][0])); }
        else for (int i = 0; i < (grown ? 24 : w); i++) { float u = (i + .5f - (grown ? 12 : w * .5f)) * m; char c = Drawn(u, ceiling ? -.5f : .5f); if (c != '.') foot.Add((new Vector2(u, 0), c)); }
        if (foot.Count == 0) return null;

        var n = Faces(x, y, grown ? 5 : p.plumb ? 4 : Mathf.Clamp(foot.Count / 2 + 2, 5, 14)); if (n == Vector2.zero) return null;
        float off = Mathf.DeltaAngle(Mathf.Atan2(-into.y, -into.x) * Mathf.Rad2Deg, Mathf.Atan2(n.y, n.x) * Mathf.Rad2Deg);
        if (Mathf.Abs(off) > (p.plumb ? 50 : p.leans)) return null;
        if (p.plumb || !grown && Mathf.Abs(off) < 2) off = 0;
        float cos = Mathf.Cos(off * Mathf.Deg2Rad), sin = Mathf.Sin(off * Mathf.Deg2Rad); Vector2 Turn(Vector2 a) => new Vector2(a.x * cos - a.y * sin, a.x * sin + a.y * cos); var down = Turn(into);
        // on the very surface, or a little into it; what hangs from a cable, somewhat lower
        int hangs = p.plumb ? Random.Range(1, 12) : 0;
        for (int sunk = 0; sunk <= (grown ? 5 : 2); sunk++)
        {
            var c = new Vector2(x + .5f, y + .5f) + down * (sunk - hangs - .5f); var b = Fit(p, c, foot, down, Turn, cos, sin, Drawn, sunk, grown); if (b == null) continue;
            b.turned = turned; b.lean = off * Mathf.Deg2Rad; return b;
        }
        return null;
    }

    Body Fit(Prop p, Vector2 c, List<(Vector2 at, char c)> foot, Vector2 down, Func<Vector2, Vector2> Turn, float cos, float sin, Func<float, float, char> Drawn, int sunk, bool grown)
    {
        // how far each point of the base has to go on to be on the ground; if one never gets there it would hang over nothing
        var on = new Dictionary<(int x, int y), char>(); bool level = !p.plumb;
        foreach (var (at, paint) in foot)
        {
            var from = c + Turn(at); bool met = false; var way = new List<(int, int)>();
            for (float t = .25f; t <= (grown ? 1.5f : p.reach) + (level ? .5f : 0) && !met; t += .25f) { var q = from + down * t; var cell = (Mathf.FloorToInt(q.x), Mathf.FloorToInt(q.y)); if (!Fast(cell.Item1, cell.Item2)) { way.Add(cell); continue; }
                // (coming at it across a corner, by the cell between)
                met = true; if (way.Count > 0) { var (lx, ly) = way[^1]; if (lx != cell.Item1 && ly != cell.Item2 && !Fast(cell.Item1, ly) && !Fast(lx, cell.Item2)) way.Add((lx, cell.Item2)); } }
            if (!met) return null; foreach (var cell in way) on[cell] = paint;
        }
        // its cells there, each by the point of the drawing at the middle of it
        int far = 0; foreach (var r in p.looks) far = Mathf.Max(far, r.IndexOf('/') < 0 ? r.Length : Mathf.Max(r.IndexOf('/'), r.Length / (r.IndexOf('/') + 1) + 1)); if (grown) far = 16; int under = 0, all = 0;
        for (int y = Mathf.FloorToInt(c.y) - far; y <= c.y + far; y++)
            for (int x = Mathf.FloorToInt(c.x) - far; x <= c.x + far; x++)
            {
                float dx = x + .5f - c.x, dy = y + .5f - c.y; var q = new Vector2(dx * cos + dy * sin, dy * cos - dx * sin); char paint = Drawn(q.x, q.y); if (paint == '.') continue;
                bool root = grown && q.y < 0; if (!root) all++;
                if (Fast(x, y))
                {
                    // the ground may cover its foot, and no more than that of what was made to be seen
                    float deep = -(dx * down.x + dy * down.y); if (!grown && deep > sunk + 1.5f) return null; if (!root) under++; continue;
                }
                on[(x, y)] = paint;
            }
        if (under > all * (grown ? .4f : .3f)) return null;
        // (what is thin, at an angle, would come apart at every corner: there goes a cell between)
        foreach (var ((x, y), paint) in new List<KeyValuePair<(int x, int y), char>>(on)) foreach (int d in new[] { -1, 1 }) if (on.ContainsKey((x + d, y + 1)) && !on.ContainsKey((x + d, y)) && !on.ContainsKey((x, y + 1))) { if (!Fast(x, y + 1)) on[(x, y + 1)] = paint; else if (!Fast(x + d, y)) on[(x + d, y)] = paint; }
        int x0 = int.MaxValue, x1 = int.MinValue, y0 = int.MaxValue, y1 = int.MinValue;
        foreach (var (x, y) in on.Keys) { if (!grid.In(x, y) || grid.KindAt(x, y) == Kind.Static) return null; x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y); }
        var s = new Shape(x1 - x0 + 1, y1 - y0 + 1); foreach (var ((x, y), paint) in on) s.Add(x - x0, y - y0, Prop.Tone(paint)); int whole = s.Count;
        // (a splinter that the ground cuts off is not of it)
        var parts = s.Parts(); parts.Sort((a, b) => b.part.Count.CompareTo(a.part.Count)); if (parts.Count == 0 || parts[0].part.Count < whole * (grown ? .85f : .97f) || parts[0].part.Count < 8) return null;
        (s, x0, y0) = (parts[0].part, x0 + parts[0].x, y0 + parts[0].y); if (grown && s.W * s.W + s.H * s.H > Prop.Largest * Prop.Largest) return null;
        // what is left of it, on the ground still
        int holds = 0; for (int v = 0; v < s.H; v++) for (int u = 0; u < s.W; u++) if (s.Has(u, v)) holds += Beside(x0 + u, y0 + v); if (holds < Mathf.Max(p.plumb ? 1 : 2, foot.Count * 2 / 3)) return null;
        var b = Create(s, p.mat, new Vector2(x0 + s.Mx, y0 + s.My), PhysicsRotate.identity, Vector2.zero, 0, p); if (p.mount != Prop.Mount.None) Fix(b); Write(b); b.grip = holds; return b;
    }

    int Beside(int x, int y) => (Fast(x + 1, y) ? 1 : 0) + (Fast(x - 1, y) ? 1 : 0) + (Fast(x, y + 1) ? 1 : 0) + (Fast(x, y - 1) ? 1 : 0);
    int Grip(Body b) { int n = 0; foreach (var (x, y) in b.cells) n += Beside(x, y); return n; }

    // Over all the terrain of a part of the map: one of each of those, if there is where, and so many clumps of what grows. Of what was made there is never
    // one close to another. It may be asked for any terrain, and says how many there were
    public int Strew(int x0, int y0, int x1, int y1, IReadOnlyList<Prop> of, int clumps)
    {
        var edge = new List<(int x, int y)>(); for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) if (grid.In(x, y) && grid.KindAt(x, y) != Kind.Static && Beside(x, y) > 0) edge.Add((x, y));
        if (edge.Count == 0) return 0;
        const int Tries = 3000, Apart = 46; int n = 0; var at = new List<Vector2>(); var clumped = new List<(Prop p, Vector2 at)>(); var grows = new List<Prop>(); foreach (var p in of) if (p.grown != null) grows.Add(p);
        bool Far(int x, int y, float least) { foreach (var o in at) if (Mathf.Abs(o.x - x) + Mathf.Abs(o.y - y) < least) return false; return true; }
        Body One(Prop p, int x, int y) => Plant(p, Random.Range(0, p.looks.Length), Turned(p, x, y), x, y);
        var made = new List<Prop>(); foreach (var p in of) if (p.grown == null) made.Add(p); for (int i = made.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (made[i], made[j]) = (made[j], made[i]); }
        made.Sort((a, b) => b.looks[0].Length.CompareTo(a.looks[0].Length));          // (the largest first, as they fit in fewer places)
        foreach (var p in made) for (int k = 0; k < Tries; k++) { var (x, y) = edge[Random.Range(0, edge.Count)]; if (!Far(x, y, Apart)) continue; if (One(p, x, y) == null) continue; at.Add(new Vector2(x, y)); n++; break; }
        for (int c = 0; c < clumps && grows.Count > 0; c++)
        {
            var p = grows[c % grows.Count]; int few = Random.Range(2, 6); (int x, int y) mid = default; bool some = false;
            for (int k = 0; k < Tries && few > 0; k++)
            {
                var (x, y) = edge[Random.Range(0, edge.Count)]; if (some) { if (k > 1200) break; (x, y) = (mid.x + Random.Range(-26, 27), mid.y + Random.Range(-26, 27)); if (x < x0 || x > x1 || y < y0 || y > y1 || grid.KindAt(x, y) == Kind.Static || Beside(x, y) == 0) continue; } else { if (!Far(x, y, 24)) continue; if (c >= grows.Count) { float near = 1e9f; foreach (var o in clumped) { float d = (o.at - new Vector2(x, y)).sqrMagnitude; if (d < near) (near, p) = (d, o.p); } } }      // (of the kind that already grows nearest: so each part has its colour)
                if (One(p, x, y) == null) continue; n++; few--; if (!some) { some = true; mid = (x, y); at.Add(new Vector2(x, y)); clumped.Add((p, new Vector2(x, y))); }
            }
        }
        Behind(); return n;
    }
    bool Turned(Prop p, int x, int y) => p.mount == Prop.Mount.Wall ? Faces(x, y, 5).x < 0 : Random.value < .5f;

    // one put by hand: in the nearest place there is for it, from the pointer on towards where it goes. Without any, nothing; those to carry are left where asked
    public Body Hang(Vector2 cell, Prop p)
    {
        int cx = Mathf.FloorToInt(cell.x), cy = Mathf.FloorToInt(cell.y); const int Far = 240, Aside = 24; var ways = p.mount switch { Prop.Mount.Ceiling => new[] { (0, 1) }, Prop.Mount.Wall => new[] { (-1, 0), (1, 0) }, Prop.Mount.Any => new[] { (0, -1), (0, 1), (-1, 0), (1, 0) }, _ => new[] { (0, -1) } };
        var places = new List<(int far, int x, int y)>();
        if (p.mount != Prop.Mount.None)
            foreach (var (dx, dy) in ways)
                for (int k = -Aside; k <= Aside; k++)
                {
                    int x = cx + k * Mathf.Abs(dy), y = cy + k * Mathf.Abs(dx); if (!grid.In(x, y) || grid.KindAt(x, y) == Kind.Static) continue;
                    for (int d = 0; d < Far; d++, x += dx, y += dy) if (Fast(x + dx, y + dy)) { places.Add((d + 3 * Mathf.Abs(k), x, y)); break; } else if (!grid.In(x + dx, y + dy) || grid.KindAt(x + dx, y + dy) == Kind.Static) break;
                }
        places.Sort(); int look = Random.Range(0, p.looks.Length);
        foreach (var (_, x, y) in places) { bool turned = p.mount == Prop.Mount.Wall ? Faces(x, y, 5).x < 0 : Random.value < .5f; for (int k = 0; k < p.looks.Length; k++) { var b = Plant(p, (look + k) % p.looks.Length, turned, x, y); if (b != null) return b; } }
        if (p.mount != Prop.Mount.None) return null;
        var s = p.Draw(0, false); for (int v = 0; v < s.H; v++) for (int u = 0; u < s.W; u++) if (s.Has(u, v) && (!grid.In(cx - s.W / 2 + u, cy - s.H / 2 + v) || grid.KindAt(cx - s.W / 2 + u, cy - s.H / 2 + v) == Kind.Static)) return null;
        var loose = Create(s, p.mat, new Vector2(cx - s.W / 2 + s.Mx, cy - s.H / 2 + s.My), PhysicsRotate.identity, Vector2.zero, 0, p); Write(loose); return loose;
    }

    void Behind() { grid.behind.Clear(); foreach (var b in list) if (b.hung) foreach (var (x, y) in b.cells) grid.behind.Add(y * grid.W + x); }

    internal void Fix(Body b) { b.hung = true; b.physics.still = true; }
    public void Loosen(Body b) { if (!b.hung) return; b.hung = false; b.physics.still = false; Weigh(b); b.physics.awake = true; }

    // ---- what befalls them

    int looked;
    void Hangs()
    {
        looked++;
        for (int i = list.Count - 1; i >= 0; i--)
        {
            var b = list[i]; if (!b.Lit) continue;
            // it holds fast: only what breaks it brings it down, or that hardly any of its ground is left
            if (b.hung && (looked + b.id) % 12 == 0 && Grip(b) * 4 < b.grip) Loosen(b);
            if ((looked + b.id) % 4 == 0) Tell(b, Cells.Due(ref b.owed, 4 * Touching(b, Mat.Air).second));
            var (x0, y0, x1, y1) = Around(b); foreach (var blast in grid.blasts) { float power = grid.Power(blast, x0, y0, x1, y1); if (power > 0) Tell(b, Cells.Blow(blast.force, power)); }
        }
    }

    // struck, or fallen, at that speed
    void Knock(Body b, Body by, float speed)
    {
        float mass = by == null || by.Still ? b.physics.mass : by.physics.mass; if (by != null && !by.Still && mass < .4f) return;
        if (b.prop.falls > 6 && speed < b.prop.falls && (by == null || by.Still)) return;      // (a short fall is nothing to what is made to be carried)
        // (fixed, it only feels what has weight: a brush does nothing to it)
        Tell(b, !b.hung && speed >= b.prop.falls ? b.hp : Mathf.Min(b.hp, Blows.Harm(mass, speed)));
    }

    public void Hurt(Body b, int harm) { if (b != null && b.Lit) Wear(b, harm); }
    void Wear(Body b, int harm) { Told(b, harm); b.hp -= harm; if (b.hp <= 0) Break(b); }

    // It is out, and off its place, and from now on an object like any other of what it is made. One cell of the energy it had comes out where there is room
    void Break(Body b)
    {
        if (!b.Lit) return; Loosen(b); b.dead = true; b.hp = 0; shattered.Add(Pose(b).p); if (b.prop.bears == Mat.Air) return;
        for (int lit = 1; lit >= 0; lit--)
            for (int k = 0; k < b.cells.Count; k++)
            {
                if (lit == 1 && !Prop.Shines(b.shape.tone[b.pixels[k]])) continue; var (x, y) = b.cells[k];
                for (int d = 1; d <= 3; d++) foreach (var (dx, dy) in new[] { (0, -d), (d, 0), (-d, 0), (0, d) }) if (grid.In(x + dx, y + dy) && grid.Get(x + dx, y + dy) == Mat.Air) { grid.Set(x + dx, y + dy, b.prop.bears); return; }
            }
    }

    // their light, for the next picture, between those columns; and the cells of them that shine, as bright as they are now
    readonly List<int> lit = new List<int>();
    public void Shine(Canvas pixels, Glow glow, int from, int to)
    {
        Shed(pixels, glow, from, to); foreach (var b in list)
        {
            var p = b.prop; if (p == null || !p.Lamp || b.cells.Count == 0 || b.x1 < from - 200 || b.x0 > to + 200) continue;
            lit.Clear(); float now = b.dead ? 0 : p.Now(b.age, b.id), by = .1f + .9f * now;
            for (int k = 0; k < b.cells.Count; k++)
            {
                byte t = b.shape.tone[b.pixels[k]]; if (!Prop.Shines(t)) continue; var (x, y) = b.cells[k]; int at = y / 4 * 4096 + x / 4; if (!lit.Contains(at)) lit.Add(at);
                if (x < from || x >= to) continue; int i = y * grid.W + x; var c = Prop.LampPalette[t]; pixels[i] = new Color32((byte)(c.r * by), (byte)(c.g * by), (byte)(c.b * by), 255);
            }
            if (now == 0 || lit.Count == 0) continue; var shed = new Vector3(p.shed.r, p.shed.g, p.shed.b) * (p.power * now);
            foreach (int at in lit) glow.Lamp(at % 4096 * 4, at / 4096 * 4, shed);
            if (p.beam.far == 0) continue;
            // the way it points, from the middle of what shines, until something is in it
            var turn = b.physics.rotation; float lc = Mathf.Cos(b.lean), ls = Mathf.Sin(b.lean), cos = turn.cos * lc - turn.sin * ls, sin = turn.sin * lc + turn.cos * ls, bx = b.turned ? -p.beam.x : p.beam.x, wx = cos * bx - sin * p.beam.y, wy = sin * bx + cos * p.beam.y, sx = 0, sy = 0; foreach (int at in lit) { sx += at % 4096 * 4 + 2; sy += at / 4096 * 4 + 2; } sx /= lit.Count; sy /= lit.Count;
            for (int d = 6; d < p.beam.far; d += 2)
            {
                int x = Mathf.FloorToInt(sx + wx * d), y = Mathf.FloorToInt(sy + wy * d); if (!grid.In(x, y) || d > 9 && grid.KindAt(x, y) == Kind.Static && grid.Get(x, y) != Mat.Actor && grid.Get(x, y) != Mat.Glass) break;
                if (d % 6 == 0) glow.Lamp(x, y, shed * (.7f * (1 - d / (float)p.beam.far)));
            }
        }
    }
}
