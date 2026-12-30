using System;
using System.Collections.Generic;

namespace Core
{
    // The player: a box of 10 x 34 cells with its own control, not a physics body (as in Noita). Rock and sand hold it up, but the
    // powder that falls on him goes through him: it heaps up in his cells, covers him and weighs on him. Liquid is moved out of its way, none of it erased. While it stands in the grid its cells are Mat.Actor,
    // which nothing flows into.
    public sealed partial class Player
    {
        public const int Wide = 10, Tall = 34, Low = 20;                  // Low: his height with his knees bent
        public const float Weight = 3;                   // per cell: more than oil, less than water, so it floats low in water and sinks in oil
        public const float Load = 1200;                  // what it weighs on an object it stands on, against a crate of 32 x 32 at 2560
        public const float Run = 180f / 60, Jump = 150f / 60;      // cells a step: 6 body widths a second, and a jump of about its own height
        const int Stair = 12;                            // the highest step walked up
        const int Lift = 4;                              // cells it rises in one step of time while walking up: a stair takes a moment
        const float Stroke = 100f / 60;                   // speed of a swimming stroke, up or down

        public bool Upside, Over;                        // (for this step) what is about him falls upwards: the roof holds him, and his jump and his jets take him down off it
        public float Drawn;                              // how much something pulls him to a side in this step, whatever he does with his legs
        // with the down key held he bends his knees, and goes slowly: he fits under what is low, and stays so for as long as there is no room to stand
        public bool Ducked { get; private set; } public int High => Ducked ? Low : Tall; int wrote = Tall;      // wrote: how high he is in the grid
        void Duck(bool down) { if (down == Ducked) return; Ducked = down; if (!down && !Fits(atX, atY)) { Ducked = true; return; } Write(atX, atY, 0); }
        public float X, Y, Vx, Vy;                       // the bottom left corner, in cells
        public bool Grounded { get; private set; }
        public float Submerged { get; private set; }     // the share of its height in liquid
        public int Cx => atX;                            // the cell of its bottom left corner as written in the grid
        public int Cy => atY;

        public const int Full = 100;
        public readonly Stains stains = new Stains();     // what he is covered with, whether he burns, and whether he can move
        public Perks has = new Perks();                   // what he was made better with
        public int Vigor;                                 // the health at most that he has gained in this run, over what he began with: see Pods
        public int Most => (Full + Vigor + Full / 2 * has[Perk.Organ]) / (has.Has(Perk.Glass) ? 2 : 1);      // the health he has when whole
        public bool Ends;                                 // once dead he stays so: the run is over (see App.Over)
        public string By = "", Cause = "";                // who may be striking him now; and what hurt him last
        public int Held;                                  // the height a pod holds him at
        public bool Safe;                                 // nothing hurts him: in a pod
        public int Health { get; private set; } = Full;
        public void Whole(int more) { if (!Dead) Health = Math.Max(1, Math.Min(Most, Health + more)); }
        public void Refuel(float much) { if (!Dead) Fuel = Math.Min(1, Fuel + much); }
        public bool Immortal = true;                      // what hurts him shows, and blasts push him, but his health stays: the sandbox starts like this
        public int Took;                                  // the harm done to him since whoever shows it last asked, though he be immortal
        public int Gold;                                  // the grains of gold dust he has taken
        public readonly List<(int x, int y)> Taken = new List<(int x, int y)>();      // where those of this step were: for whoever draws it
        public float Pain { get; private set; }          // 1 when just hurt, fading to 0: for whoever draws him
        int owed = Cells.Rest;                            // see Cells.Due
        public bool Dead => waiting > 0;
        // the jetpack: the jump key held on. It climbs as fast as he jumps, for three seconds, and fills on the ground in half a second
        public bool Endless = true;                       // it never runs out: the sandbox starts like this
        public float Fuel { get; private set; } = 1;      // the share of the tank
        public bool Flying { get; private set; }
        const int Tank = 180, Tap = 7, Pause = 44;        // steps it lasts, steps of holding until it lights, steps in the air until it fills
        int holding, aloft;
        const int Late = 8, Early = 6, Patience = 20;     // steps in which he can still jump after the ground ends, in which a jump asked for before it is there is kept, and of pushing in vain until he climbs over
        int asked, leaning;
        // his air: it goes down while what is round his head cannot be breathed, and with none left he drowns
        public float Air { get; private set; } = 1;       // the share of it
        const float Lasts = 20 * 60, Back = 8 * 60, Quick = 2 * 60;      // steps it lasts, that it takes to come back, and in oxygen
        const int Head = 8;                              // the rows of it, at the top
        float foul; int drowning;                        // how much of what is round his head cannot be breathed, evened out
        public float Sunk { get; private set; }          // rows of him that are in powder
        public float Ease { get; private set; } = 1;     // what that, and what lies over him, leaves of his strength to move
        bool wading;
        const int Rest = 120;                            // steps from his death until he is back where he began
        int waiting;
        int homeX, homeY;

