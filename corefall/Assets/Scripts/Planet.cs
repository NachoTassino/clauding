using System.Collections.Generic;
using UnityEngine;

// Every level is a planetoid: a round body in space whose gravity pulls to its core (World.radial). Sizes are metres.
//  - the ground rolls round it, flat at the landing on top; an invisible lid a few metres up keeps you near the surface
//  - its rock is laid down by depth (0 at the ground, 1 at the core): the Strata table says what is buried where
//  - hard rock (Mat.Bedrock) runs in veins along the strata: no starting tool breaks it, so a straight dig down does not pay
//  - a station's town of halls hangs under the landing; rings of caves lead round and down to the exit at the core
// Rooms are built in their own frame: down is the core's direction at the room, to the nearest quarter turn (InRoom).
public partial class Game
{
    public static float Scale = 1;                      // 1: the real planetoid (100 m radius); test builds are smaller (--scale)
    float radius;                                       // mean ground radius
    Vector2 core;                                       // the centre, in metres
    public int ceilingR;                                // the lid, in cells from the core
    public float SurfaceR => radius;
    public Vector2 Core => core;
    // how far under the ground the player is (metres), for the HUD
    public float DepthHere => inDeck || world == null || !world.radial ? 0 : Mathf.Max(0, radius - Vector2.Distance(player.pos, core));

    // ---------- the room frame ----------
    Vector2 fo; Vector2Int foC; int frot;              // origin (a cell centre, and that cell) and quarter turns; 0 outside a room
    Vector2 Fw(Vector2 l)
    {
        if (frot == 0) return l;
        var d = l - fo;
        return fo + (frot == 1 ? new Vector2(-d.y, d.x) : frot == 2 ? -d : new Vector2(d.y, -d.x));
    }
    Vector3 Fw(Vector3 l) { var p = Fw((Vector2)l); return new Vector3(p.x, p.y, l.z); }
    Vector2Int Fc(int x, int y)
    {
        if (frot == 0) return new Vector2Int(x, y);
        int a = x - foC.x, b = y - foC.y;
        return foC + (frot == 1 ? new Vector2Int(-b, a) : frot == 2 ? new Vector2Int(-a, -b) : new Vector2Int(b, -a));
    }
    // builds a room centred on c with its down turned towards the core (the same quarter turns the cell rules use)
    void InRoom(Vector2 c, System.Action build)
    {
        foC = new Vector2Int(Cell(c.x - World.S * .5f), Cell(c.y - World.S * .5f)); fo = World.Center(foC.x, foC.y, 0);
        var u = world.UpStep(foC.x, foC.y);
        frot = u.y > 0 ? 0 : u.x < 0 ? 1 : u.y < 0 ? 2 : 3;
        try { build(); } finally { frot = 0; }
    }

