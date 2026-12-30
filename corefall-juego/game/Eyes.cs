using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Core;
using Engine;
using Vector3 = Engine.Vector3;

// The eyes of the eye basalt. Each lives by itself: shut nearly always, once in a while it opens, looks one way and another, and shuts again, whoever goes by. Only when he comes as near as `Range` does it see him:
// it opens, its pupil closes to a thread and trembles, and it goes after him; and those about it, one after another, take it from it. As long as
// any of them has him in sight, all that are upset see further and further, up to `Grows` over what they do at peace, and so more and more join in. It is over only when he is out of the sight of every one of them. All of it only drawn: nothing in the game goes by it.
// The stone, with them shut, what is behind their lids and where each is are made in taller/ojos
public partial class App
{
    internal const float Range = 80, Grows = 3, Widest = Range * (1 + Grows), Next = 95;      // cells: how far one at peace sees him; how much further they get to, upset (3: 300 % more), and so how far; and how far one is, at first, from those it tells
    internal float sight_ = Range;                        // how far those that are upset see him now
    internal readonly struct Eye_ { public readonly int x, y, a, h; public readonly float lean; public Eye_(string[] s) { x = int.Parse(s[0]); y = int.Parse(s[1]); a = int.Parse(s[2]); h = int.Parse(s[3]); lean = float.Parse(s[4], CultureInfo.InvariantCulture); } }      // in the texture: its middle, half its width, its height, how it leans
    static readonly Lazy<Eye_[]> eyes_ = new Lazy<Eye_[]>(() => { string file = Path.Combine(AppContext.BaseDirectory, "art", "textures", "EyeBasalt.txt"); return File.Exists(file) ? Array.ConvertAll(File.ReadAllLines(file), l => new Eye_(l.Split(' '))) : Array.Empty<Eye_>(); });
    // how upset each is, 0 to 1, for how many steps he has been near, or another has been telling it, and which of the two; by which piece of the world, as the texture comes round, and which of its eyes. Those at peace are not in it
    internal readonly Dictionary<(int tx, int ty, int k), (float x, int near, bool sees)> upset = new Dictionary<(int, int, int), (float, int, bool)>(); readonly List<((int tx, int ty, int k) key, int dx, int dy, bool told)> about_ = new List<((int, int, int), int, int, bool)>(); readonly List<int> tell_ = new List<int>();
    static int Tile(int a) => a >> 9; internal Engine.Vector2 Where((int tx, int ty, int k) key) { var (cx, cy) = Corner; return new Engine.Vector2(key.tx * 512 + eyes_.Value[key.k].x - cx, key.ty * 512 + eyes_.Value[key.k].y - cy); }