        readonly Cells grid;
        float current;                                   // of the liquid that goes through him, in cells a step
        int atX, atY;                                    // where its cells are written
        bool written, flung;
        public int HitX, HitY; public float Hit;         // which way he was stopped in this step, and how fast he was going, in cells a step: for whoever breaks what stopped him
        public int PushX, PushY, Push;                   // a cell of an object it is walking into, and which way; Push 0 when it is not

        public Player(Cells grid, int x, int y) { this.grid = grid; homeX = x; homeY = y; MoveTo(x, y); }

        public void MoveTo(int x, int y)
        {
            wading = false; Upright(); Ducked = !Fits(x, y); if (Ducked && !Fits(x, y)) Ducked = false;      // (upright where there is room for it)
            while (y < grid.H && !Fits(x, y)) y++;       // never into rock or sand: up to the first room for it
            if (y >= grid.H) return;
            if (Dead) { waiting = 0; Health = Most; Pain = 0; stains.Clear(); }
            Air = 1; foul = 0;
            X = x; Y = y; Vx = Vy = 0; flung = false;
            Write(x, y, 0);
        }

        // where he is, upright or lying: his box, or that box on its side round the middle of his feet
        (int x, int y, int w, int h) Self => Down ? (atX + Wide / 2 - Tall / 2, atY, Tall, Wide) : (atX, atY, Wide, High);

