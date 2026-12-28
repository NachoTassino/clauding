using System;
using System.Collections.Generic;
using Core;
using Engine;
using Random = Engine.Random;
using Vector2 = Engine.Vector2;
using Vector3 = Engine.Vector3;

// What only one or two of those who act do, each by a field of its row of the same name (see ActorType, and CRIATURAS.md): what a blow is of and how much of it each takes, who it goes after when it is not by its side, and the tricks one by one.
// Actors.Step asks Tricks for each of them, whatever state it is in; Acts asks Does first, that does all of its step, and Wants, that only changes where it goes
public partial class Actors
{
    // ---- of what a blow is, and what of it is left for who gets it
    public static Proof Kind_(Projectile p) =>
        p.frees == Mat.Fire || p.trails == Mat.Fire || p.ray == Projectile.Ray.Heat ? Proof.Heat : p.frees == Mat.Frost || p.ray == Projectile.Ray.Frost || p.spills == Mat.Freezing ? Proof.Cold : p.frees == Mat.Spark || p.ray == Projectile.Ray.Arc || p.hums > 0 || p.look == Projectile.Look.Bolt ? Proof.Shock
        : p.spills is Mat.Acid or Mat.AcidVapour or Mat.Molecular ? Proof.Acid : p.frees == Mat.Plasma || p.cuts > 0 ? Proof.Plasma : p.eats > 0 ? Proof.None : p.blast > 0 ? Proof.Blast : Proof.Shots;
    static float Takes(Actor a, Proof of, bool all = true) => of == Proof.None ? 1 : (((all ? a.type.proof : a.type.proof & ~Touched) | a.ward) & of) != 0 ? 0 : ((a.type.tough & of) != 0 ? .5f : 1) * ((a.type.weak & of) != 0 ? a.type.bane : 1);
    // (those of before that bear fire, acid, electricity or cold bear to touch it, not to be shot with it)
    const Proof Touched = Proof.Heat | Proof.Acid | Proof.Shock | Proof.Cold;
    int Bears(Actor a, int much, Proof of, Actor by, bool his)
    {
        var t = a.type; if (a.melting > 0) return 0; if (a.guarded > 0 && ((of | a.felt) & (Proof.Shock | Proof.Plasma)) == 0) { if (a.age % 4 == 0) app.shots.Ring(a.Middle, Math.Max(a.W, a.H) / 2 + 4, 0x7fd8ff); Told(a, his); return 0; }
        float takes = Takes(a, of, t.pure); if (takes == 0) { if (a.flash == 0) for (int k = 0; k < 5; k++) app.exhaust.Spark(a.Middle + new Vector2(Random.Range(-.5f, .5f) * a.W, Random.Range(-.4f, .4f) * a.H), new Color(.7f, .72f, .8f), new Color(.2f, .2f, .3f)); Told(a, his); return 0; }
        much = Mathf.CeilToInt(much * takes * (a.open > 0 ? 2 : 1)); if (t.adapts && of != Proof.None && a.ward != of) { a.ward = of; app.shots.Ring(a.Middle, a.H / 2 + 6, Hues(of)); }
        if (a.armour > 0 && ((of | a.felt) & (Proof.Shock | Proof.Plasma)) == 0) { int kept = Math.Min(much, Mathf.CeilToInt(a.armour)); a.armour = Mathf.Max(0, a.armour - kept); much -= kept; if (kept > 0) { if (a.flash == 0) a.flash = 4; app.exhaust.Spark(a.Middle, new Color(1, .8f, .4f), new Color(.5f, .3f, .1f)); Told(a, his); } }
        return much;
    }
    static uint Hues(Proof of) => of switch { Proof.Heat => 0xff7a2a, Proof.Acid => 0xa0ff40, Proof.Shock => 0x7fd8ff, Proof.Cold => 0xd0f0ff, Proof.Plasma => 0xd070ff, Proof.Blast => 0xffd070, _ => 0xc8c8d8 };
    // what does nothing to it, it notices all the same
    void Told(Actor a, bool his) { if (!his || !There) return; a.wronged = true; a.calm = 900; a.heed = Him; a.since = 0; if (!a.Busy) { a.him = true; a.way = null; a.state = Actor.State.Hunts; } }
    int Blasted(Actor a, int blow, float dx)
    {
        if (a.guarded > 0 || a.melting > 0) return 0; float k = Takes(a, Proof.Blast); if (a.type.fronted) k *= -dx * a.facing > 0 ? .12f : 2; else if (a.type.wards && -dx * a.facing > 0) k *= .4f; if (a.type.adapts && k > 0 && blow > 0) a.ward = Proof.Blast; return Mathf.CeilToInt(blow * k);
    }
    public static bool Foes(Actor a, Actor b) => a != b && !a.ghost && !b.ghost && (a.wild || b.wild ? a.mate != b && b.mate != a : ActorType.Foes(a.type.side, b.type.side));
    void Wards(Actor a, Vector2 at) { a.flash = 0; for (int k = 0; k < 4; k++) app.exhaust.Spark(at, new Color(1, .85f, .5f), new Color(.6f, .35f, .1f)); if (a.age % 3 == 0) app.Noise("impacto", at, .5f); Told(a, true); }
    // its front is all it has: it takes its time to turn it
    static void Faces(Actor a, int way) { if (way == a.facing) { a.turning = 0; return; } int slow = a.type.fronted ? 90 : a.type.wards ? 30 : 0; if (++a.turning <= slow) return; a.turning = 0; a.facing = way; }

