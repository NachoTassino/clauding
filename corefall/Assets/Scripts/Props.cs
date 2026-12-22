using System;
using System.Collections.Generic;
using UnityEngine;

// Ambient props: barrels, crates, canisters, carts, rigs. Each is a picture drawn in characters and stamped into the
// world as cells, so it breaks, spills, burns and blows up by the world's own rules. To add or change one, edit Props.
public partial class Game
{
    class PropDef
    {
        public string name;
        public string[] art;               // top row first; every row the same length
        public MapKind[] kinds;            // where it turns up; null: everywhere
        public int minLayer, weight = 1;
        public Mat[] contents;             // what '~' is, one picked per prop
        public int sink;                   // bottom rows that go below the floor (a drill bit in the ground)
    }

    // what each character is; '.' leaves the cell as it was
    static readonly Dictionary<char, Mat> Legend = new Dictionary<char, Mat> {
        { '_', Mat.Air }, { 'D', Mat.Drum }, { 'C', Mat.Crate }, { 'M', Mat.Metal }, { 'R', Mat.Rust }, { 'G', Mat.Glass },
        { 'K', Mat.Crystal }, { 'O', Mat.Ore }, { 'g', Mat.Regolith }, { 'T', Mat.Tank }, { 'Y', Mat.O2Tank }, { 'B', Mat.CryoTank },
        { 'X', Mat.RadOre }, { 'S', Mat.Scrap },
    };

    static readonly MapKind[] Built = { MapKind.Derelict, MapKind.Wreck, MapKind.Mine, MapKind.Reactor, MapKind.Foundry, MapKind.Biodome };
    static readonly MapKind[] Dug = { MapKind.Mine, MapKind.Asteroid, MapKind.Comet, MapKind.Geode, MapKind.Brittle };

    static readonly string[] BarrelArt = {
        ".DDDDDDD.",
        "D~~~~~~~D",
        "D~~~~~~~D",
        "R~~~~~~~R",
        "D~~~~~~~D",
        "D~~~~~~~D",
        "D~~~~~~~D",
        "D~~~~~~~D",
        "R~~~~~~~R",
        "D~~~~~~~D",
        "D~~~~~~~D",
        ".DDDDDDD.",
    };

