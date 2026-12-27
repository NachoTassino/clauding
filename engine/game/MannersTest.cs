using System;
using System.Collections.Generic;
using System.Linq;
using Core;
using Engine;
using Random = Engine.Random;
using Vector2 = Engine.Vector2;

// That each of those who act does what its line in ActorTypes says of it
partial class SelfTest
{
    void Manners()
    {
        var wrong = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); } void End(string name, string how) { Add(name, wrong.Count == 0, wrong.Count == 0 ? how : "WRONG: " + string.Join(", ", wrong)); wrong.Clear(); }
        Actor Put(string id, float x, float y = 13) => app.actors.Add(ActorType.Of(id), new Vector2(x, y)); void Set(float he = 300) { Bare(); app.actors = new Actors(app); app.hunted = app.immortal = true; app.armed = false; app.player.MoveTo((int)he, 12); app.player.stains.Clear(); app.bodies.harms.all.Clear(); Random.InitState(5); }
        void Steps(int n, Func<bool> until = null, Action each = null) { for (int i = 0; i < n && !(until?.Invoke() ?? false); i++) { each?.Invoke(); app.Step(); } } bool Harmed() => app.bodies.harms.all.Exists(o => o.who == app.player);
        void Watch(float x, float y = 30) { app.armed = true; app.target = new Vector2(x, y); }

        // the peaceful: next to him and for long, nothing; hurt by another, they go after that one and not after him; hurt by him, after him; and in the end they let it be
        foreach (var t in ActorType.All.Where(t => t.wary))
        {
            Set(); var a = Put(t.id, 350); bool did = false; Steps(500, null, () => did |= a.Busy || a.strike > 0); Is(t.id + " attacks for nothing", !did);
            Set(); a = Put(t.id, 380); var other = Put("infectado", 470); app.actors.Hurt(a, 5, other, false); bool him = false, it = false; Steps(240, null, () => { him |= a.him; it |= a.foe == other; }); Is(t.id + " blames him for what another did", !him); Is(t.id + " does not answer who hurt it", it);
            Set(); a = Put(t.id, 360); app.actors.Hurt(a, 5, null, true); bool hits = false; Steps(500, () => hits, () => hits |= Harmed()); Is(t.id + " hurt by him does not hit back", hits); Steps(1500); Is(t.id + " never lets it be", !a.Busy);
        }
        End("the stones do nothing until they are hurt, then only to who did it, and in time let it be", string.Join(", ", ActorType.All.Where(t => t.wary).Select(t => t.id)));

        // the stalkers: up to the ceiling and still; while he looks, not a step; when he does not, closer and closer, and then the leap
        foreach (var t in ActorType.All.Where(t => t.stalks))
        {
            Set(200); Fill(app.grid, Mat.Rock, 60, 110, 640, 122); Fill(app.grid, Mat.Rock, 628, 12, 640, 122); var a = Put(t.id, 560); Steps(700, () => a.face == 2 && a.grounded); Is(t.id + " does not wait on the ceiling, at " + (int)a.x + "," + (int)a.y + " side " + a.face, a.face == 2 && a.y > 80); Steps(120); float from = a.x; Steps(200); Is(t.id + " does not keep still up there: " + (a.x - from), Mathf.Abs(a.x - from) < 6);
            void Hunts() { a.him = true; a.since = 0; a.state = Actor.State.Hunts; } Watch(600, 90); from = a.x; Steps(60, null, () => { Watch(600, 90); Hunts(); }); Is(t.id + " moves while he looks at it: " + (from - a.x), Mathf.Abs(from - a.x) < 12 && !Harmed());
            Watch(20); bool bit = false; Steps(900, () => bit, () => { Watch(20); Hunts(); bit |= Harmed(); }); Is(t.id + " does not come behind his back, at " + (int)a.x, bit);
        }
        End("the stalkers wait on the ceiling, keep still while looked at, and come when he turns his back", "both of them");

        // a soldier reloads behind something; a recruit runs when it goes badly; the hounds outrun him; the dead one goes on looking
        Set(); Fill(app.grid, Mat.Rock, 430, 12, 440, 46); var s = Put("soldado", 400); int hid = 0, reloads = 0; Steps(900, null, () => { if (s.left == 0 && s.cool > 12 && s.cool < 50 && s.state == Actor.State.Hunts) { reloads++; if (!app.actors.Clear(new Vector2(305, 28), new Vector2(s.x, s.y + 18))) hid++; } }); Is("a soldier reloads in the open: hidden " + hid + " of " + reloads, reloads > 60 && hid > reloads / 3);
        Set(); var r = Put("recluta", 400); app.actors.Hurt(r, 22, null, true); Steps(30); Is("a recruit that goes badly stays: " + r.state, r.state == Actor.State.Flees); Steps(120); Is("and does not get away: " + (int)r.x, r.x > 430);
        foreach (string id in new[] { "sabueso", "sabueso_alfa" }) { Set(20); var h = Put(id, 700); float top = 0, was = h.x; Steps(200, null, () => { h.him = true; h.since = 0; h.state = Actor.State.Hunts; h.pounced = 60; top = Mathf.Max(top, was - h.x); was = h.x; }); Is(id + " runs at " + (top * 60).ToString("0") + ", he at 180", top * 60 > 182); }
        Set(); var dead = Put("infectado", 420); var living = Put("segador", 600); dead.him = living.him = true; dead.since = living.since = 4000; dead.state = living.state = Actor.State.Hunts; Fill(app.grid, Mat.Rock, 340, 12, 352, 300); Steps(30); Is("the dead one looks no longer than others", dead.patience > living.patience * 2 && dead.type.follows > living.type.follows * 2);
        End("a soldier takes cover to reload, a recruit runs, the hounds are faster than him, the dead do not tire", "covered in " + hid + " of " + reloads + " steps of reloading");

        // a mite that sees him over the edge of a rock does not leap against it and fall back the other way: it leaps only where it gets to, and gets to him
        int away = 0; for (int k = 0; k < 6; k++) { Set(300); Fill(app.grid, Mat.Rock, 250, 12, 420 + k * 6, 150); Fill(app.grid, Mat.Rock, 380, 151, 400 + k * 6, 160 + k * 4); app.player.MoveTo(300, 151); var mite = Put("acaro", 428 + k * 6, 120); bool bit = false; float furthest = mite.x; Steps(900, () => bit, () => { mite.him = true; mite.since = 0; mite.state = Actor.State.Hunts; furthest = Mathf.Max(furthest, mite.x); bit |= Harmed(); }); if (!bit || furthest > 470 + k * 6) away++; } Is("mites that leap the wrong way or do not get to him: " + away + " of 6", away == 0);
        // the infected gets up once if its body is whole, and stays down if it burns; and the looter stays far off until it is badly hurt, and then runs at him and goes off
        Set(); app.hunted = false; var falls = Put("infectado", 420); app.actors.Hurt(falls, (int)falls.life + 1, null, true); Is("it is not dead", falls.Dead); Steps(500, () => app.actors.list.Exists(a => a.risen)); var up = app.actors.list.Find(a => a.risen); Is("the infected does not get up", up != null && !up.Dead); if (up != null) { app.actors.Hurt(up, 500, null, true); Steps(500); Is("it gets up twice", !app.actors.list.Exists(a => !a.Dead)); }
        Set(); app.hunted = false; falls = Put("infectado", 420); app.actors.Hurt(falls, 200, null, true); Steps(500); Is("torn apart it gets up", !app.actors.list.Exists(a => !a.Dead));
        Set(); var looter = Put("saqueador", 480); float least = 999; Steps(500, null, () => least = Mathf.Min(least, Mathf.Abs(looter.x - app.player.X))); Is("the looter comes to " + least + " of him", least > 100 && !looter.Dead); app.actors.Hurt(looter, 42, null, true); Is("it is not mad", looter.Mad); Steps(500, () => looter.Dead); Is("badly hurt it does not get to him, at " + looter.x, looter.Dead && Mathf.Abs(looter.x - app.player.X) < 90);
        End("mites leap where they get to, the infected rise once, the looter keeps off and ends by blowing itself up", "it kept " + least.ToString("0") + " off");

        // the blind one does not see him, but hears; the one of the reef of light lights him; the burner is over his head; the digger comes from below
        Set(); var blind = Put("larva", 400); Steps(200); Is("the blind one sees", !blind.him); app.actors.Noise(new Vector2(300, 14), 1, null); Is("and does not hear", blind.state == Actor.State.Looks); Steps(900, () => blind.him); Is("nor finds him by touch, at " + (int)blind.x, blind.him);
        Set(); app.dark = true; app.sight = new Sight(App.W, App.H); app.sight.LookAtOnce(Vector2.left); app.glow.Out(); var eye = Put("vigia", 420, 60); Steps(200, () => eye.him); for (int i = 0; i < 20; i++) { app.Step(); app.Draw(); } float lit = app.glow.Most(305, 26); app.dark = false; Is("the one that lights him does not: " + lit, eye.him && lit > .2f);
        Set(); var burner = Put("dron_fuego", 420, 60); int over = 0; Steps(600, null, () => { if (Mathf.Abs(burner.x - 305) < 45 && burner.y > 50) over++; }); Is("the burner is over him " + over + " steps of 600", over > 200);
        Set(); Fill(app.grid, Mat.Dirt, 0, 12, 700, 92); app.player.MoveTo(300, 93); Fill(app.grid, Mat.Air, 500, 40, 560, 58); var digs = Put("ciempies", 530, 42); bool below = false, got = false; Steps(2200, () => got, () => { digs.him = true; digs.since = 0; digs.state = Actor.State.Hunts; below |= Mathf.Abs(digs.x - 305) < 60 && digs.y < 80; got |= Harmed(); }); Is("the digger does not come from below, at " + (int)digs.x + "," + (int)digs.y, below && got);
        End("the blind hears and touches, the lamp lights him, the burner hangs over him, the digger comes from below", "as they are told");

        // the crystal stores and lets go at once; the mirror gives back; the leviathan draws all to it; ice and fire are left about; the ground glows under the magma
        Set(); var hoards = Put("golem_cristal", 340); app.actors.Hurt(hoards, 1, null, true); int bursts = 0, last = 0; Steps(700, null, () => { if (hoards.hoard < last - 100) bursts++; last = hoards.hoard; }); Is("the crystal lets go " + bursts + " times in 700 steps", bursts is > 0 and < 5);
        Set(); var mirror = Put("espejo", 420, 14); mirror.facing = -1; float life = mirror.life; app.hunted = false; app.shots.Launch(app.grid, new Vector2(330, 45), Vector2.right, 0, Projectile.Bolt, 1); bool back = false; Steps(60, null, () => { mirror.facing = -1; back |= app.shots.list.Exists(o => o.by == mirror && o.speed.x < 0); }); Is("the mirror does not give it back", back && mirror.life == life); mirror.facing = 1; app.shots.list.Clear(); app.shots.Launch(app.grid, new Vector2(330, mirror.y + 30), Vector2.right, 0, Projectile.Bolt, 1); Steps(30, null, () => mirror.facing = 1); Is("nor is it hurt from behind", mirror.life < life);
        Set(); var great = Put("leviatan", 430, 60); app.bodies.Drop(new Vector2(330, 30), Prop.Crate); Steps(3); float crate = (app.bodies.list[0].x0 + app.bodies.list[0].x1) * .5f, me = app.player.X; Steps(120); Is("what is loose does not go to it: " + ((app.bodies.list[0].x0 + app.bodies.list[0].x1) * .5f - crate), (app.bodies.list[0].x0 + app.bodies.list[0].x1) * .5f > crate + 5); Is("nor does it draw him: " + (app.player.X - me), app.player.X > me + 1);
        Set(); app.hunted = false; Put("golem_hielo", 420); int frost = 0; Steps(200, null, () => frost = Math.Max(frost, app.grid.Count(Mat.Frost))); Is("ice leaves no cold", frost > 0); Set(); app.hunted = false; var burns = Put("infectado_ardiente", 420); int fire = 0; Steps(300, null, () => fire = Math.Max(fire, app.grid.Count(Mat.Fire))); Is("the one that burns does not", fire > 0 && !burns.Dead && burns.life == burns.type.life);
        Set(); app.hunted = false; var magma = Put("golem_magma", 420); float hot = 0; Steps(200, null, () => { for (int u = -8; u < 8; u++) hot = Mathf.Max(hot, app.grid.warmth[(int)(magma.y - 1) * app.grid.W + (int)magma.x + u]); }); Is("the ground under the magma is at " + hot, hot > 60);
        End("the crystal stores and bursts, the mirror gives back, the leviathan draws, ice cools, fire burns, magma heats", "burst " + bursts + " times, ground at " + hot.ToString("0"));

        // what the last one is: it never moves, and reaches far
        Set(); var church = Put("catedral", 408); float stood = church.x; bool struck = false; Steps(500, null, () => struck |= Harmed()); Is("the cathedral moves", church.x == stood); Is("and does not reach him from " + (int)(church.x - 35 - 310), struck); End("the cathedral stays where it is, and reaches who comes near", "at 63 cells");
        app.immortal = app.hunted = true; app.armed = false; app.actors.list.Clear(); app.Reset();
    }
}
