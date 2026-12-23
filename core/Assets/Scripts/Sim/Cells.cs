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
        const byte Restless = 120;               // steps a liquid with nowhere to fall keeps wandering on a level before it settles

        public readonly int W, H;
        public readonly byte[] mat, shade;       // shade: this grain's own tone, which travels with it
        readonly float[] vx, vy;                 // cells a step; vy grows upwards
        readonly byte[] stamp, roamed;
        readonly bool[] alone;                   // came off a support by itself, so it rounds its own way (see Fall)
        readonly sbyte[] side;                   // which way a liquid last ran
        byte frame;
        float phase;                             // this step's rounding, the same for every cell, so what falls together stays together
        uint seed;

        struct Rect { public int x0, y0, x1, y1; public bool Empty => x1 < x0; public static Rect None => new Rect { x0 = int.MaxValue, y0 = int.MaxValue, x1 = -1, y1 = -1 }; }
        readonly int bw, bh;
        Rect[] now, next;

        public Cells(int w, int h, uint seed = 1)
        {
            W = w; H = h; this.seed = seed | 1;
            mat = new byte[w * h]; shade = new byte[w * h]; vx = new float[w * h]; vy = new float[w * h];
            life = new byte[w * h]; charge = new byte[w * h]; stamp = new byte[w * h]; roamed = new byte[w * h]; side = new sbyte[w * h]; alone = new bool[w * h];
            held = new bool[w * h]; seen = new int[w * h]; node = new int[w * h]; spot = new int[w * h];
            bw = (w + Block - 1) / Block; bh = (h + Block - 1) / Block;
            now = new Rect[bw * bh]; next = new Rect[bw * bh];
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
            if (!In(x, y)) return false;
            var kind = KindOf(mat[y * W + x]);
            return kind == Kind.Empty || kind == Kind.Gas || kind == Kind.Energy;
        }
        static Kind KindOf(byte m) => Material.All[m].kind;

        public void Set(int x, int y, Mat m)
        {
            if (!In(x, y)) return;
            int i = y * W + x;
            mat[i] = (byte)m; shade[i] = (byte)Roll(); vx[i] = vy[i] = 0; side[i] = 0; roamed[i] = 0; alone[i] = false; node[i] = 0; charge[i] = 0;
            life[i] = (byte)(m == Mat.Fire ? 12 + Roll() % 24 : m == Mat.Smoke ? 50 + Roll() % 70 : m == Mat.Steam || m == Mat.AcidVapour ? 110 + Roll() % 100
                : m == Mat.Fumes || m == Mat.Oxygen || m == Mat.Heavy ? 200 + Roll() % 56 : m == Mat.Molten || m == Mat.MoltenGlass ? 150 + Roll() % 100
                : m == Mat.Spark ? 12 + Roll() % 14 : m == Mat.Magnet ? 20 + Roll() % 30
                : m == Mat.Cement ? 200 + Roll() % 56 : m == Mat.Frost ? 120 + Roll() % 80 : 0);
            Wake(x, y);
            Mark(x - Sight, y, x + Sight, y + 1);
        }

        public int Count(Mat m) { int n = 0; foreach (var c in mat) if (c == (byte)m) n++; return n; }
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
        const float Splashing = 200f / 60;       // only a hit faster than the player runs throws drops
        const float Highest = 1.8f;              // ...and none rises faster than this

        // Something solid is about to take the cells `taken`, having just left the cells `left` (already empty). The loose matter
        // there changes places with the cells left, or else comes out on the nearest open surface: none of it is erased. Gas and
        // flames go to any cell left, or straight up.
        // False when there is no room for all of it. With `seals`, liquid goes round it and never through; else it passes by
        public bool MakeRoom(List<(int x, int y)> taken, Func<int, int, bool> inside, List<(int x, int y)> left, int middle, float hit, bool seals)
        {
            // liquid at (X, Y) that the one at c can get to by going round: joined with it, or of its kind where nothing is known yet
            bool Kin((int x, int y) c, Mat what, int X, int Y)
            {
                if (inside(X, Y) || Get(X, Y) != what) return false;
                if (!seals) return true;
                int a = NodeAt(c.x, c.y), b = NodeAt(X, Y);
                return a == 0 || b != 0 && Joined(a, H) == Joined(b, H);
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
                var what = Get(c.x, c.y);
                if (seals && NodeAt(c.x, c.y) == 0 && Raise(c.x, c.y, inside)) continue;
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
                            if (d < off && (Kin(c, what, X, at - 1) || Kin(c, what, X - 1, at) || Kin(c, what, X + 1, at) || Kin(c, what, X, at + 1))) { off = d; best = i; }
                        }
                        if (best >= 0) break;
                    }
                if (best < 0) { if (!seals || !Raise(c.x, c.y, inside)) homeless.Add(c); continue; }        // what lies on it is lifted
                Carry(c.x, c.y, found[best], at, 0, 0);
                found.RemoveAt(best);
            }
            left.Clear();
            foreach (var row in rows) foreach (int X in row.Value) left.Add((X, row.Key));
            foreach (var c in gas)
            {
                var (X, Y) = (c.x, high + 1);
                if (left.Count > homeless.Count) { (X, Y) = left[left.Count - 1]; left.RemoveAt(left.Count - 1); }
                else while (Y < H && Get(X, Y) != Mat.Air) Y++;
                Carry(c.x, c.y, X, Y, 0, 0);
            }
            if (homeless.Count == 0) return true;

            // out through the liquid to the nearest open surfaces, as many as there are cells to place
            tour++;
            foreach (var (X, Y) in homeless) seen[Y * W + X] = tour;
            var queue = new Queue<(int x, int y)>(homeless);
            var open = new List<(int x, int y)>();
            while (queue.Count > 0 && open.Count < homeless.Count)
            {
                var (X, Y) = queue.Dequeue();
                for (int k = 0; k < 4; k++)                 // up, right, left, down
                {
                    int u = X + (k == 1 ? 1 : k == 2 ? -1 : 0), v = Y + (k == 0 ? 1 : k == 3 ? -1 : 0);
                    if (!In(u, v) || Math.Abs(u - middle) > 200 || v < low - 10 || v > high + 60 || seen[v * W + u] == tour) continue;
                    seen[v * W + u] = tour;
                    if (inside(u, v) && seals) continue;
                    if (inside(u, v) || KindAt(u, v) == Kind.Liquid) { queue.Enqueue((u, v)); continue; }
                    // onto liquid or ground: not on top of an object, nor on the tip of a thread of water climbing its own side
                    bool Firm(int X, int Y) => !inside(X, Y) && Get(X, Y) != Mat.Air;
                    if (Get(u, v) == Mat.Air && Firm(u, v - 1) && !Holds(u, v - 1) && (Firm(u - 1, v - 1) || Firm(u + 1, v - 1))) open.Add((u, v));
                }
            }
            // always onto the lowest, so that narrow gaps fill evenly
            int next = 0;
            for (; next < homeless.Count && open.Count > 0; next++)
            {
                int best = 0;
                for (int i = 1; i < open.Count; i++) if (open[i].y < open[best].y) best = i;
                var (u, v) = open[best];
                var from = homeless[next];
                float sideways = 0, up = 0;
                if (hit > Splashing && KindAt(from.x, from.y) == Kind.Liquid && Chance() < .7f)
                {
                    float thick = Math.Max(.05f, 1 - 1.5f * Material.All[(int)Get(from.x, from.y)].viscosity);
                    up = Math.Min(Highest, hit * (.2f + .3f * Chance()) * thick);
                    sideways = (u < middle ? -1 : 1) * hit * .2f * Chance() * thick;
                }
                Carry(from.x, from.y, u, v, sideways, up);
                left.Remove((u, v));
                if (Get(u, v + 1) == Mat.Air && !inside(u, v + 1)) open[best] = (u, v + 1); else open.RemoveAt(best);
            }
            // nowhere open: into whatever cells were just left
            for (; next < homeless.Count && left.Count > 0; next++)
            {
                Carry(homeless[next].x, homeless[next].y, left[0].x, left[0].y, 0, 0);
                left.RemoveAt(0);
            }
            return next == homeless.Count;
        }

        // liquid met from below, nearer the top of the object than the bottom, comes out on top of what lies there. False when it was not
        bool Raise(int x, int y, Func<int, int, bool> inside)
        {
            int up = 1, down = 1;
            while (inside(x, y + up)) up++;
            while (inside(x, y - down)) down++;
            if (up >= down) return false;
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
            x0 = Math.Max(0, x0); y0 = Math.Max(0, y0); x1 = Math.Min(W - 1, x1); y1 = Math.Min(H - 1, y1);
            for (int by = y0 / Block; by <= y1 / Block; by++)
                for (int bx = x0 / Block; bx <= x1 / Block; bx++)
                {
                    ref var r = ref next[by * bw + bx];
                    int left = Math.Max(bx * Block, x0), right = Math.Min(bx * Block + Block - 1, x1);
                    int low = Math.Max(by * Block, y0), high = Math.Min(by * Block + Block - 1, y1);
                    if (left < r.x0) r.x0 = left; if (right > r.x1) r.x1 = right;
                    if (low < r.y0) r.y0 = low; if (high > r.y1) r.y1 = high;
                }
        }

        public void Step()
        {
            // the stamps start over with the count, or one from 256 steps ago would pass for this step's and put its cell to sleep
            if (++frame == 0) { Array.Clear(stamp, 0, stamp.Length); frame = 1; }
            phase = frame * .618034f % 1;
            blasts.Clear();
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
                        if (charge[i] != 0) Charged(x, y, i);
                        if (life[i] != 0 && Material.All[mat[i]].burns != 0) Burn(x, y, i);
                        else if (life[i] != 0 && (mat[i] == (byte)Mat.Gunpowder || mat[i] == (byte)Mat.Sodium))
                        {
                            // its fuse is burning down
                            if (--life[i] == 0) { Explode(x, y); continue; }
                            Wake(x, y);
                        }
                        else if (mat[i] == (byte)Mat.Ice) Ice(x, y);
                        var kind = KindOf(mat[i]);
                        if (kind == Kind.Powder || kind == Kind.Liquid) Move(x, y, i, kind);
                        else if (kind == Kind.Energy) Energy(x, y, i);
                        else if (kind == Kind.Gas) Drift(x, y, i);
                    }
                }
            }
            Conduct();
            Attract();
            if ((frame & 1) == 0 && Awake > 0) { Survey(); Even(); }
        }

        // may a cell of `m` take the place of what is at (x, y)? Empty always; a liquid lighter than it too
        bool Yields(byte m, int x, int y)
        {
            if (!In(x, y)) return false;
            var there = mat[y * W + x];
            if (Open(x, y)) return true;
            return KindOf(there) == Kind.Liquid && Material.All[m].density > Material.All[there].density;
        }

        // the same liquid, for what it holds on to and what it levels with: brine is only water with something in it
        static bool Alike(byte a, byte b) => a == b || Wet((Mat)a) && Wet((Mat)b);

        int Swap(int x, int y, int X, int Y)
        {
            int a = y * W + x, b = Y * W + X;
            (mat[a], mat[b]) = (mat[b], mat[a]); (shade[a], shade[b]) = (shade[b], shade[a]);
            (vx[a], vx[b]) = (vx[b], vx[a]); (vy[a], vy[b]) = (vy[b], vy[a]);
            (side[a], side[b]) = (side[b], side[a]); (roamed[a], roamed[b]) = (roamed[b], roamed[a]); (alone[a], alone[b]) = (alone[b], alone[a]); (life[a], life[b]) = (life[b], life[a]);
            (node[a], node[b]) = (node[b], node[a]); (charge[a], charge[b]) = (charge[b], charge[a]);
            stamp[a] = stamp[b] = frame;
            Wake(x, y); Wake(X, Y);
            // the hole left behind may be the drop that liquid far along the row above was waiting for
            Mark(x - Sight, y, x + Sight, y + 1);
            return b;
        }

        void Move(int x, int y, int i, Kind kind)
        {
            byte m = mat[i]; var info = Material.All[m];
            if (Reacts(x, y, i, (Mat)m)) return;
            if (kind == Kind.Liquid) Share(x, y, i, info);
            vy[i] = Math.Max(vy[i] - Pull, -Fastest);

            if (vy[i] > 0) { Climb(x, y, i, kind); return; }
            float v = -vy[i];
            if (Open(x, y - 1)) { Fall(x, y, i, kind, v); return; }

            byte under = y > 0 ? mat[i - W] : (byte)Mat.Rock;
            var beneath = KindOf(under);
            // into a liquid, its own kind or another, what comes fast enough goes in and pushes the liquid out of the way
            if (beneath == Kind.Liquid && v >= (Alike(under, m) ? Strike : Plunge)) { Dive(x, y, i, v); return; }
            if (v >= Strike) Land(x, y, i, v, beneath);
            vy[i] = 0; alone[i] = false;
            if (Glide(x, y, i, kind)) return;
            // heavier resting on a lighter liquid: they trade places little by little
            if (beneath == Kind.Liquid && under != m && info.density > Material.All[under].density)
            {
                if (Chance() < .3f) Swap(x, y, x, y - 1); else Wake(x, y);
                return;
            }
            Settle(x, y, i, kind);
        }

        // viscosity: a liquid cell takes on some of the sideways speed of its own kind around it (never the falling speed: that
        // would mix cells already moved this step with ones that have not, and pull a falling body apart)
        void Share(int x, int y, int i, Material info)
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
            while (y - to < want && Open(x, to - 1)) to--;
            if (to != y) i = Swap(x, y, x, to);
            vy[i] = -v;
            roamed[i] = 0;
            Glide(x, to, i, kind);
            Wake(x, to);
        }

        // thrown upwards, until gravity takes it back
        void Climb(int x, int y, int i, Kind kind)
        {
            int want = Whole(vy[i]), to = y;
            while (to - y < want && Open(x, to + 1)) to++;
            if (to != y) i = Swap(x, y, x, to);
            if (to - y < want) vy[i] = 0;
            Glide(x, to, i, kind);
            Wake(x, to);
        }

        // carried sideways by its own momentum, passing some on to what it runs into; true when it moved
        bool Glide(int x, int y, int i, Kind kind)
        {
            float s = vx[i];
            var info = Material.All[mat[i]];
            if (!Open(x, y - 1)) s *= kind == Kind.Powder ? .6f : .94f - info.viscosity * .2f;
            else s *= .97f;
            s = Math.Max(-Widest, Math.Min(Widest, s));
            if (Math.Abs(s) < .25f) { vx[i] = 0; return false; }

            int dir = s > 0 ? 1 : -1, want = Math.Max(1, Whole(Math.Abs(s))), k = 0;
            while (k < want && Open(x + dir * (k + 1), y)) k++;
            if (k < want)
            {
                int X = x + dir * (k + 1);
                var there = In(X, y) ? KindOf(mat[y * W + X]) : Kind.Static;
                if (there == Kind.Liquid || there == Kind.Powder) { vx[y * W + X] += s * .5f; Wake(X, y); s *= .4f; }
                else s *= -.25f;
            }
            vx[i] = s;
            if (k == 0) { Wake(x, y); return false; }
            Swap(x, y, x + dir * k, y);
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
            byte m = mat[i]; var info = Material.All[m];
            int dir = (Roll() & 1) == 0 ? 1 : -1;
            for (int turn = 0; turn < 2; turn++, dir = -dir)
                if (Yields(m, x + dir, y - 1))
                {
                    bool off = Open(x + dir, y - 1);
                    int k = Swap(x, y, x + dir, y - 1);
                    if (off) { vy[k] = -Chance() * 1.5f; alone[k] = true; }      // each grain leaves at its own speed, or a stream falls in slabs
                    return;
                }
            if (kind == Kind.Powder) return;

            if (side[i] != 0) dir = side[i];
            for (int turn = 0; turn < 2; turn++, dir = -dir)
            {
                int far = 0; bool drop = false;
                for (int k = 1; k <= Sight; k++)
                {
                    if (!Yields(m, x + dir * k, y)) break;      // through air, or through a lighter liquid: water levels under oil
                    far = k;
                    if (Yields(m, x + dir * k, y - 1)) { drop = true; break; }
                }
                bool pressed = In(x, y + 1) && (mat[(y + 1) * W + x] == m || Alike(mat[(y + 1) * W + x], m) && Open(x + dir, y));      // under its own weight it spreads anyway
                // with no drop in sight, a cell lying on liquid still wanders a while: that is what flattens a gentle slope
                bool roams = !drop && !pressed && roamed[i] < Restless && y > 0 && Alike(mat[(y - 1) * W + x], m);
                if (far == 0 || !drop && !pressed && !roams) continue;
                if (Chance() < info.viscosity * info.viscosity) { Wake(x, y); return; }     // what is thick takes its time
                int go = Math.Min(far, roams ? 1 + (int)(Roll() % (uint)info.flow) : info.flow);
                if (Chance() < info.cohesion && Leaves(x + dir * go, y, m, x, y)) continue;      // it holds on to the rest
                int j = Swap(x, y, x + dir * go, y);
                side[j] = (sbyte)dir;
                if (Open(x + dir * go, y - 1)) { vy[j] = -Chance() * 1.5f; alone[j] = true; }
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
