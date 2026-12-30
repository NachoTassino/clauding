using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Engine;
using static Brush;

// The backdrops in layers, each a picture of its own that goes at its own pace (see Backdrop.cs), and as wide and as tall as the whole room asks of it, so that nothing of
// it is seen twice: the stars; what is in the sky; the land in three, from the mountains to what is near; and the walls of the caves, in three as well
public static partial class Skies
{
    public static readonly (string file, Func<List<(string name, int wide, Color32[] p)>> of)[] Layered = { ("moon", MoonLayers), ("asteroid", AsteroidLayers), ("basalt", BasaltLayers), ("ice", IceLayers), ("geode", GeodeLayers), ("rust", RustLayers) };
    static Color32 Own(Color c) => new Color32((byte)(c.r * 255 + .5f), (byte)(c.g * 255 + .5f), (byte)(c.b * 255 + .5f), (byte)(c.a * 255 + .5f));

    // a country as wide as wanted, a stretch at a time: each is made with some more at its sides, for the shadows that come from there
    static (C3[] c, bool[] there) Broad(int wide, Func<float, World> world, float foot, float horizon, int to, float fast, float tall, uint rim, Func<Spot, C3> paint)
    {
        const int Before = 150, Use = 840; var c = new C3[wide * H]; var there = new bool[wide * H];
        for (int x0 = 0; x0 < wide; x0 += Use) { var (part, some) = View(world(x0 - Before), null, foot, horizon, to, fast, tall, rim, paint); for (int y = 0; y < H; y++) for (int x = 0; x < Use && x0 + x < wide; x++) { c[y * wide + x0 + x] = part[y * W + Before + x]; there[y * wide + x0 + x] = some[y * W + Before + x]; } }
        // (from its skyline down there is no hole)
        for (int x = 0; x < wide; x++) { int top = H - 1; while (top > 0 && !there[top * wide + x]) top--; for (int y = top - 1; y >= 0; y--) if (!there[y * wide + x]) { there[y * wide + x] = true; c[y * wide + x] = c[(y + 1) * wide + x]; } } return (c, there);
    }

    // ---- numbers by chance that never come round again
    static float Free(float x, float y, int seed) { int a = (int)MathF.Floor(x), b = (int)MathF.Floor(y); float u = x - a, v = y - b; u = u * u * u * (u * (u * 6 - 15) + 10); v = v * v * v * (v * (v * 6 - 15) + 10); float p = Hash(a, b, seed) + (Hash(a + 1, b, seed) - Hash(a, b, seed)) * u, q = Hash(a, b + 1, seed) + (Hash(a + 1, b + 1, seed) - Hash(a, b + 1, seed)) * u; return p + (q - p) * v; }
    static float Folds(float x, float y, int seed, int sizes, float gain = .5f) { float s = 0, k = 1, all = 0; for (int n = 0; n < sizes; n++) { s += Free(x, y, seed + n) * k; all += k; k *= gain; (x, y) = (x * 1.62f + y * 1.18f + 17, y * 1.62f - x * 1.18f + 5); } return s / all; }
    static (float edge, float id, float dx, float dy) Shards(float x, float y, int seed) { int a = (int)MathF.Floor(x), b = (int)MathF.Floor(y); float near = 9, next = 9, id = 0, ox = 0, oy = 0; for (int v = -1; v <= 1; v++) for (int u = -1; u <= 1; u++) { int i = a + u, j = b + v; float dx = x - i - Hash(i, j, seed), dy = y - j - Hash(i, j, seed + 1), d = dx * dx + dy * dy; if (d < near) { next = near; near = d; id = Hash(i, j, seed + 2); ox = dx; oy = dy; } else if (d < next) next = d; } return (MathF.Sqrt(next) - MathF.Sqrt(near), id, ox, oy); }

