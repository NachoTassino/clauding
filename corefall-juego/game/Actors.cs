using System;
using System.Collections.Generic;
using System.IO;
using Core;
using Engine;
using Random = Engine.Random;
using Vector2 = Engine.Vector2;
using Vector3 = Engine.Vector3;

// Those who act by themselves. They are not in the grid: each has a box, that what stands holds up and stops, and feels what it touches as he does. What they see,
// hear and are done moves them from one state to another, and each goes after those of the sides that are not its own, not only after him
public class Actor
{
    public readonly Stains stains = new Stains(); internal float nearest = 9999; internal int lost;      // of who digs: how near it has got, and for how long it has got no nearer
    public enum State { Rests, Wanders, Looks, Hunts, Flees, Dead }
    public ActorType type; public float x, y, vx, vy, life; public State state; public int facing = 1, age, id; static int made;      // x, the middle of it; y, its feet
    public Actor foe; public bool him;                   // whom it goes after: another, or him
    public bool wronged; public Actor wrong; public Vector2 heed; public int since = 9999, patience;     // where it saw or heard something last, how long ago, and until when it looks for it
    public List<(int x, int y)> way; public int at, thinks, asked, stuck; public Vector2 home, goal;
    public byte nest; public int landed = Footed, rising; internal Vector2 stands; public float rise, ahead;      // nest: the one it does not leave, of the sites of the level; landed: for how long it has had its feet on something since its last leap; rising: how far it has got in getting up again, and where to
    public const int Footed = 120, Gets = 58; public int misses, bans, jumpless, wakes; public bool risen; public bool Mad => type.last > 0 && life < type.life * type.last; public int cool, left, next, strike, held, calm, pounced, brood, burning, flash, still, buried; internal int lunge, mirrored; internal readonly float[] rays = new float[4]; internal int bumped, zaps, beat, hoard, eyed, sway, loose, edge; public float tilt; public readonly List<(Vector2 p, Vector2 up)> trail = new List<(Vector2, Vector2)>(); public int look = System.Random.Shared.Next(100000); public float air = 1, aim, stride, swings; public bool grounded, awake; public int owed = Cells.Rest, face;      // lunge: it is leaping at someone, or has just landed, and whoever it touches is hurt; rays: where those it fires at random go, in radians. trail: where the middle of one that is long has been, for its body to follow. wronged, wrong: whether he hurt it, and who else did last. eyed: how long he has been looking at it. zaps: steps left of its discharge; beat: until its next push. look: which of its kin it is (see Actors.Of), drawn apart from all other chance, as it changes nothing but its looks. face: what it holds on to: 0 the ground, 1 a wall ahead to the right, 2 the ceiling, 3 a wall to the left; and `tilt`, just how it leans, in degrees to the left. Of one that crawls, `facing` is the way it goes along that
    public Remains body; internal Vector2 hit, where; internal int struck = -99;      // dead, what is left of it; and the last that struck it: which way, how hard, where and when
    public Actor() { id = ++made * 7919; thinks = id % 23; }
    public bool Dead => state == State.Dead; public int W => Upright ? type.box.h : type.box.w; public int H => Upright ? type.box.w : type.box.h; bool Upright => (face & 1) == 1; public bool Crawls => type.gait == Gait.Crawls;
    // which way it looks, along the room
    public float Ahead => Crawls ? facing * Mathf.Cos(tilt * Mathf.Deg2Rad) : facing; public float X0 => x - W * .5f; public Vector2 Middle => new Vector2(x, y + H * .5f);
    public bool Has(Vector2 p, float by = 0) => p.x >= X0 - by && p.x < X0 + W + by && p.y >= y - by && p.y < y + H + by;
    public float Off(Vector2 p) => new Vector2(Mathf.Max(0, Mathf.Abs(p.x - x) - W * .5f), Mathf.Max(0, Mathf.Max(y - p.y, p.y - y - H))).magnitude;
    public bool Busy => foe != null || him;
    // see ActorTricks.cs. mate: whose it is, or who is its; wild: against all; ghost: it is not there; ward: what does nothing to it now; armour: what it has on
    public Actor mate, node; public bool wild, ghost; public Proof ward; public float armour; public ActorType into; internal int led, scared, guarded, tending, on, onX, onY, roll, open, melting, shots, spent, fails, turning, kept, sown, traced = -1; internal Bodies.Body load; internal Vector2? want; internal Proof felt;
}

public partial class Actors
{
    public readonly List<Actor> list = new List<Actor>(); readonly App app; Cells grid => app.grid; readonly Nav nav; readonly Cells of;
    public Actors(App app) { this.app = app; of = app.grid; nav = new Nav(of) { barred = app.Veiled, dread = app.Dread }; Remains.Clear(); }
    const int Awake = 1500, Lies = 1500, Crowd = 220;     // cells from him at which they go on living; steps a body stays; and no more of them than so many
    int steps;

    public Actor Add(ActorType type, Vector2 feet)
    {
        if (type == null || list.Count >= Crowd) return null; var a = new Actor { type = type, x = feet.x, y = feet.y, life = type.life, armour = type.plates ? 40 : 0, home = feet, goal = feet, facing = Random.value < .5f ? 1 : -1, cool = Random.Range(10, 60), brood = type.broods };
        for (int up = 0; up < 60 && !Fits(a, a.x, a.y); up++) a.y++; if (!Fits(a, a.x, a.y)) return null; a.state = type.lies ? Actor.State.Rests : Actor.State.Wanders; list.Add(a); if (type.pet != null && Add(ActorType.Of(type.pet), feet + new Vector2(a.facing * 22, 1)) is Actor pet) (a.mate, pet.mate) = (pet, a); return a;
    }

    // ---- him, as they see him
    Player he => app.player; Vector2 Him => new Vector2(he.X + Player.Wide * .5f, he.Y + (he.Down ? 6 : he.High * .55f)); bool There => !he.Dead && app.hunted;
    static Vector2 Aimed(Actor a) => a.Middle + new Vector2(0, a.H * .1f);
    // how far it is from whom it is after, from the side of one to the side of the other
    float Gap(Actor a) { float x, y, w, h; if (a.him) (x, y, w, h) = he.Down ? (he.X + (Player.Wide - he.High) / 2, he.Y, he.High, Player.Wide) : (he.X, he.Y, Player.Wide, he.High); else if (a.foe != null) (x, y, w, h) = (a.foe.X0, a.foe.y, a.foe.W, a.foe.H); else return a.Off(a.heed); return new Vector2(Mathf.Max(0, Mathf.Max(x - a.X0 - a.W, a.X0 - x - w)), Mathf.Max(0, Mathf.Max(y - a.y - a.H, a.y - y - h))).magnitude; }
    Vector2 Goal(Actor a) => a.him ? Him : a.foe != null ? Aimed(a.foe) : a.heed;

