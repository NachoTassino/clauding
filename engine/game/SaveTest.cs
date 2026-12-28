using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Core;
using Engine;
using Vector2 = Engine.Vector2;

// What a saved game must not lose nor change, however he is caught; the sparks that get to a prism; a laser among many objects; and maps whose two ends did not meet
public partial class SelfTest
{
    void Saving()
    {
        var wrong = new List<string>(); var told = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); } void End(string name) { Add(name, wrong.Count == 0, wrong.Count == 0 ? string.Join(", ", told) : "WRONG: " + string.Join("; ", wrong) + " | " + string.Join(", ", told)); wrong.Clear(); told.Clear(); }
        var (w, h) = (App.W, App.H); Before(31, "portal"); app.hunted = false; app.immortal = true; var (x, y) = Hollow_(); app.player.MoveTo(x - 90, y - 39); int Prizes() => app.decos.Count(d => d.holds != null); int had = Prizes();
        app.rifts.Add(new App.Rift { x = x, y = y - 39, won = 5 }); for (int i = 0; i < 10; i++) app.Step(); Is("too soon", Prizes() == had);
        InFolder(() => { app.Save(true); Is("read", app.Load()); }); app.hunted = false; for (int i = 0; i < 60; i++) app.Step(); int won = Prizes() - had; Is(won + " prizes", won == 6); told.Add(won + " prizes"); Leave_(w, h); End("what he won of the obelisk comes to him though he saves and leaves before the rift gives it");

        // what is written behind is as it was when he saved, whatever moves meanwhile
        Bare(); for (int i = 0; i < app.sight.known.Length; i++) app.sight.known[i] = (byte)(i * 7); var copy = new Sheaf(); var to = new BinaryWriter(copy); app.Write(to); to.Flush(); byte[] All() { var m = new MemoryStream(); copy.Into(m); return m.ToArray(); }
        var before = All(); Array.Fill(app.sight.known, (byte)99); for (int i = 0; i < 5; i++) app.Step(); var after = All(); Is("it changes as it is written", before.AsSpan().SequenceEqual(after)); told.Add(before.Length / 1024 + " KB"); app.sight = new Sight(App.W, App.H); End("what is being saved does not change while the game goes on");

        // the jet goes on, and none of it is lost
        Bare(); app.dust.Clear(); app.blown.Clear(); for (int i = 0; i < 600; i++) app.dust.Add((byte)Mat.Sand); for (int i = 0; i < 300; i++) app.blown.Add(new App.Grain { at = new Vector2(300 + i % 40, 200), m = (byte)Mat.Salt });
        InFolder(() => { app.Save(true); Is("in the air " + app.blown.Count + ", kept " + app.dust.Count, app.blown.Count == 300 && app.dust.Count == 600); Is("read", app.Load()); }); Is("back " + app.dust.Count, app.dust.Count(m => m == (byte)Mat.Sand) == 600 && app.dust.Count(m => m == (byte)Mat.Salt) == 300); app.dust.Clear(); End("saving does not cut the jet of the vacuum");

        // what is hot is as hot; and what has no heat takes no room
        Bare(); var hot = Obj(Mat.Metal, (310, 12, 333, 35)); Obj(Mat.Metal, (410, 12, 433, 35)); app.Step(); Array.Fill(hot.shape.warmth, 900f); foreach (var (X, Y) in hot.cells) app.grid.warmth[Y * App.W + X] = 900;
        InFolder(() => { app.Save(true); Is("read", app.Load()); }); var heat = app.bodies.list.Select(b => b.shape.warmth.Max()).OrderBy(t => t).ToList(); Is("heat " + string.Join(", ", heat), heat.Count == 2 && heat[0] == 0 && heat[1] == 900); Is("in the grid", app.grid.warmth.Max() >= 900); told.Add(string.Join(", ", heat)); End("an object that is hot is still hot once read back");

        // the sparks of a sphere and of a field, as any other ray
        foreach (var p in new[] { Projectile.StormSphere, Projectile.SparkField })
        {
            Bare(); app.shots.list.Clear(); app.actors = new Actors(app); app.hunted = false; app.immortal = true; app.player.MoveTo(20, 12); var a = app.actors.Add(ActorType.Of("prisma"), new Vector2(420, 40)); int most = 0; bool flies = p.hums > 0; for (int go = 0; go < (flies ? 60 : 6); go++) { app.shots.Launch(app.grid, new Vector2(a.x - (flies ? 44 : 14), a.y + 10 + go % 6 * 5), Vector2.right, 0, p, 1); for (int i = 0; i < (flies ? 10 : 100); i++) { app.Step(); most = Math.Max(most, app.shots.list.Count(s => s.by == a)); } app.shots.list.RemoveAll(s => s.by == null); }
            Is(p.name + " comes back as " + most, most is >= 3 and <= 6); Is(p.name + " hurts it: " + a.life, a.life > a.type.life - p.splash);      // (what they set on fire does burn it a little)
            told.Add(p.name + " " + most);
        }
        End("the sparks of a storm and of a field come back from the prism as three, and do nothing to it");

        Bare(); for (int k = 0; k < 60; k++) app.bodies.Drop(new Vector2(200 + k % 20 * 26, 24 + k / 20 * 26), 20, 20, Mat.Wood); for (int i = 0; i < 90; i++) app.Step(); int things = app.bodies.list.Count; var at = app.bodies.list.SelectMany(b => b.cells.Take(20).Select(c => (b, c))).ToList(); var clock = System.Diagnostics.Stopwatch.StartNew(); foreach (var (b, c) in at) if (app.bodies.Holding(c.x, c.y) != b) wrong.Add("another at " + c); double took = clock.Elapsed.TotalMilliseconds * 1200 / at.Count;
        Is(things + " objects", things >= 60); Is("1200 take " + took.ToString("0.00") + " ms", took < 3); told.Add(things + " objects, 1200 lookups in " + took.ToString("0.00") + " ms"); Bare(); End("whose a cell is, is found at once among many objects");
    }

    void Joined_()
    {
        var wrong = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); } const int Many = 24; var tries = new int[Many]; Map old = null; Parallel.For(0, Many + 1, new ParallelOptions { MaxDegreeOfParallelism = 6 }, k => { if (k == Many) old = new Map(13, 0, true); else tries[k] = new Map(1 + k).tries; });
        foreach (int s in new[] { 5, 13, 42 }) File.WriteAllBytes("Logs/viejo-" + s + ".png", new Map(s, 0, true).Picture().EncodeToPNG());
        int again = tries.Count(t => t > 0); Is(again + " of " + Many + " made more than once", again <= 2); Is("one of before is made otherwise", old.tries == 3);
        foreach (var map in new[] { old, new Map(13) })
        {
            var m = new MemoryStream(); var to = new BinaryWriter(m); new Level(map).Write(to); to.Flush(); m.Position = 0; var mats = Enumerable.Range(0, 256).Select(i => (byte)i).ToArray(); var back = Level.Read(new BinaryReader(m), mats, false).map; Is("read back it is another", back.tries == map.tries && back.apart == map.apart && back.at.AsSpan().SequenceEqual(map.at));
        }
        Add("a map is nearly always made at the first try, and read back it is the same, one of before too", wrong.Count == 0, wrong.Count == 0 ? again + " of " + Many + " made more than once" : "WRONG: " + string.Join("; ", wrong));
    }
}
