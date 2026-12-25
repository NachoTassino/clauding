using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Engine;
using Vector2 = Engine.Vector2;
using Vector3 = Engine.Vector3;

// The clay the creatures are modelled in, part of the workshop: not used while the game runs. A figure is made of limbs, balls and blocks, in cells, that
// melt into one another; it is seen from its side, turned a little to us, and each cell gets the paint of what is most of it, in a few hard tones, as pixel art is drawn
public class Clay
{
    public enum Feel { Plain, Cloth, Metal, Rust, Flesh, Stone, Crystal, Slime, Bone, Glow }
    // x: forward, y: up, z: away from us
    public class Paint
    {
        public Vector3 colour; public Feel feel; public float scale = 1;
        public Paint(uint c, Feel feel = Feel.Plain, float scale = 1) { colour = new Vector3(c >> 16 & 255, c >> 8 & 255, c & 255) / 255; this.feel = feel; this.scale = scale; }
    }
    struct Part { public int kind; public Vector3 a, b, c, u, v, w; public float r, s, melt; public Paint paint; public float x0, x1, y0, y1; public int seed; }
    readonly List<Part> parts = new List<Part>();
    public float turn = -28;                                   // degrees it is turned to us
    // how it dies: falling over, coming apart or sinking; and how far it has got, from 0 to 1
    public enum End { Falls, Breaks, Sinks, Curls } public End end; public float gone, middle = 12;

