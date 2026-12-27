using System;
using System.Collections.Generic;
using System.IO;
using Core;
using Engine;

// The checks of the gold he takes by touching it, and of the diamonds an explosion makes of coal
public partial class SelfTest
{
    void Treasure() { Golden(); Gems(); }

    void Golden() => InFolder(() =>
    {
        var wrong = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); }
        Bare(); app.player.MoveTo(100, 12); Fill(app.grid, Mat.GoldDust, 140, 12, 170, 24); int gold = app.grid.Count(Mat.GoldDust); for (int i = 0; i < 20; i++) app.Step(); Is("from afar " + app.player.Gold, app.player.Gold == 0);
        for (int i = 0; i < 90; i++) app.Step(1); int took = app.player.Gold, left = app.grid.Count(Mat.GoldDust); Is("took " + took + ", left " + left + " of " + gold, took > gold * .8f && took + left == gold && His(app.grid, app.player) == Player.Wide * Player.Tall);
        // poured over him, too; and no other dust
        Fill(app.grid, Mat.GoldDust, app.player.Cx, 60, app.player.Cx + 9, 69); for (int i = 0; i < 90; i++) app.Step(); Is("poured over him " + app.player.Gold, app.player.Gold + app.grid.Count(Mat.GoldDust) == gold + 100 && app.player.Gold > took + 60); took = app.player.Gold;
        foreach (var m in new[] { Mat.SilverDust, Mat.CopperDust, Mat.DiamondDust, Mat.RoseGoldDust, Mat.Sand }) { Fill(app.grid, m, app.player.Cx, 60, app.player.Cx + 9, 63); int n = app.grid.Count(m); for (int i = 0; i < 60; i++) app.Step(); Is("takes " + m, app.grid.Count(m) == n && app.player.Gold == took); }
        app.Save(true); app.Reset(); Is("a new one has " + app.player.Gold, app.player.Gold == 0); Is("saved", app.Load() && app.player.Gold == took);
        // dead he takes nothing, and does not lose what he has
        Bare(); app.player.MoveTo(100, 12); Fill(app.grid, Mat.GoldDust, 100, 50, 104, 53); for (int i = 0; i < 60; i++) app.Step(); took = app.player.Gold; app.immortal = false; app.grid.Detonate(105, 20, Cells.Largest, Mat.Air, 0, Mat.Fire); app.Step(); app.Step(); bool dead = app.player.Dead; int x = app.player.Cx, y = app.player.Cy; Fill(app.grid, Mat.GoldDust, x, y + 2, x + 3, y + 4); for (int i = 0; i < 30; i++) app.Step();
        Is("dead " + dead + " has " + app.player.Gold + " of " + took, dead && app.player.Gold == took); for (int i = 0; i < 150; i++) app.Step(); Is("back with " + app.player.Gold, !app.player.Dead && app.player.Gold >= took); app.immortal = true; Bare();
        Add("gold dust comes to him, grain by grain, and no other", wrong.Count == 0, wrong.Count == 0 ? "all of a heap of " + gold + " but " + left + "; saved, and kept when he dies" : "WRONG: " + string.Join(", ", wrong));
    });

    void Gems()
    {
        var wrong = new List<string>(); var told = new List<string>();
        for (int k = 0; k < 6; k++)
        {
            Bare(); int r = 60 + 3 * k; Fill(app.grid, Mat.Rock, 100, 12, 500, 20); Fill(app.grid, Mat.Coal, 200, 21, 400, 200); app.grid.Detonate(300, 110, r, Mat.Air, 0, Mat.Fire); app.shots.Step(app.grid, app.bodies, app.exhaust); app.grid.Step();
            int n = 0; foreach (var g in app.grid.gems) n += g.n; int blasts = app.grid.gems.Count; app.Step(); var all = app.bodies.list.FindAll(b => b.mat == Mat.Diamond); int size = all.Count > 0 ? all[0].shape.Count : 0; told.Add(n + " to " + size);
            if (blasts != 1 || n < 8 || all.Count != 1 || Mathf.Abs(size - n) > Mathf.Max(3, n * .12f)) { wrong.Add("radius " + r + ": " + n + " pressed, " + all.Count + " objects of " + size); continue; }
            for (int i = 0; i < 400; i++) app.Step(); var gem = app.bodies.list.Find(b => b.mat == Mat.Diamond); if (gem == null || gem.physics.linearVelocity.magnitude > .5f || gem.physics.position.y * 10 > 100) wrong.Add("it does not come to rest: " + (gem == null ? "gone" : gem.physics.position + " at " + gem.physics.linearVelocity.magnitude));
        }
        Bare(); Fill(app.grid, Mat.Coal, 200, 12, 400, 200); app.grid.Detonate(300, 110, 20, Mat.Air, 0, Mat.Fire); for (int i = 0; i < 30; i++) app.Step(); if (app.bodies.list.Exists(b => b.mat == Mat.Diamond) || app.grid.Count(Mat.Diamond) > 0) wrong.Add("a small explosion makes one");
        foreach (int n in new[] { 8, 30, 120, 500 }) { Bare(); app.grid.gems.Add((300, 100, n)); app.bodies.Step(null); app.grid.gems.Clear(); int size = app.bodies.list.Count == 1 ? app.bodies.list[0].shape.Count : 0; told.Add(n + " to " + size); if (Mathf.Abs(size - n) > Mathf.Max(3, n * .12f)) wrong.Add("of " + n + " one of " + size); }
        Bare(); Add("an explosion in coal leaves one diamond of the size of what it pressed", wrong.Count == 0, "cells pressed and of the diamond: " + string.Join(", ", told) + (wrong.Count > 0 ? "; WRONG: " + string.Join(", ", wrong) : ""));
    }
}
