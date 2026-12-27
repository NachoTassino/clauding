using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Core;
using Engine;
using Random = Engine.Random;
using Vector2 = Engine.Vector2;

// What is left of those who die: the pieces their body comes to (made in taller/, `node foto.mjs pieces`), solid, held one to the next by the joints or, of what falls to bits, by nothing. They
// fall as they were, thrown by what killed them, and strike the terrain and the objects; but they take up no room: they are not in the grid, he and the living go before them and only push them a little
public class Remains
{
    const float Unit = App.CellsPerMetre, Down = 350 / Unit / 60, Slow = 6 / 60f;      // Down: what falling adds in a step, in metres a second. Slow: from metres a second to cells a step
    // of each piece, its picture, where the middle of it is from the feet of the whole, which one holds it, where, and how far it may turn there
    class Part { public int w, h, up; public Vector2 at, joint, reach; public float lo, hi, size; public Color32[] px; public Vector2[] corners; public int of; public bool[] kept; public Part Mine() => (Part)MemberwiseClone(); }      // of, kept: of one cut out of another, which that was and what of it is left
    public static void Ready() => _ = Made;      // (read as the game starts: at the first death it was felt)
    static Dictionary<string, List<Part[]>> all;
    static Dictionary<string, List<Part[]>> Made
    {
        get
        {
            if (all != null) return all; var found = new SortedDictionary<string, Part[]>(StringComparer.Ordinal); string folder = Path.Combine(AppContext.BaseDirectory, "art", "bodies"), told = Path.Combine(folder, "bodies.txt");
            Parallel.ForEach(File.Exists(told) ? File.ReadAllLines(told) : new string[0], l =>
            {
                var s = l.Split(' '); if (s.Length < 2) return; var t = Texture2D.Load(Path.Combine(folder, s[0] + ".png")); var parts = new Part[int.Parse(s[1])]; if (t == null || s.Length != 2 + parts.Length * 9) { Program.Log("not the pieces of a body: " + s[0]); return; } var px = t.GetPixels32(); int x0 = 0;
                float F(string v) => float.Parse(v, System.Globalization.CultureInfo.InvariantCulture);
                for (int k = 0; k < parts.Length; k++)
                {
                    int i = 2 + k * 9; var p = parts[k] = new Part { of = k, w = int.Parse(s[i]), h = int.Parse(s[i + 1]), up = int.Parse(s[i + 4]), joint = new Vector2(F(s[i + 5]), F(s[i + 6])), lo = F(s[i + 7]), hi = F(s[i + 8]) }; p.at = new Vector2(int.Parse(s[i + 2]) + p.w * .5f, int.Parse(s[i + 3]) + p.h * .5f); p.px = new Color32[p.w * p.h];
                    for (int v = 0; v < p.h; v++) for (int u = 0; u < p.w; u++) { var c = p.px[v * p.w + u] = px[v * t.width + x0 + u]; if (c.a > 0) p.size++; } x0 += p.w; p.reach = new Vector2(p.w, p.h) * .5f; p.corners = Corners(p);
                }
                lock (found) found[s[0]] = parts;
            });
            var kin = new Dictionary<string, List<Part[]>>(); foreach (var (name, one) in found) { string own = name.Split('-')[0]; if (!kin.TryGetValue(own, out var l)) kin[own] = l = new List<Part[]>(); l.Add(one); } return all = kin;
        }
    }
    // the farthest of its cells in eight directions: what it strikes with
    static Vector2[] Corners(Part p)
    {
        var l = new List<Vector2>(); for (int k = 0; k < 8; k++)
        {
            float a = (k + .5f) * Mathf.PI / 4, c = Mathf.Cos(a), s = Mathf.Sin(a), most = float.MinValue; Vector2 best = default;
            for (int v = 0; v < p.h; v++) for (int u = 0; u < p.w; u++) if (p.px[v * p.w + u].a > 0) { var q = new Vector2(u + (c > 0 ? 1 : 0), v + (s > 0 ? 1 : 0)) - p.reach; float far = q.x * c + q.y * s; if (far > most) (most, best) = (far, q); }
            if (!l.Exists(q => (q - best).sqrMagnitude < .5f)) l.Add(best);
        }
        return l.ToArray();
    }
    public static int Kinds(string id) => Made.TryGetValue(id, out var l) ? l.Count : 0;

