using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Engine;
using static Brush;

// The backdrops, painted as the textures are, into two sheets of 1024 x 512: the land near by, with nothing over it, and the sky with the land far off. Both meet
// themselves at their sides. Each world is made of what its ground is made of
public static class Skies
{
    const int W = 1024, H = 512;
    public static readonly (string file, Func<(Color32[] near, Color32[] far)> of)[] All = { ("asteroid", Asteroid), ("moon", Moonlight.Paint), ("basalt", Basalt), ("ice", Ice), ("geode", Geode), ("rust", Rust) };

    struct C3 { public float r, g, b; public C3(float r, float g, float b) { this.r = r; this.g = g; this.b = b; } public static implicit operator C3(uint c) => new C3((c >> 16) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f); public static C3 operator *(C3 a, float k) => new C3(a.r * k, a.g * k, a.b * k); public static C3 operator +(C3 a, C3 b) => new C3(a.r + b.r, a.g + b.g, a.b + b.b); public static C3 Mix(C3 a, C3 b, float k) => new C3(a.r + (b.r - a.r) * k, a.g + (b.g - a.g) * k, a.b + (b.b - a.b) * k); }
    // (half a step of grain, so that dark skies have no bands)
    static Color32 Put(C3 c, int x, int y) { byte By(float v, int k) => (byte)Math.Clamp((int)(v * 255 + Hash(x, y, 70 + k)), 0, 255); return new Color32(By(c.r, 0), By(c.g, 0), By(c.b, 0), 255); }
    // a sheet of 512 over one of 1024: wide shapes, twice as large
    static float Big(float[] a, float x, float y) => At(a, x * .5f, y * .5f);

    // everything there is in a sky: gas that shines, in up to three colours from its edge to its heart; dust that hides it; stars of all sizes, few of them large
    sealed class Air { public uint deep, thin, gas, heart; public float much = 1, thread = .5f, dust = .8f, stars = 1, low; public int seed; }
    static C3[] Sky(Air a)
    {
        var x1 = Fbm(4, a.seed, 6, .52f); var y1 = Fbm(4, a.seed + 50, 6, .52f); var x2 = Bend(x1, y1, x1, 60); var body = Bend(Fbm(4, a.seed + 1, 7, .54f), x2, y1, 150); var veins = Bend(Ridge(5, 5, a.seed + 2, 6), x2, y1, 130); var lanes = Bend(Fbm(5, a.seed + 3, 7, .58f), y1, x1, 120); var fine = Bend(Ridge(14, 14, a.seed + 4, 4), x1, y1, 50); var p = new C3[W * H]; var tint = new C3[] { 0xb8c4cc, 0xccc4b4, 0xa8b8d0, 0xd0b8a0 };
        var hidden = new float[W * H];
        Parallel.For(0, H, y => { for (int x = 0; x < W; x++)
        {
            float b = Big(body, x, y), v = Big(veins, x, y), d = Big(lanes, x, y), f = Big(fine, x, y), high = a.low > 0 ? Smooth(H, H - H * a.low, y) * .75f + .25f : 1; float e = Smooth(.38f, .82f, b) * (1 - a.thread) + Smooth(.3f, .74f, b) * Smooth(.2f, .75f, v) * a.thread * 1.5f; e = e * (.72f + .56f * f) * a.much * high; float dark = Smooth(.47f, .68f, d) * a.dust; hidden[y * W + x] = Math.Clamp(dark * 1.1f + e * .35f, 0, 1); e *= 1 - dark * .88f;
            C3 c = a.deep; c = C3.Mix(c, a.thin, Smooth(0, .4f, e)); c = C3.Mix(c, a.gas, Smooth(.24f, .8f, e)); c = C3.Mix(c, a.heart, Smooth(.7f, 1.25f, e)); p[y * W + x] = c * (1 - dark * .45f);
        } });
        var dice = new System.Random(a.seed); int many = (int)(2300 * a.stars); void Lay(int x, int y, C3 c, float k) { if (y < 0 || y >= H) return; int i = y * W + (x & W - 1); p[i] = p[i] + c * k; }
        for (int n = 0; n < many; n++) { int x = dice.Next(W), y = dice.Next(H); float m = (float)Math.Pow(dice.NextDouble(), 7), seen = 1 - hidden[y * W + x] * .92f; var c = tint[dice.Next(4)]; float k = (.1f + .85f * m) * seen; Lay(x, y, c, k); if (m > .5f && seen > .5f) { float g = (m - .4f) * .5f; Lay(x + 1, y, c, g * .5f); Lay(x - 1, y, c, g * .5f); Lay(x, y + 1, c, g * .5f); Lay(x, y - 1, c, g * .5f); } }
        return p;
    }

