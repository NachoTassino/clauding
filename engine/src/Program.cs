using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Threading;
using Engine;

// The window, the keys and the round of every frame. With -batchmode there is no window at all: for the tests
static class Window
{
    public static IntPtr window, renderer; public static bool none, full; public static int era; public static string card; static Sdl.IRect desk; static string wanted; static bool waits = true;
    public static Sdl.IRect Desk => desk;
    public static unsafe void Open(int w, int h, bool shown, string by)
    {
        wanted = by; if (!Sdl.SDL_Init(0x20)) throw new Exception("no SDL: " + Sdl.Error);
        Sdl.SDL_GetDisplayBounds(Sdl.SDL_GetPrimaryDisplay(), out desk);
        window = Sdl.SDL_CreateWindow(Game.Name, w, h, 0x20 | 0x2000 | 0x8 | (shown ? 0 : 0x80000000)); if (window == IntPtr.Zero) throw new Exception("no window: " + Sdl.Error);
        Sdl.SDL_SetWindowMinimumSize(window, 854, 484); string icon = Path.Combine(AppContext.BaseDirectory, "art", "icon.png");
        if (File.Exists(icon)) { var s = Sdl.SDL_LoadPNG(icon); if (s != null) { Sdl.SDL_SetWindowIcon(window, s); Sdl.SDL_DestroySurface(s); } }
        Draw(); Measure(); Program.Log("desk " + desk.w + " x " + desk.h);
    }
    // whatever this computer has: Direct3D, Vulkan, OpenGL, or its processor alone
    static void Draw()
    {
        Card.Gone(); renderer = wanted == null && !plain ? Card.Renderer(window) : IntPtr.Zero; var name = wanted == null ? IntPtr.Zero : System.Runtime.InteropServices.Marshal.StringToCoTaskMemUTF8(wanted); if (renderer == IntPtr.Zero) renderer = Sdl.SDL_CreateRenderer(window, name);
        if (renderer == IntPtr.Zero) throw new Exception("no picture: " + Sdl.Error);
        card = System.Runtime.InteropServices.Marshal.PtrToStringUTF8(Sdl.SDL_GetRendererName(renderer)); Sdl.SDL_SetRenderVSync(renderer, waits ? 1 : 0); Card.on &= Options.now.card; Program.Log("drawn with " + card + (Card.on ? ", that puts the room together" : ""));
    }
    // the card went away, or lost what it had: all is made again
    public static void Again(bool all) { era++; if (!all) return; Card.Let(); Sdl.SDL_DestroyRenderer(renderer); if (broken) { broken = false; plain = true; } Draw(); }
    // the way that puts the room together does not say when the card is gone: it shows nothing more. Then all is made again without it
    public static bool broken; static bool plain; static int failed;
    public static void Shown(bool well) { failed = well ? 0 : failed + 1; if (failed > 20 && Card.able) broken = true; }
    public static void Fill(bool on) { full = on; if (!none) Sdl.SDL_SetWindowFullscreen(window, on); }
    public static void Wait(bool on) { waits = on; if (!none) Sdl.SDL_SetRenderVSync(renderer, on ? 1 : 0); }
    public static void Resize(int w, int h) { if (none) { (Screen.width, Screen.height) = (w, h); return; } float d = Sdl.SDL_GetWindowPixelDensity(window); Sdl.SDL_SetWindowSize(window, (int)(w / d), (int)(h / d)); Sdl.SDL_SetWindowPosition(window, 0x2FFF0000, 0x2FFF0000); Measure(); }
    public static void Measure() => Sdl.SDL_GetWindowSizeInPixels(window, out Screen.width, out Screen.height);
}

