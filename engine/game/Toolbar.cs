using System;
using System.Collections.Generic;
using Core;
using Engine;

// The bar along the top of the room: a tab for each kind of thing there is to put in it, that opens a panel with all of that kind, and the tools; what is under
// the pointer in the panel is told about beside it. And low in the middle, ten places at hand, by number. Or, `low`, a short bar of buttons in that same place. It draws
// itself and says which button a point is on; what a button does belongs to App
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
        public int tab = -1, quick = -1;        // the panel it is in, and its number if it is one of those at hand
        public object thing;                    // what it puts in the room: it can be kept at hand
        public Func<List<(string what, string is_)>> facts; public string about, title;      // what is told of it
    }
    class Tab { public string name; public Rect panel; public List<(Vector2 at, string text)> heads = new List<(Vector2, string)>(); public float x = Edge, y = 14; public int n; }
    readonly List<Tab> tabs = new List<Tab>(); int making = -1; public int open = -1;      // the one its buttons go to now, and the one that is open
    public readonly object[] quick = new object[10];
    const float Broad = 1400, Edge = 12, Box_ = 38, Pace = 44; const int Across = 15;      // the width it is laid out for

    float Tall => low ? 58 : 46;
    const float Side = 32, Gap = 5;
    public readonly List<Button> buttons = new List<Button>();
    readonly List<(float x, string text)> labels = new List<(float x, string text)>();
    float end = 10;
    readonly Texture2D white;
    GUIStyle small, big;

    public Toolbar() { white = new Texture2D(1, 1); white.SetPixel(0, 0, Color.white); white.Apply(); }

    // a new tab, and what follows goes in it; its key, for whoever looks
    public Button Open(string name, string key, string icon)
    {
        int n = tabs.Count; making = -1; tabs.Add(new Tab { name = name, panel = new Rect(6, Tall + 6, Edge * 2 + Across * Pace - 6, 40) });
        var b = new Button { place = new Rect(8 + n * 107, 6, 102, 34), icon = Icon(icon), tip = name + "  (" + key + ")", left = () => open = open == n ? -1 : n, lit = () => open == n, caption = () => name }; buttons.Add(b); making = n; return b;
    }
    public void Close() => making = -1;
    public IEnumerable<string> Heads { get { foreach (var t in tabs) foreach (var (_, text) in t.heads) yield return text; } }
    public void Head(string text) { var t = tabs[making]; if (t.n > 0) { t.y += Pace; t.n = 0; } t.heads.Add((new Vector2(t.x, t.y), text)); t.y += 20; Grow(t); }
    void Grow(Tab t) => t.panel.height = t.y + Pace + 10;
    Button Put(Button b, float wide = Box_)
    {
        var t = tabs[making]; int takes = Mathf.CeilToInt((wide - Box_) / Pace) + 1; if (t.n + takes > Across) { t.y += Pace; t.n = 0; } b.tab = making; b.place = new Rect(t.panel.x + t.x + t.n * Pace, t.panel.y + t.y, Box_ + (takes - 1) * Pace, Box_); t.n += takes; Grow(t); buttons.Add(b); return b;
    }
    // a button of what can be put in the room
    public Button Thing(object thing, Texture2D icon, string tip, Action left, Func<bool> lit, string title, string about, Func<List<(string, string)>> facts) => Put(new Button { icon = icon, tip = tip, left = left, lit = lit, thing = thing, mat = thing is Mat m ? m : Mat.Air, title = title, about = about, facts = facts });

    // every material of one category; new rows of the table show up by themselves
    public void Category(Func<Kind, bool> belongs, Func<Mat, string> tip, Action<Mat> choose, Func<Mat, bool> chosen, Func<Mat, List<(string, string)>> facts)
    {
        for (int i = 1; i < Core.Material.All.Length; i++) { var mat = (Mat)i; if (mat == Mat.Actor || !belongs(Core.Material.All[i].kind)) continue; Thing(mat, Swatch(i), tip(mat), () => choose(mat), () => chosen(mat), tip(mat), null, () => facts(mat)); }
    }

    // the ten at hand, low in the middle
    public void Hand(params object[] things)
    {
        making = -1; for (int i = 0; i < 10; i++) { int k = i; quick[i] = i < things.Length ? things[i] : null; Button Of() => buttons.Find(b => b.thing != null && b.quick < 0 && b.thing.Equals(quick[k])); buttons.Add(new Button { quick = i, left = () => Of()?.left(), lit = () => Of()?.lit() ?? false, tip = "" }); }
    }
    public Button At(int k) => buttons.Find(b => b.thing != null && b.quick < 0 && b.thing.Equals(quick[k]));
    // a number is pressed: over something of a panel, that is kept there; anywhere else, what is there is taken
    public void Number(int k, Vector2 mouse) { var b = Under(mouse); if (b?.thing != null && b.quick < 0) { for (int i = 0; i < 10; i++) if (b.thing.Equals(quick[i])) quick[i] = quick[k]; quick[k] = b.thing; } else At(k)?.left(); }

    // room before the next group: never narrower than the name of this one
    public void Space() => end = Mathf.Max(end + 10, labels.Count == 0 ? 0 : labels[labels.Count - 1].x + labels[labels.Count - 1].text.Length * 7 + 12);
    public void Label(string text) => labels.Add((end, text));

    public Button Add(Texture2D icon, string tip, Action left, float wide = Side)
    {
        if (making >= 0) return Put(new Button { icon = icon, tip = tip, left = left }, wide);
        var button = new Button { place = new Rect(low ? end : Broad - rest, low ? 17 : 7, wide, Side), icon = icon, tip = tip, left = left }; if (!low) rest -= wide + Gap;
        buttons.Add(button);
        end += wide + Gap;
        return button;
    }

    // it shrinks with the window rather than run out of it
    public float Scale => low ? Mathf.Clamp(Screen.width / Broad, .4f, 1.5f) : Mathf.Clamp(Screen.width / Broad, .3f, 1.5f);
    float rest = 0;                              // from the right end of the bar, where the next tool goes
    public void Right(float wide) => rest = wide;
    public bool low;
    Vector2 Origin => low ? new Vector2((Screen.width - end * Scale) / 2, Screen.height - (Tall + 22) * Scale) : Vector2.zero;
    Rect Quick(int k) => new Rect((Screen.width / Scale - 10 * 48) / 2 + k * 48, Screen.height / Scale - 78, 42, 42);
    Rect Place(Button b) => b.quick >= 0 ? Quick(b.quick) : b.place;
    bool Seen(Button b) => b.tab < 0 || b.tab == open;
    // `at` as the GUI has it: from the top left
    public bool bare;                                // nothing of it is there but the words along the bottom
    public bool Covers(Vector2 at)
    {
        if (bare) return false;
        if (low) return new Rect(Origin, new Vector2(end, Tall) * Scale).Contains(at); at /= Scale; return at.y < Tall || open >= 0 && tabs[open].panel.Contains(at) || buttons.Exists(b => b.quick >= 0) && at.x >= Quick(0).x - 4 && at.x < Quick(9).xMax + 4 && at.y >= Quick(0).y - 4 && at.y < Quick(0).yMax + 4;
    }
    public Vector2 Middle(Button b) => Origin + Place(b).center * Scale;      // for the self-test
    public void Show(Button b) { if (b.tab >= 0) open = b.tab; }
    public Button Under(Vector2 at) { if (bare) return null; at = (at - Origin) / Scale; Button on = null; foreach (var b in buttons) if (Seen(b) && Place(b).Contains(at)) on = b; return on; }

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
        var frame = new Rect(Screen.width / Scale - 214, Screen.height / Scale - 46 - row * 27, 200, 22); Styles();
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

    // a number of harm, its foot at the middle of `at`: figures of 4 x 6 dots, red, with a black one under each, all in one picture. `dot`: how large, in pixels of the window
    static readonly string[] Figures = { ".##.#..##..##..##..#.##.", "..#..##...#...#...#..###", ".##.#..#...#..#..#..####", "###....#.##....#...####.", "..##.#.##..#####...#...#", "#####...###....##..#.##.", ".##.#...#.#.##.##..#.##.", "####...#..#...#..#...#..", ".##.#..#.##.#..##..#.##.", ".##.#..##.##.#.#...#.##." };
    const int Wide = 4, High = 7; static Texture2D figures;
    static void Draw()
    {
        figures = new Texture2D(Wide * 10, High) { filterMode = FilterMode.Point }; bool On(int n, int x, int y) => y >= 0 && y < High - 1 && Figures[n][y * Wide + x] == '#';
        for (int n = 0; n < 10; n++) for (int y = 0; y < High; y++) for (int x = 0; x < Wide; x++) figures.SetPixel(n * Wide + x, High - 1 - y, On(n, x, y) ? new Color32(208, 7, 7, 255) : On(n, x, y - 1) ? new Color32(7, 7, 7, 255) : default(Color32));
    }
    public void Harm(Vector2 at, int sum, int dot, float shown)
    {
        if (figures == null) Draw(); int many = 1; for (int k = sum; k >= 10; k /= 10) many++; float x = Mathf.Round(at.x - (many * (Wide + 1) - 1) * dot * .5f), y = Mathf.Round(at.y) - High * dot; GUI.color = new Color(1, 1, 1, shown);
        for (int k = many - 1; k >= 0; k--, sum /= 10) GUI.DrawPart(new Rect(x + k * (Wide + 1) * dot, y, Wide * dot, High * dot), figures, sum % 10 * Wide, 0, Wide, High); GUI.color = Color.white;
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

    static readonly Color Line = new Color(.3f, .31f, .39f), Ground = new Color(.06f, .06f, .085f, .94f), Cell = new Color(.14f, .14f, .185f), Gold = new Color(1, .78f, .25f), Light = new Color(.8f, .81f, .87f), Faint = new Color(.62f, .63f, .71f);
    void Frame(Rect r, Color edge, Color inside, float thick = 1) { Box(new Rect(r.x - thick, r.y - thick, r.width + 2 * thick, r.height + 2 * thick), edge); Box(r, inside); }
    GUIStyle plain; void Say(float x, float y, string what, Color colour, int size) { plain ??= new GUIStyle(GUI.skin.label) { padding = new RectOffset(), alignment = TextAnchor.UpperLeft, wordWrap = false }; plain.fontSize = size; plain.normal.textColor = colour; GUI.Label(new Rect(x, y, 900, 30), what, plain); }
    float Width(string what, int size) { plain ??= new GUIStyle(GUI.skin.label) { padding = new RectOffset(), alignment = TextAnchor.UpperLeft }; plain.fontSize = size; return plain.CalcSize(new GUIContent(what)).x; }

    void Show(Button b, Rect r, Button over)
    {
        bool lit = b.lit != null && b.lit(), dim = b.dim != null && b.dim(); Frame(r, lit ? Gold : b == over ? Light : Line, Cell, lit ? 2 : 1); GUI.color = dim ? new Color(1, 1, 1, .35f) : Color.white; var icon = b.quick >= 0 ? At(b.quick)?.icon : b.icon; bool said = b.caption != null;
        if (icon != null)
        {
            // (a material fills its place; of the rest, each keeps its shape)
            bool fills = b.mat != Mat.Air || b.quick >= 0 && quick[b.quick] is Mat; var to = said ? new Rect(r.x + 6, r.y + (r.height - 22) / 2, 22, 22) : fills ? r : new Rect(r.x + 3, r.y + 3, r.width - 6, r.height - 6);
            if (!fills) { float s = Mathf.Min(to.width / icon.width, to.height / icon.height); to = new Rect(to.center.x - icon.width * s / 2, to.center.y - icon.height * s / 2, icon.width * s, icon.height * s); } GUI.DrawTexture(to, icon);
        }
        GUI.color = Color.white; if (said) { big.normal.textColor = dim ? Faint : lit ? Gold : Color.white; GUI.Label(new Rect(r.x + 30, r.y, r.width - 32, r.height), b.caption(), big); }
        if (b.quick >= 0) { Box(new Rect(r.x, r.y, 13, 14), new Color(0, 0, 0, .7f)); Say(r.x + 3, r.y, ((b.quick + 1) % 10).ToString(), Light, 11); }
    }

    // `chosen`: what the brush leaves now, over the ten at hand
    // at the top left, under the tabs, or the weapons: how the game goes (see Meter)
    public void Panel(List<(string what, string is_, int bad)> rows)
    {
        if (rows.Count == 0) return; var keep = GUI.matrix; GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1)); float y = (low ? Screen.width * (124 / 1920f) / Scale : Tall) + 10; const float High = 17;
        Frame(new Rect(10, y, 176, rows.Count * High + 10), Line, new Color(.03f, .035f, .045f, .82f)); y += 5; foreach (var (what, is_, bad) in rows)
        {
            // (letter by letter: each new number would be another picture to make)
            Say(18, y, what, Faint, 13); if (!char.IsDigit(is_[0])) { Say(178 - Width(is_, 13), y, is_, Light, 13); y += High; continue; } float x = 178; for (int n = is_.Length - 1; n >= 0; n--) { string one = is_[n].ToString(); x -= is_[n] == ' ' ? 4 : Width(one, 13); if (one != " ") Say(x, y, one, bad == 0 ? Light : bad == 1 ? Gold : new Color(.95f, .35f, .3f), 13); } y += High;
        }
        GUI.matrix = keep;
    }

    public void Draw(Vector2 mouse, string status, string under, string chosen = null)
    {
        Styles(); var keep = GUI.matrix; GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1)); float wide = Screen.width / Scale, tall = Screen.height / Scale;
        // the hints go along the bottom, over the floor
        small.normal.textColor = new Color(.85f, .85f, .9f); GUI.Label(new Rect(14, tall - 18, wide, 14), status, small);
        if (under != null)
        {
            var name = big.CalcSize(new GUIContent(under)); var label = new Rect(14, tall - 46, name.x + 16, name.y + 8); Frame(label, Line, Ground); big.normal.textColor = Color.white; GUI.Label(label, under, big);
        }
        if (bare) { GUI.matrix = keep; return; }
        GUI.matrix = Matrix4x4.TRS(Origin, Quaternion.identity, new Vector3(Scale, Scale, 1)); var over = Under(mouse); var at = (mouse - Origin) / Scale;
        if (low)
        {
            Frame(new Rect(0, 0, end, Tall), Line, Ground); small.normal.textColor = Faint; foreach (var (x, text) in labels) GUI.Label(new Rect(x, 2, 220, 14), text, small); foreach (var b in buttons) Show(b, b.place, over);
        }
        else
        {
            Box(new Rect(0, 0, wide, Tall), Ground); Box(new Rect(0, Tall, wide, 1), Line);
            if (open >= 0)
            {
                var t = tabs[open]; Frame(t.panel, Line, Ground); foreach (var (h, text) in t.heads) Say(t.panel.x + h.x, t.panel.y + h.y, text, Faint, 13);
            }
            foreach (var b in buttons) if (Seen(b)) Show(b, Place(b), over);
            if (chosen != null && over?.quick is null or < 0) { float w = Width(chosen, 13); Say((wide - w) / 2, Quick(0).y - 22, chosen, Light, 13); }
        }
        var told = over != null && over.quick >= 0 ? At(over.quick) : over;
        if (told?.facts != null) { if (over.quick >= 0) Card(told, Mathf.Min(Place(over).x, wide - 330), Place(over).y - 12, true); else Card(told, tabs[open].panel.xMax + 10, tabs[open].panel.y, false); }
        else if (told != null && !string.IsNullOrEmpty(told.tip))
        {
            // the name floats under the pointer, or over a low bar, inside the window
            var size = big.CalcSize(new GUIContent(told.tip)); float left = Origin.x / Scale; var tag = new Rect(Mathf.Clamp(at.x - size.x / 2 - 8, 2 - left, wide - left - size.x - 18), low ? -size.y - 14 : Place(told).yMax + 8, size.x + 16, size.y + 8); Frame(tag, Light, Ground); big.normal.textColor = Color.white; GUI.Label(tag, told.tip, big);
        }
        GUI.matrix = keep;
    }

    // all there is to know of what is under the pointer
    void Card(Button b, float x, float y, bool up)
    {
        var facts = b.facts(); float wide = Mathf.Max(300, b.about == null ? 0 : Width(b.about, 13) + 28); foreach (var (what, is_) in facts) wide = Mathf.Max(wide, 150 + Width(is_, 14)); float tall = 74 + facts.Count * 21 + (b.about != null ? 22 : 0) + (up ? -16 : 4); if (up) y -= tall; var r = new Rect(x, y, wide, tall); Frame(r, Line, new Color(.045f, .045f, .065f, .97f));
        if (b.icon != null) { float s = b.mat != Mat.Air ? 44f / b.icon.width : Mathf.Min(44f / b.icon.width, 44f / b.icon.height); Frame(new Rect(r.x + 12, r.y + 12, 46, 46), Line, Cell); GUI.DrawTexture(new Rect(r.x + 35 - b.icon.width * s / 2, r.y + 35 - b.icon.height * s / 2, b.icon.width * s, b.icon.height * s), b.icon); }
        Say(r.x + 70, r.y + 14, b.title ?? b.tip, Color.white, 18); if (facts.Count > 0) Say(r.x + 70, r.y + 38, facts[0].is_, Gold, 14); float at = r.y + 68; if (b.about != null) { Say(r.x + 14, at, b.about, Light, 13); at += 22; }
        for (int i = 1; i < facts.Count; i++) { Say(r.x + 14, at, facts[i].what, Faint, 14); Say(r.x + 136, at, facts[i].is_, Color.white, 14); at += 21; } if (b.quick < 0 && !up) Say(r.x + 14, at + 2, "Del 1 al 0: dejarlo a mano", Faint, 12);
    }
}
