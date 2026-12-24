using System;
using System.Threading.Tasks;
using Core;
using Engine;

// What is seen behind the room, where there is nothing: only a picture, darker and softer than what one can touch. Each is a place in space
// of the stuff the ground there is made of: a sky, the land far off in flat black shapes on its haze, and the land near by. Nothing in the sky is an object. Two sheets as wide as Skin's
// textures: the near one, the rock at the back of the cave, stands still with the room and lets the far one through its holes; the far one, the sky,
// goes along with the view, and so looks far away. Lights fall on both. A new one is a row in `All`.
public static class Backdrop
{
    public const int W = Skin.W, H = Skin.H;
    const float Follows = .72f;                 // how much of the way of the view the sky goes with it
    public class Look { public string name; public Action<Look> paint; public Color32[] near, far; }

    public static readonly Look[] All =
    {
        new Look { name = "Sin fondo" },
        new Look { name = "Asteroide", paint = Asteroid },
        new Look { name = "Luna gris", paint = Moon },
        new Look { name = "Basalto", paint = Basalt },
        new Look { name = "Luna de hielo", paint = Frozen },
        new Look { name = "Geoda", paint = Geode },
        new Look { name = "Desierto de óxido", paint = Rust },
    };
    // painting one takes near half a second: it is done apart, once, and until then the one before is seen
    static int chosen, shown; static Task painting;
    public static int Chosen
    {
        get => chosen;
        set
        {
            chosen = (value % All.Length + All.Length) % All.Length; var l = All[chosen]; if (l.near != null || l.paint == null) { shown = chosen; return; } var before = painting;
            painting = Task.Run(() => { before?.Wait(); if (l.near != null) return; var made = new Look(); l.paint(made); l.far = made.far; System.Threading.Volatile.Write(ref l.near, made.near); });
        }
    }
    public static void Wait() { painting?.Wait(); shown = chosen; }
    public static bool Shows { get { if (shown != chosen && All[chosen].near != null) shown = chosen; return All[shown].near != null; } }

    // the row y of it, from the column `from` on; what light falls on each cell brightens it
    public static void Row(Color32[] into, int start, int y, int from, int count, Glow glow)
    {
        var l = All[shown]; int shift = Mathf.FloorToInt(from * Follows), row = (y & H - 1) * W; var light = new Glow.Ray(glow, from, y);
        for (int k = 0; k < count; k++)
        {
            int x = from + k; var c = l.near[row + (x & W - 1)]; if (c.a == 0) c = l.far[row + (x - shift & W - 1)];
            var g = light.Next(); if (g.x + g.y + g.z > .02f) c = new Color32(Lit(c.r, g.x), Lit(c.g, g.y), Lit(c.b, g.z), 255);
            into[start + k] = c;
        }
    }
    static byte Lit(byte c, float by) { int v = (int)(c * (1 + by * 1.7f) + by * 7); return (byte)(v > 255 ? 255 : v); }

    // ---- the painting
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

    // what the others have in common with that one. `sky` is what is over the land; `ridge`, how high the land comes at each column, in three rows, the furthest first (0), and near by (3);
    // `high`, the relief of the near one, from its top down. Haze lies on the furthest, and a thread of light on every edge
    static void Land(Look l, Func<int, int, Color> sky, Func<int, int, float> ridge, uint mist, uint edge, Func<int, int, float, float> high, uint[] ramp, float relief = 1, Func<int, int, float, Color, Color> over = null)
    {
        var tops = new float[4][]; for (int n = 0; n < 4; n++) { tops[n] = new float[W]; for (int x = 0; x < W; x++) tops[n][x] = ridge(x, n); } Color haze = C(mist), rim = C(edge), black = C(0x030304);
        l.near = Wall((x, y) => high(x, y, tops[3][x] - y), (x, y) => y > tops[3][x] ? 1.2f : 0, relief, ramp, over == null ? null : (x, y, c) => over(x, y, tops[3][x] - y, c));
        l.far = Far((x, y) =>
        {
            var c = Color.Lerp(sky(x, y), haze, .5f * Mathf.Clamp01((262 - y) / 170f));
            for (int n = 0; n < 3; n++)
            {
                float top = tops[n][x]; if (y > top) continue; c = Color.Lerp(haze, black, .46f + n * .2f - .28f * Mathf.Clamp01((top - y) / 60f) + (Cloud(x, y * 2, 40, 470 + n) - .5f) * .14f);
                if (y > top - 1.4f || y > Mathf.Max(tops[n][x - 1 & W - 1], tops[n][x + 1 & W - 1]) + 1 && tops[n][x - 1 & W - 1] < top) c = Color.Lerp(c, rim, .15f - n * .035f);
            }
            return c;
        });
    }
    static float Rolling(float x, float high, float size, float much, int seed) => high + (Noise(x, 7, size, seed) - .5f) * size * much + (Noise(x, 90, size * .3f, seed + 1) - .5f) * size * much * .3f + (Noise(x, 200, 9, seed + 2) - .5f) * 3;

