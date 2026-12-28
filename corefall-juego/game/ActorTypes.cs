using System;
using Core;
using Engine;

// Who acts in the room, one row for each: what it can take, how it goes about, what it does to others and whose side it is on. How it looks is in art/actors/<id>.png
// (see Paint/Creatures.cs), and how it thinks in Actors.cs. A new one is a row here and a model there, and its button shows up by itself
public enum Faction { Scavengers, Company, Machines, Plague, Abyss, Stones }
public enum Gait { Walks, Crawls, Flies, Stands }      // crawls: over walls and ceilings as well
[Flags] public enum Proof { None = 0, Heat = 1, Acid = 2, Shock = 4, Cold = 8 }

public class ActorType
{
    public string id, name, about; public Faction side; public int level, life; public Gait gait; public (int w, int h) box; public float speed, leap;      // cells a second; how high it jumps, in cells
    public int sees = 560, hears = 340, follows = 900;   // cells; and for how many steps it goes on after who it no longer sees
    public int bite, every = 45; public float reach = 6, shoves;      // the harm of its blow, the steps from one to the next, how far past its box it gets, and how hard it pushes
    public Projectile shot; public int range = 260, salvo = 1, gap = 5, wait = 90; public float fan;      // what it fires: from how far, how many at a time, the steps between those and until the next time, and how badly it aims, in degrees
    public float keeps;                                  // how far off it stays from whom it fires at
    public Proof proof; public bool breathes, burns, wary, digs, veiled, waits, pounces, calls, lies; public bool drills, swims, claws, jets, rises; public float last;      // drills: the hard stones too; swims: through the air as a jellyfish does, in pushes, and its blow is a discharge that goes on for a while      // wary: leaves alone who leaves it alone; waits: goes only while he does not look; lies: in wait, until something is near
    public int blast; public Mat spills; public int amount; public string brings; public int broods; public float shock;      // when it dies, or gets to him if it is a bomb: an explosion, matter; what it gives birth to, and every how many steps; how far it gives off sparks
    // how each is what its name says. wary: leaves alone who has not hurt it, whoever comes near, and goes only after who did. stalks: keeps still while he looks at it, follows when he does not, and leaps when it is close or his back is turned; it waits on the ceiling. covers: behind something while it reloads. above: burns from over their heads.
    // trails: its body follows where its head went. under: comes up from below, where the ground is soft. blind: knows of others by what it hears, or when it touches them. silent: gives no sign of having seen you. tireless: looks for you much longer. spots: throws light on who it sees. hoards: stores what it is hit with, and lets all of it go at once. reflects: what is shot at its face goes back
    public bool stalks, covers, above, under, blind, silent, tireless, trails, spots, hoards, reflects; public float coward, pulls, warms; public Mat touches, sheds; public int locks, rays; public bool refracts;      // coward: the share of its life under which it runs; pulls: from how far all falls towards it; warms: how hot what it treads on gets; touches: what it leaves about it; sheds: what comes off it all the time. locks: for how many steps before it fires it no longer turns, and a line shows where that will go; rays: how many more go with it, any way; refracts: any ray that gets to it comes back as three
    public bool bomb, crumbles; public bool nests => id.StartsWith("acaro"); public int Climbs => gait == Gait.Crawls ? 12 : jets ? Nav.Jets : claws ? Nav.Claws : 0;      // claws: up the walls too; jets: it flies up as he does. rises: dead and whole, it gets up once more. last: the share of its life under which it runs at him to blow itself up
    public Vector3 light; public Mat bleeds = Mat.Blood;      // bleeds: what comes out of it when it is hurt, alive or dead
    public bool Fires => shot != null;

    const float S = 1 / 60f, G = 1 / 3600f;
    static Projectile Slug(int harm, uint colour, float speed = 520, float falls = 60) => new Projectile { name = "bala", slowest = speed * .94f * S, fastest = speed * S, life = 70, falls = falls * G, harm = harm, hole = 1, digs = 8, blow = 5, shoves = 6, colour = colour };
    static Projectile Bulb(int harm, uint colour, float speed, float falls, Action<Projectile> and) { var p = new Projectile { name = "bola", slowest = speed * .92f * S, fastest = speed * S, life = 200, falls = falls * G, harm = harm, look = Projectile.Look.Ball, size = 2, colour = colour }; and(p); return p; }

