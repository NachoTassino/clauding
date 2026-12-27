using System;

namespace Core
{
    // What some projectiles do to the ground itself, besides breaking it: to every cell so near, with some chance, by what the table of materials says each one turns into. What belongs to objects, and what nothing breaks, is left as it is
    // (what quakes brings down rocks, that are objects: see Bodies.Quake)
    public enum Act { None, Melts, Quakes, Petrifies, Freezes, Crystals, Fills, Corrodes }

    public sealed partial class Cells
    {
        // `tough`: the toughest it can with, as of what digs; `with`: what it is filled with; `much`: the chance of each cell
        public void Alter(int cx, int cy, int r, Act act, int tough, Mat with, float much)
        {
            for (int y = -r; y <= r; y++) for (int x = -r; x <= r; x++)
            {
                int X = cx + x, Y = cy + y; if (x * x + y * y > r * (r + 1) || !In(X, Y) || much < 1 && Chance() > much) continue; int i = Y * W + X; byte m = mat[i]; if (held[i] || m == (byte)Mat.Actor || m is (byte)Mat.Sill or (byte)Mat.Barrier) continue; ref readonly var one = ref Material.All[m]; bool stands = one.kind is Kind.Static or Kind.Powder;
                switch (act)
                {
                    case Act.Melts:
                        if (one.burns != 0 || m == (byte)Mat.Gunpowder) { Ignite(X, Y); break; } if (m is (byte)Mat.Ice or (byte)Mat.Snow) { Set(X, Y, Mat.Water); break; } if (m is (byte)Mat.Water or (byte)Mat.Brine or (byte)Mat.Freezing) { Set(X, Y, Mat.Steam); break; }
                        if (stands && one.tough <= tough && (one.melts != Mat.Air || m is (byte)Mat.Dirt or (byte)Mat.Clay or (byte)Mat.Soil)) Set(X, Y, one.melts != Mat.Air ? one.melts : Mat.Lava); break;
                    case Act.Petrifies: if (one.kind == Kind.Liquid || one.kind == Kind.Powder && m != (byte)Mat.GoldDust) Set(X, Y, Mat.Rock); break;
                    case Act.Freezes: if (!Chill(X, Y) && m == 0 && Chance() < .12f && Beside(X, Y)) Set(X, Y, Mat.Ice); break;
                    case Act.Crystals: if ((one.kind == Kind.Liquid || stands && one.tough <= tough) && m != (byte)Mat.Crystal && m != (byte)Mat.GoldDust) Set(X, Y, Mat.Crystal); break;
                    case Act.Fills: if (one.kind is Kind.Empty or Kind.Gas or Kind.Energy && Reaches(cx, cy, X, Y, 99)) Set(X, Y, with); break;
                    case Act.Corrodes: if (one.kind == Kind.Static && one.tough <= tough && one.eaten > 0) Set(X, Y, Chance() < .45f ? Mat.Acid : Mat.Air); break;
                }
            }
        }
        // whether something stands at one of its sides
        bool Beside(int x, int y) => KindAt(x - 1, y) == Kind.Static || KindAt(x + 1, y) == Kind.Static || KindAt(x, y - 1) == Kind.Static || KindAt(x, y + 1) == Kind.Static;
    }
}