    static readonly PropDef[] Props = {
        new PropDef { name = "barrel", weight = 4, art = BarrelArt, contents = new[] { Mat.Water, Mat.Oil, Mat.Sludge } },
        new PropDef { name = "chemical barrel", weight = 3, minLayer = 1, art = BarrelArt, contents = new[] { Mat.Acid, Mat.Hydrazine, Mat.Cryo, Mat.Methane } },
        new PropDef { name = "steel crate", weight = 4, kinds = Built, art = new[] {
            "CCCCCCCCCCCC",
            "CRCCCCCCCCRC",
            "CCRCCCCCCRCC",
            "CCCRCCCCRCCC",
            "CCCCRCCRCCCC",
            "CCCCCRRCCCCC",
            "CCCCCRRCCCCC",
            "CCCCRCCRCCCC",
            "CCCRCCCCRCCC",
            "CCRCCCCCCRCC",
            "CRCCCCCCCCRC",
            "CCCCCCCCCCCC" } },
        new PropDef { name = "supply cache", kinds = Built, art = new[] {         // the glowing core is ore: blow it open for gold
            "CCCCCCCCCCCC",
            "CRCCCCCCCCRC",
            "CCRCCCCCCRCC",
            "CCCOOOOOOCCC",
            "CCCOOOOOOCCC",
            "CCCOOOOOOCCC",
            "CCCOOOOOOCCC",
            "CCCOOOOOOCCC",
            "CCCOOOOOOCCC",
            "CCRCCCCCCRCC",
            "CRCCCCCCCCRC",
            "CCCCCCCCCCCC" } },
        new PropDef { name = "gas canisters", weight = 2, kinds = new[] { MapKind.Derelict, MapKind.Wreck, MapKind.Reactor, MapKind.Biodome, MapKind.Mine }, art = new[] {
            ".MM....MM.",
            ".MM....MM.",
            "YYYY..BBBB",
            "YYYY..BBBB",
            "YYYY..BBBB",
            "YYYY..BBBB",
            "YYYY..BBBB",
            "YYYY..BBBB",
            "YYYY..BBBB",
            "YYYY..BBBB",
            "YYYY..BBBB",
            "YYYY..BBBB",
            "YYYY..BBBB",
            "RRRRRRRRRR" } },
        new PropDef { name = "fuel tank", weight = 2, kinds = new[] { MapKind.Derelict, MapKind.Wreck, MapKind.Mine, MapKind.Foundry }, art = new[] {
            "...MM...",
            ".MMMMMM.",
            "TTTTTTTT",
            "RRRRRRRR",
            "TTTTTTTT",
            "TTTTTTTT",
            "TTTTTTTT",
            "TTTTTTTT",
            "TTTTTTTT",
            "RRRRRRRR",
            "TTTTTTTT",
            ".MMMMMM." } },
        new PropDef { name = "ore cart", weight = 3, kinds = Dug, art = new[] {
            "R..............R",
            "RgOggggOgggOgggR",
            "RggOgggggOgggggR",
            "RRRRRRRRRRRRRRRR",
            ".RRRRRRRRRRRRRR.",
            "..MMM......MMM..",
            ".MM.MM....MM.MM.",
            "..MMM......MMM.." } },
        new PropDef { name = "drill rig", kinds = new[] { MapKind.Mine, MapKind.Asteroid, MapKind.Comet, MapKind.Geode }, sink = 3, art = new[] {
            "....MMMMMMMMMMMMMMMM....",
            "....M..............M....",
            "....M.....MMMM.....M....",
            "....M....MMMMMM....M....",
            "....M....MMKKMM....M....",
            "....M....MMMMMM....M....",
            "....M.....MMMM.....M....",
            "....M......MM......M....",
            "....MM.....MM.....MM....",
            "....M.M....MM....M.M....",
            "....M..M...MM...M..M....",
            "....M...M..MM..M...M....",
            "....M....M.MM.M....M....",
            "....M.....MMMM.....M....",
            "....M......MM......M....",
            "TTT.M.....MMMM.....M....",
            "TTT.M.....MMMM.....M....",
            "TTT.M......MM......M....",
            "TTT.M......MM......M....",
            "MMMMMMMMMMMMMMMMMMMMMMMM",
            "...........MM...........",
            "...........MM...........",
            "............M..........." } },
        new PropDef { name = "reactor cell", minLayer = 2, kinds = new[] { MapKind.Reactor, MapKind.Foundry, MapKind.Derelict }, art = new[] {
            "MMMMMMMMMMMM",
            "MGGGGGGGGGGM",
            "MGXXXXXXXXGM",
            "MGXXXXXXXXGM",
            "MGXXXXXXXXGM",
            "MGGGGGGGGGGM",
            "MMMMMMMMMMMM",
            "MRMRMRMRMRMM",
            "MMMMMMMMMMMM",
            ".MM......MM." } },
    };

    // self-test: every picture is well formed, and a shot barrel spills what it holds
    public static bool PropsCheck(out string note)
    {
        var bad = new List<string>();
        foreach (var p in Props)
        {
            foreach (var row in p.art)
            {
                if (row.Length != p.art[0].Length) bad.Add(p.name + " has rows of different lengths");
                foreach (char ch in row) if (ch != '.' && !(ch == '~' && p.contents != null) && !Legend.ContainsKey(ch)) bad.Add(p.name + " uses '" + ch + "'");
            }
        }
        var w = new World(40, 30, 5);
        w.Fill(0, 0, 0, 39, 1, 0, Mat.Hull);
        bool stood = StampProp(w, Props[0], 20, 2, Mat.Water);
        if (!stood) bad.Add("a barrel would not stand on a flat floor");
        if (StampProp(w, Props[0], 22, 2, Mat.Water)) bad.Add("a barrel was stamped into another");
        w.Carve(World.Center(16, 4, 0), 2 * World.S, 10);                // a shot through the barrel's side, low down
        w.WakeAll();
        for (int i = 0; i < 120; i++) w.Step();
        int spilled = 0; for (int x = 1; x < 16; x++) for (int y = 2; y < 20; y++) if (w.Get(x, y, 0) == Mat.Water) spilled++;
        if (stood && spilled < 5) bad.Add("a holed barrel kept its water (" + spilled + " cells out)");
        note = bad.Count == 0 ? Props.Length + " props are well formed, and a holed barrel spilled " + spilled + " water cells" : string.Join("; ", bad);
        return bad.Count == 0;
    }

