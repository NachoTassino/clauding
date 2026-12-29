using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Core;
using Engine;
using Vector2 = Engine.Vector2;

// The level as he plays it: how it is entered, how the window goes along with him (see Level), and the way out of it
public partial class App
{
    internal Level level; internal int seed = 1, floor = 1; bool chosen;      // of the next one that is made: by chance, unless it was asked for (--seed)
    internal Task<Level> coming; int stayed;                          // the one behind the portal, made while he is in this one; and how long he has been here
    const int Z = Cells.Zone; public bool mapped; Texture2D chart; Map charted; Task<Texture2D> charting;
    // where that cell is in the world, and back
    (int x, int y) Corner => level == null ? (0, 0) : (level.zx * Z, level.zy * Z);
    (int x, int y) Here((int x, int y) world) => (world.x - Corner.x, world.y - Corner.y);
    public (int x, int y) Portal => level == null ? (-9999, -9999) : Here(Level.Cell(level.map.portal));

    public void LevelOne()
    {
        if (!chosen && !SelfTest.Wanted) seed = (int)(DateTime.Now.Ticks / 10000 % 1000000); chosen = false; level = coming is { IsCompletedSuccessfully: true, Result: Level l } && l.map.seed == seed && l.number == floor ? l : new Level(new Map(seed), floor); coming = null; stayed = 0; rites.Clear(); rifts.Clear(); level.All(); peoples = () => { Furnish(); if (growing) growing = Layers(int.MaxValue); }; Fit(); endless = false; sight = null; bodies = null; Bring(level.zx, level.zy, Level.Across, Level.Down); pods = new Pods(perks, seed, floor); player = new Player(grid, Home.x, Home.y) { has = perks }; player.Vigor = vigor; player.Whole(999); if (carried is (int, int) was) { player.Whole(was.health - player.Health); player.Gold = was.gold; carried = null; } bodies = new Bodies(grid) { opens = Opens }; var (px, py) = Portal; signs.Add((px, py + 78, "Portal"));
    }
    // what goes by where the window is: the physics keep the places of the world, and what is behind goes with it, slower the larger the level
    void Fit()
    {
        var (x, y) = Corner; PhysicsWorld.Origin = new Vector2(x, y) / CellsPerMetre; Backdrop.At = new Vector2(x, y); Backdrop.Slow = level == null ? Vector2.one : new Vector2((Wide - WideView) / (float)(Map.Wide - WideView), Backdrop.Begins / (level.map.start.y * Map.Point - 228f)); Backdrop.Begun = level == null ? Backdrop.Begins : level.map.start.y * Map.Point - 228; if (level != null) line = level.map.Line * Map.Point - y; Hang();
        // (between two points of the map the ground goes from one to the other)
        Backdrop.Tops = level == null ? null : Enumerable.Range(x, W).Select(c => { float p = (c + .5f) / Map.Point - .5f; int a = Math.Clamp((int)MathF.Floor(p), 0, Map.W - 1), b = Math.Min(Map.W - 1, a + 1); return (int)((Mathf.Lerp(level.map.top[a], level.map.top[b], Mathf.Clamp01(p - a)) + 1) * Map.Point) - y; }).ToArray();
        Sight.Sun(level == null ? null : Enumerable.Range(x, W).Select(c => (level.map.top[Math.Min(Map.W - 1, c / Map.Point)] + 1) * Map.Point - y).ToArray());
    }

    // on which sides of the window the level goes on
    (bool, bool, bool, bool) Opens => level == null ? default : (level.zx > 0, level.zx < Level.ZonesWide - Level.Across, level.zy > 0, level.zy < Level.ZonesHigh - Level.Down);

