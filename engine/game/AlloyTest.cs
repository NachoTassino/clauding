using System;
using System.Collections.Generic;
using Core;
using Engine;

namespace Core
{
    public static partial class MaterialTest
    {
        public static void Alloys(Action<string, bool, string> report) { add = report; Mixed(); Left(); Metals(); Weighed(); }

        static Mat Pour(Mat metal) => metal == Mat.Coal ? Mat.Coal : Material.All[(int)metal].melts;
        // `n` cells of two metals molten, so many of them of the second, spread evenly
        static Cells Melt2(Mat a, Mat b, int n, int second) { var g = Box(62, 60); for (int k = 0; k < n; k++) g.Set(1 + k % 60, 1 + k / 60, (k + 1) * second / n > k * second / n ? Pour(b) : Pour(a)); return g; }

        // in the real proportion all of it sets, at once, as the alloy; and within the margin, not past it
        static void Mixed()
        {
            var wrong = new List<string>(); var told = new List<string>();
            foreach (var r in Alloy.All)
            {
                const int n = 1200; int right = (int)Math.Round(n * r.with / (double)(r.of + r.with)); var g = Melt2(r.a, r.b, n, right); int set = 0, before = Matter(g); while (set < 4000 && g.Count(r.makes) == 0) { g.Step(); set++; }
                if (g.Count(r.makes) != n || Matter(g) != before) wrong.Add(r.makes + ": " + g.Count(r.makes) + " of " + n + ", matter " + Matter(g) + " of " + before); told.Add(r.makes + " " + (set / 60f).ToString("0.0") + " s"); if (set < 300 || set > 1500) wrong.Add(r.makes + " sets in " + set);
                float margin = Math.Max(Alloy.Error * right, Alloy.Grain * n);
                foreach (var (off, good) in new[] { (-.9f, true), (.9f, true), (-1.3f, false), (1.3f, false) })
                {
                    int second = right + (int)Math.Round(margin * off); if (second < 1) continue; g = Melt2(r.a, r.b, n, second); Run(g, 1800); bool made = g.Count(r.makes) == n; if (made != good && !(second < n * Alloy.Grain)) wrong.Add(r.makes + " with " + second * 100f / n + "% of " + r.b + ": " + g.Count(r.makes) + ", slag " + g.Count(Mat.Slag));
                }
            }
            Judge("each alloy comes of its real proportion, give or take 15%, all at once", wrong, "sets in: " + string.Join(", ", told));
        }

