using System;
using System.Collections.Generic;

namespace Core
{
    // The energies other than fire: they weigh nothing, last a moment and change the matter they touch. Electricity can be loose,
    // as sparks, or inside what conducts it: there it is `charge`, which runs on from cell to cell faster than anything moves.
    public sealed partial class Cells
    {
        public readonly byte[] charge;           // steps this cell will still be electrified; in a crystal, that it will take no more
        const int Reach = 400;                   // how much a charge can cross: cells of metal
        const int Swift = 12;                    // cells it runs in a step
        const byte Lit = 10;                     // steps a cell stays electrified, in what conducts badly
        // (the better it conducts the longer it stays: see `lasts` in the table)
        static byte Lasting(byte m) => Lasts[m];
        // how much of it is left in a cell: where it stays long it wanes, and with it its harm, its light and its sparks
        public float Strength(int i) { int most = Lasting(mat[i]); return charge[i] == 0 ? 0 : most == Lit ? 1 : Math.Min(1, charge[i] / (float)most); }
        // it takes a new charge when it has none, or when it is a while since the last
        bool Ready(int i) => charge[i] == 0 || Lasting(mat[i]) - charge[i] >= Lit;
        const byte Fading = 3;                   // a spark with no more life than this is only a trace of where it went
        public const byte Full = 240;
        const byte Dose = 120;                   // (Full:) what a cell of crystal holds, and what it gets from each charge
        // the cells it goes on from: what it has left, where it came into this material, and how far from there it may get. An echo is
        // what a charged cell lets go into what is beside it: it goes into nothing else, or the two would charge each other for ever
        List<(int i, int left, int x, int y, int far, bool echo)> front = new List<(int, int, int, int, int, bool)>(), ahead = new List<(int, int, int, int, int, bool)>();
        // where it has come in since the last step, for whoever draws it (who empties it)
        public readonly List<(int x, int y, float force)> strikes = new List<(int x, int y, float force)>();
        const int Strikes = 400;
        public bool Conducts(int x, int y) => In(x, y) && Resistance(mat[y * W + x]) != 0;
        public int Spread(int x, int y) => Conducts(x, y) ? Reach / Resistance(mat[y * W + x]) : 0;      // how far it gets from there, all round

        static int Resistance(byte m) => Resists[m];

        void Energy(int x, int y, int i)
        {
            if (mat[i] == (byte)Mat.Fire) Flame(x, y, i);
            else if (mat[i] == (byte)Mat.Spark) Spark(x, y, i);
            else if (mat[i] == (byte)Mat.Magnet) Magnet(x, y, i);
            else if (mat[i] == (byte)Mat.Frost) Frost(x, y, i);
            else if (mat[i] == (byte)Mat.Plasma) Plasma(x, y, i);
            else if (mat[i] == (byte)Mat.Radiation) Radiation(x, y, i);
        }

        // the cold reaches the cell at (x, y): it puts out fire, freezes water, and sets what is molten. True when it changed something
        public bool Chill(int x, int y)
        {
            if (!In(x, y)) return false;
            int i = y * W + x;
            Mat into;
            switch ((Mat)mat[i])
            {
                case Mat.Fire: into = Mat.Air; break;
                case Mat.Steam: into = Mat.Water; break;
                case Mat.Water: case Mat.Holy: case Mat.Blood: into = Mat.Ice; break;
                case Mat.Lava: into = Mat.Rock; break;
                case Mat.Plasma: into = Mat.Air; break;
                default:
                    into = Material.All[mat[i]].sets; if (into != Mat.Air) break;      // what is molten
                    if (!OnFire(i) || mat[i] == (byte)Mat.Thermite) return false;
                    life[i] = 0; Wake(x, y);
                    return true;
            }
            // what turns solid would hang where it is: not while it falls
            if (Material.All[(int)into].kind == Kind.Static && (Open(x, y - 1) || Math.Abs(vy[i]) > Moving || Math.Abs(vx[i]) > 1 || Chance() < .7f)) return false;
            if (Material.All[(int)into].kind == Kind.Static) Harden(x, y, into); else Set(x, y, into);
            return true;
        }

