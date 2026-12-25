using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Core;
using Engine;
using Vector2 = Engine.Vector2;
using Vector3 = Engine.Vector3;

// The dark, his torch, and what he sees. Three things for each cell shown: how much of it he sees now (160 degrees about where he looks, stopped by what stands
// between), what light falls there (his torch, and what shines by itself: see Glow), and whether he has ever seen it. What he has seen stays in view, dimmer and
// colder, and goes on moving there; actors and what is shot are only seen while he looks at them. What he never saw is black
public class Sight
{
    const int Rays = 2048, Far = 440, Halo = 45, Blur = 10;              // rays to a full turn; how far, in cells; how far he knows his way about him without looking; how soft the edge of a shadow is, in rays
    const float Most = 2.6f;                                             // the strongest light: over 1 what it falls on is brighter than painted
    const MethodImplOptions Now = MethodImplOptions.AggressiveOptimization;      // made fast before it first runs, or the first seconds would crawl
    readonly int W, H; readonly bool[] actors; readonly List<int> put = new List<int>();
    public readonly byte[] known;                                        // of each cell of the room, how well he has seen it at best
    readonly float[] raw = new float[Rays * (Far + 1)], open = new float[Rays * (Far + 1)], rawHim = new float[Rays * (Far + 1)], him = new float[Rays * (Far + 1)];
    readonly float[] cone = new float[Rays], beam = new float[Rays]; readonly bool[] cast = new bool[Rays];
    int ex = -9999, ey; Vector2 way = new Vector2(1, 0); float strength;

    static readonly float[] cos = new float[Rays], sin = new float[Rays], seesFar = new float[Far + 1], torchFar = new float[Far + 1], finds = new float[Far + 1], halo = new float[Halo + 1], learnt = new float[256];
    static readonly float[] light = new float[256], sight = new float[256];      // what a cell lets through of each: 1, all
    // the angle and the distance of each cell about him, worked out once
    const int Wide = 450, Tall = 450; static readonly ushort[] angle = new ushort[(2 * Wide + 1) * (2 * Tall + 1)], reach = new ushort[(2 * Wide + 1) * (2 * Tall + 1)];
    // light goes in steps with a grain between them, as all else is drawn with pixels
    const int Fine = 1024; static readonly float[] steps = new float[16 * Fine]; static readonly int[] bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
    static float Ease(float a, float b, float v) { v = Mathf.Clamp01((v - a) / (b - a)); return v * v * (3 - 2 * v); }

    static Sight()
    {
        for (int a = 0; a < Rays; a++) (sin[a], cos[a]) = MathF.SinCos(a * 2 * MathF.PI / Rays);
        for (int r = 0; r <= Far; r++) { seesFar[r] = 1 - Ease(300, 430, r); torchFar[r] = Ease(2, 20, r) / (1 + MathF.Pow(r / 210f, 2.2f)) * (1 - Ease(300, Far, r)); finds[r] = 1 - Ease(150, 215, r); if (r <= Halo) halo[r] = 1 - Ease(20, Halo, r); }
        for (int k = 0; k < 256; k++) learnt[k] = Ease(.04f, .42f, k / 255f);
        for (int m = 0; m < 256; m++) { var kind = m < Core.Material.All.Length ? Core.Material.All[m].kind : Kind.Empty; bool stands = kind == Kind.Static || kind == Kind.Powder; light[m] = m == 0 || m == (int)Mat.Actor || kind == Kind.Energy ? 1 : m == (int)Mat.Glass ? .97f : stands ? .91f : .985f; sight[m] = stands && m != (int)Mat.Glass && m != (int)Mat.Actor ? .4f : light[m]; }
        // (on this thread alone: others would wait for this to end, and it for them)
        for (int y = 0; y <= 2 * Tall; y++) for (int x = 0; x <= 2 * Wide; x++) { int dx = x - Wide, dy = y - Tall, i = y * (2 * Wide + 1) + x; angle[i] = (ushort)((int)MathF.Round(MathF.Atan2(dy, dx) * Rays / (2 * MathF.PI)) & Rays - 1); reach[i] = (ushort)Math.Min(ushort.MaxValue, (int)MathF.Round(MathF.Sqrt(dx * dx + dy * dy))); }
        for (int b = 0; b < 16; b++) for (int i = 0; i < Fine; i++) steps[b * Fine + i] = MathF.Pow(Mathf.Min(1, MathF.Floor(MathF.Pow(i / (Fine - 1f), .6f) * 26 + b / 16f) / 26), 1 / .6f) * Most;
    }
    public Sight(int w, int h) { W = w; H = h; known = new byte[w * h]; actors = new bool[w * h]; }

