using System.Collections.Generic;
using Core;
using Engine;

// What electricity looks like inside what conducts it: bolts that run out from where it came in, jagged and branching, gone in a
// moment and never twice the same. Through a liquid they spread all round, and make for him and for the metal in it; over metal
// they crawl along its surface. Only drawn: how far the charge reaches, and what it does there, is in the grid (see Energies).
public class Bolts
{
    class Bolt { public List<(int x, int y)> cells = new List<(int x, int y)>(); public int age, wait, level; public float force = 1; public bool violet; }
    readonly List<Bolt> bolts = new List<Bolt>();
    readonly List<(int x, int y, int age)> recent = new List<(int x, int y, int age)>();      // where the last ones began
    public void Slide(int dx, int dy) { foreach (var b in bolts) for (int k = 0; k < b.cells.Count; k++) b.cells[k] = (b.cells[k].x - dx, b.cells[k].y - dy); for (int k = 0; k < recent.Count; k++) recent[k] = (recent[k].x - dx, recent[k].y - dy, recent[k].age); }
    public IEnumerable<(int x, int y)> Cells { get { foreach (var b in bolts) foreach (var c in b.cells) yield return c; } }      // for the self-test

    const int Runs = 16;                       // cells a bolt grows in a step
    const int Stays = 5;                       // steps it lasts once it is whole
    const int Again = 6, Near = 24;            // steps until another starts so near, in cells
    const int Most = 6;                        // that start in one step

    // where a bolt may go: through what conducts, but for those of a crystal
    System.Func<int, int, bool> may;

    public void Step(Cells grid, Player he, List<List<(int x, int y)>> loaded)
    {
        may = grid.Conducts;
        for (int i = bolts.Count - 1; i >= 0; i--) if (++bolts[i].age > bolts[i].wait + bolts[i].cells.Count / Runs + Stays) bolts.RemoveAt(i);
        for (int i = recent.Count - 1; i >= 0; i--) { var r = recent[i]; if (++r.age > Again) recent.RemoveAt(i); else recent[i] = r; }
        for (int tries = 0, begun = 0; tries < 60 && begun < Most && grid.strikes.Count > 0; tries++)
        {
            int k = Random.Range(0, grid.strikes.Count); var (x, y, force) = grid.strikes[k];
            grid.strikes[k] = grid.strikes[grid.strikes.Count - 1]; grid.strikes.RemoveAt(grid.strikes.Count - 1);
            if (recent.Exists(r => Mathf.Abs(r.x - x) < Near && Mathf.Abs(r.y - y) < Near) || !grid.Conducts(x, y)) continue;
            recent.Add((x, y, 0)); begun++;
            int before = bolts.Count;
            if (grid.KindAt(x, y) == Kind.Liquid) Burst(grid, he, x, y, force);
            else for (int n = 0; n < (force > .6f ? 3 : 1); n++) Crawl(grid, x, y, force);
            for (int n = before; n < bolts.Count; n++) bolts[n].force = .35f + .65f * force;
        }
        grid.strikes.Clear();
        foreach (var crystal in loaded) if (Random.value < Mathf.Min(.8f, .25f + crystal.Count * .004f)) Discharge(grid, crystal);
    }

    // (what metal lets go once the electricity is no longer coming is weaker and weaker)
    // a crystal more than half full: short bolts over it, and out of its sides into the air. They touch nothing
    void Discharge(Cells grid, List<(int x, int y)> points)
    {
        bool Gem(int x, int y) => grid.In(x, y) && grid.Get(x, y) == Mat.Crystal;
        bool out_ = Random.value < .7f;
        for (int tries = 0; tries < 12; tries++)
        {
            var (px, py) = points[Random.Range(0, points.Count)]; int x = px + Random.Range(0, 4), y = py + Random.Range(0, 4);
            if (!Gem(x, y)) continue;
            float angle = Random.value * Mathf.PI * 2; var from = new Vector2(x + .5f, y + .5f); int before = bolts.Count;
            if (out_)
            {
                // on to its side that way, and from the first cell of air
                var way = Way(angle); int far = 0;
                while (far < 60 && Gem(Mathf.FloorToInt(from.x), Mathf.FloorToInt(from.y))) { from += way; far++; }
                if (grid.Get(Mathf.FloorToInt(from.x), Mathf.FloorToInt(from.y)) != Mat.Air) continue;
                may = (u, v) => grid.In(u, v) && grid.Get(u, v) == Mat.Air;
                Run(grid, from, from, angle, Random.Range(14f, 32f), 34, 0, 0, null);
            }
            else { may = Gem; Run(grid, from, from, angle, Random.Range(16f, 44f), 48, 0, 0, null); }
            may = grid.Conducts;
            for (int n = before; n < bolts.Count; n++) bolts[n].violet = true;
            return;
        }
    }

