using System.Collections.Generic;
using UnityEngine;

// Map phases 2 and 3, as tables read by the level builder (change a row, not the builder):
//  - Landmarks: the one set piece each kind always holds, in a sealed chamber off the main path behind a narrow plugged bar;
//  - Shortcuts: a second way between two rooms the walk only reaches the long way round, plugged with something easy to dig out;
//  - Hall parts and wandering caves: rooms of a kind are not all one shape;
//  - Modifiers: per-run conditions, each with the first layer it can appear on (like creatures).
public enum Mod { None, Flooded, Blackout, LowGravity, Tremors }

public partial class Game
{
    // ---------- phase 2: landmarks ----------
    // A vessel (walled box of `wall`, filled with `fill`, a lump of `core` in the bottom) stood in a chamber; `door` plugs the narrow bar
    // that leads in. `stack` boxes are piled on top of each other, so cutting under the pile drops it.
    struct Landmark { public MapKind kind; public string name; public Mat wall, fill, core, door; public float w, h; public int stack; }

    static readonly Landmark[] Landmarks = {
        new Landmark { kind = MapKind.Asteroid, name = "crystal seam",   wall = Mat.Ice,      fill = Mat.Cryo,       core = Mat.Amber,   door = Mat.Regolith, w = 3.4f, h = 2.4f, stack = 1 },
        new Landmark { kind = MapKind.Derelict, name = "oxygen plant",   wall = Mat.Metal,    fill = Mat.Oxygen,     core = Mat.Scrap,   door = Mat.Rust,     w = 3.6f, h = 2.4f, stack = 1 },
        new Landmark { kind = MapKind.Mine,     name = "ore chamber",    wall = Mat.Rock,     fill = Mat.Ore,        core = Mat.RadOre,  door = Mat.Regolith, w = 3.8f, h = 2.4f, stack = 1 },
        new Landmark { kind = MapKind.Hollow,   name = "spore garden",   wall = Mat.Moss,     fill = Mat.Spores,     core = Mat.Amber,   door = Mat.Regolith, w = 3.4f, h = 2.4f, stack = 1 },
        new Landmark { kind = MapKind.Reactor,  name = "reactor core",   wall = Mat.Metal,    fill = Mat.Cryo,       core = Mat.RadOre,  door = Mat.Glass,    w = 3.4f, h = 3.4f, stack = 1 },
        new Landmark { kind = MapKind.Wreck,    name = "cargo stack",    wall = Mat.Metal,    fill = Mat.Oil,        core = Mat.Thermite, door = Mat.Rust,    w = 3.0f, h = 2.0f, stack = 2 },
        new Landmark { kind = MapKind.Comet,    name = "gas pocket",     wall = Mat.Ice,      fill = Mat.MethaneIce, core = Mat.DryIce,  door = Mat.Regolith, w = 3.6f, h = 2.4f, stack = 1 },
        new Landmark { kind = MapKind.Biodome,  name = "greenhouse",     wall = Mat.Glass,    fill = Mat.Water,      core = Mat.Moss,    door = Mat.Glass,    w = 3.6f, h = 2.4f, stack = 1 },
        new Landmark { kind = MapKind.Geode,    name = "crystal heart",  wall = Mat.Crystal,  fill = Mat.Crystal,    core = Mat.Amber,   door = Mat.Crystal,  w = 3.2f, h = 2.8f, stack = 1 },
        new Landmark { kind = MapKind.Foundry,  name = "crucible",       wall = Mat.Obsidian, fill = Mat.Lava,       core = Mat.Thermite, door = Mat.Metal,   w = 3.4f, h = 2.6f, stack = 1 },
    };

    static (string name, bool required, float chance, int kind)[] structureList;
    // the heart vault (any kind) and each kind's landmark; a required one always claims a cell. Built on first use: static
    // initialisers in a partial class run in no fixed order
    static (string name, bool required, float chance, int kind)[] Structures
    {
        get
        {
            if (structureList != null) return structureList;
            var l = new List<(string, bool, float, int)> { ("heart vault", true, 1f, -1) };
            foreach (var m in Landmarks) l.Add((m.name, true, 1f, (int)m.kind));
            return structureList = l.ToArray();
        }
    }
    bool Applies(int s) => Structures[s].kind < 0 || Structures[s].kind == (int)mapKind;

