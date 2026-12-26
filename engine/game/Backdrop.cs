using System;
using System.Threading.Tasks;
using Core;
using Engine;

// What is seen behind the room, where there is nothing: only a picture, darker and softer than what one can touch. Each is a place in space
// of the stuff the ground there is made of: a sky, the land far off in flat black shapes on its haze, and the land near by. Nothing in the sky is an object. Two sheets as wide as Skin's
// textures: the near one, the rock at the back of the cave, stands still with the room and lets the far one through its holes; the far one, the sky,
// goes along with the view, and so looks far away. Lights fall on both. A new one is a row in `All`.
// In the tall room, those that have been painted in layers (see Paint/Vistas.cs) are seen so: each layer goes its own share of the way he goes, both ways, and none comes round again.
public static class Backdrop
{
    public const int W = 1024, H = 512;
    const float Follows = .72f;                 // how much of the way of the view the sky goes with it
    public class Look { public string name, file; public Color32[] near, far; public Layer[] layers; public bool ready; public uint mist; }
    // `goes`: how much of the way of the view it goes, against it; `climbs`, when not the same, up and down: the land sinks as he goes up, and leaves the void and what is in it; `x`, `y`: what of it is at the bottom left corner of the window when he begins; `lit`: how much of the light of the room gets to it
    public class Layer { public string file; public float goes, climbs, lit; public int x, y, w, h, sky; public bool round; public byte[] i; public Color32[] few, whole; }
    // where the window on the level is, and how much slower than in the room these layers were made for they go: they are to reach from one end to the other of any
    public static Vector2 At, Slow = Vector2.one; static float Gone(float left) => (left + At.x) * Slow.x; static float Risen(float low) => (low + At.y) * Slow.y;
    public const int Begins = 1280; public static float Begun = Begins;             // the row at the foot of the window when he begins; and, where it is a level, of the world. The land and the sky are only seen near it, and go as they do in the room

    // the row of the ground in each column of the window, where there is a level: under it what is behind is a cave. Null: the same all along, as it is told
    public static int[] Tops;
    // past its first or its last row a layer comes back as in a mirror: drawn out it would be stripes
    static int Within(int r, int h) => Mathf.Clamp(r < 0 ? -1 - r : r >= h ? 2 * h - 1 - r : r, 0, h - 1);

    // from the nearest to the furthest: the walls of the caves, three; the land, three; what is in the sky, and the stars
    const int Walls = 3, Lands = 3;
    // (where each of the three of the land stands is worked out from its own skyline, see Load: `Stands` over the foot of the window)
    static readonly int[] Stands = { 256, 292, 328 };
    static Layer[] Layers() => new[]
    {
        new Layer { file = "cave3", goes = .74f, lit = 1, x = 50 }, new Layer { file = "cave2", goes = .5f, lit = .75f, x = 50 }, new Layer { file = "cave1", goes = .3f, lit = .5f, x = 50 },
        new Layer { file = "near", goes = .6f, climbs = .92f, lit = .9f, x = 50 }, new Layer { file = "mid", goes = .35f, climbs = .72f, lit = .6f, x = 50 }, new Layer { file = "far", goes = .15f, climbs = .5f, lit = .35f, x = 50 },
        new Layer { file = "SKY", goes = .05f, lit = .12f, x = -60, y = -25 }, new Layer { file = "stars", goes = .02f, lit = .12f, x = 50, y = 20 },
    };