    static readonly List<Remains> known = new List<Remains>(); public static void Clear() { foreach (var r in known.ToArray()) r.Gone(); }      // (the physics are one, whatever room there is)
    readonly ActorType type; readonly int look, facing; Part[] parts; readonly Part[] whole; PhysicsBody[] bodies; PhysicsJoint[] joints; float[] wet, worn; int[] drips;      // worn: what each has been struck with since it last gave way; drips: what is left in it to come out
    int age, root; bool held;
    public int Pieces => bodies.Length; public bool Awake { get { foreach (var b in bodies) if (b.awake) return true; return false; } } public int Whole { get { int n = 0; foreach (var j in joints) if (j.isValid) n++; return n; } }
    public Vector2 At(int k) => bodies[k].position * Unit; public Vector2 Middle => At(root); public Vector2 Speed(int k) => bodies[k].linearVelocity * Slow; public float Angle(int k) => bodies[k].rotation.degrees; public int Holds(int k) => parts[k].up < 0 || !joints[k].isValid ? -1 : parts[k].up;
    public (float lo, float hi) Turns(int k) => facing > 0 ? (parts[k].lo, parts[k].hi) : (-parts[k].hi, -parts[k].lo);
    // how far one end of a joint is from the other, in cells
    public float Apart(int k) { if (!joints[k].isValid) return 0; return (bodies[k].GetWorldPoint(Hold(parts[k], k)) - bodies[parts[k].up].GetWorldPoint(Hold(parts[k], parts[k].up))).magnitude * Unit; }
    Vector2 Hold(Part p, int of) => new Vector2((p.joint.x - parts[of].at.x) * facing, p.joint.y - parts[of].at.y) / Unit;

    Remains(ActorType type, int look, int facing, Part[] parts, Part[] made = null)
    {
        (this.type, this.look, this.facing, this.parts, whole) = (type, look, facing, (Part[])parts.Clone(), made ?? parts); bodies = new PhysicsBody[parts.Length]; joints = new PhysicsJoint[parts.Length]; wet = new float[parts.Length]; worn = new float[parts.Length]; drips = new int[parts.Length]; for (int k = 0; k < parts.Length; k++) if (parts[k].size > parts[root].size) root = k; known.Add(this);
    }
    float Weight => type.side is Faction.Stones ? 9 : type.side == Faction.Machines ? 7 : type.gait == Gait.Flies || type.gait == Gait.Crawls ? 3.2f : 3.7f;      // of a cell of it, as the materials have theirs: water is 4
    void Make(int k, Vector2 at, float angle, Vector2 speed, float spin)
    {
        var p = parts[k]; var d = PhysicsBodyDefinition.defaultDefinition; d.type = PhysicsBody.BodyType.Dynamic; d.position = at / Unit; d.rotation = PhysicsRotate.FromRadians(angle * Mathf.Deg2Rad); d.linearVelocity = speed; d.angularVelocity = spin; var b = bodies[k] = App.Physics.CreateBody(d); b.linearDamping = .1f; b.angularDamping = .35f;
        // (a hair smaller than it is drawn, so that it lies on the ground and not over it)
        var of = PhysicsShapeDefinition.defaultDefinition; of.density = Weight * .6f; of.soft = true; var l = Array.ConvertAll(p.corners, c => new Vector2(c.x * facing * .92f, c.y * .92f) / Unit);
        if (p.size > 6 && l.Length > 2 && PolygonGeometry.Create(l, out var g)) b.CreateShape(g, of); else b.CreateBall(default, Mathf.Clamp(Mathf.Min(p.reach.x, p.reach.y), 1, 3) / Unit, of);
    }
    void Join() { for (int k = 0; k < parts.Length; k++) Join(k); }
    void Join(int k) { if (parts[k].up >= 0) { var (lo, hi) = Turns(k); joints[k] = App.Physics.Join(bodies[parts[k].up], bodies[k], Hold(parts[k], parts[k].up), Hold(parts[k], k), lo, hi, bodies[k].mass * .2f); } }

