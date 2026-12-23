using System;
using System.Collections.Generic;
using Core;
using UnityEngine;

// The checks of the weapons: their numbers, the order and the pace they fire at, and what a projectile does to what it strikes.
public partial class SelfTest
{
    void Weapons()
    {
        Rolled(); Sequence(); Struck(); Flight(); Mouse(); Carried(); Rocks();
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

    // what goes where, and the menu worked as with the mouse
    void Carried()
    {
        var dice = new System.Random(5); var pack = new Pack(); var told = new List<string>();
        void Is(string what, bool right) { if (!right) told.Add(what); }
        Spot Arm(int i) => new Spot(Place.Arm, i); Spot Item_(int i) => new Spot(Place.Item, i); Spot Bag(int i) => new Spot(Place.Bag, i); Spot Slot(int of, int i) => new Spot(Place.Slot, i, of);
        var one = pack.arms[0] = new Weapon(WeaponType.All[0], dice); var two = pack.arms[1] = new Weapon(WeaponType.All[1], dice); pack.items[0] = Item.Rock;
        Is("weapon in the backpack", !pack.Move(Arm(0), Bag(0))); Is("weapon among the items", !pack.Move(Arm(0), Item_(1))); Is("rock in a weapon", !pack.Move(Item_(0), Slot(0, 0))); Is("rock as a weapon", !pack.Move(Item_(0), Arm(2)));
        Is("bolt among the items", !pack.Move(Slot(0, 0), Item_(1)));
        Is("bolt to the backpack", pack.Move(Slot(0, 1), Bag(3)) && one.slots[1] == null && pack.bag[3] == Projectile.Bolt);
        Is("rock to the backpack", pack.Move(Item_(0), Bag(0)) && pack.bag[0] == Item.Rock && pack.items[0] == null);
        Is("rock for a bolt of a weapon", !pack.Move(Bag(0), Slot(1, 0)) && !pack.Move(Slot(1, 0), Bag(0)));
        Is("two weapons change places", pack.Move(Arm(0), Arm(1)) && pack.arms[0] == two && pack.arms[1] == one);
        Is("to an empty place", pack.Move(Arm(0), Arm(3)) && pack.arms[0] == null && pack.arms[3] == two);
        Is("nothing from nowhere", !pack.Move(Arm(0), Arm(1)) && !pack.Move(Bag(9), Bag(1)));
        int took = 0; while (pack.Take(Item.Rock)) took++; Is("room for 18 more, not " + took, took == 18);
        // by hand: a bolt out of the second weapon into the backpack, and a click to hold another
        Bare(); if (!app.armed) app.Arm(); app.menu.open = true; app.arms[1] = new Weapon(WeaponType.All[1], dice); app.pack.bag[10] = null; app.held = 0;
        app.menu.Press(app.menu.Middle(Slot(1, 0))); app.menu.Release(app.menu.Middle(Bag(10))); Is("dragged", app.arms[1].slots[0] == null && app.pack.bag[10] == Projectile.Bolt);
        app.menu.Press(app.menu.Middle(Slot(1, 1))); app.menu.Release(new Vector2(5, 700)); Is("let go nowhere", app.arms[1].slots[1] == Projectile.Bolt && app.menu.dragged == null);
        app.menu.Press(app.menu.Middle(Arm(2))); app.menu.Release(app.menu.Middle(Arm(2))); Is("taken in his hands", app.held == 2);
        app.menu.open = false; bool shut = true; foreach (var (spot, _) in app.menu.Spots()) shut &= spot.place == Place.Arm || spot.place == Place.Item; Is("the backpack shows only with the menu", shut);
        // an empty one, and none at all: nothing goes out, and nothing breaks
        for (int i = 0; i < app.arms[1].slots.Length; i++) app.arms[1].slots[i] = null; var keep = app.arms[0]; app.arms[0] = null; app.menu.open = false; app.firing = true; int out_ = 0;
        foreach (int h in new[] { 1, 0, 7 }) { app.held = h; for (int i = 0; i < 30; i++) { app.Step(); out_ += app.shots.Count; } }
        app.firing = false; app.arms[0] = keep; app.arms[1] = new Weapon(WeaponType.All[1], dice); Is("an empty weapon fires nothing", out_ == 0);
        // the wheel
        for (int i = 0; i < 4; i++) app.pack.items[i] = null; app.pack.items[2] = Item.Rock; app.held = 3; app.Turn(1); int up = app.held; app.Turn(1); Is("the wheel passes what is empty", up == 6 && app.held == 0);
        Add("weapons, items and backpack: each thing only where it goes", told.Count == 0, told.Count == 0 ? "moved, changed and refused as it should; the menu too" : "WRONG: " + string.Join(", ", told));
    }

    void Rocks()
    {
        Bare(); if (!app.armed) app.Arm(); app.player.MoveTo(100, 12); for (int i = 0; i < 4; i++) app.pack.items[i] = null;
        app.held = 4; app.pack.items[0] = Item.Rock; app.target = new Vector2(400, 200); app.Throw(); bool gone = app.pack.items[0] == null && app.bodies.list.Count == 1; app.Throw(); gone &= app.bodies.list.Count == 1;
        for (int i = 0; i < 300; i++) app.Step(); var rock = app.bodies.list[0]; float far = rock.physics.position.x * 10 - 105; bool lies = rock.physics.linearVelocity.magnitude < .5f; bool none = !app.Pick();
        app.player.MoveTo((int)(rock.physics.position.x * 10) - 18, 12); bool back = app.Pick() && app.pack.items[0] == Item.Rock && app.bodies.list.Count == 0 && app.grid.Count(Mat.Rock) > 0;
        for (int k = 0; k < 4; k++) app.pack.items[k] = Item.Rock; for (int k = 0; k < 16; k++) app.pack.bag[k] ??= Item.Rock;
        app.bodies.Drop(new Vector2(app.player.X + 18, 17), Prop.Of(Item.Rock)); app.Step(); bool full = !app.Pick() && app.bodies.list.Count == 1;
        // against a wall, at his feet and straight up: it stays in the room, he is not hurt nor stuck in it
        var bad = new List<string>();
        foreach (var (name, way) in new[] { ("wall", new Vector2(100, 0)), ("feet", new Vector2(3, -100)), ("up", new Vector2(0, 100)), ("behind", new Vector2(-100, 5)) })
        {
            Bare(); app.player.MoveTo(300, 12); app.immortal = false; Fill(app.grid, Mat.Rock, 311, 12, 316, 80); int wall = app.grid.Count(Mat.Rock); float health = app.player.Health; app.held = 4; app.pack.items[0] = Item.Rock;
            app.target = new Vector2(305, 31) + way; app.Throw(); for (int i = 0; i < 240; i++) app.Step();
            var b = app.bodies.list.Count == 1 ? app.bodies.list[0] : null; var p = b == null ? default : b.physics.position * 10;
            if (b == null || p.x > 312 || p.y < 12 || p.y > 60 || b.shape.Count < 50 || app.player.Health < health || His(app.grid, app.player) != Player.Wide * Player.Tall) bad.Add(name + " at " + p);
        }
        app.immortal = true;
        // and it breaks a pane, and hits a crate
        Bare(); app.player.MoveTo(200, 12); Fill(app.grid, Mat.Glass, 260, 12, 263, 80); app.held = 4; app.pack.items[0] = Item.Rock; app.target = new Vector2(262, 50); app.Throw(); for (int i = 0; i < 60; i++) app.Step();
        int hole = 0; for (int y = 12; y <= 80; y++) if (app.grid.Get(261, y) != Mat.Glass || app.grid.Holds(261, y)) hole++;
        for (int k = 0; k < 4; k++) app.pack.items[k] = null; for (int k = 0; k < 16; k++) if (app.pack.bag[k] is Item) app.pack.bag[k] = null; app.held = 0;
        Add("a rock is thrown, lies there, and is picked up again", gone && far > 90 && far < 330 && lies && none && back && full && bad.Count == 0 && hole > 10,
            "it stops " + far.ToString("0") + " cells away; back in his pack " + back + ", refused when full " + full + "; thrown close by: " + (bad.Count == 0 ? "well" : "WRONG " + string.Join(", ", bad)) + "; a pane loses " + hole + " rows");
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
