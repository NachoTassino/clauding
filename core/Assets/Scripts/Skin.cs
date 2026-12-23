using System;
using System.Threading.Tasks;
using Core;
using UnityEngine;

// The texture of the solids. One picture for each, larger than the room, so that on the screen it never repeats (beyond it, it
// does, without a seam). It holds tones, not colours: a tone is a place in the material's own ramp of colours. Terrain reads it
// where each cell is, so that a hole shows the same stone cut; an object takes its piece with it. A new one is a row in `Paint`.
public static class Skin
{
    public const int W = 1024, H = 512;
    static readonly byte[][] pictures = new byte[Core.Material.All.Length][];
    static readonly Color[][] ramps = new Color[Core.Material.All.Length][];

    public static bool Has(int mat) => pictures[mat] != null;
    public static byte At(int mat, int x, int y) => pictures[mat][(y & H - 1) * W + (x & W - 1)];

    // tones 0 to 199 go up the ramp, dark to light; 200 to 255 are for its last colour, the odd one: a vein, rust
    public static Color32 Colour(int mat, byte tone)
    {
        var ramp = ramps[mat]; int top = ramp.Length - 2;
        if (tone >= 200) return Color.Lerp(ramp[top + 1] * .75f, ramp[top + 1] * 1.2f, (tone - 200) / 55f);
        float at = tone / 199f * top; int i = Mathf.Min((int)at, top - 1);
        return Color.Lerp(ramp[i], ramp[i + 1], at - i);
    }

    static Color C(uint rgb) => new Color((rgb >> 16) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f);

    // called once at the start. Not a static constructor: the threads that paint would wait for it to end, for ever
    public static void Make()
    {
        if (Has((int)Mat.Rock)) return;
        Paint(Mat.Rock, Rock, 0x282530, 0x3f3b48, 0x524d5b, 0x625d6b, 0x7a7584, 0x6e5c58);
        Paint(Mat.Wood, new Planks().Tone, 0x40260f, 0x6f4520, 0x94602e, 0xaa7339, 0xc99252, 0x5a3417);
        Paint(Mat.Metal, new Plates().Tone, 0x3b434f, 0x69778a, 0x8595a7, 0x9dadbe, 0xc9d6e2, 0x8a5a3c);
        Paint(Mat.Ice, Ice, 0x3f6f8f, 0x6fa3bd, 0x93c2d6, 0xb4dbe8, 0xe2f6fb, 0xffffff);
        Paint(Mat.Glass, Glass, 0x36514f, 0x54756f, 0x6b908a, 0x86aba3, 0xb9d8cf, 0xf0fffa);
        Paint(Mat.Coal, Coal, 0x100e13, 0x1e1b22, 0x2b2730, 0x3a3541, 0x57515f, 0x8f93a6);
        Paint(Mat.Crystal, Crystal, 0x1d163d, 0x382b6c, 0x55449a, 0x7a63c4, 0xb29df0, 0xdcc9ff);
    }

    // a tone from 0 to 1; over 1, the odd colour
    static void Paint(Mat mat, Func<int, int, float> tone, params uint[] ramp)
    {
        var p = new byte[W * H];
        Parallel.For(0, H, y =>
        {
            for (int x = 0; x < W; x++)
            {
                float t = tone(x, y);
                // in few steps, as a pixel artist would, with a breath of grain
                p[y * W + x] = t > 1 ? (byte)(200 + Mathf.Clamp01(t - 1) * 55) : (byte)(Mathf.Clamp01(Mathf.Round(t * 9) / 9 + (Hash(x, y, 99) - .5f) * .05f) * 199);
            }
        });
        pictures[(int)mat] = p; ramps[(int)mat] = Array.ConvertAll(ramp, C);
    }

