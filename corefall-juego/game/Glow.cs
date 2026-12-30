using System.Threading.Tasks;
using Core;
using Engine;

// The light that fire, lava, sparks and full crystals give off: worked out on a coarse map, stopped by what is solid, and laid
// over the picture. It only brightens: nothing in the room is darkened.
public class Glow
{
    const int Side = 4;                        // cells to a side of a point of the map
    const float Air = .9f, Wall = .55f;        // what is left of the light after a point of each
    const float Strongest = .5f;               // how much of the picture it may cover
    readonly int w, h;
    readonly Vector3[] light, last, soft, gives;      // `gives`: what each point gives of its own
    readonly bool[] drinks; readonly System.Collections.Generic.List<(int at, float was)> dimmed = new System.Collections.Generic.List<(int at, float was)>(); readonly float[] clear;                    // what each point lets through
    readonly Color32[] pixels;
    // what a block gives and lets through is worked out again only when something in it has changed since, or may have
    const int Points_ = Cells.Block / Side, Anew = -9; readonly int[] asked; Cells of; readonly bool[] shines, bright;      // of each block, the step in which that was done; Anew, not yet, or it changes by itself. Whether it gives any light, and whether there is any in it
    readonly float[] crystal, stored;          // the share of each point that is crystal, and how full that is
    // the crystals more than half full, each as the points of the map it takes, by a cell of them: for whoever draws what they give off
    public readonly System.Collections.Generic.List<System.Collections.Generic.List<(int x, int y)>> loaded = new System.Collections.Generic.List<System.Collections.Generic.List<(int x, int y)>>();
    public readonly Texture2D picture;

    public Glow(int cellsWide, int cellsHigh)
    {
        w = (cellsWide + Side - 1) / Side; h = (cellsHigh + Side - 1) / Side;
        light = new Vector3[w * h]; last = new Vector3[w * h]; soft = new Vector3[w * h]; gives = new Vector3[w * h]; asked = new int[(w + Points_ - 1) / Points_ * ((h + Points_ - 1) / Points_)]; shines = new bool[asked.Length]; bright = new bool[asked.Length]; System.Array.Fill(asked, Anew); clear = new float[w * h]; drinks = new bool[w * h]; crystal = new float[w * h]; stored = new float[w * h]; pixels = new Color32[w * h];
        // drawn over the picture it must match it: it may reach past the last cell
        picture = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
    }
    public Vector2 Reach => new Vector2(w * Side, h * Side);          // in cells

    // what a full cell of each material gives, and which of them stop the light
    static readonly Vector3[] shine = System.Array.ConvertAll(Core.Material.All, m => new Vector3(m.shines >> 16, m.shines >> 8 & 255, m.shines & 255) / 255);
    static readonly bool[] stops = System.Array.ConvertAll(Core.Material.All, m => m.kind == Kind.Static || m.kind == Kind.Powder);
    static Glow() { stops[(int)Mat.Actor] = stops[(int)Mat.Glass] = stops[(int)Mat.Jade] = false; }
    static readonly Vector3 Electric = new Vector3(.45f, .75f, 1), Embers = new Vector3(1, .55f, .18f), Stored = new Vector3(.55f, .4f, .95f), Radiant = new Vector3(.35f, .85f, 1), Star = new Vector3(.62f, .35f, 1);

    // a light that is not in the grid, for the next picture
    readonly System.Collections.Generic.List<(int at, Vector3 c)> lamps = new System.Collections.Generic.List<(int at, Vector3 c)>();
    public void Lamp(int cellX, int cellY, Vector3 c) => lamps.Add((cellY / Side * w + cellX / Side, c));

    // no light is left of the room before: it would show him places of the new one
    // the window on the level goes along: the light with it. What comes in is dark until it is worked out
    public void Slide(int dx, int dy)
    {
        dx /= Side; dy /= Side; Cells.Slide(last, dy * w + dx); Cells.Slide(pixels, dy * w + dx); lamps.Clear(); System.Array.Fill(asked, Anew); System.Array.Fill(bright, true);
        for (int y = 0; y < h; y++) { bool all = dy > 0 && y >= h - dy || dy < 0 && y < -dy; if (all) { System.Array.Clear(last, y * w, w); System.Array.Clear(pixels, y * w, w); } else if (dx != 0) { int n = Mathf.Min(w, Mathf.Abs(dx)), from = y * w + (dx > 0 ? w - n : 0); System.Array.Clear(last, from, n); System.Array.Clear(pixels, from, n); } }
    }
    // all of it is worked out anew: to see that nothing had been missed
    internal void Forget() => System.Array.Fill(asked, Anew); internal Vector3[] Given => gives;
    internal bool[] Sure { get { var l = new bool[w * h]; for (int i = 0; i < l.Length; i++) l[i] = asked[i / w / Points_ * ((w + Points_ - 1) / Points_) + i % w / Points_] != Anew; return l; } }      // (those not left for their turn)
    public void Out() { System.Array.Clear(last); lamps.Clear(); }

