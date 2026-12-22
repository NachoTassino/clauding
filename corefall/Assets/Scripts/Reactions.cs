using System;
using System.Collections.Generic;

// What touching does. Every reaction between two materials is one row of the table in BuildReactions (after Noita's materials.xml
// reactions): when a cell of A has B beside it, one time in `odds` per look, B becomes outB, A becomes outA (one time in `spent`), and an
// action may follow (light it, melt it, burst it). A new material only needs its rows, and the engine (Contact) already runs them: the
// cell rules in Sim.cs are the only other place that decides what a cell does.
//   - Rows name a material or a Tag, so "everything that boils" or "everything acid eats" is written once.
//   - One row per pair; the first one written wins, so specific rows go before general ones.
//   - A cell with a row for a neighbour stays awake while it is beside it, so the reaction is tried again next step.
[Flags] public enum Tag { None = 0, Boils = 1, Cold = 2, Corrodible = 4, Fuel = 8 }
public enum Do : byte { None, Ignite, Slag, Rupture }

public partial class World
{
    struct Reaction { public int odds, spent; public Mat outA, outB; public Do act; public byte stop; }

    const Mat Same = (Mat)255;                                   // "leave it as it is"
    const int Mats = 64;                                         // the table is Mats x Mats (the shader palette holds 64)
    static readonly Reaction[] pair = new Reaction[Mats * Mats];   // [actor, neighbour]; odds 0 is no row
    static readonly bool[] reactive = new bool[Mats];            // has any row as the actor: only these look at their neighbours
    static bool reactionsBuilt;

    // a material or a group of them
    readonly struct Sel
    {
        public readonly Mat m; public readonly Tag t;
        Sel(Mat m, Tag t) { this.m = m; this.t = t; }
        public static implicit operator Sel(Mat m) => new Sel(m, Tag.None);
        public static implicit operator Sel(Tag t) => new Sel(Same, t);
        public IEnumerable<Mat> Each() { if (t == Tag.None) yield return m; else for (int i = 0; i <= (int)Mat.Bedrock; i++) if (Has((Mat)i, t)) yield return (Mat)i; }
    }

    static bool Has(Mat m, Tag t)
    {
        var k = Info[(int)m].kind;
        switch (t)
        {
            case Tag.Boils: return m == Mat.Water || m == Mat.Blood || m == Mat.Sludge;
            case Tag.Cold: return m == Mat.Cryo || m == Mat.Ice || m == Mat.DryIce;
            case Tag.Fuel: return Info[(int)m].flammable;
            case Tag.Corrodible:       // any solid or powder but the lined, the hard and the glassy; metal and tanks have rows of their own
                return (k == Kind.Solid || k == Kind.Powder) && m != Mat.Hull && m != Mat.Bedrock && m != Mat.Crystal && m != Mat.Glass && m != Mat.Obsidian
                    && m != Mat.Drum && m != Mat.Metal && m != Mat.O2Tank && m != Mat.CryoTank;
        }
        return false;
    }

    static void Rule(Sel a, Sel b, int odds, Mat outA = Same, Mat outB = Same, Do act = Do.None, int spent = 1, bool stop = false)
    {
        foreach (var ma in a.Each())
            foreach (var mb in b.Each())
            {
                int at = (int)ma * Mats + (int)mb;
                if (pair[at].odds != 0) continue;                // the first row for a pair wins
                pair[at] = new Reaction { odds = odds, spent = spent, outA = outA, outB = outB, act = act, stop = (byte)(stop ? 1 : 0) };
                reactive[(int)ma] = true;
            }
    }

