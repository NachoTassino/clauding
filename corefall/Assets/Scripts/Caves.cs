using System.Collections.Generic;
using UnityEngine;

// The cave-making toolkit. REFERENCE for every kind of map: pick what the kind's identity needs.
//  - Domain warping (LayRock in Planet.cs): noise is read at a point first pushed about by other noise, so no edge is straight or round.
//  - Ridged passages (LayRock): the caves are a thin band round the noise's middle value, so they wind like corridors instead of
//    forming blobs (Rules.passage is the band's half width; 0 keeps blobs).
//  - Worms (Worm): a walker steered to a goal by noise, its radius breathing: tunnels with no ruler-straight run and no fixed width.
//  - Chambers (Chamber): a worm along a room plus short side branches: low, wide, uneven rooms.
//  - Cellular smoothing and weathering (SmoothWalls): one pass of "a rock cell with almost no rock around it goes, an air cell hemmed
//    in by rock fills" takes off nubs and holes; a few noise-driven erode/fill passes make the walls lumpy at a few cells' scale.
public partial class Game
{
    // a tunnel from a to b: steered towards b with noise (wander turns it), radius between r0 and r1 (metres)
    void Worm(Vector2 a, Vector2 b, float r0, float r1, float wander = .8f, Mat m = Mat.Air)
    {
        b = Near(a, b);
        float seed = Rand(0, 1000), step = .3f;
        var p = a; var dir = (b - a).normalized;
        int guard = Mathf.CeilToInt(Vector2.Distance(a, b) / step * 3) + 30;
        for (int k = 0; k < guard; k++)
        {
            var to = b - p; float d = to.magnitude;
            if (d < 1f) break;
            float turn = (Mathf.PerlinNoise(seed + k * .06f, 3.1f) - .5f) * 2 * wander;
            var want = Vector2.Lerp(dir, to / d, .2f).normalized;
            dir = (Quaternion.Euler(0, 0, turn * 25f) * (Vector3)want);
            p += dir * step;
            Dig(p, Mathf.Lerp(r0, r1, Mathf.PerlinNoise(seed + 9.7f, k * .1f)), m);
        }
        for (float t = 0; t <= 1; t += .1f) Dig(Vector2.Lerp(p, b, t), r0, m);      // the last stretch, in case the wander ran out first
    }

    // a low, wide, uneven room round c, `half` metres either side: a wandering worm along it and one or two short branches
    void Chamber(Vector2 c, float half)
    {
        float h = rules.tunnel;
        Worm(c + Vector2.left * half, c + Vector2.right * half, h * .85f, h * 1.25f, 1f);
        for (int k = Rand(1, 3); k > 0; k--)
        {
            var from = c + new Vector2(Span(-half, half) * .7f, 0);
            Worm(from, from + new Vector2(Span(-2.5f, 2.5f), Span(-2.2f, 2.2f)), h * .6f, h, 1f);
        }
    }

    public const float Headroom = 1.75f * 1.7f;          // every way through is this wide: 1.75 times the player's height

    // Finds the middle line of every passage narrower than Headroom (where the room stops growing across it) and digs it out to size.
    // Gaps the player could not squeeze into are left as cracks; plating and glass are never dug.
    void Widen()
    {
        const int step = 4;
        var d = world.Clearance(step, out int gw, out int gh);
        float cell = step * World.S, half = Headroom / 2;
        int top = Mathf.Min(gh - 1, Mathf.RoundToInt((groundMax - 2) / cell));
        var narrow = new List<Vector2>();
        for (int y = 1; y < top; y++) for (int x = 0; x < gw; x++)
        {
            float c = d[y * gw + x];
            if (c < .65f || c >= half || (y + .5f) * cell > Ground((x + .5f) * cell) - 2) continue;
            bool Crest(int dx, int dy) { float a = d[(y + dy) * gw + (x + dx + gw) % gw], b = d[(y - dy) * gw + (x - dx + gw) % gw]; return c >= a && c >= b && (c > a || c > b); }
            if (Crest(1, 0) || Crest(0, 1) || Crest(1, 1) || Crest(1, -1)) narrow.Add(new Vector2((x + .5f) * cell, (y + .5f) * cell));
        }
        foreach (var at in narrow) Dig(at, half + .1f + .35f * Mathf.PerlinNoise(at.x * .3f, at.y * .3f),      // uneven, not a string of beads
             Mat.Air, m => World.Info[(int)m].kind == Kind.Solid && m != Mat.Metal && m != Mat.Glass);
    }

