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
// is shot are only seen in a straight line from his eyes. What is not known is black. Out on the ground of a level it is day: there he sees all, wherever he looks
public class Sight
{
    const int Rays = 2048, Far = 984, Near = 440, Halo = 45, Blur = 10, Row = Far + 1;              // rays to a full turn; how far they go, in cells: from corner to corner of the window; how far his torch does; how far he knows his way about him without looking; how soft the edge of a shadow is, in rays
    const float Most = 2.6f;                                             // the strongest light: over 1 what it falls on is brighter than painted
    const MethodImplOptions Now = MethodImplOptions.AggressiveOptimization;      // made fast before it first runs, or the first seconds would crawl
    readonly int W, H; readonly bool[] actors; readonly List<int> put = new List<int>();
    public readonly byte[] known;                                        // of each cell of the room, how well he has seen it at best
    readonly float[] raw = new float[Rays * (Far + 1)], open = new float[Rays * (Far + 1)], rawHim = new float[Rays * (Far + 1)], him = new float[Rays * (Far + 1)];
    // behind an edge he sees less and less: half at so many degrees into the shadow, and from there nothing within so many cells
    const float Round = 18, Fade = 11, Faint = .12f; static readonly float[] halves = new float[257], fade = new float[257]; static readonly float cosRound = MathF.Cos(Round * MathF.PI / 180), sinRound = MathF.Sin(Round * MathF.PI / 180);
    const float Free = 9;                                                // (of a ray that nothing has stopped yet: its edge is worked out if one beside it asks)
    struct Bent { public float x, y, c, s, t; public int stood; }       // the edge it comes round, the way from his eyes to it, what is left of it, and what has stood in its way
    readonly float[][] round = { new float[Rays * Row], new float[Rays * Row] }; readonly Bent[][] now = { new Bent[Rays], new Bent[Rays] }, then = { new Bent[Rays], new Bent[Rays] }; readonly int[] stop = new int[Rays], ends = new int[Rays], runs = new int[Rays]; Glow lights;
    readonly float[] cone = new float[Rays], beam = new float[Rays]; readonly bool[] cast = new bool[Rays];
    int ex = -9999, ey; Vector2 way = new Vector2(1, 0); float strength;

    static readonly float[] cos = new float[Rays], sin = new float[Rays], seesFar = new float[Far + 1], torchFar = new float[Far + 1], halo = new float[Halo + 1], learnt = new float[256];
    static readonly float[] light = new float[256], sight = new float[256];      // what a cell lets through of each: 1, all
    // the angle and the distance of each cell about him, worked out once
    const int Wide = Far, Tall = Far; static readonly ushort[] angle = new ushort[(2 * Wide + 1) * (2 * Tall + 1)], reach = new ushort[(2 * Wide + 1) * (2 * Tall + 1)];
    // light goes in steps with a grain between them, as all else is drawn with pixels
    const int Fine = 1024; static readonly float[] steps = new float[16 * Fine]; static readonly int[] bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
    static float Ease(float a, float b, float v) { v = Mathf.Clamp01((v - a) / (b - a)); return v * v * (3 - 2 * v); }

