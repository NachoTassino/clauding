using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Engine;
using static Brush;

// How the countries of the backdrops are seen and drawn. A world is heights over a plain of 1024 x 1024 cells that meets itself at its sides, three points to a cell; it is
// looked at from over the ground, nine rays to a pixel; what is flat and what stands are painted apart; and then the hand of a pixel artist goes over it: a light on
// the edge of what stands before something far, few colours chosen from its own, the steps between them crossed in a pattern, and no pixel left alone
public static partial class Skies
{
    // one place of it, for whoever paints it
    struct Spot
    {
        public float x, z, h, id, m;           // where; how high; which thing it is of (0: the ground); and what else its world says of it, as molten or full
        public float lit, ao, glow, steep;     // sunlight, 0 to 1; how open it is to the sky; the light of what shines near it; its slope
        public bool side, lip; public float below, face;       // a wall: how far under its top, and how it faces the light; and the edge of a top, over a wall
        public float d;                        // how far off, 0 to 1
    }

    sealed class World
    {
        public const int K = 3, G = 1024 * K; public readonly float[] h = new float[G * G], id = new float[G * G], m = new float[G * G], lit = new float[G * G], ao = new float[G * G], glow = new float[G * G];
        // `low`: how high the sun stands, as a slope; it comes from the left, a little from before
        // for a country wider than one sheet: `x0`, where it begins; `shear`: its sheets come round every 1024, so further on they are taken from so much further back for each cell, and it is another place
        public readonly float x0, shear;
        public World(Func<float, float, (float h, float id, float m)> f, float low, int open, int shines, float strong, float x0 = 0, float shear = 0)
        {
            this.x0 = x0; this.shear = shear;
            Parallel.For(0, G, z => { for (int x = 0; x < G; x++) { int i = z * G + x; (h[i], id[i], m[i]) = f(x / (float)K + x0, z / (float)K + (x / (float)K + x0) * shear); } }); var wide = Blur(h, open * K);
            Parallel.For(0, G, z => { for (int x = 0; x < G; x++)
            {
                int i = z * G + x; float here = h[i], dx = (H0(x + 1, z) - H0(x - 1, z)) * .5f * K, dz = (H0(x, z + 1) - H0(x, z - 1)) * .5f * K; if (Math.Abs(dx) > 4 || Math.Abs(dz) > 4) dx = dz = 0; float l = 1 / MathF.Sqrt(dx * dx + dz * dz + 1), dark = 0;
                for (int k = 2; k < 150 * K; k += k < 20 ? 2 : k < 80 ? 5 : 14) dark = Math.Max(dark, (H0(x - k, z - k / 4) - here) / k * K - low * .92f); lit[i] = Math.Clamp((dx * .78f + dz * .3f + low) * l / MathF.Sqrt(.7f + low * low) * 1.25f, 0, 1) * (1 - Smooth(0, .1f, dark)); ao[i] = Math.Clamp(1.05f - Math.Max(0, wide[i] - here) * .05f, .3f, 1);
            } });
            if (shines > 0) { var a = Blur(m, shines * K / 3); var b = Blur(m, shines * K); for (int i = 0; i < glow.Length; i++) glow[i] = Math.Min(1.2f, a[i] * .9f + b[i] * .8f); }
        }
        public float H0(int x, int z) => h[(z % G + G) % G * G + (x % G + G) % G];
        static float[] Blur(float[] a, int r)
        {
            var b = new float[G * G]; var c = new float[G * G]; float n = 1f / (2 * r + 1); int At(int k) => (k % G + G) % G;
            Parallel.For(0, G, z => { int o = z * G; double s = 0; for (int u = -r; u <= r; u++) s += a[o + At(u)]; for (int x = 0; x < G; x++) { b[o + x] = (float)s * n; s += a[o + At(x + r + 1)] - a[o + At(x - r)]; } });
            Parallel.For(0, G / 64, part => { var s = new double[64]; int x0 = part * 64; for (int v = -r; v <= r; v++) for (int u = 0; u < 64; u++) s[u] += b[At(v) * G + x0 + u]; for (int z = 0; z < G; z++) { int add = At(z + r + 1) * G + x0, off = At(z - r) * G + x0; for (int u = 0; u < 64; u++) { c[z * G + x0 + u] = (float)s[u] * n; s[u] += b[add + u] - b[off + u]; } } }); return c;
        }
    }
    // a sheet of 1024 x 1024, read between its points
    static float Fine(float[] a, float x, float z) { int x0 = (int)MathF.Floor(x), z0 = (int)MathF.Floor(z); float fx = x - x0, fz = z - z0; int l = x0 & 1023, r = x0 + 1 & 1023, d = (z0 & 1023) * 1024, u = (z0 + 1 & 1023) * 1024; float p = a[d + l] + (a[d + r] - a[d + l]) * fx, q = a[u + l] + (a[u + r] - a[u + l]) * fx; return p + (q - p) * fz; }

