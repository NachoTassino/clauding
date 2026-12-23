using System;
using System.Collections.Generic;

namespace Core
{
    // What a weapon throws. It brings its own cost and harm: the weapon only gives the pace. Speeds in cells a step, times in steps
    public sealed class Projectile
    {
        public string name;
        public float energy;                // what it takes from the weapon
        public int delay;                   // what it adds to the wait between shots
        public float spread;                // and to the cone, in degrees
        public float slowest, fastest;
        public int life, more;              // how long it flies: so much, give or take
        public float falls, drag;           // what it gains downwards, and the share of its speed it loses, each step
        public float harm;                  // to what has a life
        public int hole, digs;              // the radius of what it breaks off, and the toughest it can (see Material.tough)
        public float blow, shoves;          // how hard it strikes what is brittle, in m/s (see Material.snaps), and pushes an object
        public uint colour;

        // Noita's spark bolt: 750-850 cells/s, gravity 200, friction 1.7, 40 +- 7 steps, 3 of damage, a hole of 2, 5 of mana, +3 of delay, -1 degree.
        // Of our own: it digs wood but not rock (there both stand the same), and cracks thin glass
        public static readonly Projectile Bolt = new Projectile
        {
            name = "Perno de energía", energy = 5, delay = 3, spread = -1, slowest = 750 / 60f, fastest = 850 / 60f, life = 40, more = 7, falls = 200 / 3600f, drag = 1.7f / 60,
            harm = 3, hole = 2, digs = 8, blow = 7.2f, shoves = 9, colour = 0xff6a3c
        };
    }

    // A kind of weapon: between what and what each of its numbers falls. The common ones are for the first levels, so all of them are
    // low, and each is good at one thing. The first one is always the same
    public sealed class WeaponType
    {
        public string name, about;
        public (float least, float most) energy, charge;           // what it holds, and what it gains in a second
        public (int least, int most) delay, recharge;              // steps from a shot to the next, and once it has gone through all its slots
        public (int least, int most) slots;
        public int shots = 1;                                      // slots it fires at once
        public (float least, float most) spread, speed = (1, 1);   // degrees of its cone, and what it multiplies the speed of what it throws by

        public static readonly WeaponType Starter = new WeaponType { name = "Reglamentaria", about = "la inicial: simple y pareja", energy = (100, 100), charge = (32, 32), delay = (12, 12), recharge = (24, 24), slots = (3, 3) };
        public static readonly WeaponType[] All =
        {
            Starter,
            new WeaponType { name = "Ráfaga", about = "muy rápida, pero abre el tiro", energy = (90, 130), charge = (35, 50), delay = (2, 4), recharge = (32, 44), slots = (5, 7), spread = (6, 10), speed = (.95f, 1.05f) },
            new WeaponType { name = "Dispersora", about = "tres a la vez, en abanico", energy = (110, 150), charge = (28, 40), delay = (18, 26), recharge = (40, 55), slots = (6, 6), shots = 3, spread = (16, 24), speed = (.8f, .95f) },
            new WeaponType { name = "Tirador", about = "lenta, derecha y de largo alcance", energy = (100, 150), charge = (25, 38), delay = (16, 24), recharge = (26, 38), slots = (2, 3), speed = (1.35f, 1.55f) },
            new WeaponType { name = "Batería", about = "mucha energía, que tarda en volver", energy = (260, 340), charge = (10, 16), delay = (8, 12), recharge = (22, 32), slots = (4, 5), spread = (1, 4), speed = (.95f, 1.05f) },
            new WeaponType { name = "Cargador", about = "muchas ranuras, recarga larga", energy = (90, 130), charge = (28, 38), delay = (9, 14), recharge = (62, 85), slots = (8, 10), spread = (2, 5), speed = (.95f, 1.05f) },
        };
    }

    // One weapon. It fires what is in its slots in order, always; past the last it recharges, and begins again
    public sealed class Weapon
    {
        public readonly WeaponType type;
        public readonly float most, charge, spread, speed; public readonly int delay, recharge, shots;
        public readonly Projectile[] slots;                         // null: empty
        public float energy;
        public int next, wait, reload;                              // the slot that goes next, and the steps until it may

        public Weapon(WeaponType type, Random dice)
        {
            float Any((float least, float most) r) => r.least + (r.most - r.least) * (float)dice.NextDouble();
            this.type = type; shots = type.shots;
            energy = most = (float)Math.Round(Any(type.energy)); charge = (float)Math.Round(Any(type.charge)); spread = Any(type.spread); speed = Any(type.speed);
            delay = dice.Next(type.delay.least, type.delay.most + 1); recharge = dice.Next(type.recharge.least, type.recharge.most + 1);
            slots = new Projectile[dice.Next(type.slots.least, type.slots.most + 1)];
            for (int i = 0; i < slots.Length; i++) slots[i] = Projectile.Bolt;
        }

        // one step: it gains energy all the time, also when it is not the one in his hands
        public void Step()
        {
            energy = Math.Min(most, energy + charge / 60);
            if (wait > 0) wait--;
            if (reload > 0) reload--;
        }

        // the trigger is down: what goes out, and how many degrees off, is added to `into`. What it has no energy for is passed over
        public bool Fire(List<(Projectile what, float turn)> into, Random dice)
        {
            if (wait > 0 || reload > 0) return false;
            int began = next, first = into.Count; float cone = spread; int after = delay;
            for (; next < slots.Length && into.Count - first < shots; next++)
            {
                var p = slots[next];
                if (p == null || p.energy > energy) continue;
                energy -= p.energy; cone += p.spread; after += p.delay; into.Add((p, 0));
            }
            bool fired = into.Count > first;
            for (int i = first; i < into.Count; i++) into[i] = (into[i].what, Math.Max(0, cone) * ((float)dice.NextDouble() - .5f));
            if (Array.FindIndex(slots, next, p => p != null) < 0) { next = 0; if (fired || began > 0) reload = recharge; }
            if (fired) wait = Math.Max(1, after);
            return fired;
        }
    }

    public sealed partial class Cells
    {
        // a projectile strikes at (cx, cy), going that way: it breaks off what terrain it can, raggedly, and scatters what is loose. What
        // belongs to objects is up to them
        public void Chip(int cx, int cy, Projectile p, float dx, float dy)
        {
            int r = p.hole;
            for (int y = -r; y <= r; y++)
                for (int x = -r; x <= r; x++)
                {
                    int X = cx + x, Y = cy + y;
                    if (!In(X, Y) || x * x + y * y > r * (r + 1) - (x == 0 && y == 0 ? 0 : 2 * Chance())) continue;
                    int i = Y * W + X; var kind = KindOf(mat[i]);
                    if (held[i] || mat[i] == (byte)Mat.Actor) continue;
                    if (kind == Kind.Static && Material.All[mat[i]].tough <= p.digs) Set(X, Y, Material.All[mat[i]].loosens != Mat.Air && Chance() < .3f ? Material.All[mat[i]].loosens : Mat.Air);
                    else if (kind == Kind.Powder || kind == Kind.Liquid) Throw(X, Y, x - 2 * dx, y - 2 * dy, .5f + .9f * Chance());
                }
        }
    }
}
