using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Core;
using Engine;
using Vector2 = Engine.Vector2;
using Vector3 = Engine.Vector3;

// The dark, his torch, and what he sees. Three things for each cell shown: how much of it he sees now (160 degrees about where he looks, stopped by what stands
// between, but for what comes round its edges), what light falls there (his torch, and what shines by itself: see Glow), and whether it is known. What he has seen
// is known, and so is what anything that shines has lit, whether he looked or not: it stays in view, dimmer and colder, and goes on moving there. Actors and what
// is shot are only seen in a straight line from his eyes; and within 90 cells of him all round, whichever way he looks. What is not known is black. Out on the ground of a level it is day: there he sees all, wherever he looks
public class Sight
{
    // All of it goes by squares of 2 x 2 cells: it is soft, and nobody can tell; it takes a quarter of the work, and of the memory. Where it says squares, it is not cells
    const int Rays = 1024, Far = 492, Near = 220, Halo = 45, Blur = 5, Row = Far + 1;              // rays to a full turn; how far they go, in squares: from corner to corner of the window; how far his torch does; how far he notices all that is about him, behind him too, without looking; how soft the edge of a shadow is, in rays
    const float About = .7f;                                             // how well he sees what is close to him and not before him
    const float Most = 2.6f;                                             // the strongest light: over 1 what it falls on is brighter than painted
    const MethodImplOptions Now = MethodImplOptions.AggressiveOptimization;      // made fast before it first runs, or the first seconds would crawl
    readonly int W, H, w, h; readonly bool[] actors; readonly List<int> put = new List<int>();
    public readonly byte[] known;                                        // of each square of the room, how well he has seen it at best
    readonly float[] raw = new float[Rays * (Far + 1)], open = new float[Rays * (Far + 1)], rawHim = new float[Rays * (Far + 1)], him = new float[Rays * (Far + 1)];
    // behind an edge he sees less and less: half at so many degrees into the shadow, and from there nothing within so many cells
    const float Round = 18, Fade = 5.5f, Faint = .12f; static readonly float[] halves = new float[257], fade = new float[257]; static readonly float cosRound = MathF.Cos(Round * MathF.PI / 180), sinRound = MathF.Sin(Round * MathF.PI / 180);
    const int Stands = 5;                                                // cells of the squares on its way, of what stands, from which it has gone into something, and not by a grain
    const float Free = 9;                                                // (of a ray that nothing has stopped yet: its edge is worked out if one beside it asks)
    struct Bent { public float x, y, c, s, t; public int stood; }       // the edge it comes round, the way from his eyes to it, what is left of it, and what has stood in its way
    readonly float[][] round = { new float[Rays * Row], new float[Rays * Row] }; readonly Bent[][] now = { new Bent[Rays], new Bent[Rays] }, then = { new Bent[Rays], new Bent[Rays] }; readonly int[] stop = new int[Rays], ends = new int[Rays], runs = new int[Rays]; Glow lights;
    readonly float[] cone = new float[Rays], beam = new float[Rays]; readonly bool[] cast = new bool[Rays];
    int ex = -9999, ey; Vector2 way = new Vector2(1, 0); float strength;

    static readonly float[] cos = new float[Rays], sin = new float[Rays], seesFar = new float[Far + 1], torchFar = new float[Far + 1], halo = new float[Halo + 1], learnt = new float[256];
    static readonly float[] light = new float[256], sight = new float[256];      // what a cell of a square lets through of each: 1, all; the four of them, as much as the two of them that are on the way
    // the angle and the distance of each cell about him, worked out once
    const int Wide = Far, Tall = Far; static readonly ushort[] angle = new ushort[(2 * Wide + 1) * (2 * Tall + 1)], reach = new ushort[(2 * Wide + 1) * (2 * Tall + 1)];
    // light goes in steps with a grain between them, as all else is drawn with pixels
    const int Fine = 1024; static readonly float[] steps = new float[16 * Fine]; static readonly int[] bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
    static readonly bool[] walls = new bool[256];                       // what stands in the way, and casts a shadow
    static float Ease(float a, float b, float v) { v = Mathf.Clamp01((v - a) / (b - a)); return v * v * (3 - 2 * v); }