    static readonly Projectile Bullet = Slug(4, 0xffd27a), Round = Slug(5, 0x7fe6ff, 640), Pin = Slug(4, 0xff9a4a, 430, 140), Dart = Slug(3, 0xff4a34, 460, 0), Long = Slug(24, 0xff3a2a, 1500, 0), Heavy = Slug(6, 0xff5a3a, 700), Shot = Slug(5, 0xffb070, 560, 120),
        Laser = new Projectile { name = "láser", slowest = 1400 * S, fastest = 1400 * S, life = 20, harm = 10, cuts = .8f, digs = 7, look = Projectile.Look.Beam, colour = 0x52e0ff },
        Gaze = new Projectile { name = "mirada", slowest = 1400 * S, fastest = 1400 * S, life = 24, harm = 8, cuts = 1.8f, digs = 12, look = Projectile.Look.Beam, colour = 0xb06aff },
        Prism = new Projectile { name = "haz", slowest = 1200 * S, fastest = 1200 * S, life = 23, harm = 13, cuts = 1, digs = 8, look = Projectile.Look.Beam, colour = 0xff9ae0 }, Glare = new Projectile { name = "resplandor", slowest = 1500 * S, fastest = 1500 * S, life = 19, harm = 24, cuts = 2.2f, digs = 9, look = Projectile.Look.Beam, colour = 0xe8f8ff },
        Ember = Bulb(4, 0xffa030, 230, 220, p => { p.life = 60; p.hole = 3; p.digs = 6; p.frees = Mat.Fire; }),
        Flame = Bulb(2, 0xff7a1a, 260, 60, p => { p.life = 26; p.more = 6; p.hole = 5; p.digs = 4; p.frees = Mat.Fire; p.trails = Mat.Fire; }),
        Spit = Bulb(6, 0x9dff2a, 270, 260, p => { p.hole = 3; p.digs = 7; p.spills = Mat.Acid; p.amount = 34; p.size = 3; }),
        Coal = Bulb(8, 0xff6a1e, 280, 260, p => { p.hole = 6; p.digs = 8; p.splash = 8; p.frees = Mat.Fire; p.size = 3; p.trails = Mat.Fire; }),
        Fume = Bulb(2, 0x9dff4a, 210, 90, p => { p.life = 34; p.hole = 3; p.digs = 5; p.spills = Mat.AcidVapour; p.amount = 26; }),
        Chill = Bulb(6, 0xa8f0ff, 250, 80, p => { p.hole = 7; p.digs = -1; p.splash = 8; p.frees = Mat.Frost; }),
        Grenade = new Projectile { name = "granada", slowest = 300 * S, fastest = 320 * S, life = 95, falls = 300 * G, harm = 10, blast = 28, shoves = 20, look = Projectile.Look.Solid, size = 2, colour = 0x9aa27a },
        Boulder = new Projectile { name = "roca", slowest = 330 * S, fastest = 345 * S, life = 200, falls = 260 * G, harm = 14, hole = 4, digs = 8, blow = 12, shoves = 70, look = Projectile.Look.Solid, size = 4, colour = 0x8a8494 },
        Shell = new Projectile { name = "obús", slowest = 520 * S, fastest = 540 * S, life = 110, falls = 90 * G, harm = 28, blast = 45, shoves = 80, trails = Mat.Smoke, look = Projectile.Look.Solid, size = 3, colour = 0xc8b48a },
        Missile = new Projectile { name = "misil chico", slowest = 90 * S, fastest = 100 * S, life = 130, drag = -1.6f * S, sees = 260, turns = .035f, harm = 13, blast = 20, shoves = 30, trails = Mat.Smoke, look = Projectile.Look.Solid, size = 1, colour = 0xd8dde8 },
        Wisp = Bulb(6, 0xb47dff, 150, 0, p => { p.life = 160; p.sees = 220; p.turns = .025f; p.pierces = false; }),
        Spore = Bulb(7, 0xe8c060, 82, 0, p => { p.life = 340; p.more = 60; p.sees = 300; p.turns = .014f; p.pierces = false; p.size = 1; }),
        Stick = new Projectile { name = "cartucho", slowest = 320 * S, fastest = 340 * S, life = 80, falls = 350 * G, bounces = 99, keeps = .35f, blast = 36, waits = true, shoves = 5, look = Projectile.Look.Solid, size = 1, colour = 0xd8402c };

