using System;
using System.Collections.Generic;
using Core;
using Engine;
using Random = Engine.Random;

// The things that give light: ready-made objects like the others (see Prop), but each hangs from what is over it, sticks to a wall or stands on the
// ground, and stays there until that is gone or something hits it; then it falls, lit still, as any object of its material. A new one is a row of `Lamps`.
public partial class Prop
{
    public enum Mount { None, Ceiling, Wall, Floor }       // (those for a wall are drawn as they stick to one at their left)
    public enum Beat { Steady, Tube, Blink, Alarm, Breath, Flame }
    public Mount mount; public Beat beat;
    public Color shed; public float power;                 // the colour of its light, and how strong: 1 is seen some twenty cells away, 2.5 some eighty
    public (float x, float y, int far) beam;               // a lamp that points: which way, and how many cells
    public bool Lamp => power > 0;
    int bulbs = -1; public int Bulbs { get { if (bulbs < 0) { bulbs = 0; foreach (char c in looks[0]) if (Lit.IndexOf(c) >= 0) bulbs++; } return bulbs; } }      // the cells of it that shine

    const string Lit = "WQNMEFGJUVPO123456789Ss";
    // the paints of these drawings, apart from those of the others: they are as many as fit
    static readonly (char key, uint colour)[] LampPaints =
    {
        ('k', 0x0d0e12), ('a', 0x1c2027), ('b', 0x343c47), ('c', 0x5f6d7f), ('d', 0x9fb0c2), ('Y', 0xd9a92c), ('R', 0xb8432f), ('w', 0xcfc7b2), ('T', 0x6f6a5a),
        ('W', 0xfffdf2), ('Q', 0xbfe6ff), ('N', 0xffd58a), ('M', 0xf59a3c), ('E', 0xff4a3a), ('F', 0xa3161a), ('G', 0x4dff8a), ('J', 0x128a4a), ('U', 0x4af0ff), ('V', 0x1a86c8), ('P', 0xd9a0ff), ('O', 0x8038e0),
        ('1', 0x1d4f9a), ('2', 0x3f9be8), ('3', 0xb8ecff), ('4', 0x4a1f86), ('5', 0x9552e0), ('6', 0xe3c2ff), ('7', 0x8a3f0c), ('8', 0xef9426), ('9', 0xffe39a), ('S', 0x36dcbc), ('s', 0x0f6f72),
    };
    public static readonly Color32[] LampPalette = new Color32[256];
    public static bool Shines(byte tone) => Lit.IndexOf(LampPaints[tone / 8].key) >= 0;
    public Color32[] Colours => Lamp ? LampPalette : Palette;
    (char key, uint colour)[] Paint => Lamp ? LampPaints : Paints;

    static readonly Color White = new Color(1, .97f, .88f), Cool = new Color(.72f, .88f, 1), Warm = new Color(1, .74f, .4f), Amber = new Color(1, .56f, .2f), Red = new Color(1, .16f, .12f), Green = new Color(.25f, 1, .5f), Cyan = new Color(.2f, .85f, 1),
        Blue = new Color(.3f, .55f, 1), Violet = new Color(.68f, .35f, 1), Teal = new Color(.15f, .95f, .78f);

    static string Rows(int times, string row) => string.Join("/", System.Linq.Enumerable.Repeat(row, times));

