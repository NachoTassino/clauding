using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;

namespace Core
{
    // How hot each cell is, in degrees of our own: lava is 190. It runs from cell to cell, the faster the better they carry it (see Material.warms),
    // comes up from lava and fire over a gap of air, and is lost little by little where there is air, and quickly in water. What gets as hot
    // as it takes to melt it melts, a cell now and then: so a thing goes from where the heat comes in
    public sealed partial class Cells
    {
        public readonly float[] warmth;
        readonly float[][] warmer;                         // that of the next look, of the blocks where there is any
        static readonly float[] Carries = Array.ConvertAll(Material.All, m => m.warms);
        static readonly float[] Points = { 60, 130, 205, 245 };      // by Material.melting: that of any flame, of lava, of thermite, of plasma
        const float Lava_ = 190, Flame_ = 125, Coals = 165, Thermite_ = 235, Plasma_ = 255, Thaws = 40;
        const int Beat = 1, Passes = 3, Gap = 24;                      // steps between one look and the next; cells of air over which it is felt, from below
        readonly bool[] warmed, near;                      // the blocks where there is any heat, and those about them
        readonly List<(int i, bool melts)>[] ripe; readonly List<int> sites = new List<int>();      // by block; and the blocks of `near`

        public static bool Glowing(byte m) => Carries[m] > 0 && Kinds[m] != Kind.Liquid;
        static float Point(byte m) => Points[Math.Min(3, Material.All[m].melting)];
        // of what gives heat by itself, how much; 0 when it gives none
        float Gives(int i)
        {
            byte m = mat[i]; if (m == (byte)Mat.Lava) return Lava_; if (m == (byte)Mat.Fire) return Flame_; if (m == (byte)Mat.Plasma) return Plasma_;
            if (life[i] == 0 || !OnFire(i)) return 0; if (m == (byte)Mat.Thermite) return Thermite_;
            return Airy(i % W, i / W) ? m == (byte)Mat.Coal ? Coals : Flame_ : 0;      // (shut in, it is only what is molten that lights it, again and again, and the two would never cool)
        }
        bool Airy(int x, int y) { for (int k = 0; k < 8; k++) { var there = Get(x + Ax[k], y + Ay[k]); if (there == Mat.Air || there == Mat.Oxygen) return true; } return false; }

        readonly List<int> going = new List<int>();
        void Warm()
        {
            if (steps % 16 == 0) Seek();
            // (it runs faster than anything moves: several times over in each step. Block by block, on all the cores)
            var sites = this.sites; if (focused) { going.Clear(); foreach (int b in sites) if (live[b]) going.Add(b); sites = going; }
            for (int pass = 0; pass < Passes; pass++)
            {
                Crew.For(0, sites.Count, n =>
                {
                    int b = sites[n]; var found = ripe[b]; found.Clear(); var next = warmer[b] ??= new float[Block * Block];
                    for (int y = b / bw * Block, y1 = Math.Min(y + Block, H); y < y1; y++) for (int x = b % bw * Block, x1 = Math.Min(x + Block, W), i = y * W + x; x < x1; x++, i++)
                    {
                        if (x + Many <= x1 && Alike(x, y, i, next)) { x += Many - 1; i += Many - 1; continue; }
                        byte m = mat[i]; if (Carries[m] <= 0) { next[(y & Block - 1) * Block + (x & Block - 1)] = 0; continue; }
                        // well inside something of one kind that gives none of its own, as most of the ground is: what the rest comes to there
                        if (Whole_[m] > 0 && x > 0 && y > 0 && x < W - 1 && y < H - 1 && mat[i - 1] == m && mat[i + 1] == m && mat[i - W] == m && mat[i + W] == m)
                        {
                            float now = warmth[i], about = warmth[i - 1] + warmth[i + 1] + warmth[i - W] + warmth[i + W]; if (now + about == 0) { next[(y & Block - 1) * Block + (x & Block - 1)] = 0; continue; }
                            Ends(m, i, Math.Max(0, now - (Carries[m] < .2f ? .00035f : .000015f) * now + Whole_[m] * (about - 4 * now)), found, next);
                        }
                        else Warm(x, y, i, found, next);
                    }
                });
                Crew.For(0, sites.Count, n => { int b = sites[n], x = b % bw * Block; for (int y = b / bw * Block, y1 = Math.Min(y + Block, H); y < y1; y++) Array.Copy(warmer[b], (y & Block - 1) * Block, warmth, y * W + x, Math.Min(Block, W - x)); });
            }
            foreach (int b in sites)
                foreach (var (i, melts) in ripe[b])
                {
                    int x = i % W, y = i / W;
                    if (mat[i] == (byte)Mat.Ice || mat[i] == (byte)Mat.Snow) { if (Chance() < .06f) Set(x, y, Mat.Steam); continue; }
                    if (melts) { if (Chance() < .06f) { float left = warmth[i] - 12; Set(x, y, Material.All[mat[i]].melts); warmth[i] = left; } continue; }
                    // a hot plate: what is on it is lit, boiled or thawed
                    if (Chance() >= .02f) continue; int k = (int)(Roll() & 7), X = x + Ax[k], Y = y + Ay[k]; if (!In(X, Y)) continue; byte there = mat[Y * W + X];
                    if (Wet((Mat)there)) Boil(X, Y); else if (Material.All[there].burns != 0) Ignite(X, Y); else Heat(X, Y);
                }
        }

