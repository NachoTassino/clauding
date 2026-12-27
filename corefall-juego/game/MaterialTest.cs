using System;
using System.Collections.Generic;

namespace Core
{
    // Checks of the newer materials and energies on the grid alone, with nothing of the window, so that they also run in a console
    // project in seconds. SelfTest runs them with the rest.
    public static partial class MaterialTest
    {
        static Action<string, bool, string> add;

        static Cells Box(int w, int h, uint seed = 5)
        {
            var g = new Cells(w, h, seed);
            for (int x = 0; x < w; x++) g.Set(x, 0, Mat.Rock);
            for (int y = 0; y < h; y++) { g.Set(0, y, Mat.Rock); g.Set(w - 1, y, Mat.Rock); }
            return g;
        }
        static void Fill(Cells g, Mat m, int x0, int y0, int x1, int y1) { for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) g.Set(x, y, m); }
        static void Run(Cells g, int steps) { for (int i = 0; i < steps; i++) g.Step(); }
        internal static int Burning(Cells g) { int n = 0; for (int i = 0; i < g.mat.Length; i++) if (g.OnFire(i)) n++; return n; }
        static int Charged(Cells g, int x0 = 0, int x1 = int.MaxValue) { int n = 0; for (int y = 0; y < g.H; y++) for (int x = x0; x < g.W && x <= x1; x++) if (g.charge[y * g.W + x] != 0) n++; return n; }
        static float Height(Cells g, Mat m) { long sum = 0; int n = 0; for (int y = 0; y < g.H; y++) for (int x = 0; x < g.W; x++) if (g.Get(x, y) == m) { sum += y; n++; } return n == 0 ? 0 : sum / (float)n; }

        public static void All(Action<string, bool, string> report)
        {
            add = report;
            Electric();
            Cold();
            Hot();
            Sandglass();
            Flashover();
            Harmed();
            Wading();
            Aloft();
            Parting();
            Streaming();
            Spikes();
            Poured();
            Bursting();
            Emptied();
            Kegs();
            Buried();
            Breathless();
            Spilt();
        }

        // an explosion opens a crater, smaller in metal than in rock, touches nothing solid beyond its radius, and a wall stops it
        static void Bursting()
        {
            const int R = 75;
            (int deep, int wide, int far, int rubble) Crater(Mat m)
            {
                var g = Box(300, 200); Fill(g, m, 1, 1, 298, 90); g.Detonate(150, 103, R, Mat.Oil, 300, Mat.Fire); g.Step();
                int deep = 0, wide = 0, far = 0; for (int y = 1; y <= 90; y++) for (int x = 1; x < 299; x++) if (g.Get(x, y) != m) { if (x == 150) deep = Math.Max(deep, 91 - y); if (y == 90) wide++; far = Math.Max(far, (int)Math.Sqrt((x - 150) * (x - 150) + (y - 103) * (y - 103))); }
                return (deep, wide, far, g.Count(Mat.Sand) + g.Count(Mat.Filings));
            }
            var rock = Crater(Mat.Rock); var metal = Crater(Mat.Metal); var wood = Crater(Mat.Wood);
            add("an explosion opens a crater, less in metal, and leaves no rubble", rock.deep >= 31 && rock.deep <= 36 && metal.deep >= 4 && metal.deep <= 8 && wood.deep >= 58 && Math.Max(rock.far, wood.far) <= R + 1 && rock.rubble == 0 && metal.rubble == 0,
                "rock " + rock.deep + " deep and " + rock.wide + " wide with " + rock.rubble + " cells of rubble, metal " + metal.deep + " and " + metal.wide + ", wood " + wood.deep + " and " + wood.wide + "; nothing beyond " + Math.Max(rock.far, wood.far));

            var w = Box(300, 200); Fill(w, Mat.Rock, 170, 1, 205, 199); Fill(w, Mat.Glass, 210, 1, 211, 100); Fill(w, Mat.Glass, 125, 1, 126, 100); int glass = 0; w.Detonate(150, 20, R, Mat.Oil, 300, Mat.Fire); w.Step(); for (int y = 1; y <= 100; y++) if (w.Get(210, y) == Mat.Glass && w.Get(211, y) == Mat.Glass) glass++;
            float open = w.Power((150, 20, R, 1f), 110, 5, 119, 32), shut = w.Power((150, 20, R, 1f), 212, 5, 218, 32); int broken = 0; for (int y = 10; y <= 30; y++) if (w.Get(125, y) != Mat.Glass) broken++;
            add("a thick wall stops an explosion", glass == 100 && broken > 15 && shut == 0 && open > .2f, "glass on the open side broken in " + broken + " of 21 rows, behind the wall in " + (100 - glass) + " of 100; it reaches " + open.ToString("0.00") + " and " + shut.ToString("0.00"));
        }

        // the more gunpowder together the larger, up to a barrel's; a thin trail burns along little by little, without a mark in the rock,
        // and sets off the heap at its end; whatever is lit, none is left
        static void Kegs()
        {
            var told = new List<string>(); int was = 0, dug = -1; bool good = true;
            foreach (int side in new[] { 1, 3, 8, 14, 24 })
            {
                var g = Box(400, 260); Fill(g, Mat.Rock, 1, 1, 398, 80); Fill(g, Mat.Gunpowder, 200 - side / 2, 81, 199 - side / 2 + side, 80 + side); int rock = g.Count(Mat.Rock), large = 0;
                g.Ignite(200 - side / 2, 80 + side); for (int i = 0; i < 90; i++) { g.Step(); foreach (var b in g.blasts) large = Math.Max(large, b.r); }
                int hole = rock - g.Count(Mat.Rock); good &= large > was && hole >= dug && g.Count(Mat.Gunpowder) == 0 && (side > 1 || hole == 0) && (side < 24 || hole > 1500 && large == Cells.Largest); was = large; dug = hole;
                told.Add(side * side + " grains: radius " + large + ", " + hole + " of rock");
            }
            var t = Box(400, 260); Fill(t, Mat.Rock, 1, 1, 398, 80); Fill(t, Mat.Gunpowder, 40, 81, 259, 82); Fill(t, Mat.Gunpowder, 260, 81, 279, 100); int stone = t.Count(Mat.Rock); t.Ignite(40, 82); int first = 0, end = 0, chips = 0;
            for (int i = 1; i <= 600 && end == 0; i++) { t.Step(); foreach (var b in t.blasts) { if (b.r < 40) first = Math.Max(first, b.r); else end = i; } if (end == 0) chips = stone - t.Count(Mat.Rock); }
            for (int i = 0; i < 200; i++) t.Step();
            good &= end > 60 && end < 400 && first < 30 && chips < 150 && t.Count(Mat.Gunpowder) == 0;
            add("gunpowder goes off as large as there is of it together", good, string.Join("; ", told) + "; a trail of 220 took " + end + " steps, in bursts of radius " + first + " at most and " + chips + " chips of rock, and then the heap" + (t.Count(Mat.Gunpowder) == 0 ? "" : ", BUT SOME IS LEFT"));
        }

        // powder falls through him and covers him; to the knees he walks out of it, under a hill he hardly moves, and digs himself out
        // a little at a time. Nothing of it is lost, and what is solid does not go through him
        static void Buried()
        {
            var told = new List<string>(); bool good = true;
            // (deep of sand poured over him) how far he walks in three seconds, and how long until his head is out with the jump key held
            (float sunk, float walked, int rise, bool kept) Bury(int deep, Mat m = Mat.Sand)
            {
                Cells Pour(out Player he) { var g = Box(400, 320); he = new Player(g, 195, 1) { Immortal = false }; Fill(g, m, 1, 40, 398, 39 + deep); for (int i = 0; i < 300; i++) { he.Step(0, false, false); g.Step(); } return g; }
                var a = Pour(out var walker); float sunk = walker.Sunk, from = walker.X; int n = a.Count(m); for (int i = 0; i < 180; i++) { walker.Step(1, false, false); a.Step(); }
                var b = Pour(out var digger); int rise = 0; while (rise < 2400 && !digger.Dead && digger.Cy < deep - 20) { digger.Step(0, false, true); b.Step(); rise++; }
                return (sunk, walker.X - from, digger.Dead ? -1 : rise, n == 398 * deep && a.Count(m) == n && b.Count(m) == n);
            }
            var knee = Bury(8); var waist = Bury(16); var head = Bury(30); var hill = Bury(120); var heavy = Bury(16, Mat.Filings);
            foreach (var (name, r) in new[] { ("8 deep", knee), ("16", waist), ("30", head), ("120", hill), ("16 of metal", heavy) }) { good &= r.kept; told.Add(name + ": " + r.sunk.ToString("0") + " rows of him in it, walks " + r.walked.ToString("0") + " in 3 s" + (r.rise < 0 ? ", drowns before he is out" : ", out in " + (r.rise / 60f).ToString("0.0") + " s") + (r.kept ? "" : ", SOME LOST")); }
            good &= Math.Abs(knee.sunk - 8) < 2 && Math.Abs(hill.sunk - Player.Tall) < 1 && knee.walked > 150 && waist.walked < 160 && head.walked < waist.walked && hill.walked < 20 && hill.walked > 1 && heavy.walked < waist.walked && head.rise > 0 && head.rise < 600 && (hill.rise < 0 || hill.rise > 900);
            var over = Box(200, 120); var on = new Player(over, 95, 1); Fill(over, Mat.Sand, 1, 1, 90, 6); for (int i = 0; i < 60; i++) { on.Step(0, false, false); over.Step(); } for (int i = 0; i < 40; i++) { on.Step(-1, false, false); over.Step(); }
            bool above = on.Cy >= 5 && on.Sunk < 2; good &= above;
            add("powder covers him and weighs on him", good, string.Join("; ", told) + "; over a bank of 6 he walks " + (above ? "on top" : "INSIDE, at " + on.Cy));
        }