    static Sight()
    {
        for (int a = 0; a < Rays; a++) (sin[a], cos[a]) = MathF.SinCos(a * 2 * MathF.PI / Rays);
        for (int r = 0; r <= Far; r++) { seesFar[r] = 1 - Ease(150, 215, r); torchFar[r] = Ease(1, 10, r) / (1 + MathF.Pow(r / 105f, 2.2f)) * (1 - Ease(150, Near, r)); if (r <= Halo) halo[r] = 1 - Ease(38, Halo + 1, r); }
        for (int k = 0; k < 256; k++) learnt[k] = Mathf.Clamp01((k / 255f - .02f) / .9f);
        for (int k = 0; k <= 256; k++) { halves[k] = MathF.Pow(.5f, MathF.Atan(k / 256f * MathF.Tan(Round * MathF.PI / 180)) * 180 / MathF.PI / Round); fade[k] = .5f * (1 - Ease(0, 1, k / 256f)); }
        for (int m = 0; m < 256; m++) { var kind = m < Core.Material.All.Length ? Core.Material.All[m].kind : Kind.Empty; bool stands = kind == Kind.Static || kind == Kind.Powder; light[m] = m == 0 || m == (int)Mat.Actor || kind == Kind.Energy ? 1 : m is (int)Mat.Glass or (int)Mat.Jade ? .97f : stands ? .91f : .985f; sight[m] = stands && m != (int)Mat.Glass && m != (int)Mat.Jade && m != (int)Mat.Actor ? .4f : light[m]; walls[m] = sight[m] < .5f; (light[m], sight[m]) = (MathF.Sqrt(light[m]), MathF.Sqrt(sight[m])); }
        // (on this thread alone: others would wait for this to end, and it for them)
        for (int y = 0; y <= 2 * Tall; y++) for (int x = 0; x <= 2 * Wide; x++) { int dx = x - Wide, dy = y - Tall, i = y * (2 * Wide + 1) + x; angle[i] = (ushort)((int)MathF.Round(MathF.Atan2(dy, dx) * Rays / (2 * MathF.PI)) & Rays - 1); reach[i] = (ushort)Math.Min(ushort.MaxValue, (int)MathF.Round(MathF.Sqrt(dx * dx + dy * dy))); }
        for (int b = 0; b < 16; b++) for (int i = 0; i < Fine; i++) steps[b * Fine + i] = MathF.Pow(Mathf.Min(1, MathF.Floor(MathF.Pow(i / (Fine - 1f), .6f) * 26 + b / 16f) / 26), 1 / .6f) * Most;
    }
    public Sight(int w, int h) { W = w; H = h; this.w = w + 1 >> 1; this.h = h + 1 >> 1; known = new byte[this.w * this.h]; actors = new bool[w * h]; }

    // one ray in sixteen, from his eyes to where something stops it, for whoever shows them
    public IEnumerable<(Vector2 from, Vector2 to)> Reaches() { for (int a = 0; a < Rays; a += 16) if (cone[a] > 0) { int far = Math.Min(stop[a], ends[a]); yield return (new Vector2(ex + .5f, ey + .5f), new Vector2(ex + .5f + cos[a] * far * 2, ey + .5f + sin[a] * far * 2)); } }

