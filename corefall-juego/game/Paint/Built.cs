using System;
using static Brush;

// The recipes of what the structures are built of and grown over with
public static partial class Textures
{
    static float[] Specks(int seed, float from, float to, int fine) => Both(Step(Fbm(7, seed, 6, .6f), from, to), Fbm(fine, seed + 1, 2), (a, n) => a * Smooth(.32f, .6f, n));
    // what the mites cover the rock with: folds laid one over another, wet, with strings across and pits where something was
    public static Sheet Nest()
    {
        var (bx, by) = Warp(6, 2101); var fold = Bend(Ridge(9, 15, 2102, 4), bx, by, 90); var cord = Bend(Ridge(20, 34, 2104, 3), by, bx, 60); var (pit, _) = Pebbles(240, 2, 8, 2105, .85f); var h = Each((x, y) => { int i = y * S + x; return fold[i] * 13 + Smooth(.55f, .95f, cord[i]) * 4 - (pit[i] > .3f ? pit[i] * .9f : 0); }); var t = Shade(h, .8f, .09f, .08f);
        var s = Sheet.Of(t, 0x070304, 0x1d0e0d, 0x3a1d17, 0x5a3022, 0x7b4a30, 0x9d6b44, 0xc4976a); s.Stain(Step(Fbm(5, 2107, 5), .5f, .72f), 0x6a5a2c, .6f).Stain(Step(Fbm(8, 2108), .56f, .74f), 0x5a2438, .7f); s.Lay(Each(pit, p => Smooth(1.6f, 4.5f, p)), 0x050203, .85f); s.Lay(Each(cord, c => Smooth(.86f, .97f, c)), 0xa8895e, .5f); return s.Add(Gleam(h, .9f, 26), 0xe0c090, .55f);
    }
    // the Company's plating: large plates, a painted band, screws in the corners
    public static Sheet Plating()
    {
        var (e, id, u, v) = Plates(8, 12, 2121, false); var screw = Each((x, y) => { int i = y * S + x; float a = u[i] - 5, b = v[i] - 5; return Math.Max(0, 1.8f - MathF.Sqrt(a * a + b * b)); }); var rib = Each((x, y) => { int i = y * S + x; return id[i] > .55f && u[i] > 10 && v[i] > 9 ? .5f + .5f * MathF.Sin(y * .9f) : 0; }); var h = Each((x, y) => { int i = y * S + x; return Smooth(0, 2.4f, e[i]) * 3 + screw[i] * 1.2f + rib[i] * 1.5f + id[i]; }); h = Sum((h, 1), (Fbm(12, 2123, 4), 4)); var t = Skinned(h, .75f, 2124, .4f);
        var s = Sheet.Of(Each((x, y) => { int i = y * S + x; return t[i] * (.75f + .35f * id[i]); }), 0x040608, 0x0f161e, 0x1d2a38, 0x304357, 0x4a6078, 0x6d8398, 0x9cb0bd); s.Stain(Each((x, y) => { int i = y * S + x; return id[i] < .16f ? 1 : 0; }), 0x7c93b0, .8f); s.Lay(Specks(2126, .56f, .7f, 90), Sheet.Of(t, 0x140906, 0x3c2014, 0x6c3a20, 0x93592f), .85f); s.Lay(Each(e, a => 1 - Smooth(.4f, 1.3f, a)), 0x020304, .9f); return s.Stain(Grime(2128, .46f, .7f), 0x3c3a36, .7f).Add(Scratches(260, 26, .3f, 1.2f, 2129), 0xa0b4c0, .3f);
    }
    // poured concrete: the marks of the boards it was cast in, damp running down it, and cracks
    public static Sheet Concrete()
    {
        var board = Each((x, y) => y % 32 < 1.2f ? 1 : 0); var joint = Each((x, y) => x % 128 < 1.2f ? 1 : 0); var (hole, _) = Pebbles(700, .8f, 3, 2141, 1); var crack = Cracks(16, 150, 1.2f, 2142, .3f, .05f); var h = Each((x, y) => { int i = y * S + x; return -board[i] * 2 - joint[i] * 2 - crack[i] * 3 - (hole[i] > .3f ? hole[i] : 0); }); h = Sum((h, 1), (Fbm(10, 2143, 5), 6), (Fbm(90, 2144, 2), 1.6f)); var t = Shade(h, .7f, .1f, .06f);
        var s = Sheet.Of(t, 0x060707, 0x181b1b, 0x2f3433, 0x4b5150, 0x6b716d, 0x8b9088, 0xaaada1); var damp = Runs(Each((x, y) => (y % 32 < 2 || hole[y * S + x] > 1.5f) && Hash(x / 5, y / 4, 2146) > .8f ? 1 : 0), .97f, 2147); s.Stain(damp, 0x3e4a3a, .9f); s.Stain(Step(Fbm(6, 2148), .52f, .72f), 0x5a5240, .6f); return s.Lay(crack, 0x040505, .85f);
    }
    // the laboratory's tiles: small, square, some gone and the wall seen under them
    public static Sheet Tiles()
    {
        const int N = 32; float c = S / (float)N; var id = Each((x, y) => Hash((int)(x / c), (int)(y / c), 2161)); var e = Each((x, y) => Math.Min(Math.Min(x % c, c - x % c), Math.Min(y % c, c - y % c))); var gone = Each((x, y) => { int i = y * S + x; return Smooth(.60f, .63f, At(Fbm_, x, y) + id[i] * .12f); }); var h = Each((x, y) => { int i = y * S + x; return (1 - gone[i]) * (Smooth(0, 1.6f, e[i]) * 2.4f + 2 + id[i] * .5f); }); h = Sum((h, 1), (Fbm(60, 2163, 3), 1.4f)); var crack = Cracks(26, 60, 1, 2164, .4f, .03f); var t = Shade(h, .8f, .05f, .05f);
        var s = Sheet.Of(Each((x, y) => { int i = y * S + x; return t[i] * (.82f + .26f * id[i]); }), 0x0a0e0e, 0x263031, 0x4c5a5a, 0x748482, 0x98a8a2, 0xbac6bc, 0xdce2d4); s.Lay(gone, Sheet.Of(Both(t, Fbm(70, 2165, 3), (a, n) => a * .5f + n * .5f), 0x0b0c0c, 0x232625, 0x40443f, 0x5c5f55), 1); s.Lay(Each(e, a => 1 - Smooth(.2f, 1.1f, a)), 0x14191a, .75f); s.Stain(Grime(2167, .48f, .7f), 0x5c5030, .8f); s.Stain(Runs(Each((x, y) => y % 16 < 1 && Hash(x / 4, y / 16, 2168) > .93f ? 1 : 0), .965f, 2169), 0x6a3c22, .8f); return s.Lay(crack, 0x090c0c, .7f).Add(Gleam(h, .8f, 20), 0xdce8e0, .2f);
    }
    static readonly float[] Fbm_ = Fbm(6, 2162, 5, .55f);
    // rock that was picked at: short strokes, all much one way, in stretches
    public static Sheet Hewn()
    {
        var way = Fbm(5, 2181, 3); var cut = Comb(White(2182), Each((x, y) => way[y * S + x] * .5f + .1f), 1.4f, 9); var c = Stones(30, 38, 2183, 1, Fbm(8, 2184), Fbm(8, 2185), 30); var h = Sum((Faces(c, .3f, 3), 1), (cut, 11), (Fbm(12, 2186, 5), 9)); var t = Shade(h, .8f, .1f, .08f);
        var s = Sheet.Of(t, 0x040405, 0x111215, 0x22242a, 0x383b42, 0x535660, 0x747680, 0x9a9a9e); s.Stain(Step(Fbm(6, 2187), .5f, .7f), 0x6a5238, .75f); s.Lay(Each(c.edge, e => 1 - Smooth(.2f, 1, e)), 0x030304, .55f); return s.Add(Both(Gleam(h, .8f, 26), Step(Fbm(9, 2188), .56f, .68f), (a, k) => a * k), 0xd8b060, .7f);
    }
    // ground that melted under a fall and set again: black glass, blistered, still red in its deepest cracks
    public static Sheet Glazed()
    {
        var (bx, by) = Warp(6, 2201); var flow = Bend(Fbm(9, 2202, 5), bx, by, 70); var (blister, _) = Pebbles(420, 1.4f, 6, 2203, .9f); var crack = Cracks(60, 90, 1.2f, 2204, .35f, .08f); var h = Each((x, y) => { int i = y * S + x; return flow[i] * 14 + blister[i] * .8f - crack[i] * 3; }); var t = Shade(h, .75f, .08f, .06f);
        var s = Sheet.Of(t, 0x030304, 0x0e0d10, 0x1e1c22, 0x34303a, 0x4e4a56, 0x726e7a, 0xa09ca4); s.Stain(Step(Fbm(7, 2206), .5f, .68f), 0x6a4430, .8f); s.Add(Gleam(h, .9f, 30), 0xb8c0d0, .5f); s.Add(Blur(crack, 2), 0x6a1c08, .5f); return s.Lay(crack, 0xc0481a, .75f);
    }
    // chequer plate that stood in water for years
    public static Sheet Corroded()
    {
        var (e, id, u, v) = Plates(6, 10, 2221); var boil = Specks(2222, .42f, .6f, 60); var h = Sum((Each(e, a => Smooth(0, 2, a) * 2.4f), 1), (boil, 5), (Fbm(40, 2224, 4), 4)); var t = Shade(h, .8f, .1f, .06f); var s = Sheet.Of(Each((x, y) => { int i = y * S + x; return t[i] * (.75f + .4f * id[i]); }), 0x080504, 0x1f120d, 0x40241a, 0x693c26, 0x925838, 0xb87c50, 0xd8a878);
        s.Lay(Both(Step(Fbm(6, 2226, 5), .56f, .68f), boil, (a, b) => a * (1 - b)), Sheet.Of(t, 0x0a1214, 0x1c3236, 0x345458, 0x55787a, 0x80a09c), .85f); s.Stain(Runs(Each((x, y) => e[y * S + x] < 1.2f && Hash(x / 3, y / 3, 2227) > .8f ? 1 : 0), .96f, 2228), 0x4a2410, .8f); return s.Lay(Each(e, a => 1 - Smooth(.3f, 1.2f, a)), 0x040202, .85f);
    }
    // the stone about the way out: blocks that nobody here cut, and what runs in the joints of them
    public static Sheet Sill()
    {
        var (bx, by) = Warp(5, 2241); var c = Stones(13, 17, 2242, .75f, bx, by, 22, .8f); var fine = Stones(60, 74, 2243, 1, by, bx, 12); var sign = Ridge(34, 40, 2244, 2); var h = Sum((Faces(c, .16f, 3), 1), (Each(c.edge, e => Smooth(.4f, 4, e) * 3.4f), 1), (Faces(fine, .3f, 1), .55f), (Fbm(14, 2245, 5), 7)); var t = Shade(h, .8f, .1f, .08f); var some = Step(Fbm(5, 2246), .50f, .62f);
        var s = Sheet.Of(Each((x, y) => { int i = y * S + x; return t[i] * (.72f + .4f * c.id[i]); }), 0x040307, 0x100d17, 0x221d2e, 0x393347, 0x565063, 0x7a7488, 0xa49eb0); s.Stain(Step(Fbm(6, 2247), .52f, .72f), 0x3e3a5a, .6f); s.Lay(Each(c.edge, e => 1 - Smooth(.3f, 1.5f, e)), 0x040208, .9f); var vein = Each((x, y) => { int i = y * S + x; return (1 - Smooth(.2f, 1.0f, c.edge[i])) * some[i]; }); s.Add(Blur(vein, 3), 0x5a2a90, .8f); s.Lay(vein, 0xb478f0, .75f); return s.Lay(Each((x, y) => { int i = y * S + x; return Smooth(.80f, .92f, sign[i]) * Smooth(.55f, .7f, 1 - some[i]) * (c.id[i] > .7f ? 1 : 0); }), 0x0a0810, .7f);
    }
}