    // through a liquid: a few all round, one of them to him if he is in reach, and one to some metal
    void Burst(Cells grid, Player he, int x, int y, float force)
    {
        float reach = Mathf.Min(grid.Spread(x, y), 260) * force, turn = Random.value * Mathf.PI * 2;
        var from = new Vector2(x + .5f, y + .5f);
        int count = force > .6f ? Random.Range(4, 6) : Random.Range(2, 4);
        for (int n = 0; n < count; n++)
        {
            float angle = turn + (n + Random.Range(-.3f, .3f)) * Mathf.PI * 2 / count;
            // it came in at the surface: those that would go up go down instead
            if (!Through(grid, from, from + Way(angle) * 6)) angle = -angle;
            Run(grid, from, from, angle, reach * Random.Range(.6f, 1f), reach, 0, 0, null);
        }
        var body = new Vector2(he.Cx + Player.Wide * .5f, he.Cy + Random.Range(4, Player.Tall - 4));
        if (!he.Dead && (body - from).magnitude < reach) Run(grid, from, from, 0, reach, reach, 0, 0, body);
        for (int n = 0; n < 24; n++)
        {
            var way = Way(Random.value * Mathf.PI * 2);
            for (int d = 4; d < reach; d += 2)
            {
                var p = from + way * d; int u = Mathf.FloorToInt(p.x), v = Mathf.FloorToInt(p.y);
                if (!grid.Conducts(u, v)) break;
                if (grid.KindAt(u, v) != Kind.Static) continue;
                Run(grid, from, from, 0, reach, reach, 0, 0, p); return;
            }
        }
    }

    static Vector2 Way(float angle) => new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

