using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Threading;
using UnityEngine;

// The window, the keys and the round of every frame. With -batchmode there is no window at all: for the tests
static class Window
{
    public static IntPtr window, renderer; public static bool none; static Sdl.IRect desk;
    public static Sdl.IRect Desk => desk;
    public static void Open(int w, int h, bool shown)
    {
        if (!Sdl.SDL_Init(0x20)) throw new Exception("no SDL: " + Sdl.Error);
        Sdl.SDL_GetDisplayBounds(Sdl.SDL_GetPrimaryDisplay(), out desk);
        window = Sdl.SDL_CreateWindow("Corefall", w, h, 0x20 | 0x2000 | 0x8 | (shown ? 0 : 0x80000000)); if (window == IntPtr.Zero) throw new Exception("no window: " + Sdl.Error);
        renderer = Sdl.SDL_CreateRenderer(window, IntPtr.Zero); if (renderer == IntPtr.Zero) throw new Exception("no picture: " + Sdl.Error);
        Sdl.SDL_SetRenderVSync(renderer, 1); Measure();
        Program.Log("drawn with " + System.Runtime.InteropServices.Marshal.PtrToStringUTF8(Sdl.SDL_GetRendererName(renderer)) + ", desk " + desk.w + " x " + desk.h);
    }
    public static void Resize(int w, int h) { if (none) { (Screen.width, Screen.height) = (w, h); return; } float d = Sdl.SDL_GetWindowPixelDensity(window); Sdl.SDL_SetWindowSize(window, (int)(w / d), (int)(h / d)); Sdl.SDL_SetWindowPosition(window, 0x2FFF0000, 0x2FFF0000); Measure(); }
    public static void Measure() => Sdl.SDL_GetWindowSizeInPixels(window, out Screen.width, out Screen.height);
}

public static class Program
{
    sealed class Runs { public MonoBehaviour who; public Action update, late, gui; public MethodInfo start; public IEnumerator going; public bool begun; }
    static readonly List<Runs> all = new List<Runs>(); static StreamWriter log; internal static int? over;
    internal static void Log(string s) { log?.WriteLine(s); log?.Flush(); }
    internal static void Begin(MonoBehaviour m)
    {
        MethodInfo Of(string n) => m.GetType().GetMethod(n, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly, null, Type.EmptyTypes, null); Action Do(string n) => Of(n) is MethodInfo f ? (Action)f.CreateDelegate(typeof(Action), m) : null;
        all.Add(new Runs { who = m, start = Of("Start"), update = Do("Update"), late = Do("LateUpdate"), gui = Do("OnGUI") });
    }

    static string Said(string[] a, string name) { int i = Array.IndexOf(a, name); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }

    [STAThread] static int Main(string[] args)
    {
        string to = Said(args, "-logFile") ?? Path.Combine(AppContext.BaseDirectory, "core.log"); try { log = new StreamWriter(to); } catch (IOException) { }      // (another copy may be writing there)
        try { return Run(args); } catch (Exception e) { Log("Exception: " + e); return 1; }
    }

    static int Run(string[] args)
    {
        Window.none = Array.IndexOf(args, "-batchmode") >= 0; bool trial = Array.IndexOf(args, "--try-input") >= 0, tested = SelfTest.Wanted || trial; int w = int.Parse(Said(args, "-screen-width") ?? "1281"), h = int.Parse(Said(args, "-screen-height") ?? "726");
        if (Window.none) (Screen.width, Screen.height) = (w, h); else Window.Open(w, h, !tested);
        var app = new GameObject("App").AddComponent<App>();
        var clock = Stopwatch.StartNew(); double last = 0; bool shown = false;
        while (over == null)
        {
            if (!Window.none) { Input.Gather(); Window.Measure(); if (Input.closed) break; }
            if (trial) Trial.Step(app);
            double now = clock.Elapsed.TotalSeconds; Time.deltaTime = Math.Min((float)(now - last), .333f); last = now; Time.frameCount++;
            for (int i = 0; i < all.Count; i++) if (!all[i].begun) { all[i].begun = true; all[i].going = all[i].start?.Invoke(all[i].who, null) as IEnumerator; }
            foreach (var r in all) r.update?.Invoke();
            foreach (var r in all.ToArray()) if (r.going != null && !(r.going.Current is WaitForEndOfFrame) && !r.going.MoveNext()) r.going = null;
            foreach (var r in all) r.late?.Invoke();
            if (!Window.none) { Sdl.SDL_SetRenderDrawColor(Window.renderer, 0, 0, 0, 255); Sdl.SDL_RenderClear(Window.renderer); foreach (var r in all) r.gui?.Invoke(); }
            foreach (var r in all.ToArray()) if (r.going != null && r.going.Current is WaitForEndOfFrame && !r.going.MoveNext()) r.going = null;
            if (Window.none) continue;
            Sdl.SDL_RenderPresent(Window.renderer); if (!shown && !tested) Sdl.SDL_ShowWindow(Window.window); shown = true;
            // a window that is covered does not wait for the screen: no more than some 250 a second
            if (trial) Trial.took.Add((clock.Elapsed.TotalSeconds - now) * 1000);
            double left = .004 - (clock.Elapsed.TotalSeconds - now); if (left > 0) Thread.Sleep((int)(left * 1000));
        }
        return over ?? 0;
    }
}

