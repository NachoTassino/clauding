using System;
using System.Collections.Generic;

namespace Core
{
    // Explosions that break the terrain. Each is a circle, and all it does ends at its edge: it breaks each material up to a share of
    // its radius, the harder the less; it hurts what has a life, and throws what it does not break. What stands stops it: behind a
    // wall that holds there is nothing. What it frees, a matter and an energy, is given: another kind of explosion is only another
    // pair. The force is the radius: a small one is also a weak one.
    // a set of cells that is made again every step: a mark on each, and which they are, to take them off
    public sealed class Marks
    {
        readonly ulong[] on; readonly List<int> all = new List<int>(); public Marks(int cells) { on = new ulong[(cells >> 6) + 1]; }
        public void Add(int i) { on[i >> 6] |= 1ul << i; if (all.Count == 0 || all[^1] != i >> 6) all.Add(i >> 6); }
        public bool Contains(int i) => (on[i >> 6] >> i & 1) != 0;
        public void Clear() { foreach (int i in all) on[i] = 0; all.Clear(); }
    }

    public sealed partial class Cells
    {
        // the explosions of the last step, for whoever moves what is not in the grid. `force` is 1 for one as large as they come
        public readonly List<(int x, int y, int r, float force)> blasts = new List<(int x, int y, int r, float force)>(); public readonly List<Mat> kinds = new List<Mat>();      // (kinds: the energy of each)
        // where coal has been pressed into diamond in the last step, and how many cells of it: whoever has the objects makes one of each
        public readonly List<(int x, int y, int n)> gems = new List<(int x, int y, int n)>(); int pressed;
        public const int Largest = 105;          // the radius of a barrel's, and of all the gunpowder that goes off at once
        readonly List<(int x, int y, int r, Mat holds, int amount, Mat energy)> due = new List<(int, int, int, Mat, int, Mat)>();
        // the cells of the barrels, by index: no explosion breaks them, as they have a life of their own, and he does not step over them
        public readonly Marks spared;
        public readonly Marks behind;      // the cells of what is fixed to the terrain and he passes before, without touching it: the lamps. See Bodies.Behind
        public bool Behind(int x, int y) => In(x, y) && behind.Contains(y * W + x) && held[y * W + x];

        // how much of the push and the harm of the largest one of this force has: they fall off slower than its size
        public static float Punch(float force) => (float)Math.Pow(force, .75);
        const float Hollow = .55f;               // and up to which it empties a liquid
        const float Loose = .5f;                // and an object, half as far: past that it is thrown

        // it goes off in the next step, freeing `amount` cells of what it `holds`, and an energy
        public void Detonate(int x, int y, int r, Mat holds, int amount, Mat energy) => due.Add((x, y, r, holds, amount, energy));

        // A fuse has burnt down. Gunpowder goes off with what is heaped round it, all as one, and the more of it the larger: so a grain
        // is a crack, a heap a bomb, and along a thin trail it goes little by little. Sodium goes grain by grain, as the water gets to it
        void SetOff(int x, int y)
        {
            if (mat[y * W + x] == (byte)Mat.Sodium) { Set(x, y, Mat.Air); Detonate(x, y, 7 + (int)(Roll() % 6), Mat.Air, 0, Mat.Fire); return; }
            // petrified guano goes off a lump at a time, and that sets off the next
            if (mat[y * W + x] == (byte)Mat.Guano) { for (int v = -4; v <= 4; v++) for (int u = -4; u <= 4; u++) if (u * u + v * v <= 17 && Get(x + u, y + v) == Mat.Guano && !held[(y + v) * W + x + u]) Set(x + u, y + v, Mat.Air); Set(x, y, Mat.Air); Detonate(x, y, 13 + (int)(Roll() % 6), Mat.Air, 0, Mat.Fire); return; }
            int cx = x, cy = y, ax = x, ay = y, wide = 0;
            for (int size = 4; size <= 17; size++)
            {
                int n = 0; long sx = 0, sy = 0;
                for (int dy = -size; dy <= size; dy++)
                    for (int dx = -size; dx <= size; dx++)
                        if (dx * dx + dy * dy <= size * size && Get(cx + dx, cy + dy) == Mat.Gunpowder) { n++; sx += cx + dx; sy += cy + dy; }
                if (n == 0 || size > 4 && n < .35f * Math.PI * size * size) break;       // it is no heap that large
                (ax, ay, wide) = (cx, cy, size); (cx, cy) = ((int)(sx / n), (int)(sy / n));      // about its middle, wherever it was lit
            }
            int grains = 1; Set(x, y, Mat.Air);
            for (int dy = -wide; dy <= wide; dy++)
                for (int dx = -wide; dx <= wide; dx++)
                    if (dx * dx + dy * dy <= wide * wide && Get(ax + dx, ay + dy) == Mat.Gunpowder) { grains++; Set(ax + dx, ay + dy, Mat.Air); }
            Detonate(ax, ay, (int)Math.Min(Largest, 5.6f + 4.76f * Math.Sqrt(grains)), Mat.Air, 0, Mat.Fire);
        }