    // how lit a cell is by what shines, from the strongest of the three colours: 1, all he needs to see it however far
    static float Lit(float most) => Mathf.Clamp01((most - .06f) * 2.5f);
    // the day: all of it above the ground, and less and less from `Crust` cells under it to `Deep`, down the mouths of the caves too. `ground`: the height of each column of the window, none where there is no sky (see App.Fit)
    const int Crust = 30, Deep = 150; public static int[] ground; static int least;
    public static void Sun(int[] heights) { ground = heights; least = heights == null ? 0 : heights.Min(); }
    public static float Day(int x, int y) => ground == null || y <= least - Deep || (uint)x >= (uint)ground.Length ? 0 : 1 - Ease(Crust, Deep, ground[x] - y);
    // how much he sees now of an actor or a shot at a cell; far off only if it is lit, or if it `shines`. And whether he has been shown the place
    public float Seen(int x, int y, bool shines = false) => Mathf.Max(Day(x, y), Looks(x, y, shines));
    // the same, but not by day; and, unless `about`, only where he looks, not what he notices close to him
    public float Looks(int x, int y, bool shines = false, bool about = true)
    {
        int dx = (x >> 1) - (ex >> 1), dy = (y >> 1) - (ey >> 1); if (dx < -Wide || dx > Wide || dy < -Tall || dy > Tall) return 0; int i = (dy + Tall) * (2 * Wide + 1) + dx + Wide, a = angle[i], r = reach[i];
        if (r > ends[a]) return 0; float near = about && r <= Halo ? Ease(.03f, .3f, halo[r] * strength * him[a * Row + r]) : 0; if (cone[a] <= 0) return near;
        return Mathf.Max(near, Ease(.03f, .3f, cone[a] * him[a * Row + r] * (shines ? 1 : seesFar[r] >= 1 || lights == null ? seesFar[r] : Mathf.Max(seesFar[r], Lit(1.05f * Mathf.Sqrt(lights.Most(x, y)))))));
    }
    // the window on the level goes along (see Level): what is known goes with its places
    public void Slide(int dx, int dy) { Cells.Slide(known, (dy >> 1) * w + (dx >> 1)); ex -= dx; ey -= dy; }
    public const int Z = Cells.Zone / 2;                                 // squares to a side of a zone
    public byte[] Take(int x0, int y0) { byte[] all = null; for (int v = 0; v < Z; v++) { var row = known.AsSpan((y0 / 2 + v) * w + x0 / 2, Z); if (all == null) { if (row.IndexOfAnyExcept((byte)0) < 0) continue; all = new byte[Z * Z]; } row.CopyTo(all.AsSpan(v * Z)); } return all; }
    public void Put(int x0, int y0, byte[] all) { for (int v = 0; v < Z; v++) { var row = known.AsSpan((y0 / 2 + v) * w + x0 / 2, Z); if (all == null) row.Clear(); else all.AsSpan(v * Z, Z).CopyTo(row); } }
    // what was kept cell by cell, by a version before this one
    public static byte[] Halved(byte[] all, int wide, int high) { int w = wide + 1 >> 1; var to = new byte[w * (high + 1 >> 1)]; for (int i = 0; i < wide * high; i++) { int k = (i / wide >> 1) * w + (i % wide >> 1); to[k] = Math.Max(to[k], all[i]); } return to; }
    public float Known(int x, int y) => x < 0 || y < 0 || x >= W || y >= H ? 0 : Mathf.Max(Day(x, y), learnt[known[(y >> 1) * w + (x >> 1)]]);
    // what of it is drawn, with the same grain as the light
    public bool Shown(int x, int y, float much) => much * 16 > bayer[(y & 3) * 4 + (x & 3)] * .55f && much > 0;

    // where he looks. He turns his head rather than sweep it over his crown: from one side to the other the light goes out and in again
    public void Look(Vector2 to, bool alive, float dt) { way = Vector2.Lerp(way, to, 1 - MathF.Exp(-18 * dt)); strength = Mathf.MoveTowards(strength, alive ? 1 : 0, dt * (alive ? 8 : 1.5f)); }
    public void LookAtOnce(Vector2 to) { way = to; strength = 1; }

