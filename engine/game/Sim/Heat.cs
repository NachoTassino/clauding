using System;
using System.Collections.Generic;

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

        // sets fire to what is at (x, y), if it is something that burns
        public void Ignite(int x, int y)
        {
            if (!In(x, y)) return;
            int i = y * W + x, burns = Material.All[mat[i]].burns;
            if (mat[i] == (byte)Mat.Fumes) { Set(x, y, Mat.Fire); stamp[i] = frame; lock (flash) flash.Add((x, y)); return; }      // (stamped, or a thick cloud would all go in one step)
            if (mat[i] == (byte)Mat.Guano) { if (life[i] == 0) { life[i] = (byte)(20 + Roll() % 40); Wake(x, y); } return; }
            if (mat[i] == (byte)Mat.Gunpowder) { if (life[i] == 0) { life[i] = (byte)(2 + Roll() % 6); Wake(x, y); } return; }
            if (burns == 0 || life[i] != 0) return;
            life[i] = (byte)burns;
            Wake(x, y);
        }

        // Gas goes up in a chain: what has just caught sets off the gas around it over gaps of a few cells, about once a step,
        // so that a cloud burns to the end from one spark, thick or thin. Not through anything solid or liquid, nor heavy gas
        List<(int x, int y)> flash = new List<(int x, int y)>(), lit = new List<(int x, int y)>();
        const int Leap = 7;                      // cells the fire jumps
        const int Gallop = 6;                    // cells a step it runs, whatever it jumps

        void Flash()
        {
            int rush = (frame + 1) * Gallop / Leap - frame * Gallop / Leap;      // a leap in most steps, so that a longer one is not a faster fire
            for (int pace = 0; pace < rush && flash.Count > 0; pace++)
            {
                (flash, lit) = (lit, flash);
                flash.Clear();
                foreach (var (x, y) in lit)
                    for (int dy = -Leap; dy <= Leap; dy++)
                        for (int dx = -Leap; dx <= Leap; dx++)
                            if (dx * dx + dy * dy <= Leap * Leap && Get(x + dx, y + dy) == Mat.Fumes && Clear(x, y, dx, dy)) Ignite(x + dx, y + dy);
            }
        }

        // nothing in the way of a flame from (x, y) to there
        bool Clear(int x, int y, int dx, int dy)
        {
            int far = Math.Max(Math.Abs(dx), Math.Abs(dy));
            for (int k = 1; k < far; k++)
            {
                int X = x + (int)Math.Round(dx * k / (double)far), Y = y + (int)Math.Round(dy * k / (double)far);
                if (!Open(X, Y) || Get(X, Y) == Mat.Heavy) return false;
            }
            return true;
        }

        // the eight around a cell
        static readonly int[] Ax = { -1, 0, 1, -1, 1, -1, 0, 1 }, Ay = { -1, -1, -1, 0, 0, 1, 1, 1 };

        // something alight: water over it puts it out, water beside it in a moment, without air it smothers;
        // meanwhile it throws flames, passes the fire on and is used up
        void Burn(int x, int y, int i)
        {
            var me = (Mat)mat[i];
            bool thermite = me == Mat.Thermite, breathes = thermite; int fed = 0;
            for (int k = 0; k < 8; k++)
            {
                int X = x + Ax[k], Y = y + Ay[k];
                if (!In(X, Y)) continue;
                var there = (Mat)mat[Y * W + X];
                if (thermite)
                {
                    // hot enough to melt metal and glass, under water too
                    if (Wet(there)) { if (Chance() < .15f) Boil(X, Y); }
                    else if (!Melt(X, Y, 2, .02f)) Heat(X, Y);
                    continue;
                }
                if (there == Mat.Clay || there == Mat.Snow) Heat(X, Y);
                if (there == Mat.Heavy) { if (Chance() < .1f) { life[i] = 0; Wake(x, y); return; } continue; }
                if (there == Mat.Oxygen) { fed++; if (Chance() < .03f) Set(X, Y, Mat.Fire); }
                // water under it does not put it out: oil floating on water burns, to the edges of the film
                if (Wet(there) && (Ay[k] > 0 || Ay[k] == 0 && Chance() < .03f))
                {
                    life[i] = 0;
                    if (Chance() < .3f) Boil(X, Y);
                    Wake(x, y);
                    return;
                }
                breathes |= Open(X, Y);
            }
            if (!breathes) { life[i] = 0; return; }

            Wake(x, y);
            var info = Material.All[mat[i]];
            if (me == Mat.Votive) { int c = (int)(Roll() & 7); if (Get(x + Ax[c], y + Ay[c]) == Mat.Votive) Ignite(x + Ax[c], y + Ay[c]); if (Chance() < .12f && --life[i] == 0) Set(x, y, Mat.Air); return; }      // (a flame of its own, that takes in nothing else)
            if (Get(x, y + 1) == Mat.Air && Chance() < .1f) Set(x, y + 1, Mat.Fire);
            // with oxygen beside it, it burns faster and spreads more
            for (int k = fed > 0 ? 4 : 1; k > 0; k--)
            {
                Spread(x, y, 1);
                if (Chance() >= (me == Mat.Coal ? .15f : .5f) || --life[i] != 0) continue;
                // what is left: molten metal of thermite, acid smoke of sulphur, ash of wood and coal now and then; and of fungus, its gas
                Set(x, y, thermite && Chance() < .5f ? Mat.Molten : me == Mat.Sulphur && Chance() < .3f ? Mat.AcidVapour : me == Mat.Phosphorus && Chance() < .5f ? Mat.Smoke : (me == Mat.Fungus || me == Mat.FungusDust) && Chance() < .5f ? Mat.FungusGas : (me == Mat.Wood || me == Mat.Coal || me == Mat.Fungus) && Chance() < .12f ? Mat.Ash : Chance() < .4f ? Mat.Fire : Mat.Air);
                return;
            }
        }

        // one neighbour, picked at random, may catch
        void Spread(int x, int y, float keenness)
        {
            int k = (int)(Roll() & 7), X = x + Ax[k], Y = y + Ay[k];
            if (In(X, Y) && Chance() < Material.All[mat[Y * W + X]].catching * keenness) Ignite(X, Y);
        }

        // a flame: it flickers upwards for a moment, sets things alight, and may leave smoke
        static readonly bool[] Fireproof = Those(m => m == (int)Mat.Air || m == (int)Mat.Fire || m == (int)Mat.Smoke);      // what a flame does nothing to, nor it to a flame
        void Flame(int x, int y, int i)
        {
            bool alone = x > 0 && y > 0 && x < W - 1 && y < H - 1; for (int k = 0; alone && k < 8; k++) alone = Fireproof[mat[i + Ay[k] * W + Ax[k]]]; if (alone) { Flicker(x, y, i); return; }
            for (int k = 1; k < 8; k++)
                if (Ay[k] >= 0 && Wet(Get(x + Ax[k], y + Ay[k]))) { if (Chance() < .2f) Boil(x + Ax[k], y + Ay[k]); Set(x, y, Mat.Air); return; }
            for (int k = 0; k < 8; k++)
            {
                int X = x + Ax[k], Y = y + Ay[k];
                if (Get(X, Y) == Mat.Heavy) { Set(x, y, Chance() < .3f ? Mat.Smoke : Mat.Air); return; }
                if (Get(X, Y) == Mat.Oxygen && Chance() < .06f) { Set(X, Y, Mat.Air); Spread(x, y, 3); Spread(x, y, 3); }      // it uses it up, but oxygen alone does not burn
                Heat(X, Y); Melt(X, Y, 0, .02f);                 // tin, zinc, lead and solder need no more than a flame
            }
            Spread(x, y, .7f); Flicker(x, y, i);
        }
        void Flicker(int x, int y, int i)
        {
            shade[i] = (byte)Roll();
            if (--life[i] == 0) { Set(x, y, Chance() < .25f ? Mat.Smoke : Mat.Air); return; }
            Wake(x, y);
            if (Chance() < .5f)
            {
                int X = x + (int)(Roll() % 3) - 1;
                if (Get(X, y + 1) == Mat.Air) Swap(x, y, X, y + 1);
            }
        }

        // smoke and steam rise, through air and as bubbles through liquid. Smoke fades; steam turns back into water, acid vapour into
        // acid. Oxygen just spreads, and the heavy gas sinks
        void Drift(int x, int y, int i)
        {
            var m = (Mat)mat[i];
            if (m == Mat.AcidVapour && Acid(x, y)) return;
            if (Chance() < (m == Mat.Oxygen || m == Mat.Heavy || m == Mat.Pollen ? .05f : .5f) && --life[i] == 0) { Set(x, y, m == Mat.Steam ? Mat.Water : m == Mat.AcidVapour ? Mat.Acid : Mat.Air); return; }
            Wake(x, y); if (m == Mat.Pollen) { Settle(x, y); return; }
            if (m == Mat.Heavy && KindAt(x, y + 1) != Kind.Liquid) { Sink(x, y, i); return; }
            if (m == Mat.Oxygen && KindAt(x, y + 1) != Kind.Liquid)
            {
                int k = (int)(Roll() & 7);
                int X = Ax[k] == 0 ? x : Past(x, y + Ay[k], Ax[k]);
                if (In(X, y + Ay[k]) && Get(X, y + Ay[k]) == Mat.Air) Swap(x, y, X, y + Ay[k]);
                return;
            }
            if (Chance() < .25f || Sieved(x, y)) return;
            bool Rises(int X, int Y) => In(X, Y) && (mat[Y * W + X] == (byte)Mat.Air || mat[Y * W + X] == (byte)Mat.Heavy || KindOf(mat[Y * W + X]) == Kind.Liquid);
            int way = (Roll() & 1) == 0 ? 1 : -1;
            if (Chance() < .7f && Rises(x, y + 1)) Swap(x, y, x, y + 1);
            else if (Rises(x + way, y + 1)) Swap(x, y, x + way, y + 1);
            else if (Rises(Past(x, y, way), y)) Swap(x, y, Past(x, y, way), y);
        }

        // pollen: down little by little, swaying to one side and the other with the height it is at; it does not go through a liquid, and what lands on something may take root
        public readonly List<(int x, int y)> sprouts = new List<(int x, int y)>();      // where, for whoever has the decoration
        void Settle(int x, int y)
        {
            if (Chance() < .3f) { int way = ((y >> 5) + (steps >> 7) & 1) == 0 == Chance() < .75f ? 1 : -1, X = Past(x, y, way); if (Get(X, y) == Mat.Air && In(X, y)) { Swap(x, y, X, y); return; } }
            if (Chance() > .25f || !In(x, y - 1)) return; var under = KindAt(x, y - 1); if (Get(x, y - 1) == Mat.Actor) return; if (under is Kind.Static or Kind.Powder) { Set(x, y, Mat.Air); if (Chance() < .05f && !held[(y - 1) * W + x]) lock (sprouts) sprouts.Add((x, y)); }
            else if (under == Kind.Liquid) Set(x, y, Mat.Air); else if (under is Kind.Empty or Kind.Gas) Swap(x, y, x, y - 1);
        }

        // a barrier of energy is nothing to a gas: it comes out at the other side
        bool Sieved(int x, int y)
        {
            if (Get(x, y + 1) != Mat.Barrier && Get(x + 1, y) != Mat.Barrier && Get(x - 1, y) != Mat.Barrier) return false; int k = (int)(Roll() & 3), dx = k == 1 ? 1 : k == 2 ? -1 : 0, dy = dx == 0 ? 1 : 0; if (Get(x + dx, y + dy) != Mat.Barrier) return false;
            int n = 1; while (n < 90 && Get(x + dx * n, y + dy * n) == Mat.Barrier) n++; if (Get(x + dx * n, y + dy * n) != Mat.Air) return false; Swap(x, y, x + dx * n, y + dy * n); return true;
        }

        // the next cell to that side, as a gas or a liquid goes: through the player, who is no wall to them
        int Past(int x, int y, int way)
        {
            do x += way; while (In(x, y) && mat[y * W + x] == (byte)Mat.Actor);
            return x;
        }

        // down through the air and any lighter gas, and along the bottom, as a liquid that weighs next to nothing
        void Sink(int x, int y, int i)
        {
            bool Lighter(int X, int Y) => In(X, Y) && (mat[Y * W + X] == (byte)Mat.Air || KindOf(mat[Y * W + X]) == Kind.Gas && mat[Y * W + X] != (byte)Mat.Heavy);
            int way = side[i] != 0 ? side[i] : (Roll() & 1) == 0 ? 1 : -1;
            if (Lighter(x, y - 1)) { if (Chance() < .8f) Swap(x, y, x, y - 1); return; }
            for (int turn = 0; turn < 2; turn++, way = -way)
                if (Lighter(x + way, y - 1)) { Swap(x, y, x + way, y - 1); return; }
            for (int turn = 0; turn < 2; turn++, way = -way)
            {
                int to = x;
                for (int far = 0; far < 5 && Lighter(Past(to, y, way), y); far++) to = Past(to, y, way);
                if (to == x) continue;
                side[Swap(x, y, to, y)] = (sbyte)way;
                return;
            }
        }

        // heat of that degree on the cell at (x, y). True when it is something that melts with it, though it may not have yet
        bool Melt(int x, int y, int heat, float often)
        {
            if (!In(x, y)) return false;
            ref readonly var info = ref Material.All[mat[y * W + x]];
            if (info.melts == Mat.Air || info.melting > heat) return false;
            if (Chance() < often * info.ease) Set(x, y, info.melts);
            return true;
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
                if (Wet((Mat)there)) { Boil(X, Y); Harden(x, y, Mat.Rock); return true; }
                if (there == (byte)Mat.Snow) { Set(X, Y, Mat.Steam); Harden(x, y, Mat.Obsidian); return true; }      // cooled so fast it is glass
                // lava flashes ice to steam: as water it would freeze the lava to rock and shield the rest of the ice
                if (there == (byte)Mat.Ice) { near = true; if (Chance() < .08f) Set(X, Y, Mat.Steam); continue; }
                Heat(X, Y);
                near |= Melt(X, Y, 1, .01f) || there == (byte)Mat.Clay;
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