    // ---- what stops them
    bool Stands(int x, int y) { if (!grid.In(x, y) || app.Veiled(x, y)) return true; byte m = grid.mat[y * grid.W + x]; if (m == 0 || m == (byte)Mat.Actor) return false; return Kinds[m] == Kind.Static; }
    bool Bears(int x, int y) { if (Stands(x, y)) return true; if (Kinds[grid.mat[y * grid.W + x]] != Kind.Powder) return false; var under = grid.KindAt(x, y - 1); return under is Kind.Static or Kind.Powder && grid.Get(x, y - 1) != Mat.Actor; }
    static readonly Kind[] Kinds = Array.ConvertAll(Core.Material.All, m => m.kind);
    // (loose matter stops only its feet: over that it goes through it, as he does)
    // One that crawls is held by the middle of it alone, and its legs find where to stand: its box would catch on every stone
    bool Fits(Actor a, float x, float y)
    {
        if (a.Crawls && !a.Dead) return Core_(a, x, y + a.H * .5f); if (a.type.phases && !a.Dead) return Within(a, x, y);
        int x0 = Mathf.FloorToInt(x - a.W * .5f), y0 = Mathf.FloorToInt(y); if (x0 < 0 || y0 < 0 || x0 + a.W >= grid.W || y0 + a.H >= grid.H) return false;
        // (first one cell in some thirty: of a large one, what is in its way is nearly always found by those)
        for (int v = a.H - 1; v >= 2; v -= 6) for (int u = v % 5; u < a.W; u += 5) if (Stands(x0 + u, y0 + v)) return false;
        for (int v = 0; v < a.H; v++) for (int u = 0; u < a.W; u++) if (v < 2 ? Bears(x0 + u, y0 + v) : Stands(x0 + u, y0 + v)) return false; return true;
    }
    static int Half(Actor a) => Math.Max(2, a.type.box.h / 2 - 2);
    bool Core_(Actor a, float x, float y) { int r = Half(a), x0 = Mathf.FloorToInt(x) - r, y0 = Mathf.FloorToInt(y) - r, n = 2 * r; if (x0 < 0 || y0 < 0 || x0 + n >= grid.W || y0 + n >= grid.H) return false; for (int v = 0; v <= n; v++) for (int u = 0; u <= n; u++) if (Stands(x0 + u, y0 + v)) return false; return true; }
    // whether nothing stands between two places
    public bool Clear(Vector2 from, Vector2 to) { var d = to - from; int n = Mathf.CeilToInt(d.magnitude / 2); for (int k = 1; k < n; k++) { int x = Mathf.FloorToInt(from.x + d.x * k / n), y = Mathf.FloorToInt(from.y + d.y * k / n); if (Stands(x, y) && grid.Get(x, y) != Mat.Glass || grid.KindAt(x, y) == Kind.Powder) return false; } return true; }

    // ---- a step
    public void Step()
    {
        nav.Tick(); steps++; var here = Him; Fewer(); Recalls();
        foreach (var b in grid.blasts) Noise(new Vector2(b.x, b.y), 2.2f, null);
        for (int i = list.Count - 1; i >= 0; i--)
        {
            var a = list[i]; he.By = a.type.name; a.age++; if (a.mirrored > 0) a.mirrored--; if (a.flash > 0) a.flash--; a.awake = Mathf.Abs(a.x - here.x) < Awake && Mathf.Abs(a.y - here.y) < Awake && grid.Live((int)a.x, (int)a.y); if (!a.awake) { a.body?.Hold(true); continue; }
            if (a.Dead) { if (a.rising > 0) { Rising(a, i); continue; } if (a.wakes > 0 && --a.wakes == 0 && a.body != null) Rises(a); if (a.body == null) Falls(a); else { a.body.Step(grid, he, list); var m = a.body.Middle; a.x = m.x; a.y = m.y - a.H * .5f; if (a.into != null && a.wakes == 0 && a.rising == 0 && a.still < 400) { a.wakes = 150; } if (float.IsNaN(a.x + a.y)) a.still = Lies; }  if (grid.Get((int)a.x, (int)a.Middle.y) == Mat.Gastric) { a.still += 12; if (a.age % 12 == 0 && grid.Get((int)a.x, (int)a.y + a.H + 3) == Mat.Air) grid.Set((int)a.x, (int)a.y + a.H + 3, Mat.Fumes); } if (++a.still > Lies) { a.body?.Gone(); list.RemoveAt(i); } continue; }
            Feels(a); if (a.Dead) continue; if (a.stains.moults > 3 && a.type.id == "larva") Moults(a); Leaves(a); if (a.type.trails && (a.trail.Count == 0 || (a.trail[^1].p - a.Middle).magnitude > 2)) { float r = a.tilt * Mathf.Deg2Rad; a.trail.Add((a.Middle, new Vector2(-Mathf.Sin(r), Mathf.Cos(r)))); if (a.trail.Count > 60) a.trail.RemoveAt(0); } if (a.foe != null && (a.foe.Dead || !list.Contains(a.foe))) a.foe = null; if (a.him && !There) a.him = false;
            if (++a.thinks % 11 == 0) Looks(a); a.since++;
            // stunned or in ice it does nothing; and what slows it leaves it still some steps
            var on = a.stains; if (Tricks(a)) continue; if (on.stuck > 0) { a.vx *= .8f; if (a.type.gait != Gait.Stands) Fall(a); a.strike = 0; } else if (on.Slows < 1 && a.age * 7919 % 100 >= on.Slows * 100) continue; else Acts(a);
        }
    }

