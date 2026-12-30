using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Core;
using Engine;
using Random = Engine.Random;

// A cave made by chance: rooms with a floor one can walk on, joined by passages he fits through, in several kinds of stone. What grows and hangs in it
// is not put there by hand: see Strew in Planting.cs, which works on any terrain
public partial class App
{
    // which stone each part of the ground is of, in broad veins. With several caves together it goes on from one to the next
    int veins = -1;
    static float Vein(float x, float y, int dice) => Skin.Value(x, y, 130, 90, dice + 3) + (Skin.Value(x, y, 24, 20, dice + 4) - .5f) * .16f;
    static Mat Stone(float kind) => kind < .2f ? Mat.Granite : kind > .74f ? Mat.Obsidian : kind > .66f ? Mat.Dirt : Mat.Rock;

    void Cave(int x0, int y0, int x1, int y1)
    {
        int wide = x1 - x0 + 1, tall = y1 - y0 + 1, across = Mathf.Max(1, wide / 175), up = Mathf.Max(1, tall / 140), dice = Random.Range(1, 1 << 20);
        var rooms = new (float x, float y, float w, float h)[across, up]; var ways = new List<(Vector2 a, Vector2 b, float r)>();
        for (int j = 0; j < up; j++)
            for (int i = 0; i < across; i++)
            {
                float cw = wide / (float)across, ch = tall / (float)up, w = cw * Random.Range(.3f, .43f), h = ch * Random.Range(.27f, .36f);
                rooms[i, j] = (x0 + cw * (i + .5f) + Random.Range(-1f, 1f) * (cw * .46f - w), y0 + ch * (j + .5f) + Random.Range(-1f, 1f) * (ch * .4f - h), w, h);
            }
        // (from the low part of one to the low part of the next, so that it is a way to walk)
        Vector2 At((float x, float y, float w, float h) r) => new Vector2(r.x, r.y - r.h * .35f);
        for (int j = 0; j < up; j++) for (int i = 0; i + 1 < across; i++) if (j == 0 || Random.value < .75f) ways.Add((At(rooms[i, j]), At(rooms[i + 1, j]), Random.Range(20f, 27f)));
        for (int j = 0; j + 1 < up; j++) { int sure = Random.Range(0, across); for (int i = 0; i < across; i++) if (i == sure || Random.value < .4f) ways.Add((At(rooms[i, j]), At(rooms[i, j + 1]), Random.Range(17f, 23f))); }
        for (int j = 0; j < up; j++) { var to = At(rooms[0, j]); ways.Add((new Vector2(x0 - 30, j == 0 ? y0 + 22 : to.y), to, 22)); }      // the ways in
        var damp = rooms[Random.Range(0, across), Random.Range(0, up)];                        // where the fungus is
        var made = new byte[wide * tall];
        Parallel.For(0, tall, v =>
        {
            var nearR = new List<(float x, float y, float w, float h)>(); var nearW = new List<(Vector2 a, Vector2 b, float r)>();
            for (int u = 0; u < wide; u++)
            {
                // (only those that get near this stretch of the row)
                if (u % 64 == 0) { float X = x0 + u, Y = y0 + v; nearR.Clear(); nearW.Clear(); foreach (var r in rooms) if (Mathf.Abs(X + 32 - r.x) < r.w + 110 && Mathf.Abs(Y - r.y) < r.h + 80) nearR.Add(r); foreach (var w in ways) if (X + 64 > Mathf.Min(w.a.x, w.b.x) - 90 && X < Mathf.Max(w.a.x, w.b.x) + 90 && Y > Mathf.Min(w.a.y, w.b.y) - 90 && Y < Mathf.Max(w.a.y, w.b.y) + 90) nearW.Add(w); }
                float x = x0 + u, y = y0 + v, open = 1e9f, rough = (Skin.Value(x, y, 57, 47, dice) - .5f) * 34 + (Skin.Value(x, y, 21, 18, dice + 1) - .5f) * 9 + (Skin.Value(x, y, 7, 7, dice + 2) - .5f) * 3;
                foreach (var r in nearR)
                {
                    // flat below, a vault above
                    float dx = Mathf.Abs(x - r.x) / r.w, dy = (y - r.y) / r.h; float d = dy < 0 ? Mathf.Max(dx * dx * dx, -dy) : Mathf.Sqrt(dx * dx + dy * dy); open = Mathf.Min(open, (d - 1) * Mathf.Min(r.w, r.h) - rough * (dy < -.5f ? .5f : 1));
                }
                foreach (var (a, b, r) in nearW) { var ab = b - a; float t = Mathf.Clamp01(((x - a.x) * ab.x + (y - a.y) * ab.y) / ab.sqrMagnitude), dx = x - a.x - ab.x * t, dy = y - a.y - ab.y * t; open = Mathf.Min(open, Mathf.Sqrt(dx * dx + dy * dy) - r + rough * .45f); }
                bool edge = y >= y1 - 9 || x >= x1 - 5; if (open < 0 && !edge) continue;
                float kind = Vein(x, y, veins < 0 ? dice : veins), dxr = (x - damp.x) / (damp.w + 22), dyr = (y - damp.y) / (damp.h + 22);
                bool rots = open < 4 + 9 * Skin.Value(x, y, 30, 30, dice + 5) && dxr * dxr + dyr * dyr < 1 && Skin.Value(x, y, 40, 34, dice + 6) > .34f;
                made[v * wide + u] = (byte)(rots ? Mat.Fungus : Stone(kind));
            }
        });
        // (a crumb of stone that is joined to nothing does not stay up)
        const int Crumb = 1500; var seen = new bool[wide * tall]; var part = new List<int>();
        for (int s = 0; s < made.Length; s++)
        {
            if (made[s] == 0 || seen[s]) continue; part.Clear(); part.Add(s); seen[s] = true; void Look(int i) { if (made[i] != 0 && !seen[i]) { seen[i] = true; part.Add(i); } }
            for (int n = 0; n < part.Count; n++) { int i = part[n], u = i % wide; if (u > 0) Look(i - 1); if (u < wide - 1) Look(i + 1); if (i >= wide) Look(i - wide); if (i < made.Length - wide) Look(i + wide); }
            if (part.Count < Crumb && !part.Exists(i => i < wide)) foreach (int i in part) made[i] = 0;
        }
        for (int v = 0; v < tall; v++) for (int u = 0; u < wide; u++) if (H > 484) grid.Found(x0 + u, y0 + v, (Mat)made[v * wide + u]); else grid.Set(x0 + u, y0 + v, (Mat)made[v * wide + u]);
    }
}
