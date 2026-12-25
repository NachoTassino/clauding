using System;
using System.Collections.Generic;

namespace Core
{
    // The falling-sand grid: one cell is one pixel, y grows upwards. Every cell of loose matter keeps a velocity: gravity adds to it,
    // a hard landing turns it sideways and into a liquid, and it is passed on to what it bumps. Matter only changes places, so none
    // of it is made or lost.
    // Only blocks of 64 x 64 where something changed are computed, and within them only the rectangle that changed.
    // shortcut: one thread; run the blocks in a checkerboard on several when a room bigger than a screen needs it.
    public sealed partial class Cells
    {
        public const int Block = 64;
        public const float Pull = 350f / 3600;   // gravity, the same for everything: 350 cells/s2 (Noita) in cells per step per step
        const float Fastest = 8;                 // cells a step: nothing falls faster
        const float Upmost = 2.3f;               // thrown-up speed is capped at this, times how much of the blow got through (Kick)
        const float Widest = 4;                  // ...or runs sideways faster than this
        const float Strike = 2;                  // a landing this fast is a blow
        const float Plunge = 1;                  // speed it takes to push into another liquid
        const float Moving = .01f;               // faster than this, a cell is in motion: not part of a surface at rest
        const int Sight = 48;                    // how far a liquid looks sideways for somewhere lower
        const byte Restless = 250;               // steps a liquid with nowhere to fall keeps wandering on a level before it settles

        public int Passed { get; private set; }     // cells of liquid that went through the player in the last step, to the right less to the left

        public readonly int W, H;
        public readonly byte[] mat, shade;       // shade: this grain's own tone, which travels with it
        readonly float[] vx, vy;                 // cells a step; vy grows upwards
        readonly byte[] stamp, roamed;
        readonly bool[] alone;                   // came off a support by itself, so it rounds its own way (see Fall)
        readonly sbyte[] side;                   // which way a liquid last ran
        byte frame; int steps;
        bool unread;                             // something changed since the last survey (see Levels): also what came to rest at once
        float phase;                             // this step's rounding, the same for every cell, so what falls together stays together
        uint seed;

        struct Rect { public int x0, y0, x1, y1; public bool Empty => x1 < x0; public static Rect None => new Rect { x0 = int.MaxValue, y0 = int.MaxValue, x1 = -1, y1 = -1 }; }
        readonly int bw, bh;
        readonly int[] touched; int surveyed = -1, sought = -1;      // the step in which each block last changed; and those of the last looks for liquids and for heat: what has not changed since is as it was
        Rect[] now, next;

        public Cells(int w, int h, uint seed = 1)
        {
            W = w; H = h; this.seed = seed | 1;
            mat = new byte[w * h]; shade = new byte[w * h]; vx = new float[w * h]; vy = new float[w * h];
            life = new byte[w * h]; charge = new byte[w * h]; stamp = new byte[w * h]; roamed = new byte[w * h]; side = new sbyte[w * h]; alone = new bool[w * h];
            warmth = new float[w * h]; warmer = new float[w * h]; made = new byte[w * h]; lay = new int[w * h]; held = new bool[w * h]; calm = new bool[w * h]; seen = new int[w * h]; node = new int[w * h]; spot = new int[w * h];
            bw = (w + Block - 1) / Block; bh = (h + Block - 1) / Block;
            warmed = new bool[bw * bh]; near = new bool[bw * bh]; ripe = new List<(int i, bool melts)>[bw * bh]; for (int i = 0; i < ripe.Length; i++) ripe[i] = new List<(int i, bool melts)>();
            spared = new Marks(W * H); behind = new Marks(W * H); touched = new int[bw * bh]; wets = new bool[bw * bh]; now = new Rect[bw * bh]; next = new Rect[bw * bh];
            for (int i = 0; i < now.Length; i++) now[i] = next[i] = Rect.None;
            for (int i = 0; i < shade.Length; i++) shade[i] = (byte)Roll();
        }

        uint Roll() { seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5; return seed; }
        float Chance() => (Roll() & 0xffff) / 65536f;
        int Whole(float v) => (int)(v + phase);

        public bool In(int x, int y) => x >= 0 && y >= 0 && x < W && y < H;
        public Mat Get(int x, int y) => In(x, y) ? (Mat)mat[y * W + x] : Mat.Rock;
        // nothing in the way of matter: air, or a gas or a flame, which change places with what comes
        bool Open(int x, int y)
        {
            return x >= 0 && y >= 0 && x < W && y < H && Opens[mat[y * W + x]];
        }
        // the columns of the table read for every cell of every step, flat: a row of it is much slower to reach
        static readonly Kind[] Kinds = Array.ConvertAll(Material.All, m => m.kind);
        static readonly float[] Weights = Array.ConvertAll(Material.All, m => m.density);
        static readonly bool[] Opens = Array.ConvertAll(Material.All, m => m.kind == Kind.Empty || m.kind == Kind.Gas || m.kind == Kind.Energy);
        static readonly int[] Resists = Array.ConvertAll(Material.All, m => m.resists);
        static readonly byte[] Lasts = Array.ConvertAll(Material.All, m => m.lasts);
        static Kind KindOf(byte m) => Kinds[m];

        // for whoever draws it: a picture of 512 x 512 of the shades of a powder. Each grain takes the shade of where it came to be, and carries it along (but for the last of it, that is by lot: by its shade each grain also falls its own way, see Fall)
        public static readonly byte[][] Looks = new byte[256][];