    // clouds of gas and dust, folded over themselves: how thick at that point, 0 to 1. `thread` is how much of it is drawn out in filaments
    static float Nebula(float x, float y, float size, int seed, float thread)
    {
        float bx = x + (Cloud(x, y, size * .8f, seed) - .5f) * size * 1.1f, by = y + (Cloud(x, y, size * .8f, seed + 4) - .5f) * size * 1.1f, n = Cloud(bx, by, size, seed + 8), f = 1 - Mathf.Abs(2 * Cloud(bx, by, size * .55f, seed + 12) - 1); return Mathf.Clamp01(Mathf.Lerp(Smooth(.4f, .86f, n), Smooth(.4f, .86f, n) * .35f + Smooth(.78f, 1, f) * Smooth(.3f, .6f, n), thread));
    }
    static Color Glow(Color c, Color hue, float much, int x, int y) => Color.Lerp(c, hue, Mathf.Clamp01(Mathf.Floor(Mathf.Clamp01(much) * 40 + Skin.Hash(x, y, 96)) / 40));

    // 1. On an asteroid of bare stone, among the rest of what it broke off from: a belt of crumbs and dust across the sky, and far off the signal
    static void Asteroid(Look l)
    {
        Color deep = C(0x020304), haze = C(0x0d1012), belt = C(0x4a453f), hue = C(0x9fd0c4);
        Land(l, (x, y) =>
        {
            var c = Sky(x, y, deep, haze, 340, 1.1f); float off = y - 352 - 34 * Mathf.Sin(x * Mathf.PI / 256 + 1) - (Noise(x, 5, 90, 341) - .5f) * 40, thick = Mathf.Exp(-off * off / 2600); c = Glow(c, belt, thick * (.08f + .42f * Nebula(x, y * 1.6f, 130, 342, .3f)), x, y);
            // the crumbs: a few cells each, half of each in the light
            for (int k = 0; k < 2; k++) { float size = k == 0 ? 13 : 29; var s = Skin.Stones(x, y, size, size * .8f, 350 + k * 3); float r = (k == 0 ? .1f : .085f) * (.5f + s.id), d = s.dx * s.dx + s.dy * s.dy * 1.7f; if (s.id < thick * (k == 0 ? .62f : .4f) && d < r * r) c = Color.Lerp(C(0x08090a), C(0x6b645b), Mathf.Clamp01(.28f + (s.dy - s.dx) / r * .34f)); }
            return Signal(x, y, c, 690, 330, hue, .8f);
        }, (x, n) => { float r = n < 3 ? Rolling(x, 214 - n * 26, 150 - n * 20, .62f, 360 + n * 5) : Rolling(x, 122, 240, .4f, 380); return r + Mathf.Abs(Noise(x, 30, 26, 384 + n) - .5f) * (n < 3 ? 26 : 12); }, 0x25272a, 0xaab0ae,
        (x, y, d) => .46f - d / 330 + (Cloud(x, y * 1.8f, 62, 390) - .5f) * .5f + (Cloud(x, y * 1.5f, 15, 394) - .5f) * .34f + Craters(x, y * 2.6f, 70, 397, .4f) * .26f - (Skin.Stones(x + (Noise(x, y, 30, 400) - .5f) * 26, y + (Noise(x, y, 30, 401) - .5f) * 20, 52, 26, 402).edge < .8f ? .05f : 0), new uint[] { 0x030304, 0x0b0c0d, 0x17181a, 0x272829, 0x3b3b3a, 0x5a5853 }, .8f);
    }