        // loose cold: it comes down like snow, and is spent on what it chills
        void Frost(int x, int y, int i)
        {
            shade[i] = (byte)Roll();
            Wake(x, y);
            for (int k = 0; k < 8; k++)
                if (Chill(x + Ax[k], y + Ay[k]) && Chance() < .3f) { Set(x, y, Mat.Air); return; }
            if (--life[i] == 0) { Set(x, y, Mat.Air); return; }
            int way = Chance() < .7f ? 1 : (int)(Roll() & 7);
            if (In(x + Ax[way], y + Ay[way]) && Get(x + Ax[way], y + Ay[way]) == Mat.Air) Swap(x, y, x + Ax[way], y + Ay[way]);
        }

        // a liquid so cold that it freezes what it touches, and goes off into the air as cold
        bool Freezing(int x, int y)
        {
            Wake(x, y);
            for (int k = 0; k < 8; k++)
                if (Chill(x + Ax[k], y + Ay[k]) && Chance() < .25f) { Set(x, y, Mat.Frost); return true; }
            if (Chance() >= (Get(x, y + 1) == Mat.Air ? .004f : .002f)) return false;      // shut in, it goes too, but slowly
            Set(x, y, Mat.Frost);
            return true;
        }

        // electricity reaches the cell at (x, y): true when it took it
        public bool Electrify(int x, int y, int left = Reach)
        {
            if (!In(x, y)) return false;
            int i = y * W + x;
            if (mat[i] == (byte)Mat.Crystal) { if (charge[i] != 0) return false; Store(x, y); return true; }
            // into sand it does not go on, but now and then it leaves a thread of glass, as lightning does on a beach
            if (mat[i] == (byte)Mat.Sand) { if (Chance() < .05f) Fuse(x, y); return true; }
            if (Resistance(mat[i]) == 0) return false;
            if (Ready(i)) Enter(x, y, i, left);
            return true;
        }

        void Enter(int x, int y, int i, int left, bool echo = false)
        {
            charge[i] = Lasting(mat[i]); front.Add((i, left, x, y, left / Resistance(mat[i]), echo)); Wake(x, y);
            if (strikes.Count < Strikes) strikes.Add((x, y, left / (float)Reach));
        }

        // a ragged thread down through the sand, with a branch; not right beside another, or a brush would turn a heap into one block
        void Fuse(int x, int y)
        {
            for (int dy = -4; dy <= 4; dy++)
                for (int dx = -4; dx <= 4; dx++)
                    if (Get(x + dx, y + dy) == Mat.Glass) return;
            int length = 8 + (int)(Roll() % 16), fork = length / 3;
            int u = x, v = y;
            for (int branch = 0; branch < 2; branch++, u = x, v = y - 1, length = fork)
                for (int k = 0; k < length && Get(u, v) != Mat.Air && (Get(u, v) == Mat.Sand || Get(u, v) == Mat.Glass); k++)
                {
                    Harden(u, v, Mat.Glass);
                    u += (int)(Roll() % 3) - 1 + (branch == 1 && k > 0 ? 1 : 0);
                    if (Chance() < .8f) v--;
                }
        }

