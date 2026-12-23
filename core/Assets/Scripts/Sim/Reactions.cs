using System;
using System.Collections.Generic;

namespace Core
{
    // What the materials do to each other on contact (fire and lava are in Heat.cs).
    public sealed partial class Cells
    {
        // the explosions of the last step, for whoever moves what is not in the grid
        public readonly List<(int x, int y, int r)> blasts = new List<(int x, int y, int r)>();

        // what a loose material does to its neighbours before it moves. True when it is no longer there to move
        bool Reacts(int x, int y, int i, Mat m) => m switch
        {
            Mat.Lava => Lava(x, y), Mat.Acid => Acid(x, y), Mat.Molecular => Acid(x, y), Mat.Molten => Molten(x, y, i), Mat.MoltenGlass => Molten(x, y, i),
            Mat.Freezing => Freezing(x, y), Mat.Cement => Cement(x, y, i), Mat.Salt => Salt(x, y), Mat.Sodium => Sodium(x, y, i),
            _ => false
        };

        static bool Wet(Mat m) => m == Mat.Water || m == Mat.Brine;

        // water boils off; brine leaves the salt that was in it
        void Boil(int x, int y) => Set(x, y, Get(x, y) == Mat.Brine && Chance() < .5f ? Mat.Salt : Mat.Steam);

        // salt dissolves in the water it touches, grain by grain, one of water for each; and it melts ice
        bool Salt(int x, int y)
        {
            for (int k = 0; k < 8; k++)
            {
                int X = x + Ax[k], Y = y + Ay[k];
                var there = In(X, Y) ? Get(X, Y) : Mat.Rock;
                // under brine it goes on dissolving into the water over that, or a heap would lie for ever under its own brine
                for (int up = 0; there == Mat.Brine && up < Sight; up++) if (Get(X, ++Y) != Mat.Brine) there = Get(X, Y);
                if (there != Mat.Water && there != Mat.Ice || !In(X, Y)) continue;
                Wake(x, y);
                if (Chance() >= (there == Mat.Water ? .03f : .02f)) continue;
                Set(X, Y, Mat.Brine);
                if (there == Mat.Water || Chance() < .4f) { Set(x, y, Mat.Brine); return true; }
            }
            return false;
        }

        // sodium that touches water makes gas of it and goes off a moment later
        bool Sodium(int x, int y, int i)
        {
            for (int k = 0; k < 8 && life[i] == 0; k++)
            {
                int X = x + Ax[k], Y = y + Ay[k];
                var there = In(X, Y) ? Get(X, Y) : Mat.Rock;
                if (!Wet(there) && there != Mat.Acid) continue;
                life[i] = (byte)(2 + Roll() % 14);
                if (Chance() < .5f) Set(X, Y, Mat.Fumes);
                Wake(x, y);
            }
            return false;
        }

        // cement sets into rock little by little, wet or dry, but not in mid air: in some fifteen seconds where it meets air or what is
        // already hard, and from there inwards, in twice as long
        bool Cement(int x, int y, int i)
        {
            Wake(x, y);
            if (Open(x, y - 1)) return false;
            bool rim = false;
            for (int k = 0; k < 8 && !rim; k++) { var there = Get(x + Ax[k], y + Ay[k]); rim = there == Mat.Air || there == Mat.Rock; }
            if (Chance() > (rim ? .27f : .12f) || --life[i] != 0) return false;
            Harden(x, y, Mat.Rock);
            return true;
        }

        // acid burns water, metal, rock, sand and wood: what it eats comes off as flammable gas, and the acid is partly used up.
        // True when this cell of acid is gone
        bool Acid(int x, int y)
        {
            // its vapour eats as it does, slower, and not into water; molecular acid, two and a half times as fast
            var me = (Mat)mat[y * W + x];
            bool vapour = me == Mat.AcidVapour;
            float keen = vapour ? .5f : me == Mat.Molecular ? 2.5f : 1;
            for (int k = 0; k < 8; k++)
            {
                int X = x + Ax[k], Y = y + Ay[k];
                if (!In(X, Y)) continue;
                var there = (Mat)mat[Y * W + X];
                float bite = Wet(there) ? vapour ? 0 : .06f : there == Mat.Metal || there == Mat.Filings ? .03f
                    : there == Mat.Wood ? .03f : there == Mat.Sand || there == Mat.Gunpowder || there == Mat.Salt || there == Mat.Cement || there == Mat.Coal || there == Mat.Thermite ? .02f : there == Mat.Rock || there == Mat.Ice ? .006f : 0;
                if (bite == 0) continue;
                Wake(x, y);                                                // stay at it while there is something to eat
                if (Chance() >= bite * keen) continue;
                Set(X, Y, Mat.Fumes);
                if (Chance() < .5f) { Set(x, y, Mat.Fumes); return true; }
            }
            // left in the open it slowly gives off gas
            if (me == Mat.Acid && Get(x, y + 1) == Mat.Air && Chance() < .0005f) Set(x, y + 1, Mat.Fumes);
            return false;
        }

