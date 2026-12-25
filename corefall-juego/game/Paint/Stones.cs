using System;
using System.Collections.Generic;
using static Brush;

// The recipe of each stone, earth and mineral. All go the same way: heights, the light on them, dirt where it gathers, wear where it is touched, and what came later
public static partial class Textures
{
    static (float[] x, float[] y) Warp(int n, int seed, int sizes = 4) => (Fbm(n, seed, sizes), Fbm(n, seed + 99, sizes));
    // the light on some heights, in the tones of a stone: .5 is a flat face in the light; its hollows go dark and its edges are worn pale
    static float[] Shade(float[] h, float strong, float hollow, float edge, int wide = 3)
    {
        var l = Light(h, strong); var near = Stands(h, 1); var far = Stands(h, wide); return Each((x, y) => { int i = y * S + x; return .06f + l[i] * .8f + Math.Min(0, far[i]) * hollow + Math.Max(0, near[i]) * edge; });
    }

    static Sheet Rock()
    {
        var (bx, by) = Warp(9, 11); var big = Stones(15, 19, 1, 1, bx, by, 34); var mid = Stones(40, 52, 5, 1, bx, by, 26); var small = Stones(104, 128, 8, 1, bx, by, 12); var worn = Fbm(7, 21); var fine = Fbm(70, 31, 3); var crack = Cracks(34, 110, 1, 3, .17f, .01f);
        var h = Sum((Faces(big, .34f, 5), 1), (Faces(mid, .42f, 2.6f), .8f), (Faces(small, .4f, 1.1f), .7f), (fine, 2.2f)); h = Both(h, crack, (a, c) => a - c * 3.4f); var t = Shade(h, .8f, .085f, .1f);
        var s = Sheet.Of(Each(t, v => v * .87f), 0x050608, 0x131518, 0x24262a, 0x383a3c, 0x50514f, 0x6e6c66, 0x8d897f);
        s.Stain(Step(worn, .42f, .7f), 0x6a625a, .55f).Stain(Step(Fbm(5, 77), .5f, .72f), 0x5b6672, .6f); s.Lay(crack, 0x040405, .8f);
        // iron that wept out of the cracks, and grains that catch the light
        var weep = Both(Runs(Both(crack, Step(Fbm(6, 41), .55f, .68f), (a, b) => a * b), .955f, 5), Fbm(48, 43, 3), (a, n) => Smooth(.25f, .8f, a * (.4f + n))); s.Stain(weep, 0x7a4424, .75f); s.Add(Both(White(9), t, (w, v) => w > .991f ? v : 0), 0x9a968c, .5f); return s;
    }
    static Sheet Coal()
    {
        var (bx, by) = Warp(7, 211); var beds = Stones(9, 74, 201, 1, bx, by, 30); var bits = Stones(62, 104, 205, 1, bx, by, 18); var h = Sum((Faces(beds, .5f, 3), 1), (Faces(bits, .5f, 1.6f), .9f), (Fbm(90, 208, 2), 1.4f)); var split = Cracks(30, 80, .9f, 212, .14f, .012f); h = Both(h, split, (a, c) => a - c * 3); var t = Shade(h, .9f, .09f, .06f); var g = Gleam(Sum((Faces(beds, .5f, 3), 1), (Faces(bits, .5f, 1.6f), .9f)), 1.1f, 26);
        return Sheet.Of(t, 0x020203, 0x0a0a0c, 0x141417, 0x202024, 0x313136, 0x494a50).Add(Both(g, Step(Fbm(9, 213), .45f, .7f), (a, b) => a * b), 0x8a93a2, .55f).Stain(Step(Fbm(6, 214), .55f, .75f), 0x73665a, .5f).Lay(split, 0x010101, .8f);
    }
    static Sheet Granite()
    {
        var (bx, by) = Warp(22, 301, 3); var a = Stones(150, 164, 302, 1, bx, by, 7); var b = Stones(84, 92, 305, 1, by, bx, 12); var fine = Fbm(110, 308, 2); var h = Sum((Faces(a, .3f, 1.3f), 1), (Fbm(12, 309), 7)); var t = Shade(h, .7f, .06f, .05f); var cut = Cracks(12, 130, 1.1f, 303, .16f, .03f);
        // three stones that set together: dark mica, grey quartz, dull feldspar in larger pieces; and here and there one of dried blood
        var s = Sheet.Of(Each((x, y) => { int i = y * S + x; return t[i] * (.55f + .5f * a.id[i]) + (fine[i] - .5f) * .16f; }), 0x060607, 0x141416, 0x25262a, 0x3a3a3e, 0x54524f, 0x716c64);
        s.Lay(Each((x, y) => { int i = y * S + x; return b.id[i] > .78f && b.edge[i] > .8f ? .72f : 0; }), Sheet.Of(Both(t, fine, (v, n) => v * .8f + n * .25f), 0x2a2524, 0x4a423e, 0x6c625a, 0x8c8175)); s.Lay(Each((x, y) => { int i = y * S + x; return a.id[i] < .2f && a.edge[i] > .3f ? .85f : 0; }), 0x09090b);
        s.Lay(Each((x, y) => { int i = y * S + x; return a.id[i] > .94f && a.edge[i] > .5f ? .7f : 0; }), Sheet.Of(t, 0x1c0b09, 0x44191a, 0x6b2c27)); return s.Lay(cut, 0x050506, .85f).Stain(Step(Fbm(5, 311), .5f, .75f), 0x675d52, .4f);
    }
    static Sheet Marble()
    {
        var (bx, by) = Warp(5, 401, 5); var cloud = Bend(Fbm(6, 402, 6, .55f), bx, by, 90); var grain = Fbm(120, 408, 2); var one = Bend(Fbm(4, 404, 4, .42f), bx, by, 60); var two = Bend(Fbm(8, 406, 4, .45f), by, bx, 40); var some = Fbm(5, 409); var v = Lines(one, 1.5f); var w = Lines(two, .8f);
        var s = Sheet.Of(Each((x, y) => { int i = y * S + x; return .1f + cloud[i] * .76f + (grain[i] - .5f) * .12f; }), 0x222326, 0x3e3f44, 0x5c5c61, 0x7a7877, 0x99958f, 0xb1aca3); var soft = Blur(v, 5); s.Stain(soft, 0x3c3b40, 1.5f); s.Lay(Both(v, some, (a, k) => a * Smooth(.3f, .5f, k)), 0x100f12, .95f); s.Lay(Both(w, some, (a, k) => a * Smooth(.62f, .42f, k)), 0x29282c, .7f);
        s.Stain(Both(soft, Fbm(7, 410), (a, b) => a * Smooth(.52f, .66f, b)), 0x7a5636, 1.6f); s.Lay(Cracks(20, 120, .7f, 411, .12f, .008f), 0x1a191b, .5f); return s.Add(Both(Lines(Bend(Fbm(6, 412, 4, .45f), bx, by, 70), 1.2f), some, (a, k) => a * k), 0xb8b2a6, .2f);
    }
    static Sheet Obsidian()
    {
        var (bx, by) = Warp(5, 501); var c = Stones(19, 30, 502, 1, bx, by, 36); var chips = Stones(60, 76, 505, 1, bx, by, 22);
        // shells: rings that spread from the blow that broke each piece
        var h = Each((x, y) => { int i = y * S + x; float a = c.id[i] * 33.1f % 1 * 6.283f, px = c.dx[i] + MathF.Cos(a) * 15, py = c.dy[i] + MathF.Sin(a) * 15, d = MathF.Sqrt(px * px + py * py); return c.id[i] * 5 - d * d * .012f + MathF.Sin(d * .85f + 4 * (float)Math.Sqrt(d)) * .22f * Smooth(6, 26, d) + (chips.id[i] > .8f ? -1.4f + Math.Max(0, 2 - chips.edge[i]) * .5f : 0); }); var l = Light(h, .7f); var g = Gleam(h, .9f, 34); var edge = Each(c.edge, e => 1 - Smooth(.2f, 1.6f, e));
        return Sheet.Of(Each(l, v => v * .8f), 0x010102, 0x060609, 0x0e0d13, 0x1a1822, 0x2d2a38, 0x47435a).Add(g, 0x7b7a92, .5f).Add(Both(edge, Light(h, 1.4f), (e, v) => e * Smooth(.45f, .8f, v)), 0x9c9cb4, .5f).Lay(Both(edge, l, (e, v) => v < .45f ? e : 0), 0x000001, .8f).Stain(Step(Fbm(6, 508), .55f, .75f), 0x5c5a86, .4f);
    }
    static Sheet Dirt()
    {
        var (bx, by) = Warp(6, 601); var bed = Bend(FbmXY(3, 26, 602, 4), bx, by, 46); var (stone, id) = Pebbles(1500, 1.2f, 6.5f, 603); var clod = Stones(66, 84, 604, 1, bx, by, 22); var h = Sum((Fbm(20, 605, 5, .6f), 7), (Faces(clod, .3f, 1.4f), .8f)); var show = Step(Fbm(9, 606), .52f, .68f); h = Rain(h, 14000, 607, .1f); var ground = h; h = Each((x, y) => { int i = y * S + x; return stone[i] * show[i] > .6f ? ground[i] + stone[i] * .8f : ground[i]; }); var t = Shade(h, .75f, .1f, .07f);
        var s = Sheet.Of(Both(t, bed, (a, b) => a * (.62f + b * .7f)), 0x060403, 0x130e0b, 0x231a14, 0x34281f, 0x48392c, 0x60503f, 0x786552); s.Stain(Step(bed, .56f, .7f), 0x84583c, .3f).Stain(Step(Turned(bed), .56f, .72f), 0x5a5550, .5f); s.Lay(Each((x, y) => { int i = y * S + x; return stone[i] * show[i] > .6f ? .82f : 0; }), Sheet.Of(Each((x, y) => { int i = y * S + x; return t[i] * (.7f + id[i] * .5f); }), 0x0b0a0a, 0x25221f, 0x433f3a, 0x635d55, 0x817a6f));
        var root = Cracks(20, 80, .9f, 608, .42f, .09f, 4.7f); return s.Lay(Both(root, Light(root, 2), (a, l) => a > .3f ? .8f : 0), Sheet.Of(Light(Blur(root, 1), 3), 0x120b06, 0x3a281a, 0x6b5139), .85f);
    }
    static Sheet Clay()
    {
        var (bx, by) = Warp(10, 701); var c = Stones(17, 20, 702, .9f, bx, by, 26); var d = Stones(50, 58, 705, 1, by, bx, 16); var curl = Each((x, y) => { int i = y * S + x; float e = c.edge[i]; bool parts = c.id[i] > .35f; float f = parts ? d.edge[i] : 9; return Smooth(0, 1.6f, e) * 4 + MathF.Exp(-e / 3.4f) * 2.6f + Math.Min(0, f - 1) * 1.6f + c.id[i] * 1.6f + (d.id[i] - .5f) * (parts ? .9f : 0); }); var h = Sum((curl, 1), (Fbm(40, 708, 3), 1.6f)); var t = Shade(h, .62f, .1f, .07f); var dust = Step(Fbm(8, 709), .48f, .7f);
        var s = Sheet.Of(Each((x, y) => { int i = y * S + x; return t[i] * (.82f + .3f * c.id[i]); }), 0x080504, 0x1f1410, 0x3a261d, 0x57392c, 0x74503f, 0x926a55, 0xa98570); s.Stain(dust, 0x8c7a6c, .42f).Lay(Each(c.edge, e => 1 - Smooth(.5f, 1.3f, e)), 0x060403, .92f); return s.Add(Both(White(710), t, (w, v) => w > .993f ? v : 0), 0x8f7a68, .4f);
    }
    static Sheet Ice()
    {
        var (bx, by) = Warp(5, 801); var deep = Bend(Fbm(5, 802, 5), bx, by, 80); var far = Stones(17, 21, 803, 1, bx, by, 50); var near = Stones(9, 11, 806, 1, by, bx, 60); var crack = Cracks(34, 190, 1, 807, .07f, .012f); var under = Blur(Cracks(46, 170, 1.4f, 808, .08f, .015f), 1); var (bub, _) = Pebbles(700, .9f, 3.4f, 809, 1); var many = Step(Fbm(8, 810), .56f, .7f);
        var h = Sum((Faces(near, .12f, 1.6f), 1), (Fbm(16, 811, 4), 4)); var l = Light(h, .8f); var s = Sheet.Of(Each((x, y) => { int i = y * S + x; return deep[i] * .62f + l[i] * .3f + far.id[i] * .14f - .04f; }), 0x050d12, 0x0c1e26, 0x173540, 0x275460, 0x42777f, 0x6f9ea1);
        s.Add(under, 0x3c6a72, .42f); s.Stain(Both(under, deep, (a, b) => a * (1 - b)), 0x486a78, .4f); s.Add(Each((x, y) => { int i = y * S + x; return bub[i] > .3f ? many[i] * Math.Clamp(Light0(bub, x, y), 0, 1) : 0; }), 0x7fb0b4, .6f);
        s.Lay(crack, Sheet.Of(Light(crack, 1.6f), 0x2f5a64, 0x86aeb0, 0xcfe0dc), .85f); s.Add(Both(Blur(crack, 3), deep, (a, _) => a), 0x4f7f86, .55f); return s.Add(Gleam(h, 1, 40), 0xa8c8c8, .16f).Stain(Step(Fbm(6, 812), .6f, .8f), 0x5e5648, .45f);
    }
    static float Light0(float[] a, int x, int y) => .25f + (a[y * S + (x + 1 & M)] - a[y * S + (x - 1 & M)]) * .3f - (a[(y + 1 & M) * S + x] - a[(y - 1 & M) * S + x]) * .4f;
    // long splinters, all leaning much the same way
    static (float[] h, Cut c) Splinters(int nx, int ny, int seed, float bend)
    {
        var (bx, by) = Warp(4, seed, 3); var c = Stones(nx, ny, seed + 1, 1, Each((x, y) => .5f + ((y & M) / 512f % 1) * 0 + (bx[y * S + x] - .5f)), by, bend, .16f); return (Each((x, y) => { int i = y * S + x; float w = S / (float)nx, ridge = (c.id[i] * 9.7f % 1 - .5f) * w * .3f, side = c.dx[i] - ridge; return c.id[i] * 5 - Math.Abs(side) * (.75f + .5f * (c.id[i] * 5.3f % 1)) - c.dy[i] * .05f; }), c);
    }
    static Sheet Crystal()
    {
        var (h, c) = Splinters(74, 11, 901, 26); var (h2, c2) = Splinters(30, 6, 907, 30); h = Both(h, h2, (a, b) => a + b * .5f); var t = Shade(h, .8f, .07f, .06f); var g = Gleam(h, .9f, 22); var deep = Fbm(6, 911);
        var s = Sheet.Of(Each((x, y) => { int i = y * S + x; return t[i] * (.5f + .62f * c.id[i]) * (.7f + .6f * deep[i]); }), 0x040309, 0x0f0a1c, 0x1f1636, 0x352656, 0x523f7d, 0x7a65a6, 0xa793c8); s.Lay(Each(c.edge, e => 1 - Smooth(.2f, .9f, e)), 0x040208, .55f); s.Add(Both(g, c.id, (a, k) => k > .7f ? a : a * .25f), 0xb9a8da, .5f); return s.Stain(Step(deep, .58f, .74f), 0x5c6ea0, .45f).Add(Each((x, y) => { int i = y * S + x; return c2.id[i] > .86f ? Math.Max(0, 1 - Math.Abs(c2.dx[i]) / 1.4f) * .5f : 0; }), 0x8e78c0, .7f);
    }
    static Sheet Diamond()
    {
        var (bx, by) = Warp(7, 921, 3); var c = Stones(34, 39, 922, 1, bx, by, 14); var h = Each((x, y) => { int i = y * S + x; float a = MathF.Atan2(c.dy[i], c.dx[i]) + c.id[i] * 6, k = 5 + (int)(c.id[i] * 3), sect = MathF.Round(a / 6.2831853f * k) * 6.2831853f / k - c.id[i] * 6, d = c.dx[i] * MathF.Cos(sect) + c.dy[i] * MathF.Sin(sect); return -Math.Max(d, 3.2f) * (.8f + .5f * c.id[i]) + c.id[i] * 3; }); var t = Shade(h, .85f, .05f, .05f); var g = Gleam(h, .8f, 18); var deep = Fbm(9, 925);
        var s = Sheet.Of(Each((x, y) => { int i = y * S + x; return t[i] * (.6f + .5f * c.id[i]) * (.75f + .5f * deep[i]); }), 0x04080a, 0x0b191e, 0x183036, 0x2c4d54, 0x4c7276, 0x7a9d9d, 0xadc6c2); s.Lay(Each(c.edge, e => 1 - Smooth(.2f, .9f, e)), 0x050a0c, .7f); return s.Add(Both(g, c.id, (a, k) => a * Smooth(.45f, .9f, k)), 0xd6ece6, .55f).Stain(Step(Fbm(5, 926), .55f, .75f), 0x4a6a8c, .35f);
    }
    static Sheet Uranium()
    {
        var (bx, by) = Warp(9, 941); var c = Stones(24, 30, 942, 1, bx, by, 30); var b = Stones(72, 90, 945, 1, by, bx, 14); var grow = Spread(.037f, .06f, 2600, 946); var h = Sum((Faces(c, .3f, 4), 1), (Faces(b, .4f, 1.6f), .9f), (Fbm(60, 948, 3), 1.6f)); var vein = Both(Each(c.edge, e => 1 - Smooth(.2f, 1.7f, e)), Step(Fbm(7, 949), .5f, .64f), (a, k) => a * k); h = Both(h, vein, (a, v) => a - v * 2.4f); var t = Shade(h, .8f, .09f, .06f);
        var s = Sheet.Of(t, 0x030403, 0x0c100b, 0x181e15, 0x283022, 0x3c4633, 0x566048); s.Stain(Both(grow, Step(Fbm(5, 950), .45f, .62f), (a, k) => a * k), 0x7d7a2c, .7f); s.Lay(Each(c.edge, e => 1 - Smooth(.2f, .9f, e)), 0x020302, .7f); s.Add(Blur(vein, 4), 0x2f5210, .9f); return s.Lay(vein, Sheet.Of(Both(vein, Fbm(50, 951, 3), (a, n) => a * (.35f + n)), 0x223a0c, 0x4d7a1a, 0x86b83a, 0xbfe07a), .95f);
    }
    static Sheet Slag()
    {
        var (bx, by) = Warp(7, 961); var flow = Comb(Fbm(60, 962, 3), Fbm(5, 963, 3), 1.2f, 9); var (hole, id) = Pebbles(1300, 1, 7, 964, .8f); var h = Both(Sum((Fbm(14, 965, 5, .55f), 11), (flow, 7)), hole, (a, o) => o > .3f ? a - o * 1.5f : a); var t = Shade(h, .7f, .1f, .08f); var rust = Both(Step(Fbm(7, 966), .5f, .68f), Fbm(60, 967, 3), (a, n) => a * Smooth(.36f, .62f, n)); var glass = Step(Fbm(6, 968), .58f, .72f);
        var s = Sheet.Of(t, 0x030302, 0x0e0b09, 0x1e1813, 0x33291f, 0x4b3d2f, 0x66553f, 0x807058); s.Stain(rust, 0x8a4320, .85f); s.Stain(glass, 0x4a5a66, .5f).Add(Both(Gleam(h, .8f, 22), glass, (a, k) => a * k), 0x7f94a0, .4f); return s.Lay(Each(hole, o => Smooth(1.4f, 3.6f, o)), 0x030202, .7f);
    }
    static Sheet Fungus()
    {
        // (the colours it had: only the hand is another) folds over one another, gills under the lip of each, and pores
        var (bx, by) = Warp(9, 981); var c = Stones(24, 46, 982, 1, bx, by, 24); var gill = Comb(White(983), Each((x, y) => .5f), 0, 5, .25f); var h = Each((x, y) => { int i = y * S + x; float up = c.dy[i] / 11f; return up * 4.4f - up * up * 3 + c.id[i] * 1.6f + (up < -.1f ? (gill[i] - .5f) * 5 : 0); }); h = Sum((h, 1), (Fbm(50, 984, 3), 1.8f)); var t = Shade(h, .75f, .1f, .07f); var spot = Spread(.03f, .062f, 2200, 985);
        var s = Sheet.Of(Each((x, y) => { int i = y * S + x; return t[i] * (.8f + .35f * c.id[i]); }), 0x080705, 0x1c1913, 0x332d23, 0x4c4435, 0x685d48, 0x877a5e, 0x9d9072); s.Lay(Each(c.edge, e => 1 - Smooth(.2f, 1, e)), 0x060504, .8f); s.Stain(Both(spot, Step(Fbm(6, 986), .5f, .65f), (a, k) => a * k), 0x4a4a34, .7f); var pore = Pebbles(210, .8f, 1.7f, 987, 1).high; s.Add(Blur(Each(pore, p => p > .3f ? 1 : 0), 2), 0x1f5a4a, .5f); return s.Lay(Each(pore, p => p > .3f ? 1 : 0), 0x4a9a84, .85f);
    }
}
