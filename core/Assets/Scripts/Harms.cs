using System;
using System.Collections.Generic;
using UnityEngine;

// The numbers over what is being hurt. While the harm goes on, with no more than a second and a half between one blow and the next, it is all
// one number that grows; then it rises and fades, and the next one begins from nothing
public class Harms
{
    public const int Window = 90, Fading = 40;                    // steps
    public class One { public object who; public float sum, pop; public int since; public Vector2 over; public Func<Vector2?> where; }
    public readonly List<One> all = new List<One>();

    // `where` says where the top of it is now; nothing once it is gone, and the number stays where it was
    public void Add(object who, float much, Func<Vector2?> where)
    {
        if (much <= 0) return;
        var one = all.Find(o => o.who == who && o.since <= Window);
        if (one == null) all.Add(one = new One { who = who, where = where });
        // (a blow makes it jump; what hurts little by little does not make it tremble)
        one.sum += much; one.since = 0; if (much >= 1) one.pop = 1;
    }

    public void Step()
    {
        for (int i = all.Count - 1; i >= 0; i--)
        {
            var o = all[i]; o.pop = Mathf.Max(0, o.pop - .08f); o.over = o.where() ?? o.over;
            if (++o.since > Window + Fading) all.RemoveAt(i);
        }
    }

    public static string Says(float sum) => sum >= 10 ? Mathf.RoundToInt(sum).ToString() : sum.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
}