        // the charges run on through all that conducts, until they have spent what they had
        void Conduct()
        {
            searches = 0;
            for (int pace = 0; pace < Swift && front.Count > 0; pace++)
            {
                (front, ahead) = (ahead, front);
                front.Clear();
                foreach (var (i, left, fromX, fromY, far, echo) in ahead)
                    for (int k = 0; k < 8; k++)
                    {
                        if ((pace & 1) != 0 && Ax[k] != 0 && Ay[k] != 0) continue;      // aslant only every other time, so that it grows round and not square
                        int x = i % W + Ax[k], y = i / W + Ay[k];
                        if (!In(x, y)) continue;
                        int j = y * W + x, rest = left - Resistance(mat[j]);
                        if (rest <= 0 || charge[j] != 0 && (Resistance(mat[j]) == 0 || !Ready(j)) || echo && mat[j] != mat[i]) continue;
                        // in the same material it stays within a circle of where it came in; into another, it comes in there
                        if (Resistance(mat[j]) == 0) Electrify(x, y, rest);               // (also when what was at i has moved on and left air)
                        else if (mat[j] != mat[i]) Enter(x, y, j, rest);
                        else if ((x - fromX) * (x - fromX) + (y - fromY) * (y - fromY) <= far * far) { charge[j] = Lasting(mat[j]); front.Add((j, rest, fromX, fromY, far, echo)); Wake(x, y); }
                    }
            }
        }

        // a cell that is electrified sets off what burns beside it, and now and then a spark jumps out of it
        void Charged(int x, int y, int i)
        {
            float strength = Strength(i);
            charge[i]--;
            Wake(x, y);
            if (mat[i] == (byte)Mat.Crystal) return;
            if (mat[i] == (byte)Mat.Copper && Chance() < .04f * strength) { int c = (int)(Roll() & 7); if (Get(x + Ax[c], y + Ay[c]) == Mat.Air) Set(x + Ax[c], y + Ay[c], Mat.Magnet); }      // a coil
            bool stays = Lasting(mat[i]) > Lit;
            int k = (int)(Roll() & 7), X = x + Ax[k], Y = y + Ay[k];
            if (Get(X, Y) == Mat.Air) { if (Chance() < (stays ? .005f * strength : .02f)) { Set(X, Y, Mat.Spark); life[Y * W + X] = Fading; } }
            else if (Conducts(X, Y))
            {
                // now and then it lets some go into what holds it less
                int j = Y * W + X;
                if (stays && charge[j] == 0 && Lasting(mat[j]) < Lasting(mat[i]) && Chance() < .002f * strength) Enter(X, Y, j, (int)(Reach * .7f * strength), true);
            }
            else if (Chance() < .3f * strength) Ignite(X, Y);
            if (stays && Roll() % 1500 == 0 && strikes.Count < Strikes) strikes.Add((x, y, .6f * strength));
        }

        // a loose spark: it jumps to what conducts, if there is any near, and otherwise darts about until it dies
        void Spark(int x, int y, int i)
        {
            shade[i] = (byte)Roll();
            Wake(x, y);
            if (--life[i] == 0) { Set(x, y, Mat.Air); return; }
            if (life[i] < Fading) return;
            for (int k = 0; k < 8; k++)
            {
                if (Get(x + Ax[k], y + Ay[k]) == Mat.Oxygen) { Set(x + Ax[k], y + Ay[k], Mat.Plasma); Set(x, y, Mat.Air); return; }      // as in a lamp
                if (Electrify(x + Ax[k], y + Ay[k])) { life[i] = 2; return; }
                if (Chance() < .3f) Ignite(x + Ax[k], y + Ay[k]);
            }
            for (int tries = 0; tries < 3; tries++)
            {
                double angle = Chance() * 2 * Math.PI, dx = Math.Cos(angle), dy = Math.Sin(angle);
                for (int d = 1; d <= 30; d++)
                {
                    int X = x + (int)Math.Round(dx * d), Y = y + (int)Math.Round(dy * d);
                    if (Get(X, Y) == Mat.Air || Get(X, Y) == Mat.Spark) continue;
                    if (Electrify(X, Y)) { Trace(x, y, dx, dy, d); Set(x, y, Mat.Air); return; }
                    Ignite(X, Y);
                    break;
                }
            }
            int far = 1 + (int)(Roll() % 3), way = (int)(Roll() & 7), u = x, v = y;
            for (; far > 0 && In(u + Ax[way], v + Ay[way]) && Get(u + Ax[way], v + Ay[way]) == Mat.Air; far--) { u += Ax[way]; v += Ay[way]; }
            if (u == x && v == y) return;
            byte left = life[i];
            life[i] = Fading;
            Set(u, v, Mat.Spark); life[v * W + u] = left; stamp[v * W + u] = frame;
        }

