using System;
using System.Collections.Generic;

namespace Core
{
    // What the stones and liquids of the four kinds of place do in the grid (see CLASES.md). What takes more than the grid, as who sees whom or what is heard, is in Kinds.cs
    public sealed partial class Cells
    {
        static bool[] Of_(params Mat[] all) { var l = new bool[Material.All.Length]; foreach (var m in all) l[(int)m] = true; return l; }
        static readonly bool[] Fleshes = Of_(Mat.Dirt, Mat.Soil, Mat.Rock, Mat.Clay, Mat.Granite, Mat.Gravel, Mat.Hewn, Mat.Folded, Mat.Mud), Digests = Of_(Mat.Wood, Mat.Fungus, Mat.FungusDust, Mat.Resin, Mat.LivingRock, Mat.Muscle, Mat.Fat, Mat.Skin, Mat.Cartilage, Mat.Blood, Mat.OldBlood, Mat.Hatchery, Mat.Silk),
            Chills = Of_(Mat.Water, Mat.Brine, Mat.Holy, Mat.Ice, Mat.Snow, Mat.Freezing, Mat.Frost, Mat.Fat);

        // ---- for whoever takes it further, once a step: where stone that cries out was broken, what hatched, what skin is missing, what may have been cut loose, and where ink has dried
        public readonly List<(int x, int y)> cries = new List<(int, int)>(), hatched = new List<(int, int)>(), dried = new List<(int, int)>(); public readonly List<int> wounds = new List<int>(), severed = new List<int>();
        static void Note<T>(List<T> l, T what) { lock (l) if (l.Count < 6000) l.Add(what); }

        // a cell of the terrain is dug, cut or blown up: what is left in its place. (Objects have theirs)
        Mat Broken(int x, int y, int i)
        {
            switch ((Mat)mat[i])
            {
                case Mat.LivingRock: return Chance() < .3f ? Mat.Blood : Mat.Air;
                case Mat.Hatchery: float roll = Chance(); if (roll < .004f) Note(hatched, (x, y)); return roll < .16f ? Mat.Brood : Mat.Air;
                case Mat.Singing: if (Chance() < .1f) Note(cries, (x, y)); return Mat.Air;
                case Mat.Skin: Note(wounds, i); return Mat.Air;
                case Mat.Hover: Note(severed, i); return Mat.Air;
                default: return Mat.Air;
            }
        }

        bool Spills_(int x, int y, int i, Mat m)
        {
            switch (m)
            {
                case Mat.LiquidLight: if (charge[i] == 0) return false; Set(x, y, Mat.Plasma); return true;
                case Mat.LiveGold: if (charge[i] == 0) return false; Set(x, y, Mat.GoldSet); life[i] = (byte)(200 + Roll() % 55); return true;
                case Mat.Marrow: return Seeps(x, y);
                case Mat.Gastric: if (Get(x, y + 1) == Mat.Air && Chance() < .0002f) { Set(x, y, Mat.Fumes); return true; } return Eats(x, y, Digests, .02f, .2f, Mat.Fumes);
                case Mat.Tallow: if (life[i] != 0) return false; for (int k = 0; k < 8; k++) if (Chills[(int)Get(x + Ax[k], y + Ay[k])]) { Wake(x, y); if (Chance() >= (Get(x + Ax[k], y + Ay[k]) == Mat.Fat ? .002f : .02f)) return false; Set(x, y, Mat.Fat); return true; } return false;
                case Mat.OldBlood: if (!Dries(x, y, .003f)) return false; Set(x, y, Mat.Resin); return true;
                case Mat.Ink: if (!Dries(x, y, .006f)) return false; if (Chance() < .06f) Note(dried, (x, y)); Set(x, y, Mat.Air); return true;
                case Mat.Spit: Wake(x, y); if (Open(x, y - 1) || Chance() > .3f || life[i] == 0 || --life[i] != 0) return false; Set(x, y, Mat.Silk); return true;
                default: return false;
            }
        }
        // a thin film of it, on something that stands and with the air over it
        bool Dries(int x, int y, float often) { if (Get(x, y + 1) != Mat.Air || KindAt(x, y - 1) != Kind.Static || Get(x, y - 1) == Mat.Actor) return false; Wake(x, y); return Chance() < often; }
        // it makes that of what it touches, if it is one of these, and is used up in it
        bool Eats(int x, int y, bool[] these, float often, float spent, Mat into)
        {
            for (int k = 0; k < 8; k++) { int X = x + Ax[k], Y = y + Ay[k]; if (!In(X, Y) || !these[mat[Y * W + X]]) continue; Wake(x, y); if (Chance() >= often) continue; Set(X, Y, into); if (Chance() < spent) { Set(x, y, Mat.Air); return true; } }
            return false;
        }
        // marrow gets to the ground through what it has made of it already, so far
        bool Seeps(int x, int y)
        {
            for (int k = 0; k < 8; k++)
            {
                int X = x + Ax[k], Y = y + Ay[k]; for (int n = 0; n < 9 && Get(X, Y) == Mat.LivingRock; n++) { X += Ax[k]; Y += Ay[k]; }
                if (!In(X, Y) || !Fleshes[mat[Y * W + X]]) continue; Wake(x, y); if (Chance() >= .006f) continue; Set(X, Y, Mat.LivingRock); if (Chance() < .4f) { Set(x, y, Mat.Air); return true; }
            }
            return false;
        }
        // living gold goes back to what it was, a cell here and another there
        void Firm(int x, int y, int i) { if (life[i] == 0) return; Wake(x, y); if (Chance() < .35f && --life[i] == 0) Set(x, y, Mat.LiveGold); }
    }
}