    // Guarantees one way Headroom wide from the landing to the goal line, whatever got put in it: the route that needs the least
    // digging is found (open places cost 1 a block, tight ones 6, rock 20) and its tight places are dug out.
    void ClearWay(Vector2 from)
    {
        const int step = 4;
        var d = world.Clearance(step, out int gw, out int gh);
        var plated = world.Distance(step, m => m == Mat.Hull, out _, out _);      // hull is never dug: the way keeps clear of it
        float cell = step * World.S, half = Headroom / 2;
        int start = Mathf.Clamp(Mathf.RoundToInt((from.y + 1.5f) / cell), 0, gh - 1) * gw + world.Wx(World.C(from.x)) / step % gw;
        var cost = new int[gw * gh]; var came = new int[gw * gh];
        for (int i = 0; i < cost.Length; i++) cost[i] = int.MaxValue;
        var queue = new Queue<int>[21]; for (int i = 0; i < queue.Length; i++) queue[i] = new Queue<int>();       // a bucket for each cost
        queue[0].Enqueue(start); cost[start] = 0; came[start] = -1;
        int waiting = 1, end = -1;
        for (int now = 0; waiting > 0 && end < 0; now++)
            while (queue[now % 21].Count > 0 && end < 0)
            {
                int i = queue[now % 21].Dequeue(); waiting--;
                if (cost[i] != now) continue;
                int x = i % gw, y = i / gw;
                if ((y + .5f) * cell < GoalH) { end = i; break; }
                for (int n = 0; n < 4; n++)
                {
                    int X = (x + (n == 0 ? 1 : n == 1 ? -1 : 0) + gw) % gw, Y = y + (n == 2 ? 1 : n == 3 ? -1 : 0);
                    if (Y < 0 || Y >= gh || plated[Y * gw + X] < half) continue;
                    int j = Y * gw + X, c = now + (d[j] >= half ? 1 : d[j] > 0 ? 6 : 20);
                    if (c < cost[j]) { cost[j] = c; came[j] = i; queue[c % 21].Enqueue(j); waiting++; }
                }
            }
        for (int i = end; i >= 0; i = came[i])
            if (d[i] < half) Dig(new Vector2((i % gw + .5f) * cell, (i / gw + .5f) * cell), half + .15f, Mat.Air, m => World.Info[(int)m].kind == Kind.Solid && m != Mat.Hull);
    }

