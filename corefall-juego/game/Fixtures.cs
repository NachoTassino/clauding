using System;
using System.Collections.Generic;
using Core;
using Engine;
using Random = Engine.Random;
using Vector2 = Engine.Vector2;
using Vector3 = Engine.Vector3;

// What is fixed in the four kinds of place (see CLASES.md) and does something: it goes from one of its pictures to another, by what is near it and what is done to it. Their pictures are of taller/estructuras/clases.js
public partial class App
{
    internal readonly List<(int x0, int y0, int x1, int y1)> shut = new List<(int, int, int, int)>();      // valves that are closed: nobody but him goes through (see Veiled)
    static bool Sways(string kind) => kind is "tentaculos" or "venas" or "despensa" or "saco-madre";
    // how far to a side a row of it is
    int Lean(Deco d, Decor.Pic p, int v)
    {
        float t = v / (float)p.h; return d.kind switch
        {
            "tentaculos" => Mathf.RoundToInt(3.4f * t * t * Mathf.Sin(frames * .034f + d.own + t * 3)), "venas" => Mathf.RoundToInt(1.8f * (1 - t) * Mathf.Sin(frames * .02f + d.own + t * 2)),
            "despensa" => d.look == 0 && (steps + d.own) % 210 < 16 ? Mathf.RoundToInt(2.2f * (1 - t) * Mathf.Sin(steps * 1.3f)) : Mathf.RoundToInt(1.4f * (1 - t) * Mathf.Sin(frames * .017f + d.own)), _ => d.spent ? 0 : (steps + d.own) % 330 < 14 ? Mathf.RoundToInt(1.6f * (1 - t) * Mathf.Sin(steps * 1.1f)) : 0
        };
    }

    // the eye: how far its iris goes towards him, and where the middle of it is
    (int gx, int gy, int u, int v) Gaze(Deco d, Decor.Pic p, int x, int y)
    {
        int u = -p.ax, v = -p.ay; var to = Heart - new Vector2(x, y); float far = Mathf.Max(1, to.magnitude); int gx = Mathf.RoundToInt(to.x / far * 7), gy = Mathf.RoundToInt(to.y / far * (d.look == 0 ? 3 : 1)); return (d.flip ? -gx : gx, gy, u, v);
    }
    static Color32 Gazed(Decor.Pic p, int u, int v, Color32 c, (int gx, int gy, int u, int v) g)
    {
        const float R = 11.6f; int du = u - g.u, dv = v - g.v; bool Iris(int a, int b) => a * a + b * b < R * R; if (du * du * .16f + dv * dv > 150 || !Within(c)) return c; if (Iris(du - g.gx, dv - g.gy)) { int U = u - g.gx, V = v - g.gy; if (U < 0 || V < 0 || U >= p.w || V >= p.h) return c; var s = p.p[V * p.w + U]; return Within(s) && s.a >= 128 ? s : c; }
        return Iris(du, dv) ? new Color32(196, 190, 184, 255) : c;
        // (what is of the eye and not of its lids: white, iris, pupil or vein)
        static bool Within(Color32 c) => c.a == 254 || c.r + c.g + c.b < 80 && c.b < 40 || c.r > 120 || c.r > c.b * 1.5f;
    }

