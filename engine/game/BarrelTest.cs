using System;
using System.Collections.Generic;
using Core;
using Engine;

// The checks of the barrels, each on its own: what hurts them, what they do as they lose their life, and how they go off.
public partial class SelfTest
{
    void Barrels()
    {
        Knocks();
        Life();
        Doused();
        Harmed();
        CutUp();
        Thrown();
        Chained();
        BlastCost();
        Kinds();
        ColdBlast();
        LifeShown();
        Pushed();
        Thirty();
        app.radius = 12;
    }

    void Bare() { app.Reset(); app.bodies.Clear(); app.clean = App.Clean.All; app.Wipe(); app.clean = App.Clean.Objects; app.player.MoveTo(820, 12); }
    Bodies.Body Stand(float x, float y = 21.2f) { var b = app.bodies.Drop(new Vector2(x, y), Prop.Barrel); for (int i = 0; i < 40; i++) app.Step(); return b; }
    // a touch of something at its left side, for one step
    void Touch(Bodies.Body b, Mat m, int up = 10) { app.grid.Set(b.x0 - 1, b.y0 + up, m); app.Step(); if (app.grid.Get(b.x0 - 1, b.y0 + up) == m) app.grid.Set(b.x0 - 1, b.y0 + up, Mat.Air); }
    // of all that are there, the one that still has its life
    Bodies.Barrel Alive() => app.bodies.list.Find(b => b.barrel != null)?.barrel;

    void Knocks()
    {
        Bare();
        var fallen = app.bodies.Drop(new Vector2(200, 150), Prop.Barrel);
        var shoved = Stand(400);
        app.bodies.Drop(new Vector2(400, 47 + 60), 32, 32);
        fallen.physics.linearVelocity = new Vector2(6, 0);
        for (int i = 0; i < 600; i++) app.Step();
        Add("ordinary knocks and falls do nothing to a barrel", fallen.barrel.life == 100 && shoved.barrel.life == 100 && !fallen.barrel.hurt && app.grid.Count(Mat.Oil) == 0, "life " + fallen.barrel.life + " after a fall of 130 cells, " + shoved.barrel.life + " with a crate of 32 dropped on it from 60");
    }

    // one touch, of vapour so that the oil does not catch: it leaks from that side at once, smokes from the half on, throws sparks at the end, and stops at none
    void Life()
    {
        Bare();
        var one = Stand(300);
        int side = one.x0;
        Touch(one, Mat.AcidVapour);
        for (int i = 0; i < app.grid.mat.Length; i++) if (app.grid.mat[i] == (byte)Mat.AcidVapour || app.grid.mat[i] == (byte)Mat.Acid) app.grid.Set(i % App.W, i / App.W, Mat.Air);
        one = app.bodies.list.Find(b => b.barrel != null);
        var its = one.barrel;
        float after = its.life;
        int steps = 0, soon = 0, early = 0, late = 0;
        bool wrong = false;
        float leftmost = 999;
        int highest = 0;
        bool marked = one.cells.Exists(c => app.grid.shade[c.y * App.W + c.x] == Prop.Soot);
        while (its.life > 0 && steps < 900)
        {
            app.Step();
            steps++;
            int smoke = app.grid.Count(Mat.Smoke);
            if (its.life > 50) early = Mathf.Max(early, smoke);
            else late = Mathf.Max(late, smoke);
            wrong |= its.Sparking != (its.life <= 10);
            if (steps < 60) for (int x = side - 60; x < side; x++) for (int y = 12; y < 120; y++) if (app.grid.Get(x, y) == Mat.Oil) highest = Mathf.Max(highest, y - 22);
            if (steps == 60) { soon = app.grid.Count(Mat.Oil); for (int x = 200; x < 400; x++) for (int y = 12; y < 60; y++) if (app.grid.Get(x, y) == Mat.Oil) leftmost = Mathf.Min(leftmost, x); }
        }
        int oil = app.grid.Count(Mat.Oil), wait = 0, alight = 0;
        while (app.bodies.list.Count > 0 && wait < 60) { app.Step(); wait++; } bool burst = app.grid.blasts.Exists(b => b.force == 1);
        for (int i = 0; i < 20; i++) { app.Step(); alight = Mathf.Max(alight, MaterialTest.Burning(app.grid)); }
        Add("a touch is enough: it leaks, smokes, throws sparks and goes off", after > 97 && steps > 560 && steps < 620 && soon > 20 && leftmost < side - 35 && highest >= 8 && highest <= 18 && early == 0 && late > 2 && late < 40 && !wrong && marked && Mathf.Abs(oil + its.left - Prop.Barrel.full) < 1 && burst && wait <= 13 && alight > 60,
            "life " + after.ToString("0.0") + " after the touch, none " + (steps / 60f).ToString("0.0") + " s later; oil: " + soon + " cells in the first second, " + highest + " over the hole and as far as " + (side - leftmost) + " from it, " + oil + " in all and " + its.left + " still inside; smoke " + early + " before the half and up to " + late + " after; sparks " + (wrong ? "AT THE WRONG TIME" : "only in the last tenth") + (marked ? "" : "; NO MARK") + "; it went off " + wait + " steps later, " + alight + " cells of oil alight");
    }

