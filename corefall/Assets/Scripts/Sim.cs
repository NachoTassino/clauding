using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using Unity.Burst;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;
using UnityEngine;

// The cell rules and the step that runs them: compiled by Burst, on all cores, after Noita. The world is cut into blocks of about
// 64 x 64 cells; a step runs them in four passes (a checkerboard), so two blocks running at once are never close enough to touch
// the same cell and no locks are needed. A cell never reads or writes farther than Reach from itself.
// What the cells cannot do from a job (blasts, flung drops, things hung from the terrain, pieces cut loose) is noted as an Event and
// done by World when the step is over. There is one copy of every rule: the jobs and the plain Set both go through Sim.
public partial class World
{
    const int Block = 64, Reach = 48;              // Reach: how far a liquid looks along for a drop; must stay under Block less a move
    const int FarEvery = 4;                        // blocks far from the player run only every FarEvery-th step
    const int MostEvents = 1 << 18;

    enum Happens : byte { Removed, Ignite, Rupture, Release, Drop }
    struct Event { public int cell; public Happens what; public Mat m; public float vx, vy; }

    unsafe struct Sim
    {
        [NativeDisableUnsafePtrRestriction] public Mat* cells;
        [NativeDisableUnsafePtrRestriction] public byte* life, heat, anch, kinds, reactive, nowFlag, nextFlag, nowAwake, nextAwake;
        [NativeDisableUnsafePtrRestriction] public sbyte* vx;
        [NativeDisableUnsafePtrRestriction] public int* stamp, eventCount, flyerRoom;
        [NativeDisableUnsafePtrRestriction] public short* blockOfX;
        [NativeDisableUnsafePtrRestriction] public float* density;
        [NativeDisableUnsafePtrRestriction] public Motion* motions;
        [NativeDisableUnsafePtrRestriction] public Reaction* pairs;
        [NativeDisableUnsafePtrRestriction] public Event* events;
        public int W, H, D, blocksX, tick;
        public bool wrap, flat;
        public uint seed;

        // ---------- chance (xorshift: each block gets its own stream each step, so a step does not depend on which core ran what) ----------
        uint Roll() { uint s = seed; s ^= s << 13; s ^= s >> 17; s ^= s << 5; return seed = s; }
        int Next(int n) => (int)(Roll() % (uint)n);
        int Next(int a, int b) => a + Next(b - a);
        double NextDouble() => Roll() * (1.0 / 4294967296.0);

        // ---------- reading ----------
        int Wx(int x) { if (!wrap || (uint)x < (uint)W) return x; x %= W; return x < 0 ? x + W : x; }
        bool In(int x, int y, int z) { x = Wx(x); return x >= 0 && y >= 0 && z >= 0 && x < W && y < H && z < D; }
        int Id(int x, int y, int z) => (y * D + z) * W + Wx(x);
        public Mat Get(int x, int y, int z) { if (flat) z = 0; return In(x, y, z) ? cells[Id(x, y, z)] : (y >= H ? Mat.Air : Mat.Hull); }
        Kind Of(Mat m) => (Kind)kinds[(int)m];
        Kind At(int x, int y, int z) => Of(Get(x, y, z));
        bool Blocks(int x, int y, int z) { var k = At(x, y, z); return k == Kind.Solid || k == Kind.Powder; }
        bool Free(int x, int y, int z) { var k = At(x, y, z); return k == Kind.Empty || k == Kind.Gas || k == Kind.Fire; }

        // the six neighbours, in the order the rules look at them
        static int Nx(int n) => n == 0 ? 1 : n == 1 ? -1 : 0;
        static int Ny(int n) => n == 2 ? 1 : n == 3 ? -1 : 0;
        static int Nz(int n) => n == 4 ? 1 : n == 5 ? -1 : 0;
        // the eight around in one slice: right, left, up, down, then the corners
        static int Dx8(int n) => n == 0 ? 1 : n == 1 ? -1 : n < 4 ? 0 : (n & 1) == 0 ? 1 : -1;
        static int Dy8(int n) => n < 2 ? 0 : n == 2 ? 1 : n == 3 ? -1 : n < 6 ? 1 : -1;

        // ---------- writing ----------
        void Emit(Happens what, int cell, Mat m = Mat.Air, float x = 0, float y = 0)
        {
            int n = Interlocked.Increment(ref *eventCount) - 1;
            if (n < MostEvents) events[n] = new Event { cell = cell, what = what, m = m, vx = x, vy = y };
        }

