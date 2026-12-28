using System.Collections.Generic;
using Core;
using Engine;

// The ready-made objects: each has a look of its own, drawn cell by cell, over a material there already is. What they
// weigh, how they burn, float or break is the material's; some also have a life and hold something, see Barrels. A new one is a row of `All`, and its button shows up by itself.
public partial class Prop
{
    public string name;
    public Mat mat;
    public string[] looks;                    // the drawings to pick from: rows from the top, joined by '/'; '.' is nothing
    public int life;                        // 0 when it has none: then it is only a look
    public bool still;                        // it stays where it is put, and nothing breaks it: something to shoot at
    public Item item;                         // what it is in his pack, if he can take it
    public Mat holds; public float full;      // what is inside, and how many cells of it
    public Mat energy;                        // and what comes out with it when it goes off
    public string kind; public byte sheet; Color32[] own;      // drawn from pictures (see Decor), with colours of its own: which picture, and which of the sheets of colours
    public Color spark = new Color(1, .78f, .25f), dying = new Color(.8f, .22f, .05f);      // the sparks it throws before: at first, and as they go out

    // the paints of the drawings
    static readonly (char key, uint colour)[] Paints =
    {
        ('0', 0x0f0a07), ('1', 0x261a11), ('2', 0x3a2a1c), ('3', 0x4b3727), ('4', 0x5e4733), ('5', 0x745b43),      // wood, dark to light
        ('a', 0x181b1e), ('b', 0x33383c), ('c', 0x52595d), ('d', 0x7f8786),                                         // iron
        ('r', 0x3b1510), ('R', 0x64271c), ('w', 0x8f8875),                                                         // paint
        ('m', 0x240b08), ('o', 0x8a4531), ('k', 0x0b0c0d), ('y', 0x5c4513), ('Y', 0x86682a), ('g', 0x24292d), ('h', 0x42494e),      // more of it, and steel
        ('6', 0x6f9da2), ('7', 0x3f7780), ('8', 0x214d58), ('9', 0x122e38), ('v', 0x9dbdbd),                       // cold
        ('p', 0x959b45), ('q', 0x6d6a1d), ('t', 0x474613), ('u', 0x1e200b),                                         // acid behind glass
        ('A', 0x17171a), ('B', 0x303033), ('C', 0x4e4d4c),                                                          // stone. (No more fit: the palette has 256)
    };
    // eight shades of each, a breath apart: what a cell of a drawing holds as its tone
    public static readonly Color32[] Palette = new Color32[256];
    public static readonly byte Soot = (byte)(System.Array.FindIndex(Paints, p => p.key == 'k') * 8);

