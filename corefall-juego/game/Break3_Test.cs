using Core;
using Engine;

// Lying is a moment and not a trap: with the key held he still gets up, and a boulder costs him by its blow, not by the seconds under it
partial class SelfTest
{
    void Break3()
    {
        // crawling down rough slopes, the key never let go
        int Out(int slope, System.Action more, out int gone) { Bare(); app.immortal = true; for (int x = 100; x < 700; x++) Fill(app.grid, Mat.Rock, x, 12, x, 12 + (x - 100) * slope / 100 + (slope > 0 ? x * 7919 >> 4 & 3 : 0)); app.player.MoveTo(600, 16 + 509 * slope / 100); more?.Invoke(); Go(5); app.player.Fell(-1); int from = app.player.Cx, n = 0; while (app.player.Down && n < 600) { app.Step(-1); n++; } gone = from - app.player.Cx; return n; }
        int flat = Out(0, null, out int a), gentle = Out(20, null, out int b), steep = Out(45, null, out int c);
        Add("with the key held he gets up, also down a slope", flat < 70 && gentle < 80 && steep < 80 && c < 40, "crawling on the flat he is up in " + flat + " steps, " + a + " cells on; down 11 degrees " + gentle + ", " + b + "; down 24 degrees " + steep + ", " + c);

        // a ball of rock of 33 comes down on him; after 24 steps he crawls out
        Bare(); app.immortal = true; app.player.MoveTo(390, 12); Round(Mat.Rock, 395, 133, 33); int n = 0; while (!app.player.Down && n++ < 200) app.Step(); Go(24); bool lies = app.player.Down;
        app.player.Took = 0; int shown = 0, steps = 0; app.bodies.harms.all.Clear(); while (app.player.Down && steps < 600) { app.Step(-1); steps++; shown = 0; foreach (var h in app.bodies.harms.all) if (h.who == app.player) shown += h.sum; }
        Add("crawling out from under a boulder costs little", lies && steps < 180 && shown >= 1 && shown <= 7, "out in " + steps + " steps, " + shown + " points");
        app.immortal = false;
    }
}