        public void Set(int x, int y, Mat m)
        {
            if (!In(x, y)) return;
            int i = y * W + x;
            made[i] = Keeps[(int)m] ? Keeps[mat[i]] && made[i] != 0 ? made[i] : Origin(mat[i]) : (byte)0;
            if (Carries[(int)m] <= 0) warmth[i] = 0;
            mat[i] = (byte)m; shade[i] = (byte)Roll(); if (Looks[(int)m] is byte[] look) shade[i] = (byte)(look[(y & 511) << 9 | x & 511] & ~3 | shade[i] & 3); vx[i] = vy[i] = 0; side[i] = 0; roamed[i] = 0; alone[i] = false; node[i] = 0; charge[i] = 0;
            ref readonly var info = ref Material.All[(int)m];
            life[i] = info.life == 0 ? (byte)0 : (byte)(info.life + Roll() % info.spread);
            Wake(x, y);
            Mark(x - Sight, y, x + Sight, y + 1);
        }

        // the same for what stands and has nothing to say to what is about it: to make a room, thousands of cells at a time
        public void Found(int x, int y, Mat m) { int i = y * W + x; mat[i] = (byte)m; shade[i] = (byte)(x * 374761393 + y * 668265263 >> 13); made[i] = 0; charge[i] = life[i] = 0; node[i] = 0; warmth[i] = 0; }

        public int Count(Mat m) { int n = 0; foreach (var c in mat) if (c == (byte)m) n++; return n; }
        // whether anything has changed in a block since the step before the last
        // whether nothing has changed since the last step in the blocks that these cells take, nor is about to, nor is there any heat
        public bool Calm(int x0, int y0, int x1, int y1)
        {
            for (int y = y0 / Block; y <= y1 / Block; y++) for (int x = x0 / Block; x <= x1 / Block; x++) { int b = y * bw + x; if (Stirred(b) || touched[b] >= steps - 1 || near[b]) return false; }
            return true;
        }
        public bool Stirred(int block) => !now[block].Empty || !next[block].Empty;
        public int Awake { get { int n = 0; foreach (var r in next) if (!r.Empty) n++; return n; } }

        // what the player needs to know of the grid, and how it moves matter out of its way
        public Kind KindAt(int x, int y) => In(x, y) ? KindOf(mat[y * W + x]) : Kind.Static;
        // cells a step a liquid cell is running sideways: what a blow gave it, or one cell while it runs for somewhere lower
        public float FlowAt(int x, int y) { if (!In(x, y)) return 0; int i = y * W + x; return vx[i] + (roamed[i] == 0 ? side[i] : 0); }

        // the matter at (x, y) and at (X, Y) change places, and the one that lands at (X, Y) leaves with this velocity
        public void Carry(int x, int y, int X, int Y, float sideways, float up)
        {
            if (!In(x, y) || !In(X, Y)) return;
            int b = Swap(x, y, X, Y);
            vx[b] = sideways; vy[b] = up; side[b] = 0; roamed[b] = 0; alone[b] = false;
        }

        public void Set(int x, int y, Mat m, byte tone) { Set(x, y, m); if (In(x, y)) shade[y * W + x] = tone; }

        readonly int[] seen;                     // the last search that came by each cell
        int tour;
        int[] trail;                             // where that search still has to go
        const float Splashing = 200f / 60;       // only a hit faster than the player runs throws drops
        const float Highest = 1.8f;              // ...and none rises faster than this

