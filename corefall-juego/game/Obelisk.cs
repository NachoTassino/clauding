using System;
using System.Collections.Generic;
using System.IO;
using Core;
using Engine;
using Random = Engine.Random;
using Vector2 = Engine.Vector2;

// The obelisk. It wakes when he comes near: it gathers light for three seconds, lets it go, and those of the abyss come; when none is left it begins again, five times, each with worse ones than the last. The tablet beside
// it counts them, in five lights along a spiral that go out from the outside in. Who leaves the place takes what he has won until then: it reaches him through a rift. Awake, nothing breaks it; asleep, it can be
// broken, and somebody minds. And from when it wakes on, the ground about it turns into uranium, slowly, from its foot out
public sealed class Rite
{
    public const int Waves = 5, Gathers = 180, Near = 30, Turns = 500; public const float Spreads = 1 / 60f;      // steps it gathers light for; cells from which he wakes it, and to which the ground turns; and cells a step
    public enum State : byte { Sleeps, Gathers, Fights, Over }
    public State state; public int x, y, wave, since, won; public float turned; public readonly List<Actor> foes = new List<Actor>();      // x, y: its foot, in the world; wave: from 1; won: how many he has got through
    public bool Awake => state is State.Gathers or State.Fights;
    // who comes each time
    public static readonly (string who, int many)[][] Comes =
    {
        new[] { ("deriva", 4) }, new[] { ("deriva", 3), ("medusa", 2) }, new[] { ("deriva", 2), ("medusa", 3), ("*3", 1) }, new[] { ("medusa", 3), ("*3", 2), ("*4", 1) }, new[] { ("medusa", 3), ("*3", 4), ("*4", 1), ("catedral", 1) },
    };
    // "*3": any of the abyss of that level
    public static string Who(string id) { if (id[0] != '*') return id; int level = id[1] - '0'; var all = Array.FindAll(ActorType.All, t => t.side == Faction.Abyss && t.level == level && !ActorType.Of_another(t.id)); return all[Random.Range(0, all.Length)].id; }
    public void Write(BinaryWriter w, List<Actor> all) { w.Write((byte)state); foreach (int v in new[] { x, y, wave, since, won }) w.Write(v); w.Write(turned); var alive = all.FindAll(a => !a.Dead); var at = foes.ConvertAll(f => alive.IndexOf(f)).FindAll(k => k >= 0); w.Write(at.Count); foreach (int k in at) w.Write(k); }
    public static Rite Read(BinaryReader r, List<Actor> all)
    {
        var o = new Rite { state = (State)Math.Min((byte)3, r.ReadByte()), x = r.ReadInt32(), y = r.ReadInt32(), wave = Math.Clamp(r.ReadInt32(), 0, Waves), since = Math.Max(0, r.ReadInt32()), won = Math.Clamp(r.ReadInt32(), 0, Waves), turned = Mathf.Clamp(r.ReadSingle(), 0, Turns) }; for (int n = Math.Clamp(r.ReadInt32(), 0, 999); n > 0; n--) { int k = r.ReadInt32(); if (k >= 0 && k < all.Count) o.foes.Add(all[k]); } return o;
    }
}

public partial class App
{
    internal readonly List<Rite> rites = new List<Rite>(); internal struct Rift { public int x, y, won, age; } internal readonly List<Rift> rifts = new List<Rift>(); const int Opens_ = 60, Shuts_ = 230;
    internal Rite Rite_(int x, int y) => rites.Find(r => r.x == x && r.y == y);
    static readonly Vector3 Abyss = new Vector3(.72f, .38f, 1);