    // ---------- background decor ----------
    // pictures painted behind the cells: never in the way, never broken. Same character pictures, own palette.
    enum Anchor { Floor, Ceiling, Wall }
    public static int[,] decorStats = new int[10, 2];       // per kind: painted columns hung on a solid cell, and how many of them later building cut away
    // art is a fixed picture; make draws a new one each time (natural or stretchable shapes), from the level's random numbers
    class DecorDef { public string name; public string[] art; public Func<System.Random, string[]> make; public MapKind[] kinds; public Anchor anchor; public int minLayer, weight = 1;
        public bool solid;                  // made of cells of the host matter instead of painted
        public bool falls; public Mat debris = Mat.Rubble;       // painted: when its hold goes, some of it comes down as this loose matter instead of just going
    }
    static string[] ArtOf(DecorDef d, System.Random r) => d.make != null ? d.make(r) : d.art;

    // a blank canvas, and the canvas as picture rows
    static char[,] Canvas(int wide, int tall) { var g = new char[tall, wide]; for (int y = 0; y < tall; y++) for (int x = 0; x < wide; x++) g[y, x] = '.'; return g; }
    static string[] Picture(char[,] g)
    {
        var rows = new string[g.GetLength(0)];
        for (int y = 0; y < rows.Length; y++) { var s = new char[g.GetLength(1)]; for (int x = 0; x < s.Length; x++) s[x] = g[y, x]; rows[y] = new string(s); }
        return rows;
    }

    // hanging rock teeth: a ragged base and tapering spikes of random length, each lit down its left side
    static string[] Stalactites(System.Random r, int lo = 18, int hi = 40)
    {
        int wide = r.Next(20, 40), tall = r.Next(lo, hi);
        var g = Canvas(wide, tall);
        for (int x = 0; x < wide; x++) for (int y = 0, b = 1 + r.Next(3); y < b; y++) g[y, x] = 'r';
        for (int x = r.Next(0, 3); x < wide - 2; )
        {
            int w = r.Next(3, 7), len = r.Next(tall / 3, tall + 1), mid = x + w / 2;
            for (int y = 0; y < len; y++)
            {
                int across = Mathf.Max(1, Mathf.RoundToInt(w * (1 - (float)y / len)));
                for (int i = 0; i < across; i++) { int X = mid - across / 2 + i; if (X >= 0 && X < wide) g[y, X] = i == 0 && across > 1 ? 'q' : 'r'; }
            }
            x += w + r.Next(0, 4);
        }
        return Picture(g);
    }

    // a blast door taller than a person: frame, hazard bands top and bottom, a seam down the middle and a status light
    static string[] Door(System.Random r)
    {
        int wide = r.Next(18, 24), tall = r.Next(30, 38);
        var g = Canvas(wide, tall);
        for (int y = 0; y < tall; y++)
            for (int x = 0; x < wide; x++)
            {
                bool frame = x < 2 || x >= wide - 2 || y < 2 || y >= tall - 2, band = y >= 2 && y < 5 || y >= tall - 5 && y < tall - 2;
                g[y, x] = frame ? 'f' : band ? ((x + y) / 2 % 2 == 0 ? 'w' : 'k') : x == wide / 2 ? 'v' : 'p';
            }
        g[7, wide - 5] = g[7, wide - 4] = g[8, wide - 5] = g[8, wide - 4] = 's';
        for (int x = 3; x < wide - 3; x++) g[tall / 2, x] = 'f';
        return Picture(g);
    }

