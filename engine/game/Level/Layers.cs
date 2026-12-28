using System;
using System.Collections.Generic;
using System.Linq;
using Engine;

// The last two layers of the map, over the ground, the structures and the altars: who lives in the caves, and what lies, grows and hangs in them and is of no use. Both are only places and numbers here:
// App.Furnish puts them there when their place comes into the window. A new group or a new thing is a line in Kinds or in Growths (and, of this one, its picture in art/decor)
public sealed partial class Map
{
    // ---- who lives there: in small groups that go together, by how deep it is, how much room there is, of what stone, and what is near
    public sealed class Herd { public string id; public (string who, int least, int most)[] of; public float from, to, often; public int room; public bool flies; public Core.Mat? stone; public string[] near = Array.Empty<string>(); }      // often: against the others; room: points free about it; near: the structures by which there are more
    static Herd H_(string id, float from, float to, float often, int room, (string, int, int)[] of, Core.Mat? stone = null, bool flies = false, params string[] near) => new Herd { id = id, of = of, from = from, to = to, often = often, room = room, stone = stone, flies = flies, near = near };
    public static readonly Herd[] Kinds =
    {
        H_("acaros", 0, 1, 3, 0, new[] { ("acaro", 2, 4) }, near: "nido"), H_("larvas", 0, 1, 2, 0, new[] { ("larva", 3, 6) }, Core.Mat.Dirt, near: "nido"), H_("infectados", .03f, .9f, 2.4f, 3, new[] { ("infectado", 1, 3) }, near: new[] { "derrumbe", "capsula", "taller" }),
        H_("jauria", .08f, .85f, 1.6f, 5, new[] { ("sabueso", 2, 3) }), H_("carroneros", 0, .75f, 1.6f, 4, new[] { ("carronero", 1, 2), ("saqueador", 0, 1) }, near: "campamento"), H_("reclutas", .1f, .7f, 1.3f, 4, new[] { ("recluta", 1, 3) }, near: new[] { "puesto", "deposito" }),
        H_("vigias", .05f, .9f, 1, 4, new[] { ("vigia", 1, 2) }, flies: true, near: new[] { "puesto", "deposito", "mina" }), H_("derivas", .15f, 1, 1.4f, 5, new[] { ("deriva", 1, 3) }, flies: true, near: new[] { "portal", "laboratorio" }),
        H_("patrulla", .38f, 1, 1.4f, 5, new[] { ("soldado", 1, 2), ("recluta", 0, 2), ("soldado_escopeta", 0, 1), ("cabo", 0, 1) }, near: new[] { "puesto", "laboratorio" }), H_("quimicos", .5f, 1, .5f, 5, new[] { ("soldado_quimico", 1, 2) }, near: "laboratorio"), H_("petardos", .3f, 1, .9f, 4, new[] { ("petardo", 1, 3) }, flies: true, near: "deposito"),
        H_("torreta", .25f, 1, .8f, 4, new[] { ("torreta", 1, 1) }, near: new[] { "puesto", "deposito" }), H_("soldadores", .25f, 1, .7f, 4, new[] { ("soldador", 1, 1) }, near: new[] { "taller", "mina" }), H_("drones", .4f, 1, .7f, 5, new[] { ("dron_fuego", 0, 1), ("dron_hielo", 1, 1) }, flies: true, near: "deposito"),
        H_("acechador", .22f, 1, 1.3f, 4, new[] { ("acechador", 1, 1) }), H_("corrosivos", .35f, 1, 1, 0, new[] { ("acaro_acido", 1, 2), ("acaro", 1, 2) }, near: "nido"), H_("chispas", .35f, 1, .9f, 0, new[] { ("acaro_chispa", 1, 3) }), H_("hinchado", .4f, 1, .9f, 4, new[] { ("hinchado", 1, 1), ("infectado", 0, 2) }, near: "nido"),
        H_("caidos", .5f, 1, .9f, 4, new[] { ("infectado_blindado", 1, 2), ("infectado", 0, 1) }, near: new[] { "derrumbe", "puesto" }), H_("ardiente", .55f, 1, .6f, 4, new[] { ("infectado_ardiente", 1, 2) }), H_("medusas", .4f, 1, .7f, 6, new[] { ("medusa", 1, 2) }, flies: true),
        H_("golem frio", .5f, 1, .6f, 7, new[] { ("golem_hielo", 1, 1) }, Core.Mat.Granite), H_("golem", .62f, 1, .9f, 7, new[] { ("golem", 1, 1) }, Core.Mat.Granite), H_("golem claro", .7f, 1, .6f, 7, new[] { ("golem_cristal", 1, 1) }, Core.Mat.Obsidian),
        H_("ciempies", .55f, 1, .6f, 3, new[] { ("ciempies", 1, 1) }, Core.Mat.Dirt), H_("escupidores", .7f, 1, .6f, 5, new[] { ("escupidor", 1, 1), ("larva", 0, 3) }, near: "nido"), H_("segador", .78f, 1, .6f, 5, new[] { ("segador", 1, 1) }), H_("jauria grande", .75f, 1, .6f, 6, new[] { ("sabueso_alfa", 1, 1), ("sabueso", 2, 3) }),
        H_("minero", .45f, 1, .3f, 6, new[] { ("minero", 1, 1) }, near: "mina"), H_("coro", .8f, 1, .6f, 7, new[] { ("coro", 1, 1) }, flies: true, near: "portal"),
        // the second lot (CRIATURAS.md). There are as many groups as before: these are more to choose from
        H_("enjambre", .03f, .9f, .9f, 4, new[] { ("enjambre", 1, 2) }, flies: true, near: "nido"), H_("garrapatas", .05f, 1, 1.1f, 0, new[] { ("garrapata", 2, 4) }, near: "nido"), H_("esporados", .06f, .9f, .9f, 4, new[] { ("esporado", 1, 2) }), H_("rodadores", .06f, .95f, .9f, 4, new[] { ("rodador", 1, 2) }, near: new[] { "taller", "deposito" }),
        H_("escuadra", .4f, 1, .9f, 6, new[] { ("cabo", 1, 1), ("soldado", 1, 2), ("escudero", 0, 1), ("medico", 0, 1), ("recluta", 0, 1) }, near: new[] { "puesto", "laboratorio" }), H_("avanzada", .45f, 1, .6f, 5, new[] { ("escudero", 1, 1), ("soldado", 1, 2) }, near: "puesto"), H_("zapadores", .4f, 1, .5f, 5, new[] { ("zapador", 1, 1), ("recluta", 0, 1) }, near: new[] { "mina", "derrumbe" }),
        H_("vectores", .4f, 1, .7f, 4, new[] { ("vector", 1, 2) }, near: "laboratorio"), H_("sembrador", .35f, 1, .6f, 4, new[] { ("sembrador", 1, 1) }, near: "nido"), H_("cangrejos", .35f, 1, .7f, 5, new[] { ("cangrejo", 1, 1), ("reparador", 0, 2) }, near: new[] { "taller", "deposito" }), H_("bobinas", .4f, 1, .6f, 6, new[] { ("bobina", 2, 2) }, near: new[] { "laboratorio", "taller" }), H_("ponedoras", .35f, 1, .5f, 5, new[] { ("ponedora", 1, 1) }, near: "mina"),
        H_("asalto", .7f, 1, .5f, 8, new[] { ("asalto", 3, 3) }, flies: true, near: "puesto"), H_("adiestrador", .65f, 1, .5f, 5, new[] { ("adiestrador", 1, 1) }, near: "puesto"), H_("portador", .72f, 1, .4f, 5, new[] { ("portador", 1, 1), ("soldado", 0, 2) }, near: new[] { "portal", "laboratorio" }), H_("fusilero", .75f, 1, .4f, 5, new[] { ("fusilero_grieta", 1, 1) }, near: new[] { "portal", "laboratorio" }), H_("gravitador", .7f, 1, .4f, 6, new[] { ("gravitador", 1, 1), ("soldado", 0, 1) }, near: "laboratorio"),
        H_("ausente", .7f, 1, .5f, 5, new[] { ("ausente", 1, 1) }, near: "portal"), H_("geometria", .78f, 1, .5f, 8, new[] { ("geometria", 1, 1) }, Core.Mat.Obsidian, true), H_("nudo", .75f, 1, .5f, 7, new[] { ("nudo", 1, 1) }, flies: true, near: "portal"),
        H_("senuelo", .6f, 1, .7f, 3, new[] { ("senuelo", 1, 1) }, near: new[] { "derrumbe", "mina" }), H_("heredero", .65f, 1, .6f, 4, new[] { ("heredero", 1, 1), ("infectado", 0, 2) }), H_("fabulador", .7f, 1, .5f, 5, new[] { ("fabulador", 1, 1) }), H_("compactador", .65f, 1, .3f, 7, new[] { ("compactador", 1, 1) }, near: new[] { "mina", "deposito" }), H_("nodo", .65f, 1, .5f, 6, new[] { ("nodo", 1, 1), ("vigia", 1, 2), ("dron_hielo", 0, 1) }, flies: true, near: "deposito"), H_("prisma", .8f, 1, .6f, 8, new[] { ("prisma", 1, 1) }, Core.Mat.Obsidian, true),
    };
    public readonly List<(int x, int y, int kind, int seed, bool guards)> herds = new List<(int, int, int, int, bool)>(); public const int HerdsNear = 24, Calm = 62;      // points between any two; and with nobody, about where he begins

