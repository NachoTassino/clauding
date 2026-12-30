using System;
using System.Collections.Generic;
using System.Linq;
using Core;
using Engine;
using Module = Core.Module;
using Random = Engine.Random;
using Vector2 = Engine.Vector2;

// What was asked for 0.2.9: uranium that goes off whole, puddles, the arc of the vacuum, rays one can get out of the way of, pollen, leaps that hurt and shots from far
public partial class SelfTest
{
    void Notes()
    {
        var wrong = new List<string>(); var told = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); } void End(string name) { Add(name, wrong.Count == 0, wrong.Count == 0 ? string.Join(", ", told) : "WRONG: " + string.Join("; ", wrong) + " | " + string.Join(", ", told)); wrong.Clear(); told.Clear(); }
        Actor Put(string id, float x, float y = 13) => app.actors.Add(ActorType.Of(id), new Vector2(x, y)); void Set(float he = 300) { Bare(); app.shots.list.Clear(); app.actors = new Actors(app); app.hunted = app.immortal = true; app.armed = false; app.player.MoveTo((int)he, 12); app.player.stains.Clear(); app.bodies.harms.all.Clear(); Random.InitState(5); }
        bool Harmed() => app.bodies.harms.all.Exists(o => o.who == app.player);

        // a large block, set off at a corner of it: all of it, and at once; a wisp of it, no more than itself
        foreach (var (w, h) in new[] { (60, 60), (200, 160), (460, 300) })
        {
            var g = Box(520, 360); Fill(g, Mat.Uranium, 20, 1, 20 + w, h); int was = g.Count(Mat.Uranium); g.Detonate(20 + w, h, 24, Mat.Air, 0, Mat.Fire); int began = -1, over = -1; double worst = 0; var clock = new System.Diagnostics.Stopwatch();
            for (int i = 0; i < 400 && over < 0; i++) { clock.Restart(); g.Step(); worst = Math.Max(worst, clock.Elapsed.TotalMilliseconds); int left = g.Count(Mat.Uranium); if (began < 0 && left < was) began = i; if (left == 0) over = i; } Is(w + "x" + h + ": " + g.Count(Mat.Uranium) + " left of " + was, over >= 0); Is(w + "x" + h + " takes " + (over - began) + " steps", over - began < 90); told.Add(was + " cells in " + (over - began) + " steps, worst " + worst.ToString("0.0") + " ms");
        }
        End("a block of uranium goes off whole, however large");

        // he crouches in a puddle, and stays so; deep down he swims
        foreach (var (deep, ducks) in new[] { (4, true), (9, true), (15, true), (30, false) })
        {
            Set(); app.hunted = false; Fill(app.grid, Mat.Rock, 240, 12, 250, 70); Fill(app.grid, Mat.Rock, 380, 12, 390, 70); Fill(app.grid, Mat.Water, 251, 12, 379, 11 + deep); for (int i = 0; i < 120; i++) app.Step(); int down = 0; for (int i = 0; i < 90; i++) { app.Step(0, false, true); if (i >= 30 && app.player.Ducked) down++; } Is(deep + " deep: crouched for " + down + " of 60", ducks ? down == 60 : down == 0);
        }
        told.Add("4, 9 and 15 deep"); End("he crouches in a puddle and swims where it is deep");

        // the vacuum: what it blows out goes through where he points
        app.Kit(); foreach (var (dx, dy) in new[] { (60, 40), (150, 60), (-200, 20), (240, 90) })
        {
            Bare(); app.hunted = false; if (!app.armed) app.Arm(); app.menu.open = false; app.player.MoveTo(400, 12); app.held = app.arms.Length + Array.IndexOf(app.pack.items, Item.Vacuum); app.dust.Clear(); for (int i = 0; i < 700; i++) app.dust.Add((byte)Mat.Sand); int X = 405 + dx, Y = 36 + dy; app.target = new Vector2(X, Y); int all = 0, near = 0, side = Math.Sign(dx), n = 0; Fill(app.grid, Mat.Rock, side > 0 ? X : X - 6, 12, side > 0 ? X + 6 : X, Y + 60);
            for (; n < 200; n++) { app.erasing = app.dust.Count > 0; app.Step(); for (int v = 12; v < Y + 60; v++) for (int u = 1; u < 6; u++) if (app.grid.Get(X - side * u, v) == Mat.Sand && v > Y - 25) { all++; if (Math.Abs(v - Y) < 14) near++; } if (app.dust.Count == 0 && n > 100) break; } app.erasing = false; Is("at " + dx + "," + dy + " " + near + " of " + all, all > 20 && near > all * .6f); told.Add(near * 100 / Math.Max(1, all) + "%");
        }
        End("what the vacuum blows out goes where he points");

        // the mirror and the prism: still, it gets him; moving once the line is there, it does not
        foreach (string id in new[] { "espejo", "prisma" })
        {
            int still = 0, moving = 0, fired = 0, most = 0; for (int go = 0; go < 16; go++)
            {
                Set(300); Random.InitState(go * 7 + 1); var a = Put(id, 520, 30 + go * 3); a.him = true; bool fires = false; int way = 0; for (int i = 0; i < 420 && !fires; i++) { app.actors.Hurt(a, 0, null, true); bool on = Actors.Locked(a); if (on && way == 0) { way = go % 4 < 2 ? 1 : -1; app.bodies.harms.all.Clear(); } int had = a.left; app.Step(go % 2 == 1 ? way : 0); fires = had > 0 && a.left == 0; most = Math.Max(most, app.shots.paths.Count(s => s.s.by == a)); }
                if (!fires) { Is(id + " does not fire", false); continue; } fired++; app.Step(); app.Step(); if (Harmed()) { if (go % 2 == 1) moving++; else still++; }
            }
            Is(id + " gets him still " + still + " of 8, moving " + moving + " of 8", still >= 6 && moving <= 2); Is(id + " fires " + most, most == (id == "prisma" ? 5 : 1)); told.Add(id + ": still " + still + ", moving " + moving + " of 8");
        }
        foreach (var p in new[] { Projectile.Drill, Projectile.HeatRay, Projectile.Lightning, Projectile.Disintegrator })
        {
            Set(100); app.hunted = false; var a = Put("prisma", 300, 40); app.shots.Launch(app.grid, new Vector2(262, 60), Vector2.right, 0, p, 1); int most = 0; Vector2 speed = default; for (int i = 0; i < 40; i++) { app.Step(); var his = app.shots.list.FindAll(s => s.by == a); if (his.Count > most) { most = his.Count; speed = his[0].speed; } } Is(p.name + " hurts it", a.life == a.type.life); Is(p.name + " comes back as " + most, most == 3); Is(p.name + " comes back slower", speed.magnitude > p.slowest);
        }
        { Set(100); app.hunted = false; var a = Put("prisma", 300, 40); app.shots.Launch(app.grid, new Vector2(200, 60), Vector2.right, 0, Projectile.Heavy, 1); for (int i = 0; i < 60; i++) app.Step(); Is("a shell does nothing to it", a.life < a.type.life); }
        End("the rays of the mirror and the prism are seen coming, and those that get to the prism come back as three");

        // a leap hurts whoever it goes by
        foreach (var t in ActorType.All.Where(t => t.pounces)) foreach (int walk in new[] { 0, 1 })
        {
            int leaps = 0, hits = 0; for (int go = 0; go < 12; go++)
            {
                Set(300); Random.InitState(go + 3); var a = Put(t.id, 300 + 74 * (go % 2 == 0 ? 1 : -1)); a.him = true; bool leapt = false; for (int i = 0; i < 200 && !leapt; i++) { a.cool = 40; a.him = true; a.since = 0; a.state = Actor.State.Hunts; app.Step(walk * (go % 4 < 2 ? 1 : -1)); leapt = a.lunge > 0 && a.pounced > 100; } if (!leapt) continue; leaps++; app.bodies.harms.all.Clear(); bool hit = false; for (int i = 0; i < 70 && !hit; i++) { a.cool = Math.Max(a.cool, 40); app.Step(walk * (go % 4 < 2 ? 1 : -1)); hit = Harmed(); } if (hit) hits++;
            }
            Is(t.id + (walk > 0 ? " walking" : " still") + ": " + hits + " of " + leaps, leaps > 3 && hits >= leaps * (walk > 0 ? .5f : .9f)); told.Add(t.id + (walk > 0 ? " w " : " ") + hits + "/" + leaps);
        }
        End("a leap hurts whoever it goes by");

        // they fire from as far as they can see him
        foreach (var t in ActorType.All.Where(t => t.Fires && !t.above && !t.echoes && t.gait != Gait.Stands && !t.wary))
        {
            Set(300); float off = t.range * .85f; var a = Put(t.id, 300 + off, t.gait == Gait.Flies ? 60 : 13); a.him = true; a.since = 0; a.state = Actor.State.Hunts; a.cool = 10; a.facing = -1; float from = 0; for (int i = 0; i < 100 && from == 0; i++) { a.since = 0; a.him = true; app.Step(); if (app.shots.list.Exists(s => s.by == a)) from = Mathf.Abs(a.x - app.player.X); else if (a.type.shot.cuts > 0 && a.cool > a.type.wait - 20 && a.left == 0) from = Mathf.Abs(a.x - app.player.X); } Is(t.id + " fires from " + from + ", its range " + t.range, from > t.range * .6f); told.Add(t.id + " " + from.ToString("0"));
        }
        End("those who fire do so from far");

        // the leviathan: spores that float and hurt, and pollen that makes him dizzy and mushrooms where it lands
        {
            var (w, h) = (App.W, App.H); Before(31, "portal"); app.hunted = true; app.immortal = true; var (x, y) = Hollow_(); app.actors.Forget(a => true); app.decos.Clear(); app.player.MoveTo(x - 60, y - 39); var a = app.actors.Add(ActorType.Of("leviatan"), new Vector2(x + 60, y + 20)); int spores = 0, pollen = 0; bool dizzy = false; app.bodies.harms.all.Clear(); bool hurt = false;
            for (int i = 0; i < 1500; i++) { app.Step(); if (app.actors.list.Count > 1) app.actors.Forget(o => o != a); spores = Math.Max(spores, app.shots.list.Count(s => s.by == a)); pollen = Math.Max(pollen, app.grid.Count(Mat.Pollen)); dizzy |= app.player.stains.Has(Stain.Dizzy); hurt |= Harmed(); } int grown = app.decos.Count(d => d.kind == "hongo");
            Is("spores " + spores, spores >= 3); Is("they do not hurt", hurt); Is("pollen " + pollen, pollen is > 60 and < 2500); Is("mushrooms " + grown, grown is > 3 and < 46); Is("not dizzy", dizzy); told.Add(spores + " spores, " + pollen + " of pollen, " + grown + " mushrooms");
            app.actors.Forget(o => true); app.hunted = false; app.player.MoveTo(x - 230, y - 39); int gas = 0; foreach (var d in app.decos.ToArray()) { int X = d.x - app.level.zx * Cells.Zone, Y = d.y - app.level.zy * Cells.Zone; for (int v = 1; v < 9; v++) for (int u = -4; u < 5; u++) if (app.grid.Get(X + u, Y + v) == Mat.Air) app.grid.Set(X + u, Y + v, Mat.Fire); } for (int i = 0; i < 200; i++) { app.Step(); gas = Math.Max(gas, app.grid.Count(Mat.FungusGas)); } Is("burnt they give " + gas, gas > 20);
            // what the obelisk gives for each wave
            for (int won = 1; won <= 5; won++) { Hollow_(); app.decos.Clear(); app.Reward(x, y - 39, won); var parts = app.decos.Where(d => d.holds is Module).Select(d => d.holds).ToList(); var guns = app.decos.Where(d => d.holds is Weapon).Select(d => ((Weapon)d.holds).type.level).ToList(); Is("after " + won + ": " + parts.Count + " modules, weapons of " + string.Join(",", guns), parts.Count == won && parts.Distinct().Count() == won && guns.Count == 1 && guns[0] == won); }
            Leave_(w, h);
        }
        End("the leviathan sheds spores and pollen, and the obelisk gives as many modules as waves and a weapon of that level");
        app.hunted = true; if (app.armed) app.Arm(); Bare();
    }
}
