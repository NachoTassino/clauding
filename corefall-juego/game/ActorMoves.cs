using System;
using Core;
using Engine;
using Random = Engine.Random;
using Vector2 = Engine.Vector2;

// What each of those who act does with what it knows: where it goes, how it gets there, and when it strikes or fires
public partial class Actors
{
    int paths;                                           // ways looked for in this step: no more than so many, the rest wait for the next
    const int Paths = 4, Blow = 26, Lands = 13;          // and the steps a blow takes, and how many are left when it lands

    void Acts(Actor a)
    {
        if (steps != counted) { counted = steps; paths = 0; }
        var t = a.type; if (a.cool > 0) a.cool--; if (a.pounced > 0) a.pounced--; if (a.held > 0) a.held--; if (a.calm > 0) a.calm--;
        if (t.waits && app.Watched(a)) { a.vx = 0; a.vy = Mathf.Min(a.vy, 0); a.strike = 0; Fall(a); return; }      // (as still as a post while he looks)
        var goal = Goal(a); float off = a.Off(goal), gap = Gap(a); bool sees = a.Busy && a.since < 26; Vector2? to = null; float pace = 1; a.patience = Mathf.Max(a.patience, 1);
        switch (a.state)
        {
            case Actor.State.Wanders:
                pace = .45f; if (t.gait == Gait.Stands) { if (a.age % 200 == a.id % 200) a.facing = -a.facing; break; }
                if ((a.goal - a.Middle).magnitude < 20 || a.age % 420 == a.id % 420) { a.goal = a.home + new Vector2(Random.Range(-150f, 150f), t.gait == Gait.Flies ? Random.Range(-50f, 60f) : t.gait == Gait.Crawls ? Random.Range(-60f, 90f) : 0); a.way = null; a.still = Random.Range(30, 240); }
                if (a.still > 0) a.still--; else to = a.goal; break;
            case Actor.State.Looks: pace = .8f; if ((a.heed - a.Middle).magnitude > 26) to = a.heed; else if (a.age % 70 == 0) a.facing = -a.facing; break;
            case Actor.State.Flees: to = a.Middle + new Vector2(a.x < goal.x ? -260 : 260, 40); pace = 1.15f; if (off > 420) a.state = Actor.State.Looks; break;
            case Actor.State.Hunts:
                if (t.gait == Gait.Stands) break; to = goal; if (!t.Fires) break; if (!sees || off > t.range * .9f) break;
                if (off < t.keeps * .7f) { to = a.Middle + new Vector2(a.x < goal.x ? -90 : 90, t.gait == Gait.Flies ? 50 : 0); pace = .85f; } else if (off < t.keeps * 1.3f) to = t.gait == Gait.Flies ? goal + new Vector2(Mathf.Sin(a.age * .011f + a.id) * t.keeps, 40 + t.keeps * .45f) : (Vector2?)null; break;
        }
        if (a.state == Actor.State.Hunts)
        {
            if (sees && a.left == 0 && a.strike == 0) a.facing = goal.x >= a.x ? 1 : -1;
            if (t.bomb && gap < 7) { Kill(a); return; }
            if (t.Fires) Fires(a, goal, off, sees);
            // near enough, it strikes
            if (t.bite > 0 && a.strike == 0 && a.cool <= 0 && a.left == 0 && sees && gap < (t.Fires ? Mathf.Min(t.reach, 6) : t.reach)) { a.strike = Blow; a.cool = t.every; app.Noise("enemigo_ataque", a.Middle, .7f); }
            if (t.pounces && sees && a.pounced == 0 && a.strike == 0 && off > 22 && off < 60 + t.leap * 1.3f + t.speed * .2f && (a.grounded || t.gait == Gait.Crawls)) { var d = goal - a.Middle; float n = Mathf.Clamp(d.magnitude / (2.2f + t.speed / 60), 12, 46); a.vx = d.x / n; a.vy = Mathf.Min(4.2f, d.y / n + Cells.Pull * n * .5f); a.held = (int)n + 6; a.pounced = 170; a.grounded = false; a.y += 1; }
            if (t.broods > 0 && --a.brood <= 0) { a.brood = t.broods; int kin = 0; foreach (var b in list) if (!b.Dead && b.type.id == t.brings && (b.Middle - a.Middle).magnitude < 320) kin++; if (kin < 7) for (int k = 0; k < 2; k++) { var c = Add(ActorType.Of(t.brings), new Vector2(a.x - a.facing * a.W * .4f, a.y + a.H * .4f)); if (c != null) { c.heed = goal; c.since = 0; c.patience = 600; c.state = Actor.State.Looks; c.vx = -a.facing * 1.2f; c.vy = 1.4f; c.held = 18; } } }
        }
        if (a.held > 0 && a.pounced > 0 && t.bite > 0 && a.Busy && a.strike == 0 && gap < 3) { a.strike = Lands + 1; a.vx *= .3f; }
        if (a.strike > 0 && --a.strike == Lands) Lash(a);
        var way = to == null || a.held > 0 ? default : Steer(a, to.Value); float speed = t.speed / 60 * pace * (a.strike > 0 ? .3f : 1) * (a.swings > .4f && t.gait != Gait.Flies ? .55f : 1) * (t.Fires && a.left > 0 && t.gait == Gait.Walks ? .35f : 1);
        if (t.gait == Gait.Flies) Fly(a, way, speed); else if (t.gait == Gait.Crawls) Crawl(a, way, speed); else Walk(a, way, speed);
        Room(a);
    }
    int counted;

