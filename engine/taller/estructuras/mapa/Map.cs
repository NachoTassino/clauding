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

    public Map(int seed)
    {
        this.seed = seed; for (tries = 0; tries < 12; tries++) { dice = new Dice(seed + tries * 7919); if (Make()) return; }      // (what is opened by hand makes it right nearly always at the first)
        throw new InvalidOperationException("no map out of the seed " + seed);
    }

    // on every core; but on one alone when it is made meanwhile (see Level.Ready), as he is playing on the others
    static void Each(int from, int to, Action<int> what) { if (Thread.CurrentThread.Priority < ThreadPriority.Normal) for (int i = from; i < to; i++) what(i); else Parallel.For(from, to, what); }
    // ---- by layers: first the ground, whole, and only then what somebody built or a creature made in it
    public sealed class Site { public string kind, says = ""; public int x0, y0, x1, y1; public List<(int x, int y)> doors = new List<(int x, int y)>(); }
    public readonly List<Site> sites = new List<Site>(); public readonly byte[] made = new byte[W * H];      // of which of them each point is, from 1
    bool Make()
    {
        Lap("nothing"); Land(); for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) at[y * W + x] = (byte)(y > top[x] ? Is.Open : Is.Rock); Array.Clear(kept); Array.Clear(made); rooms.Clear(); ways.Clear(); sites.Clear(); start = portal = default;
        Galleries(); Lap("worms"); Caverns(); Lap("noise"); Porous(); Lap("chain"); Sides(); Weather(); Joined(); Lap("joined");
        Place("inicio", Begins, Surface + 4, true); Structures(); foreach (var s in sites) Doors(s); Lap("things"); Joined(); Rest(); Lap("ledges"); bool good = Open_(); Lap("open"); return good;
    }
    public string laps = ""; readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew(); void Lap(string what) { laps += what + " " + clock.ElapsedMilliseconds + " "; clock.Restart(); if (Steps != null) lock (Steps) Steps.Add((byte[])at.Clone()); }
    public static List<byte[]> Steps;
    // the ground shuts again towards the ends of the level, along a ragged line
    void Sides() => Each(0, H, y => { float l = Edge + 5 + 30 * Perlin(3, y, 9, 37, seed * 31 + 50) * Perlin(9, y, 9, 11, seed * 31 + 51), r = W - Edge - 5 - 30 * Perlin(700, y, 9, 37, seed * 31 + 52) * Perlin(900, y, 9, 11, seed * 31 + 53); for (int x = 0; x < W; x++) if (y <= top[x] && (x < l || x > r || y < Edge + 4 + 22 * Perlin(x, 5, 41, 9, seed * 31 + 54) * Perlin(x, 9, 12, 9, seed * 31 + 55))) at[y * W + x] = (byte)Is.Rock; });

    // ---- the ground
    // Perlin's: a slope of its own at each corner, and between them what they come to; from 0 to 1, about a half
    static float Perlin(float x, float y, float wide, float high, int seed)
    {
        x /= wide; y /= high; int ix = (int)MathF.Floor(x), iy = (int)MathF.Floor(y); float u = x - ix, v = y - iy; float At(int a, int b) { unchecked { uint h = (uint)((ix + a) * 374761393 + (iy + b) * 668265263 + seed * 1274126177); h = (h ^ h >> 13) * 1103515245u; h ^= h >> 16; var (s, c) = Slopes[h & 63]; return c * (u - a) + s * (v - b); } }
        static float Ease(float t) => t * t * t * (t * (t * 6 - 15) + 10); float p = Ease(u), q = Ease(v), low = At(0, 0) + (At(1, 0) - At(0, 0)) * p, up = At(0, 1) + (At(1, 1) - At(0, 1)) * p; return Math.Clamp(.5f + (low + (up - low) * q) * .92f, 0, 1);
    }
    static readonly (float, float)[] Slopes = Array.ConvertAll(System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Range(0, 64)), k => MathF.SinCos(k * MathF.PI / 32));
    // A worm: it goes on by what noise says, leaning to `lean` (an angle) and to the height it began at if `keeps`. Flat ones wander along; it swells here and there into a chamber, lower than it is wide. It ends where `stop` says
    (float x, float y) Worm(float x, float y, float lean, float wander, float r, int steps, float keeps = 0, Func<float, float, int, bool> stop = null)
    {
        int which = dice.Of(1, 1 << 20); float y0 = y; for (int k = 0; k < steps; k++)
        {
            float turn = (Perlin(k, 4.5f, 46, 9, which) - .5f) * 2.5f * wander + (Perlin(k, 4.5f, 15, 9, which + 1) - .5f) * 1.5f * wander, back = keeps > 0 ? Math.Clamp((y0 + (Perlin(k, 4.5f, 170, 9, which + 4) - .5f) * 165 - y) * keeps, -.75f, .75f) * MathF.Sign(MathF.Cos(lean)) : 0, a = lean + turn + back;
            x += MathF.Cos(a); y += MathF.Sin(a); if (x < Edge + 8 || x > W - Edge - 8 || y < Edge + 8 || y > top[(int)x] - 12) return (x, y);
            float swell = MathF.Pow(Perlin(k, 4.5f, 58, 9, which + 2), 4) * 2.9f, now = r * (.72f + .5f * Perlin(k, 4.5f, 13, 9, which + 3) + swell); bool flat = Math.Abs(MathF.Cos(a)) > .7f; Dig(x, y + now * .2f, Math.Max(3.4f, now * (flat ? 1.5f : .95f)), Math.Max(3.6f, now * (flat ? .82f : 1)));
            if (stop != null && stop(x, y, k)) return (x, y);
        }
        return (x, y);
    }
    // long ones one over another, that go sideways, with gaps; what goes off them; and now and then a way that falls to the next
    void Galleries()
    {
        var levels = new List<(float x0, float x1, float y)>(); int row = 0, first = 0; for (float y = Surface - dice.Of(62f, 84f); y > 70; y -= dice.Of(64f, 104f), row++)
        {
            for (float x = Edge + dice.Of(-90f, 150f); x < W - Edge - 90;)
            {
                float far = dice.Of(230f, 760f), at_ = y + dice.Of(-34f, 34f), x0 = Math.Max(Edge + 12, x), x1 = Math.Min(W - Edge - 12, x + far); bool right = dice.Chance(.5f); Worm(right ? x0 : x1, at_, right ? dice.Of(-.3f, .3f) : MathF.PI + dice.Of(-.3f, .3f), dice.Of(.5f, 1.05f), dice.Of(3.9f, 5.9f), (int)((x1 - x0) * 1.2f), .014f); levels.Add((x0, x1, at_)); if (row == 0) first = levels.Count;
                // what leaves it: slanting, and not far
                for (int n = dice.Of(0, 4); n > 0; n--) { float bx = dice.Of(x0, x1), by = Near(bx, at_, 40); if (by < 0) continue; float up = dice.Chance(.5f) ? 1 : -1; Worm(bx, by, dice.Chance(.5f) ? up * dice.Of(.25f, .75f) : MathF.PI - up * dice.Of(.25f, .75f), 1.1f, dice.Of(3.8f, 5.6f), dice.Of(40, 150)); }
                x = x1 + dice.Of(24f, 130f);
            }
        }
        // the falls: few to each, far from each other. They go down by steps, and leave off where they come out over another
        foreach (var (x0, x1, y) in levels) { int many = Math.Max(1, (int)((x1 - x0) / dice.Of(210f, 330f))); for (int n = 0; n < many; n++) { float x = x0 + (x1 - x0) * (n + dice.Of(.15f, .85f)) / many, by = Near(x, y, 40); if (by >= 0) Fall(x, by, dice.Of(3.9f, 5.8f)); } }
        // and the ways in from the surface, on both sides of him, that go in aslant
        foreach (float part in new[] { .10f, .27f, .40f, .62f, .75f, .90f }) { if (dice.Chance(.12f) && part is not (.40f or .62f)) continue; int x = (int)(W * (part + dice.Of(-.035f, .035f))); float side = dice.Chance(.5f) ? 1 : -1; mouths.Add(x); float y = top[x] - 4; for (int k = 0; k < 16; k++) Dig(x - side * (3 - k * .9f), y + 9 - k * .8f, 8.5f - k * .2f, 7); float gx = x + side * 10, gy = y - 5; for (int k = 0; k < 24; k++) { gx += side * .7f; gy -= .8f; Dig(gx, gy, 5.2f, 5); } Fall(gx, gy, 5.2f, side); }
    }
    readonly List<int> mouths = new List<int>();
    float Near(float x, float y, int far) { for (int k = 0; k < far; k++) foreach (int s in new[] { k, -k }) { int Y = (int)y + s; if (Y > Edge && Y < H - Edge && at[Y * W + (int)x] == 0 && Y <= top[(int)x]) return Y; } return -1; }
    void Fall(float x, float y, float r, float side = 0)
    {
        if (side == 0) side = dice.Chance(.5f) ? 1 : -1; float from = y; for (int leg = 0; leg < 9; leg++)
        {
            bool down = leg % 2 == 0; float a = down ? -MathF.PI / 2 + side * dice.Of(-.2f, .65f) : side > 0 ? dice.Of(-.45f, .1f) : MathF.PI - dice.Of(-.45f, .1f); bool out_ = false;
            (x, y) = Worm(x, y, a, down ? .7f : .6f, r, down ? dice.Of(16, 40) : dice.Of(16, 52), 0, (px, py, k) => { if (from - py < 30 || py < Edge + 12) return false; int i = (int)(py - r * 1.7f - 2) * W + (int)px; return out_ = i > 0 && at[i] == 0; }); if (out_ || y < Edge + 14) return; if (dice.Chance(.5f)) side = -side;
        }
    }
    // hollows of noise, bent by noise, twice and more as wide as high; larger the deeper
    void Caverns()
    {
        Each(Edge, H - Edge, y => { for (int x = Edge; x < W - Edge; x++) { if (y > top[x] - 16) continue; float deep = 1 - y / (float)Surface, wx = x + (Noise(x, y, 60, 60) - .5f) * 70, wy = y + (Noise(x, y, 60, 61) - .5f) * 44, n = .6f * Perlin(wx, wy, 92, 34, seed * 31 + 84) + .28f * Perlin(wx, wy, 31, 14, seed * 31 + 85) + .12f * Perlin(wx, wy, 11, 7, seed * 31 + 86); if (n > .755f - .045f * deep) at[y * W + x] = (byte)Is.Open; } });
    }
    // ConvChain (mxgmn, MIT): a chain that flips points until every 3 x 3 of them is as common as in a small drawing. The drawing is ours and lies on its side, so what comes out does too; each of its points is several here. Only in stretches of the ground, or about a cave, where it eats the walls
    static readonly string[] Drawing = { "################", "##....##########", "#......####..###", "####...###....##", "######........##", "########....####", "################", "...########.....", ".....####.......", "##........##....", "####....########", "################", "#####.....######", "##..........####", "#....####.....##", "###########..###" };
    static readonly double[] likes = Likes(); static double[] Likes() { var w = new double[512]; for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++) for (int turned = 0; turned < 2; turned++) { int k = 0; for (int v = 0; v < 3; v++) for (int u = 0; u < 3; u++) if (Drawing[(y + v) % 16][(x + (turned > 0 ? 2 - u : u)) % 16] == '#') k |= 1 << v * 3 + u; w[k]++; } for (int k = 0; k < 512; k++) if (w[k] == 0) w[k] = .1; return w; }
    void Porous()
    {
        const int Cx = 6, Cy = 5, w = W / Cx, h = H / Cy; var f = new byte[w * h]; for (int i = 0; i < f.Length; i++) f[i] = (byte)(dice.Chance(.5f) ? 1 : 0);
        double Likely(int x, int y) { double p = 1; for (int b = y - 2; b <= y; b++) for (int a = x - 2; a <= x; a++) { int k = 0; for (int v = 0; v < 3; v++) { int r = (b + v + h) % h * w; for (int u = 0; u < 3; u++) k |= f[r + (a + u + w) % w] << v * 3 + u; } p *= likes[k]; } return p; }
        for (int n = 0; n < 7 * f.Length; n++) { int x = dice.Of(0, w), y = dice.Of(0, h), i = y * w + x; double p = Likely(x, y); f[i] ^= 1; double q = Likely(x, y); if (q < p && q / p < dice.Of(0f, 1f)) f[i] ^= 1; }
        // (now and then a stretch of it empties: there it is not used)
        var full = new float[f.Length]; Each(0, h, y => { for (int x = 0; x < w; x++) { int n = 0; for (int v = -5; v <= 5; v++) for (int u = -7; u <= 7; u++) n += f[(y + v + h) % h * w + (x + u + w) % w]; full[y * w + x] = n / 165f; } });
        var near = Far(i => at[i] == 0); Each(Edge, H - Edge, y => { for (int x = Edge; x < W - Edge; x++)
        {
            int i = y * W + x; if (at[i] == 0 || y > top[x] - 14) continue; float where = Perlin(x, y, 150, 74, seed * 31 + 95) * .7f + Perlin(x, y, 40, 26, seed * 31 + 96) * .3f; if (where < .64f && near[i] > 11 * where || full[Math.Min(h - 1, y / Cy) * w + Math.Min(w - 1, x / Cx)] < .5f) continue;
            float fx = Math.Clamp((x + (Noise(x, y, 14, 62) - .5f) * 11) / Cx - .5f, 0, w - 1.01f), fy = Math.Clamp((y + (Noise(x, y, 14, 63) - .5f) * 9) / Cy - .5f, 0, h - 1.01f); int ax = (int)fx, ay = (int)fy, k = ay * w + ax; fx -= ax; fy -= ay; float rock = (f[k] * (1 - fx) + f[k + 1] * fx) * (1 - fy) + (f[k + w] * (1 - fx) + f[k + w + 1] * fx) * fy; if (rock + (Noise(x, y, 8, 64) - .5f) * .4f < .42f) at[i] = (byte)Is.Open;
        } });
    }
    // how far each point is from the nearest that is so
    static float[] Far(Func<int, bool> so)
    {
        var far = new float[W * H]; for (int i = 0; i < far.Length; i++) far[i] = so(i) ? 0 : 9999;
        for (int y = 1; y < H; y++) for (int x = 1; x < W - 1; x++) { int i = y * W + x; far[i] = Math.Min(far[i], Math.Min(Math.Min(far[i - 1], far[i - W]) + 1, Math.Min(far[i - W - 1], far[i - W + 1]) + 1.4f)); }
        for (int y = H - 2; y >= 0; y--) for (int x = W - 2; x > 0; x--) { int i = y * W + x; far[i] = Math.Min(far[i], Math.Min(Math.Min(far[i + 1], far[i + W]) + 1, Math.Min(far[i + W - 1], far[i + W + 1]) + 1.4f)); } return far;
    }
    // of which stone it is: stains of one in another, more of the dark ones the deeper
    Core.Mat StoneAt(int x, int y)
    {
        x = Math.Clamp(x, 0, W - 1); y = Math.Clamp(y, 0, H - 1); float deep = 1 - y / (float)Surface, wx = x + (Noise(x, y, 40, 70) - .5f) * 60, wy = y + (Noise(x, y, 40, 71) - .5f) * 44, a = Perlin(wx, wy, 120, 58, seed * 31 + 72) * .7f + Perlin(x, y, 22, 15, seed * 31 + 73) * .3f, b = Perlin(wx, wy, 150, 70, seed * 31 + 74) * .7f + Perlin(x, y, 26, 18, seed * 31 + 75) * .3f;
        if (a > .40f + Math.Clamp((Math.Min(top[x], Surface) - y - 22) / 150f, -.4f, 1) * .30f) return Core.Mat.Dirt; if (b > .86f - .46f * deep) return deep + (Perlin(wx, wy, 90, 60, seed * 31 + 76) - .5f) * .7f > .68f ? Core.Mat.Obsidian : Core.Mat.Granite; return Core.Mat.Rock;
    }

    // ---- what is in it: how many of each at the least, the chance of each one more, how deep (0 the surface, 1 the foot), and half of what it takes up at the most
    readonly struct Rule { public readonly string kind; public readonly int least; public readonly float[] more; public readonly float from, to; public readonly int w, h; public Rule(string kind, int least, float[] more, float from, float to, int w, int h) { this.kind = kind; this.least = least; this.more = more; this.from = from; this.to = to; this.w = w; this.h = h; } }
    static readonly Rule[] Rules =
    {
        new Rule("mina", 0, new[] { .60f, .25f }, .06f, .66f, 108, 34), new Rule("nido", 2, new[] { .5f, .4f }, .14f, .95f, 82, 34), new Rule("laboratorio", 0, new[] { .55f }, .45f, .95f, 74, 14), new Rule("deposito", 0, new[] { .65f, .3f }, .25f, .92f, 58, 22),
        new Rule("puesto", 1, new[] { .5f }, .18f, .9f, 56, 18), new Rule("campamento", 1, new[] { .55f, .35f }, .05f, .8f, 56, 18), new Rule("derrumbe", 1, new[] { .6f, .4f }, .05f, .9f, 50, 18),
    };
    // between any two of them there is this much at the least, along and up: a window, or most of one
    public const int GapX = 100, GapY = 58;
    bool Clear(int x0, int y0, int x1, int y1) { foreach (var s in sites) if (x0 - GapX < s.x1 && x1 + GapX > s.x0 && y0 - GapY < s.y1 && y1 + GapY > s.y0) return false; return true; }
    void Structures()
    {
        var (pw, ph, _) = Of("portal"); Place("portal", dice.Of((int)(W * .14f), (int)(W * .86f)), 62, true);
        // the pods: where the ground is whole and even, away from him and from the ways in
        int pods = 1 + (dice.Chance(.25f) ? dice.Chance(.2f) ? 2 : 1 : 0); for (int n = 0; n < 900 && pods > 0; n++) { int x = dice.Of(90, W - 90), l = dice.Of(15, 36), lo = H, hi = 0; for (int k = -l; k <= l; k++) { lo = Math.Min(lo, top[x + k]); hi = Math.Max(hi, top[x + k]); } if (hi - lo > 5 + n / 150 || Math.Abs(x - Begins) < 150 || mouths.Exists(m => Math.Abs(m - x) < l + 34) || !Clear(x - l, lo, x + l, hi + 6)) continue; Pod(x, l); pods--; }
        // the others, the largest first, each in the best of some places
        foreach (var r in Rules)
        {
            int many = r.least; foreach (float p in r.more) if (dice.Chance(p)) many++; else break;
            for (; many > 0; many--)
            {
                (int x, int y) best = default; float most = float.MinValue; int fit = 0; for (int n = 0; n < 1500 && fit < 26; n++)
                {
                    int x = dice.Of(Edge + r.w + 6, W - Edge - r.w - 6), y = (int)(Surface * (1 - dice.Of(r.from, r.to))); if (y < Edge + r.h + 6 || !Clear(x - r.w, y - r.h, x + r.w, y + r.h)) continue; bool under = true; for (int k = -r.w; k <= r.w; k += 8) if (y + r.h > top[x + k] - 14) under = false; if (!under) continue; fit++;
                    int open = 0, all = 0; for (int v = -r.h; v <= r.h; v += 3) for (int u = -r.w; u <= r.w; u += 3) { all++; if (at[(y + v) * W + x + u] == 0) open++; } float share = open / (float)all, want = r.kind is "campamento" ? .5f : r.kind is "derrumbe" or "nido" ? .3f : .12f, score = -Math.Abs(share - want) + dice.Of(0f, .12f); if (score > most) (most, best) = (score, (x, y));
                }
                if (fit == 0) break; var s = new Site { kind = r.kind }; sites.Add(s); switch (r.kind) { case "mina": Mine(s, best.x, best.y); break; case "nido": Nest(s, best.x, best.y); break; case "campamento": Camp(s, best.x, best.y); break; case "derrumbe": CaveIn(s, best.x, best.y); break; default: Built(s, best.x, best.y); break; }
                // (as large as it came out, and no more)
                int id = sites.Count; (s.x0, s.y0, s.x1, s.y1) = (W, H, 0, 0); for (int y = Math.Max(0, best.y - r.h - 20); y < Math.Min(H, best.y + r.h + 20); y++) for (int x = Math.Max(0, best.x - r.w - 40); x < Math.Min(W, best.x + r.w + 40); x++) if (made[y * W + x] == id) { s.x0 = Math.Min(s.x0, x); s.x1 = Math.Max(s.x1, x); s.y0 = Math.Min(s.y0, y); s.y1 = Math.Max(s.y1, y); } rooms.Add((s.x0, s.y0, s.x1, s.y1, s.kind));
            }
        }
    }
    // a point of the one that is being made: nothing that comes later touches it
    void Set(int x, int y, Is what) { if (x < Edge || y < Edge || x >= W - Edge || y >= H - Edge || y > top[x] && what != Is.Open) return; int i = y * W + x; if (kept[i] && made[i] != sites.Count) return; at[i] = (byte)what; kept[i] = true; made[i] = (byte)sites.Count; }
    // open where it is less than nothing, its edge worn by noise; about it a rind of rock as thick as said, that shuts what was open there
    void Hollow(int x0, int y0, int x1, int y1, Func<float, float, float> of, float rough, float rind)
    {
        for (int turn = 0; turn < 2; turn++) for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) { float d = of(x, y) + ((Noise(x, y, 13, 40) - .5f) * 6 + (Noise(x, y, 5, 41) - .5f) * 2.4f) * rough; if (turn == 0 && d >= 0 && d < rind && (made[y * W + x] != sites.Count || at[y * W + x] != 0)) Set(x, y, Is.Rock); if (turn == 1 && d < 0) Set(x, y, Is.Open); }
    }
    static Func<float, float, float> Tube(float ax, float ay, float bx, float by, float r) => (x, y) => { float ux = bx - ax, uy = by - ay, t = Math.Clamp(((x - ax) * ux + (y - ay) * uy) / (ux * ux + uy * uy), 0, 1), dx = x - ax - ux * t, dy = y - ay - uy * t; return MathF.Sqrt(dx * dx + dy * dy) - r; };
    void Bore(float ax, float ay, float bx, float by, float r, float rough, float rind) => Hollow((int)(Math.Min(ax, bx) - r - 8), (int)(Math.Min(ay, by) - r - 8), (int)(Math.Max(ax, bx) + r + 8), (int)(Math.Max(ay, by) + r + 8), Tube(ax, ay, bx, by, r), rough, rind);

    void Pod(int x, int l)
    {
        int side = dice.Chance(.5f) ? 1 : -1, deep = dice.Of(2, 4); var s = new Site { kind = "capsula", says = l * 16 + " de zanja" }; sites.Add(s); int least = top[x]; for (int k = -l; k <= l; k++) { float t = (k * side + l) / (2f * l); int cut = (int)MathF.Round(deep * MathF.Pow(t, .7f) * (t > .9f ? (1 - t) * 10 : 1) + (Noise(x + k, 3, 5, 44) - .5f)); int was = top[x + k]; for (int d = 0; d < cut; d++) at[(was - d) * W + x + k] = 0; top[x + k] = was - Math.Max(0, cut); least = Math.Min(least, top[x + k]); for (int d = 0; d < 2; d++) { int i = (top[x + k] - d) * W + x + k; made[i] = (byte)sites.Count; } }
        int cx = x + side * (l - 5); for (int v = 0; v <= 5; v++) for (int u = -5; u <= 5; u++) if (u * u / 28f + (v - 2.4f) * (v - 2.4f) / 7.5f < 1) made[(top[cx] + 1 + v) * W + cx + u] = (byte)sites.Count; (s.x0, s.x1, s.y0, s.y1) = (x - l, x + l, least, top[x] + 7); rooms.Add((s.x0, s.y0, s.x1, s.y1, s.kind));
    }
    // long and nearly straight, but it steps up or down with the vein; shafts that fall into it or out of it
    void Mine(Site s, int cx, int cy)
    {
        int len = dice.Of(108, 196), x0 = cx - len / 2, x1 = x0 + len, steps = dice.Of(1, 4); var cuts = new List<(int x, int y)> { (x0, cy) }; int y = cy; for (int k = 1; k <= steps; k++) { y += (dice.Chance(.5f) ? 1 : -1) * dice.Of(2, 5); cuts.Add((x0 + (int)(len * (k + dice.Of(-.3f, .3f)) / (steps + 1f)), y)); }
        float Floor(float x) { float f = cuts[0].y; for (int k = 1; k < cuts.Count; k++) f += (cuts[k].y - cuts[k - 1].y) * Math.Clamp((x - cuts[k].x + 6) / 12, 0, 1); return f; }
        int shafts = dice.Of(3, 6); for (int k = 0; k < shafts; k++) { float sx = x0 + 12 + (len - 24) * (k + dice.Of(.15f, .85f)) / shafts, lean = dice.Of(-13f, 13f), far = dice.Of(13f, 24f); bool up = dice.Chance(.7f); float b = Floor(sx); Bore(sx, b + 4, sx + lean, up ? b + 8 + far : b - far, dice.Of(2.4f, 3.2f), .45f, 2); if (dice.Chance(.45f)) { float ex = sx + lean, ey = up ? b + 8 + far : b - far; Bore(ex, ey, ex + (dice.Chance(.5f) ? 1 : -1) * dice.Of(6f, 13f), ey + dice.Of(-3f, 3f), dice.Of(3f, 4.6f), .9f, 2); } else s.doors.Add(((int)(sx + lean), (int)(up ? b + 8 + far : b - far))); }
        Hollow(x0 - 4, cy - 30, x1 + 4, cy + 34, (x, v) => Math.Max(Math.Max(Floor(x) - v, v - Floor(x) - 7.6f), Math.Max(x0 - x, x - x1)), .16f, 3); bool left = dice.Chance(.5f); s.doors.Insert(0, left ? (x0, (int)Floor(x0) + 4) : (x1, (int)Floor(x1) + 4)); s.says = len * Point + " de largo, " + shafts + " pozos";
    }
    // chambers that run into each other, wide and low, none like another; galleries that leave it, and pits over it
    void Nest(Site s, int cx, int cy)
    {
        bool large = sites.FindAll(o => o.kind == "nido").Count == 1 || dice.Chance(.4f); float w = large ? dice.Of(60f, 84f) : dice.Of(36f, 48f), h = large ? dice.Of(15f, 21f) : dice.Of(10.5f, 13.5f); int bellies = large ? dice.Of(4, 6) : 3; var b = new List<(float x, float y, float rx, float ry)>(); for (int k = 0; k < bellies; k++) b.Add((cx - w / 2 + w * (k + dice.Of(.25f, .75f)) / bellies, cy + dice.Of(-.22f, .22f) * h, w / bellies * dice.Of(.7f, 1.15f), h * dice.Of(.34f, .56f)));
        float Belly(float x, float y) { float d = 99; foreach (var (bx, by, rx, ry) in b) d = Math.Min(d, (MathF.Sqrt((x - bx) * (x - bx) / (rx * rx) + (y - by) * (y - by) / (ry * ry)) - 1) * ry); return d; }
        int arms = large ? dice.Of(3, 5) : 2; for (int k = 0; k < arms; k++) { int side = k % 2 == 0 ? 1 : -1; var from = side > 0 ? b[^1] : b[0]; float ex = from.x + side * dice.Of(24f, 44f), ey = from.y + dice.Of(-9f, 9f), mx = (from.x + ex) / 2, my = (from.y + ey) / 2 + dice.Of(-4f, 4f); Bore(from.x, from.y, mx, my, dice.Of(2.9f, 3.8f), .9f, 3); Bore(mx, my, ex, ey, dice.Of(2.9f, 4.4f), .9f, 3); s.doors.Add(((int)ex, (int)ey)); }
        int pits = large ? dice.Of(2, 5) : dice.Of(1, 3); for (int k = 0; k < pits; k++) { var from = b[dice.Of(0, b.Count)]; float lean = dice.Of(-8f, 8f), far = dice.Of(10f, 20f); Bore(from.x, from.y, from.x + lean, from.y + from.ry + far, dice.Of(2.2f, 2.9f), .6f, 3); }
        Hollow((int)(cx - w / 2 - 34), (int)(cy - h * 1.4f), (int)(cx + w / 2 + 34), (int)(cy + h * 1.4f), Belly, 1, 4.5f); s.says = (large ? "grande, " : "chico, ") + arms + " túneles, " + pits + " pozos";
    }
    // a cave with an even floor and a roof that is not
    void Camp(Site s, int cx, int cy)
    {
        float w = dice.Of(42f, 76f), low = cy - 6, peak = dice.Of(-.3f, .3f) * w, h = dice.Of(12f, 18f); Hollow((int)(cx - w / 2 - 8), cy - 14, (int)(cx + w / 2 + 8), cy + 24, (x, y) => { float t = (x - cx) / (w / 2), roof = h * MathF.Pow(Math.Max(0, 1 - Math.Abs(t)), .42f) * (.72f + .4f * MathF.Exp(-(x - cx - peak) * (x - cx - peak) / (w * w * .06f))), f = low + (Noise(x, cy, 21, 45) - .5f) * 5; return Math.Max(f - y, y - f - roof); }, .5f, 3); foreach (int side in new[] { -1, 1 }) if (side < 0 || dice.Chance(.7f)) { int ex = cx + (int)(side * (w / 2 + 7)); Bore(cx + side * w * .38f, low + 4, ex, low + 4 + dice.Of(-2f, 3f), 3.3f, .7f, 2); s.doors.Add((ex, (int)low + 4)); } s.says = (int)w * Point + " de ancho";
    }
    void CaveIn(Site s, int cx, int cy)
    {
        float len = dice.Of(52f, 88f), tilt = dice.Of(-4f, 4f), plug = dice.Of(9f, 21f), at_ = dice.Of(.55f, .72f); float ax = cx - len / 2, bx = cx + len / 2, px = ax + len * at_, py = cy + tilt * (at_ * 2 - 1); Bore(ax, cy - tilt, bx, cy + tilt, dice.Of(3.2f, 4.2f), .9f, 3); Hollow((int)(px - plug), cy - 6, (int)(px + plug), cy + 20, (x, y) => MathF.Sqrt((x - px) * (x - px) / 1.3f + (y - py - 4) * (y - py - 4)) - plug * .5f, 1.1f, 3);
        for (int y = cy - 16; y < cy + 22; y++) for (int x = (int)(px - plug * .7f); x <= px + plug * .7f; x++) { float u = Math.Abs(x - px) / (plug * .7f); int i = y * W + x; if (made[i] == sites.Count && at[i] == 0 && y < py - 4 + (9 + plug * .3f) * (1 - u * u) + (Noise(x, y, 4, 46) - .5f) * 3) at[i] = (byte)Is.Rock; } plugs.Add(((int)px, (int)py, (int)(plug * .7f))); s.doors.Add(((int)ax, (int)(cy - tilt))); s.says = "tapón de " + (int)(plug * 1.4f) * Point;
    }
    readonly List<(int x, int y, int r)> plugs = new List<(int, int, int)>();
    // what people built: straight, but of rooms of different sizes and heights, and with a corner or two that the rock has taken back
    void Built(Site s, int cx, int cy)
    {
        var parts = new List<(int x0, int y0, int x1, int y1)>(); int f = cy - 6, x; if (s.kind == "puesto") { int a = dice.Of(26, 44), c = dice.Of(18, 36); x = cx - (a + c) / 2; bool first = dice.Chance(.5f); int ha = dice.Of(11, 14), hc = dice.Of(9, 11); parts.Add((x, f, x + a, f + (first ? ha + 10 : ha))); parts.Add((x + a, f, x + a + c, f + (first ? hc : hc + 10))); s.says = "dos pisos en una parte"; }
        else if (s.kind == "deposito") { int a = dice.Of(30, 50), c = dice.Of(22, 40); x = cx - (a + c) / 2; int low = dice.Of(5, 9); f = cy; bool first = dice.Chance(.5f); parts.Add((x, first ? f - low - 5 : f - 4, x + a, f + dice.Of(11, 14))); parts.Add((x + a, first ? f - 4 : f - low - 5, x + a + c, f + dice.Of(8, 13))); s.says = (a + c) * Point + " de ancho"; }
        else { int n = dice.Of(2, 5); var wide = new int[n]; int all = 0; for (int k = 0; k < n; k++) all += wide[k] = dice.Of(17, 33); x = cx - all / 2; for (int k = 0; k < n; k++) { parts.Add((x, f, x + wide[k], f + dice.Of(8, 13))); x += wide[k]; } s.says = n + " salas"; }
        foreach (var (x0, y0, x1, y1) in parts) for (int y = y0 - 3; y <= y1 + 3; y++) for (int u = x0 - 3; u <= x1 + 3; u++) if (made[y * W + u] != sites.Count) Set(u, y, y < y0 - 1 || y > y1 + 1 || u < x0 - 1 || u > x1 + 1 ? Is.Rock : Is.Wall);
        foreach (var (x0, y0, x1, y1) in parts) for (int y = y0; y <= y1; y++) for (int u = x0; u <= x1; u++) Set(u, y, Is.Open); int left = parts[0].x0, right = parts[^1].x1, way = s.kind == "deposito" ? cy : f;
        // (what fell in)
        for (int n = dice.Of(1, 3); n > 0; n--) { var p = parts[dice.Of(0, parts.Count)]; float qx = dice.Chance(.5f) ? p.x0 + dice.Of(3f, 9f) : p.x1 - dice.Of(3f, 9f), qy = p.y1 + 1, r = dice.Of(3.5f, 6f); for (int y = (int)(qy - r); y <= qy + 3; y++) for (int u = (int)(qx - r * 1.4f); u <= qx + r * 1.4f; u++) if (made[y * W + u] == sites.Count && MathF.Sqrt((u - qx) * (u - qx) / 2 + (y - qy) * (y - qy)) + (Noise(u, y, 4, 47) - .5f) * 3 < r * .8f && y > way + 7) at[y * W + u] = (byte)Is.Rock; }
        foreach (int side in new[] { -1, 1 }) { if (side > 0 && (s.kind == "laboratorio" || dice.Chance(.35f))) continue; int ex = side < 0 ? left : right; for (int k = 1; k <= 3; k++) for (int v = 0; v < 7; v++) Set(ex + side * k, way + v, Is.Open); s.doors.Add((ex + side * 3, way + 3)); }
    }

    const int Begins = (int)(8.5f * Screen_);
    // the surface: low hills, even where he lands, that go up at both ends of the level
    void Land()
    {
        // (one end is not as the other: how far in it begins to go up, how high it gets, and the shelves in it)
        float wl = dice.Of(60f, 150f), wr = dice.Of(60f, 150f), hl = dice.Of(62f, 116f), hr = dice.Of(62f, 116f); for (int x = 0; x < W; x++)
        {
            bool left = x < W / 2; float d = left ? x : W - 1 - x, side = Math.Clamp(1 - (d + (Noise(x, 7, 23, 24) - .5f) * 26) / (left ? wl : wr), 0, 1), away = Math.Clamp((Math.Abs(x - Begins) - 34) / 44f, 0, 1); away = away * away * (3 - 2 * away);
            float up = side * (.55f + .9f * Noise(x, 11, 31, 25)) * (left ? hl : hr); top[x] = Surface + (int)(away * ((Noise(x, 0, 110, 20) - .5f) * 26 + (Noise(x, 0, 31, 21) - .5f) * 12 + (Noise(x, 0, 12, 22) - .5f) * 4) + Math.Min(up, H - Surface - 30));
        }
    }

    // ---- the rooms drawn by hand
    static readonly Dictionary<string, (int w, int h, Color32[] p)> drawn = new Dictionary<string, (int, int, Color32[])>();
    static string Folder => Path.Combine(AppContext.BaseDirectory, "art", "level");
    static (int w, int h, Color32[] p) Of(string name) { lock (drawn) { if (drawn.TryGetValue(name, out var d)) return d; var t = Texture2D.Load(Path.Combine(Folder, name + ".png")) ?? throw new FileNotFoundException("no room " + name); return drawn[name] = (t.width, t.height, t.GetPixels32()); } }

    bool Place(string name, int cx, int cy, bool must)
    {
        var (w, h, p) = Of(name); int x0 = cx - w / 2, y0 = cy - h / 2; bool turned = dice.Chance(.5f); if (must) { x0 = Math.Clamp(x0, Edge + 2, W - Edge - w - 2); y0 = Math.Clamp(y0, Edge + 2, H - Edge - h - 2); } else if (x0 < Edge || y0 < Edge || x0 + w > W - Edge || y0 + h > H - Edge) return false;
        for (int y = y0; y < y0 + h; y++) for (int x = x0; x < x0 + w; x++) if (kept[y * W + x]) return false;
        var doors = new List<(int x, int y)>();
        for (int v = 0; v < h; v++) for (int u = 0; u < w; u++)
        {
            var c = p[v * w + (turned ? w - 1 - u : u)]; int x = x0 + u, y = y0 + v, i = y * W + x; bool r = c.r > 180, g = c.g > 180, b = c.b > 180; if (!r && !g && !b && c.r > 60) continue;
            kept[i] = true; made[i] = (byte)(sites.Count + 1); at[i] = (byte)(r && g && b ? Is.Open : r && !g && !b ? Is.Hard : !r && !g && !b ? Is.Wall : Is.Open);
            if (g && !r && !b) doors.Add((x, y)); if (b && !r && !g) start = (x, y); if (r && b && !g) portal = (x, y);
        }
        rooms.Add((x0, y0, x0 + w - 1, y0 + h - 1, name)); sites.Add(new Site { kind = name, x0 = x0, y0 = y0, x1 = x0 + w - 1, y1 = y0 + h - 1, doors = doors }); return true;
    }

    // ---- digging
    void Dig(float cx, float cy, float rx, float ry, Is what = Is.Open)
    {
        int x0 = Math.Max(Edge, (int)(cx - rx)), x1 = Math.Min(W - Edge - 1, (int)(cx + rx) + 1), y0 = Math.Max(Edge, (int)(cy - ry)), y1 = Math.Min(H - Edge - 1, (int)(cy + ry) + 1);
        for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) { float u = (x - cx) / rx, v = (y - cy) / ry; int i = y * W + x; if (u * u + v * v <= 1 && !kept[i]) at[i] = (byte)what; }
    }
    float Noise(float x, float y, float size, int which) => Skin.Value(x, y, size, size, seed * 31 + which);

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

    // a way from one point towards another: always nearer, bent by noise, flat for as long as it can
    void Link(float x, float y, float tx, float ty, float r)
    {
        int which = dice.Of(1, 1 << 20); int most = 40 + (int)(1.7f * MathF.Sqrt((tx - x) * (tx - x) + (ty - y) * (ty - y))); for (int k = 0; k < most; k++) { float dx = tx - x, dy = ty - y, d = MathF.Sqrt(dx * dx + dy * dy); if (d < 2) return; float turn = (Skin.Value(k, 0, 15, 9, which) - .5f) * 2.6f * Math.Min(1, d / 22), a = MathF.Atan2(dy, dx) + turn; x = Math.Clamp(x + MathF.Cos(a), Edge + 1, W - Edge - 2); y = Math.Clamp(y + MathF.Sin(a), Edge + 1, H - Edge - 2); float now = r * (.8f + .5f * Skin.Value(k, 0, 9, 9, which + 1)); Dig(x, y, Math.Max(3.5f, now * 1.15f), Math.Max(3.6f, now)); }
    }
    // out of a door, straight on for a little, and then to the nearest cave there is
    void Doors(Site s)
    {
        int id = sites.IndexOf(s) + 1; foreach (var (dx, dy) in s.doors)
        {
            float cx = (s.x0 + s.x1) / 2f, side = Math.Sign(dx - cx); bool pit = s.kind == "mina" && dx > s.x0 + 8 && dx < s.x1 - 8; float ux = pit ? 0 : side, uy = pit ? Math.Sign(dy - (s.y0 + s.y1) / 2f) : 0, x = dx, y = dy; for (int k = 0; k < 9; k++) { Dig(x, y, 3.8f, 3.8f); x += ux; y += uy; }
            var best = (x: -1, y: -1); float least = float.MaxValue; for (int v = -110; v <= 110; v += 2) for (int u = -150; u <= 150; u += 2) { int X = (int)x + u, Y = (int)y + v; if (X < Edge + 4 || X > W - Edge - 4 || Y < Edge + 4 || Y > H - Edge - 9 || at[Y * W + X] != 0 || kept[Y * W + X] || Y > top[X]) continue; if (at[(Y + 3) * W + X] != 0 || at[(Y - 3) * W + X] != 0) continue; if (u * ux + v * uy < -6 || u * u + v * v < 90) continue; float far = u * u + v * v * 3.2f; if (far < least) (least, best) = (far, (X, Y)); } if (best.x >= 0) Link(x, y, best.x, best.y, dice.Of(3.9f, 5.2f));
        }
    }

    // hollows by themselves: the large ones get a way to the nearest cave, and the rest are rock again
    void Joined()
    {
        const int Turns = 10; for (int turn = 0; turn < Turns; turn++)
        {
            var mark = new int[at.Length]; int n = 0; var stack = new Stack<int>(); var parts = new List<(int size, int at)>();
            for (int i = 0; i < at.Length; i++) { if (at[i] != 0 || mark[i] != 0) continue; n++; int size = 0; stack.Push(i); mark[i] = n; while (stack.Count > 0) { int k = stack.Pop(); size++; foreach (int j in new[] { k + 1, k - 1, k + W, k - W }) if (j >= 0 && j < at.Length && at[j] == 0 && mark[j] == 0) { mark[j] = n; stack.Push(j); } } parts.Add((size, i)); }
            int main = 0; for (int k = 1; k < parts.Count; k++) if (parts[k].size > parts[main].size) main = k; var own = new bool[parts.Count]; for (int i = 0; i < at.Length; i++) if (mark[i] > 0 && kept[i]) own[mark[i] - 1] = true;
            for (int i = 0; i < at.Length; i++) if (mark[i] > 0 && mark[i] - 1 != main && (parts[mark[i] - 1].size < 260 || turn == Turns - 1) && !own[mark[i] - 1]) at[i] = (byte)Is.Rock; var from = new int[at.Length]; Array.Fill(from, -1); var open = new Queue<int>(); for (int i = 0; i < at.Length; i++) if (mark[i] - 1 == main) { from[i] = i; open.Enqueue(i); } var done = new HashSet<int>(); var links = new List<(int a, int b)>();
            // (out from the main one through the rock, to the first point of each of the others)
            while (open.TryDequeue(out int i)) foreach (int j in new[] { i + 1, i - 1, i + W, i - W }) { if (j < 0 || j >= at.Length || from[j] >= 0 || kept[j] && at[j] != 0 || j / W > top[j % W]) continue; from[j] = from[i]; int m = mark[j] - 1; if (m >= 0 && m != main && at[j] == 0 && done.Add(m) && !Closed(j)) links.Add((from[i], j)); if (at[j] == 0) from[j] = j; open.Enqueue(j); }      // (and on from that one: each is joined to the nearest, not all of them to the first)
            if (links.Count == 0) return;  foreach (var (a, b) in links) Link(a % W, a / W, b % W, b / W, 4.2f);
        }
    }
    // (behind what fell in: that is for him to dig)
    bool Closed(int i) { foreach (var (x, y, r) in plugs) { int s = made[y * W + x]; if (s > 0 && made[i] == s) return true; } return false; }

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
        for (int turn = 0; turn < 9; turn++)      // (what is not open by then is sooner made anew)
        {
            var fits = Fits(); var down = Reach(start, out _, fits); var up = Reach(portal, out _, fits); int all = 0, both = 0; bool Both(int i) => !float.IsInfinity(down[i]) && !float.IsInfinity(up[i]); for (int i = 0; i < fits.Length; i++) { if (!fits[i] || i / W > top[i % W] || Closed(i)) continue; all++; if (Both(i)) both++; }
            points = all; share = both / (float)Math.Max(1, all); int s = start.y * W + start.x, p = portal.y * W + portal.x; while ((at[s] != 0 || !fits[s]) && s < fits.Length - W * 9) s += W; while (!fits[p] && p < fits.Length - W * 9) p += W; bool goes = !float.IsInfinity(down[p]), comes = !float.IsInfinity(up[s]); if (goes && comes && share > .96f) { var way = Route(start, portal); if (way != null) ways.Add(way); return way != null; }
            // the largest parts of what he does not get to, each by the nearest point he does
            var seen = new bool[fits.Length]; var parts = new List<List<int>>(); for (int i = 0; i < fits.Length; i++) { if (!fits[i] || seen[i] || Both(i) || i / W > top[i % W] || Closed(i)) continue; var part = new List<int> { i }; seen[i] = true; for (int k = 0; k < part.Count; k++) foreach (int j in new[] { part[k] + 1, part[k] - 1, part[k] + W, part[k] - W }) if (j >= 0 && j < fits.Length && fits[j] && !seen[j] && !Both(j)) { seen[j] = true; part.Add(j); } if (part.Count > 120) parts.Add(part); }
            parts.Sort((p_, q) => q.Count.CompareTo(p_.Count)); int linked = 0; foreach (var most in parts)
            {
                if (linked == 10) break; int a = -1, b = -1; float least = float.MaxValue; for (int k = 0; k < most.Count; k += Math.Max(1, most.Count / 120)) { int i = most[k], x = i % W, y = i / W; for (int v = -60; v <= 60; v += 3) for (int u = -90; u <= 90; u += 3) { int X = x + u, Y = y + v; if (X < Edge || X >= W - Edge || Y < Edge || Y >= H - 9 || !Both(Y * W + X)) continue; float d = u * u + v * v * 2.4f; if (d < least) (least, a, b) = (d, i, Y * W + X); } }
                if (a >= 0) { linked++; Link(a % W, a / W, b % W, b / W, 4.6f); }
            }
            if (linked == 0) return goes && comes && share > .85f; Rest();
        }
        return false;
    }

    // ---- cell by cell
    bool[] goes;                                                     // the points where he fits: the grain of the rock never shuts them
    bool Clear_(int x, int y) { int gx = x / Point, gy = y / Point; for (int v = 0; v <= 4; v++) for (int u = -1; u <= 1; u++) { int X = gx + u, Y = gy - v; if (X < 0 || Y < 0 || X >= W || !goes[Y * W + X]) continue; if (Math.Abs(x - (X * Point + Point / 2)) <= 7 && y - Y * Point >= 2 && y - Y * Point < HisH * Point) return true; } return false; }
    byte[] soft;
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
                if (!rock) continue; int kx = x + (int)((Noise(x, y, 40, 14) - .5f) * 40), ky = y + (int)((Noise(x, y, 40, 15) - .5f) * 40); all[(py * Point + v) * N + px * Point + u] = (byte)StoneAt(kx / Point, ky / Point);
            }
        }
        return all;
    }

    // ---- to be looked at
    // what a map of it looks like from outside: the stones, what is hollow with the wall behind it, and the print of each thing in it
    static readonly Dictionary<string, uint> Prints = new Dictionary<string, uint> { ["inicio"] = 0x5ac8ff, ["portal"] = 0xd24bff, ["capsula"] = 0xff7a2a, ["mina"] = 0xf4d03a, ["nido"] = 0xe0433a, ["puesto"] = 0x3f7dff, ["campamento"] = 0x58d05a, ["derrumbe"] = 0xf5f0e0, ["deposito"] = 0x27d6c4, ["laboratorio"] = 0xb6ff4a };
    public Texture2D Picture()
    {
        var t = new Texture2D(W, H); static Color Of_(uint c) => new Color((c >> 16) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f); for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
        {
            int i = y * W + x; float n = Skin.Value(x, y, 3, 3, 5) - .5f; Color c; if (y > top[x] && at[i] == 0) c = Color.Lerp(new Color(.30f, .36f, .62f), new Color(.05f, .06f, .16f), (y - Surface) / (float)(H - Surface)); else { c = Of_(StoneAt(x, y) switch { Core.Mat.Dirt => 0x7a5a42u, Core.Mat.Granite => 0x8f6f78u, Core.Mat.Obsidian => 0x40384fu, _ => 0x71767eu }); if (at[i] == 0) c = new Color(c.r * .30f, c.g * .30f, c.b * .32f); else { c = new Color(c.r * (1 + n * .22f), c.g * (1 + n * .22f), c.b * (1 + n * .22f)); if (at[i + W] == 0) c = Color.Lerp(c, new Color(.95f, .95f, .9f), .18f); } }
            if (made[i] > 0) { var s = sites[made[i] - 1]; var p = Of_(Prints[s.kind]); bool open = at[i] == 0; c = s.kind == "capsula" ? p : Color.Lerp(c, p, open ? .86f : .34f); } t.SetPixel(x, y, c);
        }
        return t;
    }

    // with --maps: so many of them, from that seed on, as pictures, and what each is like in the log
    public static int Show(string folder, int seed, int many)
    {
        Directory.CreateDirectory(folder); for (int s = seed; s < seed + many; s++)
        {
            var c = System.Diagnostics.Stopwatch.StartNew(); Map m; Steps = Environment.GetEnvironmentVariable("PASOS") != null ? new List<byte[]>() : null; try { m = new Map(s); } catch (InvalidOperationException e) { Program.Log("MAPA " + s + " NO: " + e.Message); continue; } double took = c.Elapsed.TotalMilliseconds; File.WriteAllBytes(Path.Combine(folder, "mapa-" + s + ".png"), m.Picture().EncodeToPNG());
            if (Steps != null) { var made_ = (byte[])m.made.Clone(); var at_ = (byte[])m.at.Clone(); Array.Clear(m.made); foreach (int k in new[] { 1, 2, 3, 4 }) { Buffer.BlockCopy(Steps[Steps.Count - 8 + k], 0, m.at, 0, at_.Length); File.WriteAllBytes(Path.Combine(folder, "paso-" + k + ".png"), m.Picture().EncodeToPNG()); } Buffer.BlockCopy(made_, 0, m.made, 0, made_.Length); Buffer.BlockCopy(at_, 0, m.at, 0, at_.Length); }
            // how far one goes along and how far up, in what is open; the steps of the way; and how near two things are
            var fits = m.Fits(); long runX = 0, runY = 0; int nx = 0, ny = 0, open = 0, under = 0; for (int y = 0; y < H; y++) for (int x = 0, l = 0; x < W; x++) { if (y <= m.top[x]) { under++; if (m.at[y * W + x] == 0) open++; } if (fits[y * W + x] && y < m.top[x] - 6) l++; else if (l > 0) { runX += l * l; nx += l; l = 0; } } for (int x = 0; x < W; x++) for (int y = 0, l = 0; y < H; y++) { if (fits[y * W + x] && y < m.top[x] - 6) l++; else if (l > 0) { runY += l * l; ny += l; l = 0; } }
            int along = 0, up = 0; for (int k = 1; k < m.ways[^1].Count; k++) if (m.ways[^1][k].x != m.ways[^1][k - 1].x) along++; else up++; int nearest = 9999; string who = ""; for (int a = 0; a < m.sites.Count; a++) for (int b = a + 1; b < m.sites.Count; b++) { var p = m.sites[a]; var q = m.sites[b]; int gx = Math.Max(0, Math.Max(p.x0 - q.x1, q.x0 - p.x1)), gy = Math.Max(0, Math.Max(p.y0 - q.y1, q.y0 - p.y1)), g = (int)MathF.Sqrt(gx * gx + gy * gy); if (g < nearest) { nearest = g; who = p.kind + "-" + q.kind; } }
            Program.Log("MAPA " + s + ": " + took.ToString("0") + " ms, tried " + (m.tries + 1) + ", open " + (100f * open / under).ToString("0") + "%, he gets to " + (100 * m.share).ToString("0.0") + "%, run along " + (runX / (float)nx).ToString("0") + " up " + (runY / (float)ny).ToString("0") + ", way " + along + " along " + up + " up, " + m.laps + ", nearest " + nearest + " " + who); foreach (var p in m.sites) Program.Log("SITIO " + s + "|" + p.kind + "|" + p.x0 + "|" + (H - 1 - p.y1) + "|" + p.x1 + "|" + (H - 1 - p.y0) + "|" + p.says);
        }
        return 0;
    }
}
