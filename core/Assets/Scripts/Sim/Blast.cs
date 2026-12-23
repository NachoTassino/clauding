using System;
using System.Collections.Generic;

namespace Core
{
    // Explosions that break the terrain. The force goes out from the middle in all directions and each cell in the way takes some
    // of it, the harder the more: so it opens a crater in rock, a smaller one in metal, and what is behind a thick wall is safe.
    // What it frees, a matter and an energy, is given: another kind of explosion is only another pair. (Gunpowder has its own, one
    // small one for each grain, in Reactions; it does not break rock.)
    public sealed partial class Cells
    {
        // The explosions of the last step, for whoever moves what is not in the grid. A big one is one of these; the others, a grain's
        public readonly List<(int x, int y, int r, bool big)> blasts = new List<(int x, int y, int r, bool big)>();
        readonly List<(int x, int y, int r, Mat holds, int amount, Mat energy)> due = new List<(int, int, int, Mat, int, Mat)>();
        // cells that no explosion breaks, by index: the barrels, which have a life of their own
        public readonly HashSet<int> spared = new HashSet<int>();
        public bool Due => due.Count > 0;

        const float Might = 75;                  // cells of rock it could go through right beside it; it fades to nothing at its radius

        // how much of the force a cell takes
        static float Toughness(byte m)
        {
            switch ((Mat)m)
            {
                case Mat.Rock: return 1;
                case Mat.Metal: return 6;
                case Mat.Wood: return .3f;
                case Mat.Glass: return .2f;
                case Mat.Ice: case Mat.Crystal: case Mat.Coal: return .6f;
                case Mat.Actor: return 0;
                default: return Kinds[m] == Kind.Powder ? .2f : Kinds[m] == Kind.Liquid ? .1f : 0;
            }
        }

        // it goes off in the next step, freeing `amount` cells of what it `holds`, and an energy
        public void Detonate(int x, int y, int r, Mat holds, int amount, Mat energy) => due.Add((x, y, r, holds, amount, energy));

        void Detonate()
        {
            foreach (var d in due) Burst(d.x, d.y, d.r, d.holds, d.amount, d.energy);
            due.Clear();
        }

        void Burst(int cx, int cy, int r, Mat holds, int amount, Mat energy)
        {
            blasts.Add((cx, cy, r, true));
            // first how far it gets, with everything still in its place; from the middle out
            int side = 2 * r + 1, rays = 10 * r;
            var hit = new bool[side * side]; var reached = new List<(int x, int y, float far)>();
            for (int n = 0; n < rays; n++)
            {
                double angle = 2 * Math.PI * n / rays; float dx = (float)Math.Cos(angle), dy = (float)Math.Sin(angle), spent = 0, might = Might * (.88f + .24f * Chance());
                for (int d = 0; d <= r; d++)
                {
                    int x = cx + (int)Math.Round(dx * d), y = cy + (int)Math.Round(dy * d);
                    if (!In(x, y)) break;
                    spent += Toughness(mat[y * W + x]);
                    if (spent > might * (1 - d / (float)(r + 1))) break;
                    int at = (y - cy + r) * side + x - cx + r;
                    if (!hit[at]) { hit[at] = true; reached.Add((x, y, d / (float)r)); }
                }
            }
            reached.Sort((a, b) => b.far.CompareTo(a.far));      // from the outside in, so that what flies finds its way open
            foreach (var (x, y, far) in reached) if (!spared.Contains(y * W + x)) Shatter(x, y, x - cx, y - cy, far, energy);
            // what is just outside, if it burns, may catch
            if (energy == Mat.Fire)
                for (int dy = -r - 3; dy <= r + 3; dy++)
                    for (int dx = -r - 3; dx <= r + 3; dx++)
                        if (dx * dx + dy * dy > r * r && dx * dx + dy * dy <= (r + 3) * (r + 3) && Chance() < .1f) Ignite(cx + dx, cy + dy);

            // what it held goes out every way from the middle, some of it alight
            reached.RemoveAll(c => c.far > .6f || !Open(c.x, c.y));
            for (int n = reached.Count - 1; n > 0 && amount > 0; n--, amount--)
            {
                int k = (int)(Roll() % (uint)(n + 1)); var (x, y, _) = reached[k]; reached[k] = reached[n];
                Set(x, y, holds);
                Throw(x, y, x - cx, y - cy, .5f + 1.3f * Chance());
                if (energy == Mat.Fire && Chance() < .45f) Ignite(x, y);
            }
        }

