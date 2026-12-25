using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Engine;
using static Brush;

// The backdrops, into two sheets of 1024 x 512: the country near by, with nothing over it, and the sky with the country far off. Both meet themselves at their
// sides. They have nothing of the textures of the terrain: each world is a country of its own, seen in perspective, and drawn as pixel art. See Country.cs for how
public static partial class Skies
{
    const int W = 1024, H = 512;
    public static readonly (string file, Func<(Color32[] near, Color32[] far)> of)[] All = { ("asteroid", Asteroid), ("moon", Moon), ("basalt", Basalt), ("ice", Ice), ("geode", Geode), ("rust", Rust) };

    struct C3 { public float r, g, b; public C3(float r, float g, float b) { this.r = r; this.g = g; this.b = b; } public static implicit operator C3(uint c) => new C3((c >> 16) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f); public static C3 operator *(C3 a, float k) => new C3(a.r * k, a.g * k, a.b * k); public static C3 operator +(C3 a, C3 b) => new C3(a.r + b.r, a.g + b.g, a.b + b.b); public static C3 Mix(C3 a, C3 b, float k) => new C3(a.r + (b.r - a.r) * k, a.g + (b.g - a.g) * k, a.b + (b.b - a.b) * k); }
    // (half a step of grain, so that dark skies have no bands)
    static Color32 Put(C3 c, int x, int y) { byte By(float v, int k) => (byte)Math.Clamp((int)(v * 255 + Hash(x, y, 70 + k)), 0, 255); return new Color32(By(c.r, 0), By(c.g, 0), By(c.b, 0), 255); }
    // a sheet of 512 over one of 1024: wide shapes, twice as large
    static float Big(float[] a, float x, float y) => At(a, x * .5f, y * .5f);

    // everything there is in a sky: gas that shines, in up to three colours from its edge to its heart; dust that hides it; stars of all sizes, few of them large
    sealed class Air { public uint deep, thin, gas, heart; public float much = 1, thread = .5f, dust = .8f, stars = 1, low; public int seed; }
    // `gas`, when it is wanted apart, gets the clouds and their dust, by how much they hide; what is returned has then only the stars
    static C3[] Sky(Air a, (C3 c, float much)[] gas = null)
    {
        var x1 = Fbm(4, a.seed, 6, .52f); var y1 = Fbm(4, a.seed + 50, 6, .52f); var x2 = Bend(x1, y1, x1, 60); var body = Bend(Fbm(4, a.seed + 1, 7, .54f), x2, y1, 150); var veins = Bend(Ridge(5, 5, a.seed + 2, 6), x2, y1, 130); var lanes = Bend(Fbm(5, a.seed + 3, 7, .58f), y1, x1, 120); var fine = Bend(Ridge(14, 14, a.seed + 4, 4), x1, y1, 50); var p = new C3[W * H]; var tint = new C3[] { 0xb8c4cc, 0xccc4b4, 0xa8b8d0, 0xd0b8a0 };
        var hidden = new float[W * H];
        Parallel.For(0, H, y => { for (int x = 0; x < W; x++)
        {
            float b = Big(body, x, y), v = Big(veins, x, y), d = Big(lanes, x, y), f = Big(fine, x, y), high = a.low > 0 ? Smooth(H, H - H * a.low, y) * .75f + .25f : 1; float e = Smooth(.38f, .82f, b) * (1 - a.thread) + Smooth(.3f, .74f, b) * Smooth(.2f, .75f, v) * a.thread * 1.5f; e = e * (.72f + .56f * f) * a.much * high; float dark = Smooth(.47f, .68f, d) * a.dust; hidden[y * W + x] = Math.Clamp(dark * 1.1f + e * .35f, 0, 1); e *= 1 - dark * .88f;
            C3 c = a.deep; c = C3.Mix(c, a.thin, Smooth(0, .4f, e)); c = C3.Mix(c, a.gas, Smooth(.24f, .8f, e)); c = C3.Mix(c, a.heart, Smooth(.7f, 1.25f, e)); c = c * (1 - dark * .45f); if (gas != null) { C3 none = a.deep; float r = Math.Max(0, c.r - none.r), g = Math.Max(0, c.g - none.g), b_ = Math.Max(0, c.b - none.b), k = Math.Clamp(Math.Max(Math.Max(r, Math.Max(g, b_)) * 2.2f, hidden[y * W + x] * .7f * Smooth(0, .03f, r + g + b_)), 0, 1); gas[y * W + x] = (k < .01f ? default : new C3(none.r + r / k, none.g + g / k, none.b + b_ / k), k); hidden[y * W + x] = 0; c = none; } p[y * W + x] = c;
        } });
        var dice = new System.Random(a.seed); int many = (int)(2300 * a.stars); void Lay(int x, int y, C3 c, float k) { if (y < 0 || y >= H) return; int i = y * W + (x & W - 1); p[i] = p[i] + c * k; }
        for (int n = 0; n < many; n++) { int x = dice.Next(W), y = dice.Next(H); float m = (float)Math.Pow(dice.NextDouble(), 7), seen = 1 - hidden[y * W + x] * .92f; var c = tint[dice.Next(4)]; float k = (.1f + .85f * m) * seen; Lay(x, y, c, k); if (m > .5f && seen > .5f) { float g = (m - .4f) * .5f; Lay(x + 1, y, c, g * .5f); Lay(x - 1, y, c, g * .5f); Lay(x, y + 1, c, g * .5f); Lay(x, y - 1, c, g * .5f); } }
        return p;
    }

