using System;
using System.Threading.Tasks;
using Core;
using Engine;

// The texture of the solids and of the liquids. One picture for each, of details of a few cells, so that the smallest piece shows several whole and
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
        // (dark, and few colours: each dull and dirty, told from the others by its hue and by how it is worn. The last of each is the odd one: a stain, a vein, a gleam)
        Paint(Mat.Rock, Rock, 0x0d0e10, 0x1d1e21, 0x2d2e31, 0x3f3f41, 0x5b5956, 0x38271c);
        Paint(Mat.Coal, Coal, 0x040405, 0x0c0c0e, 0x161618, 0x232326, 0x37373a, 0x5b5f66);
        Paint(Mat.Ice, Ice, 0x0b171c, 0x162a32, 0x26434d, 0x3c616a, 0x648a8f, 0x93b3b3);
        Paint(Mat.Crystal, Crystal, 0x08060f, 0x171125, 0x2a1f42, 0x443268, 0x6d5594, 0xa48fc4);
        Paint(Mat.Wood, new Planks().Tone, 0x0f0a07, 0x21170f, 0x35261a, 0x4a3625, 0x665039, 0x2a180d);
        Paint(Mat.Metal, Metal, 0x0e1012, 0x24282b, 0x393f43, 0x50575b, 0x7b8385, 0x6a331a);
        Paint(Mat.Glass, Glass, 0x13201f, 0x223634, 0x334b48, 0x496561, 0x76958f, 0xaec7c0);
        Paint(Mat.Dirt, Dirt, 0x0c0907, 0x1d1510, 0x2f221a, 0x423126, 0x5a4636, 0x5a544c);
        Paint(Mat.Clay, Clay, 0x120c09, 0x31211a, 0x4c342a, 0x65493b, 0x846352, 0x947463);
        Paint(Mat.Granite, Granite, 0x0c0b0d, 0x1f1d20, 0x353236, 0x4d494b, 0x7d766f, 0x57241f);
        Paint(Mat.Marble, Marble, 0x1c1d1f, 0x3e3f41, 0x5c5c5c, 0x787672, 0x9d9890, 0x151112);
        Paint(Mat.Obsidian, Obsidian, 0x040406, 0x0d0c12, 0x191721, 0x2b2836, 0x534f60, 0x8b879a);
        Paint(Mat.Gold, Gold, 0x1a1006, 0x3f280d, 0x694716, 0x926823, 0xbd9040, 0xdeb96c);
        Paint(Mat.Silver, Silver, 0x141518, 0x2f3136, 0x53565c, 0x7a7d83, 0xa2a5a8, 0xc6c8c8);
        Paint(Mat.Copper, Copper, 0x170b07, 0x3a1c11, 0x5f301d, 0x82482d, 0xaa6a47, 0x29483f);
        Paint(Mat.Diamond, Diamond, 0x0d181d, 0x1c3239, 0x32535b, 0x4a6e73, 0x74979a, 0xaac4c2);
        Paint(Mat.Uranium, Uranium, 0x070a06, 0x12180f, 0x1f2819, 0x2f3b25, 0x465437, 0x7da33a);
        Paint(Mat.Tin, Tin, 0x24251f, 0x46483f, 0x66685d, 0x82847a, 0xa2a398, 0xb8b9ad);
        Paint(Mat.Zinc, Zinc, 0x1b252c, 0x34444d, 0x4e6069, 0x6a7e87, 0x90a2a8, 0xaababd);
        Paint(Mat.Lead, Lead, 0x0c0d10, 0x1b1d22, 0x2a2d33, 0x3b3f47, 0x565b63, 0x7a7c7a);
        Paint(Mat.Nickel, Nickel, 0x1a1916, 0x33312b, 0x4d4b43, 0x68655a, 0x8b8779, 0xaea999);
        Paint(Mat.Bronze, Bronze, 0x120b04, 0x2e1e0d, 0x4b3317, 0x694a24, 0x8f6b3b, 0x37584c);
        Paint(Mat.Brass, Brass, 0x1b1507, 0x40330f, 0x66531d, 0x89722f, 0xb19950, 0xcbb873);
        Paint(Mat.RoseGold, RoseGold, 0x22110d, 0x4d2b22, 0x754638, 0x976151, 0xbd8876, 0xd4a797);
        Paint(Mat.Sterling, Sterling, 0x141720, 0x303644, 0x565e6e, 0x828b9a, 0xb0b7c0, 0xd6dade);
        Paint(Mat.Electrum, Electrum, 0x1c1a0d, 0x403c20, 0x676137, 0x898251, 0xb0a976, 0xcbc596);
        Paint(Mat.Cupronickel, Cupronickel, 0x181412, 0x352d29, 0x534842, 0x70635c, 0x94867e, 0x7c4a34);
        Paint(Mat.Solder, Solder, 0x14171a, 0x2c3236, 0x495055, 0x666e72, 0x8d9497, 0xa8adae);
        Paint(Mat.Steel, Steel, 0x0b0f13, 0x1b2229, 0x2e3841, 0x44515c, 0x6d7d89, 0x4a2a1a);
        Paint(Mat.Slag, Slag, 0x080706, 0x171310, 0x282119, 0x3a3026, 0x544738, 0x482211);
        Paint(Mat.Fungus, Fungus, 0x14120f, 0x2a261f, 0x413a2f, 0x5c5342, 0x857a5f, 0x3f7f6d);
        Grain(Mat.FungusDust, .05f, 0x322c22, 0x4d4535, 0x6b614b, 0x8b8066, 0x4a9480);
        // powders: every grain has its own tone of a ramp and takes it along, a few of them the odd one
        Grain(Mat.Sand, .02f, 0x423625, 0x584933, 0x6c5b42, 0x857355, 0x2e2a26);
        Grain(Mat.Gunpowder, .04f, 0x131314, 0x212122, 0x303031, 0x434241, 0x6a6660);
        Grain(Mat.Filings, .04f, 0x1c2023, 0x30363a, 0x474e52, 0x646c70, 0x5c2f1b);
        Grain(Mat.Salt, .02f, 0x77736c, 0x8c8881, 0x9e9a92, 0xb4b0a7, 0x5d564d);
        Grain(Mat.Thermite, .05f, 0x27120d, 0x401f17, 0x583024, 0x704334, 0x777a78);
        Grain(Mat.Sodium, .03f, 0x5a5444, 0x726b57, 0x8a826b, 0xa39a80, 0x3f3a30);
        Grain(Mat.SlagDust, .06f, 0x120f0c, 0x211b16, 0x31291f, 0x44392c, 0x5e2b13);
        Grain(Mat.Soil, .03f, 0x1a120d, 0x2a1f17, 0x3b2c21, 0x4f3c2e, 0x5a544c);
        Grain(Mat.Gravel, .04f, 0x1c1c1e, 0x323234, 0x49484a, 0x64615f, 0x49301f);
        Grain(Mat.Ash, .03f, 0x2c2a29, 0x41403e, 0x545250, 0x6c6966, 0x121111);
        Grain(Mat.Snow, .04f, 0x7d929c, 0x94a7ae, 0xa9babe, 0xc0cdcd, 0x62808e);
        Grain(Mat.Sulphur, .04f, 0x4f4610, 0x6d611a, 0x8a7d28, 0xa69a45, 0x37300e);
        Grain(Mat.Phosphorus, .04f, 0x5f5d45, 0x7a785b, 0x949273, 0xadab8d, 0x8fb672);
        Grain(Mat.GoldDust, .05f, 0x442c0e, 0x694817, 0x8e6723, 0xb18a3c, 0xdeb96c);
        Grain(Mat.SilverDust, .05f, 0x34373d, 0x555960, 0x75797f, 0x979a9e, 0xc6c8c8);
        Grain(Mat.CopperDust, .05f, 0x361a10, 0x57301e, 0x7a462c, 0x9a6040, 0x35645a);
        Grain(Mat.DiamondDust, .08f, 0x34545c, 0x4d7177, 0x6b9092, 0x8fb0af, 0xc4dad6);
        Grain(Mat.TinDust, .04f, 0x45473f, 0x5f6157, 0x797b70, 0x95978b, 0x2d2e28);
        Grain(Mat.ZincDust, .04f, 0x31414a, 0x4a5c65, 0x647880, 0x82959b, 0xaababd);
        Grain(Mat.LeadDust, .03f, 0x16181c, 0x25282e, 0x363a41, 0x4c5058, 0x7a7c7a);
        Grain(Mat.NickelDust, .04f, 0x39341f, 0x564f39, 0x736b52, 0x90876d, 0xbfb79f);
        Grain(Mat.BronzeDust, .05f, 0x251809, 0x412c13, 0x5f4320, 0x7d5c30, 0x37584c);
        Grain(Mat.BrassDust, .05f, 0x40330f, 0x62501c, 0x826c2e, 0xa38b47, 0xcbb873);
        Grain(Mat.RoseGoldDust, .05f, 0x482820, 0x6c4034, 0x8d5a4b, 0xad7a69, 0xd4a797);
        Grain(Mat.SterlingDust, .06f, 0x3a4150, 0x5d6575, 0x808999, 0xa5adb8, 0xd6dade);
        Grain(Mat.ElectrumDust, .05f, 0x413d21, 0x635d36, 0x857e50, 0xa59e6e, 0xcbc596);
        Grain(Mat.CupronickelDust, .05f, 0x302925, 0x4c423c, 0x695d56, 0x877a72, 0x7c4a34);
        Grain(Mat.SolderDust, .04f, 0x2c3236, 0x474e53, 0x62696e, 0x80878a, 0xa8adae);
        Grain(Mat.SteelDust, .04f, 0x151b21, 0x28313a, 0x3d4853, 0x576570, 0x7d8d98);
        // the energies: no longer one bright colour, but from their heart to their edge
        Grain(Mat.Fire, .06f, 0x4a1007, 0x8f2b0b, 0xc65517, 0xe08a36, 0xf4cb84);
        Grain(Mat.Spark, .1f, 0x1f4a66, 0x3d7a99, 0x72abc0, 0xaed0d6, 0xeaf6f4);
        Grain(Mat.Magnet, .06f, 0x2a0f35, 0x4b1d5b, 0x713287, 0x9553a8, 0xc896d4);
        Grain(Mat.Frost, .08f, 0x4a6d78, 0x6d919a, 0x93b3b8, 0xb8cfd0, 0xe2eeec);
        Grain(Mat.Plasma, .1f, 0x3d1658, 0x6b2f90, 0x9a55bd, 0xc48cd9, 0xf0dcf4);
        Grain(Mat.Radiation, .06f, 0x24380f, 0x42631c, 0x67912c, 0x91b84c, 0xd0e69a);
        // the liquids: read at a place that wanders, see Flow. What is molten has one picture for all, each with its colours
        Paint(Mat.Lava, Lava, 0x0c0605, 0x240c07, 0x5a1a0a, 0xa5390f, 0xe07a26, 0xf2b45e);
        Paint(Mat.Mercury, Mercury, 0x0e1013, 0x23272c, 0x434950, 0x747b82, 0xb4babd, 0xd8dcdc);
        Paint(Mat.Water, Murk, 0x0f1d1e, 0x172a2b, 0x1f3738, 0x294546, 0x365656, 0x4d6e6b);
        Like(Mat.Water, Mat.Brine, 0x151f1c, 0x202d28, 0x2c3b34, 0x3a4b41, 0x4c5f52, 0x6d7d6c);
        Like(Mat.Water, Mat.Oil, 0x090705, 0x120e08, 0x1d170c, 0x2b2211, 0x3f3319, 0x4a3a4f);
        Like(Mat.Water, Mat.Acid, 0x26300a, 0x39470d, 0x4f6112, 0x687d1b, 0x879c30, 0xb3c45e);
        Like(Mat.Water, Mat.Molecular, 0x33290a, 0x4e3f0c, 0x6c5810, 0x8b731a, 0xa99034, 0xcbb765);
        Like(Mat.Water, Mat.Freezing, 0x0e2f3a, 0x15444f, 0x1f5c67, 0x33777f, 0x55979a, 0x98c3c0);
        Like(Mat.Water, Mat.Cement, 0x3a3936, 0x474642, 0x54524e, 0x625f5a, 0x74716b, 0x2e2d2b);
        Paint(Mat.Molten, Melt, 0x2a0e07, 0x5a1d0b, 0x9c3f12, 0xd2762a, 0xeab068, 0xf4d29c);
        Like(Mat.Molten, Mat.MoltenGlass, 0x24120d, 0x4d2415, 0x844322, 0xb56a3a, 0xd3976a, 0xe8c4a0);
        Like(Mat.Molten, Mat.MoltenGold, 0x2b1305, 0x5f2f0a, 0xa05f14, 0xd39429, 0xeabf63, 0xf5de9e);
        Like(Mat.Molten, Mat.MoltenSilver, 0x261816, 0x54363a, 0x8f665f, 0xc09a8c, 0xddc3b5, 0xf0e2d8);
        Like(Mat.Molten, Mat.MoltenCopper, 0x260a06, 0x59180b, 0x9b3215, 0xca5a30, 0xe08e62, 0xefc09f);
        Like(Mat.Molten, Mat.MoltenTin, 0x23201d, 0x474139, 0x787063, 0xa69d8d, 0xc8c0b0, 0xe0dace);
        Like(Mat.Molten, Mat.MoltenZinc, 0x1a2023, 0x3a4346, 0x687377, 0x97a1a3, 0xbdc4c3, 0xdadedb);
        Like(Mat.Molten, Mat.MoltenLead, 0x151418, 0x2d2b31, 0x4d4a50, 0x757074, 0x9d9795, 0xbfb8b0);
        Like(Mat.Molten, Mat.MoltenNickel, 0x261608, 0x543413, 0x8f6426, 0xc29448, 0xdcbb7c, 0xeeddb2);
        Like(Mat.Molten, Mat.MoltenBronze, 0x241006, 0x52260a, 0x8d4a14, 0xbd742a, 0xd7a05c, 0xeaca98);
        Like(Mat.Molten, Mat.MoltenBrass, 0x26150a, 0x57370c, 0x94681a, 0xc29a38, 0xdabf6c, 0xecdda6);
        Like(Mat.Molten, Mat.MoltenRoseGold, 0x280f0b, 0x5a241b, 0x984c3a, 0xc67c64, 0xdda78f, 0xeeccb9);
        Like(Mat.Molten, Mat.MoltenSterling, 0x1e1a1e, 0x453d43, 0x7d7074, 0xaea1a0, 0xd0c5c0, 0xe8e0da);
        Like(Mat.Molten, Mat.MoltenElectrum, 0x25200d, 0x524819, 0x8c8033, 0xb9ae5c, 0xd4cb8c, 0xe8e3bb);
        Like(Mat.Molten, Mat.MoltenCupronickel, 0x23130e, 0x502d20, 0x8a563e, 0xb78468, 0xd2ab92, 0xe6cebc);
        Like(Mat.Molten, Mat.MoltenSolder, 0x1b1c1e, 0x3c3e40, 0x6b6c6c, 0x999997, 0xbcbab6, 0xd8d6d0);
        Like(Mat.Molten, Mat.MoltenSteel, 0x1f0d09, 0x4c1f10, 0x894623, 0xbf7f4a, 0xe0b684, 0xf3dfc0);
        Like(Mat.Molten, Mat.Alloy, 0x1c0e09, 0x422012, 0x77401f, 0xa86a39, 0xc99a6a, 0xe2c6a0);
    }

    static readonly (Color[] ramp, float odd)[] grains = new (Color[], float)[Core.Material.All.Length];
    static void Grain(Mat mat, float odd, params uint[] ramp) => grains[(int)mat] = (Array.ConvertAll(ramp, C), odd);
    // the colour of a grain of that shade; nothing when it has no ramp. In four tones, not a blur of them
    public static Color32? Grains(int mat, byte shade)
    {
        var (ramp, odd) = grains[mat]; if (ramp == null) return null; float t = shade / 256f; if (t < odd) return ramp[ramp.Length - 1];
        t = (t - odd) / (1 - odd); var c = ramp[t < .16f ? 0 : t < .5f ? 1 : t < .84f ? 2 : 3];
        // (a powder is one thing: its grains are not far from one another)
        return Core.Material.All[mat].kind == Kind.Powder ? Color.Lerp(c, (ramp[1] + ramp[2]) * .5f, .38f) : c;
    }

    // another with the same picture, in its own colours
    static void Like(Mat one, Mat other, params uint[] ramp) { pictures[(int)other] = pictures[(int)one]; ramps[(int)other] = Array.ConvertAll(ramp, C); }

    // where a cell of a liquid with a texture reads it: it sways slowly, more in some rows than in others, so that it seems to move as one
    public static byte Flow(int mat, int x, int y, int frame)
    {
        float t = frame / (mat == (int)Mat.Lava ? 140f : mat == (int)Mat.Cement ? 400f : mat == (int)Mat.Oil || mat == (int)Mat.Molecular ? 160f : 80f);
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

    // ---- what the textures are made of. Nothing in them is outlined or round as a toy: worn surfaces, lit low from above and to the left, with dirt where it gathers
    static float Rough(float x, float y, float size, int seed) => Value(x, y, size, size, seed) * .52f + Value(x, y, size * .5f, size * .5f, seed + 1) * .3f + Value(x, y, size * .26f, size * .26f, seed + 2) * .18f;
    static float Grit(int x, int y, int seed) => Hash(x, y, seed) - .5f;
    // how much a surface faces the light
    static float Lit(Func<float, float, float> high, int x, int y) => high(x + 1, y - 1) - high(x - 1, y + 1);
    // lines of fracture, of so many cells apart; they waver, and are lost here and there. How far the nearest is
    static float Fracture(float x, float y, float wide, float high, int seed, float lost)
    {
        float bx = x + (Rough(x, y, wide * .8f, seed) - .5f) * wide * .9f, by = y + (Rough(x, y, wide * .8f, seed + 5) - .5f) * high * .9f; return Stones(bx, by, wide, high, seed + 9).edge + (Value(x, y, wide * 1.3f, wide * 1.3f, seed + 14) < lost ? 9 : 0);
    }
    // what has got to it: rust, damp, soot. In patches that end in single cells; 0 to 1
    static float Stain(int x, int y, float size, int seed, float from) { float much = Value(x, y, size, size * .8f, seed) * .68f + Value(x, y, size * .24f, size * .24f, seed + 1) * .32f; return much > from && Hash(x, y, seed + 2) < (much - from) * 9 ? Mathf.Min(1, (much - from) * 4) : 0; }

    // stone: old, split and split again, and grey but where something has run down it
    static float Rock(int x, int y)
    {
        float crack = Fracture(x, y, 21, 15, 1, .3f); if (crack < .7f) return .05f; float stain = Stain(x, y, 34, 21, .74f); if (stain > 0) return 1 + stain * .4f + Grit(x, y, 23) * .3f;
        return .4f + Lit((u, v) => Rough(u, v, 11, 24), x, y) * 1.15f + (Rough(x, y, 38, 28) - .5f) * .42f + (crack < 1.9f ? .12f : 0) + Grit(x, y, 31) * .12f;
    }

    // coal: in thin beds, black, that shine where they are freshly broken
    static float Coal(int x, int y)
    {
        float v = y + (Rough(x, y, 30, 41) - .5f) * 16, bed = Value(x, v, 60, 2.6f, 44), split = Fracture(x, y, 11, 8, 46, .35f); if (split < .6f) return .02f;
        return bed > .74f && Value(x, y, 7, 3, 60) > .55f ? 1.02f + (bed - .74f) * 1.8f : .16f + bed * .34f + Lit((a, b) => Rough(a, b, 7, 62), x, y) * .7f + Grit(x, y, 65) * .1f;
    }

    // ice: thick and dirty; one sees some way into it, to cracks that are not at the surface
    static float Ice(int x, int y)
    {
        float near = Fracture(x, y, 30, 24, 71, .38f), deep = Fracture(x + 200, y + 90, 17, 14, 88, .3f); if (near < .6f) return 1 + .6f * Value(x, y, 6, 6, 104);
        float tone = .34f + (Rough(x, y, 34, 105) - .5f) * .7f + Lit((a, b) => Rough(a, b, 15, 109), x, y) * .4f; if (near < 1.7f) tone += .14f; if (deep < .8f) tone += .13f; return Value(x, y, 11, 11, 113) > .68f && Hash(x, y, 114) > .84f ? tone + .24f : tone;
    }

    // the crystal that takes a charge: splinters pressed together, all leaning one way, dark until they are full
    static float Crystal(int x, int y)
    {
        float u = x + y * .62f + (Value(x, y, 34, 34, 121) - .5f) * 17, v = y + (Value(x, y, 26, 26, 122) - .5f) * 10; var a = Stones(u, v, 4.4f, 19, 124); if (a.edge < .45f) return a.id > .6f ? .82f : .03f;
        return (a.dx > .16f ? .12f : a.dx > -.06f ? .36f : .56f) + (a.id - .5f) * .36f + a.dy * .16f + (a.id > .965f && Mathf.Abs(a.dx) < .14f ? 1 : 0);
    }

    // iron: plates bolted side by side, scratched, with rust that runs down from the seams
    static float Metal(int x, int y)
    {
        const int Wide = 32, High = 16; int row = y / High, at = (x + row % 2 * 13) % W, n = at / Wide, u = at % Wide, v = y % High; float own = Hash(n, row, 131);
        float run = Value(x, 7, 5, 60, 132) * .6f + Value(x, y, 26, 30, 133) * .4f - v * -.018f; if (run > .87f && Hash(x, y, 135) < (run - .84f) * 8) return 1 + Mathf.Min(.9f, (run - .87f) * 5);
        if (u == 0 || v == 0) return .02f; if (v == High - 1) return .74f; if ((u == 3 || u == Wide - 3) && (v == 3 || v == High - 4)) return .9f; if ((u == 3 || u == Wide - 3) && (v == 2 || v == High - 5)) return .08f;
        float tone = .42f + (own - .5f) * .2f + (Value(x, y, 13, 1, 137) - .5f) * .2f + (Rough(x, y, 24, 138) - .5f) * .34f; var b = Stones(x + y * .5f + 300, y, 15, 11, 141); return b.id > .8f && Mathf.Abs(b.dy) < .05f && Mathf.Abs(b.dx) < .4f ? tone + .26f : tone;
    }

    // glass: thick, scratched and greasy; what light there is lies along it
    static float Glass(int x, int y)
    {
        float tone = .34f + (Rough(x, y, 46, 151) - .5f) * .42f + Grit(x, y, 154) * .05f; var a = Stones(x + y, (x - y) * .5f + 512, 13, 34, 155);
        if (a.id > .7f && Mathf.Abs(a.dx) < .045f && Mathf.Abs(a.dy) < .36f) tone += .2f + (a.id - .7f) * .6f; return Value(x, y, 19, 15, 158) > .74f && Hash(x, y, 159) > .6f ? tone - .16f : tone;
    }

    // lava: a black skin that keeps breaking, and the fire in the breaks
    static float Lava(int x, int y)
    {
        float open = Fracture(x, y, 19, 11, 161, .12f), thick = Rough(x, y, 30, 180); if (open < 8) { float hot = 1 - open / (1.2f + 3.4f * thick); if (hot > 0) return .42f + hot * .56f; }
        return .1f + (1 - thick) * .42f + Lit((a, b) => Rough(a, b, 9, 184), x, y) * .5f;
    }

    // any metal molten: the same, but heavier and slower: a skin drawn out as it slides, and long tears in it
    static float Melt(int x, int y)
    {
        float open = Fracture(x, y, 38, 9, 191, 0), thick = Rough(x, y, 34, 210); if (open < 8) { float hot = 1 - open / (1 + 3.4f * (1 - thick)); if (hot > 0) return .3f + hot * .62f; }
        return .04f + (1 - thick) * .3f + (Value(x, y, 26, 3, 214) - .5f) * .2f;
    }

    // still water, and whatever lies as still: darker and clearer places that drift, and some of what floats in it
    static float Murk(int x, int y) { float t = .5f + (Value(x, y, 70, 22, 201) - .5f) * .62f + (Value(x, y, 24, 7, 202) - .5f) * .3f; return Hash(x, y, 203) > .9985f ? t + .3f : t; }

    // mercury: a black mirror
    static float Mercury(int x, int y) { float swell = Value(x, y, 52, 13, 211) * .75f + Value(x, y, 24, 7, 212) * .25f, s = Mathf.Sin(swell * 10); return .3f + s * .16f + (s > .93f ? .4f : 0) + (swell - .5f) * .3f; }

    // earth: packed down, with gravel and what is left of roots
    static float Dirt(int x, int y)
    {
        var pebble = Stones(x + 200, y + 90, 12, 10, 221); if (pebble.id > .8f && pebble.dx * pebble.dx * 2 + pebble.dy * pebble.dy * 3 < .05f) return 1.05f + pebble.dy * .9f - pebble.dx * .5f + .25f;
        float bed = Value(x, y + (Rough(x, y, 50, 224) - .5f) * 26, 120, 9, 227); if (Fracture(x, y, 26, 9, 228, .55f) < .6f) return .05f;
        return .38f + (bed - .5f) * .5f + Lit((a, b) => Rough(a, b, 6, 244), x, y) * .6f + Grit(x, y, 247) * .26f;
    }

    // fungus: flesh in folds that lie over one another, gills under each, and here and there a pore that still has some light
    static float Fungus(int x, int y)
    {
        float bx = x + (Value(x, y, 13, 13, 281) - .5f) * 9, by = y + (Value(x, y, 13, 13, 282) - .5f) * 9; var fold = Stones(bx, by, 19, 9, 283); var pore = Stones(x, y, 5, 4.4f, 286);
        if (fold.edge < .9f) return .04f; if (pore.id > .955f && fold.edge > 2 && pore.dx * pore.dx + pore.dy * pore.dy < .05f) return 1.5f;
        float gill = fold.dy < -.12f ? (Mathf.Repeat(bx + fold.id * 7, 3) < 1 ? -.2f : .02f) : .1f;
        return .44f + fold.dy * .5f + (fold.id - .5f) * .2f + gill + (pore.edge < .7f && fold.dy >= -.12f ? -.1f : 0) + Broad(x, y, 288);
    }

    // clay: a bed that dried and split, and split again
    static float Clay(int x, int y)
    {
        float wide = Fracture(x, y, 24, 18, 251, 0), fine = Fracture(x + 90, y + 40, 9, 7, 270, .5f); if (wide < 1) return .02f; if (fine < .5f) return .16f;
        return .46f + (Rough(x, y, 30, 286) - .5f) * .4f + (wide < 2.4f ? .16f : 0) + Lit((a, b) => Rough(a, b, 14, 289), x, y) * .5f + Grit(x, y, 292) * .08f;
    }

    // granite: grains of dark stones locked together, few of them pale, and some as dried blood
    static float Granite(int x, int y)
    {
        var a = Stones(x + (Value(x, y, 5, 5, 301) - .5f) * 3, y, 3.4f, 2.8f, 302); float light = (Rough(x, y, 26, 305) - .5f) * .3f + a.dy * .08f; if (Fracture(x, y, 38, 28, 308, .55f) < .6f) return .02f;
        return a.id > .93f ? 1.15f + Hash(x, y, 325) * .5f : a.id > .84f ? .8f + light : a.id > .5f ? .42f + light + Grit(x, y, 326) * .08f : a.id > .22f ? .27f + light : .1f;
    }

    // marble: grey, with black veins that branch as if they grew there
    static float Marble(int x, int y)
    {
        float vein = Fracture(x, y + x * .5f, 44, 27, 331, .1f), thin = Fracture(x + 70, y - x * .5f, 19, 15, 350, .45f), wide = .5f + 1.5f * Value(x, y, 24, 24, 369); if (vein < wide) return vein < wide * .55f ? 1.1f + Hash(x, y, 370) * .4f : .14f; if (thin < .5f) return .3f;
        return .58f + (Rough(x, y, 40, 371) - .5f) * .5f - Mathf.Max(0, 4 - vein) * .05f + Grit(x, y, 374) * .06f;
    }

    // obsidian: black glass, broken in long shells with an edge of light
    static float Obsidian(int x, int y)
    {
        float bx = x + (Value(x, y, 24, 24, 381) - .5f) * 22, by = y + (Value(x, y, 24, 24, 382) - .5f) * 14; var a = Stones(bx + by * .5f, by, 27, 13, 383);
        if (a.edge < .8f) return a.dy > .1f && a.id > .4f ? .8f + a.id * .3f : .02f; float sheen = a.dx * .5f + a.dy; return .16f + (a.id - .5f) * .16f + Mathf.Max(0, sheen) * .42f + (a.edge < 1.7f && a.dy > .15f ? .2f : 0);
    }

    // cast metal, hammered or poured: how rough, how much of it is dirt, and how much of it gleams
    static float Cast(int x, int y, float size, int seed, float rough, float dirt, float gleam)
    {
        float lit = Lit((a, b) => Rough(a, b, size, seed), x, y), low = Rough(x, y, size, seed); if (low < dirt) return .06f + low * .3f; return lit * rough > gleam ? 1 + Mathf.Min(.8f, (lit * rough - gleam) * 2) : .44f + lit * rough + (Rough(x, y, size * 3.4f, seed + 4) - .5f) * .36f;
    }

    // gold: heavy, soft, black in its hollows
    static float Gold(int x, int y) => Fracture(x, y, 25, 17, 401, .45f) < .6f ? .04f : Cast(x, y, 10, 420, 1.7f, .3f, .42f);

    // silver: gone black with age, but where it was rubbed
    static float Silver(int x, int y)
    {
        float worn = Rough(x + y * .8f, y, 26, 431), line = Value(x + y * .8f, y, 24, 1.4f, 434); return worn < .42f ? .1f + worn * .5f + line * .1f : worn > .66f && line > .7f ? 1.1f + line * .5f : .34f + (worn - .42f) * 1.2f + (line - .5f) * .3f;
    }

    // copper: beaten, and eaten green from above, as it runs down
    static float Copper(int x, int y)
    {
        float run = Value(x, 40, 6, 90, 441) * .5f + Value(x, y, 28, 40, 442) * .5f + (Value(x, y, 5, 9, 443) - .5f) * .2f; if (run > .66f && Hash(x, y, 444) < (run - .64f) * 7) return 1 + Mathf.Min(.7f, (run - .66f) * 3 + Hash(x, y, 445) * .3f); return Cast(x, y, 9, 446, 1.3f, .2f, .9f);
    }

    // tin: dull, crumbled at the surface: it has the plague
    static float Tin(int x, int y) { float sick = Stain(x, y, 24, 451, .6f); return sick > 0 ? .12f + Hash(x, y, 455) * .24f : .52f + Lit((a, b) => Rough(a, b, 6, 456), x, y) * .7f + (Rough(x, y, 30, 459) - .5f) * .3f; }

    // zinc: leaves of frost, each ruled its own way
    static float Zinc(int x, int y)
    {
        var a = Stones(x + (Value(x, y, 7, 7, 461) - .5f) * 8, y + (Value(x, y, 7, 7, 462) - .5f) * 8, 19, 14, 463); float way = a.id * Mathf.PI * 7, k = Mathf.Repeat((x * Mathf.Cos(way) + y * Mathf.Sin(way)) / 4, 1); return Mathf.Repeat(a.id * 13, 1) * .44f + .16f + (k < .3f ? .1f : 0) + (Rough(x, y, 30, 466) - .5f) * .3f + Grit(x, y, 469) * .06f;
    }

    // lead: dull, dark, dented, with a pale bloom
    static float Lead(int x, int y) { float bloom = Stain(x, y, 22, 471, .7f); return bloom > 0 ? 1 + bloom * .4f : .38f + Lit((a, b) => Rough(a, b, 12, 475), x, y) * 1.5f + (Rough(x, y, 40, 478) - .5f) * .24f; }

    // nickel: ground flat, first one way and then the other
    static float Nickel(int x, int y) { float part = Rough(x, y, 15, 481); float line = part > .5f ? Value(x + y, x - y, 40, 1.5f, 482) : Value(x - y, x + y, 40, 1.5f, 483); return .4f + (line - .5f) * .44f + (Rough(x, y, 34, 484) - .5f) * .3f + (Mathf.Abs(part - .5f) < .012f ? -.2f : 0) + (line > .93f ? .4f : 0); }

    // bronze: cast in one piece, pitted all over, green in the pits
    static float Bronze(int x, int y) { var a = Stones(x, y, 6, 5, 491); float r = a.dx * a.dx + a.dy * a.dy; if (a.id > .66f && r < .05f) return a.id > .86f ? 1.2f + a.dy : .05f; if (a.id > .66f && r < .1f && a.dy < -.1f) return .72f; return Cast(x, y, 13, 494, 1, .16f, .9f); }

    // brass: turned on a lathe, long ago, and black where hands never got
    static float Brass(int x, int y) { float band = Value(9, y, 60, 5, 501), line = Value(x, y, 150, 1, 502); float worn = Rough(x, y, 34, 503); return .24f + band * .36f + (line - .5f) * .2f + (worn - .5f) * .7f + (band > .8f && worn > .5f ? .24f : 0); }

    // rose gold: drawn out in long soft waves
    static float RoseGold(int x, int y) { float wave = Mathf.Sin((y + (Rough(x, y, 44, 511) - .5f) * 40) * .72f), worn = Rough(x, y, 26, 514); return .38f + wave * .14f + (worn - .5f) * .7f + (wave > .92f && worn > .55f ? .3f : 0); }

    // sterling: slabs, polished, that no longer meet; the only one with the light of a mirror
    static float Sterling(int x, int y) { var a = Stones(x + y * .9f, y - x * .5f + 128, 34, 17, 521); if (a.edge < .8f) return .02f; float sweep = Mathf.Repeat((a.dx + a.dy) * 1.1f + a.id * 3, 1), t = .22f + Mathf.Abs(sweep - .5f) * .9f; return sweep < .05f ? 1.3f : t + (Value(x + y * .9f, y, 50, 1.2f, 524) - .5f) * .12f; }

    // electrum: it cooled in branches, as frost on a window
    static float Electrum(int x, int y) { float a = Fracture(x + y * .4f, y, 8, 22, 531, .1f), dark = Rough(x, y, 30, 549); return a < .8f ? .78f + (dark - .5f) * .6f + (dark > .66f ? .4f : 0) : .3f + (dark - .5f) * .5f + Mathf.Max(0, 2.4f - a) * .08f; }

    // cupronickel: milled, in arcs that lie one over another, as the inside of a machine
    static float Cupronickel(int x, int y) { const int Wide = 16, High = 8; int row = y / High, at = (x + row % 2 * 8) % W; float dx = at % Wide - 7.5f, dy = y % High + 3, r = Mathf.Sqrt(dx * dx + dy * dy), ring = Mathf.Repeat(r / 2.6f, 1); float worn = Rough(x, y, 30, 551); return y % High == 0 ? .1f : worn > .72f ? 1 + (worn - .72f) * 2 + ring * .2f : .26f + ring * .3f + (worn - .5f) * .5f; }

    // solder: a wrinkled skin, that ran and set
    static float Solder(int x, int y) { float bend = (Rough(x, y, 22, 561) - .5f) * 24, fold = Value(x + bend, y * .5f, 5, 40, 564) * .7f + Value(x + bend, y, 3, 9, 565) * .3f; return .16f + fold * .62f + (fold > .78f ? .16f : 0) + (Rough(x, y, 34, 566) - .5f) * .26f; }

    // steel: a floor to walk on: raised strokes, one one way and one the other, worn smooth in the middle
    static float Steel(int x, int y)
    {
        int u = x % 8, v = y % 8; bool other = (x / 8 + y / 8) % 2 == 0; int d = other ? u - v : u + v - 7; bool on = Mathf.Abs(d) <= 1 && (other ? u + v > 2 && u + v < 12 : u - v > -5 && u - v < 5); float worn = Rough(x, y, 32, 571), base_ = .28f + (worn - .5f) * .5f + Grit(x, y, 574) * .08f;
        return on ? (other ? d < 0 : d > 0) ? base_ + .34f : base_ + .14f : worn > .7f && Hash(x, y, 575) > .7f ? 1.1f : base_;
    }

    // diamond: rough, dark within, with faces that catch the light one by one
    static float Diamond(int x, int y)
    {
        var a = Stones(x + y * .5f, y, 13, 11, 581); float turn = Mathf.Atan2(a.dy, a.dx) / Mathf.PI * 3 + a.id * 3; int facet = Mathf.FloorToInt(turn); if (a.edge < .6f) return .02f; float t = Hash(facet + 9, Mathf.FloorToInt(a.id * 999), 584);
        return t > .9f ? 1.1f + a.dy * .4f : .16f + t * .5f + (Rough(x, y, 20, 585) - .5f) * .2f;
    }

    // uranium: pitch black lumps, and what is in them seeps out through the cracks
    static float Uranium(int x, int y) { float a = Fracture(x, y, 13, 10, 591, .42f); if (a < .8f) return 1 + .8f * Value(x, y, 15, 12, 610); return .3f + Lit((u, v) => Rough(u, v, 8, 611), x, y) * 1.1f + (Rough(x, y, 30, 614) - .5f) * .3f + (a < 2 ? .16f : 0); }

    // slag: what is left of a bad melt: a crust full of holes, with rust in the damp ones
    static float Slag(int x, int y)
    {
        var hole = Stones(x + (Value(x, y, 9, 9, 621) - .5f) * 8, y + (Value(x, y, 9, 9, 622) - .5f) * 7, 8, 6, 623); var small = Stones(x + 80, y + 33, 3.6f, 3.2f, 626); float far = hole.dx * hole.dx + hole.dy * hole.dy * 1.4f, wide = hole.id > .5f ? .04f + hole.id * .07f : 0;
        if (far < wide || small.id > .84f && small.dx * small.dx + small.dy * small.dy < .1f) return .02f; float rust = Stain(x, y, 24, 629, .7f); return rust > 0 ? 1.02f + rust * .4f + Hash(x, y, 634) * .3f : .4f + Lit((a, b) => Rough(a, b, 9, 632), x, y) * 1.1f + (Rough(x, y, 28, 635) - .5f) * .36f;
    }

    // wood: old boards, split along the grain, some gone black with rot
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
            float rot = Rough(x, y, 30, 78); if (Value(x, y, 26, 1.4f, 79) > .86f) return .1f;                             // a split
            tone += (rot - .5f) * .7f; return v == h - 1 ? tone + .08f : tone;
        }
    }
}
