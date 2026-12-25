using System;
using System.Collections.Generic;
using Core;
using Engine;

// The bar along the top of the room, or a short one low in the middle: a swatch for every material in the table, by category, and the tools. It draws itself and
// says which button a point is on; what a button does belongs to App.
public class Toolbar
{
    public class Button
    {
        public Rect place;                      // on a bar 1000 wide; see Scale
        public Texture2D icon;
        public string tip;
        public Mat mat;                         // Air when it is a tool
        public Action left, right;
        public Func<bool> lit, dim;
        public Func<string> caption;
    }

    float Tall => low ? 58 : 81;
    const float Side = 32, Gap = 5, Small = 18, Near = 22; const int Rows = 3;      // (the materials, smaller and in rows: there are many. Near: from one to the next)
    public readonly List<Button> buttons = new List<Button>();
    readonly List<(float x, string text)> labels = new List<(float x, string text)>();
    float end = 10;
    readonly Texture2D white;
    GUIStyle small, big;

    public Toolbar() { white = new Texture2D(1, 1); white.SetPixel(0, 0, Color.white); white.Apply(); }

    // a row of every material of one category; new rows of the table show up by themselves
    public void Category(string name, Func<Kind, bool> belongs, Func<Mat, string> tip, Action<Mat> choose, Func<Mat, bool> chosen)
    {
        Label(name);
        float start = end; int n = 0;
        for (int i = 1; i < Core.Material.All.Length; i++)
        {
            var mat = (Mat)i;
            if (mat == Mat.Actor || !belongs(Core.Material.All[i].kind)) continue;
            buttons.Add(new Button { place = new Rect(start + n / Rows * Near, 15 + n % Rows * Near, Small, Small), icon = Swatch(i), tip = tip(mat), left = () => choose(mat), mat = mat, lit = () => chosen(mat) }); n++;
        }
        end = start + (n + Rows - 1) / Rows * Near; end = Mathf.Max(end + 10, start + name.Length * 7 + 12);          // never narrower than its name
    }

    // small ones in rows, as the materials are
    public void Many(string name, IReadOnlyList<(Texture2D icon, string tip, Action left, Func<bool> lit)> all)
    {
        Label(name); float start = end;
        for (int n = 0; n < all.Count; n++) buttons.Add(new Button { place = new Rect(start + n / Rows * Near, 15 + n % Rows * Near, Small, Small), icon = all[n].icon, tip = all[n].tip, left = all[n].left, lit = all[n].lit });
        end = Mathf.Max(start + (all.Count + Rows - 1) / Rows * Near + 10, start + name.Length * 7 + 12);
    }

    // room before the next group: never narrower than the name of this one
    public void Space() => end = Mathf.Max(end + 10, labels[labels.Count - 1].x + labels[labels.Count - 1].text.Length * 7 + 12);
    public void Label(string text) => labels.Add((end, text));

    public Button Add(Texture2D icon, string tip, Action left, float wide = Side)
    {
        var button = new Button { place = new Rect(end, low ? 17 : 30, wide, Side), icon = icon, tip = tip, left = left };
        buttons.Add(button);
        end += wide + Gap;
        return button;
    }

    // it shrinks with the window rather than run out of it
    public float Scale => Mathf.Min(1, Screen.width / (end + 5));
    public bool low;
    Vector2 Origin => low ? new Vector2((Screen.width - end * Scale) / 2, Screen.height - (Tall + 22) * Scale) : Vector2.zero;
    public bool Covers(Vector2 at) => low ? new Rect(Origin, new Vector2(end, Tall) * Scale).Contains(at) : at.y < Tall * Scale;          // `at` as the GUI has it: from the top left
    public Vector2 Middle(Button b) => Origin + b.place.center * Scale;      // for the self-test
    public Button Under(Vector2 at) => buttons.Find(b => b.place.Contains((at - Origin) / Scale));