    static ActorType T(string id, string name, string about, Faction side, int level, int life, Gait gait, int w, int h, float speed, Action<ActorType> and) { var t = new ActorType { id = id, name = name, about = about, side = side, level = level, life = life, gait = gait, box = (w, h), speed = speed }; if (side is Faction.Scavengers or Faction.Company) t.breathes = t.burns = true; if (side == Faction.Machines) { t.bleeds = Mat.Oil; t.proof = Proof.Cold; } if (side == Faction.Plague) t.burns = true; if (side == Faction.Stones) { t.bleeds = Mat.Gravel; t.proof = Proof.Heat | Proof.Cold; t.wary = t.crumbles = true; } and(t); if (t.bleeds == Mat.Acid) t.proof |= Proof.Acid; return t; }
    const Faction Sc = Faction.Scavengers, Co = Faction.Company, Ma = Faction.Machines, Pl = Faction.Plague, Ab = Faction.Abyss, St = Faction.Stones;

    static void Gun(ActorType t, Projectile p, int range, int salvo, int gap, int wait, float fan, float keeps) { t.shot = p; t.range = range; t.salvo = salvo; t.gap = gap; t.wait = wait; t.fan = fan; t.keeps = keeps; }
    static void Trooper(ActorType t) { t.leap = 34; t.jets = t.calls = true; t.bite = 4; }
    static void Host(ActorType t) { t.claws = true; t.leap = 48; t.sees = 340; t.breathes = false; t.reach = 7; }
    static void Golem(ActorType t) { t.leap = 0; t.reach = 13; t.every = 80; t.shoves = 5; t.sees = 340; t.follows = 600; Gun(t, Boulder, 380, 1, 0, 170, 4, 0); }

