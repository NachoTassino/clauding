using System;
using System.Collections.Generic;
using System.IO;
using Core;
using Engine;

// The dark: what he sees and what he does not, what stays in view once seen, and what it takes
partial class SelfTest
{
    void Sighted()
    {
        var wrong = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); }
        void End(string name, string how) { Add(name, wrong.Count == 0, wrong.Count == 0 ? how : "WRONG: " + string.Join(", ", wrong)); wrong.Clear(); }
        Color32 At(int x, int y) => app.pixels[y * App.W + x]; int Light(int x, int y) { var c = At(x, y); return c.r + c.g + c.b; }
        int back = Backdrop.Chosen; Backdrop.Chosen = 0; var cone = app.sight;
        void Set() { Bare(); app.bodies.Clear(); app.player.MoveTo(400, 12); app.dark = true; app.sight = new Sight(App.W, App.H); app.glow.Out(); }
        void Look(float degrees) { app.sight.LookAtOnce(new Vector2(MathF.Cos(degrees * MathF.PI / 180), MathF.Sin(degrees * MathF.PI / 180))); app.Draw(); }
        const int X = 405, Y = 12 + Player.Tall - 5;                                       // his eyes
        float Seen(float degrees, float far) => app.sight.Seen(X + Mathf.RoundToInt(MathF.Cos(degrees * MathF.PI / 180) * far), Y + Mathf.RoundToInt(MathF.Sin(degrees * MathF.PI / 180) * far));

        Is("no day in the room to try things in", Sight.ground == null);
        // 160 degrees, 80 to each side, less and less towards the edge; and the same wherever he looks
        Set(); foreach (float to in new[] { 0f, 180f, 60f, 120f }) { Look(to); foreach (int side in new[] { 1, -1 }) { if (to is 0 or 180 && (to == 0 ? side : -side) < 0 || to is 60 or 120 && (to == 60 ? side : -side) < 0) continue; Is("looking at " + to + ", " + side + " side", Seen(to, 150) > .99f && Seen(to + 40 * side, 120) > .99f && Seen(to + 76 * side, 120) is > .05f and < .99f && Seen(to + 84 * side, 120) == 0 && Seen(to + 90 * side, 120) == 0 && Seen(to + 180, 120) == 0); } }
        Look(0); float last = 9; for (int a = 0; a <= 90; a += 2) { float now = app.sight.Known(0, 0) + Seen(a, 100); Is("less at " + a, now <= last + .01f); last = now; }
        End("he sees 160 degrees about where he looks, and less towards the edge", "80 to each side, nothing over his head or behind");

        // and all that is within 90 cells of him, behind him and over him too, but not through a wall; noticed, not looked at: who only moves unseen goes on moving there
        Set(); foreach (float to in new[] { 0f, 180f, 60f }) { Look(to); foreach (int off in new[] { 90, 135, 180, 225, 270 }) { float at = to + off; if (MathF.Sin(at * MathF.PI / 180) < -.2f) continue; Is("about him, looking at " + to + ", at " + off + ": " + Seen(at, 70) + ", " + Seen(at, 96), Seen(at, 30) > .99f && Seen(at, 70) > .99f && Seen(at, 96) == 0); } }
        Look(0); Is("noticed is not looked at", app.sight.Looks(X - 60, Y, true) > .9f && app.sight.Looks(X - 60, Y, true, false) == 0 && app.sight.Looks(X + 60, Y, true, false) > .9f); Set(); Fill(app.grid, Mat.Rock, 360, 12, 368, 200); Look(0); Is("through a wall behind him", Seen(180, 30) > .99f && Seen(180, 70) == 0);
        End("he notices all that is within 90 cells of him, wherever he looks", "in five ways about him, and not through a wall");

        // an actor ahead is there; behind him, or behind a wall, the picture is the same as if there were none
        Color32[] Picture() { Look(0); for (int i = 0; i < 25; i++) app.Draw(); return (Color32[])app.pixels.all.Clone(); }
        int Differ(Color32[] a, Color32[] b, int x0, int x1) { int n = 0; for (int y = 14; y < 70; y++) for (int x = x0; x < x1; x++) { int i = y * App.W + x; if (Mathf.Abs(a[i].r - b[i].r) + Mathf.Abs(a[i].g - b[i].g) + Mathf.Abs(a[i].b - b[i].b) > 24) n++; } return n; }
        void Seat(int x) { app.Put(new Vector2(x, 27), Prop.Dummy); Go(30); }
        void Learn() { app.sight.LookAtOnce(Vector2.left); for (int i = 0; i < 25; i++) app.Draw(); }
        Set(); Learn(); var none = Picture(); Set(); Seat(470); Seat(280); Learn(); var some = Picture(); var him = app.bodies.list[0]; int ahead = Differ(none, some, him.x0, him.x1 + 1), behind = Differ(none, some, 255, 305);
        Is("ahead " + ahead + " of " + him.cells.Count, ahead > him.cells.Count / 2); Is("behind " + behind, behind == 0); Is("he can be told about", app.Named(280, 27) != null);
        Set(); Fill(app.grid, Mat.Rock, 440, 12, 452, 90); none = Picture(); Set(); Fill(app.grid, Mat.Rock, 440, 12, 452, 90); Seat(490); some = Picture(); int through = Differ(none, some, 460, 520); Is("through a wall " + through, through == 0);
        Set(); Fill(app.grid, Mat.Glass, 440, 12, 441, 90); none = Picture(); Set(); Fill(app.grid, Mat.Glass, 440, 12, 441, 90); Seat(490); some = Picture(); int glass = Differ(none, some, 460, 520); Is("through glass " + glass, glass > him.cells.Count / 2);
        End("an actor is seen ahead and through glass, not far behind him nor through a wall", ahead + " cells ahead, " + glass + " through glass");

        // the same for what is shot
        int Shot(int x) { none = Picture(); app.shots.Launch(app.grid, new Vector2(x, 40), Vector2.right, 0, Projectile.Sphere, 1); some = Picture(); app.shots = new Shots(); return Differ(none, some, x - 12, x + 12); }
        Set(); Learn(); int front = Shot(480), rear = Shot(280); Is("ahead " + front, front > 4); Is("behind " + rear, rear == 0); End("what is shot is seen ahead and not far behind him", front + " cells ahead");

        // round the edge of a wall: half at 18 degrees into its shadow, and nothing a little further in. An actor there is not seen: it is not in a straight line
        Set(); Fill(app.grid, Mat.Rock, 440, 12, 446, 60); none = Picture(); float Into(float degrees, float far) { float a = MathF.Atan2(60 - Y, 440 - X) - degrees * MathF.PI / 180; return app.sight.Known(440 + Mathf.RoundToInt(MathF.Cos(a) * far), 60 + Mathf.RoundToInt(MathF.Sin(a) * far)); }
        float whole = Into(-4, 120), some9 = Into(9, 120), half = Into(17, 120), little = Into(21, 120), nothing = Into(27, 120); string fall = whole.ToString("0.00") + ", " + some9.ToString("0.00") + ", " + half.ToString("0.00") + ", " + little.ToString("0.00") + ", " + nothing.ToString("0.00");
        Is(fall, whole > .95f && some9 is > .6f and < .85f && half is > .4f and < .65f && little < half - .1f && nothing == 0);
        for (int off = 0; off < 60; off++) if (Into(off * .5f, 120) > Into(off * .5f - .5f, 120) + .05f) Is("brighter further in, at " + off * .5f, false);
        Set(); Fill(app.grid, Mat.Rock, 440, 12, 446, 60); Fill(app.grid, Mat.Rock, 500, 12, 530, 66); app.Put(new Vector2(515, 81), Prop.Dummy); Go(30); some = Picture(); him = app.bodies.list[0]; int hx = (him.x0 + him.x1) / 2, hy = him.y1 - 3;
        Is("where he stands is half seen: " + app.sight.Known(hx, hy), app.sight.Known(hx, hy) > .3f); Is("the actor there: " + app.sight.Seen(hx, hy), app.sight.Seen(hx, hy) == 0);
        End("round an edge he sees half at 18 degrees into the shadow, and then nothing; but no actor there", fall);

        // all that he saw or lit is kept, however far; and what shines shows the place by itself, behind him and behind a wall
        Set(); Picture(); float far300 = app.sight.Known(X + 300, Y + 60); Learn(); Is("kept far off: " + far300 + ", " + app.sight.Known(X + 300, Y + 60), far300 > .9f && app.sight.Known(X + 300, Y + 60) == far300);
        Set(); Fill(app.grid, Mat.Rock, 330, 12, 336, 200); Fill(app.grid, Mat.Lava, 250, 12, 262, 15); app.Put(new Vector2(290, 27), Prop.Dummy); Go(30); Picture(); Is("by lava: " + app.sight.Known(270, 30), app.sight.Known(270, 30) > .5f); Is("the actor by it", app.sight.Seen(290, 27) == 0);
        Set(); Picture(); Is("black before", app.sight.Known(200, 100) == 0); app.shots.Launch(app.grid, new Vector2(280, 100), Vector2.left, 0, Projectile.Sphere, 1); for (int i = 0; i < 90; i++) { app.shots.list.ForEach(s => s.at = new Vector2(280 - i, 100)); app.Draw(); } float flown = app.sight.Known(230, 100); app.shots = new Shots(); Is("by a shot: " + flown, flown > .5f);
        End("what he saw stays, however far, and what shines shows the place by itself, but not who is there", "300 cells off " + far300.ToString("0.00") + ", under a shot behind him " + flown.ToString("0.00"));

        // there is no end to how far he sees, if there is light: an actor by lava 700 cells off, and not one in the dark; what shines by itself always, what does not only by a light
        Set(); Fill(app.grid, Mat.Lava, 1110, 12, 1130, 14); Fill(app.grid, Mat.Rock, 1131, 12, 1134, 20); app.Put(new Vector2(1095, 27), Prop.Dummy); app.Put(new Vector2(890, 27), Prop.Dummy); Go(20); Picture(); float litFar = app.sight.Seen(1095, 30), darkFar = app.sight.Seen(890, 30);
        Is("an actor by a light far off: " + litFar, litFar > .9f); Is("one in the dark: " + darkFar, darkFar == 0); Is("a shot that shines", app.sight.Seen(890, 100, true) > .9f && app.sight.Seen(890, 100) == 0 && app.sight.Seen(200, 100, true) == 0);
        Fill(app.grid, Mat.Rock, 800, 12, 810, 480); Picture(); Is("behind a wall", app.sight.Seen(1095, 30) == 0 && app.sight.Seen(890, 100, true) == 0);
        End("he sees what is lit however far, and what is not no further than before", "an actor by lava 690 cells off");

        // out of the picture what is lit is learnt as well, above and below as to the sides, and no further than asked
        Set(); float Out(int x, int y, int y0, int y1) { app.sight = new Sight(App.W, App.H); app.sight.LookAtOnce(Vector2.right); app.sight.Work(app.grid, 1400, 200, app.bodies.list, app.glow, 1000, 1854, 0, App.H); for (int i = 0; i < 40; i++) { app.glow.Lamp(x, y, new Vector3(1, .8f, .5f)); app.glow.Work(app.grid, 146, y0, 2708, y1); app.sight.Learn(app.glow, 146, y0, 2708, y1, 1000, 1854, 0, App.H); } app.glow.Out(); return app.sight.Known(x + 6, y + 6); }
        float left_ = Out(300, 250, 0, App.H), right_ = Out(2500, 250, 0, App.H), above = Out(300, 440, 0, App.H), cut = Out(300, 440, 0, 300); Is("out of the picture: " + left_ + ", " + right_ + ", " + above + ", not asked " + cut, left_ > .5f && right_ > .5f && above > .5f && cut == 0);
        End("what is lit out of the picture is learnt too, in the nine windows about it", "700 cells to each side of it");

        // what he never saw is black; what he saw stays, dimmer, and what moves there is seen to
        Set(); Fill(app.grid, Mat.Rock, 300, 12, 340, 40); Look(0); Is("black where he has not looked", Light(306, 30) == 0 && Light(250, 60) == 0); Learn(); int looked = Light(338, 30); Picture(); int kept = Light(338, 30); Is("it stays: " + looked + ", " + kept, kept > 20 && kept < looked);
        app.bodies.Drop(new Vector2(320, 100), Prop.Crate); Go(1); some = Picture(); var crate = app.bodies.list[0]; int cx = (crate.x0 + crate.x1) / 2, cy = (crate.y0 + crate.y1) / 2, there = Light(cx, cy); Go(60); Picture(); int gone = Light(cx, cy), fell = Light((crate.x0 + crate.x1) / 2, (crate.y0 + crate.y1) / 2); Is("a crate that falls behind him: " + there + " " + gone + " " + fell, crate.y1 < cy && fell > 10 && there != gone);
        // and lava shines there without being looked at
        Fill(app.grid, Mat.Lava, 344, 12, 352, 14); for (int i = 0; i < 20; i++) app.Draw(); int by = Light(338, 30); Is("lava lights it: " + kept + " to " + by, by > kept * 1.3f);
        End("what he never saw is black; what he saw stays in view, with what moves and shines there", "the light on a wall: " + looked + " looked at, " + kept + " after, " + by + " by lava");

        // saved with the rest
        InFolder(() => { var known = (byte[])app.sight.known.Clone(); app.Save(true); app.Reset(); app.dark = false; Is("read", app.Load()); int off = 0; for (int i = 0; i < known.Length; i++) if (known[i] != app.sight.known[i]) off++; Is(off + " cells differ", off == 0 && app.dark); });
        // and when the disk does not take it, that is said, and what was saved is as it was
        InFolder(() => { app.Save(true); string at = System.IO.Path.Combine(Game.Folder, App.Slot), aside = at + ".new"; long was = new System.IO.FileInfo(at).Length; System.IO.Directory.CreateDirectory(aside); bool refused = !app.Save(true) && app.unsaved_; System.IO.Directory.Delete(aside); Is("refused", refused && new System.IO.FileInfo(at).Length == was); Is("and then taken", app.Save(true) && !app.unsaved_); });
        app.Reset(); int left = 0; foreach (byte k in app.sight.known) left += k; Is("a new room is not known", left == 0); End("what he has explored is saved, and a new room begins unknown", "the same");

        // dead he sees nothing, and what it takes, for a window
        app.dark = true; app.player.MoveTo(400, 60); for (int i = 0; i < 90; i++) app.sight.Look(Vector2.right, false, 1 / 60f); app.Draw(); Is("dead", app.sight.Seen(460, 80) == 0); Look(0);
        var took = new List<double>(); var spare = new Color32[App.W * App.H]; var masks = new Color32[900 * App.H]; for (int i = 0; i < 80; i++) { var clock = System.Diagnostics.Stopwatch.StartNew(); app.sight.Work(app.grid, 405, 83, app.bodies.list, app.glow, 0, 900, 0, App.H); app.sight.Mask(app.glow, 0, 900, 0, App.H, masks, 900); app.sight.Lay(spare, app.grid, app.glow, 0, 900, 0, App.H, masks, 900); took.Add(clock.Elapsed.TotalMilliseconds); } took.Sort(); Is("half take over " + took[40].ToString("0.0") + " ms", took[40] < 5);
        End("dead he sees nothing; and it is quick", "half in less than " + took[40].ToString("0.0") + " ms");
        app.dark = false; Backdrop.Chosen = back; app.Reset();
    }
}
