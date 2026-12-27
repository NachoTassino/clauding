using System;
using System.Collections.Generic;
using System.Linq;
using Core;
using Engine;

// The checks of the weapons: their numbers, the order and the pace they fire at, and what a projectile does to what it strikes.
public partial class SelfTest
{
    void Weapons()
    {
        Rolled(); Sequence(); Struck(); Flight(); Wade(); Mouse(); Carried(); Rocks(); Clicks(); Killed(); Fuses(); Modules(); Bouncing(); Orbs();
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
                if (!In(w.most, t.energy) || !In(w.charge, t.charge) || !In(w.delay, t.delay) || !In(w.recharge, t.recharge) || !In(w.slots.Length, t.slots) || !In(w.spread, t.spread)) { wrong.Add(t.name); break; }
            }
            if (kinds.Count == 1 != (t == WeaponType.Starter || t.level == 8)) wrong.Add(t.name + " " + kinds.Count + " kinds");
        }
        Add("thirty six weapons, the first and the legends always the same and the rest within their numbers", WeaponType.All.Length == 36 && wrong.Count == 0, wrong.Count == 0 ? "200 of each" : string.Join(", ", wrong));
    }

    void Sequence()
    {
        var dice = new System.Random(5);
        // three different ones, and an empty slot between them, always in their order
        var kinds = new[] { new Projectile { name = "a", energy = 1 }, new Projectile { name = "b", energy = 1 }, new Projectile { name = "c", energy = 1 } };
        var w = new Weapon(new WeaponType { energy = (100, 100), charge = (60, 60), delay = (5, 5), recharge = (20, 20), slots = (4, 4) }, dice);
        w.slots[0] = kinds[0]; w.slots[1] = null; w.slots[2] = kinds[1]; w.slots[3] = kinds[2];
        string order = ""; var at = new List<int>();
        for (int i = 0; i < 200 && order.Length < 9; i++) { var o = new List<Thrown>(); if (w.Fire(o, dice)) { order += o[0].what.name; at.Add(i); } w.Step(); }
        bool pace = at[1] - at[0] == 5 && at[2] - at[1] == 5 && at[3] - at[2] == 20;
        // with no energy it waits for it, and then goes at the pace it comes back
        var poor = new Weapon(new WeaponType { energy = (10, 10), charge = (30, 30), delay = (1, 1), recharge = (1, 1), slots = (3, 3) }, dice); int fired = 0;
        for (int i = 0; i < 600; i++) { var o = new List<Thrown>(); if (poor.Fire(o, dice)) fired += o.Count; poor.Step(); }
        // three at once, within the cone
        var fan = new Weapon(new WeaponType { energy = (100, 100), slots = (6, 6), shots = 3, spread = (20, 20) }, dice); var all = new List<Thrown>(); fan.Fire(all, dice);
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
        foreach (var (m, digs) in new[] { (Mat.Rock, false), (Mat.Metal, false), (Mat.Crystal, false), (Mat.Coal, false), (Mat.Wood, true), (Mat.Ice, true), (Mat.Dirt, true), (Mat.Clay, true), (Mat.Gold, true), (Mat.Granite, false), (Mat.Silver, false), (Mat.Copper, false), (Mat.Diamond, false), (Mat.Uranium, false) })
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
            Engine.Random.InitState(5); var shots = new Shots(); shots.Launch(app.grid, new Vector2(20, 100), Vector2.right, 0, Projectile.Bolt, 1); steps = 0; float far = 0;
            while (shots.Count > 0 && steps < 200) { shots.Step(app.grid, app.bodies, app.exhaust); steps++; far = Mathf.Max(far, shots.Reached); }
            return far - 20;
        }
        float air = Far(false, out int time), water = Far(true, out _);
        // with a wall before him, nothing comes out on the other side; and it does nothing to him
        Bare(); app.player.MoveTo(300, 12); app.immortal = false; Fill(app.grid, Mat.Rock, 312, 12, 314, 60); int stopped = 0; float health = app.player.Health;
        if (!app.armed) app.Arm(); app.target = new Vector2(600, 31); app.held = 0; app.firing = true;
        for (int i = 0; i < 120; i++) { app.Step(); if (app.shots.Reached > 314) stopped++; }
        app.firing = false; app.immortal = true;
        Add("a bolt flies as in Noita, less in water, and not through a wall", air > 230 && air < 380 && time >= 33 && time <= 48 && water > air * .62f && water < air * .78f && stopped == 0 && app.player.Health == health,
            air.ToString("0") + " cells in " + time + " steps, " + water.ToString("0") + " in water; past the wall, " + stopped);
    }

    // through a pool: each makes 70% of its way, throws some of the liquid up, and loses none of it. And many at once do not hold up the game
    void Wade()
    {
        var wrong = new List<string>(); var told = new List<string>();
        foreach (var p in Projectile.All)
        {
            if (p.fastest == 0 || p.cuts > 0 || p.Stays || p.look == Projectile.Look.Drop) continue;
            float Way(bool wet)
            {
                Bare(); if (wet) Fill(app.grid, Mat.Water, 4, 12, 849, 150); var shots = new Shots(); Engine.Random.InitState(2);
                shots.Launch(app.grid, new Vector2(300, 100), Vector2.right, 0, p, 1); for (int i = 0; i < 2; i++) shots.Step(app.grid, app.bodies, app.exhaust); return shots.Count == 0 ? 0 : shots.list[0].at.x - 300;
            }
            float share = Way(true) / Mathf.Max(.01f, Way(false)); if (share < .68f || share > .72f) wrong.Add(p.name + " goes at " + share.ToString("0.00"));
            // down into a pool 40 deep, from the air
            Bare(); Fill(app.grid, Mat.Rock, 250, 12, 253, 90); Fill(app.grid, Mat.Rock, 350, 12, 353, 90); Fill(app.grid, Mat.Water, 254, 12, 349, 52); for (int i = 0; i < 20; i++) app.Step(); int was = app.grid.Count(Mat.Water), high = 0, top = 0;
            app.shots.Launch(app.grid, new Vector2(302, 70), Vector2.down, 0, p, 1);
            for (int i = 0; i < 40; i++)
            {
                app.Step(); if (app.shots.Count == 0 && i > 5) break; int up = 0;      // (one that is there at once has gone by then)
                for (int y = 55; y < 200; y++) for (int x = 254; x < 350; x++) if (app.grid.Get(x, y) == Mat.Water) { up++; top = Mathf.Max(top, y); } high = Mathf.Max(high, up);
            }
            if (p.eats == 0 && high < 3) wrong.Add(p.name + " throws up " + high); if (p.eats == 0 && p.blast == 0 && p.frees == Mat.Air && p.amount == 0 && p.act == Act.None && app.grid.Count(Mat.Water) != was) wrong.Add(p.name + " loses " + (was - app.grid.Count(Mat.Water)));
            told.Add(p.name + " " + high + " to " + (top - 52));
        }
        Bare(); Fill(app.grid, Mat.Water, 4, 12, 849, 150); double worst = 0; var clock = new System.Diagnostics.Stopwatch(); for (int k = 0; k < 64; k++) app.shots.Launch(app.grid, new Vector2(300, 80), new Vector2(Mathf.Cos(k * .1f), Mathf.Sin(k * .1f)), 0, k % 2 == 0 ? Projectile.Bolt : Projectile.Orb, 1);
        for (int i = 0; i < 40; i++) { clock.Restart(); app.Step(); worst = Math.Max(worst, clock.Elapsed.TotalMilliseconds); }
        if (worst > 60) wrong.Add("slow");
        Add("what is shot goes slower under a liquid and throws it up", wrong.Count == 0 && told.Count > 12, (wrong.Count > 0 ? "WRONG: " + string.Join(", ", wrong) + ". " : "") + "cells up, and how high: " + string.Join(", ", told) + "; 64 at once, the slowest step " + worst.ToString("0") + " ms");
    }

    // how the modules add up, as in Noita
    void Modules()
    {
        var dice = new System.Random(5); var wrong = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); }
        var type = new WeaponType { energy = (100, 100), delay = (10, 10), recharge = (30, 30), slots = (4, 4) };
        Weapon With(int shots, params Part[] parts) { type.shots = shots; type.slots = (parts.Length, parts.Length); var w = new Weapon(type, dice); for (int i = 0; i < parts.Length; i++) w.slots[i] = parts[i]; return w; }
        List<Thrown> Go(Weapon w) { w.wait = w.reload = 0; var o = new List<Thrown>(); w.Fire(o, dice); return o; }
        bool Near(float a, float b) => Mathf.Abs(a - b) < .01f;
        var shot = new Projectile { name = "20", energy = 20, slowest = 1, fastest = 1 }; var dear = new Module { name = "15", energy = 15, speed = 2, delay = 6, recharge = -20 };

        var w = With(1, dear, shot, shot, shot); var o = Go(w);
        Is("15 and 20 are 35", Near(w.energy, 65) && o.Count == 1 && Near(o[0].speed, 2) && w.wait == 16 && w.next == 2);
        o = Go(w); Is("only the shot it is in", Near(o[0].speed, 1) && w.wait == 10 && w.reload == 0);
        o = Go(w); Is("the recharge adds up until it comes", w.reload == 10 && w.next == 0);
        w = With(1, Module.Faster, Module.Faster, shot); o = Go(w); Is("two multiply", o.Count == 1 && Near(o[0].speed, 6.25f) && Near(w.energy, 74));
        w = With(1, Module.Faster, Module.Slower, shot); o = Go(w); Is("one undoes the other", Near(o[0].speed, 1) && w.wait == 6);
        w = With(1, Module.Faster, Module.Faster, Module.Faster, Module.Faster, shot); o = Go(w); Is("no more than 20", Near(o[0].speed, 20));
        w = With(3, shot, Module.Faster, shot, shot); o = Go(w); Is("all of a shot, and it is not one of the three", o.Count == 3 && o.TrueForAll(t => Near(t.speed, 2.5f)));
        w = With(1, shot, shot, Module.Faster); Go(w); Go(w); o = Go(w); Is("past the last, round to the first", o.Count == 1 && Near(o[0].speed, 2.5f) && w.reload == 30 && w.next == 0);
        w = With(1, dear, shot, shot); w.energy = 30; o = Go(w); Is("what it took is lost", o.Count == 0 && Near(w.energy, 15) && w.reload > 0);
        w = With(1, Module.Slower, null, shot); w.energy = 100; o = Go(w); Is("over an empty slot", o.Count == 1 && Near(o[0].speed, .4f));
        w = With(1, Module.Faster, Module.Slower); o = Go(w); Is("modules alone", o.Count == 0 && w.reload > 0);
        w = With(1, new Projectile { name = "far too dear", energy = 500 }, shot); o = Go(w); Is("what it cannot pay is passed over", o.Count == 1 && o[0].what == shot && w.reload > 0);
        Add("modules change their shot as Noita's do", wrong.Count == 0, wrong.Count == 0 ? "energy, speed, delay, recharge, and round to the first" : "WRONG: " + string.Join(", ", wrong));

        float Far(float faster) { Bare(); app.player.MoveTo(840, 300); var s = new Shots(); s.Launch(app.grid, new Vector2(860, 300), Vector2.right, 0, Projectile.Bolt, faster); float far = 0; while (s.Count > 0) { s.Step(app.grid, app.bodies, app.exhaust); far = Mathf.Max(far, s.Reached); } return far - 860; }
        float slow = Far(.4f), plain = Far(1), fast = Far(2.5f);
        Add("a faster one goes further, a slower one less", slow > 80 && slow < plain * .55f && fast > plain * 1.8f, "slower " + slow.ToString("0") + ", plain " + plain.ToString("0") + ", faster " + fast.ToString("0") + " cells");
    }

    void Bouncing()
    {
        // off the floor and between two walls: ten times, and it breaks nothing
        Bare(); var g = app.grid; Fill(g, Mat.Wood, 300, 12, 310, 200); Fill(g, Mat.Glass, 100, 12, 103, 200); Fill(g, Mat.Wood, 104, 12, 299, 16); int wood = g.Count(Mat.Wood), glass = g.Count(Mat.Glass);
        var s = new Shots(); s.Launch(g, new Vector2(200, 60), new Vector2(.8f, -.6f), 0, Projectile.Ball, 1); int steps = 0, turns = 0; float was = 0, x = 200; var seen = new HashSet<int>();
        while (s.Count > 0 && steps < 900) { s.Step(g, app.bodies, app.exhaust); steps++; if (s.Count == 0) break; float now = s.Reached - x; if (now * was < 0) turns++; if (now != 0) was = now; x = s.Reached; seen.Add((int)x / 20); }
        // straight at a floor it comes back up
        s = new Shots(); s.Launch(g, new Vector2(200, 60), new Vector2(.7071f, -.7071f), 0, Projectile.Ball, 1); float low = 999, after = 0; for (int i = 0; i < 9; i++) { s.Step(g, app.bodies, app.exhaust); float y = s.Height; if (y < low) low = y; else after = Mathf.Max(after, y - low); }
        Bare(); var keg = Stand(310); app.shots = new Shots(); app.shots.Launch(app.grid, new Vector2(200, 24), Vector2.right, 0, Projectile.Ball, 1); for (int i = 0; i < 12; i++) app.Step(); bool hurt = keg.barrel.hurt;
        Add("the ball bounces and breaks nothing", turns >= 3 && steps > 40 && steps < 800 && g.Count(Mat.Wood) == wood && g.Count(Mat.Glass) == glass && after > 8 && hurt, turns + " turns between two walls in " + steps + " steps; off the floor it rises " + after.ToString("0") + "; a barrel is hurt " + hurt);
    }

    void Orbs()
    {
        // a wall of wood, and another behind one of rock
        Bare(); var g = app.grid; Fill(g, Mat.Wood, 300, 12, 340, 120); int wood = g.Count(Mat.Wood); app.shots = new Shots(); app.shots.Launch(g, new Vector2(240, 60), Vector2.right, 0, Projectile.Orb, 1); for (int i = 0; i < 80; i++) app.Step(); int bite = wood - g.Count(Mat.Wood);
        Bare(); g = app.grid; Fill(g, Mat.Metal, 300, 12, 304, 120); Fill(g, Mat.Wood, 305, 12, 340, 120); wood = g.Count(Mat.Wood); int rock = g.Count(Mat.Metal); app.shots.Launch(g, new Vector2(240, 60), Vector2.right, 0, Projectile.Orb, 1); for (int i = 0; i < 80; i++) app.Step(); bool behind = g.Count(Mat.Wood) == wood && g.Count(Mat.Metal) == rock;
        // by itself in the air, near two barrels, one of them behind a wall; and a crate
        Bare(); var near = Stand(352); var far = Stand(400); Fill(app.grid, Mat.Rock, 380, 12, 384, 60); app.shots.Launch(app.grid, new Vector2(300, 39), new Vector2(1, 0), 0, new Projectile { slowest = 3, fastest = 3, life = 15, hole = 15, digs = 8, splash = 5, harm = 11, shoves = 40 }, 1); for (int i = 0; i < 25; i++) app.Step(); bool splash = near.barrel.hurt && !far.barrel.hurt;
        Bare(); app.immortal = false; float health = app.player.Health; app.bodies.Drop(new Vector2(300, 22), Prop.Crate); for (int i = 0; i < 30; i++) app.Step(); int whole = app.bodies.list[0].cells.Count; app.shots.Launch(app.grid, new Vector2(240, 26), Vector2.right, 0, Projectile.Orb, 1); for (int i = 0; i < 80; i++) app.Step(); int left = 0; foreach (var b in app.bodies.list) left += b.cells.Count; app.immortal = true;
        Add("the orb goes off, and does nothing behind a wall", bite > 300 && bite < 900 && behind && splash && left < whole - 60 && app.player.Health == health, "wood loses " + bite + " cells, behind rock none " + behind + "; barrels in its reach only " + splash + "; crate " + whole + " to " + left);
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
        int took = 0; while (pack.Stow(Item.Rock)) took++; Is("room for 18 more, not " + took, took == 18);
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
            if (b == null || p.x > 312 || p.y < 12 || p.y > 60 || b.shape.Count < 50 || app.player.Health < health && name != "up" || His(app.grid, app.player) != Player.Wide * Player.Tall) bad.Add(name + " at " + p + ", he at " + app.player.Cy + " with " + app.player.Health + " of " + health);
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
    // the buttons of the mouse as the game reads them: on the bar, on the menu, in the room
    // the card of what lies before him, clear of him and of what is along the top; and with four weapons, one more: he chooses which stays, or none
    void Replaced()
    {
        var wrong = new List<string>(); void Is(string what, bool right) { if (!right && wrong.Count < 12) wrong.Add(what); } var (across, down) = (App.W, App.H); Before(21, "portal"); app.Kit(); app.actors.Forget(_ => true); app.hunted = false; if (!app.armed) app.Arm(); app.held = 0; var l = app.level; var menu = app.menu; var (wide, high) = (Screen.width, Screen.height);
        int x = App.W / 2, y = App.H / 2; for (int v = -20; v < 90; v++) for (int u = -90; u < 160; u++) app.grid.Set(x + u, y + v, v < 0 ? Mat.Metal : Mat.Air); void Stand(int by) => app.player.MoveTo(x + by, y); Stand(0); app.decos.Clear(); var dice = new System.Random(5); int cards = 0;
        bool Key(int number, bool never = false) => app.Choosing(new Vector2(3, 3), number, false, false, never); Vector2 off = new Vector2(3, 3);
        foreach (string kind in new[] { "arma", "altar" })
        {
            var d = new Deco { kind = kind, x = x + 8 + l.zx * Cells.Zone, y = y + l.zy * Cells.Zone, how = Deco.How.Rests }; app.decos.Clear(); app.decos.Add(d); Weapon Fresh() { var w = new Weapon(WeaponType.All[dice.Next(WeaponType.All.Length)], dice); d.holds = w; return w; } bool Same(Weapon[] four) => four.SequenceEqual(app.arms);
            Fresh(); Is(kind + ": no card by it", app.Finds() != null); Stand(100); Is(kind + ": a card from far", app.Finds() == null && !app.Pick()); Stand(0); menu.open = true; Is(kind + ": a card over the menu", app.Finds() == null); menu.open = false;
            for (int k = 0; k < 4; k++) foreach (bool click in new[] { false, true })
            {
                var its = Fresh(); var had = (Weapon[])app.arms.Clone(); Is(kind + ": no screen", app.Pick() && menu.swap == d && Same(had) && d.holds == its && app.Finds() == null); Is(kind + ": it goes by itself", app.Choosing(off, -1, false, false, false) && app.Choosing(off, -1, true, false, false) && app.Choosing(off, -1, false, false, false) && menu.swap == d && Same(had));
                if (click) { var at = menu.Middle(k); Is("the pointer on " + menu.Over(at), menu.Over(at) == k); app.Choosing(at, -1, true, false, false); } else Key(k); Is(kind + ": not left " + k, menu.swap == null && app.arms[k] == its && d.holds == had[k] && app.held == 0 && app.decos.Contains(d)); for (int i = 0; i < 4; i++) Is("another changed", i == k || app.arms[i] == had[i]);
                if (click) { app.Click(new Vector2(wide * .5f, high * .75f), true, false); Is("the click shoots too", !app.firing); app.Click(off, false, false); }
            }
            { var its = Fresh(); var had = (Weapon[])app.arms.Clone(); app.Pick(); Key(-1, true); Is(kind + ": changed all the same", menu.swap == null && Same(had) && d.holds == its); app.Pick(); int things = app.bodies.list.Count; app.held = 5; app.Choosing(off, -1, false, true, false); Is(kind + ": the other button does not close it", menu.swap == null && Same(had)); app.Click(off, false, true); Is("it throws too", app.bodies.list.Count == things); app.Click(off, false, false); app.held = 0; }
            // what lay there goes, or he dies: it closes. And with room, it is taken at once
            app.Pick(); app.decos.Clear(); Is(kind + ": it is gone, and the screen not", !Key(0) && menu.swap == null); app.decos.Add(d); app.arms[2] = null; var last = (Weapon)d.holds; Is(kind + ": not taken at once", app.Pick() && menu.swap == null && app.arms[2] == last && app.decos.Contains(d) == (kind == "altar"));
        }
        // of all there is, in windows of every shape: the card covers neither him nor it, and all goes in the window
        foreach (var (w, h) in new[] { (860, 490), (1024, 768), (1349, 760), (1366, 768), (1708, 968), (1920, 1080), (3440, 1440), (3840, 2160) })
        {
            (Screen.width, Screen.height) = (w, h); app.Follow(10); bool In(Rect r) => r.x >= 0 && r.y >= 0 && r.xMax <= w && r.yMax <= h; var (vx, vy, s) = app.View(); var he = new Rect(vx + app.player.X * s, vy + (App.H - app.player.Y - Player.Tall) * s, Player.Wide * s, Player.Tall * s);
            foreach (var thing in WeaponType.All.Select(t => (object)new Weapon(t, dice)).Concat(Part.All)) { app.decos[0].holds = thing; string of = w + ", " + Deco_(thing) + ": "; if (app.Finds() is not Rect r) { Is(of + "no card", false); continue; } cards++; Is(of + "out of the window " + r, In(r)); Is(of + "over him " + r + he, !r.Overlaps(he)); Is(of + "over his life or his weapons " + r, (r.y >= 38 * Hud.T || r.x >= 212 * Hud.T) && (r.xMax <= w - 135 * Hud.T || r.y >= 60 * Hud.T)); }
            app.arms[1] = new Weapon(WeaponType.All.First(t => t.name == "Diluvio"), dice); app.arms[2] = new Weapon(WeaponType.All.First(t => t.name == "Muralla"), dice); foreach (var t in WeaponType.All) { app.decos[0].holds = new Weapon(t, dice); menu.swap = app.decos[0]; var (fresh, held) = menu.Chosen(); float one = w / 1920f; var all = held.Append(fresh).Select(r => new Rect(r.position * one, r.size * one)).ToList(); Is(w + ", " + t.name + ": the screen does not go in", all.All(In)); for (int a = 0; a < 5; a++) for (int b = a + 1; b < 5; b++) Is(w + ": one over another", !all[a].Overlaps(all[b])); menu.swap = null; }
        }
        (Screen.width, Screen.height) = (wide, high); app.Kit(); Leave_(across, down); Add("a weapon on the ground shows its card, and with four he chooses which stays", wrong.Count == 0, wrong.Count == 0 ? cards + " cards in 8 windows; by number and by click, on the ground and on an altar" : "WRONG: " + string.Join("; ", wrong));
    }
    static string Deco_(object thing) => thing is Weapon w ? w.type.name : ((Part)thing).name;

    void Clicks()
    {
        var wrong = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); }
        Bare(); app.player.MoveTo(100, 12); if (app.armed) app.Arm(); var menu = app.menu; app.pack.bag[0] = Module.Two; app.pack.bag[1] = Item.Rock;
        var room = new Vector2(Screen.width * .5f, Screen.height * .75f); Vector2 bag = menu.Middle(new Spot(Place.Bag, 0)), next = menu.Middle(new Spot(Place.Bag, 5));
        app.Click(room, true, false); Is("shoots when it draws", !app.firing); app.Click(room, false, false);
        app.Arm(); app.held = 0; app.Click(room, true, false); Is("does not shoot", app.firing); app.Click(app.bar.Middle(app.bar.buttons[0]), true, false); Is("stops on the way over the bar", app.firing && app.armed); app.Click(room, false, false); Is("goes on shooting", !app.firing);
        // on the menu it never shoots, not even if the menu closes with the button down
        menu.open = true; app.pack.bag[5] = null; bag = menu.Middle(new Spot(Place.Bag, 0)); next = menu.Middle(new Spot(Place.Bag, 5));
        app.Click(bag, true, false); Is("does not take it", menu.dragged != null && !app.firing); app.Click(next, true, true); Is("right does not let go of it", menu.dragged == null && app.pack.bag[0] == Module.Two); app.Click(next, false, false); Is("moved all the same", app.pack.bag[0] == Module.Two && app.pack.bag[5] == null);
        app.Click(bag, true, false); app.Click(next, false, false); Is("not moved", app.pack.bag[5] == Module.Two && app.pack.bag[0] == null); app.Click(next, false, true); Is("not taken out", app.pack.bag[5] == null); app.Click(next, false, false);
        app.Click(room, true, false); menu.open = false; app.Click(room, true, false); Is("shoots after the menu", !app.firing); app.Click(room, false, false);
        // the other button throws what he holds, once
        app.pack.items[0] = Item.Rock; app.held = app.arms.Length; int had = app.bodies.list.Count; app.Click(room, false, true); app.Click(room, false, true); Is("not thrown", app.bodies.list.Count == had + 1 && app.pack.items[0] == null); app.Click(room, false, false);
        app.held = 0; app.Click(app.bar.Middle(app.bar.buttons[0]), true, false); Is("the bar does not answer, or shoots", !app.armed && !app.firing); app.Click(room, false, false);
        Add("the buttons of the mouse do one thing at a time", wrong.Count == 0, wrong.Count == 0 ? "bar, menu, weapon and item" : "WRONG: " + string.Join(", ", wrong));
    }

    // he dies with the trigger down, a ghost beside him and a crate against him: nothing of his goes on, and he comes back and shoots
    void Killed()
    {
        Bare(); app.immortal = false; app.limitless = true; app.player.MoveTo(300, 12); app.Step(); var home = app.arms[0]; Load(Module.Ghost, Projectile.Bolt); app.DropBox(new Vector2(330, 28), Mat.Metal);
        app.target = new Vector2(600, 40); app.firing = true; Fill(app.grid, Mat.Lava, 290, 12, 299, 40); Fill(app.grid, Mat.Lava, 311, 12, 313, 40);
        int died = -1, back = -1, fired = 0, body = 0, again = 0; string thrown = "";
        try
        {
            for (int i = 0; i < 900 && again < 30; i++)
            {
                if (died >= 0 && back < 0) app.shots.list.Clear();
                app.Step(); if (i % 10 == 0) { app.Pose(1 / 60f); app.Draw(); }
                if (died < 0 && app.player.Dead) { died = i; app.pack.items[0] = Item.Rock; app.held = app.arms.Length; int n = app.bodies.list.Count; app.Throw(); if (app.bodies.list.Count != n) thrown = ", HE THROWS"; app.held = 0; }
                else if (died >= 0 && back < 0) { if (!app.player.Dead) { back = i; app.shots.list.Clear(); } else { fired += app.shots.Count; body = Mathf.Max(body, app.grid.Count(Mat.Actor)); } }
                else if (back >= 0) again++;
            }
        }
        catch (Exception e) { thrown += ", " + e; }
        int shoots = app.shots.Count;
        Add("he dies shooting, and nothing of his goes on until he is back", died > 5 && back == died + 120 && fired == 0 && body == 0 && shoots > 0 && thrown == "" && app.player.Health == Player.Full, "dead after " + died + " steps, back after " + (back - died) + "; dead he fired " + fired + " and left " + body + " cells; back, " + shoots + " in the air" + thrown);
        app.firing = false; app.limitless = false; app.immortal = true; app.arms[0] = home; app.shots = new Shots();
    }

    // what waits goes off at its time however it is thrown, and does not hammer what it lies on
    void Fuses()
    {
        var told = new List<string>(); bool good = true;
        foreach (var p in new[] { Projectile.Bomb, Projectile.Dynamite })
            foreach (var way in new[] { new Vector2(1, 0), new Vector2(1, 1).normalized, new Vector2(0, -1) })
            {
                Bare(); app.shots.Launch(app.grid, new Vector2(300, 40), way, 0, p, 1); int n = 0; while (app.shots.Count > 0 && n < 400) { app.Step(); n++; }
                told.Add(p.name + " " + n); good &= n >= p.life - p.more - 1 && n <= p.life + p.more + 1;
            }
        Bare(); var under = app.DropBox(new Vector2(300, 28), Mat.Wood); for (int i = 0; i < 30; i++) app.Step(); app.shots.Launch(app.grid, new Vector2(300, 60), Vector2.down, 0, Projectile.Bomb, .2f);
        for (int i = 0; i < 100; i++) app.Step(); float moves = 0; for (int i = 0; i < 50; i++) { app.Step(); moves = Mathf.Max(moves, under.physics.linearVelocity.magnitude); }
        Add("a bomb waits its three seconds however it is thrown", good && moves < .1f, string.Join(", ", told) + " steps; what it lies on moves at " + moves.ToString("0.00") + " m/s");
    }

    // those that carry: which there are, that what they carry comes out of every one, once, and that no chain of them holds up the game
    void Carriers()
    {
        var wrong = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); } var all = Projectile.All.Where(p => p.of != null).ToList(); var plain = Projectile.All.Where(p => p.of == null).ToList(); int with = all.Count(p => p.timer == 0), timed = all.Count - with;
        bool Has(Projectile p, bool time) => all.Exists(c => c.of == p && c.timer > 0 == time); var jets = plain.Where(p => p.look == Projectile.Look.Drop).ToList();
        foreach (var p in jets.Concat(new[] { Projectile.SandHeap, Projectile.Wall, Projectile.Platform, Projectile.FarCast, Projectile.LeapCast, Projectile.Bolt, Projectile.Trigger, Projectile.Timed })) Is(p.name + " has one", !Has(p, true) && !Has(p, false)); foreach (var p in new[] { Projectile.Void, Projectile.FreezeField, Projectile.SparkField, Projectile.DustVacuum, Projectile.LiquidVacuum, Projectile.Cloud }) Is(p.name, Has(p, true) && !Has(p, false)); foreach (var p in new[] { Projectile.Digger, Projectile.Blaster, Projectile.Drill, Projectile.Lightning, Projectile.Explosion, Projectile.Blaze }) Is(p.name, !Has(p, true) && Has(p, false));
        foreach (var p in new[] { Projectile.Ball, Projectile.Sphere, Projectile.Orb, Projectile.Heavy, Projectile.Saw, Projectile.Pellets, Projectile.Fire, Projectile.Rocket, Projectile.Dynamite, Projectile.Bomb, Projectile.Acid, Projectile.Ice }) Is(p.name + " lacks one", Has(p, true) && Has(p, false)); foreach (var c in all) { Is(c.name + " is not as the plain one", c.harm == c.of.harm && c.hole == c.of.hole && c.life == c.of.life && c.look == c.of.look && c.energy == c.of.energy + (c.timer > 0 ? 20 : 10) && c.triggers == 1); Is(c.name + " looks as the plain one", !Icons.Of(c).GetPixels32().SequenceEqual(Icons.Of(c.of).GetPixels32())); }
        double worst = 0; string slow = ""; app.immortal = true; if (!app.armed) app.Arm(); var mark = new Projectile { name = "mark", slowest = .1f, fastest = .1f, life = 4 }; Weapon Loaded(params Part[] parts) { var w = new Weapon(new WeaponType { name = "prueba", energy = (9000, 9000), charge = (60, 60), delay = (4, 4), recharge = (4, 4), slots = (parts.Length, parts.Length), spread = (-90, -90) }, new System.Random(3)); for (int i = 0; i < parts.Length; i++) w.slots[i] = parts[i]; app.held = 0; return app.arms[0] = w; }
        foreach (var c in Mine(all))
        {
            // against a wall not far off
            Bare(); app.bodies.Clear(); app.player.MoveTo(300, 12); Fill(app.grid, Mat.Rock, 340, 12, 380, 200); app.shots = new Shots(); Loaded(c, mark); app.target = new Vector2(500, 60); app.firing = true; app.Step(); app.firing = false; var seen = new HashSet<Shots.Shot>(); foreach (var s in app.shots.list) if (s.kind == mark) seen.Add(s); for (int i = 0; i < c.life + c.more + 10; i++) { app.Step(); foreach (var s in app.shots.list) if (s.kind == mark) seen.Add(s); } Is(c.name + " lets go " + seen.Count, seen.Count == 1);
            // and as many as the longest weapon takes, one in another
            Bare(); app.player.MoveTo(100, 12); app.shots = new Shots(); Loaded(Enumerable.Repeat((Part)c, 28).ToArray()); app.target = new Vector2(500, 200); app.firing = true; int n = 0, most = 0; var clock = new System.Diagnostics.Stopwatch(); for (int i = 0; i < 90; i++) { app.arms[0].energy = 9000; clock.Restart(); app.Step(); double ms = clock.Elapsed.TotalMilliseconds; most = Mathf.Max(most, app.shots.Count); if (ms > 34) n++; if (ms > worst) (worst, slow) = (ms, c.name); } app.firing = false; Is("28 of " + c.name + " are slow in " + n + " steps, " + most + " in the air", n <= 8);
        }
        app.shots = new Shots(); app.Kit(); if (app.armed) app.Arm(); Bare(); Add("every projectile that can carry does, with a trigger or a timer", wrong.Count == 0, wrong.Count == 0 ? with + " with trigger and " + timed + " with timer; 28 one in another, the slowest step " + worst.ToString("0") + " ms, " + slow : "WRONG: " + string.Join("; ", wrong.Take(14)));
    }

    // the families and their levels, and what some kinds do by themselves
    void Armoury()
    {
        var wrong = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); } var dice = new System.Random(6); var all = WeaponType.All; float Mean((float a, float b) r) => (r.a + r.b) / 2;
        Is("names", all.Select(t => t.name).Distinct().Count() == all.Length); Is("legends " + all.Count(t => t.level == 8), all.Count(t => t.level == 8) == 3 && all.Where(t => t.level == 8).All(t => t.cost != "")); for (int l = 1; l < 8; l++) Is("of level " + l + " there are " + all.Count(t => t.level == l), all.Count(t => t.level == l) >= 4);
        for (int f = 0; f < WeaponType.Families.Length; f++) { var kin = WeaponType.Of((Family)f); Is(WeaponType.Families[f] + " " + kin.Count, kin.Count >= 5 && kin[0].level == 1); for (int k = 1; k < kin.Count; k++) { var (a, b) = (kin[k - 1], kin[k]); Is(b.name + " is no better than " + a.name, b.level > a.level && Mean(b.energy) / b.thirst * Mean(b.charge) * Mean(b.slots) > 1.3f * Mean(a.energy) / a.thirst * Mean(a.charge) * Mean(a.slots)); } }
        // each fires all it has, and begins again
        foreach (var t in all) { var w = new Weapon(t, dice); int shots = 0, times = 0, turns = 0; for (int i = 0; i < 1500 && turns < 2; i++) { w.energy = w.most; var bin = new List<Thrown>(); if (w.Fire(bin, dice)) { times++; shots += bin.Count; Is(t.name + " fires " + bin.Count + " at once", bin.Count <= t.shots); } if (w.reload > 0 && w.next == 0 && bin.Count > 0) turns++; w.Step(); } Is(t.name + ": " + shots + " shots of " + 2 * w.slots.Length, turns == 2 && shots == 2 * w.slots.Length); }
        WeaponType Of(string name) => Array.Find(all, t => t.name == name); List<Thrown> Once(Weapon w) { var bin = new List<Thrown>(); w.wait = w.reload = 0; w.energy = w.most; w.Fire(bin, dice); return bin; } var bolt = Projectile.Bolt;
        Is("thirty at once", Once(new Weapon(Of("Diluvio"), dice)).Count == 30); { var w = new Weapon(Of("Dínamo"), dice); Once(w); Is("spends " + (w.most - w.energy), Mathf.Abs(w.most - w.energy - bolt.energy * .6f) < .01f); } Is("harder", Once(new Weapon(Of("Sentencia"), dice))[0].what.harm == bolt.harm + 30); { var p = Once(new Weapon(Of("Último argumento"), dice))[0].what; Is("goes through", p.pierces && p.harm == bolt.harm + 20); } Is("bounces", Once(new Weapon(Of("Cosedora"), dice))[0].what.bounces == 3); Is("seeks", Once(new Weapon(Of("Enjambre"), dice))[0].what.homes > 0); Is("fast", Once(new Weapon(Of("Mirilla"), dice))[0].speed == 2);
        { var turns = Once(new Weapon(Of("Corona"), dice)).Select(o => ((o.turn % 360) + 360) % 360).OrderBy(x => x).ToList(); bool round = turns.Count == 8; for (int k = 1; k < turns.Count; k++) round &= Mathf.Abs(turns[k] - turns[k - 1] - 45) < 1; Is("one to each side: " + string.Join(" ", turns), round); }
        { var w = new Weapon(Of("Rito de sangre"), dice); for (int k = 0; k < 50; k++) Once(w); Is("blood " + w.bled, w.bled == 5); } { var w = new Weapon(Of("Torno"), dice); Once(w); int slow = w.wait; for (int k = 0; k < 30; k++) Once(w); int fast = w.wait; for (int k = 0; k < 60; k++) w.Step(); Once(w); Is("waits " + slow + ", warm " + fast + ", cold again " + w.wait, slow >= 14 && fast <= 6 && w.wait >= 14); } { var w = new Weapon(Of("Sol muerto"), dice) { energy = 0 }; for (int k = 0; k < 60; k++) w.Step(0, true); float held = w.energy; for (int k = 0; k < 60; k++) w.Step(); Is("in his hands " + held + ", put away " + w.energy, held == 0 && w.energy > 890); }
        // now and then one has a module of its own: free, in every shot, in no slot, and kept with it
        { double luck = Weapon.Luck; Weapon.Luck = 1; var own = new int[9]; const int Tries = 20000; var which = new HashSet<Module>(); for (int l = 1; l < 9; l++) { var one = Array.Find(all, t => t.level == l); for (int k = 0; k < Tries; k++) { var w = Weapon.Born(one, dice); if (w.fixed_ == null) continue; own[l]++; which.Add(w.fixed_); } float share = own[l] * 100f / Tries, wants = new[] { 0, .3f, .6f, 1, 2, 3.3f, 4.6f, 6, 3 }[l]; Is("of level " + l + ", " + share + " in a hundred have one", Mathf.Abs(share - wants) < .15f + wants * .12f); } Is(which.Count + " different", which.Count > 14 && which.All(m => m.sort is Sort.Modifier or Sort.Passive && !which.Contains(Module.Giver))); Weapon.Luck = luck;
          foreach (var t in all) foreach (var m in which) { var w = new Weapon(t, dice) { fixed_ = m }; var bare = new Weapon(t, dice) { fixed_ = null }; var bin = Once(w); Is(t.name + " with " + m.name + " fires " + bin.Count, bin.Count == t.shots && w.most - w.energy <= bolt.energy * t.thirst * t.shots + .01f); }
          var gun = new Weapon(Of("Escolta"), dice) { fixed_ = Module.Harder }; int plain = new Weapon(Of("Escolta"), dice).slots.Length; Is("it does nothing", Once(gun)[0].what.harm == bolt.harm + Module.Harder.harm && gun.wait == gun.delay + bolt.delay + Module.Harder.delay); Is("it is in a slot", Array.IndexOf(gun.slots, Module.Harder) < 0); Is("a passive one is not at work", new Weapon(Of("Escolta"), dice) { fixed_ = Module.Shield }.Has(Module.Shield) && !gun.Has(Module.Shield));
          var box = new System.IO.MemoryStream(); var to = new System.IO.BinaryWriter(box); gun.Write(to); new Weapon(Of("Aguja"), dice).Write(to); to.Flush(); box.Position = 0; var from = new System.IO.BinaryReader(box); Is("not kept", Weapon.Read(from).fixed_ == Module.Harder && Weapon.Read(from).fixed_ == null && box.Position == box.Length); }
        // it throws him back, and the plain ones do not
        float Back(string name) { Bare(); if (!app.armed) app.Arm(); app.player.MoveTo(500, 12); for (int i = 0; i < 20; i++) app.Step(); app.held = 0; app.arms[0] = new Weapon(Of(name), dice); app.target = new Vector2(900, 36); app.firing = true; app.Step(); app.firing = false; for (int i = 0; i < 60; i++) app.Step(); return 500 - app.player.X; } float none = Back("Escolta"), some = Back("Rompepuertas"), most = Back("Diluvio"); Is("thrown back " + none + ", " + some + ", " + most, Mathf.Abs(none) < 1 && some > 1 && most > 30);
        // what lies about in each level of the game
        for (int floor = 1; floor <= 8; floor++) foreach (bool good in new[] { false, true }) { var n = new int[9]; for (int k = 0; k < 4000; k++) n[WeaponType.Found(dice, floor, good).level]++; int least = Math.Min(7, floor + (good ? 1 : 0)); Is("floor " + floor + (good ? ", good: " : ": ") + string.Join(" ", n), n.Take(least).Sum() == 0 && n[least] > 2300 && (good ? n[8] is > 10 and < 90 : n[8] == 0)); }
        // and four of the longest go in the window, with all their slots
        { for (int k = 0; k < 4; k++) app.arms[k] = new Weapon(Of("Diluvio"), dice); app.menu.open = true; float low = 0; foreach (var (spot, at) in app.menu.Spots()) low = Mathf.Max(low, at.yMax); Is("they go down to " + low, low < 1080); app.menu.open = false; app.Kit(); if (app.armed) app.Arm(); }
        Add("weapons of six families, by levels, each with what it does by itself", wrong.Count == 0, wrong.Count == 0 ? all.Length + " kinds" : "WRONG: " + string.Join("; ", wrong.Take(12)));
    }

    void Mouse()
    {
        Bare(); app.player.MoveTo(100, 12); if (app.armed) app.Arm();
        var drawing = app.bar; bool pencil = drawing.buttons.Exists(b => b.mat == Mat.Water); app.Arm(); var arms = app.bar; bool weapons = arms != drawing && arms.buttons.Count == 1 + WeaponType.Families.Length; var firsts = WeaponType.Of(Family.Rapid); app.held = 1; app.arms[1] = null; for (int k = 0; k < firsts.Count; k++) { arms.buttons[2].left(); weapons &= app.arms[1].type == firsts[k]; }
        app.held = 2; arms.buttons[4].left(); var got = app.arms[2].type; app.held = 0; app.arms[0] = new Weapon(WeaponType.Starter, new System.Random(1));
        app.target = new Vector2(400, 40); app.firing = true; int most = 0; float spent = 0; for (int i = 0; i < 50; i++) { float had = app.arms[0].energy; app.Step(); spent += Mathf.Max(0, had - app.arms[0].energy); most = Mathf.Max(most, app.shots.Count); }
        // three in 15 + 15 steps, then the recharge
        app.firing = false; app.Arm(); for (int i = 0; i < 60; i++) app.Step();
        Add("the mouse draws or shoots, and four weapons go with him", pencil && weapons && app.arms.Length == 4 && got == WeaponType.All[3] && most >= 2 && spent > 12 && spent < 16 && app.bar == drawing && app.shots.Count == 0, "in 50 steps up to " + most + " in the air and " + spent.ToString("0") + " of energy; put in the third hand: " + got.name);
    }
}