    // one step of an obelisk that stands at (x, y) of the window; true when it is no more
    bool Stirs(Deco d, Decor.Pic p, int x, int y)
    {
        var r = Rite_(d.x, d.y); if (r == null) rites.Add(r = new Rite { x = d.x, y = d.y }); float dx = player.X + Player.Wide * .5f - x, dy = player.Y - y; int harm = Pierced(d, p, x, y);
        if (r.Awake) { if (harm > 0) for (int k = 0; k < 8; k++) exhaust.Spark(new Vector2(x + Random.Range(-10f, 10f), y + Random.Range(10f, p.h * .8f)), new Color(.9f, .7f, 1), new Color(.4f, .1f, .8f)); }
        else
        {
            d.hurt += harm; if (d.hurt >= 90 || d.less > p.full * .35f)
            {
                bodies.Fall(d.kind, d.look, d.flip, d.gone, x + (d.flip ? -(p.ax + p.w) : p.ax), y + p.ay); Crumble(d, p, x, y, 2); Noise("explosion", new Vector2(x, y + 40)); waves.Add((x, y + 40, 90, .7f, 0)); Summon(r, x, y, ("*3", 2), ("*4", 1)); rites.Remove(r); return true;
            }
        }
        r.since++; switch (r.state)
        {
            case Rite.State.Sleeps: if (!player.Dead && hunted && dx * dx + (dy - 10) * (dy - 10) < Rite.Near * Rite.Near + 600) Gathers(r, x, y); break;
            case Rite.State.Gathers:
                if (Random.value < r.since / (float)Rite.Gathers) { float a = Random.Range(0, 6.283f), far = Random.Range(24f, 60f); var at = new Vector2(x, y + p.h * .6f); exhaust.Spark(at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * far * (1 - r.since / 260f), new Color(.95f, .8f, 1), new Color(.5f, .2f, 1)); }
                if (r.since >= Rite.Gathers) { r.state = Rite.State.Fights; r.since = 0; Noise("explosion", new Vector2(x, y + 40)); waves.Add((x, y + p.h / 2, 80, .35f, 0)); shots.Ring(new Vector2(x, y + p.h / 2), 60, 0xc890ff); r.foes.Clear(); Summon(r, x, y, Rite.Comes[r.wave - 1]); } break;
            case Rite.State.Fights: if (r.since > 30 && !r.foes.Exists(f => !f.Dead && actors.list.Contains(f))) { r.won = r.wave; if (r.wave == Rite.Waves) Ends_(r, x, y); else Gathers(r, x, y); } break;
        }
        // out of the place: a window to each side of it
        if (r.Awake && (player.Dead || Mathf.Abs(dx) > WideView * .5f + 40 || Mathf.Abs(player.Y - y - 60) > HighView * .5f + 60)) Ends_(r, x, y); if (r.state != Rite.State.Sleeps && r.turned < Rite.Turns) Turns__(r, x, y); return false;
    }
    void Gathers(Rite r, int x, int y) { r.state = Rite.State.Gathers; r.since = 0; r.wave++; Noise("tributo", new Vector2(x, y + 50)); }
    void Ends_(Rite r, int x, int y)
    {
        r.state = Rite.State.Over; r.since = 0; r.foes.Clear(); if (r.won == 0 || player.Dead) return; int side = r.won == Rite.Waves ? (player.X < x ? -1 : 1) * 60 + x - (int)player.X : figure.Facing < 0 ? -34 : 34, rx = Mathf.Clamp((int)player.X + side, 20, W - 20), ry = (int)player.Y + 8; if (Ground_(rx, ry)) rx = (int)player.X + Player.Wide / 2; for (int k = 0; k < 300 && !Ground_(rx, ry - 1); k++) ry--;
        rifts.Add(new Rift { x = rx, y = ry, won = r.won }); Noise("tributo", new Vector2(rx, ry + 24));
    }
    void Summon(Rite r, int x, int y, params (string who, int many)[] of)
    {
        foreach (var (who, many) in of) for (int n = 0; n < many; n++)
        {
            var t = ActorType.Of(Rite.Who(who)); int w = t.box.w / 2 + 2, h = t.box.h + 2; for (int k = 0; k < 60; k++)
            {
                int u = x + Random.Range(60, 330) * (Random.value < .5f ? -1 : 1), v = y + Random.Range(30, 190); if (t.gait != Gait.Flies) { for (int f = 0; f < 260 && !Ground_(u, v - 1); f++) v--; v++; } bool free = grid.In(u, v); for (int b = 0; b <= h && free; b += 6) for (int a = -w; a <= w; a += 6) if (Ground_(u + a, v + b)) { free = false; break; } if (!free || Mathf.Abs(u - player.X) < 40) continue;
                if (actors.Add(t, new Vector2(u, v)) is not Actor one) continue; r.foes.Add(one); shots.Ring(new Vector2(u, v + h / 2), h / 2 + 12, 0xc890ff); for (int s = 0; s < 14; s++) exhaust.Spark(new Vector2(u + Random.Range(-w, w), v + Random.Range(0, h)), new Color(.9f, .7f, 1), new Color(.3f, .05f, .7f)); break;
            }
        }
    }
    // the ground turns, a cell further out each second: a part of the ring in each step
    void Turns__(Rite r, int x, int y)
    {
        float was = r.turned; r.turned += Rite.Spreads; int ring = (int)was; float a0 = (was - ring) * 6.2832f, wide = 6.2832f * Rite.Spreads, step = .6f / Mathf.Max(1, ring); for (float a = a0; a < a0 + wide; a += step)
        {
            float far = ring + 16 * (Skin.Value(a * 40, 7, 13, 9, r.x & 1023) - .5f) * Mathf.Min(1, ring / 40f); for (float k = 0; k < 1.6f; k += .7f)
            {
                int X = x + Mathf.RoundToInt(Mathf.Cos(a) * (far + k)), Y = y + Mathf.RoundToInt(Mathf.Sin(a) * (far + k)); if (!grid.In(X, Y) || grid.Holds(X, Y)) continue; var m = grid.Get(X, Y); if (Core.Material.All[(int)m].kind is not (Kind.Static or Kind.Powder) || m is Mat.Actor or Mat.Sill or Mat.Barrier or Mat.Uranium or Mat.GoldDust or Mat.Steel) continue; grid.Set(X, Y, Mat.Uranium);
            }
        }
    }
    // what he won, that comes to him: more, and better, for each time he got through
    void Rifts()
    {
        for (int k = rifts.Count - 1; k >= 0; k--)
        {
            var f = rifts[k]; f.age++; rifts[k] = f; if (f.age >= Shuts_ || !grid.In(f.x, f.y)) { rifts.RemoveAt(k); continue; }
            if (f.age == Opens_ && level != null) { Reward(f.x, f.y + 6, f.won); shots.Ring(new Vector2(f.x, f.y + 26), 30, 0xc890ff); }
            if (f.age > Opens_ && f.age < Opens_ + 60) for (int n = 0; n < f.won; n++) grid.Spout(f.x + Random.Range(-4, 5), f.y + Random.Range(16, 34), Mat.GoldDust, Random.Range(-.9f, .9f), Random.Range(.4f, 1.4f));
        }
    }
    internal void Reward(int x, int y, int won) => new Furnisher(this, new Map.Site { kind = "obelisco", seed = steps + x }).Prize(x, y, won);
    sealed partial class Furnisher { // (what he has won is there, though there is no room to put it down well)
        void Give(string kind, object thing, int x, int y) { int f = Floor(x, y); if (Math.Abs(f - y) > 60) { x = (int)a.player.X + Player.Wide / 2; f = Floor(x, y); } (Set(kind, Look(thing), x, y) ?? Put(kind, Look(thing), x, f, null, Deco.How.Rests)).holds = thing; }
        // as many modules as waves, none twice, and a weapon of that level
        public void Prize(int x, int y, int won)
        {
            var given = new HashSet<Part>(); while (given.Count < won) given.Add(Core.Module.Found(d)); int k_ = 0; foreach (var p in given) { int k = k_++; Give("modulo", p, x - 26 + k * 10, y); }
            var all = Array.FindAll(WeaponType.All, t => t.level == won && t != WeaponType.Starter); var w = Weapon.Born(all[d.Next(all.Length)], d); for (int k = 0; k < 1 + won / 2; k++) w.slots[d.Next(w.slots.Length)] = Piece(.25f * won); Give("arma", w, x + 34, y);
        }
    }