    // water saves it, but not when it is nearly gone; and it can be hurt again
    void Doused()
    {
        Bare();
        Fill(app.grid, Mat.Rock, 250, 12, 254, 70);
        Fill(app.grid, Mat.Rock, 346, 12, 350, 70);
        Fill(app.grid, Mat.Water, 255, 12, 345, 60);
        var saved = Stand(280).barrel;
        saved.life = 60;
        saved.hurt = true;
        for (int i = 0; i < 300; i++) app.Step();
        bool safe = saved.life > 59 && !saved.hurt;
        Touch(app.bodies.list[0], Mat.Lava);
        bool again = saved.life < 60;
        app.bodies.Clear();
        var gone = Stand(320);
        gone.barrel.life = 25;
        gone.barrel.hurt = true;
        for (int i = 0; i < 200; i++) app.Step();
        float dead = app.bodies.list.Count;
        Bare();
        var dry = Stand(300);
        Touch(dry, Mat.Fire);
        app.radius = 12;
        for (int i = 0; i < 120; i++) { app.Paint(new Vector2(300, 60), Mat.Water, .35f); app.Step(); } bool poured = !dry.barrel.hurt;
        app.radius = 6;
        Add("water saves a barrel with 30% or more of its life", safe && dead == 0 && again && poured, "at 60%: " + saved.life.ToString("0") + (safe ? ", saved" : ", NOT SAVED") + "; at 25%: " + (dead == 0 ? "it goes off under water" : "NOTHING") + "; hurt again, " + (again ? "it goes on" : "NOTHING") + "; with water poured on it, " + (poured ? "saved at " + dry.barrel.life.ToString("0") : "NOT SAVED"));
    }

    // everything that hurts him hurts it, and nothing else does
    void Harmed()
    {
        var harms = new List<string>();
        bool all = true;
        foreach (var m in new[] { Mat.Fire, Mat.Lava, Mat.Molten, Mat.MoltenGlass, Mat.Acid, Mat.Molecular, Mat.AcidVapour, Mat.Spark, Mat.Water, Mat.Oil, Mat.Sand, Mat.Smoke, Mat.Steam, Mat.Frost, Mat.Mercury, Mat.Cement, Mat.Magnet })
        {
            Bare();
            var b = Stand(300);
            for (int k = 0; k < 3; k++) for (int up = 3; up < 15; up++) if (k == 0) app.grid.Set(b.x0 - 1, b.y0 + up, m);
            app.Step();
            
            bool bad = m == Mat.Fire || m == Mat.Lava || m == Mat.Molten || m == Mat.MoltenGlass || m == Mat.Acid || m == Mat.Molecular || m == Mat.AcidVapour || m == Mat.Spark;
            var now = Alive();
            if (now == null || now.hurt != bad) { all = false; harms.Add(m + (bad ? " DOES NOTHING" : " HURTS IT")); } else if (bad) harms.Add(m + " " + now.life.ToString("0.0"));
        }
        Bare();
        var near = Stand(300).barrel;
        var far = Stand(500).barrel;
        Fill(app.grid, Mat.Gunpowder, 312, 12, 317, 14);
        app.grid.Ignite(312, 14);
        for (int i = 0; i < 30; i++) app.Step();
        bool blown = near.hurt && !far.hurt;
        Add("what hurts the player hurts a barrel", all && blown, string.Join(", ", harms) + "; gunpowder near it, " + near.life.ToString("0") + ", and far away " + far.life.ToString("0"));
    }

