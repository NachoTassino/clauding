using System;
using System.Collections.Generic;
using System.IO;
using Core;
using Engine;
using Random = Engine.Random;

// What furnishes a place and is not in the grid: it is drawn behind who goes by, over what is behind the room. It rests on the ground or hangs from the roof,
// and falls when that goes; explosions take pieces out of it. Some of it can be taken, and some of it hatches. The drawings are of taller/estructuras, in art/decor: a new one is a picture and its line in decor.txt
public sealed class Deco
{
    public enum How : byte { Rests, Hangs, Fixed, Floats }
    public string kind; public int look, x, y; public bool flip; public How how; public object holds; public bool spent;      // where in the world its foot is; what one gets by taking it; and, of eggs, that nothing is left in them
    public bool[] gone; public int less; internal float vy; internal int own = Random.Range(0, 1000); internal bool loose;      // which of its cells it has lost, and how many
    public bool Altar => kind == "altar";       // what it holds floats over it, and it stays when that is taken
    public Decor.Pic Pic => Decor.Of(kind, look);
}

public static class Decor
{
    // `lights`: one for each four cells to a side where something of it shines
    public sealed class Pic { public int w, h, ax, ay, full; public Color32[] p; public List<(int x, int y, Vector3 c)> lights = new List<(int, int, Vector3)>(); }
    static readonly Lazy<Dictionary<string, List<Pic>>> all = new Lazy<Dictionary<string, List<Pic>>>(Load);
    static Dictionary<string, List<Pic>> Load()
    {
        var pics = new Dictionary<string, List<Pic>>(); string dir = Path.Combine(AppContext.BaseDirectory, "art", "decor"), list = Path.Combine(dir, "decor.txt"); if (!File.Exists(list)) { Program.Log("no decor: " + list); return pics; }
        foreach (var l in File.ReadAllLines(list))
        {
            var s = l.Split('|'); if (s.Length < 5) continue; var t = Texture2D.Load(Path.Combine(dir, s[0] + ".png")); if (t == null) { Program.Log("no picture of " + s[0]); continue; }
            var p = new Pic { w = t.width, h = t.height, ax = int.Parse(s[3]), ay = int.Parse(s[4]), p = t.GetPixels32() }; var lit = new HashSet<(int, int)>(); for (int i = 0; i < p.p.Length; i++) { var c = p.p[i]; if (c.a < 128) continue; p.full++; if (c.a == 254 && lit.Add((i % p.w / 4, i / p.w / 4))) p.lights.Add((i % p.w, i / p.w, new Vector3(c.r, c.g, c.b) * (1.1f / 255))); }
            string kind = s[0].Substring(0, s[0].LastIndexOf('-')); if (!pics.TryGetValue(kind, out var of)) pics[kind] = of = new List<Pic>(); of.Add(p);
        }
        return pics;
    }
    public static int Many(string kind) => all.Value.TryGetValue(kind, out var l) ? l.Count : 0;
    public static Pic Of(string kind, int look) => all.Value.TryGetValue(kind, out var l) && l.Count > 0 ? l[(look % l.Count + l.Count) % l.Count] : null;
    public static IEnumerable<string> Kinds => all.Value.Keys;

    public static void Write(BinaryWriter w, List<Deco> all) { w.Write(all.Count); foreach (var d in all) { w.Write(d.kind); w.Write(d.look); w.Write(d.x); w.Write(d.y); w.Write((byte)((d.flip ? 1 : 0) | (d.spent ? 2 : 0) | (int)d.how << 2 | (d.gone != null ? 16 : 0) | (d.holds is Weapon ? 32 : d.holds is Part ? 64 : 0))); if (d.gone != null) { w.Write(d.gone.Length); foreach (bool g in d.gone) w.Write(g); } if (d.holds is Weapon a) a.Write(w); else if (d.holds is Part p) w.Write(p.name); } }
    public static List<Deco> Read(BinaryReader r, bool fixed_ = true)
    {
        int n = r.ReadInt32(); if (n < 0 || n > 100000) throw new InvalidDataException("so much decor: " + n); var all = new List<Deco>(n); for (; n > 0; n--)
        {
            var d = new Deco { kind = r.ReadString(), look = r.ReadInt32(), x = r.ReadInt32(), y = r.ReadInt32() }; int f = r.ReadByte(); d.flip = (f & 1) != 0; d.spent = (f & 2) != 0; d.how = (Deco.How)(f >> 2 & 3); if ((f & 16) != 0) { int m = r.ReadInt32(); if (m < 0 || m > 1 << 20) throw new InvalidDataException("a piece of decor of " + m); d.gone = new bool[m]; for (int i = 0; i < m; i++) if (d.gone[i] = r.ReadBoolean()) d.less++; }
            if ((f & 32) != 0) d.holds = Weapon.Read(r, fixed_); else if ((f & 64) != 0) { string name = r.ReadString(); d.holds = Array.Find(Part.All, p => p.name == name); if (d.holds == null) continue; } if (d.Pic is not Decor.Pic pic) continue; if (d.gone != null && d.gone.Length != pic.p.Length) { d.gone = null; d.less = 0; } all.Add(d);
        }
        return all;
    }
}

