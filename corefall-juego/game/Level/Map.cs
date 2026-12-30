using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Engine;
using Vector2 = Engine.Vector2;

// The shape of a level, on a sheet of one point to 8 x 8 cells: which of it is rock. Everything about it comes from its seed, and by layers: the ground first, whole (worms that
// go sideways and now and then fall, hollows of noise, and ConvChain in their walls), and only then what stands in it, each apart from the others and joined to the nearest cave. Then it is
// gone through as he would, with his size and his jetpack: where he could not get, a way is opened.
// Where he begins is a picture in art/level, a pixel to a point: black, rock; white, open; grey, whatever is there; red, what nothing breaks; green, a way in; blue, where he begins
public sealed partial class Map
{
    public const int Point = 8, Wide = 27 * Core.Cells.Zone, High = 19 * Core.Cells.Zone;      // (whole zones: a little over 16 x 20 windows of 854 x 484)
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

    // `first`: the try that was right, when it is known. `apart`: as they were made before the two ends were joined (see Open_), for a game saved then
    public readonly bool apart;
    public Map(int seed, int first = 0, bool apart = false)
    {
        this.seed = seed; this.apart = apart; for (tries = first; tries < 12; tries++) { dice = new Dice(seed + tries * 7919); if (Make()) { Altars(); Meet(); Layers(); return; } }      // (what is opened by hand makes it right nearly always at the first)
        throw new InvalidOperationException("no map out of the seed " + seed);
    }

