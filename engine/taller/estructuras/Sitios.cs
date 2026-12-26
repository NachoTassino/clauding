using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Core;
using Engine;

// The structures, each made by dice within its own numbers: how long, how many crates, which light, who is in it. For now only to be looked at: what furnishes them is drawn, it is not yet an object
public sealed class Sitios
{
    sealed class Pic { public int w, h, ax, ay; public Color32[] p; }
    static Dictionary<string, List<Pic>> pics;
    struct Deco { public Pic pic; public int x, y; public bool flip; }
    static readonly List<Deco> decos = new(); static byte[] walls; static int bx, by; const int BW = 2000, BH = 1100; static readonly bool[] stands = Core.Material.All.Select(m => m.kind == Kind.Static || m.kind == Kind.Powder).ToArray();

    readonly App a; readonly System.Random d; readonly int cx, cy, seed; public readonly List<string> says = new(); public static Vector2? look; public static int zoom = 1; public static bool flows;      // whether what is liquid settles
    float F(float lo, float hi) => lo + (hi - lo) * (float)d.NextDouble(); int I(int lo, int hi) => d.Next(lo, hi + 1); bool Yes(float p) => d.NextDouble() < p; T Any<T>(params T[] l) => l[d.Next(l.Length)];

    static void Load()
    {
        pics = new(); string dir = Path.Combine(AppContext.BaseDirectory, "sitios"); foreach (var l in File.ReadAllLines(Path.Combine(dir, "objetos.txt"))) { var s = l.Split('|'); if (s.Length < 5) continue; var t = Texture2D.Load(Path.Combine(dir, s[0] + ".png")); string kind = s[0][..s[0].LastIndexOf('-')]; if (!pics.TryGetValue(kind, out var list)) pics[kind] = list = new(); list.Add(new Pic { w = t.width, h = t.height, ax = int.Parse(s[3]), ay = int.Parse(s[4]), p = t.GetPixels32() }); }
    }