        // what cannot be breathed takes his air in twenty seconds, and then his health a point at a time; it comes back at a middling pace
        static void Breathless()
        {
            var told = new List<string>(); bool good = true;
            foreach (var (m, bad) in new[] { (Mat.Water, true), (Mat.Oil, true), (Mat.Smoke, true), (Mat.Fumes, true), (Mat.Heavy, true), (Mat.Sand, true), (Mat.Oxygen, false), (Mat.Air, false) })
            {
                // a closed cell full of it, kept full
                var g = Box(60, 61); Fill(g, Mat.Rock, 0, 60, 59, 60); var he = new Player(g, 25, 1) { Immortal = false }; int empty = 0, dead = 0; bool single = true; float was = Player.Full;
                for (int i = 1; i < 2400 && dead == 0; i++)
                {
                    if (i % 20 == 1) for (int y = 1; y < 60; y++) for (int x = 1; x < 59; x++) if (g.Get(x, y) == Mat.Air) g.Set(x, y, m);
                    he.Step(0, false, false); g.Step(); if (empty == 0 && he.Air == 0) empty = i; if (he.Dead) dead = i; else { single &= was - he.Health < 1.01f; was = he.Health; }
                }
                bool right = bad ? empty > 1150 && empty < 1350 && dead - empty > 560 && dead - empty < 640 && single : empty == 0 && dead == 0; good &= right;
                told.Add((right ? "" : "WRONG ") + m + (empty == 0 ? " never" : " " + (empty / 60f).ToString("0.0") + " s and dies " + ((dead - empty) / 60f).ToString("0.0") + " later"));
            }
            // head out of the water he breathes, and wisps of smoke do not matter
            var pool = Box(100, 100); Fill(pool, Mat.Water, 1, 1, 98, 18); var wader = new Player(pool, 40, 1); for (int y = 20; y < 60; y++) for (int x = 1; x < 99; x++) if ((x * 7 + y * 5) % 9 == 0) pool.Set(x, y, Mat.Smoke); for (int i = 0; i < 300; i++) { wader.Step(0, false, false); pool.Step(); }
            var deep = Box(100, 100); Fill(deep, Mat.Water, 1, 1, 98, 60); var diver = new Player(deep, 40, 1); for (int i = 0; i < 600; i++) { diver.Step(0, false, false, true); deep.Step(); } float half = diver.Air; for (int y = 1; y < 100; y++) for (int x = 1; x < 99; x++) if (deep.Get(x, y) == Mat.Water) deep.Set(x, y, Mat.Air); int back = 0; while (diver.Air < 1 && back < 900) { diver.Step(0, false, false); deep.Step(); back++; }
            good &= wader.Air == 1 && half > .45f && half < .6f && back > 150 && back < 400;
            add("he drowns in what he cannot breathe", good, "air gone in: " + string.Join("; ", told) + "; to the waist in water, with wisps of smoke, " + (wader.Air * 100).ToString("0") + "%; ten seconds under leave " + (half * 100).ToString("0") + "%, back in " + (back / 60f).ToString("0.0") + " s");
        }

        // an explosion in a pool empties the middle of it and throws what was there up, loses none, and the pool closes again
        static void Emptied()
        {
            var told = new List<string>(); bool all = true;
            // deeper than the circle, with no way for a wave
            const int deep = 120;
            foreach (var m in new[] { Mat.Water, Mat.Oil, Mat.Mercury, Mat.Lava, Mat.Acid })
            {
                var g = Box(400, 300); Fill(g, m, 1, 1, 398, deep); Run(g, 30); int n = g.Count(m);
                int Inside() { int c = 0; for (int y = 6; y <= 60; y++) for (int x = 180; x <= 220; x++) if (g.Get(x, y) == m) c++; return c; }
                int was = Inside(); g.Detonate(200, 30, 75, Mat.Sand, 0, Mat.Air); g.Step(); int now = Inside(), kept = g.Count(m), high = 0;
                for (int i = 0; i < 40; i++) { g.Step(); for (int y = 299; y > high; y--) for (int x = 1; x < 399; x++) if (g.Get(x, y) == m) { high = y; break; } }
                Run(g, 900); int low = 999, top = 0; for (int x = 20; x < 380; x++) { int t = 0; for (int y = 1; y < 299; y++) if (g.Get(x, y) == m) t = y; low = Math.Min(low, t); top = Math.Max(top, t); }
                bool good = now < was / 10 && kept >= n * (m == Mat.Acid ? .99f : 1) && high > deep + 20 && (m == Mat.Acid || top - low <= 12); all &= good;
                told.Add((good ? "" : "WRONG ") + m + ": " + was + " cells in the middle, then " + now + "; " + kept + " of " + n + " there; up to " + high + "; later level within " + (top - low));
            }
            // the wave: beside a pool, the level drops near it and heaps up further on, the lighter the more; later it is level, with nothing hanging
            var waves = new List<string>(); float before = 99; bool swept = true;
            foreach (var m in new[] { Mat.Oil, Mat.Water, Mat.Lava, Mat.Mercury })
            {
                var g = Box(400, 300, 4); Fill(g, m, 1, 1, 398, 40); Run(g, 30); int n = g.Count(m); g.Detonate(398, 50, 75, Mat.Sand, 0, Mat.Air); g.Step();
                float Level(int x0, int x1) { int c = 0; for (int x = x0; x <= x1; x++) for (int y = 1; y < 299; y++) if (g.Get(x, y) == m) c++; return c / (float)(x1 - x0 + 1); }
                float near = 40 - Level(368, 398), crest = Level(320, 360) - 40; Run(g, 900); int over = 0; for (int y = 60; y < 299; y++) for (int x = 1; x < 399; x++) if (g.Get(x, y) == m) over++;
                bool good = near > (m == Mat.Mercury ? 1 : 6) && crest > (m == Mat.Mercury ? 0 : 2) && near < before && over == 0 && g.Count(m) == n; swept &= good; before = near;
                waves.Add((good ? "" : "WRONG ") + m + " " + near.ToString("0.0") + " down and " + crest.ToString("0.0") + " up, " + over + " left hanging");
            }
            add("an explosion pushes a wave", swept, "of a level of 40: " + string.Join("; ", waves));
            add("an explosion empties a pool for a moment", all, string.Join("; ", told));
        }

        // waves throw no spikes: no column one cell wide stands high over its neighbours. And a tube still fills to the level of its vessel
        static void Spikes()
        {
            var told = new List<string>(); int worst = 0;
            foreach (var m in new[] { Mat.Water, Mat.Oil, Mat.Acid, Mat.Mercury })
                for (int seed = 1; seed < 4; seed++)
                {
                    var g = Box(400, 220, (uint)seed); if (seed == 2) { Fill(g, m, 1, 1, 398, 10); Fill(g, m, 160, 100, 230, 170); } else Fill(g, m, 1, 1, 160, 80);
                    int most = 0;
                    for (int i = 0; i < 400; i++)
                    {
                        g.Step(); if (i % 3 != 0) continue;
                        for (int x = 2; x < 398; x++) for (int y = 1; y < 200; y++)
                        {
                            int t = 0; while (g.KindAt(x, y + t) == Kind.Liquid && g.KindAt(x - 1, y + t) != Kind.Liquid && g.KindAt(x + 1, y + t) != Kind.Liquid) t++;
                            most = Math.Max(most, t); y += t;
                        }
                    }
                    worst = Math.Max(worst, most); told.Add(m + " " + most);
                }
            add("waves throw no spikes", worst < 17, "tallest column one cell wide: " + string.Join(", ", told));

            var tubes = new List<string>(); bool level = true;
            foreach (int wide in new[] { 1, 3, 12 })
            {
                var g = Box(200, 120); Fill(g, Mat.Rock, 100, 6, 104, 118); Fill(g, Mat.Rock, 105 + wide, 1, 198, 118); Fill(g, Mat.Water, 1, 1, 99, 60); int was = g.Count(Mat.Water); Run(g, 1500);
                int big = 0, thin = 0; for (int y = 1; y < 119; y++) { if (g.Get(50, y) == Mat.Water) big = y; if (g.Get(105, y) == Mat.Water) thin = y; }
                level &= Math.Abs(big - thin) <= 2 && g.Count(Mat.Water) == was; tubes.Add(wide + " wide " + big + "|" + thin);
            }
            add("a tube still fills to the level of its vessel", level, string.Join(", ", tubes));
        }

