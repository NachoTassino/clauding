using System;
using System.IO;
using Core;
using Engine;

// What comes at the player: by its weight it is stopped, pushes him, or brings him down and goes over him; and he always gets out
partial class SelfTest
{
    void Clashes()
    {
        Bodies.Body Rolling(Mat m, int r, float speed) { Bare(); app.immortal = true; app.player.MoveTo(390, 12); var d = new System.Collections.Generic.Dictionary<(int x, int y), byte>(); for (int y = -r; y <= r; y++) for (int x = -r; x <= r; x++) if (x * x + y * y <= r * (r + 1)) d[(380 - r + x, 12 + r + y)] = 100; app.bodies.Adopt(d, m); var b = app.bodies.list[0]; app.Step(); b.physics.linearVelocity = new Vector2(speed, 0); b.physics.angularVelocity = -speed * 10 / r * Mathf.Rad2Deg; return b; }
        Bodies.Body Sliding(int size, float speed) { Bare(); app.immortal = true; app.player.MoveTo(390, 12); var b = Obj(Mat.Wood, (389 - size, 12, 388, 11 + size)); app.Step(); b.physics.linearVelocity = new Vector2(speed, 0); return b; }
        float Rises(Bodies.Body b, int steps, out int down) { float low = 999, most = 0; down = 0; for (int i = 0; i < steps; i++) { app.Step(); float y = b.physics.position.y * 10; low = Mathf.Min(low, y); most = Mathf.Max(most, y - low); if (app.player.Down) down++; } return most; }

        // a ball of rock goes over him, whether it rolls or falls on his head, and does not climb him
        string told = ""; bool good = true;
        foreach (float speed in new[] { 3f, 7, 15 }) { var ball = Rolling(Mat.Rock, 33, speed); float up = Rises(ball, 400, out int down); good &= up < 2 && down > 20; told += "at " + speed + " m/s it rises " + up.ToString("0.0") + ", he lies " + down + " steps; "; }
        var fallen = Rolling(Mat.Rock, 33, 0); fallen.physics.position = new Vector2(39.7f, 9); fallen.physics.linearVelocity = Vector2.zero; Go(120); bool under = app.player.Down && fallen.physics.position.y * 10 < 47;
        // saved like that he is under it when it is read, and crawls out
        var file = new MemoryStream(); app.Write(new BinaryWriter(file)); file.Position = 0; app.Read(new BinaryReader(file)); app.Step(); bool still = app.player.Down; int steps = 0; for (; steps < 600 && app.player.Down; steps++) app.Step(-1); int left = Lap(app.bodies.list[0]);
        Add("a ball of rock crushes him and does not climb him, and he crawls out, also from a saved game", good && under && still && steps < 400 && left == 0, told + "fallen on him: " + (under ? "over him" : "NOT over him") + ", read again " + (still ? "too" : "NOT") + "; out in " + steps + " steps, " + left + " cells in him");

        // a crate of 20 he stops, one of 32 pushes him, and neither brings him down
        int Pushed(int size, out int down) { Sliding(size, 10); Rises(app.bodies.list[0], 120, out down); return app.player.Cx - 390; }
        int little = Pushed(20, out int one), much = Pushed(32, out int two);
        Add("he stops a small crate and a large one pushes him", little <= 5 && much >= 8 && much < 30 && one + two == 0, "at 10 m/s one of 20 moves him " + little + ", one of 32 " + much);
        // on his head he bears one of 32, not one of rock
        Bare(); app.player.MoveTo(390, 12); var crate = Obj(Mat.Wood, (380, 45, 411, 76)); Rises(crate, 300, out one); float at = crate.physics.position.y * 10; Bare(); app.player.MoveTo(390, 12); Rises(Obj(Mat.Rock, (380, 45, 411, 76)), 300, out two);
        Add("he bears a crate on his head, not a block of rock", one == 0 && at > 52 && two > 100, "the crate at " + at.ToString("0") + ", under the rock " + two + " steps");
        // in the air it takes him along, by what each weighs
        float Flies(int size) { Bare(); app.player.MoveTo(390, 90); var b = Obj(Mat.Wood, (388 - size, 92, 387, 91 + size)); b.physics.linearVelocity = new Vector2(10, 0); Go(5); return app.player.Vx * 6; }
        float light = Flies(20), heavy = Flies(32); Add("in the air it pushes him by its weight", light > 2.5f && light < 6 && heavy > light + 1 && heavy < 8, "at 10 m/s one of 20 gives him " + light.ToString("0.0") + " m/s, one of 32 " + heavy.ToString("0.0"));
        app.immortal = false;
    }
}
