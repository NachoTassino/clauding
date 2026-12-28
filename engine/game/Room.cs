using System.Collections.Generic;
using Core;
using Engine;

// The sandbox as it starts: a place to try everything, on four floors. On the ground, a pool of each liquid and of each powder; over
// it, the objects and the panes; then the gases and the experiments; and at the top, the solids, each in the same seven shapes.
public partial class App
{
    // the names over what there is, in cells
    public readonly List<(float x, float y, string text)> signs = new List<(float x, float y, string text)>();

    // Pools and chambers of what does not last by itself: cement sets, molten metal cools, gas fades. As long as most of it is there it
    // is kept as it was; emptied or blown up, it is let go
    readonly List<(Mat m, int x0, int y0, int x1, int y1)> kept = new List<(Mat m, int x0, int y0, int x1, int y1)>();
    int steps;
    void Keep()
    {
        if (++steps % 20 != 0) return;
        foreach (var (m, x0, y0, x1, y1) in kept)
        {
            int there = 0;
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) if (grid.Get(x, y) == m) there++;
            // (once another molten metal has come into it, it is let go: they are to mix, and set)
            bool alloys = false; if (Core.Material.All[(int)m].sets != Mat.Air) for (int y = y0; y <= y1 && !alloys; y++) for (int x = x0; x <= x1; x++) { var o = grid.Get(x, y); if (o != m && Core.Material.All[(int)o].sets != Mat.Air) { alloys = true; break; } }
            bool most = !alloys && there * 2 >= (x1 - x0 + 1) * (y1 - y0 + 1);
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) grid.calm[y * W + x] = most;
            if (!most) continue;
            var turns = Core.Material.All[(int)m].sets != Mat.Air ? Core.Material.All[(int)m].sets : m == Mat.Cement ? Mat.Rock : m == Mat.Freezing ? Mat.Frost : m == Mat.Steam ? Mat.Water : m == Mat.AcidVapour ? Mat.Acid : Mat.Air;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    var now = grid.Get(x, y);
                    if (now == m) { if (grid.KindAt(x, y) == Kind.Liquid && Core.Material.All[(int)m].life > 0) grid.SetLife(x, y, Core.Material.All[(int)m].life); }
                    else if ((now == Mat.Air || now == turns) && !grid.Holds(x, y)) grid.Set(x, y, m);
                }
        }
    }

    static int line; static int Ground => H == Level.H ? line : H > 484 ? 1508 : 56; const int First = 140, Second = 236, Third = 334;      // where he stands on each floor
    (int x, int y) Home => level != null ? (Here(Level.Cell(level.map.start)).x - Player.Wide / 2, Here(Level.Cell(level.map.start)).y) : H > 484 ? (Wide / 2 - 5, Ground) : (90, Ground);

    void Gallery()
    {
        void Fill(int x0, int y0, int x1, int y1, Mat m) { for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) grid.Set(x, y, m); }
        void Box(int x0, int y0, int x1, int y1, Mat m, int thick) { Fill(x0, y0, x1, y0 + thick - 1, m); Fill(x0, y1 - thick + 1, x1, y1, m); Fill(x0, y0, x0 + thick - 1, y1, m); Fill(x1 - thick + 1, y0, x1, y1, m); }
        void Sign(float x, float y, string text) => signs.Add((x, y, text));

        Fill(0, 0, W - 1, Ground - 1, Mat.Rock); Fill(0, 0, 3, H - 1, Mat.Rock); Fill(W - 4, 0, W - 1, H - 1, Mat.Rock);
        // the floors, with holes to fly through, and at the left a stair from one to the next
        foreach (int top in new[] { First, Second, Third })
            foreach (var (from, to) in new[] { (64, 415), (456, 1255), (1296, 2095), (2136, 2935), (2976, 3375), (3416, 4055), (4096, 4655) }) Fill(from, top - 6, to, top - 1, Mat.Rock);
        for (int y = Ground + 22, n = 0; y < Third; y += 22, n++) Fill(n % 2 == 0 ? 4 : 36, y - 4, n % 2 == 0 ? 27 : 59, y - 1, Mat.Rock);

        // the pools. What eats or sets off its neighbours has a bed of its own, and the hot ones stand together
        int at = 130;
        foreach (var m in new[] { Mat.Oil, Mat.Water, Mat.Brine, Mat.Mercury, Mat.Freezing, Mat.Acid, Mat.Molecular, Mat.Cement, Mat.Lava, Mat.Molten, Mat.MoltenGlass, Mat.Sand, Mat.Salt, Mat.Filings, Mat.Thermite, Mat.Gunpowder, Mat.Sodium, Mat.Blood })
        {
            if (m == Mat.Sand) at += 24;                    // the powders, apart
            if (m == Mat.Acid || m == Mat.Molecular) Fill(at - 4, Ground - 44, at + 67, Ground - 1, Mat.Glass);
            Fill(at, Ground - 40, at + 63, Ground - 1, Mat.Air);
            Fill(at, Ground - 40, at + 63, Ground - 3, m);
            if (Core.Material.All[(int)m].life > 0 || m == Mat.Freezing) kept.Add((m, at, Ground - 40, at + 63, Ground - 3));
            Sign(at + 32, Ground + 20, NameOf(m));
            at += 80;
        }
        Sign(1600, Ground + 40, "Zona libre");

        // the solids: a large square, a ball, a beam, a post, two smaller squares and a wedge, of each
        int left = 80;
        foreach (var m in new[] { Mat.Rock, Mat.Coal, Mat.Ice, Mat.Crystal, Mat.Wood, Mat.Metal, Mat.Glass })
        {
            int b = Third + 38;
            Fill(left, b, left + 55, b + 55, m);
            for (int y = -16; y <= 16; y++) for (int x = -16; x <= 16; x++) if (x * x + y * y <= 16 * 17) grid.Set(left + 78 + x, b + 39 + y, m);
            Fill(left + 62, b, left + 125, b + 7, m);
            Fill(left + 132, b, left + 138, b + 55, m);
            Fill(left + 105, b + 38, left + 120, b + 53, m);
            Fill(left + 109, b + 18, left + 116, b + 25, m);
            for (int y = 0; y < 56; y++) for (int x = 0; x < 28; x++) if (x * 2 >= y) grid.Set(left + 146 + x, b + y, m);
            Sign(left + 87, b - 10, NameOf(m));
            left += 230;
        }

        // the gases, each in a chamber of glass
        left = 80;
        foreach (var m in new[] { Mat.Smoke, Mat.Steam, Mat.Fumes, Mat.Heavy, Mat.Oxygen, Mat.AcidVapour })
        {
            Box(left, Second, left + 45, Second + 45, Mat.Glass, 3); Fill(left + 3, Second + 3, left + 42, Second + 42, m);
            kept.Add((m, left + 3, Second + 3, left + 42, Second + 42));
            Sign(left + 23, Second + 55, m == Mat.Fumes ? "Inflamable" : m == Mat.Heavy ? "Pesado" : NameOf(m));
            left += 55;
        }
        Works(Fill, Sign);
        // the panes, between the first floor and the next
        foreach (var (x, thick, m, text) in new[] { (1130, 4, Mat.Glass, "Vidrio fino"), (1190, 14, Mat.Glass, "Vidrio grueso"), (1340, 3, Mat.Ice, "Hielo fino"), (1400, 12, Mat.Ice, "Hielo grueso") })
        { Fill(x, First, x + thick - 1, First + 49, m); Sign(x + thick / 2, First + 60, text); }

        player = new Player(grid, 90, Ground);
        bodies = new Bodies(grid);
        bodies.Drop(new Vector2(110, Ground + 4), Prop.Of(Item.Rock)); bodies.Drop(new Vector2(122, Ground + 4), Prop.Of(Item.Rock));
        bodies.Drop(new Vector2(1640, Ground + 13.5f), Prop.Dummy);
        // the objects: crates, a barrel of each kind out of reach of the others, a loose block of each solid, and a chain of barrels
        foreach (var (x, y) in new[] { (100, 0), (122, 0), (111, 20) }) bodies.Drop(new Vector2(x, First + 10 + y), Prop.Crate);
        Sign(111, First + 52, "Cajas");
        foreach (var (x, prop) in new[] { (210, Prop.Barrel), (375, Prop.Cold), (540, Prop.Acid) }) { bodies.Drop(new Vector2(x, First + 9), prop); Sign(x, First + 58, prop.name.Replace("Barril ", "B. ")); }
        at = 640;
        foreach (var m in new[] { Mat.Rock, Mat.Coal, Mat.Ice, Mat.Crystal, Mat.Wood, Mat.Metal, Mat.Glass }) { bodies.Drop(new Vector2(at, First + 12), 24, 24, m); at += 45; }
        Sign(775, First + 40, "Bloques sueltos");
        for (int k = 0; k < 4; k++) bodies.Drop(new Vector2(1540 + k * 24, First + 9), Prop.Barrel);
        bodies.Drop(new Vector2(1660, First + 10), Prop.Crate);
        Sign(1580, First + 58, "Barriles en cadena");
        East(Fill, Box, Sign); Foundry(Fill, Sign); Lighting(Fill, Sign);
    }

    // the second half: the stones and minerals, their powders, and the two energies, with the same four floors
    void East(System.Action<int, int, int, int, Mat> Fill, System.Action<int, int, int, int, Mat, int> Box, System.Action<float, float, string> Sign)
    {
        // the pools. Phosphorus lies under water, or it would burn
        int at = 1730;
        foreach (var m in new[] { Mat.Soil, Mat.Gravel, Mat.Ash, Mat.Snow, Mat.Sulphur, Mat.Phosphorus, Mat.GoldDust, Mat.SilverDust, Mat.CopperDust, Mat.DiamondDust, Mat.MoltenGold, Mat.MoltenSilver, Mat.MoltenCopper })
        {
            Fill(at, Ground - 40, at + 63, Ground - 1, Mat.Air); Fill(at, Ground - 40, at + 63, m == Mat.Phosphorus ? Ground - 16 : Ground - 3, m); if (m == Mat.Phosphorus) Fill(at, Ground - 15, at + 63, Ground - 3, Mat.Water);
            if (Core.Material.All[(int)m].kind == Kind.Liquid) kept.Add((m, at, Ground - 40, at + 63, Ground - 3));
            Sign(at + 32, Ground + 20, NameOf(m)); at += 80;
        }
        // fungus, its dust and its gas
        Fill(2800, Ground, 2850, Ground + 17, Mat.Fungus); Fill(2865, Ground, 2915, Ground + 9, Mat.FungusDust); Box(2930, Ground, 2975, Ground + 45, Mat.Glass, 3); Fill(2933, Ground + 3, 2972, Ground + 42, Mat.FungusGas);
        kept.Add((Mat.FungusGas, 2933, Ground + 3, 2972, Ground + 42)); Sign(2857, Ground + 32, NameOf(Mat.Fungus));
        // pollen comes down over its floor, and is made again up there
        Box(3110, Ground, 3155, Ground + 45, Mat.Glass, 3); Fill(3113, Ground + 3, 3152, Ground + 42, Mat.Pollen); kept.Add((Mat.Pollen, 3113, Ground + 3, 3152, Ground + 42)); Sign(3132, Ground + 56, NameOf(Mat.Pollen));
        // what the structures are made of
        { int x = 2986; foreach (var m in new[] { Mat.Resin, Mat.Plating, Mat.Concrete, Mat.Rusted, Mat.Tile, Mat.Hewn, Mat.Glazed, Mat.Sill }) { Fill(x, Ground, x + 17, Ground + 17, m); x += 20; } Sign(3064, Ground + 32, "Estructuras"); }
        Sign(3180, Ground + 40, "Zona libre");

        // the solids, a square, a ball, a beam and two smaller squares of each
        int left = 1730;
        foreach (var m in new[] { Mat.Dirt, Mat.Clay, Mat.Granite, Mat.Marble, Mat.Obsidian, Mat.Gold, Mat.Silver, Mat.Copper, Mat.Diamond, Mat.Uranium })
        {
            int b = Third + 38;
            Fill(left, b, left + 55, b + 55, m); for (int y = -16; y <= 16; y++) for (int x = -16; x <= 16; x++) if (x * x + y * y <= 16 * 17) grid.Set(left + 78 + x, b + 39 + y, m);
            Fill(left + 62, b, left + 125, b + 7, m); Fill(left + 105, b + 38, left + 120, b + 53, m); Fill(left + 109, b + 18, left + 116, b + 25, m);
            Sign(left + 62, b - 10, NameOf(m)); left += 166;
        }

        Doings(Fill, Box, Sign);
        // the objects: a loose block of each
        at = 1740; foreach (var m in new[] { Mat.Dirt, Mat.Clay, Mat.Granite, Mat.Marble, Mat.Obsidian, Mat.Gold, Mat.Silver, Mat.Copper, Mat.Diamond, Mat.Uranium }) { bodies.Drop(new Vector2(at, First + 12), 24, 24, m); at += at > 2020 && at < 2100 ? 105 : 45; }
        Sign(1920, First + 40, "Minerales sueltos");
        // panes that crack
        foreach (var (x, thick, m, text) in new[] { (2300, 5, Mat.Obsidian, "Obsidiana fina"), (2380, 4, Mat.Marble, "Mármol fino") }) { Fill(x, First, x + thick - 1, First + 49, m); Sign(x + thick / 2, First + 60, text); }
        bodies.Drop(new Vector2(3180, Ground + 13.5f), Prop.Dummy); bodies.Drop(new Vector2(3300, Ground + 10), Prop.Crate);
    }

    // the third part: more metals, and the alloys they make molten
    void Foundry(System.Action<int, int, int, int, Mat> Fill, System.Action<float, float, string> Sign)
    {
        var metals = new[] { Mat.Tin, Mat.Zinc, Mat.Lead, Mat.Nickel, Mat.Bronze, Mat.Brass, Mat.RoseGold, Mat.Sterling, Mat.Electrum, Mat.Cupronickel, Mat.Solder, Mat.Steel };
        // the pools: the dust of each, and then each molten. The names at two heights, as the pools are narrow
        int at = 3425, n = 0;
        foreach (int kind in new[] { (int)Mat.TinDust, (int)Mat.MoltenTin })
            for (int k = 0; k < metals.Length; k++, n++, at += 53)
            {
                var m = (Mat)(kind + k); Fill(at, Ground - 40, at + 35, Ground - 1, Mat.Air); Fill(at, Ground - 40, at + 35, Ground - 3, m);
                if (kind == (int)Mat.MoltenTin) kept.Add((m, at, Ground - 40, at + 35, Ground - 3));
                Sign(at + 18, Ground + (n % 2 == 0 ? 20 : 34), NameOf(m));
            }

        // the solids, a square, a ball, a beam and a smaller square of each; and a loose block
        for (int k = 0; k < metals.Length; k++)
        {
            int left = k < 6 ? 3425 + k * 104 : 4105 + (k - 6) * 98, b = Third + 38; var m = metals[k];
            Fill(left, b, left + 39, b + 39, m); for (int y = -12; y <= 12; y++) for (int x = -12; x <= 12; x++) if (x * x + y * y <= 12 * 13) grid.Set(left + 58 + x, b + 27 + y, m);
            Fill(left + 46, b, left + 84, b + 7, m); Fill(left + 74, b + 15, left + 84, b + 25, m); Sign(left + 42, b - 10, NameOf(m));
            bodies.Drop(new Vector2(3440 + k * 45, First + 12), 24, 24, m);
        }
        Sign(3690, First + 40, "Metales sueltos");

        Crucibles(Fill, Sign);
    }

    // ---- what the materials do to one another, each a small work of its own. They are told where each was in the first room, and in another go where `moved` says
    readonly List<(int x0, int x1, int dx, int dy)> moved = new List<(int x0, int x1, int dx, int dy)>();
    (int dx, int dy) Moved(int x) { foreach (var m in moved) if (x >= m.x0 && x <= m.x1) return (m.dx, m.dy); return (0, 0); }
    void Lay(int x, int y, Mat m) { var (dx, dy) = Moved(x); grid.Set(x + dx, y + dy, m); }
    void Recalls(int x, int y, Mat m) { var (dx, dy) = Moved(x); grid.Recall(x + dx, y + dy, m); }
    void Hold(Mat m, int x0, int y0, int x1, int y1) { var (dx, dy) = Moved(x0); kept.Add((m, x0 + dx, y0 + dy, x1 + dx, y1 + dy)); }

    void Works(System.Action<int, int, int, int, Mat> Fill, System.Action<float, float, string> Sign)
    {
        // electricity: a bar from a crystal down into water and over another crystal
        Fill(470, Second, 473, Second + 34, Mat.Glass); Fill(570, Second, 573, Second + 34, Mat.Glass); Fill(474, Second, 569, Second + 26, Mat.Water);
        Fill(490, Second + 12, 496, Second + 62, Mat.Metal); Fill(497, Second + 56, 640, Second + 62, Mat.Metal); Fill(620, Second + 20, 640, Second + 55, Mat.Crystal);
        Sign(560, Second + 74, "Electricidad");
        // gunpowder: a trail that is a fuse, to a heap by a wall of wood
        Fill(680, Second, 830, Second + 1, Mat.Gunpowder); Fill(812, Second + 2, 836, Second + 17, Mat.Gunpowder); Fill(850, Second, 855, Second + 40, Mat.Wood);
        Sign(765, Second + 50, "Mecha y pólvora");
        // vessels that communicate: full on one side only, with a stopper to break
        Fill(890, Second, 1000, Second + 3, Mat.Glass); foreach (int x in new[] { 890, 925, 962, 997 }) Fill(x, Second + (x == 925 || x == 962 ? 16 : 4), x + 3, Second + 55, Mat.Glass);
        Fill(929, Second + 13, 961, Second + 16, Mat.Glass); Fill(894, Second + 4, 924, Second + 52, Mat.Water); Fill(925, Second + 4, 928, Second + 15, Mat.Ice);
        Sign(945, Second + 65, "Vasos comunicantes");
        // thermite over a floor of metal, with a pool under it
        Fill(1050, Second, 1056, Second + 34, Mat.Rock); Fill(1130, Second, 1136, Second + 34, Mat.Rock); Fill(1057, Second, 1129, Second + 10, Mat.Water); Fill(1050, Second + 35, 1136, Second + 39, Mat.Metal); Fill(1075, Second + 40, 1110, Second + 47, Mat.Thermite);
        Sign(1093, Second + 68, "Termita");
        // to burn
        Fill(1190, Second, 1240, Second + 12, Mat.Coal); Fill(1198, Second + 13, 1232, Second + 22, Mat.Wood); Fill(1206, Second + 23, 1224, Second + 30, Mat.Wood);
        Sign(1215, Second + 45, "Fuego");
        // ice over a basin, to melt, or to salt with the heap beside it
        Fill(1330, Second, 1335, Second + 34, Mat.Rock); Fill(1420, Second, 1425, Second + 34, Mat.Rock); Fill(1336, Second, 1419, Second + 14, Mat.Water); Fill(1330, Second + 35, 1425, Second + 42, Mat.Ice); Fill(1428, Second, 1450, Second + 9, Mat.Salt);
        Sign(1378, Second + 62, "Hielo y sal");
        // to pull with magnetism, and sand for glass
        Fill(1485, Second, 1545, Second + 12, Mat.Filings); Sign(1515, Second + 32, "Magnetismo");
        Fill(1590, Second, 1670, Second + 14, Mat.Sand); Sign(1630, Second + 32, "Arena y rayos");

    }

    void Doings(System.Action<int, int, int, int, Mat> Fill, System.Action<int, int, int, int, Mat, int> Box, System.Action<float, float, string> Sign)
    {
        // ---- what they do
        int f = Second;
        // a lamp: a chamber of oxygen with a crystal on it, and stone over it to melt. A spark on the crystal, when it is full, makes plasma
        Fill(1740, f, 1743, f + 40, Mat.Glass); Fill(1800, f, 1803, f + 40, Mat.Glass); Fill(1744, f, 1799, f + 3, Mat.Glass); Fill(1744, f + 4, 1799, f + 34, Mat.Oxygen); Fill(1744, f + 35, 1799, f + 40, Mat.Rock); Fill(1762, f + 4, 1781, f + 13, Mat.Crystal); Hold(Mat.Oxygen, 1744, f + 14, 1799, f + 34);
        Sign(1772, f + 55, "Lámpara de plasma");
        // a coil: a crystal, a bar of copper, and filings to pull
        Fill(1850, f, 1865, f + 15, Mat.Crystal); Fill(1866, f + 6, 1925, f + 11, Mat.Copper); Fill(1920, f + 12, 1925, f + 40, Mat.Copper); Fill(1935, f, 1985, f + 7, Mat.Filings);
        Sign(1915, f + 55, "Electroimán de cobre");
        // uranium beside a crystal: it fills it by itself, little by little, until it lets go
        Fill(2025, f, 2040, f + 15, Mat.Uranium); Fill(2056, f, 2071, f + 15, Mat.Crystal); Sign(2048, f + 40, "Pila atómica");
        // two shields before two diamonds: glass lets it by, gold does not
        Fill(2215, f, 2232, f + 17, Mat.Uranium); Fill(2196, f, 2199, f + 40, Mat.Glass); Fill(2170, f, 2185, f + 24, Mat.Diamond); Fill(2248, f, 2251, f + 40, Mat.Gold); Fill(2262, f, 2277, f + 24, Mat.Diamond);
        Sign(2224, f + 55, "Radiación: vidrio y oro");
        // mirrors: two plates of silver, aslant, to fire a laser at
        for (int k = 0; k < 40; k++) { Fill(2340 + k, f + 10 + k, 2347 + k, f + 10 + k, Mat.Silver); Fill(2430 + k, f + 49 - k, 2437 + k, f + 49 - k, Mat.Silver); } Fill(2340, f, 2343, f + 9, Mat.Glass); Fill(2473, f, 2476, f + 9, Mat.Glass);
        Sign(2408, f + 66, "Espejos de plata");
        // marble in a basin, with acid over it, on a pane of glass to break
        Box(2520, f, 2600, f + 50, Mat.Glass, 4); Fill(2524, f + 4, 2596, f + 14, Mat.Marble); Fill(2524, f + 28, 2596, f + 31, Mat.Glass); Fill(2524, f + 32, 2596, f + 44, Mat.Acid); Sign(2560, f + 62, "Mármol y ácido");
        // ash and acid
        Box(2640, f, 2700, f + 50, Mat.Glass, 4); Fill(2644, f + 4, 2696, f + 16, Mat.Ash); Fill(2644, f + 28, 2696, f + 31, Mat.Glass); Fill(2644, f + 32, 2696, f + 40, Mat.Acid); Sign(2670, f + 62, "Ceniza y ácido");
        // lava over snow, with a stopper of earth to shoot at
        Fill(2745, f, 2750, f + 44, Mat.Granite); Fill(2820, f, 2825, f + 44, Mat.Granite); Fill(2751, f, 2819, f + 16, Mat.Snow); Fill(2751, f + 28, 2819, f + 31, Mat.Dirt); Fill(2751, f + 32, 2819, f + 40, Mat.Lava); Sign(2785, f + 58, "Lava y nieve");
        // to burn: sulphur, whose smoke eats; and clay, which fire bakes
        Fill(2865, f, 2920, f + 12, Mat.Sulphur); Sign(2892, f + 34, "Azufre"); Fill(3000, f, 3060, f + 9, Mat.Coal); Fill(3005, f + 10, 3055, f + 24, Mat.Clay); Sign(3030, f + 42, "Arcilla al fuego");
        // loose earth, with water over it on a board to break, for it to pack; and coal round gunpowder, to press
        Fill(3110, f, 3115, f + 30, Mat.Rock); Fill(3190, f, 3195, f + 30, Mat.Rock); Fill(3116, f, 3189, f + 8, Mat.Soil); Fill(3116, f + 14, 3189, f + 16, Mat.Wood); Fill(3116, f + 17, 3189, f + 28, Mat.Water); Sign(3152, f + 48, "Tierra y agua");
        Fill(3240, f, 3310, f + 40, Mat.Coal); Fill(3255, f + 6, 3295, f + 34, Mat.Gunpowder); Sign(3275, f + 58, "Carbón y presión");

    }

    void Crucibles(System.Action<int, int, int, int, Mat> Fill, System.Action<float, float, string> Sign)
    {
        // crucibles: two metals kept molten, in what the alloy takes of each, and a wall of earth between them for one shot to open
        int n = 0;
        foreach (var (alloy, a, b, share) in new[] { (Mat.Bronze, Mat.MoltenCopper, Mat.MoltenTin, 88f), (Mat.Brass, Mat.MoltenCopper, Mat.MoltenZinc, 67), (Mat.RoseGold, Mat.MoltenGold, Mat.MoltenCopper, 75), (Mat.Sterling, Mat.MoltenSilver, Mat.MoltenCopper, 92.5f), (Mat.Electrum, Mat.MoltenGold, Mat.MoltenSilver, 60),
            (Mat.Cupronickel, Mat.MoltenCopper, Mat.MoltenNickel, 75), (Mat.Solder, Mat.MoltenTin, Mat.MoltenLead, 60), (Mat.Steel, Mat.Molten, Mat.Coal, 98) })
        {
            int x = n < 5 ? 3425 + n * 126 : 4105 + (n - 5) * 126, f = Second, wall = x + 4 + Mathf.RoundToInt(share * .9f); n++;
            Fill(x, f, x + 100, f + 31, Mat.Granite); Fill(x + 4, f + 4, x + 96, f + 31, Mat.Air);
            Fill(x + 4, f + 4, wall - 1, f + 27, a); Fill(wall, f + 4, wall + 2, f + 31, Mat.Dirt); Fill(wall + 3, f + 4, x + 96, f + 27, b);
            Hold(a, x + 4, f + 4, wall - 1, f + 27); if (b != Mat.Coal) Hold(b, wall + 3, f + 4, x + 96, f + 27);
            Sign(x + 50, f + 48, NameOf(alloy));
        }

        // a furnace: slag, of copper with too much tin, over lava that melts it through the wall; and on a board of earth the copper it lacks to be
        // bronze. At the foot, a stopper of earth to let the lava out, for it to cool
        int o = moved.Count > 0 ? Oven : 4400, g = First; Fill(o, g, o + 60, g + 44, Mat.Granite); Fill(o + 4, g, o + 60, g + 9, Mat.Lava); Fill(o + 57, g, o + 60, g + 9, Mat.Dirt); Fill(o + 4, g + 14, o + 56, g + 44, Mat.Air);
        for (int k = 0; k < 212; k++) { int x = o + 4 + k % 53, y = g + 14 + k / 53; Lay(x, y, Mat.Slag); Recalls(x, y, k % 5 == 2 ? Mat.Tin : Mat.Copper); }
        Fill(o + 4, g + 28, o + 56, g + 29, Mat.Dirt); for (int k = 0; k < 126; k++) Lay(o + 9 + k % 42, g + 30 + k / 42, Mat.CopperDust);
        Sign(o + 30, g + 60, "Horno para corregir");
        // and a heap of the dust of slag, and a block of it
        Fill(4500, g, 4540, g + 9, Mat.SlagDust); Fill(4570, g, 4609, g + 39, Mat.Slag); Sign(4552, g + 52, NameOf(Mat.Slag));
    }

    // the fourth: a cave with its lights, another each time (see Caves.cs)
    void Lighting(System.Action<int, int, int, int, Mat> Fill, System.Action<float, float, string> Sign)
    {
        Cave(4696, Ground, W - 5, H - 1); bodies.Strew(4700, Ground, W - 8, H - 4, Prop.Lamps, 15); Sign(4676, Ground + 24, "Cueva al azar");
    }
}
