using System;
using System.Collections.Generic;
using Core;
using Engine;

// The checks of the dummy, the numbers of harm, every projectile, every module, and the catalogue
public partial class SelfTest
{
    void Projectiles() { Dummied(); Numbered(); Lasers(); EachModule(); Chains(); Catalogue(); app.limitless = false; if (app.armed) app.Arm(); app.firing = false; app.radius = 12; }

    Bodies.Body Dummy(float x, float y = 25.5f) { var b = app.bodies.Drop(new Vector2(x, y), Prop.Dummy); app.Step(); return b; }
    float Told(object who) { float sum = 0; foreach (var o in app.bodies.harms.all) if (o.who == who) sum += o.sum; return sum; }
    // his weapon, with just that in it and no spread, fires once at `goal` from where he stands
    Weapon Load(params Part[] parts)
    {
        var w = new Weapon(new WeaponType { name = "prueba", energy = (1000, 1000), charge = (60, 60), delay = (10, 10), recharge = (20, 20), slots = (parts.Length, parts.Length), spread = (-90, -90) }, new System.Random(3));
        for (int i = 0; i < parts.Length; i++) w.slots[i] = parts[i];
        if (!app.armed) app.Arm(); app.held = 0; app.arms[0] = w; return w;
    }
    void Once(Vector2 goal) { app.target = goal; app.firing = true; app.Step(); app.firing = false; }
    void Until(int most) { for (int i = 0; i < most && app.shots.Count > 0; i++) app.Step(); for (int i = 0; i < 6; i++) app.Step(); }

