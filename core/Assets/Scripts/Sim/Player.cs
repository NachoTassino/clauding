using System;
using System.Collections.Generic;

namespace Core
{
    // The player: a box of 4 x 7 cells with its own control, not a physics body (as in Noita). Rock and sand hold it up: sand is
    // never pushed aside. Liquid is moved out of its way, none of it erased. While it stands in the grid its cells are Mat.Actor,
    // which nothing flows into.
    public sealed class Player
    {
        public const int Wide = 4, Tall = 7;
        public const float Weight = 3;                   // per cell: more than oil, less than water, so it floats low in water and sinks in oil
        public const float Run = 154f / 60, Jump = 95f / 60;       // cells a step (Noita)
        const int Stair = 4;                             // the highest step walked up
        const float Stroke = 50f / 60;                   // rising speed while swimming
        const float Highest = 1.8f;                      // no drop it throws rises faster than this

        public float X, Y, Vx, Vy;                       // the bottom left corner, in cells
        public bool Grounded { get; private set; }
        public float Submerged { get; private set; }     // the share of its height in liquid

        readonly Cells grid;
        int atX, atY;                                    // where its cells are written
        bool written;
        uint seed = 12345;

        public Player(Cells grid, int x, int y) { this.grid = grid; MoveTo(x, y); }

        float Chance() { seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5; return (seed & 0xffff) / 65536f; }

        public void MoveTo(int x, int y)
        {
            while (y < grid.H && !Fits(x, y)) y++;       // never into rock or sand: up to the first room for it
            if (y >= grid.H) return;
            X = x; Y = y; Vx = Vy = 0;
            Write(x, y, 0);
        }

        bool Blocks(int x, int y)
        {
            if (grid.Get(x, y) == Mat.Actor) return false;
            var kind = grid.KindAt(x, y);
            if (kind == Kind.Static) return true;
            if (kind != Kind.Powder) return false;
            // sand holds weight once it lies on something: a grain in the air or adrift in a liquid, or one sitting on the head, does not
            var below = grid.KindAt(x, y - 1);
            return below != Kind.Empty && below != Kind.Liquid && grid.Get(x, y - 1) != Mat.Actor;
        }

        bool Fits(int x, int y)
        {
            for (int dy = 0; dy < Tall; dy++)
                for (int dx = 0; dx < Wide; dx++)
                    if (Blocks(x + dx, y + dy)) return false;
            return true;
        }

        // one step of 1/60 s. walk: -1, 0 or 1. jump: pressed just now. swim: the same key held
        public void Step(int walk, bool jump, bool swim)
        {
            int cx = atX, cy = atY;
            // the liquid at both sides says how deep the player is, how heavy the liquid is and where it is going
            int rows = 0, left = 0, right = 0, samples = 0; float weight = 0, flow = 0; bool walled = false;
            for (int dy = 0; dy < Tall; dy++)
            {
                bool wet = false;
                for (int side = 0; side < 2; side++)
                {
                    int x = side == 0 ? cx - 1 : cx + Wide, y = cy + dy;
                    var kind = grid.KindAt(x, y);
                    if (kind == Kind.Static) walled = true;
                    if (kind != Kind.Liquid) continue;
                    wet = true; samples++;
                    if (side == 0) left++; else right++;
                    weight += Material.All[(int)grid.Get(x, y)].density;
                    flow += grid.FlowAt(x, y);
                }
                if (wet) rows++;
            }
            float s = rows / (float)Tall;
            Submerged = s;
            if (samples > 0) { weight /= samples; flow /= samples; }

            Grounded = !Fits(cx, cy - 1);
            float want = walk * Run * (1 - .5f * s), grip = Grounded ? .7f : .35f;
            Vx += Math.Max(-grip, Math.Min(grip, want - Vx));

            Vy -= Cells.Pull;
            if (s > 0)
            {
                Vy += Cells.Pull * weight / Weight * s;          // lifted by the weight of the liquid it has pushed aside
                Vy *= 1 - .12f * s;
                if (swim) Vy = Math.Max(Vy, Stroke);
                else if (Math.Abs(Vy) < .15f && Math.Abs(rows - Tall * Weight / weight) <= 1) Vy = 0;     // afloat: at rest, not bobbing for ever
            }
            if (jump && (Grounded || s > 0 && s < 1)) Vy = Jump;
            Vy = Math.Max(-8, Vy);

            // carried along by a current, and by deeper liquid on one side than on the other
            float push = 0;
            if (s >= .5f)
            {
                push = flow * s;
                if (!walled && Math.Abs(left - right) >= 2) push += (left - right) / (float)Tall * .8f;
            }

            bool stood = Grounded && Vy <= 0;
            float nx = X + Vx + push;
            int to = (int)Math.Floor(nx), dir = Math.Sign(to - cx);
            while (cx != to)
            {
                if (Fits(cx + dir, cy)) { cx += dir; continue; }
                int up = 1;
                while (up <= Stair && !(Fits(cx, cy + up) && Fits(cx + dir, cy + up))) up++;
                if (up > Stair) { nx = cx; Vx = 0; break; }
                cx += dir; cy += up; Y += up;
            }
            X = nx;
            // walking down a slope it keeps its feet on the ground, or it could not jump from one
            if (stood && s < .5f && cx != atX && Fits(cx, cy - 1))
                for (int down = 1; down <= Stair; down++)
                    if (!Fits(cx, cy - down - 1)) { cy -= down; Y -= down; break; }
                    else if (!Fits(cx, cy - down)) break;

            float hit = -Vy, ny = Y + Vy;
            int toY = (int)Math.Floor(ny), dirY = Math.Sign(toY - cy);
            while (cy != toY)
            {
                if (Fits(cx, cy + dirY)) { cy += dirY; continue; }
                ny = cy; Vy = 0; break;
            }
            Y = ny;
            if (cx != atX || cy != atY) Write(cx, cy, hit);
        }