    // of one that has just died, as it stood. `way`: what struck it last, in cells a step, and `where`. `along`: of what is long, where on its way each piece is, so many cells behind its head
    public static Remains Of(Actor a, bool drawn, Vector2 hit, Vector2 where, Func<float, (Vector2 p, float angle)> along, Func<Vector2, bool> solid)
    {
        if (!Made.TryGetValue(a.type.id, out var kin)) return null; var r = new Remains(a.type, a.look, a.facing, kin[a.look % kin.Count]); var ps = r.parts; int f = a.facing; float tilt = drawn ? a.tilt : 0, c = Mathf.Cos(tilt * Mathf.Deg2Rad), s = Mathf.Sin(tilt * Mathf.Deg2Rad); var foot = new Vector2(Mathf.FloorToInt(a.x) + (f < 0 ? 1 : 0), Mathf.FloorToInt(a.y) + (drawn ? a.H / 2 : 0)); var middle = a.Middle;
        var speed = new Vector2(a.vx, a.vy) / Slow; if (speed.magnitude > 30) speed *= 30 / speed.magnitude; float front = float.MinValue; foreach (var p in ps) front = Mathf.Max(front, p.at.x + p.reach.x); int struck = -1; float near = float.MaxValue; var at = new Vector2[ps.Length]; var turn = new float[ps.Length];
        for (int k = 0; k < ps.Length; k++)
        {
            var q = new Vector2(ps[k].at.x * f, ps[k].at.y); at[k] = foot + new Vector2(q.x * c - q.y * s, q.x * s + q.y * c); turn[k] = tilt; if (along != null) (at[k], turn[k]) = along(front - ps[k].at.x);
            // never from within the rock: what of it was drawn over that comes in to where it stood
            for (int n = 0; n < 8 && solid(at[k]); n++) at[k] = Vector2.Lerp(at[k], middle, .25f);
            float ca = Mathf.Cos(turn[k] * Mathf.Deg2Rad), sa = Mathf.Sin(turn[k] * Mathf.Deg2Rad); for (int n = 0; n < 12 && Array.Exists(ps[k].corners, o => { var e = new Vector2(o.x * f * ca - o.y * sa, o.x * f * sa + o.y * ca); return e.y < 0 && solid(at[k] + e * .9f); }); n++) at[k].y++;
            if ((at[k] - where).magnitude < near) (near, struck) = ((at[k] - where).magnitude, k);
        }
        bool loose = true; foreach (var p in ps) loose &= p.up < 0; float falls = Mathf.Abs(hit.x) > .05f ? Mathf.Sign(hit.x) : Mathf.Abs(speed.x) > 3 ? Mathf.Sign(speed.x) : Random.value < .5f ? -1 : 1;
        for (int k = 0; k < ps.Length; k++)
        {
            var v = speed + new Vector2(Random.Range(-.6f, .6f), Random.Range(0, .6f)); if (loose) v += (at[k] - middle).normalized * Random.Range(1f, 4f) + new Vector2(0, Random.Range(0, 3f)); else v.x += falls * Mathf.Clamp01((at[k].y - a.y) / Mathf.Max(8, a.H)) * 5;      // (it goes over to one side, and does not come down on itself like a curtain)
            if (k == struck) v += hit / Slow; r.Make(k, at[k], turn[k], v, Random.Range(-60f, 60f) * (loose ? 3 : 1) - (loose ? 0 : falls * 90));
        }
        r.Join(); return r;
    }

    public void Gone() { foreach (var j in joints) j.Destroy(); foreach (var b in bodies) b.Destroy(); known.Remove(this); }
    // far from him nothing of it moves, as the ground may not be there
    public void Hold(bool still) { if (still == held) return; held = still; foreach (var b in bodies) { var c = b; c.held = still; } }

