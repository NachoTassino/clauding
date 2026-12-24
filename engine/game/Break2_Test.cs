using System.Collections.Generic;
using Core;
using Engine;

// What was found by throwing everything at him: a boulder that catches only his head, and something light on him once he lies
partial class SelfTest
{
    void Break2()
    {
        // the corner of his head is the first of him that a boulder flying over the ground touches: that is a blow too
        int Clipped(int up, float speed)
        {
            Bare(); app.immortal = false; app.player.MoveTo(390, 12); var d = new Dictionary<(int x, int y), byte>(); const int r = 33; for (int y = -r; y <= r; y++) for (int x = -r; x <= r; x++) if (x * x + y * y <= r * (r + 1)) d[(353 + x, 45 + up + y)] = 100;
            app.bodies.Adopt(d, Mat.Rock); app.bodies.list[0].physics.linearVelocity = new Vector2(speed, 0); Go(12); return Player.Full - app.player.Health;
        }
        int slow = Clipped(16, 12), fast = Clipped(16, 25), top = Clipped(24, 25);
        Add("a boulder that catches him by the head hurts him, the faster the more", slow > 15 && fast > slow && top > 15, "at 12 m/s " + slow + ", at 25 " + fast + ", higher up " + top);

        // felled, with something on him that he could bear on his head, he gets up under it; and not under a block of rock
        string told = ""; bool good = true;
        foreach (var (m, size) in new[] { (Mat.Wood, 8), (Mat.Wood, 20), (Mat.Wood, 32), (Mat.Rock, 32) })
        {
            Bare(); app.immortal = true; app.player.MoveTo(390, 12); app.player.Fell(1); var b = Obj(m, (395 - size / 2, 13, 394 + size / 2, 12 + size)); int n = 0; float spins = 0;
            for (; n < 300 && app.player.Down; n++) { app.Step(); spins = Mathf.Max(spins, Mathf.Abs(b.physics.angularVelocity)); }
            good &= m == Mat.Rock ? app.player.Down : n < 180 && spins < 60 && Lap(b) == 0; told += m + " " + size + (app.player.Down ? ": lies" : ": up in " + n) + "; ";
        }
        Add("he heaves off what he could bear, and no more", good, told); app.immortal = false;
    }
}
