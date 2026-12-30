using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Core;
using Engine;
using Random = Engine.Random;
using Vector2 = Engine.Vector2;

// The levels: that any seed gives one that can be gone through, with all that must be in it, and that the window on it goes along without losing or moving anything
public partial class SelfTest
{
    void Maps()
    {
        var wrong = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); } var clock = System.Diagnostics.Stopwatch.StartNew(); var portals = new HashSet<int>(); /* the parts of a large one share a wall with the next: a few columns, or between its two rows, one or two points */ float least = 1; const int Many = 12;
        var maps = new Map[Many]; System.Threading.Tasks.Parallel.For(0, Many, s => maps[s] = new Map(100 + s * 37)); foreach (var m in maps)
        {
            string of = "seed " + m.seed + ": "; int row = (Map.High - m.start.y * Map.Point) / 484, col = m.start.x * Map.Point / 854; Is(of + "he begins in window " + col + ":" + row, col == 8 && row == 2); int over = 0; for (int x = 0; x < Map.W; x++) for (int y = m.top[x] + 3; y < Map.H; y++) if (m.at[y * Map.W + x] != 0) over++; Is(of + over + " points of something over the surface", over == 0); for (int x = Map.W / 2 - 40; x < Map.W / 2; x++) if (m.top[x] > m.start.y + 40) Is(of + "a hill on him", false); int down = (Map.High - m.portal.y * Map.Point) / 484; Is(of + "the portal in row " + down, down >= 18); portals.Add(m.portal.x / 100);
            Is(of + "rooms", m.rooms.Count(r => r.name == "inicio") == 1 && m.rooms.Count(r => r.name == "portal") == 1 && m.sites.Count >= 7); foreach (var a in m.rooms) foreach (var b in m.rooms) if (a != b && a.x0 <= b.x1 && b.x0 <= a.x1 && a.y0 <= b.y1 && b.y0 <= a.y1 && !(a.name == b.name && (Math.Min(a.x1 - b.x0, b.x1 - a.x0) < 24 || Math.Min(a.y1 - b.y0, b.y1 - a.y0) < 3))) Is(of + a.name + " over " + b.name + " " + (a.x0, a.x1, a.y0, a.y1) + (b.x0, b.x1, b.y0, b.y1), false);
            // down to it and back up, on what the tank gives; and most of what is open can be got to
            var to = m.Reach(m.start, out _); var back = m.Reach(m.portal, out _); bool Gets(float[] f, (int x, int y) p) { for (int k = 0; k < 12; k++) if (!float.IsInfinity(f[(p.y + k) * Map.W + p.x])) return true; return false; } Is(of + "no way down", Gets(to, m.portal)); Is(of + "no way back up", Gets(back, m.start)); least = Mathf.Min(least, m.share);
            for (int x = 0; x < Map.W; x++) if (m.at[x] == 0 || m.at[(Map.H - 1) * Map.W + x] != 0) { Is(of + "open at its foot, or shut at its top", false); break; }
        }
        // and cell by cell, he himself, box and all, goes down it: the grain of the rock shuts nothing
        foreach (var m in maps.Take(3))
        {
            var zones = new Dictionary<int, byte[]>(); bool Rock(int x, int y) { int zx = x / Cells.Zone, zy = y / Cells.Zone, k = zy * 100 + zx; if (!zones.TryGetValue(k, out var z)) zones[k] = z = m.Detail(zx, zy); return z[(y % Cells.Zone) * Cells.Zone + x % Cells.Zone] != 0; }
            bool Room(int x, int y) { for (int v = 0; v < Player.Tall; v++) for (int u = 0; u < Player.Wide; u += v % 33 == 0 ? 1 : 9) if (Rock(x + u, y + v)) return false; return true; } int shut = 0; foreach (var p in m.Route(m.start, m.portal)) if (!Room(p.x * 8 - 1, p.y * 8 + 3)) shut++; Is("seed " + m.seed + ": " + shut + " places on the way down where he does not fit", shut == 0);
        }
        Is("he gets to " + (least * 100).ToString("0") + "% of the worst", least > .85f); Is("the portal is always about the same place", portals.Count > 5); var one = new Map(100); Is("the same seed gives another", one.at.AsSpan().SequenceEqual(maps[0].at)); Is("another seed gives the same", !maps[1].at.AsSpan().SequenceEqual(maps[0].at)); var d1 = one.Detail(5, 9).AsSpan(0, Cells.Zone * Cells.Zone).ToArray(); Is("a zone is not made twice alike", d1.AsSpan().SequenceEqual(maps[0].Detail(5, 9).AsSpan(0, Cells.Zone * Cells.Zone)));
        Add("any seed gives a level that can be gone through, down and up again, with all that must be in it", wrong.Count == 0, wrong.Count == 0 ? Many + " seeds; at the worst he gets to " + (least * 100).ToString("0.0") + "% of what is open; " + (clock.Elapsed.TotalMilliseconds / Many).ToString("0") + " ms each" : "WRONG: " + string.Join("; ", wrong.Take(8)));
    }

    void Levels()
    {
        var wrong = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); } var (w, h) = (App.W, App.H); app.furnishes = false; app.seed = 7; app.floor = 1; app.plan = app.LevelOne; app.Reset(); app.immortal = app.endless = true; app.dark = true; app.zoned = true; app.Follow(10); var l = app.level; var moves = new List<double>();
        (int x, int y) World() => ((int)app.player.X + l.zx * Cells.Zone, (int)app.player.Y + l.zy * Cells.Zone); void To(int x, int y) { app.Go(x, y); app.player.MoveTo(x - l.zx * Cells.Zone, y - l.zy * Cells.Zone); app.Follow(10); }
        // nothing in the window is other than the map has it, wherever it has gone, but for what is put aside
        string Off() { int n = 0; for (int y = 0; y < Level.Down; y++) for (int x = 0; x < Level.Across; x++) { var made = l.map.Detail(l.zx + x, l.zy + y); for (int v = 0; v < Cells.Zone; v += 3) for (int u = 0; u < Cells.Zone; u++) { int i = (y * Cells.Zone + v) * App.W + x * Cells.Zone + u; byte is_ = app.grid.mat[i]; if (is_ != made[v * Cells.Zone + u] && is_ != (byte)Mat.Actor && !app.grid.held[i]) n++; } } return n.ToString(); }
        Is("as it is made it is not as the map: " + Off(), Off() == "0"); var begun = World(); Is("he begins at " + begun, Mathf.Abs(begun.x - l.map.start.x * 8) < 20 && Mathf.Abs(begun.y - l.map.start.y * 8) < 90);
        // out on the ground it is day: from the first picture he sees all of it, behind him too, and who is there; in the caves only what he looks at, and in the room to try things in there is no day
        void Day(string when)
        {
            app.sight = new Sight(App.W, App.H); app.sight.LookAtOnce(Vector2.right); app.Draw(); int px = (int)app.player.X, dark = 0, all = 0; for (int x = px - 400; x < px - 20; x += 5) { int g = (l.map.top[(x + l.zx * Cells.Zone) / Map.Point] + 1) * Map.Point - l.zy * Cells.Zone; if (g < 40 || g > App.H - 60) continue; foreach (int up in new[] { -20, 6, 60 }) { all++; if (app.sight.Known(x, g + up) < 1 || app.sight.Seen(x, g + up) < 1 || px - x > 100 && app.sight.Looks(x, g + up) > 0) dark++; } if (app.sight.Known(x, g - 160) > .5f) dark++; }
            Is(when + ", behind him " + dark + " places of " + all + " are not as by day", all > 150 && dark == 0); var c = app.pixels[(app.player.Cy + 60) * App.W + px - 200]; Is(when + ", the sky behind him is black", c.r + c.g + c.b > 0);
        }
        Is("a number of liquid that no survey gave", app.grid.Joined(int.MaxValue, App.H) == 0 && app.grid.Joined(-1, App.H) == 0);
        Day("as he begins"); { var (dx, dy) = Level.Cell(l.map.portal); To(dx, dy); int mx = (int)app.player.X, my = (int)app.player.Y; Is("day by the portal", Sight.Day(mx, my) == 0 && Sight.Day(mx, my + 400) == 0); To(begun.x, begun.y); Day("come back up"); }
        // a hole, water in it, a crate and a creature by it; he goes far off and comes back
        int hx = (int)app.player.X + 40, hy = (int)app.player.Y; app.grid.Detonate(hx + 60, hy - 30, 50, Mat.Air, 0, Mat.Air); for (int i = 0; i < 30; i++) app.Step(); app.bodies.Drop(new Vector2(hx - 90, hy + 40), Prop.Crate); app.actors.Add(ActorType.Of("sabueso"), new Vector2(hx - 130, hy + 4)); for (int y = 0; y < 14; y++) for (int x = 0; x < 30; x++) if (app.grid.Get(hx + 45 + x, hy + 20 + y) == Mat.Air) app.grid.Set(hx + 45 + x, hy + 20 + y, Mat.Water); for (int i = 0; i < 260; i++) app.Step();
        int water = app.grid.Count(Mat.Water), holes = int.Parse(Off()), crates = app.bodies.list.Count(b => b.prop == Prop.Crate), folk = app.actors.list.Count; var box = app.bodies.list.Find(b => b.prop == Prop.Crate); var at = box.physics.position * App.CellsPerMetre + new Vector2(l.zx, l.zy) * Cells.Zone; app.sight.LookAtOnce(Vector2.right); for (int k = 0; k < 40; k++) app.Draw(); int known = 0; for (int i = 0; i < app.sight.known.Length; i += 7) if (app.sight.known[i] > 0) known++;
        Is("nothing to lose: " + water + " " + holes + " " + crates + " " + folk, water > 50 && holes > 200 && crates == 1 && folk == 1 && known > 500);
        var way = l.map.Route(l.map.start, l.map.portal); for (float k = 0; k < way.Count; k += 1.1f) { var p = way[(int)k]; app.player.MoveTo(p.x * 8 - l.zx * Cells.Zone, p.y * 8 - l.zy * Cells.Zone); int z = l.zx * 100 + l.zy; app.Step(); app.Follow(1 / 60f); if (z != l.zx * 100 + l.zy) moves.Add(app.moved_); if ((int)k % 60 == 0) app.Draw(); if (Mathf.Abs(World().x - p.x * 8) > 40) { Is("he is not where he goes, at " + p + ": " + World(), false); break; } }
        Is("he does not get to the portal", app.AtPortal); Is("the crate goes with him", !app.bodies.list.Exists(b => b.prop == Prop.Crate)); string there = Off(); Is("down there it is not as the map: " + there, int.Parse(there) < 60); int kept = l.Kept;
        // the room of the portal stands again, and nothing breaks it
        var (px, py) = app.Portal; app.grid.Detonate(px, py - 6, 60, Mat.Air, 0, Mat.Air); for (int i = 0; i < 70; i++) app.Step(); int broken = 0; for (int x = px - 30; x < px + 30; x++) if (app.grid.Get(x, py - 10) != Mat.Sill) broken++; Is("the room of the portal is broken: " + broken, broken == 0);
        // saved there, and read; and back where he began, all is as he left it
        InFolder(() => { var was = World(); app.Save(true); long size = new FileInfo(Path.Combine(Game.Folder, App.Slot)).Length; app.plan = TestRoom; app.Sized(w, h); app.Reset(); Is("read", app.Load()); l = app.level; Is("read elsewhere: " + World() + " and not " + was, l != null && Mathf.Abs(World().x - was.x) < 3 && Mathf.Abs(World().y - was.y) < 3); Is("it takes " + size / 1000 + " KB", size < 12e6); }); app.zoned = true; app.Follow(10); for (int i = 0; i < 20; i++) app.Step();
        To(begun.x, begun.y); app.Step(); var found = app.bodies.list.Find(b => b.prop == Prop.Crate); var now = found == null ? default : found.physics.position * App.CellsPerMetre + new Vector2(l.zx, l.zy) * Cells.Zone; Is("the crate is gone, or moved: " + at + " " + now, found != null && (now - at).magnitude < 3); int left = app.grid.Count(Mat.Water), hole = int.Parse(Off()), seen = 0; for (int i = 0; i < app.sight.known.Length; i += 7) if (app.sight.known[i] > 0) seen++; Is("water " + water + " and then " + left, Mathf.Abs(water - left) <= 2); Is("the hole " + holes + " and then " + hole, Mathf.Abs(holes - hole) < 60); Is("the creature is gone", app.actors.list.Count == folk); Is("what he knew " + known + " and then " + seen, seen > known * .8f);
        for (int i = 0; i < 120; i++) app.Step(); found = app.bodies.list.Find(b => b.prop == Prop.Crate); now = found == null ? default : found.physics.position * App.CellsPerMetre + new Vector2(l.zx, l.zy) * Cells.Zone; Is("the crate falls through the ground: " + at + " " + now, found != null && (now - at).magnitude < 12);
        // objects and lamps that lie across the edges of the window, as it goes every way over them: none is lost, moved or written where it is not
        {
            To(begun.x, begun.y - 1800); var put = new List<(Bodies.Body b, Vector2 at, int cells)>(); int others = app.bodies.list.Count; Vector2 Of(Bodies.Body b) => b.physics.position * App.CellsPerMetre + new Vector2(l.zx, l.zy) * Cells.Zone;
            void Stand() { for (int v = -20; v < 60; v++) for (int u = -30; u < 30; u++) app.grid.Set(App.W / 2 + u, App.H / 2 + v, Mat.Air); app.player.MoveTo(App.W / 2, App.H / 2); app.Step(); }      // (in the middle, in a hollow: he would be put elsewhere, and the window with him)
            for (int side = 0; side < 4; side++) for (int k = 1; k < 7; k++)
            {
                int along = 200 + k * 460; var (bx, by) = side switch { 0 => (Cells.Zone, along), 1 => (App.W - Cells.Zone, along), 2 => (along, Cells.Zone), _ => (along, App.H - Cells.Zone) }; var prop = k % 2 == 0 ? Prop.Crate : Prop.Lamps[k];
                for (int v = -40; v < 40; v++) for (int u = -40; u < 40; u++) app.grid.Set(bx + u, by + v, v < -12 ? Mat.Metal : Mat.Air); app.bodies.Drop(new Vector2(bx, by + 3), prop);
            }
            app.zoned = false; app.grid.Everywhere(); for (int i = 0; i < 400; i++) Stand(); app.zoned = true; foreach (var b in app.bodies.list) put.Add((b, Of(b), b.cells.Count)); int had = app.bodies.list.Count, cut = 0; Is("only " + (had - others) + " of 24 to try with", had - others == 24); string bad = null;
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (-1, 0), (1, 0), (0, 1), (0, -1), (0, -1), (0, 1), (1, 1), (-2, -2), (1, 1) })
            {
                var (wx, wy) = (l.zx + dx, l.zy + dy); if (wx < 0 || wy < 0 || wx > Level.ZonesWide - Level.Across || wy > Level.ZonesHigh - Level.Down) { bad ??= "no level there to go to"; break; }
                app.Go(wx * Cells.Zone + Level.W / 2, wy * Cells.Zone + Level.H / 2); Stand(); app.Draw(); int held = 0, all = 0; foreach (bool h_ in app.grid.held) if (h_) held++;
                foreach (var b in app.bodies.list) { all += b.cells.Count; if (b.x0 == 0 || b.y0 == 0 || b.x1 == App.W - 1 || b.y1 == App.H - 1) cut++; foreach (var (x, y) in b.cells) if (!app.grid.In(x, y) || !app.grid.held[y * App.W + x]) bad ??= "a cell of an object that is not there, " + x + "," + y; } if (held != all) bad ??= held + " cells held and " + all + " of objects";
            }
            app.zoned = false; app.grid.Everywhere(); for (int i = 0; i < 400; i++) Stand(); app.zoned = true; Is(bad ?? "", bad == null); Is("only " + cut + " times was an object across the edge", cut > 5); Is("of " + had + " objects " + app.bodies.list.Count + " are left", app.bodies.list.Count == had);
            foreach (var (b, was, cells) in put)
            {
                Bodies.Body near = null; foreach (var o in app.bodies.list) if (o.prop == b.prop && (near == null || (Of(o) - was).sqrMagnitude < (Of(near) - was).sqrMagnitude)) near = o;
                if (near == null || (Of(near) - was).magnitude > 3 || near.cells.Count < cells * .95f) Is(b.prop.name + " at " + was + " of " + cells + " cells is at " + (near == null ? "" : Of(near) + " of " + near.cells.Count), false);
            }
        }
        // at the ends of the world, where the sky is open: what is thrown, poured or shot against them neither breaks the game nor stays in the air
        foreach (int end in new[] { 0, 1 })
        {
            int ex = end == 0 ? 40 : Map.Wide - 50, ey = (l.map.top[end == 0 ? 6 : Map.W - 7] + 6) * Map.Point; To(ex, ey); int X = ex - l.zx * Cells.Zone, Y = ey - l.zy * Cells.Zone, wall = end == 0 ? 0 : App.W - 1, before = app.bodies.list.Count; app.zoned = false; app.grid.Everywhere();
            app.bodies.Drop(new Vector2(end == 0 ? 11 : App.W - 11, Y + 120), Prop.Crate); var thrown = app.bodies.list[^1]; thrown.physics.linearVelocity = new Vector2(end == 0 ? -20 : 20, 5);
            app.grid.Detonate(wall, Y + 60, 60, Mat.Air, 0, Mat.Fire); app.grid.Detonate(end == 0 ? -30 : App.W + 30, Y + 60, 60, Mat.Water, 40, Mat.Air); app.grid.Detonate(X, App.H + 5, 60, Mat.Air, 0, Mat.Fire); foreach (var p in Projectile.All) app.shots.Launch(app.grid, new Vector2(X, Y + 40), new Vector2(end == 0 ? -1 : 1, .3f), 6, p, 1);
            for (int i = 0; i < 520; i++) { if (i % 20 == 0) { app.player.MoveTo(X, i % 40 == 0 ? Y + 20 : App.H - Player.Tall - 2); app.Draw(); } app.Step(); } if (app.bodies.list.Contains(thrown)) Is("a crate hangs at the end of the world, at " + thrown.x0 + "," + thrown.y0 + " and " + thrown.physics.linearVelocity, thrown.y0 < Y + 60); app.zoned = true;
        }
        // dead, he stays so: the run is over, and what was saved of it goes. Where there is no level, he gets up again
        var (sx, sy) = Level.Cell(l.map.portal); To(sx, sy); app.immortal = false; app.player.Immortal = false; app.player.By = "algo"; app.player.Struck(1000, 0, 0); for (int i = 0; i < 400; i++) app.Step(); Is("dead, he gets up", app.player.Dead && app.player.Cause == "algo" && app.run.steps > 0 && app.run.Told(app.player)[0].EndsWith("algo"));
        InFolder(() => { app.Save(true); Is("saved though dead", !App.Saved); Game.Write(App.Slot, s => s.WriteByte(1)); Game.Write(App.Slot, s => s.WriteByte(2)); Is("not saved", App.Saved); app.Unsave(); Is("what ended is still there", !App.Saved && Directory.GetFiles(Game.Folder, App.Slot + "*").Length == 0); });
        // begun again: the same map, whole; and out of the room to try things in, that same room
        app.endless = true; int number = app.level.number; var again = System.Diagnostics.Stopwatch.StartNew(); app.Again(); double took = again.Elapsed.TotalMilliseconds; Is("begun again it is another: " + app.level?.map.seed, app.level != null && app.level.map.seed == l.map.seed && app.level.number == number && app.level.Kept == 0 && app.endless); var (ox, oy) = Level.Cell(app.level.map.portal); app.Go(ox, oy); app.player.MoveTo(app.Portal.x, app.Portal.y); app.Step(); app.coming = Level.Ready(l.map.seed + 1, number + 1); var made_ = app.coming.Result; again.Restart(); app.Cross(); Is("the one made meanwhile is not the one he comes to", made_ != null && app.level == made_ && app.coming == null); double cross = again.Elapsed.TotalMilliseconds; Is("through the portal, not the next", app.level.map.seed == l.map.seed + 1 && app.level.map.at.AsSpan().SequenceEqual(new Map(l.map.seed + 1).at)); app.plan = app.Station; app.Reset(); app.plan = app.LevelOne; app.Again(); Is("the room begun again is a level", app.level == null && app.plan == app.LevelOne);
        moves.Sort(); Is("the window takes " + moves[moves.Count / 2].ToString("0.0") + " ms to move", moves[moves.Count / 2] < 25);
        Add("the window goes along with him through a level of 16 x 20 screens, and what he leaves is there when he comes back", wrong.Count == 0, wrong.Count == 0 ? "moved " + moves.Count + " times, half in under " + moves[moves.Count / 2].ToString("0.0") + " ms, the worst " + moves[^1].ToString("0.0") + "; " + kept + " zones kept; a level is made in " + took.ToString("0") + " ms, the next through the portal in " + cross.ToString("0") : "WRONG: " + string.Join("; ", wrong));
        app.dark = false; app.zoned = false; app.immortal = app.endless = true; app.plan = TestRoom; app.Sized(w, h); app.Reset();
    }
}
