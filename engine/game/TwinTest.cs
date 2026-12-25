using System;
using System.Collections.Generic;
using Core;
using Engine;
using Random = Engine.Random;

// An object against the same thing in terrain, in the situations a player makes with vessels, walls, shots and heat: one check for
// each fault that was found by looking for them (2026-12-24)
partial class SelfTest
{
    Bodies.Body Obj(Mat m, params (int x0, int y0, int x1, int y1)[] parts)
    {
        var d = new Dictionary<(int x, int y), byte>(); foreach (var p in parts) for (int y = p.y0; y <= p.y1; y++) for (int x = p.x0; x <= p.x1; x++) d[(x, y)] = 100;
        int n = app.bodies.list.Count; app.bodies.Adopt(d, m); return app.bodies.list.Count > n ? app.bodies.list[n] : null;
    }
    void Ground(Mat m, params (int x0, int y0, int x1, int y1)[] parts) { foreach (var p in parts) Fill(app.grid, m, p.x0, p.y0, p.x1, p.y1); }
    int Dyed(Bodies.Body b) { int n = 0; foreach (var (x, y) in b.cells) if (app.veil.laid[y * App.W + x] != 0) n++; return n; }

    // how they are seen
    void Twins()
    {
        // under water beside the wall of a tank that is an object; between two full tanks; the floor of one, and the sand under it
        Bare(); Obj(Mat.Rock, (360, 12, 365, 70), (430, 12, 435, 70), (366, 12, 429, 17)); var inside = Obj(Mat.Metal, (366, 18, 385, 37)); Ground(Mat.Water, (386, 18, 429, 60), (366, 38, 385, 60)); Go(120); app.Draw();
        int wet = Dyed(inside), all = inside.cells.Count;
        Bare(); Obj(Mat.Rock, (255, 12, 259, 60), (290, 12, 294, 60), (260, 12, 289, 16)); Obj(Mat.Rock, (315, 12, 319, 60), (350, 12, 354, 60), (320, 12, 349, 16)); Ground(Mat.Water, (260, 17, 289, 55), (320, 17, 349, 55)); var between = Obj(Mat.Wood, (295, 12, 314, 31)); Go(60); app.Draw(); int dry = Dyed(between);
        Bare(); Ground(Mat.Rock, (260, 12, 265, 80), (330, 12, 335, 80), (266, 12, 268, 39), (327, 12, 329, 39)); var shelf = Obj(Mat.Metal, (266, 40, 329, 45)); Ground(Mat.Water, (266, 46, 329, 65)); Go(120); app.Draw(); int floor = Dyed(shelf);
        Bare(); Ground(Mat.Rock, (255, 12, 259, 40), (381, 12, 385, 40)); Ground(Mat.Sand, (260, 12, 380, 25)); Obj(Mat.Rock, (280, 26, 285, 70), (340, 26, 345, 70), (286, 26, 339, 31)); Ground(Mat.Water, (286, 32, 339, 65)); Go(120); app.Draw();
        int sand = 0; for (int y = 12; y < 26; y++) for (int x = 260; x <= 380; x++) if (app.veil.laid[y * App.W + x] != 0) sand++;
        Add("in a tank it looks wet, and what is outside looks dry", wet > all * .95f && dry == 0 && floor == 0 && sand == 0, "a box against its wall " + wet + " of " + all + "; between two full ones " + dry + ", its floor " + floor + ", the sand under it " + sand);

        // gas behind a wall is not over him
        Bare(); Ground(Mat.Glass, (330, 12, 332, 60), (378, 12, 379, 60), (333, 58, 377, 60)); Ground(Mat.Fumes, (333, 12, 377, 57)); app.player.MoveTo(380, 12); Go(30); app.Draw(); int breath = 0; foreach (var c in app.veil.over) breath = Mathf.Max(breath, c.a);
        // nor does the flame of his pack go through a thin floor
        Bare(); Ground(Mat.Rock, (330, 12, 334, 43), (400, 12, 404, 43), (335, 41, 399, 42)); app.player.MoveTo(360, 43); int under = 0;
        for (int n = 0; n < 34; n++) { app.Step(0, true); app.Draw(); for (int y = 12; y < 41; y++) for (int x = 336; x < 399; x++) { var p = app.Seen(x, y); if (p.b > 70 && p.b > p.g + 25) under++; } }
        Add("gas and flames stay on their side of a thin wall", breath == 0 && under == 0, "gas over him " + breath + ", flame under the floor " + under);

        // joined water comes level where the walls open outwards
        Bare(); Ground(Mat.Rock, (300, 12, 304, 100), (325, 20, 329, 100), (305, 12, 349, 14), (350, 12, 354, 30), (355, 30, 380, 30), (380, 30, 384, 100)); Ground(Mat.Water, (305, 15, 324, 80)); Go(900);
        int Top(int x) { int y = 100; while (y > 12 && app.grid.Get(x, y) != Mat.Water) y--; return y; }
        int left = Top(314), right = Top(340); Add("water comes level where the walls open outwards", Math.Abs(left - right) <= 3, "left " + left + ", right " + right);
    }