        // Something solid is about to take the cells `taken`, having just left the cells `left` (already empty). The loose matter
        // there changes places with the cells left, or else comes out on the nearest open surface: none of it is erased. Gas and
        // flames go to any cell left, or straight up.
        // False when there is no room for all of it. With `seals`, liquid goes round it and never through; else it passes by
        public bool MakeRoom(List<(int x, int y)> taken, Func<int, int, bool> inside, List<(int x, int y)> left, int middle, float hit, bool seals)
        {
            // liquid at (X, Y) that the one at c can get to by going round: joined with it, or of its kind where nothing is known yet
            // (`root` is what the one at c is joined with, 0 when not known)
            bool Kin(int root, byte what, int X, int Y)
            {
                if (X < 0 || Y < 0 || X >= W || Y >= H || mat[Y * W + X] != what || inside(X, Y)) return false;
                if (root == 0) return true;
                int b = node[Y * W + X];
                return b != 0 && root == Joined(b, H);
            }
            var homeless = new List<(int x, int y)>();
            int low = int.MaxValue, high = int.MinValue;
            var gas = new List<(int x, int y)>();
            // the cells left, row by row, so that the nearest is found without going through them all
            var rows = new Dictionary<int, List<int>>();
            int first = int.MaxValue;
            foreach (var (X, Y) in left)
            {
                if (!rows.TryGetValue(Y, out var row)) rows[Y] = row = new List<int>();
                row.Add(X); first = Math.Min(first, Y);
            }
            foreach (var c in taken) if (KindAt(c.x, c.y) == Kind.Powder) PushOut(c.x, c.y, inside);
            foreach (var c in taken)
            {
                low = Math.Min(low, c.y); high = Math.Max(high, c.y);
                var kind = KindAt(c.x, c.y);
                if (kind == Kind.Gas || kind == Kind.Energy) gas.Add(c);
                if (kind != Kind.Liquid && kind != Kind.Powder) continue;
                // liquid goes round to a cell just left, if it is joined with what touches it: the same row first
                // While it moves it is not known what it is joined with: then what lies on the object is lifted first
                byte what = mat[c.y * W + c.x];
                int root = seals && NodeAt(c.x, c.y) != 0 ? Joined(NodeAt(c.x, c.y), H) : 0;
                if (seals && root == 0 && Raise(c.x, c.y, inside)) continue;
                List<int> found = null; int best = -1, at = 0;
                for (int away = 0; best < 0 && (away <= 2 || c.y - away >= first); away++)
                    for (int up = 1; up >= -1; up -= 2)
                    {
                        at = c.y + up * away;
                        // not heaped up behind: more than two rows higher, it looks for the surface instead
                        if (up > 0 && away > 2 || !rows.TryGetValue(at, out found)) continue;
                        for (int i = 0, off = int.MaxValue; i < found.Count; i++)
                        {
                            int X = found[i], d = Math.Abs(X - c.x);
                            if (d < off && (Kin(root, what, X, at - 1) || Kin(root, what, X - 1, at) || Kin(root, what, X + 1, at) || Kin(root, what, X, at + 1))) { off = d; best = i; }
                        }
                        if (best >= 0) break;
                    }
                // far above, only into what is under the surface: left empty, that would go up through the liquid as a stripe of air
                if (best < 0 && root != 0)
                    foreach (var row in rows)
                    {
                        if (row.Key <= c.y + 2) continue;
                        for (int i = row.Value.Count - 1; i >= 0 && best < 0; i--) if (Kin(root, what, row.Value[i], row.Key + 1)) (best, at, found) = (i, row.Key, row.Value);
                        if (best >= 0) break;
                    }
                if (best < 0) { if (!seals || !Raise(c.x, c.y, inside)) homeless.Add(c); continue; }        // what lies on it is lifted
                Carry(c.x, c.y, found[best], at, 0, 0);
                found.RemoveAt(best);
            }
            // gas closes in behind, on its own row, as if he had not been there; a little of it is pushed on ahead. With nothing left
            // at its height, see below
            // (a cell he left may have been filled since from the side: only those still empty count)
            int spare = -homeless.Count;
            foreach (var row in rows.Values) spare += row.Count;
            bool Vacant(int Y, out int X)
            {
                X = 0;
                if (spare <= 0 || !rows.TryGetValue(Y, out var row)) return false;
                while (row.Count > 0 && Get(row[row.Count - 1], Y) != Mat.Air) { row.RemoveAt(row.Count - 1); spare--; }
                if (row.Count == 0) return false;
                X = row[row.Count - 1];
                return spare > 0;
            }
            void Use(int Y) { rows[Y].RemoveAt(rows[Y].Count - 1); spare--; }
            foreach (var c in gas)
            {
                int X = c.x, Y = c.y;
                if (Get(c.x, c.y) == Mat.Magnet)
                {
                    // a field is not swept along: it goes to where the thing was, or straight up, or what it holds would shake
                    foreach (int Y0 in rows.Keys) if (Vacant(Y0, out int X0)) { (X, Y) = (X0, Y0); Use(Y0); break; }
                    if (X == c.x && Y == c.y) { Y = high + 1; while (Y < H && Get(X, Y) != Mat.Air) Y++; }
                }
                else if (Vacant(c.y, out int back))
                {
                    int way = Math.Sign(c.x - back), ahead = c.x + way;
                    while (way != 0 && inside(ahead, c.y)) ahead += way;
                    if (way != 0 && Chance() < .25f && Get(ahead, c.y) == Mat.Air) X = ahead;
                    else { X = back; Use(c.y); }
                }
                else
                {
                    // out to the surface of the gas beside him, the lowest there is, as a pool rises round what steps into it
                    int best = high + 41;
                    for (int way = -1; way <= 1; way += 2)
                        for (int d = 1; d < 48; d++)
                        {
                            int u = c.x + way * d, v = c.y;
                            if (inside(u, v)) continue;
                            if (KindAt(u, v) == Kind.Static) break;
                            while (v < best && KindAt(u, v) == Kind.Gas) v++;
                            if (v < best && Get(u, v) == Mat.Air && !inside(u, v)) { best = v; X = u; }
                        }
                    // in a cloud there is no surface near: it closes in where he was, or else goes up
                    int behind = int.MaxValue, hole = 0;
                    foreach (int Y0 in rows.Keys) if (Y0 < behind && Vacant(Y0, out int X0)) (behind, hole) = (Y0, X0);
                    if (behind < best) { (X, Y) = (hole, behind); Use(behind); }
                    else if (best <= high + 40) Y = best;
                    else { X = c.x; Y = high + 1; while (Y < H && Get(X, Y) != Mat.Air) Y++; }
                }
                Carry(c.x, c.y, X, Y, 0, 0);
            }
            left.Clear();
            foreach (var row in rows) foreach (int X in row.Value) left.Add((X, row.Key));
            if (seals && homeless.Count == 0) Sink(left);
            if (homeless.Count == 0) return true;

            // out through the liquid to the nearest open surfaces, as many as there are cells to place
            tour++;
            // (it goes through thousands of cells for each object that moves in a liquid: hence the plain array for a queue)
            trail ??= new int[W * H];
            int head = 0, tail = 0;
            foreach (var (X, Y) in homeless) { seen[Y * W + X] = tour; trail[tail++] = Y * W + X; }
            var open = new List<(int x, int y)>();
            // onto liquid or ground: not on top of an object, nor on the tip of a thread of water climbing its own side
            bool Firm(int X, int Y) => !inside(X, Y) && Get(X, Y) != Mat.Air;
            int west = Math.Max(0, middle - 200), east = Math.Min(W - 1, middle + 200), bottom = Math.Max(0, low - 10), top = Math.Min(H - 1, high + 60);
            while (head < tail && open.Count < homeless.Count)
            {
                int at = trail[head++], Y = at / W, X = at - Y * W;
                for (int k = 0, ways = seals && inside(X, Y) ? 8 : 4; k < ways; k++)                 // up, right, left, down; and slantwise out of the corner of a vessel
                {
                    int u = X, v = Y;
                    if (k == 0) v++; else if (k == 1) u++; else if (k == 2) u--; else if (k == 3) v--; else { u += k < 6 ? 1 : -1; v += k % 2 == 0 ? 1 : -1; }
                    if (u < west || u > east || v < bottom || v > top) continue;
                    int j = v * W + u;
                    if (seen[j] == tour) continue;
                    seen[j] = tour;
                    byte there = mat[j];
                    var kind = Kinds[there];
                    if (kind == Kind.Static && seals) continue;
                    if (inside(u, v)) { if (!seals) trail[tail++] = j; }
                    else if (kind == Kind.Liquid) trail[tail++] = j;
                    else if (there == (byte)Mat.Air && Firm(u, v - 1) && !Holds(u, v - 1) && (Firm(u - 1, v - 1) || Firm(u + 1, v - 1))) open.Add((u, v));
                }
            }
            // always onto the lowest, so that narrow gaps fill evenly
            // (row by row: what is left over after one goes to the row above it)
            int next = 0;
            var levels = new List<int>[H + 1];
            void Free(int X, int Y) => (levels[Y] ??= new List<int>()).Add(X);
            int row0 = H;
            foreach (var (X, Y) in open) { Free(X, Y); row0 = Math.Min(row0, Y); }
            for (int v = row0, k = 0; next < homeless.Count && v < H; )
            {
                if (levels[v] == null || k == levels[v].Count) { v++; k = 0; continue; }
                int u = levels[v][k++];
                var from = homeless[next];
                float sideways = 0, up = 0;
                if (hit > Splashing && KindAt(from.x, from.y) == Kind.Liquid && Chance() < .7f)
                {
                    float thick = Math.Max(.05f, 1 - 1.5f * Material.All[(int)Get(from.x, from.y)].viscosity);
                    up = Math.Min(Highest, hit * (.2f + .3f * Chance()) * thick);
                    sideways = (u < middle ? -1 : 1) * hit * .2f * Chance() * thick;
                }
                Carry(from.x, from.y, u, v, sideways, up);
                if (Get(u, v + 1) == Mat.Air && !inside(u, v + 1)) Free(u, v + 1);
                next++;
            }
            // nowhere open: into whatever cells were just left
            for (int i = 0; next < homeless.Count && i < left.Count; i++)
                if (Get(left[i].x, left[i].y) == Mat.Air) { Carry(homeless[next].x, homeless[next].y, left[i].x, left[i].y, 0, 0); next++; }
            return next == homeless.Count;
        }