    // a run of pipes under a ceiling: brackets hold a thick and a thin pipe, each lit on top, and a cable sags beneath
    static string[] Pipes(System.Random r)
    {
        int wide = r.Next(30, 64), tall = 14;
        var g = Canvas(wide, tall);
        for (int x = 0; x < wide; x++)
        {
            if (x % 12 == 3) for (int y = 0; y < 9; y++) g[y, x] = 'f';
            g[2, x] = 'h'; g[3, x] = g[4, x] = 'i'; g[5, x] = 'j';            // thick pipe
            g[7, x] = 'h'; g[8, x] = 'j';                                   // thin pipe
            if (x % 12 == 3) g[3, x] = g[4, x] = g[7, x] = 'f';
            int sag = Mathf.RoundToInt(Mathf.Sin(Mathf.PI * x / (wide - 1)) * 4);
            g[9 + sag, x] = 'c';
        }
        return Picture(g);
    }

    // a clutch of creature eggs of different sizes on a bed of their growth
    static string[] Eggs(System.Random r)
    {
        int wide = r.Next(24, 36), tall = 20;
        var g = Canvas(wide, tall);
        for (int n = r.Next(3, 6), k = 0; k < n; k++)
        {
            float rx = r.Next(3, 7), ry = rx * 1.3f + r.Next(0, 3), cx = r.Next((int)rx, wide - (int)rx), cy = tall - 3 - ry;
            for (int y = 0; y < tall; y++)
                for (int x = 0; x < wide; x++)
                {
                    float dx = (x - cx) / rx, dy = (y - cy) / ry, d = dx * dx + dy * dy;
                    if (d > 1) continue;
                    float core = (x - cx + rx * .25f) * (x - cx + rx * .25f) / (rx * rx) + (y - cy + ry * .2f) * (y - cy + ry * .2f) / (ry * ry);
                    g[y, x] = d > .7f ? 'e' : core < .12f ? 'y' : 'o';
                }
        }
        for (int x = 0; x < wide; x++) for (int y = tall - 2 - (x % 5 == 0 ? 1 : 0); y < tall; y++) g[y, x] = 'm';
        return Picture(g);
    }

    // id -> colour and glow; 1 and 14 take the level's rock colour and 4 its accent (see PaintDecor)
    static readonly (char ch, Color col, float glow)[] DecorPalette = {
        ('\0', default, 0),
        ('r', default, 0),                               // rock, the level's own
        ('p', new Color(.22f, .24f, .30f), 0),           // panel face
        ('f', new Color(.12f, .13f, .17f), 0),           // panel frame
        ('l', default, 1.2f),                            // light strip, the level's accent
        ('s', new Color(.15f, .75f, .70f), .9f),         // screen
        ('v', new Color(.04f, .04f, .06f), 0),           // vent
        ('i', new Color(.42f, .40f, .44f), 0),           // pipe
        ('e', new Color(.55f, .40f, .50f), 0),           // egg shell
        ('y', new Color(.80f, .95f, .30f), .35f),        // egg, the glowing heart
        ('w', new Color(.85f, .65f, .10f), 0),           // warning yellow
        ('k', new Color(.06f, .06f, .07f), 0),           // warning black
        ('c', new Color(.10f, .09f, .12f), 0),           // cable
        ('m', new Color(.30f, .12f, .25f), 0),           // membrane, the creatures' growth
        ('q', default, 0),                               // rock, lit edge
        ('h', new Color(.66f, .64f, .70f), 0),           // pipe, lit top
        ('j', new Color(.20f, .19f, .23f), 0),           // pipe, underside
        ('o', new Color(.36f, .46f, .20f), .08f),        // egg flesh, seen through the shell
    };
    static readonly MapKind[] Organic = { MapKind.Biodome, MapKind.Geode, MapKind.Asteroid, MapKind.Comet, MapKind.Mine };

    static string[] Flip(string[] art) { var a = (string[])art.Clone(); Array.Reverse(a); return a; }

