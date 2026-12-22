using System.Collections.Generic;
using UnityEngine;

public enum State { Playing, Inventory, Paused, Dead, Won, Debug, Matter }

public partial class Game : MonoBehaviour
{
    public State state = State.Playing;
    public World world;
    public Player player;
    public Controls input = new Controls();
    public bool scripted, hudDrawn, quiet;    // scripted: the self-test drives; quiet: no mouse capture
    public int depth, shotsFired;
    public bool inDeck;
    public float runTime;
    public Vector3 aimAt;                       // the cursor, on the world's plane
    int facing = 1;
    public Camera cam;

    readonly List<Enemy> enemies = new List<Enemy>();
    readonly List<Projectile> shots = new List<Projectile>();
    readonly List<Vector3> litTanks = new List<Vector3>();
    readonly List<(Vector3 at, float radius)> blasts = new List<(Vector3, float)>();
    readonly List<(Vector2 at, Color color, float range)> frameLamps = new List<(Vector2, Color, float)>();
    readonly List<Vector4> feet = new List<Vector4>();     // x, y, half width: for contact shadows
    Look look;
    AudioSource music, jet;
    readonly AudioSource[] voices = new AudioSource[20]; int voice;
    float simClock, message_t, jetHold, dread = 9;
    int track;                                   // which music this place wants
    string message = "", deathCause = "";
    System.Random rng;

    class Projectile
    {
        public Shot shot; public Flask splash; public Mat drop; public Vector3 pos, vel; public float life, age;
        public Actor owner; public GameObject go; public HashSet<Actor> hit = new HashSet<Actor>();
    }