    // cut: a hole hurts it and leaks; in two, the larger piece keeps the life and the other is scrap
    void CutUp()
    {
        Bare();
        Stand(300);
        app.bodies.Cut(new Vector2(304, 21), 1.5f);
        app.Step();
        var holed = Alive();
        float bored = holed.life;
        bool leaks = holed.holes.Count == 1;
        for (int i = 0; i < 40; i++) app.Step();
        int spilt = app.grid.Count(Mat.Oil);
        Bare();
        Stand(300);
        for (int x = 288; x <= 312; x += 1) app.bodies.Cut(new Vector2(x, 22.5f), .3f);
        app.Step();
        int pieces = app.bodies.list.Count, living = app.bodies.list.FindAll(b => b.barrel != null).Count;
        bool larger = app.bodies.list.TrueForAll(b => b.barrel == null || b.shape.Count > 90);
        Add("a cut barrel leaks, and only one piece keeps its life", bored < 97 && bored > 60 && leaks && spilt > 8 && pieces == 2 && living == 1 && larger, "a hole: life " + bored.ToString("0") + ", " + spilt + " cells of oil out; in two: " + pieces + " pieces, " + living + " alive");
    }

    // it throws him and hurts him, less behind a wall and further off; it throws objects; and one sets off the next, but not one far away
    void Thrown()
    {
        (float health, float speed) Hit(int away, bool wall) { Bare(); var b = Stand(300); app.immortal = false; app.player.MoveTo(300 + away, 12); if (wall) Fill(app.grid, Mat.Metal, 316, 12, 336, 200); b.barrel.life = 1; b.barrel.hurt = true; float fast = 0; int past = 0; for (int i = 0; i < 40 && !app.player.Dead; i++) { app.Step(); fast = Mathf.Max(fast, Mathf.Abs(app.player.Vx)); if (app.bodies.list.Count == 0 && ++past > 2) break; } float left = app.player.Dead ? 0 : app.player.Health; app.immortal = true; return (left, fast); }
        var close = Hit(12, false);
        var mid = Hit(48, false);
        var off = Hit(116, false);
        var behind = Hit(40, true);
        Bare();
        var bomb = Stand(300);
        var box = app.bodies.Drop(new Vector2(384, 24), Prop.Crate);
        var heavy2 = app.bodies.Drop(new Vector2(248, 36), 48, 48, Mat.Metal);
        for (int i = 0; i < 40; i++) app.Step();
        bomb.barrel.life = 1;
        bomb.barrel.hurt = true;
        float thrown = 0;
        for (int i = 0; i < 60; i++) { app.Step(); foreach (var b in app.bodies.list) if (b == box) thrown = Mathf.Max(thrown, b.physics.linearVelocity.magnitude); }
        Add("an explosion hurts and throws him, and throws objects", close.health < 30 && mid.health > close.health && mid.health > 50 && mid.health < 75 && off.health >= 98 && behind.health == 100 && close.speed > 1 && thrown > 3 && box.shape.Count == 400 && app.bodies.list.Contains(box) && Mathf.Abs(heavy2.physics.position.x * 10 - 248) < 8, "beside it, health " + close.health.ToString("0") + "; at 48 cells " + mid.health.ToString("0") + "; at 116, " + off.health.ToString("0") + "; behind a wall " + behind.health.ToString("0") + "; a crate at 84 cells thrown whole at " + thrown.ToString("0.0") + " m/s; a great block of metal moved " + (heavy2.physics.position.x * 10 - 248).ToString("0"));
    }

