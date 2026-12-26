using System;
using System.Collections.Generic;

namespace Core
{
    // Communicating vessels. A cell only falls and runs sideways, so by itself liquid never rises on the far side of an obstacle.
    // Here the whole grid is swept to learn which liquid is joined with which, and at what heights its open surfaces stand; then
    // some goes over from the higher ones to the lower. What floats reads its level from the same sweep.
    public sealed partial class Cells
    {
        public readonly bool[] held;             // the cells an object has written: a solid, but not terrain

        public bool Holds(int x, int y) => In(x, y) && held[y * W + x];

        // a stretch of open surface along which the liquid can run freely by itself
        public sealed class Surface
        {
            public Mat what;
            public int node;                                        // what it is joined to (see Joined)
            public readonly List<(int x, int top)> columns = new List<(int x, int top)>();
            public float level;                                     // the mean height it stands at
            public bool above, below;                               // it lies on top of an object, or in a hollow under one
            public int room;                                        // cells it may be given in this round: as many as stay between its walls, none in the open
            public float loose;                                     // ...and the cells that will come down from there, or go to fill it
        }
        public readonly List<Surface> surfaces = new List<Surface>();

        // Which cells are joined, and from what height: swept from the bottom up, two parts are joined at the row where they first
        // meet. A tree whose links carry that row; `Joined` climbs only the links up to a height
        readonly int[] node;                     // travels with the cell until the next survey; 0: not known, or not liquid
        readonly List<int> parent = new List<int>(), since = new List<int>(), size = new List<int>();
        readonly int[] spot;                     // 1 + the place in `spots` of the surface cell here
        readonly List<(int x, int y)> spots = new List<(int x, int y)>();
        readonly List<int> stretch = new List<int>();

        // (a number of a survey before the last says nothing: there may not be as many now)
        public int Joined(int n, int height) { if ((uint)n >= (uint)parent.Count) return 0; while (parent[n] != n && since[n] <= height) n = parent[n]; return n; }
        public int NodeAt(int x, int y) { if (!In(x, y)) return 0; int n = node[y * W + x]; return (uint)n < (uint)parent.Count ? n : 0; }

        void Join(int a, int b, int row)
        {
            a = Joined(a, row); b = Joined(b, row);
            if (a == b) return;
            if (size[a] > size[b]) (a, b) = (b, a);
            parent[a] = b; since[a] = row; size[b] += size[a];
        }

        int Stretch(int s) { while (stretch[s] != s) s = stretch[s] = stretch[stretch[s]]; return s; }

        // the blocks with any liquid in them, or him, who joins what is on both sides of him: the survey goes through no others. Looked
        // for all at once, as most of a large room has none
        readonly bool[] wets;
        // whether there is any liquid that has been surveyed in the blocks that these cells take, or in those within a step of them
        public bool Wet(int x0, int y0, int x1, int y1)
        {
            int a = Math.Max(0, x0 - 8) / Block, z = Math.Min(W - 1, x1 + 8) / Block, low = Math.Max(0, y0 - 8) / Block, top = Math.Min(H - 1, y1 + 8) / Block;
            for (int y = low; y <= top; y++) for (int x = a; x <= z; x++) if (wets[y * bw + x]) return true; return false;
        }
        void Wets()
        {
            int since = surveyed; surveyed = steps;
            System.Threading.Tasks.Parallel.For(0, bh, by =>
            {
            for (int bx = 0; bx < bw; bx++)
            {
                int at = by * bw + bx; if (touched[at] < since && (live[at] ? !fresh[at] : !wets[at])) continue;
                int x0 = bx * Block, x1 = Math.Min(x0 + Block, W), y0 = by * Block, y1 = Math.Min(y0 + Block, H), k = by * bw + bx;
                bool wet = false; fresh[k] = false;
                for (int y = y0; y < y1 && !wet && live[k]; y++) for (int i = y * W + x0, end = y * W + x1; i < end; i++) if (Kinds[mat[i]] == Kind.Liquid || mat[i] == (byte)Mat.Actor) { wet = true; break; }
                // (into one that waits something may have run from beside it, with a number of the last time: whoever looks from there must not find it)
                if (!wet && (wets[k] || !live[k])) for (int y = y0; y < y1; y++) Array.Clear(node, y * W + x0, x1 - x0);
                wets[k] = wet;
            }
            });
        }

