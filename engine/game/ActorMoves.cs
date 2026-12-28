using System;
using System.Collections.Generic;
using Core;
using Engine;
using Random = Engine.Random;
using Vector2 = Engine.Vector2;

// What each of those who act does with what it knows: where it goes, how it gets there, and when it strikes or fires
public partial class Actors
{
    static readonly List<(int x, int y)> Nowhere = new List<(int x, int y)>();      // there is none: it is not looked for again until its time comes, as it takes the longest of all to find that out
    const int Lands_ = 10; const float Passes = 9;      // for how many steps after it lands a leap still hurts, and from how far off
    const int Paths = 2500, Blow = 26, Lands = 13;       // when so many squares have been gone through in a step, the rest wait for the next to look for their way; the steps a blow takes, and how many are left when it lands

    void Acts(Actor a)
    {
        var t = a.type; if (a.cool > 0) a.cool--; if (a.pounced > 0) a.pounced--; if (a.held > 0) a.held--; if (a.jumpless > 0) a.jumpless--; if (a.calm > 0) a.calm--; if (Does(a)) return;
        if (t.waits && app.Watched(a)) { a.vx = 0; a.vy = Mathf.Min(a.vy, 0); a.strike = 0; Fall(a); return; }      // (as still as a post while he looks)
        var goal = Goal(a); float off = a.Off(goal), gap = Gap(a); bool sees = a.Busy && a.since < 26; Vector2? to = null; float pace = 1; a.patience = Mathf.Max(a.patience, 1); bool eyed = false;
        switch (a.state)
        {
            // up to the ceiling, and still there until someone comes by
            case Actor.State.Rests: if (t.stalks && (a.face != 2 || Mathf.Abs(a.x - a.home.x) > 40)) { int x = Mathf.FloorToInt(a.home.x), y = Mathf.FloorToInt(a.home.y) + 8, n = 0; if (a.edge == 0) { while (n < 260 && !Stands(x, y + n)) n++; a.edge = n < 260 ? y + n : -1; } if (a.edge > 0) { to = new Vector2(x, a.edge - Half(a) - 3); pace = .5f; } } break;
            case Actor.State.Wanders:
                pace = .45f; if (t.gait == Gait.Stands) { if (a.age % 200 == a.id % 200) a.facing = -a.facing; break; }
                if ((a.goal - a.Middle).magnitude < 20 || a.age % 420 == a.id % 420) { a.goal = a.home + new Vector2(Random.Range(-150f, 150f), t.gait == Gait.Flies ? Random.Range(-50f, 60f) : t.gait == Gait.Crawls ? Random.Range(-60f, 90f) : 0); a.way = null; a.still = Random.Range(30, 240); if (app.Dread(a.goal.x, a.goal.y) > app.Dread(a.home.x, a.home.y)) a.goal = a.home; }
                if (a.still > 0) a.still--; else to = a.goal; break;
            case Actor.State.Looks: pace = .8f; if ((a.heed - a.Middle).magnitude > 26) to = a.heed; else if (a.age % 70 == 0) a.facing = -a.facing; break;
            case Actor.State.Flees: if (a.scared == 0 && !t.seeds && a.life > t.life * Mathf.Max(.6f, t.coward)) { a.state = Actor.State.Looks; break; } to = a.Middle + new Vector2(a.x < goal.x ? -260 : 260, 40); pace = 1.15f; if (off > 420) a.state = Actor.State.Looks; break;
            case Actor.State.Hunts:
                if (t.gait == Gait.Stands) break; to = t.swims ? goal + new Vector2(0, a.H * .8f) : goal;
                // still while he looks at it, but not for long; and after him when he does not
                if (t.stalks && a.him && a.life == t.life && off > 45) { eyed = app.Watched(a); a.eyed = eyed ? a.eyed + 1 : Math.Max(0, a.eyed - 3); if (eyed && a.eyed > 70) eyed = false; if (eyed) to = null; else if (off < 110) pace = .8f; }
                if (t.under && Mathf.Abs(goal.x - a.x) > 24) { int x = Mathf.FloorToInt(goal.x), y = Mathf.FloorToInt(goal.y) - 34; if (Stands(x, y) && Nav.Hard(grid.Get(x, y)) == 1 && Stands(x, y + 10)) to = new Vector2(goal.x, y); }
                if (a.Mad) { pace = 1.7f; if (a.age % 3 == 0) app.exhaust.Spark(a.Middle + new Vector2(0, a.H * .3f), new Color(1, .7f, .25f), new Color(.7f, .1f, .02f)); break; } if (!t.Fires) break; if (t.covers && a.left == 0 && a.cool > 12 && a.strike == 0 && a.since < 90) { to = Cover(a, goal); break; } if (!sees || off > t.range * .9f || !Clear(Hand(a), goal)) break; float keeps = t.keeps * Mathf.Max(.35f, 1 - .12f * a.misses);      // (nearer, the more it has missed; and where it has him in line)
                if (off < keeps * .7f && !t.above) { to = a.Middle + new Vector2(a.x < goal.x ? -90 : 90, t.gait == Gait.Flies ? 50 : 0); pace = .85f; } else if (off < keeps * 1.3f) to = t.above ? goal + new Vector2(Mathf.Sin(a.age * .02f + a.id) * 12, 54) : t.gait == Gait.Flies ? goal + new Vector2(Mathf.Sin(a.age * .011f + a.id) * keeps, 40 + keeps * .45f) : (Vector2?)null; break;
        }
        Wants(a, goal, off, sees, ref to, ref pace);
        if (a.nest > 0 && to is Vector2 out_ && !Keeps(a, out_)) to = Keeps(a, a.Middle) ? null : a.home;
        if (a.state == Actor.State.Hunts)
        {
            if (sees && a.left == 0 && a.strike == 0 && !a.Crawls) Faces(a, goal.x >= a.x ? 1 : -1);
            if ((t.bomb || a.Mad) && gap < 7) { Kill(a); return; }
            if (t.Fires && !a.Mad) Fires(a, goal, off, sees);
            // near enough, it strikes
            if (t.bite > 0 && a.strike == 0 && a.cool <= 0 && a.left == 0 && sees && gap < (t.keeps > 0 ? Mathf.Min(t.reach, 6) : t.reach)) { a.strike = Blow; a.cool = t.every; app.Noise("enemigo_ataque", a.Middle, .7f); }
            if (t.pounces && !eyed && sees && a.pounced == 0 && (!a.Crawls || a.landed >= Actor.Footed) && Keeps(a, goal) && a.strike == 0 && off > 22 && off < 90 + Mathf.Min(50, t.leap) * 1.3f + t.speed * .2f && a.grounded) { if (Arc(a, goal, out var leap, out int long_)) { (a.vx, a.vy) = (leap.x, leap.y); a.held = long_ + 6; a.landed = 0; a.pounced = 130; a.lunge = Lands_; a.grounded = false; a.y += 1; } else a.pounced = 14; }
            if (t.broods > 0 && --a.brood <= 0) { a.brood = t.broods; int kin = 0; foreach (var b in list) if (!b.Dead && b.type.id == t.brings && (b.Middle - a.Middle).magnitude < 320) kin++; if (kin < 7) for (int k = 0; k < 2; k++) { var c = Add(ActorType.Of(t.brings), new Vector2(a.x - a.facing * a.W * .4f, a.y + a.H * .4f)); if (c != null) { c.heed = goal; c.since = 0; c.patience = 600; c.state = Actor.State.Looks; c.vx = -a.facing * 1.2f; c.vy = 1.4f; c.held = 18; } } }
        }
        // a leap is a blow all along it, and for a moment after it lands: whoever it goes by is hurt, whichever way it faces
        if (a.lunge > 0) { if (a.grounded && a.held <= 2) a.lunge--; if (a.Busy && t.bite > 0 && gap < Passes) { a.lunge = 0; Pounds(a); } }
        if (a.strike > 0 && --a.strike == Lands) { if (t.swims) a.zaps = 42; else Lash(a); } if (a.zaps > 0) Zap(a, gap);
        var way = to == null || a.held > 0 ? default : Steer(a, to.Value); float speed = t.speed / 60 * pace * (a.strike > 0 ? .3f : 1) * (a.swings > .4f && t.gait != Gait.Flies ? .55f : 1) * (t.Fires && a.left > 0 && (t.gait == Gait.Walks || t.locks > 0) ? .3f : 1);
        if (t.swims) Swim(a, way, speed); else if (t.gait == Gait.Flies) Fly(a, way, speed); else if (t.gait == Gait.Crawls) Crawl(a, way, speed); else Walk(a, way, speed);
        Room(a);
    }
    // The leap that takes it to a place: tried along all of its way, as it goes through the air, and only made if nothing stops it before it is there. Where there is none it goes on by its own feet
    bool Arc(Actor a, Vector2 goal, out Vector2 leap, out int steps_)
    {
        var d = goal - a.Middle; float usual = Mathf.Clamp(d.magnitude / (2.2f + a.type.speed / 60), 12, 40); foreach (float share in new[] { 1, 1.4f, .75f })
        {
            float n = Mathf.Clamp(usual * share, 11, 52), vx = d.x / n, vy = d.y / n + Cells.Pull * n * .5f; if (vy > 4.8f) continue; float x = a.x, y = a.y + 1, v = vy; bool goes = true; for (int k = 0; k < n && goes; k++) { v -= Cells.Pull; x += vx; y += v; if (k % 2 == 0 && !Fits(a, x, y)) { goes = false; if (Mathf.Abs(x - goal.x) < a.W * .5f + 12 && Mathf.Abs(y + a.H * .5f - goal.y) < a.H * .5f + 18) { goes = true; break; } } }
            if (goes) { leap = new Vector2(vx, vy); steps_ = (int)n; return true; }
        }
        leap = default; steps_ = 0; return false;
    }
    // where what they are after cannot see it, near by and on foot; or, where there is no such place, further off
    Vector2 Cover(Actor a, Vector2 from)
    {
        if (a.edge > 0 && (a.age % 24 != a.id % 24 || !a.grounded)) { if (a.grounded) a.edge--; return a.goal; } a.edge = 24; int feet = Mathf.FloorToInt(a.y);
        for (int k = 0; k < 24; k++) { int x = Mathf.FloorToInt(a.x) + (k % 2 == 0 ? 1 : -1) * (k / 2) * 10, y = feet + 14; while (y > feet - 26 && !Bears(x, y - 1)) y--; if (y <= feet - 26 || !Fits(a, x, y) || Clear(from, new Vector2(x, y + a.H * .8f)) || Clear(from, new Vector2(x, y + a.H * .4f))) continue; return a.goal = new Vector2(x, y + a.H * .5f); }
        return a.goal = a.Middle + new Vector2(a.x < from.x ? -60 : 60, 0);
    }

