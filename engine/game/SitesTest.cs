using System;
using System.Collections.Generic;
using System.Linq;
using Core;
using Engine;
using Vector2 = Engine.Vector2;

// The structures: that every map has as many as it should, apart from each other and with a way to each; what is in them, taken, broken, saved; and that the way out is shut to all but him
public partial class SelfTest
{
    void Sites() { Laid(); Furnished(); Sealed(); }

    void Laid()
    {
        var wrong = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); } const int Many = 12; var maps = new Map[Many]; System.Threading.Tasks.Parallel.For(0, Many, s => maps[s] = new Map(500 + s * 41)); int nearest = int.MaxValue; var counts = new Dictionary<string, List<int>>();
        var limits = new (string kind, int least, int most)[] { ("capsula", 1, 3), ("mina", 0, 2), ("nido", 2, 4), ("puesto", 1, 2), ("campamento", 1, 3), ("derrumbe", 1, 3), ("deposito", 0, 2), ("laboratorio", 0, 1), ("portal", 1, 1), ("inicio", 1, 1) };
        foreach (var m in maps)
        {
            string of = "seed " + m.seed + ": "; foreach (var (kind, least, most) in limits) { int n = m.sites.Count(s => s.kind == kind); Is(of + n + " " + kind, n >= least && n <= most); if (!counts.TryGetValue(kind, out var l)) counts[kind] = l = new List<int>(); l.Add(n); }
            for (int a = 0; a < m.sites.Count; a++) for (int b = a + 1; b < m.sites.Count; b++) { var p = m.sites[a]; var q = m.sites[b]; int gx = Math.Max(p.x0 - q.x1, q.x0 - p.x1), gy = Math.Max(p.y0 - q.y1, q.y0 - p.y1), gap = Math.Max(gx, gy); nearest = Math.Min(nearest, gap); Is(of + p.kind + " and " + q.kind + " are " + gap + " apart", gap >= 30); }
            // he gets in at one of its doors, and back out
            var fits = new bool[0]; var to = m.Reach(m.start, out _); var back = m.Reach(m.portal, out _); foreach (var s in m.sites) { if (s.doors.Count == 0 || s.kind == "inicio") continue; bool gets = false; foreach (var (dx, dy) in s.doors) for (int v = -6; v <= 6; v++) for (int u = -4; u <= 4; u++) { int i = Math.Clamp(dy + v, 1, Map.H - 9) * Map.W + Math.Clamp(dx + u, 1, Map.W - 2); gets |= !float.IsInfinity(to[i]) && !float.IsInfinity(back[i]); } Is(of + "no way to the " + s.kind + " at " + s.x0 + "," + s.y0, gets); }
        }
        foreach (var (kind, least, most) in limits) if (least < most && counts[kind].Distinct().Count() < 2) Is("always as many of " + kind, false);
        Add("every map has its structures, apart from each other and with a way to each", wrong.Count == 0, wrong.Count == 0 ? Many + " maps; the nearest two, " + nearest * Map.Point + " cells apart; " + string.Join(", ", counts.Where(c => c.Value.Max() > c.Value.Min()).Select(c => c.Key + " " + c.Value.Min() + " to " + c.Value.Max())) : "WRONG: " + wrong.Count + ": " + string.Join("; ", wrong.Take(8)));
    }

    // a level, and him where that structure of it is
    Map.Site Before(int seed, string kind) { app.seed = seed; app.floor = 1; app.plan = app.LevelOne; app.furnishes = true; app.Reset(); app.immortal = app.endless = true; app.zoned = true; app.Follow(10); var s = app.level.map.sites.Find(o => o.kind == kind); if (s != null) app.Go((s.x0 + s.x1) * Map.Point / 2, (s.y0 + s.y1) * Map.Point / 2); return s; }
    void Leave_(int w, int h) { app.zoned = false; app.hunted = true; app.plan = TestRoom; app.Sized(w, h); app.Reset(); Bare(); }

    void Furnished()
    {
        var wrong = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); } var (w, h) = (App.W, App.H); var told = new List<string>(); int guns = 0, parts = 0; double most = 0;
        // each kind of them, in one map or another: something in it, nothing in the rock and none upon another
        foreach (var kind in new[] { "capsula", "mina", "nido", "puesto", "campamento", "derrumbe", "deposito", "laboratorio", "portal" })
        {
            Map.Site s = null; for (int seed = 11; s == null && seed < 15; seed++) s = Before(seed, kind); if (s == null) { Is("no " + kind, false); continue; } most = Math.Max(most, app.moved_); var its = app.decos.Where(d => d.x > s.x0 * Map.Point - 300 && d.x < s.x1 * Map.Point + 300 && d.y > s.y0 * Map.Point - 100 && d.y < s.y1 * Map.Point + 160).ToList(); int buried = its.Count(d => d.how == Deco.How.Rests && app.Ground_(d.x - app.level.zx * Cells.Zone, d.y - app.level.zy * Cells.Zone + 9)); Is(kind + ": " + its.Count + " things", its.Count >= (kind == "derrumbe" ? 4 : 8)); Is(kind + ": " + buried + " in the ground", buried <= 1);
            var rest = its.Where(d => d.how == Deco.How.Rests && d.kind is not ("puntal" or "puntal-acero")).ToList(); int over = 0; for (int a = 0; a < rest.Count; a++) for (int b = a + 1; b < rest.Count; b++) if (Math.Abs(rest[a].x - rest[b].x) < (rest[a].Pic.w + rest[b].Pic.w) * .5f - 3 && Math.Abs(rest[a].y - rest[b].y) < 12) over++; Is(kind + ": " + over + " one upon another", over == 0); guns += its.Count(d => d.holds is Weapon); parts += its.Count(d => d.holds is Part); told.Add(kind + " " + its.Count);
            if (kind != "portal" && kind != "derrumbe" && kind != "deposito") Is(kind + ": nobody lives there", app.actors.list.Count > 0);
        }
        Is("only " + guns + " weapons and " + parts + " parts", guns >= 4 && parts >= 4);
        // taken: with room, and without, when it changes places with the one in his hands
        Before(11, "capsula"); var l = app.level; var gun = app.decos.Find(d => d.holds is Weapon); if (gun == null) Is("no weapon by the pod", false); else
        {
            var its = (Weapon)gun.holds; void By(Deco d) { app.player.MoveTo(d.x - l.zx * Cells.Zone - 4, d.y - l.zy * Cells.Zone + 1); } app.held = 0; app.arms[3] = null; By(gun); Is("it is not found", app.Found() == gun); Is("it is not taken", app.Pick() && app.arms[3] == its && !app.decos.Contains(gun)); app.Kit(); var mine = app.arms[0]; app.decos.Add(gun); gun.holds = its; By(gun); Is("it does not change places", app.Pick() && app.arms[0] == its && gun.holds == mine && app.decos.Contains(gun)); int bag = app.pack.bag.Count(b => b != null); var part = new Deco { kind = "modulo", x = gun.x + 200, y = gun.y + 60, holds = Module.Two, how = Deco.How.Rests }; app.decos.Add(part); By(part); Is("a part is not taken", app.Pick() && app.pack.bag.Count(b => b != null) == bag + 1);
        }
        // it falls when its ground goes, an explosion tears it, and eggs that are shot at hatch
        {
            int x = App.W / 2, y = App.H / 2; for (int v = -60; v < 60; v++) for (int u = -90; u < 90; u++) app.grid.Set(x + u, y + v, v < -20 && v > -30 || v < -50 ? Mat.Metal : Mat.Air); app.player.MoveTo(x - 60, y - 19); app.hunted = false; Deco Put(string kind, int look, int u) { var d = new Deco { kind = kind, look = look, x = x + u + l.zx * Cells.Zone, y = y - 20 + l.zy * Cells.Zone, how = Deco.How.Rests }; app.decos.Add(d); return d; }
            app.Follow(10); var box = Put("caja-herramientas", 0, 30); for (int i = 0; i < 40; i++) app.Step(); int was = box.y; for (int v = -30; v < -20; v++) for (int u = 5; u < 60; u++) app.grid.Set(x + u, y + v, Mat.Air); for (int i = 0; i < 120; i++) app.Step(); Is("it falls " + (was - box.y) + " and not 30", was - box.y is > 26 and < 34); var tent = Put("carpa", 0, -30); app.grid.Detonate(x - 30, y - 14, 14, Mat.Air, 0, Mat.Air); for (int i = 0; i < 4; i++) app.Step(); Is("an explosion leaves it whole", tent.less > 60);
            for (int v = -30; v < -20; v++) for (int u = -90; u < 90; u++) app.grid.Set(x + u, y + v, Mat.Metal); app.actors.Forget(_ => true); var eggs = Put("huevos", 2, 50); for (int i = 0; i < 30; i++) app.Step(); Is("they hatch by themselves", !eggs.spent); app.shots.Launch(app.grid, new Vector2(x, y - 15), new Vector2(1, 0), 6, Projectile.Bolt, 1); for (int i = 0; i < 60 && !eggs.spent; i++) app.Step(); Is("shot at, " + app.actors.list.Count + " come out", eggs.spent && app.actors.list.Any(a => a.type.id == "larva"));
        }
        // gone far off and back, and saved: there is as much as there was
        Before(12, "nido"); l = app.level; for (int i = 0; i < 20; i++) app.Step(); var at = ((int)app.player.X + l.zx * Cells.Zone, (int)app.player.Y + l.zy * Cells.Zone); int things = app.decos.Count, done = l.furnished.Count, folk = app.actors.list.Count, objects = app.bodies.list.Count; var (sx, sy) = Level.Cell(l.map.start); var where = (l.zx, l.zy); app.Go(sx, sy); app.Go((where.zx + 4) * Cells.Zone, (where.zy + 3) * Cells.Zone + 200); Is("back there: " + (l.zx, l.zy) + " and not " + where, (l.zx, l.zy) == where);
        Is("creatures " + folk + ", then " + app.actors.list.Count, app.actors.list.Count >= folk && app.actors.list.Count <= folk + 40); int now = app.decos.Count; InFolder(() => { app.Save(true); app.plan = TestRoom; app.Sized(w, h); app.Reset(); Is("read", app.Load()); Is("read with " + app.decos?.Count + " things and not " + now, app.decos?.Count == now && app.level.furnished.Count == l.furnished.Count && app.decos.Count(d => d.holds != null) == l.decos.Count(d => d.holds != null)); });
        Leave_(w, h); Add("what is in the structures stands where it should, can be taken, falls, breaks, hatches and is kept", wrong.Count == 0, wrong.Count == 0 ? string.Join(", ", told) + "; " + guns + " weapons and " + parts + " parts; a move of the window, at the most " + most.ToString("0") + " ms" : "WRONG: " + string.Join("; ", wrong.Take(9)));
    }

    void Sealed()
    {
        var wrong = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); } var (w, h) = (App.W, App.H); var s = Before(21, "portal"); var l = app.level; app.actors.Forget(_ => true); int Cx(int px) => px * Map.Point + 4 - l.zx * Cells.Zone; int Cy(int py) => py * Map.Point - l.zy * Cells.Zone; var (left, floor) = s.veils[0]; var (right, floorR) = s.veils[1]; int x0 = Cx(left), x1 = Cx(right), y0 = Cy(floor), y1 = Cy(floorR);
        // he stands within, and they want him: of each way of getting about, from both sides, and none gets in nor sees him
        app.hunted = true; app.player.MoveTo((x0 + x1) / 2, app.Portal.y + 4); app.Follow(10); for (int i = 0; i < 20; i++) app.Step(); foreach (var id in new[] { "acaro", "sabueso", "vigia", "soldado", "larva", "infectado" }) { app.actors.Add(ActorType.Of(id), new Vector2(x0 - 22, y0 + 3)); app.actors.Add(ActorType.Of(id), new Vector2(x1 + 22, y1 + 3)); } int came = app.actors.list.Count, inside = 0, saw = 0; string whom = ""; Is("only " + came + " to try", came >= 8);
        for (int i = 0; i < 900; i++) { if (i % 100 == 0) foreach (var a in app.actors.list) if (!a.Dead) { a.heed = new Vector2(app.player.X, app.player.Y + 10); a.since = 0; a.patience = 900; a.state = Actor.State.Looks; a.way = null; } app.Step(); foreach (var a in app.actors.list) { if (a.Dead) continue; int gx = ((int)a.x + l.zx * Cells.Zone) / Map.Point, gy = ((int)a.y + 6 + l.zy * Cells.Zone) / Map.Point; if (gx > left && gx < right && l.map.sites[Math.Max(0, l.map.made[gy * Map.W + gx] - 1)] == s && l.map.made[gy * Map.W + gx] > 0) { inside++; whom = a.type.id + " at " + (int)(a.x - x0) + "," + (int)(a.y - y0) + " on step " + i; } if (a.him) saw++; } } Is(inside + " times was one of them inside, " + whom, inside == 0); Is(saw + " times one of them saw him", saw == 0);
        // what is shot ends at the veil, from without and from within
        app.actors.Forget(_ => true); foreach (var (from, way) in new[] { (x0 - 30, 1), (x0 + 30, -1) }) { app.shots.Launch(app.grid, new Vector2(from, y0 + 22), new Vector2(way, 0), 2, Projectile.Bolt, 1); app.shots.Launch(app.grid, new Vector2(from, y0 + 30), new Vector2(way, 0), 2, Projectile.Drill, 1); bool past = false; for (int i = 0; i < 40; i++) { app.Step(); foreach (var b in app.shots.list) if (way > 0 ? b.at.x > x0 + 5 : b.at.x < x0 - 5) { past = true; whom = way + " " + (b.at.x - x0) + " " + (b.at.y - y0) + " from " + b.from; } } Is("a shot goes through it, " + whom, !past); }
        // and he walks in, without stopping
        app.player.MoveTo(x0 - 26, y0 + 1); for (int i = 0; i < 90 && app.player.X < x0 + 14; i++) app.Step(1); Is("he does not walk in: " + (app.player.X - x0), app.player.X >= x0 + 14);
        // nothing breaks it; and nobody goes for a walk there
        int stone = app.grid.Count(Mat.Sill); app.player.MoveTo((x0 + x1) / 2, app.Portal.y + 4); app.grid.Detonate(x0 + 20, y0 - 4, 70, Mat.Air, 0, Mat.Fire); app.grid.Detonate((x0 + x1) / 2, y0 + 60, 90, Mat.Molecular, 400, Mat.Plasma); for (int i = 0; i < 200; i++) app.Step(); Is("broken: " + (stone - app.grid.Count(Mat.Sill)), Math.Abs(stone - app.grid.Count(Mat.Sill)) <= stone / 2000);
        var (px, py) = app.Portal; Is("they mind it far off", app.Dread(px + 500, py) == 0 && app.Dread(px, py + 30) > .9f); app.hunted = false; app.player.MoveTo((x0 + x1) / 2, py + 4); int near = 0, all = 0; for (int k = 0; k < 6; k++) { var a = app.actors.Add(ActorType.Of("vigia"), new Vector2(x1 + 40 + k * 20, y1 + 20)); if (a == null) continue; for (int i = 0; i < 400; i++) { a.age = 420 - a.id % 420; app.Step(); all++; if (app.Dread(a.goal.x, a.goal.y) > app.Dread(a.home.x, a.home.y) + .001f) near++; } } Is(near + " of " + all + " walks towards it", all > 0 && near == 0);
        Leave_(w, h); Add("the way out is shut to all but him: nobody gets in, sees him or shoots through the veils, nothing breaks it, and they would rather be elsewhere", wrong.Count == 0, wrong.Count == 0 ? came + " tried for 15 s, from both sides" : "WRONG: " + string.Join("; ", wrong.Take(9)));
    }
}
