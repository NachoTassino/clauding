using System;
using System.Collections.Generic;
using System.IO;
using Core;
using Engine;
using Random = Engine.Random;
using Vector2 = Engine.Vector2;

// The pods, that all work alike: he gets into one, it shuts on him, an arm works on him behind the glass, and it opens again. In the back wall of the portal's room there are four: three with one perk each on its screen,
// of which he can have one, as the other two shut for good; and one that makes him whole and adds to his health at most. And in the workshops of the level (see Map, taller), an old one each, out of use for long,
// that still adds a little to it, and heals nothing. The frames are pictures of art/decor; the doors, the arm and the gas are drawn here, and are nothing in the grid
public sealed class Pods
{
    public const int Shuts = 26, Works = 66, Gives = 212, Opens = 246, Ends = 284;      // steps since he got in: the door begins to shut, the arm to work, he has it, the door opens, he goes
    public const int Perks_ = 3, Heals = 3, Olds = 4, Most = Olds + 4;      // the first three, of perks; the next one heals; and from there on, the old ones
    public const int Whole = 25, Better = 15;            // what each kind adds to his health at most
    public readonly Perk[] offers = new Perk[3]; public Perk taken; public readonly List<Perk> given = new List<Perk>();      // given: what he got of it: that one or, by the dice, two others
    public int chosen = -1, inside = -1, since, told; public readonly bool[] awake = new bool[Most], used = new bool[Most]; public readonly float[] open = new float[Most];      // chosen: of the perks; inside: which he is in, since when; told: steps since the last one gave him something, and which it was
    public int last = -1, asked, shuffles; public int[] foot = new int[Most]; public int Price => 200 << Math.Min(asked, 12);      // asked: how many times others have been asked for; shuffles: steps until those have come; foot: the ground under each, in the world, once it has been looked at
    public Pods(Perks his, int seed, int number) { Array.Fill(foot, int.MinValue); var some = his.Offer(3, new System.Random(seed * 31 + number)); for (int k = 0; k < some.Count; k++) offers[k] = some[k]; }
    public bool Held => inside >= 0;
    bool Goes(int k) => inside != k || since < Shuts || since >= Opens;
    public bool Wants(int k) => awake[k] && Goes(k) && (k >= Perks_ || offers[k] != null && shuffles == 0 && (chosen < 0 || chosen == k));
    public bool Works_(int k) => k < Perks_ ? offers[k] != null && (chosen < 0 || k == chosen && (inside == k || told < 60)) : !used[k] || inside == k;
    public void Write(BinaryWriter w) { foreach (var o in offers) w.Write(o?.id ?? ""); w.Write(taken?.id ?? ""); w.Write(given.Count); foreach (var g in given) w.Write(g.id); foreach (int v in new[] { chosen, inside, since, told, last, asked, shuffles }) w.Write(v); for (int k = 0; k < Most; k++) { w.Write(awake[k]); w.Write(used[k]); w.Write(open[k]); } }
    public Pods(BinaryReader r)
    {
        Array.Fill(foot, int.MinValue); for (int k = 0; k < 3; k++) offers[k] = Perk.Of(r.ReadString()); taken = Perk.Of(r.ReadString()); for (int n = r.ReadInt32(); n > 0; n--) if (Perk.Of(r.ReadString()) is Perk g) given.Add(g);
        chosen = Math.Clamp(r.ReadInt32(), -1, 2); inside = Math.Clamp(r.ReadInt32(), -1, Most - 1); since = Math.Max(0, r.ReadInt32()); told = Math.Max(0, r.ReadInt32()); last = Math.Clamp(r.ReadInt32(), -1, Most - 1); asked = Math.Clamp(r.ReadInt32(), 0, 99); shuffles = Math.Clamp(r.ReadInt32(), 0, Shuffle); for (int k = 0; k < Most; k++) { awake[k] = r.ReadBoolean(); used[k] = r.ReadBoolean(); open[k] = Mathf.Clamp01(r.ReadSingle()); }
    }
    public const int Shuffle = 150;                      // steps from the offering until there are others
}