    // The back wall of a cave: rock in slabs, lit from above and from the left. `open`: how much of it is not there, and lets what is further be seen; `size`: of its shapes, in cells; `light`: how bright it is
    static (string, int, Color32[]) Wall(string name, int wide, int high, int seed, float open, float size, float light, uint dark, uint pale, int colours, uint vein = 0, float beds = 0)
    {
        float Gap(float x, float y) { float bx = (Folds(x / 170, y / 170, seed + 10, 3) - .5f) * size * .9f, by = (Folds(x / 170, y / 170, seed + 14, 3) - .5f) * size * .7f; return Folds((x + bx) / (size * 1.7f), (y + by) / size, seed, 3, .42f) - (1 - open); }      // over 0: open
        float High(float x, float y)
        {
            float gap = open <= 0 ? -1 : Gap(x, y), k = size / 100, sx = x + (Folds(x / 70, y / 70, seed + 31, 3) - .5f) * 60 * k, sy = y + (Folds(x / 70, y / 70, seed + 35, 3) - .5f) * 46 * k; var (edge, id, dx, dy) = Shards(sx / (88 * k), sy / (44 * k), seed + 40); var (e2, i2, d2, f2) = Shards(sx / (27 * k), sy / (16 * k), seed + 50);
            return Folds(x / (150 * k), y / (100 * k), seed + 60, 6, .56f) * 62 * k + (id - .5f) * 10 * k + (dx * (id - .5f) * 1.6f + dy * .8f) * 14 * k - Smooth(.05f, 0, edge) * 2.2f * k + ((i2 - .5f) * 2.2f + d2 * (i2 - .4f) * 5 + f2 * 2.2f) * k - Smooth(-.09f, 0, gap) * Smooth(-.09f, 0, gap) * 30 * k;
        }
        var c = new C3[wide * high]; var there = new bool[wide * high]; C3 low = dark, top = pale;
        Parallel.For(0, high, y => { for (int x = 0; x < wide; x++)
        {
            int i = y * wide + x; there[i] = open <= 0 || Gap(x, y) <= 0; float dx = (High(x + 1.5f, y) - High(x - 1.5f, y)) / 3, dy = (High(x, y + 1.5f) - High(x, y - 1.5f)) / 3, n = 1 / MathF.Sqrt(dx * dx + dy * dy + 1), lit = Math.Clamp((dx * .42f - dy * .74f + .46f) * n, 0, 1.2f);
            float stain = Folds(x / 190f, y / 130f, seed + 80, 4), grain = Hash(x, y, seed + 90); float v = lit * light * (.45f + 1.05f * stain) * (grain > .985f ? 1.35f : grain < .02f ? .65f : 1); if (beds > 0) { float bed = Folds(x / 340f, (y + (Folds(x / 220f, y / 160f, seed + 97, 2) - .5f) * 40) / 7f, seed + 95, 2); v *= 1 - beds * .7f + beds * 1.4f * bed; }
            c[i] = C3.Mix(low, top, Math.Clamp(v, 0, 1)); if (vein == 0) continue;
            // (what runs through it and shines: thin, broken, and here and there)
            float run = MathF.Abs(Folds((x + Folds(x / 60f, y / 60f, seed + 101, 2) * 50) / 130f, (y + Folds(x / 60f, y / 60f, seed + 103, 2) * 50) / 130f, seed + 100, 3) - .5f), some = Smooth(.52f, .68f, Folds(x / 210f, y / 170f, seed + 106, 3)), near = some * (Smooth(.0055f, .0015f, run) * .42f + Smooth(.03f, 0, run) * .1f); if (near > .01f) c[i] = C3.Mix(c[i], vein, near * (.55f + .45f * light));
        } });
        // no crumb of it hangs in the air, and no small hole goes through
        var seen = new bool[c.Length]; var part = new List<int>(); for (int s = 0; s < c.Length && open > 0; s++)
        {
            if (seen[s]) continue; bool of = there[s]; part.Clear(); part.Add(s); seen[s] = true; void To(int i) { if (!seen[i] && there[i] == of) { seen[i] = true; part.Add(i); } }
            for (int n = 0; n < part.Count; n++) { int i = part[n], x = i % wide; if (x > 0) To(i - 1); if (x < wide - 1) To(i + 1); if (i >= wide) To(i - wide); if (i < c.Length - wide) To(i + wide); } if (part.Count < (of ? 60000 : 2500)) foreach (int i in part) there[i] = !of;
        }
        return (name, wide, Pixels(c, there, colours, .45f, true, wide, high));
    }

