using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Engine;
using Vector2 = Engine.Vector2;

// The shape of a level, on a sheet of one point to 8 x 8 cells: which of it is rock. Everything about it comes from its seed. As Noita and Terraria do it: what must be there
// is given its place first (where he begins, the room of the portal, and places kept for what is to come), the rest is joined to it by several ways and grown round it, and
// then it is gone through as he would, with his size and his jetpack: where he could not get, a way is opened.
// The rooms drawn by hand are pictures in art/level, a pixel to a point: black, rock; white, open; grey, whatever is there; red, what nothing breaks; green, a way in;
// blue, where he begins; magenta, the portal. Those called `sala-` are strewn about; a new one is only another file
public sealed class Map
{
    public const int Point = 8, Wide = 27 * Core.Cells.Zone, High = 23 * Core.Cells.Zone;      // (whole zones: a little over 16 x 24 windows of 854 x 484)
    public const int W = Wide / Point, H = High / Point; const int Screen_ = 854 / Point, Row = 484 / Point;
    const int Edge = 14;                                             // points of rock all round it, but over it
    // he begins on the surface: over it there is only sky, two windows and a half of it. Up to which point there is ground in each column; and the foot of the lowest of it, from where down what is behind is a cave
    public const int Surface = H - 5 * Row / 2; public readonly int[] top = new int[W]; public int Line { get { int least = H; foreach (int t in top) least = Math.Min(least, t); return least - 4; } }
    int Under(float x, float r) { int least = H; for (int k = Math.Max(0, (int)(x - r)); k <= Math.Min(W - 1, (int)(x + r)); k++) least = Math.Min(least, top[k]); return least; }
    public enum Is : byte { Open, Rock, Hard, Wall }                 // Wall: rock with a straight edge, of something built; Hard: that nothing breaks
    public readonly byte[] at = new byte[W * H]; public readonly int seed; public int tries;
    public (int x, int y) start, portal; public readonly List<(int x0, int y0, int x1, int y1, string name)> rooms = new List<(int, int, int, int, string)>(); public readonly List<List<(int x, int y)>> ways = new List<List<(int x, int y)>>();
    readonly bool[] kept = new bool[W * H];                          // of a room drawn by hand: nothing else touches it
    Dice dice;