public partial class App
{
    internal Pods pods; const int Between = 84, Sinks = 7, Half = 19, Tall_ = 67;      // from one to the next; how far each is let into the floor; and its hollow: half as wide, and how high
    struct Puff { public Vector2 at, speed; public int age, life; public float size; public int own; } readonly List<Puff> gas = new List<Puff>(); Texture2D front_; readonly Color32[] glass = new Color32[Fw * Fh]; const int Fw = 92, Fh = 112;
    internal bool Inside => level != null && pods != null && pods.Held;
    internal int Podding => level == null || pods == null ? 0 : Pods.Olds + Math.Min(Pods.Most - Pods.Olds, olds_(level.map).Count);      // how many there are in this level
    Map oldsOf; List<Map.Site> olds; List<Map.Site> olds_(Map m) { if (oldsOf != m) (oldsOf, olds) = (m, m.sites.FindAll(s => s.kind == "taller")); return olds; }
    // the foot of one, in the window
    internal (int x, int y) PodAt(int k)
    {
        var (cx, cy) = Corner; float px, py; int by; if (k < Pods.Olds) { var s = Site_("portal"); (px, py) = s.spots[1]; by = (int)((k - 1.5f) * Between); } else { var s = olds_(level.map)[k - Pods.Olds]; (px, py) = s.spots[0]; by = 0; }
        return ((int)((px + .5f) * Map.Point) + by - cx, (pods.foot[k] != int.MinValue ? pods.foot[k] : (int)(py * Map.Point)) - cy);
    }
    bool Near_(int k, int far) { if (level == null || pods == null || k >= Podding || k < Pods.Olds && Site_("portal") == null) return false; var (x, y) = PodAt(k); return Mathf.Abs(player.X - x) < far && Mathf.Abs(player.Y - y) < far * .6f && grid.In(x, y); }
    // which of them he could get into now
    public int AtPod
    {
        get { if (pods == null || pods.Held || player.Dead || player.Down) return -1; for (int k = 0; k < Podding; k++) { if (k < Pods.Perks_ ? pods.chosen >= 0 || pods.offers[k] == null : pods.used[k]) continue; if (!Near_(k, 60)) continue; var (x, y) = PodAt(k); if (pods.open[k] > .9f && Mathf.Abs(player.X + Player.Wide * .5f - x) < 16 && player.Y > y - 8 && player.Y < y + 26) return k; } return -1; }
    }
    public void Climb(int k) { if (k != AtPod || k < 0) return; if (k < Pods.Perks_) pods.chosen = k; pods.inside = k; pods.since = 0; Noise("capsula_entra", Heart); }