public partial class App
{
    internal List<Deco> decos => level?.decos; static readonly List<Deco> none = new List<Deco>();
    static readonly bool[] Holds_ = Array.ConvertAll(Core.Material.All, m => m.kind is Kind.Static or Kind.Powder);
    internal bool Ground_(int x, int y) { if (!grid.In(x, y)) return true; int i = y * W + x; byte m = grid.mat[i]; return Holds_[m] && !grid.held[i] && m != (byte)Mat.Actor; }

    // it falls when what it was on is gone, and loses what explosions reach. Only those near him, as the rest of what goes on
    void Decorate()
    {
        var all = decos; if (all == null || all.Count == 0) return; var (cx, cy) = Corner;
        for (int k = all.Count - 1; k >= 0; k--)
        {
            var d = all[k]; int x = d.x - cx, y = d.y - cy; if (Mathf.Abs(x - player.X) > 1300 || Mathf.Abs(y - player.Y) > 800 || !grid.In(x, y)) continue; var p = d.Pic; if (p == null) { all.RemoveAt(k); continue; }
            foreach (var b in grid.blasts) Torn(d, p, b.x - x, b.y - y, b.r * .8f); if (d.less > p.full * .7f && d.holds == null) { all.RemoveAt(k); continue; }
            if (d.kind == "huevos" && !d.spent) Wake(d, p, x, y, (steps + d.own) % 6 == 0);
            if (d.how >= Deco.How.Fixed) continue; if (!d.loose && (steps + d.own) % 14 != 0) continue;
            if (!grid.Live(x, y)) continue; if (d.how == Deco.How.Hangs) { int up = y + p.ay + p.h, on = 0; for (int u = -2; u <= 2; u++) for (int v = -8; v < 5; v++) if (Ground_(x + u * Math.Max(1, p.w / 8), up + v)) { on++; break; } if (on == 0) d.how = Deco.How.Rests; else continue; }
            // on something at two places of its foot at the least, or where its middle is
            bool Stands(int deep) { int on = 0; for (int u = -2; u <= 2; u++) for (int v = 1; v <= deep; v++) if (Ground_(x + u * p.w / 6, y - v)) { on += u == 0 ? 2 : 1; break; } return on >= 2; }
            if (Stands(d.loose ? 1 : 6)) { d.loose = false; d.vy = 0; continue; } d.loose = true; d.vy = Mathf.Min(6, d.vy + Cells.Pull); for (int n = Mathf.CeilToInt(d.vy); n > 0; n--) { d.y--; y--; if (y < 8) { all.RemoveAt(k); break; } if (Stands(1)) { d.loose = false; d.vy = 0; break; } }
        }
    }
    static void Torn(Deco d, Decor.Pic p, int bx, int by, float r)
    {
        int x0 = d.flip ? -(p.ax + p.w) : p.ax; if (bx + r < x0 || bx - r > x0 + p.w || by + r < p.ay || by - r > p.ay + p.h) return;
        for (int i = 0; i < p.p.Length; i++) { if (p.p[i].a < 128 || d.gone != null && d.gone[i]) continue; int u = i % p.w, X = d.flip ? -(p.ax + u) - 1 : p.ax + u, Y = p.ay + i / p.w; float far = (X - bx) * (X - bx) + (Y - by) * (Y - by), to = r * (.7f + .3f * Skin.Hash(i, d.own, 5)); if (far < to * to) { (d.gone ??= new bool[p.p.Length])[i] = true; d.less++; } }
    }
    // what is in the eggs comes out: at a shot or fire among them, an explosion near by, or him treading too close
    void Wake(Deco d, Decor.Pic p, int x, int y, bool all)
    {
        bool now = all && !player.Dead && hunted && Mathf.Abs(player.X + Player.Wide / 2 - x) < p.w / 2 + 7 && Mathf.Abs(player.Y - y) < 14 && Random.value < .05f; foreach (var b in grid.blasts) now |= (b.x - x) * (b.x - x) + (b.y - y) * (b.y - y) < (b.r + 60) * (b.r + 60);
        foreach (var s in shots.list) now |= s.by == null && Mathf.Abs(s.at.x - x) < p.w / 2 + 3 + Mathf.Abs(s.speed.x) * .5f && s.at.y > y - 4 && s.at.y < y + p.h + 3; for (int u = -p.w / 2; u <= p.w / 2 && !now && all; u += 5) for (int v = 1; v < p.h; v += 5) if (grid.In(x + u, y + v) && (grid.Get(x + u, y + v) is Mat.Fire or Mat.Lava)) now = true;
        if (!now) return; d.spent = true; d.look = 4 + d.own % 3; d.gone = null; d.less = 0; int many = Mathf.Clamp(p.w / 14, 1, 3); for (int n = 0; n < many; n++) { var a = actors.Add(ActorType.Of("larva"), new Vector2(x + (n - (many - 1) * .5f) * 12, y + 4)); if (a != null) { a.vy = 1.3f; a.held = 14; } } Noise("impacto", new Vector2(x, y + 5), .6f);
    }