        // what touches him hurts him, and what explodes near him hurts him and throws him
        void Feel()
        {
            Pain = Math.Max(0, Pain - .05f);
            int sum = 0, worst = 0, cells = 0; var what = Mat.Air;
            void Touch(int x, int y) { cells++; if (grid.In(x, y)) { int i = y * grid.W + x; byte m = grid.mat[i]; stains.Near(m); if (grid.OnFire(i) && m != (byte)Mat.Votive || (Mat)m is Mat.Fire or Mat.Lava or Mat.Plasma || Material.All[m].sets != Mat.Air && Material.All[m].harm > 0) stains.hot++; else if (grid.charge[i] != 0 && (Mat)m != Mat.Crystal) stains.live++; } int harm = grid.Harm(x, y); if (harm > 0 && has.Any && Bears(x, y)) return; if (harm > worst) what = grid.OnFire(y * grid.W + x) ? Mat.Fire : grid.charge[y * grid.W + x] != 0 ? Mat.Spark : grid.Get(x, y); sum += harm; worst = Math.Max(worst, harm); }
            var (bx, by, bw, bh) = Self;
            for (int dy = 0; dy < bh; dy++) { Touch(bx - 1, by + dy); Touch(bx + bw, by + dy); }
            for (int dx = 0; dx < bw; dx++) { Touch(bx + dx, by - 1); Touch(bx + dx, by + bh); if (Down) Touch(bx + dx, by); }      // (lying he is out of the grid, and what lies on the ground is where he is)
            if (what == Mat.Spark && stains.Shocks > 1) { sum = sum * 3 / 2; worst = worst * 3 / 2; } if (!Safe) stains.Step(cells, (float)Math.Sqrt(Vx * Vx + Vy * Vy), Submerged, has.Has(Perk.Fireproof) || has.Has(Perk.Frost), has.Has(Perk.Insulated) || has.Has(Perk.Live), has.Has(Perk.Frost), has.Has(Perk.Sealed));
            // burning takes a little of all he can have; what poisons him, too, but never the last of it
            if (stains.burning % 30 == 1) { Pain = 1; if (what == Mat.Air) Cause = "el fuego"; Lose(Math.Max(1, Most / 100)); if (Dead) return; } if (stains.Poisons && Health > Most / 20) { Pain = Math.Max(Pain, .5f); Cause = "el veneno"; Lose(Math.Min(Health - 1, Math.Max(1, Most / 50))); }
            if (stains.Kills) { Pain = Math.Max(Pain, .5f); Cause = "el veneno"; Lose(Math.Max(1, Most / 100)); if (Dead) return; }
            int hurt = Cells.Due(ref owed, Math.Min(worst, (sum + Wide - 1) / Wide));      // as many cells as he is wide are enough for all of it

            if (grid.Dosed > 0) { hurt += 2 * grid.Dosed; worst = 1; grid.Dosed = 0; }      // radiation goes into him, rather than touch him
            bool struck = false; int blow = 0, most = 45; float px = 0, py = 0;
            foreach (var blast in grid.blasts)
            {
                float power = grid.Power(blast, bx, by, bx + bw - 1, by + bh - 1);
                if (power <= 0) continue;
                float cx = bx + bw * .5f - blast.x, cy = by + bh * .5f - blast.y, far = Math.Max(1, (float)Math.Sqrt(cx * cx + cy * cy));
                int one = Cells.Blow(blast.force, power); if (Guarded(-cx, -cy, one)) continue;
                float kick = has.Has(Perk.Anchor) ? 0 : 4.5f * Cells.Punch(blast.force); struck |= one > 0; if (has.Has(Perk.Plated) || has.Has(Perk.Corpses)) one = 0; blow += one; most = Math.Max(most, one); px += cx / far * power * kick; py += (cy / far + .5f) * power * kick;
            }
            if (struck)
            {
                hurt += Math.Min(blow, most);                           // many small ones at once hurt him no more than this
                flung |= px * px + py * py > .1f;
                Vx = Math.Max(-Thrown, Math.Min(Thrown, Vx + px)); Vy = Math.Max(-Thrown, Math.Min(Thrown, Vy + py));
            }
            if (worst > 0 || blow > 0) Pain = 1;
            if (hurt > 0) { if (blow > 0) Cause = "una explosión"; else if (what != Mat.Air) Cause = Material.All[(int)what].name; else Cause = "la radiación"; Lose(hurt); }
        }

        // whether what is there does nothing to him, for what he was made better with
        bool Bears(int x, int y)
        {
            int i = y * grid.W + x; var m = grid.Get(x, y); if (grid.charge[i] != 0 && m != Mat.Crystal) return has.Has(Perk.Insulated) || has.Has(Perk.Live);
            return m == Mat.Fire || grid.OnFire(i) ? has.Has(Perk.Fireproof) || has.Has(Perk.Frost) : m is Mat.Acid or Mat.AcidVapour ? has.Has(Perk.Sealed) : m is Mat.Freezing or Mat.Frost && has.Has(Perk.Frost);
        }

        // gold dust comes to him by itself, from within him and round him: at his sides from further than he goes in a step, or he would climb the heap
        void Gather()
        {
            int far = 24 * has[Perk.Magnet];
            for (int y = atY - 2 - far; y < atY + High + 2 + far; y++)
                for (int x = atX - 4 - far; x < atX + Wide + 4 + far; x++)
                    if (grid.Get(x, y) == Mat.GoldDust) { grid.Set(x, y, Mat.Air); Taken.Add((x, y)); }
            Gold += Taken.Count << has[Perk.Greed];
        }

        // someone strikes him, or a shot of theirs does: it hurts, and pushes him, but for what his shield stops
        public void Struck(int harm, float px, float py, bool close = false, bool shot = false)
        {
            if (Safe || close && has.Has(Perk.Armoured)) return; if (shot && has.Any) harm = (int)Math.Ceiling(harm * (1 + .26f * has[Perk.Repulsor] + .25f * has[Perk.Echo])); if (has.Has(Perk.Anchor)) px = py = 0;
            if (Dead || harm <= 0 || Guarded(-px, -py, harm)) return; Pain = 1; Cause = By; Vx = Math.Max(-Thrown, Math.Min(Thrown, Vx + px)); Vy = Math.Max(-Thrown, Math.Min(Thrown, Vy + py)); flung |= px * px + py * py > 1; Lose(harm);
        }