        // nor is he a dam to a liquid, however thin: let in at one side of him it stands alike at both. A powder he does stop
        static void Streaming()
        {
            var told = new List<string>(); bool all = true;
            foreach (var m in new[] { Mat.Water, Mat.Oil, Mat.Lava, Mat.Acid, Mat.Mercury, Mat.Molecular })
                foreach (int deep in new[] { 6, 24 })
                {
                    var g = Box(200, 80); Fill(g, Mat.Glass, 1, 0, 198, 0); Fill(g, Mat.Glass, 0, 0, 0, 79); Fill(g, Mat.Glass, 199, 0, 199, 79);
                    var he = new Player(g, 95, 1); Fill(g, m, 1, 1, 90, deep); int was = g.Count(m); float x0 = he.X;
                    for (int i = 0; i < 1200; i++) { he.Step(0, false, false); if (deep == 6) he.X = x0; g.Step(); }
                    int left = 0, right = 0; for (int y = 1; y < 79; y++) for (int x = 1; x < 199; x++) if (g.Get(x, y) == m) { if (x < he.Cx) left++; else right++; }
                    float a = left / (float)(he.Cx - 1), b = right / (float)(198 - he.Cx - Player.Wide + 1);
                    if (Math.Abs(a - b) > 1.2f || g.Count(m) != was) all = false;
                    told.Add(m + " " + deep + ": " + a.ToString("0.0") + "|" + b.ToString("0.0") + (g.Count(m) != was ? " LOST " + (was - g.Count(m)) : ""));
                }
            // but it still pushes him: a dam that breaks beside him takes him along, and in still water he stays
            var dam = Box(200, 80); Fill(dam, Mat.Water, 1, 1, 60, 60); var swept = new Player(dam, 70, 1); float most = 0; for (int i = 0; i < 120; i++) { swept.Step(0, false, false); dam.Step(); most = Math.Max(most, swept.X); }
            var lake = Box(200, 80); Fill(lake, Mat.Water, 1, 1, 198, 40); var calm = new Player(lake, 90, 20); for (int i = 0; i < 200; i++) { calm.Step(0, false, false); lake.Step(); } float rest = calm.X; for (int i = 0; i < 600; i++) { calm.Step(0, false, false); lake.Step(); }
            add("the current of a broken dam carries him, still water does not", most > 110 && Math.Abs(calm.X - rest) < 3, "from 70 to " + most.ToString("0") + "; in still water he drifts " + (calm.X - rest).ToString("0.0") + " in 10 s");
            add("a liquid goes past the player, thin or deep", all, "depth at his left and right: " + string.Join(", ", told));
            var s = Box(200, 80); var stop = new Player(s, 95, 1); Fill(s, Mat.Sand, 70, 1, 94, 20); for (int i = 0; i < 300; i++) { stop.Step(0, false, false); s.Step(); }
            int past = 0, into = 0; for (int y = 1; y < 20; y++) for (int x = 95; x < 199; x++) if (s.Get(x, y) == Mat.Sand) { if (x > 104) past++; else into++; }
            add("a bank of sand beside him slides over his feet, none lost", into > 10 && s.Count(Mat.Sand) == 500 && stop.X == 95, into + " grains on him and " + past + " past him, of " + s.Count(Mat.Sand));
        }

        // what falls into heavy gas parts it to the sides: it is not flung up through what falls
        static void Parting()
        {
            var told = new List<string>(); bool all = true;
            foreach (var m in new[] { Mat.Water, Mat.Sand })
            {
                var g = Box(400, 220); Fill(g, Mat.Heavy, 1, 1, 398, 40); Run(g, 30); int was = g.Count(Mat.Heavy), poured; Fill(g, m, 150, 110, 249, 169); poured = g.Count(m); int over = 0, top = 0;
                for (int i = 0; i < 300; i++) { g.Step(); int up = 0; for (int y = 72; y < 219; y++) for (int x = 1; x < 399; x++) if (g.Get(x, y) == Mat.Heavy) { up++; top = Math.Max(top, y); } over = Math.Max(over, up); }
                int first = Top(g, 60), last = Top(g, 340);
                all &= over < 700 && g.Count(Mat.Heavy) == was && g.Count(m) == poured && first > 45; told.Add(m + ": at most " + over + " cells over row 72, up to " + top + ", then level at " + first + " and " + last + ", gas " + g.Count(Mat.Heavy) + "/" + was);
            }
            add("what falls into heavy gas parts it to the sides", all, "40 deep; " + string.Join("; ", told));
            int Top(Cells g, int x) { int t = 0; for (int y = 1; y < g.H; y++) if (g.Get(x, y) == Mat.Heavy) t = y; return t; }
        }

        // the jetpack: up while the key is held, for ever or for as long as the tank lasts; a tap only jumps
        static void Aloft()
        {
            var g = Box(80, 700); var he = new Player(g, 30, 1); float fast = 0; int lit = 0;
            for (int i = 0; i < 260; i++) { float was = he.Y; he.Step(0, i == 0, true); g.Step(); fast = Math.Max(fast, he.Y - was); if (he.Flying) lit++; }
            float high = he.Y; for (int i = 0; i < 400; i++) { he.Step(0, false, false); g.Step(); }
            var h = Box(80, 700); var by = new Player(h, 30, 1) { Endless = false }; float top = 0; int dry = 0;
            for (int i = 0; i < 700; i++) { by.Step(0, i == 0, true); h.Step(); top = Math.Max(top, by.Y); if (dry == 0 && by.Fuel == 0) dry = i; }
            for (int i = 0; i < 40; i++) { by.Step(0, false, false); h.Step(); } float filled = by.Fuel;
            var t = Box(80, 200); var tap = new Player(t, 30, 1); float hop = 0; for (int i = 0; i < 90; i++) { tap.Step(0, i == 0, i < 5); t.Step(); hop = Math.Max(hop, tap.Y); }
            add("the jetpack climbs while held, without end or by the tank, and a tap only jumps", high > 500 && fast < 2.7f && lit > 240 && he.Y < 2 && dry > 180 && dry < 200 && top > 380 && top < 520 && filled > .99f && hop > 28 && hop < 38,
                "endless " + high.ToString("0") + " up in 4.3 s, " + (fast * 60).ToString("0") + " cells a second; with the tank " + top.ToString("0") + ", dry after " + (dry / 60f).ToString("0.0") + " s, full again on the ground " + filled.ToString("0.00") + "; a tap " + hop.ToString("0"));
        }

        // gas is no wall to the player nor he to it: it neither heaps up as he walks through nor stops at him
        static void Wading()
        {
            int Top(Cells g, int x) { int top = 0; for (int y = 1; y < 79; y++) if (g.Get(x, y) == Mat.Heavy) top = y; return top; }
            var pool = Box(300, 80); Fill(pool, Mat.Heavy, 1, 1, 298, 14); var he = new Player(pool, 30, 1); for (int i = 0; i < 60; i++) { he.Step(0, false, false); pool.Step(); }
            int heap = 0, was = pool.Count(Mat.Heavy); for (int i = 0; i < 70; i++) { he.Step(1, false, false); pool.Step(); for (int x = 1; x < 299; x++) heap = Math.Max(heap, Top(pool, x)); }
            var hall = Box(300, 80); var wall = new Player(hall, 145, 1); Fill(hall, Mat.Heavy, 1, 1, 144, 20); for (int i = 0; i < 600; i++) { wall.Step(0, false, false); hall.Step(); }
            float left = 0, right = 0; for (int x = 100; x < 140; x++) left += Top(hall, x) / 40f; for (int x = 160; x < 200; x++) right += Top(hall, x) / 40f;
            // jumping in and out of it, standing and running: none of it is carried up over him
            var tub = Box(300, 120); Fill(tub, Mat.Heavy, 1, 1, 298, 14); var hop = new Player(tub, 60, 1); int over = 0, loft = 0, had = tub.Count(Mat.Heavy);
            for (int i = 0; i < 480; i++)
            {
                hop.Step(i < 240 ? 0 : 1, i % 70 == 5, false); tub.Step();
                int up = 0; for (int y = 22; y < 119; y++) for (int x = 1; x < 299; x++) if (tub.Get(x, y) == Mat.Heavy) { up++; loft = Math.Max(loft, y); }
                over = Math.Max(over, up);
            }
            // falling through a cloud, it closes behind him
            var sky = Box(120, 200); Fill(sky, Mat.Smoke, 1, 40, 118, 140); var faller = new Player(sky, 55, 100); int smoke = sky.Count(Mat.Smoke); for (int i = 0; i < 25; i++) { faller.Step(0, false, false); sky.Step(); } int behind = 0; for (int y = faller.Cy + Player.Tall + 4; y < 120; y++) for (int x = 55; x < 65; x++) if (sky.Get(x, y) == Mat.Smoke) behind++;
            float share = behind / (10f * Math.Max(1, 120 - faller.Cy - Player.Tall - 4));
            add("jumping in gas he does not lift it, and a cloud closes behind him", over < 6 && share > .5f && tub.Count(Mat.Heavy) == had, "at most " + over + " cells of it over row 22, up to row " + loft + "; behind him in the smoke " + share.ToString("0.00") + " full; gas " + tub.Count(Mat.Heavy) + "/" + had);
            add("the player wades through gas and does not dam it", heap < 21 && Math.Abs(left - right) < 2.5f && pool.Count(Mat.Heavy) == was, "14 deep, heaped up to " + heap + " as he walks; let in at one side of him it stands " + left.ToString("0.0") + " and " + right.ToString("0.0") + " deep after 10 s; gas " + pool.Count(Mat.Heavy) + "/" + was);
        }

