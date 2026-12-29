using System;
using System.Threading.Tasks;
using Core;
using Engine;

// The textures: a picture of 512 x 512 for each material that has one (art/textures), whose edges meet, so that it is laid one beside another over the whole room.
// They come from the recipes in Paint/ (`Corefall.exe --paint art/textures`), and may be painted over by hand: any PNG of that size is read. What is kept is tones, not
// colours: a tone is a place in the material's own list of up to 256 colours, from dark to light. Terrain reads it where each cell is, so that a hole shows the same
// stone cut; an object takes its piece with it, and so does a grain of powder; a liquid and a gas read it at a place that wanders
public static class Skin
{
    public const int W = 512, H = 512;
    static readonly byte[][] pictures = new byte[Core.Material.All.Length][];
    static readonly Color32[][] colours = new Color32[Core.Material.All.Length][];

    public static bool Has(int mat) => pictures[mat] != null;
    public static byte At(int mat, int x, int y) => pictures[mat][(y & H - 1) * W + (x & W - 1)];
    public static Color32 Colour(int mat, byte tone) => colours[mat][tone];

    static string Folder => System.IO.Path.Combine(AppContext.BaseDirectory, "art", "textures");
    // a picture that is no material's: another state of one
    static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Color32[]> others = new System.Collections.Concurrent.ConcurrentDictionary<string, Color32[]>(); public static Color32[] Also(string name) => others.GetOrAdd(name, n => Texture2D.Load(System.IO.Path.Combine(Folder, n + ".png"))?.GetPixels32() ?? new Color32[W * H]);
    // called once at the start
    public static void Make()
    {
        if (Has((int)Mat.Rock)) return;
        Parallel.For(1, pictures.Length, m => { string file = System.IO.Path.Combine(Folder, (Mat)m + ".png"); if (Texture2D.Load(file) is Texture2D t && t.width == W && t.height == H) Take(m, t.GetPixels32()); else if (System.IO.File.Exists(file)) Program.Log("not a picture of 512 x 512: " + file); });
        for (int m = 1; m < pictures.Length; m++) if (Core.Material.All[m].kind == Kind.Powder) Cells.Looks[m] = pictures[m];
        // the energies: no longer one bright colour, but from their heart to their edge
        Grain(Mat.Fire, .06f, 0xff7a1e, 0xffa030, 0xffc850, 0xffe890, 0xffffff);
        Grain(Mat.Spark, .1f, 0x1f4a66, 0x3d7a99, 0x72abc0, 0xaed0d6, 0xeaf6f4);
        Grain(Mat.Magnet, .06f, 0x2a0f35, 0x4b1d5b, 0x713287, 0x9553a8, 0xc896d4);
        Grain(Mat.Frost, .08f, 0x4a6d78, 0x6d919a, 0x93b3b8, 0xb8cfd0, 0xe2eeec);
        Grain(Mat.Plasma, .1f, 0x3d1658, 0x6b2f90, 0x9a55bd, 0xc48cd9, 0xf0dcf4);
        Grain(Mat.Barrier, .14f, 0x8a34d8, 0xb052f0, 0xd884ff, 0xf0bcff, 0xffffff);
        Grain(Mat.Radiation, .06f, 0x24380f, 0x42631c, 0x67912c, 0x91b84c, 0xd0e69a);
    }
    static void Take(int m, Color32[] p)
    {
        var (_, few, which) = Sheet.Few(p, 256); var all = new Color32[256]; for (int i = 0; i < 256; i++) all[i] = few[i * few.Length / 256];
        for (int i = 0; i < which.Length; i++) which[i] = (byte)((which[i] * 256 + few.Length - 1) / few.Length); colours[m] = all; pictures[m] = which;
    }

    static readonly (Color[] ramp, float odd)[] grains = new (Color[], float)[Core.Material.All.Length];
    static Color C(uint rgb) => new Color((rgb >> 16) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f);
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
        if (Core.Material.All[mat].kind == Kind.Gas) { float g = frame / 26f; return At(mat, x + Mathf.RoundToInt(9 * Mathf.Sin(g * .31f + y * .021f)), y - Mathf.RoundToInt(g * 3 + 4 * Mathf.Sin(g * .23f + x * .03f))); }
        float t = frame / (mat == (int)Mat.Lava ? 140f : mat == (int)Mat.Cement ? 400f : mat == (int)Mat.Oil || mat == (int)Mat.Molecular ? 160f : 80f);
        return At(mat, x + Mathf.RoundToInt(5 * Mathf.Sin(t + y * .05f) + t * 2), y + Mathf.RoundToInt(3 * Mathf.Sin(t * .7f + x * .04f)));
    }

    // ---- noise that meets itself at the far side of what is as wide as this
    const int Wide = 1024;
    internal static float Hash(int x, int y, int seed)
    {
        unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177); h = (h ^ h >> 13) * 1103515245u; return ((h ^ h >> 16) & 0xffff) / 65536f; }
    }
    internal static int Round(int a, int n) => (a % n + n) % n;
    internal static float Value(float x, float y, float wide, float high, int seed)
    {
        int nx = Mathf.Max(1, Mathf.RoundToInt(Wide / wide)), ny = Mathf.Max(1, Mathf.RoundToInt(H / high));
        x *= nx / (float)Wide; y *= ny / (float)H;
        int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y); float fx = x - x0, fy = y - y0;
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        float V(int a, int b) => Hash(Round(a, nx), Round(b, ny), seed);
        return Mathf.Lerp(Mathf.Lerp(V(x0, y0), V(x0 + 1, y0), fx), Mathf.Lerp(V(x0, y0 + 1), V(x0 + 1, y0 + 1), fx), fy);
    }
    // stones of about so many cells: how far the edge between two is, which one this is, and where in it this lies, from its middle
    internal static (float edge, float id, float dx, float dy) Stones(float x, float y, float wide, float high, int seed)
    {
        int nx = Mathf.RoundToInt(Wide / wide), ny = Mathf.RoundToInt(H / high); float w = Wide / (float)nx, h = H / (float)ny;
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
}
