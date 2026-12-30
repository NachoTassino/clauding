using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;

namespace Core
{
    // What is worked on in a step, and by how many at once. The room goes by blocks of 64 x 64, each with what of it was stirred; and, once it has been told where
    // he is (Focus), by zones of 8 x 8 blocks as well: those about him go on all the time, those he has just left for five seconds more, and of the rest, two at a
    // time have their turn, a second long. A zone goes at its own pace or it waits, whole: nothing is ever seen to move slowly.
    // What waits is not lost: what was stirred there stays so until its turn
    public sealed partial class Cells
    {
        const int Side = 8, Lingers = 300, Turn = 60, Turns = 2;      // blocks to a side of a zone; steps it goes on after he leaves; and how long the turn of a far one is, and how many have it at once
        ulong[] nowX, nowY, nextX, nextY;        // of each block, the columns and the rows stirred, a bit to each: many can add to them at once
        readonly bool[] live; readonly int zw, zh; readonly int[] until; bool focused; int turn; long given;
        public int Zones => zw * zh; public int ZonesWide => zw; public const int Zone = Side * Block;
        // 0, it waits; 1, it has its turn; 2, it is about him
        public int State(int zone) => !focused || near_[zone] ? 2 : until[zone] > steps ? 1 : 0; readonly bool[] near_;
        bool Goes(int zone) => !focused || until[zone] > steps;
        public bool Live(int x, int y) => !focused || In(x, y) && Goes(y / Zone * zw + x / Zone);
        public bool Live(int x0, int y0, int x1, int y1)
        {
            if (!focused) return true; for (int y = Math.Max(0, y0) / Zone; y <= Math.Min(H - 1, y1) / Zone; y++) for (int x = Math.Max(0, x0) / Zone; x <= Math.Min(W - 1, x1) / Zone; x++) if (Goes(y * zw + x)) return true; return false;
        }
        // whether a block has been stirred, and which cells of it at most, for whoever shows it
        public (int x0, int y0, int x1, int y1)? Active(int block) { ulong c = nowX[block], r = nowY[block]; if (c == 0 || !live[block]) return null; int x = block % bw * Block, y = block / bw * Block; return (x + BitOperations.TrailingZeroCount(c), y + BitOperations.TrailingZeroCount(r), x + 63 - BitOperations.LeadingZeroCount(c), y + 63 - BitOperations.LeadingZeroCount(r)); }
        public IEnumerable<int> Warmed { get { foreach (int b in sites) if (live[b]) yield return b; } }
        public (int x, int y) Corner(int block) => (block % bw * Block, block / bw * Block);
        public int Pieces => live.Length;

        public void Everywhere() { focused = false; }
        public void Focus(int x0, int y0, int x1, int y1)
        {
            focused = true; for (int z = 0; z < until.Length; z++) { int x = z % zw * Zone, y = z / zw * Zone; near_[z] = x < x1 && x + Zone > x0 && y < y1 && y + Zone > y0; if (near_[z]) until[z] = steps + Lingers; }
            if (steps < given + Turn) return; given = steps;
            for (int k = 0, had = 0; k < until.Length && had < Turns; k++) { turn = (turn + 1) % until.Length; if (until[turn] > steps || !Waits(turn)) continue; until[turn] = steps + Turn; had++; }
        }
        bool Waits(int zone) { for (int by = zone / zw * Side, y1 = Math.Min(bh, by + Side); by < y1; by++) for (int bx = zone % zw * Side, x1 = Math.Min(bw, bx + Side); bx < x1; bx++) if (nextX[by * bw + bx] != 0 || warmed[by * bw + bx]) return true; return false; }

        // which blocks go in this step; true when they are not those of the last
        bool Choose()
        {
            bool other = false;
            for (int by = 0; by < bh; by++) for (int bx = 0; bx < bw; bx++) { int b = by * bw + bx; bool goes = Goes(by / Side * zw + bx / Side); if (goes != live[b]) { live[b] = goes; fresh[b] = goes; other = true; } }
            return other;
        }
        readonly bool[] fresh;                   // it did not go in the step before: what is looked for only where something changed is looked for there