    // takes the nubs and holes off the rock the level is made of, then weathers its walls: `rough` passes of noise that eat into the
    // rock in some places and grow it in others (the same noise each pass, so the bumps deepen into lumps a few cells wide).
    // Only the level's own rock is touched: ore, crystal, plating and the rest stay as they were.
    void SmoothWalls(int smooth, int rough)
    {
        var w = world; float o = Rand(0, 1000);
        int x0 = 0, x1 = w.W - 1;                                       // all the way round: x wraps
        int y0 = 1, y1 = Mathf.Min(w.H - 2, Cell(groundMax + 2));
        bool Host(Mat m) => m == palRock || m == palSecond || m == theme.low || m == Mat.Regolith || m == Mat.Ice;
        bool Solid(int x, int y) => World.Info[(int)w.Get(x, y, 0)].kind == Kind.Solid;
        var flips = new List<(int x, int y, Mat m)>();
        for (int pass = 0; pass < smooth + rough; pass++)
        {
            flips.Clear();
            bool smoothing = pass < smooth;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    var m = w.Get(x, y, 0);
                    if (smoothing)
                    {
                        if (m != Mat.Air && !Host(m)) continue;
                        int n = 0;
                        for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) if ((dx != 0 || dy != 0) && Solid(x + dx, y + dy)) n++;
                        if (m == Mat.Air ? n >= 6 : n <= 2) flips.Add((x, y, m == Mat.Air ? palRock : Mat.Air));
                    }
                    else
                    {
                        bool air = m == Mat.Air;
                        if (!air && !Host(m)) continue;
                        bool edge = false;                                      // touches the opposite state
                        if (air) edge = Solid(x - 1, y) || Solid(x + 1, y) || Solid(x, y - 1) || Solid(x, y + 1);
                        else edge = w.Get(x - 1, y, 0) == Mat.Air || w.Get(x + 1, y, 0) == Mat.Air || w.Get(x, y - 1, 0) == Mat.Air || w.Get(x, y + 1, 0) == Mat.Air;
                        if (!edge) continue;
                        float nz = PN(x * World.S, y * World.S, 1.8f, 1.8f, o, o);
                        if (!air && nz > .58f) flips.Add((x, y, Mat.Air));
                        else if (air && nz < .42f) flips.Add((x, y, palRock));
                    }
                }
            foreach (var (x, y, m) in flips) w.Set(x, y, 0, m);
        }
    }

    // pits of lava sunk in the floors of side rooms (or deep walk rooms when there are none), for the player to find and respect
    void LavaPits(List<Vector2> rooms, int firstSide, int sideCount, int count)
    {
        var from = new List<Vector2>(rooms.GetRange(firstSide, sideCount));
        if (from.Count < count) from.AddRange(rooms.GetRange(Mathf.Max(1, rooms.Count / 2), Mathf.Max(0, firstSide - rooms.Count / 2)));
        Shuffle(from);
        for (int k = 0; k < count && k < from.Count; k++)
        {
            var c = from[k];
            { float x = c.x + Span(-1.5f, 1.5f); Dig(new Vector2(x, Floor(x, c.y) + .1f), Span(1f, 1.4f), Mat.Lava, m => m != Mat.Air); }
        }
    }

    // a few heaps of loose matter on a cave's floor (sand, rubble, snow): something to dig under and bring down
    void Scatter(Vector2 c, float size)
    {
        var heaps = new[] { Mat.Sand, Mat.Rubble, Mat.Snow };
        for (int j = Rand(1, 3); j > 0; j--)
        {
            float x = c.x + Span(-size, size);
            Dig(new Vector2(x, Floor(x, c.y) + .1f), Span(.5f, 1.1f), heaps[Rand(0, heaps.Length)], m => m == Mat.Air);
        }
    }

    // Brittle asteroid, what stands in an open cave: metal ledges reach out of the walls (rigid, so the way down can be planned from afar),
    // and in every third cave a metal slab rests on one glass post over a glass capsule of gas. Shoot the post and the slab falls and
    // cracks the capsule: the chain of breaks the map is about. Everything here except the metal gives way at a touch.
    void Ledges(int i, Vector2 c, float size, float floorY)
    {
        for (int k = 0; k < 2; k++)
        {
            float side = k == 0 ? -1 : 1, y = floorY + size * (.6f + .5f * k) + Span(-.3f, .3f), len = size * Span(.8f, 1.2f), wall = c.x + side * size * .85f;
            Block(Mathf.Min(wall, wall - side * len), y, Mathf.Max(wall, wall - side * len), y + .3f, Mat.Metal);
        }
        if (i % 3 != 0) return;
        float x = c.x + Span(-size * .4f, size * .4f), fy = Floor(x, c.y), top = fy + 3f;
        Block(x - .2f, fy, x + .2f, top, Mat.Glass);
        Block(x - 2f, top, x + 2f, top + .3f, Mat.Metal);
        float cx = x + Span(-1.2f, 1.2f), cy = fy + .8f;
        Dig(new Vector2(cx, cy), .8f, Mat.Glass, m => m == Mat.Air);
        Dig(new Vector2(cx, cy), .5f, rng.Next(2) == 0 ? theme.gas : theme.gas2, m => m == Mat.Glass);
    }

    // Spikes of loose rock hanging from cave ceilings, every other one with a lantern at its tip: break one near its root and what is under
    // the break comes down, while the stub stays, still joined to the fixed rock (Physics.cs)
    public readonly List<Vector2Int> hangers = new List<Vector2Int>();      // the root of each, in cells
    void Hangers(List<(Vector2 c, float hw, float hh, bool hall)> rooms)
    {
        foreach (var (c, hw, _, hall) in rooms)
        {
            if (hall) continue;
            for (int n = 0, tries = 0; n < 2 && tries < 40; tries++)
            {
                int x = Cell(c.x + Span(-hw, hw)), y = Cell(c.y), top = y;
                if (world.Get(x, y, 0) != Mat.Air) continue;
                while (top < y + 150 && world.Get(x, top, 0) == Mat.Air) top++;
                var host = world.Get(x, top, 0);
                if (host != Mat.Rock && host != Mat.Regolith) continue;
                int len = Rand(24, 36), half = Rand(2, 4), tip = top - len;
                if (!AllAir(x - 12, tip - 40, x + 12, top - 8)) continue;      // it never narrows a way through
                for (int dx = -half; dx <= half; dx++)
                {
                    int roof = top - 7;
                    while (roof < top + 14 && world.Get(x + dx, roof, 0) == Mat.Air) roof++;
                    for (int yy = tip + Mathf.Abs(dx) * len / (half + 2); yy < roof; yy++)
                        if (world.Get(x + dx, yy, 0) == Mat.Air) world.Fill(x + dx, yy, 0, x + dx, yy, 0, Mat.LooseRock);
                }
                hangers.Add(new Vector2Int(x, top - 3));
                if (n % 2 == 0) HangLantern(x, tip);
                n++;
            }
        }
    }

    bool AllAir(int x0, int y0, int x1, int y1)
    {
        for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) if (world.Get(x, y, 0) != Mat.Air) return false;
        return true;
    }

    // the way in somebody dug before you: a worm from the mouth down to the first room, with a lamp,
    // a couple of props and scrap left about
    void DugEntrance(float mouthX, Vector2 firstRoom)
    {
        var at = FloorNear(new Vector2(mouthX, depthM + 8)); float gy = at.y;
        Worm(new Vector2(mouthX, gy + .8f), firstRoom, Mathf.Max(rules.tunnel * .95f, Headroom / 2), Mathf.Max(rules.tunnel * 1.2f, Headroom / 2 + .4f), .6f);
        AddLight(P(mouthX, gy + 2.2f), new Color(1f, .75f, .4f), 8, 1.3f);
        PlaceProps(new Vector2(mouthX - 4.5f, gy), 1.5f, 2);
        for (int k = 0; k < 3; k++) Dig(new Vector2(mouthX + Span(-4, 4), gy + .1f), Span(.3f, .6f), Mat.Scrap, m => m == Mat.Air);
        reserved.Add(new Rect(mouthX - 3, gy - 3, 6, 8));
    }
}