        // the player: what hurts him, what does not, his death and return, and that he may be immortal
        static void Harmed()
        {
            var wrong = new List<string>(); var told = new List<string>();
            foreach (var m in new[] { Mat.Lava, Mat.Molecular, Mat.Acid, Mat.Fire, Mat.Molten, Mat.AcidVapour, Mat.Water, Mat.Sand, Mat.Oil, Mat.Mercury, Mat.Smoke, Mat.Steam })
            {
                bool harms = m == Mat.Lava || m == Mat.Molecular || m == Mat.Acid || m == Mat.Fire || m == Mat.Molten || m == Mat.AcidVapour;
                var g = Box(80, 80); var him = new Player(g, 30, 1) { Immortal = false };
                for (int i = 0; i < 40; i++) { for (int y = 1; y < 34; y++) for (int x = 24; x < 52; x++) if (g.Get(x, y) == Mat.Air) g.Set(x, y, m); him.Step(0, false, false); g.Step(); }
                told.Add(m + " " + (him.Dead ? "dead" : him.Health.ToString("0")));
                if (harms != (him.Dead || him.Health < 99)) wrong.Add(m.ToString());
            }
            add("what should hurt the player does, and nothing else", wrong.Count == 0, "after two thirds of a second in each: " + string.Join(", ", told));

            var wire = Box(80, 60); Fill(wire, Mat.Metal, 10, 1, 70, 4); var on = new Player(wire, 30, 5) { Immortal = false };
            for (int i = 0; i < 30; i++) { wire.Electrify(10, 1); on.Step(0, false, false); wire.Step(); }
            add("live metal shocks him", on.Health < 95 && !on.Dead, "health " + on.Health.ToString("0") + " after half a second");

            // killed by lava he goes, and comes back whole where he began; immortal, nothing happens to him
            var pit = Box(200, 80); Fill(pit, Mat.Rock, 60, 1, 63, 40); var he = new Player(pit, 20, 1) { Immortal = false }; he.MoveTo(100, 1); Fill(pit, Mat.Lava, 64, 1, 99, 10); Fill(pit, Mat.Lava, 116, 1, 198, 10);
            int died = -1, back = -1; bool stays = false; for (int i = 0; i < 600 && back < 0; i++) { he.Step(0, false, false); pit.Step(); if (died < 0 && he.Dead) { died = i; stays = pit.Count(Mat.Actor) != 0; } if (died >= 0 && !he.Dead) back = i; }
            var safe = Box(80, 80); var god = new Player(safe, 30, 1); Fill(safe, Mat.Lava, 1, 1, 29, 20); Fill(safe, Mat.Lava, 46, 1, 78, 20); for (int i = 0; i < 300; i++) { god.Step(0, false, false); safe.Step(); }
            add("he dies, comes back whole, and immortal he does not die", died > 20 && !stays && back == died + 120 && he.Health == Player.Full && he.Cx == 20 && pit.Count(Mat.Actor) == Player.Wide * Player.Tall && god.Health == Player.Full && god.Pain > 0 && !god.Dead,
                "dead after " + died + " steps" + (stays ? ", HIS BODY STAYS" : "") + ", back after " + (back - died) + " at " + he.Cx + " with " + he.Health + "; immortal " + god.Health);

            // a charge beside him throws him away from it, immortal or not
            var keg = Box(400, 160); var thrown = new Player(keg, 200, 1); Fill(keg, Mat.Gunpowder, 180, 1, 190, 6); keg.Ignite(185, 6); float most = 0, high = 0;
            for (int i = 0; i < 120; i++) { thrown.Step(0, false, false); keg.Step(); most = Math.Max(most, thrown.X); high = Math.Max(high, thrown.Y); }
            var near = Box(400, 160); var weak = new Player(near, 200, 1) { Immortal = false }; Fill(near, Mat.Gunpowder, 190, 1, 192, 3); near.Ignite(191, 3); for (int i = 0; i < 60; i++) { weak.Step(0, false, false); near.Step(); }
            add("an explosion throws and hurts him", most > 210 && high > 5 && most < 330 && high < 80 && (weak.Dead || weak.Health < 95) && keg.Count(Mat.Actor) == Player.Wide * Player.Tall, "from 200 to " + most.ToString("0") + ", " + high.ToString("0") + " high; a pinch of powder leaves him " + weak.Health.ToString("0"));
        }

        // a cloud of flammable gas, however thin, goes up from one spark, fast; not through a wall, nor over a wide gap
        static void Flashover()
        {
            var thin = new List<string>(); bool all = true;
            foreach (int one in new[] { 1, 3, 8, 12, 20 })
            {
                var g = Box(400, 140); var dice = new Random(3); for (int y = 40; y < 90; y++) for (int x = 20; x < 380; x++) if (dice.Next(one) == 0) g.Set(x, y, Mat.Fumes);
                int was = g.Count(Mat.Fumes), steps = 0; for (int y = 40; y < 90; y++) for (int x = 20; x < 26; x++) g.Ignite(x, y);
                while (steps < 600 && g.Count(Mat.Fumes) > was / 20) { g.Step(); steps++; }
                all &= steps < 150; thin.Add("1 in " + one + ": " + (steps < 600 ? steps + " steps" : g.Count(Mat.Fumes) + " of " + was + " left"));
            }
            add("flammable gas goes up in a chain, thick or thin", all, "360 cells long; " + string.Join(", ", thin));

            var w = Box(200, 60); Fill(w, Mat.Rock, 100, 1, 100, 59); Fill(w, Mat.Fumes, 60, 20, 99, 40); Fill(w, Mat.Fumes, 101, 20, 140, 40); Fill(w, Mat.Rock, 60, 41, 140, 41); int half = w.Count(Mat.Fumes) / 2; w.Ignite(60, 30); Run(w, 90); int kept = 0; for (int y = 1; y < 59; y++) for (int x = 101; x < 199; x++) if (w.Get(x, y) == Mat.Fumes) kept++;
            var s = Box(200, 60); Fill(s, Mat.Fumes, 20, 20, 60, 40); Fill(s, Mat.Fumes, 90, 20, 130, 40); int far = s.Count(Mat.Fumes) / 2; s.Ignite(20, 30); Run(s, 20); int left = s.Count(Mat.Fumes);
            add("...but not through a wall or over a wide gap", kept > half * .8f && left > far * .8f, "behind the wall " + kept + " of " + half + ", over the gap " + left + " of " + far);
        }

        // thermite and electricity make glass of sand, grain for grain
        static void Sandglass()
        {
            var g = Box(200, 100); Fill(g, Mat.Sand, 30, 1, 170, 24); Run(g, 60); int sand = g.Count(Mat.Sand); Fill(g, Mat.Thermite, 90, 25, 110, 34); for (int x = 90; x <= 110; x++) g.Ignite(x, 34); Run(g, 1500);
            int made = g.Count(Mat.Glass), rest = g.Count(Mat.Sand) + made + g.Count(Mat.MoltenGlass);
            add("thermite turns sand into glass", made > 40 && made < 210 * 4 && rest == sand && g.Count(Mat.Thermite) == 0, made + " glass, sand and glass " + rest + "/" + sand);

            g = Box(200, 100); Fill(g, Mat.Sand, 20, 1, 180, 30); Run(g, 60); sand = g.Count(Mat.Sand);
            for (int i = 0; i < 60; i++) { for (int x = 88; x <= 112; x++) for (int y = 26; y <= 30; y++) g.Electrify(x, y); g.Step(); }
            made = g.Count(Mat.Glass);
            add("electricity leaves threads of glass in sand, not a block", made > 20 && made < sand / 8 && made + g.Count(Mat.Sand) == sand, made + " glass of " + sand + " sand");

            var h = Box(200, 100); Fill(h, Mat.Sand, 20, 1, 180, 20); Run(h, 60);
            for (int i = 0; i < 90; i++) { for (int x = 96; x <= 104; x++) if (h.Get(x, 45) == Mat.Air) h.Set(x, 45, Mat.Spark); h.Step(); }
            var w = Box(200, 100); Fill(w, Mat.Sand, 20, 1, 180, 20); Run(w, 60); Fill(w, Mat.Metal, 40, 21, 160, 23);
            for (int i = 0; i < 90; i++) { w.Electrify(40, 22); w.Step(); }
            add("sparks falling on sand, and a live wire on it, make glass too", h.Count(Mat.Glass) > 5 && w.Count(Mat.Glass) > 5, h.Count(Mat.Glass) + " from sparks, " + w.Count(Mat.Glass) + " under the wire");
        }

        // every liquid dumped on every other lies level a while later, and still. (Acid eats, and the ones that set are not here)
        static void Poured()
        {
            var liquids = new[] { Mat.Water, Mat.Oil, Mat.Mercury, Mat.Brine }; var bad = new List<string>();
            foreach (var a in liquids)
                foreach (var b in liquids)
                {
                    var g = Box(163, 120); Fill(g, a, 1, 1, 161, 26); Run(g, 60); Fill(g, b, 56, 50, 106, 75); int was = g.Count(a) + (a == b ? 0 : g.Count(b)); Run(g, 1200);
                    int low = 999, high = 0;
                    for (int x = 1; x < 162; x++) { int top = 100; while (top > 0 && g.KindAt(x, top) != Kind.Liquid) top--; low = Math.Min(low, top); high = Math.Max(high, top); }
                    if (high - low > 1 || g.Awake > 0 || g.Count(a) + (a == b ? 0 : g.Count(b)) != was) bad.Add(b + " on " + a + " " + (high - low));
                }
            add("every liquid poured on every other lies level and still", bad.Count == 0, "16 cases, 20 s; " + string.Join(", ", bad));
        }

