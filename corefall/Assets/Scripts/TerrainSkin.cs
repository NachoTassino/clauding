using UnityEngine;

// The terrain's own pixel art, made here: one seamless 64 x 64 picture per material, read by the world cell so it stays put when the
// rock is cut, and a class per material that says what grows on its edges. A new material only needs its row in Look().
public static class TerrainSkin
{
    public const int Size = 64, Slices = 64;
    public enum Edge { None, Stone, Built, Organic, Ice }
    enum Pattern { Grain, Mottled, Cracked, Pebbles, Plates, Streaks, Blobs, Facets, Nuggets, Columns, Bands, Planks, Fractured, Shine }

    // the pattern, how strong its tones are, and what its edges do
    static (Pattern pattern, float contrast, Edge edge) Look(Mat m)
    {
        switch (m)
        {
            case Mat.Rock: return (Pattern.Cracked, 1f, Edge.Stone);
            case Mat.Regolith: return (Pattern.Pebbles, .9f, Edge.Stone);
            case Mat.LooseRock: return (Pattern.Fractured, 1.1f, Edge.Stone);
            case Mat.Bedrock: return (Pattern.Cracked, 1.5f, Edge.Stone);
            case Mat.Basalt: return (Pattern.Columns, 1f, Edge.Stone);
            case Mat.Obsidian: return (Pattern.Facets, 1.4f, Edge.Stone);
            case Mat.Ore: case Mat.RadOre: return (Pattern.Nuggets, 1f, Edge.Stone);
            case Mat.Metal: case Mat.Hull: return (Pattern.Plates, .8f, Edge.Built);
            case Mat.Tank: case Mat.O2Tank: case Mat.CryoTank: case Mat.Drum: return (Pattern.Bands, .7f, Edge.Built);
            case Mat.Crate: return (Pattern.Planks, 1f, Edge.Built);
            case Mat.Glass: return (Pattern.Shine, .5f, Edge.Built);
            case Mat.Rust: return (Pattern.Blobs, 1.4f, Edge.Built);
            case Mat.Ice: return (Pattern.Streaks, .7f, Edge.Ice);
            case Mat.DryIce: case Mat.MethaneIce: return (Pattern.Blobs, .6f, Edge.Ice);
            case Mat.Fungus: case Mat.Moss: return (Pattern.Blobs, 1.3f, Edge.Organic);
            case Mat.Amber: return (Pattern.Blobs, .8f, Edge.Organic);
            case Mat.Crystal: return (Pattern.Facets, 1f, Edge.Ice);
            case Mat.Rubble: case Mat.Scrap: return (Pattern.Pebbles, 1.3f, Edge.None);
            case Mat.Snow: case Mat.Ash: return (Pattern.Grain, .4f, Edge.None);
            default: return (Pattern.Grain, 1f, Edge.None);
        }
    }

    public static Texture2DArray Build()
    {
        var art = new Texture2DArray(Size, Size, Slices, TextureFormat.RGBA32, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
        var px = new Color32[Size * Size];
        for (int m = 0; m < World.Info.Length; m++)
        {
            var kind = World.Info[m].kind;
            if (kind != Kind.Solid && kind != Kind.Powder) continue;
            var (pattern, contrast, _) = Look((Mat)m);
            var baseColor = World.Info[m].color;
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    var (tone, glow) = Tone(pattern, x, y, m);
                    var c = baseColor;
                    float k = 1 + (tone - 2) * .17f * contrast;      // five tones, 0 to 4, around the material's colour
                    if ((Mat)m == Mat.Ore && glow > 0) c = new Color(1f, .82f, .25f);
                    if ((Mat)m == Mat.RadOre && glow == 0) c = new Color(.16f, .17f, .2f);
                    px[y * Size + x] = new Color(Mathf.Clamp01(c.r * k), Mathf.Clamp01(c.g * k), Mathf.Clamp01(c.b * k), Mathf.Clamp01(glow * World.Info[m].glow * .5f));
                }
            art.SetPixels32(px, m);
        }
        art.Apply(false, true);
        return art;
    }

    public static float[] Edges()
    {
        var e = new float[Slices];
        for (int m = 0; m < World.Info.Length; m++) e[m] = (float)Look((Mat)m).edge;
        return e;
    }