    // ---- those that are not there
    void Fades(Actor a) { if (a.Dead) return; for (int k = 0; k < 16; k++) app.exhaust.Spark(a.Middle + new Vector2(Random.Range(-.5f, .5f) * a.W, Random.Range(-.5f, .5f) * a.H), new Color(.75f, .5f, .9f), new Color(.2f, .1f, .3f)); a.state = Actor.State.Dead; a.still = Lies; a.body = null; a.him = false; a.foe = null; }

    bool Near(Actor a, Actor b, float by) => (a.Middle - b.Middle).sqrMagnitude < by * by;
    Actor Closest(Actor a, float by, Predicate<Actor> which) { Actor best = null; float least = by; foreach (var b in list) { if (b == a || !which(b)) continue; float far = (b.Middle - a.Middle).magnitude; if (far < least) (least, best) = (far, b); } return best; }
    // one who died whole, whom something else can use: of the size of a man, and only once
    static bool Usable(Actor b) => b.Dead && !b.risen && !b.ghost && b.body != null && b.rising == 0 && b.type != His && b.type.gait == Gait.Walks && b.type.box.h is > 18 and < 38 && b.type.side is Faction.Company or Faction.Scavengers or Faction.Plague && b.still < Lies - 200 && b.body.Entire;

    // ---- every step, whatever it is doing. True: that was all of it
    bool Tricks(Actor a)
    {
        var t = a.type; if (a.led > 0) a.led--; if (a.scared > 0) a.scared--; if (a.guarded > 0) a.guarded--; a.felt = Proof.None;
        if (a.ghost && (a.age > 640 || a.mate == null || a.mate.Dead)) { Fades(a); return true; } if (a.on > 0) { Sucks(a); return true; }
        if (a.melting > 0) { if (++a.melting > t.melts) { a.melting = 0; Kill(a); return true; } if (a.melting % 20 == 1) app.Noise("enemigo_alerta", a.Middle, .9f); if (a.melting % 2 == 0) app.exhaust.Spark(a.Middle, new Color(1, .95f, .7f), new Color(1, .4f, .1f)); }
        if (t.leads > 0 && a.age % 10 == 0) foreach (var b in list) if (b != a && !b.Dead && !b.wild && b.type.side == t.side && Near(a, b, t.leads)) b.led = 14;
        if (t.links && a.age % 8 == 0) { int n = 0; foreach (var b in list) if (b != a && !b.Dead && !b.type.links && b.type.side == t.side && n < 4 && Near(a, b, 240)) { b.guarded = 12; b.node = a; n++; } }
        if (t.parts == null && a.mate != null && a.mate.type.parts == t.id && a.mate.Dead) { Kill(a); return true; }
        if (t.turns > 0) Turns(a); if (t.pairs) Joins(a); if (t.bends) Bends(a); if (t.plates && a.age % 6 == 0) Plates(a); if (a.fails > 0) Fails(a);
        if (t.raises) { if (There && a.Off(Him) < 46 && !he.Safe && a.age % 3 == 0) he.stains.Add(Core.Stain.Toxic, .012f); if (a.age % 3 == 0) foreach (var b in list) if (!b.Dead && Foes(a, b) && b.type.side is Faction.Company or Faction.Scavengers && b.Off(a.Middle) < 60) b.stains.Add(Core.Stain.Toxic, .012f); if (a.age % 200 == 60) Raises(a); }
        if (t.seeds && a.grounded && ++a.sown > 230) { a.sown = 0; if (!app.Lays(Mathf.FloorToInt(a.x), Mathf.FloorToInt(a.y))) Add(ActorType.Of("larva"), new Vector2(a.x - a.facing * 8, a.y + 1)); }
        if (t.mines && a.Busy && a.since < 200 && ++a.sown > 150) { int n = 0; foreach (var s in app.shots.list) if (s.by == a) n++; a.sown = 0; if (n < 5) app.shots.Launch(grid, a.Middle, new Vector2(Random.Range(-.3f, .3f), -1).normalized, a.H * .5f + 2, ActorType.Laid, 1, null, a); }
        if (t.dreams > 0 && a.him && a.since < 90 && a.age % 45 == 0) Dreams(a);
        return false;
    }

