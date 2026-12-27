using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Core;
using Engine;

// --try-input: the whole way of a player, from the title to going on with what was saved, by keys and mouse sent through the window's own queue
// with the window hidden; and what the game made of them, in the log. It wants a -data folder of its own
static class Trial
{
    public static readonly List<double> took = new List<double>(); static double began = -1, next; static int stage, water, bodies, shots; static float x0; static Deco ground; static Weapon fifth; static bool good = true, open;
    static void Key(uint code, bool down) { var e = new Sdl.Event { type = down ? Sdl.KeyDown : Sdl.KeyUp, scancode = code }; Sdl.SDL_PushEvent(ref e); }
    static void Tap(uint code) { Key(code, true); Key(code, false); }
    static void Mouse(uint type, Vector2 at, byte button = 0) { var e = new Sdl.Event { type = type, x = at.x, y = at.y }; if (type != Sdl.Motion) e.button = button; Sdl.SDL_PushEvent(ref e); }
    static void Click(Vector2 at) { Mouse(Sdl.Motion, at); Mouse(Sdl.ButtonDown, at, 1); Mouse(Sdl.ButtonUp, at, 1); }
    // a ledge of its own to stand on, with room over it, wherever that is
    static void Stand(App a, int x, int y) { for (int v = -4; v < 60; v++) for (int u = -30; u < 30; u++) a.grid.Set(x + u, y + v, v < 0 ? Mat.Rock : Mat.Air); a.player.MoveTo(x - 5, y); }
    static void Say(string what, bool right, string how) { good &= right; Program.Log((right ? "good  " : "WRONG ") + what + ": " + how); }
    static void Shot(string name) { if (Program.Said(Environment.GetCommandLineArgs(), "-pictures") is string to) File.WriteAllBytes(Path.Combine(to, name + ".png"), ScreenCapture.CaptureScreenshotAsTexture().EncodeToPNG()); }