    // the wave: it gets further than what is broken, and later the further; it throws him, who acts, what lies dead, objects, what is in the air and what is loose; nothing behind a wall; and hurts nobody
    void Waved()
    {
        var wrong = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); } void Set() { Bare(); app.shots = new Shots(); app.waves.Clear(); app.hunted = false; app.immortal = false; app.player.MoveTo(430, 12); for (int i = 0; i < 20; i++) app.Step(); }
        (float, int) He(int away, bool wall) { Set(); app.player.MoveTo(300 + away, 12); if (wall) Fill(app.grid, Mat.Metal, 382, 12, 394, 300); for (int i = 0; i < 5; i++) app.Step(); float x = app.player.X; int was = app.player.Health, first = -1; app.grid.Detonate(300, 20, 75, Mat.Air, 0, Mat.Air); for (int i = 0; i < 40; i++) { app.Step(); if (first < 0 && Mathf.Abs(app.player.X - x) > .5f) first = i; } Is("hurt " + away + " cells off", app.player.Health == was); return (app.player.X - x, first); }
        var (near, soon) = He(95, false); var (far, late) = He(150, false); var (none, _) = He(200, false); var (shut, _) = He(110, true); Is("he goes " + near + ", " + far + ", " + none + ", and " + shut + " behind a wall; at " + soon + " and " + late, near > 12 && far > 1 && far < near && Mathf.Abs(none) < 1 && Mathf.Abs(shut) < 1 && late > soon);
        Set(); var box = app.bodies.Drop(new Vector2(395, 24), Prop.Crate); var foe = app.actors.Add(ActorType.Of("infectado"), new Vector2(205, 13)); for (int i = 0; i < 30; i++) app.Step(); float bx = box.physics.position.x * 10, fx = foe.x; float life = foe.life; app.shots.Launch(app.grid, new Vector2(300, 140), new Vector2(0, 1), 0, Projectile.Bomb, .01f); var shot = app.shots.list[^1]; app.Step(); app.grid.Detonate(300, 30, 75, Mat.Air, 0, Mat.Air); float up = 0; for (int i = 0; i < 30; i++) { app.Step(); up = Mathf.Max(up, shot.at.y); }
        Is("a crate goes " + (box.physics.position.x * 10 - bx), box.physics.position.x * 10 - bx > 6); Is("one of them " + (foe.x - fx) + ", hurt " + (life - foe.life), foe.x - fx < -8 && foe.life == life); Is("what is in the air, up to " + up, up > 138.5f);
        Set(); Fill(app.grid, Mat.Sand, 390, 12, 440, 16); for (int i = 0; i < 20; i++) app.Step(); int High() { int n = 0; for (int y = 20; y < 90; y++) for (int x = 380; x < 480; x++) if (app.grid.Get(x, y) == Mat.Sand) n++; return n; } app.player.MoveTo(700, 12); int sand = app.grid.Count(Mat.Sand), flies = 0; app.grid.Detonate(300, 20, 75, Mat.Air, 0, Mat.Air); for (int i = 0; i < 25; i++) { app.Step(); flies = Mathf.Max(flies, High()); } Is("sand flies " + flies, flies > 1); Is("sand lost", app.grid.Count(Mat.Sand) == sand);
        // the sparks: many, gone in a moment, and never in the way of the game
        Set(); app.grid.Detonate(300, 60, 75, Mat.Air, 0, Mat.Fire); int most = 0; for (int i = 0; i < 4; i++) { app.Step(); most = Mathf.Max(most, app.blaze.Count); } for (int i = 0; i < 90; i++) app.Step(); Is(most + " sparks, " + app.blaze.Count + " left", most > 5000 && app.blaze.Count == 0 && app.waves.Count == 0);
        double worst = 0; var clock = new System.Diagnostics.Stopwatch(); for (int k = 0; k < 8; k++) app.grid.Detonate(150 + k * 80, 200, 75, Mat.Air, 0, Mat.Fire); for (int i = 0; i < 40; i++) { clock.Restart(); app.Step(); app.Draw(); worst = Math.Max(worst, clock.Elapsed.TotalMilliseconds); } Is("eight at once take " + worst + " ms", worst < 130);
        app.immortal = true; app.hunted = true; Bare(); Add("the wave of an explosion throws all it gets to, further than it breaks, and hurts nobody", wrong.Count == 0, wrong.Count == 0 ? "he goes " + near.ToString("0") + " cells at 95 and " + far.ToString("0") + " at 150; " + most + " sparks; eight large ones at once, the slowest step " + worst.ToString("0") + " ms with its picture" : "WRONG: " + string.Join("; ", wrong));
    }

    void Chained()
    {
        Bare();
        var row = new List<Bodies.Body>();
        for (int i = 0; i < 6; i++) row.Add(app.bodies.Drop(new Vector2(200 + 22 * i, 21.2f), Prop.Barrel));
        var lone = Stand(600);
        row[0].barrel.life = 1;
        row[0].barrel.hurt = true;
        int chain = 0, bursts = 0;
        while (app.bodies.list.Count > 1 && chain < 600) { app.Step(); chain++; bursts += app.grid.blasts.FindAll(b => b.force == 1).Count; } for (int i = 0; i < 3; i++) { app.Step(); bursts += app.grid.blasts.FindAll(b => b.force == 1).Count; }
        Add("one barrel sets off the next", app.bodies.list.Count == 1 && lone.barrel.life >= 90 && bursts == 6 && chain > 20 && chain < 600, "six in a row gone in " + (chain / 60f).ToString("0.0") + " s with " + bursts + " explosions; the one far away at " + lone.barrel.life);
    }

    // how long the step of an explosion takes, and those after it
    void BlastCost()
    {
        Bare();
        app.Reset();
        for (int i = 0; i < 60; i++) app.Step();
        app.bodies.list.Find(b => b.barrel != null).barrel.life = 1;
        app.bodies.list.Find(b => b.barrel != null).barrel.hurt = true;
        double longest = 0, usual = 0;
        var watch = new System.Diagnostics.Stopwatch();
        for (int i = 0; i < 90; i++) { watch.Restart(); app.Step(); double took = watch.Elapsed.TotalMilliseconds; longest = Math.Max(longest, took); usual += took / 90; }
        Add("an explosion does not stop the game", longest < 30 && usual < 10, usual.ToString("0.0") + " ms a step, the slowest " + longest.ToString("0.0"));
    }

    // each kind: what it holds does not hurt it, so it lasts ten seconds; then that comes out, with its energy. And its pace is told
    void Kinds()
    {
        var kinds = new List<string>();
        bool each = true;
        foreach (var kind in new[] { Prop.Barrel, Prop.Cold, Prop.Acid })
        {
            Bare();
            var b = app.bodies.Drop(new Vector2(300, 21.2f), kind);
            for (int i = 0; i < 40; i++) app.Step();
            var it = b.barrel;
            it.hurt = true;
            it.holes.Add((.5f, 9, -1, 0));
            int lasts = 0, fire = 0, energy = 0, free = 0;
            float pace = 0;
            while (it.life > 0 && lasts < 900) { app.Step(); lasts++; if (lasts == 200) pace = it.pace; }
            int before = app.grid.Count(kind.holds);
            while (app.bodies.list.Exists(x => x.barrel != null) && lasts < 1000) { app.Step(); lasts++; }
            for (int i = 0; i < 12; i++) { app.Step(); free = Mathf.Max(free, app.grid.Count(kind.holds)); energy = Mathf.Max(energy, app.grid.Count(kind.energy)); fire = Mathf.Max(fire, app.grid.Count(Mat.Fire) + MaterialTest.Burning(app.grid)); }
            bool good = lasts > 560 && lasts < 625 && Mathf.Abs(pace - 10) < 1 && energy > 80 && free > before + 60 && (kind == Prop.Cold ? fire == 0 : kind == Prop.Acid || fire > 0);
            each &= good;
            kinds.Add((good ? "" : "WRONG ") + kind.name + ": " + (lasts / 60f).ToString("0.0") + " s at " + pace.ToString("0.0") + " a second, " + before + " cells of what it holds leaked and " + free + " after, " + energy + " of its energy, " + fire + " of fire");
        }
        Add("each kind of barrel lasts alike and frees its own", each, string.Join("; ", kinds));
    }

    void ColdBlast()
    {
        Bare();
        Fill(app.grid, Mat.Rock, 250, 12, 254, 60);
        Fill(app.grid, Mat.Rock, 396, 12, 400, 60);
        Fill(app.grid, Mat.Water, 255, 12, 395, 40);
        var ice = Stand(325);
        app.bodies.Clear();
        var frozen = app.bodies.Drop(new Vector2(325, 21.2f), Prop.Cold);
        frozen.barrel.life = 1;
        frozen.barrel.hurt = true;
        for (int i = 0; i < 90; i++) app.Step();
        int icy = app.grid.Count(Mat.Ice), wet = app.grid.Count(Mat.Water);
        Add("a cold explosion freezes the water around it", icy > 500 && app.bodies.list.Count == 0, icy + " cells of ice, " + wet + " still water");
    }

    void LifeShown()
    {
        app.Reset();
        var life = app.bar.buttons.Find(b => b.tip.StartsWith("Ver la vida"));
        bool shown = app.vitals;
        life.left();
        bool hidden = !app.vitals && !life.lit();
        life.left();
        Add("the life of the objects shows, and the button hides it", shown && hidden && app.vitals, "at first " + shown + ", pressed " + !hidden);
    }

    // low as it is, he pushes it along instead of walking over it, and can jump it
    void Pushed()
    {
        Bare();
        var rolled = Stand(300);
        app.player.MoveTo(270, 12);
        int top = 0;
        for (int i = 0; i < 90; i++) { app.Step(1); top = Mathf.Max(top, app.player.Cy); } float shift = rolled.physics.position.x * 10 - 300;
        bool ahead = rolled.physics.position.x * 10 > app.player.Cx + 5;
        Bare();
        var hurdle = Stand(300);
        app.player.MoveTo(270, 12);
        for (int i = 0; i < 70; i++) { if (i == 3) app.jumped = true; app.Step(1); } bool over = app.player.Cx > hurdle.physics.position.x * 10;
        Add("he pushes a barrel, and can jump it", shift > 20 && ahead && top <= 13 && over && rolled.barrel.life == 100, "walking against it, it moved " + shift.ToString("0") + " cells and he rose " + (top - 12) + "; jumping, " + (over ? "he is past it" : "IT STOPS HIM"));
    }

    // on its side and in a pile, all of them leaking
    void Thirty()
    {
        Bare();
        var many = new List<Bodies.Body>();
        for (int i = 0; i < 30; i++) many.Add(app.bodies.Drop(new Vector2(200 + i % 10 * 24, 30 + i / 10 * 30), Prop.Barrel));
        for (int i = 0; i < 60; i++) app.Step();
        foreach (var b in many) b.barrel.hurt = true;
        foreach (var b in many) Touch(b, Mat.Fire);
        var clock = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < 200; i++) app.Step();
        double ms = clock.Elapsed.TotalMilliseconds / 200;
        int flood = app.grid.Count(Mat.Oil);
        many[0].barrel.life = 1;
        many[0].barrel.hurt = true;
        double slow = 0, total = 0;
        int all30 = 0;
        for (; all30 < 400; all30++) { clock.Restart(); app.Step(); double one30 = clock.Elapsed.TotalMilliseconds; slow = Math.Max(slow, one30); total += one30; }
        Add("thirty barrels leaking at once, and going off", ms < 10 && app.bodies.list.Count == 0 && total / 400 < 16, ms.ToString("0.0") + " ms a step, " + flood + " cells of oil on the floor; going off, " + (total / 400).ToString("0.0") + " a step, the slowest " + slow.ToString("0") + "; " + app.bodies.list.Count + " left");
    }
}
