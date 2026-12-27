using System;
using System.Collections.Generic;
using System.Linq;
using Core;
using Engine;
using Random = Engine.Random;
using Vector2 = Engine.Vector2;

// Whether those who hunt him get to him in the caves of a real level, by ways he can go, and in how long. In parts, by who: "Hunt:1/4"
partial class SelfTest
{
    static readonly (string who, float share)[] Hunters = { ("acaro", .85f), ("infectado", .6f), ("sabueso", .6f), ("acechador", .75f), ("carronero", .7f), ("saqueador", .6f), ("recluta", .7f), ("vigia", .85f), ("deriva", .7f), ("soldado", .7f), ("segador", .6f), ("infectado_blindado", .5f) };
    void Hunt()
    {
        var (part, of) = (MaterialTest.share.Item1 + 1, MaterialTest.share.Item2); var (w, h) = (App.W, App.H); var wrong = new List<string>(); var told = new List<string>(); app.furnishes = app.herded = false; app.seed = 7; app.floor = 1; app.plan = app.LevelOne; app.Reset(); app.immortal = app.endless = true; app.hunted = true; app.zoned = true; var l = app.level; var way = l.map.Route(l.map.start, l.map.portal); var steps = new List<double>(); var clock = new System.Diagnostics.Stopwatch();
        for (int n = part - 1; n < Hunters.Length; n += of)
        {
            var (id, least) = Hunters[n]; var t = ActorType.Of(id); int got = 0, all = 0; var took = new List<int>(); for (int k = 0; k < 10; k++)
            {
                // he, somewhere on the ground along the way down; and it, some 300 cells of way from there
                int at = way.Count * (k + 2) / 14; int Feet(int i) { while (i < way.Count - 60 && l.map.at[(way[i].y - 1) * Map.W + way[i].x] == 0) i++; return i; } at = Feet(at); int from = Feet(at + 38); var (a0, b0) = (way[at], way[from]); int x = a0.x * Map.Point, y = a0.y * Map.Point + 2; app.Go(x, y); app.player.MoveTo(x - l.zx * Cells.Zone, y - l.zy * Cells.Zone); app.player.stains.Clear(); app.Follow(10); app.actors.list.Clear(); app.shots = new Shots(); Random.InitState(5 + k); for (int i = 0; i < 20; i++) app.Step();
                var a = app.actors.Add(t, new Vector2(b0.x * Map.Point - l.zx * Cells.Zone + 4, b0.y * Map.Point - l.zy * Cells.Zone + 4)); if (a == null) continue; all++; a.him = true; a.since = 0; a.heed = new Vector2(app.player.X, app.player.Y); a.state = Actor.State.Hunts; app.bodies.harms.all.Clear(); bool hit = false; int s = 0;
                for (; s < 900 && !hit && !a.Dead; s++) { clock.Restart(); app.Step(); steps.Add(clock.Elapsed.TotalMilliseconds); hit = app.bodies.harms.all.Exists(o => o.who == app.player); } if (hit) { got++; took.Add(s); } if (Environment.GetEnvironmentVariable("HUNT") != null) { if (!hit && Environment.GetEnvironmentVariable("HUNTMAP") != null) { var nav = new Nav(app.grid) { barred = app.Veiled, dread = app.Dread }; int hx = app.player.Cx / 8, hy = app.player.Cy / 8, ix = (int)a.x / 8, iy = (int)a.y / 8; var on = new HashSet<(int, int)>(); if (a.way != null) foreach (var c in a.way) on.Add((c.x / 8, c.y / 8)); for (int v = Math.Max(hy, iy) + 14; v >= Math.Min(hy, iy) - 6; v--) { var line = new System.Text.StringBuilder(); for (int u = Math.Min(hx, ix) - 45; u < Math.Max(hx, ix) + 45; u++) { bool rock = app.grid.KindAt(u * 8 + 4, v * 8 + 4) == Kind.Static; line.Append(u == hx && v == hy ? 'H' : u == ix && v == iy ? 'I' : on.Contains((u, v)) ? '*' : rock ? '#' : '.'); } Console.Error.WriteLine(line); } } Console.Error.WriteLine($"{id} {k}: {(hit ? "in " + s : "no")} he {app.player.X:0},{app.player.Y:0} it {a.x:0},{a.y:0} {a.state} since {a.since} way {a.way?.Count} was {b0.x * 8 - l.zx * 512},{b0.y * 8 - l.zy * 512}"); }
            }
            took.Sort(); told.Add(id + " " + got + " of " + all + (took.Count > 0 ? ", half in " + (took[took.Count / 2] / 60f).ToString("0.0") + " s" : "")); if (got < all * least) wrong.Add(told[^1]);
        }
        steps.Sort(); app.furnishes = app.herded = true; Leave_(w, h); Add("those who hunt him get to him in the caves", wrong.Count == 0, (wrong.Count == 0 ? "" : "WRONG: " + string.Join("; ", wrong) + ". ") + string.Join("; ", told) + ". Steps: half under " + steps[steps.Count / 2].ToString("0.0") + " ms, one in a hundred over " + steps[steps.Count * 99 / 100].ToString("0.0"));
    }
}
