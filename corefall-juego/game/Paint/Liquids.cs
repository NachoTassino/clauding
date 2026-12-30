using System;
using System.Collections.Generic;
using Core;
using static Brush;

// The recipes of what pours: liquids, powders and gases
public static partial class Textures
{
    // a skin that sets over what burns, and breaks as it moves: plates of so many across, the fire between them, and its light on their edges
    static Sheet Crust(int nx, int ny, int seed, float open, uint[] skin, uint[] fire, float bend = 30)
    {
        var (bx, by) = Warp(8, seed); var c = Stones(nx, ny, seed + 1, 1, bx, by, bend); var d = Stones(nx * 3, ny * 3, seed + 4, 1, by, bx, bend * .5f); var thick = Fbm(6, seed + 7, 5); var rough = Fbm(26, seed + 8, 4); var h = Each((x, y) => { int i = y * S + x; return Smooth(0, 5, c.edge[i]) * 3.4f + Math.Min(1, d.edge[i]) * .9f + c.id[i] * 1.4f + rough[i] * 5; }); var t = Shade(h, .7f, .09f, .06f);
        var gap = Each((x, y) => { int i = y * S + x; float w = open * (.35f + 1.6f * (1 - thick[i])), e = c.edge[i]; return Math.Max(1 - Smooth(w * .55f, w * 1.5f, e), (1 - Smooth(.2f, .9f, d.edge[i])) * Smooth(.56f, .4f, thick[i]) * .75f); }); var glow = Blur(gap, 4); var wide = Blur(gap, 11);
        var s = Sheet.Of(t, skin); s.Add(Each((x, y) => { int i = y * S + x; return (glow[i] * .7f + wide[i] * .5f) * (.4f + t[i]); }), fire[1], 1); var heart = Blur(gap, 1); return s.Lay(gap, Sheet.Of(Each((x, y) => { int i = y * S + x; return Smooth(.1f, 1, heart[i]) * (.62f + .5f * rough[i]); }), fire), .96f);
    }
    static Sheet Lava() => Crust(17, 24, 1301, 1.9f, new uint[] { 0x050303, 0x120a08, 0x22130e, 0x361d14, 0x4e2c1e, 0x6a4230 }, new uint[] { 0x3a0c04, 0x8a2408, 0xcc4a10, 0xf08a2c, 0xfad07a });
    static uint Dim(uint c, float by) => (uint)((c >> 16) * by) << 16 | (uint)((c >> 8 & 255) * by) << 8 | (uint)((c & 255) * by);
    // a metal, molten: by its colour when it glows. The skin of it slides, and is drawn out
    static Func<Sheet> Melt(int seed, uint mid, uint hot, uint cold) => () => Crust(9, 46, seed, 1.35f, new[] { Dim(cold, .12f), Dim(cold, .3f), Dim(cold, .5f), Dim(cold, .75f), cold, Dim(hot, .6f) }, new[] { Dim(mid, .2f), Dim(mid, .42f), Dim(mid, .7f), mid, hot }, 36);