        // the bolt of a jump, there for a moment
        void Trace(int x, int y, double dx, double dy, int far)
        {
            for (int d = 1; d < far; d++)
            {
                int X = x + (int)Math.Round(dx * d + (Chance() - .5f)), Y = y + (int)Math.Round(dy * d + (Chance() - .5f));
                if (Get(X, Y) == Mat.Air) { Set(X, Y, Mat.Spark); life[Y * W + X] = Fading; }
            }
        }

        // ---- plasma: loose, it dies in a moment, but there is nothing it touches that it does not change
        void Plasma(int x, int y, int i)
        {
            shade[i] = (byte)Roll(); Wake(x, y);
            for (int k = 0; k < 8 && life[i] > 1; k++) if (Sear(x + Ax[k], y + Ay[k]) && Chance() < .5f) life[i] = (byte)Math.Max(1, life[i] - 4);
            if (--life[i] == 0) { Set(x, y, Chance() < .2f ? Mat.Fire : Mat.Air); return; }
            int way = Chance() < .5f ? 5 + (int)(Roll() % 3) : (int)(Roll() & 7);
            if (Get(x + Ax[way], y + Ay[way]) == Mat.Air) Swap(x, y, x + Ax[way], y + Ay[way]);
        }

        // its heat on the cell at (x, y). True when it did something
        public bool Sear(int x, int y)
        {
            if (!In(x, y)) return false;
            int i = y * W + x; var m = (Mat)mat[i];
            if (m == Mat.Air || m == Mat.Actor || Kinds[mat[i]] == Kind.Energy) return false;
            if (m == Mat.Oxygen) { if (Chance() < .3f) Set(x, y, Mat.Plasma); return false; }
            if (m == Mat.Uranium) { if (Chance() < .3f) Excite(x, y, 30); return true; }
            if (m == Mat.Crystal) { if (charge[i] == 0 && Chance() < .2f) Store(x, y); return true; }
            if (Wet(m)) { if (Chance() < .5f) Boil(x, y); return true; }
            if (m == Mat.Ice || m == Mat.Snow) { if (Chance() < .5f) Set(x, y, Mat.Steam); return true; }
            if (Material.All[mat[i]].melts != Mat.Air && Melt(x, y, 3, .5f)) return true;
            if (Material.All[mat[i]].burns != 0 || m == Mat.Fumes || m is Mat.Gunpowder or Mat.Guano) { Ignite(x, y); return true; }
            Heat(x, y); return false;
        }

        // ---- radiation: it goes straight on, through what is not metal, a cell of it taking some of it at a time. What takes it answers
        const int Dash = 5;                      // cells a step
        public int Dosed;                        // what of it has gone into the player since he last asked
        // the share of it that is stopped by a cell
        static float Shields(byte m) => m == 0 ? 0 : Kinds[m] == Kind.Gas || Kinds[m] == Kind.Energy ? 0 : Resists[m] != 0 && (Kinds[m] != Kind.Liquid || Melted[m]) || m == (byte)Mat.Mercury || m == (byte)Mat.Uranium ? 1 : Kinds[m] == Kind.Liquid ? .05f : m == (byte)Mat.Crystal || m == (byte)Mat.Diamond ? .3f : .1f;