    // ---- the way there
    Vector2 Steer(Actor a, Vector2 to)
    {
        var t = a.type; var d = to - a.Middle; if (d.magnitude < 6) return default;
        if (t.gait == Gait.Flies && d.magnitude < 260 && Clear(a.Middle, to) && Clear(a.Middle + new Vector2(0, a.H * .5f), to + new Vector2(0, a.H * .5f)) && Clear(a.Middle - new Vector2(0, a.H * .5f), to - new Vector2(0, a.H * .4f))) { a.way = null; return d.normalized; }
        if ((a.way == null || --a.asked <= 0) && paths < Paths)
        {
            paths++; a.asked = 45 + a.id % 30 + (a.state == Actor.State.Hunts ? 0 : 60); a.at = 0; a.way = nav.Way(t.gait, a.W, a.H, t.leap, t.digs, Mathf.FloorToInt(a.x), Mathf.FloorToInt(a.y + 1), Mathf.FloorToInt(to.x), Mathf.FloorToInt(to.y - (t.gait == Gait.Walks ? 14 : a.H * .5f)));
        }
        if (a.way == null || a.way.Count < 2) return t.gait == Gait.Walks ? new Vector2(Mathf.Sign(d.x), 0) : d.normalized;
        // the nearest of the places ahead, and the one after the next from there
        float least = float.MaxValue; int best = a.at; for (int k = a.at; k < Math.Min(a.way.Count, a.at + 7); k++) { float dx = a.way[k].x - a.x, dy = a.way[k].y - a.y, far = dx * dx + dy * dy; if (far <= least) (least, best) = (far, k); }
        a.at = best; if (best >= a.way.Count - 1) return t.gait == Gait.Walks ? new Vector2(Mathf.Abs(d.x) < 5 ? 0 : Mathf.Sign(d.x), 0) : d.normalized;
        var next = a.way[Math.Min(a.way.Count - 1, best + 2)]; float up = 0; if (t.gait == Gait.Walks) for (int k = best; k < Math.Min(a.way.Count, best + 7); k++) up = Mathf.Max(up, a.way[k].y - a.y);
        if (t.gait == Gait.Walks)
        {
            float by = Mathf.Abs(next.x - a.x) < 3 ? 0 : Mathf.Sign(next.x - a.x);
            // the way goes down here and a corner still holds it: off, by the side there is nothing under
            if (by == 0 && a.grounded && next.y < a.y - 6) { int y = Mathf.FloorToInt(a.y) - 1, l = Mathf.FloorToInt(a.X0); by = !Bears(l, y) ? -1 : !Bears(l + a.W - 1, y) ? 1 : a.facing; }
            return new Vector2(by, up);
        }
        return new Vector2(next.x - a.x, next.y - a.y).normalized;
    }

