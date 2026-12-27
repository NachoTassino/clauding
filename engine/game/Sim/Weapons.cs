using System;
using System.Collections.Generic;
using System.Linq;

namespace Core
{
    // What goes in the slots of a weapon: a projectile, or a module that changes the shot it is in. Both take energy, and add to the
    // wait between shots, to the recharge and to the cone. The weapon only gives the pace. Speeds in cells a step, times in steps
    // The kinds are Noita's eight. The first three go out of the weapon; the others change what goes out, or how. Which module has
    // anything to do with which projectile is not told by the kind but by what each is like: see Trait
    public enum Sort { Projectile, Static, Matter, Modifier, Multiple, Utility, Other, Passive }

    // What a projectile is like, worked out from its row: a module only does something to one that has what it changes. (In Noita a laser
    // can be guided; not here)
    [Flags] public enum Trait { None = 0, Flies = 1, Steers = 2, Stops = 4, Strikes = 8, Spent = 16, Opens = 32 }

    public abstract class Part
    {
        public Sort sort;
        public static readonly (string name, string about, uint colour)[] Sorts =
        {
            ("PROYECTILES", "salen volando", 0x2a2a34), ("ESTÁTICOS", "aparecen en la punta del arma", 0x3a2a1c), ("MATERIA", "sueltan material", 0x173a32),
            ("MODIFICADORES", "cambian a los proyectiles de su disparo", 0x1c2f56), ("MÚLTIPLES", "varias ranuras juntas", 0x3a3418), ("UTILIDAD", "desde dónde o con qué se dispara", 0x3c1f48), ("OTROS", "cambian la ranura que sigue", 0x4a2230), ("PASIVOS", "actúan sin disparar", 0x24401e),
        };
        // how each trait is said: of a projectile, and of what a module needs
        public static readonly (Trait trait, string says, string needs)[] Traits =
        {
            (Trait.Flies, "vuela", "los que vuelan"), (Trait.Steers, "se puede guiar", "los que se pueden guiar"), (Trait.Stops, "choca", "los que chocan"),
            (Trait.Strikes, "golpea", "los que golpean"), (Trait.Spent, "se gasta al golpear", "los que se gastan al golpear"), (Trait.Opens, "rompe", "los que rompen"),
        };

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
                all = all.OrderBy(p => p.sort).ToArray();
                return all;
            }
        }
    }

    // What the modules of a shot come to, together: what is said here is done to every projectile in it
    public class Boost : Part
    {
        public float speed = 1;             // what it multiplies their speed by
        public int harm, splash;            // what it adds to their harm, and to that round where they go off
        public int bounces, life, wide;     // to the times they bounce, to how long they fly, and to the radius they break
        public bool pierces;                // they go through what lives
        public float homes, steady = 1, sees;    // they turn towards what lives and is no nearer to them than `sees`: see Shots
        public Mat trails;                  // they leave this behind

        public void Add(Boost b)
        {
            speed = Math.Min(20, speed * b.speed); harm += b.harm; splash += b.splash; bounces += b.bounces; life += b.life; wide += b.wide;
            pierces |= b.pierces; if (b.homes > homes) (homes, steady) = (b.homes, b.steady); sees = Math.Max(sees, b.sees); if (b.trails != Mat.Air) trails = b.trails;
        }
    }

    // The numbers are Noita's, of the one named on each row. In its files a harm of 1 is 25 points: whole ones here, rounded up
    public enum Adds { Nothing, Trigger, Timer, Last }
    public sealed class Module : Boost
    {
        public Module() { sort = Sort.Modifier; }
        public int draws = 1;               // how many slots it takes after it: more than one is a multiple shot
        public float fan;                   // degrees to each side over which the shot opens, evenly; 180: all round
        public int blood;                   // the life it takes from him
        public Adds adds;                   // the next projectile gets a trigger, and lets go what comes after it
        public int copies = 1;              // the next slot is fired so many times
        public bool twice, again;           // all that has gone out in this shot goes out once more; it goes back to the first slot, with no recharge

        // what a projectile must be like for this to do something to it. A module that does nothing to one does it no harm either
        public Trait Needs => pierces ? Trait.Spent : (speed != 1 || life != 0 || trails != Mat.Air ? Trait.Flies : 0) | (homes > 0 ? Trait.Steers : 0) | (bounces != 0 ? Trait.Stops : 0) | (harm != 0 ? Trait.Strikes : 0) | (wide != 0 ? Trait.Opens : 0);
        public bool Helps(Projectile p) => Needs == 0 || (Needs & p.Traits) != 0;

        public static readonly Module
            Faster = new Module { name = "Acelerador", about = "Más rápido y más lejos", energy = 3, speed = 2.5f, colour = 0x6fe08a },                                             // Speed Up
            Slower = new Module { name = "Freno", about = "Más lento y más cerca", energy = 3, speed = .4f, delay = -4, colour = 0xe07fd0 },                                         // ours: just the opposite
            Homing = new Module { name = "Teledirigido", about = "Persigue al objetivo más cercano, hasta 150 celdas", energy = 70, homes = 130, steady = .86f, sees = 150, colour = 0xf4f6ff },      // Homing
            Magnet = new Module { name = "Teledirigido corto", about = "Se tuerce de golpe hacia el objetivo, a menos de 60 celdas", energy = 40, homes = 480, steady = .83f, sees = 60, colour = 0xb8c4e8 },      // Short-range Homing
            Pierce = new Module { name = "Perforante", about = "Atraviesa lo que tiene vida en vez de gastarse", energy = 140, harm = -15, pierces = true, colour = 0xff5d5d },      // Piercing Shot
            Bounce = new Module { name = "Rebotador", about = "Rebota 10 veces más", energy = 0, bounces = 10, colour = 0xffd23c },                                                  // Bounce
            Harder = new Module { name = "Más daño", about = "Cada proyectil pega más", energy = 5, harm = 10, delay = 5, colour = 0xff9a4a },                                       // Damage Plus
            Heavy = new Module { name = "Disparo pesado", about = "Mucho más daño, mucho más lento", energy = 7, harm = 44, speed = .3f, delay = 10, colour = 0xc9a27a },        // Heavy Shot
            Quick = new Module { name = "Recarga rápida", about = "Dispara y recarga antes", energy = 12, delay = -10, recharge = -20, colour = 0x7fd8ff },                          // Reduce recharge time
            Focus = new Module { name = "Puntería", about = "Cierra la dispersión", energy = 1, spread = -60, colour = 0x9fe8c8 },                                                   // Reduce spread
            Longer = new Module { name = "Más duración", about = "Vuela 1,25 s más", energy = 40, life = 75, delay = 13, colour = 0xd6c6ff },                                        // Increase lifetime
            Bursting = new Module { name = "Carga explosiva", about = "Estalla con 15 celdas más de radio", energy = 30, wide = 15, splash = 5, speed = .75f, delay = 40, colour = 0xff7a3c },      // Explosive projectile
            Giver = new Module { name = "Batería extra", about = "Devuelve energía al arma en vez de gastarla", energy = -30, delay = 10, colour = 0x4ea0ff },                       // Add mana
            Burning = new Module { name = "Estela de fuego", about = "Deja fuego por donde pasa", energy = 5, trails = Mat.Fire, colour = 0xff8a2a },                                // Fire trail
            Dripping = new Module { name = "Estela de ácido", about = "Deja ácido por donde pasa", energy = 15, trails = Mat.Acid, colour = 0x9dff2a },                              // Acid trail
            Two = new Module { sort = Sort.Multiple, name = "Doble", about = "Dispara juntas las 2 ranuras que siguen", energy = 0, draws = 2, colour = 0xffffff },                                        // Double spell
            Three = new Module { sort = Sort.Multiple, name = "Triple", about = "Dispara juntas las 3 ranuras que siguen", energy = 2, draws = 3, colour = 0xffffff },                                     // Triple spell
            Four = new Module { sort = Sort.Multiple, name = "Cuádruple", about = "Dispara juntas las 4 ranuras que siguen", energy = 5, draws = 4, colour = 0xffffff },      // Quadruple spell
            Eight = new Module { sort = Sort.Multiple, name = "Ráfaga de ocho", about = "Dispara juntas las 8 ranuras que siguen", energy = 30, draws = 8, colour = 0xffffff },      // Octuple spell
            Both = new Module { sort = Sort.Multiple, name = "Adelante y atrás", about = "Las 2 ranuras que siguen: una adelante y otra atrás", energy = 0, draws = 2, fan = 180, spread = -5, colour = 0xffffff },      // Formation: behind your back
            Trident = new Module { sort = Sort.Multiple, name = "Tridente", about = "Las 3 ranuras que siguen, en tridente", energy = 3, draws = 3, fan = 20, spread = -5, colour = 0xffffff },      // Formation: trifurcated
            Hexagon = new Module { sort = Sort.Multiple, name = "Hexágono", about = "Las 6 ranuras que siguen, una para cada lado", energy = 6, draws = 6, fan = 180, spread = -15, colour = 0xffffff },      // Formation: hexagon

            BloodMagic = new Module { sort = Sort.Utility, name = "Magia de sangre", about = "Devuelve mucha energía a cambio de 4 de vida. Nunca mata", energy = -100, delay = -20, recharge = -20, blood = 4, colour = 0xe0304a },      // Blood magic
            Again = new Module { sort = Sort.Utility, name = "Reinicio", about = "Vuelve a la primera ranura sin recargar", energy = 20, recharge = -25, draws = 0, again = true, colour = 0x7fd8ff },      // Wand refresh

            AddTrigger = new Module { sort = Sort.Other, name = "Agregar gatillo", about = "El proyectil que sigue dispara, donde pega, lo que viene después", energy = 10, adds = Adds.Trigger, colour = 0xff4f8a },      // Add trigger
            AddTimer = new Module { sort = Sort.Other, name = "Agregar temporizador", about = "El proyectil que sigue dispara, al tercio de segundo, lo que viene después", energy = 20, adds = Adds.Timer, colour = 0xffffff },      // Add timer
            AddLast = new Module { sort = Sort.Other, name = "Agregar gatillo final", about = "El proyectil que sigue dispara, al terminarse, lo que viene después", energy = 20, adds = Adds.Last, colour = 0xb48cff },      // Add expiration trigger
            Twice = new Module { sort = Sort.Other, name = "Duplicar", about = "Repite gratis todo lo que ya salió en este disparo", energy = 250, delay = 20, recharge = 20, twice = true, colour = 0xffd23c },      // Spell duplication
            Halves = new Module { sort = Sort.Other, name = "Dividir en dos", about = "Dispara 2 veces la ranura que sigue, más débil", energy = 35, delay = 20, harm = -5, wide = -5, fan = 5, copies = 2, colour = 0x9fe8c8 },      // Divide by 2
            Quarters = new Module { sort = Sort.Other, name = "Dividir en cuatro", about = "Dispara 4 veces la ranura que sigue, mucho más débil", energy = 70, delay = 50, harm = -15, wide = -20, fan = 5, copies = 4, colour = 0x9fe8c8 },      // Divide by 4

            // They do what they do while the weapon is in his hands, from any slot: see Passives
            Torch = new Module { sort = Sort.Passive, name = "Antorcha", about = "Ilumina, y prende lo que toca la punta del arma", colour = 0xffa526 },      // Torch
            SparkTorch = new Module { sort = Sort.Passive, name = "Antorcha eléctrica", about = "Ilumina, y electrifica lo que toca la punta del arma", colour = 0x9fd8ff },      // Electric torch
            Shield = new Module { sort = Sort.Passive, name = "Escudo de energía", about = "Frena explosiones y se recarga solo", energy = 10, colour = 0x4ec8ff },      // Projectile energy shield
            FrontShield = new Module { sort = Sort.Passive, name = "Escudo frontal", about = "Sólo del lado al que apuntás, pero se recarga el doble de rápido", energy = 10, colour = 0x6af0d0 },      // Projectile energy sector
            Ghost = new Module { sort = Sort.Passive, name = "Fantasma ayudante", about = "Flota sobre vos y dispara solo al objetivo más cercano, hasta 200 celdas", colour = 0xd8dcff };      // Summon tiny ghost

        public new static readonly Module[] All = { Faster, Slower, Homing, Magnet, Pierce, Bounce, Harder, Heavy, Quick, Focus, Longer, Bursting, Giver, Burning, Dripping, Two, Three, Four, Eight, Both, Trident, Hexagon,
            BloodMagic, Again, AddTrigger, AddTimer, AddLast, Twice, Halves, Quarters, Torch, SparkTorch, Shield, FrontShield, Ghost };
    }

    public sealed class Projectile : Part
    {
        public float slowest, fastest;
        public int life, more;              // how long it flies: so much, give or take
        public float falls, drag;           // what it gains downwards, and the share of its speed it loses, each step (less than nothing: it gains it)
        public int harm;                    // to what has a life; `fades`: in proportion to the speed it has left
        public bool fades;
        public int hole, digs;              // the radius of what it breaks off, and the toughest it can (see Material.tough)
        public int splash;                  // the harm to what is within that radius but was not struck
        public float blow, shoves;          // how hard it strikes what is brittle, in m/s (see Material.snaps), and pushes an object
        public int bounces; public float keeps;      // times it comes back off what it strikes, and the share of its speed it keeps
        public int count = 1;               // how many leave at once
        public int triggers, timer;         // the slots it carries with it, and lets go where it strikes; or, with a timer, after so many steps
        public float cuts;                  // a laser: it is there at once, and wipes out a clean strip this far to each side of it. What lives it goes through, and hurts; only what is too tough stops it
        public int eats;                    // it goes through everything, and leaves nothing within this radius
        public bool gnaws;                  // it breaks off its piece at every bounce, not only at the last
        public int blast;                   // it goes off as a barrel does, with this radius: see Blast
        public bool waits;                  // it lies where it stops until its time comes
        public Mat frees;                   // the energy it lets go where it goes off...
        public Mat spills; public int amount;    // ...and the matter
        public bool pierces; public float homes, steady = 1, sees, turns; public Mat trails;      // as in Boost; `turns`: only so many radians a step, at the speed it has

        public bool last;                   // what it carries goes when it ends, however it ends
        public bool ghost;                  // it is not seen and goes through everything: only to carry
        public float leaps;                 // it goes straight to some of what lives within so far, or stays where it is
        public int field, every;            // it stays there and reaches so far, and does its own every so many steps: frees its energy, sucks or rains
        public Kind sucks;                  // it takes all of that kind of matter in, and lets it go when it ends
        public Mat rains;
        public (int wide, int tall) wall;   // it is a wall of rock, there until it ends
        public bool heaps;                  // what it spills only fills what is empty

        public Act act; public int reach, tough = 10; public float much = 1; public Mat fills;      // what it does to the ground where it goes off, how far, to how tough, with what chance for each cell, and what it fills with: see Acts
        public int band;                    // and also all along its way, so far to each side
        public Projectile bits; public int parts; public float open;      // it comes apart into so many of those, opened so many degrees to each side
        public float back;                  // it comes back: what it gains towards where it left from, each step
        public int hums;                    // it throws sparks as it goes, to so far
        public int feels;                   // lying, it goes off when something that lives comes so near
        public bool sprays;                 // a ray that goes on for as long as the trigger is down
        public enum Ray { Clean, Heat, Liquid, Frost, Arc, Dust } public Ray ray; public int thick = 1;      // of what is there at once: of what it looks made, and how wide

        bool Body => !ghost && leaps == 0 && field == 0 && wall.wide == 0 && !heaps;
        public bool Stays => ghost || leaps > 0 || field > 0 || wall.wide > 0;
        public Trait Traits => (fastest > 0 ? Trait.Flies | (Body ? (cuts == 0 && look != Look.Bolt ? Trait.Steers : 0) | (eats == 0 ? Trait.Stops : 0) : 0) : 0)
            | (Body && eats == 0 ? Trait.Opens | (blast == 0 ? Trait.Strikes | (cuts == 0 ? Trait.Spent : 0) : 0) : 0);

        public enum Look { Streak, Ball, Solid, Saw, Hole, Beam, Bolt, None, Field, Cloud, Drop, Lance, Blob, Shard, Ring, Star, Orbit, Crescent, Canister, Bore, Comet }
        public Look look;
        public int size = 1;                // the radius of its head, to draw it

        const int Widest = 45;              // shortcut: each cell of the hole looks back to its middle, and a wider one takes longer than a step; go out by rays as Burst does if wider ones are wanted

        // changed by the modules of its shot. (Its speed is told apart, as what it has when it leaves)
        public Projectile With(Boost b)
        {
            var t = Traits; bool Has(Trait one) => (t & one) != 0;
            var p = (Projectile)MemberwiseClone();
            // (one that does not fly strikes nothing: its harm is all round it)
            if (Has(Trait.Strikes) && b.harm != 0) if (fastest == 0) p.splash = Math.Max(1, splash + b.harm); else p.harm = harm > 0 ? Math.Max(1, harm + b.harm) : Math.Max(0, b.harm);
            if (Has(Trait.Flies)) { p.life += b.life; if (b.trails != Mat.Air) p.trails = b.trails; }
            if (Has(Trait.Spent)) p.pierces |= b.pierces;
            if (Has(Trait.Stops) && b.bounces > 0) { p.bounces += b.bounces; if (p.keeps == 0) p.keeps = .8f; }
            if (Has(Trait.Opens))
            {
                p.splash += b.splash;
                if (blast > 0) p.blast = Math.Max(5, Math.Min(Cells.Largest, blast + b.wide)); else { p.hole = Math.Max(0, Math.Min(Math.Max(hole, Widest), hole + b.wide)); if (b.wide > 0) p.digs = Math.Max(digs, 8); }
            }
            if (Has(Trait.Steers) && b.homes > 0) (p.homes, p.steady, p.sees, p.turns) = (b.homes, b.steady, b.sees, 0);
            return p;
        }

        // the same, letting go what it carries at another time. What never strikes anything, or ends before its time comes, does it as it ends
        public Projectile With(Adds one) { var p = (Projectile)MemberwiseClone(); p.triggers = 1; p.timer = one == Adds.Timer ? 20 : 0; p.last = one != Adds.Trigger || Stays || eats > 0 || cuts > 0; return p; }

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
                harm = 3, fades = true, shoves = 4, bounces = 10, keeps = .9f, look = Look.Ball, size = 3, colour = 0xffd23c },
            // Energy sphere
            Sphere = new Projectile { name = "Esfera de energía", about = "En arco; rebota 5 veces y al final muerde", energy = 20, delay = 10, slowest = 400 * S, fastest = 500 * S, life = 750, more = 7, falls = 250 * G, drag = .6f * S,
                harm = 10, fades = true, shoves = 14, bounces = 5, keeps = .5f, hole = 2, digs = 8, blow = 7.2f, look = Look.Ball, size = 2, colour = 0x3fc8ff },
            // Energy orb
            Orb = new Projectile { name = "Orbe de energía", about = "Lento y potente: estalla al chocar o al apagarse", energy = 30, delay = 6, spread = 3.6f, slowest = 180 * S, fastest = 240 * S, life = 50, more = 7, drag = 1 * S,
                harm = 12, splash = 5, hole = 15, digs = 8, blow = 9, shoves = 40, look = Look.Ball, size = 8, colour = 0x6a6aff },
            // Magic bolt
            Heavy = new Projectile { name = "Perno pesado", about = "Pega fuerte y muerde grande", energy = 30, delay = 7, spread = 5, slowest = 600 * S, fastest = 750 * S, life = 30, more = 7, falls = 200 * G, drag = .3f * S,
                harm = 13, splash = 3, hole = 6, digs = 8, blow = 9, shoves = 30, look = Look.Lance, size = 3, colour = 0xff3f6a },
            // Disc projectile
            Saw = new Projectile { name = "Disco sierra", about = "Corta fuerte y rebota 2 veces", energy = 20, delay = 10, spread = 2, slowest = 350 * S, fastest = 450 * S, life = 750, more = 7, falls = 250 * G, drag = .6f * S,
                harm = 20, fades = true, shoves = 15, bounces = 2, keeps = .5f, look = Look.Saw, size = 4, colour = 0xc9d6e2 },
            // Buckshot
            Pellets = new Projectile { name = "Perdigones", about = "Tres a la vez, abiertos", energy = 25, delay = 8, spread = 14, slowest = 500 * S, fastest = 600 * S, life = 120, more = 7, falls = 100 * G, drag = 1 * S, count = 3,
                harm = 5, hole = 3, digs = 8, blow = 7.2f, shoves = 12, look = Look.Lance, size = 1, colour = 0xffc860 },
            // Digging bolt
            Digger = new Projectile { name = "Excavador", about = "Rompe roca, pegado al arma. No gasta energía", energy = 0, delay = 1, recharge = -10, life = 2, harm = 0, splash = 8, hole = 6, digs = 10, blow = 9, shoves = 6, colour = 0xe8c070 },
            // Digging blast
            Blaster = new Projectile { name = "Excavador ancho", about = "Como el excavador, pero abre más. No gasta energía", energy = 0, delay = 1, recharge = -10, life = 2, harm = 0, splash = 3, hole = 9, digs = 10, blow = 9, shoves = 10, colour = 0xffa04a },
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
                harm = 6, splash = 3, hole = 4, digs = 8, shoves = 10, spills = Mat.Acid, amount = 90, look = Look.Blob, size = 4, colour = 0x8fee0a },
            // Iceball
            Ice = new Projectile { name = "Bola de hielo", about = "Congela líquidos donde estalla", energy = 90, delay = 80, spread = 8, slowest = 160 * S, fastest = 170 * S, life = 80, falls = 100 * G,
                harm = 12, splash = 25, hole = 8, digs = -1, blow = 9, shoves = 15, frees = Mat.Frost, look = Look.Shard, size = 5, colour = 0xa8f0ff },
            // Lightning bolt
            Lightning = new Projectile { name = "Rayo", about = "Instantáneo; electrifica donde cae", energy = 70, delay = 50, slowest = 90, fastest = 90, life = 3, harm = 25, splash = 25, hole = 5, digs = 8, blow = 12, shoves = 20, frees = Mat.Spark,
                look = Look.Bolt, colour = 0x9fd8ff },
            // Black hole
            Void = new Projectile { name = "Agujero negro", about = "Se traga todo a su paso y arrastra los objetos", energy = 180, delay = 80, slowest = 40 * S, fastest = 40 * S, life = 120, more = 7, drag = -.2f * S, eats = 12, look = Look.Hole, size = 12, colour = 0x8a4cff },

            // ---- they do not fly
            // Explosion
            Explosion = new Projectile { sort = Sort.Static, name = "Explosión", about = "Explota en la punta del arma. A vos también te pega", energy = 80, delay = 3, life = 1, blast = 24, look = Look.None, colour = 0xffb04a },
            // Explosion of brimstone
            Blaze = new Projectile { sort = Sort.Static, name = "Llamarada", about = "Una bola de llamas en la punta del arma", energy = 10, delay = 3, life = 1, splash = 8, hole = 16, digs = 8, blow = 9, shoves = 20, frees = Mat.Fire, look = Look.None, colour = 0xff7a1a },
            // Circle of stillness
            FreezeField = new Projectile { sort = Sort.Static, name = "Campo congelante", about = "Durante 10 s congela los líquidos y apaga el fuego a su alrededor", energy = 50, delay = 15, life = 600, field = 40, every = 3, frees = Mat.Frost, look = Look.Field, colour = 0x9fe8ff },
            // Circle of thunder
            SparkField = new Projectile { sort = Sort.Static, name = "Campo eléctrico", about = "Durante 10 s tira rayos a su alrededor", energy = 60, delay = 15, life = 600, field = 28, every = 10, splash = 6, digs = 8, frees = Mat.Spark, look = Look.Field, colour = 0x7fc4ff },
            // Powder vacuum field
            DustVacuum = new Projectile { sort = Sort.Static, name = "Aspiradora de polvos", about = "Junta los polvos de alrededor durante 5 s y después los suelta", energy = 40, delay = 10, life = 300, field = 64, every = 1, sucks = Kind.Powder, look = Look.Field, colour = 0xd8b878 },
            // Liquid vacuum field
            LiquidVacuum = new Projectile { sort = Sort.Static, name = "Aspiradora de líquidos", about = "Junta los líquidos de alrededor durante 5 s y después los suelta", energy = 40, delay = 10, life = 300, field = 64, every = 1, sucks = Kind.Liquid, look = Look.Field, colour = 0x4e9ad8 },
            // Rain cloud
            Cloud = new Projectile { sort = Sort.Static, name = "Nube de lluvia", about = "Sube y llueve agua durante 10 s", energy = 30, delay = 15, life = 600, field = 33, every = 3, rains = Mat.Water, look = Look.Cloud, colour = 0x8a94a8 },

            // ---- matter: drops one after another, as long as the trigger is down (our recharge: Noita's -10 leaves a trickle). (Water, oil, blood...; the heap, Chunk of soil)
            WaterJet = Drops("Chorro de agua", "Un chorro de agua que no gasta energía", Mat.Water, 0x5fa8c8), OilJet = Drops("Chorro de aceite", "Un chorro de aceite que no gasta energía", Mat.Oil, 0xb8942e),
            AcidJet = Drops("Chorro de ácido", "Un chorro de ácido que no gasta energía", Mat.Acid, 0x8fee0a), CementJet = Drops("Chorro de cemento", "Un chorro de cemento, que se endurece solo", Mat.Cement, 0xa8a59c),
            LavaJet = Drops("Chorro de lava", "Un chorro de lava. Quema", Mat.Lava, 0xf2681c), PowderJet = Drops("Chorro de pólvora", "Un chorro de pólvora", Mat.Gunpowder, 0x8f8880),
            SandHeap = new Projectile { sort = Sort.Matter, name = "Montón de arena", about = "Llena de arena la punta del arma", energy = 5, life = 1, spills = Mat.Sand, amount = 500, heaps = true, look = Look.None, colour = 0xc9a86a },

            // ---- to fire from somewhere else, and to stand on
            // Long-distance cast
            FarCast = new Projectile { sort = Sort.Utility, name = "Disparo lejano", about = "La ranura que sigue sale 120 celdas más adelante, aunque haya pared", energy = 0, delay = -5, slowest = 30, fastest = 30, life = 4, triggers = 1, last = true, ghost = true, look = Look.None, colour = 0xd8a0ff },
            // Teleporting cast
            LeapCast = new Projectile { sort = Sort.Utility, name = "Disparo en el objetivo", about = "La ranura que sigue sale desde un objetivo a menos de 96 celdas", energy = 100, delay = 20, spread = 24, life = 2, triggers = 1, last = true, leaps = 96, look = Look.None, colour = 0xd8a0ff },
            // Summon wall, Summon platform
            Wall = new Projectile { sort = Sort.Utility, name = "Muro temporal", about = "Un muro de piedra que dura 5 s", energy = 40, delay = 40, life = 300, wall = (8, 32), look = Look.None, colour = 0x9a94a8 },
            Platform = new Projectile { sort = Sort.Utility, name = "Plataforma temporal", about = "Una plataforma de piedra que dura 5 s", energy = 30, delay = 40, life = 300, wall = (32, 8), look = Look.None, colour = 0x9a94a8 },

            // ---- rays, for as long as the trigger is down: they stop at the first thing that stands, and work on it
            HeatRay = Beam("Rayo de calor", "Derrite lo que toca: la roca se vuelve lava, el hielo agua", 0xff8a30, Ray.Heat, 1, p => { p.act = Act.Melts; p.reach = 5; p.much = .3f; p.tough = 13; p.harm = 1; }),
            LavaRay = Beam("Rayo de lava", "Un caño de lava a distancia", 0xff5a10, Ray.Liquid, 3, p => { p.spills = Mat.Lava; p.amount = 6; p.life = 8; p.harm = 1; }),
            ColdRay = Beam("Rayo congelante", "Congela líquidos y lava, y cubre el terreno de hielo", 0x8fe8ff, Ray.Frost, 2, p => { p.act = Act.Freezes; p.reach = 7; p.band = 3; p.harm = 1; }),
            AcidRay = Beam("Rayo de ácido", "Un hilo de ácido a presión que se come el terreno", 0x9dff1a, Ray.Liquid, 2, p => { p.spills = Mat.Acid; p.amount = 5; p.harm = 1; }),
            ArcRay = Beam("Arco voltaico", "Electricidad continua: corre por el agua y los metales", 0x6ac8ff, Ray.Arc, 1, p => { p.frees = Mat.Spark; p.life = 6; p.harm = 2; }),
            StoneRay = Beam("Rayo petrificador", "Convierte en piedra los líquidos y los polvos", 0xb8b4c4, Ray.Dust, 3, p => { p.act = Act.Petrifies; p.reach = 6; p.band = 3; }),
            DryRay = Beam("Rayo secante", "Hace desaparecer los líquidos, y vuelve roca la lava", 0xf4e2a0, Ray.Heat, 3, p => { p.act = Act.Dries; p.reach = 8; p.band = 4; }),
            CrumbleRay = Beam("Rayo desmoronador", "La roca se deshace en arena y se viene abajo", 0xa8743c, Ray.Dust, 4, p => { p.act = Act.Crumbles; p.reach = 8; p.much = .35f; p.tough = 12; }),
            CrystalRay = Beam("Rayo cristalizador", "Vuelve cristal el terreno y los líquidos: el cristal refleja los láseres", 0xff7af0, Ray.Frost, 1, p => { p.act = Act.Crystals; p.reach = 4; p.much = .4f; p.tough = 13; }),
            EarthRay = Beam("Rayo constructor", "Pone tierra donde pega: para hacer paredes, rampas y puentes", 0x8a5a34, Ray.Liquid, 2, p => { p.act = Act.Fills; p.fills = Mat.Dirt; p.reach = 4; p.life = 7; }),
            PlasmaCutter = Beam("Cortador de plasma", "Corto y continuo: corta en limpio hasta el acero", 0xff4fd0, Ray.Clean, 2, p => { p.cuts = 1.6f; p.digs = 14; p.life = 3; p.harm = 3; p.energy = 2; }),
            Disintegrator = new Projectile { name = "Desintegrador", about = "Un solo disparo ancho que borra todo en línea recta", energy = 160, delay = 70, recharge = 40, slowest = 1400 * S, fastest = 1400 * S, life = 30, harm = 60, cuts = 6, digs = 16, look = Look.Beam, ray = Ray.Clean, thick = 6, colour = 0xd8b0ff },

            // ---- to work the ground: tunnels, falls of rock, and to build
            Mole = new Projectile { name = "Topo mecánico", about = "Avanza derecho y abre un túnel en cualquier cosa", energy = 60, delay = 25, slowest = 100 * S, fastest = 110 * S, life = 120, more = 7, eats = 6, look = Look.Bore, size = 7, colour = 0xe0b040 },
            Hammer = new Projectile { name = "Martillo sísmico", about = "Deshace en arena el terreno que tenés adelante", energy = 25, delay = 15, life = 2, act = Act.Crumbles, reach = 20, tough = 12, splash = 6, shoves = 40, look = Look.None, colour = 0xb08050 },
            QuakeCharge = Canned("Carga sísmica", "A los 2 segundos sacude todo: se desploman los techos", 60, 0xd89030, p => { p.act = Act.Quakes; p.reach = 95; p.tough = 13; p.splash = 5; p.size = 5; p.life = 120; }),
            Landslide = new Projectile { name = "Semilla de derrumbe", about = "Donde pega, la roca se vuelve arena y cae", energy = 45, delay = 25, slowest = 260 * S, fastest = 280 * S, life = 300, falls = 250 * G, act = Act.Crumbles, reach = 28, tough = 12, harm = 8, shoves = 10, look = Look.Star, size = 5, colour = 0xc08040 },
            WreckingBall = new Projectile { name = "Bola de demolición", about = "Pesada: rebota, rompe y empuja todo", energy = 70, delay = 45, slowest = 300 * S, fastest = 320 * S, life = 260, falls = 420 * G, harm = 45, hole = 8, digs = 12, blow = 25, shoves = 160, bounces = 4, keeps = .62f, gnaws = true, look = Look.Solid, size = 8, colour = 0x7a828e },
            Crescent = new Projectile { name = "Media luna", about = "Un filo ancho que atraviesa a los vivos y abre surcos", energy = 35, delay = 14, slowest = 480 * S, fastest = 500 * S, life = 45, more = 4, harm = 16, hole = 9, digs = 10, blow = 9, shoves = 20, pierces = true, look = Look.Crescent, size = 9, colour = 0x7affc8 },
            StoneSeed = new Projectile { name = "Semilla de roca", about = "Crece una bola de roca donde pega", energy = 30, delay = 18, slowest = 280 * S, fastest = 300 * S, life = 120, falls = 180 * G, act = Act.Fills, fills = Mat.Rock, reach = 13, harm = 5, shoves = 10, look = Look.Blob, spills = Mat.Rock, size = 4, colour = 0x8a8494 },
            EarthBall = new Projectile { name = "Bola de tierra", about = "Tapa un agujero con tierra", energy = 25, delay = 18, slowest = 220 * S, fastest = 240 * S, life = 150, falls = 220 * G, act = Act.Fills, fills = Mat.Dirt, reach = 20, shoves = 8, look = Look.Blob, spills = Mat.Dirt, size = 6, colour = 0x8a5a34 },
            StoneBridge = new Projectile { name = "Puente de piedra", about = "Vuela derecho y deja un puente que se queda", energy = 45, delay = 30, slowest = 240 * S, fastest = 240 * S, life = 60, act = Act.Fills, fills = Mat.Rock, reach = 2, band = 2, look = Look.Lance, size = 5, colour = 0xc8c0b0 },
            IceBridge = new Projectile { name = "Puente de hielo", about = "Un puente de hielo más largo, que se derrite con calor", energy = 30, delay = 25, slowest = 300 * S, fastest = 300 * S, life = 80, act = Act.Fills, fills = Mat.Ice, reach = 2, band = 2, look = Look.Shard, size = 4, colour = 0xd0f4ff },
            PickRain = new Projectile { name = "Lluvia de picos", about = "Seis picos en abanico que muerden la roca", energy = 40, delay = 16, spread = 30, slowest = 420 * S, fastest = 520 * S, life = 60, more = 8, falls = 260 * G, count = 6, harm = 5, hole = 5, digs = 10, blow = 9, shoves = 8, look = Look.Shard, size = 3, colour = 0xd0a060 },
            Solvent = new Projectile { name = "Disolvente", about = "Vuelve ácido el terreno donde pega", energy = 60, delay = 35, slowest = 200 * S, fastest = 220 * S, life = 260, falls = 160 * G, act = Act.Corrodes, reach = 15, tough = 10, harm = 6, shoves = 6, look = Look.Blob, spills = Mat.Molecular, size = 5, colour = 0xc8ff3a },

            // ---- dangerous liquids: a globe that bursts into a pool
            LavaGlobe = Globe("Globo de lava", "Revienta en un charco de lava", Mat.Lava, 170, 55, 0xff6a1a), OilGlobe = Globe("Globo de aceite", "Mucho aceite: resbala y arde", Mat.Oil, 260, 15, 0x241a08), WaterGlobe = Globe("Globo de agua", "Mucha agua de una vez", Mat.Water, 320, 10, 0x3f8cff),
            MercuryGlobe = Globe("Globo de mercurio", "Pesado y venenoso; todo flota en él", Mat.Mercury, 170, 40, 0xc4ccd8), MolecularGlobe = Globe("Globo de ácido molecular", "Se come hasta la roca. Lejos, por favor", Mat.Molecular, 90, 70, 0xe8ff50), CryoGlobe = Globe("Globo criogénico", "Un líquido que congela lo que toca", Mat.Freezing, 170, 40, 0x70e0ff),
            CementGlobe = Globe("Globo de cemento", "Se endurece donde cae: tapa pozos y atrapa", Mat.Cement, 240, 20, 0x7a6e60),

            // ---- grenades: they lie there for a second and a half
            FireGrenade = Canned("Granada incendiaria", "Aceite y fuego alrededor", 45, 0xff7a20, p => { p.frees = Mat.Fire; p.hole = 16; p.digs = 8; p.spills = Mat.Oil; p.amount = 90; p.splash = 20; }),
            CryoGrenade = Canned("Granada criogénica", "Congela todo a su alrededor", 45, 0x30e0ff, p => { p.act = Act.Freezes; p.reach = 34; p.spills = Mat.Freezing; p.amount = 40; p.frees = Mat.Frost; p.hole = 12; p.digs = -1; p.splash = 15; }),
            ToxicGrenade = Canned("Granada tóxica", "Una nube de vapor ácido", 40, 0x9de020, p => { p.spills = Mat.AcidVapour; p.amount = 280; p.splash = 4; }),
            GasGrenade = Canned("Granada asfixiante", "Gas pesado: apaga el fuego y deja sin aire", 30, 0x8a94b8, p => { p.spills = Mat.Heavy; p.amount = 340; p.splash = 2; }),
            SparkGrenade = Canned("Granada eléctrica", "Una descarga en todas direcciones", 45, 0x2f6cff, p => { p.frees = Mat.Spark; p.hole = 24; p.digs = -1; p.splash = 30; }),
            ThermiteGrenade = Canned("Granada de termita", "Arde hasta fundir metal y roca hacia abajo", 60, 0xf4f0d0, p => { p.spills = Mat.Thermite; p.amount = 130; p.frees = Mat.Fire; p.hole = 5; p.digs = -1; p.splash = 10; }),
            RadGrenade = Canned("Granada radiactiva", "Deja un rato el lugar envenenado de radiación", 50, 0x60ff60, p => { p.frees = Mat.Radiation; p.hole = 18; p.digs = -1; p.splash = 10; }),
            MagnetGrenade = Canned("Granada magnética", "Atrae el hierro de los alrededores", 35, 0xff4a5a, p => { p.frees = Mat.Magnet; p.hole = 20; p.digs = -1; p.splash = 5; }),
            Bomblet = new Projectile { name = "Petardo", about = "Una explosión chica y barata", energy = 12, delay = 8, slowest = 210 * S, fastest = 260 * S, life = 45, more = 10, falls = 350 * G, bounces = 99, keeps = .45f, blast = 13, waits = true, shoves = 3, look = Look.Solid, size = 1, colour = 0xff5030 },
            Cluster = Canned("Granada de racimo", "Estalla y suelta siete petardos", 90, 0xe03030, p => { p.blast = 16; p.bits = Bomblet; p.parts = 7; p.open = 180; p.size = 6; }),
            Mine = new Projectile { name = "Mina de proximidad", about = "Se queda donde cae, y estalla cuando algo vivo se acerca", energy = 45, delay = 35, slowest = 150 * S, fastest = 160 * S, life = 3600, falls = 350 * G, bounces = 99, keeps = .2f, blast = 34, waits = true, feels = 34, look = Look.Ring, size = 4, colour = 0xff3030 },

            // ---- of light and of force
            LightLance = new Projectile { name = "Lanza de luz", about = "Rapidísima: atraviesa a todos los que estén en línea", energy = 40, delay = 16, slowest = 1100 * S, fastest = 1150 * S, life = 40, harm = 22, hole = 2, digs = 8, blow = 9, shoves = 20, pierces = true, look = Look.Lance, size = 7, colour = 0xfff6c0 },
            Needles = new Projectile { name = "Agujas", about = "Dos por disparo, casi sin espera", energy = 3, delay = -4, spread = 4, slowest = 850 * S, fastest = 950 * S, life = 32, more = 4, count = 2, harm = 2, hole = 1, digs = 6, blow = 5, shoves = 3, look = Look.Lance, size = 1, colour = 0x60ffd8 },
            Starburst = new Projectile { name = "Estrella", about = "Al chocar se abre en ocho pernos", energy = 50, delay = 22, slowest = 320 * S, fastest = 340 * S, life = 70, more = 6, harm = 12, hole = 4, digs = 8, blow = 9, shoves = 15, bits = Bolt, parts = 8, open = 180, look = Look.Star, size = 7, colour = 0xffe860 },
            Swarm = new Projectile { name = "Enjambre", about = "Cinco luces que buscan solas al objetivo", energy = 55, delay = 24, spread = 40, slowest = 160 * S, fastest = 220 * S, life = 150, more = 20, count = 5, harm = 7, hole = 2, digs = 8, blow = 7.2f, shoves = 6, sees = 190, turns = .09f, look = Look.Orbit, size = 2, colour = 0xb0ff70 },
            Hoop = new Projectile { name = "Aro que vuelve", about = "Va, atraviesa a quien encuentre y vuelve a la mano", energy = 25, delay = 14, slowest = 520 * S, fastest = 520 * S, life = 95, harm = 14, pierces = true, bounces = 6, keeps = .9f, shoves = 15, back = .19f, look = Look.Ring, size = 6, colour = 0xffb020 },
            StormSphere = new Projectile { name = "Esfera de tormenta", about = "Lenta: tira rayos a los costados mientras avanza", energy = 95, delay = 45, slowest = 110 * S, fastest = 110 * S, life = 170, more = 8, harm = 20, splash = 10, hole = 6, digs = 8, blow = 12, shoves = 20, hums = 46, frees = Mat.Spark, look = Look.Orbit, size = 7, colour = 0x7aa8ff },
            Comet = new Projectile { name = "Cometa", about = "Cae en arco con una cola de fuego y explota", energy = 85, delay = 50, slowest = 330 * S, fastest = 350 * S, life = 260, falls = 190 * G, harm = 30, blast = 30, trails = Mat.Fire, shoves = 20, look = Look.Comet, size = 5, colour = 0xff9a30 },
            IceDarts = new Projectile { name = "Esquirlas de hielo", about = "Tres, y cada una congela donde se clava", energy = 30, delay = 12, spread = 12, slowest = 560 * S, fastest = 620 * S, life = 70, more = 6, falls = 80 * G, count = 3, harm = 6, act = Act.Freezes, reach = 8, frees = Mat.Frost, hole = 1, digs = 6, blow = 7.2f, shoves = 8, look = Look.Shard, size = 2, colour = 0x80d8ff },
            PlasmaDisc = new Projectile { name = "Disco de plasma", about = "Rebota ocho veces y deja plasma al apagarse", energy = 65, delay = 28, slowest = 420 * S, fastest = 440 * S, life = 220, more = 8, bounces = 8, keeps = 1, gnaws = true, harm = 18, hole = 5, digs = 10, frees = Mat.Plasma, blow = 9, shoves = 10, look = Look.Ring, size = 4, colour = 0xff50e0 },
            GreatSaw = new Projectile { name = "Sierra gigante", about = "Corta madera, tierra y roca, y rebota", energy = 60, delay = 35, slowest = 330 * S, fastest = 350 * S, life = 300, falls = 220 * G, harm = 40, shoves = 30, bounces = 5, keeps = .75f, gnaws = true, hole = 7, digs = 10, blow = 12, look = Look.Saw, size = 10, colour = 0xd8a860 },

            // ---- they stay where they are born
            HeatField = new Projectile { sort = Sort.Static, name = "Campo de calor", about = "Durante 8 s derrite el terreno a su alrededor", energy = 90, delay = 25, life = 480, field = 38, every = 2, act = Act.Melts, reach = 5, much = .3f, tough = 13, look = Look.Field, colour = 0xff8a30 },
            Sinkhole = new Projectile { sort = Sort.Static, name = "Socavón", about = "Durante 5 s el terreno de alrededor se vuelve arena", energy = 70, delay = 25, life = 300, field = 46, every = 1, act = Act.Crumbles, reach = 6, much = .5f, tough = 12, look = Look.Field, colour = 0xa8743c },
            AcidCloud = Rainy("Nube de ácido", "Sube y llueve ácido durante 10 s", Mat.Acid, 70, 0x9ad020), OilCloud = Rainy("Nube de aceite", "Sube y llueve aceite durante 10 s", Mat.Oil, 30, 0x6a5430), LavaCloud = Rainy("Nube volcánica", "Sube y llueve lava durante 10 s", Mat.Lava, 120, 0xb83a18),
            CryoJet = Drops("Chorro criogénico", "Un chorro que congela lo que toca", Mat.Freezing, 0x70e0ff), MolecularJet = Drops("Chorro de ácido molecular", "Un chorro que se come hasta la roca", Mat.Molecular, 0xe8ff50), MercuryJet = Drops("Chorro de mercurio", "Un chorro pesado y venenoso", Mat.Mercury, 0xc4ccd8),
            Pillar = new Projectile { sort = Sort.Utility, name = "Columna", about = "Una columna de piedra alta que dura 10 s: sostiene un techo o tapa un pasillo", energy = 50, delay = 40, life = 600, wall = (10, 72), look = Look.None, colour = 0xb0a898 };

        static Projectile Drops(string name, string about, Mat m, uint colour) => new Projectile
            { sort = Sort.Matter, name = name, about = about, energy = 0, delay = -15, recharge = -30, slowest = 123 * S, fastest = 135 * S, life = 360, more = 7, falls = 400 * G, spills = m, amount = 6, look = Look.Drop, colour = colour };
        static Projectile Beam(string name, string about, uint colour, Ray ray, int thick, Action<Projectile> and) => Named(new Projectile { name = name, about = about, energy = 1, delay = -15, recharge = -30, slowest = 1400 * S, fastest = 1400 * S, life = 10, cuts = .5f, digs = -1, sprays = true, look = Look.Beam, ray = ray, thick = thick, colour = colour }, and);
        static Projectile Globe(string name, string about, Mat m, int amount, float energy, uint colour) => new Projectile { sort = Sort.Matter, name = name, about = about, energy = energy, delay = 20, slowest = 190 * S, fastest = 210 * S, life = 300, falls = 170 * G, harm = 4, shoves = 12, spills = m, amount = amount, look = Look.Blob, size = 7, colour = colour };
        static Projectile Canned(string name, string about, float energy, uint colour, Action<Projectile> and) => Named(new Projectile { name = name, about = about, energy = energy, delay = 30, slowest = 210 * S, fastest = 220 * S, life = 90, falls = 350 * G, bounces = 99, keeps = .38f, waits = true, shoves = 4, look = Look.Canister, size = 4, colour = colour }, and);
        static Projectile Rainy(string name, string about, Mat m, float energy, uint colour) => new Projectile { sort = Sort.Static, name = name, about = about, energy = energy, delay = 15, life = 600, field = 33, every = 3, rains = m, look = Look.Cloud, colour = colour };
        static Projectile Named(Projectile p, Action<Projectile> change) { change(p); return p; }
        static readonly Projectile[] Plain = { Bolt, Trigger, Timed, Ball, Sphere, Orb, Heavy, Saw, Pellets, Digger, Blaster, Drill, Fire, Rocket, Dynamite, Bomb, Acid, Ice, Lightning, Void,
            Explosion, Blaze, FreezeField, SparkField, DustVacuum, LiquidVacuum, Cloud, WaterJet, OilJet, AcidJet, CementJet, LavaJet, PowderJet, SandHeap, FarCast, LeapCast, Wall, Platform,
            HeatRay, LavaRay, ColdRay, AcidRay, ArcRay, StoneRay, DryRay, CrumbleRay, CrystalRay, EarthRay, PlasmaCutter, Disintegrator, Mole, Hammer, QuakeCharge, Landslide, WreckingBall, Crescent, StoneSeed, EarthBall, StoneBridge, IceBridge, PickRain, Solvent, LavaGlobe, OilGlobe, WaterGlobe, MercuryGlobe, MolecularGlobe, CryoGlobe, CementGlobe, FireGrenade, CryoGrenade, ToxicGrenade, GasGrenade, SparkGrenade, ThermiteGrenade, RadGrenade, MagnetGrenade, Bomblet, Cluster, Mine, LightLance, Needles, Starburst, Swarm, Hoop, StormSphere, Comet, IceDarts, PlasmaDisc, GreatSaw, HeatField, Sinkhole, AcidCloud, OilCloud, LavaCloud, CryoJet, MolecularJet, MercuryJet, Pillar };
        // Every one of them with a trigger and with a timer, in one slot and for what the module would cost, but for those that would go wrong. With neither: the jets and the rays (sixty a second, each letting go
        // a shot: there would be room in the air for nothing else), and the heap, the walls and what fills with ground (what they carry would be born inside them). With no trigger: what never strikes anything, as the fields, the hoop and the
        // black hole. With no timer: what is gone before its time comes, as the lightning or those that dig. And those that carry already
        public Projectile of;                 // the plain one that this is, with something added
        static Projectile Carrier(Projectile p, Adds how)
        {
            bool timed = how == Adds.Timer; var c = p.With(how); c.of = p; c.name = p.name + (timed ? " con temporizador" : " con gatillo"); c.energy = p.energy + (timed ? 20 : 10);
            c.about = p.about + (timed ? ". Al tercio de segundo, dispara la ranura que sigue" : p.blast > 0 || p.fastest == 0 ? ". Al estallar, dispara la ranura que sigue" : ". Donde pega, dispara la ranura que sigue"); return c;
        }
        static Projectile[] Every()
        {
            var all = new List<Projectile>(Plain); foreach (var p in Plain)
            {
                if (p.triggers > 0 || p == Bolt || p.look == Look.Drop || p.heaps || p.wall.wide > 0 || p.sprays || p.act == Act.Fills) continue;
                if (p.eats == 0 && p.field == 0 && p.back == 0) all.Add(Carrier(p, Adds.Trigger)); if (p.life - p.more > 20) all.Add(Carrier(p, Adds.Timer));
            }
            return all.ToArray();
        }
        public new static readonly Projectile[] All = Every();
    }

    // one projectile on its way out: how many degrees off the aim, how many times as fast as it would go, and what it carries to let go later
    public sealed class Thrown { public Projectile what; public float turn, speed; public List<Thrown> then; }

    // A kind of weapon: between what and what each of its numbers falls. The common ones are for the first levels, so all of them are
    // low, and each is good at one thing. The first one is always the same. Each of those six is the first of a family, whose others are better at the same, by levels
    public enum Family { Even, Rapid, Scatter, Precise, Battery, Loaded }
    public sealed class WeaponType
    {
        public string name, about, cost = ""; public Family family; public int level = 1;      // cost: what it has against it; level: from 1, the plain ones, to 7, works of art; and 8, of which there is one of each
        // what a kind does by itself: modules that change every shot, for nothing; a share of what its slots cost; one of his life every so many shots; how hard it throws him back, in cells a step; it begins slow, and quickens as long as he goes on; it gains energy only when it is not in his hands
        public Module[] always = { }; public float thirst = 1, kick; public int blood; public bool winds, sleeps;
        public static readonly string[] Families = { "Equilibradas", "Automáticas", "Dispersoras", "De precisión", "Baterías", "Cargadoras" };
        public (float least, float most) energy, charge;           // what it holds, and what it gains in a second
        public (int least, int most) delay, recharge;              // steps from a shot to the next, and once it has gone through all its slots
        public (int least, int most) slots;
        public int shots = 1;                                      // slots it fires at once
        public (float least, float most) spread;                   // degrees of its cone; less than nothing, it makes up for what its slots add

        public static readonly WeaponType Starter = new WeaponType { name = "Reglamentaria", family = Family.Even, about = "la inicial: simple y pareja", energy = (100, 100), charge = (32, 32), delay = (12, 12), recharge = (24, 24), slots = (3, 3) };
        public static readonly WeaponType[] All =
        {
            Starter,
            new WeaponType { name = "Ráfaga", family = Family.Rapid, about = "muy rápida, pero abre el tiro", energy = (90, 130), charge = (35, 50), delay = (2, 4), recharge = (32, 44), slots = (5, 7), spread = (6, 10) },
            new WeaponType { name = "Dispersora", family = Family.Scatter, about = "tres a la vez, en abanico", energy = (110, 150), charge = (28, 40), delay = (18, 26), recharge = (40, 55), slots = (6, 6), shots = 3, spread = (16, 24) },
            new WeaponType { name = "Tirador", family = Family.Precise, about = "lenta y certera: corrige la dispersión", energy = (130, 180), charge = (28, 40), delay = (16, 24), recharge = (26, 38), slots = (3, 4), spread = (-7, -4) },
            new WeaponType { name = "Batería", family = Family.Battery, about = "mucha energía, que tarda en volver", energy = (260, 340), charge = (10, 16), delay = (8, 12), recharge = (22, 32), slots = (4, 5), spread = (1, 4) },
            new WeaponType { name = "Cargador", family = Family.Loaded, about = "muchas ranuras, recarga larga", energy = (90, 130), charge = (28, 38), delay = (9, 14), recharge = (62, 85), slots = (8, 10), spread = (2, 5) },

            // ---- the better ones, from level 2 to 7; and those there is only one like, of level 8: high in all, and with something against them
            new WeaponType { name = "Escolta", family = Family.Even, level = 2, about = "la inicial, mejor en todo", energy = (150, 190), charge = (45, 58), delay = (10, 12), recharge = (20, 26), slots = (4, 5) },
            new WeaponType { name = "Veterana", family = Family.Even, level = 3, about = "nunca abre el tiro", energy = (230, 290), charge = (70, 90), delay = (9, 11), recharge = (18, 24), slots = (5, 6), spread = (-6, -4) },
            new WeaponType { name = "Contrato", family = Family.Even, level = 4, about = "dos por vez", energy = (340, 420), charge = (110, 130), delay = (9, 12), recharge = (18, 24), slots = (6, 8), spread = (0, 2), shots = 2 },
            new WeaponType { name = "Decana", family = Family.Even, level = 6, about = "gasta un cuarto menos", energy = (700, 820), charge = (210, 250), delay = (6, 8), recharge = (12, 18), slots = (10, 12), thirst = .75f },
            new WeaponType { name = "Medida justa", family = Family.Even, level = 7, about = "rápida, certera y con lugar para todo", energy = (1000, 1150), charge = (320, 370), delay = (4, 6), recharge = (8, 12), slots = (12, 15), spread = (-6, -3) },
            new WeaponType { name = "Zumbido", family = Family.Rapid, level = 2, about = "más ranuras y más carga que la Ráfaga", energy = (150, 190), charge = (60, 75), delay = (2, 3), recharge = (30, 40), slots = (6, 8), spread = (8, 12) },
            new WeaponType { name = "Cosedora", family = Family.Rapid, level = 3, about = "todo lo que dispara rebota 3 veces", energy = (240, 300), charge = (85, 105), delay = (2, 3), recharge = (28, 36), slots = (7, 9), spread = (5, 8), always = new[] { new Module { bounces = 3 } } },
            new WeaponType { name = "Torno", family = Family.Rapid, level = 5, about = "se acelera mientras no soltás el gatillo", cost = "Arranca muy lenta", energy = (520, 600), charge = (200, 240), delay = (1, 2), recharge = (20, 28), slots = (10, 12), spread = (6, 9), winds = true },
            new WeaponType { name = "Enjambre", family = Family.Rapid, level = 6, about = "todo lo que dispara busca al enemigo", cost = "Abre mucho el tiro", energy = (720, 820), charge = (260, 300), delay = (2, 3), recharge = (18, 24), slots = (11, 14), spread = (24, 30), always = new[] { new Module { homes = 130, steady = .86f, sees = 150 } } },
            new WeaponType { name = "Rito de sangre", family = Family.Rapid, level = 8, about = "no para nunca, y pega 12 más", cost = "Cada 10 disparos te saca 1 de vida", energy = (1500, 1500), charge = (600, 600), delay = (3, 3), recharge = (4, 4), slots = (18, 18), spread = (2, 2), always = new[] { new Module { harm = 12 } }, blood = 10 },
            new WeaponType { name = "Abanico", family = Family.Scatter, level = 2, about = "cuatro a la vez", energy = (180, 220), charge = (45, 58), delay = (18, 24), recharge = (36, 48), slots = (8, 8), spread = (18, 26), shots = 4 },
            new WeaponType { name = "Rompepuertas", family = Family.Scatter, level = 4, about = "cinco a la vez, bien juntos", cost = "Patea", energy = (380, 460), charge = (110, 135), delay = (20, 26), recharge = (34, 44), slots = (10, 10), spread = (12, 18), shots = 5, kick = 1.6f },
            new WeaponType { name = "Corona", family = Family.Scatter, level = 5, about = "ocho a la vez, uno para cada lado", cost = "No se puede apuntar", energy = (560, 660), charge = (160, 190), delay = (20, 28), recharge = (30, 40), slots = (16, 16), shots = 8, always = new[] { new Module { fan = 180 } } },
            new WeaponType { name = "Muralla", family = Family.Scatter, level = 7, about = "diez a la vez", cost = "Patea", energy = (1100, 1300), charge = (320, 380), delay = (14, 18), recharge = (20, 28), slots = (20, 20), spread = (24, 32), shots = 10, kick = 1.8f },
            new WeaponType { name = "Diluvio", family = Family.Scatter, level = 8, about = "treinta a la vez, con todo lo demás altísimo", cost = "Los 30 salen siempre juntos, y te tiran para atrás", energy = (2400, 2400), charge = (700, 700), delay = (10, 10), recharge = (20, 20), slots = (30, 30), spread = (50, 50), shots = 30, kick = 5 },
            new WeaponType { name = "Aguja", family = Family.Precise, level = 2, about = "más certera que el Tirador", energy = (170, 210), charge = (45, 55), delay = (15, 20), recharge = (24, 32), slots = (4, 4), spread = (-10, -7) },
            new WeaponType { name = "Mirilla", family = Family.Precise, level = 3, about = "lo que dispara va el doble de rápido", energy = (250, 310), charge = (70, 90), delay = (14, 18), recharge = (22, 30), slots = (4, 5), spread = (-12, -8), always = new[] { new Module { speed = 2 } } },
            new WeaponType { name = "Clavo", family = Family.Precise, level = 5, about = "atraviesa lo que tiene vida", energy = (560, 660), charge = (150, 180), delay = (18, 24), recharge = (20, 26), slots = (6, 7), spread = (-20, -14), always = new[] { new Module { pierces = true } } },
            new WeaponType { name = "Sentencia", family = Family.Precise, level = 6, about = "cada disparo pega 30 más", cost = "Muy lenta, y patea", energy = (780, 900), charge = (220, 260), delay = (26, 34), recharge = (24, 30), slots = (7, 9), spread = (-25, -20), always = new[] { new Module { harm = 30 } }, kick = 1 },
            new WeaponType { name = "Último argumento", family = Family.Precise, level = 7, about = "atraviesa, y cada disparo pega 20 más", energy = (1100, 1300), charge = (330, 380), delay = (10, 14), recharge = (12, 16), slots = (9, 11), spread = (-30, -25), always = new[] { new Module { harm = 20 }, new Module { pierces = true } } },
            new WeaponType { name = "Acumulador", family = Family.Battery, level = 3, about = "mucha energía, que vuelve de a poco", energy = (600, 750), charge = (25, 35), delay = (8, 12), recharge = (20, 28), slots = (5, 6), spread = (1, 3) },
            new WeaponType { name = "Dínamo", family = Family.Battery, level = 4, about = "gasta poco más de la mitad", energy = (700, 850), charge = (60, 80), delay = (8, 12), recharge = (20, 28), slots = (6, 8), spread = (1, 3), thirst = .6f },
            new WeaponType { name = "Represa", family = Family.Battery, level = 5, about = "energía para los disparos más caros", energy = (1500, 1800), charge = (70, 90), delay = (8, 11), recharge = (18, 24), slots = (8, 10), spread = (0, 3) },
            new WeaponType { name = "Central", family = Family.Battery, level = 7, about = "casi no se vacía", energy = (2600, 3000), charge = (160, 200), delay = (6, 9), recharge = (12, 18), slots = (12, 15), spread = (0, 2) },
            new WeaponType { name = "Sol muerto", family = Family.Battery, level = 8, about = "la mayor reserva que hay", cost = "Solo carga guardada: en la mano no recupera nada", energy = (6000, 6000), charge = (900, 900), delay = (3, 3), recharge = (6, 6), slots = (20, 20), spread = (-5, -5), sleeps = true },
            new WeaponType { name = "Cinta", family = Family.Loaded, level = 2, about = "más ranuras que el Cargador", energy = (150, 190), charge = (45, 58), delay = (8, 12), recharge = (58, 76), slots = (11, 13), spread = (2, 5) },
            new WeaponType { name = "Rosario", family = Family.Loaded, level = 3, about = "una fila larga de disparos", energy = (240, 300), charge = (72, 92), delay = (7, 10), recharge = (54, 70), slots = (13, 15), spread = (2, 5) },
            new WeaponType { name = "Biblioteca", family = Family.Loaded, level = 4, about = "lugar para probar de todo", energy = (360, 440), charge = (110, 135), delay = (6, 9), recharge = (50, 64), slots = (16, 18), spread = (2, 4) },
            new WeaponType { name = "Letanía", family = Family.Loaded, level = 6, about = "dispara mucho antes de recargar", energy = (740, 860), charge = (230, 270), delay = (4, 6), recharge = (44, 56), slots = (21, 24), spread = (1, 4) },
            new WeaponType { name = "Archivo total", family = Family.Loaded, level = 7, about = "más ranuras que ninguna de su nivel", cost = "Sigue tardando en recargar", energy = (1000, 1200), charge = (330, 380), delay = (3, 5), recharge = (40, 50), slots = (26, 28), spread = (0, 3) },
        };

        public static List<WeaponType> Of(Family f) { var l = new List<WeaponType>(Array.FindAll(All, t => t.family == f)); l.Sort((a, b) => a.level - b.level); return l; }
        // one of those that lie about in such a level of the game: most are of its own level, some of the two after; where there is something `good`, one better. Of the last ones, hardly ever, and only there
        public static WeaponType Found(Random dice, int floor, bool good)
        {
            double p = dice.NextDouble(); int level = Math.Min(7, Math.Max(1, floor) + (good ? 1 : 0) + (p < .66 ? 0 : p < .92 ? 1 : 2)); if (good && dice.NextDouble() < .01) level = 8;
            var some = Array.FindAll(All, t => t.level == level && t != Starter); return some[dice.Next(some.Length)];
        }
    }

    // One weapon. It fires what is in its slots in order, always; past the last it recharges, and begins again
    public sealed partial class Weapon
    {
        public readonly WeaponType type;
        public readonly float most, charge, spread; public readonly int delay, recharge, shots;
        public readonly Part[] slots;                         // null: empty
        public float energy;
        public int next, wait, reload;                              // the slot that goes next, and the steps until it may
        int idle, heat, spilt; const int Warm = 24;                 // steps since its last shot, how many it has fired one after another, of those that warm it up, and those that count towards his blood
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

        // Now and then one is born with a module of its own, that takes no slot and cannot be taken out: it is in every shot, for nothing but the time it takes; or, if it is a passive one, always at work. (Noita's always cast)
        public Module fixed_; public static double Luck = 1;      // (none in the self-test, but where it says so)
        public static readonly double[] Chance = { 0, .003, .006, .01, .02, .033, .046, .06, .03 };      // of each level: hardly ever in the plain ones
        static readonly Module[] Own = Array.FindAll(Module.All, m => m.sort == Sort.Modifier && m.energy >= 0 || m.sort == Sort.Passive);
        public static Weapon Born(WeaponType type, Random dice) { var w = new Weapon(type, dice); if (Luck > 0 && dice.NextDouble() < Luck * Chance[type.level]) w.fixed_ = Own[dice.Next(Own.Length)]; return w; }

        // something was put in or taken out: it begins again from the first
        public void Changed() { next = 0; extra = 0; }

        // one step: it gains energy all the time, also when it is not the one in his hands
        public void Step(float more = 0, bool inHand = false)
        {
            if (!(type.sleeps && inHand)) energy = Math.Min(Math.Max(most, energy), energy + charge / 60 + more); if (++idle > 45) heat = 0;
            if (wait > 0) wait--;
            if (reload > 0) reload--;
        }

        // it takes less until the next: a fifth, and five steps more
        public void Hurry(int times) { for (; times > 0; times--) { if (wait > 0) wait = Math.Max(1, (int)(wait * .8f) - 5); if (reload > 0) reload = Math.Max(1, (int)(reload * .8f) - 5); } }

        // what is drawn for one shot shares this
        sealed class Shot { public float spread, fan; public int after; public readonly List<Module> modules = new List<Module>(); public readonly List<(Projectile what, List<Thrown> then)> list = new List<(Projectile, List<Thrown>)>(); }
        public int bled;                                            // the life its slots have taken from him, until whoever fires it takes it off
        const int Most = 64;                                        // shortcut: no more than so many in one shot, copies of copies would never end; raise it if chains that large are wanted

        // whether it is in it, wherever: for those that work by being there
        public bool Has(Part part) => fixed_ == part && part != null || Array.IndexOf(slots, part) >= 0;

        // The trigger is down: what goes out is added to `into`. As in Noita, all that is drawn for a shot shares one state. A projectile
        // joins it; a module changes it and draws what comes next, which does not count among the weapon's shots. So it changes every projectile of its shot.
        // One with a trigger draws another shot, with a state of its own, and carries it. What there is no energy for is passed over, and what a module has taken by
        // then is lost. Those of the kind Other look at what comes next, or at what has gone out. A module past which there is nothing goes round to the first of the slots, and then the weapon recharges
        public bool Fire(List<Thrown> into, Random dice)
        {
            if (wait > 0 || reload > 0) return false;
            var deck = new List<int>(); var gone = new List<int>(); var hand = new List<Part>();
            for (int i = 0; i < slots.Length; i++) if (slots[i] != null) (i < next ? gone : deck).Add(i);
            if (deck.Count + gone.Count == 0) return false;
            bool ended = false, round = false, again = false;

            bool Draw(Shot shot, bool goesRound)
            {
                if (deck.Count == 0)
                {
                    if (!goesRound) { ended = true; return true; }
                    gone.Sort(); deck.AddRange(gone); gone.Clear(); round = true;
                    if (deck.Count == 0) return true;
                }
                int i = deck[0]; deck.RemoveAt(0); var part = slots[i];
                float costs = part.energy > 0 ? part.energy * type.thirst : part.energy; if (costs > energy) { gone.Add(i); return false; }
                energy = Math.Min(Math.Max(most, energy), energy - costs); if (part is Module taker) bled += taker.blood; hand.Add(part);
                shot.after += part.delay; extra += part.recharge; Run(part, shot, true);
                return true;
            }
            void DrawMany(Shot shot, int many, bool goesRound)
            {
                for (int k = 0; k < many && !ended; k++)
                    if (!Draw(shot, goesRound)) while (deck.Count > 0 && !Draw(shot, goesRound)) { }
            }
            // what the part does. Run again by another, it is free, and may draw nothing
            void Run(Part part, Shot shot, bool draws)
            {
                shot.spread += part.spread;
                if (part is Projectile p) { if (shot.list.Count < Most) shot.list.Add((p, draws && p.triggers > 0 ? Carried(p.triggers) : null)); return; }
                var m = (Module)part; shot.modules.Add(m); if (m.fan > 0) shot.fan = m.fan;
                if (m.again) { ended = again = true; return; }
                if (m.adds != Adds.Nothing) { Attach(m.adds, shot); return; }
                if (m.copies > 1) { Divide(m, shot); return; }
                if (m.twice) foreach (var past in hand.ToArray()) if (!(past is Module n && (n.twice || n.again))) Run(past, shot, draws);
                if (draws) DrawMany(shot, m.draws, true);
            }
            List<Thrown> Carried(int many) { var shot = new Shot(); DrawMany(shot, many, true); var then = new List<Thrown>(); Leave(shot, then); return then; }
            // The next projectile there is, whatever modules lie before it, goes out carrying what follows. It and they are free; of them, those
            // that modify do it to the one that carries. With nothing after it to carry, it goes as it is
            void Attach(Adds one, Shot shot)
            {
                int to = deck.FindIndex(i => slots[i] is Projectile); if (to < 0) return;
                for (int k = 0; k < to; k++) if (slots[deck[k]].sort == Sort.Modifier) { shot.modules.Add((Module)slots[deck[k]]); shot.spread += slots[deck[k]].spread; }
                var target = (Projectile)slots[deck[to]]; hand.Add(target); deck.RemoveRange(0, to + 1);
                if (deck.Exists(i => slots[i] is Projectile)) shot.list.Add((target.With(one), Carried(1))); else Run(target, shot, false);
            }
            // the next slot, so many times, and free. One of these after another multiply
            void Divide(Module by, Shot shot)
            {
                int times = by.copies; Part part = null;
                while (deck.Count > 0) { part = slots[deck[0]]; deck.RemoveAt(0); if (!(part is Module n && n.copies > 1)) break; times *= ((Module)part).copies; shot.modules.Add((Module)part); part = null; }
                if (part == null) return;
                hand.Add(part);
                for (int k = 0; k < times && shot.list.Count < Most; k++) Run(part, shot, k > 0);
            }
            void Leave(Shot shot, List<Thrown> to)
            {
                int all = 0, at = 0; foreach (var (what, _) in shot.list) all += what.count;
                float cone = Math.Max(all > 1 && shot.fan == 0 ? 1 + all : 0, shot.spread);      // (several together always open a little, or they would look like one)
                // (of several that leave at once only the first carries: three times as many at each link of a chain would be more than the air holds)
                foreach (var (what, then) in shot.list)
                {
                    var b = new Boost(); foreach (var m in shot.modules) if (m.Helps(what)) b.Add(m);
                    var changed = shot.modules.Count == 0 ? what : what.With(b);
                    for (int k = 0; k < what.count; k++, at++)
                    {
                        float fan = shot.fan == 0 || all == 1 ? 0 : shot.fan == 180 ? at * 360f / all : shot.fan - 2 * shot.fan * at / (all - 1);
                        to.Add(new Thrown { what = changed, then = k == 0 ? then : null, speed = b.speed, turn = fan + cone * ((float)dice.NextDouble() - .5f) });
                    }
                }
            }

            var main = new Shot { spread = spread, after = delay }; int before = into.Count; foreach (var m in type.always) { main.modules.Add(m); main.spread += m.spread; if (m.fan > 0) main.fan = m.fan; } if (fixed_ != null) { main.modules.Add(fixed_); main.spread += fixed_.spread; main.after += fixed_.delay; }
            DrawMany(main, shots, false); Leave(main, into);
            if (hand.Count > 0) wait = Math.Max(1, main.after); if (into.Count > before) { idle = 0; if (fixed_ != null) extra += fixed_.recharge; if (type.blood > 0 && ++spilt % type.blood == 0) bled++; if (type.winds) { wait += (Warm - heat) * 14 / Warm; if (heat < Warm) heat++; } }
            if (again && !round) next = 0;
            else if (deck.Count == 0 || round) { next = 0; reload = Math.Max(0, recharge + extra); extra = 0; } else next = deck[0];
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

        // A projectile goes by at (cx, cy) with this speed: the liquid in its way, as wide as it is, goes out to the surface and flies off
        // there, more the faster, the wider and the nearer. The hollow it leaves closes by itself. With no way out it stays, and it goes through
        public void Plough(int cx, int cy, int r, float sx, float sy)
        {
            float fast = (float)Math.Sqrt(sx * sx + sy * sy), hard = Math.Min(1, fast * (r + 1) / 25);
            for (int y = r; y >= -r; y--)
                for (int x = -r; x <= r; x++)
                {
                    int X = cx + x, Y = cy + y;
                    // (not what is still ahead of it)
                    if (x * x + y * y > r * (r + 1) || x * sx + y * sy > .5f * fast || KindAt(X, Y) != Kind.Liquid) continue;
                    float thin = Math.Max(.05f, 1 - 1.5f * Material.All[mat[Y * W + X]].viscosity);
                    Expel(X, Y, cx, cy, r + 2, hard * thin, .12f * sx * thin, .06f);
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
            // as many at a time as there are different cells: finding room for one costs as much as for all of them
            // shortcut: more than 60 cells under a surface up to one in six finds no room and is lost, let MakeRoom look higher if it shows
            while (amount > 0)
            {
                var fresh = new Dictionary<(int x, int y), (double angle, bool alight)>(); var full = new List<(int x, int y)>(); int placed = 0;
                for (int k = 0; k < amount; k++)
                {
                    double angle = 2 * Math.PI * Chance(), far = 5 * Math.Sqrt(Chance()); int x = cx + (int)Math.Round(Math.Cos(angle) * far), y = cy + (int)Math.Round(Math.Sin(angle) * far);
                    if (In(x, y) && KindAt(x, y) != Kind.Static && fresh.TryAdd((x, y), (angle, Get(x, y) == Mat.Fire)) && Get(x, y) != Mat.Air) full.Add((x, y));
                }
                if (full.Count > 0) MakeRoom(full, (X, Y) => fresh.ContainsKey((X, Y)), new List<(int x, int y)>(), cx, 0, true);
                foreach (var c in fresh) if (Appear(c.Key.x, c.Key.y, m, (float)Math.Cos(c.Value.angle) * .7f * Chance(), (float)Math.Sin(c.Value.angle) * .7f * Chance() + .3f, c.Value.alight)) placed++;
                if (placed == 0) return;
                amount -= placed;
            }
        }

        // so many cells of what there is of that kind within the circle go into the bag
        public void Suck(int cx, int cy, int r, Kind kind, int most, List<byte> bag)
        {
            for (int k = 0; k < 6 * most && most > 0; k++)
            {
                double angle = 2 * Math.PI * Chance(), far = r * Math.Sqrt(Chance()); int x = cx + (int)(Math.Cos(angle) * far), y = cy + (int)(Math.Sin(angle) * far);
                if (!In(x, y) || KindAt(x, y) != kind) continue;
                bag.Add(mat[y * W + x]); Set(x, y, Mat.Air); most--;
            }
        }

        // what is in the bag comes out, into the nearest empty cells there are; what finds none is lost
        public void Heap(int cx, int cy, List<byte> bag)
        {
            for (int r = 0; r < 120 && bag.Count > 0; r++)
                for (int y = -r; y <= r && bag.Count > 0; y++)
                    for (int x = -r; x <= r && bag.Count > 0; x++)
                    {
                        int d = x * x + y * y; if (d >= (r + 1) * (r + 1) || d < r * r || Get(cx + x, cy + y) != Mat.Air || !Reaches(cx, cy, cx + x, cy + y, -1)) continue;
                        Set(cx + x, cy + y, (Mat)bag[bag.Count - 1]); bag.RemoveAt(bag.Count - 1);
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
                        if (mat[i] == (byte)Mat.Air || held[i] || mat[i] == (byte)Mat.Actor || Proof(mat[i], digs) || Away(x + .5f, y + .5f, ax, ay, bx, by) > wide) continue;
                        Set(x, y, Mat.Air);
                    }
            }
        }
        // what a laser that digs so much does not cut: what is too tough, and what is a mirror to it
        public static bool Proof(byte m, int digs) => Material.All[m].mirror || Material.All[m].tough > digs;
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
                    int i = Y * W + X; if (mat[i] != 0 && !held[i] && mat[i] != (byte)Mat.Actor && mat[i] != (byte)Mat.Sill) Set(X, Y, Mat.Air);
                }
        }
    }
}
