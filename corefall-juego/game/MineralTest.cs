using System;
using System.Collections.Generic;

namespace Core
{
    // The stones and minerals, their powders, molten metals, plasma and radiation: what each does that no other does
    public static partial class MaterialTest
    {
        public static void Minerals(Action<string, bool, string> report) { add = report; Melting(); Eaten(); Earths(); Lights(); Coil(); Rays(); Critical(); Lamp(); Pressed(); }
        static void Judge(string name, List<string> wrong, string told) => add(name, wrong.Count == 0, wrong.Count == 0 ? told : "WRONG: " + string.Join(", ", wrong));

        static void Melting()
        {
            var wrong = new List<string>(); var told = new List<string>();
            foreach (var (m, powder, molten) in new[] { (Mat.Gold, Mat.GoldDust, Mat.MoltenGold), (Mat.Silver, Mat.SilverDust, Mat.MoltenSilver), (Mat.Copper, Mat.CopperDust, Mat.MoltenCopper), (Mat.Metal, Mat.Filings, Mat.Molten) })
                foreach (var from in new[] { m, powder })
                {
                    var g = Box(80, 60); Fill(g, Mat.Rock, 20, 1, 22, 40); Fill(g, Mat.Rock, 57, 1, 59, 40); Fill(g, from, 23, 1, 56, 6); int was = g.Count(from); Fill(g, Mat.Lava, 23, 7, 56, 14); Run(g, 600); int melted = g.Count(molten);
                    for (int i = 0; i < g.mat.Length; i++) if (g.mat[i] == (byte)Mat.Lava) g.Set(i % 80, i / 80, Mat.Air); Run(g, 9000); int now = g.Count(m) + g.Count(powder) + g.Count(molten);
                    if (melted < 20 || g.Count(molten) > 0 || now != was) wrong.Add(from + ": " + melted + " melted, " + g.Count(molten) + " still, " + now + " of " + was); told.Add(from + " " + melted);
                    g = Box(80, 60); Fill(g, Mat.Water, 1, 1, 78, 30); Fill(g, molten, 30, 32, 50, 40); int hot = g.Count(molten); Run(g, 900); if (g.Count(powder) < hot * .8f) wrong.Add(molten + " in water gives " + g.Count(powder) + " of " + hot);
                    g = Box(80, 60); Fill(g, molten, 1, 1, 78, 10); Fill(g, Mat.Freezing, 1, 11, 78, 20); Run(g, 900); if (g.Count(m) < 60) wrong.Add(molten + " chilled gives " + g.Count(m));
                }
            foreach (var m in new[] { Mat.Rock, Mat.Granite, Mat.Marble, Mat.Obsidian, Mat.Diamond, Mat.Dirt, Mat.Uranium }) { var g = Box(60, 40); Fill(g, m, 1, 1, 58, 8); int was = g.Count(m); Fill(g, Mat.Lava, 1, 9, 58, 16); Run(g, 1200); if (g.Count(m) != was) wrong.Add("lava takes " + (was - g.Count(m)) + " of " + m); }
            Judge("each metal melts in lava, sets as itself, and is its own dust in water", wrong, "melted of 204: " + string.Join(", ", told));
        }

        static void Eaten()
        {
            var wrong = new List<string>(); var told = new List<string>();
            foreach (var m in new[] { Mat.Gold, Mat.Obsidian, Mat.Diamond, Mat.GoldDust, Mat.DiamondDust, Mat.Granite, Mat.Marble, Mat.Copper, Mat.Dirt })
            {
                var g = Box(60, 60); Fill(g, m, 1, 1, 58, 12); int was = g.Count(m), gas = 0; Fill(g, Mat.Acid, 1, 13, 58, 24); for (int i = 0; i < 600; i++) { g.Step(); gas = Math.Max(gas, g.Count(Mat.Heavy)); } int lost = was - g.Count(m); told.Add(m + " " + lost);
                bool safe = m == Mat.Gold || m == Mat.Obsidian || m == Mat.Diamond || m == Mat.GoldDust || m == Mat.DiamondDust; if (safe ? lost != 0 : lost < 20) wrong.Add("acid takes " + lost + " of " + m); if (m == Mat.Marble != gas > 30) wrong.Add(m + " gives " + gas + " of heavy gas");
            }
            var a = Box(60, 60); Fill(a, Mat.Ash, 1, 1, 58, 20); Fill(a, Mat.Acid, 1, 24, 58, 32); int acid = a.Count(Mat.Acid); Run(a, 3000); int left = a.Count(Mat.Acid), wet = a.Count(Mat.Water) + a.Count(Mat.Brine); var bare = Box(60, 60); Fill(bare, Mat.DiamondDust, 1, 1, 58, 20); Fill(bare, Mat.Acid, 1, 24, 58, 32); int soon = 0, still = 0; a = Box(60, 60); Fill(a, Mat.Ash, 1, 1, 58, 20); Fill(a, Mat.Acid, 1, 24, 58, 32); Run(a, 400); Run(bare, 400); soon = a.Count(Mat.Acid); still = bare.Count(Mat.Acid); if (left > acid * .1f || wet < 20 || soon > still * .6f) wrong.Add("ash leaves " + left + " of " + acid + " of acid, water " + wet + "; after 7 s " + soon + ", on diamond dust " + still);
            Judge("acid does not touch gold, obsidian nor diamond, marble froths, and ash undoes it", wrong, "taken in 10 s: " + string.Join(", ", told) + "; of " + acid + " of acid on ash, " + soon + " left after 7 s, on diamond dust " + still);
        }