        // What rises leaves a row of nothing under it, in the liquid: that comes down from the surface it is joined with, or it would go up beside it as a stripe of air
        void Sink(List<(int x, int y)> left)
        {
            Surface from = null; int column = 0, root = 0;
            foreach (var (x, y) in left)
            {
                if (Get(x, y) != Mat.Air || !Holds(x, y + 1) && KindAt(x, y + 1) != Kind.Liquid || NodeAt(x, y - 1) == 0) continue;
                int now = Joined(NodeAt(x, y - 1), H);
                if (now != root) { root = now; column = 0; from = surfaces.Find(f => (byte)f.what == mat[(y - 1) * W + x] && f.level > y + 2 && Joined(f.node, H) == root); }
                for (; from != null && column < from.columns.Count; column++)
                {
                    var (X, top) = from.columns[column];
                    if (top <= y + 1 || Get(X, top) != from.what || Get(X, top + 1) != Mat.Air) continue;
                    Carry(X, top, x, y, 0, 0); column++; break;
                }
            }
        }

        // liquid met from below, nearer the top of the object than the bottom, comes out on top of what lies there. False when it was not
        bool Raise(int x, int y, Func<int, int, bool> inside)
        {
            int up = 1;
            for (; inside(x, y + up); up++) if (!inside(x, y - up) || !inside(x - up, y) || !inside(x + up, y)) return false;      // nor over a wall that comes at it from the side
            if (!inside(x, y - up)) return false;
            int Y = y + up;
            while (KindAt(x, Y) == Kind.Liquid) Y++;
            if (Get(x, Y) != Mat.Air) return false;
            Carry(x, y, x, Y, 0, 0);
            return true;
        }

        // a grain is pushed out on the side where it was met, the nearest one, and never through to the other: a plank that rises
        // under a heap lifts it. Where it comes out it changes places with the air or liquid beyond, past the grains in the way
        void PushOut(int x, int y, Func<int, int, bool> inside)
        {
            int best = int.MaxValue, X = x, Y = y;
            for (int k = 0; k < 4; k++)
            {
                int dx = k == 1 ? -1 : k == 2 ? 1 : 0, dy = k == 0 ? 1 : k == 3 ? -1 : 0, d = 1;
                while (inside(x + dx * d, y + dy * d)) d++;
                if (d >= best) continue;
                int e = d;
                while (KindAt(x + dx * e, y + dy * e) == Kind.Powder) e++;
                if (KindAt(x + dx * e, y + dy * e) == Kind.Static) continue;
                best = d; X = x + dx * e; Y = y + dy * e;
            }
            if (best < int.MaxValue) Carry(x, y, X, Y, 0, 0);
        }

        // the cell and what touches it must be looked at again next step
        public void Wake(int x, int y) => Mark(x - 1, y - 1, x + 1, y + 1);

