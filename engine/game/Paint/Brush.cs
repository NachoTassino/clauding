using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Engine;
using Random = System.Random;

// The workshop of the textures. They are not painted while the game runs: `Corefall.exe --paint <folder> [names]` paints them once into images of 512 x 512, that go with
// the game (art/textures) and that anybody can paint over. Everything here is a sheet of 512 x 512 numbers whose far side meets its near side: whatever is done to a
// sheet looks round the edge, so that one laid beside itself has no seam
public static class Brush
{
    public const int S = 512, M = S - 1, All = S * S;

    public static float[] Each(Func<int, int, float> f) { var a = new float[All]; Parallel.For(0, S, y => { for (int x = 0; x < S; x++) a[y * S + x] = f(x, y); }); return a; }
    public static float[] Each(float[] a, Func<float, float> f) { var b = new float[All]; Parallel.For(0, S, y => { for (int i = y * S; i < y * S + S; i++) b[i] = f(a[i]); }); return b; }
    public static float[] Both(float[] a, float[] b, Func<float, float, float> f) { var c = new float[All]; Parallel.For(0, S, y => { for (int i = y * S; i < y * S + S; i++) c[i] = f(a[i], b[i]); }); return c; }
    public static float[] Sum(params (float[] a, float by)[] all) { var c = new float[All]; Parallel.For(0, S, y => { for (int i = y * S; i < y * S + S; i++) { float s = 0; foreach (var (a, by) in all) s += a[i] * by; c[i] = s; } }); return c; }
    public static float Smooth(float from, float to, float v) { v = Math.Clamp((v - from) / (to - from), 0, 1); return v * v * (3 - 2 * v); }
    public static float[] Step(float[] a, float from, float to) => Each(a, v => Smooth(from, to, v));
    public static float[] Turned(float[] a) => Each(a, v => 1 - v);

