using System;
using System.Collections.Generic;

namespace Core
{
    // The player: a box of 10 x 28 cells with its own control, not a physics body (as in Noita). Rock and sand hold it up: sand is
    // never pushed aside. Liquid is moved out of its way, none of it erased. While it stands in the grid its cells are Mat.Actor,
    // which nothing flows into.
    public sealed class Player
    {
        public const int Wide = 10, Tall = 28;
        public const float Weight = 3;                   // per cell: more than oil, less than water, so it floats low in water and sinks in oil
        public const float Load = 1200;                  // what it weighs on an object it stands on, against a crate of 32 x 32 at 2560
        public const float Run = 180f / 60, Jump = 150f / 60;      // cells a step: 6 body widths a second, and a jump of about its own height
        const int Stair = 12;                            // the highest step walked up
        const int Lift = 4;                              // cells it rises in one step of time while walking up: a stair takes a moment
        const float Stroke = 100f / 60;                   // speed of a swimming stroke, up or down

        public float X, Y, Vx, Vy;                       // the bottom left corner, in cells
        public bool Grounded { get; private set; }
        public float Submerged { get; private set; }     // the share of its height in liquid
        public int Cx => atX;                            // the cell of its bottom left corner as written in the grid
        public int Cy => atY;

        public const float Full = 100;
        public float Health { get; private set; } = Full;
        public bool Immortal = true;                      // what hurts him shows, and blasts push him, but his health stays: the sandbox starts like this
        public float Pain { get; private set; }          // 1 when just hurt, fading to 0: for whoever draws him
        public bool Dead => waiting > 0;
        // the jetpack: the jump key held on. It climbs as fast as he jumps, for three seconds, and fills on the ground in half a second
        public bool Endless = true;                       // it never runs out: the sandbox starts like this
        public float Fuel { get; private set; } = 1;      // the share of the tank
        public bool Flying { get; private set; }
        const int Tank = 180, Tap = 7, Pause = 44;        // steps it lasts, steps of holding until it lights, steps in the air until it fills
        int holding, aloft;
        const int Rest = 120;                            // steps from his death until he is back where he began
        int waiting;
        readonly int homeX, homeY;

        readonly Cells grid;
        float current;                                   // of the liquid that goes through him, in cells a step
        int atX, atY;                                    // where its cells are written
        bool written;
        public int PushX, PushY, Push;                   // a cell of an object it is walking into, and which way; Push 0 when it is not

        public Player(Cells grid, int x, int y) { this.grid = grid; homeX = x; homeY = y; MoveTo(x, y); }

        public void MoveTo(int x, int y)
        {
            while (y < grid.H && !Fits(x, y)) y++;       // never into rock or sand: up to the first room for it
            if (y >= grid.H) return;
            if (Dead) { waiting = 0; Health = Full; Pain = 0; }
            X = x; Y = y; Vx = Vy = 0;
            Write(x, y, 0);
        }

        // what a cell beside him does to him, in health a second when enough of it touches him
        float Harm(int x, int y)
        {
            if (!grid.In(x, y)) return 0;
            int i = y * grid.W + x;
            var m = grid.Get(x, y);
            if (grid.charge[i] != 0 && m != Mat.Crystal) return 40;
            if (grid.OnFire(i)) return m == Mat.Thermite ? 80 : 25;
            switch (m)
            {
                case Mat.Lava: case Mat.Molten: case Mat.MoltenGlass: return 100;
                case Mat.Molecular: return 80;
                case Mat.Spark: return 40;
                case Mat.Acid: return 35;
                case Mat.Fire: return 25;
                case Mat.AcidVapour: return 15;
                default: return 0;
            }
        }

        // what touches him hurts him, and what explodes near him hurts him and throws him
        void Feel()
        {
            Pain = Math.Max(0, Pain - .05f);
            float sum = 0, worst = 0;
            void Touch(int x, int y) { float harm = Harm(x, y); sum += harm; worst = Math.Max(worst, harm); }
            for (int dy = 0; dy < Tall; dy++) { Touch(atX - 1, atY + dy); Touch(atX + Wide, atY + dy); }
            for (int dx = 0; dx < Wide; dx++) { Touch(atX + dx, atY - 1); Touch(atX + dx, atY + Tall); }
            float hurt = Math.Min(worst, sum / Wide) / 60;             // as many cells as he is wide are enough for all of it

            float blow = 0, px = 0, py = 0;
            foreach (var (x, y, r) in grid.blasts)
            {
                float dx = Math.Max(atX - x, Math.Max(0, x - atX - Wide + 1)), dy = Math.Max(atY - y, Math.Max(0, y - atY - Tall + 1));
                float power = 1 - (float)Math.Sqrt(dx * dx + dy * dy) / (3 * r);
                if (power <= 0) continue;
                float cx = atX + Wide * .5f - x, cy = atY + Tall * .5f - y, far = Math.Max(1, (float)Math.Sqrt(cx * cx + cy * cy));
                blow += 12 * power; px += cx / far * power * 1.5f; py += (cy / far + .5f) * power * 1.5f;
            }
            if (blow > 0)
            {
                hurt += Math.Min(blow, 45);                             // a whole keg at once throws him no harder than this
                Vx = Math.Max(-Thrown, Math.Min(Thrown, Vx + px)); Vy = Math.Max(-Thrown, Math.Min(Thrown, Vy + py));
            }
            if (hurt <= 0) return;
            Pain = 1;
            if (Immortal) return;
            Health = Math.Max(0, Health - hurt);
            if (Health > 0) return;
            waiting = Rest; Push = 0; written = false; Flying = false; Fuel = 1;
            for (int dy = 0; dy < Tall; dy++) for (int dx = 0; dx < Wide; dx++) if (grid.Get(atX + dx, atY + dy) == Mat.Actor) grid.Set(atX + dx, atY + dy, Mat.Air);
        }
        const float Thrown = 3.5f;                          // cells a step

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