        // what is wrong is slag, which remembers; hot, it stays molten; and put right, it is the alloy
        static void Left()
        {
            var wrong = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); } var of = new int[Material.All.Length];
            int Made(Cells c, Mat m) { int k = 0; for (int i = 0; i < c.mat.Length; i++) if (c.made[i] == (byte)m) k++; return k; }
            var g = Melt2(Mat.Copper, Mat.Tin, 600, 300); Run(g, 1800); Is("half and half: slag " + g.Count(Mat.Slag) + ", of tin " + Made(g, Mat.Tin), g.Count(Mat.Slag) == 600 && Made(g, Mat.Tin) == 300 && Made(g, Mat.Copper) == 300);
            var l = Melt2(Mat.Lead, Mat.Gold, 600, 200); Run(l, 1800); Is("lead and gold: slag " + l.Count(Mat.Slag), l.Count(Mat.Slag) == 600);
            var three = Melt2(Mat.Copper, Mat.Tin, 600, 75); for (int x = 1; x <= 60; x++) three.Set(x, 12, Mat.MoltenZinc); Run(three, 1800); Is("a third metal: slag " + three.Count(Mat.Slag), three.Count(Mat.Slag) == 660);
            var bronze = Box(62, 60); Fill(bronze, Mat.MoltenBronze, 1, 1, 60, 10); Fill(bronze, Mat.MoltenBronze, 1, 11, 60, 12); for (int x = 1; x <= 60; x++) bronze.Set(x, 13, x % 8 == 0 ? Mat.MoltenTin : Mat.MoltenCopper); Run(bronze, 2400); Is("bronze with more of the same is bronze " + bronze.Count(Mat.Bronze), bronze.Count(Mat.Bronze) == 780);
            // in a crucible over lava: slag melts through its floor, stays molten a minute, takes in dust, and sets once the fire is gone
            var c = Box(62, 60); Fill(c, Mat.Lava, 1, 1, 60, 5); Fill(c, Mat.Granite, 1, 6, 60, 9); for (int k = 0; k < 240; k++) { int x = 1 + k % 60, y = 10 + k / 60; c.Set(x, y, Mat.Slag); c.Recall(x, y, k % 5 == 0 ? Mat.Tin : Mat.Copper); }
            Run(c, 1200); Is("slag over lava: molten " + c.Count(Mat.Alloy), c.Count(Mat.Alloy) == 240); Run(c, 3600); int still = c.Count(Mat.Alloy); c.Contents(30, 11, of, out int left); Is("after a minute " + still + ", " + of[(int)Mat.Tin] + " of tin, sets in " + left, still == 240 && of[(int)Mat.Tin] == 48 && left < 0);
            Fill(c, Mat.CopperDust, 1, 20, 60, 21); for (int x = 1; x <= 24; x++) c.Set(x, 22, Mat.CopperDust); Run(c, 1200); int all = c.Contents(30, 11, of, out _); Is("with copper " + all + ", " + of[(int)Mat.Tin] + " of tin", all == 384 && of[(int)Mat.Tin] == 48);
            Fill(c, Mat.Air, 1, 1, 60, 5); int cools = 0; while (cools < 2000 && c.Count(Mat.Bronze) == 0) { c.Step(); cools++; } Is("put right it is bronze " + c.Count(Mat.Bronze) + " after " + cools, c.Count(Mat.Bronze) == 384 && cools >= 280 && cools <= 660);
            g = Box(62, 40); Fill(g, Mat.Copper, 1, 1, 60, 5); Fill(g, Mat.Tin, 1, 6, 60, 10); Run(g, 2000); Is("cold they do nothing", g.Count(Mat.Copper) == 300 && g.Count(Mat.Tin) == 300);
            Judge("a wrong mix is slag, which remembers what it is of and can be put right", wrong, "slag of 20% of tin, molten over lava, with the copper it lacked: 384 cells of bronze, " + (cools / 60f).ToString("0.0") + " s after the fire went");
        }

        // a flame melts tin, lead and solder; lava all but steel; and a magnet takes its own
        static void Metals()
        {
            var wrong = new List<string>(); var low = new List<string>(); var high = new List<string>(); var pulled = new List<string>();
            for (int k = 1; k < Material.All.Length; k++)
            {
                var info = Material.All[k]; var m = (Mat)k; if (info.kind != Kind.Static || info.melts == Mat.Air || Material.All[(int)info.melts].sets != m) continue;
                var g = Box(62, 40); Fill(g, m, 1, 1, 60, 4); for (int i = 0; i < 300; i++) { if (i % 5 == 0) for (int x = 1; x <= 60; x++) if (g.Get(x, 5) == Mat.Air) g.Set(x, 5, Mat.Fire); g.Step(); if (g.Count(info.melts) > 5 && !low.Contains(m.ToString())) low.Add(m.ToString()); }
                g = Box(62, 40); Fill(g, m, 1, 1, 60, 4); Fill(g, Mat.Lava, 1, 5, 60, 12); for (int i = 0; i < 400; i++) { g.Step(); if (g.Count(info.melts) > 5 && !high.Contains(m.ToString())) high.Add(m.ToString()); }
                if (low.Contains(m.ToString()) != (info.melting == 0)) wrong.Add(m + " and a flame"); if (high.Contains(m.ToString()) != (info.melting <= 1)) wrong.Add(m + " and lava");
                g = Box(200, 80); Fill(g, info.loosens, 130, 1, 160, 3); if (info.loosens == Mat.Air || Material.All[(int)info.loosens].kind != Kind.Powder || m == Mat.Glass) continue; float before = Mean(g, info.loosens); for (int i = 0; i < 200; i++) { for (int y = 1; y < 20; y++) for (int x = 60; x < 80; x++) if (g.Get(x, y) == Mat.Air) g.Set(x, y, Mat.Magnet); g.Step(); }
                bool came = before - Mean(g, info.loosens) > 5; if (came) pulled.Add(m.ToString()); if (came != info.magnetic) wrong.Add(m + " and a magnet");
            }
            Judge("a flame melts tin, zinc, lead and solder, lava the rest but steel; a magnet pulls iron, nickel and steel", wrong, "by a flame: " + string.Join(", ", low) + "; by lava " + high.Count + "; by a magnet: " + string.Join(", ", pulled));
        }

        // loose earth packs under whatever is on it, and by itself does not
        static void Weighed()
        {
            var wrong = new List<string>(); var told = new List<string>();
            foreach (var m in new[] { Mat.Air, Mat.Sand, Mat.Oil, Mat.Snow, Mat.Water, Mat.Gravel })
            {
                var g = Box(62, 60); Fill(g, Mat.Soil, 1, 1, 60, 10); if (m != Mat.Air) Fill(g, m, 1, 11, 60, 13); int half = -1; for (int i = 0; i < 1200; i++) { g.Step(); if (half < 0 && g.Count(Mat.Dirt) > 300) half = i; } int packed = g.Count(Mat.Dirt); told.Add(m == Mat.Air ? "alone " + packed : m + " " + (half / 60f).ToString("0.0") + " s"); if (m == Mat.Air ? packed > 0 : half < 0 || half > 240) wrong.Add(m + " packs " + packed + ", half of it at " + half);
            }
            var h = Box(62, 60); Fill(h, Mat.Soil, 1, 1, 60, 10); var he = new Player(h, 25, 12); for (int i = 0; i < 300; i++) { he.Step(0, false, false); h.Step(); } int under = h.Count(Mat.Dirt); told.Add("him " + under + " cells"); if (under < 40) wrong.Add("under him " + under);
            Judge("loose earth packs under any weight, and alone it does not", wrong, "half of it packed in: " + string.Join(", ", told));
        }
    }
}