    void Dummied()
    {
        var wrong = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); }
        Bare(); var d = Dummy(300); var high = Dummy(400, 150); int whole = d.cells.Count; var at = d.physics.position; Is("whole at first " + whole + " of " + d.shape.Count, whole == d.shape.Count);
        app.DropBox(new Vector2(300, 90), Mat.Metal); for (int i = 0; i < 120; i++) app.Step(); Is("moved by what falls on it", (d.physics.position - at).magnitude < .001f && Mathf.Abs(high.physics.position.y - 15) < .001f);
        // fire, acid, lava, and a barrel's explosion beside it
        Fill(app.grid, Mat.Acid, 310, 12, 330, 40); Fill(app.grid, Mat.Lava, 270, 12, 290, 40); for (int i = 0; i < 240; i++) app.Step(); float burnt = Told(d); Is("not told of acid and lava", burnt > 50);
        app.grid.Detonate(320, 30, 75, Mat.Oil, 100, Mat.Fire); for (int i = 0; i < 60; i++) app.Step(); Is("not told of an explosion", Told(d) > burnt + 60);
        for (int i = 0; i < 300; i++) app.Step(); Is("broken: " + d.cells.Count + " of " + whole, app.bodies.list.Contains(d) && d.shape.Count == whole && (d.physics.position - at).magnitude < .001f);
        app.radius = 6; app.bodies.Cut(d.physics.position * 10, 6); Is("the eraser", !app.bodies.list.Contains(d) && app.bodies.list.Contains(high));
        // he walks into one, and one comes up where he stands: he is still there
        Bare(); app.player.MoveTo(200, 12); d = Dummy(230); for (int i = 0; i < 90; i++) app.Step(1); Is("he goes through it", app.player.Cx + Player.Wide <= 224);
        app.player.MoveTo(300, 12); d = app.Put(new Vector2(305, 25.5f), Prop.Dummy); for (int i = 0; i < 60; i++) app.Step(); for (int i = 0; i < 90; i++) app.Step(-1); for (int i = 0; i < 5; i++) app.Step(); Is("caught in it at " + app.player.Cx, app.player.Cx < 285 && d.cells.Count == d.shape.Count);
        Add("the dummy stays, whole, whatever is done to it", wrong.Count == 0, wrong.Count == 0 ? whole + " cells; fire, acid and an explosion told, the eraser takes it away" : "WRONG: " + string.Join(", ", wrong));
    }

    void Numbered()
    {
        Bare(); var d = Dummy(300); app.bodies.harms.all.Clear(); var seen = new List<string>();
        void Hit() { app.shots.Launch(app.grid, new Vector2(280, 25), Vector2.right, 0, Projectile.Bolt, 1); app.Step(); app.Step(); }
        Hit(); int one = app.bodies.harms.all.Count; float first = Told(d); for (int i = 0; i < 80; i++) app.Step(); Hit(); bool same = app.bodies.harms.all.Count == 1; float both = Told(d);
        for (int i = 0; i < 95; i++) app.Step(); Hit(); bool apart = app.bodies.harms.all.Count == 2; float last = app.bodies.harms.all[app.bodies.harms.all.Count - 1].sum; for (int i = 0; i < 140; i++) app.Step(); bool gone = app.bodies.harms.all.Count == 0;
        // the barrel's does not count what it loses by itself; his, though he be immortal
        Bare(); var keg = Stand(310); app.shots.Launch(app.grid, new Vector2(280, 22), Vector2.right, 0, Projectile.Bolt, 1); for (int i = 0; i < 30; i++) app.Step(); float barrel = Told(keg.barrel); var over = app.bodies.harms.all.Find(o => o.who == keg.barrel);
        app.player.MoveTo(100, 12); Fill(app.grid, Mat.Acid, 90, 12, 120, 30); app.immortal = true; for (int i = 0; i < 60; i++) app.Step(); float his = Told(app.player);
        // what hurts by the second comes to whole points, and all of it together is never less than it should be, nor a point more
        bool whole = true; foreach (int second in new[] { 1, 10, 15, 25, 35, 100, 400 }) { int owed = Cells.Rest, sum = 0; for (int i = 1; i <= 300; i++) { sum += Cells.Due(ref owed, second); whole &= sum == Mathf.CeilToInt(second * i / 60f - .0001f); } }
        Add("numbers of harm add up within a second and a half", one == 1 && first == 3 && same && both == 6 && apart && last == 3 && gone && barrel == 3 && over != null && Mathf.Abs(over.over.x - 310) < 3 && over.over.y > 28 && his >= 33 && his <= 38 && whole,
            "3, then " + both + " in the same number, then " + last + " in a new one; a barrel " + barrel + ", he in acid " + his.ToString("0"));
    }

    // (several copies share out what goes through all of them)
    static IEnumerable<Projectile> Mine(IEnumerable<Projectile> all) { int n = 0; foreach (var p in all) if (n++ % MaterialTest.share.of == MaterialTest.share.part) yield return p; }

    void Each()
    {
        var wrong = new List<string>(); var told = new List<string>();
        foreach (var p in Mine(Projectile.All))
        {
            int near = p.slowest == 0 || p.cuts > 0 ? 116 : p.waits ? 150 : p == Projectile.Void ? 170 : p == Projectile.Acid ? 200 : 180;      // each from where it gets to
            // at a dummy: it is hurt, and the projectile spent
            Bare(); app.player.MoveTo(100, 12); app.immortal = true; var d = Dummy(near + 10); Load(p); int steps = 0; Once(new Vector2(near + 10, p.waits ? 40 : 30)); int out_ = app.shots.Count;
            while (app.shots.Count > 0 && steps < 900) { app.Step(); steps++; } int spent = steps; float most = 0; for (int i = 0; i < 8; i++) { app.Step(); most = Mathf.Max(most, Told(d)); }
            var plain = p.of ?? p; bool grounds = p.act != Act.None || p.sprays || p.feels > 0 || p.back > 0 || p.rains == Mat.Acid || p.spills is Mat.Molecular or Mat.AcidVapour || plain == Projectile.LavaGlobe || plain == Projectile.PlasmaDisc;      // (these are looked at by Grounds)
            float expected = p.eats > 0 || p.blast > 0 ? 10 : p.every > 0 ? 0 : p.count * (p.harm + p.splash);
            if (!grounds && (most < expected * .5f || p.eats == 0 && p.blast == 0 && p != Projectile.Acid && p != Projectile.Fire && p.every == 0 && most > expected * 1.7f + 2)) wrong.Add(p.name + " hurts " + most + " not " + expected);
            if (spent > (p.life + p.more) * 1.05f + 3) wrong.Add(p.name + " lasts " + spent); if (p.slowest < 20 && p.life > 1 && out_ != p.count) wrong.Add(p.name + " leaves " + out_);
            // at a wall of wood, and at one of rock
            int Lost(Mat m)
            {
                Bare(); app.player.MoveTo(100, 40); Fill(app.grid, m, near + 4, 12, near + 60, 110); Fill(app.grid, m, 6, 12, near + 3, 18); Fill(app.grid, Mat.Metal, 80, 396, 130, 399); app.player.MoveTo(100, 19); int was = app.grid.Count(m); Load(p); Once(new Vector2(near + 10, 40)); app.player.MoveTo(100, 400); Until(900);      // (and out of the way: what comes back at him ends in him)
                for (int i = 0; i < (p == Projectile.Acid ? 400 : 20); i++) app.Step(); return was - app.grid.Count(m);
            }
            if (grounds) { told.Add(p.name + " " + most.ToString("0")); continue; }
            int wood = Lost(Mat.Wood), rock = Lost(Mat.Rock); bool digsWood = p.hole > 0 && p.digs >= 8 || p.blast > 0 || p.eats > 0 || p == Projectile.Acid || p.cuts > 0, digsRock = p.cuts > 0 || p.hole > 0 && p.digs >= 10 || p.blast >= 28 || p.eats > 0;
            if (p.every == 0 && digsWood != wood > (p.name == "Chorro de ácido" ? 20 : 8)) wrong.Add(p.name + " takes " + wood + " of wood"); if (digsRock ? rock < 8 : p.amount == 0 && p.blast == 0 && rock > 0) wrong.Add(p.name + " takes " + rock + " of rock");
            told.Add(p.name + " " + most.ToString("0") + "/" + wood + "/" + rock);
        }
        Add("each of the " + Projectile.All.Length + " projectiles does its own", wrong.Count == 0 && Projectile.All.Length >= 15, (wrong.Count > 0 ? "WRONG: " + string.Join(", ", wrong) + ". " : "") + "harm/wood/rock: " + string.Join(", ", told));
    }

    // a laser wipes out a clean strip of almost anything, and goes through what lives, which stays whole
    void Lasers()
    {
        var wrong = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); } var cut = new List<string>();
        void Fire(Vector2 from, Vector2 way, Projectile p = null) { app.shots.Launch(app.grid, from, way.normalized, 0, p ?? Projectile.Drill, 1); app.Step(); }
        for (int k = 1; k < Core.Material.All.Length; k++)
        {
            var m = (Mat)k; var kind = Core.Material.All[k].kind; if (m == Mat.Actor || kind == Kind.Energy || kind == Kind.Empty) continue;
            // a block as wide as the strip is long, in a mould of rock if it is loose. Looked at before anything has time to fall into the gap
            Bare(); var g = app.grid; Fill(g, m, 300, 40, 330, 90); bool loose = kind != Kind.Static; int was = g.Count(m), others = 0; var before = (byte[])g.mat.Clone();
            app.shots.Launch(g, new Vector2(290, 65.5f), Vector2.right, 0, Projectile.Drill, 1); app.shots.Step(g, app.bodies, app.exhaust);
            int rows = 0, ragged = 0; for (int y = 40; y <= 90; y++) { int gone = 0; for (int x = 300; x <= 330; x++) if (g.Get(x, y) == Mat.Air) gone++; if (gone == 31) rows++; else if (gone > 0) ragged++; }
            for (int i = 0; i < before.Length; i++) if (g.mat[i] != before[i] && g.mat[i] != (byte)Mat.Air) others++;
            bool holds = Core.Material.All[k].tough > Projectile.Drill.digs || Core.Material.All[k].mirror;
            if (holds ? rows + ragged > 0 : rows != 3 || ragged > 0 || others > 0 || was - g.Count(m) != 93) wrong.Add(m + " " + rows + " rows, " + ragged + " ragged, " + others + " turned into something else"); (holds ? cut : null)?.Add(m.ToString());
        }
        // aslant, the two edges are as straight
        Bare(); Fill(app.grid, Mat.Rock, 300, 40, 340, 90); Fire(new Vector2(296, 45), new Vector2(1, 1)); int far = 0, lines = 0; for (int y = 40; y <= 90; y++) for (int x = 300; x <= 328; x++) { float off = Mathf.Abs((x + .5f - 296) - (y + .5f - 45)) * .7071f; if (y < 77 && app.grid.Get(x, y) == Mat.Air != off <= Projectile.Drill.cuts) { if (off < 1.2f || off > 2) far++; } if (app.grid.Get(x, y) == Mat.Air) lines++; } Is("aslant " + far + " out of place, of " + lines, far == 0 && lines > 80);
        // objects: a crate in two, which fall apart, and a barrel, which spills
        Bare(); app.bodies.Drop(new Vector2(310, 22), Prop.Crate); for (int i = 0; i < 40; i++) app.Step(); Fire(new Vector2(290, 24), Vector2.right); int parts = app.bodies.list.Count, left = 0; foreach (var b in app.bodies.list) left += b.shape.Count; Is("a crate in " + parts + ", " + left, parts == 2 && left >= 320 && left <= 345 && app.grid.Count(Mat.Sand) == 0);
        Bare(); Fill(app.grid, Mat.Rock, 300, 12, 320, 14); var metal = app.bodies.Drop(new Vector2(310, 31), 20, 32, Mat.Metal); for (int i = 0; i < 40; i++) app.Step(); Fire(new Vector2(310, 60), Vector2.down); Is("a block of metal in " + app.bodies.list.Count, app.bodies.list.Count == 2);
        Bare(); Stand(310); Fire(new Vector2(290, 22), Vector2.right); var keg = Alive(); Is("a barrel in " + app.bodies.list.Count, app.bodies.list.Count == 2 && keg != null && keg.hurt && keg.life < 80);
        // through two that live, each hurt once and whole, and what is behind them is cut
        Bare(); var d = Dummy(305); var e = Dummy(320); Fill(app.grid, Mat.Wood, 328, 12, 333, 60); int wood = app.grid.Count(Mat.Wood), whole = d.cells.Count; Fire(new Vector2(295, 27.5f), Vector2.right); app.Step(); Is("dummies " + Told(d) + " " + Told(e) + " " + d.cells.Count, Told(d) == 10 && Told(e) == 10 && d.cells.Count == whole && e.cells.Count == whole && app.grid.Count(Mat.Wood) == wood - 18);
        Bare(); d = Dummy(310); Fill(app.grid, Mat.Wood, 320, 12, 325, 60); wood = app.grid.Count(Mat.Wood); var o = new List<Thrown>(); Load(Module.Pierce, Projectile.Drill).Fire(o, new System.Random(1)); Fire(new Vector2(295, 27.5f), Vector2.right, o[0].what); app.Step(); Is("through a dummy " + Told(d), Told(d) == 10 && app.grid.Count(Mat.Wood) == wood - 18 && d.cells.Count == d.shape.Count);
        Bare(); app.player.MoveTo(310, 12); app.immortal = false; float health = app.player.Health; Fire(new Vector2(295, 27), Vector2.right); Is("him", app.player.Health == health && His(app.grid, app.player) == Player.Wide * Player.Tall); app.immortal = true;
        // off a plate of silver aslant, which stays whole: it turns and cuts what is above
        Bare(); for (int k = 0; k < 30; k++) Fill(app.grid, Mat.Silver, 320 + k, 12 + k, 326 + k, 12 + k); Fill(app.grid, Mat.Wood, 322, 45, 350, 49); wood = app.grid.Count(Mat.Wood); int plate = app.grid.Count(Mat.Silver); Fire(new Vector2(318, 27.5f), Vector2.right); int through = wood - app.grid.Count(Mat.Wood); Is("off silver " + through + ", which loses " + (plate - app.grid.Count(Mat.Silver)), through > 10 && app.grid.Count(Mat.Silver) == plate);
        // off what it cannot cut, with bounces; and longer with speed
        Bare(); Fill(app.grid, Mat.Crystal, 330, 12, 340, 100); Fill(app.grid, Mat.Wood, 280, 70, 329, 72); wood = app.grid.Count(Mat.Wood); o.Clear(); Load(Module.Bounce, Module.Faster, Projectile.Drill).Fire(o, new System.Random(1)); app.shots.Launch(app.grid, new Vector2(300, 30), new Vector2(.7071f, .7071f), 0, o[0].what, o[0].speed); app.Step(); Is("bounced " + (wood - app.grid.Count(Mat.Wood)), wood - app.grid.Count(Mat.Wood) > 8 && app.grid.Count(Mat.Crystal) == 11 * 89);
        Add("a laser cuts clean through all but " + string.Join(", ", cut) + ", and through what lives", wrong.Count == 0 && cut.Count == 8 && cut.Contains("Sill"), wrong.Count == 0 ? "three rows of each material and nothing else; crate, metal and barrel in two; two dummies hurt and whole, and the wall behind them cut" : "WRONG: " + string.Join("; ", wrong));
    }

    void EachModule()
    {
        var wrong = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); }
        // fired level from him at a dummy further on, or somewhere else: how much it is hurt
        float At(Vector2 dummy, Vector2 goal, params Part[] parts) { Bare(); app.player.MoveTo(100, 12); var d = Dummy(dummy.x, dummy.y); Load(parts); Once(goal); Until(900); return Told(d); }
        var ahead = new Vector2(220, 25.5f); var middle = new Vector2(220, 27); var bolt = Projectile.Bolt;
        Is("plain", At(ahead, middle, bolt) == 3); Is("Harder", At(ahead, middle, Module.Harder, bolt) == 13); Is("Heavy", Mathf.Abs(At(new Vector2(170, 25.5f), new Vector2(170, 30), Module.Heavy, bolt) - 47) < .1f);
        // homing: aimed well over it, it misses; with it, it strikes. And the short one, only from nearer
        var over = new Vector2(220, 95); var wide = new Vector2(200, 60);
        Is("the plain one strikes by itself", At(ahead, over, bolt) == 0); Is("Homing", At(ahead, over, Module.Homing, bolt) == 3); Is("Homing behind him", At(new Vector2(60, 25.5f), new Vector2(150, 110), Module.Homing, Projectile.Orb) > 10); Is("Magnet", At(ahead, wide, bolt) == 0 && At(ahead, wide, Module.Magnet, bolt) == 3); Is("Magnet from afar", At(new Vector2(290, 25.5f), new Vector2(150, 140), Module.Magnet, bolt) == 0);
        // piercing: two in a row, each once
        (float, float) Two(params Part[] parts) { Bare(); app.player.MoveTo(100, 12); var a = Dummy(180); var b = Dummy(220); Load(parts); Once(new Vector2(200, 28)); Until(900); return (Told(a), Told(b)); }
        var plain = Two(Projectile.Sphere); var pierced = Two(Module.Pierce, Module.Heavy, Module.Faster, Module.Faster, bolt); Is("spent on the first " + plain, plain.Item1 > 0 && plain.Item2 == 0); Is("Pierce " + pierced, pierced.Item1 > 20 && pierced.Item1 == pierced.Item2); var weak = Two(Module.Pierce, bolt); Is("Pierce leaves something", weak.Item1 > 0 && weak.Item2 > 0);
        // on the state that goes out
        Thrown Out(params Part[] parts) { var w = Load(parts); var o = new List<Thrown>(); w.Fire(o, new System.Random(1)); return o[0]; }
        Is("Bounce", Out(Module.Bounce, bolt).what.bounces == 10 && Out(Module.Bounce, Projectile.Ball).what.bounces == 20); Is("Longer", Out(Module.Longer, bolt).what.life == 115); Is("Slower", Mathf.Abs(Out(Module.Slower, bolt).speed - .4f) < .01f); Is("the table is as it was", bolt.bounces == 0 && bolt.life == 40);
        int Bounced() { Bare(); app.player.MoveTo(100, 12); Fill(app.grid, Mat.Rock, 160, 12, 170, 120); Load(Module.Bounce, bolt); Once(new Vector2(165, 45)); int most = 0; for (int i = 0; i < 60; i++) { app.Step(); foreach (var s in app.shots.list) most = Mathf.Max(most, s.bounced); } return most; }
        int bounced = Bounced(); Is("bounces " + bounced, bounced >= 2);
        var quick = Load(Module.Quick, bolt); var bin = new List<Thrown>(); quick.Fire(bin, new System.Random(1)); Is("Quick " + quick.wait + " " + quick.reload, quick.wait == 3 && quick.reload == 0);
        var spread = new Weapon(new WeaponType { energy = (100, 100), slots = (2, 2), spread = (40, 40) }, new System.Random(1)); spread.slots[0] = Module.Focus; spread.slots[1] = bolt; bin.Clear(); spread.Fire(bin, new System.Random(4)); Is("Focus", bin[0].turn == 0);
        var giver = new Weapon(new WeaponType { energy = (100, 100), slots = (2, 2) }, new System.Random(1)); giver.slots[0] = Module.Giver; giver.slots[1] = bolt; giver.energy = 10; giver.Fire(bin, new System.Random(4)); Is("Giver " + giver.energy, giver.energy == 35);
        int Bite(params Part[] parts) { Bare(); app.player.MoveTo(100, 12); Fill(app.grid, Mat.Wood, 180, 12, 260, 110); int was = app.grid.Count(Mat.Wood); Load(parts); Once(new Vector2(200, 50)); Until(300); return was - app.grid.Count(Mat.Wood); }
        int small = Bite(bolt), large = Bite(Module.Bursting, bolt); Is("Bursting " + small + " to " + large, small < 40 && large > 200);
        int Left(Mat m, Part module) { Bare(); app.player.MoveTo(100, 12); Load(module, bolt); app.target = new Vector2(300, 60); app.firing = true; int most = 0; for (int i = 0; i < 12; i++) { app.Step(); app.firing = false; most = Mathf.Max(most, app.grid.Count(m)); } return most; }
        int fire = Left(Mat.Fire, Module.Burning), acid = Left(Mat.Acid, Module.Dripping); Is("Burning " + fire, fire > 15); Is("Dripping " + acid, acid > 15);
        foreach (var (m, n) in new[] { (Module.Two, 2), (Module.Three, 3), (Module.Four, 4) }) { Load(m, bolt, bolt, bolt, bolt); Bare(); app.player.MoveTo(100, 12); Once(new Vector2(300, 60)); Is(m.name + " " + app.shots.Count, app.shots.Count == n); }
        int many = Array.FindAll(Module.All, m => m.draws == 1).Length;
        Add("each of the " + many + " modules does its own, and the three of many shots", wrong.Count == 0 && many >= 10, wrong.Count == 0 ? "homing, piercing, bouncing, harm, trails, energy, pace" : "WRONG: " + string.Join(", ", wrong));
    }

    void Chains()
    {
        var wrong = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); }
        Bare(); app.player.MoveTo(100, 12); var d = Dummy(220); var w = Load(Projectile.Trigger, Projectile.Orb); Once(new Vector2(220, 27)); float paid = 1000 - w.energy; int alone = app.shots.Count; Until(300); Is("a trigger and an orb: " + Told(d), alone == 1 && Told(d) == 20 && paid == 40);
        Bare(); app.player.MoveTo(100, 12); d = Dummy(220); Load(Projectile.Trigger, Projectile.Trigger, Projectile.Trigger, Module.Three, Projectile.Bolt, Projectile.Bolt, Projectile.Bolt); Once(new Vector2(220, 27)); Until(300); Is("three triggers and three bolts: " + Told(d), Told(d) == 18);
        // the modules before a trigger are its own, those after it, of what it carries
        var o = new List<Thrown>(); Load(Module.Faster, Projectile.Trigger, Module.Harder, Projectile.Bolt).Fire(o, new System.Random(1)); Is("each its own modules", o.Count == 1 && o[0].speed == 2.5f && o[0].what.harm == 3 && o[0].then.Count == 1 && o[0].then[0].speed == 1 && o[0].then[0].what.harm == 13);
        w = Load(Projectile.Trigger, Projectile.Bomb); w.Fire(new List<Thrown>(), new System.Random(1)); Is("what it carries does not make him wait: " + w.wait, w.wait == 13);
        // the timer, in the air
        Bare(); app.player.MoveTo(100, 12); Load(Projectile.Timed, Module.Three, Projectile.Ball, Projectile.Ball, Projectile.Ball); Once(new Vector2(500, 200)); int most = 0; for (int i = 0; i < 14; i++) { app.Step(); most = Mathf.Max(most, app.shots.Count); } Is("the timer " + most, most == 4);
        // a trigger at the end goes round to the first; and by itself it is only a bolt
        o.Clear(); w = Load(Projectile.Bolt, Projectile.Trigger); w.Fire(o, new System.Random(1)); w.wait = 0; o.Clear(); w.Fire(o, new System.Random(1)); Is("round to the first", o.Count == 1 && o[0].then.Count == 1 && w.next == 0); o.Clear(); Load(Projectile.Trigger).Fire(o, new System.Random(1)); Is("a trigger alone", o.Count == 1 && o[0].then.Count == 0);
        Add("triggers let go what they carry, one after another", wrong.Count == 0, wrong.Count == 0 ? "on striking, by time, three in a row, each with its own modules" : "WRONG: " + string.Join(", ", wrong));
    }

    // every module with every projectile: something goes out, and it ends
    void Together()
    {
        var wrong = new List<string>(); int tried = 0;
        app.limitless = true;
        foreach (var p in Mine(Projectile.All))
        {
            Bare(); app.player.MoveTo(100, 12); app.immortal = true; Dummy(200); Dummy(170, 90); Fill(app.grid, Mat.Wood, 260, 12, 275, 140); Fill(app.grid, Mat.Rock, 60, 12, 66, 140); app.bodies.Drop(new Vector2(230, 22), Prop.Crate);
            foreach (var m in Module.All)
            {
                if (m.sort == Sort.Passive) continue;
                if (p.look == Projectile.Look.Drop) for (int i = 0; i < app.grid.mat.Length; i++) if (app.grid.mat[i] == (byte)p.spills) app.grid.Set(i % App.W, i / App.W, Mat.Air);      // what the ones before have poured would stand in his way
                Load(m, p, p, p, p); app.target = new Vector2(180, 40); if (p.act == Act.Fills) for (int y = 12; y < 200; y++) for (int x = 67; x < 259; x++) if (app.grid.Get(x, y) == p.fills) app.grid.Set(x, y, Mat.Air); app.shots = new Shots(); app.player.stains.Clear(); app.firing = true; int most = 0;
                for (int i = 0; i < 10; i++) { app.Step(); most = Mathf.Max(most, app.shots.Count); if (i == 5 || i == 9) app.Draw(); }
                app.firing = false; tried++; if (most == 0 && p.look != Projectile.Look.Beam && p.life > 3 && !m.again) wrong.Add(m.name + " + " + p.name);
            }
        }
        app.limitless = false; app.shots = new Shots();
        Add("every module goes with every projectile", wrong.Count == 0, tried + " pairs" + (wrong.Count > 0 ? ". WRONG: " + string.Join(", ", wrong) : ""));
    }

    // many at once, without holding up the game: what turns, bounces and burns, and then what comes apart, draws all to it and melts. By itself, as it is timed
    void Crowd()
    {
        var wrong = new List<string>(); double worst = 0; string slow = ""; app.limitless = true;
        foreach (var p in Mine(Projectile.All)) foreach (bool late in new[] { false, true })
        {
            Bare(); app.player.MoveTo(100, 12); app.immortal = true; Dummy(200); Dummy(170, 90); Fill(app.grid, Mat.Wood, 260, 12, 275, 140); Fill(app.grid, Mat.Rock, 60, 12, 66, 140); app.bodies.Drop(new Vector2(230, 22), Prop.Crate); app.target = new Vector2(180, 40);
            app.shots = new Shots(); if (late) Load(Module.Four, Module.Splinter, Module.Implode, Module.MeltHit, Module.Longer, p, p, p, p); else Load(Module.Four, Module.Homing, Module.Bounce, Module.Longer, Module.Burning, p, p, p, p); app.firing = true; var clock = System.Diagnostics.Stopwatch.StartNew(); int n = 0;
            for (int i = 0; i < 60; i++) { clock.Restart(); app.Step(); double ms = clock.Elapsed.TotalMilliseconds; if (ms > 34) n++; if (ms > worst) { worst = ms; slow = p.name; } } app.firing = false; if (n > 6) wrong.Add(p.name + (late ? " in pieces" : "") + " slow in " + n + " steps");
        }
        app.limitless = false; app.shots = new Shots();
        Add("many at once do not hold up the game", wrong.Count == 0, "the slowest step " + worst.ToString("0") + " ms, with " + slow + (wrong.Count > 0 ? ". WRONG: " + string.Join(", ", wrong) : ""));
    }

    void Catalogue()
    {
        var wrong = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); }
        Bare(); if (!app.armed) app.Arm(); app.menu.open = true; var menu = app.menu; var pack = app.pack; Array.Clear(pack.bag, 0, 16); Array.Clear(pack.items, 0, 4); void Click(Vector2 at) { menu.Press(at); menu.Release(at); } void Drag(Vector2 from, Vector2 to) { menu.Press(from); menu.Release(to); }
        int k = 0; foreach (var part in Part.All) { Click(menu.Middle(menu.On(part))); Is(part.name, pack.bag[k % 16] == part); if (++k % 16 == 0) Array.Clear(pack.bag, 0, 16); if (Icons.Of(part) == null) wrong.Add("no picture of " + part.name); }
        Click(menu.Middle(menu.On(Item.Rock))); Is("the rock", pack.items[0] == Item.Rock);
        for (int i = 0; i < 4; i++) pack.arms[i] = null; foreach (var t in WeaponType.All) Click(menu.Middle(menu.On(t))); Is("four weapons, and no more", pack.arms[3]?.type == WeaponType.All[3] && pack.arms[0].type == WeaponType.All[0]);
        Drag(menu.Middle(menu.On(WeaponType.All[5])), menu.Middle(new Spot(Place.Arm, 1))); Is("a weapon over another", pack.arms[1].type == WeaponType.All[5]); var second = pack.arms[1]; Drag(menu.Middle(menu.On(WeaponType.All[5])), menu.Middle(new Spot(Place.Arm, 2))); Is("each its own", pack.arms[2] != second && pack.arms[2].slots != second.slots);
        Drag(menu.Middle(menu.On(Module.Homing)), menu.Middle(new Spot(Place.Slot, 0, 1))); Is("into a slot", second.slots[0] == Module.Homing); Drag(menu.Middle(menu.On(Item.Rock)), menu.Middle(new Spot(Place.Slot, 1, 1))); Is("a rock into a slot", second.slots[1] is Projectile); Drag(menu.Middle(new Spot(Place.Slot, 0, 1)), menu.Middle(menu.On(Module.Two))); Is("back on the shelf", second.slots[0] == Module.Homing);
        menu.Empty(menu.Middle(new Spot(Place.Slot, 0, 1))); Is("taken out", second.slots[0] == null); menu.Empty(menu.Middle(menu.On(Module.Two))); Click(menu.Middle(menu.On(Module.Two)));
        app.held = 1; Click(menu.Middle("Vaciar arma en mano")); Is("the weapon emptied", Array.TrueForAll(second.slots, s => s == null)); Click(menu.Middle("Vaciar mochila")); Is("the backpack emptied", Array.TrueForAll(pack.bag, s => s == null));
        Click(menu.Middle("Energía infinita")); Is("without end", app.limitless); app.held = 0; pack.arms[0] = new Weapon(WeaponType.Starter, new System.Random(1)); pack.arms[0].slots[0] = Module.Pierce; app.target = new Vector2(500, 200); app.player.MoveTo(100, 12); app.menu.open = false; Once(app.target); Is("fires what costs more than it holds", app.shots.Count == 1 && pack.arms[0].energy <= pack.arms[0].most); app.limitless = false;
        // nothing of it lies over anything else, nor outside the window
        menu.open = true; for (menu.page = Menu.Pages.Length - 1; menu.page >= 0; menu.page--) { var all = new List<Rect>(); foreach (var (_, r) in menu.Spots()) { foreach (var q in all) if (q.Overlaps(r)) { wrong.Add("one over another at " + r); break; } all.Add(r); if (r.xMax > 1920) wrong.Add("outside at " + r); } } menu.page = 0; menu.open = false;
        for (int i = 0; i < 4; i++) pack.arms[i] = new Weapon(WeaponType.All[i], new System.Random(i)); Array.Clear(pack.items, 0, 4); app.held = 0;
        Add("the catalogue gives all there is", wrong.Count == 0, wrong.Count == 0 ? Part.All.Length + " parts, " + WeaponType.All.Length + " weapons and the rock, by click and by dragging" : "WRONG: " + string.Join(", ", wrong));
    }
}