    public static float Hash(int x, int y, int seed) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177); h = (h ^ h >> 15) * 2246822519u; h = (h ^ h >> 13) * 3266489917u; return ((h ^ h >> 16) & 0xffffff) / 16777216f; } }

    // ---- noise: hills between random slopes, so many of them across; and several sizes of it together
    static float Slope(int x, int y, int seed, float dx, float dy) { float a = Hash(x, y, seed) * 6.2831853f; return MathF.Cos(a) * dx + MathF.Sin(a) * dy; }
    static float Noise(float x, float y, int nx, int ny, int seed)
    {
        x *= nx / (float)S; y *= ny / (float)S; int x0 = (int)MathF.Floor(x), y0 = (int)MathF.Floor(y); float fx = x - x0, fy = y - y0; int a = Wrap(x0, nx), b = Wrap(x0 + 1, nx), c = Wrap(y0, ny), d = Wrap(y0 + 1, ny);
        float u = fx * fx * fx * (fx * (fx * 6 - 15) + 10), v = fy * fy * fy * (fy * (fy * 6 - 15) + 10), l = Slope(a, c, seed, fx, fy), m = Slope(b, c, seed, fx - 1, fy), n = Slope(a, d, seed, fx, fy - 1), o = Slope(b, d, seed, fx - 1, fy - 1); return (l + (m - l) * u + (n - l) * v + (l - m - n + o) * u * v) * 1.5f;
    }
    static int Wrap(int a, int n) => (a % n + n) % n;
    public static float[] FbmXY(int nx, int ny, int seed, int sizes = 5, float gain = .5f)
    {
        return Each((x, y) => { float s = 0, by = 1, all = 0; for (int k = 0; k < sizes && Math.Max(nx, ny) << k <= 300; k++) { s += Noise(x, y, nx << k, ny << k, seed + k * 13) * by; all += by; by *= gain; } return .5f + .62f * s / all * 1.35f; });
    }
    public static float[] Fbm(int n, int seed, int sizes = 5, float gain = .5f) => FbmXY(n, n, seed, sizes, gain);
    // the same, folded where it crosses the middle: sharp crests
    public static float[] Ridge(int nx, int ny, int seed, int sizes = 5)
    {
        return Each((x, y) => { float s = 0, by = 1, all = 0, last = 1; for (int k = 0; k < sizes && Math.Max(nx, ny) << k <= 300; k++) { float r = 1 - Math.Abs(Noise(x, y, nx << k, ny << k, seed + k * 13)) * 1.7f; r = Math.Max(0, r); r *= r; s += r * by * last; all += by; last = Math.Clamp(r * 1.6f, 0, 1); by *= .55f; } return s / all; });
    }
    // lines that never end: where hills and hollows meet. 1 on the line; `thick` in cells, more or less
    public static float[] Lines(float[] a, float thick) => Each((x, y) => { int i = y * S + x; float gx = a[y * S + (x + 1 & M)] - a[y * S + (x - 1 & M)], gy = a[(y + 1 & M) * S + x] - a[(y - 1 & M) * S + x], g = MathF.Sqrt(gx * gx + gy * gy) * .5f + 1e-4f; return Math.Clamp(1.4f - Math.Abs(a[i] - .5f) / g / thick, 0, 1); });
    public static float[] White(int seed) => Each((x, y) => Hash(x, y, seed));

    // ---- a sheet read between its points, and drawn out of shape by two others
    public static float At(float[] a, float x, float y)
    {
        int x0 = (int)MathF.Floor(x), y0 = (int)MathF.Floor(y); float fx = x - x0, fy = y - y0; int l = x0 & M, r = x0 + 1 & M, d = (y0 & M) * S, u = (y0 + 1 & M) * S; float p = a[d + l] + (a[d + r] - a[d + l]) * fx, q = a[u + l] + (a[u + r] - a[u + l]) * fx; return p + (q - p) * fy;
    }
    public static float[] Bend(float[] a, float[] dx, float[] dy, float by) => Each((x, y) => At(a, x + (dx[y * S + x] - .5f) * by, y + (dy[y * S + x] - .5f) * by));

    // ---- a sheet cut in stones: how far each point is from the edge of its own (in cells), which it is (0 to 1), and where in it (cells, from its heart)
    public sealed class Cut { public float[] edge = new float[All], id = new float[All], dx = new float[All], dy = new float[All]; }
    public static Cut Stones(int nx, int ny, int seed, float loose = 1, float[] bx = null, float[] by = null, float bend = 0, float tall = 1)
    {
        var c = new Cut(); float w = S / (float)nx, h = S / (float)ny;
        Parallel.For(0, S, Y =>
        {
            for (int X = 0; X < S; X++)
            {
                int i = Y * S + X; float x = X, y = Y; if (bx != null) { x += (bx[i] - .5f) * bend; y += (by[i] - .5f) * bend; }
                int cx = (int)MathF.Floor(x / w), cy = (int)MathF.Floor(y / h); float near = 1e9f, ox = 0, oy = 0; int gx0 = 0, gy0 = 0;
                for (int b = -2; b <= 2; b++) for (int a = -2; a <= 2; a++) { int gx = cx + a, gy = cy + b, mx = Wrap(gx, nx), my = Wrap(gy, ny); float dx = x - (gx + .5f + (Hash(mx, my, seed) - .5f) * loose) * w, dy = y - (gy + .5f + (Hash(mx, my, seed + 1) - .5f) * loose) * h; dy *= tall; float d = dx * dx + dy * dy; if (d < near) { near = d; ox = dx; oy = dy; gx0 = gx; gy0 = gy; } }
                // the true distance to the line half way to each of the others
                float edge = 1e9f; for (int b = -2; b <= 2; b++) for (int a = -2; a <= 2; a++) { int gx = gx0 + a, gy = gy0 + b; if (a == 0 && b == 0) continue; int mx = Wrap(gx, nx), my = Wrap(gy, ny); float dx = x - (gx + .5f + (Hash(mx, my, seed) - .5f) * loose) * w, dy = y - (gy + .5f + (Hash(mx, my, seed + 1) - .5f) * loose) * h; dy *= tall; float vx = ox - dx, vy = oy - dy, l = MathF.Sqrt(vx * vx + vy * vy); if (l < .001f) continue; edge = Math.Min(edge, -((ox + dx) * .5f * vx + (oy + dy) * .5f * vy) / l); }
                c.edge[i] = Math.Max(0, edge); c.id[i] = Hash(Wrap(gx0, nx), Wrap(gy0, ny), seed + 2); c.dx[i] = ox; c.dy[i] = oy / tall;
            }
        });
        return c;
    }
    // broken stone: each piece is a flat face, tilted its own way
    public static float[] Faces(Cut c, float tilt, float step) => Each((x, y) => { int i = y * S + x; float a = c.id[i] * 40.7f % 1 * 6.2831853f, t = tilt * (.3f + c.id[i] * 17.3f % 1); return c.id[i] * step + (MathF.Cos(a) * c.dx[i] + MathF.Sin(a) * c.dy[i]) * t; });

    // ---- what light does with a sheet taken as heights in cells
    public static float[] Blur(float[] a, int r)
    {
        var b = (float[])a.Clone(); var c = new float[All]; float n = 1f / (2 * r + 1);
        for (int k = 0; k < 2; k++)
        {
            Parallel.For(0, S, y => { float s = 0; int o = y * S; for (int u = -r; u <= r; u++) s += b[o + (u & M)]; for (int x = 0; x < S; x++) { c[o + x] = s * n; s += b[o + (x + r + 1 & M)] - b[o + (x - r & M)]; } });
            Parallel.For(0, S, x => { float s = 0; for (int v = -r; v <= r; v++) s += c[(v & M) * S + x]; for (int y = 0; y < S; y++) { b[y * S + x] = s * n; s += c[(y + r + 1 & M) * S + x] - c[(y - r & M) * S + x]; } });
        }
        return b;
    }
    // from above and to the left: flat is .5
    public static float[] Light(float[] h, float strong = 1)
    {
        return Each((x, y) => { float dx = (h[y * S + (x + 1 & M)] - h[y * S + (x - 1 & M)]) * .5f * strong, dy = (h[(y + 1 & M) * S + x] - h[(y - 1 & M) * S + x]) * .5f * strong, l = 1 / MathF.Sqrt(dx * dx + dy * dy + 1); return Math.Clamp((dx * .52f - dy * .62f + .585f) * l * .855f, 0, 1); });
    }
    // how the light glances off it, for what is polished
    public static float[] Gleam(float[] h, float strong, float sharp) => Each((x, y) => { float dx = (h[y * S + (x + 1 & M)] - h[y * S + (x - 1 & M)]) * .5f * strong, dy = (h[(y + 1 & M) * S + x] - h[(y - 1 & M) * S + x]) * .5f * strong, l = 1 / MathF.Sqrt(dx * dx + dy * dy + 1); return MathF.Pow(Math.Clamp((dx * .33f - dy * .4f + .855f) * l, 0, 1), sharp); });
    // what lies lower than what is round it (under 0), and what stands out (over 0), in cells
    public static float[] Stands(float[] h, int r) { var b = Blur(h, r); return Both(h, b, (p, q) => p - q); }

    // ---- lines
    // cracks that grow: each goes on its way, wavers, thins and branches. How deep they are, 0 to 1
    public static float[] Cracks(int many, float length, float wide, int seed, float wander = .35f, float branch = .06f, float down = -1)
    {
        var a = new float[All]; var dice = new Random(seed);
        void Grow(float x, float y, float way, float left, float w, int deep)
        {
            float full = left; while (left > 0 && w > .15f)
            {
                Dab(a, x, y, w * (.35f + .65f * left / full)); way += ((float)dice.NextDouble() - .5f) * wander * 2; if (dice.NextDouble() < .03) way += ((float)dice.NextDouble() - .5f) * 1.6f;
                x += MathF.Cos(way) * .7f; y += MathF.Sin(way) * .7f; left -= .7f; if (deep < 3 && dice.NextDouble() < branch) Grow(x, y, way + (dice.NextDouble() < .5 ? -1 : 1) * (.5f + (float)dice.NextDouble() * .7f), left * (.3f + .4f * (float)dice.NextDouble()), w * .7f, deep + 1);
            }
        }
        for (int k = 0; k < many; k++) Grow((float)dice.NextDouble() * S, (float)dice.NextDouble() * S, down >= 0 ? down + ((float)dice.NextDouble() - .5f) * .6f : (float)dice.NextDouble() * 6.283f, length * (.4f + .9f * (float)dice.NextDouble()), wide * (.5f + .7f * (float)dice.NextDouble()), 0); return a;
    }
    static void Dab(float[] a, float x, float y, float r) { int n = (int)MathF.Ceiling(r + .5f); int cx = (int)MathF.Round(x), cy = (int)MathF.Round(y); for (int v = -n; v <= n; v++) for (int u = -n; u <= n; u++) { float dx = cx + u - x, dy = cy + v - y, d = Math.Clamp(r + .5f - MathF.Sqrt(dx * dx + dy * dy), 0, 1); int i = (cy + v & M) * S + (cx + u & M); if (d > a[i]) a[i] = d; } }
    // straight scratches, most of them one way
    public static float[] Scratches(int many, float length, float way, float spread, int seed) { var a = new float[All]; var dice = new Random(seed); for (int k = 0; k < many; k++) { float x = (float)dice.NextDouble() * S, y = (float)dice.NextDouble() * S, w = way + ((float)dice.NextDouble() - .5f) * spread, l = length * (.15f + (float)(dice.NextDouble() * dice.NextDouble()) * 1.4f), much = .25f + .75f * (float)dice.NextDouble(); for (float t = 0; t < l; t += .5f) { int i = ((int)MathF.Floor(y + MathF.Sin(w) * t) & M) * S + ((int)MathF.Floor(x + MathF.Cos(w) * t) & M); a[i] = Math.Max(a[i], much * MathF.Min(1, MathF.Min(t, l - t) / 4 + .25f)); } } return a; }
    // what runs down from where `from` says: how wet each point is
    public static float[] Runs(float[] from, float keeps, int seed) { var a = (float[])from.Clone(); var n = FbmXY(64, 8, seed, 3); for (int round = 0; round < 2; round++) for (int y = S - 1; y >= 0; y--) for (int x = 0; x < S; x++) { int up = (y + 1 & M) * S, i = y * S + x; float w = a[up + x] * .72f + (a[up + (x + 1 & M)] + a[up + (x - 1 & M)]) * .14f; a[i] = Math.Max(a[i], w * (keeps + (n[i] - .5f) * .12f)); } return a; }
    // noise combed along a way that changes from point to point (in turns of the circle): fibres
    public static float[] Comb(float[] a, float[] way, float turns, int far, float start = 0) => Each((x, y) => { float s = 0; int n = 0; for (int k = -1; k <= 1; k += 2) { float px = x, py = y; for (int t = 0; t < far; t++) { float w = (start + (At(way, px, py) - .5f) * turns) * 6.2831853f; s += At(a, px, py); n++; px += MathF.Cos(w) * k; py += MathF.Sin(w) * k; } } return s / n; });

    // ---- what time does
    // rain: drops that run down the slope, take from where they go fast and leave it where they stop
    public static float[] Rain(float[] h, int drops, int seed, float bite = .3f)
    {
        h = (float[])h.Clone(); var dice = new Random(seed);
        for (int k = 0; k < drops; k++)
        {
            float x = (float)dice.NextDouble() * S, y = (float)dice.NextDouble() * S, dx = 0, dy = 0, load = 0, speed = 1, water = 1;
            for (int t = 0; t < 40; t++)
            {
                float here = At(h, x, y), gx = At(h, x + 1, y) - At(h, x - 1, y), gy = At(h, x, y + 1) - At(h, x, y - 1); dx = dx * .3f - gx * .7f; dy = dy * .3f - gy * .7f; float l = MathF.Sqrt(dx * dx + dy * dy); if (l < 1e-5f) break; dx /= l; dy /= l;
                float nx = x + dx, ny = y + dy, fall = At(h, nx, ny) - here, room = Math.Max(-fall, .01f) * speed * water * 4; int i = ((int)MathF.Floor(y) & M) * S + ((int)MathF.Floor(x) & M);
                if (fall > 0 || load > room) { float leave = fall > 0 ? Math.Min(fall, load) : (load - room) * .3f; load -= leave; h[i] += leave; } else { float take = Math.Min((room - load) * bite, -fall); load += take; h[i] -= take; }
                speed = MathF.Sqrt(Math.Max(.01f, speed * speed - fall * 4)); water *= .96f; x = nx; y = ny;
            }
        }
        return h;
    }
    // two things that eat each other, and spread: corals, plagues, the patterns of corrosion. 0 to 1
    public static float[] Spread(float feed, float kill, int steps, int seed, float[] where = null)
    {
        const int N = S / 2; var a = new float[N * N]; var b = new float[N * N]; var p = new float[N * N]; var q = new float[N * N]; var dice = new Random(seed); Array.Fill(a, 1); for (int k = 0; k < 170; k++) { int x = dice.Next(N), y = dice.Next(N); for (int v = 0; v < 9; v++) for (int u = 0; u < 9; u++) { int i = (y + v & N - 1) * N + (x + u & N - 1); a[i] = .5f; b[i] = .4f; } }
        for (int t = 0; t < steps; t++)
        {
            Parallel.For(0, N, y => { int o = y * N, n = (y + 1 & N - 1) * N, s = (y - 1 & N - 1) * N; for (int x = 0; x < N; x++) { int e = x + 1 & N - 1, w = x - 1 & N - 1, i = o + x; float A = a[i], B = b[i], r = A * B * B, f = feed + (where == null ? 0 : (where[y * 2 * S + x * 2] - .5f) * .012f); float la = .2f * (a[o + e] + a[o + w] + a[n + x] + a[s + x]) + .05f * (a[n + e] + a[n + w] + a[s + e] + a[s + w]) - A, lb = .2f * (b[o + e] + b[o + w] + b[n + x] + b[s + x]) + .05f * (b[n + e] + b[n + w] + b[s + e] + b[s + w]) - B; p[i] = A + la - r + f * (1 - A); q[i] = B + .5f * lb + r - (kill + f) * B; } });
            (a, p) = (p, a); (b, q) = (q, b);
        }
        return Each((x, y) => { float u = x * .5f, v = y * .5f; int x0 = (int)u, y0 = (int)v; float fx = u - x0, fy = v - y0; float G(int X, int Y) => b[(Y & N - 1) * N + (X & N - 1)]; return Math.Clamp(((G(x0, y0) * (1 - fx) + G(x0 + 1, y0) * fx) * (1 - fy) + (G(x0, y0 + 1) * (1 - fx) + G(x0 + 1, y0 + 1) * fx) * fy) * 2.6f, 0, 1); });
    }
    // stones lying loose, the larger under the smaller: heights in cells, and which stone each point is (0: none)
    public static (float[] high, float[] id) Pebbles(int many, float least, float most, int seed, float flat = .75f)
    {
        var h = new float[All]; var id = new float[All]; var dice = new Random(seed);
        for (int k = 0; k < many; k++)
        {
            float r = most + (least - most) * MathF.Pow(k / (float)many, .45f), cx = (float)dice.NextDouble() * S, cy = (float)dice.NextDouble() * S, turn = (float)dice.NextDouble() * 3.14f, own = (float)dice.NextDouble() * .98f + .02f, cos = MathF.Cos(turn), sin = MathF.Sin(turn); var cut = new float[6]; for (int n = 0; n < 6; n++) cut[n] = .72f + .5f * (float)dice.NextDouble(); int R = (int)(r * 1.3f) + 1;
            for (int v = -R; v <= R; v++) for (int u = -R; u <= R; u++) { float dx = u * cos + v * sin, dy = (v * cos - u * sin) / flat, d = 0; for (int n = 0; n < 6; n++) { float a = n * 1.0472f; d = Math.Max(d, (dx * MathF.Cos(a) + dy * MathF.Sin(a)) / (r * cut[n])); } if (d >= 1) continue; int i = ((int)cy + v & M) * S + ((int)cx + u & M); h[i] = r * .8f * MathF.Pow(1 - d * d, .6f) + own * .4f; id[i] = own; }
        }
        return (h, id);
    }
}

