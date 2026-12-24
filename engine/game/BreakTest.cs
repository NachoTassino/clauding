using System.Collections.Generic;
using Core;
using Engine;

// The checks of what breaks when it is struck.
public partial class SelfTest
{
    void Brittle()
    {
        Falls();
        Ragged();
        Window();
        Tank();
        Barged();
        Twice();
    }

    // a bar of glass that lands on two blocks at once is struck twice in the same step, and the second blow finds it in pieces
    void Twice()
    {
        int complaints = 0; void Heard(string what, string where, LogType kind) { if (kind != LogType.Log) complaints++; }
        Application.logMessageReceived += Heard; int broken = 0;
        for (int go = 0; go < 6; go++)
        {
            Bare(); foreach (int x in new[] { 350, 450 }) app.bodies.Drop(new Vector2(x, 28), 32, 32, Mat.Metal); for (int i = 0; i < 60; i++) app.Step();
            app.bodies.Drop(new Vector2(400, 150), 130, 14, Mat.Glass); for (int i = 0; i < 60; i++) app.Step(); if (app.bodies.list.Count > 3) broken++;
        }
        Application.logMessageReceived -= Heard;
        // on a dummy, which has no weight, it breaks as on the ground
        int On(bool dummy) { Bare(); if (dummy) Dummy(400); app.bodies.Drop(new Vector2(400, dummy ? 80 : 53), 32, 32, Mat.Glass); for (int i = 0; i < 40; i++) app.Step(); return app.bodies.list.Count - (dummy ? 1 : 0); }
        int ground = On(false), post = On(true);
        Add("struck twice at once, glass breaks and nothing complains", complaints == 0 && broken == 6 && ground > 1 && post > 1, broken + " of 6 broken, " + complaints + " complaints; from 25 cells up, " + ground + " pieces on the ground and " + post + " on a dummy");
    }

    // glass breaks from lower than ice, and neither from a step's height; what breaks is still most of it there
    void Falls()
    {
        (float pieces, float kept) Drop(Mat m, int height)
        {
            float pieces = 0, kept = 0;
            for (int go = 0; go < 3; go++)
            {
                Bare();
                app.bodies.Drop(new Vector2(400, 28 + height), 32, 32, m);
                for (int i = 0; i < 100; i++) app.Step();
                pieces += app.bodies.list.Count / 3f;
                foreach (var b in app.bodies.list) kept += b.shape.Count / 3072f;
            }
            return (pieces, kept);
        }
        var told = new List<string>();
        var glass = new Dictionary<int, (float pieces, float kept)>(); var ice = new Dictionary<int, (float pieces, float kept)>();
        foreach (int h in new[] { 5, 15, 40, 160 })
        {
            glass[h] = Drop(Mat.Glass, h); ice[h] = Drop(Mat.Ice, h);
            told.Add(h + " cells: glass " + glass[h].pieces.ToString("0.0") + ", ice " + ice[h].pieces.ToString("0.0"));
        }
        bool good = glass[5].pieces == 1 && ice[5].pieces == 1 && glass[15].pieces > 2 && ice[15].pieces == 1 && glass[160].pieces >= 5 && ice[160].pieces >= 5 && glass[40].pieces > ice[40].pieces;
        Add("glass breaks from lower than ice", good && glass[160].kept > .55f && ice[160].kept > .55f,
            "pieces of a block dropped from " + string.Join("; ", told) + "; in objects still, glass " + (glass[160].kept * 100).ToString("0") + "% and ice " + (ice[160].kept * 100).ToString("0") + "%");
    }

    // no clean cuts: between two shards no straight line of any length; and each pixel is in one of them, or dust
    void Ragged()
    {
        var s = new Shape(60, 60);
        for (int y = 0; y < 60; y++) for (int x = 0; x < 60; x++) s.Add(x, y, 0);
        int longest = 0, fewest = 99, lost = 0;
        for (int go = 0; go < 20; go++)
        {
            var shards = Bodies.Shards(s, new Vector2(30, 0), 200, out var dust);
            fewest = Mathf.Min(fewest, shards.Count);
            var whose = new int[3600]; int n = dust.Count;
            for (int k = 0; k < shards.Count; k++)
            {
                var (part, px, py) = shards[k]; n += part.Count;
                for (int v = 0; v < part.H; v++) for (int u = 0; u < part.W; u++) if (part.Has(u, v)) whose[(py + v) * 60 + px + u] = k + 1;
            }
            lost += 3600 - n;
            // a side of a shard that goes on along the same column, or row, inside the block
            for (int a = 1; a < 59; a++)
                foreach (bool turned in new[] { false, true })
                    for (int b = 0, run = 0, last = 0; b < 60; b++)
                    {
                        int here = whose[turned ? a * 60 + b : b * 60 + a], next = whose[turned ? (a + 1) * 60 + b : b * 60 + a + 1];
                        run = here != 0 && next == 0 && (here == last || run == 0) ? run + 1 : 0; last = here; longest = Mathf.Max(longest, run);
                    }
        }
        Add("shards have no clean cuts", longest <= 16 && fewest >= 5 && lost == 0, "in 20 blocks of 60 x 60 the longest straight side is " + longest + " cells, never fewer than " + fewest + " shards, " + lost + " cells lost");
    }

