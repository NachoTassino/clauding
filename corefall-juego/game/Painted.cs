using System;
using Core;
using Engine;

// The blocks of the ground as they were last painted. Most of what is seen is rock and air, and both stay as they are: such a block is copied, and only one whose cells
// are others, or that has something in it that changes by itself (liquid, gas, fire, heat, charge, an object, him), is painted cell by cell. What it was painted from is
// kept with it and compared whole, so whoever changes a cell need tell nobody
public sealed class Painted
{
    const int B = Cells.Block, Across = 32, Down = 16, Wide = B + 2, High = B + 3;      // slots: more than a window has blocks; and both a multiple of the 8 blocks after which the textures come round, so that what a block looks like hangs on its cells alone
    sealed class One { public readonly Color32[] picture = new Color32[B * B]; public readonly byte[] mat = new byte[Wide * High], shade = new byte[B * B]; public bool good; }
    readonly One[] slots = new One[Across * Down];
    static readonly bool[] Stays = Array.ConvertAll(Core.Material.All, m => m.kind == Kind.Empty || m.kind is Kind.Static or Kind.Powder); static Painted() { foreach (var m in new[] { Mat.Actor, Mat.Crystal, Mat.Diamond, Mat.Cement, Mat.Alloy }) Stays[(int)m] = false; }

    internal void Forget() => Array.Clear(slots);
    // `X`, `Y`: which block of the world it is. `paint`: a row, from a column to another
    public void Block(Cells grid, Canvas into, int bx, int by, int X, int Y, Action<int, int, int> paint)
    {
        int x0 = bx * B, y0 = by * B, W = grid.W, x1 = Math.Min(W, x0 + B), y1 = Math.Min(grid.H, y0 + B); bool plain = x0 > 0 && y0 > 0 && x1 < W && y0 + B + 2 <= grid.H && !grid.Hot(bx, by);
        // (nothing held, burning or charged in it; and nothing held beside it, for the edges)
        for (int y = y0 - 1; plain && y < y0 + B + 2; y++) plain = grid.held.AsSpan(y * W + x0 - 1, Wide).IndexOf(true) < 0;
        for (int y = y0; plain && y < y1; y++) plain = grid.life.AsSpan(y * W + x0, B).IndexOfAnyExcept((byte)0) < 0 && grid.charge.AsSpan(y * W + x0, B).IndexOfAnyExcept((byte)0) < 0;
        if (!plain) { for (int y = y0; y < y1; y++) paint(y, x0, x1); return; }
        ref var slot = ref slots[(Y & Down - 1) * Across + (X & Across - 1)]; var one = slot ??= new One(); bool same = one.good;
        for (int v = 0; same && v < High; v++) same = grid.mat.AsSpan((y0 - 1 + v) * W + x0 - 1, Wide).SequenceEqual(one.mat.AsSpan(v * Wide, Wide));
        for (int v = 0; same && v < B; v++) same = grid.shade.AsSpan((y0 + v) * W + x0, B).SequenceEqual(one.shade.AsSpan(v * B, B));
        if (same) { for (int v = 0; v < B; v++) one.picture.AsSpan(v * B, B).CopyTo(into.all.AsSpan((y0 + v) * W + x0 - into.from)); return; }
        bool stays = true; for (int y = y0; y < y1; y++) { paint(y, x0, x1); for (int i = y * W + x0, end = i + B; stays && i < end; i++) stays = Stays[grid.mat[i]]; }
        one.good = stays; if (!stays) return;
        for (int v = 0; v < High; v++) grid.mat.AsSpan((y0 - 1 + v) * W + x0 - 1, Wide).CopyTo(one.mat.AsSpan(v * Wide));
        for (int v = 0; v < B; v++) { grid.shade.AsSpan((y0 + v) * W + x0, B).CopyTo(one.shade.AsSpan(v * B)); into.all.AsSpan((y0 + v) * W + x0 - into.from, B).CopyTo(one.picture.AsSpan(v * B)); }
    }
}
