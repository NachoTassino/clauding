using System;

namespace Core
{
    // The player struck by an object: pushed, or thrown to the ground and passed over
    public sealed partial class Player
    {
        public bool Down { get; private set; }           // he lies on the ground, out of the grid: objects go over him
        public int Fallen { get; private set; }          // steps he has been lying
        public int Rising { get; private set; }          // steps left until he stands again, once nothing lies on him (0: he stands, or cannot get up yet)
        public int Falls { get; private set; } = 1;      // the way he fell: -1 or 1
        public float Pressed;                            // the mass of what lies on him in this step (Clash.cs says it), for the harm and for how fast he crawls
        public int Bed = -1;                             // the row of an object he lies on, as a raft (Clash.cs says it): all others he falls through
        public bool Heaves;                              // he is getting up with what lies on him, that he can lift (Clash.cs says it)
        int hindered;                                    // steps in which he could not get up
        int shoved;                                      // steps in which his legs hardly hold him yet
        public bool Staggers => shoved > 0;              // for whoever draws him
        const float Footing = .035f;
        const float Crawl = .5f;                         // cells a step, with nothing on him
        public const int Rise = 30, Lies = 30;                  // steps it takes to get up, and that he lies at least

        // a push of an object, in cells a step: he goes with it for a moment
        public void Shove(float vx, float vy) { Vx += vx; Vy += vy; shoved = Math.Max(shoved, Math.Min(20, (int)(Math.Abs(vx) * 25))); }

        // whether a wall is behind him that he cannot step on, that way
        public bool Backed(int way)
        {
            for (int dy = Stair, x = way > 0 ? atX + Wide : atX - 1; dy < Tall; dy++) if (grid.KindAt(x, atY + dy) == Kind.Static && !grid.Holds(x, atY + dy)) return true;
            return false;
        }

        // what he stands on goes that way, so many cells in this step, and he with it
        public void Ride(float by)
        {
            if (Math.Abs(by) < .04f) return;
            X += by; int to = (int)Math.Floor(X), x = atX, dir = Math.Sign(to - x);
            while (x != to && Fits(x + dir, atY)) x += dir;
            if (x != to) X = x;
            if (x == atX) return;
            if (Down) atX = x; else Write(x, atY, 0);
        }

        // he comes down on something, and no fall hurts him. An object may be falling too, and he goes down with it: that is for whoever moves the objects to say
        float alit;
        void Alight(float fast, int x, int y) { for (int dx = 0; dx < Wide; dx++) if (grid.Holds(x + dx, y - 1)) { alit = fast; return; } }
        public void Alights(float sinks) { if (alit == 0) return; Vy = Math.Min(Vy, -Math.Min(alit, sinks)); alit = 0; }

        // what lies on him hurts him little by little: so many points in this step
        float ache;
        public void Ache(float harm) { if (Dead) return; ache = harm > 0 ? ache + harm : 0; if (ache < 1) return; ache--; Pain = Math.Max(Pain, .5f); Cause = "el peso de lo que te cayó encima"; Lose(1); }

        // thrown to the ground, `way` is where he falls to (0: either)
        public void Fell(int way)
        {
            if (Down || Dead) return; if (Ducked) { Duck(false); if (Ducked) return; }      // (where he cannot stand, he cannot fall)
            Down = true; Fallen = Rising = shoved = 0; Pressed = 0; Heaves = false; Bed = -1; if (way != 0) Falls = way;
            Push = 0; Flying = false; holding = 0; HitX = HitY = 0; Hit = 0;
            for (int dy = 0; dy < Tall; dy++) for (int dx = 0; dx < Wide; dx++) if (grid.Get(atX + dx, atY + dy) == Mat.Actor) grid.Set(atX + dx, atY + dy, Mat.Air);
            written = false;
        }

        // on his feet at once, as when he is put somewhere else
        void Upright() { Down = false; alit = ache = 0; Fallen = Rising = shoved = 0; Pressed = 0; Bed = -1; Heaves = false; }

