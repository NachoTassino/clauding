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
        var limits = new (string kind, int least, int most)[] { ("capsula", 1, 3), ("mina", 0, 2), ("nido", 2, 4), ("puesto", 1, 2), ("campamento", 1, 3), ("derrumbe", 1, 3), ("deposito", 0, 2), ("laboratorio", 0, 1), ("taller", 2, 4), ("portal", 1, 1), ("inicio", 1, 1) };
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
        foreach (var kind in new[] { "capsula", "mina", "nido", "puesto", "campamento", "derrumbe", "deposito", "laboratorio", "taller", "portal" })
        {
            Map.Site s = null; for (int seed = 11; s == null && seed < 15; seed++) s = Before(seed, kind); if (s == null) { Is("no " + kind, false); continue; } most = Math.Max(most, app.moved_); var its = app.decos.Where(d => d.x > s.x0 * Map.Point - 300 && d.x < s.x1 * Map.Point + 300 && d.y > s.y0 * Map.Point - 100 && d.y < s.y1 * Map.Point + 160).ToList(); int buried = its.Count(d => d.how == Deco.How.Rests && app.Ground_(d.x - app.level.zx * Cells.Zone, d.y - app.level.zy * Cells.Zone + 9)); Is(kind + ": " + its.Count + " things", its.Count >= (kind == "derrumbe" ? 4 : 8)); Is(kind + ": " + buried + " in the ground", buried <= 1);
            var rest = its.Where(d => d.how == Deco.How.Rests && d.kind is not ("puntal" or "puntal-acero")).ToList(); int over = 0; for (int a = 0; a < rest.Count; a++) for (int b = a + 1; b < rest.Count; b++) if (Math.Abs(rest[a].x - rest[b].x) < (rest[a].Pic.w + rest[b].Pic.w) * .5f - 3 && Math.Abs(rest[a].y - rest[b].y) < 12) over++; Is(kind + ": " + over + " one upon another", over == 0); guns += its.Count(d => d.holds is Weapon); parts += its.Count(d => d.holds is Part); told.Add(kind + " " + its.Count);
            if (kind != "portal" && kind != "derrumbe" && kind != "deposito" && kind != "taller") Is(kind + ": nobody lives there", app.actors.list.Count > 0);
        }
        Is("only " + guns + " weapons and " + parts + " parts", guns >= 4 && parts >= 4);
        // taken: with room, and without, when it changes places with the one in his hands
        Before(11, "capsula"); var l = app.level; var gun = app.decos.Find(d => !d.Altar && d.holds is Weapon); if (gun == null) Is("no weapon by the pod", false); else
        {
            var its = (Weapon)gun.holds; void By(Deco d) { app.player.MoveTo(d.x - l.zx * Cells.Zone - 4, d.y - l.zy * Cells.Zone + 1); } app.held = 0; app.arms[3] = null; By(gun); Is("it is not found: he is at " + (app.player.X + l.zx * Cells.Zone - gun.x) + "," + (app.player.Y + l.zy * Cells.Zone - gun.y) + ", window " + (gun.x - l.zx * Cells.Zone) + "," + (gun.y - l.zy * Cells.Zone) + " found " + app.Found()?.kind, app.Found() == gun); Is("it is not taken", app.Pick() && app.arms[3] == its && !app.decos.Contains(gun)); app.Kit(); var mine = app.arms[0]; app.decos.Add(gun); gun.holds = its; By(gun); Is("it does not change places", app.Pick() && app.arms[0] == its && gun.holds == mine && app.decos.Contains(gun)); int bag = app.pack.bag.Count(b => b != null); var part = new Deco { kind = "modulo", x = gun.x + 200, y = gun.y + 60, holds = Module.Two, how = Deco.How.Rests }; app.decos.Add(part); By(part); Is("a part is not taken", app.Pick() && app.pack.bag.Count(b => b != null) == bag + 1);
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

    // the last two layers: who lives in the caves, and what is there for nothing
    void Layered()
    {
        var wrong = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); } foreach (var h in Map.Kinds) foreach (var (who, least, most) in h.of) Is(h.id + " is of " + who, ActorType.Of(who) != null && least <= most && most > 0); foreach (var g in Map.Growths) Is("no picture of " + g.kind, Decor.Many(g.kind) >= (g.sorts ? 3 : 1) && (!g.sorts || Decor.Many(g.kind) % 3 == 0));
        var of = new HashSet<int>(); var things = new HashSet<int>(); int least_ = 9999, most_ = 0, few = 9999, lots = 0; foreach (var m in Enumerable.Range(1, 12).AsParallel().WithDegreeOfParallelism(6).Select(k => new Map(k)).ToList())
        {
            string at = "seed " + m.seed + ": "; int n = m.herds.Count; least_ = Math.Min(least_, n); most_ = Math.Max(most_, n); few = Math.Min(few, m.growths.Count); lots = Math.Max(lots, m.growths.Count); var fits = m.Reach(m.start, out _); foreach (var h in m.herds) of.Add(h.kind); foreach (var g in m.growths) things.Add(g.kind); var third = new int[3]; var fourth = new int[4];
            foreach (var (x, y, kind, _, _) in m.herds) { var k = Map.Kinds[kind]; float deep = 1 - y / (float)Map.Surface; third[Math.Min(2, x * 3 / Map.W)]++; fourth[Math.Min(3, y * 4 / Map.Surface)]++; Is(at + k.id + " out of its depth", deep >= k.from && deep <= k.to); Is(at + "in a structure", !m.sites.Exists(s => s.kind != "inicio" && x > s.x0 - 8 && x < s.x1 + 8 && y > s.y0 - 8 && y < s.y1 + 8)); Is(at + "by the start", Math.Abs(x - m.start.x) + Math.Abs(y - m.start.y) > Map.Calm); Is(at + "in the air or out of reach", m.at[y * Map.W + x] == 0 && m.at[(y - 1) * Map.W + x] != 0 && !float.IsInfinity(fits[y * Map.W + x])); }
            Is(at + "along " + string.Join(" ", third) + ", down " + string.Join(" ", fourth), third.Min() > n / 9 && fourth.Min() > n / 16); foreach (var (x, y, kind, _, _) in m.growths) Is(at + "one in the air", m.at[y * Map.W + x] == 0 && m.at[(y + (Map.Growths[kind].hangs ? 1 : -1)) * Map.W + x] != 0); if (m.seed < 3) { var again = new Map(m.seed); Is(at + "not the same again", again.herds.SequenceEqual(m.herds) && again.growths.SequenceEqual(m.growths)); }
        }
        Is("groups " + least_ + " to " + most_, least_ >= 70 && most_ <= 110); Is("things " + few + " to " + lots, few >= 2000 && lots <= 4600); Is("never seen: " + string.Join(", ", Map.Kinds.Where((_, k) => !of.Contains(k)).Select(k => k.id)) + string.Join(", ", Map.Growths.Where((_, k) => !things.Contains(k)).Select(k => k.kind)), of.Count == Map.Kinds.Length && things.Count == Map.Growths.Length);
        // and there: each on its feet, in the open, and once only
        var (w, h_) = (App.W, App.H); app.herded = true; Before(7, "puesto"); var l = app.level; int seen = 0, stuck = 0, loose = 0, grown = 0; double worst = 0, slow = 0; foreach (int pick in new[] { 3, 25, 50, 75 })
        {
            var (x, y, _, _, _) = l.map.herds[pick]; app.Go(x * Map.Point, y * Map.Point); for (int k = 0; k < 3; k++) { System.Threading.Thread.Sleep(400); app.Go((l.zx + Level.Across / 2) * Cells.Zone + (k % 2 == 0 ? -1 : 1) * Cells.Zone, y * Map.Point); if (l.zx > 0) worst = Math.Max(worst, app.moved_); } app.Go(x * Map.Point, y * Map.Point); { var pace = System.Diagnostics.Stopwatch.StartNew(); app.player.MoveTo(x * Map.Point - l.zx * Cells.Zone - 5, y * Map.Point - l.zy * Cells.Zone + 8); var each = new List<string>(); for (int k = 0; k < 60; k++) { var t0 = pace.Elapsed.TotalMilliseconds; app.Step(); each.Add((pace.Elapsed.TotalMilliseconds - t0).ToString("0")); } Program.Log("PACE " + string.Join(" ", each) + " awake " + app.actors.list.Count(o => o.awake)); slow = Math.Max(slow, pace.Elapsed.TotalMilliseconds / 60); } int before = app.actors.list.Count, many = app.decos.Count; app.Layers(int.MaxValue); Is("twice", app.actors.list.Count == before && app.decos.Count == many); foreach (var a in app.actors.list) { seen++; if (app.Ground_((int)a.x, (int)(a.y + a.H * .5f)) && a.type.gait != Gait.Crawls) stuck++; }
            int cx = l.zx * Cells.Zone, cy = l.zy * Cells.Zone; foreach (var d in app.decos.Where(d => Map.Growths.Any(g => g.kind == d.kind) && d.x > cx + 80 && d.x < cx + App.W - 80 && d.y > cy + 80 && d.y < cy + App.H - 80)) { grown++; bool holds = false; int top = d.how == Deco.How.Hangs ? d.Pic.ay + d.Pic.h : 0; for (int u = -12; u <= 12 && !holds; u += 3) for (int v = -8; v <= 12 && !holds; v++) holds = app.Ground_(d.x - cx + u, d.y - cy + top + v); if (!holds) loose++; }
        }
        Is(stuck + " of " + seen + " in the rock", seen > 40 && stuck <= seen / 25); Is(loose + " of " + grown + " with nothing to hold them", grown > 200 && loose <= grown / 200); Leave_(w, h_); Add("who lives in the caves, and what is there for nothing, are each where they would be", wrong.Count == 0, wrong.Count == 0 ? least_ + " to " + most_ + " groups and " + few + " to " + lots + " things in each of 12 maps; " + seen + " creatures seen; the window moved in " + worst.ToString("0") + " ms at the worst, a step takes " + slow.ToString("0.0") : "WRONG: " + string.Join("; ", wrong.Take(10)));
    }

    // the altars: spread all over, where he gets to, and what they hold can be taken
    void Altared()
    {
        var wrong = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); } int least = 99, most = 0, wide = 0; var maps = new Map[8]; System.Threading.Tasks.Parallel.For(0, 8, s => maps[s] = new Map(700 + s * 37));
        foreach (var m in maps)
        {
            string of = "seed " + m.seed + ": "; int n = m.altars.Count; least = Math.Min(least, n); most = Math.Max(most, n); wide += m.altars.Count(a => a.large); Is(of + n + " altars", n is >= 18 and <= 29); var fits = m.Reach(m.start, out _); var third = new int[3]; var fourth = new int[4];
            foreach (var (x, y, _, _) in m.altars) { third[Math.Min(2, x * 3 / Map.W)]++; fourth[Math.Min(3, y * 4 / Map.Surface)]++; Is(of + "one he does not get to at " + x + "," + y, !float.IsInfinity(fits[y * Map.W + x])); Is(of + "one in the air at " + x + "," + y, m.at[y * Map.W + x] == 0 && m.at[(y - 1) * Map.W + x] != 0); Is(of + "one in a structure", !m.sites.Exists(s => x >= s.x0 && x <= s.x1 && y >= s.y0 && y <= s.y1)); }
            for (int a = 0; a < n; a++) for (int b = a + 1; b < n; b++) { var (p, q) = (m.altars[a], m.altars[b]); Is(of + "two together", (p.x - q.x) * (p.x - q.x) + 2 * (p.y - q.y) * (p.y - q.y) >= Map.AltarsNear * Map.AltarsNear); } Is(of + "along " + string.Join(" ", third) + ", down " + string.Join(" ", fourth), third.Min() >= 3 && fourth.Min() >= 2); var again = new Map(m.seed); Is(of + "not the same again", again.altars.SequenceEqual(m.altars));
        }
        // in the game: a narrow one and a wide one
        var (w, h) = (App.W, App.H); Before(21, "portal"); var l = app.level; app.actors.Forget(_ => true); app.hunted = false; app.perks.Clear(); app.Kit(); void At(Deco d) { app.player.MoveTo(d.x - l.zx * Cells.Zone - 5, d.y - l.zy * Cells.Zone + 1); app.Step(); } int stands = 0;
        foreach (bool large in new[] { false, true })
        {
            var a = l.map.altars.Find(o => o.large == large); app.Go(a.x * Map.Point, a.y * Map.Point); app.player.MoveTo(a.x * Map.Point + 40 - l.zx * Cells.Zone, a.y * Map.Point + 8 - l.zy * Cells.Zone); app.Follow(10); app.actors.Forget(_ => true); for (int i = 0; i < 30; i++) app.Step(); var d = app.decos.Find(o => o.Altar && Math.Abs(o.x - a.x * Map.Point) < 80 && Math.Abs(o.y - a.y * Map.Point) < 60); Is("no altar, large " + large, d != null); if (d == null) continue; int foot = 0; for (int u = -10; u <= 10; u += 5) for (int v = 1; v < 9; v++) if (app.Ground_(d.x - l.zx * Cells.Zone + u, d.y - l.zy * Cells.Zone - v)) { foot++; break; } Is("it stands on " + foot, foot >= 4); stands++;
            Is("it holds " + d.holds, large ? d.holds is Weapon : d.holds is Part); Is("its picture " + d.look, d.look >= 3 == large); var had = d.holds; int look = d.look; At(d); Is("not found there", app.Found() == d);
            if (large) { app.held = 1; app.arms[2] = null; Is("not taken", app.Pick() && app.arms[2] == had && d.holds == null); d.holds = had; app.arms[2] = new Weapon(WeaponType.Starter, new System.Random(1)); var mine = app.arms[1]; Is("not changed for his", app.Pick() && app.arms[1] == had && d.holds == mine && d.look == look); } else { Array.Clear(app.pack.bag, 0, app.pack.bag.Length); Is("not taken", app.Pick() && app.pack.bag.Contains(had) && d.holds == null); Is("the altar goes with it", app.decos.Contains(d) && app.Found() != d); }
        }
        int all = app.decos.Count(d => d.Altar), empty = app.decos.Count(d => d.Altar && d.holds == null); InFolder(() => { app.Save(true); app.plan = TestRoom; app.Sized(w, h); app.Reset(); Is("read", app.Load()); Is("kept " + app.decos?.Count(d => d.Altar) + " of " + all, app.decos.Count(d => d.Altar) == all && app.decos.Count(d => d.Altar && d.holds == null) == empty && empty == 1); });
        app.Kit(); Leave_(w, h); Add("altars all over the caves, each with a module or a weapon", wrong.Count == 0 && stands == 2, wrong.Count == 0 ? least + " to " + most + " in each of 8 maps, " + wide + " with a weapon" : "WRONG: " + string.Join("; ", wrong.Take(10)));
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
