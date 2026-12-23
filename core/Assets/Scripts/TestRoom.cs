using System.Collections.Generic;
using Core;
using UnityEngine;

// The room of the checks: they were written for it, and count on where each thing is. It takes the left half of the real one.
public partial class SelfTest
{
    const int W = App.W, H = App.H;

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

    // the real one: all there is in it, still there and at rest after twenty seconds; and the window that follows him
    void Sandbox()
    {
        app.plan = null; app.Reset();
        var hurt = new List<string>(); var was = new int[Core.Material.All.Length];
        for (int k = 0; k < was.Length; k++) was[k] = app.grid.Count((Mat)k);
        var clock = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < 1200; i++) app.Step();
        double ms = clock.Elapsed.TotalMilliseconds / 1200;
        for (int k = 1; k < was.Length; k++)
        {
            var kind = Core.Material.All[k].kind; int now = app.grid.Count((Mat)k);
            if (kind != Kind.Energy && now < Mathf.Max(200, was[k] * .85f)) hurt.Add((Mat)k + " " + now + " of " + was[k]);
        }
        foreach (var prop in Prop.All) if (!app.bodies.list.Exists(b => b.prop == prop)) hurt.Add("no " + prop.name);
        foreach (var b in app.bodies.list) if (b.barrel != null && b.barrel.life < 100 || b.physics.linearVelocity.magnitude > .5f) hurt.Add((b.prop?.name ?? b.mat.ToString()) + " not at rest");
        Add("the sandbox has everything and keeps it", hurt.Count == 0 && ms < 8, app.bodies.list.Count + " objects, " + ms.ToString("0.0") + " ms a step" + (hurt.Count > 0 ? "; WRONG: " + string.Join(", ", hurt) : ""));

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
