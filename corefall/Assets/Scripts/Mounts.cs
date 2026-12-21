using System;
using System.Collections.Generic;
using UnityEngine;

// Anything drawn on or hung from the terrain without being terrain (background decor now; lamps, banners and whatever comes next) is
// held by cells. A Mount names the cells that hold it up; when one stops being solid the mount is lost and its owner is told, so nothing
// is left floating. One rule for every kind of object: an owner only says what holds it and what to do when that goes (Game.DecorLost).
//   - placing: the owner keeps only what has a hold (Game.Trim) and calls Hold;
//   - running: World.Set tells when a held cell stops being solid, whatever the cause (a shot, acid, melting, a piece cut loose);
//   - generating: the world is built with Fill and Ball, which do not tell, so CheckMounts sweeps once before play.
public class Mount { public int[] anchors, pics; public object owner; public bool lost; }

public partial class World
{
    readonly Dictionary<int, List<Mount>> held = new Dictionary<int, List<Mount>>();
    byte[] anch;                                  // 1 where a cell holds something up: the cheap test in Set
    public Action<Mount, bool> Lost;              // a mount lost its hold; true when only the final sweep found it (nothing should fall)

    public Mount Hold(int[] anchors, int[] pics, object owner)
    {
        var m = new Mount { anchors = anchors, pics = pics, owner = owner };
        foreach (int a in anchors) { if (!held.TryGetValue(a, out var l)) held[a] = l = new List<Mount>(); l.Add(m); anch[a] = 1; }
        return m;
    }

    static bool Hard(Mat m) { var k = Info[(int)m].kind; return k == Kind.Solid || k == Kind.Powder; }

    void Release(int a, bool sweep)
    {
        if (!held.TryGetValue(a, out var l)) return;
        held.Remove(a); anch[a] = 0;
        foreach (var m in l) if (!m.lost) { m.lost = true; Lost?.Invoke(m, sweep); }
    }

    // after generation: whatever lost its hold behind the world's back
    public void CheckMounts() { foreach (int a in new List<int>(held.Keys)) if (!Hard(cells[a])) Release(a, true); }

    public void ClearDecor(int i) { if (i >= 0 && i < decor.Length) decor[i] = 0; }

    // a loose crumb of a lost mount's own matter drops from a cell (it lands as cells again, as thrown matter does)
    public void Shed(int i, Mat m)
    {
        if (Flyers.Count >= MostFlyers) return;
        Flyers.Add(new Flyer { pos = Center(i % W, i / W, 0), vel = new Vector2((float)rng.NextDouble() - .5f, (float)rng.NextDouble() - .5f) * 2, m = m });
    }
}