    // the land: `tops`, how high each row of it comes, the furthest first (0 to 2), and near by (3). Every far row is a slope with its own light, lost in the haze towards its foot
    static (Color32[] near, Color32[] far) Land(C3[] sky, Func<int, int, float> top, uint haze, uint rim, float[] slope, Sheet ground, float dim, float[] swell, Func<int, int, float, C3, C3> over = null, Func<int, int, float> each = null)
    {
        var tops = new float[4][]; for (int n = 0; n < 4; n++) { tops[n] = new float[W]; for (int x = 0; x < W; x++) tops[n][x] = top(x, n); } var near = new Color32[W * H]; var far = new Color32[W * H]; C3 mist = haze, edge = rim, black = 0x020203;
        Parallel.For(0, H, y => { for (int x = 0; x < W; x++)
        {
            int i = y * W + x; var c = C3.Mix(sky[i], mist, .62f * Smooth(330, 130, y));
            for (int n = 0; n < 3; n++)
            {
                float d = tops[n][x] - y; if (d < 0) continue; float l = At(slope, x * (1.5f - n * .25f) % S + n * 131, y * (1.9f - n * .35f) + n * 77), body = .52f - n * .13f; c = C3.Mix(black, mist, body) * (.42f + l * 1.16f); c = C3.Mix(c, mist, (.5f - n * .1f) * Smooth(6, 90 - n * 14, d)); float left = tops[n][x - 1 & W - 1], right = tops[n][x + 1 & W - 1], faces = Math.Clamp(.5f + (right - left) * .22f, 0, 1); c = c + edge * ((d < 1.2f ? .2f : d < 2.4f ? .08f : 0) * (.35f + faces) * (1 - n * .22f));
            }
            far[i] = Put(c, x, y);
            float t = tops[3][x] - y; if (t < 0) continue; int g = y * S + (x & M); float lit = swell[g], h = Math.Clamp(.5f + (tops[3][x + 1 & W - 1] - tops[3][x - 1 & W - 1]) * .2f, 0, 1); var q = new C3(ground.r[g], ground.g[g], ground.b[g]) * dim * (.4f + lit * 1.2f) * (1 - .45f * Smooth(20, 190, t)); q = C3.Mix(q, mist, .3f * Smooth(46, 0, t)); if (over != null) q = over(x, y, t, q); q = q + edge * ((t < 1.2f ? .22f : t < 2.4f ? .09f : 0) * (.35f + h)); near[i] = Put(q, x, y);
        } });
        return (near, far);
    }
    static float Rolling(float[] n, float x, int row, float high, float much) => high + ((At(n, x * .5f, row * 61 + 11) - .5f) * 1.5f + (At(n, x, row * 83 + 40) - .5f) * .3f) * much;