public static class Program
{
    sealed class Runs { public Script who; public Action update, late, gui; public MethodInfo start; public IEnumerator going; public bool begun; }
    static readonly List<Runs> all = new List<Runs>(); static StreamWriter log; internal static int? over;
    internal static void Log(string s) { lock (all) { log?.WriteLine(s); log?.Flush(); } }
    internal static void Begin(Script m)
    {
        MethodInfo Of(string n) => m.GetType().GetMethod(n, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly, null, Type.EmptyTypes, null); Action Do(string n) => Of(n) is MethodInfo f ? (Action)f.CreateDelegate(typeof(Action), m) : null;
        all.Add(new Runs { who = m, start = Of("Start"), update = Do("Update"), late = Do("LateUpdate"), gui = Do("OnGUI") });
    }

    // What it took to make the room is given back, and of what is left only what is used stays in memory: Windows keeps the rest aside, and brings it as he gets there
    [System.Runtime.InteropServices.DllImport("psapi")] static extern bool EmptyWorkingSet(IntPtr process);
    public static void Slim() { GC.Collect(2, GCCollectionMode.Aggressive, true, true); if (OperatingSystem.IsWindows()) EmptyWorkingSet(Process.GetCurrentProcess().Handle); }

    static App running;
    internal static string Said(string[] a, string name) { int i = Array.IndexOf(a, name); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }

    [STAThread] static int Main(string[] args)
    {
        Game.Folder = Said(args, "-data") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Game.Name); bool tested = args.Length > 0 && (SelfTest.Wanted || Array.IndexOf(args, "--try-input") >= 0);
        string to = Said(args, "-logFile") ?? Path.Combine(Game.Folder, "log.txt"); if (!tested) Directory.CreateDirectory(Game.Folder);
        try { if (!tested && File.Exists(to)) File.Move(to, Path.ChangeExtension(to, ".old.txt"), true); log = new StreamWriter(to); } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }      // (another copy may be writing there)
        Log(Game.Name + " " + Game.Version + " (" + Game.Build + "), " + System.Runtime.InteropServices.RuntimeInformation.OSDescription + ", " + Environment.ProcessorCount + " cores, " + GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / 1048576 + " MB, .NET " + Environment.Version);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Log("Exception: " + e.ExceptionObject);
        try { return Run(args); }
        catch (Exception e)
        {
            Log("Exception: " + e);
            string made = tested ? null : Report.Make(running, null, e.ToString());
            if (!tested) Sdl.SDL_ShowSimpleMessageBox(0x10, Game.Name, Lang.Of("El juego se cerró por un error. Si lo contás, mandá este archivo:") + "\n\n" + (made ?? to) + "\n\n" + e.GetType().Name + ": " + e.Message, IntPtr.Zero);
            return 1;
        }
    }

    // the screen shows a frame each so long, however uneven our hour was when we looked: what moves goes by an even beat, and what that is out is given back little by little
    static double beat = 1 / 60d, owed;
    internal static double Even(double took) { if (took > .05 || took > beat * 1.6) { owed += took - beat; if (took > .05) { owed = 0; return took; } } else { beat += (took - beat) * .05; owed += took - beat; } double back = Math.Clamp(owed * .1, -beat * .5, beat); owed -= back; return beat + back; }

    static int Run(string[] args)
    {
        if (Said(args, "--paint") is string into) { Textures.Paint(into, Said(args, "--only")); return 0; }
        if (Said(args, "--shifted") is string moved) { Textures.Shifted(moved, Said(args, "--only") ?? "Rock"); return 0; }
        if (Said(args, "--creatures") is string folk) { if (Said(args, "--show") is string to) Creatures.Show(folk, to, Said(args, "--only"), int.Parse(Said(args, "--zoom") ?? "4")); else Creatures.Make(folk, Said(args, "--only")); return 0; }
        if (Said(args, "--maps") is string maps) return Map.Show(maps, int.Parse(Said(args, "--seed") ?? "1"), int.Parse(Said(args, "--many") ?? "3"));
        if (Said(args, "--shader") is string shaders) return Card.Compile(shaders, Said(args, "--by"));
        if (Said(args, "--layers") is string layers) { Textures.PaintLayers(layers, Said(args, "--only")); return 0; }
        if (Said(args, "--skies") is string sky) { Textures.PaintSkies(sky, Said(args, "--only")); return 0; }
        Window.none = Array.IndexOf(args, "-batchmode") >= 0; bool trial = Array.IndexOf(args, "--try-input") >= 0, tested = SelfTest.Wanted || trial; int w = int.Parse(Said(args, "-screen-width") ?? "1281"), h = int.Parse(Said(args, "-screen-height") ?? "726");
        if (Window.none) (Screen.width, Screen.height) = (w, h); else Window.Open(w, h, !tested, Said(args, "-renderer"));
        var app = running = new GameObject("App").AddComponent<App>();
        var clock = Stopwatch.StartNew(); double last = 0; bool shown = false;
        while (over == null)
        {
            if (!Window.none) { Input.Gather(); Window.Measure(); if (Input.closed) { if (app.Leave()) break; Input.closed = false; } if (Window.broken) Window.Again(true); }
            if (trial) Trial.Step(app);
            double now = clock.Elapsed.TotalSeconds, took = Math.Min(now - last, .333); last = now; Time.deltaTime = (float)Even(took); Time.frameCount++;
            for (int i = 0; i < all.Count; i++) if (!all[i].begun) { all[i].begun = true; all[i].going = all[i].start?.Invoke(all[i].who, null) as IEnumerator; }
            foreach (var r in all) r.update?.Invoke();
            foreach (var r in all.ToArray()) if (r.going != null && !(r.going.Current is WaitForEndOfFrame) && !r.going.MoveNext()) r.going = null;
            foreach (var r in all) r.late?.Invoke();
            if (!Window.none) { Sdl.SDL_SetRenderDrawColor(Window.renderer, 0, 0, 0, 255); Sdl.SDL_RenderClear(Window.renderer); foreach (var r in all) r.gui?.Invoke(); }
            foreach (var r in all.ToArray()) if (r.going != null && r.going.Current is WaitForEndOfFrame && !r.going.MoveNext()) r.going = null;
            if (Window.none) continue;
            Sound.Turn(); Meter.Frame((clock.Elapsed.TotalSeconds - now) * 1000);
            Window.Shown(Sdl.SDL_RenderPresent(Window.renderer)); if (!shown && !tested) Sdl.SDL_ShowWindow(Window.window); shown = true;
            // a window that is covered does not wait for the screen: no more than some 250 a second
            if (trial) Trial.took.Add((clock.Elapsed.TotalSeconds - now) * 1000);
            double left = .004 - (clock.Elapsed.TotalSeconds - now); if (left > 0) Thread.Sleep((int)(left * 1000));
        }
        return over ?? 0;
    }
}