    // `from`, `to`, `low`, `top`: the columns and rows shown. The rays go to where what is shown ends, and as far as the torch does beyond
    public void Work(Cells grid, int x, int y, List<Bodies.Body> bodies, Glow glow, int from, int to, int low, int top)
    {
        ex = x; ey = y; lights = glow; foreach (int i in put) actors[i] = false; put.Clear();
        foreach (var b in bodies) if (b.Actor) foreach (var (cx, cy) in b.cells) { actors[cy * W + cx] = true; put.Add(cy * W + cx); }
        float gaze = MathF.Atan2(way.y, way.x) * 180 / MathF.PI, full = strength * Mathf.Min(1, way.magnitude * 1.05f);
        for (int a = 0; a < Rays; a++)
        {
            float off = MathF.Abs(a * 360f / Rays - gaze); off %= 360; if (off > 180) off = 360 - off;
            cone[a] = full * (off < 38 ? 1 : off < 66 ? Mathf.Lerp(1, .6f, Ease(38, 66, off)) : .6f * (1 - Ease(66, 81, off)));
            beam[a] = full * ((1 - Ease(14, 34, off)) * .75f + (1 - Ease(24, 54, off)) * .4f); cast[a] = off < 81 + (Blur + 1) * 360f / Rays;
            float side = cos[a] > .0001f ? (to - ex) * .5f / cos[a] : cos[a] < -.0001f ? (from - ex) * .5f / cos[a] : Far, up = sin[a] > .0001f ? (top - ey) * .5f / sin[a] : sin[a] < -.0001f ? (low - ey) * .5f / sin[a] : Far;
            ends[a] = cast[a] ? (int)Mathf.Clamp(Mathf.Min(side, up) + 3, Near, Far) : Halo;
        }
        // (each as far as those about it, that it is evened out with)
        for (int a = 0; a < Rays; a++) { int far = ends[a]; if (cast[a]) for (int k = 1; k <= Blur + 1; k++) far = Math.Max(far, Math.Max(ends[a - k & Rays - 1], ends[a + k & Rays - 1])); runs[a] = far; }
        byte[] mat = grid.mat;
        Crew.For(0, 64, [MethodImpl(Now)] (part) =>
        {
            for (int a = part * Rays / 64; a < (part + 1) * Rays / 64; a++)
            {
                int last = runs[a], at = a * Row, r = 0, stood = 0; stop[a] = Row; float t = 1, h = 1, fx = (ex + .5f) * .5f, fy = (ey + .5f) * .5f, sx = cos[a], sy = sin[a];
                for (; r <= last; r++)
                {
                    raw[at + r] = t; rawHim[at + r] = h; int u = (int)(fx + sx * r), v = (int)(fy + sy * r); if (u < 0 || v < 0 || 2 * u + 1 >= W || 2 * v + 1 >= H) { r++; break; }
                    int i = 2 * (v * W + u);
                    // (past what stands there is no light, however thin it is; a grain or two in the air do not count)
                    if (mat[i] == 0 && mat[i + 1] == 0 && mat[i + W] == 0 && mat[i + W + 1] == 0) { if (stood < Stands) continue; t = Mathf.Min(.5f, t * .64f); h *= .25f; if (t < .004f) { r++; break; } continue; }
                    int was = stood; for (int k = 0; k < 4; k++) { int j = i + (k & 1) + (k >> 1) * W; byte m = mat[j]; if (m == 0) continue; t *= light[m]; if (actors[j]) continue; h *= sight[m]; if (walls[m]) stood++; }
                    if (was < Stands && stood >= Stands) stop[a] = r; if (t < .004f) { r++; break; }
                }
                if (r <= last) { Array.Clear(raw, at + r, last + 1 - r); Array.Clear(rawHim, at + r, last + 1 - r); }
            }
        });
        // (one task for what bends each way)
        int first = 0; while (first < Rays && !(cast[first] && !cast[first - 1 & Rays - 1])) first++;
        if (first < Rays && full > 0) { int many = 0; while (many < Rays && cast[first + many & Rays - 1]) many++; Crew.For(0, 2, side => Bend(grid, side, first, many)); }
        Crew.For(0, 32, [MethodImpl(Now)] (part) =>
        {
            int wide = Vector<float>.Count;
            for (int a = part * Rays / 32; a < (part + 1) * Rays / 32; a++) if (cast[a] && full > 0) { int i = a * Row, end = i + runs[a] + 1; for (; i + wide <= end; i += wide) Vector.Max(new Vector<float>(raw, i), Vector.Max(new Vector<float>(round[0], i), new Vector<float>(round[1], i))).CopyTo(raw, i); for (; i < end; i++) raw[i] = Mathf.Max(raw[i], Mathf.Max(round[0][i], round[1][i])); }
        });
        // the edges of the shadows: each ray with those about it
        Crew.For(0, 32, [MethodImpl(Now)] (part) =>
        {
            int wide = Vector<float>.Count; var by = new Vector<float>(1f / (2 * Blur + 1)); var faint = new Vector<float>(Faint); var over = new Vector<float>(1 / (1 - Faint));
            for (int a = part * Rays / 32; a < (part + 1) * Rays / 32; a++)
            {
                if (cone[a] <= 0) { Array.Copy(raw, a * Row, open, a * Row, Halo + 1); Array.Copy(rawHim, a * Row, him, a * Row, Halo + 1); continue; }
                int to = a * Row, last = ends[a]; Span<int> about = stackalloc int[2 * Blur + 1]; for (int k = 0; k < about.Length; k++) about[k] = (a + k - Blur & Rays - 1) * Row;
                // (what comes through a thick wall is nothing)
                int r = 0; for (; r + wide <= last + 1; r += wide)
                {
                    var one = Vector<float>.Zero; var two = Vector<float>.Zero; foreach (int from in about) { one += new Vector<float>(raw, from + r); two += new Vector<float>(rawHim, from + r); }
                    (Vector.Max(Vector<float>.Zero, one * by - faint) * over).CopyTo(open, to + r); (two * by).CopyTo(him, to + r);
                }
                for (; r <= last; r++) { float one = 0, two = 0; foreach (int from in about) { one += raw[from + r]; two += rawHim[from + r]; } open[to + r] = Mathf.Max(0, one / (2 * Blur + 1) - Faint) * (1 / (1 - Faint)); him[to + r] = two / (2 * Blur + 1); }
            }
        });
    }