        // pushed by what he himself does, and not hurt
        // what he fires pushes him back: for a moment his feet hold him less
        int pushed; public void Recoil(float px, float py) { if (Dead || Safe || has.Has(Perk.Anchor)) return; if (px * px + py * py > .06f) pushed = 7; Vx = Math.Max(-Thrown, Math.Min(Thrown, Vx + px)); Vy = Math.Max(-Thrown, Math.Min(Thrown, Vy + py * .7f)); }
        public void Thrust(float px, float py, bool lifts = false) { if (Dead || Safe || has.Has(Perk.Anchor)) return; Vx = Math.Max(-Thrown, Math.Min(Thrown, Vx + px)); Vy = Math.Max(-Thrown, Math.Min(Thrown, Vy + py)); flung |= px * px + py * py > (lifts ? .2f : 9); }

        // life taken from him for something: it shows, but the last of it is his
        public void Bleed(int much) { if (Dead) return; Pain = 1; Lose(Math.Min(much, Math.Max(0, Health - 1))); }

        // what stops explosions before they get to him: how much of it there is, and towards where it faces; (0, 0): all round
        public float Guard, GuardX, GuardY;
        const float Least = .2f, Cost = .06f;             // with less than this it stops nothing; and what each point of harm takes from it (Noita)
        bool Guarded(float dx, float dy, float harm)
        {
            float far = Math.Max(1, (float)Math.Sqrt(dx * dx + dy * dy));
            if (Guard < Least || (GuardX != 0 || GuardY != 0) && (dx * GuardX + dy * GuardY) / far < .087f) return false;      // (170 degrees of it)
            Guard = Math.Max(0, Guard - Cost * harm); return true;
        }

        void Lose(int hurt)
        {
            if (Safe) return;
            Took += hurt;
            if (Immortal) return;
            Health = Math.Max(0, Health - hurt);
            if (Health > 0) return;
            waiting = Rest; Push = 0; written = false; Flying = false; Fuel = 1;
            for (int dy = 0; dy < High; dy++) for (int dx = 0; dx < Wide; dx++) if (grid.Get(atX + dx, atY + dy) == Mat.Actor) grid.Set(atX + dx, atY + dy, Mat.Air);
        }

        // what he breathes: whatever is round his head, three cells out. Any liquid, any gas but oxygen when it is thick, or powder
        // over his face stops him. Without air he loses his health a point at a time, ten a second. Lying, his head is at the side he fell to,
        // out of the grid like the rest of him: it is what is in its own cells and before it that he breathes
        void Breathe()
        {
            if (has.Has(Perk.Gills)) { Air = 1; foul = 0; return; }
            int n = 0, bad = 0, good = 0, face = 0;
            var (bx, by, bw, bh) = Self; int hx = Down && Falls > 0 ? bx + bw - Head : bx, hy = Down ? by : by + bh - Head, hw = Down ? Head : bw;
            for (int y = hy; y < (Down ? by + bh : by + bh + 3); y++)
                for (int x = Down && Falls > 0 ? hx : hx - 3; x < (Down && Falls < 0 ? hx + hw : hx + hw + 3); x++)
                {
                    var kind = grid.KindAt(x, y);
                    if (x >= hx && x < hx + hw && y < by + bh && (!Down || kind == Kind.Powder)) { if (kind == Kind.Powder) face++; continue; }
                    if (kind == Kind.Static || kind == Kind.Powder) continue;
                    n++;
                    if (grid.Get(x, y) == Mat.Oxygen) good++; else if (kind == Kind.Liquid || kind == Kind.Gas) bad++;
                }
            bool buried = face * 2 >= Wide * Head;
            foul += ((n == 0 ? 0 : bad / (float)n) - foul) * .1f;
            if (!buried && n > 0 && good > .15f * n) Air = Math.Min(1, Air + 1 / Quick);
            else if (buried || foul > .4f)
            {
                Air = Math.Max(0, Air - 1 / Lasts);
                if (Air == 0 && ++drowning % 6 == 0) { Pain = Math.Max(Pain, .6f); Cause = "la falta de aire"; Lose(1); }
            }
            else Air = Math.Min(1, Air + 1 / Back);
        }