        void Mark(int x0, int y0, int x1, int y1)
        {
            // written out, with no calls: it runs several times for every cell that moves
            if (x0 < 0) x0 = 0; if (y0 < 0) y0 = 0; if (x1 >= W) x1 = W - 1; if (y1 >= H) y1 = H - 1;
            if (x1 < 0 || y1 < 0) return;
            int bx1 = x1 / Block, by1 = y1 / Block;
            for (int by = y0 / Block; by <= by1; by++)
                for (int bx = x0 / Block; bx <= bx1; bx++)
                {
                    ref var r = ref next[by * bw + bx];
                    if (r.x0 <= x0 && r.x1 >= x1 && r.y0 <= y0 && r.y1 >= y1) continue;
                    touched[by * bw + bx] = steps; int left = bx * Block, right = left + Block - 1, low = by * Block, high = low + Block - 1;
                    if (left < x0) left = x0; if (right > x1) right = x1; if (low < y0) low = y0; if (high > y1) high = y1;
                    if (left < r.x0) r.x0 = left; if (right > r.x1) r.x1 = right;
                    if (low < r.y0) r.y0 = low; if (high > r.y1) r.y1 = high;
                }
        }

        public void Step()
        {
            // before the step has its number: what they move would pass for already moved in it, and hang there asleep
            unread |= Awake > 0;
            blasts.Clear();
            Detonate();
            // the stamps start over with the count, or one from 256 steps ago would pass for this step's and put its cell to sleep
            if (++frame == 0) { Array.Clear(stamp, 0, stamp.Length); frame = 1; }
            phase = frame * .618034f % 1;
            Passed = 0;
            judged = tour;
            var t = now; now = next; next = t;
            for (int i = 0; i < next.Length; i++) next[i] = Rect.None;
            bool leftward = (frame & 1) == 0;
            for (int y = 0; y < H; y++)                      // bottom up, so a falling body moves together
            {
                int row = y / Block * bw;
                for (int b = 0; b < bw; b++)
                {
                    var r = now[row + (leftward ? bw - 1 - b : b)];
                    if (r.Empty || y < r.y0 || y > r.y1) continue;
                    for (int k = 0; k <= r.x1 - r.x0; k++)
                    {
                        int x = leftward ? r.x1 - k : r.x0 + k, i = y * W + x;
                        if (stamp[i] == frame) continue;
                        if (calm[i] && Quiet(x, y, i)) continue;
                        if (charge[i] != 0) Charged(x, y, i);
                        if (life[i] != 0 && Material.All[mat[i]].burns != 0) Burn(x, y, i);
                        else if (life[i] != 0 && (mat[i] == (byte)Mat.Gunpowder || mat[i] == (byte)Mat.Sodium))
                        {
                            // its fuse is burning down
                            if (--life[i] == 0) { SetOff(x, y); continue; }
                            Wake(x, y);
                        }
                        else if (Crust(mat[i]))
                        {
                            if (life[i] != 0 && !held[i] && Adrift(x, y)) continue;
                            if (mat[i] == (byte)Mat.Ice) Ice(x, y);
                        }
                        if (mat[i] == (byte)Mat.Uranium || mat[i] == (byte)Mat.Diamond) Glows(x, y, i);
                        var kind = KindOf(mat[i]);
                        if (kind == Kind.Liquid && vx[i] == 0 && vy[i] == 0 && x > 0 && y > 0 && x < W - 1 && Still(i)) { side[i] = 0; alone[i] = false; continue; }
                        if (kind == Kind.Powder || kind == Kind.Liquid) Move(x, y, i, kind);
                        else if (kind == Kind.Energy) Energy(x, y, i);
                        else if (kind == Kind.Gas) Drift(x, y, i);
                    }
                }
            }
            Conduct();
            Flash();
            Attract();
            if (++steps % Beat == 0) Warm();
            if (steps % Look == 0) Pools();
            if ((frame & 1) == 0 && unread) { Survey(); Even(); unread = false; }
        }

        // may a cell of `m` take the place of what is at (x, y)? Empty always; a liquid lighter than it too
        bool Yields(byte m, int x, int y)
        {
            if (x < 0 || y < 0 || x >= W || y >= H) return false;
            var there = mat[y * W + x];
            return Opens[there] || there == (byte)Mat.Actor && Kinds[m] == Kind.Powder || there != m && Kinds[there] == Kind.Liquid && Weights[m] > Weights[there];
        }

        // powder falls through him, and covers him: nothing else does
        bool Free(Kind kind, int x, int y) => Open(x, y) || kind == Kind.Powder && In(x, y) && mat[y * W + x] == (byte)Mat.Actor;

        // the same liquid, for what it holds on to and what it levels with: brine is only water with something in it
        static bool Alike(byte a, byte b) => a == b || Wet((Mat)a) && Wet((Mat)b);