    static (Color32[], Color32[]) Both(C3[] sky, World far, float farTall, World near, float nearTall, uint air, uint rim, int colours, Func<Spot, C3> paintFar, Func<Spot, C3> paintNear, float foot = 34, float horizon = 224)
    {
        C3 mist = air; for (int y = 0; y < H; y++) { float k = .8f * MathF.Exp(-Math.Max(0, y - horizon) / 34f); for (int x = 0; x < W; x++) sky[y * W + x] = C3.Mix(sky[y * W + x], mist, k); }
        // (a little darker than it would be, as things happen before it)
        var a = View(far, sky, foot, horizon, 1000, .0056f, farTall, rim, p => paintFar(p) * .86f); var b = View(near, null, -30, 118, 520, .0064f, nearTall, rim, p => paintNear(p) * .8f); return (Pixels(b.colour, b.there, colours, .5f, true), Pixels(a.colour, null, colours + 30, .8f, false));
    }
    static C3 Lay(C3 own, float light, C3 sun, C3 shade, float dim) => new C3(own.r * (sun.r * light + shade.r * dim), own.g * (sun.g * light + shade.g * dim), own.b * (sun.b * light + shade.b * dim));
    static float C(float k, float white) => 1 + (k - 1) * (1 - white * .55f);
    static C3 Far(C3 c, C3 air, float d, float thick) => C3.Mix(c, air, 1 - MathF.Exp(-d * thick));

