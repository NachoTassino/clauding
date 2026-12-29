using System.Collections.Generic;
using Core;
using Engine;

// The room of the checks: they were written for it, and count on where each thing is. It takes the left half of the real one.
public partial class SelfTest
{
    static int W => App.W; static int H => App.H;

    // a floor, walls, two basins and two ledges; on the left, a puddle and a bank of sand up to the pool
    void TestRoom()
    {
        void Fill(int x0, int y0, int x1, int y1, Mat m) { for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) app.grid.Set(x, y, m); }
        Fill(0, 0, W - 1, 11, Mat.Rock); Fill(0, 0, 3, H - 1, Mat.Rock); Fill(850, 0, 853, H - 1, Mat.Rock); Fill(W - 4, 0, W - 1, H - 1, Mat.Rock);
        Fill(120, 12, 127, 70, Mat.Rock); Fill(258, 12, 265, 70, Mat.Rock); Fill(128, 12, 257, 60, Mat.Water);
        Fill(330, 12, 335, 45, Mat.Rock); Fill(336, 12, 422, 30, Mat.Oil);
        Fill(4, 120, 90, 125, Mat.Rock); Fill(200, 160, 300, 165, Mat.Rock); Fill(220, 166, 280, 195, Mat.Sand);
        Fill(32, 12, 33, 14, Mat.Rock); Fill(67, 12, 68, 14, Mat.Rock); Fill(34, 12, 66, 14, Mat.Water);
        for (int x = 70; x < 120; x++) Fill(x, 12, x, Mathf.Min(x - 58, 61), Mat.Sand);
        // the rest of the room: a sand heap and wooden terrain at mid height, a deep pool on the right, oil and lava up high
        Fill(440, 90, 580, 97, Mat.Rock); Fill(470, 98, 550, 140, Mat.Sand);
        Fill(380, 200, 560, 209, Mat.Wood);
        Fill(640, 12, 649, 122, Mat.Rock); Fill(423, 12, 428, 45, Mat.Rock); Fill(650, 12, 849, 110, Mat.Water);
        Fill(120, 320, 330, 327, Mat.Rock); Fill(120, 328, 127, 350, Mat.Rock); Fill(323, 328, 330, 350, Mat.Rock); Fill(128, 328, 322, 342, Mat.Oil);
        Fill(620, 320, 760, 327, Mat.Rock); Fill(620, 328, 627, 350, Mat.Rock); Fill(753, 328, 760, 350, Mat.Rock); Fill(628, 328, 752, 340, Mat.Lava);
        app.player = new Player(app.grid, 14, 12);