    // 3. Basalt: a plain of broken columns, still hot in the deepest cracks, under the embers of a cloud that is going out
    static void Basalt(Look l)
    {
        const int Many = 74; float Line(int k) => (k + (Skin.Hash(Skin.Round(k, Many), 3, 503) - .5f) * .5f) * W / Many; int Of(float x) { int n = Mathf.FloorToInt(x * Many / W); return x < Line(n) ? n - 1 : x >= Line(n + 1) ? n + 1 : n; }
        float Step(int x, int n) { int k = Of(Mathf.Repeat(x + n * 211, W)); float mid = (Line(k) + Line(k + 1)) * .5f - n * 211; return (n < 3 ? Rolling(mid, 212 - n * 28, 190 - n * 30, .7f, 510 + n * 5) : Rolling(mid, 118, 240, .42f, 530)) + (Skin.Hash(Skin.Round(k, Many), n, 535) - .5f) * (30 - n * 3); }
        Color deep = C(0x040203), ember = C(0x8a2a12), heart = C(0xc8622c), soot = C(0x050303);
        Land(l, (x, y) =>
        {
            var c = Sky(x, y, deep, C(0x140806), 540, .8f); float n = Nebula(x, y, 250, 541, .45f) * (.45f + .55f * Smooth(470, 230, y)); c = Glow(c, ember, n * .5f, x, y); c = Glow(c, heart, Smooth(.55f, 1, n) * .34f, x, y); return Glow(c, soot, Smooth(.5f, .72f, Cloud(x, y * 1.3f, 120, 560)) * .75f, x, y);
        }, Step, 0x2a120c, 0xb8603a,
        (x, y, d) => { int k = Of(Mathf.Repeat(x + 633, W)); float at = Mathf.Repeat(x + 633, W), edge = Mathf.Min(at - Line(k), Line(k + 1) - at), part = (at - Line(k)) / (Line(k + 1) - Line(k)); return edge < 1 ? 0 : (part < .32f ? .5f : part < .76f ? .32f : .16f) - d / 420 + (Skin.Hash(Skin.Round(k, Many), 9, 564) - .5f) * .16f + (Cloud(x * 2, y, 30, 565) - .5f) * .4f; }, new uint[] { 0x030303, 0x0b0a0a, 0x171414, 0x262120, 0x3a3230, 0x574a44 }, .14f,
        (x, y, d, c) => { float at = Mathf.Repeat(x + 633, W); int k = Of(at); float edge = Mathf.Min(at - Line(k), Line(k + 1) - at), hot = Smooth(.5f, .74f, Cloud(x, y, 130, 570)) * Mathf.Clamp01((d - 8) / 40); return hot < .03f ? c : edge < 1 ? Color.Lerp(c, Color.Lerp(C(0x4a1108), C(0xb84e1c), Noise(x, y, 9, 574)), hot) : Color.Lerp(c, C(0x4a160b), hot * .34f * Mathf.Clamp01(1 - edge / 6)); });
    }

    // 4. A moon of ice, so far out that its sun is one star more: sheets that were pressed until they broke and stood on end, and the cold dust that drifts over them
    static void Frozen(Look l)
    {
        float Sheets(int x, int n) { float wide = 64 - n * 9, best = 0; for (int k = 0; k < 2; k++) { int many = Mathf.RoundToInt(W / wide); float cell = W / (float)many, at = Mathf.Repeat(x + k * cell * .5f + n * 97, W); int i = (int)(at / cell); float u = at / cell - i, tall = Skin.Hash(i % many, n + k * 7, 601), lean = .3f + .5f * Skin.Hash(i % many, n + k * 7, 602); best = Mathf.Max(best, (u < lean ? u / lean : (1 - u) / (1 - lean) * .8f) * tall * tall * (n < 3 ? 74 - n * 12 : 34)); } return (n < 3 ? Rolling(x, 182 - n * 24, 200, .24f, 605 + n * 5) : Rolling(x, 104, 260, .26f, 620)) + best; }
        float Crack(float x, float y, float size, int seed) => Skin.Stones(x + (Noise(x, y, 40, seed + 3) - .5f) * 30, y + (Noise(x, y, 40, seed + 4) - .5f) * 22, size, size * .6f, seed).edge; Color deep = C(0x010406), veil = C(0x2b5a60), pale = C(0x7fa9a6);
        Land(l, (x, y) =>
        {
            var c = Sky(x, y, deep, C(0x07161b), 630, 1.5f); float fall = Skin.Value(x + (Cloud(x, y, 150, 631) - .5f) * 120, y, 34, 460, 634), n = Nebula(x, y * .7f, 300, 636, .2f); c = Glow(c, veil, n * (.2f + .5f * fall) * .62f, x, y); c = Glow(c, pale, Smooth(.6f, 1, n * (.5f + fall * .7f)) * .22f, x, y);
            float s = Skin.Hash(x, y, 655); return s > .9988f - .0016f * n ? Color.Lerp(c, pale, .2f + .4f * Skin.Hash(x, y, 656)) : c;
        }, Sheets, 0x14282d, 0x9cc4c2,
        (x, y, d) => { float a = Crack(x, y, 74, 640), b = Crack(x + 90, y, 27, 646); return .42f - d / 260 + (Cloud(x, y * 1.4f, 80, 650) - .5f) * .5f + (Cloud(x, y, 13, 654) - .5f) * .12f + (d < 5 ? .14f : 0) - (b < .7f ? .03f : 0); }, new uint[] { 0x020405, 0x081014, 0x101e23, 0x1c3036, 0x334d52, 0x6a8886 }, .7f,
        // (its cracks are lines of light in it, not steps)
        (x, y, d, c) => { float a = Crack(x, y, 74, 640); return a < .7f && Noise(x, y, 50, 658) > .36f ? Color.Lerp(c, C(0x6a8886), .1f + .5f * Noise(x, y, 22, 659)) : c; });
    }