        public void Wake(int x, int y, int z)
        {
            if (!In(x, y, z)) return;
            x = Wx(x);
            int i = (y * D + z) * W + x;
            var m = cells[i]; var k = Of(m);
            if (nextFlag[i] != 0 || k == Kind.Empty || (k == Kind.Solid && reactive[(int)m] == 0)) return;
            nextFlag[i] = 1; nextAwake[y / Block * blocksX + blockOfX[x]] = 1;
        }

        void Touch(int x, int y, int z)
        {
            Wake(x, y, z);
            for (int n = 0; n < 6; n++) Wake(x + Nx(n), y + Ny(n), z + Nz(n));
            Wake(x - 1, y + 1, z); Wake(x + 1, y + 1, z);      // whatever could now slide in from above
        }

        // the cell becomes m; false when it is outside the world
        public bool Write(int x, int y, int z, Mat m)
        {
            if (flat) z = 0;
            if (!In(x, y, z)) return false;
            int i = Id(x, y, z);
            cells[i] = m; heat[i] = 0; vx[i] = 0;
            life[i] = m == Mat.Fire ? (byte)Next(12, 45) : m == Mat.Smoke || m == Mat.Steam ? (byte)Next(30, 90) : m == Mat.Plasma ? (byte)Next(10, 26) : (byte)0;
            Touch(x, y, z);
            return true;
        }

        void Set(int x, int y, int z, Mat m)
        {
            if (!Write(x, y, z, m)) return;
            int i = Id(x, y, flat ? 0 : z);
            if (anch[i] != 0) Emit(Happens.Release, i);          // something hung from this cell (Mounts.cs)
        }

        bool TryMove(int x, int y, int z, int dx, int dy, int dz)
        {
            int X = x + dx, Y = y + dy, Z = z + dz;
            if (!In(X, Y, Z)) return false;
            int a = Id(x, y, z), b = Id(X, Y, Z);
            Mat ma = cells[a], mb = cells[b];
            var ka = Of(ma); var kb = Of(mb);
            bool open = kb == Kind.Empty || kb == Kind.Gas || kb == Kind.Fire;
            // heavier things sink through lighter liquid; a liquid lighter than the one above it (lift gel) rises through it
            bool sink = kb == Kind.Liquid && (dy < 0 ? density[(int)ma] > density[(int)mb] : dy > 0 && ka == Kind.Liquid && density[(int)ma] < density[(int)mb]);
            if (!open && !sink) return false;
            cells[a] = mb; cells[b] = ma;
            byte l = life[a]; life[a] = life[b]; life[b] = l;
            sbyte v = vx[a]; vx[a] = vx[b]; vx[b] = v;
            byte h = heat[a]; heat[a] = heat[b]; heat[b] = h;
            stamp[a] = tick; stamp[b] = tick;
            Touch(x, y, z); Touch(X, Y, Z);
            return true;
        }

        // ---------- one cell ----------
        public void Cell(int x, int y, int z)
        {
            var m = cells[Id(x, y, z)];
            switch (Of(m))
            {
                case Kind.Powder: if (!Fall(x, y, z, m)) Slide(x, y, z, m); break;
                case Kind.Liquid:
                    if (m == Mat.Lift) Lift(x, y, z);
                    else if (!(m == Mat.Lava ? Slag(x, y, z) : Contact(x, y, z, m))) { if (flat) Pour(x, y, z, m); else Flow(x, y, z, m); }
                    break;
                case Kind.Fire: Burn(x, y, z); break;
                case Kind.Gas: Drift(x, y, z, m); break;
                case Kind.Solid: if (reactive[(int)m] != 0) Contact(x, y, z, m); break;      // ice thaws, radioactive ore warms what is frozen
            }
        }