    // what shots and explosions do to them
    void Reached()
    {
        // a leaning plank far from an explosion, though its box is not
        Bare(); var d = new Dictionary<(int x, int y), byte>(); for (int i = 0; i < 100; i++) for (int j = 0; j < 8; j++) d[(300 + i + j, 20 + i)] = 100; app.bodies.Adopt(d, Mat.Wood);
        app.grid.Detonate(396, 30, 30, Mat.Air, 0, Mat.Fire); Go(3); float speed = app.bodies.list[0].physics.linearVelocity.magnitude;
        Add("an explosion moves only what it reaches", speed < 2.5f, "a leaning plank 45 cells away leaves at " + speed.ToString("0.0") + " m/s");

        int ignored = 0, dust = 0, steel = 0;
        for (int k = 0; k < 8; k++) { Bare(); Random.InitState(k); var pane = Obj(Mat.Glass, (310, 12, 319, 21)); Go(30); int whole = app.grid.Count(Mat.Glass); app.shots.Launch(app.grid, new Vector2(304, 13 + k), Vector2.right, 0, Projectile.Bolt, 1); Go(12); if (app.bodies.list.Count == 1 && app.grid.Count(Mat.Glass) == whole) ignored++; }
        Bare(); Obj(Mat.Gold, (310, 12, 340, 42)); Go(30); app.shots.Launch(app.grid, new Vector2(290, 27), Vector2.right, 0, Projectile.Orb, 1); Go(60); dust = app.grid.Count(Mat.GoldDust);
        Bare(); Obj(Mat.Metal, (310, 12, 311, 41)); var behind = Obj(Mat.Wood, (312, 12, 335, 41)); Go(30); int before = behind.shape.Count; app.shots.Launch(app.grid, new Vector2(300, 27), Vector2.right, 0, Projectile.Bolt, 1); Go(12); steel = before - behind.shape.Count;
        Add("a shot breaks a small pane, leaves rubble of an object, and does not bite through metal", ignored == 0 && dust > 20 && steel == 0, "panes that ignored it " + ignored + " of 8, gold dust " + dust + ", wood lost behind metal " + steel);
    }

