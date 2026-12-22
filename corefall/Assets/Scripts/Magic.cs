using System;
using System.Collections.Generic;
using UnityEngine;

public enum SpellType { Shot, Modifier, Multi }

[Flags] public enum Fx { None = 0, Fire = 1, Acid = 2, Water = 4, Electric = 8, Teleport = 16, Drill = 32, Homing = 64, Trigger = 128, Void = 256, Oil = 512, Cryo = 1024, Thermite = 2048, Lift = 4096, Oxy = 8192, Hydro = 16384 }

public class Spell
{
    public string name, tag; public SpellType type; public Color color; public int price;
    public float mana, delay, recharge, damage, speed, life, radius, gravity, spread, size = .12f;
    public int uses = -1, power = 8, bounces, draws; public Fx fx;
    public float energy;      // what each ray of its blast can spend; power is the hardest durability it breaks
}

// A cast, resolved: what leaves the emitter.
public class Shot
{
    public Spell spell; public float damage, speed, life, radius, spread; public int bounces, power; public float energy; public Fx fx;
    public List<Shot> payload;
}

public static class Spells
{
    public static readonly Spell[] All;
    public static Spell Get(string tag) => Array.Find(All, s => s.tag == tag);

    static Spells()
    {
        var l = new List<Spell>();
        Spell P(string name, string tag, Color c, float mana, float dmg, float speed, float life, float delay, int price)
        { var s = new Spell { name = name, tag = tag, color = c, mana = mana, damage = dmg, speed = speed, life = life, delay = delay, price = price }; l.Add(s); return s; }
        Spell M(string name, string tag, float mana, float delay, int price)
        { var s = P(name, tag, new Color(.55f, .75f, 1f), mana, 0, 0, 0, delay, price); s.type = SpellType.Modifier; s.power = 0; return s; }

        var x = P("Spark Dart", "SPK", new Color(.85f, .5f, 1f), 5, 3, 48, .8f, .05f, 60); x.spread = 1; x.radius = .45f; x.energy = 4e5f;      // spark bolt
        x = P("Trigger Dart", "TRG", new Color(1f, .4f, .8f), 10, 3, 42, .8f, .05f, 130); x.radius = .45f; x.fx = Fx.Trigger; x.energy = 4e5f;
        x = P("Pinball Orb", "PIN", new Color(.5f, 1f, .6f), 5, 3, 24, 3f, -.02f, 80); x.bounces = 8; x.gravity = 12; x.spread = 2; x.energy = 2e5f;      // bouncing burst
        x = P("Rail Needle", "RAIL", new Color(.4f, .9f, 1f), 30, 18, 80, 1f, .25f, 160); x.radius = .7f; x.power = 10; x.size = .18f; x.energy = 4e5f;
        x = P("Frag Charge", "FRAG", new Color(.35f, .4f, .3f), 25, 90, 14, 2.5f, 1.67f, 120); x.radius = 3.2f; x.power = 11; x.energy = 6e6f; x.gravity = 22; x.bounces = 3; x.uses = 3; x.size = .4f;
        x = P("Comet Rocket", "RKT", new Color(1f, .55f, .2f), 60, 45, 22, 3f, .9f, 220); x.radius = 2.2f; x.power = 10; x.energy = 4e6f; x.spread = 1; x.size = .28f; x.uses = 10;
        x = P("Bore Beam", "BORE", new Color(1f, .85f, .4f), 1, 3, 30, .16f, -.02f, 150); x.radius = .8f; x.power = 14; x.energy = 1e5f; x.fx = Fx.Drill;      // luminous drill
        x = P("Plasma Spit", "EMB", new Color(1f, .45f, .05f), 15, 4, 18, .9f, .1f, 110); x.fx = Fx.Fire; x.radius = .6f; x.gravity = 8; x.spread = 6; x.energy = 2e5f;
        x = P("Acid Glob", "ACID", new Color(.5f, 1f, .1f), 20, 6, 16, 2f, .2f, 140); x.fx = Fx.Acid; x.energy = 1e5f; x.radius = 1f; x.gravity = 16; x.size = .25f;
        x = P("Coolant Jet", "H2O", new Color(.4f, .9f, 1f), 8, 1, 18, 1.5f, 0, 90); x.fx = Fx.Cryo; x.gravity = 16; x.spread = 4;
        x = P("Hydrazine Slick", "OIL", new Color(.8f, .45f, .85f), 8, 1, 16, 1.5f, 0, 80); x.fx = Fx.Oil; x.gravity = 16; x.spread = 4;
        x = P("Arc Lash", "ARC", new Color(.7f, .9f, 1f), 55, 26, 70, .35f, .5f, 200); x.fx = Fx.Electric; x.radius = .8f; x.spread = 3; x.power = 9; x.energy = 2e5f;
        x = P("Phase Dart", "BLNK", new Color(.3f, 1f, 1f), 35, 0, 36, .9f, .1f, 180); x.fx = Fx.Teleport; x.gravity = 4;
        x = P("Null Sphere", "NULL", new Color(.25f, 0f, .4f), 120, 8, 6, 3f, .8f, 260); x.fx = Fx.Void; x.radius = 1.6f; x.power = 14; x.energy = 1e8f; x.uses = 3; x.size = .7f;

        x = P("Thermite Pellet", "THRM", new Color(1f, .5f, .25f), 20, 2, 16, 2f, .2f, 150); x.fx = Fx.Thermite; x.gravity = 16; x.spread = 3; x.size = .2f;
        x = P("Lift Gel", "GEL", new Color(.55f, 1f, .9f), 12, 1, 14, 2f, .1f, 110); x.fx = Fx.Lift; x.gravity = 14; x.spread = 3;
        x = P("Oxygen Vent", "O2", new Color(.6f, .85f, 1f), 6, 0, 14, 1.2f, .05f, 70); x.fx = Fx.Oxy; x.gravity = 6; x.spread = 5;
        x = P("Hydrogen Vent", "H2", new Color(.95f, .95f, 1f), 6, 0, 14, 1.2f, .05f, 90); x.fx = Fx.Hydro; x.gravity = 4; x.spread = 5;

        x = M("Heavy Charge", "DMG+", 5, .08f, 110); x.damage = 8;
        x = M("Overdrive", "SPD+", 3, 0, 80); x.speed = 2.2f;
        x = M("Focus Lens", "AIM", 1, 0, 60); x.spread = -15;
        x = M("Seeker Core", "HOME", 40, 0, 220); x.fx = Fx.Homing;
        x = M("Quick Cycle", "FAST", 1, -.17f, 160); x.recharge = -.33f;
        x = M("Blast Core", "BOOM", 30, .15f, 170); x.radius = 1.2f; x.power = 1; x.energy = 1e6f;
        x = M("Ricochet", "BNC", 0, 0, 70); x.bounces = 10;
        x = M("Plasma Trail", "HEAT", 10, 0, 90); x.fx = Fx.Fire;
        x = P("Split x2", "X2", new Color(1f, .9f, .5f), 0, 0, 0, 0, 0, 130); x.type = SpellType.Multi; x.draws = 2;
        x = P("Split x3", "X3", new Color(1f, .9f, .5f), 2, 0, 0, 0, 0, 190); x.type = SpellType.Multi; x.draws = 3; x.spread = 8;
        All = l.ToArray();
    }
}