    // ---------- the ground ----------
    float[] ground; const int GroundBins = 2048;
    float Ground(float angle)
    {
        float t = Mathf.Repeat(angle / (2 * Mathf.PI), 1) * GroundBins; int i = (int)t % GroundBins;
        return Mathf.Lerp(ground[i], ground[(i + 1) % GroundBins], t - (int)t);
    }
    // rolling hills of up to `amp` metres (noise read round a circle, so it meets itself): the silhouette. Flat for `flat` metres
    // either side of the landing, easing into the hills over eight more
    float groundMax;
    void ShapeGround(float landing, float flat, float amp)
    {
        ground = new float[GroundBins]; float o = Rand(0, 1000), r1 = radius * .06f, r2 = radius * .6f, r3 = radius * .33f; groundMax = 0;
        for (int i = 0; i < GroundBins; i++)
        {
            float a = i * 2 * Mathf.PI / GroundBins, c = Mathf.Cos(a), s = Mathf.Sin(a);
            float h = (Mathf.PerlinNoise(o + c * r1, o + s * r1) - .5f) * amp + (Mathf.PerlinNoise(50 + c * r2, 50 + s * r2) - .5f) * .8f
                + (Mathf.PerlinNoise(150 + c * r3, 150 + s * r3) - .5f) * amp * .15f;
            float along = Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, landing * Mathf.Rad2Deg)) * Mathf.Deg2Rad * radius;
            ground[i] = radius + h * Mathf.Clamp01((along - flat) / 8);
            groundMax = Mathf.Max(groundMax, ground[i]);
        }
    }

    // depth at a point: 0 at the ground, 1 at the core (negative above the ground)
    float DepthAt(float x, float y) { float dx = x - core.x, dy = y - core.y, d = Mathf.Sqrt(dx * dx + dy * dy), g = Ground(Mathf.Atan2(dy, dx)); return 1 - d / g; }

    // the body: rock, the kind's two other rocks by noise (the low one near the ground, the second one deeper), natural caves.
    // Caves are read from noise whose lookup point is first pushed about by other noise (domain warping), so no edge is straight or
    // round; with rules.passage the caves are winding passages (a ridge of the noise) rather than blobs (Caves.cs)
    void LayRock(Mat rock, Mat second, Mat low)
    {
        var w = world; float off = Rand(0, 1000), top = groundMax + 1, warp = rules.warp;
        bool icy = mapKind == MapKind.Asteroid || mapKind == MapKind.Comet;
        float N(float u, float v, float f) => Mathf.PerlinNoise(u * f + off, v * f + off * .7f);
        for (int Y = 0; Y < w.H; Y++)
        {
            float y = Y * World.S, dy = y - core.y;
            for (int X = 0; X < w.W; X++)
            {
                float x = X * World.S, dx = x - core.x, d2 = dx * dx + dy * dy;
                if (d2 > top * top) continue;
                float d = Mathf.Sqrt(d2), g = Ground(Mathf.Atan2(dy, dx));
                if (d > g) continue;
                float f = 1 - d / g;
                float wx = x + (N(y + 13, x, .045f) - .5f) * 2 * warp, wy = y + (N(x, y + 71, .045f) - .5f) * 2 * warp;
                float n = N(wx, wy, rules.passage > 0 ? .055f : .12f) + (N(y + 40, x, .45f) - .5f) * .16f;
                float m = N(x + 77, y, .24f) + (N(y, x + 9, 1.1f) - .5f) * .1f;
                bool cave = d < g - 1.2f && f > .04f && (rules.passage > 0 ? Mathf.Abs(n - .5f) < rules.passage : n > theme.cave);
                Mat mat = cave ? Mat.Air
                    : icy && g - d < .2f + N(x * 3, 5, .9f) * .25f ? Mat.Snow                       // snow lies on an icy crust
                    : m > Mathf.Lerp(.72f, .6f, f) ? second : m < Mathf.Lerp(.42f, .24f, f) ? low : rock;
                if (mat != Mat.Air) w.Fill(X, Y, 0, X, Y, 0, mat);
            }
        }
    }

    // ---------- hard rock ----------
    // Veins that lie along the strata (noise stretched round the planetoid, thicker deeper), coming and going in patches, and
    // boulders. They start under the crust and stop short of the core chamber. Tunnels and halls are cut through them later,
    // so the way down passes where a vein is broken; the player has to find those gaps.
    void LayHardRock()
    {
        var w = world; float o = Rand(0, 1000);
        for (int Y = 0; Y < w.H; Y++)
        {
            float y = Y * World.S, dy = y - core.y;
            for (int X = 0; X < w.W; X++)
            {
                float x = X * World.S, dx = x - core.x, d2 = dx * dx + dy * dy;
                if (d2 > radius * radius * .81f || d2 < 100) continue;
                var here = w.Get(X, Y, 0);
                if (here == Mat.Air || here == Mat.Hull) continue;
                float d = Mathf.Sqrt(d2), a = Mathf.Atan2(dy, dx), f = 1 - d / Ground(a);
                if (f < .1f) continue;
                float aw = a + (Mathf.PerlinNoise(o + x * .04f, y * .04f) - .5f) * .5f, dw = d + (Mathf.PerlinNoise(y * .05f, o + x * .05f) - .5f) * 10;      // bent, so no vein is an arc
                float v = Mathf.PerlinNoise(o + aw * dw * .035f, o + dw * .16f);                // along the arc slowly, across it fast
                float patch = Mathf.PerlinNoise(o * .5f + x * .025f, y * .025f + 300);
                if (Mathf.Abs(v - .5f) < .025f + .025f * f && patch > .5f - .12f * f) w.Fill(X, Y, 0, X, Y, 0, Mat.Bedrock);
            }
        }
        int boulders = Mathf.RoundToInt(Mathf.PI * radius * radius / 1000 * 3);
        for (int i = 0; i < boulders; i++) Dig(InBand(.15f, .9f), Span(.9f, 2.4f), Mat.Bedrock, m => m != Mat.Air);
    }

    // a random point between two depths, even over the area
    Vector2 InBand(float from, float to)
    {
        float r0 = radius * (1 - to), r1 = radius * (1 - from), r = Mathf.Sqrt(Mathf.Lerp(r0 * r0, r1 * r1, (float)rng.NextDouble())), a = Span(0, 2 * Mathf.PI);
        return core + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
    }
    float BandArea(float from, float to) { float r0 = radius * (1 - to), r1 = radius * (1 - from); return Mathf.PI * (r1 * r1 - r0 * r0); }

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
        var outward = (at - core).normalized; var dir = new Vector2(outward.y, -outward.x) * (rng.Next(2) * 2 - 1);      // along the strata
        dir = (dir + outward * Span(-.5f, .5f)).normalized;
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
        float per = Mathf.PI * radius * radius / (64 * 88);
        KindDeposits((m, n, a, b) => { for (int i = 0, k = Mathf.RoundToInt(n * per); i < k; i++) Dig(InBand(.05f, .95f), Span(a, b), m, Diggable); });
    }

    // ---------- rings of caves ----------
    // From `outer` in to `inner` (radii), `spacing` apart; cells about 17 m apart round each ring. Cells near the top are upright
    // (a built set piece may stand there). town: cells under a station's town, which stay rock.
    List<List<int>> Rings(Layout L, float outer, float inner, float spacing, System.Func<Vector2, bool> town)
    {
        var rings = new List<List<int>>();
        for (float r = outer; r > inner; r -= spacing)
        {
            int n = Mathf.Max(3, Mathf.RoundToInt(2 * Mathf.PI * r / 17)); float a0 = Span(0, 2 * Mathf.PI);
            var ring = new List<int>();
            for (int i = 0; i < n; i++)
            {
                float a = a0 + (i + Span(-.2f, .2f)) * 2 * Mathf.PI / n, rr = r + Span(-2, 2);
                var p = core + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rr;
                int id = L.Add(p, false, Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 90)) < 35);
                if (town(p)) L.use[id] = CellUse.Town;
                ring.Add(id);
            }
            for (int i = 0; i < n; i++) { L.left[ring[i]] = ring[(i + n - 1) % n]; L.right[ring[i]] = ring[(i + 1) % n]; }
            rings.Add(ring);
        }
        int Nearest(List<int> among, Vector2 p) { int best = -1; float bd = float.MaxValue; foreach (int c in among) { float d = (L.at[c] - p).sqrMagnitude; if (d < bd) { bd = d; best = c; } } return best; }
        for (int k = 0; k + 1 < rings.Count; k++)
        {
            foreach (int c in rings[k]) L.down[c] = Nearest(rings[k + 1], L.at[c]);
            foreach (int c in rings[k + 1]) L.up[c] = Nearest(rings[k], L.at[c]);
        }
        return rings;
    }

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

    // ---------- the hollow kind ----------
    // one huge open cave round the core inside a thick shell (its rooms are islands in it)
    void Cavity()
    {
        float r = radius * Span(.4f, .62f), o = Rand(0, 1000);
        var cc = core + new Vector2(Span(-.1f, .1f), Span(-.1f, .1f)) * radius;                  // off-centre, so no two hollows are the same
        int x0 = Cell(cc.x - r - 3), x1 = Cell(cc.x + r + 3), y0 = Cell(cc.y - r - 3), y1 = Cell(cc.y + r + 3);
        for (int X = x0; X <= x1; X++)
            for (int Y = y0; Y <= y1; Y++)
            {
                float u = (X * World.S - cc.x) / r, v = (Y * World.S - cc.y) / r, wob = (Mathf.PerlinNoise(X * .03f + o, Y * .03f + o) - .5f) * .9f;
                if (u * u + v * v < 1 + wob && world.Get(X, Y, 0) != Mat.Hull) world.Fill(X, Y, 0, X, Y, 0, Mat.Air);
            }
        reserved.Add(new Rect(cc.x - r, cc.y - r, r * 2, r * 2));
    }

    // feet position on the first ground below a point (towards the core), or above it if the point is buried
    Vector3 FloorNear(Vector2 at)
    {
        var down = world.Down(at / World.S) * World.S; var p = at;
        bool Ground(Vector2 q) { int x = World.C(q.x), y = World.C(q.y); return world.Blocks(x, y, 0) || World.Info[(int)world.Get(x, y, 0)].kind == Kind.Liquid; }
        bool Stuck(Vector2 q) { for (int i = 0; i < 16; i++) { var h = q - down * i; if (world.Blocks(World.C(h.x), World.C(h.y), 0)) return true; } return false; }
        for (int k = 0; k < 600 && !Ground(p + down); k++) p += down;
        for (int k = 0; k < 600 && Stuck(p); k++) p -= down;
        return P(p.x, p.y) - (Vector3)down * .3f;
    }
}