    bool Through(Cells grid, Vector2 a, Vector2 b)
    {
        int far = Mathf.CeilToInt((b - a).magnitude);
        for (int k = 1; k <= far; k++) { var p = Vector2.Lerp(a, b, k / (float)far); if (!may(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y))) return false; }
        return true;
    }

    // one bolt, in short straight pieces that keep to a heading on the whole, or to `to`, and turn away from where they cannot go
    void Run(Cells grid, Vector2 from, Vector2 at, float heading, float length, float reach, int level, int wait, Vector2? to)
    {
        var bolt = new Bolt { level = level, wait = wait };
        while (length > 0)
        {
            if (to != null) { var d = to.Value - at; if (d.magnitude < 4) break; heading = Mathf.Atan2(d.y, d.x); } else heading += Random.Range(-.2f, .2f);
            float piece = Random.Range(3f, 9f); Vector2 next = at; bool found = false;
            for (int tries = 0; tries < 6 && !found; tries++)
            {
                next = at + Way(heading + Random.Range(-.75f, .75f) * (1 + tries * .4f)) * piece;
                found = (next - from).magnitude <= reach && Through(grid, at, next);
            }
            if (!found) break;
            int far = Mathf.CeilToInt(Mathf.Max(Mathf.Abs(next.x - at.x), Mathf.Abs(next.y - at.y)));
            for (int k = 0; k < far; k++) { var p = Vector2.Lerp(at, next, k / (float)far); int u = Mathf.FloorToInt(p.x), v = Mathf.FloorToInt(p.y); if (may(u, v)) bolt.cells.Add((u, v)); }      // (it may graze a corner between two of the points looked at)
            at = next; length -= piece;
            if (level < 2 && length > 8 && Random.value < .3f)
                Run(grid, from, at, heading + (Random.value < .5f ? -1 : 1) * Random.Range(.45f, 1f), length * Random.Range(.25f, .55f), reach, level + 1, wait + bolt.cells.Count / Runs, null);
        }
        if (bolt.cells.Count > 2) bolts.Add(bolt);
    }

    // over metal: from cell to cell of its edge, which it looks for first
    void Crawl(Cells grid, int x, int y, float force)
    {
        bool Rim(int u, int v) => grid.Conducts(u, v) && grid.KindAt(u, v) != Kind.Liquid && (Out(u + 1, v) || Out(u - 1, v) || Out(u, v + 1) || Out(u, v - 1));
        bool Out(int u, int v) => !grid.Conducts(u, v) || grid.KindAt(u, v) == Kind.Liquid;
        var bolt = new Bolt { level = 1 };
        float angle = Random.value * Mathf.PI * 2; var way = Way(angle); var p = new Vector2(x + .5f, y + .5f);
        for (int k = 0; k < 120 && !Rim(x, y); k++)
        {
            p += way + new Vector2(Random.Range(-.6f, .6f), Random.Range(-.6f, .6f)); int u = Mathf.FloorToInt(p.x), v = Mathf.FloorToInt(p.y);
            if (!grid.Conducts(u, v)) break;
            (x, y) = (u, v); bolt.cells.Add((x, y));
        }
        // along the edge, rather the way it was going...
        var rim = new List<(int x, int y)>(); var been = new HashSet<(int, int)>(); int dx = way.x < 0 ? -1 : 1, dy = way.y < 0 ? -1 : 1;
        for (int length = (int)(Random.Range(50, 160) * (.4f + .6f * force)); length > 0; length--)
        {
            been.Add((x, y)); rim.Add((x, y));
            float best = float.MinValue; int bx = 0, by = 0;
            for (int v = -1; v <= 1; v++)
                for (int u = -1; u <= 1; u++)
                {
                    if (u == 0 && v == 0 || been.Contains((x + u, y + v)) || !Rim(x + u, y + v)) continue;
                    float good = u * dx + v * dy + Random.value * .5f;
                    if (good > best) { best = good; bx = u; by = v; }
                }
            if (best == float.MinValue) break;
            x += bx; y += by; dx = bx; dy = by;
        }
        // ...in jags from one point of it to another, each some cells inside, so that it is a bolt and no outline
        if (rim.Count > 0) bolt.cells.Add(rim[0]);
        for (int k = Random.Range(3, 8); k < rim.Count; k += Random.Range(3, 9))
        {
            var (ex, ey) = rim[k]; var into = Vector2.zero;
            for (int v = -3; v <= 3; v++) for (int u = -3; u <= 3; u++) if (!Out(ex + u, ey + v)) into += new Vector2(u, v);
            var next = new Vector2(ex + .5f, ey + .5f); var deep = next + into.normalized * Random.Range(0f, 7f);
            if (Through(grid, next, deep)) next = deep;
            var last = bolt.cells[bolt.cells.Count - 1]; var at = new Vector2(last.x + .5f, last.y + .5f); int far = Mathf.CeilToInt(Mathf.Max(Mathf.Abs(next.x - at.x), Mathf.Abs(next.y - at.y)));
            for (int j = 1; j <= far; j++) { var q = Vector2.Lerp(at, next, j / (float)far); if (grid.Conducts(Mathf.FloorToInt(q.x), Mathf.FloorToInt(q.y))) bolt.cells.Add((Mathf.FloorToInt(q.x), Mathf.FloorToInt(q.y))); }
        }
        if (bolt.cells.Count > 2) bolts.Add(bolt);
    }

    static readonly Color32 White = new Color32(240, 250, 255, 255), Halo = new Color32(110, 190, 255, 255), Violet = new Color32(175, 125, 255, 255);

    public void Draw(Canvas pixels, Cells grid, Glow glow)
    {
        void Lay(int x, int y, Color32 c, float much) { if (grid.In(x, y)) { int i = y * grid.W + x; pixels[i] = Color32.Lerp(pixels[i], c, much); } }
        // the light round them first, so that no bolt is dimmed by the next
        for (int pass = 0; pass < 2; pass++)
            foreach (var b in bolts)
            {
                int shown = Mathf.Min(b.cells.Count, (b.age - b.wait) * Runs), over = b.age - b.wait - b.cells.Count / Runs;
                float left = over <= 1 ? 1 : 1 - (over - 1) / (float)Stays, much = (b.level == 0 ? 1 : b.level == 1 ? .75f : .5f) * left * b.force;
                for (int k = 0; k < shown; k++)
                {
                    var (x, y) = b.cells[k];
                    if (pass == 1) { Lay(x, y, White, much); continue; }
                    for (int v = -2; v <= 2; v++) for (int u = -2; u <= 2; u++) { int d = u * u + v * v; if (d > 0 && d <= 4) Lay(x + u, y + v, b.violet ? Violet : Halo, (d == 1 ? .4f : .14f) * much * (b.violet ? .8f : 1)); }
                    if (k % 4 == 0 && grid.In(x, y)) glow.Lamp(x, y, new Vector3(.45f, .75f, 1) * (.5f * much));
                }
            }
    }
}