    // after what is in the room, and before the liquid over it and the light
    void Decorated(Canvas pixels, int from, int to, int low, int top)
    {
        var all = decos; if (all == null || all.Count == 0) return; var (cx, cy) = Corner; var (ax0, ay0, ax1, ay1) = About(); var mats = Core.Material.All;
        foreach (var d in all)
        {
            var p = d.Pic; if (p == null) continue; int x = d.x - cx, y = d.y - cy, x0 = x + (d.flip ? -(p.ax + p.w) : p.ax); if (d.how == Deco.How.Floats) y += Mathf.RoundToInt(2.4f * Mathf.Sin(frames * .021f + d.own)); int y0 = y + p.ay; if (x0 >= ax1 || x0 + p.w <= ax0 || y0 >= ay1 || y0 + p.h <= ay0) continue;
            bool empty = d.Altar && d.holds == null; if (p.lights.Count > 0 && !empty) { float beat = d.kind is "fogata" or "ofrenda" ? .86f + .14f * Mathf.Sin(frames * .23f + d.own) * Mathf.Sin(frames * .11f + d.own * 2) : d.Altar ? .3f : 1; foreach (var (u, v, c) in p.lights) { int X = d.flip ? x0 + p.w - 1 - u : x0 + u, Y = y0 + v; if (grid.In(X, Y) && (d.gone == null || !d.gone[v * p.w + u]) && !Ground_(X, Y)) glow.Lamp(X, Y, c * beat); } }
            if (x0 >= to || x0 + p.w <= from || y0 >= top || y0 + p.h <= low) continue;
            for (int v = Math.Max(0, low - y0), end = Math.Min(p.h, top - y0); v < end; v++) for (int u = 0; u < p.w; u++)
            {
                int k = v * p.w + u; var c = p.p[k]; if (c.a < 128 || d.gone != null && d.gone[k]) continue; int X = d.flip ? x0 + p.w - 1 - u : x0 + u, Y = y0 + v; if (X < from || X >= to) continue; int i = Y * W + X; byte m = grid.mat[i]; if (grid.held[i] && m != (byte)Mat.Actor || Holds_[m] && m != (byte)Mat.Actor) continue;
                if (empty && c.a == 254) c = new Color32(34, 30, 44, 255); c.a = 255; pixels[i] = m == 0 || m == (byte)Mat.Actor || mats[m].kind == Kind.Energy ? c : Color32.Lerp(c, pixels[i], mats[m].hides * .72f);
            }
            if (d.Altar && !empty) Offered(d, x, y + Upon, pixels, from, to, low, top);
        }
    }

