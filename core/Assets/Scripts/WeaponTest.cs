using System;
using System.Collections.Generic;
using Core;
using UnityEngine;

// The checks of the weapons: their numbers, the order and the pace they fire at, and what a projectile does to what it strikes.
public partial class SelfTest
{
    void Weapons()
    {
        Rolled(); Sequence(); Struck(); Flight(); Mouse();
        if (app.armed) app.Arm();
        app.firing = false; app.radius = 12;
    }

    void Rolled()
    {
        var dice = new System.Random(5); var wrong = new List<string>();
        bool In(float v, (float a, float b) r) => v >= r.a - .51f && v <= r.b + .51f;
        foreach (var t in WeaponType.All)
        {
            var kinds = new HashSet<string>();
            for (int i = 0; i < 200; i++)
            {
                var w = new Weapon(t, dice); kinds.Add(w.most + " " + w.charge + " " + w.delay + " " + w.recharge + " " + w.slots.Length);
                if (!In(w.most, t.energy) || !In(w.charge, t.charge) || !In(w.delay, t.delay) || !In(w.recharge, t.recharge) || !In(w.slots.Length, t.slots) || !In(w.spread, t.spread) || !In(w.speed, t.speed)) { wrong.Add(t.name); break; }
            }
            if (kinds.Count == 1 != (t == WeaponType.Starter)) wrong.Add(t.name + " " + kinds.Count + " kinds");
        }
        Add("six weapons, the first always the same and the rest within their numbers", WeaponType.All.Length == 6 && wrong.Count == 0, wrong.Count == 0 ? "200 of each" : string.Join(", ", wrong));
    }

    void Sequence()
    {
        var dice = new System.Random(5);
        // three different ones, and an empty slot between them, always in their order
        var kinds = new[] { new Projectile { name = "a", energy = 1 }, new Projectile { name = "b", energy = 1 }, new Projectile { name = "c", energy = 1 } };
        var w = new Weapon(new WeaponType { energy = (100, 100), charge = (60, 60), delay = (5, 5), recharge = (20, 20), slots = (4, 4) }, dice);
        w.slots[0] = kinds[0]; w.slots[1] = null; w.slots[2] = kinds[1]; w.slots[3] = kinds[2];
        string order = ""; var at = new List<int>();
        for (int i = 0; i < 200 && order.Length < 9; i++) { var o = new List<(Projectile what, float turn)>(); if (w.Fire(o, dice)) { order += o[0].what.name; at.Add(i); } w.Step(); }
        bool pace = at[1] - at[0] == 5 && at[2] - at[1] == 5 && at[3] - at[2] == 20;
        // with no energy it waits for it, and then goes at the pace it comes back
        var poor = new Weapon(new WeaponType { energy = (10, 10), charge = (30, 30), delay = (1, 1), recharge = (1, 1), slots = (3, 3) }, dice); int fired = 0;
        for (int i = 0; i < 600; i++) { var o = new List<(Projectile, float)>(); if (poor.Fire(o, dice)) fired += o.Count; poor.Step(); }
        // three at once, within the cone
        var fan = new Weapon(new WeaponType { energy = (100, 100), slots = (6, 6), shots = 3, spread = (20, 20) }, dice); var all = new List<(Projectile what, float turn)>(); fan.Fire(all, dice);
        bool cone = all.Count == 3 && all.TrueForAll(s => Mathf.Abs(s.turn) <= 10) && all[0].turn != all[1].turn;
        Add("a weapon fires in order, at its pace, and as long as it has energy", order == "abcabcabc" && pace && fired >= 58 && fired <= 63 && cone,
            order + " at steps " + string.Join(", ", at) + "; with energy for 62 in ten seconds, " + fired + "; " + all.Count + " at once");
    }

    // fires `n` bolts level from the left at what is at x = 300, and waits
    void Bolts(int n, float y = 40.5f, int every = 4) { for (int i = 0; i < n * every + 60; i++) { if (i % every == 0 && i < n * every) app.shots.Launch(app.grid, new Vector2(200, y), Vector2.right, 0, Projectile.Bolt, 1); app.Step(); } }

