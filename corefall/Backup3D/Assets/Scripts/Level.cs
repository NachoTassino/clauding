using System.Collections.Generic;
using UnityEngine;

public enum Pick { Gold, Heart, Restore, Emitter, Spell, Perk, Portal, CoreHeart }

public partial class Game
{
    class Pickup
    {
        public Pick type; public Vector3 pos, vel; public GameObject go; public int price, value; public float life = 1e9f;
        public Emitter emitter; public Spell spell; public string perk;
        public float age;
    }
    class Particle { public GameObject go; public Vector3 vel; public float life; }
    class Popup { public Vector3 pos; public string text; public float t; public bool mine; }

    readonly List<Pickup> pickups = new List<Pickup>();
    readonly List<Particle> particles = new List<Particle>();
    readonly Stack<GameObject> spare = new Stack<GameObject>();
    readonly List<Popup> popups = new List<Popup>();
    Light flash; float flashLeft;
    Transform levelRoot, sky;
    Vector3 exitPos;
    float startY;
    Pickup near;

    public static readonly string[] LayerNames = { "Frost Crust", "Dead Refinery", "Bloom Hollows", "Molten Heart" };

    public static readonly (string id, string name, string text)[] Perks = {
        ("fireproof", "Thermal Weave", "Fire and lava cannot hurt you"),
        ("acidproof", "Corrosion Seal", "Acid and sludge cannot hurt you"),
        ("blastproof", "Blast Padding", "Explosions cannot hurt you"),
        ("tinker", "Field Bench", "Rearrange spells anywhere"),
        ("tank", "Twin Tanks", "Twice the jet fuel"),
        ("vampire", "Hemovore", "Nearby kills restore health"),
        ("spare", "Spare Life", "Survive one death"),
        ("greed", "Salvage Rights", "Double credits"),
        ("infinite", "Endless Charge", "Limited spells never run out"),
    };

    // ---------- level building ----------
    void Clear()
    {
        foreach (var e in enemies) Destroy(e.model);
        foreach (var s in shots) Destroy(s.go);
        foreach (var k in pickups) Destroy(k.go);
        foreach (var p in particles) { p.go.SetActive(false); spare.Push(p.go); }
        enemies.Clear(); shots.Clear(); pickups.Clear(); particles.Clear(); popups.Clear(); litTanks.Clear();
        near = null;
        if (levelRoot) Destroy(levelRoot.gameObject);
        world?.Destroy();
        levelRoot = new GameObject("Level").transform;
    }

    int Rand(int a, int b) => rng.Next(a, b);

    void Ambience(Color fog, Color accent, float fogNear, float fogFar, int tune)
    {
        cam.backgroundColor = fog * .5f;
        look.fog = (fog * .5f).linear; look.fogNear = fogNear; look.fogFar = fogFar;
        Shader.SetGlobalColor("_Accent", accent);
        var hue = fog / fog.maxColorComponent;
        Shader.SetGlobalColor("_Tint", Color.Lerp(Color.white, hue, .6f) * .7f);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(.14f, .14f, .2f) + fog;
        RenderSettings.ambientEquatorColor = new Color(.1f, .09f, .14f) + fog * .7f;
        RenderSettings.ambientGroundColor = new Color(.08f, .05f, .08f) + fog * .5f;
        if (quiet) return;
        Destroy(music.clip);
        music.clip = Sound.Music(tune); music.Play();
    }

    void AddLight(Vector3 p, Color c, float range, float intensity = 1.7f)
    {
        var l = new GameObject("glow").AddComponent<Light>();
        l.transform.SetParent(levelRoot); l.transform.position = p;
        l.type = LightType.Point; l.color = c; l.range = range; l.intensity = intensity;
        l.shadows = LightShadows.Soft; l.shadowStrength = .85f;
    }

    static Vector3 M(int x, int y, int z) => new Vector3(x + .5f, y + .5f, z + .5f) * .5f;   // design cell centre, in metres

