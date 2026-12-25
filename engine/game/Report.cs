using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Engine;

// What a tester sends when something goes wrong: one file on his desk with the picture of that moment, the room as it stands, what the game wrote down and what computer
// it is. Nothing is sent by itself, and his name in the paths is taken out
public static class Report
{
    static readonly double[] took = new double[600]; static int frames;       // the last ten seconds of play, more or less
    public static void Frame(float seconds) => took[frames++ % took.Length] = seconds * 1000;

    static string Clean(string s) { string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), user = Environment.UserName; if (home.Length > 3) s = s.Replace(home, "~", StringComparison.OrdinalIgnoreCase); return user.Length > 2 ? s.Replace("\\" + user + "\\", "\\~\\", StringComparison.OrdinalIgnoreCase).Replace("/" + user + "/", "/~/", StringComparison.OrdinalIgnoreCase) : s; }
    static string Processor { get { try { return Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\CentralProcessor\0", "ProcessorNameString", null)?.ToString().Trim() ?? "?"; } catch (Exception) { return "?"; } } }

    static string About(App app, string error)
    {
        var l = new List<string> { Game.Name + " " + Game.Version + " (" + Game.Build + ")", "fecha: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), "sistema: " + System.Runtime.InteropServices.RuntimeInformation.OSDescription, "procesador: " + Processor + ", " + Environment.ProcessorCount + " hilos", "memoria: " + GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / 1048576 + " MB", "dibuja con: " + Window.card, "ventana: " + Screen.width + " x " + Screen.height + (Options.now.full ? ", pantalla completa" : ""), "idioma: " + Lang.now };
        var t = took.Take(Math.Min(frames, took.Length)).OrderBy(v => v).ToArray(); if (t.Length > 0) l.Add("cuadros: " + t.Length + ", la mitad en menos de " + t[t.Length / 2].ToString("0.0") + " ms, uno de cada cien en mas de " + t[t.Length * 99 / 100].ToString("0.0") + " ms");
        try { if (app?.player != null) l.Add("jugador: " + app.player.Cx + ", " + app.player.Cy + "; objetos: " + app.bodies.list.Count + "; fondo: " + Backdrop.All[Backdrop.Chosen].name); } catch (Exception) { }
        if (error != null) l.Add("\r\nerror:\r\n" + error); return Clean(string.Join("\r\n", l)) + "\r\n";
    }

    // Where it was left; null when it could not be written. `error`: what stopped the game, if that is why. A piece that fails is left out, and the rest goes
    public static string Make(App app, Texture2D picture, string error = null, string where = null)
    {
        try
        {
            string desk = where ?? Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory); if (string.IsNullOrEmpty(desk) || !Directory.Exists(desk)) desk = Game.Folder;
            string to = Path.Combine(desk, Game.Name + " reporte " + DateTime.Now.ToString("yyyy-MM-dd HH.mm.ss") + ".zip");
            Directory.CreateDirectory(desk); using (var zip = new ZipArchive(File.Create(to), ZipArchiveMode.Create))
            {
                void Put(string name, Func<byte[]> of) { try { var b = of(); if (b == null) return; using var s = zip.CreateEntry(name, CompressionLevel.Fastest).Open(); s.Write(b); } catch (Exception e) { Program.Log("report without " + name + ": " + e.Message); } }
                byte[] Text(string s) => new System.Text.UTF8Encoding(true).GetBytes(s);
                byte[] Kept(string file) { string at = Path.Combine(Game.Folder, file); if (!File.Exists(at)) return null; using var s = new FileStream(at, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete); var m = new MemoryStream(); s.CopyTo(m); return m.ToArray(); }
                Put("datos.txt", () => Text(About(app, error)));
                if (picture != null) Put("captura.png", picture.EncodeToPNG);
                if (error == null && app?.grid != null) Put(App.Slot, () => { app.Finish(); var m = new MemoryStream(); using (var z = new GZipStream(m, CompressionLevel.Fastest, true)) { var w = new BinaryWriter(z); app.Write(w); w.Flush(); } return m.ToArray(); });
                else Put(App.Slot, () => Kept(App.Slot));                    // (stopped by an error, it is what was saved last)
                foreach (var file in new[] { "log.txt", "log.old.txt", "options.json" }) Put(file, () => { var b = Kept(file); return b == null ? null : Text(Clean(System.Text.Encoding.UTF8.GetString(b))); });
            }
            Program.Log("report: " + Path.GetFileName(to)); return to;
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Program.Log("no report: " + e.Message); return null; }
    }
    public static void Show(string file) { try { System.Diagnostics.Process.Start("explorer.exe", "/select,\"" + file + "\"")?.Dispose(); } catch (Exception) { } }
}