    // one step of them, before his own: in one he does nothing of his own accord
    void Attend(ref int walk, ref bool swim, ref bool dive)
    {
        player.has = perks; player.Safe = false; for (int i = gas.Count - 1; i >= 0; i--) { var p = gas[i]; p.at += p.speed; p.speed *= .93f; p.speed.y += .012f; p.size += .09f; if (++p.age >= p.life) gas.RemoveAt(i); else gas[i] = p; }
        if (pods == null || level == null) return; if (pods.told < 9999) pods.told++; if (pods.shuffles > 0 && --pods.shuffles == Pods.Shuffle / 3) { var other = perks.Offer(3, new System.Random(level.map.seed * 31 + level.number + pods.asked * 977)); for (int k = 0; k < 3; k++) pods.offers[k] = k < other.Count ? other[k] : null; }
        if (Inside)
        {
            int k = pods.inside; var (x, y) = PodAt(k); player.Safe = true; walk = 0; swim = dive = jumped = firing = false; player.Vx = 0; player.Drawn = Mathf.Clamp(x - Player.Wide * .5f - player.X, -1.6f, 1.6f); pods.since++;
            if (pods.since == Pods.Works) Noise("capsula_brazo", Heart); if (pods.since == Pods.Gives) Give_(k); if (pods.since >= Pods.Ends) pods.inside = -1;
        }
        for (int k = 0; k < Podding; k++)
        {
            if (!Near_(k, 700)) continue; if (pods.foot[k] == int.MinValue) { var (fx, fy) = PodAt(k); fy += 30; for (int n = 0; n < 80 && !Ground_(fx, fy - 1); n++) fy--; pods.foot[k] = fy + Corner.y; }
            if (!pods.awake[k] && !player.Dead && Near_(k, k < Pods.Olds ? 230 : 130)) { pods.awake[k] = true; if (k < Pods.Perks_) for (int o = 0; o < Pods.Perks_; o++) pods.awake[o] = true; }
            // (an old one goes by jerks, and spits sparks)
            bool old_ = k >= Pods.Olds; float was = pods.open[k], to = pods.Wants(k) ? 1 : 0; if (was == to) { if (old_ && pods.Works_(k) && Random.value < .006f) { var (sx, sy) = PodAt(k); exhaust.Spark(new Vector2(sx + Random.Range(-30f, 30f), sy + Random.Range(40f, 76f)), new Color(1, .75f, .35f), new Color(.6f, .15f, .02f)); } continue; }
            float fast = old_ ? steps % 26 < 9 ? 0 : 1f / 30 : 1f / 34; pods.open[k] = Mathf.MoveTowards(was, to, fast); var (x, y) = PodAt(k); bool first = was == 0 || was == 1, last = pods.open[k] == to;
            if (first && fast > 0) Noise("capsula_puerta", new Vector2(x, y + 40)); for (int n = fast == 0 ? 0 : first ? old_ ? 16 : 34 : last && to == 0 ? 26 : Random.Range(0, 3); n > 0; n--) Vent(x, y, first || last); if (old_ && Random.value < .3f) exhaust.Spark(new Vector2(x + Random.Range(-20f, 20f), y + Random.Range(4f, 70f)), new Color(1, .75f, .35f), new Color(.6f, .15f, .02f));
        }
    }
    // gas from the edges of a door: only to be seen
    void Vent(int x, int y, bool strong)
    {
        int side = Random.value < .5f ? -1 : 1; bool low = Random.value < .45f; if (gas.Count > 500) return;
        gas.Add(new Puff { at = low ? new Vector2(x + Random.Range(-Half, Half + 1f), y + 3) : new Vector2(x + side * Half, y + Random.Range(4f, 62f)), speed = low ? new Vector2(Random.Range(-1.3f, 1.3f), Random.Range(0, .25f)) : new Vector2(side * Random.Range(.2f, strong ? 1.5f : .7f), Random.Range(-.5f, .25f)), life = Random.Range(28, strong ? 90 : 55), size = Random.Range(1.4f, 3f), own = Random.Range(0, 9999) });
    }
    void Give_(int k)
    {
        pods.told = 0; pods.last = k; pods.used[k] = true; Noise("capsula_mejora", Heart); shots.Ring(Heart, 26, Hue_(k)); if (k >= Pods.Perks_) { vigor += k == Pods.Heals ? Pods.Whole : Pods.Better; player.Vigor = vigor; if (k == Pods.Heals) { player.Whole(9999); player.stains.Clear(); } return; }
        var p = pods.offers[k]; pods.taken = p; pods.given.Clear(); if (p == Perk.Gamble) pods.given.AddRange(perks.Offer(2, Dice, p)); else pods.given.Add(p);
        foreach (var g in pods.given) { int was = player.Most; perks.Add(g); player.Whole(Math.Max(0, player.Most - was)); }
    }
    uint Hue_(int k) => k < Pods.Perks_ ? pods.offers[k]?.hue ?? 0xffffff : k == Pods.Heals ? 0x7dff9au : 0xffa040u;