public class Slot
{
    public Spell spell; public int uses;
    public Slot(Spell s) { spell = s; uses = s.uses; }
}

// The wand: slots are drawn left to right (or shuffled); running out starts a recharge.
public class Emitter
{
    public string name; public bool shuffle; public int perCast = 1, capacity = 4;
    public float castDelay = .15f, recharge = .4f, manaMax = 100, manaRegen = 30, spread;
    public Slot[] slots;
    public float mana, delayLeft, rechargeLeft, delayFull = 1, rechargeFull = 1;
    readonly List<Slot> deck = new List<Slot>();
    int next; bool dirty = true;
    static readonly System.Random Rng = new System.Random();

    public Emitter(string name, int capacity, params string[] tags)
    {
        this.name = name; this.capacity = capacity; slots = new Slot[capacity];
        for (int i = 0; i < tags.Length && i < capacity; i++) slots[i] = new Slot(Spells.Get(tags[i]));
    }

    public void Changed() => dirty = true;

    void Reload()
    {
        deck.Clear();
        foreach (var s in slots) if (s != null) deck.Add(s);
        if (shuffle) for (int i = deck.Count - 1; i > 0; i--) { int j = Rng.Next(i + 1); (deck[i], deck[j]) = (deck[j], deck[i]); }
        next = 0; dirty = false;
    }