    // (one whose middle is gone, dug or covered, is an eye no more)
    bool Whole_(int x, int y) => grid.In(x, y) && grid.mat[y * W + x] == (byte)Mat.EyeBasalt && !grid.held[y * W + x];
    void Watch()
    {
        var (cx, cy) = Corner; var he = Heart; var all = eyes_.Value; int hx = (int)he.x + cx, hy = (int)he.y + cy; const int R = (int)Widest; about_.Clear(); bool any = false; tell_.Clear();
        if (!player.Dead) for (int ty = Tile(hy - R); ty <= Tile(hy + R); ty++) for (int tx = Tile(hx - R); tx <= Tile(hx + R); tx++) for (int k = 0; k < all.Length; k++)
        {
            int dx = tx * 512 + all[k].x - hx, dy = ty * 512 + all[k].y - hy, far = dx * dx + dy * dy; if (far > R * R || !Whole_(hx + dx - cx, hy + dy - cy)) continue; if (far > sight_ * sight_) continue; bool sees = far <= Range * Range || upset.TryGetValue((tx, ty, k), out var was) && was.x > .8f; about_.Add(((tx, ty, k), dx, dy, sees)); if (sees) { tell_.Add(about_.Count - 1); any |= was_(tx, ty, k); }
        }
        bool was_(int tx, int ty, int k) => upset.TryGetValue((tx, ty, k), out var u) && u.x > .8f;
        // slowly at first, and then faster; and back to what it was once he is out of the sight of all
        sight_ = any ? Mathf.Min(Widest, sight_ + .35f + .5f * (sight_ - Range) / (Widest - Range)) : Range;
        // from those that see him to those about them, as each gets upset; and the further they see, the further they tell, or a gap between them would stop it
        float next = Next * (1 + .8f * (sight_ - Range) / (Widest - Range));
        if (tell_.Count > 0) for (int n = 0; n < tell_.Count; n++)
        {
            var (key, dx, dy, _) = about_[tell_[n]]; if (!upset.TryGetValue(key, out var u) || u.x < .8f) continue; for (int k = 0; k < about_.Count; k++) { var o = about_[k]; if (o.told || (o.dx - dx) * (o.dx - dx) + (o.dy - dy) * (o.dy - dy) > next * next) continue; about_[k] = (o.key, o.dx, o.dy, true); tell_.Add(k); }
        }
        if (tell_.Count == 0 && upset.Count == 0) return;
        foreach (var (key, dx, dy, told) in about_) if (told)
        {
            bool sees = dx * dx + dy * dy <= Range * Range; upset.TryGetValue(key, out var u); int near = u.sees == sees || u.x > 0 ? u.near + 1 : 1; float lot = Skin.Hash(key.tx * 53 + key.k, key.ty, 977);
            // (not all of them at once: seeing him, in a moment; told, after a while, and slowly)
            upset[key] = (sees ? near > lot * 13 ? Mathf.Min(1, u.x + .12f) : u.x : near > 60 + lot * 82 ? Mathf.Min(1, u.x + .0173f) : u.x, near, sees);
        }
        tell_.Clear(); foreach (var a in about_) if (a.told) told_.Add(a.key); calm_.Clear(); foreach (var key in upset.Keys) if (!told_.Contains(key)) calm_.Add(key); told_.Clear();
        foreach (var key in calm_) { float x = upset[key].x - .014f; if (x <= 0) upset.Remove(key); else upset[key] = (x, 0, false); }
    }
    readonly HashSet<(int, int, int)> told_ = new HashSet<(int, int, int)>(); readonly List<(int, int, int)> calm_ = new List<(int, int, int)>();

    // by itself, at that step: how open it is, and where it looks, -1 to 1 each way
    static float Eased(float k) { k = Mathf.Clamp01(k); return k * k * (3 - 2 * k); }
    internal static (float open, float gx, float gy) Peace((int tx, int ty, int k) key, int step)
    {
        float Lot(int n) => Skin.Hash(key.tx * 53 + key.k, key.ty * 31 + n, 611); int every = 1100 + (int)(1100 * Lot(0)), lasts = 200 + (int)(130 * Lot(1)), t = (step + (int)(every * Lot(2))) % every; if (t >= lasts) return default;
        float open = Mathf.Min(Eased(t / 24f), Eased((lasts - t) / 32f)), at = Mathf.Clamp((t - 24f) / (lasts - 56) * 4, 0, 3.999f); int leg = (int)at; float side = Lot(3) < .5f ? -1 : 1, m = Eased((at - leg) * 4 - 1.4f);
        float X(int n) => n is 0 or 4 ? 0 : (n == 2 ? -side : side) * (.5f + .5f * Lot(4 + n)); float Y(int n) => n is 0 or 4 ? 0 : 1.4f * Lot(8 + n) - .7f; return (open, Mathf.Lerp(X(leg), X(leg + 1), m), Mathf.Lerp(Y(leg), Y(leg + 1), m));      // (it holds, and goes quickly to the next)
    }