        void Survey()
        {
            parent.Clear(); since.Clear(); size.Clear(); parent.Add(0); since.Add(0); size.Add(0);
            foreach (var (x, y) in spots) spot[y * W + x] = 0;
            spots.Clear(); stretch.Clear(); surfaces.Clear();

            Wets();
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    if (x % Block == 0 && !wets[y / Block * bw + x / Block]) { x += Block - 1; continue; }
                    int i = y * W + x;
                    byte m = mat[i];
                    if (m == 0) { node[i] = 0; continue; }          // most of the room
                    // well inside a pool, the most of it: what the rest of this comes to there, with much less to ask
                    if (x > 0 && y > 0 && y + 1 < H && mat[i - 1] == m && mat[i - W] == m && mat[i + W] == m && node[i - 1] != 0 && node[i - 1] == node[i - W] && Math.Abs(vy[i]) <= 1) { node[i] = node[i - 1]; continue; }
                    // a stream in full fall joins nothing; what only stirs, or seeps down a gap, does
                    // (the player does not stop it: he is not as deep as the world)
                    bool he = m == (byte)Mat.Actor;
                    if (!he && (KindOf(m) != Kind.Liquid || Math.Abs(vy[i]) > 1)) { node[i] = 0; continue; }
                    int under = y > 0 && (he || Alike(mat[i - W], m) || mat[i - W] == (byte)Mat.Actor) ? node[i - W] : 0;
                    int beside = x > 0 && (he || Alike(mat[i - 1], m) || mat[i - 1] == (byte)Mat.Actor) ? node[i - 1] : 0;
                    if (under == 0 && beside == 0) { under = parent.Count; parent.Add(under); since.Add(0); size.Add(1); }
                    else if (under == 0) under = beside;
                    else if (beside != 0 && beside != under) Join(under, beside, y);
                    node[i] = under;
                    if (!he && !(m == (byte)Mat.Cement && life[i] < 150) && Math.Abs(vy[i]) <= Moving && y + 1 < H && mat[i + W] != m && Yields(m, x, y + 1)) { stretch.Add(spots.Count); spots.Add((x, y)); spot[i] = spots.Count; }
                }

            // side by side, or down a drop with nothing in the way, it is one stretch: the liquid sees to that itself
            for (int s = 0; s < spots.Count; s++)
            {
                var (x, y) = spots[s];
                byte m = mat[y * W + x];
                for (int X = x - 1; X <= x + 1; X += 2)
                {
                    int Y = y;
                    while (Y > 0 && Yields(m, X, Y)) Y--;
                    int other = In(X, Y) && mat[Y * W + X] == m ? spot[Y * W + X] : 0;
                    if (other != 0) stretch[Stretch(s)] = Stretch(other - 1);
                }
            }