        void Radiation(int x, int y, int i)
        {
            Wake(x, y); shade[i] = (byte)Roll();
            if (--life[i] == 0) { Set(x, y, Mat.Air); return; }
            float dx = vx[i], dy = vy[i];
            if (dx * dx + dy * dy < .5f) { double a = 2 * Math.PI * Chance(); vx[i] = dx = (float)Math.Cos(a); vy[i] = dy = (float)Math.Sin(a); }
            float whole = (float)Math.Sqrt(dx * dx + dy * dy); dx /= whole; dy /= whole; int toX = x, toY = y;
            for (int d = 1; d <= 60; d++)
            {
                int X = x + (int)Math.Round(dx * d), Y = y + (int)Math.Round(dy * d);
                if (!In(X, Y)) { Set(x, y, Mat.Air); return; }
                byte there = mat[Y * W + X];
                if (there == (byte)Mat.Actor) { Dosed++; Set(x, y, Mat.Air); return; }
                if (there == 0) { (toX, toY) = (X, Y); if (d >= Dash) break; continue; }
                if (Chance() < Shields(there)) { Set(x, y, Mat.Air); Irradiate(X, Y); return; }
            }
            if (toX == x && toY == y) { Set(x, y, Mat.Air); return; }                 // lost in something thick
            Swap(x, y, toX, toY);
        }

        // what a cell does that has taken some
        public void Irradiate(int x, int y)
        {
            if (!In(x, y)) return;
            int i = y * W + x;
            switch ((Mat)mat[i])
            {
                case Mat.Crystal: if (charge[i] == 0) Store(x, y); break;
                case Mat.Diamond: life[i] = 255; Wake(x, y); break;
                case Mat.Uranium: Excite(x, y, 24); break;
                case Mat.Water: case Mat.Brine: if (Chance() < .02f) Boil(x, y); break;
                case Mat.Snow: case Mat.Ice: if (Chance() < .3f) Set(x, y, Mat.Water); break;
                case Mat.Phosphorus: case Mat.Fumes: Ignite(x, y); break;
            }
        }

        // uranium in the air gives it off all the time, a little; a diamond that has taken some shines for a while
        void Glows(int x, int y, int i)
        {
            if (mat[i] == (byte)Mat.GoldSet) { Firm(x, y, i); return; }
            if (mat[i] == (byte)Mat.Diamond) { if (life[i] != 0) { Wake(x, y); if (Chance() < .6f) life[i]--; } return; }
            if (life[i] != 0) { Wake(x, y); if (Chance() < .5f) life[i]--; }
            for (int k = 0; k < 8; k++)
            {
                if (Get(x + Ax[k], y + Ay[k]) != Mat.Air) continue;
                Wake(x, y);
                if (Chance() >= .002f) return;
                Set(x + Ax[k], y + Ay[k], Mat.Radiation); int j = (y + Ay[k]) * W + x + Ax[k]; double a = Math.Atan2(Ay[k], Ax[k]) + (Chance() - .5f) * 2; vx[j] = (float)Math.Cos(a); vy[j] = (float)Math.Sin(a);
                return;
            }
        }

