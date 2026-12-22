using System.Collections.Generic;
using UnityEngine;

// Every level is a strip of a planetoid rolled into a cylinder: gravity is straight down, the two sides are one (the world's x wraps),
// the ground is on top and the goal line (the portal) runs along the bottom. Sizes are metres.
//  - walk off one side and you come in from the other; whatever is far from the player is moved to its near image (Game.Localize)
//  - its rock is laid down by depth (0 at the ground, 1 at the goal line): the Strata table says what is buried where
//  - hard rock (Mat.Bedrock) runs in veins along the strata, only deep, near the goal line: no starting tool breaks it, so a dig
//    straight down does not pay
//  - a station's town of halls hangs under the landing; rows of caves lead sideways and down to the goal line
// All noise along x is periodic (PN), so no seam shows where the two sides meet.
public partial class Game
{
    public static float Scale = 1;                      // 1: the real strip (100 m of rock, 630 m round); test builds are smaller (--scale)
    float depthM;                                       // from the mean ground down to the goal line
    float width;                                        // the circumference: the world's width
    public float ceilingY;                              // the lid, a few metres above the highest hill (nothing leaves into space)
    const float GoalH = 4;                              // the goal strip along the bottom is this tall; below its top edge the layer is done
    public float Depth => depthM;
    // how far under the ground the player is (metres), for the HUD
    public float DepthHere => inDeck || world == null || !world.wrap ? 0 : Mathf.Max(0, depthM - player.pos.y);

    // ---------- the cylinder ----------
    float WrapX(float x) => Mathf.Repeat(x, width);
    // `to` moved by whole laps to the image nearest `from`
    Vector2 Near(Vector2 from, Vector2 to) => new Vector2(to.x + Mathf.Round((from.x - to.x) / width) * width, to.y);
    float Lap(float d) => d - width * Mathf.Round(d / width);                    // a distance along x, the short way round
    // a cell of the world for a cell asked for (x may lie outside the first lap)
    Vector2Int Wc(int x, int y) => new Vector2Int(world.Wx(x), y);

    // Perlin noise that repeats every `width` metres along x: the last stretch before the seam is cross-faded into the noise on the
    // other side, so the two edges meet. fx, fy: noise units per metre; o: the offsets.
    float PN(float x, float y, float fx, float fy, float ox, float oy)
    {
        float P = width * fx, u = Mathf.Repeat(x * fx, P), band = Mathf.Min(P * .12f, 40f), e = P - band, v = y * fy + oy;
        float a = Mathf.PerlinNoise(ox + P + u, v);
        if (u < e) return a;
        float t = (u - e) / band; t = t * t * (3 - 2 * t);
        return Mathf.Lerp(a, Mathf.PerlinNoise(ox + u, v), t);
    }

    // ---------- the ground ----------
    float[] ground; const int GroundBins = 2048;
    float Ground(float x)
    {
        float t = Mathf.Repeat(x / width, 1) * GroundBins; int i = (int)t % GroundBins;
        return Mathf.Lerp(ground[i], ground[(i + 1) % GroundBins], t - (int)t);
    }
    // rolling hills of up to `amp` metres (noise read round a circle, so it meets itself): the silhouette. Flat for `flat` metres
    // either side of the landing, easing into the hills over eight more
    float groundMax;
    void ShapeGround(float landing, float flat, float amp)
    {
        ground = new float[GroundBins]; float o = Rand(0, 1000), r1 = depthM * .06f, r2 = depthM * .6f, r3 = depthM * .33f; groundMax = 0;
        for (int i = 0; i < GroundBins; i++)
        {
            float a = i * 2 * Mathf.PI / GroundBins, c = Mathf.Cos(a), s = Mathf.Sin(a);
            float h = (Mathf.PerlinNoise(o + c * r1, o + s * r1) - .5f) * amp + (Mathf.PerlinNoise(50 + c * r2, 50 + s * r2) - .5f) * .8f
                + (Mathf.PerlinNoise(150 + c * r3, 150 + s * r3) - .5f) * amp * .15f;
            float along = Mathf.Abs(Lap(i * width / GroundBins - landing));
            ground[i] = depthM + h * Mathf.Clamp01((along - flat) / 8);
            groundMax = Mathf.Max(groundMax, ground[i]);
        }
    }