    // ---- what is of no use: by where it is, how deep, and of what stone. `sorts`: its pictures are of three stones, in this order: dirt, rock, and the dark ones
    public sealed class Growth { public string kind; public bool hangs, sorts; public float from, to, often; public int room; public Core.Mat? stone; }
    static Growth G_(string kind, bool hangs, bool sorts, float from, float to, float often, int room, Core.Mat? stone = null) => new Growth { kind = kind, hangs = hangs, sorts = sorts, from = from, to = to, often = often, room = room, stone = stone };
    public static readonly Growth[] Growths =
    {
        G_("estalactita", true, true, .02f, 1, 5, 7), G_("liana", true, false, 0, .7f, 7, 9, Core.Mat.Dirt), G_("tela", true, false, .15f, 1, .5f, 6),
        G_("estalagmita", false, true, .02f, 1, 3, 7), G_("piedras", false, true, -1, 1, 5, 3), G_("musgo", false, false, 0, .7f, 7, 3, Core.Mat.Dirt), G_("hongo", false, false, .04f, 1, 1.6f, 4), G_("geoda", false, false, .3f, 1, 2.6f, 4, Core.Mat.Granite), G_("geoda", false, false, .5f, 1, 3, 4, Core.Mat.Obsidian),
        G_("huesos", false, false, .05f, 1, .5f, 3), G_("osamenta", false, false, .1f, 1, .3f, 8), G_("basura", false, false, -1, .8f, .6f, 3), G_("estela", false, false, .5f, 1, .5f, 8),
    };
    // ---- what gives light: islands of it, with the dark between, and here and there a stretch with none. looks: which of its pictures; mates: how many more, smaller, beside it, and which; lamp: it is no picture, but one of Prop.Lamps
    public sealed class Glow_ { public string kind; public bool hangs, lamp; public float from, to, often; public int room; public int[] looks, small; public Core.Mat? stone; }
    static Glow_ L_(string kind, bool hangs, float from, float to, float often, int room, int[] looks = null, int[] small = null, Core.Mat? stone = null, bool lamp = false) => new Glow_ { kind = kind, hangs = hangs, from = from, to = to, often = often, room = room, looks = looks, small = small, stone = stone, lamp = lamp };
    public static readonly Glow_[] Glows =
    {
        L_("seta", false, .08f, .95f, 3, 11, new[] { 0, 1, 2 }, new[] { 3, 4, 5, 6 }), L_("seta", false, 0, .8f, 3, 4, new[] { 3, 4, 5, 6 }, new[] { 3, 4, 5, 6 }), L_("musgo-luz", true, 0, .75f, 4, 4, stone: Core.Mat.Dirt), L_("musgo-luz", true, .2f, 1, 1.4f, 4), L_("hilos", true, .06f, 1, 3.4f, 10), L_("saco-luz", true, .3f, 1, 1.8f, 9),
        L_("cristal-vivo", false, .04f, .6f, 2.4f, 8, new[] { 0, 1 }, new[] { 0 }), L_("cristal-vivo", false, .3f, .9f, 2.4f, 8, new[] { 2, 3 }, new[] { 2 }, Core.Mat.Granite), L_("cristal-vivo", false, .55f, 1, 3, 8, new[] { 4, 5 }, new[] { 4 }, Core.Mat.Obsidian), L_("cristal-vivo", false, .2f, 1, 1.8f, 8, new[] { 6, 7 }, new[] { 6 }),
        L_("cristal-techo", true, .04f, .7f, 2, 9, new[] { 0, 3 }, new[] { 0 }), L_("cristal-techo", true, .5f, 1, 2.6f, 9, new[] { 1, 4 }, new[] { 1 }, Core.Mat.Obsidian), L_("cristal-techo", true, .3f, .9f, 1.8f, 9, new[] { 2, 5 }, new[] { 2 }, Core.Mat.Granite), L_("respiradero", false, .45f, 1, 6, 6, null, new[] { 1, 4 }),
        L_("Lámpara de mina", true, 0, .75f, 1.6f, 6, lamp: true), L_("Farol portátil", false, 0, .85f, 1.6f, 4, lamp: true), L_("Barra luminosa", false, .08f, 1, 1.2f, 4, lamp: true), L_("Baliza de aterrizaje", false, .2f, .9f, .6f, 5, lamp: true), L_("Celda de plasma", false, .55f, 1, .6f, 5, lamp: true),
    };
    public readonly List<(int x, int y, int kind, int seed)> glows = new List<(int, int, int, int)>(); const float GlowsNear = .56f;      // of a window, between any two

