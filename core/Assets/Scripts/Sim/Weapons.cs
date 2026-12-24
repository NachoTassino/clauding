using System;
using System.Collections.Generic;

namespace Core
{
    // What goes in the slots of a weapon: a projectile, or a module that changes the shot it is in. Both take energy, and add to the
    // wait between shots, to the recharge and to the cone. The weapon only gives the pace. Speeds in cells a step, times in steps
    public abstract class Part
    {
        public string name, about;
        public float energy;                // what it takes from the weapon
        public int delay, recharge;         // what it adds to the wait until the next shot, and to the recharge; less than nothing, it shortens them
        public float spread;                // and to the cone, in degrees
        public float speed = 1;             // what it multiplies the speed of all in its shot by
        public uint colour;

        static Part[] all;                  // (made when asked for: the two kinds are not there yet while this one is being set up)
        public static Part[] All => all ??= new Part[] { Projectile.Bolt, Projectile.Ball, Projectile.Orb, Module.Faster, Module.Slower };
    }

    // The speed of Noita's "Speed Up", and its price. There the slow ones do something else besides (Heavy Shot, x0.3, hits harder), so the
    // slower one is ours: just the opposite of the other, and it lets the next shot come sooner
    public sealed class Module : Part
    {
        public static readonly Module Faster = new Module { name = "Acelerador", about = "Lo que dispara con él va más rápido y más lejos", energy = 3, speed = 2.5f, colour = 0x6fe08a };
        public static readonly Module Slower = new Module { name = "Freno", about = "Lo que dispara con él va más lento y más cerca", energy = 3, speed = .4f, delay = -4, colour = 0xe07fd0 };
    }

    public sealed class Projectile : Part
    {
        public float slowest, fastest;
        public int life, more;              // how long it flies: so much, give or take
        public float falls, drag;           // what it gains downwards, and the share of its speed it loses, each step
        public float harm;                  // to what has a life; `fades`: less as it loses speed
        public bool fades;
        public int hole, digs;              // the radius of what it breaks off, and the toughest it can (see Material.tough)
        public float splash;                // the harm to what is within that radius but was not struck
        public float blow, shoves;          // how hard it strikes what is brittle, in m/s (see Material.snaps), and pushes an object
        public int bounces; public float keeps;      // times it comes back off what it strikes, and the share of its speed it keeps
        public int size = 1;                // the radius of its head, to draw it

        // Noita's spark bolt: 750-850 cells/s, gravity 200, friction 1.7, 40 +- 7 steps, 3 of damage, a hole of 2, 5 of mana, +3 of delay, -1 degree.
        // Of our own: it digs wood but not rock (there both stand the same), and cracks thin glass
        public static readonly Projectile Bolt = new Projectile
        {
            name = "Perno de energía", about = "Rápido y barato", energy = 5, delay = 3, spread = -1, slowest = 750 / 60f, fastest = 850 / 60f, life = 40, more = 7, falls = 200 / 3600f, drag = 1.7f / 60,
            harm = 3, hole = 2, digs = 8, blow = 7.2f, shoves = 9, colour = 0xff6a3c
        };
        // its bouncing burst: 650-750, gravity 250, friction .6, 750 steps, 10 bounces that keep .9, 3 of damage by its speed, no hole, 5 of mana, -2 of delay, -1 degree
        public static readonly Projectile Ball = new Projectile
        {
            name = "Rebote", about = "Rebota hasta 10 veces. No rompe nada", energy = 5, delay = -2, spread = -1, slowest = 650 / 60f, fastest = 750 / 60f, life = 750, more = 7, falls = 250 / 3600f, drag = .6f / 60,
            harm = 3, fades = true, shoves = 4, bounces = 10, keeps = .9f, colour = 0xffd23c
        };
        // its energy orb: 180-240, no gravity, friction 1, 50 +- 7 steps, 11 of damage and 4.5 round it, a hole of 15, 30 of mana, +6 of delay, +3.6 degrees
        public static readonly Projectile Orb = new Projectile
        {
            name = "Orbe de energía", about = "Lento y potente: estalla al chocar o al apagarse", energy = 30, delay = 6, spread = 3.6f, slowest = 180 / 60f, fastest = 240 / 60f, life = 50, more = 7, drag = 1 / 60f,
            harm = 11.25f, splash = 4.5f, hole = 15, digs = 8, blow = 9, shoves = 40, size = 3, colour = 0x6a86ff
        };
    }

