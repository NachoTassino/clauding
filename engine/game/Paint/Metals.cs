using System;
using System.Collections.Generic;
using static Brush;

// The recipes of the metals, and of wood and glass: what somebody made, and then left
public static partial class Textures
{
    // plates laid in rows, so wide and so high, every other row moved along: how far each point is from the seam, which plate it is, and where in it
    static (float[] edge, float[] id, float[] u, float[] v) Plates(int nx, int ny, int seed, bool uneven = true)
    {
        float w = S / (float)nx, h = S / (float)ny; var e = new float[All]; var id = new float[All]; var pu = new float[All]; var pv = new float[All];
        for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
        {
            int row = (int)(y / h); float at = (x + Hash(row, 3, seed) * S) % S; int n = (int)(at / w); float u = at - n * w; if (uneven) { float cut = Hash(n, row, seed + 1) < .3f ? w * (.35f + .3f * Hash(n, row, seed + 2)) : 0; if (cut > 0) { if (u < cut) { n = n * 2 + 1000; } else { u -= cut; n = n * 2 + 1001; } float wide = u < cut && n % 2 == 0 ? cut : w - cut; e[y * S + x] = Math.Min(Math.Min(u, wide - u), Math.Min(y % h, h - y % h)); pu[y * S + x] = Math.Min(u, wide - u); } else { e[y * S + x] = Math.Min(Math.Min(u, w - u), Math.Min(y % h, h - y % h)); pu[y * S + x] = Math.Min(u, w - u); } }
            else { e[y * S + x] = Math.Min(Math.Min(u, w - u), Math.Min(y % h, h - y % h)); pu[y * S + x] = Math.Min(u, w - u); } pv[y * S + x] = Math.Min(y % h, h - y % h); id[y * S + x] = Hash(n, row, seed + 5);
        }
        return (e, id, pu, pv);
    }
    // worn metal in general: the light on it, what it is scratched with, dirt in its hollows
    static float[] Skinned(float[] h, float strong, int seed, float brushed, float way = 0) { var l = Shade(h, strong, .1f, .08f); var b = Comb(White(seed), Each((x, y) => .5f), 0, 11, way); return Both(l, b, (a, k) => a + (k - .5f) * brushed); }
    static float[] Grime(int seed, float from, float to) => Both(Step(Fbm(6, seed, 6, .6f), from, to), Fbm(80, seed + 1, 2), (a, n) => a * (.55f + .8f * n));