    // what lies still: depth, light broken on the way down, and what floats in it
    static Sheet Still(int seed, float light, uint[] ramp, uint shine, uint mote, int motes)
    {
        var (bx, by) = Warp(5, seed); var deep = Bend(FbmXY(4, 8, seed + 1, 5), bx, by, 70); var net = Sum((Lines(Bend(FbmXY(12, 22, seed + 2, 2), bx, by, 26), 1.6f), .6f), (Lines(Bend(FbmXY(15, 26, seed + 3, 2), by, bx, 30), 1.4f), .5f)); net = Both(Blur(net, 1), deep, (a, d) => a * Smooth(.4f, .75f, d)); var s = Sheet.Of(Each(deep, v => .04f + v * .92f), ramp); s.Add(net, shine, light); var bits = Pebbles(motes, .5f, 1.5f, seed + 5, 1).high; return s.Lay(Each(bits, b => b > .2f ? 1 : 0), mote, .5f);
    }
    static Sheet Water() => Still(1401, .34f, new uint[] { 0x0a1517, 0x122123, 0x1a3031, 0x254141, 0x345554, 0x4a6e6a }, 0x5c8a84, 0x6c7a68, 260);
    static Sheet Brine() => Still(1411, .26f, new uint[] { 0x101714, 0x1a2520, 0x26352d, 0x354739, 0x4a5e4d, 0x67796a }, 0x7c927e, 0xa8a898, 900);
    static Sheet Oil()
    {
        var (bx, by) = Warp(4, 1421, 5); var flow = Bend(FbmXY(3, 6, 1422, 5), bx, by, 130); var film = Each(flow, v => .5f + .5f * MathF.Sin(v * 34)); var where = Step(Fbm(5, 1423), .48f, .7f); var s = Sheet.Of(Each((x, y) => { int i = y * S + x; return flow[i] * .8f + film[i] * .14f; }), 0x050403, 0x0e0a06, 0x1a140a, 0x292010, 0x3a2f18, 0x50421f); s.Add(Both(Step(film, .7f, 1), where, (a, b) => a * b), 0x3d2c4c, .5f); s.Add(Both(Step(Turned(film), .75f, 1), where, (a, b) => a * b), 0x1f3f38, .45f); return s.Add(Both(Lines(flow, 1.2f), where, (a, b) => a * b), 0x7a6a48, .25f);
    }
    static Sheet Acid()
    {
        var s = Still(1431, .3f, new uint[] { 0x131a06, 0x212b0a, 0x323f10, 0x475718, 0x617226, 0x82923f }, 0x98a856, 0x2a3608, 200); var bub = Pebbles(420, .8f, 3.6f, 1436, 1).high; return s.Lay(Each(bub, b => Smooth(.3f, .9f, b) * .5f), 0x1c2806).Add(Each((x, y) => bub[y * S + x] > .3f ? Light0(bub, x, y) : 0), 0xc4d670, .7f);
    }
    static Sheet Molecular()
    {
        var (bx, by) = Warp(5, 1441, 4); var fold = Bend(FbmXY(6, 12, 1442, 4), bx, by, 70); var h = Each(fold, v => v * 16 + MathF.Sin(v * 40) * .9f); var t = Shade(h, .5f, .06f, .04f); var s = Sheet.Of(t, 0x1a1304, 0x352807, 0x54420b, 0x755e12, 0x957d25, 0xb7a14c); s.Add(Gleam(h, .5f, 22), 0xd9c87a, .28f); return s.Lay(Each(Pebbles(260, .7f, 2.8f, 1443, 1).high, b => b > .3f ? .5f : 0), 0x2a2006);
    }
    // thick and dark, with clots in it, and light only where it folds
    static Sheet Blood()
    {
        var s = Still(1481, .22f, new uint[] { 0x140204, 0x260508, 0x3c080c, 0x560c10, 0x721216, 0x8e1c1e }, 0xa8302c, 0x1c0306, 240); return s.Lay(Each(Pebbles(300, .8f, 3.4f, 1486, 1).high, b => b > .3f ? .4f : 0), 0x20040a);
    }
    static Sheet Freezing()
    {
        var s = Still(1451, .34f, new uint[] { 0x071f28, 0x0d323d, 0x164853, 0x246069, 0x3b7f84, 0x66a3a3 }, 0x9ecac6, 0xc4dcd8, 420); var needle = Scratches(500, 11, .5f, 6.2f, 1456); return s.Add(Both(needle, Step(Fbm(7, 1457), .5f, .68f), (a, b) => a * b), 0xb4d6d2, .5f);
    }
    static Sheet Cement()
    {
        var (bx, by) = Warp(6, 1461); var flow = Bend(FbmXY(4, 11, 1462, 5), bx, by, 60); var grit = Pebbles(3800, .5f, 1.9f, 1463).high; var h = Sum((flow, 12), (Fbm(100, 1464, 2), 1.6f), (grit, .35f)); return Sheet.Of(Shade(h, .7f, .08f, .06f), 0x1c1c1a, 0x31302d, 0x474642, 0x5e5c56, 0x75726b, 0x8f8b82).Stain(Step(flow, .52f, .72f), 0x5c5850, .5f);
    }
    static Sheet Mercury()
    {
        var (bx, by) = Warp(4, 1471, 4); var swell = Bend(FbmXY(4, 11, 1472, 3), bx, by, 90); var h = Each(swell, v => v * 30); var g = Gleam(h, .42f, 9); var sky = Each(swell, v => .5f + .5f * MathF.Sin(v * 11)); return Sheet.Of(Each((x, y) => { int i = y * S + x; return sky[i] * sky[i] * .55f + g[i] * .3f; }), 0x07080a, 0x15181c, 0x2a2f35, 0x4a5158, 0x788088, 0xb0b7ba).Add(Gleam(h, .5f, 40), 0xd6dadb, .3f);
    }

