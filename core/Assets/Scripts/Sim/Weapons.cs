using System;
using System.Collections.Generic;

namespace Core
{
    // What goes in the slots of a weapon: a projectile, or a module that changes the shot it is in. Both take energy, and add to the
    // wait between shots, to the recharge and to the cone. The weapon only gives the pace. Speeds in cells a step, times in steps
    public abstract class Part
    {
        public string name, about;
        public float energy;                // what it takes from the weapon; less than nothing, it gives it
        public int delay, recharge;         // what it adds to the wait until the next shot, and to the recharge; less than nothing, it shortens them
        public float spread;                // and to the cone, in degrees
        public uint colour;

        static Part[] all;                  // (made when asked for: the two kinds are not there yet while this one is being set up)
        public static Part[] All
        {
            get
            {
                if (all != null) return all;
                all = new Part[Projectile.All.Length + Module.All.Length];
                Projectile.All.CopyTo(all, 0); Module.All.CopyTo(all, Projectile.All.Length);
                return all;
            }
        }
    }

    // What the modules of a shot come to, together: what is said here is done to every projectile in it
    public class Boost : Part
    {
        public float speed = 1;             // what it multiplies their speed by
        public float harm, splash, falls;   // what it adds to their harm, to that round where they go off, and to how much they fall
        public int bounces, life, wide;     // to the times they bounce, to how long they fly, and to the radius they break
        public bool pierces;                // they go through what lives
        public float homes, steady = 1, sees;    // they turn towards what lives and is no nearer to them than `sees`: see Shots
        public Mat trails;                  // they leave this behind

        protected void Add(Boost b)
        {
            speed = Math.Min(20, speed * b.speed); harm += b.harm; splash += b.splash; falls += b.falls; bounces += b.bounces; life += b.life; wide += b.wide;
            pierces |= b.pierces; if (b.homes > homes) (homes, steady) = (b.homes, b.steady); sees = Math.Max(sees, b.sees); if (b.trails != Mat.Air) trails = b.trails;
        }
    }

    // The numbers are Noita's, of the one named on each row. In its files a harm of 1 is 25 points
    public sealed class Module : Boost
    {
        public int draws = 1;               // how many slots it takes after it: more than one is a multiple shot

        public static readonly Module
            Faster = new Module { name = "Acelerador", about = "Más rápido y más lejos", energy = 3, speed = 2.5f, colour = 0x6fe08a },                                             // Speed Up
            Slower = new Module { name = "Freno", about = "Más lento y más cerca", energy = 3, speed = .4f, delay = -4, colour = 0xe07fd0 },                                         // ours: just the opposite
            Homing = new Module { name = "Teledirigido", about = "Persigue al objetivo más cercano, hasta 150 celdas", energy = 70, homes = 130, steady = .86f, sees = 150, colour = 0xf4f6ff },      // Homing
            Magnet = new Module { name = "Teledirigido corto", about = "Se tuerce de golpe hacia el objetivo, a menos de 60 celdas", energy = 40, homes = 480, steady = .83f, sees = 60, colour = 0xb8c4e8 },      // Short-range Homing
            Pierce = new Module { name = "Perforante", about = "Atraviesa lo que tiene vida en vez de gastarse", energy = 140, harm = -15, pierces = true, colour = 0xff5d5d },      // Piercing Shot
            Bounce = new Module { name = "Rebotador", about = "Rebota 10 veces más", energy = 0, bounces = 10, colour = 0xffd23c },                                                  // Bounce
            Harder = new Module { name = "Más daño", about = "Cada proyectil pega más", energy = 5, harm = 10, delay = 5, colour = 0xff9a4a },                                       // Damage Plus
            Heavy = new Module { name = "Disparo pesado", about = "Mucho más daño, mucho más lento", energy = 7, harm = 43.75f, speed = .3f, delay = 10, colour = 0xc9a27a },        // Heavy Shot
            Quick = new Module { name = "Recarga rápida", about = "Dispara y recarga antes", energy = 12, delay = -10, recharge = -20, colour = 0x7fd8ff },                          // Reduce recharge time
            Focus = new Module { name = "Puntería", about = "Cierra la dispersión", energy = 1, spread = -60, colour = 0x9fe8c8 },                                                   // Reduce spread
            Longer = new Module { name = "Más duración", about = "Vuela 1,25 s más", energy = 40, life = 75, delay = 13, colour = 0xd6c6ff },                                        // Increase lifetime
            Bursting = new Module { name = "Carga explosiva", about = "Estalla con 15 celdas más de radio", energy = 30, wide = 15, splash = 5, speed = .75f, delay = 40, colour = 0xff7a3c },      // Explosive projectile
            Giver = new Module { name = "Batería extra", about = "Devuelve energía al arma en vez de gastarla", energy = -30, delay = 10, colour = 0x4ea0ff },                       // Add mana
            Burning = new Module { name = "Estela de fuego", about = "Deja fuego por donde pasa", energy = 5, trails = Mat.Fire, colour = 0xff8a2a },                                // Fire trail
            Dripping = new Module { name = "Estela de ácido", about = "Deja ácido por donde pasa", energy = 15, trails = Mat.Acid, colour = 0x9dff2a },                              // Acid trail
            Two = new Module { name = "Doble", about = "Dispara juntas las 2 ranuras que siguen", energy = 0, draws = 2, colour = 0xffffff },                                        // Double spell
            Three = new Module { name = "Triple", about = "Dispara juntas las 3 ranuras que siguen", energy = 2, draws = 3, colour = 0xffffff },                                     // Triple spell
            Four = new Module { name = "Cuádruple", about = "Dispara juntas las 4 ranuras que siguen", energy = 5, draws = 4, colour = 0xffffff };                                   // Quadruple spell

