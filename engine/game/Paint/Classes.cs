using System;
using System.Collections.Generic;
using static Brush;

// The recipes of the four kinds of place that come after the first level: the abyss, flesh, the ancients and the nests. What each one is: CLASES.md
public static partial class Textures
{
    // by name, until each is a material of its own: `--paint <folder> EyeBasalt,Hatchery`
    public static readonly Dictionary<string, Func<Sheet>> Classes = new Dictionary<string, Func<Sheet>>
    {
        ["EyeBasalt"] = () => EyeBasalt(false), ["EyeBasaltOpen"] = () => EyeBasalt(true), ["Lightless"] = Lightless, ["Folded"] = Folded, ["Singing"] = Singing, ["VoidGlass"] = VoidGlass, ["StarIron"] = StarIron,
        ["LivingRock"] = LivingRock, ["Muscle"] = Muscle, ["Bone"] = Bone, ["Fat"] = Fat, ["Cartilage"] = Cartilage, ["Skin"] = Skin,
        ["Temple"] = Temple, ["Sacred"] = Sacred, ["Rune"] = () => Rune(false), ["RuneLit"] = () => Rune(true), ["Procession"] = Procession, ["Jade"] = Jade, ["Hover"] = Hover,
        ["Hatchery"] = Hatchery, ["Chitin"] = Chitin, ["Mud"] = Mud, ["Silk"] = Silk, ["Nacre"] = Nacre, ["Guano"] = Guano,
        ["Ichor"] = Ichor, ["Void"] = VoidLiquid, ["LiquidLight"] = LiquidLight, ["Veil"] = Veil,
        ["Lymph"] = Lymph, ["Bile"] = Bile, ["Tallow"] = Tallow, ["OldBlood"] = OldBlood, ["Marrow"] = Marrow, ["Gastric"] = Gastric,
        ["Holy"] = Holy, ["LiveGold"] = LiveGold, ["Ink"] = Ink, ["Votive"] = Votive, ["SlowAmber"] = SlowAmber,
        ["Brood"] = Brood, ["Moult"] = Moult, ["Hemolymph"] = Hemolymph, ["Spit"] = Spit, ["Pheromone"] = Pheromone, ["Venom"] = Venom,
    };

    static float[] At_(Func<int, float> f) => Each((x, y) => f(y * S + x));
    static float[] Seam(Cut c, float from, float to) => Each(c.edge, e => 1 - Smooth(from, to, e));
    static float Frac(float v) => v - MathF.Floor(v);