    // how much he sees now of an actor or a shot at a cell; and whether he has been shown the place
    public float Seen(int x, int y)
    {
        int dx = x - ex, dy = y - ey; if (dx < -Wide || dx > Wide || dy < -Tall || dy > Tall) return 0; int i = (dy + Tall) * (2 * Wide + 1) + dx + Wide, a = angle[i], r = reach[i];
        return r > Far ? 0 : Ease(.03f, .3f, cone[a] * him[a * (Far + 1) + r] * seesFar[r]);
    }
    public float Known(int x, int y) => x < 0 || y < 0 || x >= W || y >= H ? 0 : learnt[known[y * W + x]];
    // what of it is drawn, with the same grain as the light
    public bool Shown(int x, int y, float much) => much * 16 > bayer[(y & 3) * 4 + (x & 3)] * .55f && much > 0;

    // where he looks. He turns his head rather than sweep it over his crown: from one side to the other the light goes out and in again
    public void Look(Vector2 to, bool alive, float dt) { way = Vector2.Lerp(way, to, 1 - MathF.Exp(-18 * dt)); strength = Mathf.MoveTowards(strength, alive ? 1 : 0, dt * (alive ? 8 : 1.5f)); }
    public void LookAtOnce(Vector2 to) { way = to; strength = 1; }

    public void Work(Cells grid, int x, int y, List<Bodies.Body> bodies)
    {
        ex = x; ey = y; foreach (int i in put) actors[i] = false; put.Clear();
        foreach (var b in bodies) if (b.Actor) foreach (var (cx, cy) in b.cells) { actors[cy * W + cx] = true; put.Add(cy * W + cx); }
        float gaze = MathF.Atan2(way.y, way.x) * 180 / MathF.PI, full = strength * Mathf.Min(1, way.magnitude * 1.05f);
        for (int a = 0; a < Rays; a++)
        {
            float off = MathF.Abs(a * 360f / Rays - gaze); off %= 360; if (off > 180) off = 360 - off;
            cone[a] = full * (off < 38 ? 1 : off < 66 ? Mathf.Lerp(1, .6f, Ease(38, 66, off)) : .6f * (1 - Ease(66, 81, off)));
            beam[a] = full * ((1 - Ease(14, 34, off)) * .75f + (1 - Ease(24, 54, off)) * .4f); cast[a] = off < 81 + (Blur + 1) * 360f / Rays;
        }
        byte[] mat = grid.mat; const int Row = Far + 1;
        Parallel.For(0, 64, [MethodImpl(Now)] (part) =>
        {
            for (int a = part * Rays / 64; a < (part + 1) * Rays / 64; a++)
            {
                int last = cast[a] ? Far : Halo, at = a * Row, r = 0, stood = 0; float t = 1, h = 1, fx = ex + .5f, fy = ey + .5f, sx = cos[a], sy = sin[a];
                for (; r <= last; r++)
                {
                    raw[at + r] = t; rawHim[at + r] = h; int u = (int)(fx + sx * r), v = (int)(fy + sy * r); if (u < 0 || v < 0 || u >= W || v >= H) { r++; break; }
                    int i = v * W + u; byte m = mat[i];
                    // (past what stands there is no light, however thin it is; a grain or two in the air do not count)
                    if (m == 0) { if (stood < 3) continue; t *= .5f; h *= .5f; if (t < .004f) { r++; break; } continue; }
                    t *= light[m]; if (sight[m] < .5f && !actors[i]) stood++; if (!actors[i]) h *= sight[m]; if (t < .004f) { r++; break; }
                }
                if (r <= last) { Array.Clear(raw, at + r, last + 1 - r); Array.Clear(rawHim, at + r, last + 1 - r); }
            }
        });
        // the edges of the shadows: each ray with those about it. The first of each part is added up, and the others take one in and let one go
        Parallel.For(0, 32, [MethodImpl(Now)] (part) =>
        {
            Span<float> one = stackalloc float[Row], two = stackalloc float[Row]; bool begun = false; int wide = Vector<float>.Count;
            for (int a = part * Rays / 32; a < (part + 1) * Rays / 32; a++)
            {
                if (cone[a] <= 0) { begun = false; Array.Copy(raw, a * Row, open, a * Row, Halo + 1); continue; }
                if (!begun) { begun = true; one.Clear(); two.Clear(); for (int k = -Blur; k <= Blur; k++) { int from = (a + k & Rays - 1) * Row; for (int r = 0; r < Row; r++) { one[r] += raw[from + r]; two[r] += rawHim[from + r]; } } }
                else
                {
                    int into = (a + Blur & Rays - 1) * Row, gone = (a - Blur - 1 & Rays - 1) * Row, r = 0;
                    for (; r + wide <= Row; r += wide) { (new Vector<float>(one.Slice(r)) + new Vector<float>(raw, into + r) - new Vector<float>(raw, gone + r)).CopyTo(one.Slice(r)); (new Vector<float>(two.Slice(r)) + new Vector<float>(rawHim, into + r) - new Vector<float>(rawHim, gone + r)).CopyTo(two.Slice(r)); }
                    for (; r < Row; r++) { one[r] += raw[into + r] - raw[gone + r]; two[r] += rawHim[into + r] - rawHim[gone + r]; }
                }
                // (what comes through a thick wall is nothing)
                int to = a * Row; for (int r = 0; r < Row; r++) { open[to + r] = Mathf.Max(0, one[r] * (1f / (2 * Blur + 1)) - .12f) * (1 / .88f); him[to + r] = two[r] * (1f / (2 * Blur + 1)); }
            }
        });
    }