    // ---------- seamless noise: everything wraps at Size ----------
    static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177);
            h = (h ^ (h >> 13)) * 1103515245u;
            return (h ^ (h >> 16)) % 10000 / 10000f;
        }
    }

    static float Value(int x, int y, int cell, int seed)
    {
        int n = Size / cell, x0 = x / cell, y0 = y / cell;
        float fx = (x % cell) / (float)cell, fy = (y % cell) / (float)cell;
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        float a = Hash(x0 % n, y0 % n, seed), b = Hash((x0 + 1) % n, y0 % n, seed), c = Hash(x0 % n, (y0 + 1) % n, seed), d = Hash((x0 + 1) % n, (y0 + 1) % n, seed);
        return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
    }

    // distance to the nearest and second nearest of one point per cell, and which point is nearest
    static (float near, float next, float id) Worley(int x, int y, int cell, int seed)
    {
        int n = Size / cell; float near = 1e9f, next = 1e9f, id = 0;
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int gx = x / cell + dx, gy = y / cell + dy, wx = (gx + n) % n, wy = (gy + n) % n;
                float px = (gx + Hash(wx, wy, seed)) * cell, py = (gy + Hash(wx, wy, seed + 1)) * cell;
                float d = Mathf.Sqrt((x + .5f - px) * (x + .5f - px) + (y + .5f - py) * (y + .5f - py));
                if (d < near) { next = near; near = d; id = Hash(wx, wy, seed + 2); }
                else if (d < next) next = d;
            }
        return (near, next, id);
    }

    // the tone (0 darkest to 4 lightest) and how much the pixel shines
    static (float tone, float glow) Tone(Pattern p, int x, int y, int seed)
    {
        float grain = Hash(x, y, seed), blot = Value(x, y, 16, seed + 3) * .65f + Value(x, y, 8, seed + 4) * .35f;
        float tone = Mathf.Floor(blot * 4.4f), glow = 1;
        switch (p)
        {
            case Pattern.Grain: tone = 1 + Mathf.Floor(grain * 3) + (blot > .65f ? 1 : 0); break;
            case Pattern.Mottled: break;
            case Pattern.Cracked:
                {
                    var (near, next, id) = Worley(x, y, 16, seed);
                    tone = 1 + Mathf.Floor(blot * 2.6f) + (grain > .93f ? 1 : grain < .1f ? -1 : 0);
                    if (next - near < 1.1f && id > .45f) tone = 0;
                    break;
                }
            case Pattern.Fractured:                 // stones with dark joints all round: this rock comes apart
                {
                    var (near, next, id) = Worley(x, y, 8, seed);
                    tone = next - near < 1.3f ? 0 : 1.5f + Mathf.Floor(id * 3) + (grain > .9f ? .5f : 0);
                    break;
                }
            case Pattern.Pebbles:
                {
                    var (near, _, id) = Worley(x, y, 8, seed);
                    tone = near < 1.6f + id * 1.8f && id > .35f ? 3 + (near < 1.2f ? 1 : 0) : 1 + Mathf.Floor(grain * 2);
                    break;
                }
            case Pattern.Plates:
                {
                    int ox = (y / 12 % 2) * 8, lx = (x + ox) % 16, ly = y % 12;
                    tone = 2 + (Hash((x + ox) / 16, y / 12, seed) > .6f ? .5f : 0);
                    if (lx == 0 || ly == 0) tone = 0; else if (ly == 11) tone = 3.5f; else if ((lx == 2 || lx == 14) && (ly == 2 || ly == 9)) tone = 4;
                    break;
                }
            case Pattern.Streaks: tone = 2 + Mathf.Floor(Value((x + y) % Size, (x + y) % Size, 4, seed) * 2) - (blot < .3f ? 1 : 0) + ((x - y + Size) % 32 < 2 && grain > .4f ? 2 : 0); break;
            case Pattern.Blobs:
                {
                    var (near, _, id) = Worley(x, y, 8, seed);
                    tone = Mathf.Floor(blot * 3) + (near < 2.2f && id > .5f ? 2 : 0) - (near > 4.5f ? 1 : 0);
                    break;
                }
            case Pattern.Facets:
                {
                    var (near, next, id) = Worley(x, y, 16, seed);
                    tone = next - near < .9f ? 4 : Mathf.Floor(id * 4);
                    glow = grain > .97f ? 2 : .5f;
                    break;
                }
            case Pattern.Nuggets:
                {
                    var (near, _, id) = Worley(x, y, 8, seed);
                    bool nugget = near < 2.6f && id > .55f;
                    tone = nugget ? 2 + (near < 1.2f ? 2 : 0) : 1 + Mathf.Floor(blot * 2.5f);
                    glow = nugget ? 1 : 0;
                    break;
                }
            case Pattern.Columns: tone = x % 8 == 0 || (y + (int)(Hash(x / 8, 0, seed) * 32)) % 32 == 0 ? 0 : 1.5f + Mathf.Floor(Hash(x / 8, 1, seed) * 2.5f) + (x % 8 == 1 ? 1 : 0); break;
            case Pattern.Bands: tone = y % 16 < 2 ? .5f : y % 16 == 2 ? 3.5f : 2 + (grain > .92f ? -1 : 0); break;
            case Pattern.Planks:
                {
                    int ly = y % 8;
                    tone = ly == 0 || (x + (y / 8) * 13) % 24 == 0 ? 0 : 2 + Mathf.Floor(Value(x, y / 8 * 8, 4, seed) * 2) - (ly == 1 ? .5f : 0);
                    break;
                }
            case Pattern.Shine: tone = (x + y) % 24 < 2 ? 4 : (x + y) % 24 == 4 ? 3 : 2; break;
        }
        return (Mathf.Clamp(tone, 0, 4), glow);
    }
}