    // ---- senses
    // something is heard: whoever is near enough, and has nothing better to do, goes to see
    public void Noise(Vector2 at, float loud, Actor by)
    {
        foreach (var a in list) if (!a.Dead && a != by && !a.Busy && (by == null || by.type.side != a.type.side) && a.type.gait != Gait.Stands && (a.Middle - at).magnitude < a.type.hears * loud && !(a.type.wary && loud < 2)) { a.heed = at; a.since = 0; a.patience = 420; a.state = Actor.State.Looks; a.way = null; }
    }
    bool Notices(Actor a, Vector2 at, float far, bool lit)
    {
        var from = a.Middle + new Vector2(0, a.H * .3f); var d = at - from; float off = d.magnitude; bool turned = off > 55 && !a.Busy && d.x * a.Ahead < -Mathf.Abs(d.y) * .3f;      // (behind it, only what is near)
        return off < far * (turned ? .45f : lit ? 1 : .8f) && (a.type.phases || a.type.pierces || Clear(from, at));
    }
    void Looks(Actor a)
    {
        var t = a.type; bool sore = !t.wary || a.calm > 0; if (a.him && Kin(a)) { a.him = false; a.way = null; a.state = Actor.State.Wanders; } float sees = t.blind ? 42 : t.feigns && !a.Busy ? 48 : t.lies && !a.Busy ? 190 : t.sees * (a.Busy ? 1.25f : 1), best = float.MaxValue; Actor who = null; bool him = false;
        if (a.nest == 0 && !a.Busy && t.nests && app.Nest(a.x, a.Middle.y) is > 0 and var own) (a.nest, a.home, a.goal) = (own, a.Middle, a.Middle);
        if (There && (!t.wary || sore && a.wronged) && !Kin(a) && Keeps(a, Him)) { float off = (Him - a.Middle).magnitude, eyes = sees * (he.stains.Has(Stain.Hidden) ? .5f : 1) * (t.side == Faction.Abyss && he.stains.Has(Stain.Marked) ? 1.6f : 1); if (off < eyes && Notices(a, Him, eyes, true)) { best = off * (a.him ? .6f : 1); him = true; } }
        foreach (var b in list)
        {
            if (b == a || b.Dead || !Foes(a, b) || !Keeps(a, b.Middle) || (b.type.wary && b.calm <= 0) || t.wary && !(sore && a.wrong == b)) continue; float off = (b.Middle - a.Middle).magnitude * (a.foe == b ? .6f : 1);
            if (off < best && off < sees && !(b.type.veiled && !b.Busy && off > 70) && Notices(a, b.Middle, sees, false)) (best, who, him) = (off, b, false);
        }
        // (one that only defends itself lets it be, once it has not been hurt for a while)
        if (t.wary && !sore && a.Busy) { a.foe = null; a.him = a.wronged = false; a.wrong = null; a.state = Actor.State.Wanders; a.way = null; return; }
        if (who != null || him)
        {
            bool fresh = !a.Busy; if (fresh || who != a.foe || him != a.him) a.way = null; a.foe = who; a.him = him; a.heed = Goal(a); a.since = 0; a.state = t.gait != Gait.Stands && !t.bomb && t.last == 0 && t.level < 4 && (a.scared > 0 || t.seeds || a.life < t.life * (t.coward > 0 ? t.coward : t.side is Faction.Scavengers or Faction.Company && !a.wild ? .22f : 0)) ? Actor.State.Flees : Actor.State.Hunts;
            if (fresh) { a.misses = 0; a.cool = Mathf.Max(a.cool, 18); if (!t.silent) app.Noise("enemigo_alerta", a.Middle, .7f); if (t.calls) Calls(a); }
        }
        else if (a.Busy && a.since > t.follows) { a.heed = Goal(a); a.foe = null; a.him = false; a.state = Actor.State.Looks; a.patience = t.tireless ? 2400 : 420; a.since = 0; a.way = null; }      // out of sight it goes on after it, by its trace, for as long as each follows; and then to where it lost it
        else if (a.state == Actor.State.Looks && a.since > a.patience && (a.since > 3000 || a.way == null || a.at >= a.way.Count - 3)) { a.state = t.lies ? Actor.State.Rests : Actor.State.Wanders; a.way = null; }
    }
    // those that nest take for one of theirs whoever smells of it, until he hurts them
    static bool Nestling(ActorType t) => t.nests || t.id is "larva" or "madre" or "garrapata" or "gusano" or "ciempies" or "escupidor" or "escupidor_brasa" or "acechador" or "acechador_velo" or "enjambre";
    bool Kin(Actor a) => he.stains.Has(Stain.Kin) && !a.wronged && Nestling(a.type);
    // what is spilt of the brood calls those that look after it
    public void Lure(Vector2 at, float far) { foreach (var a in list) if (!a.Dead && !a.Busy && (a.type.nests || a.type.id == "larva") && (a.Middle - at).magnitude < far) { a.heed = at; a.since = 0; a.patience = 420; a.state = Actor.State.Looks; a.way = null; } }
    // moulting serum makes a mite of a larva
    void Moults(Actor a) { a.type = ActorType.Of("acaro"); a.look = 0; a.life = a.type.life; a.way = null; a.cool = 40; for (int up = 0; up < 8 && !Fits(a, a.x, a.y); up++) a.y++; app.shots.Ring(a.Middle, 14, 0xa4ccbc); app.Noise("enemigo_alerta", a.Middle, .7f); }
    // those of a nest do not leave it, whoever they are after
    bool Keeps(Actor a, Vector2 at) => a.nest == 0 || app.Nest(at.x, at.y) == a.nest;
    // his body, and how far a place is from it
    static readonly Projectile Spent = new Projectile { life = 1 };      // what is left of a ray that a prism has taken
    const string Own = "tu propio disparo"; Rect Body => he.Down ? new Rect(he.X + (Player.Wide - Player.Tall) / 2, he.Y, Player.Tall, Player.Wide) : new Rect(he.X, he.Y, Player.Wide, he.High);
    float Off(Vector2 p) { var b = Body; return new Vector2(Mathf.Max(0, Mathf.Max(b.x - p.x, p.x - b.xMax)), Mathf.Max(0, Mathf.Max(b.y - p.y, p.y - b.yMax))).magnitude; }
    // his foot gets to those before him, alive or not
    public bool Kicked(Rect r, int way)
    {
        bool any = false; foreach (var a in list.ToArray()) { if (a.on > 0) { Drops_(a, way); any = true; continue; } if (a.body != null) { any |= a.body.Kicked(r, way); continue; } if (a.Dead || a.X0 > r.xMax || a.X0 + a.W < r.x || a.y > r.yMax || a.y + a.H < r.y) continue; any = true; a.vx += way * 7 * Heft(a); a.vy += 3 * Heft(a); a.held = Mathf.Max(a.held, 12); Bleed(a, a.Middle, new Vector2(way, .3f), Drops(4)); Hurt(a, 4, null, true); }
        return any;
    }
    void Calls(Actor a) { foreach (var b in list) if (b != a && !b.Dead && !b.Busy && !ActorType.Foes(a.type.side, b.type.side) && (b.Middle - a.Middle).magnitude < 300) { b.heed = a.heed; b.since = 0; b.patience = 600; b.state = Actor.State.Looks; b.way = null; } }