    static readonly DecorDef[] Decor = {
        new DecorDef { name = "wall panel", weight = 3, kinds = Built, anchor = Anchor.Wall, art = new[] {
            "ffffffffffffffff",
            "fppppppppppppppf",
            "fpssssssppvvvvpf",
            "fpssssssppvvvvpf",
            "fpssssssppvvvvpf",
            "fpppppppppvvvvpf",
            "fppppppppppppppf",
            "fpllllllllllllpf",
            "fppppppppppppppf",
            "fpwkwkwkwkwkwkpf",
            "fppppppppppppppf",
            "ffffffffffffffff" } },
        new DecorDef { name = "pipe run", weight = 2, kinds = Built, anchor = Anchor.Ceiling, make = Pipes, falls = true, debris = Mat.Scrap },
        new DecorDef { name = "blast door", kinds = Built, anchor = Anchor.Floor, make = Door },
        new DecorDef { name = "creature eggs", weight = 2, kinds = Organic, minLayer = 1, anchor = Anchor.Floor, make = Eggs },
        new DecorDef { name = "stalactites", weight = 3, kinds = Dug, anchor = Anchor.Ceiling, solid = true, make = r => Stalactites(r, 6, 13) },
        new DecorDef { name = "stalagmites", weight = 2, kinds = Dug, anchor = Anchor.Floor, solid = true, make = r => Flip(Stalactites(r, 6, 13)) },
    };

    // the palette's level colours: rock from the kind's rock, light strips in its accent
    void PaintDecor()
    {
        var cols = new Vector4[32];                       // the size of _DecorCol in Terrain.cginc
        for (int i = 1; i < DecorPalette.Length; i++)
        {
            var (ch, c, glow) = DecorPalette[i];
            if (ch == 'r') c = World.Info[(int)theme.rock].color * .8f;
            if (ch == 'q') c = World.Info[(int)theme.rock].color * 1.1f;
            if (ch == 'l') c = theme.accent;
            cols[i] = new Vector4(c.r, c.g, c.b, glow);
        }
        Shader.SetGlobalVectorArray("_DecorCol", cols);
    }

    static byte DecorId(char ch) { for (int i = 1; i < DecorPalette.Length; i++) if (DecorPalette[i].ch == ch) return (byte)i; return 0; }

    // a few decor pictures in the room around c (half sizes in metres), on its floor, from its ceiling or on the open wall
    // hall: a built room with a back wall; in a cave, wall pictures would float in the dark
    // Every picture on a floor or ceiling goes through the same steps, whatever it is: cut to the columns that have a hold (Trim), then
    // either grown as cells of the host material (solid) or painted and mounted on those holds (Mounts.cs), so that it goes when they do.
    void PlaceDecor(Vector2 c, float halfW, float halfH, int count, bool hall)
    {
        var pool = new List<DecorDef>(Array.FindAll(Decor, d => d.minLayer <= depth && (d.kinds == null || Array.IndexOf(d.kinds, mapKind) >= 0) && (hall || d.anchor != Anchor.Wall)));
        int total = 0; foreach (var d in pool) total += d.weight;
        if (total == 0) return;
        for (int n = 0; n < count; n++)
            for (int tries = 0; tries < 6; tries++)
            {
                int pick = Rand(0, total); var def = pool[0];
                foreach (var d in pool) { if (pick < d.weight) { def = d; break; } pick -= d.weight; }
                var art = ArtOf(def, rng);
                int x = Cell(c.x + Span(-halfW, halfW) * .8f), y = Cell(c.y + Span(-halfH, halfH) * .6f), tall = art.Length, top;
                var here = Wc(x, y); if (world.Blocks(here.x, here.y, 0)) continue;
                int[] hold = null;
                if (def.anchor == Anchor.Floor) { int g = Scan(x, y, -1, 120); if (g < 0) continue; top = g + tall; }
                else if (def.anchor == Anchor.Ceiling) { int g = Scan(x, y, 1, 120); if (g < 0) continue; top = g; }
                else top = y + tall / 2;
                if (def.anchor != Anchor.Wall && (art = Trim(art, def.anchor == Anchor.Ceiling, x, top, out hold)) == null) continue;
                if (def.solid) { StampSolid(art, x, top, hold); break; }
                if (StampDecor(world, art, x, top, Wc)) { if (hold != null) MountDecor(def, art, x, top, hold); break; }
            }
    }

