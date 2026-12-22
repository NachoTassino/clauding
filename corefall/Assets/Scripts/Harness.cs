using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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

    public static bool Wanted => Arg("--screenshot") != null || Arg("--self-test") != null || Arg("--lineup") != null || Arg("--tour") != null || Arg("--showroom") != null || Arg("--physics") != null || Arg("--perf") != null;

    // --showroom <file>: every prop and decor picture side by side in one lit room, to judge them together
    IEnumerator Showroom(string file)
    {
        for (int i = 0; i < 20; i++) yield return null;
        game.forceKind = (int)MapKind.Mine; game.depth = 3; game.LoadLevel(); game.forceKind = -1;
        for (int i = 0; i < 10; i++) yield return null;
        game.Showroom();
        for (int i = 0; i < 40; i++) { game.player.hp = game.player.maxHp; yield return null; }
        yield return new WaitForEndOfFrame();
        if (File.Exists(file)) File.Delete(file);
        ScreenCapture.CaptureScreenshot(file);
        for (int i = 0; i < 300 && !File.Exists(file); i++) yield return null;
    }

    // --tour <folder>: the player dropped into rooms of several map kinds, one screenshot each, to see the levels as played
    IEnumerator Tour(string folder)
    {
        Directory.CreateDirectory(folder);
        for (int i = 0; i < 20; i++) yield return null;
        string only = Environment.GetEnvironmentVariable("TOUR_KINDS");             // e.g. "1,9" to see just those
        foreach (var (kind, layer) in new[] { (0, 0), (3, 2), (1, 1), (9, 3), (6, 0), (7, 2), (4, 2), (2, 1) })
            if (only == null || Array.IndexOf(only.Split(','), kind.ToString()) >= 0)
                yield return TourKind(folder, kind, layer);
    }

    IEnumerator TourKind(string folder, int kind, int layer)
    {
        game.forceKind = kind; game.depth = layer; game.LoadLevel(); game.forceKind = -1;
        var rooms = game.Rooms;
        for (int r = 1; r <= 2 && r < rooms.Count; r++)
        {
            var c = rooms[r * rooms.Count / 3];
            game.player.pos = new Vector3(c.x, c.y, game.player.pos.z); game.player.vel = Vector3.zero;
            for (int i = 0; i < 50; i++) { game.player.hp = game.player.maxHp; yield return null; }    // let it land and the liquids move
            if (r == 2)                                        // the second shot of each level catches a blast just after it goes off
            {
                game.Explode(game.player.pos + new Vector3(2.5f, .3f, 0), 1.4f, 0, 10, .2f, null);
                for (int i = 0; i < 9; i++) { game.player.hp = game.player.maxHp; yield return null; }
            }
            yield return new WaitForEndOfFrame();
            string path = Path.Combine(folder, "tour-" + Game.KindNames[kind].Replace(' ', '-').ToLower() + "-" + r + ".png");
            if (File.Exists(path)) File.Delete(path);
            ScreenCapture.CaptureScreenshot(path);
            for (int i = 0; i < 300 && !File.Exists(path); i++) yield return null;
        }
        // the seam: the player stands on it, so the two sides of the world meet in the middle of the screen
        var sw = game.world; int sx = sw.W - 2, sy = sw.H - 1; while (sy > 0 && !sw.Blocks(sx, sy, 0)) sy--;
        game.player.pos = new Vector3(sw.W * World.S - .3f, (sy + 3) * World.S, game.player.pos.z); game.player.vel = Vector3.zero;
        for (int i = 0; i < 60; i++) { game.player.hp = game.player.maxHp; yield return null; }
        yield return new WaitForEndOfFrame();
        string seam = Path.Combine(folder, "tour-" + Game.KindNames[kind].Replace(' ', '-').ToLower() + "-seam.png");
        if (File.Exists(seam)) File.Delete(seam);
        ScreenCapture.CaptureScreenshot(seam);
        for (int i = 0; i < 300 && !File.Exists(seam); i++) yield return null;
    }

    // --perf <file>: how long the cell simulation takes on the real planetoid (run without --scale), in the cases that matter:
    // right after generation (everything awake), idle, after a blast and with a spill of water. PERF_KINDS picks the map kinds ("0,3,9").
    IEnumerator Perf(string file)
    {
        var lines = new List<string>();
        for (int i = 0; i < 20; i++) yield return null;
        string only = Environment.GetEnvironmentVariable("PERF_KINDS") ?? "0,3,9";
        string Run(World w, int steps)                              // per-step milliseconds of the simulation alone
        {
            var t = new List<double>(); var sw = new System.Diagnostics.Stopwatch(); int woke = w.Pending; Array.Clear(w.Spent, 0, 3);
            for (int i = 0; i < steps; i++) { sw.Restart(); w.Step(); t.Add(sw.Elapsed.TotalMilliseconds); }
            t.Sort();
            double ms(int k) => w.Spent[k] * 1000.0 / System.Diagnostics.Stopwatch.Frequency / steps;
            string split = string.Format(" [order {0:0.0}, cells {1:0.0}, supports {2:0.0}]", ms(0), ms(1), ms(2));
            return string.Format("{0:0.0} ms mean, {1:0.0} p95, {2:0.0} worst, {3} awake at the start and {4} at the end", t.Average(), t[(int)(t.Count * .95)], t[t.Count - 1], woke, w.Pending) + split;
        }
        // whole frames with no frame cap: standing, then walking and firing
        IEnumerator Frames(World w, string label, int frames, bool busy)
        {
            var t = new List<double>(); var sw = System.Diagnostics.Stopwatch.StartNew(); Array.Clear(w.Spent, 0, 3); Array.Clear(w.Drawn, 0, 4);
            for (int i = 0; i < frames; i++)
            {
                game.player.hp = game.player.maxHp;
                if (busy) { game.input.move = new Vector2(i / 90 % 2 == 0 ? 1 : -1, 0); game.input.fire = true; }
                sw.Restart(); yield return null; t.Add(sw.Elapsed.TotalMilliseconds);
            }
            game.input.move = Vector2.zero; game.input.fire = false;
            t.Sort();
            double per(long ticks) => ticks * 1000.0 / System.Diagnostics.Stopwatch.Frequency / frames;
            lines.Add(string.Format("  {0}: {1:0.0} ms mean, {2:0.0} p95, {3:0.0} worst | per frame: sim {4:0.0}, survey {5:0.0}, upload {6:0.0}, glow {7:0.0}, draw setup {8:0.0}",
                label, t.Average(), t[(int)(t.Count * .95)], t[t.Count - 1], per(w.Spent[0] + w.Spent[1] + w.Spent[2]), per(w.Drawn[0]), per(w.Drawn[1]), per(w.Drawn[2]), per(w.Drawn[3])));
        }
        foreach (var s in only.Split(','))
        {
            int kind = int.Parse(s);
            var sw = System.Diagnostics.Stopwatch.StartNew();
            game.forceKind = kind; game.depth = kind == 0 ? 0 : 2; game.LoadLevel(); game.forceKind = -1;
            double load = sw.Elapsed.TotalMilliseconds;
            var w = game.world;
            lines.Add(Game.KindNames[kind] + ": " + w.W + " x " + w.H + " cells, generated in " + Mathf.RoundToInt((float)load) + " ms, " + GC.GetTotalMemory(false) / 1048576 + " MB managed");
            Application.targetFrameRate = -1;
            lines.Add("  screen " + Screen.width + " x " + Screen.height + ", " + SystemInfo.graphicsDeviceName);
            yield return Frames(w, "frames just after loading", 300, false);
            lines.Add("  just built:  " + Run(w, 120));
            for (int i = 0; i < 40 && w.Pending > 300; i++) { for (int k = 0; k < 20; k++) w.Step(); yield return null; }      // let it settle
            lines.Add("  idle:        " + Run(w, 120));
            yield return Frames(w, "frames settled, standing", 600, false);
            yield return Frames(w, "frames walking and firing", 600, true);
            var census = w.Census(); var top = new List<KeyValuePair<Mat, int>>(census); top.Sort((a, b) => b.Value - a.Value);
            lines.Add("  awake when idle, by material: " + string.Join(", ", top.GetRange(0, Math.Min(8, top.Count)).Select(e => e.Key + " " + e.Value)));
            var p = game.player.pos; game.Explode(p + new Vector3(2.5f, .3f, 0), 3f, 0, 10, .2f, null);
            lines.Add("  after blast: " + Run(w, 120));
            int cx = World.C(p.x), cy = World.C(p.y);
            for (int x = -45; x < 45; x++) for (int y = 20; y < 110; y++) if (!w.Blocks(cx + x, cy + y, 0)) w.Set(cx + x, cy + y, 0, Mat.Water);
            lines.Add("  water spill: " + Run(w, 120));
            float t0 = Time.realtimeSinceStartup;
            for (int i = 0; i < 120; i++) yield return null;
            lines.Add("  whole frame, idle game: " + ((Time.realtimeSinceStartup - t0) / 120 * 1000).ToString("0.0") + " ms");
        }
        File.WriteAllLines(file, lines);
    }

    // --lineup <folder>: every model on a bare stage, one close photo each (side and three-quarter) plus all of them at play scale
    IEnumerator Lineup(string folder)
    {
        Directory.CreateDirectory(folder);
        for (int i = 0; i < 20; i++) yield return null;
        const float floor = 500;
        Rig.Solid = p => p.y < floor;                       // a flat floor for the feet, far above the level
        var models = game.Lineup();
        float x = 0;
        var at = new List<(string name, GameObject go, Bounds b)>();
        foreach (var (name, go) in models)
        {
            go.transform.position = new Vector3(x, floor, 0);
            go.transform.rotation = Quaternion.Euler(0, 90, 0);
            var b = new Bounds(go.transform.position, Vector3.one * .3f);
            foreach (var r in go.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
            at.Add((name, go, b));
            x += b.size.x + 1.2f;
        }
        var cam = new GameObject("lineup cam").AddComponent<Camera>();
        cam.orthographic = true; cam.depth = 50; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.05f, .05f, .07f);
        cam.nearClipPlane = .1f; cam.farClipPlane = 80; cam.allowHDR = true;
        cam.gameObject.AddComponent<Pixels>();               // seen exactly as in play: one art pixel per cell, just bigger on screen
        cam.gameObject.AddComponent<Look>();                 // and through the same camera effect (tone, bloom)
        Shader.SetGlobalFloat("_StudioLight", 1);
        IEnumerator Shoot(string file, int settle = 30)
        {
            for (int i = 0; i < settle; i++) yield return null;
            yield return new WaitForEndOfFrame();
            string path = Path.Combine(folder, file);
            if (File.Exists(path)) File.Delete(path);
            ScreenCapture.CaptureScreenshot(path);
            for (int i = 0; i < 300 && !File.Exists(path); i++) yield return null;
        }
        for (int i = 0; i < at.Count; i++)
        {
            var (name, go, b) = at[i];
            cam.orthographicSize = Mathf.Max(b.extents.y, b.extents.x * .6f) * 1.25f + .1f;
            cam.transform.position = new Vector3(b.center.x, b.center.y, -20);
            go.transform.rotation = Quaternion.Euler(0, 90, 0);
            yield return Shoot(i.ToString("00") + "-" + name.Replace(' ', '-').ToLower() + "-side.png");
            go.transform.rotation = Quaternion.Euler(0, 140, 0);
            yield return Shoot(i.ToString("00") + "-" + name.Replace(' ', '-').ToLower() + "-34.png");
            go.transform.rotation = Quaternion.Euler(0, 90, 0);
        }
        cam.orthographicSize = 9;                           // the play camera's size
        cam.transform.position = new Vector3(x * .25f, floor + 3, -20);
        yield return Shoot("all-play-scale.png");
        cam.orthographicSize = 3.2f;
        cam.transform.position = new Vector3(at[8].b.center.x * .5f, floor + 1.6f, -20);
        yield return Shoot("all-close.png");

        // every effect recipe, caught a few frames in, beside the astronaut for scale
        var astronaut = at[0];
        cam.orthographicSize = 2.2f;
        foreach (var name in Vfx.Recipes.Keys)
        {
            var spot = astronaut.b.center + new Vector3(1.6f, 0, 0);
            cam.transform.position = new Vector3(spot.x - .6f, spot.y, -20);
            for (int i = 0; i < 40; i++) yield return null;          // the last one has died away
            game.Effects.Play(name, spot, Vector3.left, new Color(.3f, .8f, 1f), name == "explosion" ? 1 : 1);
            yield return Shoot("fx-" + name + ".png", 4);
            if (name == "explosion") { yield return Shoot("fx-explosion-later.png", 14); }
        }
    }

    Game game;

    IEnumerator Start()
    {
        game = GetComponent<Game>();
        Application.runInBackground = true;
        StepAside();
        string shot = Arg("--screenshot"), test = Arg("--self-test");
        if (test != null) yield return SelfTest(test);
        else if (Arg("--lineup") != null) yield return Lineup(Arg("--lineup"));
        else if (Arg("--tour") != null) yield return Tour(Arg("--tour"));
        else if (Arg("--showroom") != null) yield return Showroom(Arg("--showroom"));
        else if (Arg("--physics") != null) Lab.Sheet(Arg("--physics"));
        else if (Arg("--perf") != null) yield return Perf(Arg("--perf"));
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
        Application.Quit(exitCode);
    }

    int exitCode;
    [Serializable] class Step { public string step; public bool passed; public string detail; }
    [Serializable] class Report { public int version = 1; public List<Step> steps = new List<Step>(); }

    IEnumerator Seconds(float s) { for (float t = 0; t < s; t += Mathf.Min(Time.deltaTime, 1f / 30)) yield return null; }

    // is there a way from a to b that stays this far from anything solid? got: how far down it reaches, 0 to 1
    static bool Roomy(World w, Vector3 a, Vector3 b, out float got)
    {
        const int step = 4; const float radius = 1.3f;
        var d = w.Clearance(step, out int gw, out int gh);
        float cell = step * World.S;
        int sx = w.Wx(World.C(a.x)) / step % gw, sy = (World.C(a.y + 1.5f)) / step, ty = World.C(b.y + radius + .2f) / step;
        while (sy < gh - 1 && d[sy * gw + sx] < radius) sy++;
        var seen = new bool[gw * gh]; var queue = new Queue<int>(); queue.Enqueue(sy * gw + sx); seen[sy * gw + sx] = true;
        int lowest = sy;
        while (queue.Count > 0)
        {
            int i = queue.Dequeue(), x = i % gw, y = i / gw;
            lowest = Mathf.Min(lowest, y);
            if (y <= ty) { got = 1; return true; }
            for (int n = 0; n < 4; n++)
            {
                int X = (x + (n == 0 ? 1 : n == 1 ? -1 : 0) + gw) % gw, Y = y + (n == 2 ? 1 : n == 3 ? -1 : 0);
                if (Y < 0 || Y >= gh || seen[Y * gw + X] || d[Y * gw + X] < radius) continue;
                seen[Y * gw + X] = true; queue.Enqueue(Y * gw + X);
            }
        }
        got = (sy - lowest) / (float)Mathf.Max(1, sy - ty);
        return false;
    }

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
        string trace = ""; int frames = 0, stuck = 0;
        for (float t = 0; t < .6f; t += Mathf.Min(Time.deltaTime, 1f / 30)) { swung = Mathf.Max(swung, Quaternion.Angle(standing, thigh.localRotation)); frames++; if (p.blocked) stuck++; if (frames % 3 == 0) trace += p.vel.x.ToString("0.0") + "/" + (p.onGround ? "g" : "a") + " "; yield return null; }
        input.move = Vector2.zero;
        float walked = Vector2.Distance(new Vector2(from.x, from.z), new Vector2(p.pos.x, p.pos.z));
        Add("move", walked > 1.5f, "walked " + walked.ToString("0.0") + " m (" + game.mapKind + ", ground " + p.onGround + ", blocked " + p.blocked + ", up " + p.up + ", vel " + p.vel + ", frames " + frames + ", blocked " + stuck + ", chilled " + p.chilled + ", trace " + trace + ")");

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
        game.Explode(p.pos + new Vector3(4, -.5f, 0), 2f, 0, 11, 0, null);
        Add("destroy", game.world.Destroyed > destroyed, "a blast removed " + (game.world.Destroyed - destroyed) + " blocks");

        var w = new World(16, 16, 1);
        w.Fill(0, 0, 0, 15, 0, 0, Mat.Hull);
        w.Set(9, 12, 0, Mat.Sand); w.Set(13, 5, 0, Mat.Water); w.Set(1, 1, 0, Mat.Lava); w.Set(2, 1, 0, Mat.Water);
        for (int i = 0; i < 20; i++) w.Step();
        int sand = 0, water = 0;
        for (int x = 0; x < 16; x++) { if (w.Get(x, 1, 0) == Mat.Sand) sand++; if (w.Get(x, 1, 0) == Mat.Water) water++; }
        Add("materials", sand == 1 && water == 1 && w.Get(1, 1, 0) == Mat.Obsidian, "sand and water fell to the floor; lava met water and turned to obsidian (" + sand + " sand, " + water + " water on the floor)");

        // space materials: each pair is run in a small sealed chamber and checked for what it should turn into
        string DecorAudit() { var s = new List<string>(); for (int k = 0; k < 10; k++) if (Game.decorStats[k, 0] > 0) s.Add(Game.KindNames[k] + " " + Game.decorStats[k, 1] + "/" + Game.decorStats[k, 0]); return string.Join(", ", s); }
        // mounts: a held cell that is broken, melted or swapped, or cut behind the world's back, tells its owner exactly when it should
        string MountCheck() { var m = Chamber(20, 10); m.Fill(1, 1, 0, 18, 3, 0, Mat.Rock); int n = 0, s = 0; m.Lost = (q, sw) => { n++; if (sw) s++; };
            foreach (int hx in new[] { 5, 9, 12, 15 }) m.Hold(new[] { 3 * 20 + hx }, new[] { 4 * 20 + hx }, null);
            m.Set(5, 3, 0, Mat.Air); m.Set(9, 3, 0, Mat.Water); m.Set(12, 3, 0, Mat.Ice); m.Fill(15, 3, 0, 15, 3, 0, Mat.Air); m.CheckMounts();
            return n == 3 && s == 1 ? null : "mounts: " + n + " lost (want 3: broken, melted and swept), " + s + " by the sweep (want 1)"; }
        World Chamber(int cw, int ch) { var c = new World(cw, ch, 7); c.Fill(0, 0, 0, cw - 1, 0, 0, Mat.Hull); c.Fill(0, ch - 1, 0, cw - 1, ch - 1, 0, Mat.Hull); c.Fill(0, 0, 0, 0, ch - 1, 0, Mat.Hull); c.Fill(cw - 1, 0, 0, cw - 1, ch - 1, 0, Mat.Hull); return c; }
        int Count(World c, Mat m) { int n = 0; for (int gx = 0; gx < c.W; gx++) for (int gy = 0; gy < c.H; gy++) if (c.Get(gx, gy, 0) == m) n++; return n; }
        void Run(World c, int steps) { c.WakeAll(); for (int k = 0; k < steps; k++) c.Step(); }
        var bad = new List<string>();

        var vac = Chamber(24, 12); vac.Set(12, 5, 0, Mat.Fire); Run(vac, 20);
        var oxy = Chamber(24, 12); oxy.Fill(1, 1, 0, 22, 10, 0, Mat.Oxygen); oxy.Set(12, 5, 0, Mat.Fire); int o2 = Count(oxy, Mat.Oxygen); Run(oxy, 12);
        if (Count(vac, Mat.Fire) != 0 || Count(oxy, Mat.Oxygen) >= o2 - 20) bad.Add("flame in vacuum / in oxygen");

        var oil = Chamber(24, 8); oil.Fill(2, 1, 0, 10, 2, 0, Mat.Oil); oil.Set(11, 1, 0, Mat.Lava); Run(oil, 600);
        var hyd = Chamber(24, 8); hyd.Fill(2, 1, 0, 10, 2, 0, Mat.Hydrazine); hyd.Set(11, 1, 0, Mat.Lava); int booms = 0; hyd.Blast = (pt, r) => booms++; Run(hyd, 40);
        var drowned = Chamber(8, 8); drowned.Fill(1, 1, 0, 6, 6, 0, Mat.Oil); drowned.Ignite(3, 2, 0);      // no open top: nothing to burn with
        if (Count(drowned, Mat.Oil) != 36 || Count(oil, Mat.Oil) > 6 || Count(hyd, Mat.Hydrazine) > 6 || booms == 0) bad.Add("oil burns off an open top and not under itself, hydrazine burns and detonates (" + Count(oil, Mat.Oil) + " oil, " + Count(hyd, Mat.Hydrazine) + " hydrazine, " + booms + " blasts)");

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
        tnk.Carve(World.Center(6, 2, 0), .3f, 10);
        Run(tnk, 2);
        if (Count(tnk, Mat.O2Tank) != 0 || Count(tnk, Mat.Oxygen) < 10) bad.Add("a broken tank releases its oxygen");

        // a blast pays each cell's toughness: it breaks more brittle matter than rock, and bedrock in its way shadows what lies behind
        var hardW = Chamber(60, 60); hardW.Fill(1, 1, 0, 58, 58, 0, Mat.Rock); hardW.Carve(World.Center(30, 30, 0), .5f, 11, 0, false, 2e5f);
        var softW = Chamber(60, 60); softW.Fill(1, 1, 0, 58, 58, 0, Mat.Ice); softW.Carve(World.Center(30, 30, 0), .5f, 11, 0, false, 2e5f);
        int inRock = 58 * 58 - Count(hardW, Mat.Rock), inIce = 58 * 58 - Count(softW, Mat.Ice);
        var mountBad = MountCheck(); if (mountBad != null) bad.Add(mountBad);
        if (inIce < inRock * 2) bad.Add("a blast breaks brittle matter farther than rock (ice " + inIce + " cells, rock " + inRock + ")");
        var shade = Chamber(60, 30); shade.Fill(1, 1, 0, 58, 28, 0, Mat.Rock); shade.Fill(34, 1, 0, 36, 28, 0, Mat.Bedrock); shade.Carve(World.Center(30, 15, 0), 1.2f, 11);
        if (shade.Get(40, 15, 0) != Mat.Rock) bad.Add("bedrock shadows the rock behind it from a blast");
        // a falling (brittle) block smashes the glass floor it lands on instead of stopping on it
        var drop = Chamber(40, 80); drop.Fill(1, 1, 0, 38, 3, 0, Mat.Glass); drop.Fill(15, 40, 0, 24, 48, 0, Mat.Rust); drop.Fill(19, 49, 0, 20, 78, 0, Mat.Rock);
        drop.Carve(World.Center(20, 50, 0), .1f, 11);
        for (int k = 0; k < 240; k++) { drop.Step(); drop.Roll(1f / 60); }
        if (Count(drop, Mat.Glass) > 60) bad.Add("a falling block breaks the glass under it (" + Count(drop, Mat.Glass) + " of 114 cells left)");

        var wire = Chamber(14, 4); wire.Fill(1, 1, 0, 12, 1, 0, Mat.Water); wire.Fill(1, 2, 0, 3, 2, 0, Mat.Metal);
        var live = wire.Conduct(World.Center(6, 1, 0), 100);
        if (live.Count < 14 || !wire.Wired(live, World.Center(2, 2, 0))) bad.Add("current runs through water and metal (" + live.Count + " cells)");
        var lod = Chamber(400, 60); lod.SetFocus(5, 40, 15); lod.Fill(5, 45, 0, 5, 45, 0, Mat.Sand); lod.Fill(360, 45, 0, 360, 45, 0, Mat.Sand);
        int Top(World c, int x) { for (int gy = 58; gy > 0; gy--) if (c.Get(x, gy, 0) == Mat.Sand) return gy; return -1; }
        Run(lod, 14); int nearAt = Top(lod, 5), farAt = Top(lod, 360); Run(lod, 200);
        if (nearAt >= farAt - 10 || Top(lod, 360) > 3) bad.Add("far cells fall slower than near ones but still land (near at " + nearAt + ", far at " + farAt + " after 14 steps, far at " + Top(lod, 360) + " after 200)");
        // contact pairs, side by side in a two-cell chamber: the second material must change (a flame is put back when it dies)
        bool Changes(Mat a, Mat b)
        {
            var c = Chamber(4, 3); c.Set(1, 1, 0, a); c.Set(2, 1, 0, b);
            for (int k = 0; k < 4000; k++)
            {
                c.Step();
                if (Count(c, b) == 0) return true;
                if (a == Mat.Fire && Count(c, a) == 0) c.Set(c.Get(1, 1, 0) == b ? 2 : 1, 1, 0, a);
            }
            return false;
        }
        foreach (var (ma, mb) in new[] { (Mat.Water, Mat.Blood), (Mat.Water, Mat.Hydrazine), (Mat.Water, Mat.Ash), (Mat.Water, Mat.Snow), (Mat.Water, Mat.Ice), (Mat.Water, Mat.DryIce), (Mat.Water, Mat.MethaneIce),
            (Mat.Acid, Mat.Blood), (Mat.Acid, Mat.Ice), (Mat.Acid, Mat.Snow), (Mat.Acid, Mat.Ash), (Mat.Acid, Mat.Scrap),
            (Mat.Lava, Mat.Oil), (Mat.Lava, Mat.Moss), (Mat.Lava, Mat.Crate), (Mat.Lava, Mat.Amber), (Mat.Lava, Mat.Sulfur), (Mat.Lava, Mat.Acid), (Mat.Lava, Mat.DryIce), (Mat.Lava, Mat.Scrap), (Mat.Lava, Mat.O2Tank), (Mat.Lava, Mat.CryoTank),
            (Mat.Oil, Mat.Cryo), (Mat.Cryo, Mat.Acid), (Mat.Cryo, Mat.Hydrazine), (Mat.Cryo, Mat.CO2), (Mat.Cryo, Mat.Methane), (Mat.Rust, Mat.Hydrazine), (Mat.Fire, Mat.Blood), (Mat.Fire, Mat.Thermite) })
            if (!Changes(ma, mb)) bad.Add(ma + " and " + mb + " do not react");
        foreach (var (ma, mb) in new[] { (Mat.Water, Mat.Metal), (Mat.Water, Mat.Regolith), (Mat.Cryo, Mat.Air) })      // left out on purpose, as agreed: mud, rust and boil-off in vacuum
        {
            var c = Chamber(4, 3); c.Set(1, 1, 0, ma); c.Set(2, 1, 0, mb); Run(c, 2000);
            if (Count(c, ma) == 0 || mb != Mat.Air && Count(c, mb) == 0) bad.Add(ma + " and " + mb + " are meant to leave each other alone");
        }
        var thin = Chamber(4, 3); thin.Set(1, 1, 0, Mat.Acid); thin.Set(2, 1, 0, Mat.Water); Run(thin, 600);      // one of the two boils off
        if (Count(thin, Mat.Acid) + Count(thin, Mat.Water) != 1) bad.Add("water thins acid and some boils off");
        var doused = Chamber(16, 6); doused.Set(5, 1, 0, Mat.Thermite); doused.Ignite(5, 1, 0); doused.Fill(6, 1, 0, 9, 1, 0, Mat.Water); Run(doused, 30);
        if (Count(doused, Mat.Obsidian) != 0) bad.Add("water does not quench burning slag");
        var tableBad = World.ReactionCheck(); if (tableBad != null) bad.Add(tableBad);
        var stainBad = game.StatusCheck(); if (stainBad != null) bad.Add("status: " + stainBad);
        var eat = Chamber(14, 6); eat.Fill(1, 1, 0, 5, 1, 0, Mat.Rock); eat.Fill(8, 1, 0, 12, 1, 0, Mat.Glass); eat.Fill(1, 2, 0, 12, 2, 0, Mat.Acid); Run(eat, 400);
        if (Count(eat, Mat.Rock) >= 5 || Count(eat, Mat.Glass) != 5) bad.Add("acid eats rock but spares glass (" + Count(eat, Mat.Rock) + " of 5 rock, " + Count(eat, Mat.Glass) + " of 5 glass)");
        Add("reactions", bad.Count == 0, bad.Count == 0 ? "oil burns off an open top, other fuel needs oxygen or its own oxidiser; hydrazine, thermite, hydrogen and oxygen burn and explode; water, acid, cryo, slag and rust react by contact; metal and soil are left alone by water" : "failed: " + string.Join("; ", bad));

        var fresh = new List<string>();                         // the layer materials
        var snow = Chamber(14, 5); snow.Fill(2, 1, 0, 11, 1, 0, Mat.Snow); for (int gx = 2; gx <= 7; gx++) snow.Set(gx, 2, 0, Mat.Plasma); Run(snow, 40);      // Set, not Fill: plasma needs its lifetime
        if (Count(snow, Mat.Snow) >= 10) fresh.Add("snow melts near plasma");
        var glass = Chamber(12, 6); glass.Fill(2, 1, 0, 9, 2, 0, Mat.Lava); glass.Fill(2, 3, 0, 9, 4, 0, Mat.Sand); Run(glass, 300);
        if (Count(glass, Mat.Glass) == 0) fresh.Add("sand fuses to glass beside slag");
        var rust = Chamber(12, 6); rust.Fill(2, 1, 0, 9, 2, 0, Mat.Metal); rust.Fill(3, 3, 0, 8, 3, 0, Mat.Acid); Run(rust, 60);
        if (Count(rust, Mat.Rust) == 0) fresh.Add("acid rusts metal");
        Run(thm, 300);
        if (Count(thm, Mat.Basalt) == 0) fresh.Add("burnt thermite sets as basalt");
        var crag = Chamber(80, 40); crag.Fill(1, 1, 0, 78, 38, 0, Mat.Rock); crag.Set(40, 20, 0, Mat.Thermite); crag.Ignite(40, 20, 0); Run(crag, 3000);
        int cragGone = 78 * 38 - Count(crag, Mat.Rock); if (cragGone > 120) fresh.Add("one grain of burning thermite in rock burns out by itself (" + cragGone + " cells of rock gone)");
        var burnPlate = Chamber(20, 12); burnPlate.Fill(1, 1, 0, 18, 2, 0, Mat.Metal); burnPlate.Fill(7, 3, 0, 12, 5, 0, Mat.Thermite); burnPlate.Ignite(9, 3, 0); Run(burnPlate, 900);
        if (36 - Count(burnPlate, Mat.Metal) < 4) fresh.Add("a thermite burn eats into plating (" + (36 - Count(burnPlate, Mat.Metal)) + " cells)");
        Add("layer-materials", fresh.Count == 0, fresh.Count == 0 ? "snow melts, sand fuses to glass, acid rusts metal, slag sets as basalt and water-quenched slag as obsidian" : "failed: " + string.Join("; ", fresh));

        var tank = new World(40, 60, 1);                    // a slab of water dropped into a basin
        tank.Fill(0, 0, 0, 39, 0, 0, Mat.Hull); tank.Fill(0, 0, 0, 0, 59, 0, Mat.Hull); tank.Fill(39, 0, 0, 39, 59, 0, Mat.Hull);
        tank.Fill(18, 30, 0, 21, 49, 0, Mat.Water); tank.WakeAll();
        int whole = 0, strayed = 0;                             // mid-fall: the longest unbroken run in each column it fell in, and drops shed off its sides
        for (int i = 0; i < 6; i++) { tank.Step(); tank.Fly(1 / 30f); }
        for (int x = 18; x < 22; x++)
            for (int h = 1, run = 0, best = 0; h < 60; h++)
            {
                run = tank.Get(x, h, 0) == Mat.Water ? run + 1 : 0;
                if (run > best) { best = run; whole++; }
            }
        for (int x = 1; x < 39; x++) for (int h = 1; h < 60; h++) if ((x < 18 || x > 21) && tank.Get(x, h, 0) == Mat.Water) strayed++;
        strayed += tank.Flyers.Count;
        int firstLoss = -1;
        World.NoDrops = true;
        var plain = new World(40, 60, 1); plain.Fill(0, 0, 0, 39, 0, 0, Mat.Hull); plain.Fill(0, 0, 0, 0, 59, 0, Mat.Hull); plain.Fill(39, 0, 0, 39, 59, 0, Mat.Hull);
        plain.Fill(18, 30, 0, 21, 49, 0, Mat.Water); plain.WakeAll();
        for (int i = 0; i < 300; i++) { plain.Step(); plain.Fly(1 / 30f); }
        int plainWater = 0; for (int gx = 1; gx < 39; gx++) for (int gy = 1; gy < 60; gy++) if (plain.Get(gx, gy, 0) == Mat.Water) plainWater++;
        World.NoDrops = false;
        for (int i = 0; i < 300; i++)
        {
            tank.Step(); tank.Fly(1 / 30f);
            if (firstLoss < 0) { int sum = tank.Flyers.Count; for (int gx = 1; gx < 39; gx++) for (int gy = 1; gy < 60; gy++) if (tank.Get(gx, gy, 0) == Mat.Water) sum++; if (sum != 80) firstLoss = i; }
        }
        int drops = 0, low = 99, high = 0;
        for (int x = 1; x < 39; x++)
        {
            int tall = 0;
            for (int h = 1; h < 60; h++) if (tank.Get(x, h, 0) == Mat.Water) { drops++; tall = h; }
            low = Mathf.Min(low, tall); high = Mathf.Max(high, tall);
        }
        Add("liquids", whole >= 60 && strayed > 0 && drops == 80 && high - low <= 1, "the falling slab held together as one body (longest unbroken runs " + whole + " of 80) yet shed " + strayed + " drops off its sides, so it is no rigid block; none was lost (" + drops + ") and it settled level (depth " + low + " to " + high + "; " + tank.Flyers.Count + " still in the air, first loss at step " + firstLoss + "; without flung drops " + plainWater + ")");

        // thick liquids hold their shape and creep; coarse powder holds a steeper heap than fine
        int Spread(Mat m)
        {
            var b = Lab.Basin(64, 24); b.Fill(29, 4, 0, 34, 9, 0, m); b.WakeAll();
            for (int i = 0; i < 60; i++) b.Step();
            int lo = 99, hi = 0; for (int sx = 2; sx < 62; sx++) for (int sy = 4; sy < 24; sy++) if (b.Get(sx, sy, 0) == m) { lo = Mathf.Min(lo, sx); hi = Mathf.Max(hi, sx); }
            return hi - lo + 1;
        }
        float Slope(Mat m)
        {
            var r = Lab.Heap("heap", m, null); r.Advance(420);
            int top = 0, left = 99, right = 0;
            for (int hx = 2; hx < 62; hx++) for (int hy = 4; hy < r.w.H; hy++) if (r.w.Get(hx, hy, 0) == m) { top = Mathf.Max(top, hy - 3); if (hy == 4) { left = Mathf.Min(left, hx); right = Mathf.Max(right, hx); } }
            return top / ((right - left + 1) / 2f);
        }
        int wide = Spread(Mat.Water), thick = Spread(Mat.Sludge), slag = Spread(Mat.Lava);
        float sandSlope = Slope(Mat.Sand), rubbleSlope = Slope(Mat.Rubble);
        Add("viscosity", wide > thick * 1.4f && thick >= slag && rubbleSlope > sandSlope * 1.3f,
            "after 60 steps a 6x6 block spread to " + wide + " cells as water, " + thick + " as sludge and " + slag + " as slag; a heap of rubble is " + rubbleSlope.ToString("0.00") + " high per half-width, sand " + sandSlope.ToString("0.00"));

        // a liquid stays one body: few water cells with none of their own around them (stream, burst tank), and a falling slab of sludge has no holes inside
        float Alone(World lw)
        {
            int all = 0, lone = 0;
            for (int ax = 1; ax < lw.W - 1; ax++) for (int ay = 1; ay < lw.H - 1; ay++)
            {
                if (lw.Get(ax, ay, 0) != Mat.Water) continue;
                all++; bool kin = false;
                for (int a = -1; a <= 1 && !kin; a++) for (int b = -1; b <= 1; b++) if ((a != 0 || b != 0) && lw.Get(ax + a, ay + b, 0) == Mat.Water) { kin = true; break; }
                if (!kin) lone++;
            }
            return all == 0 ? 0 : (float)lone / all;
        }
        var stream = Lab.Stream("s", Mat.Water, null); stream.Advance(240);
        var burst = Lab.Slab("t", Mat.Water, null); burst.Advance(36);
        var goo = Lab.Slab("g", Mat.Sludge, null); goo.Advance(40);
        float lonely = (Alone(stream.w) + Alone(burst.w)) / 2; int holes = 0;
        for (int gx = 2; gx < 62; gx++)
        {
            int top = -1, bottom = -1;
            for (int gy = 4; gy < goo.w.H; gy++) if (goo.w.Get(gx, gy, 0) == Mat.Sludge) { if (bottom < 0) bottom = gy; top = gy; }
            for (int gy = bottom + 1; bottom >= 0 && gy < top; gy++) if (goo.w.Get(gx, gy, 0) != Mat.Sludge) holes++;
        }
        Add("cohesion", lonely < .03f && holes < 12, Mathf.RoundToInt(lonely * 100) + "% of the water in a stream and a burst tank is lone drops; a falling slab of sludge has " + holes + " holes inside");

        // a piece of rock cut loose falls as one body: a short fall settles back into cells, a long one crumbles
        var settled = Lab.Slabfall("short", 14, null); bool sawChunk = false;
        for (int t = 0; t < 400; t++) { settled.Advance(t + 1); sawChunk |= settled.w.Chunks.Count > 0; }
        int metalBack = 0, scrapBack = 0; for (int cx = 0; cx < 64; cx++) for (int cy = 0; cy < settled.w.H; cy++) { var sm = settled.w.Get(cx, cy, 0); if (sm == Mat.Rust) metalBack++; if (sm == Mat.Scrap) scrapBack++; }
        var crumbled = Lab.Slabfall("long", 90, null);
        for (int t = 0; t < 600; t++) crumbled.Advance(t + 1);
        int grit = 0, plates = 0; for (int cx = 0; cx < 64; cx++) for (int cy = 0; cy < crumbled.w.H; cy++) { var cm = crumbled.w.Get(cx, cy, 0); if (cm == Mat.Snow) grit++; if (cm == Mat.Rust) plates++; }
        Add("chunks", sawChunk && settled.w.Chunks.Count == 0 && metalBack >= 56 && crumbled.w.Chunks.Count == 0 && grit > 50 && plates < 20,
            "a slab with its pillar blasted away fell as a body (" + sawChunk + "), a short fall set it back as " + metalBack + " of 64 plate cells (" + scrapBack + " scrap, " + settled.w.Chunks.Count + " still moving" + (settled.w.Chunks.Count > 0 ? ": speed " + settled.w.Chunks[0].vel + " spin " + settled.w.Chunks[0].omega + " calm " + settled.w.Chunks[0].calm + " at " + settled.w.Chunks[0].pos : "") + ") and a long one broke it into " + grit + " cells of snow (" + plates + " plates left whole)");

        // rock is held by the wall behind: with its pillar gone it stays where it is
        var shelf = new World(64, 48, 5); shelf.Fill(0, 0, 0, 63, 3, 0, Mat.Rock); shelf.Fill(30, 4, 0, 32, 24, 0, Mat.Rock); shelf.Fill(16, 25, 0, 47, 30, 0, Mat.Rock);
        shelf.WakeAll();
        for (int sy = 4; sy <= 24; sy += 3) shelf.Carve(World.Center(31, sy, 0), 3 * World.S, 11);
        bool moved = false; for (int t = 0; t < 120; t++) { shelf.Step(); shelf.Roll(1 / 30f); moved |= shelf.Chunks.Count > 0; }
        Add("held", !moved && shelf.Get(20, 27, 0) == Mat.Rock && shelf.Get(44, 27, 0) == Mat.Rock && shelf.Get(31, 10, 0) != Mat.Rock, "a rock slab whose pillar was blasted away stays put (moved " + moved + ")");

        var pit = new World(40, 40, 3);                     // a blast in a sand pit: the sand is thrown out and comes back down as cells
        pit.Fill(0, 0, 0, 39, 0, 0, Mat.Hull); pit.Fill(0, 0, 0, 0, 39, 0, Mat.Hull); pit.Fill(39, 0, 0, 39, 39, 0, Mat.Hull); pit.Fill(10, 1, 0, 29, 6, 0, Mat.Sand);
        pit.Throw(World.Center(20, 3, 0), 6 * World.S, 6);
        int thrown = pit.Flyers.Count;
        for (int i = 0; i < 200 && pit.Flyers.Count > 0; i++) pit.Fly(1 / 60f);
        int back = 0; for (int px = 1; px < 39; px++) for (int py = 1; py < 40; py++) if (pit.Get(px, py, 0) == Mat.Sand) back++;
        Add("thrown", thrown > 10 && pit.Flyers.Count == 0 && back >= 120 - 2, "a blast threw " + thrown + " sand cells, all came down (" + pit.Flyers.Count + " in the air) and " + back + " of 120 are back in the grid");

        // the cylinder: x wraps, so what straddles the seam behaves as one thing
        var cyl = new List<string>();
        World Ring(int rw, int rh) { var c = new World(rw, rh, 5) { wrap = true }; c.Fill(0, 0, 0, rw - 1, 0, 0, Mat.Hull); return c; }
        var rg = Ring(40, 40); rg.Set(-1, 5, 0, Mat.Rock);
        if (rg.Get(39, 5, 0) != Mat.Rock || rg.Get(79, 5, 0) != Mat.Rock || rg.Get(-41, 5, 0) != Mat.Rock) cyl.Add("cells do not repeat every W");
        rg = Ring(40, 40); rg.Set(0, 20, 0, Mat.Sand); rg.Set(39, 20, 0, Mat.Sand); Run(rg, 80);
        if (rg.Get(0, 1, 0) != Mat.Sand || rg.Get(39, 1, 0) != Mat.Sand) cyl.Add("sand does not fall on both sides of the seam");
        rg = Ring(40, 30); rg.Fill(10, 1, 0, 10, 8, 0, Mat.Hull); rg.Fill(30, 1, 0, 30, 8, 0, Mat.Hull); rg.Fill(0, 1, 0, 1, 6, 0, Mat.Water); Run(rg, 400);
        int west = 0, all = 0; for (int wx = 0; wx < 40; wx++) for (int wy = 1; wy < 30; wy++) if (rg.Get(wx, wy, 0) == Mat.Water) { all++; if (wx >= 30) west++; }
        if (all != 12 || west < 3) cyl.Add("water does not run across the seam (" + west + " of " + all + " cells came over)");
        rg = Ring(60, 40); rg.Fill(0, 1, 0, 2, 5, 0, Mat.Rock); rg.Fill(-6, 6, 0, 9, 8, 0, Mat.Rust);          // a brittle slab on a rock pillar, across the seam
        rg.WakeAll(); rg.Carve(World.Center(1, 3, 0), 3 * World.S, 11);
        bool slabMoved = false; for (int t = 0; t < 600; t++) { rg.Step(); rg.Roll(1 / 30f); slabMoved |= rg.Chunks.Count > 0; }
        int plate = Count(rg, Mat.Rust);
        if (!slabMoved || rg.Chunks.Count > 0 || plate < 44 || rg.Get(0, 7, 0) == Mat.Rust) cyl.Add("a slab across the seam fell as one piece (moved " + slabMoved + ", " + plate + " plate cells left of 48)");

        Add("props", Game.PropsCheck(out string propNote), propNote);
        Add("decor", Game.DecorCheck(out string decorNote), decorNote);

        var fall = new World(40, 60, 9) { wrap = true };      // water falling across the seam, read by both copies of the rule
        fall.Fill(0, 0, 0, 39, 0, 0, Mat.Hull);
        for (int fx = -6; fx < 6; fx++) for (int fy = 40; fy < 52; fy++) fall.Set(fx, fy, 0, Mat.Water);
        int apart = 0, streaks = 0;
        for (int i = 0; i < 30; i++) { fall.Step(); apart += fall.CopiesDiffer(ref streaks); }
        Add("copies", apart == 0 && streaks > 0, "the jobs' copy of Get and Streak answers as the plain one (" + apart + " differences, " + streaks + " streak cells)");

        // the loading screen: the build waits until it has been drawn
        bool ran = false; game.quiet = false;
        game.Generate(() => ran = true);
        game.quiet = true;
        bool held = !ran;
        yield return new WaitForEndOfFrame();
        var banner = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(path), "loading.png"), banner.EncodeToPNG()); Destroy(banner);
        for (int i = 0; i < 4; i++) yield return null;
        Add("loading", held && ran, "the level is built after the loading screen is drawn (waited " + held + ", built " + ran + ")");

        var pool = new World(20, 20, 1);                    // what the terrain shaders are told about a pool and a fall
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

        // every layer, three times over: a walkable way from the landing to the exit, its own materials, and a vault
        bool Reach(World rw, Vector3 pa, Vector3 pb) => game.Reachable(pa, pb);
        // how alike two maps are: the share of open cells they have in common (1 means the same caves in the same places)
        bool[] Open(World ow)            // inside the ground only: the open sky above every strip is the same
        {
            var o = new bool[ow.W * ow.H]; int top = World.C(game.Depth - 6);
            for (int y = World.C(4.5f); y < top; y++) for (int x = 0; x < ow.W; x++) o[y * ow.W + x] = !ow.Blocks(x, y, 0);      // above the goal strip, the same on every map
            return o;
        }
        // overlap beyond what two unrelated maps of the same openness would share by chance: 0 unrelated, 1 identical
        float Alike(bool[] a, bool[] b)
        {
            int both = 0, any = 0, na = 0, nb = 0;
            for (int i = 0; i < a.Length; i++) { if (a[i]) na++; if (b[i]) nb++; if (a[i] && b[i]) both++; if (a[i] || b[i]) any++; }
            float pa = (float)na / a.Length, pb = (float)nb / a.Length, chance = pa * pb / (pa + pb - pa * pb), iou = any == 0 ? 1 : (float)both / any;
            return (iou - chance) / (1 - chance);
        }
        var tight = new List<string>();
        var liquidNotes = new List<int>();
        var maps = new List<string>();
        var alike = new List<float>();
        const int Tile = 160, Big = 300;                                   // the planetoids are drawn square: a small tile per seed, a big one per kind
        var variety = new Color32[Tile * 10 * Tile * 4];
        game.rebuilds = 0;
        // only level 1 (the virgin asteroid) is under review for now; --all-levels brings the other kinds and layers back
        int reviewed = Arg("--all-levels") != null ? 10 : 1;
        // each of the ten kinds is built on purpose (at a layer it can appear in) and the first of each is drawn; the sheet holds all ten
        void Picture(World pw, Color32[] pix, int stride, int ox, int oy, int tw, int th, int step)
        {
            th = Mathf.Min(th, pw.H / step);                 // the strip is wider than it is deep
            for (int gy = 0; gy < th; gy++) for (int gx = 0; gx < tw; gx++)
            {
                var cc = World.Info[(int)pw.Get(gx * step, gy * step, 0)].color;
                pix[(oy + gy) * stride + ox + gx] = pw.Get(gx * step, gy * step, 0) == Mat.Air ? new Color32(8, 8, 14, 255) : new Color32((byte)(cc.r * 255), (byte)(cc.g * 255), (byte)(cc.b * 255), 255);
            }
        }
        var kindLayer = new[] { 0, 1, 1, 2, 1, 1, 0, 2, 2, 3 };           // asteroid, derelict, mine, brittle, reactor, wreck, comet, biodome, geode, foundry
        var marker = new (Mat m, int n)[] { (Mat.Air, 0), (Mat.Glass, 20), (Mat.Ore, 200), (Mat.Ice, 2000), (Mat.RadOre, 20), (Mat.Metal, 3000), (Mat.Ice, 2000), (Mat.Moss, 100), (Mat.Crystal, 300), (Mat.Lava, 100) };
        var folder = Path.GetDirectoryName(path);
        int loose = 0, cuts = 0, built = 0;                                // landmarks that had to stand loose in a hall; plugged shortcuts; builds counted
        var sheet = new Color32[Big * 5 * Big * 2]; int hard = 0;
        for (int k = 0; k < reviewed; k++)
        {
            bool[] prevOpen = null;
            for (int again = 0; again < 4; again++)
            {
                game.forceKind = k; game.depth = kindLayer[k]; game.LoadLevel();
                var lw = game.world; string label = Game.KindNames[k] + " (layer " + (kindLayer[k] + 1) + ")";
                var open = Open(lw);
                if (prevOpen != null)
                {
                    float al = Alike(prevOpen, open); alike.Add(al);
                    if (al > .6f) maps.Add(label + " repeats itself: two seeds overlap " + Mathf.RoundToInt(al * 100) + "% beyond chance");
                }
                prevOpen = open;
                Picture(lw, variety, Tile * 10, k * Tile, (3 - again) * Tile, Tile, Tile, Mathf.CeilToInt(lw.W / (float)Tile));
                if (Count(lw, Mat.Bedrock) < 200) maps.Add(label + " has no hard rock"); else hard++;
                if (!Reach(lw, p.pos, game.ExitPos)) maps.Add(label + " has no way to the exit");
                int wet = 0, adrift = 0;
                for (int lx = 0; lx < lw.W; lx++) for (int ly = 8 * 15; ly < lw.H - 1; ly++)
                {
                    if (World.Info[(int)lw.Get(lx, ly, 0)].kind != Kind.Liquid) continue;
                    wet++; if (lw.Get(lx, ly - 1, 0) == Mat.Air) adrift++;
                }
                if (adrift > wet / 50 + 20) tight.Add(label + " (" + adrift + " of " + wet + " liquid cells hang in the air)");
                liquidNotes.Add(wet);
                if (!Roomy(lw, p.pos, game.ExitPos, out float got)) tight.Add(label + " (" + Mathf.RoundToInt(got * 100) + "% of the way down)");
                if (Count(lw, Mat.Glass) == 0) maps.Add(label + " has no vault or crate");
                if (marker[k].n > 0 && Count(lw, marker[k].m) < marker[k].n) maps.Add(label + " lacks " + marker[k].m);
                if (k == 0) foreach (var ct in game.LevelCreatures()) if (ct != EnemyType.Mite && ct != EnemyType.Drifter && ct != EnemyType.Spitter) maps.Add(label + " holds a creature a first level should not: " + ct.name);
                if (game.landmark == null) maps.Add(label + " has no landmark");
                else if (game.landmark.EndsWith("(loose)")) loose++;
                cuts += game.shortcuts; built++;
                if (again == 0)
                {
                    var tex = new Texture2D(lw.W / 2, lw.H / 2); var px = new Color32[tex.width * tex.height];
                    Picture(lw, px, tex.width, 0, 0, tex.width, tex.height, 2);
                    tex.SetPixels32(px); File.WriteAllBytes(Path.Combine(folder, "map-" + k + "-" + Game.KindNames[k].Replace(' ', '-').ToLowerInvariant() + ".png"), tex.EncodeToPNG());
                    Picture(lw, sheet, Big * 5, (k % 5) * Big, (1 - k / 5) * Big, Big, Big, Mathf.CeilToInt(lw.W / (float)Big));
                }
            }
        }
        var sheetTex = new Texture2D(Big * 5, Big * 2); sheetTex.SetPixels32(sheet);
        File.WriteAllBytes(Path.Combine(folder, "maps-overview.png"), sheetTex.EncodeToPNG());
        var varTex = new Texture2D(Tile * 10, Tile * 4); varTex.SetPixels32(variety);           // one column per kind, four seeds each
        File.WriteAllBytes(Path.Combine(folder, "maps-variety.png"), varTex.EncodeToPNG());
        alike.Sort();
        float meanAlike = 0; foreach (var al in alike) meanAlike += al / alike.Count;
        game.forceKind = -1;                                               // and what a run really gets: a random kind for each layer
        for (int d = 0; d < (reviewed == 10 ? 4 : 1); d++)
            for (int again = 0; again < 3; again++)
            {
                game.depth = d; game.LoadLevel();
                if ((d == 0) != (game.mapKind == MapKind.Asteroid)) maps.Add("layer " + (d + 1) + " is a " + Game.KindNames[(int)game.mapKind] + ": the virgin asteroid is the first level and only that");
                if (!Reach(game.world, p.pos, game.ExitPos)) maps.Add("layer " + (d + 1) + " (" + Game.KindNames[(int)game.mapKind] + ") has no way to the exit");
            }
        Add("maps", maps.Count == 0, (maps.Count == 0 && reviewed == 1 ? "level 1 only: a walkable way to the goal line, hard rock, its landmark and its own creatures in four seeds" : maps.Count == 0 ? "ten kinds of planetoid (" + Mathf.RoundToInt(game.Depth) + " m deep), four seeds each, and a random kind on every layer: a walkable way from the landing to the goal line, hard rock in all " + hard + ", and a glass-fronted vault or crate in each" : "failed: " + string.Join("; ", maps))
            + (reviewed == 1 ? "" : "; every kind holds its landmark (" + loose + " of 40 had to stand loose in a hall) and the " + built + " levels share " + cuts + " plugged shortcuts"
            + "; decor columns hung on solid cells and how many later building cut away (cut/hung), by kind: " + DecorAudit()
            + "; two maps of one kind overlap " + Mathf.RoundToInt(meanAlike * 100) + "% beyond chance on average (most " + Mathf.RoundToInt(alike[alike.Count - 1] * 100) + "%); " + game.rebuilds + " levels rebuilt for want of a way down"));

        if (reviewed == 10)
        {
        // modifiers: none on layer 1; each does what it says and still leaves a way to the exit
        var modNotes = new List<string>(); var modBad = new List<string>();
        game.forceKind = (int)MapKind.Derelict;
        game.forceMod = -2; int onLayer1 = 0;
        for (int again = 0; again < 8; again++) { game.depth = 0; game.LoadLevel(); if (game.mod != Mod.None) onLayer1++; }
        if (onLayer1 > 0) modBad.Add("a modifier came up on layer 1");
        foreach (var (md, mname, mlayer) in Game.Mods)
        {
            game.forceMod = (int)md; game.depth = mlayer; game.LoadLevel();
            if (game.mod != md) { modBad.Add(mname + " was not applied"); continue; }
            if (!Reach(game.world, p.pos, game.ExitPos)) modBad.Add(mname + " leaves no way to the exit");
            if (md == Mod.Flooded) { int wet = Count(game.world, Mat.Water); if (wet < 3000) modBad.Add("flooded holds only " + wet + " water"); else modNotes.Add(wet + " water cells flooded"); }
            if (md == Mod.Blackout && game.lightScale >= 1) modBad.Add("blackout did not dim the lamps");
            if (md == Mod.LowGravity && game.gravScale >= 1) modBad.Add("low gravity did not lower gravity");
            if (md == Mod.Tremors) { int gone = game.world.Destroyed; game.Quake(); if (game.world.Destroyed <= gone) modBad.Add("a tremor took nothing out of the ceiling"); else modNotes.Add("a tremor took " + (game.world.Destroyed - gone) + " cells"); }
        }
        game.forceMod = -2; game.forceKind = -1;
        Add("modifiers", modBad.Count == 0, modBad.Count == 0 ? "none on layer 1 (8 builds); flooded, blackout, low gravity and tremors each apply and leave a way down (" + string.Join(", ", modNotes) + ")" : "failed: " + string.Join("; ", modBad));

        // the layer sets the difficulty, whatever the kind: no creature turns up before its layer, and deeper layers hold more of them
        var early = new List<string>(); int shallowCount = 0, deepCount = 0;
        for (int k = 0; k < 10; k++)
            foreach (int d in new[] { 0, 2 })
            {
                game.forceKind = k; game.depth = d; game.LoadLevel();
                var found = game.LevelCreatures();
                if (d == 0) shallowCount += found.Count; else deepCount += found.Count;
                if (k != 0) foreach (var t in found) if (t.minLayer > d && !early.Contains(t.name + " on layer " + (d + 1))) early.Add(t.name + " on layer " + (d + 1));
            }
        game.forceKind = -1;
        Add("layers", early.Count == 0 && deepCount > shallowCount, early.Count == 0
            ? "every kind on layers 1 and 3: only unlocked creatures, " + shallowCount + " creatures on layer 1 against " + deepCount + " on layer 3"
            : "too early: " + string.Join(", ", early));

        }

        // the step runs in blocks on all cores: matter crossing block edges and the seam is neither lost nor doubled
        {
            var bw = new World(400, 200, 7) { wrap = true };
            bw.Fill(0, 0, 0, 399, 3, 0, Mat.Rock);
            for (int ledge = 30; ledge < 400; ledge += 90) bw.Fill(ledge, 60, 0, ledge + 40, 62, 0, Mat.Rock);
            for (int bx = -60; bx < 340; bx++) for (int by = 100; by < 150; by++) bw.Set(bx, by, 0, (bx + 60) / 50 % 2 == 0 ? Mat.Water : Mat.Sand);
            int Matter() { int n = bw.Flyers.Count; for (int x = 0; x < bw.W; x++) for (int y = 0; y < bw.H; y++) { var m = bw.Get(x, y, 0); if (m == Mat.Water || m == Mat.Sand) n++; } return n; }
            int poured = Matter();
            for (int step = 0; step < 500; step++) bw.Step();
            int left = Matter(), neverFell = 0;
            for (int x = 0; x < bw.W; x++) for (int yy = 110; yy < bw.H; yy++) if (bw.Get(x, yy, 0) != Mat.Air) neverFell++;
            if (left != poured) cyl.Add("stepping in blocks turned " + poured + " cells of water and sand into " + left);
            if (neverFell > 0) cyl.Add(neverFell + " cells never fell: a block was not run");
        }

        // the strip is seamless: columns either side of the seam differ no more than any others, and the player walks over it and on
        game.forceKind = (int)MapKind.Asteroid; game.depth = 0; game.LoadLevel();
        var cyw = game.world; float lap = cyw.W * World.S;
        int Diff(int xa, int xb) { int n = 0; for (int dy = 0; dy < cyw.H; dy++) if (cyw.Blocks(xa, dy, 0) != cyw.Blocks(xb, dy, 0)) n++; return n; }
        int seamDiff = Diff(cyw.W - 1, 0), worst = 0, usual = 0; for (int xx = 100; xx < 500; xx += 10) { int dd = Diff(xx, xx + 1); usual += dd; worst = Mathf.Max(worst, dd); } usual /= 40;      // rough walls: some column pairs differ far more than the mean
        if (seamDiff > worst + 6) cyl.Add("the ground has a seam: neighbouring columns differ in " + seamDiff + " cells there, at most " + worst + " elsewhere");
        int sgx = cyw.W - 40, sground = 0; for (int gy = cyw.H - 1; gy > 0; gy--) if (cyw.Blocks(sgx, gy, 0)) { sground = gy; break; }
        cyw.Fill(sgx, sground - 3, 0, sgx + 79, sground, 0, Mat.Rock); cyw.Fill(sgx, sground + 1, 0, sgx + 79, sground + 30, 0, Mat.Air);
        p.pos = new Vector3((sgx + 4) * World.S, (sground + 1) * World.S + .05f, p.pos.z); p.vel = Vector3.zero;
        yield return Seconds(.3f);
        input.move = new Vector2(1, 0);
        for (float t = 0; t < 2.5f && p.pos.x < lap + 1.5f; t += Mathf.Min(Time.deltaTime, 1f / 30)) yield return null;
        input.move = Vector2.zero;
        yield return Seconds(.3f);
        float camGap = Mathf.Abs(game.cam.transform.position.x - p.pos.x);
        if (p.pos.x < lap + 1f || !p.onGround || camGap > 9) cyl.Add("walking over the seam stopped at x " + p.pos.x.ToString("0.0") + " of " + lap.ToString("0.0") + " (ground " + p.onGround + ", camera " + camGap.ToString("0.0") + " m off)");
        Add("cylinder", cyl.Count == 0, cyl.Count == 0 ? "cells repeat every lap; sand, water and a slab on a pillar behave across the seam; the ground meets itself (" + seamDiff + " cells differ at the seam, " + usual + " elsewhere); the player walks over it with the camera following" : "failed: " + string.Join("; ", cyl));

        Add("headroom", tight.Count == 0, tight.Count == 0 ? "a way 2.6 m wide or more leads from the landing to the goal line on every map, and its liquids rest (cells per map: " + string.Join(", ", liquidNotes) + ")" : "wrong on: " + string.Join(", ", tight));

        // swimming, as in Noita: the body floats part under, and pressing down dives
        {
            var sw = game.world; int px = World.C(p.pos.x), py = World.C(p.pos.y) + 4;
            for (int sx = px - 20; sx <= px + 20; sx++) for (int sy = py - 45; sy <= py + 30; sy++)
                sw.Set(sx, sy, 0, sx <= px - 19 || sx >= px + 19 || sy <= py - 44 ? Mat.Hull : sy <= py - 6 ? Mat.Water : Mat.Air);
            float top = (py - 5) * World.S;
            p.pos = new Vector3((px + .5f) * World.S, (py - 4) * World.S, p.pos.z); p.vel = Vector3.zero;
            input.move = Vector2.zero; input.jump = input.jumpDown = input.crouch = false;
            yield return Seconds(4);
            float under = top - p.pos.y; bool stood = p.onGround;
            input.crouch = true; yield return Seconds(1.5f); input.crouch = false;
            float dived = top - p.pos.y;
            Add("swim", under > .4f && under < 1.3f && !stood && dived > under + .4f, "floats with " + under.ToString("0.00") + " m of 1.7 under water (standing " + stood + "), dives to " + dived.ToString("0.00") + " m");
        }

        // a piece that settles over the player puts them out of it instead of holding them
        {
            var bw = game.world; var at = p.pos; int px = World.C(at.x), py = World.C(at.y);
            for (int sx = px - 4; sx <= px + 4; sx++) for (int sy = py + 12; sy <= py + 30; sy++) bw.Set(sx, sy, 0, Mat.Rock);
            yield return Seconds(1);
            Add("unstuck", !p.Collides(bw, p.pos), "rock set over the player's upper body: they end up clear of it, " + Vector3.Distance(at, p.pos).ToString("0.00") + " m away");
        }

        // the debug room: every material is there, its plating outlives all of them, and the gun sprays
        {
            var keptFlask = p.flasks[0];
            game.LoadLab();
            var lab = game.world;
            var counts = new int[64]; void Tally() { System.Array.Clear(counts, 0, 64); for (int x = 0; x < lab.W; x++) for (int y = 0; y < lab.H; y++) counts[(int)lab.Get(x, y, 0)]++; }
            Tally(); var absent = new List<Mat>(); foreach (Mat m in System.Enum.GetValues(typeof(Mat))) if (counts[(int)m] == 0) absent.Add(m);
            int plating = counts[(int)Mat.Hull];
            input.move = Vector2.zero; input.jump = input.fire = false;
            yield return Seconds(8);
            Tally(); int eaten = plating - counts[(int)Mat.Hull], gases = counts[(int)Mat.Methane];
            yield return new WaitForEndOfFrame();
            var shot = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(path), "lab.png"), shot.EncodeToPNG()); Destroy(shot);
            void Shoot(string name) { var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(path), name), t.EncodeToPNG()); Destroy(t); }
            game.state = State.Matter; yield return null; yield return new WaitForEndOfFrame(); Shoot("lab-menu.png"); game.state = State.Playing;
            var home = p.pos; p.pos = new Vector3(20, lab.H * World.S - 6, p.pos.z); p.vel = Vector3.zero; yield return Seconds(1.5f); yield return new WaitForEndOfFrame(); Shoot("lab-gas.png"); p.pos = home; p.vel = Vector3.zero; yield return Seconds(.5f);
            var gun = p.flasks[0]; gun.mat = Mat.Sand; int labSand = counts[(int)Mat.Sand];
            game.aimAt = p.pos + new Vector3(4, 3); input.fire = true; yield return Seconds(1); input.fire = false; yield return Seconds(1);
            Tally(); int sprayed = counts[(int)Mat.Sand] - labSand;
            // setting off the things in the room that go bang: one tank is one blast, and no frame may stall
            { int lit = 0; var one = new World(40, 30, 3); one.TankLit = at => lit++; one.Fill(5, 5, 0, 24, 19, 0, Mat.Tank); one.Ignite(10, 10, 0);
              var told = new List<string> { "a lit tank of 300 cells blew " + lit + " time(s)" }; bool smooth = lit == 1;
              foreach (var what in new[] { Mat.Tank, Mat.O2Tank, Mat.CryoTank, Mat.Hydrazine, Mat.Thermite })
              {
                  int bx = -1, by = -1; for (int cx = 0; cx < lab.W && bx < 0; cx++) for (int cy = 0; cy < lab.H; cy++) if (lab.Get(cx, cy, 0) == what) { bx = cx; by = cy; break; }
                  if (bx < 0) { told.Add(what + " already gone"); continue; }
                  if (World.Info[(int)what].flammable) lab.Ignite(bx, by, 0); else game.Explode(World.Center(bx, by, 0), 1, 0, 11, 0, null);
                  float slowest = 0; for (int f = 0; f < 90; f++) { float t0 = Time.realtimeSinceStartup; yield return null; slowest = Mathf.Max(slowest, Time.realtimeSinceStartup - t0); }
                  smooth &= slowest < .25f; told.Add(what + " slowest frame " + Mathf.RoundToInt(slowest * 1000) + " ms");
              }
              Add("bursts", smooth, string.Join(", ", told)); }
            game.DebugJump(1, -1, true);
            Add("debug-room", absent.Count == 0 && eaten == 0 && gases > 500 && sprayed > 50 && gun.gun && p.flasks[0] == keptFlask && !game.inLab,
                "missing: " + (absent.Count == 0 ? "none" : string.Join(", ", absent)) + "; plating lost in 8 s: " + eaten + "; methane still caged: " + gases + "; the gun sprayed " + sprayed + " cells of sand; flask given back " + (p.flasks[0] == keptFlask));
        }

        // level 1: loose rock hangs from the cave ceilings; a dart near the root of a spike brings down what is under the break,
        // the stub stays on the ceiling and a lantern at the tip goes out
        {
            game.forceKind = (int)MapKind.Asteroid; game.depth = 0; game.LoadLevel(); game.forceKind = -1;
            var lw = game.world; int spikes = game.hangers.Count, lanterns = game.LanternCount;
            int Hung(int cx, int from, int to) { int n = 0; for (int x = cx - 4; x <= cx + 4; x++) for (int y = from; y < to; y++) if (lw.Get(x, y, 0) == Mat.LooseRock) n++; return n; }
            var said = spikes + " spikes, " + lanterns + " lanterns"; bool fell = false;
            if (spikes > 0)
            {
                var at = game.hangers[0];
                int below = Hung(at.x, at.y - 34, at.y - 11), stub = Hung(at.x, at.y - 1, at.y + 3);
                void Snap(string name) { var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(path), name), t.EncodeToPNG()); Destroy(t); }
                bool immortal = game.godMode; game.godMode = true;
                var stand = World.Center(at.x - 30, at.y - 30, 0); p.pos = new Vector3(stand.x, stand.y, p.pos.z); p.vel = Vector3.zero; p.flight = p.flightMax;
                yield return Seconds(1); yield return new WaitForEndOfFrame(); Snap("hang-before.png");
                lw.Carve(World.Center(at.x, at.y - 6, 0), .3f, 8, 0, false, 4e5f);
                yield return Seconds(.25f); yield return new WaitForEndOfFrame(); Snap("hang-after.png");
                game.godMode = immortal;
                lw.WakeAll(); for (int k = 0; k < 90; k++) { lw.Step(); lw.Roll(1f / 60); }
                int stays = Hung(at.x, at.y - 1, at.y + 3), left = Hung(at.x, at.y - 34, at.y - 11);
                fell = below > 30 && left < below / 5 && stays > 0 && game.LanternCount < lanterns;
                said += "; under the break " + below + " cells, " + left + " after; stub " + stub + " -> " + stays + "; lanterns lit " + game.LanternCount;
            }
            Add("hanging", spikes > 0 && lanterns > 0 && fell, said);
        }

        // the prototype simulation (Matter.cs): water levels out, slag boils it and crusts, a blast and a falling body throw it
        {
            var said = new List<string>(); bool fine = true;
            void Check(bool ok, string what) { said.Add((ok ? "" : "NOT ") + what); fine &= ok; }
            Matter Tank(int w, int h) { var t = new Matter(w, h, 5); for (int x = 0; x < w; x++) t.Set(x, 0, Mat.Hull); for (int y = 0; y < h; y++) { t.Set(0, y, Mat.Hull); t.Set(w - 1, y, Mat.Hull); } return t; }
            void Pool(Matter t, Mat what, int x0, int y0, int x1, int y1) { for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) t.Set(x, y, what); }
            int Highest(Matter t, Mat what, int x0, int x1) { for (int y = t.H - 1; y >= 0; y--) for (int x = x0; x <= x1; x++) if (t.Get(x, y) == what) return y; return 0; }
            var flat = Tank(80, 70); Pool(flat, Mat.Water, 1, 1, 20, 30); for (int k = 0; k < 500; k++) flat.Step();
            Check(flat.Count(Mat.Water) == 600 && Highest(flat, Mat.Water, 1, 78) < 16, "a column of water levels out (" + Highest(flat, Mat.Water, 1, 78) + " high, " + flat.Count(Mat.Water) + " of 600)");
            var hot = Tank(60, 60); Pool(hot, Mat.Lava, 1, 1, 58, 4); Pool(hot, Mat.Water, 10, 20, 50, 30); int steam = 0; for (int k = 0; k < 240; k++) { hot.Step(); steam = Mathf.Max(steam, hot.Count(Mat.Steam)); }
            Check(steam > 30 && hot.Count(Mat.Basalt) > 10, "slag boils water and crusts over (" + steam + " steam, " + hot.Count(Mat.Basalt) + " basalt)");
            var bang = Tank(100, 90); Pool(bang, Mat.Water, 1, 1, 98, 15); for (int k = 0; k < 60; k++) bang.Step();
            int was = Highest(bang, Mat.Water, 30, 70); bang.Blast(50, 8, 25); float push = bang.Pressure(50, 8); int crest = was; for (int k = 0; k < 40; k++) { bang.Step(); crest = Mathf.Max(crest, Highest(bang, Mat.Water, 1, 98)); }
            Check(crest > was + 12 && push > 3, "a blast throws the pool up " + (crest - was) + " cells with a pressure of " + push.ToString("0"));
            var dive = Tank(100, 90); Pool(dive, Mat.Water, 1, 1, 98, 20); for (int k = 0; k < 60; k++) dive.Step();
            int level = Highest(dive, Mat.Water, 1, 98), poured2 = dive.Count(Mat.Water), top = level;
            for (int k = 0; k < 40; k++) { int fy = Mathf.Max(3, 45 - k * 2); dive.Body(46, fy, 54, fy + 24, 0, -2); dive.Step(); top = Mathf.Max(top, Highest(dive, Mat.Water, 1, 98)); }
            Check(top > level + 6 && dive.Count(Mat.Water) == poured2, "a body diving in splashes " + (top - level) + " cells up and loses none");

            game.LoadPhysicsRoom();
            var room = game.matter; game.godMode = true;
            void Shot(string name) { var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(path), name), t.EncodeToPNG()); Destroy(t); }
            yield return Seconds(2.5f); yield return new WaitForEndOfFrame(); Shot("room.png");
            int surfaceWas = Highest(room, Mat.Water, 130, 265);
            p.pos = new Vector3((24 + 232) * World.S, (24 + 110) * World.S, p.pos.z); p.vel = Vector3.zero;
            int splash = surfaceWas; float slowest = 0;
            for (int f = 0; f < 90; f++) { float t0 = Time.realtimeSinceStartup; yield return null; slowest = Mathf.Max(slowest, Time.realtimeSinceStartup - t0); splash = Mathf.Max(splash, Highest(room, Mat.Water, 130, 265)); if (f == 38) { yield return new WaitForEndOfFrame(); Shot("room-splash.png"); } }
            Check(splash > surfaceWas + 5, "jumping in the pool raises a splash of " + (splash - surfaceWas) + " cells");
            game.aimAt = new Vector3((24 + 330) * World.S, (24 + 20) * World.S, p.pos.z); input.kick = true;
            yield return Seconds(.25f); yield return new WaitForEndOfFrame(); Shot("room-blast.png");
            var clock = new System.Diagnostics.Stopwatch(); clock.Start(); for (int k = 0; k < 60; k++) room.Step(); clock.Stop();
            Check(clock.Elapsed.TotalMilliseconds / 60 < 8, "one step of the room takes " + (clock.Elapsed.TotalMilliseconds / 60).ToString("0.0") + " ms (slowest frame " + Mathf.RoundToInt(slowest * 1000) + " ms)");
            game.godMode = false; game.DebugJump(1, -1, true);
            Check(game.matter == null, "leaving drops the prototype");
            Add("physics-room", fine, string.Join("; ", said));
        }

        // the debug panel's jump: straight to layer 4 as a foundry, then to the deck after layer 2, alive each time
        p.dead = true; game.state = State.Dead;
        game.DebugJump(3, (int)MapKind.Foundry, false);
        bool toLevel = game.depth == 3 && game.mapKind == MapKind.Foundry && !game.InDeck && game.state == State.Playing && !p.dead && game.forceKind == -1;
        game.DebugJump(1, -1, true);
        bool toDeck = game.depth == 1 && game.InDeck && game.state == State.Playing;
        Add("debug-jump", toLevel && toDeck, "debug panel jump: layer 4 foundry " + (toLevel ? "ok" : "wrong") + ", deck after layer 2 " + (toDeck ? "ok" : "wrong"));

        exitCode = report.steps.TrueForAll(s => s.passed) ? 0 : 1;
        File.WriteAllText(path, JsonUtility.ToJson(report, true));
    }
}