    static Sight()
    {
        for (int a = 0; a < Rays; a++) (sin[a], cos[a]) = MathF.SinCos(a * 2 * MathF.PI / Rays);
        for (int r = 0; r <= Far; r++) { seesFar[r] = 1 - Ease(300, 430, r); torchFar[r] = Ease(2, 20, r) / (1 + MathF.Pow(r / 210f, 2.2f)) * (1 - Ease(300, Near, r)); if (r <= Halo) halo[r] = 1 - Ease(20, Halo, r); }
        for (int k = 0; k < 256; k++) learnt[k] = Mathf.Clamp01((k / 255f - .02f) / .9f);
        for (int k = 0; k <= 256; k++) { halves[k] = MathF.Pow(.5f, MathF.Atan(k / 256f * MathF.Tan(Round * MathF.PI / 180)) * 180 / MathF.PI / Round); fade[k] = .5f * (1 - Ease(0, 1, k / 256f)); }
        for (int m = 0; m < 256; m++) { var kind = m < Core.Material.All.Length ? Core.Material.All[m].kind : Kind.Empty; bool stands = kind == Kind.Static || kind == Kind.Powder; light[m] = m == 0 || m == (int)Mat.Actor || kind == Kind.Energy ? 1 : m == (int)Mat.Glass ? .97f : stands ? .91f : .985f; sight[m] = stands && m != (int)Mat.Glass && m != (int)Mat.Actor ? .4f : light[m]; }
        // (on this thread alone: others would wait for this to end, and it for them)
        for (int y = 0; y <= 2 * Tall; y++) for (int x = 0; x <= 2 * Wide; x++) { int dx = x - Wide, dy = y - Tall, i = y * (2 * Wide + 1) + x; angle[i] = (ushort)((int)MathF.Round(MathF.Atan2(dy, dx) * Rays / (2 * MathF.PI)) & Rays - 1); reach[i] = (ushort)Math.Min(ushort.MaxValue, (int)MathF.Round(MathF.Sqrt(dx * dx + dy * dy))); }
        for (int b = 0; b < 16; b++) for (int i = 0; i < Fine; i++) steps[b * Fine + i] = MathF.Pow(Mathf.Min(1, MathF.Floor(MathF.Pow(i / (Fine - 1f), .6f) * 26 + b / 16f) / 26), 1 / .6f) * Most;
    }
    public Sight(int w, int h) { W = w; H = h; known = new byte[w * h]; actors = new bool[w * h]; }

    // one ray in sixteen, from his eyes to where something stops it, for whoever shows them
    public IEnumerable<(Vector2 from, Vector2 to)> Reaches() { for (int a = 0; a < Rays; a += 16) if (cone[a] > 0) { int far = Math.Min(stop[a], ends[a]); yield return (new Vector2(ex + .5f, ey + .5f), new Vector2(ex + .5f + cos[a] * far, ey + .5f + sin[a] * far)); } }