    // ---- the abyss
    // columns of basalt, and in crowds here and there, small eyes of all sizes under lids of the same stone
    static Sheet EyeBasalt(bool open)
    {
        var (bx, by) = Warp(6, 3001); var c = Stones(9, 12, 3002, .8f, bx, by, 22); var chip = Stones(48, 62, 3005, 1, bx, by, 18); var fine = Fbm(60, 3008, 3); var crowd = Fbm(6, 3012, 2);
        // each point by the eye it belongs to: across and up from its heart, in cells, and how large it is; 0: none
        var dx = new float[All]; var dy = new float[All]; var size = new float[All]; var dice = new Random(3013); var eyes = new List<(float x, float y, float r)>();
        for (int k = 0; k < 6000; k++)
        {
            float x = dice.Next(S), y = dice.Next(S), r = 3.6f + 5.4f * MathF.Pow((float)dice.NextDouble(), 2.2f); if (crowd[(int)y * S + (int)x] < .53f) continue; static float Round(float d) { d = MathF.Abs(d); return Math.Min(d, S - d); }
            if (eyes.Exists(e => { float a = Round(e.x - x), b = Round(e.y - y) * 1.5f, far = (e.r + r) * 1.12f + 1.5f; return a * a + b * b < far * far; })) continue; eyes.Add((x, y, r)); int R = (int)(r * 1.7f) + 1;
            for (int v = -R; v <= R; v++) for (int u = -R; u <= R; u++) { int i = ((int)y + v & M) * S + ((int)x + u & M); if (size[i] > 0 && Within(u, v, r) < Within(dx[i], dy[i], size[i])) continue; dx[i] = u; dy[i] = v; size[i] = r; }
        }
        static float Within(float u, float v, float r) => 1 - u * u / r / r - MathF.Abs(v) / (r * .62f);
        var inside = At_(i => size[i] > 0 ? Within(dx[i], dy[i], size[i]) : -9); float Lid(int i) { float r = size[i], u = dx[i] / r; return dy[i] + r * .14f * (1 - u * u); } float Far(int i) => MathF.Sqrt(dx[i] * dx[i] + dy[i] * dy[i]) / size[i];
        var h = At_(i => { float e = inside[i], b = c.id[i] * 5 + Smooth(0, 4, c.edge[i] + Smooth(-1.6f, -.5f, e) * 9) * 4 + (chip.id[i] - .5f) * 1.5f * Smooth(-.3f, -1.2f, e) + fine[i] * 2.4f; if (e < -1.4f) return b; b += Smooth(-1, .05f, e) * 2.2f; if (e > 0) b += MathF.Sqrt(e) * (open ? .8f : 2) - (open ? 1.4f : 2 * MathF.Exp(-Lid(i) * Lid(i) * 1.6f)); return b; });
        var t = Shade(h, .8f, .085f, .1f); var s = Sheet.Of(Each(t, v => v * .9f), 0x050508, 0x100f18, 0x1d1b2a, 0x2e2b3e, 0x443f56, 0x625d74, 0x88829a);
        s.Stain(Step(Fbm(5, 3010), .5f, .72f), 0x4a7480, .6f).Lay(At_(i => (1 - Smooth(.3f, 1.5f, c.edge[i])) * Smooth(-.4f, -1.2f, inside[i])), 0x020204, .9f).Lay(At_(i => inside[i] > 0 && !open ? MathF.Exp(-Lid(i) * Lid(i) * 2.2f) : 0), 0x020103, .95f);
        if (!open) return s;
        var white = Sheet.Of(At_(i => size[i] > 0 ? .95f - Far(i) * .7f : 0), 0x2a2434, 0x6c6878, 0xb0aca8, 0xd8d6c6); white.Lay(At_(i => size[i] > 0 ? Smooth(.56f, .44f, Far(i)) : 0), Sheet.Of(At_(i => size[i] > 0 ? .4f + Smooth(.15f, .5f, Far(i)) * .55f : 0), 0x04211f, 0x0c5450, 0x24a094, 0x9cf0dc)); white.Lay(At_(i => size[i] > 0 && MathF.Abs(dx[i]) < Math.Max(.6f, size[i] * .13f) && MathF.Abs(dy[i]) < size[i] * .42f ? 1 : 0), 0x020204);
        return s.Lay(At_(i => Smooth(.02f, .22f, inside[i])), white).Lay(At_(i => inside[i] > -1 ? MathF.Exp(-MathF.Pow(inside[i] * 7, 2)) : 0), 0x040308, .85f);
    }
    // so dark that only its edges are seen
    static Sheet Lightless()
    {
        var (bx, by) = Warp(6, 3021); var c = Stones(11, 14, 3022, 1, bx, by, 40); var d = Stones(34, 44, 3025, 1, by, bx, 20); var h = Sum((Faces(c, .45f, 7), 1), (Faces(d, .3f, 1.6f), .6f)); var l = Light(h, 1); var some = Fbm(7, 3028);
        var s = Sheet.Of(Each(l, v => v * v), 0x000000, 0x010102, 0x030306, 0x07060d); s.Add(At_(i => MathF.Exp(-MathF.Pow((c.edge[i] - 1.1f) * 1.3f, 2)) * Smooth(.4f, .8f, l[i]) * Smooth(.38f, .62f, some[i])), 0x7a48d0, .95f); s.Add(At_(i => MathF.Exp(-c.edge[i] * .38f) * Smooth(.5f, .8f, l[i])), 0x2a1650, .5f); return s.Lay(Seam(c, .1f, .8f), 0x000000);
    }
    // beds folded over themselves, and cut in pieces that no longer follow one another
    static Sheet Folded()
    {
        var (bx, by) = Warp(5, 3041, 4); var c = Stones(4, 5, 3042, 1, bx, by, 60); var f1 = Fbm(4, 3045, 3); var f2 = Fbm(9, 3046, 3); var fine = Fbm(80, 3047, 2);
        var bed = At_(i => { float a = c.id[i] * 47 % 6.283f, w = (f1[i] - .5f) * 150 + (f2[i] - .5f) * 34; float across = c.dx[i] * MathF.Cos(a) + c.dy[i] * MathF.Sin(a), along = c.dy[i] * MathF.Cos(a) - c.dx[i] * MathF.Sin(a); return (across + w + MathF.Abs(Frac(along / 58 + c.id[i]) - .5f) * 52) / 7.5f; });
        var h = At_(i => { float n = MathF.Floor(bed[i]), k = bed[i] - n; return Hash((int)n, 3, 3048) * 5 + Smooth(0, .3f, k) * 2 - Smooth(.8f, 1, k) * 1.6f + fine[i] * 1.8f + c.id[i] * 4; }); var t = Shade(h, .75f, .1f, .1f);
        var s = Sheet.Of(At_(i => t[i] * (.62f + .55f * Hash((int)MathF.Floor(bed[i]), 7, 3049))), 0x05070a, 0x10151c, 0x202833, 0x343f4d, 0x4f5c6a, 0x727f8a, 0x9da6aa); s.Stain(At_(i => Hash((int)MathF.Floor(bed[i]), 9, 3050) > .72f ? 1 : 0), 0x7a62a0, .75f).Stain(At_(i => Hash((int)MathF.Floor(bed[i]), 9, 3050) < .16f ? 1 : 0), 0x3c8c8c, .6f);
        s.Lay(At_(i => { float k = Frac(bed[i]); return Smooth(.1f, 0, k) + Smooth(.93f, 1, k) * .6f; }), 0x05060a, .7f); return s.Lay(Seam(c, .4f, 1.8f), 0x020306, .9f);
    }
    // pale and thin walled, bored through as flutes are
    static Sheet Singing()
    {
        var (bx, by) = Warp(7, 3061); var wind = Comb(White(3062), Fbm(3, 3063, 2), .28f, 12, .0f); var (big, _) = Pebbles(95, 4, 12, 3064, .8f); var (small, _) = Pebbles(520, 1.2f, 3.6f, 3065, .9f); var soft = Fbm(9, 3066, 5);
        var hole = At_(i => Math.Max(big[i] > .4f ? Math.Min(1, big[i] * .4f) : 0, small[i] > .4f ? Math.Min(1, small[i] * .7f) : 0)); var lip = Both(Blur(hole, 2), hole, (a, b) => Math.Max(0, a - b)); var h = At_(i => wind[i] * 10 + soft[i] * 12 - hole[i] * 9 + lip[i] * 3); var t = Shade(h, .7f, .08f, .08f, 4);
        var s = Sheet.Of(t, 0x0d0e14, 0x2a2b35, 0x4b4c56, 0x71717a, 0x98969a, 0xbbb7b4, 0xdad5cb); s.Stain(Step(Fbm(5, 3067), .48f, .7f), 0x587a80, .6f).Stain(Step(soft, .58f, .76f), 0x74608a, .5f); s.Lay(Each(hole, v => Smooth(.3f, .85f, v)), 0x040408, .97f); return s.Add(Both(Blur(hole, 5), hole, (a, b) => a * (1 - b)), 0x243a48, .35f).Add(Each(lip, v => v * v), 0xb8b2b0, .4f);
    }
    static Sheet VoidGlass()
    {
        var (bx, by) = Warp(5, 3081); var c = Stones(10, 13, 3082, 1, bx, by, 44); var far = Bend(Fbm(4, 3085, 6), bx, by, 90); var h = At_(i => { float a = c.id[i] * 33 % 6.283f, px = c.dx[i] + MathF.Cos(a) * 26, py = c.dy[i] + MathF.Sin(a) * 26, d = MathF.Sqrt(px * px + py * py); return c.id[i] * 6 + MathF.Sin(d * .5f) * .5f * Smooth(8, 50, d) - d * .05f; }); var l = Light(h, .8f); var star = White(3086); var big = White(3087);
        var s = Sheet.Of(At_(i => far[i] * .85f + (l[i] - .5f) * .35f), 0x020309, 0x040819, 0x0a1230, 0x141d4a, 0x283068, 0x4a4590); s.Add(Both(Step(far, .55f, .8f), Fbm(12, 3088), (a, b) => a * b), 0x2c7a88, .55f);
        s.Add(At_(i => star[i] > .9945f ? (star[i] - .9945f) * 180 * (.4f + far[i]) : 0), 0xc8d8ff, 1); var bright = At_(i => big[i] > .99965f ? 1 : 0); s.Add(Blur(bright, 1), 0x90b8ff, 5).Add(bright, 0xffffff, 1);
        s.Add(At_(i => MathF.Exp(-MathF.Pow((c.edge[i] - 1.4f) * 1.1f, 2)) * Smooth(.45f, .75f, l[i])), 0x8ea2e0, .75f).Lay(Seam(c, .1f, .9f), 0x010106, .9f); return s.Add(Gleam(h, 1.1f, 20), 0x7a90d8, .32f);
    }
    // iron that cooled for a million years: plates that cross three ways
    static Sheet StarIron()
    {
        var g = Stones(5, 6, 3101, 1, Fbm(5, 3102), Fbm(5, 3103), 16); var n = Fbm(10, 3104, 3); var pick = Fbm(9, 3105, 2); var pick2 = Fbm(8, 3106, 2); var fine = Fbm(100, 3107, 2);
        (float edge, float id) Blade(int i, float a, float wide, int k) { float v = (g.dx[i] * MathF.Cos(a) + g.dy[i] * MathF.Sin(a) + (n[i] - .5f) * 1.2f) / wide, m = MathF.Floor(v), f = v - m; return (Math.Min(f, 1 - f) * wide, Hash((int)m, k, 3108)); }
        var e = new float[All]; var id = new float[All]; for (int i = 0; i < All; i++) { float a = g.id[i] * 21 % 3.14f; int k = pick[i] > .56f ? 0 : pick2[i] > .52f ? 1 : 2; var b = Blade(i, a + k * 1.0472f, 7 + k * 2, k); (e[i], id[i]) = b; }
        var h = At_(i => Smooth(0, 1.6f, e[i]) * 1.8f + id[i] * 3 + fine[i] * .8f); var t = Shade(h, .8f, .1f, .1f); var s = Sheet.Of(At_(i => t[i] * (.6f + .6f * id[i])), 0x06070a, 0x15171e, 0x2a2d37, 0x454955, 0x686c78, 0x9296a0, 0xc2c4c8); s.Stain(Each(id, v => v > .7f ? 1 : 0), 0x7c62b8, .7f); s.Add(At_(i => Smooth(1, .2f, e[i])), 0x3a2470, .5f).Lay(Seam(g, .3f, 1.3f), 0x040308, .85f); return s.Add(Gleam(h, 1, 24), 0xc8c0e8, .35f);
    }