    static (Color32[], Color32[]) Asteroid()
    {
        var sky = Sky(new Air { seed = 2001, deep = 0x020304, thin = 0x0c0e10, gas = 0x2c2a28, heart = 0x5a5248, much = .95f, thread = .45f, dust = .75f, stars = 1.1f }); var hill = Fbm(5, 2010, 5, .5f); var crag = Ridge(9, 9, 2011, 6);
        // the belt it is part of: crumbs, half of each in the light, thick along a line that crosses the sky
        var dice = new System.Random(2012); for (int k = 0; k < 900; k++) { float x = (float)dice.NextDouble() * W, line = 372 + 30 * MathF.Sin(x / W * 6.2832f + 1), off = ((float)dice.NextDouble() + (float)dice.NextDouble() + (float)dice.NextDouble() - 1.5f) * 78, r = .5f + 3 * (float)Math.Pow(dice.NextDouble(), 9), turn = (float)dice.NextDouble() * 3, tone = .5f + .5f * (float)dice.NextDouble(); int R = (int)r + 2; for (int v = -R; v <= R; v++) for (int u = -R; u <= R; u++) { float a = MathF.Atan2(v, u) + turn, edge = r * (.86f + .16f * MathF.Sin(a * 2 + k) + .1f * MathF.Sin(a * 5 + k * 2)), d = MathF.Sqrt(u * u + v * v); int y = (int)(line + off) + v; if (d > edge || y < 0 || y >= H) continue; float l = Math.Clamp(.34f + (v - u) / (r + .6f) * .42f, .05f, 1) * tone; sky[y * W + ((int)x + u & W - 1)] = C3.Mix(0x050506, 0x8a8072, l); } }
        Signal(sky, 690, 372, 0x9fd0c4);
        var h = Sum((Ridge(8, 8, 2013, 6), 34), (Fbm(6, 2014, 6, .55f), 40)); return Land(sky, (x, n) => n < 3 ? Rolling(hill, x, n, 196 - n * 26, 150 - n * 22) + At(crag, x, n * 90) * (34 - n * 7) : Rolling(hill, x, 3, 112, 90) + At(crag, x * 1f, 300) * 13, 0x22262b, 0xa9b4b8, Light(h, .55f), Textures.Recipes[Core.Mat.Rock](), .4f, Light(Sum((Fbm(5, 2015, 4), 60), (Pits(2016), 1)), .5f));
    }
    // hollows of many sizes, seen from the side: heights in cells
    static float[] Pits(int seed) { var a = new float[All2]; var dice = new System.Random(seed); for (int k = 0; k < 60; k++) { float cx = (float)dice.NextDouble() * S, cy = (float)dice.NextDouble() * S, r = 5 + 34 * (float)Math.Pow(dice.NextDouble(), 3); int R = (int)(r * 1.5f); for (int v = -R; v <= R; v++) for (int u = -R; u <= R; u++) { float d = MathF.Sqrt(u * u + v * v * 6.5f) / r; if (d > 1.45f) continue; a[((int)cy + v & M) * S + ((int)cx + u & M)] += d < 1 ? -r * .22f * (1 - d * d) + r * .05f * d : r * .05f * (1.45f - d) / .45f; } } return a; }
    const int All2 = Brush.All;
    static void Signal(C3[] p, int cx, int cy, C3 c) { for (int v = -110; v <= 110; v++) for (int u = -80; u <= 80; u++) { int y = cy + v; if (y < 0 || y >= H) continue; float d = MathF.Sqrt(u * u + v * v), k = .5f * MathF.Exp(-d / 5) + .15f * MathF.Exp(-d / 24) + (u == 0 ? .3f * MathF.Exp(-Math.Abs(v) / 26f) : 0) + (v == 0 ? .14f * MathF.Exp(-Math.Abs(u) / 13f) : 0); int i = y * W + (cx + u & W - 1); p[i] = C3.Mix(p[i], c, Math.Clamp(u == 0 && v == 0 ? 1 : k, 0, 1)); } }

