using System;
using System.Collections.Generic;
using Core;
using Engine;

// The checks of what a blow or a fall does to dummies, barrels and the player
public partial class SelfTest
{
    void Blowing() { BlowTable(); BlowsOnce(); BarrelBlows(); BarrelsHandled(); Survived(); Falling(); }

    int Shown(object who) { int n = 0; foreach (var o in app.bodies.harms.all) if (o.who == who) n += o.sum; return n; }
    Bodies.Body Target() { Bare(); var d = app.bodies.Drop(new Vector2(400, 24), Prop.Dummy); app.Step(); return d; }
    static Bodies.Body Newest(List<Bodies.Body> l) => l[l.Count - 1];
    Bodies.Body Round(Mat m, int x, int y, int r)
    {
        var d = new Dictionary<(int x, int y), byte>(); for (int v = -r; v <= r; v++) for (int u = -r; u <= r; u++) if (u * u + v * v <= r * (r + 1)) d[(x + u, y + v)] = Skin.At((int)m, x + u, y + v);
        app.bodies.Adopt(d, m); return Newest(app.bodies.list);
    }

    // what a dummy says of real blows: things that fall on it, by height, and that fly at it, by speed
    void BlowTable()
    {
        var lines = new List<string>(); var got = new Dictionary<string, int>();
        void Row(string name, Func<int, int, Bodies.Body> make, int half)
        {
            string line = name; float mass = 0;
            foreach (int h in new[] { 20, 60, 150, 400 }) { var d = Target(); var b = make(400, d.y1 + 1 + h + half); mass = b.physics.mass; for (int i = 0; i < 110; i++) app.Step(); got[name + h] = Shown(d); line += " " + got[name + h]; }
            line += " |";
            foreach (int v in new[] { 5, 10, 20 }) { var d = Target(); var b = make(d.x0 - 6 - half, Mathf.Max(13 + half, 26)); b.physics.linearVelocity = new Vector2(v, 0); for (int i = 0; i < 60; i++) app.Step(); got[name + "v" + v] = Shown(d); line += " " + got[name + "v" + v]; }
            lines.Add(line + " (" + mass.ToString("0.0") + ")"); Program.Log("BLOW " + lines[^1]);
        }
        foreach (var m in new[] { Mat.Wood, Mat.Rock, Mat.Gold }) foreach (int s in new[] { 12, 20, 32, 48 }) Row(m + " " + s, (x, y) => app.bodies.Drop(new Vector2(x, y), s, s, m), s / 2);
        foreach (int r in new[] { 8, 16, 33 }) Row("ball " + r, (x, y) => Round(Mat.Rock, x, y, r), r);
        foreach (var m in new[] { Mat.Glass, Mat.Ice }) { Row(m + " 6", (x, y) => app.bodies.Drop(new Vector2(x, y), 6, 6, m), 3); Row(m + " 32", (x, y) => app.bodies.Drop(new Vector2(x, y), 32, 32, m), 16); }
        Row("small rock", (x, y) => app.bodies.Drop(new Vector2(x, y), Prop.Of(Item.Rock)), 5); Row("barrel", (x, y) => app.bodies.Drop(new Vector2(x, y), Prop.Barrel), 9);
        int G(string k) => got[k];
        Add("a blow hurts by the weight and the speed of what strikes", G("Wood 2060") >= 5 && G("Wood 2060") <= 9 && G("Wood 3260") >= 10 && G("Wood 3260") <= 15 && G("ball 3360") >= 30 && G("ball 3360") <= 42 && G("Wood 32v5") <= 1 && new List<int>(got.Values).TrueForAll(n => n <= 75), "fallen 20, 60, 150, 400 cells | at 5, 10, 20 m/s (mass): " + string.Join("; ", lines));
    }