            var found = new Dictionary<int, Surface>();
            for (int s = 0; s < spots.Count; s++)
            {
                var (x, y) = spots[s];
                int root = Stretch(s);
                if (!found.TryGetValue(root, out var f)) { found[root] = f = new Surface { what = (Mat)mat[y * W + x], node = node[y * W + x] }; surfaces.Add(f); }
                f.columns.Add((x, y)); f.level += y + 1;
            }
            foreach (var f in surfaces)
            {
                f.level /= f.columns.Count;
                var (first, last) = (f.columns[0], f.columns[0]);
                foreach (var c in f.columns) { if (c.x < first.x) first = c; if (c.x > last.x) last = c; }
                int walls = 0;
                while (walls < 24 && !Open(first.x - 1, first.top + walls + 1) && !Open(last.x + 1, last.top + walls + 1)) walls++;
                // walls that open out from here, as those of a funnel, hold it too: it is given a row at a time, and spreads over the ledge
                if (walls == 0 && Ends(first.x, first.top, -1) && Ends(last.x, last.top, 1)) walls = 1;
                f.room = Math.Min(24, walls * f.columns.Count);
                int above = 0, below = 0, lying = 0, hollow = 0;
                foreach (var (x, y) in f.columns)
                {
                    int v = y; while (v > 0 && v > y - 24 && mat[v * W + x] == (byte)f.what) v--;
                    if (held[v * W + x]) { above++; lying += y - v; }
                    v = y + 1; while (v < H - 1 && v < y + 8 && Open(x, v)) v++;
                    if (held[v * W + x]) { below++; hollow += v - y - 1; }
                }
                f.above = above * 2 > f.columns.Count; f.below = below * 2 > f.columns.Count;
                f.loose = f.below ? -hollow : f.above ? lying : 0;
            }
        }

        // whether a surface comes to a wall on that side (a solid one: not the same puddle, higher there), along solid ground if it does not reach it yet
        bool Ends(int x, int y, int way)
        {
            for (int n = 0; n < 60; n++) { x += way; if (!Open(x, y)) return !In(x, y) || Kinds[mat[y * W + x]] == Kind.Static; if (y == 0 || Kinds[mat[(y - 1) * W + x]] != Kind.Static) return false; }
            return false;
        }

        // from each stretch of surface to the lowest one it is joined to under its own height
        void Even()
        {
            var groups = new Dictionary<(int, Mat), List<Surface>>();
            foreach (var f in surfaces)
            {
                var key = (Joined(f.node, H), f.what);
                if (!groups.TryGetValue(key, out var g)) groups[key] = g = new List<Surface>();
                g.Add(f);
            }
            foreach (var g in groups.Values)
            {
                if (g.Count < 2) continue;
                g.Sort((a, b) => a.level.CompareTo(b.level));
                for (int i = g.Count - 1; i > 0; i--)
                {
                    var from = g[i];
                    int height = (int)Math.Ceiling(from.level), root = Joined(from.node, height);
                    for (int k = 0; k < i; k++)
                    {
                        var to = g[k];
                        // a drop of a wave is joined to the rest as well, but it stands in the open: fed, it would shoot up as a spike
                        if (to.room <= 0 || Joined(to.node, height) != root) continue;
                        // what would have to go over for both to stand alike; a quarter of it now, less of what is thick
                        float amount = (from.level - to.level) * from.columns.Count * to.columns.Count / (from.columns.Count + to.columns.Count);
                        if (amount < 1) break;
                        int cells = (int)Math.Max(1, Math.Min(to.room, amount * .25f * (1 - Material.All[(int)from.what].viscosity)));
                        to.room -= cells;
                        Pour(from, to, cells);
                        break;
                    }
                }
            }
        }

        void Pour(Surface from, Surface to, int cells)
        {
            for (; cells > 0 && from.columns.Count > 0; cells--)
            {
                int a = 0, b = 0;
                for (int i = 1; i < from.columns.Count; i++) if (from.columns[i].top > from.columns[a].top) a = i;
                for (int i = 1; i < to.columns.Count; i++) if (to.columns[i].top < to.columns[b].top) b = i;
                var (x, y) = from.columns[a]; var (X, Y) = to.columns[b];
                if (y <= Y + 1 || Get(x, y) != from.what || !Yields((byte)from.what, X, Y + 1)) return;
                Carry(x, y, X, Y + 1, 0, 0);
                to.columns[b] = (X, Y + 1);
                if (Get(x, y - 1) == from.what) from.columns[a] = (x, y - 1); else from.columns.RemoveAt(a);
            }
        }
    }
}