        // falling gathers speed (life holds it, in cells per step); on landing what it carried turns sideways, or flies up as drops
        bool Fall(int x, int y, int z, Mat m)
        {
            if (!flat)
            {
                int down = 0;
                while (down < 2 && TryMove(x, y - down, z, 0, -1, 0))
                {
                    down++;
                    if (At(x, y - down + 1, z) == Kind.Liquid) break;      // sinking through a lighter liquid is slow
                }
                return down > 0;
            }
            int i = Id(x, y, z), speed = life[i];
            var mo = motions[(int)m]; bool liquid = Of(m) == Kind.Liquid;
            int n = Math.Min(speed + 1, mo.terminal);
            if (liquid && Free(x, y - 1, z))
            {
                // a thick liquid beside a wall hangs there a while
                if (mo.stick > 0 && speed < 3 && (Blocks(x - 1, y, z) || Blocks(x + 1, y, z)) && NextDouble() < mo.stick) { Wake(x, y, z); return true; }
                // air shoves a falling drop about: it drifts, and a released slab frays at the edges into spray
                if (n >= 3 && NextDouble() < mo.spray * .3f * n / mo.terminal)
                {
                    int dx = Next(2) * 2 - 1;
                    bool edge = Get(x + dx, y + 1, z) != m;                                  // only the body's sides shed spray (the row above has not moved yet this step)
                    if (edge && !Blocks(x + dx, y, z) && TryMove(x, y, z, dx, -1, 0)) { life[Id(x + dx, y - 1, z)] = (byte)n; return true; }
                }
            }
            int fell = 0; bool sank = false;
            while (fell < n && TryMove(x, y - fell, z, 0, -1, 0))
            {
                fell++;
                if (At(x, y - fell + 1, z) == Kind.Liquid) { sank = true; break; }
            }
            // caught up with its own body falling below: it rides along at that speed instead of landing on it (which frays a falling mass from the inside)
            int ry = y - fell;
            if (liquid && !sank && fell < n && Get(x, ry - 1, z) == m && life[Id(x, ry - 1, z)] > 0)
            {
                life[Id(x, ry, z)] = (byte)Math.Max(1, Math.Min(n, life[Id(x, ry - 1, z)] + 1));
                Wake(x, ry, z);
                return true;
            }
            if (fell > 0)
            {
                int ny = y - fell;
                life[Id(x, ny, z)] = (byte)(fell == n && !sank ? n : 0);
                if ((fell < n || sank) && speed >= 2) Land(x, ny, z, m, speed);
            }
            else if (speed > 0) { life[i] = 0; Land(x, y, z, m, speed); }
            return fell > 0;
        }

        void Land(int x, int y, int z, Mat m, int speed)
        {
            var mo = motions[(int)m]; int i = Id(x, y, z);
            if (speed < 2 || mo.splash <= 0) return;
            if (Of(m) == Kind.Liquid)
            {
                // the fall turns sideways: the harder it hit, the faster it runs out along the surface
                int run = Math.Min(mo.reach, (int)(speed * mo.splash * (.4f + (float)NextDouble() * .6f) + .5f));
                int side = Next(2) * 2 - 1;
                if (Blocks(x + side, y, z)) side = -side;
                vx[i] = (sbyte)(side * run);
                if (run > 0) Wake(x, y, z);
                if (speed >= 4 && NextDouble() < mo.splash * (speed - 3) * .07f) Drop(x, y, z, m, speed, 1f);       // a few drops fly; most of it runs
            }
            else if (speed >= 3 && NextDouble() < mo.splash * .3f) Drop(x, y, z, m, speed, .6f);      // a grain bounces off the pile
        }

        // this cell becomes a thrown drop (or grain): it flies up and out and lands again as a cell, so nothing is lost
        void Drop(int x, int y, int z, Mat m, int speed, float lively)
        {
            int up = 1; while (up <= 3 && !Free(x, y + up, z)) up++;
            if (up > 3 || Interlocked.Decrement(ref *flyerRoom) < 0) return;
            float v = speed * S * 30;                                              // metres per second
            float sx = (Next(2) * 2 - 1) * v * (.15f + (float)NextDouble() * .35f) * lively, sy = v * (.2f + (float)NextDouble() * .3f) * lively;
            Set(x, y, z, Mat.Air);
            Emit(Happens.Drop, Id(x, y + up - 1, z), m, sx, sy);
        }

        bool Slide(int x, int y, int z, Mat m)
        {
            var mo = motions[(int)m];
            int s = Next(4);
            for (int n = 0; n < 4; n++)
            {
                int k = (s + n) % 4, dx = k == 0 ? 1 : k == 1 ? -1 : 0, dz = k == 2 ? 1 : k == 3 ? -1 : 0;
                if (flat && dz != 0) continue;
                if (Blocks(x + dx, y, z + dz)) continue;
                if (flat && mo.slump > 1 && Blocks(x + dx, y - 2, z)) continue;      // coarse grains need a deeper drop to let go
                if (!Blocks(x + dx, y - 1, z + dz) && mo.slide < 1 && NextDouble() > mo.slide) { Wake(x, y, z); return false; }
                if (TryMove(x, y, z, dx, -1, dz)) return true;
            }
            return false;
        }

