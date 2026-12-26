using System;
using System.Collections.Generic;
using System.IO;
using Core;
using Engine;
using Random = Engine.Random;
using Vector2 = Engine.Vector2;

// The three pods in the back wall of the portal's room. Each has one perk on its screen; they open when he comes near, he gets into one, and the other two shut for good. His
// own shuts on him, an arm works on him behind the glass, and it opens again. The frame is a picture of art/decor (cabina); the doors, the arm and the gas are drawn here, and are nothing in the grid
public sealed class Pods
{
    public const int Shuts = 26, Works = 66, Gives = 212, Opens = 246, Ends = 284;      // steps since he got in: the door begins to shut, the arm to work, he has it, the door opens, he goes
    public readonly Perk[] offers = new Perk[3]; public Perk taken; public readonly List<Perk> given = new List<Perk>();      // given: what he got of it: that one or, by the dice, two others
    public int chosen = -1, since; public bool awake; public readonly float[] open = new float[3]; public int[] foot;      // foot: the ground under each, in the world, once it has been looked at
    public Pods(Perks his, int seed, int number) { var some = his.Offer(3, new System.Random(seed * 31 + number)); for (int k = 0; k < some.Count; k++) offers[k] = some[k]; }
    public bool Held => chosen >= 0 && since < Ends;
    public bool Wants(int k) => offers[k] != null && awake && (chosen < 0 || chosen == k && (since < Shuts || since >= Opens));
    public void Write(BinaryWriter w) { foreach (var o in offers) w.Write(o?.id ?? ""); w.Write(taken?.id ?? ""); w.Write(given.Count); foreach (var g in given) w.Write(g.id); w.Write(chosen); w.Write(since); w.Write(awake); foreach (float o in open) w.Write(o); }
    public Pods(BinaryReader r)
    {
        for (int k = 0; k < 3; k++) offers[k] = Perk.Of(r.ReadString()); taken = Perk.Of(r.ReadString()); for (int n = r.ReadInt32(); n > 0; n--) if (Perk.Of(r.ReadString()) is Perk g) given.Add(g);
        chosen = Math.Clamp(r.ReadInt32(), -1, 2); since = Math.Max(0, r.ReadInt32()); awake = r.ReadBoolean(); for (int k = 0; k < 3; k++) open[k] = Mathf.Clamp01(r.ReadSingle());
    }
}

public partial class App
{
    internal Pods pods; const int Between = 84, Sinks = 7, Half = 19, Tall_ = 67;      // from one to the next; how far each is let into the floor; and its hollow: half as wide, and how high
    struct Puff { public Vector2 at, speed; public int age, life; public float size; public int own; } readonly List<Puff> gas = new List<Puff>(); Texture2D front_; readonly Color32[] glass = new Color32[Fw * Fh]; const int Fw = 88, Fh = 112;
    internal bool Inside => level != null && pods != null && pods.Held;
    // the foot of one, in the window
    internal (int x, int y) PodAt(int k) { var s = Site_("portal"); var (cx, cy) = Corner; int x = (int)((s.spots[1].x + .5f) * Map.Point) + (k - 1) * Between; return (x - cx, (pods.foot?[k] ?? (int)(s.spots[1].y * Map.Point)) - cy); }
    bool Near_(int far) { if (level == null || pods == null || Site_("portal") == null) return false; var (x, y) = PodAt(1); return Mathf.Abs(player.X - x) < far && Mathf.Abs(player.Y - y) < far * .6f && grid.In(x, y); }
    // which of them he could get into now
    public int AtPod
    {
        get { if (!Near_(200) || pods.chosen >= 0 || player.Dead || player.Down) return -1; for (int k = 0; k < 3; k++) { var (x, y) = PodAt(k); if (pods.offers[k] != null && pods.open[k] > .9f && Mathf.Abs(player.X + Player.Wide * .5f - x) < 16 && player.Y > y - 8 && player.Y < y + 26) return k; } return -1; }
    }
    public void Climb(int k) { if (k != AtPod || k < 0) return; pods.chosen = k; pods.since = 0; Noise("capsula_entra", Heart); }