    // dice of its own: the same map from the same seed, on any computer
    struct Dice { uint s; public Dice(int seed) { s = (uint)seed * 2654435761u ^ 0x9E3779B9u; if (s == 0) s = 1; for (int i = 0; i < 8; i++) Roll(); } uint Roll() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return s; } public float Of(float a, float b) => a + (b - a) * ((Roll() & 0xffffff) / 16777216f); public int Of(int a, int b) => a + (int)(Roll() % (uint)Math.Max(1, b - a)); public bool Chance(float p) => Of(0f, 1f) < p; }

    // the kinds of cave, from the top down: how wide and high a chamber is, how thick the ways are, how many islands stand in it, and how far its walls wander
    readonly struct Band { public readonly string name; public readonly float w0, w1, h0, h1, way0, way1, isles, rough; public Band(string name, float w0, float w1, float h0, float h1, float way0, float way1, float isles, float rough) { this.name = name; this.w0 = w0; this.w1 = w1; this.h0 = h0; this.h1 = h1; this.way0 = way0; this.way1 = way1; this.isles = isles; this.rough = rough; } }
    static readonly Band[] Bands =
    {
        new Band("grietas", 14, 28, 24, 46, 4.2f, 7, 0, .5f), new Band("galerías", 34, 66, 10, 18, 4.5f, 8, .25f, .35f),
        new Band("cavernas", 44, 84, 26, 44, 5, 10, .8f, .4f), new Band("vetas", 22, 44, 12, 26, 4, 6.5f, .3f, .6f),
    };
    static Band BandAt(int y) => Bands[Math.Clamp((Surface - y) * Bands.Length / Surface, 0, Bands.Length - 1)];
    // which it is at a point: one runs into the next along a ragged line, not at a height
    int KindAt(int x, int y) => Math.Clamp((int)((Surface - y + (Noise(x, y, 90, 70) - .5f) * 130 + (Noise(x, y, 30, 71) - .5f) * 40) * Bands.Length / Surface), 0, Bands.Length - 1);

    sealed class Node { public float x, y, w, h; public bool must, mouth; public string room; public List<(int x, int y)> doors; public readonly List<int> to = new List<int>(); }
    readonly List<Node> nodes = new List<Node>();

    public Map(int seed)
    {
        this.seed = seed; for (tries = 0; tries < 12; tries++) { dice = new Dice(seed + tries * 7919); if (Make()) return; }      // (what is opened by hand makes it right nearly always at the first)
        throw new InvalidOperationException("no map out of the seed " + seed);
    }

    // on every core; but on one alone when it is made meanwhile (see Level.Ready), as he is playing on the others
    static void Each(int from, int to, Action<int> what) { if (Thread.CurrentThread.Priority < ThreadPriority.Normal) for (int i = from; i < to; i++) what(i); else Parallel.For(from, to, what); }
    bool Make()
    {
        Land(); for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) at[y * W + x] = (byte)(y > top[x] ? Is.Open : Is.Rock); Array.Clear(kept); nodes.Clear(); rooms.Clear(); ways.Clear(); start = portal = default;
        // what must be there: he begins in the middle of the surface
        Place("inicio", Begins, Surface + 4, true); Place("portal", dice.Of((int)(W * .14f), (int)(W * .86f)), 62, true);
        // the ways into the ground, on both sides of him
        foreach (float part in new[] { .13f, .33f, .45f, .64f, .86f }) { float x = W * (part + dice.Of(-.028f, .028f)); nodes.Add(new Node { x = x, y = top[(int)x] - 32, w = 14, h = 18, mouth = true }); }
        // places kept for what is to come, far from each other, one or two to a band
        var kept_ = 0; for (int n = 0; n < 400 && kept_ < 7; n++) { int y = Surface - 80 - (int)((kept_ + dice.Of(.15f, .85f)) * (Surface - 240) / 7); int x = dice.Of(90, W - 90); if (!Free(x, y, 170)) continue; Place("lugar", x, y, true); kept_++; }
        // and all the rest: chambers on a loose net, some of them drawn by hand
        const int Across = 112, Down = 74; var hand = Names(); int last = -1;
        for (int gy = 0; gy * Down < Surface - 2 * Edge - 40; gy++) for (int gx = 0; gx * Across < W - 2 * Edge - 40; gx++)
        {
            int x = Edge + 30 + (int)((gx + (gy % 2) * .5f + dice.Of(.12f, .88f)) * Across), y = Edge + 24 + (int)((gy + dice.Of(.15f, .85f)) * Down); if (x > W - Edge - 34 || y > top[Math.Min(W - 1, x)] - 52 || dice.Chance(.12f) || !Free(x, y, 74)) continue;
            var b = BandAt(y); if (hand.Count > 0 && dice.Chance(.16f) && Free(x, y, 120)) { int k; do k = dice.Of(0, hand.Count); while (k == last && hand.Count > 1); last = k; if (Place(hand[k], x, y, false)) continue; }
            // (now and then one several windows wide, that is remembered)
            float large = Free(x, y, 190) && dice.Chance(.10f) ? dice.Of(1.9f, 2.6f) : 1, nw = dice.Of(b.w0, b.w1) * large, nh = dice.Of(b.h0, b.h1) * large; nodes.Add(new Node { x = Math.Clamp(x, Edge + nw * .75f + 12, W - Edge - nw * .75f - 12), y = Math.Clamp(y, Edge + nh * .8f + 10, Math.Max(Edge + nh * .8f + 11, Under(x, nw * .8f + 12) - nh * .8f - 16)), w = nw, h = nh });
        }
        Join(); foreach (var n in nodes) if (n.mouth) Mouth(n); else if (n.room == null) Chamber(n);
        for (int a = 1; a < nodes.Count; a++) foreach (int b in nodes[a].to) if (b > a) Way(nodes[a], nodes[b]);
        Grow(); Weather(); Fill(); Rest(); return Open_();
    }

    const int Begins = (int)(8.5f * Screen_);
    // the surface: low hills, even where he lands, that go up at both ends of the level
    void Land()
    {
        for (int x = 0; x < W; x++)
        {
            float side = Math.Clamp(1 - Math.Min(x, W - 1 - x) / 95f, 0, 1), away = Math.Clamp((Math.Abs(x - Begins) - 34) / 44f, 0, 1); away = away * away * (3 - 2 * away);
            top[x] = Surface + (int)(away * ((Noise(x, 0, 110, 20) - .5f) * 26 + (Noise(x, 0, 31, 21) - .5f) * 12 + (Noise(x, 0, 12, 22) - .5f) * 4) + side * side * 105);
        }
    }
    // a pit that goes down aslant, wide at the surface
    void Mouth(Node n) { float lean = dice.Of(10f, 20f) * (dice.Chance(.5f) ? 1 : -1), high = top[(int)n.x] + 8 - n.y; for (int k = 0; k <= 40; k++) { float t = k / 40f; Dig(n.x + lean * t * t + (Noise(k, 3, 9, 23) - .5f) * 5, n.y + high * t, 6.5f + 8 * t * t, 6); } }

    bool Free(float x, float y, float r) { foreach (var n in nodes) if ((n.x - x) * (n.x - x) + (n.y - y) * (n.y - y) * 1.6f < (n.must ? Math.Max(r, 110) * Math.Max(r, 110) : r * r)) return false; return true; }

    // ---- the rooms drawn by hand
    static readonly Dictionary<string, (int w, int h, Color32[] p)> drawn = new Dictionary<string, (int, int, Color32[])>();
    static string Folder => Path.Combine(AppContext.BaseDirectory, "art", "level");
    static List<string> Names() { var l = new List<string>(); foreach (var f in Directory.GetFiles(Folder, "sala-*.png")) l.Add(Path.GetFileNameWithoutExtension(f)); l.Sort(StringComparer.Ordinal); return l; }
    static (int w, int h, Color32[] p) Of(string name) { lock (drawn) { if (drawn.TryGetValue(name, out var d)) return d; var t = Texture2D.Load(Path.Combine(Folder, name + ".png")) ?? throw new FileNotFoundException("no room " + name); return drawn[name] = (t.width, t.height, t.GetPixels32()); } }

    bool Place(string name, int cx, int cy, bool must)
    {
        var (w, h, p) = Of(name); int x0 = cx - w / 2, y0 = cy - h / 2; bool turned = dice.Chance(.5f); if (must) { x0 = Math.Clamp(x0, Edge + 2, W - Edge - w - 2); y0 = Math.Clamp(y0, Edge + 2, H - Edge - h - 2); } else if (x0 < Edge || y0 < Edge || x0 + w > W - Edge || y0 + h > H - Edge) return false;
        for (int y = y0; y < y0 + h; y++) for (int x = x0; x < x0 + w; x++) if (kept[y * W + x]) return false;
        var node = new Node { x = x0 + w / 2f, y = y0 + h / 2f, w = w, h = h, must = must, room = name, doors = new List<(int, int)>() };
        for (int v = 0; v < h; v++) for (int u = 0; u < w; u++)
        {
            var c = p[v * w + (turned ? w - 1 - u : u)]; int x = x0 + u, y = y0 + v, i = y * W + x; bool r = c.r > 180, g = c.g > 180, b = c.b > 180; if (!r && !g && !b && c.r > 60) continue;
            kept[i] = true; at[i] = (byte)(r && g && b ? Is.Open : r && !g && !b ? Is.Hard : !r && !g && !b ? Is.Wall : Is.Open);
            if (g && !r && !b) node.doors.Add((x, y)); if (b && !r && !g) start = (x, y); if (r && b && !g) portal = (x, y);
        }
        nodes.Add(node); rooms.Add((x0, y0, x0 + w - 1, y0 + h - 1, name)); return true;
    }

    // ---- what is joined with what
    // each to the nearest ones, those that make one whole of it first; then three ways down that share no chamber, and loops where two are near and yet far to walk
    void Join()
    {
        int n = nodes.Count; var all = new List<(float cost, int a, int b)>();
        for (int a = 0; a < n; a++) for (int b = a + 1; b < n; b++) { if (a == 0) { if (nodes[b].mouth) all.Add((Math.Abs(nodes[b].x - nodes[a].x) * .1f, a, b)); continue; } if (nodes[a].mouth && nodes[b].mouth) continue; float dx = nodes[a].x - nodes[b].x, dy = nodes[a].y - nodes[b].y, d = MathF.Sqrt(dx * dx + dy * dy); if (d < 260) all.Add((d * dice.Of(.7f, 1.5f) * (Math.Abs(dy) > 2.2f * Math.Abs(dx) ? 1.35f : 1), a, b)); }
        all.Sort(); var root = new int[n]; for (int i = 0; i < n; i++) root[i] = i; int Root(int i) { while (root[i] != i) i = root[i] = root[root[i]]; return i; }
        bool Doors(int i) => nodes[i].must && nodes[i].room == "portal" && nodes[i].to.Count >= 2;
        void Tie(int a, int b) { if (!nodes[a].to.Contains(b)) { nodes[a].to.Add(b); nodes[b].to.Add(a); } }
        foreach (var (_, a, b) in all) { if (Doors(a) || Doors(b)) continue; int x = Root(a), y = Root(b); if (x == y) continue; root[x] = y; Tie(a, b); }
        foreach (var (_, a, b) in all) if (a > 0 && !Doors(a) && !Doors(b) && (nodes[a].mouth && nodes[a].to.TrueForAll(k => k == 0) || nodes[b].mouth && nodes[b].to.TrueForAll(k => k == 0))) Tie(a, b);      // (every way in leads somewhere)
        // (dead ends are worth going into only now and then: most get a second way)
        foreach (var (cost, a, b) in all) if (!nodes[a].to.Contains(b) && !Doors(a) && !Doors(b) && cost < 190 && nodes[a].to.Count < 4 && nodes[b].to.Count < 4 && dice.Chance(nodes[a].to.Count < 2 || nodes[b].to.Count < 2 ? .6f : .2f)) Tie(a, b);
        var near = new List<(int b, float d)>[n]; for (int i = 0; i < n; i++) near[i] = new List<(int, float)>(); foreach (var (cost, a, b) in all) { near[a].Add((b, cost)); near[b].Add((a, cost)); } var used = new HashSet<int>(); int from = 0, to = 1;
        for (int k = 0; k < 3; k++)
        {
            var best = new float[n]; var prev = new int[n]; Array.Fill(best, float.MaxValue); Array.Fill(prev, -1); best[from] = 0; var open = new PriorityQueue<int, float>(); open.Enqueue(from, 0); float lean = (k - 1) * .5f;
            while (open.TryDequeue(out int i, out float c)) { if (c > best[i]) continue; if (i == to) break; foreach (var (j, d) in near[i]) { float dx = nodes[j].x - W * (.5f + lean * .7f); float cost = c + d + (used.Contains(j) && j != to ? 2000 : 0) + Math.Abs(dx) * .12f; if (cost < best[j]) { best[j] = cost; prev[j] = i; open.Enqueue(j, cost); } } }
            var way = new List<(int, int)>(); for (int i = to; i >= 0; i = prev[i]) { way.Add(((int)nodes[i].x, (int)nodes[i].y)); if (prev[i] >= 0) { if (!(i == to && nodes[to].to.Count >= 2 && !nodes[to].to.Contains(prev[i]))) Tie(i, prev[i]); if (i != to) used.Add(i); } } ways.Add(way);
        }
    }

    // ---- digging
    void Dig(float cx, float cy, float rx, float ry, Is what = Is.Open)
    {
        int x0 = Math.Max(Edge, (int)(cx - rx)), x1 = Math.Min(W - Edge - 1, (int)(cx + rx) + 1), y0 = Math.Max(Edge, (int)(cy - ry)), y1 = Math.Min(H - Edge - 1, (int)(cy + ry) + 1);
        for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) { float u = (x - cx) / rx, v = (y - cy) / ry; int i = y * W + x; if (u * u + v * v <= 1 && !kept[i]) at[i] = (byte)what; }
    }
    float Noise(float x, float y, float size, int which) => Skin.Value(x, y, size, size, seed * 31 + which);

    // several bellies in a row, with a floor more or less even, and now and then an island to go round
    void Chamber(Node n)
    {
        var b = BandAt((int)n.y); int parts = Math.Max(3, (int)(Math.Max(n.w, n.h) / 9)); bool tall = n.h > n.w * 1.15f; float floor = n.y - n.h * .5f;
        for (int k = 0; k < parts; k++)
        {
            float t = (k + .5f) / parts * 2 - 1, swell = MathF.Sqrt(1 - t * t * .8f) * dice.Of(.72f, 1.12f);
            if (tall) Dig(n.x + (Noise(n.x, k * 9, 14, 3) - .5f) * n.w * .7f, n.y + t * n.h * .5f, n.w * .5f * swell, n.h / parts * 1.5f); else { float high = n.h * swell; Dig(n.x + t * n.w * .5f, floor + high * .5f + (Noise(k * 7, n.y, 16, 4) - .5f) * n.h * .3f, n.w / parts * 1.7f, high * .5f); }
        }
        if (n.w > 40 && n.h > 20 && dice.Chance(b.isles)) for (int k = dice.Of(1, 4); k > 0; k--) Dig(n.x + dice.Of(-.32f, .32f) * n.w, n.y + dice.Of(-.18f, .22f) * n.h, dice.Of(5f, n.w * .13f), dice.Of(2.5f, n.h * .12f), Is.Rock);
    }

    // a way between two chambers: it goes where noise takes it, but always nearer, and breathes. Steep ones go in turns, not straight down
    void Way(Node a, Node b)
    {
        (float x, float y) End(Node n, Node other) { if (n.doors == null || n.doors.Count == 0) return (n.x, n.y); var best = n.doors[0]; float least = float.MaxValue; foreach (var d in n.doors) { float far = (d.x - other.x) * (d.x - other.x) + (d.y - other.y) * (d.y - other.y) + dice.Of(0f, 900f); if (far < least) (least, best) = (far, d); } return best; }
        var (x, y) = End(a, b); var (tx, ty) = End(b, a); var band = BandAt((int)((y + ty) / 2)); float r = dice.Of(band.way0, band.way1); int which = dice.Of(1, 1 << 20); float bend = dice.Of(.5f, 1.15f) * band.rough * 2.2f;
        // out of a door first, straight away from its room
        void Out(Node n, ref float px, ref float py) { if (n.doors == null || n.doors.Count == 0) return; float dx = px - n.x, dy = py - n.y; if (Math.Abs(dx) / n.w > Math.Abs(dy) / n.h) { dx = Math.Sign(dx); dy = 0; } else { dy = Math.Sign(dy); dx = 0; } for (int k = 0; k < 14; k++) { Dig(px, py, Math.Max(4.2f, r * .8f), Math.Max(4.2f, r * .8f)); px += dx; py += dy; } }
        Out(a, ref x, ref y); Out(b, ref tx, ref ty); float whole = Math.Max(1, MathF.Sqrt((tx - x) * (tx - x) + (ty - y) * (ty - y)));
        for (int k = 0; k < 900; k++)
        {
            float dx = tx - x, dy = ty - y, d = MathF.Sqrt(dx * dx + dy * dy); if (d < 2) break; float turn = (Noise(k, 0, 17, which) - .5f) * 3.4f * bend * Math.Min(1, d / 26);
            if (Math.Abs(dy) > Math.Abs(dx) * 1.4f && d > 18) turn += MathF.Sin(k * .085f + which) * .8f;
            float angle = MathF.Atan2(dy, dx) + turn; x = Math.Clamp(x + MathF.Cos(angle), Edge + r, W - Edge - r); y = Math.Clamp(y + MathF.Sin(angle), Edge + r, Math.Min(H - Edge, top[(int)x] - 8) - r); float now = r * (.62f + .5f * Noise(k, 9, 13, which + 1) + .75f * MathF.Pow(Noise(k, 4, 41, which + 2), 2)); Dig(x, y, Math.Max(3.6f, now), Math.Max(3.6f, now * .92f));
        }
    }

    // How the caves grow out of what has been dug: the nearer to it the more, and each kind in its own way. Cracks go up and down, galleries lie flat, caverns swell, and
    // veins branch off thin. Where it is wide, something stands or hangs in it
    void Grow()
    {
        var far = new float[at.Length]; for (int i = 0; i < at.Length; i++) far[i] = at[i] == 0 && i / W <= top[i % W] ? 0 : 99;
        for (int y = 1; y < H; y++) for (int x = 1; x < W - 1; x++) { int i = y * W + x; far[i] = Math.Min(far[i], Math.Min(Math.Min(far[i - 1], far[i - W]) + 1, Math.Min(far[i - W - 1], far[i - W + 1]) + 1.4f)); }
        for (int y = H - 2; y > 0; y--) for (int x = W - 2; x > 0; x--) { int i = y * W + x; far[i] = Math.Min(far[i], Math.Min(Math.Min(far[i + 1], far[i + W]) + 1, Math.Min(far[i + W - 1], far[i + W + 1]) + 1.4f)); }
        var into = new float[at.Length]; for (int i = 0; i < at.Length; i++) into[i] = at[i] != 0 ? 0 : 99;
        for (int y = 1; y < H; y++) for (int x = 1; x < W - 1; x++) { int i = y * W + x; into[i] = Math.Min(into[i], Math.Min(into[i - 1], into[i - W]) + 1); } for (int y = H - 2; y > 0; y--) for (int x = W - 2; x > 0; x--) { int i = y * W + x; into[i] = Math.Min(into[i], Math.Min(into[i + 1], into[i + W]) + 1); }
        Each(Edge, H - Edge, y =>
        {
            for (int x = Edge; x < W - Edge; x++)
            {
                int i = y * W + x; if (kept[i] || y > top[x]) continue; int kind = KindAt(x, y); float side = Math.Min(Math.Min(x - Edge, W - Edge - x), Math.Min(y - Edge, top[x] - 6 - y)); float wx = x + (Noise(x, y, 26, 60) - .5f) * 22, wy = y + (Noise(x, y, 26, 61) - .5f) * 22;
                if (at[i] != 0)
                {
                    float d = far[i], n = kind switch
                    {
                        0 => .62f * Skin.Value(wx, wy, 11, 46, seed * 31 + 80) + .38f * Skin.Value(wx, wy, 6, 17, seed * 31 + 81),
                        1 => .62f * Skin.Value(wx, wy, 48, 9, seed * 31 + 82) + .38f * Skin.Value(wx, wy, 17, 5.5f, seed * 31 + 83),
                        2 => .66f * Skin.Value(wx, wy, 34, 24, seed * 31 + 84) + .34f * Skin.Value(wx, wy, 11, 9, seed * 31 + 85),
                        _ => 1 - Math.Abs(.65f * Skin.Value(wx, wy, 30, 22, seed * 31 + 86) + .35f * Skin.Value(wx, wy, 12, 10, seed * 31 + 87) - .5f) * 4.4f,
                    };
                    // (the first few points about a way give easily, so that no wall is as straight as it was dug)
                    float hold = kind switch { 0 => .50f, 1 => .49f, 2 => .47f, _ => .80f } + d * (kind switch { 0 => .0062f, 1 => .0052f, 2 => .0050f, _ => .0040f }) + (side < 14 ? (14 - side) * .04f : 0); if (n > hold) at[i] = (byte)Is.Open;
                }
                else if (into[i] > 9)
                {
                    float n = kind == 1 ? Skin.Value(x, y, 30, 7, seed * 31 + 90) : kind == 0 ? Skin.Value(x, y, 8, 26, seed * 31 + 91) : .6f * Skin.Value(wx, y, 26, 9, seed * 31 + 92) + .4f * Skin.Value(x, y, 10, 6, seed * 31 + 93); if (n > .74f - Math.Min(.1f, (into[i] - 9) * .006f)) at[i] = (byte)Is.Rock;
                }
            }
        });
    }

    // what hangs by a thread goes, and what is hemmed in fills up; then the walls are worn here and grown there
    void Weather()
    {
        var next = new byte[at.Length];
        for (int pass = 0; pass < 4; pass++)
        {
            Each(0, H, y => { for (int x = 0; x < W; x++) { int i = y * W + x; next[i] = at[i]; if (kept[i] || x < Edge || y < Edge || x >= W - Edge || y >= H - Edge) continue; int rock = 0; for (int v = -1; v <= 1; v++) for (int u = -1; u <= 1; u++) if ((u != 0 || v != 0) && at[i + v * W + u] != 0) rock++; float n = pass is 0 or 1 ? (Noise(x, y, 11, 50 + pass) - .5f) * 5 : 0; if (at[i] != 0) { if (rock + n < 4) next[i] = 0; } else if (rock + n > 5.4f) next[i] = (byte)Is.Rock; } });
            Buffer.BlockCopy(next, 0, at, 0, at.Length);
        }
    }

    // ---- as he goes
    // how tall he is, in points and with room to spare (he is three wide); how far he flies on a full tank, in points up (its 180 steps take him 56), as much along costs less. On the ground it fills
    const int HisH = 5; const float Tank = 150, Up = 3.2f, Along = 1.1f;
    bool[] Fits()
    {
        var fits = new bool[at.Length]; Each(0, H - HisH, y => { for (int x = 1; x < W - 1; x++) { bool free = true; for (int v = 0; v < HisH && free; v++) for (int u = -1; u <= 1; u++) if (at[(y + v) * W + x + u] != 0) { free = false; break; } fits[y * W + x] = free; } }); return fits;
    }
    // how much of his tank he has spent, at the least, when he gets to each point from there; infinite where he does not
    public float[] Reach((int x, int y) from, out int farthest, bool[] fits = null)
    {
        fits ??= Fits(); var spent = new float[at.Length]; Array.Fill(spent, float.PositiveInfinity); var open = new PriorityQueue<int, float>(); farthest = 0; int s = Math.Min(H - 1, from.y) * W + from.x; for (int k = 0; k < 12 && !fits[s]; k++) s += W; if (!fits[s]) return spent; spent[s] = 0; open.Enqueue(s, 0);
        while (open.TryDequeue(out int i, out float c))
        {
            if (c > spent[i]) continue; if (at[i - W] != 0 || at[i - W - 1] != 0 || at[i - W + 1] != 0) { c = 0; spent[i] = 0; } farthest = i;
            void To(int j, float cost) { if (!fits[j]) return; float then = c + cost; if (then > Tank || then >= spent[j]) return; spent[j] = then; open.Enqueue(j, then); }
            To(i + W, Up); To(i - W, 0); To(i + 1, Along); To(i - 1, Along);
        }
        return spent;
    }

    // a way from one point to another that he fits through, point by point: for whoever tries it. Nothing when there is none
    public List<(int x, int y)> Route((int x, int y) from, (int x, int y) to)
    {
        var fits = Fits(); int In((int x, int y) p) { int i = p.y * W + p.x; for (int k = 0; k < 12 && !fits[i]; k++) i += W; return i; } int a = In(from), b = In(to); var prev = new int[at.Length]; Array.Fill(prev, -1); var open = new Queue<int>(); open.Enqueue(b); prev[b] = b;
        while (open.TryDequeue(out int i) && i != a) foreach (int j in new[] { i + 1, i - 1, i + W, i - W }) if (fits[j] && prev[j] < 0) { prev[j] = i; open.Enqueue(j); } if (prev[a] < 0) return null; var way = new List<(int x, int y)>(); for (int i = a; ; i = prev[i]) { way.Add((i % W, i / W)); if (i == b) return way; }
    }

    // hollows he could never get to are rock again, but for the large ones, that get a way
    void Fill()
    {
        var mark = new int[at.Length]; int n = 0; var stack = new Stack<int>(); var parts = new List<(int size, int at)>();
        for (int i = 0; i < at.Length; i++) { if (at[i] != 0 || mark[i] != 0) continue; n++; int size = 0; stack.Push(i); mark[i] = n; while (stack.Count > 0) { int k = stack.Pop(); size++; foreach (int j in new[] { k + 1, k - 1, k + W, k - W }) if (j < at.Length && at[j] == 0 && mark[j] == 0) { mark[j] = n; stack.Push(j); } } parts.Add((size, i)); }
        int main = 0; for (int k = 1; k < parts.Count; k++) if (parts[k].size > parts[main].size) main = k; for (int i = 0; i < at.Length; i++) if (mark[i] > 0 && mark[i] - 1 != main && !kept[i]) at[i] = (byte)Is.Rock;
    }

    // ledges in the shafts that are too high to go up at one go: on one side and then on the other, never across it
    void Rest()
    {
        for (int turn = 0; turn < 40; turn++)
        {
            var fits = Fits(); var spent = Reach(portal, out _, fits); int put = 0, side = 1;
            // where he comes to the end of his tank with more shaft over him
            for (int y = H - Edge - 8; y > Edge && put < 60; y--) for (int x = Edge + 4; x < W - Edge - 4; x++)
            {
                int i = y * W + x; if (y > top[x] - 2 || float.IsInfinity(spent[i]) || spent[i] < Tank - Up * 6 || !fits[i + W] || !float.IsInfinity(spent[i + W * 4])) continue; int l = x, r = x; while (at[y * W + l] == 0) l--; while (at[y * W + r] == 0) r++; int wide = r - l - 1; if (wide > 70) { int a = x - 7; Ledge(a, a + 13, y - 3); put++; x = r + 40; continue; }
                int long_ = Math.Clamp(wide / 2, 3, 12); side = -side; if (side > 0) Ledge(l + 1, l + long_, y - 3); else Ledge(r - long_, r - 1, y - 3); put++; x = r + 30;
            }
            if (put == 0) return;
        }
        void Ledge(int x0, int x1, int y) { for (int v = 0; v < 2; v++) for (int x = x0; x <= x1; x++) { int i = (y - v) * W + x; if (!kept[i]) at[i] = (byte)Is.Rock; } }
    }

    public float share; public int points;                           // how much of what is open he can get to, both ways; and how much there is
    // it can be done, down and up again; and where it could not, a way is opened between what he reaches and what he does not
    bool Open_()
    {
        for (int turn = 0; turn < 30; turn++)
        {
            var fits = Fits(); var down = Reach(start, out _, fits); var up = Reach(portal, out _, fits); int all = 0, both = 0; int far = -1; float least = float.MaxValue;
            for (int i = 0; i < fits.Length; i++) { if (!fits[i] || i / W > top[i % W]) continue; all++; if (!float.IsInfinity(down[i]) && !float.IsInfinity(up[i])) both++; }
            points = all; share = both / (float)Math.Max(1, all); int s = start.y * W + start.x, p = portal.y * W + portal.x; while (at[s] != 0 || !fits[s] && s < fits.Length - W * 9) s += W; while (!fits[p] && p < fits.Length - W * 9) p += W; bool goes = !float.IsInfinity(down[p]), comes = !float.IsInfinity(up[s]);
            if (goes && comes && share > .93f) return true;
            // the nearest two points, one of each: from a chamber he does not reach to one he does
            Node lost = null, had = null; foreach (var a in nodes) { bool In(Node n) { for (int v = -(int)n.h / 2; v < n.h / 2; v++) for (int u = -4; u <= 4; u += 2) { int i = Math.Clamp((int)n.y + v, 1, H - 9) * W + Math.Clamp((int)n.x + u, 1, W - 2); if (!float.IsInfinity(down[i]) && !float.IsInfinity(up[i])) return true; } return false; } if (In(a)) continue; foreach (var b in nodes) { if (b == a || b.room == "portal" || b == nodes[0]) continue; float d = (a.x - b.x) * (a.x - b.x) + (a.y - b.y) * (a.y - b.y) * 2; if (d < least && In(b)) (least, lost, had) = (d, a, b); } }
            if (lost == null) return goes && comes && share > .85f; Way(lost, had); Rest();
        }
        return false;
    }

    // ---- cell by cell
    bool[] goes;                                                     // the points where he fits: the grain of the rock never shuts them
    bool Clear_(int x, int y) { int gx = x / Point, gy = y / Point; for (int v = 0; v <= 4; v++) for (int u = -1; u <= 1; u++) { int X = gx + u, Y = gy - v; if (X < 0 || Y < 0 || X >= W || !goes[Y * W + X]) continue; if (Math.Abs(x - (X * Point + Point / 2)) <= 7 && y - Y * Point >= 2 && y - Y * Point < HisH * Point) return true; } return false; }
    byte[] soft; static readonly Core.Mat[] Stones = { Core.Mat.Rock, Core.Mat.Dirt, Core.Mat.Granite, Core.Mat.Obsidian };
    byte[] Soft { get { lock (rooms) { if (soft != null) return soft; goes = Fits(); var s = new byte[at.Length]; Each(0, H, y => { for (int x = 0; x < W; x++) { int n = 0, all = 0; for (int v = -1; v <= 1; v++) for (int u = -1; u <= 1; u++) { int X = x + u, Y = y + v, k = (u == 0 ? 2 : 1) * (v == 0 ? 2 : 1); all += k; if (at[Math.Clamp(Y, 0, H - 1) * W + Math.Clamp(X, 0, W - 1)] != 0) n += k; } s[y * W + x] = (byte)(255 * n / all); } }); return soft = s; } } }
    // a zone of the world as the grid takes it (see Cells.Put): the matter of its cells and then their shades. The edges of the caves are drawn here, with the grain of the rock; what is
    // built is straight
    public byte[] Detail(int zx, int zy)
    {
        const int N = Core.Cells.Zone, P = N / Point; var all = Level.Room(2 * N * N); Array.Clear(all, 0, N * N); var s = Soft; int X0 = zx * N, Y0 = zy * N;
        for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) all[N * N + y * N + x] = (byte)((X0 + x) * 374761393 + (Y0 + y) * 668265263 >> 13);
        for (int py = 0; py < P; py++) for (int px = 0; px < P; px++)
        {
            int gx = X0 / Point + px, gy = Y0 / Point + py, i = gy * W + gx; var is_ = (Is)at[i]; bool same = true; for (int v = -3; v <= 3 && same; v++) for (int u = -3; u <= 3; u++) { int X = gx + u, Y = gy + v; bool rock = at[Math.Clamp(Y, 0, H - 1) * W + Math.Clamp(X, 0, W - 1)] != 0; if (rock != (is_ != Is.Open)) { same = false; break; } }
            if (kept[i] || same) { if (is_ == Is.Open) continue; if (is_ != Is.Rock) { byte m = (byte)(is_ == Is.Hard ? Core.Mat.Steel : Core.Mat.Metal); for (int v = 0; v < Point; v++) for (int u = 0; u < Point; u++) all[(py * Point + v) * N + px * Point + u] = m; continue; } }
            for (int v = 0; v < Point; v++) for (int u = 0; u < Point; u++)
            {
                int x = X0 + px * Point + u, y = Y0 + py * Point + v; bool rock = same || kept[i];
                if (!rock)
                {
                    float wx = x + (Noise(x, y, 43, 10) - .5f) * 17, wy = y + (Noise(x, y, 43, 11) - .5f) * 17, fx = Math.Clamp((wx + .5f) / Point - .5f, 0, W - 1.001f), fy = Math.Clamp((wy + .5f) / Point - .5f, 0, H - 1.001f); int ax = (int)fx, ay = (int)fy, k = ay * W + ax; fx -= ax; fy -= ay;
                    float f = ((s[k] * (1 - fx) + s[k + 1] * fx) * (1 - fy) + (s[k + W] * (1 - fx) + s[k + W + 1] * fx) * fy) / 255; rock = f + (Noise(x, y, 15, 12) - .5f) * .34f + (Noise(x, y, 5, 13) - .5f) * .16f > .5f && !Clear_(x, y);
                }
                if (!rock) continue; int kx = x + (int)((Noise(x, y, 40, 14) - .5f) * 40), ky = y + (int)((Noise(x, y, 40, 15) - .5f) * 40); all[(py * Point + v) * N + px * Point + u] = (byte)Stones[KindAt(Math.Clamp(kx / Point, 0, W - 1), Math.Clamp(ky / Point, 0, H - 1))];
            }
        }
        return all;
    }

    // ---- to be looked at
    // half a point to a pixel would be as large as the map: a point to each. What he reaches is light; the three ways, in colours; and the windows, in faint lines
    public Texture2D Picture()
    {
        var t = new Texture2D(W, H); var fits = Fits(); var down = Reach(start, out _, fits); var up = Reach(portal, out _, fits); var near = new bool[at.Length]; for (int i = 0; i < fits.Length; i++) if (!float.IsInfinity(down[i]) && !float.IsInfinity(up[i])) for (int v = 0; v < HisH; v++) for (int u = -1; u <= 1; u++) near[i + v * W + u] = true;
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { int i = y * W + x; float deep = 1 - y / (float)H; var c = at[i] == (byte)Is.Open && y > top[x] ? new Color(.12f, .16f, .27f) : at[i] == (byte)Is.Open ? near[i] ? new Color(.86f - .25f * deep, .80f - .22f * deep, .70f - .05f * deep) : new Color(.75f, .35f, .3f) : at[i] == (byte)Is.Hard ? new Color(.75f, .2f, .25f) : at[i] == (byte)Is.Wall ? new Color(.35f, .38f, .46f) : new Color(.13f, .125f, .15f); if ((x % Screen_ == 0 || (H - 1 - y) % Row == 0) && c.r < .2f) c = new Color(.18f, .18f, .22f); t.SetPixel(x, y, c); }
        var hues = new[] { new Color(1, .55f, .2f), new Color(.35f, .75f, 1), new Color(.55f, .95f, .45f) }; for (int k = 0; k < ways.Count; k++) for (int n = 1; n < ways[k].Count; n++) { var (ax, ay) = ways[k][n - 1]; var (bx, by) = ways[k][n]; int far = Math.Max(1, Math.Max(Math.Abs(ax - bx), Math.Abs(ay - by))); for (int s = 0; s <= far; s++) if (s % 9 < 5) t.SetPixel(ax + (bx - ax) * s / far + k - 1, ay + (by - ay) * s / far, hues[k]); }
        void Spot((int x, int y) p, Color c) { for (int v = -7; v <= 7; v++) for (int u = -7; u <= 7; u++) if (u * u + v * v < 50) t.SetPixel(Math.Clamp(p.x + u, 0, W - 1), Math.Clamp(p.y + v, 0, H - 1), c); } Spot(start, new Color(.2f, .5f, 1)); Spot(portal, new Color(1, .2f, 1)); return t;
    }

    // with --maps: so many of them, from that seed on, as pictures, and what each is like in the log
    public static int Show(string folder, int seed, int many)
    {
        Directory.CreateDirectory(folder); for (int s = seed; s < seed + many; s++) { var c = System.Diagnostics.Stopwatch.StartNew(); var m = new Map(s); double took = c.Elapsed.TotalMilliseconds; int open = 0; foreach (byte b in m.at) if (b == 0) open++; File.WriteAllBytes(Path.Combine(folder, "mapa-" + s + ".png"), m.Picture().EncodeToPNG()); Program.Log("map " + s + ": " + took.ToString("0") + " ms, tried " + (m.tries + 1) + ", open " + (100f * open / m.at.Length).ToString("0") + "%, he gets to " + (100 * m.share).ToString("0.0") + "% of it, " + m.nodes.Count + " chambers, " + m.rooms.Count + " drawn by hand, ways " + string.Join(" ", m.ways.ConvertAll(w => w.Count.ToString()))); } return 0;
    }
}