    // one projectile on its way out: how many degrees off the aim, and how many times as fast as it would go
    public struct Thrown { public Projectile what; public float turn, speed; }

    // A kind of weapon: between what and what each of its numbers falls. The common ones are for the first levels, so all of them are
    // low, and each is good at one thing. The first one is always the same
    public sealed class WeaponType
    {
        public string name, about;
        public (float least, float most) energy, charge;           // what it holds, and what it gains in a second
        public (int least, int most) delay, recharge;              // steps from a shot to the next, and once it has gone through all its slots
        public (int least, int most) slots;
        public int shots = 1;                                      // slots it fires at once
        public (float least, float most) spread;                   // degrees of its cone; less than nothing, it makes up for what its slots add

        public static readonly WeaponType Starter = new WeaponType { name = "Reglamentaria", about = "la inicial: simple y pareja", energy = (100, 100), charge = (32, 32), delay = (12, 12), recharge = (24, 24), slots = (3, 3) };
        public static readonly WeaponType[] All =
        {
            Starter,
            new WeaponType { name = "Ráfaga", about = "muy rápida, pero abre el tiro", energy = (90, 130), charge = (35, 50), delay = (2, 4), recharge = (32, 44), slots = (5, 7), spread = (6, 10) },
            new WeaponType { name = "Dispersora", about = "tres a la vez, en abanico", energy = (110, 150), charge = (28, 40), delay = (18, 26), recharge = (40, 55), slots = (6, 6), shots = 3, spread = (16, 24) },
            new WeaponType { name = "Tirador", about = "lenta y certera: corrige la dispersión", energy = (130, 180), charge = (28, 40), delay = (16, 24), recharge = (26, 38), slots = (3, 4), spread = (-7, -4) },
            new WeaponType { name = "Batería", about = "mucha energía, que tarda en volver", energy = (260, 340), charge = (10, 16), delay = (8, 12), recharge = (22, 32), slots = (4, 5), spread = (1, 4) },
            new WeaponType { name = "Cargador", about = "muchas ranuras, recarga larga", energy = (90, 130), charge = (28, 38), delay = (9, 14), recharge = (62, 85), slots = (8, 10), spread = (2, 5) },
        };
    }

    // One weapon. It fires what is in its slots in order, always; past the last it recharges, and begins again
    public sealed class Weapon
    {
        public readonly WeaponType type;
        public readonly float most, charge, spread; public readonly int delay, recharge, shots;
        public readonly Part[] slots;                         // null: empty
        public float energy;
        public int next, wait, reload;                              // the slot that goes next, and the steps until it may
        int extra;                                                  // what its slots have added to the recharge since the last one

        public Weapon(WeaponType type, Random dice)
        {
            float Any((float least, float most) r) => r.least + (r.most - r.least) * (float)dice.NextDouble();
            this.type = type; shots = type.shots;
            energy = most = (float)Math.Round(Any(type.energy)); charge = (float)Math.Round(Any(type.charge)); spread = Any(type.spread);
            delay = dice.Next(type.delay.least, type.delay.most + 1); recharge = dice.Next(type.recharge.least, type.recharge.most + 1);
            slots = new Part[dice.Next(type.slots.least, type.slots.most + 1)];
            for (int i = 0; i < slots.Length; i++) slots[i] = Projectile.Bolt;
        }

        // something was put in or taken out: it begins again from the first
        public void Changed() { next = 0; extra = 0; }

        // one step: it gains energy all the time, also when it is not the one in his hands
        public void Step()
        {
            energy = Math.Min(most, energy + charge / 60);
            if (wait > 0) wait--;
            if (reload > 0) reload--;
        }