    static Sheet Metal()
    {
        var (e, id, u, v) = Plates(12, 21, 1001); var rivet = Each((x, y) => { int i = y * S + x; float du = Math.Abs(u[i] - 3.5f), dv = Math.Abs(v[i] - 3.5f); return MathF.Max(0, 1.9f - MathF.Sqrt(du * du + dv * dv)); }); var dent = Fbm(13, 1002, 4); var h = Each((x, y) => { int i = y * S + x; return Smooth(0, 1.8f, e[i]) * 2.2f + id[i] * .8f + Math.Min(1.3f, rivet[i]) * 1.1f + dent[i] * 5; }); var t = Skinned(h, .75f, 1003, .5f);
        var rust = Runs(Each((x, y) => { int i = y * S + x; return (e[i] < 1.4f || rivet[i] > .4f) && Hash(x / 3, y / 3, 1004) > .82f ? 1 : 0; }), .945f, 1005); rust = Both(rust, Fbm(9, 1006), (a, k) => a * Smooth(.4f, .62f, k)); var bloom = Both(Step(Fbm(7, 1007, 6, .6f), .58f, .7f), Fbm(90, 1008, 2), (a, n) => a * Smooth(.3f, .6f, n));
        var s = Sheet.Of(Each((x, y) => { int i = y * S + x; return t[i] * (.72f + .42f * id[i]); }), 0x050607, 0x121517, 0x23282b, 0x373e42, 0x515a5e, 0x748082, 0x98a2a2); s.Stain(Grime(1009, .46f, .72f), 0x4a4540, .7f); s.Lay(bloom, Sheet.Of(Both(t, Fbm(100, 1010, 2), (a, n) => a * .6f + n * .4f), 0x140805, 0x371a0e, 0x62301a, 0x8a4a28, 0xa9673c), .85f); s.Stain(rust, 0x8c4220, .95f); s.Lay(Each(e, a => 1 - Smooth(.3f, 1.1f, a)), 0x030303, .9f);
        var paint = Each((x, y) => { int i = y * S + x; return id[i] > .9f ? 1 : 0; }); s.Stain(Both(paint, Fbm(30, 1011, 4), (a, n) => a * Smooth(.62f, .44f, n)), 0x9a7a2c, .75f); return s.Add(Scratches(340, 24, .35f, .9f, 1012), 0x8e9a9c, .3f);
    }
    static Sheet Steel()
    {
        // a floor plate: raised strokes, one way and the other
        const int N = 32; float c = S / (float)N; var stroke = Each((x, y) => { int i = (int)(x / c), j = (int)(y / c); float u = x - (i + .5f) * c + .5f, v = y - (j + .5f) * c + .5f; bool one = (i + j) % 2 == 0; float a = one ? (u + v) * .707f : (u - v) * .707f, b = one ? (u - v) * .707f : (u + v) * .707f; return MathF.Max(0, 1 - MathF.Sqrt(a * a / 40 + b * b / 3.4f)); });
        var worn = Fbm(6, 1021, 5); var h = Sum((Both(stroke, worn, (a, w) => Smooth(0, .5f, a) * (.7f + 1.5f * (1 - w))), 1), (Fbm(22, 1022, 4), 1.8f)); var t = Skinned(h, .95f, 1023, .34f, .06f); var s = Sheet.Of(t, 0x040506, 0x0e1215, 0x1b2227, 0x2b353c, 0x414e57, 0x62727c, 0x8d9ca3);
        s.Add(Both(stroke, worn, (a, w) => Smooth(.35f, .7f, a) * Smooth(.45f, .7f, w)), 0x7d8c92, .3f).Stain(Both(Turned(Step(stroke, 0, .3f)), Grime(1024, .4f, .66f), (a, b) => a * b), 0x4c4036, .9f).Lay(Both(Step(Fbm(8, 1025, 6, .6f), .6f, .7f), Fbm(100, 1026, 2), (a, n) => a * Smooth(.35f, .6f, n)), 0x43210f, .7f); return s.Add(Scratches(260, 30, .1f, 1.6f, 1027), 0x90a0a6, .32f);
    }
    // cast or hammered, by how it is: large hollows, small ones, how it is combed
    static (Sheet s, float[] t, float[] h) Cast(int seed, float strong, int large, float deep, float fine, float gleam, float sharp, uint shine, params uint[] ramp)
    {
        var h = Sum((Bend(Fbm(large, seed, 5, .5f), Fbm(9, seed + 1), Fbm(9, seed + 2), 30), deep), (Fbm(80, seed + 3, 2), fine)); var t = Shade(h, strong, .085f, .09f); var s = Sheet.Of(t, ramp); s.Add(Gleam(h, strong, sharp), shine, gleam); return (s, t, h);
    }
    static Sheet Gold()
    {
        var (bx, by) = Warp(8, 1101); var c = Stones(19, 24, 1102, 1, bx, by, 34); var nug = Each((x, y) => { int i = y * S + x; return MathF.Sqrt(Smooth(0, 9, c.edge[i])) * 6 + c.id[i] * 2; }); var h = Sum((nug, 1), (Fbm(24, 1103, 5, .55f), 9)); var t = Shade(h, .62f, .085f, .06f); var dirt = Both(Turned(Step(Stands(h, 5), -2.2f, .3f)), Fbm(8, 1104), (a, k) => a * Smooth(.36f, .56f, k));
        var s = Sheet.Of(t, 0x080401, 0x231405, 0x452a0c, 0x6c4717, 0x946929, 0xb98f45, 0xd9b871); s.Add(Gleam(h, .62f, 20), 0xe8c67a, .3f).Stain(Step(Fbm(5, 1105), .55f, .75f), 0x8a5230, .4f); return s.Lay(dirt, 0x0c0704, .8f).Add(Scratches(180, 16, .6f, 3, 1106), 0xd8b468, .22f);
    }
    static Sheet Silver()
    {
        var (s, t, h) = Cast(1111, .55f, 10, 14, 1.2f, .3f, 24, 0xd6d8d8, 0x060608, 0x1b1c20, 0x36383d, 0x585b60, 0x7f8285, 0xa7a9a9, 0xc9cac7); var tar = Both(Step(Fbm(6, 1115, 6, .6f), .42f, .66f), Fbm(70, 1116, 3), (a, n) => a * (.5f + .9f * n)); s.Lay(tar, Sheet.Of(t, 0x050506, 0x111114, 0x1f1e24, 0x322f38, 0x4c4754), .84f).Stain(Both(tar, Step(tar, .7f, 1), (a, b) => a * (1 - b)), 0x8a6a4a, .4f); return s.Add(Scratches(420, 30, .55f, .5f, 1117), 0xc8cccc, .3f);
    }
    static Sheet Copper()
    {
        var c = Stones(40, 44, 1121, 1); var h = Each((x, y) => { int i = y * S + x; float r = MathF.Sqrt(c.dx[i] * c.dx[i] + c.dy[i] * c.dy[i]); return r * r * .05f; }); h = Sum((h, 1), (Fbm(12, 1122, 5), 9)); var t = Shade(h, .8f, .1f, .07f); var green = Runs(Both(Step(Fbm(7, 1123, 6, .6f), .6f, .72f), Fbm(60, 1124, 2), (a, n) => a * Smooth(.4f, .6f, n)), .965f, 1125); green = Both(green, Fbm(100, 1126, 2), (a, n) => Smooth(.18f, .6f, a * (.5f + n)));
        var s = Sheet.Of(t, 0x070302, 0x210e07, 0x421d10, 0x69331d, 0x8f4f30, 0xb27350, 0xcc9874); s.Add(Gleam(h, .8f, 22), 0xe0a880, .26f).Stain(Step(Fbm(6, 1127), .5f, .7f), 0x5a3a48, .5f); return s.Lay(green, Sheet.Of(Both(t, Fbm(50, 1128, 3), (a, n) => a * .5f + n * .5f), 0x0b1a16, 0x1b3a33, 0x33594d, 0x53796a, 0x7d9b88), .88f);
    }
    static Sheet Tin()
    {
        var plague = Spread(.0367f, .0649f, 5000, 1131); var here = Step(Fbm(6, 1133), .46f, .62f); var h = Both(Sum((Fbm(16, 1134, 5), 8), (Fbm(90, 1135, 2), 1.4f)), Both(plague, here, (a, b) => a * b), (a, p) => a - p * 3); var t = Shade(h, .75f, .1f, .07f); var s = Sheet.Of(t, 0x0b0b09, 0x24251f, 0x424339, 0x636457, 0x858677, 0xa5a596, 0xbfbfae); return s.Lay(Both(plague, here, (a, b) => a * b), Sheet.Of(Both(t, White(1136), (a, n) => a * .7f + n * .3f), 0x0c0c0b, 0x24231f, 0x3f3e37, 0x5a584e), .85f).Add(Scratches(160, 22, 2.4f, .7f, 1137), 0xb0b0a2, .25f);
    }
    static Sheet Zinc()
    {
        // leaves of frost: each combed its own way
        var (bx, by) = Warp(12, 1141); var c = Stones(17, 21, 1142, 1, bx, by, 26); var leaf = Comb(White(1144), Each(c.id, v => v), 6, 8); var arm = Each((x, y) => { int i = y * S + x; float a = c.id[i] * 6.283f * 6, d = c.dx[i] * MathF.Sin(a) - c.dy[i] * MathF.Cos(a); return MathF.Abs(d % 5) < 1 ? 1 : 0; }); var h = Sum((c.id, 1.2f), (leaf, 3), (Fbm(9, 1145), 5)); var t = Shade(h, .8f, .06f, .05f);
        var s = Sheet.Of(Each((x, y) => { int i = y * S + x; return t[i] * (.55f + .7f * (c.id[i] * 13.1f % 1)); }), 0x070b0d, 0x1a242a, 0x31414a, 0x4d616b, 0x6e858d, 0x95a9ad, 0xb7c5c5); s.Add(arm, 0x7f979e, .14f).Lay(Each(c.edge, e => 1 - Smooth(.1f, .8f, e)), 0x141c21, .6f); return s.Stain(Grime(1146, .5f, .75f), 0x6a5a48, .5f).Add(Both(Step(Fbm(7, 1147, 6, .65f), .6f, .7f), White(1148), (a, w) => a * w), 0xa8b4b2, .35f);
    }
    static Sheet Lead()
    {
        var (s, t, h) = Cast(1151, .6f, 14, 13, 1, .16f, 12, 0x7a818c, 0x040506, 0x0f1114, 0x1c1f24, 0x2c3037, 0x40464e, 0x5a616a, 0x7b818a); var bloom = Both(Step(Fbm(8, 1155, 6, .62f), .56f, .7f), Fbm(80, 1156, 2), (a, n) => a * Smooth(.35f, .65f, n)); s.Lay(bloom, 0x85877f, .6f); return s.Add(Scratches(150, 34, 1, 2.2f, 1157), 0x767d86, .4f).Lay(Cracks(8, 60, 1, 1158, .2f, .02f), 0x040405, .7f);
    }
    static Sheet Nickel()
    {
        // ground flat by a disc, over and over
        var arcs = Each((x, y) => .5f); var mark = new float[All]; for (int k = 0; k < 90; k++) { float cx = Hash(k, 1, 1161) * S, cy = Hash(k, 2, 1161) * S, r0 = 24 + 40 * Hash(k, 3, 1161); for (int n = 0; n < 26; n++) { float r = r0 + n * .9f, from = Hash(k, 4, 1161) * 6.283f, much = .25f + .75f * Hash(k, 10 + n, 1161); for (float a = 0; a < 1.1f; a += .5f / r) { int i = ((int)(cy + MathF.Sin(from + a) * r) & M) * S + ((int)(cx + MathF.Cos(from + a) * r) & M); mark[i] = Math.Max(mark[i] * .8f, much); } } }
        var h = Sum((Fbm(10, 1162, 5), 8), (mark, -.8f)); var t = Skinned(h, .7f, 1163, .34f, .12f); var s = Sheet.Of(t, 0x070706, 0x1c1b17, 0x36342d, 0x545146, 0x767263, 0x9a9583, 0xb8b3a0); return s.Stain(Grime(1164, .46f, .7f), 0x4e463a, .75f).Add(mark, 0xaaa694, .16f).Stain(Both(Step(Fbm(7, 1165), .58f, .72f), Fbm(60, 1166, 2), (a, n) => a * n * 1.6f), 0x4f6a52, .5f);
    }
    static Sheet Bronze()
    {
        var pit = Pebbles(1700, .8f, 3.2f, 1171, 1).high; var (_, _, h0) = Cast(1172, .6f, 12, 11, 1, 0, 1, 0, 0, 0); var h = Both(h0, pit, (a, p) => a - p * 1.2f); var t = Shade(h, .7f, .1f, .08f); var s = Sheet.Of(t, 0x050301, 0x1a1006, 0x33210e, 0x51371a, 0x73532b, 0x977445, 0xb79664); s.Add(Gleam(h, .7f, 18), 0xb08a52, .2f); var green = Both(Each(pit, p => Smooth(.5f, 1.6f, p)), Step(Fbm(7, 1176), .42f, .6f), (a, b) => a * b); s.Lay(green, 0x3a6454, .75f); return s.Stain(Both(Step(Fbm(6, 1177, 6, .62f), .56f, .7f), Fbm(70, 1178, 2), (a, n) => a * (.4f + n)), 0x4a6a58, .75f).Stain(Grime(1179, .5f, .75f), 0x40342c, .6f);
    }
    static Sheet Brass()
    {
        var turn = Comb(FbmXY(6, 150, 1181, 2), Each((x, y) => .5f), 0, 30); var h = Sum((FbmXY(2, 26, 1182, 3), 3), (turn, 2.6f), (Fbm(9, 1183), 5)); var t = Shade(h, .8f, .08f, .07f); var s = Sheet.Of(t, 0x080602, 0x241c08, 0x453610, 0x6b561e, 0x937a35, 0xb79e58, 0xd2bf84); s.Add(Gleam(h, .7f, 26), 0xe2cc84, .24f); return s.Stain(Grime(1184, .42f, .68f), 0x4a3a24, .85f).Stain(Both(Step(Fbm(8, 1185, 6, .62f), .58f, .7f), Fbm(70, 1186, 2), (a, n) => a * (.4f + n)), 0x55684a, .6f).Add(Scratches(260, 26, 1.3f, .9f, 1187), 0xc8b26a, .28f);
    }
    static Sheet RoseGold()
    {
        var way = Fbm(4, 1191, 3); var hair = Comb(White(1192), way, 1.1f, 16); var fold = Bend(Ridge(5, 9, 1193, 3), Fbm(6, 1194), Fbm(6, 1195), 60); var h = Sum((fold, 7), (hair, 5), (Fbm(8, 1196), 7)); var t = Shade(h, .65f, .08f, .06f); var s = Sheet.Of(t, 0x0a0403, 0x2b130f, 0x4f2a21, 0x774739, 0x9d6858, 0xbf8e7c, 0xd7b2a1); s.Add(Gleam(h, .6f, 22), 0xe8bca6, .22f); return s.Stain(Grime(1197, .5f, .74f), 0x4a3230, .7f);
    }
    static Sheet Sterling()
    {
        var (e, id, _, _) = Plates(5, 11, 1201); var hair = Comb(White(1202), Each((x, y) => .5f), 0, 24); var h = Sum((Each(e, a => Smooth(0, 2, a) * 1.8f), 1), (Fbm(6, 1203), 6), (hair, 2.2f)); var t = Shade(h, .7f, .07f, .06f); var sky = Bend(FbmXY(3, 12, 1204, 3), Fbm(5, 1205), Fbm(5, 1206), 40); var s = Sheet.Of(Each((x, y) => { int i = y * S + x; return t[i] * .5f + Smooth(.36f, .64f, sky[i]) * .42f + id[i] * .12f; }), 0x07090d, 0x1e222c, 0x3c4350, 0x646d7b, 0x868f9a, 0xaab1b8, 0xcccfd1); s.Lay(Each(e, a => 1 - Smooth(.2f, 1, a)), 0x050609, .85f); return s.Stain(Grime(1207, .52f, .76f), 0x6a5a48, .55f).Add(Scratches(260, 40, 0, .5f, 1208), 0xd2d8dc, .3f);
    }
    static Sheet Electrum()
    {
        var branch = Spread(.0545f, .062f, 5000, 1211); var h = Sum((branch, 3.4f), (Fbm(13, 1213, 5), 9)); var t = Shade(h, .75f, .1f, .07f); var s = Sheet.Of(t, 0x080702, 0x211e0d, 0x3f3b1d, 0x635d32, 0x8a834f, 0xb0a976, 0xcdc79c); s.Lay(Both(branch, t, (a, l) => a * l), 0xc6be8a, .5f); return s.Stain(Grime(1214, .46f, .7f), 0x5a4a32, .7f).Add(Gleam(h, .7f, 22), 0xdcd6a4, .2f);
    }
    static Sheet Cupronickel()
    {
        // milled: passes of a round cutter, one lying over the last
        const int Nx = 16, Ny = 26; float w = S / (float)Nx, H = S / (float)Ny; var ring = Each((x, y) => { int row = (int)(y / H); float u = (x + (row % 2) * w * .5f) % w - w * .5f, v = y % H + 6, r = MathF.Sqrt(u * u + v * v * 1.3f); return .5f + .5f * MathF.Sin(r * 2.3f); }); var lap = Each((x, y) => y % H < 1 ? 1 : 0); var h = Sum((ring, .9f), (lap, -1.6f), (Fbm(9, 1221), 7), (Fbm(90, 1222, 2), .8f)); var t = Shade(h, .75f, .08f, .06f); var s = Sheet.Of(t, 0x060505, 0x1b1716, 0x342e2b, 0x524945, 0x746963, 0x988c84, 0xb8ada4);
        var worn = Both(Step(Fbm(7, 1223, 6, .62f), .56f, .68f), Fbm(60, 1224, 2), (a, n) => a * Smooth(.3f, .6f, n)); s.Lay(worn, Sheet.Of(t, 0x130805, 0x371c12, 0x663a27, 0x935f45, 0xb68a6c), .8f); return s.Stain(Grime(1225, .48f, .7f), 0x4a4038, .7f).Add(Scratches(200, 26, .8f, 2, 1226), 0xb0a69c, .25f);
    }
    static Sheet Solder()
    {
        var (bx, by) = Warp(7, 1231); var run = Bend(Ridge(26, 5, 1232, 3), bx, by, 40); var h = Sum((run, 7), (Fbm(16, 1233, 4), 7), (Fbm(100, 1234, 2), .6f)); var t = Shade(h, .7f, .09f, .06f); var s = Sheet.Of(t, 0x060708, 0x181b1e, 0x30353a, 0x4e5559, 0x71797c, 0x979fa0, 0xb8bebd); return s.Add(Gleam(h, .7f, 24), 0xc6cecf, .34f).Stain(Grime(1235, .5f, .74f), 0x6a5238, .55f).Lay(Each(Pebbles(260, .8f, 2.6f, 1236, 1).high, p => Smooth(.4f, 1.4f, p)), 0x07080a, .8f);
    }
    static Sheet Wood()
    {
        // boards, each cut from another place of the tree
        const int Rows = 64; int[] foot = new int[S], tall = new int[S], own = new int[S]; { int y = 0, n = 0; while (y < S) { int h_ = Math.Min(7 + (int)(Hash(n, 0, 1241) * 5), S - y); if (S - y - h_ < 6) h_ = S - y; for (int k = 0; k < h_; k++) { foot[y + k] = y; tall[y + k] = h_; own[y + k] = n; } y += h_; n++; } }
        var id = new float[All]; var end = new float[All]; for (int y = 0; y < S; y++) { int row = own[y]; float at0 = Hash(row, 1, 1241) * S; var cuts = new List<float>(); for (float c = 0; c < S - 40; c += 46 + Hash(row, 9 + cuts.Count, 1241) * 70) cuts.Add(c); for (int x = 0; x < S; x++) { float at = (x + at0) % S; int k = cuts.Count - 1; while (cuts[k] > at) k--; float next = k + 1 < cuts.Count ? cuts[k + 1] : S; id[y * S + x] = Hash(row, 100 + k, 1242); end[y * S + x] = Math.Min(at - cuts[k], next - at); } }
        var bend = Fbm(5, 1243, 3); var ring = Each((x, y) => { int i = y * S + x; float q = id[i] * 700, v = y - foot[y]; float g = At(bend, x * .5f * 2 + q, y * 3 + q) * 26 + v * (.9f + id[i]); return .5f + .5f * MathF.Sin(g * 1.5f); }); var fibre = Comb(White(1244), Each((x, y) => .5f), 0, 14); var gap = Each((x, y) => { int i = y * S + x; int v = y - foot[y]; return v == 0 || end[i] < 1 ? 1 : 0; });
        var h = Each((x, y) => { int i = y * S + x; int v = y - foot[y]; float round = Math.Min(v, tall[y] - 1 - v); return Smooth(0, 2, round) * 1.6f + (fibre[i] - .5f) * 7 + ring[i] * .5f + id[i] * 1.4f; }); var split = Scratches(130, 44, 0, .03f, 1245); h = Both(h, split, (a, c) => a - c * 2.4f); var t = Shade(h, .75f, .1f, .07f); var rot = Both(Step(Fbm(6, 1246, 6, .6f), .5f, .7f), fibre, (a, f) => a * (.4f + f));
        var s = Sheet.Of(Each((x, y) => { int i = y * S + x; return t[i] * (.66f + .5f * id[i]) + (ring[i] - .5f) * .09f; }), 0x060403, 0x170f0a, 0x2b1d13, 0x422e1f, 0x5b4330, 0x775c44, 0x927659); s.Stain(Each(id, v => v * 7.7f % 1 > .6f ? 1 : 0), 0x5c5a58, .35f).Stain(rot, 0x3a3a36, .85f); s.Lay(split, 0x040302, .75f).Lay(gap, 0x040302, .92f); var nail = Each((x, y) => { int i = y * S + x; int v = y - foot[y]; return end[i] >= 2 && end[i] < 4 && (v == tall[y] / 2 || v == tall[y] / 2 + 1) ? 1 : 0; }); s.Lay(nail, 0x15110f, .9f); return s.Stain(Both(Runs(nail, .9f, 1247), nail, (a, n) => a * (1 - n)), 0x57301c, .7f);
    }
    static Sheet Glass()
    {
        var wave = Fbm(4, 1251, 3); var smear = Comb(Fbm(40, 1252, 3), Fbm(3, 1253, 2), .5f, 18, .12f); var grime = Both(Step(Fbm(6, 1254, 6, .62f), .48f, .74f), Fbm(90, 1255, 2), (a, n) => a * (.4f + n)); var glance = Each((x, y) => { float k = (x + y + (wave[y * S + x] - .5f) * 26) / 512f % 1 * 5 % 1; return Smooth(.42f, .47f, k) * Smooth(.56f, .52f, k) * .8f + Smooth(.6f, .62f, k) * Smooth(.66f, .64f, k) * .5f; }); var s = Sheet.Of(Each((x, y) => { int i = y * S + x; return .22f + (wave[i] - .5f) * .3f + (smear[i] - .5f) * .8f + .1f; }), 0x0a1312, 0x182826, 0x2a403d, 0x416059, 0x62867d, 0x93b0a6);
        s.Add(glance, 0x6d9088, .3f).Stain(grime, 0x5a5646, .75f); var (drop, _) = Pebbles(500, .7f, 2, 1256, 1); s.Add(Each((x, y) => drop[y * S + x] > .3f ? Light0(drop, x, y) : 0), 0x9ab8b0, .4f); return s.Add(Scratches(150, 26, .9f, 1.2f, 1257), 0xa8c4bc, .24f);
    }
}
