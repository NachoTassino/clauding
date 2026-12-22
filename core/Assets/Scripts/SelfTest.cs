using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Core;
using UnityEngine;

// --self-test <report.json>: the promises of the design, checked, plus a picture of the sandbox next to the report.
public class SelfTest : MonoBehaviour
{
    [Serializable] class Check { public string name; public bool passed; public string detail; }
    [Serializable] class Report { public List<Check> checks = new List<Check>(); }

    public App app;
    static string Arg
    {
        get { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "--self-test"); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    }
    public static bool Wanted => Arg != null;

    readonly Report report = new Report();
    void Add(string name, bool passed, string detail) => report.checks.Add(new Check { name = name, passed = passed, detail = detail });

    static Cells Box(int w, int h)
    {
        var g = new Cells(w, h, 5);
        for (int x = 0; x < w; x++) g.Set(x, 0, Mat.Rock);
        for (int y = 0; y < h; y++) { g.Set(0, y, Mat.Rock); g.Set(w - 1, y, Mat.Rock); }
        return g;
    }
    static void Fill(Cells g, Mat m, int x0, int y0, int x1, int y1) { for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) g.Set(x, y, m); }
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
        int Dives(int up, out int trapped)
        {
            var g = Box(160, 260); Fill(g, Mat.Water, 1, 1, 158, 50); Run(g, 60); Fill(g, Mat.Oil, 77, 51 + up, 82, 56 + up);
            int deepest = 0;
            for (int k = 0; k < 2500; k++)
            {
                g.Step();
                if (k < 240) for (int y = 1; y < 50; y++) { bool found = false; for (int x = 1; x < 159 && !found; x++) found = g.Get(x, y) == Mat.Oil; if (found) { deepest = Mathf.Max(deepest, 50 - y); break; } }
            }
            trapped = 0; for (int x = 1; x < 159; x++) { int top = Top(g, x, Mat.Water); for (int y = 1; y < top; y++) if (g.Get(x, y) == Mat.Oil) trapped++; }
            return deepest;
        }
        int near = Dives(10, out int under1), far = Dives(150, out int under2);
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

    IEnumerator Start()
    {
        yield return null;
        try
        {
            Matter();
            Pour();
            app.Reset();
            var clock = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 300; i++) app.grid.Step();
            double ms = clock.Elapsed.TotalMilliseconds / 300;
            Add("speed", ms < 8, ms.ToString("0.00") + " ms a step while the sandbox settles");

            var box = app.DropBox(new Vector2(60, 200));
            for (int i = 0; i < 240; i++) App.Physics.Simulate(1f / 60);
            float y = box.position.y * App.CellsPerMetre;
            Add("box2d", Mathf.Abs(y - 132) < 1.5f, "a 12 cell box dropped on the ledge at 126 rests with its centre at " + y.ToString("0.0"));
        }
        catch (Exception e) { Add("no exceptions", false, e.ToString()); }

        app.Reset();
        for (int i = 0; i < 40; i++) app.grid.Step();
        // for the picture: a mass of water over the pool and a blob of oil beside it, caught as they hit
        for (int y = 150; y < 185; y++) for (int x = 140; x < 175; x++) app.grid.Set(x, y, Mat.Water);
        for (int y = 170; y < 200; y++) for (int x = 210; x < 240; x++) app.grid.Set(x, y, Mat.Oil);
        for (int i = 0; i < 52; i++) app.grid.Step();
        app.DropBox(new Vector2(250, 225)); app.DropBox(new Vector2(40, 200));
        for (int i = 0; i < 30; i++) app.Step();
        yield return new WaitForEndOfFrame();
        var shot = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.ChangeExtension(Arg, ".png"), shot.EncodeToPNG());
        File.WriteAllText(Arg, JsonUtility.ToJson(report, true));
        Application.Quit(report.checks.TrueForAll(c => c.passed) ? 0 : 1);
    }
}