// a picture in the making: paint laid on by layers
public sealed class Sheet
{
    const int S = Brush.S, All = Brush.All; public readonly float[] r = new float[All], g = new float[All], b = new float[All];
    static (float r, float g, float b) C(uint c) => ((c >> 16) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f);
    // from dark to light, by a sheet from 0 to 1
    public static Sheet Of(float[] t, params uint[] ramp)
    {
        var s = new Sheet(); var c = Array.ConvertAll(ramp, C); for (int i = 0; i < All; i++) { float k = Math.Clamp(t[i], 0, 1) * (c.Length - 1); int n = Math.Min((int)k, c.Length - 2); k -= n; s.r[i] = c[n].r + (c[n + 1].r - c[n].r) * k; s.g[i] = c[n].g + (c[n + 1].g - c[n].g) * k; s.b[i] = c[n].b + (c[n + 1].b - c[n].b) * k; } return s;
    }
    public Sheet Lay(float[] much, uint colour, float by = 1) { var c = C(colour); for (int i = 0; i < All; i++) { float k = Math.Clamp(much[i] * by, 0, 1); r[i] += (c.r - r[i]) * k; g[i] += (c.g - g[i]) * k; b[i] += (c.b - b[i]) * k; } return this; }
    public Sheet Lay(float[] much, Sheet o, float by = 1) { for (int i = 0; i < All; i++) { float k = Math.Clamp(much[i] * by, 0, 1); r[i] += (o.r[i] - r[i]) * k; g[i] += (o.g[i] - g[i]) * k; b[i] += (o.b[i] - b[i]) * k; } return this; }
    // as a stain or a glass does: it darkens towards that colour
    public Sheet Stain(float[] much, uint colour, float by = 1) { var c = C(colour); for (int i = 0; i < All; i++) { float k = Math.Clamp(much[i] * by, 0, 1); r[i] *= 1 + (c.r * 2 - 1) * k; g[i] *= 1 + (c.g * 2 - 1) * k; b[i] *= 1 + (c.b * 2 - 1) * k; } return this; }
    public Sheet Lit(float[] light, float by) { for (int i = 0; i < All; i++) { float k = Math.Max(0, 1 + (light[i] - .5f) * 2 * by); r[i] *= k; g[i] *= k; b[i] *= k; } return this; }
    public Sheet Add(float[] much, uint colour, float by = 1) { var c = C(colour); for (int i = 0; i < All; i++) { float k = Math.Max(0, much[i] * by); r[i] += c.r * k; g[i] += c.g * k; b[i] += c.b * k; } return this; }
    public float[] Bright() { var a = new float[All]; for (int i = 0; i < All; i++) a[i] = r[i] * .3f + g[i] * .59f + b[i] * .11f; return a; }