        // a ball of acid that bursts: all of it is there, in the air, in a pool and in a narrow shaft, most of it at the bottom of a
        // very deep one, and no water is lost
        static void Spilt()
        {
            var g = Box(852, 160); Fill(g, Mat.Water, 1, 1, 850, 100); int was = g.Count(Mat.Water); var clock = System.Diagnostics.Stopwatch.StartNew();
            g.Spill(200, 5, Mat.Acid, 90); double ms = clock.Elapsed.TotalMilliseconds; int deep = g.Count(Mat.Acid); g.Spill(600, 60, Mat.Acid, 90); int pool = g.Count(Mat.Acid) - deep;
            var shaft = Box(60, 60); Fill(shaft, Mat.Rock, 1, 1, 58, 40); Fill(shaft, Mat.Air, 30, 20, 31, 40); shaft.Spill(30, 21, Mat.Acid, 90);
            var air = Box(100, 100); air.Spill(50, 50, Mat.Acid, 90);
            add("a ball of acid leaves all it holds", air.Count(Mat.Acid) == 90 && pool == 90 && deep > 70 && shaft.Count(Mat.Acid) > 75 && g.Count(Mat.Water) == was, "of 90, in the air " + air.Count(Mat.Acid) + ", in a pool " + pool + ", 95 cells deep " + deep + " in " + ms.ToString("0.0") + " ms, in a shaft " + shaft.Count(Mat.Acid) + "; water " + g.Count(Mat.Water) + "/" + was);
        }

        // every two materials side by side, and one poured on the other: none makes matter out of nothing, and none keeps at it for ever
        // several copies share out what goes through every pair: each does one in so many
        public static (int part, int of) share = (0, 1);
        public static void Pairs(Action<string, bool, string> report)
        {
            add = report;
            int tried = 0, which = 0; var grew = new List<string>(); var restless = new List<string>();
            for (int a = 1; a < Material.All.Length; a++)
                for (int b = a; b < Material.All.Length; b++)
                {
                    if (a == (int)Mat.Actor || b == (int)Mat.Actor || which++ % share.of != share.part) continue;
                    var g = Box(48, 48, (uint)(a * 100 + b));
                    Fill(g, (Mat)a, 1, 1, 23, 12); Fill(g, (Mat)b, 24, 1, 46, 12); Fill(g, (Mat)a, 28, 13, 40, 20); Fill(g, (Mat)b, 8, 13, 20, 20);
                    int start = Matter(g); tried++;
                    Run(g, 900);
                    // nothing else may add a single cell
                    if (Heavy(g) > start) grew.Add((Mat)a + "+" + (Mat)b + " " + start + ">" + Heavy(g));
                    if (a == (int)Mat.Lava || b == (int)Mat.Lava || a == (int)Mat.Uranium || b == (int)Mat.Uranium || g.Count(Mat.Lava) > 0 || g.Count(Mat.Phosphorus) > 0) continue;            // (phosphorus with little air catches a grain now and then, for as long as there is any.) It never cools: what it melts or boils beside it goes on. Nor does uranium stop giving off
                    for (int i = 0; i < 120 && g.Awake > 0; i++) Run(g, 400);
                    if (g.Awake > 0) restless.Add((Mat)a + "+" + (Mat)b);
                }
            add("no two materials make matter out of nothing", grew.Count == 0, tried + " pairs; " + string.Join(", ", grew));
            add("every two materials come to rest, but for lava, uranium and phosphorus", restless.Count == 0, tried + " pairs; " + string.Join(", ", restless));
        }
        // cells of ice in the air, high over the floor, other than the block drawn at 60
        static int Hanging(Cells g) { int n = 0; for (int y = 8; y < 58; y++) for (int x = 1; x < g.W - 1; x++) if (g.Get(x, y) == Mat.Ice) n++; return n; }
        static int Matter(Cells g) { int n = 0; foreach (var m in g.mat) if (m != 0) n++; return n; }
        // all but the energies and the smoke they leave, which fades
        static int Heavy(Cells g) { int n = 0; foreach (var m in g.mat) if (m != 0 && Material.All[m].kind != Kind.Energy && m != (byte)Mat.Smoke) n++; return n; }

        static void Hot()
        {
            // coal: slower to catch than wood, and it burns for much longer
            int[] caught = new int[2], after = new int[2], end = new int[2]; int at = 0;
            foreach (var m in new[] { Mat.Wood, Mat.Coal })
            {
                var c = Box(200, 100); Fill(c, m, 60, 1, 140, 6); for (int k = 0; k < 4; k++) { Fill(c, Mat.Fire, 60, 7, 140, 8); Run(c, 10); }
                caught[at] = Burning(c);
                c = Box(200, 100); Fill(c, m, 60, 1, 140, 2); for (int x = 60; x <= 140; x++) c.Ignite(x, 2);
                Run(c, 700); after[at] = c.Count(m); Run(c, 6000); end[at++] = c.Count(m);
            }
            add("coal is slow to catch and burns for long", caught[1] * 2 < caught[0] && caught[1] > 0 && after[0] < 100 && after[1] > 140 && end[1] < 30, "after a lick of flame " + caught[1] + " cells alight, wood " + caught[0] + "; after 12 s " + after[1] + " of 162 left, wood " + after[0] + "; after two minutes " + end[1]);

            // thermite: through a plate of metal, and under water
            var g = Box(200, 100); Fill(g, Mat.Metal, 40, 40, 160, 43); Fill(g, Mat.Rock, 85, 44, 86, 60); Fill(g, Mat.Rock, 115, 44, 116, 60); Fill(g, Mat.Thermite, 87, 44, 114, 54); g.Ignite(100, 54); g.Ignite(101, 54); Run(g, 1200);
            int hole = 0; for (int x = 87; x < 115; x++) { bool open = true; for (int y = 40; y < 44; y++) open &= g.Get(x, y) != Mat.Metal; if (open) hole++; }
            var h = Box(200, 100); Fill(h, Mat.Water, 1, 1, 198, 30); Fill(h, Mat.Thermite, 90, 1, 110, 5); h.Ignite(100, 5); int most = 0; for (int i = 0; i < 1800; i++) { h.Step(); most = Math.Max(most, h.Count(Mat.Steam)); }
            add("thermite burns through metal, and under water", hole > 5 && g.Count(Mat.Thermite) == 0 && h.Count(Mat.Thermite) < 15 && most > 20, hole + " columns of 28 open; under water " + h.Count(Mat.Thermite) + " of 105 left, up to " + most + " steam");

            // oxygen: it does not burn by itself, and wood in it goes much faster
            g = Box(200, 100); Fill(g, Mat.Oxygen, 1, 1, 198, 98); int o2 = g.Count(Mat.Oxygen); Fill(g, Mat.Fire, 95, 45, 105, 55); Run(g, 300); int stays = g.Count(Mat.Oxygen), fire = g.Count(Mat.Fire);
            int[] wood = new int[2];
            for (int k = 0; k < 2; k++) { h = Box(120, 80); if (k == 1) Fill(h, Mat.Oxygen, 1, 1, 118, 78); Fill(h, Mat.Wood, 30, 1, 90, 6); for (int y = 1; y < 7; y++) h.Ignite(30, y); Run(h, 900); wood[k] = 366 - h.Count(Mat.Wood); }
            add("oxygen does not burn alone, but feeds a fire", stays > o2 * .8f && fire == 0 && wood[1] > wood[0] * 2 && wood[1] > 60, stays + " of " + o2 + " left around a flame that died; wood burnt in 15 s: " + wood[1] + " in oxygen, " + wood[0] + " in air");

            // heavy gas: fills a pit from the bottom, stays, and puts out what burns there
            g = Box(200, 120); Fill(g, Mat.Rock, 60, 1, 63, 40); Fill(g, Mat.Rock, 137, 1, 140, 40); Fill(g, Mat.Heavy, 80, 60, 119, 79); Run(g, 400); int kept = g.Count(Mat.Heavy), inside = 0; for (int y = 1; y < 20; y++) for (int x = 64; x < 137; x++) if (g.Get(x, y) == Mat.Heavy) inside++;
            h = Box(200, 120); Fill(h, Mat.Rock, 60, 1, 63, 40); Fill(h, Mat.Rock, 137, 1, 140, 40); Fill(h, Mat.Oil, 64, 1, 136, 8); for (int x = 64; x < 137; x++) h.Ignite(x, 8); Run(h, 60); int alight = Burning(h); Fill(h, Mat.Heavy, 70, 45, 130, 70); Run(h, 240);
            add("heavy gas fills a pit and smothers fire", kept == 800 && inside > 780 && alight > 50 && Burning(h) == 0 && h.Count(Mat.Fire) == 0 && h.Count(Mat.Oil) > 100, inside + " of " + kept + " in the pit; " + alight + " cells of oil burning, then " + Burning(h) + ", oil left " + h.Count(Mat.Oil));
            Run(g, 12000); add("heavy gas is gone in the end", g.Count(Mat.Heavy) == 0 && g.Awake == 0, g.Count(Mat.Heavy) + " left, awake " + g.Awake);

            // acid vapour: off hot molecular acid, never off acid; it eats the ceiling, not glass, and comes down as acid
            int[] roof = new int[2]; int vapour = 0, drops = 0; at = 0;
            foreach (var m in new[] { Mat.Rock, Mat.Glass })
            {
                g = Box(200, 100); Fill(g, m, 40, 60, 160, 64); int was = g.Count(m); Fill(g, Mat.AcidVapour, 60, 30, 140, 50); Run(g, 1500); roof[at++] = was - g.Count(m);
                if (m == Mat.Glass) drops = g.Count(Mat.Acid) + 10000 * g.Count(Mat.Molecular);
            }
            int[] most2 = new int[2], burnt = new int[2]; at = 0;
            foreach (var m in new[] { Mat.Acid, Mat.Molecular })
            {
            g = Box(200, 100); Fill(g, Mat.Glass, 40, 1, 43, 40); Fill(g, Mat.Glass, 157, 1, 160, 40); Fill(g, Mat.Lava, 44, 1, 156, 6); Fill(g, m, 44, 7, 156, 12); for (int i = 0; i < 300; i++) { g.Step(); vapour = Math.Max(vapour, g.Count(Mat.AcidVapour)); burnt[at] = Math.Max(burnt[at], g.Count(Mat.Fumes) + g.Count(Mat.Fire)); }
            most2[at++] = vapour; vapour = 0;
            }
            // molecular acid eats everything acid does, and faster; not glass
            var slow = new List<string>(); int safe = 0;
            foreach (var m in new[] { Mat.Rock, Mat.Wood, Mat.Metal, Mat.Sand, Mat.Ice, Mat.Coal, Mat.Water, Mat.Glass })
            {
                int[] eaten = new int[2]; at = 0;
                foreach (var with in new[] { Mat.Acid, Mat.Molecular })
                {
                    g = Box(120, 80); Fill(g, m, 1, 1, 118, 30); int was = g.Count(m); Fill(g, with, 1, 31, 118, 40); Run(g, m == Mat.Water ? 8 : 60);      // in water both are soon spent
                    eaten[at++] = was - g.Count(m);
                }
                if (m == Mat.Glass) safe = eaten[0] + eaten[1]; else if (eaten[1] < eaten[0] * 1.4f) slow.Add(m + " " + eaten[1] + " against " + eaten[0]);
            }
            add("molecular acid eats faster than acid, and not glass", slow.Count == 0 && safe == 0, "in a second, of glass " + safe + "; slower than it should: " + string.Join(", ", slow));
            add("hot molecular acid gives off acid vapour and acid none; it eats rock, not glass, and comes down as acid", most2[0] == 0 && burnt[0] > 20 && most2[1] > 100 && roof[0] > 15 && roof[1] == 0 && drops > 200 && drops < 10000, "up to " + most2[1] + " vapour from molecular acid, " + most2[0] + " from acid, which gave " + burnt[0] + " of gas and flame; ate " + roof[0] + " of a rock ceiling, " + roof[1] + " of glass; " + drops + " drops of acid");
        }

