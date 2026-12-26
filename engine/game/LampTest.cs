using System;
using System.Collections.Generic;
using System.IO;
using Core;
using Engine;
using Random = Engine.Random;

// The lamps and the backdrops: that each lamp hangs where it should, gives light of its colour and falls when it has nothing to hang from; and that a
// backdrop is only a picture
partial class SelfTest
{
    // what of it is in the air when it should not be: how many of the cells along its foot have neither ground nor itself under them
    bool Rests(Bodies.Body b)
    {
        bool Ground(int x, int y) => app.grid.In(x, y) && app.grid.KindAt(x, y) == Kind.Static && !app.grid.Holds(x, y); int on = 0;
        foreach (var (x, y) in b.cells) foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) if (Ground(x + dx, y + dy)) on++;
        return on >= (b.prop.plumb ? 1 : b.prop.grown != null ? 2 : b.prop.mount == Prop.Mount.None ? 1 : 3);
    }

    void Lamps()
    {
        var wrong = new List<string>(); float least = 1; string dim = "";
        foreach (var p in Prop.Lamps)
        {
            foreach (var look in p.looks) { int wide = look.IndexOf('/'); foreach (var row in look.Split('/')) if (row.Length != wide && wide >= 0) wrong.Add(p.name + " is drawn crooked"); }
            for (int k = 0; k < p.looks.Length; k++) if (p.Draw(k, false).Parts().Count != 1) wrong.Add(p.name + " is drawn in pieces");
            Bare(); app.bodies.Clear(); Fill(app.grid, Mat.Rock, 300, 12, 306, 120); Fill(app.grid, Mat.Rock, 300, 115, 420, 120); app.player.MoveTo(700, 12);
            var b = app.Put(new Vector2(345, p.mount == Prop.Mount.None ? 20 : 60), p); if (b == null) { wrong.Add(p.name + " not put"); continue; }
            Go(5); var at = b.physics.position; Go(80); bool stays = b.Lit && (p.mount == Prop.Mount.None ? !b.hung : b.hung && (b.physics.position - at).magnitude < .001f); if (!stays) wrong.Add(p.name + " does not stay"); if (b.hung && !Rests(b)) wrong.Add(p.name + " touches nothing");
            float light = 0; Color32 tint = default; for (int i = 0; i < (p.beat == Prop.Beat.Breath ? 270 : 100); i++) { app.Step(); app.Draw(); int x = b.x1 + 7, y = b.y1 > 40 && b.y0 < 20 ? b.y1 - 4 : (b.y0 + b.y1) / 2; if (app.glow.At(x, y) > light) { light = app.glow.At(x, y); tint = app.glow.Tint(x, y); } }
            if (light < least) (least, dim) = (light, p.name); var c = p.shed; if (light < (p.grown != null ? .05f : .1f) || light > .49f) wrong.Add(p.name + " gives " + light.ToString("0.00"));
            if (c.r > c.b + .4f && tint.r < tint.b + 50 || c.b > c.r + .4f && tint.b < tint.r + 50 || c.g > c.r + .4f && tint.g < tint.r + 50) wrong.Add(p.name + " is of another colour: " + tint.r + " " + tint.g + " " + tint.b);
        }
        Add("each of the twenty lamps is fixed where it should be and gives its light, none too bright", wrong.Count == 0 && Prop.Lamps.Length == 20, wrong.Count == 0 ? "the faintest " + dim + ", " + least.ToString("0.00") : "WRONG: " + string.Join("; ", wrong));

        // what grows: four looks of each, all different, none over fifteen cells from corner to corner, and of several sizes
        wrong.Clear(); int most = 0, small = 99; foreach (var p in Prop.Lamps) if (p.grown != null)
        {
            if (p.looks.Length != 4 || new HashSet<string>(p.looks).Count != 4) wrong.Add(p.name + " has " + p.looks.Length + " looks"); int a = 99, z = 0;
            foreach (var look in p.looks) { int h = look.Split('/').Length, w = look.IndexOf('/'), far = Mathf.CeilToInt(Mathf.Sqrt(w * w + h * h)); a = Mathf.Min(a, far); z = Mathf.Max(z, far); } if (z > Prop.Largest || z - a < 4) wrong.Add(p.name + " from " + a + " to " + z); most = Mathf.Max(most, z); small = Mathf.Min(small, a);
        }
        Add("crystals and mushrooms: four looks of each, none over 15 cells", wrong.Count == 0, wrong.Count == 0 ? "from " + small + " to " + most : "WRONG: " + string.Join("; ", wrong));

        // caves by chance, each other than the last: nothing in the air, nothing inside the rock or over another thing, and all of it as the ground is
        wrong.Clear(); int caves = 0, all = 0, kinds = 0, tilts = 0, grew = 0, fewest = 999; var clock = new System.Diagnostics.Stopwatch(); double slowest = 0; app.plan = null;
        var other = new HashSet<long>();
        for (int k = 0; k < 24; k++)
        {
            Random.InitState(500 + k); app.Reset(); caves++; long sum = 0; for (int x = 4700; x < App.W; x += 3) for (int y = 60; y < App.H; y += 3) sum = sum * 31 + app.grid.mat[y * App.W + x]; other.Add(sum); var seen = new HashSet<string>(); int n = 0;
            foreach (var b in app.bodies.list) if (b.Lit)
            {
                n++; seen.Add(b.prop.name); if (!Rests(b)) wrong.Add(b.prop.name + " in the air at " + b.x0 + "," + b.y0 + " of cave " + k); if (b.cells.Count != b.shape.Count) wrong.Add(b.prop.name + " in the rock"); if ((b.prop.mount == Prop.Mount.None) == b.hung) wrong.Add(b.prop.name + " not fixed");
                int w = b.x1 - b.x0 + 1, h = b.y1 - b.y0 + 1; if (b.prop.grown != null) { grew++; if (w * w + h * h > 225) wrong.Add(b.prop.name + " of " + w + " x " + h); if (Mathf.Abs(b.lean) > .1f) tilts++; }
            }
            all += n; kinds += seen.Count; fewest = Mathf.Min(fewest, seen.Count); clock.Restart(); for (int i = 0; i < 60; i++) app.Step(); slowest = Math.Max(slowest, clock.Elapsed.TotalMilliseconds / 60); var gone = app.bodies.list.FindAll(b => b.dead); if (gone.Count > 0) wrong.Add(gone[0].prop.name + " at " + gone[0].x0 + "," + gone[0].y0 + " and " + (gone.Count - 1) + " more broke by themselves in cave " + k);
        }
        Add("in 24 caves by chance nothing hangs in the air, nor is set as if the ground were level", wrong.Count == 0 && other.Count == caves && fewest >= 18 && tilts > grew / 2, all + " in " + caves + " caves, at least " + fewest + " kinds of 20 in each, " + tilts + " of " + grew + " that grew at an angle of their own; " + slowest.ToString("0.0") + " ms a step at the most" + (wrong.Count > 0 ? "; WRONG " + wrong.Count + ": " + string.Join("; ", wrong.GetRange(0, Mathf.Min(6, wrong.Count))) : "")); app.plan = TestRoom;
        // and where there is no ground to put it on, there is nothing
        Bare(); app.bodies.Clear(); app.player.MoveTo(700, 12); Fill(app.grid, Mat.Rock, 340, 60, 341, 62); int put = 0; foreach (var p in Prop.Lamps) if (p.grown == null && p.mount != Prop.Mount.None) for (int x = 338; x < 344; x++) for (int y = 58; y < 65; y++) if (!p.plumb && app.bodies.Plant(p, 0, false, x, y) != null) put++;
        Add("on what is too small for it nothing is put", put == 0, put + " put on a crumb of 2 x 3");

        // frail: a fall, a little harm, a shot, a blast and a stone put it out; it is there still, as an object of what it is made; and one cell of its energy comes out
        wrong.Clear();
        foreach (var p in Prop.Lamps)
        {
            Bodies.Body Up() { Bare(); app.bodies.Clear(); Fill(app.grid, Mat.Rock, 300, 100, 420, 106); if (p.mount == Prop.Mount.Wall) Fill(app.grid, Mat.Rock, 300, 40, 306, 100); app.player.MoveTo(700, 12); var q = p.mount == Prop.Mount.Floor || p.mount == Prop.Mount.None ? null : app.Put(new Vector2(330, 75), p); if (q == null) { Fill(app.grid, Mat.Rock, 330, 50, 390, 53); q = app.Put(new Vector2(360, 62), p); } Go(3); return q; }
            int Energy(Mat m) { int n = 0; for (int y = 12; y < 130; y++) for (int x = 280; x < 440; x++) if (app.grid.Get(x, y) == m) n++; return n; }
            var b = Up(); if (b == null) { wrong.Add(p.name + " not put"); continue; } int cells = b.shape.Count, energy = p.bears == Mat.Air ? 0 : Energy(p.bears); if (p.frail < 3 || p.frail > (p.mount == Prop.Mount.None ? 10 : 5)) wrong.Add(p.name + " stands " + p.frail);
            app.bodies.Hurt(b, p.frail - 1); if (!b.Lit) wrong.Add(p.name + " breaks too soon"); app.bodies.Hurt(b, 1); int came = p.bears == Mat.Air ? 0 : Energy(p.bears) - energy; if (b.Lit || b.hung || !app.bodies.list.Contains(b) || b.shape.Count != cells) wrong.Add(p.name + " does not break into an object"); if (came != (p.bears == Mat.Air ? 0 : 1)) wrong.Add(p.name + " gives " + came + " of energy"); if (app.Named(b.cells[0].x, b.cells[0].y).StartsWith(p.name)) wrong.Add(p.name + " is still called so");
            app.Draw(); app.Draw();
            // its ground goes
            if (p.mount == Prop.Mount.None) { b = Up(); for (int y = 50; y < 54; y++) for (int x = 330; x <= 390; x++) if (!app.grid.Holds(x, y)) app.grid.Set(x, y, Mat.Air); Go(60); if (!b.Lit) wrong.Add(p.name + " breaks in a short fall"); Bare(); app.bodies.Clear(); b = app.Put(new Vector2(345, 200), p); Go(120); if (b.Lit) wrong.Add(p.name + " stands a long fall"); continue; }
            b = Up(); for (int y = 13; y < 111; y++) for (int x = 300; x <= 420; x++) if (!app.grid.Holds(x, y)) app.grid.Set(x, y, Mat.Air); Go(120); if (b.Lit) wrong.Add(p.name + " stands a fall, " + b.hung); if (!app.bodies.list.Exists(q => q.prop == p && q.dead) && p.mat != Mat.Glass) wrong.Add(p.name + " is gone after it");
        }
        Add("a little harm or a fall breaks each, into an object, and the electric ones give one cell of their energy", wrong.Count == 0, wrong.Count == 0 ? "20 of 20" : "WRONG: " + string.Join("; ", wrong));

        Bodies.Body Hung(string name = "Lámpara de mina") { Bare(); app.bodies.Clear(); Fill(app.grid, Mat.Rock, 300, 100, 420, 106); app.player.MoveTo(700, 12); var b = app.Put(new Vector2(345, 60), Prop.Any(name)); Go(5); return b; }
        var l = Hung(); int mid = (l.y0 + l.y1) / 2; for (int k = 0; k < 2; k++) { app.shots.Launch(app.grid, new Vector2(300, mid), Vector2.right, 0, Projectile.Bolt, 1); Go(20); } bool shot = !l.Lit;
        l = Hung(); app.grid.Detonate(345, 60, 45, Mat.Air, 0, Mat.Fire); Go(5); bool blown = !l.Lit;
        l = Hung(); var stone = Obj(Mat.Rock, (300, mid - 8, 312, mid + 4)); stone.physics.linearVelocity = new Vector2(14, 3); Go(20); bool struck = !l.Lit;
        l = Hung(); app.Take(App.Tool.Hand); app.Use(new Vector2(l.cells[0].x + .5f, l.cells[0].y + .5f), App.Tool.Hand); bool taken = !l.hung; app.Finish(); app.Take(App.Tool.Draw);
        l = Hung("Cristales azules"); Fill(app.grid, Mat.Fire, l.x0 - 2, l.y0 - 2, l.x1 + 2, l.y0 - 1); Go(40); bool burnt = !l.Lit;
        Add("a shot, a blast, a stone and fire break a lamp, and the hand takes one down whole", shot && blown && struck && taken && burnt, "shot " + shot + ", blast " + blown + ", stone " + struck + ", hand " + taken + ", fire " + burnt);

        // he passes before them all, walking, jumping and flying, and stands there: none of them feels it, nor stops him; and what only brushes them does nothing
        wrong.Clear();
        foreach (var p in Prop.Lamps) if (p.mount != Prop.Mount.None)
        {
            Bare(); app.bodies.Clear(); app.immortal = true; Fill(app.grid, Mat.Rock, 330, 90, 450, 96); if (p.mount == Prop.Mount.Wall) Fill(app.grid, Mat.Rock, 380, 48, 384, 89); app.player.MoveTo(300, 12); var b = app.Put(new Vector2(388, p.mount == Prop.Mount.Floor || p.grown != null ? 16 : 66), p); if (b == null) { wrong.Add(p.name + " not put"); continue; } int hp = b.hp, cells = b.cells.Count, low = 0;
            for (int i = 0; i < 60; i++) app.Step(1); if (app.player.Cx < 440) wrong.Add(p.name + " stops him at " + app.player.Cx); for (int i = 0; i < 50; i++) app.Step(-1); app.player.MoveTo(b.x0 + 1, b.y0); for (int i = 0; i < 90; i++) { app.player.Step(i % 40 < 20 ? 1 : -1, i % 30 == 0, i % 30 < 12, false); app.bodies.Step(app.player); app.grid.Step(); if (b.cells.Count != cells) low++; }
            if (!b.hung || !b.Lit || b.hp != hp || low > 0) wrong.Add(p.name + " feels him: fixed " + b.hung + ", " + b.hp + " of " + hp + ", " + low + " steps without all its cells");
            app.player.MoveTo(700, 12); Fill(app.grid, Mat.Sand, b.x0, b.y1 + 1, b.x1, Mathf.Min(b.y1 + 6, 89)); var crumb = Obj(Mat.Wood, (b.x0 - 14, b.y0 + 1, b.x0 - 9, b.y0 + 6)); crumb.physics.linearVelocity = new Vector2(7, 2); Go(60); if (!b.hung || !b.Lit) wrong.Add(p.name + " falls at a brush");
        }
        app.immortal = false;
        // broken while he stands before it, it neither hurts him nor holds him
        Bare(); app.bodies.Clear(); app.player.MoveTo(300, 12); l = app.Put(new Vector2(305, 16), Prop.Any("Celda de plasma")); Go(3); int life = app.player.Health; if (l == null) wrong.Add("nothing to break before him"); else { app.bodies.Hurt(l, 99); for (int y = 12; y < 60; y++) for (int x = 280; x < 340; x++) if (app.grid.Get(x, y) == Mat.Plasma) app.grid.Set(x, y, Mat.Air); for (int i = 0; i < 90; i++) app.Step(1); if (app.player.Health < life) wrong.Add("what breaks before him costs him " + (life - app.player.Health)); if (app.player.Cx < 330) wrong.Add("what breaks before him holds him at " + app.player.Cx); }
        // and shot from where he stands, only what is further on
        Bare(); app.bodies.Clear(); l = app.Put(new Vector2(345, 16), Prop.Any("Celda de plasma")); Go(3); app.shots.Launch(app.grid, new Vector2((l.x0 + l.x1) / 2, (l.y0 + l.y1) / 2), Vector2.right, 0, Projectile.Bolt, 1); Go(20); if (!l.Lit || !l.hung) wrong.Add("he breaks what he shoots from before");
        Add("he passes before every lamp and it does not feel it, nor a brush", wrong.Count == 0, wrong.Count == 0 ? "18 of 18" : "WRONG: " + string.Join("; ", wrong));

        // a saved game: the whole cave as it was, with one that is broken
        app.plan = null; Random.InitState(77); app.Reset(); Go(5); app.bodies.Hurt(app.bodies.list.Find(b => b.prop?.name == "Cartel de salida"), 99); Go(60); string Now() { var s = new List<string>(); foreach (var b in app.bodies.list) if (b.prop != null && b.prop.Lamp) s.Add(b.prop.name + (b.hung ? b.x0 + "," + b.y0 : "") + b.hung + b.dead + b.turned + b.hp + Mathf.RoundToInt(b.lean * 57.2958f + 360) % 360); s.Sort(); return string.Join("|", s); }
        string was = Now(); var file = new MemoryStream(); app.Write(new BinaryWriter(file)); file.Position = 0; app.Read(new BinaryReader(file)); string read = Now(); app.plan = TestRoom;
        Add("a saved cave opens as it was, with what is broken broken", was == read && was.Contains("TrueFalse") && was.Contains("FalseTrue"), was.Split('|').Length + " lamps" + "; other: " + string.Join(" ", new List<string>(read.Split('|')).FindAll(s => !was.Contains(s))));

        Fungi();
    }

    // fungus: as wood in everything, but that it crumbles into its dust, and what burns of it gives off its gas
    void Fungi()
    {
        var told = new List<string>(); bool good = true; void Is(string what, bool right) { told.Add((right ? "" : "WRONG ") + what); good &= right; } int[] left = new int[2], gas = new int[2];
        foreach (int k in new[] { 0, 1 }) { var g = Box(120, 100); var m = k == 0 ? Mat.Wood : Mat.Fungus; for (int y = 20; y < 26; y++) for (int x = 20; x < 100; x++) g.Set(x, y, m); g.Ignite(20, 22); for (int i = 0; i < 1500; i++) { g.Step(); gas[k] = Mathf.Max(gas[k], g.Count(Mat.FungusGas)); } left[k] = g.Count(m); }
        Is("burning, " + left[1] + " of 480 left (wood " + left[0] + ")", left[1] < 380 && Mathf.Abs(left[0] - left[1]) < 130); Is("gas " + gas[1] + " (wood " + gas[0] + ")", gas[1] > 25 && gas[0] == 0);
        { var g = Box(100, 80); for (int x = 30; x < 70; x++) for (int y = 1; y < 9; y++) g.Set(x, y, Mat.FungusDust); int dust = g.Count(Mat.FungusDust), some = 0; g.Ignite(50, 8); for (int i = 0; i < 1200; i++) { g.Step(); some = Mathf.Max(some, g.Count(Mat.FungusGas)); } Is("dust burns, " + g.Count(Mat.FungusDust) + " of " + dust + ", gas " + some, g.Count(Mat.FungusDust) < dust && some > 10); }
        Bare(); app.bodies.Clear(); app.bodies.Drop(new Vector2(345, 40), 32, 32, Mat.Fungus); Fill(app.grid, Mat.Fungus, 400, 12, 460, 60); Go(40); app.grid.Detonate(430, 50, 45, Mat.Air, 0, Mat.Air); Go(60); Is("blown up it leaves " + app.grid.Count(Mat.FungusDust) + " of dust", app.grid.Count(Mat.FungusDust) < 10 && app.grid.Count(Mat.Fungus) < 2400);
        Add("fungus burns as wood, gives off its gas and crumbles into its dust", good, string.Join(", ", told));
    }

    void Backdrops()
    {
        // each paints in its time, is dark enough to play over, and changes nothing in the room
        var told = new List<string>(); bool good = Backdrop.All.Length == 7; int was = Backdrop.Chosen; double slowest = 0;
        Bare(); Go(3); app.Draw(); long plain = 0; for (int i = 0; i < App.W * App.H; i++) plain += app.grid.mat[i] * (i % 97 + 1);
        for (int n = 1; n < Backdrop.All.Length; n++)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew(); Backdrop.Chosen = n; Backdrop.Wait(); double took = clock.Elapsed.TotalMilliseconds; slowest = Math.Max(slowest, took); app.Draw(); app.Draw();
            double sum = 0; int over = 0, all = 0; var seen = new HashSet<int>(); for (int y = 60; y < 470; y += 3) for (int x = 100; x < 1000; x += 3) { var c = app.Seen(x, y); int light = (c.r * 3 + c.g * 6 + c.b) / 10; sum += light; if (light > 110) over++; all++; seen.Add(c.r << 16 | c.g << 8 | c.b); }
            double mean = sum / all; bool right = mean > 3 && mean < 40 && over < all * .02f && seen.Count > 25; good &= right; told.Add((right ? "" : "WRONG ") + Backdrop.All[n].name + " " + mean.ToString("0") + (over > 0 ? ", " + (over * 100f / all).ToString("0.0") + "% bright" : ""));
        }
        long after = 0; for (int i = 0; i < App.W * App.H; i++) after += app.grid.mat[i] * (i % 97 + 1);
        double Drawn() { var clock = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 20; i++) app.Draw(); return clock.Elapsed.TotalMilliseconds / 20; }
        double with = Drawn(); Backdrop.Chosen = 0; double without = Drawn(); Backdrop.Chosen = was;
        Add("six backdrops, dark enough to play over, that change nothing", good && after == plain, string.Join(", ", told) + " (light of 255); the slowest is painted in " + slowest.ToString("0") + " ms; the whole room is drawn in " + with.ToString("0.0") + " ms with one, " + without.ToString("0.0") + " without");

        // a game saved when the room was narrower opens in this one
        var old = new Cells(4700, App.H, 3); for (int x = 0; x < 4700; x++) for (int y = 0; y < 56; y++) old.Set(x, y, Mat.Rock); for (int x = 2000; x < 2100; x++) old.Set(x, 80, Mat.Gold); var file = new MemoryStream(); old.Write(new BinaryWriter(file)); file.Position = 0;
        var same = new byte[256]; for (int i = 0; i < 256; i++) same[i] = (byte)(i < Core.Material.All.Length ? i : 0); var now = new Cells(App.W, App.H, 3); now.Read(new BinaryReader(file), same); int gold = 0; for (int x = 2000; x < 2100; x++) if (now.Get(x, 80) == Mat.Gold) gold++;
        Add("a game saved in a narrower room opens in this one", gold == 100 && now.Get(5000, 40) == Mat.Rock && now.Get(5000, 100) == Mat.Air && now.Get(App.W - 1, 100) == Mat.Rock && file.Position == file.Length, "gold where it was " + gold + " of 100; new ground " + now.Get(5000, 40));
    }
}
