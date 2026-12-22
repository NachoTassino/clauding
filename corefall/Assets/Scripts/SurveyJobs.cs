using Unity.Burst;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;
using UnityEngine;

// The per-frame sums of the picture (WorldView.Survey and the glow), compiled by Burst and shared among the cores.
// They read the world's own arrays through pinned pointers, so they must finish before the arrays are touched again.
public partial class World
{
    // the cells as the jobs see them: the same folding and out-of-range answers as Get and DecorAt
    unsafe struct Cells
    {
        [NativeDisableUnsafePtrRestriction] public Mat* cells;
        [NativeDisableUnsafePtrRestriction] public byte* life, decor, kinds;
        public int W, H;
        public bool wrap;

        public int Wx(int x) { if (!wrap || (uint)x < (uint)W) return x; x %= W; return x < 0 ? x + W : x; }
        public Kind Of(Mat m) => (Kind)kinds[(int)m];
        public Mat Get(int x, int y)
        {
            x = Wx(x);
            return x >= 0 && y >= 0 && x < W && y < H ? cells[y * W + x] : (y >= H ? Mat.Air : Mat.Hull);
        }
        public byte Decor(int x, int y) { x = Wx(x); return x >= 0 && y >= 0 && x < W && y < H ? decor[y * W + x] : (byte)0; }

        // the liquid falling from above into the empty cell (x, y), as far as it fell last step; Air if none
        public Mat Streak(int x, int y)
        {
            int cx = Wx(x);
            for (int d = 1; d <= 6; d++)
            {
                var under = Get(cx, y - d);
                if (under == Mat.Air) continue;
                if (Of(under) == Kind.Liquid)
                {
                    var beyond = Of(Get(cx, y - d - 1));
                    if ((beyond == Kind.Empty || beyond == Kind.Gas || beyond == Kind.Fire) && d <= System.Math.Max(2, (int)life[(y - d) * W + cx])) return under;
                }
                break;
            }
            return Mat.Air;
        }
    }

    // for the harness: how many cells (and the images past the seam) the jobs' copy of Get and Streak answers differently
    public unsafe int CopiesDiffer(ref int streaks)
    {
        int bad = 0;
        fixed (Mat* c = cells) fixed (byte* l = life, d = decor)
        {
            var kindAt = KindTable();
            fixed (byte* k = kindAt)
            {
                var copy = new Cells { cells = c, life = l, decor = d, kinds = k, W = W, H = H, wrap = wrap };
                for (int y = 0; y < H; y++) for (int x = -2; x < W + 2; x++)
                {
                    var s = Streak(x, y);
                    if (s != Mat.Air) streaks++;
                    if (copy.Get(x, y) != Get(x, y, 0) || copy.Streak(x, y) != s) bad++;
                }
            }
        }
        return bad;
    }

    [BurstCompile]
    unsafe struct ReadRows : IJobParallelFor
    {
        public Cells world;
        public int x0, y0, w;
        [NativeDisableUnsafePtrRestriction] public Mat* seen;
        [NativeDisableUnsafePtrRestriction] public byte* solid;
        [NativeDisableUnsafePtrRestriction] public int* inside;

        public void Execute(int j)
        {
            for (int i = 0, k = j * w; i < w; i++, k++)
            {
                var m = world.Get(x0 + i, y0 + j); var kind = world.Of(m);
                seen[k] = m; solid[k] = (byte)(kind == Kind.Solid || kind == Kind.Powder ? 1 : 0);
                inside[k] = solid[k] * 120;
            }
        }
    }

    // how far inside the rock each solid cell is: this is what rounds the edges
    [BurstCompile]
    unsafe struct Inside : IJob
    {
        public int w, h;
        [NativeDisableUnsafePtrRestriction] public int* inside;

        public void Execute()
        {
            for (int j = 1; j < h - 1; j++) for (int k = j * w + 1, end = k + w - 2; k < end; k++)
            {
                int d = inside[k], o; if (d == 0) continue;
                if ((o = inside[k - 1] + 10) < d) d = o; if ((o = inside[k - w] + 10) < d) d = o; if ((o = inside[k - w - 1] + 14) < d) d = o; if ((o = inside[k - w + 1] + 14) < d) d = o;
                inside[k] = d;
            }
            for (int j = h - 2; j >= 1; j--) for (int k = j * w + w - 2, end = j * w + 1; k >= end; k--)
            {
                int d = inside[k], o; if (d == 0) continue;
                if ((o = inside[k + 1] + 10) < d) d = o; if ((o = inside[k + w] + 10) < d) d = o; if ((o = inside[k + w + 1] + 14) < d) d = o; if ((o = inside[k + w - 1] + 14) < d) d = o;
                inside[k] = d;
            }
        }
    }

    [BurstCompile]
    unsafe struct ShadeColumns : IJobParallelFor
    {
        public Cells world;
        public int x0, y0, w, h;
        [NativeDisableUnsafePtrRestriction] public Mat* seen;
        [NativeDisableUnsafePtrRestriction] public byte* solidAt;
        [NativeDisableUnsafePtrRestriction] public int* inside;
        [NativeDisableUnsafePtrRestriction] public Color32* cellPx, shapePx, flowPx;

        void Bleed(int n, ref Mat hard, ref Mat soft)
        {
            var o = seen[n];
            if (solidAt[n] == 1) { if (hard == Mat.Air) hard = o; }
            else if (o != Mat.Air && soft == Mat.Air) soft = o;
        }

