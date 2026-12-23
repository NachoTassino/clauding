using System;
using System.Collections.Generic;

namespace Core
{
    // Explosions that break the terrain. Each is a circle, and all it does ends at its edge: it breaks each material up to a share of
    // its radius, the harder the less; it hurts what has a life, and throws what it does not break. What stands stops it: behind a
    // wall that holds there is nothing. What it frees, a matter and an energy, is given: another kind of explosion is only another
    // pair. (Gunpowder has its own, one small one for each grain, in Reactions; it does not break rock.)
    public sealed partial class Cells
    {
        // The explosions of the last step, for whoever moves what is not in the grid. A big one is one of these; the others, a grain's
        public readonly List<(int x, int y, int r, bool big)> blasts = new List<(int x, int y, int r, bool big)>();
        readonly List<(int x, int y, int r, Mat holds, int amount, Mat energy)> due = new List<(int, int, int, Mat, int, Mat)>();
        // the cells of the barrels, by index: no explosion breaks them, as they have a life of their own, and he does not step over them
        public readonly HashSet<int> spared = new HashSet<int>();

        // the share of the radius up to which it breaks a solid
        static float Breaks(byte m) => (Mat)m == Mat.Rock ? .62f : (Mat)m == Mat.Metal ? .25f : 1;
        const float Hollow = .55f;               // and up to which it empties a liquid
        const float Loose = .5f;                // and an object, half as far: past that it is thrown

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
            // first what it gets to, with everything still in its place: out from the middle until something stands
            int side = 2 * r + 1, rays = 10 * r;
            var hit = new bool[side * side]; var rings = new List<(int x, int y)>[r + 1];      // by their distance
            for (int d = 0; d <= r; d++) rings[d] = new List<(int x, int y)>(7 * d + 1);
            for (int n = 0; n < rays; n++)
            {
                double angle = 2 * Math.PI * n / rays; float dx = (float)Math.Cos(angle), dy = (float)Math.Sin(angle);
                for (int d = 0; d <= r; d++)
                {
                    int x = cx + (int)Math.Round(dx * d), y = cy + (int)Math.Round(dy * d);
                    if (!In(x, y)) break;
                    int i = y * W + x, at = (y - cy + r) * side + x - cx + r;
                    if (Kinds[mat[i]] == Kind.Static && mat[i] != (byte)Mat.Actor && !spared.Contains(i) && d > r * Breaks(mat[i]) * (held[i] ? Loose : 1)) break;
                    if (!hit[at]) { hit[at] = true; rings[d].Add((x, y)); }
                }
            }
            for (int d = r; d >= 0; d--)                          // from the outside in, so that what flies finds its way open
                foreach (var (x, y) in rings[d])
                {
                    if (spared.Contains(y * W + x)) continue;
                    if (d <= Hollow * r && Kinds[mat[y * W + x]] == Kind.Liquid && !(energy == Mat.Frost && mat[y * W + x] == (byte)Mat.Water)) Expel(x, y, cx, cy, r);
                    Shatter(x, y, x - cx, y - cy, d / (float)r, energy);
                }
            // what is just outside, if it burns, may catch
            if (energy == Mat.Fire)
                for (int dy = -r - 3; dy <= r + 3; dy++)
                    for (int dx = -r - 3; dx <= r + 3; dx++)
                        if (dx * dx + dy * dy > r * r && dx * dx + dy * dy <= (r + 3) * (r + 3) && Chance() < .1f) Ignite(cx + dx, cy + dy);

