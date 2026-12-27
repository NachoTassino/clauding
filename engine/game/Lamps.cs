using System;
using System.Collections.Generic;
using System.Linq;
using Core;
using Engine;
using Random = Engine.Random;

// The things that give light: ready-made objects like the others (see Prop), but each hangs from the terrain, is fixed to it or grows out of it (see
// Planting.cs). They are frail: a little harm or a fall breaks them, and what is left is an object of its material and no more. A new one is a row of `Lamps`.
public partial class Prop
{
    public enum Mount { None, Ceiling, Wall, Floor, Any }  // (those for a wall are drawn as they stick to one at their left; those that go anywhere, standing)
    public enum Beat { Steady, Tube, Blink, Alarm, Breath, Flame }
    public Mount mount; public Beat beat;
    public Color shed; public float power;                 // the colour of its light, and how strong
    public (float x, float y, int far) beam;               // a lamp that points: which way, and how many cells
    public int frail = 4;                                  // the harm it stands
    public float falls = 6;                                // m/s: the blow that breaks it, whatever it weighs. 6 is a fall of some six cells (see Blows.Falls)
    public Mat bears;                                      // the energy in it, of which one cell comes out when it breaks
    public float leans = 20;                               // degrees: how far from level, or from upright, the ground may be under it
    public int reach = 2;                                  // cells that each point of its base may go on to meet the ground...
    public bool plumb;                                     // ...and, if it hangs from a cable, that is what it is: it hangs straight down, whatever the roof
    public Func<int, float, float, char> grown;            // what grew has no drawing but this: which paint there is at a point of it, from the middle of its foot. So it is as sharp at any angle
    public bool Lamp => power > 0;
    public const int Largest = 15;                         // cells from corner to corner of what grows

    const string Lit = "WQNMEFGJUVPO369S";
    // the paints of these drawings, apart from those of the others: they are as many as fit
    static readonly (char key, uint colour)[] LampPaints =
    {
        ('k', 0x0a0b0d), ('a', 0x181a1d), ('b', 0x2b2e31), ('c', 0x484b4b), ('d', 0x74766e), ('Y', 0x8a6a22), ('R', 0x5c2117), ('w', 0x7f765f), ('T', 0x4b3729),
        ('W', 0xe8e4cd), ('Q', 0x9db4b1), ('N', 0xd9a55c), ('M', 0xa65a22), ('E', 0xcb2a1e), ('F', 0x5c0f0e), ('G', 0x63b173), ('J', 0x1c3b27), ('U', 0x93d2cd), ('V', 0x295960), ('P', 0xb78fd4), ('O', 0x4b2569),
        ('1', 0x14222f), ('2', 0x34566d), ('3', 0x7c9fab), ('4', 0x21142c), ('5', 0x573870), ('6', 0x8f74a6), ('7', 0x33190b), ('8', 0x84471a), ('9', 0xb5843f), ('S', 0x5e9b87), ('s', 0x1d3a36),
    };
    public static readonly Color32[] LampPalette = new Color32[256];
    public static bool Shines(byte tone) => Lit.IndexOf(LampPaints[tone / 8].key) >= 0;
    public static byte Tone(char c) => (byte)(Array.FindIndex(LampPaints, p => p.key == c) * 8 + Random.Range(0, 8));
    public Color32[] Colours => own ?? (Lamp ? LampPalette : Palette);
    (char key, uint colour)[] Paint => Lamp ? LampPaints : Paints;

    static readonly Color White = new Color(.88f, .85f, .72f), Cool = new Color(.6f, .76f, .78f), Warm = new Color(.93f, .64f, .33f), Amber = new Color(.86f, .45f, .15f), Red = new Color(.85f, .1f, .07f), Green = new Color(.28f, .75f, .42f), Cyan = new Color(.24f, .68f, .72f),
        Blue = new Color(.22f, .44f, .62f), Violet = new Color(.4f, .19f, .58f), Teal = new Color(.17f, .56f, .42f);

    static string Rows(int times, string row) => string.Join("/", Enumerable.Repeat(row, times));