    public void LoadLevel()
    {
        Clear();
        Random.InitState(rng.Next());
        const int K = World.K;
        var w = world = new World(64 * K, 88 * K, 64 * K, rng.Next());
        w.TankLit = p => litTanks.Add(p);
        inDeck = false;

        Mat rock = new[] { Mat.Rock, Mat.Rock, Mat.Regolith, Mat.Rock }[depth];
        Mat second = new[] { Mat.Ice, Mat.Metal, Mat.Fungus, Mat.Metal }[depth];
        Mat liquid = new[] { Mat.Water, Mat.Oil, Mat.Acid, Mat.Lava }[depth];
        Mat liquid2 = new[] { Mat.Oil, Mat.Water, Mat.Sludge, Mat.Oil }[depth];
        int top = depth == 0 ? 74 : 86;                       // the first layer opens onto space

        w.FillU(0, 0, 0, 63, top, 63, Mat.Hull);
        w.FillU(1, 1, 1, 62, top, 62, rock);
        if (depth > 0) w.FillU(0, 87, 0, 63, 87, 63, Mat.Hull);

        float off = Rand(0, 1000);
        float N(float u, float v, float f) => Mathf.PerlinNoise(u * f + off, v * f + off * .7f);
        for (int X = K; X < 63 * K; X++) for (int Y = K; Y < (top + 1) * K; Y++) for (int Z = K; Z < 63 * K; Z++)
        {
            float x = X / (float)K, y = Y / (float)K, z = Z / (float)K;
            float n = (N(x, y, .09f) + N(y, z, .09f) + N(z, x, .09f)) / 3 + (N(x + y, z - y, .45f) - .5f) * .045f;
            float m = (N(x + 77, y, .13f) + N(y + 31, z, .13f) + N(z + 59, x, .13f)) / 3;
            if (n > .57f) w.Fill(X, Y, Z, X, Y, Z, Mat.Air);
            else if (m > .6f) w.Fill(X, Y, Z, X, Y, Z, second);
            else if (m < .36f) w.Fill(X, Y, Z, X, Y, Z, Mat.Regolith);
        }

        // ore, sand and liquid pockets
        for (int i = 0; i < 70; i++) w.BallU(new Vector3Int(Rand(4, 60), Rand(4, top - 8), Rand(4, 60)), Rand(1, 3), Mat.Ore, m => m != Mat.Air);
        for (int i = 0; i < 18; i++) w.BallU(new Vector3Int(Rand(6, 58), Rand(10, top - 10), Rand(6, 58)), Rand(2, 4), Mat.Sand, m => m != Mat.Air);
        for (int i = 0; i < 16; i++) w.BallU(new Vector3Int(Rand(6, 58), Rand(8, top - 8), Rand(6, 58)), Rand(3, 5), i % 3 == 0 ? liquid2 : liquid, m => m != Mat.Air);

        // rooms joined by tunnels, so there is always a way down
        var spawn = new Vector3Int(32, top - 12, 14);
        var rooms = new List<Vector3Int>();
        for (int i = 0; i < 9; i++) rooms.Add(new Vector3Int(Rand(10, 54), top - 24 - i * (top - 36) / 9, Rand(12, 54)));
        var exit = new Vector3Int(32, 7, 44);
        var prev = spawn;
        var path = new List<Vector3Int>(rooms) { exit };
        foreach (var r in path)
        {
            for (float t = 0; t <= 1; t += .04f)
                w.Ball(Vector3Int.RoundToInt((Vector3.Lerp(prev, r, t) + Random.insideUnitSphere * 1.2f) * K), 3 * K, Mat.Air);
            prev = r;
        }
        for (int i = 0; i < rooms.Count; i++)
        {
            var c = rooms[i];
            int size = Rand(6, 10);
            w.BallU(c, size, Mat.Air);
            if (i % 2 == 0) w.BallU(c + new Vector3Int(0, -size, 0), size - 2, i % 4 == 0 ? liquid : liquid2, m => m != Mat.Air);
            else
            {
                // a wrecked deck plate with fuel tanks on it
                int y = c.y - size + 3;
                w.FillU(c.x - 4, y, c.z - 3, c.x + 4, y, c.z + 3, Mat.Metal);
                for (int j = 0; j < (depth == 1 ? 3 : 1); j++) { int tx = c.x + Rand(-3, 3), tz = c.z + Rand(-2, 2); w.FillU(tx, y + 1, tz, tx + 1, y + 3, tz + 1, Mat.Tank); }
            }
            for (int j = 0; j < 3; j++)
                w.BallU(c + Vector3Int.RoundToInt(Random.onUnitSphere * (size + .5f)), 1, Mat.Crystal, m => m != Mat.Air);
            AddLight(M(c.x, c.y + 3, c.z), LightColors[depth][i % 2], 15);
        }

        // landing site
        w.BallU(spawn, 9, Mat.Air);
        w.FillU(spawn.x - 8, spawn.y - 6, spawn.z - 8, spawn.x + 8, spawn.y - 5, spawn.z + 9, rock);
        w.FillU(spawn.x - 8, spawn.y - 4, spawn.z - 8, spawn.x + 8, spawn.y + 3, spawn.z + 7, Mat.Air);
        w.FillU(spawn.x + 3, spawn.y - 6, spawn.z + 2, spawn.x + 6, spawn.y - 5, spawn.z + 6, liquid);
        w.BallU(spawn + new Vector3Int(-6, -4, 6), 1, Mat.Crystal);
        w.BallU(spawn + new Vector3Int(6, -3, 8), 1, Mat.Crystal);
        w.FillU(spawn.x - 7, spawn.y - 4, spawn.z + 2, spawn.x - 6, spawn.y - 2, spawn.z + 3, Mat.Tank);
        AddLight(M(spawn.x, spawn.y + 2, spawn.z + 4), new Color(.7f, .72f, 1f), 16, 1.2f);
        AddLight(M(spawn.x - 9, spawn.y - 1, spawn.z + 10), LightColors[depth][1], 13);
        AddLight(M(spawn.x + 9, spawn.y - 1, spawn.z), LightColors[depth][0], 13, 2.6f);

        // the first layer is the asteroid's surface: open sky, stars, a way down
        if (depth == 0)
            for (int X = 0; X < 64 * K; X++) for (int Z = 0; Z < 64 * K; Z++)
            {
                float x = X / (float)K, z = Z / (float)K;
                bool flat = Mathf.Abs(x - spawn.x) <= 9 && z <= spawn.z + 12;
                float ground = spawn.y - 5 + (flat ? 0 : (Mathf.PerlinNoise(x * .08f + off, z * .08f) - .3f) * 12 + (Mathf.PerlinNoise(x * .4f, z * .4f) - .5f) * 1.6f);
                w.Fill(X, Mathf.RoundToInt((ground + 1) * K), Z, X, 88 * K - 1, Z, Mat.Air);
            }
        var mouth = spawn + new Vector3Int(0, -5, 13);
        for (float t = 0; t <= 1; t += .04f) w.Ball(Vector3Int.RoundToInt(Vector3.Lerp(mouth, rooms[0], t) * K), 3 * K, Mat.Air);

        // exit chamber
        w.BallU(exit + new Vector3Int(0, 3, 0), depth == 3 ? 14 : 7, Mat.Air);
        w.FillU(exit.x - 8, 1, exit.z - 8, exit.x + 8, 4, exit.z + 8, Mat.Hull);
        exitPos = M(exit.x, 5, exit.z) + Vector3.up * .8f;
        AddLight(exitPos + Vector3.up * 2, Acid, 12);

        w.WakeAll();
        w.BuildView(solidMat, fluidMat);
        Decorate(spawn, rooms);
        Ambience(new[] { new Color(.07f, .05f, .17f), new Color(.17f, .05f, .03f), new Color(.08f, .11f, .03f), new Color(.17f, .02f, .07f) }[depth],
                 new[] { Acid, Orng, Pink, Pink }[depth], 14, depth == 0 ? 70 : 46, depth);

        player.pos = M(spawn.x, spawn.y - 4, spawn.z - 4) - Vector3.up * .24f;
        player.vel = Vector3.zero; player.burning = 0; yaw = 0; pitch = depth == 0 ? 6 : 14;
        startY = player.pos.y;

        var pool = depth == 0 ? new[] { EnemyType.Mite, EnemyType.Drifter, EnemyType.Scav }
                 : depth == 1 ? new[] { EnemyType.Scav, EnemyType.Popper, EnemyType.Welder, EnemyType.Mite }
                 : depth == 2 ? new[] { EnemyType.Spitter, EnemyType.Drifter, EnemyType.Popper, EnemyType.Mite }
                 : new[] { EnemyType.Golem, EnemyType.Welder, EnemyType.Popper, EnemyType.Scav };
        foreach (var room in rooms)
            for (int j = 0; j < 2 + (depth + 1) / 2; j++)
                Spawn(pool[Rand(0, pool.Length)], FloorNear(room + new Vector3Int(Rand(-4, 5), 0, Rand(-4, 5))), 1 + .25f * depth);
        if (depth == 0) Spawn(EnemyType.Mite, FloorNear(spawn + new Vector3Int(-3, 0, 7)), 1);

        AddPickup(Pick.Heart, FloorNear(rooms[Rand(2, 7)]) + Vector3.up * .8f);
        foreach (int i in new[] { 1, 5 }) AddPickup(Pick.Emitter, FloorNear(rooms[i] + new Vector3Int(2, 0, 2)) + Vector3.up * .8f, emitter: Emitter.Random(depth, rng));
        foreach (int i in new[] { 3, 7 }) AddPickup(Pick.Spell, FloorNear(rooms[i] + new Vector3Int(-2, 0, -2)) + Vector3.up * .8f, spell: Spells.All[Rand(0, Spells.All.Length)]);

        if (depth == 3) Spawn(EnemyType.Warden, exitPos + Vector3.up * 3, 1);
        else AddPickup(Pick.Portal, exitPos);
        Say("Layer " + (depth + 1) + ": " + LayerNames[depth], 5);
    }