    public void Step(Cells grid, Player he, List<Actor> living)
    {
        Hold(false); age++; float x0 = float.MaxValue, y0 = x0, x1 = float.MinValue, y1 = x1; for (int k = 0; k < parts.Length; k++) { var p = At(k); float r = Mathf.Max(parts[k].reach.x, parts[k].reach.y); x0 = Mathf.Min(x0, p.x - r); x1 = Mathf.Max(x1, p.x + r); y0 = Mathf.Min(y0, p.y - r); y1 = Mathf.Max(y1, p.y + r); } low = new Vector2(x0, y0); high = new Vector2(x1, y1);
        if (float.IsNaN(x0 + y0 + x1 + y1)) return;
        foreach (var blast in grid.blasts) for (int k = 0; k < parts.Length; k++)
        {
            var p = At(k); var half = parts[k].reach; float power = grid.Power(blast, Mathf.FloorToInt(p.x - half.x), Mathf.FloorToInt(p.y - half.y), Mathf.CeilToInt(p.x + half.x), Mathf.CeilToInt(p.y + half.y)); if (power <= 0) continue; var d = p - new Vector2(blast.x, blast.y); float much = Cells.Punch(blast.force) * power;
            var b = bodies[k]; b.linearVelocity += (d / Mathf.Max(1, d.magnitude) + new Vector2(0, .4f)) * (4.5f / Slow * much * Mathf.Clamp(60 / parts[k].size, .35f, 1)); b.awake = true; if (much > .45f && Random.value < much) joints[k].Destroy(); if (much > .3f) Wears(k, p, d / Mathf.Max(1, d.magnitude), much * 40);      // (near enough, it tears it apart)
        }
        if (Near(he.X, he.Y, he.Down ? 0 : Player.Wide, he.High) && !he.Dead) Push(he.X, he.Y, Player.Wide, he.High, he.Vx); foreach (var a in living) if (!a.Dead && Mathf.Abs(a.vx) > .3f && Near(a.X0, a.y, a.W, a.H)) Push(a.X0, a.y, a.W, a.H, a.vx);
        for (int k = 0; k < parts.Length; k++)
        {
            var b = bodies[k]; bool awake = b.awake; if (drips[k] > 0 && awake && (age + k * 3) % 5 == 0) { drips[k]--; Drop(grid, k); } if (!awake && (age + k) % 20 != 0) continue; var p = At(k); var part = parts[k]; float a = b.rotation.degrees * Mathf.Deg2Rad; bool wide = part.w >= part.h; float reach = Mathf.Max(part.reach.x, part.reach.y) * .7f; var end = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * reach; if (!wide) end = new Vector2(-end.y, end.x);
            if (Rock(grid, p)) { Out(grid, k, p); continue; }
            float lift = 0, thick = 0; for (int e = -1; e <= 1; e++) { int x = Mathf.FloorToInt(p.x + end.x * e), y = Mathf.FloorToInt(p.y + end.y * e); if (!grid.In(x, y)) continue; var m = Core.Material.All[grid.mat[y * grid.W + x]]; if (m.kind == Kind.Liquid) { lift += Mathf.Min(1.8f, m.density / Weight) / 3; thick += .05f + m.viscosity * .15f; } else if (m.kind == Kind.Powder) { lift += .5f; thick += .16f; } }
            if (!awake) { if (Mathf.Abs(lift - wet[k]) > .3f) b.awake = true; continue; } wet[k] = lift; if (lift == 0) continue;
            var v = b.linearVelocity; v.y += Down * lift; v *= 1 - Mathf.Min(.5f, thick); b.linearVelocity = v; b.angularVelocity *= 1 - Mathf.Min(.5f, thick);
        }
        // what trembles for ever is told to lie still
        if (age > 420 && age % 30 == 0) Rest(.6f + (age - 420) / 240f);
    }
    // one that is in the rock all the same, as when the ground is made anew about it, comes out by the nearest side
    internal static bool Rock(Cells grid, Vector2 p) { int x = Mathf.FloorToInt(p.x), y = Mathf.FloorToInt(p.y); return grid.KindAt(x, y) == Kind.Static && grid.Get(x, y) != Mat.Actor && !grid.Holds(x, y); }
    void Out(Cells grid, int k, Vector2 p) { for (int d = 1; d < 24; d++) foreach (var way in new[] { Vector2.up, Vector2.right, new Vector2(-1, 0), new Vector2(0, -1) }) if (!Rock(grid, p + way * d)) { var b = bodies[k]; b.position += way * (Mathf.Min(d, 1.5f) / Unit); b.linearVelocity = way * 2; b.awake = true; return; } }
    public void Rest(float under) { foreach (var b in bodies) if (b.awake && b.linearVelocity.magnitude > under) return; foreach (var b in bodies) { var c = b; c.awake = false; } }
    Vector2 low, high; bool Near(float x, float y, float w, float h) => x < high.x && x + w > low.x && y < high.y && y + h > low.y;
    void Push(float x, float y, float w, float h, float vx)
    {
        if (Mathf.Abs(vx) < .3f) return; float to = vx / Slow * .45f; for (int k = 0; k < parts.Length; k++) { var p = At(k); if (p.x < x - 1 || p.x > x + w + 1 || p.y < y - 1 || p.y > y + h) continue; var b = bodies[k]; var v = b.linearVelocity; if (v.x * Mathf.Sign(to) >= Mathf.Abs(to)) continue; v.x = Mathf.MoveTowards(v.x, to, 2.5f * Mathf.Clamp(90 / parts[k].size, .1f, 1)); b.linearVelocity = v; b.awake = true; }
    }
    public void Gust(Cells grid, (int x, int y, int r, float force) wave, float from, float to, float push)
    {
        for (int k = 0; k < parts.Length; k++) { var p = At(k); var d = p - new Vector2(wave.x, wave.y); float far = d.magnitude; if (far < from || far >= to) continue; int x = Mathf.FloorToInt(p.x), y = Mathf.FloorToInt(p.y); float power = grid.Power(wave, x - 1, y - 1, x + 1, y + 2); if (power <= 0) continue; var b = bodies[k]; b.linearVelocity += (d / Mathf.Max(1, far) + new Vector2(0, .45f)) * (push / Slow * power * Mathf.Clamp(60 / parts[k].size, .35f, 1)); b.awake = true; }
    }
    // all in one, but for what was cut from the first: only so it can get up again
    public bool Entire { get { int n = 0; foreach (var p in parts) if (p.up >= 0) n++; return n > 0 && parts.Length == whole.Length && Whole >= n; } }
    // what strikes a piece adds up, and then it gives way: at a joint, if it is near one, or cut in two there. Both bleed for a while
    const int More = 16, Least = 14; void Wears(int k, Vector2 at, Vector2 way, float harm)
    {
        if (harm <= 0) return; drips[k] = Math.Max(drips[k], 5); if ((worn[k] += harm) < Mathf.Clamp(parts[k].size * .06f, 3, 26)) return; worn[k] = 0; was = null;
        for (int j = 0; j < parts.Length; j++) if (joints[j].isValid && (j == k || parts[j].up == k) && (bodies[j].GetWorldPoint(Hold(parts[j], j)) * Unit - at).magnitude < 4) { joints[j].Destroy(); drips[k] = drips[j] = 14; return; }
        Cut(k, at, way);
    }
    void Cut(int k, Vector2 at, Vector2 way)
    {
        var p = parts[k]; if (p.size < Least || parts.Length >= whole.Length + More) return; var from = whole[p.of]; var b = bodies[k]; var r = b.rotation; var d = at - At(k); float hx = Mathf.Clamp((d.x * r.cos + d.y * r.sin) * facing, -p.reach.x * .6f, p.reach.x * .6f), hy = Mathf.Clamp(-d.x * r.sin + d.y * r.cos, -p.reach.y * .6f, p.reach.y * .6f), wx = (way.x * r.cos + way.y * r.sin) * facing, wy = -way.x * r.sin + way.y * r.cos;
        // along the way of the shot; what is long, across
        if (p.w > p.h * 1.5f) (wx, wy) = (.25f, 1); else if (p.h > p.w * 1.5f) (wx, wy) = (1, .25f); float l = Mathf.Max(.01f, Mathf.Sqrt(wx * wx + wy * wy)); wx /= l; wy /= l;
        // (told on the piece as it was made, that both are parts of)
        var middle = p.at - from.at + from.reach + new Vector2(hx, hy); var one = new bool[from.px.Length]; var two = new bool[from.px.Length]; int n1 = 0, n2 = 0; for (int i = 0; i < from.px.Length; i++) { if (from.px[i].a == 0 || p.kept != null && !p.kept[i]) continue; float s = (i % from.w + .5f - middle.x) * wy - (i / from.w + .5f - middle.y) * wx; if (Mathf.Abs(s) < .6f) continue; if (s > 0) { one[i] = true; n1++; } else { two[i] = true; n2++; } }
        if (n1 < 4 || n2 < 4) return; float Off(bool[] m, Vector2 joint) { var q = joint - from.at + from.reach; float least = 1e9f; for (int i = 0; i < m.Length; i++) if (m[i]) { float x = i % from.w + .5f - q.x, y = i / from.w + .5f - q.y; least = Mathf.Min(least, x * x + y * y); } return least; }
        // the one that keeps its place among the rest is that which hangs from another, or else the larger
        bool hangs = joints[k].isValid, first = hangs ? Off(one, p.joint) <= Off(two, p.joint) : n1 >= n2; var a = Only(from, p, first ? one : two); var c = Only(from, p, first ? two : one); int n = parts.Length; c.up = -1; if (!hangs) a.up = -1;
        var speed = b.linearVelocity; float spin = b.angularVelocity, angle = r.degrees; var here = At(k); Vector2 Place(Part o) { float x = (o.at.x - p.at.x) * facing, y = o.at.y - p.at.y; return here + new Vector2(x * r.cos - y * r.sin, x * r.sin + y * r.cos); } var pa = Place(a); var pc = Place(c); var apart = (pc - pa).normalized;
        var held_ = new List<int>(); for (int j = 0; j < n; j++) if (joints[j].isValid && (j == k || parts[j].up == k)) { joints[j].Destroy(); held_.Add(j); } b.Destroy(); Array.Resize(ref parts, n + 1); Array.Resize(ref bodies, n + 1); Array.Resize(ref joints, n + 1); Array.Resize(ref wet, n + 1); Array.Resize(ref worn, n + 1); Array.Resize(ref drips, n + 1);
        for (int j = 0; j < n; j++) if (parts[j].up == k && Off(a.kept, parts[j].joint) > Off(c.kept, parts[j].joint)) { parts[j] = parts[j].Mine(); parts[j].up = n; }
        (parts[k], parts[n]) = (a, c); Make(k, pa, angle, speed - apart * 1.2f, spin); Make(n, pc, angle, speed + apart * 1.8f + way * 1.5f, spin + Random.Range(-120f, 120f)); foreach (int j in held_) Join(j); drips[k] = drips[n] = 14; if (parts[root].size < a.size) root = k;
    }
    // what is left of a piece: so many of the dots it was made with
    static Part Only(Part from, Part p, bool[] kept)
    {
        int x0 = from.w, y0 = from.h, x1 = 0, y1 = 0; for (int i = 0; i < kept.Length; i++) if (kept[i]) { int x = i % from.w, y = i / from.w; x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y); }
        var o = p.Mine(); (o.of, o.kept, o.w, o.h, o.size) = (from.of, kept, x1 - x0 + 1, y1 - y0 + 1, 0); o.px = new Color32[o.w * o.h]; o.reach = new Vector2(o.w, o.h) * .5f; o.at = from.at - from.reach + new Vector2(x0, y0) + o.reach; for (int i = 0; i < kept.Length; i++) if (kept[i]) { o.px[(i / from.w - y0) * o.w + i % from.w - x0] = from.px[i]; o.size++; } o.corners = Corners(o); return o;
    }
    void Drop(Cells grid, int k) { var p = At(k); var v = Speed(k); grid.Spout(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y), type.bleeds, v.x * .5f + Random.Range(-.3f, .3f), v.y * .5f + Random.Range(0f, .5f)); }
    // what goes off near it
    public void Splashed(Vector2 at, float r, float harm) { if (!Near(at.x - r, at.y - r, 2 * r, 2 * r)) return; for (int k = parts.Length - 1; k >= 0; k--) { var d = At(k) - at; float far = d.magnitude; if (far >= r + 2) continue; var b = bodies[k]; b.linearVelocity += d / Mathf.Max(1, far) * 2; b.awake = true; Wears(k, At(k), far < .5f ? Vector2.up : d / far, harm); } }
    public bool Kicked(Rect r, int way) { bool any = false; for (int k = 0; k < parts.Length; k++) { var p = At(k); if (p.x < r.x - 3 || p.x > r.xMax + 3 || p.y < r.y - 3 || p.y > r.yMax + 3) continue; any = true; var b = bodies[k]; b.linearVelocity += new Vector2(way, .55f) * (27 * Mathf.Clamp(70 / parts[k].size, .35f, 1)); b.angularVelocity += -way * Random.Range(30f, 160f); b.awake = true; } return any; }

    // getting up: from how it lies, `t` from 0 to 1, to how it stood with its feet at `foot`. First it trembles; then what is over goes up before what is under it
    Vector3[] lay; public void Lift(float t, Vector2 foot)
    {
        if (lay == null || t < .03f) { lay = new Vector3[parts.Length]; for (int k = 0; k < parts.Length; k++) { var p = At(k); lay[k] = new Vector3(p.x, p.y, Angle(k)); } } Hold(true); float top = 1; foreach (var p in parts) top = Mathf.Max(top, p.at.y);
        for (int k = 0; k < parts.Length; k++)
        {
            float high = parts[k].at.y / top, e = Mathf.Clamp01((t - .22f - .2f * (1 - high)) / .56f), shakes = t < .3f ? Mathf.Sin(t * 150 + k) * 5 * (.3f - t) / .3f : 0; e = e * e * (3 - 2 * e); float ex = Mathf.Clamp01(e * 1.25f), turn = lay[k].z % 360; if (turn > 180) turn -= 360; if (turn < -180) turn += 360;
            var b = bodies[k]; b.position = new Vector2(Mathf.Lerp(lay[k].x, foot.x + parts[k].at.x * facing, ex), Mathf.Lerp(lay[k].y, foot.y + parts[k].at.y, e)) / Unit; b.rotation = PhysicsRotate.FromRadians((turn * (1 - e) + shakes) * Mathf.Deg2Rad); b.linearVelocity = default; b.angularVelocity = 0;
        }
    }
    // a shot that goes through it: pushed there, and the shot goes on
    public bool Struck(Vector2 at, Vector2 way, float shoves, float harm = 0)
    {
        if (!Near(at.x, at.y, 0, 0)) return false; for (int k = 0; k < parts.Length; k++) if (Has(k, at)) { float whole = 0; foreach (var p in parts) whole += p.size; foreach (var o in bodies) { var c = o; c.linearVelocity += (way + new Vector2(0, .3f)) * (shoves * Mathf.Clamp(150 / whole, .05f, .8f) * .6f); } var b = bodies[k]; b.linearVelocity += way * (shoves * .5f * Mathf.Clamp(60 / parts[k].size, .15f, 1.5f)); b.angularVelocity += Random.Range(-90f, 90f); b.awake = true; Wears(k, at, way, harm); return true; } return false;
    }
    bool Has(int k, Vector2 at) { var b = bodies[k]; var d = at - At(k); var r = b.rotation; float x = (d.x * r.cos + d.y * r.sin) * facing + parts[k].reach.x, y = -d.x * r.sin + d.y * r.cos + parts[k].reach.y; return x >= 0 && y >= 0 && x < parts[k].w && y < parts[k].h && parts[k].px[(int)y * parts[k].w + (int)x].a > 0; }

    // ---- drawn: its pieces one over another and a dark line round them all, kept until one of them moves
    readonly List<(int x, int y, Color32 c)> seen = new List<(int, int, Color32)>(); (int x, int y) from; Vector3[] was; static Color32[] sheet = new Color32[0];
    public (int x, int y, List<(int x, int y, Color32 c)> cells) Picture()
    {
        var m = Middle; int mx = Mathf.FloorToInt(m.x), my = Mathf.FloorToInt(m.y); bool moved = was == null; was ??= new Vector3[parts.Length]; for (int k = 0; k < parts.Length; k++) { var p = At(k); var now = new Vector3(p.x - mx, p.y - my, Angle(k)); moved |= (now - was[k]).sqrMagnitude > .0004f; } if (!moved) return (mx, my, seen);
        int x0 = int.MaxValue, y0 = x0, x1 = int.MinValue, y1 = x1; for (int k = 0; k < parts.Length; k++) { var p = At(k); was[k] = new Vector3(p.x - mx, p.y - my, Angle(k)); int r = Mathf.CeilToInt(parts[k].reach.magnitude) + 1; x0 = Math.Min(x0, (int)p.x - mx - r); x1 = Math.Max(x1, (int)p.x - mx + r); y0 = Math.Min(y0, (int)p.y - my - r); y1 = Math.Max(y1, (int)p.y - my + r); }
        seen.Clear(); int W = x1 - x0 + 3, H = y1 - y0 + 3; if (W > 1200 || H > 1200 || W < 1 || H < 1) return (mx, my, seen); x0--; y0--; if (sheet.Length < W * H) sheet = new Color32[W * H]; else Array.Clear(sheet, 0, W * H);
        for (int k = 0; k < parts.Length; k++)
        {
            var part = parts[k]; var q = was[k]; var t = bodies[k].rotation; int r = Mathf.CeilToInt(part.reach.magnitude); for (int y = Mathf.FloorToInt(q.y) - r; y <= q.y + r; y++) for (int x = Mathf.FloorToInt(q.x) - r; x <= q.x + r; x++)
            {
                float dx = x + .5f - q.x, dy = y + .5f - q.y, u = (dx * t.cos + dy * t.sin) * facing + part.reach.x, v = -dx * t.sin + dy * t.cos + part.reach.y; if (u < 0 || v < 0 || u >= part.w || v >= part.h) continue; var c = part.px[(int)v * part.w + (int)u]; if (c.a > 0) sheet[(y - y0) * W + x - x0] = c;
            }
        }
        var line = new Color32(7, 9, 11, 255); for (int y = 1; y < H - 1; y++) for (int x = 1; x < W - 1; x++) { int i = y * W + x; var c = sheet[i]; if (c.a > 0) seen.Add((x + x0, y + y0, c)); else if (sheet[i - 1].a > 0 || sheet[i + 1].a > 0 || sheet[i - W].a > 0 || sheet[i + W].a > 0) seen.Add((x + x0, y + y0, line)); }
        return (mx, my, seen);
    }

    // ---- saved, as it lies
    public void Write(BinaryWriter w) { w.Write(type.id); w.Write(look); w.Write(facing); w.Write(parts.Length); for (int k = 0; k < parts.Length; k++) { var p = At(k); w.Write(p.x); w.Write(p.y); w.Write(Angle(k)); w.Write(parts[k].up < 0 || joints[k].isValid); w.Write((short)parts[k].of); w.Write((short)parts[k].up); w.Write(parts[k].kept?.Length ?? 0); if (parts[k].kept != null) foreach (bool dot in parts[k].kept) w.Write(dot); } }
    public static Remains Read(BinaryReader r, ActorType type, bool cut, out int look, out int facing)
    {
        look = r.ReadInt32(); facing = r.ReadInt32() < 0 ? -1 : 1; var made = type != null && Made.TryGetValue(type.id, out var kin) ? kin[look % kin.Count] : null; bool good = made != null; var lies = new (Vector2 at, float angle, bool whole)[Mathf.Clamp(r.ReadInt32(), 0, 64)]; var parts = new Part[lies.Length];
        for (int k = 0; k < lies.Length; k++)
        {
            lies[k] = (new Vector2(r.ReadSingle(), r.ReadSingle()), r.ReadSingle(), r.ReadBoolean()); int of = cut ? r.ReadInt16() : k, up = cut ? r.ReadInt16() : -2; good &= of >= 0 && of < (made?.Length ?? 0) && up < lies.Length && (up < 0 || up != k); if (!good) of = 0; parts[k] = good ? made[of] : null;
            if (cut && r.ReadInt32() is > 0 and var dots) { if (dots > 1 << 20) throw new InvalidDataException("a piece of a body of " + dots); var kept = new bool[dots]; for (int i = 0; i < dots; i++) kept[i] = r.ReadBoolean(); good &= made?[Math.Max(0, of)].px.Length == dots && Array.IndexOf(kept, true) >= 0; if (good) parts[k] = Only(made[of], made[of], kept); }
            if (good && up != -2 && parts[k].up != up) { parts[k] = parts[k].Mine(); parts[k].up = up; }
        }
        if (!good || !cut && made.Length != lies.Length) return null;      // (its pieces are others now)
        var one = new Remains(type, look, facing, parts, made); for (int k = 0; k < parts.Length; k++) one.Make(k, lies[k].at, lies[k].angle, default, 0); one.Join(); for (int k = 0; k < parts.Length; k++) if (!lies[k].whole) one.joints[k].Destroy(); return one;
    }
}