        public new static readonly Module[] All = { Faster, Slower, Homing, Magnet, Pierce, Bounce, Harder, Heavy, Quick, Focus, Longer, Bursting, Giver, Burning, Dripping, Two, Three, Four };
    }

    public sealed class Projectile : Part
    {
        public float slowest, fastest;
        public int life, more;              // how long it flies: so much, give or take
        public float falls, drag;           // what it gains downwards, and the share of its speed it loses, each step (less than nothing: it gains it)
        public float harm;                  // to what has a life; `fades`: in proportion to the speed it has left
        public bool fades;
        public int hole, digs;              // the radius of what it breaks off, and the toughest it can (see Material.tough)
        public float splash;                // the harm to what is within that radius but was not struck
        public float blow, shoves;          // how hard it strikes what is brittle, in m/s (see Material.snaps), and pushes an object
        public int bounces; public float keeps;      // times it comes back off what it strikes, and the share of its speed it keeps
        public int count = 1;               // how many leave at once
        public int triggers, timer;         // the slots it carries with it, and lets go where it strikes; or, with a timer, after so many steps
        public float cuts;                  // a laser: it is there at once, and wipes out a clean strip this far to each side of it. What lives it goes through, and hurts; only what is too tough stops it
        public int eats;                    // it goes through everything, and leaves nothing within this radius
        public int blast;                   // it goes off as a barrel does, with this radius: see Blast
        public bool waits;                  // it lies where it stops until its time comes
        public Mat frees;                   // the energy it lets go where it goes off...
        public Mat spills; public int amount;    // ...and the matter
        public bool pierces; public float homes, steady = 1, sees, turns; public Mat trails;      // as in Boost; `turns`: only so many radians a step, at the speed it has

        public enum Look { Streak, Ball, Solid, Saw, Hole, Beam, Bolt }
        public Look look;
        public int size = 1;                // the radius of its head, to draw it