namespace UnityEngine
{
    public static class Time { public static int frameCount; public static float deltaTime; }
    public class WaitForEndOfFrame { }
    public enum LogType { Error, Assert, Warning, Log, Exception }
    public static class Application { public static int targetFrameRate; public delegate void Heard(string what, string where, LogType kind); public static event Heard logMessageReceived; public static void Quit(int code = 0) => Program.over = code; internal static void Tell(string s) => logMessageReceived?.Invoke(s, "", LogType.Error); }
    public static class JsonUtility { static readonly JsonSerializerOptions how = new JsonSerializerOptions { IncludeFields = true, WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }; public static string ToJson(object o, bool _) => JsonSerializer.Serialize(o, o.GetType(), how); }

    // by where they are on the keyboard
    public enum KeyCode { Tab = 9, Space = 32, Alpha0 = 48, Alpha1, Alpha2, Alpha3, Alpha4, Alpha5, Alpha6, Alpha7, Alpha8, Alpha9, A = 97, B, C, D, E, F, G, H, I, J, K, L, M, N, O, P, Q, R, S, T, U, V, W, X, Y, Z,
        UpArrow = 273, DownArrow, RightArrow, LeftArrow, F1 = 282, F2, F3, F4, F5, F6, F7, F8, F9, F10, F11, F12, RightShift = 303, LeftShift, RightControl, LeftControl }
    public static class Input
    {
        static readonly bool[] down = new bool[512], went = new bool[512], held = new bool[4], pressed = new bool[4]; internal static bool closed;
        public static Vector2 mouseScrollDelta; public static Vector2 mousePosition;
        static int On(KeyCode k) => k switch
        {
            KeyCode.Tab => 43, KeyCode.Space => 44, KeyCode.Alpha0 => 39, >= KeyCode.Alpha1 and <= KeyCode.Alpha9 => 30 + (k - KeyCode.Alpha1), >= KeyCode.A and <= KeyCode.Z => 4 + (k - KeyCode.A), >= KeyCode.F1 and <= KeyCode.F12 => 58 + (k - KeyCode.F1),
            KeyCode.RightArrow => 79, KeyCode.LeftArrow => 80, KeyCode.DownArrow => 81, KeyCode.UpArrow => 82, KeyCode.LeftControl => 224, KeyCode.LeftShift => 225, KeyCode.RightControl => 228, KeyCode.RightShift => 229, _ => 0
        };
        public static bool GetKey(KeyCode k) => down[On(k)]; public static bool GetKeyDown(KeyCode k) => went[On(k)];
        public static bool GetMouseButton(int b) => held[b] || pressed[b];
        internal static void Gather()
        {
            Array.Clear(went, 0, went.Length); Array.Clear(pressed, 0, pressed.Length); mouseScrollDelta = default;
            while (Sdl.SDL_PollEvent(out var e))
            {
                int b = e.button == 1 ? 0 : e.button == 3 ? 1 : 2;
                switch (e.type)
                {
                    case Sdl.Quit: closed = true; break;
                    case Sdl.KeyDown: if (e.scancode < 512) { if (e.repeat == 0) went[e.scancode] = true; down[e.scancode] = true; } break;
                    case Sdl.KeyUp: if (e.scancode < 512) down[e.scancode] = false; break;
                    case Sdl.Motion: Point(e.x, e.y); break;
                    case Sdl.ButtonDown: Point(e.x, e.y); held[b] = pressed[b] = true; break;
                    case Sdl.ButtonUp: held[b] = false; break;
                    case Sdl.Wheel: mouseScrollDelta.y += e.wheelY; break;
                    case Sdl.FocusLost: Array.Clear(down, 0, down.Length); Array.Clear(held, 0, held.Length); break;      // what is let go of elsewhere is not told
                }
            }
        }
        static void Point(float x, float y) { float d = Sdl.SDL_GetWindowPixelDensity(Window.window); mousePosition = new Vector2(x * d, Screen.height - y * d); }
    }
}