        // a step of his while he lies there
        void Lie(int walk, bool up)
        {
            Fallen++; HitX = HitY = 0; Hit = 0; Push = 0; Flying = false;
            if (!Fits(atX, atY)) { Escape(); return; }           // something set round him: ice, cement
            int wet = 0; for (int dy = 0; dy < Tall; dy++) if (grid.KindAt(atX + Wide / 2, atY + dy) == Kind.Liquid) wet++;
            Submerged = wet / (float)Tall; bool swims = Submerged > .5f;
            Grounded = !Fits(atX, atY - 1) || Bed == atY;
            if (Grounded && Vy <= 0) flung = false;

            if (walk == 0) walk = Clear();
            float speed = Crawl / (1 + Pressed / 400) * Ease, grip = Grounded ? .1f : .02f;
            Vx += Math.Max(-grip, Math.Min(grip, (Rising > 0 && !Heaves ? 0 : walk) * speed - Vx));      // (getting up he goes nowhere, or with the key held he would crawl under the next thing)
            Vy = Math.Max(swims ? -1 : -8, Vy - Cells.Pull);
            // out of a hole by its walls: by the one he crawls against, or by both when it is hardly wider than he is
            if (up && (Pressed > 0 || Fallen > Lies && Room() == int.MaxValue) && (walk != 0 && !Fits(atX + walk, atY) || !Fits(atX - 4, atY) && !Fits(atX + 4, atY))) Vy = Math.Max(Vy, speed);

            int cx = atX, cy = atY; float nx = X + Vx;
            int lift = Lift;
            for (int to = (int)Math.Floor(nx), dir = Math.Sign(to - cx); cx != to;)
            {
                if (Fits(cx + dir, cy)) { cx += dir; continue; }
                int high = Climb(cx, cy, dir), rise = Math.Min(high, lift); cy += rise; Y += rise; lift -= rise;
                if (rise > 0) Vy = Math.Max(Vy, 0);
                if (high > 0 && rise == high) { cx += dir; continue; }
                nx = cx; if (high == 0) Vx = 0; break;
            }
            X = nx;
            // down a slope he keeps to the ground, or he would never be still enough to get up
            if (Grounded && Vy <= 0 && cx != atX && lift == Lift && cy != Bed && Fits(cx, cy - 1))
                for (int down = 1; down <= Lift; down++) if (!Fits(cx, cy - down - 1)) { cy -= down; Y -= down; break; } else if (!Fits(cx, cy - down)) break;
            for (int k = 0; k < 3 && cy < Bed && Fits(cx, cy + 1); k++) { cy++; Y = cy; Vy = Math.Max(Vy, 0); }      // what he lies on comes up with him
            float ny = Y + Vy;
            for (int to = (int)Math.Floor(ny), dir = Math.Sign(to - cy); cy != to;)
            {
                if (Fits(cx, cy + dir) && !(dir < 0 && cy == Bed)) { cy += dir; continue; }
                if (dir < 0 && !swims && !wading) Alight(-Vy, cx, cy);
                ny = cy; Vy = 0; break;
            }
            Y = ny; atX = cx; atY = cy;
            if (Dead) return;

            // once nothing is on him he gets up by himself, a hand further to a side if there is room only there
            if (Heaves)
            {
                if (Rising == 0) Rising = 2 * Rise; else if (Rising > 1) Rising--;      // (up with it, and at the end he waits until it is out of his way)
                if (Rising > 1) return;
            }
            int room = Fallen >= Lies && (Pressed == 0 || Heaves) && (Grounded || swims) ? Room() : int.MaxValue;
            if (room == int.MaxValue) { if (Heaves) return; if (++hindered > 10) Rising = 0; else if (Rising > 1) Rising--; return; }      // (a raft that bobs under him takes his footing for a step or two)
            hindered = 0;
            if (Rising == 0) { Rising = Rise; return; }
            if (--Rising > 0) return;
            if (room != 0) X = atX + room;
            int x = atX + room; Upright(); Write(x, atY, 0);
        }

        // how far to a side he has room to stand; MaxValue: nowhere near
        int Room()
        {
            Down = false; int found = int.MaxValue;
            for (int d = 0; d <= 3 && found == int.MaxValue; d++) if (Fits(atX + d, atY)) found = d; else if (Fits(atX - d, atY)) found = -d;
            Down = true; return found;
        }

        // with nothing on him but something over him, as the side of a ball, he crawls out by himself: the way to the nearest place where he can stand, 0 when there is none
        int Clear()
        {
            if (Fallen < Lies || Pressed > 0 || !Grounded || Room() != int.MaxValue) return 0;
            for (int d = 4, open = 3; d <= Tall && open != 0; d++)
                for (int way = -1; way <= 1; way += 2)
                {
                    if ((open & (way < 0 ? 1 : 2)) == 0) continue;
                    int x = atX + way * d; Down = false; bool stands = Fits(x, atY), held = !Fits(x, atY - 1); Down = true; if (stands && held) return way;
                    for (int dy = 0; dy < Wide; dy++) if (stands || grid.KindAt(way < 0 ? x : x + Wide - 1, atY + dy) == Kind.Static) { open &= way < 0 ? 2 : 1; break; }
                }
            return 0;
        }

        // a cell a step towards the nearest place where he fits; far from any, as if he were put there
        void Escape()
        {
            Vx = Vy = 0; Rising = 0;
            for (int r = 1; r <= 60; r++)
                for (int k = 0; k < 8; k++)
                {
                    int dx = k % 4 == 0 ? 0 : k < 4 ? 1 : -1, dy = k == 0 || k == 1 || k == 5 ? 1 : k == 4 || k == 3 || k == 7 ? -1 : 0;
                    if (!Fits(atX + dx * r, atY + dy * r)) continue;
                    atX += dx; atY += dy; X = atX; Y = atY; return;
                }
            MoveTo(atX, atY);
        }
    }
}
