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
        void Set() { Bare(); app.bodies.Clear(); app.player.MoveTo(400, 12); app.dark = true; app.sight = new Sight(App.W, App.H); }
        void Look(float degrees) { app.sight.LookAtOnce(new Vector2(MathF.Cos(degrees * MathF.PI / 180), MathF.Sin(degrees * MathF.PI / 180))); app.Draw(); }
        const int X = 405, Y = 35;                                       // his eyes
        float Seen(float degrees, float far) => app.sight.Seen(X + Mathf.RoundToInt(MathF.Cos(degrees * MathF.PI / 180) * far), Y + Mathf.RoundToInt(MathF.Sin(degrees * MathF.PI / 180) * far));

        // 160 degrees, 80 to each side, less and less towards the edge; and the same wherever he looks
        Set(); foreach (float to in new[] { 0f, 180f, 60f, 120f }) { Look(to); foreach (int side in new[] { 1, -1 }) { if (to is 0 or 180 && (to == 0 ? side : -side) < 0) continue; Is("looking at " + to + ", " + side + " side", Seen(to, 150) > .99f && Seen(to + 40 * side, 60) > .99f && Seen(to + 76 * side, 60) is > .05f and < .99f && Seen(to + 84 * side, 60) == 0 && Seen(to + 90 * side, 60) == 0 && Seen(to + 180, 20) == 0); } }
        Look(0); float last = 9; for (int a = 0; a <= 90; a += 2) { float now = app.sight.Known(0, 0) + Seen(a, 100); Is("less at " + a, now <= last + .01f); last = now; }
        End("he sees 160 degrees about where he looks, and less towards the edge", "80 to each side, nothing over his head or behind");

        // an actor ahead is there; behind him, or behind a wall, the picture is the same as if there were none
        Color32[] Picture() { Look(0); for (int i = 0; i < 25; i++) app.Draw(); return (Color32[])app.pixels.Clone(); }
        int Differ(Color32[] a, Color32[] b, int x0, int x1) { int n = 0; for (int y = 14; y < 70; y++) for (int x = x0; x < x1; x++) { int i = y * App.W + x; if (Mathf.Abs(a[i].r - b[i].r) + Mathf.Abs(a[i].g - b[i].g) + Mathf.Abs(a[i].b - b[i].b) > 24) n++; } return n; }
        void Seat(int x) { app.Put(new Vector2(x, 27), Prop.Dummy); Go(30); }
        void Learn() { app.sight.LookAtOnce(Vector2.left); for (int i = 0; i < 25; i++) app.Draw(); }
        Set(); Learn(); var none = Picture(); Set(); Seat(470); Seat(330); Learn(); var some = Picture(); var him = app.bodies.list[0]; int ahead = Differ(none, some, him.x0, him.x1 + 1), behind = Differ(none, some, 300, 380);
        Is("ahead " + ahead + " of " + him.cells.Count, ahead > him.cells.Count / 2); Is("behind " + behind, behind == 0); Is("he can be told about", app.Named(330, 27) != null);
        Set(); Fill(app.grid, Mat.Rock, 440, 12, 452, 90); none = Picture(); Set(); Fill(app.grid, Mat.Rock, 440, 12, 452, 90); Seat(490); some = Picture(); int through = Differ(none, some, 460, 520); Is("through a wall " + through, through == 0);
        Set(); Fill(app.grid, Mat.Glass, 440, 12, 441, 90); none = Picture(); Set(); Fill(app.grid, Mat.Glass, 440, 12, 441, 90); Seat(490); some = Picture(); int glass = Differ(none, some, 460, 520); Is("through glass " + glass, glass > him.cells.Count / 2);
        End("an actor is seen ahead and through glass, not behind him nor through a wall", ahead + " cells ahead, " + glass + " through glass");

        // the same for what is shot
        int Shot(int x) { none = Picture(); app.shots.Launch(app.grid, new Vector2(x, 40), Vector2.right, 0, Projectile.Sphere, 1); some = Picture(); app.shots = new Shots(); return Differ(none, some, x - 12, x + 12); }
        Set(); Learn(); int front = Shot(480), rear = Shot(320); Is("ahead " + front, front > 4); Is("behind " + rear, rear == 0); End("what is shot is seen ahead and not behind him", front + " cells ahead");

        // what he never saw is black; what he saw stays, dimmer, and what moves there is seen to
        Set(); Fill(app.grid, Mat.Rock, 300, 12, 340, 40); Look(0); Is("black where he has not looked", Light(320, 30) == 0 && Light(250, 60) == 0); Learn(); int looked = Light(338, 30); Picture(); int kept = Light(338, 30); Is("it stays: " + looked + ", " + kept, kept > 20 && kept < looked);
        app.bodies.Drop(new Vector2(320, 100), Prop.Crate); Go(1); some = Picture(); var crate = app.bodies.list[0]; int cx = (crate.x0 + crate.x1) / 2, cy = (crate.y0 + crate.y1) / 2, there = Light(cx, cy); Go(60); Picture(); int gone = Light(cx, cy), fell = Light((crate.x0 + crate.x1) / 2, (crate.y0 + crate.y1) / 2); Is("a crate that falls behind him: " + there + " " + gone + " " + fell, crate.y1 < cy && fell > 20 && there != gone);
        // and lava shines there without being looked at
        Fill(app.grid, Mat.Lava, 344, 12, 352, 14); for (int i = 0; i < 20; i++) app.Draw(); int by = Light(338, 30); Is("lava lights it: " + kept + " to " + by, by > kept * 1.3f);
        End("what he never saw is black; what he saw stays in view, with what moves and shines there", "the light on a wall: " + looked + " looked at, " + kept + " after, " + by + " by lava");

        // saved with the rest
        InFolder(() => { var known = (byte[])app.sight.known.Clone(); app.Save(true); app.Reset(); app.dark = false; Is("read", app.Load()); int off = 0; for (int i = 0; i < known.Length; i++) if (known[i] != app.sight.known[i]) off++; Is(off + " cells differ", off == 0 && app.dark); });
        app.Reset(); int left = 0; foreach (byte k in app.sight.known) left += k; Is("a new room is not known", left == 0); End("what he has explored is saved, and a new room begins unknown", "the same");

        // dead he sees nothing, and what it takes, for a window
        app.dark = true; app.player.MoveTo(400, 60); for (int i = 0; i < 90; i++) app.sight.Look(Vector2.right, false, 1 / 60f); app.Draw(); Is("dead", app.sight.Seen(460, 80) == 0); Look(0);
        var took = new List<double>(); var spare = new Color32[App.W * App.H]; for (int i = 0; i < 80; i++) { var clock = System.Diagnostics.Stopwatch.StartNew(); app.sight.Work(app.grid, 405, 83, app.bodies.list); app.sight.Lay(spare, app.grid, app.glow, 0, 900); took.Add(clock.Elapsed.TotalMilliseconds); } took.Sort(); Is("half take over " + took[40].ToString("0.0") + " ms", took[40] < 5);
        End("dead he sees nothing; and it is quick", "half in less than " + took[40].ToString("0.0") + " ms");
        app.dark = false; Backdrop.Chosen = back; app.Reset();
    }
}
