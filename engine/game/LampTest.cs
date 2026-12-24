using System;
using System.Collections.Generic;
using System.IO;
using Core;
using Engine;

// The lamps and the backdrops: that each lamp hangs where it should, gives light of its colour and falls when it has nothing to hang from; and that a
// backdrop is only a picture
partial class SelfTest
{
    void Lamps()
    {
        var wrong = new List<string>(); int fixed_ = 0; float least = 1; string dim = "";
        foreach (var p in Prop.Lamps)
        {
            Bare(); app.bodies.Clear(); Fill(app.grid, Mat.Rock, 300, 12, 306, 120); Fill(app.grid, Mat.Rock, 300, 115, 420, 120); app.player.MoveTo(700, 12);
            var b = app.Put(new Vector2(345, 60), p); if (b == null) { wrong.Add(p.name + " not put"); continue; }
            Go(5); var at = b.physics.position; Go(80); bool stays = p.mount == Prop.Mount.None ? !b.hung : b.hung && (b.physics.position - at).magnitude < .001f; if (!stays) wrong.Add(p.name + " does not stay"); if (b.hung) fixed_++;
            bool touches = p.mount switch { Prop.Mount.Ceiling => b.y1 == 114, Prop.Mount.Floor => b.y0 == 12, Prop.Mount.Wall => b.x0 == 307, _ => true }; if (!touches) wrong.Add(p.name + " touches nothing: " + b.x0 + "-" + b.x1 + ", " + b.y0 + "-" + b.y1);
            if (b.cells.Count != b.shape.Count) wrong.Add(p.name + " holds " + b.cells.Count + " of " + b.shape.Count);
            // its light, at its brightest: beside it, and of its colour; and none once it is gone
            float light = 0; Color32 tint = default; for (int i = 0; i < 60; i++) { app.Step(); app.Draw(); int x = b.x1 + 7, y = p.mount == Prop.Mount.Floor && b.y1 > 40 ? b.y1 - 4 : (b.y0 + b.y1) / 2; if (app.glow.At(x, y) > light) { light = app.glow.At(x, y); tint = app.glow.Tint(x, y); } }
            if (light < least) (least, dim) = (light, p.name); var c = p.shed; if (light < .17f) wrong.Add(p.name + " gives " + light.ToString("0.00"));
            if (c.r > c.b + .4f && tint.r < tint.b + 60 || c.b > c.r + .4f && tint.b < tint.r + 60 || c.g > c.r + .4f && tint.g < tint.r + 60) wrong.Add(p.name + " is of another colour: " + tint.r + " " + tint.g + " " + tint.b);
            // without what holds it, it falls, and shines still
            if (p.mount == Prop.Mount.None) continue; float high = b.physics.position.y;
            if (p.mount == Prop.Mount.Floor) app.bodies.Loosen(b); else { Fill(app.grid, Mat.Air, 300, 12, 306, 120); Fill(app.grid, Mat.Air, 300, 115, 420, 120); } Go(90); if (b.hung || p.mount != Prop.Mount.Floor && app.bodies.list.Contains(b) && b.physics.position.y > high - 2) wrong.Add(p.name + " hangs from nothing");
        }
        Add("each of the twenty lamps hangs where it should, gives its light and falls without support", wrong.Count == 0 && Prop.Lamps.Length == 20 && fixed_ == 18, wrong.Count == 0 ? Prop.Lamps.Length + " lamps, " + fixed_ + " fixed; the faintest " + dim + ", " + least.ToString("0.00") : "WRONG: " + string.Join("; ", wrong));

        // a shot, an explosion and a stone bring it down; the hand takes it; and what it is comes back from a saved game
        Bodies.Body Up(string name = "Lámpara de mina") { Bare(); app.bodies.Clear(); Fill(app.grid, Mat.Rock, 300, 100, 420, 106); app.player.MoveTo(700, 12); var b = app.Put(new Vector2(345, 60), Prop.Any(name)); Go(5); return b; }
        var a = Up(); int mid = (a.y0 + a.y1) / 2; app.shots.Launch(app.grid, new Vector2(300, mid), Vector2.right, 0, Projectile.Bolt, 1); Go(20); bool shot = !a.hung;
        a = Up(); app.grid.Detonate(345, 60, 45, Mat.Air, 0, Mat.Fire); Go(5); bool blown = !a.hung;
        a = Up(); var stone = Obj(Mat.Rock, (300, mid - 8, 312, mid + 4)); stone.physics.linearVelocity = new Vector2(14, 3); Go(20); bool struck = !a.hung;
        a = Up(); app.Take(App.Tool.Hand); app.Use(new Vector2(345, mid), App.Tool.Hand); bool taken = !a.hung || app.bodies.Holding(345, mid) == null; app.Finish(); app.Take(App.Tool.Draw);
        a = Up("Reflector de pared"); Fill(app.grid, Mat.Rock, 380, 12, 386, 99); app.bodies.Remove(a); a = app.Put(new Vector2(360, 60), Prop.Any("Reflector de pared")); Go(3); int right = a.x1; var file = new MemoryStream(); app.Write(new BinaryWriter(file)); file.Position = 0; app.Read(new BinaryReader(file)); Go(20);
        a = app.bodies.list.Find(b => b.prop?.name == "Reflector de pared"); bool back = a != null && a.hung && a.turned && a.x1 == right && right == 379;
        Add("a shot, a blast, a stone and the hand bring a lamp down, and a saved one hangs still", shot && blown && struck && taken && back, "shot " + shot + ", blast " + blown + ", stone " + struck + ", hand " + taken + ", saved " + back);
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
            double mean = sum / all; bool right = mean > 5 && mean < 60 && over < all * .08f && seen.Count > 60; good &= right; told.Add((right ? "" : "WRONG ") + Backdrop.All[n].name + " " + mean.ToString("0") + (over > 0 ? ", " + (over * 100f / all).ToString("0.0") + "% bright" : ""));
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