    // drawn a little sharper, and in no more than so many colours, chosen from its own: the hand of a pixel artist, not the blur of a photograph
    public Color32[] Done(int colours = 96, float crisp = .35f)
    {
        var sr = Brush.Blur(r, 1); var sg = Brush.Blur(g, 1); var sb = Brush.Blur(b, 1); var p = new Color32[All]; byte By(float v) => (byte)Math.Clamp((int)(v * 255 + .5f), 0, 255);
        for (int i = 0; i < All; i++) p[i] = new Color32(By(r[i] + (r[i] - sr[i]) * crisp), By(g[i] + (g[i] - sg[i]) * crisp), By(b[i] + (b[i] - sb[i]) * crisp), 255);
        return Few(p, colours).picture;
    }

    // the picture in so many colours: the box of all of them is cut in two where most differ, again and again. Its colours from dark to light, and which each point is
    public static (Color32[] picture, Color32[] colours, byte[] which) Few(Color32[] p, int most)
    {
        var count = new Dictionary<int, int>(); foreach (var c in p) { int k = c.r << 16 | c.g << 8 | c.b; count[k] = count.TryGetValue(k, out int n) ? n + 1 : 1; }
        var boxes = new List<List<(int c, int n)>> { new List<(int, int)>() }; foreach (var e in count) boxes[0].Add((e.Key, e.Value)); static int Part(int c, int ch) => c >> 16 - ch * 8 & 255;
        (double much, int ch) Wide(List<(int c, int n)> b) { double best = 0; int which = 0; for (int ch = 0; ch < 3; ch++) { double s = 0, q = 0, n = 0; foreach (var (c, m) in b) { double v = Part(c, ch); s += v * m; q += v * v * m; n += m; } double d = (q - s * s / n) * (ch == 1 ? 1.6 : ch == 0 ? 1.1 : .8); if (d > best) (best, which) = (d, ch); } return (best, which); }
        var how = new List<(double much, int ch)> { Wide(boxes[0]) };
        while (boxes.Count < most)
        {
            int at = 0; for (int i = 1; i < how.Count; i++) if (how[i].much > how[at].much) at = i; if (how[at].much <= 0 || boxes[at].Count < 2) break; var b = boxes[at]; int ch = how[at].ch; b.Sort((x, y) => Part(x.c, ch).CompareTo(Part(y.c, ch)));
            double s = 0, n = 0; foreach (var (c, m) in b) { s += (double)Part(c, ch) * m; n += m; } double mean = s / n; int cut = b.FindIndex(e => Part(e.c, ch) > mean); if (cut <= 0) cut = b.Count / 2; var other = b.GetRange(cut, b.Count - cut); b.RemoveRange(cut, b.Count - cut); boxes.Add(other); how[at] = Wide(b); how.Add(Wide(other));
        }
        var colours = new List<(Color32 c, List<(int c, int n)> of)>(); foreach (var b in boxes) { double x = 0, y = 0, z = 0, n = 0; foreach (var (c, m) in b) { x += (double)Part(c, 0) * m; y += (double)Part(c, 1) * m; z += (double)Part(c, 2) * m; n += m; } colours.Add((new Color32((byte)Math.Round(x / n), (byte)Math.Round(y / n), (byte)Math.Round(z / n), 255), b)); }
        colours.Sort((x, y) => (x.c.r * 3 + x.c.g * 6 + x.c.b).CompareTo(y.c.r * 3 + y.c.g * 6 + y.c.b)); var to = new Dictionary<int, byte>(); for (int i = 0; i < colours.Count; i++) foreach (var (c, _) in colours[i].of) to[c] = (byte)i;
        var picture = new Color32[p.Length]; var which_ = new byte[p.Length]; for (int i = 0; i < p.Length; i++) { byte k = to[p[i].r << 16 | p[i].g << 8 | p[i].b]; which_[i] = k; picture[i] = colours[k].c; } return (picture, colours.ConvertAll(c => c.c).ToArray(), which_);
    }
}
