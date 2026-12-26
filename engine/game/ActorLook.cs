using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Core;
using Engine;
using Vector2 = Engine.Vector2;
using Vector3 = Engine.Vector3;

// How those who act are drawn: the picture of their sheet that goes with what they do, cell by cell into the room, so that the dark, the torch and the
// liquids treat them as all the rest. What shines of them goes over the dark, if he can see it
public partial class Actors
{
    // (they have few colours, so what is kept is the number of each)
    public class Sheet
    {
        public int w, h, ax, ay, rows; byte[] which; Color32[] colours; public int Length => which.Length; public Color32 this[int i] => colours[which[i]]; public int Row(int r) => (rows - 1 - r) * h;
        public bool Take(Color32[] p) { var all = new Dictionary<Color32, byte>(); which = new byte[p.Length]; for (int i = 0; i < p.Length; i++) { var c = p[i].a == 0 ? default : p[i]; if (!all.TryGetValue(c, out byte n)) { if (all.Count == 256) return false; all[c] = n = (byte)all.Count; } which[i] = n; } colours = new Color32[all.Count]; foreach (var (c, n) in all) colours[n] = c; return true; }
    }
    // by its name; and of those that were drawn in several ways, `acaro`, `acaro-02` and so on, each has the one it was born with
    static Dictionary<string, List<Sheet>> sheets; public static int Kin(string id) => Of(id) == null ? 0 : sheets[id].Count;
    static Sheet Of(Actor a) => Of(a.type.id) == null ? null : sheets[a.type.id][a.look % sheets[a.type.id].Count];
    public static Sheet Of(string id)
    {
        if (sheets == null)
        {
            var all = new SortedDictionary<string, Sheet>(StringComparer.Ordinal); string folder = Path.Combine(AppContext.BaseDirectory, "art", "actors"), names = Path.Combine(folder, "actors.txt"); var lines = File.Exists(names) ? File.ReadAllLines(names) : new string[0];
            Parallel.ForEach(lines, l => { var s = l.Split(' '); if (s.Length < 5) return; var t = Texture2D.Load(Path.Combine(folder, s[0] + ".png")); if (t == null) return; var sheet = new Sheet { w = int.Parse(s[1]), h = int.Parse(s[2]), ax = int.Parse(s[3]), ay = int.Parse(s[4]) }; if (t.width < sheet.w * 17 || t.height % sheet.h != 0) { Program.Log("not a sheet of " + sheet.w + " x " + sheet.h + ": " + s[0]); return; } sheet.rows = t.height / sheet.h; if (!sheet.Take(t.GetPixels32())) { Program.Log("more than 256 colours: " + s[0]); return; } lock (all) all[s[0]] = sheet; }); var kin = new Dictionary<string, List<Sheet>>(); foreach (var (name, one) in all) { string own = name.Split('-')[0]; if (!kin.TryGetValue(own, out var l)) kin[own] = l = new List<Sheet>(); l.Add(one); } sheets = kin;
        }
        return sheets.TryGetValue(id, out var o) ? o[0] : null;
    }
    const int Across = 17, Tilts = 16;      // pictures across; and, of one that crawls and has been drawn at every slant (see taller/), how many: a row each, about the middle of it

    (int column, int row) Frame(Actor a, Sheet s)
    {
        var t = a.type; if (a.Dead) return (Math.Min(7, a.age / (s.rows == Tilts + 1 ? 14 : 4)), s.rows - 1);      // (those of the workshop die as slowly as on its page)
        int row = s.rows == Tilts + 1 ? Slant(a) : s.rows > 2 ? Mathf.Clamp(Mathf.RoundToInt((60 - a.aim) / 30), 0, 4) : 0;
        if (a.strike > 0) return (12 + Mathf.Clamp((Blow - a.strike) * 5 / Blow, 0, 4), row); if (t.Fires && a.left < t.salvo && a.cool > t.wait - 14) return (12 + Mathf.Clamp((t.wait + 14 - a.cool) / 5, 0, 1), row);
        bool goes = t.gait == Gait.Flies || Mathf.Abs(a.vx) + (t.gait == Gait.Crawls ? Mathf.Abs(a.vy) : 0) > .12f; if (t.waits && app.Watched(a)) goes = false; float cycle = t.gait == Gait.Flies ? 24 : s.rows == Tilts + 1 ? 13 : a.H * .9f + a.W * .3f; if (goes) return (4 + (int)(a.stride / cycle * 8) % 8 * 1, row); return (a.age / 16 % 4, row);
    }

    static int Slant(Actor a) => ((int)Mathf.Round(a.tilt * (a.facing > 0 ? 1 : -1) * Tilts / 360f) % Tilts + Tilts) % Tilts;

