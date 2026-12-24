using System;
using System.Collections.Generic;
using Core;
using Engine;

namespace Core
{
    public static partial class MaterialTest
    {
        public static void Alloys(Action<string, bool, string> report) { add = report; Mixed(); Left(); Metals(); Weighed(); }

        // in the real proportion it all becomes the alloy, and sets as it; with too much of one, that is left over
        static void Mixed()
        {
            var wrong = new List<string>(); var told = new List<string>();
            foreach (var r in Alloy.All)
            {
                var g = Box(62, 60); int n = 60 * 20, second = (int)Math.Round(n * r.with / (double)(r.of + r.with)); bool coal = r.b == Mat.Coal;
                // the lighter below, so that they have to go through each other; coal in bits
                for (int k = 0; k < n; k++) { int x = 1 + k % 60, y = 1 + k / 60; bool other = coal ? k % 50 == 25 : Material.All[(int)r.a].density < Material.All[(int)r.b].density ? k >= n - second : k < second; g.Set(x, y, other ? r.b : r.a); }
                int a = g.Count(r.a), b = g.Count(r.b); Run(g, 900); int made = g.Count(r.makes), sets = 0; Run(g, 6000); var solid = Material.All[(int)r.makes].sets; sets = g.Count(solid) + g.Count(Material.All[(int)solid].loosens); int all = Matter(g) - Matter(Box(62, 60));
                told.Add(solid + " " + sets * 100 / n + "%"); if (sets < n * .8f) wrong.Add(solid + ": " + a + " " + r.a + " and " + b + " " + r.b + " gave " + made + ", then " + sets + " of " + n); if (all > n || all < n - 60) wrong.Add(solid + ": of " + n + " cells " + all + " are left");
            }
            Judge("each alloy comes of its two metals molten, in the real proportion", wrong, "of 1200 cells: " + string.Join(", ", told));
        }

        static void Left()
        {
            var wrong = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); }
            // half copper and half tin: all the bronze there can be takes seven of copper to one of tin, and the rest of the tin is tin
            var g = Box(62, 40); Fill(g, Mat.MoltenTin, 1, 1, 60, 5); Fill(g, Mat.MoltenCopper, 1, 6, 60, 10); Run(g, 8000); int bronze = g.Count(Mat.Bronze), tin = g.Count(Mat.Tin), copper = g.Count(Mat.Copper); Is("bronze " + bronze + ", tin " + tin + ", copper " + copper, bronze > 250 && bronze <= 344 && tin >= 257 && bronze % 8 == 0 && tin + copper + bronze + g.Count(Mat.TinDust) + g.Count(Mat.CopperDust) == 600);
            // what has no business with each other stays apart
            g = Box(62, 40); Fill(g, Mat.MoltenLead, 1, 1, 60, 5); Fill(g, Mat.MoltenGold, 1, 6, 60, 10); Run(g, 8000); Is("lead and gold " + g.Count(Mat.Lead) + " " + g.Count(Mat.Gold), g.Count(Mat.Lead) == 300 && g.Count(Mat.Gold) == 300);
            g = Box(62, 40); Fill(g, Mat.Copper, 1, 1, 60, 5); Fill(g, Mat.Tin, 1, 6, 60, 10); Run(g, 2000); Is("cold they do nothing", g.Count(Mat.Copper) == 300 && g.Count(Mat.Tin) == 300);
            Judge("what is over the proportion is left as it was, and strangers do not mix", wrong, "half and half of copper and tin: " + bronze + " of bronze, " + tin + " of tin and " + copper + " of copper");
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
    // radiation does a barrel nothing, though it hurts him
    void Kegless()
    {
        Bare(); foreach (int k in new[] { 0, 1, 2 }) app.bodies.Drop(new Vector2(300 + k * 60, 22), new[] { Prop.Barrel, Prop.Cold, Prop.Acid }[k]); for (int i = 0; i < 30; i++) app.Step();
        for (int i = 0; i < 600; i++) { for (int k = 0; k < 30; k++) { int x = Engine.Random.Range(280, 440), y = Engine.Random.Range(12, 50); if (app.grid.Get(x, y) == Mat.Air) app.grid.Set(x, y, Mat.Radiation); } app.Step(); }
        var kegs = app.bodies.list.FindAll(b => b.barrel != null); Add("radiation does nothing to a barrel", kegs.Count == 3 && kegs.TrueForAll(b => b.barrel.life == 100 && !b.barrel.hurt), kegs.Count + " barrels in it for ten seconds, life " + string.Join(", ", kegs.ConvertAll(b => b.barrel.life)));
        Bare(); app.bodies.Drop(new Vector2(320, 80), 24, 24); Fill(app.grid, Mat.Rock, 280, 12, 282, 40); Fill(app.grid, Mat.Rock, 360, 12, 362, 40); Fill(app.grid, Mat.Soil, 283, 12, 359, 22); for (int i = 0; i < 400; i++) app.Step(); int packed = app.grid.Count(Mat.Dirt); Add("a crate that lies on loose earth packs it", packed > 80, packed + " cells packed under it in some seconds");
    }
}