        // changed by the modules of its shot. (Its speed is told apart, as what it has when it leaves)
        public Projectile With(Boost b)
        {
            if (b.harm == 0 && b.splash == 0 && b.falls == 0 && b.bounces == 0 && b.life == 0 && b.wide == 0 && !b.pierces && b.homes == 0 && b.trails == Mat.Air) return this;
            var p = (Projectile)MemberwiseClone();
            p.harm = harm > 0 ? Math.Max(1, harm + b.harm) : Math.Max(0, b.harm); p.splash += b.splash; p.falls += b.falls; p.life += b.life; p.pierces |= b.pierces;
            if (b.bounces > 0) { p.bounces += b.bounces; if (p.keeps == 0) p.keeps = .8f; }
            if (b.wide > 0) { if (blast > 0) p.blast = Math.Min(Cells.Largest, blast + b.wide); else { p.hole += b.wide; p.digs = Math.Max(digs, 8); } }
            if (b.homes > 0) (p.homes, p.steady, p.sees, p.turns) = (b.homes, b.steady, b.sees, 0);
            if (b.trails != Mat.Air) p.trails = b.trails;
            return p;
        }

        const float S = 1 / 60f, G = 1 / 3600f;      // from Noita's units, which are by the second
        // Of our own, in all: they dig wood but not rock unless it is said (there both stand the same), and thin glass cracks
        static Projectile Spark(string name, string about, float energy) => new Projectile
            { name = name, about = about, energy = energy, delay = 3, slowest = 750 * S, fastest = 850 * S, life = 40, more = 7, falls = 200 * G, drag = 1.7f * S, harm = 3, hole = 2, digs = 8, blow = 7.2f, shoves = 9, colour = 0xff6a3c };