    public string landmark;                              // this level's landmark ("name" in its chamber, "name (loose)" when it had to stand in a hall)
    public int shortcuts;                                // plugged second ways this level has

    void Vessel(Landmark m, float x, float floor)
    {
        for (int k = 0; k < m.stack; k++)
        {
            float cx = x + (k % 2 == 0 ? 0 : .5f), f = floor + k * m.h;
            Block(cx - m.w / 2, f, cx + m.w / 2, f + m.h, m.wall);
            Block(cx - m.w / 2 + .4f, f + .4f, cx + m.w / 2 - .4f, f + m.h - .4f, m.fill);
            if (k == 0) Block(cx - .6f, f + .4f, cx + .6f, f + 1.2f, m.core);
        }
    }

    // the chamber: a shell, the vessel on its floor, a narrow bar plugged with the landmark's door material, and a purse of credits
    void BuildLandmark(Landmark m, Vector2 v, Vector2? room, float side)
    {
        Mat shell = IsRect(mapKind) ? Mat.Metal : palRock;
        Block(v.x - 4.2f, v.y - 2.8f, v.x + 4.2f, v.y + 2.8f, shell);
        Block(v.x - 3.6f, v.y - 2.2f, v.x + 3.6f, v.y + 2.2f, Mat.Air);
        Vessel(m, v.x, v.y - 2.2f);
        if (room != null)
        {
            float xa = room.Value.x + side * 5.2f, xb = v.x - side * 3.6f;
            Block(Mathf.Min(xa, xb), v.y - .6f, Mathf.Max(xa, xb), v.y + .6f, m.door);
        }
        else Block(v.x - 4.2f, v.y - .6f, v.x - 3.6f, v.y + .6f, m.door);
        DropGold(P(v.x - (side == 0 ? -1 : side) * 2.9f, v.y - 1.8f), 30 + 20 * depth);
        AddLight(P(v.x, v.y), Lamp(1), 7);
    }

    // ---------- phase 2: shortcuts ----------
    Mat PlugMat => Mat.Regolith;                         // the weakest solid there is: a few shots open it

    // a second way between two rooms, with its middle filled in: you choose whether to dig
    void Shortcut(Vector2 a, Vector2 b, bool dug = false)
    {
        Tunnel(a, b, dug);
        var mid = IsRect(mapKind) && !dug ? new Vector2(b.x, (a.y + b.y) / 2) : (a + b) / 2;
        Dig(mid, 2.4f, PlugMat, m => m == Mat.Air);
        shortcuts++;
    }

    // ---------- phase 3: hall parts and wandering caves ----------
    static string[] PartsOf(MapKind k)
    {
        switch (k)
        {
            case MapKind.Derelict: return new[] { "ledge", "pit", "crater", "pillars" };
            case MapKind.Mine: return new[] { "ledge", "crater", "pit", "barrier" };
            case MapKind.Reactor: return new[] { "pillars", "ledge", "barrier" };
            case MapKind.Wreck: return new[] { "ledge", "crater", "barrier", "pillars" };
            case MapKind.Biodome: return new[] { "ledge", "pit", "crater" };
            case MapKind.Foundry: return new[] { "pillars", "pit", "ledge" };
            default: return new string[0];
        }
    }

    // zero to two of the kind's parts, kept low enough to jump (a jump clears 1.3 m) and clear of the corridor band
    void Shape(int i, Vector2 c, float hw, float hh, float floorY)
    {
        var parts = new List<string>(PartsOf(mapKind));
        for (int n = Rand(0, 3); n > 0 && parts.Count > 0; n--)
        {
            string part = parts[Rand(0, parts.Count)]; parts.Remove(part);
            float s = Rand(0, 2) * 2 - 1, x = c.x + s * Span(hw * .3f, hw * .7f);
            switch (part)
            {
                case "ledge": Plate(Mathf.Min(x, x + s * 3.6f), floorY, Mathf.Max(x, x + s * 3.6f), floorY + .9f, palRock); break;
                case "barrier": Plate(x - .2f, floorY, x + .2f, floorY + 1f, palRock); break;
                case "pit": Block(x - 2.2f, floorY - 1f, x + 2.2f, floorY, Mat.Air); break;
                case "crater": Dig(new Vector2(x, floorY + .2f), Span(.8f, 1.4f), Rand(0, 2) == 0 ? Mat.Rubble : Mat.Scrap, m => m == Mat.Air); break;
                case "pillars": Post(c.x - hw * .45f, c, hh, floorY, palRock, .3f); Post(c.x + hw * .45f, c, hh, floorY, palRock, .3f); break;
            }
        }
    }