    // ---- all of its step, for what it is doing. True: nothing else this time
    internal const int Opens = 110;
    bool Does(Actor a)
    {
        var t = a.type; if (a.open > 0) { a.open--; a.vx *= .85f; Fall(a); return true; } if (a.roll > 0) { Rolls(a); return true; } if (t.echoes) { Echo(a); return true; }
        if (t.rides && Closest(a, 460, Usable) is Actor host) { var at = host.body.Middle; if ((at - a.Middle).magnitude < 14) Rides(a, host); else Heads(a, at, 1.2f); return true; }
        if (t.mends && !(a.him && a.since < 26 && (Him - a.Middle).magnitude < 50) && Closest(a, 340, b => Usable(b) && b.type.side == t.side) is Actor down)
        {
            var at = down.body.Middle; if (Mathf.Abs(at.x - a.x) > 15 || Mathf.Abs(at.y - a.y) > 34) { a.tending = 0; Heads(a, at, 1.15f); return true; } a.vx *= .6f; Fall(a); a.facing = at.x >= a.x ? 1 : -1;
            if (++a.tending % 8 == 0) { app.exhaust.Spark(at + new Vector2(Random.Range(-8f, 8f), 2), new Color(.6f, 1, .7f), new Color(.1f, .5f, .3f)); if (a.tending % 24 == 0) app.shots.Arc(Hand(a), at, 0x7dffb0); } if (a.tending > 90) { a.tending = 0; down.into = null; Rises(down); down.risen = true; } return true;
        }
        if (t.fixes)
        {
            var broken = Closest(a, 520, b => !b.Dead && !b.type.fixes && b.type.side == t.side && b.life < b.type.life * .97f && b.melting == 0); var with = broken ?? Closest(a, 420, b => !b.Dead && !b.type.fixes && b.type.side == t.side); if (with == null) return false;
            float far = with.Off(a.Middle); if (far > 30) Heads(a, with.Middle + new Vector2(Mathf.Sin(a.id) * 20, with.H * .5f + 12), 1); else { Fly(a, new Vector2(Mathf.Sin(a.age * .05f + a.id), Mathf.Cos(a.age * .07f)) * .4f, t.speed / 60); a.facing = with.x > a.x ? 1 : -1; }
            if (broken != null && far <= 42 && a.age % 10 == 0) { broken.life = Mathf.Min(broken.type.life, broken.life + 3); app.shots.Arc(a.Middle, broken.Middle, 0xffc860); } return true;
        }
        if (t.lifts && Lifts(a)) return true;
        return false;
    }
    void Heads(Actor a, Vector2 to, float pace) { var way = a.held > 0 ? default : Steer(a, to); float speed = a.type.speed / 60 * pace; if (a.type.gait == Gait.Flies) Fly(a, way, speed); else if (a.Crawls) Crawl(a, way, speed); else Walk(a, way, speed); Room(a); }

    // ---- where it goes, changed
    void Wants(Actor a, Vector2 goal, float off, bool sees, ref Vector2? to, ref float pace)
    {
        var t = a.type; if (t.melts > 0) pace *= a.melting > 0 ? 1.9f : 1 + 1.1f * (1 - a.life / t.life);
        if (a.mate != null && a.mate.type.parts == t.id) { var own = a.mate.Middle; float s = a.age * .035f + a.id; if (a.state != Actor.State.Hunts || (goal - own).magnitude > 130 || (own - a.Middle).magnitude > 130) to = own + new Vector2(Mathf.Cos(s), Mathf.Sin(s)) * 34; }
        else if (a.mate != null && a.mate.type.pet == t.id && !a.wild) { if ((a.mate.Middle - a.Middle).magnitude > 88) (to, pace) = (a.mate.Middle, .8f); }
        if (a.state != Actor.State.Hunts) return;
        if (t.flanks && sees) { int side = Math.Abs(a.id / 7919) % 3 - 1; to = goal + new Vector2(side * t.keeps + Mathf.Sin(a.age * .02f) * 16, side == 0 ? 110 : 62); }
        if (t.pairs && a.mate != null && !a.mate.Dead && off < 240) to = goal + new Vector2(a.id < a.mate.id ? 62 : -62, 0);
        if (t.side == Faction.Company && t.Fires && !t.wards && t.gait == Gait.Walks && !a.wild && off > 70 && a.age % 200 < 150 && Closest(a, 130, b => !b.Dead && b.type.wards && b.state == Actor.State.Hunts && b.him == a.him && b.foe == a.foe) is Actor wall && Mathf.Abs(wall.y - a.y) < 20) to = new Vector2(wall.x - wall.facing * 24, a.Middle.y);
        if (t.saps && !sees) { if (Clear(a.Middle, a.Middle + (goal - a.Middle).normalized * 34)) to = goal; else to = null; }
        if (t.plates && a.armour < 60) { if (a.age % 40 == a.id % 40) { a.want = null; for (int k = 0; k < 60 && a.want == null; k++) { int x = Mathf.FloorToInt(a.x) + Random.Range(-130, 131), y = Mathf.FloorToInt(a.y) + Random.Range(-50, 70); if (grid.In(x, y) && Scrap(x, y)) a.want = new Vector2(x, y); } } if (a.want is Vector2 scrap && off > 40) to = scrap; }
        if (t.rolls && sees && a.grounded && a.cool <= 0 && off is > 34 and < 320 && Mathf.Abs(goal.y - a.Middle.y) < 34) { a.roll = 110; a.facing = goal.x > a.x ? 1 : -1; app.Noise("enemigo_alerta", a.Middle, .8f); }
    }