    // one step of them, before his own: in one he does nothing of his own accord
    void Attend(ref int walk, ref bool swim, ref bool dive)
    {
        player.has = perks; player.Safe = false; for (int i = gas.Count - 1; i >= 0; i--) { var p = gas[i]; p.at += p.speed; p.speed *= .93f; p.speed.y += .012f; p.size += .09f; if (++p.age >= p.life) gas.RemoveAt(i); else gas[i] = p; }
        if (!Near_(700)) return;
        if (pods.foot == null) { var f = new int[3]; for (int k = 0; k < 3; k++) { var (x, y) = PodAt(k); y += 30; for (int n = 0; n < 80 && !Ground_(x, y - 1); n++) y--; f[k] = y + Corner.y; } pods.foot = f; }
        if (!pods.awake && Near_(230) && !player.Dead) pods.awake = true;
        if (pods.chosen >= 0) pods.since++;
        if (Inside)
        {
            var (x, y) = PodAt(pods.chosen); player.Safe = true; walk = 0; swim = dive = jumped = firing = false; player.Vx = 0; player.Drawn = Mathf.Clamp(x - Player.Wide * .5f - player.X, -1.6f, 1.6f);
            if (pods.since == Pods.Works) Noise("capsula_brazo", Heart); if (pods.since == Pods.Gives) Give_(pods.offers[pods.chosen]);
        }
        for (int k = 0; k < 3; k++)
        {
            float was = pods.open[k], to = pods.Wants(k) ? 1 : 0; if (was == to) continue; pods.open[k] = Mathf.MoveTowards(was, to, 1f / 34); var (x, y) = PodAt(k); bool first = was == 0 || was == 1, last = pods.open[k] == to;
            if (first) Noise("capsula_puerta", new Vector2(x, y + 40)); for (int n = first ? 34 : last && to == 0 ? 26 : Random.Range(0, 3); n > 0; n--) Vent(x, y, first || last);
        }
    }
    // gas from the edges of a door: only to be seen
    void Vent(int x, int y, bool strong)
    {
        int side = Random.value < .5f ? -1 : 1; bool low = Random.value < .45f; if (gas.Count > 500) return;
        gas.Add(new Puff { at = low ? new Vector2(x + Random.Range(-Half, Half + 1f), y + 3) : new Vector2(x + side * Half, y + Random.Range(4f, 62f)), speed = low ? new Vector2(Random.Range(-1.3f, 1.3f), Random.Range(0, .25f)) : new Vector2(side * Random.Range(.2f, strong ? 1.5f : .7f), Random.Range(-.5f, .25f)), life = Random.Range(28, strong ? 90 : 55), size = Random.Range(1.4f, 3f), own = Random.Range(0, 9999) });
    }
    void Give_(Perk p)
    {
        pods.taken = p; pods.given.Clear(); if (p == Perk.Gamble) pods.given.AddRange(perks.Offer(2, Dice, p)); else pods.given.Add(p);
        foreach (var g in pods.given) { int was = player.Most; perks.Add(g); player.Whole(Math.Max(0, player.Most - was)); if (g == Perk.Organ || g == Perk.Glass) player.Whole(0); } Noise("capsula_mejora", Heart); shots.Ring(Heart, 26, p.hue);
    }