    public readonly List<(int x, int y, int kind, int look, int seed)> growths = new List<(int, int, int, int, int)>(); public const int GrowthsNear = 5;      // points between two of the same side

    internal void Layers()
    {
        var reach = Reach(start, out _); var room = Far(i => at[i] != 0); bool Mine(int x, int y, int by) { foreach (var s in sites) if (s.kind != "inicio" && x > s.x0 - by && x < s.x1 + by && y > s.y0 - by && y < s.y1 + by) return true; return false; }
        float Away(Site s, int x, int y) { float dx = Math.Max(0, Math.Max(s.x0 - x, x - s.x1)), dy = Math.Max(0, Math.Max(s.y0 - y, y - s.y1)); return MathF.Sqrt(dx * dx + dy * dy); } static T One<T>(float roll, IReadOnlyList<T> of, Func<T, float> often) where T : class { float all = 0; foreach (var o in of) all += often(o); if (all <= 0) return null; float at = roll * all; T last = null; foreach (var o in of) if (often(o) is > 0 and float w) { last = o; if ((at -= w) < 0) return o; } return last; }
        // ---- the floor there is, and the roof
        var floor = new List<(int x, int y, float wide)>(); var roof = new List<(int x, int y, int high)>(); int Clear(int x, int y, int way) { int n = 0; while (n < 40 && y + n * way > 0 && y + n * way < H && at[(y + n * way) * W + x] == 0) n++; return n; }
        for (int y = Edge + 2; y < H - 2; y++) for (int x = Edge + 3; x < W - Edge - 3; x++) { int i = y * W + x; if (at[i] != 0 || Mine(x, y, 18)) continue; if (at[i - W] != 0 && !float.IsInfinity(reach[i])) { float wide = 0; for (int v = 0; v < 12 && at[i + v * W] == 0; v++) wide = Math.Max(wide, room[i + v * W]); floor.Add((x, y, wide)); } if (at[i + W] != 0 && y < top[x]) roof.Add((x, y, Clear(x, y, -1))); }
        // ---- who lives there: first who watches over an altar, and then all over, as far from each other as they can be
        var caves = floor.FindAll(p => p.y < top[p.x] - 12 && Clear(p.x, p.y, 1) >= 5 && !Mine(p.x, p.y, 9) && MathF.Abs(p.x - start.x) + MathF.Abs(p.y - start.y) > Calm && !meets.Exists(m => Math.Abs(p.x - m.x) < m.wide / 2 + 8 && Math.Abs(p.y - m.y) < 16)); bool Apart(int x, int y, float by) => !herds.Exists(o => (o.x - x) * (o.x - x) + 2 * (o.y - y) * (o.y - y) < by * by);
        void Lives((int x, int y, float wide) p, bool guards) { float deep = 1 - p.y / (float)Surface; var stone = StoneAt(p.x, p.y - 2); var k = One(dice.Of(0f, 1f), Kinds, h => deep < h.from || deep > h.to || p.wide < h.room ? 0 : h.often * (h.stone == null ? 1 : h.stone == stone ? 2 : .3f) * (h.near.Any(n => sites.Exists(s => s.kind == n && Away(s, p.x, p.y) < 70)) ? 4 : 1)); if (k != null) herds.Add((p.x, p.y, Array.IndexOf(Kinds, k), dice.Of(1, 1 << 24), guards)); }
        foreach (var a in altars) { if (!dice.Chance(a.large ? .7f : .3f)) continue; var by = caves.FindAll(p => Math.Abs(p.x - a.x) is > 5 and < 18 && Math.Abs(p.y - a.y) < 8 && Apart(p.x, p.y, HerdsNear)); if (by.Count > 0) Lives(by[dice.Of(0, by.Count)], true); }
        int many = dice.Of(84, 101); for (int n = 0; n < 400 && herds.Count < many && caves.Count > 0; n++) { var best = caves[0]; float most = -1; for (int k = 0; k < 8; k++) { var p = caves[dice.Of(0, caves.Count)]; float near = 9999; foreach (var o in herds) near = Math.Min(near, MathF.Sqrt((p.x - o.x) * (p.x - o.x) + 2 * (p.y - o.y) * (p.y - o.y))); if (near > most) (most, best) = (near, p); } if (most >= HerdsNear) Lives(best, false); }
        // ---- what shines
        for (int n = 0; n < 5200 && floor.Count + roof.Count > 0; n++)
        {
            bool hangs = dice.Chance(.45f); int x, y, high; if (hangs) (x, y, high) = roof[dice.Of(0, roof.Count)]; else { (x, y, _) = floor[dice.Of(0, floor.Count)]; high = Clear(x, y, 1); } if (y > top[x] - 9 || Perlin(x, y, 120, 70, seed * 31 + 99) < .37f) continue;
            bool near = false; foreach (var o in glows) { float dx = (o.x - x) / 106f, dy = (o.y - y) / 60f; if (dx * dx + dy * dy < GlowsNear * GlowsNear) { near = true; break; } } if (near || altars.Exists(a => Math.Abs(a.x - x) < 14 && Math.Abs(a.y - y) < 14)) continue;
            float deep = 1 - y / (float)Surface; var stone = StoneAt(x, y + (hangs ? 2 : -2)); if (One(dice.Of(0f, 1f), Glows, g => g.hangs != hangs || deep < g.from || deep > g.to || high < g.room ? 0 : g.often * (g.stone == null ? 1 : g.stone == stone ? 2.4f : .15f)) is Glow_ g_) glows.Add((x, y, Array.IndexOf(Glows, g_), dice.Of(1, 1 << 24)));
        }
        // ---- and what is of no use: in patches, some places with a lot and others bare
        var had = new Dictionary<(int, int, bool), (int x, int y)>(); void Grows(int x, int y, int high, bool hangs)
        {
            float where = Perlin(x, y, 34, 26, seed * 31 + (hangs ? 97 : 98)); if (!dice.Chance(.3f * Math.Clamp((where - .32f) * 2.6f, .08f, 1)) || altars.Exists(a => Math.Abs(a.x - x) < 7 && Math.Abs(a.y - y) < 9) || glows.Exists(g => Math.Abs(g.x - x) < 7 && Math.Abs(g.y - y) < 7) || !hangs && meets.Exists(m => Math.Abs(m.x - x) < m.wide / 2 + 2 && Math.Abs(m.y - y) < 9)) return; for (int v = -1; v <= 1; v++) for (int u = -1; u <= 1; u++) if (had.TryGetValue((x / GrowthsNear + u, y / GrowthsNear + v, hangs), out var o) && Math.Abs(o.x - x) < GrowthsNear && Math.Abs(o.y - y) < GrowthsNear) return;
            float deep = 1 - y / (float)Surface; if (y >= top[x] - 2) deep = -.5f; var stone = StoneAt(x, y + (hangs ? 2 : -2)); if (One(dice.Of(0f, 1f), Growths, g => g.hangs != hangs || deep < g.from || deep > g.to || high < g.room || g.stone != null && g.stone != stone ? 0 : g.often) is not Growth g) return;
            had[(x / GrowthsNear, y / GrowthsNear, hangs)] = (x, y); growths.Add((x, y, Array.IndexOf(Growths, g), g.sorts ? stone == Core.Mat.Dirt ? 0 : stone == Core.Mat.Rock ? 1 : 2 : -1, dice.Of(1, 1 << 24)));
        }
        foreach (var (x, y, _) in floor) Grows(x, y, Clear(x, y, 1), false); foreach (var (x, y, high) in roof) Grows(x, y, high, true);
    }
}