    // what an altar holds, over it: it goes up and down a little, in a light of its own
    const int Upon = 24; static readonly Dictionary<object, (int w, int h, Color32[] p)> shown_ = new Dictionary<object, (int, int, Color32[])>();
    // the drawing of the menu, half as large again, in steel, with a dark line round it
    static (int, int, Color32[]) Arm_(string drawing)
    {
        const int N = 20; var rows = drawing.Split('/'); char At(int u, int v) { int x = (u - 1) * 12 / 18, y = (v - 1) * 12 / 18; return u < 1 || v < 1 || x > 11 || y > 11 ? '.' : rows[11 - y][x]; } var p = new Color32[N * N];
        for (int v = 0; v < N; v++) for (int u = 0; u < N; u++) { char c = At(u, v); if (c != '.') { bool lit = At(u, v + 1) == '.'; p[v * N + u] = c == '#' ? lit ? new Color32(226, 232, 232, 255) : new Color32(150, 160, 168, 255) : new Color32(84, 92, 108, 255); } else if (At(u - 1, v) != '.' || At(u + 1, v) != '.' || At(u, v - 1) != '.' || At(u, v + 1) != '.') p[v * N + u] = new Color32(18, 16, 26, 255); }
        return (N, N, p);
    }
    void Offered(Deco d, int x, int y, Canvas pixels, int from, int to, int low, int top)
    {
        object key = d.holds is Weapon g ? g.type.family : d.holds; if (!shown_.TryGetValue(key, out var pic)) { pic = d.holds is Weapon w ? Arm_(Drawings[(int)w.type.family]) : Icons.Of((Part)d.holds, true) is var t ? (t.width, t.height, t.GetPixels32()) : default; shown_[key] = pic; }
        y += Mathf.RoundToInt(1.6f * Mathf.Sin(frames * .045f + d.own)); int x0 = x - pic.w / 2; bool rare = d.holds is Weapon { fixed_: not null } || d.holds is Weapon { type: { level: 8 } }; if (grid.In(x, y + pic.h / 2)) glow.Lamp(x, y + pic.h / 2, (rare ? new Vector3(1, .78f, .3f) : new Vector3(.82f, .76f, 1)) * (.85f + .15f * Mathf.Sin(frames * .06f + d.own)));
        for (int v = 0; v < pic.h; v++) for (int u = 0; u < pic.w; u++) { var c = pic.p[v * pic.w + u]; int X = x0 + u, Y = y + v; if (c.a < 128 || X < from || X >= to || Y < low || Y >= top) continue; int i = Y * W + X; byte m = grid.mat[i]; if (m != (byte)Mat.Actor && (grid.held[i] || Holds_[m])) continue; c.a = 255; pixels[i] = c; }
    }

    // the wall that somebody built behind, where there is one: of which material it is
    internal Mat Papered(int x, int y)
    {
        if (level == null) return Mat.Air; var (cx, cy) = Corner; int gx = (x + cx) / Map.Point, gy = (y + cy) / Map.Point; if ((uint)gx >= Map.W || (uint)gy >= Map.H) return Mat.Air; byte id = level.map.made[gy * Map.W + gx]; if (id == 0) return Mat.Air; var s = level.map.sites[id - 1]; if (s.kind == "portal" && (gx < s.veils[0].x || gx > s.veils[1].x)) return Mat.Air;
        return s.kind switch { "puesto" => Mat.Plating, "taller" => Mat.Rusted, "deposito" => Mat.Concrete, "laboratorio" => Mat.Tile, "mina" => Mat.Hewn, "portal" => Mat.Sill, _ => Mat.Air };
    }

    // ---- what can be taken
    internal Deco Found()
    {
        var all = decos; if (all == null) return null; Deco best = null; float least = 26; var (cx, cy) = Corner; foreach (var d in all) { if (d.holds == null) continue; float far = new Vector2(d.x - cx - player.X - Player.Wide * .5f, d.y + (d.Altar ? 14 : 4) - cy - player.Y - Player.Tall * .3f).magnitude; if (far < least) (best, least) = (d, far); } return best;
    }
    internal static string Called(object thing) => thing is Weapon w ? w.type.name + (w.fixed_ == null ? "" : "  +  " + w.fixed_.name) : thing is Part p ? p.name : "";
    internal bool Room_(object thing) => thing is Weapon ? Array.IndexOf(pack.arms, null) >= 0 || held < arms.Length : Array.IndexOf(pack.bag, null) >= 0;
}