    // drawn, put and rubbed out
    void Handled()
    {
        // in a jar with a lid, or one that is full, things sink and float as in any other
        string told = ""; bool good = true;
        foreach (int top in new[] { 64, 70 })
        {
            Bare(); Obj(Mat.Glass, (300, 12, 304, 76), (356, 12, 360, 76), (305, 12, 355, 16), (305, 71, 355, 76)); 
            var iron = Obj(Mat.Metal, (312, 40, 321, 49)); var wood = Obj(Mat.Wood, (336, 30, 345, 39)); for (int y = 17; y <= top; y++) for (int x = 305; x <= 355; x++) if (app.grid.Get(x, y) == Mat.Air) app.grid.Set(x, y, Mat.Water);
            Go(900); float down = iron.physics.position.y * 10, up = wood.physics.position.y * 10;
            good &= down < 25 && up > (top == 70 ? 62 : 56); told += (top == 70 ? "full: " : "half a hand of air: ") + "metal at " + down.ToString("0") + ", wood at " + up.ToString("0") + "; ";
        }
        Add("in a closed jar metal sinks and wood floats", good, told);

        var tool = app.tool; var place = app.placing; int size = app.radius; bool free = app.loose; var with = app.brush;
        // the smallest dot is an object; one put inside the rock is not
        Bare(); app.loose = true; app.brush = Mat.Rock; app.radius = 1; app.Take(App.Tool.Draw); app.Use(new Vector2(320, 40), App.Tool.Draw); app.Finish(); int dots = app.bodies.list.Count;
        Bare(); app.placing = Prop.Crate; app.Take(App.Tool.Place); app.Use(new Vector2(320, 5), App.Tool.Place); app.Finish(); int stuck = app.bodies.list.Count; app.Use(new Vector2(320, 30), App.Tool.Place); app.Finish(); int stands = app.bodies.list.Count;
        // a stroke of the eraser across a large one cuts it in two, all along, and makes it again only once
        Bare(); Obj(Mat.Rock, (300, 12, 499, 111)); app.Take(App.Tool.Eraser); app.radius = 2; app.Use(new Vector2(400, 125), App.Tool.Eraser); long before = GC.GetAllocatedBytesForCurrentThread(); app.Use(new Vector2(400, 5), App.Tool.Eraser); long made = GC.GetAllocatedBytesForCurrentThread() - before; app.Finish(); int halves = app.bodies.list.Count;
        app.Take(tool); app.placing = place; app.radius = size; app.loose = free; app.brush = with;
        Add("a dot is an object, nothing is put inside rock, and the eraser cuts in one go", dots == 1 && stuck == 0 && stands == 1 && halves == 2 && made < 8 << 20, "dots " + dots + ", in the rock " + stuck + ", in the air " + stands + ", halves " + halves + ", with " + (made >> 10) + " KB");
    }

    // melted, burnt and eaten
    void Heated()
    {
        // wood on acid floats while it is eaten
        Bare(); Ground(Mat.Glass, (296, 12, 300, 80), (371, 12, 375, 80), (301, 12, 370, 16)); Ground(Mat.Acid, (301, 17, 370, 50)); Obj(Mat.Wood, (320, 55, 349, 78)); float low = 999;
        for (int i = 0; i < 90; i++) { app.Step(); if (i > 20) foreach (var b in app.bodies.list) if (b.shape.Count > 200) low = Mathf.Min(low, b.physics.position.y * 10); }
        Add("what acid eats keeps afloat meanwhile", low > 38 && low < 900, "its middle never under " + low.ToString("0") + ", on acid up to 50");

        // six blocks of tin heated evenly: all of it is still there
        Bare(); Ground(Mat.Rock, (296, 12, 300, 60), (401, 12, 405, 60)); for (int k = 0; k < 6; k++) Obj(Mat.Tin, (305 + k * 16, 12, 314 + k * 16, 21));
        for (int i = 0; i < 400; i++) { for (int y = 12; y < 40; y++) for (int x = 301; x <= 400; x++) if (app.grid.Get(x, y) == Mat.Tin) app.grid.warmth[y * App.W + x] = 90; app.Step(); }
        int tin = app.grid.Count(Mat.Tin) + app.grid.Count(Mat.MoltenTin) + app.grid.Count(Mat.TinDust), whole = 0; foreach (var b in app.bodies.list) whole += b.shape.Count;
        // clay baked at the top is still of the slab, and falls with it
        Bare(); Ground(Mat.Rock, (300, 12, 305, 50), (347, 12, 352, 50)); Obj(Mat.Clay, (300, 51, 352, 66)); for (int i = 0; i < 700; i++) { if (i % 3 == 0) for (int x = 300; x <= 352; x++) if (app.grid.Get(x, 67) == Mat.Air) app.grid.Set(x, 67, Mat.Fire); app.Step(); }
        int baked = 0; for (int y = 51; y < 70; y++) for (int x = 298; x < 355; x++) if (app.grid.Get(x, y) == Mat.Rock) baked++; Fill(app.grid, Mat.Air, 300, 12, 352, 50); Go(200); int hangs = 0; for (int y = 45; y < 80; y++) for (int x = 298; x < 355; x++) if (app.grid.KindAt(x, y) == Kind.Static) hangs++;
        Add("melting loses no metal, and baked clay is still of its object", tin >= 590 && baked > 5 && hangs == 0, tin + " of 600 of tin (" + whole + " still solid); " + baked + " baked, " + hangs + " left in the air");

        // ice over lava melts, and hot glass is still hot when it breaks
        Bare(); Ground(Mat.Rock, (300, 12, 305, 60), (360, 12, 365, 60)); Ground(Mat.Lava, (306, 12, 359, 25)); Ground(Mat.Ice, (306, 42, 359, 60)); int ice = app.grid.Count(Mat.Ice); Go(900); int left = app.grid.Count(Mat.Ice); float hottest = 0; for (int i = 0; i < app.grid.mat.Length; i++) if (app.grid.mat[i] == (byte)Mat.Ice) hottest = Mathf.Max(hottest, app.grid.warmth[i]);
        Bare(); var glass = Obj(Mat.Glass, (310, 150, 333, 173)); for (int i = 0; i < glass.shape.warmth.Length; i++) glass.shape.warmth[i] = 110; foreach (var (x, y) in glass.cells) app.grid.warmth[y * App.W + x] = 110; float hot = 0; int pieces = 0;
        for (int i = 0; i < 200 && pieces < 2; i++) { app.Step(); pieces = app.bodies.list.Count; } foreach (var b in app.bodies.list) foreach (float w in b.shape.warmth) hot = Mathf.Max(hot, w);
        Add("ice over lava melts, and shards keep their heat", left < ice * .85f && hottest < 60 && pieces > 1 && hot > 80, left + " of " + ice + " of ice left, at most at " + hottest.ToString("0") + " degrees; " + pieces + " shards at " + hot.ToString("0"));
    }