    void BlowsOnce()
    {
        // what lies on it, heaped and shaken, says nothing more
        var d = Target(); for (int i = 0; i < 4; i++) app.bodies.Drop(new Vector2(400, d.y1 + 12 + i * 24), 20, 20); for (int i = 0; i < 100; i++) app.Step();
        app.bodies.harms.all.Clear(); int rest = 0; for (int i = 0; i < 300; i++) { app.Step(); rest = Mathf.Max(rest, Shown(d)); }
        // forty splinters, one after another
        d = Target(); for (int i = 0; i < 40; i++) { var s = app.bodies.Drop(new Vector2(380 - i % 8 * 9, 18 + i / 8 * 8), 6, 6, Mat.Glass); s.physics.linearVelocity = new Vector2(15, 4); } for (int i = 0; i < 60; i++) app.Step(); int shower = Shown(d), one = Blows.Harm(2.16f, 15);
        // what goes along with another, touching it, does it nothing
        Bare(); var low = app.bodies.Drop(new Vector2(200, 100), Prop.Barrel); var high = app.bodies.Drop(new Vector2(200, 134), 48, 48, Mat.Gold); for (int i = 0; i < 20; i++) app.Step(); int together = Shown(low.barrel);
        // and he, struck again and again by the same
        Bare(); app.immortal = true; app.player.Took = 0; for (int i = 0; i < 20; i++) app.player.Strike(20); int struck = app.player.Took; app.player.Strike(35); int worse = app.player.Took; app.player.Took = 0; for (int i = 0; i < 31; i++) app.Step(); app.player.Took = 0; app.player.Strike(20); int later = app.player.Took;
        Add("one blow counts once", rest == 0 && shower >= one && shower <= one * 4 && together == 0 && struck == 20 && worse == 35 && later == 20, "crates at rest on a dummy " + rest + "; forty splinters of " + one + ", " + shower + "; falling together " + together + "; he, twenty times 20 at once, " + struck + ", then one of 35, " + worse + " in all; half a second later, " + later);
    }

    void BarrelBlows()
    {
        (int life, int holes, int oil) Hit(Action<Bodies.Body> what) { Bare(); var b = Stand(400); var it = b.barrel; int worst = 100; what(b); bool was = false; for (int i = 0; i < 100; i++) { app.Step(); if (it.hurt && !was) { was = true; worst = it.life; } } return (worst, it.holes.Count, app.grid.Count(Mat.Oil)); }
        var crate = Hit(b => app.bodies.Drop(new Vector2(400, b.y1 + 17 + 60), 32, 32)); var far = Hit(b => app.bodies.Drop(new Vector2(400, b.y1 + 17 + 200), 32, 32)); var rock = Hit(b => Round(Mat.Rock, 400, b.y1 + 34 + 60, 33));
        var pebble = Hit(b => { var r = app.bodies.Drop(new Vector2(370, 22), Prop.Of(Item.Rock)); r.physics.linearVelocity = new Vector2(23, 0); });
        var shielded = Hit(b => { app.bodies.Drop(new Vector2(400, b.y1 + 11), 20, 20); for (int i = 0; i < 40; i++) app.Step(); app.bodies.Drop(new Vector2(400, b.y1 + 21 + 17 + 60), 32, 32); });
        var falls = new List<string>(); int low = 0, high = 0; foreach (int h in new[] { 40, 100, 150, 200, 260, 390, 450 }) { Bare(); var b = app.bodies.Drop(new Vector2(300, 21 + h), Prop.Barrel); var it = b.barrel; int life = 100; for (int i = 0; i < 110 && life == 100; i++) { app.Step(); if (it.hurt) life = it.life; } falls.Add(h + ": " + life); if (h <= 200) low += 100 - life; if (h >= 390) high += 100 - life; }
        Add("a hard blow or a high fall opens a barrel, a light one does not", crate.life == 100 && far.life < 90 && far.holes > 0 && far.oil > 5 && rock.life < 72 && rock.life > 40 && pebble.life == 100 && low == 0 && high > 30, "crate of 32 from 60 cells: " + crate + ", from 200: " + far + "; ball of 33 from 60: " + rock + "; thrown rock " + pebble + "; through a crate " + shielded + "; life after falling " + string.Join(", ", falls));
    }