    // ---- the way there
    Vector2 Steer(Actor a, Vector2 to)
    {
        var t = a.type; var d = to - a.Middle; if (d.magnitude < 6) return default; if (t.phases) return d.normalized;
        // (one that digs and goes up and down the same wall for three seconds goes straight there for one and a half)
        if (t.digs && a.Crawls) { if (d.magnitude < a.nearest - 4 || a.state != Actor.State.Hunts) (a.nearest, a.lost) = (d.magnitude, 0); else if (++a.lost > 270) (a.nearest, a.lost) = (d.magnitude, 0); if (a.lost > 180) return d.normalized; }
        if (t.gait == Gait.Flies && d.magnitude < 260 && Clear(a.Middle, to) && Clear(a.Middle + new Vector2(0, a.H * .5f), to + new Vector2(0, a.H * .5f)) && Clear(a.Middle - new Vector2(0, a.H * .5f), to - new Vector2(0, a.H * .4f))) { a.way = null; return d.normalized; }
        if ((a.way == null || --a.asked <= 0) && nav.spent < Paths)
        {
            a.asked = 45 + a.id % 30 + (a.state == Actor.State.Hunts ? 0 : 60); a.at = 0; a.way = nav.Way(t.gait, a.W, a.H, t.leap, t.digs ? t.drills ? 2 : 1 : 0, Mathf.FloorToInt(a.x), Mathf.FloorToInt(a.y + (a.Crawls ? a.H * .5f : 1)), Mathf.FloorToInt(to.x), Mathf.FloorToInt(to.y - (t.gait == Gait.Walks ? 14 : a.Crawls ? 0 : a.H * .5f)), a.jumpless > 0 ? 0 : t.Climbs) ?? Nowhere; a.bans = 0;
        }
        a.rise = a.ahead = 0; if (a.way == null || a.way.Count < 2) return t.gait == Gait.Walks ? new Vector2(Mathf.Sign(d.x), 0) : d.normalized;
        // the nearest of the places ahead, and the one after the next from there
        float least = float.MaxValue, mid = a.Crawls ? a.H * .5f - Nav.N * .5f : 0; int best = a.at; for (int k = a.at; k < Math.Min(a.way.Count, a.at + 7); k++) { float dx = a.way[k].x - a.x, dy = a.way[k].y - a.y - mid, far = dx * dx + dy * dy; if (far <= least) (least, best) = (far, k); }
        a.at = best; if (best >= a.way.Count - 1) return t.gait == Gait.Walks ? new Vector2(Mathf.Abs(d.x) < 5 ? 0 : Mathf.Sign(d.x), 0) : d.normalized;
        var next = a.way[Math.Min(a.way.Count - 1, best + 2)]; if (a.Crawls && a.grounded && a.held == 0 && (Over(a, best) || a.way == null)) return default; a.rise = next.y - a.y; a.ahead = Mathf.Max(a.way[best + 1].y, next.y) - a.y; float up = 0; if (t.gait == Gait.Walks) for (int k = best; k < Math.Min(a.way.Count, best + 7); k++) up = Mathf.Max(up, a.way[k].y - a.y);
        if (t.gait == Gait.Walks)
        {
            float by = Mathf.Abs(next.x - a.x) < 3 ? 0 : Mathf.Sign(next.x - a.x);
            // the way goes down here and a corner still holds it: off, by the side there is nothing under
            if (by == 0 && a.grounded && next.y < a.y - 6) { int y = Mathf.FloorToInt(a.y) - 1, l = Mathf.FloorToInt(a.X0); by = !Bears(l, y) ? -1 : !Bears(l + a.W - 1, y) ? 1 : a.facing; }
            return new Vector2(by, up);
        }
        return new Vector2(next.x - a.x, next.y - a.y - mid).normalized;
    }