    // ---- the Company
    void Fired(Actor a, Vector2 from, Vector2 way)
    {
        var t = a.type; if (t.saps) a.scared = 70; if (t.rifts == 0 || ++a.shots % t.rifts != 0) return; for (int k = 0; k < 6; k++) { var at = from + way * (30 + k * 12); if (Add(ActorType.Of("deriva"), at) is not Actor b) continue; b.held = 12; b.wild = true; app.shots.Ring(b.Middle, 22, 0xb47dff); app.Noise("enemigo_alerta", at); return; }
    }
    // what comes at it goes by, till it has had enough of them; and then, or now and then, it is somewhere else
    void Bends(Actor a)
    {
        if (a.spent > 0 && a.age % 55 == 0) a.spent--; bool tired = a.spent >= 6; if (!tired) foreach (var s in app.shots.list)
        {
            if (s.by == a || s.stuck || s.kind.cuts > 0 || s.kind.Stays || s.by != null && !Foes(s.by, a) || s.through != null && s.through.Contains(a)) continue; var d = a.Middle - s.at; if (d.sqrMagnitude > 46 * 46 || Vector2.Dot(d, s.speed) <= 0) continue;
            float turn = (d.x * s.speed.y - d.y * s.speed.x > 0 ? 1 : -1) * .75f, now = Mathf.Atan2(s.speed.y, s.speed.x) + turn; s.speed = new Vector2(Mathf.Cos(now), Mathf.Sin(now)) * s.speed.magnitude; (s.through ??= new HashSet<object>()).Add(a); app.shots.Ring(s.at, 8, 0xb47dff); if (++a.spent >= 6) break;
        }
        if (!a.Busy || !(a.spent >= 6 && !tired) && (a.age + a.id) % 460 != 0) return; for (int k = 0; k < 40; k++) { var at = new Vector2(a.x + Random.Range(-170f, 170f), a.y + Random.Range(-60f, 90f)); if (Mathf.Abs(at.x - a.x) < 50 || !Fits(a, at.x, at.y) || !grid.In((int)at.x, (int)at.y - 30)) continue; for (int d = 0; d < 60 && Fits(a, at.x, at.y - 1); d++) at.y--; app.shots.Ring(a.Middle, 24, 0xb47dff); (a.x, a.y) = (at.x, at.y); a.vx = a.vy = 0; a.way = null; app.shots.Ring(a.Middle, 24, 0xe0c0ff); app.Noise("laser", a.Middle, .6f); return; }
    }
    // (as Clear, but what is an object is no wall)
    bool Past(Vector2 from, Vector2 to) { var d = to - from; int n = Mathf.CeilToInt(d.magnitude / 2); for (int k = 1; k < n; k++) { int x = Mathf.FloorToInt(from.x + d.x * k / n), y = Mathf.FloorToInt(from.y + d.y * k / n); if (Stands(x, y) && !grid.Holds(x, y)) return false; } return true; }
    const float Fast = 36;      // m/s at which it throws them
    bool Lifts(Actor a)
    {
        var t = a.type; if (a.fails > 0) { a.vx *= .8f; Fall(a); return true; } var goal = Goal(a); bool sees = a.Busy && a.since < 40; var all = app.bodies.list;
        if (a.load == null)
        {
            if (!sees || a.cool > 0 || a.state != Actor.State.Hunts || a.Off(goal) > t.range) return false; float least = 150; foreach (var b in all) { if (b.Still || b.hung || b.cells.Count is < 30 or > 1100) continue; float far = (app.bodies.Middle(b) - a.Middle).magnitude; if (far < least && Past(a.Middle, app.bodies.Middle(b))) (least, a.load) = (far, b); } a.tending = 0; if (a.load == null) return false;
        }
        var it = a.load; if (!all.Contains(it) || !sees || a.tending > 160) { a.load = null; a.cool = 60; return false; }
        var at = app.bodies.Middle(it); var over = a.Middle + new Vector2(a.facing * 6, a.H * .5f + (it.y1 - it.y0) * .5f + 8); a.facing = goal.x >= a.x ? 1 : -1; a.vx *= .7f; Fall(a); a.tending++; it.physics.awake = true; var d = over - at; it.physics.linearVelocity = d.normalized * Mathf.Min(16, d.magnitude * .4f) + new Vector2(0, .6f); if (a.age % 3 == 0) app.shots.Arc(Hand(a), at, 0xa98cff);
        if (a.tending < 46 || d.magnitude > 26 || !Past(at, goal)) return true; a.load = null; a.cool = t.wait; if (Random.value < .2f) { a.fails = 150; app.Noise("enemigo_alerta", a.Middle); return true; } var way = goal - at; way.y += Mathf.Abs(way.x) * .09f; it.physics.linearVelocity = way.normalized * Fast; app.Noise("tirar", at, .8f); return true;
    }
    // and when it goes wrong, all of it comes to him
    void Fails(Actor a)
    {
        const float Far = 170; a.fails--; var m = a.Middle; if (There) { var d = m - Him; float far = d.magnitude; if (far < Far && far > 14) he.Drawn += d.x / far * (1 - far / Far) * 1.8f; }
        foreach (var b in app.bodies.list) { if (b.Still || b.hung) continue; var d = m - app.bodies.Middle(b); float far = d.magnitude; if (far > Far || far < 6) continue; b.physics.linearVelocity += d / far * 1.5f; b.physics.awake = true; }
        foreach (var b in list) if (b != a && !b.Dead && b.on == 0 && b.type.gait != Gait.Stands && Near(a, b, Far)) b.vx += Mathf.Sign(m.x - b.x) * .12f * Heft(b); if (a.age % 12 == 0) app.shots.Ring(m, 40 + a.age % 36, 0xa98cff); if (a.fails == 0) Hurt(a, a.type.life / 6, null, false);
    }