    // ---- what it touches, and what goes off near it
    void Feels(Actor a)
    {
        var t = a.type; int x0 = Mathf.FloorToInt(a.X0), y0 = Mathf.FloorToInt(a.y), sum = 0, worst = 0, wet = 0, head = 0, foul = 0, cells = 0; bool hot = false;
        void Touch(int x, int y, bool top)
        {
            if (!grid.In(x, y)) return; int i = y * grid.W + x; byte m = grid.mat[i]; cells++; a.stains.Near(m); if (grid.charge[i] != 0 && m != (byte)Mat.Crystal) a.stains.live++; if (top) { head++; if (Kinds[m] is Kind.Liquid or Kind.Gas && m != (byte)Mat.Oxygen || Kinds[m] == Kind.Powder) foul++; } if (m == 0 && grid.charge[i] == 0) return; if (Kinds[m] == Kind.Liquid) wet++; int harm = grid.Harm(x, y); if (harm == 0) harm = m == (byte)Mat.Sacred && t.side == Faction.Abyss ? 14 : m == (byte)Mat.Holy && t.side == Faction.Plague ? 18 : 0; if (harm == 0) return;
            bool heat = grid.OnFire(i) && m != (byte)Mat.Votive || (Mat)m is Mat.Fire or Mat.Lava or Mat.Plasma || Core.Material.All[m].sets != Mat.Air || (Mat)m == Mat.MoltenGlass, acid = (Mat)m is Mat.Acid or Mat.Molecular or Mat.AcidVapour, cold = (Mat)m is Mat.Freezing or Mat.Frost;
            if (grid.charge[i] != 0 ? (t.proof & Proof.Shock) != 0 : heat ? (t.proof & Proof.Heat) != 0 : acid ? (t.proof & Proof.Acid) != 0 : cold && (t.proof & Proof.Cold) != 0) return; hot |= heat; var of = grid.charge[i] != 0 ? Proof.Shock : (Mat)m == Mat.Plasma ? Proof.Plasma : heat ? Proof.Heat : acid ? Proof.Acid : cold ? Proof.Cold : Proof.None; float takes = Takes(a, of); if (takes == 0) return; a.felt |= of; if (t.adapts && Random.value < .02f) a.ward = of; harm = Mathf.CeilToInt(harm * takes); sum += harm; worst = Mathf.Max(worst, harm);
        }
        for (int v = 0; v < a.H; v += 2) { Touch(x0 - 1, y0 + v, v > a.H * .7f); Touch(x0 + a.W, y0 + v, v > a.H * .7f); Touch(x0 + a.W / 2, y0 + v, false); } for (int u = 0; u < a.W; u += 2) { Touch(x0 + u, y0 - 1, false); Touch(x0 + u, y0 + a.H, true); }
        a.swings = wet / (float)(a.H + a.W); var on = a.stains; bool shocked = on.live > 0 && on.Shocks > 1; if (hot && t.burns) on.hot++; on.burning = a.burning; on.Step(cells, Mathf.Sqrt(a.vx * a.vx + a.vy * a.vy), wet > a.H / 3 ? 1 : 0, !t.burns, (t.proof & Proof.Shock) != 0 || t.shock > 0 || t.level > 3, (t.proof & Proof.Cold) != 0 || t.level > 3, (t.proof & Proof.Acid) != 0 || t.side is Faction.Machines or Faction.Stones); a.burning = on.burning; if (shocked) { sum = sum * 3 / 2; worst = worst * 3 / 2; } if (a.burning > 0) { sum += 9 * a.W; worst = Mathf.Max(worst, 9); if (Random.value < .12f) { int fx = x0 + Random.Range(0, a.W), fy = y0 + a.H; if (grid.Get(fx, fy) == Mat.Air) grid.Set(fx, fy, Mat.Fire); } }
        int hurt = Cells.Due(ref a.owed, Mathf.Min(worst, (sum * 2 + a.W - 1) / a.W));
        if (t.breathes) { a.air = Mathf.Clamp01(a.air + (head > 0 && foul > head * .5f ? -1f / 700 : 1f / 200)); if (a.air == 0 && a.age % 6 == 0) hurt++; }
        float px = 0, py = 0; foreach (var b in grid.blasts)
        {
            float power = grid.Power(b, x0, y0, x0 + a.W - 1, y0 + a.H - 1); if (power <= 0) continue; float dx = a.x - b.x, dy = a.y + a.H * .5f - b.y, far = Mathf.Max(1, Mathf.Sqrt(dx * dx + dy * dy)), kick = 4.5f * Cells.Punch(b.force) * power * Heft(a); int blow = Blasted(a, Cells.Blow(b.force, power), dx); hurt += blow; Bleed(a, a.Middle, new Vector2(dx, dy) / far, Drops(blow)); px += dx / far * kick; py += (dy / far + .5f) * kick;
        }
        a.vx += px; a.vy += py; if (py != 0) a.held = Mathf.Max(a.held, 20);
        // what falls on it, or runs into it: looked for all the time, as something fast is gone in three steps; and then not for a quarter of a second
        if (a.bumped > 0) a.bumped--; else foreach (var b in app.bodies.list) { if (b.cells.Count == 0 || b.x1 < x0 || b.x0 >= x0 + a.W || b.y1 < y0 || b.y0 > y0 + a.H || b.Still) continue; float fast = b.physics.linearVelocity.magnitude; if (fast < 7) continue; hurt += Mathf.RoundToInt(Mathf.Min(120, fast * Mathf.Sqrt(b.physics.mass) * .14f)); a.bumped = 15; a.vx += b.physics.linearVelocity.x * .1f * Heft(a); }
        if (on.Kills) hurt += Mathf.CeilToInt(t.life * .015f); if (on.Poisons && a.life > t.life * .05f) hurt += Mathf.CeilToInt(t.life * .02f); if (hurt > 0) Hurt(a, hurt, null, false);
        if (t.hoards) Lets(a); else if (t.shock > 0 && a.Busy && a.age % 6 == 0 && (Goal(a) - a.Middle).magnitude < t.shock + 12) { float s = Random.value * 6.28f; for (float d = a.W * .5f; d < t.shock; d++) { int sx = Mathf.FloorToInt(a.x + Mathf.Cos(s) * d), sy = Mathf.FloorToInt(a.y + a.H * .5f + Mathf.Sin(s) * d); if (Stands(sx, sy) || d + 1 >= t.shock) { grid.Electrify(sx, sy); break; } } app.shots.Arc(a.Middle, a.Middle + new Vector2(Mathf.Cos(s), Mathf.Sin(s)) * t.shock * .9f, 0x8fdcff); if (There && (Him - a.Middle).magnitude < t.shock) he.Struck(3, 0, 0); foreach (var b in list) if (b != a && !b.Dead && Foes(a, b) && b.Off(a.Middle) < t.shock) Hurt(b, 3, a, false, Proof.Shock); }
        if (t.id == "golem_uranio" && a.age % 30 == 0 && There && (Him - a.Middle).magnitude < 70 && Clear(a.Middle, Him)) he.Struck(3, 0, 0);
    }
    // what it has stored goes off all at once, when who it is after is within its reach
    const int Hoard = 240;
    void Lets(Actor a)
    {
        var t = a.type; if (a.hoard < Hoard) a.hoard++; if (a.hoard < Hoard || !a.Busy || Gap(a) > t.shock * .6f) return; a.hoard = 0; app.shots.Ring(a.Middle, (int)t.shock, 0xc4a8ff); app.Noise("enemigo_ataque", a.Middle);
        for (int k = 0; k < 12; k++) { float s = k * .5236f + Random.value * .4f; var way = new Vector2(Mathf.Cos(s), Mathf.Sin(s)); app.shots.Arc(a.Middle, a.Middle + way * t.shock, 0xc4a8ff); grid.Electrify(Mathf.FloorToInt(a.x + way.x * t.shock), Mathf.FloorToInt(a.y + a.H * .5f + way.y * t.shock)); }
        if (There && a.Off(Him) < t.shock) he.Struck(18, Mathf.Sign(Him.x - a.x) * 2, 1.2f); foreach (var b in list.ToArray()) if (b != a && !b.Dead && Foes(a, b) && b.Off(a.Middle) < t.shock) Hurt(b, 18, a, false, Proof.Shock);
    }
    // what it leaves about it, what it treads on, and what falls towards it
    void Leaves(Actor a)
    {
        var t = a.type; int x0 = Mathf.FloorToInt(a.X0), y0 = Mathf.FloorToInt(a.y);
        if (t.touches != Mat.Air && a.age % (t.touches == Mat.Fire ? 26 : 9) == 0) { int x = x0 + Random.Range(-2, a.W + 2), y = y0 + Random.Range(-1, a.H); if (grid.In(x, y) && !(There && new Vector2(x - Him.x, y - Him.y).magnitude < 16 && !a.Busy)) { if (grid.Get(x, y) == Mat.Air) grid.Set(x, y, t.touches); else if (t.touches == Mat.Frost && grid.Get(x, y) == Mat.Water) grid.Set(x, y, Mat.Ice); } }
        if (t.warms > 0 && a.grounded) for (int u = 0; u < a.W; u++) { int x = x0 + u; for (int v = 1; v < 4; v++) if (grid.In(x, y0 - v) && Cells.Glowing(grid.mat[(y0 - v) * grid.W + x])) { int i = (y0 - v) * grid.W + x; grid.warmth[i] = Mathf.Max(grid.warmth[i], a.Busy ? t.warms + 45 : t.warms); } }
        if (t.sheds != Mat.Air && a.age % (a.Busy ? 2 : 14) == 0) { float s = Random.value * 6.28f, far = a.W * .5f + Random.Range(0f, 14f); int x = Mathf.FloorToInt(a.x + Mathf.Cos(s) * far), y = Mathf.FloorToInt(a.Middle.y + Mathf.Sin(s) * far); if (grid.Get(x, y) == Mat.Air) grid.Set(x, y, t.sheds); }
        if (t.pulls <= 0) return; var m = a.Middle; if (There) { var d = m - Him; float far = d.magnitude; if (far < t.pulls && far > a.W * .5f && Clear(Him, m)) { float much = 1 - far / t.pulls; he.Drawn += d.x / far * much * 1.3f; if (d.y > 0) he.Vy += d.y / far * much * .2f; } }
        foreach (var b in app.bodies.list) { if (b.Still || b.cells.Count == 0) continue; var d = m - new Vector2((b.x0 + b.x1) * .5f, (b.y0 + b.y1) * .5f); float far = d.magnitude; if (far >= t.pulls || far < a.W * .6f) continue; b.physics.linearVelocity += d / far * (.8f * (1 - far / t.pulls)); b.physics.awake = true; }
        if (a.age % 5 == 0) { float s = Random.value * 6.28f, r = t.pulls * Random.Range(.3f, .9f); var at = m + new Vector2(Mathf.Cos(s), Mathf.Sin(s)) * r; app.exhaust.Drop(at, (m - at).normalized * 2.4f, new Color(.62f, .42f, .95f)); }
    }
    // the wave of an explosion goes by: it throws them and does not hurt them
    public void Blown((int x, int y, int r, float force) wave, float from, float to, float push)
    {
        var at = new Vector2(wave.x, wave.y); foreach (var a in list)
        {
            if (a.body != null) { a.body.Gust(grid, wave, from, to, push); continue; } if (a.Dead || !a.awake) continue; var d = a.Middle - at; float far = d.magnitude; if (far < from || far >= to) continue; int x0 = Mathf.FloorToInt(a.X0), y0 = Mathf.FloorToInt(a.y); float power = grid.Power(wave, x0, y0, x0 + a.W - 1, y0 + a.H - 1); if (power <= 0) continue;
            float much = push * power * Heft(a); d /= Mathf.Max(1, far); a.vx += d.x * much; a.vy += (Mathf.Max(d.y, -.2f) + .45f) * much; if (much > .5f && a.type.gait != Gait.Stands) { a.held = Mathf.Max(a.held, 16); a.way = null; }
        }
    }
    static float Heft(Actor a) => Mathf.Clamp(270f / (a.W * a.H), .12f, 1.6f);

