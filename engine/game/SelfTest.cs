using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Core;
using Engine;

// --self-test <report.json>: the promises of the design, checked, plus a picture of the sandbox next to the report.
public partial class SelfTest : Script
{
    [Serializable] class Check { public string name; public bool passed; public string detail; }
    [Serializable] class Report { public List<Check> checks = new List<Check>(); }

    public App app;
    static string Arg
    {
        get { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "--self-test"); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    }
    public static bool Wanted => Arg != null;
    // or the way of a player (see Trial): nothing is left on the desk, nor opened
    public static bool Tried => Wanted || Array.IndexOf(Environment.GetCommandLineArgs(), "--try-input") >= 0;
    static string[] Sections { get { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "--sections"); return i >= 0 && i + 1 < a.Length ? a[i + 1].Split(',') : null; } }

    readonly Report report = new Report();
    void Add(string name, bool passed, string detail) => report.checks.Add(new Check { name = name, passed = passed, detail = detail });

    static Cells Box(int w, int h, uint seed = 5)
    {
        var g = new Cells(w, h, seed);
        for (int x = 0; x < w; x++) g.Set(x, 0, Mat.Rock);
        for (int y = 0; y < h; y++) { g.Set(0, y, Mat.Rock); g.Set(w - 1, y, Mat.Rock); }
        return g;
    }
    static void Fill(Cells g, Mat m, int x0, int y0, int x1, int y1) { for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) g.Set(x, y, m); }
    // his cells: those that are him, wherever they are, and those of his box that powder or what follows it is going through
    static int His(Cells g, Player he)
    {
        int n = g.Count(Mat.Actor);
        for (int y = he.Cy; y < he.Cy + he.High; y++) for (int x = he.Cx; x < he.Cx + Player.Wide; x++) if (g.KindAt(x, y) != Kind.Static) n++;
        return n;
    }
    static void Run(Cells g, int steps) { for (int i = 0; i < steps; i++) g.Step(); }
    static int Top(Cells g, int x, Mat m) { for (int y = g.H - 1; y >= 0; y--) if (g.Get(x, y) == m) return y; return 0; }
    static float Height(Cells g, Mat m) { long sum = 0; int n = 0; for (int y = 0; y < g.H; y++) for (int x = 0; x < g.W; x++) if (g.Get(x, y) == m) { sum += y; n++; } return n == 0 ? 0 : sum / (float)n; }

    void Matter()
    {
        var keep = Box(200, 150); Fill(keep, Mat.Sand, 20, 80, 60, 120); Fill(keep, Mat.Water, 80, 60, 140, 130); Fill(keep, Mat.Oil, 150, 40, 190, 90);
        int sand = keep.Count(Mat.Sand), water = keep.Count(Mat.Water), oil = keep.Count(Mat.Oil);
        Run(keep, 900);
        Add("nothing lost", keep.Count(Mat.Sand) == sand && keep.Count(Mat.Water) == water && keep.Count(Mat.Oil) == oil,
            "sand " + keep.Count(Mat.Sand) + "/" + sand + ", water " + keep.Count(Mat.Water) + "/" + water + ", oil " + keep.Count(Mat.Oil) + "/" + oil);

        var pile = Box(201, 150); Fill(pile, Mat.Sand, 90, 40, 110, 120); Run(pile, 900);
        int height = Top(pile, 100, Mat.Sand), wide = 0; for (int x = 1; x < 200; x++) if (pile.Get(x, 1) == Mat.Sand) wide++;
        Add("sand heaps", height > 15 && wide > height * 1.4f && wide < height * 2.8f, "a heap " + height + " high and " + wide + " wide");

        var flat = Box(200, 150); Fill(flat, Mat.Water, 1, 1, 60, 90); Run(flat, 1500);
        int low = 999, high = 0; for (int x = 1; x < 199; x++) { int t = Top(flat, x, Mat.Water); low = Mathf.Min(low, t); high = Mathf.Max(high, t); }
        Add("water levels", high - low <= 3, "surface between " + low + " and " + high);
        Run(flat, 600);
        Add("still water sleeps", flat.Awake == 0, flat.Awake + " blocks still awake");

        // a U of rock, filled on one side only: the liquid must rise in the other, and a full basin must not cross a wall higher than it
        (int left, int right) Tube(int foot, Mat m)
        {
            var g = Box(120, 150); Fill(g, Mat.Rock, 50, 1 + foot, 69, 120); Fill(g, m, 1, 1, 49, 80); Run(g, 2400);
            return (Top(g, 25, m), Top(g, 95, m));
        }
        var tube = Tube(10, Mat.Water); var thick = Tube(10, Mat.Oil); var shut = Tube(0, Mat.Water);
        Add("liquid stands level on both sides of a U", Mathf.Abs(tube.left - tube.right) <= 2 && Mathf.Abs(thick.left - thick.right) <= 3 && shut.right == 0,
            "water " + tube.left + " and " + tube.right + ", oil " + thick.left + " and " + thick.right + "; with the foot closed " + shut.left + " and " + shut.right);

        var layers = Box(100, 120); Fill(layers, Mat.Oil, 1, 1, 98, 20); Fill(layers, Mat.Water, 1, 21, 98, 40); Run(layers, 1500);
        Add("oil floats", Height(layers, Mat.Oil) > Height(layers, Mat.Water) + 10, "oil sits " + (Height(layers, Mat.Oil) - Height(layers, Mat.Water)).ToString("0") + " cells above water");

        var dam = Box(120, 100); Fill(dam, Mat.Rock, 60, 1, 63, 70); Fill(dam, Mat.Water, 1, 1, 59, 60); Run(dam, 600);
        int past = 0; for (int y = 1; y < 100; y++) for (int x = 64; x < 119; x++) if (dam.Get(x, y) == Mat.Water) past++;
        Add("rock holds", past == 0, past + " cells of water got through");

        // the same gravity for everything: 200 cells in about 1.07 s
        var falls = new List<int>();
        foreach (var m in new[] { Mat.Sand, Mat.Water, Mat.Oil })
        {
            var shaft = Box(21, 260); shaft.Set(10, 201, m);
            int steps = 0; while (steps < 600 && shaft.Get(9, 1) != m && shaft.Get(10, 1) != m && shaft.Get(11, 1) != m) { shaft.Step(); steps++; }
            falls.Add(steps);
        }
        Add("all fall alike", falls.TrueForAll(n => n > 55 && n < 75), "200 cells: sand " + falls[0] + ", water " + falls[1] + ", oil " + falls[2] + " steps");


        // a body in the air falls as one: the same square all the way down
        var shapes = new List<string>(); bool compact = true;
        foreach (var m in new[] { Mat.Sand, Mat.Water, Mat.Oil })
        {
            var air = Box(120, 220); Fill(air, m, 40, 160, 79, 199); Run(air, 45);
            int x0 = 999, x1 = 0, y0 = 999, y1 = 0; for (int y = 1; y < 220; y++) for (int x = 1; x < 119; x++) if (air.Get(x, y) == m) { x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y); }
            compact &= x1 - x0 == 39 && y1 - y0 == 39; shapes.Add(m + " " + (x1 - x0 + 1) + "x" + (y1 - y0 + 1));
        }
        Add("a body falls in one piece", compact, "40x40 after 45 steps: " + string.Join(", ", shapes));

        // oil dives further the harder it hits, comes back up, and the water under it ends flat
        int Dives(int up, out int trapped, uint seed)
        {
            var g = Box(160, 260, seed); Fill(g, Mat.Water, 1, 1, 158, 50); Run(g, 60); Fill(g, Mat.Oil, 77, 51 + up, 82, 56 + up);
            int deepest = 0;
            for (int k = 0; k < 2500; k++)
            {
                g.Step();
                if (k < 240) for (int y = 1; y < 50; y++) { bool found = false; for (int x = 1; x < 159 && !found; x++) found = g.Get(x, y) == Mat.Oil; if (found) { deepest = Mathf.Max(deepest, 50 - y); break; } }
            }
            trapped = 0; for (int x = 1; x < 159; x++) { int top = Top(g, x, Mat.Water); for (int y = 1; y < top; y++) if (g.Get(x, y) == Mat.Oil) trapped++; }
            return deepest;
        }
        float near = 0, far = 0; int under1 = 0, under2 = 0; for (uint seed = 1; seed <= 8; seed++) { near += Dives(10, out int t1, seed) / 8f; far += Dives(150, out int t2, seed) / 8f; under1 += t1; under2 += t2; }      // (the mean of some: from one drop to another it goes from 8 to 14)
        Add("oil dives and comes back up", far >= near + 8 && under1 == 0 && under2 == 0, "from 10 cells " + near + " deep, from 150 cells " + far + " deep; " + (under1 + under2) + " cells left under water");

        var splash = Box(160, 260); Fill(splash, Mat.Water, 1, 1, 158, 50); Run(splash, 60); Fill(splash, Mat.Water, 65, 140, 94, 169);
        int thrown = 0; for (int k = 0; k < 200; k++) { splash.Step(); for (int y = 200; y > 55; y--) { bool found = false; for (int x = 1; x < 159 && !found; x++) found = Mathf.Abs(x - 80) > 30 && splash.Get(x, y) == Mat.Water; if (found) { thrown = Mathf.Max(thrown, y - 50); break; } } }
        Run(splash, 900);
        Add("a mass splashes and calms down", thrown >= 8 && thrown < 90 && splash.Awake == 0, "water thrown " + thrown + " cells up beside the impact, " + splash.Awake + " blocks awake 900 steps later");

        var rest = Box(200, 200); Fill(rest, Mat.Sand, 20, 120, 60, 170); Fill(rest, Mat.Water, 80, 100, 130, 180); Fill(rest, Mat.Oil, 140, 60, 180, 130); Fill(rest, Mat.Rock, 90, 60, 120, 63);
        Run(rest, 1500);
        int hanging = 0; for (int y = 2; y < 200; y++) for (int x = 1; x < 199; x++) { var c = rest.Get(x, y); if (c != Mat.Air && c != Mat.Rock && rest.Get(x, y - 1) == Mat.Air) hanging++; }
        Add("nothing left hanging", hanging == 0 && rest.Awake == 0, hanging + " cells with air under them, " + rest.Awake + " blocks awake");
    }

    // what a brush does, held still for ten seconds: once it is let go, no wall of loose matter may stay standing
    void Pour()
    {
        int Walls(Mat m, int cx, int cy)
        {
            var g = Box(200, 220); var rnd = new System.Random(3);
            Fill(g, Mat.Rock, 1, 120, 60, 123);
            for (int k = 0; k < 600; k++)
            {
                for (int y = -12; y <= 12; y++)
                    for (int x = -12; x <= 12; x++)
                        if (x * x + y * y <= 144 && rnd.NextDouble() < .35 && g.Get(cx + x, cy + y) == Mat.Air) g.Set(cx + x, cy + y, m);
                g.Step();
            }
            Run(g, 600);
            int n = 0;
            for (int y = 2; y < 219; y++)
                for (int x = 2; x < 198; x++)
                    if (g.Get(x, y) == m && g.Get(x, y - 1) == m && g.Get(x, y + 1) == m &&
                        (g.Get(x - 1, y) == Mat.Air && g.Get(x - 1, y - 1) == Mat.Air || g.Get(x + 1, y) == Mat.Air && g.Get(x + 1, y - 1) == Mat.Air)) n++;
            return n;
        }
        int sand = Walls(Mat.Sand, 52, 160), oil = Walls(Mat.Oil, 140, 190);
        Add("poured matter leaves no walls", sand < 10 && oil < 10, "cells standing in a wall after pouring: sand " + sand + ", oil " + oil);

        // the same mass from the same height into the same pool: what it throws up depends on what it is
        long Spray(Mat m)
        {
            var g = Box(200, 200); Fill(g, Mat.Water, 1, 1, 198, 40); Run(g, 100); Fill(g, m, 88, 140, 111, 163);
            long n = 0;
            for (int k = 0; k < 150; k++)
            {
                g.Step();
                for (int y = 46; y < 199; y++)
                    for (int x = 1; x < 199; x++)
                        if (Mathf.Abs(x - 100) > 16 && g.Get(x, y) != Mat.Air && g.Get(x, y) != Mat.Rock) n++;
            }
            return n;
        }
        long water = Spray(Mat.Water), thin = Spray(Mat.Oil);
        Add("the blow depends on what falls", water > thin * 3 / 2, "spray over a water pool: water " + water + ", oil " + thin);
    }

    void Body()
    {
        void Walk(Cells g, Player p, int steps, int way = 0, bool swim = false) { for (int i = 0; i < steps; i++) { p.Step(way, false, swim); g.Step(); } }
        int Highest(Cells g, Mat m) { for (int y = g.H - 1; y >= 0; y--) for (int x = 0; x < g.W; x++) if (g.Get(x, y) == m) return y; return 0; }

        var flat = Box(400, 100); var runner = new Player(flat, 20, 1);
        Walk(flat, runner, 10); float x0 = runner.X; Walk(flat, runner, 60, 1); float ran = runner.X - x0;
        Walk(flat, runner, 30); float top = 0; runner.Step(0, true, true);
        for (int i = 0; i < 60; i++) { runner.Step(0, false, false); flat.Step(); top = Mathf.Max(top, runner.Y - 1); }
        Add("player runs and jumps", ran > 165 && ran < 190 && top > 27 && top < 35 && runner.Y == 1,
            ran.ToString("0") + " cells in a second, jumps " + top.ToString("0.0"));

        int Stairs(int high) { var g = Box(200, 100); Fill(g, Mat.Rock, 50, 1, 199, high); var p = new Player(g, 20, 1); Walk(g, p, 60, 1); return (int)p.X; }
        int over = Stairs(12), stopped = Stairs(13);
        Add("player climbs steps of 12, not 13", over > 150 && stopped + Player.Wide <= 50, "after a second at x " + over + " and " + stopped);

        // two seconds of walking up a slope, then five of walking and jumping at it: where he gets, and the most he rises in a step
        (int walked, int jumpedTo, int most) Uphill(float rise)
        {
            var g = Box(400, 400); for (int x = 60; x < 399; x++) Fill(g, Mat.Rock, x, 1, x, (int)Mathf.Min(200, (x - 60) * rise));
            var p = new Player(g, 20, 1); int most = 0, last = p.Cy;
            for (int i = 0; i < 120; i++) { p.Step(1, false, false); most = Mathf.Max(most, p.Cy - last); last = p.Cy; }
            int walked = p.Cy; for (int i = 0; i < 300; i++) p.Step(1, i % 5 == 0, false);
            return (walked, p.Cy, most);
        }
        var easy = Uphill(1); var steep = Uphill(1.5f); var cliff = Uphill(4);
        Add("he walks up 45 degrees and is stopped by anything steeper", easy.walked > 150 && steep.walked < 10 && steep.jumpedTo < 60 && cliff.walked < 10 && cliff.jumpedTo < 60 && Mathf.Max(easy.most, Mathf.Max(steep.most, cliff.most)) <= 4,
            "walking gets him to " + easy.walked + " at 45 degrees, " + steep.walked + " at 56 and " + cliff.walked + " at 76; jumping too, " + steep.jumpedTo + " and " + cliff.jumpedTo + "; at most " + Mathf.Max(easy.most, Mathf.Max(steep.most, cliff.most)) + " up in a step");

        var bed = Box(200, 100); Fill(bed, Mat.Sand, 1, 1, 198, 10); var walker = new Player(bed, 40, 11);
        var before = (byte[])bed.mat.Clone(); int low = 99, up = 0, moved = 0;
        for (int i = 0; i < 80; i++) { walker.Step(i < 40 ? 1 : -1, false, false); bed.Step(); low = Mathf.Min(low, (int)walker.Y); up = Mathf.Max(up, (int)walker.Y); }
        for (int i = 0; i < before.Length; i++) if ((before[i] == (byte)Mat.Sand) != (bed.mat[i] == (byte)Mat.Sand)) moved++;
        Add("player walks on sand without moving it", low == 11 && up == 11 && moved == 0, "feet at " + low + ".." + up + ", " + moved + " sand cells changed");

        var puddle = Box(200, 100); Fill(puddle, Mat.Rock, 38, 1, 39, 3); Fill(puddle, Mat.Rock, 101, 1, 102, 3); Fill(puddle, Mat.Water, 40, 1, 100, 3);
        var wader = new Player(puddle, 10, 1); Walk(puddle, wader, 30); int wet = puddle.Count(Mat.Water), drop = 0;
        for (int i = 0; i < 100; i++) { wader.Step(1, false, false); puddle.Step(); drop = Mathf.Max(drop, Highest(puddle, Mat.Water)); }
        Add("walking through a puddle splashes nothing", puddle.Count(Mat.Water) == wet && drop <= 12 && wader.X > 100,
            "water " + puddle.Count(Mat.Water) + "/" + wet + ", never above row " + drop + " (the puddle is 3)");

        // into a pool 60 deep, from just above it and from high up
        bool floats = true, kept = true; var rests = new List<string>(); var thrown = new List<int>();
        foreach (var from in new[] { 66, 200 })
        {
            var g = Box(100, 260); Fill(g, Mat.Water, 1, 1, 98, 60); var p = new Player(g, 48, from); int count = g.Count(Mat.Water), splash = 0;
            for (int i = 0; i < 90; i++) { p.Step(0, false, false); g.Step(); splash = Mathf.Max(splash, Highest(g, Mat.Water) - 60); }
            Walk(g, p, 600);
            floats &= p.Y > 35 && p.Y < 50; kept &= g.Count(Mat.Water) == count; thrown.Add(splash); rests.Add(p.Y.ToString("0.0"));
        }
        Add("player floats low in water", floats && kept, "water 60 deep (65 with him in it), feet at " + string.Join(" and ", rests) + (kept ? ", no water lost" : ", WATER LOST"));
        Add("only a hard fall splashes", thrown[0] <= 14 && thrown[1] >= thrown[0] + 10, "from just above " + thrown[0] + " cells up, from 138 up " + thrown[1]);

        var deep = Box(100, 260); Fill(deep, Mat.Oil, 1, 1, 98, 60); var sinker = new Player(deep, 48, 66); int oil = deep.Count(Mat.Oil);
        Walk(deep, sinker, 600); float bottom = sinker.Y; Walk(deep, sinker, 40, 0, true);
        Add("player sinks in oil and can swim up", bottom == 1 && sinker.Y > 30 && deep.Count(Mat.Oil) == oil, "rests at " + bottom + ", after 40 steps of swimming " + sinker.Y.ToString("0"));

        var lake = Box(100, 200); Fill(lake, Mat.Water, 1, 1, 98, 60); var diver = new Player(lake, 48, 60); Walk(lake, diver, 300);
        float afloat = diver.Y; for (int i = 0; i < 40; i++) { diver.Step(0, false, false, true); lake.Step(); }
        float under = diver.Y; Walk(lake, diver, 300);
        Add("the down key dives, letting go floats back up", under < afloat - 20 && Mathf.Abs(diver.Y - afloat) < 3,
            "afloat at " + afloat.ToString("0") + ", after 40 steps down " + under.ToString("0") + ", let go " + diver.Y.ToString("0"));

        var cloud = Box(300, 200); Fill(cloud, Mat.Steam, 100, 1, 160, 40); var ghost = new Player(cloud, 60, 1);
        int vapour = cloud.Count(Mat.Steam) + cloud.Count(Mat.Water); Walk(cloud, ghost, 40, 1); int kept2 = cloud.Count(Mat.Steam) + cloud.Count(Mat.Water);
        Add("walking through steam erases none of it", kept2 == vapour && ghost.X > 150, "steam and water " + kept2 + "/" + vapour + ", he got to x " + ghost.X.ToString("0"));

        var well = Box(120, 200); Fill(well, Mat.Rock, 1, 1, 49, 180); Fill(well, Mat.Rock, 66, 1, 118, 180); Fill(well, Mat.Water, 50, 1, 65, 100);
        var stuck = new Player(well, 50, 110); int full = well.Count(Mat.Water); Walk(well, stuck, 600); float hangs = stuck.Y; Walk(well, stuck, 120, 0, true);
        Add("he floats in a well of his own width", hangs > 60 && hangs < 95 && stuck.Y > hangs + 5 && well.Count(Mat.Water) == full,
            "water 100 deep, feet at " + hangs.ToString("0") + ", swimming up " + stuck.Y.ToString("0") + ", water " + well.Count(Mat.Water) + "/" + full);

        var dam = Box(300, 110); var swept = new Player(dam, 70, 1); Fill(dam, Mat.Water, 1, 1, 60, 95); Walk(dam, swept, 120);
        Add("a current carries the player", swept.X > 80, "a broken dam moved him from 70 to " + swept.X.ToString("0"));

        // the sandbox itself: from the start through the puddle, up the sand, into the pool and out on the far side
        app.Reset();
        app.bodies.Clear();
        var room = app.grid; var me = app.player; Walk(room, me, 30);
        int sand = room.Count(Mat.Sand), water = room.Count(Mat.Water), steps = 0;
        while (steps < 600 && me.X < 104) { me.Step(1, false, false); room.Step(); steps++; }
        while (steps < 2400 && me.X < 240) { me.Step(1, false, false); room.Step(); steps++; }
        Walk(room, me, 60); float swimming = me.Submerged;
        for (int i = 0; i < 1200 && me.X < 266; i++) { me.Step(1, i % 40 == 0, true); room.Step(); }
        Add("across the sandbox: sand, pool and out", swimming > .5f && me.X >= 266 && room.Count(Mat.Sand) == sand && room.Count(Mat.Water) == water && room.Count(Mat.Actor) == Player.Wide * Player.Tall,
            "submerged " + swimming.ToString("0.00") + " in the pool, ends at x " + me.X.ToString("0") + ", sand " + room.Count(Mat.Sand) + "/" + sand + ", water " + room.Count(Mat.Water) + "/" + water);
    }

    void Wood()
    {
        // a box of rock to try the bodies in, with whatever each case pours into it
        Cells g = null; Bodies bodies = null;
        void New(int w, int h) { bodies?.Clear(); g = Box(w, h); bodies = new Bodies(g); }
        void Run(int steps, Player p = null, int walk = 0) { for (int i = 0; i < steps; i++) { p?.Step(walk, false, false); bodies.Step(p); g.Step(); } }
        float Cx(Bodies.Body b) => b.physics.position.x * App.CellsPerMetre;
        float Cy(Bodies.Body b) => b.physics.position.y * App.CellsPerMetre;
        float Speed(Bodies.Body b) => b.physics.linearVelocity.magnitude;

        New(100, 100);
        var crate = bodies.Drop(new Vector2(50, 40), 12, 12); Run(180);
        Add("a crate rests on rock", Mathf.Abs(Cy(crate) - 7) < 1 && Speed(crate) < .1f && g.Count(Mat.Wood) == 144,
            "centre at " + Cy(crate).ToString("0.0") + ", " + g.Count(Mat.Wood) + "/144 cells in the grid");

        New(120, 120); Fill(g, Mat.Sand, 1, 1, 118, 20); int sand = g.Count(Mat.Sand);
        crate = bodies.Drop(new Vector2(60, 60), 12, 12); Run(240);
        Add("a crate rests on sand without digging in", Mathf.Abs(Cy(crate) - 27) < 1.5f && Speed(crate) < .1f && g.Count(Mat.Sand) == sand,
            "centre at " + Cy(crate).ToString("0.0") + " on sand 20 deep, sand " + g.Count(Mat.Sand) + "/" + sand);

        New(120, 160); Fill(g, Mat.Water, 1, 1, 118, 50); int water = g.Count(Mat.Water);
        crate = bodies.Drop(new Vector2(60, 90), 12, 12); Run(900);
        float depth = 51 - (Cy(crate) - 6);
        Add("wood floats", depth > 4 && depth < 11 && Speed(crate) < .5f && g.Count(Mat.Water) == water,
            "a 12 cell crate sits " + depth.ToString("0.0") + " deep, water " + g.Count(Mat.Water) + "/" + water);

        New(120, 160); Fill(g, Mat.Oil, 1, 1, 118, 50);
        crate = bodies.Drop(new Vector2(60, 80), 12, 12); Run(600);
        Add("wood sinks in oil", Cy(crate) < 10, "centre at " + Cy(crate).ToString("0.0"));

        // how far from flat, in degrees
        float Tilt(Bodies.Body b) => Mathf.Abs(Mathf.DeltaAngle(0, Mathf.Repeat(b.physics.rotation.degrees + 45, 90) - 45));
        New(360, 160); Fill(g, Mat.Water, 1, 1, 358, 60);
        var floats = new[] { bodies.Drop(new Vector2(60, 110), 32, 32), bodies.Drop(new Vector2(160, 110), 32, 32), bodies.Drop(new Vector2(280, 110), 72, 8) };
        floats[0].physics.rotation = PhysicsRotate.FromRadians(.75f); floats[1].physics.rotation = PhysicsRotate.FromRadians(-.4f); floats[2].physics.rotation = PhysicsRotate.FromRadians(1.2f);
        Run(900);
        float worst = Mathf.Max(Tilt(floats[0]), Mathf.Max(Tilt(floats[1]), Tilt(floats[2])));
        Add("crates and planks float flat", worst < 6, "dropped askew, after 15 s they lean " + Tilt(floats[0]).ToString("0") + ", " + Tilt(floats[1]).ToString("0") + " and " + Tilt(floats[2]).ToString("0") + " degrees");
        var rider = new Player(g, (int)Cx(floats[0]) + 2, (int)Cy(floats[0]) + 18); Run(240, rider);
        Add("a crate with him on its edge leans but does not roll over", Tilt(floats[0]) < 30, "leaning " + Tilt(floats[0]).ToString("0") + " degrees under him");

        New(120, 100); Fill(g, Mat.Wood, 30, 40, 89, 45); int terrain = g.Count(Mat.Wood);
        crate = bodies.Drop(new Vector2(60, 75), 12, 12); Run(240);
        bool stood = true; for (int y = 40; y <= 45; y++) for (int x = 30; x <= 89; x++) stood &= g.Get(x, y) == Mat.Wood;
        Add("wooden terrain stays put and holds a crate", stood && bodies.list.Count == 1 && Mathf.Abs(Cy(crate) - 52) < 1 && g.Count(Mat.Wood) == terrain + 144,
            "the ledge " + (stood ? "did not move" : "MOVED") + ", the crate rests with its centre at " + Cy(crate).ToString("0.0"));

        // standing on what floats: it sinks under him, and neither slides nor runs away
        float Under(int w, int h, out float drift, out float feet)
        {
            New(360, 160); Fill(g, Mat.Water, 1, 1, 358, 50);
            var raft = bodies.Drop(new Vector2(180, 55), w, h); Run(500);
            float x0 = Cx(raft), y0 = Cy(raft);
            var man = new Player(g, (int)x0 - Player.Wide / 2, (int)(y0 + h / 2f) + 2); Run(240, man);
            drift = Cx(raft) - x0; feet = man.Y - (Cy(raft) + h / 2f);
            float before = Cx(raft); Run(3, man, 1); Run(60, man); drift = Mathf.Max(Mathf.Abs(drift), Mathf.Abs(Cx(raft) - before));
            return y0 - Cy(raft);
        }
        float plankSinks = Under(88, 10, out float slid, out float over), boxSinks = Under(48, 24, out float slid2, out float over2);
        Add("the player weighs on what floats and does not drag it", plankSinks > 2 && boxSinks > 3 && slid < 4 && slid2 < 4 && Mathf.Abs(over) < 3 && Mathf.Abs(over2) < 3,
            "a plank sinks " + plankSinks.ToString("0.0") + " and a crate " + boxSinks.ToString("0.0") + " cells; they drift " + slid.ToString("0.0") + " and " + slid2.ToString("0.0"));

        New(140, 140);
        var below = new Player(g, 58, 1); Run(5, below);
        crate = bodies.Drop(new Vector2(66, 80), 32, 32); Run(180, below);
        Add("a crate that falls on him stays on his head", Mathf.Abs(Cy(crate) - Player.Tall - 17) < 3 && below.Y == 1 && below.X > 57 && below.X < 59 && g.Count(Mat.Actor) == Player.Wide * Player.Tall,
            "crate centre at " + Cy(crate).ToString("0.0") + " over a player whose head ends at " + (Player.Tall + 1));

        // the same fall in clear air and in a thick cloud: as many of its cells must show (a hard landing dips it into the floor a moment)
        int Shown(bool cloudy, out int before, out int after)
        {
            New(200, 200); if (cloudy) { Fill(g, Mat.Smoke, 20, 1, 180, 45); Fill(g, Mat.Steam, 20, 46, 180, 90); }
            before = g.Count(Mat.Steam) + g.Count(Mat.Water); bodies.Drop(new Vector2(100, 130), 32, 32);
            int least = 9999; for (int i = 0; i < 120; i++) { Run(1); least = Mathf.Min(least, g.Count(Mat.Wood)); }
            after = g.Count(Mat.Steam) + g.Count(Mat.Water); return least;
        }
        int clear = Shown(false, out _, out _), cloudy = Shown(true, out int vapour, out int vapourLeft);
        Add("a crate in smoke and steam stays whole and erases none", cloudy >= clear && vapourLeft == vapour,
            "never fewer than " + cloudy + " of 1024 cells, " + clear + " in clear air; steam and water " + vapourLeft + "/" + vapour);

        New(200, 100); crate = bodies.Drop(new Vector2(100, 17), 32, 32); Run(30); for (int x = 60; x < 140; x++) g.Set(x, 0, Mat.Air); Run(200);
        Add("a crate with the floor gone stops at the edge of the world", Mathf.Abs(Cy(crate) - 16) < 1.5f, "centre at " + Cy(crate).ToString("0.0"));

        New(App.W, App.H); var crowd = new Player(g, 10, 1);
        for (int i = 0; i < 30; i++) bodies.Drop(new Vector2(60 + i % 20 * 38, 30 + i / 20 * 40), 32, 32);
        Run(200, crowd); var clock = System.Diagnostics.Stopwatch.StartNew(); Run(60, crowd); double each = clock.Elapsed.TotalMilliseconds / 60;
        Add("thirty crates fit in a frame", each < 12, each.ToString("0.0") + " ms a step, of 16.7");

        // a heap on a plank afloat: the plank bobs under it for fifteen seconds, and none of it may go through
        New(300, 200); Fill(g, Mat.Water, 1, 1, 298, 60); var float1 = bodies.Drop(new Vector2(150, 66), 72, 8); Run(120);
        Fill(g, Mat.Sand, 145, 80, 154, 85); int heap = g.Count(Mat.Sand); Run(900);
        int atop = 0; for (int y = Mathf.FloorToInt(Cy(float1)); y < 199; y++) for (int x = 1; x < 299; x++) if (g.Get(x, y) == Mat.Sand) atop++;
        Add("sand on a floating plank stays on it", atop == heap && g.Count(Mat.Sand) == heap, atop + " of " + heap + " grains still on top after 15 s, sand " + g.Count(Mat.Sand) + "/" + heap);

        // a boat: a block with a bowl cut out of it. What is poured in must stay in while it bobs, and the pool must stay out
        string Boat(Mat cargo, Mat pond, out int kept, out int poured, out int leaked)
        {
            New(262, 220); Fill(g, pond, 1, 1, 260, 75); bodies.Drop(new Vector2(130, 95), 72, 36); Run(200);
            bodies.Cut(new Vector2(Cx(bodies.list[0]), Cy(bodies.list[0]) + 18), 22); Run(200);
            int x0 = (int)Cx(bodies.list[0]); poured = 0;
            for (int y = (int)Cy(bodies.list[0]); y < (int)Cy(bodies.list[0]) + 12; y++) for (int x = x0 - 12; x <= x0 + 12; x++) if (g.Get(x, y) == Mat.Air) { g.Set(x, y, cargo); poured++; }
            int all = g.Count(cargo);
            for (int i = 0; i < 15; i++) { bodies.list[0].physics.linearVelocity += new Vector2(0, i % 2 == 0 ? -3 : 3); Run(60); }        // knocked about
            kept = 0; int right = (int)Cx(bodies.list[0]);
            for (int x = right - 21; x <= right + 21; x++)
            {
                int y = 219; while (y > 0 && !g.Holds(x, y)) y--;
                for (int v = y + 1; v < 219; v++) if (g.Get(x, v) == cargo) kept++;
            }
            leaked = all - g.Count(cargo);
            return cargo + " in a boat on " + pond + ": " + kept + " of " + poured + " still aboard, floating at " + Cy(bodies.list[0]).ToString("0.0");
        }
        var tales = new List<string>(); bool dry = true;
        foreach (var (cargo, pond) in new[] { (Mat.Oil, Mat.Water), (Mat.Water, Mat.Water), (Mat.Sand, Mat.Water) })
        {
            tales.Add(Boat(cargo, pond, out int kept, out int poured, out int leaked)); dry &= Mathf.Abs(kept - poured) <= poured / 50 && leaked == 0;
        }
        New(262, 220); Fill(g, Mat.Water, 1, 1, 260, 75); bodies.Drop(new Vector2(130, 95), 72, 36); Run(200);
        bodies.Cut(new Vector2(Cx(bodies.list[0]), Cy(bodies.list[0]) + 18), 22); Run(300); float unladen = Cy(bodies.list[0]);
        for (int i = 0; i < 10; i++) { int m = (int)Cx(bodies.list[0]); for (int x = m - 12; x < m + 12; x++) for (int y = 0; y < 8; y++) if (g.Get(x, (int)Cy(bodies.list[0]) + 30 + y) == Mat.Air) g.Set(x, (int)Cy(bodies.list[0]) + 30 + y, Mat.Sand); Run(90); }
        Run(300);
        Add("a boat heaped with sand goes down", Cy(bodies.list[0]) < unladen - 25, "empty it floats at " + unladen.ToString("0.0") + ", overloaded it ends at " + Cy(bodies.list[0]).ToString("0.0"));
        Add("a boat holds what is poured into it for fifteen seconds", dry, string.Join("; ", tales));

        // how deep a crate of 32 floats under a load: each cell of sand weighs 6 and each row of the crate under water lifts 4 x 32
        float Laden(Mat m, int cells, out int aboard)
        {
            New(502, 260); Fill(g, Mat.Water, 1, 1, 500, 75); bodies.Drop(new Vector2(250, 95), 32, 32); Run(300);
            int x0 = (int)Cx(bodies.list[0]) - 8, y0 = (int)Cy(bodies.list[0]) + 18; for (int i = 0; i < cells; i++) g.Set(x0 + i % 16, y0 + i / 16, m);
            Run(1000); aboard = 0; foreach (var (x, y) in bodies.list[0].cells) for (int v = y + 1; g.Get(x, v) == m; v++) aboard++;
            return Cy(bodies.list[0]);
        }
        float bare = Laden(Mat.Sand, 0, out _), some = Laden(Mat.Sand, 64, out int s1), more = Laden(Mat.Sand, 128, out int s2), iron = Laden(Mat.Filings, 128, out int s3), sunk = Laden(Mat.Sand, 400, out _);
        Add("a crate sinks by the weight of its load", Mathf.Abs(bare - some - s1 * 6 / 128f) < 1 && Mathf.Abs(bare - more - s2 * 6 / 128f) < 1 && Mathf.Abs(bare - iron - s3 * 8 / 128f) < 1 && sunk < bare - 8,
            "bare at " + bare.ToString("0.0") + "; " + s1 + " of sand, " + (bare - some).ToString("0.0") + " deeper (" + (s1 * 6 / 128f).ToString("0.0") + " by the sum); " + s2 + ", " + (bare - more).ToString("0.0") + " (" + (s2 * 6 / 128f).ToString("0.0") + "); "
            + s3 + " of metal sand, " + (bare - iron).ToString("0.0") + " (" + (s3 * 8 / 128f).ToString("0.0") + "); under 400 its middle is at " + sunk.ToString("0"));

        // crates dropped one after another into a pool of 200, with room between them and with almost none: how far from level they
        // end, and how much water is left lying on top of them
        void Raft(string name, int[] places, int[] tall, int gap)
        {
            New(202, 260); Fill(g, Mat.Water, 1, 1, 200, 75); int pool = g.Count(Mat.Water);
            for (int i = 0; i < places.Length; i++) { bodies.Drop(new Vector2(places[i], tall == null ? 150 : tall[i]), 32, 32); if (tall == null) Run(40); }
            Run(900); float lowest = 999, highest = 0, fastest = 0; var heights = ""; int ontop = 0;
            for (int i = 0; i < 60; i++) { Run(1); foreach (var b in bodies.list) { lowest = Mathf.Min(lowest, Cy(b)); highest = Mathf.Max(highest, Cy(b)); fastest = Mathf.Max(fastest, Speed(b)); } }
            foreach (var b in bodies.list) heights += Cx(b).ToString("0") + ":" + Cy(b).ToString("0.0") + " ";
            for (int y = 1; y < 259; y++) for (int x = 1; x < 201; x++) if (g.Get(x, y) == Mat.Water && g.Holds(x, y - 1)) ontop++;
            Add(name, highest - lowest < gap && fastest < .5f && ontop == 0 && g.Count(Mat.Water) == pool,
                "after 15 s at heights " + heights + "(within " + (highest - lowest).ToString("0.0") + " during a second), " + ontop + " columns with water on top, water " + g.Count(Mat.Water) + "/" + pool);
        }
        Raft("five crates side by side float level", new[] { 20, 100, 60, 180, 140 }, null, 3);
        Raft("six crates packed together float level", new[] { 18, 51, 84, 117, 150, 183 }, new[] { 60, 85, 95, 80, 80, 100 }, 3);
        Raft("six packed crates dropped from the air float level", new[] { 18, 51, 84, 117, 150, 183 }, new[] { 120, 160, 100, 140, 110, 130 }, 3);

        // objects of every size: each must float at its own depth from one and the same waterline
        New(232, 260); Fill(g, Mat.Water, 1, 1, 230, 75); var sizes = new[] { (48, 24), (72, 8), (24, 24), (32, 32), (40, 14) }; float edge = 3;
        foreach (var (w, h) in sizes) { bodies.Drop(new Vector2(edge + w / 2f, 100 + h), w, h); edge += w + 2; }
        Run(600); float least = 999, most = 0; var lines = "";
        for (int i = 0; i < sizes.Length; i++) { float line = Cy(bodies.list[i]) + sizes[i].Item2 * .125f; least = Mathf.Min(least, line); most = Mathf.Max(most, line); lines += line.ToString("0.0") + " "; }
        Add("crates and planks of every size share a waterline", most - least < 2, "after 10 s they float as if the water stood at " + lines);

        // cut in pieces while afloat
        New(202, 200); Fill(g, Mat.Water, 1, 1, 200, 75); bodies.Drop(new Vector2(100, 90), 120, 12); Run(240);
        float across = Cy(bodies.list[0]); bodies.Cut(new Vector2(70, across), 8); bodies.Cut(new Vector2(130, across), 8); Run(600);
        least = 999; most = 0; foreach (var b in bodies.list) { least = Mathf.Min(least, Cy(b)); most = Mathf.Max(most, Cy(b)); }
        Add("the pieces of a cut plank float level", bodies.list.Count == 3 && most - least < 2, bodies.list.Count + " pieces between " + least.ToString("0.0") + " and " + most.ToString("0.0"));

        // it all but fills a well: the little water there is room for beside it must hold it up
        New(35, 200); Fill(g, Mat.Water, 1, 1, 33, 60); bodies.Drop(new Vector2(17, 90), 32, 32); Run(600);
        Add("a crate that fills a well rests on the water", Cy(bodies.list[0]) > 73 && Speed(bodies.list[0]) < .5f && g.Count(Mat.Water) == 1980, "centre at " + Cy(bodies.list[0]).ToString("0.0") + " over water 60 deep, " + Speed(bodies.list[0]).ToString("0.0") + " m/s");

        New(App.WideView, App.H); Fill(g, Mat.Water, 1, 1, App.WideView - 2, 90); Fill(g, Mat.Water, 1, 91, 200, 250);
        for (int i = 0; i < 25; i++) bodies.Drop(new Vector2(20 + i * 33, 280), 32, 32);
        var sea = System.Diagnostics.Stopwatch.StartNew(); Run(120); double rough = sea.Elapsed.TotalMilliseconds / 120; Run(300); sea.Restart(); Run(60); double calm2 = sea.Elapsed.TotalMilliseconds / 60;
        Add("twenty-five crates afloat fit in a frame", rough < 15.5 && calm2 < 11, rough.ToString("0.0") + " ms a step while a wave crosses them, " + calm2.ToString("0.0") + " later, of 16.7");

        // two crates and a plank against a wall, and one crate on another
        New(202, 260); Fill(g, Mat.Water, 1, 1, 200, 75); bodies.Drop(new Vector2(17, 100), 32, 32); Run(60); bodies.Drop(new Vector2(17, 150), 32, 32); Run(900);
        float lower = Cy(bodies.list[0]), upper = Cy(bodies.list[1]);
        Add("two crates in a corner come to rest", Speed(bodies.list[0]) < .5f && Speed(bodies.list[1]) < .5f && lower > 45 && upper > 45, "at " + Cx(bodies.list[0]).ToString("0") + "," + lower.ToString("0.0") + " and " + Cx(bodies.list[1]).ToString("0") + "," + upper.ToString("0.0"));

        New(120, 80);
        var plank = bodies.Drop(new Vector2(60, 4), 60, 6); Run(60);
        bodies.Cut(new Vector2(Cx(plank), Cy(plank)), 5); Run(120);
        int parts = bodies.list.Count, pixels = 0; foreach (var b in bodies.list) pixels += b.shape.Count;
        Add("a cut plank comes apart", parts == 2 && pixels > 270 && pixels < 330 && g.Count(Mat.Wood) > pixels * .8f,
            parts + " parts with " + pixels + " of 360 pixels, " + g.Count(Mat.Wood) + " cells in the grid");

        New(500, 160);
        var light = bodies.Drop(new Vector2(100, 17), 32, 32); var heavy = bodies.Drop(new Vector2(320, 33), 64, 64);
        var one = new Player(g, 60, 1); var two = new Player(g, 270, 1); Run(30, one);
        float lx = Cx(light), hx = Cx(heavy);
        Run(120, one, 1); float moved = Cx(light) - lx;
        Run(120, two, 1); float budged = Cx(heavy) - hx;
        Add("the player pushes a small crate, not a big one", moved > 40 && Mathf.Abs(budged) < 5,
            "in two seconds the small one moved " + moved.ToString("0") + " cells, the big one " + budged.ToString("0.0"));

        New(120, 100);
        crate = bodies.Drop(new Vector2(60, 17), 32, 32); var up = new Player(g, 52, 50); Run(120, up);
        Add("the player stands on a crate", up.Y > 31.5f && up.Y < 34.5f && Mathf.Abs(Cy(crate) - 17) < 1 && g.Count(Mat.Actor) == Player.Wide * Player.Tall,
            "his feet at " + up.Y.ToString("0.0") + " on a crate whose top is at 33");

        New(160, 160); Fill(g, Mat.Water, 1, 1, 158, 50); water = g.Count(Mat.Water);
        for (int i = 0; i < 4; i++) bodies.Drop(new Vector2(50 + i * 20, 90 + i * 8), 12, 12);
        int woodLow = 576; for (int i = 0; i < 600; i++) { Run(1); if (i > 300) woodLow = Mathf.Min(woodLow, g.Count(Mat.Wood)); }
        Add("crates falling into water lose nothing", g.Count(Mat.Water) == water && woodLow > 500,
            "water " + g.Count(Mat.Water) + "/" + water + ", at least " + woodLow + " of 576 wood cells once settled");
        bodies.Clear();

        app.Reset();
        for (int i = 0; i < 900; i++) app.Step();
        var told = new List<string>(); bool calm = true;
        foreach (var b in app.bodies.list) { told.Add(Cx(b).ToString("0") + "," + Cy(b).ToString("0") + " at " + Speed(b).ToString("0.0") + " m/s"); calm &= Speed(b) < 1; }
        Add("the sandbox with its wood settles", calm && app.bodies.list.Count == 9, "bodies at " + string.Join("  ", told));

        // the same way across as before, now with its wood there: the plank on the pool must not shut the player in
        app.Reset();
        var me = app.player; int n = 0;
        while (n < 600 && me.X < 104) { app.Step(1); n++; }
        while (n < 2400 && me.X < 240) { app.Step(1); n++; }
        while (n < 2400 && me.X < 266) { if (n % 40 == 0) me.Step(1, true, true); app.Step(1, true); n++; }
        Add("the player gets across with the wood there", me.X >= 266, "at x " + me.X.ToString("0") + " after " + (n / 60f).ToString("0") + " s, plank at " + Cx(app.bodies.list[1]).ToString("0") + "," + Cy(app.bodies.list[1]).ToString("0"));
    }

    void Fire()
    {
        var pool = Box(120, 100); Fill(pool, Mat.Oil, 1, 1, 118, 8); int rock = pool.Count(Mat.Rock); pool.Ignite(10, 8);
        int flames = 0, smoke = 0;
        for (int i = 0; i < 3000; i++) { pool.Step(); flames = Mathf.Max(flames, pool.Count(Mat.Fire)); if (i % 30 == 0) smoke = Mathf.Max(smoke, pool.Count(Mat.Smoke)); }
        Add("oil burns away with flames and smoke, and it all clears", pool.Count(Mat.Oil) == 0 && flames > 30 && smoke > 30 && pool.Count(Mat.Fire) + pool.Count(Mat.Smoke) == 0 && pool.Awake == 0 && pool.Count(Mat.Rock) == rock,
            "oil left " + pool.Count(Mat.Oil) + ", at most " + flames + " flames and " + smoke + " smoke, " + pool.Awake + " blocks awake after 50 s");

        // how much a fire leaves is chance: lit in six places, on the average
        int oil = 0, left = 0;
        for (int at = 10; at <= 110; at += 20)
        {
            var film = Box(120, 100); Fill(film, Mat.Water, 1, 1, 118, 10); Fill(film, Mat.Oil, 1, 11, 118, 13); Run(film, 100); oil += film.Count(Mat.Oil); film.Ignite(at, 13); film.Ignite(at + 1, 13); Run(film, 2400); left += film.Count(Mat.Oil);
        }
        Add("oil burns floating on water", left < oil / 6, left / 6 + " of " + oil / 6 + " left after 40 s, on the average of six fires");

        var beam = Box(120, 100); Fill(beam, Mat.Wood, 20, 20, 99, 25); beam.Ignite(20, 22); Run(beam, 300); int early = beam.Count(Mat.Wood); Run(beam, 3600);
        Add("fire creeps along wooden terrain and eats it", early > 420 && beam.Count(Mat.Wood) < 40, early + " of 480 left after 5 s, " + beam.Count(Mat.Wood) + " after 65 s");

        var wet = Box(120, 100); Fill(wet, Mat.Wood, 20, 1, 99, 10); wet.Ignite(60, 10); Run(wet, 40); int lit = MaterialTest.Burning(wet); Fill(wet, Mat.Water, 30, 40, 90, 70); Run(wet, 240);
        Add("water puts fire out", lit > 0 && MaterialTest.Burning(wet) == 0 && wet.Count(Mat.Wood) > 700, lit + " cells alight, then " + MaterialTest.Burning(wet) + "; wood " + wet.Count(Mat.Wood) + " of 800");

        var quench = Box(120, 100); Fill(quench, Mat.Water, 1, 1, 118, 20); Fill(quench, Mat.Lava, 40, 50, 80, 60); int water = quench.Count(Mat.Water), stone = quench.Count(Mat.Rock), steam = 0;
        for (int i = 0; i < 2400; i++) { quench.Step(); if (i % 10 == 0) steam = Mathf.Max(steam, quench.Count(Mat.Steam)); }
        Add("lava in water turns to rock and steam, and the steam comes back as water", quench.Count(Mat.Rock) > stone + 100 && steam > 30 && Mathf.Abs(quench.Count(Mat.Water) - water) < water / 20,
            (quench.Count(Mat.Rock) - stone) + " rock, up to " + steam + " steam, water " + quench.Count(Mat.Water) + " of " + water);

        int Reach(Mat m) { var g = Box(200, 100); Fill(g, m, 1, 1, 30, 30); Run(g, 60); int r = 0; for (int x = 1; x < 199; x++) if (g.Get(x, 1) == m) r = x; return r; }
        int lava = Reach(Mat.Lava), flood = Reach(Mat.Water);
        Add("lava runs slowly", lava > 30 && lava < flood * .75f, "in one second lava reaches " + lava + ", water " + flood);

        var molten = Box(400, 150); Fill(molten, Mat.Lava, 180, 1, 219, 80); Run(molten, 2400);
        int tall = 0; for (int x = 1; x < 399; x++) for (int y = 1; y < 149; y++) if (molten.Get(x, y) == Mat.Lava) tall = Mathf.Max(tall, y);
        Add("lava levels out like a liquid", tall < 16 && molten.Count(Mat.Lava) == 3200, "a column 40 wide and 80 high is " + tall + " high after 40 s");

        var post = Box(120, 100); Fill(post, Mat.Wood, 40, 1, 45, 20); Fill(post, Mat.Lava, 1, 1, 39, 8); Run(post, 600);
        Add("lava sets wood alight", post.Count(Mat.Wood) < 120 && (MaterialTest.Burning(post) > 0 || post.Count(Mat.Wood) < 100), post.Count(Mat.Wood) + " of 120 wood left, " + MaterialTest.Burning(post) + " alight");

        var haze = Box(60, 100); Fill(haze, Mat.Smoke, 10, 10, 50, 30); Fill(haze, Mat.Sand, 20, 60, 40, 70); int sand = haze.Count(Mat.Sand); Run(haze, 120);
        int floor = 0; for (int x = 1; x < 59; x++) if (haze.Get(x, 1) == Mat.Sand) floor++;
        Add("sand falls through smoke", floor > 10 && haze.Count(Mat.Sand) == sand, "grains on the floor " + floor + ", sand " + haze.Count(Mat.Sand) + "/" + sand);

        // an object on fire is eaten away
        var yard = Box(160, 100); var bodies = new Bodies(yard);
        bodies.Drop(new Vector2(60, 7), 12, 12);
        for (int i = 0; i < 60; i++) { bodies.Step(null); yard.Step(); }
        for (int x = 54; x < 66; x++) yard.Ignite(x, 1);
        int parts = 1;
        for (int i = 0; i < 3600; i++) { bodies.Step(null); yard.Step(); parts = Mathf.Max(parts, bodies.list.Count); }
        int pixels = 0; foreach (var b in bodies.list) pixels += b.shape.Count;
        Add("a crate on fire burns up", pixels < 40 && yard.Count(Mat.Wood) <= pixels + 4, pixels + " of 144 pixels left, in " + bodies.list.Count + " bodies (at most " + parts + " at once)");
        bodies.Clear();
    }

    void Chemistry()
    {
        var vat = Box(200, 120); Fill(vat, Mat.Water, 1, 1, 198, 30); Run(vat, 60); Fill(vat, Mat.Acid, 80, 60, 119, 79);
        int water = vat.Count(Mat.Water), gas = 0;
        for (int i = 0; i < 600; i++) { vat.Step(); if (i % 10 == 0) gas = Mathf.Max(gas, vat.Count(Mat.Fumes)); }
        Add("acid burns water into gas and is used up", water - vat.Count(Mat.Water) > 800 && gas > 500 && vat.Count(Mat.Acid) < 80,
            (water - vat.Count(Mat.Water)) + " water eaten, up to " + gas + " gas, acid left " + vat.Count(Mat.Acid) + " of 800");

        var tank = Box(120, 100); Fill(tank, Mat.Metal, 20, 1, 99, 12); Fill(tank, Mat.Acid, 30, 13, 89, 30); gas = 0;
        for (int i = 0; i < 1200; i++) { tank.Step(); if (i % 10 == 0) gas = Mathf.Max(gas, tank.Count(Mat.Fumes)); }
        Add("acid burns metal into gas", tank.Count(Mat.Metal) < 500 && gas > 20, tank.Count(Mat.Metal) + " of 960 metal left, up to " + gas + " gas");

        var roof = Box(120, 100); Fill(roof, Mat.Rock, 20, 60, 99, 64); Fill(roof, Mat.Fumes, 30, 30, 89, 50); Run(roof, 90);
        int low = 99, under = 0; for (int y = 59; y > 0; y--) for (int x = 20; x < 100; x++) if (roof.Get(x, y) == Mat.Fumes) { low = y; if (y == 59) under = x; }
        int pooled = roof.Count(Mat.Fumes); roof.Ignite(under, 59); Run(roof, 60);
        Add("gas pools under a ceiling and goes up all at once", low > 30 && pooled > 1000 && roof.Count(Mat.Fumes) < pooled / 10,
            pooled + " gas, none below row " + low + "; a second after a spark " + roof.Count(Mat.Fumes));

        var keg = Box(200, 120); Fill(keg, Mat.Gunpowder, 20, 1, 140, 8); Fill(keg, Mat.Sand, 141, 1, 170, 6); Fill(keg, Mat.Rock, 60, 30, 100, 34); Fill(keg, Mat.Wood, 30, 16, 50, 19);
        int sand = keg.Count(Mat.Sand), stone = keg.Count(Mat.Rock), wood = keg.Count(Mat.Wood); keg.Ignite(20, 8);
        int burnt = -1; for (int i = 1; i <= 2400; i++) { keg.Step(); if (burnt < 0 && keg.Count(Mat.Gunpowder) == 0) burnt = i; }
        Add("gunpowder goes up in a chain, throws sand and breaks wood",
            burnt > 3 && burnt < 180 && keg.Count(Mat.Sand) >= sand && keg.Count(Mat.Wood) < wood && keg.Awake == 0,
            "all gone in " + burnt + " steps, sand " + keg.Count(Mat.Sand) + "/" + sand + ", rock " + keg.Count(Mat.Rock) + "/" + stone + ", wood " + keg.Count(Mat.Wood) + "/" + wood + ", " + keg.Awake + " blocks awake");

        var block = Box(120, 100); Fill(block, Mat.Ice, 40, 1, 79, 20);
        for (int i = 0; i < 10; i++) { Fill(block, Mat.Fire, 45, 21, 75, 23); Run(block, 20); }
        Add("fire melts ice into water", block.Count(Mat.Ice) < 790 && block.Count(Mat.Water) > 10, "ice " + block.Count(Mat.Ice) + " of 800, water " + block.Count(Mat.Water));

        var pond = Box(200, 100); Fill(pond, Mat.Water, 1, 1, 198, 10); Fill(pond, Mat.Ice, 90, 11, 110, 14); int ice = pond.Count(Mat.Ice); Run(pond, 2400);
        Add("ice freezes the surface of water beside it", pond.Count(Mat.Ice) > ice + 30, "from " + ice + " to " + pond.Count(Mat.Ice) + " in 40 s");

        var thaw = Box(120, 100); Fill(thaw, Mat.Ice, 60, 1, 80, 20); Fill(thaw, Mat.Lava, 1, 1, 59, 30); Run(thaw, 900);
        Add("lava melts ice", thaw.Count(Mat.Ice) < 300, "ice " + thaw.Count(Mat.Ice) + " of 420");

        var forge = Box(120, 100); Fill(forge, Mat.Metal, 60, 1, 80, 20); Fill(forge, Mat.Lava, 1, 1, 59, 30); int melt = 0;
        for (int i = 0; i < 900; i++) { forge.Step(); if (i % 10 == 0) melt = Mathf.Max(melt, forge.Count(Mat.Molten)); }
        Add("lava melts metal", forge.Count(Mat.Metal) < 300 && melt > 100, "metal " + forge.Count(Mat.Metal) + " of 420, up to " + melt + " molten");

        var mould = Box(120, 100); Fill(mould, Mat.Molten, 20, 1, 60, 8); int cast = mould.Count(Mat.Molten); Run(mould, 1500);
        var quench = Box(120, 100); Fill(quench, Mat.Water, 1, 1, 118, 20); Fill(quench, Mat.Molten, 50, 40, 69, 49); int poured = quench.Count(Mat.Molten); Run(quench, 600);
        Add("molten metal sets in air and turns to metal sand in water", mould.Count(Mat.Metal) == cast && quench.Count(Mat.Filings) == poured,
            "set " + mould.Count(Mat.Metal) + " of " + cast + "; sand " + quench.Count(Mat.Filings) + " of " + poured);

        // a crate beside a charge is thrown
        var range = Box(300, 120); var things = new Bodies(range);
        var crate = things.Drop(new Vector2(120, 17), 32, 32);
        for (int i = 0; i < 60; i++) { things.Step(null); range.Step(); }
        float x0 = crate.physics.position.x * App.CellsPerMetre;
        Fill(range, Mat.Gunpowder, 80, 1, 100, 10); range.Ignite(80, 10);
        float fast = 0; for (int i = 0; i < 180; i++) { things.Step(null); range.Step(); foreach (var b in things.list) fast = Mathf.Max(fast, b.physics.linearVelocity.magnitude); }
        float thrown = things.list.Count > 0 ? things.list[0].physics.position.x * App.CellsPerMetre - x0 : 0;
        Add("an explosion throws a crate", thrown > 15 && fast < 25, "moved " + thrown.ToString("0") + " cells, never faster than " + fast.ToString("0.0") + " m/s, " + things.list.Count + " bodies");
        things.Clear();
    }

    static readonly Mat[] Solids = Array.FindAll((Mat[])Enum.GetValues(typeof(Mat)), m => m is not (Mat.Actor or Mat.Hover or Mat.GoldSet) && Core.Material.All[(int)m].kind == Kind.Static);      // (a floating stone does not fall, and gold while it is set is of a moment: both are in KindsTest)

    void Objects()
    {
        app.bodies.Clear();
        Cells g = null; Bodies bodies = null;
        void New(int w, int h) { bodies?.Clear(); g = Box(w, h); bodies = new Bodies(g); }
        void Run(int steps) { for (int i = 0; i < steps; i++) { bodies.Step(null); g.Step(); } }
        float Cy(Bodies.Body b) => b.physics.position.y * App.CellsPerMetre;

        // the same fall for all, and then each by its own weight: 32 high, it floats with density / 4 of it under
        int row = 100 + 90 * Solids.Length; New(row, 400); foreach (var m in Solids) bodies.Drop(new Vector2(50 + 90 * Array.IndexOf(Solids, m), 330), 32, 32, m);
        Run(60); float low = 999, high = 0; foreach (var b in bodies.list) { low = Mathf.Min(low, Cy(b)); high = Mathf.Max(high, Cy(b)); }
        Add("objects of every solid fall alike", high - low < .5f && low < 180, "from 330, a second later all between " + low.ToString("0.0") + " and " + high.ToString("0.0"));
        New(row, 300); Fill(g, Mat.Water, 1, 1, row - 2, 100); foreach (var m in Solids) bodies.Drop(new Vector2(50 + 90 * Array.IndexOf(Solids, m), 160), 32, 32, m);
        Run(700); var rest = new List<string>(); foreach (var b in bodies.list) rest.Add(b.mat + " " + Cy(b).ToString("0"));
        float Of(Mat m) => Cy(bodies.list.Find(b => b.mat == m));
        Add("wood and ice float, ice lower; rock and metal sink", Of(Mat.Rock) < 20 && Of(Mat.Metal) < 20 && Of(Mat.Wood) > Of(Mat.Ice) + 5 && Of(Mat.Ice) > 85 && Of(Mat.Glass) < 20 && Of(Mat.Crystal) < 20 && Of(Mat.Coal) < 20 && bodies.list.Count == Solids.Length, "in water 100 deep: " + string.Join(", ", rest));

        // each is eaten by what eats its material, and only while it is an object does it move
        // (the lava may set against the ice and shield it, about one time in five: the best of three)
        int iceLeft = 1024; for (int go = 0; go < 3; go++) { New(300, 120); bodies.Drop(new Vector2(60, 17), 32, 32, Mat.Ice); Fill(g, Mat.Lava, 100, 1, 200, 12); Run(900); iceLeft = Mathf.Min(iceLeft, g.Count(Mat.Ice)); }
        New(300, 120); bodies.Drop(new Vector2(60, 17), 32, 32, Mat.Metal); Fill(g, Mat.Lava, 100, 1, 250, 25); int molten = 0; for (int i = 0; i < 900; i++) { Run(1); if (i % 10 == 0) molten = Mathf.Max(molten, g.Count(Mat.Molten)); }
        New(300, 120); bodies.Drop(new Vector2(60, 17), 32, 32, Mat.Rock); Run(5); int stone = g.Count(Mat.Rock); Fill(g, Mat.Acid, 85, 1, 200, 30); Run(1200); int stoneLeft = g.Count(Mat.Rock);
        Add("objects melt and corrode as their material does", iceLeft < 700 && molten > 60 && stoneLeft < stone - 500, "ice " + iceLeft + " of 1024 beside lava; metal gave " + molten + " molten; acid took " + (stone - stoneLeft) + " of rock");

        // a drawing over water, sand and terrain
        New(300, 200); Fill(g, Mat.Water, 1, 1, 140, 50); Fill(g, Mat.Sand, 141, 1, 298, 50); Fill(g, Mat.Rock, 180, 51, 298, 60); Run(200);
        int water = g.Count(Mat.Water), sand = g.Count(Mat.Sand); var drawing = new Dictionary<(int x, int y), byte>();
        for (int x = 100; x < 200; x++) for (int y = 40; y < 56; y++) drawing[(x, y)] = 7;
        bodies.Adopt(drawing, Mat.Metal); int made = bodies.list.Count, size = made > 0 ? bodies.list[0].shape.Count : 0; Run(300);
        Add("a drawing makes room for itself and loses nothing", made == 1 && size > 1200 && size < 1600 && g.Count(Mat.Water) == water && g.Count(Mat.Sand) == sand,
            made + " object of " + size + " cells out of 1600 drawn, the rest was terrain; water " + g.Count(Mat.Water) + "/" + water + ", sand " + g.Count(Mat.Sand) + "/" + sand);

        New(App.W, App.H); drawing.Clear(); for (int x = 300; x < 560; x++) for (int y = 200; y < 400; y++) if ((x - 430) * (x - 430) / 169f + (y - 300) * (y - 300) / 100f < 100) drawing[(x, y)] = 9;
        Fill(g, Mat.Water, 1, 1, App.W - 2, 80); var clock = System.Diagnostics.Stopwatch.StartNew(); bodies.Adopt(drawing, Mat.Rock); double born = clock.Elapsed.TotalMilliseconds;
        double worst = 0; for (int i = 0; i < 200; i++) { clock.Restart(); Run(1); worst = Math.Max(worst, clock.Elapsed.TotalMilliseconds); }
        Add("a huge object can be drawn", bodies.list.Count == 1 && born < 60 && worst < 22, drawing.Count + " cells: " + born.ToString("0") + " ms to make, " + worst.ToString("0") + " ms its slowest step");
        bodies.Clear();
    }

    // the newer materials and energies with objects and the player
    void Meeting()
    {
        app.bodies.Clear();
        Cells g = null; Bodies bodies = null;
        void New(int w, int h) { bodies?.Clear(); g = Box(w, h); bodies = new Bodies(g); }
        void Run(int steps, Player p = null, Action each = null) { for (int i = 0; i < steps; i++) { each?.Invoke(); p?.Step(0, false, false); bodies.Step(p); g.Step(); } }
        void Disc(Mat m, int cx, int cy, int r) { for (int y = -r; y <= r; y++) for (int x = -r; x <= r; x++) if (x * x + y * y <= r * r && g.Get(cx + x, cy + y) == Mat.Air) g.Set(cx + x, cy + y, m); }
        float Cx(Bodies.Body b) => b.physics.position.x * App.CellsPerMetre;
        float Cy(Bodies.Body b) => b.physics.position.y * App.CellsPerMetre;

        // on mercury everything floats, by its weight, and lies flat
        int row = 100 + 110 * Solids.Length; New(row, 200); Fill(g, Mat.Mercury, 1, 1, row - 2, 60); int hg = g.Count(Mat.Mercury);
        foreach (var m in Solids) bodies.Drop(new Vector2(60 + 110 * Array.IndexOf(Solids, m), 100), 32, 32, m);
        Run(900); bool order = true; float speed = 0; var rest = new List<string>();
        foreach (var b in bodies.list) { rest.Add(b.mat + " " + Cy(b).ToString("0")); speed = Mathf.Max(speed, b.physics.linearVelocity.magnitude); foreach (var c in bodies.list) if (Core.Material.All[(int)b.mat].density > Core.Material.All[(int)c.mat].density && Cy(b) > Cy(c) + 1) order = false; }
        Add("every solid lighter than mercury floats on it, the heavier the lower, and gold sinks", order && bodies.list.TrueForAll(b => Core.Material.All[(int)b.mat].density > 13.2f ? Cy(b) < 20 : Cy(b) > 40) && speed < .3f && g.Count(Mat.Mercury) == hg, "60 deep: " + string.Join(", ", rest) + "; fastest " + speed.ToString("0.00") + " m/s; mercury " + g.Count(Mat.Mercury) + "/" + hg);
        New(300, 200); Fill(g, Mat.Mercury, 1, 1, 298, 60); hg = g.Count(Mat.Mercury); var he = new Player(g, 140, 80); Run(600, he); float feet = he.Y; Run(60, he);
        Add("the player floats high on mercury, at rest", feet > 45 && feet < 62 && Mathf.Abs(he.Y - feet) < 1 && g.Count(Mat.Mercury) == hg, "feet at " + feet.ToString("0.0") + " and " + he.Y.ToString("0.0") + ", surface at 61; mercury " + g.Count(Mat.Mercury) + "/" + hg);

        // the magnet picks up a metal crate, not a wooden one, and drops it
        New(400, 250); var iron = bodies.Drop(new Vector2(150, 17), 32, 32, Mat.Metal); var wood = bodies.Drop(new Vector2(250, 17), 32, 32); Run(30);
        Run(240, null, () => Disc(Mat.Magnet, 200, 80, 12)); float up = Cy(iron), at = Cx(iron), other = Cx(wood), fast = iron.physics.linearVelocity.magnitude; Run(300);
        Add("magnetism holds up a metal object, not a wooden one, and lets go", up > 55 && Mathf.Abs(at - 200) < 25 && Mathf.Abs(other - 250) < 1 && fast < 2 && Cy(iron) < 20 && bodies.list.Count == 2,
            "metal at " + at.ToString("0") + ", " + up.ToString("0") + " towards 200, 80 at " + fast.ToString("0.0") + " m/s; then down to " + Cy(iron).ToString("0") + "; wood at " + other.ToString("0"));

        // a metal object conducts, moving or not, and a crystal keeps its charge while it moves
        New(400, 250); Fill(g, Mat.Metal, 1, 1, 100, 3); iron = bodies.Drop(new Vector2(110, 60), 60, 8, Mat.Metal); Run(200); int lit = 0;
        for (int i = 0; i < 60; i++) { g.Electrify(2, 2); Run(1); int n = 0; foreach (var (x, y) in iron.cells) if (g.charge[y * g.W + x] != 0) n++; lit = Mathf.Max(lit, n); }
        var gem = bodies.Drop(new Vector2(250, 180), 24, 24, Mat.Crystal); Run(2); for (int i = 0; i < 100; i++) { var (x, y) = gem.cells[i * 5]; g.Electrify(x, y); }
        int Held() { int n = 0; foreach (var (x, y) in gem.cells) n += g.Life(x, y); return n; }
        int before = Held(); Run(200); int after = Held();
        Add("metal objects conduct and a falling crystal keeps its charge", lit > 300 && before > 5000 && Mathf.Abs(after - before) < before * .1f, lit + " of " + iron.cells.Count + " cells lit; crystal " + before + ", after the fall " + after);

        // salt eats a block of ice; cold puts out a burning crate; sodium throws one; cement takes hold round one and round the player
        New(300, 200); var ice = bodies.Drop(new Vector2(100, 17), 32, 32, Mat.Ice); Run(5); Fill(g, Mat.Salt, 84, 40, 116, 50); Run(1800); int iceLeft = g.Count(Mat.Ice), brine = g.Count(Mat.Brine);
        New(300, 200); var crate = bodies.Drop(new Vector2(100, 17), 32, 32); Run(5); for (int x = 84; x < 116; x++) g.Ignite(x, 32); Run(60); int burning = MaterialTest.Burning(g);
        for (int k = 0; k < 12; k++) { for (int x = 80; x < 120; x++) for (int y = 20; y < 45; y++) if (g.Get(x, y) == Mat.Air) g.Set(x, y, Mat.Frost); else g.Chill(x, y); Run(20); }
        Run(200); int still = MaterialTest.Burning(g), pieces = bodies.list.Count;
        Add("salt melts an object of ice, cold puts out a burning crate", iceLeft < 800 && brine > 200 && burning > 20 && still == 0 && pieces == 1, "ice " + iceLeft + " of 1024, brine " + brine + "; " + burning + " cells alight, then " + still + ", " + pieces + " crate");
        // set round whoever has a way out, cement does not hold him: the player jumps from chest deep, and a crate half in it is pulled up
        New(300, 200); Fill(g, Mat.Rock, 60, 1, 63, 25); Fill(g, Mat.Rock, 200, 1, 203, 25); he = new Player(g, 90, 1); crate = bodies.Drop(new Vector2(150, 17), 32, 32); Run(30, he);
        for (int y = 1; y < 15; y++) for (int x = 64; x < 200; x++) if (g.Get(x, y) == Mat.Air) g.Set(x, y, Mat.Cement);
        Run(4500, he); bool hard = g.Count(Mat.Cement) == 0; float deep = he.Y, best = 0;
        for (int i = 0; i < 40; i++) { he.Step(0, i == 0, false); bodies.Step(he); g.Step(); best = Mathf.Max(best, he.Y); }
        for (int i = 0; i < 90; i++) { crate.physics.linearVelocity = new Vector2(0, 5); Run(1, he); }
        Add("cement lets go of what has a way out", hard && best > deep + 15 && Cy(crate) > 45 && bodies.list.Count == 1, "set: " + hard + "; the player from " + deep.ToString("0") + " jumps to " + best.ToString("0") + ", the crate pulled up to " + Cy(crate).ToString("0"));

        // coal burns as an object, thermite melts one of metal, and heavy gas puts out a crate
        New(300, 200); bodies.Drop(new Vector2(100, 17), 32, 32, Mat.Coal); Run(5); for (int x = 84; x < 116; x++) g.Ignite(x, 32); Run(900); int coal = g.Count(Mat.Coal), embers = MaterialTest.Burning(g); Run(2400); int ash = g.Count(Mat.Coal);
        New(300, 200); bodies.Drop(new Vector2(100, 17), 32, 32, Mat.Metal); Run(5); Fill(g, Mat.Thermite, 84, 34, 116, 44); g.Ignite(100, 44); Run(600); int metal = 0; foreach (var b in bodies.list) metal += b.shape.Count;
        New(300, 200); Fill(g, Mat.Rock, 60, 1, 63, 70); Fill(g, Mat.Rock, 137, 1, 140, 70); bodies.Drop(new Vector2(100, 17), 32, 32); Run(5); for (int x = 84; x < 116; x++) g.Ignite(x, 32); Run(60); int hot = MaterialTest.Burning(g); Fill(g, Mat.Heavy, 64, 75, 136, 120); Run(400);
        Add("coal, thermite and heavy gas work on objects", coal > 850 && embers > 20 && ash < coal - 60 && metal < 900 && hot > 20 && MaterialTest.Burning(g) == 0, "coal " + coal + " of 1024 after 15 s with " + embers + " alight, " + ash + " after 55; metal " + metal + " of 1024 under thermite; crate " + hot + " cells alight, then " + MaterialTest.Burning(g));
        New(200, 200); Fill(g, Mat.Brine, 1, 1, 198, 40); Fill(g, Mat.Water, 1, 41, 198, 80); crate = bodies.Drop(new Vector2(100, 110), 32, 32); var raft = bodies.Drop(new Vector2(40, 110), 40, 10); Run(200); Fill(g, Mat.Salt, 150, 90, 180, 100); int wet = g.Count(Mat.Water) + g.Count(Mat.Brine) + g.Count(Mat.Salt); Run(1200);
        float sway = Mathf.Max(crate.physics.linearVelocity.magnitude, raft.physics.linearVelocity.magnitude), lean = Mathf.Abs(Mathf.Atan2(crate.physics.rotation.sin, crate.physics.rotation.cos)) % (Mathf.PI / 2); lean = Mathf.Min(lean, Mathf.PI / 2 - lean) * Mathf.Rad2Deg;
        Add("crates float where salt dissolves, flat and still", Cy(crate) > 80 && Cy(raft) > 75 && sway < .3f && lean < 2 && g.Count(Mat.Water) + g.Count(Mat.Brine) + g.Count(Mat.Salt) == wet, "at " + Cy(crate).ToString("0") + " and " + Cy(raft).ToString("0") + ", leaning " + lean.ToString("0.0") + ", " + sway.ToString("0.00") + " m/s; liquid and salt " + (g.Count(Mat.Water) + g.Count(Mat.Brine) + g.Count(Mat.Salt)) + "/" + wet);
        // pushed under the floor or into a wall, a piece comes back
        New(120, 100); var low = bodies.Drop(new Vector2(60, 12), 8, 8, Mat.Slag); var aside = bodies.Drop(new Vector2(20, 12), 8, 8, Mat.Slag); Run(20); low.physics.position = new Vector2(60, -2.2f) / App.CellsPerMetre; aside.physics.position = new Vector2(-3, 20) / App.CellsPerMetre; Run(120);
        Add("nothing stays out of the room", Cy(low) > 3 && Cy(low) < 9 && Cx(aside) > 3 && Cy(aside) > 3, "one put under the floor is at " + Cy(low).ToString("0.0") + ", one in the wall at " + Cx(aside).ToString("0.0"));
        // (with one roll of the dice in twenty it goes off almost under it, and hardly moves it: of five, the middle one)
        var thrown = new List<(float top, float quick)>(); int sodium = 0, na = 0; for (uint k = 0; k < 5; k++)
        {
            bodies.Clear(); g = Box(400, 250, 5 + k); bodies = new Bodies(g); Fill(g, Mat.Water, 1, 1, 398, 40); crate = bodies.Drop(new Vector2(200, 60), 32, 32); Run(300); float calm = Cx(crate), top = 0, quick = 0; Disc(Mat.Sodium, 182, 80, 8); na += g.Count(Mat.Sodium);
            for (int i = 0; i < 300; i++) { Run(1); foreach (var b in bodies.list) { top = Mathf.Max(top, Mathf.Abs(Cx(b) - calm)); quick = Mathf.Max(quick, b.physics.linearVelocity.magnitude); } } thrown.Add((top, quick)); sodium += g.Count(Mat.Sodium);
        }
        thrown.Sort(); Add("sodium in water throws a crate", thrown[2].top > 15 && thrown[2].quick > 3 && sodium == 0, "moved " + thrown[2].top.ToString("0") + " cells, up to " + thrown[2].quick.ToString("0.0") + " m/s; sodium " + sodium + " of " + na);
        New(300, 200); crate = bodies.Drop(new Vector2(80, 17), 32, 32); he = new Player(g, 200, 1); Run(30, he); Fill(g, Mat.Rock, 1, 1, 4, 40); Fill(g, Mat.Cement, 20, 60, 260, 80); int poured = g.Count(Mat.Cement), rock = g.Count(Mat.Rock); Run(4500, he);
        int set = g.Count(Mat.Rock) - rock; for (int i = 0; i < 60; i++) { he.Step(i < 30 ? 1 : -1, i % 20 == 0, false); bodies.Step(he); g.Step(); }
        Add("cement sets around a crate and the player, none lost", set == poured && g.Count(Mat.Actor) == Player.Wide * Player.Tall && bodies.list.Count == 1, set + " of " + poured + " set; the player whole at " + he.X.ToString("0") + ", " + he.Y.ToString("0") + "; " + bodies.list.Count + " crate");
        bodies.Clear();
    }

    // an object of every solid dropped into a tub of every material, and the player let into it: nothing breaks, nobody gets lost
    void Everywhere()
    {
        app.bodies.Clear();
        var bad = new List<string>(); int tried = 0, which = 0;
        foreach (var solid in Solids)
            for (int k = 1; k < Core.Material.All.Length; k++)
            {
                var m = (Mat)k; if (m == Mat.Actor || which++ % MaterialTest.share.of != MaterialTest.share.part) continue;
                var g = Box(160, 140); var bodies = new Bodies(g); Fill(g, Mat.Rock, 1, 1, 3, 60); Fill(g, Mat.Rock, 156, 1, 158, 60); Fill(g, m, 4, 1, 155, 30);
                var him = new Player(g, 20, 80); bodies.Drop(new Vector2(100, 90), 24, 24, solid); string name = solid + " in " + m; tried++;
                for (int i = 0; i < 420; i++)
                {
                    him.Step(i % 120 < 60 ? 1 : -1, i % 50 == 0, i % 3 == 0, i > 300); bodies.Step(him); g.Step();
                    if (i % 60 != 59) continue; for (int t = 0; t < 6 && His(g, him) != Player.Wide * him.High; t++) { him.Step(0, false, false, i > 300); bodies.Step(him); g.Step(); }      // (dust that is falling through him has cells of his until it is out)
                    if (His(g, him) != Player.Wide * him.High) { bad.Add(name + ": player of " + His(g, him)); break; }
                    int held = 0, own = 0, wrong = 0; foreach (bool h in g.held) if (h) held++;
                    foreach (var b in bodies.list)
                    {
                        own += b.cells.Count; var p = b.physics.position; var v = b.physics.linearVelocity;
                        foreach (var (x, y) in b.cells) if (x < b.x0 || x > b.x1 || y < b.y0 || y > b.y1) wrong++;
                        if (float.IsNaN(p.x + p.y + v.x + v.y) || p.x < 0 || p.x > 16 || p.y < 0 || v.magnitude > 60) bad.Add(name + ": object of " + b.shape.Count + " at " + p + " going " + v + ", step " + i + ", he at " + him.X + ", " + him.Y + (him.Down ? " lying" : ""));
                    }
                    if (held != own || wrong > 0) { bad.Add(name + ": " + held + " cells held, " + own + " owned, " + wrong + " outside its box"); break; }
                }
                // what floats does, what is heavier sinks, wherever the liquid is one that stays
                if (Core.Material.All[k].kind == Kind.Liquid && bodies.list.Count == 1 && bodies.list[0].shape.Count == 24 * 24 && g.Count(m) > 4000)
                {
                    float y = bodies.list[0].physics.position.y * 10, own = Core.Material.All[(int)solid].density, sea = Core.Material.All[k].density;
                    if (solid != Mat.Hover && (own < sea * .9f && y < 20 || own > sea * 1.1f && y > 24 && m != Mat.MoltenGlass)) bad.Add(name + ": rests at " + y.ToString("0"));
                }
                bodies.Clear();
            }
        Add("every object and the player get on with every material", bad.Count == 0, tried + " tubs; " + string.Join(" | ", bad));
    }

    // Made out of the table of materials, so that a new one is tried without a line being written for it.
    // An object must be eaten as terrain of the same stuff is, by anything there is: the same slab on the same block, both ways
    void Alike()
    {
        app.bodies.Clear();
        var bad = new List<string>(); int tried = 0, worked = 0, which = 0;
        foreach (var solid in Solids)
            for (int k = 1; k < Core.Material.All.Length; k++)
            {
                var m = (Mat)k; var kind = Core.Material.All[k].kind;
                if (kind == Kind.Static || kind == Kind.Empty || which++ % MaterialTest.share.of != MaterialTest.share.part) continue;
                int[] eaten = new int[2]; int stray = 0, rolls = 0;
                void Roll() { rolls++; for (int way = 0; way < 2; way++)
                {
                    var g = Box(90, 80, (uint)(4 + rolls)); var bodies = new Bodies(g);
                    if (way == 0) Fill(g, solid, 30, 1, 59, 30); else { bodies.Drop(new Vector2(45, 16), 30, 30, solid); for (int i = 0; i < 3; i++) bodies.Step(null); }
                    int before = g.Count(solid); Fill(g, m, 32, 32, 57, 43);
                    for (int i = 0; i < 200; i++) { if (i == 5) for (int x = 32; x < 58; x++) for (int y = 32; y < 44; y++) g.Ignite(x, y); bodies.Step(null); g.Step(); }
                    bodies.Step(null);          // it learns of what the last step ate
                    // (molten stuff that sets, or water that freezes, may give some of it back)
                    int left = 0; foreach (var b in bodies.list) { left += b.shape.Count; if (solid != Mat.Slag) for (int i = 0; i < b.shape.made.Length; i++) if (b.shape.full[i] && b.shape.made[i] != 0) left--; }
                    if (way == 0) { for (int y = 1; y <= 30; y++) for (int x = 30; x < 60; x++) if (g.Get(x, y) == solid) left++; }
                    eaten[way] += 900 - left;
                    // nothing loose may turn up inside what is left of the object
                    if (way == 1 && bodies.list.Count == 1) foreach (var (x, y) in bodies.list[0].cells) if (g.KindAt(x, y) != Kind.Static) stray++;
                    bodies.Clear();
                } }
                bool Unlike() => m != Mat.Gunpowder && Mathf.Abs(eaten[0] - eaten[1]) > Mathf.Max(110 * rolls, eaten[0] * .45f) || m == Mat.Gunpowder && eaten[1] > eaten[0] + 110 * rolls;
                // (where one roll of the dice says they are not alike, six decide)
                Roll(); if (Unlike()) while (rolls < 6) Roll();
                tried++; if (eaten[0] > 40) worked++;
                // (an explosion breaks an object half as far as it breaks the terrain, and throws it)
                // (what any flame melts runs off an object as it moves, and stays as it lies in the terrain: they are not alike)
                if (Core.Material.All[(int)solid].melts != Mat.Air && Core.Material.All[(int)solid].melting == 0 && stray == 0) continue;
                if (Unlike() || stray > 0) bad.Add(m + " on " + solid + ": terrain lost " + eaten[0] / rolls + ", object " + eaten[1] / rolls + (stray > 0 ? ", " + stray + " strays" : ""));
            }
        Add("anything eats an object as it eats terrain", bad.Count == 0, tried + " pairs, " + worked + " of them eat; " + string.Join(" | ", bad));
    }

    // and what is drawn wet must be in the liquid, with every liquid there is: a ball that dams it is dry, one sunk in it is not, nor is one
    // that only drips; and sand is dyed under a pool, not under a film
    void Drawn()
    {
        app.bodies.Clear(); app.Draw();
        var bad = new List<string>(); int tried = 0;
        for (int k = 1; k < Core.Material.All.Length; k++)
        {
            var m = (Mat)k; if (Core.Material.All[k].kind != Kind.Liquid) continue;
            tried++;
            // glass is not eaten by acids; what melts it has no time to
            (int wet, int all, int sand) Try(Action<Cells> pour, bool bed)
            {
                var g = Box(160, 100); var bodies = new Bodies(g); if (bed) Fill(g, Mat.Sand, 1, 1, 158, 20);
                var ball = new Dictionary<(int x, int y), byte>(); int cy = bed ? 40 : 21; for (int y = -20; y <= 20; y++) for (int x = -20; x <= 20; x++) if (x * x + y * y <= 400) ball[(80 + x, cy + y)] = 0;
                bodies.Adopt(ball, Mat.Glass); pour(g); for (int i = 0; i < 4; i++) { bodies.Step(null); g.Step(); }
                var veil = new Veil(g, App.tones); veil.Lay(new Color32[g.W * g.H], bodies, 0, g.W, 0, g.H);
                int wet = 0, all = 0, sand = 0; foreach (var b in bodies.list) foreach (var (x, y) in b.cells) { all++; if (veil.laid[y * g.W + x] != 0) wet++; }
                for (int y = 1; y < 12; y++) for (int x = 1; x < 159; x++) if (veil.laid[y * g.W + x] != 0) sand++;
                bodies.Clear(); return (wet, all, sand);
            }
            var dam = Try(g => Fill(g, m, 1, 1, 50, 22), false);
            var sunk = Try(g => { for (int y = 1; y < 60; y++) for (int x = 1; x < 159; x++) if (g.Get(x, y) == Mat.Air) g.Set(x, y, m); }, false);
            var half = Try(g => { for (int y = 1; y < 21; y++) for (int x = 1; x < 159; x++) if (g.Get(x, y) == Mat.Air) g.Set(x, y, m); }, false);
            var drip = Try(g => { Fill(g, m, 78, 42, 82, 60); }, false);
            var film = Try(g => { for (int x = 1; x < 159; x++) if (g.Get(x, 21) == Mat.Air) g.Set(x, 21, m); }, true);
            if (dam.wet > 0) bad.Add(m + " dammed: " + dam.wet + " wet"); if (sunk.wet < sunk.all * .97f) bad.Add(m + " sunk in it: " + sunk.wet + " of " + sunk.all);
            if (half.wet < half.all * .35f || half.wet > half.all * .62f) bad.Add(m + " half in it: " + half.wet + " of " + half.all); if (drip.wet > 8) bad.Add(m + " dripping: " + drip.wet + " wet");
            if (film.sand > 8) bad.Add(m + " film over sand: " + film.sand + " deep cells dyed");
        }
        Add("only what is in a liquid is drawn wet", bad.Count == 0, tried + " liquids, five ways each; " + string.Join(" | ", bad));
    }

    // a full crystal is brighter, but its texture is still seen; it throws bolts when it is more than half full, and they touch nothing
    void Charged()
    {
        app.Reset(); app.bodies.Clear(); app.clean = App.Clean.All; app.Wipe(); app.clean = App.Clean.Objects;
        var g = app.grid; Fill(g, Mat.Crystal, 400, 60, 459, 119); Fill(g, Mat.Gunpowder, 470, 60, 480, 70); Fill(g, Mat.Rock, 465, 55, 485, 59);
        for (int i = 0; i < 30; i++) app.Step();
        (float mean, float spread) Look(byte held)
        {
            for (int y = 60; y < 120; y++) for (int x = 400; x < 460; x++) g.SetLife(x, y, held);
            for (int i = 0; i < 12; i++) app.Draw();
            // as on the screen: with the light laid over it
            double sum = 0, square = 0; int n = 0;
            for (int y = 66; y < 114; y++) for (int x = 406; x < 454; x++) { var c = app.Seen(x, y); var l = app.glow.Tint(x, y); float a = l.a / 255f, v = Mathf.Lerp(c.r + c.g + c.b, l.r + l.g + l.b, a); sum += v; square += v * v; n++; }
            float mean = (float)(sum / n); return (mean, Mathf.Sqrt((float)(square / n) - mean * mean));
        }
        var empty = Look(0); var full = Look(Cells.Full);
        var told = new List<string>(); bool good = full.mean > empty.mean * 1.25f && full.spread > empty.spread * .9f;
        foreach (int share in new[] { 30, 45, 55, 100 })
        {
            Look((byte)(Cells.Full * share / 100)); app.bolts = new Bolts(); int seen = 0, gems = g.Count(Mat.Crystal), powder = g.Count(Mat.Gunpowder), sparks = 0, charges = 0;
            for (int i = 0; i < 120; i++) { app.Step(); if (i % 2 == 0) app.Draw(); foreach (var _ in app.bolts.Cells) seen++; }
            foreach (byte c in g.charge) if (c != 0) charges++; sparks = g.Count(Mat.Spark) + g.Count(Mat.Fire);
            bool right = seen > 0 == share > 50 && g.Count(Mat.Crystal) == gems && g.Count(Mat.Gunpowder) == powder && sparks == 0 && charges == 0; good &= right;
            told.Add(share + "%: " + (seen > 0 ? "bolts" : "none") + (right ? "" : " WRONG"));
        }
        Add("a charged crystal shines and is still seen, and throws bolts over half", good, "from empty to full, brightness " + empty.mean.ToString("0") + " to " + full.mean.ToString("0") + " and contrast " + empty.spread.ToString("0") + " to " + full.spread.ToString("0") + "; " + string.Join(", ", told));
        app.bodies.Clear(); app.clean = App.Clean.All; app.Wipe(); app.clean = App.Clean.Objects;
    }

    // the bolts stay in what conducts, go out by themselves, and need something that conducts; a charge goes along with what moves
    void Lightning()
    {
        app.Reset(); app.bodies.Clear(); app.clean = App.Clean.All; app.Wipe(); app.clean = App.Clean.Objects;
        var g = app.grid;
        Fill(g, Mat.Rock, 300, 12, 305, 120); Fill(g, Mat.Rock, 500, 12, 505, 120); Fill(g, Mat.Water, 306, 12, 499, 100); Fill(g, Mat.Metal, 420, 40, 470, 50);
        app.player.MoveTo(820, 12);                         // out of it: the pool has to be still, or a ripple leaves a bolt in the air
        for (int i = 0; i < 90; i++) app.Step();
        int drawn = 0, astray = 0, most = 0;
        for (int i = 0; i < 400; i++)
        {
            if (i < 200) { g.Electrify(380, 60); g.Electrify(100, 200); }
            app.Step();
            int n = 0;
            foreach (var (x, y) in app.bolts.Cells) { n++; if (!g.Conducts(x, y)) astray++; }
            drawn += n; most = Mathf.Max(most, n);
        }
        int after = 0; foreach (var _ in app.bolts.Cells) after++;
        Add("bolts keep to what conducts, and go out", drawn > 5000 && astray == 0 && after == 0, "up to " + most + " cells of them at once, " + astray + " where nothing conducts; " + after + " left 3 s later");

        Charged(); g = app.grid;
        var kept = new List<string>(); bool all = true;
        foreach (bool falls in new[] { false, true })
        {
            app.bodies.Clear(); var crate = app.bodies.Drop(new Vector2(650, falls ? 460 : 24), 24, 24, Mat.Metal);
            for (int i = 0; i < (falls ? 12 : 60); i++) app.Step();
            app.grid.Electrify(crate.cells[200].x, crate.cells[200].y);
            for (int i = 0; i < 100; i++) app.Step();
            int n = 0; foreach (var (x, y) in crate.cells) if (g.charge[y * App.W + x] != 0) n++;
            for (int i = 0; i < 80; i++) app.Step();
            int end = 0; foreach (var (x, y) in crate.cells) if (g.charge[y * App.W + x] != 0) end++;
            all &= n > 500 && end == 0; kept.Add((falls ? "falling " : "at rest ") + n + " of 576 cells after 1.7 s, " + end + " after 3");
        }
        Add("a metal object keeps its charge as it moves", all, string.Join("; ", kept));

        app.bodies.Clear(); app.placing = Prop.Crate;
        foreach (var at in new[] { new Vector2(-60, 200), new Vector2(App.W + 5, 200), new Vector2(400, -9), new Vector2(400, 300) }) { app.Use(at, App.Tool.Place); app.Finish(); }
        Add("nothing is placed outside the room", app.bodies.list.Count == 1, app.bodies.list.Count + " of 4 clicks left an object, one was in the room");
        app.bodies.Clear();
    }

    // with Shift a wavering hand draws straight, level, upright or aslant, as terrain and with the eraser; let go in mid stroke, it is free again
    void Strokes()
    {
        var lines = new List<string>(); bool trued = true; app.loose = false; app.brush = Mat.Rock; app.radius = 3;
        foreach (var (way, name) in new[] { (new Vector2(1, 0), "level"), (new Vector2(0, 1), "upright"), (new Vector2(-1, 1), "aslant") })
        {
            app.Reset(); app.bodies.Clear(); app.clean = App.Clean.All; app.Wipe(); app.clean = App.Clean.Objects; app.tool = App.Tool.Draw; app.straight = true;
            var start = new Vector2(400.5f, 200.5f); var side = new Vector2(-way.y, way.x).normalized;
            for (int i = 0; i <= 40; i++) app.Use(start + way.normalized * i * 4 + side * (i < 3 ? 0 : 14 * Mathf.Sin(i * .5f)), app.tool);
            app.Finish(); float off = 0, reach = 0;
            for (int y = 100; y < 400; y++) for (int x = 100; x < 800; x++) if (app.grid.Get(x, y) == Mat.Rock) { var d = new Vector2(x + .5f, y + .5f) - start; off = Mathf.Max(off, Mathf.Abs(Vector2.Dot(d, side))); reach = Mathf.Max(reach, Vector2.Dot(d, way.normalized)); }
            trued &= off < 4.5f && reach > 150; lines.Add(name + ": " + reach.ToString("0") + " long, never " + off.ToString("0.0") + " cells off");
        }
        app.straight = false; app.Use(new Vector2(500, 300), app.tool); app.straight = true; app.Use(new Vector2(530, 302), app.tool); app.Use(new Vector2(560, 320), app.tool); app.straight = false; app.Use(new Vector2(560, 340), app.tool); app.Finish();
        bool freed = app.grid.Get(560, 340) == Mat.Rock && app.grid.Get(560, 300) == Mat.Rock && app.grid.Get(545, 311) != Mat.Rock;
        // and its sides are even: no teeth, with a brush of any size
        int teeth = 0;
        foreach (int size in new[] { 1, 4, 11, 24, 61 })
        {
            app.Wipe(); app.clean = App.Clean.All; app.Wipe(); app.clean = App.Clean.Objects; app.radius = size; app.brush = Mat.Rock; app.straight = true;
            for (int i = 0; i <= 10; i++) app.Use(new Vector2(200.5f + i * 40, 250.5f), app.tool);
            app.Finish();
            int row = 0; for (int y = 250; y < 330; y++) if (app.grid.Get(300, y) == Mat.Rock) row = y;
            for (int x = 200; x < 600; x++) if (app.grid.Get(x, row) != Mat.Rock || app.grid.Get(x, row + 1) == Mat.Rock) teeth++;
        }
        app.straight = false; trued &= teeth == 0; lines.Add(teeth + " teeth along its sides");
        Add("with Shift a stroke is straight", trued && freed, string.Join("; ", lines) + (freed ? "; free again when let go" : "; NOT FREE AGAIN"));
        app.radius = 12;
    }

    // the bar and the tools as the mouse uses them
    void Tools()
    {
        app.Reset(); app.bodies.Clear(); app.radius = 6;
        void Press(Toolbar.Button b, bool right = false) { app.bar.Show(b); var at = app.bar.Middle(b); var hit = app.bar.Under(at); if (right) hit.right?.Invoke(); else hit.left?.Invoke(); }
        Toolbar.Button Named(string start) => app.bar.buttons.Find(b => b.tip.StartsWith(start));

        app.Reset(); app.Step();
        string[] said = { app.Named(400, 5), app.Named(190, 30), app.Named(296, 22), app.Named(app.player.Cx + 2, app.player.Cy + 2), app.Named(400, 450) ?? "-", app.Named(-5, 5) ?? "-" };
        Add("the label names what is under the pointer", string.Join("|", said) == "Piedra  (terreno)|Agua|Caja de madera  (objeto)|Jugador|-|-", string.Join("|", said));

        var toggle = Named("Inmortal"); bool was = app.immortal; Press(toggle); bool off = app.immortal; Press(toggle);
        var tank = Named("Jetpack"); bool full = app.endless; Press(tank); bool less = app.endless; app.Step(); bool told = !app.player.Endless; Press(tank);
        Add("his jetpack starts endless and the button changes it", full && !less && told && app.endless, "at first " + full + ", pressed " + less);
        Add("he starts immortal and the button changes it", was && !off && app.immortal && toggle.lit(), "at first " + was + ", pressed " + off + ", again " + app.immortal);

        // what is under a liquid is seen through it: the lower half of a crate and the sand at the bottom, not the half that stands out, nor the air in a boat
        app.Reset(); app.bodies.Clear(); app.clean = App.Clean.All; app.Wipe(); app.clean = App.Clean.Objects; Fill(app.grid, Mat.Rock, 300, 12, 305, 90); Fill(app.grid, Mat.Rock, 500, 12, 505, 90); Fill(app.grid, Mat.Sand, 306, 12, 499, 20); Fill(app.grid, Mat.Water, 306, 21, 499, 70);
        var seen = app.DropBox(new Vector2(350, 95)); var hull = new Dictionary<(int x, int y), byte>(); for (int x = 400; x < 460; x++) for (int y = 75; y < 100; y++) if (x < 405 || x > 454 || y < 80) hull[(x, y)] = 128; app.bodies.Adopt(hull, Mat.Metal);
        app.player.MoveTo(470, 72); for (int i = 0; i < 300; i++) { app.Step(); if (i > 250) app.Draw(); }      // (the colour of the water comes over it little by little, as it is seen)
        app.Draw();
        int Blue(int x, int y) { var c = app.Seen(x, y); return (c.g + c.b) / 2 - c.r; }      // how far it leans to the colour of the water
        float surface = seen.levels.TryGetValue(Mat.Water, out var lv) ? lv : 0; int cy = Mathf.RoundToInt(seen.physics.position.y * 10), sandy = Blue(320, 15); var boat = app.bodies.list.Find(b => b != seen);
        int inside = Mathf.RoundToInt(surface) - 5, bx = Mathf.RoundToInt(boat.physics.position.x * 10); int wetRows = 0; foreach (var c in app.veil.over) if (c.a > 0) wetRows++;
        float Along(int y) { float sum = 0; for (int v = -3; v <= 3; v++) for (int x = 340; x <= 360; x++) sum += Blue(x, y + v); return sum / 147; }      // (its grain is drawn by lot: one cell says little)
        Add("what is under a liquid is seen through it", Along(cy - 12) > Along(cy + 12) + 12 && sandy > -40 && app.grid.Get(bx, inside) == Mat.Air && Blue(bx, inside) < 15 && wetRows > 25 && wetRows < Figure.H - 8,
            "crate, blue under " + Along(cy - 12).ToString("0") + " and over " + Along(cy + 12).ToString("0") + " the surface at " + surface.ToString("0") + "; sand " + sandy + "; inside the boat " + Blue(bx, inside) + "; " + wetRows + " rows of the model wet");

        // the shine is on the surface, and not under what is in the water, him included
        app.Reset(); app.bodies.Clear(); app.clean = App.Clean.All; app.Wipe(); app.clean = App.Clean.Objects; Fill(app.grid, Mat.Rock, 300, 12, 305, 90); Fill(app.grid, Mat.Rock, 500, 12, 505, 90); Fill(app.grid, Mat.Water, 306, 12, 499, 80);
        app.player.MoveTo(400, 45); app.DropBox(new Vector2(350, 90)); for (int i = 0; i < 40; i++) app.Step(); app.Draw();
        int Light(int x, int y) { var c = app.Seen(x, y); return c.r + c.g + c.b; }
        int Over(int x, int y) => Light(x, y) - Light(x, y - 3);      // (than the water just under it: it is clearer in some places than in others)
        int plainWater = Light(450, 40), feet = 0, top = 0; for (int x = app.player.Cx; x < app.player.Cx + Player.Wide; x++) feet += Over(x, app.player.Cy - 1); feet /= Player.Wide;
        int topRow = 0; for (int y = 12; y < 100; y++) if (app.grid.Get(450, y) == Mat.Water) topRow = y; top = Over(450, topRow);
        var box = app.bodies.list[0]; int keel = 0, below = 0; for (int x = box.x0; x <= box.x1; x++) if (app.grid.Get(x, box.y0 - 1) == Mat.Water) { keel += Over(x, box.y0 - 1); below++; } keel /= Mathf.Max(1, below);
        Add("only the surface of the water shines", app.player.Cy > 14 && app.grid.Get(app.player.Cx + 4, app.player.Cy - 1) == Mat.Water && feet < 24 && keel < 24 && top > 45, "water " + plainWater + ", its surface over it " + top + ", under his feet " + feet + ", under a crate " + keel);

        // a pool of lava lights the air over it, orange, and hardly what is behind a wall
        app.Reset(); app.bodies.Clear(); app.clean = App.Clean.All; app.Wipe(); app.clean = App.Clean.Objects; Fill(app.grid, Mat.Lava, 300, 12, 340, 30); Fill(app.grid, Mat.Rock, 350, 12, 370, 120);
        for (int i = 0; i < 30; i++) { app.grid.Step(); app.Draw(); }
        float over = app.glow.At(320, 50), behind = app.glow.At(380, 50), dark = app.glow.At(700, 300); var tint = app.glow.Tint(320, 50);
        Add("lava lights the room, and a wall stops it", over > .12f && behind < over * .4f && dark < .01f && tint.r > tint.g * 1.6f, "over it " + over.ToString("0.00") + ", behind the wall " + behind.ToString("0.00") + ", far away " + dark.ToString("0.00") + "; its colour " + tint);

        // the textures: within the 512 of one no part looks like another, a hole does not move what is left, and an object takes its own along
        var alike = new List<string>(); bool unlike = true;
        foreach (var m in new[] { Mat.Rock, Mat.Wood, Mat.Metal, Mat.Ice, Mat.Coal, Mat.Crystal })          // (glass is almost even: any two places are alike)
        {
            float most = 0; int where = 0;
            for (int shift = 16; shift <= 256; shift += 8) { int same = 0, n = 0; for (int y = 0; y < 480; y += 7) for (int x = 0; x + shift < App.WideView; x += 5) { n++; if (Mathf.Abs(Skin.At((int)m, x, y) - Skin.At((int)m, x + shift, y)) < 12) same++; } if (same / (float)n > most) { most = same / (float)n; where = shift; } }
            unlike &= most < .62f; alike.Add(m + " " + (most * 100).ToString("0") + "% at " + where);
        }
        Add("the textures do not repeat within themselves", unlike, "the most any two places are alike: " + string.Join(", ", alike));
        // and no seam: from one side to the other, and from the top to the foot, they change no more than from any row or column of them to the next. The same of the backdrops, sideways
        var seams = new List<string>(); int looked = 0; string worst = ""; float most1 = 0;
        void Seam(string name, Color32[] p, int w, int h, bool tall)
        {
            looked++; float Off(Color32 a, Color32 b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) + Mathf.Abs(a.a - b.a);
            void One(string side, int many, System.Func<int, float> at) { float edge = at(many - 1), sum = 0, square = 0, high = 0; for (int k = 0; k < many - 1; k++) { float v = at(k); high = Mathf.Max(high, v); sum += v; square += v * v; } float mean = sum / (many - 1), wide = Mathf.Sqrt(Mathf.Max(0, square / (many - 1) - mean * mean)), far = (edge - mean) / (wide + .02f * mean + .01f); if (edge <= high) far = Mathf.Min(far, 3);      // (no more than a joint between two plates, that has others like it)
                if (far > most1) { most1 = far; worst = name + " " + side; } if (far > 4) seams.Add(name + " " + side + " " + far.ToString("0.0")); }
            One("sideways", w, x => { float d = 0; for (int y = 0; y < h; y++) d += Off(p[y * w + x], p[y * w + (x + 1) % w]); return d / h; }); if (tall) One("upwards", h, y => { float d = 0; for (int x = 0; x < w; x++) d += Off(p[y * w + x], p[(y + 1) % h * w + x]); return d / w; });
        }
        foreach (Mat m in System.Enum.GetValues(typeof(Mat))) if (Skin.Has((int)m)) { var p = new Color32[Skin.W * Skin.H]; for (int i = 0; i < p.Length; i++) p[i] = Skin.Colour((int)m, Skin.At((int)m, i % Skin.W, i / Skin.W)); Seam(m.ToString(), p, Skin.W, Skin.H, true); }
        int chose = Backdrop.Chosen; for (int k = 1; k < Backdrop.All.Length; k++) { Backdrop.Chosen = k; Backdrop.Wait(); Seam(Backdrop.All[k].name, Backdrop.All[k].near, Backdrop.W, Backdrop.H, false); Seam(Backdrop.All[k].name + ", its sky", Backdrop.All[k].far, Backdrop.W, Backdrop.H, false); } Backdrop.Chosen = chose;
        int without = 0; for (int k = 1; k < Core.Material.All.Length; k++) if (k != (int)Mat.Actor && Core.Material.All[k].kind != Kind.Energy && k is not ((int)Mat.Barrier or (int)Mat.Alloy or (int)Mat.GoldSet) && !Skin.Has(k)) { without++; seams.Add("none of " + (Mat)k); }
        Add("no texture or backdrop has a seam where it meets itself", seams.Count == 0 && without == 0 && looked == 162, looked + " pictures; the nearest to one: " + worst + ", " + most1.ToString("0.0") + " deviations" + (without > 0 ? "; " + without + " materials WITHOUT A TEXTURE" : "") + (seams.Count > 0 ? "; WRONG: " + string.Join(", ", seams) : ""));
        app.Reset(); app.bodies.Clear(); app.clean = App.Clean.All; app.Wipe(); app.clean = App.Clean.Objects; Fill(app.grid, Mat.Rock, 100, 12, 200, 60); app.Draw(); var stayed = app.Seen(150, 40); app.grid.Set(120, 40, Mat.Air); app.Step(); app.Draw(); bool firm = app.Seen(150, 40).Equals(stayed);
        var box2 = app.DropBox(new Vector2(400, 200), Mat.Wood); app.Step(); byte[] mine = (byte[])box2.shape.tone.Clone(); for (int i = 0; i < 80; i++) app.Step(); int own2 = 0; for (int k = 0; k < box2.cells.Count; k++) if (app.grid.shade[box2.cells[k].y * App.W + box2.cells[k].x] == mine[box2.pixels[k]]) own2++;
        Add("terrain keeps its texture where it is and an object carries its own", firm && own2 == box2.cells.Count && own2 > 900, "terrain " + (firm ? "the same" : "CHANGED") + "; " + own2 + " of " + box2.cells.Count + " cells of a fallen crate show their own pixel");

        // a ready-made crate: three looks, by chance; and for all else the same as wood
        app.Reset(); app.bodies.Clear(); app.clean = App.Clean.All; app.Wipe(); app.clean = App.Clean.Objects;
        var looks = new HashSet<string>(); for (int i = 0; i < 60; i++) { var d = Prop.Crate.Draw(); var key = new System.Text.StringBuilder(); foreach (byte t in d.tone) key.Append((char)(65 + t / 8)); looks.Add(key.ToString()); }
        var crate = app.bodies.Drop(new Vector2(300, 60), Prop.Crate); var plain = app.bodies.Drop(new Vector2(400, 60), 20, 20, Mat.Wood); float heavy = crate.physics.mass, bare = plain.physics.mass;
        for (int i = 0; i < 90; i++) app.Step(); app.Draw(); int painted = 0; foreach (var (x, y) in crate.cells) if (Array.Exists(Prop.Palette, c => { var s = app.Seen(x, y); return c.r == s.r && c.g == s.g && c.b == s.b; })) painted++;
        string called = app.Named(crate.cells[50].x, crate.cells[50].y); float level = crate.physics.position.y - plain.physics.position.y;
        for (int i = 0; i < 20; i++) { app.grid.Ignite(300 - 10 + i, 31); app.grid.Ignite(400 - 10 + i, 31); } for (int i = 0; i < 900; i++) app.Step();
        int[] burnt = { 0, 0 }; foreach (var b in app.bodies.list) burnt[b.prop != null ? 0 : 1] += b.shape.Count;
        app.Reset(); app.bodies.Clear(); app.bodies.Drop(new Vector2(500, 300), Prop.Crate); app.bodies.Cut(new Vector2(500, 300), 4); app.bodies.Cut(new Vector2(500, 306), 4); app.bodies.Cut(new Vector2(500, 294), 4); int parts = app.bodies.list.Count; bool stillCrate = app.bodies.list.TrueForAll(b => b.prop == Prop.Crate);
        app.bodies.Clear(); Press(Named("Caja")); int clicks = 0; for (int k = 0; k < 3; k++) { app.Use(new Vector2(500 + 40 * k, 300), app.tool); app.Use(new Vector2(500 + 40 * k, 300), app.tool); app.Finish(); clicks = app.bodies.list.Count; }
        Add("a ready-made crate has three looks and is wood for all else", looks.Count == 6 && Mathf.Abs(heavy - bare) < .01f && Mathf.Abs(level) < .1f && painted > 300 && called == "Caja de madera  (objeto)" && Mathf.Abs(burnt[0] - burnt[1]) < 90 && parts == 2 && stillCrate && clicks == 3,
            looks.Count + " looks with their mirrors; weighs " + heavy.ToString("0.0") + ", plain wood " + bare.ToString("0.0") + "; " + painted + " of 400 cells in its own colours; after a fire " + burnt[0] + " cells left, plain " + burnt[1] + "; cut, " + parts + " pieces, " + (stillCrate ? "each with its drawing" : "WITHOUT IT") + "; three clicks, " + clicks + "; called " + called);

        int materials = 0; var missing = new List<string>();
        for (int i = 1; i < Core.Material.All.Length; i++)
        {
            var mat = (Mat)i; if (mat == Mat.Actor) continue;
            materials++; app.Reset(); app.bodies.Clear(); app.loose = false; app.tool = App.Tool.Hand;
            var b = app.bar.buttons.Find(x => x.mat == mat);
            if (b == null) { missing.Add(mat + " has no button"); continue; }
            Press(b); int before = app.grid.Count(mat); app.Use(new Vector2(300, 260), app.tool);
            if (app.brush != mat || app.tool != App.Tool.Draw || app.grid.Count(mat) <= before || !b.tip.StartsWith(char.ToUpper(Core.Material.All[i].name[0]).ToString())) missing.Add(mat.ToString());
            app.Finish();
        }
        Add("every material has a button and can be drawn", missing.Count == 0, materials + " materials" + (missing.Count > 0 ? "; not " + string.Join(", ", missing) : ""));

        // terrain stays; an object waits for the button to go up. A fast stroke has no gaps, and each stroke is an object
        app.Reset(); app.bodies.Clear(); app.radius = 6; Press(app.bar.buttons.Find(x => x.mat == Mat.Metal));
        if (app.loose) Press(Named("Los s")); app.Use(new Vector2(300, 260), app.tool); app.Use(new Vector2(380, 260), app.tool); app.Finish();
        int terrain = app.grid.Count(Mat.Metal); for (int i = 0; i < 60; i++) app.Step();
        bool still = terrain > 800 && app.grid.Count(Mat.Metal) == terrain && app.bodies.list.Count == 0;
        Press(Named("Los s")); app.Use(new Vector2(480, 260), app.tool); for (int i = 0; i < 30; i++) app.Step(); app.Use(new Vector2(560, 260), app.tool); for (int i = 0; i < 30; i++) app.Step();
        int waiting = app.bodies.list.Count, shown = app.sketch.Count; app.Finish(); int one = app.bodies.list.Count; float up = app.bodies.list.Count > 0 ? app.bodies.list[0].physics.position.y * 10 : 0;
        for (int i = 0; i < 40; i++) app.Step(); float down = app.bodies.list.Count > 0 ? app.bodies.list[0].physics.position.y * 10 : 0;
        app.Use(new Vector2(600, 260), app.tool); app.Finish();
        Add("an object wakes when the button goes up, terrain stays", still && waiting == 0 && shown > 800 && one == 1 && Mathf.Abs(up - 260) < 2 && down < up - 40 && app.bodies.list.Count == 2,
            "terrain " + (still ? "did not move" : "MOVED") + "; drawing held " + waiting + " objects and " + shown + " cells on show; let go, " + one + " object fell from " + up.ToString("0") + " to " + down.ToString("0") + "; two strokes, " + app.bodies.list.Count + " objects");

        // the hand carries an object up, and it flies on when let go
        app.Reset(); app.bodies.Clear(); var held = app.DropBox(new Vector2(605, 30), Mat.Metal); for (int i = 0; i < 60; i++) app.Step();
        Press(Named("Mano")); var from = new Vector2(605, 28); for (int i = 0; i < 60; i++) { app.Use(Vector2.Lerp(from, new Vector2(610, 250), i / 60f), app.tool); app.Step(); }
        for (int i = 0; i < 40; i++) { app.Use(new Vector2(610, 250), app.tool); app.Step(); }
        float carried = held.physics.position.y * 10; app.Use(new Vector2(700, 300), app.tool); app.Step(); app.Finish(); float flying = held.physics.linearVelocity.x;
        Add("the hand carries and throws an object", Mathf.Abs(carried - 250) < 20 && flying > 3 && app.bodies.list.Count == 1, "carried to " + carried.ToString("0") + " of 250, let go at " + flying.ToString("0.0") + " m/s");

        // the ruler counts both ends, whichever way it is drawn, stays when let go, and goes away with the tool; it moves nothing
        app.Reset(); app.bodies.Clear(); Press(Named("Regla")); int beforeRuler = app.grid.Count(Mat.Water); var said2 = new List<string>();
        foreach (var (x, y) in new[] { (312, 217), (288, 183), (312, 200), (300, 200) }) { app.Use(new Vector2(300.5f, 200.5f), app.tool); app.Use(new Vector2(306, 230), app.tool); app.Use(new Vector2(x + .5f, y + .5f), app.tool); app.Finish(); said2.Add(app.Measure()); }
        app.Draw(); var mark = app.Seen(300, 200); app.Use(new Vector2(-50, 9999), app.tool); app.Draw(); app.Finish(); bool ruled = app.tool == App.Tool.Ruler; Press(Named("Regla")); bool away = app.Measure() == null && app.tool == App.Tool.Draw;
        bool plainRoom = !app.lines; Press(Named("Grilla")); bool lined = app.lines; Press(Named("Grilla"));
        Add("the ruler measures in cells and the grid has its button", string.Join("|", said2) == "13 × 18  ·  22 celdas|13 × 18  ·  22 celdas|13 × 1  ·  13 celdas|1 × 1  ·  1 celda" && mark.r > 200 && ruled && away && plainRoom && lined && !app.lines && app.grid.Count(Mat.Water) == beforeRuler, string.Join(" | ", said2) + (away ? "; put away, gone" : "; IT STAYS"));

        // the eraser cuts, and the button wipes by its three modes
        app.Reset(); app.bodies.Clear(); app.bodies.Drop(new Vector2(500, 250), 100, 14, Mat.Rock); Press(Named("Goma")); app.Use(new Vector2(500, 270), app.tool); app.Use(new Vector2(500, 230), app.tool); app.Finish(); app.Step();
        int halves = app.bodies.list.Count; Press(app.bar.buttons.Find(x => x.mat == Mat.Ice)); app.loose = false; app.Use(new Vector2(300, 260), app.tool); app.Finish(); app.DropBox(new Vector2(300, 400), Mat.Ice); app.Step();
        var trash = Named("Borrar"); while (app.clean != App.Clean.Material) Press(trash, true); Press(trash); int iceGone = app.grid.Count(Mat.Ice), kept = app.bodies.list.Count;
        while (app.clean != App.Clean.Objects) Press(trash, true); int before2 = app.grid.Count(Mat.Rock); Press(trash); int none = app.bodies.list.Count; bool sandStays = app.grid.Count(Mat.Sand) > 0;
        while (app.clean != App.Clean.All) Press(trash, true); Press(trash); int left = 0; for (int i = 1; i < Core.Material.All.Length; i++) if ((Mat)i != Mat.Rock && (Mat)i != Mat.Actor) left += app.grid.Count((Mat)i);
        bool floor = app.grid.Get(400, 5) == Mat.Rock && app.grid.Get(400, 90) == Mat.Air && app.grid.Get(500, 93) == Mat.Air;
        Add("the eraser cuts and the wipe button has its three modes", halves == 2 && iceGone == 0 && kept == 2 && none == 0 && sandStays && left == 0 && floor && app.grid.Count(Mat.Actor) == Player.Wide * Player.Tall,
            halves + " halves; by material, ice left " + iceGone + " and objects kept " + kept + "; objects, " + none + " left with the terrain there; all, " + left + " cells left over the floor");
        app.clean = App.Clean.Objects; app.loose = false; app.tool = App.Tool.Draw; app.radius = 12; app.brush = Mat.Water;
    }

    // anything drawn over anything, as terrain and as objects, with every tool, in the real room, while the player runs about
    void Chaos()
    {
        var random = new System.Random(11); double worst = 0, sum = 0; int steps = 0, broken = 0, strays = 0; string first = "";
        var clock = new System.Diagnostics.Stopwatch();
        for (int round = 0; round < 4; round++)
        {
            app.Reset(); app.tool = App.Tool.Draw;
            for (int stroke = 0; stroke < 60; stroke++)
            {
                Mat m; do m = (Mat)random.Next(1, Core.Material.All.Length); while (m == Mat.Actor);
                app.brush = m; app.loose = random.Next(2) == 0; app.radius = random.Next(2, 26);
                var tool = random.Next(10) == 0 ? App.Tool.Eraser : random.Next(8) == 0 ? App.Tool.Hand : App.Tool.Draw;
                Vector2 a = new Vector2(random.Next(5, 848), random.Next(13, 480)), b = a + new Vector2(random.Next(-90, 90), random.Next(-60, 60));
                int walk = random.Next(-1, 2); bool swim = random.Next(3) == 0;
                for (int i = 0; i < 30; i++)
                {
                    if (i < 10) app.Use(Vector2.Lerp(a, b, i / 9f), tool); else if (i == 10) app.Finish();
                    clock.Restart(); app.Step(walk, swim); double ms = clock.Elapsed.TotalMilliseconds; worst = Math.Max(worst, ms); sum += ms; steps++;
                }
                // every cell of an object is marked as held and of its material, and no other is; the player is whole
                var mine = new HashSet<(int, int)>();
                foreach (var body in app.bodies.list)
                {
                    var p = body.physics.position;
                    if (float.IsNaN(p.x) || p.x < -1 || p.x > App.W / 10f + 1 || p.y < -1 || p.y > App.H / 10f + 1) { broken++; first += " object out at " + p + " after " + m; }
                    foreach (var c in body.cells) mine.Add(c);
                }
                for (int y = 0; y < App.H; y++) for (int x = 0; x < App.W; x++) if (app.grid.held[y * App.W + x] != mine.Contains((x, y))) strays++;
                // (a cell that something is going through is not his for that step: he has it again in the next)
                int he = His(app.grid, app.player); if (he != Player.Wide * Player.Tall) { app.Step(); he = His(app.grid, app.player); }
                if (!app.player.Down && !app.player.Dead && he != Player.Wide * Player.Tall) { broken++; if (first.Length < 300) first += " player of "      /* (knocked down, he is out of the grid) */ + he + " cells after " + m + " " + tool; }
            }
        }
        Add("anything over anything keeps its order", broken == 0 && strays == 0, steps + " steps: " + broken + " broken, " + strays + " stray cells of objects; " + (sum / steps).ToString("0.0") + " ms a step, the slowest " + worst.ToString("0") + first);
        app.bodies.Clear(); app.loose = false; app.radius = 12; app.brush = Mat.Water;
    }

    // which cells of the model's picture are his
    bool[] Outline()
    {
        var one = new Texture2D(Figure.W, Figure.H, TextureFormat.RGBA32, false);
        RenderTexture.active = app.figure.picture; one.ReadPixels(new Rect(0, 0, Figure.W, Figure.H), 0, 0); RenderTexture.active = null;
        return Array.ConvertAll(one.GetPixels32(), c => c.a > 127);
    }

    void Speed()
    {
        app.Reset();
        var clock = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < 300; i++) app.Step();
        double ms = clock.Elapsed.TotalMilliseconds / 300;
        clock.Restart();
        for (int i = 0; i < 60; i++) app.Draw();
        double draw = clock.Elapsed.TotalMilliseconds / 60;
        Add("speed", ms + draw < 13.5f, ms.ToString("0.0") + " ms a step (player, wood and grid) and " + draw.ToString("0.0") + " ms to draw, of 16.7 a frame has");

        app.bodies.Clear();
        var box = app.DropBox(new Vector2(74, 200));
        for (int i = 0; i < 240; i++) app.Step();
        float y = box.physics.position.y * App.CellsPerMetre;
        Add("box2d", Mathf.Abs(y - 142) < 2, "a 32 cell crate dropped on the ledge at 126 rests with its centre at " + y.ToString("0.0"));
        app.bodies.Clear();
    }

    IEnumerator Start()
    {
        yield return null;
        app.plan = TestRoom; app.Reset();
        // the model: as tall as his box, on his feet, and his legs go when he walks. (A mesh with bones changes once a frame, hence the waits)
        for (int i = 0; i < 30; i++) { app.Step(); app.Pose(1 / 60f); }
        yield return null; app.Pose(0); var still = Outline();
        for (int i = 0; i < 20; i++) { app.Step(1); app.Pose(1 / 60f); }
        yield return null; app.Pose(0); var going = Outline();
        int low = 99, high = 0, changed = 0; for (int i = 0; i < still.Length; i++) { if (still[i]) { low = Mathf.Min(low, i / Figure.W); high = Mathf.Max(high, i / Figure.W); } if (still[i] != going[i]) changed++; }
        Add("the astronaut fits his box, stands on his feet and moves", high - low + 1 >= 25 && high - low + 1 <= Player.Tall + 1 && Mathf.Abs(low - Figure.Below) <= 1 && changed > 60, (high - low + 1) + " cells tall over " + Player.Tall + ", his soles " + (low - Figure.Below) + " from the ground, " + changed + " cells change as he runs");
        try
        {
            // all of them, or those named after --sections, so that several copies share them out ("Picture": only the picture)
            var parts = new (string name, Action run)[] { ("Matter", Matter), ("Pour", Pour), ("Body", Body), ("Fire", Fire), ("Chemistry", Chemistry), ("Materials", () => MaterialTest.All(Add)), ("Pairs", () => MaterialTest.Pairs(Add)), ("Minerals", () => MaterialTest.Minerals(Add)), ("Treasure", Treasure), ("Alloys", () => { MaterialTest.Alloys(Add); Kegless(); }), ("Release", Release), ("Speed", () => { Speed(); Sandbox(); }),
                ("Wood", Wood), ("Actors", Living), ("Manners", Manners), ("Tricks", Tricked), ("Gore", Gore), ("Limbs", Limbs), ("Hunt", Hunt), ("Dead", Dead), ("Tall", Tall), ("AtHand", AtHand), ("Maps", Maps), ("Levels", () => { Levels(); app.furnishes = true; }), ("Sites", Sites), ("Decor", Decorations), ("Encounters", Encountered), ("Obelisk", Obelisks), ("Volatile", Volatiles), ("Barrier", Barriers), ("Notes", Notes), ("Saving", Saving), ("Joined", Joined_), ("Pods", Boothed), ("Mended", Mended), ("Twisted", Twisted), ("Kinds", Kinds_), ("Sheets", () => { var old = Sheets.Old("fichas"); Add("the sheets say what there is", old.Count == 0, old.Count == 0 ? "eight" : "old: " + string.Join(", ", old) + ". Corefall.exe --sheets fichas writes them again"); }), ("Stains", Dirtied), ("Vacuum", Vacuumed), ("LetGo", LetGo), ("Dressed", Dressed), ("Each", Each), ("Together", Together), ("Crowd", Crowd), ("Grounds", Grounds), ("Looks", Looks), ("Shared", Shared), ("Altars", () => { Altared(); Replaced(); }), ("Layers", Layered), ("Perks", Improved), ("Objects", () => { Objects(); Silo(); }), ("Meeting", () => { Meeting(); Brittle(); }), ("Outlines", Outlines), ("Everywhere", Everywhere), ("Alike", Alike), ("Drawn", () => { Drawn(); Lightning(); }), ("Tools", () => { Tools(); Strokes(); }), ("Barrels", Barrels), ("Wave", Waved), ("Twins", () => { Twins(); Reached(); Handled(); Heated(); Afloat(); Met(); Soaked(); }), ("Clashes", () => { Clashes(); Lying(); Walking(); Rolling(); Break1(); Break2(); Break3(); }), ("Blows", Blowing), ("Sight", Sighted), ("Lamps", () => { Lamps(); Backdrops(); }), ("Weapons", Weapons), ("Armoury", Armoury), ("Carriers", Carriers), ("Projectiles", Projectiles), ("Range", Range), ("Chaos", Chaos), ("Picture", () => { }) };
            var took = new List<string>(); var watch = new System.Diagnostics.Stopwatch();
            foreach (var part in parts)
            {
                // "Everywhere:2/4": the second of four that share it out
                string asked = Sections == null ? part.name : Array.Find(Sections, n => n == part.name || n.StartsWith(part.name + ":")); if (asked == null) continue;
                var piece = asked.Contains(':') ? asked.Substring(asked.IndexOf(':') + 1).Split('/') : new[] { "1", "1" }; MaterialTest.share = (int.Parse(piece[0]) - 1, int.Parse(piece[1]));
                Engine.Random.InitState(1); App.Dice = new System.Random(1);         // the same run every time: what fails, fails again
                app.Reset(); app.bodies.Clear(); watch.Restart(); part.run(); took.Add(part.name + " " + watch.Elapsed.TotalSeconds.ToString("0"));
            }
            Add("seconds each section took", took.Count > 0, string.Join(", ", took));
        }
        catch (Exception e) { Add("no exceptions", false, e.ToString()); }

        // the report goes out before the picture, and the game closes even if the picture fails
        File.WriteAllText(Arg, JsonUtility.ToJson(report, true));
        if (Sections != null && Array.IndexOf(Sections, "Picture") < 0) { Application.Quit(report.checks.TrueForAll(c => c.passed) ? 0 : 1); yield break; }
        bool pictured = false;
        try
        {
        // for the picture: a shelf for each of the newer materials, caught at work
        app.Reset(); app.clean = App.Clean.All; app.Wipe(); app.clean = App.Clean.Objects;
        var g = app.grid;
        const int Wide = 169, Tall = 138;
        (int x, int y) Shelf(int n) => (4 + n % 5 * Wide, 12 + (2 - n / 5) * Tall);
        void Put(int n, Mat m, int x0, int y0, int x1, int y1) { var (x, y) = Shelf(n); for (int v = y0; v <= y1; v++) for (int u = x0; u <= x1; u++) if (g.Get(x + u, y + v) == Mat.Air) g.Set(x + u, y + v, m); }
        for (int n = 0; n < 15; n++) { if (n < 10) Put(n, Mat.Rock, 0, -4, Wide - 1, -1); Put(n, Mat.Rock, 0, 0, 3, 60); Put(n, Mat.Rock, Wide - 4, 0, Wide - 1, 60); }
        Put(0, Mat.Metal, 20, 50, 100, 53); Put(0, Mat.Metal, 97, 5, 100, 50); Put(0, Mat.Water, 4, 0, 164, 18);
        Put(1, Mat.Mercury, 4, 0, 164, 30); Put(2, Mat.Crystal, 70, 30, 95, 55); Put(3, Mat.Glass, 40, 0, 43, 50); Put(3, Mat.Glass, 120, 0, 123, 50); Put(3, Mat.Glass, 44, 0, 119, 4); Put(3, Mat.Acid, 44, 5, 119, 40);
        Put(4, Mat.Filings, 20, 0, 140, 6); Put(5, Mat.Water, 4, 0, 164, 20); Put(6, Mat.Lava, 4, 0, 164, 12); Put(7, Mat.Water, 4, 0, 164, 25); Put(8, Mat.Water, 4, 0, 164, 25);
        Put(9, Mat.Sand, 70, 0, 100, 25); Put(10, Mat.Coal, 30, 0, 130, 25); Put(11, Mat.Metal, 4, 40, 164, 46); Put(12, Mat.Wood, 30, 0, 130, 14); Put(12, Mat.Oxygen, 4, 15, 164, 80); Put(13, Mat.Oil, 4, 0, 164, 15); Put(14, Mat.Lava, 4, 0, 164, 8); Put(14, Mat.Rock, 40, 90, 130, 97);
        for (int i = 0; i < 60; i++) app.Step();
        for (int k = 0; k < 3; k++) app.DropBox(new Vector2(Shelf(1).x + 40 + 45 * k, Shelf(1).y + 60), new[] { Mat.Rock, Mat.Metal, Mat.Wood }[k]);
        app.DropBox(new Vector2(Shelf(4).x + 125, Shelf(4).y + 25), Mat.Metal);
        for (int x = 0; x < Wide; x++) { g.Ignite(Shelf(10).x + x, Shelf(10).y + 25); g.Ignite(Shelf(13).x + x, Shelf(13).y + 15); } g.Ignite(Shelf(12).x + 80, Shelf(12).y + 14);
        Put(6, Mat.Freezing, 60, 30, 110, 45); Put(7, Mat.Salt, 60, 50, 110, 75); Put(9, Mat.Cement, 60, 50, 110, 70); Put(11, Mat.Thermite, 65, 47, 105, 65); Put(14, Mat.Molecular, 20, 20, 150, 32);
        for (int i = 0; i < 320; i++)
        {
            for (int k = 0; k < 4; k++) { g.Electrify(Shelf(2).x + 70 + (i + k * 6) % 26, Shelf(2).y + 30 + k * 8); Put(5, Mat.Frost, 20 + (i * 37 + k * 31) % 130, 90, 20 + (i * 37 + k * 31) % 130, 90); }
            Put(0, Mat.Spark, 40, 75, 46, 75); var (mx, my) = Shelf(4); for (int y = -12; y <= 12; y++) for (int x = -12; x <= 12; x++) if (x * x + y * y < 144 && g.Get(mx + 80 + x, my + 60 + y) == Mat.Air) g.Set(mx + 80 + x, my + 60 + y, Mat.Magnet);
            if (i == 130) g.Ignite(Shelf(11).x + 85, Shelf(11).y + 60); if (i == 285) Put(8, Mat.Sodium, 75, 28, 90, 38); if (i == 290) Put(13, Mat.Heavy, 90, 40, 160, 60);
            app.Step();
        }
        app.player.MoveTo(Shelf(10).x + 40, Shelf(10).y + 26); for (int i = 0; i < 25; i++) { app.Step(0, true); app.Pose(1 / 60f); app.Draw(); }
        var shown = app.bar.buttons.Find(b => b.mat == Mat.Thermite); app.bar.Show(shown); app.pointer = app.bar.Middle(shown);
        yield return new WaitForEndOfFrame();
        var shot = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.ChangeExtension(Arg, ".png"), shot.EncodeToPNG());
        pictured = true;
        }
        finally { Application.Quit(pictured && report.checks.TrueForAll(c => c.passed) ? 0 : 1); }
    }
}