    // ---- the abyss
    // under the share of its life at which it turns into something else; and what comes off it, at each quarter
    void Changes(Actor a)
    {
        var t = a.type; if (a.life <= 0) return; if (t.becomes != null && a.life < t.life * t.becomesAt) { a.type = ActorType.Of(t.becomes); a.life = a.type.life; a.wild = true; a.left = a.strike = 0; a.cool = 50; app.shots.Ring(a.Middle, 60, 0xb47dff); app.Noise("enemigo_alerta", a.Middle, 1.4f); return; }
        if (t.parts == null) return; int gone = Math.Min(3, (int)((1 - a.life / t.life) * 4)); while (a.shots < gone) { a.shots++; if (Add(ActorType.Of(t.parts), a.Middle) is Actor b) { b.mate = a; b.facing = a.facing; b.him = a.him; b.foe = a.foe; b.state = a.state; b.since = 0; } }
    }
    // one that goes through the rock is held by nothing but the edges of the world
    bool Within(Actor a, float x, float y) { int cx = Mathf.FloorToInt(x), cy = Mathf.FloorToInt(y + a.H * .5f); return cx > a.W && cy > a.H && cx < grid.W - a.W && cy < grid.H - a.H && !app.Veiled(cx, cy); }
    bool Open(Actor a, float x, float y) { int x0 = Mathf.FloorToInt(x - a.W * .5f), y0 = Mathf.FloorToInt(y); if (x0 < 1 || y0 < 1 || x0 + a.W >= grid.W || y0 + a.H >= grid.H) return false; for (int v = 0; v < a.H; v += 2) for (int u = 0; u < a.W; u += 2) if (Stands(x0 + u, y0 + v)) return false; return true; }
    // (what is left of it has to have where to fall)
    void Outside(Actor a) { if (Open(a, a.x, a.y)) return; for (int r = 4; r < 90; r += 4) for (int k = 0; k < 16; k++) { float s = k * .3927f, x = a.x + Mathf.Cos(s) * r, y = a.y + Mathf.Sin(s) * r; if (Open(a, x, y)) { (a.x, a.y) = (x, y); return; } } }

    // what he did, step by step, for the last four seconds
    struct Moment { public Vector2 at; public int facing; public float aim; public bool there; public List<(Vector2 from, float angle, Thrown what)> fired; }
    const int Behind_ = 240; readonly Moment[] past = new Moment[Behind_]; int now; readonly Dictionary<Projectile, Projectile> paler = new Dictionary<Projectile, Projectile>();
    void Recalls() { now = (now + 1) % Behind_; var aim = app.Aim; int f = aim.x >= 0 ? 1 : -1; past[now] = new Moment { at = new Vector2(he.X + Player.Wide * .5f, he.Y), facing = f, aim = Mathf.Atan2(aim.y, Mathf.Abs(aim.x)) * Mathf.Rad2Deg, there = There }; }
    public void Heard(Vector2 from, float angle, Thrown what) { if (past[now].there) (past[now].fired ??= new List<(Vector2, float, Thrown)>()).Add((from, angle, what)); }
    void Echo(Actor a)
    {
        var p = past[(now + 1) % Behind_]; if (!a.him || !There || !p.there) { a.traced = -1; a.vx = a.vy = 0; return; } var d = p.at - new Vector2(a.x, a.y); float far = d.magnitude;
        if (a.traced < 0 || far > 40) { a.traced = -1; float fast = Mathf.Min(far, 3.4f); if (far > 0) { a.x += d.x / far * fast; a.y += d.y / far * fast; a.vx = d.x / far * fast; a.facing = d.x > 0 ? 1 : -1; } a.stride += fast; if (far < 8) { a.traced = 1; app.shots.Ring(a.Middle, 26, 0x9fd0ff); app.Noise("enemigo_alerta", a.Middle, .8f); } return; }
        a.x = p.at.x; a.y = p.at.y; a.vx = d.x; a.vy = d.y; a.stride += Mathf.Abs(d.x); a.facing = p.facing; a.aim = Mathf.Clamp(p.aim, -60, 60); if (Gap(a) < 2 && a.cool <= 0) { a.cool = a.type.every; he.Struck(a.type.bite, Mathf.Sign(Him.x - a.x) * 1.5f, .6f, true); app.Noise("enemigo_ataque", a.Middle, .7f); }
        if (p.fired == null) return; foreach (var (from, angle, what) in p.fired) app.shots.Launch(grid, from, angle, 12, Paler(what), a); app.Noise("disparo", a.Middle, .5f);
    }
    // (it does half of what he does; and of what it lets go, no more than he can bear)
    Thrown Paler(Thrown t) { if (!paler.TryGetValue(t.what, out var p)) { p = t.what.Weaker(); paler[t.what] = p; } return new Thrown { what = p, turn = t.turn, speed = t.speed, then = t.then?.ConvertAll(Paler) }; }