    // The rest stop between layers: restore, shop, one perk, and a place to rebuild emitters.
    public void LoadDeck()
    {
        Clear();
        var w = world = new World(32 * World.K, 18 * World.K, 56 * World.K, rng.Next());
        inDeck = true;
        w.FillU(0, 0, 0, 31, 17, 55, Mat.Hull);
        w.FillU(1, 2, 1, 30, 14, 54, Mat.Air);
        w.FillU(1, 1, 1, 30, 1, 54, Mat.Metal);
        for (int z = 6; z < 54; z += 10) { w.FillU(1, 14, z, 30, 14, z, Mat.Crystal); w.FillU(1, 2, z, 1, 13, z, Mat.Metal); w.FillU(30, 2, z, 30, 13, z, Mat.Metal); }
        w.BuildView(solidMat, fluidMat);
        Ambience(new Color(.06f, .05f, .12f), Acid, 24, 75, 0);
        for (int z = 8; z < 56; z += 16) AddLight(M(16, 12, z), z == 24 ? Viol : Bone, 17, z == 24 ? 2.4f : 1.2f);
        AddLight(M(3, 6, 36), Pink, 12);
        BuildSign(new Vector3(8, 4.6f, 27), 0, 6, 2.2f, Acid, "SAFE DECK", "SECTOR 0" + (depth + 1), "無重力");
        BuildSign(new Vector3(.9f, 3.4f, 12), -90, 3.4f, 1.8f, Orng, "HOLD FAST", "NO BRAKES", "深度");
        BuildSign(new Vector3(15.1f, 3.4f, 12), 90, 3.4f, 1.8f, Pink, "ARMORY", "NS-4 RODS", "武器");
        BuildSign(new Vector3(.9f, 3.4f, 21), -90, 3.4f, 1.8f, Viol, "PICK ONE", "UPGRADE", "強化");
        BuildSign(new Vector3(15.1f, 3.4f, 21), 90, 3.4f, 1.8f, Bone, "07 KAIROS", "LIFT " + (depth + 1), "降下");

        player.pos = new Vector3(8f, 1.01f, 2f); player.vel = Vector3.zero; player.burning = 0; yaw = 0; pitch = 10;
        AddPickup(Pick.Restore, new Vector3(8, 1.8f, 6));
        for (int i = 0; i < 3; i++) AddPickup(Pick.Emitter, new Vector3(3 + i * 2.2f, 1.8f, 11), emitter: Emitter.Random(depth + 1, rng), price: 100 + depth * 60 + Rand(0, 60));
        for (int i = 0; i < 3; i++) { var s = Spells.All[Rand(0, Spells.All.Length)]; AddPickup(Pick.Spell, new Vector3(10.5f + i * 1.8f, 1.8f, 11), spell: s, price: s.price); }
        var open = new List<(string id, string name, string text)>(Perks);
        open.RemoveAll(x => player.perks.Contains(x.id));
        for (int i = 0; i < 3 && open.Count > 0; i++)
        {
            int n = Rand(0, open.Count);
            AddPickup(Pick.Perk, new Vector3(4.5f + i * 3.5f, 1.8f, 18), perk: open[n].id);
            open.RemoveAt(n);
        }
        AddPickup(Pick.Portal, new Vector3(8, 1.8f, 25));
        Say("Safe deck. Rebuild your emitters with TAB, then take the lift down.", 7);
    }