    // whether a row has any light between two columns
    public bool Any(int from, int to, int y)
    {
        int low = Mathf.Clamp((int)((y + .5f) / Side - .5f), 0, h - 2) * w, end = Mathf.Min(w - 1, to / Side + 1);
        for (int x = Mathf.Max(0, from / Side - 1); x <= end; x++) { var a = last[low + x]; var b = last[low + w + x]; if (a.x + a.y + a.z + b.x + b.y + b.z > .004f) return true; }
        return false;
    }
    // the light at each cell of a row, or in the middle of each square of so many, for the dark (see Sight): it reaches further there than what is laid over the picture. False when there is none
    public bool Row(System.Span<Vector3> into, int y, int from, int each = 1)
    {
        float half = each * .5f, v = Mathf.Clamp((y + half) / Side - .5f, 0, h - 1.001f); int b = (int)v, k = b * w; v -= b; bool any = false; Vector3 one = default, two = default; int at = -1;
        Vector3 Of(int x) { var c = Vector3.Lerp(last[k + x], last[k + w + x], v); float most = Mathf.Max(c.x, Mathf.Max(c.y, c.z)); if (most < .004f) return default; any = true; return c * (1.05f / Mathf.Sqrt(most)); }
        for (int i = 0; i < into.Length; i++) { float u = Mathf.Clamp((from + i * each + half) / Side - .5f, 0, w - 1.001f); int a = (int)u; if (a != at) { one = a == at + 1 && at >= 0 ? two : Of(a); two = Of(a + 1); at = a; } into[i] = Vector3.Lerp(one, two, u - a); }
        return any;
    }

    // the same for the card: each point from (x, y) on, `wide` to a row, as its square root, or the faintest would be lost in a byte
    public void Points(Color32[] into, int x, int y, int wide)
    {
        for (int k = 0; k < into.Length; k++) { var c = last[Mathf.Min(h - 1, y + k / wide) * w + Mathf.Min(w - 1, x + k % wide)]; into[k] = c.x + c.y + c.z == 0 ? default : new Color32((byte)(Mathf.Sqrt(c.x) * 255 + .5f), (byte)(Mathf.Sqrt(c.y) * 255 + .5f), (byte)(Mathf.Sqrt(c.z) * 255 + .5f), 255); }
    }
    public (int w, int h) Size => (w, h);

