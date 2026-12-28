using System;
using Core;
using Engine;

// Fire as it is seen. In the grid it is loose cells; here it is one thing: how much of it there is about each cell, bent by a noise that goes up, gives how hot it looks, from orange at its edge
// to white at its heart, with an edge that is lost in the air and sparks of white in it. It is only drawn
public sealed class Flames
{
    const int R = 3, Wide = 2 * R + 1, B = Cells.Block, N = 128; int[] much = new int[0], next = new int[0]; static readonly byte[] noise = Noise(); static readonly Color32[] ramp = Ramp(0xff5a12, 0xff8a1e, 0xffb52e, 0xffd74e, 0xffee90, 0xffffff, 0xffffff);
    static byte[] Noise() { var n = new byte[N * N]; float V(int x, int y, int size, int seed) { int m = N / size, a = x / size, b = y / size; float u = x % size / (float)size, v = y % size / (float)size; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); float H(int p, int q) => Skin.Hash(p % m, q % m, seed); return Mathf.Lerp(Mathf.Lerp(H(a, b), H(a + 1, b), u), Mathf.Lerp(H(a, b + 1), H(a + 1, b + 1), u), v); } for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) n[y * N + x] = (byte)(255 * (.6f * V(x, y, 16, 3) + .4f * V(x, y, 8, 4))); return n; }
    static Color32[] Ramp(params uint[] c) { var all = new Color32[256]; for (int k = 0; k < 256; k++) { float t = k / 255f * (c.Length - 1); int a = Mathf.Min(c.Length - 2, (int)t); Color32 Of(uint v) => new Color32((byte)(v >> 16), (byte)(v >> 8), (byte)v, 255); all[k] = Color32.Lerp(Of(c[a]), Of(c[a + 1]), t - a); } return all; }

    public void Draw(Canvas pixels, Cells grid, Sight sight, int from, int to, int low, int top, int frames)
    {
        // where there is any
        int W = grid.W, x0 = int.MaxValue, y0 = int.MaxValue, x1 = -1, y1 = -1; for (int by = Math.Max(0, low - 6) / B; by * B < Math.Min(grid.H, top + 6); by++) for (int bx = Math.Max(0, from - 6) / B; bx * B < Math.Min(W, to + 6); bx++)
        {
            if (!grid.Hot(bx, by)) continue; bool any = false; for (int y = by * B; y < Math.Min(grid.H, (by + 1) * B) && !any; y++) any = grid.mat.AsSpan(y * W + bx * B, Math.Min(B, W - bx * B)).Contains((byte)Mat.Fire);
            if (any) { x0 = Math.Min(x0, bx * B); y0 = Math.Min(y0, by * B); x1 = Math.Max(x1, (bx + 1) * B); y1 = Math.Max(y1, (by + 1) * B); }
        }
        if (x1 < 0) return; x0 = Math.Max(0, Math.Max(from, x0 - 2 * R) - 2 * R); y0 = Math.Max(0, Math.Max(low, y0 - 2 * R) - 2 * R); x1 = Math.Min(W, Math.Min(to, x1 + 2 * R) + 2 * R); y1 = Math.Min(grid.H, Math.Min(top, y1 + 2 * R) + 2 * R); int w = x1 - x0, h = y1 - y0; if (w <= 0 || h <= 0) return; if (much.Length < w * h) { much = new int[w * h]; next = new int[w * h]; }
        Crew.For(0, h, y => { int at = (y0 + y) * W + x0; for (int x = 0; x < w; x++) much[y * w + x] = grid.mat[at + x] == (byte)Mat.Fire ? 1 : 0; });
        // the mean of the square about each, twice
        for (int pass = 0; pass < 2; pass++)
        {
            Crew.For(0, h, y => { int sum = 0, i = y * w; for (int x = 0; x < R && x < w; x++) sum += much[i + x]; for (int x = 0; x < w; x++) { if (x + R < w) sum += much[i + x + R]; if (x - R - 1 >= 0) sum -= much[i + x - R - 1]; next[i + x] = sum; } });
            Crew.For(0, (w + 63) / 64, n => { int a = n * 64, z = Math.Min(w, a + 64); Span<int> sum = stackalloc int[64]; for (int y = 0; y < R && y < h; y++) for (int x = a; x < z; x++) sum[x - a] += next[y * w + x]; for (int y = 0; y < h; y++) for (int x = a; x < z; x++) { ref int s = ref sum[x - a]; if (y + R < h) s += next[(y + R) * w + x]; if (y - R - 1 >= 0) s -= next[(y - R - 1) * w + x]; much[y * w + x] = s; } });
        }
        const float Full = Wide * Wide * Wide * Wide; Crew.For(Math.Max(y0, low), Math.Min(y1, top), y =>
        {
            for (int x = Math.Max(x0, from); x < Math.Min(x1, to); x++)
            {
                int k = much[(y - y0) * w + x - x0]; if (k == 0) continue; int i = y * W + x; bool burns = grid.mat[i] == (byte)Mat.Fire; if (!burns && Shots.Stops(grid, x, y)) continue;
                float n1 = noise[(y - frames * 2 & N - 1) * N + (x + (y >> 3) & N - 1)] / 255f, n2 = noise[(y * 2 - frames * 5 & N - 1) * N + (x * 2 + 40 & N - 1)] / 255f, t = 1 - MathF.Exp(-k / Full * 7); float hot = t * (.12f + 1.15f * n1 * n1 + .62f * n2 * n1 + .22f * n2) + (burns ? .12f : 0); if (hot < .07f) continue;
                float shows = Math.Min(1, (hot - .07f) * 3.2f); if (sight != null) { float seen = Math.Max(sight.Seen(x, y, true), sight.Known(x, y) * 1.5f); if (seen < .03f) continue; shows *= Math.Min(1, seen * 1.4f); }
                uint spark = (uint)(x * 374761393 + y * 668265263 + (frames >> 1) * 1274126177); spark = (spark ^ spark >> 13) * 1103515245u; var c = (spark >> 16) < 65536 * .05f * t ? new Color32(255, 255, 255, 255) : ramp[(int)(Math.Min(1, hot * .93f) * 255)]; ref var p = ref pixels[i]; p = Color32.Lerp(p, c, c.b == 255 && c.g == 255 ? Math.Min(1, shows * 1.6f) : shows);
            }
        });
    }
}
