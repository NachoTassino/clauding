using System;
using System.Collections.Generic;
using Core;
using Engine;
using Random = Engine.Random;
using Vector2 = Engine.Vector2;

// What was decoration and came loose. What is hard is from then on an object like any other: it tumbles, is pushed, falls on who is under it, and breaks if it lands hard, is shot or blown up. What is
// soft (roots, creepers, cables) comes down as fast and lies there in a heap; what is lighter yet (webs, rags, moss) comes apart in the air. What holds something, or does something, stays what it was. All of it told by kind, in one table
public partial class Prop
{
    // of what each is, and the blow that breaks it, in m/s (0: what its material says). What is not in it is of metal
    static readonly (string kinds, Mat mat, float snaps)[] Hard =
    {
        ("estalactita|estalagmita|piedras|estela|pilar|obelisco|guardian|losa|derrumbe|pila-mineral|respiradero|tumba|piedra-flotante", Mat.Rock, 13), ("geoda|cristal|cristal-vivo|cristal-techo|ofrenda|tubo", Mat.Glass, 7), ("huesos|osamenta", Mat.Marble, 10), ("hongo|seta|ingeniero|capullo|columna", Mat.Fungus, 15),
        ("vertebras|dentadura|costillar", Mat.Bone, 18), ("coloso|puerta-ciega|arco-roto|mural", Mat.Temple, 26), ("anillos|brasero", Mat.Bronze, 40), ("caparazon", Mat.Chitin, 26), ("termitero", Mat.Mud, 9), ("absorbidos|ojo-enterrado|grieta-cielo", Mat.EyeBasalt, 14), ("valvula|corazon|pulmones", Mat.Muscle, 14), ("criadero|saco-madre", Mat.Hatchery, 12),
        ("puntal|tablas|totem|cartel-mina|carpa|mesa|fogata|atado|escalera", Mat.Wood, 24), ("chatarra|resto|tobera|conducto|canio|riel|lampara-rota", Mat.Rusted, 34),
    };
    static readonly HashSet<string> Soft = new HashSet<string>("liana|raiz|tela|trapos|cable|musgo|musgo-luz|hilos|saco|saco-luz|bandera|muda|mochila|tentaculos|flor-manos|venas|despensa|embudo".Split('|')), Stays = new HashSet<string>("altar|cofre|obelisco|huevos|reactor".Split('|'));
    static readonly HashSet<string> Light = new HashSet<string>("tela|trapos|musgo|musgo-luz|hilos|bandera".Split('|')); public static bool Airy(string kind) => Light.Contains(kind);
    public static bool Softly(string kind) => Soft.Contains(kind); public static bool Remains(string kind) => Stays.Contains(kind);

    public bool was; public float snaps; bool[] glows;                // it was decoration; the blow that breaks it; and which of its colours shine
    static readonly Dictionary<string, Prop> loose = new Dictionary<string, Prop>();
    public static Prop Loose(string kind)
    {
        if (loose.TryGetValue(kind, out var p)) return p; if (Decor.Many(kind) == 0) return null; var (_, mat, snaps) = Array.Find(Hard, h => Array.IndexOf(h.kinds.Split('|'), kind) >= 0);
        p = Pictured(kind, mat == Mat.Air ? Mat.Metal : mat, kind); (p.was, p.snaps, p.glows) = (true, snaps, new bool[256]); for (int k = 0; k < Decor.Many(kind); k++) foreach (var c in Decor.Of(kind, k).p) if (c.a == 254) { p.glows[p.Tone(c)] = true; p.sheds = true; } return loose[kind] = p;
    }
    public bool sheds; public bool Sheds(byte tone) => glows[tone];
    // what there is of a picture of it, by which of its cells are left
    public Shape Left(int look, bool turned, Func<int, int, bool> there) { var pic = Decor.Of(kind, look); var s = new Shape(pic.w, pic.h); for (int i = 0; i < pic.p.Length; i++) if (pic.p[i].a >= 128) { int u = turned ? pic.w - 1 - i % pic.w : i % pic.w, v = i / pic.w; if (there(i, v * pic.w + u)) s.Add(u, v, Tone(pic.p[i])); } return s; }
}

public partial class Bodies
{
    const int Fallen = 48, Least_ = 70, Bit = 40;                     // how many of them there may be; the fewest cells one is worth an object with, and a piece of one. What is over that is dust
    // `gone`: of its cells, those that explosions took. x0, y0: where its picture begins
    public void Fall(string kind, int look, bool flip, bool[] gone, int x0, int y0)
    {
        if (Prop.Loose(kind) is not Prop prop) return; int w = Decor.Of(kind, look).w, have = 0; foreach (var b in list) if (b.prop is { was: true }) have++;
        // (not what the ground has in it, nor another object)
        var s = prop.Left(look, flip, (i, at) => { if (gone != null && gone[i]) return false; int x = x0 + at % w, y = y0 + at / w; return grid.In(x, y) && (grid.KindAt(x, y) != Kind.Static || grid.Get(x, y) == Mat.Actor); });
        var parts = s.Parts(); parts.Sort((p, q) => q.part.Count.CompareTo(p.part.Count)); var into = Core.Material.Rubble(prop.mat); bool first = true; foreach (var (part, px, py) in parts)
        {
            if (part.Count >= (first ? Least_ : Bit) && have < Fallen) { var b = Create(part, prop.mat, new Vector2(x0 + px + part.Mx, y0 + py + part.My), PhysicsRotate.identity, new Vector2(Random.Range(-.6f, .6f), 0), Random.Range(-28f, 28f), prop); Write(b); have++; first = false; continue; }
            first = false; if (into != Mat.Air) for (int i = 0; i < part.full.Length; i++) if (part.full[i] && Random.value < .12f) { int x = x0 + px + i % part.W, y = y0 + py + i / part.W; if (grid.Get(x, y) == Mat.Air) grid.Set(x, y, into); }
        }
    }
    // what makes it come apart; 0, nothing does
    static float Snaps(Body b) => b.prop is { snaps: > 0 } p ? p.snaps : Core.Material.All[(int)b.mat].snaps;
    // those that gave light go on giving it
    void Shed(Canvas pixels, Glow glow, int from, int to)
    {
        foreach (var b in list)
        {
            if (b.prop is not { sheds: true } p || b.cells.Count == 0 || b.x1 < from - 200 || b.x0 > to + 200) continue; lit.Clear();
            for (int k = 0; k < b.cells.Count; k++) { byte t = b.shape.tone[b.pixels[k]]; if (!p.Sheds(t)) continue; var (x, y) = b.cells[k]; int at = y / 4 * 4096 + x / 4; if (lit.Contains(at)) continue; lit.Add(at); var c = p.Colours[t]; glow.Lamp(x, y, new Vector3(c.r, c.g, c.b) * (1.1f / 255)); }
        }
    }
}