        public static readonly Projectile
            Bolt = Named(Spark("Perno de energía", "Rápido y barato", 5), p => p.spread = -1),                                                       // Spark bolt
            Trigger = Named(Spark("Perno con gatillo", "Donde pega, dispara la ranura que sigue", 10), p => { p.triggers = 1; p.colour = 0xff4f8a; }),      // Spark bolt with trigger
            Timed = Named(Spark("Perno con temporizador", "Dispara la ranura que sigue en pleno vuelo", 10), p => { p.triggers = 1; p.timer = 10; p.colour = 0xff9ad0; }),      // Spark bolt with timer
            // Bouncing burst
            Ball = new Projectile { name = "Rebote", about = "Rebota hasta 10 veces. No rompe nada", energy = 5, delay = -2, spread = -1, slowest = 650 * S, fastest = 750 * S, life = 750, more = 7, falls = 250 * G, drag = .6f * S,
                harm = 3, fades = true, shoves = 4, bounces = 10, keeps = .9f, colour = 0xffd23c },
            // Energy sphere
            Sphere = new Projectile { name = "Esfera de energía", about = "En arco; rebota 5 veces y al final muerde", energy = 20, delay = 10, slowest = 400 * S, fastest = 500 * S, life = 750, more = 7, falls = 250 * G, drag = .6f * S,
                harm = 10, fades = true, shoves = 14, bounces = 5, keeps = .5f, hole = 2, digs = 8, blow = 7.2f, look = Look.Ball, size = 2, colour = 0x3fc8ff },
            // Energy orb
            Orb = new Projectile { name = "Orbe de energía", about = "Lento y potente: estalla al chocar o al apagarse", energy = 30, delay = 6, spread = 3.6f, slowest = 180 * S, fastest = 240 * S, life = 50, more = 7, drag = 1 * S,
                harm = 11.25f, splash = 4.5f, hole = 15, digs = 8, blow = 9, shoves = 40, look = Look.Ball, size = 3, colour = 0x6a86ff },
            // Magic bolt
            Heavy = new Projectile { name = "Perno pesado", about = "Pega fuerte y muerde grande", energy = 30, delay = 7, spread = 5, slowest = 600 * S, fastest = 750 * S, life = 30, more = 7, falls = 200 * G, drag = .3f * S,
                harm = 12.75f, splash = 3, hole = 6, digs = 8, blow = 9, shoves = 30, look = Look.Ball, size = 2, colour = 0xff3f6a },
            // Disc projectile
            Saw = new Projectile { name = "Disco sierra", about = "Corta fuerte y rebota 2 veces", energy = 20, delay = 10, spread = 2, slowest = 350 * S, fastest = 450 * S, life = 750, more = 7, falls = 250 * G, drag = .6f * S,
                harm = 20, fades = true, shoves = 15, bounces = 2, keeps = .5f, look = Look.Saw, size = 4, colour = 0xc9d6e2 },
            // Buckshot
            Pellets = new Projectile { name = "Perdigones", about = "Tres a la vez, abiertos", energy = 25, delay = 8, spread = 14, slowest = 500 * S, fastest = 600 * S, life = 120, more = 7, falls = 100 * G, drag = 1 * S, count = 3,
                harm = 4.6f, hole = 3, digs = 8, blow = 7.2f, shoves = 12, colour = 0xffe08a },
            // Digging bolt
            Digger = new Projectile { name = "Excavador", about = "Rompe roca, pegado al arma. No gasta energía", energy = 0, delay = 1, recharge = -10, life = 2, harm = 0, splash = 7.5f, hole = 6, digs = 10, blow = 9, shoves = 6, colour = 0xe8c070 },
            // Digging blast
            Blaster = new Projectile { name = "Excavador ancho", about = "Como el excavador, pero abre más. No gasta energía", energy = 0, delay = 1, recharge = -10, life = 2, harm = 0, splash = 2.5f, hole = 9, digs = 10, blow = 9, shoves = 10, colour = 0xffa04a },
            // Luminous drill
            Drill = new Projectile { name = "Taladro luminoso", about = "Láser corto: corta en limpio casi todo, y atraviesa lo que tiene vida", energy = 10, delay = -35, recharge = -10, slowest = 1400 * S, fastest = 1400 * S, life = 2, harm = 10, cuts = 1.6f, digs = 14,
                look = Look.Beam, colour = 0xfff08a },
            // Firebolt
            Fire = new Projectile { name = "Bola de fuego", about = "Rebota y estalla en llamas", energy = 50, delay = 30, slowest = 250 * S, fastest = 280 * S, life = 500, more = 7, falls = 300 * G, bounces = 4, keeps = .5f,
                harm = 32, splash = 20, hole = 7, digs = 8, blow = 9, shoves = 25, frees = Mat.Fire, trails = Mat.Fire, look = Look.Ball, size = 3, colour = 0xff7a1a },
            // Magic missile
            Rocket = new Projectile { name = "Misil", about = "Arranca lento, acelera y busca al objetivo", energy = 70, delay = 60, slowest = 80 * S, fastest = 80 * S, life = 100, more = 7, drag = -2 * S, sees = 200, turns = .03f,
                harm = 137, splash = 60, hole = 12, digs = 10, blow = 12, shoves = 60, frees = Mat.Fire, trails = Mat.Smoke, look = Look.Solid, size = 2, colour = 0xd8dde8 },
            // Dynamite
            Dynamite = new Projectile { name = "Dinamita", about = "Explota en menos de un segundo", energy = 50, delay = 50, spread = 6, slowest = 230 * S, fastest = 250 * S, life = 50, falls = 350 * G, bounces = 99, keeps = .4f, blast = 28, waits = true,
                shoves = 5, look = Look.Solid, size = 2, colour = 0xd8402c },
            // Bomb
            Bomb = new Projectile { name = "Bomba", about = "Espera 3 segundos y destroza todo. A vos también", energy = 25, delay = 100, slowest = 150 * S, fastest = 160 * S, life = 180, falls = 350 * G, bounces = 99, keeps = .35f, blast = 60, waits = true,
                shoves = 10, look = Look.Solid, size = 4, colour = 0x4a4e5c },
            // Acid ball
            Acid = new Projectile { name = "Bola de ácido", about = "Revienta en un charco que se come el terreno", energy = 20, delay = 10, slowest = 90 * S, fastest = 108 * S, life = 330, falls = 10 * G,
                harm = 6, splash = 3, hole = 4, digs = 8, shoves = 10, spills = Mat.Acid, amount = 90, look = Look.Ball, size = 4, colour = 0x8fee0a },
            // Iceball
            Ice = new Projectile { name = "Bola de hielo", about = "Congela líquidos donde estalla", energy = 90, delay = 80, spread = 8, slowest = 160 * S, fastest = 170 * S, life = 80, falls = 100 * G,
                harm = 12, splash = 25, hole = 8, digs = -1, blow = 9, shoves = 15, frees = Mat.Frost, look = Look.Ball, size = 3, colour = 0xa8f0ff },
            // Lightning bolt
            Lightning = new Projectile { name = "Rayo", about = "Instantáneo; electrifica donde cae", energy = 70, delay = 50, slowest = 90, fastest = 90, life = 3, harm = 25, splash = 25, hole = 5, digs = 8, blow = 12, shoves = 20, frees = Mat.Spark,
                look = Look.Bolt, colour = 0x9fd8ff },
            // Black hole
            Void = new Projectile { name = "Agujero negro", about = "Se traga todo a su paso y arrastra los objetos", energy = 180, delay = 80, slowest = 40 * S, fastest = 40 * S, life = 120, more = 7, drag = -.2f * S, eats = 12, look = Look.Hole, size = 12, colour = 0x8a4cff };

