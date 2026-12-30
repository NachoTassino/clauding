using System;
using System.Collections.Generic;
using Core;
using Engine;
using Random = Engine.Random;
using Vector2 = Engine.Vector2;

// What is more than decoration: things of the place that go off as a barrel does when they are shot, burnt or caught in another explosion; what grows, that burns away and lets out its gas; and what does harm by itself,
// as vents that spit fire and stones that come down on who goes under them. A new one is a row
public partial class App
{
    // looks: which of its pictures; often: one in so many of them; stands: the harm it takes; r: how large the explosion, 0 for none; holds, amount: what comes out; energy: with what
    sealed class Burster { public string kind; public int[] looks; public int often = 1, stands = 1, r, amount; public Mat holds, energy; public string sound = "explosion"; }
    static readonly Burster[] Charges =
    {
        new Burster { kind = "huevos", looks = new[] { 0, 1, 2, 3 }, often = 3, r = 15, holds = Mat.Acid, amount = 90 }, new Burster { kind = "saco", often = 2, r = 13, holds = Mat.Acid, amount = 70 }, new Burster { kind = "saco-luz", stands = 3, r = 20, holds = Mat.FungusGas, amount = 140, energy = Mat.Fire },
        new Burster { kind = "fogata", looks = new[] { 1 }, stands = 3, r = 46, holds = Mat.Oil, amount = 220, energy = Mat.Fire }, new Burster { kind = "generador", stands = 14, r = 34, energy = Mat.Spark }, new Burster { kind = "tanque", stands = 16, r = 52, holds = Mat.Oil, amount = 420, energy = Mat.Fire },
        new Burster { kind = "tanque-frio", stands = 10, r = 34, holds = Mat.Freezing, amount = 220, energy = Mat.Frost }, new Burster { kind = "tubo", looks = new[] { 0, 1, 2, 5 }, often = 2, stands = 4, r = 12, holds = Mat.Acid, amount = 140 }, new Burster { kind = "reactor", stands = 40, r = 80, energy = Mat.Radiation },
        new Burster { kind = "perforadora", stands = 18, r = 36, holds = Mat.Oil, amount = 120, energy = Mat.Fire }, new Burster { kind = "bomba", stands = 12, r = 26, holds = Mat.Oil, amount = 160, energy = Mat.Fire }, new Burster { kind = "seta", looks = new[] { 0, 1, 2 }, often = 2, stands = 6, holds = Mat.FungusGas, amount = 170, sound = "impacto" }, new Burster { kind = "hongo", often = 2, stands = 2, holds = Mat.FungusGas, amount = 60, sound = "impacto" },
    };
    static readonly HashSet<string> Fungal = new HashSet<string> { "hongo", "seta", "hilos", "musgo-luz", "saco-luz" }, Kindles = new HashSet<string> { "hongo", "seta", "hilos", "musgo-luz", "saco-luz", "saco", "tela", "trapos", "liana", "raiz", "bandera", "musgo", "capullo" };
    internal static bool Charged(Deco d) => Charge_(d) != null;
    static Burster Charge_(Deco d) { if (d.spent) return null; foreach (var c in Charges) if (c.kind == d.kind && !d.heap && (c.looks == null || Array.IndexOf(c.looks, d.look) >= 0) && (uint)(d.x * 31 + d.y * 17) % c.often == 0) return c; return null; }

