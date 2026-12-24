using System;
using System.Threading.Tasks;
using Core;
using Engine;

// What is seen behind the room, where there is nothing: only a picture, darker and softer than what one can touch. Dead stone, and in the dark behind it
// something too large to be stone: always black shapes on a dim haze, no more than half made out, and one cold light far off, the signal he came for. Two sheets as wide as Skin's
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

    // a ship broken in two, seen from the side: plates, ribs where they are gone, and what hangs out of it
    static void Wreck(Relief r, float x, float y, float size, float tilt)
    {
        float cos = Mathf.Cos(tilt), sin = Mathf.Sin(tilt); (float, float) P(float u, float v) => (x + (u * cos - v * sin) * size, y + (u * sin + v * cos) * size);
        r.Tube(7 * size, 15 * size, 0, P(-96, 2), P(-60, 0), P(-22, 1)); r.Tube(15 * size, 13 * size, 0, P(-40, 0), P(-14, 0)); for (int k = 0; k < 5; k++) { r.Tube(1.7f * size, .8f * size, 0, P(-8 + k * 8, -14 + k), P(-4 + k * 8, 0), P(-8 + k * 8, 14 - k * 2)); } r.Tube(1.8f * size, 1.2f * size, 0, P(-20, 11), P(6, 9), P(30, 3));
        r.Tube(12 * size, 9 * size, 0, P(46, -9), P(70, -14)); r.Tube(9 * size, 4 * size, 0, P(70, -14), P(92, -19)); r.Tube(3 * size, 1.5f * size, 0, P(-52, 8), P(-58, 26), P(-70, 34)); r.Tube(2.4f * size, 1 * size, 0, P(-34, -10), P(-30, -28)); r.Tube(2 * size, .8f * size, 0, P(66, -6), P(74, 10), P(72, 18));
        for (int k = 0; k < 9; k++) r.Disc(x + (14 + 30 * Skin.Hash(k, 1, 77)) * size, y + (-34 + 60 * Skin.Hash(k, 2, 77)) * size, (.8f + 2 * Skin.Hash(k, 3, 77)) * size);
    }

    // 1. An asteroid eaten hollow, as wood by worms: through the holes, the wreck of whoever came before, and the signal
    static void Asteroid(Look l)
    {
        var roots = new Relief(); for (int k = 0; k < 13; k++) { float x = k * 79 + 40 * Skin.Hash(k, 1, 301), y = Skin.Hash(k, 2, 301) * 500, a = Skin.Hash(k, 3, 301) * 6.3f; var p = new (float, float)[6]; for (int n = 0; n < 6; n++) { p[n] = (x, y); a += (Skin.Hash(k, n, 302) - .5f) * 1.7f; x += Mathf.Cos(a) * 52; y += Mathf.Sin(a) * 40; } roots.Tube(4.5f + 4 * Skin.Hash(k, 4, 301), 1.2f, 9, p); }
        l.near = Wall((x, y) =>
        {
            float bx = x + (Noise(x, y, 44, 303) - .5f) * 40, by = y + (Noise(x, y, 44, 304) - .5f) * 40; var small = Skin.Stones(bx, by, 15, 12, 306);
            return .2f + Cloud(x, y, 96, 308) * .4f + (small.id - .5f) * .07f + (Cloud(x, y, 12, 318) - .5f) * .34f + (Cloud(x, y, 34, 319) - .5f) * .4f + Craters(bx, by, 88, 311, .3f) * .3f + Mathf.Min(roots[x, y], 6) * .075f;
        }, (x, y) =>
        {
            // cells of many sizes, with thin walls between where it is most eaten
            if (roots[x, y] > .8f) return .5f; float bx = x + (Noise(x, y, 52, 320) - .5f) * 46, by = y + (Noise(x, y, 52, 321) - .5f) * 46; var cell = Skin.Stones(bx, by, 104, 82, 322); float eaten = Smooth(.32f, .52f, Cloud(x, y, 250, 325)); return Mathf.Clamp01(cell.edge / 20) * 1.75f * eaten * (cell.id > .15f ? 1 : .5f);
        }, .95f, new uint[] { 0x040405, 0x0d0d0f, 0x1b1b1d, 0x2d2c2b, 0x46423e, 0x675f56 });
        var ship = new Relief(); Wreck(ship, 430, 250, 1.35f, -.28f); Color deep = C(0x020304), haze = C(0x152023), hue = C(0x9fd0c4); var iron = Ramp(0x040607, 0x0f1416, 0x283234, 0x4d5855);
        l.far = Far((x, y) => { var c = Sky(x, y, deep, haze, 340, 1); c = Signal(x, y, c, 648, 322, hue, 1.3f); float s = ship[x, y]; return s <= 0 ? c : Tone(iron, (ship.Lit(x, y) - .42f) * 1.5f + (Noise(x, y, 9, 344) - .5f) * .16f + (x % 11 == 0 ? -.12f : 0), x, y); });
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

    // 3. Basalt: columns broken at their own heights, still hot in the deepest cracks; and past them, where they part, a throat that goes down with no end
    static void Basalt(Look l)
    {
        (float edge, float id, float part) Column(int x, int y)
        {
            float at = x + (Skin.Value(x, y, 256, 480, 501) - .5f) * 44 + (Skin.Value(x, y, 90, 128, 502) - .5f) * 5; const float Wide = 1024f / 58; int n = Mathf.FloorToInt(at / Wide); float Line(int k) => k * Wide + (Skin.Hash(Skin.Round(k, 58), 3, 503) - .5f) * 8;
            if (at < Line(n)) n--; else if (at > Line(n + 1)) n++; float left = Line(n), right = Line(n + 1); return (Mathf.Min(at - left, right - at), Skin.Hash(Skin.Round(n, 58), 9, 504), (at - left) / (right - left));
        }
        float Parts(int x, int y) => Smooth(.26f, .62f, Skin.Value(x, y * .6f, 256, 190, 512) * .85f + Noise(x, y, 60, 513) * .15f) * 1.16f;
        l.near = Wall((x, y) =>
        {
            var c = Column(x, y); float side = c.part < .3f ? (.3f - c.part) * 12 : c.part > .74f ? (c.part - .74f) * 14 : 0, joint = Mathf.Repeat(y + c.id * 211 + side, 90 + c.id * 170), face = c.part < .3f ? .74f : c.part < .74f ? .42f : .14f;
            float h = face * (.6f + .5f * Noise(x, y, 120, 505)) + (c.id - .5f) * .34f + (Cloud(x * 2, y, 30, 508) - .5f) * .5f + (Cloud(x, y, 9, 511) - .5f) * .2f; if (c.edge < 1.2f) h = 0; else if (joint < 1.2f && Noise(x, y, 13, 514) > .3f) h -= .3f; return h;
        }, (x, y) => { var c = Column(x, y); return Parts(x, y + (int)((c.id - .5f) * 120)) * (c.edge < 1 ? 1.03f : 1); }, .14f, new uint[] { 0x030303, 0x0b0a0b, 0x171516, 0x262322, 0x3b3532, 0x5a4f47 }, (x, y, c) =>
        {
            var k = Column(x, y); float hot = Smooth(.6f, .82f, Cloud(x, y, 150, 520)) * (1 - y / 460f); return hot <= .02f ? c : k.edge < 1.3f ? Color.Lerp(c, Color.Lerp(C(0x4a0f07), C(0xb0471a), Noise(x, y, 9, 524)), Mathf.Clamp01(hot * 1.3f)) : Color.Lerp(c, C(0x4a140a), hot * .4f * Mathf.Clamp01(1 - k.edge / 7));
        });
        // rings of flesh or of stone, one inside another, towards a little red light
        var ring = Ramp(0x030202, 0x120907, 0x30160e, 0x61291a); l.far = Far((x, y) =>
        {
            float px = Mathf.Repeat(x, 512) - 256, dx = px * .8f, dy = y - 226 + 24 * Mathf.Sin(px * .008f), a = Mathf.Atan2(dy, dx), d = Mathf.Sqrt(dx * dx + dy * dy); float wave = 5 * Mathf.Sin(a * 3 + 1) + 3 * Mathf.Sin(a * 7), t = MathF.Log(1 + Mathf.Max(0, d + wave * Mathf.Clamp01(d / 60)) / 9) * 3.3f, part = Mathf.Repeat(t, 1);
            float tooth = Mathf.Abs(Mathf.Sin(a * (9 + Mathf.Floor(t) * 2) + Mathf.Floor(t) * 2)), lit = (part > .5f ? (part - .5f) * 1.5f * (.45f + .55f * tooth) : .1f * part) * Smooth(290, 40, d) + .5f * Mathf.Exp(-d / 20) + (Cloud(x, y, 40, 530) - .5f) * .1f; return Tone(ring, lit, x, y);
        });
    }

    // 4. Under the crust of a moon of ice: through the breaks one sees down into the clear ice, and something is in it, whole, larger than the ship
    static void Frozen(Look l)
    {
        float Crack(float x, float y, float size, int seed) { var s = Skin.Stones(x + (Noise(x, y, 40, seed + 3) - .5f) * 30, y + (Noise(x, y, 40, seed + 4) - .5f) * 22, size, size * .7f, seed); return s.edge; }
        l.near = Wall((x, y) =>
        {
            float bent = y + (Noise(x, y, 170, 601) - .5f) * 70 + (Noise(x, y, 44, 602) - .5f) * 12, layer = Skin.Value(x * .25f, bent, 260, 21, 603) * .6f + Skin.Value(x * .25f, bent, 260, 7, 604) * .4f, h = .08f + layer * .36f + Cloud(x, y, 110, 606) * .3f + (Cloud(x, y, 13, 607) - .5f) * .16f, a = Crack(x, y, 128, 610);
            if (a < .9f) h += .3f; else if (a < 6) h -= .14f * (1 - a / 6); return h - Mathf.Min(Crack(x, y, 39, 616), 1.6f) * .06f;
        }, (x, y) => Smooth(.3f, .66f, Cloud(x, y * 1.3f, 280, 622)) * 1.35f + (Noise(x, y, 14, 626) - .5f) * .08f, .75f, new uint[] { 0x030506, 0x080e11, 0x101b20, 0x1c2d33, 0x32494e, 0x66807f });
        // it lies on its side: a skull without a face, the spine, the ribs, and limbs that are too many
        var it = new Relief(); it.Disc(262, 300, 43, .8f); it.Disc(236, 284, 30, .8f); foreach (var (x, y, a, b) in new[] { (222f, 268f, -26f, -86f), (232f, 262f, 10f, -112f), (246f, 260f, -14f, -74f), (258f, 262f, 22f, -98f), (216f, 278f, -44f, -62f) }) it.Tube(4.5f, .8f, 0, (x, y), (x + a * .2f, y + b * .4f), (x + a, y + b * .75f), (x + a * .5f, y + b)); it.Tube(15, 5, 23, (290, 306), (370, 330), (470, 322), (580, 282), (690, 262), (800, 286), (880, 336), (930, 330));
        for (int k = 0; k < 10; k++) { float x = 338 + k * 27, top = 326 - k * k * .55f, far = 104 - Mathf.Abs(k - 3) * 9; it.Tube(4.2f, 1.2f, 0, (x, top), (x - 24, top - far * .35f), (x - 18, top - far * .8f), (x + 8, top - far)); }
        foreach (var (x, y, a, b, c, d) in new[] { (300f, 290f, -30f, -90f, 20f, -190f), (318f, 300f, 34f, -120f, -14f, -236f), (640f, 266f, -40f, -84f, 6f, -196f), (668f, 262f, 40f, -70f, 86f, -176f), (330f, 322f, 30f, 60f, 96f, 128f), (300f, 326f, -50f, 60f, -36f, 134f), (610f, 280f, 56f, 70f, 40f, 150f) }) { it.Tube(8, 1, 0, (x, y), (x + a, y + b), (x + c, y + d), (x + c - a * .8f, y + d - 34), (x + c - a * 1.7f, y + d - 12)); it.Tube(4.5f, .8f, 0, (x + 8, y), (x + a * 1.9f, y + b * .8f), (x + c + a, y + d * .8f), (x + c + a * 1.6f, y + d * .7f)); }
        var ice = Ramp(0x010304, 0x061014, 0x10232a, 0x203d44, 0x3f6366); var soft = Blur(it.high, 3);
        l.far = Far((x, y) =>
        {
            float deep = .16f + .52f * Smooth(40, 480, y) * (.6f + .6f * Cloud(x, y * .6f, 190, 640)) + (Skin.Value(x + y * .35f, y, 46, 300, 643) - .5f) * .12f, crack = Crack(x, y, 170, 646); if (crack < .8f) deep += .13f;
            // black in the ice, and its back takes a little of what light comes down
            float s = Mathf.Clamp01(soft[y * W + x] / 7); float back = Mathf.Clamp01((soft[(y - 4 & H - 1) * W + x] - soft[(y + 4 & H - 1) * W + x]) * .05f); return Tone(ice, deep * (1 - .84f * s) + back * .2f, x, y);
        });
    }

    static float[] Blur(float[] a, int r)
    {
        var b = new float[W * H]; var c = new float[W * H]; float n = 2 * r + 1;
        Parallel.For(0, H, y => { for (int x = 0; x < W; x++) { float s = 0; for (int k = -r; k <= r; k++) s += a[y * W + (x + k & W - 1)]; b[y * W + x] = s / n; } }); Parallel.For(0, H, y => { for (int x = 0; x < W; x++) { float s = 0; for (int k = -r; k <= r; k++) s += b[(y + k & H - 1) * W + x]; c[y * W + x] = s / n; } }); return c;
    }

    // 5. The inside of a geode, that looks more like a mouth: rows of points about every hollow, and at the bottom of them something with the bands of an agate, and a slit
    static void Geode(Look l)
    {
        float Hollow(float x, float y) => Smooth(.36f, .74f, Cloud(x, y, 260, 701)) * 1.32f;
        (float dx, float id, float edge, float dy) Point(int x, int y) { var a = Skin.Stones(x + y * .55f, y - x * .2f, 14, 46, 712); var b = Skin.Stones(x - y * .6f + 300, y + x * .15f, 11, 36, 716); var p = a.id > b.id ? a : b; return (p.dx, p.id, p.edge, p.dy); }
        l.near = Wall((x, y) =>
        {
            float o = Hollow(x, y); if (o < .5f) { float band = Mathf.Repeat(o * 26 + (Noise(x, y, 26, 704) - .5f) * 1.4f, 1); var s = Skin.Stones(x, y, 13, 11, 706); return .17f + band * .22f + o * .34f + (s.id - .5f) * .1f + (s.edge < .8f ? -.07f : 0) + (Cloud(x, y, 60, 708) - .5f) * .36f; }
            var p = Point(x, y); return (p.dx > .06f ? .1f : p.dx > -.1f ? .86f : .5f) * (.55f + .6f * p.id) + p.dy * .3f - (p.edge < 1 ? .3f : 0);
        }, (x, y) => { float o = Hollow(x, y); if (o < .5f) return 0; var p = Point(x, y); return o + (p.id - .5f) * .34f + Mathf.Abs(p.dx) * .22f; }, .2f, new uint[] { 0x040305, 0x0e0a11, 0x1e1623, 0x33263a, 0x51405a, 0x86769a });
        var agate = Ramp(0x020103, 0x0a060d, 0x190f1c, 0x2f1c2e, 0x57374a); l.far = Far((x, y) =>
        {
            float px = Mathf.Repeat(x + 90, 512) - 256, dx = px + (Noise(x, y, 70, 730) - .5f) * 26, dy = (y - 244) * 1.25f + (Noise(x, y, 70, 731) - .5f) * 26, d = Mathf.Sqrt(dx * dx + dy * dy), lid = Mathf.Abs(dy) / (150 * Mathf.Sqrt(Mathf.Max(.02f, 1 - dx * dx / 52000f)));
            float ring = Mathf.Repeat(d / 15 + (Noise(x, y, 40, 733) - .5f) * .8f, 1), fibre = Skin.Value((Mathf.Atan2(dy, dx) + 3.1416f) * 163, d + 60, 6, 90, 735), slit = Mathf.Abs(dx) / (4 + 15 * Mathf.Max(0, 1 - dy * dy / 9000f));
            float t = d < 104 ? .3f + .3f * (1 - d / 104) + (fibre - .5f) * .34f : .1f + ring * .16f * Smooth(260, 100, d); if (d > 98 && d < 106) t = .05f; if (Mathf.Abs(dy) < 96) t *= Mathf.Clamp01(slit - .6f); t *= Smooth(1.1f, .7f, lid) * .85f + .15f; return Tone(agate, t + (Cloud(x, y, 22, 738) - .5f) * .1f, x, y);
        });
    }

    // 6. A desert of rust: a storm that never ends, a sun one can look at, and in the dunes the ribs of what died here, and a hull that did not get further
    static void Rust(Look l)
    {
        float Bent(int x, int y) => y + (Noise(x, y, 260, 801) - .5f) * 96 + (Noise(x, y, 74, 802) - .5f) * 20 + (Noise(x, y, 17, 803) - .5f) * 5;
        l.near = Wall((x, y) =>
        {
            float at = Bent(x, y); const float Thick = 512f / 14; int n = Mathf.FloorToInt(at / Thick); float Bed(int k) => k * Thick + Skin.Hash(Skin.Round(k, 14), 1, 804) * 20; if (at < Bed(n)) n--; float hard = Skin.Hash(Skin.Round(n, 14), 2, 805), up = Bed(n + 1) - at, over = at - Bed(n);
            float h = .06f + hard * .26f + Skin.Value(x * .5f + at * (hard - .5f) * 3, at, 330, 5, 806) * .14f + (Cloud(x, y, 64, 808) - .5f) * .5f + (Cloud(x, y, 15, 812) - .5f) * .3f, lip = Noise(x, n * 40, 46, 814); if (up < 5 * lip) h += .16f * lip; if (over < 7) h -= .22f * (1 - over / 7) * (.4f + lip); return h;
        }, (x, y) => (Skin.Value(x, y * .8f, 210, 190, 815) * .62f + Noise(x, Bent(x, y), 60, 816) * .3f + Noise(x, y, 18, 817) * .08f) * 1.75f + .34f * Mathf.Exp(-(y - 250) * (y - 250) / 14000f), .85f, new uint[] { 0x050302, 0x0f0906, 0x1e120c, 0x321d13, 0x4c2e1d, 0x76503a });
        var bones = new Relief(); bones.Tube(9, 5, 21, (150, 176), (220, 214), (320, 226), (420, 206), (500, 160)); for (int k = 0; k < 9; k++) { float x = 190 + k * 34, tall = 150 - (k - 4) * (k - 4) * 6; float low_ = 222 - (x - 330) * (x - 330) / 520f; bones.Tube(4.6f, 1.4f, 0, (x, low_), (x - 34, 210 + tall * .45f), (x - 22, 210 + tall * .9f), (x + 16, 214 + tall)); }
        var hull = new Relief(); Wreck(hull, 790, 206, 1.5f, .42f); Color low = C(0x4a2a1b), top = C(0x0d0706), sun = C(0xc79a72), black = C(0x070403);
        l.far = Far((x, y) =>
        {
            float gust = Skin.Value(x + y * 1.7f, y, 300, 40, 830) * .6f + Skin.Value(x + y * 1.7f, y, 120, 15, 833) * .4f, height = Mathf.Clamp01((y - 60) / 400f), t = (1 - height) * .8f + (gust - .5f) * .5f; var c = Color.Lerp(top, low, Mathf.Clamp01(t + (Skin.Hash(x, y, 95) - .5f) * .05f));
            float sx = x - 612, sy = y - 356, d = Mathf.Sqrt(sx * sx + sy * sy); c = Color.Lerp(c, sun, d < 21 ? .5f - .2f * gust : .24f * Mathf.Exp(-(d - 21) / 30));
            float b = bones[x, y]; if (b > 0) c = Color.Lerp(black, low, .16f + .34f * Mathf.Clamp01(bones.Lit(x, y) - .5f) + .2f * gust * (1 - height)); float s = hull[x, y]; if (s > 0) c = Color.Lerp(black, low, .3f * Mathf.Clamp01(hull.Lit(x, y) - .45f) + .1f + .2f * gust * (1 - height));
            for (int n = 0; n < 3; n++) { float dune = 206 - n * 40 + (Noise(x, 5, 220 - n * 50, 850 + n) - .5f) * 80 + (Noise(x, 90, 50, 854 + n) - .5f) * 12; if (y > dune) continue; c = Color.Lerp(low, black, .5f + n * .2f - .25f * Mathf.Clamp01((dune - y) / 50) + (Skin.Value(x, y + x * .1f, 90, 5, 860 + n) - .5f) * .14f); if (y > dune - 1.3f) c = Color.Lerp(c, sun, .15f - n * .04f); }
            return c;
        });
    }
}