    // ---- on foot. `way.y`: how high the way goes soon, in cells
    void Walk(Actor a, Vector2 way, float speed)
    {
        var t = a.type; int dir = Math.Sign(way.x); a.grounded = a.vy <= .01f && !Fits(a, a.x, a.y - 1); bool wet = a.swings > .35f, floats = wet && t.side is not (Faction.Machines or Faction.Stones); if (a.grounded && a.held > 0 && a.age > 3 && a.vy <= 0) a.held = Math.Min(a.held, 2);
        if (dir != 0 && a.strike == 0 && a.left == 0 && !(a.state == Actor.State.Hunts && t.Fires && a.since < 26)) a.facing = dir;
        if (a.held == 0) { float want = dir * speed, grip = a.grounded ? .28f : .12f; a.vx += Mathf.Clamp(want - a.vx, -grip, grip); }
        if (a.grounded && t.leap > 0 && a.held == 0 && dir != 0 && (way.y > 11 || a.stuck > 26)) { a.vy = Mathf.Sqrt(2 * Cells.Pull * Mathf.Min(t.leap, Mathf.Max(20, way.y + 9))); a.grounded = false; if (a.stuck > 26) { a.stuck = 0; a.way = null; } }
        a.vy = floats ? Mathf.Clamp(a.vy + .06f, -.7f, .8f) : wet ? Mathf.Max(-1.2f, a.vy - Cells.Pull) : Mathf.Max(-7, a.vy - Cells.Pull);
        float was = a.x; Side(a, a.vx, a.H > 38 ? 15 : a.H < 16 ? 7 : 11); Rise(a, a.vy); a.stride += Mathf.Abs(a.x - was);
        if (dir != 0 && Mathf.Abs(a.x - was) < speed * .25f && a.held == 0 && a.strike == 0) { a.stuck++; if (t.digs && a.stuck % 5 == 0) Dig(a, new Vector2(dir, way.y > 14 ? .7f : 0)); if (a.stuck > 90) { a.stuck = 0; a.way = null; } } else if (a.stuck > 0) a.stuck--;
        if (Fits(a, a.x, a.y)) a.buried = 0; else Free(a);
    }
    void Fall(Actor a) { a.vy = Mathf.Max(-7, a.vy - Cells.Pull); Rise(a, a.vy); if (a.type.gait == Gait.Flies) a.vy = 0; }
    // sideways, cell by cell, up what is no higher than a step, and down with the ground
    void Side(Actor a, float by, int stair)
    {
        float left = Mathf.Abs(by); int dir = Math.Sign(by); while (left > 0)
        {
            float hop = Mathf.Min(1, left); left -= hop; float to = a.x + dir * hop; if (Mathf.FloorToInt(to - a.W * .5f) == Mathf.FloorToInt(a.X0) || Fits(a, to, a.y)) { a.x = to; if (a.grounded && Fits(a, a.x, a.y - 1)) for (int k = 1; k <= 5; k++) if (!Fits(a, a.x, a.y - k - 1)) { a.y -= k; break; } continue; }
            int up = 1; while (up <= stair && !Fits(a, to, a.y + up)) up++; if (up > stair || !a.grounded && a.swings < .2f && up > 4) { a.vx = 0; return; } a.x = to; a.y += up; a.vy = Mathf.Max(0, a.vy); left -= up * .35f;
        }
    }
    void Rise(Actor a, float by)
    {
        float left = Mathf.Abs(by); int dir = Math.Sign(by); while (left > 0) { float hop = Mathf.Min(1, left); left -= hop; float to = a.y + dir * hop; if (Mathf.FloorToInt(to) == Mathf.FloorToInt(a.y) || Fits(a, a.x, to)) a.y = to; else { if (dir < 0) { a.y = Mathf.Floor(a.y); a.grounded = true; } a.vy = 0; return; } }
    }
    // something has come to stand where it is: out of it, the nearest way; shut in for long, it is crushed
    void Free(Actor a)
    {
        for (int d = 1; d <= 14; d++) foreach (var (u, v) in new[] { (0, d), (-d, 0), (d, 0), (0, -d) }) if (Fits(a, a.x + u, a.y + v)) { a.x += u; a.y += v; a.buried = 0; return; }
        if (++a.buried > 60 && a.buried % 12 == 0) Hurt(a, 2, null, false); if (a.type.digs && a.buried % 7 == 0) Dig(a, new Vector2(a.facing, .3f));
    }

