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
    // (they have few colours, so what is kept is the number of each). step: the cells it goes in a whole turn of its walk, for those made in the workshop; at: of what is drawn in pieces, how far behind the first each is
    public class Sheet
    {
        public int w, h, ax, ay, rows, step; public int[] at; byte[] which; Color32[] colours; public int Length => which.Length; public Color32 this[int i] => colours[which[i]]; public int Row(int r) => (rows - 1 - r) * h;
        public bool Take(Color32[] p) { var all = new Dictionary<Color32, byte>(); which = new byte[p.Length]; for (int i = 0; i < p.Length; i++) { var c = p[i].a == 0 ? default : p[i]; if (!all.TryGetValue(c, out byte n)) { if (all.Count == 256) return false; all[c] = n = (byte)all.Count; } which[i] = n; } colours = new Color32[all.Count]; foreach (var (c, n) in all) colours[n] = c; return true; }
    }
    // by its name; and of those that were drawn in several ways, `acaro`, `acaro-02` and so on, each has the one it was born with
    static Dictionary<string, List<Sheet>> sheets; public static int Kin(string id) => Of(id) == null ? 0 : sheets[id].Count;
    static Sheet Links(Actor a) { if (!Of_(a.type.id + "_links", out var l)) return null; return l[a.look % l.Count]; } static bool Of_(string id, out List<Sheet> l) { l = null; return sheets != null && sheets.TryGetValue(id, out l); }
    // a place on the way its head came, so many cells behind it, and which way is off what it holds on to there; past the end of what is remembered, straight on
    static (Vector2 p, Vector2 up) On(Actor a, float back)
    {
        var at = a.Middle; float r = a.tilt * Mathf.Deg2Rad; var up = new Vector2(-Mathf.Sin(r), Mathf.Cos(r)); var way = new Vector2(up.y, -up.x) * -a.facing; for (int k = a.trail.Count - 1; k >= 0; k--) { var (p, u) = a.trail[k]; float l = (p - at).magnitude; if (l > back) return (at + (p - at) * (back / l), u); if (l > .01f) way = (p - at) / l; back -= l; at = p; up = u; } return (at + way * back, up);
    }
    static Sheet Of(Actor a) { string id = a.type.id; if (Of(id) == null) return null; if (a.type.plates && a.armour > 30 && sheets.ContainsKey(id + "_chapas")) id += "_chapas"; return sheets[id][a.look % sheets[id].Count]; }
    public static Sheet Of(string id)
    {
        if (sheets == null)
        {
            var all = new SortedDictionary<string, Sheet>(StringComparer.Ordinal); string folder = Path.Combine(AppContext.BaseDirectory, "art", "actors"), names = Path.Combine(folder, "actors.txt"); var lines = File.Exists(names) ? File.ReadAllLines(names) : new string[0];
            Parallel.ForEach(lines, l => { var s = l.Split(' '); if (s.Length < 5) return; var t = Texture2D.Load(Path.Combine(folder, s[0] + ".png")); if (t == null) return; var sheet = new Sheet { w = int.Parse(s[1]), h = int.Parse(s[2]), ax = int.Parse(s[3]), ay = int.Parse(s[4]), step = s.Length > 5 ? Math.Max(1, int.Parse(s[5])) : 0, at = s.Length > 6 ? Array.ConvertAll(s[6..], int.Parse) : null }; if (t.width < sheet.w * (sheet.at == null ? 17 : 8 * sheet.at.Length) || t.height % sheet.h != 0) { Program.Log("not a sheet of " + sheet.w + " x " + sheet.h + ": " + s[0]); return; } sheet.rows = t.height / sheet.h; if (!sheet.Take(t.GetPixels32())) { Program.Log("more than 256 colours: " + s[0]); return; } lock (all) all[s[0]] = sheet; }); var kin = new Dictionary<string, List<Sheet>>(); foreach (var (name, one) in all) { string own = name.Split('-')[0]; if (!kin.TryGetValue(own, out var l)) kin[own] = l = new List<Sheet>(); l.Add(one); } sheets = kin;
        }
        return sheets.TryGetValue(id, out var o) ? o[0] : null;
    }
    const int Across = 17, Tilts = 16;      // pictures across; and, of one that crawls and has been drawn at every slant (see taller/), how many: a row each, about the middle of it

    // the cells it goes in a whole turn of its walk. The steps it was drawn with (`step`) are far shorter than what most of them go, and to keep to those their legs would be a blur: so no more turns than
    // something of that size and that speed would give, though the foot slides a little. Of those that fly, that beat also where they are, the larger the slower
    const int Breath = 34;                   // steps that each of the four pictures of keeping still is there
    public static float Turn(ActorType t, Sheet s)
    {
        if (t.gait == Gait.Flies) return t.swims ? 24 : Mathf.Max(24, t.box.h * 1.6f); bool crawls = t.gait == Gait.Crawls; int far = s.step > 0 ? s.step : 1;
        return Mathf.Max(far, Mathf.Max(Mathf.Sqrt(t.speed * (crawls ? t.box.w : t.box.h)) / (crawls ? 1.35f : 1.15f), t.speed / 3.2f));
    }

    (int column, int row) Frame(Actor a, Sheet s)
    {
        var t = a.type; if (a.open > 0 && !a.Dead) return (12 + Mathf.Clamp(Mathf.Min((Opens - a.open) / 5, a.open / 5), 0, 3), 0); if (a.Dead) return (Math.Min(7, a.age / (s.step > 0 ? 14 : 4)), s.rows - 1);      // (those of the workshop die as slowly as on its page)
        int row = s.rows == Tilts + 1 ? Slant(a) : s.rows > 2 ? Mathf.Clamp(Mathf.RoundToInt((60 - a.aim) / 30), 0, 4) : 0;
        if (a.strike > 0) return (12 + Mathf.Clamp((Blow - a.strike) * 5 / Blow, 0, 4), row); if (t.Fires && a.left < t.salvo && a.cool > t.wait - 14) return (12 + Mathf.Clamp((t.wait + 14 - a.cool) / 5, 0, 1), row);
        bool goes = t.gait == Gait.Flies || Mathf.Abs(a.vx) + (t.gait == Gait.Crawls ? Mathf.Abs(a.vy) : 0) > .12f; if (t.waits && app.Watched(a)) goes = false; if (goes) return (4 + (int)(a.stride / Turn(t, s) * 8) % 8 * 1, row); return (a.age / Breath % 4, row);
    }

    static int Slant(Actor a) => ((int)Mathf.Round(a.tilt * (a.facing > 0 ? 1 : -1) * Tilts / 360f) % Tilts + Tilts) % Tilts;

    // `shines`: only what does, over the dark
    public void Draw(Canvas pixels, Sight sight, Glow glow, int from, int to, int low, int top, bool shines)
    {
        foreach (var a in list)
        {
            if (a.body != null) { Lies_(a); continue; }
            var s = Of(a); if (s == null || a.x + s.w + 40 < from || a.x - s.w - 40 >= to || a.y + s.h + s.w < low || a.y - s.w - 40 >= top) continue; var (column, row) = Frame(a, s); int start = s.Row(row) * s.w * Across + column * s.w, W = grid.W; float faint = !a.Dead && a.type.veiled && a.strike == 0 && a.pounced < 150 && a.flash == 0 ? .16f : a.Dead ? Mathf.Clamp01((Lies - a.still) / 60f) : 1; int px = Mathf.FloorToInt(a.x), py = Mathf.FloorToInt(a.y); bool drawn = s.rows == Tilts + 1; float own_ = s.step > 0 ? .88f + a.look / 7 % 25 * .01f : 1; var t_ = a.Dead ? null : Links(a); int turn = drawn || a.Dead || !a.Crawls ? 0 : a.face, mid = a.H / 2, sole = a.type.box.h / 2;
            if (t_ == null) Stamp(s, start, px, turn == 0 ? drawn ? py + mid : py : py, a.facing, turn, !drawn, s.w * Across);
            // what is long goes in pieces along the way its head came, the last one first
            else for (int k = t_.at.Length - 1; k >= 0; k--) { var (p, up) = On(a, t_.at[k]); float d = a.strike > 0 ? Mathf.Sin(Mathf.Clamp01((Blow - a.strike) / (float)Blow * 1.15f) * Mathf.PI) * Mathf.Max(0, 1 - t_.at[k] / 30f) : 0; var ahead = On(a, Mathf.Max(0, t_.at[k] - 5)).p - On(a, t_.at[k] + 5).p; int f = ahead.x * up.y - ahead.y * up.x >= 0 ? 1 : -1; if (d > 0) p += up * (d * 13) + ahead.normalized * (d * (a.strike < Lands + 3 ? 12 : -5)); float lies = ahead.sqrMagnitude < .1f ? a.tilt : Mathf.Atan2(ahead.y * f, ahead.x * f) * Mathf.Rad2Deg; if (d > 0 && k == 0) lies += f * 24 * (a.strike < Lands + 3 ? -.3f : 1) * d; int r = ((int)Mathf.Round(lies * f * Tilts / 360f) % Tilts + Tilts) % Tilts, i = ((int)(a.stride / Turn(a.type, t_) * 8) % 8 + 8) % 8; Stamp(t_, t_.Row(r) * t_.w * 8 * t_.at.Length + (k * 8 + i) * t_.w, Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y), f, 0, false, t_.w * 8 * t_.at.Length); }
            void Stamp(Sheet s, int start, int px, int py, int facing, int turn, bool hides, int across)
            {
                for (int v = 0; v < s.h; v++) for (int u = 0; u < s.w; u++)
                {
                    var c = s[start + v * across + u]; if (c.a == 0) continue; bool own = c.a == 250; if (shines && !own) continue; int dx = (u - s.ax) * facing, dy = v - s.ay, x, y;
                    // turned with what it holds on to: its feet to the wall or the ceiling
                    (x, y) = turn switch { 1 => (px + sole - dy, py + mid + dx), 2 => (px - dx, py + a.H - 1 - dy), 3 => (px - sole + dy, py + mid - dx), _ => (px + dx, py + dy) };
                    if (x < from || x >= to || y < low || y >= top) continue; int i = y * W + x; byte m = grid.mat[i]; if (hides && dy >= 3 && Kinds[m] is Kind.Static or Kind.Powder && m != (byte)Mat.Actor && !a.type.phases && a.on == 0) continue;
                    float much = sight == null ? 1 : sight.Seen(x, y, own && !a.Dead); if (sight != null && !sight.Shown(x, y, much)) continue; float over = faint; if (Kinds[m] == Kind.Liquid) over *= 1 - Core.Material.All[m].hides * .75f; else if (a.type.phases && Kinds[m] == Kind.Static) over *= .22f; if (own_ != 1 && !own) c = new Color32((byte)Mathf.Min(255, c.r * own_), (byte)Mathf.Min(255, c.g * own_), (byte)Mathf.Min(255, c.b * own_), c.a); if (!own && a.stains.Any) App.Over_(a.stains, u, v, ref c); if (a.flash > 4) c = Color32.Lerp(c, new Color32(255, 236, 214, 255), .35f); if (shines) { if (a.Dead) over *= Mathf.Clamp01(1 - a.age / 90f); over *= Mathf.Clamp01(much * 1.3f); } c.a = 255; pixels[i] = over >= 1 ? c : Color32.Lerp(pixels[i], c, over);
                }
            }
            if (!shines || a.Dead) continue; Traces(a, pixels, glow, from, to, low, top); var light = a.type.light * Bright(a); if (light.x + light.y + light.z > 0) glow.Lamp(Mathf.Clamp(px, 0, W - 1), Mathf.Clamp(py + mid, 0, grid.H - 1), light * (.55f + .1f * Mathf.Sin(a.age * .13f))); if (a.type.spots && a.him && a.since < 26) glow.Lamp(Mathf.Clamp(Mathf.FloorToInt(Him.x), 0, W - 1), Mathf.Clamp(Mathf.FloorToInt(Him.y), 0, grid.H - 1), new Vector3(1, .86f, .7f) * .9f); if (a.burning > 0) glow.Lamp(px, Mathf.Clamp(py + mid, 0, grid.H - 1), new Vector3(1, .5f, .15f));
            // where a ray is about to go: thin at first, and it closes in and whitens as its time comes
            if (Locked(a) && a.type.locks > 0)
            {
                float t = 1 - a.next / (float)a.type.locks; uint c = a.type.shot.colour; var hue = Color32.Lerp(new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255), new Color32(255, 255, 255, 255), t * .6f); float way = a.aim * Mathf.Deg2Rad;
                void Line(Vector2 h, Vector2 w, float much) { for (float d = 4; d < 460; d++) { int x = Mathf.FloorToInt(h.x + w.x * d), y = Mathf.FloorToInt(h.y + w.y * d); if (Stands(x, y) && !a.type.pierces) break; if (x < from || x >= to || y < low || y >= top || (int)(d + a.age) % 6 > 1 + t * 5) continue; pixels[y * W + x] = Color32.Lerp(pixels[y * W + x], hue, much); } }
                Line(Hand(a), new Vector2(Mathf.Cos(way) * a.facing, Mathf.Sin(way)), .4f + .5f * t); for (int k = 0; k < a.type.rays; k++) { Line(Tip(a, k), new Vector2(Mathf.Cos(a.rays[k]), Mathf.Sin(a.rays[k])), .25f + .4f * t); glow.Lamp(Mathf.Clamp(Mathf.FloorToInt(Tip(a, k).x), 0, W - 1), Mathf.Clamp(Mathf.FloorToInt(Tip(a, k).y), 0, grid.H - 1), a.type.light * t); }
            }
            // a red line, a moment before a long shot
            if (Aims(a) && a.type.range > 400 && a.type.gait != Gait.Flies) { var h = Hand(a); float r = a.aim * Mathf.Deg2Rad; var w = new Vector2(Mathf.Cos(r) * a.facing, Mathf.Sin(r)); for (float d = 14; d < 520; d += 1) { int x = Mathf.FloorToInt(h.x + w.x * d), y = Mathf.FloorToInt(h.y + w.y * d); if (Stands(x, y)) break; if (x < from || x >= to || y < low || y >= top) continue; pixels[y * W + x] = Color32.Lerp(pixels[y * W + x], new Color32(255, 40, 30, 255), .45f); } }
        }
        // the dead: what is left of them, as it lies, that loses its colour little by little and at the end goes
        void Lies_(Actor a)
        {
            var (mx, my, cells) = a.body.Picture(); int W = grid.W; float faint = Mathf.Clamp01((Lies - a.still) / 60f), pale = Mathf.Clamp01(a.age / 90f) * (a.type.side is Faction.Machines or Faction.Stones ? .25f : .45f), out_ = Mathf.Clamp01(1 - a.age / 90f); if (shines && out_ == 0) return;
            foreach (var (u, v, cell) in cells)
            {
                int x = mx + u, y = my + v; if (x < from || x >= to || y < low || y >= top) continue; var c = cell; bool own = c.a == 250; if (shines && !own) continue; int i = y * W + x; byte m = grid.mat[i]; if (Kinds[m] == Kind.Static && m != (byte)Mat.Actor) continue;
                float much = sight == null ? 1 : sight.Seen(x, y, false); if (sight != null && !sight.Shown(x, y, much)) continue; float over = faint; if (Kinds[m] == Kind.Liquid) over *= 1 - Core.Material.All[m].hides * .75f; else if (Kinds[m] == Kind.Powder) over *= .25f; if (shines) over *= out_ * Mathf.Clamp01(much * 1.3f); else { float grey = c.r * .35f + c.g * .45f + c.b * .2f; c = Color32.Lerp(c, new Color32((byte)Mathf.Min(255, grey), (byte)(grey * .86f), (byte)(grey * .78f), 255), pale); }
                c.a = 255; pixels[i] = over >= 1 ? c : Color32.Lerp(pixels[i], c, over);
            }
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