    // ---- noise that meets itself at the far side
    static float Hash(int x, int y, int seed)
    {
        unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177); h = (h ^ h >> 13) * 1103515245u; return ((h ^ h >> 16) & 0xffff) / 65536f; }
    }
    static float Value(float x, float y, int wide, int high, int seed)
    {
        x = (x % W + W) % W; y = (y % H + H) % H;
        int nx = W / wide, ny = H / high, x0 = (int)(x / wide), y0 = (int)(y / high); float fx = x / wide - x0, fy = y / high - y0;
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        float V(int a, int b) => Hash(a % nx, b % ny, seed);
        return Mathf.Lerp(Mathf.Lerp(V(x0, y0), V(x0 + 1, y0), fx), Mathf.Lerp(V(x0, y0 + 1), V(x0 + 1, y0 + 1), fx), fy);
    }
    // how far the edge between two stones is, and which stone this is
    static (float edge, float id) Stones(float x, float y, int size, int seed)
    {
        x = (x % W + W) % W; y = (y % H + H) % H;
        int nx = W / size, ny = H / size; float near = 1e9f, next = 1e9f, id = 0;
        for (int b = -1; b <= 1; b++)
            for (int a = -1; a <= 1; a++)
            {
                int gx = (int)(x / size) + a, gy = (int)(y / size) + b, wx = (gx + nx) % nx, wy = (gy + ny) % ny;
                float dx = (gx + Hash(wx, wy, seed)) * size - x, dy = ((gy + Hash(wx, wy, seed + 1)) * size - y) * 1.35f, d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d < near) { next = near; near = d; id = Hash(wx, wy, seed + 2); } else if (d < next) next = d;
            }
        return (next - near, id);
    }

    // stone: big blotches of light and dark, stones of two sizes with broken cracks between, lit under each crack, a vein now and then
    static float Rock(int x, int y)
    {
        float bx = x + (Value(x, y, 32, 32, 1) - .5f) * 26 + (Value(x, y, 8, 8, 2) - .5f) * 7, by = y + (Value(x, y, 32, 32, 3) - .5f) * 26 + (Value(x, y, 8, 8, 4) - .5f) * 7;
        var (edge, id) = Stones(bx, by, 32, 5); var (small, sid) = Stones(bx + 300, by + 100, 16, 8);
        float open = Value(x, y, 64, 64, 11);                                                    // where it is more cracked
        bool crack = edge < 1.5f && Value(x, y, 16, 16, 12) > .28f, fine = small < 1.1f && open > .56f;
        if (crack) return .04f;
        float tone = .3f + Value(x, y, 128, 64, 13) * .22f + Value(x, y, 32, 16, 14) * .2f + id * .13f + (open > .56f ? (sid - .5f) * .12f : 0) + (Hash(x, y, 15) > .94f ? .13f : 0) - (Hash(x, y, 16) > .95f ? .13f : 0);
        if (fine) tone -= .2f;
        if (edge < 3.1f && by - y > -99 && Value(x, y, 16, 16, 12) > .28f) tone += .1f;
        float vein = Mathf.Abs(Value(bx, by * 1.7f % H, 128, 64, 17) - .5f);
        if (vein < .012f && Value(x, y, 128, 128, 18) > .52f) return 1.2f + Hash(x, y, 19) * .5f;
        return tone;
    }

    // whether the stone here is another than the one some cells that way: what makes an edge lit on one side and dark on the other
    static bool Meets(float x, float y, int dx, int dy, int size, int seed) => Stones(x, y, size, seed).id != Stones(x + dx, y + dy, size, seed).id;

    // ice: large clear faces, each of its own light, met by white cracks that come and go; clouds of small bubbles
    static float Ice(int x, int y)
    {
        var (edge, id) = Stones(x, y, 64, 51); var (small, sid) = Stones(x + 40, y + 90, 32, 54);
        float tone = .42f + (id - .5f) * .26f + (sid - .5f) * .12f + (Value(x, y, 128, 128, 57) - .5f) * .3f;
        float open = Value(x, y, 32, 32, 58);
        if (edge < 1.1f && open > .3f) return 1.1f + Hash(x, y, 59) * .4f;                                      // a crack through
        if (small < .9f && open > .52f) tone += .22f;                                                            // finer ones
        if (Meets(x, y, -2, 2, 64, 51)) tone += .16f; else if (Meets(x, y, 2, -2, 64, 51)) tone -= .14f;
        if (Value(x, y, 64, 64, 60) > .6f && Hash(x, y, 61) > .93f) tone += .34f;                                // bubbles
        return tone;
    }

    // glass: almost even, darker towards the middle of each pane, with slanting sheens and a scratch now and then
    static float Glass(int x, int y)
    {
        float tone = .4f + (Value(x, y, 128, 128, 62) - .5f) * .2f;
        float slant = Value(x + y * 2, y, 32, 512, 63) * .6f + Value(x + y * 2, y, 8, 512, 64) * .4f, where = Value(x, y, 128, 64, 65);
        if (slant > .68f && where > .42f) tone += .26f; else if (slant > .6f && where > .42f) tone += .12f;
        if (Mathf.Abs(Value(x + y * 4, y, 128, 256, 66) - .5f) < .004f && Value(x, y, 32, 32, 67) > .6f) return 1.1f;
        if (Hash(x, y, 68) > .997f) tone += .4f;
        return tone;
    }

    // coal: lumps of hard faces, some that shine, in beds that lean a little
    static float Coal(int x, int y)
    {
        float by = y + (Value(x, y, 64, 32, 71) - .5f) * 14;
        var (edge, id) = Stones(x, by, 32, 72); var (small, sid) = Stones(x + 70, by + 30, 16, 75);
        float tone = .3f + (id - .5f) * .22f + (sid - .5f) * .3f + (Value(x, by, 128, 16, 78) - .5f) * .3f;
        if (edge < 1.2f) return .02f;
        if (small < .8f) tone -= .16f;
        bool lit = Meets(x + 70, by + 30, -1, 1, 16, 75);
        if (lit && sid > .72f) return 1 + Hash(x, y, 80) * .3f + .01f;                                             // an edge that shines
        if (lit) tone += .2f;
        return tone;
    }

    // crystal: tall leaning shards, each lit down one side and dark down the other
    static float Crystal(int x, int y)
    {
        // (four times as fast across, it would come round every 256 cells: the slow wave makes each round another)
        float u = x * 4 + y * 2 + Value(x, y, 256, 128, 91) * 420, v = y + Value(x, y, 256, 256, 92) * 160; var (edge, id) = Stones(u, v, 64, 81); var (small, sid) = Stones(u * 2 + 50, v + 60, 64, 84);
        float tone = .4f + (id - .5f) * .5f + (sid - .5f) * .14f + (Value(x, y, 64, 128, 87) - .5f) * .2f;
        if (Meets(u, v, -10, 0, 64, 81)) tone += .3f; else if (Meets(u, v, 10, 0, 64, 81)) tone -= .26f;
        if (edge < 2.5f && Value(x, y, 16, 32, 88) > .5f) return 1.05f + Hash(x, y, 89) * .4f;
        if (Hash(x, y, 90) > .994f) return 1.3f;
        return tone;
    }

    // rows of boards of uneven height and length, each of its own shade, with the grain running along, knots, and nails at the ends
    class Planks
    {
        readonly int[] row = new int[H], foot = new int[H], tall = new int[H]; readonly int[][] board, start, end;
        public Planks()
        {
            var dice = new System.Random(5); int n = 0; var b = new System.Collections.Generic.List<int[]>(); var s = new System.Collections.Generic.List<int[]>(); var e = new System.Collections.Generic.List<int[]>();
            for (int y = 0; y < H; n++)
            {
                int h = Mathf.Min(dice.Next(6, 12), H - y); if (H - y - h < 6) h = H - y;
                for (int k = 0; k < h; k++) { row[y + k] = n; foot[y + k] = y; tall[y + k] = h; }
                y += h;
                var bb = new int[W]; var ss = new int[W]; var ee = new int[W]; int shift = dice.Next(W);
                for (int x = 0, id = 0; x < W; id++)
                {
                    int l = Mathf.Min(dice.Next(34, 120), W - x); if (W - x - l < 34) l = W - x;
                    for (int k = 0; k < l; k++) { int at = (x + k + shift) % W; bb[at] = n * 100 + id; ss[at] = k; ee[at] = l - 1 - k; }
                    x += l;
                }
                b.Add(bb); s.Add(ss); e.Add(ee);
            }
            board = b.ToArray(); start = s.ToArray(); end = e.ToArray();
        }
        public float Tone(int x, int y)
        {
            int r = row[y], v = y - foot[y], h = tall[y], id = board[r][x], from = start[r][x], to = end[r][x];
            if (v == 0 || from == 0) return .03f;
            float shade = .36f + Hash(id, 0, 21) * .24f;
            // the grain bends round a knot
            float bend = 0, knot = 0; int spot = 18 + (int)(Hash(id, 1, 22) * 60);
            if (Hash(id, 2, 23) > .62f && spot < from + to - 6)
            {
                float dx = (from - spot) / 1.7f, dy = v - h * .5f, d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d < 2.2f) knot = 1; bend = Mathf.Max(0, 5 - d) * Mathf.Sign(dy) * .5f;
            }
            if (knot > 0) return 1.35f + Hash(x, y, 24) * .3f;
            float grain = Value(x + Hash(id, 3, 25) * 500, y + bend, 32, 1, 26) * .6f + Value(x + Hash(id, 4, 27) * 500, y + bend, 8, 1, 28) * .4f;
            float tone = shade + (grain - .5f) * .42f;
            if (v == h - 1) tone += .16f; else if (v == 1) tone -= .1f;
            if ((from == 3 || to == 3) && (v == 2 || v == h - 2)) return .1f;
            return tone;
        }
    }

    // plates of many sizes, one inside another, with a lit edge, rivets, scratches, a few with slots, and rust under some
    class Plates
    {
        readonly int[] x0 = new int[W * H], y0 = new int[W * H], x1 = new int[W * H], y1 = new int[W * H], id = new int[W * H];
        int count;
        public Plates() { Split(0, 0, W, H, new System.Random(8)); }
        void Split(int x, int y, int w, int h, System.Random dice)
        {
            // cut in two along the longer side until it is the size of a plate; how small, by chance
            bool across = w > h * 1.3f || h <= w * 1.3f && dice.Next(2) == 0; int side = across ? w : h, least = across ? 16 : 12;
            if (side >= least * 2 && (w > 90 || h > 52 || w * h > 900 && dice.Next(100) < 62))
            {
                int cut = least + (int)((side - least * 2) * (.25f + .5f * dice.NextDouble()));
                if (across) { Split(x, y, cut, h, dice); Split(x + cut, y, w - cut, h, dice); } else { Split(x, y, w, cut, dice); Split(x, y + cut, w, h - cut, dice); }
                return;
            }
            count++;
            for (int v = y; v < y + h; v++) for (int u = x; u < x + w; u++) { int i = v * W + u; x0[i] = x; y0[i] = y; x1[i] = x + w - 1; y1[i] = y + h - 1; id[i] = count; }
        }
        public float Tone(int x, int y)
        {
            int i = y * W + x, u = x - x0[i], v = y - y0[i], w = x1[i] - x0[i], h = y1[i] - y0[i], n = id[i];
            if (u == 0 || v == 0) return .05f;
            float tone = .4f + Hash(n, 0, 31) * .16f + (Value(x, y, 64, 32, 32) - .5f) * .16f + (Value(x, y, 16, 1, 33) - .5f) * .09f;
            if (v == h) return tone + .28f; if (u == 1) return tone + .13f; if (v == 1 || u == w) return tone - .14f;
            // rivets in the corners, and along the sides of the large ones
            bool edgeU = u == 3 || u == w - 2, edgeV = v == 3 || v == h - 2;
            if (edgeU && edgeV || edgeV && w > 40 && u % 12 == 3 && u < w - 8 || edgeU && h > 30 && v % 11 == 3 && v < h - 7) return .98f;
            if ((u == 4 || u == w - 1) && edgeV) return .22f;
            float kind = Hash(n, 1, 34);
            if (kind > .87f && w > 18 && h > 12 && u > 6 && u < w - 5 && v > 4 && v < h - 3) return v % 3 == 0 ? .12f : v % 3 == 1 ? tone + .12f : tone;      // slots
            if (kind < .12f && w > 22 && h > 16 && (u == 6 || u == w - 5 || v == 6 || v == h - 5) && u >= 6 && u <= w - 5 && v >= 6 && v <= h - 5) return tone - .2f;       // a hatch
            // rust gathers at the foot of some, and runs down
            float eaten = Value(x, y, 8, 32, 35) * .6f + Value(x, y, 4, 8, 36) * .4f - v / (h * 1.1f);
            if (Hash(n, 2, 37) > .8f && eaten > .4f) return 1.02f + Hash(x, y, 38) * .6f;
            if (Mathf.Abs(Value(x + y * .6f, y, 64, 32, 39) - .5f) < .006f && Hash(n, 3, 40) > .5f) tone += .2f;                                               // a scratch
            return tone;
        }
    }
}