    static (Color32[], Color32[]) Basalt()
    {
        var sky = Sky(new Air { seed = 2101, deep = 0x030203, thin = 0x160906, gas = 0x4e190c, heart = 0xa8532a, much = 1.05f, thread = .6f, dust = 1, stars = .7f, low = .7f }); var hill = Fbm(5, 2110, 4); const int Many = 128; float Line(int k) => (k + (Hash(Wrap(k), 3, 2111) - .5f) * .55f) * W / Many; int Of(float x) { int n = (int)MathF.Floor(x * Many / W); return x < Line(n) ? n - 1 : x >= Line(n + 1) ? n + 1 : n; } int Wrap(int k) => (k % Many + Many) % Many;
        float Step(int x, int n) { float at = (x + n * 211) % W; int k = Of(at); float mid = (Line(k) + Line(k + 1)) * .5f - n * 211, part = (at - Line(k)) / (Line(k + 1) - Line(k)); return Rolling(hill, (mid + W) % W, n, n < 3 ? 196 - n * 28 : 116, n < 3 ? 170 - n * 26 : 96) + (Hash(Wrap(k), n, 2112) - .5f) * (n < 3 ? 26 - n * 3 : 24) + (Hash(Wrap(k), n, 2113) - .5f) * 7 * (part - .5f); }
        var slope = new float[All2]; for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) { float at = x * 2 % W; int k = Of(at); float part = (at - Line(k)) / (Line(k + 1) - Line(k)); slope[y * S + x] = (part < .3f ? .72f : part < .7f ? .5f : .26f) + (Hash(Wrap(k), 5, 2114) - .5f) * .2f; }
        var rough = Shade3(Sum((Fbm(18, 2115, 5, .56f), 9), (Cracks(60, 26, .9f, 2116, .2f, .02f, 0), -2.4f))); var s = Sheet.Of(rough, 0x060505, 0x131111, 0x241f1f, 0x393232, 0x554a47, 0x776a64); var hot = Fbm(5, 2117, 4); var ember = Fbm(40, 2118, 3);
        return Land(sky, Step, 0x2c130d, 0xc06a40, slope, s, .72f, Each((x, y) => .5f), (x, y, t, c) =>
        {
            float at = (x + 633) % W; int k = Of(at); float a = Line(k), b = Line(k + 1), part = (at - a) / (b - a), e = Math.Min(at - a, b - at); c = c * ((part < .3f ? 1.3f : part < .7f ? .85f : .42f) * (.72f + .56f * Hash(Wrap(k), 6, 2119)) * (e < 1 ? .12f : 1)); float joint = (t + Hash(Wrap(k), 7, 2119) * 300) % (34 + 50 * Hash(Wrap(k), 8, 2119)); if (t > 6 && joint < 1.2f) c = c * .35f; if (t < 5 && part > .1f) c = c + (C3)0x5a4038 * (.16f * (1 - t / 5));
            float w = Smooth(.53f, .72f, Big(hot, x, y)) * Smooth(4, 46, t); if (w <= 0) return c; float n = ember[y * S + (x & M)]; return e < 1.1f ? C3.Mix(c, C3.Mix(0x4a1007, 0xb8561f, Smooth(.35f, .75f, n)), w * .9f) : c + (C3)0x9c3410 * (w * .34f * MathF.Exp(-e / 2.2f) * (.4f + n));
        });
    }
    static float[] Shade3(float[] h) { var l = Light(h, .7f); var f = Stands(h, 3); return Both(l, f, (a, b) => .06f + a * .8f + Math.Min(0, b) * .09f); }

    static (Color32[], Color32[]) Ice()
    {
        var sky = Sky(new Air { seed = 2201, deep = 0x010406, thin = 0x07161b, gas = 0x17404a, heart = 0x5c9a9c, much = .62f, thread = .75f, dust = .7f, stars = 1.35f }); var hill = Fbm(5, 2210, 4); var chip = Ridge(20, 20, 2211, 4);
        float Sheets(int x, int n) { float best = 0; for (int k = 0; k < 3; k++) { int many = (n < 3 ? 14 + n * 4 : 20) + k * 9; float cell = W / (float)many, at = (x + k * 53 + n * 97) % W; int i = (int)(at / cell); float u = at / cell - i, tall = Hash(i % many, n + k * 7, 2212), lean = .14f + .72f * Hash(i % many, n + k * 7, 2213); best = Math.Max(best, (u < lean ? u / lean : (1 - u) / (1 - lean)) * tall * tall * (n < 3 ? 96 - n * 18 : 40)); } return Rolling(hill, x, n, n < 3 ? 176 - n * 24 : 100, n < 3 ? 70 : 60) + best + At(chip, x, n * 70) * (n < 3 ? 6 : 5); }
        var c = Stones(26, 18, 2214, 1, Fbm(8, 2215), Fbm(8, 2216), 30); return Land(sky, Sheets, 0x14313a, 0xaed4d2, Light(Sum((Faces(c, 1.1f, 6), 1), (Ridge(14, 14, 2217, 4), 6)), .6f), Textures.Recipes[Core.Mat.Ice](), .44f, Light(Sum((Faces(Stones(9, 12, 2218, 1, Fbm(7, 2219), Fbm(7, 2220), 40), .5f, 10), 1), (Fbm(6, 2221, 4), 24)), .5f));
    }

    static (Color32[], Color32[]) Geode()
    {
        var sky = Sky(new Air { seed = 2301, deep = 0x030205, thin = 0x110a19, gas = 0x3a2450, heart = 0x8f78ae, much = .85f, thread = .85f, dust = .75f, stars = 1 }); var hill = Fbm(5, 2310, 4);
        (float top, float side) Point(int x, int n) { float best = 0, side = .5f; for (int k = 0; k < 4; k++) { int many = (n < 3 ? 46 + n * 8 : 70) + k * 27; float cell = W / (float)many, at = (x + k * 37 + n * 61) % W; int i = (int)(at / cell); float u = at / cell - i, id = Hash(i % many, n * 5 + k, 2311), tip = .2f + .6f * Hash(i % many, n * 5 + k, 2312), h = Math.Min(1, (u < tip ? u / tip : (1 - u) / (1 - tip)) * 1.08f) * (10 + 92 * id * id * id) * (n < 3 ? 1.05f - k * .16f - n * .1f : .42f); if (h > best) (best, side) = (h, u < tip ? 1 : 0); } return (Rolling(hill, x, n, n < 3 ? 170 - n * 25 : 96, n < 3 ? 80 : 60) + best, side); }
        var shard = Stones(70, 9, 2313, 1, Fbm(5, 2314, 3), Fbm(5, 2315, 3), 24, .16f); var slope = Each((x, y) => { int i = y * S + x; return (shard.dx[i] + (shard.id[i] - .5f) * 3 < 0 ? .7f : .3f) + (shard.id[i] * 7.3f % 1 - .5f) * .3f; }); return Land(sky, (x, n) => Point(x, n).top, 0x1e1329, 0xbba4d4, slope, Textures.Recipes[Core.Mat.Crystal](), .36f, Light(Sum((Fbm(6, 2316, 5), 46)), .5f));
    }

    static (Color32[], Color32[]) Rust()
    {
        var sky = Sky(new Air { seed = 2401, deep = 0x040303, thin = 0x170c08, gas = 0x4c2818, heart = 0x9a6a44, much = 1.1f, thread = .3f, dust = 1, stars = .9f, low = .85f }); var hill = Fbm(4, 2410, 3); var bed = Bend(FbmXY(3, 60, 2411, 3), Fbm(6, 2412), Fbm(6, 2413), 22); var gully = Ridge(16, 4, 2414, 5);
        float Dunes(int x, int n) { float r = Rolling(hill, x, n, n < 3 ? 176 - n * 28 : 104, n < 3 ? 100 - n * 12 : 66); if (n == 3) return r; float mesa = At(hill, x * .5f + 90 + n * 50, 300 + n * 40) + (At(gully, x, 200 + n * 30) - .4f) * .06f; return r + Smooth(.54f, .575f, mesa) * (46 - n * 13) + Smooth(.6f, .625f, mesa) * 20 + (At(gully, x, n * 60) - .4f) * 5; }
        // sand, combed by the wind: a steep side and a long one to every ripple
        var way = Fbm(5, 2415, 3); var ripple = Each((x, y) => { float k = (y * 82 / 512f + (way[y * S + x] - .5f) * 7); k -= MathF.Floor(k); return (k < .28f ? k / .28f : (1 - k) / .72f); }); var h = Sum((Both(ripple, Fbm(8, 2420), (r, k) => r * Smooth(.4f, .62f, k)), 1.3f), (Fbm(7, 2416, 5), 16), (Fbm(110, 2417, 2), 1.1f)); var t = Shade3(h); var sand = Sheet.Of(t, 0x0a0503, 0x1f110a, 0x3a2114, 0x5a3622, 0x7d5236, 0xa17451);
        return Land(sky, Dunes, 0x351c11, 0xd09a68, Light(Sum((bed, 9), (gully, 9), (Fbm(9, 2418, 5), 12)), .6f), sand, .52f, Light(Sum((FbmXY(3, 6, 2419, 3), 60)), .5f));
    }
}
