using System;
using System.Collections.Generic;
using Core;
using Engine;

// What the engine does and is not seen, drawn over the room: each by itself, from the options (see Front) with the debug mode on; F10 puts it all on and off
public partial class App
{
    // `about`: what is seen, for the options
    public sealed class Sign_ { public string id, name, about; public Action<App, Pen> draws; }
    static readonly Color Good = new Color(.35f, .95f, .45f), Idle = new Color(.6f, .62f, .7f), Waits = new Color(.35f, .55f, 1), Hot = new Color(1, .5f, .15f), Bad = new Color(1, .25f, .25f), His = new Color(.3f, .95f, 1), Odd_ = new Color(.95f, .45f, 1), Gold = new Color(1, .85f, .3f);
    static readonly string[] States = { "descansa", "pasea", "busca", "persigue", "huye", "muerta" };      // (as Actor.State)
    readonly List<(int x, int y, int r, int age)> booms = new List<(int x, int y, int r, int age)>();

    // draws with cells of the room, and leaves out what is not in the window
    public sealed class Pen
    {
        public float x, y; public int scale; public Vector2 On(float cx, float cy) => new Vector2(x + cx * scale, y + (App.H - cy) * scale);
        bool Out(float x0, float y0, float x1, float y1) { var a = On(x0, y1); var b = On(x1, y0); return b.x < 0 || b.y < 0 || a.x > Screen.width || a.y > Screen.height; }
        public void Box(float x0, float y0, float x1, float y1, Color c, float fill = 0) { if (Out(x0, y0, x1, y1)) return; var a = On(x0, y1); var b = On(x1, y0); if (fill > 0) GUI.Fill(new Rect(a.x, a.y, b.x - a.x, b.y - a.y), new Color(c.r, c.g, c.b, fill)); GUI.Line(a, new Vector2(b.x, a.y), c); GUI.Line(new Vector2(b.x, a.y), b, c); GUI.Line(b, new Vector2(a.x, b.y), c); GUI.Line(new Vector2(a.x, b.y), a, c); }
        public void Line(Vector2 from, Vector2 to, Color c) { if (!Out(Mathf.Min(from.x, to.x), Mathf.Min(from.y, to.y), Mathf.Max(from.x, to.x), Mathf.Max(from.y, to.y))) GUI.Line(On(from.x, from.y), On(to.x, to.y), c); }
        public void Ring(Vector2 at, float r, Color c) { if (Out(at.x - r, at.y - r, at.x + r, at.y + r)) return; var was = at + new Vector2(r, 0); for (int k = 1; k <= 24; k++) { var next = at + new Vector2(Mathf.Cos(k * Mathf.PI / 12), Mathf.Sin(k * Mathf.PI / 12)) * r; Line(was, next, c); was = next; } }
        public void Shape(PhysicsBody b, Color c) { foreach (var (points, radius) in b.Outlines()) { if (points.Length == 1) { Ring(points[0] * CellsPerMetre, radius * CellsPerMetre, c); continue; } for (int k = 0; k < points.Length; k++) Line(points[k] * CellsPerMetre, points[(k + 1) % points.Length] * CellsPerMetre, c); } }
        public void Say(Toolbar bar, float cx, float cy, string text) { if (!Out(cx - 60, cy - 10, cx + 60, cy + 10)) bar.Sign(On(cx, cy), text, false); }
    }