    // ---- the window goes along
    const int Keeps = 1536, Holds = 1280;                              // cells there always are on each side of him, along and up, where there is level
    // (what furnishes the new part begins some steps after the window went, that has enough of its own to do)
    void Along()
    {
        if (level == null) return; if (growing && steps - shifted > 8) growing = Layers(30); if (++stayed == 120 && !SelfTest.Wanted) coming = Level.Ready(level.map.seed + 1, level.number + 1);
        int dx = player.X > W - Keeps && level.zx < Level.ZonesWide - Level.Across ? 1 : player.X < Keeps && level.zx > 0 ? -1 : 0, dy = player.Y > H - Holds && level.zy < Level.ZonesHigh - Level.Down ? 1 : player.Y < Holds && level.zy > 0 ? -1 : 0;
        if (dx != 0) Move(dx, 0); else if (dy != 0) Move(0, dy); if (steps % 4 == 0) level.Ahead(player.X > W / 2 ? 1 : -1, player.Y > H / 2 ? 1 : -1); if (steps % 30 == 0) Mend();
    }
    // the window to where that cell of the world is in the middle of it, however far
    public void Go(int x, int y) { var (zx, zy) = Level.About(x, y); if (zx != level.zx) Move(zx - level.zx, 0); if (zy != level.zy) Move(0, zy - level.zy); if (growing) growing = Layers(int.MaxValue); }
    int shifted; bool growing;                                                     // there are things of the caves still to put in the window: a few in each step, far out of his sight

