using System;

namespace Core
{
    // The falling-sand grid: one cell is one pixel, y grows upwards. Matter only ever changes places with a neighbour, so none of it
    // is made or lost and nothing flies: speed exists only as how far a cell drops in one step.
    // Only blocks of 64 x 64 where something changed are computed, and within them only the rectangle that changed.
    // shortcut: one thread; run the blocks in a checkerboard on several when a room bigger than a screen needs it.
    public sealed class Cells
    {
        public const int Block = 64;
        const int Sight = 48;                    // how far a liquid looks sideways for somewhere lower
        const float Pull = .1f, Fastest = 6;     // cells/step added per unit of gravity each step; top fall speed

        public readonly int W, H;
        public readonly byte[] mat, shade;       // shade: this grain's own tone, which travels with it
        readonly byte[] speed, stamp, roamed;    // speed: fall speed in eighths of a cell a step; roamed: steps wandered on a level
        const byte Restless = 120;               // ...after which a liquid with nowhere to fall settles
        readonly sbyte[] side;                   // which way a liquid last ran
        byte frame;
        uint seed;

        struct Rect { public int x0, y0, x1, y1; public bool Empty => x1 < x0; public static Rect None => new Rect { x0 = int.MaxValue, y0 = int.MaxValue, x1 = -1, y1 = -1 }; }
        readonly int bw, bh;
        Rect[] now, next;

        public Cells(int w, int h, uint seed = 1)
        {
            W = w; H = h; this.seed = seed | 1;
            mat = new byte[w * h]; shade = new byte[w * h]; speed = new byte[w * h]; stamp = new byte[w * h]; roamed = new byte[w * h]; side = new sbyte[w * h];
            bw = (w + Block - 1) / Block; bh = (h + Block - 1) / Block;
            now = new Rect[bw * bh]; next = new Rect[bw * bh];
            for (int i = 0; i < now.Length; i++) now[i] = next[i] = Rect.None;
            for (int i = 0; i < shade.Length; i++) shade[i] = (byte)Roll();
        }

        uint Roll() { seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5; return seed; }

        public bool In(int x, int y) => x >= 0 && y >= 0 && x < W && y < H;
        public Mat Get(int x, int y) => In(x, y) ? (Mat)mat[y * W + x] : Mat.Rock;

        public void Set(int x, int y, Mat m)
        {
            if (!In(x, y)) return;
            int i = y * W + x;
            mat[i] = (byte)m; speed[i] = 0; side[i] = 0; roamed[i] = 0; shade[i] = (byte)Roll();
            Wake(x, y);
        }

        public int Count(Mat m) { int n = 0; foreach (var c in mat) if (c == (byte)m) n++; return n; }
        public int Awake { get { int n = 0; foreach (var r in next) if (!r.Empty) n++; return n; } }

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
            frame++;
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
                        var kind = Material.All[mat[i]].kind;
                        if (kind != Kind.Powder && kind != Kind.Liquid || stamp[i] == frame) continue;
                        Move(x, y, i, kind);
                    }
                }
            }
        }

        // may a cell of `m` take the place of what is at (x, y)? Empty always; a lighter liquid only now and then, so layers part gently
        bool Yields(byte m, int x, int y, bool sinking)
        {
            if (!In(x, y)) return false;
            var there = mat[y * W + x];
            if (there == (byte)Mat.Air) return true;
            return sinking && Material.All[there].kind == Kind.Liquid && Material.All[m].density > Material.All[there].density;
        }

        int Swap(int x, int y, int X, int Y)
        {
            int a = y * W + x, b = Y * W + X;
            (mat[a], mat[b]) = (mat[b], mat[a]); (shade[a], shade[b]) = (shade[b], shade[a]);
            (speed[a], speed[b]) = (speed[b], speed[a]); (side[a], side[b]) = (side[b], side[a]); (roamed[a], roamed[b]) = (roamed[b], roamed[a]);
            stamp[a] = stamp[b] = frame;
            Wake(x, y); Wake(X, Y);
            // the hole left behind may be the drop that liquid far along the row above was waiting for
            Mark(x - Sight, y, x + Sight, y + 1);
            return b;
        }

        void Move(int x, int y, int i, Kind kind)
        {
            byte m = mat[i]; var info = Material.All[m];

            // down, gathering speed
            if (Yields(m, x, y - 1, true))
            {
                if (mat[(y - 1) * W + x] != (byte)Mat.Air)          // through a lighter liquid: slowly
                {
                    if ((Roll() & 1) == 0) Swap(x, y, x, y - 1); else Wake(x, y);
                    speed[(y - 1) * W + x] = 0;
                    return;
                }
                float v = Math.Min(speed[i] / 8f + info.gravity * Pull, Fastest);
                int want = Math.Max(1, (int)(v + (Roll() % 100) / 100f)), to = y;
                while (y - to < want && In(x, to - 1) && mat[(to - 1) * W + x] == (byte)Mat.Air) to--;
                int j = Swap(x, y, x, to);
                speed[j] = (byte)(v * 8); roamed[j] = 0;
                return;
            }
            speed[i] = 0;

            // down a slope
            int dir = (Roll() & 1) == 0 ? 1 : -1;
            if (Yields(m, x + dir, y - 1, true)) { Swap(x, y, x + dir, y - 1); return; }
            if (Yields(m, x - dir, y - 1, true)) { Swap(x, y, x - dir, y - 1); return; }
            if (kind == Kind.Powder) return;

            // a liquid runs sideways towards the nearest drop it can see
            if (side[i] != 0) dir = side[i];
            for (int turn = 0; turn < 2; turn++, dir = -dir)
            {
                int far = 0; bool drop = false;
                for (int k = 1; k <= Sight; k++)
                {
                    if (!In(x + dir * k, y) || mat[y * W + x + dir * k] != (byte)Mat.Air) break;
                    far = k;
                    if (Yields(m, x + dir * k, y - 1, true)) { drop = true; break; }
                }
                bool pressed = In(x, y + 1) && mat[(y + 1) * W + x] == m;      // under its own weight it spreads anyway
                // with no drop in sight, a cell lying on liquid still wanders a while: that is what flattens a gentle slope
                bool roams = !drop && !pressed && roamed[i] < Restless && y > 0 && mat[(y - 1) * W + x] == m;
                if (far == 0 || !drop && !pressed && !roams) continue;
                int j = Swap(x, y, x + dir * Math.Min(far, roams ? 1 + (int)(Roll() % (uint)info.flow) : info.flow), y);
                side[j] = (sbyte)dir;
                roamed[j] = drop ? (byte)0 : (byte)(roamed[j] + 1);
                return;
            }
            side[i] = 0;
        }
    }
}