    // the harm that what was fired in this step does to it as it goes through its picture; and that goes no further
    Vector2 pierced;
    int Pierced(Deco d, Decor.Pic p, int x, int y)
    {
        int harm = 0; int x0 = x + (d.flip ? -(p.ax + p.w) : p.ax), y0 = y + p.ay; foreach (var (a, b, s) in shots.paths)
        {
            if (Mathf.Max(a.x, b.x) < x0 || Mathf.Min(a.x, b.x) > x0 + p.w || Mathf.Max(a.y, b.y) < y0 || Mathf.Min(a.y, b.y) > y0 + p.h) continue; float far = (b - a).magnitude; for (float k = 0; k <= far; k += 2)
            {
                var at = Vector2.Lerp(a, b, far == 0 ? 0 : k / far); int u = Mathf.FloorToInt(at.x) - x0, v = Mathf.FloorToInt(at.y) - y0; if (u < 0 || v < 0 || u >= p.w || v >= p.h) continue; if (d.flip) u = p.w - 1 - u; int i = v * p.w + u; if (p.p[i].a < 128 || d.gone != null && d.gone[i]) continue; pierced = at;
                harm += Mathf.Max(1, s.kind.harm + s.kind.splash); if (s.kind.cuts == 0 && s.kind.eats == 0) { s.at = at; s.life = Mathf.Min(s.life, s.age); } break;
            }
        }
        return harm;
    }
    bool Aflame(Deco d, Decor.Pic p, int x, int y, out int u, out int v)
    {
        int x0 = d.flip ? -(p.ax + p.w) : p.ax; for (int n = 0; n < 10; n++) { u = x0 + Random.Range(0, p.w); v = p.ay + Random.Range(0, p.h); if (grid.In(x + u, y + v) && (grid.Get(x + u, y + v) is Mat.Fire or Mat.Lava or Mat.Plasma || grid.OnFire((y + v) * W + x + u))) return true; } u = v = 0; return false;
    }

    // one step of one of them; true when nothing is left of it
    bool Volatile(Deco d, Decor.Pic p, int x, int y)
    {
        if (d.kind == "respiradero") Spits(d, p, x, y); else if (d.kind == "estalactita" && Looms(d, p, x, y)) return true;
        bool fire = Kindles.Contains(d.kind) && d.lit == 0 || d.kind != "fogata" && Array.Exists(Charges, c => c.kind == d.kind); int fu = 0, fv = 0; fire = fire && (steps + d.own) % 5 == 0 && Aflame(d, p, x, y, out fu, out fv);
        if (Charge_(d) is Burster c)
        {
            if (d.fuse > 0) { if (--d.fuse > 0) return false; } else
            {
                d.hurt += Pierced(d, p, x, y); if (fire) d.hurt += 3; bool near = false; foreach (var b in grid.blasts) { float far = new Vector2(b.x - x, b.y - y - p.h / 2).magnitude; near |= far < b.r + 12; } if (d.hurt < c.stands && !near) goto burns; if (near) { d.fuse = Random.Range(3, 11); return false; }
            }
            int cx = x, cy = y + p.ay + p.h / 2; if (c.r > 0) grid.Detonate(cx, cy, c.r, c.holds, c.amount, c.energy); else { grid.Spill(cx, cy, c.holds, c.amount); Crumble(d, p, x, y, 1.6f); } Noise(c.sound, new Vector2(cx, cy)); if (d.kind != "huevos") return true; d.spent = true; d.look = 4 + d.own % 3; d.gone = null; d.less = 0; return false;
        }
        burns: if (!Kindles.Contains(d.kind)) return false; if (fire) { d.lit = 1; d.litU = fu; d.litV = fv; } if (d.lit == 0) return false;
        // the fire goes out from where it took, and what it has gone over is no more
        float was = d.lit, now = d.lit += .45f; int x0 = d.flip ? -(p.ax + p.w) : p.ax; bool gas = Fungal.Contains(d.kind), left = false; for (int i = 0; i < p.p.Length; i++)
        {
            if (p.p[i].a < 128 || d.gone != null && d.gone[i]) continue; int u = d.flip ? x0 + p.w - 1 - i % p.w : x0 + i % p.w, v = p.ay + i / p.w; float far = Mathf.Sqrt((u - d.litU) * (u - d.litU) + (v - d.litV) * (v - d.litV)) * (.75f + .5f * Skin.Hash(u, v, d.own)); if (far > now) { left = true; continue; }
            (d.gone ??= new bool[p.p.Length])[i] = true; d.less++; if (grid.Get(x + u, y + v) != Mat.Air) continue; float roll = Random.value; if (roll < .3f) grid.Set(x + u, y + v, Mat.Fire); else if (gas && roll < .62f) grid.Set(x + u, y + v, Mat.FungusGas);
        }
        return !left;
    }
    // a vent: every so often it hisses, and then a jet of fire comes out of it
    void Spits(Deco d, Decor.Pic p, int x, int y)
    {
        const int Turn = 460, Warns = 70, Lasts = 75; int t = (steps + d.own * 7) % Turn, top = y + p.ay + p.h * 3 / 4; if (t >= Warns + Lasts || !grid.In(x, top + 2)) return; if (t < Warns) { if (t % 5 == 0) exhaust.Spark(new Vector2(x + Random.Range(-2f, 2f), top), new Color(1, .75f, .3f), new Color(1, .35f, .05f)); return; } if (t == Warns) Noise("chorro", new Vector2(x, top));
        for (int n = 0; n < 3; n++) grid.Spout(x + Random.Range(-2, 3), top + Random.Range(0, 3), Mat.Fire, Random.Range(-.3f, .3f), 2); float reach = 52 * Mathf.Sin(Mathf.PI * (t - Warns) / Lasts); for (int k = 0; k < 9; k++) { int v = top + (int)(reach * Random.value), u = x + (int)(Random.Range(-1f, 1f) * (2 + (v - top) * .09f)); if (grid.Get(u, v) == Mat.Air) grid.Set(u, v, Mat.Fire); }
    }
    // a stalactite that was only just holding: who goes under it hears it crack, and has a moment
    bool Looms(Deco d, Decor.Pic p, int x, int y)
    {
        if (d.how != Deco.How.Hangs || p.h < 18 || (uint)(d.x * 13 + d.y * 7) % 5 > 1 || d.holds != null) return false; if (d.fuse == 0)
        {
            if (player.Dead || !hunted || Mathf.Abs(player.X + Player.Wide * .5f - x) > 15 || player.Y > y || y - player.Y > 260) return false; for (int v = (int)player.Y + player.High; v < y + p.ay; v += 4) if (Ground_(x, v)) return false; d.fuse = 34; Noise("impacto", new Vector2(x, y + p.h), .7f); return false;
        }
        if (d.fuse % 4 == 0) exhaust.Spark(new Vector2(x + Random.Range(-5f, 5f), y + p.ay + p.h - 3), new Color(.6f, .6f, .62f), new Color(.3f, .3f, .32f)); if (--d.fuse > 1) return false; bodies.Fall(d.kind, d.look, d.flip, d.gone, x + (d.flip ? -(p.ax + p.w) : p.ax), y + p.ay); return true;
    }