    // about it all falls upwards: he, and what is loose
    void Turns(Actor a)
    {
        float r = a.type.turns; var m = a.Middle; if (There && (Him - m).sqrMagnitude < r * r) he.Upside = true; foreach (var b in app.bodies.list) { if (b.Still || b.hung || (app.bodies.Middle(b) - m).sqrMagnitude > r * r) continue; b.physics.linearVelocity += new Vector2(0, 2 * 35f / 60); b.physics.awake = true; }
        if (a.age % 2 != 0) return; float s = Random.value * 6.28f, far = Mathf.Sqrt(Random.value) * r; var at = m + new Vector2(Mathf.Cos(s), Mathf.Sin(s)) * far; if (!Stands((int)at.x, (int)at.y)) app.exhaust.Drop(at, new Vector2(0, 1.6f), new Color(.45f, .75f, .85f));
    }

    // ---- the plague
    void Stings(Actor a) { if (a.type.venom > 0 && !he.Safe) he.stains.Add(Core.Stain.Toxic, a.type.venom); }
    bool Clings(Actor a) { int n = 0; foreach (var b in list) if (b.on > 0) n++; if (n > 2 || he.Safe || he.Submerged > .25f) return false; a.on = 1; a.onX = Random.Range(0, Player.Wide - 1); a.onY = Random.Range(5, Math.Max(6, he.High - 7)); a.vx = a.vy = 0; return true; }
    void Sucks(Actor a)
    {
        if (!There) { a.on = 0; return; } a.x = he.X + a.onX; a.y = he.Y + Math.Min(a.onY, he.High - 5); a.face = 0; a.tilt = a.onX < Player.Wide / 2 ? 90 : -90; a.facing = 1; if (he.Submerged > .25f) { Drops_(a, a.onX < 5 ? -1 : 1); return; }
        if (++a.on % 45 == 0) { he.Struck(a.type.bite, 0, 0); a.life = Mathf.Min(a.type.life, a.life + 3); a.strike = Blow; } if (a.strike > 0) a.strike--;
    }
    void Drops_(Actor a, int way) { a.on = 0; a.vx = way * 3.2f; a.vy = 1.8f; a.held = 16; a.pounced = 170; a.lunge = 0; for (int up = 0; up < 12 && !Fits(a, a.x, a.y); up++) a.y++; Hurt(a, 5, null, true); }
    void Rides(Actor a, Actor host)
    {
        var at = host.body.Middle; var t = ActorType.Of("heredero"); var b = new Actor { type = t, x = at.x, y = at.y - 4 }; for (int up = 0; up < 50 && !Fits(b, b.x, b.y); up++) b.y++; host.risen = true; if (!Fits(b, b.x, b.y)) return;
        host.still = Lies; Bleed(host, at, new Vector2(0, 1), 12); a.type = t; a.life = t.life * .5f; (a.x, a.y) = (b.x, b.y); a.face = 0; a.tilt = 0; a.vx = a.vy = 0; a.way = null; a.cool = 40; a.strike = a.lunge = a.held = 0; app.Noise("enemigo_alerta", at);
    }
    void Raises(Actor a)
    {
        int n = 0; foreach (var b in list) if (!b.Dead && b.risen && Near(a, b, 400)) n++; if (n > 5 || Closest(a, 260, Usable) is not Actor down) return; down.into = down.type.side == Faction.Plague ? null : Infected(down.type); Rises(down); down.risen = true; app.shots.Arc(a.Middle, down.body.Middle, 0xa8d060);
    }
    static ActorType Infected(ActorType was) => ActorType.Of(was.side == Faction.Company && was.level > 1 ? "infectado_blindado" : "infectado");
    static readonly string[] Dreamt = { "infectado", "sabueso", "segador", "infectado", "sabueso_alfa" };
    void Dreams(Actor a)
    {
        int n = 0; foreach (var b in list) if (b.ghost && b.mate == a && !b.Dead) n++; if (n >= a.type.dreams) return; for (int k = 0; k < 12; k++) { var at = new Vector2(Him.x + (Random.value < .5f ? -1 : 1) * Random.Range(80f, 210f), he.Y + Random.Range(-10f, 40f)); if (!grid.In((int)at.x, (int)at.y) || Stands((int)at.x, (int)at.y + 10)) continue; if (Add(ActorType.Of(Dreamt[Random.Range(0, Dreamt.Length)]), at) is not Actor b) continue; b.ghost = true; b.mate = a; b.him = true; b.heed = Him; b.since = 0; b.state = Actor.State.Hunts; b.facing = Him.x > b.x ? 1 : -1; return; }
    }