    Vector3 FloorNear(Vector3Int c)
    {
        int x = c.x * World.K, y = c.y * World.K, z = c.z * World.K;
        while (y > 4 && !world.Blocks(x, y - 1, z) && World.Info[(int)world.Get(x, y - 1, z)].kind != Kind.Liquid) y--;
        bool Stuck() { for (int i = 0; i < 6; i++) if (world.Blocks(x, y + i, z)) return true; return false; }
        while (y < world.H - 8 && Stuck()) y++;
        return World.Center(x, y, z) - Vector3.up * .11f;
    }

    static readonly Color[][] LightColors = { new[] { new Color(.322f, 0f, 1f), new Color(.4f, .75f, 1f) }, new[] { new Color(1f, .333f, 0f), new Color(.918f, .008f, .494f) },
        new[] { new Color(.753f, .988f, .016f), new Color(.918f, .008f, .494f) }, new[] { new Color(.918f, .008f, .494f), new Color(1f, .333f, 0f) } };

    // shortcut: scenery is not solid and outlives explosions; give it voxel footprints if that shows
    void Decorate(Vector3Int spawn, List<Vector3Int> rooms)
    {
        for (int i = 0; i < rooms.Count; i++)
        {
            var c = rooms[i];
            BuildBeacon(FloorNear(c + new Vector3Int(Rand(-3, 4), 0, Rand(-3, 4))), LightColors[depth][i % 2]);
            var top = M(c.x, c.y, c.z);
            while (!world.Solid(top) && top.y < c.y * .5f + 6) top.y += .25f;
            for (int j = 0; j < 2; j++)
                BuildCable(top + new Vector3(-2.2f + j, 0, -1.5f + j * 2), top + new Vector3(2.2f, -.2f, j * 1.4f), 1 + j * .5f, j == 0 ? Ink : LightColors[depth][i % 2]);
            if (i % 3 == 1) BuildSign(M(c.x, c.y + 2, c.z + 5), 0, 2.4f, 1.1f, new[] { Orng, Acid, Pink }[i / 3 % 3], "SECTOR " + (depth + 1) + "-" + (i + 1), LayerNames[depth].ToUpperInvariant(), "危険");
        }
        var landing = M(spawn.x, spawn.y - 4, spawn.z) - Vector3.up * .25f;
        if (depth == 0)
        {
            BuildCraft(landing + new Vector3(-4.2f, 1.5f, 3.2f), 148);
            BuildSign(landing + new Vector3(4.6f, 2.4f, 5.6f), 24, 2.8f, 1.3f, Acid, "DROP 07", "OUTRUN THE CORE", "着陸");
        }
        foreach (float x in new[] { -2.6f, 2.6f }) for (int j = 0; j < 2; j++) BuildBeacon(landing + new Vector3(x, 0, -.5f + j * 4), x < 0 ? Pink : Acid);
    }