        int Swap(int x, int y, int X, int Y)
        {
            int a = y * W + x, b = Y * W + X;
            (mat[a], mat[b]) = (mat[b], mat[a]); (shade[a], shade[b]) = (shade[b], shade[a]); (made[a], made[b]) = (made[b], made[a]); (warmth[a], warmth[b]) = (warmth[b], warmth[a]);
            (vx[a], vx[b]) = (vx[b], vx[a]); (vy[a], vy[b]) = (vy[b], vy[a]);
            (side[a], side[b]) = (side[b], side[a]); (roamed[a], roamed[b]) = (roamed[b], roamed[a]); (alone[a], alone[b]) = (alone[b], alone[a]); (life[a], life[b]) = (life[b], life[a]);
            (node[a], node[b]) = (node[b], node[a]); (charge[a], charge[b]) = (charge[b], charge[a]);
            stamp[a] = stamp[b] = frame;
            // he is not moved by what comes into his cells: he gives them up, and takes them again when it goes (see Player.Hold)
            if (mat[a] == (byte)Mat.Actor) mat[a] = (byte)Mat.Air; else if (mat[b] == (byte)Mat.Actor) mat[b] = (byte)Mat.Air;
            Wake(x, y); Wake(X, Y);
            // the hole left behind may be the drop that liquid far along the row above was waiting for
            Mark(x - Sight, y, x + Sight, y + 1);
            return b;
        }

        // Where what would change by itself is kept as it is (a pool of cement, a chamber of gas): a cell there that touches only its own
        // or a wall does nothing at all, and sleeps. Whoever keeps it sees to the surface (see Room)
        public readonly bool[] calm;
        bool Quiet(int x, int y, int i)
        {
            if (x == 0 || y == 0 || x == W - 1 || y == H - 1 || vx[i] != 0 || vy[i] != 0 || charge[i] != 0 || OnFire(i)) return false;
            byte m = mat[i];
            bool Same(int j) => mat[j] == m || Kinds[mat[j]] == Kind.Static && !held[j] && mat[j] != (byte)Mat.Actor;
            return Same(i - 1) && Same(i + 1) && Same(i - W) && Same(i + W);
        }

        // deep in a liquid at rest, one that does nothing to its own, a cell can neither move nor be dragged: most of a pool is this
        bool Still(int i)
        {
            byte m = mat[i];
            return (m == (byte)Mat.Water || m == (byte)Mat.Oil || m == (byte)Mat.Mercury || m == (byte)Mat.Brine)
                && mat[i - W] == m && mat[i - 1] == m && mat[i + 1] == m && mat[i - W - 1] == m && mat[i - W + 1] == m
                && vx[i - W] == 0 && vx[i - 1] == 0 && vx[i + 1] == 0 && (i + W >= mat.Length || mat[i + W] != m || vx[i + W] == 0);
        }

        void Move(int x, int y, int i, Kind kind)
        {
            byte m = mat[i]; ref readonly var info = ref Material.All[m];
            if (Reacts(x, y, i, (Mat)m)) return;
            if (kind == Kind.Liquid) Share(x, y, i, info);
            vy[i] = Math.Max(vy[i] - Pull, -Fastest);

            if (vy[i] > 0) { Climb(x, y, i, kind); return; }
            float v = -vy[i];
            if (Free(kind, x, y - 1)) { Fall(x, y, i, kind, v); return; }

            byte under = y > 0 ? mat[i - W] : (byte)Mat.Rock;
            var beneath = KindOf(under);
            // into a liquid, its own kind or another, what comes fast enough goes in and pushes the liquid out of the way
            if (beneath == Kind.Liquid && v >= (Alike(under, m) ? Strike : Plunge)) { Dive(x, y, i, v); return; }
            if (v >= Strike) Land(x, y, i, v, beneath);
            vy[i] = 0; alone[i] = false;
            // cement stiffens as it sets: it still falls, but runs less and less
            if (m == (byte)Mat.Cement && Chance() * 200 > life[i]) { vx[i] = 0; return; }
            if (Glide(x, y, i, kind)) return;
            // heavier resting on a lighter liquid: they trade places little by little
            if (beneath == Kind.Liquid && under != m && info.density > Weights[under])
            {
                if (Chance() < .3f) Swap(x, y, x, y - 1); else Wake(x, y);
                return;
            }
            Settle(x, y, i, kind);
        }

        // viscosity: a liquid cell takes on some of the sideways speed of its own kind around it (never the falling speed: that
        // would mix cells already moved this step with ones that have not, and pull a falling body apart)
        void Share(int x, int y, int i, in Material info)
        {
            float sum = 0; int n = 0;
            byte m = mat[i];
            if (x > 0 && mat[i - 1] == m) { sum += vx[i - 1]; n++; }
            if (x < W - 1 && mat[i + 1] == m) { sum += vx[i + 1]; n++; }
            if (y > 0 && mat[i - W] == m) { sum += vx[i - W]; n++; }
            if (y < H - 1 && mat[i + W] == m) { sum += vx[i + W]; n++; }
            if (n > 0) vx[i] += (sum / n - vx[i]) * info.viscosity;
        }

        // through the air: the speed builds up, the same for every material
        void Fall(int x, int y, int i, Kind kind, float v)
        {
            // what falls as a mass rounds alike and keeps its shape; loose grains each their own way, or they fall in stripes
            // (at least one cell: a hole is filled at once, or liquids keep seams in them)
            int want = Math.Max(1, alone[i] ? (int)(v + (phase + shade[i] * .381966f) % 1) : Whole(v)), to = y;
            while (y - to < want && Free(kind, x, to - 1)) to--;
            if (to != y) { if (mat[to * W + x] == (byte)Mat.Heavy) Part(x, to); i = Swap(x, y, x, to); }
            vy[i] = -v;
            roamed[i] = 0;
            Glide(x, to, i, kind);
            Wake(x, to);
        }

