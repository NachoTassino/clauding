using System;
using System.Threading.Tasks;
using Engine;

// The backdrop of the grey moon, as the user approved it: not to be changed. It keeps the tools it was painted with
public static class Moonlight
{
    const int W = 1024, H = 512;
    public class Look { public Color32[] near, far; }
    public static (Color32[] near, Color32[] far) Paint() { var l = new Look(); Moon(l); return (l.near, l.far); }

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

    // a tone of a ramp, in steps that are lost in a grain as of old film: no lines between them
    static Color Tone(Color[] ramp, float t, int x, int y)
    {
        const int Steps = 26; t = Mathf.Clamp01((Mathf.Floor(Mathf.Clamp01(t) * Steps + Skin.Hash(x, y, 91)) + .001f) / Steps) * (ramp.Length - 1); int n = Mathf.Min((int)t, ramp.Length - 2); return Color.Lerp(ramp[n], ramp[n + 1], t - n);
    }
    static Color[] Ramp(params uint[] c) => Array.ConvertAll(c, C);

    // a wall in relief: `high` says how far each point of it comes out, and it is lit from above and to the left; where `open` is over 1 there is a hole, and
    // towards one the wall goes black, with a thread of light on the lip under it. `over` paints what is not of the ramp
    static Color32[] Wall(Func<int, int, float> high, Func<int, int, float> open, float relief, uint[] ramp, Func<int, int, Color, Color> over = null)
    {
        var h = new float[W * H]; var o = new float[W * H]; var p = new Color32[W * H]; var tones = Ramp(ramp);
        Parallel.For(0, H, y => { for (int x = 0; x < W; x++) { h[y * W + x] = high(x, y); o[y * W + x] = open(x, y); } });
        // (what is joined to neither the ground nor the roof would hang in the air: that is a hole too)
        var held = new bool[W * H]; var todo = new System.Collections.Generic.Stack<int>(); void Hold(int i) { if (!held[i] && o[i] < 1) { held[i] = true; todo.Push(i); } }
        for (int x = 0; x < W; x++) { Hold(x); Hold((H - 1) * W + x); }
        while (todo.Count > 0) { int i = todo.Pop(), x = i & W - 1, row = i - x; Hold(row + (x + 1 & W - 1)); Hold(row + (x - 1 & W - 1)); if (row > 0) Hold(i - W); if (row < (H - 1) * W) Hold(i + W); }
        for (int i = 0; i < o.Length; i++) if (!held[i]) o[i] = 1;
        Parallel.For(0, H, y =>
        {
            int up = (y + 1 & H - 1) * W, down = (y - 1 & H - 1) * W;
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x, l = x - 1 & W - 1, r = x + 1 & W - 1; if (o[i] >= 1) { p[i] = default; continue; }
                float slope = h[down + r] - h[up + l] + .5f * (h[y * W + r] - h[y * W + l]) + .5f * (h[down + x] - h[up + x]);
                float t = .06f + h[i] * .56f - slope * relief, near = Smooth(.66f, 1, o[i]); t *= 1 - .78f * near; if (o[up + x] >= 1) t += .34f; else if (o[(y + 2 & H - 1) * W + x] >= 1) t += .14f;
                var c = Tone(tones, t, x, y); p[i] = over == null ? c : over(x, y, c);
            }
        });
        return p;
    }

    // the sky: black, with few stars, small and cold, and a stain of haze
    static Color Sky(int x, int y, Color deep, Color haze, int seed, float stars)
    {
        float cloud = Smooth(.42f, .9f, Cloud(x, y, 230, seed)); var c = Color.Lerp(deep, haze, cloud * (.86f + .14f * Skin.Hash(x, y, 92))); float s = Skin.Hash(x, y, seed + 6); if (s > stars * .0021f * (.3f + 1.6f * Noise(x, y, 120, seed + 5))) return c;
        float own = Skin.Hash(x, y, seed + 7); return Color.Lerp(c, C(0xb9c2c4), .12f + .6f * own * own * own);
    }

    // the signal: a point, and what of it is seen in the haze, straight up and down
    static Color Signal(int x, int y, Color c, float cx, float cy, Color hue, float size = 1)
    {
        float dx = Mathf.Abs(x - cx), dy = Mathf.Abs(y - cy); if (dx > 90 * size || dy > 130 * size) return c; float d = Mathf.Sqrt(dx * dx + dy * dy) / size;
        float much = .5f * Mathf.Exp(-d / 9) + .16f * Mathf.Exp(-d / 34) + (dx < 1 ? .4f * Mathf.Exp(-dy / (26 * size)) : 0) + (dy < 1 ? .22f * Mathf.Exp(-dx / (13 * size)) : 0); if (dx < 1 && dy < 1) much = .95f; return Color.Lerp(c, hue, Mathf.Clamp01(much * (.9f + .1f * Skin.Hash(x, y, 93))));
    }

    static Color32[] Far(Func<int, int, Color> at) { var p = new Color32[W * H]; Parallel.For(0, H, y => { for (int x = 0; x < W; x++) { Color32 c = at(x, y); c.a = 255; p[y * W + x] = c; } }); return p; }

    // pits of many sizes, each with its rim: how much one comes out (over 0) or goes in
    static float Craters(float x, float y, float size, int seed, float many)
    {
        var s = Skin.Stones(x, y, size, size, seed); if (s.id > many) return 0; float r = (.2f + .22f * s.id / many), d = Mathf.Sqrt(s.dx * s.dx + s.dy * s.dy) / r;
        return d < .8f ? -.5f + .35f * d * d : d < 1 ? -.28f + (d - .8f) * 3 : d < 1.35f ? .32f * (1.35f - d) / .35f : 0;
    }

    // 2. On a dead moon: what covers the sky hides its sun, and only the edge of it is lit. On the hills stand things that nobody raised there
    static void Moon(Look l)
    {
        float Hill(int x, float high, float size, int seed) => high + (Noise(x, 7, size, seed) - .5f) * size * .55f + (Noise(x, 90, size * .3f, seed + 1) - .5f) * size * .16f + (Noise(x, 200, 9, seed + 2) - .5f) * 3;
        l.near = Wall((x, y) =>
        {
            float top = Hill(x, 132, 250, 401), into = (top - y) / 150f; var stone = Skin.Stones(x, y, 23, 17, 414);
            float h = .5f - into * .5f + (Cloud(x, y * 2.1f, 70, 404) - .5f) * .3f + Craters(x, y * 3, 104, 407, .5f) * .36f + Craters(x + 50, y * 3, 42, 410, .5f) * .22f + (Cloud(x, y * 1.6f, 14, 413) - .5f) * .2f; if (stone.id > .84f && stone.dx * stone.dx + stone.dy * stone.dy < .03f) h += .16f - stone.dx * .6f; return h;
        }, (x, y) => y > Hill(x, 132, 250, 401) ? 1.2f : 0, 1, new uint[] { 0x030304, 0x0b0b0d, 0x17171a, 0x272729, 0x3a3937, 0x59554e });
        // the spires, thin, leaning together, hooked at the end
        var spires = new Relief(); foreach (var (x, tall, lean, thick) in new[] { (120f, 150f, 16f, 5f), (150f, 96f, 22f, 3.6f), (92f, 78f, 6f, 3f), (560f, 210f, -26f, 6.5f), (604f, 128f, -30f, 4.4f), (640f, 88f, -24f, 3f), (880f, 118f, 12f, 4f), (905f, 70f, 18f, 2.6f) }) spires.Tube(thick, .7f, 0, (x, 120), (x + lean * .3f, 150 + tall * .4f), (x + lean * .5f, 150 + tall * .75f), (x + lean * 1.5f, 150 + tall));
        const float Cx = 360, Cy = 330, R = 168; Color deep = C(0x020203), haze = C(0x11100f), rim = C(0xc9b28a), dust = C(0x2b2824), black = C(0x030304);
        l.far = Far((x, y) =>
        {
            var c = Sky(x, y, deep, haze, 420, 1.1f); float dx = x - Cx, dy = y - Cy, d = Mathf.Sqrt(dx * dx + dy * dy) - R, a = Mathf.Atan2(dy, dx);
            if (d > 0) { float ray = .55f + .45f * Skin.Value((a + 3.1416f) * 163, 60, 40, 60, 430) + .3f * (Skin.Value((a + 3.1416f) * 163, 200, 7, 60, 431) - .5f), side = .35f + .65f * Mathf.Clamp01(.5f + .5f * Mathf.Cos(a - 2.4f)); c = Color.Lerp(c, rim, Mathf.Clamp01((Mathf.Exp(-d / 2.2f) * .8f + Mathf.Exp(-d / 17) * .3f + Mathf.Exp(-d / 62) * .12f) * ray * side * (.9f + .1f * Skin.Hash(x, y, 94)))); }
            // on the black of it, barely, folds that go round: it is not a planet
            else { float fold = Skin.Value((a + 3.1416f) * 163 + d * 1.1f, 256 + d, 42, 23, 436); c = Color.Lerp(black, dust, Mathf.Clamp01(Smooth(.5f, .95f, fold) * .13f * Smooth(-R, -20, d))); }
            float mist = Mathf.Clamp01((250 - y) / 170f); c = Color.Lerp(c, dust, mist * .55f);
            if (spires[x, y] > 0) c = Color.Lerp(C(0x060607), rim, spires[x, y] < 1.6f && spires[x - 1, y + 1] <= 0 ? .2f : 0);
            for (int n = 0; n < 3; n++) { float top = Hill(x, 206 - n * 22, 190 - n * 30, 450 + n * 5); if (y > top) continue; c = Color.Lerp(dust, black, .5f + n * .2f - .3f * Mathf.Clamp01((top - y) / 60f) + (Cloud(x, y * 2, 40, 470 + n) - .5f) * .12f); if (y > top - 1.4f) c = Color.Lerp(c, rim, .13f - n * .03f); }
            return c;
        });
    }
}