    public static readonly Look[] All =
    {
        new Look { name = "Sin fondo" },
        new Look { name = "Asteroide", file = "asteroid", layers = Layers(), mist = 0x1b2026 },
        new Look { name = "Luna gris", file = "moon", layers = Layers(), mist = 0x2b2824 },
        new Look { name = "Basalto", file = "basalt", layers = Layers(), mist = 0x32140b },
        new Look { name = "Luna de hielo", file = "ice", layers = Layers(), mist = 0x12323a },
        new Look { name = "Geoda", file = "geode", layers = Layers(), mist = 0x23152f },
        new Look { name = "Desierto de óxido", file = "rust", layers = Layers(), mist = 0x38190f },
    };
    // read apart, the first time it is asked for; until then the one before is seen
    static int chosen, shown; static Task painting;
    public static int Chosen
    {
        get => chosen;
        set
        {
            chosen = (value % All.Length + All.Length) % All.Length; var l = All[chosen]; if (l.near != null || l.file == null) { shown = chosen; return; } var before = painting;
            painting = Task.Run(() => { before?.Wait(); if (l.near != null) return; var far = Of(l.file + "-far"); var near = Of(l.file + "-near"); if (far == null || near == null) return; l.far = far; if (l.layers != null) l.ready = Array.TrueForAll(l.layers, a => Load(l, a)); System.Threading.Volatile.Write(ref l.near, near); });
        }
    }
    static Color32[] Of(string name) { string file = System.IO.Path.Combine(AppContext.BaseDirectory, "art", "backdrops", name + ".png"); var t = Texture2D.Load(file); if (t != null && t.width == W && t.height == H) return t.GetPixels32(); Program.Log("no backdrop of 1024 x 512: " + file); return null; }
    static bool Load(Look l, Layer a)
    {
        string file = System.IO.Path.Combine(AppContext.BaseDirectory, "art", "backdrops", l.file + "-layer-" + (a.file != "SKY" ? a.file : l.file == "moon" ? "moon" : "sky") + ".png"); var t = Texture2D.Load(file); if (t == null) { Program.Log("no layer: " + file); return false; } (a.w, a.h) = (t.width, t.height); var p = t.GetPixels32(); if (a.file == "SKY") { a.whole = p; if (a.w == W) (a.x, a.y, a.goes, a.round) = (0, -46, .045f, true); return true; }      // (clouds as wide as the sky, that meet themselves at their sides)
        if (a.file == "stars" && a.h == H) (a.x, a.y) = (10, -20);
        // (of few colours: one byte for each cell, and 0 where there is nothing)
        var found = new System.Collections.Generic.Dictionary<int, byte>(); var few = new Color32[256]; var i = new byte[p.Length]; for (int k = 0; k < p.Length; k++) { var c = p[k]; if (c.a < 128) continue; int key = c.r | c.g << 8 | c.b << 16; if (!found.TryGetValue(key, out byte n)) { if (found.Count == 255) { Program.Log("more than 255 colours: " + file); return false; } found[key] = n = (byte)(found.Count + 1); few[n] = new Color32(c.r, c.g, c.b, 255); } i[k] = n; } a.i = i; a.few = few; int land = Array.IndexOf(l.layers, a) - Walls; if (land < 0 || land >= Lands) return true;
        var tops = new int[a.w / 16]; for (int n = 0; n < tops.Length; n++) { int v = a.h - 1; while (v > 0 && i[v * a.w + n * 16] == 0) v--; tops[n] = v; } Array.Sort(tops); a.y = tops[tops.Length / 2] - Stands[land]; a.sky = tops[tops.Length / 2]; return true;
    }

