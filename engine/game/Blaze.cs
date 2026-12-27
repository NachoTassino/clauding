using System.Collections.Generic;
using Core;
using Engine;

// What is seen of an explosion: thousands of sparks and tongues of fire that live an instant, thrown out from its middle, and a few balls of fire among them that leave a trail of more. They are only drawn, with their light: they are not
// in the grid, and burn nobody. It has dice of its own, so that the rest goes on the same with it or without
public class Blaze
{
    struct Grain { public Vector2 at, speed; public short age, life; public float size, drag; public byte look; }      // size: of a ball; a spark has none
    Grain[] all = new Grain[4096]; int many; public int Count => many; const int Most = 15000; readonly System.Random dice = new System.Random(9);
    readonly List<(Vector2 at, int r, int age, byte look)> flashes = new List<(Vector2, int, int, byte)>();
    float Roll() => (float)dice.NextDouble(); float Any(float a, float b) => a + (b - a) * (float)dice.NextDouble();
    public void Slide(Vector2 by) { for (int k = 0; k < many; k++) all[k].at -= by; for (int k = 0; k < flashes.Count; k++) flashes[k] = (flashes[k].at - by, flashes[k].r, flashes[k].age, flashes[k].look); }
    void Add(Vector2 at, Vector2 speed, int life, float size, float drag, byte look) { if (many >= Most) return; if (many == all.Length) System.Array.Resize(ref all, many * 2); all[many++] = new Grain { at = at, speed = speed, life = (short)Mathf.Max(2, life), size = size, drag = drag, look = look }; }
    static bool Shut(Cells grid, float x, float y) => Shots.Stops(grid, x, y) || !grid.In(Mathf.FloorToInt(x), Mathf.FloorToInt(y));