    // splinters of crystal out of one foot: where each begins, which way it goes (degrees, 90 up), how long and how thick. One side of each is dark, and the light is in the ridge
    static Func<int, float, float, char> Gems(string dark_mid_light, params (float x, float turn, float far, float half)[][] looks) => (look, u, v) =>
    {
        char c = '.';
        foreach (var (x, turn, far, half) in looks[look])
        {
            float cos = Mathf.Cos(turn * Mathf.Deg2Rad), sin = Mathf.Sin(turn * Mathf.Deg2Rad), dx = u - x, along = dx * cos + v * sin, over = dx * sin - v * cos; if (along < -4 || along > far) continue;
            float wide = half * Mathf.Min(1, .35f + (far - along) / (half * 2.6f)); if (Mathf.Abs(over) > wide) continue;
            c = over > wide * .4f ? dark_mid_light[0] : over > -wide * .15f && along > far * .35f ? dark_mid_light[2] : dark_mid_light[1];
        }
        return c;
    };

    // toadstools: where the stalk begins, which way it goes and how far, and how wide and high the cap is. What light there is comes from under the cap
    static Func<int, float, float, char> Caps(params (float x, float turn, float far, float wide, float high)[][] looks) => (look, u, v) =>
    {
        char c = '.';
        foreach (var (x, turn, far, wide, high) in looks[look])
        {
            float cos = Mathf.Cos(turn * Mathf.Deg2Rad), sin = Mathf.Sin(turn * Mathf.Deg2Rad), dx = u - x, along = dx * cos + v * sin, over = dx * sin - v * cos;
            if (along >= -4 && along < far && Mathf.Abs(over) < 1.15f) c = over < 0 ? 'w' : 'T';
            float rise = along - far, out_ = over / wide; if (rise < -1.2f || Mathf.Abs(out_) > 1) continue;
            if (rise < 0) { if (Mathf.Abs(out_) < .86f) c = 'S'; } else if (out_ * out_ + rise * rise / (high * high) < 1) c = rise > high * .45f && out_ < .1f ? 'c' : out_ > .45f ? 'k' : 's';
        }
        return c;
    };