        // heavy gas under something that falls goes out to the sides of it, and up to the surface of the gas there. Changing places
        // with what falls it would fly up as fast as that comes down
        void Part(int x, int y)
        {
            int best = H, at = 0;
            int first = (Roll() & 1) == 0 ? 1 : -1;
            for (int way = first, turn = 0; turn < 2; turn++, way = -way)
            {
                int u = x + way, far = 0;
                for (; far < 120 && In(u, y) && (KindOf(mat[y * W + u]) == Kind.Liquid || KindOf(mat[y * W + u]) == Kind.Powder); far++) u += way;       // past what falls with it
                for (int more = (int)(Roll() % 120); more > 0 && Open(u + way, y); more--) u += way;            // not all in one place
                if (!Open(u, y)) continue;
                int v = y;
                while (v < best && v < H && KindOf(mat[v * W + u]) == Kind.Gas) v++;
                if (v < best && Get(u, v) == Mat.Air) { best = v; at = u; }
            }
            if (best < H) Swap(x, y, at, best);
        }

        // thrown upwards, until gravity takes it back
        void Climb(int x, int y, int i, Kind kind)
        {
            int want = Whole(vy[i]), to = y;
            while (to - y < want && Free(kind, x, to + 1)) to++;
            if (to != y) i = Swap(x, y, x, to);
            if (to - y < want) vy[i] = 0;
            Glide(x, to, i, kind);
            Wake(x, to);
        }

        // carried sideways by its own momentum, passing some on to what it runs into; true when it moved
        bool Glide(int x, int y, int i, Kind kind)
        {
            float s = vx[i];
            ref readonly var info = ref Material.All[mat[i]];
            if (!Open(x, y - 1)) s *= kind == Kind.Powder ? .6f : .94f - info.viscosity * .2f;
            else s *= .97f;
            s = Math.Max(-Widest, Math.Min(Widest, s));
            if (Math.Abs(s) < .25f) { vx[i] = 0; return false; }

            int dir = s > 0 ? 1 : -1, want = Math.Max(1, Whole(Math.Abs(s))), k = 0;
            int to = x;
            for (; k < want; k++) { int next = kind == Kind.Liquid ? Past(to, y, dir) : to + dir; if (!Free(kind, next, y)) break; to = next; }
            if (k < want)
            {
                int X = kind == Kind.Liquid ? Past(to, y, dir) : to + dir;
                var there = In(X, y) ? KindOf(mat[y * W + X]) : Kind.Static;
                if (there == Kind.Liquid || there == Kind.Powder) { vx[y * W + X] += s * .5f; Wake(X, y); s *= .4f; }
                else s *= -.25f;
            }
            vx[i] = s;
            if (k == 0) { Wake(x, y); return false; }
            if (to != x + dir * k) Passed += dir;
            Swap(x, y, to, y);
            return true;
        }

        // how much of a blow gets from what falls into what it strikes: more the heavier the falling one is beside the struck one,
        // less the thicker the struck one is. Water into water .91, oil into water .36, sand into water 1.09, oil into oil .55
        static float Kick(byte falls, byte struck)
        {
            var a = Material.All[falls]; var b = Material.All[struck];
            return 2f * a.density / (a.density + b.density) * Math.Max(.05f, 1 - 1.5f * b.viscosity);
        }

        // momentum takes a falling cell into a liquid, pushing what it meets out to the side, slower with every cell: the heavier the
        // liquid is beside the cell, the sooner it stops. What is lighter is then pushed back up by the liquid around it
        void Dive(int x, int y, int i, float v)
        {
            byte m = mat[i];
            if (v >= Strike) Shove(x, y - 1, v, m);
            int want = Math.Max(1, Whole(v));
            while (want-- > 0 && y > 0 && v > 0)
            {
                byte under = mat[i - W];
                if (KindOf(under) != Kind.Liquid || vy[i - W] < -Moving) break;
                i = Swap(x, y, x, y - 1); y--;
                Expel(x, y + 1, v, m);
                // among its own kind a cell is stopped sooner, or a single drop would bore to the bottom
                v -= (Alike(under, m) ? .2f : .1f * Material.All[under].density / Material.All[m].density) + .6f * Material.All[under].viscosity;
            }
            vy[i] = -Math.Max(0, v);
            Wake(x, y);
        }

        // the liquid a diving cell has just pushed up does not climb through whatever is coming behind: it leaves to the side,
        // to the nearest open surface, and is thrown up there. That is the splash around the point of impact
        void Expel(int x, int y, float v, byte diver)
        {
            byte thrown = mat[y * W + x];
            float kick = Kick(diver, thrown);
            float spread = 1 - 2 * Material.All[thrown].cohesion;      // what holds together leaves together
            int way = (Roll() & 1) == 0 ? 1 : -1;
            for (int turn = 0; turn < 2; turn++, way = -way)
                for (int k = 1; k <= Sight; k++)
                {
                    int X = x + way * k;
                    if (!In(X, y) || KindOf(mat[y * W + X]) == Kind.Static) break;
                    int Y = y;
                    // up through resting liquid only: not into what is still coming down, nor on top of what is already flying up
                    // (that would build a tower out of the splash)
                    while (Y < y + 40 && Y < H && KindOf(mat[Y * W + X]) == Kind.Liquid && Math.Abs(vy[Y * W + X]) <= Moving) Y++;
                    if (!Open(X, Y) || Y == 0 || KindOf(mat[(Y - 1) * W + X]) != Kind.Liquid || Math.Abs(vy[(Y - 1) * W + X]) > Moving) continue;
                    int j = Swap(x, y, X, Y);
                    vy[j] = Math.Min(Upmost * kick, v * (.33f + .3f * (Chance() - .5f) * spread) * kick);
                    vx[j] = way * v * .2f * Chance() * kick;
                    return;
                }
        }