    // ---- the offering
    // who takes it, in the window; and whether he is before it
    internal (int x, int y) IdolAt { get { var s = Site_("portal"); var (cx, cy) = Corner; return ((int)((s.spots[2].x + .5f) * Map.Point) - cx, (int)(s.spots[2].y * Map.Point) - cy); } }
    public bool AtIdol { get { if (level == null || pods == null || player.Dead || Inside || Site_("portal") == null) return false; var (x, y) = IdolAt; return Mathf.Abs(player.X + Player.Wide * .5f - x) < 34 && player.Y > y - 10 && player.Y < y + 40; } }
    public bool Offering => pods.chosen < 0 && pods.shuffles == 0 && player.Gold >= pods.Price;
    public bool Offer()
    {
        if (!AtIdol || !Offering) return false; int price = pods.Price; player.Gold -= price; pods.asked++; pods.shuffles = Pods.Shuffle; var (x, y) = IdolAt; Noise("tributo", new Vector2(x, y + 40)); var bowl = new Vector2(x, y + 36); for (int n = 0; n < 70; n++) given_.Add((Heart + Random.insideUnitCircle * 9, bowl + new Vector2(Random.Range(-8f, 8f), Random.Range(-1f, 3f)), -Random.Range(0, 34), Random.Range(0, 999))); return true;
    }
    readonly List<(Vector2 from, Vector2 to, int age, int own)> given_ = new List<(Vector2, Vector2, int, int)>();
    // the gold goes to it, grain by grain; and what has no face looks back
    void Worship(Action<int, int, Color32, float> put)
    {
        if (level == null || pods == null || Site_("portal") is not { spots: { Count: > 2 } }) return; var (x, y) = IdolAt; if (!grid.In(x, y)) return; for (int k = given_.Count - 1; k >= 0; k--) { var (from, to, age, own) = given_[k]; if (++age > 46) { given_.RemoveAt(k); continue; } given_[k] = (from, to, age, own); if (age < 0) continue; float t = age / 46f, e = t * t; var p = Vector2.Lerp(from, to, e) + new Vector2(Mathf.Sin(t * 7 + own) * 9 * (1 - t), Mathf.Sin(t * Mathf.PI) * (22 + own % 24)); for (int n = 0; n < 2; n++) put(Mathf.FloorToInt(p.x) + n, Mathf.FloorToInt(p.y), n == 0 ? new Color32(255, 236, 150, 255) : new Color32(220, 160, 40, 255), 1); if (own % 6 == 0) glow.Lamp((int)Mathf.Clamp(p.x, 0, W - 1), (int)Mathf.Clamp(p.y, 0, H - 1), new Vector3(1, .75f, .25f) * .6f); }
        float awake = pods.shuffles > 0 ? Mathf.Clamp01((Pods.Shuffle - pods.shuffles) / 40f) * Mathf.Clamp01(pods.shuffles / 40f) : 0; glow.Lamp(x, Mathf.Min(H - 1, y + 38), new Vector3(1, .74f, .3f) * (.5f + .06f * Mathf.Sin(frames * .07f) + 2.6f * awake)); if (awake <= 0) return;
        for (int side = -1; side <= 1; side += 2) for (int v = -1; v <= 1; v++) for (int u = -1; u <= 1; u++) put(x + side * 3 + u, y + 60 + v, new Color32(255, 246, 214, 255), awake * (u == 0 && v == 0 ? 1 : .55f)); glow.Lamp(x, Mathf.Min(H - 1, y + 60), new Vector3(1, .95f, .8f) * (3 * awake));
        for (int n = 0; n < 60; n++) { float a = n * .10472f + frames * .012f, r_ = 24 + 5 * Mathf.Sin(n * 1.7f + frames * .2f); put(x + Mathf.RoundToInt(Mathf.Cos(a) * r_), y + 64 + Mathf.RoundToInt(Mathf.Sin(a) * r_), new Color32(255, 210, 110, 255), .6f * awake); }
    }