    Enemy Spawn(EnemyType t, Vector3 p, float scale)
    {
        var e = new Enemy { type = t, pos = p, hp = t.hp * scale, maxHp = t.hp * scale, half = Mathf.Min(.7f, t.size * .8f), height = t.height, flies = t.flies };
        e.think = Random.value; e.model = BuildEnemy(t); e.model.transform.position = p;
        e.rig = e.model.GetComponent<Rig>();
        enemies.Add(e);
        return e;
    }

    void OpenCore()
    {
        AddPickup(Pick.CoreHeart, exitPos);
        Say("The Warden falls. The Core Heart is exposed.", 8);
    }

    // ---------- pickups ----------
    Pickup AddPickup(Pick type, Vector3 pos, Emitter emitter = null, Spell spell = null, string perk = null, int price = 0)
    {
        var k = new Pickup { type = type, pos = pos, emitter = emitter, spell = spell, perk = perk, price = price };
        var go = k.go = BuildPickup(type, spell, perk, emitter);
        go.transform.position = pos;
        go.transform.localScale = Vector3.zero;
        pickups.Add(k);
        return k;
    }

    void DropGold(Vector3 p, int value)
    {
        int n = Mathf.Clamp(value / 5, 1, 8);
        for (int i = 0; i < n; i++)
        {
            var k = AddPickup(Pick.Gold, p + Random.insideUnitSphere * .2f);
            k.value = Mathf.Max(1, value / n); k.life = 15;
            k.vel = Random.insideUnitSphere * 3 + Vector3.up * 3;
        }
    }