    public static readonly Sign_[] Signs_ =
    {
        new Sign_ { id = "he", name = "Hitbox del jugador", about = "Celeste: su caja. Amarillo: hacia dónde va", draws = (a, p) =>
        {
            var he = a.player; if (he.Dead) return; if (he.Down) p.Box(he.X + (Player.Wide - Player.Tall) / 2, he.Y, he.X + (Player.Wide + Player.Tall) / 2, he.Y + Player.Wide, His); else p.Box(he.Cx, he.Cy, he.Cx + Player.Wide, he.Cy + Player.Tall, His, .12f);
            var mid = new Vector2(he.X + Player.Wide * .5f, he.Y + Player.Tall * .5f); p.Line(mid, mid + new Vector2(he.Vx, he.Vy) * 12, Gold);
        } },
        new Sign_ { id = "actors", name = "Hitbox de criaturas", about = "Verde: tranquila. Rojo: te persigue. Violeta: persigue a otra. Azul: congelada por lejos", draws = (a, p) =>
        { foreach (var c in a.actors.list) p.Box(c.X0, c.y, c.X0 + c.W, c.y + c.H, c.Dead ? Idle : !c.awake ? Waits : c.him ? Bad : c.foe != null ? Odd_ : Good, .1f); } },
        new Sign_ { id = "minds", name = "Decisiones de criaturas", about = "Su camino, a quién va, qué oyó, y su estado y vida", draws = (a, p) =>
        {
            foreach (var c in a.actors.list)
            {
                if (c.Dead || !c.awake) continue; if (c.way != null) for (int k = Math.Max(1, c.at); k < c.way.Count; k++) p.Line(new Vector2(c.way[k - 1].x, c.way[k - 1].y), new Vector2(c.way[k].x, c.way[k].y), Gold);
                if (c.him) p.Line(c.Middle, new Vector2(a.player.X + Player.Wide * .5f, a.player.Y + Player.Tall * .5f), Bad); else if (c.foe != null) p.Line(c.Middle, c.foe.Middle, Odd_); else if (c.since < 300) p.Line(c.Middle, c.heed, Idle);
                p.Say(a.bar, c.x, c.y + c.H + 12, c.type.name + "  " + States[(int)c.state] + "  " + Mathf.CeilToInt(c.life));
            }
        } },
        new Sign_ { id = "bodies", name = "Colisión de objetos", about = "Las formas que usa la física. Verde: en movimiento. Gris: quieto. Azul: espera su turno", draws = (a, p) =>
        { foreach (var b in a.bodies.list) p.Shape(b.physics, b.waits ? Waits : b.physics.awake ? Good : Idle); } },
        new Sign_ { id = "ground", name = "Colisión del terreno", about = "Los rectángulos en que la física ve el terreno", draws = (a, p) =>
        { foreach (var b in a.bodies.Grounds) p.Shape(b, new Color(1, .6f, .3f, .8f)); } },
        new Sign_ { id = "shots", name = "Proyectiles y explosiones", about = "Hacia dónde va cada disparo, y hasta dónde llega cada explosión", draws = (a, p) =>
        { foreach (var s in a.shots.list) { p.Line(s.at, s.at + s.speed * 6, Gold); p.Ring(s.at, 3, Gold); } foreach (var (x, y, r, age) in a.booms) p.Ring(new Vector2(x, y), r, new Color(1, .3f, .2f, 1 - age / 60f)); } },
        new Sign_ { id = "blocks", name = "Cuadros activos", about = "Lo que se revisa en cada paso, dentro de cada bloque de 64 por 64", draws = (a, p) =>
        { for (int b = 0; b < a.grid.Pieces; b++) if (a.grid.Active(b) is (int, int, int, int) r) p.Box(r.Item1, r.Item2, r.Item3 + 1, r.Item4 + 1, Good, .08f); } },
        new Sign_ { id = "zones", name = "Zonas del mundo", about = "Verde: activa. Amarillo: en su turno, o recién dejada. Azul: en espera", draws = (a, p) =>
        { for (int z = 0; z < a.grid.Zones; z++) { int x = z % a.grid.ZonesWide * Cells.Zone, y = z / a.grid.ZonesWide * Cells.Zone, is_ = a.grid.State(z); p.Box(x + 1, y + 1, Math.Min(W, x + Cells.Zone) - 1, Math.Min(H, y + Cells.Zone) - 1, is_ == 2 ? Good : is_ == 1 ? Gold : Waits, .05f); } } },
        new Sign_ { id = "heat", name = "Bloques con calor", about = "Donde se calcula la temperatura", draws = (a, p) =>
        { foreach (int b in a.grid.Warmed) { var (x, y) = a.grid.Corner(b); p.Box(x + 2, y + 2, x + Cells.Block - 2, y + Cells.Block - 2, Hot, .08f); } } },
        new Sign_ { id = "liquids", name = "Superficies de líquidos", about = "Donde el juego lee el nivel de cada líquido, y a qué altura", draws = (a, p) =>
        { foreach (var s in a.grid.surfaces) { foreach (var (x, top) in s.columns) p.Line(new Vector2(x, top + 1), new Vector2(x + 1, top + 1), His); if (s.columns.Count > 12) { int x0 = s.columns[0].x, x1 = s.columns[s.columns.Count - 1].x; p.Line(new Vector2(Mathf.Min(x0, x1), s.level), new Vector2(Mathf.Max(x0, x1), s.level), new Color(1, 1, 1, .5f)); } } } },
        new Sign_ { id = "sight", name = "Rayos de la vista", about = "Hasta dónde llega lo que ve, en cada dirección", draws = (a, p) =>
        { if (!a.dark || a.sight == null) return; foreach (var (from, to) in a.sight.Reaches()) p.Line(from, to, new Color(1, 1, .7f, .35f)); } },
    };
    public static bool Showing(string id) => Options.now.debug && Options.now.seen.Contains(id);

    void Debugs(float x, float y, int scale)
    {
        if (!Options.now.debug) return; var pen = new Pen { x = x, y = y, scale = scale }; foreach (var s in Signs_) if (Options.now.seen.Contains(s.id)) s.draws(this, pen);
    }
    void Booms() { if (!Options.now.debug) { booms.Clear(); return; } for (int i = booms.Count - 1; i >= 0; i--) { var b = booms[i]; if (++b.age > 60) booms.RemoveAt(i); else booms[i] = b; } foreach (var (bx, by, r, _) in grid.blasts) booms.Add((bx, by, r, 0)); }
}
