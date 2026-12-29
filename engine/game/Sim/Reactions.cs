using System;
using System.Collections.Generic;

namespace Core
{
    // What the materials do to each other on contact (fire and lava are in Heat.cs).
    public sealed partial class Cells
    {

        // what a loose material does to its neighbours before it moves. True when it is no longer there to move
        bool Reacts(int x, int y, int i, Mat m) => m switch
        {
            Mat.Lava => Lava(x, y), Mat.Acid => Acid(x, y), Mat.Molecular => Acid(x, y), Mat.Alloy => Blend(x, y, i), _ when Material.All[(int)m].sets != Mat.Air => Molten(x, y, i),
            Mat.Freezing => Freezing(x, y), Mat.Cement => Cement(x, y, i), Mat.Salt => Salt(x, y), Mat.Sodium => Sodium(x, y, i),
            _ when m >= Mat.Ichor => Spills_(x, y, i, m), Mat.Soil => Soil(x, y), Mat.Snow => Snow(x, y), Mat.Phosphorus => Phosphorus(x, y, i),
            _ => false
        };

        static bool Wet(Mat m) => m == Mat.Water || m == Mat.Brine || m == Mat.Blood || m == Mat.Holy;

        // loose earth lying in water packs, in a second or two
        bool Soil(int x, int y)
        {
            if (Open(x, y - 1) || KindAt(x, y - 1) == Kind.Liquid) return false;
            float packs = 0; for (int k = 0; k < 8; k++) if (Wet(Get(x + Ax[k], y + Ay[k]))) packs = .012f;
            // and under any weight, through as much loose earth as lies between: him, an object, a liquid, another powder, or earth that
            // has packed already. Loose earth alone is no weight, or there would be no heap of it
            int up = 1; while (up < 24 && Get(x, y + up) == Mat.Soil) up++;
            if (In(x, y + up)) { int i = (y + up) * W + x; byte over = mat[i]; var kind = Kinds[over]; if (over == (byte)Mat.Actor || held[i] || kind == Kind.Liquid || kind == Kind.Powder && over != (byte)Mat.Soil || over == (byte)Mat.Dirt && life[i] != 0) packs = Math.Max(packs, .02f); }
            if (packs == 0) return false;
            Wake(x, y); if (Chance() >= packs) return false; Harden(x, y, Mat.Dirt); return true;
        }

        // snow goes in water, and on what is hot (see Heat)
        bool Snow(int x, int y)
        {
            for (int k = 0; k < 8; k++)
                if (Wet(Get(x + Ax[k], y + Ay[k]))) { Wake(x, y); if (Chance() >= .004f) return false; Set(x, y, Mat.Water); return true; }
            return false;
        }

