using UnityEngine;

// What a body picks up from the matter around it, as two small tables (after Noita's stain and status effects):
//   BodyEffects - what each material does to a body in it: damage per second, a stain that sticks to it, what that rinses off, whether it
//              sets the body alight, and what protection (fire, acid) turns it away;
//   States      - what each stain or state does while it lasts: damage, speed, how it conducts a shock, whether it keeps fire off or feeds it,
//              and how it shows (HUD tag and icon, the drip off the body).
// A new material or state is a row; Soak applies both, Environment (Game.cs) only samples the cells around the body.
public enum Status { Burning, Wet, Oiled, Bloody, Chilled }          // the HUD lists them in this order
public enum Guard : byte { None, Fire, Acid }

public partial class Game
{
    class StatusDef
    {
        public string name, icon, cause;                  // HUD tag, its icon (null: not shown), what it kills with
        public Color color, drip;                         // tag colour; what drips off the body (clear: nothing)
        public float dps, dpsWet;                         // damage per second while it lasts; the same when also wet (0: no change)
        public float speed = 1, shock = 1, burnFor;       // walking speed, damage from a current, how long a fire it feeds burns
        public bool blocksIgnition, kindles;              // keeps fire off the body; makes it catch at once
    }

    class Effect
    {
        public Mat m; public string cause; public Guard guard;
        public float dps;                                 // damage per second in it
        public float ignite;                              // chance per second to set the body alight (a big number: at once)
        public bool flame;                                // damage only while nothing keeps fire off the body
        public float lift;                                // upward acceleration (lift gel)
        public Status? stain; public float stainFor;      // the stain it leaves, and for how long
        public Status[] clears;                           // what it rinses or puts out
    }

    static StatusDef[] states; static Effect[] bodyEffects;
    static StatusDef[] States => states ?? (states = BuildStatuses());
    static Effect[] BodyEffects => bodyEffects ?? (bodyEffects = BuildEffects());       // built on first use: static initialisers in a partial class run in no fixed order

    static StatusDef[] BuildStatuses() => new[]
    {
        new StatusDef { name = "ON FIRE", icon = "fire", color = Orng, dps = 3, cause = "burned" },
        new StatusDef { name = "WET", icon = "wet", color = new Color(.3f, .6f, 1f), drip = new Color(.1f, .25f, .8f), shock = 1.5f, blocksIgnition = true },
        new StatusDef { name = "OILED", icon = "oiled", color = new Color(.75f, .6f, .35f), drip = new Color(.12f, .06f, .03f), kindles = true, burnFor = 8 },
        new StatusDef { name = "BLOODY", icon = "bloody", color = Pink, drip = new Color(.4f, .01f, .02f) },
        new StatusDef { name = "CHILLED", speed = .5f, dps = 1.5f, dpsWet = 4, cause = "frozen" },
    };

    static Effect[] BuildEffects() => new[]
    {
        new Effect { m = Mat.Water, stain = Status.Wet, stainFor = 8, clears = new[] { Status.Oiled, Status.Burning, Status.Bloody } },
        new Effect { m = Mat.Cryo, stain = Status.Chilled, stainFor = 5, clears = new[] { Status.Burning } },
        new Effect { m = Mat.Lift, lift = 52 },                                       // lift gel outweighs gravity
        new Effect { m = Mat.Oil, stain = Status.Oiled, stainFor = 10 },
        new Effect { m = Mat.Hydrazine, stain = Status.Oiled, stainFor = 10 },
        new Effect { m = Mat.Blood, stain = Status.Bloody, stainFor = 10 },
        new Effect { m = Mat.Fire, dps = 6, cause = "burned", guard = Guard.Fire, flame = true, ignite = 4 },
        new Effect { m = Mat.Lava, dps = 60, cause = "melted in lava", guard = Guard.Fire, ignite = 1000 },
        new Effect { m = Mat.Plasma, dps = 14, cause = "scorched by plasma", guard = Guard.Fire, clears = new[] { Status.Wet } },
        new Effect { m = Mat.Acid, dps = 12, cause = "dissolved in acid", guard = Guard.Acid },
        new Effect { m = Mat.Sludge, dps = 4, cause = "poisoned by sludge", guard = Guard.Acid },
    };