        // what an explosion that reaches (x, y) makes of what is there; (dx, dy) is the way out from its middle and `far` is 1 at its edge
        void Shatter(int x, int y, int dx, int dy, float far, Mat energy)
        {
            int i = y * W + x;
            var m = (Mat)mat[i]; var kind = KindOf(mat[i]);
            if (m == Mat.Actor) return;
            if (kind == Kind.Energy && m != Mat.Fire || m == Mat.Smoke) return;
            if (energy == Mat.Frost && m == Mat.Water && Chance() < .92f) { Harden(x, y, Mat.Ice); return; }      // a block of it, all at once
            if (energy == Mat.Frost && m != Mat.Fire && Chill(x, y)) return;                 // the cold freezes it where it is
            if (m == Mat.Fumes) { if (energy == Mat.Frost) Throw(x, y, dx, dy, .5f); else Ignite(x, y); return; }
            if (kind == Kind.Empty || m == Mat.Fire || m == Mat.Oxygen)
            {
                float roll = Chance();
                if (roll < .45f * (1 - far) + .06f) Set(x, y, energy); else if (roll > .95f && energy == Mat.Fire) Set(x, y, Mat.Smoke); else if (m == Mat.Fire && energy == Mat.Frost) Set(x, y, Mat.Air);
            }
            else if (kind == Kind.Static)
            {
                // most of it is gone; the rest flies as rubble
                float roll = Chance();
                Mat into = m == Mat.Metal ? Mat.Filings : m == Mat.Ice && energy != Mat.Frost ? Mat.Water : m == Mat.Rock || m == Mat.Glass ? Mat.Sand : m == Mat.Crystal ? Mat.Spark : energy;
                if (roll < .35f) { Set(x, y, into); if (KindOf(mat[i]) != Kind.Energy) Throw(x, y, dx, dy, .8f + 1.4f * Chance()); }
                else Set(x, y, roll < .42f && energy == Mat.Fire ? Mat.Smoke : Mat.Air);
            }
            else if (kind == Kind.Powder || kind == Kind.Liquid)
            {
                if (m == Mat.Gunpowder || m == Mat.Sodium) { if (life[i] == 0) life[i] = (byte)(1 + Roll() % 6); }
                else if (energy == Mat.Fire && Chance() < .3f) Ignite(x, y);
                Throw(x, y, dx, dy, (.6f + 1.6f * Chance()) * (1.2f - far));
            }
        }

        // the cell at (x, y) flies out that way; back, when there is something solid right behind it
        void Throw(int x, int y, float dx, float dy, float speed)
        {
            float far = Math.Max(1, (float)Math.Sqrt(dx * dx + dy * dy));
            dx /= far; dy /= far;
            if (KindAt(x + (int)Math.Round(dx * 3), y + (int)Math.Round(dy * 3)) == Kind.Static) { dx = -dx; dy = -dy; }
            int i = y * W + x;
            vx[i] = dx * speed; vy[i] = dy * speed + .5f; side[i] = 0; alone[i] = true;
            Wake(x, y);
        }

        // how much of an explosion gets to a box: 1 right beside it, less with the distance, and less for the terrain in between
        public float Power((int x, int y, int r, bool big) blast, int x0, int y0, int x1, int y1)
        {
            float dx = Math.Max(x0 - blast.x, Math.Max(0, blast.x - x1)), dy = Math.Max(y0 - blast.y, Math.Max(0, blast.y - y1));
            float power = 1 - (float)Math.Sqrt(dx * dx + dy * dy) / (blast.big ? 1.6f * blast.r : 3 * blast.r);
            if (power <= 0) return 0;
            int mx = (x0 + x1) / 2;
            return power * (Seen(blast.x, blast.y, mx, y0) + Seen(blast.x, blast.y, mx, (y0 + y1) / 2) + Seen(blast.x, blast.y, mx, y1)) / 3;
        }
        // what it does to the player's health, or to a barrel's, at its full power
        public static float Blow(bool big) => big ? 110 : 12;

        // the share that gets from one cell to another: four cells of terrain stop it all. Objects do not stop it
        float Seen(int x0, int y0, int x1, int y1)
        {
            int far = Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0)), wall = 0;
            for (int k = 1; k < far; k++)
            {
                int x = x0 + (x1 - x0) * k / far, y = y0 + (y1 - y0) * k / far, i = y * W + x;
                if (In(x, y) && Kinds[mat[i]] == Kind.Static && mat[i] != (byte)Mat.Actor && !held[i] && ++wall == 4) return 0;
            }
            return 1 - wall / 4f;
        }
    }
}
