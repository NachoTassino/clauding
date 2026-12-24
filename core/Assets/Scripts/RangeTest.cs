using System;
using System.Collections.Generic;
using System.Reflection;
using Core;
using UnityEngine;
using Module = Core.Module;

// The shooting range: the kinds of projectiles and modules, what has to do with what, and one try of each of those that do not simply fly
public partial class SelfTest
{
    void Range()
    {
        EightKinds(); Affinities(); Statics(); Jets(); Fans(); Utilities(); Others(); Passives();
        app.limitless = false; app.immortal = true; if (app.armed) app.Arm(); app.firing = false; app.shots = new Shots();
    }

    List<Thrown> Leaves(params Part[] parts) { var o = new List<Thrown>(); Load(parts).Fire(o, new System.Random(1)); return o; }
    void Go(int steps) { for (int i = 0; i < steps; i++) app.Step(); }
    int Count(Mat m, int x0, int y0, int x1, int y1) { int n = 0; for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) if (app.grid.Get(x, y) == m) n++; return n; }

    void EightKinds()
    {
        var told = new List<string>(); bool good = Part.Sorts.Length == 8; var names = new HashSet<string>();
        for (int k = 0; k < 8; k++) { int n = Array.FindAll(Part.All, p => p.sort == (Sort)k).Length; good &= n >= 5; told.Add(Part.Sorts[k].name.ToLower() + " " + n); }
        foreach (var p in Part.All) good &= names.Add(p.name) && !string.IsNullOrEmpty(p.about);
        // every one that is written is in the lists
        int written = 0; foreach (var type in new[] { typeof(Projectile), typeof(Module) }) foreach (var f in type.GetFields(BindingFlags.Public | BindingFlags.Static)) if (f.GetValue(null) is Part) written++;
        Add("the eight kinds of Noita, with five or more of each", good && written == Part.All.Length, string.Join(", ", told) + "; " + written + " written");
    }

    // a module either changes what it is said to go with, or leaves the projectile exactly as it was
    void Affinities()
    {
        var wrong = new List<string>(); int does = 0, not = 0;
        var fields = typeof(Projectile).GetFields(BindingFlags.Public | BindingFlags.Instance);
        foreach (var m in Array.FindAll(Module.All, m => m.sort == Sort.Modifier))
            foreach (var p in Projectile.All)
            {
                var w = Load(m, p); var o = new List<Thrown>(); w.Fire(o, new System.Random(1)); bool same = o[0].speed == 1; foreach (var f in fields) same &= Equals(f.GetValue(o[0].what), f.GetValue(p));
                if (m.trails != Mat.Air && m.trails == p.trails) continue;      // it leaves that already
                if (m.Needs == Trait.None) { if (!same) wrong.Add(m.name + " changes " + p.name); continue; }
                if (m.Helps(p)) does++; else not++;
                if (m.Helps(p) == same) wrong.Add(m.name + (same ? " does nothing to " : " changes ") + p.name);
            }
        void Is(string what, bool right) { if (!right) wrong.Add(what); }
        Is("a laser guided", !Module.Homing.Helps(Projectile.Drill) && !Module.Magnet.Helps(Projectile.Drill) && !Module.Pierce.Helps(Projectile.Drill)); Is("the lightning guided", !Module.Homing.Helps(Projectile.Lightning));
        Is("a laser with others", Module.Faster.Helps(Projectile.Drill) && Module.Harder.Helps(Projectile.Drill) && Module.Bounce.Helps(Projectile.Drill)); Is("a bolt", Module.Homing.Helps(Projectile.Bolt) && Module.Pierce.Helps(Projectile.Bolt));
        Is("a field, a wall", Array.TrueForAll(Module.All, m => m.Needs == Trait.None || !m.Helps(Projectile.FreezeField) && !m.Helps(Projectile.Wall)));
        // in the room: the laser with homing goes where he aims, past the dummy, and a bolt does not
        float At(Projectile p) { Bare(); app.player.MoveTo(100, 12); var d = Dummy(140, 60); Load(Module.Homing, p); Once(new Vector2(200, 31)); Until(300); return Told(d); }
        Is("the laser turned", At(Projectile.Drill) == 0 && At(Projectile.Bolt) == 3);
        Add("a module changes what it goes with, and nothing else", wrong.Count == 0, wrong.Count == 0 ? does + " pairs changed, " + not + " left as they were" : "WRONG: " + string.Join(", ", wrong));
    }

    void Statics()
    {
        var wrong = new List<string>(); var told = new List<string>(); void Is(string what, bool right) { told.Add(what); if (!right) wrong.Add(what); }
        void Set() { Bare(); app.player.MoveTo(300, 12); app.immortal = true; app.bodies.harms.all.Clear(); }
        var ahead = new Vector2(500, 31);
        Set(); var d = Dummy(330); Load(Projectile.Explosion); Once(ahead); Go(6); Is("explosion " + Told(d).ToString("0") + ", him " + Told(app.player).ToString("0"), Told(d) > 15 && Told(app.player) > 5);
        Set(); Load(Projectile.Blaze); Fill(app.grid, Mat.Wood, 322, 12, 326, 20); Once(ahead); Go(2); int fire = app.grid.Count(Mat.Fire); Go(20); Is("blaze " + fire, fire > 80 && Burning() > 0);
        // a pool beside him, and fire
        Set(); Fill(app.grid, Mat.Rock, 312, 12, 313, 22); Fill(app.grid, Mat.Rock, 345, 12, 346, 22); Fill(app.grid, Mat.Water, 314, 12, 344, 20); Go(40); Load(Projectile.FreezeField); Once(ahead); Go(120); int ice = app.grid.Count(Mat.Ice), left = app.grid.Count(Mat.Water); Fill(app.grid, Mat.Fire, 320, 40, 330, 50); Go(20); int flames = app.grid.Count(Mat.Fire); Is("ice " + ice + " of " + (ice + left) + ", flames " + flames, ice > 200 && flames < 20); Go(520); Is("the field ends", app.shots.Count == 0);
        Set(); d = Dummy(335); Fill(app.grid, Mat.Metal, 312, 12, 325, 16); Load(Projectile.SparkField); Once(ahead); bool charged = false; float shocked = 0; for (int i = 0; i < 400; i++) { app.Step(); shocked = Mathf.Max(shocked, Told(d)); charged |= app.grid.charge[13 * app.grid.W + 315] != 0; } Is("sparks " + shocked.ToString("0") + " " + charged, shocked > 5 && charged);
        foreach (var (p, m) in new[] { (Projectile.DustVacuum, Mat.Sand), (Projectile.LiquidVacuum, Mat.Water) })
        {
            Set(); Fill(app.grid, Mat.Rock, 344, 12, 345, 60); Fill(app.grid, m, 314, 12, 343, 40); Go(30); int all = app.grid.Count(m); Load(p); Once(ahead); Go(200); int rest = app.grid.Count(m); Go(110); int back = app.grid.Count(m); Is(m + " " + all + ", " + rest + " left, " + back + " back", rest < all / 5 && back > all * .98f && back <= all);
        }
        Set(); Load(Projectile.Cloud); Once(ahead); Go(60); int high = 0; for (int y = 12; y < 200; y++) for (int x = 280; x < 360; x++) if (app.grid.Get(x, y) == Mat.Water) high = y; Go(540); int rain = app.grid.Count(Mat.Water); Is("rain " + rain + " from " + high, rain > 150 && rain < 900 && high > 50);
        // sixty-four at once, and no more than a dozen stay
        Set(); Load(Module.Quarters, Module.Quarters, Module.Quarters, Projectile.LiquidVacuum); Once(ahead); Go(3); Is(app.shots.Count + " fields of 64", app.shots.Count <= 12); app.shots = new Shots();
        Add("each of those that stay does its own", wrong.Count == 0, (wrong.Count == 0 ? "" : "WRONG: " + string.Join("; ", wrong) + ". ") + string.Join("; ", told));
    }
    int Burning() { int n = 0; for (int i = 0; i < app.grid.mat.Length; i++) if (app.grid.OnFire(i)) n++; return n; }

    void Jets()
    {
        var wrong = new List<string>(); var told = new List<string>();
        foreach (var p in Array.FindAll(Projectile.All, p => p.look == Projectile.Look.Drop))
        {
            Bare(); app.player.MoveTo(100, 12); app.arms[0] = new Weapon(WeaponType.Starter, new System.Random(2)); var w = app.arms[0]; Array.Clear(w.slots, 0, 3); w.slots[0] = p; if (!app.armed) app.Arm(); app.held = 0; app.target = new Vector2(400, 90); app.firing = true;
            float energy = w.energy; int most = 0; for (int i = 0; i < 90; i++) { app.Step(); most = Mathf.Max(most, app.grid.Count(p.spills)); } app.firing = false; Until(400); most = Mathf.Max(most, app.grid.Count(p.spills));
            int far = 0; for (int x = 100; x < 840; x++) for (int y = 11; y < 16; y++) if (app.grid.Get(x, y) == p.spills) far = x; told.Add(p.name + " " + most + " to " + (far - 118)); if (most < 150 || p.spills != Mat.Cement && far < 170 || w.energy < energy - 1) wrong.Add(p.name + " " + most + ", energy " + w.energy);
        }
        Bare(); app.player.MoveTo(100, 12); Load(Projectile.SandHeap); Once(new Vector2(400, 31)); int heap = app.grid.Count(Mat.Sand); told.Add("heap " + heap); Bare(); app.player.MoveTo(100, 12); Fill(app.grid, Mat.Wood, 124, 12, 127, 120); Load(Projectile.SandHeap); Once(new Vector2(400, 31)); if (Count(Mat.Sand, 128, 12, 200, 120) > 0) wrong.Add("sand through a wall of wood"); if (heap < 450) wrong.Add("heap " + heap);
        // on a barrel, what hurts nobody does not hurt it either
        Bare(); app.player.MoveTo(100, 12); var keg = Stand(170); Load(Projectile.OilJet, Projectile.OilJet, Projectile.OilJet); app.target = new Vector2(170, 34); app.firing = true; Go(60); app.firing = false; Go(30); if (keg.barrel.hurt || keg.barrel.life < 100) wrong.Add("oil hurts a barrel: " + keg.barrel.life);
        Add("each jet pours its matter, for nothing", wrong.Count == 0, (wrong.Count == 0 ? "" : "WRONG: " + string.Join("; ", wrong) + ". ") + string.Join(", ", told));
    }

    void Fans()
    {
        var wrong = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); } var b = Projectile.Bolt;
        string Turns(params Part[] parts) => string.Join(" ", Leaves(parts).ConvertAll(t => Mathf.RoundToInt(t.turn).ToString()));
        Is("both " + Turns(Module.Both, b, b), Turns(Module.Both, b, b) == "0 180"); Is("trident " + Turns(Module.Trident, b, b, b), Turns(Module.Trident, b, b, b) == "20 0 -20"); Is("hexagon " + Turns(Module.Hexagon, b, b, b, b, b, b), Turns(Module.Hexagon, b, b, b, b, b, b) == "0 60 120 180 240 300");
        Is("eight", Leaves(Module.Eight, b, b, b, b, b, b, b, b, b).Count == 8); Is("a fan of one", Turns(Module.Trident, b) == "0"); Is("a module within", Leaves(Module.Both, Module.Faster, b, b).TrueForAll(t => t.speed == 2.5f));
        Add("the multiple ones open as they say", wrong.Count == 0, wrong.Count == 0 ? "back and forth, trident, hexagon, eight" : "WRONG: " + string.Join(", ", wrong));
    }

    void Utilities()
    {
        var wrong = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); } var b = Projectile.Bolt;
        var w = Load(Module.BloodMagic, b); w.energy = 100; app.immortal = false; Bare(); app.player.MoveTo(100, 12); app.Step(); float health = app.player.Health; Once(new Vector2(400, 31)); Is("blood: energy " + w.energy + ", life " + app.player.Health, Mathf.Abs(w.energy - 195) < 3 && app.player.Health == health - 4);
        for (int i = 0; i < 40; i++) { w.wait = w.reload = 0; Once(new Vector2(400, 31)); } Is("it kills, or leaves " + app.player.Health, app.player.Health == 1 && !app.player.Dead); app.immortal = true;
        // back to the first, and it never recharges; what is after it never goes
        w = Load(b, Projectile.Orb, Module.Again, Projectile.Ball); var o = new List<Thrown>(); string order = ""; int waited = 0; for (int i = 0; i < 100; i++) { o.Clear(); if (w.Fire(o, new System.Random(1))) foreach (var t in o) order += t.what == b ? "b" : t.what == Projectile.Orb ? "o" : "x"; waited = Mathf.Max(waited, w.reload); w.Step(); }
        Is("again " + order + " " + waited, order.StartsWith("bobo") && !order.Contains("x") && waited == 0);
        // from further on, past a wall
        Bare(); app.player.MoveTo(100, 12); Fill(app.grid, Mat.Rock, 150, 12, 170, 200); var d = Dummy(300); Load(Projectile.FarCast, b); Once(new Vector2(400, 28)); Until(100); Is("from afar " + Told(d), Told(d) == 3);
        Bare(); app.player.MoveTo(100, 12); Fill(app.grid, Mat.Rock, 130, 12, 150, 200); d = Dummy(190); Load(Projectile.LeapCast, Projectile.Orb); Once(new Vector2(110, 300)); Until(200); Is("on the dummy " + Told(d), Told(d) > 10);
        Bare(); app.player.MoveTo(100, 12); Fill(app.grid, Mat.Wood, 116, 26, 118, 30); int rock = app.grid.Count(Mat.Rock); Load(Projectile.Wall); Once(new Vector2(400, 31)); app.Step(); int built = app.grid.Count(Mat.Rock) - rock; Go(310); Is("wall " + built + ", " + (app.grid.Count(Mat.Rock) - rock) + " after", built > 200 && built < 256 && app.grid.Count(Mat.Rock) == rock && app.grid.Count(Mat.Wood) == 15);
        // he stands on the platform, and falls when it goes
        Bare(); app.player.MoveTo(100, 100); Load(Projectile.Platform); Once(new Vector2(app.player.X + 5, 0)); Go(60); float up = app.player.Y; Go(320); Is("stands at " + up + ", then " + app.player.Y, up > 60 && app.player.Y < 14);
        Add("each utility does its own", wrong.Count == 0, wrong.Count == 0 ? "blood for energy, back to the first, from afar, on the target, a wall and a platform" : "WRONG: " + string.Join("; ", wrong));
    }

    void Others()
    {
        var wrong = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); } Projectile b = Projectile.Bolt, orb = Projectile.Orb;
        var w = Load(Module.AddTrigger, Module.Faster, orb, Module.Harder, b); var o = new List<Thrown>(); w.Fire(o, new System.Random(1));
        Is("a trigger on an orb", o.Count == 1 && o[0].what.look == orb.look && o[0].speed == 2.5f && o[0].what.harm == orb.harm && o[0].then?.Count == 1 && o[0].then[0].what.harm == 13 && o[0].then[0].speed == 1); Is("its energy " + w.energy, w.energy == 1000 - 10 - 5 - 5);
        Is("with nothing after it", Leaves(Module.AddTrigger, b)[0].then == null); Is("with nothing at all", Leaves(Module.AddTrigger).Count == 0); Is("the table is as it was", orb.triggers == 0 && !orb.last);
        Is("a timer", Leaves(Module.AddTimer, orb, b)[0].what.timer == 20); Is("at the end", Leaves(Module.AddLast, orb, b)[0].what.last);
        // in the air, with nothing to strike: the trigger lets nothing go, the timer and the last one do
        int Carried(Part add) { Bare(); app.player.MoveTo(100, 200); Load(add, Projectile.Saw, Projectile.Sphere); Once(new Vector2(200, 400)); int most = 0; for (int i = 0; i < 45; i++) { app.Step(); most = Mathf.Max(most, app.shots.list.FindAll(s => s.kind.look == Projectile.Look.Ball).Count); } return most; }
        Is("in the air", Carried(Module.AddTrigger) == 0 && Carried(Module.AddTimer) == 1);
        Bare(); app.player.MoveTo(100, 200); Load(Module.AddLast, b, orb); Once(new Vector2(400, 300)); bool came = false; for (int i = 0; i < 80; i++) { app.Step(); came |= app.shots.list.Exists(s => s.kind == orb); } Is("when it dies out", came);
        Bare(); app.player.MoveTo(100, 12); var d = Dummy(200); Load(Module.AddTrigger, Projectile.Drill, b); Once(new Vector2(200, 28)); Until(100); Is("a laser that carries: " + Told(d), Told(d) == 3);      // (it ends short of the dummy)
        // whatever it is that carries, what it carries comes out
        foreach (var add in new[] { Module.AddTrigger, Module.AddTimer, Module.AddLast }) foreach (var p in Projectile.All)
        {
            if (add == Module.AddTrigger && !(p.Stays || p.eats > 0 || p.cuts > 0)) continue;
            Bare(); app.player.MoveTo(300, 200); app.limitless = true; app.immortal = true; var mark = new Projectile { name = "mark", slowest = .1f, fastest = .1f, life = 5 }; Load(add, p, mark); Once(new Vector2(500, 380)); bool out_ = app.shots.list.Exists(s => s.kind == mark); for (int i = 0; i < p.life + p.more + 5 && !out_; i++) { app.Step(); out_ = app.shots.list.Exists(s => s.kind == mark); } if (!out_) wrong.Add(add.name + " on " + p.name + " loses what it carries");
        }
        app.limitless = false;
        Is("twice", Leaves(Module.Two, b, Module.Twice, orb).Count == 3); w = Load(Module.Twice, b); w.Fire(new List<Thrown>(), new System.Random(1)); Is("twice costs", w.energy == 745);
        o = Leaves(Module.Halves, orb, b); Is("halves", o.Count == 2 && o.TrueForAll(t => Mathf.Abs(t.what.harm - 6.25f) < .01f && t.what.hole == 10)); Is("quarters", Leaves(Module.Quarters, b).Count == 4); Is("one on another " + Leaves(Module.Halves, Module.Quarters, b).Count, Leaves(Module.Halves, Module.Quarters, b).Count == 8);
        w = Load(Module.Halves, Projectile.Void); w.Fire(new List<Thrown>(), new System.Random(1)); Is("free, what is divided", w.energy == 965); var many = new Part[10]; for (int i = 0; i < 9; i++) many[i] = i % 2 == 0 ? (Part)Module.Quarters : Module.Twice; many[9] = b; Is("no more than so many", Leaves(many).Count <= 64);
        w = Load(Module.Quarters, Module.BloodMagic, b); w.energy = 100; w.Fire(new List<Thrown>(), new System.Random(1)); Is("blood taken for nothing", w.bled == 0); Is("wider than it may be", Leaves(Module.Bursting, Module.Bursting, Module.Bursting, Module.Bursting, orb)[0].what.hole == 45);
        Is("a trigger divided", Leaves(Module.Halves, Projectile.Trigger, orb).Count == 2);
        Add("those that change the next slot do it", wrong.Count == 0, wrong.Count == 0 ? "trigger, timer, at the end, twice, halves, quarters, one on another" : "WRONG: " + string.Join("; ", wrong));
    }

    void Passives()
    {
        var wrong = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); } var told = new List<string>();
        void With(Module m) { Bare(); app.player.MoveTo(300, 12); app.immortal = true; Load(Projectile.Bolt, m); app.target = new Vector2(400, 31); app.firing = false; app.bodies.harms.all.Clear(); }
        With(Module.Torch); Fill(app.grid, Mat.Wood, 316, 24, 330, 40); Go(120); int burnt = Burning(); With(Module.Focus); Fill(app.grid, Mat.Wood, 316, 24, 330, 40); Go(120); Is("torch " + burnt, burnt > 5 && Burning() == 0);
        With(Module.Torch); Go(200); Is("burnt by his torch", Told(app.player) == 0); With(Module.SparkTorch); Fill(app.grid, Mat.Metal, 316, 24, 330, 40); bool charged = false; for (int i = 0; i < 30; i++) { app.Step(); charged |= app.grid.charge[30 * app.grid.W + 320] != 0; } Is("electric torch", charged);
        float Blown(Module m, int x) { With(m); Go(260); app.grid.Detonate(x, 26, 40, Mat.Air, 0, Mat.Air); Go(4); return Told(app.player); }
        float bare = Blown(Module.Focus, 325), round = Blown(Module.Shield, 285), ahead = Blown(Module.FrontShield, 325), behind = Blown(Module.FrontShield, 285); Is("shield: " + bare + ", " + round + ", " + ahead + ", behind " + behind, bare > 10 && round == 0 && ahead == 0 && behind > 10);
        With(Module.Shield); Go(260); app.grid.Detonate(325, 26, 40, Mat.Air, 0, Mat.Air); Go(4); app.grid.Detonate(325, 26, 40, Mat.Air, 0, Mat.Air); Go(4); float second = Told(app.player); Go(300); app.bodies.harms.all.Clear(); app.grid.Detonate(325, 26, 40, Mat.Air, 0, Mat.Air); Go(4); Is("spent, " + second + ", and full again " + Told(app.player), second > 10 && Told(app.player) == 0);
        With(Module.Ghost); var d = Dummy(420); Go(200); float hit = Told(d); app.held = 1; app.arms[1] = null; Go(30); Until(60); app.bodies.harms.all.Clear(); Go(200); Is("ghost " + hit + ", put away " + Told(d), hit >= 9 && Told(d) == 0); app.held = 0;
        With(Module.Ghost); d = Dummy(420); Fill(app.grid, Mat.Rock, 380, 12, 385, 200); Go(120); Is("through a wall", Told(d) == 0 && app.shots.Count == 0);
        Add("the passive ones work in his hands, without firing", wrong.Count == 0, wrong.Count == 0 ? "torches, shields and the ghost" : "WRONG: " + string.Join("; ", wrong));
        for (int i = 0; i < 4; i++) app.arms[i] = new Weapon(WeaponType.All[i], new System.Random(i));
    }
}