        // how deep he is in powder, and how much of it lies on him: to the knees he goes at half his speed, under a hill he hardly moves
        void Wade()
        {
            float held = 0, over = 0; wading = false;
            for (int dy = 0; dy < High; dy++)
                for (int dx = 0; dx < Wide; dx++)
                {
                    if (grid.KindAt(atX + dx, atY + dy) != Kind.Powder) continue;
                    held += Material.All[(int)grid.Get(atX + dx, atY + dy)].density / 6;
                    wading |= Settled(atX + dx, atY + dy);
                }
            Sunk = held / Wide;
            if (!wading) { Ease = 1; return; }
            for (int dx = 0; dx < Wide; dx++)
                for (int y = atY + High; y < atY + High + 200 && grid.KindAt(atX + dx, y) == Kind.Powder; y++) over += Material.All[(int)grid.Get(atX + dx, y)].density / 6;
            Ease = 1 / (1 + (float)Math.Pow(Sunk / 8, 1.5)) / (1 + over / Wide / 15);
        }

        // his cells are his again when what was in them has gone on
        void Hold()
        {
            for (int dy = 0; dy < High; dy++)
                for (int dx = 0; dx < Wide; dx++)
                    if (grid.Get(atX + dx, atY + dy) != Mat.Actor && grid.KindAt(atX + dx, atY + dy) != Kind.Powder && !grid.Behind(atX + dx, atY + dy)) { Write(atX, atY, 0); return; }
        }
        const float Thrown = 3.5f;                          // cells a step

        bool Blocks(int x, int y)
        {
            if (grid.Get(x, y) == Mat.Actor || Down && grid.Holds(x, y) || grid.Behind(x, y)) return false;      // (lying under an object he is not stopped by it)
            var kind = grid.KindAt(x, y);
            if (kind == Kind.Static) return true;
            if (kind != Kind.Powder || wading && y >= atY) return false;      // (in it, he goes through it; but what is under his feet holds him)
            return Settled(x, y);
        }

        bool Settled(int x, int y)
        {
            // sand holds weight once it lies on something: a grain in the air or adrift in a liquid, or one sitting on the head, does not
            var below = grid.KindAt(x, y - 1);
            return below != Kind.Empty && below != Kind.Liquid && grid.Get(x, y - 1) != Mat.Actor;
        }

        bool Fits(int x, int y)
        {
            for (int dy = 0; dy < High; dy++)
                for (int dx = 0; dx < Wide; dx++)
                    if (Blocks(x + dx, y + dy)) return false;
            return true;
        }

        // how high it must step to get to the next cell towards dir; 0 when that is a wall. It feels its way over the ground ahead: it is no
        // wall if somewhere within two stairs of here he has risen no more than he has advanced. So he climbs stairs, rough ground, and
        // slopes of up to 45 degrees, but anything steeper stops him
        int Climb(int x, int y, int dir)
        {
            // a barrel is no step, however low: he pushes it, or jumps. Nor is what is round, or hangs over his feet, until it does not give way
            int front = dir > 0 ? x + Wide : x - 1; bool open = true;
            for (int dy = 0; dy < Stair; dy++)
            {
                if (grid.In(front, y + dy) && grid.spared.Contains((y + dy) * grid.W + front) && !grid.Behind(front, y + dy)) return 0;
                if (open && Blocks(front, y + dy)) { open = false; if (dy >= 2 && leaning < Patience && grid.Holds(front, y + dy)) return 0; }
            }
            int up = 0, first = 0;
            for (int k = 1; k <= 2 * Stair; k++)
            {
                int most = up + Stair;
                while (!Fits(x + dir * k, y + up)) if (++up > most || !Fits(x + dir * (k - 1), y + up)) return 0;
                if (k == 1) first = up;
                if (up <= k) return first;
            }
            return 0;
        }

        // whether an object is what he stands on
        bool Aboard(int x, int y) { for (int dx = 0; dx < Wide; dx++) if (grid.Holds(x + dx, y - 1)) return true; return false; }