    // hollows where things fell, the old under the new: a bowl, its lip, what was thrown out, and in the large ones a peak
    static float[] Bowls(int many, float least, float most, int seed)
    {
        var a = new float[1024 * 1024]; var dice = new System.Random(seed); for (int k = 0; k < many; k++) { float cx = (float)dice.NextDouble() * 1024, cz = (float)dice.NextDouble() * 1024, r = least + (most - least) * (float)Math.Pow(dice.NextDouble(), 5) * (1 - .4f * k / many), old = .35f + .65f * (float)dice.NextDouble(); int R = (int)(r * 2.1f) + 1; for (int v = -R; v <= R; v++) for (int u = -R; u <= R; u++) { float d = MathF.Sqrt(u * u + v * v) / r; if (d > 2.1f) continue; int i = ((int)cz + v & 1023) * 1024 + ((int)cx + u & 1023); if (d < 1) a[i] = a[i] * (.25f + .75f * d) + r * old * (.34f * d * d * d - .22f + (r > 34 ? .11f * MathF.Exp(-d * d * 60) : 0)); else a[i] += r * old * .12f * MathF.Pow((2.1f - d) / 1.1f, 2.4f); } } return a;
    }
    // blocks lying about, with flat faces: heights, and which each is. Thick about the hollows when there are any
    static (float[] high, float[] id) Blocks(int many, float least, float most, int seed, float[] pits)
    {
        var a = new float[1024 * 1024]; var id = new float[1024 * 1024]; var dice = new System.Random(seed); for (int k = 0; k < many; k++) { float cx = (float)dice.NextDouble() * 1024, cz = (float)dice.NextDouble() * 1024; if (pits != null && pits[(int)cz * 1024 + (int)cx] < .5f && dice.NextDouble() < .7) continue; float r = least + (most - least) * (float)Math.Pow(dice.NextDouble(), 4), own = (float)dice.NextDouble(), turn = (float)dice.NextDouble() * 6.28f, tx = ((float)dice.NextDouble() - .5f) * 1.1f, tz = ((float)dice.NextDouble() - .5f) * .8f; int R = (int)r + 2, sides = 4 + dice.Next(3); for (int v = -R; v <= R; v++) for (int u = -R; u <= R; u++) { float d = 0; for (int f = 0; f < sides; f++) { float w = turn + f * 6.283f / sides; d = Math.Max(d, (u * MathF.Cos(w) + v * MathF.Sin(w)) * (.85f + .4f * Hash(k, f, seed))); } if (d > r) continue; float y = Math.Min(r * 1.25f + u * tx + v * tz, (r - d) * 3.2f + r * .5f); int i = ((int)cz + v & 1023) * 1024 + ((int)cx + u & 1023); if (y > a[i]) { a[i] = y; id[i] = own; } } } return (a, id);
    }