    public static readonly Prop[] All =
    {
        new Prop { name = "Caja", mat = Mat.Wood, looks = new[]
            {
                // the classic, with a brace
                "55555555555555555555/5a5553444444444555a1/54422222222222222441/11111111110000054111/54222222222211543441/" +
                "54222222222215430441/55222222222154302431/55200000001543000431/55233334415430333431/54233333154303334431/" +
                "54233331543033333431/54233315430444422431/54200154300000000431/54221543022222222431/54215430133322222431/" +
                "54254302211111222431/11143022222222222111/42244444444444444331/4a3334444333333333a1/11111111111111111111",
                // for cargo, with iron corners
                "dcccdc55555555cdcccd/cbbbbb12203243aaaabb/cb3301122032430222ab/cb3301222032330222ab/db5555555555555555ad/" +
                "cb1444313444144441ab/33333333333333333331/11110111101111011111/23430222202333022221/23430222202333022221/" +
                "33330222202332021211/33330222204332021111/23330212203333021111/55555555555555555551/ca1444414455144441ab/" +
                "da3333333333333333ad/ca1101111011110111ab/ca3302121033330122ab/cbaaaa12103333aaaabb/dbbbdb11111111bdbbbd",
                // old, broken in, with a painted arrow
                "54555445454410554544/4a2222433343312224a1/44322222222222222341/111222R2222222222111/55222RRR112222222421/" +
                "44222RrR111222222321/54200000000000000421/532111r0004000000431/432111r1400000003321/442111R1140000030321/" +
                "442111r1111400000321/54200000000000000331/452221R1222211122421/552222r2222222222421/452222r2221111222421/" +
                "44200000000000000321/11111111110000011111/32231034443433433221/3a2323032222333222a1/11111111111111111111",
            } },
        new Prop { name = "Barril explosivo", mat = Mat.Metal, life = 100, holds = Mat.Oil, full = 800, energy = Mat.Fire, looks = new[]
            {
                // red, with a flame
                ".cddcccccbba./abccbbbbbaaaa/rRooRRRRRrrmm/rRooRRRRRmrmm/RooooooooRRrr/mrRRrrwrrmmmm/" +
                "rRooRwwRRrrmm/rRooRwwwRrrmm/rRoowwYwRrrmm/rRoowYYwwrrmm/rRoowYYYwrrmm/rRooRwYwRrrmm/" +
                "RooooooooRRrr/mrRRrrrrrmmmm/rRmomRRRRrrmm/rRomRRRRRrrmm/bcddcccccbbaa/.bccbbbbbaaa.",
                // bare steel, with a striped band
                ".cddcccccbba./abccbbbbbaaaa/ghcrrhRhhggaa/hcccrcccchhgg/aghhgggggaaaa/aaaaaaaaaaaaa/" +
                "YYkkYYkkYykky/YkkYYkkYYkkyy/kkYYkkYYkkyyk/kYYkkYYkkyykk/YYkkYYkkYykky/YkkYYkkYYkkyy/" +
                "aaaaaaaaaaaaa/hcccccccchhgg/aghhgggggaaaa/ghcchhhhrrgaa/bcddcccccbbaa/.bccbbbbbaaa.",
            } },
        new Prop { name = "Barril congelante", mat = Mat.Metal, life = 100, holds = Mat.Freezing, full = 800, energy = Mat.Frost, spark = new Color(.35f, .88f, 1), dying = new Color(.1f, .35f, .7f), looks = new[]
            {
                // a gauge, and two hoops
                ".cddcccccbba./abccbbbbbaaaa/8877788889999/8777888889999/bbcccbbbbbaaa/8877788889999/88kkkkkk89999/88k6vv6k89999/88k7667k89999/88k7777k89999/88k8778k89999/88kkkkkk89999/8877788889999/bbcccbbbbbaaa/8777888889999/8877788889999/bcddcccccbbaa/.bccbbbbbaaa.",
            } },
        // of glass, which no acid touches: one of metal would not last
        new Prop { name = "Barril ácido", mat = Mat.Glass, life = 100, holds = Mat.Molecular, full = 800, energy = Mat.Spark, spark = new Color(.55f, 1, .25f), dying = new Color(.12f, .5f, .1f), looks = new[]
            {
                ".cddcccccbba./abccbbbbbaaaa/aaaaaaaaaaaaa/cahhhhbhhhhba/cappppbppppba/cappqqbqqttba/" +
                "cappqqbqpttba/capwqqbqqttba/cappqqbqqttba/bbbbbbbbbbbaa/cappqqbqqttba/cappqqbqqttba/" +
                "capppqbqqwtba/cappqqbqqttba/cappqqbqqttba/aaaaaaaaaaaaa/bcddcccccbbaa/.bccbbbbbaaa.",
            } },
        new Prop { name = "Roca", mat = Mat.Rock, item = Item.Rock, looks = new[]
            {
                "...CCCC.../.CCCBBCB../CCBBBBBBB./CBBBABBBBA/BBBBBBABBA/BABBBBBBAA/.BBABBAAA./..AAAAAA..",
                "..CCCC..../.CCBBCCB../.CBBBBBBB./CCBBABBBBA/CBBBBBBBAA/BBABBBABA./.ABBBBAA../..AAAA....",
            } },
        new Prop { name = "Muñeco de prueba", mat = Mat.Rock, still = true, looks = new[]
            {
                // canvas on a post, with a target on his chest
                "....wwwww..../...wwwwwww.../...wkwwwkw.../...wwwwwww.../...wwwwwww.../....wwwww..../.....333...../..555555555../.55wwwwwww55./5wwwwwwwwwww5/" +
                "5wwwRRRRRwww5/5wwRRwwwRRww5/5wwRwwwwwRww5/5wwRwwRwwRww5/5wwRwwwwwRww5/5wwRRwwwRRww5/5wwwRRRRRwww5/5wwwwwwwwwww5/.5wwwwwwwww5./..5wwwwwww5../" +
                "...5555555.../.....343...../.....343...../.....343...../.....343...../...2234322.../..122222221..",
            } },
    };
    // those of the structures, that are objects like any other: from the pictures of art/decor
    static Prop[] made; public static Prop[] Made => made ??= new[] { Pictured("Caja de la Compañía", Mat.Metal, "caja-metal"), Pictured("Vagoneta", Mat.Metal, "vagon"), Pictured("Bolsas de arena", Mat.Dirt, "sacos-arena"), Pictured("Barricada", Mat.Metal, "barricada") };
    static readonly System.Collections.Generic.List<Color32[]> sheets = new System.Collections.Generic.List<Color32[]> { null, Palette, LampPalette }; public static Color32[] Sheet(int n) => sheets[n];
    static Prop Pictured(string name, Mat mat, string kind)
    {
        // (as many colours as fit in a byte, and of what is over them the nearest)
        var p = new Prop { name = name, mat = mat, kind = kind, looks = new string[Mathf.Max(1, Decor.Many(kind))], own = new Color32[256], sheet = (byte)sheets.Count, tones = new Dictionary<int, byte>() }; int n = 0; for (int k = 0; k < Decor.Many(kind); k++) foreach (var c in Decor.Of(kind, k).p) if (c.a >= 128 && n < 256 && p.tones.TryAdd(c.r << 16 | c.g << 8 | c.b, (byte)n)) p.own[n++] = new Color32(c.r, c.g, c.b, 255); sheets.Add(p.own); return p;
    }
    Dictionary<int, byte> tones;                 // the number of each of its colours
    byte Tone(Color32 c) => tones.TryGetValue(c.r << 16 | c.g << 8 | c.b, out byte t) ? t : tones[c.r << 16 | c.g << 8 | c.b] = Nearest(c);
    byte Nearest(Color32 c) { int best = 0, least = int.MaxValue; for (int k = 0; k < own.Length && least > 0; k++) { var o = own[k]; int d = (o.r - c.r) * (o.r - c.r) + (o.g - c.g) * (o.g - c.g) + (o.b - c.b) * (o.b - c.b); if (d < least) (least, best) = (d, k); } return (byte)best; }
    Shape Picture(int look, bool turned)
    {
        var pic = Decor.Of(kind, look); if (pic == null) { var plain = new Shape(20, 14); for (int i = 0; i < 280; i++) plain.Add(i % 20, i / 20, 0); plain.Weigh(); return plain; } var shape = new Shape(pic.w, pic.h); for (int i = 0; i < pic.p.Length; i++) if (pic.p[i].a >= 128) shape.Add(turned ? pic.w - 1 - i % pic.w : i % pic.w, i / pic.w, Tone(pic.p[i]));
        var parts = shape.Parts(); parts.Sort((a, b) => b.part.Count.CompareTo(a.part.Count)); return parts[0].part;      // (a speck that hangs on nothing is not of it)
    }
    public static Prop Dummy => System.Array.Find(All, p => p.still);
    public static Prop Of(Item item) => System.Array.Find(All, p => p.item == item);
    public static Prop Crate => All[0];
    public static Prop Barrel => All[1];
    public static Prop Cold => All[2];
    public static Prop Acid => All[3];