    // vessels and floating things
    void Afloat()
    {
        // a closed tank with thin walls, dropped into a pool: no water gets in
        Bare(); Ground(Mat.Rock, (290, 12, 295, 90), (430, 12, 435, 90)); Ground(Mat.Water, (296, 12, 429, 70)); var tank = Obj(Mat.Wood, (330, 200, 389, 201), (330, 230, 389, 231), (330, 202, 331, 229), (388, 202, 389, 229)); int poured = app.grid.Count(Mat.Water); float peak = 0;
        for (int i = 0; i < 700; i++) { app.Step(); if (i > 300) peak = Mathf.Max(peak, tank.physics.position.y * 10); }
        int leaked = 0; for (int y = tank.y0 + 3; y < tank.y1 - 2; y++) for (int x = tank.x0 + 3; x < tank.x1 - 2; x++) if (app.grid.Get(x, y) == Mat.Water) leaked++; float still = tank.physics.linearVelocity.magnitude;
        Add("a tank dropped into the water stays dry and comes to rest", leaked == 0 && app.grid.Count(Mat.Water) == poured && still < .2f && peak < 105, "water inside " + leaked + ", " + app.grid.Count(Mat.Water) + " of " + poured + " in all, rests at " + (tank.physics.position.y * 10).ToString("0") + ", never over " + peak.ToString("0") + " after 5 s");

        // wood between water and oil stays there; on mercury it comes to rest
        Bare(); Ground(Mat.Rock, (290, 12, 295, 110), (390, 12, 395, 110)); Ground(Mat.Water, (296, 12, 389, 40)); Ground(Mat.Oil, (296, 41, 389, 80)); var crate = Obj(Mat.Wood, (332, 42, 351, 61)); Go(700); float between = crate.physics.position.y * 10;
        Bare(); Ground(Mat.Rock, (290, 12, 295, 90), (390, 12, 395, 90)); Ground(Mat.Mercury, (296, 12, 389, 40)); crate = Obj(Mat.Wood, (332, 60, 351, 75)); Go(600); float least = 999, most = 0; for (int i = 0; i < 200; i++) { app.Step(); float y = crate.physics.position.y * 10; least = Mathf.Min(least, y); most = Mathf.Max(most, y); }
        // and a wide raft in a tank with hardly a gap
        Bare(); Ground(Mat.Rock, (290, 12, 297, 90), (392, 12, 400, 90)); Ground(Mat.Water, (298, 12, 391, 45)); var raft = Obj(Mat.Wood, (300, 48, 389, 53)); Go(1200); float gone = 0; for (int i = 0; i < 300; i++) { float y = raft.physics.position.y * 10; app.Step(); gone += Mathf.Abs(raft.physics.position.y * 10 - y); }
        Add("wood stays between water and oil, and comes to rest on mercury and in a narrow tank", gone < 1 && between > 34 && between < 52 && most - least < 1, "its middle at " + between.ToString("0") + ", the water up to 40; on mercury it still goes up and down " + (most - least).ToString("0.0") + ", a raft in a narrow tank " + gone.ToString("0.0"));

        // a piston stays on the water it shuts in, and a plug in its hole
        Bare(); Ground(Mat.Rock, (290, 12, 299, 110), (361, 12, 370, 110)); Ground(Mat.Water, (300, 12, 360, 50)); var piston = Obj(Mat.Wood, (300, 55, 360, 74)); Go(600); float held = piston.physics.position.y * 10;
        Bare(); Ground(Mat.Rock, (290, 12, 295, 100), (390, 12, 395, 100), (296, 40, 335, 45), (350, 40, 389, 45)); var plug = Obj(Mat.Wood, (336, 40, 349, 45), (328, 46, 357, 51)); for (int y = 46; y <= 80; y++) for (int x = 296; x <= 389; x++) if (app.grid.Get(x, y) == Mat.Air) app.grid.Set(x, y, Mat.Water); Ground(Mat.Water, (300, 86, 320, 92)); Go(900); int lost = 0; for (int y = 12; y < 40; y++) for (int x = 296; x < 390; x++) if (app.grid.Get(x, y) == Mat.Water) lost++;
        Add("a piston stays on what it shuts in, and a plug in its hole", held > 57 && lost < 100, "piston at " + held.ToString("0") + " over water up to 50; " + lost + " cells got past the plug");
    }

