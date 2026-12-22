using System;
using System.Collections.Generic;

namespace Core
{
    // What a hard landing throws up: a few cells leave the grid, fly, and become cells again where they come down. The heavier the
    // cell and the faster it fell, the likelier. Throws are slow and capped, so a splash stays where it happened.
    public sealed partial class Cells
    {
        public struct Drop { public float x, y, vx, vy; public byte mat, shade; }
        public readonly List<Drop> flying = new List<Drop>();

        public const float Splashing = 2.5f;     // cells a step (150 cells/s): slower than this a landing is quiet
        const float Weighty = .012f;             // chance of a splash per unit of weight x speed
        const float Highest = 1.8f;              // a drop never leaves faster than this
        const int MostDrops = 2000;

        // the cell at x,y, at index i, lands at speed. It, or the liquid it struck, may be thrown up; true when it left its place
        bool Hit(int x, int y, int i)
        {
            float v = speed[i];
            speed[i] = 0;
            byte m = mat[i];
            float bounce = Material.All[m].kind == Kind.Powder ? .5f : 1;      // grains catch on each other, liquid flies
            if (flying.Count >= MostDrops || Chance() > bounce * Math.Min(.6f, Material.All[m].density * v * Weighty)) return false;

            // into a lighter liquid: the liquid is what gets thrown, and the newcomer takes its place
            if (y > 0 && Material.All[mat[(y - 1) * W + x]].kind == Kind.Liquid && mat[(y - 1) * W + x] != m && Yields(m, x, y - 1))
            {
                Throw(x, y - 1, v);
                int j = Swap(x, y, x, y - 1);
                speed[j] = v * .5f;
                return true;
            }
            if (y + 1 < H && mat[(y + 1) * W + x] != (byte)Mat.Air) return false;      // buried at once: nothing to throw
            Throw(x, y, v);
            return true;
        }

        void Throw(int x, int y, float v)
        {
            int i = y * W + x;
            float way = (Roll() & 1) == 0 ? 1 : -1;
            flying.Add(new Drop
            {
                x = x + .5f, y = y + .5f, mat = mat[i], shade = shade[i],
                vx = way * Math.Min(Highest, v * (.12f + .25f * Chance())),
                vy = Math.Min(Highest, v * (.2f + .25f * Chance())),
            });
            mat[i] = (byte)Mat.Air; speed[i] = 0;
            Wake(x, y);
            Mark(x - Sight, y, x + Sight, y + 1);
        }

        void Fly()
        {
            for (int n = flying.Count - 1; n >= 0; n--)
            {
                var d = flying[n];
                d.vy -= Pull;
                int steps = 1 + (int)Math.Max(Math.Abs(d.vx), Math.Abs(d.vy));
                bool down = false;
                for (int k = 0; k < steps && !down; k++)
                {
                    float nx = d.x + d.vx / steps, ny = d.y + d.vy / steps;
                    int cx = (int)Math.Floor(nx), cy = (int)Math.Floor(ny);
                    if (In(cx, cy) && mat[cy * W + cx] == (byte)Mat.Air) { d.x = nx; d.y = ny; }
                    else down = true;
                }
                if (down) down = Land(d);
                if (down) flying.RemoveAt(n); else flying[n] = d;
            }
        }

        // back into the grid where it is, or the nearest free cell above; false when there is none yet, so it keeps trying
        bool Land(Drop d)
        {
            int x = (int)Math.Floor(d.x), y = (int)Math.Floor(d.y);
            for (int up = 0; up < H; up++)
                for (int k = 0; k < 3; k++)
                {
                    int X = x + (k == 0 ? 0 : k == 1 ? -up : up), Y = y + up;
                    if (!In(X, Y) || mat[Y * W + X] != (byte)Mat.Air) continue;
                    Put(X, Y, d.mat, d.shade);
                    return true;
                }
            return false;
        }
    }
}