            // what it held goes out every way from the middle, some of it alight
            var reached = new List<(int x, int y)>();
            for (int d = 0; d <= .6f * r; d++) foreach (var c in rings[d]) if (Open(c.x, c.y)) reached.Add(c);
            for (int n = reached.Count - 1; n > 0 && amount > 0; n--, amount--)
            {
                int k = (int)(Roll() % (uint)(n + 1)); var (x, y) = reached[k]; reached[k] = reached[n];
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
                if (roll < .5f * (1 - far) * (1 - far) + .02f) Set(x, y, energy); else if (roll > .97f && energy == Mat.Fire) Set(x, y, Mat.Smoke); else if (m == Mat.Fire && energy == Mat.Frost) Set(x, y, Mat.Air);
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
                Throw(x, y, dx, dy, (.8f + 2 * Chance()) * (1.1f - far));
            }
        }

        // liquid cannot be squeezed: what is near the middle goes on out, past the rest of it, to the air beyond the hollow, and flies
        // from there; not to the first of it, as drops one against another do not let each other rise. Against the floor or a wall it goes up instead. Where there is no way out it stays
        void Expel(int x, int y, int cx, int cy, int r)
        {
            float dx = x - cx, dy = Math.Abs(y - cy) + 1, far = (float)Math.Sqrt(dx * dx + dy * dy);
            dx = dx / far + .7f * (Chance() - .5f); dy /= far;
            for (int tries = 0; tries < 3; tries++, dx *= .4f, dy = 1)
            {
                float step = 1 / Math.Max(Math.Abs(dx), dy); int skip = (int)(Roll() % 50), U = -1, V = 0;
                for (float k = step; ; k += step)
                {
                    int X = x + (int)Math.Round(dx * k), Y = y + (int)Math.Round(dy * k);
                    if (!In(X, Y) || Kinds[mat[Y * W + X]] == Kind.Static && mat[Y * W + X] != (byte)Mat.Actor) break;
                    if (mat[Y * W + X] != (byte)Mat.Air || (X - cx) * (X - cx) + (Y - cy) * (Y - cy) <= Hollow * Hollow * r * r) continue;
                    (U, V) = (X, Y);
                    if (skip-- == 0) break;
                }
                if (U < 0) continue;
                float speed = (1.2f + 2 * Chance()) * (1.2f - far / r);
                Carry(x, y, U, V, dx * speed, dy * speed + .4f);
                alone[V * W + U] = true; Wake(x, y); Wake(U, V);
                return;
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

        // how near a box is to the middle of an explosion, for what it does there: 1 in it, 0 at the edge or behind what stands
        public float Power((int x, int y, int r, bool big) blast, int x0, int y0, int x1, int y1)
        {
            float dx = Math.Max(x0 - blast.x, Math.Max(0, blast.x - x1)), dy = Math.Max(y0 - blast.y, Math.Max(0, blast.y - y1));
            float power = 1 - (float)Math.Sqrt(dx * dx + dy * dy) / (blast.big ? blast.r : 3 * blast.r);
            if (power <= 0) return 0;
            float Seen(int X, int Y)
            {
                int far = Math.Max(Math.Abs(X - blast.x), Math.Abs(Y - blast.y)), wall = 0, thick = blast.big ? 1 : 4;
                for (int k = 1; k < far; k++)
                {
                    int x = blast.x + (X - blast.x) * k / far, y = blast.y + (Y - blast.y) * k / far, i = y * W + x;
                    if (x >= x0 && x <= x1 && y >= y0 && y <= y1) break;                     // it is there
                    if (!In(x, y) || Kinds[mat[i]] != Kind.Static || mat[i] == (byte)Mat.Actor || spared.Contains(i) || held[i] && !blast.big) continue;
                    if (++wall == thick) return 0;
                }
                return 1 - wall / (float)thick;
            }
            int mx = (x0 + x1) / 2;
            return power * (Seen(mx, y0) + Seen(mx, (y0 + y1) / 2) + Seen(mx, y1)) / 3;
        }

        // what that takes from the player's health, or from a barrel's. A big one, on a curve: all of it beside the barrel, a third
        // halfway, nothing at the edge
        public static float Blow(bool big, float power) => big ? 125 * power * power : 12 * power;
    }
}