    // The columns of a floor or ceiling picture that have something solid to stand on or hang from, and the cell holding each (-1: cut
    // away). A picture with less than half of its columns held is not placed. The hold is checked across the whole width, as in Terraria.
    string[] Trim(string[] art, bool ceiling, int x, int top, out int[] hold)
    {
        int wide = art[0].Length, x0 = x - wide / 2, y = ceiling ? top : top - art.Length, kept = 0, have = 0;
        hold = new int[wide];
        for (int i = 0; i < wide; i++)
        {
            bool content = false; foreach (var row in art) if (row[i] != '.') { content = true; break; }
            if (content) have++;
            var s = Wc(x0 + i, y);
            hold[i] = content && world.In(s.x, s.y, 0) && world.Blocks(s.x, s.y, 0) ? s.y * world.W + s.x : -1;
            if (hold[i] >= 0) kept++;
        }
        if (have == 0 || kept * 2 < have) return null;
        var rows = new string[art.Length];
        for (int j = 0; j < rows.Length; j++) { var ch = art[j].ToCharArray(); for (int i = 0; i < wide; i++) if (hold[i] < 0) ch[i] = '.'; rows[j] = new string(ch); }
        return rows;
    }

    // a picture made of cells, in the matter it hangs from or stands on (rock grows rock, ice grows ice): the world's own rules then hold it,
    // break it and drop it, and a brittle host makes brittle spikes
    void StampSolid(string[] art, int x, int top, int[] hold)
    {
        int wide = art[0].Length, x0 = x - wide / 2;
        for (int i = 0; i < wide; i++)
        {
            if (hold[i] < 0) continue;
            var host = world.Get(hold[i] % world.W, hold[i] / world.W, 0);
            if (host == Mat.Hull || host == Mat.Bedrock || World.Info[(int)host].kind != Kind.Solid) host = palRock;
            if (host == Mat.Rock) host = Mat.LooseRock;             // spikes are the loose kind: they break off
            for (int j = 0; j < art.Length; j++)
            {
                if (art[j][i] == '.') continue;
                var cell = Wc(x0 + i, top - j);
                if (world.Get(cell.x, cell.y, 0) == Mat.Air) world.Fill(cell.x, cell.y, 0, cell.x, cell.y, 0, host);
            }
        }
    }

    // each held column of a painted picture is one mount: it goes (and may fall) when its own hold goes, so a broken ceiling erodes the picture
    void MountDecor(DecorDef def, string[] art, int x, int top, int[] hold)
    {
        int wide = art[0].Length, x0 = x - wide / 2;
        for (int i = 0; i < wide; i++)
        {
            if (hold[i] < 0) continue;
            var pics = new List<int>();
            for (int j = 0; j < art.Length; j++) if (art[j][i] != '.') { var cell = Wc(x0 + i, top - j); pics.Add(cell.y * world.W + cell.x); }
            world.Hold(new[] { hold[i] }, pics.ToArray(), def);
            decorStats[(int)mapKind, 0]++;
        }
    }

    // a lantern hung by its ring from one cell: its light and its picture go when the cell does, and its oil spills
    class HungLantern { public (Vector2, Color, float) light; }
    public int LanternCount => lanternCount; int lanternCount;
    static readonly string[] Lantern = { "..c..", ".kkk.", ".kyk.", ".kyk.", ".kkk." };
    void HangLantern(int x, int tip)
    {
        if (!StampDecor(world, Lantern, x, tip - 1, Wc)) return;
        AddLight(P(x * World.S, (tip - 4) * World.S), new Color(1f, .7f, .3f), 6, 1.4f);
        var pics = new List<int>();
        for (int j = 0; j < Lantern.Length; j++) for (int i = 0; i < 5; i++) if (Lantern[j][i] != '.') { var cell = Wc(x - 2 + i, tip - 1 - j); pics.Add(cell.y * world.W + cell.x); }
        lanternCount++;
        var root = Wc(x, tip);
        world.Hold(new[] { root.y * world.W + root.x }, pics.ToArray(), new HungLantern { light = lamps[lamps.Count - 1] });
    }

