using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Core;
using Engine;
using Random = Engine.Random;
using Vector2 = Engine.Vector2;

// What comes out of who is hurt, bodies that are cut to pieces, getting up again, the mites and their nest; and of him: his knees, his kick and his own shots
partial class SelfTest
{
    void Gore()
    {
        var wrong = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); } void End(string name, string how) { Add(name, wrong.Count == 0, wrong.Count == 0 ? how : "WRONG: " + string.Join(", ", wrong)); wrong.Clear(); }
        Actor Put(string id, float x, float y = 13) => app.actors.Add(ActorType.Of(id), new Vector2(x, y)); void Set(float he = 60) { Bare(); app.nests = null; app.actors = new Actors(app); app.shots = new Shots(); app.hunted = false; app.immortal = true; app.armed = false; app.player.MoveTo((int)he, 12); app.player.stains.Clear(); app.bodies.harms.all.Clear(); Random.InitState(5); }
        void Steps(int n, Func<bool> until = null, Action each = null) { for (int i = 0; i < n && !(until?.Invoke() ?? false); i++) { each?.Invoke(); app.Step(); } }
        void Shoot(Vector2 from, Vector2 to, Projectile p = null) { app.shots.actors = app.actors; app.shots.Launch(app.grid, from, (to - from).normalized, 0, p ?? Projectile.Bolt, 1); }

        // each, struck by one bolt, lets go of what it has in it; and all that bleed acid bear it
        foreach (var t in ActorType.All)
        {
            Set(); var a = Put(t.id, 400, t.gait == Gait.Flies ? 60 : 13); if (a == null) { Is(t.id + " is not there", false); continue; } int had = app.grid.Count(t.bleeds); Shoot(a.Middle - new Vector2(a.W + 12, 0), a.Middle); int most = 0; Steps(14, null, () => { a.held = 2; most = Math.Max(most, app.grid.Count(t.bleeds) - had); }); Is(t.id + " does not bleed " + t.bleeds, most > 0 || t.reflects || a.life == t.life);
            Is(t.id + " bleeds the wrong thing", t.side switch { Faction.Machines => t.bleeds == Mat.Oil, Faction.Scavengers or Faction.Company => t.bleeds == Mat.Blood, Faction.Stones => t.bleeds is not (Mat.Blood or Mat.Acid or Mat.Oil), Faction.Plague => t.bleeds is Mat.Blood or Mat.Acid, _ => t.bleeds is Mat.Blood or Mat.DiamondDust });
            if (t.bleeds != Mat.Acid) continue; Set(); Fill(app.grid, Mat.Rock, 340, 12, 344, 90); Fill(app.grid, Mat.Rock, 460, 12, 464, 90); Fill(app.grid, Mat.Acid, 345, 12, 459, 24); a = Put(t.id, 400); Steps(200); Is(t.id + " is hurt by acid", a.life == t.life);
        }
        End("each bleeds what it is made of, and those of acid bear it", ActorType.All.Length + " kinds");

        // a dead one goes on being struck: it comes to pieces, and bleeds each time; and so it is kept
        int least = 99, blood = 0; foreach (string id in new[] { "infectado", "recluta", "acaro", "golem", "soldador", "sabueso", "ciempies", "medusa" })
        {
            Set(); var a = Put(id, 400, id == "medusa" ? 40 : 13); app.actors.Hurt(a, (int)a.life + 1, null, true); Steps(90); if (a.body == null) { Is(id + " leaves no body", false); continue; } int parts = a.body.Pieces, whole = a.body.Whole, was = app.grid.Count(a.type.bleeds);
            for (int k = 0; k < 40; k++) { var at = a.body.At(k % a.body.Pieces); Shoot(at + new Vector2(-14, 9), at, Projectile.Heavy); Steps(9); } int more = a.body.Pieces - parts, bled = app.grid.Count(a.type.bleeds) - was; Is(id + " is in " + a.body.Pieces + " of " + parts + ", held " + a.body.Whole + " of " + whole, more >= 2); Is(id + " bled " + bled, bled > 30); least = Math.Min(least, more); blood = Math.Max(blood, bled);
            for (int k = 0; k < a.body.Pieces; k++) { var at = a.body.At(k); if (float.IsNaN(at.x) || app.grid.KindAt((int)at.x, (int)at.y) == Kind.Static && !app.grid.Holds((int)at.x, (int)at.y) && app.grid.Get((int)at.x, (int)at.y) != Mat.Actor) { Is(id + ": a piece in the rock", false); break; } }
            int shows = a.body.Picture().cells.Count; InFolder(() => { app.Save(true); app.actors.Forget(_ => true); Is(id + " is not read", app.Load()); }); var b = app.actors.list.Find(o => o.body != null); Is(id + " comes back in " + (b?.body.Pieces ?? 0) + " of " + a.body.Pieces, b != null && b.body.Pieces == a.body.Pieces && Mathf.Abs(b.body.Picture().cells.Count - shows) < shows / 8 + 9);
        }
        End("a body is cut up by the shots, bleeds, and is saved in its pieces", "at least " + least + " pieces more each; up to " + blood + " cells came out");

        // it gets up in a second and not at once: its pieces go to their places before it is alive; and one shot to pieces meanwhile does not
        Set(); var falls = Put("infectado", 420); app.actors.Hurt(falls, (int)falls.life + 1, null, true); Steps(600, () => falls.rising > 0); Is("it does not begin to get up", falls.rising > 0); float low = falls.body.At(0).y, high = 0; int took = 0; Steps(200, () => app.actors.list.Exists(o => o.risen), () => { took++; if (falls.body != null && falls.body.Pieces > 0 && app.actors.list.Contains(falls)) { high = 0; for (int k = 0; k < falls.body.Pieces; k++) high = Mathf.Max(high, falls.body.At(k).y); } });
        Is("it is up in " + took + " steps", took is > 45 and < 75); Is("its head only gets to " + high, high > 28); Is("it is not alive", app.actors.list.Exists(o => o.risen && !o.Dead));
        Set(); falls = Put("infectado", 420); app.actors.Hurt(falls, (int)falls.life + 1, null, true); Steps(600, () => falls.rising > 12); for (int k = 0; k < 9; k++) { Shoot(falls.body.Middle + new Vector2(-20, 0), falls.body.Middle, Projectile.Heavy); Steps(3); } Steps(200); Is("cut up as it rises, it rises", !app.actors.list.Exists(o => o.risen));
        End("the infected takes a second to get up, and shot meanwhile it does not", took + " steps");

        // a mite has its feet on something for two seconds before it leaps again. And those of a nest stay in it: what goes in they go after, what is out of it they leave
        int leaps = 0, soon = 0, on = 999; bool up = false; Set(300); app.hunted = true; var mite = Put("acaro", 420); Steps(2400, null, () => { mite.life = mite.type.life; if (mite.landed == 0 && !up) { leaps++; if (on < 118) soon++; up = true; } if (mite.landed > 0) { if (up) on = 0; up = false; on++; } if (mite.age % 300 == 0) app.player.MoveTo(app.player.X > 400 ? 300 : 520, 12); }); Is(leaps + " leaps, " + soon + " too soon", leaps > 2 && soon == 0);
        Set(300); app.hunted = true; app.nests = (x, y) => (byte)(x is > 400 and < 620 ? 1 : 0); mite = Put("acaro", 520); float from = 999; bool hit = false; Steps(900, null, () => { from = Mathf.Min(from, mite.x); if (mite.age == 400) app.actors.Hurt(mite, 1, null, true); }); Is("it leaves its nest, to " + from, from > 380 && mite.nest == 1); app.player.MoveTo(470, 12); Steps(700, () => hit, () => hit |= app.bodies.harms.all.Exists(o => o.who == app.player)); Is("in its nest it leaves him alone", hit); app.nests = null;
        End("a mite leaps two seconds after it lands, and does not leave its nest", leaps + " leaps in 40 s");
    }

    void Limbs()
    {
        var wrong = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); } void End(string name, string how) { Add(name, wrong.Count == 0, wrong.Count == 0 ? how : "WRONG: " + string.Join(", ", wrong)); wrong.Clear(); }
        void Set(int he = 300) { Bare(); app.actors = new Actors(app); app.shots = new Shots(); app.hunted = false; app.immortal = true; app.armed = true; app.player.MoveTo(he, 12); app.player.stains.Clear(); app.bodies.harms.all.Clear(); Random.InitState(5); } void Steps(int n, int walk = 0, bool down = false) { for (int i = 0; i < n; i++) app.Step(walk, false, down); } int Hurt_() => app.bodies.harms.all.Where(o => o.who == app.player).Sum(o => o.sum);
        // his knees: he goes under what he does not fit under upright, slower, and there he stays so until there is room
        Set(); var he = app.player; int all = His(app.grid, he); Steps(20, 0, true); Is("bent he is " + he.High + ", of " + His(app.grid, he) + " cells", he.Ducked && he.High == Player.Low && His(app.grid, he) == Player.Wide * Player.Low && he.Grounded); Steps(3); Is("up again he is not whole", !he.Ducked && His(app.grid, he) == all);
        Fill(app.grid, Mat.Rock, 330, 36, 420, 60); Steps(60, 1); float shut = he.X; Steps(40, 1, true); Is("he does not go in: " + he.X, he.X > shut + 20 && he.Ducked); Steps(20); Is("he stands within the rock", he.Ducked && app.grid.Get(he.Cx, 40) == Mat.Rock); float at = he.X; Steps(20, 1); Is("he goes at " + (he.X - at) * 3 + " a second", he.X - at is > 20 and < 37); app.jumped = true; Steps(1); Is("he jumps in there", he.Cy <= 14); Steps(60, 1); Is("out of it he is still bent", he.X < 420 || !he.Ducked); Steps(60, 1); Is("he does not get up: " + he.X, he.X > 420 && !he.Ducked);
        Set(); Fill(app.grid, Mat.Rock, 240, 12, 250, 90); Fill(app.grid, Mat.Rock, 380, 12, 390, 90); Fill(app.grid, Mat.Water, 251, 12, 379, 60); Steps(60, 0, true); Is("in water he bends, at " + he.X + "," + he.Y + " deep " + he.Submerged, !he.Ducked);
        // a shot at his head goes over him
        Set(); Steps(10, 0, true); var by = app.actors.Add(ActorType.Of("recluta"), new Vector2(500, 13)); app.shots.actors = app.actors; app.hunted = true; by.cool = 999; app.shots.Launch(app.grid, new Vector2(340, 40), Vector2.left, 0, ActorType.Of("recluta").shot, 1, null, by); for (int i = 0; i < 12; i++) { by.cool = 999; by.left = 0; app.Step(0, false, true); } Is("bent, a shot over him strikes him: " + Hurt_(), Hurt_() == 0);
        End("with the down key he bends his knees, and goes under what is low", Player.Low + " of " + Player.Tall + " cells high");

        // his kick: the lighter the further
        float Far(int w, int h, Mat m) { Set(); app.figure.Pose(1, new Vector2(100, 0), true, 0, 0, (_, _) => false); app.armed = false; for (int i = 0; i < 30; i++) app.figure.Pose(.1f, new Vector2(100, 0), true, 0, 0, (_, _) => false); var b = app.bodies.Drop(new Vector2(app.player.X + Player.Wide + 2 + w / 2f, 12 + h / 2f), w, h, m); Steps(20); float x = b.physics.position.x; Is(m + ": not kicked", app.Kick()); Is("twice at once", !app.Kick()); Steps(150); return (b.physics.position.x - x) * 10; }
        float small = Far(10, 10, Mat.Wood), crate = Far(32, 32, Mat.Wood), rock = Far(32, 32, Mat.Rock), steel = Far(48, 48, Mat.Steel); Is("small " + small + ", crate " + crate + ", rock " + rock + ", steel " + steel, small > crate && crate > 50 && crate > rock * 2 && rock > steel && steel >= 0 && small > 150);
        Set(); app.armed = false; app.figure.Pose(1, new Vector2(100, 0), true, 0, 0, (_, _) => false); var foe = app.actors.Add(ActorType.Of("infectado"), new Vector2(app.player.X + 22, 13)); float life = foe.life, was = foe.x; app.Kick(); Steps(12); Is("a creature is not kicked", foe.life < life && foe.x > was + 4); app.actors.Hurt(foe, 40 + (int)foe.life, null, true); Steps(80); app.player.MoveTo((int)foe.body.Middle.x - 17, 12); was = foe.body.Middle.x; Steps(30); app.Kick(); Steps(60); Is("a body is not kicked: " + (foe.body.Middle.x - was), foe.body.Middle.x > was + 12);
        End("his kick sends what is before him flying, the lighter the further", "a box of 10 goes " + small.ToString("0") + " cells, a crate " + crate.ToString("0") + ", one of rock " + rock.ToString("0") + ", steel " + steel.ToString("0"));

        // his own shots: what bounces back at him hurts him, what he fires away from him or runs after does not
        void Fire(Vector2 way, Projectile p) { app.shots.actors = app.actors; app.shots.Launch(app.grid, new Vector2(app.player.X + 5, app.player.Y + 23), way.normalized, 13, p, 1); }
        Set(); Fill(app.grid, Mat.Metal, 340, 12, 350, 90); Fire(Vector2.right, Projectile.Ball); Steps(40); Is("one that comes back does not hurt him", Hurt_() > 0);
        foreach (var p in Part.All.OfType<Projectile>().Where(p => p.triggers == 0 && p.blast == 0 && p.act == Act.None && p.amount == 0 && p.frees == Mat.Air && p.bits == null && p.trails == Mat.Air && p.field == 0 && p.back == 0)) foreach (var way in new[] { Vector2.right, Vector2.up, new Vector2(1, 1) }) { if (p.eats > 0) continue; Set(500); Fire(way, p); for (int i = 0; i < 14; i++) app.Step(way.x > 0 ? 1 : 0); Is(p.name + " hurts him as it leaves, " + way, Hurt_() == 0); }
        Set(); Fill(app.grid, Mat.Rock, 322, 12, 340, 90); for (int k = 0; k < 8; k++) { Fire(Vector2.right, Projectile.Digger); Steps(3); } Is("the digger hurts him: " + Hurt_(), Hurt_() == 0); Is("and does not dig", app.grid.Get(325, 35) == Mat.Air);
        Set(); Fill(app.grid, Mat.Metal, 322, 12, 340, 90); Fire(Vector2.right, Projectile.Fire); bool any = false; for (int i = 0; i < 500 && !any; i++) { app.Step(); any = Hurt_() > 0; } Is("fire that goes off beside him does nothing", any);
        End("his own shots hurt him if they come back or go off beside him, and not as they leave", "all that fly straight, three ways each");

        // ground that is broken leaves nothing: dug, blown up, crushed or cracked
        int Loose() => new[] { Mat.Sand, Mat.Gravel, Mat.Soil, Mat.Filings, Mat.FungusDust, Mat.SlagDust }.Sum(m => app.grid.Count(m)); int dust = 0; foreach (var m in new[] { Mat.Rock, Mat.Dirt, Mat.Clay, Mat.Granite, Mat.Marble, Mat.Obsidian, Mat.Hewn, Mat.Concrete, Mat.Resin, Mat.Fungus })
        {
            Set(100); Fill(app.grid, m, 300, 12, 460, 160); int had = app.grid.Count(m); foreach (var p in new[] { Projectile.Digger, Projectile.Hammer, Projectile.Orb, Projectile.WreckingBall }) { app.shots.Launch(app.grid, new Vector2(296, 60), Vector2.right, 0, p, 1); Steps(12); } app.grid.Detonate(380, 165, 40, Mat.Air, 0, Mat.Fire); Steps(90); int left = Loose(); dust += left; Is(m + " leaves " + left + " of rubble, " + (had - app.grid.Count(m)) + " gone", left == 0 && had - app.grid.Count(m) > 1200);
        }
        // and the hole is as large as the explosion
        int worst = 99; foreach (var m in new[] { Mat.Rock, Mat.Obsidian, Mat.Dirt, Mat.Marble, Mat.Hewn }) foreach (int r in new[] { 18, 39, 84 }) { Set(60); Fill(app.grid, m, 200, 12, 640, 330); app.grid.Set(420, 170, Mat.Air); app.grid.Detonate(420, 170, r, Mat.Air, 0, Mat.Fire); app.grid.Step(); int n = 0; for (int y = 60; y < 300; y++) for (int x = 300; x < 540; x++) if (app.grid.Get(x, y) != m) n++; int share = (int)(100 * n / (Mathf.PI * r * r)); worst = Math.Min(worst, share); Is(m + " of " + r + ": " + share + "%", share is > 94 and < 108); }
        End("broken ground leaves no rubble, and an explosion a hole of its own size", dust + " grains; the smallest hole is " + worst + "% of its explosion"); app.armed = false;
    }
}
