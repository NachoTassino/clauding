using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using Engine;

// How the game goes on this computer, for the small panel at the top left (F9): what a frame takes and what on, and how much is used of the processor, of the
// card and of the memory of each. Told anew twice a second, over what there was since
public static class Meter
{
    static readonly Stopwatch clock = Stopwatch.StartNew(); static double since, spent, worst, stepped, drew; static int frames;
    static int processor, used, card = -1, owns = -1; static Thread asks;       // (out of a hundred, and in MB; less than nothing, not known)
    public static readonly List<(string what, string is_, int bad)> rows = new List<(string what, string is_, int bad)>();      // `bad`: 0 well, 1 so-so, 2 badly

    public static double Now => clock.Elapsed.TotalMilliseconds;
    public static void Stepped(double from) => stepped += Now - from;
    public static void Drew(double from) => drew += Now - from;
    // a frame has been made, in so many ms, without what it waited for the screen
    public static void Frame(double took)
    {
        frames++; spent += took; worst = Math.Max(worst, took); if (!Options.now.panel) { if (Now - since > 500) Again(); return; }
        if (asks == null) { asks = new Thread(Ask) { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "meter" }; asks.Start(); }
        if (Now - since < 500) return; double fps = frames * 1000 / (Now - since); string Ms(double v) => (v / frames).ToString("0.0") + " ms"; int Of(double v, double well, double fair) => v <= well ? 0 : v <= fair ? 1 : 2;
        rows.Clear(); rows.Add(("FPS", fps.ToString("0"), Of(-fps, -57, -40))); rows.Add(("Cuadro", Ms(spent), Of(spent / frames, 12, 16.7))); rows.Add(("Peor cuadro", worst.ToString("0.0") + " ms", Of(worst, 16.7, 33))); rows.Add(("Simulación", Ms(stepped), 0)); rows.Add(("Dibujo", Ms(drew), 0));
        rows.Add(("CPU", Volatile.Read(ref processor) + " %", 0)); if (card >= 0) rows.Add(("GPU", card + " %", 0)); rows.Add(("RAM", used + " MB", 0)); if (owns >= 0) rows.Add(("VRAM", owns + " MB", 0)); rows.Add(("Dibuja", Card.on ? "la placa" : "el procesador", 0)); Again();
    }
    static void Again() { since = Now; frames = 0; spent = worst = stepped = drew = 0; }

    // what Windows knows is asked for apart, as it takes its time to answer
    [StructLayout(LayoutKind.Sequential)] struct One { public IntPtr name; public uint status; public double value; }
    [DllImport("pdh")] static extern uint PdhOpenQueryW(IntPtr from, IntPtr data, out IntPtr query);
    [DllImport("pdh", CharSet = CharSet.Unicode)] static extern uint PdhAddEnglishCounterW(IntPtr query, string path, IntPtr data, out IntPtr counter);
    [DllImport("pdh")] static extern uint PdhCollectQueryData(IntPtr query);
    [DllImport("pdh")] static extern unsafe uint PdhGetFormattedCounterArrayW(IntPtr counter, uint format, ref uint size, out uint count, byte* into);
    static unsafe List<double> Read(IntPtr counter)
    {
        var all = new List<double>(); uint size = 0; if (counter == IntPtr.Zero) return all; PdhGetFormattedCounterArrayW(counter, 0x200, ref size, out _, null); if (size == 0) return all;
        var room = new byte[size]; fixed (byte* p = room) if (PdhGetFormattedCounterArrayW(counter, 0x200, ref size, out uint n, p) == 0) for (int i = 0; i < n; i++) if (((One*)p)[i].status <= 1) all.Add(((One*)p)[i].value); return all;
    }
    static void Ask()
    {
        var me = Process.GetCurrentProcess(); var was = me.TotalProcessorTime; double at = Now; IntPtr query = IntPtr.Zero, busy = IntPtr.Zero, memory = IntPtr.Zero, shared = IntPtr.Zero;
        try { string of = "(pid_" + Environment.ProcessId + "_*)\\"; if (PdhOpenQueryW(IntPtr.Zero, IntPtr.Zero, out query) == 0) { PdhAddEnglishCounterW(query, "\\GPU Engine" + of + "Utilization Percentage", IntPtr.Zero, out busy); PdhAddEnglishCounterW(query, "\\GPU Process Memory" + of + "Dedicated Usage", IntPtr.Zero, out memory); PdhAddEnglishCounterW(query, "\\GPU Process Memory" + of + "Shared Usage", IntPtr.Zero, out shared); } }
        catch (Exception e) when (e is DllNotFoundException || e is EntryPointNotFoundException) { query = IntPtr.Zero; }
        while (true)
        {
            Thread.Sleep(1000); if (!Options.now.panel) continue; me.Refresh(); double now = Now; var spent = me.TotalProcessorTime; processor = (int)Math.Round((spent - was).TotalMilliseconds * 100 / (now - at) / Environment.ProcessorCount); (was, at) = (spent, now); used = (int)(me.WorkingSet64 >> 20);
            if (query == IntPtr.Zero || PdhCollectQueryData(query) != 0) continue;
            // (its engines work side by side: it is as busy as the busiest. A card with no memory of its own takes it from the computer)
            double most = -1; foreach (double v in Read(busy)) most = Math.Max(most, v); if (most >= 0) card = (int)Math.Round(most); double own = 0, lent = 0; var all = Read(memory); foreach (double v in all) own += v; foreach (double v in Read(shared)) lent += v; if (all.Count > 0) owns = (int)((own > 64 << 20 ? own : own + lent) / (1 << 20));
        }
    }
}
