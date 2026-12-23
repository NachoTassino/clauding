using System;
using System.Collections.Generic;
using Core;
using UnityEngine;

// The bar along the top of the room: a swatch for every material in the table, by category, and the tools. It draws itself and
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

    public const float Tall = 58;
    const float Side = 32, Gap = 5;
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
        float start = end;
        for (int i = 1; i < Core.Material.All.Length; i++)
        {
            var mat = (Mat)i;
            if (mat == Mat.Actor || !belongs(Core.Material.All[i].kind)) continue;
            var button = Add(Swatch(i), tip(mat), () => choose(mat), Side);
            button.mat = mat; button.lit = () => chosen(mat);
        }
        end = Mathf.Max(end + 10, start + name.Length * 7 + 12);          // never narrower than its name
    }

    // room before the next group: never narrower than the name of this one
    public void Space() => end = Mathf.Max(end + 10, labels[labels.Count - 1].x + labels[labels.Count - 1].text.Length * 7 + 12);
    public void Label(string text) => labels.Add((end, text));

    public Button Add(Texture2D icon, string tip, Action left, float wide = Side)
    {
        var button = new Button { place = new Rect(end, 17, wide, Side), icon = icon, tip = tip, left = left };
        buttons.Add(button);
        end += wide + Gap;
        return button;
    }

    // it shrinks with the window rather than run out of it
    public float Scale => Mathf.Min(1, Screen.width / (end + 5));
    public bool Covers(Vector2 at) => at.y < Tall * Scale;          // `at` as the GUI has it: from the top left
    public Button Under(Vector2 at) => buttons.Find(b => b.place.Contains(at / Scale));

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
            Mat.Magnet => far > 2.8f && far < 6.8f && y < 14,
            _ => random.Next(16) > y - 2 && Mathf.Abs(x - 8) < 8 - y / 3
        };
    }

    // an icon from a drawing of 12 x 12: '#' light, '+' its shade, 'o' wood, anything else clear
    public static Texture2D Icon(string drawing)
    {
        var rows = drawing.Split('/');
        var picture = new Texture2D(rows[0].Length, rows.Length, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x < rows[y].Length; x++)
            {
                char c = rows[rows.Length - 1 - y][x];
                picture.SetPixel(x, y, c == '#' ? new Color(.93f, .92f, .9f) : c == '+' ? new Color(.55f, .56f, .62f) : c == 'o' ? new Color(.64f, .42f, .21f) : Color.clear);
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

    // The weapons he carries, under the bar at the left: the four of them, and of the one in his hands its energy, its slots with the
    // one that goes next, how much is left of its recharge, and its numbers
    readonly Dictionary<string, Texture2D> pictures = new Dictionary<string, Texture2D>();
    public void Arms(Core.Weapon[] arms, int held, string[] drawings)
    {
        Styles();
        Texture2D Picture(string drawing) => pictures.TryGetValue(drawing, out var p) ? p : pictures[drawing] = Icon(drawing);
        var keep = GUI.matrix; GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1));
        var line = new Color(.33f, .33f, .4f); var ground = new Color(.10f, .10f, .13f, .92f); var faint = new Color(.62f, .63f, .7f);
        float x = 14, y = Tall + 14; const float wide = 262;
        for (int i = 0; i < arms.Length; i++)
        {
            var tile = new Rect(x + i * 66, y, 64, 40);
            Box(new Rect(tile.x - 1, tile.y - 1, tile.width + 2, tile.height + 2), i == held ? new Color(1, .78f, .25f) : line); Box(tile, ground);
            GUI.DrawTexture(new Rect(tile.x + 20, tile.y + 1, 36, 36), Picture(drawings[Array.IndexOf(Core.WeaponType.All, arms[i].type)]));
            small.normal.textColor = i == held ? Color.white : faint; GUI.Label(new Rect(tile.x + 6, tile.y + 4, 12, 14), (i + 1).ToString(), small);
            Box(new Rect(tile.x, tile.yMax - 3, tile.width * arms[i].energy / arms[i].most, 3), new Color(.3f, .6f, .95f));
        }
        var w = arms[held]; y += 48;
        int rows = (w.slots.Length + 7) / 8; float tall = 122 + rows * 31;
        Box(new Rect(x - 1, y - 1, wide + 2, tall + 2), line); Box(new Rect(x, y, wide, tall), ground);
        big.normal.textColor = Color.white; big.alignment = TextAnchor.UpperLeft; GUI.Label(new Rect(x + 10, y + 6, wide, 18), w.type.name, big); big.alignment = TextAnchor.MiddleCenter;
        var gauge = new Rect(x + 10, y + 28, wide - 20, 16);
        Box(gauge, new Color(.05f, .05f, .07f)); Box(new Rect(gauge.x, gauge.y, gauge.width * w.energy / w.most, gauge.height), new Color(.22f, .42f, .8f));
        GUI.Label(gauge, "Energía " + Mathf.FloorToInt(w.energy) + " / " + w.most, big);
        for (int i = 0; i < w.slots.Length; i++)
        {
            var slot = new Rect(x + 11 + i % 8 * 30.4f, y + 51 + i / 8 * 31, 26, 26); bool goes = w.reload == 0 && i >= w.next && i < w.next + w.shots;
            Box(new Rect(slot.x - 1, slot.y - 1, 28, 28), goes ? new Color(1, .78f, .25f) : line); Box(slot, new Color(.05f, .05f, .07f));
            if (w.slots[i] == null) continue;
            GUI.color = w.reload > 0 || i < w.next ? new Color(1, 1, 1, .3f) : Color.white; GUI.DrawTexture(new Rect(slot.x + 1, slot.y + 1, 24, 24), Picture(Bolt)); GUI.color = Color.white;
        }
        y += 53 + rows * 31;
        // it fills as it recharges
        Box(new Rect(x + 10, y, wide - 20, 4), new Color(.05f, .05f, .07f)); Box(new Rect(x + 10, y, (wide - 20) * (1 - w.reload / (float)w.recharge), 4), new Color(.95f, .55f, .25f));
        small.normal.textColor = faint;
        GUI.Label(new Rect(x + 10, y + 10, 130, 60), "Carga  " + w.charge + "/s\nDisparo  " + (w.delay / 60f).ToString("0.00") + " s\nRecarga  " + (w.recharge / 60f).ToString("0.00") + " s\nRanuras  " + w.slots.Length, small);
        GUI.Label(new Rect(x + 136, y + 10, 130, 60), "Por disparo  " + w.shots + "\nDispersión  " + w.spread.ToString("0.0") + "°\nVelocidad  ×" + w.speed.ToString("0.00"), small);
        GUI.matrix = keep;
    }
    const string Bolt = "............/............/............/........##../......####../....######../..++####..../+++++#....../.+++......../............/............/............";

    void Styles()
    {
        small ??= new GUIStyle(GUI.skin.label) { fontSize = 11, padding = new RectOffset(), alignment = TextAnchor.UpperLeft, wordWrap = false };
        big ??= new GUIStyle(GUI.skin.label) { fontSize = 13, padding = new RectOffset(), alignment = TextAnchor.MiddleCenter, wordWrap = false };
    }

    // the life of an object, over it: `at` is the middle of its top, in pixels of the window; how fast it goes, over that
    public void Life(Vector2 at, float wide, float life, float pace)
    {
        Styles();
        var frame = new Rect(Mathf.Round(at.x - wide / 2), Mathf.Round(at.y - 10), wide, 5);
        Box(new Rect(frame.x - 1, frame.y - 1, frame.width + 2, frame.height + 2), new Color(.05f, .05f, .07f));
        Box(new Rect(frame.x, frame.y, frame.width * Mathf.Clamp01(life / 100), frame.height), life > 50 ? new Color(.35f, .8f, .4f) : life > 10 ? new Color(.95f, .7f, .2f) : new Color(.95f, .25f, .2f));
        big.normal.textColor = Color.white;
        GUI.Label(new Rect(at.x - 40, frame.y - 18, 80, 16), Mathf.CeilToInt(life).ToString(), big);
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
        Box(new Rect(0, 0, wide, Tall), new Color(.10f, .10f, .13f, .96f));
        Box(new Rect(0, Tall - 1, wide, 1), new Color(.33f, .33f, .4f));
        small.normal.textColor = new Color(.62f, .63f, .7f);
        foreach (var (x, text) in labels) GUI.Label(new Rect(x, 2, 200, 14), text, small);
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

        var over = Under(mouse);
        foreach (var b in buttons)
        {
            bool lit = b.lit != null && b.lit(), dim = b.dim != null && b.dim();
            var frame = new Rect(b.place.x - 2, b.place.y - 2, b.place.width + 4, b.place.height + 4);
            Box(frame, lit ? new Color(1, .78f, .25f) : b == over ? new Color(.75f, .76f, .82f) : new Color(.24f, .24f, .3f));
            if (b.mat == Mat.Air) Box(b.place, new Color(.16f, .16f, .2f));
            GUI.color = dim ? new Color(1, 1, 1, .35f) : Color.white;
            var picture = b.mat != Mat.Air ? b.place : new Rect(b.place.x + 4, b.place.y + 4, 24, 24);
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
            // the name floats under the pointer, inside the window
            var size = big.CalcSize(new GUIContent(over.tip));
            var at = mouse / Scale;
            var tag = new Rect(Mathf.Clamp(at.x - size.x / 2 - 8, 2, wide - size.x - 18), Tall + 6, size.x + 16, size.y + 8);
            Box(new Rect(tag.x - 1, tag.y - 1, tag.width + 2, tag.height + 2), new Color(.75f, .76f, .82f));
            Box(tag, new Color(.08f, .08f, .1f));
            big.normal.textColor = Color.white;
            GUI.Label(tag, over.tip, big);
        }
        GUI.matrix = keep;
    }
}