    // ---- life
    public void Hurt(Actor a, int much, Actor by, bool his, Proof of = Proof.None)
    {
        if (a.Dead || much <= 0) return; if (a.ghost) { Fades(a); return; } much = Bears(a, much, of, by, his); if (much <= 0) return; if (a.stains.frozen > 0) much *= 2; a.life -= much; if (a.flash == 0 && much > 1) a.flash = 7; app.bodies.harms.Add(a, much, () => a.Dead ? (Vector2?)null : new Vector2(a.x, a.y + a.H)); a.calm = 900; if (his) a.wronged = true; else if (by != null) a.wrong = by; if (a.type.hoards) a.hoard = Math.Min(Hoard, a.hoard + 40);
        if (a.type.parts != null || a.type.becomes != null) Changes(a); if (his && There) { if (!a.him && (a.foe == null || Random.value < .5f)) { a.him = true; a.foe = null; a.way = null; } a.heed = Him; a.since = 0; a.state = Actor.State.Hunts; if (a.type.calls) Calls(a); }
        else if (by != null && !by.Dead && !a.Busy && Foes(a, by)) { a.foe = by; a.since = 0; a.heed = by.Middle; a.state = Actor.State.Hunts; a.way = null; }
        if (a.life <= 0 && !Holds_(a)) Kill(a, by);
    }
    // what it has in it comes out, so many cells of it. (Near enough, it stains him too)
    internal void Bleed(Actor a, Vector2 at, Vector2 way, int n)
    {
        var m = a.type.bleeds; byte stain = Core.Stain.Of[(int)m]; if (stain > 0 && !he.Dead && !he.Safe && (at - Him).magnitude < 34) he.stains.Add(Core.Stain.All[stain - 1], n * .008f);
        for (int k = 0; k < n; k++) grid.Spout(Mathf.FloorToInt(at.x) + Random.Range(-2, 3), Mathf.FloorToInt(at.y) + Random.Range(-2, 3), m, way.x * Random.Range(.4f, 1.6f) + Random.Range(-1f, 1f), way.y * Random.Range(.4f, 1.6f) + Random.Range(0f, 1.8f));
    }
    // of so much harm: what goes on for long takes a drop now and then
    static int Drops(int harm) => Mathf.Min(14, (int)(harm * .6f + Random.value));
    void Kill(Actor a, Actor by = null)
    {
        if (a.type.phases) Outside(a); a.on = 0; var t = a.type; bool fresh = a.age - a.struck < 3, mad = a.Mad; float over = -a.life; var fell = Remains.Of(a, Of(a)?.rows == Tilts + 1, fresh ? a.hit : default, fresh ? a.where : a.Middle, Links(a) == null || a.trail.Count < 2 ? null : back => Lain(a, back), p => Stands(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y))); a.body = fell; a.state = Actor.State.Dead; a.age = 0; a.still = 0; a.foe = null; a.him = false; a.strike = 0; a.vx *= .5f; a.life = 0; if (a.Crawls) { Level(a, 0); a.tilt = 0; for (int up = 0; up < 8 && !Fits(a, a.x, a.y); up++) a.y++; } int cx = Mathf.FloorToInt(a.x), cy = Mathf.FloorToInt(a.y + a.H * .5f); app.Noise("enemigo_muerte", a.Middle); Bleed(a, a.Middle, Vector2.zero, Mathf.Min(70, 10 + a.W * a.H / 25));
        if (t.rises && !a.risen && a.body != null && a.burning == 0 && over < t.life * .5f) a.wakes = Random.Range(260, 420); if (t.blast > 0 && (t.last == 0 || mad)) grid.Detonate(cx, cy, t.blast, Mat.Air, 0, Mat.Fire); if (t.amount > 0) { if (Kinds[(int)t.spills] is Kind.Powder or Kind.Static) { var heap = new List<byte>(); for (int k = 0; k < t.amount; k++) heap.Add((byte)Loose(t.spills)); grid.Heap(cx, cy, heap); } else if (Kinds[(int)t.spills] == Kind.Energy) grid.Release(cx, cy, 9, t.spills, 0); else grid.Spill(cx, cy, t.spills, t.amount); }
        if (t.brings != null && t.broods == 0) for (int k = 0; k < 2; k++) Add(ActorType.Of(t.brings), new Vector2(a.x + k * 8 - 4, a.y + 2)); Ends(a, by); if (t.crumbles && a.body == null) a.still = Lies - 60; app.Slain(a); if (a.wronged) app.run.kills++;
    }
    // it gets up again, unless it has been taken apart or burnt meanwhile: its pieces go back to their places, in a second, and if one comes off before that it falls again. And then it is alive, with half its life
    void Rises(Actor a)
    {
        var m = a.body.Middle; if (!a.body.Entire || grid.OnFire(Mathf.FloorToInt(m.y) * grid.W + Mathf.FloorToInt(m.x))) return; var b = new Actor { type = a.into ?? a.type, x = m.x, y = m.y - 4 }; for (int up = 0; up < 60 && !Fits(b, b.x, b.y); up++) b.y++; if (!Fits(b, b.x, b.y)) return; for (int down = 0; down < 12 && Fits(b, b.x, b.y - 1); down++) b.y--;
        a.stands = new Vector2(b.x, b.y); a.rising = 1; app.Noise("enemigo_alerta", m, .7f);
    }
    void Rising(Actor a, int at)
    {
        if (!a.body.Entire) { a.rising = 0; return; } if (a.rising < Actor.Gets) { a.body.Lift(a.rising++ / (float)Actor.Gets, a.stands); a.still = 0; return; }
        a.body.Gone(); list.RemoveAt(at); var b = Add(a.into ?? a.type, a.stands); if (b == null) return; b.look = a.look; b.facing = a.facing; b.risen = true; b.wronged = a.wronged; b.life = b.type.life * .5f; b.cool = 30; if (There && (a.into == null && a.type.rises || Clear(b.Middle, Him))) { b.him = true; b.heed = Him; b.since = 0; b.state = Actor.State.Hunts; } app.Noise("enemigo_alerta", b.Middle);
    }
    // of what is long, where on its way a place so far behind its head is, and how it lies there
    static (Vector2, float) Lain(Actor a, float back) { var p = On(a, back).p; var to = On(a, Mathf.Max(0, back - 4)).p - On(a, back + 4).p; return (p, to.sqrMagnitude < .1f ? a.tilt : Mathf.Atan2(to.y * a.facing, to.x * a.facing) * Mathf.Rad2Deg); }
    // of the dead only so many move at once: the oldest are told to lie still
    const int Moving = 14; void Fewer() { if (steps % 10 != 0) return; int n = 0; for (int i = list.Count - 1; i >= 0; i--) if (list[i].body != null && list[i].body.Awake && ++n > Moving && list[i].still > 120) list[i].body.Rest(2.5f); }
    // and him, when he dies
    static readonly ActorType His = new ActorType { id = "jugador", name = "", side = Faction.Scavengers, box = (Player.Wide, Player.Tall) };
    public void Fell(float vx, float vy, int facing) { var a = new Actor { type = His, look = 0, facing = facing, x = he.X + Player.Wide * .5f, y = he.Y, vx = vx, vy = vy }; a.body = Remains.Of(a, false, default, a.Middle, null, p => Stands(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y))); if (a.body == null) return; a.state = Actor.State.Dead; list.Add(a); }
    public void Forget(Predicate<Actor> which) => list.RemoveAll(a => { if (!which(a)) return false; a.body?.Gone(); return true; });
    // the dead, as they lie
    public void Bury(BinaryWriter w) { var dead = list.FindAll(a => a.body != null); w.Write(dead.Count); foreach (var a in dead) { w.Write(a.still); w.Write(a.age); a.body.Write(w); } }
    public void Unbury(BinaryReader r, bool cut) { for (int n = r.ReadInt32(); n > 0; n--) { int still = r.ReadInt32(), age = r.ReadInt32(); var t = ActorType.Of(r.ReadString()); var b = Remains.Read(r, t, cut, out int look, out int facing); if (b != null) list.Add(new Actor { type = t, body = b, look = look, facing = facing, still = still, age = age, state = Actor.State.Dead, x = b.Middle.x, y = b.Middle.y - t.box.h * .5f }); } }

    static Mat Loose(Mat m) => Kinds[(int)m] == Kind.Static && Core.Material.All[(int)m].loosens != Mat.Air ? Core.Material.All[(int)m].loosens : m == Mat.Crystal ? Mat.DiamondDust : m == Mat.Ice ? Mat.Snow : m;

    void Falls(Actor a)
    {
        bool in_ = grid.KindAt(Mathf.FloorToInt(a.x), Mathf.FloorToInt(a.y + 2)) == Kind.Liquid; a.vy = Mathf.Max(in_ ? -.5f : -6, a.vy - Cells.Pull); a.vx *= .9f; float y = a.y + a.vy; int hops = Mathf.CeilToInt(Mathf.Abs(a.vy)); for (int k = 1; k <= hops; k++) { float to = a.y + Mathf.Sign(a.vy) * Mathf.Min(1, Mathf.Abs(a.vy)); if (Low(a.x, to)) { a.vy = 0; break; } a.y = to; }
        if (!Low(a.x + a.vx, a.y + 1)) a.x += a.vx; bool Low(float X, float Y) { for (int u = -3; u <= 3; u += 3) if (Bears(Mathf.FloorToInt(X) + u, Mathf.FloorToInt(Y))) return true; return Y < 1; }
    }

    // ---- shots
    // whether a shot strikes someone at a place; `by`: whose it is, nobody for his
    public Actor At(Vector2 p, float by = 0) { foreach (var a in list) if (!a.Dead && a.Has(p, by)) return a; return null; }
    public bool Struck(Shots.Shot s, Vector2 at, Vector2 way, int harm, out bool stops)
    {
        stops = false; var by = s.by; var p = s.kind; if (by != null) he.By = by.type.name;
        // his own, once they have left him, hurt him as any other if they come back at him. Not what works at the muzzle, nor what waits for its time, that goes off by itself
        if (by == null && !he.Dead) { if (!s.left_) s.left_ = Off(at) > 2; else if (p.life > 2 && !p.waits && harm + p.splash + p.blast > 0 && Off(at) <= 1 && Vector2.Dot(way, Him - at) > 0 && (s.through ??= new HashSet<object>()).Add(he)) { he.By = Own; he.Struck(harm + p.splash, way.x * p.shoves * .03f, Mathf.Max(0, way.y) * p.shoves * .02f, false, true); stops = !p.pierces && p.cuts == 0; return true; } }
        // a ray that gets to one made of prisms goes no further, and does nothing to it: three come out, stronger, faster and longer, any way
        if (p.Rays) foreach (var a in list) if (a.type.refracts && !a.Dead && a != by && (by == null || Foes(by, a)) && a.Has(at, 1))
        {
            stops = true; s.kind = Spent; Refract(a, at, p, by); return true;
        }
        if (harm <= 0 && p.blast == 0 && p.hole == 0 && p.amount == 0 && !p.pierces) return false;
        if (by != null && There && at.x >= he.X - 1 && at.x < he.X + Player.Wide + 1 && at.y >= he.Y && at.y < he.Y + (he.Down ? Player.Wide : he.High)) { if ((s.through ??= new HashSet<object>()).Add(he)) { by.misses = 0; if (p.spills == Mat.FungusGas && !he.Safe) he.stains.Add(Core.Stain.Dizzy, .1f); he.Struck(harm + p.splash, way.x * p.shoves * .03f, Mathf.Max(0, way.y) * p.shoves * .02f, false, true); stops = !p.pierces && p.cuts == 0; return true; } return false; }
        if (p.shoves != 0 || harm > 0) foreach (var a in list) if (a.body != null && (s.through == null || !s.through.Contains(a)) && a.body.Struck(at, way, p.shoves, harm + p.splash)) { (s.through ??= new HashSet<object>()).Add(a); Bleed(a, at, way, 1 + Drops(harm)); }
        foreach (var a in list)
        {
            if (a.Dead || a == by || a.on > 0 || by != null && !Foes(by, a) || !a.Has(at, p.size > 2 ? 2 : 0) || s.through != null && s.through.Contains(a)) continue;
            // its face is a mirror: what comes at it goes back, and is its own from then on
            if (a.type.reflects && a.strike == 0 && way.x * a.facing < -.2f && at.y > a.y + a.H * .35f && s.speed != default && p.cuts == 0) { s.speed = new Vector2(-s.speed.x, s.speed.y * .4f + Random.Range(-.4f, .4f)); s.by = a; s.through = null; s.age = 0; a.flash = 5; app.shots.Ring(at, 7, 0xd8f0ff); app.Noise("enemigo_alerta", at, .5f); return false; }
            if (a.ghost) { Fades(a); return false; }
            if (a.type.wards && a.open == 0 && way.x * a.facing < -.2f && at.y > a.y + 6) { Wards(a, at); stops = p.cuts == 0; (s.through ??= new HashSet<object>()).Add(a); return true; }
            var of = Kind_(p); if (a.type.fronted) harm = Mathf.CeilToInt(harm * (way.x * a.facing < 0 ? .12f : 2)); if (by?.type.venom > 0) a.stains.Add(Core.Stain.Toxic, by.type.venom);
            (s.through ??= new HashSet<object>()).Add(a); a.vx += way.x * p.shoves * .05f * Heft(a); a.vy += way.y * p.shoves * .03f * Heft(a); Bleed(a, at, way, Drops(harm + p.splash)); a.hit = way * (p.shoves * .09f); a.where = at; a.struck = a.age; Hurt(a, harm + p.splash, by, by == null, of); stops = !p.pierces && p.cuts == 0; return true;
        }
        return false;
    }
    void Refract(Actor a, Vector2 at, Projectile p, Actor by)
    {
        if (a.mirrored > 0) return; a.mirrored = 5; a.flash = 5; if (by == null) { a.wronged = true; a.calm = 900; } var back = p.Stronger(); app.shots.Ring(at, 12, p.colour); app.Noise("laser", at, .7f); for (int k = 0; k < 3; k++) { float r = Random.value * 6.2832f; app.shots.Launch(grid, at, new Vector2(Mathf.Cos(r), Mathf.Sin(r)), 0, back, 1, null, a); }
    }
    // what goes off reaches those about it; `arc`: it is a spark thrown by a sphere or a field, a ray as any other to one made of prisms
    public void Splash(Vector2 at, Projectile p, Shots.Shot s, bool arc = false)
    {
        if (p.splash <= 0) return; if (s.by != null) he.By = s.by.type.name; float r = Mathf.Max(3, p.hole); foreach (var a in list.ToArray()) if (!a.Dead && a.Off(at) < r && (s.through == null || !s.through.Contains(a)) && (s.by == null || Foes(s.by, a))) { if (a.type.refracts && (arc || p.Rays)) { Refract(a, a.Middle, arc ? p.Arc() : p, s.by); continue; } Bleed(a, a.Middle, (a.Middle - at).normalized, Drops(p.splash)); Hurt(a, p.splash, s.by, s.by == null, arc ? Proof.Shock : Kind_(p)); }
        foreach (var a in list) a.body?.Splashed(at, r, p.splash); if (s.by == null && !he.Dead && s.left_ && p.life > 2 && !(s.through != null && s.through.Contains(he)) && Off(at) < r) { he.By = Own; he.Struck(p.splash, 0, 0, false, true); }
        if (s.by != null && There && (s.through == null || !s.through.Contains(he)) && (Him - at).magnitude < r + 9) he.Struck(p.splash, 0, 0, false, true);
    }
    // those within it are drawn to a place, once
    public void Pull(Vector2 at, float r) { foreach (var a in list) { var d = at - a.Middle; float far = d.magnitude; if (a.Dead || far >= r || far < 2) continue; var by = d / far * (6 * (1 - .6f * far / r) * Heft(a)); a.vx += by.x; a.vy += by.y + 1; } }
    int owed; public void Swallow(Vector2 at, int r, Shots.Shot s)
    {
        var by = s.by; if (!he.Dead) { float off = Off(at); if (!s.left_ && by == null) s.left_ = off >= r; else if (off < r && (r > 10 || Vector2.Dot(s.speed, Him - at) > 0)) { he.By = by == null ? Own : by.type.name; he.Struck(Cells.Due(ref owed, 60), 0, 0); } }
        foreach (var a in list.ToArray()) { if (a.Dead) continue; float far = a.Off(at); if (far < r) Hurt(a, Cells.Due(ref a.owed, 60), by, by == null); if (far < 100) { var w = (at - a.Middle).normalized * (1 - far / 100) * .35f * Heft(a); a.vx += w.x; a.vy += w.y; } } }
    // the nearest of those he may be after, or, for one of them, whom it is after
    public Vector2? Nearest(Vector2 from, float least, HashSet<object> but, Actor by) { if (by != null) return by.him && There ? Him : by.foe?.Middle; Vector2? goal = null; foreach (var a in list) { if (a.Dead || but != null && but.Contains(a)) continue; float far = (a.Middle - from).magnitude; if (far < least) (least, goal) = (far, a.Middle); } return goal; }

    // ---- saved with the rest: those alive, where and how they are
    public void Slide(int dx, int dy)
    {
        var by = new Vector2(dx, dy); nav.Forget(); for (int k = 0; k < past.Length; k++) { past[k].at -= by; var f = past[k].fired; if (f != null) for (int j = 0; j < f.Count; j++) f[j] = (f[j].from - by, f[j].angle, f[j].what); } foreach (var a in list) { a.x -= dx; a.y -= dy; a.heed -= by; a.home -= by; a.goal -= by; a.want -= by; for (int k = 0; k < a.trail.Count; k++) a.trail[k] = (a.trail[k].p - by, a.trail[k].up); if (a.way != null) for (int k = 0; k < a.way.Count; k++) a.way[k] = (a.way[k].x - dx, a.way[k].y - dy); }
    }
    // `from`: where their places are told from
    public void Write(BinaryWriter w, List<Actor> of = null, Vector2 from = default) { var all = (of ?? list).FindAll(a => !a.Dead && !a.ghost); w.Write(all.Count); foreach (var a in all) { w.Write(Marked(a, all)); w.Write(a.x - from.x); w.Write(a.y - from.y); w.Write(a.life); w.Write(a.home.x - from.x); w.Write(a.home.y - from.y); w.Write(a.facing * (a.look + 2)); w.Write(a.calm); w.Write(a.brood); } }
    public void Read(BinaryReader r, Vector2 from = default)
    {
        int first = list.Count; for (int n = r.ReadInt32(); n > 0; n--) { var mark = r.ReadString().Split('|'); var t = ActorType.Of(mark[0]); int side; var a = new Actor { type = t, x = r.ReadSingle() + from.x, y = r.ReadSingle() + from.y, life = r.ReadSingle(), home = new Vector2(r.ReadSingle() + from.x, r.ReadSingle() + from.y), facing = (side = r.ReadInt32()) < 0 ? -1 : 1, calm = r.ReadInt32(), brood = r.ReadInt32() }; a.goal = a.home; if (Math.Abs(side) > 1) a.look = Math.Abs(side) - 2; if (t == null) continue;      // (with the way it faced goes which one it was; before there were any, only that)
            a.state = t.lies ? Actor.State.Rests : Actor.State.Wanders; a.life = Mathf.Clamp(a.life, 1, t.life); list.Add(a); Unmark(a, mark); }
        Unmarked(first);
    }
}
