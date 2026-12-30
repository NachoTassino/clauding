using System;
using System.Collections.Generic;
using System.Linq;
using Core;
using Engine;

// The checks of the projectiles that work on the ground, of the liquids they pour, and of how each one looks
public partial class SelfTest
{
    // what each does to a block, or a pool, of something: fired down at it for so many steps, at least so much more (or less) of a material
    static readonly (Projectile p, Mat on, int steps, Mat of, int least)[] Works =
    {
        (Projectile.HeatRay, Mat.Rock, 90, Mat.Lava, 60), (Projectile.HeatRay, Mat.Ice, 60, Mat.Ice, -200), (Projectile.LavaRay, Mat.Rock, 60, Mat.Lava, 150), (Projectile.ColdRay, Mat.Water, 60, Mat.Ice, 100), (Projectile.AcidRay, Mat.Rock, 90, Mat.Rock, -60),
        (Projectile.StoneRay, Mat.Water, 60, Mat.Rock, 150), (Projectile.StoneRay, Mat.Sand, 60, Mat.Rock, 50), (Projectile.CrystalRay, Mat.Dirt, 60, Mat.Crystal, 20), (Projectile.EarthRay, Mat.Rock, 60, Mat.Dirt, 100),
        (Projectile.Disintegrator, Mat.Metal, 1, Mat.Metal, -300), (Projectile.Mole, Mat.Rock, 1, Mat.Rock, -350), (Projectile.WreckingBall, Mat.Rock, 1, Mat.Rock, -60), (Projectile.PickRain, Mat.Rock, 1, Mat.Rock, -60), (Projectile.Crescent, Mat.Rock, 1, Mat.Rock, -60), (Projectile.GreatSaw, Mat.Rock, 1, Mat.Rock, -60),
        (Projectile.StoneSeed, Mat.Dirt, 1, Mat.Rock, 200), (Projectile.EarthBall, Mat.Rock, 1, Mat.Dirt, 500), (Projectile.Solvent, Mat.Rock, 1, Mat.Rock, -200), (Projectile.HeatField, Mat.Rock, 1, Mat.Lava, 60),
        (Projectile.LavaGlobe, Mat.Rock, 1, Mat.Lava, 100), (Projectile.OilGlobe, Mat.Rock, 1, Mat.Oil, 200), (Projectile.WaterGlobe, Mat.Rock, 1, Mat.Water, 250), (Projectile.MercuryGlobe, Mat.Rock, 1, Mat.Mercury, 130), (Projectile.MolecularGlobe, Mat.Rock, 1, Mat.Rock, -60), (Projectile.CryoGlobe, Mat.Water, 1, Mat.Ice, 60), (Projectile.CementGlobe, Mat.Rock, 1, Mat.Cement, 60),
        (Projectile.CryoJet, Mat.Water, 60, Mat.Ice, 60), (Projectile.MolecularJet, Mat.Rock, 60, Mat.Rock, -60), (Projectile.MercuryJet, Mat.Rock, 60, Mat.Mercury, 150), (Projectile.CryoGrenade, Mat.Water, 1, Mat.Ice, 100), (Projectile.ThermiteGrenade, Mat.Metal, 1, Mat.Metal, -40), (Projectile.AcidCloud, Mat.Rock, 1, Mat.Acid, 20), (Projectile.OilCloud, Mat.Rock, 1, Mat.Oil, 40), (Projectile.LavaCloud, Mat.Rock, 1, Mat.Lava, 20),
    };

