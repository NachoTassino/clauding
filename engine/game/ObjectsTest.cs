using System;
using System.Collections.Generic;
using Core;
using Engine;

// How objects roll, collide and fall by themselves, without the player (2026-12-24)
partial class SelfTest
{
    void Rolling()
    {
        void Bare(string _ = null) { this.Bare(); app.player.MoveTo(20, 12); }        // (far from him)
        float X(Bodies.Body b) => b.physics.position.x * 10; float Y(Bodies.Body b) => b.physics.position.y * 10;
        void Roll(Bodies.Body b, float v) { b.physics.linearVelocity = new Vector2(v, 0); b.physics.angularVelocity = -v / (b.shape.W / 20f) * Mathf.Rad2Deg; }
        var tool = app.tool; int size = app.radius; bool free = app.loose; var with = app.brush; app.loose = true; app.brush = Mat.Rock; app.Take(App.Tool.Draw);
        Bodies.Body Dot(int x, int r) { app.radius = r; app.Use(new Vector2(x, 12 + r), App.Tool.Draw); app.Finish(); var b = app.bodies.list[^1]; for (int i = 0; i < 20; i++) app.Step(); return b; }

        // a dot of any brush is round, a crate or a pot is not; and it weighs what it is made of
        string square = ""; float light = 1; foreach (int r in new[] { 3, 5, 8, 12, 16, 20, 25, 33, 40 }) { Bare(); var b = Dot(1000, r); if (!Bodies.Ball(b.shape, out _)) square += " " + r; light = Mathf.Min(light, 1 - Mathf.Abs(b.physics.mass / (b.shape.Count * Core.Material.All[(int)Mat.Rock].density / 100) - 1)); }
        Bare(); bool others = Bodies.Ball(Obj(Mat.Wood, (1000, 12, 1019, 31)).shape, out _) | Bodies.Ball(Obj(Mat.Rock, (1100, 12, 1130, 16), (1100, 17, 1104, 42), (1126, 17, 1130, 42)).shape, out _);
        Add("what is drawn with one dot of the brush is round, and weighs as much as its cells", square == "" && !others && light > .99f, "not round:" + square + "; a crate or a pot is: " + others + "; weight right to " + light.ToString("0.000"));

        // it rolls level, loses speed little by little and stops
        string told = ""; bool good = true;
        foreach (int r in new[] { 8, 33 })
        {
            Bare(); var b = Dot(1000, r); float y = Y(b), x = X(b), off = 0; Roll(b, 10); int steps = 0; for (; steps < 1200 && b.physics.awake; steps++) { app.Step(); off = Mathf.Max(off, Mathf.Abs(Y(b) - y)); }
            good &= off < .3f && steps < 1200 && X(b) - x > 100; told += "radius " + r + " at 10 m/s goes " + (X(b) - x).ToString("0") + " cells in " + steps + " steps, up and down " + off.ToString("0.00") + "; ";
        }
        Add("a ball rolls level and comes to a stop", good, told);

        // it pushes a crate away, and gets over a step only as high as its speed takes it
        Bare(); var ball = Dot(1000, 33); var crate = Obj(Mat.Wood, (1040, 12, 1071, 43)); float from = X(crate), high = 0, level = Y(ball); Roll(ball, 14); for (int i = 0; i < 240; i++) { app.Step(); high = Mathf.Max(high, Y(ball) - level); } float gone = X(crate) - from;
        Bare(); Ground(Mat.Rock, (1100, 12, 1300, 23)); ball = Dot(1050, 33); level = Y(ball); float over = 0; Roll(ball, 5); for (int i = 0; i < 300; i++) { app.Step(); over = Mathf.Max(over, Y(ball) - level); }
        Add("a heavy ball pushes a crate before it and does not climb it, nor a step", gone > 100 && high < 1 && over < 5.4f && X(ball) < 1100, "crate of 32 taken " + gone.ToString("0") + " cells, the ball up " + high.ToString("0.0") + "; on a step of 12 at 5 m/s up " + over.ToString("0.0") + ", its speed gives 5.4");

        // what is heavy is not thrown back by the light thing it falls on
        told = ""; good = true;
        foreach (int side in new[] { 0, 12 })
        {
            Bare(); crate = Obj(Mat.Wood, (1000, 12, 1019, 31)); app.radius = 33; app.Use(new Vector2(1010 + side, 130), App.Tool.Draw); app.Finish(); ball = app.bodies.list[^1]; float low = 999, up = 0; for (int i = 0; i < 90; i++) { app.Step(); if (Y(ball) < low) { low = Y(ball); up = 0; } up = Mathf.Max(up, Y(ball) - low); }
            good &= up < 12; told += (side == 0 ? "" : ", on its edge ") + up.ToString("0.0");
        }
        Add("a rock that falls on a crate does not bounce", good, "back up " + told + " cells");
        // the floor is made of blocks of 64 cells: what slides over it does not trip where they meet, nor where two objects lie side by side
        float tipped = 0, least = 999;
        foreach (bool terrain in new[] { true, false })
            for (int k = 0; k < 12; k++)
            {
                Bare(); if (!terrain) { Obj(Mat.Rock, (900, 12, 1023, 31)); Obj(Mat.Rock, (1024, 12, 1147, 31)); } crate = Obj(Mat.Wood, (996 + k, terrain ? 12 : 32, 1015 + k, terrain ? 31 : 51)); for (int i = 0; i < 20; i++) app.Step();
                from = X(crate); crate.physics.linearVelocity = new Vector2(8, 0); for (int i = 0; i < 40; i++) { app.Step(); tipped = Mathf.Max(tipped, Mathf.Abs(crate.physics.rotation.degrees)); } least = Mathf.Min(least, X(crate) - from);
            }
        Add("a crate slides over the seams of the floor without tripping", tipped < 1 && least > 14, "tipped " + tipped.ToString("0.0") + " degrees, the shortest slide " + least.ToString("0.0") + " cells of 15");
        app.Take(tool); app.radius = size; app.loose = free; app.brush = with;
    }
}