    // ---- how they look. `put`: a cell of the window, a colour, and how much of it
    static Color32 Rgb(uint c) => new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);
    void Cabins(int from, int to, int low, int top)
    {
        if (level == null || pods == null) return; void Put(int x, int y, Color32 c, float much) { if (x < from || x >= to || y < low || y >= top || !grid.In(x, y)) return; int i = y * W + x; byte m = grid.mat[i]; if (m != (byte)Mat.Actor && (Holds_[m] || grid.held[i])) return; pixels[i] = Color32.Lerp(pixels[i], c, much); }
        for (int k = 0; k < Podding; k++)
        {
            if (!Near_(k, 1100)) continue; var pic = k < Pods.Perks_ ? Decor.Of("cabina", k) : k == Pods.Heals ? Decor.Of("cabina-sana", 0) : Decor.Of("cabina-vieja", olds_(level.map)[k - Pods.Olds].seed % 3); if (pic == null) continue; var (x, y) = PodAt(k); int x0 = x + pic.ax, y0 = y + pic.ay - Sinks; if (x0 - 90 > to || x0 + pic.w + 90 < from || y0 > top || y0 + pic.h < low) continue; bool on = pods.Works_(k); float dim = on ? 1 : k >= Pods.Olds ? 0 : .35f; if (on && k >= Pods.Olds) dim = Skin.Hash(frames >> 2, k, 7) < .16f || Skin.Hash(frames >> 5, k, 8) < .12f ? .15f : .9f;
            foreach (var (u, v, c) in pic.lights) if (grid.In(x0 + u, y0 + v)) { float shut = Math.Abs(u + pic.ax) < Half ? .35f + .65f * pods.open[k] : 1; glow.Lamp(x0 + u, y0 + v, c * (dim * .42f * shut)); }
            for (int v = 0; v < pic.h; v++) for (int u = 0; u < pic.w; u++) { var c = pic.p[v * pic.w + u]; if (c.a < 128) continue; bool shines = c.a == 254; c.a = 255; if (!on && shines) c = Color32.Lerp(c, new Color32(30, 30, 34, 255), .75f); Put(x0 + u, y0 + v, c, 1); }
            Screen_(k, x, y - Sinks, Put); if (k == pods.inside) continue; Arm_(k, x, y, Put); Door_(k, x, y, Put);
        }
        foreach (var p in gas) Cloud_(p, Put); Worship(Put);
    }
    void Screen_(int k, int x, int y, Action<int, int, Color32, float> put)
    {
        if (!pods.Works_(k) || k == Pods.Heals) return; var rows = (k < Pods.Perks_ ? pods.offers[k].icon : "...###.../..#...#../..#.#.#../.#######./#########/#.#####.#/..#####../..##.##../..##.##..").Split('/'); var c = Rgb(Hue_(k)); float beat = .82f + .18f * Mathf.Sin(frames * .09f + k); if (k >= Pods.Olds) beat *= Skin.Hash(frames >> 3, k, 9) < .2f ? .35f : .8f; for (int v = -6; v < 6; v++) for (int u = -10; u < 10; u++) put(x + u, y + 84 + v, Color32.Lerp(new Color32(6, 9, 14, 255), c, (v + frames / 6 & 3) == 0 ? .16f : .07f), 1);
        for (int v = 0; v < 9; v++) for (int u = 0; u < 9; u++) if (rows[8 - v][u] == '#') put(x - 5 + u, y + 80 + v, c, beat); if (grid.In(x, y + 84)) glow.Lamp(x, y + 84, new Vector3(c.r, c.g, c.b) * (1.6f / 255) * beat);
    }
    // two leaves that come out of the frame: steel round a pane, with a lamp down the edge where they meet
    void Door_(int k, int x, int y, Action<int, int, Color32, float> put)
    {
        int gone = Mathf.RoundToInt(pods.open[k] * Half); bool shut = pods.open[k] == 0, busy = pods.inside == k, old_ = k >= Pods.Olds; var lamp = !pods.Works_(k) ? new Color32(120, 24, 20, 255) : shut && !busy ? new Color32(255, 150, 50, 255) : busy && pods.since < Pods.Gives ? new Color32(255, 190, 70, 255) : new Color32(120, 255, 160, 255);
        for (int side = -1; side <= 1; side += 2) for (int u = 0; u < Half; u++)
        {
            int out_ = u + gone; if (out_ >= Half) continue; int X = side < 0 ? x - 1 - out_ : x + out_;      // u: from where they meet to the frame
            for (int v = 1; v < Tall_; v++)
            {
                bool rim = u == 0 || u == 1 && v > 41 || v < 12 || v > Tall_ - 6 || v is >= 41 and < 44 || u > Half - 3; if (rim)
                {
                    float light = .5f + .16f * Skin.Hash(u, v / 2, k + 3) + (u == 1 || v == 11 || v == 43 || v == Tall_ - 1 ? .22f : 0) - (u == 0 || v == 12 || v == 41 || v == 1 ? .2f : 0); var c = Color32.Lerp(new Color32(30, 34, 40, 255), k == Pods.Heals ? new Color32(214, 224, 226, 255) : new Color32(176, 184, 186, 255), light); if (old_) c = Color32.Lerp(new Color32(34, 24, 20, 255), Skin.Hash(u / 3, v / 4, k + 31) < .4f ? new Color32(122, 110, 104, 255) : new Color32(158, 92, 56, 255), light); if (v is >= 4 and < 9 && u is > 2 and < Half - 3) c = (u * side + v + 40) % 8 < 4 ? new Color32(190, 148, 44, 255) : new Color32(26, 25, 28, 255); if (u < 2 && v is > 46 and < 60) c = lamp; put(X, y + v, c, 1); continue;
                }
                int gleam = (u * side + v * 2 + 200) % 46; if (old_) { bool crack = Mathf.Abs((v - 58) - (u - 3) * 1.6f * side - 3 * Mathf.Sin(u * .9f)) < .8f && v > 44 || Mathf.Abs((v - 24) + (u - 9) * 1.1f * side) < .8f && v < 40; put(X, y + v, crack ? new Color32(196, 200, 186, 255) : new Color32(104, 96, 74, 255), crack ? .5f : .26f + .22f * Skin.Hash(u / 2, v / 3, k + 11)); continue; } put(X, y + v, gleam is < 5 or 8 or 9 ? new Color32(214, 240, 242, 255) : new Color32(96, 158, 164, 255), gleam < 5 ? .2f : gleam is 8 or 9 ? .13f : .13f);
            }
        }
        if (grid.In(x, y + 30)) glow.Lamp(x, y + 30, new Vector3(lamp.r, lamp.g, lamp.b) * (.9f / 255));
    }
    // the arm hangs from the roof of it, folded; at work it goes from one place of him to another, and burns
    static readonly Vector2[] Spots = { new Vector2(9, 27), new Vector2(-8, 24), new Vector2(6, 15), new Vector2(-7, 11), new Vector2(8, 20), new Vector2(-5, 33), new Vector2(5, 31) };
    void Arm_(int k, int x, int y, Action<int, int, Color32, float> put)
    {
        var root = new Vector2(x, y + 65); var rest = new Vector2(x + 9, y + 56); var tip = rest; bool burns = false; if (k == pods.inside && pods.since > Pods.Works - 24 && pods.since < Pods.Gives + 24)
        {
            // (half of each turn it goes there, and half it works)
            const int Turn = 26; float t = pods.since - (Pods.Works - 24); int n = (int)(t / Turn); float part = t % Turn / Turn; Vector2 At(int i) => i < 0 || i * Turn >= Pods.Gives - Pods.Works + 24 ? rest : new Vector2(x, y) + Spots[(i + k * 3) % Spots.Length]; float go = Mathf.Clamp01(part * 2.2f); go = go * go * (3 - 2 * go); tip = Vector2.Lerp(At(n - 1), At(n), go); burns = go >= 1 && At(n) != rest; if (burns) tip += new Vector2(Mathf.Sin(t * .9f), Mathf.Cos(t * .7f)) * 1.3f;
        }
        const float A = 27, B = 29; var d = tip - root; float far = Mathf.Clamp(d.magnitude, 4, A + B - .5f), bend = (float)Math.Acos(Mathf.Clamp((A * A + far * far - B * B) / (2 * A * far), -1, 1)), way = Mathf.Atan2(d.y, d.x) + (tip.x > x ? -bend : bend); var elbow = root + new Vector2(Mathf.Cos(way), Mathf.Sin(way)) * A; elbow.x = Mathf.Clamp(elbow.x, x - Half + 3, x + Half - 3); elbow.y = Mathf.Min(elbow.y, y + 62);
        void Bar(Vector2 a, Vector2 b, float r, Color32 c) { var w = b - a; float l = Mathf.Max(1, w.magnitude); var s = new Vector2(-w.y, w.x) / l; for (float f = 0; f <= l; f += .5f) for (float g = -r; g <= r; g += .5f) { var p = a + w * (f / l) + s * g; float up = (s.y >= 0 ? g : -g) / r; put(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y), Color32.Lerp(new Color32(24, 26, 32, 255), c, .45f + .4f * up), 1); } }
        void Joint(Vector2 p, int r, Color32 c) { for (int v = -r; v <= r; v++) for (int u = -r; u <= r; u++) if (u * u + v * v <= r * r + 1) put(Mathf.FloorToInt(p.x) + u, Mathf.FloorToInt(p.y) + v, u * u + v * v > r * r - 1 ? new Color32(28, 30, 36, 255) : c, 1); }
        Joint(root, 3, new Color32(90, 98, 104, 255)); Bar(root, elbow, 1.4f, new Color32(204, 210, 208, 255)); Joint(elbow, 2, new Color32(226, 150, 52, 255)); Bar(elbow, tip, 1, new Color32(214, 218, 214, 255)); Joint(tip, 1, new Color32(60, 66, 74, 255));
        if (!burns) return; var hue = Rgb(Hue_(k)); for (int n = 0; n < 16; n++) { uint h = (uint)(frames * 7919 + n * 104729) * 2654435761u; float a = (h >> 8 & 1023) / 1023f * 6.283f, r = (h >> 20 & 255) / 255f * 7; put(Mathf.RoundToInt(tip.x + Mathf.Cos(a) * r), Mathf.RoundToInt(tip.y + Mathf.Sin(a) * r), n % 3 == 0 ? new Color32(255, 255, 255, 255) : hue, 1 - r / 9); }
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
        front_ ??= new Texture2D(Fw, Fh) { filterMode = FilterMode.Point }; Array.Clear(glass); var (px, py) = PodAt(pods.inside); int x0 = px - Fw / 2, y0 = py - 6;
        void Put(int X, int Y, Color32 c, float much) { int u = X - x0, v = Y - y0; if (u < 0 || v < 0 || u >= Fw || v >= Fh || Ground_(X, Y)) return; int i = v * Fw + u; var was = glass[i]; float a = was.a / 255f, all = much + a * (1 - much); if (all <= 0) return; byte Mix(byte n, byte o) => (byte)Mathf.Clamp(Mathf.RoundToInt((n * much + o * a * (1 - much)) / all), 0, 255); glass[i] = new Color32(Mix(c.r, was.r), Mix(c.g, was.g), Mix(c.b, was.b), (byte)Mathf.RoundToInt(all * 255)); }
        Arm_(pods.inside, px, py, Put); Door_(pods.inside, px, py, Put); foreach (var p in gas) if (Mathf.Abs(p.at.x - px) < Fw / 2 + 8) Cloud_(p, Put); front_.SetPixels32(glass); front_.Apply(); GUI.DrawTexture(new Rect(x + x0 * scale, y + (H - y0 - Fh) * scale, Fw * scale, Fh * scale), front_);
    }

    // ---- what is said of them
    void Told(float x, float y, int scale)
    {
        if (level == null || pods == null) return; float Line(int n) => 17 * n * bar.Scale; Vector2 Over_(int k) { var (px, py) = PodAt(k); return new Vector2(x + px * scale, y + (H - py - 122) * scale); }
        if (AtIdol) { var (ix, iy) = IdolAt; var over = new Vector2(x + ix * scale, y + (H - iy - 100) * scale); bool may = Offering; string price = pods.Price + " de oro"; bar.Sign(over - new Vector2(0, Line(1)), pods.shuffles > 0 ? "Algo mira" : pods.chosen >= 0 ? "Ya no escucha" : may ? Input.Name(KeyCode.E) + "  Ofrendar " + price : "Pide " + price, true); if (pods.chosen < 0 && pods.shuffles == 0) bar.Sign(over, "A cambio, otras tres mejoras", false); }
        if (pods.last >= 0 && pods.told < 420 && Near_(pods.last, 330))
        {
            var over = Over_(pods.last); if (pods.last >= Pods.Perks_) { bar.Sign(over - new Vector2(0, Line(1)), pods.last == Pods.Heals ? "Como nuevo" : "Traje reforzado", true); bar.Sign(over, "Vida máxima +" + (pods.last == Pods.Heals ? Pods.Whole : Pods.Better) + (pods.last == Pods.Heals ? ", y la vida completa" : ". No cura"), false); }
            else for (int n = 0; n < pods.given.Count; n++) { var g = pods.given[n]; bar.Sign(over - new Vector2(0, Line(2 * (pods.given.Count - n) - 1)), g.name, true); bar.Sign(over - new Vector2(0, Line(2 * (pods.given.Count - n) - 2)), g.about, false); }
        }
        if (Inside) return; int at = AtPod; for (int k = 0; k < Podding; k++)
        {
            if (!Near_(k, 330) || k == pods.last && pods.told < 420) continue; var over = Over_(k);
            if (k >= Pods.Perks_) { if (pods.used[k]) continue; string name = k == Pods.Heals ? "Cápsula de curación" : "Cápsula abandonada"; if (at != k) { if (at < 0) bar.Sign(over, name, false); continue; } bar.Sign(over - new Vector2(0, Line(1)), Input.Name(KeyCode.E) + "  " + name, true); bar.Sign(over, k == Pods.Heals ? "Cura todo y suma " + Pods.Whole + " de vida máxima" : "Suma " + Pods.Better + " de vida máxima. No cura", true); continue; }
            if (pods.chosen >= 0 || pods.shuffles > 0 || pods.offers[k] is not Perk p) continue; if (at < 0) { bar.Sign(over, p.name, false); continue; } if (k != at) continue;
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