        // a blow: what fell runs out sideways, and a liquid it struck is shoved up around the point
        void Land(int x, int y, int i, float v, Kind beneath)
        {
            // out towards where there is room, so the edges of a mass burst outwards and its inside stays put
            bool left = Open(x - 1, y), right = Open(x + 1, y);
            if (left || right)
            {
                float way = left != right ? (right ? 1 : -1) : (Roll() & 1) == 0 ? 1 : -1;
                vx[i] += way * v * (KindOf(mat[i]) == Kind.Liquid ? .3f : .15f) * Math.Max(.05f, 1 - 1.5f * Material.All[mat[i]].viscosity);
            }
            if (beneath == Kind.Liquid) Shove(x, y - 1, v, mat[i]);
        }

        // lifts the surface of a liquid on both sides of a blow at row s: more for more weight and speed, less farther out. Blows
        // that arrive together add up, so a large mass throws much more than a stream does
        void Shove(int x, int s, float v, byte falls)
        {
            int reach = 4 + (int)Material.All[falls].density * 2;
            for (int dir = -1; dir <= 1; dir += 2)
                for (int k = 1; k <= reach; k++)
                {
                    int X = x + dir * k;
                    if (!In(X, s)) break;
                    int Y = s;
                    while (Y < s + 3 && Y + 1 < H && KindOf(mat[(Y + 1) * W + X]) == Kind.Liquid) Y++;
                    int j = Y * W + X;
                    if (KindOf(mat[j]) != Kind.Liquid) break;
                    if (!Open(X, Y + 1) || Chance() > .35f) continue;
                    float kick = Kick(falls, mat[j]), up = v * .4f * kick / (1 + k * .3f);
                    vy[j] = Math.Min(Upmost * kick * (.5f + .5f * Chance()), Math.Max(vy[j], 0) + up);      // no two drops alike
                    vx[j] += dir * up * .4f;
                    Wake(X, Y);
                }
        }

        // at rest: slide down a slope, and a liquid runs on towards somewhere lower
        void Settle(int x, int y, int i, Kind kind)
        {
            byte m = mat[i]; ref readonly var info = ref Material.All[m];
            int dir = (Roll() & 1) == 0 ? 1 : -1;
            for (int turn = 0; turn < 2; turn++, dir = -dir)
                if (Yields(m, x + dir, y - 1))
                {
                    bool off = Free(kind, x + dir, y - 1);
                    int k = Swap(x, y, x + dir, y - 1);
                    if (off) { vy[k] = -Chance() * 1.5f; alone[k] = true; }      // each grain leaves at its own speed, or a stream falls in slabs
                    return;
                }
            if (kind == Kind.Powder) return;

            if (side[i] != 0) dir = side[i];
            for (int turn = 0; turn < 2; turn++, dir = -dir)
            {
                // (past the player: he is no dam)
                int far = 0, at = x; bool drop = false;
                for (int k = 1; k <= Sight; k++)
                {
                    at = Past(at, y, dir);
                    if (!Yields(m, at, y)) break;      // through air, or through a lighter liquid: water levels under oil
                    far = k;
                    if (Yields(m, at, y - 1)) { drop = true; break; }
                }
                bool pressed = In(x, y + 1) && (mat[(y + 1) * W + x] == m || Alike(mat[(y + 1) * W + x], m) && Open(x + dir, y));      // under its own weight it spreads anyway
                // with no drop in sight, a cell lying on liquid still wanders a while: that is what flattens a gentle slope
                bool roams = !drop && !pressed && roamed[i] < Restless && y > 0 && Alike(mat[(y - 1) * W + x], m);
                if (far == 0 || !drop && !pressed && !roams) continue;
                if (Chance() < info.viscosity * info.viscosity) { Wake(x, y); return; }     // what is thick takes its time
                int go = Math.Min(far, roams ? 1 + (int)(Roll() % (uint)info.flow) : info.flow);
                int to = x;
                for (int k = 0; k < go; k++) to = Past(to, y, dir);
                if (Chance() < info.cohesion && Leaves(to, y, m, x, y)) continue;      // it holds on to the rest
                if (to != x + dir * go) Passed += dir;
                int j = Swap(x, y, to, y);
                side[j] = (sbyte)dir;
                if (Open(to, y - 1)) { vy[j] = -Chance() * 1.5f; alone[j] = true; }
                roamed[j] = drop ? (byte)0 : (byte)(roamed[j] + 1);
                return;
            }
            side[i] = 0;
            Gather(x, y, m);
        }

        // would a cell of m at (X, Y) touch none of its own, apart from the place it comes from?
        bool Leaves(int X, int Y, byte m, int fromX, int fromY)
        {
            bool Mine(int x, int y) => (x != fromX || y != fromY) && In(x, y) && Alike(mat[y * W + x], m);
            return !Mine(X - 1, Y) && !Mine(X + 1, Y) && !Mine(X, Y - 1) && !Mine(X, Y + 1);
        }

        // a single cell left standing on a level surface walks over to its neighbour, so the surface is not left with teeth
        void Gather(int x, int y, byte m)
        {
            if (y == 0 || !Alike(mat[(y - 1) * W + x], m) || Get(x - 1, y) != Mat.Air || Get(x + 1, y) != Mat.Air) return;
            for (int dir = -1; dir <= 1; dir += 2)
                for (int k = 2; k <= Sight && In(x + dir * k, y); k++)
                {
                    var there = mat[y * W + x + dir * k];
                    if (there == (byte)Mat.Air) continue;
                    if (Alike(there, m)) { Swap(x, y, x + dir * (k - 1), y); return; }
                    break;
                }
        }
    }
}