    // a block thrown through a pane that is part of the room: it goes on, and nothing of the pane is left hanging
    void Window()
    {
        var told = new List<string>(); bool good = true;
        foreach (var m in new[] { Mat.Glass, Mat.Ice, Mat.Wood })
        {
            Bare();
            Fill(app.grid, m, 400, 12, 405, 130);
            int was = app.grid.Count(m);
            var block = app.bodies.Drop(new Vector2(330, 80), 22, 22, Mat.Metal);
            block.physics.linearVelocity = new Vector2(24, 4);
            float far = 0;
            for (int i = 0; i < 150; i++) { app.Step(); far = Mathf.Max(far, block.physics.position.x * 10); }
            int hanging = 0;
            for (int y = 13; y < 131; y++) for (int x = 400; x < 406; x++) if (app.grid.Get(x, y) == m && !app.grid.Holds(x, y) && app.grid.Get(x, y - 1) == Mat.Air && app.grid.Get(x, y + 1) == Mat.Air && app.grid.Get(x - 1, y) == Mat.Air && app.grid.Get(x + 1, y) == Mat.Air) hanging++;
            bool through = far > 420; good &= through == (m != Mat.Wood) && (m == Mat.Wood ? app.grid.Count(m) == was : hanging == 0);
            told.Add(m + (through ? " lets it through" : " stops it") + ", " + app.bodies.list.Count + " objects" + (m != Mat.Wood && hanging > 0 ? ", " + hanging + " cells HANG" : ""));
        }
        Add("a block goes through a pane and not through a board", good, string.Join("; ", told));
    }

    // he goes through a thin pane at a run, and through a thin floor from a height; not through one as thick as he is wide
    void Barged()
    {
        var told = new List<string>(); bool good = true;
        foreach (var (m, thick, breaks) in new[] { (Mat.Glass, 2, true), (Mat.Glass, 5, true), (Mat.Glass, 9, true), (Mat.Glass, 10, false), (Mat.Glass, 16, false), (Mat.Ice, 2, true), (Mat.Ice, 6, false), (Mat.Wood, 2, false) })
        {
            // a run at a pane
            Bare(); Fill(app.grid, m, 400, 12, 399 + thick, 90); app.player.MoveTo(330, 12);
            for (int i = 0; i < 90; i++) app.Step(1);
            bool ran = app.player.Cx > 400 + thick;
            // standing against it first, and only then walking
            Bare(); Fill(app.grid, m, 400, 12, 399 + thick, 90); app.player.MoveTo(390, 12);
            for (int i = 0; i < 60; i++) app.Step(1);
            bool leaned = app.player.Cx > 391;
            // a fall on a floor of it, and standing on one
            Bare(); Fill(app.grid, Mat.Rock, 380, 60, 385, 90); Fill(app.grid, Mat.Rock, 440, 60, 445, 90); Fill(app.grid, m, 386, 60, 439, 59 + thick); app.player.MoveTo(405, 60 + thick);
            for (int i = 0; i < 60; i++) app.Step();
            bool sank = app.player.Cy < 59; app.player.MoveTo(405, 200);
            for (int i = 0; i < 120; i++) app.Step();
            bool fell = app.player.Cy < 58;
            bool right = ran == breaks && !leaned && !sank && fell == breaks; good &= right;
            told.Add((right ? "" : "WRONG ") + m + " " + thick + ": " + (ran ? "runs through" : "stops him") + (leaned ? ", GIVES WHEN LEANED ON" : "") + (sank ? ", GIVES UNDER HIM" : "") + (fell ? ", falls through" : ", holds his fall"));
        }
        Add("he breaks what is thin and not what is thick", good, string.Join("; ", told));
    }

    // the tank of acid is of glass, but it is a barrel: a great fall takes life from it, and leaves it whole
    void Tank()
    {
        Bare();
        var tank = app.bodies.Drop(new Vector2(400, 400), Prop.Acid);
        for (int i = 0; i < 200; i++) app.Step();
        Add("a fall does not break the tank of acid", app.bodies.list.Count == 1 && tank.barrel != null && tank.barrel.life < 90 && tank.shape.Count > 200, app.bodies.list.Count + " objects, life " + tank.barrel?.life);
    }
}