        // liquid, one slice: falls, slides, runs on with whatever sideways speed it has, and spreads towards a drop or out from
        // under more liquid, held back by its own thickness
        void Pour(int x, int y, int z, Mat m)
        {
            var mo = motions[(int)m];
            if (Fall(x, y, z, m)) return;
            if (Slide(x, y, z, m)) return;
            int i = Id(x, y, z), mom = vx[i];
            if (mom != 0)
            {
                int d = mom > 0 ? 1 : -1, want = Math.Abs(mom), run = 0;
                while (run < want && Free(x + d * (run + 1), y, z)) run++;
                if (run > 0 && TryMove(x, y, z, d * run, 0, 0))
                {
                    int to = Id(x + d * run, y, z);
                    float f = run * mo.keep; int left = (int)f + (NextDouble() < f - (int)f ? 1 : 0);
                    vx[to] = (sbyte)(d * left); life[to] = 0;
                    return;
                }
                float back = want * mo.bounce; int bounced = (int)back + (NextDouble() < back - (int)back ? 1 : 0);
                vx[i] = (sbyte)(-d * bounced);
                if (bounced > 0) Wake(x, y, z);
            }
            bool pressed = At(x, y + 1, z) == Kind.Liquid;
            int first = Next(2);
            for (int n = 0; n < 2; n++)
            {
                int dx = (first + n) % 2 == 0 ? 1 : -1, go = 0;
                for (int r = 1; r <= Reach; r++)
                {
                    if (!Free(x + dx * r, y, z)) break;
                    bool drop = Free(x + dx * r, y - 1, z);
                    if (r <= mo.reach && (pressed || drop)) go = r;
                    if (drop) { if (go == 0) go = mo.reach; break; }
                }
                if (go == 0) continue;
                if (NextDouble() > mo.visc) { Wake(x, y, z); return; }
                int step = Math.Min(go, Math.Abs(mom) + 2);
                if (TryMove(x, y, z, dx * step, 0, 0))
                {
                    int to = Id(x + dx * step, y, z);
                    vx[to] = (sbyte)(dx * Math.Max(1, (int)(step * mo.keep + .5f))); life[to] = 0;
                    return;
                }
            }
            if (Free(x - 1, y, z) || Free(x + 1, y, z)) Wake(x, y, z);       // at the edge of a step: the drop it needs may open further along
        }

        // liquid in a world with depth (the harness's small cubes); the game's one-slice worlds use Pour
        void Flow(int x, int y, int z, Mat m)
        {
            if (Fall(x, y, z, m)) return;
            if (Slide(x, y, z, m)) return;
            if (m == Mat.Lava && Next(4) != 0) { Wake(x, y, z); return; }
            // how far it runs in one step: thin liquids level quickly, thick ones creep
            const int reach = 1;
            bool pressed = At(x, y + 1, z) == Kind.Liquid;
            int s = Next(4);
            for (int n = 0; n < 4; n++)
            {
                int k = (s + n) % 4, dx = k == 0 ? 1 : k == 1 ? -1 : 0, dz = k == 2 ? 1 : k == 3 ? -1 : 0, go = 0;
                // only spread towards a drop (or out from under more liquid), so flat pools come to rest
                for (int r = 1; r <= 10; r++)
                {
                    var there = At(x + dx * r, y, z + dz * r);
                    if (there != Kind.Empty && there != Kind.Gas) break;
                    var under = At(x + dx * r, y - 1, z + dz * r);
                    bool drop = under == Kind.Empty || under == Kind.Gas;
                    if (r <= reach && (pressed || drop)) go = r;
                    if (drop) { if (go == 0) go = reach; break; }
                }
                if (go > 0 && TryMove(x, y, z, dx * go, 0, dz * go)) return;
            }
        }

        // lift gel falls upward: it climbs through gas and heavier liquid and spreads out under a ceiling
        void Lift(int x, int y, int z)
        {
            if (TryMove(x, y, z, 0, 1, 0)) return;
            int s = Next(2) * 2 - 1;
            if (!Blocks(x + s, y + 1, z) && TryMove(x, y, z, s, 1, 0)) return;
            if (!Blocks(x - s, y + 1, z) && TryMove(x, y, z, -s, 1, 0)) return;
            if (Next(3) == 0 && Blocks(x + s, y + 1, z) && At(x + s, y, z) == Kind.Empty) TryMove(x, y, z, s, 0, 0);
        }