    Vector3 At(Vector3 p, int seed)
    {
        if (gone > 0)
        {
            float f = gone, g = f * f;
            if (end == End.Falls) { float a = -Mathf.Min(1, f * 1.15f) * 84 * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a); p = new Vector3(p.x * c + p.y * s - p.y * 0, -p.x * s * .9f + p.y * c, p.z); p.x -= middle * .5f * f; p = new Vector3(-p.x - middle * f * .2f, p.y, p.z); p.x = -p.x; p.y = Mathf.Max(p.y, p.z * .1f + 1); }
            else if (end == End.Breaks) { float x = Noise(seed * 3.7f, 1, 2) - .5f, z = Noise(seed * 1.9f, 5, 2); p.x += x * middle * 1.8f * f; p.y = Mathf.Max(1.5f + z * 3, p.y + (z * 26 * f - 46 * g) * middle / 16); }
            else if (end == End.Sinks) { p.y = p.y * (1 - .82f * f); p.x *= 1 + .5f * f; }
            else { p.y = Mathf.Lerp(p.y, middle * .75f - p.y * .55f, f); p.x *= 1 - .25f * f; }
        }
        float t = turn * Mathf.Deg2Rad; return new Vector3(p.x * Mathf.Cos(t) - p.z * Mathf.Sin(t), p.y, p.x * Mathf.Sin(t) + p.z * Mathf.Cos(t));
    }
    Vector3 Way(Vector3 d) { float t = turn * Mathf.Deg2Rad; return new Vector3(d.x * Mathf.Cos(t) - d.z * Mathf.Sin(t), d.y, d.x * Mathf.Sin(t) + d.z * Mathf.Cos(t)); }

    void Put(Part p, float reach, Vector3 c) { reach += p.melt + 1.2f; p.x0 = Mathf.Min(p.a.x, p.b.x) - reach; p.x1 = Mathf.Max(p.a.x, p.b.x) + reach; p.y0 = Mathf.Min(p.a.y, p.b.y) - reach; p.y1 = Mathf.Max(p.a.y, p.b.y) + reach; parts.Add(p); }
    // from one end to the other, so thick at each
    public Clay Limb(Paint m, Vector3 a, Vector3 b, float r, float s, float melt = .8f) { int n = parts.Count; var p = new Part { kind = 0, a = At(a, n), b = At(b, n), r = r, s = s, melt = melt, paint = m, seed = n }; Put(p, Mathf.Max(r, s), default); return this; }
    public Clay Ball(Paint m, Vector3 at, Vector3 size, float lean = 0, float melt = .8f) { int n = parts.Count; var p = new Part { kind = 1, a = At(at, n), c = size, r = Mathf.Min(size.x, Mathf.Min(size.y, size.z)), melt = melt, paint = m, seed = n }; p.b = p.a; Turned(ref p, lean); Put(p, Mathf.Max(size.x, Mathf.Max(size.y, size.z)), default); return this; }
    public Clay Ball(Paint m, Vector3 at, float r, float melt = .8f) => Ball(m, at, new Vector3(r, r, r), 0, melt);
    // half its size along each side; `lean`: degrees, upwards what is ahead of it
    public Clay Block(Paint m, Vector3 at, Vector3 half, float lean = 0, float round = .5f, float melt = 0) { int n = parts.Count; var p = new Part { kind = 2, a = At(at, n), c = half - Vector3.one * round, r = round, melt = melt, paint = m, seed = n }; p.b = p.a; Turned(ref p, lean); Put(p, half.magnitude, default); return this; }
    void Turned(ref Part p, float lean) { if (gone > 0 && end == End.Falls) lean += 84 * Mathf.Min(1, gone * 1.15f); else if (gone > 0 && end == End.Breaks) lean += (Noise(p.seed, 9, 4) - .5f) * 300 * gone; float a = lean * Mathf.Deg2Rad; p.u = Way(new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0)); p.v = Way(new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0)); p.w = Way(new Vector3(0, 0, 1)); }

    // ---- numbers that look like chance
    static float Hash(int x, int y, int z) { uint h = (uint)(x * 374761393 + y * 668265263 + z * 1274126177); h = (h ^ h >> 13) * 1274126177; return ((h ^ h >> 16) & 0xffff) / 65535f; }
    public static float Noise(float x, float y, float z)
    {
        int a = Mathf.FloorToInt(x), b = Mathf.FloorToInt(y), c = Mathf.FloorToInt(z); float u = x - a, v = y - b, w = z - c; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); w = w * w * (3 - 2 * w);
        float L(float p, float q, float t) => p + (q - p) * t;
        return L(L(L(Hash(a, b, c), Hash(a + 1, b, c), u), L(Hash(a, b + 1, c), Hash(a + 1, b + 1, c), u), v), L(L(Hash(a, b, c + 1), Hash(a + 1, b, c + 1), u), L(Hash(a, b + 1, c + 1), Hash(a + 1, b + 1, c + 1), u), v), w);
    }

    static float Far(in Part p, Vector3 q)
    {
        if (p.kind == 0) { var ab = p.b - p.a; float t = ab.sqrMagnitude < 1e-6f ? 0 : Mathf.Clamp01(Vector3.Dot(q - p.a, ab) / ab.sqrMagnitude); return (q - p.a - ab * t).magnitude - Mathf.Lerp(p.r, p.s, t); }
        var d = q - p.a; var l = new Vector3(Vector3.Dot(d, p.u), Vector3.Dot(d, p.v), Vector3.Dot(d, p.w));
        if (p.kind == 1) { var k = new Vector3(l.x / p.c.x, l.y / p.c.y, l.z / p.c.z); float m = k.magnitude; return (m - 1) * p.r * (m < 1 ? 1 : Mathf.Lerp(1, 1.3f, Mathf.Min(1, m - 1))); }
        var o = new Vector3(Mathf.Abs(l.x) - p.c.x, Mathf.Abs(l.y) - p.c.y, Mathf.Abs(l.z) - p.c.z); return new Vector3(Mathf.Max(o.x, 0), Mathf.Max(o.y, 0), Mathf.Max(o.z, 0)).magnitude + Mathf.Min(0, Mathf.Max(o.x, Mathf.Max(o.y, o.z))) - p.r;
    }
    float Field(List<int> near, Vector3 q, out int which)
    {
        float d = 1e6f, least = 1e6f; which = -1;
        foreach (int i in near)
        {
            var p = parts[i]; float e = Far(p, q);
            if (e < 3) { var l = q - p.a; float f = p.paint.scale; if (p.paint.feel == Feel.Stone) e -= (Noise(l.x * .45f * f + i, l.y * .45f * f, l.z * .45f * f) - .5f) * 1.7f; else if (p.paint.feel is Feel.Flesh or Feel.Slime) e -= (Noise(l.x * .5f * f + i, l.y * .5f * f, l.z * .5f * f) - .5f) * .9f; }
            if (e < least) (least, which) = (e, i);
            float k = Mathf.Min(p.melt, 3); if (k <= 0) d = Mathf.Min(d, e); else { float h = Mathf.Max(k - Mathf.Abs(d - e), 0) / k; d = Mathf.Min(d, e) - h * h * k * .25f; }
        }
        return d;
    }

    // how light its skin is there, over or under what the light says; the grain of each stuff
    static float Grain(in Part p, Vector3 q)
    {
        var l = p.kind == 0 ? q - p.a : new Vector3(Vector3.Dot(q - p.a, p.u), Vector3.Dot(q - p.a, p.v), Vector3.Dot(q - p.a, p.w)); float f = p.paint.scale, s = p.seed * 7.3f; float N(float k, float o = 0) => Noise(l.x * k * f + s + o, l.y * k * f + o, l.z * k * f) - .5f;
        switch (p.paint.feel)
        {
            case Feel.Cloth: return N(.35f) * .22f + (Mathf.Repeat(l.y * .5f + N(.3f, 9) * 3, 1) < .3f ? -.07f : 0);
            case Feel.Metal: return N(.22f) * .14f + (N(.9f, 5) > .3f ? -.12f : 0) + (N(.6f, 40) > .36f ? .16f : 0);
            case Feel.Rust: return N(.3f) * .3f + (N(.8f, 5) > .2f ? -.2f : 0);
            case Feel.Flesh: { float v = Mathf.Abs(N(.3f, 3)) + Mathf.Abs(N(.62f, 8)) * .4f; return N(.4f) * .24f + (v < .055f ? -.22f : 0); }
            case Feel.Stone: { float v = Mathf.Abs(N(.24f, 3)); return N(.5f) * .4f + (v < .035f ? -.3f : 0); }
            case Feel.Crystal: return (Mathf.Repeat(l.x * .31f + l.y * .47f + s, 1) - .5f) * .5f;
            case Feel.Slime: return N(.35f) * .2f + (N(.7f, 6) > .3f ? .25f : 0);
            case Feel.Bone: return N(.5f) * .22f;
        }
        return 0;
    }

    static readonly Vector3 Sun = new Vector3(-.3f, .82f, -.5f).normalized, Back = new Vector3(.75f, .35f, .55f).normalized;
    const int Fine = 4; const float Deep = 44;

    // the figure in so many cells, `ax` and `ay` from the bottom left corner to the middle of its feet. What shines by itself has an alpha of 250
    public Color32[] Draw(int w, int h, int ax, int ay)
    {
        var to = new Color32[w * h]; var depth = new float[w * h]; var id = new int[w * h];
        Parallel.For(0, h, y =>
        {
            var near = new List<int>(); var votes = new Dictionary<int, (int n, float v, float z)>();
            for (int x = 0; x < w; x++)
            {
                float cx = x - ax, cy = y - ay; near.Clear(); depth[y * w + x] = 999; id[y * w + x] = -1;
                for (int i = 0; i < parts.Count; i++) { var p = parts[i]; if (p.x1 >= cx && p.x0 <= cx + 1 && p.y1 >= cy && p.y0 <= cy + 1) near.Add(i); }
                if (near.Count == 0) continue; votes.Clear(); int hits = 0;
                for (int v = 0; v < Fine; v++) for (int u = 0; u < Fine; u++)
                {
                    var q = new Vector3(cx + (u + .5f) / Fine, cy + (v + .5f) / Fine, -Deep); int on = -1; bool hit = false;
                    for (int k = 0; k < 90 && q.z < Deep; k++) { float d = Field(near, q, out on); if (d < .06f) { hit = true; break; } q.z += Mathf.Max(.08f, d * .8f); }
                    if (!hit) continue; hits++; var part = parts[on]; float light = 1;
                    if (part.paint.feel != Feel.Glow)
                    {
                        const float e = .22f; float Of(float a, float b, float c) => Field(near, q + new Vector3(a, b, c), out _);
                        var n = new Vector3(Of(e, 0, 0) - Of(-e, 0, 0), Of(0, e, 0) - Of(0, -e, 0), Of(0, 0, e) - Of(0, 0, -e)).normalized;
                        float open = Mathf.Clamp01(.35f + .4f * Field(near, q + n * 1.4f, out _) / 1.4f + .3f * Field(near, q + n * 3, out _) / 3);
                        float sun = Mathf.Max(0, Vector3.Dot(n, Sun)), back = Mathf.Max(0, Vector3.Dot(n, Back)), shine = part.paint.feel is Feel.Metal or Feel.Crystal or Feel.Slime ? Mathf.Pow(Mathf.Max(0, Vector3.Dot(n, (Sun + new Vector3(0, 0, -1)).normalized)), 18) * .55f : 0;
                        light = (.2f + .74f * sun + .16f * (n.y * .5f + .5f)) * open + back * .16f + shine + Grain(part, q);
                    }
                    votes.TryGetValue(on, out var was); votes[on] = (was.n + 1, was.v + light, was.z + q.z);
                }
                if (hits * 2 < Fine * Fine) continue;
                int best = -1, most = 0; foreach (var (k, a) in votes) { int n = a.n * (parts[k].paint.feel == Feel.Glow ? 2 : 1); if (n > most) (best, most) = (k, n); }
                var won = votes[best]; int at = y * w + x; depth[at] = won.z / won.n; id[at] = best; to[at] = Tone(parts[best].paint, won.v / won.n);
            }
        });
        // what is behind something else is darker by its edge; and a dark line round it all
        var end = (Color32[])to.Clone();
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
        {
            int i = y * w + x; float ahead = 0; bool beside = false;
            foreach (var (u, v) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) { int X = x + u, Y = y + v; if (X < 0 || Y < 0 || X >= w || Y >= h || id[Y * w + X] < 0) continue; beside = true; if (id[i] >= 0) ahead = Mathf.Max(ahead, depth[i] - depth[Y * w + X]); }
            if (id[i] < 0) { if (beside) end[i] = new Color32(9, 8, 13, 255); continue; }
            if (ahead > 2.2f && to[i].a == 255) end[i] = new Color32((byte)(to[i].r * .45f), (byte)(to[i].g * .45f), (byte)(to[i].b * .52f), 255);
        }
        return end;
    }

    static Color32 Tone(Paint m, float light)
    {
        var c = m.colour; if (m.feel == Feel.Glow) return new Color(c.x, c.y, c.z, 250 / 255f);
        // seven tones: the dark ones go to blue, the light ones to the colour of the lamp
        float s = Mathf.Clamp(Mathf.Round(light * 6.2f), 0, 7) / 7; var dark = new Vector3(c.x * .13f + .014f, c.y * .13f + .014f, c.z * .16f + .03f); var high = Vector3.Lerp(c, new Vector3(1, .95f, .85f), .42f);
        var v = s < .62f ? Vector3.Lerp(dark, c, s / .62f) : Vector3.Lerp(c, high, (s - .62f) / .38f); return new Color(Mathf.Clamp01(v.x), Mathf.Clamp01(v.y), Mathf.Clamp01(v.z), 1);
    }
}