        const int Together = 8000;               // the squares of the radii of those that go off in one step; of a piece of uranium, three times as many
        void Detonate()
        {
            gems.Clear(); Split(); int most = steps - fission < 60 && split.Count > 0 ? 3 * Together : Together;
            // (one may set off another, which goes in the next step)
            // (nor many large ones in the same: the rest, a sixtieth of a second later each, or the game would stop for a moment)
            int many = 0, wide = 0; while (many < due.Count && (many == 0 || wide + due[many].r * due[many].r <= most)) { wide += due[many].r * due[many].r; many++; }
            if (many == 0) return; var all = due.GetRange(0, many); due.RemoveRange(0, many); foreach (var d in all) Burst(d.x, d.y, d.r, d.holds, d.amount, d.energy);
        }

        void Burst(int cx, int cy, int r, Mat holds, int amount, Mat energy)
        {
            float force = r / (float)Largest;
            blasts.Add((cx, cy, r, force)); kinds.Add(energy); pressed = 0;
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
                    if (Kinds[mat[i]] == Kind.Static && mat[i] != (byte)Mat.Actor && !spared.Contains(i) && d > r * Material.All[mat[i]].stands * (held[i] ? Loose : 1)) break;
                    if (!hit[at]) { hit[at] = true; rings[d].Add((x, y)); }
                }
            }
            var waved = Wave(cx, cy, r, hit, rings, energy == Mat.Frost);
            for (int d = r; d >= 0; d--)                          // from the outside in, so that what flies finds its way open
                foreach (var (x, y) in rings[d])
                {
                    if (spared.Contains(y * W + x)) continue;
                    if (d <= Hollow * r && !waved[x - cx + r] && Kinds[mat[y * W + x]] == Kind.Liquid && !(energy == Mat.Frost && mat[y * W + x] == (byte)Mat.Water)) Expel(x, y, cx, cy, r);
                    Shatter(x, y, x - cx, y - cy, d / (float)r, energy, .3f + .7f * force);
                }
            if (pressed > 0) gems.Add((cx, cy, pressed));
            // what is just outside, if it burns, may catch
            if (energy == Mat.Fire)
                for (int dy = -r - 3; dy <= r + 3; dy++)
                    for (int dx = -r - 3; dx <= r + 3; dx++)
                        if (dx * dx + dy * dy > r * r && dx * dx + dy * dy <= (r + 3) * (r + 3))
                        {
                            if (Get(cx + dx, cy + dy) is Mat.Gunpowder or Mat.Guano) { Fuse((cy + dy) * W + cx + dx, dx, dy); Wake(cx + dx, cy + dy); }
                            else if (Chance() < .1f) Ignite(cx + dx, cy + dy);
                        }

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
        void Shatter(int x, int y, int dx, int dy, float far, Mat energy, float fast)
        {
            int i = y * W + x;
            var m = (Mat)mat[i]; var kind = KindOf(mat[i]);
            if (m == Mat.Actor) return;
            if (kind == Kind.Energy && m != Mat.Fire || m == Mat.Smoke) return;
            if (energy == Mat.Frost && m == Mat.Water && Chance() < .92f) { Harden(x, y, Mat.Ice); return; }      // a block of it, all at once
            if (energy == Mat.Frost && m != Mat.Fire && Chill(x, y)) return;                 // the cold freezes it where it is
            if (m == Mat.Uranium) { Excite(x, y, fast > .45f && Chance() < .05f ? 250 : 50); return; }
            if (m == Mat.Coal && energy == Mat.Fire && fast > .7f && far < .5f && Chance() < .03f) { Set(x, y, Mat.Air); pressed++; return; }      // pressed hard enough
            if (m == Mat.Fumes) { if (energy == Mat.Frost) Throw(x, y, dx, dy, .5f); else Ignite(x, y); return; }
            if (kind == Kind.Empty || m == Mat.Fire || m == Mat.Oxygen)
            {
                float roll = Chance();
                if (roll < .5f * (1 - far) * (1 - far) + .02f) Set(x, y, energy); else if (roll > .97f && energy == Mat.Fire) Set(x, y, Mat.Smoke); else if (m == Mat.Fire && energy == Mat.Frost) Set(x, y, Mat.Air);
            }
            else if (kind == Kind.Static)
            {
                // it is gone, with no rubble (asked for); a little of the energy is left in its place. But of gold a third flies as dust, that is his
                float roll = Chance();
                if (m == Mat.Gold && roll < .35f) { Set(x, y, Mat.GoldDust); Throw(x, y, dx, dy, .8f + 1.4f * Chance()); }
                else { var left = held[i] ? Mat.Air : Broken(x, y, i); Set(x, y, left != Mat.Air ? left : m == Mat.Crystal && roll < .35f ? Mat.Spark : roll < .10f ? energy : roll < .14f && energy == Mat.Fire ? Mat.Smoke : Mat.Air); if (left != Mat.Air) Throw(x, y, dx, dy, .4f + Chance()); }
            }
            else if (kind == Kind.Powder || kind == Kind.Liquid)
            {
                if (m == Mat.Gunpowder || m == Mat.Sodium) Fuse(i, dx, dy);
                else if (energy == Mat.Fire && Chance() < .3f) Ignite(x, y);
                Throw(x, y, dx, dy, (.8f + 2 * Chance()) * (1.1f - far) * fast);
            }
        }