        // ---- many at once
        // Liquids and powders, by strips two blocks wide from the bottom of the room to the top: first one in two of them, all at once, and then the others. None
        // of these cells gets, nor reaches, as far as the next strip of its turn. What does reach far, or is not alone in what it does (fire, gas, what is charged,
        // what comes loose), waits and goes after them, one by one as ever
        [ThreadStatic] static uint own;          // the dice of the strip this thread is at, so that it falls the same whoever takes it
        const int Strip = 2, Worth = 3000;       // blocks; and cells from which it is worth calling others
        static readonly bool[] Fused = Those(m => Material.All[m].burns != 0 || m == (int)Mat.Gunpowder || m == (int)Mat.Sodium || m == (int)Mat.Guano), Odd = Those(m => m == (int)Mat.Uranium || m == (int)Mat.Diamond || m == (int)Mat.GoldSet); static bool[] Those(Func<int, bool> which) { var l = new bool[Material.All.Length]; for (int m = 0; m < l.Length; m++) l[m] = which(m); return l; }
        List<int>[] later; int[] took_, from_; readonly List<int> wild = new List<int>(); readonly List<int> strips = new List<int>();
        int passed; const byte Gas = (byte)Mat.Heavy;      // (that one parts for what falls in it, far to both sides)

        Rect Of(int b)
        {
            ulong c = nowX[b], r = nowY[b]; if (c == 0) return Rect.None; int x = b % bw * Block, y = b / bw * Block;
            return new Rect { x0 = x + BitOperations.TrailingZeroCount(c), x1 = x + 63 - BitOperations.LeadingZeroCount(c), y0 = y + BitOperations.TrailingZeroCount(r), y1 = y + 63 - BitOperations.LeadingZeroCount(r) };
        }

        void Move(bool leftward)
        {
            int shift = frame >> 1 & 1, many = (bw + shift + Strip - 1) / Strip; if (later == null) { later = Array.ConvertAll(new int[bw / Strip + 2], _ => new List<int>()); took_ = new int[later.Length]; from_ = new int[later.Length]; } uint dice = Roll();
            for (int odd = 0; odd < 2; odd++)
            {
                strips.Clear(); long cells = 0;
                for (int s = odd; s < many; s += 2) { long n = 0; for (int bx = Math.Max(0, s * Strip - shift), x1 = Math.Min(bw, (s + 1) * Strip - shift); bx < x1; bx++) for (int b = bx; b < now.Length; b += bw) { var r = now[b] = live[b] ? Of(b) : Rect.None; if (!r.Empty) n += (r.x1 - r.x0 + 1) * (r.y1 - r.y0 + 1); } if (n > 0) { strips.Add(s); cells += n; } }
                void One(int k) { int s = strips[k]; own = (dice ^ (uint)(s * 2 + 1) * 2654435761u) | 1; try { Move(leftward, Math.Max(0, s * Strip - shift), Math.Min(bw, (s + 1) * Strip - shift), later[s]); } finally { own = 0; } }
                if (cells > Worth && strips.Count > 1) Crew.For(0, strips.Count, One); else for (int k = 0; k < strips.Count; k++) One(k);
            }
            // (in the order they would have come in; and the gas that caught, in the same whoever got to it first)
            flash.Sort(); wild.Clear(); int left = 0; foreach (var l in later) left += l.Count; if (left == 0) return;
            // (each strip has its own in order already: row by row, a piece of each)
            Array.Clear(took_); for (int s = 0; s < later.Length; s++) if (later[s].Count > 0) from_[s] = later[s][0] / W; else from_[s] = int.MaxValue;
            while (left > 0)
            {
                int row = int.MaxValue; for (int s = 0; s < later.Length; s++) row = Math.Min(row, from_[s]); int end = (row + 1) * W;
                for (int n = 0; n < later.Length; n++) { int s = leftward ? later.Length - 1 - n : n; if (from_[s] != row) continue; var l = later[s]; int k = took_[s]; while (k < l.Count && l[k] < end) { wild.Add(l[k++]); left--; } took_[s] = k; from_[s] = k < l.Count ? l[k] / W : int.MaxValue; }
            }
            foreach (var l in later) l.Clear();
            foreach (int k in wild) { int y = k / W, x = leftward ? W - 1 - k % W : k % W; Attend(x, y, y * W + x); }
        }