    void UpdatePickups(float dt)
    {
        near = null;
        float best = 1.8f;
        foreach (var k in pickups.ToArray())
        {
            if (!k.go) continue;                               // removed earlier in this pass
            float d = Vector3.Distance(k.pos, player.Mid);
            k.age += dt;
            float grown = Mathf.Min(1, k.age * 3.5f);
            k.go.transform.localScale = Vector3.one * (grown + Mathf.Sin(grown * Mathf.PI) * .25f);      // pops in with an overshoot
            if (k.type == Pick.Gold)
            {
                k.life -= dt;
                if (d < 2.5f) k.vel = (player.Mid - k.pos).normalized * 9;
                else k.vel.y -= 18 * dt;
                var next = k.pos + k.vel * dt;
                if (world.Solid(next)) k.vel = new Vector3(k.vel.x * .4f, -k.vel.y * .3f, k.vel.z * .4f); else k.pos = next;
                k.go.transform.rotation = Quaternion.Euler(0, k.age * 420, 0);
                if (d < .7f) { player.gold += k.value * (player.perks.Contains("greed") ? 2 : 1); Play(Sound.Coin, .5f); Remove(k); continue; }
                if (k.life <= 0) { Remove(k); continue; }
                k.go.transform.position = k.pos;
                continue;
            }
            k.go.transform.position = k.pos + Vector3.up * Mathf.Sin(runTime * 2 + k.pos.x) * .12f;
            if (k.type == Pick.Portal) k.go.transform.position = k.pos;
            else k.go.transform.rotation = Quaternion.Euler(0, Mathf.Sin(runTime * 1.2f + k.pos.z) * 40, Mathf.Sin(runTime * 1.7f + k.pos.x) * 5);
            if (d < best) { best = d; near = k; }
            if (d < 1.1f && k.type == Pick.Heart) { player.maxHp += 25; player.hp = player.maxHp; Say("Heart cell: +25 maximum health, fully healed."); Play(Sound.Pickup); Remove(k); }
            else if (d < 1.1f && k.type == Pick.Restore)
            {
                player.hp = player.maxHp;
                foreach (var e in player.emitters) if (e != null) foreach (var s in e.slots) if (s != null) s.uses = s.spell.uses;
                foreach (var s in player.bag) if (s != null) s.uses = s.spell.uses;
                Say("Restored: full health, spells recharged."); Play(Sound.Pickup); Remove(k);
            }
        }
        if (near != null && input.interact) Use(near);
    }

