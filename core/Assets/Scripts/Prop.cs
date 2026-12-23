using System.Collections.Generic;
using Core;
using UnityEngine;

// The ready-made objects: each has a look of its own, drawn cell by cell, over a material there already is. What they
// weigh, how they burn, float or break is the material's; some also have a life and hold something, see Barrels. A new one is a row of `All`, and its button shows up by itself.
public class Prop
{
    public string name;
    public Mat mat;
    public string[] looks;                    // the drawings to pick from: rows from the top, joined by '/'; '.' is nothing
    public float life;                        // 0 when it has none: then it is only a look
    public Mat holds; public float full;      // what is inside, and how many cells of it
    public Mat energy;                        // and what comes out with it when it goes off

    // the paints of the drawings
    static readonly (char key, uint colour)[] Paints =
    {
        ('0', 0x2a180b), ('1', 0x54321a), ('2', 0x7a4d27), ('3', 0x9a6735), ('4', 0xb67f45), ('5', 0xd2a064),      // wood, dark to light
        ('a', 0x343c47), ('b', 0x5f6d7f), ('c', 0x8b9bad), ('d', 0xc9d6e2),                                         // iron
        ('r', 0x7d2a20), ('R', 0xb8432f), ('w', 0xcfc7b2),                                                         // paint
        ('m', 0x4a1612), ('o', 0xdf7350), ('k', 0x1c1e24), ('y', 0xa8761c), ('Y', 0xe0b02f), ('g', 0x46505c), ('h', 0x727f8d),      // more of it, and steel
        ('6', 0xb5eff2), ('7', 0x5cbcd4), ('8', 0x36809f), ('9', 0x1f4a63), ('v', 0xf2fbff),                       // cold
        ('p', 0xe3ee6a), ('q', 0xb0a824), ('t', 0x74711a), ('u', 0x3a3d14),                                         // acid behind glass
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
        new Prop { name = "Barril explosivo", mat = Mat.Metal, life = 100, holds = Mat.Oil, full = 600, energy = Mat.Fire, looks = new[]
            {
                // red, with a flame
                ".dddddddccccccbbb./abbbbbbbaaaaaaaaaa/rRRoooRRRRRRrrrrmm/rRwoooRRRRRRrmrrmm/rRwoooRRRRRRrrmrmm/rRRoooRRRRRRrrrrmm/" +
                "RoooooooRRRRRRrrrm/mrrrrrrrmmmmmmmmmm/rRRoooRRwRRRrrrrmm/rRRoooRRwwRRrrrrmm/rRRoooRwwwRRrrrrmm/rRRooowwYwwRrrrrmm/" +
                "rRRooowYYYwRrrrrmm/rRRooowYYYwRrrrrmm/rRRoooRwYwRRrrrrmm/rRRoooRRRRRRrrrrmm/RoooooooRRRRRRrrrm/mrrrrrrrmmmmmmmmmm/" +
                "rRRoooRRRRRRrrrrmm/rRmomoRRRRRRrrrrmm/rRRmooRRRRRRmrrrmm/rRRoooRRRRRRrrrrmm/cdddddddccccccbbba/.bbbbbbbaaaaaaaaa.",
                // bare steel, with a striped band
                ".dddddddccccccbbb./abbbbbbbaaaaaaaaaa/ghhccchhRRhhggggaa/ghhcrrhhRRhhggggaa/ghhccrhhhhhhggggaa/hccccccchhhhhhggga/" +
                "agggggggaaaaaaaaaa/aaaaaaaaaaaaaaaaaa/kYYYkkkYYYkkkyyykk/YYYkkkYYYkkkyyykkk/YYkkkYYYkkkYyykkky/YkkkYYYkkkYYykkkyy/" +
                "kkkYYYkkkYYYkkkyyy/kkYYYkkkYYYkkkyyyk/kYYYkkkYYYkkkyyykk/YYYkkkYYYkkkyyykkk/aaaaaaaaaaaaaaaaaa/hccccccchhhhhhggga/" +
                "agggggggaaaaaaaaaa/ghhccchhhhhhggggaa/ghhrcchhhhhhrrggaa/ghhccchhhhhhgrggaa/cdddddddccccccbbba/.bbbbbbbaaaaaaaaa.",
            } },
        new Prop { name = "Barril congelante", mat = Mat.Metal, life = 100, holds = Mat.Freezing, full = 600, energy = Mat.Frost, looks = new[]
            {
                ".dddddddccccccbbb./abbbbbbbaaaaaaaaaa/vvvv6vv77v77888899/vvv666v77777888899/87v666777777888899/877666777777888899/" +
                "766666667777778889/988888889999999999/87766677v777888899/877666v7v7v7888899/8776667vvv77888899/87766vvvvvvv888899/" +
                "8776667vvv77888899/877666v7v7v7888899/87766677v777888899/877666777777888899/766666667777778889/988888889999999999/" +
                "877666777777888899/877666777777888899/877666777777998899/877666777777889899/cdddddddccccccbbba/.bbbbbbbaaaaaaaaa.",
            } },
        // of glass, which no acid touches: one of metal would not last
        new Prop { name = "Barril ácido", mat = Mat.Glass, life = 100, holds = Mat.Molecular, full = 600, energy = Mat.Spark, looks = new[]
            {
                ".dddddddccccccbbb./bccdddccccccbbbbaa/aaaaaaaaaaaaaaaaaa/cahhhhhhcahhhhhhba/cappppppcappppppba/caqpppqqcaqqttttba/" +
                "caqpppqqcaqqtwttba/caqpppqqcaqqttttba/caqpppqqcaqqttttba/caqpppqqcaqqwtttba/caqpppqqcaqqttttba/bbbbbbbbbbbbbbbbbb/" +
                "aaaaaaaaaaaaaaaaaa/caqpppqqcaqqttttba/caqpppqqcaqqttttba/caqpppqqcaqpttttba/caqpppqqcaqqttttba/caqpwpqqcaqqttttba/" +
                "caqpppqqcaqqtwttba/caqpppwqcaqqttttba/caqpppqqcaqqttttba/aaaaaaaaaaaaaaaaaa/bccdddccccccbbbbaa/.ccdddccccccbbbba.",
            } },
    };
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
                Palette[i * 8 + k] = new Color32((byte)Mathf.Clamp((int)(c >> 16) + more, 0, 255), (byte)Mathf.Clamp((int)(c >> 8 & 255) + more, 0, 255), (byte)Mathf.Clamp((int)(c & 255) + more, 0, 255), 255);
            }
    }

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
                shape.Add(x, y, (byte)(System.Array.FindIndex(Paints, p => p.key == c) * 8 + Random.Range(0, 8)));
            }
        shape.Weigh();
        return shape;
    }

    public Texture2D Icon()
    {
        var shape = Draw(0, false);
        var picture = new Texture2D(shape.W, shape.H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        for (int y = 0; y < shape.H; y++) for (int x = 0; x < shape.W; x++) picture.SetPixel(x, y, shape.Has(x, y) ? (Color)Palette[shape.tone[y * shape.W + x]] : Color.clear);
        picture.Apply();
        return picture;
    }
}