        // slag: molten slag from a thermite burn cools to rock after a while, a lava lake never does; while molten it eats plating and rock
        bool Slag(int x, int y, int z)
        {
            int i = Id(x, y, z);
            bool molten = heat[i] > 0;
            if (molten) { if (--heat[i] == 0) { Set(x, y, z, Mat.Basalt); return true; } Wake(x, y, z); }
            if (Contact(x, y, z, Mat.Lava)) return true;
            if (molten)
                for (int n = 0; n < 6; n++)
                {
                    int X = x + Nx(n), Y = y + Ny(n), Z = z + Nz(n);
                    Mat o = Get(X, Y, Z);
                    if (o == Mat.Metal && Next(40) == 0) HotSlag(X, Y, Z);      // a thermite burn eats through plating
                    else if ((o == Mat.Rock || o == Mat.Regolith) && Next(120) == 0) HotSlag(X, Y, Z);
                }
            return false;
        }

        // a cell turns to hot slag that stays molten for a few seconds, then sets as rock
        void HotSlag(int x, int y, int z) { Set(x, y, z, Mat.Lava); if (In(x, y, flat ? 0 : z)) heat[Id(x, y, flat ? 0 : z)] = (byte)Next(140, 250); }

        // The contact reactions of the cell at x,y,z (Mat m). True when it was used up or the row stops it there: nothing more to do with it.
        bool Contact(int x, int y, int z, Mat m)
        {
            if (reactive[(int)m] == 0) return false;
            bool waiting = false;
            for (int n = 0, ends = flat ? 4 : 6; n < ends; n++)
            {
                int X = x + Nx(n), Y = y + Ny(n), Z = z + Nz(n);
                var r = pairs[(int)m * Mats + (int)Get(X, Y, Z)];
                if (r.odds == 0) continue;
                if (r.odds > 1 && Next(r.odds) != 0) { waiting = true; continue; }
                if (r.outB != Same)
                {
                    var was = At(X, Y, Z);
                    Set(X, Y, Z, r.outB);
                    var now = Of(r.outB);
                    if ((was == Kind.Solid || was == Kind.Powder) && now != Kind.Solid && now != Kind.Powder && In(X, Y, 0))
                        Emit(Happens.Removed, Id(X, Y, 0), r.outB);             // what it held up may fall
                }
                if (r.act == Do.Slag) HotSlag(X, Y, Z);
                else if (r.act != Do.None && In(X, Y, flat ? 0 : Z)) Emit(r.act == Do.Ignite ? Happens.Ignite : Happens.Rupture, Id(X, Y, flat ? 0 : Z));
                bool used = r.outA != Same && (r.spent <= 1 || Next(r.spent) == 0);
                if (used) Set(x, y, z, r.outA);
                if (used || r.stop != 0) return true;
                waiting = true;
            }
            if (waiting) Wake(x, y, z);
            return false;
        }

        void Burn(int x, int y, int z)
        {
            int i = Id(x, y, z);
            if (life[i] == 0) { Set(x, y, z, Next(3) == 0 ? Mat.Smoke : Mat.Air); return; }
            life[i]--;
            if (Contact(x, y, z, Mat.Fire)) return;                 // put out by water, coolant or carbon dioxide; it lights what is beside it (Reactions.cs)
            bool fed = false;                       // oxygen beside it, or fuel that carries its own
            for (int n = 0; n < 6 && !fed; n++) { Mat o = Get(x + Nx(n), y + Ny(n), z + Nz(n)); fed = o == Mat.Oxygen || SelfOx(o); }
            if (!fed) life[i] = (byte)(life[i] > 7 ? life[i] - 7 : 0);      // in vacuum a flame is a flash
            if (Next(18) == 0) TryMove(x, y, z, 0, 1, 0);
            Wake(x, y, z);
        }

        // steam and smoke rise and thin out; steam turns back to water on anything cold
        void Rise(int x, int y, int z)
        {
            int i = Id(x, y, z);
            if (life[i] == 0) { Set(x, y, z, Mat.Air); return; }
            life[i]--;
            if (Contact(x, y, z, cells[i])) return;                    // steam turns back to water on anything cold (Reactions.cs)
            if (!TryMove(x, y, z, 0, 1, 0)) { int k = Next(4); TryMove(x, y, z, k == 0 ? 1 : k == 1 ? -1 : 0, 0, k == 2 ? 1 : k == 3 ? -1 : 0); }
            Wake(x, y, z);
        }

