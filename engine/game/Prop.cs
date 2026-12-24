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
    public Color spark = new Color(1, .78f, .25f), dying = new Color(.8f, .22f, .05f);      // the sparks it throws before: at first, and as they go out

    // the paints of the drawings
    static readonly (char key, uint colour)[] Paints =
    {
        ('0', 0x2a180b), ('1', 0x54321a), ('2', 0x7a4d27), ('3', 0x9a6735), ('4', 0xb67f45), ('5', 0xd2a064),      // wood, dark to light
        ('a', 0x343c47), ('b', 0x5f6d7f), ('c', 0x8b9bad), ('d', 0xc9d6e2),                                         // iron
        ('r', 0x7d2a20), ('R', 0xb8432f), ('w', 0xcfc7b2),                                                         // paint
        ('m', 0x4a1612), ('o', 0xdf7350), ('k', 0x1c1e24), ('y', 0xa8761c), ('Y', 0xe0b02f), ('g', 0x46505c), ('h', 0x727f8d),      // more of it, and steel
        ('6', 0xb5eff2), ('7', 0x5cbcd4), ('8', 0x36809f), ('9', 0x1f4a63), ('v', 0xf2fbff),                       // cold
        ('p', 0xe3ee6a), ('q', 0xb0a824), ('t', 0x74711a), ('u', 0x3a3d14),                                         // acid behind glass
        ('A', 0x3a3644), ('B', 0x5d5867), ('C', 0x858091),                                                          // stone. (No more fit: the palette has 256)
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
                ".cddcccccbba./abccbbbbbaaaa/vvv6vv77v8899/vv667v7778899/7v66666667788/987788v889999/" +
                "8766v7v7v8899/87667vvv78899/876vvvdvvv899/87667vvv78899/8766v7v7v8899/876677v778899/" +
                "7666666667788/9877888889999/8766777778899/8766777778899/bcddcccccbbaa/.bccbbbbbaaa.",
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
                uint c = Paints[i].colour; int more = (k - 4) * 2;
                Palette[i * 8 + k] = Shade(c, more);
            }
        for (int i = 0; i < LampPaints.Length; i++) for (int k = 0; k < 8; k++) LampPalette[i * 8 + k] = Shade(LampPaints[i].colour, k - 4);
    }
    static Color32 Shade(uint c, int more) => new Color32((byte)Mathf.Clamp((int)(c >> 16) + more, 0, 255), (byte)Mathf.Clamp((int)(c >> 8 & 255) + more, 0, 255), (byte)Mathf.Clamp((int)(c & 255) + more, 0, 255), 255);

    // one of its looks, by chance, and as often as not the other way round
    public Shape Draw() => Draw(Random.Range(0, looks.Length), Random.value < .5f);
    public Shape Draw(int look, bool turned)
    {
        var rows = looks[look].Split('/');
        var shape = new Shape(rows[0].Length, rows.Length);
        for (int y = 0; y < shape.H; y++)
            for (int x = 0; x < shape.W; x++)
            {
                char c = rows[shape.H - 1 - y][turned ? shape.W - 1 - x : x];
                if (c == '.') continue;
                shape.Add(x, y, (byte)(System.Array.FindIndex(Paint, p => p.key == c) * 8 + Random.Range(0, 8)));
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