public partial class App
{
    const int Herds_ = 2000, Growths_ = 10000, Lights_ = 30000; public bool herded = true;      // herded: for the tests that want nobody in the caves
    // what there is in the window of the structures, the altars and the two layers, once each, and no more than so many now; whether there may be some left
    internal bool Layers(int most)
    {
        var m = level.map; var (cx, cy) = Corner; bool Here_(int x, int y, int by) => (x * Map.Point - by >= cx || cx == 0) && (x * Map.Point + by <= cx + W || cx + W >= Map.Wide) && (y * Map.Point - by >= cy || cy == 0) && (y * Map.Point + by <= cy + H || cy + H >= Map.High);      // (at the ends of the level there is no more to wait for)
        for (int k = 0; k < level.map.sites.Count; k++) { var s = level.map.sites[k]; if (level.furnished.Contains(k) || s.x0 * Map.Point - 60 < cx && cx > 0 || (s.x1 + 1) * Map.Point + 60 > cx + W && cx + W < Map.Wide || s.y0 * Map.Point - 60 < cy && cy > 0 || (s.y1 + 1) * Map.Point + 60 > cy + H && cy + H < Map.High) continue; level.furnished.Add(k); new Furnisher(this, s).All(); if ((most -= 30) <= 0) return true; }
        for (int k = 0; k < m.meets.Count; k++) { var (x, y, kind, wide, own) = m.meets[k]; if (level.furnished.Contains(Meets_ + k) || !Here_(x, y, wide * Map.Point / 2 + 60)) continue; level.furnished.Add(Meets_ + k); new Furnisher(this, new Map.Site { kind = "capa", seed = own, meets = Map.Encounters[kind], a = x - wide / 2, b = x + wide / 2, mid = y, side = own % 2 == 0 ? 1 : -1 }).All(); if ((most -= 20) <= 0) return true; }
        // (and the altars, that are told apart from the structures by a number past all of them)
        for (int k = 0; k < level.map.altars.Count; k++) { var (x, y, large, own) = level.map.altars[k]; int wx = x * Map.Point, wy = y * Map.Point; if (level.furnished.Contains(Altars_ + k) || wx - 60 < cx || wx + 60 > cx + W || wy - 60 < cy || wy + 100 > cy + H) continue; level.furnished.Add(Altars_ + k); new Furnisher(this, new Map.Site { kind = "altar", seed = own }).Altar(x, y, large); if ((most -= 10) <= 0) return true; }
        for (int k = 0; k < m.glows.Count; k++) { var (x, y, kind, own) = m.glows[k]; if (level.furnished.Contains(Lights_ + k) || !Here_(x, y, 90)) continue; level.furnished.Add(Lights_ + k); new Furnisher(this, new Map.Site { kind = "capa", seed = own }).Shine(x, y, Map.Glows[kind]); if ((most -= 3) <= 0) return true; }
        for (int k = 0; k < m.growths.Count; k++) { var (x, y, kind, look, own) = m.growths[k]; if (level.furnished.Contains(Growths_ + k) || !Here_(x, y, 60)) continue; level.furnished.Add(Growths_ + k); new Furnisher(this, new Map.Site { kind = "capa", seed = own }).Grow(x, y, Map.Growths[kind], look); if (--most <= 0) return true; }
        if (herded) for (int k = 0; k < m.herds.Count; k++) { var (x, y, kind, own, _) = m.herds[k]; if (level.furnished.Contains(Herds_ + k) || !Here_(x, y, 120)) continue; level.furnished.Add(Herds_ + k); new Furnisher(this, new Map.Site { kind = "capa", seed = own }).Herd(x, y, Map.Kinds[kind]); if ((most -= 10) <= 0) return true; }
        return false;
    }
}