    static bool Turned(Effect e, bool fireProof, bool acidProof) => e.guard == Guard.Fire ? fireProof : e.guard == Guard.Acid && acidProof;

    // The body is in the materials of the `seen` mask (bit per Mat): stain it, light it, hurt it. Returns the damage over dt and what it killed with.
    float Soak(Actor a, ulong seen, bool fireProof, bool acidProof, float dt, out string cause)
    {
        for (int s = 0; s < a.stat.Length; s++) a.stat[s] = Mathf.Max(0, a.stat[s] - dt);
        var bodyEffects = BodyEffects; var states = States;
        bool Here(Effect e) => (seen >> (int)e.m & 1) != 0 && !Turned(e, fireProof, acidProof);
        foreach (var e in bodyEffects)
        {
            if (!Here(e)) continue;
            if (e.clears != null) foreach (var c in e.clears) a[c] = 0;
            if (e.stain.HasValue) a[e.stain.Value] = e.stainFor;
            if (e.lift != 0) a.vel.y += e.lift * dt;
        }
        bool safe = false, kindled = false; float burnFor = 4;
        for (int s = 0; s < states.Length; s++)
            if (a.stat[s] > 0) { safe |= states[s].blocksIgnition; kindled |= states[s].kindles; burnFor = Mathf.Max(burnFor, states[s].burnFor); }
        float dmg = 0; cause = "";
        foreach (var e in bodyEffects)
        {
            if (!Here(e)) continue;
            if (e.ignite > 0 && !safe && Random.value < (kindled ? 1f : e.ignite * dt)) a[Status.Burning] = burnFor;
            if (e.dps > 0 && !(e.flame && safe)) { dmg += e.dps * dt; cause = e.cause; }
        }
        for (int s = 0; s < states.Length; s++)
            if (a.stat[s] > 0 && states[s].dps > 0) { dmg += (states[s].dpsWet > 0 && a[Status.Wet] > 0 ? states[s].dpsWet : states[s].dps) * dt; cause = states[s].cause; }
        return dmg;
    }

    float StatusSpeed(Actor a) { float k = 1; for (int s = 0; s < a.stat.Length; s++) if (a.stat[s] > 0) k *= States[s].speed; return k; }
    float StatusShock(Actor a) { float k = 1; for (int s = 0; s < a.stat.Length; s++) if (a.stat[s] > 0) k *= States[s].shock; return k; }

    // for the harness: the tables behave (rinsing, kindling, protection, speed, shock)
    public string StatusCheck()
    {
        ulong Bit(Mat m) => 1UL << (int)m;
        string c;
        var a = new Actor(); Soak(a, Bit(Mat.Water), false, false, .1f, out c);
        if (a.wet <= 0) return "water leaves no wet";
        var b = new Actor(); b.burning = 3; b.oiled = 3; Soak(b, Bit(Mat.Water), false, false, .1f, out c);
        if (b.burning > 0 || b.oiled > 0) return "water does not put out or rinse";
        var f = new Actor(); float d = Soak(f, Bit(Mat.Oil) | Bit(Mat.Fire), false, false, .1f, out c);
        if (f.burning < 8 || d <= 0) return "oil and flame do not burn for long (" + f.burning + " s)";
        var w = new Actor(); w.wet = 5; d = Soak(w, Bit(Mat.Fire), false, false, .1f, out c);
        if (w.burning > 0 || d > 0) return "a wet body burns";
        var p = new Actor(); d = Soak(p, Bit(Mat.Lava), true, false, .1f, out c);
        if (p.burning > 0 || d > 0) return "fireproof burns in lava";
        var k = new Actor(); Soak(k, Bit(Mat.Cryo), false, false, .1f, out c);
        if (StatusSpeed(k) != .5f || StatusShock(w) != 1.5f) return "cold does not slow, or wet does not conduct";
        return null;
    }
}