        // how hard the wave of an explosion pushes at a distance: on a curve, as its damage, but it loses less on the way
        static float Push(float far) => Math.Min(1, 1.3f * (float)Math.Pow(Math.Max(0, 1 - far), 1.3));

        // The wave: it takes the top of each column of liquid or powder it gets to, the more the nearer and the lighter, and heaps it
        // further out, still moving. So near the middle the level drops, and round it there is a crest that goes on by itself. Gas it
        // carries straight out. Says which columns it moved: in a pool deeper than the circle there is no crest, see Expel
        bool[] Wave(int cx, int cy, int r, bool[] hit, List<(int x, int y)>[] rings, bool cold)
        {
            int side = 2 * r + 1;
            var waved = new bool[side]; var takes = new List<(int x, int y)>[side];
            for (int c = 0; c < side; c++)
            {
                int x = cx - r + c;
                if (x < 0 || x >= W) continue;
                for (int y = Math.Min(H - 1, cy + r); y > Math.Max(0, cy - r); y--)
                {
                    // from its surface down, as long as it is loose matter
                    if (!Loosely(x, y) || Loosely(x, y + 1)) continue;
                    int foot = y; while (foot > 0 && Loosely(x, foot - 1)) foot--;
                    bool hangs = Open(x, foot - 1);               // over the hole the explosion makes: all of it goes
                    for (int v = y; v >= foot && v >= cy - r; v--)
                    {
                        int i = v * W + x, dy = v - cy;
                        if (!hit[(dy + r) * side + c] || spared.Contains(i) || cold && mat[i] == (byte)Mat.Water) continue;
                        float far = (float)Math.Sqrt((x - cx) * (x - cx) + dy * dy) / r, light = Math.Max(.25f, Math.Min(1.15f, 4 / Weights[mat[i]]));
                        waved[c] = true;
                        if (hangs && far < Hollow || (y - v) / (float)(y - foot + 1) < Push(far) * light) (takes[c] ??= new List<(int x, int y)>()).Add((x, v));
                    }
                    y = foot;
                }
            }
            for (int from = r; from >= 0; from--)                 // the outer ones first, or they would take again what lands on them
                for (int way = -1; way <= 1; way += 2)
                {
                    var column = takes[r + way * from];
                    if (column == null || from == 0 && way > 0) continue;
                    foreach (var (x, y) in column) Heap(x, y, from == 0 ? (Roll() & 1) == 0 ? -1 : 1 : way, from, r);
                }
            for (int d = r; d >= 0; d--)
                foreach (var (x, y) in rings[d])
                {
                    int i = y * W + x;
                    if (Kinds[mat[i]] != Kind.Gas || mat[i] == (byte)Mat.Fumes || mat[i] == (byte)Mat.Oxygen) continue;      // those burn
                    float dx = (x - cx) / (float)Math.Max(1, d), dy = (y - cy) / (float)Math.Max(1, d); int U = -1, V = 0;
                    for (int k = 1, most = (int)(.7f * r * Push(d / (float)r) * (.7f + .6f * Chance())); k <= most; k++)
                    {
                        int X = x + (int)Math.Round(dx * k), Y = y + (int)Math.Round(dy * k);
                        if (!In(X, Y) || Kinds[mat[Y * W + X]] == Kind.Static) break;
                        if (mat[Y * W + X] == (byte)Mat.Air) (U, V) = (X, Y);
                    }
                    if (U >= 0) { Swap(x, y, U, V); Wake(x, y); Wake(U, V); }
                }
            return waved;
        }
        bool Loosely(int x, int y) => In(x, y) && (Kinds[mat[y * W + x]] == Kind.Liquid || Kinds[mat[y * W + x]] == Kind.Powder);