        // gas: spreads into empty space (hydrogen and methane upwards, carbon dioxide down), and sleeps once nothing around it is free
        void Drift(int x, int y, int z, Mat m)
        {
            if (m == Mat.Smoke || m == Mat.Steam) { Rise(x, y, z); return; }
            if (m == Mat.Plasma) { Glow(x, y, z); return; }
            float lean = m == Mat.Hydrogen ? .75f : m == Mat.Methane ? .5f : m == Mat.CO2 ? -.6f : 0;
            if (lean != 0 && NextDouble() < Math.Abs(lean))
            {
                int dy = lean > 0 ? 1 : -1, s = Next(3) - 1;
                for (int n = 0; n < 3; n++) if (Roam(x, y, z, (s + n + 1) % 3 - 1, dy)) return;
            }
            int start = Next(8);
            for (int n = 0; n < 8; n++) if (Roam(x, y, z, Dx8((start + n) % 8), Dy8((start + n) % 8))) return;
        }

        bool Roam(int x, int y, int z, int dx, int dy)
        {
            Mat self = Get(x, y, z), to = Get(x + dx, y + dy, z);
            var k = Of(to);
            if (k == Kind.Gas && to != self && to != Mat.Smoke && to != Mat.Steam)      // lighter gas rises through heavier, heavier sinks through lighter
            {
                float d = density[(int)to] - density[(int)self];
                if (!(dy > 0 && d > .3f || dy < 0 && d < -.3f)) return false;
            }
            else if (k != Kind.Empty) return false;
            return TryMove(x, y, z, dx, dy, 0);
        }

        // plasma: a short-lived burst of heat that lights fuel, melts plating and ice, and is quenched by water and coolant
        void Glow(int x, int y, int z)
        {
            int i = Id(x, y, z);
            if (life[i] == 0) { Set(x, y, z, Mat.Air); return; }
            life[i]--;
            if (Contact(x, y, z, Mat.Plasma)) return;
            int k = Next(4);
            if (!Roam(x, y, z, k == 0 ? 1 : k == 1 ? -1 : 0, k >= 2 ? 1 : 0)) Roam(x, y, z, 0, 1);
            Wake(x, y, z);
        }
    }

    // ---------- the jobs ----------
    // one block's awake cells, bottom row first, so a falling body moves together instead of tearing into spray
    [BurstCompile]
    unsafe struct RunBlocks : IJobParallelFor
    {
        public Sim sim;
        [NativeDisableUnsafePtrRestriction] public int* blocks;

        public void Execute(int n)
        {
            var s = sim; int block = blocks[n];
            s.seed = Mix(s.seed, (uint)s.tick, (uint)block);
            int bx = block % s.blocksX, y0 = block / s.blocksX * Block, y1 = Math.Min(s.H, y0 + Block);
            int x0 = bx * s.W / s.blocksX, x1 = (bx + 1) * s.W / s.blocksX;
            for (int y = y0; y < y1; y++) for (int z = 0; z < s.D; z++)
            {
                int row = (y * s.D + z) * s.W;
                for (int x = x0; x < x1; x++)
                {
                    int i = row + x;
                    if (s.nowFlag[i] == 0) continue;
                    s.nowFlag[i] = 0;
                    if (s.stamp[i] == s.tick) continue;               // already moved this step
                    s.Cell(x, y, z);
                }
            }
        }
    }

    // a block that sits this step out keeps its cells awake, less the ones that are empty by now
    [BurstCompile]
    unsafe struct CarryBlocks : IJobParallelFor
    {
        public Sim sim;
        [NativeDisableUnsafePtrRestriction] public int* blocks;

        public void Execute(int n)
        {
            var s = sim; int block = blocks[n];
            int bx = block % s.blocksX, y0 = block / s.blocksX * Block, y1 = Math.Min(s.H, y0 + Block);
            int x0 = bx * s.W / s.blocksX, x1 = (bx + 1) * s.W / s.blocksX;
            for (int y = y0; y < y1; y++) for (int z = 0; z < s.D; z++)
            {
                int row = (y * s.D + z) * s.W;
                for (int x = x0; x < x1; x++)
                {
                    int i = row + x;
                    if (s.nowFlag[i] == 0) continue;
                    s.nowFlag[i] = 0;
                    if (s.kinds[(int)s.cells[i]] == (byte)Kind.Empty) continue;
                    s.nextFlag[i] = 1; s.nextAwake[block] = 1;
                }
            }
        }
    }