        // more at once than it can bear, and what there is about it goes off. Once enough of a piece has gone, all the rest of it goes too, however large it is, at the same time
        const int Critical = 1200, Eighth = 8, Spreads = 60000, Part_ = 90; int gone, fission = -9999;      // the cells that are always enough, or one in so many of the piece; the cells a step the rest goes by; and how far apart its explosions are
        readonly Queue<int> splits = new Queue<int>(); readonly HashSet<(int, int)> split = new HashSet<(int, int)>(); public bool Splits => splits.Count > 0;
        void Excite(int x, int y, int much)
        {
            int i = y * W + x; Wake(x, y);
            if (life[i] + much < 250) { life[i] += (byte)much; return; }
            if (Splits) { life[i] = 0; return; } if (steps - fission > 300) gone = 0; fission = steps;
            int n = 0; long sx = 0, sy = 0; const int r = 20;
            for (int dy = -r; dy <= r; dy++) for (int dx = -r; dx <= r; dx++) if (dx * dx + dy * dy <= r * r && Get(x + dx, y + dy) == Mat.Uranium) { n++; sx += x + dx; sy += y + dy; Set(x + dx, y + dy, Mat.Air); }
            Detonate((int)(sx / n), (int)(sy / n), (int)Math.Min(Largest, 11 + 3.1f * Math.Sqrt(n)), Mat.Radiation, n / 6, Mat.Fire);
            // what it was one with, counted only as far as it matters
            gone += n; tour++; var rest = new Queue<int>(); int left = 0; void Of(int X, int Y) { if (!Fissile(X, Y)) return; int k = Y * W + X; if (seen[k] == tour) return; seen[k] = tour; rest.Enqueue(k); }
            for (int dy = -r - 2; dy <= r + 2; dy++) for (int dx = -r - 2; dx <= r + 2; dx++) if (dx * dx + dy * dy > r * r) Of(x + dx, y + dy); if (rest.Count == 0) return; var from = rest.ToArray();
            for (; rest.Count > 0 && left < Critical * Eighth && gone < Critical; left++) { int k = rest.Dequeue(); for (int w = 0; w < 8; w++) Of(k % W + Ax[w], k / W + Ay[w]); }
            if (gone < Critical && gone * Eighth < left) return; split.Clear(); foreach (int k in from) if (mat[k] == (byte)Mat.Uranium) Splits_(k % W, k / W);
        }
        bool Fissile(int x, int y) => In(x, y) && mat[y * W + x] == (byte)Mat.Uranium && !held[y * W + x];
        void Splits_(int x, int y) { float roll = Chance(); Set(x, y, roll < .012f ? Mat.Radiation : roll < .08f ? Mat.Fire : roll < .1f ? Mat.Smoke : Mat.Air); splits.Enqueue(y * W + x); }
        // the rest of a piece, from where it began outwards: it is gone in a few steps, and explodes all along its edge
        void Split()
        {
            for (int n = 0; n < Spreads && splits.Count > 0; n++)
            {
                int i = splits.Dequeue(), x = i % W, y = i / W; bool edge = false; for (int k = 0; k < 8; k++) { int X = x + Ax[k], Y = y + Ay[k]; if (Fissile(X, Y)) Splits_(X, Y); else if (In(X, Y) && Kinds[mat[Y * W + X]] is Kind.Static or Kind.Powder or Kind.Liquid) edge = true; }
                if (edge && split.Add((x / Part_, y / Part_))) Detonate(x, y, 78, Mat.Air, 0, Mat.Fire);
            }
        }

        int searches;

        // a crystal keeps what it gets, spread through it; when what comes no longer finds room, it all comes out at once
        void Store(int x, int y)
        {
            charge[y * W + x] = 4;
            Wake(x, y);
            for (int hops = 0; hops < 40; hops++)
            {
                if (Keep(x, y)) return;
                int k = (int)(Roll() & 7);
                if (Get(x + Ax[k], y + Ay[k]) == Mat.Crystal) { x += Ax[k]; y += Ay[k]; }
            }
            // full around here: the nearest cell with room, if there is one. A few searches a step, and what comes over that is lost
            if (++searches > 6) return;
            tour++;
            var queue = new Queue<(int x, int y)>();
            queue.Enqueue((x, y)); seen[y * W + x] = tour;
            while (queue.Count > 0)
            {
                var (cx, cy) = queue.Dequeue();
                for (int k = 0; k < 8; k++)
                {
                    int X = cx + Ax[k], Y = cy + Ay[k];
                    if (Get(X, Y) != Mat.Crystal || seen[Y * W + X] == tour) continue;
                    if (Keep(X, Y)) return;
                    seen[Y * W + X] = tour; queue.Enqueue((X, Y));
                }
            }
            Release(x, y);
        }

        bool Keep(int x, int y)
        {
            int i = y * W + x;
            if (life[i] >= Full) return false;
            life[i] = (byte)Math.Min(Full, life[i] + Dose);
            Wake(x, y);
            return true;
        }