        static void Cold()
        {
            // loose cold: freezes a pond, sets lava and metal, puts fire out, and is gone
            var g = Box(200, 100); Fill(g, Mat.Water, 1, 1, 198, 20); Run(g, 60); Fill(g, Mat.Frost, 60, 25, 140, 35); Run(g, 200); int ice = g.Count(Mat.Ice);
            var h = Box(200, 100); Fill(h, Mat.Lava, 1, 1, 198, 8); Run(h, 60); int lava = h.Count(Mat.Lava); Fill(h, Mat.Frost, 60, 12, 140, 22); Run(h, 200); int rock = lava - h.Count(Mat.Lava);
            add("cold freezes water and sets lava", ice > 100 && g.Count(Mat.Frost) == 0 && rock > 60 && h.Count(Mat.Frost) == 0, ice + " ice, " + rock + " of " + lava + " lava set");
            g = Box(200, 100); Fill(g, Mat.Wood, 60, 1, 140, 10); for (int x = 60; x <= 140; x++) g.Ignite(x, 10); Run(g, 40); int burning = Burning(g);
            for (int k = 0; k < 5; k++) { for (int y = 11; y < 22; y++) for (int x = 55; x <= 145; x++) if (g.Get(x, y) == Mat.Air) g.Set(x, y, Mat.Frost); else g.Chill(x, y); Run(g, 20); }
            Run(g, 200); add("cold puts fire out", burning > 60 && Burning(g) == 0 && g.Count(Mat.Fire) == 0, burning + " cells burning, then " + Burning(g));

            g = Box(200, 200); Fill(g, Mat.Water, 1, 1, 198, 20); Fill(g, Mat.Frost, 80, 90, 120, 100); Run(g, 400); int fallen = g.Count(Mat.Ice);
            add("cold let go high up reaches the ground", fallen > 60 && g.Count(Mat.Frost) == 0, fallen + " ice from 70 cells above");

            // the water goes: what froze on it falls, what was drawn stays, and what holds on to a wall too
            g = Box(200, 100); Fill(g, Mat.Water, 1, 1, 198, 30); Run(g, 60); Fill(g, Mat.Ice, 90, 60, 100, 62); int drawn = g.Count(Mat.Ice), all0 = g.Count(Mat.Water) + drawn;
            for (int k = 0; k < 6; k++) { for (int x = 60; x < 140; x++) if (x % 20 > 3) g.Chill(x, 30); Run(g, 5); } int crust = g.Count(Mat.Ice) - drawn;
            for (int y = 1; y < 25; y++) for (int x = 1; x < 199; x++) if (g.Get(x, y) == Mat.Water) { g.Set(x, y, Mat.Air); all0--; }
            Run(g, 600); add("ice left in the air by the water falls, what was drawn stays", crust > 20 && g.Count(Mat.Ice) >= drawn && g.Get(95, 61) == Mat.Ice && Hanging(g) == 0 && g.Count(Mat.Water) + g.Count(Mat.Ice) == all0, crust + " frozen, then " + (g.Count(Mat.Ice) - drawn) + " besides the " + drawn + " drawn, " + Hanging(g) + " hanging; water and ice " + (g.Count(Mat.Water) + g.Count(Mat.Ice)) + "/" + all0);

            // nor do drops of lava, metal and glass that set as they fly
            var left = new List<string>();
            foreach (var m in new[] { Mat.Lava, Mat.Molten, Mat.MoltenGlass, Mat.Water })
                foreach (var chill in new[] { Mat.Frost, Mat.Freezing })
                {
                    g = Box(160, 120); Fill(g, m, 60, 50, 100, 70); Fill(g, chill, 50, 20, 110, 49); Run(g, 1500); int stuck = 0;
                    for (int y = 1; y < 119; y++) for (int x = 1; x < 159; x++)
                    {
                        if (g.KindAt(x, y) != Kind.Static) continue;
                        bool alone = true; for (int k = 0; k < 9; k++) if (k != 4 && g.KindAt(x + k % 3 - 1, y + k / 3 - 1) != Kind.Empty) alone = false;
                        if (alone) stuck++;
                    }
                    if (stuck > 0) left.Add(m + " and " + chill + " " + stuck);
                }
            add("nothing that sets in the air hangs there", left.Count == 0, string.Join(", ", left));

            // the liquid does the same by contact, and evaporates to the last cell
            g = Box(200, 100); Fill(g, Mat.Water, 1, 1, 198, 15); Run(g, 60); Fill(g, Mat.Freezing, 80, 30, 120, 40); int cold = g.Count(Mat.Freezing); Run(g, 300); ice = g.Count(Mat.Ice); Run(g, 12000);
            h = Box(200, 100); Fill(h, Mat.Lava, 1, 1, 198, 8); Run(h, 60); lava = h.Count(Mat.Lava); Fill(h, Mat.Freezing, 80, 30, 120, 40); Run(h, 600); rock = lava - h.Count(Mat.Lava);
            add("freezing liquid freezes water and lava and evaporates", ice > 100 && g.Count(Mat.Freezing) == 0 && g.Count(Mat.Frost) == 0 && g.Awake == 0 && rock > 60, "of " + cold + ": " + ice + " ice in 5 s, " + g.Count(Mat.Freezing) + " left, awake " + g.Awake + "; " + rock + " lava set");

            // salt: dissolves without loss, melts ice, keeps water from freezing, and comes back when it boils
            g = Box(200, 100); Fill(g, Mat.Water, 1, 1, 198, 15); Run(g, 60); Fill(g, Mat.Salt, 60, 40, 100, 50); int all = g.Count(Mat.Water) + g.Count(Mat.Salt), salt = g.Count(Mat.Salt); Run(g, 2400);
            add("salt dissolves, two of brine for each, and sinks", g.Count(Mat.Salt) == 0 && g.Count(Mat.Brine) == 2 * salt && g.Count(Mat.Water) + g.Count(Mat.Brine) == all && Height(g, Mat.Brine) < Height(g, Mat.Water) && g.Awake == 0,
                salt + " salt, " + g.Count(Mat.Brine) + " brine at " + Height(g, Mat.Brine).ToString("0.0") + " under water at " + Height(g, Mat.Water).ToString("0.0") + ", awake " + g.Awake);
            g = Box(120, 90); Fill(g, Mat.Water, 1, 1, 60, 14); Fill(g, Mat.Rock, 61, 1, 63, 25); Fill(g, Mat.Salt, 20, 30, 40, 45); Run(g, 1200); int floor = 99, crest = 0;
            for (int x = 1; x <= 60; x++) { int top = 89; while (top > 0 && g.Get(x, top) != Mat.Water && g.Get(x, top) != Mat.Brine) top--; floor = Math.Min(floor, top); crest = Math.Max(crest, top); }
            add("water with salt dissolving in it lies level", crest - floor <= 1, "between " + floor + " and " + crest);
            g = Box(200, 100); Fill(g, Mat.Ice, 60, 1, 120, 10); Fill(g, Mat.Salt, 60, 20, 120, 25); Run(g, 2400);
            h = Box(200, 100); Fill(h, Mat.Brine, 1, 1, 198, 15); Fill(h, Mat.Frost, 60, 25, 140, 35); Fill(h, Mat.Ice, 20, 16, 30, 18); Run(h, 600);
            add("salt melts ice, and brine does not freeze", g.Count(Mat.Ice) < 250 && g.Count(Mat.Brine) > 300 && h.Count(Mat.Ice) == 33, "ice left " + g.Count(Mat.Ice) + " of 610; brine and cold: " + h.Count(Mat.Ice) + " ice of 33 there was");
            g = Box(200, 100); Fill(g, Mat.Brine, 1, 1, 198, 10); int brine = g.Count(Mat.Brine); Fill(g, Mat.Lava, 60, 30, 140, 45); Run(g, 1200);
            add("boiling brine leaves its salt", g.Count(Mat.Salt) + g.Count(Mat.Water) > 50 && brine - g.Count(Mat.Brine) > 100, (brine - g.Count(Mat.Brine)) + " brine boiled, " + g.Count(Mat.Salt) + " salt and " + g.Count(Mat.Water) + " water now");

            // sodium: quiet dry, beside fire and in oil; in water it all goes off
            g = Box(200, 120); Fill(g, Mat.Sodium, 60, 1, 100, 6); int na = g.Count(Mat.Sodium); for (int k = 0; k < 20; k++) { Fill(g, Mat.Fire, 60, 20, 100, 22); Run(g, 20); }
            h = Box(200, 120); Fill(h, Mat.Oil, 1, 1, 198, 15); Fill(h, Mat.Sodium, 90, 30, 100, 35); int inOil = h.Count(Mat.Sodium); Run(h, 600);
            bool quiet = g.Count(Mat.Sodium) == na && h.Count(Mat.Sodium) == inOil && Height(h, Mat.Sodium) < 6;
            g = Box(300, 200); Fill(g, Mat.Water, 1, 1, 298, 25); Run(g, 60); Fill(g, Mat.Sodium, 140, 50, 160, 60); na = g.Count(Mat.Sodium); int blasts = 0, high = 0;
            for (int i = 0; i < 900; i++) { g.Step(); blasts += g.blasts.Count; if (i < 240 && i % 5 == 0) for (int y = 199; y > high; y--) for (int x = 1; x < 299; x++) if (g.Get(x, y) == Mat.Water) { high = y; break; } }
            add("sodium lies quiet dry and in oil, and goes off in water", quiet && blasts > na / 3 && g.Count(Mat.Sodium) == 0 && high > 40, "dry and in oil " + (quiet ? "nothing" : "CHANGED") + "; " + blasts + " blasts of " + na + " grains, water thrown to " + high + ", left " + g.Count(Mat.Sodium));

            // cement runs, then sets, all of it, in air and under water
            g = Box(200, 100); Fill(g, Mat.Cement, 80, 20, 110, 50); int wet = g.Count(Mat.Cement), stone = g.Count(Mat.Rock); Run(g, 240); int still = g.Count(Mat.Cement), wide = 0; for (int x = 1; x < 199; x++) if (g.Get(x, 1) != Mat.Air) wide++; Run(g, 5000);
            h = Box(200, 100); Fill(h, Mat.Water, 1, 1, 198, 30); Run(h, 60); int water = h.Count(Mat.Water), there = h.Count(Mat.Rock); Fill(h, Mat.Cement, 80, 40, 110, 50); int sunk = h.Count(Mat.Cement); Run(h, 5000);
            int hang = 0; for (int y = 1; y < 99; y++) for (int x = 1; x < 199; x++) if (g.Get(x, y) == Mat.Rock && g.Get(x, y - 1) == Mat.Air) hang++;
            // little by little: from its skin inwards
            var k0 = Box(60, 60); Fill(k0, Mat.Cement, 1, 1, 58, 40); int full = k0.Count(Mat.Cement), at = 0; int[] when = new int[3]; float edge = 0;
            for (int i = 1; i <= 6000 && at < 3; i++) { k0.Step(); float share = 1 - k0.Count(Mat.Cement) / (float)full; if (i == 1100) { int skin = 0, core = 0; for (int x = 10; x < 50; x++) { if (k0.Get(x, 40) == Mat.Rock) skin++; if (k0.Get(x, 20) == Mat.Rock) core++; } edge = skin - core; } if (share > new[] { .1f, .5f, .95f }[at]) when[at++] = i; }
            add("cement sets little by little, from its skin inwards", when[0] > 600 && when[2] > when[0] + 500 && edge > 25, "a tenth hard after " + when[0] / 60 + " s, half after " + when[1] / 60 + ", nearly all after " + when[2] / 60 + "; at 18 s " + edge + " more of 40 on top than in the middle");
            add("cement runs and then sets, dry or under water", still > wet * .9f && wide > 60 && g.Count(Mat.Rock) == stone + wet && hang == 0 && g.Awake == 0 && h.Count(Mat.Rock) == there + sunk && h.Count(Mat.Water) == water,
                "after 4 s " + still + " of " + wet + " still wet and " + wide + " wide; then " + (g.Count(Mat.Rock) - stone) + " set, " + hang + " over air, awake " + g.Awake + "; under water " + (h.Count(Mat.Rock) - there) + " of " + sunk);
        }