    // It is gone over from near to far, and each place is drawn as high as it shows over what is before it. The foot of the picture is `foot`, the horizon `horizon`
    static (C3[] colour, bool[] there) View(World w, C3[] sky, float foot, float horizon, int to, float fast, float tall, uint rim, Func<Spot, C3> paint)
    {
        const int K = World.K, G = World.G; var colour = new C3[W * H]; var there = new bool[W * H]; var depth = new float[W * H];
        Parallel.For(0, W, x =>
        {
            var c = new C3[H * K]; var deep = new float[H * K]; var sum = new C3[H]; var hits = new int[H]; var near = new float[H]; Array.Fill(near, 1e9f);
            for (int part = 0; part < K; part++)
            {
                Array.Fill(deep, 1e9f); int gx = x * K + part, up = 0; float last = w.h[gx], lastZ = 0;
                for (float g = 0; g < to * K && up < H * K; g += 1 + g * .00045f)
                {
                    int gz = (int)g % G, i = gz * G + gx; float z = g / K, s = 1 / (1 + z * fast), high = w.h[i]; int y = (int)((horizon - (horizon - foot) * s + high * s * tall) * K); float jump = high - last, over = (z - lastZ) + .001f; last = high; lastZ = z; if (y <= up) continue; if (y > H * K) y = H * K;
                    var p = new Spot { x = gx / (float)K + w.x0, z = z + (gx / (float)K + w.x0) * w.shear, h = high, id = w.id[i], m = w.m[i], lit = w.lit[i], ao = w.ao[i], glow = w.glow[i], d = z / to, steep = jump / over }; p.side = jump > 1.1f && p.steep > 2.4f || g == 0 && y > up + 4 * K;      // (the cut where the picture begins is a wall too)
                    float before = w.H0(gx, gz + 3 * K / 2); p.lip = !p.side && w.H0(gx, gz - 2) < high - 1.6f || !p.side && w.H0(gx - 2, gz) < high - 1.6f;
                    if (p.side) { float across = g == 0 ? (w.H0(gx + 30, gz) - w.H0(gx - 30, gz)) * .3f : w.H0(gx + 5, gz) - w.H0(gx - 5, gz), n = MathF.Sqrt(across * across + (g == 0 ? 60 : jump * jump * .8f)) + .01f; p.face = Math.Clamp(.34f + .8f * across / n + (across < 0 ? -.16f : 0), .04f, 1); }
                    float unit = K * s * tall; if (!p.side) { var q = paint(p); for (int v = up; v < y; v++) { c[v] = q; deep[v] = z; } } else for (int v = up; v < y; v++) { p.below = (y - v) / unit; c[v] = paint(p); deep[v] = z; } up = y;
                }
                for (int v = 0; v < up; v++) { int y = v / K; sum[y] = sum[y] + c[v]; hits[y]++; if (deep[v] < near[y]) near[y] = deep[v]; }
            }
            for (int y = 0; y < H; y++) { int i = y * W + x; depth[i] = near[y]; if (hits[y] == 0) { if (sky != null) colour[i] = sky[i]; continue; } there[i] = sky != null || hits[y] * 2 > K * K; var mean = sum[y] * (1f / hits[y]); colour[i] = sky == null ? mean : C3.Mix(sky[i], mean, hits[y] / (float)(K * K)); }
        });
        // the light along what stands before something further, and the dark behind it
        var done = (C3[])colour.Clone(); C3 edge = rim; Parallel.For(0, W, x => { for (int y = 0; y < H - 1; y++) { int i = y * W + x; if (depth[i] > 1e8f) continue; float a = depth[i], b = depth[i + W], step = Math.Min(b, to) - a; if (step < 10 + a * .05f) continue; float much = Math.Min(1, step / 90) * (1 - .55f * a / to); done[i] = C3.Mix(colour[i] * 1.12f, edge, .1f * much); if (b < 1e8f) done[i + W] = colour[i + W] * (1 - .3f * much); } });
        return (done, there);
    }