    // a cable that sags between two hooks, with a bulb every so often
    static string String(int w, int sag, int every)
    {
        int h = sag + 6; var p = new char[w, h]; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) p[x, y] = '.'; int At(int x) { float u = x / (w - 1f) * 2 - 1; return Mathf.RoundToInt((1 - u * u) * sag); }
        for (int x = 0; x < w; x++) for (int y = At(x), to = At(Mathf.Min(w - 1, x + 1)), d = to >= y ? 1 : -1; ; y += d) { p[x, y] = 'a'; if (y == to) break; }
        for (int x = every / 2 + 1, n = 0; x < w - 2; x += every, n++) { int y = At(x) + 1; bool dead = n == 1; for (int v = 0; v <= 4; v++) for (int u = -1; u <= 1; u++) if (u == 0 || v > 0 && v < 4) p[x + u, y + v] = v == 0 ? 'k' : u != 0 || v == 4 ? 'b' : dead ? 'a' : v == 2 ? 'W' : 'N'; }
        var rows = new string[h]; for (int y = 0; y < h; y++) { var r = new char[w]; for (int x = 0; x < w; x++) r[x] = p[x, y]; rows[y] = new string(r); } return string.Join("/", rows);
    }

    // what grew, drawn as it would stand on level ground: for the bar, and to say how many looks it has
    static Prop Grown(string name, Mat mat, Color shed, int looks, Func<int, float, float, char> grown)
    {
        var size = new float[looks]; var plain = grown; grown = (n, u, v) => plain(n, u / size[n], v < 0 ? v : v / size[n]);
        string Look(int n)
        {
            var rows = new List<string>(); for (int y = 14; y >= 0; y--) rows.Add(string.Concat(Enumerable.Range(-9, 19).Select(x => grown(n, x, y + .5f))));
            rows.RemoveAll(r => r.All(c => c == '.')); int a = rows.Min(r => r.TakeWhile(c => c == '.').Count()), z = rows.Max(r => r.TrimEnd('.').Length); return string.Join("/", rows.Select(r => r.Substring(a, z - a)));
        }
        // (as large as it was thought, but never over the measure)
        for (int n = 0; n < looks; n++) for (size[n] = 1; ; size[n] -= .04f) { string l = Look(n); int w = l.IndexOf('/'), h = l.Split('/').Length; if (w * w + h * h <= 200) break; }
        return new Prop { name = name, mat = mat, mount = Mount.Any, shed = shed, power = 1.8f, beat = Beat.Breath, frail = 3, leans = 180, grown = grown, looks = Enumerable.Range(0, looks).Select(Look).ToArray() };
    }

    static Prop[] lamps;
    public static Prop[] Lamps => lamps ??= new[]
    {
        // from the ceiling
        new Prop { name = "Tubo de techo", mat = Mat.Metal, mount = Mount.Ceiling, plumb = true, reach = 24, shed = Cool, power = 2, beat = Beat.Tube, bears = Mat.Spark, looks = new[] { "...k.................k.../...k.................k.../..kbk...............kbk../.abcccbbbTbbbbbbbbbbcTbba/kbckkkkkkkkkkkkkkkkkkkbak/kcQWWWWWWWkkaaaakQWWWQcak/.kQQQQQQQQkkaaaakQQQQQkk./..bk.....bk.....bk...bk.." } },
        new Prop { name = "Panel de techo", mat = Mat.Metal, mount = Mount.Ceiling, leans = 24, reach = 3, shed = White, power = 2, bears = Mat.Spark, looks = new[] { "kkbbbkkkkkkkkkkkkkbbbkk/abcccbTbbbbbbbbTTbbccba/bckkkkkkckkkkkckkkkkkcb/bkQWWWWkckaaakckQWWWQkb/akQQQQQkbkaaakbkQQQQQka/.akkkkkakkkkkkakkkkkka." } },
        new Prop { name = "Foco industrial", mat = Mat.Metal, mount = Mount.Ceiling, plumb = true, reach = 24, shed = Warm, power = 2, beam = (0, -1, 90), bears = Mat.Spark, looks = new[] { ".......k......./.......k......./.......b......./.......k......./......kbk....../.....acdba...../.....abbba...../...kabcTbbak.../..kabbTcbbbbk../.kaabbbcbTbbak./kabbbbbbbbbbbak/kkkkkkkkkkkkkkk/.kNkNWkWNkWNkk./..kkkNNkNNkkk../.....kkkkk....." } },
        new Prop { name = "Lámpara de mina", mat = Mat.Metal, mount = Mount.Ceiling, plumb = true, reach = 24, shed = Amber, power = 1.7f, beat = Beat.Flame, bears = Mat.Fire, looks = new[] { "...k.../...b.../...k.../...b.../.kkkkk./.k...k./.kbcbk./kabcbak/kkkkkkk/kakMkak/bakNkab/bMkWkMb/bakNkab/kakMkak/kkkkkkk/kabTbak/.kkkkk." } },
        new Prop { name = "Guirnalda de lamparitas", mat = Mat.Metal, mount = Mount.Ceiling, plumb = true, reach = 24, shed = Warm, power = 1.7f, bears = Mat.Spark, looks = new[] { String(49, 8, 12) } },
        // on a wall
        new Prop { name = "Aplique enrejado", mat = Mat.Metal, mount = Mount.Wall, leans = 26, reach = 3, shed = Warm, power = 1.7f, bears = Mat.Spark, looks = new[] { "bbk...../kckkkk../kcbcbak./kckkkkkk/kckNNkNk/bckkkkkk/bckWWkNk/kTkkkkkk/kckNNkNk/kckkkkkk/kcbTbak./kckkkk../bbk....." } },
        new Prop { name = "Luz de emergencia", mat = Mat.Metal, mount = Mount.Wall, leans = 26, reach = 3, shed = Red, power = 2, beat = Beat.Alarm, bears = Mat.Spark, looks = new[] { "bk....../bckkkk../kcbcbbk./kckkkkkk/kckFEEFk/kckEEEEk/bckkkkkk/bckEEEEk/kckFEEFk/kckkkkkk/kcbTbbk./bckkkk../bk......" } },
        new Prop { name = "Neón de pared", mat = Mat.Glass, mount = Mount.Wall, leans = 16, reach = 3, shed = Cyan, power = 1.7f, beat = Beat.Tube, bears = Mat.Spark, looks = new[] { "kbck./kbcbk/kbkak/" + Rows(9, "kbkUV") + "/kbcbk/" + Rows(4, "kbkaa") + "/kbcbk/" + Rows(9, "kbkUV") + "/kbkak/kbcbk/kbck." } },
        new Prop { name = "Cartel de salida", mat = Mat.Metal, mount = Mount.Wall, leans = 16, reach = 3, shed = Green, power = 1.5f, bears = Mat.Spark, looks = new[] { "bk.kkkkkkkkkkkkkkkkkk/bckkbbcbbbbbTbbbbbbak/bk.kkkkkkkkkkkkkkkkkk/bk.kJJJJJGJJJJGGGGGJk/bk.kJJJJJGGJJJGJJJGJk/bk.kGGGGGGGGJJGJJJGJk/bk.kGGGGGGGGJJGJJGGJk/bk.kJJJJJGGJJJGJJJGJk/bk.kJJJJJGJJJJGJJJGJk/bckkkkkkkkkkkkkkkkkkk/bk.kbbbbTbbbbbbcbbbak/bk.kkkkkkkkkkkkkkkkkk" } },
        new Prop { name = "Reflector de pared", mat = Mat.Metal, mount = Mount.Wall, leans = 26, reach = 3, shed = White, power = 2, beam = (.94f, -.34f, 110), bears = Mat.Spark, looks = new[] { "bk........./bck..kkkkk./kc..kbcbckk/kckkbcbckWk/bcbcbbbckQW/bckkTbbckkk/kc..kbbckQW/kck.kabckWk/bck..kkkkk./bk........." } },
        // on the ground
        new Prop { name = "Baliza de aterrizaje", mat = Mat.Metal, mount = Mount.Floor, leans = 30, reach = 3, shed = Blue, power = 2, beat = Beat.Blink, bears = Mat.Spark, looks = new[] { "....kkkkk..../...kbcbbak.../...kUkUkUk.../...kUkUkUk.../..kkkkkkkkk../.kbcbbTbbbak./kbYkkYYkkYYkk/kkkYYkkYYkkYk/kaabbbbbbbaak" } },
        new Prop { name = "Poste de luz", mat = Mat.Metal, mount = Mount.Floor, leans = 9, reach = 4, shed = White, power = 2.2f, frail = 5, bears = Mat.Spark, looks = new[] { "..kkkkkkkkkkkkk../.kbccbbbbbbTbbak./kbckkkkkkkkkkkbak/kckQWWWkQWWWQkcak/.kkkkkkkkkkkkkkk./.....kbkbk......./......kbbk......./" + Rows(7, "......kcbk.......") + "/......kTbk......./.....kkcbkk....../.....kYkbYk....../" + Rows(15, "......kcbk.......") + "/......kTTk......./.....kbcbbk....../....kbccbbak...../...kkkkkkkkkk...." } },
        new Prop { name = "Reflector de obra", mat = Mat.Metal, mount = Mount.Floor, leans = 16, reach = 5, shed = Warm, power = 2, frail = 5, beam = (.98f, .17f, 120), bears = Mat.Spark, looks = new[] { "..kkkkkkkkk..../.kbYYYYbbkNk.../.kYYbYYYbkWN.../.kYbYYTYbkWW.../.kkkkkkkkkkk.../.kYYYYYYbkWW.../.kYYYTYYbkWN.../.kbYYYYbbkNk.../..kkkkkkkkk..../.....kbck....../......bc......./.....kbbk....../....kbkbbk...../....bk.b.bk..../...bk..b..bk.../...b...b...b.../..bk...b...kb../..b....b....b../.kb....b....bk./.kk....k....kk." } },
        new Prop { name = "Celda de plasma", mat = Mat.Glass, mount = Mount.Floor, leans = 24, reach = 3, shed = Violet, power = 1.8f, beat = Beat.Breath, bears = Mat.Plasma, looks = new[] { "..kkkkkkk../.kbccbbbak./.kkkkkkkkk./.ckOOPOOkb./.ckOPPOOkb./.ckOPWPOkb./.kkkkkkkkk./.ckOPWPOkb./.ckOOWPOkb./.kkkkkkkkk./.ckOPWPOkb./.ckOPPOOkb./.ckOOPOOkb./.kkkkkkkkk./kbcTbbbbbak/kYkYYkYYkYk/kkkkkkkkkkk" } },
        // to carry: they stand a short fall
        new Prop { name = "Farol portátil", mat = Mat.Metal, leans = 14, frail = 10, falls = 22, shed = Warm, power = 1.6f, beat = Beat.Flame, bears = Mat.Fire, looks = new[] { "..kkkkk../..k...k../..k...k../.kbccbak./..kkkkk../.kaMkMak./.kNkWkNk./.kNkWkNk./.kaMkMak./..kkkkk../.kbTbbak./kbccbbbak/kkkkkkkkk" } },
        new Prop { name = "Barra luminosa", mat = Mat.Metal, leans = 24, frail = 10, falls = 22, shed = Green, power = 1.8f, looks = new[] { "kkkJJJJJJJJJJkk/kcbGGWGGGWGGGbk/kbkJGGGJGGGJJkk" } },
        // that grew there
        Grown("Cristales azules", Mat.Crystal, Blue, 4, Gems("123", new[] { (0f, 96f, 5f, 1.5f), (1.2f, 58f, 3.6f, 1.2f) }, new[] { (0f, 80f, 9.5f, 1.6f), (-1.4f, 122f, 5f, 1.3f) }, new[] { (0f, 101f, 11.5f, 1.8f), (1.6f, 63f, 7f, 1.4f), (-1.8f, 138f, 4.5f, 1.2f) }, new[] { (-1.5f, 118f, 9f, 1.6f), (1.8f, 52f, 6.5f, 1.4f), (0f, 86f, 12f, 1.9f) })),
        Grown("Cristales violetas", Mat.Crystal, Violet, 4, Gems("456", new[] { (0f, 82f, 4.5f, 1.8f) }, new[] { (-.8f, 112f, 7f, 1.8f), (1.4f, 66f, 6f, 1.6f) }, new[] { (2f, 48f, 7.5f, 1.5f), (-1.8f, 128f, 7.5f, 1.6f), (0f, 90f, 9f, 2.2f) }, new[] { (0f, 73f, 13f, 2f), (-1.6f, 107f, 8f, 1.6f) })),
        Grown("Cristales ámbar", Mat.Crystal, Amber, 4, Gems("789", new[] { (-1f, 104f, 4f, 1.5f), (1.2f, 70f, 5.5f, 1.4f) }, new[] { (-3f, 97f, 5f, 1.7f), (0f, 88f, 8f, 1.8f), (2.8f, 78f, 4.5f, 1.5f) }, new[] { (0f, 118f, 10f, 1.8f), (1.6f, 82f, 7f, 1.8f) }, new[] { (-2f, 128f, 7f, 1.6f), (2.4f, 58f, 8f, 1.6f), (-.6f, 101f, 11f, 1.9f), (1.2f, 74f, 9f, 1.5f) })),
        Grown("Hongos luminosos", Mat.Fungus, Teal, 4, Caps(new[] { (0f, 94f, 4f, 2.6f, 2.2f) }, new[] { (-1f, 104f, 6.5f, 3.4f, 2.6f), (1.6f, 66f, 3.4f, 2.2f, 1.8f) }, new[] { (0f, 86f, 9f, 4.2f, 3f), (-1.4f, 126f, 4.5f, 2.2f, 1.8f) }, new[] { (-1.6f, 116f, 6f, 2.8f, 2.2f), (0f, 88f, 9.6f, 3.2f, 2.6f), (1.8f, 56f, 5.4f, 2.6f, 2f) })),
    };
    public static Prop Any(string name) => Array.Find(All, p => p.name == name) ?? Array.Find(Lamps, p => p.name == name) ?? Array.Find(Made, p => p.name == name) ?? Loose(name);

    // how much of its light it gives now, at the age of so many steps; `own` sets it apart from the others of its kind
    public float Now(int age, int own)
    {
        int t = age + (own & 1023); uint Dice(int k) { uint h = (uint)(k * 374761393 + own); h = (h ^ h >> 13) * 1274126177u; return (h ^ h >> 16) & 0xffff; }
        switch (beat)
        {
            case Beat.Tube: return Dice(t / 400) % 4 == 0 && Dice(t / 4) % 4 == 0 && t % 400 < 70 ? .2f : 1;       // (now and then it falters)
            case Beat.Blink: return t % 90 < 14 || t % 90 >= 24 && t % 90 < 38 ? 1 : .12f;
            case Beat.Alarm: return .12f + .88f * Mathf.Pow(.5f + .5f * Mathf.Sin(t * .07f), 2);
            case Beat.Breath: return .72f + .28f * Mathf.Sin(t * .024f);
            case Beat.Flame: return .9f + .1f * Mathf.Sin(t * .13f) * Mathf.Sin(t * .047f + 1) - (Dice(t / 5) % 9 == 0 ? .08f : 0);
            default: return 1;
        }
    }
}