        // how high it must step to go on from (x, y) towards dir; 0 when that is a wall. It takes as much level ground beyond as the
        // step is high: so it climbs stairs, and slopes of up to 45 degrees, but anything steeper stops it
        int Climb(int x, int y, int dir)
        {
            for (int up = 1; up <= Stair && Fits(x, y + up); up++)
            {
                int k = 1;
                while (k <= up && Fits(x + dir * k, y + up)) k++;
                if (k > up) return up;
            }
            return 0;
        }

        // one step of 1/60 s. walk: -1, 0 or 1. jump: pressed just now. swim: the same key held. dive: the down key held
        public void Step(int walk, bool jump, bool swim, bool dive = false)
        {
            if (Dead) { if (--waiting == 0) { Health = Full; Pain = 0; MoveTo(homeX, homeY); } return; }
            if (Immortal) Health = Full;
            Feel();
            if (Dead) return;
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
            // held up by no more than the edge of something steeper than 45 degrees it finds no footing: it slides off, and cannot jump
            int slip = 0;
            for (int d = -1; d <= 1 && Grounded; d += 2)
                if (Fits(cx + d, cy) && Fits(cx + 3 * d, cy - 4)) { slip = d; Grounded = false; }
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
            // (deep in a liquid the same key swims)
            holding = swim ? holding + 1 : 0;
            if (Endless) Fuel = 1;
            Flying = swim && s < .5f && Fuel > 0 && (holding > Tap || !Grounded && !jump && aloft > Tap);
            if (Flying)
            {
                Vy = Math.Max(Vy, Math.Min(Jump, Vy + Cells.Pull * 75 / 35));
                if (!Endless) Fuel = Math.Max(0, Fuel - 1f / Tank);
            }
            aloft = Grounded || s >= .5f ? 0 : aloft + 1;
            if (aloft == 0) Fuel = Math.Min(1, Fuel + 6f / Tank);
            else if (!swim && aloft > Pause) Fuel = Math.Min(1, Fuel + .4f / Tank);
            Vy = Math.Max(-8, Vy);

            // carried along by a current, and by deeper liquid on one side than on the other
            float push = slip;
            // what goes through him in a step, over the rows it has to do it, is how fast it runs
            current += (Math.Max(-2.5f, Math.Min(2.5f, grid.Passed / (float)Math.Max(6, rows))) - current) * .3f;
            if (s >= .5f)
            {
                push += flow * s + current * s;
                if (walls == 0 && Math.Abs(left - right) >= 2) push += (left - right) / (float)Tall * .8f;
            }

            // walking against an object too high to step on, or about to in this step: whoever moves the objects reads this and shoves
            Push = 0;
            int ahead = 1;
            while (walk != 0 && ahead <= 3 && Fits(cx + walk * ahead, cy)) ahead++;
            if (walk != 0 && ahead <= 3 && Climb(cx + walk * (ahead - 1), cy, walk) == 0)
                for (int dy = 0; dy < Tall && Push == 0; dy++)
                {
                    int x = walk > 0 ? cx + Wide + ahead - 1 : cx - ahead;
                    if (grid.Holds(x, cy + dy)) { Push = walk; PushX = x; PushY = cy + dy; }
                }

            bool stood = Grounded && Vy <= 0;
            float nx = X + Vx + push;
            int to = (int)Math.Floor(nx), dir = Math.Sign(to - cx), lift = Lift;
            while (cx != to)
            {
                if (Fits(cx + dir, cy)) { cx += dir; continue; }
                int up = Climb(cx, cy, dir), rise = Math.Min(up, lift);
                cy += rise; Y += rise; lift -= rise;
                if (rise > 0) Vy = Math.Max(Vy, 0);                   // the foot is on the step: it does not drop back
                if (up > 0 && rise == up) { cx += dir; continue; }
                nx = cx; if (up == 0) Vx = 0;                          // a wall; or the rest of the stair, in the next step
                break;
            }
            X = nx;
            // walking down a slope it keeps its feet on the ground, or it could not jump from one
            if (stood && s < .5f && cx != atX && Fits(cx, cy - 1))
                for (int down = 1; down <= Math.Abs(cx - atX); down++)      // as steep as it climbs: off anything steeper it falls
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
            if (!grid.MakeRoom(taken, Inside, left, x + Wide / 2, hit, false)) return;      // no room at all: better not to be written
            foreach (var (X, Y) in taken) grid.Set(X, Y, Mat.Actor);
            atX = x; atY = y; written = true;
        }
    }
}
