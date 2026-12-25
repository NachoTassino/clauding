using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Engine;
using static Brush;

// The backdrops, painted as the textures are, into two sheets of 1024 x 512: the land near by, with nothing over it, and the sky with the land far off. Both meet
// themselves at their sides. They have nothing of the textures of the terrain: each is a country of its own, heights seen in perspective under a low light, and
// drawn softer and larger than what one can touch, so that nobody takes one for the other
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

    // the land: `tops`, how high each row of it comes, the furthest first (0 to 2). Every far row is a slope with its own light, lost in the haze towards its foot
    static (Color32[] near, Color32[] far) Land(C3[] sky, Func<int, int, float> top, uint haze, uint rim, float[] slope, Color32[] near)
    {
        var tops = new float[3][]; for (int n = 0; n < 3; n++) { tops[n] = new float[W]; for (int x = 0; x < W; x++) tops[n][x] = top(x, n); } var far = new Color32[W * H]; C3 mist = haze, edge = rim, black = 0x020203;
        Parallel.For(0, H, y => { for (int x = 0; x < W; x++)
        {
            int i = y * W + x; var c = C3.Mix(sky[i], mist, .62f * Smooth(330, 130, y));
            for (int n = 0; n < 3; n++)
            {
                float d = tops[n][x] - y; if (d < 0) continue; float l = At(slope, x * (1.5f - n * .25f) % S + n * 131, y * (1.9f - n * .35f) + n * 77), body = .52f - n * .13f; c = C3.Mix(black, mist, body) * (.42f + l * 1.16f); c = C3.Mix(c, mist, (.5f - n * .1f) * Smooth(6, 90 - n * 14, d)); float left = tops[n][x - 1 & W - 1], right = tops[n][x + 1 & W - 1], faces = Math.Clamp(.5f + (right - left) * .22f, 0, 1); c = c + edge * ((d < 1.2f ? .2f : d < 2.4f ? .08f : 0) * (.35f + faces) * (1 - n * .22f));
            }
            far[i] = Put(c, x, y);
        } });
        return (near, far);
    }
    static float Rolling(float[] n, float x, int row, float high, float much) => high + ((At(n, x * .5f, row * 61 + 11) - .5f) * 1.5f + (At(n, x, row * 83 + 40) - .5f) * .3f) * much;

    // a near land that is seen from the side: its top at each column, and what colour it is so many cells under it
    static Color32[] Ground(Func<int, float> top, uint haze, uint rim, Func<int, int, float, C3> paint)
    {
        var p = new Color32[W * H]; var tops = new float[W]; for (int x = 0; x < W; x++) tops[x] = top(x); C3 mist = haze, edge = rim;
        Parallel.For(0, W, x => { for (int y = 0; y <= tops[x] && y < H; y++) { float t = tops[x] - y, faces = Math.Clamp(.5f + (tops[x + 1 & W - 1] - tops[x - 1 & W - 1]) * .2f, 0, 1); var q = C3.Mix(paint(x, y, t), mist, .3f * Smooth(46, 0, t)); p[y * W + x] = Put(q + edge * ((t < 1.2f ? .2f : t < 2.4f ? .08f : 0) * (.35f + faces)), x, y); } }); return p;
    }

    // ---- a country: heights over a plain of 1024 by 1024 that meets itself at its sides, x across and z away from who looks
    const int N = 1024;
    sealed class Country
    {
        public float[] h = new float[N * N]; public float[] lit = new float[N * N];
        // `low`: how high the light stands over the ground, as a slope; it comes from the left, a little from before
        public Country(Func<int, int, float> high, float low, float strong = 1)
        {
            Parallel.For(0, N, z => { for (int x = 0; x < N; x++) h[z * N + x] = high(x, z); });
            Parallel.For(0, N, z => { for (int x = 0; x < N; x++)
            {
                float H0 = At(x, z), dx = (At(x + 1, z) - At(x - 1, z)) * .5f * strong, dz = (At(x, z + 1) - At(x, z - 1)) * .5f * strong, l = 1 / MathF.Sqrt(dx * dx + dz * dz + 1), faces = Math.Clamp((dx * .78f + dz * .3f + low) * l / MathF.Sqrt(.7f + low * low), 0, 1), dark = 0;
                for (int k = 2; k < 130; k += k < 24 ? 2 : 5) dark = Math.Max(dark, (At(x - k, z - k / 4) - H0) / k - low * .9f); lit[z * N + x] = faces * (1 - Smooth(0, .16f, dark));
            } });
        }
        public float At(int x, int z) => h[(z & N - 1) * N + (x & N - 1)];
        public float Lit(int x, int z) => lit[(z & N - 1) * N + (x & N - 1)];
    }
    // what is seen of it from over the ground, from `from` to `to` cells away: the foot of the picture at `foot`, the horizon at `horizon`. It is gone over from near to far, and
    // each place is drawn as high as it shows over what is before it. `paint`: what colour it is there, by how lit it is and how far; `into` keeps what nothing covers
    static void See(Country c, Color32[] into, float foot, float horizon, int from, int to, float fast, float tall, Func<int, int, float, float, C3> paint)
    {
        Parallel.For(0, W, x =>
        {
            int up = 0; for (float z = from; z < to && up < H; z += .5f + (z - from) * .0022f)
            {
                float s = 1 / (1 + (z - from) * fast); int i = (int)z; float part = z - i, high = c.At(x, i) + (c.At(x, i + 1) - c.At(x, i)) * part; int y = (int)(horizon - (horizon - foot) * s + high * s * tall); if (y < up) continue; if (y >= H) y = H - 1;
                var q = Put(paint(x, i, c.Lit(x, i), (z - from) / (to - from)), x, y); for (int v = up; v <= y; v++) into[v * W + x] = v == y ? q : Put(paint(x, i, c.Lit(x, i), (z - from) / (to - from)), x, v); up = y + 1;
            }
        });
    }
    // the light on it and what comes back from the sky, and then the air between
    static C3 Under(float lit, C3 own, C3 sun, C3 shade, C3 air, float far, float thick) { var c = new C3(own.r * (sun.r * lit + shade.r), own.g * (sun.g * lit + shade.g), own.b * (sun.b * lit + shade.b)); return C3.Mix(c, air, 1 - MathF.Exp(-far * thick)); }

    // a hollow where something fell: a bowl, its lip, and what was thrown out
    static float[] Craters(int many, float least, float most, int seed)
    {
        var a = new float[N * N]; var dice = new System.Random(seed); for (int k = 0; k < many; k++) { float cx = (float)dice.NextDouble() * N, cz = (float)dice.NextDouble() * N, r = least + (most - least) * (float)Math.Pow(dice.NextDouble(), 5), old = .3f + .7f * (float)dice.NextDouble(); int R = (int)(r * 2) + 1; for (int v = -R; v <= R; v++) for (int u = -R; u <= R; u++) { float d = MathF.Sqrt(u * u + v * v) / r; if (d > 2) continue; a[((int)cz + v & N - 1) * N + ((int)cx + u & N - 1)] += r * old * (d < 1 ? .3f * d * d * d - .2f : .1f * (2 - d) * (2 - d)); } } return a;
    }

    // 1. A plain of grey dust, pitted from end to end, with boulders that nothing has moved
    static (Color32[], Color32[]) Asteroid()
    {
        var sky = Sky(new Air { seed = 2001, deep = 0x020304, thin = 0x0c0e10, gas = 0x2c2a28, heart = 0x5a5248, much = .95f, thread = .45f, dust = .75f, stars = 1.1f }); var hill = Fbm(5, 2010, 5, .5f); var crag = Ridge(9, 9, 2011, 6);
        // the belt it is part of: crumbs, half of each in the light, thick along a line that crosses the sky
        var dice = new System.Random(2012); for (int k = 0; k < 900; k++) { float x = (float)dice.NextDouble() * W, line = 372 + 30 * MathF.Sin(x / W * 6.2832f + 1), off = ((float)dice.NextDouble() + (float)dice.NextDouble() + (float)dice.NextDouble() - 1.5f) * 78, r = .5f + 3 * (float)Math.Pow(dice.NextDouble(), 9), turn = (float)dice.NextDouble() * 3, tone = .5f + .5f * (float)dice.NextDouble(); int R = (int)r + 2; for (int v = -R; v <= R; v++) for (int u = -R; u <= R; u++) { float a = MathF.Atan2(v, u) + turn, edge = r * (.86f + .16f * MathF.Sin(a * 2 + k) + .1f * MathF.Sin(a * 5 + k * 2)), d = MathF.Sqrt(u * u + v * v); int y = (int)(line + off) + v; if (d > edge || y < 0 || y >= H) continue; float l = Math.Clamp(.34f + (v - u) / (r + .6f) * .42f, .05f, 1) * tone; sky[y * W + ((int)x + u & W - 1)] = C3.Mix(0x050506, 0x8a8072, l); } }
        Signal(sky, 690, 372, 0x9fd0c4); var roll = Fbm(3, 2030, 4, .45f); var fine = Fbm(40, 2031, 3); var pits = Craters(420, 5, 80, 2033); var (rock, id) = Pebbles(170, 1.5f, 8, 2035, .9f); var dust = Fbm(6, 2036, 5);
        var plain = new Country((x, z) => (Big(roll, x, z) - .5f) * 150 + pits[z * N + x] * 1.1f + At(fine, x, z) * 1.6f + rock[(z & M) * S + (x & M)] * 1.2f, .36f, 1); C3 sun = new C3(.84f, .82f, .78f), shade = new C3(.13f, .15f, .19f), air = 0x14171b;
        var near = new Color32[W * H]; See(plain, near, -20, 134, 0, 700, .0058f, .74f, (x, z, l, d) => Under(l, (C3)0x45443f * (.6f + .8f * Big(dust, x, z)), sun, shade, air, d, 1.1f));
        return Land(sky, (x, n) => Rolling(hill, x, n, 204 - n * 24, 150 - n * 26) + At(crag, x, n * 90) * (34 - n * 7), 0x1f2327, 0xa9b4b8, Light(Sum((Ridge(6, 6, 2013, 5), 40), (Fbm(5, 2014, 5, .5f), 60)), .5f), near);
    }

    // 3. A plain of columns, each broken at its own height, with the fire still low between them
    static (Color32[], Color32[]) Basalt()
    {
        var sky = Sky(new Air { seed = 2101, deep = 0x030203, thin = 0x160906, gas = 0x4e190c, heart = 0xa8532a, much = 1.05f, thread = .6f, dust = 1, stars = .7f, low = .7f }); var hill = Fbm(5, 2110, 4); const int Many = 128; float Line(int k) => (k + (Hash(Wrap(k), 3, 2111) - .5f) * .55f) * W / Many; int Of(float x) { int n = (int)MathF.Floor(x * Many / W); return x < Line(n) ? n - 1 : x >= Line(n + 1) ? n + 1 : n; } int Wrap(int k) => (k % Many + Many) % Many;
        float Step(int x, int n) { float at = (x + n * 211) % W; int k = Of(at); float mid = (Line(k) + Line(k + 1)) * .5f - n * 211, part = (at - Line(k)) / (Line(k + 1) - Line(k)); return Rolling(hill, (mid + W) % W, n, n < 3 ? 196 - n * 28 : 110, n < 3 ? 170 - n * 26 : 96) + (Hash(Wrap(k), n, 2112) - .5f) * (n < 3 ? 26 - n * 3 : 24) + (Hash(Wrap(k), n, 2113) - .5f) * 7 * (part - .5f); }
        var slope = new float[Brush.All]; for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) { float at = x * 2 % W; int k = Of(at); float part = (at - Line(k)) / (Line(k + 1) - Line(k)); slope[y * S + x] = (part < .3f ? .72f : part < .7f ? .5f : .26f) + (Hash(Wrap(k), 5, 2114) - .5f) * .2f; }
        var rough = Shade3(Sum((Fbm(18, 2115, 5, .56f), 9), (Cracks(60, 26, .9f, 2116, .2f, .02f, 0), -2.4f))); var s = Sheet.Of(rough, 0x060505, 0x131111, 0x241f1f, 0x393232, 0x554a47, 0x776a64); var hot = Fbm(5, 2117, 4); var ember = Fbm(40, 2118, 3);
        var near = Ground(x => Step(x, 3), 0x2c130d, 0xc06a40, (x, y, t) =>
        {
            int g = y * S + (x & M); C3 c = new C3(s.r[g], s.g[g], s.b[g]) * (.62f * (1 - .5f * Smooth(20, 190, t)));
            float at = (x + 633) % W; int k = Of(at); float a = Line(k), b = Line(k + 1), part = (at - a) / (b - a), e = Math.Min(at - a, b - at); c = c * ((part < .3f ? 1.3f : part < .7f ? .85f : .42f) * (.72f + .56f * Hash(Wrap(k), 6, 2119)) * (e < 1 ? .12f : 1)); float joint = (t + Hash(Wrap(k), 7, 2119) * 300) % (34 + 50 * Hash(Wrap(k), 8, 2119)); if (t > 6 && joint < 1.2f) c = c * .35f; if (t < 5 && part > .1f) c = c + (C3)0x5a4038 * (.16f * (1 - t / 5));
            float w = Smooth(.53f, .72f, Big(hot, x, y)) * Smooth(4, 46, t); if (w <= 0) return c; float n = ember[y * S + (x & M)]; return e < 1.1f ? C3.Mix(c, C3.Mix(0x4a1007, 0xa04a1b, Smooth(.35f, .75f, n)), w * .8f) : c + (C3)0x9c3410 * (w * .34f * MathF.Exp(-e / 2.2f) * (.4f + n));
        });
        return Land(sky, Step, 0x2c130d, 0xc06a40, slope, near);
    }
    static float[] Shade3(float[] h) { var l = Light(h, .7f); var f = Stands(h, 3); return Both(l, f, (a, b) => .06f + a * .8f + Math.Min(0, b) * .09f); }

    // 4. A frozen sea: plates that broke and froze again, dusted with snow, and beyond it the ice that was pushed up on end
    static (Color32[], Color32[]) Ice()
    {
        var sky = Sky(new Air { seed = 2201, deep = 0x010406, thin = 0x07161b, gas = 0x17404a, heart = 0x5c9a9c, much = .55f, thread = .75f, dust = .7f, stars = 1.35f }); var hill = Fbm(5, 2210, 4); var chip = Ridge(20, 20, 2211, 4);
        float Sheets(int x, int n) { float best = 0; for (int k = 0; k < 3; k++) { int many = 14 + n * 4 + k * 9; float cell = W / (float)many, at = (x + k * 53 + n * 97) % W; int i = (int)(at / cell); float u = at / cell - i, tall = Hash(i % many, n + k * 7, 2212), lean = .14f + .72f * Hash(i % many, n + k * 7, 2213); best = Math.Max(best, (u < lean ? u / lean : (1 - u) / (1 - lean)) * tall * tall * (92 - n * 18)); } return Rolling(hill, x, n, 176 - n * 20, 70) + best + At(chip, x, n * 70) * 6; }
        var (bx, by) = (Fbm(6, 2230), Fbm(6, 2231)); var plates = Stones(6, 5, 2232, 1, bx, by, 46); var roll = Fbm(3, 2234, 4); var snow = Bend(Fbm(5, 2236, 5), bx, by, 60); var wind = FbmXY(5, 40, 2237, 3);
        var plain = new Country((x, z) => { int i = (z & M) * S + (x & M); float e = plates.edge[i]; return plates.id[i] * 5 - (1 - Smooth(0, 3, e)) * 5 + MathF.Exp(-e / 4) * 5 * Smooth(.4f, .7f, snow[i]) + Smooth(.46f, .6f, snow[i]) * 3 + At(wind, x, z) * 2.6f + (Big(roll, x, z) - .5f) * 90; }, .42f, .9f); C3 sun = new C3(.62f, .8f, .82f), shade = new C3(.16f, .3f, .35f), air = 0x0e242a;
        var near = new Color32[W * H]; See(plain, near, -20, 124, 0, 640, .0058f, .7f, (x, z, l, d) => { int i = (z & M) * S + (x & M); float white = Smooth(.44f, .6f, snow[i]), crack = 1 - Smooth(.6f, 2, plates.edge[i]); var q = Under(l, C3.Mix(C3.Mix(0x16343d, 0x4e6a6d, white), 0x050d10, crack * .8f), sun, shade, air, d, 1); return q + (C3)0x7fb0b0 * (.22f * MathF.Pow(l, 6) * (1 - white) * MathF.Exp(-d * 1.2f)); });
        return Land(sky, Sheets, 0x123038, 0xaed4d2, Light(Sum((Faces(Stones(18, 12, 2214, 1, Fbm(8, 2215), Fbm(8, 2216), 30), .9f, 6), 1), (Fbm(6, 2217, 4), 30)), .5f), near);
    }

    // 5. Thickets of crystal, clump behind clump to the end of what is seen. Each is painted: two faces, one in the light, and the root of it lost in the dark
    static (Color32[], Color32[]) Geode()
    {
        var sky = Sky(new Air { seed = 2301, deep = 0x030205, thin = 0x110a19, gas = 0x3a2450, heart = 0x8f78ae, much = .85f, thread = .85f, dust = .75f, stars = 1 }); var hill = Fbm(5, 2310, 4); var dice = new System.Random(2350); C3 mist = 0x1c1227; for (int i = 0; i < sky.Length; i++) sky[i] = C3.Mix(sky[i], mist, .6f * Smooth(330, 140, i / W));
        void Row(C3[] on, bool[] covers, int n, float at, float swells, int clumps, float size, C3 lit, C3 dark, float fades)
        {
            float Foot(float x) => Rolling(hill, (x + W) % W, n, at, swells); var all = new List<(float x, float foot, float tall, float wide, float lean, float own)>();
            for (int k = 0; k < clumps; k++) { float cx = (float)dice.NextDouble() * W, big = .45f + .9f * (float)Math.Pow(dice.NextDouble(), 2); int many = 5 + dice.Next(9); for (int j = 0; j < many; j++) { float off = ((float)dice.NextDouble() - .5f) * 2, heart = 1 - .62f * Math.Abs(off); all.Add((cx + off * size * .62f * big, Foot(cx + off * size * .62f * big) - 4, size * big * heart * (.45f + .75f * (float)dice.NextDouble()), size * .062f * (.7f + .9f * (float)dice.NextDouble()) * (.6f + .5f * big), off * .5f + ((float)dice.NextDouble() - .5f) * .16f, (float)dice.NextDouble())); } }
            for (int x = 0; x < W; x++) { float f = Foot(x); for (int y = 0; y < f && y < H; y++) { int i = y * W + x; on[i] = C3.Mix(dark * .55f, mist, fades * Smooth(60, 0, f - y) * .8f); covers[i] = true; } }
            all.Sort((a, b) => b.foot.CompareTo(a.foot)); foreach (var (x0, foot, tall, wide, lean, own) in all)
            {
                float tip = wide * (1.6f + own), split = -.3f + .7f * (own * 7.3f % 1); for (int y = Math.Max(0, (int)foot - 10); y < foot + tall && y < H; y++)
                {
                    float up = y - foot, mid = x0 + lean * up, half = wide * Math.Min(1, (tall - up) / tip), t = Math.Clamp(up / tall, 0, 1); if (half < .3f) half = .3f;
                    for (int x = (int)MathF.Floor(mid - half + .5f); x <= (int)MathF.Floor(mid + half - .4f); x++) { float side = (x + .5f - mid) / wide; bool left = side < split; C3 c = left ? lit : dark; c = c * ((.3f + .85f * t) * (.72f + .5f * own)); if (left && split - side < 1.1f / wide) c = c * 1.3f; if (tall - up < tip) c = c * (left ? 1.25f : .9f); c = C3.Mix(c, mist, fades * (1 - .55f * t)); int i = y * W + ((x % W + W) % W); on[i] = c; covers[i] = true; }
                }
            }
        }
        var none = new bool[W * H]; Row(sky, none, 0, 182, 90, 40, 74, 0x33264a, 0x181223, .7f); Row(sky, none, 1, 152, 80, 32, 84, 0x332549, 0x130e1e, .46f); Row(sky, none, 2, 122, 70, 24, 90, 0x32244a, 0x0e0a18, .26f);
        var ground = new C3[W * H]; var over = new bool[W * H]; Row(ground, over, 3, 66, 56, 24, 84, 0x32254b, 0x0c0815, .12f); var near = new Color32[W * H]; for (int i = 0; i < near.Length; i++) if (over[i]) near[i] = Put(ground[i], i % W, i / W); var far = new Color32[W * H]; for (int i = 0; i < far.Length; i++) far[i] = Put(sky[i], i % W, i / W); return (near, far);
    }

    // 6. Dunes one after another, sharp at the crest, and far off the tables of old stone that the sand has not covered yet
    static (Color32[], Color32[]) Rust()
    {
        var sky = Sky(new Air { seed = 2401, deep = 0x040303, thin = 0x170c08, gas = 0x4c2818, heart = 0x9a6a44, much = 1.1f, thread = .3f, dust = 1, stars = .9f, low = .85f }); var hill = Fbm(4, 2410, 3); var bed = Bend(FbmXY(3, 60, 2411, 3), Fbm(6, 2412), Fbm(6, 2413), 22); var gully = Ridge(16, 4, 2414, 5);
        float Tables(int x, int n) { float mesa = At(hill, x * .5f + 90 + n * 50, 300 + n * 40) + (At(gully, x, 200 + n * 30) - .4f) * .06f; return Rolling(hill, x, n, 176 - n * 24, 100 - n * 12) + Smooth(.54f, .575f, mesa) * (46 - n * 13) + Smooth(.6f, .625f, mesa) * 20 + (At(gully, x, n * 60) - .4f) * 5; }
        var way = Fbm(3, 2430, 3); var size = Fbm(4, 2431, 3); var grain = Fbm(60, 2433, 2); float Dune(float x, float z, int many) { float k = x / N * many + (Big(way, x, z) - .5f) * 3.4f; k -= MathF.Floor(k); return k < .72f ? MathF.Pow(k / .72f, 1.4f) : 1 - Smooth(0, 1, (k - .72f) / .28f); }
        var plain = new Country((x, z) => Dune(x, z, 4) * (20 + 62 * Big(size, x, z)) + (.5f + .5f * MathF.Sin((z * 88f / N + (At(way, x, z) - .5f) * 7) * 6.2832f)) * .7f + At(grain, x, z) * .7f, .42f, .85f); C3 sun = new C3(.86f, .7f, .56f), shade = new C3(.24f, .19f, .19f), air = 0x26130c;
        var near = new Color32[W * H]; See(plain, near, -24, 118, 0, 680, .0058f, .8f, (x, z, l, d) => Under(l, (C3)0x5c3822 * (.8f + .4f * At(grain, x, z)), sun, shade, air, d, 1.1f)); return Land(sky, Tables, 0x32190f, 0xd09a68, Light(Sum((bed, 9), (gully, 9), (Fbm(9, 2418, 5), 12)), .6f), near);
    }

    static void Signal(C3[] p, int cx, int cy, C3 c) { for (int v = -110; v <= 110; v++) for (int u = -80; u <= 80; u++) { int y = cy + v; if (y < 0 || y >= H) continue; float d = MathF.Sqrt(u * u + v * v), k = .5f * MathF.Exp(-d / 5) + .15f * MathF.Exp(-d / 24) + (u == 0 ? .3f * MathF.Exp(-Math.Abs(v) / 26f) : 0) + (v == 0 ? .14f * MathF.Exp(-Math.Abs(u) / 13f) : 0); int i = y * W + (cx + u & W - 1); p[i] = C3.Mix(p[i], c, Math.Clamp(u == 0 && v == 0 ? 1 : k, 0, 1)); } }
}