        // ice chills the water beside it, and freezes it where the water also meets air: a skin that creeps over a pool
        // (ice that is a loose object only chills: what it froze would be terrain, and hold it fast)
        void Ice(int x, int y)
        {
            if (held[y * W + x]) return;
            for (int k = 0; k < 8; k++)
            {
                int X = x + Ax[k], Y = y + Ay[k];
                if (Get(X, Y) != Mat.Water || Get(X, Y + 1) != Mat.Air && Get(X - 1, Y) != Mat.Air && Get(X + 1, Y) != Mat.Air) continue;
                Wake(x, y);
                if (Chance() < .008f) Harden(X, Y, Mat.Ice);
            }
        }

        // A solid that formed by itself, from what froze or set, is marked by its life. When nothing holds it any longer, because it
        // set in mid air or what was under it went away, it comes loose rather than hang there: ice as water, the others as grains.
        // What was drawn is terrain and stays where it is
        void Harden(int x, int y, Mat m) { Set(x, y, m); life[y * W + x] = 1; }
        static bool Crust(byte m) => m == (byte)Mat.Rock || m == (byte)Mat.Ice || m == (byte)Mat.Metal || m == (byte)Mat.Glass;
        int judged;                              // a cell `seen` after this was found to be held, in this same step

        bool Adrift(int x, int y)
        {
            if (seen[y * W + x] > judged) return false;
            tour++;
            piece.Clear(); piece.Add(y * W + x);
            seen[y * W + x] = tour;
            for (int n = 0; n < piece.Count; n++)
                for (int k = 0; k < 8; k++)
                {
                    int X = piece[n] % W + Ax[k], Y = piece[n] / W + Ay[k], j = Y * W + X;
                    if (Open(X, Y)) continue;
                    if (!In(X, Y) || !Crust(mat[j]) || life[j] == 0 || held[j] || piece.Count > 600 || seen[j] > judged && seen[j] != tour) return false;      // something holds it
                    if (seen[j] == tour) continue;
                    seen[j] = tour; piece.Add(j);
                }
            foreach (int i in piece) Set(i % W, i / W, mat[i] == (byte)Mat.Ice ? Mat.Water : mat[i] == (byte)Mat.Metal ? Mat.Filings : Mat.Sand);
            return true;
        }
        readonly List<int> piece = new List<int>();

        // molten metal or glass: it heats like lava, water quenches it into metal sand or sand, and in the air it sets again in a while.
        // True when it is no longer molten
        bool Molten(int x, int y, int i)
        {
            bool metal = mat[i] == (byte)Mat.Molten;
            for (int k = 0; k < 8; k++)
            {
                int X = x + Ax[k], Y = y + Ay[k];
                if (!In(X, Y)) continue;
                if (Wet((Mat)mat[Y * W + X])) { Boil(X, Y); Set(x, y, metal ? Mat.Filings : Mat.Sand); return true; }
                Heat(X, Y);
                if (Material.All[mat[Y * W + X]].burns != 0 && Chance() < .1f) Ignite(X, Y);
            }
            Wake(x, y);
            if (!Open(x, y - 1) && Chance() < .25f && --life[i] == 0) { Harden(x, y, metal ? Mat.Metal : Mat.Glass); return true; }      // not in mid air
            return false;
        }