        static void Earths()
        {
            var wrong = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); }
            var g = Box(80, 60); Fill(g, Mat.Soil, 1, 1, 78, 8); Run(g, 2000); int dry = g.Count(Mat.Dirt); Fill(g, Mat.Water, 1, 9, 78, 14); Run(g, 4000); int packed = g.Count(Mat.Dirt); Is("dry " + dry + ", in water " + packed, dry == 0 && packed > 70);
            g = Box(80, 60); Fill(g, Mat.Snow, 1, 1, 78, 8); int snow = g.Count(Mat.Snow); Run(g, 1500); Is("snow does not keep " + g.Count(Mat.Snow), g.Count(Mat.Snow) == snow); Fill(g, Mat.Lava, 1, 14, 78, 18); Run(g, 900); int glass = g.Count(Mat.Obsidian); Is("lava on snow gives " + glass + " obsidian, " + g.Count(Mat.Rock), glass > 60);
            g = Box(80, 60); Fill(g, Mat.Snow, 1, 1, 30, 10); Fill(g, Mat.Water, 40, 1, 78, 10); Run(g, 9000); Is("snow in water " + g.Count(Mat.Snow), g.Count(Mat.Snow) < 150); Is("matter " + Matter(g), Matter(g) == Matter(Box(80, 60)) + 300 + 390);
            g = Box(80, 60); Fill(g, Mat.Coal, 20, 1, 60, 6); Fill(g, Mat.Clay, 22, 7, 58, 16); int clay = g.Count(Mat.Clay), rock = g.Count(Mat.Rock); for (int x = 20; x <= 60; x++) g.Ignite(x, 6); Run(g, 5000); Is("clay baked " + (g.Count(Mat.Rock) - rock) + " of " + clay, g.Count(Mat.Rock) - rock > 30);
            int[] slow = new int[2]; for (int k = 0; k < 2; k++) { g = Box(80, 60); Fill(g, Mat.Cement, 1, 1, 78, 12); if (k == 1) for (int y = 1; y < 12; y += 3) for (int x = 1; x < 79; x += 3) g.Set(x, y, Mat.Gravel); Run(g, 900); slow[k] = g.Count(Mat.Cement); } Is("cement left " + slow[0] + ", with gravel " + slow[1], slow[1] < slow[0] * .92f);
            Judge("earth packs in water, snow melts and makes obsidian of lava, fire bakes clay", wrong, packed + " packed; " + glass + " of obsidian; cement left after 15 s " + slow[0] + ", with gravel in it " + slow[1]);
        }

        static void Lights()
        {
            var wrong = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); }
            var g = Box(80, 60); Fill(g, Mat.Phosphorus, 20, 1, 60, 6); int was = g.Count(Mat.Phosphorus), first = -1, sum = 0; for (int i = 0; i < 3600; i++) { g.Step(); if (first < 0 && Burning(g) > 0) first = i; } int soonest = 9999, latest = 0; for (uint k = 1; k <= 8; k++) { var one = Box(80, 60, k); Fill(one, Mat.Phosphorus, 20, 1, 60, 6); int n = 0; while (n < 3600 && Burning(one) == 0) { one.Step(); n++; } soonest = Math.Min(soonest, n); latest = Math.Max(latest, n); sum += n; } first = sum / 8;
            Is("in the air it lights at " + first + ", " + g.Count(Mat.Phosphorus) + " left", first > 60 && latest < 1800 && g.Count(Mat.Phosphorus) < was / 5);
            var w = Box(80, 60); Fill(w, Mat.Phosphorus, 1, 1, 78, 6); Fill(w, Mat.Water, 1, 7, 78, 16); was = w.Count(Mat.Phosphorus); Run(w, 3600); Is("under water " + w.Count(Mat.Phosphorus) + " of " + was + ", awake " + w.Awake, w.Count(Mat.Phosphorus) == was && w.Awake == 0);
            var s = Box(80, 60); Fill(s, Mat.Sulphur, 20, 1, 60, 8); int smoke = 0; for (int x = 20; x <= 60; x++) s.Ignite(x, 8); for (int i = 0; i < 1500; i++) { s.Step(); smoke = Math.Max(smoke, s.Count(Mat.AcidVapour)); } Is("sulphur gives " + smoke, smoke > 15);
            var c = Box(80, 60); Fill(c, Mat.Wood, 10, 1, 70, 10); for (int x = 10; x <= 70; x++) c.Ignite(x, 10); Run(c, 5000); Is("ash " + c.Count(Mat.Ash), c.Count(Mat.Ash) > 15);
            Judge("phosphorus lights by itself but not under water, sulphur smokes acid, wood leaves ash", wrong, "lit after " + (first / 60f).ToString("0.0") + " s on the average of eight, " + (soonest / 60f).ToString("0.0") + " to " + (latest / 60f).ToString("0.0") + "; acid vapour up to " + smoke + "; ash " + c.Count(Mat.Ash));
        }

        static void Coil()
        {
            var wrong = new List<string>(); var told = new List<string>();
            foreach (var m in new[] { Mat.Copper, Mat.Gold, Mat.Silver })
            {
                var g = Box(200, 80); Fill(g, m, 20, 1, 100, 5); Fill(g, Mat.Filings, 130, 1, 160, 3); float before = Mean(g, Mat.Filings); int field = 0, reached = 0;
                for (int i = 0; i < 400; i++) { if (i % 40 == 0) g.Electrify(20, 3); g.Step(); field = Math.Max(field, g.poles.Count); reached = Math.Max(reached, Charged(g, 90, 100)); } float moved = before - Mean(g, Mat.Filings); told.Add(m + " " + moved.ToString("0"));
                if (reached == 0) wrong.Add(m + " does not conduct"); if (m == Mat.Copper != moved > 5) wrong.Add(m + " moves filings " + moved.ToString("0.0") + ", poles " + field);
            }
            Judge("copper that is electrified pulls iron, and gold and silver do not", wrong, "filings came nearer, in cells: " + string.Join(", ", told));
        }
        static float Mean(Cells g, Mat m) { long sum = 0; int n = 0; for (int i = 0; i < g.mat.Length; i++) if (g.mat[i] == (byte)m) { sum += i % g.W; n++; } return n == 0 ? 0 : sum / (float)n; }

        static void Rays()
        {
            var wrong = new List<string>(); var told = new List<string>();
            foreach (var (wall, through) in new[] { (Mat.Air, true), (Mat.Glass, true), (Mat.Wood, true), (Mat.Gold, false), (Mat.Metal, false) })
            {
                var g = Box(100, 60); Fill(g, Mat.Uranium, 1, 1, 14, 58); Fill(g, wall, 30, 1, 33, 58); Fill(g, Mat.Diamond, 60, 1, 64, 58); int lit = 0; for (int i = 0; i < 1200; i++) { g.Step(); int n = 0; for (int k = 0; k < g.mat.Length; k++) if (g.mat[k] == (byte)Mat.Diamond && g.life[k] > 0) n++; lit = Math.Max(lit, n); } told.Add(wall + " " + lit); if (through != lit > 8 || !through && lit > 0) wrong.Add("through " + wall + " " + lit);
                g = Box(100, 60); Fill(g, Mat.Uranium, 1, 1, 14, 58); Fill(g, wall, 30, 1, 33, 58); var he = new Player(g, 60, 1) { Immortal = false }; for (int i = 0; i < 1200; i++) { he.Step(0, false, false); g.Step(); } if (through != he.Health < 97) wrong.Add("he behind " + wall + " " + he.Health);
            }
            var c = Box(100, 60); Fill(c, Mat.Uranium, 1, 1, 14, 58); Fill(c, Mat.Crystal, 40, 1, 45, 6); int full = 0; for (int i = 0; i < 6000; i++) { c.Step(); int sum = 0; for (int k = 0; k < c.mat.Length; k++) if (c.mat[k] == (byte)Mat.Crystal) sum += c.life[k]; full = Math.Max(full, sum); } if (full < 36 * 120) wrong.Add("a crystal gets " + full);
            Judge("radiation goes through glass and wood but not metal, lights diamond, fills crystal and hurts him", wrong, "cells of diamond lit behind each: " + string.Join(", ", told));
        }

        static void Critical()
        {
            var wrong = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); }
            var g = Box(160, 120); Fill(g, Mat.Uranium, 40, 1, 79, 30); Fill(g, Mat.Uranium, 90, 1, 119, 30); int was = g.Count(Mat.Uranium); Run(g, 7200); Is("by itself " + g.Count(Mat.Uranium) + " of " + was, g.Count(Mat.Uranium) == was);
            int gone = 0, most = 0, rays = 0; g.Detonate(60, 38, 30, Mat.Air, 0, Mat.Fire); for (int i = 0; i < 300; i++) { g.Step(); foreach (var b in g.blasts) if (b.r > 30) { gone++; most = Math.Max(most, b.r); } rays = Math.Max(rays, g.Count(Mat.Radiation)); } Is("an explosion beside it sets off " + gone + ", radiation " + rays, gone > 0 && rays > 60);
            g = Box(120, 90); Fill(g, Mat.Uranium, 40, 1, 60, 10); Fill(g, Mat.Plasma, 40, 11, 60, 14); int hot = 0; for (int i = 0; i < 300; i++) { g.Step(); hot += g.blasts.Count; } Is("plasma sets off " + hot, hot > 0);
            Judge("uranium keeps for two minutes, and goes off with an explosion or plasma", wrong, gone + " explosions, the largest of radius " + most + "; up to " + rays + " of radiation in the air");
        }

        static void Lamp()
        {
            var wrong = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); }
            var g = Box(80, 60); Fill(g, Mat.Oxygen, 1, 1, 78, 40); g.Set(40, 20, Mat.Spark); int plasma = 0; for (int i = 0; i < 400; i++) { g.Step(); plasma = Math.Max(plasma, g.Count(Mat.Plasma)); } Is("a spark in oxygen makes " + plasma, plasma > 100); Is("it lasts " + g.Count(Mat.Plasma), g.Count(Mat.Plasma) == 0);
            foreach (var (m, into) in new[] { (Mat.Rock, Mat.Lava), (Mat.Granite, Mat.Lava), (Mat.Marble, Mat.Lava), (Mat.Gravel, Mat.Lava), (Mat.Sand, Mat.MoltenGlass), (Mat.Gold, Mat.MoltenGold), (Mat.Diamond, Mat.Coal), (Mat.DiamondDust, Mat.Ash) })
            {
                g = Box(60, 40); Fill(g, m, 10, 1, 50, 8); int most = 0; for (int k = 0; k < 12; k++) { for (int x = 10; x <= 50; x++) if (g.KindAt(x, 9) == Kind.Empty) g.Set(x, 9, Mat.Plasma); for (int i = 0; i < 25; i++) { g.Step(); most = Math.Max(most, g.Count(into)); } } Is(m + " gives " + most + " of " + into, most > 3);
            }
            Judge("a spark in oxygen makes plasma, and it melts what nothing else does", wrong, "up to " + plasma + " cells from one spark, gone in 7 s; rock, granite, marble and gravel to lava, diamond to coal");
        }

        static void Pressed()
        {
            int Gems(Cells c) { int n = 0; foreach (var gem in c.gems) n += gem.n; return n + 9999 * c.Count(Mat.Diamond); }      // (none is left loose)
            int some = 0, none = 0; for (uint k = 1; k <= 6; k++) { var g = Box(200, 160, k); Fill(g, Mat.Coal, 40, 20, 160, 130); g.Detonate(100, 75, 70, Mat.Air, 0, Mat.Fire); Run(g, 1); some += Gems(g); g = Box(200, 160, k); Fill(g, Mat.Coal, 40, 20, 160, 130); g.Detonate(100, 75, 20, Mat.Air, 0, Mat.Fire); Run(g, 1); none += Gems(g); }
            add("a large explosion in coal leaves a few diamonds, a small one none", some > 6 && some < 1500 && none == 0, some / 6f + " cells of diamond each of six; small ones " + none);
        }
    }
}
