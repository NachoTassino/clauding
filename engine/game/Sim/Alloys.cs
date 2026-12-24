using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Core
{
    // Molten metals that meet, any of them, become one liquid, alloy, and each cell of it remembers what metal it was: so what there is
    // of each is counted, not guessed, and nothing is won or lost. Once it has come to rest and no heat gets to it, in five seconds it
    // sets, all of it at once: into the metal of these whose proportion it has, or else into slag. Slag remembers too: molten again, it is
    // the same mix, and can be put right by adding what it lacks. A new alloy is a row
    public sealed class Alloy
    {
        public Mat a, b, makes; public int of, with;      // so many parts of `a` to so many of `b`, the lesser
        public const float Error = .15f, Grain = .01f;    // of the share of the lesser, and never less than one in a hundred of the whole

        public static readonly Alloy[] All =
        {
            new Alloy { a = Mat.Copper, b = Mat.Tin, of = 7, with = 1, makes = Mat.Bronze },                // 88 to 12
            new Alloy { a = Mat.Copper, b = Mat.Zinc, of = 2, with = 1, makes = Mat.Brass },                // 67 to 33
            new Alloy { a = Mat.Gold, b = Mat.Copper, of = 3, with = 1, makes = Mat.RoseGold },             // 75 to 25: 18 carats
            new Alloy { a = Mat.Silver, b = Mat.Copper, of = 12, with = 1, makes = Mat.Sterling },          // 92.5 to 7.5
            new Alloy { a = Mat.Gold, b = Mat.Silver, of = 3, with = 2, makes = Mat.Electrum },             // 60 to 40
            new Alloy { a = Mat.Copper, b = Mat.Nickel, of = 3, with = 1, makes = Mat.Cupronickel },        // 75 to 25
            new Alloy { a = Mat.Tin, b = Mat.Lead, of = 3, with = 2, makes = Mat.Solder },                  // 60 to 40
            new Alloy { a = Mat.Metal, b = Mat.Coal, of = 49, with = 1, makes = Mat.Steel },                // 98 to 2
        };
        // the metals that are no mix
        public static readonly Mat[] Pure = { Mat.Copper, Mat.Tin, Mat.Zinc, Mat.Gold, Mat.Silver, Mat.Nickel, Mat.Lead, Mat.Metal };

        // what comes of so many cells of each, by Mat: one of the alloys, a metal alone, or slag
        public static Mat Judge(int[] of, int all)
        {
            foreach (var m in Pure) if (of[(int)m] >= all * (1 - Grain)) { bool some = false; foreach (var r in All) some |= Is(r, of, all); if (!some) return m; }
            foreach (var r in All) if (Is(r, of, all)) return r.makes;
            return Mat.Slag;
        }
        static bool Is(Alloy r, int[] of, int all)
        {
            float share = of[(int)r.b] / (float)all, right = r.with / (float)(r.of + r.with), strange = 1 - share - of[(int)r.a] / (float)all;
            return Math.Abs(share - right) <= Math.Max(Error * right, Grain) + 1e-5f && of[(int)r.b] > 0 && strange <= Grain;
        }
    }

    public sealed partial class Cells
    {
        // of alloy and of slag, what metal each cell was (or coal); it goes with it as its tone does
        public readonly byte[] made;
        static readonly bool[] Melted = Array.ConvertAll(Material.All, m => m.sets != Mat.Air), Keeps = new bool[Material.All.Length], Pours = new bool[Material.All.Length], Solid_ = new bool[Material.All.Length];
        static readonly byte[] Metal = new byte[Material.All.Length];               // the metal of each solid, dust and liquid; 0 when it is none
        static readonly Alloy[] Mix_ = new Alloy[Material.All.Length]; static readonly bool Known = Learn();
        static bool Learn()
        {
            Keeps[(int)Mat.Alloy] = Keeps[(int)Mat.Slag] = Keeps[(int)Mat.SlagDust] = Pours[(int)Mat.Alloy] = Solid_[(int)Mat.Slag] = Solid_[(int)Mat.SlagDust] = true; Metal[(int)Mat.Coal] = (byte)Mat.Coal;
            for (int k = 1; k < Material.All.Length; k++)
            {
                var info = Material.All[k]; var m = info.sets != Mat.Air ? info.sets : info.melts != Mat.Air ? Material.All[(int)info.melts].sets : Mat.Air;
                if (m == Mat.Air || m == Mat.Glass || m == Mat.Slag) continue;
                Metal[k] = (byte)m; Pours[k] = info.sets != Mat.Air; Solid_[k] = info.sets == Mat.Air && info.melting <= 1; Mix_[k] = Array.Find(Alloy.All, r => r.makes == m);
            }
            return true;
        }
        readonly int[] taken = new int[Alloy.All.Length];
        // what a cell of that is made of. Of an alloy, one part after another, so that together they are what it is
        byte Origin(byte m)
        {
            if (Mix_[m] is Alloy r) { int all = r.of + r.with, n = taken[Array.IndexOf(Alloy.All, r)]++ % all; return (byte)((n + 1) * r.with / all > n * r.with / all ? r.b : r.a); }
            return Metal[m] != 0 ? Metal[m] : (byte)Alloy.Pure[Roll() % (uint)Alloy.Pure.Length];      // (painted, it is of anything)
        }

        // (what burns has to have air: shut in, it is only the molten metal that lights it, again and again, and the two would never cool)
        bool Hot(int i) => mat[i] == (byte)Mat.Lava || mat[i] == (byte)Mat.Fire || mat[i] == (byte)Mat.Plasma || life[i] != 0 && OnFire(i) && (mat[i] == (byte)Mat.Thermite || Airy(i % W, i / W));
        bool Airy(int x, int y) { for (int k = 0; k < 8; k++) if (Get(x + Ax[k], y + Ay[k]) == Mat.Air || Get(x + Ax[k], y + Ay[k]) == Mat.Oxygen) return true; return false; }
        // heat beside it, or under or behind a wall no thicker than a crucible's (through which a stray flame is not enough: lava, plasma or
        // something that burns there)
        const int Wall = 5;
        bool Heated(int i, bool through)
        {
            int x = i % W, y = i / W;
            for (int k = 0; k < 4; k++)
            {
                int dx = k == 0 ? 1 : k == 1 ? -1 : 0, dy = k == 2 ? 1 : k == 3 ? -1 : 0;
                for (int d = 1; d <= Wall; d++) { int X = x + dx * d, Y = y + dy * d; if (!In(X, Y)) break; int j = Y * W + X; if (Hot(j)) { if (d > 1 ? mat[j] != (byte)Mat.Fire : !through) return true; break; } if (Kinds[mat[j]] != Kind.Static || mat[j] == (byte)Mat.Actor || (Metal[mat[j]] != 0 && mat[j] != (byte)Mat.Coal || mat[j] == (byte)Mat.Slag) && d == 1 && through) break; }
            }
            return false;
        }

        // ---- molten metal beside another: both are alloy from then on. Coal goes only into iron
        bool Mingle(int x, int y, int i)
        {
            if (!Pours[mat[i]]) return false; int k = (int)(Roll() & 7), X = x + Ax[k], Y = y + Ay[k]; if (!In(X, Y)) return false; int j = Y * W + X;
            if (!(Pours[mat[j]] && mat[j] != mat[i]) && !(mat[i] == (byte)Mat.Molten && mat[j] == (byte)Mat.Coal && Chance() < .2f)) return false;
            Set(x, y, Mat.Alloy); Set(X, Y, Mat.Alloy); return true;
        }

        // the mix: hot as any molten metal, it stirs, and takes in what else is molten, or dust, or coal. True when it is alloy no longer
        bool Blend(int x, int y, int i)
        {
            Wake(x, y); bool iron = made[i] == (byte)Mat.Metal;
            for (int k = 0; k < 8; k++)
            {
                int X = x + Ax[k], Y = y + Ay[k]; if (!In(X, Y)) continue; int j = Y * W + X; byte there = mat[j]; if (there == (byte)Mat.Alloy || there == 0) continue;
                if (Wet((Mat)there)) { Boil(X, Y); Set(x, y, Mat.SlagDust); return true; }
                if (Pours[there] ? Chance() < .3f : Kinds[there] == Kind.Powder && (Metal[there] != 0 || there == (byte)Mat.SlagDust) && Chance() < .05f || there == (byte)Mat.Coal && iron && Chance() < .2f) { Set(X, Y, Mat.Alloy); continue; }
                Heat(X, Y); if (Material.All[there].burns != 0 && there != (byte)Mat.Coal && Chance() < .1f) Ignite(X, Y);
            }
            if (Chance() < .3f) { int k = (int)(Roll() & 7), far = 1 + (int)(Roll() % 6), X = x + Ax[k] * far, Y = y + Ay[k] * far; if (In(X, Y) && mat[Y * W + X] == (byte)Mat.Alloy && made[Y * W + X] != made[i]) (made[i], made[Y * W + X]) = (made[Y * W + X], made[i]); }
            return false;
        }

        // ---- every so many steps, each pool of it as a whole
        const int Look = 10, Sets = 300 / Look;       // steps; and how many looks it has to be cold and still for
        readonly int[] lay; int looks;                // the look in which each cell last was of a pool
        readonly List<int> pool = new List<int>(), warm = new List<int>(); readonly int[] mix = new int[Material.All.Length];

        void Pools()
        {
            looks++;
            // what is on the fire: metal and slag melt through the wall of what holds them, and what is molten stays so
            warm.Clear();
            Parallel.For(0, H, () => (List<int>)null, (y, _, mine) =>
            {
                for (int i = y * W, end = i + W; i < end; i++) if ((Solid_[mat[i]] || Pours[mat[i]] && mat[i] != (byte)Mat.Alloy) && Heated(i, true)) (mine ??= new List<int>()).Add(i);
                return mine;
            }, mine => { if (mine != null) lock (warm) warm.AddRange(mine); });
            if (warm.Count > 1) warm.Sort();          // (the same whoever came first)
            foreach (int i in warm)
                if (lay[i] == looks) continue;
                else if (Solid_[mat[i]]) { if (Chance() < .15f) Set(i % W, i / W, Material.All[mat[i]].melts); }
                else { byte m = mat[i]; Gather(i, j => mat[j] == m); foreach (int j in pool) { life[j] = Material.All[m].life; lay[j] = looks; } Into(m); }

            for (int i = Array.IndexOf(mat, (byte)Mat.Alloy); i >= 0; i = i + 1 < mat.Length ? Array.IndexOf(mat, (byte)Mat.Alloy, i + 1) : -1)
            {
                if (lay[i] == looks) continue;
                Gather(i, j => mat[j] == (byte)Mat.Alloy); int moved = 0; byte top = 0; bool hot = false; foreach (int j in pool) top = Math.Max(top, life[j]);
                // what has moved, or come into it, since the last look
                foreach (int j in pool) { if (lay[j] != looks - 1 || life[j] < top) moved++; lay[j] = looks; hot = hot || Heated(j, false); }
                // (a drop of water shut in, that boils and comes back, only slows it)
                bool still = moved <= Math.Max(2, pool.Count / 60), stirs = moved > Math.Max(6, pool.Count / 3); byte now = (byte)(hot || stirs ? 0 : still || Chance() < .25f ? top + 1 : top);
                if (now < Sets) { foreach (int j in pool) { life[j] = now; Wake(j % W, j / W); } if (hot) Into((byte)Mat.Alloy); continue; }
                Array.Clear(mix, 0, mix.Length); foreach (int j in pool) mix[made[j]]++;
                var into = Alloy.Judge(mix, pool.Count); foreach (int j in pool) Harden(j % W, j / W, into);
            }
        }

        // all that is joined to that cell and like it, in `pool`
        void Gather(int from, Func<int, bool> like)
        {
            tour++; pool.Clear(); pool.Add(from); seen[from] = tour;
            for (int n = 0; n < pool.Count; n++)
                for (int k = 0; k < 8; k++) { int X = pool[n] % W + Ax[k], Y = pool[n] / W + Ay[k]; if (!In(X, Y)) continue; int j = Y * W + X; if (seen[j] == tour || !like(j)) continue; seen[j] = tour; pool.Add(j); }
        }

        // a pool on the fire melts the solid metal and the slag that touch it
        void Into(byte m)
        {
            for (int n = 0; n < pool.Count; n++) for (int k = 0; k < 8; k++) { int X = pool[n] % W + Ax[k], Y = pool[n] / W + Ay[k]; if (In(X, Y) && Solid_[mat[Y * W + X]] && Chance() < .2f) Set(X, Y, Material.All[mat[Y * W + X]].melts); }
        }

        // for whoever wants to know what a pool or a piece of slag is made of: how many cells it has, and of each metal in `of`; and how long until it
        // sets, in steps, or less than nothing while it is hot or moves
        public int Contents(int x, int y, int[] of, out int left)
        {
            Array.Clear(of, 0, of.Length); left = -1; if (!In(x, y) || !Keeps[mat[y * W + x]]) return 0; byte m = mat[y * W + x]; Gather(y * W + x, j => mat[j] == m); foreach (int j in pool) of[made[j]]++;
            if (m == (byte)Mat.Alloy && life[y * W + x] > 0) left = (Sets - life[y * W + x]) * Look; return pool.Count;
        }
        public void Recall(int x, int y, Mat metal) { if (In(x, y) && Keeps[mat[y * W + x]]) made[y * W + x] = (byte)metal; }
    }
}
