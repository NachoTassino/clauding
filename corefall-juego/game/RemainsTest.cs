using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Core;
using Engine;
using Random = Engine.Random;
using Vector2 = Engine.Vector2;

// What is left of the dead: that it falls, holds together, lies still, takes up no room and yet feels what happens about it
partial class SelfTest
{
    void Dead()
    {
        var wrong = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); } void End(string name, string how) { Add(name, wrong.Count == 0, wrong.Count == 0 ? how : "WRONG: " + string.Join(", ", wrong.Take(14))); wrong.Clear(); }
        void Set(float he = 100) { Bare(); app.actors = new Actors(app); app.hunted = false; app.immortal = true; app.armed = false; app.player.MoveTo((int)he, 12); Random.InitState(5); } void Steps(int n) { for (int i = 0; i < n; i++) app.Step(); }
        Actor Kill(string id, float x, float y = 13, Vector2 hit = default) { var a = app.actors.Add(ActorType.Of(id), new Vector2(x, y)); if (a == null) return null; a.facing = x % 2 < 1 ? 1 : -1; a.hit = hit; a.where = a.Middle + new Vector2(0, a.H * .3f); a.struck = a.age; app.actors.Hurt(a, 1000000, null, false); if (a.type.melts > 0) for (int k = 0; k < a.type.melts + 5 && !a.Dead; k++) app.Step(); return a; }
        float Lowest(Remains b) { float low = 9999; for (int k = 0; k < b.Pieces; k++) low = Mathf.Min(low, b.At(k).y); return low; } float Worst(Remains b) { float w = 0; for (int k = 0; k < b.Pieces; k++) w = Mathf.Max(w, b.Apart(k)); return w; } float Fast(Remains b) { float w = 0; for (int k = 0; k < b.Pieces; k++) w = Mathf.Max(w, b.Speed(k).magnitude); return w; }

        // every one of them, and him: it has a body for each way it is drawn; dead it comes down, whole, over the ground, no joint open nor turned too far, and in time lies still
        float worst = 0; int slow = 0, pieces = 0; foreach (var t in ActorType.All.Where(t => t.gait != Gait.Flies || !t.crumbles))
        {
            Is(t.id + " has " + Remains.Kinds(t.id) + " bodies and is drawn in " + Actors.Kin(t.id) + " ways", Remains.Kinds(t.id) == Actors.Kin(t.id)); Set(); var a = Kill(t.id, 400, t.gait == Gait.Flies ? 90 : 13, new Vector2(.6f, .2f)); if (a?.body == null) { Is(t.id + " leaves nothing", false); continue; }
            var b = a.body; a.still = -2000; float open = 0; int rest = -1; bool top = false; float high = a.H; pieces += b.Pieces; bool loose = b.Whole == 0; for (int i = 0; i < 900 && rest < 0; i++) { app.Step(); if (i > 30) open = Mathf.Max(open, Worst(b)); if (!b.Awake) rest = i; } worst = Mathf.Max(worst, open); slow = Mathf.Max(slow, rest);
            Is(t.id + " never lies still, still at " + Fast(b).ToString("0.00"), rest >= 0); Is(t.id + " is in the ground, at " + Lowest(b).ToString("0.0"), !Enumerable.Range(0, b.Pieces).Any(k => Remains.Rock(app.grid, b.At(k)))); Is(t.id + " comes apart by " + open.ToString("0.0"), open < 7); for (int k = 0; k < b.Pieces; k++) top |= b.At(k).y > 200; Is(t.id + " flies off", !top);
            if (!loose) for (int k = 0; k < b.Pieces; k++) if (b.Holds(k) >= 0) { var (lo, hi) = b.Turns(k); float turn = Mathf.DeltaAngle(b.Angle(b.Holds(k)), b.Angle(k)); Is(t.id + "'s piece " + k + " turned " + turn.ToString("0") + " of " + lo + " to " + hi, turn > lo - 50 && turn < hi + 50 || hi - lo > 300); }
        }
        End("the dead fall in pieces that hold together, over the ground, and lie still", ActorType.All.Length + " kinds, " + (pieces / (float)ActorType.All.Length).ToString("0.0") + " pieces each; the most a joint opened " + worst.ToString("0.0") + " cells, the last lay still after " + slow + " steps");

        // it takes up no room: nothing of it in the grid, he goes by it as if it were not there, water too; but he drags it a little
        Set(300); float free; for (int i = 0; i < 60; i++) app.Step(1); free = app.player.X - 300; Set(300); int cells = app.grid.Count(Mat.Air); var lies = Kill("soldado", 380); lies.still = -3000; Steps(260); int left = app.grid.Count(Mat.Air); var was = lies.body.Middle; app.player.MoveTo(300, 12); int mine = Player.Wide * Player.Tall; for (int i = 0; i < 60; i++) app.Step(1);
        float went = app.player.X - 300; Steps(60); Is("he is held up: " + went + " of " + free, Mathf.Abs(went - free) < 4); Is("it is in the grid: " + (cells - left), Math.Abs(cells - left) < 40); Is("he does not push it: " + (lies.body.Middle.x - was.x), lies.body.Middle.x - was.x is > 2 and < 70);
        foreach (int side in new[] { -1, 1 }) { Set(); lies = Kill("soldado", 400, 13, new Vector2(side * .6f, .1f)); Steps(200); Is("shot towards " + side + " it falls at " + (lies.body.Middle.x - 400), (lies.body.Middle.x - 400) * side > 4); }
        // a shot goes through it and shoves it; a blast throws it; a crate that falls on it stays over it and does not break as on the ground
        Set(); lies = Kill("recluta", 400); lies.still = -3000; Steps(260); was = lies.body.Middle; for (int k = 0; k < 6; k++) { app.shots.Launch(app.grid, new Vector2(360, was.y), Vector2.right, 0, Projectile.Bolt, 1); Steps(4); } Steps(80); Is("shots do not shove it: " + (lies.body.Middle - was), lies.body.Middle.x > was.x + 1);
        Set(); lies = Kill("recluta", 400); lies.still = -3000; Steps(260); was = lies.body.Middle; app.grid.Detonate((int)was.x - 12, 14, 30, Mat.Air, 0, Mat.Fire); float high_ = 0; for (int i = 0; i < 60; i++) { app.Step(); high_ = Mathf.Max(high_, lies.body.Middle.y - was.y); } Is("a blast does not throw it: " + high_, high_ > 5);
        Set(); lies = Kill("golem", 400); lies.still = -3000; Steps(300); float over = lies.body.Middle.x; var crate = app.bodies.Drop(new Vector2(over, 120), Prop.Crate); Steps(240); Is("a crate goes through it: " + (crate.physics.position.y * App.CellsPerMetre), crate.physics.position.y * App.CellsPerMetre > 12 + 16 + 1 || Mathf.Abs(crate.physics.position.x * App.CellsPerMetre - over) > 20); Is("the crate broke", app.bodies.list.Contains(crate));
        End("they take up no room, but he drags them, shots and blasts throw them and objects lie on them", "he went " + went.ToString("0") + " cells past one, as many as with none; a blast threw one " + high_.ToString("0") + " up");

        // in water one of flesh floats and one of iron goes down; on sand it lies on top; and when the ground goes from under it, it falls
        float Sinks(string id, Mat m) { Set(); Fill(app.grid, Mat.Rock, 330, 12, 334, 90); Fill(app.grid, Mat.Rock, 470, 12, 474, 90); Fill(app.grid, m, 335, 12, 469, 70); var a = Kill(id, 400, 74); a.still = -3000; Steps(420); return a.body.Middle.y; }
        float flesh = Sinks("recluta", Mat.Water), iron = Sinks("soldador", Mat.Water), sand = Sinks("recluta", Mat.Sand); Is("flesh in water at " + flesh, flesh > 50); Is("iron in water at " + iron, iron < 35); Is("on sand at " + sand, sand > 60);
        Set(); Fill(app.grid, Mat.Rock, 330, 60, 470, 64); lies = Kill("recluta", 400, 66); lies.still = -3000; Steps(200); float up = lies.body.Middle.y; app.grid.Detonate(400, 58, 26, Mat.Air, 0, Mat.Air); Fill(app.grid, Mat.Air, 320, 58, 480, 64); Steps(160); Is("it hangs in the air: " + up + " and then " + lies.body.Middle.y, up > 55 && lies.body.Middle.y < 40);
        End("flesh floats, iron sinks, sand holds them, and they fall when the ground goes", "in 58 cells of water at " + flesh.ToString("0") + " and " + iron.ToString("0") + ", on sand at " + sand.ToString("0"));

        // he too; and it is saved as it lies
        Set(300); app.immortal = false; app.player.Immortal = false; app.player.Strike(1000); Steps(3); var his = app.actors.list.Find(a => a.type.id == "jugador"); Is("he leaves nothing", his?.body != null && app.player.Dead); Steps(100); if (his?.body != null) Is("he does not fall: " + his.body.Middle.y, his.body.Middle.y < 26); app.immortal = true; Steps(60); Is("he is not back", !app.player.Dead); Is("more than one of him", app.actors.list.Count(a => a.type.id == "jugador") <= 1);
        Set(); lies = Kill("sabueso", 400); var other = Kill("dron_hielo", 460, 40); Steps(200); var stream = new MemoryStream(); app.Write(new BinaryWriter(stream)); stream.Position = 0; var spot = Enumerable.Range(0, lies.body.Pieces).Select(lies.body.At).ToArray(); app.Read(new BinaryReader(stream)); var back = app.actors.list.Find(a => a.type.id == "sabueso");
        Is("the dead are not saved: " + app.actors.list.Count, back?.body != null && app.actors.list.Count == 2); if (back?.body != null) { Is("it is elsewhere", Enumerable.Range(0, spot.Length).All(k => (back.body.At(k) - spot[k]).magnitude < .1f)); Steps(60); Is("it jumps when it is back: " + (back.body.Middle - spot[0]).magnitude, Worst(back.body) < 2 && Lowest(back.body) > 11); }
        End("he falls as they do, and the dead are saved as they lie", "his, a hound and a drone in pieces");

        // thirty at once, and what they cost
        Set(); app.actors.Forget(a => true); for (int k = 0; k < 30; k++) { var a = Kill("soldado", 200 + k * 14, 14 + k % 3 * 40); if (a != null) a.still = -3000; } var clock = System.Diagnostics.Stopwatch.StartNew(); double most = 0; for (int i = 0; i < 240; i++) { double at = clock.Elapsed.TotalMilliseconds; app.Step(); most = Math.Max(most, clock.Elapsed.TotalMilliseconds - at); } double mean = clock.Elapsed.TotalMilliseconds / 240; Steps(700); int awake = app.actors.list.Count(a => a.body != null && a.body.Awake); Is("a step takes " + mean.ToString("0.0") + " ms", mean < 12); Is(awake + " still move", awake == 0); app.actors.Forget(a => true); Is("something is left of them", app.actors.list.Count == 0);
        End("thirty who die at once are no trouble", mean.ToString("0.0") + " ms a step, the slowest " + most.ToString("0") + ", and all still in the end");
    }
}