    public void Tick(float dt)
    {
        mana = Mathf.Min(manaMax, mana + manaRegen * dt);
        delayLeft = Mathf.Max(0, delayLeft - dt);
        rechargeLeft = Mathf.Max(0, rechargeLeft - dt);
    }

    // Returns what was fired, or null when not ready / nothing affordable.
    public List<Shot> Cast(bool unlimited = false)
    {
        if (delayLeft > 0 || rechargeLeft > 0) return null;
        if (dirty) Reload();
        if (deck.Count == 0) return null;
        float delay = castDelay, rech = recharge;
        var mods = new List<Spell>();
        var shots = new List<Shot>();
        Draw(perCast, shots, mods, ref delay, ref rech, unlimited);
        foreach (var s in shots) Apply(s, mods);
        delayFull = delayLeft = Mathf.Max(.03f, delay);
        if (next >= deck.Count) { rechargeFull = rechargeLeft = Mathf.Max(0, rech); Reload(); }
        return shots.Count > 0 ? shots : null;
    }

    void Draw(int draws, List<Shot> shots, List<Spell> mods, ref float delay, ref float rech, bool unlimited)
    {
        while (draws > 0 && next < deck.Count)
        {
            var slot = deck[next++]; var s = slot.spell;
            if (slot.uses == 0 || mana < s.mana) continue;       // skipped, the draw moves on
            mana -= s.mana; delay += s.delay; rech += s.recharge;
            if (s.uses > 0 && !unlimited) slot.uses--;
            if (s.type == SpellType.Modifier) { mods.Add(s); continue; }
            if (s.type == SpellType.Multi) { mods.Add(s); draws += s.draws - 1; continue; }
            var shot = new Shot { spell = s, damage = s.damage, speed = s.speed, life = s.life, radius = s.radius, spread = s.spread + spread, bounces = s.bounces, power = s.power, energy = s.energy, fx = s.fx };
            if ((s.fx & Fx.Trigger) != 0)
            {
                var inner = new List<Shot>(); var im = new List<Spell>();
                Draw(1, inner, im, ref delay, ref rech, unlimited);
                foreach (var p in inner) Apply(p, im);
                shot.payload = inner;
            }
            shots.Add(shot); draws--;
        }
    }

    static void Apply(Shot s, List<Spell> mods)
    {
        foreach (var m in mods)
        {
            if (m.type == SpellType.Multi) { s.spread += m.spread; continue; }
            s.damage += m.damage; if (m.speed > 0) s.speed *= m.speed;
            s.spread += m.spread; s.bounces += m.bounces; s.fx |= m.fx;
            if (m.radius > 0) { s.radius += m.radius; s.power += m.power; s.energy += m.energy; }
        }
        s.spread = Mathf.Max(0, s.spread);
    }

    public static Emitter Random(int tier, System.Random r)
    {
        string[] names = { "Salvage Rod", "Survey Lance", "Weld Wand", "Signal Baton", "Core Tuner", "Drift Staff" };
        int cap = r.Next(2, 4 + tier);
        var e = new Emitter(names[r.Next(names.Length)], Mathf.Min(8, cap))
        {
            shuffle = r.Next(3) == 0,
            perCast = 1,
            castDelay = (float)r.Next(2, 24) / 100,
            recharge = (float)r.Next(20, 90) / 100 - tier * .05f,
            manaMax = r.Next(80, 160) + tier * 80,
            manaRegen = r.Next(25, 60) + tier * 40,
            spread = r.Next(0, 5),
        };
        var shots = Array.FindAll(Spells.All, s => s.type == SpellType.Shot);
        var others = Array.FindAll(Spells.All, s => s.type != SpellType.Shot);
        int filled = r.Next(1, e.capacity + 1);
        var main = shots[r.Next(shots.Length)];
        for (int i = 0; i < filled; i++) e.slots[i] = new Slot(main);
        if (filled > 1 && r.Next(2) == 0) e.slots[0] = new Slot(others[r.Next(others.Length)]);
        e.mana = e.manaMax;
        return e;
    }
}