    // ---- over walls and ceilings
    void Crawl(Actor a, Vector2 way, float speed)
    {
        int x0 = Mathf.FloorToInt(a.X0), y0 = Mathf.FloorToInt(a.y); bool Row(int y) { for (int u = 0; u < a.W; u += 2) if (Bears(x0 + u, y)) return true; return false; } bool Column(int x) { for (int v = 0; v < a.H; v += 2) if (Bears(x, y0 + v)) return true; return false; }
        bool under = Row(y0 - 1) || Row(y0 - 3), over = Row(y0 + a.H) || Row(y0 + a.H + 2), right = Column(x0 + a.W) || Column(x0 + a.W + 2), left = Column(x0 - 1) || Column(x0 - 3); bool holds = (under || over || right || left) && a.held == 0;
        if (!holds) { a.vy = Mathf.Max(-7, a.vy - Cells.Pull); float x = a.x; Side(a, a.vx, 3); Rise(a, a.vy); a.vx *= .995f; a.grounded = false; if (a.held > 0) { a.face = 0; if (a.vx != 0) a.facing = Math.Sign(a.vx); } if (!Fits(a, a.x, a.y)) Free(a); return; }
        a.grounded = under; bool up = Mathf.Abs(way.y) > Mathf.Abs(way.x); bool On(int f) => f == 0 ? under : f == 1 ? right : f == 2 ? over : left; if (!On(a.face) || a.age % 8 == 0) a.face = up && (right || left) ? right ? 1 : 3 : under ? 0 : over ? 2 : right ? 1 : left ? 3 : 0;
        a.vx += Mathf.Clamp(way.x * speed - a.vx, -.25f, .25f); a.vy += Mathf.Clamp(way.y * speed - a.vy, -.25f, .25f); float wx = a.x, wy = a.y; if (way == default) { a.vx = a.vy = 0; } else { if (Mathf.Abs(way.x) < .35f && !(right || left) && way.y != 0) a.vx += .3f * a.facing * speed; Side(a, a.vx, under ? 7 : 2); Rise(a, a.vy); }
        float went = Mathf.Abs(a.x - wx) + Mathf.Abs(a.y - wy); a.stride += went; if (a.strike == 0 && Mathf.Abs(way.x) > .2f) a.facing = Math.Sign(way.x);
        if (way != default && went < speed * .25f) { a.stuck++; if (a.type.digs && a.stuck % 6 == 0) Dig(a, way); if (a.stuck > 40) { a.stuck = 0; a.way = null; a.vx = -way.x * speed; } } else if (a.stuck > 0) a.stuck--; if (!Fits(a, a.x, a.y)) Free(a);
    }

    // ---- through the air
    void Fly(Actor a, Vector2 way, float speed)
    {
        var want = way * speed; want.y += Mathf.Sin(a.age * .06f + a.id) * .12f; float k = a.held > 0 ? .02f : .07f; a.vx += (want.x - a.vx) * k; a.vy += (want.y - a.vy) * k; float wx = a.x, wy = a.y; a.grounded = false; Side(a, a.vx, 0); Rise(a, a.vy); a.stride += .35f + Mathf.Abs(a.vx) * .5f; if (a.strike == 0 && a.left == 0 && Mathf.Abs(way.x) > .3f && !(a.state == Actor.State.Hunts && a.since < 26)) a.facing = Math.Sign(way.x);
        if (way != default && Mathf.Abs(a.x - wx) + Mathf.Abs(a.y - wy) < speed * .2f) { if (++a.stuck > 40) { a.stuck = 0; a.way = null; } } else if (a.stuck > 0) a.stuck--; if (!Fits(a, a.x, a.y)) Free(a);
    }
    // they do not stand one inside another
    void Room(Actor a) { if (a.type.gait == Gait.Stands || (steps + a.id) % 4 != 0) return; foreach (var b in list) { if (b == a || b.Dead || Mathf.Abs(b.x - a.x) > (a.W + b.W) * .4f || Mathf.Abs(b.y - a.y) > (a.H + b.H) * .4f) continue; float way = a.x == b.x ? (a.id < b.id ? 1 : -1) : Mathf.Sign(a.x - b.x); if (Fits(a, a.x + way, a.y)) a.x += way * .6f; return; } }