    // 3. Basalt: columns of six sides, broken in terraces; rivers of lava between them, that light what they pass; and at the end cones that still burn
    static World Columns(int seed, bool far, float x0 = 0, float shear = 0)
    {
        var roll = Fbm(3, seed, 4, .5f); var river = Fbm(3, seed + 1, 3, .4f); var crest = Ridge(4, 5, seed + 2, 4); var crust = Fbm(26, seed + 3, 4); var cones = far && shear != 0 ? new[] { (190f, 800f, 150f), (640f, 900f, 260f), (1090f, 760f, 170f), (1430f, 880f, 230f) } : far ? new[] { (250f, 850f, 170f), (770f, 760f, 128f), (560f, 960f, 210f) } : new (float, float, float)[0];
        return new World((x, z) =>
        {
            float size = far ? z - shear * x < 260 ? 25 : z - shear * x < 560 ? 16 : 10 : 30, flows = 0, best = 0; var (edge, id, hx, hz) = Hex(x, z, size, seed + 9); float high = (Big(roll, hx, hz) - .5f) * (far ? 120 : 130) + (far ? Smooth(230, 262, hz - shear * hx) * 16 + Smooth(540, 562, hz - shear * hx) * 22 + Smooth(600, 980, hz - shear * hx) * MathF.Pow(Big(crest, hx, hz), 1.3f) * 150 : 0);
            foreach (var (cx, cz, top) in cones) { float dx = Math.Abs(x - cx); if (shear == 0) dx = Math.Min(dx, 1024 - dx); float zz = z - shear * x, dist = MathF.Sqrt(dx * dx + (zz - cz) * (zz - cz) * 1.4f), a = MathF.Atan2(zz - cz, x - cx), cone = top * MathF.Exp(-dist / (top * .62f)) * 1.35f; if (dist < top * .13f) { cone = top * .98f; flows = 1; } else if (Math.Abs(MathF.Sin(a * 1.5f + cx) + (Big(river, x * 2, z * 2) - .5f) * 1.6f) < .1f && dist < top * 1.7f) flows = Math.Max(flows, .8f); best = Math.Max(best, cone); }
            high += best; float bed = Math.Abs(Big(river, x, z) - .5f) / (far ? .021f : .03f); if (bed < 1 && best < 20) { flows = 1; }
            if (flows > 0 && best < 20) return ((Big(roll, x, z) - .5f) * (far ? 60 : 80) - 16 + (far ? Smooth(230, 262, z - shear * x) * 16 + Smooth(540, 562, z - shear * x) * 22 : 0) + At(crust, x, z) * 2, 0, 1);
            float banks = Math.Abs(Big(river, hx, hz) - .5f) / (far ? .021f : .03f), step = far ? 5 : 7, sinks = (1 - Smooth(1, 3.2f, banks)) * 20 * (best < 20 ? 1 : 0), y = MathF.Round((high - sinks + (id * id - .3f) * size * 2.1f) / step) * step + (id * 17 % 1 - .5f) * 1.6f; if (id < .12f) y -= size * .55f; return (edge < .5f + size * .018f ? y - 1.6f : y, .02f + id * .96f, flows * .9f);
        }, 1.15f, 12, 34, 1, x0, shear);
    }
    // the cells of a comb: how far the edge is, and which it is
    static (float edge, float id, float x, float z) Hex(float x, float z, float size, int seed) { int many = (int)(1024 / size), deep = (int)(1024 / (size * .87f)) & ~1; float w = 1024f / many, t = 1024f / deep; int j0 = (int)MathF.Floor(z / t); float best = 1e9f, next = 1e9f, hx = 0, hz = 0; int bi = 0, bj = 0; for (int j = j0 - 1; j <= j0 + 2; j++) { float shift = (j & 1) * .5f; int i0 = (int)MathF.Floor(x / w - shift); for (int i = i0 - 1; i <= i0 + 2; i++) { int a = (i % many + many) % many, b = (j % deep + deep) % deep; float px = (i + shift + (Hash(a, b, seed) - .5f) * .26f) * w, pz = (j + (Hash(a, b, seed + 1) - .5f) * .26f) * t, d = MathF.Sqrt((x - px) * (x - px) + (z - pz) * (z - pz)); if (d < best) { next = best; best = d; bi = a; bj = b; hx = px; hz = pz; } else if (d < next) next = d; } } return ((next - best) * .5f, Hash(bi, bj, seed + 2), hx, hz); }
    static readonly Air BasaltAir = new Air { seed = 2101, deep = 0x030203, thin = 0x160906, gas = 0x4e190c, heart = 0xa8532a, much = 1.05f, thread = .6f, dust = 1, stars = .7f, low = .7f };
    static Func<float, float, Func<Spot, C3>> BasaltPaint()
    {
        var crust = Fbm(34, 2140, 3); var top = new Grain(2142, 46, 44, .5f); var wall = new Grain(2144, 70, 22, .5f); C3 sun = new C3(.86f, .72f, .66f), shade = new C3(.26f, .225f, .25f), air = 0x240e09;
        return (thick, light_) => p => Painted(p, thick) * light_;
        C3 Painted(Spot p, float thick)
        {
            if (p.m > .5f && !p.side) { float c = At(crust, p.x * 2, p.z * 2.4f), hot = Smooth(.4f, .56f, c); return Far(C3.Mix(C3.Mix(0x38100a, 0xc2410f, hot), 0xffb04a, Smooth(.56f, .7f, c)) * (1 - .25f * p.d), 0x5a1c0c, p.d, thick * .8f); }
            float own = p.id * 7.3f % 1, light = p.side ? p.face * (.55f + .45f * p.lit) : p.lit; C3 stone = C3.Mix(0x3b3a3d, 0x504d4e, own); if (p.id * 31 % 1 > .9f) stone = C3.Mix(stone, 0x5e4a3e, .5f);
            if (!p.side) { stone = stone * (1.2f * top.At(p.x * 1.6f + p.id * 300, p.z * 1.2f, p.d)); if (p.lip) stone = stone * 1.35f; }
            else { float joint = (p.below + own * 40) % (9 + own * 12); stone = stone * ((.5f + .62f * p.face) * wall.At(p.x * 1.6f + p.id * 300, p.h - p.below, p.d)); if (joint < .9f) stone = stone * .6f; else if (joint < 1.9f) stone = stone * 1.14f; if (p.below < 1.1f) stone = stone * 1.7f; stone = stone * (1 - .6f * Smooth(3, 40, p.below)); }
            var q = Lay(stone, light * (p.side ? .8f : 1), sun, shade, p.side ? .7f : p.ao); q = Far(q, air, p.d, thick); return q + (C3)0xf0561a * (p.glow * (p.side ? .34f + .5f * Smooth(2, 26, p.below) : .3f) * MathF.Exp(-p.d * thick * .5f));
        }
    }
    static (Color32[], Color32[]) Basalt()
    {
        var sky = Sky(BasaltAir);
        var made = BasaltPaint(); Func<Spot, C3> Paint(float thick) => made(thick, 1);
        return Both(sky, Columns(2130, true), 1.12f, Columns(2150, false), .8f, 0x32140b, 0xe8a27a, 44, Paint(1.15f), Paint(.6f));
    }