    public Sitios(App a, int cx, int cy, int seed, bool open)
    {
        if (pics == null) Load(); this.a = a; this.cx = cx; this.cy = cy; this.seed = seed; d = new System.Random(seed); decos.Clear(); bx = cx - BW / 2; by = cy - BH / 2; walls = new byte[BW * BH];
        foreach (var b in a.bodies.list.ToArray()) a.bodies.Remove(b); a.actors.Forget(_ => true); a.hunted = false; if (open) return;
        for (int y = by; y < by + BH; y++) for (int x = bx; x < bx + BW; x++) { float v = Skin.Value(x, y, 210, 120, seed + 3) + (Skin.Value(x, y, 24, 20, seed + 4) - .5f) * .16f; a.grid.Found(x, y, v < .2f ? Mat.Dirt : v > .76f ? Mat.Granite : Mat.Rock); }
    }
    bool Stands(int x, int y) => !a.grid.In(x, y) || stands[a.grid.mat[y * a.grid.W + x]];
    int Floor(int x, int y) { for (int n = 0; n < 500 && !Stands(x, y - 1); n++) y--; for (int n = 0; n < 200 && Stands(x, y); n++) y++; return y; }
    int Roof(int x, int y) { for (int n = 0; n < 500 && !Stands(x, y); n++) y++; return y; }
    float Rough(float x, float y, float by) => ((Skin.Value(x, y, 57, 47, seed) - .5f) * 34 + (Skin.Value(x, y, 21, 18, seed + 1) - .5f) * 9 + (Skin.Value(x, y, 7, 7, seed + 2) - .5f) * 3) * by;
    // opened where it is less than nothing; what is seen behind it, if somebody built it
    void Dig(int x0, int y0, int x1, int y1, Func<float, float, float> of, float rough, Mat back = Mat.Air) { for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) if (of(x, y) + Rough(x, y, rough) < 0) { a.grid.Found(x, y, Mat.Air); if (back != Mat.Air) Wall(x, y, back); } }
    void Wall(int x, int y, Mat m) { int u = x - bx, v = y - by; if (u >= 0 && v >= 0 && u < BW && v < BH) walls[v * BW + u] = (byte)m; }
    void Fill(int x0, int y0, int x1, int y1, Mat m) { for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) a.grid.Found(x, y, m); }
    void Room(int x0, int y0, int x1, int y1, Mat of, int thick, Mat back) { Fill(x0 - thick, y0 - thick, x1 + thick, y1 + thick, of); Fill(x0, y0, x1, y1, Mat.Air); for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) Wall(x, y, back); }
    static Func<float, float, float> Way(float ax, float ay, float zx, float zy, float r) => (x, y) => { float ux = zx - ax, uy = zy - ay, t = Mathf.Clamp01(((x - ax) * ux + (y - ay) * uy) / (ux * ux + uy * uy)), dx = x - ax - ux * t, dy = y - ay - uy * t; return Mathf.Sqrt(dx * dx + dy * dy) - r; };
    void Tunnel(float ax, float ay, float zx, float zy, float r, float rough, Mat back = Mat.Air) => Dig((int)(Mathf.Min(ax, zx) - r - 25), (int)(Mathf.Min(ay, zy) - r - 25), (int)(Mathf.Max(ax, zx) + r + 25), (int)(Mathf.Max(ay, zy) + r + 25), Way(ax, ay, zx, zy, r), rough, back);
    // a coat of something over the edge of what is open
    void Coat(int x0, int y0, int x1, int y1, Mat m, float least, float most, Func<int, int, bool> where = null, bool below = false)
    {
        int R = (int)most, w = x1 - x0 + 1, h = y1 - y0 + 1; var far = new float[w * h]; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) far[y * w + x] = Stands(x0 + x, y0 + y) ? 99 : 0;
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { int i = y * w + x; if (x > 0) far[i] = Mathf.Min(far[i], far[i - 1] + 1); if (y > 0 && !below) far[i] = Mathf.Min(far[i], far[i - w] + 1); }
        for (int y = h - 1; y >= 0; y--) for (int x = w - 1; x >= 0; x--) { int i = y * w + x; if (x < w - 1 && !below) far[i] = Mathf.Min(far[i], far[i + 1] + 1); if (y < h - 1) far[i] = Mathf.Min(far[i], far[i + w] + 1); }
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { float f = far[y * w + x]; if (f > 0 && f < least + (most - least) * Skin.Value(x0 + x, y0 + y, 26, 22, seed + 9) && (where == null || where(x0 + x, y0 + y)) && a.grid.Get(x0 + x, y0 + y) is Mat.Rock or Mat.Dirt or Mat.Granite && f < 90 && (where == null || where(x0 + x, y0 + y)) && f <= least + (most - least) * Skin.Value(x0 + x, y0 + y, 26, 22, seed + 9)) a.grid.Found(x0 + x, y0 + y, m); }
    }
    void Vein(int x, int y, int r, Mat m) { for (int v = -r; v <= r; v++) for (int u = -r * 2; u <= r * 2; u++) { float f = Mathf.Sqrt(u * u / 4f + v * v) / r + (Skin.Value(x + u, y + v, 13, 9, seed + 12) - .5f) * 1.5f; if (f < .62f && Stands(x + u, y + v) && a.grid.Get(x + u, y + v) is Mat.Rock or Mat.Dirt or Mat.Granite && f < .62f) a.grid.Found(x + u, y + v, m); } }

    int Many(string kind) => pics[kind].Count;
    Pic P(string kind, int n) => pics[kind][n < 0 ? d.Next(pics[kind].Count) : n % pics[kind].Count];
    void Put(string kind, int n, int x, int y, bool? flip = null) => decos.Add(new Deco { pic = P(kind, n), x = x, y = y, flip = flip ?? Yes(.5f) });
    // on the ground under (x, y), as low as the lowest of what is under it, but never deep in it
    void Set(string kind, int n, int x, int y, bool? flip = null)
    {
        // (not upon another: the nearest place there is for it on the same ground)
        var p = P(kind, n); int near = Floor(x, y); bool Free(int u) { foreach (var (q, w, f) in taken) if (Math.Abs(q - u) < (w + p.w) * .42f && Math.Abs(f - near) < 40) return false; int g = Floor(u, y); return Math.Abs(g - near) < 26 && !Stands(u, g + p.h * 2 / 3); }
        for (int k = 0; k < 90; k++) { int u = x + (k % 2 == 0 ? k : -k) * 2; if (Free(u)) { x = u; break; } } taken.Add((x, p.w, near));
        int least = int.MaxValue, mid = Floor(x, y); foreach (float k in new[] { -.3f, 0, .3f }) least = Math.Min(least, Floor(x + (int)(p.w * k), Math.Max(y, mid + 6))); decos.Add(new Deco { pic = p, x = x, y = Math.Max(least, mid - 5), flip = flip ?? Yes(.5f) });
    }
    readonly List<(int x, int w, int f)> taken = new();
    // from the roof: its upper edge a little into it
    void Hang(string kind, int n, int x, int y, bool? flip = null) { var p = P(kind, n); int r = Roof(x, y); decos.Add(new Deco { pic = p, x = x, y = r + 3 - (p.ay + p.h), flip = flip ?? Yes(.5f) }); }
    bool Lamp(string name, int x, int y) { var p = Prop.Any(name); if (p.mount == Prop.Mount.None) y = Floor(x, y) + 8; return a.bodies.Hang(new Vector2(x, y), p) != null; }
    void Thing(Prop p, int x, int y) => a.bodies.Drop(new Vector2(x, Floor(x, y) + 11), p);
    void Who(string id, int x, int y, bool flies = false) { var t = ActorType.Of(id); var c = a.actors.Add(t, new Vector2(x, flies ? y : Floor(x, y) + 1)); if (c != null) { c.facing = Yes(.5f) ? 1 : -1; c.state = Actor.State.Rests; c.age = d.Next(400); } }
    void Crates(int x, int y, int many) { for (int i = 0; i < many; i++) { int u = x + (i % 3) * 22 - 10 * (many > 1 ? 1 : 0) + I(-2, 2); if (Yes(.55f)) a.bodies.Drop(new Vector2(u, Floor(x, y) + 11 + i / 3 * 21), Prop.Crate); else if (i < 3) Set("caja-metal", -1, u, y, false); } }
    void Loot(int x, int y, int gun, int modules) { if (gun >= 0) Set("arma", gun, x, y); for (int i = 0; i < modules; i++) Set("modulo", -1, x + 13 + i * 10, y); }

    // ---- 1. The escape pod, on the surface
    public void Capsula(int v)
    {
        int dir = Yes(.5f) ? 1 : -1, len = I(120, 290), deep = I(9, 22), x1 = cx + dir * (len / 2 - 60), x0 = x1 - dir * len; int Top(int x) { int y = cy + 260; while (y > cy - 400 && !Stands(x, y - 1)) y--; return y; }
        var tops = new Dictionary<int, int>(); for (int x = cx - 800; x <= cx + 800; x++) tops[x] = Top(x); int R(float t) => (int)(deep * Mathf.Pow(t, .7f));
        for (int x = Math.Min(x0, x1) - 60; x <= Math.Max(x0, x1) + 60; x++)
        {
            float t = (x - x0) * dir / (float)len; int y = tops[x]; float cut = t < 0 ? 0 : t <= 1 ? deep * Mathf.Pow(t, .7f) + (Skin.Value(x, 0, 11, 9, seed) - .5f) * 5 : deep * (1 - (t - 1) * len / 34); if (cut > 0) { for (int k = 0; k < cut; k++) a.grid.Found(x, y - 1 - k, Mat.Air); int coat = 2 + (int)(5 * Skin.Value(x, 0, 17, 9, seed + 5)) + (t > .8f ? 3 : 0); for (int k = 0; k < coat; k++) a.grid.Found(x, y - 1 - (int)cut - k, Mat.Bronze); }
            else if (t > 1) { int up = (int)(15 * Mathf.Exp(-Mathf.Pow(((t - 1) * len - 44) / 16, 2)) + 4 * Skin.Value(x, 0, 9, 9, seed + 6)); for (int k = 0; k < up; k++) a.grid.Found(x, y + k, Mat.Dirt); }
        }
        int kind = (seed / 3 + v) % 4; bool open = kind % 2 == 0; Set("capsula", kind, x1 - dir * 12, cy + 200, dir < 0); if (Yes(.75f)) Set("tobera", -1, x0 + dir * (int)(len * F(.15f, .5f)), cy + 200); if (open) Set("asiento", -1, x1 + dir * I(70, 130), cy + 200);
        int bits = I(3, 9); for (int i = 0; i < bits; i++) Set("resto", -1, x0 + dir * (int)(len * F(-.1f, .85f)), cy + 200); 
        int away = open ? I(66, 130) : I(62, 84), ex = x1 + dir * away; Set("ingeniero", open ? I(1, 5) : Any(0, 5, 7), ex, cy + 200); if (away > 80) for (int k = 50; k < away; k += 24) if (Yes(.7f)) Put("mancha", Any(0, 1), x1 + dir * k, Floor(x1 + dir * k, cy + 200) - 9); Loot(ex + dir * I(24, 40), cy + 200, v == 0 ? 0 : I(0, 3), I(0, 2)); if (Yes(.6f)) Set("mochila", -1, ex - dir * 18, cy + 200); if (Yes(.6f)) Set("caja-herramientas", -1, ex + dir * 62, cy + 200); if (Yes(.5f)) Set("linterna", -1, ex - dir * 30, cy + 200);
        if (Yes(.7f)) Lamp("Baliza de aterrizaje", x0 + dir * I(-40, 20), cy + 160); if (Yes(.5f)) Lamp("Barra luminosa", ex + dir * 14, cy + 200); Crates(x0 + dir * (len / 3), cy + 200, I(0, 2));
        int far = x1 + dir * I(170, 230); string who; switch (v % 3) { case 0: Who("segador", far, cy + 200); who = "un segador"; break; case 1: { int n = I(5, 8); for (int i = 0; i < n; i++) Who("acaro", far + i * 26 * dir - 60, cy + 200); who = n + " ácaros"; break; } default: { int n = I(3, 4); for (int i = 0; i < n; i++) Who(i == 0 ? "sabueso_alfa" : "sabueso", far + i * 40 * dir - 40, cy + 200); who = n + " sabuesos"; break; } }
        says.Add($"zanja de {len} celdas, {(open ? "abierta" : "cerrada")}, {bits} restos, {who}");
    }

    // ---- 2. The mine
    public void Mina(int v)
    {
        int len = new[] { I(860, 1000), I(1180, 1340), I(1420, 1560) }[(seed + v) % 3], x0 = cx - len / 2, x1 = cx + len / 2, h = 58, steps = I(0, 2), y = cy - 28; bool steel = Yes(.4f); var cuts = new List<(int x, int y)> { (x0, y) }; for (int i = 0; i < steps; i++) { int at = x0 + (int)(len * ((i + 1f) / (steps + 1)) + F(-60, 60)); y += Any(-1, 1) * I(12, 24); cuts.Add((at, y)); }
        int Base(int x) { int b = cuts[0].y; for (int i = 1; i < cuts.Count; i++) { float t = Mathf.Clamp01((x - cuts[i].x + 45) / 90f); b += (int)((cuts[i].y - cuts[i - 1].y) * t); } return b; }
        // the ways that come into it, from where they fall on him
        var shafts = new List<int>(); int many = I(3, 5); for (int i = 0; i < many; i++) { int sx = x0 + 110 + (int)((len - 220) * ((i + F(.2f, .8f)) / many)), lean = Yes(.45f) ? 0 : I(-110, 110), far = I(110, 190); bool up = Yes(.72f); shafts.Add(sx); int b = Base(sx); if (up) Tunnel(sx, b + 40, sx + lean, b + h + far, 15, .28f); else Tunnel(sx, b + 10, sx + lean, b - far, 15, .28f); if (Yes(.5f)) Tunnel(sx + lean, up ? b + h + far : b - far, sx + lean + Any(-1, 1) * I(60, 120), (up ? b + h + far : b - far) + I(-20, 20), 24, .5f); if (lean == 0 && up && Yes(.8f)) Put("escalera", -1, sx - 6, b + h - 4); if (up) for (int k = 0; k < 2; k++) Hang("tela", I(2, 4), sx + I(-6, 6), b + h - 6); if (!up) { Put("pasarela", 3, sx, b - 2, Yes(.5f)); } else Set("huesos", -1, sx + I(-20, 20), b + 20); }
        Dig(x0 - 10, cy - 130, x1 + 10, cy + 150, (x, yy) => { int b = Base((int)x); return Mathf.Max(Mathf.Max(b - yy, yy - b - h), Mathf.Max(x0 - x, x - x1)); }, .10f, Mat.Solder);
        for (int x = x0; x <= x1; x++) { int b = Base(x); bool hole = shafts.Exists(s => Math.Abs(s - x) < 15 && !Stands(s, b - 14)); if (!hole) for (int k = 1; k < 7; k++) if (!Stands(x, b - k)) a.grid.Found(x, b - k, Mat.Rock); for (int k = 0; k < 5; k++) if (Stands(x, b + k)) a.grid.Found(x, b + k, Mat.Air); }
        bool left = Yes(.5f); int end = left ? x0 : x1, mouth = left ? x1 : x0, o = left ? 1 : -1; Tunnel(mouth, Base(mouth) + 28, mouth + o * 160, Base(mouth) + 28 + I(-30, 40), 30, .7f);
        for (int x = x0 + 30; x < x1 - 20; x += 60) if (!Yes(.08f)) Put("riel", Yes(.7f) ? 0 : -1, x, Base(x) - 1, false);
        int every = I(74, 112), broken = 0, lit = 0; for (int x = x0 + I(20, 50); x < x1 - 20; x += every + I(-8, 8)) { int b = Base(x); if (Math.Abs(b - Base(x + 20)) + Math.Abs(b - Base(x - 20)) > 3) continue; bool near = shafts.Exists(s => Math.Abs(s - x) < 60); if (steel) Put("puntal-acero", near ? 2 : -1, x, b); else Put("puntal", near && Yes(.6f) ? I(3, 4) : I(0, 2), x, b); if (Yes(.4f) && !near) Put("tablas", -1, x + every / 2, b + h - 5); }
        for (int x = x0 + 60; x < x1 - 30; x += I(84, 118)) { int b = Base(x); bool near = shafts.Exists(s => Math.Abs(s - x) < 70); if (near || Yes(.12f)) { broken++; if (Yes(.5f)) Hang("lampara-rota", Any(0, 1, 3), x, b + 30); else Set("lampara-rota", 2, x, b + 20); } else if (Lamp("Lámpara de mina", x, b + 40)) lit++; if (Yes(.45f)) Put("cable", -1, x + 45, b + h - 17); }
        int carts = I(1, 4); for (int i = 0; i < carts; i++) { int x = x0 + (int)(len * ((i + F(.2f, .8f)) / carts)); if (shafts.Exists(s => Math.Abs(s - x) < 34)) x += 60; Put("vagon", -1, x, Base(x) + 2); }
        int crates = I(2, 6), all = 0; for (int i = 0; i < crates; i++) { int n = I(1, 5); all += n; int x = I(x0 + 60, x1 - 60); if (!shafts.Exists(s => Math.Abs(s - x) < 60)) Crates(x, Base(x) + 20, n); }
        var ore = Any(Mat.Gold, Mat.Copper, Mat.Silver); int veins = I(5, 11); for (int i = 0; i < veins; i++) { int x = I(x0, x1), b = Base(x); Vein(x, Yes(.5f) ? b - I(9, 20) : b + h + I(6, 18), I(8, 17), Yes(.75f) ? ore : Any(Mat.Gold, Mat.Copper, Mat.Silver)); } for (int i = 0; i < 3; i++) Vein(end - o * I(4, 26), Base(end) + I(0, 60), I(10, 18), ore); 
        Set("pila-mineral", ore == Mat.Gold ? Any(0, 4) : ore == Mat.Copper ? 1 : 2, end + o * 26, Base(end) + 20); Set("herramienta", 3, end + o * 60, Base(end) + 20, left); for (int i = 0; i < I(2, 5); i++) { int x = I(x0 + 40, x1 - 40); Set("herramienta", I(0, 2), x, Base(x) + 20); } for (int i = 0; i < I(1, 4); i++) { int x = I(x0 + 40, x1 - 40); Set("pila-mineral", -1, x, Base(x) + 20); }
        Set("cartel-mina", -1, mouth - o * 44, Base(mouth) + 20, false); if (Yes(.6f)) { int x = mouth - o * I(90, 150); Set("ventilador", -1, x, Base(x) + 20, false); for (int k = 0; k < I(2, 5); k++) { int u = x - o * (40 + k * 62); Put("conducto", v % 2, u, Base(u) + h - 15, false); } }
        int bugs = 0; foreach (int s in shafts) { int n = I(1, 3); for (int i = 0; i < n; i++) { Who(Yes(.8f) ? "acaro" : Any("acaro_acido", "acaro_chispa"), s + I(-12, 12), Base(s) + (Stands(s, Base(s) - 14) ? 30 : -60)); bugs++; } } if (Yes(.7f)) { int x = shafts[0] + 34; Set("ingeniero", -1, x, Base(x) + 20); Set("arma", -1, x + 26, Base(x) + 20); }
        says.Add($"{len} celdas de largo, {lit} luces y {broken} rotas, {many} pozos, {carts} vagonetas, {(steel ? "puntales de acero" : "puntales de madera")}, {(ore == Mat.Gold ? "oro" : ore == Mat.Copper ? "cobre" : "plata")}, {bugs} ácaros");
    }

    // ---- 3. The nest
    public void Nido(int v)
    {
        bool large = v % 3 != 1; int w = large ? I(500, 680) : I(300, 380), h = large ? I(120, 165) : I(86, 104), ox = cx + I(-60, 60), oy = cy; Dig(ox - w / 2 - 40, oy - h, ox + w / 2 + 40, oy + h, (x, y) => { float dx = Mathf.Abs(x - ox) / (w * .5f), dy = (y - oy) / (h * .5f); float f = dy < 0 ? Mathf.Max(dx * dx * dx, -dy) : Mathf.Sqrt(dx * dx + dy * dy); return (f - 1) * h * .5f; }, .8f);
        int arms = large ? I(3, 4) : 2, n; var ends = new List<(int x, int y)>(); for (int i = 0; i < arms; i++) { int s = i % 2 == 0 ? 1 : -1, ax = ox + s * w / 2 - s * 40, ay = oy - h / 4 + (i > 1 ? h / 2 : 0), zx = ax + s * I(150, 330), zy = ay + I(-40, 50); Tunnel(ax, ay, zx, zy, I(22, 30), .75f); Dig(zx - 90, zy - 60, zx + 90, zy + 60, (x, y) => (Mathf.Sqrt((x - zx) * (x - zx) / 4 + (y - zy) * (y - zy)) - 30), .7f); ends.Add((zx, zy)); }
        var shafts = new List<(int x, int y)>(); int many = large ? I(3, 5) : I(1, 2); for (int i = 0; i < many; i++) { int sx = ox - w / 2 + 50 + (int)((w - 100) * ((i + F(.2f, .8f)) / many)), lean = I(-60, 60), far = I(90, 170); Tunnel(sx, oy, sx + lean, oy + h / 2 + far, I(12, 17), .4f); shafts.Add((sx + lean, oy + h / 2 + far - 20)); }
        Coat(ox - 700, oy - 260, ox + 700, oy + 330, Mat.Zinc, 3, 30, (x, y) => { float f = Mathf.Sqrt(Mathf.Pow((x - ox) / (w * .75f), 2) + Mathf.Pow((y - oy) / (h * 1.25f), 2)); return f + (Skin.Value(x, y, 60, 50, seed + 20) - .5f) * .9f < 1; });
        // columns where one reaches from the ground to the roof
        int cols = 0; for (int k = 0; k < Many("columna"); k++) { int tall = pics["columna"][k].h; for (int t = 0; t < 60; t++) { int x = I(ox - w / 2, ox + w / 2), f = Floor(x, oy), r = Roof(x, f + 2); if (r - f > tall - 9 && r - f < tall + 1) { Put("columna", k, x, f - 2); cols++; break; } } }
        int eggs = large ? I(9, 15) : I(4, 7); for (int i = 0; i < eggs; i++) Set("huevos", -1, ox + (int)(F(-.42f, .42f) * w), oy); int sacks = large ? I(5, 9) : I(2, 4); for (int i = 0; i < sacks; i++) { int x = ox + (int)(F(-.4f, .4f) * w); Hang("saco", -1, x, oy); } int cocoons = large ? I(3, 6) : I(1, 2); for (int i = 0; i < cocoons; i++) { int x = ox + (int)(F(-.36f, .36f) * w); if (Roof(x, oy) - Floor(x, oy) > 90) Hang("capullo", I(0, 2), x, oy); else Set("capullo", I(3, 4), x, oy); }
        int webs = large ? I(8, 13) : I(4, 6); for (int i = 0; i < webs; i++) Hang("tela", I(2, 4), ox + (int)(F(-.5f, .5f) * w), oy); foreach (var (x, y) in ends) { Hang("tela", I(2, 4), x, y); if (Yes(.7f)) Set("huevos", -1, x + I(-20, 20), y); if (Yes(.6f)) Set("huesos", -1, x, y); if (Yes(.5f)) Set("muda", -1, x + 24, y); } for (int i = 0; i < I(3, 6); i++) Set("muda", -1, ox + (int)(F(-.45f, .45f) * w), oy); for (int i = 0; i < I(3, 6); i++) Set("huesos", -1, ox + (int)(F(-.45f, .45f) * w), oy);
        int dead = large ? I(3, 5) : I(1, 2); for (int i = 0; i < dead; i++) { int x = ox + (int)(w * .36f * ((i + F(.1f, .9f)) / dead * 2 - 1)); Set("ingeniero", -1, x, oy); if (i == 0 || Yes(.4f)) Loot(x + 24, oy, i == 0 && large ? 3 : I(0, 2), i == 0 ? 2 : I(0, 1)); if (Yes(.5f)) Set("mochila", -1, x - 24, oy); if (Yes(.35f)) Set("linterna", -1, x + 18, oy); }
        n = I(3, 7); for (int i = 0; i < n; i++) Lamp("Hongos luminosos", ox + (int)(F(-.6f, .6f) * w), oy + I(-20, 40)); if (Yes(.6f)) Lamp("Farol portátil", ox + I(-120, 120), oy);
        int grubs = large ? I(12, 18) : I(5, 8), mites = 0; for (int i = 0; i < grubs; i++) Who("larva", ox + (int)(F(-.42f, .42f) * w), oy); foreach (var (x, y) in shafts) { Who("acaro", x, y); mites++; } foreach (var (x, y) in ends) for (int i = 0; i < I(1, 2); i++) { Who(Yes(.7f) ? "acaro" : Any("acaro_acido", "acaro_chispa"), x + i * 24, y); mites++; } if (large) for (int i = 0; i < 3; i++) { Who("acaro", ox + I(-150, 150), oy); mites++; }
        says.Add($"cámara de {w} x {h}, {arms} túneles y {many} pozos, {eggs} grupos de huevos, {dead} ingenieros, {grubs} larvas, {mites} ácaros");
    }

    // ---- 4. The Company's post
    public void Puesto(int v)
    {
        int w = I(380, 640), h = I(84, 104), x0 = cx - w / 2, y0 = cy - 40, x1 = x0 + w; bool two = v % 3 == 1 || Yes(.3f); int top = two ? h + 76 : h; Tunnel(x0 - 300, y0 + 30, x0, y0 + 30, 34, .8f); if (v % 3 != 2) Tunnel(x1, y0 + 30, x1 + 300, y0 + 44, 34, .8f); Room(x0, y0, x1, y0 + top, Mat.Nickel, 9, Mat.Nickel); Fill(x0 - 9, y0, x0 - 1, y0 + 56, Mat.Air); if (v % 3 != 2) Fill(x1 + 1, y0, x1 + 9, y0 + 56, Mat.Air);
        if (two) { int gap = Yes(.5f) ? x0 + 40 : x1 - 90; Fill(x0, y0 + h, x1, y0 + h + 6, Mat.Nickel); Fill(gap, y0 + h, gap + 50, y0 + h + 6, Mat.Air); Put("escalera", 1, gap + 25, y0 + h - 48, false); Put("escalera", 1, gap + 25, y0, false); }
        int yy = y0 + 20, up = y0 + h + 20; Set("sacos-arena", -1, x0 - 46, yy + 10); Set("barricada", -1, x0 + 34, yy); if (v % 3 != 2) { Set("sacos-arena", -1, x1 + 50, yy + 10); Set("barricada", -1, x1 - 34, yy); }
        // what is in it, one beside another in an order of its own
        var of = new List<(string k, int n, int w)> { ("taquilla", -1, 38), ("generador", -1, 46), ("mesa", -1, 40), ("bandera", -1, 22), ("caja-metal", -1, 34) }; if (h > 60) of.Add(("antena", -1, 34)); if (Yes(.6f)) of.Add(("taquilla", -1, 36)); if (Yes(.6f)) of.Add(("caja-metal", 2, 34)); if (Yes(.5f)) of.Add(("bandera", -1, 22)); if (Yes(.5f)) of.Add(("tablero", -1, 24)); if (w > 520) { of.Add(("mesa", -1, 40)); of.Add(("caja-metal", -1, 28)); of.Add(("sacos-arena", 0, 44)); } for (int i = of.Count - 1; i > 0; i--) { int j = d.Next(i + 1); (of[i], of[j]) = (of[j], of[i]); }
        int at = x0 + 62, put = 0; bool below = true; foreach (var (k, m, wide) in of) { if (at + wide > x1 - 60) { if (!two || !below) break; below = false; at = x0 + 100; } Set(k, m, at + wide / 2, below ? yy : up, false); at += wide + I(2, 20); put++; } Crates(I(x0 + 90, x1 - 90), yy, I(2, 5)); Loot(x0 + (int)(w * F(.4f, .7f)), two ? up : yy, I(1, 3), I(1, 2));
        string lamp = Any("Panel de techo", "Tubo de techo", "Foco industrial"); int off = 0; for (int x = x0 + 50; x < x1 - 20; x += I(84, 124)) { if (Yes(.2f)) { off++; Hang("lampara-rota", 3, x, y0 + h - 14); } else Lamp(lamp, x, y0 + h - 14); if (two && Yes(.8f)) Lamp(lamp, x + 20, y0 + top - 12); } Lamp("Luz de emergencia", x0 + 8, y0 + 74); if (Yes(.7f)) Lamp("Reflector de obra", x0 - 84, y0 + 20); Put("cable", -1, x0 + w / 2, y0 + h - 14); if (Yes(.6f)) { Put("mancha", I(0, 1), I(x0 + 60, x1 - 60), y0 + 20); Set("ingeniero", -1, I(x0 + 60, x1 - 60), yy); }
        int men = I(3, 5); for (int i = 0; i < men; i++) Who(i == 0 && Yes(.6f) ? Any("soldado_escopeta", "soldado_quimico") : Yes(.5f) ? "soldado" : "recluta", x0 + 50 + (int)((w - 100) * ((i + F(.2f, .8f)) / men)), two && Yes(.4f) ? up : yy); Who("torreta", x0 + 74, yy); if (Yes(.5f)) Who("vigia", cx + I(-60, 60), y0 + 62, true); if (v % 3 == 2) Who("torreta", x1 - 60, yy);
        says.Add($"{w} celdas de ancho, {(two ? "dos pisos" : "un piso")}, {(v % 3 != 2 ? "dos entradas" : "una entrada")}, {put} muebles, {off} luces rotas, {men} soldados y {(v % 3 == 2 ? 2 : 1)} torreta{(v % 3 == 2 ? "s" : "")}");
    }

    // ---- 5. The scavengers' camp
    public void Campamento(int v)
    {
        int w = I(340, 620), h = I(110, 160), oy = cy; Dig(cx - w / 2 - 40, oy - h, cx + w / 2 + 40, oy + h, (x, y) => { float dx = Mathf.Abs(x - cx) / (w * .5f), dy = (y - oy) / (h * .5f); float f = dy < 0 ? Mathf.Max(dx * dx * dx * dx, -dy * 1.3f) : Mathf.Sqrt(dx * dx + dy * dy); return (f - 1) * h * .5f; }, .55f); Tunnel(cx - w / 2 + 20, oy - h * .18f, cx - w / 2 - 260, oy - h * .18f + I(-30, 40), 27, .8f); if (Yes(.7f)) Tunnel(cx + w / 2 - 20, oy - h * .18f, cx + w / 2 + 260, oy - h * .18f + I(-30, 40), 27, .8f); if (Yes(.5f)) Tunnel(cx + I(-80, 80), oy, cx + I(-120, 120), oy + h + 90, 20, .5f);
        int X(float t) => cx + (int)(w * .5f * t); int fires = w > 500 ? 2 : 1; for (int i = 0; i < fires; i++) Set("fogata", -1, X(fires == 1 ? F(-.15f, .15f) : i == 0 ? F(-.4f, -.2f) : F(.2f, .4f)), oy, false); int tents = w > 520 ? I(3, 4) : w > 420 ? I(2, 3) : I(1, 2); var spots = new List<float> { -.68f, -.42f, .3f, .56f, .72f }; for (int i = 0; i < tents; i++) { int k = d.Next(spots.Count); Set("carpa", -1, X(spots[k] + F(-.04f, .04f)), oy); spots.RemoveAt(k); }
        int heaps = I(1, 3); for (int i = 0; i < heaps; i++) Set("chatarra", -1, X(Any(-1, 1) * F(.3f, .84f)), oy); Set("totem", -1, X(-.86f), oy); if (Yes(.7f)) Set("totem", -1, X(.86f), oy); if (Yes(.4f)) Set("totem", -1, X(F(-.2f, .2f)), oy); int rags = I(2, 6); for (int i = 0; i < rags; i++) { int x = X(F(-.7f, .7f)); Hang("trapos", -1, x, oy + 10); } int loot = I(1, 4); for (int i = 0; i < loot; i++) Set("botin", -1, X(F(-.65f, .65f)), oy); Crates(X(F(-.5f, .5f)), oy, I(2, 6)); Loot(X(F(-.3f, .5f)), oy, I(0, 3), I(1, 3)); if (Yes(.6f)) Set("huesos", -1, X(F(-.4f, .4f)), oy); if (Yes(.4f)) Set("vagon", 4, X(F(-.6f, .6f)), oy); if (Yes(.5f)) Set("ingeniero", -1, X(F(-.6f, .6f)), oy); if (Yes(.5f)) Set("caja-metal", -1, X(F(-.6f, .6f)), oy);
        for (int i = 0; i < I(1, 3); i++) Lamp("Farol portátil", X(F(-.7f, .7f)), oy); if (Yes(.5f)) Lamp("Guirnalda de lamparitas", X(F(-.4f, .4f)), oy + 20); int men = w > 500 ? I(5, 7) : I(3, 4); for (int i = 0; i < men; i++) Who(Yes(.6f) ? "carronero" : "saqueador", X((i + F(.1f, .9f)) / men * 1.5f - .75f), oy);
        says.Add($"{w} celdas de ancho, {tents} carpa{(tents > 1 ? "s" : "")}, {fires} fogata{(fires > 1 ? "s" : "")}, {heaps} pila{(heaps > 1 ? "s" : "")} de chatarra, {loot} botines, {men} carroñeros");
    }

    // ---- 6. The cave in
    public void Derrumbe(int v)
    {
        int len = I(420, 700), x0 = cx - len / 2, y = cy, tilt = I(-30, 30), plug = I(80, 190), px = cx + I(-30, 60), pocket = I(56, 100); Tunnel(x0 - 160, y - tilt, px + plug / 2 + pocket, y + tilt, I(26, 34), .7f); Dig(px - plug, y - 60, px + plug, y + 170, (x, yy) => Mathf.Sqrt(Mathf.Pow((x - px) / 1.1f, 2) + Mathf.Pow(yy - y - 30, 2)) - plug * .42f, .9f); if (v % 3 == 1) Tunnel(px, y + 40, px + I(-40, 40), y + 260, 17, .5f);
        // a heap that shuts the way, steep in the middle: what is loose first, and stones of all sizes in it
        int half = plug / 2 + 26, tall = Math.Min(Roof(px, y) - Floor(px, y) + 6, 96); int Top(int x) { float u = Mathf.Abs(x - px) / (float)half; return Floor(px, y) + (int)(tall * (1 - Mathf.Pow(u, 2.4f)) + (Skin.Value(x, 0, 19, 9, seed + 30) - .5f) * 16); } var tops = new Dictionary<int, int>(); for (int x = px - half; x <= px + half; x++) tops[x] = Top(x); int foot = Floor(px, y);
        for (int x = px - half; x <= px + half; x++) for (int q = foot - 60; q < tops[x]; q++) if (!Stands(x, q)) a.grid.Set(x, q, Skin.Value(x, q, 15, 10, seed + 31) > .6f ? Mat.Soil : Mat.Gravel);
        int stones = 0; for (int i = 0; i < plug / 2; i++) { int r = (int)(4 + 14 * Mathf.Pow(F(0, 1), 1.8f)), x = px + (int)(F(-.92f, .92f) * half), y_ = foot + (int)(F(0, 1) * (tops[Math.Clamp(x, px - half, px + half)] - foot)); if (a.grid.Get(x, y_) is not (Mat.Gravel or Mat.Soil)) continue; var m = Any(Mat.Rock, Mat.Rock, Mat.Granite, Mat.Dirt); float k = F(0, 6); for (int q = -r - 4; q <= r + 4; q++) for (int p = -r - 4; p <= r + 4; p++) { float an = Mathf.Atan2(q, p), e = Mathf.Sqrt(p * p + q * q * 1.35f) / (r * (1 + .16f * Mathf.Sin(an * 3 + k) + .1f * Mathf.Sin(an * 5 + k * 2))); if (e < 1 && a.grid.Get(x + p, y_ + q) is Mat.Gravel or Mat.Soil or Mat.Air && e < 1) a.grid.Found(x + p, y_ + q, m); } stones++; } shown = (px, foot + tall / 2, half);
        Set("derrumbe", -1, px - plug / 2 - I(10, 26), y + 10); Set("derrumbe", -1, px - plug / 2 - I(60, 110), y); if (Yes(.7f)) Set("puntal", I(3, 4), px - plug / 2 - 60, y); if (Yes(.5f)) Set("puntal", I(0, 2), px - plug / 2 - 150, y); int beams = I(1, 3); for (int i = 0; i < beams; i++) Put("tablas", 2, px - plug / 2 - I(0, 90), Floor(px - plug / 2 - 30, y) + I(2, 9));
        int ex = px + plug / 2 + pocket / 2 + 4; Set("ingeniero", v % 3 == 0 ? 5 : v % 3 == 1 ? 3 : 7, ex, y + tilt / 2, false); Loot(ex + 22, y + tilt / 2, I(0, 3), I(0, 1)); Set("linterna", -1, ex - 26, y + tilt / 2, true); a.bodies.Hang(new Vector2(ex - 6, Floor(ex - 6, y + tilt / 2) + 8), Prop.Any(v % 3 == 1 ? "Barra luminosa" : "Farol portátil")); if (Yes(.6f)) Set("mochila", -1, ex - 14, y + tilt / 2); if (Yes(.6f)) Set("caja-herramientas", -1, px - plug / 2 - 130, y); if (Yes(.6f)) Set("herramienta", I(0, 2), px - plug / 2 - 40, y); if (Yes(.4f)) Set("cartel-mina", 3, px - plug / 2 - 180, y, false); if (Yes(.5f)) Set("vagon", -1, px - plug / 2 - 200, y);
        if (Yes(.6f)) Lamp("Lámpara de mina", px - plug / 2 - 210, y); string who = "nadie"; if (v % 3 == 1) { for (int i = 0; i < 3; i++) Who("acaro", px + I(-20, 20), y + 200); who = "3 ácaros arriba"; } else if (v % 3 == 2) { Who("golem", px - plug / 2 - 130, y); who = "un gólem"; } else { Who("infectado", px - plug / 2 - 250, y); Who("infectado", px - plug / 2 - 220, y); who = "2 infectados"; }
        says.Add($"tapón de {plug} celdas con {stones} piedras, hueco de {pocket}, {(v % 3 == 1 ? "con chimenea" : "sin chimenea")}, {who}");
    }

    // ---- 7. The flooded store
    public void Deposito(int v)
    {
        int w = I(420, 720), h = I(150, 200), x0 = cx - w / 2, x1 = x0 + w, y0 = cy - h / 2, deep = I(34, 84); var liquid = new[] { Mat.Water, Mat.Acid, Mat.Oil }[v % 3]; var of = v % 2 == 0 ? Mat.Brass : Mat.Lead; int door = y0 + 92; Tunnel(x0 - 260, door + 28, x0, door + 28, 28, .8f); bool other = Yes(.6f); if (other) Tunnel(x1, door + 28, x1 + 260, door + 28, 28, .8f); Room(x0, y0, x1, y0 + h, of, 11, v % 2 == 0 ? Mat.Lead : Mat.Brass); Fill(x0 - 11, door, x0 - 1, door + 54, Mat.Air); if (other) Fill(x1 + 1, door, x1 + 11, door + 54, Mat.Air); if (Yes(.7f)) Tunnel(cx + I(-120, 120), y0 + h - 6, cx + I(-160, 160), y0 + h + 90, 17, .7f);
        // what one walks on, over it
        Fill(x0, door - 5, x0 + I(24, 60), door - 1, of); if (other) Fill(x1 - I(24, 60), door - 5, x1, door - 1, of); int spans = 0; for (int x = x0 + 60; x < x1 - 60; x += 64) if (!Yes(.24f)) { Put("pasarela", -1, x + 20, door - 3, false); Fill(x - 12, door - 3, x + 52, door - 2, Mat.Metal); spans++; }
        int tanks = w > 560 ? I(3, 5) : I(2, 3); for (int i = 0; i < tanks; i++) Put("tanque", -1, x0 + 40 + (int)((w - 80) * ((i + F(.25f, .75f)) / tanks)), y0, false); for (int x = x0 + 30; x < x1 - 20; x += 60) { if (Yes(.8f)) Put("canio", I(0, 2), x, y0 + h - 16, false); } int falls = I(1, 4); for (int i = 0; i < falls; i++) Put("canio", I(3, 5), I(x0 + 20, x1 - 30), y0 + h - 60); Put("bomba", -1, I(x0 + 40, x1 - 40), y0, false); if (Yes(.6f)) Put("bomba", -1, I(x0 + 40, x1 - 40), y0, false); for (int i = 0; i < I(1, 3); i++) Put("tablero", -1, I(x0 + 30, x1 - 30), door + 8, false); Hang("cable", 1, I(x0 + 60, x1 - 60), y0 + h - 20);
        int barrels = I(2, 7); for (int i = 0; i < barrels; i++) a.bodies.Drop(new Vector2(I(x0 + 24, x1 - 24), y0 + 20 + i % 2 * 26), Any(Prop.Barrel, Prop.Barrel, Prop.Cold, Prop.Acid)); if (liquid != Mat.Acid) for (int i = 0; i < I(1, 4); i++) a.bodies.Drop(new Vector2(I(x0 + 24, x1 - 24), y0 + deep + 10), Prop.Crate);
        for (int y = y0; y < y0 + deep; y++) for (int x = x0; x <= x1; x++) if (a.grid.mat[y * a.grid.W + x] == 0) a.grid.Found(x, y, liquid); flows = liquid == Mat.Water; 
        Set("ingeniero", -1, x0 + 22, door + 10); Loot(other ? x1 - 30 : x1 - I(60, 120), other ? door + 10 : door + 20, I(0, 3), I(1, 3)); int off = 0; for (int x = x0 + 46; x < x1 - 20; x += I(96, 150)) if (Yes(.34f)) { off++; Hang("lampara-rota", 3, x, y0 + h - 24); } else Lamp(v % 2 == 0 ? "Foco industrial" : "Tubo de techo", x, y0 + h - 24); Lamp("Luz de emergencia", x0 + 8, door + 44); string who; if (liquid == Mat.Water) { Who("medusa", cx, y0 + h - 60, true); who = "una medusa"; } else if (liquid == Mat.Acid) { Who("acaro_acido", x0 + 30, door + 8); Who("acaro_acido", x1 - 40, door + 8); who = "2 ácaros corrosivos"; } else { Who("dron_fuego", cx, y0 + h - 50, true); who = "un dron incendiario"; }
        says.Add($"{w} x {h} celdas, {(liquid == Mat.Water ? "agua" : liquid == Mat.Acid ? "ácido" : "petróleo")} hasta {deep}, {tanks} tanques, {spans} pasarelas, {barrels} barriles, {off} luces rotas, {who}");
    }

    // ---- 8. The sealed laboratory
    public void Laboratorio(int v)
    {
        int parts = new[] { 2, 3, 4 }[(seed + v) % 3], h = I(74, 88), y0 = cy - 36, yy = y0 + 20; var wide = new int[parts]; for (int i = 0; i < parts; i++) wide[i] = I(130, 250); int w = wide.Sum() + 22 * parts, x0 = cx - w / 2, x1 = x0 + w; Tunnel(x0 - 260, y0 + 30, x0 - 20, y0 + 30, 32, .8f); Room(x0, y0, x1, y0 + h, Mat.Tin, 10, Mat.Tin); int x = x0, tubes = 0, sick = 0, off = 0; bool power = v % 3 != 1; Fill(x0 - 10, y0, x0, y0 + 57, Mat.Air); 
        for (int i = 0; i < parts; i++)
        {
            Fill(x - 6, y0 + 57, x + 13, y0 + h, Mat.Tin); Put("puerta", i == 0 ? 0 : -1, x + 4, y0, false); int a0 = x + 26, a1 = x + 22 + wide[i], at = a0; int kind = i == 1 ? 0 : i == 0 ? I(1, 2) : I(0, 2);      // 0: what grows in glass, 1: desks, 2: beds
            while (at < a1 - 30) { string k = kind switch { 0 => Yes(.93f) ? "tubo" : "consola", 1 => Yes(.6f) ? "consola" : Yes(.5f) ? "taquilla" : "tablero", _ => Yes(.7f) ? "camilla" : "consola" }; int n = k == "tubo" ? !power && Yes(.6f) ? I(3, 4) : -1 : k == "taquilla" ? 0 : -1, step = k == "tubo" ? 30 : k == "tablero" ? 24 : 42; if (at + step > a1) break; Set(k, n, at + step / 2, yy, false); if (k == "tubo") tubes++; at += step + I(0, 14); }
            for (int q = 0; q < I(1, 3); q++) Put("mancha", -1, I(a0, a1 - 14), y0 + I(6, 34)); if (Yes(.5f)) Set("ingeniero", -1, I(a0, a1 - 10), yy); if (Yes(.5f)) Set("caja-metal", 4, I(a0, a1 - 20), yy, false);
            int lamp = (a0 + a1) / 2; if (power && !Yes(.25f)) { Lamp(Yes(.6f) ? "Tubo de techo" : "Panel de techo", lamp - 30, y0 + h - 12); if (wide[i] > 180) Lamp("Tubo de techo", lamp + 50, y0 + h - 12); } else { off++; Hang("lampara-rota", 3, lamp, y0 + h - 12); Lamp("Luz de emergencia", a0 - 8, y0 + 52); } if (Yes(.4f)) Lamp("Cartel de salida", a0 - 8, y0 + 64); int many = i == 0 ? I(0, 1) : I(1, 3); for (int q = 0; q < many; q++) { Who(Yes(.6f) ? "infectado" : Any("hinchado", "infectado_blindado", "infectado_ardiente"), I(a0 + 8, a1 - 20), yy); sick++; } if (i == parts - 1) Loot(a1 - 40, yy, I(2, 3), I(2, 3)); x += wide[i] + 22;
        }
        says.Add($"{parts} salas, {w} celdas de ancho, {tubes} tubos de cultivo, {(power ? "con luz" : "sin energía")}, {off} salas a oscuras, {sick} infectados");
    }

    public static readonly (string name, int wide, int low, int high, Action<Sitios, int> make)[] All = { ("capsula", 850, -110, 170, (s, v) => s.Capsula(v)), ("mina", 1700, -190, 250, (s, v) => s.Mina(v)), ("nido", 1400, -140, 270, (s, v) => s.Nido(v)), ("puesto", 1160, -90, 190, (s, v) => s.Puesto(v)), ("campamento", 1100, -110, 150, (s, v) => s.Campamento(v)), ("derrumbe", 1000, -90, 200, (s, v) => s.Derrumbe(v)), ("deposito", 1160, -130, 190, (s, v) => s.Deposito(v)), ("laboratorio", 1400, -80, 100, (s, v) => s.Laboratorio(v)) };

    // what is known of it: all that is open, and the edge of the rock about it
    (int x, int y, int r) shown;
    public void Known(Sight sight) { for (int v = -shown.r; v <= shown.r; v += 2) for (int u = -shown.r; u <= shown.r; u += 2) if (u * u + v * v < shown.r * shown.r && a.grid.Get(shown.x + u, shown.y + v) is not Mat.Air) sight.known[(shown.y + v >> 1) * (a.grid.W + 1 >> 1) + (shown.x + u >> 1)] = 225; int W = a.grid.W, w = W + 1 >> 1; for (int y = by; y < by + BH; y += 6) for (int x = bx; x < bx + BW; x += 6) if (!Stands(x, y)) for (int v = -13; v <= 13; v++) for (int u = -13; u <= 13; u++) { int far = u * u + v * v; if (far > 169) continue; int i = ((y >> 1) + v) * w + (x >> 1) + u; byte k = (byte)(far < 60 ? 235 : 235 - (far - 60) * 2); if (i >= 0 && i < sight.known.Length && sight.known[i] < k) sight.known[i] = k; } }

    public static void Draw(App a, Canvas pixels, Glow glow, int from, int to, int low, int top)
    {
        if (walls == null) return; var g = a.grid; int W = g.W;
        for (int y = Math.Max(low, by); y < Math.Min(top, by + BH); y++) for (int x = Math.Max(from, bx); x < Math.Min(to, bx + BW); x++) { byte m = walls[(y - by) * BW + x - bx]; int i = y * W + x; if (m == 0 || g.mat[i] != 0 || g.held[i]) continue; var c = Core_(m, x, y); float k = .34f; pixels[i] = new Color32((byte)(c.r * k), (byte)(c.g * k), (byte)(c.b * k * 1.08f), 255); }
        foreach (var d in decos)
        {
            var p = d.pic; var seen = new HashSet<int>(); for (int v = 0; v < p.h; v++) for (int u = 0; u < p.w; u++)
            {
                var c = p.p[v * p.w + u]; if (c.a < 128) continue; int x = d.x + (d.flip ? -(p.ax + u) - 1 : p.ax + u), y = d.y + p.ay + v; if (!g.In(x, y)) continue; int i = y * W + x; byte m = g.mat[i]; if (stands[m] && !g.held[i] || g.held[i]) continue; bool lit = c.a == 254; if (x >= from && x < to && y >= low && y < top) { c.a = 255; pixels[i] = m == 0 || Core.Material.All[m].kind == Kind.Energy ? c : Color32.Lerp(c, pixels[i], Core.Material.All[m].hides * .72f); }
                if (lit && seen.Add(y / 4 * 8192 + x / 4)) glow.Lamp(x, y, new Vector3(c.r, c.g, c.b) * (1.15f / 255));
            }
        }
    }
    static Color32 Core_(byte m, int x, int y) => App.Colour(m, Skin.At(m, x, y));
}
