using System;
using System.Collections.Generic;
using System.IO;
using Core;
using Engine;

// The checks of what a game to be sold needs besides being played: saving, languages, options, sound
public partial class SelfTest
{
    void Release() { Kept(); Spoiled(); Said(); Chosen(); Heard(); Reported(); }

    void InFolder(Action does) { string was = Game.Folder; Game.Folder = Path.Combine(Path.GetTempPath(), "corefall-test-" + Guid.NewGuid().ToString("N")); try { does(); } finally { if (Directory.Exists(Game.Folder)) Directory.Delete(Game.Folder, true); Game.Folder = was; } }

    // the whole room at work, saved and read back, is the same, and goes on
    void Kept() => InFolder(() =>
    {
        var plan = app.plan; app.plan = null; app.Reset(); var wrong = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); }
        var keg = app.bodies.list.Find(b => b.barrel != null); app.shots.Launch(app.grid, new Vector2(keg.physics.position.x * 10 - 20, keg.physics.position.y * 10), Vector2.right, 0, Projectile.Bolt, 1); app.player.MoveTo(300, 60); app.immortal = false; app.grid.Ignite(1215, 266);
        for (int i = 0; i < 90; i++) app.Step(1); app.arms[1].slots[0] = Projectile.Bomb; app.arms[1].energy = 12; app.arms[2] = null; app.pack.bag[3] = null; app.held = 1; app.grid.Detonate(900, 300, 30, Mat.Air, 0, Mat.Fire);
        byte[] All() { var m = new MemoryStream(); app.Write(new BinaryWriter(m)); return m.ToArray(); }
        var before = All(); var mats = (byte[])app.grid.mat.Clone(); int objects = app.bodies.list.Count; var barrel = app.bodies.list.Find(b => b.barrel != null && b.barrel.hurt)?.barrel; int life = barrel?.life ?? -1, health = app.player.Health; var where = (app.player.X, app.player.Y); float most = app.arms[1].most;
        app.Save(true); long size = new FileInfo(Path.Combine(Game.Folder, App.Slot)).Length;
        app.Reset(); app.Kit(); for (int i = 0; i < 5; i++) app.Step(); var clock = System.Diagnostics.Stopwatch.StartNew(); Is("read", app.Load()); double took = clock.Elapsed.TotalMilliseconds;
        int off = 0; for (int i = 0; i < mats.Length; i++) if (mats[i] != app.grid.mat[i]) off++;
        Is(off + " cells differ", off == 0); Is("objects " + app.bodies.list.Count + " of " + objects, app.bodies.list.Count == objects); Is("the barrel's life " + life, life > 0 && app.bodies.list.Exists(b => b.barrel != null && b.barrel.hurt && b.barrel.life == life && b.barrel.holes.Count > 0));
        Is("him", app.player.Health == health && (app.player.X, app.player.Y) == where && !app.immortal && His(app.grid, app.player) == Player.Wide * Player.Tall); Is("what he carries", app.held == 1 && app.arms[2] == null && app.arms[1].slots[0] == Projectile.Bomb && app.arms[1].energy == 12 && app.arms[1].most == most && app.pack.bag[3] == null && app.pack.items[0] == Item.Vacuum && app.pack.items[1] == Item.Rock);
        var again = All(); int differ = Math.Abs(again.Length - before.Length); for (int i = 0; i < Math.Min(again.Length, before.Length); i++) if (again[i] != before[i]) differ++;
        Is(differ + " of " + before.Length + " bytes differ, saved again", differ < 40);
        int blasts = 0; for (int i = 0; i < 120; i++) { app.Step(); blasts += app.grid.blasts.Count; } Is("the explosion on its way", blasts > 0);
        app.plan = plan; app.immortal = true; app.Kit(); app.Reset();
        Add("a game saved is the same when read", wrong.Count == 0, wrong.Count == 0 ? objects + " objects, a barrel leaking at " + life + ", fire and an explosion on its way; " + size / 1024 + " KB, read in " + took.ToString("0") + " ms" : "WRONG: " + string.Join(", ", wrong));
    });

    // cut short, or full of anything, it is not read: the one before it is, or the room is as new. It never stops the game
    void Spoiled() => InFolder(() =>
    {
        var wrong = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); } string at = Path.Combine(Game.Folder, App.Slot);
        Is("read with none", !app.Load()); app.grid.Set(400, 200, Mat.Crystal); app.Save(true); app.grid.Set(401, 200, Mat.Crystal); app.Save(true); var good = File.ReadAllBytes(at);
        File.WriteAllBytes(at, good.AsSpan(0, good.Length / 2).ToArray()); Is("cut short", app.Load() && app.grid.Get(400, 200) == Mat.Crystal && app.grid.Get(401, 200) != Mat.Crystal);
        var dice = new System.Random(4); for (int k = 0; k < 12; k++) { var bad = (byte[])good.Clone(); for (int i = 0; i < 40; i++) bad[dice.Next(bad.Length)] = (byte)dice.Next(256); File.WriteAllBytes(at, bad); app.Load(); app.Step(); }
        File.WriteAllBytes(at, new byte[10]); File.WriteAllBytes(at + ".bak", new byte[0]); Is("two spoiled", !app.Load() && app.bodies != null && app.player != null); app.Step(); app.Kit(); app.Reset();
        Add("a spoiled file does not stop the game", wrong.Count == 0, wrong.Count == 0 ? "cut short, the one before it is read; 12 with bytes changed, and none at all" : "WRONG: " + string.Join(", ", wrong));
    });

    // what is made when an error stops the game: with nothing of the room, as it may be what broke, but what was saved last; and never an error of its own
    void Reported()
    {
        string of = Path.Combine(Path.GetTempPath(), "corefall-report-" + System.Diagnostics.Process.GetCurrentProcess().Id); Directory.CreateDirectory(of); string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), made = global::Report.Make(null, null, "Exception: at " + home + "\\x.cs", of); bool good = false; string how = "none";
        if (made != null) using (var zip = System.IO.Compression.ZipFile.OpenRead(made)) { using var r = new StreamReader(zip.GetEntry("datos.txt").Open()); string text = r.ReadToEnd(); good = text.Contains("~\\x.cs") && !text.Contains(home) && text.Contains(Game.Version); how = text.Length + " letters, his folder told as ~ " + good; }
        Directory.Delete(of, true); Add("an error leaves a report, without his name", good, how);
    }

    // every name and every word about something is in every language
    void Said()
    {
        var wrong = new List<string>(); int n = 0;
        foreach (var language in Lang.All)
        {
            if (language == "es") continue; Lang.Choose(language); void Try(string s) { if (s != null) { n++; Lang.Of(s); } }
            for (int i = 1; i < Core.Material.All.Length; i++) if ((Mat)i != Mat.Actor) Try(Core.Material.All[i].name); foreach (var p in Prop.All) Try(p.name); foreach (var p in Part.All) { Try(p.name); Try(p.about); } foreach (var p in Perk.All) { Try(p.name); Try(p.about); if (p.cost != "") Try("Contra: " + p.cost); } foreach (var t in WeaponType.All) { Try(t.name); Try(t.about); if (t.cost != "") Try("Contra: " + t.cost); } foreach (var f in WeaponType.Families) { Try("Nivel 3  ·  " + f); Try(f + ": cada clic, la que sigue"); } Try("por nivel, del 1 al 8"); foreach (var s in Stain.All) { Try(s.name + "  84%"); Try(s.about); } foreach (var said in new[] { "En llamas  12%", "Electrocutado  90%", "Congelado  50%", "Arder te saca vida. El agua lo apaga", "Por un momento no podés moverte", "Te mató: el fuego", "Te mató: el veneno", "Moriste", "Empezar otra partida", "Volver al título", "Te mató: Acechador", "Te mató: una explosión", "Te mató: la radiación", "Te mató: la falta de aire", "Te mató: una caída", "Te mató: un golpe", "Te mató: el vacío", "Te mató: el peso de lo que te cayó encima", "Te mató: lava", "Nivel 2   ·   Tiempo 3:07", "Vencidos 12   ·   Oro 40", "Cápsula de curación", "E  Cápsula abandonada", "Cura todo y suma " + Pods.Whole + " de vida máxima", "Suma " + Pods.Better + " de vida máxima. No cura", "Como nuevo", "Traje reforzado", "Vida máxima +" + Pods.Whole + ", y la vida completa", "Vida máxima +" + Pods.Better + ". No cura", "Algo mira", "Ya no escucha", "E  Ofrendar 400 de oro", "Pide 800 de oro", "A cambio, otras tres mejoras" }) Try(said); Try("Módulo fijo: Perforante"); foreach (var i in Item.All) { Try(i.name); Try(i.about); } Try("clic derecho sobre algo: dejarlo en el piso"); Try("clic derecho sobre algo: borrarlo"); Try("Nivel 3");
            foreach (var (name, about, _) in Part.Sorts) { Try(name); Try(about); } foreach (var (_, says, needs) in Part.Traits) { Try(says); Try(needs); }
            var plan = app.plan; app.plan = null; app.Reset(); foreach (var (_, _, text) in app.signs) Try(text); for (int k = 0; k < 2; k++) { foreach (var b in app.bar.buttons) { Try(b.tip); Try(b.caption?.Invoke()); Try(b.about); Try(b.title); if (b.facts != null) foreach (var (what, is_) in b.facts()) { Try(what); Try(is_); } } foreach (var head in app.bar.Heads) Try(head); app.Arm(); } app.plan = app.Station; app.Reset(); foreach (var (_, _, text) in app.signs) Try(text); foreach (var word in new[] { "Del 1 al 0: dejarlo a mano", "No quedan ranuras libres en esa arma", "Mortal", "Jetpack limitado", "Te ignoran", "Cuevas vacías", "A oscuras", "Goma  ·  12", "clic: a la mochila     número del arma en mano: a esa arma     arrastrar: a su lugar     clic derecho sobre lo tuyo: sacarlo", "1 a 0 lo que está a mano   F1 a F8 categorías   Rueda pincel   SHIFT trazo recto", "Soldado   (Compañía, nivel 2)   vida 5 / 42" }) Try(word); app.plan = plan; app.Reset();
            foreach (var word in Lang.unsaid) wrong.Add(language + ": " + word);
        }
        Lang.Choose("en"); bool whole = Lang.Of("Barril explosivo de metal  (objeto)   vida 87%") == "Explosive barrel of metal  (object)   health 87%" && Lang.Of("ARENA") == "SAND" && Lang.Of("Arena") == "Sand" && Lang.Of("Saltarín") == "Saltarín"; Lang.Choose("es");
        Add("all is said in every language", wrong.Count == 0 && whole && n > 250, n + " phrases" + (whole ? "" : "; WRONG with a number between") + (wrong.Count > 0 ? "; WRONG, not said: " + string.Join(", ", wrong) : ""));
    }

    void Chosen() => InFolder(() =>
    {
        var was = Options.now; Options.Load(); Options.now.all = .35f; Options.now.keys["A"] = 80; Options.Keep(); Options.Load(); bool kept = Options.now.all == .35f && Input.Place(KeyCode.A) == 80 && Input.Place(KeyCode.LeftArrow) == 0;
        File.WriteAllText(Path.Combine(Game.Folder, "options.json"), "{ \"all\": 7, \"keys\": { \"Nothing\": 9, \"D\": 99999 }, \"language\": \"xx\" }"); Options.Load(); bool odd = Options.now.all == 1 && Input.changed.Count == 0;
        File.WriteAllText(Path.Combine(Game.Folder, "options.json"), "{ nonsense"); Options.Load(); bool spoiled = Options.now.all == .8f; Options.now = was; Input.changed.Clear(); Lang.Choose("es");
        Add("the options are kept, and a bad file does no harm", kept && odd && spoiled, "kept " + kept + ", out of bounds " + odd + ", spoiled " + spoiled);
    });

    void Heard() => InFolder(() =>
    {
        Directory.CreateDirectory(Game.Folder); void Wav(string name, int rate, int frames)
        {
            using var w = new BinaryWriter(File.Create(Path.Combine(Game.Folder, name + ".wav"))); w.Write("RIFF".ToCharArray()); w.Write(36 + frames * 2); w.Write("WAVEfmt ".ToCharArray()); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16); w.Write("data".ToCharArray()); w.Write(frames * 2);
            for (int i = 0; i < frames; i++) w.Write((short)(12000 * Mathf.Sin(i * 440f * 2 * Mathf.PI / rate)));
        }
        Wav("tiro_1", 22050, 2205); Wav("tiro_2", 44100, 4410); Wav("motor", 48000, 4800); File.WriteAllText(Path.Combine(Game.Folder, "roto.wav"), "no"); Sound.Load(Game.Folder); var buffer = new float[4096]; var wrong = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); }
        (float l, float r) Loud() { Sound.Mix(buffer); float l = 0, r = 0; for (int i = 0; i < buffer.Length; i += 2) { l = Mathf.Max(l, Mathf.Abs(buffer[i])); r = Mathf.Max(r, Mathf.Abs(buffer[i + 1])); } return (l, r); }
        Is("silence", Loud() == (0, 0)); Sound.Play("nada"); Is("one there is no file for", Sound.Playing == 0); Time.frameCount += 10; Sound.Play("tiro", 1, -1); var a = Loud(); Is("at the left " + a, a.l > .2f && a.r < .01f); for (int i = 0; i < 6; i++) Loud(); Is("it ends", Sound.Playing == 0);
        for (int i = 0; i < 8; i++) { Sound.Loop("motor"); Sound.Turn(); Loud(); } Is("it goes on", Loud().l > .2f); Sound.Turn(); for (int i = 0; i < 8; i++) Loud(); Is("it stops", Sound.Playing == 0);
        for (int i = 0; i < 200; i++) { Time.frameCount += 10; Sound.Play("tiro"); } var many = Loud(); Is("many at once " + Sound.Playing + ", " + many, Sound.Playing <= 40 && many.l <= 1 && many.l > .8f); float all = Options.now.all; Options.now.all = 0; Is("volume at nothing", Loud() == (0, 0)); Options.now.all = all;
        Sound.Load(Path.Combine(Game.Folder, "none")); for (int i = 0; i < 12; i++) Loud();
        Add("sounds play, at their side, go on and stop", wrong.Count == 0, wrong.Count == 0 ? "two of one name, a loop, 200 at once, a spoiled file" : "WRONG: " + string.Join(", ", wrong));
    });
}
