using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;

// The --screenshot and --self-test options.
public class Harness : MonoBehaviour
{
    static string Arg(string name)
    {
        var a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, name);
        return i >= 0 && i + 1 < a.Length ? Path.GetFullPath(a[i + 1]) : null;
    }

#if UNITY_STANDALONE_WIN
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int height, uint flags);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, uint cmd);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern int GetWindowTextLength(IntPtr h);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
#endif

    // hand focus back and sit behind every other window
    static void StepAside()
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        var me = System.Diagnostics.Process.GetCurrentProcess();
        var h = me.MainWindowHandle;
        if (h == IntPtr.Zero) return;
        var front = GetForegroundWindow();
        GetWindowThreadProcessId(front, out uint pid);
        if (pid == me.Id)
            for (var next = GetWindow(front, 2); next != IntPtr.Zero; next = GetWindow(next, 2))
                if (IsWindowVisible(next) && GetWindowTextLength(next) > 0) { SetForegroundWindow(next); break; }
        SetWindowPos(h, new IntPtr(1), 0, 0, 0, 0, 0x13);
#endif
    }

    public static bool Wanted => Arg("--screenshot") != null || Arg("--self-test") != null;

    Game game;

    IEnumerator Start()
    {
        game = GetComponent<Game>();
        Application.runInBackground = true;
        StepAside();
        string shot = Arg("--screenshot"), test = Arg("--self-test");
        if (test != null) yield return SelfTest(test);
        else
        {
            for (int i = 0; i < 120; i++) { if (i == 5 || i == 60) StepAside(); yield return null; }
            yield return new WaitForEndOfFrame();
            Directory.CreateDirectory(Path.GetDirectoryName(shot));
            if (File.Exists(shot)) File.Delete(shot);
            ScreenCapture.CaptureScreenshot(shot);
            for (int i = 0; i < 300 && !File.Exists(shot); i++) yield return null;
            yield return new WaitForSecondsRealtime(.5f);
        }
        Application.Quit();
    }

    [Serializable] class Step { public string step; public bool passed; public string detail; }
    [Serializable] class Report { public int version = 1; public List<Step> steps = new List<Step>(); }

    IEnumerator Seconds(float s) { for (float t = 0; t < s; t += Mathf.Min(Time.deltaTime, 1f / 30)) yield return null; }

    IEnumerator SelfTest(string path)
    {
        var report = new Report();
        void Add(string step, bool ok, string detail) => report.steps.Add(new Step { step = step, passed = ok, detail = detail });
        var input = game.input;
        for (int i = 0; i < 20; i++) yield return null;
        StepAside();
        yield return Seconds(.6f);
        var p = game.player;
        p.hp = p.maxHp = 100000;                       // the checks measure actions, not survival

        var from = p.pos;
        input.move = new Vector2(1, 0);
        var thigh = p.rig.legs[0].upper;
        var standing = thigh.localRotation;
        float swung = 0;
        for (float t = 0; t < .6f; t += Mathf.Min(Time.deltaTime, 1f / 30)) { swung = Mathf.Max(swung, Quaternion.Angle(standing, thigh.localRotation)); yield return null; }
        input.move = Vector2.zero;
        float walked = Vector2.Distance(new Vector2(from.x, from.z), new Vector2(p.pos.x, p.pos.z));
        Add("move", walked > 1.5f, "walked " + walked.ToString("0.0") + " m");

        Add("animate", swung > 15, "the runner's thigh swung " + swung.ToString("0") + " degrees while walking");

        yield return Seconds(.5f);
        float y = p.pos.y, peak = y;
        input.jump = input.jumpDown = true;
        for (float t = 0; t < .8f; t += Mathf.Min(Time.deltaTime, 1f / 30)) { peak = Mathf.Max(peak, p.pos.y); yield return null; }
        input.jump = false;
        float fuel = p.flight;
        Add("jet", peak - y > 1.5f && fuel < p.flightMax, "flew " + (peak - y).ToString("0.0") + " m up, fuel " + fuel.ToString("0.0") + " s of " + p.flightMax);
        yield return Seconds(1.5f);

        var target = game.TestTarget(6);
        float hp = target.hp;
        int before = game.shotsFired;
        for (float t = 0; t < 1.5f && !target.dead; t += Mathf.Min(Time.deltaTime, 1f / 30))
        {
            game.AimAt(target.Mid);
            input.fire = true;
            yield return null;
        }
        input.fire = false;
        float hurt = hp - Mathf.Max(0, target.hp);
        Add("act", game.shotsFired > before && hurt > 0, "cast " + (game.shotsFired - before) + " times, dealt " + hurt.ToString("0") + " damage to a " + target.type.name + " " + Vector3.Distance(p.pos, target.pos).ToString("0.0") + " m away");

        int destroyed = game.world.Destroyed;
        game.Explode(p.pos + new Vector3(4, -.5f, 0), 2f, 0, 3, 0, null);
        Add("destroy", game.world.Destroyed > destroyed, "a blast removed " + (game.world.Destroyed - destroyed) + " blocks");

        var w = new World(8, 8, 8, 1);
        w.Fill(0, 0, 0, 7, 0, 7, Mat.Hull);
        w.Set(3, 5, 3, Mat.Sand); w.Set(5, 5, 5, Mat.Water); w.Set(1, 1, 1, Mat.Lava); w.Set(2, 1, 1, Mat.Water);
        for (int i = 0; i < 20; i++) w.Step();
        int sand = 0, water = 0;
        for (int x = 0; x < 8; x++) for (int z = 0; z < 8; z++) { if (w.Get(x, 1, z) == Mat.Sand) sand++; if (w.Get(x, 1, z) == Mat.Water) water++; }
        var flat = new World(8, 16, 1, 1);                    // the one-slice world the game is played in
        flat.Fill(0, 0, 0, 7, 0, 0, Mat.Hull);
        flat.Set(3, 12, 0, Mat.Sand);
        for (int i = 0; i < 8; i++) flat.Step();              // falling starts slowly
        bool landed = flat.Get(3, 1, 0) == Mat.Sand && flat.Get(3, 1, 7) == Mat.Sand;
        Add("materials", sand == 1 && water == 1 && w.Get(1, 1, 1) == Mat.Rock && landed, "sand and water fell to the floor, also in the flat world; lava met water and turned to rock");

        // space materials: each pair is run in a small sealed chamber and checked for what it should turn into
        World Chamber(int cw, int ch) { var c = new World(cw, ch, 1, 7); c.Fill(0, 0, 0, cw - 1, 0, 0, Mat.Hull); c.Fill(0, ch - 1, 0, cw - 1, ch - 1, 0, Mat.Hull); c.Fill(0, 0, 0, 0, ch - 1, 0, Mat.Hull); c.Fill(cw - 1, 0, 0, cw - 1, ch - 1, 0, Mat.Hull); return c; }
        int Count(World c, Mat m) { int n = 0; for (int gx = 0; gx < c.W; gx++) for (int gy = 0; gy < c.H; gy++) if (c.Get(gx, gy, 0) == m) n++; return n; }
        void Run(World c, int steps) { c.WakeAll(); for (int k = 0; k < steps; k++) c.Step(); }
        var bad = new List<string>();

        var vac = Chamber(24, 12); vac.Set(12, 5, 0, Mat.Fire); Run(vac, 20);
        var oxy = Chamber(24, 12); oxy.Fill(1, 1, 0, 22, 10, 0, Mat.Oxygen); oxy.Set(12, 5, 0, Mat.Fire); int o2 = Count(oxy, Mat.Oxygen); Run(oxy, 12);
        if (Count(vac, Mat.Fire) != 0 || Count(oxy, Mat.Oxygen) >= o2 - 20) bad.Add("flame in vacuum / in oxygen");

        var oil = Chamber(24, 8); oil.Fill(2, 1, 0, 10, 2, 0, Mat.Oil); oil.Set(11, 1, 0, Mat.Lava); Run(oil, 40);
        var hyd = Chamber(24, 8); hyd.Fill(2, 1, 0, 10, 2, 0, Mat.Hydrazine); hyd.Set(11, 1, 0, Mat.Lava); int booms = 0; hyd.Blast = (pt, r) => booms++; Run(hyd, 40);
        if (Count(oil, Mat.Oil) != 18 || Count(hyd, Mat.Hydrazine) > 6 || booms == 0) bad.Add("oil stays out in vacuum, hydrazine burns and detonates (" + Count(oil, Mat.Oil) + " oil, " + Count(hyd, Mat.Hydrazine) + " hydrazine, " + booms + " blasts)");

        var mix = Chamber(24, 12); mix.Fill(1, 1, 0, 22, 4, 0, Mat.Oxygen); mix.Fill(1, 5, 0, 22, 8, 0, Mat.Hydrogen); int bangs = 0; mix.Blast = (pt, r) => bangs++; mix.Set(12, 4, 0, Mat.Fire); Run(mix, 30);
        if (bangs == 0 || Count(mix, Mat.Hydrogen) >= 88) bad.Add("hydrogen and oxygen explode");

        var cool = Chamber(6, 4); cool.Set(2, 1, 0, Mat.Lava); cool.Set(3, 1, 0, Mat.Cryo); Run(cool, 6);
        var frost = Chamber(6, 4); frost.Set(2, 1, 0, Mat.Water); frost.Set(3, 1, 0, Mat.Cryo); Run(frost, 30);
        if (Count(cool, Mat.Lava) != 0 || Count(cool, Mat.Rock) == 0 || Count(frost, Mat.Ice) == 0) bad.Add("cryo quenches slag and freezes water (lava " + Count(cool, Mat.Lava) + ", rock " + Count(cool, Mat.Rock) + ", ice " + Count(frost, Mat.Ice) + ", water " + Count(frost, Mat.Water) + ", cryo " + Count(frost, Mat.Cryo) + ")");

        var thm = Chamber(16, 6); thm.Fill(3, 1, 0, 12, 1, 0, Mat.Thermite); thm.Fill(0, 1, 0, 0, 1, 0, Mat.Hull); thm.Set(2, 1, 0, Mat.Lava); Run(thm, 60);
        if (Count(thm, Mat.Thermite) != 0) bad.Add("thermite burns through in vacuum (" + Count(thm, Mat.Thermite) + " left)");

        var gel = Chamber(5, 14); gel.Set(2, 1, 0, Mat.Lift); gel.Set(2, 2, 0, Mat.Water); Run(gel, 30);
        if (gel.Get(1, 12, 0) != Mat.Lift && gel.Get(2, 12, 0) != Mat.Lift && gel.Get(3, 12, 0) != Mat.Lift) bad.Add("lift gel climbs to the ceiling through water");

        var pl = Chamber(6, 4); pl.Set(2, 1, 0, Mat.Plasma); pl.Set(3, 1, 0, Mat.Water); Run(pl, 4);
        if (Count(pl, Mat.Water) != 0) bad.Add("plasma boils water");

        var ice = Chamber(8, 4); ice.Set(2, 1, 0, Mat.RadOre); ice.Set(3, 1, 0, Mat.DryIce); ice.Set(5, 1, 0, Mat.MethaneIce); ice.Set(6, 1, 0, Mat.Lava); Run(ice, 200);
        if (Count(ice, Mat.DryIce) != 0 || Count(ice, Mat.MethaneIce) != 0) bad.Add("heat sublimates dry ice and methane ice");

        var tnk = Chamber(20, 12); tnk.Fill(5, 1, 0, 8, 4, 0, Mat.O2Tank); Run(tnk, 1);
        tnk.Carve(World.Center(6, 2, 0), .3f, 1);
        Run(tnk, 2);
        if (Count(tnk, Mat.O2Tank) != 0 || Count(tnk, Mat.Oxygen) < 10) bad.Add("a broken tank releases its oxygen");

        var wire = Chamber(14, 4); wire.Fill(1, 1, 0, 12, 1, 0, Mat.Water); wire.Fill(1, 2, 0, 3, 2, 0, Mat.Metal);
        var live = wire.Conduct(World.Center(6, 1, 0), 100);
        if (live.Count < 14 || !wire.Wired(live, World.Center(2, 2, 0))) bad.Add("current runs through water and metal (" + live.Count + " cells)");
        Add("reactions", bad.Count == 0, bad.Count == 0 ? "flame needs oxygen or its own oxidiser; hydrazine, thermite, hydrogen and oxygen burn and explode; cryo, plasma, slag, ice, lift gel, tanks and current react with each other" : "failed: " + string.Join("; ", bad));

        var tank = new World(40, 60, 1, 1);                    // a slab of water dropped into a basin
        tank.Fill(0, 0, 0, 39, 0, 0, Mat.Hull); tank.Fill(0, 0, 0, 0, 59, 0, Mat.Hull); tank.Fill(39, 0, 0, 39, 59, 0, Mat.Hull);
        tank.Fill(18, 30, 0, 21, 49, 0, Mat.Water); tank.WakeAll();
        for (int i = 0; i < 3; i++) tank.Step();
        int whole = 0;                                          // the longest unbroken run in each column it fell in
        for (int x = 18; x < 22; x++)
            for (int h = 1, run = 0, best = 0; h < 60; h++)
            {
                run = tank.Get(x, h, 0) == Mat.Water ? run + 1 : 0;
                if (run > best) { best = run; whole++; }
            }
        for (int i = 0; i < 300; i++) tank.Step();
        int drops = 0, low = 99, high = 0;
        for (int x = 1; x < 39; x++)
        {
            int tall = 0;
            for (int h = 1; h < 60; h++) if (tank.Get(x, h, 0) == Mat.Water) { drops++; tall = h; }
            low = Mathf.Min(low, tall); high = Mathf.Max(high, tall);
        }
        Add("liquids", whole == 80 && drops == 80 && high - low <= 1, "the falling water stayed in one body (" + whole + " of 80 cells), none was lost (" + drops + ") and it settled level (depth " + low + " to " + high + ")");

        var pool = new World(20, 20, 1, 1);                    // what the terrain shaders are told about a pool and a fall
        pool.Fill(0, 0, 0, 19, 1, 0, Mat.Rock); pool.Fill(0, 2, 0, 19, 4, 0, Mat.Water); pool.Set(10, 12, 0, Mat.Water);
        pool.Survey(0, 0, 20, 20);
        bool surveyed = pool.CellData(5, 4).b == 0 && pool.CellData(5, 2).b == 2 && pool.CellData(5, 1).b == 63 && pool.CellData(10, 12).a == 255
                        && pool.FlowData(10, 12).g < 10 && pool.CellData(5, 5).g == (byte)Mat.Water;
        var broken = new List<string>();
        foreach (var name in new[] { "Terrain", "TerrainLight", "TerrainMirror", "Drop" }) { var sh = Resources.Load<Shader>(name); if (!sh || !sh.isSupported) broken.Add(name); }
        Add("terrain", surveyed && broken.Count == 0, surveyed && broken.Count == 0 ? "surface depth, falling liquid and flow are reported, and the four terrain shaders run here" : "surveyed " + surveyed + ", shaders not running: " + string.Join(", ", broken));

        var e = new Emitter("test", 3, "DMG+", "SPK", "SPK") { castDelay = .1f, recharge = .5f, manaMax = 100, mana = 100 };
        var a = e.Cast(); e.Tick(1); var b = e.Cast();
        bool wands = a != null && a.Count == 1 && a[0].damage == 11 && b != null && b[0].damage == 3 && e.rechargeLeft > 0;
        Add("emitters", wands, "a modifier changed only its own cast, and the emitter recharged when its spells ran out");

        var missing = new List<string>();
        foreach (var s in Spells.All) if (!Icons.Has(s.tag)) missing.Add(s.tag);
        foreach (var k in Game.Perks) if (!Icons.Has("perk:" + k.id)) missing.Add(k.id);
        Sound.Init();
        foreach (var kv in Sound.All)
        {
            var samples = new float[kv.Value.samples * kv.Value.channels]; kv.Value.GetData(samples, 0);
            float top = 0; foreach (var v in samples) top = Mathf.Max(top, Mathf.Abs(v));
            if (!(top > .1f && top <= 1)) missing.Add("sound " + kv.Key + " peak " + top);
        }
        for (int d = 0; d < 4; d++)
        {
            var song = Sound.Music(d);
            var tune = new float[song.samples * 2]; song.GetData(tune, 0);
            float loud = 0; foreach (var v in tune) loud = Mathf.Max(loud, Mathf.Abs(v));
            float seam = Mathf.Abs(tune[0] - tune[tune.Length - 2]);           // a jump here would click every loop
            if (!(loud > .1f && loud <= 1 && seam < .15f)) missing.Add("music " + d + " peak " + loud + " seam " + seam);
        }
        Add("assets", missing.Count == 0, missing.Count == 0 ? Spells.All.Length + " spell and " + Game.Perks.Length + " perk icons, " + Sound.All.Count + " sounds and stereo music are all present" : "missing: " + string.Join(", ", missing));

        game.hudDrawn = false;
        for (int i = 0; i < 30 && !game.hudDrawn; i++) yield return null;
        var named3 = game.TestTarget(3);
        string onYou = game.Under(p.Mid), onThing = game.Under(named3.Mid), onFloor = game.Under(p.pos + Vector3.right * 1.5f + Vector3.down * .1f);
        bool named = onYou == "you" && onThing == "scavver" && onFloor == "metal";
        Add("hud", game.hudDrawn && named, "health " + Mathf.CeilToInt(p.hp) + ", jet fuel, mana, credits " + p.gold + ", items 1-8 and layer depth drawn; cursor names: " + onYou + ", " + onThing + ", " + onFloor);

        File.WriteAllText(path, JsonUtility.ToJson(report, true));
    }
}