    public float Most(int x, int y) { var c = last[Mathf.Clamp(y / Side, 0, h - 1) * w + Mathf.Clamp(x / Side, 0, w - 1)]; return Mathf.Max(c.x, Mathf.Max(c.y, c.z)); }
    // from (x0, y0) to (x1, y1): what is shown and as much again on every side, that he be shown what was lit there when he comes to it.
    // `sight`: only over what he knows, when there is the dark
    // `edge`: how much of that, on every side but the ends of the room, is only gone through for the light that comes from it. `aside`: not shown yet
    public void Work(Cells grid, int x0, int y0, int x1, int y1, Sight sight = null, int edge = 0, bool aside = false)
    {
        int a = Mathf.Max(0, x0 / Side), z = Mathf.Min(w, (x1 + Side - 1) / Side), wide = z - a, low = Mathf.Max(0, y0 / Side), top = Mathf.Min(h, (y1 + Side - 1) / Side), high = top - low;
        int rim = edge / Side, a1 = a == 0 ? 0 : a + rim, z1 = z == w ? w : z - rim, low1 = low == 0 ? 0 : low + rim, top1 = top == h ? h : top - rim; if (a1 >= z1 || low1 >= top1) return;
        byte[] mat = grid.mat, charge = grid.charge, life = grid.life;
        if (of != grid) { of = grid; System.Array.Fill(asked, Anew); }
        int bw = (w + Points_ - 1) / Points_, bx0 = a / Points_, by0 = low / Points_, across = (z + Points_ - 1) / Points_ - bx0;
        Crew.For(0, across * ((top + Points_ - 1) / Points_ - by0), block =>
        {
            int bx = bx0 + block % across, by = by0 + block / across, b_ = by * bw + bx; bool stays = !grid.Hot(bx, by), any = false; if (stays && asked[b_] != Anew && grid.Changed(bx, by) < asked[b_]) return;
            for (int y = by * Points_; y < System.Math.Min(h, (by + 1) * Points_); y++) for (int x = bx * Points_; x < System.Math.Min(w, (bx + 1) * Points_); x++)
            {
                float r = 0, g = 0, b = 0; int solid = 0, gems = 0, held = 0, dark_ = 0;
                for (int v = y * Side; v < (y + 1) * Side && v < grid.H; v++)
                    for (int u = x * Side, i = v * grid.W + u; u < (x + 1) * Side && u < grid.W; u++, i++)
                    {
                        byte m = mat[i];
                        if (m == 0) continue;
                        if (m is (byte)Mat.Lightless or (byte)Mat.Void) dark_++; if (stops[m]) solid++; if (life[i] != 0 || charge[i] != 0) stays = false;
                        if (m == (byte)Mat.Crystal) { gems++; held += life[i]; }
                        var c = shine[m]; float part = 1;
                        if (charge[i] != 0) { c = Electric; if (m == (byte)Mat.StarIron) (c, part) = (Star, .8f); else if (m == (byte)Mat.Hemolymph) part = .7f; else if (m != (byte)Mat.Crystal) part = .1f; }      // (its light is that of the bolts)
                        else if (life[i] != 0)
                        {
                            if (m == (byte)Mat.Crystal) { c = Stored; part = life[i] / 255f; }
                            else if (grid.OnFire(i)) c = m == (byte)Mat.Votive ? Star : Embers;
                            else if (m == (byte)Mat.Diamond) { c = Radiant; part = life[i] / 255f; }
                        }
                        if (grid.warmth[i] > 90 && Cells.Glowing(m)) { float hot = Mathf.Min(1, (grid.warmth[i] - 90) / 110) * .5f; r += hot; g += hot * .3f; b += hot * .05f; }
                        r += c.x * part; g += c.y * part; b += c.z * part;
                    }
                int at = y * w + x;
                crystal[at] = gems / (float)(Side * Side); stored[at] = held;
                // a few lit cells are enough. All three alike, or its colour would wash out
                float most = r > g ? r > b ? r : b : g > b ? g : b, part_ = most > 5 ? 1 / most : .2f;
                gives[at] = new Vector3(r * part_, g * part_, b * part_); any |= most > 0;
                clear[at] = Air + (Wall - Air) * solid / (Side * Side); drinks[at] = dark_ > 5;
            }
            asked[b_] = stays ? grid.Steps : Anew; shines[b_] = any;
        });
        // where nothing gives any light, nor is there any left, there is nothing to work out: most of the caves
        bool dark = true; for (int by = by0; dark && by * Points_ < top; by++) for (int bx = bx0; bx < bx0 + across; bx++) if (shines[by * bw + bx] || bright[by * bw + bx]) { dark = false; break; }
        foreach (var (at, _) in lamps) { if (!dark) break; int x = at % w, y = at / w; dark = x < a || x >= z || y < low || y >= top; }
        if (dark) { if (!aside) loaded.Clear(); return; }
        for (int by = low1 / Points_; by * Points_ < top1; by++) for (int bx = a1 / Points_; bx * Points_ < z1; bx++) if (by * Points_ >= low1 && (by + 1) * Points_ <= top1 && bx * Points_ >= a1 && (bx + 1) * Points_ <= z1) bright[by * bw + bx] = false;
        Crew.For(low, top, y => System.Array.Copy(gives, y * w + a, light, y * w + a, wide));
        if (!aside) Load(a, z, low, top);
        int kept = 0; for (int n = 0; n < lamps.Count; n++) { var (at, c) = lamps[n]; int ax = at % w, ay = at / w; if ((ax < a1 || ax >= z1 || ay < low1 || ay >= top1) && kept < 6000) lamps[kept++] = (at, c); if (ax < a || ax >= z || ay < low || ay >= top) continue; var sum = light[at] + c * .4f; float most = Mathf.Max(sum.x, Mathf.Max(sum.y, sum.z)); light[at] = most > 1 ? sum / most : sum; }
        lamps.RemoveRange(kept, lamps.Count - kept);      // (those out of it wait for when that part is worked out)
        Drink(a, z, low, top);
        // it runs along the rows and the columns, both ways, twice: enough to turn round a corner
        for (int round = 0; round < 2; round++)
        {
            Crew.For(low, top, y => { Run(y * w + a, 1, wide); Run(y * w + z - 1, -1, wide); });
            Crew.For(0, (wide + Band - 1) / Band, n => { int x = a + n * Band, end = Mathf.Min(z, x + Band); for (int y = low + 1; y < top; y++) Pass(y * w + x, -w, end - x); for (int y = top - 2; y >= low; y--) Pass(y * w + x, w, end - x); });
        }
        for (int k = dimmed.Count - 1; k >= 0; k--) clear[dimmed[k].at] = dimmed[k].was; dimmed.Clear();
        // rounded off, and eased from the step before so that flames do not make it jump
        Crew.For(low, top, y => Soften(light, soft, y * w + a, wide));
        Crew.For(low, top, y => { int i = y * w + a, p = y > low ? i - w : i, q = y > low + 1 ? p - w : p, n = y < top - 1 ? i + w : i, o = y < top - 2 ? n + w : n; Mean(soft, light, i, p, q, n, o, wide); });
        Crew.For(low1, top1, y =>
        {
            for (int i = y * w + a1; i < y * w + z1; i++)
            {
                var c = Vector3.Lerp(last[i], light[i], .35f); float most = Mathf.Max(c.x, Mathf.Max(c.y, c.z)); if (most < .001f) c = default; else bright[y / Points_ * bw + (i - y * w) / Points_] = true; last[i] = c;
                float shown = sight == null ? 1 : sight.Known((i - y * w) * Side + 2, y * Side + 2) * .55f; if (most * shown < .01f) { pixels[i] = default; continue; }
                pixels[i] = new Color(c.x / most, c.y / most, c.z / most, shown * most * Strongest * (1 - .8f * crystal[i]));      // (over a crystal hardly any: it would hide its texture)
            }
        });
        if (!aside) picture.Show(pixels, w, h, a, z, low, top);
    }