    // 1. Asteroid: a plain that has been struck since it was made: craters inside craters, scarps where it sank, blocks thrown out of them, and mountains nothing has worn
    static World Pitted(int seed, bool far, float x0 = 0, float shear = 0)
    {
        var roll = Fbm(3, seed, 4, .45f); var crest = Ridge(4, 4, seed + 1, 5); var fine = Fbm(44, seed + 2, 3); var sink = Fbm(4, seed + 3, 4); var pits = Bowls(far ? 74 : 46, 13, far ? 74 : 96, seed + 4); var small = Bowls(far ? 1500 : 900, 2.2f, 9, seed + 8); var slab = Stones(40, 34, seed + 9, 1, Fbm(12, seed + 10), Fbm(12, seed + 11), 14); var out_ = Fbm(4, seed + 12, 5); var (rock, own) = Blocks(far ? 1500 : 900, 1.1f, far ? 9 : 13, seed + 5, pits);
        return new World((x, z) => { int i = ((int)z & 1023) * 1024 + ((int)x & 1023); float t = Big(sink, x, z), high = (Big(roll, x, z) - .5f) * 74 + (t - .5f) * 26 + Fine(pits, x, z) * 1.5f + Fine(small, x, z) * 1.2f + At(fine, x, z) * .8f + (far ? Smooth(430, 900, z - shear * x) * (MathF.Pow(Big(crest, x, z), 1.15f) * 260 + MathF.Pow(Big(crest, x * 2 + 77, z * 2), 1.4f) * 46) : 0), b = Fine(rock, x, z); int q = ((int)z & M) * S + ((int)x & M); float stands = Smooth(.545f, .575f, Big(out_, x, z) + (far ? Smooth(250, 700, z - shear * x) * .05f : 0)); if (stands > .3f && b < .4f) { float s = slab.id[q], a = s * 47; return (high + stands * (3 + 26 * s * s + (MathF.Cos(a) * slab.dx[q] + MathF.Sin(a) * slab.dy[q]) * .55f - (slab.edge[q] < .7f ? 3 : 0)), .3f + s * .69f, 0); }
            return (high + b, b > .4f ? .02f + own[i] * .25f : 0, 0); }, .46f, 9, 0, 1, x0, shear);
    }
    static void Belt(C3[] sky)
    {
        // the belt it is part of: crumbs, half of each in the light, thick along a line that crosses the sky
        var dice = new System.Random(2012); for (int k = 0; k < 900; k++) { float x = (float)dice.NextDouble() * W, line = 372 + 30 * MathF.Sin(x / W * 6.2832f + 1), off = ((float)dice.NextDouble() + (float)dice.NextDouble() + (float)dice.NextDouble() - 1.5f) * 78, r = .5f + 3 * (float)Math.Pow(dice.NextDouble(), 9), turn = (float)dice.NextDouble() * 3, tone = .5f + .5f * (float)dice.NextDouble(); int R = (int)r + 2; for (int v = -R; v <= R; v++) for (int u = -R; u <= R; u++) { float a = MathF.Atan2(v, u) + turn, edge = r * (.86f + .16f * MathF.Sin(a * 2 + k) + .1f * MathF.Sin(a * 5 + k * 2)), d = MathF.Sqrt(u * u + v * v); int y = (int)(line + off) + v; if (d > edge || y < 0 || y >= H) continue; float l = Math.Clamp(.34f + (v - u) / (r + .6f) * .42f, .05f, 1) * tone; sky[y * W + ((int)x + u & W - 1)] = C3.Mix(0x050506, 0x8a8072, l); } }
    }
    static readonly Air AsteroidAir = new Air { seed = 2001, deep = 0x020304, thin = 0x0c0e10, gas = 0x2c2a28, heart = 0x5a5248, much = .95f, thread = .45f, dust = .75f, stars = 1.1f };
    static Func<float, float, Func<Spot, C3>> AsteroidPaint()
    {
        var dust = Fbm(5, 2040, 5); var beds = FbmXY(1, 44, 2041, 3); var soil = new Grain(2042, 44, 40, .3f); var wall = new Grain(2044, 60, 30, .5f); C3 sun = new C3(1.02f, .95f, .84f), shade = new C3(.2f, .23f, .29f), air = 0x15191e;
        return (thick, light_) => p => Painted(p, thick) * light_;
        C3 Painted(Spot p, float thick)
        {
            C3 stone = C3.Mix(0x3a3a3b, 0x555149, Smooth(.3f, .7f, Big(dust, p.x, p.z))); if (p.id > 0) stone = C3.Mix(0x45454a, 0x757068, p.id * 5.1f % 1); if (!p.side) stone = stone * (p.id > 0 ? wall.At(p.x * 1.5f, p.z * 1.4f, p.d) * 1.12f : soil.At(p.x * 1.2f, p.z, p.d)); if (p.lip) stone = stone * 1.2f; float light = p.side ? p.face * (.5f + .5f * p.lit) : p.lit;
            if (p.side) { float bed = At(beds, 3, p.h * 2.6f + (Big(dust, p.x, p.z) - .5f) * 30); stone = stone * ((.62f + .8f * bed) * wall.At(p.x * 1.5f, p.h - p.below, p.d)); if (p.side && p.below < 1) stone = stone * 1.35f; }
            return Far(Lay(stone, light, sun, shade, p.side ? .8f : p.ao), air, p.d, thick);
        }
    }
    static (Color32[], Color32[]) Asteroid()
    {
        var sky = Sky(AsteroidAir); Belt(sky);
        var made = AsteroidPaint(); Func<Spot, C3> Paint(float thick) => made(thick, 1);
        var (front, back) = Both(sky, Pitted(2050, true), 1.1f, Pitted(2070, false), .78f, 0x1b2026, 0xdfe2dc, 40, Paint(1.05f), Paint(.6f));
        // (the signal over all, with a colour nothing else has)
        var told = Array.ConvertAll(back, q => new C3(q.r / 255f, q.g / 255f, q.b / 255f)); Signal(told, 690, 380, 0x9fd0c4); for (int i = 270 * W; i < back.Length; i++) back[i] = new Color32((byte)(told[i].r * 255 + .5f), (byte)(told[i].g * 255 + .5f), (byte)(told[i].b * 255 + .5f), 255); return (front, back);
    }