        // Eight cells in a row at once, where all are air, or well inside of something of one kind: most of what is gone through. The same sums as one by one; false when there is more to it than that
        const int Many = 8; static readonly float[] Minds = Array.ConvertAll(Material.All, m => m.kind != Kind.Static ? 0 : Math.Min(m.melts != Mat.Air ? Points[Math.Min(3, m.melting)] : 999, m.name == Material.All[(int)Mat.Ice].name || m.name == Material.All[(int)Mat.Snow].name ? Thaws : 140));      // from how hot something may happen to it
        bool Alike(int x, int y, int i, float[] next)
        {
            ulong Eight(int at) => Unsafe.ReadUnaligned<ulong>(ref mat[at]); ulong here = Eight(i); byte m = (byte)here; if (here != m * 0x0101010101010101ul) return false; int to = (y & Block - 1) * Block + (x & Block - 1);
            if (Carries[m] <= 0) { Array.Clear(next, to, Many); return true; }
            if (Whole_[m] <= 0 || x == 0 || y == 0 || x + Many >= W || y >= H - 1 || Eight(i - 1) != here || Eight(i + 1) != here || Eight(i - W) != here || Eight(i + W) != here) return false;
            Vector256<float> Of(int at) => Vector256.LoadUnsafe(ref warmth[at]);
            var now = Of(i); var about = Of(i - 1) + Of(i + 1) + Of(i - W) + Of(i + W); var then = Vector256.Max(Vector256<float>.Zero, now - Vector256.Create(Carries[m] < .2f ? .00035f : .000015f) * now + Vector256.Create(Whole_[m]) * (about - Vector256.Create(4f) * now));
            if (Vector256.GreaterThanOrEqualAny(then, Vector256.Create(Minds[m]))) return false; then.StoreUnsafe(ref next[to]); return true;
        }

        // where there is anything hot: looked for now and then, as most of a large room has nothing
        void Seek()
        {
            int since = sought; sought = steps;
            Crew.For(0, bh, by =>
            {
                for (int bx = 0; bx < bw; bx++)
                {
                    int b = by * bw + bx; bool was = near[b], hot = false; if (!was && touched[b] < since) continue;
                    for (int y = by * Block, y1 = Math.Min(y + Block, H); y < y1 && !hot; y++) for (int i = y * W + bx * Block, end = Math.Min(i + Block, y * W + W); i < end; i++) { byte m = mat[i]; if (m != 0 && (m == (byte)Mat.Lava || m == (byte)Mat.Fire || m == (byte)Mat.Plasma || life[i] != 0 && Material.All[m].burns != 0 || warmth[i] > 10)) { hot = true; break; } }
                    warmed[b] = hot; if (!hot && was) for (int y = by * Block, y1 = Math.Min(y + Block, H); y < y1; y++) Array.Clear(warmth, y * W + bx * Block, Math.Min(Block, W - bx * Block));
                }
            });
            sites.Clear(); for (int by = 0; by < bh; by++) for (int bx = 0; bx < bw; bx++) { bool any = false; for (int v = Math.Max(0, by - 1); v <= Math.Min(bh - 1, by + 1) && !any; v++) for (int u = Math.Max(0, bx - 1); u <= Math.Min(bw - 1, bx + 1); u++) any |= warmed[v * bw + u]; near[by * bw + bx] = any; if (any) sites.Add(by * bw + bx); else warmer[by * bw + bx] = null; }
        }

