using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Core;
using Engine;
using Vector2 = Engine.Vector2;

// The decoration: that all of it is on something, by the whole of its root or its foot; what becomes of it when that goes; the encounters, with what each has; and the light there is down there
public partial class SelfTest
{
    void Decorations() { Rooted(); Loosened(); Many_(); Encountered(); Stirred(); Lit_(); }

    // how far each column of its root is from the rock over it, or of its foot from the ground, at the most
    int Gap(Deco d, bool hangs)
    {
        var p = d.Pic; int x = d.x - app.level.zx * Cells.Zone, y = d.y - app.level.zy * Cells.Zone, worst = 0; foreach (var (u, v) in hangs ? p.tops : p.feet) { int X = d.flip ? x - p.ax - 1 - u : x + p.ax + u, Y = y + p.ay + v, n = 0; bool holds = false; for (int k = 1; k < 9; k++) holds |= app.Ground_(X, Y - (hangs ? k : -k)); if (holds) continue; while (n < 60 && !app.Ground_(X, Y + (hangs ? n : -n))) n++; worst = Math.Max(worst, n - 1); } return worst;
    }

    void Rooted()
    {
        var wrong = new List<string>(); var (w, h) = (App.W, App.H); int hung = 0, stood = 0, off = 0; foreach (int seed in new[] { 31, 32, 33, 34, 35 })
        {
            app.seed = seed; app.floor = 1; app.plan = app.LevelOne; app.furnishes = true; app.Reset(); app.immortal = app.endless = true; app.hunted = false; app.zoned = true; app.Follow(10); var m = app.level.map; var way = m.Route(m.start, m.portal); foreach (float part in new[] { .15f, .5f, .85f }) { var p = way[(int)(way.Count * part)]; app.Go(p.x * Map.Point, p.y * Map.Point); app.actors.Forget(_ => true); }      // (what is thinner than its root is deep it goes through)
            foreach (var d in app.decos) { if (d.how is Deco.How.Fixed or Deco.How.Floats) continue; int X = d.x - app.level.zx * Cells.Zone, Y = d.y - app.level.zy * Cells.Zone; if (X < 100 || Y < 100 || X > App.W - 100 || Y > App.H - 100 || d.kind is "riel" or "puntal" or "puntal-acero" or "tanque" or "bomba" or "columna") continue; bool hangs = d.how == Deco.How.Hangs; if (hangs) hung++; else stood++; int gap = Gap(d, hangs); if (gap > 1) { off++; wrong.Add("seed " + seed + ": " + d.kind + "-" + d.look + " at " + d.x + "," + d.y + ", " + gap + " cells off"); } }
            // and there it stays, if nobody touches it
            int had = app.decos.Count; var (px, py) = (app.player.X, app.player.Y); app.player.MoveTo(App.W / 2, App.H / 2); for (int i = 0; i < 60; i++) app.Step(); int fell = app.bodies.list.Count(b => b.prop is { was: true }) + app.decos.Count(d => d.heap); if (fell > 0) wrong.Add("seed " + seed + ": " + fell + " of " + had + " came down by themselves: " + string.Join(",", app.bodies.list.Where(b => b.prop is { was: true }).Select(b => b.prop.name)));
        }
        Leave_(w, h); Add("all that hangs is in the rock by the whole of its root, and all that stands is on the ground by the whole of its foot", wrong.Count == 0 && hung > 150 && stood > 300, (wrong.Count == 0 ? "" : "WRONG: " + off + ": " + string.Join("; ", wrong.Take(8)) + " ... ") + hung + " that hang and " + stood + " that stand, in 5 maps");
    }

    // a room of metal in the middle of the window, with a roof that can be taken away; and what is put in it
    (int x, int y) Hollow_() { int x = App.W / 2, y = App.H / 2; for (int v = -80; v < 200; v++) for (int u = -260; u < 260; u++) app.grid.Set(x + u, y + v, v < -40 || v > 160 || Math.Abs(u) > 240 ? Mat.Metal : v > 120 ? Mat.Dirt : Mat.Air); app.decos.Clear(); app.actors.Forget(_ => true); foreach (var b in app.bodies.list.ToArray()) app.bodies.Remove(b); return (x, y); }
    Deco Placed(string kind, int look, int x, int y, bool hangs) { var p = Decor.Of(kind, look); var d = new Deco { kind = kind, look = look, x = x + app.level.zx * Cells.Zone, y = (hangs ? y - p.ay - p.h + 4 : y) + app.level.zy * Cells.Zone, how = hangs ? Deco.How.Hangs : Deco.How.Rests }; app.decos.Add(d); return d; }

