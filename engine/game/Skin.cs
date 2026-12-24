using System;
using System.Threading.Tasks;
using Core;
using Engine;

// The texture of the solids, and of two liquids. One picture for each, of details of a few cells, so that the smallest piece shows several whole and
// looks made of it, not cut out of a painting; nothing in it is large but a faint change of light. The picture is larger than the
// room, so that on the screen it never repeats. It holds tones, not colours: a tone is a place in the material's own ramp of
// colours. Terrain reads it where each cell is, so that a hole shows the same stone cut; an object takes its piece with it. A new
// one is a row in `Make`.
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
        Paint(Mat.Coal, Coal, 0x100e13, 0x1e1b22, 0x2b2730, 0x3a3541, 0x57515f, 0x8f93a6);
        Paint(Mat.Ice, Ice, 0x3f6f8f, 0x6fa3bd, 0x93c2d6, 0xb4dbe8, 0xe2f6fb, 0xffffff);
        Paint(Mat.Crystal, Crystal, 0x1d163d, 0x382b6c, 0x55449a, 0x7a63c4, 0xb29df0, 0xdcc9ff);
        Paint(Mat.Wood, new Planks().Tone, 0x40260f, 0x6f4520, 0x94602e, 0xaa7339, 0xc99252, 0x5a3417);
        Paint(Mat.Metal, Metal, 0x3b434f, 0x69778a, 0x8595a7, 0x9dadbe, 0xc9d6e2, 0x8a5a3c);
        Paint(Mat.Glass, Glass, 0x36514f, 0x54756f, 0x6b908a, 0x86aba3, 0xb9d8cf, 0xf0fffa);
        Paint(Mat.Dirt, Dirt, 0x2a1b14, 0x432c1f, 0x573a29, 0x6b4a34, 0x866248, 0x8f8578);
        Paint(Mat.Clay, Clay, 0x4b2f26, 0x935f4a, 0xb57c62, 0xc89378, 0xe0b79c, 0xecd6c2);
        Paint(Mat.Granite, Granite, 0x2b272c, 0x5b5257, 0x7f7376, 0x9d8e8e, 0xcdc2bf, 0xb87a70);
        Paint(Mat.Marble, Marble, 0x8b8f9b, 0xb4b5bb, 0xcfcdcb, 0xdedbd6, 0xf4f2ee, 0x8a86a0);
        Paint(Mat.Obsidian, Obsidian, 0x08070d, 0x13101c, 0x1d182a, 0x2d2640, 0x5d5480, 0xc6c0ea);
        Paint(Mat.Gold, Gold, 0x6b430f, 0xa66f18, 0xcf9524, 0xe9b637, 0xfbdc72, 0xfff6cf);
        Paint(Mat.Silver, Silver, 0x5a6070, 0x8a92a2, 0xadb4c1, 0xc9cfd9, 0xe9edf3, 0xffffff);
        Paint(Mat.Copper, Copper, 0x55281a, 0x874427, 0xae5f36, 0xc87a4a, 0xeba678, 0x58a88c);
        Paint(Mat.Diamond, Diamond, 0x4f93ab, 0x79bccd, 0x9ed9e4, 0xc0edf2, 0xe6fbfd, 0xffffff);
        Paint(Mat.Uranium, Uranium, 0x141b12, 0x25321d, 0x374a29, 0x4b6236, 0x6b8449, 0xb6f04a);
        Paint(Mat.Tin, Tin, 0x7f827c, 0xa9aca5, 0xc3c6bf, 0xd8dad3, 0xf1f2ec, 0xfffff8);
        Paint(Mat.Zinc, Zinc, 0x4f6472, 0x748b9a, 0x94abb8, 0xb4c8d2, 0xdbe8ee, 0xf4fbff);
        Paint(Mat.Lead, Lead, 0x25282f, 0x3d424c, 0x505662, 0x636a77, 0x858d9a, 0xaeb0b0);
        Paint(Mat.Nickel, Nickel, 0x5d5843, 0x8c8569, 0xaea689, 0xcac3a7, 0xebe6d0, 0xfffbe8);
        Paint(Mat.Bronze, Bronze, 0x3a2610, 0x6b4819, 0x916326, 0xb07d36, 0xd8a656, 0x4f8a78);
        Paint(Mat.Brass, Brass, 0x7a6218, 0xab8c2c, 0xccae45, 0xe2c964, 0xf8ea9c, 0xfffbd8);
        Paint(Mat.RoseGold, RoseGold, 0x7d4336, 0xb56c58, 0xd58d76, 0xe9ab94, 0xfbd3c2, 0xfff2ea);
        Paint(Mat.Sterling, Sterling, 0x59627c, 0x97a2ba, 0xc2cbdc, 0xe0e6f0, 0xfafcff, 0xffffff);
        Paint(Mat.Electrum, Electrum, 0x8b8246, 0xbbb16c, 0xd9d08e, 0xebe4b0, 0xfbf8da, 0xffffff);
        Paint(Mat.Cupronickel, Cupronickel, 0x5f534c, 0x8d7f76, 0xaa9c92, 0xc3b7ad, 0xe3dad2, 0xc9835f);
        Paint(Mat.Solder, Solder, 0x5c646c, 0x868f97, 0xa3acb3, 0xbfc7cc, 0xe6ebee, 0xffffff);
        Paint(Mat.Steel, Steel, 0x2a333d, 0x4b5866, 0x657484, 0x8292a3, 0xb6c4d1, 0x5f8fd0);
        Paint(Mat.Slag, Slag, 0x1f1a17, 0x352d28, 0x483e36, 0x5b4f44, 0x776858, 0x8c4a24);
        Paint(Mat.Fungus, Fungus, 0x14120f, 0x2a261f, 0x413a2f, 0x5c5342, 0x857a5f, 0x3f7f6d);
        Grain(Mat.FungusDust, .05f, 0x322c22, 0x4d4535, 0x6b614b, 0x8b8066, 0x4a9480);
        Grain(Mat.SlagDust, .09f, 0x2b2420, 0x41372f, 0x56493e, 0x6e5f50, 0x9a5026);
        // powders: every grain has its own tone of a ramp and takes it along, a few of them the odd one
        Grain(Mat.Soil, .04f, 0x3a271c, 0x553b2a, 0x6e4e39, 0x89664b, 0x9b9184);
        Grain(Mat.Gravel, .06f, 0x3e3a42, 0x625c65, 0x868089, 0xaca6ac, 0x7d655c);
        Grain(Mat.Ash, .03f, 0x55524f, 0x7a7672, 0x97938e, 0xb9b5b0, 0x2a2725);
        Grain(Mat.Snow, .05f, 0xc3d6e6, 0xdbe7f1, 0xeff5fa, 0xffffff, 0xa9cfee);
        Grain(Mat.Sulphur, .05f, 0x9c8518, 0xc6ac22, 0xe0c936, 0xf3e36a, 0xfffbc4);
        Grain(Mat.Phosphorus, .04f, 0xa8a57e, 0xcac69e, 0xe2deba, 0xf5f2da, 0xc6ff9a);
        Grain(Mat.GoldDust, .08f, 0x8a5a14, 0xbd831f, 0xdca22e, 0xf2c750, 0xfff3bd);
        Grain(Mat.SilverDust, .08f, 0x6d7484, 0x969eae, 0xb6bdc9, 0xd6dbe3, 0xffffff);
        Grain(Mat.CopperDust, .08f, 0x6a3420, 0x964e2e, 0xb9693f, 0xd88c5c, 0xffc79c);
        Grain(Mat.DiamondDust, .14f, 0x74b2c4, 0x9ed2de, 0xc2e8ef, 0xe2f7fa, 0xffffff);
        Grain(Mat.TinDust, .05f, 0x868982, 0xa8aba4, 0xc4c7c0, 0xe2e4dd, 0xffffff);
        Grain(Mat.ZincDust, .06f, 0x586c79, 0x7b919f, 0x9db2be, 0xc2d3dc, 0xf4fbff);
        Grain(Mat.LeadDust, .04f, 0x2f333b, 0x474c57, 0x5d6470, 0x7a818e, 0xaeb0b0);
        Grain(Mat.NickelDust, .06f, 0x6b654e, 0x928b70, 0xb3ac90, 0xd3cdb4, 0xfffbe8);
        Grain(Mat.BronzeDust, .06f, 0x4b3214, 0x75501e, 0x9b6c2b, 0xc18e43, 0x5b9683);
        Grain(Mat.BrassDust, .08f, 0x856c1f, 0xb09132, 0xd0b34b, 0xeed677, 0xfffbd8);
        Grain(Mat.RoseGoldDust, .08f, 0x8a4c3e, 0xb9705d, 0xd9927c, 0xf0b9a4, 0xfff2ea);
        Grain(Mat.SterlingDust, .1f, 0x717c96, 0xa3aec4, 0xcad2e1, 0xeaeff6, 0xffffff);
        Grain(Mat.ElectrumDust, .08f, 0x988e50, 0xc0b672, 0xdcd494, 0xf3edc0, 0xffffff);
        Grain(Mat.CupronickelDust, .06f, 0x6b5e56, 0x91837a, 0xb0a298, 0xcfc4ba, 0xd98f68);
        Grain(Mat.SolderDust, .06f, 0x656d75, 0x8a939b, 0xa8b1b8, 0xcad2d7, 0xffffff);
        Grain(Mat.SteelDust, .05f, 0x343e49, 0x525f6d, 0x6f7e8e, 0x93a3b3, 0x8fb8f0);
        // the two liquids that have a body: read at a place that wanders, see Flow
        Paint(Mat.Lava, Lava, 0x5a180a, 0x9c2f0e, 0xd64a13, 0xf2701e, 0xffa53c, 0xffd873);
        Paint(Mat.Mercury, Mercury, 0x5d6472, 0x868e9d, 0xaab2c0, 0xccd2dc, 0xeef1f6, 0xffffff);
    }

    static readonly (Color[] ramp, float odd)[] grains = new (Color[], float)[Core.Material.All.Length];
    static void Grain(Mat mat, float odd, params uint[] ramp) => grains[(int)mat] = (Array.ConvertAll(ramp, C), odd);
    // the colour of a grain of that shade; nothing when it has no ramp. In four tones, not a blur of them
    public static Color32? Grains(int mat, byte shade)
    {
        var (ramp, odd) = grains[mat]; if (ramp == null) return null; float t = shade / 256f; if (t < odd) return ramp[ramp.Length - 1];
        t = (t - odd) / (1 - odd); return ramp[t < .16f ? 0 : t < .5f ? 1 : t < .84f ? 2 : 3];
    }

    // where a cell of a liquid with a texture reads it: it sways slowly, more in some rows than in others, so that it seems to move as one
    public static byte Flow(int mat, int x, int y, int frame)
    {
        float t = frame / (mat == (int)Mat.Lava ? 140f : 60f);
        return At(mat, x + Mathf.RoundToInt(5 * Mathf.Sin(t + y * .05f) + t * 2), y + Mathf.RoundToInt(3 * Mathf.Sin(t * .7f + x * .04f)));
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
                p[y * W + x] = t > 1 ? (byte)(200 + Mathf.Clamp01(t - 1) * 55) : (byte)(Mathf.Clamp01(Mathf.Round(t * 11) / 11 + (Hash(x, y, 99) - .5f) * .04f) * 199);
            }
        });
        pictures[(int)mat] = p; ramps[(int)mat] = Array.ConvertAll(ramp, C);
    }

    // ---- noise that meets itself at the far side
    internal static float Hash(int x, int y, int seed)
    {
        unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177); h = (h ^ h >> 13) * 1103515245u; return ((h ^ h >> 16) & 0xffff) / 65536f; }
    }
    internal static int Round(int a, int n) => (a % n + n) % n;
    internal static float Value(float x, float y, float wide, float high, int seed)
    {
        int nx = Mathf.Max(1, Mathf.RoundToInt(W / wide)), ny = Mathf.Max(1, Mathf.RoundToInt(H / high));
        x *= nx / (float)W; y *= ny / (float)H;
        int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y); float fx = x - x0, fy = y - y0;
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        float V(int a, int b) => Hash(Round(a, nx), Round(b, ny), seed);
        return Mathf.Lerp(Mathf.Lerp(V(x0, y0), V(x0 + 1, y0), fx), Mathf.Lerp(V(x0, y0 + 1), V(x0 + 1, y0 + 1), fx), fy);
    }
    // stones of about so many cells: how far the edge between two is, which one this is, and where in it this lies, from its middle
    internal static (float edge, float id, float dx, float dy) Stones(float x, float y, float wide, float high, int seed)
    {
        int nx = Mathf.RoundToInt(W / wide), ny = Mathf.RoundToInt(H / high); float w = W / (float)nx, h = H / (float)ny;
        int cx = Mathf.FloorToInt(x / w), cy = Mathf.FloorToInt(y / h); float near = 1e9f, next = 1e9f, id = 0, ox = 0, oy = 0;
        for (int b = -2; b <= 2; b++)
            for (int a = -2; a <= 2; a++)
            {
                int gx = cx + a, gy = cy + b, mx = Round(gx, nx), my = Round(gy, ny);
                float dx = x / w - gx - Hash(mx, my, seed), dy = y / h - gy - Hash(mx, my, seed + 1), d = dx * dx + dy * dy;
                if (d < near) { next = near; near = d; id = Hash(mx, my, seed + 2); ox = dx; oy = dy; } else if (d < next) next = d;
            }
        return ((Mathf.Sqrt(next) - Mathf.Sqrt(near)) * Mathf.Min(w, h), id, ox, oy);
    }
    // the only large thing in them: so faint that it is felt more than seen
    static float Broad(int x, int y, int seed) => (Value(x, y, 150, 110, seed) - .5f) * .13f + (Value(x, y, 46, 38, seed + 1) - .5f) * .09f;

    // stone: small stones, in clumps, each lit from above and to the left; a brown one now and then
    static float Rock(int x, int y)
    {
        const float s = 4.5f;
        float bx = x + (Value(x, y, s * 1.3f, s * 1.3f, 1) - .5f) * s * .7f, by = y + (Value(x, y, s * 1.3f, s * 1.3f, 2) - .5f) * s * .7f;
        var a = Stones(bx, by, s * 1.15f, s * .95f, 3); var clump = Stones(bx + 90, by + 40, s * 2.1f, s * 1.7f, 7);
        if (clump.edge < .9f && Value(x, y, s * 2, s * 2, 14) > .6f) return .05f;
        if (a.id > .985f) return 1.15f + Hash(x, y, 15) * .3f;
        float tone = .44f + (a.id - .5f) * .26f + (clump.id - .5f) * .14f + a.dy * .2f - a.dx * .12f + Broad(x, y, 9);
        if (Hash(x, y, 11) > .95f) tone += .1f; else if (Hash(x, y, 12) > .95f) tone -= .1f;
        return a.edge < 1.05f && Value(x, y, s * 1.6f, s * 1.6f, 13) > .36f ? tone - .26f : tone;
    }

    // coal: small hard lumps in the dark, some with an edge that shines
    static float Coal(int x, int y)
    {
        const float s = 4;
        float by = y + (Value(x, y, s * 3, s * 2, 21) - .5f) * s * .6f;
        var a = Stones(x, by, s * 1.2f, s * .9f, 22); var clump = Stones(x + 55, by + 22, s * 2.4f, s * 1.7f, 25);
        if (a.edge < .95f) return a.id > .78f && a.dy > .05f ? 1.05f + Hash(x, y, 29) * .3f : .03f;
        return .3f + (a.id - .5f) * .34f + (clump.id - .5f) * .16f + a.dy * .24f - a.dx * .16f + Broad(x, y, 28);
    }

    // ice: small clear faces, white cracks between some, and clouds of bubbles
    static float Ice(int x, int y)
    {
        const float s = 5;
        var a = Stones(x, y, s * 1.2f, s * 1.1f, 31); var clump = Stones(x + 70, y + 31, s * 2.3f, s * 2, 34);
        float tone = .46f + (a.id - .5f) * .3f + (clump.id - .5f) * .14f + a.dy * .12f - a.dx * .1f + Broad(x, y, 37);
        if (a.edge < .9f && Value(x, y, s * 1.5f, s * 1.5f, 39) > .52f) return a.id > .55f ? 1.1f + Hash(x, y, 40) * .3f : tone + .24f;
        return Value(x, y, s * 2.2f, s * 2.2f, 41) > .62f && Hash(x, y, 42) > .88f ? tone + .3f : tone;
    }

    // crystal: a mass of small leaning points, light down one side and dark down the other
    static float Crystal(int x, int y)
    {
        const float s = 6;
        var a = Stones(x + y * .45f + (Value(x, y, s * 5, s * 5, 52) - .5f) * s * 2.2f, y + (Value(x, y, s * 4, s * 4, 53) - .5f) * s * 1.2f, s * .62f, s * 1.7f, 54);
        if (a.edge < .55f && a.dy > .12f) return 1.05f + Hash(x, y, 58) * .3f;
        if (Hash(x, y, 59) > .995f) return 1.3f;
        return .43f + (a.id - .5f) * .42f - a.dx * .42f + a.dy * .1f + Broad(x, y, 57);
    }

    // metal: brushed and worn, with dents, short scratches and specks of rust
    static float Metal(int x, int y)
    {
        const float s = 8;
        if (Value(x, y, s * 1.1f, s * .9f, 101) > .89f && Hash(x, y, 102) > .3f) return 1.02f + Hash(x, y, 103) * .55f;
        var a = Stones(x + (Value(x, y, s, s, 91) - .5f) * s, y + (Value(x, y, s, s, 92) - .5f) * s, s * 1.5f, s * 1.1f, 93);
        float tone = .5f + (a.id - .5f) * .16f + (Value(x, y, s * .9f, 1, 96) - .5f) * .26f + a.dy * .1f - a.dx * .06f + Broad(x, y, 97);
        var b = Stones(x + y * .35f + 400, y, s * 1.4f, s * 1.1f, 99);
        if (b.id > .72f && Mathf.Abs(b.dy) < .5f / (s * 1.1f) && Mathf.Abs(b.dx) < .36f) return tone + .26f;       // a scratch
        return b.id < .2f && b.dx * b.dx + b.dy * b.dy < .02f ? tone - .26f : tone;                                // a dent
    }

    // glass: even, with short slanting glints of two widths
    static float Glass(int x, int y)
    {
        const float s = 9;
        float tone = .42f + Broad(x, y, 61) * .5f + (Hash(x, y, 60) - .5f) * .09f;
        var a = Stones(x + y, (x - y) * .5f + 512, s * 1.1f, s * 2.2f, 63); bool strong = a.id > .82f;
        if (a.id > .45f && Mathf.Abs(a.dx) < .55f / (s * 1.1f) * (strong ? 1.7f : 1) && Mathf.Abs(a.dy) < .34f) tone += strong ? .34f : .18f;
        return Hash(x, y, 66) > .9965f ? tone + .4f : tone;
    }

    // lava: plates of crust, darker towards their middle, floating on what glows between them
    static float Lava(int x, int y)
    {
        float bx = x + (Value(x, y, 13, 13, 111) - .5f) * 9, by = y + (Value(x, y, 13, 13, 112) - .5f) * 9;
        var plate = Stones(bx, by, 14, 9, 113); float thick = Value(x, y, 34, 26, 116);
        float tone = .72f - Mathf.Min(.42f, plate.edge * .085f) * (.35f + thick) - (plate.id - .5f) * .12f;
        return plate.edge < 1.1f && thick > .3f ? .95f : tone;
    }

    // mercury: one smooth mirror, wide soft swells of light lying almost level, and no line anywhere
    static float Mercury(int x, int y)
    {
        float swell = Value(x, y, 52, 13, 121) * .75f + Value(x, y, 24, 7, 122) * .25f;
        return .5f + Mathf.Sin(swell * 9) * .13f + (swell - .5f) * .35f;
    }

    // earth: crumbs of every size, dark hollows between, a pebble or a thread of root now and then
    static float Dirt(int x, int y)
    {
        float bx = x + (Value(x, y, 7, 7, 201) - .5f) * 5, by = y + (Value(x, y, 7, 7, 202) - .5f) * 5;
        var a = Stones(bx, by, 4.2f, 3.4f, 203); var clump = Stones(bx + 60, by + 20, 11, 8, 206); var pebble = Stones(x + 200, y + 90, 17, 14, 209);
        if (pebble.id > .72f && pebble.dx * pebble.dx * 2 + pebble.dy * pebble.dy * 3 < .035f) return 1.15f - pebble.dy + pebble.dx * .5f;
        if (Value(x + y * .5f, y, 30, 2.2f, 212) > .9f && Value(x, y, 25, 25, 213) > .55f) return .82f;
        if (clump.edge < 1 && Value(x, y, 9, 9, 214) > .5f) return .05f;
        float tone = .42f + (a.id - .5f) * .34f + (clump.id - .5f) * .16f + a.dy * .18f - a.dx * .1f + Broad(x, y, 215) * 1.3f;
        return a.edge < .8f ? tone - .2f : tone;
    }

    // fungus: flesh in folds that lie over one another, gills under each, and here and there a pore that still has some light
    static float Fungus(int x, int y)
    {
        float bx = x + (Value(x, y, 13, 13, 281) - .5f) * 9, by = y + (Value(x, y, 13, 13, 282) - .5f) * 9; var fold = Stones(bx, by, 19, 9, 283); var pore = Stones(x, y, 5, 4.4f, 286);
        if (fold.edge < .9f) return .04f; if (pore.id > .955f && fold.edge > 2 && pore.dx * pore.dx + pore.dy * pore.dy < .05f) return 1.5f;
        float gill = fold.dy < -.12f ? (Mathf.Repeat(bx + fold.id * 7, 3) < 1 ? -.2f : .02f) : .1f;
        return .44f + fold.dy * .5f + (fold.id - .5f) * .2f + gill + (pore.edge < .7f && fold.dy >= -.12f ? -.1f : 0) + Broad(x, y, 288);
    }

    // clay: a dried bed of mud, broken in plates that curl up pale at the rim, with finer cracks in some
    static float Clay(int x, int y)
    {
        float bx = x + (Value(x, y, 6, 6, 221) - .5f) * 3, by = y + (Value(x, y, 6, 6, 222) - .5f) * 3;
        var a = Stones(bx, by, 14, 12.5f, 223); if (a.edge < .85f) return .05f;
        var b = Stones(bx + 300, by + 70, 6.5f, 6, 226); if (a.id > .55f && b.edge < .6f && a.edge < 6) return .24f;
        if (a.edge < 2.2f) return a.dy - a.dx > 0 ? .95f : .72f;
        return Hash(x, y, 230) > .994f ? 1.4f : .56f + (a.id - .5f) * .2f + (Value(x, y, 9, 8, 229) - .5f) * .12f + Broad(x, y, 225);
    }

    // granite: grains of three stones locked together, black, grey and white, and a rosy one
    static float Granite(int x, int y)
    {
        var a = Stones(x + (Value(x, y, 4, 4, 241) - .5f) * 2, y, 2.7f, 2.5f, 242); float light = a.dy * .12f - a.dx * .08f + Broad(x, y, 245);
        return a.id > .88f ? 1.2f + Hash(x, y, 246) * .3f + light : a.id > .66f ? .84f + light : a.id > .3f ? .54f + light + (Hash(x, y, 247) - .5f) * .1f : a.id > .13f ? .36f + light : .06f;
    }

    // marble: pale and even, with veins that wander and thin branches off them
    static float Marble(int x, int y)
    {
        float bend = (Value(x, y, 44, 36, 251) - .5f) * 34 + (Value(x, y, 13, 11, 252) - .5f) * 9;
        float Vein(float at, float every) { float k = at / every; k -= Mathf.Floor(k); return Mathf.Min(k, 1 - k) * every; }
        float thick = Value(x, y, 26, 26, 253), one = Vein(x + y * 1.4f + bend, 32), two = Vein(x - y * .8f - bend * 1.3f + 300, 128 / 3f);
        if (one < .3f + thick * 1.1f) return thick > .66f ? 1.1f + thick * .3f : .2f; if (two < .55f && thick > .4f) return .4f;
        return .72f + (Value(x, y, 17, 13, 254) - .5f) * .26f - Mathf.Max(0, 2.6f - one) * .1f + (Hash(x, y, 255) - .5f) * .07f;
    }

    // obsidian: black glass, broken in shells: thin curved lines of light, one inside another
    static float Obsidian(int x, int y)
    {
        var a = Stones(x, y, 17, 14, 261); float far = Mathf.Sqrt((a.dx + .3f) * (a.dx + .3f) + (a.dy - .35f) * (a.dy - .35f)) * 13, ring = far / 3.1f; ring -= Mathf.Floor(ring);
        if (a.edge < .7f) return .02f; float tone = .3f + (a.id - .5f) * .26f + a.dy * .24f - a.dx * .16f;
        if (ring < .26f && a.dy > -.1f && a.id > .35f && Value(x, y, 9, 9, 264) > .4f) return a.id > .84f ? 1.1f + a.dy * .4f : .8f;
        return tone + (Hash(x, y, 265) - .5f) * .06f;
    }

    // metals as they are found, in lumps: gold round and soft, with a gleam on each
    static float Gold(int x, int y)
    {
        var a = Stones(x + (Value(x, y, 6, 6, 271) - .5f) * 4, y + (Value(x, y, 6, 6, 272) - .5f) * 4, 6, 5, 273); var clump = Stones(x + 30, y + 80, 15, 12, 276);
        if (a.edge < .75f) return .08f + clump.id * .1f; float gx = a.dx + .16f, gy = a.dy - .2f;
        if (a.id > .3f && gx * gx + gy * gy < .02f) return a.id > .66f ? 1.55f : .92f;
        return .5f + (a.id - .5f) * .2f + (clump.id - .5f) * .16f + a.dy * .42f - a.dx * .3f + Broad(x, y, 279);
    }

    // silver: flat leaves lying across one another, with bright edges
    static float Silver(int x, int y)
    {
        var a = Stones(x + y * .7f, y - x * .25f + 256, 9, 4.2f, 281); float tone = .48f + (a.id - .5f) * .42f + a.dy * .16f + (Value(x + y * .7f, y, 12, 1.3f, 284) - .5f) * .14f + Broad(x, y, 285);
        return a.edge < .6f ? a.dy > 0 ? .95f : .14f : a.id > .9f && Mathf.Abs(a.dy) < .12f ? 1.55f : tone;
    }

    // copper: beaten, each blow a shallow bowl, and green where the damp has got to it
    static float Copper(int x, int y)
    {
        var a = Stones(x, y, 7, 6.2f, 291); float damp = Value(x, y, 34, 26, 294) * .7f + Value(x, y, 7, 6, 295) * .3f;
        if (damp > .66f && Hash(x, y, 296) < (damp - .66f) * 9) return 1.02f + (damp - .6f) + a.dy * .4f + Hash(x, y, 297) * .15f;
        return .5f + (a.id - .5f) * .14f - a.dy * .34f + a.dx * .22f - (a.edge < .8f ? .2f : 0) + (Hash(x, y, 298) - .5f) * .08f + Broad(x, y, 299);
    }

    // tin: soft and pale, small round drops run together
    static float Tin(int x, int y)
    {
        var a = Stones(x, y, 5, 4.6f, 401); float r = (a.dx + .1f) * (a.dx + .1f) + (a.dy - .14f) * (a.dy - .14f);
        return a.edge < .6f ? .3f : r < .02f ? .97f : .62f + a.dy * .26f - a.dx * .14f + (a.id - .5f) * .1f + Broad(x, y, 404);
    }

    // zinc: spangles, large leaves of frost each ruled its own way
    static float Zinc(int x, int y)
    {
        var a = Stones(x + (Value(x, y, 5, 5, 411) - .5f) * 5, y + (Value(x, y, 5, 5, 412) - .5f) * 5, 14, 12, 413); float way = a.id * Mathf.PI * 7, k = (x * Mathf.Cos(way) + y * Mathf.Sin(way)) / 3.2f; k -= Mathf.Floor(k);
        return (a.id * 13 % 1) * .62f + .16f + (k < .34f ? .16f : 0) + Broad(x, y, 416);
    }

    // lead: dull and dark, all soft dents, and a pale bloom here and there
    static float Lead(int x, int y)
    {
        float Bump(int u, int v) => Value(u, v, 9, 8, 421) + Value(u, v, 4.5f, 4, 422) * .45f; float lit = (Bump(x, y) - Bump(x + 1, y - 1)) * 1.5f;
        if (Value(x, y, 22, 17, 423) > .8f && Hash(x, y, 424) > .62f) return 1.05f + Hash(x, y, 425) * .2f;
        return .42f + lit + Broad(x, y, 426);
    }

    // nickel: small hard faces, each half in the light and half out of it, meeting in a sharp ridge
    static float Nickel(int x, int y)
    {
        var a = Stones(x, y, 7, 6.4f, 431); float way = a.id * Mathf.PI * 2, side = a.dx * Mathf.Cos(way) + a.dy * Mathf.Sin(way);
        if (a.edge < .6f) return .16f; if (Mathf.Abs(side) < .07f) return a.id > .7f ? 1.5f : .95f;
        return (side > 0 == Mathf.Cos(way) < Mathf.Sin(way) ? .7f : .36f) + (a.id - .5f) * .14f + Broad(x, y, 434);
    }

    // bronze: cast, dark, pitted all over, green in the pits
    static float Bronze(int x, int y)
    {
        var a = Stones(x, y, 6, 5.5f, 441); float r = a.dx * a.dx + a.dy * a.dy;
        if (a.id > .5f && r < .05f) return a.id > .8f ? 1.35f + a.dy : a.dy > .06f ? .02f : .16f;
        if (a.id > .5f && r < .1f && a.dy < -.1f) return .9f;
        return .5f + (Value(x, y, 5, 4, 444) - .5f) * .3f + (Hash(x, y, 445) - .5f) * .14f + Broad(x, y, 446) * 1.4f;
    }

    // brass: polished in bands that lean, one bright, one deep
    static float Brass(int x, int y)
    {
        float v = (x + y * .8f + (Value(x, y, 40, 30, 451) - .5f) * 10) / 9; int n = Mathf.FloorToInt(v); float at = v - n;
        return at < .12f ? .12f : at < .26f ? .94f : at > .5f && at < .6f && Hash(Round(n, 97), y / 9, 453) > .4f ? 1.6f : .68f - at * .3f + (Value(x, y, 3, 3, 454) - .5f) * .1f;
    }

    // rose gold: petals, one lying over the next, each with a pale crescent along its lip
    static float RoseGold(int x, int y)
    {
        var a = Stones(x + (Value(x, y, 7, 7, 461) - .5f) * 3, y, 8.5f, 6.5f, 462); float lip = a.dx * a.dx * 1.2f + (a.dy + .55f) * (a.dy + .55f);
        if (a.edge < .7f) return a.dy > 0 ? .9f : .12f; if (lip > .5f && lip < .66f) return a.id > .75f ? 1.5f : .93f;
        return .5f + (a.id - .5f) * .2f - a.dy * .3f + Broad(x, y, 465);
    }

    // sterling: the smoothest of them, broad planes of a mirror with a line of light where two meet
    static float Sterling(int x, int y)
    {
        var a = Stones(x + y * .9f, y - x * .3f + 128, 24, 13, 471);
        if (a.edge < .7f) return .06f; if (a.edge < 1.7f) return 1.6f;
        float sweep = (a.dx + a.dy) * 1.4f + a.id * 3; sweep -= Mathf.Floor(sweep); return .45f + Mathf.Abs(sweep - .5f) * .8f;
    }

    // electrum: pale threads and beads, as a nugget washed by a river
    static float Electrum(int x, int y)
    {
        var a = Stones(x + (Value(x, y, 9, 9, 481) - .5f) * 9, y + (Value(x, y, 9, 9, 482) - .5f) * 9, 9, 3.6f, 483);
        return a.edge < .55f ? .1f : a.id > .84f && Mathf.Abs(a.dx) < .16f ? 1.55f : .6f + a.dy * .5f + (a.id - .5f) * .28f + Broad(x, y, 486);
    }

    // cupronickel: struck like coins: rings one beside another, copper showing where they are worn
    static float Cupronickel(int x, int y)
    {
        var a = Stones(x, y, 10, 9, 491); float r = Mathf.Sqrt(a.dx * a.dx * 100 + a.dy * a.dy * 81);
        if (a.edge < .6f) return .1f; if (r > 2.6f && r < 3.7f) return a.dy - a.dx > 0 ? .95f : .26f;
        if (r < 1.3f && a.id > .45f) return 1.3f + a.dy; return .52f + (a.id - .5f) * .16f + (Hash(x, y, 494) - .5f) * .08f + Broad(x, y, 495);
    }

    // solder: run and set, in thick drips that hang side by side
    static float Solder(int x, int y)
    {
        float bend = (Value(x, y, 12, 16, 501) - .5f) * 4, u = (x + bend) / 5; int n = Mathf.FloorToInt(u); float at = u - n, end = y / 19f + Hash(Round(n, 205), 0, 502); int drip = Mathf.FloorToInt(end); float down = end - drip;
        float round = 1 - Mathf.Abs(at - .5f) * 2; if (down < .06f || round < .14f) return .1f; if (down < .16f && at > .25f && at < .5f) return 1.6f; if (down < .24f) return .74f;
        return .2f + round * .5f + (at > .3f && at < .5f ? .2f : 0) + (Hash(n, drip, 503) - .5f) * .12f;
    }

    // steel: folded and beaten: dark and light waves pressed together, with a blue edge in some
    static float Steel(int x, int y)
    {
        float v = y + Mathf.Sin((x + Value(x, y, 30, 24, 511) * 40) * .16f) * 5 + (Value(x, y, 20, 14, 512) - .5f) * 22, k = v / 4.4f; int n = Mathf.FloorToInt(k); k -= n;
        float id = Hash(n, 0, 513); return k < .24f ? .1f : k > .76f ? id > .72f ? 1.3f : .88f : .36f + id * .26f + Broad(x, y, 514);
    }

    // diamond: large clean facets, each of one light, meeting in white edges
    static float Diamond(int x, int y)
    {
        var a = Stones(x + y * .5f, y, 11, 10, 301); float turn = Mathf.Atan2(a.dy, a.dx) / Mathf.PI * 3; int facet = Mathf.FloorToInt(turn + a.id * 3); float into = turn + a.id * 3 - facet;
        if (a.edge < .7f) return a.id > .5f ? 1.55f : .06f; if (a.dx * a.dx + a.dy * a.dy < .012f) return 1.55f;
        return into < .1f && a.id > .25f ? .97f : .5f + (Hash(facet + 9, Mathf.FloorToInt(a.id * 999), 304) - .5f) * .74f + Broad(x, y, 305);
    }

    // uranium: dark lumps in the hand of thin veins that glow
    static float Uranium(int x, int y)
    {
        var a = Stones(x + (Value(x, y, 8, 8, 311) - .5f) * 6, y + (Value(x, y, 8, 8, 312) - .5f) * 6, 6.5f, 5.4f, 313);
        if (a.edge < .95f) return Value(x, y, 15, 12, 316) > .52f ? 1.05f + Hash(x, y, 317) * .4f : .04f;
        return .4f + (a.id - .5f) * .38f + a.dy * .3f - a.dx * .18f + (Hash(x, y, 318) > .985f ? .4f : 0) + Broad(x, y, 319);
    }

    // slag: what is left of a bad melt: a dark crust full of holes, each with a lip of light under it, and rust in the damp ones
    static float Slag(int x, int y)
    {
        float bx = x + (Value(x, y, 9, 9, 401) - .5f) * 6, by = y + (Value(x, y, 9, 9, 402) - .5f) * 5; var hole = Stones(bx, by, 7.5f, 6, 403); var small = Stones(x + 80, y + 33, 3.6f, 3.2f, 406);
        float rust = Value(x, y, 30, 24, 409) * .65f + Value(x, y, 8, 7, 410) * .35f, far = hole.dx * hole.dx + hole.dy * hole.dy * 1.4f, wide = hole.id > .45f ? .05f + hole.id * .07f : 0;
        if (far < wide) return hole.dy < -.12f ? .34f : .02f; if (small.id > .8f && small.dx * small.dx + small.dy * small.dy < .1f) return .05f;
        if (far < wide + .05f && hole.dy < 0) return .92f;                                               // the lip
        if (rust > .6f && Hash(x, y, 411) < (rust - .56f) * 7) return 1.05f + (rust - .5f) * 1.2f + Hash(x, y, 412) * .25f;
        return .46f + (small.id - .5f) * .26f + (Value(x, y, 13, 9, 413) - .5f) * .34f + small.dy * .14f + Broad(x, y, 414);
    }

    // wood: rows of thin short boards, each of its own shade, with the grain along them, and a knot in some
    class Planks
    {
        readonly int[] row = new int[H], foot = new int[H], tall = new int[H]; readonly int[][] board, start, end;
        public Planks()
        {
            var dice = new System.Random(5); int n = 0; var b = new System.Collections.Generic.List<int[]>(); var s = new System.Collections.Generic.List<int[]>(); var e = new System.Collections.Generic.List<int[]>();
            for (int y = 0; y < H; n++)
            {
                int h = Mathf.Min(dice.Next(4, 7), H - y); if (H - y - h < 4) h = H - y;
                for (int k = 0; k < h; k++) { row[y + k] = n; foot[y + k] = y; tall[y + k] = h; }
                y += h;
                var bb = new int[W]; var ss = new int[W]; var ee = new int[W]; int shift = dice.Next(W);
                for (int x = 0, id = 0; x < W; id++)
                {
                    int l = Mathf.Min(dice.Next(12, 36), W - x); if (W - x - l < 12) l = W - x;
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
            if (v == 0 || from == 0) return .09f;
            if (from == 1 && v == h / 2) return .06f;                                                               // a nail
            if (Hash(id, 2, 77) > .8f && v == h / 2 && Mathf.Abs(from - to) <= 2) return 1.35f;                     // a knot
            float tone = .42f + (Hash(id, 0, 73) - .5f) * .3f + (Value(x + Hash(id, 1, 74) * 400, y, 11, 1, 75) - .5f) * .36f + Broad(x, y, 76) * .8f;
            return v == h - 1 ? tone + .13f : tone;
        }
    }
}
