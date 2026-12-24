using System;
using System.Collections.Generic;

namespace Core
{
    // Molten metals that meet make a third one, in its real proportion and not in any other: what is over stays as it was. No cell is
    // won or lost. A new one is a row
    public sealed class Alloy
    {
        public Mat a, b, makes; public int of, with;      // so many cells of `a` with so many of `b`

        public static readonly Alloy[] All =
        {
            new Alloy { a = Mat.MoltenCopper, b = Mat.MoltenTin, of = 7, with = 1, makes = Mat.MoltenBronze },                // 88 to 12
            new Alloy { a = Mat.MoltenCopper, b = Mat.MoltenZinc, of = 2, with = 1, makes = Mat.MoltenBrass },                // 67 to 33
            new Alloy { a = Mat.MoltenGold, b = Mat.MoltenCopper, of = 3, with = 1, makes = Mat.MoltenRoseGold },             // 75 to 25: 18 carats
            new Alloy { a = Mat.MoltenSilver, b = Mat.MoltenCopper, of = 12, with = 1, makes = Mat.MoltenSterling },          // 92.5 to 7.5
            new Alloy { a = Mat.MoltenGold, b = Mat.MoltenSilver, of = 3, with = 2, makes = Mat.MoltenElectrum },             // 60 to 40
            new Alloy { a = Mat.MoltenCopper, b = Mat.MoltenNickel, of = 3, with = 1, makes = Mat.MoltenCupronickel },        // 75 to 25
            new Alloy { a = Mat.MoltenTin, b = Mat.MoltenLead, of = 3, with = 2, makes = Mat.MoltenSolder },                  // 60 to 40
            new Alloy { a = Mat.Molten, b = Mat.Coal, of = 49, with = 1, makes = Mat.MoltenSteel },                           // 98 to 2, and the coal need not melt
        };
        static readonly Alloy[] pairs = Pairs();
        static Alloy[] Pairs() { int n = Material.All.Length; var t = new Alloy[n * n]; foreach (var r in All) t[(int)r.a * n + (int)r.b] = t[(int)r.b * n + (int)r.a] = r; return t; }
        public static Alloy Of(byte a, byte b) => pairs[a * Material.All.Length + b];
    }

    public sealed partial class Cells
    {
        static readonly bool[] Melted = Array.ConvertAll(Material.All, m => m.sets != Mat.Air);
        readonly List<int> ones = new List<int>(), others = new List<int>(), melt = new List<int>();

        // a molten cell beside another: they mix, and where the two make something there is a little more of it
        void Mingle(int x, int y)
        {
            int k = (int)(Roll() & 7), X = x + Ax[k], Y = y + Ay[k]; if (!In(X, Y)) return;
            int i = y * W + x, j = Y * W + X; if (mat[i] == mat[j]) return;
            var recipe = Alloy.Of(mat[i], mat[j]);
            if (recipe != null && Chance() < .5f && Cast(i, recipe)) return;
            if (!Melted[mat[j]]) return;
            // and they stir: some way in, or what they make would keep them apart
            int far = 1 + (int)(Roll() % 5), U = x + Ax[k] * far, V = y + Ay[k] * far;
            if (Chance() < .4f && In(U, V) && Melted[mat[V * W + U]]) Swap(x, y, U, V);
        }

        // the cells it takes, the nearest, looked for from there through all that is molten of the three. False when there are not enough
        bool Cast(int from, Alloy r)
        {
            ones.Clear(); others.Clear(); melt.Clear(); tour++; melt.Add(from); seen[from] = tour;
            for (int n = 0; n < melt.Count && n < 400 && (ones.Count < r.of || others.Count < r.with); n++)
            {
                int i = melt[n]; if (mat[i] == (byte)r.a) { if (ones.Count < r.of) ones.Add(i); } else if (mat[i] == (byte)r.b) { if (others.Count < r.with) others.Add(i); if (Kinds[mat[i]] == Kind.Static) continue; }
                for (int k = 0; k < 8; k++)
                {
                    int X = i % W + Ax[k], Y = i / W + Ay[k]; if (!In(X, Y)) continue; int j = Y * W + X;
                    if (seen[j] == tour || held[j] || mat[j] != (byte)r.a && mat[j] != (byte)r.b && mat[j] != (byte)r.makes) continue;
                    seen[j] = tour; melt.Add(j);
                }
            }
            if (ones.Count < r.of || others.Count < r.with) return false;
            foreach (int i in ones) Set(i % W, i / W, r.makes); foreach (int i in others) Set(i % W, i / W, r.makes);
            return true;
        }
    }
}