        // what a flame, lava or molten metal does to a neighbour that needs no more than the heat
        void Heat(int x, int y)
        {
            if (!In(x, y)) return;
            var there = (Mat)mat[y * W + x];
            if (there == Mat.Fumes || there == Mat.Gunpowder) Ignite(x, y);
            else if (there == Mat.Ice && Chance() < .4f) Set(x, y, Mat.Water);
            else if (there == Mat.Molecular && Chance() < .05f) Set(x, y, Mat.AcidVapour);
            else if (there == Mat.Acid && Chance() < .05f) Set(x, y, Mat.Fumes);
        }

        // what a cell does to the player, or to an object with a life, that touches it: in health a second, when enough of it does
        public float Harm(int x, int y)
        {
            if (!In(x, y)) return 0;
            int i = y * W + x;
            var m = Get(x, y);
            if (charge[i] != 0 && m != Mat.Crystal) return 40;
            if (OnFire(i)) return m == Mat.Thermite ? 80 : 25;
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

        // how much of an explosion gets to the nearest side of a box: 1 in the middle of it, and nothing at three times its radius
        public static float Power((int x, int y, int r) blast, int x0, int y0, int x1, int y1)
        {
            float dx = Math.Max(x0 - blast.x, Math.Max(0, blast.x - x1)), dy = Math.Max(y0 - blast.y, Math.Max(0, blast.y - y1));
            return 1 - (float)Math.Sqrt(dx * dx + dy * dy) / (3 * blast.r);
        }

        // a cell of new matter comes out at (x, y) with this speed, in cells a step, making room for itself. False when it cannot
        public bool Spout(int x, int y, Mat m, float sideways, float up)
        {
            if (!In(x, y) || KindAt(x, y) == Kind.Static) return false;
            bool alight = Get(x, y) == Mat.Fire;
            if (Get(x, y) != Mat.Air) MakeRoom(new List<(int x, int y)> { (x, y) }, (X, Y) => X == x && Y == y, new List<(int x, int y)>(), x, 0, true);
            if (!Open(x, y)) return false;
            Set(x, y, m);
            int i = y * W + x;
            vx[i] = sideways; vy[i] = up; alone[i] = true;
            if (alight) Ignite(x, y);
            return true;
        }

        // gunpowder going off: it throws the loose matter around it, breaks wood, melts ice and sets the rest of the powder off a
        // moment later, so a pile goes up as a chain. Rock and metal stand
        void Explode(int cx, int cy)
        {
            int r = 5 + (int)(Roll() % 4);
            Set(cx, cy, Mat.Fire);
            blasts.Add((cx, cy, r));
            for (int dy = -r - 3; dy <= r + 3; dy++)
                for (int dx = -r - 3; dx <= r + 3; dx++)
                {
                    int x = cx + dx, y = cy + dy, d2 = dx * dx + dy * dy;
                    if (!In(x, y) || d2 > (r + 3) * (r + 3)) continue;
                    int i = y * W + x;
                    var m = (Mat)mat[i];
                    if (d2 > r * r) { if (Material.All[mat[i]].burns != 0 && Chance() < .1f) Ignite(x, y); continue; }
                    var kind = KindOf(mat[i]);
                    if (m == Mat.Gunpowder) { if (life[i] == 0) { life[i] = (byte)(1 + Roll() % 4); Wake(x, y); } }
                    else if (m == Mat.Fumes) Ignite(x, y);
                    else if (m == Mat.Oxygen) Set(x, y, Mat.Fire);
                    else if (m == Mat.Wood) { if (Chance() < .5f) Set(x, y, Mat.Fire); else Ignite(x, y); }
                    else if (m == Mat.Ice) Set(x, y, Mat.Water);
                    else if (m == Mat.Glass) { if (Chance() < .7f) Set(x, y, Mat.Sand); }                       // it shatters
                    else if (m == Mat.Coal) Ignite(x, y);
                    else if (m == Mat.Air) { float roll = Chance(); if (roll < .12f) Set(x, y, Mat.Fire); else if (roll < .15f) Set(x, y, Mat.Smoke); }
                    else if ((kind == Kind.Powder || kind == Kind.Liquid) && Chance() < .6f)
                    {
                        float far = (float)Math.Sqrt(d2) + .5f, push = 1.2f + 2 * Chance();
                        vx[i] = dx / far * push; vy[i] = dy / far * push + .8f; side[i] = 0; alone[i] = true;
                        if (Material.All[mat[i]].burns != 0 && Chance() < .15f) Ignite(x, y);
                        Wake(x, y);
                    }
                }
        }
    }
}