        public void Execute(int i)
        {
            int below = Deep;                                  // depth of the cell above, walking down the column
            Kind above = Kind.Empty;
            for (int j = h - 1; j >= 0; j--)
            {
                int k = j * w + i; var m = seen[k]; var kind = world.Of(m);
                bool solid = solidAt[k] == 1, liquid = kind == Kind.Liquid, fluid = !solid && kind != Kind.Empty;

                int depth = Deep;
                if (j < h - 1 && (solid || liquid))
                {
                    bool open = above == Kind.Empty || above == Kind.Gas || above == Kind.Fire;
                    bool same = solid ? above == Kind.Solid || above == Kind.Powder : above == Kind.Liquid;
                    depth = open ? 0 : same ? System.Math.Min(Deep, below + 1) : Deep;
                }
                below = depth; above = kind;

                // matter bleeds one cell outwards so the warped, rounded edge still knows what it is made of
                Mat hard = solid ? m : Mat.Air, soft = fluid ? m : Mat.Air;
                if (i > 0 && i < w - 1 && j > 0 && j < h - 1)
                {
                    // one by one: as a loop over a list of offsets, Burst skipped the left neighbour
                    Bleed(k - w, ref hard, ref soft); Bleed(k - 1, ref hard, ref soft); Bleed(k + 1, ref hard, ref soft); Bleed(k + w, ref hard, ref soft);
                    Bleed(k - w - 1, ref hard, ref soft); Bleed(k - w + 1, ref hard, ref soft); Bleed(k + w - 1, ref hard, ref soft); Bleed(k + w + 1, ref hard, ref soft);
                }

                bool drop = liquid && j > 0 && seen[k - w] == Mat.Air;
                float fx = 0, fy = 0;
                if (liquid)
                {
                    if (drop) fy = -1;
                    else if (i > 0 && seen[k - 1] == Mat.Air) fx = -1;
                    else if (i < w - 1 && seen[k + 1] == Mat.Air) fx = 1;
                    else fx = (float)System.Math.Sin((y0 + j) * .11f + (x0 + i) * .023f) * .6f;          // slow currents in a resting pool
                }
                // falling liquid is drawn as a streak as long as its fall speed, so a stream doesn't read as separate dots
                bool streak = false;
                if (m == Mat.Air) { var s = world.Streak(x0 + i, y0 + j); if (s != Mat.Air) { streak = true; soft = s; fy = -1; } }
                cellPx[k] = new Color32((byte)hard, (byte)soft, (byte)depth, (byte)(drop ? 255 : 0));
                shapePx[k] = new Color32((byte)(solid ? 255 : 0), (byte)(liquid || streak ? 255 : 0), (byte)(inside[k] * 255 / 120), (byte)(kind == Kind.Gas || kind == Kind.Fire ? 255 : 0));
                flowPx[k] = new Color32((byte)(128 + fx * 127), (byte)(128 + fy * 127), world.Decor(x0 + i, y0 + j), 0);      // b: background decor
            }
        }
    }

    // the coarse grid the glow spreads on: what is wall there, and what shines
    [BurstCompile]
    unsafe struct GlowRows : IJobParallelFor
    {
        public Cells world;
        public int x0, y0, gw;
        [NativeDisableUnsafePtrRestriction] public Color* shine, spread;
        [NativeDisableUnsafePtrRestriction] public byte* wall;

        public void Execute(int y)
        {
            for (int x = 0; x < gw; x++)
            {
                var m = world.Get(x0 + x * G + G / 2, y0 + y * G + G / 2); var kind = world.Of(m);
                wall[y * gw + x] = (byte)(kind == Kind.Solid || kind == Kind.Powder ? 1 : 0);
                spread[y * gw + x] = shine[(int)m];
            }
        }
    }

    [BurstCompile]
    unsafe struct GlowSpread : IJob
    {
        public int gw, gh;
        [NativeDisableUnsafePtrRestriction] public Color* spread;
        [NativeDisableUnsafePtrRestriction] public byte* wall;

        void Take(int i, int from, float k)
        {
            var c = spread[from]; var o = spread[i];
            if (c.r * k > o.r) o.r = c.r * k; if (c.g * k > o.g) o.g = c.g * k; if (c.b * k > o.b) o.b = c.b * k;
            spread[i] = o;
        }

        public void Execute()
        {
            for (int pass = 0; pass < 2; pass++)
            {
                for (int y = 1; y < gh; y++) for (int x = 1; x < gw - 1; x++)
                {
                    int i = y * gw + x; float k = wall[i] == 1 ? .78f : .93f, d = wall[i] == 1 ? .7f : .9f;
                    Take(i, i - 1, k); Take(i, i - gw, k); Take(i, i - gw - 1, d); Take(i, i - gw + 1, d);
                }
                for (int y = gh - 2; y >= 0; y--) for (int x = gw - 2; x >= 1; x--)
                {
                    int i = y * gw + x; float k = wall[i] == 1 ? .78f : .93f, d = wall[i] == 1 ? .7f : .9f;
                    Take(i, i + 1, k); Take(i, i + gw, k); Take(i, i + gw + 1, d); Take(i, i + gw - 1, d);
                }
            }
        }
    }

    static byte[] kindBytes;
    static byte[] kinds => kindBytes ?? (kindBytes = KindTable());     // on first use: Info is another file's static, with no set order
    static byte[] KindTable() { var t = new byte[Info.Length]; for (int i = 0; i < t.Length; i++) t[i] = (byte)Info[i].kind; return t; }
}