    static Prop()
    {
        for (int i = 0; i < Paints.Length; i++)
            for (int k = 0; k < 8; k++)
            {
                // (by as much as the grain of what it is made of is dark or light there: see Draw)
                uint c = Paints[i].colour; float by = .7f + .085f * k; Palette[i * 8 + k] = new Color32((byte)Mathf.Min(255, (c >> 16) * by), (byte)Mathf.Min(255, (c >> 8 & 255) * by), (byte)Mathf.Min(255, (c & 255) * by), 255);
            }
        for (int i = 0; i < LampPaints.Length; i++) for (int k = 0; k < 8; k++) LampPalette[i * 8 + k] = Shade(LampPaints[i].colour, k - 4);
    }
    static Color32 Shade(uint c, int more) => new Color32((byte)Mathf.Clamp((int)(c >> 16) + more, 0, 255), (byte)Mathf.Clamp((int)(c >> 8 & 255) + more, 0, 255), (byte)Mathf.Clamp((int)(c & 255) + more, 0, 255), 255);

    // one of its looks, by chance, and as often as not the other way round
    public Shape Draw() => Draw(Random.Range(0, looks.Length), Random.value < .5f);
    public Shape Draw(int look, bool turned)
    {
        if (kind != null) return Picture(look, turned);
        var rows = looks[look].Split('/');
        var shape = new Shape(rows[0].Length, rows.Length); bool grained = !Lamp && Skin.Has((int)mat); int gx = Random.Range(0, Skin.W), gy = Random.Range(0, Skin.H);
        for (int y = 0; y < shape.H; y++)
            for (int x = 0; x < shape.W; x++)
            {
                char c = rows[shape.H - 1 - y][turned ? shape.W - 1 - x : x];
                if (c == '.') continue;
                shape.Add(x, y, (byte)(System.Array.FindIndex(Paint, p => p.key == c) * 8 + (grained ? Skin.At((int)mat, gx + x, gy + y) / 32 : Random.Range(0, 8))));
            }
        shape.Weigh();
        return shape;
    }

    public Texture2D Icon()
    {
        // (a lamp square, as they are of all shapes: of a long one, only its upper part)
        var shape = Draw(0, false); int w = shape.W, h = shape.H, top = 0; if (Lamp) { h = w = Mathf.Min(Mathf.Max(w, h), 27); top = Mathf.Max(0, shape.H - h); }
        var picture = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point }; int left = (shape.W - w) / 2, low = top > 0 ? top : (shape.H - h) / 2;
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) picture.SetPixel(x, y, shape.Has(x + left, y + low) ? (Color)Colours[shape.tone[(y + low) * shape.W + x + left]] : Color.clear);
        picture.Apply();
        return picture;
    }
}
