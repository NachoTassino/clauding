using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

// Hands the cells around the camera to the graphics card, which draws them with depth, shadows and moving liquids.
// Here: the data textures, the glow that spreads from hot matter, the lamp list and the drops from falling liquid.
public partial class World
{
    public struct Style { public Color tint, accent, ambient; public float surface; public bool deck; }

    const int Pad = 48;                            // cells surveyed beyond the screen, so shadows and glow come in from outside
    const int G = 4;                               // glow is spread on a grid this many cells wide
    const int Deep = 63;                           // "cells below an open surface" stops counting here

    GameObject view; Material surfaceMat, mirrorMat, lightMat; Mesh quad; ParticleSystem drops;
    Texture2D cellTex, shapeTex, flowTex, spreadTex; RenderTexture lightTex;
    int dx0, dy0, dw, dh;                          // the surveyed window, in cells
    Mat[] seen; byte[] solidAt; int[] inside;                  // inside: depth into rock, in tenths of a cell
    Color32[] cellPx, shapePx, flowPx; Color[] spread; bool[] wall;
    readonly List<int> falling = new List<int>();
    readonly Vector4[] lampPos = new Vector4[16], lampCol = new Vector4[16], actorPos = new Vector4[12];

    static Texture2D noiseTex;

    public void BuildView()
    {
        surfaceMat = new Material(Resources.Load<Shader>("Terrain"));
        mirrorMat = new Material(Resources.Load<Shader>("TerrainMirror"));
        lightMat = new Material(Resources.Load<Shader>("TerrainLight"));
        if (!noiseTex) noiseTex = MakeNoise();
        Shader.SetGlobalTexture("_Noise", noiseTex);
        var cols = new Vector4[64];                    // the size of _MatCol in Terrain.cginc
        for (int i = 0; i < Info.Length; i++) cols[i] = new Vector4(Info[i].color.r, Info[i].color.g, Info[i].color.b, Info[i].color.a);
        Shader.SetGlobalVectorArray("_MatCol", cols);

        view = new GameObject("World", typeof(MeshFilter), typeof(MeshRenderer));
        quad = new Mesh
        {
            vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(-.5f, .5f), new Vector3(.5f, .5f), new Vector3(.5f, -.5f) },
            uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) },
            triangles = new[] { 0, 1, 2, 0, 2, 3 },
        };
        view.GetComponent<MeshFilter>().sharedMesh = quad;
        var r = view.GetComponent<MeshRenderer>(); r.sharedMaterials = new[] { surfaceMat, mirrorMat };      // the mirror draws after the models
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        BuildDrops();
    }

    void BuildDrops()
    {
        drops = new GameObject("Drops").AddComponent<ParticleSystem>();
        var main = drops.main; main.simulationSpace = ParticleSystemSimulationSpace.World; main.startSpeed = 0; main.maxParticles = 900; main.gravityModifier = 1.4f;
        var em = drops.emission; em.enabled = false;
        var sh = drops.shape; sh.enabled = false;
        var r = drops.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = new Material(Resources.Load<Shader>("Drop"));
        r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = .035f; r.lengthScale = 1.2f;
    }

    public void Destroy()
    {
        if (!view) return;
        Object.Destroy(view); Object.Destroy(quad); Object.Destroy(drops.gameObject);
        foreach (var o in new Object[] { surfaceMat, mirrorMat, lightMat, cellTex, shapeTex, flowTex, spreadTex, lightTex }) if (o) Object.Destroy(o);
    }

    // tileable: value noise, turbulence, cell edges (cracks and facets) and grain, one to a channel
    static Texture2D MakeNoise()
    {
        const int n = 256;
        var rng = new System.Random(5);
        var lattice = new float[65536]; for (int i = 0; i < lattice.Length; i++) lattice[i] = (float)rng.NextDouble();
        float Value(int x, int y, int period, int salt)
        {
            float fx = (float)x / n * period, fy = (float)y / n * period;
            int X = (int)fx, Y = (int)fy; fx -= X; fy -= Y; fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            float At(int a, int b) => lattice[(((b % period) * 251 + a % period) + salt * 7919) & 65535];
            return Mathf.Lerp(Mathf.Lerp(At(X, Y), At(X + 1, Y), fx), Mathf.Lerp(At(X, Y + 1), At(X + 1, Y + 1), fx), fy);
        }
        const int cellsAcross = 12;
        var points = new Vector2[cellsAcross * cellsAcross];
        for (int i = 0; i < points.Length; i++) points[i] = new Vector2((float)rng.NextDouble(), (float)rng.NextDouble());

        var px = new Color[n * n];
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
        {
            float v = 0, t = 0, amp = .5f;
            for (int o = 0, period = 4; o < 5; o++, period *= 2, amp *= .5f)
            {
                v += Value(x, y, period, o) * amp;
                t += Mathf.Abs(Value(x, y, period, o + 9) * 2 - 1) * amp;
            }
            float gx = (float)x / n * cellsAcross, gy = (float)y / n * cellsAcross, first = 9, second = 9;
            for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++)
            {
                int X = (int)gx + i, Y = (int)gy + j;
                var q = points[(Y + cellsAcross) % cellsAcross * cellsAcross + (X + cellsAcross) % cellsAcross];
                float d = new Vector2(X + q.x - gx, Y + q.y - gy).magnitude;
                if (d < first) { second = first; first = d; } else if (d < second) second = d;
            }
            px[y * n + x] = new Color(v, t, Mathf.Clamp01(second - first), (float)rng.NextDouble());
        }
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
        tex.SetPixels(px); tex.Apply(true);
        return tex;
    }

    // ---------- survey ----------
    public Color32 CellData(int x, int y) => cellPx[(y - dy0) * dw + x - dx0];       // solid matter, fluid matter, depth below surface, falling
    public Color32 FlowData(int x, int y) => flowPx[(y - dy0) * dw + x - dx0];

    public void Survey(int x0, int y0, int w, int h)
    {
        dx0 = x0; dy0 = y0;
        if (seen == null || dw != w || dh != h)
        {
            dw = w; dh = h; int n = w * h;
            seen = new Mat[n]; solidAt = new byte[n]; inside = new int[n]; cellPx = new Color32[n]; shapePx = new Color32[n]; flowPx = new Color32[n];
        }
        // rows and columns are independent, so they are shared among the processor's cores
        Parallel.For(0, h, j =>
        {
            for (int i = 0; i < w; i++)
            {
                int k = j * w + i; var m = Get(x0 + i, y0 + j, 0); var kind = Info[(int)m].kind;
                seen[k] = m; solidAt[k] = (byte)(kind == Kind.Solid || kind == Kind.Powder ? 1 : 0);
                inside[k] = solidAt[k] * 120;
            }
        });

        // how far inside the rock each solid cell is: this is what rounds the edges
        for (int j = 1; j < h - 1; j++) for (int k = j * w + 1, end = k + w - 2; k < end; k++)
        {
            int d = inside[k], o; if (d == 0) continue;
            if ((o = inside[k - 1] + 10) < d) d = o; if ((o = inside[k - w] + 10) < d) d = o; if ((o = inside[k - w - 1] + 14) < d) d = o; if ((o = inside[k - w + 1] + 14) < d) d = o;
            inside[k] = d;
        }
        for (int j = h - 2; j >= 1; j--) for (int k = j * w + w - 2, end = j * w + 1; k >= end; k--)
        {
            int d = inside[k], o; if (d == 0) continue;
            if ((o = inside[k + 1] + 10) < d) d = o; if ((o = inside[k + w] + 10) < d) d = o; if ((o = inside[k + w + 1] + 14) < d) d = o; if ((o = inside[k + w - 1] + 14) < d) d = o;
            inside[k] = d;
        }

        falling.Clear();
        var around = new[] { -w, -1, 1, w, -w - 1, -w + 1, w - 1, w + 1 };
        Parallel.For(0, w, i =>
        {
            int below = Deep;                                  // depth of the cell above, walking down the column
            Kind above = Kind.Empty;
            for (int j = h - 1; j >= 0; j--)
            {
                int k = j * w + i; var m = seen[k]; var kind = Info[(int)m].kind;
                bool solid = solidAt[k] == 1, liquid = kind == Kind.Liquid, fluid = !solid && kind != Kind.Empty;

                int depth = Deep;
                if (j < h - 1 && (solid || liquid))
                {
                    bool open = above == Kind.Empty || above == Kind.Gas || above == Kind.Fire;
                    bool same = solid ? above == Kind.Solid || above == Kind.Powder : above == Kind.Liquid;
                    depth = open ? 0 : same ? Mathf.Min(Deep, below + 1) : Deep;
                }
                below = depth; above = kind;

                // matter bleeds one cell outwards so the warped, rounded edge still knows what it is made of
                Mat hard = solid ? m : Mat.Air, soft = fluid ? m : Mat.Air;
                if (i > 0 && i < w - 1 && j > 0 && j < h - 1)
                    for (int a = 0; a < 8 && (hard == Mat.Air || soft == Mat.Air); a++)
                    {
                        var o = seen[k + around[a]];
                        if (solidAt[k + around[a]] == 1) { if (hard == Mat.Air) hard = o; }
                        else if (o != Mat.Air && soft == Mat.Air) soft = o;
                    }

                bool drop = liquid && j > 0 && seen[k - w] == Mat.Air;
                float fx = 0, fy = 0;
                if (liquid)
                {
                    if (drop) { fy = -1; lock (falling) falling.Add(k); }
                    else if (i > 0 && seen[k - 1] == Mat.Air) fx = -1;
                    else if (i < w - 1 && seen[k + 1] == Mat.Air) fx = 1;
                    else fx = Mathf.Sin((y0 + j) * .11f + (x0 + i) * .023f) * .6f;          // slow currents in a resting pool
                }
                // falling liquid is drawn as a streak as long as its fall speed, so a stream doesn't read as separate dots
                bool streak = false;
                if (m == Mat.Air) { var s = Streak(x0 + i, y0 + j); if (s != Mat.Air) { streak = true; soft = s; fy = -1; } }
                cellPx[k] = new Color32((byte)hard, (byte)soft, (byte)depth, (byte)(drop ? 255 : 0));
                shapePx[k] = new Color32((byte)(solid ? 255 : 0), (byte)(liquid || streak ? 255 : 0), (byte)(inside[k] * 255 / 120), (byte)(kind == Kind.Gas || kind == Kind.Fire ? 255 : 0));
                flowPx[k] = new Color32((byte)(128 + fx * 127), (byte)(128 + fy * 127), DecorAt(x0 + i, y0 + j), 0);      // b: background decor
            }
        });
    }

    static Texture2D Data(ref Texture2D t, int w, int h, FilterMode filter, TextureFormat format = TextureFormat.RGBA32)
    {
        if (t && t.width == w && t.height == h) return t;
        if (t) Object.Destroy(t);
        return t = new Texture2D(w, h, format, false, true) { filterMode = filter, wrapMode = TextureWrapMode.Clamp };
    }

    // ---------- glow that spreads from hot and shining matter ----------
    static Color Shine(Mat m) =>
        m == Mat.Lava ? new Color(1.1f, .42f, .08f) : m == Mat.Fire ? new Color(1.2f, .66f, .22f) : m == Mat.Crystal ? new Color(.5f, .9f, .12f)
        : m == Mat.Plasma ? new Color(.7f, .35f, 1.1f) : m == Mat.RadOre ? new Color(.2f, .6f, .05f) : m == Mat.Hydrazine ? new Color(.2f, .08f, .22f) : m == Mat.Lift ? new Color(.08f, .3f, .26f) : m == Mat.Cryo ? new Color(.05f, .18f, .3f)
        : m == Mat.Acid ? new Color(.25f, .5f, .02f) : m == Mat.Ore ? new Color(.35f, .24f, .04f) : m == Mat.Fungus ? new Color(.26f, .02f, .16f)
        : m == Mat.Amber ? new Color(.3f, .18f, .02f) : m == Mat.Spores ? new Color(.18f, .26f, .08f) : m == Mat.Obsidian ? new Color(.05f, .02f, .1f) : default;

    void Spread(int gw, int gh)
    {
        void Take(int i, int from, float k)
        {
            var c = spread[from] * k; var o = spread[i];
            if (c.r > o.r) o.r = c.r; if (c.g > o.g) o.g = c.g; if (c.b > o.b) o.b = c.b;
            spread[i] = o;
        }
        for (int pass = 0; pass < 2; pass++)
        {
            for (int y = 1; y < gh; y++) for (int x = 1; x < gw - 1; x++)
            {
                int i = y * gw + x; float k = wall[i] ? .78f : .93f, d = wall[i] ? .7f : .9f;
                Take(i, i - 1, k); Take(i, i - gw, k); Take(i, i - gw - 1, d); Take(i, i - gw + 1, d);
            }
            for (int y = gh - 2; y >= 0; y--) for (int x = gw - 2; x >= 1; x--)
            {
                int i = y * gw + x; float k = wall[i] ? .78f : .93f, d = wall[i] ? .7f : .9f;
                Take(i, i + 1, k); Take(i, i + gw, k); Take(i, i + gw + 1, d); Take(i, i + gw - 1, d);
            }
        }
    }

    // ---------- each frame ----------
    public readonly long[] Drawn = new long[3];       // timer ticks: surveying the cells, spreading glow and uploading, the rest (--perf)
    public void Paint(Vector2 centre, float halfW, float halfH, Style st, List<(Vector2 at, Color color, float range)> lamps, List<Vector4> actors, float time, float z)
    {
        int ox = C(centre.x - halfW) - 2, oy = C(centre.y - halfH) - 2;
        int w = Mathf.CeilToInt(halfW * 2 / S) + 5, h = Mathf.CeilToInt(halfH * 2 / S) + 5;
        long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
        Survey(ox - Pad, oy - Pad, w + Pad * 2, h + Pad * 2);
        long t1 = System.Diagnostics.Stopwatch.GetTimestamp();
        Data(ref cellTex, dw, dh, FilterMode.Point).SetPixels32(cellPx); cellTex.Apply(false);
        Data(ref shapeTex, dw, dh, FilterMode.Bilinear).SetPixels32(shapePx); shapeTex.Apply(false);
        Data(ref flowTex, dw, dh, FilterMode.Bilinear).SetPixels32(flowPx); flowTex.Apply(false);

        int gw = dw / G + 1, gh = dh / G + 1;
        if (spread == null || spread.Length != gw * gh) { spread = new Color[gw * gh]; wall = new bool[gw * gh]; }
        for (int y = 0; y < gh; y++) for (int x = 0; x < gw; x++)
        {
            var m = Get(dx0 + x * G + G / 2, dy0 + y * G + G / 2, 0); var kind = Info[(int)m].kind;
            wall[y * gw + x] = kind == Kind.Solid || kind == Kind.Powder;
            spread[y * gw + x] = Shine(m);
        }
        Spread(gw, gh);
        Data(ref spreadTex, gw, gh, FilterMode.Bilinear, TextureFormat.RGBAHalf).SetPixels(spread); spreadTex.Apply(false);

        long t2 = System.Diagnostics.Stopwatch.GetTimestamp();
        // the sixteen lamps that matter most to this screen
        var near = new List<(float far, Vector2 at, Color color, float range)>();
        foreach (var (at, color, range) in lamps)
        {
            float outX = Mathf.Max(0, Mathf.Abs(at.x - centre.x) - halfW), outY = Mathf.Max(0, Mathf.Abs(at.y - centre.y) - halfH);
            float far = Mathf.Sqrt(outX * outX + outY * outY);
            if (far < range) near.Add((far + (at - centre).magnitude * .01f, at, color, range));
        }
        near.Sort((a, b) => a.far.CompareTo(b.far));
        int count = Mathf.Min(near.Count, lampPos.Length);
        for (int i = 0; i < count; i++)
        {
            var l = near[i];
            lampPos[i] = new Vector4(l.at.x / S, l.at.y / S, l.range / S, 0); lampCol[i] = (Vector4)l.color;
        }
        int bodies = Mathf.Min(actors.Count, actorPos.Length);
        for (int i = 0; i < bodies; i++) actorPos[i] = new Vector4(actors[i].x / S, actors[i].y / S, actors[i].z / S, 0);

        Shader.SetGlobalTexture("_Cells", cellTex); Shader.SetGlobalTexture("_Shape", shapeTex); Shader.SetGlobalTexture("_Flow", flowTex); Shader.SetGlobalTexture("_Spread", spreadTex);
        Shader.SetGlobalVector("_Data", new Vector4(dx0, dy0, dw, dh));
        Shader.SetGlobalVector("_SpreadRect", new Vector4(dx0, dy0, gw * G, gh * G));
        Shader.SetGlobalVector("_View", new Vector4(ox, oy, w, h));
        Shader.SetGlobalVector("_Centre", centre / S);
        Shader.SetGlobalFloat("_CellSize", S); Shader.SetGlobalFloat("_Depth", z); Shader.SetGlobalFloat("_Now", time);
        Shader.SetGlobalFloat("_Surface", st.surface); Shader.SetGlobalFloat("_Deck", st.deck ? 1 : 0);
        // sent as vectors: the terrain does its sums in the colours as authored
        Shader.SetGlobalVector("_Tint", (Vector4)st.tint); Shader.SetGlobalVector("_Lines", (Vector4)st.accent); Shader.SetGlobalVector("_Ambient", (Vector4)st.ambient);
        Shader.SetGlobalVectorArray("_Lamp", lampPos); Shader.SetGlobalVectorArray("_LampCol", lampCol); Shader.SetGlobalInt("_Lamps", count);
        Shader.SetGlobalVectorArray("_Actor", actorPos); Shader.SetGlobalInt("_Actors", bodies);

        // shadows are soft anyway, so one sample a cell is plenty
        if (!lightTex || lightTex.width != w || lightTex.height != h)
        {
            if (lightTex) Object.Destroy(lightTex);
            lightTex = new RenderTexture(w, h, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear) { wrapMode = TextureWrapMode.Clamp };
        }
        Graphics.Blit(null, lightTex, lightMat);
        Shader.SetGlobalTexture("_LightTex", lightTex);

        view.transform.position = new Vector3((ox + w * .5f) * S, (oy + h * .5f) * S, z);
        view.transform.localScale = new Vector3(w * S, h * S, 1);
        Pour(z - 4);
        Drawn[0] += t1 - t0; Drawn[1] += t2 - t1; Drawn[2] += System.Diagnostics.Stopwatch.GetTimestamp() - t2;
    }

    // drops off falling liquid, and splashes where it lands
    void Pour(float z)
    {
        int count = Mathf.Min(falling.Count, Mathf.CeilToInt(Mathf.Min(falling.Count, 400) * .04f));
        for (int n = 0; n < count; n++)
        {
            int k = falling[Random.Range(0, falling.Count)], x = dx0 + k % dw, y = dy0 + k / dw;
            var m = seen[k]; var c = Info[(int)m].color; c.a = Mathf.Max(.75f, c.a);
            var e = new ParticleSystem.EmitParams
            {
                position = new Vector3((x + Random.value) * S, (y + Random.value) * S, z),
                velocity = new Vector3(Random.Range(-.25f, .25f), Random.Range(-4f, -2f), 0),
                startColor = c, startSize = Random.Range(.04f, .085f), startLifetime = Random.Range(.15f, .4f),
            };
            drops.Emit(e, 1);
            if (k >= dw * 3 && (seen[k - dw * 2] != Mat.Air || seen[k - dw * 3] != Mat.Air))
            {
                e.position = new Vector3(e.position.x, (y - 1) * S, z);
                for (int i = 0; i < 2; i++)
                {
                    e.velocity = new Vector3(Random.Range(-1.6f, 1.6f), Random.Range(1f, 3f), 0); e.startSize = Random.Range(.025f, .05f);
                    drops.Emit(e, 1);
                }
            }
        }
    }
}