    // points of crystal out of one place: where each begins, which way it goes (degrees, 90 up), how long and how thick; one side of each in the light
    static string Gems(int w, int h, string dark_mid_light, params (float x, float y, float turn, float far, float half)[] points)
    {
        var p = new char[w, h]; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) p[x, y] = '.';
        foreach (var (px, py, turn, far, half) in points)
        {
            float cos = Mathf.Cos(turn * Mathf.Deg2Rad), sin = Mathf.Sin(turn * Mathf.Deg2Rad);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = x + .5f - px, dy = y + .5f - py, along = dx * cos + dy * sin, over = dx * sin - dy * cos; if (along < -1 || along > far) continue;
                    float wide = half * Mathf.Min(1, (far - along) / (half * 2.2f)); if (Mathf.Abs(over) > wide) continue; float side = over / Mathf.Max(.5f, half);
                    p[x, y] = side < -.45f ? dark_mid_light[1] : side < .02f ? dark_mid_light[2] : side < .5f ? dark_mid_light[1] : dark_mid_light[0];
                }
        }
        var rows = new string[h]; for (int y = 0; y < h; y++) { var r = new char[w]; for (int x = 0; x < w; x++) r[x] = p[x, h - 1 - y]; rows[y] = new string(r); } return string.Join("/", rows);
    }

    // a cable that sags between two hooks, with a bulb every so often
    static string String(int w, int sag, int every)
    {
        int h = sag + 6; var p = new char[w, h]; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) p[x, y] = '.'; int At(int x) { float u = x / (w - 1f) * 2 - 1; return Mathf.RoundToInt((1 - u * u) * sag); }
        for (int x = 0; x < w; x++) for (int y = At(x), to = At(Mathf.Min(w - 1, x + 1)), d = to >= y ? 1 : -1; ; y += d) { p[x, y] = 'b'; if (y == to) break; }
        for (int x = every / 2 + 1; x < w - 2; x += every) { int y = At(x) + 1; p[x, y] = 'k'; for (int v = 1; v <= 3; v++) for (int u = -1; u <= 1; u++) if (v < 3 || u == 0) p[x + u, y + v] = v == 1 && u == 0 ? 'W' : v == 3 ? 'M' : 'N'; }
        var rows = new string[h]; for (int y = 0; y < h; y++) { var r = new char[w]; for (int x = 0; x < w; x++) r[x] = p[x, y]; rows[y] = new string(r); } return string.Join("/", rows);
    }

    static Prop[] lamps;
    public static Prop[] Lamps => lamps ??= new[]
    {
        // from the ceiling
        new Prop { name = "Tubo de techo", mat = Mat.Metal, mount = Mount.Ceiling, shed = Cool, power = 2.3f, beat = Beat.Tube, looks = new[] { "...b.............b.../...b.............b.../bccccccccccccccccccck/kdWWWWWWWWWWWWWWWWWdk/kQWWWWWWWWWWWWWWWWWQk/.QQQQQQQQQQQQQQQQQQQ." } },
        new Prop { name = "Panel de techo", mat = Mat.Metal, mount = Mount.Ceiling, shed = White, power = 2.4f, looks = new[] { "aabbbbbbbbbbbbbbbbbbbbbaa/bcWWWWWkWWWWWkWWWWWWkWWcb/.bQQQQQkQQQQQkQQQQQQkQQb." } },
        new Prop { name = "Foco industrial", mat = Mat.Metal, mount = Mount.Ceiling, shed = Warm, power = 2.2f, beam = (0, -1, 90), looks = new[] { ".......k......./.......k......./.......k......./.......k......./.......k......./......bcb....../.....abcda...../....aabbcda..../..aabbbbbccda../.aabbbbbbbbccda./kkkkkkkkkkkkkkk/..MNNNWWWWNNM../....MNNNNNM...." } },
        new Prop { name = "Lámpara de mina", mat = Mat.Metal, mount = Mount.Ceiling, shed = Amber, power = 1.9f, beat = Beat.Flame, looks = new[] { "...k.../...k.../...k.../...k.../...k.../...k.../...k.../..bcb../.abcdb./kkkkkkk/kNkWkNk/kNkWkNk/kNWWWNk/kMkNkMk/kMkNkMk/.kkkkk./..kbk.." } },
        new Prop { name = "Guirnalda de lamparitas", mat = Mat.Metal, mount = Mount.Ceiling, shed = Warm, power = 1.9f, looks = new[] { String(53, 9, 10) } },
        // on a wall
        new Prop { name = "Aplique enrejado", mat = Mat.Metal, mount = Mount.Wall, shed = Warm, power = 1.9f, looks = new[] { "bck..../bcckk../bcNNNk./bckkkkk/bcNWWNk/bckkkkk/bcNWWNk/bckkkkk/bcNNNk./bcckk../bck...." } },
        new Prop { name = "Luz de emergencia", mat = Mat.Metal, mount = Mount.Wall, shed = Red, power = 2.2f, beat = Beat.Alarm, looks = new[] { "bk...../bcccck./bckkkkk/bcFEEEF/bcEEEEE/bcEEEEE/bcFEEEF/bckkkkk/bcccck./bk....." } },
        new Prop { name = "Neón de pared", mat = Mat.Glass, mount = Mount.Wall, shed = Cyan, power = 1.9f, beat = Beat.Tube, looks = new[] { "bbck/bkUk/" + Rows(26, "bUQV") + "/bkUk/bbck" } },
        new Prop { name = "Cartel de salida", mat = Mat.Metal, mount = Mount.Wall, shed = Green, power = 1.6f, looks = new[] { "b..JJJJJJJJJJJJJJJJJ/bccJGGGGGGGGGGGGGGGJ/b..JGGGGGWGGGWWWWWGJ/b..JGGGGGWWGGWJJJWGJ/b..JGWWWWWWWGWJJJWGJ/b..JGWWWWWWWGWJWJWGJ/b..JGGGGGWWGGWJJJWGJ/b..JGGGGGWGGGWJJJWGJ/bccJGGGGGGGGGGGGGGGJ/b..JJJJJJJJJJJJJJJJJ" } },
        new Prop { name = "Reflector de pared", mat = Mat.Metal, mount = Mount.Wall, shed = White, power = 2.3f, beam = (.94f, -.34f, 110), looks = new[] { "bc......../bc...kkk../bcckkccdkW/b.cckccdWW/b..kbbcdWW/b.cckbbcWW/bcckkbbckW/bc...kkk../bc........" } },
        // on the ground
        new Prop { name = "Baliza de aterrizaje", mat = Mat.Metal, mount = Mount.Floor, shed = Blue, power = 2.4f, beat = Beat.Blink, looks = new[] { "....kkk..../...kUUUk.../..kUQWQUk../..kUUUUUk../.kkkkkkkkk./kYYkkYYkkYY/bbbbbbbbbbb" } },
        new Prop { name = "Poste de luz", mat = Mat.Metal, mount = Mount.Floor, shed = White, power = 2.5f, looks = new[] { "...kkkkkkkkk.../..kbccccccdbk../.kbbccccccddbk./.kQWWWWWWWWWQk./..kQWWWWWWWQk../...kkkkbkkkk.../" + Rows(38, "......bcd......") + "/.....abcdb...../....aabccdb..../..kkkkkkkkkkk.." } },
        new Prop { name = "Reflector de obra", mat = Mat.Metal, mount = Mount.Floor, shed = Warm, power = 2.4f, beam = (.98f, .17f, 120), looks = new[] { "...kkkkkk....../..kYYYYYkN...../..kYYYYYkWW..../..kYYYYYkWW..../..kYYYYYkWW..../..kYYYYYkN...../...kkkkkk....../.....bc......../.....bc......../.....bc......../....bbcb......./...bb.c.bb....../...b..c..b....../..bb..c..bb...../..b...c...b...../.bb...c...bb..../.b....c....b..../kk....k....kk..." } },
        new Prop { name = "Celda de plasma", mat = Mat.Glass, mount = Mount.Floor, shed = Violet, power = 2.1f, beat = Beat.Breath, looks = new[] { "..kkkkkkk../.kbcccdcbk./.kkkkkkkkk./..cOOPOOc../..cOPPPOc../..cOPWPOc../..cOPWWPc../..cOOWPOc../..cOPWPOc../..cPWWPOc../..cOPWOOc../..cOPWPOc../..cOPPPOc../..cOOPOOc../.kkkkkkkkk./.kbcccdcbk./kkkkkkkkkkk" } },
        // to carry
        new Prop { name = "Farol portátil", mat = Mat.Metal, shed = Warm, power = 1.8f, beat = Beat.Flame, looks = new[] { "...kkk.../..k...k../..k...k../.kccccdk./..kbcbk../.kNNNNNk./.kNWWWNk./.kNWWWNk./.kNWWWNk./.kMNNNMk./..kbcbk../kbccccdbk" } },
        new Prop { name = "Barra luminosa", mat = Mat.Metal, shed = Green, power = 2.2f, looks = new[] { "kcJGGGGGGGGGGGJck/kdGWWWWWWWWWWWGdk/kcJGGGGGGGGGGGJck" } },
        // that grew there
        new Prop { name = "Cristales azules", mat = Mat.Crystal, mount = Mount.Floor, shed = Blue, power = 1.9f, beat = Beat.Breath, looks = new[] { Gems(27, 26, "123", (9, 0, 118, 15, 2.6f), (19, 0, 62, 17, 2.7f), (5, 0, 142, 8, 1.9f), (23, 0, 40, 7, 1.8f), (14, 0, 91, 25, 3.7f), (17, 0, 76, 13, 2.2f)) } },
        new Prop { name = "Cristales violetas", mat = Mat.Crystal, mount = Mount.Ceiling, shed = Violet, power = 1.9f, beat = Beat.Breath, looks = new[] { Gems(25, 27, "456", (8, 27, 248, 15, 2.5f), (18, 27, 296, 17, 2.6f), (21, 27, 316, 8, 1.8f), (4, 27, 226, 8, 1.8f), (13, 27, 269, 26, 3.5f)) } },
        new Prop { name = "Cristales ámbar", mat = Mat.Crystal, mount = Mount.Wall, shed = Amber, power = 1.9f, beat = Beat.Breath, looks = new[] { Gems(22, 24, "789", (0, 7, -28, 13, 2.4f), (0, 18, 32, 14, 2.5f), (0, 3, -48, 7, 1.8f), (0, 21, 52, 6, 1.7f), (0, 12, 4, 21, 3.4f)) } },
        new Prop { name = "Hongos luminosos", mat = Mat.Wood, mount = Mount.Floor, shed = Teal, power = 1.6f, beat = Beat.Breath, looks = new[] { "......sSSSs......../....sSSWSSSSs....../...sSSSSSWSSSs...../..sSWSSSSSSSWSs..../..sssssssssssss..../.......TT........../.......TT....sSs.../.sSSs..TT..sSWSSs../sSWSSs.TT..sSSSSSs./ssssss.TT..ssssssss/..TT...TT.....TT.../..TT...TT.....TT.../...TT.TTTT...TT..../...TTTTTTTTTTT....." } },
    };
    public static Prop Any(string name) => Array.Find(All, p => p.name == name) ?? Array.Find(Lamps, p => p.name == name);

    // how much of its light it gives now, at the age of so many steps; `own` sets it apart from the others of its kind
    public float Now(int age, int own)
    {
        int t = age + (own & 1023); uint Dice(int k) { uint h = (uint)(k * 374761393 + own); h = (h ^ h >> 13) * 1274126177u; return (h ^ h >> 16) & 0xffff; }
        switch (beat)
        {
            case Beat.Tube: return Dice(t / 700) % 5 == 0 && Dice(t / 4) % 5 == 0 && t % 700 < 60 ? .25f : 1;       // (now and then it falters)
            case Beat.Blink: return t % 90 < 14 || t % 90 >= 24 && t % 90 < 38 ? 1 : .12f;
            case Beat.Alarm: return .15f + .85f * Mathf.Pow(.5f + .5f * Mathf.Sin(t * .11f), 2);
            case Beat.Breath: return .8f + .2f * Mathf.Sin(t * .035f);
            case Beat.Flame: return .9f + .1f * Mathf.Sin(t * .13f) * Mathf.Sin(t * .047f + 1) - (Dice(t / 5) % 9 == 0 ? .08f : 0);
            default: return 1;
        }
    }
}