        void Release(int x, int y)
        {
            tour++;
            var queue = new Queue<(int x, int y)>();
            queue.Enqueue((x, y)); seen[y * W + x] = tour;
            while (queue.Count > 0)
            {
                var (cx, cy) = queue.Dequeue();
                int i = cy * W + cx;
                life[i] = 0; charge[i] = 60;                 // spent: for a while it does not take back what it has just let go
                Wake(cx, cy);
                for (int k = 0; k < 8; k++)
                {
                    int X = cx + Ax[k], Y = cy + Ay[k];
                    if (!In(X, Y) || seen[Y * W + X] == tour) continue;
                    var there = Get(X, Y);
                    if (there == Mat.Crystal) { seen[Y * W + X] = tour; queue.Enqueue((X, Y)); }
                    else if (there == Mat.Air) { seen[Y * W + X] = tour; Set(X, Y, Mat.Spark); life[Y * W + X] = (byte)(40 + Roll() % 40); }
                    else if (there == Mat.Oxygen) Set(X, Y, Mat.Plasma);
                    else if (Resistance(mat[Y * W + X]) != 0) Electrify(X, Y, 3 * Reach);
                    else Ignite(X, Y);
                }
            }
        }

        // where the magnetic field is, and how strong, in the last step: what it pulls is metal sand here and metal objects in Bodies
        public readonly List<(float x, float y, float strength)> poles = new List<(float x, float y, float strength)>();
        readonly List<(float x, float y, int n)> field = new List<(float x, float y, int n)>();
        public const int Range = 120;            // cells away that a field is felt
        const int Poles = 12;                    // no more than these, the strongest

        // the pull towards a pole, in cells a step per step (gravity is .097)
        public static float Tug(float strength, float distance) => distance >= Range ? 0 : .8f * strength * (1 - distance / Range) * (1 - distance / Range);

        void Magnet(int x, int y, int i)
        {
            shade[i] = (byte)Roll();
            Wake(x, y);
            // what is close together is one pole, at the middle of it
            int at = field.FindIndex(p => Math.Abs(p.x - x) < 40 && Math.Abs(p.y - y) < 40);
            if (at < 0) field.Add((x, y, 1));
            else { var (px, py, n) = field[at]; field[at] = ((px * n + x) / (n + 1), (py * n + y) / (n + 1), n + 1); }
            if (--life[i] == 0) Set(x, y, Mat.Air);
        }

        static readonly bool[] Pulled = Array.ConvertAll(Material.All, m => m.magnetic && m.kind == Kind.Powder);
        void Attract()
        {
            poles.Clear();
            field.Sort((a, b) => b.n.CompareTo(a.n));
            for (int p = 0; p < field.Count && p < Poles; p++) poles.Add((field[p].x, field[p].y, Math.Min(1, (float)Math.Sqrt(field[p].n / 400f))));
            field.Clear();
            foreach (var (px, py, strength) in poles)
                for (int y = Math.Max(0, (int)py - Range); y <= Math.Min(H - 1, (int)py + Range); y++)
                    for (int x = Math.Max(0, (int)px - Range); x <= Math.Min(W - 1, (int)px + Range); x++)
                    {
                        int i = y * W + x;
                        if (!Pulled[mat[i]]) continue;
                        float dx = px - x, dy = py - y, far = (float)Math.Sqrt(dx * dx + dy * dy), pull = Tug(strength, far);
                        if (pull < .03f) continue;
                        Wake(x, y);
                        if (far < 3) { vx[i] = 0; vy[i] = Pull; continue; }
                        vx[i] = vx[i] * .9f + dx / far * pull;
                        if (Math.Abs(dx) > 3 && Math.Abs(vx[i]) < .5f) vx[i] = Math.Sign(dx) * .5f;      // or friction would hold it where it lies
                        vy[i] = Math.Min(3, vy[i] * .9f + dy / far * pull);
                        // up through a liquid too
                        if (vy[i] > Pull && KindAt(x, y + 1) == Kind.Liquid && stamp[i] != frame) Swap(x, y, x, y + 1);
                    }
        }
    }
}