    // 2. The grey moon: old seas of dust with craters grown one over another, their walls sunk in steps, deep furrows that wind for ever, and round highlands under what hides the sun
    static World Lunar(int seed, bool far)
    {
        var roll = Fbm(3, seed, 4, .45f); var round = Fbm(5, seed + 1, 5, .46f); var fold = Ridge(5, 5, seed + 2, 4); var fine = Fbm(50, seed + 3, 2); var furrow = Fbm(3, seed + 4, 4, .42f); var pits = Bowls(far ? 170 : 96, 12, far ? 88 : 112, seed + 5); var small = Bowls(far ? 1700 : 1000, 2.2f, 10, seed + 6); var (rock, own) = Blocks(far ? 1100 : 760, 1.1f, far ? 7 : 11, seed + 7, pits);
        return new World((x, z) =>
        {
            int i = ((int)z & 1023) * 1024 + ((int)x & 1023); float hollow = Fine(pits, x, z) * 1.9f; if (hollow < -2) { float step = 4.2f, k = hollow / step, n = MathF.Floor(k); hollow = (n + Smooth(.55f, .98f, k - n)) * step; }      // (their walls went down in steps)
            float high = (Big(roll, x, z) - .5f) * 84 + hollow + Fine(small, x, z) * 1.5f + At(fine, x, z) * .8f + (far ? Smooth(470, 960, z) * (MathF.Pow(Big(round, x, z), 1.5f) * 250 + Big(fold, x, z) * 46) : 0), cleft = Math.Abs(Big(furrow, x, z) - .5f) / (far ? .0125f : .017f); if (cleft < 1 && z < 700) return (high - 24 * (1 - cleft * cleft * .3f), .01f, 1);
            float b = Fine(rock, x, z); return (high + b, b > .4f ? .02f + own[i] * .96f : 0, 0);
        }, .38f, 10, 0, 1);
    }
    static (Color32[], Color32[]) Moon()
    {
        var sky = Array.ConvertAll(Moonlight.Sky(), q => new C3(q.r, q.g, q.b)); var sea = Fbm(4, 2540, 5); var beds = FbmXY(1, 56, 2541, 3); var soil = new Grain(2542, 46, 42, .3f); var wall = new Grain(2544, 62, 30, .5f); C3 sun = new C3(1.32f, 1.2f, 1.02f), shade = new C3(.17f, .18f, .215f), air = 0x151517;
        Func<Spot, C3> Paint(float thick) => p =>
        {
            C3 stone = C3.Mix(0x353639, 0x5b5b5a, Smooth(.36f, .62f, Big(sea, p.x, p.z))); if (p.id > .015f) stone = C3.Mix(0x464749, 0x74726d, p.id * 5.1f % 1); if (p.m > .5f && !p.side) stone = stone * .5f; float light = p.side ? p.face * (.5f + .5f * p.lit) : p.lit;
            if (p.side) { float bed = At(beds, 3, (p.h - p.below) * 2.4f + (Big(sea, p.x, p.z) - .5f) * 24); stone = stone * ((.64f + .74f * bed) * wall.At(p.x * 1.5f, p.h - p.below, p.d)); if (p.below < 1) stone = stone * 1.4f; } else { stone = stone * (p.id > .015f ? wall.At(p.x * 1.5f, p.z * 1.4f, p.d) * 1.1f : soil.At(p.x * 1.2f, p.z, p.d)); if (p.lip) stone = stone * 1.22f; }
            return Far(Lay(stone, light, sun, shade, p.side ? .8f : p.ao), air, p.d, thick);
        };
        return Both(sky, Lunar(2550, true), 1.1f, Lunar(2570, false), .78f, 0x100f0e, 0xe6d0a4, 42, Paint(1), Paint(.6f), 34, 218);
    }