public partial class Bodies
{
    // a lamp put at that place: it goes from there to the ceiling, the wall or the ground it is for, and is fixed to it; without any near, or where there is no
    // room for it, it is a loose object. Nothing when it does not fit at all
    public Body Hang(Vector2 cell, Prop prop)
    {
        const int Far = 220; int cx = Mathf.FloorToInt(cell.x), cy = Mathf.FloorToInt(cell.y); bool turned = false; (int x, int y) way = prop.mount switch { Prop.Mount.Ceiling => (0, 1), Prop.Mount.Floor => (0, -1), Prop.Mount.Wall => (-1, 0), _ => (0, 0) };
        bool Stands(int x, int y) => !grid.In(x, y) || grid.KindAt(x, y) == Kind.Static;
        if (prop.mount == Prop.Mount.Wall) for (int d = 1; d < Far; d++) { bool l = Stands(cx - d, cy), r = Stands(cx + d, cy); if (l) break; if (r) { turned = true; way = (1, 0); break; } }
        var s = prop.Draw(0, prop.mount == Prop.Mount.Wall ? turned : false); int ox = cx - s.W / 2, oy = cy - s.H / 2;
        bool Room(int X, int Y) { for (int v = 0; v < s.H; v++) for (int u = 0; u < s.W; u++) if (s.Has(u, v) && Stands(X + u, Y + v)) return false; return true; }
        // (pointed at the very ceiling, or in a corner: a little to the side it is for or away from it)
        for (int d = 0; d <= Mathf.Max(s.W, s.H) && !Room(ox, oy); d++) if (Room(ox - way.x * d, oy - way.y * d)) { ox -= way.x * d; oy -= way.y * d; }
        if (!Room(ox, oy)) return null;
        bool found = false; if (way != (0, 0)) { int x = ox, y = oy; for (int d = 0; d < Far && !found; d++) if (Room(x + way.x, y + way.y)) { x += way.x; y += way.y; } else found = true; if (found) (ox, oy) = (x, y); }
        var b = Create(s, prop.mat, new Vector2(ox + s.Mx, oy + s.My), PhysicsRotate.identity, Vector2.zero, 0, prop); b.turned = turned; if (found) Fix(b); Write(b); return b;
    }

