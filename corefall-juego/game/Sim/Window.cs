using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace Core
{
    // The grid as a window on something larger (see Level): it goes along with him by whole zones, and what it held is moved in it, so that a cell keeps its place in the
    // world and not here. Nearly all of it is ground nobody has touched, of which there is only its matter and its shade to move: that is why it takes a few ms and not fifty
    public sealed partial class Cells
    {
        const int Never = -2;                    // in `touched`: as it was brought, with nothing in it but matter and shades
        bool Worked(int block) => touched[block] >= 0 || near[block];
        public bool WorkedZone(int zx, int zy) { for (int by = zy * Side; by < Math.Min(bh, (zy + 1) * Side); by++) for (int bx = zx * Side; bx < Math.Min(bw, (zx + 1) * Side); bx++) if (Worked(by * bw + bx)) return true; return false; }

        // the whole of a list moved by so many cells at once; what comes in from beyond is what it is, to be written over
        public static void Slide<T>(T[] a, int by) { if (by > 0) { if (by < a.Length) Array.Copy(a, by, a, 0, a.Length - by); } else if (-by < a.Length) Array.Copy(a, 0, a, -by, a.Length + by); }
        static void Blocks_<T>(T[] a, int w, int h, int dx, int dy, T none) { var was = (T[])a.Clone(); for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { int X = x + dx, Y = y + dy; a[y * w + x] = X >= 0 && Y >= 0 && X < w && Y < h ? was[Y * w + X] : none; } }

        // by so many zones: what was at (x + dx, y + dy) is at (x, y). Along one side at a time
        public void Slide(int zx, int zy)
        {
            int dx = zx * Zone, dy = zy * Zone, by = dy * W + dx, bx_ = zx * Side, by_ = zy * Side; var had = new bool[touched.Length]; for (int b = 0; b < had.Length; b++) had[b] = Worked(b);
            foreach (var (x, y) in spots) spot[y * W + x] = 0; spots.Clear(); stretch.Clear();
            // what only worked blocks have, block by block, in the order in which none is written over before it is read
            void One(int x, int y)
            {
                int X = x + bx_, Y = y + by_, b = y * bw + x; bool comes = X >= 0 && Y >= 0 && X < bw && Y < bh && had[Y * bw + X]; if (!comes && !had[b]) return;
                for (int v = 0; v < Block; v++)
                {
                    int to = (y * Block + v) * W + x * Block, from = to + by; void Of<T>(T[] a) { if (comes) Array.Copy(a, from, a, to, Block); else Array.Clear(a, to, Block); }
                    Of(life); Of(charge); Of(made); Of(roamed); Of(side); Of(alone); Of(held); Of(calm); Of(vx); Of(vy); Of(warmth); Of(node);
                }
            }
            if (zy == 0) Crew.For(0, bh, y => { if (zx > 0) for (int x = 0; x < bw; x++) One(x, y); else for (int x = bw - 1; x >= 0; x--) One(x, y); });
            else Crew.For(0, bw, x => { if (zy > 0) for (int y = 0; y < bh; y++) One(x, y); else for (int y = bh - 1; y >= 0; y--) One(x, y); });
            Parallel.Invoke(() => Slide(mat, by), () => Slide(shade, by));
            // (a block that comes in had what its place had, until it is brought: see Put)
            var left = new int[touched.Length]; for (int b = 0; b < left.Length; b++) { int x = b % bw + bx_, y = b / bw + by_; left[b] = x >= 0 && y >= 0 && x < bw && y < bh ? touched[y * bw + x] : Never; } left.CopyTo(touched, 0);
            Blocks_(near, bw, bh, bx_, by_, false); Blocks_(warmed, bw, bh, bx_, by_, false); Blocks_(warmer, bw, bh, bx_, by_, null); Blocks_(wets, bw, bh, bx_, by_, false); Blocks_(live, bw, bh, bx_, by_, false); Blocks_(nowX, bw, bh, bx_, by_, 0ul); Blocks_(nowY, bw, bh, bx_, by_, 0ul); Blocks_(nextX, bw, bh, bx_, by_, 0ul); Blocks_(nextY, bw, bh, bx_, by_, 0ul);
            Array.Fill(fresh, true); Blocks_(until, zw, zh, zx, zy, 0); Blocks_(near_, zw, zh, zx, zy, false); sites.Clear(); for (int b = 0; b < near.Length; b++) { ripe[b].Clear(); if (near[b]) sites.Add(b); }
            foreach (var s in surfaces) { for (int k = 0; k < s.columns.Count; k++) s.columns[k] = (s.columns[k].x - dx, s.columns[k].top - dy); s.level -= dy; } surfaces.RemoveAll(s => s.columns.Exists(c => !In(c.x, c.top)));
            for (int k = 0; k < blasts.Count; k++) { var b = blasts[k]; blasts[k] = (b.x - dx, b.y - dy, b.r, b.force); } for (int k = 0; k < gems.Count; k++) gems[k] = (gems[k].x - dx, gems[k].y - dy, gems[k].n); for (int k = 0; k < due.Count; k++) { var d = due[k]; due[k] = (d.x - dx, d.y - dy, d.r, d.holds, d.amount, d.energy); } due.RemoveAll(d => !In(d.x, d.y)); { var on = splits.ToArray(); splits.Clear(); foreach (int i in on) { int x = i % W - dx, y = i / W - dy; if (In(x, y)) splits.Enqueue(y * W + x); } } for (int k = 0; k < sprouts.Count; k++) sprouts[k] = (sprouts[k].x - dx, sprouts[k].y - dy);
            for (int k = 0; k < flash.Count; k++) flash[k] = (flash[k].x - dx, flash[k].y - dy); flash.RemoveAll(f => !In(f.x, f.y)); for (int k = 0; k < strikes.Count; k++) strikes[k] = (strikes[k].x - dx, strikes[k].y - dy, strikes[k].force); for (int k = 0; k < poles.Count; k++) poles[k] = (poles[k].x - dx, poles[k].y - dy, poles[k].strength);
            // (what runs through metal is by the number of its cell)
            var goes = new List<(int, int, int, int, int, bool)>(); foreach (var f in front) { int x = f.i % W - dx, y = f.i / W - dy; if (In(x, y)) goes.Add((y * W + x, f.left, f.x - dx, f.y - dy, f.far, f.echo)); } front.Clear(); front.AddRange(goes); unread = true;
        }

        // ---- a zone of it, taken away or brought
        const int All = Zone * Zone; public const int Plain = 2 * All, Complete = Plain + 7 * All + 3 * 4 * All + 2 * 8 * Side * Side;      // bytes: of one nobody has touched, its matter and shades; of any other, all there is
        // `whole`: with what moves in it, what burns, what is hot. What is of him and of the objects goes as empty
        public byte[] Take(int zx, int zy, byte[] into = null)
        {
            var all = into ?? new byte[Complete]; int x0 = zx * Zone, y0 = zy * Zone;
            Crew.For(0, Zone, v =>
            {
                int i = (y0 + v) * W + x0, at = v * Zone; for (int k = 0; k < Zone; k++) { bool mine = Own(i + k) && mat[i + k] != (byte)Mat.Barrier; all[at + k] = mine ? mat[i + k] : (byte)0; all[All + at + k] = shade[i + k]; all[2 * All + at + k] = all[3 * All + at + k] = all[4 * All + at + k] = 0; if (!mine) continue; all[2 * All + at + k] = life[i + k]; all[3 * All + at + k] = charge[i + k]; all[4 * All + at + k] = made[i + k]; }
                Buffer.BlockCopy(roamed, i, all, 5 * All + at, Zone); Buffer.BlockCopy(side, i, all, 6 * All + at, Zone); Buffer.BlockCopy(alone, i, all, 7 * All + at, Zone); Buffer.BlockCopy(calm, i, all, 8 * All + at, Zone);
                Buffer.BlockCopy(vx, i * 4, all, 9 * All + at * 4, Zone * 4); Buffer.BlockCopy(vy, i * 4, all, 13 * All + at * 4, Zone * 4); Buffer.BlockCopy(warmth, i * 4, all, 17 * All + at * 4, Zone * 4);
            });
            for (int by = 0; by < Side; by++) for (int bx = 0; bx < Side; bx++) { int b = (zy * Side + by) * bw + zx * Side + bx, to = 21 * All + (by * Side + bx) * 16; BitConverter.TryWriteBytes(all.AsSpan(to), nextX[b]); BitConverter.TryWriteBytes(all.AsSpan(to + 8), nextY[b]); } return all;
        }
        public static void Translate(byte[] all, byte[] mats) { for (int k = 0; k < All; k++) { byte m = all[k] = mats[all[k]]; all[4 * All + k] = Keeps[m] ? mats[all[4 * All + k]] : (byte)0; if (m == 0) all[2 * All + k] = all[3 * All + k] = 0; } }
        public void Put(int zx, int zy, byte[] all, byte[] mats = null)
        {
            if (mats != null) Translate(all, mats);      // (saved by a version whose materials went in another order)
            int x0 = zx * Zone, y0 = zy * Zone; bool whole = all.Length > Plain;
            Crew.For(0, Zone, v =>
            {
                int i = (y0 + v) * W + x0, at = v * Zone; Buffer.BlockCopy(all, at, mat, i, Zone); Buffer.BlockCopy(all, All + at, shade, i, Zone); Array.Clear(node, i, Zone); if (!whole) return;
                Buffer.BlockCopy(all, 2 * All + at, life, i, Zone); Buffer.BlockCopy(all, 3 * All + at, charge, i, Zone); Buffer.BlockCopy(all, 4 * All + at, made, i, Zone); Buffer.BlockCopy(all, 5 * All + at, roamed, i, Zone); Buffer.BlockCopy(all, 6 * All + at, side, i, Zone); Buffer.BlockCopy(all, 7 * All + at, alone, i, Zone); Buffer.BlockCopy(all, 8 * All + at, calm, i, Zone);
                Buffer.BlockCopy(all, 9 * All + at * 4, vx, i * 4, Zone * 4); Buffer.BlockCopy(all, 13 * All + at * 4, vy, i * 4, Zone * 4); Buffer.BlockCopy(all, 17 * All + at * 4, warmth, i * 4, Zone * 4); Array.Clear(held, i, Zone);
            });
            for (int by = 0; by < Side; by++) for (int bx = 0; bx < Side; bx++)
            {
                int b = (zy * Side + by) * bw + zx * Side + bx, from = 21 * All + (by * Side + bx) * 16; touched[b] = whole ? steps : Never; fresh[b] = true; wets[b] = false; nowX[b] = nowY[b] = 0; (nextX[b], nextY[b]) = whole ? (BitConverter.ToUInt64(all, from), BitConverter.ToUInt64(all, from + 8)) : (0, 0); if (nextX[b] == 0 || nextY[b] == 0) nextX[b] = nextY[b] = 0;
            }
            unread = true; if (whole) sought = -1;
        }
    }

    public sealed partial class Player
    {
        public void Slide(int dx, int dy) { X -= dx; Y -= dy; atX -= dx; atY -= dy; homeX -= dx; homeY -= dy; PushX -= dx; PushY -= dy; if (Bed >= 0) Bed -= dy; for (int k = 0; k < Taken.Count; k++) Taken[k] = (Taken[k].x - dx, Taken[k].y - dy); }
    }
}