        // phosphorus with air beside it catches by itself in a few seconds
        bool Phosphorus(int x, int y, int i)
        {
            if (life[i] != 0) return false; bool air = false; int same = 0;
            for (int k = 0; k < 8; k++) { var there = Get(x + Ax[k], y + Ay[k]); air |= there == Mat.Air; if (there == Mat.Phosphorus) same++; }
            if (air) { Wake(x, y); if (Chance() < (same < 2 ? .002f : .0001f)) Ignite(x, y); }      // (a stray grain, by itself, no later than a heap does)
            return false;
        }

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
                if (there != Mat.Water && there != Mat.Ice && there != Mat.Snow || !In(X, Y)) continue;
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
            for (int k = 0; k < 8 && !rim; k++) { var there = Get(x + Ax[k], y + Ay[k]); rim = there == Mat.Air || there == Mat.Rock || there == Mat.Gravel; }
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
                if (there == Mat.Ash) { Wake(x, y); if (Chance() >= .4f * keen) continue; Set(X, Y, Mat.Salt); Set(x, y, vapour ? Mat.Steam : Mat.Water); return true; }      // it undoes it: water and salt
                float bite = vapour && Wet(there) ? 0 : Material.All[(int)there].eaten;
                if (bite == 0) continue;
                Wake(x, y);                                                // stay at it while there is something to eat
                if (Chance() >= bite * keen) continue;
                Mat gas = Material.All[(int)there].fizzes; Set(X, Y, gas);
                if (Chance() < .5f) { Set(x, y, gas); return true; }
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
        // shortcut: a piece of more than 600 cells counts as held, so a large block of ice hangs in mid air; look through all of it when that matters.
        void Harden(int x, int y, Mat m) { Set(x, y, m); life[y * W + x] = 1; }
        static readonly bool[] Crusts = Array.ConvertAll(Material.All, m => m.loosens != Mat.Air && m.loosens != Mat.DiamondDust);      // (the life of a diamond is how much it shines)
        static bool Crust(byte m) => Crusts[m];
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
                    if (In(X, Y) && held[j] && k != 1) continue;      // what lies on it, or beside it, does not hold it up
                    if (!In(X, Y) || !Crust(mat[j]) || life[j] == 0 || held[j] || piece.Count > 600 || seen[j] > judged && seen[j] != tour) return false;      // something holds it
                    if (seen[j] == tour) continue;
                    seen[j] = tour; piece.Add(j);
                }
            foreach (int i in piece) Set(i % W, i / W, Material.All[mat[i]].loosens is var to && to is Mat.Sand or Mat.Gravel ? Mat.Air : to);      // (stone goes, with no rubble)
            return true;
        }
        readonly List<int> piece = new List<int>();

        // molten metal or glass: it heats like lava, water quenches it into its powder, and in the air it sets again in a while.
        // True when it is no longer molten
        bool Molten(int x, int y, int i)
        {
            ref readonly var info = ref Material.All[mat[i]];
            for (int k = 0; k < 8; k++)
            {
                int X = x + Ax[k], Y = y + Ay[k];
                if (!In(X, Y)) continue;
                if (Wet((Mat)mat[Y * W + X])) { Boil(X, Y); Set(x, y, info.quenched); return true; }
                Heat(X, Y); if (Material.All[(int)info.sets].melting > 0) Melt(X, Y, 0, .02f);      // (one that melts so easily is not hot enough to melt another, or they would keep each other molten)
                if (Material.All[mat[Y * W + X]].burns != 0 && !(mat[i] == (byte)Mat.Molten && mat[Y * W + X] == (byte)Mat.Coal) && Chance() < .1f) Ignite(X, Y);      // (coal goes into iron, see Alloy)
            }
            Wake(x, y);
            if (Mingle(x, y, i)) return true;
            if (!Open(x, y - 1) && warmth[i] < Point((byte)info.sets) && Chance() < .25f && --life[i] == 0) { Harden(x, y, info.sets); return true; }      // not in mid air
            return false;
        }

        // what a flame, lava or molten metal does to a neighbour that needs no more than the heat
        void Heat(int x, int y)
        {
            if (!In(x, y)) return;
            var there = (Mat)mat[y * W + x];
            if (there is Mat.Fumes or Mat.Gunpowder or Mat.Guano) Ignite(x, y);
            else if ((there == Mat.Ice || there == Mat.Snow) && Chance() < .4f) Set(x, y, Mat.Water);
            else if (there == Mat.Clay) { if (Chance() < .08f) Set(x, y, Mat.Rock); }
            else if (there == Mat.Molecular && Chance() < .05f) Set(x, y, Mat.AcidVapour);
            else if (there == Mat.Acid && Chance() < .05f) Set(x, y, Mat.Fumes);
        }

        // Harm is whole points. What hurts little by little is said by the second and taken by the step: the sixtieths wait here until they
        // make a point. Whoever is hurt begins with nearly one, so that all he has lost is always rounded up
        public const int Rest = 59;
        public static int Due(ref int owed, int second) { owed += second; int whole = owed / 60; owed -= whole * 60; return whole; }

        // what a cell does to the player, or to an object with a life, that touches it: in health a second, when enough of it does
        public int Harm(int x, int y)
        {
            if (!In(x, y)) return 0;
            int i = y * W + x;
            if (charge[i] != 0 && mat[i] != (byte)Mat.Crystal) return (int)Math.Ceiling(40 * Strength(i));
            return OnFire(i) ? Material.All[mat[i]].alight : Material.All[mat[i]].harm;
        }

        // a cell of new matter comes out at (x, y) with this speed, in cells a step, making room for itself. False when it cannot
        public bool Spout(int x, int y, Mat m, float sideways, float up)
        {
            if (!In(x, y) || KindAt(x, y) == Kind.Static) return false;
            bool alight = Get(x, y) == Mat.Fire;
            if (Get(x, y) != Mat.Air) MakeRoom(new List<(int x, int y)> { (x, y) }, (X, Y) => X == x && Y == y, new List<(int x, int y)>(), x, 0, true);
            return Appear(x, y, m, sideways, up, alight);
        }
        bool Appear(int x, int y, Mat m, float sideways, float up, bool alight)
        {
            if (!Open(x, y)) return false;
            Set(x, y, m);
            int i = y * W + x;
            vx[i] = sideways; vy[i] = up; alone[i] = true;
            if (alight) Ignite(x, y);
            return true;
        }

    }
}
