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
    static readonly MapKind[] Dug = { MapKind.Mine, MapKind.Asteroid, MapKind.Comet, MapKind.Geode, MapKind.Hollow };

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
            "CCCRCCCCRCCC",
            "CCCCROORCCCC",
            "CCCCOOOOCCCC",
            "CCCCOOOOCCCC",
            "CCCCROORCCCC",
            "CCCRCCCCRCCC",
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
            ".MMMMMM.",
            "TTTTTTTT",
            "TTTTTTTT",
            "TTTTTTTT",
            "TTTTTTTT",
            "TTTTTTTT",
            "TTTTTTTT",
            "TTTTTTTT",
            "TTTTTTTT",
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
        var w = new World(40, 30, 1, 5);
        w.Fill(0, 0, 0, 39, 1, 0, Mat.Hull);
        bool stood = StampProp(w, Props[0], 20, 2, Mat.Water);
        if (!stood) bad.Add("a barrel would not stand on a flat floor");
        if (StampProp(w, Props[0], 22, 2, Mat.Water)) bad.Add("a barrel was stamped into another");
        w.Carve(World.Center(16, 4, 0), 2 * World.S, 1);                // a shot through the barrel's side, low down
        w.WakeAll();
        for (int i = 0; i < 120; i++) w.Step();
        int spilled = 0; for (int x = 1; x < 16; x++) for (int y = 2; y < 20; y++) if (w.Get(x, y, 0) == Mat.Water) spilled++;
        if (stood && spilled < 5) bad.Add("a holed barrel kept its water (" + spilled + " cells out)");
        note = bad.Count == 0 ? Props.Length + " props are well formed, and a holed barrel spilled " + spilled + " water cells" : string.Join("; ", bad);
        return bad.Count == 0;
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
                if (ground >= 0 && StampProp(world, def, cx, ground + 1, def.contents == null ? Mat.Air : def.contents[Rand(0, def.contents.Length)])) break;
            }
    }

    // stamps a prop centred on x with its bottom (above any sunk rows) on row floor; false, and nothing written, when it doesn't fit:
    // its box above the floor must be open and most of its width must stand on something
    static bool StampProp(World w, PropDef d, int x, int floor, Mat contents)
    {
        int wide = d.art[0].Length, tall = d.art.Length, x0 = x - wide / 2, top = floor - d.sink + tall - 1, held = 0;
        for (int i = 0; i < wide; i++)
        {
            if (w.Blocks(x0 + i, floor - 1, 0)) held++;
            for (int y = floor; y <= top; y++) { var k = World.Info[(int)w.Get(x0 + i, y, 0)].kind; if (k == Kind.Solid || k == Kind.Powder || k == Kind.Liquid || !w.In(x0 + i, y, 0)) return false; }
        }
        if (held * 10 < wide * 7) return false;
        for (int j = 0; j < tall; j++)
            for (int i = 0; i < wide; i++)
            {
                char ch = d.art[j][i];
                if (ch == '.') continue;
                w.Fill(x0 + i, top - j, 0, x0 + i, top - j, 0, ch == '~' ? contents : Legend[ch]);
            }
        return true;
    }
}
