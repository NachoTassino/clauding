using System;
using System.Diagnostics;
using System.Runtime.ExceptionServices;
using System.Threading;

// A loop shared out among the cores, for what is done many times in every frame. It does what Parallel.For does, but its threads are its own and stay awake a moment after each loop,
// as another comes at once: to rouse those of the pool took a tenth of a millisecond each time, more than most of these loops last. One loop at a time: one that comes from another thread,
// or from inside a loop, goes by the pool as always
public static class Crew
{
    sealed class Job
    {
        public Action<int> body; public int next, end, step, left; public Exception wrong;
        public void Work()
        {
            while (true)
            {
                int from = Interlocked.Add(ref next, step) - step; if (from >= end) return; int to = Math.Min(end, from + step);
                try { for (int i = from; i < to; i++) body(i); } catch (Exception e) { wrong ??= e; }
                Interlocked.Add(ref left, from - to);
            }
        }
    }
    static readonly int hands = Math.Clamp(Environment.ProcessorCount - 1, 0, int.TryParse(Environment.GetEnvironmentVariable("COREFALL_HANDS"), out int few) ? few : 7);      // (told to be few by Tools/test.ps1, that runs dozens of copies at once)
    static readonly long Awake = Stopwatch.Frequency / 6000;      // how long one waits with its eyes open
    static readonly AutoResetEvent[] bells = new AutoResetEvent[hands]; static readonly int[] asleep = new int[hands * 16];      // (each in a line of its own of the cache)
    static Job job; static int turn, busy;

    static Crew() { for (int k = 0; k < hands; k++) { int me = k; bells[k] = new AutoResetEvent(false); new Thread(() => Wait(me)) { IsBackground = true, Name = "crew " + k, Priority = ThreadPriority.AboveNormal }.Start(); } }

    static void Wait(int me)
    {
        ref int sleeps = ref asleep[me * 16]; int seen = 0;
        while (true)
        {
            long since = Stopwatch.GetTimestamp();
            while (Volatile.Read(ref turn) == seen)
            {
                Thread.SpinWait(12); if (Stopwatch.GetTimestamp() - since < Awake) continue;
                // (it says it sleeps, and looks again: a loop that came meanwhile has either rung already, or not seen it asleep)
                Interlocked.Exchange(ref sleeps, 1); if (Volatile.Read(ref turn) == seen || Interlocked.Exchange(ref sleeps, 0) == 0) bells[me].WaitOne(); break;
            }
            seen = Volatile.Read(ref turn); Volatile.Read(ref job)?.Work();
        }
    }

    public static void For(int from, int to, Action<int> body)
    {
        int many = to - from; if (many <= 0) return; if (many == 1 || hands == 0) { for (int i = from; i < to; i++) body(i); return; }
        if (Interlocked.CompareExchange(ref busy, 1, 0) != 0) { System.Threading.Tasks.Parallel.For(from, to, body); return; }
        try
        {
            var mine = new Job { body = body, next = from, end = to, left = many, step = Math.Max(1, many / ((hands + 1) * 8)) }; Volatile.Write(ref job, mine); Interlocked.Increment(ref turn);
            for (int k = 0; k < hands && k < many - 1; k++) if (Volatile.Read(ref asleep[k * 16]) != 0 && Interlocked.Exchange(ref asleep[k * 16], 0) != 0) bells[k].Set();
            mine.Work(); var spin = new SpinWait(); while (Volatile.Read(ref mine.left) > 0) if (spin.NextSpinWillYield) { Thread.Yield(); spin.Reset(); } else spin.SpinOnce();
            if (mine.wrong != null) ExceptionDispatchInfo.Throw(mine.wrong);
        }
        finally { Volatile.Write(ref busy, 0); }
    }
}
