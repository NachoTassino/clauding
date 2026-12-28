using System;
using System.Collections.Generic;
using System.Linq;
using Core;
using Engine;
using Vector2 = Engine.Vector2;

// The obelisk from when it wakes to its reward, broken and saved; and what goes off, burns or falls among the decoration
public partial class SelfTest
{
    void Obelisks()
    {
        var wrong = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); } var (w, h) = (App.W, App.H); Before(31, "portal"); var (x, y) = Hollow_(); for (int v = -80; v < -40; v++) for (int u = -200; u < 200; u++) app.grid.Set(x + u, y + v, Mat.Rock);
        var d = Placed("obelisco", 0, x, y - 40, false); app.hunted = true; app.immortal = true; void Go_(int n) { for (int i = 0; i < n; i++) app.Step(); } Rite R() => app.Rite_(d.x, d.y); app.player.MoveTo(x - 90, y - 39); Go_(60); Is("it wakes by itself", R().state == Rite.State.Sleeps);
        app.player.MoveTo(x - 24, y - 39); Go_(4); Is("it does not wake", R().state == Rite.State.Gathers && R().wave == 1); app.grid.Detonate(x + 40, y, 60, Mat.Air, 0, Mat.Air); Go_(6); Is("awake it breaks", d.less == 0); Go_(180); Is("wave 1: " + R().foes.Count, R().state == Rite.State.Fights && R().foes.Count == 4);
        // saved in the middle of it
        var copy = new System.IO.MemoryStream(); R().Write(new System.IO.BinaryWriter(copy), app.actors.list); copy.Position = 0; var back = Rite.Read(new System.IO.BinaryReader(copy), app.actors.list.FindAll(a => !a.Dead)); Is("saved with " + back.foes.Count, back.foes.Count == 4 && back.wave == 1 && back.state == R().state);
        var some = new List<string>(); for (int wave = 1; wave <= 3; wave++) { some.Add(string.Join("+", R().foes.GroupBy(f => f.type.level).OrderBy(g => g.Key).Select(g => g.Count() + " of " + g.Key))); foreach (var f in R().foes) app.actors.Hurt(f, 9999, null, true); app.actors.Forget(a => true); Go_(40); if (wave < 3) { Is("after wave " + wave + " " + R().state, R().wave == wave + 1 && R().won == wave); Go_(185); } }
        Is("levels " + string.Join(", ", some), some[0] == "4 of 1" && some[1] == "3 of 1+2 of 2" && some[2].EndsWith("1 of 3")); int gold = app.grid.Count(Mat.GoldDust), had = app.decos.Count; int stone = app.grid.Count(Mat.Uranium); Is("uranium " + stone, stone > 20 && R().turned is > 8 and < 20);
        for (int u = 440; u < 560; u++) for (int v = -80; v < 60; v++) app.grid.Set(x + u, y + v, v < -40 ? Mat.Rock : Mat.Air); app.player.MoveTo(x + 500, y - 39); app.Step(); Is("he left and it is " + R().state, R().state == Rite.State.Over); Go_(240); int prizes = app.decos.Count - had; Is(prizes + " prizes", prizes == 4); Is("no gold", app.grid.Count(Mat.GoldDust) + app.player.Gold > gold);
        // asleep it breaks, and somebody comes
        app.actors.Forget(a => true); app.grid.Detonate(x + 10, y + 10, 84, Mat.Air, 0, Mat.Air); app.player.MoveTo(x - 100, y - 39); Go_(20); var minds = app.actors.list.Where(a => !a.Dead).Select(a => a.type.level).ToList(); Is("broken: " + string.Join(",", minds), !app.decos.Contains(d) && minds.Count == 3 && minds.All(l => l >= 3)); app.hunted = false;
        // all that uranium, and a bomb in it
        app.actors.Forget(a => true); for (int u = -400; u < 400; u++) for (int v = -300; v < 200; v++) if (app.grid.In(x + u, y + v)) app.grid.Set(x + u, y + v, v is > -40 and < 20 && Math.Abs(u) < 300 ? Mat.Air : Mat.Uranium); app.player.MoveTo(x - 280, y - 39); int whole = app.grid.Count(Mat.Uranium); app.grid.Detonate(x + 150, y - 30, 60, Mat.Air, 0, Mat.Fire); var clock = new System.Diagnostics.Stopwatch(); double worst = 0, sum = 0; for (int i = 0; i < 500; i++) { clock.Restart(); app.Step(); worst = Math.Max(worst, clock.Elapsed.TotalMilliseconds); sum += clock.Elapsed.TotalMilliseconds; } int left = app.grid.Count(Mat.Uranium); Is("a bomb in uranium: " + left + " left of " + whole + ", " + (sum / 500).ToString("0.0") + " ms, worst " + worst.ToString("0.0"), left < whole * .01f && sum / 500 < 9);
        Leave_(w, h); Add("the obelisk: waves, reward, uranium, and guards when it breaks", wrong.Count == 0, wrong.Count == 0 ? string.Join(", ", some) + "; " + stone + " cells of uranium, a bomb leaves " + left * 100 / whole + "% at " + (sum / 500).ToString("0.0") + " ms, worst " + worst.ToString("0.0") + ", " + prizes + " prizes" : "WRONG: " + string.Join("; ", wrong));
    }

    void Volatiles()
    {
        var wrong = new List<string>(); var told = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); } var (w, h) = (App.W, App.H); Before(31, "portal"); app.hunted = false; app.immortal = true; var (x, y) = Hollow_(); void Go_(int n) { for (int i = 0; i < n; i++) app.Step(); }
        void Floor_() { app.actors.Forget(a => true); foreach (var b in app.bodies.list.ToArray()) app.bodies.Remove(b); for (int v = -80; v < 200; v++) for (int u = -200; u < 200; u++) if (app.grid.In(x + u, y + v)) app.grid.Set(x + u, y + v, v < -40 || v > 160 ? Mat.Rock : Mat.Air); app.player.MoveTo(x - 190, y - 39); }
        Deco Charged(string kind, int look) { for (int k = 0; k < 40; k++) { var d = Placed(kind, look, x + k, y - 40, false); if (App.Charged(d)) return d; app.decos.Remove(d); } return null; }
        foreach (var (kind, look, mat) in new[] { ("fogata", 1, Mat.Fire), ("huevos", 1, Mat.Acid), ("generador", 0, Mat.Spark), ("tanque-frio", 0, Mat.Freezing), ("tubo", 0, Mat.Acid), ("seta", 0, Mat.FungusGas), ("hongo", 1, Mat.FungusGas) })
        {
            Floor_(); var d = Charged(kind, look); if (d == null) { Is("no " + kind + " that goes off", false); continue; } Go_(20); Is(kind + " goes off by itself", app.decos.Contains(d) && !d.spent); int most = 0; for (int n = 0; n < 12 && app.decos.Contains(d) && !d.spent; n++) { app.shots.Launch(app.grid, new Vector2(d.x - app.level.zx * Cells.Zone - 60, y - 33), Vector2.right, 0, Projectile.Heavy, 1); for (int i = 0; i < 14; i++) { app.Step(); most = Math.Max(most, app.grid.Count(mat)); } } for (int i = 0; i < 10; i++) { app.Step(); most = Math.Max(most, app.grid.Count(mat)); }
            Is(kind + " does not go off", d.spent || !app.decos.Contains(d)); Is(kind + ": " + most + " of " + mat, most > 15); told.Add(kind + " " + most); app.decos.Remove(d);
        }
        // a mushroom on fire is gone, and leaves its gas
        Floor_(); var burnt = Placed("seta", 3, x, y - 40, false); Go_(3); for (int u = -14; u < 14; u++) for (int v = -40; v < -30; v++) if (app.grid.Get(x + u, y + v) == Mat.Air) app.grid.Set(x + u, y + v, Mat.Fire); int gas = 0; for (int i = 0; i < 240; i++) { app.Step(); gas = Math.Max(gas, app.grid.Count(Mat.FungusGas)); } Is("mushroom burnt, " + gas + " of gas", !app.decos.Contains(burnt) && gas > 20);
        // what comes loose falls as fast as anything, or comes apart in the air
        foreach (string kind in new[] { "raiz", "liana", "saco", "cristal-techo", "tela", "hilos", "trapos", "musgo-luz" })
        {
            Floor_(); var d = Placed(kind, 0, x, y + 160, true); Go_(20); int steps = 0; for (int u = -90; u < 90; u++) for (int v = 158; v < 190; v++) app.grid.Set(x + u, y + v, Mat.Air); if (Prop.Airy(kind)) { Go_(16); Is(kind + " is still there", !app.decos.Contains(d)); continue; }
            for (; steps < 200; steps++) { app.Step(); if (Prop.Softly(kind) ? d.heap : app.bodies.list.Any(b => b.prop is { was: true } && b.y0 < y - 30)) break; } Is(kind + " takes " + steps, steps < 95); told.Add(kind + " " + steps);
        }
        // and every hard thing that stands, too
        int slow = 0; string which = ""; foreach (string kind in new[] { "cristal", "cristal-vivo", "geoda", "ofrenda", "estela" }) for (int look = 0; look < Decor.Many(kind); look += 2) { Floor_(); for (int u = -40; u < 40; u++) for (int v = 90; v < 100; v++) app.grid.Set(x + u, y + v, Mat.Rock); Placed(kind, look, x, y + 100, false); Go_(5); for (int u = -40; u < 40; u++) for (int v = 90; v < 100; v++) app.grid.Set(x + u, y + v, Mat.Air); int n = 0; for (; n < 200; n++) { app.Step(); if (app.bodies.list.Count == 0 && n > 40 || app.bodies.list.Any(b => b.y0 < y - 30)) break; } if (n > slow) (slow, which) = (n, kind + look); } foreach (var p in Prop.Lamps) { if (p.mount != Prop.Mount.Floor) continue; Floor_(); for (int u = -40; u < 40; u++) for (int v = 90; v < 100; v++) app.grid.Set(x + u, y + v, Mat.Rock); if (app.bodies.Hang(new Vector2(x, y + 112), p) == null) continue; Go_(5); for (int u = -40; u < 40; u++) for (int v = 90; v < 100; v++) app.grid.Set(x + u, y + v, Mat.Air); int n = 0; for (; n < 200; n++) { app.Step(); if (app.bodies.list.Count == 0 || app.bodies.list.Any(b => b.y0 < y - 30)) break; } if (n > slow) (slow, which) = (n, p.name); } Is(which + " takes " + slow, slow < 95); told.Add(which + " " + slow);
        Leave_(w, h); Add("among the decoration some goes off, some burns, and all of it falls as it should", wrong.Count == 0, wrong.Count == 0 ? string.Join(", ", told) : "WRONG: " + string.Join("; ", wrong) + " | " + string.Join(", ", told));
    }

    void Barriers()
    {
        var wrong = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); } Bare(); app.shots.list.Clear(); app.player.MoveTo(100, 12); app.shots.Launch(app.grid, new Vector2(400, 48), Vector2.right, 0, Projectile.Pillar, 1); app.Step(); app.Step(); int first = app.grid.Count(Mat.Barrier); for (int i = 0; i < 50; i++) app.Step(); int all = app.grid.Count(Mat.Barrier); Is("all at once: " + first + " of " + all, first < all / 4 && all > 700);
        for (int v = 14; v < 60; v++) for (int u = 0; u < 12; u++) { app.grid.Set(380 + u, v, Mat.Steam); } int through = 0; for (int i = 0; i < 160; i++) { app.Step(); if (i % 4 == 0) { int n = 0; for (int v = 12; v < 90; v++) for (int u = 406; u < 440; u++) if (app.grid.Get(u, v) == Mat.Steam) n++; through = Math.Max(through, n); } } Is("gas through it " + through, through > 5);
        for (int v = 12; v < 40; v++) for (int u = 0; u < 12; u++) app.grid.Set(380 + u, v, Mat.Water); app.shots.Launch(app.grid, new Vector2(330, 40), Vector2.right, 0, Projectile.Heavy, 1); for (int i = 0; i < 60; i++) app.Step(); int water = 0; for (int v = 12; v < 90; v++) for (int u = 406; u < 460; u++) if (app.grid.Get(u, v) == Mat.Water) water++; Is(water + " of water through it", water == 0); Is("broken", app.grid.Count(Mat.Barrier) > all * .95f);
        for (int i = 0; i < 400; i++) app.Step(); Is(app.grid.Count(Mat.Barrier) + " left", app.grid.Count(Mat.Barrier) == 0); Bare(); Add("a barrier of energy comes little by little, lets only gas through, and goes", wrong.Count == 0, wrong.Count == 0 ? all + " cells, " + through + " of gas" : "WRONG: " + string.Join("; ", wrong));
        // he is pushed back by what he fires, and wet only as deep as he is
        app.player.MoveTo(500, 200); app.player.Recoil(-1, 0); Is("no recoil", app.player.Vx < -.9f); wrong.Clear(); float Wet(int deep) { Bare(); app.player.stains.Clear(); for (int u = 300; u < 700; u++) for (int v = 12; v < 12 + deep; v++) app.grid.Set(u, v, Mat.Water); app.player.MoveTo(480, 12); for (int i = 0; i < 200; i++) app.Step(); return app.player.stains.much[Stain.Wet.at]; }
        float feet = Wet(4), waist = Wet(16), under = Wet(60); Is("feet " + feet + " waist " + waist + " under " + under, feet is > .02f and < .25f && waist > feet * 1.8f && waist < .8f && under > .75f); Bare(); Add("he is stained as deep as he goes in", wrong.Count == 0, wrong.Count == 0 ? feet.ToString("0.00") + ", " + waist.ToString("0.00") + ", " + under.ToString("0.00") : "WRONG: " + string.Join("; ", wrong));
        // the digger takes sand
        Bare(); app.player.MoveTo(100, 12); for (int u = 0; u < 60; u++) for (int v = 0; v < 60; v++) app.grid.Set(400 + u, 12 + v, Mat.Sand); for (int i = 0; i < 60; i++) app.Step(); int sand = app.grid.Count(Mat.Sand); for (int k = 0; k < 10; k++) { app.shots.Launch(app.grid, new Vector2(425, 30), Vector2.right, 0, Projectile.Digger, 1); for (int i = 0; i < 6; i++) app.Step(); } int took = sand - app.grid.Count(Mat.Sand); Bare(); Add("the digger takes what is loose", took > 700, took + " of " + sand);
    }
}