    // one step of one of them; true when nothing is left of it
    bool Lives(Deco d, Decor.Pic p, int x, int y)
    {
        var mid = new Vector2(x, y + p.ay + p.h * .5f); var off = Heart - mid; bool near(float w, float h) => !player.Dead && Mathf.Abs(off.x) < w && Mathf.Abs(off.y) < h;
        switch (d.kind)
        {
            case "tentaculos": d.sunk = Mathf.Clamp01(d.sunk + (near(66, 64) ? .07f : -.008f)); return false;
            case "termitero": case "embudo": d.dim = near(80, 80) || d.kind == "termitero" && (steps + d.own * 5) % 300 < 12; return false;
            case "ojo-enterrado":
                if (Pierced(d, p, x, y) > 0) { d.fuse = 150; Noise("enemigo_alerta", mid, .8f); } if (d.fuse > 0) { d.fuse--; d.look = d.fuse is > 142 or < 8 ? 1 : 2; return false; } int wink = (steps + d.own * 7) % 290; d.look = wink < 5 || wink is >= 11 and < 16 ? 1 : wink < 11 ? 2 : 0; return false;
            case "flor-manos":
                foreach (var (a, b, _) in shots.paths) if ((b - mid).magnitude < 74) { d.fuse = 110; break; } if (d.fuse > 0) d.fuse--; d.look = d.fuse > 100 || d.fuse is > 0 and < 14 ? 1 : d.fuse > 0 ? 2 : 0; return false;
            case "corazon":
                if (!d.spent) { d.hurt += Pierced(d, p, x, y); foreach (var b in grid.blasts) if ((new Vector2(b.x, b.y) - mid).magnitude < b.r + 14) d.hurt += 40; if (d.hurt >= 40) { d.spent = true; grid.Spill(Mathf.FloorToInt(mid.x), Mathf.FloorToInt(mid.y) - 6, Mat.Blood, 260); Noise("enemigo_muerte", mid); shots.Ring(mid, 40, 0xb83020); } }
                d.look = d.spent ? 2 : (steps + 9) % 64 is < 7 or >= 14 and < 19 ? 1 : 0; hearts.Add((x, (int)mid.y, d.spent)); return false;
            case "valvula":
                d.fuse = Mathf.Clamp(d.fuse + (near(50, 60) ? 1 : -1), 0, 18); d.look = d.fuse < 5 ? 0 : d.fuse < 13 ? 1 : 2; if (d.look == 0) shut.Add((x - 9, y, x + 10, y + 68)); return false;
            case "pulmones":
                int breath = (steps + d.own * 3) % 240; d.look = breath < 90 ? 0 : breath < 125 ? 1 : breath < 205 ? 2 : 1; if (breath >= 205 && steps % 2 == 0) { int u = x + Random.Range(-20, 21), v = y + p.ay + Random.Range(4, 12); if (grid.Get(u, v) == Mat.Air) grid.Set(u, v, Mat.Steam); } return false;
            case "venas":
                if (d.fuse > 0) d.fuse--; if (Pierced(d, p, x, y) > 0 && d.fuse == 0) { d.fuse = 8; Torn(d, p, Mathf.FloorToInt(pierced.x) - x, Mathf.FloorToInt(pierced.y) - y, 5); grid.Spill(Mathf.FloorToInt(pierced.x), Mathf.FloorToInt(pierced.y), Mat.Blood, 30); } return false;
            case "anillos": d.look = (steps / 7 + d.own) % Decor.Many(d.kind); return false;
            case "brasero": if (!d.spent && near(120, 70)) { d.spent = true; Noise("chorro", mid, .7f); shots.Ring(mid, 26, 0xc890ff); } d.look = d.spent ? 1 + (steps / 7 + d.own) % 3 : 0; return false;
            case "puerta-ciega": d.look = near(90, 80) ? 1 : 0; return false;
            case "criadero": if (near(84, 74)) d.fuse = 260; else if (d.fuse > 0) d.fuse--; d.look = d.look % 2 + (d.fuse > 0 ? 2 : 0); return false;
            case "saco-madre":
                if (d.spent) return false; d.hurt += Pierced(d, p, x, y); foreach (var b in grid.blasts) if ((new Vector2(b.x, b.y) - mid).magnitude < b.r + 20) d.hurt += 50; if (d.hurt < 50) return false;
                d.spent = true; d.look = d.look % 2 + 2; grid.Spill(x, Mathf.FloorToInt(mid.y) - 14, Mat.Brood, 260); Noise("enemigo_muerte", mid); for (int n = 0; n < 4; n++) if (actors.Add(ActorType.Of("larva"), new Vector2(x + n * 9 - 14, mid.y - 12)) is Actor a) { a.vy = .6f; a.held = 14; } return false;
            default: return false;
        }
    }
}