        static Projectile Named(Projectile p, Action<Projectile> change) { change(p); return p; }
        public new static readonly Projectile[] All = { Bolt, Trigger, Timed, Ball, Sphere, Orb, Heavy, Saw, Pellets, Digger, Blaster, Drill, Fire, Rocket, Dynamite, Bomb, Acid, Ice, Lightning, Void };
    }

    // one projectile on its way out: how many degrees off the aim, how many times as fast as it would go, and what it carries to let go later
    public sealed class Thrown { public Projectile what; public float turn, speed; public List<Thrown> then; }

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

        // what is drawn for one shot shares this
        sealed class Shot : Boost { public int after; public readonly List<(Projectile what, List<Thrown> then)> list = new List<(Projectile, List<Thrown>)>(); public void Take(Part p) { spread += p.spread; after += p.delay; if (p is Boost b) Add(b); } }

        // The trigger is down: what goes out is added to `into`. As in Noita, all that is drawn for a shot shares one state. A projectile
        // joins it; a module changes it and draws what comes next, which does not count among the weapon's shots. So it changes every projectile of its shot.
        // One with a trigger draws another shot, with a state of its own, and carries it. What there is no energy for is passed over, and what a module has taken by
        // then is lost. A module past which there is nothing goes round to the first of the slots, and then the weapon recharges
        public bool Fire(List<Thrown> into, Random dice)
        {
            if (wait > 0 || reload > 0) return false;
            var deck = new List<int>(); var gone = new List<int>(); var hand = 0;
            for (int i = 0; i < slots.Length; i++) if (slots[i] != null) (i < next ? gone : deck).Add(i);
            if (deck.Count + gone.Count == 0) return false;
            bool ended = false, round = false;

            bool Draw(Shot shot, bool goesRound)
            {
                if (deck.Count == 0)
                {
                    if (!goesRound) { ended = true; return true; }
                    gone.Sort(); deck.AddRange(gone); gone.Clear(); round = true;
                    if (deck.Count == 0) return true;
                }
                int i = deck[0]; deck.RemoveAt(0); var part = slots[i];
                if (part.energy > energy) { gone.Add(i); return false; }
                energy = Math.Min(Math.Max(most, energy), energy - part.energy); hand++;
                shot.Take(part); extra += part.recharge;
                if (part is Module m) DrawMany(shot, m.draws, true);
                else
                {
                    var p = (Projectile)part; List<Thrown> then = null;
                    if (p.triggers > 0) { var carried = new Shot(); DrawMany(carried, p.triggers, true); Leave(carried, then = new List<Thrown>()); }
                    shot.list.Add((p, then));
                }
                return true;
            }
            void DrawMany(Shot shot, int many, bool goesRound)
            {
                for (int k = 0; k < many && !ended; k++)
                    if (!Draw(shot, goesRound)) while (deck.Count > 0 && !Draw(shot, goesRound)) { }
            }
            void Leave(Shot shot, List<Thrown> to)
            {
                int all = 0; foreach (var (what, _) in shot.list) all += what.count;
                float cone = Math.Max(all > 1 ? 1 + all : 0, shot.spread);      // (several together always open a little, or they would look like one)
                foreach (var (what, then) in shot.list)
                    for (int k = 0; k < what.count; k++) to.Add(new Thrown { what = what.With(shot), then = then, speed = shot.speed, turn = cone * ((float)dice.NextDouble() - .5f) });
            }

            var main = new Shot { spread = spread, after = delay }; int before = into.Count;
            DrawMany(main, shots, false); Leave(main, into);
            if (hand > 0) wait = Math.Max(1, main.after);
            if (deck.Count == 0 || round) { next = 0; reload = Math.Max(0, recharge + extra); extra = 0; } else next = deck[0];
            return into.Count > before;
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

        // the energy a projectile lets go where it goes off: it takes to what it reaches, and some of it is left in the air
        public void Release(int cx, int cy, int r, Mat energy, int digs)
        {
            for (int y = -r; y <= r; y++)
                for (int x = -r; x <= r; x++)
                {
                    int X = cx + x, Y = cy + y;
                    if (x * x + y * y > r * (r + 1) || !In(X, Y) || !Reaches(cx, cy, X, Y, digs)) continue;
                    if (Open(X, Y)) { if (Chance() < .3f) Set(X, Y, energy); }
                    else if (energy == Mat.Fire) Ignite(X, Y); else if (energy == Mat.Frost) Chill(X, Y); else if (energy == Mat.Spark) Electrify(X, Y);
                }
        }

        // so many cells of something come out there, making room for themselves
        public void Spill(int cx, int cy, Mat m, int amount)
        {
            for (int k = 0; k < amount; k++)
            {
                double angle = 2 * Math.PI * Chance(), far = 5 * Math.Sqrt(Chance()); int x = cx + (int)Math.Round(Math.Cos(angle) * far), y = cy + (int)Math.Round(Math.Sin(angle) * far);
                Spout(x, y, m, (float)Math.Cos(angle) * .7f * Chance(), (float)Math.Sin(angle) * .7f * Chance() + .3f);
            }
        }

        // a laser goes by: nothing is left between the two points and so far to each side, but what is too tough and what lives. No dust, no
        // splinters, and nothing is thrown. What belongs to objects is up to them
        public void Slice(float ax, float ay, float bx, float by, float wide, int digs)
        {
            float dx = bx - ax, dy = by - ay, far = (float)Math.Sqrt(dx * dx + dy * dy); int r = (int)Math.Ceiling(wide) + 1;
            for (int k = 0; k <= (int)far + 1; k++)
            {
                float t = Math.Min(1, k / Math.Max(1, far)); int cx = (int)Math.Floor(ax + dx * t), cy = (int)Math.Floor(ay + dy * t);
                for (int y = cy - r; y <= cy + r; y++)
                    for (int x = cx - r; x <= cx + r; x++)
                    {
                        if (!In(x, y)) continue;
                        int i = y * W + x;
                        if (mat[i] == (byte)Mat.Air || held[i] || mat[i] == (byte)Mat.Actor || Material.All[mat[i]].tough > digs || Away(x + .5f, y + .5f, ax, ay, bx, by) > wide) continue;
                        Set(x, y, Mat.Air);
                    }
            }
        }
        // how far a point is from a line that goes from one place to another. Past its ends, it is out of it: they are cut square
        public static float Away(float x, float y, float ax, float ay, float bx, float by)
        {
            float dx = bx - ax, dy = by - ay, far = Math.Max(.001f, (float)Math.Sqrt(dx * dx + dy * dy)), along = ((x - ax) * dx + (y - ay) * dy) / far;
            return along < -.5f || along > far + 1 ? float.MaxValue : Math.Abs((x - ax) * dy - (y - ay) * dx) / far;
        }

        // nothing is left within the radius: neither the hardest. What belongs to objects is up to them
        public void Devour(int cx, int cy, int r)
        {
            for (int y = -r; y <= r; y++)
                for (int x = -r; x <= r; x++)
                {
                    int X = cx + x, Y = cy + y; if (x * x + y * y > r * (r + 1) || !In(X, Y)) continue;
                    int i = Y * W + X; if (mat[i] != 0 && !held[i] && mat[i] != (byte)Mat.Actor) Set(X, Y, Mat.Air);
                }
        }
    }
}