    // each stage: how long after the one before, and what is looked at and done then
    static (double after, Action<App> does)[] Way => new (double, Action<App>)[]
    {
        (.6, a => { Options.now.language = "es"; Options.Apply(); Say("the title", a.front.page == Front.Page.Title, a.front.page.ToString()); Shot("titulo"); Click(a.front.Middle("Partida nueva")); }),
        (1.2, a => { Say("he can die in it", !a.immortal, "immortal " + a.immortal); a.immortal = true; Say("a level, and he where it begins", a.level != null && !a.front.Shows && Math.Abs(a.player.X + a.level.zx * 512 - a.level.map.start.x * 8) < 30, a.level == null ? "none" : "seed " + a.level.map.seed + ", window " + a.level.zx + "," + a.level.zy); Shot("nivel"); Tap(16); }),
        (.4, a => { Say("the map of it", a.mapped, a.mapped + ""); Shot("mapa"); Tap(16); var (px, py) = a.Portal; a.Go(px + a.level.zx * 512, py + a.level.zy * 512); a.player.MoveTo(a.Portal.x - 5, a.Portal.y); }),
        (.6, a => { Say("the portal", a.AtPortal, a.Portal + ""); Shot("portal"); x0 = a.level.map.seed; Tap(8); }),
        (1.4, a => { Say("through it, another level", a.level != null && a.level.map.seed != x0 && a.level.number == 2, a.level?.map.seed + ", number " + a.level?.number); }),
        // a fifth weapon: E asks which stays, all stands still, and the keys and the mouse do nothing else
        (.1, a => { a.held = 0; ground = new Deco { kind = "arma", x = (int)a.player.X + a.level.zx * 512 + 12, y = (int)a.player.Y + a.level.zy * 512, how = Deco.How.Rests, holds = fifth = new Weapon(WeaponType.All[7], new System.Random(1)) }; a.decos.Add(ground); }),
        (.4, a => { Shot("carta"); Say("its card", a.Finds() != null, a.Finds() + ""); Tap(8); }),
        (.4, a => { Say("E asks which stays", a.menu.swap == ground, "asked " + (a.menu.swap != null)); x0 = a.run.steps; Key(7, true); }),
        (.4, a => { Key(7, false); Mouse(Sdl.Motion, a.menu.Middle(3)); Say("all stands still", a.run.steps == x0, a.run.steps - x0 + " steps"); }), (.1, a => { Shot("cambio"); Tap(41); }),
        (.4, a => { Say("escape only closes it", a.menu.swap == null && !a.front.Shows && a.run.steps > x0 && ground.holds == fifth, a.front.page + ""); Tap(8); }), (.4, a => { Tap(8); }), (.4, a => { Say("and so does E", a.menu.swap == null && ground.holds == fifth, "asked " + (a.menu.swap != null)); Tap(8); }), (.4, a => Tap(31)),
        (.4, a => { Say("the number leaves that one, and does nothing else", a.menu.swap == null && a.arms[1] == fifth && ground.holds is Weapon && a.held == 0, "held " + a.held); Tap(8); }), (.4, a => { shots = 0; Click(a.menu.Middle(1)); }),
        (.4, a => { Say("and a click", a.menu.swap == null && ground.holds == fifth && shots == 0, shots + " shots"); a.decos.Remove(ground); Tap(41); }),
        (.3, a => { Click(a.front.Middle("Guardar y volver al título")); }),
        (1.6, a => { Say("saved, and at the title", a.front.page == Front.Page.Title && App.Saved, a.front.page + ""); Click(a.front.Middle("Continuar")); }),
        (1.2, a => { Say("the level goes on", a.level != null && a.level.number == 2 && !a.front.Shows, a.level?.map.seed + ""); Say("in it he shoots, and does not draw", a.armed && !a.Tools, "armed " + a.armed); a.immortal = a.player.Immortal = false; Tap(224); Tap(12); }),
        // he dies: what was saved goes at once, no key gets him up, and there is only another run
        (.2, a => { Say("the keys to try things do nothing", a.armed && !a.immortal, "armed " + a.armed + ", immortal " + a.immortal); a.player.MoveTo((int)a.player.X, (int)a.player.Y); a.player.Struck(99999, 0, 0); }),
        (.3, a => { Say("dead, and nothing is left of what was saved", a.player.Dead && !App.Saved, "dead " + a.player.Dead + ", saved " + App.Saved); Options.now.debug = true; Tap(6); Tap(10); }),
        (.3, a => { Say("no key gets him up", a.player.Dead && !a.front.Shows, "dead " + a.player.Dead); Options.now.debug = false; Say("it is not saved any more", a.Save(true) && !App.Saved, "saved " + App.Saved); }),
        (2.6, a => { Say("he is told", a.front.page == Front.Page.Over, a.front.page + ": " + string.Join(", ", a.run.Told(a.player))); Shot("muerte"); Click(a.front.Middle("Empezar otra partida")); }),
        (1.2, a => { Say("another run, from the first level", !a.front.Shows && !a.player.Dead && a.level?.number == 1 && a.run.kills == 0 && a.player.Health == 100 && !a.immortal, "level " + a.level?.number + ", health " + a.player.Health); Tap(41); }),
        (.3, a => { Click(a.front.Middle("Guardar y volver al título")); }),
        (1.6, a => { Click(a.front.Middle("Sala de pruebas")); }),
        (.4, a => { Say("asked before the saved one is lost", a.front.page == Front.Page.Sure, a.front.page + ""); Click(a.front.Middle("Sí, empezar de nuevo")); }),
        (.3, a => { Say("a new game", !a.front.Shows, a.front.page.ToString()); took.Clear(); x0 = a.player.X; Key(7, true); }),
        (1, a => { Key(7, false); Say("D walks", a.player.X > x0 + 20, (a.player.X - x0) + " cells"); x0 = a.player.Y; Key(44, true); }),
        (.5, a => { Key(44, false); Say("space flies", a.player.Y > x0 + 10, (a.player.Y - x0) + " cells up"); water = a.grid.Count(Mat.Water); Mouse(Sdl.Motion, Middle); Mouse(Sdl.ButtonDown, Middle, 1); }),
        (.5, a => { Mouse(Sdl.ButtonUp, Middle, 1); Say("the left button pours water", a.grid.Count(Mat.Water) > water + 100, (a.grid.Count(Mat.Water) - water) + " cells"); bodies = a.bodies.list.Count; Tap(5); }),
        (.2, a => { Say("B leaves a crate", a.bodies.list.Count == bodies + 1, bodies + " to " + a.bodies.list.Count); Shot("oscuridad"); int known = 0; foreach (byte k in a.sight.known) if (k > 100) known++; Say("the dark, and what he has explored", a.dark && known > 1250, known + " squares"); Tap(28); }),
        (.2, a => { Say("Y takes the dark away", !a.dark, "dark " + a.dark); Tap(28); }), (.2, a => { Say("and brings it back", a.dark, "dark " + a.dark); Stand(a, App.W / 2 + 330, App.H - 500); }),
        // far up and far down: he looks where the mouse is, and G takes him there
        (.7, a => { Mouse(Sdl.Motion, Centre + new Vector2(260, -160)); }), (.1, a => { var d = a.MouseCell() - new Vector2(a.player.X, a.player.Y); Say("the mouse, up among the islands", d.x > 60 && d.y > 40, "it points " + (int)d.x + ", " + (int)d.y + " cells from him"); Stand(a, App.W / 2 + 330, 300); }),
        (.7, a => { Mouse(Sdl.Motion, Centre + new Vector2(-260, 160)); }), (.1, a => { var d = a.MouseCell() - new Vector2(a.player.X, a.player.Y); Say("the mouse, down in the caves", d.x < -60 && d.y < -20, "it points " + (int)d.x + ", " + (int)d.y + " cells from him"); Mouse(Sdl.Motion, Middle + new Vector2(0, -120)); }),
        (.1, a => { x0 = a.MouseCell().y; Tap(10); }), (.25, a => { Say("G takes him to the mouse", Mathf.Abs(a.player.Y - x0) < 60, "to " + (int)a.player.Y + ", the mouse at " + (int)x0); Tap(43); }),
        (.3, a => { Say("tab opens the menu", a.menu.open && a.armed, "open " + a.menu.open); a.player.MoveTo(App.W / 2, 1509); Tap(43); Mouse(Sdl.Motion, Middle + new Vector2(200, 0)); Mouse(Sdl.ButtonDown, Middle + new Vector2(200, 0), 1); }),
        (.3, a => { Say("the button shoots", shots > 0, shots + " in the air"); Mouse(Sdl.ButtonUp, Middle, 1); }),
        (1, a => { int out_ = 0; for (int y = 0; y < App.H; y++) for (int x = App.W / 2 + 480; x < App.W / 2 + 1280; x++) if (a.sight.Known(x, y) > .4f) out_++; Say("the light of the next window is learnt from this one", out_ > 1000, out_ + " cells"); took.Sort(); Say("frames", took[took.Count / 2] < 10, took.Count + ", half under " + took[took.Count / 2].ToString("0.0") + " ms, one in a hundred over " + took[took.Count * 99 / 100].ToString("0.0")); water = a.grid.Count(Mat.Water); if (Card.on) { var (mean, far) = a.Apart(); Say("the card draws it as the processor does", mean < .6f && far < 5, mean.ToString("0.00") + " of 255 apart, " + far.ToString("0.0") + " in a thousand far"); } if (Card.on) { var (cells, points) = a.Stale(); Say("what is kept of the picture is as it would be painted anew", cells == 0 && points == 0, cells + " cells and " + points + " points of light are not"); } Say("the panel tells how it goes", Meter.rows.Count >= 7, string.Join(", ", Meter.rows.ConvertAll(r => r.what + " " + r.is_))); }),
        (.1, a => { Shot("juego"); Screen.SetResolution(900, 520, false); }), (.2, a => { Say("a smaller window", Screen.width == 900, Screen.width + " x " + Screen.height); Screen.SetResolution(1708, 968, false); }), (.2, a => { Say("and a larger one", Screen.width == 1708, Screen.width + " x " + Screen.height); Tap(41); }),
        (.3, a => { Say("escape stops it", a.front.page == Front.Page.Pause, a.front.page.ToString()); Shot("pausa"); Click(a.front.Middle("Reportar un problema")); }),
        (.6, a => { Say("a report", Reported(a, out string how), how); Shot("reporte"); Click(a.front.Middle("Opciones")); }),
        (.3, a => { Say("the options", a.front.page == Front.Page.Options, a.front.page.ToString()); Shot("opciones"); Click(a.front.Middle("Idioma")); }),
        (.3, a => { Say("another language", Lang.now != "es" && Lang.Of("Opciones") != "Opciones", Lang.now + ": " + Lang.Of("Opciones")); Lang.unsaid.Clear(); Click(a.front.Middle("Controles")); }),
        (.3, a => { Say("the keys", a.front.page == Front.Page.Options, a.front.page.ToString()); Click(a.front.Middle("Ir a la derecha")); }),
        (.3, a => { Tap(15); }),                                                                                       // L, which was a material's
        (.3, a => { Say("a key changed", Input.Place(KeyCode.D) == 15 && Input.Place(KeyCode.L) == 0, "to the right with " + Input.Name(KeyCode.D)); Shot("teclas"); Click(a.front.Middle("Debug")); }), (.2, a => { Shot("debug"); Click(a.front.Middle("Modo debug (F10)")); foreach (var s in App.Signs_) if (!Options.now.seen.Contains(s.id)) Options.now.seen.Add(s.id); }), (.2, a => Tap(41)), (.1, a => Tap(41)),
        (.3, a => { Say("back to the game", !a.front.Shows, a.front.page.ToString()); a.player.MoveTo(App.W / 2, 1509); x0 = a.player.X; Key(15, true); }),
        (.5, a => { Key(15, false); Shot("entranas"); Say("the debug mode shows all it can", Options.now.debug && App.Signs_.All(s => App.Showing(s.id)), App.Signs_.Length + " kinds"); Options.now.debug = false; Say("the new key walks", a.player.X > x0 + 10, (a.player.X - x0) + " cells" + ", at " + (int)a.player.X + "," + (int)a.player.Y + ", before him " + (a.Named(a.player.Cx + 12, a.player.Cy + 4) ?? "nothing") + ", down " + a.player.Down + ", front " + a.front.page); a.menu.open = true; open = true; }),
        // over all there is in the catalogue, a frame each, in the other language
        (.1 * 8 + 1.2, a => { Say("the catalogue in " + Lang.now, Lang.unsaid.Count == 0, Lang.unsaid.Count == 0 ? "all of it" : "not said: " + string.Join(", ", Lang.unsaid)); Shot("catalogo"); open = false; a.pointer = null; a.menu.open = false; var e = new Sdl.Event { type = Sdl.DeviceReset }; Sdl.SDL_PushEvent(ref e); e.type = Sdl.DeviceLost; Sdl.SDL_PushEvent(ref e); }),
        (.3, a => { Say("the card lost, and back", Window.era == 2, Window.card); Shot("despues"); a.grid.Set(850, 450, Mat.Crystal); Tap(41); }),
        (.3, a => { Click(a.front.Middle("Guardar y volver al título")); }),
        (.5, a => { Say("saved, at the title", a.front.page == Front.Page.Title && App.Saved, a.front.page.ToString()); a.Reset(); Click(a.front.Middle("Continuar")); }),
        (.5, a => { Say("it goes on", !a.front.Shows && a.grid.Count(Mat.Crystal) > 0 && a.bodies.list.Count > bodies - 20, a.bodies.list.Count + " objects"); Program.Log("sounds with no file: all but " + string.Join(", ", Sound.Known)); Directory.CreateDirectory(Path.Combine(Game.Folder, App.Slot + ".new")); Tap(41); }),
        (.3, a => { Click(a.front.Middle("Guardar y salir")); }),
        (.5, a => { Say("the disk refuses, and he is told", a.front.page == Front.Page.Pause && a.unsaved_, a.front.page.ToString()); Shot("sinlugar"); Directory.Delete(Path.Combine(Game.Folder, App.Slot + ".new")); Window.broken = true; Tap(41); }),
        (.6, a => { Say("the card gone for good, and the game goes on", !Card.on && !a.front.Shows && Window.card != "gpu", Window.card); Shot("sinplaca"); Application.Quit(good ? 0 : 1); }),
    };
    // the file that a tester sends: whole, with nothing of his in it, and the room in it can be read again
    static bool Reported(App a, out string how)
    {
        if (a.front.reported == null) { how = "none"; return false; } using var zip = System.IO.Compression.ZipFile.OpenRead(a.front.reported); how = string.Join(", ", System.Linq.Enumerable.Select(zip.Entries, e => e.Name + " " + e.Length)); string text; using (var r = new StreamReader(zip.GetEntry("datos.txt").Open())) text = r.ReadToEnd();
        using var z = new System.IO.Compression.GZipStream(zip.GetEntry(App.Slot).Open(), System.IO.Compression.CompressionMode.Decompress); var all = new MemoryStream(); z.CopyTo(all); foreach (var e in zip.Entries) if (e.Name.EndsWith(".txt")) using (var r = new StreamReader(e.Open())) if (r.ReadToEnd().Contains(Environment.UserName + "\\")) { how += "; HIS NAME in " + e.Name; return false; }
        return zip.GetEntry("captura.png")?.Length > 1000 && text.Contains("procesador") && text.Contains("cuadros") && all.Length > App.W * App.H;
    }
    static Vector2 Centre => new Vector2(Screen.width * .5f, Screen.height * .5f);
    static Vector2 Middle => new Vector2(Screen.width * .5f, Screen.height * .3f); static (double after, Action<App> does)[] way; static int thing;

    public static void Step(App app)
    {
        double now = Environment.TickCount64 / 1000.0; if (app.front == null) return; way ??= Way; if (began < 0) { began = now; next = now + way[0].after; }
        shots = Math.Max(shots, app.shots.Count); if (open) { var all = new List<Vector2>(); foreach (var (spot, _) in app.menu.Spots()) all.Add(app.menu.Middle(spot)); app.pointer = all[thing++ % all.Count]; }
        if (now < next || stage >= way.Length) return; way[stage++].does(app); if (stage < way.Length) next = Environment.TickCount64 / 1000.0 + way[stage].after;
    }
}