    static uint Mix(uint a, uint b, uint c)
    {
        uint h = a * 0x9E3779B1u ^ b * 0x85EBCA77u ^ c * 0xC2B2AE3Du;
        h ^= h >> 15; h *= 0x2C1B3C6Du; h ^= h >> 13;
        return h == 0 ? 1u : h;
    }

    // ---------- the world's side ----------
    Sim sim;
    readonly List<GCHandle> pins = new List<GCHandle>();
    byte[] flagA, flagB, awakeA, awakeB;
    readonly int[] counters = new int[2];              // events noted, drops that may still fly
    int[] todo;                                        // blocks to run, listed by pass
    Event[] happened;
    uint baseSeed;
    int blocksY;

    unsafe T* Pin<T>(T[] a) where T : unmanaged { var h = GCHandle.Alloc(a, GCHandleType.Pinned); pins.Add(h); return (T*)h.AddrOfPinnedObject(); }

    unsafe void BuildSim(int seed)
    {
        int blocksX = Math.Max(1, W / Block);
        if (blocksX > 1) blocksX &= ~1;                 // an even count, so the two sides of the seam are never in the same pass
        blocksY = (H + Block - 1) / Block;
        var blockOfX = new short[W];
        for (int b = 0; b < blocksX; b++) for (int x = b * W / blocksX; x < (b + 1) * W / blocksX; x++) blockOfX[x] = (short)b;
        var density = new float[Info.Length];
        for (int i = 0; i < density.Length; i++) density[i] = Info[i].density;
        var reacts = new byte[Mats];
        for (int i = 0; i < Mats; i++) reacts[i] = (byte)(reactive[i] ? 1 : 0);
        flagA = new byte[cells.Length]; flagB = new byte[cells.Length]; awakeA = new byte[blocksX * blocksY]; awakeB = new byte[blocksX * blocksY];
        todo = new int[blocksX * blocksY * 2];
        happened = new Event[MostEvents];
        baseSeed = (uint)seed;
        int* count = Pin(counters);
        sim = new Sim
        {
            cells = Pin(cells), life = Pin(life), heat = Pin(heat), anch = Pin(anch), kinds = Pin(kinds), reactive = Pin(reacts),
            vx = Pin(vx), stamp = Pin(stamp), eventCount = count, flyerRoom = count + 1, blockOfX = Pin(blockOfX), density = Pin(density),
            motions = Pin(Motions), pairs = Pin(pair), events = Pin(happened), nowFlag = Pin(flagA), nextFlag = Pin(flagB), nowAwake = Pin(awakeA), nextAwake = Pin(awakeB),
            W = W, H = H, D = D, blocksX = blocksX, flat = flat, seed = Mix((uint)seed, 1, 2),
        };
    }

    void Unpin() { foreach (var h in pins) h.Free(); pins.Clear(); }
    ~World() => Unpin();

    // the cell becomes m, from outside the step (tools, blasts, generation)
    public void Set(int x, int y, int z, Mat m)
    {
        sim.wrap = wrap;
        if (!sim.Write(x, y, z, m)) return;
        int i = Id(x, y, flat ? 0 : z);
        if (anch[i] != 0 && !Hard(m)) Release(i, false);          // something hung from this cell (Mounts.cs)
        if (m == Mat.RadOre) HasRad = true;
    }

    void Wake(int x, int y, int z) { sim.wrap = wrap; sim.Wake(x, y, z); }

    // Cells far from the player (SetFocus) run only every FarEvery-th step and are carried over meanwhile, so the rest of the world
    // settles slowly while you are elsewhere (Noita simulates only the areas near the player too). Without a focus everything runs.
    int focusX, focusY, focusRange;
    public void SetFocus(int x, int y, int range) { focusX = x; focusY = y; focusRange = range; }

    public readonly long[] Spent = new long[3];       // timer ticks spent listing blocks, running the cells, and on what they noted and on cut-loose pieces (--perf)