    // loose grains: so many sizes of stone thrown one over another until no floor is seen, each of its own shade; and some that are of something else
    static Func<Sheet> Grains(int seed, float least, float most, float odd, uint other, params uint[] ramp) => () =>
    {
        int n = (int)(S / (1.1f + (least + most) * .62f)); var c = Stones(n, (int)(n * 1.12f), seed); var id = c.id; var h = Each((x, y) => { int i = y * S + x; return MathF.Sqrt(Math.Min(c.edge[i], most)) * 1.5f + id[i] * 1.3f; }); var t = Shade(h, .75f, .08f, .05f, 2); var heap = Fbm(9, seed + 1, 5); var s = Sheet.Of(Each((x, y) => { int i = y * S + x; return t[i] * (.62f + .6f * id[i]) + (heap[i] - .5f) * .22f; }), ramp); return s.Lay(Each(id, v => v * 91.7f % 1 < odd ? 1 : 0), Sheet.Of(t, Dim(other, .35f), Dim(other, .7f), other, Dim(other, 1)), .85f);
    };
    // a gas: rolls of it, thicker and thinner, in few tones
    static Func<Sheet> Fume(int seed, uint thin, uint mid, uint thick) => () => { var (bx, by) = Warp(6, seed, 5); var roll = Bend(Fbm(7, seed + 1, 6, .55f), bx, by, 100); var h = Each(roll, v => v * 22); var l = Light(h, .35f); return Sheet.Of(Each((x, y) => { int i = y * S + x; return Smooth(.2f, .8f, roll[i]) * .6f + (l[i] - .3f) * .6f; }), Dim(thin, .7f), thin, mid, thick); };

