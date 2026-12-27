using System;

namespace Core
{
    // What some projectiles do to the ground itself, besides breaking it: to every cell so near, with some chance, by what the table of materials says each one turns into. What belongs to objects, and what nothing breaks, is left as it is
    public enum Act { None, Melts, Crumbles, Quakes, Petrifies, Dries, Freezes, Crystals, Fills, Corrodes }

    public sealed partial class Cells
    {
        // `tough`: the toughest it can with, as of what digs; `with`: what it is filled with; `much`: the chance of each cell
        public void Alter(int cx, int cy, int r, Act act, int tough, Mat with, float much)
        {
            if (act == Act.Quakes) { Quake(cx, cy, r, tough); return; }
            for (int y = -r; y <= r; y++) for (int x = -r; x <= r; x++)
            {
                int X = cx + x, Y = cy + y; if (x * x + y * y > r * (r + 1) || !In(X, Y) || much < 1 && Chance() > much) continue; int i = Y * W + X; byte m = mat[i]; if (held[i] || m == (byte)Mat.Actor || m == (byte)Mat.Sill) continue; ref readonly var one = ref Material.All[m]; bool stands = one.kind is Kind.Static or Kind.Powder;
                switch (act)
                {
                    case Act.Melts:
                        if (one.burns != 0 || m == (byte)Mat.Gunpowder) { Ignite(X, Y); break; } if (m is (byte)Mat.Ice or (byte)Mat.Snow) { Set(X, Y, Mat.Water); break; } if (m is (byte)Mat.Water or (byte)Mat.Brine or (byte)Mat.Freezing) { Set(X, Y, Mat.Steam); break; }
                        if (stands && one.tough <= tough && (one.melts != Mat.Air || m is (byte)Mat.Dirt or (byte)Mat.Clay or (byte)Mat.Soil)) Set(X, Y, one.melts != Mat.Air ? one.melts : Mat.Lava); break;
                    case Act.Crumbles: if (one.kind == Kind.Static && one.loosens != Mat.Air && one.tough <= tough) Set(X, Y, one.loosens); break;
                    case Act.Petrifies: if (one.kind == Kind.Liquid || one.kind == Kind.Powder && m != (byte)Mat.GoldDust) Set(X, Y, Mat.Rock); break;
                    case Act.Dries: if (one.kind == Kind.Liquid) Set(X, Y, m == (byte)Mat.Lava ? Mat.Rock : one.sets != Mat.Air ? one.sets : m is (byte)Mat.Water or (byte)Mat.Brine && Chance() < .3f ? Mat.Steam : Mat.Air); break;
                    case Act.Freezes: if (!Chill(X, Y) && m == 0 && Chance() < .12f && Beside(X, Y)) Set(X, Y, Mat.Ice); break;
                    case Act.Crystals: if ((one.kind == Kind.Liquid || stands && one.tough <= tough) && m != (byte)Mat.Crystal && m != (byte)Mat.GoldDust) Set(X, Y, Mat.Crystal); break;
                    case Act.Fills: if (one.kind is Kind.Empty or Kind.Gas or Kind.Energy && Reaches(cx, cy, X, Y, 99)) Set(X, Y, with); break;
                    case Act.Corrodes: if (one.kind == Kind.Static && one.tough <= tough && one.eaten > 0) Set(X, Y, Chance() < .45f ? Mat.Acid : Mat.Air); break;
                }
            }
        }
        // whether something stands at one of its sides
        bool Beside(int x, int y) => KindAt(x - 1, y) == Kind.Static || KindAt(x + 1, y) == Kind.Static || KindAt(x, y - 1) == Kind.Static || KindAt(x, y + 1) == Kind.Static;
        // the roofs about there come loose: of each column, what is over the first hollow, thicker the nearer
        void Quake(int cx, int cy, int r, int tough)
        {
            for (int x = -r; x <= r; x++)
            {
                int X = cx + x, near = (int)Math.Sqrt(r * r - x * x); bool hollow = false; for (int y = -near; y <= near; y++)
                {
                    int Y = cy + y; if (!In(X, Y)) continue; int i = Y * W + X; var kind = Kinds[mat[i]]; if (kind is Kind.Empty or Kind.Gas) { hollow = true; continue; } if (!hollow || kind != Kind.Static || held[i] || mat[i] == (byte)Mat.Actor) continue;
                    int deep = 4 + (int)((1 - Math.Abs(x) / (float)r) * 12) + (int)(Roll() % 5); for (int k = 0; k < deep && In(X, Y + k); k++) { int j = i + k * W; ref readonly var one = ref Material.All[mat[j]]; if (held[j] || one.kind != Kind.Static) break; if (one.loosens != Mat.Air && one.tough <= tough) Set(X, Y + k, one.loosens); } hollow = false; y += deep;
                }
            }
        }
    }
}