    // ---- flesh
    static float[] Veins(int many, float length, float wide, int seed) => Blur(Cracks(many, length, wide, seed, .09f, .022f), 1);
    static Sheet LivingRock()
    {
        var (bx, by) = Warp(7, 3201); var c = Stones(13, 16, 3202, 1, bx, by, 34); var d = Stones(46, 58, 3205, 1, by, bx, 18); var v = Veins(26, 230, 2.1f, 3208); var w = Veins(46, 100, .9f, 3209); var fine = Fbm(66, 3210, 3);
        var h = At_(i => MathF.Sqrt(Math.Min(c.edge[i], 14)) * 3 + Smooth(0, 2, d.edge[i]) * 1.3f + d.id[i] * 1.2f + fine[i] * 2.6f + v[i] * 4 + w[i] * 1.6f); var t = Shade(h, .7f, .085f, .09f); var s = Sheet.Of(t, 0x0a0506, 0x231416, 0x432a2b, 0x674645, 0x8b6661, 0xad8a80, 0xcdb0a2); s.Stain(Step(Fbm(6, 3211), .5f, .7f), 0x6c7078, .65f);
        s.Lay(Seam(c, .3f, 2.4f), 0x35090d, .85f); s.Lay(Each(w, a => Smooth(.1f, .6f, a)), Sheet.Of(t, 0x2a060a, 0x64141a, 0x9a2c2c), .75f); s.Lay(Each(v, a => Smooth(.1f, .5f, a)), Sheet.Of(Light(Each(v, a => a * 5), 1), 0x2c0408, 0x7a1016, 0xb82a26, 0xf07058), .95f); return s.Add(Both(Blur(v, 4), v, (a, b) => a * (1 - b)), 0x6a1410, .45f).Add(Gleam(h, .8f, 26), 0xf0c0b0, .22f);
    }
    static Sheet Muscle()
    {
        var way = Fbm(3, 3221, 2); var (bx, by) = Warp(4, 3222, 3); var c = Stones(5, 26, 3223, 1, bx, by, 70, 1); var fibre = Each(Blur(Comb(White(3226), way, .34f, 22), 1), v => .5f + (v - .5f) * 2.2f); var thick = Comb(Fbm(80, 3227, 1), way, .34f, 12); var h = At_(i => MathF.Sqrt(Math.Min(c.edge[i], 10)) * 3.4f + fibre[i] * 13 + thick[i] * 6); var t = Shade(h, .7f, .07f, .06f);
        var s = Sheet.Of(At_(i => t[i] * (.8f + .3f * c.id[i])), 0x0e0204, 0x2c070b, 0x541015, 0x7e1e20, 0xa63a34, 0xc86654, 0xe49c80); s.Lay(Both(Seam(c, .4f, 2.2f), Fbm(12, 3228), (a, b) => a * Smooth(.36f, .6f, b)), Sheet.Of(t, 0x3a1a1a, 0x9a7468, 0xdcc4ae), .85f); s.Lay(Each(Veins(12, 120, .9f, 3229), a => Smooth(.15f, .6f, a)), 0x2c1830, .7f); return s.Add(Gleam(h, .8f, 26), 0xffc8b0, .4f);
    }
    static Sheet Bone()
    {
        var (bx, by) = Warp(5, 3241); var (hole, _) = Pebbles(5200, 1.1f, 5.2f, 3243, .72f); var where = Step(Bend(Fbm(5, 3244, 5), bx, by, 50), .44f, .6f); var fine = Fbm(90, 3246, 2); var soft = Fbm(7, 3245, 4); var grain = Comb(White(3242), Fbm(2, 3250, 2), .16f, 14, .22f); var pit = At_(i => hole[i] > .3f ? Math.Min(1, hole[i] * .55f) * where[i] : 0); var crack = Cracks(16, 150, .9f, 3247, .07f, .02f);
        var h = At_(i => soft[i] * 22 + grain[i] * 5 + fine[i] * 1.2f - pit[i] * 5.5f - crack[i] * 3); var t = Shade(h, .7f, .085f, .09f); var s = Sheet.Of(Each(t, v => v * 1.12f + .05f), 0x120e0b, 0x372c22, 0x685a48, 0x9a8c76, 0xc4b8a0, 0xe0d6c0, 0xf4eddb); s.Stain(Step(Fbm(6, 3248), .54f, .76f), 0x86644c, .32f).Stain(where, 0x8c6460, .3f); s.Lay(Each(pit, v => Smooth(.3f, .95f, v)), 0x240c0c, .94f); return s.Lay(crack, 0x20140e, .85f).Add(Gleam(h, .5f, 24), 0xfff4dc, .14f);
    }
    static Sheet Fat()
    {
        var (bx, by) = Warp(8, 3261); var c = Stones(17, 21, 3262, .9f, bx, by, 24); var d = Stones(48, 60, 3264, .9f, by, bx, 14); var g = Stones(5, 6, 3265, 1, bx, by, 50); var h = Blur(At_(i => Smooth(0, 9, c.edge[i]) * 9 + Smooth(0, 3.6f, d.edge[i]) * 2.6f + Smooth(0, 5, g.edge[i]) * 5), 1); var t = Shade(h, .5f, .055f, .02f); var v = Veins(22, 120, .9f, 3268);
        var s = Sheet.Of(At_(i => t[i] * (.9f + .16f * d.id[i])), 0x3a2018, 0x7c5438, 0xac8658, 0xcaac78, 0xdcc698, 0xeadcb6, 0xf6eed4); s.Lay(Seam(c, .2f, 1.8f), 0x9a5c4c, .5f).Lay(Seam(g, .6f, 3), 0xc89a8c, .8f).Lay(Each(v, a => Smooth(.15f, .6f, a)), 0x8e2c28, .75f); return s.Add(Gleam(h, .7f, 40), 0xfffaf0, .3f);
    }
    static Sheet Cartilage()
    {
        var (bx, by) = Warp(5, 3281); var deep = Bend(Fbm(5, 3282, 5), bx, by, 70); var (cell, _) = Pebbles(1100, 1.5f, 4.2f, 3286, .62f); var cord = Comb(White(3287), Fbm(3, 3288, 2), .5f, 14); var h = At_(i => deep[i] * 20 + cord[i] * 4 + (cell[i] > .3f ? -1.2f : 0)); var l = Light(h, .7f);
        var s = Sheet.Of(At_(i => deep[i] * .55f + l[i] * .45f), 0x2c323c, 0x565e6a, 0x848c98, 0xa8b0b8, 0xc8ced0, 0xe6e8e4); s.Lay(At_(i => cell[i] > .3f ? .4f : 0), 0x5a7884).Lay(At_(i => cell[i] > 1.3f ? .75f : 0), 0x34505e); s.Stain(Step(Fbm(6, 3289), .54f, .74f), 0xa86c78, .7f); return s.Add(Gleam(h, .5f, 36), 0xffffff, .3f);
    }
    static Sheet Skin()
    {
        var (bx, by) = Warp(9, 3301); var c = Stones(74, 58, 3302, 1, bx, by, 16); var fold = Bend(Ridge(3, 11, 3305, 3), bx, by, 60); var hair = Scratches(300, 26, 4.3f, 1.1f, 3306); var (mole, _) = Pebbles(26, 1.6f, 4, 3307, .95f); var under = Blur(Cracks(18, 190, 1.8f, 3308, .2f, .04f), 2); var pore = White(3309);
        var h = At_(i => Smooth(0, 1.5f, c.edge[i]) * .55f + Smooth(.4f, .95f, fold[i]) * 8 + bx[i] * 9 + (mole[i] > .3f ? mole[i] : 0)); var t = Shade(h, .7f, .07f, .06f, 5); var s = Sheet.Of(Each(t, v => v * .95f), 0x1c0c0a, 0x4a2820, 0x7e4e3e, 0xa87460, 0xc89a82, 0xe0bca2, 0xf2dac4); s.Stain(Step(Fbm(5, 3310), .48f, .72f), 0x9c5c58, .28f).Stain(under, 0x4a5a90, 1); s.Lay(Each(mole, m => m > .3f ? .8f : 0), Sheet.Of(t, 0x24100c, 0x5a3024, 0x8a5440)); s.Lay(Each(pore, p => p > .985f ? .6f : 0), 0x5a3028); return s.Lay(Each(hair, a => a * 2), 0x120a0a, .95f).Add(Gleam(h, .6f, 26), 0xffe4d0, .16f);
    }

