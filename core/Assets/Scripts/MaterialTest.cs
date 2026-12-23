using System;
using System.Collections.Generic;

namespace Core
{
    // Checks of the newer materials and energies on the grid alone, with nothing from Unity, so that they also run in a console
    // project in seconds. SelfTest runs them with the rest.
    public static class MaterialTest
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
        static int Charged(Cells g, int x0 = 0, int x1 = int.MaxValue) { int n = 0; for (int y = 0; y < g.H; y++) for (int x = x0; x < g.W && x <= x1; x++) if (g.charge[y * g.W + x] != 0) n++; return n; }
        static float Height(Cells g, Mat m) { long sum = 0; int n = 0; for (int y = 0; y < g.H; y++) for (int x = 0; x < g.W; x++) if (g.Get(x, y) == m) { sum += y; n++; } return n == 0 ? 0 : sum / (float)n; }

        public static void All(Action<string, bool, string> report)
        {
            add = report;
            Electric();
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
            add("a blast shatters glass into sand", g.Count(Mat.Glass) < 130 && g.Count(Mat.Glass) + g.Count(Mat.Sand) == 150, "glass " + g.Count(Mat.Glass) + " of 150, sand " + g.Count(Mat.Sand));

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