    // how many cells of it are inside him
    int Lap(Bodies.Body b)
    {
        int n = 0; var p = b.physics; var he = app.player;
        for (int v = 0; v < b.shape.H; v++) for (int u = 0; u < b.shape.W; u++) if (b.shape.Has(u, v)) { var w = p.GetWorldPoint(new Vector2((u + .5f - b.shape.Mx) / 10, (v + .5f - b.shape.My) / 10)) * 10; if (w.x > he.Cx + 1 && w.x < he.Cx + Player.Wide - 1 && w.y > he.Cy + 1 && w.y < he.Cy + Player.Tall - 1) n++; }
        return n;
    }

    // the player and what comes at him
    void Met()
    {
        // a raft that rises under him takes him up
        Bare(); Ground(Mat.Rock, (315, 12, 321, 110), (396, 12, 402, 110)); var raft = Obj(Mat.Wood, (324, 12, 393, 31)); app.player.MoveTo(350, 32); Go(20); for (int k = 0; k < 160; k++) { for (int x = 322; x <= 323; x++) for (int y = 90; y < 100; y++) if (app.grid.Get(x, y) == Mat.Air) app.grid.Set(x, y, Mat.Water); for (int x = 394; x <= 395; x++) for (int y = 90; y < 100; y++) if (app.grid.Get(x, y) == Mat.Air) app.grid.Set(x, y, Mat.Water); Go(8); }
        Go(100); int feet = app.player.Cy, top = raft.y1, lap = Lap(raft);
        // a rock over him in the air is not held up by his head
        Bare(); app.immortal = true; app.player.MoveTo(330, 60); var rock = Obj(Mat.Rock, (304, 120, 367, 183)); for (int i = 0; i < 240; i++) app.Step(0, true); float fell = rock.physics.position.y * 10; bool under = app.player.Down;
        // a tall block that comes at his side does not leap over him
        Bare(); app.player.MoveTo(330, 12); var tall = Obj(Mat.Rock, (360, 12, 391, 111)); Go(10); tall.physics.linearVelocity = new Vector2(-20, 0); float leap = 0, last = tall.physics.position.y * 10; for (int i = 0; i < 200; i++) { app.Step(); float y = tall.physics.position.y * 10; leap = Mathf.Max(leap, y - last); last = y; }
        // and two blocks that shut on him leave him whole and free
        Bare(); app.player.MoveTo(330, 12); var one = Obj(Mat.Rock, (270, 12, 301, 43)); var two = Obj(Mat.Rock, (372, 12, 403, 43)); Go(5); one.physics.linearVelocity = new Vector2(20, 0); two.physics.linearVelocity = new Vector2(-20, 0); Go(240); bool shut = app.player.Down; for (int i = 0; i < 600 && app.player.Down; i++) app.Step(1); int squeezed = app.player.Down ? 999 : Lap(one) + Lap(two); app.immortal = false;
        Add("a floor that rises lifts him, a rock takes him down, and nothing leaps over him or shuts him in", feet >= top && lap == 0 && feet > 45 && fell < 80 && under && leap < 8 && squeezed == 0,
            "feet at " + feet + " on a raft up to " + top + ", " + lap + " cells inside him; a rock ends at " + fell.ToString("0") + ", " + (under ? "over him" : "NOT over him") + "; a tall one leaps " + leap.ToString("0.0") + "; two that shut on him " + (shut ? "leave him under them, " : "stop, ") + squeezed + " cells in him once he is out");
    }