    // ---- the machines
    void Rolls(Actor a)
    {
        a.roll--; float x = a.x; a.vx = a.facing * Mathf.Min(5.4f, Mathf.Abs(a.vx) + .22f); float fast = Mathf.Abs(a.vx); a.grounded = a.vy <= .01f && !Fits(a, a.x, a.y - 1); a.vy = Mathf.Max(-7, a.vy - Cells.Pull); Side(a, a.vx, 9); Rise(a, a.vy); a.stride += Mathf.Abs(a.x - x); if (a.age % 3 == 0 && a.grounded) app.exhaust.Spark(new Vector2(a.x - a.facing * 4, a.y + 1), new Color(1, .8f, .5f), new Color(.4f, .3f, .2f));
        if (a.vx == 0 && fast > 2) { a.roll = 0; a.open = Opens; a.cool = a.type.every; app.Noise("impacto", a.Middle); app.shots.Ring(a.Middle, 14, 0xffc070); return; }
        if (a.him && fast > 2 && Gap(a) < 2) { he.Struck(a.type.bite, a.facing * 3, 1.4f, true); a.roll = Math.Min(a.roll, 12); a.cool = a.type.every; } foreach (var b in list.ToArray()) if (!b.Dead && Foes(a, b) && b.Off(a.Middle) < a.W * .5f + 2 && b.bumped == 0) { b.bumped = 20; b.vx += a.facing * 3 * Heft(b); Hurt(b, a.type.bite, a, false); }
        if (a.roll == 0) a.cool = a.type.every;
    }
    bool Scrap(int x, int y) { int i = y * grid.W + x; return Core.Material.All[grid.mat[i]].magnetic && !grid.Holds(x, y) && Kinds[grid.mat[i]] is Kind.Static or Kind.Powder; }
    void Plates(Actor a)
    {
        int x0 = Mathf.FloorToInt(a.X0), y0 = Mathf.FloorToInt(a.y), n = 0; bool drawn = false; for (int v = -12; v < a.H + 12 && !drawn; v += 3) for (int u = -12; u < a.W + 12; u += 3) if (grid.In(x0 + u, y0 + v) && grid.Get(x0 + u, y0 + v) == Mat.Magnet) { drawn = true; break; }
        if (drawn && a.armour > 5) { for (int k = 0; k < a.armour / 3; k++) grid.Spout(Mathf.FloorToInt(a.x) + Random.Range(-6, 7), Mathf.FloorToInt(a.Middle.y) + Random.Range(-4, 8), Mat.Filings, Random.Range(-2f, 2f), Random.Range(.5f, 3f)); a.armour = 0; a.open = 60; app.Noise("impacto", a.Middle); return; } if (drawn || a.armour >= 140) return;
        for (int v = -3; v < a.H + 3 && n < 12; v++) for (int u = -3; u < a.W + 3 && n < 12; u++) if (grid.In(x0 + u, y0 + v) && x0 + u > 5 && y0 + v > 5 && Scrap(x0 + u, y0 + v)) { grid.Set(x0 + u, y0 + v, Mat.Air); n++; } if (n > 0) { a.armour = Mathf.Min(140, a.armour + n * .7f); app.exhaust.Spark(a.Middle, new Color(1, .85f, .5f), new Color(.5f, .4f, .3f)); }
    }
    // two of them, and what there is between
    void Joins(Actor a)
    {
        if (a.mate == null || a.mate.Dead || !list.Contains(a.mate)) { a.mate = null; if (a.age % 20 == 0 && Closest(a, 200, b => !b.Dead && b.type == a.type && b.mate == null) is Actor other) (a.mate, other.mate) = (other, a); return; }
        var m = a.mate; if (a.id > m.id || a.age % 5 != 0) return; Vector2 from = a.Middle + new Vector2(0, a.H * .4f), to = m.Middle + new Vector2(0, m.H * .4f); if ((to - from).magnitude > 210 || !Clear(from, to)) return; app.shots.Arc(from, to, 0x8fdcff); if (a.age % 15 == 0) app.Noise("enemigo_ataque", (from + to) * .5f, .3f);
        float Off_(Vector2 p) { var d = to - from; float t = Mathf.Clamp01(Vector2.Dot(p - from, d) / Mathf.Max(1, d.sqrMagnitude)); return (from + d * t - p).magnitude; } if (There && Mathf.Min(Off_(Him), Off_(Him + new Vector2(0, 12))) < 11) { he.By = a.type.name; he.Struck(4, 0, 0); } foreach (var b in list.ToArray()) if (!b.Dead && Foes(a, b) && Off_(b.Middle) < b.H * .5f) Hurt(b, 4, a, false, Proof.Shock);
    }

    // ---- when one dies
    bool Holds_(Actor a) { if (a.type.melts == 0 || a.melting > 0) return false; a.life = 1; a.melting = 1; a.left = 0; app.Noise("enemigo_alerta", a.Middle, 1.5f); app.shots.Ring(a.Middle, 50, 0xffe080); return true; }
    void Ends(Actor a, Actor by)
    {
        var t = a.type; if (t.leads > 0) foreach (var b in list) if (b != a && !b.Dead && b.type.side == t.side && b.type.level < 4 && Near(a, b, t.leads * 1.3f)) { b.scared = 220; b.led = 0; if (b.Busy) { b.state = Actor.State.Flees; b.way = null; } }
        if (t.pet != null && a.mate is Actor pet && !pet.Dead) { pet.wild = true; pet.mate = null; pet.way = null; pet.thinks = 10; app.Noise("enemigo_alerta", pet.Middle); }
        if (by != null && by.type.infects && t.side is Faction.Company or Faction.Scavengers && a.body != null) { a.into = Infected(t); a.wakes = Random.Range(150, 260); }
        if (t.leaves != null) { a.risen = true; if (Add(ActorType.Of(t.leaves), new Vector2(a.x, a.y + a.H * .6f)) is Actor worm) { worm.vx = Random.Range(-1f, 1f); worm.vy = 2; worm.held = 14; worm.him = There; worm.heed = Him; worm.since = 0; worm.state = Actor.State.Hunts; worm.cool = 40; } }
        if (t.parts != null) foreach (var b in list.ToArray()) if (!b.Dead && b.mate == a) Kill(b);
    }