    // one row of the room as it is seen in layers. `left`, `low`: the cell at the bottom left corner of the window; `step`: how much of a cell of the picture goes to one of the room, less than 1 when more of the room is seen than the layers are made for
    static void Deep(Color32[] into, int start, int y, int from, int count, Glow glow, int ground, int left, int low, float step)
    {
        var l = All[shown]; var dust = new Color32((byte)(l.mist >> 16), (byte)(l.mist >> 8), (byte)l.mist, 255); var light = new Glow.Ray(glow, from, y); bool any = glow.Any(from, from + count, y); Span<int> row = stackalloc int[8], shift = stackalloc int[8]; int sky = 0; for (int n = 0; n < 8; n++) { var a = l.layers[n]; int r = Mathf.FloorToInt((y - low) * step + Up(a, n, low)) + a.y; row[n] = Within(r, a.h) * a.w; if (n == 5) sky = r >= a.h ? 300 : r - a.sky + 30; if (n >= Walls && n < 7 && r >= a.h || n == 6 && r < 0) row[n] = -1; shift[n] = Mathf.FloorToInt(a.goes * Gone(left)) + a.x; }
        float mist = .5f * Mathf.Exp(-Mathf.Max(0, sky) / 46f); int haze = (int)(mist * 256); var tops = Tops;
        for (int k = 0; k < count; k++)
        {
            int x = from + k, at = step == 1 ? x - left : Mathf.FloorToInt((x - left) * step); Color32 c = default; float lit = 1; bool seen = false; int over = y - (tops != null && (uint)x < (uint)tops.Length ? tops[x] : ground); bool cave = over <= -34 || over < 0 && over < -4 - 28 * Skin.Value(x, 0, 34, 40, 77);
            for (int n = cave ? 0 : Walls, end = cave ? Walls : Walls + Lands; n < end; n++) { if (row[n] < 0) continue; var a = l.layers[n]; int u = at + shift[n]; u = u < 0 ? 0 : u >= a.w ? a.w - 1 : u; byte i = a.i[row[n] + u]; if (i == 0) continue; c = a.few[i]; lit = a.lit; seen = true; break; }
            if (!seen)
            {
                var s = l.layers[7]; int u = Mathf.Clamp(at + shift[7], 0, s.w - 1); c = s.few[Math.Max((byte)1, s.i[row[7] + u])]; lit = s.lit; var m = l.layers[6]; u = at + shift[6]; if (m.round) u &= W - 1; if (row[6] >= 0 && u >= 0 && u < m.w) { var q = m.whole[row[6] + u]; if (q.a > 0) c = Mix(c, q, q.a + (q.a >> 7)); } if (haze > 2) c = Mix(c, dust, haze);
            }
            if (any) { var g = light.Next(); if (g.x + g.y + g.z > .02f) c = new Color32(Lit(c.r, g.x * lit), Lit(c.g, g.y * lit), Lit(c.b, g.z * lit), 255); } into[start + k] = c;
        }
    }
    // for the card: the layers themselves, when others are seen than those it has, and where each is in this picture (as Deep has it; see room.hlsl)
    static Look given; static int era = -1; static int[] told; const int Lift = 16384;      // (the ground of each column goes to it in two of the colours of the ninth row, so much higher, that it be never less than nothing)
    public static void Give(float[] says, float left, float low)
    {
        var l = All[shown];
        if (given != l || era != Window.era || told != Tops)
        {
            bool fresh = given != l || era != Window.era; (given, era, told) = (l, Window.era, Tops); int wide = Mathf.Max(256, App.W); var all = new Color32[wide * 9];
            for (int n = 0; n < 8; n++) { var a = l.layers[n]; if (fresh) Card.Layer(n, a.w, a.h, a.i, a.whole); if (a.few != null) Array.Copy(a.few, 0, all, n * wide, 256); } for (int x = 0; x < wide; x++) { int g = told != null && x < told.Length ? Mathf.Clamp(told[x] + Lift, 1, 65535) : 0; all[8 * wide + x] = new Color32((byte)(Mathf.Clamp01(Skin.Value(x, 0, 34, 40, 77)) * 255 + .5f), (byte)(g >> 8), (byte)g, 255); } Card.Colours(all, wide);
        }
        says[11] = l.layers[5].sky; says[12] = (byte)(l.mist >> 16); says[13] = (byte)(l.mist >> 8); says[14] = (byte)l.mist;
        for (int n = 0; n < 8; n++) { var a = l.layers[n]; int k = 20 + n * 4; says[k] = a.goes * Gone(left); says[k + 1] = Up(a, n, low); says[k + 2] = a.lit; says[k + 3] = a.y; k += 32; says[k] = a.w; says[k + 1] = a.h; says[k + 2] = a.round ? 1 : 0; says[k + 3] = a.x; }
    }
    // how far up a layer is. The walls of the caves end a little over where he begins: on higher ground they go no further, or their last row would be drawn out into stripes
    static float Up(Layer a, int n, float low) => n < Walls ? Mathf.Min(a.goes * Risen(low), a.h - 1 - a.y - App.HighView) : (a.climbs > 0 ? a.climbs : a.goes) * (low + At.y - Begun);
    public static bool Layered => All[shown].ready;
    public static void Wait() { painting?.Wait(); if (All[chosen].near != null || All[chosen].file == null) shown = chosen; }
    public static bool Shows { get { if (shown != chosen && All[chosen].near != null) shown = chosen; return All[shown].near != null; } }