    // 2. The grey moon, as in Moon, and its sky as it was approved: see Moonlight
    static World Seas(int seed, float x0, bool hills, float rise)
    {
        var roll = Fbm(3, seed, 4, .45f); var round = Fbm(5, seed + 1, 5, .46f); var fold = Ridge(5, 5, seed + 2, 4); var fine = Fbm(50, seed + 3, 2); var furrow = Fbm(3, seed + 4, 4, .42f); var pits = Bowls(hills ? 170 : 104, 12, hills ? 88 : 112, seed + 5); var small = Bowls(1500, 2.2f, 10, seed + 6); var (rock, own) = Blocks(1000, 1.1f, hills ? 7 : 10, seed + 7, pits);
        // (its sheets come round every 1024: further on they are taken from further back, and so it is another place)
        return new World((x, far) =>
        {
            float z = far + x * .371f; int i = ((int)MathF.Floor(z) & 1023) * 1024 + ((int)MathF.Floor(x) & 1023); float hollow = Fine(pits, x, z) * 1.9f; if (hollow < -2) { float step = 4.2f, k = hollow / step, n = MathF.Floor(k); hollow = (n + Smooth(.55f, .98f, k - n)) * step; }
            float high = (Big(roll, x, z) - .5f) * 84 + hollow + Fine(small, x, z) * 1.5f + At(fine, x, z) * .8f + (hills ? Smooth(300, 760, far) * (MathF.Pow(Big(round, x, z), 1.9f) * 760 + MathF.Pow(Big(fold, x, z), 1.5f) * 150) : Smooth(120, 380, far) * (MathF.Pow(Big(round, x, z), 1.7f) * 420 + MathF.Pow(Big(fold, x, z), 1.5f) * 70) * rise), cleft = Math.Abs(Big(furrow, x, z) - .5f) / (hills ? .0125f : .017f); if (cleft < 1 && far < 700) return (high - 24 * (1 - cleft * cleft * .3f), .01f, 1);
            float b = Fine(rock, x, z); return (high + b, b > .4f ? .02f + own[i] * .96f : 0, 0);
        }, .38f, 10, 0, 1, x0);
    }
    static List<(string, int, Color32[])> MoonLayers()
    {
        var all = new List<(string, int, Color32[])>(); var stars = Array.ConvertAll(Array.ConvertAll(Moonlight.StarsAlone(1150, 640), q => new C3(q.r, q.g, q.b)), q => q); all.Add(("stars", 1150, Pixels(stars, null, 60, .8f, false, 1150, 640)));
        // (its light about it has to be fine: its alpha says how much of it there is)
        const int Side = 640; all.Add(("moon", Side, Array.ConvertAll(Moonlight.Alone(Side), Own)));
        var sea = Fbm(4, 2540, 5); var beds = FbmXY(1, 56, 2541, 3); var soil = new Grain(2542, 46, 42, .3f); var wall = new Grain(2544, 62, 30, .5f); C3 sun = new C3(1.32f, 1.2f, 1.02f), shade = new C3(.17f, .18f, .215f);
        Func<Spot, C3> Paint(float thick, float light_, C3 air) => p =>
        {
            float z = p.z + p.x * .371f; C3 stone = C3.Mix(0x353639, 0x5b5b5a, Smooth(.36f, .62f, Big(sea, p.x, z))); if (p.id > .015f) stone = C3.Mix(0x464749, 0x74726d, p.id * 5.1f % 1); if (p.m > .5f && !p.side) stone = stone * .5f; float light = p.side ? p.face * (.5f + .5f * p.lit) : p.lit;
            if (p.side) { float bed = At(beds, 3, (p.h - p.below) * 2.4f + (Big(sea, p.x, z) - .5f) * 24); stone = stone * ((.64f + .74f * bed) * wall.At(p.x * 1.5f, p.h - p.below, p.d)); if (p.below < 1) stone = stone * 1.4f; } else { stone = stone * (p.id > .015f ? wall.At(p.x * 1.5f, z * 1.4f, p.d) * 1.1f : soil.At(p.x * 1.2f, z, p.d)); if (p.lip) stone = stone * 1.22f; }
            return Far(Lay(stone, light, sun, shade, p.side ? .8f : p.ao), air, p.d, thick) * light_;
        };
        const uint Rim = 0xe6d0a4; void Land(string name, int wide, int seed, bool hills, float foot, float horizon, int to, float fast, float tall, float thick, float light, uint air, int colours, bool spires, float rise = 0)
        {
            var (c, there) = Broad(wide, x0 => Seas(seed, x0, hills, rise), foot, horizon, to, fast, tall, Rim, Paint(thick, light, air)); if (spires) { var s = Moonlight.SpiresAlone(70); for (int y = 0; y < H; y++) for (int x = 0; x < W && x + 180 < wide; x++) { var q = s[y * W + x]; int i = y * wide + x + 180; if (q.a > 0 && !there[i]) { there[i] = true; c[i] = new C3(q.r, q.g, q.b); } } } all.Add((name, wide, Pixels(c, there, colours, .5f, true, wide, H)));
        }
        Land("far", 1580, 2550, true, -30, 232, 1000, .0056f, 1, 1.5f, .74f, 0x17171a, 44, true); Land("mid", 2240, 2570, false, -50, 208, 700, .006f, 1.1f, .9f, .82f, 0x151517, 44, false, .62f); Land("near", 3060, 2620, false, -80, 176, 420, .0066f, 1, .5f, .84f, 0x121214, 44, false, .14f);
        all.Add(Wall("cave1", 2070, 1000, 2600, 0, 190, .5f, 0x040405, 0x1b1b1f, 26)); all.Add(Wall("cave2", 2730, 1320, 2700, .5f, 170, .55f, 0x050506, 0x29292d, 30)); all.Add(Wall("cave3", 3520, 1700, 2800, .46f, 150, .6f, 0x060607, 0x38383b, 34)); return all;
    }