    void Loosened()
    {
        var wrong = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); } var (w, h) = (App.W, App.H); Before(31, "portal"); var (x, y) = Hollow_(); app.hunted = false; app.player.MoveTo(x - 200, y - 39); void Go(int n) { for (int i = 0; i < n; i++) app.Step(); }
        // a stalactite over a creature: its roof goes, it comes down turning, hurts it, and is in pieces. A root that hangs beside it takes its time, hurts nobody and lies there
        Placed("estalactita", 5, x, y + 120, true); var root = Placed("liana", 2, x + 110, y + 120, true); var gun = Placed("arma", 0, x - 90, y - 40, false); gun.holds = Module.Two; Go(40); Is("it does not wait for its roof to go", app.decos.Count == 3 && root.how == Deco.How.Hangs); var who = app.actors.Add(ActorType.Of("golem"), new Vector2(x, y - 39)); var soft = app.actors.Add(ActorType.Of("golem"), new Vector2(x + 110, y - 39)); float life = who.life, other = soft.life;
        for (int v = 121; v < 160; v++) for (int u = -160; u < 160; u++) app.grid.Set(x + u, y + v, Mat.Air); int most = 0; float turned = 0, fast = 0; bool slow = true; int was = root.y; for (int i = 0; i < 160; i++) { if (!who.Dead) { who.x = x; who.y = y - 39; } soft.x = x + 110; soft.y = y - 39; app.Step(); most = Math.Max(most, app.bodies.list.Count); foreach (var b in app.bodies.list) { turned = Math.Max(turned, Math.Abs(b.physics.angularVelocity)); fast = Math.Max(fast, -b.physics.linearVelocity.y); } if (i == 50) slow = was - root.y is > 5 and < 60; }
        Is("no object of it", most > 0); Is("it does not turn", turned > 5); Is("it falls at " + fast, fast > 8); Is("who was under it is not hurt: " + who.life + " of " + life, who.life < life - 5); Is("it is not in pieces: " + most, most > 1); Is("the root comes down as a stone: " + (was - root.y), slow); Is("the root hurts", soft.life >= other); Go(300); Is("the root does not lie there", root.heap && app.decos.Contains(root) && root.Pic.h < 14); Is("the module is gone", app.decos.Contains(gun) && gun.holds == Module.Two);
        // the ground goes from under what stands: it is an object that goes down with it; and he pushes it
        foreach (var b in app.bodies.list.ToArray()) app.bodies.Remove(b); app.actors.Forget(_ => true); Placed("geoda", 0, x + 40, y - 40, false); for (int v = -41; v > -70; v--) for (int u = 0; u < 80; u++) app.grid.Set(x + u, y + v, Mat.Air); Go(120); Is("what stood hangs in the air", app.bodies.list.Count(b => b.prop is { was: true }) > 0 && app.bodies.list.All(b => b.y0 < y - 60)); Is("it gives no light", Prop.Loose("geoda").sheds);
        // a prop with a load of gravel over its boards: without the prop, all of it comes down
        foreach (var b in app.bodies.list.ToArray()) app.bodies.Remove(b); Hollow_(); var prop = Placed("puntal", 0, x, y - 40, false); int top = y - 40 + prop.Pic.ay + prop.Pic.h; for (int u = -239; u < 240; u++) for (int v = 0; v < 30; v++) app.grid.Set(x + u, top + v, v < 5 ? Mat.Wood : Mat.Gravel); Go(90); int Low() { int n = 0; for (int u = -230; u < 230; u++) for (int v = -39; v < 20; v++) if (app.grid.Get(x + u, y + v) is Mat.Gravel) n++; return n; } Is("the load does not stay up: " + Low(), Low() == 0 && app.decos.Contains(prop)); for (int u = -40; u < 40; u++) for (int v = -80; v < -40; v++) app.grid.Set(x + u, y + v, Mat.Air); Go(200); int poured = app.grid.Count(Mat.Gravel); Is("the boards stay up without their prop", app.bodies.list.Any(b => b.mat == Mat.Wood && b.prop == null) && app.grid.Get(x, top + 2) != Mat.Wood && app.grid.Get(x + 60, top + 2) != Mat.Wood);
        foreach (var b in app.bodies.list.ToArray()) app.bodies.Remove(b); app.decos.RemoveAll(d => !d.heap); { var lies = Placed("liana", 0, x + 120, y - 40, false); lies.heap = true; } app.bodies.Drop(new Vector2(x - 150, y - 10), Prop.Loose("geoda")); Go(60);
        // saved and read
        app.actors.Forget(_ => true); int objects = app.bodies.list.Count; InFolder(() => { app.Save(true); app.plan = TestRoom; app.Sized(w, h); app.Reset(); Is("read", app.Load()); Is("read with " + app.bodies.list.Count + " and not " + objects, app.bodies.list.Count == objects && app.bodies.list.All(b => b.prop is { was: true }) && app.decos.Count(d => d.heap) == 1);
            // of a level of before, when they were taller: it is not read, and there is a new one
            string file = Path.Combine(Game.Folder, App.Slot); byte[] all; using (var z = new System.IO.Compression.GZipStream(File.OpenRead(file), System.IO.Compression.CompressionMode.Decompress)) { var m = new MemoryStream(); z.CopyTo(m); all = m.ToArray(); } all[9] = 14; using (var z = new System.IO.Compression.GZipStream(File.Create(file), System.IO.Compression.CompressionLevel.Fastest)) z.Write(all); File.Delete(file + ".bak"); app.plan = TestRoom; app.Sized(w, h); bool read = true; string thrown = ""; try { read = app.Load(); } catch (Exception e) { thrown = e.Message; } Is("a level of before is read " + thrown, !read && thrown == "" && app.player != null); });
        Leave_(w, h); Add("what comes loose falls as the thing it is: what is hard hurts and breaks, what is soft lies down, what holds something stays", wrong.Count == 0, wrong.Count == 0 ? "in " + most + " pieces, at " + fast.ToString("0") + " m/s, " + (int)(life - who.life) + " of harm" : "WRONG: " + string.Join("; ", wrong));
    }

    // a large explosion among a great deal of it: what it costs over the same with none
    void Many_()
    {
        var (w, h) = (App.W, App.H); Before(31, "portal"); int most = 0; (double worst, double mean) Once(int many)
        {
            var (x, y) = Hollow_(); app.hunted = false; app.player.MoveTo(x - 230, y - 39); string[] hang = { "estalactita", "cristal-techo", "liana", "hilos" }, stand = { "estalagmita", "cristal-vivo", "seta", "geoda", "osamenta" }; for (int k = 0; k < many; k++) { bool up = k % 2 == 0; Placed(up ? hang[k / 2 % 4] : stand[k / 2 % 5], k, x - 180 + k * 360 / many, up ? y + 120 : y - 40, up); }
            for (int i = 0; i < 30; i++) app.Step(); for (int u = -160; u <= 160; u += 80) app.grid.Detonate(x + u, y + 135, 45, Mat.Air, 0, Mat.Air); app.grid.Detonate(x, y - 30, 90, Mat.Air, 0, Mat.Air); double worst = 0, all = 0; var c = new System.Diagnostics.Stopwatch(); GC.Collect(); for (int i = 0; i < 150; i++) { c.Restart(); app.Step(); double ms = c.Elapsed.TotalMilliseconds; worst = Math.Max(worst, ms); all += ms; most = Math.Max(most, app.bodies.list.Count); } return (worst, all / 150);
        }
        Once(60); var none = Once(0); var with = Once(60); var again = Once(60); double over = Math.Min(with.worst, again.worst) - none.worst; Leave_(w, h);
        Add("a large explosion among sixty decorations holds up nothing", over < 8 && most <= 90, "the worst step " + with.worst.ToString("0.0") + " and " + again.worst.ToString("0.0") + " ms, " + none.worst.ToString("0.0") + " with none; on average " + with.mean.ToString("0.0") + " and " + none.mean.ToString("0.0") + "; " + most + " objects at the most");
    }

    // each encounter: what it names there is, there are some all over, and what it says is there. And those that are shut, are
    void Encountered()
    {
        var wrong = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); } var (w, h) = (App.W, App.H);
        foreach (var e in Map.Encounters) foreach (var b in e.bits) foreach (var of in b.of) Is(e.id + ": there is no " + of, b.does switch { Map.Does.Rests or Map.Does.Hangs or Map.Does.Chest => Decor.Many(of) > 0 && (b.looks == null || b.looks.All(l => l < Decor.Many(of))), Map.Does.Lamp => Prop.Any(of) is { Lamp: true }, Map.Does.Thing => Prop.Any(of) != null, Map.Does.Walks or Map.Does.Flies => ActorType.Of(of) != null, _ => of == "" }); foreach (var g in Map.Glows) Is("there is no light " + g.kind, g.lamp ? Prop.Any(g.kind) is { Lamp: true } : Decor.Many(g.kind) > 0);
        var kinds = new HashSet<string>(); int least = 999, all = 0; const int Many = 10; var maps = new Map[Many]; System.Threading.Tasks.Parallel.For(0, Many, k => maps[k] = new Map(900 + k)); foreach (var m in maps)
        {
            var own = m.sites.Where(s => s.meets != null).ToList(); int n = own.Count + m.meets.Count; least = Math.Min(least, n); all += n; foreach (var s in own) kinds.Add(s.kind); foreach (var o in m.meets) kinds.Add(Map.Encounters[o.kind].id); var where = own.Select(s => ((s.x0 + s.x1) / 2, s.y0)).Concat(m.meets.Select(o => (o.x, o.y))).ToList(); var third = new int[3]; var fourth = new int[4]; foreach (var (x, y) in where) { third[Math.Clamp(x * 3 / Map.W, 0, 2)]++; fourth[Math.Clamp(y * 4 / Map.Surface, 0, 3)]++; } Is("seed " + m.seed + ": " + n + ", along " + string.Join(" ", third) + ", down " + string.Join(" ", fourth), n >= 36 && third.Min() >= 6 && fourth.Min() >= 4);
            // what is shut has no way in
            foreach (var s in own) if (s.meets.shut) { int x = (int)((s.a + s.b) / 2), y = (int)s.mid + 2; var seen = new HashSet<int> { y * Map.W + x }; var open = new Queue<int>(seen); bool got = false; while (open.Count > 0 && !got) { int i = open.Dequeue(); if (i % Map.W < s.x0 || i % Map.W > s.x1 || i / Map.W < s.y0 || i / Map.W > s.y1) got = true; foreach (int j in new[] { i + 1, i - 1, i + Map.W, i - Map.W }) if (m.at[j] == 0 && seen.Add(j)) open.Enqueue(j); } Is("seed " + m.seed + ": " + s.kind + " is open", !got && seen.Count > 60); }
        }
        Is("never one of " + string.Join(", ", Map.Encounters.Where(e => !kinds.Contains(e.id)).Select(e => e.id)), kinds.Count == Map.Encounters.Length);
        // in the game, one of each: with most of what it says
        var told = new List<string>(); foreach (var e in Map.Encounters)
        {
            (int x, int y, int half) at = default; for (int seed = 41; seed < 47 && at.half == 0; seed++) { if (app.level == null || app.level.map.seed != seed) { app.seed = seed; app.floor = 1; app.plan = app.LevelOne; app.Reset(); app.immortal = app.endless = true; app.hunted = false; } var m = app.level.map; if (e.open) { var o = m.meets.Find(q => Map.Encounters[q.kind] == e); if (o.wide > 0) at = (o.x, o.y, o.wide / 2); } else if (m.sites.Find(s => s.kind == e.id) is Map.Site s) at = ((int)(s.a + s.b) / 2, (int)s.mid, (int)(s.b - s.a) / 2); } if (at.half == 0) { Is("none to see of " + e.id, false); continue; }
            app.Go(at.x * Map.Point, at.y * Map.Point); int cx = at.x * Map.Point - app.level.zx * Cells.Zone, cy = at.y * Map.Point - app.level.zy * Cells.Zone, by = at.half * Map.Point + 130; bool In(float x, float y) => Math.Abs(x - cx) < by && y > cy - 320 && y < cy + 220; int things = app.decos.Count(d => In(d.x - app.level.zx * Cells.Zone, d.y - app.level.zy * Cells.Zone)) + app.bodies.list.Count(b => In(b.x0, b.y0)), folk = app.actors.list.Count(a => In(a.x, a.y)), wants = e.bits.Where(b => b.chance == 1 && b.least > 0 && b.does is not (Map.Does.Fill or Map.Does.Beam)).Sum(b => b.does is Map.Does.Walks or Map.Does.Flies ? 0 : b.least);
            told.Add(e.id + " " + things + "+" + folk); Is(e.id + " (map " + app.level.map.seed + "): " + things + " things of " + wants, things >= wants - 1); Is(e.id + ": nobody there", folk > 0 || !e.bits.Any(b => b.does is Map.Does.Walks or Map.Does.Flies && b.chance == 1 && b.least > 0));
            if (e.id == "bolsa de gas") { app.player.MoveTo(cx + by + 60, cy + 30); app.zoned = true; int gas = app.grid.Count(Mat.Fumes); for (int i = 0; i < 400; i++) app.Step(); int left = app.grid.Count(Mat.Fumes); Is("of " + gas + " cells of gas " + left + " are left", gas > 3000 && left > gas * .9f); app.zoned = false; }
        }
        Leave_(w, h); Add("encounters all over, of " + Map.Encounters.Length + " kinds, each with what it says", wrong.Count == 0, wrong.Count == 0 ? "at least " + least + " to a map, " + all / Many + " on average; things and creatures: " + string.Join(", ", told) : "WRONG: " + wrong.Count + ": " + string.Join("; ", wrong.Take(10)));
    }

    void Stirred()
    {
        var wrong = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); } var (w, h) = (App.W, App.H); Before(31, "portal"); var (x, y) = Hollow_(); for (int v = -80; v < -40; v++) for (int u = -200; u < 200; u++) app.grid.Set(x + u, y + v, Mat.Rock); var d = Placed("obelisco", 0, x, y - 40, false); app.hunted = true; app.immortal = false; app.player.MoveTo(x - 120, y - 39); for (int i = 0; i < 60; i++) app.Step(); int stone = app.grid.Count(Mat.Rock), life = app.player.Health; Is("it stirs by itself", !d.spent && life > 0);
        app.player.MoveTo(x - 4, y - 39); for (int i = 0; i < 8; i++) app.Step(); int hurt = life - app.player.Health; app.immortal = true; for (int i = 0; i < 60; i++) app.Step(); int turned = stone - app.grid.Count(Mat.Rock); Is("it hurts him " + hurt, hurt is >= 10 and < 40); Is(turned + " cells turn", turned > 1500); int then = app.grid.Count(Mat.Rock); app.player.MoveTo(x - 120, y - 39); for (int i = 0; i < 40; i++) app.Step(); app.player.MoveTo(x - 4, y - 39); for (int i = 0; i < 60; i++) app.Step(); Is("twice", Math.Abs(app.grid.Count(Mat.Rock) - then) < 200);
        app.immortal = true; Leave_(w, h); Add("the obelisk hurts who touches it, once, and turns the stone about it into something else", wrong.Count == 0, wrong.Count == 0 ? hurt + " of harm, " + turned + " cells" : "WRONG: " + string.Join("; ", wrong));
    }

    // islands of light and dark between: how many of the windows along the caves have one at the least, and how many have a great deal
    void Lit_()
    {
        const int Many = 8; var maps = new Map[Many]; System.Threading.Tasks.Parallel.For(0, Many, k => maps[k] = new Map(700 + k)); int lit = 0, dark = 0, full = 0, all = 0; var fourth = new int[4]; foreach (var m in maps) { foreach (var g in m.glows) fourth[Math.Clamp(g.y * 4 / Map.Surface, 0, 3)]++; for (int y = 20; y + 60 < Map.Surface - 10; y += 60) for (int x = 20; x + 106 < Map.W - 14; x += 106) { int open = 0; for (int v = 0; v < 60; v += 3) for (int u = 0; u < 106; u += 3) if (m.at[(y + v) * Map.W + x + u] == 0) open++; if (open < 140) continue; int n = m.glows.Count(g => g.x >= x && g.x < x + 106 && g.y >= y && g.y < y + 60); all++; if (n == 0) dark++; else lit++; if (n > 3) full++; } }
        float share = lit / (float)all; Add("most of the caves have a light in sight, and some none", share is > .55f and < .95f && full < all / 20 && fourth.Min() > fourth.Max() / 3, (100 * share).ToString("0") + "% of " + all + " windows, " + full + " with more than three; down " + string.Join(" ", fourth) + " in " + Many + " maps");
    }
}