    // on every core; but on one alone when it is made meanwhile (see Level.Ready), as he is playing on the others
    static void Each(int from, int to, Action<int> what) { if (Thread.CurrentThread.Priority < ThreadPriority.Normal) for (int i = from; i < to; i++) what(i); else Parallel.For(from, to, what); }
    // ---- by layers: first the ground, whole, and only then what somebody built or a creature made in it
    public sealed class Site
    {
        public string kind, says = ""; public int mega; public int x0, y0, x1, y1, seed, side = 1; public bool large; public float rind = 3, a, b, mid, full = -1, pool0, pool1; public Core.Mat wall, liquid; public Encounter meets;      // mega: of which of the large ones it is a part, from 1. What it takes up; of what its walls are, and up to where there is something in it; from where to where it goes; and what is solid in what is hollow of it, and of what (Air: of the stone there)
        public Func<float, float> floor; public readonly List<(Func<float, float, float> of, float rough, bool fill)> shapes = new List<(Func<float, float, float>, float, bool)>(); public readonly List<(Func<float, float, float> of, Core.Mat mat)> stuff = new List<(Func<float, float, float>, Core.Mat)>(); public List<(int x, int y)> doors = new List<(int x, int y)>(); public readonly List<(int x, int y)> outs = new List<(int, int)>(), veils = new List<(int, int)>(); public readonly List<(int x0, int y0, int x1, int y1)> parts = new List<(int, int, int, int)>(); public readonly List<(float x, float y)> spots = new List<(float, float)>(), pits = new List<(float, float)>();
    }
    public readonly List<Site> sites = new List<Site>(); public readonly byte[] made = new byte[W * H];      // of which of them each point is, from 1
    bool Make()
    {
        Land(); for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) at[y * W + x] = (byte)(y > top[x] ? Is.Open : Is.Rock); Array.Clear(kept); Array.Clear(made); mouths.Clear(); plugs.Clear(); mines = null; rooms.Clear(); ways.Clear(); sites.Clear(); start = portal = default;
        Galleries(); Caverns(); Porous(); Sides(); Weather(); Joined();
        Place("inicio", Begins, Surface + 4, true); Threshold(dice.Of((int)(W * .14f), (int)(W * .86f)), dice.Of(38, 66)); if (!Megas()) return false; Structures(); Places(); foreach (var s in sites) Doors(s); Joined(); Rest(); bool good = Open_(); for (int x = 0; x < W; x++) for (int y = top[x] + 1; y < H; y++) if (!kept[y * W + x]) at[y * W + x] = 0; return good;      // (over the ground there is nothing, whatever filled up)
    }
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
        new Rule("mina", 0, new[] { .75f, .35f }, .06f, .66f, 108, 34), new Rule("nido", 2, new[] { .6f, .4f }, .14f, .95f, 82, 34), new Rule("laboratorio", 0, new[] { .65f }, .45f, .95f, 74, 14), new Rule("deposito", 0, new[] { .75f, .35f }, .25f, .92f, 58, 22),
        new Rule("taller", 2, new[] { .3f, .12f }, .08f, .94f, 40, 18), new Rule("puesto", 1, new[] { .6f }, .18f, .9f, 56, 18), new Rule("campamento", 1, new[] { .65f, .4f }, .05f, .8f, 56, 18), new Rule("derrumbe", 1, new[] { .7f, .5f }, .05f, .9f, 50, 18),
    };
    // between any two of them there is this much at the least, along and up: most of a window
    public const int GapX = 88, GapY = 44;
    bool Clear(int x0, int y0, int x1, int y1, int gx = GapX, int gy = GapY) { foreach (var s in sites) if (x0 - gx < s.x1 && x1 + gx > s.x0 && y0 - gy < s.y1 && y1 + gy > s.y0) return false; return true; }
    // ---- the large ones: where people, or what lives here, went on building. Of the same rooms as the others, but many: in two rows, one over the other, each joined to the next, over some 2700 cells along
    static readonly (string kind, int half, int high, int along, float from, float to)[] Large = { ("mina", 95, 40, 2, .12f, .7f), ("nido", 86, 34, 2, .2f, .92f), ("laboratorio", 64, 26, 3, .45f, .92f), ("deposito", 54, 30, 3, .25f, .9f), ("puesto", 48, 30, 4, .18f, .88f), ("campamento", 56, 26, 4, .1f, .8f) };
    public const int MegasLeast = 2, MegaWide = 340; bool whole; int megas, starts;      // how many there are at the least; how wide each, in points; and that what is being made is a part of one, with a way out at both ends, and where it begins
    public int Mega => megas;
    // a layer by itself: what the dice say of each kind, and then the count; where there are not enough, more
    bool Megas()
    {
        megas = 0; foreach (var l in Large) if (megas < 3 && dice.Chance(.2f)) Mega_(l); for (int n = 0; n < 24 && megas < MegasLeast; n++) { var l = Large[dice.Of(0, Large.Length)]; if (!sites.Exists(s => s.mega > 0 && s.kind == l.kind) || n > 12) Mega_(l); } return megas >= MegasLeast;
    }
    bool Mega_((string kind, int half, int high, int along, float from, float to) l)
    {
        int w = l.kind == "nido" ? MegaWide / 2 + 45 : 225, h = 2 * l.high + 4; (int x, int y) best = default; float most = float.MinValue; for (int n = 0, fit = 0; n < 1500 && fit < 16; n++)
        {
            int x = dice.Of(Edge + w + 6, W - Edge - w - 6), y = (int)(Surface * (1 - dice.Of(l.from, l.to))); if (y < Edge + h + 8 || !Clear(x - w, y - h, x + w, y + h, 40, 26)) continue; bool under = true; for (int k = -w; k <= w; k += 8) if (y + h > top[x + k] - 14) under = false; if (!under) continue; fit++; float score = dice.Of(0f, 1f); foreach (var s in sites) if (s.mega > 0) score += Math.Min(1, (Math.Abs(s.x0 - x) + 2 * Math.Abs(s.y0 - y)) / 900f); if (score > most) (most, best) = (score, (x, y));
        }
        if (most == float.MinValue) return false; megas++; whole = true; var rows = new List<Site>[2]; for (int row = 0; row < 2; row++)
        {
            rows[row] = new List<Site>(); int y = best.y + (row == 0 ? -1 : 1) * (l.high + 2); starts = best.x - w + 14 + row * 16; int far = starts + MegaWide - 14; for (int k = 0; l.kind == "nido" ? k < l.along : starts < far - 20; k++)
            {
                // (each begins where the way out of the one before it ends, so that it is all one; the nests, as near as it comes)
                int x = best.x + (int)((2 * k + 1 - l.along) * l.half) + (row == 0 ? -1 : 1) * l.half / 4, at_ = sites.Count; switch (l.kind) { case "mina": Mine(x, y); break; case "nido": Nest(x, y); break; case "campamento": Camp(x, y); break; default: Built(l.kind, x, y); break; } var one = sites[at_]; one.mega = megas; rows[row].Add(one); if (l.kind == "mina") { starts = (int)one.b + 12; y = (int)MathF.Round(one.floor(one.b)); } else if (l.kind == "campamento") starts = (int)one.b + 3 + 5 + 12; else if (l.kind != "nido") starts = one.parts[^1].x1 + 15;
            }
        }
        whole = false; (int x, int y) Out(Site s, int side) { int n = s.outs.FindIndex(o => o.x == side); if (n < 0) n = 0; return (s.doors[n].x + side * 3, s.doors[n].y); } void Joins(Site a, int sa, Site b, int sb) { var p = Out(a, sa); var q = Out(b, sb); Link(p.x, p.y, q.x, q.y, 4.6f); }
        if (l.kind == "nido") foreach (var row in rows) for (int k = 1; k < row.Count; k++) Joins(row[k - 1], 1, row[k], -1); Joins(rows[0][0], -1, rows[1][0], -1); Joins(rows[0][^1], 1, rows[1][^1], 1); return true;
    }
    void Structures()
    {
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
                if (fit == 0) break; switch (r.kind) { case "mina": Mine(best.x, best.y); break; case "nido": Nest(best.x, best.y); break; case "campamento": Camp(best.x, best.y); break; case "derrumbe": CaveIn(best.x, best.y); break; case "taller": Workshop(best.x, best.y); break; default: Built(r.kind, best.x, best.y); break; }
            }
        }
    }
    // ---- what each is, told by shapes: a function of the place, less than nothing where it is hollow, whose edge is worn as much as said; and those that fill what the others opened. The map asks them point by point, and the ground, cell by cell
    void Hollow(Site s, Func<float, float, float> of, float rough) => s.shapes.Add((of, rough, false));
    static Func<float, float, float> Tube(float ax, float ay, float bx, float by, float r) => (x, y) => { float ux = bx - ax, uy = by - ay, t = Math.Clamp(((x - ax) * ux + (y - ay) * uy) / Math.Max(.01f, ux * ux + uy * uy), 0, 1), dx = x - ax - ux * t, dy = y - ay - uy * t; return MathF.Sqrt(dx * dx + dy * dy) - r; };
    static Func<float, float, float> Box(float x0, float y0, float x1, float y1) => (x, y) => Math.Max(Math.Max(x0 - .5f - x, x - x1 - .5f), Math.Max(y0 - .5f - y, y - y1 - .5f));
    float Worn(float x, float y) => (Perlin(x, y, 13, 13, seed * 31 + 40) - .5f) * 6 + (Perlin(x, y, 4.7f, 4.7f, seed * 31 + 41) - .5f) * 2.6f + (Perlin(x, y, 1.1f, 1.1f, seed * 31 + 42) - .5f) * .9f;
    // how far a place is from what is hollow of it, in points; and whether something fills it there
    float Deep(Site s, float x, float y, out bool full) { float worn = Worn(x, y), d = 99; full = false; foreach (var (of, rough, fill) in s.shapes) { float at_ = of(x, y) + worn * rough; if (fill) full |= at_ < 0; else d = Math.Min(d, at_); } foreach (var (of, _) in s.stuff) full |= of(x, y) + worn * .2f < 0; return d; }
    // a way out of it: through the rind, and on from there to the nearest cave (see Doors)
    void Door(Site s, float x, float y, int ux, int uy, float r = 3.5f, float rough = .35f) { Hollow(s, Tube(x - ux * 2, y - uy * 2, x + ux * (s.rind + 3), y + uy * (s.rind + 3), r), rough); s.doors.Add(((int)(x + ux * (s.rind + 3)), (int)(y + uy * (s.rind + 3)))); s.outs.Add((ux, uy)); }
    // the points of it, with a rind that shuts what was open there: nothing that comes later touches them
    void Cut(Site s, int x0, int y0, int x1, int y1, Is wall, float thick)
    {
        int id = sites.IndexOf(s) + 1; (s.x0, s.y0, s.x1, s.y1) = (W, H, 0, 0); for (int y = Math.Max(Edge, y0); y <= Math.Min(H - Edge - 1, y1); y++) for (int x = Math.Max(Edge, x0); x <= Math.Min(W - Edge - 1, x1); x++)
        {
            int i = y * W + x; if (kept[i] || y > top[x] - 3) continue; float d = Deep(s, x, y, out bool full); if (d >= s.rind) continue; if (d >= 0) { bool mouth = false; for (int n = 0; n < s.outs.Count; n++) { var (ux, uy) = s.outs[n]; int u = x - s.doors[n].x, v = y - s.doors[n].y; mouth |= u * ux + v * uy >= 0 && Math.Abs(u * uy + v * ux) < 16; } if (mouth) continue; }      // (it is open there, past the end of its doors)
            at[i] = (byte)(d < 0 && !full ? Is.Open : d < thick && !full ? wall : Is.Rock); kept[i] = true; made[i] = (byte)id;
            s.x0 = Math.Min(s.x0, x); s.x1 = Math.Max(s.x1, x); s.y0 = Math.Min(s.y0, y); s.y1 = Math.Max(s.y1, y);
        }
        rooms.Add((s.x0, s.y0, s.x1, s.y1, s.kind));
    }

    void Pod(int x, int l)
    {
        int side = dice.Chance(.5f) ? 1 : -1, deep = dice.Of(2, 4); var s = New("capsula"); int id = sites.Count; s.says = l * 16 + " de zanja"; s.side = side; int least = top[x]; for (int k = -l; k <= l; k++) { float t = (k * side + l) / (2f * l); int cut = Math.Max(0, (int)MathF.Round(deep * MathF.Pow(t, .7f) * (t > .9f ? (1 - t) * 10 : 1) + (Noise(x + k, 3, 5, 44) - .5f))), was = top[x + k]; for (int d = 0; d < cut; d++) at[(was - d) * W + x + k] = 0; top[x + k] = was - cut; least = Math.Min(least, top[x + k]); for (int d = 0; d < 2; d++) made[(top[x + k] - d) * W + x + k] = (byte)id; }
        int cx = x + side * (l - 5); for (int v = 0; v <= 5; v++) for (int u = -5; u <= 5; u++) if (u * u / 28f + (v - 2.4f) * (v - 2.4f) / 7.5f < 1 && top[cx] + 1 + v > top[cx + u]) made[(top[cx] + 1 + v) * W + cx + u] = (byte)id; s.spots.Add((cx, top[cx] + 1)); (s.x0, s.x1, s.y0, s.y1) = (x - l, x + l, least, top[x] + 7); rooms.Add((s.x0, s.y0, s.x1, s.y1, s.kind));
    }
    Site New(string kind, float rind = 3) { var s = new Site { kind = kind, rind = rind, seed = dice.Of(1, 1 << 24) }; sites.Add(s); return s; }
    // a floor that goes up and down by steps, each a short slope
    static Func<float, float> Steps(List<(int x, float y)> cuts, float long_) => x => { float f = cuts[0].y; for (int k = 1; k < cuts.Count; k++) f += (cuts[k].y - cuts[k - 1].y) * Math.Clamp((x - cuts[k].x + long_ / 2) / long_, 0, 1); return f; };
    // long and nearly straight, but it steps up or down with the vein; shafts that fall into it or out of it
    void Mine(int cx, int cy)
    {
        var s = New("mina"); int len = whole ? dice.Of(150, 174) : dice.Of(108, 178), x0 = whole ? starts : cx - len / 2, x1 = x0 + len, steps = dice.Of(1, 4); var cuts = new List<(int x, float y)> { (x0, cy) }; int y = cy; for (int k = 1; k <= steps; k++) { y += (dice.Chance(.5f) ? 1 : -1) * dice.Of(2, 5); cuts.Add((x0 + (int)(len * (k + dice.Of(-.3f, .3f)) / (steps + 1f)), y)); }
        s.floor = Steps(cuts, 12); int shafts = dice.Of(3, 6); for (int k = 0; k < shafts; k++)
        {
            float sx = x0 + 12 + (len - 24) * (k + dice.Of(.15f, .85f)) / shafts, lean = dice.Of(-13f, 13f), far = dice.Of(13f, 24f); bool up = dice.Chance(.7f); float b = s.floor(sx), ey = up ? b + 8 + far : b - far; Hollow(s, Tube(sx, b + 4, sx + lean, ey, dice.Of(2.4f, 3.2f)), .4f); s.spots.Add((sx, up ? 1 : -1));
            if (dice.Chance(.45f)) Hollow(s, Tube(sx + lean, ey, sx + lean + (dice.Chance(.5f) ? 1 : -1) * dice.Of(6f, 13f), ey + dice.Of(-3f, 3f), dice.Of(3f, 4.6f)), .8f); else Door(s, sx + lean, ey, 0, up ? 1 : -1, 2.8f);
        }
        if (whole) { s.side = 1; Door(s, x0, s.floor(x0) + 3.4f, -1, 0); }
        var floor = s.floor; Hollow(s, (x, v) => Math.Max(Math.Max(floor(x) - .5f - v, v - floor(x) - 7.1f), Math.Max(x0 - x, x - x1)), .09f); if (!whole) s.side = dice.Chance(.5f) ? 1 : -1; float ex = s.side > 0 ? x1 : x0; Door(s, ex, floor(ex) + 3.4f, s.side, 0); (s.a, s.b) = (x0, x1); s.says = len * Point + " de largo, " + shafts + " pozos"; Cut(s, x0 - 26, cy - 46, x1 + 26, cy + 52, Is.Rock, 0);
    }
    // chambers that run into each other, wide and low, none like another; galleries that leave it, and pits over it
    void Nest(int cx, int cy)
    {
        bool large = !sites.Exists(o => o.kind == "nido") || dice.Chance(whole ? .25f : .4f); var s = New("nido", 4.5f); s.large = large; float w = large ? dice.Of(60f, 84f) : dice.Of(36f, 48f), h = large ? dice.Of(15f, 21f) : dice.Of(10.5f, 13.5f); int bellies = large ? dice.Of(4, 6) : 3; var b = new List<(float x, float y, float rx, float ry)>(); for (int k = 0; k < bellies; k++) b.Add((cx - w / 2 + w * (k + dice.Of(.25f, .75f)) / bellies, cy + dice.Of(-.22f, .22f) * h, w / bellies * dice.Of(.7f, 1.15f), h * dice.Of(.34f, .56f)));
        Hollow(s, (x, y) => { float d = 99; foreach (var (bx, by, rx, ry) in b) d = Math.Min(d, (MathF.Sqrt((x - bx) * (x - bx) / (rx * rx) + (y - by) * (y - by) / (ry * ry)) - 1) * ry); return d; }, .9f); for (int k = 1; k < b.Count; k++) Hollow(s, Tube(b[k - 1].x, b[k - 1].y, b[k].x, b[k].y, 3.6f), .5f);      // (so that none is shut off from the next)
        int arms = large ? dice.Of(3, 5) : 2; for (int k = 0; k < arms; k++) { int side = k % 2 == 0 ? 1 : -1; var from = side > 0 ? b[^1] : b[0]; float ex = from.x + side * dice.Of(24f, 44f), ey = from.y + dice.Of(-9f, 9f), mx = (from.x + ex) / 2, my = (from.y + ey) / 2 + dice.Of(-4f, 4f), r = dice.Of(3.4f, 4.2f); Hollow(s, Tube(from.x, from.y, mx, my, r), .6f); Hollow(s, Tube(mx, my, ex, ey, r), .6f); s.spots.Add((ex, ey)); Door(s, ex, ey, side, 0); }
        int pits = large ? dice.Of(2, 5) : dice.Of(1, 3); for (int k = 0; k < pits; k++) { var from = b[dice.Of(0, b.Count)]; float lean = dice.Of(-8f, 8f), far = dice.Of(10f, 20f); Hollow(s, Tube(from.x, from.y, from.x + lean, from.y + from.ry + far, dice.Of(2.2f, 2.9f)), .5f); s.pits.Add((from.x + lean, from.y + from.ry + far - 1)); }
        (s.a, s.b, s.mid) = (b[0].x - b[0].rx * .7f, b[^1].x + b[^1].rx * .7f, cy); s.says = (large ? "grande, " : "chico, ") + arms + " túneles, " + pits + " pozos"; Cut(s, (int)(cx - w / 2 - 66), cy - 34, (int)(cx + w / 2 + 66), cy + 46, Is.Rock, 0);
    }
    // a cave with an even floor and a roof that is not
    void Camp(int cx, int cy)
    {
        var s = New("campamento"); float w = dice.Of(whole ? 58f : 42f, 76f); if (whole) cx = starts + (int)(w / 2) + 5; float low = cy - 6, peak = dice.Of(-.3f, .3f) * w, h = dice.Of(12f, 18f), y0 = cy; Hollow(s, (x, y) => { float t = (x - cx) / (w / 2), roof = h * MathF.Pow(Math.Max(0, 1 - Math.Abs(t)), .42f) * (.72f + .4f * MathF.Exp(-(x - cx - peak) * (x - cx - peak) / (w * w * .06f))), f = low + (Perlin(x, y0 + .5f, 21, 21, seed * 31 + 45) - .5f) * 5; return Math.Max(f - y, y - f - roof); }, .4f);
        foreach (int side in new[] { -1, 1 }) if (side < 0 || whole || dice.Chance(.7f)) { float ex = cx + side * (w / 2 + 5); Hollow(s, Tube(cx + side * w * .36f, low + 3.8f, ex, low + 3.8f, 3.6f), .4f); Door(s, ex, low + 3.8f, side, 0); } (s.a, s.b, s.mid) = (cx - w / 2 + 3, cx + w / 2 - 3, low + 3); s.says = (int)w * Point + " de ancho"; Cut(s, (int)(cx - w / 2 - 24), cy - 18, (int)(cx + w / 2 + 24), cy + 26, Is.Rock, 0);
    }
    void CaveIn(int cx, int cy)
    {
        var s = New("derrumbe"); float len = dice.Of(52f, 88f), tilt = dice.Of(-3f, 3f), plug = dice.Of(9f, 21f), part = dice.Of(.55f, .72f), ax = cx - len / 2, bx = cx + len / 2, px = ax + len * part, py = cy + tilt * (part * 2 - 1), r = dice.Of(3.6f, 4.4f); Hollow(s, Tube(ax, cy - tilt, bx, cy + tilt, r), .55f); Hollow(s, (x, y) => MathF.Sqrt((x - px) * (x - px) / 1.3f + (y - py - 4) * (y - py - 4)) - plug * .5f, 1);
        float half = plug * .7f; s.shapes.Add(((x, y) => Math.Max(Math.Abs(x - px) - half, y - (py - 4 + (9 + plug * .3f) * (1 - (x - px) * (x - px) / (half * half)))), .45f, true)); plugs.Add((sites.Count, (int)(px + half))); Door(s, ax, cy - tilt, -1, 0); (s.a, s.b, s.mid) = (ax, bx, cy); s.spots.Add((px, half)); s.says = "tapón de " + (int)(plug * 1.4f) * Point; Cut(s, (int)ax - 12, cy - 24, (int)bx + 12, cy + 32, Is.Rock, 0);
    }
    readonly List<(int site, int from)> plugs = new List<(int, int)>();
    // what people built: straight, but of rooms of different sizes and heights, and with a corner or two that the rock has taken back
    void Built(string kind, int cx, int cy)
    {
        var s = New(kind, 3.4f); int f = cy - 6, x, way; void Part(int x0, int y0, int x1, int y1) { s.parts.Add((x0, y0, x1, y1)); Hollow(s, Box(x0, y0, x1, y1), 0); }
        if (kind == "puesto") { int a = dice.Of(26, 44), c = dice.Of(18, 36); x = whole ? starts : cx - (a + c) / 2; bool first = dice.Chance(.5f); int ha = dice.Of(11, 14), hc = dice.Of(9, 11); Part(x, f, x + a, f + (first ? ha + 10 : ha)); Part(x + a, f, x + a + c, f + (first ? hc : hc + 10)); way = f; s.wall = Core.Mat.Plating; s.says = "dos pisos en una parte"; }
        else if (kind == "deposito") { int a = dice.Of(30, 50), c = dice.Of(22, 40); x = whole ? starts : cx - (a + c) / 2; int low = dice.Of(5, 9); f = cy; bool first = dice.Chance(.5f); Part(x, first ? f - low - 5 : f - 4, x + a, f + dice.Of(11, 14)); Part(x + a, first ? f - 4 : f - low - 5, x + a + c, f + dice.Of(8, 13)); way = f; int which = dice.Of(0, 3); s.liquid = which == 0 ? Core.Mat.Acid : which == 1 ? Core.Mat.Oil : Core.Mat.Water; s.full = f - dice.Of(2, 5) - .5f; s.wall = which == 0 || dice.Chance(.5f) ? Core.Mat.Concrete : Core.Mat.Rusted; s.says = (a + c) * Point + " de ancho, " + Core.Material.All[(int)s.liquid].name; }
        else { int n = dice.Of(2, whole ? 4 : 5); var wide = new int[n]; int all = 0; for (int k = 0; k < n; k++) all += wide[k] = dice.Of(17, 33); x = whole ? starts : cx - all / 2; for (int k = 0; k < n; k++) { Part(x, f, x + wide[k], f + dice.Of(8, 13)); x += wide[k]; } way = f; s.wall = Core.Mat.Tile; s.says = n + " salas"; }
        // (what fell in)
        for (int n = dice.Of(1, 3); n > 0; n--) { var p = s.parts[dice.Of(0, s.parts.Count)]; float qx = dice.Chance(.5f) ? p.x0 + dice.Of(3f, 9f) : p.x1 - dice.Of(3f, 9f), qy = p.y1 + 1, r = Math.Min(dice.Of(3.5f, 6f), (p.y1 - way - 6) * 1.1f); if (r > 1) s.shapes.Add(((u, v) => MathF.Sqrt((u - qx) * (u - qx) / 2 + (v - qy) * (v - qy)) - r * .8f, .5f, true)); }
        foreach (int side in new[] { -1, 1 }) { if (side > 0 && !whole && (kind == "laboratorio" || dice.Chance(.35f))) continue; int ex = side < 0 ? s.parts[0].x0 : s.parts[^1].x1, to = ex + side * 7; Hollow(s, Box(Math.Min(ex, to), way, Math.Max(ex, to), way + 6), 0); s.doors.Add((to, way + 3)); s.outs.Add((side, 0)); } s.floor = _ => way; Cut(s, s.parts[0].x0 - 12, cy - 24, s.parts[^1].x1 + 12, cy + 40, Is.Wall, 1.3f);
    }
    // where somebody saw to the suits, once: one room with the pod at its back, and what was a store beside it, half come down
    void Workshop(int cx, int cy)
    {
        var s = New("taller", 3.4f); s.wall = Core.Mat.Rusted; int f = cy - 7, wide = dice.Of(28, 38), side = s.side = dice.Chance(.5f) ? 1 : -1, x0 = cx - wide / 2, x1 = x0 + wide, high = dice.Of(17, 20), more = dice.Of(9, 16); void Part(int a, int b, int up) { s.parts.Add((a, f, b, f + up)); Hollow(s, Box(a, f, b, f + up), 0); } if (side < 0) Part(x0 - more, x0, dice.Of(8, 11)); Part(x0, x1, high); if (side > 0) Part(x1, x1 + more, dice.Of(8, 11));
        s.spots.Add((cx - side * dice.Of(0, wide / 2 - 9), f)); float qx = side > 0 ? x1 + more - 3 : x0 - more + 3, qy = f + 11, r = dice.Of(3.5f, 5.5f); s.shapes.Add(((u, v) => MathF.Sqrt((u - qx) * (u - qx) / 2 + (v - qy) * (v - qy)) - r, .5f, true));
        foreach (int end in new[] { -1, 1 }) { if (end == side && dice.Chance(.6f)) continue; int ex = end < 0 ? s.parts[0].x0 : s.parts[^1].x1, to = ex + end * 7; Hollow(s, Box(Math.Min(ex, to), f, Math.Max(ex, to), f + 6), 0); s.doors.Add((to, f + 3)); s.outs.Add((end, 0)); } s.floor = _ => f; s.says = wide * Point + " de ancho"; Cut(s, s.parts[0].x0 - 12, cy - 24, s.parts[^1].x1 + 12, cy + 40, Is.Wall, 1.3f);
    }
    // where the way out is: not of this place, and nothing here breaks it. The floor goes up by steps to where the ring stands, a little to one side; and at each way in there is a veil, that lets only him through
    public const int PodsWide = 45;                                  // points that the three of them take up
    void Threshold(int cx, int cy)
    {
        var s = New("portal", 6); s.wall = Core.Mat.Sill; int w = dice.Of(128, 151), x0 = cx - w / 2, x1 = x0 + w, side = s.side = dice.Chance(.5f) ? 1 : -1, px = cx - side * (int)(dice.Of(.17f, .23f) * w), l = dice.Of(9, 16), r = dice.Of(9, 16); var cuts = new List<(int x, float y)> { (x0, cy + dice.Of(-1, 2)), (px - l - dice.Of(5, 10), cy + 1), (px - l, cy + 3), (px + r, cy + dice.Of(1, 3)), (px + r + dice.Of(5, 10), cy + dice.Of(-1, 1)) };
        var floor = s.floor = Steps(cuts, 3); float peak = dice.Of(8f, 12f), wide = w * dice.Of(.17f, .26f), lean = dice.Of(-3f, 3f); Hollow(s, (x, y) => { float roof = cy + 17 + peak * MathF.Exp(-(x - px - lean) * (x - px - lean) / (wide * wide)) + (Perlin(x, cy + .5f, 15, 15, seed * 31 + 48) - .5f) * 8; return Math.Max(Math.Max(floor(x) - .5f - y, y - roof), Math.Max(x0 - x, x - x1)); }, .10f);
        for (int n = dice.Of(1, 3); n > 0; n--) { bool left = dice.Chance(.5f); float nx = left ? dice.Of(x0 + 6f, px - 15f) : dice.Of(px + 15f, x1 - 6f), ny = cy + dice.Of(17f, 23f); Hollow(s, Tube(nx, floor(nx) + 5, nx + dice.Of(-5f, 5f), ny, dice.Of(2.6f, 4f)), .5f); }      // niches in the roof
        foreach (int end in new[] { -1, 1 }) { int ex = end < 0 ? x0 : x1, fl = (int)MathF.Round(floor(ex)), to = ex + end * 9; Hollow(s, Box(Math.Min(ex, to), fl, Math.Max(ex, to), fl + 5), 0); s.doors.Add((to, fl + 3)); s.outs.Add((end, 0)); s.veils.Add((ex + end * 4, fl)); }
        (s.a, s.b) = (x0, x1); portal = (px, (int)MathF.Round(floor(px))); s.spots.Add((px, floor(px))); s.says = w * Point + " de ancho";
        // (and to the longer side of it, on the level, the three pods: see Pods)
        int near = (side > 0 ? r : l) + 13 + PodsWide / 2, far = (side > 0 ? x1 - px : px - x0) - 7 - PodsWide / 2, pods = px + side * dice.Of(near, Math.Max(near + 1, far)); s.spots.Add((pods, floor(pods)));
        // and to the other, who takes the gold
        int idol = px - side * ((side > 0 ? l : r) + 10 + dice.Of(7, 12)); s.spots.Add((idol, floor(idol))); Cut(s, x0 - 16, cy - 12, x1 + 16, cy + 50, Is.Hard, 6);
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
    // from any of some points to the nearest that will do, about what is built: straight, or, where that does not get there, by the very way it was found
    void Through(List<int> ends, Func<int, bool> will, bool straight)
    {
        var from = new int[at.Length]; Array.Fill(from, -1); bool Shut(int x, int y) { for (int v = 0; v < HisH; v++) for (int u = -1; u <= 1; u++) { int i = (y + v) * W + x + u; if (kept[i] && at[i] != 0) return true; } return false; }      // (he would not fit there, however much is dug)
        var open = new Queue<int>(); foreach (int i in ends) { from[i] = i; open.Enqueue(i); }
        while (open.TryDequeue(out int i))
        {
            if (will(i)) { int e = i; while (from[e] != e) { if (!straight) Dig(e % W, e / W + 2, 4, 4.2f); e = from[e]; } if (straight) Link(e % W, e / W, i % W, i / W, 4.6f); return; }
            foreach (int j in new[] { i + 1, i - 1, i + W, i - W }) { int x = j % W, y = j / W; if (x <= Edge + 4 || x >= W - Edge - 5 || y <= Edge + 4 || y > top[x] || from[j] >= 0 || !will(j) && Shut(x, y)) continue; from[j] = i; open.Enqueue(j); }
        }
    }
    // out of a door, and then to the nearest cave there is that way
    void Doors(Site s)
    {
        for (int n = 0; n < s.outs.Count; n++)
        {
            float x = s.doors[n].x, y = s.doors[n].y; var (ux, uy) = s.outs[n]; for (int k = 0; k < 5; k++) { Dig(x, y, 3.8f, 3.8f); x += ux; y += uy; }
            var best = (x: -1, y: -1); float least = float.MaxValue; for (int v = -130; v <= 130; v += 2) for (int u = -170; u <= 170; u += 2) { int X = (int)x + u, Y = (int)y + v; if (X < Edge + 4 || X > W - Edge - 4 || Y < Edge + 4 || Y > H - Edge - 9 || at[Y * W + X] != 0 || kept[Y * W + X] || Y > top[X]) continue; if (at[(Y + 3) * W + X] != 0 || at[(Y - 3) * W + X] != 0) continue; if (u * ux + v * uy < 3 || u * u + v * v < 90) continue; float far = u * u + v * v * 3.2f; if (far < least) (least, best) = (far, (X, Y)); } if (best.x >= 0) Link(x, y, best.x, best.y, dice.Of(3.9f, 5.2f));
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
    bool Closed(int i) { if (made[i] == 0) return false; foreach (var (site, from) in plugs) if (made[i] == site && i % W >= from) return true; return false; }

    // ledges in the shafts that are too high to go up at one go: on one side and then on the other, never across it
    void Rest()
    {
        for (int turn = 0; turn < 40; turn++)
        {
            var fits = Fits(); var spent = Reach(portal, out _, fits); int put = 0, side = 1;
            // where he comes to the end of his tank with more shaft over him
            for (int y = H - Edge - 8; y > Edge && put < 60; y--) for (int x = Edge + 4; x < W - Edge - 4; x++)
            {
                int i = y * W + x; if (y > top[x] - 2 || float.IsInfinity(spent[i]) || spent[i] < Tank - Up * 6 || !fits[i + W] || !float.IsInfinity(spent[i + W * 4])) continue; int l = x, r = x; while (at[y * W + l] == 0) l--; while (at[y * W + r] == 0) r++; int wide = r - l - 1; if (wide > 70) { int a = x - 7; if (Ledge(a, a + 13, y - 3)) put++; x = r + 40; continue; }
                int long_ = Math.Clamp(wide / 2, 3, 12); side = -side; if (side > 0 ? Ledge(l + 1, l + long_, y - 3) : Ledge(r - long_, r - 1, y - 3)) put++; x = r + 30;
            }
            if (put == 0) return;
        }
        bool Ledge(int x0, int x1, int y) { bool any = false; for (int v = 0; v < 2; v++) for (int x = x0; x <= x1; x++) { int i = (y - v) * W + x; if (!kept[i] && y <= top[x] && at[i] == 0) { at[i] = (byte)Is.Rock; any = true; } } return any; }      // (in what was built there is no putting any)
    }

    public float share; public int points;                           // how much of what is open he can get to, both ways; and how much there is
    // it can be done, down and up again; and where it could not, a way is opened between what he reaches and what he does not
    bool Open_()
    {
        for (int turn = 0; turn < 9; turn++)      // (what is not open by then is sooner made anew)
        {
            var fits = Fits(); var down = Reach(start, out _, fits); var up = Reach(portal, out _, fits); int all = 0, both = 0; bool Both(int i) => !float.IsInfinity(down[i]) && !float.IsInfinity(up[i]); for (int i = 0; i < fits.Length; i++) { if (!fits[i] || i / W > top[i % W] || Closed(i)) continue; all++; if (Both(i)) both++; }
            points = all; share = both / (float)Math.Max(1, all); int s = start.y * W + start.x, p = portal.y * W + portal.x; while ((at[s] != 0 || !fits[s]) && s < fits.Length - W * 9) s += W; while (!fits[p] && p < fits.Length - W * 9) p += W; bool goes = !float.IsInfinity(down[p]), comes = !float.IsInfinity(up[s]); var lost = sites.FindAll(o => o.outs.Count > 0 && !o.doors.Exists(d => { for (int v = -4; v <= 4; v++) for (int u = -3; u <= 3; u++) if (Both(Math.Clamp(d.y + v, 1, H - 9) * W + Math.Clamp(d.x + u, 1, W - 2))) return true; return false; })); if (goes && comes && share > .96f && lost.Count == 0) { var way = Route(start, portal); if (way != null) ways.Add(way); return way != null; }
            // where he begins and the way out do not meet: what he reaches of the one goes on to the nearest of the other. Without this there is nothing to join the rest to
            if (both == 0 && !apart) { var ends = new List<int>(); for (int i = 0; i < at.Length; i++) if (!float.IsInfinity(down[i])) ends.Add(i); Through(ends, i => !float.IsInfinity(up[i]), turn == 0); Rest(); continue; }
            // the structures he does not get to, by one of their doors
            foreach (var o in lost)
            {
                int n = dice.Of(0, o.doors.Count), x = o.doors[n].x + o.outs[n].x * 5, y = o.doors[n].y + o.outs[n].y * 5, to = -1; if (turn > 1 && !apart) { Through(new List<int> { y * W + x }, Both, false); continue; } float least_ = float.MaxValue; for (int v = -140; v <= 140; v += 2) for (int u = -200; u <= 200; u += 2) { int X = x + u, Y = y + v; if (X < Edge || X >= W - Edge || Y < Edge || Y >= H - 9 || u * o.outs[n].x + v * o.outs[n].y < 0 || !Both(Y * W + X)) continue; float d = u * u + v * v * 4; if (d < least_) (least_, to) = (d, Y * W + X); }
                if (to >= 0) Link(x, y, to % W, to / W, 4.8f);
            }
            // the largest parts of what he does not get to, each by the nearest point he does
            var seen = new bool[fits.Length]; var parts = new List<List<int>>(); for (int i = 0; i < fits.Length; i++) { if (!fits[i] || seen[i] || Both(i) || i / W > top[i % W] || Closed(i)) continue; var part = new List<int> { i }; seen[i] = true; for (int k = 0; k < part.Count; k++) foreach (int j in new[] { part[k] + 1, part[k] - 1, part[k] + W, part[k] - W }) if (j >= 0 && j < fits.Length && fits[j] && !seen[j] && !Both(j)) { seen[j] = true; part.Add(j); } if (part.Count > 120) parts.Add(part); }
            parts.Sort((p_, q) => q.Count.CompareTo(p_.Count)); int linked = 0; foreach (var most in parts)
            {
                if (linked == 10) break; int a = -1, b = -1; float least = float.MaxValue; for (int k = 0; k < most.Count; k += Math.Max(1, most.Count / 120)) { int i = most[k], x = i % W, y = i / W; for (int v = -60; v <= 60; v += 3) for (int u = -90; u <= 90; u += 3) { int X = x + u, Y = y + v; if (X < Edge || X >= W - Edge || Y < Edge || Y >= H - 9 || !Both(Y * W + X)) continue; float d = u * u + v * v * 2.4f; if (d < least) (least, a, b) = (d, i, Y * W + X); } }
                if (a >= 0) { linked++; Link(a % W, a / W, b % W, b / W, 4.6f); }
            }
            if (linked == 0 && lost.Count == 0) return goes && comes && share > .85f; Rest();
        }
        return false;
    }

    // ---- the altars, with a module or a weapon on each: on the floor of the caves, where he gets to and there is room, and as far from each other as they can be, so that there are some all along and all the way down
    public readonly List<(int x, int y, bool large, int seed)> altars = new List<(int, int, bool, int)>(); public const int AltarsNear = 34;      // points between any two, at the least
    void Altars()
    {
        var reach = Reach(start, out _); var all = new List<(int x, int y)>(); for (int y = Edge + 3; y < Surface; y++) for (int x = Edge + 6; x < W - Edge - 6; x++)
        {
            int i = y * W + x; if (at[i] != 0 || at[i - W] == 0 || y > top[x] - 16 || float.IsInfinity(reach[i])) continue; bool even = true; for (int u = -3; u <= 3 && even; u++) { even = at[i - W + u] != 0; for (int v = 0; v < 8 && even; v++) even = at[i + v * W + u] == 0; } if (!even) continue;
            bool own = false; foreach (var s in sites) own |= x > s.x0 - 6 && x < s.x1 + 6 && y > s.y0 - 6 && y < s.y1 + 6; if (!own) all.Add((x, y));
        }
        int many = dice.Of(22, 29); for (int tries_ = 0; altars.Count < many && tries_ < 80 && all.Count > 0; tries_++)
        {
            (int x, int y) best = default; float most = -1; for (int n = 0; n < 24; n++) { var p = all[dice.Of(0, all.Count)]; float near = 9999; foreach (var o in altars) near = Math.Min(near, MathF.Sqrt((p.x - o.x) * (p.x - o.x) + (p.y - o.y) * (p.y - o.y) * 2)); if (near > most) (most, best) = (near, p); } if (most < AltarsNear) continue; altars.Add((best.x, best.y, dice.Chance(.3f), dice.Of(1, 1 << 24)));
        }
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
        for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { uint h = (uint)((X0 + x) * 374761393 + (Y0 + y) * 668265263); h = (h ^ h >> 15) * 2246822519u; all[N * N + y * N + x] = (byte)(h >> 17); }
        for (int py = 0; py < P; py++) for (int px = 0; px < P; px++)
        {
            int gx = X0 / Point + px, gy = Y0 / Point + py, i = gy * W + gx; var is_ = (Is)at[i]; bool same = true; for (int v = -3; v <= 3 && same; v++) for (int u = -3; u <= 3; u++) { int X = gx + u, Y = gy + v; bool rock = at[Math.Clamp(Y, 0, H - 1) * W + Math.Clamp(X, 0, W - 1)] != 0; if (rock != (is_ != Is.Open)) { same = false; break; } }
            if (made[i] > 0 && sites[made[i] - 1] is { shapes.Count: > 0 } site) { if (!Inside(site, all, px * Point, py * Point, X0, Y0)) continue; }
            else
            if (kept[i] || same) { if (is_ == Is.Open) continue; if (is_ != Is.Rock) { byte m = (byte)(is_ == Is.Hard ? Core.Mat.Steel : Core.Mat.Metal); for (int v = 0; v < Point; v++) for (int u = 0; u < Point; u++) all[(py * Point + v) * N + px * Point + u] = m; continue; } }
            for (int v = 0; v < Point; v++) for (int u = 0; u < Point; u++)
            {
                int x = X0 + px * Point + u, y = Y0 + py * Point + v, to = (py * Point + v) * N + px * Point + u; if (all[to] == Late) all[to] = 0; else if (made[i] > 0 && sites[made[i] - 1].shapes.Count > 0) continue; bool rock = same || kept[i] && made[i] == 0;
                if (!rock)
                {
                    float wx = x + (Noise(x, y, 43, 10) - .5f) * 17, wy = y + (Noise(x, y, 43, 11) - .5f) * 17, fx = Math.Clamp((wx + .5f) / Point - .5f, 0, W - 1.001f), fy = Math.Clamp((wy + .5f) / Point - .5f, 0, H - 1.001f); int ax = (int)fx, ay = (int)fy, k = ay * W + ax; fx -= ax; fy -= ay;
                    float f = ((s[k] * (1 - fx) + s[k + 1] * fx) * (1 - fy) + (s[k + W] * (1 - fx) + s[k + W + 1] * fx) * fy) / 255; rock = f + (Noise(x, y, 15, 12) - .5f) * .34f + (Noise(x, y, 5, 13) - .5f) * .16f > .5f && !Clear_(x, y);
                }
                if (!rock) continue; int kx = x + (int)((Noise(x, y, 40, 14) - .5f) * 40), ky = y + (int)((Noise(x, y, 40, 15) - .5f) * 40); all[(py * Point + v) * N + px * Point + u] = (byte)(made[i] > 0 && sites[made[i] - 1].kind == "capsula" && y > (top[gx] + 1) * Point - 5 - 15 * Perlin(x, .5f, 24, 9, seed & 0xffff) ? Core.Mat.Glazed : Native(x, y, kx, ky));
            }
        }
        return all;
    }

    // the stone of the place, or a vein of ore by a mine
    List<Site> mines; Core.Mat Native(int x, int y, int kx, int ky) { foreach (var s in mines ??= sites.FindAll(o => o.kind == "mina")) if (x / Point > s.x0 - 5 && x / Point < s.x1 + 5 && y / Point > s.y0 - 4 && y / Point < s.y1 + 4 && Perlin(x, y, 47, 25, s.seed & 0xffff) > .74f) return Ore(s, x); return StoneAt(kx / Point, ky / Point); }
    public static Core.Mat Ore(Site s, int x) => ((s.seed >> 4) % 3, Perlin(x, .5f, 300, 9, s.seed & 0xfff) > .62f) switch { (0, false) or (1, true) => Core.Mat.Gold, (1, false) or (2, true) => Core.Mat.Copper, _ => Core.Mat.Silver };
    // a point of one of the structures, by its shapes
    const byte Late = 255;      // (a cell so far out in its rind that it is as the ground about it is)
    bool Inside(Site s, byte[] all, int u0, int v0, int X0, int Y0)
    {
        const int N = Core.Cells.Zone; bool late = false; for (int v = v0; v < v0 + Point; v++) for (int u = u0; u < u0 + Point; u++)
        {
            int x = X0 + u, y = Y0 + v; float X = (x + .5f) / Point - .5f, Y = (y + .5f) / Point - .5f, d = Deep(s, X, Y, out bool full); Core.Mat m;
            if (!full && (d < 0 || d < 1.3f && Clear_(x, y))) { if (Y >= s.full || s.meets != null && (X < s.pool0 - 1 || X > s.pool1 + 1)) continue; m = s.liquid; } else if (d > s.rind - 1.1f && !full) { all[v * N + u] = Late; late = true; continue; }
            else if (full && s.stuff.Count > 0 && Of(s, X, Y) is Core.Mat stuff && stuff != 0) m = stuff; else if (full && s.kind == "derrumbe") m = Heap(s, x, y); else if (s.wall == Core.Mat.Sill) m = s.wall; else if (s.wall != 0 && !full && d < 1.25f) m = s.wall; else if (s.kind == "nido" && d < .5f + 3.6f * Perlin(x, y, 34, 27, s.seed & 0xffff)) m = Core.Mat.Resin;
            else { int kx = x + (int)((Noise(x, y, 40, 14) - .5f) * 40), ky = y + (int)((Noise(x, y, 40, 15) - .5f) * 40); m = Native(x, y, kx, ky); if (full && Perlin(x, y, 11, 8, 77) > .5f) m = Core.Mat.Rock; } all[v * N + u] = (byte)m;
        }
        return late;
    }
    Core.Mat Of(Site s, float x, float y) { float worn = Worn(x, y) * .2f; foreach (var (of, mat) in s.stuff) if (of(x, y) + worn < 0) return mat; return 0; }
    // what fell: stones of all sizes and, between them, what is loose
    static Core.Mat Heap(Site s, int x, int y)
    {
        int cx = x / 19, cy = y / 15; float near = 9, next = 9; int who = 0; for (int b = cy - 1; b <= cy + 1; b++) for (int a = cx - 1; a <= cx + 1; a++) { float px = (a + .15f + .7f * Skin.Hash(a, b, s.seed & 0xffff)) * 19, py = (b + .15f + .7f * Skin.Hash(a, b, s.seed >> 5 & 0xffff)) * 15, dx = (x - px) / 19, dy = (y - py) / 15, d = MathF.Sqrt(dx * dx + dy * dy); if (d < near) { next = near; near = d; who = a * 31 + b * 7; } else if (d < next) next = d; }
        float h = Skin.Hash(who, 3, s.seed & 0xffff); return next - near > .05f + .15f * h ? h < .55f ? Core.Mat.Rock : h < .8f ? Core.Mat.Granite : Core.Mat.Dirt : Perlin(x, y, 15, 10, 31) > .55f ? Core.Mat.Soil : Core.Mat.Gravel;
    }

    // ---- to be looked at
    // what a map of it looks like from outside: the stones, what is hollow with the wall behind it, and the print of each thing in it
    static readonly Dictionary<string, uint> Prints = new Dictionary<string, uint> { ["inicio"] = 0x5ac8ff, ["portal"] = 0xd24bff, ["capsula"] = 0xff7a2a, ["mina"] = 0xf4d03a, ["nido"] = 0xe0433a, ["taller"] = 0xffa040, ["puesto"] = 0x3f7dff, ["campamento"] = 0x58d05a, ["derrumbe"] = 0xf5f0e0, ["deposito"] = 0x27d6c4, ["laboratorio"] = 0xb6ff4a };
    public Texture2D Picture()
    {
        var t = new Texture2D(W, H); static Color Of_(uint c) => new Color((c >> 16) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f); for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
        {
            int i = y * W + x; float n = Skin.Value(x, y, 3, 3, 5) - .5f; Color c; if (y > top[x] && at[i] == 0) c = Color.Lerp(new Color(.30f, .36f, .62f), new Color(.05f, .06f, .16f), (y - Surface) / (float)(H - Surface)); else { c = Of_(StoneAt(x, y) switch { Core.Mat.Dirt => 0x7a5a42u, Core.Mat.Granite => 0x8f6f78u, Core.Mat.Obsidian => 0x40384fu, _ => 0x71767eu }); if (at[i] == 0) c = new Color(c.r * .30f, c.g * .30f, c.b * .32f); else { c = new Color(c.r * (1 + n * .22f), c.g * (1 + n * .22f), c.b * (1 + n * .22f)); if (at[i + W] == 0) c = Color.Lerp(c, new Color(.95f, .95f, .9f), .18f); } }
            if (made[i] > 0) { var s = sites[made[i] - 1]; var p = Of_(Prints.TryGetValue(s.kind, out uint print) ? print : 0xd8dce0); bool open = at[i] == 0; c = s.kind == "capsula" ? p : Color.Lerp(c, p, open ? .86f : .34f); } t.SetPixel(x, y, c);
        }
        foreach (var (x, y, _, wide, _) in meets) for (int u = -wide / 2; u <= wide / 2; u++) for (int v = 0; v < 2; v++) t.SetPixel(x + u, y - v, new Color(.94f, .5f, .75f)); return t;
    }

    // with --maps: so many of them, from that seed on, as pictures, and what each is like in the log
    public static int Show(string folder, int seed, int many)
    {
        Directory.CreateDirectory(folder); for (int s = seed; s < seed + many; s++)
        {
            var c = System.Diagnostics.Stopwatch.StartNew(); Map m; try { m = new Map(s); } catch (InvalidOperationException e) { Program.Log("MAPA " + s + " NO: " + e.Message); continue; } double took = c.Elapsed.TotalMilliseconds; File.WriteAllBytes(Path.Combine(folder, "mapa-" + s + ".png"), m.Picture().EncodeToPNG());
            // how far one goes along and how far up, in what is open; the steps of the way; and how near two things are
            var fits = m.Fits(); long runX = 0, runY = 0; int nx = 0, ny = 0, open = 0, under = 0; for (int y = 0; y < H; y++) for (int x = 0, l = 0; x < W; x++) { if (y <= m.top[x]) { under++; if (m.at[y * W + x] == 0) open++; } if (fits[y * W + x] && y < m.top[x] - 6) l++; else if (l > 0) { runX += l * l; nx += l; l = 0; } } for (int x = 0; x < W; x++) for (int y = 0, l = 0; y < H; y++) { if (fits[y * W + x] && y < m.top[x] - 6) l++; else if (l > 0) { runY += l * l; ny += l; l = 0; } }
            int along = 0, up = 0; for (int k = 1; k < m.ways[^1].Count; k++) if (m.ways[^1][k].x != m.ways[^1][k - 1].x) along++; else up++; int nearest = 9999; string who = ""; for (int a = 0; a < m.sites.Count; a++) for (int b = a + 1; b < m.sites.Count; b++) { var p = m.sites[a]; var q = m.sites[b]; int gx = Math.Max(0, Math.Max(p.x0 - q.x1, q.x0 - p.x1)), gy = Math.Max(0, Math.Max(p.y0 - q.y1, q.y0 - p.y1)), g = (int)MathF.Sqrt(gx * gx + gy * gy); if (g < nearest) { nearest = g; who = p.kind + "-" + q.kind; } }
            Program.Log("MAPA " + s + ": " + took.ToString("0") + " ms, tried " + (m.tries + 1) + ", open " + (100f * open / under).ToString("0") + "%, he gets to " + (100 * m.share).ToString("0.0") + "%, run along " + (runX / (float)nx).ToString("0") + " up " + (runY / (float)ny).ToString("0") + ", way " + along + " along " + up + " up, nearest " + nearest + " " + who + ", " + m.megas + " large ones, " + m.meets.Count + " in the caves, " + m.altars.Count + " altars"); foreach (var p in m.sites) Program.Log("SITIO " + s + "|" + p.kind + "|" + p.x0 + "|" + (H - 1 - p.y1) + "|" + p.x1 + "|" + (H - 1 - p.y0) + "|" + p.says);
        }
        return 0;
    }
}
