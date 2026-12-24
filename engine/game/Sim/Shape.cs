using System;
using System.Collections.Generic;

namespace Core
{
    // The pixel drawing of a rigid body. Its pixels are what collides, what floats and what can be cut apart.
    public sealed class Shape
    {
        public readonly int W, H;
        public readonly bool[] full;
        public readonly byte[] tone;              // each pixel keeps its own shade wherever the body goes
        public readonly byte[] burn;              // and its own fire, as Cells.life has it
        public readonly byte[] charge;            // and electricity, as Cells.charge
        public readonly float[] warmth;           // and how hot it is, as Cells.warmth
        public readonly byte[] made;              // and of slag, what metal it was, as Cells.made
        public int Count { get; private set; }
        public float Mx, My;                      // centre of mass, in pixels from the bottom left corner

        public Shape(int w, int h)
        {
            W = w; H = h; full = new bool[w * h]; tone = new byte[w * h]; burn = new byte[w * h]; charge = new byte[w * h]; made = new byte[w * h]; warmth = new float[w * h];
        }

        public void Add(int x, int y, byte shade) { if (!full[y * W + x]) Count++; full[y * W + x] = true; tone[y * W + x] = shade; }
        public void Remove(int x, int y) { if (full[y * W + x]) Count--; full[y * W + x] = false; }
        public bool Has(int x, int y) => x >= 0 && y >= 0 && x < W && y < H && full[y * W + x];

        public void Weigh()
        {
            double x = 0, y = 0;
            for (int v = 0; v < H; v++)
                for (int u = 0; u < W; u++)
                    if (full[v * W + u]) { x += u + .5; y += v + .5; }
            Mx = (float)(x / Math.Max(1, Count)); My = (float)(y / Math.Max(1, Count));
        }

        // the connected parts, each on its own canvas; (x, y) is where that canvas sat in this one
        public List<(Shape part, int x, int y)> Parts()
        {
            var parts = new List<(Shape, int, int)>();
            var seen = new bool[full.Length];
            var todo = new Stack<int>();
            var cells = new List<int>();
            for (int start = 0; start < full.Length; start++)
            {
                if (!full[start] || seen[start]) continue;
                cells.Clear(); todo.Push(start); seen[start] = true;
                int x0 = W, y0 = H, x1 = 0, y1 = 0;
                while (todo.Count > 0)
                {
                    int i = todo.Pop(), x = i % W, y = i / W;
                    cells.Add(i);
                    x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y);
                    void Look(int u, int v) { int j = v * W + u; if (Has(u, v) && !seen[j]) { seen[j] = true; todo.Push(j); } }
                    Look(x - 1, y); Look(x + 1, y); Look(x, y - 1); Look(x, y + 1);
                }
                var part = new Shape(x1 - x0 + 1, y1 - y0 + 1);
                foreach (var i in cells)
                {
                    part.Add(i % W - x0, i / W - y0, tone[i]);
                    int j = (i / W - y0) * part.W + i % W - x0;
                    part.burn[j] = burn[i]; part.charge[j] = charge[i]; part.made[j] = made[i]; part.warmth[j] = warmth[i];
                }
                part.Weigh();
                parts.Add((part, x0, y0));
            }
            return parts;
        }

        // the fewest rectangles this greedy way finds that cover exactly what `solid` says in the area: runs along each row,
        // joined with the run below when both begin and end alike
        public static List<(int x, int y, int w, int h)> Cover(Func<int, int, bool> solid, int x0, int y0, int x1, int y1)
        {
            var done = new List<(int x, int y, int w, int h)>();
            var open = new Dictionary<(int, int), (int x, int y, int w, int h)>();
            var row = new Dictionary<(int, int), (int x, int y, int w, int h)>();
            for (int y = y0; y <= y1 + 1; y++)
            {
                row.Clear();
                for (int x = x0; y <= y1 && x <= x1; x++)
                {
                    if (!solid(x, y)) continue;
                    int from = x;
                    while (x + 1 <= x1 && solid(x + 1, y)) x++;
                    var key = (from, x);
                    if (open.TryGetValue(key, out var r)) { open.Remove(key); row[key] = (r.x, r.y, r.w, r.h + 1); }
                    else row[key] = (from, y, x - from + 1, 1);
                }
                done.AddRange(open.Values);
                open.Clear();
                foreach (var pair in row) open[pair.Key] = pair.Value;
            }
            return done;
        }
    }
}
