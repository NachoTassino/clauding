using System.Collections.Generic;
using UnityEngine;

// Every level is a strip of a planetoid rolled into a cylinder: gravity is straight down, the two sides are one (the world's x wraps),
// the ground is on top and the goal line (the portal) runs along the bottom. Sizes are metres.
//  - walk off one side and you come in from the other; whatever is far from the player is moved to its near image (Game.Localize)
//  - what lies in its rock is its kind's palette, by depth (0 at the ground, 1 at the goal line): see Palette()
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

    // the body: one host rock and its natural caves (what else lies in it: LayStrata, after everything is carved).
    // Caves are read from noise whose lookup point is first pushed about by other noise (domain warping), so no edge is straight or
    // round; with rules.passage the caves are winding passages (a ridge of the noise) rather than blobs (Caves.cs)
    void LayRock(Mat rock)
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
                bool cave = y < g - 1.2f && f > .04f && (rules.passage > 0 ? Mathf.Abs(n - .5f) < rules.passage : n > theme.cave);
                Mat mat = cave ? Mat.Air
                    : icy && g - y < .2f + N(x * 3, 5, .9f) * .25f ? Mat.Snow                       // snow lies on an icy crust
                    : rock;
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

    // ---------- what is buried where ----------
    // As in Noita nothing is sprinkled: a map is one host rock, plus the few materials of its palette, each lying one way:
    //  Skin   patches of the rock's face, along the cave walls (`max` metres deep)
    //  Mass   big bodies of another rock
    //  Vein   strings of blobs along the strata
    //  Pocket sealed in the rock: only where the whole blob and a rim round it are rock (powders, gases, slag)
    //  Pool   a bowl sunk into a floor, only where rock closes it below and to the sides: liquids rest where they are put
    // One chance for each `every` x `every` metres between two depths (0 ground, 1 goal line), so finds are spaced, not clumped
    // or bare. `min`, `max`: the radius in metres. A new material is one row.
    enum Lie { Skin, Mass, Vein, Pocket, Pool }
    struct Stratum { public Mat mat; public Lie lie; public float from, to, every, chance, min, max; }
    static Stratum Row(Mat m, Lie lie, float from, float to, float every, float chance, float min, float max) =>
        new Stratum { mat = m, lie = lie, from = from, to = to, every = every, chance = chance, min = min, max = max };

    // the palette of a kind that has none of its own: its theme's rocks, liquids and gases, and what every body holds
    IEnumerable<Stratum> Palette()
    {
        if (rules.strata != null) { foreach (var s in rules.strata) yield return s; yield break; }
        float hazard = 1 + .15f * depth;                                  // hazards grow with depth
        yield return Row(theme.low,     Lie.Skin,   0,     1,    9,  .4f,        0,    .6f);
        yield return Row(theme.second,  Lie.Mass,   .35f,  1,    24, .5f,        2.5f, 6);
        yield return Row(theme.liquid,  Lie.Pool,   .05f,  .65f, 15, .7f,        1.2f, 2.6f);
        yield return Row(theme.liquid2, Lie.Pool,   .4f,   .95f, 17, .6f,        1.2f, 2.4f);
        yield return Row(theme.gas,     Lie.Pocket, .1f,   .6f,  20, .5f,        .8f,  1.6f);
        yield return Row(theme.gas2,    Lie.Pocket, .45f,  .9f,  24, .5f,        .8f,  1.6f);
        yield return Row(Mat.Ore,       Lie.Vein,   .15f,  .95f, 13, .7f,        .25f, .55f);
        yield return Row(Mat.Crystal,   Lie.Vein,   .55f,  1,    17, .5f,        .2f,  .45f);
        yield return Row(Mat.RadOre,    Lie.Vein,   .6f,   1,    30, .3f * hazard, .3f, .55f);
        yield return Row(Mat.Lava,      Lie.Pocket, .82f,  .97f, 14, .5f * hazard, 1,   2);
        switch (mapKind)
        {
            case MapKind.Derelict: yield return Row(Mat.Scrap, Lie.Pocket, .05f, .95f, 16, .7f, .5f, 1.2f); yield return Row(Mat.Sulfur, Lie.Pocket, .2f, .9f, 26, .6f, .5f, 1); break;
            case MapKind.Mine:     yield return Row(Mat.Ore, Lie.Vein, .05f, .95f, 9, .6f, .4f, 1); yield return Row(Mat.Thermite, Lie.Pocket, .3f, .9f, 24, .3f * hazard, .5f, 1); break;
            case MapKind.Brittle:  yield return Row(Mat.Amber, Lie.Vein, .2f, .95f, 22, .5f, .3f, .7f); yield return Row(Mat.Sand, Lie.Pocket, .05f, .5f, 17, .6f, .6f, 1.4f); break;
            case MapKind.Reactor:  yield return Row(Mat.Ash, Lie.Skin, .3f, 1, 12, .3f, 0, .5f); yield return Row(Mat.Scrap, Lie.Pocket, .1f, .9f, 22, .6f, .5f, 1.2f); break;
            case MapKind.Wreck:    yield return Row(Mat.Scrap, Lie.Pocket, .05f, .95f, 16, .7f, .5f, 1.2f); yield return Row(Mat.Sulfur, Lie.Pocket, .2f, .9f, 28, .6f, .4f, 1); break;
            case MapKind.Comet:    yield return Row(Mat.Snow, Lie.Skin, 0, .5f, 8, .5f, 0, .8f); yield return Row(Mat.DryIce, Lie.Mass, .1f, .8f, 22, .5f, 1, 2.6f); yield return Row(Mat.MethaneIce, Lie.Mass, .3f, .9f, 24, .5f, 1, 2.6f); break;
            case MapKind.Biodome:  yield return Row(Mat.Moss, Lie.Skin, 0, 1, 7, .6f, 0, .4f); yield return Row(Mat.Amber, Lie.Vein, .1f, .9f, 18, .6f, .3f, .7f); yield return Row(Mat.Spores, Lie.Pocket, .2f, .9f, 20, .5f, .6f, 1.4f); break;
            case MapKind.Geode:    yield return Row(Mat.Crystal, Lie.Vein, .05f, 1, 10, .7f, .3f, .8f); yield return Row(Mat.Amber, Lie.Mass, .2f, .9f, 22, .4f, .8f, 1.6f); break;
            case MapKind.Foundry:  yield return Row(Mat.Ash, Lie.Skin, 0, 1, 10, .4f, 0, .7f); yield return Row(Mat.Sulfur, Lie.Pocket, .2f, .9f, 24, .5f, .4f, 1); break;
        }
    }

    bool HostRock(Mat m) => m == palRock || m == theme.second || m == theme.low;

    void LayStrata(Vector2 spawn)
    {
        foreach (var s in Palette())
        {
            if (s.lie == Lie.Skin) { Skin(s); continue; }
            int across = Mathf.Max(1, Mathf.RoundToInt(width / s.every));       // a whole number round the cylinder
            float sx = width / across, sy = s.every * (s.lie == Lie.Pool ? .6f : 1);
            for (float y = depthM * (1 - s.to); y < depthM * (1 - s.from); y += sy)
                for (int i = 0; i < across; i++)
                {
                    if (rng.NextDouble() >= s.chance) continue;
                    float r = Span(s.min, s.max);
                    Vector2 Spot() => new Vector2((i + Span(.1f, .9f)) * sx, y + Span(.1f, .9f) * sy);
                    var at = Spot();
                    if (s.lie == Lie.Pool)                                      // a pool needs a floor to sit in: a few goes
                        for (int tries = 0; tries < 12; tries++, at = Spot())
                        { if ((Mathf.Abs(Lap(at.x - spawn.x)) > 12 || at.y < spawn.y - 12) && Pool(s.mat, at, r)) break; }
                    else if (s.lie == Lie.Pocket) { if (Sealed(at, r + .5f)) Blob(s.mat, at, r, r * .8f); }
                    else if (s.lie == Lie.Mass) Blob(s.mat, at, r * 1.3f, r * .8f);
                    else
                    {
                        var along = new Vector2(rng.Next(2) * 2 - 1, Span(-.4f, .4f)).normalized;
                        for (int k = Rand(2, 6); k > 0; k--, at += along * r * 2) Blob(s.mat, at, r * 1.5f, r);
                    }
                }
        }
    }

    // an uneven ellipse of m in place of host rock
    void Blob(Mat m, Vector2 at, float rx, float ry)
    {
        int cx = Cell(at.x), cy = Cell(at.y), ax = Mathf.Max(1, Cell(rx)), ay = Mathf.Max(1, Cell(ry));
        for (int x = -ax - ax / 3; x <= ax + ax / 3; x++) for (int y = -ay - ay / 3; y <= ay + ay / 3; y++)
        {
            float u = (float)x / ax, v = (float)y / ay, edge = .65f + .7f * Mathf.PerlinNoise(at.x + x * .11f, at.y + y * .11f);
            if (u * u + v * v <= edge * edge && HostRock(world.Get(cx + x, cy + y, 0))) world.Set(cx + x, cy + y, 0, m);
        }
    }

    bool Sealed(Vector2 at, float r)
    {
        int cx = Cell(at.x), cy = Cell(at.y), n = Cell(r * 1.35f);
        for (int x = -n; x <= n; x += 2) for (int y = -n; y <= n; y += 2) if (x * x + y * y <= n * n && !HostRock(world.Get(cx + x, cy + y, 0))) return false;
        return true;
    }

    // a bowl of liquid sunk into the floor under a point in the open: its surface level with the lowest of the floor across it
    bool Pool(Mat m, Vector2 at, float half)
    {
        int cx = Cell(at.x), top = Cell(at.y), w = Cell(half), deep = Cell(half * .55f), lip = Cell(.3f);
        if (world.Get(cx, top, 0) != Mat.Air) return false;
        int FloorAt(int x) { int y = top; while (y > 1 && top - y < 150 && world.Get(x, y, 0) == Mat.Air) y--; return y; }
        int first = FloorAt(cx), level = first;
        for (int x = cx - w - lip; x <= cx + w + lip; x++) level = Mathf.Min(level, FloorAt(x));
        if (first - level > Cell(.8f) || level - deep - lip < 1) return false;
        for (int x = cx - w - lip; x <= cx + w + lip; x++) for (int y = level - deep - lip; y <= level; y++)
            if (!HostRock(world.Get(x, y, 0))) return false;                  // it would leak
        for (int x = -w; x <= w; x++)
        {
            float u = (float)x / w; int d = Mathf.RoundToInt(deep * Mathf.Sqrt(1 - u * u));
            for (int y = level - d; y <= level; y++) world.Set(cx + x, y, 0, m);
            for (int y = level + 1; y <= first && HostRock(world.Get(cx + x, y, 0)); y++) world.Set(cx + x, y, 0, Mat.Air);
        }
        return true;
    }

    void Skin(Stratum s)
    {
        const int step = 4;
        var d = world.Distance(step, m => m == Mat.Air, out int gw, out int gh);
        float o = Rand(0, 1000), least = Mathf.Lerp(.7f, .3f, s.chance), f = 1 / s.every;
        int y0 = Mathf.Max(0, Cell(depthM * (1 - s.to))), y1 = Mathf.Min(gh * step, Cell(depthM * (1 - s.from)));
        EachRow(y0, y1, Y =>
        {
            for (int X = 0; X < gw * step; X++)
            {
                float near = d[Y / step * gw + X / step];
                if (near > s.max || world.Get(X, Y, 0) != palRock) continue;
                if (PN(X * World.S, Y * World.S, f, f, o, o) > least) world.Fill(X, Y, 0, X, Y, 0, s.mat);
            }
        });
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