    public void Burst(Cells grid, int cx, int cy, int r, Mat energy)
    {
        byte look = energy == Mat.Frost ? (byte)1 : energy == Mat.Radiation ? (byte)2 : (byte)0; float force = r / (float)Cells.Largest; var middle = new Vector2(cx + .5f, cy + .5f); flashes.Add((middle, r, 0, look));
        // (what fills it goes further to some sides than to others; its edge is told by the rim, below)
        float a1 = Roll() * 6.28f, a2 = Roll() * 6.28f, a3 = Roll() * 6.28f; float Lobe(float a) => 1 + .14f * Mathf.Sin(a * 3 + a1) + .12f * Mathf.Sin(a * 5 + a2) + .12f * Mathf.Sin(a * 9 + a3);
        int sparks = 14 + (int)(1.45f * r * r); for (int n = 0; n < sparks; n++)
        {
            float angle = Roll() * 6.2832f, lobe = Lobe(angle), from = Mathf.Sqrt(Roll()) * Any(.2f, .46f) * lobe * r; var way = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)); var at = middle + way * from; if (Shut(grid, at.x, at.y)) { at = middle; if (Shut(grid, at.x, at.y)) continue; }
            // most are gone almost at once; one in fifteen goes on, and falls
            bool ember = n % 15 == 0; float fast = r * (ember ? Any(.05f, .13f) : Any(.012f, .1f) * lobe) + Any(.2f, .9f); angle += Any(-.35f, .35f); way = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            Add(at, way * fast, (int)((ember ? Any(24, 52) : Any(6, 30)) * (.55f + .45f * force)), 0, ember ? .955f : .89f, look);
        }
        // the rim: sparks all round, that stop together at the edge of what it reaches and stay there a moment, so that the whole circle is seen. What stands stops them
        const float Rim = .8f; int round_ = (int)(6.2832f * r * 1.5f); for (int n = 0; n < round_; n++) { float angle = (n + Roll()) / round_ * 6.2832f; var way = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)); Add(middle, way * ((r - 1 + Any(-1.2f, .6f)) * (1 - Rim) / Rim), 16 + (int)(12 * force) + (int)Any(0, 9), 0, Rim, look); }
        for (int n = r < 14 ? 0 : 3 + (int)(15 * force); n > 0; n--) { float angle = Any(-.35f, 3.5f), fast = Any(1.1f, 2.2f) + 2.6f * force * Roll(); Add(middle, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * fast, (int)Any(22, 52), Any(1.2f, 2f) + 1.8f * force * Roll(), .975f, look); }
    }

    public void Step(Cells grid)
    {
        for (int k = flashes.Count - 1; k >= 0; k--) { var f = flashes[k]; if (++f.age > 14) flashes.RemoveAt(k); else flashes[k] = f; }
        for (int k = many - 1; k >= 0; k--)
        {
            ref var g = ref all[k]; g.speed *= g.drag; if (g.size > 0 || g.drag > .9f) g.speed.y -= .075f; var to = g.at + g.speed; bool gone = ++g.age >= g.life;
            if (!gone && (Shut(grid, to.x, to.y) || g.speed.sqrMagnitude > 6 && Shut(grid, (to.x + g.at.x) * .5f, (to.y + g.at.y) * .5f))) { if (g.size == 0 && Roll() < .7f) gone = true; else { g.speed *= -.35f; g.speed.x += Any(-.4f, .4f); to = g.at; } }
            if (!gone && grid.KindAt(Mathf.FloorToInt(to.x), Mathf.FloorToInt(to.y)) == Kind.Liquid) g.age += 3;
            if (gone) { all[k] = all[--many]; continue; } g.at = to;
            if (g.size > 0) { var at = g.at; var by = g.speed; byte look = g.look; float size = g.size * (1 - g.age / (float)g.life); for (int n = 0; n < 3; n++) Add(at + new Vector2(Any(-size, size), Any(-size, size)), by * .25f + new Vector2(Any(-.35f, .35f), Any(-.2f, .5f)), (int)Any(6, 20), 0, .92f, look); }
        }
    }

    static readonly Color32[][] Ramps =
    {
        Ramp(0xfffbe8, 0xffe9a0, 0xffbf4a, 0xff8420, 0xd8430e, 0x7a1c08), Ramp(0xffffff, 0xdff8ff, 0x9fe4ff, 0x58b4f0, 0x2f6cc0, 0x1a3468), Ramp(0xfaffd8, 0xe4ff8a, 0xa8f040, 0x5cc820, 0x2c7a14, 0x143c0c),
    };
    static Color32[] Ramp(params uint[] c) { var all = new Color32[64]; for (int k = 0; k < 64; k++) { float t = k / 63f * (c.Length - 1); int a = Mathf.Min(c.Length - 2, (int)t); Color32 Of(uint v) => new Color32((byte)(v >> 16), (byte)(v >> 8), (byte)v, 255); all[k] = Color32.Lerp(Of(c[a]), Of(c[a + 1]), t - a); } return all; }

    // over the dark, wherever he sees or its own light has shown: as the fire that is in the grid
    public void Draw(Canvas pixels, Cells grid, Glow glow, Sight sight)
    {
        int W = grid.W; void Dot(int x, int y, Color32 c, float much) { if (!grid.In(x, y) || Shots.Stops(grid, x, y)) return; if (sight != null) { float seen = Mathf.Max(sight.Seen(x, y, true), sight.Known(x, y) * 1.5f); if (seen < .03f) return; much *= Mathf.Min(1, seen * 1.4f); } int i = y * W + x; pixels[i] = Color32.Lerp(pixels[i], c, much); }
        foreach (var (at, r, age, look) in flashes)
        {
            // its light: all of the place at once, and gone in a quarter of a second
            float left = 1 - age / 14f, much = left * left * (5 + 17f * r / Cells.Largest); var c = Ramps[look][20]; var hue = new Vector3(c.r, c.g, c.b) * (much / 255); for (int n = 0; n < 13; n++) { float d = n == 0 ? 0 : n < 5 ? .4f : .95f, a = n * 1.62f; int x = Mathf.FloorToInt(at.x + Mathf.Cos(a) * d * r), y = Mathf.FloorToInt(at.y + Mathf.Sin(a) * d * r); if (grid.In(x, y) && (n == 0 || !Shots.Stops(grid, x, y))) glow.Lamp(x, y, hue); }
        }
        for (int k = 0; k < many; k++)
        {
            ref var g = ref all[k]; float old = g.age / (float)g.life; int x = Mathf.FloorToInt(g.at.x), y = Mathf.FloorToInt(g.at.y); var ramp = Ramps[g.look];
            if (g.size > 0)
            {
                float size = g.size * (1.15f - old); int n = Mathf.CeilToInt(size + 1.5f); for (int v = -n; v <= n; v++) for (int u = -n; u <= n; u++) { float far = Mathf.Sqrt(u * u + v * v); if (far <= size) Dot(x + u, y + v, ramp[Mathf.Clamp((int)(far / size * 14 + old * 18), 0, 63)], 1); else if (far < size + 1.5f) Dot(x + u, y + v, ramp[30], .4f); }
                if (grid.In(x, y)) glow.Lamp(x, y, new Vector3(ramp[14].r, ramp[14].g, ramp[14].b) * (1.1f * (1 - old) / 255)); continue;
            }
            // as long as it is fast; some flicker
            float fast = g.speed.magnitude; int long_ = Mathf.Clamp(Mathf.CeilToInt(fast * .7f), 1, 5); var tone = ramp[Mathf.Clamp((int)(old * 58 + (k * 7 + g.age * 5) % 9), 0, 63)]; float shows = .95f - .45f * old;
            for (int n = 0; n < long_; n++) { var p = n == 0 ? g.at : g.at - g.speed * (n / (float)long_ * .7f); Dot(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y), tone, shows * (1 - .16f * n)); }
            if (k % 40 == 0 && grid.In(x, y)) glow.Lamp(x, y, new Vector3(tone.r, tone.g, tone.b) * (.5f * (1 - old) / 255));
        }
    }
}