public partial class SelfTest
{
    // a table of steel with lava under it, not touching it, and a ball of bronze on it, loose or fixed: it melts from below, little by little.
    // And a furnace half full. How it goes, by the second
    // a vessel made of one object: what it holds is its load, and does not lift it, nor dye who stands beside it
    void Silo()
    {
        Cells g; const int L = 300, R = 376;
        void Build(Mat of, int tall, int floor) { Bare(); g = app.grid; var d = new Dictionary<(int x, int y), byte>(); for (int y = 12; y <= tall; y++) for (int x = L; x <= R; x++) if (x <= L + 10 || x >= R - 10 || y >= floor && y <= floor + 4) d[(x, y)] = 100; app.bodies.Adopt(d, of); }
        Build(Mat.Wood, 100, 31); for (int i = 0; i < 60; i++) app.Step();
        float from = app.bodies.list[0].physics.position.y * 10, top = from;
        for (int i = 0; i < 340; i++) { if (i < 40) Fill(app.grid, Mat.Water, 314, 50 + i, 362, 50 + i); app.Step(); top = Mathf.Max(top, app.bodies.list[0].physics.position.y * 10); }
        int held = app.grid.Count(Mat.Water);
        Add("a silo of wood stays on the floor when it is filled with water", top < from + 1.5f && held > 1500, "rises " + (top - from).ToString("0.0") + " cells, holds " + held + " of water");

        int Tinted() { app.Draw(); int n = 0; foreach (var c in app.veil.over) if (c.a > 0) n++; return n; }
        string told = ""; bool good = true;
        foreach (var what in new[] { Mat.Water, Mat.Lava }) foreach (int way in new[] { 1, -1 })
        {
            Build(Mat.Steel, 60, 12); Fill(app.grid, what, L + 11, 17, R - 11, 45); app.player.MoveTo(way > 0 ? 275 : 390, 12); for (int i = 0; i < 90; i++) app.Step(way, false, false);
            var b = app.bodies.list[0]; int gap = way > 0 ? b.x0 - (app.player.Cx + Player.Wide) : app.player.Cx - b.x1 - 1, n = Tinted(); good &= n == 0 && gap == 0; told += what + ": " + n + " rows, " + gap + " cells off it; ";
        }
        Bare(); g = app.grid; Fill(g, Mat.Rock, 250, 12, 255, 90); Fill(g, Mat.Rock, 450, 12, 455, 90); app.bodies.Drop(new Vector2(320, 24), 24, 24, Mat.Metal); app.bodies.Drop(new Vector2(359, 24), 24, 24, Mat.Metal); Fill(g, Mat.Water, 256, 12, 449, 80); app.player.MoveTo(335, 12); for (int i = 0; i < 20; i++) app.Step(0, false, true);
        int under = Tinted(); Add("beside a full silo he is not dyed, under water he is", good && under > 40, told + "under water between two objects " + under + " rows");

        // a ball that keeps two liquids apart is seen as the same ball of terrain is; in one liquid it is seen through it
        int Laid(Mat left, Mat right, int deep)
        {
            Bare(); g = app.grid; Fill(g, Mat.Rock, 300, 12, 305, 60); Fill(g, Mat.Rock, 394, 12, 399, 60);
            var d = new Dictionary<(int x, int y), byte>(); for (int y = -14; y <= 14; y++) for (int x = -14; x <= 14; x++) if (x * x + y * y <= 14 * 15) d[(350 + x, 26 + y)] = 100; app.bodies.Adopt(d, Mat.Rock);
            Fill(g, left, 306, 12, 334, 11 + deep); Fill(g, right, 366, 12, 393, 11 + deep); for (int i = 0; i < 120; i++) app.Step(); app.Draw();
            int n = 0; foreach (var (x, y) in app.bodies.list[0].cells) if (app.veil.laid[y * App.W + x] != 0) n++; return n;
        }
        int apart = Laid(Mat.Water, Mat.Lava, 12), one = Laid(Mat.Water, Mat.Water, 40);
        Add("an object between two liquids is seen whole, as terrain is", apart == 0 && one > 500, "cells dyed between water and lava: " + apart + "; deep in water: " + one);
    }

