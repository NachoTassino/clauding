using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using Engine;

// What is heard. A sound is a file, sounds/<name>.wav, or several, <name>_1.wav, <name>_2.wav...: then any of them. Without a file it is
// silent, and nothing else changes: see sounds/LEEME.md for the names there are
public static unsafe class Sound
{
    sealed class Voice { public float[] data; public double at; public float pitch, left, right, soft; public string loop; public bool music, over; public float volume; }
    const int Rate = 48000, Voices = 40, Between = 3;      // of the same one, no nearer than so many frames
    static readonly Dictionary<string, List<float[]>> all = new Dictionary<string, List<float[]>>(); static readonly List<Voice> voices = new List<Voice>(); static readonly Dictionary<string, int> last = new Dictionary<string, int>();
    static readonly System.Random dice = new System.Random(); static IntPtr stream; static Sdl.Wants wants; static float[] mixed = new float[0]; static readonly HashSet<string> looped = new HashSet<string>(); static string playing;
    public static int Playing { get { lock (voices) return voices.Count; } }
    public static IEnumerable<string> Known => all.Keys;

    public static void Load(string folder)
    {
        all.Clear(); if (!Directory.Exists(folder)) return;
        foreach (var file in Directory.GetFiles(folder, "*.wav"))
        {
            var to = new Sdl.Spec { format = Sdl.F32, channels = 2, freq = Rate };
            if (!Sdl.SDL_LoadWAV(file, out var spec, out var raw, out uint length)) { Program.Log("sound not read: " + file + ": " + Sdl.Error); continue; }
            if (Sdl.SDL_ConvertAudioSamples(ref spec, raw, (int)length, ref to, out var made, out int size)) { var data = new float[size / 8 * 2]; Marshal.Copy(made, data, 0, data.Length); Sdl.SDL_free(made); string name = Path.GetFileNameWithoutExtension(file).ToLowerInvariant(); int cut = name.LastIndexOf('_'); if (cut > 0 && int.TryParse(name.Substring(cut + 1), out _)) name = name.Substring(0, cut); if (!all.TryGetValue(name, out var l)) all[name] = l = new List<float[]>(); if (data.Length > 0) l.Add(data); }
            Sdl.SDL_free(raw);
        }
    }

    // without speakers the game goes on
    public static void Open()
    {
        if (Window.none || !Sdl.SDL_Init(0x10)) return; var spec = new Sdl.Spec { format = Sdl.F32, channels = 2, freq = Rate };
        wants = (_, s, more, _) => { if (more <= 0) return; if (mixed.Length < more / 4) mixed = new float[more / 4]; Mix(mixed.AsSpan(0, more / 4)); fixed (float* p = mixed) Sdl.SDL_PutAudioStreamData(s, p, more); };
        stream = Sdl.SDL_OpenAudioDeviceStream(Sdl.Speakers, ref spec, wants, IntPtr.Zero); if (stream == IntPtr.Zero) Program.Log("no sound: " + Sdl.Error); else Sdl.SDL_ResumeAudioStreamDevice(stream);
    }

    static float[] Any(string name) => all.TryGetValue(name, out var l) && l.Count > 0 ? l[dice.Next(l.Count)] : null;
    static (float, float) Sides(float pan) { float a = (Mathf.Clamp(pan, -1, 1) + 1) * Mathf.PI / 4; return (Mathf.Cos(a) * 1.414f, Mathf.Sin(a) * 1.414f); }

    // `pan` from -1, all at the left, to 1; each time a little higher or lower, so that many do not sound like one
    public static void Play(string name, float volume = 1, float pan = 0, bool same = false)
    {
        if (volume < .01f || last.TryGetValue(name, out int when) && Time.frameCount - when < Between) return; var data = Any(name); if (data == null) return;
        last[name] = Time.frameCount; var (l, r) = Sides(pan); lock (voices) { if (voices.Count >= Voices) voices.RemoveAt(voices.FindIndex(v => !v.music) is int i && i >= 0 ? i : 0); voices.Add(new Voice { data = data, pitch = same ? 1 : .94f + .12f * (float)dice.NextDouble(), left = l, right = r, soft = 1, volume = volume }); }
    }

    // asked for in every frame it goes on; in the first it is not, it fades
    public static void Loop(string name, float volume = 1, float pan = 0)
    {
        looped.Add(name); lock (voices)
        {
            var v = voices.Find(o => o.loop == name && !o.over); if (v == null) { var data = Any(name); if (data == null) return; voices.Add(v = new Voice { data = data, pitch = 1, loop = name }); }
            (v.left, v.right) = Sides(pan); v.volume = volume;
        }
    }
    public static void Music(string name)
    {
        if (playing == name) return; playing = name; lock (voices) { foreach (var v in voices) if (v.music) v.over = true; var data = name == null ? null : Any(name); if (data != null) voices.Add(new Voice { data = data, pitch = 1, loop = "music " + name, music = true, left = 1, right = 1, volume = 1 }); }
    }
    public static void Turn() { lock (voices) foreach (var v in voices) if (v.loop != null && !v.music && !looped.Contains(v.loop)) v.over = true; looped.Clear(); }

    // what the speakers ask for, left and right in turn
    public static void Mix(Span<float> into)
    {
        into.Clear(); var o = Options.now;
        lock (voices)
            for (int k = voices.Count - 1; k >= 0; k--)
            {
                var v = voices[k]; int frames = v.data.Length / 2; float loud = v.volume * o.all * (v.music ? o.music : o.effects); bool gone = false;
                for (int i = 0; i < into.Length; i += 2)
                {
                    if (v.at >= frames) { if (v.loop == null) { gone = true; break; } v.at %= frames; }
                    int a = (int)v.at, b = a + 1 < frames ? a + 1 : v.loop != null ? 0 : a; float part = (float)(v.at - a);
                    if (v.loop != null) { v.soft += v.over ? -1 / 9600f : 1 / 2400f; if (v.soft <= 0) { gone = true; break; } if (v.soft > 1) v.soft = 1; }
                    into[i] += (v.data[a * 2] + (v.data[b * 2] - v.data[a * 2]) * part) * v.left * loud * v.soft; into[i + 1] += (v.data[a * 2 + 1] + (v.data[b * 2 + 1] - v.data[a * 2 + 1]) * part) * v.right * loud * v.soft; v.at += v.pitch;
                }
                if (gone) voices.RemoveAt(k);
            }
        for (int i = 0; i < into.Length; i++) { float s = into[i]; if (s > .8f || s < -.8f) into[i] = MathF.Sign(s) * (.8f + .2f * MathF.Tanh((MathF.Abs(s) - .8f) / .2f)); }      // many at once are rounded, not cut
    }
}
