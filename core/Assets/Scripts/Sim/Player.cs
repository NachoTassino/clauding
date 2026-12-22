using System;
using System.Collections.Generic;

namespace Core
{
    // The player: a box of 16 x 30 cells with its own control, not a physics body (as in Noita). Rock and sand hold it up: sand is
    // never pushed aside. Liquid is moved out of its way, none of it erased. While it stands in the grid its cells are Mat.Actor,
    // which nothing flows into.
    public sealed class Player
    {
        public const int Wide = 16, Tall = 30;
        public const float Weight = 3;                   // per cell: more than oil, less than water, so it floats low in water and sinks in oil
        public const float Load = 1200;                  // what it weighs on an object it stands on, against a crate of 32 x 32 at 2560
        public const float Run = 180f / 60, Jump = 150f / 60;      // cells a step: 6 body widths a second, and a jump of about its own height
        const int Stair = 12;                            // the highest step walked up
        const float Stroke = 100f / 60;                   // speed of a swimming stroke, up or down

        public float X, Y, Vx, Vy;                       // the bottom left corner, in cells
        public bool Grounded { get; private set; }
        public float Submerged { get; private set; }     // the share of its height in liquid
        public int Cx => atX;                            // the cell of its bottom left corner as written in the grid
        public int Cy => atY;

        readonly Cells grid;
        int atX, atY;                                    // where its cells are written
        bool written;
        public int PushX, PushY, Push;                   // a cell of wood it is walking into, and which way; Push 0 when it is not

        public Player(Cells grid, int x, int y) { this.grid = grid; MoveTo(x, y); }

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

        // one step of 1/60 s. walk: -1, 0 or 1. jump: pressed just now. swim: the same key held. dive: the down key held
        public void Step(int walk, bool jump, bool swim, bool dive = false)
        {
            int cx = atX, cy = atY;
            // the liquid at both sides says how deep the player is, how heavy the liquid is and where it is going
            int rows = 0, left = 0, right = 0, samples = 0; float weight = 0, flow = 0; int walls = 0;
            for (int dy = 0; dy < Tall; dy++)
            {
                bool wet = false;
                for (int side = 0; side < 2; side++)
                {
                    int x = side == 0 ? cx - 1 : cx + Wide, y = cy + dy;
                    var kind = grid.KindAt(x, y);
                    if (kind == Kind.Static) walls++;
                    if (kind != Kind.Liquid) continue;
                    wet = true; samples++;
                    if (side == 0) left++; else right++;
                    weight += Material.All[(int)grid.Get(x, y)].density;
                    flow += grid.FlowAt(x, y);
                }
                if (wet) rows++;
            }
            // in a well as narrow as he is there is nothing at his sides: what he has pushed aside stands on his head
            if (walls == 2 * Tall)
                while (rows < Tall && grid.KindAt(cx + Wide / 2, cy + Tall + rows) == Kind.Liquid)
                    { weight += Material.All[(int)grid.Get(cx + Wide / 2, cy + Tall + rows)].density; samples++; rows++; }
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
                if (dive) Vy = Math.Min(Vy, -Stroke);            // swimming down, for as long as the key is held
                else if (swim) Vy = Math.Max(Vy, Stroke);
                else if (Math.Abs(Vy) < .15f && Math.Abs(rows - Tall * Weight / weight) <= 1) Vy = 0;     // afloat: at rest, not bobbing for ever
            }
            if (jump && (Grounded || s > 0 && s < 1)) Vy = Jump;
            Vy = Math.Max(-8, Vy);

            // carried along by a current, and by deeper liquid on one side than on the other
            float push = 0;
            if (s >= .5f)
            {
                push = flow * s;
                if (walls == 0 && Math.Abs(left - right) >= 2) push += (left - right) / (float)Tall * .8f;
            }

            // walking against wood too high to step on, or about to in this step: whoever moves the objects reads this and shoves
            Push = 0;
            int ahead = 1;
            while (walk != 0 && ahead <= 3 && Fits(cx + walk * ahead, cy)) ahead++;
            bool blocked = walk != 0 && ahead <= 3;
            for (int up = 1; up <= Stair && blocked; up++) blocked = !(Fits(cx, cy + up) && Fits(cx + walk * ahead, cy + up));
            if (blocked)
                for (int dy = 0; dy < Tall && Push == 0; dy++)
                {
                    int x = walk > 0 ? cx + Wide + ahead - 1 : cx - ahead;
                    if (grid.Get(x, cy + dy) == Mat.Wood) { Push = walk; PushX = x; PushY = cy + dy; }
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

        // lifts the box out of the grid and writes it at (x, y)
        void Write(int x, int y, float hit)
        {
            bool Inside(int X, int Y) => X >= x && X < x + Wide && Y >= y && Y < y + Tall;
            var left = new List<(int x, int y)>();
            var taken = new List<(int x, int y)>(Wide * Tall);
            if (written)
                for (int dy = 0; dy < Tall; dy++)
                    for (int dx = 0; dx < Wide; dx++)
                    {
                        grid.Set(atX + dx, atY + dy, Mat.Air);
                        if (!Inside(atX + dx, atY + dy)) left.Add((atX + dx, atY + dy));
                    }
            for (int dy = 0; dy < Tall; dy++)
                for (int dx = 0; dx < Wide; dx++) taken.Add((x + dx, y + dy));
            if (!grid.MakeRoom(taken, Inside, left, x + Wide / 2, hit)) return;      // no room at all: better not to be written
            foreach (var (X, Y) in taken) grid.Set(X, Y, Mat.Actor);
            atX = x; atY = y; written = true;
        }
    }
}