    // 4. Ice: a sea that broke and froze again; crevasses with the last of the light in them, towers where it was pushed up, and snow on all that lies flat
    static World Broken(int seed, bool far, float x0 = 0, float shear = 0)
    {
        var (bx, by) = (Fbm(7, seed), Fbm(7, seed + 1)); var floe = Stones(far ? 13 : 9, far ? 11 : 7, seed + 2, 1, bx, by, 30); var bit = Stones(46, 40, seed + 3, 1, by, bx, 10); var roll = Fbm(3, seed + 4, 3); var press = Fbm(4, seed + 5, 4); var wind = FbmXY(7, 50, seed + 6, 3); var crest = Ridge(4, 4, seed + 7, 5);
        return new World((x, z) =>
        {
            int i = ((int)z & M) * S + ((int)x & M); float e = floe.edge[i], id = floe.id[i], p = Big(press, x, z) + (far ? Smooth(300, 800, z - shear * x) * .16f : 0), tilt = (MathF.Cos(id * 39) * floe.dx[i] + MathF.Sin(id * 39) * floe.dy[i]) * .16f, high = (Big(roll, x, z) - .5f) * 80 + id * 11 + tilt, tower = Smooth(.52f, .62f, p) * (1 - Smooth(0, 26, e) * .55f), b = bit.id[i];
            if (e < 1.5f && p < .56f) return (high - 13, .01f, 1); if (tower > .04f) { float up = tower * (8 + (far ? 62 : 46) * b * b * b + 14 * b); return (high + MathF.Round(up / 3) * 3 + (bit.dx[i] * MathF.Cos(b * 50) + bit.dy[i] * MathF.Sin(b * 50)) * .3f - (bit.edge[i] < .7f ? 2 : 0) + (far ? Smooth(620, 960, z - shear * x) * MathF.Pow(Big(crest, x, z), 1.2f) * 170 : 0), .5f + b * .49f, 0); }
            return (high + At(wind, x, z) * 2.4f + (far ? Smooth(620, 960, z - shear * x) * MathF.Pow(Big(crest, x, z), 1.2f) * 170 : 0), .02f + id * .4f, 0);
        }, .42f, 9, 16, 1, x0, shear);
    }
    static readonly Air IceAir = new Air { seed = 2201, deep = 0x010406, thin = 0x07161b, gas = 0x17404a, heart = 0x5c9a9c, much = .55f, thread = .75f, dust = .7f, stars = 1.35f };
    static Func<float, float, Func<Spot, C3>> IcePaint()
    {
        var snow = Fbm(6, 2240, 5); var beds = FbmXY(1, 60, 2241, 3); var wind = FbmXY(9, 70, 2242, 3); var flake = new Grain(2243, 40, 34, .34f); var wall = new Grain(2245, 64, 26, .42f); C3 sun = new C3(.6f, .74f, .75f), shade = new C3(.17f, .31f, .37f), air = 0x0d262d;
        return (thick, light_) => p => Painted(p, thick) * light_;
        C3 Painted(Spot p, float thick)
        {
            if (p.m > .5f) return Far(C3.Mix(0x0c3a48, 0x49b8c0, .4f + .5f * At(snow, p.x * 2, p.z)), air, p.d, thick); float white = p.side ? 0 : Smooth(.38f, .54f, Big(snow, p.x, p.z) + (p.id > .5f ? .06f : 0)), light = p.side ? p.face * (.55f + .45f * p.lit) : p.lit; C3 own = C3.Mix(C3.Mix(0x21505c, 0x3d7681, p.id * 9.1f % 1), C3.Mix(0x7a9698, 0x93acab, At(wind, p.x, p.z)), white);
            if (p.side) { float bed = At(beds, 3, (p.h - p.below) * 1.7f + p.id * 90); own = own * ((.74f + .55f * bed) * wall.At(p.x * 1.5f + p.id * 200, p.h - p.below, p.d)); if (p.below < 1.2f) own = C3.Mix(own, 0xa9c6c4, .75f); own = own * (1 - .4f * Smooth(4, 40, p.below)); } else { own = own * C(flake.At(p.x * 1.3f, p.z * 1.1f, p.d), white); if (p.lip) own = own * 1.25f; }
            var q = Far(Lay(own, light, sun, shade, p.side ? .8f : p.ao), air, p.d, thick); return q + (C3)0x3fc4cc * (p.glow * .3f * MathF.Exp(-p.d * thick * .6f));
        }
    }
    static (Color32[], Color32[]) Ice()
    {
        var sky = Sky(IceAir);
        var made = IcePaint(); Func<Spot, C3> Paint(float thick) => made(thick, 1);
        return Both(sky, Broken(2250, true), 1.1f, Broken(2270, false), .78f, 0x12323a, 0xd4f0ec, 42, Paint(1.05f), Paint(.6f));
    }

