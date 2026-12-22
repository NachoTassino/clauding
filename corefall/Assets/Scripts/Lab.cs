using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// The physics lab: small worlds set up on purpose and drawn cell by cell (no lighting), one row per experiment, one picture
// per moment. `--physics <png>` writes the sheet; the self-test runs the same worlds and measures them.
public static class Lab
{
    public class Run
    {
        public string name; public World w; public Action<int> feed; public int[] frames; public int tick;     // tick: 1/60 s
        public void Advance(int to)
        {
            for (; tick < to; tick++)
            {
                feed?.Invoke(tick);
                if (tick % 2 == 0) w.Step();
                w.Fly(1f / 60); w.Roll(1f / 60);
            }
        }
    }

    public static World Basin(int cw, int ch, int floor = 3)
    {
        var w = new World(cw, ch, 11);
        w.Fill(0, 0, 0, cw - 1, floor, 0, Mat.Rock); w.Fill(0, 0, 0, 1, ch - 1, 0, Mat.Hull); w.Fill(cw - 2, 0, 0, cw - 1, ch - 1, 0, Mat.Hull);
        return w;
    }

    // a stream poured into a basin that holds a little of the same liquid
    public static Run Stream(string name, Mat m, int[] frames)
    {
        var w = Basin(64, 48);
        w.Fill(2, 4, 0, 61, 5, 0, m);
        w.WakeAll();
        return new Run { name = name, w = w, frames = frames, feed = t => { if (t % 2 == 0) { w.Set(31, 46, 0, m); w.Set(32, 46, 0, m); } } };
    }

    public static Run Slab(string name, Mat m, int[] frames)
    {
        var w = Basin(64, 48);
        w.Fill(26, 26, 0, 37, 40, 0, m); w.WakeAll();
        return new Run { name = name, w = w, frames = frames };
    }

    public static Run Heap(string name, Mat m, int[] frames)
    {
        var w = Basin(64, 48);
        return new Run { name = name, w = w, frames = frames, feed = t => { if (t % 2 == 0 && t < 400) { w.Set(31, 46, 0, m); w.Set(32, 46, 0, m); } } };
    }

    // a brittle slab (ice, rust on top) on a rock pillar; the pillar is blasted away and the slab falls `drop` cells
    public static Run Slabfall(string name, int drop, int[] frames)
    {
        var w = new World(64, 24 + drop, 5);
        w.Fill(0, 0, 0, 63, 3, 0, Mat.Rock); w.Fill(0, 0, 0, 1, w.H - 1, 0, Mat.Hull); w.Fill(62, 0, 0, 63, w.H - 1, 0, Mat.Hull); w.Fill(0, w.H - 2, 0, 63, w.H - 1, 0, Mat.Hull);
        int top = 4 + drop;
        w.Fill(30, 4, 0, 32, top, 0, Mat.Rock);              // the pillar
        w.Fill(16, top + 1, 0, 47, top + 6, 0, Mat.Ice);      // the slab
        w.Fill(16, top + 7, 0, 47, top + 8, 0, Mat.Rust);
        w.WakeAll();
        var run = new Run { name = name, w = w, frames = frames };
        run.feed = t => { if (t == 6) for (int y = 4; y <= top; y += 3) w.Carve(World.Center(31, y, 0), 3 * World.S, 11); };      // the whole pillar goes
        return run;
    }

    public static Color32 Colour(Mat m)
    {
        if (m == Mat.Air) return new Color32(6, 6, 10, 255);
        var c = World.Info[(int)m].color; c.a = 1;
        return (Color32)Color.Lerp(new Color(.02f, .02f, .04f), c, Mathf.Clamp01(.35f + c.maxColorComponent * .9f));
    }

    public static void Draw(Run r, Color32[] pix, int stride, int ox, int oy, int scale)
    {
        var w = r.w; var list = new List<(int x, int y, Mat m)>();
        void Dot(int x, int y, Color32 c)
        {
            if (x < 0 || y < 0 || x >= w.W || y >= w.H) return;
            for (int a = 0; a < scale; a++) for (int b = 0; b < scale; b++) pix[(oy + y * scale + b) * stride + ox + x * scale + a] = c;
        }
        for (int y = 0; y < w.H; y++) for (int x = 0; x < w.W; x++) { var m = w.Get(x, y, 0); Dot(x, y, Colour(m == Mat.Air ? w.Streak(x, y) : m)); }      // streaks as the game draws them
        foreach (var f in w.Flyers) Dot(World.C(f.pos.x), World.C(f.pos.y), Colour(f.m));
        foreach (var k in w.Chunks) { w.Raster(k, k.angle, list); foreach (var (x, y, m) in list) Dot(x, y, Colour(m)); }
    }

    public static void Sheet(string path)
    {
        const int scale = 3, frame = 5;
        var runs = new List<Run> {
            Slab("tank burst: water", Mat.Water, new[] { 8, 20, 36, 60, 120 }),
            Slab("tank burst: sludge", Mat.Sludge, new[] { 8, 20, 36, 60, 120 }),
            Stream("water stream", Mat.Water, new[] { 30, 70, 110, 170, 300 }),
            Stream("oil stream", Mat.Oil, new[] { 30, 70, 110, 170, 300 }),
            Stream("sludge stream", Mat.Sludge, new[] { 30, 70, 110, 170, 300 }),
            Stream("slag stream", Mat.Lava, new[] { 30, 70, 110, 170, 300 }),
            Heap("sand heap", Mat.Sand, new[] { 40, 100, 180, 280, 420 }),
            Heap("rubble heap", Mat.Rubble, new[] { 40, 100, 180, 280, 420 }),
            Slabfall("slab, short fall", 14, new[] { 10, 24, 40, 60, 110 }),
            Slabfall("slab, long fall", 56, new[] { 14, 40, 60, 80, 130 }),
        };
        int cw = 64 * scale + 4, rowH = 0; foreach (var r in runs) rowH = Mathf.Max(rowH, r.w.H * scale + 4);
        int width = cw * frame, height = rowH * runs.Count;
        var pix = new Color32[width * height];
        for (int i = 0; i < pix.Length; i++) pix[i] = new Color32(28, 28, 36, 255);
        for (int row = 0; row < runs.Count; row++)
        {
            var r = runs[row];
            for (int f = 0; f < frame; f++)
            {
                r.Advance(r.frames[f]);
                Draw(r, pix, width, f * cw + 2, (runs.Count - 1 - row) * rowH + 2, scale);
            }
        }
        var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.SetPixels32(pix); tex.Apply();
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.Destroy(tex);
    }
}