    // a mount lost its hold: the picture goes, and where it falls (a pipe run) some of it comes down as loose matter
    void DecorLost(Mount m, bool sweep)
    {
        var def = m.owner as DecorDef;
        if (m.owner is HungLantern lantern)
        {
            lamps.Remove(lantern.light); lanternCount--;
            if (!sweep) for (int k = 0; k < m.pics.Length; k += 4) world.Shed(m.pics[k], Mat.Oil);
        }
        foreach (int p in m.pics) { world.ClearDecor(p); if (!sweep && def != null && def.falls && p % 3 == 0) world.Shed(p, def.debris); }
        if (sweep) decorStats[(int)mapKind, 1]++;
    }

    // paints a decor picture centred on x with its top row at top; false when it would cover other decor
    // to: turns a room-frame cell onto the world (a room facing another way round a planetoid); none: the world's own cells
    static bool StampDecor(World w, string[] art, int x, int top, System.Func<int, int, Vector2Int> to = null)
    {
        Vector2Int At(int X, int Y) => to == null ? new Vector2Int(X, Y) : to(X, Y);
        int wide = art[0].Length, x0 = x - wide / 2;
        for (int j = 0; j < art.Length; j++) for (int i = 0; i < wide; i++) { var c = At(x0 + i, top - j); if (w.DecorAt(c.x, c.y) != 0) return false; }
        for (int j = 0; j < art.Length; j++)
            for (int i = 0; i < wide; i++)
                if (art[j][i] != '.') { var c = At(x0 + i, top - j); w.SetDecor(c.x, c.y, DecorId(art[j][i])); }
        return true;
    }

    // self-test: decor pictures (drawn ones, twenty times each) are well formed and painting one changes no cell of the world
    public static bool DecorCheck(out string note)
    {
        var bad = new List<string>();
        var r = new System.Random(4);
        if (DecorPalette.Length > 32) bad.Add("the decor palette outgrew _DecorCol");
        foreach (var d in Decor)
            for (int n = 0; n < (d.make != null ? 20 : 1); n++)
            {
                var art = ArtOf(d, r);
                foreach (var row in art)
                {
                    if (row.Length != art[0].Length) bad.Add(d.name + " has rows of different lengths");
                    foreach (char ch in row) if (ch != '.' && DecorId(ch) == 0) bad.Add(d.name + " uses '" + ch + "'");
                }
            }
        var w = new World(40, 40, 2);
        w.Fill(0, 0, 0, 39, 5, 0, Mat.Rock); w.Fill(10, 6, 0, 20, 12, 0, Mat.Water);
        var before = new Mat[40 * 40]; for (int i = 0; i < before.Length; i++) before[i] = w.Get(i % 40, i / 40, 0);
        bool painted = StampDecor(w, Decor[0].art, 16, 20), again = StampDecor(w, Decor[0].art, 18, 21);
        int changed = 0; for (int i = 0; i < before.Length; i++) if (w.Get(i % 40, i / 40, 0) != before[i]) changed++;
        if (!painted || again) bad.Add("decor painted " + painted + ", painted over itself " + again);
        if (changed > 0) bad.Add(changed + " cells changed under decor");
        note = bad.Count == 0 ? Decor.Length + " decor pictures are well formed, and painting one left every cell as it was" : string.Join("; ", bad);
        return bad.Count == 0;
    }