    // 5. Geode: a country of crystals, from needles to towers, each a prism with its point; those that are full give light to the rest
    static World Prisms(int seed, bool far, float x0 = 0, float shear = 0)
    {
        var roll = Fbm(3, seed, 4, .5f); var thick = Fbm(4, seed + 1, 4); var bands = Bend(Fbm(3, seed + 2, 4), Fbm(5, seed + 3), Fbm(5, seed + 4), 60); const int G = World.G, K = World.K; var top = new float[G * G]; var own = new float[G * G]; var full = new float[G * G]; var dice = new System.Random(seed);
        int many = far ? 5200 : 2400; for (int n = 0; n < many; n++)
        {
            float cx = (float)dice.NextDouble() * 1024, cz = (float)dice.NextDouble() * 1024, grows = Smooth(.42f, .62f, Big(thick, cx, cz)); if (dice.NextDouble() > .07 + grows) continue; float g = (float)Math.Pow(dice.NextDouble(), 3.2), scale = far ? cz < 300 ? 1.15f : cz < 640 ? .85f : .62f : 1.5f, r = (1.8f + g * 9) * scale, tall = r * (3.4f + 5 * (float)dice.NextDouble()) * (.45f + .7f * grows) + 3, turn = (float)dice.NextDouble() * 6.28f, id = .02f + .96f * (float)dice.NextDouble(), slope = 1.5f + (float)dice.NextDouble() * 1.6f, ox = ((float)dice.NextDouble() - .5f) * r * .9f, oz = -(float)dice.NextDouble() * r * .5f, lights = dice.NextDouble() > .97 ? 1 : 0; int R = (int)(r * K) + 2, X = (int)(cx * K), Z = (int)(cz * K);
            for (int v = -R; v <= R; v++) for (int u = -R; u <= R; u++) { float du = u / (float)K, dv = v / (float)K, d = 0, tip = 0; for (int f = 0; f < 6; f++) { float c = MathF.Cos(turn + f * 1.0472f), s = MathF.Sin(turn + f * 1.0472f); d = Math.Max(d, du * c + dv * s); tip = Math.Max(tip, (du - ox) * c + (dv - oz) * s); } if (d > r) continue; float y = tall - tip * slope; int i = ((Z + v) % G + G) % G * G + ((X + u) % G + G) % G; if (y > top[i]) { top[i] = y; own[i] = id; full[i] = lights; } }
        }
        return new World((x, z) => { int i = ((int)MathF.Floor(z * K + .01f) % G + G) % G * G + ((int)MathF.Floor(x * K + .01f) % G + G) % G; float b = Big(bands, x, z) * 13 % 1, y = (Big(roll, x, z) - .5f) * 110 + (b < .2f ? 1.6f : 0) + (far ? Smooth(420, 960, z - shear * x) * 70 * Big(thick, x + 200, z) : 0); return (y + top[i], top[i] > .3f ? own[i] : 0, full[i]); }, .55f, 10, 30, 1, x0, shear);
    }
    static readonly Air GeodeAir = new Air { seed = 2301, deep = 0x030205, thin = 0x110a19, gas = 0x3a2450, heart = 0x8f78ae, much = .85f, thread = .85f, dust = .75f, stars = 1 };
    static Func<float, float, Func<Spot, C3>> GeodePaint()
    {
        var bands = Fbm(4, 2340, 4); var soil = new Grain(2341, 52, 48, .5f); var vein = new Grain(2343, 90, 16, .3f); C3 sun = new C3(.82f, .72f, .95f), shade = new C3(.27f, .22f, .37f), air = 0x1a1026;
        return (thick, light_) => p => Painted(p, thick) * light_;
        C3 Painted(Spot p, float thick)
        {
            float light = p.side ? p.face * (.5f + .5f * p.lit) : p.lit; if (p.id == 0) { float b = Big(bands, p.x, p.z) * 21 % 1; return Far(Lay(C3.Mix(0x2a2230, 0x40334a, b < .5f ? b * 2 : 2 - b * 2) * soil.At(p.x * 1.4f, p.z * 1.1f, p.d), light, sun, shade, p.ao), air, p.d, thick) + (C3)0x9a62dc * (p.glow * .4f); }
            float t = p.id * 13.7f % 1; C3 own = t < .72f ? C3.Mix(0x3c2a5c, 0x6a5096, t / .72f) : t < .9f ? C3.Mix(0x4a3560, 0x80608e, (t - .72f) * 5) : C3.Mix(0x33406e, 0x5a74a4, (t - .9f) * 10); if (p.m > .5f) return Far(C3.Mix(0x6a40a4, 0xc4a6e6, p.side ? .3f + .5f * p.face : .5f + .5f * p.lit) * (p.side ? 1 - .45f * Smooth(6, 50, p.below) : 1), air, p.d, thick * .7f);
            if (p.side) { own = own * ((1.1f - .72f * Smooth(2, 44, p.below)) * vein.At(p.x * 1.7f + p.id * 200, (p.h - p.below) * .8f, p.d)); if (p.below < 1) own = own * 1.5f; } else own = own * 1.3f; return Far(Lay(own, light, sun, shade, p.side ? .8f : 1), air, p.d, thick) + (C3)0x8a56d0 * (p.glow * .3f * MathF.Exp(-p.d));
        }
    }
    static (Color32[], Color32[]) Geode()
    {
        var sky = Sky(GeodeAir);
        var made = GeodePaint(); Func<Spot, C3> Paint(float thick) => made(thick, 1);
        return Both(sky, Prisms(2350, true), 1.05f, Prisms(2370, false), .8f, 0x23152f, 0xe2ccff, 44, Paint(1.05f), Paint(.6f));
    }