    // how lit a cell is by what shines, from the strongest of the three colours: 1, all he needs to see it however far
    static float Lit(float most) => Mathf.Clamp01((most - .06f) * 2.5f);
    // the day: all of it above the ground, and less and less from `Crust` cells under it to `Deep`, down the mouths of the caves too. `ground`: the height of each column of the window, none where there is no sky (see App.Fit)
    const int Crust = 30, Deep = 150; public static int[] ground; static int least;
    public static void Sun(int[] heights) { ground = heights; least = heights == null ? 0 : heights.Min(); }
    public static float Day(int x, int y) => ground == null || y <= least - Deep || (uint)x >= (uint)ground.Length ? 0 : 1 - Ease(Crust, Deep, ground[x] - y);
    // how much he sees now of an actor or a shot at a cell; far off only if it is lit, or if it `shines`. And whether he has been shown the place
    public float Seen(int x, int y, bool shines = false) => Mathf.Max(Day(x, y), Looks(x, y, shines));
    // the same, but only where he looks
    public float Looks(int x, int y, bool shines = false)
    {
        int dx = x - ex, dy = y - ey; if (dx < -Wide || dx > Wide || dy < -Tall || dy > Tall) return 0; int i = (dy + Tall) * (2 * Wide + 1) + dx + Wide, a = angle[i], r = reach[i];
        if (r > ends[a] || cone[a] <= 0) return 0;
        return Ease(.03f, .3f, cone[a] * him[a * Row + r] * (shines ? 1 : seesFar[r] >= 1 || lights == null ? seesFar[r] : Mathf.Max(seesFar[r], Lit(1.05f * Mathf.Sqrt(lights.Most(x, y))))));
    }
    // the window on the level goes along (see Level): what is known goes with its places
    public void Slide(int dx, int dy) { Cells.Slide(known, dy * W + dx); ex -= dx; ey -= dy; }
    public byte[] Take(int x0, int y0) { const int Z = Cells.Zone; byte[] all = null; for (int v = 0; v < Z; v++) { var row = known.AsSpan((y0 + v) * W + x0, Z); if (all == null) { if (row.IndexOfAnyExcept((byte)0) < 0) continue; all = new byte[Z * Z]; } row.CopyTo(all.AsSpan(v * Z)); } return all; }
    public void Put(int x0, int y0, byte[] all) { const int Z = Cells.Zone; for (int v = 0; v < Z; v++) { var row = known.AsSpan((y0 + v) * W + x0, Z); if (all == null) row.Clear(); else all.AsSpan(v * Z, Z).CopyTo(row); } }
    public float Known(int x, int y) => x < 0 || y < 0 || x >= W || y >= H ? 0 : Mathf.Max(Day(x, y), learnt[known[y * W + x]]);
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
            float side = cos[a] > .0001f ? (to - ex) / cos[a] : cos[a] < -.0001f ? (from - ex) / cos[a] : Far, up = sin[a] > .0001f ? (top - ey) / sin[a] : sin[a] < -.0001f ? (low - ey) / sin[a] : Far;
            ends[a] = cast[a] ? (int)Mathf.Clamp(Mathf.Min(side, up) + 3, Near, Far) : Halo;
        }
        // (each as far as those about it, that it is evened out with)
        for (int a = 0; a < Rays; a++) { int far = ends[a]; if (cast[a]) for (int k = 1; k <= Blur + 1; k++) far = Math.Max(far, Math.Max(ends[a - k & Rays - 1], ends[a + k & Rays - 1])); runs[a] = far; }
        byte[] mat = grid.mat;
        Parallel.For(0, 64, [MethodImpl(Now)] (part) =>
        {
            for (int a = part * Rays / 64; a < (part + 1) * Rays / 64; a++)
            {
                int last = runs[a], at = a * Row, r = 0, stood = 0; stop[a] = Row; float t = 1, h = 1, fx = ex + .5f, fy = ey + .5f, sx = cos[a], sy = sin[a];
                for (; r <= last; r++)
                {
                    raw[at + r] = t; rawHim[at + r] = h; int u = (int)(fx + sx * r), v = (int)(fy + sy * r); if (u < 0 || v < 0 || u >= W || v >= H) { r++; break; }
                    int i = v * W + u; byte m = mat[i];
                    // (past what stands there is no light, however thin it is; a grain or two in the air do not count)
                    if (m == 0) { if (stood < 3) continue; t = Mathf.Min(.5f, t * .8f); h *= .5f; if (t < .004f) { r++; break; } continue; }
                    t *= light[m]; if (sight[m] < .5f && !actors[i] && ++stood == 3) stop[a] = r; if (!actors[i]) h *= sight[m]; if (t < .004f) { r++; break; }
                }
                if (r <= last) { Array.Clear(raw, at + r, last + 1 - r); Array.Clear(rawHim, at + r, last + 1 - r); }
            }
        });
        // (one task for what bends each way)
        int first = 0; while (first < Rays && !(cast[first] && !cast[first - 1 & Rays - 1])) first++;
        if (first < Rays && full > 0) { int many = 0; while (many < Rays && cast[first + many & Rays - 1]) many++; Parallel.For(0, 2, side => Bend(grid, side, first, many)); }
        Parallel.For(0, 32, [MethodImpl(Now)] (part) =>
        {
            int wide = Vector<float>.Count;
            for (int a = part * Rays / 32; a < (part + 1) * Rays / 32; a++) if (cast[a] && full > 0) { int i = a * Row, end = i + runs[a] + 1; for (; i + wide <= end; i += wide) Vector.Max(new Vector<float>(raw, i), Vector.Max(new Vector<float>(round[0], i), new Vector<float>(round[1], i))).CopyTo(raw, i); for (; i < end; i++) raw[i] = Mathf.Max(raw[i], Mathf.Max(round[0][i], round[1][i])); }
        });
        // the edges of the shadows: each ray with those about it. The first of each part is added up, and the others take one in and let one go
        Parallel.For(0, 32, [MethodImpl(Now)] (part) =>
        {
            Span<float> one = stackalloc float[Row], two = stackalloc float[Row]; bool begun = false; int wide = Vector<float>.Count, long_ = 0; for (int a = part * Rays / 32; a < (part + 1) * Rays / 32; a++) long_ = Math.Max(long_, runs[a] + 1);
            for (int a = part * Rays / 32; a < (part + 1) * Rays / 32; a++)
            {
                if (cone[a] <= 0) { begun = false; Array.Copy(raw, a * Row, open, a * Row, Halo + 1); continue; }
                if (!begun) { begun = true; one.Clear(); two.Clear(); for (int k = -Blur; k <= Blur; k++) { int from = (a + k & Rays - 1) * Row; for (int r = 0; r < long_; r++) { one[r] += raw[from + r]; two[r] += rawHim[from + r]; } } }
                else
                {
                    int into = (a + Blur & Rays - 1) * Row, gone = (a - Blur - 1 & Rays - 1) * Row, r = 0;
                    for (; r + wide <= long_; r += wide) { (new Vector<float>(one.Slice(r)) + new Vector<float>(raw, into + r) - new Vector<float>(raw, gone + r)).CopyTo(one.Slice(r)); (new Vector<float>(two.Slice(r)) + new Vector<float>(rawHim, into + r) - new Vector<float>(rawHim, gone + r)).CopyTo(two.Slice(r)); }
                    for (; r < long_; r++) { one[r] += raw[into + r] - raw[gone + r]; two[r] += rawHim[into + r] - rawHim[gone + r]; }
                }
                // (what comes through a thick wall is nothing)
                int to = a * Row; for (int r = 0; r <= ends[a]; r++) { open[to + r] = Mathf.Max(0, one[r] * (1f / (2 * Blur + 1)) - Faint) * (1 / (1 - Faint)); him[to + r] = two[r] * (1f / (2 * Blur + 1)); }
            }
        });
    }

    // what comes round the edges of what stands, into its shadow: ring by ring outwards, each ray takes the edge of the one beside it, or goes on with its own.
    // One ray in two, as it is all soft: more than a hundred and sixty cells off, a wall one cell thick may let some of it by
    [MethodImpl(Now)] void Bend(Cells grid, int side, int first, int many)
    {
        byte[] mat = grid.mat; Bent[] old = now[side], next = then[side]; float[] into = round[side]; int by = side == 0 ? -1 : 1;
        int most = 0; for (int k = 0; k < many; k++) { int a = first + k & Rays - 1; Array.Clear(into, a * Row, runs[a] + 1); most = Math.Max(most, runs[a]); } many /= 2; Array.Clear(old, 0, many);
        for (int r = 1; r <= most; r++)
        {
            int wide = Math.Min(30, (int)(1.3f * Rays / (4 * MathF.PI * r)) + 1);      // in rays, how far it can turn in a step
            for (int k = 0; k < many; k++)
            {
                int a = first + 2 * k & Rays - 1; if (r > runs[a]) { next[k].t = 0; continue; } if (r < stop[a]) { next[k].t = Free; continue; }
                float x = ex + .5f + cos[a] * r, y = ey + .5f + sin[a] * r;
                float best = 0; int from = -1;
                for (int j = 0; j < 3; j++)
                {
                    if (j == 1 && best > .01f && (r + k & 3) != 0) break;      // (one that goes on well with its own looks beside it now and then)
                    int o = j == 0 ? k : k + by * (j == 1 ? 1 : wide); if (o < 0 || o >= many) continue; ref var b = ref old[o]; if (b.t < .02f) continue;
                    if (b.t == Free) { int e = first + 2 * o & Rays - 1; b = new Bent { x = ex + .5f + cos[e] * (r - 1), y = ey + .5f + sin[e] * (r - 1), c = cos[e], s = sin[e], t = raw[e * Row + r - 1] }; }
                    float dx = x - b.x, dy = y - b.y, on = dx * b.c + dy * b.s, off = by * (dx * b.s - dy * b.c), past = off * cosRound - on * sinRound;
                    float much = past >= Fade ? 0 : past > 0 ? fade[(int)(past * (256 / Fade))] : off <= 0 ? 1 : halves[Math.Min(256, (int)(off * cosRound / (on * sinRound) * 256))]; much *= b.t; if (much > best) { best = much; from = o; }
                }
                if (best < .01f) { next[k].t = 0; continue; }
                next[k] = old[from]; ref var n = ref next[k]; int u = (int)x, v = (int)y; if (x < 0 || y < 0 || u >= W || v >= H) { n.t = 0; continue; }
                int i = v * W + u; byte m = mat[i]; into[a * Row + r] = into[(a + 1 & Rays - 1) * Row + r] = Faint + (1 - Faint) * best;
                if (m == 0) { if (n.stood >= 3) n.t = Mathf.Min(.5f, n.t * .8f); } else { n.t *= light[m]; if (sight[m] < .5f && !actors[i]) n.stood++; }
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
        if (r <= Halo) k = Mathf.Max(k, halo[r] * strength * Mathf.Max(0, open[a * Row + r] - (cone[a] > 0 ? 0 : .12f)));
        return Mathf.Min(1, Mathf.Max(k, lit));      // (what shines shows the place by itself)
    }

    // `turn` of `turns`: only one row in so many, each time others, that learn as much faster. The same out of the picture, from (x0, y0) to (x1, y1): there it is only learnt, in stretches of a row, those with no light and out of his torch's reach passed over
    public void Learn(Glow glow, int x0, int y0, int x1, int y1, int from, int to, int low, int top, int turn = 0, int turns = 1)
    {
        int fast = 28 * turns; Parallel.For(0, (y1 - y0 + turns - 1) / turns, [MethodImpl(Now)] (line) =>
        {
            int y = y0 + line * turns + (turn + y0 * (turns - 1)) % turns; if (y >= y1) return;
            Span<Vector3> lamps = stackalloc Vector3[64]; int dy = y - ey, table = (dy + Tall) * (2 * Wide + 1) + Wide - ex; bool level = dy >= -Near && dy <= Near;
            for (int x = x0; x < x1; x += 64)
            {
                if (x >= from && x + 64 <= to && y >= low && y < top) continue;      // (one that is partly in the picture learns the same there)
                int end = Math.Min(64, x1 - x); bool near = level && x + end > ex - Near && x < ex + Near, lit = glow.Any(x, x + end, y) && glow.Row(lamps.Slice(0, end), y, x); if (!near && !lit) continue;
                for (int j = 0, i = y * W + x; j < end; j++, i++)
                {
                    int was = known[i]; if (was == 255) continue; float by = 0; if (lit) { var c = lamps[j]; by = Lit(Mathf.Max(c.x, Mathf.Max(c.y, c.z))); }
                    int dx = x + j - ex, now = (int)(255 * (level && dx >= -Near && dx <= Near ? Learns(table + x + j, by, out _, out _) : by)); if (now > was) known[i] = (byte)Math.Min(now, was + fast);
                }
            }
        });
    }

    // laid over the picture, between two columns and two rows. What he sees is learnt on the way, little by little, so that it comes out of the black
    // With `mask`, `across` to a row, it only says there what it is laid with, and the card does it (see Card)
    public void Lay(Canvas pixels, Cells grid, Glow glow, int from, int to, int low, int top, Color32[] mask = null, int across = 0)
    {
        byte[] mat = grid.mat; float scale = (Fine - 1) / Most; int feet = ey - 9, drift = Time.frameCount >> 4;
        Parallel.For(low, top, [MethodImpl(Now)] (y) =>
        {
            Span<Vector3> lamps = stackalloc Vector3[to - from]; bool lit = glow.Row(lamps, y, from); int dy = y - ey, i = y * W + from, table = (dy + Tall) * (2 * Wide + 1) + Wide - ex; bool level = dy >= -Tall && dy <= Tall, about = y - feet >= -40 && y - feet <= 40, sun = ground != null && y > least - Deep;
            for (int x = from; x < to; x++, i++)
            {
                int dx = x - ex; float see = 0, torch = 0, near = 0, k = 0; Vector3 lamp = lit ? lamps[x - from] : default; float most = lit ? Mathf.Max(lamp.x, Mathf.Max(lamp.y, lamp.z)) : 0;
                if (level && dx >= -Wide && dx <= Wide)
                {
                    k = Learns(table + x, Lit(most), out see, out torch);
                    if (about && dx >= -40 && dx <= 40) near = strength * (1 - Ease(6, 40, MathF.Sqrt(dx * dx + (y - feet) * (y - feet))));
                }
                else k = Lit(most);
                int was = known[i], now = (int)(k * 255); if (now > was) known[i] = (byte)(was = Math.Min(now, was + 28));
                float seen = learnt[was]; if (sun) { float day = Day(x, y); seen = Mathf.Max(seen, day); see = Mathf.Max(see, day); near = Mathf.Max(near, .6f * day); torch *= 1 - day; }
                if (mask != null) { mask[(y - low) * across + x - from] = new Color32((byte)(see * 255 + .5f), (byte)(Mathf.Min(1, torch / 1.2f) * 255 + .5f), (byte)((int)(near * 127 + .5f) + (mat[i] == 0 || actors[i] ? 128 : 0)), (byte)(seen * 255 + .5f)); continue; }
                if (seen == 0 && see < .004f && near == 0) { pixels[i] = new Color32(0, 0, 0, 255); continue; }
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