    // `shines`: only what does, over the dark
    public void Draw(Canvas pixels, Sight sight, Glow glow, int from, int to, int low, int top, bool shines)
    {
        foreach (var a in list)
        {
            var s = Of(a); if (s == null || a.x + s.w < from || a.x - s.w >= to || a.y + s.h + s.w < low || a.y - s.w >= top) continue; var (column, row) = Frame(a, s); int start = s.Row(row) * s.w * Across + column * s.w, W = grid.W; float faint = !a.Dead && a.type.veiled && a.strike == 0 && a.pounced < 150 && a.flash == 0 ? .16f : a.Dead ? Mathf.Clamp01((Lies - a.still) / 60f) : 1; int px = Mathf.FloorToInt(a.x), py = Mathf.FloorToInt(a.y); bool lit = false; bool drawn = s.rows == Tilts + 1; float own_ = drawn ? .88f + a.look / 7 % 25 * .01f : 1; int turn = drawn || a.Dead || !a.Crawls ? 0 : a.face, mid = a.H / 2, sole = a.type.box.h / 2;
            for (int v = 0; v < s.h; v++) for (int u = 0; u < s.w; u++)
            {
                var c = s[start + v * s.w * Across + u]; if (c.a == 0) continue; bool own = c.a == 250; if (shines && !own) continue; int dx = (u - s.ax) * a.facing, dy = v - s.ay, x, y;
                // turned with what it holds on to: its feet to the wall or the ceiling
                if (drawn) (x, y) = (px + dx, py + mid + dy); else (x, y) = turn switch { 1 => (px + sole - dy, py + mid + dx), 2 => (px - dx, py + a.H - 1 - dy), 3 => (px - sole + dy, py + mid - dx), _ => (px + dx, py + dy) };
                if (x < from || x >= to || y < low || y >= top) continue; int i = y * W + x; byte m = grid.mat[i]; if (Kinds[m] is Kind.Static or Kind.Powder && m != (byte)Mat.Actor && !drawn && !(dy < 3)) continue;
                float much = sight == null ? 1 : sight.Seen(x, y, own && !a.Dead); if (sight != null && !sight.Shown(x, y, much)) continue; float over = faint; if (Kinds[m] == Kind.Liquid) over *= 1 - Core.Material.All[m].hides * .75f; if (drawn && !own) c = new Color32((byte)Mathf.Min(255, c.r * own_), (byte)Mathf.Min(255, c.g * own_), (byte)Mathf.Min(255, c.b * own_), c.a); if (a.flash > 4) c = Color32.Lerp(c, new Color32(255, 236, 214, 255), .35f); if (shines) { lit = true; if (a.Dead) over *= Mathf.Clamp01(1 - a.age / 90f); over *= Mathf.Clamp01(much * 1.3f); } c.a = 255; pixels[i] = over >= 1 ? c : Color32.Lerp(pixels[i], c, over);
            }
            if (!shines || a.Dead) continue; var light = a.type.light; if (light.x + light.y + light.z > 0) glow.Lamp(Mathf.Clamp(px, 0, W - 1), Mathf.Clamp(py + mid, 0, grid.H - 1), light * (.55f + .1f * Mathf.Sin(a.age * .13f))); if (a.type.spots && a.him && a.since < 26) glow.Lamp(Mathf.Clamp(Mathf.FloorToInt(Him.x), 0, W - 1), Mathf.Clamp(Mathf.FloorToInt(Him.y), 0, grid.H - 1), new Vector3(1, .86f, .7f) * .9f); if (a.burning > 0) glow.Lamp(px, Mathf.Clamp(py + mid, 0, grid.H - 1), new Vector3(1, .5f, .15f));
            // a red line, a moment before a long shot
            if (Aims(a) && a.type.range > 400 && a.type.gait != Gait.Flies) { var h = Hand(a); float r = a.aim * Mathf.Deg2Rad; var w = new Vector2(Mathf.Cos(r) * a.facing, Mathf.Sin(r)); for (float d = 14; d < 520; d += 1) { int x = Mathf.FloorToInt(h.x + w.x * d), y = Mathf.FloorToInt(h.y + w.y * d); if (Stands(x, y)) break; if (x < from || x >= to || y < low || y >= top) continue; pixels[y * W + x] = Color32.Lerp(pixels[y * W + x], new Color32(255, 40, 30, 255), .45f); } }
        }
    }

    // over their heads: how much is left of them
    public IEnumerable<(Vector2 over, float wide, int life)> Lives() { foreach (var a in list) if (!a.Dead && a.life < a.type.life && app.Tells(Mathf.FloorToInt(a.x), Mathf.FloorToInt(a.y + a.H * .5f), a)) yield return (new Vector2(a.x, a.y + a.H + 3), Mathf.Clamp(a.W, 14, 40), Mathf.CeilToInt(a.life * 100 / a.type.life)); }

    // for its button: how it looks at rest
    public static Texture2D Icon(ActorType t)
    {
        var s = Of(t.id); if (s == null) return Toolbar.Icon("............/............/............/............/............/............/............/............/............/............/............/............"); int start = s.Row(s.rows > 2 ? 2 : 0) * s.w * Across, x0 = s.w, x1 = 0, y0 = s.h, y1 = 0; for (int y = 0; y < s.h; y++) for (int x = 0; x < s.w; x++) if (s[start + y * s.w * Across + x].a > 0) { x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y); }
        var o = new Texture2D(x1 - x0 + 1, y1 - y0 + 1) { filterMode = FilterMode.Point }; for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) { var c = s[start + y * s.w * Across + x]; if (c.a > 0) c.a = 255; o.SetPixel(x - x0, y - y0, c); } o.Apply(); return o;
    }
}