        // a cell goes out along its own height until where it lands, or until something stands, and from there up to the first air
        void Heap(int x, int y, int way, int from, int r)
        {
            int goes = (int)((r - from) * (.35f + .5f * Chance()) + .27f * r * Chance()), X = x;
            for (int k = 0; k < goes; k++)
            {
                if (!In(X + way, y) || Kinds[mat[y * W + X + way]] == Kind.Static && mat[y * W + X + way] != (byte)Mat.Actor) break;
                X += way;
            }
            int Y = y, skip = Chance() < .2f ? (int)(.5f * r * Chance()) : 0, V = -1;       // some of it as spray over the crest
            for (; Y < H; Y++)
            {
                if (Kinds[mat[Y * W + X]] == Kind.Static && mat[Y * W + X] != (byte)Mat.Actor) break;
                if (mat[Y * W + X] != (byte)Mat.Air) continue;
                V = Y;
                if (skip-- <= 0) break;
            }
            if (V < 0 || X == x) return;
            float push = Push(from / (float)r), fast = .3f + .7f * r / Largest;
            Carry(x, y, X, V, way * fast * (1 + 2 * push + Chance()), .4f + 1.4f * push * Chance());
            alone[V * W + X] = true; Fuse(V * W + X, from + Math.Abs(X - x), 0); Wake(x, y); Wake(X, V);
        }

        // liquid cannot be squeezed: what is near the middle goes on out, past the rest of it, to the air beyond the hollow, and flies
        // from there; not to the first of it, as drops one against another do not let each other rise. Against the floor or a wall it goes up instead. Where there is no way out it stays.
        // `hard`: how much of that speed it gets, `along`: what is added sideways, `sinks`: how much less for each cell it was deep
        void Expel(int x, int y, int cx, int cy, int r, float hard = 1, float along = 0, float sinks = 0)
        {
            float dx = x - cx, dy = Math.Abs(y - cy) + 1, far = (float)Math.Sqrt(dx * dx + dy * dy);
            dx = dx / far + .7f * (Chance() - .5f); dy /= far;
            for (int tries = 0; tries < 3; tries++, dx *= .4f, dy = 1)
            {
                float step = 1 / Math.Max(Math.Abs(dx), dy); int skip = (int)(.7f * r * Chance()), U = -1, V = 0;
                for (float k = step; ; k += step)
                {
                    int X = x + (int)Math.Round(dx * k), Y = y + (int)Math.Round(dy * k);
                    if (!In(X, Y) || Kinds[mat[Y * W + X]] == Kind.Static && mat[Y * W + X] != (byte)Mat.Actor) break;
                    if (mat[Y * W + X] != (byte)Mat.Air || (X - cx) * (X - cx) + (Y - cy) * (Y - cy) <= Hollow * Hollow * r * r) continue;
                    (U, V) = (X, Y);
                    if (skip-- == 0) break;
                }
                if (U < 0) continue;
                float deep = 1 / (1 + sinks * (V - y)), speed = (1.2f + 2 * Chance()) * (1.2f - far / r) * hard * deep;
                Carry(x, y, U, V, dx * speed + along * deep, dy * speed + .4f * hard);
                alone[V * W + U] = true; Wake(x, y); Wake(U, V);
                return;
            }
        }

