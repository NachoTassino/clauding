using System;
using System.Threading.Tasks;
using Core;
using Engine;

// What is seen behind the room, where there is nothing: only a picture, darker and softer than what one can touch. Two sheets as wide as Skin's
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

    // a wall in relief: `high` says how far each point of it comes out, and it is lit from above and to the left, in the few tones of a ramp; where `open`
    // is over 1 there is a hole, and towards one the wall goes darker, with a thread of light on the lip under it. `over` paints what is not of the ramp
    static Color32[] Wall(Func<int, int, float> high, Func<int, int, float> open, float relief, uint[] ramp, Func<int, int, Color, Color> over = null)
    {
        var h = new float[W * H]; var o = new float[W * H]; var p = new Color32[W * H]; var tones = Array.ConvertAll(ramp, C); const int Steps = 14;
        Parallel.For(0, H, y => { for (int x = 0; x < W; x++) { h[y * W + x] = high(x, y); o[y * W + x] = open(x, y); } });
        Parallel.For(0, H, y =>
        {
            int up = (y + 1 & H - 1) * W, down = (y - 1 & H - 1) * W;
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x, l = x - 1 & W - 1, r = x + 1 & W - 1; if (o[i] >= 1) { p[i] = default; continue; }
                float slope = h[down + r] - h[up + l] + .5f * (h[y * W + r] - h[y * W + l]) + .5f * (h[down + x] - h[up + x]);
                float t = .14f + h[i] * .62f - slope * relief - .3f * Smooth(.72f, 1, o[i]);
                if (o[up + x] >= 1) t += .3f;                                       // the lip under a hole
                // in few tones, one crossed with the next as a pixel artist would
                float at = Mathf.Clamp01(t) * Steps, part = at - Mathf.Floor(at); at = Mathf.Floor(at) + (part > .75f || part > .25f && (x + y & 1) == 0 ? 1 : 0);
                float k = Mathf.Min(at / Steps, 1) * (tones.Length - 1); int n = Mathf.Min((int)k, tones.Length - 2); var c = Color.Lerp(tones[n], tones[n + 1], k - n);
                p[i] = over == null ? c : over(x, y, c);
            }
        });
        return p;
    }

    // the sky: black, with stars of a few sizes and a breath of cloud
    static Color32[] Sky(uint deep, uint haze, int seed, float stars, Func<int, int, Color, Color> over = null)
    {
        var p = new Color32[W * H]; Color a = C(deep), b = C(haze);
        Parallel.For(0, H, y =>
        {
            for (int x = 0; x < W; x++)
            {
                float cloud = Smooth(.45f, .85f, Cloud(x, y, 210, seed)); cloud = Mathf.Floor(cloud * 9 + (x + y & 1) * .5f) / 9; var c = Color.Lerp(a, b, cloud);
                float thick = stars * (.5f + 1.6f * Noise(x, y, 120, seed + 5));
                for (int v = -1; v <= 1; v++)
                    for (int u = -1; u <= 1; u++)
                    {
                        if (u != 0 && v != 0) continue; float s = Skin.Hash(x + u & W - 1, y + v & H - 1, seed + 6); if (s > thick * .0042f) continue;
                        float own = Skin.Hash(x + u & W - 1, y + v & H - 1, seed + 7); bool middle = u == 0 && v == 0; if (!middle && own < .93f) continue;      // (only the largest have a cross)
                        var hue = own % .1f < .03f ? new Color(1, .8f, .62f) : own % .1f < .06f ? new Color(.68f, .82f, 1) : new Color(.95f, .95f, 1);
                        c = Color.Lerp(c, hue, middle ? .3f + .6f * own * own : .24f);
                    }
                p[y * W + x] = over == null ? c : over(x, y, c);
            }
        });
        return p;
    }

    // a ball in the sky, lit from one side: `face` its colour at each point of the ball
    static Color Ball(int x, int y, Color behind, float cx, float cy, float r, Vector2 sun, Func<float, float, Color> face, uint air)
    {
        float dx = (x - cx) / r, dy = (y - cy) / r, d = dx * dx + dy * dy; if (d > 1.16f) return behind;
        if (d > 1) { float edge = Smooth(1.16f, 1, d) * Mathf.Clamp01(.25f + dx * sun.x + dy * sun.y) * .55f; return Color.Lerp(behind, C(air), Mathf.Floor(edge * 7) / 7); }
        float z = Mathf.Sqrt(1 - d), light = dx * sun.x + dy * sun.y + z * .28f; light = Mathf.Clamp01(light * 1.25f + .1f); light = Mathf.Floor(light * 9 + (x + y & 1) * .5f) / 9;
        var c = face(dx / (.4f + .6f * z + .0001f), dy); return Color.Lerp(new Color(.022f, .022f, .035f), c, .07f + .93f * light);
    }

    // pits of many sizes, each with its rim: how much one comes out (over 0) or goes in
    static float Craters(float x, float y, float size, int seed, float many)
    {
        var s = Skin.Stones(x, y, size, size, seed); if (s.id > many) return 0; float r = (.2f + .22f * s.id / many), d = Mathf.Sqrt(s.dx * s.dx + s.dy * s.dy) / r;
        return d < .8f ? -.5f + .35f * d * d : d < 1 ? -.28f + (d - .8f) * 3 : d < 1.35f ? .32f * (1.35f - d) / .35f : 0;
    }

    // 1. The inside of an asteroid: loose dark rock full of pits and hollows, open here and there to the stars and to other rocks that go by
    static void Asteroid(Look l)
    {
        l.near = Wall((x, y) =>
        {
            float bx = x + (Noise(x, y, 60, 301) - .5f) * 34, by = y + (Noise(x, y, 60, 302) - .5f) * 34; var big = Skin.Stones(bx, by, 74, 58, 303); var small = Skin.Stones(bx, by, 17, 14, 306);
            float h = .28f + Cloud(x, y, 90, 308) * .42f + Mathf.Min(big.edge, 14) * .012f + (big.id - .5f) * .16f + (small.id - .5f) * .09f * Noise(x, y, 70, 309) + (Cloud(x, y, 13, 318) - .5f) * .3f;
            return h + Craters(x, y, 88, 311, .55f) * .5f + Craters(x + 40, y + 17, 34, 314, .5f) * .34f + (Skin.Hash(x, y, 317) - .5f) * .05f;
        }, (x, y) => Cloud(x + (Noise(x, y, 38, 320) - .5f) * 30, y, 230, 322) * 1.62f + Noise(x, y, 26, 326) * .1f, 1.5f, new uint[] { 0x0c0b10, 0x17151b, 0x232027, 0x312c34, 0x443d44, 0x5a5154 },
        (x, y, c) => Noise(x, y, 11, 330) > .84f && Skin.Hash(x, y, 331) > .55f ? Color.Lerp(c, C(0x6b4a34), .4f) : c);      // iron in it
        l.far = Sky(0x050509, 0x15101c, 340, 1, (x, y, c) =>
        {
            for (int n = 0; n < 9; n++)
            {
                float cx = 60 + n * 113 + Skin.Hash(n, 1, 341) * 40, cy = 60 + Skin.Hash(n, 2, 341) * 370, r = 5 + 17 * Skin.Hash(n, 3, 341) * Skin.Hash(n, 4, 341), dx = x - cx, dy = y - cy; if (dx * dx + dy * dy > r * r * 2) continue;
                float a = Mathf.Atan2(dy, dx), edge = r * (.8f + .22f * Mathf.Sin(a * 3 + n) + .12f * Mathf.Sin(a * 7 + n * 2)); float d = Mathf.Sqrt(dx * dx + dy * dy); if (d > edge) continue;
                float t = .25f + .5f * Mathf.Clamp01((-dx + dy) / (r * 1.6f) + .35f) + (Noise(x, y, 5, 345) - .5f) * .3f; c = Color.Lerp(C(0x08080c), C(0x4b434a), Mathf.Floor(t * 7) / 7);
            }
            return c;
        });
    }

    // 2. On a grey moon: hills one behind another, full of craters, under a black sky with the planet it goes round
    static void Moon(Look l)
    {
        float Hill(int x, float high, float size, int seed) => high + (Noise(x, 7, size, seed) - .5f) * size * .55f + (Noise(x, 90, size * .3f, seed + 1) - .5f) * size * .14f + (Noise(x, 200, 9, seed + 2) - .5f) * 3;
        l.near = Wall((x, y) =>
        {
            float top = Hill(x, 150, 260, 401), into = (top - y) / 150f;
            // seen from the side, its craters lie flat
            float h = .62f - into * .34f + (Cloud(x, y * 2.1f, 70, 404) - .5f) * .3f + Craters(x, y * 3, 104, 407, .5f) * .34f + Craters(x + 50, y * 3, 42, 410, .5f) * .22f + (Skin.Hash(x, y, 413) - .5f) * .05f;
            var stone = Skin.Stones(x, y, 23, 17, 414); if (stone.id > .84f && stone.dx * stone.dx + stone.dy * stone.dy < .03f) h += .2f - stone.dx * .6f;
            return h;
        }, (x, y) => y > Hill(x, 150, 260, 401) ? 1.2f : 0, 1.1f, new uint[] { 0x0d0e13, 0x191b22, 0x282a33, 0x3a3d47, 0x50535d, 0x6b6e77 });
        var sun = new Vector2(-.78f, .5f);
        l.far = Sky(0x04050a, 0x0d1020, 420, 1.15f, (x, y, c) =>
        {
            c = Ball(x, y, c, 640, 338, 88, sun, (u, v) =>
            {
                float bands = Skin.Value(u * 60 + 300, v * 190 + 300, 90, 17, 430) * .6f + Skin.Value(u * 60 + 300, v * 190 + 300, 30, 6, 433) * .4f, swirl = Cloud(u * 110 + 500, v * 110 + 200, 60, 436);
                return Color.Lerp(C(0x1c4f78), swirl > .52f ? C(0xa9c4cf) : C(0x3f8a94), Mathf.Clamp01(bands * .9f + (swirl - .4f) * .8f));
            }, 0x6fb4e0);
            c = Ball(x, y, c, 236, 402, 13, sun, (u, v) => Color.Lerp(C(0x57463e), C(0x9a8674), Noise(u * 20 + 80, v * 20 + 80, 9, 440)), 0x04050a);
            // the hills behind, fainter the further
            for (int n = 0; n < 3; n++)
            {
                float top = Hill(x, 236 - n * 26, 190 - n * 30, 450 + n * 5); if (y > top) continue; float t = .32f + n * .1f + (y > top - 2.2f ? .16f : 0) - (top - y) / 300f + (Cloud(x, y * 2, 40, 470 + n) - .5f) * .2f + Craters(x + n * 77, y * 3, 66, 480 + n, .45f) * .12f;
                c = Color.Lerp(C(0x080a10), C(0x3b404e), Mathf.Floor(Mathf.Clamp01(t) * 9 + (x + y & 1) * .5f) / 9);
            }
            return c;
        });
    }

    // 3. Basalt: columns of six sides, broken at their own heights, and between some the glow of what is still molten under them
    static void Basalt(Look l)
    {
        (float edge, float id, float dx, float across) Column(int x, int y)
        {
            float bend = (Skin.Value(x, y, 256, 480, 501) - .5f) * 44 + (Skin.Value(x, y, 90, 128, 502) - .5f) * 5; float at = x + bend; const float Wide = 1024f / 62;
            int n = Mathf.FloorToInt(at / Wide); float left = n * Wide + (Skin.Hash((n + 62) % 62, 3, 503) - .5f) * 6, right = (n + 1) * Wide + (Skin.Hash((n + 63) % 62, 3, 503) - .5f) * 6;
            if (at < left) { right = left; n--; left = n * Wide + (Skin.Hash((n + 62) % 62, 3, 503) - .5f) * 6; } else if (at > right) { left = right; n++; right = (n + 1) * Wide + (Skin.Hash((n + 63) % 62, 3, 503) - .5f) * 6; }
            float part = (at - left) / (right - left); return (Mathf.Min(at - left, right - at), Skin.Hash((n + 62) % 62, 9, 504), part, right - left);
        }
        float Molten(int x, int y) => Smooth(.56f, .74f, Cloud(x, y, 150, 520)) * (.55f + .45f * (1 - y / 484f));
        l.near = Wall((x, y) =>
        {
            var c = Column(x, y); float side = c.dx < .3f ? (.3f - c.dx) * 12 : c.dx > .74f ? (c.dx - .74f) * 14 : 0, joint = Mathf.Repeat(y + c.id * 211 + side, 47 + c.id * 40);
            float face = c.dx < .3f ? .66f : c.dx < .74f ? .46f : .24f;                // three of its sides are seen
            float h = face + (c.id - .5f) * .26f + (Noise(x * 3, y, 22, 508) - .5f) * .2f; if (c.edge < 1.2f) h = .04f; else if (joint < 1.3f) h -= .2f; else if (joint < 2.6f) h += .1f; else if (Skin.Hash(Mathf.FloorToInt((y + c.id * 211) / (47 + c.id * 40)), (int)(c.id * 9999), 512) > .72f) h -= .11f;
            return h + (Skin.Hash(x, y, 510) - .5f) * .035f;
        }, (x, y) => 0, .1f, new uint[] { 0x09080a, 0x141316, 0x201e22, 0x2d2b30, 0x3e3b40, 0x55514f }, (x, y, c) =>
        {
            var k = Column(x, y); float m = Molten(x, y); if (m < .05f) return c; if (k.edge < 1.2f) return Color.Lerp(c, Color.Lerp(C(0x9a2c0c), C(0xe07a24), Smooth(.4f, 1, m) * Noise(x, y, 9, 524)), m * .85f);
            return Color.Lerp(c, C(0x7a2a12), m * .34f * Mathf.Clamp01(1 - k.edge / 7));
        });
        l.far = new Color32[W * H];
    }

    // 4. Under the crust of a moon of ice: layers of old snow pressed blue, long cracks that catch the light, bubbles; and a break in it to the ringed planet
    static void Frozen(Look l)
    {
        float Crack(float x, float y, float size, int seed) { var s = Skin.Stones(x + (Noise(x, y, 40, seed + 3) - .5f) * 30, y + (Noise(x, y, 40, seed + 4) - .5f) * 22, size, size * .7f, seed); return s.edge; }
        l.near = Wall((x, y) =>
        {
            float bent = y + (Noise(x, y, 170, 601) - .5f) * 70 + (Noise(x, y, 44, 602) - .5f) * 10, layer = Skin.Value(x * .25f, bent, 260, 21, 603) * .6f + Skin.Value(x * .25f, bent, 260, 7, 604) * .4f;
            float h = .2f + layer * .42f + Cloud(x, y, 110, 606) * .3f; float a = Crack(x, y, 128, 610); if (a < 1) h += .34f; else if (a < 5) h -= .1f * (1 - a / 5);
            return h + Mathf.Min(Crack(x, y, 39, 616), 1.6f) * -.05f;
        }, (x, y) => Smooth(.0f, 1, Cloud(x, y * 1.5f, 270, 622) * 1.55f) * 1.07f, .8f, new uint[] { 0x070d18, 0x0f1c2e, 0x193047, 0x274860, 0x3b687e, 0x6a9cad }, (x, y, c) =>
        {
            var b = Skin.Stones(x, y, 19, 17, 630); float d = Mathf.Sqrt(b.dx * b.dx + b.dy * b.dy) * 18; bool some = Noise(x, y, 80, 633) > .58f && b.id > .45f; float r = 1.4f + b.id * 2.4f;
            return some && d < r && d > r - 1.1f ? Color.Lerp(c, C(0x86b8c4), .45f) : c;
        });
        var sun = new Vector2(.7f, .55f);
        l.far = Sky(0x03060c, 0x0a1a28, 640, 1.1f, (x, y, c) =>
        {
            for (int n = 0; n < 2; n++)
            {
                float cx = n == 0 ? 330 : 846, cy = n == 0 ? 300 : 190, r = n == 0 ? 66 : 34, dx = x - cx, dy = y - cy, ry = dy + dx * .3f, ring = Mathf.Sqrt(dx * dx + ry * ry * 19) / r; var before = c;
                c = Ball(x, y, c, cx, cy, r, sun, (u, v) => Color.Lerp(C(0x9c7a4c), C(0xe2c892), Skin.Value(u * 20 + 200, (v + u * .3f) * 130 + 200, 200, 13, 650 + n)), n == 0 ? 0xd8b87au : 0x9fb6c8u);
                if (n == 0 && ring > 1.32f && ring < 2.25f && (ry < 0 || dx * dx + dy * dy > r * r)) { float band = Skin.Value(ring * 90 + 100, 40, 9, 9, 660); if (ring > 1.8f && ring < 1.87f) band = 0; c = Color.Lerp(c, C(0xb9a482), Mathf.Floor(band * 6) / 6 * .62f); }
            }
            return c;
        });
    }

    // 5. The inside of a geode: bands of violet stone and, lining its hollows, crystals that point inwards
    static void Geode(Look l)
    {
        float Hollow(float x, float y) => Cloud(x, y, 250, 701) * 1.5f;
        l.near = Wall((x, y) =>
        {
            float o = Hollow(x, y); if (o < .74f)
            {
                // bands that follow the hollow, as in an agate
                float band = Mathf.Repeat(o * 34 + (Noise(x, y, 26, 704) - .5f) * 1.1f, 1); var s = Skin.Stones(x, y, 13, 11, 706); return .2f + band * .2f + Smooth(.3f, .74f, o) * .24f + (s.id - .5f) * .1f + (s.edge < .8f ? -.07f : 0) + (Noise(x, y, 60, 708) - .5f) * .16f;
            }
            // the points: long stones, two sides to each
            var a = Skin.Stones(x + y * .55f, y - x * .2f, 15, 38, 712); var b = Skin.Stones(x - y * .6f + 300, y + x * .15f, 11, 30, 716); bool first = a.id > b.id; var p = first ? a : b; float side = p.dx > 0 ? .3f : .62f;
            return side + (p.id - .5f) * .3f + p.dy * .3f - (p.edge < 1 ? .22f : 0);
        }, (x, y) => Hollow(x, y) * 1.04f, .25f, new uint[] { 0x0a0711, 0x170f24, 0x271a3b, 0x3b2857, 0x5a4183, 0x8c70bd }, (x, y, c) =>
        {
            float o = Hollow(x, y); if (o < .74f) return Color.Lerp(c, C(0x17394a), .5f * Smooth(.45f, .85f, Cloud(x, y, 150, 720))); var a = Skin.Stones(x + y * .55f, y - x * .2f, 15, 38, 712);
            return a.edge < 1.1f && a.id > .72f ? Color.Lerp(c, C(0xd9c4ff), .3f) : Skin.Hash(x, y, 722) > .9993f ? Color.Lerp(c, C(0xf4eaff), .7f) : c;
        });
        // and in the dark of them, more, far behind
        l.far = new Color32[W * H]; Parallel.For(0, H, y =>
        {
            for (int x = 0; x < W; x++)
            {
                var a = Skin.Stones(x + y * .5f, y, 24, 66, 730); var b = Skin.Stones(x - y * .45f + 70, y, 34, 90, 734); var p = a.id > .5f ? a : b; float t = .1f + (p.dx > 0 ? 0 : .2f) + p.id * .2f - (p.edge < 1 ? .15f : 0) + (Cloud(x, y, 160, 738) - .5f) * .5f;
                l.far[y * W + x] = Skin.Hash(x, y, 739) > .9997f ? C(0x7a68a4) : Color.Lerp(C(0x05030a), C(0x2c1d49), Mathf.Floor(Mathf.Clamp01(t) * 8 + (x + y & 1) * .5f) / 8);
            }
        });
    }

    // 6. A desert of rust: beds of sandstone laid down one over another and worn into arches, under a sky of dust with two moons
    static void Rust(Look l)
    {
        float Bent(int x, int y) => y + (Noise(x, y, 260, 801) - .5f) * 96 + (Noise(x, y, 74, 802) - .5f) * 20 + (Noise(x, y, 17, 803) - .5f) * 5;
        l.near = Wall((x, y) =>
        {
            // (each bed ends at a height of its own, and comes out as far as it is hard)
            float at = Bent(x, y); const float Thick = 512f / 14; int n = Mathf.FloorToInt(at / Thick); float low = n * Thick + Skin.Hash(Skin.Round(n, 14), 1, 804) * 20, high = (n + 1) * Thick + Skin.Hash(Skin.Round(n + 1, 14), 1, 804) * 20;
            if (at < low) { high = low; n--; low = n * Thick + Skin.Hash(Skin.Round(n, 14), 1, 804) * 20; } float hard = Skin.Hash(Skin.Round(n, 14), 2, 805), up = high - at, over = at - low;
            float grain = Skin.Value(x * .5f + at * (hard - .5f) * 3, at, 330, 5, 806), worn = Cloud(x, y, 64, 808), h = .13f + hard * .3f + grain * .15f + (worn - .5f) * .5f + (Cloud(x, y, 19, 812) - .5f) * .22f;
            float lip = Noise(x, n * 40, 46, 814); if (up < 5 * lip) h += .14f * lip; if (over < 7) h -= .2f * (1 - over / 7) * (.4f + lip);
            return h + (Skin.Hash(x, y, 811) - .5f) * .05f;
        }, (x, y) => (Skin.Value(x, y * .8f, 210, 190, 815) * .62f + Noise(x, Bent(x, y), 60, 816) * .3f + Noise(x, y, 18, 817) * .08f) * 1.7f, .9f, new uint[] { 0x120907, 0x23110d, 0x3a1d14, 0x54291b, 0x733a24, 0x9a5836 });
        l.far = new Color32[W * H]; var sky = Sky(0x120a10, 0x2a1413, 830, .5f); var sun = new Vector2(-.6f, .6f);
        Parallel.For(0, H, y =>
        {
            for (int x = 0; x < W; x++)
            {
                float low = 1 - y / 484f; var c = Color.Lerp(sky[y * W + x], C(0x5a2c1a), Mathf.Floor(low * low * .9f * 12 + (x + y & 1) * .5f) / 12);
                c = Ball(x, y, c, 632, 398, 26, sun, (u, v) => Color.Lerp(C(0x7a6250), C(0xc9ae90), Noise(u * 40 + 90, v * 40 + 90, 13, 840)), 0x5a2c1a); c = Ball(x, y, c, 190, 236, 11, sun, (u, v) => C(0xa08c7c), 0x5a2c1a);
                for (int n = 0; n < 2; n++)
                {
                    // table mountains
                    float shape = Skin.Value(x, 5, 150 - n * 40, 60, 850 + n), top = 96 - n * 34 + Smooth(.45f, .56f, shape) * (92 - n * 20) + (Noise(x, 9, 20, 854 + n) - .5f) * 7; if (y > top) continue;
                    float t = .5f - n * .22f + (Skin.Value(x, y, 200, 9, 860 + n) - .5f) * .35f + (y > top - 2 ? .2f : 0); c = Color.Lerp(C(0x1c0d0b), C(0x5e3020), Mathf.Floor(Mathf.Clamp01(t) * 8 + (x + y & 1) * .5f) / 8);
                }
                l.far[y * W + x] = c;
            }
        });
    }
}
