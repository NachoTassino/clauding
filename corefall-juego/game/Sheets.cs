using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using Core;
using Module = Core.Module;

/// How the game is made today, told short, to be read instead of the code: fichas/<subject>.md. Written from the tables themselves by `Corefall.exe --sheets fichas`, from the folder of the project,
/// so they say what there is; the self-test ("Sheets") fails when they are old. What cannot be told from a table is in fichas/notas.md, and each `file#words` there must be found in that file
public static class Sheets
{
    static readonly CultureInfo C = CultureInfo.InvariantCulture;
    static readonly Dictionary<string, object> Usual = new Dictionary<string, object> { ["alight"] = 25, ["lasts"] = (byte)10, ["stands"] = 1f, ["ease"] = 1f, ["melting"] = 1, ["fizzes"] = Mat.Fumes };      // of a material: what most have

    public static int Make(string folder) { foreach (var (name, text) in All()) File.WriteAllText(Path.Combine(folder, name), text); return 0; }
    // Those that are not as they should be. By the command itself, apart: what comes of a rare contact is not the same after the rest of a self-test
    public static List<string> Old(string folder)
    {
        string now = Path.Combine(Path.GetTempPath(), "corefall-fichas-" + Environment.ProcessId); Directory.CreateDirectory(now); using (var run = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Environment.ProcessPath, new[] { "-batchmode", "--sheets", now }) { UseShellExecute = false, CreateNoWindow = true })) { run.WaitForExit(); if (run.ExitCode != 0) return new List<string> { "it does not write them: see notas.md" }; }
        string Text(string of) => File.Exists(of) ? File.ReadAllText(of).Replace("\r", "") : null; var old = Directory.GetFiles(now).Select(Path.GetFileName).Where(n => Text(Path.Combine(now, n)) != Text(Path.Combine(folder, n))).ToList(); Directory.Delete(now, true); return old;
    }

    static List<(string name, string text)> All()
    {
        var all = new List<(string, string)>(); void Add(string name, string title, string says, Action<StringBuilder> rest)
        { var o = new StringBuilder("# " + title + "\n\n<!-- Lo escribe el juego: Corefall.exe --sheets fichas. Lo que está escrito a mano se cambia en notas.md -->\n\n" + Notes(name) + "\n"); rest(o); all.Add((name + ".md", o.ToString())); }
        Add("proyectiles", "Proyectiles", "", Projectiles); Add("modulos", "Módulos", "", Modules); Add("enemigos", "Enemigos", "", Enemies); Add("mapas", "Mapas", "", Maps); Add("jugador", "Jugador", "", Him);
        var meets = Meets(); Add("liquidos", "Líquidos", "", o => Matter(o, meets, Kind.Liquid)); Add("terrenos", "Terrenos y polvos", "", o => Matter(o, meets, Kind.Static, Kind.Powder)); Add("gases", "Gases y energías", "", o => Matter(o, meets, Kind.Gas, Kind.Energy));
        return all;
    }

    // ---- what is written by hand
    static string Notes(string subject)
    {
        string all = File.ReadAllText("fichas/notas.md").Replace("\r", ""); int a = all.IndexOf("\n# " + subject + "\n"); if (a < 0) throw new InvalidDataException("notas.md says nothing of " + subject); a = all.IndexOf('\n', a + 1) + 1; int b = all.IndexOf("\n# ", a); string text = all.Substring(a, (b < 0 ? all.Length : b) - a).Trim() + "\n";
        foreach (Match m in Regex.Matches(text, "`([\\w/.]+\\.cs)#([^`]+)`")) if (!File.Exists(m.Groups[1].Value) || !File.ReadAllText(m.Groups[1].Value).Contains(m.Groups[2].Value)) throw new InvalidDataException("notas.md, " + subject + ": there is no " + m.Value);
        return text;
    }

    // ---- what is read from the code: its own words about its fields and its numbers
    static void Fields(StringBuilder o, string file, string from, string to)
    {
        o.Append("\n## Qué es cada campo (de `" + file + "`)\n\n```\n"); bool within = false; foreach (string line in File.ReadAllLines(file))
        { if (!within) within = line.Contains(from); else if (line.Contains(to)) break; else if (Regex.IsMatch(line, "^\\s+public (?!static|\\w+\\()[^(]*;.*//")) o.Append(line.Trim()).Append('\n'); else if (Regex.IsMatch(line, "^\\s+// ")) o.Append(line.Trim()).Append('\n'); }
        o.Append("```\n");
    }
    static void Numbers(StringBuilder o, params string[] files)
    {
        o.Append("\n## Números\n\n"); foreach (string file in files) { o.Append("`" + file + "`\n\n"); foreach (string line in File.ReadAllLines(file)) foreach (Match m in Regex.Matches(line, "\\bconst (int|float|double) ([^;]+);")) { int c = line.IndexOf(" // ", m.Index); o.Append("- `" + m.Groups[2].Value + "`" + (c > 0 && line.IndexOf("const ", m.Index + 6) < 0 ? " " + line.Substring(c + 4).Trim() : "") + "\n"); } o.Append('\n'); }
    }

    // ---- a row, by what in it is not as in an empty one
    static string Say(object v)
    {
        switch (v)
        {
            case null: return "nada"; case bool b: return b ? "sí" : "no"; case float f: return f.ToString("0.####", C); case double d: return d.ToString("0.####", C); case string s: return s; case Enum e: return e.ToString(); case Material m: return m.name;
            case IFormattable n when v.GetType().IsPrimitive: return n.ToString(null, C); case System.Runtime.CompilerServices.ITuple t: return "(" + string.Join(" ", Enumerable.Range(0, t.Length).Select(i => Say(t[i]))) + ")"; case IEnumerable many: return string.Join(" ", many.Cast<object>().Select(Say));
            default: return "{" + Row(v, v.GetType().GetConstructor(Type.EmptyTypes) == null && !v.GetType().IsValueType ? null : Activator.CreateInstance(v.GetType())) + "}";
        }
    }
    static readonly HashSet<string> Left = new HashSet<string> { "name", "about", "colour", "color", "hue", "icon", "sort", "grain", "id", "light", "kind" };
    static string Row(object it, object blank, params string[] also)
    {
        var said = new List<string>(); foreach (var f in it.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
        {
            if (Left.Contains(f.Name) || it is Projectile && f.Name == "of") continue; var v = f.GetValue(it); var was = blank == null ? null : f.GetValue(blank); if (Equals(v, was) && !also.Contains(f.Name) || v is Array { Length: 0 } || it is Material && Usual.TryGetValue(f.Name, out var usual) && Equals(v, usual)) continue;
            // by the second, as they were thought
            if (it is Projectile && f.Name is "slowest" or "fastest") v = MathF.Round((float)v * 60); else if (it is Projectile or Module && f.Name == "falls") v = MathF.Round((float)v * 3600);
            said.Add(v is true ? f.Name : f.Name + " " + (v is uint u ? "#" + u.ToString("x6") : Say(v)));
        }
        return string.Join(", ", said);
    }
    static Dictionary<object, string> Named(Type of) { var o = new Dictionary<object, string>(); foreach (var f in of.GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)) if (f.GetValue(null) is object p) o[p] = f.Name; return o; }

    static void Projectiles(StringBuilder o)
    {
        Fields(o, "game/Sim/Weapons.cs", "class Projectile : Part", "public enum Look"); var names = Named(typeof(Projectile)); var plain = Projectile.All.Where(p => p.of == null).ToList(); var blank = new Projectile();
        o.Append("\nEn total " + Projectile.All.Length + ": " + plain.Count + " propios y " + (Projectile.All.Length - plain.Count) + " que son uno de esos con gatillo o temporizador.\n");
        foreach (var kind in plain.GroupBy(p => p.sort).OrderBy(g => g.Key)) { o.Append("\n## " + Part.Sorts[(int)kind.Key].name + " (" + kind.Count() + ")\n\n"); foreach (var p in kind) { var carried = Projectile.All.Where(q => q.of == p).ToList(); o.Append("- **" + p.name + "** `" + names[p] + "` " + p.about + ". " + Row(p, blank) + ". [" + p.Traits + "]" + (carried.Count == 0 ? "" : " +" + string.Join("+", carried.Select(q => q.timer > 0 ? "temporizador" : "gatillo"))) + "\n"); } }
    }

    static void Modules(StringBuilder o)
    {
        Fields(o, "game/Sim/Weapons.cs", "record struct Twist", "operator +"); Fields(o, "game/Sim/Weapons.cs", "class Boost : Part", "public void Add("); Fields(o, "game/Sim/Weapons.cs", "class Module : Boost", "public Trait Needs"); var names = Named(typeof(Module)); var blank = new Module();
        foreach (var kind in Module.All.GroupBy(m => m.sort).OrderBy(g => g.Key))
        {
            o.Append("\n## " + Part.Sorts[(int)kind.Key].name + " (" + kind.Count() + "): " + Part.Sorts[(int)kind.Key].about + "\n\n"); foreach (var m in kind)
            { var other = Module.Pairs.Where(p => p.one == m || p.other == m).Select(p => p.one == m ? p.other.name : p.one.name); o.Append("- **" + m.name + "** `" + names[m] + "` " + m.about + ". " + Row(m, blank) + (m.Needs == Trait.None ? "" : ". [" + m.Needs + "]") + (other.Any() ? ". Opuesto: " + string.Join(", ", other) : "") + "\n"); }
        }
    }

    static void Enemies(StringBuilder o)
    {
        Fields(o, "game/ActorTypes.cs", "class ActorType", "public bool Fires"); var blank = new ActorType();
        foreach (var level in ActorType.All.GroupBy(t => t.level).OrderBy(g => g.Key))
        {
            o.Append("\n## Nivel " + level.Key + " (" + level.Count() + ")\n\n"); foreach (var t in level)
            { var where = Map.Kinds.Where(h => h.of.Any(w => w.who == t.id)).Select(h => h.id).ToList(); o.Append("- **" + t.name + "** `" + t.id + "` " + t.about + ". " + Row(t, blank, "side", "gait").Replace("level " + t.level + ", ", "") + (where.Count > 0 ? ". Grupos: " + string.Join(", ", where) : ". En ningún grupo de las cuevas") + "\n"); }
        }
    }

    static void Maps(StringBuilder o)
    {
        object Table(string name) => typeof(Map).GetField(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).GetValue(null);
        void Rows(string title, IEnumerable rows, Func<object, string> head) { o.Append("\n## " + title + "\n\n"); foreach (var r in rows) o.Append("- **" + head(r) + "** " + (r is System.Runtime.CompilerServices.ITuple ? Say(r) : Row(r, Activator.CreateInstance(r.GetType()))) + "\n"); }
        string Kind_(object r) => (string)r.GetType().GetField("kind").GetValue(r);
        Rows("Estructuras: `Map.Rules` (least: mínimo; more: chance de cada una de más; from, to: profundidad, 0 arriba y 1 abajo; w, h: medio tamaño, en puntos)", (IEnumerable)Table("Rules"), Kind_);
        Rows("Mega-estructuras: `Map.Large` (clase, medio ancho, alto, cuántas a lo largo, desde, hasta)", (IEnumerable)Table("Large"), r => (string)((System.Runtime.CompilerServices.ITuple)r)[0]);
        Rows("Encuentros: `Map.Encounters` (cada pieza de bits: qué hace, cualquiera de of, entre qué partes del lugar de -1 a 1; sin does, apoyada en el piso)", Map.Encounters, r => ((Map.Encounter)r).id); Rows("Grupos de criaturas: `Map.Kinds` (of: quién, de cuántos a cuántos)", Map.Kinds, r => ((Map.Herd)r).id);
        Rows("Decoración: `Map.Growths`", Map.Growths, r => ((Map.Growth)r).kind); Rows("Luces: `Map.Glows`", Map.Glows, r => ((Map.Glow_)r).kind); Numbers(o, "game/Level/Map.cs", "game/Level/Level.cs", "game/Level/World.cs", "game/Level/Layers.cs", "game/Level/Encounters.cs", "game/Level/Sites.cs");
    }

    static void Him(StringBuilder o)
    {
        Numbers(o, "game/Sim/Player.cs", "game/Sim/Stains.cs", "game/Kick.cs"); o.Append("## Manchas (`Stain.All`)\n\n"); foreach (var s in Stain.All) o.Append("- **" + s.name + "** " + s.about + ". De: " + string.Join(", ", Enumerable.Range(0, Material.All.Length).Where(m => Stain.Of[m] == s.at + 1).Select(m => Material.All[m].name)) + ". Desde " + Say(s.from * 100) + " %, shakes " + Say(s.shakes) + (s.dries > 0 ? ", dries " + Say(s.dries) : "") + (s.wets ? ", no se prende fuego" : "") + "\n");
        o.Append("\n## Mejoras (`Perk.All`, " + Perk.All.Length + ")\n\n"); foreach (var p in Perk.All) o.Append("- **" + p.name + "** `" + p.id + "` " + p.about + (p.most > 1 ? ". Hasta " + p.most + " veces" : "") + "\n");
    }

    // so that all the metals, that do the same, are told once: what comes of one that is its own, and most of those of a kind together
    static string Own(int b, string gives) { ref readonly var m = ref Material.All[b]; var parts = gives.Split(" + ").ToList(); void Is(Mat of, string says) { int k = of == Mat.Air ? -1 : parts.IndexOf(Material.All[(int)of].name); if (k >= 0) { parts.RemoveAt(k); parts.Add(says); } } Is(m.quenched, "su polvo"); Is(m.melts, "lo suyo derretido"); return string.Join(" + ", parts); }
    static string Among(List<int> some)
    {
        var said = new List<string>(); foreach (var (says, which) in new (string, Func<Material, bool>)[] { ("lo derretido", m => m.sets != Mat.Air), ("los sólidos", m => m.kind == Kind.Static), ("los polvos", m => m.kind == Kind.Powder) })
        {
            var all = Enumerable.Range(1, Material.All.Length - 1).Where(m => m != (int)Mat.Actor && which(Material.All[m])).ToList(); var here = some.Where(all.Contains).ToList(); if (here.Count < 6 || here.Count * 4 < all.Count * 3) continue;
            var but = all.Except(here).Select(m => Material.All[m].name).ToList(); some = some.Except(here).ToList(); said.Add(says + (but.Count > 0 ? " (menos " + string.Join(", ", but) + ")" : ""));
        }
        return string.Join(", ", said.Concat(some.Select(m => Material.All[m].name)));
    }

    static void Matter(StringBuilder o, Dictionary<(int, int), string> meets, params Kind[] kinds)
    {
        Fields(o, "game/Sim/Materials.cs", "struct Material", "Material(string name");
        foreach (var kind in kinds)
        {
            var some = Enumerable.Range(1, Material.All.Length - 1).Where(m => Material.All[m].kind == kind && m != (int)Mat.Actor).ToList(); o.Append("\n## " + (kind switch { Kind.Static => "Sólidos", Kind.Powder => "Polvos", Kind.Liquid => "Líquidos", Kind.Gas => "Gases", _ => "Energías" }) + " (" + some.Count + ")\n\n");
            foreach (int m in some)
            {
                var a = Material.All[m]; o.Append("- **" + a.name + "** `" + (Mat)m + "` " + Row(a, default(Material)) + (Stain.Of[m] > 0 ? ". Mancha: " + Stain.All[Stain.Of[m] - 1].name : "") + "\n");
                string alone = meets.GetValueOrDefault((m, m)); if (alone != null) o.Append("  - solo, con el tiempo: " + alone + "\n");
                var of = Enumerable.Range(1, Material.All.Length - 1).Where(b => b != m).Select(b => (b, gives: meets.GetValueOrDefault((Math.Min(m, b), Math.Max(m, b))))).Where(p => p.gives != null).GroupBy(p => Own(p.b, p.gives)).OrderByDescending(g => g.Count()).ToList();
                if (of.Count > 0) o.Append("  - contacto: " + string.Join("; ", of.Select(g => Among(g.Select(p => p.b).ToList()) + " → " + g.Key)) + "\n");
            }
        }
        var mixes = Alloy.All.Where(_ => kinds.Contains(Kind.Liquid)).ToList(); if (mixes.Count > 0) o.Append("\n## Aleaciones (`Alloy.All`), de lo derretido\n\n" + string.Concat(mixes.Select(a => "- " + a.of + " de " + Material.All[(int)a.a].name + " + " + a.with + " de " + Material.All[(int)a.b].name + " → " + Material.All[(int)a.makes].name + "\n")));
    }

    // Every two materials side by side for ten seconds: what there comes to be that neither of them is, nor makes by itself
    static Dictionary<(int, int), string> Meets()
    {
        const int W = 24, H = 14; var all = Material.All; var found = new Dictionary<(int, int), HashSet<Mat>>();
        HashSet<Mat> Try(int a, int b)
        {
            var g = new Cells(W, H, (uint)(a * 131 + b)); var seen = new HashSet<Mat>(); var count = new int[256];
            void Fill(bool again) { for (int y = 1; y < 9; y++) for (int x = 1; x < W - 1; x++) { int m = (x < W / 2) == (y < 5) ? a : b; if (!again || all[m].kind == Kind.Energy && g.Get(x, y) == Mat.Air) g.Set(x, y, (Mat)m); } }
            Fill(false); for (int k = 1; k <= 600; k++)
            {
                g.Step(); if (k % 60 == 0 && k < 400) Fill(true); if (k % 10 != 0) continue;
                Array.Clear(count); foreach (byte m in g.mat) count[m]++; for (int m = 1; m < all.Length; m++) if (count[m] >= 3 && m != a && m != b) seen.Add((Mat)m);
            }
            return seen;
        }
        // (each box has its own dice: they come out the same in any order)
        var pairs = new List<(int a, int b)>(); for (int a = 1; a < all.Length; a++) for (int b = a; b < all.Length; b++) if (a != (int)Mat.Actor && b != (int)Mat.Actor) pairs.Add((a, b));
        var gave = pairs.AsParallel().AsOrdered().Select(p => Try(p.a, p.b)).ToList(); for (int k = 0; k < pairs.Count; k++) found[pairs[k]] = gave[k];
        foreach (var ((a, b), some) in found.ToArray()) if (a != b) { some.ExceptWith(found[(a, a)]); some.ExceptWith(found[(b, b)]); some.Remove(all[a].sets); some.Remove(all[b].sets); }      // (what is molten sets in the end, with whatever it is)
        return found.Where(p => p.Value.Count > 0).ToDictionary(p => p.Key, p => string.Join(" + ", p.Value.OrderBy(m => m).Select(m => all[(int)m].name)));
    }
}
