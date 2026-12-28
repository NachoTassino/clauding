using System;
using System.Collections.Generic;
using Core;
using Engine;

// The model of the player when he is pushed, thrown to the ground, and gets up: that it stays over the ground, as long and as low as it should be, and does not jump
partial class SelfTest
{
    void Lying()
    {
        const int X = 390; var stands = new List<string>(); int length = 0, height = 0, inside = 0, holes = 0; float leap = 0, least = 99;
        HashSet<(int x, int y)> before = null;
        HashSet<(int x, int y)> Now()
        {
            app.Pose(1 / 60f); var o = Outline(); var cells = new HashSet<(int x, int y)>(); int under = 0;
            for (int i = 0; i < o.Length; i++)
                if (o[i])
                {
                    var c = (x: app.player.Cx + Player.Wide / 2 - Figure.W / 2 + i % Figure.W, y: app.player.Cy + i / Figure.W - Figure.Below); cells.Add(c);
                    if (app.grid.KindAt(c.x, c.y) == Kind.Static && !app.grid.Holds(c.x, c.y) && app.grid.Get(c.x, c.y) != Mat.Actor) under++;
                }
            inside = Mathf.Max(inside, under);
            // how far the farthest cell of one is from the nearest of the other
            if (before != null)
                foreach (var (a, b) in new[] { (cells, before), (before, cells) })
                    foreach (var c in a)
                    {
                        if (b.Contains(c)) continue;
                        float near = float.MaxValue; foreach (var e in b) near = Mathf.Min(near, (c.x - e.x) * (c.x - e.x) + (c.y - e.y) * (c.y - e.y));
                        leap = Mathf.Max(leap, Mathf.Sqrt(near));
                    }
            return before = cells;
        }
        app.immortal = true;
        foreach (int faces in new[] { -1, 1 })
            foreach (int way in new[] { -1, 1 })
                foreach (bool sloped in new[] { false, true })
                {
                    Bare(); if (sloped) for (int k = 0; k < 40; k++) Fill(app.grid, Mat.Rock, X + 8 + k, 12, X + 8 + k, 12 + k / 2);
                    app.player.MoveTo(X - faces * 24, 12); for (int i = 0; i < 8; i++) { app.Step(faces); app.Pose(1 / 60f); }
                    app.player.MoveTo(X, 12); for (int i = 0; i < 30; i++) { app.Step(); app.Pose(1 / 60f); }
                    before = null; Now(); app.player.Fell(way); int steps = 0;
                    for (; steps < 300 && (app.player.Down || steps == 0); steps++)
                    {
                        app.Step(); var c = Now(); if (steps != 28 || !app.player.Down) continue;
                        int x0 = int.MaxValue, x1 = 0, y0 = int.MaxValue, y1 = 0; foreach (var (x, y) in c) { x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y); }
                        length = Mathf.Max(length, x1 - x0 + 1); if (!sloped) height = Mathf.Max(height, y1 - y0 + 1);
                        app.Draw(); for (int y = app.player.Cy; y < app.player.Cy + Player.Tall; y++) for (int x = app.player.Cx; x < app.player.Cx + Player.Wide; x++) if (app.grid.Get(x, y) == Mat.Actor) holes++;
                    }
                    for (int i = 0; i < 20; i++) { app.Step(); Now(); }
                    int tall = 0; foreach (var (_, y) in before) tall = Mathf.Max(tall, y - app.player.Cy + 1); least = Mathf.Min(least, tall); if (app.player.Down) stands.Add(faces + " " + way);
                }
        Add("thrown to the ground he lies along it and gets up, without a jump", stands.Count == 0 && length is >= 27 and <= 39 && height is >= 8 and <= 15 && inside <= 10 && leap <= 4.8f && holes == 0 && least >= 25,
            "face down, on his back, to each side, level and on a slope: " + length + " cells long, " + height + " high, at most " + inside + " in the ground, " + leap.ToString("0.0") + " the most his outline moves in a step, " + holes + " cells of his box left in the grid, " + least + " tall when he is up" + (stands.Count > 0 ? "; still down: " + string.Join(", ", stands) : ""));

        // pushed, he keeps his face to where it was, and his feet on the ground
        Bare(); app.player.MoveTo(X, 12); for (int i = 0; i < 8; i++) { app.Step(-1); app.Pose(1 / 60f); } for (int i = 0; i < 30; i++) { app.Step(); app.Pose(1 / 60f); }
        before = null; leap = 0; inside = 0; Now(); float facing = app.figure.Facing; app.player.Shove(2.2f, 0); int wide = 0;
        for (int i = 0; i < 40; i++) { app.Step(); var c = Now(); int x0 = int.MaxValue, x1 = 0; foreach (var (x, y) in c) if (y < app.player.Cy + 3) { x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); } wide = Mathf.Max(wide, x1 - x0 + 1); }
        Add("pushed, he braces his legs and does not turn round", app.figure.Facing == facing && wide >= 9 && leap <= 5.5f && inside <= 3, "his feet " + wide + " cells apart, " + leap.ToString("0.0") + " the most his outline moves in a step");
    }
}