    // where its way leaves the wall and goes on along another, it leaps to that one. If it cannot, for a while it looks for ways with no leaps in them
    bool Over(Actor a, int at)
    {
        if (a.jumpless > 0) return false; int from = at; while (from < a.way.Count && from < at + 4 && nav.Clings(a.way[from].x, a.way[from].y)) from++; if (from >= a.way.Count || from == at + 4) return false; int to = from; while (to < a.way.Count - 1 && !nav.Clings(a.way[to].x, a.way[to].y)) to++; if (to - from < 2) return false; if (a.landed < Actor.Footed) return from <= at + 1;      // (it waits at the edge until it can)
        for (int k = to; k < Math.Min(a.way.Count, to + 3); k++) if (Arc(a, new Vector2(a.way[k].x, a.way[k].y + Nav.N * .5f), out var leap, out int long_)) { (a.vx, a.vy) = (leap.x, leap.y); a.held = long_ + 2; a.landed = 0; if (a.type.pounces && a.state == Actor.State.Hunts) a.lunge = Lands_; a.grounded = false; a.at = to; a.bans = 0; return true; }
        if (from <= at + 1 && ++a.bans > 40) { a.jumpless = 400; a.way = null; } return false;
    }
    // ---- on foot. `way.y`: how high the way goes soon, in cells
    void Walk(Actor a, Vector2 way, float speed)
    {
        var t = a.type; int dir = Math.Sign(way.x); bool dir_ = way != default && a.way != null && a.way.Count > 1; a.grounded = a.vy <= .01f && !Fits(a, a.x, a.y - 1); bool wet = a.swings > .35f, floats = wet && t.side is not (Faction.Machines or Faction.Stones); if (a.grounded && a.held > 0 && a.age > 3 && a.vy <= 0) a.held = Math.Min(a.held, 2);
        if (dir != 0 && a.strike == 0 && a.left == 0 && !(a.state == Actor.State.Hunts && t.Fires && a.since < 26)) Faces(a, dir);
        if (a.held == 0) { float want = dir * speed, grip = a.grounded ? .28f : .12f; a.vx += Mathf.Clamp(want - a.vx, -grip, grip); }
        if (a.grounded && t.leap > 0 && a.held == 0 && dir != 0 && (way.y > 11 || a.stuck > 26)) { a.vy = Mathf.Sqrt(2 * Cells.Pull * Mathf.Min(t.leap, Mathf.Max(20, way.y + 9))); a.grounded = false; if (t.pounces && a.state == Actor.State.Hunts) a.lunge = Lands_; if (a.stuck > 26) { a.stuck = 0; a.way = null; } }
        // up a wall, or on its jets, as high as its way goes; and over the top of what it has beside it
        if (t.Climbs > 0 && a.held == 0 && dir_ && !floats && (a.rise > 8 || !a.grounded && (a.rise > -2 || a.ahead > -3 && dir != 0 && !Fits(a, a.x + dir * 4, a.y - 4))))
        {
            if (t.jets) { a.vy = Mathf.Min(1.9f, a.vy + .2f + Cells.Pull); app.exhaust.Thrust(new Vector2(a.x - a.facing * 4, a.y + a.H * .7f), a.vx, a.vy); }
            else { int wall = 0; for (int k = 1; k < 10 && wall == 0; k++) wall = !Fits(a, a.x + k, a.y) ? 1 : !Fits(a, a.x - k, a.y) ? -1 : 0; if (wall != 0) { a.vy = Mathf.Max(a.vy, Mathf.Clamp(speed * .8f, .9f, 2.2f) + Cells.Pull); a.vx = Mathf.Lerp(a.vx, wall * .8f, .3f); a.stuck = 0; } }
            // (under something that juts out, to the side where it can go on up)
            if (a.rise > 0 && a.vy > 0 && !Fits(a, a.x, a.y + 3)) for (int k = 1; k < 14; k++) { int side = Fits(a, a.x + k, a.y + 3) ? 1 : Fits(a, a.x - k, a.y + 3) ? -1 : 0; if (side == 0) continue; a.vx = side * 1.2f; break; }
        }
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
    // something has come to stand where it is: out of it, the nearest way (looked for now and then: with a large one it takes milliseconds); shut in for long, it is crushed
    void Free(Actor a)
    {
        if (a.buried % 8 == 0) for (int d = 1; d <= 14; d++) foreach (var (u, v) in new[] { (0, d), (-d, 0), (d, 0), (0, -d) }) if (Fits(a, a.x + u, a.y + v)) { a.x += u; a.y += v; a.buried = 0; return; }
        if (++a.buried > 60 && a.buried % 12 == 0) Hurt(a, 2, null, false); if (a.type.digs && a.buried % 7 == 0) Dig(a, new Vector2(a.facing, .3f));
    }

    // ---- over walls and ceilings: along whatever is near, at the same height over it all the time, round its corners and over its stones. `way`: where to, and only whether that is ahead or behind matters
    void Crawl(Actor a, Vector2 way, float speed)
    {
        var c = a.Middle; float high = a.type.box.h * .5f, near = float.MaxValue; int far = (int)high + 7, cx = Mathf.FloorToInt(c.x), cy = Mathf.FloorToInt(c.y); var from = Vector2.zero;
        if (a.held == 0) for (int v = -far; v <= far; v++) for (int u = -far + (v & 1); u <= far; u += 2)
        {
            float off = Mathf.Sqrt(u * u + v * v); if (off > far || off < .5f || !Bears(cx + u, cy + v)) continue; near = Mathf.Min(near, off); from -= new Vector2(u, v) / (off * off * off);
        }
        bool wet = a.swings > .4f, holds = near < high + 5 && from.sqrMagnitude > 1e-9f; a.grounded = holds; if (holds && a.landed < Actor.Footed) a.landed++;
        if (!holds)
        {
            // through the air it falls, or goes where it leapt; and through a liquid it swims, badly
            if (wet && a.held == 0 && way != default) { a.vx = Mathf.Lerp(a.vx, way.x * speed * .6f, .1f); a.vy = Mathf.Lerp(a.vy, way.y * speed * .6f, .1f); } else a.vy = Mathf.Max(-7, a.vy - Cells.Pull * (wet ? .3f : 1)); a.tilt = Turned(a.tilt, 0, 9); Level(a, 0); if (Mathf.Abs(a.vx) > .3f) a.facing = Math.Sign(a.vx);
            if (!Goes(a, a.vx, 0)) { a.vx *= -.2f; a.held = Math.Min(a.held, 1); } if (!Goes(a, 0, a.vy)) { a.vy = 0; a.held = Math.Min(a.held, 1); } if (!Fits(a, a.x, a.y)) Free(a); return;
        }
        var up = from.normalized; var along = new Vector2(up.y, -up.x); float lies = Mathf.Atan2(-up.x, up.y) * Mathf.Rad2Deg; a.tilt = Turned(a.tilt, lies, 11); Level(a, ((int)Mathf.Round(a.tilt / 90) % 4 + 4) % 4);
        // it goes on the way it went, and turns about only when what it wants has been behind for a while: at a corner that changes from one step to the next
        float on = Vector2.Dot(along, way); if (way != default && a.strike == 0) { if (Mathf.Abs(on) > .2f && Math.Sign(on) != a.facing) { if (++a.sway > (Mathf.Abs(on) > .8f ? 3 : 14)) { a.facing = Math.Sign(on); a.sway = 0; } } else a.sway = 0; }
        // what it is after lies off what it holds on to, and under it: it lets go
        if (way != default && way.y < -.5f && Vector2.Dot(up, way) > .75f && up.y < .3f) { if (++a.loose > 14) { a.loose = 0; a.held = 9; a.vx = up.x * 1.2f; a.vy = 0; return; } } else a.loose = 0;
        var want = up * Mathf.Clamp((high - near) * .3f, -1.4f, 1.4f); if (way != default) want += along * (a.facing * speed); a.vx = Mathf.Lerp(a.vx, want.x, .45f); a.vy = Mathf.Lerp(a.vy, want.y, .45f);
        float wx = a.x, wy = a.y; bool digs = a.type.digs && way != default && (a.lost > 180 || Mathf.Abs(on) < .6f && Vector2.Dot(up, way) < -.5f); if (digs) { (a.vx, a.vy) = (way.x * speed * .6f, way.y * speed * .6f); if (a.age % 6 == 0) Dig(a, way); }
        if (!Goes(a, a.vx, a.vy)) { if (!Goes(a, along.x * a.facing * speed + up.x * .8f, along.y * a.facing * speed + up.y * .8f)) Goes(a, up.x, up.y); }
        float went = Mathf.Sqrt((a.x - wx) * (a.x - wx) + (a.y - wy) * (a.y - wy)); a.stride += went;
        if (way != default && !digs && went < speed * .25f) { a.stuck++; if (a.type.digs && a.stuck % 6 == 0) Dig(a, way); if (a.stuck > 24) { a.stuck = 0; a.way = null; a.facing = -a.facing; } } else if (a.stuck > 0) a.stuck--; if (!Fits(a, a.x, a.y)) Free(a);
    }
    static float Turned(float from, float to, float most) { float d = (to - from) % 360; if (d > 180) d -= 360; if (d < -180) d += 360; from += Mathf.Clamp(d, -most, most); return from > 180 ? from - 360 : from < -180 ? from + 360 : from; }
    // it holds on to another side: its box is as wide as it was tall, about the same middle
    static void Level(Actor a, int face) { if (a.face == face) return; float middle = a.y + a.H * .5f; a.face = face; a.y = middle - a.H * .5f; }
    // as far as it gets that way, a cell at a time; false when not all of it
    bool Goes(Actor a, float dx, float dy)
    {
        float far = Mathf.Sqrt(dx * dx + dy * dy); int n = Mathf.CeilToInt(far); for (int k = 0; k < n; k++) { float x = a.x + dx / n, y = a.y + dy / n; if (Mathf.FloorToInt(x) == Mathf.FloorToInt(a.x) && Mathf.FloorToInt(y + a.H * .5f) == Mathf.FloorToInt(a.y + a.H * .5f) || Fits(a, x, y) || !Fits(a, a.x, a.y)) (a.x, a.y) = (x, y); else return false; } return true;
    }

    // ---- through the air
    void Fly(Actor a, Vector2 way, float speed)
    {
        var want = way * speed; want.y += Mathf.Sin(a.age * .06f + a.id) * .12f; float k = a.held > 0 ? .02f : .07f; a.vx += (want.x - a.vx) * k; a.vy += (want.y - a.vy) * k; float wx = a.x, wy = a.y; a.grounded = false; Side(a, a.vx, 0); Rise(a, a.vy); a.stride += .35f + Mathf.Abs(a.vx) * .5f; if (a.strike == 0 && a.left == 0 && Mathf.Abs(way.x) > .3f && !(a.state == Actor.State.Hunts && a.since < 26)) a.facing = Math.Sign(way.x);
        if (way != default && Mathf.Abs(a.x - wx) + Mathf.Abs(a.y - wy) < speed * .2f) { if (++a.stuck > 40) { a.stuck = 0; a.way = null; } } else if (a.stuck > 0) a.stuck--; if (!Fits(a, a.x, a.y)) Free(a);
    }
    // as a jellyfish does: a push that closes its bell, along its way and always somewhat upwards, and then it slows down and sinks until the next. What it is after being below, it lets itself sink
    void Swim(Actor a, Vector2 way, float speed)
    {
        const float Drag = .955f, Sinks = .017f; const int Beat = 50; if (a.beat > 0) a.beat--; bool down = way != default && way.y < -.55f; a.grounded = false;
        // (a push carries it `far` cells in all: as many as it goes in a beat, and those it sinks meanwhile)
        if (a.beat == 0 && a.held == 0 && a.zaps == 0) { float far = speed * Beat, up = Sinks / (1 - Drag) * Beat * (down ? .25f : 1); a.vx += way.x * far * (1 - Drag); a.vy += (way.y * far + up) * (1 - Drag); a.beat = Beat - 4 + a.id % 9; a.stride = 0; }
        a.vx *= Drag; a.vy = a.vy * Drag - Sinks; float wx = a.x, wy = a.y; Side(a, a.vx, 0); Rise(a, a.vy); a.stride += 24f / Beat; a.tilt = Turned(a.tilt, Mathf.Clamp(-a.vx * 26, -40, 40), 2); if (a.strike == 0 && a.zaps == 0 && Mathf.Abs(way.x) > .3f) a.facing = Math.Sign(way.x);
        if (way != default && Mathf.Abs(a.x - wx) + Mathf.Abs(a.y - wy) < .05f) { if (++a.stuck > 60) { a.stuck = 0; a.way = null; } } else if (a.stuck > 0) a.stuck--; if (!Fits(a, a.x, a.y)) Free(a);
    }
    // its discharge: into whom it is after and nobody else, for as long as they stay within its reach, and into what they stand on or in
    void Zap(Actor a, float gap)
    {
        if (--a.zaps % 6 != 0) return; var from = new Vector2(a.x, a.y + a.H * .3f); var to = Goal(a); if (!a.Busy || gap > a.type.reach + 6 || !Clear(from, to)) return; app.Noise("enemigo_ataque", from, .4f);
        for (int k = -1; k < 2; k++) app.shots.Arc(from + new Vector2(k * a.W * .35f, 0), to + new Vector2(Random.Range(-4f, 4f), Random.Range(-8f, 8f)), 0x8fdcff);
        if (a.him) { he.Struck(a.type.bite, 0, 0); grid.Electrify(Mathf.FloorToInt(he.X + Player.Wide * .5f), Mathf.FloorToInt(he.Y) - 1); } else if (a.foe != null) { var foe = a.foe; grid.Electrify(Mathf.FloorToInt(foe.x), Mathf.FloorToInt(foe.y) - 1); Hurt(foe, a.type.bite, a, false); }
    }
    // they do not stand one inside another
    void Room(Actor a) { if (a.type.gait == Gait.Stands || (steps + a.id) % 4 != 0) return; if (a.type.phases || a.on > 0) return; foreach (var b in list) { if (b == a || b.Dead || b.on > 0 || b.type.phases || Mathf.Abs(b.x - a.x) > (a.W + b.W) * .4f || Mathf.Abs(b.y - a.y) > (a.H + b.H) * .4f) continue; float way = a.x == b.x ? (a.id < b.id ? 1 : -1) : Mathf.Sign(a.x - b.x); if (Fits(a, a.x + way, a.y)) a.x += way * .6f; return; } }

    // what is in its way comes away: what is not too hard
    void Dig(Actor a, Vector2 way)
    {
        int x0 = Mathf.FloorToInt(a.X0 + way.x * 5) - 1, y0 = Mathf.FloorToInt(a.y + way.y * 5), n = 0; for (int v = way.y < -.3f ? -3 : 0; v < a.H + 2; v++) for (int u = 0; u < a.W + 2; u++) { int x = x0 + u, y = y0 + v; if (!grid.In(x, y) || !Stands(x, y) && grid.KindAt(x, y) != Kind.Powder || grid.Holds(x, y) || x < 5 || y < 5 || x > grid.W - 6 || y > grid.H - 6) continue; var m = grid.Get(x, y); int hard = Nav.Hard(m); if (hard > (a.type.drills ? 2 : 1) || m is Mat.Granite or Mat.Obsidian && Random.value < .6f) continue; if (++n > 130) return; grid.Set(x, y, Mat.Air); if (Random.value < .06f) app.exhaust.Spark(new Vector2(x, y), new Color(1, .8f, .5f), new Color(.4f, .3f, .2f)); }
        if (n > 0 && a.age % 3 == 0) app.Noise("enemigo_cava", a.Middle, .5f);
    }

    void Pounds(Actor a)
    {
        var t = a.type; int to = Math.Abs(a.vx) > .2f ? Math.Sign(a.vx) : Goal(a).x > a.x ? 1 : -1; a.strike = Lands; a.cool = t.every; a.vx *= .4f; app.Noise("enemigo_ataque", a.Middle, .7f); if (a.ghost) { if (Random.value < .4f) Fades(a); return; } if (a.him && t.clings && Clings(a)) return; if (a.him) Stings(a);
        if (a.him) he.Struck(t.bite, to * (1.3f + t.shoves * .5f), .9f, true); else if (a.foe is Actor b) { b.vx += to * Heft(b); b.vy += .4f * Heft(b); Bleed(b, b.Middle, new Vector2(to, .3f), 5); Hurt(b, t.bite, a, false); }
    }
    // ---- the blow lands on whoever is before it
    void Lash(Actor a)
    {
        if (a.ghost) { if (Random.value < .4f) Fades(a); return; } var t = a.type; bool wide = t.reach > 30; bool Gets(Vector2 p, float w, float h) => a.Crawls ? Mathf.Max(Mathf.Abs(p.x - a.x) - w - a.W * .5f, Mathf.Abs(p.y - a.y - a.H * .5f) - h - a.H * .5f) < t.reach + 2 : wide ? a.Off(p) < t.reach : p.x + w > (a.facing > 0 ? a.x : a.X0 - t.reach) && p.x - w < (a.facing > 0 ? a.x + a.W * .5f + t.reach : a.x) && p.y + h > a.y - 4 && p.y - h < a.y + a.H + 6;
        if (wide && t.gait != Gait.Stands) app.shots.Ring(a.Middle, (int)t.reach, 0xb48aff); int to = a.Crawls ? a.x < Goal(a).x ? 1 : -1 : a.facing; float push = to * t.shoves;
        if (There && Gets(new Vector2(he.X + Player.Wide * .5f, he.Y + he.High * .5f), Player.Wide * .5f, he.High * .5f)) { Stings(a); he.Struck(t.bite, wide ? Mathf.Sign(Him.x - a.x) * t.shoves * .5f : push * .5f + to * .5f, t.shoves > 0 ? 1.6f : .6f, true); }
        foreach (var b in list.ToArray()) if (b != a && !b.Dead && Foes(a, b) && (!b.type.wary || b.calm > 0 || a.foe == b) && Gets(b.Middle, b.W * .5f, b.H * .5f)) { b.vx += (push + to) * .6f * Heft(b); b.vy += t.shoves * .25f * Heft(b); Bleed(b, b.Middle, new Vector2(to, .3f), 5); Hurt(b, t.bite, a, false); }
    }

    // ---- what it fires: it aims for a moment, ahead of who moves, and then all of them, one after another
    public Vector2 Hand(Actor a) => new Vector2(a.x, a.y + a.H * (a.type.gait == Gait.Walks ? a.type.side == Faction.Plague || a.H == 30 ? .75f : .68f : a.type.gait == Gait.Stands ? .82f : .5f));
    void Fires(Actor a, Vector2 goal, float off, bool sees)
    {
        var t = a.type; var p = t.shot; var from = Hand(a); if (p.sees == 0 && p.cuts == 0) goal += (a.him ? new Vector2(he.Vx, he.Vy) : a.foe != null ? new Vector2(a.foe.vx, a.foe.vy) : default) * ((goal - from).magnitude / Mathf.Max(1, p.fastest) * (t.level > 1 ? .8f : .5f)); var d = goal - from; if (p.falls > 0) { float n = d.magnitude / Mathf.Max(.5f, p.fastest); d.y += p.falls * n * n * .5f; } float to = Mathf.Clamp(Mathf.Atan2(d.y, Mathf.Abs(d.x)) * Mathf.Rad2Deg, -72, 72); if (!Locked(a)) a.aim = Mathf.MoveTowards(a.aim, sees || t.pierces || t.saps ? to : 0, 3.5f);
        if (a.left == 0) { if (a.cool <= 0 && (sees || (t.pierces || t.saps) && a.since < 240) && off < t.range && (t.gait != Gait.Walks || a.grounded || t.jets) && a.strike == 0 && (t.pierces || t.saps && !sees && off > 46 || Clear(from, a.him ? Him : goal))) { if (p.blast == 0) a.misses++; a.left = t.salvo; a.next = t.locks > 0 ? t.locks + 16 : t.level > 2 && t.salvo == 1 ? 34 : 16; for (int k = 0; k < t.rays; k++) a.rays[k] = Random.Range(-.9f, 4.04f); a.cool = (int)(t.wait * (a.led > 0 ? .7f : 1)) + a.next + t.salvo * t.gap + Random.Range(0, 25); } return; }
        if (--a.next > 0) return;
        do { a.next = Math.Max(1, t.gap); a.left--; float s = (a.aim + Random.Range(-t.fan, t.fan) * (a.led > 0 ? .45f : 1)) * Mathf.Deg2Rad; var way = new Vector2(Mathf.Cos(s) * a.facing, Mathf.Sin(s)); app.shots.Launch(grid, from, way, a.W * .5f + 7, p, 1, null, a); for (int k = 0; k < t.rays; k++) app.shots.Launch(grid, Tip(a, k), new Vector2(Mathf.Cos(a.rays[k]), Mathf.Sin(a.rays[k])), 3, p, 1, null, a); a.vx -= way.x * p.shoves * .004f; Fired(a, from, way); } while (t.gap == 0 && a.left > 0);
        app.Noise(p.look == Projectile.Look.Beam ? "laser" : "disparo", from, .6f); Noise(from, .7f, a);
    }
    // it has settled where it fires, and that is seen: there is time to get out of the way
    public static bool Locked(Actor a) => a.left > 0 && a.next <= a.type.locks;
    // where each of those that go any way comes out: along the top of it
    public static Vector2 Tip(Actor a, int k) => new Vector2(a.x + a.W * (k / (float)Math.Max(1, a.type.rays - 1) - .5f) * .8f, a.y + a.H * (k is 1 or 2 ? .98f : .86f));
    public bool Aims(Actor a) => a.left > 0 && a.next > 8;      // (a moment before: whoever looks can tell)
}