    public unsafe void Step()
    {
        long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
        tick++;
        byte* flags = sim.nowFlag; sim.nowFlag = sim.nextFlag; sim.nextFlag = flags;
        byte* awake = sim.nowAwake; sim.nowAwake = sim.nextAwake; sim.nextAwake = awake;
        sim.tick = tick; sim.wrap = wrap;
        counters[0] = 0; counters[1] = NoDrops ? 0 : MostFlyers - Flyers.Count;

        // the awake blocks, sorted into the four passes and the ones that sit this step out
        int all = sim.blocksX * blocksY;
        int* list = stackalloc int[5];
        int* start = stackalloc int[5];
        for (int p = 0; p < 5; p++) list[p] = 0;
        for (int p = 0; p < 5; p++) start[p] = 0;
        for (int round = 0; round < 2; round++)
        {
            for (int b = 0; b < all; b++)
            {
                if (sim.nowAwake[b] == 0) continue;
                int bx = b % sim.blocksX, by = b / sim.blocksX, pass = (by & 1) * 2 + (bx & 1);
                if (focusRange > 0 && (b + tick) % FarEvery != 0)
                {
                    int mx = (bx * W / sim.blocksX + (bx + 1) * W / sim.blocksX) / 2, my = by * Block + Block / 2;
                    long dx = Dx(focusX, mx), dy = my - focusY, far = focusRange + Block / 2;
                    if (dx * dx + dy * dy > far * far) pass = 4;
                }
                if (round == 0) list[pass]++;
                else { todo[start[pass] + list[pass]++] = b; sim.nowAwake[b] = 0; }
            }
            if (round == 0) for (int p = 0; p < 5; p++) { start[p] = p == 0 ? 0 : start[p - 1] + list[p - 1]; }
            if (round == 0) for (int p = 0; p < 5; p++) list[p] = 0;
        }

        long t1 = System.Diagnostics.Stopwatch.GetTimestamp();
        fixed (int* blocks = todo)
        {
            new CarryBlocks { sim = sim, blocks = blocks + start[4] }.Schedule(list[4], 4).Complete();
            for (int p = 0; p < 4; p++) new RunBlocks { sim = sim, blocks = blocks + start[p] }.Schedule(list[p], 1).Complete();
        }
        long t2 = System.Diagnostics.Stopwatch.GetTimestamp();
        Happened();
        Supports();
        long t3 = System.Diagnostics.Stopwatch.GetTimestamp();
        Spent[0] += t1 - t0; Spent[1] += t2 - t1; Spent[2] += t3 - t2;
    }

    // what the step noted, done in cell order so it does not depend on which core got there first
    void Happened()
    {
        int n = Math.Min(counters[0], MostEvents);
        if (n == 0) return;
        Array.Sort(happened, 0, n, Comparer<Event>.Create((a, b) => a.cell != b.cell ? a.cell - b.cell : a.what - b.what));
        for (int e = 0; e < n; e++)
        {
            var ev = happened[e];
            int x = ev.cell % W, z = ev.cell / W % D, y = ev.cell / (W * D);
            switch (ev.what)
            {
                case Happens.Removed: if (ev.m == Mat.Air) Destroyed++; NoteRemoved(x, y); break;
                case Happens.Ignite: Ignite(x, y, z); break;
                case Happens.Rupture: Rupture(x, y, z); break;
                case Happens.Release: if (anch[ev.cell] != 0 && !Hard(cells[ev.cell])) Release(ev.cell, false); break;
                case Happens.Drop: Flyers.Add(new Flyer { pos = Center(x, y, z), vel = new Vector2(ev.vx, ev.vy), m = ev.m }); break;
            }
        }
    }

    // every awake cell (the harness's measure of the work, and of what it is)
    unsafe List<int> Awake()
    {
        var found = new List<int>();
        for (int block = 0; block < sim.blocksX * blocksY; block++)
        {
            if (sim.nextAwake[block] == 0) continue;
            int bx = block % sim.blocksX, y0 = block / sim.blocksX * Block, y1 = Math.Min(H, y0 + Block);
            for (int y = y0; y < y1; y++) for (int z = 0; z < D; z++) for (int x = bx * W / sim.blocksX; x < (bx + 1) * W / sim.blocksX; x++)
                if (sim.nextFlag[(y * D + z) * W + x] != 0) found.Add((y * D + z) * W + x);
        }
        return found;
    }
    public int Pending => Awake().Count;
    public Dictionary<Mat, int> Census() { var c = new Dictionary<Mat, int>(); foreach (int i in Awake()) { c.TryGetValue(cells[i], out int n); c[cells[i]] = n + 1; } return c; }
}