    // 6. Rust: dunes with their ripples, tables of stone laid down bed over bed and cut by the wind into towers, and the blocks that fall from them
    static World Tables(int seed, bool far, float x0 = 0, float shear = 0)
    {
        var way = Fbm(3, seed, 3); var size = Fbm(4, seed + 1, 3); var mesa = Fbm(4, seed + 2, 5, .52f); var gully = Ridge(11, 11, seed + 3, 4); var grain = Fbm(70, seed + 4, 2); var (rock, own) = Blocks(far ? 700 : 420, 1.2f, far ? 7 : 11, seed + 5, null);
        float Dune(float x, float z, int many) { float k = x / 1024 * many + (Big(way, x, z) - .5f) * 3.6f; k -= MathF.Floor(k); return k < .72f ? MathF.Pow(k / .72f, 1.4f) : 1 - Smooth(0, 1, (k - .72f) / .28f); }
        return new World((x, z) =>
        {
            int i = ((int)z & 1023) * 1024 + ((int)x & 1023); float sand = Dune(x, z, far ? 7 : 4) * (12 + (far ? 34 : 50) * Big(size, x, z)) + MathF.Abs(MathF.Sin((z * 74f / 512 + (At(way, x, z) - .5f) * 6) * 3.1416f)) * 1.3f + At(grain, x, z) * .7f + (Big(way, x + 300, z) - .5f) * 50, m = Big(mesa, x, z) - (Big(gully, x, z) - .3f) * .035f + (far ? Smooth(200, 700, z - shear * x) * .06f : -.03f), stand = Smooth(.545f, .553f, m) * 26 + Smooth(.572f, .58f, m) * 24 + Smooth(.6f, .607f, m) * 34 + Smooth(.65f, .656f, m) * (far ? 40 : 26); if (stand > 3) return (Math.Max(sand, stand + (Big(way, x + 300, z) - .5f) * 50 + At(grain, x, z) * 1.6f), .5f + .49f * Math.Clamp(stand / 130, 0, 1), 0);
            float b = Smooth(.5f, .54f, m) * Fine(rock, x, z) * 1.3f; return (sand + b, b > .5f ? .02f + own[i] * .4f : 0, 0);
        }, .36f, 9, 0, 1, x0, shear);
    }
    static readonly Air RustAir = new Air { seed = 2401, deep = 0x040303, thin = 0x170c08, gas = 0x4c2818, heart = 0x9a6a44, much = 1.1f, thread = .3f, dust = 1, stars = .9f, low = .85f };
    static Func<float, float, Func<Spot, C3>> RustPaint()
    {
        var beds = FbmXY(1, 70, 2440, 3); var tone = Fbm(5, 2441, 4); var grit = Fbm(100, 2442, 2); var runs = FbmXY(60, 3, 2443, 3); var scree = new Grain(2444, 50, 46, .5f); var wall = new Grain(2446, 56, 34, .5f); C3 sun = new C3(1.08f, .84f, .64f), shade = new C3(.25f, .195f, .21f), air = 0x2a150d;
        return (thick, light_) => p => Painted(p, thick) * light_;
        C3 Painted(Spot p, float thick)
        {
            float light = p.side ? p.face * (.5f + .5f * p.lit) : p.lit; C3 own = C3.Mix(0x6a3f28, 0x8a5838, Smooth(.35f, .65f, Big(tone, p.x, p.z))) * (.92f + .16f * At(grit, p.x, p.z)); if (p.id > 0) own = C3.Mix(0x573324, 0x784a33, p.id * 7.7f % 1) * scree.At(p.x * 1.5f, p.z * 1.2f, p.d);
            if (p.side) { float at = p.h - p.below, bed = At(beds, 3, at * 3.2f + (Big(tone, p.x, p.z) - .5f) * 26); own = C3.Mix(0x3c2019, 0x9a6240, Smooth(.28f, .72f, bed)) * ((.78f + .44f * At(runs, p.x, at)) * wall.At(p.x * 1.4f, at * 1.2f, p.d)); if (p.below < 1.1f) own = own * 1.4f; own = own * (1 - .3f * Smooth(6, 60, p.below)); } else if (p.lip) own = own * 1.2f;
            return Far(Lay(own, light, sun, shade, p.side ? .85f : p.ao), air, p.d, thick);
        }
    }
    static (Color32[], Color32[]) Rust()
    {
        var sky = Sky(RustAir);
        var made = RustPaint(); Func<Spot, C3> Paint(float thick) => made(thick, 1);
        return Both(sky, Tables(2450, true), 1.1f, Tables(2470, false), .78f, 0x38190f, 0xffcf96, 42, Paint(1.05f), Paint(.6f));
    }

    static void Signal(C3[] p, int cx, int cy, C3 c) { for (int v = -110; v <= 110; v++) for (int u = -80; u <= 80; u++) { int y = cy + v; if (y < 0 || y >= H) continue; float d = MathF.Sqrt(u * u + v * v), k = .5f * MathF.Exp(-d / 5) + .15f * MathF.Exp(-d / 24) + (u == 0 ? .3f * MathF.Exp(-Math.Abs(v) / 26f) : 0) + (v == 0 ? .14f * MathF.Exp(-Math.Abs(u) / 13f) : 0); int i = y * W + (cx + u & W - 1); p[i] = C3.Mix(p[i], c, Math.Clamp(u == 0 && v == 0 ? 1 : k, 0, 1)); } }
}