        void Move(bool leftward, int b0, int b1, List<int> later)
        {
            for (int by = 0; by < bh; by++)
            {
                int low = int.MaxValue, top = -1; for (int bx = b0; bx < b1; bx++) { ref var r = ref now[by * bw + bx]; if (r.Empty) continue; low = Math.Min(low, r.y0); top = Math.Max(top, r.y1); }
                for (int y = low; y <= top; y++)
                    for (int n = b0; n < b1; n++)
                    {
                        ref var r = ref now[by * bw + (leftward ? b1 - 1 - (n - b0) : n)]; if (r.Empty || y < r.y0 || y > r.y1) continue;
                        for (int k = 0; k <= r.x1 - r.x0; k++)
                        {
                            int x = leftward ? r.x1 - k : r.x0 + k, i = y * W + x; byte m = mat[i]; if (m == 0 || stamp[i] == frame) continue; var kind = Kinds[m];
                            if (charge[i] == 0 && (life[i] == 0 || !Fused[m]) && (kind == Kind.Liquid || kind == Kind.Powder))
                            {
                                if (calm[i] && Quiet(x, y, i)) continue;
                                if (kind == Kind.Liquid && vx[i] == 0 && vy[i] == 0 && x > 0 && y > 0 && x < W - 1 && Still(i)) { side[i] = 0; alone[i] = false; continue; }
                                if (y > 0 && x > 0 && x < W - 1 && (mat[i - W] == Gas || mat[i - 1] == Gas || mat[i + 1] == Gas || mat[i - W - 1] == Gas || mat[i - W + 1] == Gas)) later.Add(y * W + (leftward ? W - 1 - x : x)); else Move(x, y, i, kind);
                            }
                            else if (kind != Kind.Static || charge[i] != 0 || life[i] != 0 && Fused[m] || Crust(m) && (life[i] != 0 && !held[i] || m == (byte)Mat.Ice) || Odd[m]) later.Add(y * W + (leftward ? W - 1 - x : x));
                        }
                    }
            }
        }

        // a cell of any kind, in its turn
        void Attend(int x, int y, int i)
        {
            if (stamp[i] == frame) return;
            if (calm[i] && Quiet(x, y, i)) return;
            if (charge[i] != 0) Charged(x, y, i);
            if (life[i] != 0 && Material.All[mat[i]].burns != 0) Burn(x, y, i);
            else if (life[i] != 0 && mat[i] is (byte)Mat.Gunpowder or (byte)Mat.Sodium or (byte)Mat.Guano)
            {
                // its fuse is burning down
                if (--life[i] == 0) { SetOff(x, y); return; }
                Wake(x, y);
            }
            else if (Crust(mat[i]))
            {
                if (life[i] != 0 && !held[i] && Adrift(x, y)) return;
                if (mat[i] == (byte)Mat.Ice) Ice(x, y);
            }
            if (Odd[mat[i]]) Glows(x, y, i);
            var kind = KindOf(mat[i]);
            if (kind == Kind.Liquid && vx[i] == 0 && vy[i] == 0 && x > 0 && y > 0 && x < W - 1 && Still(i)) { side[i] = 0; alone[i] = false; return; }
            if (kind == Kind.Powder || kind == Kind.Liquid) Move(x, y, i, kind);
            else if (kind == Kind.Energy) Energy(x, y, i);
            else if (kind == Kind.Gas) Drift(x, y, i);
        }
    }
}