    void Grounds()
    {
        var wrong = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); } var told = new List<string>(); app.immortal = true; var g = app.grid;
        void Shoot(Projectile p, Vector2 at, Vector2 way) { for (int k = 0; k < p.count; k++) app.shots.Launch(app.grid, at, way, (k - (p.count - 1) / 2f) * p.spread / p.count, p, 1); }
        foreach (var (p, on, steps, of, least) in Works)
        {
            Bare(); g = app.grid; app.shots = new Shots(); app.player.MoveTo(100, 12); Fill(g, Mat.Rock, 290, 12, 297, 60); Fill(g, Mat.Rock, 363, 12, 370, 60); Fill(g, on, 298, 12, 362, 46); int was = g.Count(of), most = 0; for (int i = 0; i < steps; i++) { Shoot(p, new Vector2(330, p.look == Projectile.Look.Field ? 55 : 75), Vector2.down); app.Step(); }
            for (int i = 0; i < 420 && (most < least || least < 0 && most > least); i++) { app.Step(); if (i % 10 == 0) most = least < 0 ? Mathf.Min(most, g.Count(of) - was) : Mathf.Max(most, g.Count(of) - was); } told.Add(p.name + " " + most); Is(p.name + " on " + on + ": " + most + " of " + of + ", not " + least, least < 0 ? most <= least : most >= least);
        }
        // a bridge along the way, and one can walk on it; the hammer just ahead; the roof comes down
        foreach (var (p, of) in new[] { (Projectile.StoneBridge, Mat.Rock), (Projectile.IceBridge, Mat.Ice) }) { Bare(); app.shots = new Shots(); Shoot(p, new Vector2(150, 80), Vector2.right); for (int i = 0; i < 100; i++) app.Step(); int held = 0; for (int x = 180; x < 340; x++) for (int y = 70; y < 90; y++) if (app.grid.Get(x, y) == of) { held++; break; } Is(p.name + " over " + held + " of 160", held > 150); }
        Bare(); app.shots = new Shots(); Fill(app.grid, Mat.Rock, 200, 12, 260, 90); int rock = app.grid.Count(Mat.Rock); Shoot(Projectile.Hammer, new Vector2(196, 40), Vector2.right); for (int i = 0; i < 10; i++) app.Step(); Is("the hammer " + (rock - app.grid.Count(Mat.Rock)), rock - app.grid.Count(Mat.Rock) > 200);
        Bare(); app.shots = new Shots(); Fill(app.grid, Mat.Rock, 200, 70, 400, 120); Fill(app.grid, Mat.Rock, 200, 12, 206, 69); Fill(app.grid, Mat.Rock, 394, 12, 400, 69); int sand = app.grid.Count(Mat.Sand); Shoot(Projectile.QuakeCharge, new Vector2(300, 20), Vector2.up * .1f); for (int i = 0; i < 260; i++) app.Step(); var fell = app.bodies.list.FindAll(b => b.mat == Mat.Rock && b.cells.Count > 40); int low = fell.Count(b => b.y0 < 40); told.Add("rocks " + fell.Count); Is("the quake brought down " + fell.Count + " rocks, " + low + " to the floor, and " + (app.grid.Count(Mat.Sand) - sand) + " of sand", fell.Count > 4 && low > fell.Count * .7f && app.grid.Count(Mat.Sand) - sand < 60);
        Bare(); app.shots = new Shots(); Fill(app.grid, Mat.Rock, 200, 70, 400, 120); Shoot(Projectile.Landslide, new Vector2(300, 30), Vector2.up); for (int i = 0; i < 160; i++) app.Step(); int down = app.bodies.list.Count(b => b.mat == Mat.Rock && b.y0 < 40); Is("the landslide brought down " + down, down > 1);
        // what waits for somebody, what goes for him, what comes back, what opens
        Bare(); app.shots = new Shots(); Shoot(Projectile.Mine, new Vector2(300, 20), Vector2.right * .1f); for (int i = 0; i < 200; i++) app.Step(); bool lies = app.shots.Count == 1; Dummy(app.shots.Count > 0 ? app.shots.list[0].at.x + 18 : 300); for (int i = 0; i < 20; i++) app.Step(); Is("the mine", lies && app.shots.Count == 0);
        Bare(); app.shots = new Shots(); var d = Dummy(300); app.bodies.harms.all.Clear(); float hurt = 0; Shoot(Projectile.Swarm, new Vector2(200, 70), Vector2.right); for (int i = 0; i < 170; i++) { app.Step(); hurt = Mathf.Max(hurt, Told(d)); } Is("the swarm " + hurt, hurt >= 14);
        Bare(); app.shots = new Shots(); Shoot(Projectile.Hoop, new Vector2(150, 80), Vector2.right); float far = 0, last = 0; for (int i = 0; i < 100 && app.shots.Count > 0; i++) { app.Step(); if (app.shots.Count > 0) { last = app.shots.list[0].at.x; far = Mathf.Max(far, last); } } Is("the hoop to " + far + " and back to " + last, far > 220 && last < 185);
        foreach (var (p, many) in new[] { (Projectile.Cluster, 7), (Projectile.Starburst, 8) }) { Bare(); app.shots = new Shots(); Shoot(p, new Vector2(300, 60), Vector2.down); int most = 0; for (int i = 0; i < 120; i++) { app.Step(); most = Mathf.Max(most, app.shots.Count); } Is(p.name + " opens in " + most, most >= many); }
        // what is energy, seen while it lasts
        foreach (var (p, of) in new[] { (Projectile.ArcRay, Mat.Spark), (Projectile.SparkGrenade, Mat.Spark), (Projectile.StormSphere, Mat.Spark), (Projectile.RadGrenade, Mat.Radiation), (Projectile.MagnetGrenade, Mat.Magnet), (Projectile.FireGrenade, Mat.Fire), (Projectile.ToxicGrenade, Mat.AcidVapour), (Projectile.GasGrenade, Mat.Heavy), (Projectile.Comet, Mat.Fire), (Projectile.PlasmaDisc, Mat.Plasma) }) { Bare(); app.shots = new Shots(); Fill(app.grid, Mat.Metal, 250, 12, 400, 24); int most = 0; Shoot(p, new Vector2(300, 60), new Vector2(.3f, -1).normalized); for (int i = 0; i < 260; i++) { app.Step(); most = Mathf.Max(most, app.grid.Count(of)); } Is(p.name + " leaves " + most + " of " + of, most > 8); }
        app.shots = new Shots(); Bare(); Add("what works on the ground melts, freezes, breaks, fills or pours as it says", wrong.Count == 0, wrong.Count == 0 ? string.Join(", ", told) : "WRONG: " + string.Join("; ", wrong));
    }

    // the loops shared out among the cores: each part once and only once, one within another too, and what goes wrong in one is told; and many blasts at once go off by turns, but all of them
    void Shared()
    {
        var wrong = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); }
        foreach (int many in new[] { 0, 1, 2, 7, 64, 1000 }) for (int again = 0; again < 200; again++) { var done = new int[many + 5]; Crew.For(5, many + 5, i => System.Threading.Interlocked.Increment(ref done[i])); if (done.Take(5).Any(n => n != 0) || done.Skip(5).Any(n => n != 1)) { Is("not each once, of " + many, false); break; } }
        int sum = 0; Crew.For(0, 20, _ => Crew.For(0, 50, _ => System.Threading.Interlocked.Increment(ref sum))); Is("one within another " + sum, sum == 1000); var others = Enumerable.Range(0, 4).Select(_ => System.Threading.Tasks.Task.Run(() => { for (int k = 0; k < 300; k++) Crew.For(0, 30, _ => System.Threading.Interlocked.Increment(ref sum)); })).ToArray(); System.Threading.Tasks.Task.WaitAll(others); Is("from four threads " + sum, sum == 1000 + 4 * 300 * 30);
        bool told = false; try { Crew.For(0, 100, i => { if (i == 60) throw new InvalidOperationException("sixty"); }); } catch (InvalidOperationException e) { told = e.Message == "sixty"; } Is("what goes wrong is lost", told); sum = 0; Crew.For(0, 100, _ => System.Threading.Interlocked.Increment(ref sum)); Is("and none after it", sum == 100);
        Bare(); Fill(app.grid, Mat.Wood, 100, 12, 500, 60); for (int k = 0; k < 8; k++) app.grid.Detonate(130 + k * 48, 50, 60, Mat.Air, 0, Mat.Fire); int went = 0, most = 0, last = 0; for (int i = 1; i <= 12; i++) { app.Step(); int now = app.grid.blasts.Count; went += now; most = Mathf.Max(most, now); if (now > 0) last = i; } Is(went + " of 8 blasts, " + most + " at once, the last on step " + last, went == 8 && most <= 3 && last <= 5);
        Bare(); Add("loops are shared out whole, and many blasts go off by turns", wrong.Count == 0, wrong.Count == 0 ? "eight blasts in " + last + " steps" : "WRONG: " + string.Join("; ", wrong));
    }

    // no two plain ones look the same in the air
    void Looks()
    {
        const int R = 24; var all = new List<(Projectile p, Color32[] dots)>(); app.immortal = true; app.hunted = false; Color32[] none = null;
        Color32[] Seen(Vector2 at) { app.Draw(); var o = new Color32[(2 * R + 1) * (2 * R + 1)]; int n = 0; for (int y = -R; y <= R; y++) for (int x = -R; x <= R; x++) o[n++] = app.pixels[(Mathf.FloorToInt(at.y) + y) * App.W + Mathf.FloorToInt(at.x) + x]; return o; }
        bool Other(Color32 a, Color32 b) => Math.Abs(a.r - b.r) + Math.Abs(a.g - b.g) + Math.Abs(a.b - b.b) > 60;
        foreach (var p in Projectile.All.Where(p => p.of == null && p != Projectile.Trigger && p != Projectile.Timed && p.look is not (Projectile.Look.None or Projectile.Look.Drop or Projectile.Look.Cloud or Projectile.Look.Field or Projectile.Look.Bolt)))
        {
            Bare(); app.actors.Forget(_ => true); app.player.MoveTo(220, 60); app.shots = new Shots(); none ??= Seen(new Vector2(300, 100)); bool ray = p.look == Projectile.Look.Beam; app.shots.Launch(app.grid, new Vector2(ray ? 262 : 290, 100), Vector2.right, 0, p, 1); for (int i = 0; i < (ray ? 1 : 3); i++) app.Step(); var at = ray || app.shots.Count == 0 ? new Vector2(300, 100) : app.shots.list[0].at; all.Add((p, Seen(at)));
        }
        var alike = new List<string>(); float least = 1; string pair = "";
        for (int a = 0; a < all.Count; a++) for (int b = a + 1; b < all.Count; b++)
        {
            int lit = 0, differ = 0; for (int i = 0; i < none.Length; i++) { bool one = Other(all[a].dots[i], none[i]), two = Other(all[b].dots[i], none[i]); if (one || two) lit++; if ((one || two) && Other(all[a].dots[i], all[b].dots[i])) differ++; }
            float share = lit == 0 ? 0 : differ / (float)lit; if (share < least) (least, pair) = (share, all[a].p.name + " and " + all[b].p.name); if (share < .3f) alike.Add(all[a].p.name + " and " + all[b].p.name + " " + share.ToString("0.00"));
        }
        app.shots = new Shots(); Bare(); Add("no two projectiles look the same in the air", alike.Count == 0 && all.Count > 55, all.Count + " of them; the nearest, " + pair + ", differ in " + (least * 100).ToString("0") + " % of their dots" + (alike.Count > 0 ? ". WRONG: " + string.Join("; ", alike) : ""));
    }
}
