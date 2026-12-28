using System.Collections.Generic;
using Core;
using Engine;

// The vacuum: with it in his hands, one button takes the powder there is before him, from its surface and grain by grain, and the other, held, blows out all it has, mixed, in an arc that goes through where he points; gold dust like any other. It is always his: it cannot be thrown
public partial class App
{
    internal readonly List<byte> dust = new List<byte>(); const int Fullest = 6000, Rays = 48, Reach_ = 78, Blows_ = 12; const float Cone = .3f;      // grains it holds, tries in a step, cells it gets to, grains it blows out in a step, and half of how wide it takes, in radians
    readonly List<(Vector2 at, Color32 hue, int age)> motes = new List<(Vector2, Color32, int)>(); bool Sucks => armed && Handy == Item.Vacuum;
    bool Bars(int x, int y) => !grid.In(x, y) || grid.KindAt(x, y) == Kind.Static && grid.Get(x, y) != Mat.Actor;
    // the mouth of it: as far from his shoulder as there is room for
    Vector2 Mouth { get { float far = 0; while (far < 16 && !Bars(Mathf.FloorToInt(Shoulder.x + Aim.x * (far + 1)), Mathf.FloorToInt(Shoulder.y + Aim.y * (far + 1)))) far++; return Shoulder + Aim * far; } }
    // what it has blown out flies apart from the grid, so that no grain is in the way of another, and is of the grid again where it lands
    internal struct Grain { public Vector2 at, speed; public byte m, tone; } internal readonly List<Grain> blown = new List<Grain>();
    void Blown()
    {
        for (int k = blown.Count - 1; k >= 0; k--)
        {
            var g = blown[k]; g.speed.y = Mathf.Max(-7, g.speed.y - Cells.Pull); int hops = Mathf.Max(1, Mathf.CeilToInt(g.speed.magnitude)); bool lands = false; for (int n = 0; n < hops && !lands; n++)
            {
                var to = g.at + g.speed / hops; int x = Mathf.FloorToInt(to.x), y = Mathf.FloorToInt(to.y); lands = !grid.In(x, y) || grid.Get(x, y) != Mat.Actor && grid.KindAt(x, y) is Kind.Static or Kind.Powder or Kind.Liquid; if (!lands) g.at = to;
            }
            if (!lands) { blown[k] = g; continue; } int u = Mathf.FloorToInt(g.at.x), v = Mathf.FloorToInt(g.at.y), up = 0; while (up < 60 && (grid.Get(u, v + up) == Mat.Actor || grid.KindAt(u, v + up) is not (Kind.Empty or Kind.Gas or Kind.Energy) || !grid.Spout(u, v + up, (Mat)g.m, 0, 0))) up++;
            if (up == 60) { if (dust.Count < Fullest) dust.Add(g.m); } blown[k] = blown[^1]; blown.RemoveAt(blown.Count - 1);
        }
    }
    // before the level is left: what is in the air is his still
    void Unblown() { foreach (var g in blown) dust.Add(g.m); blown.Clear(); }
    internal void Vacuums()
    {
        Blown();
        for (int k = motes.Count - 1; k >= 0; k--) { var (at, hue, age) = motes[k]; var to = Mouth - at; if (age > 24 || to.magnitude < 5 || !Sucks) motes.RemoveAt(k); else motes[k] = (at + to.normalized * (2 + age * .5f), hue, age + 1); }
        if (!Sucks || player.Dead || Inside || player.stains.stuck > 0 || menu.open) return; var from = Mouth; float way = Mathf.Atan2(Aim.y, Aim.x);
        if (firing)
        {
            if (steps % 14 == 0) Noise("aspiradora", from, .6f); for (int n = 0; n < Rays; n++)
            {
                float a = way + Random.Range(-Cone, Cone), reach = Reach_ * Mathf.Sqrt(Random.value); var one = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                for (float far = 0; far < reach; far++)
                {
                    int x = Mathf.FloorToInt(from.x + one.x * far), y = Mathf.FloorToInt(from.y + one.y * far); if (Bars(x, y)) break; if (grid.KindAt(x, y) != Kind.Powder || grid.Holds(x, y)) continue; var m = grid.Get(x, y); if (dust.Count + blown.Count >= Fullest) break;
                    grid.Set(x, y, Mat.Air); dust.Add((byte)m); if (motes.Count < 160) motes.Add((new Vector2(x, y), Rgb(Core.Material.All[(int)m].color), 0)); break;
                }
            }
        }
        else if (erasing && dust.Count > 0)
        {
            if (steps % 14 == 0) Noise("chorro", from, .5f); var speed = Throw_(from, target);
            var across = new Vector2(-speed.y, speed.x).normalized; for (int n = 0; n < Blows_ && dust.Count > 0; n++) { int k = Random.Range(0, dust.Count), u = Random.Range(0, 256); blown.Add(new Grain { at = from + across * Random.Range(-2f, 2f) + speed * Random.value, speed = speed, m = dust[k], tone = (byte)u }); dust[k] = dust[^1]; dust.RemoveAt(dust.Count - 1); }
        }
    }
    // the speed with which a grain goes from one place through another, as it falls; no further than it gets
    static Vector2 Throw_(Vector2 from, Vector2 to) { var d = to - from; if (d.magnitude > 320) d = d.normalized * 320; float n = Mathf.Max(5, d.magnitude / 5); return new Vector2(d.x / n, d.y / n + Cells.Pull * (n + 1) * .5f); }
    void Motes(System.Action<int, int, Color32, float> put) { foreach (var (at, hue, _) in motes) put(Mathf.FloorToInt(at.x), Mathf.FloorToInt(at.y), hue, 1); foreach (var g in blown) put(Mathf.FloorToInt(g.at.x), Mathf.FloorToInt(g.at.y), Colour(g.m, g.tone), 1); }
}
