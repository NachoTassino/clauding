using System;
using Core;
using Engine;

// The rows of the ground as they were last painted, by blocks. Most of what is seen is rock and air, and both stay as they are: such a row is copied, and only one whose cells
// are others, or that has something in it that changes by itself (liquid, gas, fire, heat, charge, an object, him), is painted cell by cell. What it was painted from is
// kept with it and compared whole, so whoever changes a cell need tell nobody
public sealed class Painted
{
    const int B = Cells.Block, Across = 32, Down = 16, Wide = B + 2, High = B + 3;      // slots: more than a window has blocks; and both a multiple of the 8 blocks after which the textures come round, so that what a block looks like hangs on its cells alone
    // `good`: the rows whose picture is that of these cells
    sealed class One { public readonly Color32[] picture = new Color32[B * B]; public readonly byte[] mat = new byte[Wide * High], shade = new byte[B * B]; public readonly bool[] good = new bool[B]; public int X, Y; }
    readonly One[] slots = new One[Across * Down];
    static readonly bool[] Stays = Array.ConvertAll(Core.Material.All, m => m.kind == Kind.Empty || m.kind is Kind.Static or Kind.Powder); static Painted() { foreach (var m in new[] { Mat.Actor, Mat.Crystal, Mat.Diamond, Mat.Cement, Mat.Alloy }) Stays[(int)m] = false; }

    internal void Forget() => Array.Clear(slots);
    // `X`, `Y`: which block of the world it is. `paint`: a row, from a column to another
    public void Block(Cells grid, Canvas into, int bx, int by, int X, int Y, Action<int, int, int> paint)
    {
        int x0 = bx * B, y0 = by * B, W = grid.W, x1 = Math.Min(W, x0 + B), y1 = Math.Min(grid.H, y0 + B); if (x0 == 0 || y0 == 0 || x1 >= W || y0 + B + 2 > grid.H) { for (int y = y0; y < y1; y++) paint(y, x0, x1); return; }
        ref var slot = ref slots[(Y & Down - 1) * Across + (X & Across - 1)]; var one = slot ??= new One(); if (one.X != X || one.Y != Y) { (one.X, one.Y) = (X, Y); Array.Clear(one.good); }
        // which rows are not as they were; and those with something held, there or beside: for the edges, a row hangs on the one under it and the two over it
        Span<bool> other = stackalloc bool[High]; bool hot = grid.Hot(bx, by);
        for (int v = 0; v < High; v++)
        {
            int at = (y0 - 1 + v) * W + x0 - 1; var now = grid.mat.AsSpan(at, Wide); var was = one.mat.AsSpan(v * Wide, Wide); if (!now.SequenceEqual(was)) { now.CopyTo(was); other[v] = true; }
            if (grid.held.AsSpan(at, Wide).IndexOf(true) >= 0) other[v] = true;
        }
        for (int v = 0; v < B; v++)
        {
            int at = (y0 + v) * W + x0; var tones = grid.shade.AsSpan(at, B); var had = one.shade.AsSpan(v * B, B); bool same = tones.SequenceEqual(had); if (!same) tones.CopyTo(had); var picture = one.picture.AsSpan(v * B, B); var to = into.all.AsSpan(at - into.from, B);
            bool plain = !other[v] && !other[v + 1] && !other[v + 2] && !other[v + 3], still = grid.life.AsSpan(at, B).IndexOfAnyExcept((byte)0) < 0 && grid.charge.AsSpan(at, B).IndexOfAnyExcept((byte)0) < 0; for (int i = at; still && hot && i < at + B; i++) still = grid.warmth[i] <= 45;
            if (same && plain && still && one.good[v]) { picture.CopyTo(to); continue; }
            paint(y0 + v, x0, x1); bool held = false; for (int r = v; !held && r < v + 4; r++) held = grid.held.AsSpan((y0 - 1 + r) * W + x0 - 1, Wide).IndexOf(true) >= 0;
            for (int i = at; still && i < at + B; i++) still = Stays[grid.mat[i]]; if (one.good[v] = still && !held) to.CopyTo(picture);
        }
    }
}