    // beside the stone without light, and over the liquid void, no light goes far, and what shines there shines less
    const int Thirst = 7;
    void Drink(int a, int z, int low, int top)
    {
        for (int y = low; y < top; y++) for (int row = y * w, x = a; x < z; x++)
        {
            int free = System.MemoryExtensions.IndexOf(System.MemoryExtensions.AsSpan(drinks, row + x, z - x), true); if (free < 0) break; x += free; int here = row + x; light[here] = default; if (x > a && x < z - 1 && y > low && y < top - 1 && drinks[here - 1] && drinks[here + 1] && drinks[here - w] && drinks[here + w]) continue;
            for (int v = -Thirst; v <= Thirst; v++) for (int u = -Thirst; u <= Thirst; u++) { int X = x + u, Y = y + v, far = u * u + v * v; if (far > Thirst * Thirst || X < a || X >= z || Y < low || Y >= top) continue; int at = Y * w + X; float to = .5f + .38f * Mathf.Sqrt(far) / Thirst; if (clear[at] <= to) continue; dimmed.Add((at, clear[at])); light[at] = light[at] * (to / clear[at]); clear[at] = to; }
        }
    }

    // which crystals are more than half full: each taken whole, as its charge is not even through it
    void Load(int a, int z, int low, int top)
    {
        loaded.Clear();
        var seen = new System.Collections.Generic.HashSet<int>();
        for (int row = low; row < top; row++) for (int start = row * w + a, end = row * w + z; start < end; start++)
        {
            int free = System.MemoryExtensions.IndexOfAnyExcept(System.MemoryExtensions.AsSpan(crystal, start, end - start), 0f); if (free < 0) break; start += free; if (!seen.Add(start)) continue;
            var all = new System.Collections.Generic.List<int> { start }; float held = 0, cells = 0;
            for (int n = 0; n < all.Count; n++)
            {
                int at = all[n], x = at % w, y = at / w; held += stored[at]; cells += crystal[at] * Side * Side;
                for (int v = -1; v <= 1; v++)
                    for (int u = -1; u <= 1; u++)
                    {
                        int j = (y + v) * w + x + u;
                        if (x + u >= a && x + u < z && y + v >= low && y + v < top && crystal[j] > 0 && seen.Add(j)) all.Add(j);
                    }
            }
            if (held > cells * Cells.Full * .5f) loaded.Add(all.ConvertAll(at => (at % w * Side, at / w * Side)));
        }
    }