    // the body: rock, the kind's two other rocks by noise (the low one near the ground, the second one deeper), natural caves.
    // Caves are read from noise whose lookup point is first pushed about by other noise (domain warping), so no edge is straight or
    // round; with rules.passage the caves are winding passages (a ridge of the noise) rather than blobs (Caves.cs)
    void LayRock(Mat rock, Mat second, Mat low)
    {
        var w = world; float off = Rand(0, 1000), warp = rules.warp;
        bool icy = mapKind == MapKind.Asteroid || mapKind == MapKind.Comet;
        float N(float u, float v, float f) => PN(u, v, f, f, off, off * .7f);
        int rows = Mathf.Min(w.H, Cell(groundMax + 1));
        EachRow(0, rows, Y =>                                             // rows are independent: each writes only its own cells
        {
            float y = Y * World.S;
            for (int X = 0; X < w.W; X++)
            {
                float x = X * World.S, g = Ground(x);
                if (y > g) continue;
                float f = 1 - y / g;
                float wx = x + (N(x, y + 13, .045f) - .5f) * 2 * warp, wy = y + (N(x, y + 71, .045f) - .5f) * 2 * warp;
                float n = N(wx, wy, rules.passage > 0 ? .055f : .12f) + (N(x, y + 40, .45f) - .5f) * .16f;
                float m = N(x + 77, y, .24f) + (N(x, y + 9, 1.1f) - .5f) * .1f;
                bool cave = y < g - 1.2f && f > .04f && (rules.passage > 0 ? Mathf.Abs(n - .5f) < rules.passage : n > theme.cave);
                Mat mat = cave ? Mat.Air
                    : icy && g - y < .2f + N(x * 3, 5, .9f) * .25f ? Mat.Snow                       // snow lies on an icy crust
                    : m > Mathf.Lerp(.72f, .6f, f) ? second : m < Mathf.Lerp(.42f, .24f, f) ? low : rock;
                if (mat != Mat.Air) w.Fill(X, Y, 0, X, Y, 0, mat);
            }
        });
    }

