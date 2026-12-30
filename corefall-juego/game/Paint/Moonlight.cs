using System;
using System.Threading.Tasks;
using Engine;

// The sky of the grey moon, as the user approved it: not to be changed. It keeps the tools it was painted with. The land under it is in Skies.cs
public static class Moonlight
{
    const int W = 1024, H = 512;
    static Color C(uint rgb) => new Color((rgb >> 16) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f);
    static float Noise(float x, float y, float size, int seed) => Skin.Value(x, y, size, size, seed);
    static float Cloud(float x, float y, float size, int seed) => Noise(x, y, size, seed) * .55f + Noise(x, y, size * .47f, seed + 1) * .28f + Noise(x, y, size * .21f, seed + 2) * .17f;
    static float Smooth(float from, float to, float v) { v = Mathf.Clamp01((v - from) / (to - from)); return v * v * (3 - 2 * v); }

    // ---- shapes laid down as tubes that swell and thin: ribs, spines, limbs, roots, hulls. What is kept of each point is how far it comes out
    sealed class Relief
    {
        public readonly float[] high = new float[W * H];
        public void Disc(float cx, float cy, float r, float flat = 1)
        {
            int x0 = Mathf.FloorToInt(cx - r), x1 = Mathf.CeilToInt(cx + r), y0 = Mathf.Max(0, Mathf.FloorToInt(cy - r * flat)), y1 = Mathf.Min(H - 1, Mathf.CeilToInt(cy + r * flat));
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) { float dx = x - cx, dy = (y - cy) / flat, d = r * r - dx * dx - dy * dy; if (d <= 0) continue; int i = y * W + (x & W - 1); float h = Mathf.Sqrt(d); if (h > high[i]) high[i] = h; }
        }
        // through those points, smoothly, from one thickness to another; `knots` swells it so many times along the way, as the bones of a spine
        public void Tube(float from, float to, int knots, params (float x, float y)[] p)
        {
            for (int n = 0; n + 1 < p.Length; n++)
            {
                var a = p[Mathf.Max(0, n - 1)]; var b = p[n]; var c = p[n + 1]; var d = p[Mathf.Min(p.Length - 1, n + 2)]; int steps = Mathf.CeilToInt((Mathf.Abs(c.x - b.x) + Mathf.Abs(c.y - b.y)) / Mathf.Max(1, Mathf.Min(from, to) * .4f)) + 2;
                for (int k = 0; k <= steps; k++)
                {
                    float t = k / (float)steps, all = (n + t) / (p.Length - 1); float Along(float A, float B, float C, float D) => .5f * (2 * B + (C - A) * t + (2 * A - 5 * B + 4 * C - D) * t * t + (3 * B - A - 3 * C + D) * t * t * t);
                    float r = Mathf.Lerp(from, to, all); if (knots > 0) r *= .72f + .42f * Mathf.Abs(Mathf.Sin(all * knots * Mathf.PI)); Disc(Along(a.x, b.x, c.x, d.x), Along(a.y, b.y, c.y, d.y), Mathf.Max(.6f, r));
                }
            }
        }
        public float this[int x, int y] => high[(y & H - 1) * W + (x & W - 1)];
        // the light on it from above and to the left, 0 to 1; and how near its edge that is
        public float Lit(int x, int y) { float s = this[x - 1, y + 1] - this[x + 1, y - 1]; return Mathf.Clamp01(.5f - s * .28f); }
    }

    // the sky: black, with few stars, small and cold, and a stain of haze
    static Color Stars(int x, int y, Color deep, Color haze, int seed, float stars)
    {
        float cloud = Smooth(.42f, .9f, Cloud(x, y, 230, seed)); var c = Color.Lerp(deep, haze, cloud * (.86f + .14f * Skin.Hash(x, y, 92))); float s = Skin.Hash(x, y, seed + 6); if (s > stars * .0021f * (.3f + 1.6f * Noise(x, y, 120, seed + 5))) return c;
        float own = Skin.Hash(x, y, seed + 7); return Color.Lerp(c, C(0xb9c2c4), .12f + .6f * own * own * own);
    }

    // 2. On a dead moon: what covers the sky hides its sun, and only the edge of it is lit. On the hills stand things that nobody raised there
    public static Color[] Sky()
    {
        // the spires, thin, leaning together, hooked at the end
        var spires = new Relief(); foreach (var (x, tall, lean, thick) in new[] { (120f, 150f, 16f, 5f), (150f, 96f, 22f, 3.6f), (92f, 78f, 6f, 3f), (560f, 210f, -26f, 6.5f), (604f, 128f, -30f, 4.4f), (640f, 88f, -24f, 3f), (880f, 118f, 12f, 4f), (905f, 70f, 18f, 2.6f) }) spires.Tube(thick, .7f, 0, (x, 120), (x + lean * .3f, 150 + tall * .4f), (x + lean * .5f, 150 + tall * .75f), (x + lean * 1.5f, 150 + tall));
        const float Cx = 360, Cy = 330, R = 168; Color deep = C(0x020203), haze = C(0x11100f), rim = C(0xc9b28a), dust = C(0x2b2824), black = C(0x030304);
        var p = new Color[W * H]; Parallel.For(0, H, y => { for (int x = 0; x < W; x++) p[y * W + x] = At(x, y); }); return p;
        Color At(int x, int y)
        {
            var c = Stars(x, y, deep, haze, 420, 1.1f); float dx = x - Cx, dy = y - Cy, d = Mathf.Sqrt(dx * dx + dy * dy) - R, a = Mathf.Atan2(dy, dx);
            if (d > 0) { float ray = .55f + .45f * Skin.Value((a + 3.1416f) * 163, 60, 40, 60, 430) + .3f * (Skin.Value((a + 3.1416f) * 163, 200, 7, 60, 431) - .5f), side = .35f + .65f * Mathf.Clamp01(.5f + .5f * Mathf.Cos(a - 2.4f)); c = Color.Lerp(c, rim, Mathf.Clamp01((Mathf.Exp(-d / 2.2f) * .8f + Mathf.Exp(-d / 17) * .3f + Mathf.Exp(-d / 62) * .12f) * ray * side * (.9f + .1f * Skin.Hash(x, y, 94)))); }
            // on the black of it, barely, folds that go round: it is not a planet
            else { float fold = Skin.Value((a + 3.1416f) * 163 + d * 1.1f, 256 + d, 42, 23, 436); c = Color.Lerp(black, dust, Mathf.Clamp01(Smooth(.5f, .95f, fold) * .13f * Smooth(-R, -20, d))); }
            float mist = Mathf.Clamp01((250 - y) / 170f); c = Color.Lerp(c, dust, mist * .55f);
            if (spires[x, y] > 0) c = Color.Lerp(C(0x060607), rim, spires[x, y] < 1.6f && spires[x - 1, y + 1] <= 0 ? .2f : 0);
            return c;
        }
    }

    // the same, apart, for a sky in layers: its stars, over any width; what hides the sun, by the light about it, that lets the stars through (`side` cells to a side); and what stands on the hills
    public static Color[] StarsAlone(int wide, int high) { Color deep = C(0x020203), haze = C(0x11100f); var p = new Color[wide * high]; Parallel.For(0, high, y => { for (int x = 0; x < wide; x++) p[y * wide + x] = Stars(x, y, deep, haze, 420, 1.1f); }); return p; }
    public static Color[] Alone(int side)
    {
        const float R = 168; Color rim = C(0xc9b28a), dust = C(0x2b2824), black = C(0x030304); var p = new Color[side * side]; Parallel.For(0, side, v => { for (int u = 0; u < side; u++)
        {
            float dx = u - side / 2, dy = v - side / 2, d = Mathf.Sqrt(dx * dx + dy * dy) - R, a = Mathf.Atan2(dy, dx); int x = u + 360 - side / 2, y = v + 330 - side / 2;
            if (d > 0) { float ray = .55f + .45f * Skin.Value((a + 3.1416f) * 163, 60, 40, 60, 430) + .3f * (Skin.Value((a + 3.1416f) * 163, 200, 7, 60, 431) - .5f), of = .35f + .65f * Mathf.Clamp01(.5f + .5f * Mathf.Cos(a - 2.4f)); p[v * side + u] = new Color(rim.r, rim.g, rim.b, Mathf.Clamp01((Mathf.Exp(-d / 2.2f) * .8f + Mathf.Exp(-d / 17) * .3f + Mathf.Exp(-d / 62) * .12f) * ray * of * (.9f + .1f * Skin.Hash(x, y, 94))) * Smooth(side / 2, side / 2 - 40, d + R)); }
            else { float fold = Skin.Value((a + 3.1416f) * 163 + d * 1.1f, 256 + d, 42, 23, 436); var c = Color.Lerp(black, dust, Mathf.Clamp01(Smooth(.5f, .95f, fold) * .13f * Smooth(-R, -20, d))); c.a = 1; p[v * side + u] = c; }
        } }); return p;
    }
    // (the three tallest groups of them, `up` cells higher or lower)
    public static Color[] SpiresAlone(int up)
    {
        var spires = new Relief(); foreach (var (x, tall, lean, thick) in new[] { (120f, 150f, 16f, 5f), (150f, 96f, 22f, 3.6f), (92f, 78f, 6f, 3f), (560f, 210f, -26f, 6.5f), (604f, 128f, -30f, 4.4f), (640f, 88f, -24f, 3f), (880f, 118f, 12f, 4f), (905f, 70f, 18f, 2.6f) }) spires.Tube(thick, .7f, 0, (x, 120), (x + lean * .3f, 150 + tall * .4f), (x + lean * .5f, 150 + tall * .75f), (x + lean * 1.5f, 150 + tall));
        var p = new Color[W * H]; Color rim = C(0xc9b28a); for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { int v = y - up; if (v < 1 || v >= H - 1 || spires[x, v] <= 0) continue; var c = Color.Lerp(C(0x060607), rim, spires[x, v] < 1.6f && spires[x - 1, v + 1] <= 0 ? .2f : 0); c.a = 1; p[y * W + x] = c; } return p;
    }
}