    // what comes round the edges of what stands, into its shadow: ring by ring outwards, each ray takes the edge of the one beside it, or goes on with its own.
    // One ray in two, as it is all soft: more than a hundred and sixty cells off, a wall two cells thick may let some of it by
    [MethodImpl(Now)] void Bend(Cells grid, int side, int first, int many)
    {
        byte[] mat = grid.mat; Bent[] old = now[side], next = then[side]; float[] into = round[side]; int by = side == 0 ? -1 : 1;
        float mx = (ex + .5f) * .5f, my = (ey + .5f) * .5f; int most = 0; for (int k = 0; k < many; k++) { int a = first + k & Rays - 1; Array.Clear(into, a * Row, runs[a] + 1); most = Math.Max(most, runs[a]); } many /= 2; Array.Clear(old, 0, many);
        for (int r = 1; r <= most; r++)
        {
            int wide = Math.Min(30, (int)(1.3f * Rays / (4 * MathF.PI * r)) + 1);      // in rays, how far it can turn in a step
            for (int k = 0; k < many; k++)
            {
                int a = first + 2 * k & Rays - 1; if (r > runs[a]) { next[k].t = 0; continue; } if (r < stop[a]) { next[k].t = Free; continue; }
                float x = mx + cos[a] * r, y = my + sin[a] * r;
                float best = 0; int from = -1;
                for (int j = 0; j < 3; j++)
                {
                    if (j == 1 && best > .01f && (r + k & 3) != 0) break;      // (one that goes on well with its own looks beside it now and then)
                    int o = j == 0 ? k : k + by * (j == 1 ? 1 : wide); if (o < 0 || o >= many) continue; ref var b = ref old[o]; if (b.t < .02f) continue;
                    if (b.t == Free) { int e = first + 2 * o & Rays - 1; b = new Bent { x = mx + cos[e] * (r - 1), y = my + sin[e] * (r - 1), c = cos[e], s = sin[e], t = raw[e * Row + r - 1] }; }
                    float dx = x - b.x, dy = y - b.y, on = dx * b.c + dy * b.s, off = by * (dx * b.s - dy * b.c), past = off * cosRound - on * sinRound;
                    float much = past >= Fade ? 0 : past > 0 ? fade[(int)(past * (256 / Fade))] : off <= 0 ? 1 : halves[Math.Min(256, (int)(off * cosRound / (on * sinRound) * 256))]; much *= b.t; if (much > best) { best = much; from = o; }
                }
                if (best < .01f) { next[k].t = 0; continue; }
                next[k] = old[from]; ref var n = ref next[k]; int u = (int)x, v = (int)y; if (x < 0 || y < 0 || 2 * u + 1 >= W || 2 * v + 1 >= H) { n.t = 0; continue; }
                int i = 2 * (v * W + u); into[a * Row + r] = into[(a + 1 & Rays - 1) * Row + r] = Faint + (1 - Faint) * best;
                if (mat[i] == 0 && mat[i + 1] == 0 && mat[i + W] == 0 && mat[i + W + 1] == 0) { if (n.stood >= Stands) n.t = Mathf.Min(.5f, n.t * .64f); continue; }
                for (int j = 0; j < 4; j++) { int c = i + (j & 1) + (j >> 1) * W; byte m = mat[c]; if (m == 0) continue; n.t *= light[m]; if (walls[m] && !actors[c]) n.stood++; }
            }
            (old, next) = (next, old);
        }
    }