    // all that is done with them every day
    void BarrelsHandled()
    {
        var wrong = new List<string>(); void See(string what) { foreach (var b in app.bodies.list) if (b.barrel != null && b.barrel.hurt) { wrong.Add(what + " " + b.barrel.life); break; } }
        foreach (var kind in new[] { Prop.Barrel, Prop.Cold, Prop.Acid })
        {
            Bare(); for (int i = 0; i < 6; i++) { app.bodies.Drop(new Vector2(300, 22 + i * 25), kind); for (int k = 0; k < 20; k++) app.Step(); } for (int k = 0; k < 300; k++) app.Step(); See("a tower of six");
            Bare(); Fill(app.grid, Mat.Rock, 200, 12, 330, 71); app.bodies.Drop(new Vector2(300, 82), kind); app.player.MoveTo(270, 72); for (int k = 0; k < 200; k++) app.Step(1); See("pushed off a ledge");
            Bare(); Fill(app.grid, Mat.Rock, 340, 12, 360, 80); app.bodies.Drop(new Vector2(300, 22), kind); app.player.MoveTo(270, 12); for (int k = 0; k < 200; k++) app.Step(1); See("pushed against a wall");
            foreach (var m in new[] { Mat.Wood, Mat.Rock, Mat.Gold }) { Bare(); app.bodies.Drop(new Vector2(300, 22), kind); for (int k = 0; k < 20; k++) app.Step(); app.bodies.Drop(new Vector2(300, 32 + 16 + 5), 32, 32, m); for (int k = 0; k < 200; k++) app.Step(); See("a crate of " + m + " laid on it"); }
            Bare(); app.bodies.Drop(new Vector2(300, 22), kind); for (int k = 0; k < 20; k++) app.Step(); app.player.MoveTo(300, 200); for (int k = 0; k < 200; k++) app.Step(); See("he falls on it");
        }
        Add("ordinary handling never opens a barrel", wrong.Count == 0, wrong.Count == 0 ? "stacked, pushed, dropped from a ledge of 60, loaded, jumped on: whole, all three kinds" : string.Join("; ", wrong));
    }

    // what a bad place costs: crates that rain for ten seconds, one that a barrel beside it throws at him
    void Survived()
    {
        int Rain(int s, Mat m) { var d = Target(); int sum = 0; for (int i = 0; i < 600; i++) { if (i % 30 == 0) app.bodies.Drop(new Vector2(400 + Engine.Random.Range(-60, 60), 160), s, s, m); app.bodies.harms.all.Clear(); app.Step(); sum += Shown(d); if (i % 60 == 59) app.bodies.list.FindAll(b => b != d).ForEach(app.bodies.Remove); } return sum; }
        // (the barrel is too far to reach him itself; fire takes a point at a time, and is not counted)
        int Flung(int s, Mat m) { var d = Target(); app.bodies.Drop(new Vector2(d.x0 - 12 - s / 2, 12.2f + s * .5f), s, s, m); var keg = app.bodies.Drop(new Vector2(d.x0 - 78, 22), Prop.Barrel); for (int i = 0; i < 40; i++) app.Step(); keg.barrel.life = 1; keg.barrel.hurt = true; int sum = 0; for (int i = 0; i < 120; i++) { app.bodies.harms.all.Clear(); app.Step(); if (Shown(d) > 1) sum += Shown(d); } return sum; }
        int r20 = Rain(20, Mat.Wood), r32 = Rain(32, Mat.Wood), rr = Rain(20, Mat.Rock), p20 = Flung(20, Mat.Wood), p12 = Flung(12, Mat.Rock), p32 = Flung(32, Mat.Wood);
        Add("falling crates and what a blast throws can be survived", r20 < 100 && p20 > 1 && p20 < 20 && p32 < 30, "standing still ten seconds under a crate every half second, from 125 cells: of 20 " + r20 + ", of 32 " + r32 + ", of 20 of rock " + rr + "; one thrown at him by a barrel: 20 " + p20 + ", 12 of rock " + p12 + ", 32 " + p32);
    }

    void Falling()
    {
        var falls = new List<string>(); int At(int h, Action before = null) { Bare(); before?.Invoke(); app.immortal = true; app.player.MoveTo(300, 12 + h); app.player.Took = 0; int sum = 0; for (int i = 0; i < 160; i++) { app.player.Took = 0; app.player.Step(0, false, false); sum += app.player.Took; app.grid.Step(); } return sum; }
        var got = new Dictionary<int, int>(); foreach (int h in new[] { 30, 90, 120, 145, 195, 260, 420 }) { got[h] = At(h); falls.Add(h + ": " + got[h]); }
        int water = At(400, () => { Fill(app.grid, Mat.Rock, 240, 12, 244, 80); Fill(app.grid, Mat.Rock, 366, 12, 370, 80); Fill(app.grid, Mat.Water, 245, 12, 365, 75); });
        Add("a fall from very high hurts him, not into water", got[120] == 0 && got[145] > 0 && got[195] > 4 && got[195] < 15 && got[420] >= 33 && got[420] <= 35 && water == 0, string.Join(", ", falls) + "; into water " + water);
    }
}
