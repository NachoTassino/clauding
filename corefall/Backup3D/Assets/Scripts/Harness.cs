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
        input.move = new Vector2(0, 1);
        var thigh = p.rig.legs[0].upper;
        var standing = thigh.localRotation;
        float swung = 0;
        for (float t = 0; t < .6f; t += Mathf.Min(Time.deltaTime, 1f / 30)) { swung = Mathf.Max(swung, Quaternion.Angle(standing, thigh.localRotation)); yield return null; }
        input.move = Vector2.zero;
        float walked = Vector2.Distance(new Vector2(from.x, from.z), new Vector2(p.pos.x, p.pos.z));
        Add("move", walked > 1.5f, "walked " + walked.ToString("0.0") + " m forward");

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
        game.Explode(p.pos + new Vector3(0, -1, 4), 2f, 0, 3, 0, null);
        Add("destroy", game.world.Destroyed > destroyed, "a blast removed " + (game.world.Destroyed - destroyed) + " blocks");

        var w = new World(8, 8, 8, 1);
        w.Fill(0, 0, 0, 7, 0, 7, Mat.Hull);
        w.Set(3, 5, 3, Mat.Sand); w.Set(5, 5, 5, Mat.Water); w.Set(1, 1, 1, Mat.Lava); w.Set(2, 1, 1, Mat.Water);
        for (int i = 0; i < 20; i++) w.Step();
        int sand = 0, water = 0;
        for (int x = 0; x < 8; x++) for (int z = 0; z < 8; z++) { if (w.Get(x, 1, z) == Mat.Sand) sand++; if (w.Get(x, 1, z) == Mat.Water) water++; }
        Add("materials", sand == 1 && water == 1 && w.Get(1, 1, 1) == Mat.Rock, "sand and water fell to the floor; lava met water and turned to rock");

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
        var song = Sound.Music(1);
        var tune = new float[song.samples * 2]; song.GetData(tune, 0);
        float loud = 0; foreach (var v in tune) loud = Mathf.Max(loud, Mathf.Abs(v));
        if (!(loud > .1f && loud <= 1)) missing.Add("music peak " + loud);
        Add("assets", missing.Count == 0, missing.Count == 0 ? Spells.All.Length + " spell and " + Game.Perks.Length + " perk icons, " + Sound.All.Count + " sounds and stereo music are all present" : "missing: " + string.Join(", ", missing));

        game.hudDrawn = false;
        for (int i = 0; i < 30 && !game.hudDrawn; i++) yield return null;
        Add("hud", game.hudDrawn, "health " + Mathf.CeilToInt(p.hp) + ", jet fuel, mana, credits " + p.gold + ", items 1-8 and layer depth drawn");

        File.WriteAllText(path, JsonUtility.ToJson(report, true));
    }
}