public partial class App
{
    // The wave of each explosion that is going out: it gets to more than twice as far as what the explosion breaks, behind nothing that stands, and throws whatever it finds the moment it gets there. It hurts nobody
    const float Reaches = 2.5f; const int Takes = 13; internal readonly Blaze blaze = new Blaze(); internal readonly List<(int x, int y, int r, float force, int age)> waves = new List<(int, int, int, float, int)>();
    void Waves()
    {
        for (int k = 0; k < grid.blasts.Count; k++) { var b = grid.blasts[k]; waves.Add((b.x, b.y, b.r, b.force, 0)); blaze.Burst(grid, b.x, b.y, b.r, k < grid.kinds.Count ? grid.kinds[k] : Mat.Fire); } blaze.Step(grid);
        for (int k = waves.Count - 1; k >= 0; k--)
        {
            var w = waves[k]; float reach = w.r * Reaches, from = reach * w.age / Takes, to = reach * (w.age + 1) / Takes, punch = Cells.Punch(w.force); var wide = (w.x, w.y, Mathf.Max(1, (int)reach), w.force); var at = new Vector2(w.x + .5f, w.y + .5f);
            grid.Gust(w.x, w.y, reach, w.force, from, to); actors.Blown(wide, from, to, 5.2f * punch); bodies.Blown(wide, from, to);
            if (!player.Dead) { var d = Heart - at; float far = d.magnitude; if (far >= from && far < to) { float power = grid.Power(wide, player.Cx, player.Cy, player.Cx + Player.Wide - 1, player.Cy + player.High - 1); if (power > 0) { float much = 3.4f * punch * power; d /= Mathf.Max(1, far); player.Thrust(d.x * much, (Mathf.Max(d.y, -.1f) + .55f) * much, true); } } }
            foreach (var s in shots.list) { var d = s.at - at; float far = d.magnitude; if (far < from || far >= to || s.age == 0 || s.kind.Stays || s.kind.cuts > 0 || s.kind.eats > 0) continue; int x = Mathf.FloorToInt(s.at.x), y = Mathf.FloorToInt(s.at.y); s.speed += d / Mathf.Max(1, far) * (5 * punch * grid.Power(wide, x, y, x, y)); }
            w.age++; if (w.age >= Takes) waves.RemoveAt(k); else waves[k] = w;
        }
    }
}