    void Start()
    {
        Application.runInBackground = true;
#if UNITY_WEBGL && !UNITY_EDITOR
        Application.targetFrameRate = -1;                      // the browser paces the frames
#else
        Application.targetFrameRate = 60;
#endif
        QualitySettings.vSyncCount = 0;
        LoadFonts();
        cam = new GameObject("Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
        cam.orthographic = true; cam.orthographicSize = 9; cam.nearClipPlane = .1f; cam.farClipPlane = 80;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.renderingPath = RenderingPath.Forward; cam.allowHDR = true; cam.allowMSAA = false;
        look = cam.gameObject.AddComponent<Look>();
        cam.gameObject.AddComponent<Pixels>();
        vfx = gameObject.AddComponent<Vfx>();
        vfx.onFlash = (p, c, range) => Flash(p, c, range);
        // no Unity lights or shadows: the terrain's light map lights everything (Terrain.shader, Thing.shader)
        RenderSettings.fog = false;
        QualitySettings.shadows = ShadowQuality.Disable;

        Sound.Init(); Icons.Prepare();
        for (int i = 0; i < voices.Length; i++) voices[i] = gameObject.AddComponent<AudioSource>();
        Rig.Solid = p => world != null && world.Solid(p);
        music = gameObject.AddComponent<AudioSource>(); music.loop = true; music.volume = .6f;
        jet = gameObject.AddComponent<AudioSource>(); jet.loop = true; jet.clip = Sound.Jet; jet.volume = 0;
        if (!quiet) jet.Play();
        if (quiet) AudioListener.volume = 0;
        NewRun();
    }

    public void NewRun()
    {
        rng = new System.Random(scripted || quiet ? 12345 : System.Environment.TickCount);
        if (player != null && player.model) Destroy(player.model);
        player = new Player();
        var a = new Emitter("Spark Wand", 3, "SPK", "SPK") { castDelay = .12f, recharge = .45f, manaMax = 120, manaRegen = 40 };
        var b = new Emitter("Charge Wand", 1, "FRAG") { castDelay = .05f, recharge = .3f, manaMax = 90, manaRegen = 20 };
        a.mana = a.manaMax; b.mana = b.manaMax;
        player.emitters[0] = a; player.emitters[1] = b;
        player.flasks[0] = new Flask { mat = Mat.Water, amount = 100 };
        for (int i = 0; i < 16; i++) player.bag.Add(null);
        player.model = BuildAstronaut();
        player.rig = player.model.GetComponent<Rig>();
        player.rig.onStep = () => Play(Sound.Step, .45f);
        player.rig.onLand = () => Play(Sound.Land, .7f);
        depth = 0; inDeck = false; runTime = 0; state = State.Playing; deathCause = "";
        Generate(() => { LoadLevel(); Say("A D move   W jump, jet   S crouch   LMB fire   E use   F kick   TAB bag", 14); });
    }

    // Building a level blocks the only main thread for seconds, so the loading screen (Hud) is drawn first and the work runs two frames later.
    System.Action pending; int pendingSince;
    public void Generate(System.Action build)
    {
        if (quiet) build();                          // the harness wants the level at once
        else { pending = build; pendingSince = Time.frameCount; }
    }

    public void Say(string text, float seconds = 4) { message = text; message_t = seconds; }
    // each sound gets its own voice, a little off pitch so repeats don't machine-gun
    public void Play(AudioClip c, float volume = 1, float pan = 0)
    {
        if (quiet || !c) return;
        var v = voices[voice = (voice + 1) % voices.Length];
        v.clip = c; v.volume = volume; v.panStereo = pan; v.pitch = Random.Range(.93f, 1.07f); v.Play();
    }
    void PlayAt(AudioClip c, Vector3 p, float volume = 1)
    {
        var to = p - player.pos;
        float far = to.magnitude;
        Play(c, volume * Mathf.Clamp01(1.2f - far / 30f), far < .5f ? 0 : Vector3.Dot(to / far, cam.transform.right) * .8f);
    }

    void Update()
    {
        if (pending != null)
        {
            if (Time.frameCount > pendingSince + 1) { var build = pending; pending = null; build(); }
            return;
        }
        float dt = Mathf.Min(Time.deltaTime, 1f / 30);
        if (!scripted) ReadInput();
        if (message_t > 0) message_t -= dt;
        // swap the music once its track has been rendered; clips are kept for the next visit
        if (!quiet && Sound.MusicReady(track) && music.clip != Sound.Music(track)) { music.clip = Sound.Music(track); music.Play(); }
        // now and then, something far off. Not in the safe deck.
        if (state == State.Playing && !inDeck && (dread -= dt) <= 0)
        {
            dread = Random.Range(7f, 19f);
            Play(Sound.Unknown[Random.Range(0, Sound.Unknown.Length)], Random.Range(.25f, .6f), Random.Range(-.9f, .9f));
        }
        bool aiming = state == State.Playing && !quiet && !scripted && Application.isFocused;
        Cursor.lockState = aiming ? CursorLockMode.Confined : CursorLockMode.None;
        Cursor.visible = !aiming;
        jet.volume = Mathf.MoveTowards(jet.volume, 0, Time.deltaTime * 3);
        if (state == State.Inventory) { input.move = Vector2.zero; input.jump = input.fire = input.alt = input.fireDown = input.altDown = input.kick = input.interact = input.jumpDown = false; }
        if (state == State.Playing || state == State.Inventory) Tick(dt);
        input.jumpDown = input.fireDown = input.altDown = input.kick = input.interact = false;
        input.select = -1; input.scroll = 0;
    }

    void ReadInput()
    {
        if (Input.GetKeyDown(KeyCode.F1) || state == State.Debug && Input.GetKeyDown(KeyCode.Escape))       // the debug panel, from anywhere
        {
            if (state == State.Debug) state = beforeDebug; else { beforeDebug = state; state = State.Debug; debugLayer = depth; }
            DropHeld(); return;
        }
        if (state == State.Matter)                                                          // the material gun's menu
        {
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1)) state = State.Playing;
            input.move = Vector2.zero; input.jump = input.fire = input.alt = false; return;
        }
        if (Input.GetKeyDown(KeyCode.Escape)) { state = state == State.Playing ? State.Paused : state == State.Paused || state == State.Inventory ? State.Playing : state; DropHeld(); }
        if (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.I)) { state = state == State.Playing ? State.Inventory : state == State.Inventory ? State.Playing : state; DropHeld(); }
        if (Input.GetKeyDown(KeyCode.R) && (state == State.Dead || state == State.Won)) NewRun();
        input.move = new Vector2((Input.GetKey(KeyCode.D) ? 1 : 0) - (Input.GetKey(KeyCode.A) ? 1 : 0), 0);
        input.jump = Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.W);
        input.jumpDown |= Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W);
        input.crouch = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.C)
            || Application.platform != RuntimePlatform.WebGLPlayer && Input.GetKey(KeyCode.LeftControl);      // in a browser Ctrl+W closes the tab
        input.fire = Input.GetMouseButton(0);
        input.fireDown |= Input.GetMouseButtonDown(0);
        input.alt = Input.GetMouseButton(1);
        input.altDown |= Input.GetMouseButtonDown(1);
        input.kick |= Input.GetKeyDown(KeyCode.F);
        input.interact |= Input.GetKeyDown(KeyCode.E);
        for (int i = 0; i < 8; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i)) input.select = i;
        float w = Input.mouseScrollDelta.y;
        if (w != 0) input.scroll = w > 0 ? -1 : 1;
        if (!quiet && state == State.Playing)
        {
            var m = cam.ScreenToWorldPoint(new Vector3(Input.mousePosition.x, Input.mousePosition.y, 20));
            aimAt = new Vector3(m.x, m.y, Plane);
        }
    }

    void Tick(float dt)
    {
        runTime += dt;
        Localize();
        foreach (var t in litTanks.ToArray()) { litTanks.Remove(t); Explode(Loc(t), 2.2f, 40, 10, .5f, null); }
        foreach (var b in blasts.ToArray()) { blasts.Remove(b); Explode(Loc(b.at), b.radius, b.radius * 16, 9, .25f, null, 4e5f); }
        simClock += dt;
        world.SetFocus(World.C(player.pos.x), World.C(player.pos.y), 450);       // the screen is about 190 cells from the player to its corner (World.Prune)
        if (matter != null) { UpdateMatter(dt); simClock = 0; }
        for (int i = 0; simClock >= .033f && i < 2; i++) { world.Step(); simClock -= .033f; }
        if (simClock > .066f) simClock = 0;
        world.Fly(dt);
        foreach (var f in world.Flyers) vfx.Cell(f.pos, World.Info[(int)f.m].color);
        UpdateMod(dt);
        UpdateLab(dt);
        world.Roll(Mathf.Min(dt, 1f / 30));
        UpdateChunks();

        UpdatePlayer(dt);
        if (state == State.Dead) return;
        UpdateEnemies(dt);
        UpdateShots(dt);
        UpdatePickups(dt);
        if (!inDeck && world.wrap && depth < 3 && player.pos.y < GoalH * .75f) { Play(Sound.Portal); LoadDeck(); return; }      // across the goal line
        UpdateEffects(dt);
        PlaceCamera(dt);
    }

    // The world is a cylinder, and the player's x is never folded back: whatever lies more than half a lap from the player is moved to its
    // other image, so every distance, shot and view is measured the short way round. Run once a frame, before anything reads positions.
    float LapShift(float x) => Mathf.Round((player.pos.x - x) / (world.W * World.S)) * world.W * World.S;
    Vector3 Loc(Vector3 p) { if (world.wrap) p.x += LapShift(p.x); return p; }
    void Localize()
    {
        if (!world.wrap) return;
        foreach (var e in enemies) e.pos.x += LapShift(e.pos.x);
        foreach (var k in pickups) k.pos.x += LapShift(k.pos.x);
        foreach (var s in shots) s.pos.x += LapShift(s.pos.x);
        foreach (var p in popups) p.pos.x += LapShift(p.pos.x);
        world.Localize(player.pos.x);
    }

    // pieces of terrain cut loose are drawn as the cells they cover and crush whatever they fall on
    readonly List<(int x, int y, Mat m)> chunkCells = new List<(int, int, Mat)>();
    void UpdateChunks()
    {
        foreach (var k in world.Chunks)
        {
            world.Raster(k, k.angle, chunkCells);
            foreach (var (x, y, m) in chunkCells)
            {
                float shade = .8f + ((x * 73 + y * 151) & 15) / 15f * .3f;
                vfx.Cell(World.Center(x, y, 0), World.Info[(int)m].color * shade);
            }
            if (k.Speed < 3) continue;
            var c = k.Centre; float reach = k.Radius;
            if (!k.struck.Contains(player) && Vector2.Distance(c, player.Mid) < reach + player.half) { k.struck.Add(player); Hurt(player, Mathf.Clamp(k.Speed * 3, 8, 45), "crushed"); }
            foreach (var e in enemies.ToArray())                // Hurt can kill, and a kill takes the enemy off the list
                if (!e.dead && !k.struck.Contains(e) && Vector2.Distance(c, e.Mid) < reach + e.half) { k.struck.Add(e); Hurt(e, Mathf.Clamp(k.Speed * 6, 15, 90), "crushed"); }
        }
    }

    // ---------- player ----------
    Vector3 Forward => player.right * facing;
    Vector3 Chest => player.pos + player.up * (player.rig.crouch > .5f ? .9f : 1.2f);
    public Vector3 AimDir => ((Vector2)(aimAt - Chest)).sqrMagnitude > .01f ? (Vector3)((Vector2)(aimAt - Chest)).normalized : Forward;

    void UpdatePlayer(float dt)
    {
        var p = player;
        foreach (var e in p.emitters) e?.Tick(dt);
        Environment(p, dt);
        if (state == State.Dead) return;

        float across = Vector3.Dot(aimAt - p.pos, p.right);
        if (Mathf.Abs(across) > .15f) facing = across > 0 ? 1 : -1;
        var wish = new Vector3(Mathf.Clamp(input.move.x, -1, 1), 0, 0);
        float speed = Player.RunSpeed * (input.crouch && p.onGround ? .45f : 1) * (p.inLiquid ? .7f : 1) * StatusSpeed(p);
        float accel = p.onGround ? Player.AccelGround : Player.AccelAir;
        float k = 1 - Mathf.Pow(1 - accel, dt * 60);
        p.vel.x += (wish.x * speed - p.vel.x) * k;
        p.vel.z = 0;

        float buoy = p.inLiquid ? (input.crouch ? .7f : input.jump ? .9f : 1.2f) : 0;      // Noita's: idle floats, down dives
        p.vel.y -= Player.Gravity * gravScale * (1 - buoy) * dt;
        if (p.inLiquid) { float drag = Mathf.Pow(.95f, dt * 60); p.vel *= drag; p.vel.x *= Mathf.Pow(.9f, dt * 60); }
        if (input.jumpDown && p.onGround) p.vel.y = Player.JumpSpeed;
        jetHold = input.jump ? jetHold + dt : 0;
        if (input.jump && p.flight > 0 && (jetHold > .12f || !p.onGround))
        {
            p.vel.y = Mathf.MoveTowards(p.vel.y, Player.FlyUp, (Player.Gravity + 40) * dt);
            if (!infiniteJet && !inLab) p.flight = Mathf.Max(0, p.flight - dt);
            jet.volume = quiet ? 0 : Mathf.MoveTowards(jet.volume, .55f, dt * 9);
            if (Random.value < .7f) Spark(p.pos + p.up * .9f - Forward * .35f, new Color(1f, .6f, .2f), -p.up * 5 + Random.insideUnitSphere, .25f, .09f);
        }
        if (input.crouch && !p.onGround) p.vel.y -= 20 * dt;
        p.vel.y = Mathf.Max(p.vel.y, -Player.MaxFall);
        bool landed = !p.onGround; float fell = -p.vel.y;
        p.Move(world, dt);
        if (landed && p.onGround && fell > 13) { world.Carve(p.pos - p.up * .2f, .9f, 8, 0, true, 1e5f); PlayAt(Sound.Hit, p.pos); }      // a hard landing cracks brittle ground
        if (world.wrap) Ceiling(p);
        else p.pos = new Vector3(Mathf.Clamp(p.pos.x, .8f, world.W * World.S - .8f), Mathf.Min(p.pos.y, world.H * World.S), Plane);
        p.airTime = p.onGround ? 0 : p.airTime + dt;
        if (p.onGround) p.flight = Mathf.Min(p.flightMax, p.flight + Player.RechargeGround * dt);
        else if (!input.jump && p.airTime > Player.RechargeAirDelay) p.flight = Mathf.Min(p.flightMax, p.flight + Player.RechargeAir * dt);
        if (!world.wrap && p.pos.y < -5) Hurt(p, 9999, "lost to the void");

        // item switching
        int held_ = p.selected;
        if (input.select >= 0 && Item(input.select)) p.selected = input.select;
        if (input.scroll != 0)
            for (int n = 1; n <= 8; n++) { int s = ((p.selected + input.scroll * n) % 8 + 8) % 8; if (Item(s)) { p.selected = s; break; } }

        if (p.selected != held_) Play(Sound.Select, .6f);
        p.rig.grounded = p.onGround;
        p.rig.crouch = Mathf.MoveTowards(p.rig.crouch, input.crouch && p.onGround ? 1 : 0, dt * 7);
        if (p.selected < 4) UseEmitter(p.emitters[p.selected]);
        else UseFlask(p.flasks[p.selected - 4], dt);
        if (input.kick) { if (matter != null) RoomBlast(); else Kick(); }
        UpdateStatusModel(p);
    }

    bool Item(int i) => i < 4 ? player.emitters[i] != null : player.flasks[i - 4] != null;

    Vector3 Muzzle => Chest + AimDir * .75f;

    void UseEmitter(Emitter e)
    {
        if (e == null || !input.fire) return;
        var cast = e.Cast(player.perks.Contains("infinite"));
        if (cast == null) return;
        var from = Muzzle;
        if (world.Solid(from)) from = Chest;
        var dir = AimDir;
        foreach (var s in cast) Fire(s, from, dir, player);
        shotsFired++;
        player.rig.Shoot();
        Play(Sound.Cast(cast[0].spell), .75f);
    }

    void UseFlask(Flask f, float dt)
    {
        if (f == null) return;
        if (f.gun) { if (input.altDown) state = State.Matter; else if (input.fire) { if (matter != null) Pump(f.mat); else Spray(f.mat); } return; }
        // holding a flask in liquid scoops it up
        var scoop = player.pos + player.up * .3f; int x = World.C(scoop.x), y = World.C(scoop.y);
        var m = world.Get(x, y, 0);
        if (World.Info[(int)m].kind == Kind.Liquid && f.amount < 100 && (f.amount <= 0 || f.mat == m) && !input.fire)
        {
            f.mat = m;
            for (int X = x - 4; X < x + 4; X++)
                for (int Y = y - 4; Y < y + 4; Y++)
                    if (world.Get(X, Y, 0) == m) { f.amount = Mathf.Min(100, f.amount + .25f); world.Set(X, Y, 0, Mat.Air); }
            return;
        }
        if (input.altDown)
        {
            var go = Shard(Paint(World.Info[(int)f.mat].color, .5f, .2f, .9f));
            go.layer = Pixels.Layer;
            go.transform.localScale = Vector3.one * .34f;
            shots.Add(new Projectile { splash = new Flask { mat = f.mat, amount = f.amount }, pos = Muzzle, vel = AimDir * 14 + player.up * 3, life = 4, owner = player, go = go });
            player.flasks[player.selected - 4] = null;
            player.selected = 0;
            player.rig.Toss();
            Play(Sound.Throw);
        }
        else if (input.fire && f.amount > 0)
        {
            f.amount = Mathf.Max(0, f.amount - dt * 40);
            Spray(f.mat);
        }
    }

    void Spray(Mat m)
    {
        var vel = AimDir * 9 + player.up * 1.5f + Random.insideUnitSphere * 1.2f;
        var go = Shard(Glow(World.Info[(int)m].color));
        go.transform.localScale = Vector3.one * .16f;
        shots.Add(new Projectile { drop = m, pos = Muzzle, vel = vel, life = 3, owner = player, go = go });
    }

    void Kick()
    {
        Play(Sound.Kick);
        player.rig.Kick();
        var p = player.Mid + Forward * .9f;
        foreach (var e in enemies.ToArray())
            if (Vector3.Distance(e.Mid, p) < .9f + e.type.size) { e.Push(Forward * 9 + player.up * 4); Hurt(e, 3, "kicked"); }
        world.Carve(p, .45f, 1, 0, false, 1e5f);
        vfx.Play("kick", p, Forward, Color.white);
    }

    // liquids, fire and gas touching a body: sampled here, what they do to it is in the tables of Status.cs
    void Environment(Actor a, float dt)
    {
        var enemy = a as Enemy;
        bool fireProof = enemy != null ? enemy.type.fireProof : player.perks.Contains("fireproof");
        bool acidProof = enemy != null ? enemy.type.acidProof : player.perks.Contains("acidproof");
        ulong seen = 0;                                                       // seen: a bit per material around the body
        for (float h = .15f; h < a.height; h += .45f)
        {
            var q = a.pos + a.up * h;
            for (int i = -1; i <= 1; i++) seen |= 1UL << (int)world.At(q + a.right * (i * a.half));
        }
        // as in Noita one point decides swimming, above the middle: a body floats with that much of it under, not on top
        a.inLiquid = World.Info[(int)world.At(a.pos + a.up * (a.height * .55f))].kind == Kind.Liquid;
        a.headUnder = World.Info[(int)world.At(a.Head)].kind == Kind.Liquid;
        float dmg = Soak(a, seen, fireProof, acidProof, dt, out string cause);
        if (a.burning > 0 && Random.value < 8 * dt) { Spark(a.Mid + Random.insideUnitSphere * .5f, new Color(1f, .5f, .1f), a.up * 2, .4f, .12f); if (a.oiled > 0) world.Put(a.pos, Mat.Fire); }
        if (world.HasRad) { int hot = world.Near(a.Mid, Mat.RadOre, 20, 4); if (hot > 0) { dmg += Mathf.Min(6, hot * .5f) * dt; cause = "irradiated"; } }
        if (enemy == null)
        {
            a.air = a.headUnder ? a.air - dt : Mathf.Min(5, a.air + dt * 5);
            if (a.air <= 0) { a.air = 0; dmg += 5 * dt; cause = "suffocated"; }
        }
        if (dmg > 0) Hurt(a, dmg, cause, false);
    }

    // ---------- damage ----------
    public void Hurt(Actor a, float amount, string cause, bool hit = true)
    {
        if (a.dead || amount <= 0 || a == player && (godMode || inLab)) return;
        if (hit && a != player && player.bloody > 0 && Random.value < .15f) amount *= 5;
        a.hp -= amount;
        if (hit)
        {
            Number(a.Head, amount, a == player);
            if (a.rig) a.rig.Flinch();
            for (int i = 0; i < 4; i++) Spark(a.Mid, new Color(.7f, .05f, .05f), Random.insideUnitSphere * 3 + a.up, .5f, .1f);
            if (amount >= 8) for (int i = 0; i < 30; i++) world.Put(a.Mid + Random.insideUnitSphere * .5f, Mat.Blood);
            PlayAt(a == player ? Sound.Hurt : Sound.Hit, a.pos);
        }
        else if (a == player && Time.time > a.sinceHurtSound) { a.sinceHurtSound = Time.time + .6f; Play(Sound.Hurt, .5f); }
        if (a.hp > 0) return;
        a.hp = 0;
        if (a == player)
        {
            if (player.perks.Remove("spare")) { player.hp = player.maxHp * .5f; player.burning = 0; Say("The spare life burns out. You are still here."); return; }
            a.dead = true; state = State.Dead; deathCause = cause; Play(Sound.Death);
            Destroy(player.rig); player.model.AddComponent<Corpse>().vel = player.ToWorld(player.vel) * .3f + player.up * 2;
        }
        else Kill((Enemy)a);
    }

    void Kill(Enemy e)
    {
        e.dead = true; enemies.Remove(e);
        Destroy(e.rig);                                        // it stops animating and goes limp
        e.model.transform.SetParent(levelRoot);
        e.model.AddComponent<Corpse>().vel = e.ToWorld(e.vel) * .4f + e.up * 2.5f;
        PlayAt(Sound.Die, e.pos);
        player.kills++;
        int value = Mathf.Max(5, Mathf.RoundToInt(e.type.hp * .6f));
        DropGold(e.Mid, value);
        for (int i = 0; i < 150; i++) world.Put(e.Mid + Random.insideUnitSphere * e.type.size * 1.4f, Mat.Blood);
        vfx.Play("death", e.Mid, e.up, e.type.color, Mathf.Max(1, e.type.size * 2));
        if (player.perks.Contains("vampire") && Vector3.Distance(e.pos, player.pos) < 5) player.hp = Mathf.Min(player.maxHp, player.hp + 6);
        if (e.type.explodes) Explode(e.Mid, 2f, 30, 10, .3f, null, 1e6f);
        if (e.type == EnemyType.Warden) OpenCore();
    }

    public void Explode(Vector3 p, float radius, float damage, int power, float fire, Actor owner, float energy = 4e6f)
    {
        world.Throw(p, radius * 1.8f, 5 + radius * 3);         // loose sand and liquid around the blast is flung out first
        int ore = world.Carve(p, radius, power, fire, false, energy);
        if (ore > 0) DropGold(p, ore * 5);
        var all =new List<Actor>(enemies.ToArray()) { player };
        foreach (var a in all)
        {
            var d = a.Mid - p; float dist = Mathf.Max(0, d.magnitude - (a is Enemy en ? en.type.size : .4f));
            if (dist > radius) continue;
            float f = 1 - .5f * dist / radius;
            a.Push((d.normalized + a.up * .4f) * radius * 3 * f);
            if (a == player && player.perks.Contains("blastproof")) continue;
            Hurt(a, damage * f, "blown up");
        }
        vfx.Play("explosion", p, Vector3.up, Color.white, radius / 2);
        PlayAt(Sound.Boom, p);
    }

    // ---------- projectiles ----------
    void Fire(Shot s, Vector3 from, Vector3 dir, Actor owner)
    {
        if (s.spread > 0) dir = Quaternion.Euler(0, 0, Random.Range(-s.spread, s.spread)) * dir;
        var go = Shard(Glow(s.spell.color));
        float size = s.spell.size;
        go.transform.position = from; go.transform.rotation = Quaternion.LookRotation(dir);
        go.transform.localScale = new Vector3(size * 1.3f, size * 1.3f, size * (s.speed > 30 ? 7 : 2.5f));
        var trail = go.AddComponent<TrailRenderer>();
        trail.sharedMaterial = Glow(s.spell.color); trail.time = .12f; trail.minVertexDistance = .1f;
        trail.startWidth = size; trail.endWidth = 0; trail.endColor = new Color(1, 1, 1, 0);
        go.layer = Pixels.FxLayer;                                   // shot and trail drawn as pixel light
        vfx.Play("muzzle", from, dir, s.spell.color);
        shots.Add(new Projectile { shot = s, pos = from, vel = dir * s.speed, life = s.life, owner = owner, go = go });
    }

    void UpdateShots(float dt)
    {
        for (int i = shots.Count - 1; i >= 0; i--)
        {
            var p = shots[i];
            if (!Advance(p, dt)) continue;
            Destroy(p.go);
            shots.Remove(p);
        }
    }

    bool Advance(Projectile p, float dt)
    {
        p.life -= dt; p.age += dt;
        var s = p.shot;
        p.vel -= Vector3.up * (s != null ? s.spell.gravity : 16) * dt;
        if (s != null && (s.fx & Fx.Homing) != 0)
        {
            Actor best = null; float bd = 100;
            if (p.owner == player) { foreach (var e in enemies) { float d = (e.Mid - p.pos).sqrMagnitude; if (d < bd) { bd = d; best = e; } } }
            else if ((player.Mid - p.pos).sqrMagnitude < bd) best = player;
            if (best != null) p.vel = Vector3.RotateTowards(p.vel, (best.Mid - p.pos).normalized * p.vel.magnitude, 5 * dt, 0);
        }
        var move = p.vel * dt;
        move.z = 0; p.vel.z = 0;
        int n = Mathf.Max(1, Mathf.CeilToInt(move.magnitude / .06f));
        move /= n;
        for (int i = 0; i < n; i++)
        {
            var prev = p.pos; p.pos += move;
            var m = world.At(p.pos);
            if (s != null)
            {
                if (HitActors(p)) return true;
                if ((s.fx & Fx.Fire) != 0) { world.Ignite(World.C(p.pos.x), World.C(p.pos.y), World.C(p.pos.z)); if (Random.value < .35f) world.Put(p.pos, Mat.Plasma); }
                if ((s.fx & Fx.Void) != 0) world.Carve(p.pos, s.radius, s.power, 0, false, s.energy);
                else if ((s.fx & Fx.Drill) != 0) { int ore = world.Carve(p.pos, s.radius, s.power, 0, false, s.energy); if (ore > 0) DropGold(p.pos, ore * 5); }
                if ((s.fx & Fx.Electric) != 0 && World.Conductive(m)) { Shock(p.pos, s.damage, p.owner); return true; }
            }
            if (world.Solid(p.pos))
            {
                if (s != null && (s.fx & Fx.Void) != 0) continue;
                if (s != null && (s.fx & Fx.Drill) != 0) { p.life = 0; break; }
                if (s != null && s.bounces > 0)
                {
                    // flip whichever axes carried it into the wall
                    var v = p.vel;
                    if (world.Solid(new Vector3(p.pos.x, prev.y, prev.z))) v.x = -v.x;
                    if (world.Solid(new Vector3(prev.x, p.pos.y, prev.z))) v.y = -v.y;
                    if (world.Solid(new Vector3(prev.x, prev.y, p.pos.z))) v.z = -v.z;
                    if (v == p.vel) v = -v;
                    p.vel = v * (s.spell.gravity > 0 ? .7f : 1); p.pos = prev; s.bounces--;
                    break;
                }
                p.pos = prev;
                Impact(p);
                return true;
            }
        }
        p.go.transform.position = p.pos;
        if (s != null && p.vel.sqrMagnitude > 1) p.go.transform.rotation = Quaternion.LookRotation(p.vel);
        if (s != null && Random.value < .5f) Spark(p.pos, s.spell.color, Random.insideUnitSphere * .5f, .2f, .06f);
        if (p.life > 0) return false;
        if (s != null && s.radius >= 1.5f) Impact(p);
        return true;
    }

    bool HitActors(Projectile p)
    {
        var s = p.shot;
        if (p.owner != player && !p.hit.Contains(player) && Touches(player, p.pos, .15f)) return Strike(p, player);
        if (p.owner == player && p.age > .35f && s.bounces < s.spell.bounces && Touches(player, p.pos, .1f)) return Strike(p, player);
        foreach (var e in enemies)
        {
            if (e == p.owner || p.hit.Contains(e) || !Touches(e, p.pos, .15f)) continue;
            if (p.owner is Enemy o && o.type == e.type) continue;    // creatures of one kind spare each other
            return Strike(p, e);
        }
        return false;
    }
    static bool Touches(Actor a, Vector3 p, float pad)
    {
        float r = (a is Enemy e ? e.type.size : a.half) + pad;
        var l = a.Local(p - a.pos);
        return l.y > -pad && l.y < a.height + pad && new Vector2(l.x, p.z - a.pos.z).sqrMagnitude < r * r;
    }

    bool Strike(Projectile p, Actor a)
    {
        p.hit.Add(a);
        var s = p.shot;
        if ((s.fx & Fx.Void) != 0) { Hurt(a, s.damage, "swallowed"); return false; }
        if (s.radius < 1.5f) { a.Push(p.vel.normalized * 1.5f); Hurt(a, s.damage, "shot"); vfx.Play("hurt", p.pos, -p.vel, a is Enemy en ? en.type.color : new Color(.8f, .1f, .1f)); }
        Impact(p);
        return true;
    }

    // current follows whatever conducts from where it struck: it hurts everyone touching that water or metal and lights gas beside it
    void Shock(Vector3 p, float damage, Actor owner)
    {
        var wired = world.Conduct(p, 700);
        world.SparkAt(p);
        if (wired.Count == 0) return;
        world.Arc(wired);
        var all = new List<Actor>(enemies.ToArray()) { player };
        foreach (var a in all)
        {
            bool touching = false;
            for (float h = -.08f; h < a.height && !touching; h += .5f)
                foreach (float dx in new[] { 0, -a.half, a.half })
                    if (world.Wired(wired, a.pos + a.right * dx + a.up * h)) { touching = true; break; }
            if (touching) Hurt(a, damage * StatusShock(a), "electrocuted");
        }
        int shown = 0;
        foreach (int i in wired)
        {
            if (shown++ % 12 != 0) continue;
            vfx.Play("shock", Loc(World.Center(i % world.W, i / world.W, 0)), Vector3.up, Color.white);
        }
        Flash(p, new Color(.5f, .7f, 1f), 10);
    }

    void Impact(Projectile p)
    {
        var at = p.pos;
        if (p.splash != null) { Splash(at, p.splash.mat, Mathf.CeilToInt(p.splash.amount * .6f)); return; }
        if (p.shot == null) { for (int i = 0; i < 14; i++) world.Put(at + Random.insideUnitSphere * .3f, p.drop); return; }
        var s = p.shot;
        if ((s.fx & Fx.Electric) != 0)      // an arc into metal runs along it
        {
            var q = at + (p.vel.sqrMagnitude > 0 ? p.vel.normalized : Vector3.zero) * World.S * 1.5f;
            if (World.Conductive(world.At(q))) Shock(q, s.damage, p.owner); else world.SparkAt(at);
        }
        if ((s.fx & Fx.Teleport) != 0 && p.owner == player)
        {
            var back = -p.vel.normalized;
            for (float d = 0; d < 3; d += .25f)
                if (!player.Collides(world, at + back * d - player.up * .5f)) { player.pos = at + back * d - player.up * .5f; player.vel = Vector3.zero; Play(Sound.Portal, .5f); break; }
        }
        float fire = (s.fx & Fx.Fire) != 0 ? .35f : s.radius >= 1.5f ? .12f : 0;
        if (s.radius >= 1.5f && (s.fx & Fx.Void) == 0) Explode(at, s.radius, s.damage, s.power, fire, p.owner, s.energy);
        else if (s.radius > 0 && (s.fx & Fx.Void) == 0)
        {
            int ore = world.Carve(at + p.vel.normalized * .25f, Mathf.Min(s.radius, .7f), s.power, fire, false, s.energy);
            if (ore > 0) DropGold(at, ore * 5);
            vfx.Play("hit", at, -p.vel, s.spell.color);
            PlayAt(Sound.Hit, at);
        }
        if ((s.fx & Fx.Water) != 0) Splash(at, Mat.Water, 24);
        if ((s.fx & Fx.Oil) != 0) Splash(at, Mat.Hydrazine, 24);
        if ((s.fx & Fx.Cryo) != 0) Splash(at, Mat.Cryo, 20);
        if ((s.fx & Fx.Thermite) != 0) Splash(at, Mat.Thermite, 22);
        if ((s.fx & Fx.Lift) != 0) Splash(at, Mat.Lift, 16);
        if ((s.fx & Fx.Oxy) != 0) Splash(at, Mat.Oxygen, 10);
        if ((s.fx & Fx.Hydro) != 0) Splash(at, Mat.Hydrogen, 10);
        if ((s.fx & Fx.Fire) != 0) Splash(at, Mat.Plasma, 5);
        if ((s.fx & Fx.Acid) != 0) Splash(at, Mat.Acid, 14);
        if (s.payload != null)
        {
            var dir = p.vel.sqrMagnitude > 0 ? p.vel.normalized : Vector3.up;
            foreach (var q in s.payload) Fire(q, at - dir * .3f, dir, p.owner);
        }
    }

    void Splash(Vector3 at, Mat m, int count)
    {
        for (int i = 0; i < count * 14; i++) world.Put(at + Random.insideUnitSphere * 1.2f, m);
        PlayAt(Sound.Splash, at);
    }

    // ---------- enemies ----------
    bool Sees(Vector3 a, Vector3 b)
    {
        var d = b - a; int n = Mathf.CeilToInt(d.magnitude / .3f);
        for (int i = 1; i < n; i++) if (world.Solid(a + d * (i / (float)n))) return false;
        return true;
    }

    void UpdateEnemies(float dt)
    {
        foreach (var e in enemies.ToArray())
        {
            if (e.dead) continue;
            float dist = (player.Mid - e.Mid).magnitude;
            if (dist > 26) continue;
            var to = e.Local(player.Mid - e.Mid);              // the creature thinks in its own frame: x along the ground, y up
            Environment(e, dt);
            if (e.dead) continue;
            var t = e.type;
            e.think -= dt; e.cooldown -= dt;
            if (e.think <= 0)
            {
                e.think = .4f;
                if (!e.alert && dist < (t == EnemyType.Warden ? 24 : wakeRange) && Sees(e.Head, player.Head)) { e.alert = true; PlayAt(Sound.Alert, e.pos); }
                else if (dist > 22) e.alert = false;
                e.wander -= .4f;
                if (e.wander <= 0) { e.wander = Random.Range(1f, 4f); e.wanderDir = Random.value < .4f ? Vector3.zero : Random.onUnitSphere; }
            }
            Vector3 wish = e.wanderDir * .35f;
            if (e.alert && !e.frozen)
            {
                bool ranged = t.shot != null;
                var goal = to;
                if (t.flies && ranged) goal += Vector3.up * 2;
                var flat = new Vector3(to.x, 0, to.z);
                e.yaw = Facing(t, to.x);
                wish = goal.normalized;
                if (ranged && dist < 5) wish = -flat.normalized;
                else if (ranged && dist < 11 && Sees(e.Head, player.Mid)) wish *= .15f;
                if (e.cooldown <= 0 && ranged && dist > 1.5f && dist < (t == EnemyType.Warden ? 24 : 13) && Sees(e.Head, player.Mid))
                {
                    e.cooldown = t.interval;
                    var spell = Spells.Get(t.shot);
                    var aim = player.Mid + e.up * (spell.gravity * dist * dist / (2 * t.shotSpeed * t.shotSpeed)) - e.Head;
                    int volley = t == EnemyType.Warden ? (e.hp < e.maxHp * .5f ? 7 : 3) : 1;
                    for (int i = 0; i < volley; i++)
                        Fire(new Shot { spell = spell, damage = t.shotDamage, speed = t.shotSpeed, life = 2.5f, radius = spell.radius, spread = 3, fx = spell.fx & ~Fx.Trigger, power = 8, energy = 1e5f, bounces = spell.bounces > 0 ? 1 : 0 },
                             e.Head + aim.normalized * (t.size + .3f), Quaternion.Euler(0, 0, (i - volley / 2) * 9) * aim.normalized, e);
                    e.rig.Shoot();
                    PlayAt(Sound.EnemyShot, e.pos);
                }
                if (e.cooldown <= 0 && dist < t.size + 1f)
                {
                    e.cooldown = .9f;
                    e.rig.Attack();
                    PlayAt(Sound.Bite, e.pos);
                    Hurt(player, t.melee * Random.Range(.8f, 1.2f), "mauled by a " + t.name);
                    player.Push(e.ToWorld(flat.normalized * 5 + Vector3.up * 3));
                    if (t.explodes) Hurt(e, e.hp, "burst");
                    if (e.dead) continue;
                }
                if (state == State.Dead) return;
            }
            if (e.frozen) wish = Vector3.zero;
            wish.z = 0;
            if (!e.alert && Mathf.Abs(wish.x) > .05f) e.yaw = Facing(t, wish.x);
            float spd = t.speed * StatusSpeed(e);
            if (t.flies) e.vel = Vector3.MoveTowards(e.vel, wish * spd, 14 * dt);
            else
            {
                e.vel.x = Mathf.MoveTowards(e.vel.x, wish.x * spd, 25 * dt);
                e.vel.z = Mathf.MoveTowards(e.vel.z, wish.z * spd, 25 * dt);
                e.vel.y = Mathf.Max(e.vel.y - Player.Gravity * gravScale * (e.inLiquid ? .1f : 1) * dt, -Player.MaxFall);
                if (e.onGround && e.blocked && e.alert) e.vel.y = 9;
            }
            e.blocked = false;
            e.Move(world, dt);
            if (world.wrap) Ceiling(e);
            e.pos.z = Plane; e.vel.z = 0;
            e.model.transform.position = e.pos;
            var body = e.model.transform;
            body.rotation = Quaternion.Slerp(body.rotation, Quaternion.Euler(0, e.yaw, 0), 1 - Mathf.Exp(-10 * dt));
            var gaze = e.Local(player.Mid - e.Mid);
            e.rig.grounded = t.flies || e.onGround;
            e.rig.aim = e.alert ? Mathf.Clamp(-Mathf.Atan2(gaze.y, new Vector2(gaze.x, gaze.z).magnitude) * Mathf.Rad2Deg, -55, 55) : 0;
            e.rig.charge = e.alert && !e.frozen && t.shot != null ? Mathf.Clamp01(1 - e.cooldown / .45f) : 0;      // the tell before a shot
            UpdateStatusModel(e);
        }
    }

    // models stand in three-quarter view so their faces and depth still read; the Warden faces out
    static float Facing(EnemyType t, float x) => t == EnemyType.Warden ? 180 : (x < 0 ? -1 : 1) * (t == EnemyType.Popper || t == EnemyType.Drifter ? 140 : 120);

    void PlaceCamera(float dt)
    {
        float halfH = cam.orthographicSize, halfW = halfH * cam.aspect;
        var lean = Vector2.ClampMagnitude(aimAt - Chest, 8) * .18f;          // look a little toward the cursor
        float Inside(float v, float half, float size) => size > half * 2 ? Mathf.Clamp(v, half, size - half) : size / 2;
        float x = world.wrap ? player.pos.x + lean.x : Inside(player.pos.x + lean.x, halfW, world.W * World.S);      // round the cylinder there is no edge to stop at
        float y = Inside(player.pos.y + 1 + lean.y, halfH, world.H * World.S);
        float px = halfH * 2 / Screen.height;                                 // whole screen pixels, so cells don't crawl
        cam.transform.SetPositionAndRotation(new Vector3(Mathf.Round(x / px) * px, Mathf.Round(y / px) * px, Plane - 20), Quaternion.identity);

        var aim = player.Local(aimAt - Chest);
        player.model.transform.position = player.pos;
        player.rig.aim = Mathf.Clamp(-Mathf.Atan2(aim.y, Mathf.Abs(aim.x)) * Mathf.Rad2Deg, -75, 75);
        player.model.transform.rotation = Quaternion.Slerp(player.model.transform.rotation, Quaternion.Euler(0, facing * 120, 0), 1 - Mathf.Exp(-14 * dt));

        frameLamps.Clear();
        foreach (var l in lamps) frameLamps.Add((world.wrap ? Near(new Vector2(x, y), l.at) : l.at, l.color, l.range));      // each lamp at its image nearest the view
        frameLamps.Add((player.Mid, new Color(.55f, .58f, .62f), 11));      // the suit light is the one thing you trust
        if (flashLeft > 0) frameLamps.Add((flash.at, flash.color * Mathf.Min(1.5f, flashLeft * 6), flash.range));
        feet.Clear(); feet.Add(new Vector4(player.pos.x, player.pos.y, .45f));
        foreach (var e in enemies) if (Mathf.Abs(e.pos.x - x) < halfW + 1 && Mathf.Abs(e.pos.y - y) < halfH + 1) feet.Add(new Vector4(e.pos.x, e.pos.y, e.type.size));
        world.Paint(cam.transform.position, halfW, halfH, style, frameLamps, feet, Time.time, Plane + 4);
    }

    // the invisible lid a little above the highest hill: the whole surface is open to walk, nothing leaves into space
    void Ceiling(Actor a)
    {
        if (a.pos.y > ceilingY) { a.pos.y = ceilingY; a.vel.y = Mathf.Min(a.vel.y, 0); }
        a.pos.z = Plane;
    }
}