    public double moved_;                                             // ms that the last one took, for whoever measures it
    void Move(int dx, int dy)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew(); int ax = Math.Min(Math.Abs(dx), Level.Across), ay = Math.Min(Math.Abs(dy), Level.Down);
        // the columns, or the rows, of zones that leave
        for (int y = 0; y < Level.Down; y++) for (int x = 0; x < Level.Across; x++) if (dx > 0 && x < ax || dx < 0 && x >= Level.Across - ax || dy > 0 && y < ay || dy < 0 && y >= Level.Down - ay) Leave(x, y, true);
        level.zx += dx; level.zy += dy; int cx = dx * Z, cy = dy * Z; var by = new Vector2(cx, cy); Fit();
        Parallel.Invoke(() => grid.Slide(dx, dy), () => sight.Slide(cx, cy), () => glow.Slide(cx, cy)); bodies.Slide(cx, cy); bodies.opens = Opens; actors.Slide(cx, cy); player.Slide(cx, cy); shots.Slide(by, W, H); exhaust.Slide(by); for (int k = 0; k < blown.Count; k++) { var g = blown[k]; g.at -= by; blown[k] = g; } blaze.Slide(by); for (int k = 0; k < rifts.Count; k++) { var f = rifts[k]; f.x -= cx; f.y -= cy; rifts[k] = f; } for (int k = 0; k < flecks.Count; k++) { var f = flecks[k]; f.at -= by; flecks[k] = f; } for (int k = 0; k < waves.Count; k++) { var w = waves[k]; waves[k] = (w.x - cx, w.y - cy, w.r, w.force, w.age); } bolts.Slide(cx, cy);
        if (eye != null) eye -= by; before -= by; after -= by; target -= by; ghost -= by; last = null; anchor = null; measured = null; for (int k = 0; k < signs.Count; k++) signs[k] = (signs[k].x - cx, signs[k].y - cy, signs[k].text); for (int k = 0; k < booms.Count; k++) booms[k] = (booms[k].x - cx, booms[k].y - cy, booms[k].r, booms[k].age);
        if (sketch.Count > 0) { var all = new List<KeyValuePair<(int x, int y), byte>>(sketch); sketch.Clear(); foreach (var s in all) sketch[(s.Key.x - cx, s.Key.y - cy)] = s.Value; }
        if (dx != 0) Bring(dx > 0 ? level.zx + Level.Across - ax : level.zx, level.zy, ax, Level.Down); else Bring(level.zx, dy > 0 ? level.zy + Level.Down - ay : level.zy, Level.Across, ay); drawn = false; Furnish(); shifted = steps; moved_ = clock.Elapsed.TotalMilliseconds;
    }

    // a zone, by its place in the window: what is not as the map has it is kept, with the objects and the creatures that have their middle in it
    void Leave(int x, int y, bool goes)
    {
        int x0 = x * Z, y0 = y * Z; bool In(float a, float b) => a >= x0 && b >= y0 && a < x0 + Z && b < y0 + Z; var gone = bodies.list.FindAll(b => { var m = bodies.Middle(b); return In(m.x, m.y); }); var who = actors.list.FindAll(a => In(a.x, a.y)); byte[] left = null;
        if (gone.Count + who.Count > 0) { var m = new MemoryStream(); var w = new BinaryWriter(m); var corner = new Vector2(x0, y0); bodies.Write(w, gone, corner); actors.Write(w, who, corner); w.Flush(); left = m.ToArray(); }
        // (what is held of them is air in it: before they go, as it is while they are there)
        var cells = grid.WorkedZone(x, y) ? grid.Take(x, y, Level.Room(Cells.Complete)) : null; if (goes) { foreach (var b in gone) bodies.Remove(b); foreach (var a in who) { a.body?.Gone(); actors.list.Remove(a); } } level.Leave(level.zx + x, level.zy + y, cells, sight.Take(x0, y0), left);
    }
    // zones of the world into the window, that has its place for them already
    void Bring(int zx, int zy, int wide, int high)
    {
        for (int y = zy; y < zy + high; y++) for (int x = zx; x < zx + wide; x++) { var cells = level.Bring(x, y); grid.Put(x - level.zx, y - level.zy, cells); Level.Done(cells); sight?.Put((x - level.zx) * Z, (y - level.zy) * Z, level.Seen(x, y)); bodies?.Came((x - level.zx) * Z, (y - level.zy) * Z, Z); }
        if (bodies == null) return; for (int y = zy; y < zy + high; y++) for (int x = zx; x < zx + wide; x++) if (level.Left(x, y, out var mats) is byte[] left) { var r = new BinaryReader(new MemoryStream(left)); var corner = new Vector2((x - level.zx) * Z, (y - level.zy) * Z); bodies.Read(r, mats ?? Same, corner); actors.Read(r, corner); }
    }
    static readonly byte[] Same = Enumerable.Range(0, 256).Select(i => (byte)i).ToArray();

    // ---- the way out
    // the room of the portal is of what nothing breaks: what was broken of it stands again
    void Mend()
    {
        // (which cells they are is worked out apart from the first moment, long before he is near: it takes a fifth of a second)
        if (sealed_ != level.map) { sealed_ = level.map; var m = level.map; seal = Task.Run(() => Sealed(m)); }
        var (px, py) = Portal; if (px < -500 || py < -300 || px > W + 500 || py > H + 300) return; var (cx, cy) = Corner; var s = Site_("portal"); if (s == null) return;
        if (!seal.IsCompleted && !SelfTest.Wanted) return;
        foreach (var (wx, wy) in seal.Result) { int X = wx - cx, Y = wy - cy; if (grid.In(X, Y) && grid.mat[Y * W + X] != (byte)Mat.Sill && !grid.Holds(X, Y) && grid.mat[Y * W + X] != (byte)Mat.Actor) grid.Set(X, Y, Mat.Sill); }
    }
    static List<(int x, int y)> Sealed(Map m)
    {
        var seal = new List<(int, int)>(); var s = m.sites.Find(o => o.kind == "portal"); if (s == null) return seal;
        for (int zy = s.y0 * Map.Point / Z; zy <= (s.y1 + 1) * Map.Point / Z; zy++) for (int zx = s.x0 * Map.Point / Z; zx <= (s.x1 + 1) * Map.Point / Z; zx++) { var all = m.Detail(zx, zy); for (int i = 0; i < Z * Z; i++) if (all[i] == (byte)Mat.Sill) seal.Add((zx * Z + i % Z, zy * Z + i / Z)); Level.Done(all); }
        return seal;
    }
    Map sealed_; Task<List<(int x, int y)>> seal;      // the cells of it, in the world
    Map.Site Site_(string kind) => level?.map.sites.Find(s => s.kind == kind);

    // The veils at its doors: he goes through them, and what he carries, throws or pushes. For whoever else acts they are a wall, and nobody sees through them; and what is shot ends there, from either side
    const int Thick = 6; readonly List<(int x0, int y0, int x1, int y1)> veils = new List<(int, int, int, int)>();
    void Hang() { veils.Clear(); var (cx, cy) = Corner; if (Site_("portal") is Map.Site s) foreach (var (vx, vy) in s.veils) { int x = vx * Map.Point + Map.Point / 2 - cx, y = vy * Map.Point - cy; veils.Add((x - Thick / 2, y - 4, x + Thick / 2, y + 6 * Map.Point + 4)); } }
    public bool Veiled(float x, float y) { foreach (var v in shut) if (x >= v.x0 && x < v.x1 && y >= v.y0 && y < v.y1) return true; foreach (var v in veils) if (x >= v.x0 && x < v.x1 && y >= v.y0 && y < v.y1) return true; return false; }
    // how little those who live here like to be there: nothing far from it, 1 beside the ring. They do not know why; it only makes a way by it seem longer, and none goes there for a walk
    const float Uneasy = 420; public float Dread(float x, float y) { if (level == null) return 0; var (px, py) = Portal; float far = Mathf.Sqrt((x - px) * (x - px) + (y - py - 30) * (y - py - 30)); return far >= Uneasy ? 0 : 1 - far / Uneasy; }
    void Veils()
    {
        foreach (var (x0, y0, x1, y1) in veils)
        {
            if (x1 < 0 || y1 < 0 || x0 >= W || y0 >= H) continue; float near = Mathf.Clamp01(1 - Mathf.Abs(player.X + Player.Wide * .5f - (x0 + x1) * .5f) / 40) * (player.Y > y0 - 30 && player.Y < y1 ? 1 : 0);      // (it opens before him as a curtain does)
            for (int y = Math.Max(0, y0); y < Math.Min(H, y1); y++) for (int x = Math.Max(0, x0 - 1); x < Math.Min(W, x1 + 1); x++)
            {
                if (grid.KindAt(x, y) == Kind.Static && grid.mat[y * W + x] != (byte)Mat.Actor) continue; float u = (x - (x0 + x1) * .5f + .5f) / (Thick * .5f + 1), wave = .5f + .5f * Mathf.Sin(y * .31f - frames * .07f + Mathf.Sin(x * .9f + frames * .031f) * 1.7f), fold = Mathf.Clamp01(1 - Mathf.Abs(u + .45f * Mathf.Sin(y * .13f + frames * .043f))), much = (.28f + .5f * fold * wave + .2f * fold) * (1 - .75f * near);
                var c = Color.Lerp(new Color(.36f, .12f, .62f), new Color(.93f, .78f, 1), fold * wave); int i = y * W + x; c.a = 1; pixels[i] = Color32.Lerp(pixels[i], c, much);
            }
            for (int y = y0 + 6; y < y1; y += 11) if (grid.In((x0 + x1) / 2, y)) glow.Lamp((x0 + x1) / 2, y, new Vector3(.62f, .26f, .95f) * 1.5f);
        }
    }
    public bool AtPortal { get { var (x, y) = Portal; return level != null && !player.Dead && Mathf.Abs(player.X + Player.Wide * .5f - x) < 26 && player.Y > y - 12 && player.Y < y + 50; } }
    // a white point that goes round him, always towards the ring; from nearer than that, upon it
    const float Round = 120; internal Vector2? Pointing(Vector2 he) { if (level == null || player.Dead) return null; var (x, y) = Portal; return he + Vector2.ClampMagnitude(new Vector2(x, y + 33) - he, Round); }
    void Points(float x, float y, int scale)
    {
        if (Pointing(HeAt() + new Vector2(Player.Wide, Player.Tall) * .5f) is not Vector2 at) return; float u = Mathf.Round(x + at.x * scale), v = Mathf.Round(y + (H - at.y) * scale); void Disc(int r, Color c) { GUI.Fill(new Rect(u - r * scale, v - (r - 1) * scale, 2 * r * scale, 2 * (r - 1) * scale), c); GUI.Fill(new Rect(u - (r - 1) * scale, v - r * scale, 2 * (r - 1) * scale, scale), c); GUI.Fill(new Rect(u - (r - 1) * scale, v + (r - 1) * scale, 2 * (r - 1) * scale, scale), c); }
        Disc(3, new Color(0, 0, 0, .45f)); Disc(2, Color.white);
    }
    // through it: another level, further on, with what he carries
    internal void Cross() { carried = (player.Health, player.Gold); run.level = level.number + 1; Enter(level.map.seed + 1, level.number + 1); }
    (int health, int gold)? carried;      // what goes with him to the next, besides what he carries
    void Enter(int which, int number) { Unblown(); bool was = endless; (plan, seed, chosen, floor) = (LevelOne, which, true, number); Reset(); (endless, floor, settled) = (was, 1, -1); GC.Collect(2, GCCollectionMode.Forced, false); }
    // from the start of where he is: the same map as it was, or the room to try things in
    internal void Again() { if (level != null) { if (pods?.taken is Perk p) foreach (var q in pods.given) perks.Drop(q); if (pods != null) for (int k = Pods.Perks_; k < Pods.Most; k++) if (pods.used[k]) vigor -= k == Pods.Heals ? Pods.Whole : Pods.Better; Enter(level.map.seed, level.number); return; } var was = plan; if (was == LevelOne) plan = Station; Reset(); plan = was; }

    // it is no matter, only light: a ring that turns, and what is in it falls inwards
    void Gate(Color32[] _ = null)
    {
        var (px, py) = Portal; if (level == null || px < -60 || py < -60 || px > W + 60 || py > H + 60) return; const int Rx = 17, Ry = 31; int cy = py + Ry + 2; float t = Time.frameCount * .02f;
        for (int v = -Ry - 3; v <= Ry + 3; v++) for (int u = -Rx - 3; u <= Rx + 3; u++)
        {
            int X = px + u, Y = cy + v; if (!grid.In(X, Y)) continue; float a = u / (float)Rx, b = v / (float)Ry, r = Mathf.Sqrt(a * a + b * b); if (r > 1.12f) continue; float turn = Mathf.Atan2(b, a), arms = .5f + .5f * Mathf.Sin(turn * 3 + r * 9 + t * 2.4f), rim = Mathf.Clamp01(1 - Mathf.Abs(r - 1) * 9);
            var c = Color.Lerp(new Color(.10f, .02f, .16f), new Color(.58f, .16f, .72f), arms * r); c = Color.Lerp(c, new Color(.95f, .72f, 1), rim * (.6f + .4f * Mathf.Sin(turn * 5 - t * 5))); int i = Y * W + X; c.a = 1; pixels[i] = Color32.Lerp(pixels[i], c, r > 1 ? rim : .93f);
        }
        for (int k = -2; k <= 2; k++) if (grid.In(px, cy + k * 12)) glow.Lamp(px, cy + k * 12, new Vector3(.75f, .3f, 1) * 2.2f);
    }

    // the whole of it on the screen, with where he is: to try its shape, not for the game
    void Chart()
    {
        if (!mapped || level == null) return; if (charted != level.map) { chart?.Free(); chart = null; charted = level.map; charting = Task.Run(charted.Picture); }
        if (chart == null) { if (!charting.IsCompleted) return; chart = charting.Result; chart.Apply(); }      // (it takes a fifth of a second)
        float high = Screen.height * .78f, wide = high * Map.W / Map.H, x = (Screen.width - wide) / 2, y = 60 * bar.Scale; GUI.Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0, 0, 0, .75f)); GUI.DrawTexture(new Rect(x, y, wide, high), chart);
        Vector2 On(float cx, float cy) => new Vector2(x + cx / Map.Wide * wide, y + (1 - cy / Map.High) * high); var (ox, oy) = Corner; var at = On(player.X + ox, player.Y + oy); GUI.Fill(new Rect(at.x - 5, at.y - 5, 10, 10), new Color(.2f, 1, .3f)); var a = On(ox, oy + H); var b = On(ox + W, oy); foreach (var (p, q) in new[] { (a, new Vector2(b.x, a.y)), (new Vector2(b.x, a.y), b), (b, new Vector2(a.x, b.y)), (new Vector2(a.x, b.y), a) }) GUI.Line(p, q, new Color(.2f, 1, .3f, .8f)); bar.Sign(new Vector2(Screen.width / 2f, y + high + 14), "Mapa " + level.map.seed + "   " + level.Kept + " zonas cambiadas", true);
    }
}