        // what goes off is lit, and goes the later the further it is: so one is seen to follow another along a trail
        void Fuse(int i, float dx, float dy)
        {
            if (mat[i] is (byte)Mat.Gunpowder or (byte)Mat.Sodium or (byte)Mat.Guano && life[i] == 0) life[i] = (byte)(2 + Roll() % 3 + (int)(.7f * Math.Sqrt(dx * dx + dy * dy)));
        }

        // the wave of an explosion goes over the ground, further than what it breaks: between the distances `from` and `to` it lifts what lies loose, the less the further
        public void Gust(int cx, int cy, float reach, float force, float from, float to)
        {
            for (int n = (int)(5 * to * (to - from)); n > 0; n--)
            {
                float angle = 6.2832f * Chance(), d = from + (to - from) * Chance(), ux = (float)Math.Cos(angle), uy = (float)Math.Sin(angle); int x = cx + (int)(ux * d), y = cy + (int)(uy * d);
                if (!Loosely(x, y) || !Open(x, y + 1) || spared.Contains(y * W + x)) continue; float much = Punch(force) * (1 - d / reach); if (Chance() > much * (Kinds[mat[y * W + x]] == Kind.Liquid ? .35f : .8f)) continue;
                bool shut = false; for (float k = .12f; k < .95f && !shut; k += .12f) { int X = cx + (int)(ux * d * k), Y = cy + (int)(uy * d * k); shut = In(X, Y) && Kinds[mat[Y * W + X]] == Kind.Static && mat[Y * W + X] != (byte)Mat.Actor && !held[Y * W + X]; }
                if (!shut) Throw(x, y, ux, Math.Max(uy, 0) + .6f, (.6f + 2.2f * much) * (.5f + .7f * Chance()));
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
        public float Power((int x, int y, int r, float force) blast, int x0, int y0, int x1, int y1)
        {
            float dx = Math.Max(x0 - blast.x, Math.Max(0, blast.x - x1)), dy = Math.Max(y0 - blast.y, Math.Max(0, blast.y - y1));
            float power = 1 - (float)Math.Sqrt(dx * dx + dy * dy) / blast.r;
            if (power <= 0) return 0;
            float Seen(int X, int Y)
            {
                int far = Math.Max(Math.Abs(X - blast.x), Math.Abs(Y - blast.y));
                for (int k = 1; k < far; k++)
                {
                    int x = blast.x + (X - blast.x) * k / far, y = blast.y + (Y - blast.y) * k / far, i = y * W + x;
                    if (x >= x0 && x <= x1 && y >= y0 && y <= y1) break;                     // it is there
                    if (!In(x, y) || Kinds[mat[i]] != Kind.Static || mat[i] == (byte)Mat.Actor || spared.Contains(i)) continue;
                    return 0;
                }
                return 1;
            }
            int mx = (x0 + x1) / 2;
            return power * (Seen(mx, y0) + Seen(mx, (y0 + y1) / 2) + Seen(mx, y1)) / 3;
        }

        // what that takes from the player's health, or from a barrel's, on a curve: with all its force, all of it beside the barrel, a third
        // halfway, nothing at the edge
        public static int Blow(float force, float power) => (int)Math.Ceiling(125 * Punch(force) * power * power);
    }
}