    static void BuildReactions()
    {
        if (reactionsBuilt) return;
        reactionsBuilt = true;
        // slag: boils water, fuses sand, sets when quenched; what it heats is the heat rows below
        Rule(Mat.Lava, Tag.Boils, 1, outA: Mat.Obsidian, outB: Mat.Steam);
        Rule(Mat.Lava, Mat.Cryo, 1, outA: Mat.Rock, outB: Mat.Steam);
        Rule(Mat.Lava, Mat.Sand, 12, outB: Mat.Glass);
        Rule(Mat.Lava, Mat.Oxygen, 8, outB: Mat.Fire);
        // what burns or breaks against slag, air or not
        foreach (var fuel in new[] { Mat.Oil, Mat.Moss, Mat.Fungus, Mat.Crate, Mat.Amber, Mat.Sulfur }) Rule(Mat.Lava, fuel, 25, outB: Mat.Fire);
        Rule(Mat.Lava, Mat.Acid, 2, outA: Mat.Obsidian, spent: 4, outB: Mat.Smoke);
        Rule(Mat.Lava, Mat.DryIce, 1, outA: Mat.Basalt, spent: 4, outB: Mat.CO2);
        Rule(Mat.Lava, Mat.Scrap, 40, outB: Mat.Lava);
        Rule(Mat.Lava, Mat.O2Tank, 40, act: Do.Rupture, stop: true);
        Rule(Mat.Lava, Mat.CryoTank, 40, act: Do.Rupture, stop: true);
        // plasma: a short burst of heat, quenched by water and coolant, that melts plating and fuses sand
        Rule(Mat.Plasma, Tag.Boils, 1, outA: Mat.Air, outB: Mat.Steam);
        Rule(Mat.Plasma, Mat.Cryo, 1, outA: Mat.Air, outB: Mat.Steam);
        Rule(Mat.Plasma, Mat.Oxygen, 3, outB: Mat.Fire);          // ionised air burns
        Rule(Mat.Plasma, Mat.Metal, 60, act: Do.Slag);
        Rule(Mat.Plasma, Mat.Regolith, 80, act: Do.Slag);
        Rule(Mat.Plasma, Mat.Rock, 150, act: Do.Slag);
        Rule(Mat.Plasma, Mat.Sand, 30, outB: Mat.Glass);
        // heat reaching a neighbour: thaws and sublimates ice, lights fuel (slag every look, plasma now and then)
        foreach (var (src, odds) in new[] { (Mat.Lava, 1), (Mat.Plasma, 4) })
        {
            Rule(src, Mat.Ice, odds, outB: Mat.Water);
            Rule(src, Mat.Snow, odds, outB: Mat.Water);
            Rule(src, Mat.DryIce, odds, outB: Mat.CO2);
            Rule(src, Mat.MethaneIce, odds, outB: Mat.Methane);
            Rule(src, Tag.Fuel, odds, act: Do.Ignite);
        }
        // radioactive ore warms what is frozen beside it, slowly
        Rule(Mat.RadOre, Mat.Ice, 50, outB: Mat.Water);
        Rule(Mat.RadOre, Mat.DryIce, 50, outB: Mat.CO2);
        Rule(Mat.RadOre, Mat.MethaneIce, 50, outB: Mat.Methane);
        Rule(Mat.RadOre, Mat.Cryo, 50, outB: Mat.Steam);
        // water: thins blood and hydrazine, turns ash to sludge, crusts snow into ice and boils off volatile ice (freezing as it does)
        Rule(Mat.Water, Mat.Blood, 60, outB: Mat.Water);
        Rule(Mat.Water, Mat.Hydrazine, 40, outB: Mat.Water);
        Rule(Mat.Water, Mat.Ash, 40, outB: Mat.Sludge);
        Rule(Mat.Water, Mat.Snow, 60, outB: Mat.Ice);        // a crust, not a melt: melting would chain through a whole snowfield
        Rule(Mat.Water, Mat.DryIce, 10, outA: Mat.Ice, spent: 2, outB: Mat.CO2);
        Rule(Mat.Water, Mat.MethaneIce, 30, outA: Mat.Ice, spent: 2, outB: Mat.Methane);
        // fire: water turns to steam on it but seldom puts it out; smothered by coolant and carbon dioxide, spreads through the air and into fuel
        Rule(Mat.Fire, Mat.Water, 2, outA: Mat.Smoke, spent: 3, outB: Mat.Steam);
        Rule(Mat.Fire, Mat.Blood, 6, outA: Mat.Smoke, spent: 2, outB: Mat.Ash);
        Rule(Mat.Fire, Mat.Cryo, 1, outA: Mat.Air);
        Rule(Mat.Fire, Mat.CO2, 1, outA: Mat.Air);
        Rule(Mat.Fire, Mat.Ice, 10, outB: Mat.Water);
        Rule(Mat.Fire, Mat.Oxygen, 3, outB: Mat.Fire);            // the whole atmosphere goes up
        Rule(Mat.Fire, Mat.Oil, 3, act: Do.Ignite);
        Rule(Mat.Fire, Mat.Thermite, 60, act: Do.Ignite);        // an open flame is rarely hot enough
        foreach (var gas in new[] { Mat.Hydrogen, Mat.Methane, Mat.Hydrazine }) Rule(Mat.Fire, gas, 2, act: Do.Ignite);
        Rule(Mat.Fire, Tag.Fuel, 14, act: Do.Ignite);
        // ice melts beside fire and slag
        Rule(Mat.Ice, Mat.Fire, 8, outA: Mat.Water);
        Rule(Mat.Ice, Mat.Lava, 8, outA: Mat.Water);
        // acid: thinned by water, lights hydrazine, bursts tanks, rusts plating (giving off hydrogen), eats most else and is sometimes spent doing it
        Rule(Mat.Acid, Mat.Water, 30, outA: Mat.Water, spent: 2, outB: Mat.Steam);
        Rule(Mat.Acid, Mat.Blood, 14, outA: Mat.Smoke, spent: 4, outB: Mat.Ash);
        Rule(Mat.Acid, Mat.Ice, 14, outA: Mat.Water, spent: 4, outB: Mat.Water);
        Rule(Mat.Acid, Mat.Snow, 14, outA: Mat.Water, spent: 4, outB: Mat.Water);
        Rule(Mat.Acid, Mat.Ash, 6, outA: Mat.Water, spent: 3, outB: Mat.CO2);
        Rule(Mat.Acid, Mat.Scrap, 14, outA: Mat.Hydrogen, spent: 3, outB: Mat.Air, stop: true);
        Rule(Mat.Acid, Mat.Hydrazine, 1, act: Do.Ignite);
        Rule(Mat.Acid, Mat.O2Tank, 14, act: Do.Rupture, stop: true);
        Rule(Mat.Acid, Mat.CryoTank, 14, act: Do.Rupture, stop: true);
        Rule(Mat.Acid, Mat.Metal, 14, outA: Mat.Hydrogen, spent: 6, outB: Mat.Rust);
        Rule(Mat.Acid, Tag.Corrodible, 14, outA: Mat.Smoke, spent: 3, outB: Mat.Air, stop: true);
        // cryo coolant: freezes what it touches and is used up doing it; quenches slag, fire and plasma
        Rule(Mat.Cryo, Mat.Water, 2, outA: Mat.Steam, spent: 3, outB: Mat.Ice);
        Rule(Mat.Cryo, Mat.Blood, 2, outA: Mat.Air, spent: 3, outB: Mat.Ice);
        Rule(Mat.Cryo, Mat.Lava, 1, outA: Mat.Steam, outB: Mat.Rock);
        Rule(Mat.Cryo, Mat.Fire, 1, outA: Mat.Steam, spent: 3, outB: Mat.Air);
        Rule(Mat.Cryo, Mat.Plasma, 1, outA: Mat.Steam, spent: 3, outB: Mat.Air);
        Rule(Mat.Cryo, Mat.Oil, 20, outA: Mat.Steam);
        Rule(Mat.Cryo, Mat.Acid, 4, outA: Mat.Steam, spent: 3, outB: Mat.Ice);
        Rule(Mat.Cryo, Mat.Hydrazine, 4, outA: Mat.Steam, spent: 3, outB: Mat.Ice);
        Rule(Mat.Cryo, Mat.Steam, 2, outB: Mat.Snow);
        Rule(Mat.Cryo, Mat.CO2, 6, outA: Mat.Air, spent: 3, outB: Mat.DryIce);
        Rule(Mat.Cryo, Mat.Methane, 6, outA: Mat.Air, spent: 3, outB: Mat.MethaneIce);
        // rust breaks hydrazine down into gas and is left as clean metal, so one skin of rust cannot drain a whole pool
        Rule(Mat.Rust, Mat.Hydrazine, 10, outA: Mat.Metal, outB: Mat.Hydrogen);
        // steam turns back to water on anything cold, slowly enough to be seen
        Rule(Mat.Steam, Tag.Cold, 30, outA: Mat.Water);
    }

    // for the harness: every row makes sense (materials exist, odds are real, the actor is marked reactive)
    public static string ReactionCheck()
    {
        BuildReactions();
        int rows = 0, end = (int)Mat.Bedrock;
        for (int a = 0; a < Mats; a++)
            for (int b = 0; b < Mats; b++)
            {
                var r = pair[a * Mats + b];
                if (r.odds == 0) continue;
                rows++;
                bool fine = a <= end && b <= end && r.odds >= 1 && r.spent >= 1 && (r.outA == Same || (int)r.outA <= end) && (r.outB == Same || (int)r.outB <= end)
                    && reactive[a] && (r.outA != Same || r.outB != Same || r.act != Do.None);
                if (!fine) return "reaction row " + (Mat)a + " + " + (Mat)b + " is malformed";
            }
        return rows > 40 ? null : "only " + rows + " reaction rows";
    }
}