        // one step of 1/60 s. walk: -1, 0 or 1. jump: pressed just now. swim: the same key held. dive: the down key held
        public void Step(int walk, bool jump, bool swim, bool dive = false)
        {
            Taken.Clear(); if (stains.Any || stains.Slows < 1) { if (stains.stuck > 0) { walk = 0; jump = swim = dive = false; } if (stains.Has(Stain.Dizzy)) walk = -walk; } float quick = (1 + .4f * has[Perk.Legs]) * stains.Slows * (stains.burning > 0 ? 1.15f : 1), stroke = Stroke * (has.Has(Perk.Gills) ? 1.2f : 1), jumps = Jump * (.5f + .5f * stains.Slows), climbs = Jump * (1 + .75f * has[Perk.Nozzle]); int tank = Tank << has[Perk.Tank];
            if (Dead) { if (Ends && waiting == 2) return; if (--waiting == 0) { Health = Most; Pain = 0; MoveTo(homeX, homeY); } return; }
            if (Immortal) Health = Most; else if (Health > Most) Health = Most;
            Feel();
            if (Dead) return;
            Breathe();
            if (Dead) return;
            Gather();
            if (!Down) Hold();
            Wade();
            if (Down) { Lie(walk, jump || swim); return; }
            Duck(dive && !jump && !swim && Sunk < 6 && Submerged * High <= Tall / 2 && (Ducked || Grounded)); if (Ducked) { quick *= .45f; jump = false; }
            int cx = atX, cy = atY;
            // the liquid at both sides says how deep the player is, how heavy the liquid is and where it is going
            int rows = 0, left = 0, right = 0, samples = 0; float weight = 0, flow = 0; int walls = 0;
            for (int dy = 0; dy < High; dy++)
            {
                bool wet = false;
                for (int side = 0; side < 2; side++)
                {
                    int x = side == 0 ? cx - 1 : cx + Wide, y = cy + dy;
                    var kind = grid.KindAt(x, y);
                    if (kind == Kind.Static) walls++;
                    if (kind != Kind.Liquid) continue;
                    wet = true; samples++;
                    if (side == 0) left++; else right++;
                    weight += Material.All[(int)grid.Get(x, y)].density;
                    flow += grid.FlowAt(x, y);
                }
                if (wet) rows++;
            }
            // in a well as narrow as he is there is nothing at his sides: what he has pushed aside stands on his head
            if (walls == 2 * High)
                while (rows < High && grid.KindAt(cx + Wide / 2, cy + High + rows) == Kind.Liquid)
                    { weight += Material.All[(int)grid.Get(cx + Wide / 2, cy + High + rows)].density; samples++; rows++; }
            float s = rows / (float)High;
            Submerged = s;
            if (samples > 0) { weight /= samples; flow /= samples; }

            Grounded = !Fits(cx, cy - 1);
            // held up by no more than the edge of something steeper than 45 degrees it finds no footing: it slides off, and cannot jump.
            // On an object that is so already at some 34, when he does not walk: he does not stand on the side of a ball
            bool touches = Grounded; int slip = 0, steep = walk == 0 && Grounded && Aboard(cx, cy) ? 2 : 4;
            for (int d = -1; d <= 1 && Grounded; d += 2)
                if (Fits(cx + d, cy) && Fits(cx + 3 * d, cy - steep)) { slip = d; Grounded = false; }
            // thrown by an explosion he goes on until he comes down, whatever he does with his legs
            if (Grounded && Vy <= 0 || s > .5f) flung = false;
            float want = walk * Run * quick * (1 - .5f * s), grip = flung ? .02f : pushed > 0 ? .22f : shoved > 0 ? Footing : Grounded ? stains.Has(Stain.Oil) ? .05f : .7f : .35f;
            if (shoved > 0) shoved--; if (pushed > 0) pushed--;
            Vx += Math.Max(-grip, Math.Min(grip, want - Vx));

            Over = Upside && s < .5f; Upside = false; if (Over) { Grounded = !Fits(cx, cy + 1); slip = 0; touches = false; } Vy -= Over ? -Cells.Pull : Cells.Pull; if (!Over && s == 0 && Vy < 0 && has.Has(Perk.Nozzle)) Vy -= .4f * Cells.Pull;
            if (s > 0)
            {
                Vy += Cells.Pull * weight / Weight * s;          // lifted by the weight of the liquid it has pushed aside
                Vy *= 1 - .12f * s;
                if (dive) Vy = Math.Min(Vy, -stroke);            // swimming down, for as long as the key is held
                else if (swim) Vy = Math.Max(Vy, stroke);
                else if (Math.Abs(Vy) < .15f && Math.Abs(rows - High * Weight / weight) <= 1) Vy = 0;     // afloat: at rest, not bobbing for ever
            }
            asked = jump ? Early : asked - 1;
            if (jump && s > 0 && s < 1 || asked > 0 && (Grounded || aloft < Late && Vy <= 0 && !flung)) { Vy = Over ? -jumps : jumps; asked = aloft = 0; }
            // (deep in a liquid the same key swims)
            holding = swim ? holding + 1 : 0;
            if (Endless) Fuel = 1;
            Flying = swim && s < .5f && Fuel > 0 && (holding > Tap || !Grounded && !jump && aloft > Tap);
            if (Flying)
            {
                Vy = Over ? Math.Min(Vy, Math.Max(-climbs, Vy - Cells.Pull * 75 / 35)) : Math.Max(Vy, Math.Min(climbs, Vy + Cells.Pull * 75 / 35));
                if (!Endless) Fuel = Math.Max(0, Fuel - 1f / tank);
            }
            aloft = Grounded || s >= .5f ? 0 : aloft + 1;
            if (aloft == 0) Fuel = Math.Min(1, Fuel + 6f / tank);
            else if (!swim && aloft > Pause) Fuel = Math.Min(1, Fuel + .4f / tank);
            Vy = Math.Max(-8, Over ? Math.Min(8, Vy) : Vy); if (Safe) Vy = Math.Max(-1.5f, Math.Min(1.5f, Held - atY));      // (a pod holds him, whatever there is under it)
            if (wading)
            {
                // up with the jump key held, as slowly as what is on him lets him; no blow throws him out of it either
                if (swim) Vy = Jump;
                Vy = Math.Min(Vy, Jump * Ease); Vx = Math.Max(-Run * quick * Ease, Math.Min(Run * quick * Ease, Vx));
                // to the knees or less, he climbs out of it as he walks
                int top = 0;
                for (int dy = 0; dy < High; dy++) for (int dx = 0; dx < Wide; dx++) if (Settled(atX + dx, atY + dy) && grid.KindAt(atX + dx, atY + dy) == Kind.Powder) top = dy + 1;
                if (walk != 0 && top <= Stair) { Vy = Math.Max(Vy, .5f); }
            }

            // carried along by a current, and by deeper liquid on one side than on the other
            float push = walk == slip ? 0 : slip;
            // what goes through him in a step, over the rows it has to do it, is how fast it runs
            current += (Math.Max(-2.5f, Math.Min(2.5f, grid.Passed / (float)Math.Max(6, rows))) - current) * .3f;
            if (s >= .5f)
            {
                push += flow * s + current * s;
                if (walls == 0 && Math.Abs(left - right) >= 2) push += (left - right) / (float)High * .8f;
            }

            // walking against an object too high to step on, or about to in this step: whoever moves the objects reads this and shoves
            Push = 0;
            int ahead = 1;
            while (walk != 0 && ahead <= 3 && Fits(cx + walk * ahead, cy)) ahead++;
            if (walk != 0 && ahead <= 3 && Climb(cx + walk * (ahead - 1), cy, walk) == 0)
                for (int dy = 0; dy < High && Push == 0; dy++)
                {
                    int x = walk > 0 ? cx + Wide + ahead - 1 : cx - ahead;
                    if (grid.Holds(x, cy + dy)) { Push = walk; PushX = x; PushY = cy + dy; }
                }

            HitX = HitY = 0; Hit = 0;
            bool stood = touches && Vy <= 0;
            push += Drawn; Drawn = 0; float nx = X + Vx + push;
            int to = (int)Math.Floor(nx), dir = Math.Sign(to - cx), lift = Lift;
            while (cx != to)
            {
                if (Fits(cx + dir, cy)) { cx += dir; continue; }
                if (Over) { int off = 1; while (off <= Stair && !Fits(cx + dir, cy - off)) off++; if (off <= Stair && Fits(cx, cy - off)) { cy -= off; Y -= off; cx += dir; Vy = Math.Min(Vy, 0); continue; } }      // (along the roof, under what hangs from it)
                int up = Climb(cx, cy, dir), rise = Math.Min(up, lift);
                cy += rise; Y += rise; lift -= rise;
                if (rise > 0) Vy = Math.Max(Vy, 0);                   // the foot is on the step: it does not drop back
                if (up > 0 && rise == up) { cx += dir; continue; }
                if (up == 0) { HitX = dir; Hit = Math.Abs(Vx + push); }
                nx = cx; if (up == 0) Vx = Push == dir ? dir * .32f : 0;      // a wall; or the rest of the stair, in the next step. (He keeps up with what he pushes, or he would go after it by jerks)
                break;
            }
            X = nx;
            leaning = walk != 0 && cx == atX ? leaning + 1 : 0;
            // walking down a slope or low steps it keeps its feet on the ground, or it could not jump from one
            if (stood && s < .5f && cx != atX && lift == Lift && Fits(cx, cy - 1))
                for (int down = 1; down <= Lift; down++)      // as fast as it climbs: off anything higher it falls
                    if (!Fits(cx, cy - down - 1)) { cy -= down; Y -= down; break; }
                    else if (!Fits(cx, cy - down)) break;

            float hit = -Vy, ny = Y + Vy; bool soft = s > .1f || wading;
            int toY = (int)Math.Floor(ny), dirY = Math.Sign(toY - cy); bool aside = false;
            while (cy != toY)
            {
                if (Fits(cx, cy + dirY)) { cy += dirY; continue; }
                // his head caught by the corner of something: round it, if that is no more than three cells
                for (int d = 1; d <= 6 && dirY > 0 && !aside; d++)
                {
                    int by = (d + 1) / 2 * (d % 2 == 0 ? -1 : 1);
                    if (by * walk >= 0 && Fits(cx + by, cy) && Fits(cx + by, cy + 4)) { cx += by; X += by; aside = true; }
                }
                if (aside && Fits(cx, cy + dirY)) continue;
                if (Math.Abs(Vy) > Hit) { HitX = 0; HitY = dirY; Hit = Math.Abs(Vy); }
                if (dirY < 0 && !soft) Alight(-Vy, cx, cy);
                ny = cy; Vy = 0; break;
            }
            Y = ny;
            if (Dead) return;
            if (cx != atX || cy != atY) Write(cx, cy, hit);
        }