    void Kettle()
    {
        var wrong = new List<string>(); var told = new List<string>();
        foreach (var (table, ball, loose, deep) in new[] { (Mat.Steel, Mat.Bronze, true, 11), (Mat.Steel, Mat.Bronze, false, 11), (Mat.Steel, Mat.Bronze, true, 4), (Mat.Copper, Mat.Bronze, true, 11), (Mat.Granite, Mat.Bronze, true, 11), (Mat.Rock, Mat.Bronze, true, 11) })
        {
            Bare(); var g = app.grid; Fill(g, table, 300, 12, 310, 68); Fill(g, table, 370, 12, 380, 68); Fill(g, table, 311, 32, 369, 42); Fill(g, Mat.Lava, 311, 12, 369, 11 + deep);
            if (loose) { var draw = new Dictionary<(int x, int y), byte>(); for (int y = -13; y <= 13; y++) for (int x = -13; x <= 13; x++) if (x * x + y * y <= 13 * 14) draw[(337 + x, 57 + y)] = 100; app.bodies.Adopt(draw, ball); } else for (int y = -13; y <= 13; y++) for (int x = -13; x <= 13; x++) if (x * x + y * y <= 13 * 14) g.Set(337 + x, 56 + y, ball);
            int all = 0, first = -1, half = -1, last = -1; for (int i = 0; i < 7200; i++) { app.Step(); if (i == 5) all = g.Count(ball); int left = g.Count(ball), melted = g.Count(Core.Material.All[(int)ball].melts); if (i < 6) continue; if (first < 0 && melted > 3) first = i; if (half < 0 && left < all / 2) half = i; if (last < 0 && left < all / 30) last = i; if (last > 0) break; }
            string S(int i) => i < 0 ? "never" : (i / 60f).ToString("0"); float most = 0; for (int y = 32; y <= 42; y++) for (int x = 311; x <= 369; x++) most = Mathf.Max(most, g.warmth[y * App.W + x]);
            told.Add(ball + (loose ? " loose" : "") + " on " + table + ", lava " + deep + " deep: " + S(first) + ", " + S(half) + ", " + S(last) + " s (table up to " + most.ToString("0") + ")"); if (table != Mat.Copper && g.Count(table) < 1000) wrong.Add(table + " goes");
            if (table == Mat.Steel) { if (first < 300 || first > 1200 || half < first + 120 || loose && (last < 0 || last - first < 240)) wrong.Add(told[told.Count - 1]); }
        }
        Add("a ball of bronze on a table over lava melts little by little", wrong.Count == 0, "first drop, half and all: " + string.Join("; ", told) + (wrong.Count > 0 ? "; WRONG: " + string.Join("; ", wrong) : ""));
    }