    // on all cores, except in the browser, which has only one thread and would never finish a parallel loop
    static void EachRow(int from, int to, System.Action<int> row)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        for (int y = from; y < to; y++) row(y);
#else
        System.Threading.Tasks.Parallel.For(from, to, row);
#endif
    }

    // ---------- hard rock ----------
    // Veins that lie along the strata (noise stretched along the ground, thicker deeper), coming and going in patches, and boulders.
    // They lie only deep (rules.hardReach: how far up from the goal line, as a share of the depth) and start above the goal strip.
    // Tunnels and halls are cut through them later, so the way down passes where a vein is broken; the player has to find those gaps.
    void LayHardRock()
    {
        var w = world; float o = Rand(0, 1000), reach = depthM * rules.hardReach;
        int rows = Mathf.Min(w.H, Cell(reach + 1));
        EachRow(Cell(GoalH + 1), rows, Y =>
        {
            float y = Y * World.S;
            for (int X = 0; X < w.W; X++)
            {
                float x = X * World.S;
                var here = w.Get(X, Y, 0);
                if (here == Mat.Air || here == Mat.Hull) continue;
                float f = 1 - y / Ground(x);
                if (f < .1f) continue;
                float xw = x + (PN(x, y, .04f, .04f, o, 0) - .5f) * 40, yw = y + (PN(x, y, .05f, .05f, 0, o) - .5f) * 10;      // bent, so no vein is straight
                float v = PN(xw, yw, .035f, .16f, o, o);                // along the strata slowly, across them fast
                float patch = PN(x, y, .025f, .025f, o * .5f, 300);
                if (Mathf.Abs(v - .5f) < (.025f + .025f * f) * rules.hardAmount && patch > .5f - .12f * f) w.Fill(X, Y, 0, X, Y, 0, Mat.Bedrock);
            }
        });
        float band = (.9f - rules.hardFrom) / .75f;
        int boulders = Mathf.RoundToInt(width * depthM / 1000 * 3 * rules.hardAmount * band);
        for (int i = 0; i < boulders; i++) Dig(InBand(rules.hardFrom, .9f), Span(.9f, 2.4f), Mat.Bedrock, m => m != Mat.Air);
    }

    // a random point between two depths, even over the area
    Vector2 InBand(float from, float to) => new Vector2(Span(0, width), Span(depthM * (1 - to), depthM * (1 - from)));
    float BandArea(float from, float to) => width * depthM * (to - from);

    // ---------- what is buried where ----------
    // Each row puts pockets of a material between two depths (0 the ground, 1 the core): `per` of them for every 1000 m² of that band,
    // and `perLayer` more for each layer down (hazards grow with depth). A vein is a string of pockets along the strata.
    // A slot is the kind's own material (its liquids and gases); Fixed uses `mat`.
    enum Source { Fixed, Liquid, Liquid2, Gas, Gas2 }
    struct Stratum { public Mat mat; public Source source; public float from, to, per, perLayer, min, max; public bool vein; }
    static Stratum Row(Mat m, float from, float to, float per, float min, float max, bool vein = false, float perLayer = 0, Source source = Source.Fixed) =>
        new Stratum { mat = m, source = source, from = from, to = to, per = per, perLayer = perLayer, min = min, max = max, vein = vein };

    static readonly Stratum[] Strata = {
        Row(Mat.Ice,        0,   .3f,  3,   .4f, .9f, vein: true),            // the crust: ice and loose regolith, frozen gas
        Row(Mat.Regolith,   0,   .25f, 4,   .6f, 1.4f),
        Row(Mat.DryIce,     0,   .35f, 2.5f, .35f, 1f),
        Row(Mat.MethaneIce, 0,   .35f, 2.5f, .35f, 1f),
        Row(Mat.Sand,       .05f, .5f, 6,   .6f, 1.6f),
        Row(Mat.Air,        .1f, .65f, 4,   .8f, 2.4f, source: Source.Liquid),    // the kind's liquids: the first higher up, the second deeper
        Row(Mat.Air,        .35f, .9f, 3,   .8f, 2.2f, source: Source.Liquid2),
        Row(Mat.Air,        .1f, .6f,  2.5f, .5f, 1.3f, source: Source.Gas),
        Row(Mat.Air,        .4f, .9f,  1.5f, .5f, 1.3f, source: Source.Gas2),
        Row(Mat.Ore,        .15f, .95f, 7,  .25f, .6f, vein: true),           // the mantle: ore runs in veins
        Row(Mat.Thermite,   .3f, .9f,  .5f, .5f, 1.1f, perLayer: .35f),
        Row(Mat.Lift,       .4f, .8f,  .6f, .5f, 1f),
        Row(Mat.Crystal,    .55f, 1,   2,   .2f, .5f, vein: true),            // the deep: crystal, radioactive ore, basalt and slag near the core
        Row(Mat.RadOre,     .6f, 1,    .4f, .3f, .6f, vein: true, perLayer: .4f),
        Row(Mat.Basalt,     .75f, 1,   3,   1f, 2.5f),
        Row(Mat.Lava,       .82f, .97f, 2.5f, 1f, 2.2f),
    };

    Mat SlotMat(Stratum s) => s.source == Source.Liquid ? theme.liquid : s.source == Source.Liquid2 ? theme.liquid2 : s.source == Source.Gas ? theme.gas : s.source == Source.Gas2 ? theme.gas2 : s.mat;
    static bool Diggable(Mat m) => m != Mat.Air && m != Mat.Bedrock && m != Mat.Hull;

    void Bury(Mat m, Vector2 at, float size, bool vein)
    {
        if (!vein)                                                  // a lump of three overlapping balls, so no pocket is a perfect circle
        {
            Dig(at, size * .8f, m, Diggable);
            for (int k = 0; k < 2; k++) Dig(at + Random.insideUnitCircle.normalized * size * .6f, size * Span(.5f, .75f), m, Diggable);
            return;
        }
        var dir = new Vector2(rng.Next(2) * 2 - 1, Span(-.5f, .5f)).normalized;      // along the strata
        for (int k = Rand(3, 7); k > 0; k--) { Dig(at, size * Span(.6f, 1f), m, Diggable); at += dir * size * 1.4f + Random.insideUnitCircle * size * .5f; }
    }

    void LayStrata()
    {
        foreach (var s in rules.strata ?? Strata)
        {
            int n = Mathf.RoundToInt(BandArea(s.from, s.to) / 1000 * (s.per + s.perLayer * depth));
            var m = SlotMat(s);
            for (int i = 0; i < n; i++) Bury(m, InBand(s.from, s.to), Span(s.min, s.max), s.vein);
        }
        for (int i = 0; i < rules.radOre; i++) Bury(Mat.RadOre, InBand(.6f, .95f), Span(.3f, .5f), false);      // a special find
        // each kind's own deposits (the counts were written for a 64 x 88 m map: scaled to this body's area)
        float per = width * depthM / (64 * 88);
        KindDeposits((m, n, a, b) => { for (int i = 0, k = Mathf.RoundToInt(n * per); i < k; i++) Dig(InBand(.05f, .95f), Span(a, b), m, Diggable); });
    }

    // ---------- rows of caves ----------
    // From `top` down to `bottom` (heights), `spacing` apart; cells about 17 m apart along each row, which closes on itself round the
    // cylinder. town: cells under a station's town, which stay rock.
    List<List<int>> Rows(Layout L, float top, float bottom, float spacing, System.Func<Vector2, bool> town)
    {
        var rows = new List<List<int>>();
        for (float y = top; y > bottom; y -= spacing)
        {
            int n = Mathf.Max(3, Mathf.RoundToInt(width / 17)); float a0 = Span(0, width);
            var row = new List<int>();
            for (int i = 0; i < n; i++)
            {
                var p = new Vector2(WrapX(a0 + (i + Span(-.2f, .2f)) * width / n), y + Span(-2, 2));
                int id = L.Add(p, false, true);
                if (town(p)) L.use[id] = CellUse.Town;
                row.Add(id);
            }
            for (int i = 0; i < n; i++) { L.left[row[i]] = row[(i + n - 1) % n]; L.right[row[i]] = row[(i + 1) % n]; }
            rows.Add(row);
        }
        int Nearest(List<int> among, Vector2 p) { int best = -1; float bd = float.MaxValue; foreach (int c in among) { float d = Gap(L.at[c], p); if (d < bd) { bd = d; best = c; } } return best; }
        for (int k = 0; k + 1 < rows.Count; k++)
        {
            foreach (int c in rows[k]) L.down[c] = Nearest(rows[k + 1], L.at[c]);
            foreach (int c in rows[k + 1]) L.up[c] = Nearest(rows[k], L.at[c]);
        }
        return rows;
    }
    // squared distance the short way round the cylinder
    float Gap(Vector2 a, Vector2 b) { float dx = Lap(a.x - b.x), dy = a.y - b.y; return dx * dx + dy * dy; }

    // ---------- a station's gate ----------
    // on the surface over the town: a hall you land beside (or arrive in), open to the surface at both ends, with a shaft down to
    // the first hall. Returns where the player stands.
    Vector2 BuildGate(Vector2 at, Vector2 firstHall)
    {
        float g = at.y;
        Block(at.x - 9, g - 1.2f, at.x + 9, g + 4.4f, Mat.Metal);
        Block(at.x - 8.4f, g - .6f, at.x + 8.4f, g + 3.8f, Mat.Air);
        Block(at.x - 9, g - .6f, at.x - 8.4f, g + 2.4f, Mat.Air); Block(at.x + 8.4f, g - .6f, at.x + 9, g + 2.4f, Mat.Air);
        Block(at.x - 3, g + 3.8f, at.x + 3, g + 4.1f, Mat.Glass);                       // a skylight
        float sx = Mathf.Clamp(firstHall.x, at.x - 6, at.x + 6);
        Corridor(sx - 1.6f, firstHall.y - 1.6f, sx + 1.6f, g - .6f);
        Corridor(Mathf.Min(sx, firstHall.x) - 1.6f, firstHall.y - 1.6f, Mathf.Max(sx, firstHall.x) + 1.6f, firstHall.y + 1.6f);
        reserved.Add(new Rect(at.x - 10, g - 2, 20, 7));
        AddLight(P(at.x - 5, g + 2.6f), Lamp(0), 9); AddLight(P(at.x + 5, g + 2.6f), Lamp(1), 9);
        return new Vector2(sx > at.x ? at.x - 4 : at.x + 4, g - .6f);
    }


    // feet position on the first ground below a point, or above it if the point is buried
    Vector3 FloorNear(Vector2 at)
    {
        var down = Vector2.down * World.S; var p = at;
        bool Ground(Vector2 q) { int x = World.C(q.x), y = World.C(q.y); return world.Blocks(x, y, 0) || World.Info[(int)world.Get(x, y, 0)].kind == Kind.Liquid; }
        bool Stuck(Vector2 q) { for (int i = 0; i < 16; i++) { var h = q - down * i; if (world.Blocks(World.C(h.x), World.C(h.y), 0)) return true; } return false; }
        for (int k = 0; k < 600 && !Ground(p + down); k++) p += down;
        for (int k = 0; k < 600 && Stuck(p); k++) p -= down;
        return P(p.x, p.y) - (Vector3)down * .3f;
    }
}
