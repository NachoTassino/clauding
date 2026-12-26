using System.Collections.Generic;
using System.Linq;
using Core;
using Engine;

// The vacuum: with it in his hands, one button takes the powder there is before him, from its surface and grain by grain, and the other, held, blows out all it has, little by little and mixed; gold dust like any other. It is always his: it cannot be thrown
public partial class App
{
    internal readonly List<byte> dust = new List<byte>(); const int Fullest = 1500, Rays = 16, Reach_ = 78, Blows_ = 2; const float Cone = .3f;      // grains it holds, tries in a step, cells it gets to, grains it blows out in a step, and half of how wide it takes, in radians
    readonly List<(Vector2 at, Color32 hue, int age)> motes = new List<(Vector2, Color32, int)>(); bool Sucks => armed && Handy == Item.Vacuum;
    bool Bars(int x, int y) => !grid.In(x, y) || grid.KindAt(x, y) == Kind.Static && grid.Get(x, y) != Mat.Actor;
    // the mouth of it: as far from his shoulder as there is room for
    Vector2 Mouth { get { float far = 0; while (far < 16 && !Bars(Mathf.FloorToInt(Shoulder.x + Aim.x * (far + 1)), Mathf.FloorToInt(Shoulder.y + Aim.y * (far + 1)))) far++; return Shoulder + Aim * far; } }
    internal void Vacuums()
    {
        for (int k = motes.Count - 1; k >= 0; k--) { var (at, hue, age) = motes[k]; var to = Mouth - at; if (age > 24 || to.magnitude < 5 || !Sucks) motes.RemoveAt(k); else motes[k] = (at + to.normalized * (2 + age * .5f), hue, age + 1); }
        if (!Sucks || player.Dead || Inside || player.stains.stuck > 0 || menu.open) return; var from = Mouth; float way = Mathf.Atan2(Aim.y, Aim.x);
        if (firing)
        {
            if (steps % 14 == 0) Noise("aspiradora", from, .6f); for (int n = 0; n < Rays; n++)
            {
                float a = way + Random.Range(-Cone, Cone), reach = Reach_ * Mathf.Sqrt(Random.value); var one = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                for (float far = 0; far < reach; far++)
                {
                    int x = Mathf.FloorToInt(from.x + one.x * far), y = Mathf.FloorToInt(from.y + one.y * far); if (Bars(x, y)) break; if (grid.KindAt(x, y) != Kind.Powder || grid.Holds(x, y)) continue; var m = grid.Get(x, y); if (dust.Count >= Fullest) break;
                    grid.Set(x, y, Mat.Air); dust.Add((byte)m); if (motes.Count < 160) motes.Add((new Vector2(x, y), Rgb(Core.Material.All[(int)m].color), 0)); break;
                }
            }
        }
        else if (erasing && dust.Count > 0)
        {
            if (steps % 14 == 0) Noise("chorro", from, .5f); int x = Mathf.FloorToInt(from.x), y = Mathf.FloorToInt(from.y);
            for (int n = 0; n < Blows_ && dust.Count > 0; n++) { int k = Random.Range(0, dust.Count); float a = way + Random.Range(-.09f, .09f), fast = Random.Range(3.4f, 5f); int u = x + Random.Range(-1, 2), v = y + Random.Range(-1, 2); if (!grid.In(u, v) || grid.Get(u, v) != Mat.Air || !grid.Spout(u, v, (Mat)dust[k], Mathf.Cos(a) * fast, Mathf.Sin(a) * fast)) continue; dust[k] = dust[^1]; dust.RemoveAt(dust.Count - 1); }
        }
    }
    // what it has, the most of it first
    void Dusty(int row)
    {
        var most = dust.GroupBy(m => m).OrderByDescending(g => g.Count()).Take(2).ToList(); var c = most.Count > 0 ? (Color)Rgb(Core.Material.All[most[0].Key].color) : new Color(.4f, .4f, .4f); string what = most.Count == 0 ? "Vacía" : string.Join(", ", most.Select(g => Core.Material.All[g.Key].name));
        int told = firing || erasing ? (dust.Count + 9) / 10 * 10 : dust.Count; bar.Gauge(row, dust.Count / (float)Fullest, what + "  " + told + " / " + Fullest, Color.Lerp(c, Color.black, .7f), Color.Lerp(c, Color.black, .4f));
    }
    void Motes(System.Action<int, int, Color32, float> put) { foreach (var (at, hue, _) in motes) put(Mathf.FloorToInt(at.x), Mathf.FloorToInt(at.y), hue, 1); }
}