public partial class Game
{
    void Awake()
    {
        var args = System.Environment.GetCommandLineArgs();             // --scale 0.5: a smaller planetoid, for quick tests
        int at = System.Array.IndexOf(args, "--scale");
        if (at >= 0 && at + 1 < args.Length && float.TryParse(args[at + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float s)) Scale = Mathf.Clamp(s, .2f, 2);
        if (!Harness.Wanted) return;
        quiet = true;
        scripted = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "--self-test") >= 0;
        gameObject.AddComponent<Harness>();
    }

    // self-test helpers: a motionless creature straight ahead, and aiming at a point
    public Enemy TestTarget(float ahead)
    {
        foreach (var other in enemies.ToArray()) if (Vector3.Distance(other.pos, player.pos) < 16) { enemies.Remove(other); Destroy(other.model); }
        scenery.RemoveAll(s => Vector2.Distance(s.a, player.pos) < 30);          // beacons and cables near the lane would be named instead of the floor
        facing = 1;                                         // a flat, clear lane, so the check measures the casting
        int px = World.C(player.pos.x), py = World.C(player.pos.y + .05f);
        for (int x = px - 20; x <= px + (int)(ahead / World.S) + 20; x++)
            for (int y = py - 4; y <= py + 40; y++) world.Set(x, y, 0, y < py ? Mat.Metal : Mat.Air);
        var e = Spawn(EnemyType.Scav, player.pos + Vector3.right * ahead, 1);
        e.frozen = true;
        return e;
    }

    public void AimAt(Vector3 point) => aimAt = new Vector3(point.x, point.y, Plane);
}