    // 5. The open heart of a geode as large as a hill: splinters of crystal to the end of what is seen, and over them gas drawn out in threads
    static void Geode(Look l)
    {
        float Points(int x, int n) { float best = 0; for (int k = 0; k < 3; k++) { float wide = 15 + k * 11 - n * 1.5f; int many = Mathf.RoundToInt(W / wide); float cell = W / (float)many, at = Mathf.Repeat(x + k * 37 + n * 61, W); int i = (int)(at / cell); float u = at / cell - i, id = Skin.Hash(i % many, n * 5 + k, 701), tip = .28f + .44f * Skin.Hash(i % many, n * 5 + k, 702); best = Mathf.Max(best, (u < tip ? u / tip : (1 - u) / (1 - tip)) * (14 + 62 * id * id * id) * (n < 3 ? .8f + k * .24f - n * .1f : .5f)); } return (n < 3 ? Rolling(x, 186 - n * 27, 210, .34f, 705 + n * 5) : Rolling(x, 100, 260, .3f, 720)) + best; }
        Color deep = C(0x030205), gas = C(0x432c57), thread = C(0x84709a);
        Land(l, (x, y) => { var c = Sky(x, y, deep, C(0x0d0714), 730, 1); float n = Nebula(x, y, 270, 731, .8f), wide = Nebula(x, y, 330, 751, 0); float worn = .35f + .9f * Cloud(x, y, 46, 760); c = Glow(c, gas, (wide * .3f + n * .34f) * worn, x, y); return Glow(c, thread, Smooth(.55f, 1, n * worn) * .24f, x, y); }, Points, 0x1c1226, 0xb79ccf,
        (x, y, d) => { var a = Skin.Stones(x + y * .55f, y, 13, 44, 740); var b = Skin.Stones(x - y * .6f + 300, y, 10, 34, 744); var p = a.id > b.id ? a : b; return ((p.dx > .08f ? .1f : p.dx > -.08f ? .66f : .4f) * (.5f + .6f * p.id) + p.dy * .2f - (p.edge < .9f ? .24f : 0)) * (1 - .5f * Mathf.Clamp01(d / 110)) + (Cloud(x, y, 60, 748) - .5f) * .2f; }, new uint[] { 0x030204, 0x0a070d, 0x150f1b, 0x251a2f, 0x3d2c4c, 0x6e5784 }, .2f);
    }

    // 6. A world of rust: dunes and what the wind has left standing between them, under a cloud of the same dust, with holes in it through which there are stars
    static void Rust(Look l)
    {
        float Dunes(int x, int n) { float r = n < 3 ? Rolling(x, 196 - n * 30, 230 - n * 40, .4f, 801 + n * 5) : Rolling(x, 112, 280, .34f, 820); if (n == 3) return r; float mesa = Noise(x, 40, 120 - n * 20, 826 + n); return r + Smooth(.62f, .7f, mesa) * (44 - n * 12) + Smooth(.72f, .78f, mesa) * 16; }
        Color deep = C(0x040303), dust = C(0x6b3a22), pale = C(0xa8754a), lane = C(0x080403);
        Land(l, (x, y) => { var c = Sky(x, y, deep, C(0x0d0705), 830, 1); float n = Nebula(x, y * 1.2f, 320, 831, .15f); c = Glow(c, dust, (.1f + n * .62f) * (.5f + .5f * Smooth(480, 180, y)), x, y); c = Glow(c, pale, Smooth(.62f, 1, n) * .26f, x, y); return Glow(c, lane, Smooth(.56f, .7f, Cloud(x + 90, y * 1.5f, 105, 850)) * .8f, x, y); }, Dunes, 0x2e180f, 0xc08a5c,
        (x, y, d) => { float ripple = Mathf.Sin((d + (Noise(x, y, 70, 860) - .5f) * 46) * .62f); return .44f - d / 300 + ripple * .055f * Smooth(.35f, .6f, Noise(x, y, 90, 861)) + (Cloud(x, y * 2, 84, 862) - .5f) * .44f + (Skin.Hash(x, y, 866) - .5f) * .05f; }, new uint[] { 0x050302, 0x100907, 0x20130d, 0x352016, 0x523422, 0x7d5539 }, .9f);
    }
}