    // (what is very bright is held back: nothing here is to dazzle)
    static byte Soft(float v) => (byte)Mathf.Min(255, v < 150 ? v : 150 + (v - 150) * .5f);

    // what he sees of a cell and what his torch lights there, by the ray it is on; and how well that shows him the place. `lit`: how lit it is by what shines
    [MethodImpl(MethodImplOptions.AggressiveInlining)] float Learns(int cell, float lit, out float see, out float torch)
    {
        int a = angle[cell], r = reach[cell]; float k = see = torch = 0;
        if (r <= ends[a] && cone[a] > 0) { float free = open[a * Row + r]; see = free * cone[a] * Mathf.Max(seesFar[r], lit); torch = free * beam[a] * torchFar[r]; k = Mathf.Max(see, torch); }
        if (r <= Halo) { float near = halo[r] * strength * Mathf.Max(0, open[a * Row + r] - (cone[a] > 0 ? 0 : .12f)); k = Mathf.Max(k, near); see = Mathf.Max(see, near * About); }
        return Mathf.Min(1, Mathf.Max(k, lit));      // (what shines shows the place by itself)
    }

    // `turn` of `turns`: only one row in so many, each time others, that learn as much faster. The same out of the picture, from (x0, y0) to (x1, y1): there it is only learnt, in stretches of a row, those with no light and out of his torch's reach passed over
    public void Learn(Glow glow, int x0, int y0, int x1, int y1, int from, int to, int low, int top, int turn = 0, int turns = 1)
    {
        x0 >>= 1; y0 >>= 1; x1 = Math.Min(w, x1 + 1 >> 1); y1 = Math.Min(h, y1 + 1 >> 1); from >>= 1; low >>= 1; to = to + 1 >> 1; top = top + 1 >> 1; int ex = this.ex >> 1, ey = this.ey >> 1;
        int fast = 28 * turns; Crew.For(0, (y1 - y0 + turns - 1) / turns, [MethodImpl(Now)] (line) =>
        {
            int y = y0 + line * turns + (turn + y0 * (turns - 1)) % turns; if (y >= y1) return; const int Some = 32;
            Span<Vector3> lamps = stackalloc Vector3[Some]; int dy = y - ey, table = (dy + Tall) * (2 * Wide + 1) + Wide - ex; bool level = dy >= -Near && dy <= Near;
            for (int x = x0; x < x1; x += Some)
            {
                if (x >= from && x + Some <= to && y >= low && y < top) continue;      // (one that is partly in the picture learns the same there)
                int end = Math.Min(Some, x1 - x); bool near = level && x + end > ex - Near && x < ex + Near, lit = glow.Any(2 * x, 2 * (x + end), 2 * y) && glow.Row(lamps.Slice(0, end), 2 * y, 2 * x, 2); if (!near && !lit) continue;
                for (int j = 0, i = y * w + x; j < end; j++, i++)
                {
                    int was = known[i]; if (was == 255) continue; float by = 0; if (lit) { var c = lamps[j]; by = Lit(Mathf.Max(c.x, Mathf.Max(c.y, c.z))); }
                    int dx = x + j - ex, now = (int)(255 * (level && dx >= -Near && dx <= Near ? Learns(table + x + j, by, out _, out _) : by)); if (now > was) known[i] = (byte)Math.Min(now, was + fast);
                }
            }
        });
    }