    // ---- how they look. `put`: a cell of the window, a colour, and how much of it
    static Color32 Rgb(uint c) => new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);
    void Cabins(int from, int to, int low, int top)
    {
        if (!Near_(1100)) return; void Put(int x, int y, Color32 c, float much) { if (x < from || x >= to || y < low || y >= top || !grid.In(x, y)) return; int i = y * W + x; byte m = grid.mat[i]; if (m != (byte)Mat.Actor && (Holds_[m] || grid.held[i])) return; pixels[i] = Color32.Lerp(pixels[i], c, much); }
        for (int k = 0; k < 3; k++)
        {
            var pic = Decor.Of("cabina", k); if (pic == null) return; var (x, y) = PodAt(k); int x0 = x + pic.ax, y0 = y + pic.ay - Sinks; if (x0 - 90 > to || x0 + pic.w + 90 < from || y0 > top || y0 + pic.h < low) continue; bool on = Works_(k); float dim = on ? 1 : .35f;
            foreach (var (u, v, c) in pic.lights) if (grid.In(x0 + u, y0 + v)) { float shut = Math.Abs(u + pic.ax) < Half ? .35f + .65f * pods.open[k] : 1; glow.Lamp(x0 + u, y0 + v, c * (dim * .42f * shut)); }
            for (int v = 0; v < pic.h; v++) for (int u = 0; u < pic.w; u++) { var c = pic.p[v * pic.w + u]; if (c.a < 128) continue; bool shines = c.a == 254; c.a = 255; if (!on && shines) c = Color32.Lerp(c, new Color32(30, 30, 34, 255), .75f); Put(x0 + u, y0 + v, c, 1); }
            Screen_(k, x, y - Sinks, Put); if (Inside && k == pods.chosen) continue; Arm_(k, x, y, Put); Door_(k, x, y, Put);
        }
        foreach (var p in gas) Cloud_(p, Put);
    }
    bool Works_(int k) => pods.offers[k] != null && (pods.chosen < 0 || k == pods.chosen && pods.since < Pods.Ends + 60);
    void Screen_(int k, int x, int y, Action<int, int, Color32, float> put)
    {
        if (!Works_(k)) return; var p = pods.offers[k]; var rows = p.icon.Split('/'); var c = Rgb(p.hue); float beat = .82f + .18f * Mathf.Sin(frames * .09f + k); for (int v = -6; v < 6; v++) for (int u = -10; u < 10; u++) put(x + u, y + 84 + v, Color32.Lerp(new Color32(6, 9, 14, 255), c, (v + frames / 6 & 3) == 0 ? .16f : .07f), 1);
        for (int v = 0; v < 9; v++) for (int u = 0; u < 9; u++) if (rows[8 - v][u] == '#') put(x - 5 + u, y + 80 + v, c, beat); if (grid.In(x, y + 84)) glow.Lamp(x, y + 84, new Vector3(c.r, c.g, c.b) * (1.6f / 255) * beat);
    }
    // two leaves that come out of the frame: steel round a pane, with a lamp down the edge where they meet
    void Door_(int k, int x, int y, Action<int, int, Color32, float> put)
    {
        int gone = Mathf.RoundToInt(pods.open[k] * Half); bool shut = pods.open[k] == 0, busy = pods.chosen == k; var lamp = !Works_(k) ? new Color32(120, 24, 20, 255) : shut && !busy ? new Color32(255, 150, 50, 255) : busy && pods.since < Pods.Gives ? new Color32(255, 190, 70, 255) : new Color32(120, 255, 160, 255);
        for (int side = -1; side <= 1; side += 2) for (int u = 0; u < Half; u++)
        {
            int out_ = u + gone; if (out_ >= Half) continue; int X = side < 0 ? x - 1 - out_ : x + out_;      // u: from where they meet to the frame
            for (int v = 1; v < Tall_; v++)
            {
                bool rim = u == 0 || u == 1 && v > 41 || v < 12 || v > Tall_ - 6 || v is >= 41 and < 44 || u > Half - 3; if (rim)
                {
                    float light = .5f + .16f * Skin.Hash(u, v / 2, k + 3) + (u == 1 || v == 11 || v == 43 || v == Tall_ - 1 ? .22f : 0) - (u == 0 || v == 12 || v == 41 || v == 1 ? .2f : 0); var c = Color32.Lerp(new Color32(30, 34, 40, 255), new Color32(176, 184, 186, 255), light); if (v is >= 4 and < 9 && u is > 2 and < Half - 3) c = (u * side + v + 40) % 8 < 4 ? new Color32(190, 148, 44, 255) : new Color32(26, 25, 28, 255); if (u < 2 && v is > 46 and < 60) c = lamp; put(X, y + v, c, 1); continue;
                }
                int gleam = (u * side + v * 2 + 200) % 46; put(X, y + v, gleam is < 5 or 8 or 9 ? new Color32(214, 240, 242, 255) : new Color32(96, 158, 164, 255), gleam < 5 ? .2f : gleam is 8 or 9 ? .13f : .13f);
            }
        }
        if (grid.In(x, y + 30)) glow.Lamp(x, y + 30, new Vector3(lamp.r, lamp.g, lamp.b) * (.9f / 255));
    }
    // the arm hangs from the roof of it, folded; at work it goes from one place of him to another, and burns
    static readonly Vector2[] Spots = { new Vector2(9, 27), new Vector2(-8, 24), new Vector2(6, 15), new Vector2(-7, 11), new Vector2(8, 20), new Vector2(-5, 33), new Vector2(5, 31) };
    void Arm_(int k, int x, int y, Action<int, int, Color32, float> put)
    {
        var root = new Vector2(x, y + 65); var rest = new Vector2(x + 9, y + 56); var tip = rest; bool burns = false; if (Inside && k == pods.chosen && pods.since > Pods.Works - 24 && pods.since < Pods.Gives + 24)
        {
            // (half of each turn it goes there, and half it works)
            const int Turn = 26; float t = pods.since - (Pods.Works - 24); int n = (int)(t / Turn); float part = t % Turn / Turn; Vector2 At(int i) => i < 0 || i * Turn >= Pods.Gives - Pods.Works + 24 ? rest : new Vector2(x, y) + Spots[(i + pods.offers[k].id.Length) % Spots.Length]; float go = Mathf.Clamp01(part * 2.2f); go = go * go * (3 - 2 * go); tip = Vector2.Lerp(At(n - 1), At(n), go); burns = go >= 1 && At(n) != rest; if (burns) tip += new Vector2(Mathf.Sin(t * .9f), Mathf.Cos(t * .7f)) * 1.3f;
        }
        const float A = 27, B = 29; var d = tip - root; float far = Mathf.Clamp(d.magnitude, 4, A + B - .5f), bend = (float)Math.Acos(Mathf.Clamp((A * A + far * far - B * B) / (2 * A * far), -1, 1)), way = Mathf.Atan2(d.y, d.x) + (tip.x > x ? -bend : bend); var elbow = root + new Vector2(Mathf.Cos(way), Mathf.Sin(way)) * A; elbow.x = Mathf.Clamp(elbow.x, x - Half + 3, x + Half - 3); elbow.y = Mathf.Min(elbow.y, y + 62);
        void Bar(Vector2 a, Vector2 b, float r, Color32 c) { var w = b - a; float l = Mathf.Max(1, w.magnitude); var s = new Vector2(-w.y, w.x) / l; for (float f = 0; f <= l; f += .5f) for (float g = -r; g <= r; g += .5f) { var p = a + w * (f / l) + s * g; float up = (s.y >= 0 ? g : -g) / r; put(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y), Color32.Lerp(new Color32(24, 26, 32, 255), c, .45f + .4f * up), 1); } }
        void Joint(Vector2 p, int r, Color32 c) { for (int v = -r; v <= r; v++) for (int u = -r; u <= r; u++) if (u * u + v * v <= r * r + 1) put(Mathf.FloorToInt(p.x) + u, Mathf.FloorToInt(p.y) + v, u * u + v * v > r * r - 1 ? new Color32(28, 30, 36, 255) : c, 1); }
        Joint(root, 3, new Color32(90, 98, 104, 255)); Bar(root, elbow, 1.4f, new Color32(204, 210, 208, 255)); Joint(elbow, 2, new Color32(226, 150, 52, 255)); Bar(elbow, tip, 1, new Color32(214, 218, 214, 255)); Joint(tip, 1, new Color32(60, 66, 74, 255));
        if (!burns) return; var hue = Rgb(pods.offers[k].hue); for (int n = 0; n < 16; n++) { uint h = (uint)(frames * 7919 + n * 104729) * 2654435761u; float a = (h >> 8 & 1023) / 1023f * 6.283f, r = (h >> 20 & 255) / 255f * 7; put(Mathf.RoundToInt(tip.x + Mathf.Cos(a) * r), Mathf.RoundToInt(tip.y + Mathf.Sin(a) * r), n % 3 == 0 ? new Color32(255, 255, 255, 255) : hue, 1 - r / 9); }
        for (int v = -2; v <= 2; v++) for (int u = -2; u <= 2; u++) if (u * u + v * v < 6) put(Mathf.RoundToInt(tip.x) + u, Mathf.RoundToInt(tip.y) + v, new Color32(255, 255, 255, 255), .8f); if (grid.In((int)tip.x, (int)tip.y)) glow.Lamp((int)tip.x, (int)tip.y, new Vector3(hue.r, hue.g, hue.b) * ((2.2f + 1.4f * Mathf.Sin(frames * 1.7f)) / 255));
    }
    static void Cloud_(Puff p, Action<int, int, Color32, float> put)
    {
        float old = p.age / (float)p.life, much = .46f * (1 - old) * Mathf.Min(1, p.age / 3f); int r = Mathf.CeilToInt(p.size); int cx = Mathf.FloorToInt(p.at.x), cy = Mathf.FloorToInt(p.at.y);
        for (int v = -r; v <= r; v++) for (int u = -r; u <= r; u++) { float far = Mathf.Sqrt(u * u + v * v) / p.size; if (far > 1 || Skin.Hash(u + p.own, v, 9) < far * .7f) continue; put(cx + u, cy + v, new Color32(222, 232, 236, 255), much * (1 - far * .6f)); }
    }
    // what of his own is before him: the arm, the glass and the gas
    void Before(float x, float y, int scale)
    {
        front_ ??= new Texture2D(Fw, Fh) { filterMode = FilterMode.Point }; Array.Clear(glass); var (px, py) = PodAt(pods.chosen); int x0 = px - Fw / 2, y0 = py - 6;
        void Put(int X, int Y, Color32 c, float much) { int u = X - x0, v = Y - y0; if (u < 0 || v < 0 || u >= Fw || v >= Fh || Ground_(X, Y)) return; int i = v * Fw + u; var was = glass[i]; float a = was.a / 255f, all = much + a * (1 - much); if (all <= 0) return; byte Mix(byte n, byte o) => (byte)Mathf.Clamp(Mathf.RoundToInt((n * much + o * a * (1 - much)) / all), 0, 255); glass[i] = new Color32(Mix(c.r, was.r), Mix(c.g, was.g), Mix(c.b, was.b), (byte)Mathf.RoundToInt(all * 255)); }
        Arm_(pods.chosen, px, py, Put); Door_(pods.chosen, px, py, Put); foreach (var p in gas) if (Mathf.Abs(p.at.x - px) < Fw / 2 + 8) Cloud_(p, Put); front_.SetPixels32(glass); front_.Apply(); GUI.DrawTexture(new Rect(x + x0 * scale, y + (H - y0 - Fh) * scale, Fw * scale, Fh * scale), front_);
    }

    // ---- what is said of them
    void Told(float x, float y, int scale)
    {
        if (!Near_(330) || pods.chosen >= 0 && (pods.since < Pods.Gives || pods.since > Pods.Gives + 420)) return;
        float Line(int n) => 17 * n * bar.Scale; if (pods.chosen >= 0) { var (cx, cy) = PodAt(pods.chosen); int n = 0; foreach (var g in pods.given) { bar.Sign(new Vector2(x + cx * scale, y + (H - cy - 122) * scale - Line(2 * pods.given.Count - n)), g.name, true); bar.Sign(new Vector2(x + cx * scale, y + (H - cy - 122) * scale - Line(2 * pods.given.Count - n - 1)), g.about, false); n += 2; } return; }
        int at = AtPod; for (int k = 0; k < 3; k++)
        {
            if (pods.offers[k] is not Perk p) continue; var (px, py) = PodAt(k); var over = new Vector2(x + px * scale, y + (H - py - 122) * scale); if (at < 0) { bar.Sign(over, p.name, false); continue; } if (k != at) continue;
            int rows = p.cost == "" ? 2 : 3; bar.Sign(over - new Vector2(0, Line(rows)), Input.Name(KeyCode.E) + "  " + p.name, true); bar.Sign(over - new Vector2(0, Line(rows - 1)), p.about, true); if (p.cost != "") bar.Sign(over - new Vector2(0, Line(rows - 2)), "Contra: " + p.cost, false);
        }
    }
    readonly Dictionary<Perk, Texture2D> badges = new Dictionary<Perk, Texture2D>();
    // those he has, over the bars; and what one does, with the mouse on it
    void Worn()
    {
        float s = bar.Scale; int n = 0; foreach (var p in perks.order)
        {
            if (!badges.TryGetValue(p, out var pic)) badges[p] = pic = Toolbar.Icon(p.icon); var at = new Rect(Screen.width - (214 - n % 8 * 25.4f) * s, Screen.height - (46 + 5 * 27 + n / 8 * 26 - 2) * s, 22 * s, 22 * s); n++; GUI.Fill(at, new Color(.05f, .06f, .08f, .85f)); var c = Rgb(p.hue); GUI.color = new Color(c.r / 255f, c.g / 255f, c.b / 255f); GUI.DrawTexture(new Rect(at.x + 2 * s, at.y + 2 * s, 18 * s, 18 * s), pic); GUI.color = Color.white; if (perks[p] > 1) bar.Sign(new Vector2(at.x + 18 * s, at.y + 18 * s), "" + perks[p], false);
            var m = Pointer; if (m.x < at.x || m.y < at.y || m.x > at.x + at.width || m.y > at.y + at.height) continue; bar.Sign(new Vector2(Screen.width - 330 * s, at.y - 34 * s), p.name, true); bar.Sign(new Vector2(Screen.width - 330 * s, at.y - 17 * s), p.about + (p.cost == "" ? "" : ". Contra: " + p.cost), false);
        }
    }
}