    // a block of slag that falls, is cut in two and melts is of what it was
    void Remembered()
    {
        Bare(); var g = app.grid; var b = app.bodies.Drop(new Vector2(320, 26), 24, 24, Mat.Slag); app.Step(); foreach (var (x, y) in b.cells) g.Recall(x, y, (x + y) % 4 == 0 ? Mat.Lead : Mat.Tin); int lead = 0; void Leads() { lead = 0; for (int i = 0; i < g.mat.Length; i++) if (g.made[i] == (byte)Mat.Lead) lead++; }
        Leads(); int was = lead; for (int i = 0; i < 200; i++) app.Step(); Leads(); int fallen = lead; app.bodies.Slice(new Vector2(320, 5), new Vector2(320, 80), 1, 14); for (int i = 0; i < 100; i++) app.Step(); Leads(); int two = app.bodies.list.Count, kept = 0, all = 0; foreach (var o in app.bodies.list) { all += o.shape.Count; } kept = lead;
        Fill(g, Mat.Lava, 300, 12, 306, 60); Fill(g, Mat.Lava, 345, 12, 352, 60); Fill(g, Mat.Lava, 300, 40, 352, 60); for (int i = 0; i < 900; i++) app.Step(); int melted = g.Count(Mat.Alloy); Leads();
        Add("an object of slag remembers too, falling, cut and molten", was == 144 && Mathf.Abs(fallen - was) <= 2 && two == 2 && Mathf.Abs(kept - all / 4f) < 8 && melted > 200 && Mathf.Abs(lead - (g.Count(Mat.Alloy) + g.Count(Mat.Slag) + g.Count(Mat.SlagDust)) / 4f) < 14, was + " of lead, " + fallen + " once it fell, " + kept + " of " + all + " in " + two + " pieces; " + melted + " molten, " + lead + " of lead");
    }

    // radiation does a barrel nothing, though it hurts him
    void Kegless()
    {
        Remembered(); Kettle();
        Bare(); foreach (int k in new[] { 0, 1, 2 }) app.bodies.Drop(new Vector2(300 + k * 60, 22), new[] { Prop.Barrel, Prop.Cold, Prop.Acid }[k]); for (int i = 0; i < 30; i++) app.Step();
        for (int i = 0; i < 600; i++) { for (int k = 0; k < 30; k++) { int x = Engine.Random.Range(280, 440), y = Engine.Random.Range(12, 50); if (app.grid.Get(x, y) == Mat.Air) app.grid.Set(x, y, Mat.Radiation); } app.Step(); }
        var kegs = app.bodies.list.FindAll(b => b.barrel != null); Add("radiation does nothing to a barrel", kegs.Count == 3 && kegs.TrueForAll(b => b.barrel.life == 100 && !b.barrel.hurt), kegs.Count + " barrels in it for ten seconds, life " + string.Join(", ", kegs.ConvertAll(b => b.barrel.life)));
        Bare(); app.bodies.Drop(new Vector2(320, 80), 24, 24); Fill(app.grid, Mat.Rock, 280, 12, 282, 40); Fill(app.grid, Mat.Rock, 360, 12, 362, 40); Fill(app.grid, Mat.Soil, 283, 12, 359, 22); for (int i = 0; i < 400; i++) app.Step(); int packed = app.grid.Count(Mat.Dirt); Add("a crate that lies on loose earth packs it", packed > 80, packed + " cells packed under it in some seconds");
    }
}