    static readonly (Mat m, Func<Sheet> of)[] Poured =
    {
        (Mat.Lava, Lava), (Mat.Water, Water), (Mat.Brine, Brine), (Mat.Oil, Oil), (Mat.Acid, Acid), (Mat.Molecular, Molecular), (Mat.Freezing, Freezing), (Mat.Cement, Cement), (Mat.Mercury, Mercury), (Mat.Blood, Blood),
        (Mat.Molten, Melt(1501, 0xb8501a, 0xe8a052, 0x4e2a1c)), (Mat.MoltenGlass, Melt(1511, 0x9c5530, 0xd09a70, 0x4a3024)), (Mat.MoltenGold, Melt(1521, 0xb8741c, 0xe6b858, 0x54380f)), (Mat.MoltenSilver, Melt(1531, 0x9c7468, 0xd6bcae, 0x4c4042)), (Mat.MoltenCopper, Melt(1541, 0xb03c18, 0xde8858, 0x4a1e14)),
        (Mat.MoltenTin, Melt(1551, 0x8a7f70, 0xc6bcaa, 0x45423a)), (Mat.MoltenZinc, Melt(1561, 0x76858a, 0xb6c0c0, 0x38444a)), (Mat.MoltenLead, Melt(1571, 0x68605e, 0x9e9690, 0x2c2c32)), (Mat.MoltenNickel, Melt(1581, 0xa87a38, 0xd8b474, 0x4a3a20)), (Mat.MoltenBronze, Melt(1591, 0xa65c1e, 0xd49a54, 0x46290f)), (Mat.MoltenBrass, Melt(1601, 0xac842a, 0xd8bc68, 0x4a3a14)),
        (Mat.MoltenRoseGold, Melt(1611, 0xac6450, 0xdaa28a, 0x4e2a22)), (Mat.MoltenSterling, Melt(1621, 0x928688, 0xccc2be, 0x44424a)), (Mat.MoltenElectrum, Melt(1631, 0xa29648, 0xd2c886, 0x464120)), (Mat.MoltenCupronickel, Melt(1641, 0xa06c50, 0xcea78e, 0x442e26)), (Mat.MoltenSolder, Melt(1651, 0x828281, 0xb8b6b1, 0x36383a)), (Mat.MoltenSteel, Melt(1661, 0xb06434, 0xe4b480, 0x3e2a22)), (Mat.Alloy, Melt(1671, 0x945a30, 0xc89664, 0x3a2418)),
        (Mat.Sand, Grains(1701, .6f, 1.7f, .03f, 0x2e2a26, 0x18120b, 0x382d1f, 0x574731, 0x776246, 0x987f5c, 0xb59c75)), (Mat.Gunpowder, Grains(1703, .6f, 1.6f, .05f, 0x6a6660, 0x060606, 0x121213, 0x212122, 0x333334, 0x4a4947, 0x64625e)), (Mat.Filings, Grains(1705, .6f, 1.9f, .06f, 0x6a3318, 0x07090a, 0x181c1f, 0x2e3438, 0x495054, 0x6c7477, 0x949b9c)), (Mat.Salt, Grains(1707, .6f, 1.8f, .03f, 0x5d564d, 0x3c3934, 0x605c55, 0x827d75, 0xa09b92, 0xb8b3a9, 0xcac6bc)), (Mat.Sodium, Grains(1709, .9f, 2.6f, .03f, 0x3f3a30, 0x262216, 0x453f30, 0x655d49, 0x857b63, 0xa3997e, 0xbab196)),
        (Mat.Thermite, Grains(1711, .6f, 1.6f, .1f, 0x7c807e, 0x0d0504, 0x25100b, 0x401e15, 0x5e3022, 0x7c4634, 0x9a604a)), (Mat.Soil, Grains(1713, .6f, 2.8f, .05f, 0x5f584f, 0x080504, 0x18100b, 0x2b1f16, 0x413023, 0x594434, 0x735b48)), (Mat.Gravel, Grains(1715, 1.1f, 4.6f, .05f, 0x5a3b28, 0x08080a, 0x1a1a1d, 0x313134, 0x4c4b4d, 0x6b6966, 0x8d8982)), (Mat.Ash, Grains(1717, .5f, 1.8f, .06f, 0x121111, 0x141313, 0x2a2928, 0x434240, 0x5c5a57, 0x767370, 0x8f8b86)), (Mat.Snow, Grains(1719, .7f, 2.2f, .02f, 0x62808e, 0x4c626e, 0x6e858f, 0x90a5ab, 0xadbec0, 0xc4d0cf, 0xd6dedb)), (Mat.Sulphur, Grains(1721, .7f, 2.2f, .04f, 0x37300e, 0x1c1804, 0x3e360b, 0x635719, 0x887a2a, 0xaa9c45, 0xc4b86a)), (Mat.Phosphorus, Grains(1723, .6f, 1.9f, .05f, 0x8fb672, 0x2a291b, 0x4c4b35, 0x706e52, 0x928f6f, 0xafac8c, 0xc6c4a6)),
        (Mat.GoldDust, Dust(1731, 0x4a2e0c, 0xa07630, 0xe0bc70)), (Mat.SilverDust, Dust(1733, 0x34373d, 0x858a8e, 0xced0cf)), (Mat.CopperDust, Dust(1735, 0x3a1b10, 0x8c5134, 0xcf946e, .06f, 0x35645a)), (Mat.DiamondDust, Dust(1737, 0x2a484f, 0x6a9091, 0xcfe2de)), (Mat.TinDust, Dust(1739, 0x38392f, 0x7e8072, 0xb6b7a8)), (Mat.ZincDust, Dust(1741, 0x263640, 0x63777f, 0xacbcbe)), (Mat.LeadDust, Dust(1743, 0x14161a, 0x3c4048, 0x7c8186)), (Mat.NickelDust, Dust(1745, 0x322e20, 0x7c7560, 0xc0b8a2)), (Mat.BronzeDust, Dust(1747, 0x281a09, 0x74542b, 0xb7935c, .07f, 0x37584c)), (Mat.BrassDust, Dust(1749, 0x3a2e0d, 0x8a7434, 0xcdbb78)), (Mat.RoseGoldDust, Dust(1751, 0x42221b, 0x92604f, 0xd6aa99)), (Mat.SterlingDust, Dust(1753, 0x343b4a, 0x808a98, 0xd2d7dc)), (Mat.ElectrumDust, Dust(1755, 0x3a361b, 0x857e4c, 0xcdc798)), (Mat.CupronickelDust, Dust(1757, 0x2a231f, 0x6e615a, 0xaa9d94, .07f, 0x7c4a34)), (Mat.SolderDust, Dust(1759, 0x262b2f, 0x666d71, 0xaab0b0)), (Mat.SteelDust, Dust(1761, 0x12171d, 0x43505a, 0x8595a0)), (Mat.SlagDust, Grains(1763, .6f, 2.4f, .09f, 0x6a3218, 0x060504, 0x14100c, 0x272018, 0x3d3226, 0x564838, 0x70604c)), (Mat.FungusDust, Grains(1765, .5f, 1.5f, .05f, 0x4a9480, 0x16130d, 0x2e281d, 0x4b4232, 0x695e48, 0x877a5e, 0xa09274)),
        (Mat.Smoke, Fume(1801, 0x1d1c1c, 0x302f2e, 0x4a4846)), (Mat.Steam, Fume(1803, 0x5a6569, 0x7f8a8d, 0xa9b2b2)), (Mat.Fumes, Fume(1805, 0x3c411c, 0x59602c, 0x7c8346)), (Mat.Oxygen, Fume(1807, 0x283b4b, 0x3a5266, 0x567084)), (Mat.Heavy, Fume(1809, 0x28231c, 0x3b342b, 0x554b3e)), (Mat.AcidVapour, Fume(1811, 0x4a5522, 0x6c7a35, 0x95a253)), (Mat.FungusGas, Fume(1813, 0x2f3c32, 0x46574a, 0x64776a)), (Mat.Pollen, Fume(1815, 0xa8823c, 0xd9b45a, 0xf4dc9a)),
    };
    static Func<Sheet> Dust(int seed, uint dark, uint mid, uint light, float odd = .05f, uint other = 0) => Grains(seed, .55f, 1.6f, odd, other == 0 ? light : other, Dim(dark, .4f), dark, Between(dark, mid), mid, Between(mid, light), light);
    static uint Between(uint a, uint b) => (a >> 16) + (b >> 16) >> 1 << 16 | (a >> 8 & 255) + (b >> 8 & 255) >> 1 << 8 | (a & 255) + (b & 255) >> 1;
}