        // (no more than a quarter of the difference, or with four about it a cell would overshoot, and it would run away)
        // between two that carry it so well, what gets over: that of the worse of them, mostly
        static float Over(float a, float b) => a * b * 2 / (a + b + .2f);
        static readonly float[] Whole_ = Array.ConvertAll(Material.All, m => m.burns == 0 && m.kind == Kind.Static && m.warms > 0 ? .25f * Over(m.warms, m.warms) : 0);
        void Warm(int x, int y, int i, List<(int i, bool melts)> found, float[] next)
        {
            byte m = mat[i]; float own = Carries[m];
            bool molten = Kinds[m] == Kind.Liquid; float now = warmth[i], gains = -(own < .2f ? .00035f : .000015f) * now;      // (stone loses it inside too: it is as large as the world)
            for (int k = 0; k < 4; k++)
            {
                int dx = k == 0 ? 1 : k == 1 ? -1 : 0, dy = k == 2 ? 1 : k == 3 ? -1 : 0, X = x + dx, Y = y + dy; if (!In(X, Y)) continue; int j = Y * W + X; byte there = mat[j];
                float gives = there == 0 ? 0 : Gives(j);
                if (gives > 0) { if (gives > now) gains += .2f * (own / (own + .25f)) * (gives - now); continue; }
                if (there != 0 && Carries[there] > 0) { float other = Carries[there]; gains += .25f * Over(own, other) * (warmth[j] - now); continue; }
                if (there != 0 && Kinds[there] == Kind.Liquid) { gains -= .05f * now; continue; }
                // over a cell of air an object that lies on something still touches it; and from further below comes the heat of lava, less when there is little of it
                gains -= (molten ? .001f : .00015f) * now; int U = X + dx, V = Y + dy; if (In(U, V) && Carries[mat[V * W + U]] > 0) { float other = Carries[mat[V * W + U]]; gains += .2f * Over(own, other) * (warmth[V * W + U] - now); continue; }
                if (k != 3) continue;
                for (int d = 1; d <= Gap && Y - d >= 0; d++)
                {
                    int f = (Y - d) * W + x; float from = Gives(f);
                    if (from == 0) { if (mat[f] == 0 || Kinds[mat[f]] == Kind.Gas) continue; if (Carries[mat[f]] > 0 && warmth[f] > now) gains += .06f * (warmth[f] - now); break; }      // (and off what is hot itself)
                    if (mat[f] == (byte)Mat.Fire) { if (d > 6) continue; } else if (mat[f] == (byte)Mat.Lava) { int deep = 1; while (deep < 4 && f - deep * W >= 0 && mat[f - deep * W] == (byte)Mat.Lava) deep++; from *= .3f + .175f * deep; }
                    if (from > now) gains += .12f * (from - now); break;
                }
            }
            Ends(m, i, Math.Max(0, now + gains), found, next);
        }
        void Ends(byte m, int i, float then, List<(int i, bool melts)> found, float[] next)
        {
            next[(i / W & Block - 1) * Block + (i % W & Block - 1)] = then;
            if ((m == (byte)Mat.Ice || m == (byte)Mat.Snow) && then >= Thaws) { found.Add((i, true)); return; }
            if (Material.All[m].melts != Mat.Air && Kinds[m] != Kind.Liquid && Material.All[m].melting < 3 && then >= Point(m)) found.Add((i, true)); else if (then > 140 && Metal[m] != 0 && m != (byte)Mat.Coal && Kinds[m] == Kind.Static) found.Add((i, false));
        }
    }
}
