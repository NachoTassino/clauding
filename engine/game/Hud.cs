using System;
using System.Collections.Generic;
using Core;
using Engine;

// What the screen of the suit is made of, over the game: worn plates of the hull, wells let into them, tubes of cells that light up, and the letters of Nullspeed Dot (the user's own type: moodboard/font), point by point.
// Everything is painted here, once for each size, and in dots as large as the cells of the room, so that it is of the same stuff as what is behind it. Places are in dots from the top left corner of the window
public static class Hud
{
    public static int T => Mathf.Max(1, Mathf.RoundToInt(Screen.width / 900f));      // pixels of the window to a dot: two from 1350 on, where all that goes along the top has room
    public static int Wide => Screen.width / T; public static int High => Screen.height / T;
    public static readonly Color Amber = Of(0xffb03a), Pale = Of(0xd8d4c4), Dim = Of(0x8b8d8c), Good = Of(0x8fe388), Bad = Of(0xff6a4a);
    public static Color Of(uint c) => new Color((c >> 16) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f);

    // ---- what has been painted; when there are too many sizes of it, from the beginning
    static readonly Dictionary<(string, int, int, uint, int), Texture2D> made = new Dictionary<(string, int, int, uint, int), Texture2D>();
    static Texture2D Made(string kind, int w, int h, uint hue, int how, Func<int, int, Color> of)
    {
        w = Mathf.Max(1, w); h = Mathf.Max(1, h); if (made.TryGetValue((kind, w, h, hue, how), out var t)) return t; if (made.Count > 400) { foreach (var old in made.Values) old.Free(); made.Clear(); }
        t = new Texture2D(w, h) { filterMode = FilterMode.Point }; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) t.SetPixel(x, h - 1 - y, of(x, y)); t.Apply(); return made[(kind, w, h, hue, how)] = t;
    }
    // (whatever the matrix is, these go by the window)
    static void Lay(Texture2D t, float x, float y, float w, float h, Color c) { var keep = GUI.matrix; GUI.matrix = Matrix4x4.identity; GUI.color = c; GUI.DrawTexture(new Rect(Mathf.Round(x) * T, Mathf.Round(y) * T, w * T, h * T), t); GUI.color = Color.white; GUI.matrix = keep; }
    static float N(int x, int y, int s) => Skin.Hash(x, y, s);
    static float Blot(int x, int y, int size, int s) { int a = x / size, b = y / size; float u = x % size / (float)size, v = y % size / (float)size; return Mathf.Lerp(Mathf.Lerp(N(a, b, s), N(a + 1, b, s), u), Mathf.Lerp(N(a, b + 1, s), N(a + 1, b + 1, s), u), v); }
    static Color Mix(uint a, uint b, float t) => Color.Lerp(Of(a), Of(b), Mathf.Clamp01(t));

    // a plate of the hull: its corners cut, light along the top, rust where the paint went, a rivet at each corner. `how`: another number, other stains
    public static void Plate(float x, float y, int w, int h, int how = 0, float shown = 1) => Lay(Made("plate", w, h, 0, how, (u, v) =>
    {
        int cut = 3, a = Mathf.Min(u, w - 1 - u), b = Mathf.Min(v, h - 1 - v); if (a + b < cut) return Color.clear; bool edge = a == 0 || b == 0 || a + b == cut; if (edge) return Of(0x0b0c10);
        bool lit = v == 1 || u == 1 && v < h - 2 || a + b == cut + 1 && v < h / 2, low = v == h - 2 || u == w - 2 || a + b == cut + 1; int s = how * 17 + 3;
        float worn = Blot(u, v, 9, s) * .65f + Blot(u, v, 4, s + 1) * .35f, grain = N(u, v, s + 2); var c = Mix(0x2a2e35, 0x3a4048, worn * .9f + (grain - .5f) * .22f + (1 - v / (float)h) * .18f);
        if (worn > .64f) c = Color.Lerp(c, Mix(0x5a3220, 0x8a4c2a, grain), Mathf.Clamp01((worn - .64f) * 6)); if (grain > .985f) c = Of(0x59616b); if (lit) c = Color.Lerp(c, Of(0x8d97a0), worn > .64f ? .25f : .55f); else if (low) c = Color.Lerp(c, Of(0x101216), .6f);
        int ru = Mathf.Min(Mathf.Abs(u - 4), Mathf.Abs(u - (w - 5))), rv = Mathf.Min(Mathf.Abs(v - 4), Mathf.Abs(v - (h - 5))); if (w > 24 && h > 24 && ru <= 1 && rv <= 1 && ru + rv < 2) c = ru + rv == 0 ? Of(0xa0a8ae) : Of(0x15181c); c.a = .96f; return c;
    }), x, y, w, h, new Color(1, 1, 1, shown));

    // a well let into the plate. `bed`: what colour is at its bottom; `how`: 0 as it is, 1 in his hands, 2 under the pointer, 3 what is dragged can go there
    public static void Well(float x, float y, int w, int h, uint bed = 0, int how = 0) => Lay(Made("well", w, h, bed, how, (u, v) =>
    {
        int a = Mathf.Min(u, w - 1 - u), b = Mathf.Min(v, h - 1 - v); if (a + b < 1) return Of(0x14161b); uint rim = how == 1 ? 0xffb03a : how == 2 ? 0x9aa2a8u : how == 3 ? 0x8fe388u : 0; int arm = Mathf.Max(3, w / 4);
        if (a == 0 || b == 0) { if (rim != 0 && (how == 3 || how == 2 || u < arm || u >= w - arm) && (how == 3 || how == 2 || v < arm || v >= h - arm)) return Of(rim); return v == h - 1 || u == w - 1 && v > 1 ? Of(0x555d66) : Of(0x0c0e12); }
        float deep = v / (float)h; var c = bed == 0 ? Mix(0x08090d, 0x171b22, deep) : Color.Lerp(Color.Lerp(Color.black, Of(bed), .55f), Of(bed), deep); if (how == 1) c = Color.Lerp(c, Of(0x7a4a14), .34f * deep); if (v % 3 == 2) c = Color.Lerp(c, Color.black, .14f); if (v == 1) c = Color.Lerp(c, Color.black, .5f); return c;
    }), x, y, w, h, Color.white);

    // a tube of cells: those that are lit, the one that is half gone, and in white what has just been lost. `cell`: how wide each is, with the dark between them
    public static void Tube(float x, float y, int w, int h, float share, uint hue, int cell = 4, float lost = 0, float glow = 1)
    {
        Lay(Made("tube", w, h, 0, 0, (u, v) => { bool edge = u == 0 || v == 0 || u == w - 1 || v == h - 1; if (edge) return (u == 0 || u == w - 1) && (v == 0 || v == h - 1) ? Color.clear : v == h - 1 ? Of(0x4a525b) : Of(0x07080b); return (u - 1) % cell == cell - 1 ? Of(0x07080b) : Mix(0x10131a, 0x1a1e27, v / (float)h); }), x, y, w, h, Color.white);
        int full = w - 2, on = Mathf.Clamp(Mathf.CeilToInt(full * Mathf.Clamp01(share) - .001f), share > 0 ? 1 : 0, full), was = Mathf.Clamp(Mathf.CeilToInt(full * Mathf.Clamp01(lost)), 0, full); Color Lit(int u, int v, uint c) { if (u % cell == cell - 1) return Color.clear; float t = (v + .5f) / (h - 2); return Color.Lerp(Color.Lerp(Of(c), Color.white, t < .34f ? .42f : 0), Color.black, t > .67f ? .34f : 0); }
        if (was > on) { var t = Made("cells", full, h - 2, 0xf4e6d0, cell, (u, v) => Lit(u, v, 0xf4e6d0)); Part(t, x + 1 + on, y + 1, on, was - on, h - 2, new Color(1, 1, 1, .75f)); } if (on > 0) Part(Made("cells", full, h - 2, hue, cell, (u, v) => Lit(u, v, hue)), x + 1, y + 1, 0, on, h - 2, new Color(glow, glow, glow));
    }
    static void Part(Texture2D t, float x, float y, int from, int w, int h, Color c) { var keep = GUI.matrix; GUI.matrix = Matrix4x4.identity; GUI.color = c; GUI.DrawPart(new Rect(Mathf.Round(x) * T, Mathf.Round(y) * T, w * T, h * T), t, from, 0, w, h); GUI.color = Color.white; GUI.matrix = keep; }
    public static void Fill(float x, float y, float w, float h, Color c) => Lay(Made("dot", 1, 1, 0, 0, (_, _) => Color.white), x, y, w, h, c);

    // a lamp of two dots by two, and its halo; and a figure drawn in dots, as those of Toolbar.Icon
    public static void Lamp(float x, float y, uint hue, float lit) { Fill(x - 1, y - 1, 4, 4, new Color(0, 0, 0, .7f)); var c = Of(hue); Fill(x, y, 2, 2, Color.Lerp(Color.Lerp(c, Color.black, .75f), Color.Lerp(c, Color.white, .3f), lit)); }
    static readonly Dictionary<string, Texture2D> figures = new Dictionary<string, Texture2D>();
    public static void Figure(string drawing, float x, float y, Color c) { if (!figures.TryGetValue(drawing, out var t)) figures[drawing] = t = Toolbar.Icon(drawing); Lay(t, x + 1, y + 1, t.width, t.height, new Color(0, 0, 0, .75f)); Lay(t, x, y, t.width, t.height, c); }
    // any picture, a dot of it to a dot, its middle there
    public static void Picture(Texture2D t, float x, float y, float shown = 1) => Lay(t, x - t.width / 2, y - t.height / 2, t.width, t.height, new Color(1, 1, 1, shown));

    // ---- the letters: five points by nine, and three over them for the accents; only large ones. And small figures, three by five
    const string Letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789.,:;!?-–—_+=/'\"()*#%&·▸ÁÉÍÓÚÑÜ¿¡×−°∞", Points = @"000>AAAOAAAA000NAAANAAAN000>A@@@@@A>000NAAAAAAAN000O@@@N@@@O000O@@@N@@@@000>A@@GAAA>000AAAAOAAAA000>4444444>000722222BB<000AABDHDBAA000@@@@@@@@O000AKEEAAAAA000AAIIECCAA000>AAAAAAA>000NAAAN@@@@000>AAAAAEB=000NAAANDBAA000>A@@>11A>000O44444444000AAAAAAAA>000AAAAAA::4000AAAAAEEKA000AA::4::AA000AAA:44444000O11248@@O000>AACEIAA>0004<D44444O000>A11248@O000>A11611A>000266::BO22000O@@N111A>000>A@@NAAA>000O11224444000>AAA>AAA>000>AAA?11A>000000000004000000000048000004000400000004000448000444444004000>A11244040000000>00000000000O00000000000O000000000000000O0000044O4400000000O0O0000001122488@@000440000000000::000000000024888884200084222224800004E>E40000000:O:::O:0000II22488CC000<BB<8EBB=0000000400000000@HLNLH@0240>AAAOAAAA240O@@@N@@@O240>4444444>240>AAAAAAA>240AAAAAAAA>=F0AAIIECCAA:00AAAAAAAA>0004044211A>00040044444400000A:4:A000000000>0000000<B<000000000000:E:000"; const int Rows = 12; static Texture2D type; static readonly Dictionary<char, int> place = new Dictionary<char, int>();
    static Texture2D Type()
    {
        if (type != null) return type; type = new Texture2D(Letters.Length * 6, Rows) { filterMode = FilterMode.Point }; for (int k = 0; k < Letters.Length; k++) { place[Letters[k]] = k; for (int r = 0; r < Rows; r++) { int bits = Points[k * Rows + r] - 48; for (int u = 0; u < 5; u++) type.SetPixel(k * 6 + u, Rows - 1 - r, (bits >> (4 - u) & 1) != 0 ? Color.white : Color.clear); } } type.Apply(); return type;
    }
    public static int Width(string text) => Lang.Of(text).Length * 6 - 1;
    // `right`: it ends there instead. y: the top of the letters, not of their accents
    public static void Say(string text, float x, float y, Color c, bool right = false) => Said(Lang.Of(text).ToUpperInvariant(), x, y, c, right);
    static void Said(string s, float x, float y, Color c, bool right)
    {
        var t = Type(); if (right) x -= s.Length * 6 - 1; x = Mathf.Round(x); y = Mathf.Round(y) - 3; var keep = GUI.matrix; GUI.matrix = Matrix4x4.identity;
        for (int pass = 0; pass < 2; pass++) { GUI.color = pass == 0 ? new Color(0, 0, 0, .8f * c.a) : c; for (int i = 0; i < s.Length; i++) if (s[i] != ' ' && place.TryGetValue(s[i], out int k)) GUI.DrawPart(new Rect((x + i * 6 + 1 - pass) * T, (y + 1 - pass) * T, 5 * T, Rows * T), t, k * 6, 0, 5, Rows); }
        GUI.color = Color.white; GUI.matrix = keep;
    }
    public static bool Has(char c) { Type(); return c == ' ' || place.ContainsKey(char.ToUpperInvariant(c)); }      // for the self-test
    // three by five, a number of eight for each row
    static readonly string[] Tiny = { "75557", "26227", "71747", "71717", "55711", "74717", "74757", "71122", "75757", "75717", "51245" }; static Texture2D tiny;
    public static void Number(int n, float x, float y, Color c, bool right = false, bool share = false)
    {
        if (tiny == null) { tiny = new Texture2D(33, 5) { filterMode = FilterMode.Point }; for (int k = 0; k < 11; k++) for (int r = 0; r < 5; r++) for (int u = 0; u < 3; u++) tiny.SetPixel(k * 3 + u, 4 - r, (Tiny[k][r] - 48 >> (2 - u) & 1) != 0 ? Color.white : Color.clear); tiny.Apply(); }
        string s = Mathf.Max(0, n) + (share ? ":" : "");      // (the sign of a share comes after the nine)
        if (right) x -= s.Length * 4 - 1; x = Mathf.Round(x); y = Mathf.Round(y); var keep = GUI.matrix; GUI.matrix = Matrix4x4.identity; for (int pass = 0; pass < 2; pass++) { GUI.color = pass == 0 ? new Color(0, 0, 0, .85f) : c; for (int i = 0; i < s.Length; i++) GUI.DrawPart(new Rect((x + i * 4 + 1 - pass) * T, (y + 1 - pass) * T, 3 * T, 5 * T), tiny, (s[i] - '0') * 3, 0, 3, 5); } GUI.color = Color.white; GUI.matrix = keep;
    }
}
