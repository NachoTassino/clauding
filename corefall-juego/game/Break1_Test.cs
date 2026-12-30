using System;
using System.Collections.Generic;
using System.IO;
using Core;
using Engine;

// Lying, he always gets up again: with what is light on his back, on a raft that bobs, from beside what leans over him, out of a pit by its wall, and from a saved game
partial class SelfTest
{
    void Break1()
    {
        var wrong = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); }
        void Disc(int cx, int cy, int r) { var d = new Dictionary<(int x, int y), byte>(); for (int y = -r; y <= r; y++) for (int x = -r; x <= r; x++) if (x * x + y * y <= r * (r + 1)) d[(cx + x, cy + y)] = 100; app.bodies.Adopt(d, Mat.Rock); }
        void New(int y = 12) { Bare(); app.immortal = true; app.player.MoveTo(390, y); }
        int Lies(int most, int walk = 0, bool up = false) { int n = 0; for (; n < most && app.player.Down; n++) app.Step(walk, up); return n; }

        New(); app.player.Fell(1); Obj(Mat.Wood, (385, 24, 394, 29)); int bit = Lies(300); New(); app.player.Fell(1); Obj(Mat.Wood, (385, 24, 404, 43)); int crate = Lies(300), lap = Lap(app.bodies.list[0]);
        Is("under a splinter " + bit, bit < 100); Is("under a crate of 20 " + crate + ", " + lap + " cells of it in him", crate < 100 && lap == 0);
        New(); app.player.Fell(1); Obj(Mat.Rock, (380, 24, 411, 55)); int block = Lies(300); Is("he lifts a block of rock", block == 300);
        New(); Ground(Mat.Rock, (296, 12, 299, 81), (501, 12, 504, 81)); Ground(Mat.Water, (300, 12, 500, 60)); Obj(Mat.Wood, (350, 58, 440, 72)); app.player.MoveTo(390, 74); Go(200); app.player.Fell(1); int raft = Lies(300); Is("on a raft " + raft, raft < 120);
        New(); Disc(397, 138, 33); Go(60); bool under = app.player.Down; int beside = Lies(600); Is("beside a ball of rock " + beside, under && beside < 400);
        New(); Ground(Mat.Rock, (372, 12, 375, 91), (416, 12, 419, 91)); Disc(395, 80, 18); Go(60); under = app.player.Down; int pit = Lies(600, 1, true); Is("out of a pit with a boulder in it " + pit, under && pit < 300);
        // read again he lies as he lay, and is not struck twice
        New(); app.player.Fell(-1); Obj(Mat.Wood, (380, 24, 411, 55)); Go(40); var file = new MemoryStream(); app.Write(new BinaryWriter(file)); file.Position = 0; app.Read(new BinaryReader(file)); Is("read from a file he stands", app.player.Down && app.player.Falls == -1 && app.grid.Count(Mat.Actor) == 0);
        Add("lying, he gets up by himself or gets out", wrong.Count == 0, wrong.Count == 0 ? "steps: under a splinter " + bit + ", a crate of 20 " + crate + ", on a raft " + raft + ", beside a ball of rock " + beside + ", out of a pit under a boulder " + pit : "WRONG: " + string.Join("; ", wrong));
    }
}