        app.bodies = new Bodies(app.grid);
        app.bodies.Drop(new Vector2(296, 22), Prop.Crate);                     // one to push
        app.bodies.Drop(new Vector2(190, 66), 72, 8);                          // a plank on the pool, to stand on or cut
        foreach (var (x, y) in new[] { (30, 136), (52, 136), (41, 156) }) app.bodies.Drop(new Vector2(x, y), Prop.Crate);      // a small pile
        app.bodies.Drop(new Vector2(314, 24), Prop.Barrel); app.bodies.Drop(new Vector2(76, 138), Prop.Barrel);
        app.bodies.Drop(new Vector2(430, 223), Prop.Cold);  app.bodies.Drop(new Vector2(500, 223), Prop.Acid);
    }

    // the examples of the second half, each set going as he would, do what they are there to show
    void Shown()
    {
        var wrong = new List<string>(); var told = new List<string>(); int f = 236; void Is(string what, float got, float least) { told.Add(what + " " + got.ToString("0")); if (got < least) wrong.Add(what + " " + got.ToString("0")); }
        int In(Mat m, int x0, int x1) { int n = 0; for (int y = f; y < f + 60; y++) for (int x = x0; x <= x1; x++) if (app.grid.Get(x, y) == m) n++; return n; }
        int Lit(int x0, int x1) { int n = 0; for (int y = f; y < f + 30; y++) for (int x = x0; x <= x1; x++) if (app.grid.Get(x, y) == Mat.Diamond && app.grid.Life(x, y) > 0) n++; return n; }
        int Most(System.Func<int> of, int steps, System.Action<int> each) { int most = 0; for (int i = 0; i < steps; i++) { each(i); app.Step(); most = Mathf.Max(most, of()); } return most; }
        app.plan = null; app.Reset();
        Is("plasma in the lamp", Most(() => In(Mat.Plasma, 1744, 1799), 900, i => { for (int k = 0; k < 4; k++) app.grid.Electrify(1763 + (i + k * 5) % 18, f + 5 + k * 2); }), 60); Is("lava of its lid", In(Mat.Lava, 1740, 1803), 1);
        float before = 0, after = 0; int n0 = 0, n1 = 0; void Mean(ref float sum, ref int n) { for (int y = f; y < f + 60; y++) for (int x = 1900; x < 2020; x++) if (app.grid.Get(x, y) == Mat.Filings) { sum += x; n++; } }
        Mean(ref before, ref n0); int field = Most(() => In(Mat.Magnet, 1860, 1935), 900, i => { for (int k = 0; k < 4; k++) app.grid.Electrify(1851 + (i + k * 4) % 14, f + 1 + k * 3); }); Mean(ref after, ref n1); Is("magnetism of the coil", field, 15); Is("filings it pulls nearer, in tenths of a cell", (before / n0 - after / Mathf.Max(1, n1)) * 10, 10);
        app.Reset(); int left = 0, right = 0, held = 0; for (int i = 0; i < 1800; i++) { app.Step(); left = Mathf.Max(left, Lit(2170, 2185)); right = Mathf.Max(right, Lit(2262, 2277)); } for (int y = f; y < f + 16; y++) for (int x = 2056; x < 2072; x++) held += app.grid.Life(x, y);
        Is("diamond lit behind glass", left, 3); if (right > left / 2) wrong.Add("behind gold " + right); Is("charge in the atomic battery", held, 240);
        Diamonds = app.bodies.list.FindAll(b => b.mat == Mat.Diamond).Count; for (int x = 2524; x <= 2596; x++) for (int y = f + 28; y <= f + 31; y++) app.grid.Set(x, y, Mat.Air); for (int x = 2644; x <= 2696; x++) for (int y = f + 28; y <= f + 31; y++) app.grid.Set(x, y, Mat.Air); for (int x = 2751; x <= 2819; x++) for (int y = f + 28; y <= f + 31; y++) app.grid.Set(x, y, Mat.Air);
        for (int x = 3000; x <= 3060; x++) app.grid.Ignite(x, f + 9); app.grid.Ignite(3275, f + 20); int acid = In(Mat.Acid, 2644, 2696), stone = In(Mat.Rock, 3000, 3060); int heavy = Most(() => In(Mat.Heavy, 2520, 2600), 900, _ => { });
        Is("gas off marble", heavy, 60); Is("acid undone by ash", acid - In(Mat.Acid, 2644, 2696), acid * .7f); Is("obsidian of lava on snow", In(Mat.Obsidian, 2745, 2825), 30); Is("clay baked", In(Mat.Rock, 3000, 3060) - stone, 15); Is("diamonds of coal", app.bodies.list.FindAll(b => b.mat == Mat.Diamond).Count - Diamonds, 1);
        // the foundry: the wall of each crucible opened, its two metals make their alloy
        app.Reset(); var walls = new[] { (3425, 3508, Mat.Bronze), (3551, 3615, Mat.Brass), (3677, 3749, Mat.RoseGold), (3803, 3890, Mat.Sterling), (3929, 3987, Mat.Electrum), (4105, 4177, Mat.Cupronickel), (4231, 4289, Mat.Solder), (4357, 4449, Mat.Steel) };
        foreach (var (_, wall, _) in walls) for (int x = wall - 2; x <= wall + 5; x++) for (int y = f; y < f + 40; y++) if (app.grid.Get(x, y) == Mat.Dirt) app.grid.Set(x, y, Mat.Air);
        for (int i = 0; i < 2400; i++) app.Step(); foreach (var (x, _, m) in walls) Is(m + " in its crucible", In(m, x, x + 100) + In(Core.Material.All[(int)m].melts, x, x + 100), 1200);
        // the furnace: molten by itself; the copper let in; the lava out, or put out; and it is bronze
        int Basin(Mat m) { int n = 0; for (int y = 154; y < 184; y++) for (int x = 4404; x <= 4456; x++) if (app.grid.Get(x, y) == m) n++; return n; }
        Is("slag that the furnace melts", Basin(Mat.Alloy), 200); for (int x = 4404; x <= 4456; x++) for (int y = 168; y <= 169; y++) app.grid.Set(x, y, Mat.Air); for (int i = 0; i < 900; i++) app.Step(); app.grid.Contents(4430, 155, new int[Core.Material.All.Length], out _); told.Add(app.Mixed(4430, 155));
        for (int x = 4456; x <= 4462; x++) for (int y = 140; y <= 149; y++) app.grid.Set(x, y, Mat.Air); for (int i = 0; i < 3600; i++) app.Step(); Is("bronze of it once the lava ran out", Basin(Mat.Bronze), 200);
        Add("the examples of the new half do what they show", wrong.Count == 0, string.Join(", ", told) + (wrong.Count > 0 ? "; WRONG: " + string.Join(", ", wrong) : "")); app.plan = TestRoom;
    }
    int Diamonds;

    // the real one: all there is in it, still there and at rest after a minute; and the window that follows him
    void Sandbox()
    {
        app.plan = null; app.Reset();
        var hurt = new List<string>(); var was = new int[Core.Material.All.Length];
        for (int k = 0; k < was.Length; k++) was[k] = app.grid.Count((Mat)k);
        var clock = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < 3600; i++) app.Step();
        double ms = clock.Elapsed.TotalMilliseconds / 3600;
        for (int k = 1; k < was.Length; k++)
        {
            var kind = Core.Material.All[k].kind; int now = app.grid.Count((Mat)k);
            if (kind != Kind.Energy && (Mat)k != Mat.Barrier && (Mat)k < Mat.EyeBasalt && now < Mathf.Max(200, was[k] * .85f)) hurt.Add((Mat)k + " " + now + " of " + was[k]);
        }
        foreach (var prop in Prop.All) if (!app.bodies.list.Exists(b => b.prop == prop)) hurt.Add("no " + prop.name);
        foreach (var b in app.bodies.list) if (b.barrel != null && b.barrel.life < 100 || b.physics.linearVelocity.magnitude > .5f) hurt.Add((b.prop?.name ?? b.mat.ToString()) + " not at rest");
        Add("the sandbox has everything and keeps it", hurt.Count == 0 && ms < 8, app.bodies.list.Count + " objects, " + ms.ToString("0.0") + " ms a step" + (hurt.Count > 0 ? "; WRONG: " + string.Join(", ", hurt) : ""));

        Shown(); app.plan = null; app.Reset();

        // he is always in the window, and it never shows past the walls when the room is larger than it
        var told = new List<string>(); bool good = true;
        foreach (int x in new[] { 10, 400, 900, 1690 })
        {
            app.player.MoveTo(x, 60); app.Follow(10);
            var (left, top, scale) = app.View(); float at = left + (app.player.Cx + 5) * scale;
            bool inside = at >= 0 && at <= Screen.width && (W * scale <= Screen.width || left <= 0 && left + W * scale >= Screen.width); good &= inside;
            told.Add("at " + x + " he is " + (100 * at / Screen.width).ToString("0") + "% across" + (inside ? "" : " WRONG"));
        }
        app.far = true; var (l, _, small) = app.View(); app.far = false;
        Add("the window follows him", good && (small > 1 || l >= 0 || Screen.width < W), string.Join(", ", told) + "; the whole room at " + small + " pixel a cell");
        app.plan = TestRoom; app.Reset();
    }
}