        // The trigger is down: what goes out is added to `into`. As in Noita, all that is drawn for a shot shares one state. A projectile
        // joins it; a module changes it and draws one more, which does not count among the weapon's shots. So it changes every projectile of its shot. What there is no
        // energy for is passed over, and what a module has taken by then is lost. A module past which there is nothing goes round to the
        // first of the slots, and then the weapon recharges
        public bool Fire(List<Thrown> into, Random dice)
        {
            if (wait > 0 || reload > 0) return false;
            var deck = new List<int>(); var gone = new List<int>(); var hand = new List<int>();
            for (int i = 0; i < slots.Length; i++) if (slots[i] != null) (i < next ? gone : deck).Add(i);
            if (deck.Count + gone.Count == 0) return false;
            var shot = new List<Projectile>(); float cone = spread, speed = 1; int after = delay; bool ended = false, round = false;

            bool Draw(bool goesRound)
            {
                if (deck.Count == 0)
                {
                    if (!goesRound) { ended = true; return true; }
                    gone.Sort(); deck.AddRange(gone); gone.Clear(); round = true;
                    if (deck.Count == 0) return true;
                }
                int i = deck[0]; deck.RemoveAt(0); var part = slots[i];
                if (part.energy > energy) { gone.Add(i); return false; }
                energy -= part.energy; hand.Add(i);
                cone += part.spread; after += part.delay; extra += part.recharge; speed = Math.Min(20, speed * part.speed);
                if (part is Projectile p) shot.Add(p); else DrawMany(1, true);
                return true;
            }
            void DrawMany(int many, bool goesRound)
            {
                for (int k = 0; k < many && !ended; k++)
                    if (!Draw(goesRound)) while (deck.Count > 0 && !Draw(goesRound)) { }
            }

            DrawMany(shots, false);
            foreach (var p in shot) into.Add(new Thrown { what = p, speed = speed, turn = Math.Max(0, cone) * ((float)dice.NextDouble() - .5f) });
            if (hand.Count > 0) wait = Math.Max(1, after);
            if (deck.Count == 0 || round) { next = 0; reload = Math.Max(0, recharge + extra); extra = 0; } else next = deck[0];
            return shot.Count > 0;
        }
    }

    public sealed partial class Cells
    {
        // whether nothing tougher than it can dig stands between the two: what goes off does nothing behind a wall
        public bool Reaches(int cx, int cy, int X, int Y, int digs)
        {
            int far = Math.Max(Math.Abs(X - cx), Math.Abs(Y - cy));
            for (int k = 1; k < far; k++)
            {
                int x = cx + (int)Math.Round((X - cx) * k / (float)far), y = cy + (int)Math.Round((Y - cy) * k / (float)far);
                if (!In(x, y) || KindAt(x, y) == Kind.Static && mat[y * W + x] != (byte)Mat.Actor && Material.All[mat[y * W + x]].tough > digs) return false;
            }
            return true;
        }

        // a projectile strikes at (cx, cy), going that way: it breaks off what terrain it can, raggedly, and scatters what is loose. What
        // belongs to objects is up to them
        public void Chip(int cx, int cy, Projectile p, float dx, float dy)
        {
            int r = p.hole; if (r == 0) return;
            var reached = new List<(int x, int y)>();            // all of it before anything changes
            for (int y = -r; y <= r; y++)
                for (int x = -r; x <= r; x++)
                    if (In(cx + x, cy + y) && x * x + y * y <= r * (r + 1) - (x == 0 && y == 0 ? 0 : r * Chance()) && Reaches(cx, cy, cx + x, cy + y, p.digs)) reached.Add((x, y));
            foreach (var (x, y) in reached)
            {
                int X = cx + x, Y = cy + y, i = Y * W + X; var kind = KindOf(mat[i]);
                if (held[i] || mat[i] == (byte)Mat.Actor) continue;
                if (kind == Kind.Static && Material.All[mat[i]].tough <= p.digs) Set(X, Y, Material.All[mat[i]].loosens != Mat.Air && Chance() < .3f ? Material.All[mat[i]].loosens : Mat.Air);
                else if (kind == Kind.Powder || kind == Kind.Liquid) Throw(X, Y, x - 2 * dx, y - 2 * dy, (.5f + .9f * Chance()) * (r > 3 ? 1.6f - (float)Math.Sqrt(x * x + y * y) / r : 1));
            }
        }
    }
}