    void Fix(Body b) { b.hung = true; b.physics.still = true; }
    public void Loosen(Body b) { if (!b.hung) return; b.hung = false; b.physics.still = false; b.physics.awake = true; }

    // whether what it is fixed to is still there: terrain, and not another object
    bool Anchored(Body b)
    {
        bool At(int x, int y) => !grid.In(x, y) || grid.KindAt(x, y) == Kind.Static && !grid.held[y * grid.W + x] && grid.Get(x, y) != Mat.Actor;
        foreach (var (x, y) in b.cells) if (b.prop.mount switch { Prop.Mount.Ceiling => At(x, y + 1), Prop.Mount.Floor => At(x, y - 1), _ => At(x - 1, y) || At(x + 1, y) }) return true;
        return false;
    }

    int looked;
    void Hangs()
    {
        bool look = ++looked % 12 == 0;
        for (int i = list.Count - 1; i >= 0; i--)
        {
            var b = list[i]; if (!b.hung) continue; bool falls = look && !Anchored(b);
            if (!falls) foreach (var blast in grid.blasts) if (Reached(blast, b) > .12f) { falls = true; break; }
            if (falls) Loosen(b);
        }
    }

    // their light, for the next picture, between those columns; and the cells of them that shine, as bright as they are now
    readonly List<int> lit = new List<int>();
    public void Shine(Color32[] pixels, Glow glow, int from, int to)
    {
        foreach (var b in list)
        {
            var p = b.prop; if (p == null || !p.Lamp || b.cells.Count == 0 || b.x1 < from - 200 || b.x0 > to + 200) continue;
            int whole = 0; foreach (byte t in b.shape.tone) if (Prop.Shines(t)) whole++; int n = 0; lit.Clear();
            for (int k = 0; k < b.cells.Count; k++) if (Prop.Shines(b.shape.tone[b.pixels[k]])) { n++; var (x, y) = b.cells[k]; int at = y / 4 * 4096 + x / 4; if (!lit.Contains(at)) lit.Add(at); }
            float now = n * 3 < p.Bulbs ? 0 : p.Now(b.age, b.id);                    // (with most of it broken off it is dead)
            for (int k = 0; k < b.cells.Count; k++)
            {
                var (x, y) = b.cells[k]; byte t = b.shape.tone[b.pixels[k]]; if (x < from || x >= to || !Prop.Shines(t)) continue; int i = y * grid.W + x; var c = Prop.LampPalette[t]; float by = .16f + .84f * now;
                pixels[i] = new Color32((byte)(c.r * by), (byte)(c.g * by), (byte)(c.b * by), 255);
            }
            if (now == 0) continue; var shed = new Vector3(p.shed.r, p.shed.g, p.shed.b) * (p.power * now);
            foreach (int at in lit) glow.Lamp(at % 4096 * 4, at / 4096 * 4, shed);
            if (p.beam.far == 0) continue;
            // the way it points, from the middle of what shines, until something is in it
            bool turned = b.turned; var turn = b.physics.rotation; float bx = turned ? -p.beam.x : p.beam.x, wx = turn.cos * bx - turn.sin * p.beam.y, wy = turn.sin * bx + turn.cos * p.beam.y, sx = 0, sy = 0; foreach (int at in lit) { sx += at % 4096 * 4 + 2; sy += at / 4096 * 4 + 2; } sx /= lit.Count; sy /= lit.Count;
            for (int d = 6; d < p.beam.far; d += 2)
            {
                int x = Mathf.FloorToInt(sx + wx * d), y = Mathf.FloorToInt(sy + wy * d); if (!grid.In(x, y) || d > 9 && grid.KindAt(x, y) == Kind.Static && grid.Get(x, y) != Mat.Actor && grid.Get(x, y) != Mat.Glass) break;
                if (d % 6 == 0) glow.Lamp(x, y, shed * (.8f * (1 - d / (float)p.beam.far)));
            }
        }
    }
}