    // ---- seen
    float Bright(Actor a) => a.melting > 0 ? 2 + a.melting * .05f + (a.age / 4 % 2) * 1.5f : a.type.melts > 0 ? 1 + 1.6f * (1 - a.life / a.type.life) : 1;
    void Traces(Actor a, Canvas pixels, Glow glow, int from, int to, int low, int top)
    {
        void Line(Vector2 p, Vector2 q, Color32 c, float much, float sag, int gap) { var d = q - p; int n = Mathf.CeilToInt(d.magnitude); for (int k = 0; k <= n; k++) { if (gap > 0 && (k + a.age / 2) % gap < gap / 2) continue; float t = k / (float)Math.Max(1, n); int x = Mathf.FloorToInt(p.x + d.x * t), y = Mathf.FloorToInt(p.y + d.y * t - sag * 4 * t * (1 - t)); if (x < from || x >= to || y < low || y >= top || Stands(x, y)) continue; int i = y * grid.W + x; pixels[i] = Color32.Lerp(pixels[i], c, much); } }
        if (a.type.pet != null && a.mate is Actor pet && !pet.Dead && Near(a, pet, 200)) { float far = (pet.Middle - a.Middle).magnitude; Line(Hand(a), pet.Middle + new Vector2(pet.facing * pet.W * .3f, pet.H * .25f), new Color32(120, 116, 108, 255), .9f, Mathf.Max(0, 80 - far) * .2f, 4); }
        if (a.guarded > 0 && a.node is Actor node && node.type.links && !node.Dead) { Line(a.Middle, node.Middle, new Color32(120, 220, 255, 255), .45f, 0, 8); float r = Mathf.Max(a.W, a.H) * .5f + 5; for (int k = 0; k < 60; k++) { float s = k * .1047f; if ((k + a.age / 3) % 10 > 5) continue; var p = a.Middle + new Vector2(Mathf.Cos(s), Mathf.Sin(s)) * r; int x = (int)p.x, y = (int)p.y; if (x < from || x >= to || y < low || y >= top || Stands(x, y)) continue; int i = y * grid.W + x; pixels[i] = Color32.Lerp(pixels[i], new Color32(130, 225, 255, 255), .5f); } }
        if (a.type.leads > 0 && a.Busy) { int x = Mathf.FloorToInt(a.x), y = Mathf.FloorToInt(a.y + a.H + 5); if (x >= from + 3 && x < to - 3 && y >= low && y < top - 3 && a.age / 20 % 2 == 0) for (int k = -2; k <= 2; k++) { int i = (y + 2 - Math.Abs(k)) * grid.W + x + k; pixels[i] = Color32.Lerp(pixels[i], new Color32(255, 196, 60, 255), .9f); } }
    }

    // ---- kept with the rest. What only some have goes with the name of what it is, so that what was saved before is read as it was
    static string Marked(Actor a, List<Actor> all) { int with = a.mate == null ? -1 : all.IndexOf(a.mate), is_ = (a.wild ? 1 : 0) | (a.risen ? 2 : 0) | (a.melting > 0 ? 4 : 0); return is_ == 0 && with < 0 && !a.type.plates && a.shots == 0 ? a.type.id : a.type.id + "|" + is_ + "|" + (int)a.armour + "|" + with + "|" + a.shots; }
    void Unmark(Actor a, string[] mark) { a.kept = -1; if (mark.Length < 5) return; int.TryParse(mark[1], out int is_); int.TryParse(mark[2], out int armour); int.TryParse(mark[3], out a.kept); int.TryParse(mark[4], out a.shots); a.wild = (is_ & 1) != 0; a.risen = (is_ & 2) != 0; if ((is_ & 4) != 0) a.melting = 1; a.armour = Mathf.Clamp(armour, 0, 140); }
    void Unmarked(int first) { for (int k = first; k < list.Count; k++) { int with = first + list[k].kept; if (list[k].kept >= 0 && with < list.Count && with != k) list[k].mate = list[with]; } }
}

public partial class App
{
    // eggs, where one of the plague stands. False: here there is nowhere to put them
    public bool Lays(int x, int y)
    {
        if (decos == null || Decor.Many("huevos") == 0) return false; var (cx, cy) = Corner; int X = x + cx, Y = y + cy, near = 0; foreach (var d in decos) if (d.kind == "huevos" && !d.spent && Math.Abs(d.x - X) < 400 && Math.Abs(d.y - Y) < 300) { near++; if (Math.Abs(d.x - X) < 26 && Math.Abs(d.y - Y) < 20) return true; }
        if (near < 7) decos.Add(new Deco { kind = "huevos", look = Random.Range(0, 4), x = X, y = Y, flip = Random.value < .5f }); return true;
    }
}
