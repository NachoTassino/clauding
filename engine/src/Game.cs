using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Engine;

// What the game is called, and where it keeps what is the player's. The name is said only here: when it changes, so does the folder
public static class Game
{
    public const string Name = "Corefall", Version = "0.1.1";
    // which of them it is: what was committed when it was made (see Tools/publish.ps1)
    public static readonly string Build = (System.Reflection.CustomAttributeExtensions.GetCustomAttribute<System.Reflection.AssemblyInformationalVersionAttribute>(typeof(Game).Assembly)?.InformationalVersion ?? "").Split('+') is { Length: > 1 } p ? p[1] : "sin publicar";
    public static string Folder;

    // Whole or not at all: written aside first, and what there was is left as a spare
    public static void Write(string file, Action<Stream> fill)
    {
        Directory.CreateDirectory(Folder); string to = Path.Combine(Folder, file), aside = to + ".new";
        using (var s = File.Create(aside)) { fill(s); s.Flush(true); }
        if (File.Exists(to)) File.Replace(aside, to, to + ".bak"); else File.Move(aside, to);
    }
}

// What the player chooses. A file that cannot be read is as if there were none
public sealed class Options
{
    public float all = .8f, effects = 1, music = .7f; public bool full, sync = true, panel = true, debug, everywhere, card = true; public string language = ""; public int backdrop = 1; public List<string> seen = new List<string> { "he", "actors", "bodies" }; public Dictionary<string, int> keys = new Dictionary<string, int>();

    public static Options now = new Options(); static readonly JsonSerializerOptions how = new JsonSerializerOptions { IncludeFields = true, WriteIndented = true };
    static string File_ => Path.Combine(Game.Folder, "options.json");
    public static void Load()
    {
        now = new Options();
        try { if (File.Exists(File_)) now = JsonSerializer.Deserialize<Options>(File.ReadAllText(File_), how) ?? now; } catch (Exception e) when (e is JsonException || e is IOException || e is UnauthorizedAccessException) { Program.Log("options not read: " + e.Message); }
        now.keys ??= new Dictionary<string, int>(); now.seen ??= new List<string>(); now.language ??= "";
        Apply();
    }
    public static void Apply()
    {
        now.all = Mathf.Clamp01(now.all); now.effects = Mathf.Clamp01(now.effects); now.music = Mathf.Clamp01(now.music); if (now.language == "") now.language = Lang.OfTheComputer;
        Lang.Choose(now.language); Window.Wait(now.sync); if (Card.on != (Card.able && now.card)) { Card.on = Card.able && now.card; Card.turned = true; } if (Screen.fullScreen != now.full) Screen.fullScreen = now.full;
        Input.changed.Clear(); foreach (var (name, at) in now.keys) if (Enum.TryParse<KeyCode>(name, out var k) && at > 3 && at < 512) Input.changed[k] = at;
    }
    public static void Keep() { try { Game.Write("options.json", s => JsonSerializer.Serialize(s, now, how)); } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Program.Log("options not kept: " + e.Message); } }
}

// The language. The game is written in Spanish; texts/<language>.txt says each phrase in another, one to a line, `phrase = phrase`. What is
// said is looked for whole, and else by the longest phrases it is made of, so that numbers and names may come between them
public static class Lang
{
    static readonly Dictionary<string, string> phrases = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase), said = new Dictionary<string, string>(); static ILookup<char, string> by;
    public static string now = "es"; public static readonly HashSet<string> unsaid = new HashSet<string>();      // words there was no phrase for
    static string Folder => Path.Combine(AppContext.BaseDirectory, "texts");
    public static List<string> All { get { var l = new List<string> { "es" }; if (Directory.Exists(Folder)) l.AddRange(Directory.GetFiles(Folder, "*.txt").Select(Path.GetFileNameWithoutExtension)); return l; } }
    public static string OfTheComputer { get { string l = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName; return All.Contains(l) ? l : All.Contains("en") ? "en" : "es"; } }

    public static void Choose(string language)
    {
        phrases.Clear(); said.Clear(); unsaid.Clear(); now = All.Contains(language) ? language : "es";
        if (now != "es") foreach (var line in File.ReadAllLines(Path.Combine(Folder, now + ".txt"))) { int at = line.IndexOf(" = ", StringComparison.Ordinal); if (at > 0 && line[0] != '#') phrases[line.Substring(0, at).Trim()] = line.Substring(at + 3).Trim(); }
        by = phrases.Keys.OrderByDescending(k => k.Length).ToLookup(k => char.ToLowerInvariant(k[0]));
    }

    public static string Of(string text)
    {
        if (now == "es" || string.IsNullOrEmpty(text)) return text;
        if (said.TryGetValue(text, out var known)) return known; if (said.Count > 5000) said.Clear();
        var made = new System.Text.StringBuilder();
        for (int i = 0; i < text.Length; )
        {
            bool fresh = i == 0 || !char.IsLetter(text[i - 1]) || !char.IsLetter(text[i]); string key = null;
            if (fresh) foreach (var k in by[char.ToLowerInvariant(text[i])]) if (string.Compare(text, i, k, 0, k.Length, StringComparison.OrdinalIgnoreCase) == 0 && (i + k.Length == text.Length || !char.IsLetter(text[i + k.Length]) || !char.IsLetter(k[k.Length - 1]))) { key = k; break; }
            if (key != null)
            {
                string from = text.Substring(i, key.Length), to = phrases[key]; bool loud = from.Count(char.IsLetter) > 1 && from == from.ToUpperInvariant();
                made.Append(loud ? to.ToUpperInvariant() : to.Length > 0 && char.IsUpper(from[0]) ? char.ToUpperInvariant(to[0]) + to.Substring(1) : from[0] != key[0] && to.Length > 0 ? char.ToLowerInvariant(to[0]) + to.Substring(1) : to); i += key.Length; continue;
            }
            int end = i + 1; if (char.IsLetter(text[i])) { while (end < text.Length && char.IsLetter(text[end])) end++; if (end - i > 1) unsaid.Add(text.Substring(i, end - i)); }
            made.Append(text, i, end - i); i = end;
        }
        return said[text] = made.ToString();
    }
}