    // ---- what is too light to come down whole: it comes apart in the air, and is gone before it lands. Only drawn
    struct Fleck { public Vector2 at, speed; public Color32 hue; public int age, life; } readonly List<Fleck> flecks = new List<Fleck>();
    void Crumble(Deco d, Decor.Pic p, int x, int y, float wild = .5f)
    {
        int x0 = x + (d.flip ? -(p.ax + p.w) : p.ax); for (int i = 0; i < p.p.Length && flecks.Count < 6000; i++) { var c = p.p[i]; if (c.a < 128 || d.gone != null && d.gone[i] || Random.value < .25f) continue; c.a = 255; int u = d.flip ? p.w - 1 - i % p.w : i % p.w; flecks.Add(new Fleck { at = new Vector2(x0 + u + .5f, y + p.ay + i / p.w + .5f), speed = new Vector2(Random.Range(-wild, wild), Random.Range(-.2f, .3f)), hue = c, life = Random.Range(22, 62) }); }
    }
    void Flecks() { for (int k = flecks.Count - 1; k >= 0; k--) { var f = flecks[k]; f.speed.y -= .035f; f.speed *= .97f; f.at += f.speed; if (++f.age >= f.life || Ground_(Mathf.FloorToInt(f.at.x), Mathf.FloorToInt(f.at.y))) { flecks[k] = flecks[^1]; flecks.RemoveAt(flecks.Count - 1); } else flecks[k] = f; } }
    void Flecked(Canvas pixels, int from, int to, int low, int top) { foreach (var f in flecks) { int X = Mathf.FloorToInt(f.at.x), Y = Mathf.FloorToInt(f.at.y); if (X < from || X >= to || Y < low || Y >= top || Ground_(X, Y)) continue; int i = Y * W + X; pixels[i] = Color32.Lerp(pixels[i], f.hue, 1 - (f.age / (float)f.life) * (f.age / (float)f.life)); } }
}