    // the colour of the liquid over an object comes little by little
    void Soaked()
    {
        // a hollow ball (a full one is a true disc, and goes too smoothly for it) that rolls through shallow water, a wave before it: how many pictures show a dry stripe between wet ones
        Bare(); Ground(Mat.Rock, (280, 12, 285, 60), (600, 12, 605, 60)); Ground(Mat.Water, (286, 12, 599, 18));
        var d = new Dictionary<(int x, int y), byte>(); for (int y = -11; y <= 11; y++) for (int x = -11; x <= 11; x++) if (x * x + y * y <= 11 * 12 && x * x + y * y > 16) d[(352 + x, 24 + y)] = 100; app.bodies.Adopt(d, Mat.Copper); var ball = app.bodies.list[0]; int striped = 0, laid = 0;
        int Edges(Func<int, bool> wet) { bool was = false; int n = 0; for (int y = ball.y0; y <= ball.y1; y++) { bool now = wet(y); if (now != was) n++; was = now; } return n; }
        for (int i = 0; i < 200; i++)
        {
            if (i < 140) { ball.physics.linearVelocity = new Vector2(9, ball.physics.linearVelocity.y); ball.physics.angularVelocity = -480; }
            app.Step(); app.Draw(); if (Edges(y => ball.soaked[y] > .8f) > 2) striped++;
            if (Edges(y => { for (int x = ball.x0; x <= ball.x1; x++) if (app.veil.laid[y * App.W + x] != 0) return true; return false; }) > 2) laid++;
        }
        // one that lies deep: hardly dyed at first, wholly in half a second
        Bare(); Ground(Mat.Rock, (296, 12, 300, 90), (380, 12, 384, 90)); var block = Obj(Mat.Metal, (320, 12, 349, 41)); for (int y = 12; y <= 80; y++) for (int x = 301; x < 380; x++) if (app.grid.Get(x, y) == Mat.Air) app.grid.Set(x, y, Mat.Water);
        float Least() { float n = 1; for (int y = block.y0; y <= block.y1; y++) n = Mathf.Min(n, block.soaked[y]); return n; } float early = 0; for (int i = 0; i < 45; i++) { app.Step(); app.Draw(); if (i == 8) early = Least(); } float late = Least();
        Add("a wave leaves no stripes on what rolls through it, and what lies under water is dyed in half a second", laid > 30 && striped < laid / 3 && early < .5f && late == 1, "pictures with a stripe " + striped + ", " + laid + " if it were at once; a block under water " + early.ToString("0.00") + " after 9 steps, " + late.ToString("0.00") + " after 45");

        // nor does what sinks or rises leave a stripe of air going up through the liquid
        int most = 0; string told = "";
        foreach (var what in new[] { Mat.Copper, Mat.Wood })
        {
            Bare(); Ground(Mat.Rock, (295, 12, 300, 85), (366, 12, 371, 85)); Ground(Mat.Water, (301, 12, 365, 60)); Obj(what, (320, 72, 339, 91)); int water = app.grid.Count(Mat.Water), air = 0;
            for (int i = 0; i < 300; i++) { app.Step(); if (i < 60) continue; int n = 0; for (int y = 13; y < 55; y++) for (int x = 301; x <= 365; x++) if (app.grid.Get(x, y) == Mat.Air) n++; air = Math.Max(air, n); }
            most = Math.Max(most, air); told += what + " " + air + " cells of air" + (app.grid.Count(Mat.Water) == water ? "" : ", WATER LOST") + "; "; if (app.grid.Count(Mat.Water) != water) most = 999;
        }
        Add("what sinks or rises leaves no air in the liquid", most <= 12, told);
    }
}