    void Remove(Pickup k) { k.go.SetActive(false); Destroy(k.go); k.go = null; pickups.Remove(k); if (near == k) near = null; }

    void Use(Pickup k)
    {
        if (player.gold < k.price) { Say("Not enough credits."); return; }
        switch (k.type)
        {
            case Pick.Emitter:
                int slot = System.Array.IndexOf(player.emitters, null);
                if (slot < 0) slot = player.selected < 4 ? player.selected : 0;
                var old = player.emitters[slot];
                player.gold -= k.price; player.emitters[slot] = k.emitter; player.selected = slot;
                Remove(k);
                if (old != null) AddPickup(Pick.Emitter, player.Mid + Forward * 1.2f, emitter: old);
                break;
            case Pick.Spell:
                int free = player.bag.IndexOf(null);
                if (free < 0) { Say("Spell bag is full."); return; }
                player.gold -= k.price; player.bag[free] = new Slot(k.spell); Remove(k);
                Say(k.spell.name + " added to your spell bag (TAB).");
                break;
            case Pick.Perk:
                player.perks.Add(k.perk);
                if (k.perk == "tank") { player.flightMax *= 2; player.flight = player.flightMax; }
                Say(System.Array.Find(Perks, p => p.id == k.perk).text);
                foreach (var other in pickups.ToArray()) if (other.type == Pick.Perk) Remove(other);
                break;
            case Pick.Portal:
                Play(Sound.Portal);
                if (inDeck) { depth++; LoadLevel(); } else LoadDeck();
                return;
            case Pick.CoreHeart:
                state = State.Won; Play(Sound.Portal);
                return;
            default: return;
        }
        Play(Sound.Pickup);
    }

    // drips and flames on anyone who is wet, oiled, bloody or burning
    void UpdateStatusModel(Actor a)
    {
        if (a.burning > 0 && Random.value < .4f) Spark(a.Mid + Random.insideUnitSphere * .4f, Orng, Vector3.up * 1.5f, .3f, .1f);
        var drip = a.wet > 0 ? new Color(.1f, .25f, .8f) : a.oiled > 0 ? new Color(.12f, .06f, .03f) : a.bloody > 0 ? new Color(.4f, .01f, .02f) : Color.clear;
        if (drip.a > 0 && !a.inLiquid && Random.value < .15f) Spark(a.Mid + Random.insideUnitSphere * .35f, drip, Vector3.down * 2, .4f, .07f);
    }

    void Number(Vector3 p, float amount, bool mine) => popups.Add(new Popup { pos = p + Random.insideUnitSphere * .3f, text = Mathf.CeilToInt(amount).ToString(), t = .9f, mine = mine });

    void Flash(Vector3 p, Color c, float range)
    {
        if (!flash) { flash = new GameObject("flash").AddComponent<Light>(); flash.type = LightType.Point; }
        flash.transform.position = p; flash.color = c; flash.range = range; flashLeft = .25f;
    }

    void UpdateEffects(float dt)
    {
        for (int i = particles.Count - 1; i >= 0; i--)
        {
            var p = particles[i];
            p.life -= dt; p.vel.y -= 9 * dt;
            if (p.life <= 0) { p.go.SetActive(false); spare.Push(p.go); particles.RemoveAt(i); continue; }
            p.go.transform.position += p.vel * dt;
        }
        for (int i = popups.Count - 1; i >= 0; i--) { popups[i].t -= dt; popups[i].pos += Vector3.up * dt; if (popups[i].t <= 0) popups.RemoveAt(i); }
        if (flash) { flashLeft = Mathf.Max(0, flashLeft - dt); flash.intensity = flashLeft * 12; }
    }
}