        static void Electric()
        {
            // along a bar, across a gap of glass it does not, and it dies out
            var g = Box(400, 60); Fill(g, Mat.Metal, 10, 20, 190, 23); Fill(g, Mat.Glass, 191, 20, 200, 23); Fill(g, Mat.Metal, 201, 20, 380, 23);
            g.Electrify(10, 20); int far = 0, over = 0, steps = 0;
            while (steps < 600 && (g.Awake > 0 || steps == 0)) { g.Step(); steps++; if (far == 0 && g.charge[21 * 400 + 189] != 0) far = steps; over = Math.Max(over, Charged(g, 201)); }
            add("electricity runs through metal, not through glass, and dies out", far > 0 && far < 25 && over == 0 && steps < 200, "180 cells away in " + far + " steps, over the glass " + over + " cells, asleep after " + steps);

            // through water it gets less far; through mercury as far as in metal
            int[] reach = new int[2]; int at = 0;
            foreach (var m in new[] { Mat.Water, Mat.Mercury })
            {
                g = Box(500, 60); Fill(g, m, 1, 1, 498, 12); Run(g, 60); g.Electrify(2, 2);
                for (int i = 0; i < 90; i++) { g.Step(); for (int x = 0; x < 500; x++) if (g.charge[5 * 500 + x] != 0) reach[at] = Math.Max(reach[at], x); }
                at++;
            }
            add("water conducts a short way, mercury far", reach[0] > 40 && reach[0] < 130 && reach[1] > 350, "water " + reach[0] + ", mercury " + reach[1] + " cells");

            // all round alike, in a circle and no square; and from a plate into the water round it
            g = Box(400, 260); Fill(g, Mat.Water, 1, 1, 398, 250); Run(g, 60); g.Electrify(200, 130); int right = 0, down = 0, slant = 0;
            for (int i = 0; i < 20; i++) { g.Step(); for (int k = 1; k < 125; k++) { if (g.charge[130 * 400 + 200 + k] != 0) right = Math.Max(right, k); if (g.charge[(130 - k) * 400 + 200] != 0) down = Math.Max(down, k); int d = (int)Math.Round(k * .7071); if (g.charge[(130 - d) * 400 + 200 + d] != 0) slant = Math.Max(slant, k); } }
            var p = Box(400, 200); Fill(p, Mat.Water, 1, 1, 398, 190); Fill(p, Mat.Metal, 150, 90, 250, 95); Run(p, 60); p.Electrify(150, 92); int wet = 0; for (int i = 0; i < 20; i++) { p.Step(); int c = 0; for (int y = 1; y < 190; y++) for (int x = 1; x < 399; x++) if (p.Get(x, y) == Mat.Water && p.charge[y * 400 + x] != 0) c++; wet = Math.Max(wet, c); }
            add("in water it spreads in a circle", right >= 77 && right <= 81 && Math.Abs(right - down) <= 2 && Math.Abs(right - slant) <= 2 && wet > 3000, "to the side " + right + ", down " + down + ", aslant " + slant + "; from a plate, " + wet + " cells of water");

            // the better it conducts the longer it stays, weaker and weaker; metal lets some go into the water beside it, and it ends
            var stay = new List<string>(); bool timely = true;
            foreach (var (m, least, upto) in new[] { (Mat.Water, 8, 14), (Mat.Acid, 16, 24), (Mat.Brine, 46, 54), (Mat.Metal, 136, 144), (Mat.Mercury, 136, 144) })
            {
                g = Box(120, 60); Fill(g, m, 1, 1, 118, 20); Run(g, 40); g.Electrify(60, 10); int on = 0; float half = 0; for (int i = 1; i < 400; i++) { g.Step(); if (g.charge[10 * 120 + 62] != 0) { on = i; if (i == upto / 2) half = g.Strength(10 * 120 + 62); } }
                bool apt = on >= least && on <= upto && (m == Mat.Water || half > .3f && half < .6f); timely &= apt; stay.Add((apt ? "" : "WRONG ") + m + " " + (on / 60f).ToString("0.00") + " s");
            }
            g = Box(300, 120); Fill(g, Mat.Water, 1, 1, 298, 100); Fill(g, Mat.Metal, 100, 40, 200, 50); Run(g, 60); g.Electrify(150, 45); int echoes = 0, quiet = 0; for (int i = 1; i < 700; i++) { g.Step(); int c = 0, all = 0; for (int y = 1; y < 101; y++) for (int x = 1; x < 299; x++) if (g.charge[y * 300 + x] != 0) { all++; if (g.Get(x, y) == Mat.Water) c++; } if (i > 40 && i < 130 && c > 50) echoes++; if (all > 0) quiet = i; }
            timely &= echoes > 20 && quiet < 190;
            add("it stays longer in what conducts well, and ends", timely, string.Join(", ", stay) + "; a plate in water goes on letting it go in " + echoes + " of 90 steps, and all is quiet after " + (quiet / 60f).ToString("0.0") + " s");

            // out of water that splashes it does not go on through the air
            g = Box(300, 200); Fill(g, Mat.Water, 1, 1, 298, 40); Fill(g, Mat.Water, 100, 90, 200, 140); int inAir = 0, inWater = 0;
            for (int i = 0; i < 160; i++) { if (i % 3 == 0) for (int x = 20; x < 290; x += 30) for (int y = 30; y < 150; y += 12) g.Electrify(x, y); g.Step(); for (int c = 0; c < g.mat.Length; c++) if (g.charge[c] != 0) { if (g.Conducts(c % 300, c / 300)) inWater++; else inAir++; } }
            add("only what conducts is ever charged", inAir == 0 && inWater > 1000, inWater + " charged cells of water seen, " + inAir + " of anything else");

            // a ring does not carry it round for ever
            g = Box(300, 200); Fill(g, Mat.Metal, 20, 20, 280, 180); Fill(g, Mat.Air, 24, 24, 276, 176); g.Electrify(20, 100); steps = 0;
            do { g.Step(); steps++; } while (steps < 2000 && g.Awake > 0);
            add("a ring of metal goes quiet", steps < 400, "asleep after " + steps + " steps");

            // loose sparks: they find metal, set fire, and vanish where there is nothing
            g = Box(200, 120); Fill(g, Mat.Spark, 90, 60, 110, 70); Run(g, 60); int left = g.Count(Mat.Spark);
            var h = Box(200, 120); Fill(h, Mat.Metal, 40, 40, 160, 43); Fill(h, Mat.Spark, 95, 55, 105, 60); int most = 0; for (int i = 0; i < 40; i++) { h.Step(); most = Math.Max(most, Charged(h)); }
            add("loose sparks jump to metal and vanish in the open", left == 0 && most > 200 && h.Count(Mat.Spark) < 400, left + " left in the open; " + most + " cells of metal lit");

            var lit = new List<string>();
            foreach (var m in new[] { Mat.Gunpowder, Mat.Oil, Mat.Fumes, Mat.Wood })
            {
                g = Box(200, 100); if (m == Mat.Fumes) Fill(g, Mat.Rock, 1, 50, 198, 52);
                Fill(g, Mat.Metal, 20, 1, 60, m == Mat.Fumes ? 49 : 4); Fill(g, m, 61, m == Mat.Fumes ? 40 : 1, 120, m == Mat.Fumes ? 49 : 4);
                int was = g.Count(m); for (int k = 0; k < 40; k++) { g.Electrify(20, 1); Run(g, 15); }
                Run(g, 900); if (g.Count(m) < was * .9f) lit.Add(m.ToString());
            }
            add("electrified metal sets off what burns", lit.Count == 4, string.Join(", ", lit));

            // a crystal fills and lets it all go, more than once, and is still there
            g = Box(200, 120); Fill(g, Mat.Crystal, 90, 1, 109, 20); int bursts = 0, stored = 0, sparks = 0, fed = 0;
            for (int i = 0; i < 6000 && bursts < 2; i++)
            {
                g.Electrify(90, 1 + i % 20); fed++;
                int sum = 0; for (int y = 1; y <= 20; y++) for (int x = 90; x <= 109; x++) sum += g.Life(x, y);
                if (sum < stored / 2 && stored > 0) { bursts++; sparks = Math.Max(sparks, g.Count(Mat.Spark)); if (bursts == 1) stored = 0; } else stored = Math.Max(stored, sum);
                g.Step();
            }
            Run(g, 200);
            add("a crystal fills with electricity and lets it go at once", bursts == 2 && stored > 400 * 240 * .7f && sparks > 40 && g.Count(Mat.Crystal) == 400 && g.Count(Mat.Spark) == 0,
                bursts + " bursts in " + fed + " charges, held " + stored + " of " + 400 * 240 + ", " + sparks + " sparks around it");
            g = Box(300, 120); Fill(g, Mat.Crystal, 140, 1, 149, 10); Fill(g, Mat.Metal, 150, 1, 290, 4); Fill(g, Mat.Metal, 100, 1, 139, 4); int lamp = 0;
            for (int i = 0; i < 1500; i++) { g.Electrify(100, 1); g.Step(); lamp = Math.Max(lamp, Charged(g, 150)); }
            add("a crystal between two wires passes it on in bursts", lamp > 400, lamp + " cells lit beyond it");

            // glass: acid leaves it alone, lava melts it, it sets again, a blast shatters it
            g = Box(200, 100); Fill(g, Mat.Glass, 60, 1, 63, 40); Fill(g, Mat.Glass, 137, 1, 140, 40); Fill(g, Mat.Glass, 64, 1, 136, 4); Fill(g, Mat.Acid, 64, 5, 136, 30);
            int glass = g.Count(Mat.Glass), acid = g.Count(Mat.Acid); Run(g, 1800);
            add("a glass vat holds acid", g.Count(Mat.Glass) == glass && g.Count(Mat.Acid) > acid * .9f, "glass " + g.Count(Mat.Glass) + "/" + glass + ", acid " + g.Count(Mat.Acid) + "/" + acid + " after 30 s");
            g = Box(200, 100); Fill(g, Mat.Glass, 60, 1, 90, 20); Fill(g, Mat.Lava, 1, 1, 59, 30); int melt = 0;
            for (int i = 0; i < 900; i++) { g.Step(); melt = Math.Max(melt, g.Count(Mat.MoltenGlass)); }
            h = Box(120, 100); Fill(h, Mat.MoltenGlass, 20, 1, 60, 8); int cast = h.Count(Mat.MoltenGlass); Run(h, 1800);
            add("lava melts glass, and it sets again", melt > 100 && h.Count(Mat.Glass) == cast && h.Awake == 0, melt + " molten; set " + h.Count(Mat.Glass) + " of " + cast);
            g = Box(200, 100); Fill(g, Mat.Glass, 80, 1, 84, 30); Fill(g, Mat.Gunpowder, 85, 1, 95, 6); g.Ignite(90, 6); Run(g, 600);
            add("a blast does away with glass, and leaves no sand", g.Count(Mat.Glass) < 130 && g.Count(Mat.Sand) < 6, "glass " + g.Count(Mat.Glass) + " of 150, sand " + g.Count(Mat.Sand));

            // mercury goes under everything, and levels
            g = Box(300, 120); Fill(g, Mat.Water, 1, 1, 298, 15); Fill(g, Mat.Mercury, 120, 30, 180, 50); int hg = g.Count(Mat.Mercury), water = g.Count(Mat.Water); Run(g, 1800);
            int even = 0; for (int x = 1; x < 299; x++) { int top = 0; while (g.Get(x, top + 1) == Mat.Mercury) top++; if (Math.Abs(top - hg / 298f) <= 1.5f) even++; }
            add("mercury goes to the bottom, level, and none is lost", g.Count(Mat.Mercury) == hg && g.Count(Mat.Water) == water && even > 290 && Height(g, Mat.Water) > Height(g, Mat.Mercury) && g.Awake == 0,
                hg + " cells, " + even + " columns of 298 within a cell and a half of the mean, " + g.Awake + " blocks awake");

            // the magnet lifts metal sand and nothing else, lets go, and loses none
            g = Box(300, 150); Fill(g, Mat.Filings, 120, 1, 180, 8); Fill(g, Mat.Sand, 181, 1, 240, 8); Run(g, 60); int dust = g.Count(Mat.Filings), sand = g.Count(Mat.Sand); float rest = Height(g, Mat.Filings), before = Height(g, Mat.Sand);
            for (int i = 0; i < 180; i++) { for (int y = -12; y <= 12; y++) for (int x = -12; x <= 12; x++) if (x * x + y * y < 144 && g.Get(150 + x, 45 + y) == Mat.Air) g.Set(150 + x, 45 + y, Mat.Magnet); g.Step(); }
            float up = Height(g, Mat.Filings), other = Height(g, Mat.Sand); Run(g, 900);
            add("magnetism lifts metal sand, not sand, and lets go", up > rest + 15 && Math.Abs(other - before) < 1.5f && Height(g, Mat.Filings) < 12 && g.Count(Mat.Filings) == dust && g.Count(Mat.Sand) == sand && g.Awake == 0,
                "height " + rest.ToString("0") + " to " + up.ToString("0") + ", then " + Height(g, Mat.Filings).ToString("0") + "; sand " + before.ToString("0.0") + " to " + other.ToString("0.0") + "; " + g.Count(Mat.Filings) + "/" + dust + ", awake " + g.Awake);
        }
    }
}