    // a cave room carved by a walker that wanders, so no two are the same blob
    void Wander(Vector2 c, float size)
    {
        Dig(c, size * .8f, Mat.Air);
        var p = c;
        for (int k = 0; k < 16; k++)
        {
            p += new Vector2(Span(-1.5f, 1.5f), Span(-.7f, .7f));
            p = new Vector2(Mathf.Clamp(p.x, c.x - size * 1.8f, c.x + size * 1.8f), Mathf.Clamp(p.y, c.y - size * .6f, c.y + size * .6f));
            Dig(p, Span(1.3f, 2.3f), Mat.Air);
        }
    }

    // ---------- phase 3: modifiers ----------
    public static readonly (Mod mod, string name, int minLayer)[] Mods = {
        (Mod.Flooded, "flooded", 1), (Mod.Blackout, "blackout", 1), (Mod.LowGravity, "low gravity", 2), (Mod.Tremors, "tremors", 2),
    };
    public Mod mod;
    public int forceMod = -2;                           // -2 rolls it, -1 none, else a Mod
    public float lightScale = 1, gravScale = 1;
    float tremorIn;
    public string ModName => mod == Mod.None ? "" : System.Array.Find(Mods, m => m.mod == mod).name;

    // none on layer 1; after that one level in three or four, chosen among those the layer has unlocked
    Mod PickMod()
    {
        if (forceMod != -2) return forceMod < 0 ? Mod.None : (Mod)forceMod;
        if (depth == 0 || rng.NextDouble() > .2 + .1 * depth) return Mod.None;
        var pool = new List<Mod>();
        foreach (var m in Mods) if (m.minLayer <= depth) pool.Add(m.mod);
        return pool.Count == 0 ? Mod.None : pool[rng.Next(pool.Count)];
    }

    void StartMod()
    {
        mod = PickMod();
        lightScale = mod == Mod.Blackout ? .3f : 1; gravScale = mod == Mod.LowGravity ? .45f : 1; tremorIn = 20;
    }

    // what a modifier does to the finished rock (the others work through lightScale, gravScale and UpdateMod)
    void ApplyMod(List<(Vector2 c, float hw, float hh)> halls)
    {
        if (mod != Mod.Flooded) return;
        Mat water = mapKind == MapKind.Foundry ? Mat.Cryo : Mat.Water;                 // lava rooms flood with coolant
        for (int i = 1; i < halls.Count; i++)
        {
            var (c, hw, hh) = halls[i];
            InRoom(c, () => Plate(c.x - hw - 1, c.y - hh, c.x + hw + 1, c.y - hh + 1.8f, water));
        }
    }

    // the rock above gives way in a few places near the player
    public void Quake()
    {
        InRoom(player.Mid, () =>                          // above is the player's up: away from the core on a planetoid
        {
            for (int k = 0; k < 3; k++)
            {
                int x = foC.x + Rand(-90, 90), ceil = Scan(x, foC.y, 1, 150);
                if (ceil >= 0) { var c = Fc(x, ceil + 1); world.Carve(World.Center(c.x, c.y, 0), 1.1f, 3); }
            }
        });
        PlayAt(Sound.Boom, player.pos);
        Say("The rock shudders.", 2);
    }

    void UpdateMod(float dt)
    {
        if (mod != Mod.Tremors || inDeck) return;
        tremorIn -= dt;
        if (tremorIn > 0) return;
        tremorIn = Span(18, 32);
        Quake();
    }
}