    // what is in its way comes away: what is not too hard, some of it as rubble
    void Dig(Actor a, Vector2 way)
    {
        int x0 = Mathf.FloorToInt(a.X0 + way.x * 5) - 1, y0 = Mathf.FloorToInt(a.y + way.y * 5), n = 0; for (int v = way.y < -.3f ? -3 : 0; v < a.H + 2; v++) for (int u = 0; u < a.W + 2; u++) { int x = x0 + u, y = y0 + v; if (!grid.In(x, y) || !Stands(x, y) && grid.KindAt(x, y) != Kind.Powder || grid.Holds(x, y) || x < 5 || y < 5 || x > grid.W - 6 || y > grid.H - 6) continue; var m = grid.Get(x, y); if (Core.Material.All[(int)m].tough > 10) continue; if (++n > 130) return; grid.Set(x, y, Stands(x, y) && Random.value < .12f && Core.Material.All[(int)m].loosens != Mat.Air ? Core.Material.All[(int)m].loosens : Mat.Air); if (Random.value < .06f) app.exhaust.Spark(new Vector2(x, y), new Color(1, .8f, .5f), new Color(.4f, .3f, .2f)); }
        if (n > 0 && a.age % 3 == 0) app.Noise("enemigo_cava", a.Middle, .5f);
    }

    // ---- the blow lands on whoever is before it
    void Lash(Actor a)
    {
        var t = a.type; bool wide = t.reach > 30; bool Gets(Vector2 p, float w, float h) => wide ? a.Off(p) < t.reach : p.x + w > (a.facing > 0 ? a.x : a.X0 - t.reach) && p.x - w < (a.facing > 0 ? a.x + a.W * .5f + t.reach : a.x) && p.y + h > a.y - 4 && p.y - h < a.y + a.H + 6;
        if (wide) app.shots.Ring(a.Middle, (int)t.reach, 0xb48aff); float push = a.facing * t.shoves;
        if (There && Gets(new Vector2(he.X + Player.Wide * .5f, he.Y + Player.Tall * .5f), Player.Wide * .5f, Player.Tall * .5f)) he.Struck(t.bite, wide ? Mathf.Sign(Him.x - a.x) * t.shoves * .5f : push * .5f + a.facing * .5f, t.shoves > 0 ? 1.6f : .6f);
        foreach (var b in list.ToArray()) if (b != a && !b.Dead && ActorType.Foes(t.side, b.type.side) && (!b.type.wary || b.calm > 0 || a.foe == b) && Gets(b.Middle, b.W * .5f, b.H * .5f)) { b.vx += (push + a.facing) * .6f * Heft(b); b.vy += t.shoves * .25f * Heft(b); Bleed(b, b.Middle, new Vector2(a.facing, .3f), 5); Hurt(b, t.bite, a, false); }
    }

    // ---- what it fires: it aims for a moment, and then all of them, one after another
    public Vector2 Hand(Actor a) => new Vector2(a.x, a.y + a.H * (a.type.gait == Gait.Walks ? a.type.side == Faction.Plague || a.H == 30 ? .75f : .68f : a.type.gait == Gait.Stands ? .82f : .5f));
    void Fires(Actor a, Vector2 goal, float off, bool sees)
    {
        var t = a.type; var p = t.shot; var from = Hand(a); var d = goal - from; if (p.falls > 0) { float n = d.magnitude / Mathf.Max(.5f, p.fastest); d.y += p.falls * n * n * .5f; } float to = Mathf.Clamp(Mathf.Atan2(d.y, Mathf.Abs(d.x)) * Mathf.Rad2Deg, -72, 72); a.aim = Mathf.MoveTowards(a.aim, sees ? to : 0, 3.5f);
        if (a.left == 0) { if (a.cool <= 0 && sees && off < t.range && (t.gait != Gait.Walks || a.grounded) && a.strike == 0) { a.left = t.salvo; a.next = t.level > 2 && t.salvo == 1 ? 34 : 16; a.cool = t.wait + a.next + t.salvo * t.gap + Random.Range(0, 25); } return; }
        if (--a.next > 0) return;
        do { a.next = Math.Max(1, t.gap); a.left--; float s = (a.aim + Random.Range(-t.fan, t.fan)) * Mathf.Deg2Rad; var way = new Vector2(Mathf.Cos(s) * a.facing, Mathf.Sin(s)); app.shots.Launch(grid, from, way, a.W * .5f + 7, p, 1, null, a); a.vx -= way.x * p.shoves * .004f; } while (t.gap == 0 && a.left > 0);
        app.Noise(p.look == Projectile.Look.Beam ? "laser" : "disparo", from, .6f); Noise(from, .7f, a);
    }
    public bool Aims(Actor a) => a.left > 0 && a.next > 8;      // (a moment before: whoever looks can tell)
}