    void Struck()
    {
        var told = new List<string>(); bool good = true;
        void Say(string what, bool right) { good &= right; told.Add(what + (right ? "" : " WRONG")); }
        foreach (var (m, digs) in new[] { (Mat.Rock, false), (Mat.Metal, false), (Mat.Crystal, false), (Mat.Coal, false), (Mat.Wood, true), (Mat.Ice, true) })
        {
            Bare(); var g = app.grid; Fill(g, m, 300, 12, 330, 80); int was = g.Count(m); Bolts(5); int lost = was - g.Count(m);
            Say(m + " -" + lost, digs ? lost > 25 && lost < 110 : lost == 0);
        }
        { Bare(); var g = app.grid; Fill(g, Mat.Glass, 300, 12, 303, 80); Bolts(1); int hole = 0; for (int y = 12; y <= 80; y++) for (int x = 300; x <= 303; x++) if (g.Get(x, y) != Mat.Glass || g.Holds(x, y)) hole++; Say("a thin pane, broken by one: " + hole + " cells", hole > 30); }
        { Bare(); var g = app.grid; Fill(g, Mat.Sand, 300, 12, 330, 60); for (int i = 0; i < 200; i++) app.Step(); int was = g.Count(Mat.Sand); Bolts(5); Say("sand -" + (was - g.Count(Mat.Sand)), was == g.Count(Mat.Sand)); }
        Add("a bolt digs wood and ice, cracks glass, and leaves rock and metal", good, "five bolts: " + string.Join(", ", told));

        Bare(); var crate = app.bodies.Drop(new Vector2(310, 22), Prop.Crate); for (int i = 0; i < 60; i++) app.Step();
        int whole = crate.cells.Count; float from = crate.physics.position.x; Bolts(4, 24.5f);
        int left = 0; float to = 0; foreach (var b in app.bodies.list) if (b.prop == Prop.Crate) { left += b.cells.Count; to = b.physics.position.x; }
        Bare(); var keg = Stand(310); Bolts(1, 22.5f, 1); float life = keg.barrel.life; bool hurt = keg.barrel.hurt;
        Bare(); var metal = app.bodies.Drop(new Vector2(310, 22), 20, 20, Mat.Metal); for (int i = 0; i < 60; i++) app.Step(); int solid = metal.shape.Count; Bolts(4, 24.5f);
        Add("a bolt bites and pushes a crate, and hurts a barrel", left < whole - 20 && left > whole / 2 && to > from + .02f && hurt && life < 97 && life > 80 && metal.shape.Count == solid,
            "four bolts: crate " + whole + " to " + left + " cells, moved " + ((to - from) * 10).ToString("0.0") + " cells; one bolt, and a second: barrel at " + life.ToString("0") + "; a block of metal " + solid + " to " + metal.shape.Count);
    }

    void Flight()
    {
        float Far(bool wet, out int steps)
        {
            Bare(); if (wet) { Fill(app.grid, Mat.Water, 4, 12, 849, 150); }
            var shots = new Shots(); shots.Launch(app.grid, new Vector2(20, 100), Vector2.right, 0, Projectile.Bolt, 1); steps = 0; float far = 0;
            while (shots.Count > 0 && steps < 200) { shots.Step(app.grid, app.bodies, app.exhaust); steps++; far = Mathf.Max(far, shots.Reached); }
            return far - 20;
        }
        float air = Far(false, out int time), water = Far(true, out _);
        // with a wall before him, nothing comes out on the other side; and it does nothing to him
        Bare(); app.player.MoveTo(300, 12); app.immortal = false; Fill(app.grid, Mat.Rock, 312, 12, 314, 60); int stopped = 0; float health = app.player.Health;
        if (!app.armed) app.Arm(); app.target = new Vector2(600, 31); app.held = 0; app.firing = true;
        for (int i = 0; i < 120; i++) { app.Step(); if (app.shots.Reached > 314) stopped++; }
        app.firing = false; app.immortal = true;
        Add("a bolt flies as in Noita, less in water, and not through a wall", air > 230 && air < 380 && time >= 33 && time <= 48 && water < air * .5f && water > 30 && stopped == 0 && app.player.Health == health,
            air.ToString("0") + " cells in " + time + " steps, " + water.ToString("0") + " in water; past the wall, " + stopped);
    }

    // the two ways of the mouse, and the pace of firing from his hands
    void Mouse()
    {
        Bare(); app.player.MoveTo(100, 12); if (app.armed) app.Arm();
        var drawing = app.bar; bool pencil = drawing.buttons.Exists(b => b.mat == Mat.Water); app.Arm(); var arms = app.bar; bool weapons = arms != drawing && arms.buttons.Count == 7;
        app.held = 2; arms.buttons[4].left(); var got = app.arms[2].type; app.held = 0; arms.buttons[1].left();
        app.target = new Vector2(400, 40); app.firing = true; int most = 0; float spent = 0; for (int i = 0; i < 50; i++) { float had = app.arms[0].energy; app.Step(); spent += Mathf.Max(0, had - app.arms[0].energy); most = Mathf.Max(most, app.shots.Count); }
        // three in 15 + 15 steps, then the recharge
        app.firing = false; app.Arm(); for (int i = 0; i < 60; i++) app.Step();
        Add("the mouse draws or shoots, and four weapons go with him", pencil && weapons && app.arms.Length == 4 && got == WeaponType.All[3] && most >= 2 && spent > 12 && spent < 16 && app.bar == drawing && app.shots.Count == 0, "in 50 steps up to " + most + " in the air and " + spent.ToString("0") + " of energy; put in the third hand: " + got.name);
    }
}