    // ---- how they look: the light in it, that of the tablet, and the rifts
    static readonly (int x, int y)[] Spiral = Array.ConvertAll(new[] { 0, 1, 2, 3, 4 }, k => { float t = k / 4f, r = 19 * Mathf.Pow(1 - t, .75f), a = Mathf.PI / 2 + t * 9.4248f; return (Mathf.RoundToInt(Mathf.Cos(a) * r), 31 + Mathf.RoundToInt(Mathf.Sin(a) * r)); });
    void Rites(Canvas pixels, int from, int to, int low, int top)
    {
        void Dot(int X, int Y, Color32 c, float much) { if (X < from || X >= to || Y < low || Y >= top || Ground_(X, Y)) return; int i = Y * W + X; pixels[i] = Color32.Lerp(pixels[i], c, Mathf.Clamp01(much)); } if (decos == null) return; var (cx, cy) = Corner;
        foreach (var d in decos)
        {
            if (d.kind is not ("obelisco" or "tableta")) continue; int x = d.x - cx, y = d.y - cy; if (!grid.In(x, y) || Mathf.Abs(x - player.X) > 1100) continue;
            if (d.kind == "tableta")
            {
                Rite r = null; foreach (var o in rites) if (Mathf.Abs(o.x - d.x) < 260 && Mathf.Abs(o.y - d.y) < 160) r = o; int out_ = r == null ? 0 : r.state == Rite.State.Over && r.won == Rite.Waves ? 5 : r.wave;
                for (int k = 0; k < 5; k++) { var (u, v) = Spiral[k]; if (d.flip) u = -u; bool on = k >= out_; float beat = on ? .85f + .15f * Mathf.Sin(frames * .05f + k) : 1; for (int b = -2; b <= 2; b++) for (int a = -2; a <= 2; a++) { int far = a * a + b * b; if (far > 5) continue; Dot(x + u + a, y + v + b, on ? far < 2 ? new Color32(255, 246, 255, 255) : new Color32(206, 130, 255, 255) : new Color32(26, 20, 34, 255), on ? (far > 4 ? .55f : 1) * beat : .9f); } if (on) glow.Lamp(x + u, Mathf.Clamp(y + v, 0, H - 1), Abyss * (.8f * beat)); } continue;
            }
            var it = Rite_(d.x, d.y); if (it == null || !it.Awake) continue; float t = it.state == Rite.State.Gathers ? it.since / (float)Rite.Gathers : Mathf.Max(0, 1 - it.since / 40f); if (t <= 0) continue; t *= .85f + .15f * Mathf.Sin(frames * (.2f + .5f * t)); var p = d.Pic; int x0 = x + (d.flip ? -(p.ax + p.w) : p.ax), y0 = y + p.ay;
            bool Has(int u, int v) => u >= 0 && v >= 0 && u < p.w && v < p.h && p.p[v * p.w + u].a >= 128 && (d.gone == null || !d.gone[v * p.w + u]);
            for (int v = -5; v < p.h + 5; v++) for (int u = -5; u < p.w + 5; u++) { int U = d.flip ? p.w - 1 - u : u; if (Has(U, v)) { float line = .5f + .5f * Mathf.Sin(v * .35f - frames * .18f + Skin.Hash(u / 3, v / 5, 3) * 5); Dot(x0 + u, y0 + v, Color32.Lerp(new Color32(150, 70, 255, 255), new Color32(255, 240, 255, 255), line * t), t * (.25f + .55f * line)); } else for (int far = 1; far <= 5; far++) if (Has(U - far, v) || Has(U + far, v) || Has(U, v - far) || Has(U, v + far)) { Dot(x0 + u, y0 + v, new Color32(190, 110, 255, 255), t * .7f / far); break; } }
            for (int v = 8; v < p.h; v += 14) glow.Lamp(x, Mathf.Min(H - 1, y + v), Abyss * (3 * t));
        }
        foreach (var f in rifts)
        {
            float open = Mathf.Clamp01(f.age / 40f) * Mathf.Clamp01((Shuts_ - f.age) / 40f), rx = 15 * open, ry = 27 * (.3f + .7f * open); int y = f.y + 29; for (int v = -34; v <= 34; v++) for (int u = -22; u <= 22; u++) { float far = Mathf.Sqrt(u * u / Mathf.Max(.1f, rx * rx) + v * v / (ry * ry)); if (far > 1.25f) continue; float turn = Mathf.Sin(Mathf.Atan2(v, u) * 3 + far * 9 - f.age * .22f); Dot(f.x + u, y + v, far > .82f ? new Color32(240, 200, 255, 255) : turn > .3f ? new Color32(150, 80, 240, 255) : new Color32(28, 8, 52, 255), far > 1 ? 1.2f * (1.25f - far) * 3 * open : open); }
            if (grid.In(f.x, y)) glow.Lamp(f.x, y, Abyss * (3.4f * open));
        }
    }
}