    // (what is very bright is held back: nothing here is to dazzle)
    static byte Soft(float v) => (byte)Mathf.Min(255, v < 150 ? v : 150 + (v - 150) * .5f);

    // laid over the picture, between two columns. What he sees is learnt on the way, little by little, so that it comes out of the black
    public void Lay(Color32[] pixels, Cells grid, Glow glow, int from, int to)
    {
        const int Row = Far + 1; byte[] mat = grid.mat; float scale = (Fine - 1) / Most; int feet = ey - 9, drift = Time.frameCount >> 4;
        Parallel.For(0, H, [MethodImpl(Now)] (y) =>
        {
            Span<Vector3> lamps = stackalloc Vector3[to - from]; bool lit = glow.Row(lamps, y, from); int dy = y - ey, i = y * W + from, table = (dy + Tall) * (2 * Wide + 1) + Wide - ex; bool level = dy >= -Tall && dy <= Tall, about = y - feet >= -40 && y - feet <= 40;
            for (int x = from; x < to; x++, i++)
            {
                int dx = x - ex; float see = 0, torch = 0, near = 0, k = 0; Vector3 lamp = lit ? lamps[x - from] : default; float most = lit ? Mathf.Max(lamp.x, Mathf.Max(lamp.y, lamp.z)) : 0;
                if (level && dx >= -Wide && dx <= Wide)
                {
                    int a = angle[table + x], r = reach[table + x];
                    if (r <= Far && cone[a] > 0) { float free = open[a * Row + r]; see = free * cone[a] * seesFar[r]; torch = free * beam[a] * torchFar[r]; k = see * Mathf.Max(finds[r], Mathf.Min(1, most * 2)); }
                    if (r <= Halo) k = Mathf.Max(k, halo[r] * strength * Mathf.Max(0, open[a * Row + r] - (cone[a] > 0 ? 0 : .12f)));
                    if (about && dx >= -40 && dx <= 40) near = strength * (1 - Ease(6, 40, MathF.Sqrt(dx * dx + (y - feet) * (y - feet))));
                }
                int was = known[i], now = (int)(k * 255); if (now > was) known[i] = (byte)(was = Math.Min(now, was + 14));
                float seen = learnt[was]; if (seen == 0 && see < .004f && near == 0) { pixels[i] = new Color32(0, 0, 0, 255); continue; }
                int grain = bayer[(y & 3) * 4 + (x & 3)] * Fine; float Of(float v) => steps[grain + Math.Min(Fine - 1, (int)(v * scale))];
                bool air = mat[i] == 0 || actors[i]; float plain = Of(.6f * seen * (1 - see) + .82f * see + .3f * near); torch = torch > 0 ? Of(torch * (air ? 1.35f : 2.3f)) : 0;
                float red = plain * .82f + torch * 1.06f, green = plain * .95f + torch, blue = plain * 1.12f + torch * .86f;
                if (most > .01f) { float by = (.75f + .25f * Mathf.Min(1, see * 2)) * seen; red += Of(lamp.x) * by; green += Of(lamp.y) * by; blue += Of(lamp.z) * by; }
                var c = pixels[i]; float grey = c.r * .3f + c.g * .5f + c.b * .2f, whole = .45f + .55f * Mathf.Min(1, see * 2.2f + torch + near + most * 2.4f), rest = grey * (1 - whole);
                red *= c.r * whole + rest * .8f; green *= c.g * whole + rest * .94f; blue *= c.b * whole + rest * 1.12f;
                // the dust in the beam, that sinks slowly
                if (air && torch > .02f) { float dust = torch * 9; if (((uint)(x * 374761393 + (y + drift) * 668265263) * 1274126177u >> 16) > 65350) dust += torch * 75; red += dust; green += dust * .95f; blue += dust * .8f; }
                pixels[i] = new Color32(Soft(red), Soft(green), Soft(blue), 255);
            }
        });
    }
}