    // ---- the ancients
    // courses of one height, joints that a knife would not enter; one in four carved with a key that never ends
    static Sheet Temple()
    {
        const int H = 32, W = 64; float Along(int x, int y) => (x + (y / H * 37 % 4) * 16) % W; var id = Each((x, y) => Hash((x + (y / H * 37 % 4) * 16) % S / W, y / H, 3401)); bool Carved(int y) => y / H % 4 == 2;
        var e = Each((x, y) => Carved(y) ? Math.Min(y % H, H - 1 - y % H) : Math.Min(Math.Min(Along(x, y), W - 1 - Along(x, y)), Math.Min(y % H, H - 1 - y % H)));
        // the key: a square spiral, in cells of four
        string[] key = { "#######.", "#.....#.", "#.###.#.", "#.#...#.", "#.#####.", "#.......", "########" };
        var cut = Each((x, y) => { if (!Carved(y)) return 0; int v = y % H - 2, u = x % 32 / 4; return v >= 0 && v < 28 && key[v / 4][u] == '#' ? 1 : 0; }); var worn = Fbm(8, 3403, 5); var fine = Fbm(80, 3404, 3); var crack = Cracks(9, 130, 1, 3405, .16f, .03f);
        var h = At_(i => Smooth(0, 2, e[i]) * 2.6f + id[i] * .8f + worn[i] * 5 + fine[i] * 1.4f - cut[i] * 2.4f - crack[i] * 3); var t = Shade(h, .75f, .1f, .1f); var s = Sheet.Of(At_(i => t[i] * (.84f + .24f * id[i])), 0x06080c, 0x151b23, 0x29323d, 0x434e5b, 0x637080, 0x8a96a0, 0xb4bcbe); s.Stain(Step(Fbm(5, 3406), .5f, .72f), 0x6c6452, .5f); s.Lay(Each(cut, a => a * .45f), 0x0a0d14).Lay(Both(cut, Fbm(18, 3407, 3), (a, b) => a * Smooth(.55f, .64f, b)), Sheet.Of(t, 0x3a2808, 0x9a7224, 0xe0b850), .8f); return s.Lay(Each(e, a => 1 - Smooth(.2f, 1.1f, a)), 0x030406, .9f).Lay(crack, 0x030406, .8f);
    }
    // white stone, broken once and joined with gold
    static Sheet Sacred()
    {
        var (bx, by) = Warp(5, 3421, 4); var c = Stones(8, 9, 3422, 1, bx, by, 26); var cloud = Bend(Fbm(6, 3425, 5), bx, by, 70); var fine = Fbm(100, 3426, 2); var gold = Both(Seam(c, .7f, 1.9f), Each(Cracks(14, 90, 1.1f, 3427, .14f, .05f), v => Smooth(.2f, .7f, v)), Math.Max); var h = At_(i => Smooth(0, 5, c.edge[i]) * 2.4f + cloud[i] * 5 + fine[i] * 1 + gold[i] * 1.6f + c.id[i]); var t = Shade(h, .6f, .06f, .07f);
        var s = Sheet.Of(At_(i => t[i] * .72f + cloud[i] * .3f), 0x3a322a, 0x6c6052, 0x9c8e7a, 0xc4b8a2, 0xe0d6c2, 0xf4eedf); s.Stain(Step(Fbm(6, 3428), .56f, .76f), 0x8a7a94, .35f); s.Lay(gold, Sheet.Of(Both(Light(h, 1.6f), fine, (a, b) => a * .8f + b * .2f), 0x4a2c08, 0xa06c18, 0xe0a83c, 0xffe498), 1); return s.Add(Both(Blur(gold, 5), gold, (a, b) => a * (1 - b)), 0x6a4c18, .3f).Add(Gleam(h, .5f, 30), 0xfff6e0, .15f);
    }
    // a sign: strokes between the points of a small lattice, a different few for each. How far from the nearest, in cells
    public static float Sign(float u, float v, int a, int b, int seed)
    {
        float best = 9; (float x, float y) P(int k) => (k % 3 * 4 - 4, k / 3 * 4 - 6); int strokes = 3 + (int)(Hash(a, b, seed) * 3); for (int k = 0; k < strokes; k++) { int p = (int)(Hash(a + k * 31, b, seed + 1) * 12), q = (int)(Hash(a, b + k * 17, seed + 2) * 12); if (k == 0) { p = 1; q = 10; } var (x0, y0) = P(p); var (x1, y1) = P(q); if (k > 0 && x0 != x1 && y0 != y1 && Math.Abs(x1 - x0) != Math.Abs(y1 - y0)) x1 = x0; float dx = x1 - x0, dy = y1 - y0, l = dx * dx + dy * dy, t = l < .1f ? 0 : Math.Clamp(((u - x0) * dx + (v - y0) * dy) / l, 0, 1), mx = u - x0 - dx * t, my = v - y0 - dy * t; best = Math.Min(best, MathF.Sqrt(mx * mx + my * my)); }
        if (Hash(a, b, seed + 5) > .6f) { float r = MathF.Abs(MathF.Sqrt(u * u + (v - 2) * (v - 2)) - 3); best = Math.Min(best, r); } return best;
    }
    // the obelisk's: black, polished, in columns of signs
    static Sheet Rune(bool lit)
    {
        const int W = 32, H = 16; var some = Fbm(5, 3442); var sign = Each((x, y) => { int a = x / W, b = y / H; float u = x % W - 15.5f, v = y % H - 7.5f; return Hash(a, b, 3443) < .12f ? 9 : Sign(u, v, a, b, 3444); }); var frame = Each((x, y) => { float u = MathF.Abs(x % W - 15.5f); return MathF.Abs(u - 11.5f); }); var fine = Fbm(70, 3445, 3); var deep = Fbm(5, 3446, 5);
        var c = Stones(6, 7, 3447, 1, Fbm(5, 3448), Fbm(5, 3449), 20); var h = At_(i => -Smooth(1.3f, .5f, sign[i]) * 2.4f - Smooth(1.1f, .3f, frame[i]) * 1.4f + deep[i] * 9 + fine[i] * .8f + Smooth(0, 1.4f, c.edge[i]) * 1.2f); var t = Shade(h, .75f, .09f, .08f); var s = Sheet.Of(Each(t, v => v * .85f), 0x020204, 0x0a0911, 0x151320, 0x242034, 0x3a344e, 0x5e5676);
        s.Lay(Seam(c, .1f, .8f), 0x010102, .8f).Add(Gleam(h, .7f, 26), 0x8a84b4, .3f); var on = At_(i => Smooth(1.25f, .55f, sign[i]) * (lit ? 1 : Smooth(.5f, .62f, some[i]) * .55f + .16f)); s.Lay(on, lit ? 0xd8a4ffu : 0x8a50d0u, .95f); return s.Add(Blur(on, 3), 0x7a3ce0, lit ? .9f : .4f);
    }
    // one behind another, all the same way, and nobody turns
    static Sheet Procession()
    {
        const int W = 32, H = 64; float Seg(float u, float v, float x0, float y0, float x1, float y1) { float dx = x1 - x0, dy = y1 - y0, t = Math.Clamp(((u - x0) * dx + (v - y0) * dy) / (dx * dx + dy * dy), 0, 1), a = u - x0 - dx * t, b = v - y0 - dy * t; return MathF.Sqrt(a * a + b * b); }
        var body = Each((x, y) =>
        {
            int a = x / W, b = y / H; float u = x % W - 16, v = y % H - 9, bow = Hash(a, b, 3461) < .3f ? 3 : 0, tall = Hash(a, b, 3462) * 4, best = 0; void In(float d) => best = Math.Max(best, Smooth(-.3f, 1.4f, d));
            float up = Math.Clamp(v / 32, 0, 1), lean = up * 2 + (up > .75f ? bow : 0); if (v > 0 && v < 33 + tall) In(6.6f - up * 3.4f - MathF.Abs(u - lean) + (v < 3 ? .8f : 0)); In(3.3f - Seg(u, v, lean + .6f, 37 + tall, lean + 1.6f - bow * .2f, 42 + tall)); In(1.5f - Seg(u, v, lean + 1, 28, 8, 24 + bow)); int with = (int)(Hash(a, b, 3463) * 4);
            if (with == 0) { In(.9f - Seg(u, v, 9, 0, 9, 45)); In(1.1f - MathF.Abs(MathF.Sqrt((u - 9) * (u - 9) + (v - 48) * (v - 48)) - 3)); } if (with == 1) In(2.6f - Math.Max(MathF.Abs(u - 9), MathF.Abs(v - 27))); if (with == 2) In(3 - MathF.Sqrt((u - 10) * (u - 10) + (v - 28) * (v - 28))); return best;
        });
        var line = Each((x, y) => { int v = y % H; return v < 3 || v > 60 ? 1 : v == 5 || v == 58 ? .6f : 0; }); var fold = Each((x, y) => body[y * S + x] > .6f && y % H < 38 ? MathF.Sin(x * 1.9f) * .5f : 0); var worn = Fbm(7, 3464, 5); var fine = Fbm(76, 3465, 3); var crack = Cracks(12, 130, 1.1f, 3466, .18f, .04f); var gone = Step(Fbm(6, 3467, 5), .62f, .7f);
        var h = At_(i => (Math.Max(body[i] * 3.4f, line[i] * 3) + fold[i]) * (1 - gone[i]) + worn[i] * 5 + fine[i] * 1.6f - crack[i] * 3 - gone[i] * 1); var t = Shade(h, .85f, .1f, .1f); var s = Sheet.Of(At_(i => t[i] * (.72f + .34f * Math.Max(body[i], line[i]) * (1 - gone[i]))), 0x07080b, 0x171b20, 0x2e343a, 0x4a5156, 0x6c7373, 0x969a92, 0xbfc0b0); s.Stain(At_(i => (1 - body[i]) * (1 - line[i]) * .8f), 0x4a5a78, .5f).Stain(Step(Fbm(5, 3468), .52f, .74f), 0x7c6848, .55f); return s.Lay(crack, 0x030406, .85f);
    }
    static Sheet Jade()
    {
        var (bx, by) = Warp(5, 3481); var deep = Bend(Fbm(4, 3482, 6), bx, by, 100); var c = Stones(9, 11, 3483, 1, bx, by, 40); var vein = Lines(Bend(Fbm(6, 3486, 4), by, bx, 60), 1.4f); var h = Sum((Faces(c, .28f, 4), 1), (Fbm(14, 3487, 3), 4)); var l = Light(h, .7f);
        var s = Sheet.Of(At_(i => deep[i] * .75f + (l[i] - .5f) * .5f + .06f), 0x03150f, 0x08301f, 0x125234, 0x267a4e, 0x4ea474, 0x8acca0, 0xc8ecc8); s.Add(At_(i => Smooth(6, 0, c.edge[i])), 0x1c5a38, .5f); s.Add(Both(vein, deep, (a, d) => a * Smooth(.4f, .6f, d)), 0xa8d8b0, .3f).Stain(Step(Fbm(6, 3488), .56f, .74f), 0x84743c, .5f); s.Lay(Seam(c, .1f, .8f), 0x062418, .8f); return s.Add(Gleam(h, .8f, 26), 0xe0ffe8, .4f);
    }
    // blocks that do not touch: what keeps them apart is seen between them
    static Sheet Hover()
    {
        var (bx, by) = Warp(4, 3501, 3); var c = Stones(12, 17, 3502, .85f, bx, by, 8); var fine = Fbm(50, 3505, 4); var chip = Stones(70, 90, 3506, 1); var h = At_(i => Smooth(1.6f, 4.4f, c.edge[i]) * 4 + (MathF.Cos(c.id[i] * 40) * c.dx[i] + MathF.Sin(c.id[i] * 40) * c.dy[i]) * .12f + fine[i] * 3 + chip.id[i] * .9f); var t = Shade(h, .7f, .08f, .08f); var s = Sheet.Of(At_(i => t[i] * (.8f + .3f * c.id[i])), 0x0a0b0e, 0x1e2126, 0x383c42, 0x565b61, 0x7a7e82, 0xa2a4a2, 0xc8c6bc);
        s.Stain(Step(Fbm(6, 3507), .5f, .72f), 0x5c6a80, .5f); s.Lay(At_(i => MathF.Exp(-MathF.Pow((c.edge[i] - 3.1f) * 1.25f, 2)) * Smooth(.36f, .6f, Fbm_[i] + .1f)), Sheet.Of(Light(h, 1.4f), 0x5a3a0c, 0xc08c2c, 0xffe08c), .95f); s.Lay(At_(i => 1 - Smooth(1.2f, 2.2f, c.edge[i])), 0x060409); return s.Add(At_(i => MathF.Exp(-c.edge[i] * c.edge[i] * 1.6f)), 0xb07ae8, .5f);
    }