        // lifts the box out of the grid and writes it at (x, y). The loose matter it now covers changes places with the cells it
        // leaves, or else comes out on the nearest open surface. Only a hit faster than running throws any of it
        void Write(int x, int y, float hit)
        {
            bool Inside(int X, int Y) => X >= x && X < x + Wide && Y >= y && Y < y + Tall;
            var left = new List<(int x, int y)>();
            if (written)
                for (int dy = 0; dy < Tall; dy++)
                    for (int dx = 0; dx < Wide; dx++)
                    {
                        grid.Set(atX + dx, atY + dy, Mat.Air);
                        if (!Inside(atX + dx, atY + dy)) left.Add((atX + dx, atY + dy));
                    }

            bool Wet(int X, int Y) => !Inside(X, Y) && grid.KindAt(X, Y) == Kind.Liquid;
            var caught = new List<(int x, int y)>();
            for (int dy = 0; dy < Tall; dy++)
                for (int dx = 0; dx < Wide; dx++)
                {
                    var kind = grid.KindAt(x + dx, y + dy);
                    if (kind == Kind.Liquid || kind == Kind.Powder) caught.Add((x + dx, y + dy));
                }

            var homeless = new List<(int x, int y)>();
            foreach (var c in caught)
            {
                // a cell just left, if liquid touches it: the same row first
                int best = -1, off = int.MaxValue;
                for (int i = 0; i < left.Count; i++)
                {
                    var (X, Y) = left[i];
                    if (!Wet(X - 1, Y) && !Wet(X + 1, Y) && !Wet(X, Y - 1) && !Wet(X, Y + 1)) continue;
                    int d = Math.Abs(Y - c.y) * 100 + Math.Abs(X - c.x);
                    if (d < off) { off = d; best = i; }
                }
                if (best < 0) { homeless.Add(c); continue; }
                grid.Carry(c.x, c.y, left[best].x, left[best].y, 0, 0);
                left.RemoveAt(best);
            }

            if (homeless.Count > 0)
            {
                // out through the liquid to where there is open air with something under it
                var seen = new HashSet<(int, int)>(homeless);
                var queue = new Queue<(int x, int y)>(homeless);
                int next = 0;
                while (queue.Count > 0 && next < homeless.Count)
                {
                    var (X, Y) = queue.Dequeue();
                    foreach (var (dx, dy) in new[] { (0, 1), (1, 0), (-1, 0), (0, -1) })
                    {
                        int u = X + dx, v = Y + dy;
                        if (next >= homeless.Count || Math.Abs(u - x) > 40 || v < y - 10 || v > y + 60 || !seen.Add((u, v))) continue;
                        if (Inside(u, v) || grid.KindAt(u, v) == Kind.Liquid) { queue.Enqueue((u, v)); continue; }
                        if (grid.Get(u, v) != Mat.Air || grid.Get(u, v - 1) == Mat.Air && !Inside(u, v - 1)) continue;
                        var from = homeless[next++];
                        float vx = 0, vy = 0;
                        if (hit > Run && grid.KindAt(from.x, from.y) == Kind.Liquid && Chance() < .7f)
                        {
                            float thick = 1 - 1.5f * Material.All[(int)grid.Get(from.x, from.y)].viscosity;
                            vy = Math.Min(Highest, hit * (.2f + .3f * Chance()) * thick);
                            vx = (u < x + Wide / 2 ? -1 : 1) * hit * .2f * Chance() * thick;
                        }
                        grid.Carry(from.x, from.y, u, v, vx, vy);
                        left.Remove((u, v));
                    }
                }
                // nowhere open: into any of the cells just left, of which there are always enough
                for (; next < homeless.Count && left.Count > 0; next++)
                {
                    grid.Carry(homeless[next].x, homeless[next].y, left[0].x, left[0].y, 0, 0);
                    left.RemoveAt(0);
                }
                if (next < homeless.Count) return;        // no room at all: better not to be written than to erase matter
            }

            for (int dy = 0; dy < Tall; dy++)
                for (int dx = 0; dx < Wide; dx++) grid.Set(x + dx, y + dy, Mat.Actor);
            atX = x; atY = y; written = true;
        }
    }
}