    // the same down or up the columns, by bands of them and row by row, as they lie in memory: what comes to each point from the row at `back`
    const int Band = 32;
    void Pass(int from, int back, int count)
    {
        for (int i = from; i < from + count; i++) { var c = light[i + back] * clear[i]; var here = light[i]; if (here.x + here.y + here.z < c.x + c.y + c.z) light[i] = c; }
    }
    void Run(int from, int step, int count)
    {
        float r = 0, g = 0, b = 0;
        for (int k = 0, i = from; k < count; k++, i += step)
        {
            float part = clear[i]; r *= part; g *= part; b *= part;
            var here = light[i];
            // the brighter of the two, whole: channel by channel the colours of two lights would turn grey
            if (here.x + here.y + here.z >= r + g + b) { r = here.x; g = here.y; b = here.z; }
            else light[i] = new Vector3(r, g, b);
        }
    }

    // the mean of five along a row
    static void Soften(Vector3[] a, Vector3[] into, int from, int count)
    {
        void One(int k) { int i = from + k, p = k > 0 ? i - 1 : i, q = k > 1 ? p - 1 : p, n = k < count - 1 ? i + 1 : i, o = k < count - 2 ? n + 1 : n; Mean(a, into, i, p, q, n, o, 1); }
        if (count < 5) { for (int k = 0; k < count; k++) One(k); return; } One(0); One(1); Mean(a, into, from + 2, from + 1, from, from + 3, from + 4, count - 4); One(count - 2); One(count - 1);
    }
    // of so many points from each of five places
    static void Mean(Vector3[] from, Vector3[] into, int i, int p, int q, int n, int o, int count)
    {
        System.ReadOnlySpan<float> Of(int at) => System.Runtime.InteropServices.MemoryMarshal.Cast<Vector3, float>(System.MemoryExtensions.AsSpan(from, at, count)); var a = Of(i); var b = Of(p); var c = Of(q); var d = Of(n); var e = Of(o); var to = System.Runtime.InteropServices.MemoryMarshal.Cast<Vector3, float>(System.MemoryExtensions.AsSpan(into, i, count));
        int k = 0, wide = System.Numerics.Vector<float>.Count; for (; k <= to.Length - wide; k += wide) ((new System.Numerics.Vector<float>(a[k..]) + new System.Numerics.Vector<float>(b[k..]) + new System.Numerics.Vector<float>(c[k..]) + new System.Numerics.Vector<float>(d[k..]) + new System.Numerics.Vector<float>(e[k..])) * .2f).CopyTo(to[k..]);
        for (; k < to.Length; k++) to[k] = (a[k] + b[k] + c[k] + d[k] + e[k]) * .2f;
    }

    // the light that falls along a row, cell by cell, evened out between the points of the map
    public struct Ray
    {
        readonly Vector3[] of; readonly int low, high, w; readonly float up; int x; Vector3 a, b; int at;
        public Ray(Glow g, int from, int y)
        {
            of = g.last; w = g.w; float v = (y + .5f) / Side - .5f; int row = Mathf.FloorToInt(v); up = v - row; low = Mathf.Clamp(row, 0, g.h - 1) * w; high = Mathf.Clamp(row + 1, 0, g.h - 1) * w; x = from; at = int.MinValue; a = b = default;
        }
        Vector3 Point(int k) { k = k < 0 ? 0 : k >= w ? w - 1 : k; return Vector3.Lerp(of[low + k], of[high + k], up); }
        public Vector3 Next()
        {
            float u = (x++ + .5f) / Side - .5f; int k = (int)(u + 1) - 1; if (k != at) { a = k == at + 1 ? b : Point(k); b = Point(k + 1); at = k; }
            return Vector3.Lerp(a, b, u - k);
        }
    }

    public Color32 Tint(int cellX, int cellY) => pixels[cellY / Side * w + cellX / Side];
    public float At(int cellX, int cellY) => pixels[cellY / Side * w + cellX / Side].a / 255f;
}