    // for the harness (--showroom): every prop on a flat floor and every decor picture above them, lit, around the player
    public void Showroom()
    {
        int cx = World.C(player.pos.x), fy = World.C(player.pos.y), half = Cell(17), high = Cell(8);
        world.Fill(cx - half, fy - 6, 0, cx + half, fy - 1, 0, Mat.Rock);
        world.Fill(cx - half, fy, 0, cx + half, fy + high, 0, Mat.Air);
        for (int x = cx - half; x <= cx + half; x++) for (int y = fy; y <= fy + high; y++) world.SetDecor(x, y, 0);
        const int gap = 6, middle = 34;                                // between props, and left free for the player
        int row = middle - gap; foreach (var p in Props) row += p.art[0].Length + gap;
        int at = cx - row / 2;
        for (int i = 0; i < Props.Length; i++)
        {
            int wide = Props[i].art[0].Length;
            if (i == Props.Length / 2) at += middle - gap;
            StampProp(world, Props[i], at + wide / 2, fy, Props[i].contents == null ? Mat.Air : Props[i].contents[0]);
            at += wide + gap;
        }
        var arts = Array.ConvertAll(Decor, d => ArtOf(d, rng));
        row = -8; foreach (var a in arts) row += a[0].Length + 8;
        at = cx - row / 2;
        foreach (var a in arts) { StampDecor(world, a, at + a[0].Length / 2, fy + Cell(7)); at += a[0].Length + 8; }
        for (int k = -2; k <= 2; k++) AddLight(P(player.pos.x + k * 6, player.pos.y + 4), Color.white, 11);
        world.WakeAll();
    }

    List<PropDef> PropsHere() => new List<PropDef>(Array.FindAll(Props, p => p.minLayer <= depth && (p.kinds == null || Array.IndexOf(p.kinds, mapKind) >= 0)));

    // a few props on the floor of a room around c, chosen by weight from what this kind and layer allow
    void PlaceProps(Vector2 c, float halfWidth, int count)
    {
        var pool = PropsHere();
        int total = 0; foreach (var p in pool) total += p.weight;
        if (total == 0) return;
        for (int n = 0; n < count; n++)
            for (int tries = 0; tries < 6; tries++)
            {
                int pick = Rand(0, total); var def = pool[0];
                foreach (var p in pool) { if (pick < p.weight) { def = p; break; } pick -= p.weight; }
                int cx = Cell(c.x + Span(-halfWidth, halfWidth) * .8f), ground = Scan(cx, Cell(c.y), -1);
                if (ground >= 0 && StampProp(world, def, cx, ground + 1, def.contents == null ? Mat.Air : def.contents[Rand(0, def.contents.Length)], Wc)) break;
            }
    }

    // stamps a prop centred on x with its bottom (above any sunk rows) on row floor; false, and nothing written, when it doesn't fit:
    // its box above the floor must be open, most of its width must stand on something, and it must not bridge a gap wider
    // than three cells (so it never caps a shaft)
    static bool StampProp(World w, PropDef d, int x, int floor, Mat contents, System.Func<int, int, Vector2Int> to = null)
    {
        Vector2Int At(int X, int Y) => to == null ? new Vector2Int(X, Y) : to(X, Y);
        int wide = d.art[0].Length, tall = d.art.Length, x0 = x - wide / 2, top = floor - d.sink + tall - 1, held = 0, gap = 0;
        for (int i = 0; i < wide; i++)
        {
            var under = At(x0 + i, floor - 1);
            if (w.Blocks(under.x, under.y, 0)) { held++; gap = 0; }
            else if (++gap > 3) return false;
            for (int y = floor; y <= top; y++) { var c = At(x0 + i, y); if (!w.In(c.x, c.y, 0)) return false; var k = World.Info[(int)w.Get(c.x, c.y, 0)].kind; if (k == Kind.Solid || k == Kind.Powder || k == Kind.Liquid) return false; }
        }
        if (held * 10 < wide * 7) return false;
        for (int j = 0; j < tall; j++)
            for (int i = 0; i < wide; i++)
            {
                char ch = d.art[j][i];
                if (ch == '.') continue;
                var c = At(x0 + i, top - j);
                w.Fill(c.x, c.y, 0, c.x, c.y, 0, ch == '~' ? contents : Legend[ch]);
            }
        return true;
    }
}