namespace Engine
{
    public static class Time { public static int frameCount; public static float deltaTime; }
    public class WaitForEndOfFrame { }
    public enum LogType { Error, Assert, Warning, Log, Exception }
    public static class Application { public static int targetFrameRate; public delegate void Heard(string what, string where, LogType kind); public static event Heard logMessageReceived; public static void Quit(int code = 0) => Program.over = code; internal static void Tell(string s) => logMessageReceived?.Invoke(s, "", LogType.Error); }
    public static class JsonUtility { static readonly JsonSerializerOptions how = new JsonSerializerOptions { IncludeFields = true, WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }; public static string ToJson(object o, bool _) => JsonSerializer.Serialize(o, o.GetType(), how); }

    // by where they are on the keyboard
    public enum KeyCode { Tab = 9, Return = 13, Escape = 27, Space = 32, Alpha0 = 48, Alpha1, Alpha2, Alpha3, Alpha4, Alpha5, Alpha6, Alpha7, Alpha8, Alpha9, A = 97, B, C, D, E, F, G, H, I, J, K, L, M, N, O, P, Q, R, S, T, U, V, W, X, Y, Z,
        UpArrow = 273, DownArrow, RightArrow, LeftArrow, F1 = 282, F2, F3, F4, F5, F6, F7, F8, F9, F10, F11, F12, RightShift = 303, LeftShift, RightControl, LeftControl }
    public static class Input
    {
        static readonly bool[] down = new bool[512], went = new bool[512], held = new bool[4], pressed = new bool[4]; internal static bool closed;
        public static Vector2 mouseScrollDelta; public static Vector2 mousePosition;
        // keys the player has changed, by their place on the keyboard. One taken for something else no longer does what it did
        public static readonly Dictionary<KeyCode, int> changed = new Dictionary<KeyCode, int>();
        public static int last;                      // the key that went down in this frame, 0 when none did
        static int On(KeyCode k) => changed.TryGetValue(k, out int at) ? at : changed.ContainsValue(Usual(k)) ? 0 : Usual(k);
        public static int Place(KeyCode k) => On(k);
        public static string Name(KeyCode k) => Named(On(k));
        public static string Named(int at) => at == 44 ? "ESPACIO" : at == 224 ? "CTRL" : at == 225 ? "SHIFT" : at == 0 ? "—" : System.Runtime.InteropServices.Marshal.PtrToStringUTF8(Sdl.SDL_GetKeyName(Sdl.SDL_GetKeyFromScancode((uint)at, 0, false))).ToUpperInvariant();
        static int Usual(KeyCode k) => k switch
        {
            KeyCode.Return => 40, KeyCode.Escape => 41,
            KeyCode.Tab => 43, KeyCode.Space => 44, KeyCode.Alpha0 => 39, >= KeyCode.Alpha1 and <= KeyCode.Alpha9 => 30 + (k - KeyCode.Alpha1), >= KeyCode.A and <= KeyCode.Z => 4 + (k - KeyCode.A), >= KeyCode.F1 and <= KeyCode.F12 => 58 + (k - KeyCode.F1),
            KeyCode.RightArrow => 79, KeyCode.LeftArrow => 80, KeyCode.DownArrow => 81, KeyCode.UpArrow => 82, KeyCode.LeftControl => 224, KeyCode.LeftShift => 225, KeyCode.RightControl => 228, KeyCode.RightShift => 229, _ => 0
        };
        public static bool GetKey(KeyCode k) => down[On(k)]; public static bool GetKeyDown(KeyCode k) => went[On(k)];
        public static bool GetMouseButton(int b) => held[b] || pressed[b];
        internal static void Gather()
        {
            last = 0; Array.Clear(went, 0, went.Length); Array.Clear(pressed, 0, pressed.Length); mouseScrollDelta = default;
            while (Sdl.SDL_PollEvent(out var e))
            {
                int b = e.button == 1 ? 0 : e.button == 3 ? 1 : 2;
                switch (e.type)
                {
                    case Sdl.Quit: closed = true; break;
                    case Sdl.KeyDown: if (e.scancode < 512) { if (e.repeat == 0) { went[e.scancode] = true; last = (int)e.scancode; } down[e.scancode] = true; } break;
                    case Sdl.KeyUp: if (e.scancode < 512) down[e.scancode] = false; break;
                    case Sdl.Motion: Point(e.x, e.y); break;
                    case Sdl.ButtonDown: Point(e.x, e.y); held[b] = pressed[b] = true; break;
                    case Sdl.ButtonUp: held[b] = false; break;
                    case Sdl.Wheel: mouseScrollDelta.y += e.wheelY; break;
                    case Sdl.DeviceReset: Window.Again(false); break; case Sdl.DeviceLost: Window.Again(true); break;
                    case Sdl.FocusLost: Array.Clear(down, 0, down.Length); Array.Clear(held, 0, held.Length); break;      // what is let go of elsewhere is not told
                }
            }
            down[0] = went[0] = false;
            if (went[68] || went[40] && (down[226] || down[230])) { Screen.fullScreen = !Screen.fullScreen; went[40] = false; Options.now.full = Screen.fullScreen; Options.Keep(); }      // F11, or Alt and Enter
        }
        static void Point(float x, float y) { float d = Sdl.SDL_GetWindowPixelDensity(Window.window); mousePosition = new Vector2(x * d, Screen.height - y * d); }
    }
}