    static Color32 Rgb_(uint c) => new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);
    static readonly Color32 Ink = Rgb_(0x030207), White_ = Rgb_(0xf3eefb), Dusk = Rgb_(0x342a48), Halo_ = Rgb_(0xc9a0ff), Pit = Rgb_(0x050308); static readonly Color32[] Threads = Array.ConvertAll(new uint[] { 0, 0x1a0a30, 0x36165e, 0x5f2b9c, 0x8f4fd6, 0xb98af0, 0xdcbcff }, Rgb_);
    static readonly float[] Haze = { 0, .14f, .29f, .47f }, Bayer = Array.ConvertAll(new[] { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 }, v => (v + .5f) / 16); static readonly float[] trembleX = { 0, .8f, -.5f, .6f, -.9f, .3f, -.6f }, trembleY = { 0, -.4f, .4f, 0, .3f };
    readonly List<(int x, int y, Eye_ e, float open, float gx, float gy, float z, float phase)> open_ = new List<(int, int, Eye_, float, float, float, float, float)>();
    internal int Open_ => open_.Count;

    void Looks_(int from, int to, int low, int top)
    {
        open_.Clear(); var all = eyes_.Value; var (cx, cy) = Corner; var he = Heart; const int Far = 48;
        for (int ty = Tile(low + cy - Far); ty <= Tile(top + cy + Far); ty++) for (int tx = Tile(from + cx - Far); tx <= Tile(to + cx + Far); tx++) for (int k = 0; k < all.Length; k++)
        {
            var e = all[k]; int x = tx * 512 + e.x - cx, y = ty * 512 + e.y - cy; if (x < from - Far || x >= to + Far || y < low - Far || y >= top + Far || !Whole_(x, y)) continue; float z = upset.TryGetValue((tx, ty, k), out var u) ? u.x : 0; var (open, gx, gy) = Peace((tx, ty, k), steps);
            open += (1 - open) * Mathf.Min(1, z * 1.4f); if (open < .06f) continue; open_.Add((x, y, e, open, gx, gy, Eased(z), Skin.Hash(tx * 7 + k, ty, 5) * 6.28f)); glow.Lamp(x, y, new Vector3(.62f, .34f, 1) * (open * (1.3f + 1.1f * Eased(z)) * Mathf.Clamp(e.a / 12f, .8f, 1.7f)));
        }
        if (open_.Count > 0) Crew.For(0, open_.Count, n => { var o = open_[n]; Drawn_(o.x, o.y, o.e, o.open, o.gx, o.gy, o.z, o.phase, he.x - o.x, o.y - he.y, from, to, low, top); });      // (none reaches as far as another)
    }

    // one of them. In its own measures: U along it, V down it, from its middle
    void Drawn_(int ex, int ey, Eye_ e, float open, float wx, float wy, float z, float phase, float hx, float hy, int from, int to, int low, int top_)
    {
        var behind = Skin.Also("EyeBasaltOpen"); float a = e.a, h = e.h, lean = e.lean, far = Mathf.Sqrt(hx * hx + hy * hy) + 1, pulse = .5f + .5f * Mathf.Sin(steps * .033f + phase);
        float gx = Mathf.Round(Mathf.Lerp(wx * a * .36f, hx / far * a * .4f, z)), gy = Mathf.Round(Mathf.Lerp(wy * h * .1f - h * .04f, hy / far * h * .2f, z)); int slip = Mathf.RoundToInt(gx * .4f);
        if (z > .7f) { int t = steps / 3; float much = e.a > 8 ? 1 : .45f; gx += trembleX[(t * 3 + (int)phase) % 7] * much; if (e.a > 8) gy += trembleY[(t + (int)phase) % 5]; }
        float ph = h * (.72f - .14f * z), pw = Mathf.Max(1.55f, h * .98f * (.46f + .04f * pulse) * (1 - (e.a > 11 ? .6f : .34f) * z)), white = e.a > 11 ? .95f : .62f, turn = steps * .012f; const int Rim = 11; Span<float> rx = stackalloc float[Rim * 2 + 1], ry = stackalloc float[Rim * 2 + 1]; for (int j = -Rim; j <= Rim; j++) { float t = j / (float)Rim; rx[j + Rim] = pw * Mathf.Pow(1 - t * t, .9f); ry[j + Rim] = t * ph; }
        int Rx = (int)(a * 1.95f) + 1, Ry = (int)(h * 2.7f) + 1, w = W; float fold = Mathf.Max(2, h * .42f), under = Mathf.Max(1.5f, h * .3f);
        for (int y = Mathf.Max(low, ey - Ry); y <= Mathf.Min(top_ - 1, ey + Ry); y++) for (int x = Mathf.Max(from, ex - Rx); x <= Mathf.Min(to - 1, ex + Rx); x++)
        {
            int i = y * w + x; if (grid.mat[i] != (byte)Mat.EyeBasalt || grid.held[i]) continue; int u = x - ex, v = ey - y; float U = u + v * lean, V = v - u * lean, n = U / a, grain = Bayer[(y & 3) << 2 | x & 3]; var c = pixels[i];
            float q = Mathf.Sqrt(U * U / (a * a * 3.8f) + V * V / (h * h * 7.3f)); if (q >= 1) continue; float tone = c.g / 11.5f, up = 0; int haze = Mathf.Clamp((int)((1 - q) * open * (1.7f + .7f * pulse + 2.6f * z) + grain * .9f), 0, 3);
            float one = 1 - n * n, top = 0, bot = 0, lid = 0; if (one > 0) { top = -h * Mathf.Pow(one, .62f); bot = h * .78f * Mathf.Pow(one, .8f); lid = bot - (bot - top) * open; }
            if (one > 0 && V >= top && V <= bot && V >= lid)
            {
                if (V < lid + 1.1f || V > bot - 1 || Mathf.Abs(n) > .965f) { pixels[i] = Ink; continue; } float dx = U - gx, dy = V - gy + h * .1f; bool shade = V < lid + h * .34f; float off = 1e9f; for (int j = 0; j < rx.Length; j++) { float p = Mathf.Abs(dx) - rx[j], r = dy - ry[j]; off = Mathf.Min(off, p * p + r * r); } off = Mathf.Sqrt(off);
                float t = Mathf.Abs(dy) / ph; if (t < 1 && Mathf.Abs(dx) <= pw * Mathf.Pow(1 - t * t, .9f)) { pixels[i] = off < white ? White_ : off < 1.35f ? Dusk : Ink; continue; }
                // what comes round the slit frays into threads, and is lost in the black
                float angle = Mathf.Atan2(dy / 1.25f, dx), thread = .5f + .5f * Mathf.Sin(angle * 11 + phase + 1.3f * Mathf.Sin(angle * 3 + turn)), fine = .5f + .5f * Mathf.Sin(angle * 23 + 2.1f * Mathf.Sin(angle * 5 - turn) + off * .35f), reach = h * (1 - .12f * z) * (.42f + .4f * thread * thread + .24f * fine * fine * fine), k = Mathf.Max(0, 1 - off / reach); k = Mathf.Pow(k, 1.25f) * (.78f + .22f * fine);
                var back = behind[(y & 511) << 9 | x - slip & 511]; c = Color32.Lerp(back, Pit, Mathf.Min(1, k * 2.2f)); int light = Mathf.Clamp((int)(k * 6 + (grain - .5f) * 1.15f + .5f), 0, 6); if (light > 0) c = Threads[light]; pixels[i] = shade ? Color32.Lerp(c, Ink, .25f) : c; continue;
            }
            if (one > 0 && V >= top - 1.2f && V <= bot + 1.2f)
            {
                if (V > bot) { pixels[i] = Ink; continue; } if (V < top) { if (open > .8f) { pixels[i] = Ink; continue; } }
                else { if (V > lid - 1 || open > .8f) { pixels[i] = Ink; continue; } up = (4.6f - (V - top) / (bot - top + 1e-6f) * 3.6f - Mathf.Abs(n) * 1.3f - tone * .65f) * Mathf.Max(0, open * 1.6f - .6f); }
            }
            else if (one > -.1f)
            {
                if (open > .12f && V < top && V >= top - 1.2f - fold) { float s = (top - 1.2f - V) / fold; up = (s < .66f ? 2.6f - s * 2.2f : 2 - tone) * open; } else if (Mathf.Abs(n) < .95f && V > bot && V <= bot + 1.2f + under) up = (V - bot - 1.2f < under * .45f ? 2 : -1.5f) * open;
            }
            if (up != 0) { float s = Mathf.Floor(up + grain); c = new Color32((byte)Mathf.Clamp(c.r + s * 11, 4, 255), (byte)Mathf.Clamp(c.g + s * 10, 4, 255), (byte)Mathf.Clamp(c.b + s * 16, 8, 255), 255); }
            pixels[i] = haze == 0 ? c : Color32.Lerp(c, Halo_, Haze[haze] * (.6f + .4f * Mathf.Min(1, c.g / 110f)));
        }
    }
}