    // a piece of the material as it looks in the room: gases and flames with air between
    static Texture2D Swatch(int mat)
    {
        const int n = 16;
        var picture = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        var kind = Core.Material.All[mat].kind;
        var random = new System.Random(mat);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                bool there = kind == Kind.Gas ? random.Next(100) < 45 : kind != Kind.Energy || Drawn((Mat)mat, x, y, random);
                picture.SetPixel(x, y, App.Colour((byte)(there ? mat : 0), Skin.Has(mat) ? Skin.At(mat, x + 40, y + 20) : (byte)random.Next(256)));
            }
        picture.Apply();
        return picture;
    }

    // each energy has its own figure: a flame, a bolt, a flake, a magnet
    static bool Drawn(Mat m, int x, int y, System.Random random)
    {
        float dx = x - 7.5f, dy = y - 7.5f, far = Mathf.Sqrt(dx * dx + Mathf.Min(0, dy + 1) * Mathf.Min(0, dy + 1));
        return m switch
        {
            Mat.Spark => y >= 7 ? Mathf.Abs(x - y * .8f + 1) < 2 && y < 15 || y == 7 && x > 3 && x < 12 : Mathf.Abs(x - y * .8f - 4) < 1.6f && y > 0,
            Mat.Frost => far < 9 && Mathf.Abs(dy) < 7.5f && (Mathf.Abs(dx) < 1 || Mathf.Abs(dy) < 1 || Mathf.Abs(Mathf.Abs(dx) - Mathf.Abs(dy)) < 1 && Mathf.Abs(dx) < 5.5f),
            Mat.Plasma => far < 3.2f || Mathf.Abs(Mathf.Sin(Mathf.Atan2(dy, dx) * 2.5f + far * .5f)) < .3f && far < 7.8f,
            Mat.Radiation => far < 1.7f || far > 2.9f && far < 7.6f && Mathf.Repeat(Mathf.Atan2(dy, dx) / Mathf.PI * 1.5f + .25f, 1) < .5f,
            Mat.Magnet => far > 2.8f && far < 6.8f && y < 14,
            _ => random.Next(16) > y - 2 && Mathf.Abs(x - 8) < 8 - y / 3
        };
    }

    // an icon from a drawing of 12 x 12: '#' light, '+' its shade, anything else clear
    public static Texture2D Icon(string drawing)
    {
        var rows = drawing.Split('/');
        var picture = new Texture2D(rows[0].Length, rows.Length, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x < rows[y].Length; x++)
            {
                char c = rows[rows.Length - 1 - y][x];
                picture.SetPixel(x, y, c == '#' ? new Color(.93f, .92f, .9f) : c == '+' ? new Color(.55f, .56f, .62f) : Color.clear);
            }
        picture.Apply();
        return picture;
    }

    void Box(Rect at, Color colour) { GUI.color = colour; GUI.DrawTexture(at, white); GUI.color = Color.white; }

    // the player's health and fuel, at the bottom right, one over the other; from the colour of empty to that of full
    public void Gauge(int row, float share, string text, Color empty, Color full)
    {
        var keep = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1));
        var frame = new Rect(Screen.width / Scale - 214, Screen.height / Scale - 46 - row * 27, 200, 22);
        Box(new Rect(frame.x - 1, frame.y - 1, frame.width + 2, frame.height + 2), new Color(.75f, .76f, .82f));
        Box(frame, new Color(.08f, .08f, .1f));
        Box(new Rect(frame.x, frame.y, frame.width * share, frame.height), Color.Lerp(empty, full, share));
        big.normal.textColor = Color.white;
        GUI.Label(frame, text, big);
        GUI.matrix = keep;
    }

    // a grid over the room, whose bottom left corner is at (x, bottom): a faint line every ten cells and a clear one every fifty
    public void Grid(float x, float bottom, int scale, int w, int h)
    {
        for (int c = 10; c < w; c += 10) Box(new Rect(x + c * scale, bottom - h * scale, 1, h * scale), new Color(1, 1, 1, c % 50 == 0 ? .34f : .13f));
        for (int c = 10; c < h; c += 10) Box(new Rect(x, bottom - c * scale, w * scale, 1), new Color(1, 1, 1, c % 50 == 0 ? .34f : .13f));
    }

    // a name over something in the room; in the small view, shorter ones would not be read either: only the first words
    public void Sign(Vector2 at, string text, bool large)
    {
        Styles();
        var style = large ? big : small; var size = style.CalcSize(new GUIContent(text));
        if (at.x + size.x < 0 || at.x - size.x > Screen.width) return;
        var tag = new Rect(Mathf.Round(at.x - size.x / 2), Mathf.Round(at.y - size.y / 2), size.x + 2, size.y);
        style.normal.textColor = new Color(0, 0, 0, .8f); GUI.Label(new Rect(tag.x + 1, tag.y + 1, tag.width, tag.height), text, style);
        style.normal.textColor = new Color(.78f, .8f, .88f); GUI.Label(tag, text, style);
    }

    // what the ruler measures: a thin frame round it, and its size beside `at`, inside the window
    public void Measure(Rect round, Vector2 at, string text)
    {
        Styles();
        var line = new Color(1, .85f, .3f);
        Box(new Rect(round.x - 1, round.y - 1, round.width + 2, 1), line); Box(new Rect(round.x - 1, round.yMax, round.width + 2, 1), line);
        Box(new Rect(round.x - 1, round.y, 1, round.height), line); Box(new Rect(round.xMax, round.y, 1, round.height), line);
        var size = big.CalcSize(new GUIContent(text));
        var tag = new Rect(Mathf.Clamp(at.x + 16, 2, Screen.width - size.x - 18), Mathf.Clamp(at.y - size.y - 20, Tall * Scale + 4, Screen.height - size.y - 10), size.x + 16, size.y + 8);
        Box(new Rect(tag.x - 1, tag.y - 1, tag.width + 2, tag.height + 2), line);
        Box(tag, new Color(.08f, .08f, .1f));
        big.normal.textColor = Color.white;
        GUI.Label(tag, text, big);
    }

    void Styles()
    {
        small ??= new GUIStyle(GUI.skin.label) { fontSize = 11, padding = new RectOffset(), alignment = TextAnchor.UpperLeft, wordWrap = false };
        big ??= new GUIStyle(GUI.skin.label) { fontSize = 13, padding = new RectOffset(), alignment = TextAnchor.MiddleCenter, wordWrap = false };
    }

    // a number of harm, its foot at the middle of `at`
    GUIStyle harm;
    public void Harm(Vector2 at, string text, float size, float shown)
    {
        harm ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.LowerCenter, fontStyle = FontStyle.Bold, wordWrap = false, padding = new RectOffset() };
        harm.fontSize = Mathf.RoundToInt(size);
        var r = new Rect(Mathf.Round(at.x) - 100, Mathf.Round(at.y) - 60, 200, 60);
        harm.normal.textColor = new Color(.08f, .03f, .03f, shown);
        foreach (var (u, v) in new[] { (-2, 0), (2, 0), (0, -2), (0, 2) }) GUI.Label(new Rect(r.x + u, r.y + v, r.width, r.height), text, harm);
        harm.normal.textColor = new Color(1, .86f, .42f, shown); GUI.Label(r, text, harm);
    }

    // the life of an object, over it: `at` is the middle of its top, in pixels of the window; how fast it goes, over that
    public void Life(Vector2 at, float wide, int life, float pace)
    {
        Styles();
        var frame = new Rect(Mathf.Round(at.x - wide / 2), Mathf.Round(at.y - 10), wide, 5);
        Box(new Rect(frame.x - 1, frame.y - 1, frame.width + 2, frame.height + 2), new Color(.05f, .05f, .07f));
        Box(new Rect(frame.x, frame.y, frame.width * Mathf.Clamp01(life / 100f), frame.height), life > 50 ? new Color(.35f, .8f, .4f) : life > 10 ? new Color(.95f, .7f, .2f) : new Color(.95f, .25f, .2f));
        big.normal.textColor = Color.white;
        GUI.Label(new Rect(at.x - 40, frame.y - 18, 80, 16), life.ToString(), big);
        if (pace < .5f) return;
        big.normal.textColor = new Color(1, .6f, .45f);
        GUI.Label(new Rect(at.x - 40, frame.y - 32, 80, 16), "-" + pace.ToString("0") + "/s", big);
    }

    public void Draw(Vector2 mouse, string status, string under)
    {
        Styles();
        var keep = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1));
        float wide = Screen.width / Scale;
        // the hints go along the bottom, over the floor
        small.normal.textColor = new Color(.85f, .85f, .9f);
        GUI.Label(new Rect(14, Screen.height / Scale - 18, wide, 14), status, small);

        if (under != null)
        {
            // bottom left, over the hints
            var name = big.CalcSize(new GUIContent(under));
            var label = new Rect(14, Screen.height / Scale - 46, name.x + 16, name.y + 8);
            Box(new Rect(label.x - 1, label.y - 1, label.width + 2, label.height + 2), new Color(.75f, .76f, .82f));
            Box(label, new Color(.08f, .08f, .1f));
            big.normal.textColor = Color.white;
            GUI.Label(label, under, big);
        }

        GUI.matrix = Matrix4x4.TRS(Origin, Quaternion.identity, new Vector3(Scale, Scale, 1));
        Box(new Rect(0, 0, low ? end : wide, Tall), new Color(.10f, .10f, .13f, .96f));
        Box(new Rect(0, low ? 0 : Tall - 1, low ? end : wide, 1), new Color(.33f, .33f, .4f));
        small.normal.textColor = new Color(.62f, .63f, .7f);
        foreach (var (x, text) in labels) GUI.Label(new Rect(x, 2, 220, 14), text, small);
        var over = Under(mouse);
        foreach (var b in buttons)
        {
            bool lit = b.lit != null && b.lit(), dim = b.dim != null && b.dim();
            var frame = new Rect(b.place.x - 2, b.place.y - 2, b.place.width + 4, b.place.height + 4);
            Box(frame, lit ? new Color(1, .78f, .25f) : b == over ? new Color(.75f, .76f, .82f) : new Color(.24f, .24f, .3f));
            if (b.mat == Mat.Air) Box(b.place, new Color(.16f, .16f, .2f));
            GUI.color = dim ? new Color(1, 1, 1, .35f) : Color.white;
            var picture = b.mat != Mat.Air || b.place.width == Small ? b.place : new Rect(b.place.x + 4, b.place.y + 4, 24, 24);
            if (b.icon != null) GUI.DrawTexture(picture, b.icon);
            if (b.caption != null)
            {
                big.normal.textColor = Color.white;
                GUI.Label(new Rect(b.place.x + 30, b.place.y, b.place.width - 32, b.place.height), b.caption(), big);
            }
            GUI.color = Color.white;
        }
        if (over != null)
        {
            // the name floats under the pointer, or over a low bar, inside the window
            var size = big.CalcSize(new GUIContent(over.tip));
            var at = (mouse - Origin) / Scale; float left = Origin.x / Scale;
            var tag = new Rect(Mathf.Clamp(at.x - size.x / 2 - 8, 2 - left, wide - left - size.x - 18), low ? -size.y - 14 : Tall + 6, size.x + 16, size.y + 8);
            Box(new Rect(tag.x - 1, tag.y - 1, tag.width + 2, tag.height + 2), new Color(.75f, .76f, .82f));
            Box(tag, new Color(.08f, .08f, .1f));
            big.normal.textColor = Color.white;
            GUI.Label(tag, over.tip, big);
        }
        GUI.matrix = keep;
    }
}