    // What is laid over the picture, between two columns and two rows (even ones), told by squares, `across` to a row: how much he sees, what his torch lights, how near it is and how well it is known.
    // What he sees is learnt on the way, little by little, so that it comes out of the black. Who lays it is the card (art/shaders/room.hlsl), or Lay
    public void Mask(Glow glow, int from, int to, int low, int top, Color32[] mask, int across)
    {
        int feet = ey - 9, ex_ = ex >> 1, ey_ = ey >> 1; from >>= 1; low >>= 1; to = Math.Min(w, to + 1 >> 1); top = Math.Min(h, top + 1 >> 1);
        Crew.For(low, top, [MethodImpl(Now)] (y) =>
        {
            Span<Vector3> lamps = stackalloc Vector3[to - from]; bool lit = glow.Row(lamps, 2 * y, 2 * from, 2); int dy = y - ey_, i = y * w + from, at = (y - low) * across, table = (dy + Tall) * (2 * Wide + 1) + Wide - ex_, off = 2 * y - feet; bool level = dy >= -Tall && dy <= Tall, about = off >= -40 && off <= 40, sun = ground != null && 2 * y > least - Deep;
            for (int x = from; x < to; x++, i++, at++)
            {
                int dx = x - ex_; float see = 0, torch = 0, near = 0, k, most = 0; if (lit) { var c = lamps[x - from]; most = Mathf.Max(c.x, Mathf.Max(c.y, c.z)); }
                if (level && dx >= -Wide && dx <= Wide)
                {
                    k = Learns(table + x, Lit(most), out see, out torch);
                    if (about && dx >= -20 && dx <= 20) near = strength * (1 - Ease(6, 40, MathF.Sqrt(4 * dx * dx + off * off)));
                }
                else k = Lit(most);
                int was = known[i], now = (int)(k * 255); if (now > was) known[i] = (byte)(was = Math.Min(now, was + 28));
                float seen = learnt[was]; if (sun) { float day = Day(2 * x, 2 * y); seen = Mathf.Max(seen, day); see = Mathf.Max(see, day); near = Mathf.Max(near, .6f * day); torch *= 1 - day; }
                mask[at] = new Color32((byte)(see * 255 + .5f), (byte)(Mathf.Min(1, torch / 1.2f) * 255 + .5f), (byte)(near * 255 + .5f), (byte)(seen * 255 + .5f));
            }
        });
    }