    // the small things of a surface, for what is near enough: how much darker or lighter it is there. Splits that part it in flakes, each of its own shade, the lip of each split
    // in the light, and pits. `u` and `v` go along the surface; a wall is given its height for `v`
    sealed class Grain
    {
        readonly Cut large, fine; readonly float[] some, speck; readonly float lines;
        public Grain(int seed, int nx, int ny, float lines) { this.lines = lines; var (a, b) = (Fbm(20, seed + 5, 3), Fbm(20, seed + 6, 3)); large = Stones(nx, ny, seed, 1, a, b, 12); fine = Stones(nx * 2 + 9, ny * 2 + 7, seed + 1, 1, b, a, 7); some = Fbm(9, seed + 2, 4); speck = White(seed + 3); }
        public float At(float u, float v, float d)
        {
            int i = ((int)MathF.Floor(v) & M) * S + ((int)MathF.Floor(u) & M); float near = Math.Max(0, 1 - d * 1.5f), k = 1 + (large.id[i] - .5f) * .26f + (fine.id[i] - .5f) * .2f * near; bool parts = some[i] > .46f; if (large.edge[i] < .75f && parts) k *= 1 - lines * near; else if (large.edge[i] < 1.8f && parts && large.dx[i] < 0) k *= 1 + .3f * near; if (fine.edge[i] < .55f && some[i] > .55f) k *= 1 - lines * .6f * near; if (speck[i] > .985f) k *= .72f; else if (speck[i] < .012f) k *= 1.26f; return k;
        }
    }

    static readonly int[] Cross = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
    // in few colours: the nearest to each, or in between, one crossed with the other in a pattern of four by four. With `clean`, a pixel unlike all those round it goes with most of them
    static Color32[] Pixels(C3[] c, bool[] there, int colours, float cross, bool clean, int W = 1024, int H = 512)
    {
        static byte By(float v) => (byte)Math.Clamp((int)(v * 255 + .5f), 0, 255); var all = new List<Color32>(); for (int i = 0; i < c.Length; i++) if (there == null || there[i]) all.Add(new Color32(By(c[i].r), By(c[i].g), By(c[i].b), 255)); var few = Sheet.Few(all.ToArray(), colours).colours; var which = new int[c.Length];
        Parallel.For(0, H, y => { for (int x = 0; x < W; x++)
        {
            int i = y * W + x; if (there != null && !there[i]) { which[i] = -1; continue; } float r = c[i].r * 255, g = c[i].g * 255, b = c[i].b * 255, best = 1e9f, next = 1e9f; int one = 0, two = 0; for (int k = 0; k < few.Length; k++) { float dr = r - few[k].r, dg = g - few[k].g, db = b - few[k].b, d = dr * dr * 1.1f + dg * dg * 1.6f + db * db * .8f; if (d < best) { next = best; two = one; best = d; one = k; } else if (d < next) { next = d; two = k; } }
            float near = MathF.Sqrt(best), other = MathF.Sqrt(next), share = near / (near + other + .001f); which[i] = share > .5f - .32f * cross * Cross[(y & 3) * 4 + (x & 3)] / 15f && other < 26 ? two : one;
        } });
        for (int round = 0; round < 2; round++)
        {
            var was = (int[])which.Clone(); Parallel.For(0, H, y => { var seen = new int[8]; for (int x = 0; x < W; x++) { int i = y * W + x, me = was[i]; if (me < 0 || !clean && there == null && c[i].r + c[i].g + c[i].b > .9f) continue; int like = 0, n = 0; for (int v = -1; v <= 1; v++) for (int u = -1; u <= 1; u++) { if (u == 0 && v == 0 || y + v < 0 || y + v >= H) continue; int o = was[(y + v) * W + (x + u + W) % W]; if (o == me) like++; seen[n++] = o; } if (like > 0 || !clean && y > 250) continue; int bestK = me, bestN = 1; for (int k = 0; k < n; k++) { int m = 0; for (int q = 0; q < n; q++) if (seen[q] == seen[k]) m++; if (m > bestN && seen[k] >= 0) (bestN, bestK) = (m, seen[k]); } which[i] = bestK; } });
        }
        var p = new Color32[c.Length]; for (int i = 0; i < p.Length; i++) p[i] = which[i] < 0 ? default : few[which[i]]; return p;
    }
}