        // something comes up under his feet, so many rows: he goes up with it. False when there is no room for him
        public bool Raise(int rows)
        {
            int y = atY; while (y < atY + rows && Fits(atX, y + 1)) y++;
            if (y == atY) return false;
            Y = y; Vy = Math.Max(Vy, 0); Write(atX, y, 0); return true;
        }

        // lifts the box out of the grid and writes it at (x, y)
        void Write(int x, int y, float hit)
        {
            bool Inside(int X, int Y) => X >= x && X < x + Wide && Y >= y && Y < y + High;
            var left = new List<(int x, int y)>();
            var taken = new List<(int x, int y)>(Wide * High);
            if (written)
                for (int dy = 0; dy < wrote; dy++)
                    for (int dx = 0; dx < Wide; dx++)
                    {
                        if (grid.Get(atX + dx, atY + dy) != Mat.Actor) continue;          // powder: it stays
                        grid.Set(atX + dx, atY + dy, Mat.Air);
                        if (!Inside(atX + dx, atY + dy)) left.Add((atX + dx, atY + dy));
                    }
            for (int dy = 0; dy < High; dy++)
                for (int dx = 0; dx < Wide; dx++) if (grid.KindAt(x + dx, y + dy) != Kind.Powder && !grid.Behind(x + dx, y + dy)) taken.Add((x + dx, y + dy));
            if (!grid.MakeRoom(taken, Inside, left, x + Wide / 2, hit, false)) return;      // no room at all: better not to be written
            foreach (var (X, Y) in taken) grid.Set(X, Y, Mat.Actor);
            atX = x; atY = y; written = true; wrote = High;
        }
    }
}