    // where there is nothing, or an actor, 0; for the card
    public void Airs(Cells grid, int from, int to, int low, int top, byte[] into, int across)
    {
        for (int y = low; y < top; y++) grid.mat.AsSpan(y * W + from, to - from).CopyTo(into.AsSpan((y - low) * across)); foreach (int i in put) { int x = i % W, y = i / W; if (x >= from && x < to && y >= low && y < top) into[(y - low) * across + x - from] = 0; }
    }

    // the dark over the picture, by what Mask says, where there is no card to do it
    public void Lay(Canvas pixels, Cells grid, Glow glow, int from, int to, int low, int top, Color32[] mask, int across)
    {
        byte[] mat = grid.mat; float scale = (Fine - 1) / Most; int drift = Time.frameCount >> 4, wide = to - from + 1 >> 1, high = top - low + 1 >> 1;
        Crew.For(low, top, [MethodImpl(Now)] (y) =>
        {
            Span<Vector3> lamps = stackalloc Vector3[to - from]; bool lit = glow.Row(lamps, y, from); int i = y * W + from; float up = Mathf.Clamp((y - low + .5f) * .5f - .5f, 0, high - 1); int b = Math.Min((int)up, Math.Max(0, high - 2)); up -= b; b *= across; int over = high > 1 ? across : 0;
            for (int x = from; x < to; x++, i++)
            {
                float along = Mathf.Clamp((x - from + .5f) * .5f - .5f, 0, wide - 1); int a = Math.Min((int)along, Math.Max(0, wide - 2)); along -= a; a += b; int next = wide > 1 ? 1 : 0; ref var p = ref mask[a]; ref var q = ref mask[a + next]; ref var s = ref mask[a + over]; ref var t = ref mask[a + over + next];
                float A = (1 - along) * (1 - up) / 255, B = along * (1 - up) / 255, C = (1 - along) * up / 255, D = along * up / 255, see = p.r * A + q.r * B + s.r * C + t.r * D, torch = 1.2f * (p.g * A + q.g * B + s.g * C + t.g * D), near = p.b * A + q.b * B + s.b * C + t.b * D, seen = p.a * A + q.a * B + s.a * C + t.a * D;
                if (seen < .002f && see < .004f && near < .002f) { pixels[i] = new Color32(0, 0, 0, 255); continue; }
                Vector3 lamp = lit ? lamps[x - from] : default; float most = lit ? Mathf.Max(lamp.x, Mathf.Max(lamp.y, lamp.z)) : 0;
                int grain = bayer[(y & 3) * 4 + (x & 3)] * Fine; float Of(float v) => steps[grain + Math.Min(Fine - 1, (int)(v * scale))];
                bool air = mat[i] == 0 || actors[i]; float plain = Of(Mathf.Max(.6f * seen, .82f * see) + .3f * near); torch = torch > 0 ? Of(torch * (air ? 1.35f : 2.3f)) : 0;
                float red = plain * .82f + torch * 1.06f, green = plain * .95f + torch, blue = plain * 1.12f + torch * .86f;
                if (most > .01f) { float by = (.75f + .25f * Mathf.Min(1, see * 2)) * seen; red += Of(lamp.x) * by; green += Of(lamp.y) * by; blue += Of(lamp.z) * by; }
                var c = pixels[i]; float grey = c.r * .3f + c.g * .5f + c.b * .2f, whole = .45f + .55f * Mathf.Min(1, see * 2.2f + torch + near + most * 2.4f), rest = grey * (1 - whole);
                red *= c.r * whole + rest * .8f; green *= c.g * whole + rest * .94f; blue *= c.b * whole + rest * 1.12f;
                // the dust in the beam, that sinks slowly
                if (air && torch > .02f) { float dust = torch * 9; if (((uint)(x * 374761393 + (y + drift) * 668265263) * 1274126177u >> 16) > 65350) dust += torch * 75; red += dust; green += dust * .95f; blue += dust * .8f; }
                pixels[i] = new Color32(Soft(red), Soft(green), Soft(blue), 255);
            }
        });
    }
}