    // the other five: the same countries, paints and skies as in Skies.cs, each piece apart. `tall`: how high things stand in each of the three; the seeds are others than those of the sheets, but for the furthest
    static List<(string, int, Color32[])> Apart(Air air, Action<C3[], (C3 c, float much)[]> also, Func<int, bool, float, float, World> world, int seed, (float far, float mid, float near) tall, Func<float, float, Func<Spot, C3>> paint, uint rim, (uint far, uint pale, uint vein, float beds) rock, float light = 1)
    {
        var all = new List<(string, int, Color32[])>(); var gas = new (C3 c, float much)[W * H]; var stars = Sky(air, gas); also?.Invoke(stars, gas); all.Add(("stars", W, Pixels(stars, null, 60, .8f, false)));
        // (its clouds in few steps, as all else)
        var cloud = new Color32[W * H]; for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { var (c, k) = gas[y * W + x]; int n = (int)(k * 24 + Cross[(y & 3) * 4 + (x & 3)] / 16f); if (n == 0) continue; byte By(float v) => (byte)Math.Clamp((int)(v * 255 + .5f), 0, 255); cloud[y * W + x] = new Color32(By(c.r), By(c.g), By(c.b), (byte)Math.Min(255, n * 255 / 24)); } all.Add(("sky", W, cloud));
        const float Shear = .371f; void Land(string name, int wide, int s, bool far, float foot, float horizon, int to, float fast, float t, float thick, float k) { var (c, there) = Broad(wide, x0 => world(s, far, x0, Shear), foot, horizon, to, fast, t, rim, paint(thick, k * light)); all.Add((name, wide, Pixels(c, there, 46, .5f, true, wide, H))); }
        Land("far", 1580, seed, true, -30, 232, 1000, .0056f, tall.far, 1.3f, .74f); Land("mid", 2240, seed + 700, false, -50, 208, 700, .006f, tall.mid, .9f, .8f); Land("near", 3060, seed + 1400, false, -80, 176, 420, .0066f, tall.near, .5f, .8f);
        C3 dark = rock.far, pale = rock.pale; uint Of(C3 c) => (uint)(c.r * 255 + .5f) << 16 | (uint)(c.g * 255 + .5f) << 8 | (uint)(c.b * 255 + .5f); foreach (var (name, wide, high, s, open, size, l, k, colours) in new[] { ("cave1", 2070, 1000, seed + 2000, 0f, 190f, .5f, .48f, 28), ("cave2", 2730, 1320, seed + 2100, .5f, 170f, .55f, .73f, 34), ("cave3", 3520, 1700, seed + 2200, .46f, 150f, .6f, 1f, 40) }) all.Add(Wall(name, wide, high, s, open, size, l, Of(dark), Of(C3.Mix(dark, pale, k)), colours, rock.vein, rock.beds)); return all;
    }
    static List<(string, int, Color32[])> AsteroidLayers() => Apart(AsteroidAir, (stars, gas) =>
    {
        // the belt goes with its clouds, and so does the signal
        var belt = new C3[W * H]; for (int i = 0; i < belt.Length; i++) belt[i] = new C3(-1, 0, 0); Belt(belt); for (int i = 0; i < belt.Length; i++) if (belt[i].r >= 0) gas[i] = (belt[i], 1);
        var told = new C3[W * H]; Signal(told, 690, 345, 0x9fd0c4); for (int i = 0; i < told.Length; i++) { float k = Math.Max(told[i].r, Math.Max(told[i].g, told[i].b)) / .82f - .035f; if (k > 0) { C3 one = 0x9fd0c4; var (c, much) = gas[i]; gas[i] = (C3.Mix(c, one, k / (k + much * (1 - k))), k + much * (1 - k)); } }
    }, (s, far, x0, shear) => Pitted(s, far, x0, shear), 2050, (1.25f, 1.05f, .95f), AsteroidPaint(), 0xdfe2dc, (0x050607, 0x34383c, 0, .15f));
    static List<(string, int, Color32[])> BasaltLayers() => Apart(BasaltAir, null, (s, far, x0, shear) => Columns(s, far, x0, shear), 2130, (1.3f, 1, .85f), BasaltPaint(), 0xe8a27a, (0x070506, 0x3a2f2f, 0xd2561a, .1f));
    static List<(string, int, Color32[])> IceLayers() => Apart(IceAir, null, (s, far, x0, shear) => Broken(s, far, x0, shear), 2250, (1.5f, 1.1f, .95f), IcePaint(), 0xd4f0ec, (0x030809, 0x244a54, 0x49b8c0, .35f), .92f);
    static List<(string, int, Color32[])> GeodeLayers() => Apart(GeodeAir, null, (s, far, x0, shear) => Prisms(s, far, x0, shear), 2350, (1.45f, 1.1f, .95f), GeodePaint(), 0xe2ccff, (0x060409, 0x37284a, 0x8a56d0, .1f));
    static List<(string, int, Color32[])> RustLayers() => Apart(RustAir, null, (s, far, x0, shear) => Tables(s, far, x0, shear), 2450, (1.35f, 1, .9f), RustPaint(), 0xffcf96, (0x080504, 0x4a2c1f, 0, .75f));
}