    // ---- the nests
    // chambers of all sizes under a skin that lets the light through: whoever grows in them is seen against it; those that hatched are open
    static Sheet Hatchery()
    {
        var (bx, by) = Warp(6, 3601); var c = Stones(11, 13, 3602, .8f, bx, by, 16); var d = Stones(46, 56, 3605, 1, by, bx, 14); var fine = Fbm(60, 3608, 3); var vein = Veins(60, 70, .7f, 3609);
        var room = At_(i => Smooth(2.4f, 5.4f, c.edge[i])); bool Open(int i) => c.id[i] < .2f; bool Full(int i) => c.id[i] > .48f;
        // curled up: a head, a back that bends round, and legs folded in; each turned its own way
        var who = At_(i => { if (!Full(i)) return 0; float a = c.id[i] * 61 % 6.283f, u = c.dx[i] * MathF.Cos(a) + c.dy[i] * MathF.Sin(a), v = c.dy[i] * MathF.Cos(a) - c.dx[i] * MathF.Sin(a), _ = u *= .82f, __ = v *= .82f, r = MathF.Sqrt(u * u + v * v), w = MathF.Atan2(v, u), back = 3.1f - MathF.Abs(w) * 1.3f - MathF.Abs(r - 6.6f), head = 3.2f - MathF.Sqrt((u - 5.4f) * (u - 5.4f) + (v - 5) * (v - 5)), legs = r is > 1.4f and < 6 && MathF.Abs(w) < 1.7f ? .75f - MathF.Abs(Frac(w * 1.6f + r * .07f) - .5f) * r * .8f : -9; return Smooth(-.5f, .7f, Math.Max(back, Math.Max(head, legs))); });
        var h = At_(i => Open(i) ? -room[i] * 5 + fine[i] * 2 + Smooth(4.6f, 2.6f, c.edge[i]) * 2 : MathF.Sqrt(Math.Min(c.edge[i], 13)) * 2.6f + fine[i] * 1.4f + Smooth(0, 1.4f, d.edge[i]) * (1 - room[i]) * 1.6f + vein[i]); var t = Shade(h, .75f, .08f, .08f);
        var s = Sheet.Of(t, 0x06090b, 0x121c20, 0x22343a, 0x385055, 0x567074, 0x7f9896, 0xb0c0b6); s.Stain(Step(Fbm(5, 3610), .48f, .7f), 0x6a4a7c, .7f);
        var skin = Sheet.Of(At_(i => .1f + t[i] * .42f + MathF.Exp(-(c.dx[i] * c.dx[i] + c.dy[i] * c.dy[i]) * .008f) * .5f), 0x1a1426, 0x3a2a4a, 0x5c4a68, 0x7c7c80, 0x98b09a, 0xc4dcb4); s.Lay(At_(i => Open(i) ? 0 : room[i]), skin, .92f); s.Lay(Both(who, room, (a, b) => a * b), 0x140e1e, .82f); s.Lay(At_(i => vein[i] * room[i] * (Open(i) ? 0 : 1)), 0x3c1c40, .7f);
        s.Lay(At_(i => Open(i) ? Smooth(3.2f, 6, c.edge[i]) : 0), 0x040407, .96f); return s.Add(Both(Gleam(h, .9f, 26), room, (a, b) => a * (.3f + .7f * b)), 0xd8ecd8, .4f);
    }
    static Sheet Chitin()
    {
        const int Ny = 16; float k = S / (float)Ny, w = S / 13f; var (bx, by) = Warp(5, 3621, 3); var d = new float[All]; var id = new float[All]; var up = new float[All];
        for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) { int i = y * S + x; float px = x + (bx[i] - .5f) * 26, py = y + (by[i] - .5f) * 26; int row = (int)MathF.Floor(py / k); d[i] = 1e9f; for (int r = row - 1; r <= row + 2 && d[i] > 1e8f; r++) { float o = (r & 1) * .5f; int a = (int)MathF.Round(px / w - o); float dx = (px - (a + o) * w) / (w * .56f), top = r * k + k * 1.05f, dy = (top - py) / (k * 1.95f); float q = dx * dx + MathF.Pow(Math.Max(0, dy), 2.6f); if (q < 1 && dy < 1) { d[i] = q; up[i] = dy; id[i] = Hash((a % 13 + 13) % 13, (r % Ny + Ny) % Ny, 3622); } } if (d[i] > 1e8f) d[i] = 1; }
        var fine = Comb(White(3623), Fbm(4, 3624, 2), .2f, 7, .25f); var h = At_(i => MathF.Sqrt(Math.Max(0, 1 - d[i])) * 11 + fine[i] * 2 + up[i] * 7); var t = Shade(h, .6f, .07f, .1f); var s = Sheet.Of(At_(i => t[i] * (.7f + .4f * id[i])), 0x020608, 0x07171b, 0x0f2f34, 0x1c4e52, 0x35767a, 0x64a4a0, 0xa8d6c8);
        s.Stain(At_(i => .5f + .5f * MathF.Sin(up[i] * 5 + id[i] * 7)), 0x7a4a90, .65f).Stain(At_(i => .5f + .5f * MathF.Sin(up[i] * 6 + id[i] * 5 + 2.6f)), 0x7c8a34, .5f); s.Lay(At_(i => Smooth(.86f, .99f, d[i])), 0x010304, .9f); return s.Add(Gleam(h, .8f, 22), 0xb8f0e4, .5f);
    }
    static Sheet Mud()
    {
        var (bx, by) = Warp(6, 3641); var ridge = Bend(Ridge(5, 12, 3642, 3), bx, by, 90); var (ball, id) = Pebbles(9000, 1.8f, 4.4f, 3643, .85f); var (hole, _) = Pebbles(34, 6, 15, 3645, .75f); var rim = Blur(Each(hole, v => v > .4f ? 1 : 0), 3); var h = At_(i => ridge[i] * 14 + Math.Min(ball[i], 3) * 1.5f + rim[i] * 5 - (hole[i] > .4f ? Math.Min(6, hole[i]) * 2.4f : 0)); var t = Shade(h, .75f, .09f, .07f);
        var s = Sheet.Of(At_(i => t[i] * (.8f + .35f * id[i])), 0x0a0604, 0x24170f, 0x45301f, 0x6a4c32, 0x8e6c4a, 0xb09068, 0xd0b48c); s.Stain(Step(Fbm(5, 3646), .5f, .72f), 0x5c7a58, .5f).Stain(Each(id, v => v > .93f ? 1 : 0), 0xb89a70, .8f); return s.Lay(Each(hole, v => Smooth(1.4f, 4.5f, v)), 0x050302, .95f);
    }
    static Sheet Silk()
    {
        var a = Comb(White(3661), Fbm(3, 3662, 3), .9f, 18, .1f); var b = Comb(White(3663), Fbm(4, 3664, 3), .9f, 14, .35f); var one = Scratches(900, 90, .5f, 1.4f, 3665); var two = Scratches(700, 110, 2.5f, 1.2f, 3666); var over = Step(Fbm(7, 3667), .42f, .6f); var h = At_(i => (a[i] * over[i] + b[i] * (1 - over[i])) * 17 + one[i] * 2.4f + two[i] * 2.2f + Fbm_[i] * 12); var t = Shade(h, .65f, .07f, .06f);
        var s = Sheet.Of(t, 0x1c1c22, 0x44444a, 0x727270, 0x9c9a92, 0xc0bdb0, 0xdcd9cc, 0xf6f4ea); s.Stain(Step(Fbm(5, 3668), .52f, .74f), 0x8a7a5c, .45f).Stain(Step(Fbm(6, 3669), .56f, .76f), 0x607484, .4f); var (speck, _) = Pebbles(40, 1.4f, 4, 3670); s.Lay(Each(Blur(Each(speck, v => v > .3f ? 1 : 0), 1), v => v * .75f), 0x2a2220); return s.Add(Both(one, two, Math.Max), 0xf4f2ea, .2f);
    }
    static Sheet Nacre()
    {
        var (bx, by) = Warp(4, 3681); var f = Bend(Fbm(3, 3682, 5, .45f), bx, by, 70); var (pearl, _) = Pebbles(46, 2.5f, 9, 3683, .97f); var h = At_(i => { float v = f[i] * 34, n = MathF.Floor(v); return n * 1.1f + Smooth(.75f, 1, v - n) * 1.1f + f[i] * 14 + (pearl[i] > .2f ? MathF.Sqrt(pearl[i]) * 3.4f : 0); }); var l = Light(h, .6f); var turn = At_(i => f[i] * 26 + bx[i] * 7);
        var s = Sheet.Of(At_(i => .2f + l[i] * .8f), 0x1e1a24, 0x4a4650, 0x77727a, 0xa09a9c, 0xc8c2bc); s.Stain(At_(i => .5f + .5f * MathF.Sin(turn[i])), 0xa86a88, .34f).Stain(At_(i => .5f + .5f * MathF.Sin(turn[i] + 2.1f)), 0x58947c, .34f).Stain(At_(i => .5f + .5f * MathF.Sin(turn[i] + 4.2f)), 0x6478a4, .26f); s.Lay(Each(f, v => Smooth(.12f, .0f, Frac(v * 34))), 0x6a5a70, .3f); return s.Add(Gleam(h, .7f, 24), 0xf4e8e8, .4f);
    }
    static Sheet Guano()
    {
        var (bx, by) = Warp(7, 3701); var bed = Bend(FbmXY(3, 13, 3702, 4), bx, by, 50); var (grit, gid) = Pebbles(4200, .8f, 3, 3703, .8f); var (shell, sid) = Pebbles(220, 1.6f, 4.4f, 3704, .45f); var crack = Cracks(22, 110, 1, 3706, .13f, .025f); var h = At_(i => bed[i] * 16 + Math.Min(2, grit[i]) * .8f + (shell[i] > .4f ? 2 + shell[i] * .6f : 0) - crack[i] * 3.4f + Fbm_[i] * 6); var t = Shade(h, .75f, .08f, .07f);
        var s = Sheet.Of(At_(i => t[i] * (.85f + .25f * gid[i])), 0x12140e, 0x363a2c, 0x646850, 0x92957a, 0xb8baa0, 0xd8d8c4, 0xf2f0e2); s.Stain(Step(bed, .52f, .66f), 0x74804e, .5f).Stain(Step(Fbm(5, 3707), .54f, .74f), 0x8a6844, .5f); s.Lay(Each(shell, v => v > .4f ? .9f : 0), Sheet.Of(At_(i => t[i] * (.6f + .6f * sid[i])), 0x06100f, 0x16393a, 0x3c7470, 0x9ccab4)); s.Add(Runs(Each(White(3708), v => v > .9992f ? 1 : 0), .955f, 3709), 0xb8b8a8, .3f); return s.Lay(crack, 0x0c0c08, .85f);
    }

    // ---- what pours
    static Sheet Bubbles(Sheet s, int many, float most, int seed, uint dark, uint light) { var b = Pebbles(many, .8f, most, seed, 1).high; return s.Lay(Each(b, v => Smooth(.3f, .9f, v) * .5f), dark).Add(Each((x, y) => b[y * S + x] > .3f ? Light0(b, x, y) : 0), light, .7f); }
    // folds that slide over one another: what is thick
    static Sheet Thick(int seed, float bend, float gloss, uint shine, params uint[] ramp) { var (bx, by) = Warp(4, seed, 4); var f = Bend(FbmXY(4, 9, seed + 1, 4), bx, by, bend); var h = Each(f, v => v * 26 + MathF.Sin(v * 34) * 1.1f); return Sheet.Of(Both(Shade(h, .5f, .05f, .04f), f, (a, b) => a * .65f + b * .4f - .04f), ramp).Add(Gleam(h, .5f, 24), shine, gloss); }
    static Sheet Glints(Sheet s, float where, int seed, uint colour, float by) { var a = Each(White(seed), v => v > where ? 1 : 0); return s.Add(Blur(a, 1), colour, by * 3).Add(a, colour, by); }
    static Sheet Ichor() { var (bx, by) = Warp(4, 3801, 4); var f = Bend(FbmXY(3, 6, 3802, 5), bx, by, 130); var s = Thick(3803, 110, .25f, 0x8088a0, 0x010102, 0x040407, 0x08080d, 0x0f0f17, 0x1a1a26); foreach (var (p, c) in new[] { (0f, 0x3a1c6au), (2.1f, 0x0f5a5au), (4.2f, 0x5a1a4au) }) s.Add(Each(f, v => MathF.Pow(.5f + .5f * MathF.Sin(v * 30 + p), 5) * Smooth(.42f, .7f, v)), c, .75f); return s; }
    static Sheet VoidLiquid() { var f = Fbm(3, 3811, 4); var s = Sheet.Of(Each(f, v => v), 0x000000, 0x000001, 0x010103, 0x030208); return s.Add(Lines(Fbm(4, 3812, 2), 1), 0x1a0c34, .5f); }
    static Sheet LiquidLight() => Glints(Still(3821, .6f, new uint[] { 0x6a58b0, 0x8c7ccc, 0xae9fe4, 0xccc0f4, 0xe6defd, 0xfaf6ff }, 0xffffff, 0xffffff, 300), .9988f, 3825, 0xffffff, .5f);
    static Sheet Veil() => Bubbles(Thick(3831, 80, .5f, 0xd8fff4, 0x0a2624, 0x143c39, 0x245753, 0x3c7872, 0x64a098, 0x9accc0), 90, 3.4f, 3835, 0x0e302c, 0xb8f0e0);
    static Sheet Lymph() => Bubbles(Still(3841, .35f, new uint[] { 0x5a3a0c, 0x7e5614, 0xa27622, 0xc49838, 0xdebb5e, 0xf2dc94 }, 0xffeeb0, 0xfff4d0, 340), 120, 2.4f, 3845, 0x7a5010, 0xfff0b8);
    static Sheet Bile() => Bubbles(Thick(3851, 90, .3f, 0xe8f070, 0x1a1c04, 0x343808, 0x565a0e, 0x7e8018, 0xa8a62c, 0xd0cc58), 260, 3, 3855, 0x2a2c06, 0xdce078);
    static Sheet Tallow() { var s = Thick(3861, 70, .3f, 0xfffce8, 0x7a5c34, 0xa08250, 0xc2a670, 0xdcc692, 0xeedcb0, 0xfaf0d0); return s.Lay(Each(Pebbles(420, 1, 4, 3865, .7f).high, v => v > .3f ? .45f : 0), 0xf6e8c0); }
    static Sheet OldBlood() { var (bx, by) = Warp(7, 3871); var c = Stones(16, 22, 3872, 1, bx, by, 34); var s = Thick(3875, 80, .3f, 0xa04038, 0x050102, 0x0e0204, 0x1c0508, 0x30090c, 0x481014, 0x661c1c); return s.Lay(At_(i => Smooth(.9f, 3, c.edge[i]) * (c.id[i] > .62f ? .7f : 0)), 0x140306).Add(At_(i => c.id[i] > .62f ? MathF.Exp(-MathF.Pow((c.edge[i] - 1.6f), 2)) : 0), 0x5a1a16, .5f); }
    static Sheet Marrow() { var (b, id) = Pebbles(1100, 1.5f, 6, 3881, .8f); var s = Thick(3882, 60, .25f, 0xffd8d0, 0x3a1014, 0x6a2428, 0x9a4644, 0xc07068, 0xdc9c90, 0xf2c8b8); return s.Lay(Each(b, v => v > .4f ? .75f : 0), Sheet.Of(Each((x, y) => .3f + Light0(b, x, y) * .8f), 0x7a2c2c, 0xc87868, 0xf0c0a0, 0xffe8d0)); }
    static Sheet Gastric() => Bubbles(Still(3891, .4f, new uint[] { 0x3a1602, 0x632a04, 0x923f08, 0xbc5c10, 0xdc8226, 0xf4b050 }, 0xffcc70, 0x4a2004, 160), 900, 4.6f, 3895, 0x5a2404, 0xffd880);
    static Sheet Holy() => Glints(Still(3901, .5f, new uint[] { 0x0c3448, 0x144e66, 0x226c86, 0x3a8ea6, 0x68b6c6, 0xa8dce0 }, 0xe0fcf8, 0xf4d880, 380), .9988f, 3905, 0xffdc80, .7f);
    static Sheet LiveGold() { var (bx, by) = Warp(4, 3911, 4); var f = Bend(FbmXY(4, 9, 3912, 3), bx, by, 90); var h = Each(f, v => v * 30); var sky = Each(f, v => .5f + .5f * MathF.Sin(v * 14)); return Sheet.Of(At_(i => sky[i] * .8f + f[i] * .2f), 0x2a1604, 0x5c360a, 0x925e14, 0xc48c26, 0xe8bc4c, 0xffe894).Add(Gleam(h, .5f, 36), 0xfff8d0, .55f); }
    static Sheet Ink() { var some = Fbm(6, 3921); var sign = Each((x, y) => Hash(x / 24, y / 24, 3922) < .7f ? 9 : Sign(x % 24 - 11.5f, y % 24 - 11.5f, x / 24 % 21, y / 24 % 21, 3923)); var on = Both(sign, some, (a, b) => Smooth(1.2f, .5f, a) * Smooth(.4f, .65f, b)); return Thick(3924, 100, .3f, 0x9a80d0, 0x04020a, 0x0c0618, 0x180c2c, 0x281644, 0x3e2464, 0x5a3a88).Add(on, 0x9a5cf0, .5f).Add(Blur(on, 3), 0x5a28b0, .5f); }
    static Sheet Votive() => Glints(Thick(3931, 90, .5f, 0xf0e8ff, 0x3a3244, 0x5c5068, 0x82748c, 0xa898ac, 0xccbcca, 0xeee2e8), .9992f, 3935, 0xb890ff, .6f);
    static Sheet SlowAmber() { var s = Thick(3941, 60, .35f, 0xffd890, 0x1e0a02, 0x401a04, 0x6a3008, 0x964c10, 0xbe7222, 0xe2a048); var (b, _) = Pebbles(36, 1.6f, 5, 3945, .5f); return Bubbles(s.Lay(Each(b, v => v > .3f ? .65f : 0), 0x1c0a04), 130, 3, 3946, 0x4a2006, 0xffc868); }
    static Sheet Brood() { var s = Thick(3951, 80, .45f, 0xe8dcf0, 0x1c1626, 0x32283e, 0x4c4058, 0x6a5e74, 0x8c8294, 0xb8b0ba); s.Lay(Blur(Scratches(120, 80, .1f, .7f, 3954), 1), 0xc8c0cc, .7f); var (egg, _) = Pebbles(260, 1.6f, 3.4f, 3955, .95f); return s.Lay(Each(egg, v => v > .3f ? .85f : 0), Sheet.Of(Each((x, y) => .35f + Light0(egg, x, y) * .7f), 0x2c3a34, 0x6c8a74, 0xb0ccaa, 0xe8f4d8)); }
    static Sheet Moult() { var s = Still(3961, .5f, new uint[] { 0x1c3a3c, 0x2e5a58, 0x4a7f78, 0x74a69a, 0xa4ccbc, 0xd8f0e0 }, 0xf0fff0, 0xe8fff0, 200); var (flake, id) = Pebbles(210, 2, 7.5f, 3965, .5f); return s.Lay(Each(flake, v => v > .3f ? .5f : 0), Sheet.Of(Both(id, Light(flake, 1), (a, b) => a * .5f + b * .5f), 0x3c4a44, 0x7c8c7a, 0xc4ccb0)).Lay(Each(flake, v => v is > .3f and < .75f ? .6f : 0), 0x243634); }
    static Sheet Hemolymph() => Still(3971, .5f, new uint[] { 0x04103a, 0x081e5c, 0x103284, 0x1e4eb0, 0x3c78d4, 0x78ace8 }, 0xa0d0ff, 0x9ad8ff, 260);
    static Sheet Spit() { var s = Still(3981, .3f, new uint[] { 0x5c6264, 0x7e8484, 0xa0a4a0, 0xbec0ba, 0xd8d8d0, 0xf0f0e8 }, 0xffffff, 0xffffff, 200); return Bubbles(s.Lay(Scratches(420, 70, .3f, 1, 3985), 0xfcfcf4, .8f), 500, 2.8f, 3986, 0x8c9290, 0xffffff); }
    static Sheet Pheromone() => Bubbles(Still(3991, .45f, new uint[] { 0x3a0426, 0x620a42, 0x8e1862, 0xb83286, 0xda60aa, 0xf4a0d0 }, 0xffc8ec, 0xffd0f0, 300), 160, 2.6f, 3995, 0x5a0a3c, 0xffb8e4);
    static Sheet Venom() => Bubbles(Still(4001, .5f, new uint[] { 0x0c2a04, 0x1a4a08, 0x30720e, 0x50a01a, 0x82cc38, 0xc0f078 }, 0xe4ffa0, 0x103404, 240), 300, 3.6f, 4005, 0x1c4a08, 0xdcff90);
}
