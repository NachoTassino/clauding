using System.Collections.Generic;
using Core;
using Engine;

// What the perks do that is not of his own body: to what he shoots, to what is shot at him, to who is about him and to the ground. The rest is in Player; the table, in Sim/Perks
public partial class App
{
    public readonly Perks perks = new Perks(); int reaped, repaid;      // steps his weapons go on filling after a death near by; and until he may pay back again
    const float Nearby = 240; Vector2 Heart => new Vector2(player.X + Player.Wide * .5f, player.Y + Player.Tall * .5f);

    // all that goes out in one shot, before it does
    void Better(List<Thrown> out_)
    {
        for (int n = perks[Perk.Echo]; n > 0; n--) if (out_.Count > 0 && Dice.Next(2) == 0) foreach (var o in out_.ToArray()) out_.Add(new Thrown { what = o.what, turn = o.turn + 5, speed = o.speed, then = o.then });
        float lucky = .1f * perks[Perk.Weak] + (player.stains.Has(Stain.Blood) ? .05f : 0) + (perks.Has(Perk.Point) && actors.list.Exists(a => !a.Dead && a.Off(Heart) < 56) ? .4f * perks[Perk.Point] : 0); int by = (perks.Has(Perk.Edge) && player.Health <= 25 ? (int)Mathf.Pow(3, perks[Perk.Edge]) : 1) * (perks.Has(Perk.Glass) ? 5 : 1), aim = perks[Perk.Focused];
        var b = new Module { harm = 12 * aim, bounces = perks.Has(Perk.Bouncy) ? 3 : 0, life = perks.Has(Perk.Bouncy) ? 60 : 0 };
        var Soft = new Module { bounces = b.bounces, life = b.life }; var Plain = new Module(); Thrown One(Thrown o)
        {
            // (what carries no harm of its own, as a jet, is given none)
            var p = o.what.harm > 0 || b.bounces > 0 ? o.what.With(o.what.harm > 0 ? b : Soft) : o.what.With(Plain); int times = by * (lucky > 0 && Dice.NextDouble() < lucky ? 5 : 1); p.harm *= times; p.splash *= times;
            if (perks.Has(Perk.Glass)) { if (p.hole > 0) p.hole = Mathf.Max(p.hole, Mathf.Min(24, p.hole * 2)); if (p.blast > 0) p.blast = Mathf.Min(Cells.Largest, p.blast * 3 / 2); }
            if (perks.Has(Perk.Guided) && p.homes == 0 && p.turns == 0 && (p.Traits & Trait.Steers) != 0) { p.turns = .045f; p.sees = 170; }
            if (perks.Has(Perk.Conductor) && p.frees == Mat.Air && (p.Traits & Trait.Strikes) != 0 && p.look != Projectile.Look.Drop) p.frees = Mat.Spark;
            return new Thrown { what = p, turn = Mathf.Sign(o.turn) * Mathf.Max(0, Mathf.Abs(o.turn) - 12.5f * aim), speed = o.speed * (perks.Has(Perk.Rail) ? 1.75f : 1), then = o.then?.ConvertAll(One) };
        }
        for (int k = 0; k < out_.Count; k++) out_[k] = One(out_[k]);
    }

    // what is in the air near him
    void Bend()
    {
        int away = perks[Perk.Repulsor]; bool slow = perks.Has(Perk.Thick); if (away == 0 && !slow || player.Dead) return; var he = Heart;
        foreach (var s in shots.list)
        {
            var d = s.at - he; float far = d.magnitude; if (s.kind.cuts > 0 || s.kind.Stays) continue;
            if (away > 0 && s.by != null && far < 50 && far > 1) { float fast = s.speed.magnitude; s.speed = (s.speed + d / far * (fast * .14f * away)).normalized * fast; }
            if (slow && far < 60) s.at -= s.speed * .5f;
        }
    }

    // each step, about him
    void Bettered()
    {
        if (repaid > 0) repaid--; if (!perks.Any || player.Dead || Inside) return; var he = Heart;
        if (perks.Has(Perk.Live) && steps % 30 == 0) { for (int k = 0; k < 14; k++) { var at = he + Random.insideUnitCircle * 24; grid.Electrify(Mathf.FloorToInt(at.x), Mathf.FloorToInt(at.y)); } for (int k = -1; k < 2; k++) grid.Electrify(Mathf.FloorToInt(he.x) + k * 4, player.Cy - 1); var to = he + Random.insideUnitCircle.normalized * 22; shots.Arc(he, to, 0x8fdcff); }
        if (perks.Has(Perk.Frost)) for (int k = 0; k < 220; k++) { var at = he + Random.insideUnitCircle * 36; grid.Chill(Mathf.FloorToInt(at.x), Mathf.FloorToInt(at.y)); }
        if (perks.Has(Perk.Solvent)) for (int k = 0; k < 90; k++) { var at = he + Random.insideUnitCircle * 34; int x = Mathf.FloorToInt(at.x), y = Mathf.FloorToInt(at.y); if (grid.KindAt(x, y) == Kind.Powder && grid.Get(x, y) != Mat.GoldDust) grid.Set(x, y, Mat.Air); }
        if (perks.Has(Perk.Crown) && steps % 6 == 0) { int harm = Mathf.RoundToInt(6 + 17 * (1 - player.Health / (float)player.Most)); foreach (var a in actors.list.ToArray()) if (!a.Dead && a.Off(he) < 20) { actors.Hurt(a, harm, null, true); exhaust.Spark(a.Middle, new Color(1, .6f, .2f), new Color(.6f, .1f, 0)); } }
        if (player.Stomped > 3) { foreach (var a in actors.list.ToArray()) if (!a.Dead && a.Off(new Vector2(he.x, player.Y)) < 18) actors.Hurt(a, Mathf.RoundToInt(player.Stomped * 12), null, true); shots.Ring(new Vector2(he.x, player.Y + 2), 18, 0xd8d0c0); }
    }

    // he has been hurt
    void Repay(int much)
    {
        if (!perks.Has(Perk.Payback) || repaid > 0 || much < 3 || player.Dead) return; repaid = 60; var he = Heart; shots.Ring(he, 72, 0xff7a4a); shots.Ring(he, 40, 0xffd08a); Noise("explosion", he, .6f);
        foreach (var a in actors.list.ToArray()) if (!a.Dead && a.Off(he) < 72) actors.Hurt(a, 150, null, true);
    }

    // one of those who live here has died
    internal void Slain(Actor a)
    {
        if (!perks.Any) return; if (perks.Has(Perk.Corpses)) grid.Detonate(Mathf.FloorToInt(a.x), Mathf.FloorToInt(a.y + a.H * .5f), 24, Mat.Air, 0, Mat.Fire); if (player.Dead || (a.Middle - Heart).magnitude > Nearby) return;
        if (perks.Has(Perk.Souls)) player.Refuel(.4f / (1 << perks[Perk.Tank])); if (perks.Has(Perk.Harvest)) reaped = 60;
    }
}