    public static readonly ActorType[] All =
    {
        // ---- level 1
        T("acaro", "Ácaro de casco", "Se mete por los conductos, anda por paredes y techos, y muerde", Pl, 1, 20, Gait.Crawls, 20, 10, 130, t => { t.bite = 4; t.every = 40; t.pounces = true; }),
        T("larva", "Larva", "Ciega y lenta. Donde hay una, hay más", Pl, 1, 13, Gait.Crawls, 12, 5, 48, t => { t.bite = 3; t.blind = true; }),
        T("infectado", "Infectado", "Fue de la tripulación. Si el cuerpo queda entero, se vuelve a levantar", Pl, 1, 48, Gait.Walks, 10, 26, 92, t => { Host(t); t.bite = 6; t.tireless = true; t.pounces = t.rises = true; t.follows = 3600; }),
        T("sabueso", "Desbocado", "Corre más que vos sobre brazos ajenos, y salta a la garganta", Pl, 1, 35, Gait.Walks, 18, 14, 205, t => { t.claws = true; t.bite = 6; t.every = 50; t.leap = 88; t.pounces = true; t.hears = 440; t.follows = 1500; }),
        T("recluta", "Recluta", "Pistola y miedo. Llama a los suyos", Co, 1, 44, Gait.Walks, 10, 27, 100, t => { Trooper(t); t.coward = .6f; Gun(t, Bullet, 400, 1, 0, 55, 5, 160); }),
        T("carronero", "Carroñero", "Vive de lo que otros dejan. Vos sos algo que otros dejaron", Sc, 1, 48, Gait.Walks, 10, 27, 100, t => { t.jets = true; t.leap = 30; t.bite = 4; Gun(t, Pin, 380, 1, 0, 70, 4, 150); }),
        T("vigia", "Dron vigía", "Te ilumina y avisa a las otras máquinas", Ma, 1, 26, Gait.Flies, 9, 9, 120, t => { t.calls = t.spots = true; Gun(t, Dart, 400, 2, 9, 100, 3, 170); t.light = new Vector3(1, .25f, .18f); }),
        T("deriva", "Deriva", "Flota hacia el calor de los vivos", Ab, 1, 40, Gait.Flies, 13, 20, 72, t => { t.bite = 6; t.light = new Vector3(.55f, .35f, .9f); Gun(t, Wisp, 340, 1, 0, 190, 6, 60); }),
        // ---- level 2
        T("soldado", "Soldado", "Ráfagas cortas, y se cubre cuando recarga", Co, 2, 71, Gait.Walks, 10, 27, 105, t => { Trooper(t); t.covers = true; Gun(t, Round, 440, 3, 6, 85, 3, 190); }),
        T("soldado_escopeta", "Soldado (escopeta)", "Avanza hasta tenerte encima", Co, 2, 95, Gait.Walks, 11, 27, 125, t => { Trooper(t); Gun(t, Shot, 210, 5, 0, 95, 13, 45); }),
        T("soldado_quimico", "Soldado (químico)", "Rocía vapor ácido. El suyo no lo quema", Co, 2, 78, Gait.Walks, 10, 27, 100, t => { Trooper(t); t.proof = Proof.Acid; t.breathes = false; Gun(t, Fume, 112, 5, 7, 110, 8, 55); t.spills = Mat.AcidVapour; t.amount = 120; }),
        T("saqueador", "Saqueador", "Tira cartuchos de lejos. Malherido, corre a volarse con vos", Sc, 2, 58, Gait.Walks, 10, 27, 110, t => { t.jets = true; t.leap = 36; t.bite = 6; Gun(t, Stick, 390, 1, 0, 110, 4, 215); t.last = .35f; t.blast = 28; }),
        T("petardo", "Dron petardo", "Una bomba que te busca", Ma, 2, 17, Gait.Flies, 9, 9, 128, t => { t.bomb = true; t.blast = 36; t.light = new Vector3(1, .55f, .15f); }),
        T("soldador", "Bot soldador", "Hace años que nadie le dice que pare", Ma, 2, 102, Gait.Walks, 13, 27, 75, t => { t.leap = 12; t.proof |= Proof.Heat; t.bite = 7; Gun(t, Ember, 200, 4, 8, 90, 6, 50); t.light = new Vector3(1, .65f, .25f); }),
        T("torreta", "Torreta olvidada", "Todavía tiene munición y órdenes", Ma, 2, 94, Gait.Stands, 14, 14, 0, t => { t.sees = 500; Gun(t, Bullet, 450, 6, 5, 110, 4, 0); }),
        T("dron_fuego", "Dron incendiario", "Quema de arriba hacia abajo", Ma, 2, 37, Gait.Flies, 9, 10, 130, t => { t.proof |= Proof.Heat; t.above = true; Gun(t, Flame, 80, 8, 4, 100, 7, 55); t.spills = Mat.Oil; t.amount = 40; t.light = new Vector3(1, .5f, .15f); }),
        T("dron_hielo", "Dron criogénico", "Congela lo que está mojado", Ma, 2, 37, Gait.Flies, 9, 10, 125, t => { Gun(t, Chill, 340, 1, 0, 110, 4, 150); t.spills = Mat.Freezing; t.amount = 40; t.light = new Vector3(.4f, .8f, 1); }),
        T("acaro_acido", "Ácaro corrosivo", "Muerde, y al morir se derrama", Pl, 2, 27, Gait.Crawls, 20, 10, 120, t => { t.bleeds = Mat.Acid; t.bite = 6; t.every = 40; t.proof = Proof.Acid; t.spills = Mat.Acid; t.amount = 45; t.pounces = true; t.light = new Vector3(.3f, .6f, .1f); }),
        T("acaro_chispa", "Ácaro eléctrico", "Cargado: cuidado con el agua y los metales", Pl, 2, 31, Gait.Crawls, 20, 10, 140, t => { t.bite = 4; t.every = 40; t.proof = Proof.Shock; t.shock = 16; t.pounces = true; t.light = new Vector3(.2f, .6f, .8f); }),
        T("acechador", "Acechador", "Espera quieto en el techo hasta que pasás", Pl, 2, 75, Gait.Crawls, 17, 13, 165, t => { t.bite = 10; t.every = 50; t.reach = 10; t.lies = t.pounces = t.stalks = t.silent = true; t.sees = 480; t.follows = 2400; }),
        T("hinchado", "Hinchado", "No lo revientes de cerca", Pl, 2, 82, Gait.Walks, 13, 25, 52, t => { t.bleeds = Mat.Acid; Host(t); t.bite = 7; t.spills = Mat.Acid; t.amount = 150; t.proof = Proof.Acid; t.brings = "larva"; Gun(t, Spit, 270, 3, 9, 130, 9, 0); }),
        T("infectado_blindado", "Infectado (soldado)", "La armadura todavía sirve", Pl, 2, 119, Gait.Walks, 11, 27, 85, t => { Host(t); t.bite = 9; t.pounces = t.rises = true; }),
        T("infectado_ardiente", "Infectado (ardiente)", "Nunca termina de quemarse", Pl, 2, 61, Gait.Walks, 10, 26, 110, t => { Host(t); t.bite = 6; t.tireless = true; t.burns = false; t.touches = Mat.Fire; t.proof = Proof.Heat; t.spills = Mat.Fire; t.amount = 40; t.light = new Vector3(1, .45f, .12f); t.pounces = true; t.follows = 3600; }),
        T("medusa", "Medusa de vacío", "Nada a empujones, se te arrima y te electrocuta", Ab, 2, 68, Gait.Flies, 13, 24, 70, t => { t.proof = Proof.Shock; t.swims = true; t.reach = 14; t.bite = 3; t.every = 120; t.light = new Vector3(.2f, .7f, .85f); }),
        T("golem_hielo", "Gólem (hielo)", "Enfría lo que toca. Tranquilo si lo dejan", St, 2, 153, Gait.Walks, 20, 40, 55, t => { t.bleeds = Mat.Snow; Golem(t); t.bite = 14; t.touches = Mat.Frost; t.proof = Proof.Cold; t.spills = Mat.Ice; t.amount = 260; t.light = new Vector3(.35f, .65f, .8f); }),
        // ---- level 3
        T("golem", "Gólem de escoria", "Escoria que volvió a levantarse", St, 3, 182, Gait.Walks, 22, 42, 52, t => { t.bleeds = Mat.SlagDust; Golem(t); t.bite = 20; t.spills = Mat.SlagDust; t.amount = 320; t.light = new Vector3(1, .4f, .1f); }),
        T("golem_cristal", "Gólem (cristal)", "Guarda carga, y la suelta de golpe", St, 3, 168, Gait.Walks, 22, 42, 56, t => { t.bleeds = Mat.DiamondDust; Golem(t); t.bite = 17; t.proof |= Proof.Shock; t.shock = 44; t.hoards = true; t.spills = Mat.Crystal; t.amount = 280; t.light = new Vector3(.6f, .5f, 1); }),
        T("soldado_llamas", "Soldado (lanzallamas)", "Limpia pasillos", Co, 3, 112, Gait.Walks, 11, 27, 95, t => { Trooper(t); t.proof = Proof.Heat; t.burns = false; Gun(t, Flame, 95, 14, 3, 90, 8, 50); t.blast = 25; t.spills = Mat.Oil; t.amount = 60; }),
        T("soldado_franco", "Soldado (francotirador)", "Un punto rojo, y después nada", Co, 3, 67, Gait.Walks, 10, 27, 95, t => { Trooper(t); t.sees = 620; Gun(t, Long, 520, 1, 0, 190, .6f, 320); }),
        T("demoledor", "Demoledor", "Granadas en arco, por encima de lo que te cubre", Co, 3, 154, Gait.Walks, 13, 29, 80, t => { Trooper(t); Gun(t, Grenade, 320, 2, 22, 150, 4, 170); }),
        T("escupidor", "Escupidor", "Su saliva atraviesa el casco", Pl, 3, 112, Gait.Walks, 22, 18, 75, t => { t.bleeds = Mat.Acid; t.claws = true; t.leap = 16; t.bite = 8; t.proof = Proof.Acid; Gun(t, Spit, 280, 2, 18, 120, 5, 130); t.spills = Mat.Acid; t.amount = 110; t.light = new Vector3(.45f, .8f, .2f); }),
        T("escupidor_brasa", "Escupidor (brasas)", "Lleva un horno adentro", Pl, 3, 126, Gait.Walks, 22, 18, 75, t => { t.claws = true; t.leap = 16; t.bite = 8; t.proof = Proof.Heat; t.burns = false; Gun(t, Coal, 290, 1, 0, 110, 5, 130); t.spills = Mat.Lava; t.amount = 60; t.light = new Vector3(1, .5f, .15f); }),
        T("segador", "Segador", "Cuando lo oís ya saltó", Pl, 3, 133, Gait.Walks, 12, 31, 190, t => { t.claws = true; t.follows = 1500; t.leap = 110; t.bite = 15; t.every = 46; t.reach = 13; t.pounces = t.silent = true; t.hears = 420; }),
        T("ciempies", "Ciempiés de veta", "Cava la tierra blanda y sale debajo tuyo", Pl, 3, 154, Gait.Crawls, 34, 9, 125, t => { t.bite = 11; t.reach = 8; t.digs = t.under = t.trails = true; }),
        T("sabueso_alfa", "Desbocado (guía)", "Se tragó a uno más. Cuando corre, los demás lo siguen", Pl, 3, 105, Gait.Walks, 26, 20, 215, t => { t.claws = true; t.bite = 12; t.every = 50; t.follows = 1500; t.leap = 96; t.pounces = t.calls = true; t.hears = 420; }),
        T("acechador_velo", "Acechador (velo)", "Casi no se ve hasta que ataca", Pl, 3, 84, Gait.Crawls, 17, 13, 175, t => { t.bite = 14; t.every = 50; t.reach = 10; t.lies = t.pounces = t.veiled = t.stalks = t.silent = true; t.sees = 480; t.follows = 2400; }),
        T("minero", "Obrero minero", "Perfora hasta llegar. No distingue roca de carne", Ma, 3, 224, Gait.Walks, 19, 34, 70, t => { t.leap = 0; t.bite = 18; t.every = 40; t.reach = 13; t.digs = t.drills = true; t.light = new Vector3(1, .9f, .6f); }),
        T("dron_asedio", "Dron de asedio", "Dos misiles que doblan esquinas", Ma, 3, 84, Gait.Flies, 11, 10, 100, t => { Gun(t, Missile, 450, 2, 16, 190, 10, 200); t.blast = 22; t.light = new Vector3(1, .3f, .15f); }),
        T("torreta_laser", "Torreta láser", "Corta lo que tenga delante", Ma, 3, 119, Gait.Stands, 14, 14, 0, t => { t.sees = 500; Gun(t, Laser, 450, 1, 0, 105, 1, 0); t.light = new Vector3(.2f, .75f, .9f); }),
        T("coro", "El coro", "Seis bocas y una sola voz", Ab, 3, 182, Gait.Flies, 18, 30, 48, t => { t.bite = 10; t.reach = 46; t.every = 150; t.shoves = 6; t.calls = true; t.brings = "deriva"; t.light = new Vector3(.35f, .2f, .45f); }),
        T("prisma", "Entidad prismática", "Un rayo te busca y cuatro salen a cualquier lado. Los tuyos te los devuelve por triplicado", Ab, 3, 210, Gait.Flies, 22, 40, 52, t => { t.bleeds = Mat.DiamondDust; t.proof = Proof.Cold | Proof.Shock; t.refracts = true; t.locks = 30; t.rays = 4; Gun(t, Prism, 440, 1, 0, 90, 0, 170); t.spills = Mat.Crystal; t.amount = 160; t.light = new Vector3(.55f, .5f, .7f); }),
        T("espejo", "Espectro espejo", "Devuelve lo que le tirás a la cara", Ab, 3, 196, Gait.Flies, 20, 44, 62, t => { t.bleeds = Mat.DiamondDust; t.bite = 11; t.reflects = true; t.locks = 32; Gun(t, Glare, 440, 1, 0, 130, 0, 190); t.spills = Mat.Glass; t.amount = 60; t.light = new Vector3(.4f, .55f, .7f); }),
        // ---- level 4
        T("leviatan", "Leviatán de esporas", "Todo cae hacia él", Ab, 4, 525, Gait.Flies, 44, 44, 30, t => { t.bite = 21; t.reach = 18; t.every = 110; t.shoves = 7; t.pulls = 190; t.sheds = Mat.Pollen; Gun(t, Spore, 420, 6, 9, 170, 40, 0); t.brings = "larva"; t.broods = 420; t.light = new Vector3(.65f, .35f, .6f); }),
        T("verdugo", "Verdugo", "Exotraje pesado. La Compañía lo manda cuando no quiere testigos", Co, 4, 325, Gait.Walks, 17, 36, 72, t => { Trooper(t); t.leap = 20; t.breathes = t.burns = false; t.bite = 17; t.shoves = 4; Gun(t, Heavy, 460, 16, 4, 130, 5, 140); }),
        T("tanque", "Tanque araña", "Artillería con patas", Ma, 4, 475, Gait.Walks, 46, 30, 62, t => { t.leap = 0; t.bite = 18; t.shoves = 6; Gun(t, Shell, 500, 1, 0, 170, 2, 210); t.blast = 62; t.light = new Vector3(1, .25f, .15f); }),
        T("madre", "Madre de la plaga", "Todo lo que muerde salió de ella", Pl, 4, 425, Gait.Walks, 40, 26, 38, t => { t.bleeds = Mat.Acid; t.leap = 0; t.bite = 20; t.reach = 14; t.brings = "acaro"; t.broods = 260; t.spills = Mat.Acid; t.amount = 200; t.light = new Vector3(.5f, .4f, .15f); }),
        T("espera", "El que espera", "Solo se mueve cuando no lo mirás", Ab, 4, 275, Gait.Walks, 10, 52, 210, t => { t.claws = true; t.leap = 60; t.bite = 31; t.every = 60; t.reach = 24; t.waits = true; t.sees = 600; }),
        T("ojo", "Ojo de la señal", "Lo que venís siguiendo también te mira", Ab, 4, 375, Gait.Flies, 26, 26, 42, t => { t.sees = 560; Gun(t, Gaze, 480, 10, 6, 220, 2, 220); t.brings = "deriva"; t.broods = 600; t.light = new Vector3(.6f, .35f, .85f); }),
        T("golem_magma", "Gólem (magma)", "Lo que pisa se funde", St, 4, 300, Gait.Walks, 25, 48, 54, t => { t.bleeds = Mat.Lava; Golem(t); t.bite = 27; t.warms = 125; t.spills = Mat.Lava; t.amount = 300; t.light = new Vector3(1, .55f, .15f); }),
        // ---- level 5
        T("catedral", "Catedral ancestral", "No se mueve. Hace siglos que espera que vayas", Ab, 5, 1125, Gait.Stands, 70, 96, 0, t => { t.sees = 520; t.bite = 28; t.reach = 70; t.every = 130; t.shoves = 9; t.brings = "deriva"; t.broods = 520; t.light = new Vector3(.7f, .25f, .5f); }),
        T("golem_uranio", "Gólem (uranio)", "Estar cerca ya hace daño", St, 4, 275, Gait.Walks, 23, 44, 52, t => { Golem(t); t.bite = 21; t.spills = Mat.Uranium; t.amount = 200; t.shock = 0; t.light = new Vector3(.4f, .9f, .25f); }),
    };
    public static ActorType Of(string id) => Array.Find(All, t => t.id == id);
    public static readonly string[] Sides = { "Carroñeros", "Compañía", "Máquinas", "Plaga", "Abismo", "Piedras" };

    // who fights whom. The abyss leaves alone what the plague has taken; the stones, all who do not come near or hurt them; and nobody his own
    public static bool Foes(Faction a, Faction b) => a != b && !(a is Pl or Ab && b is Pl or Ab);
}