    // the row y of it, from the column `from` on; what light falls on each cell brightens it
    // In a room taller than it: `ground`, the row its foot stands on. Over it there is only the sky, that goes up with him from `sky`; under
    // it, the rock of its own ground, over and over and darker
    public static void Row(Color32[] into, int start, int y, int from, int count, Glow glow, int ground = 0, int sky = 0, int left = 0, float step = 1)
    {
        if (ground > 0 && All[shown].ready) { Deep(into, start, y, from, count, glow, ground, left, sky, step); return; }
        if (ground > 0) { Tall(into, start, y - ground, from, count, glow, y, y - sky); return; }
        var l = All[shown]; int shift = Mathf.FloorToInt(from * Follows), row = (y & H - 1) * W; var light = new Glow.Ray(glow, from, y);
        for (int k = 0; k < count; k++)
        {
            int x = from + k; var c = l.near[row + (x & W - 1)]; if (c.a == 0) c = l.far[row + (x - shift & W - 1)];
            var g = light.Next(); if (g.x + g.y + g.z > .02f) c = new Color32(Lit(c.r, g.x), Lit(c.g, g.y), Lit(c.b, g.z), 255);
            into[start + k] = c;
        }
    }
    static void Tall(Color32[] into, int start, int up, int from, int count, Glow glow, int y, int seen)
    {
        const int Deep = 220; var l = All[shown]; int shift = Mathf.FloorToInt(from * Follows); var light = new Glow.Ray(glow, from, y); bool under = up < 0; int fold = under ? -up % (2 * Deep) : 0;
        int row = Mathf.Clamp(under ? fold < Deep ? fold : 2 * Deep - 1 - fold : up, 0, H - 1) * W, high = Mathf.Clamp(seen + 14, 0, H - 1) * W; float dim = under ? Mathf.Lerp(1, .5f, -up / 160f) : 1;
        for (int k = 0; k < count; k++)
        {
            int x = from + k; var c = up < H ? l.near[row + (x & W - 1)] : default; if (c.a == 0) c = l.far[(under ? row : up < H ? Mathf.Max(row, high) : high) + (x - shift & W - 1)];
            var g = light.Next(); if (dim < 1) c = new Color32((byte)(c.r * dim), (byte)(c.g * dim), (byte)(c.b * dim), 255); if (g.x + g.y + g.z > .02f) c = new Color32(Lit(c.r, g.x), Lit(c.g, g.y), Lit(c.b, g.z), 255);
            into[start + k] = c;
        }
    }
    // `much` of 256 of the other
    static Color32 Mix(Color32 c, Color32 d, int much) => new Color32((byte)(c.r + ((d.r - c.r) * much >> 8)), (byte)(c.g + ((d.g - c.g) * much >> 8)), (byte)(c.b + ((d.b - c.b) * much >> 8)), 255);
    static byte Lit(byte c, float by) { int v = (int)(c * (1 + by) + by * 7); return (byte)(v > 255 ? 255 : v); }
}
