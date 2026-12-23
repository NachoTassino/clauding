namespace Core
{
    // Fire, smoke, steam and lava. Each cell has one count, `life`, which travels with it: for fire and gas how long they have
    // left; for what can burn, 0 while it is not burning and otherwise what is left of it.
    public sealed partial class Cells
    {
        public readonly byte[] life;

        public int Life(int x, int y) => In(x, y) ? life[y * W + x] : 0;
        public void SetLife(int x, int y, int left) { if (!In(x, y)) return; life[y * W + x] = (byte)left; Wake(x, y); }
        public bool OnFire(int i) => life[i] != 0 && Material.All[mat[i]].burns != 0;
        public int Burning { get { int n = 0; for (int i = 0; i < mat.Length; i++) if (OnFire(i)) n++; return n; } }

        // sets fire to what is at (x, y), if it is something that burns
        public void Ignite(int x, int y)
        {
            if (!In(x, y)) return;
            int i = y * W + x, burns = Material.All[mat[i]].burns;
            if (mat[i] == (byte)Mat.Fumes) { Set(x, y, Mat.Fire); return; }              // gas goes up all at once
            if (mat[i] == (byte)Mat.Gunpowder) { if (life[i] == 0) { life[i] = (byte)(2 + Roll() % 6); Wake(x, y); } return; }
            if (burns == 0 || life[i] != 0) return;
            life[i] = (byte)burns;
            Wake(x, y);
        }

        // the eight around a cell
        static readonly int[] Ax = { -1, 0, 1, -1, 1, -1, 0, 1 }, Ay = { -1, -1, -1, 0, 0, 1, 1, 1 };

        // something alight: water over it puts it out, water beside it in a moment, without air it smothers;
        // meanwhile it throws flames, passes the fire on and is used up
        void Burn(int x, int y, int i)
        {
            bool breathes = false;
            for (int k = 0; k < 8; k++)
            {
                int X = x + Ax[k], Y = y + Ay[k];
                if (!In(X, Y)) continue;
                var there = (Mat)mat[Y * W + X];
                // water under it does not put it out: oil floating on water burns, to the edges of the film
                if (there == Mat.Water && (Ay[k] > 0 || Ay[k] == 0 && Chance() < .03f))
                {
                    life[i] = 0;
                    if (Chance() < .3f) Set(X, Y, Mat.Steam);
                    Wake(x, y);
                    return;
                }
                breathes |= Open(X, Y);
            }
            if (!breathes) { life[i] = 0; return; }

            Wake(x, y);
            var info = Material.All[mat[i]];
            if (Get(x, y + 1) == Mat.Air && Chance() < .1f) Set(x, y + 1, Mat.Fire);
            Spread(x, y, 1);
            if (Chance() < .5f && --life[i] == 0) Set(x, y, Chance() < .4f ? Mat.Fire : Mat.Air);
        }

        // one neighbour, picked at random, may catch
        void Spread(int x, int y, float keenness)
        {
            int k = (int)(Roll() & 7), X = x + Ax[k], Y = y + Ay[k];
            if (In(X, Y) && Chance() < Material.All[mat[Y * W + X]].catching * keenness) Ignite(X, Y);
        }

        // a flame: it flickers upwards for a moment, sets things alight, and may leave smoke
        void Flame(int x, int y, int i)
        {
            for (int k = 1; k < 8; k++)
                if (Ay[k] >= 0 && Get(x + Ax[k], y + Ay[k]) == Mat.Water) { Set(x, y, Chance() < .2f ? Mat.Steam : Mat.Air); return; }
            for (int k = 0; k < 8; k++) Heat(x + Ax[k], y + Ay[k]);
            Spread(x, y, .7f);
            shade[i] = (byte)Roll();
            if (--life[i] == 0) { Set(x, y, Chance() < .25f ? Mat.Smoke : Mat.Air); return; }
            Wake(x, y);
            if (Chance() < .5f)
            {
                int X = x + (int)(Roll() % 3) - 1;
                if (Get(X, y + 1) == Mat.Air) Swap(x, y, X, y + 1);
            }
        }

        // smoke and steam rise, through air and as bubbles through liquid. Smoke fades; steam turns back into water
        void Drift(int x, int y, int i)
        {
            if (Chance() < .5f && --life[i] == 0) { Set(x, y, mat[i] == (byte)Mat.Steam ? Mat.Water : Mat.Air); return; }
            Wake(x, y);
            if (Chance() < .25f) return;
            bool Rises(int X, int Y) => In(X, Y) && (mat[Y * W + X] == (byte)Mat.Air || KindOf(mat[Y * W + X]) == Kind.Liquid);
            int way = (Roll() & 1) == 0 ? 1 : -1;
            if (Chance() < .7f && Rises(x, y + 1)) Swap(x, y, x, y + 1);
            else if (Rises(x + way, y + 1)) Swap(x, y, x + way, y + 1);
            else if (Rises(x + way, y)) Swap(x, y, x + way, y);
        }

        // lava meeting water freezes to rock and boils it off; meeting what burns, it sets it alight. True when it is no longer lava
        bool Lava(int x, int y)
        {
            bool near = false;
            for (int k = 0; k < 8; k++)
            {
                int X = x + Ax[k], Y = y + Ay[k];
                if (!In(X, Y)) continue;
                var there = mat[Y * W + X];
                if (there == (byte)Mat.Water) { Set(X, Y, Mat.Steam); Set(x, y, Mat.Rock); return true; }
                // lava flashes ice to steam: as water it would freeze the lava to rock and shield the rest of the ice
                if (there == (byte)Mat.Ice) { near = true; if (Chance() < .08f) Set(X, Y, Mat.Steam); continue; }
                Heat(X, Y);
                if (there == (byte)Mat.Metal || there == (byte)Mat.Filings) { near = true; if (Chance() < .01f) Set(X, Y, Mat.Molten); }
                if (there == (byte)Mat.Glass) { near = true; if (Chance() < .01f) Set(X, Y, Mat.MoltenGlass); }
                if (Material.All[there].burns == 0 || life[Y * W + X] != 0) continue;
                near = true;
                if (Chance() < .1f) Ignite(X, Y);
            }
            if (near) Wake(x, y);                                    // stay at it until it catches
            if (Get(x, y + 1) == Mat.Air && Chance() < .003f) Set(x, y + 1, Mat.Fire);
            return false;
        }
    }
}
