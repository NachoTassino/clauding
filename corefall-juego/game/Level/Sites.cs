using System;
using System.Collections.Generic;
using Core;
using Engine;
using Vector2 = Engine.Vector2;

// What is in each of the structures of the map, put there the first time all of it is in the window: by dice of its own, within its own numbers, so that no two are alike. The
// ground of it, hollow and solid, is the map's (see Map.Cut); here goes what stands, hangs, shines, lies or lives in it. A new one is a rule in Map.Rules, its shapes there and a method here
public partial class App
{
    const int Altars_ = 1000; public bool furnishes = true;                        // for the tests that want only the ground of a level
    // (all of it at once stops the game for an instant: a little in each step, see Along)
    void Furnish() => growing = level != null && furnishes;

    sealed partial class Furnisher
    {
        readonly App a; readonly Map.Site s; readonly System.Random d; readonly int cx, cy; readonly List<(int x, int w, int f)> taken = new List<(int, int, int)>(); bool learnt; const int P = Map.Point;
        public Furnisher(App a, Map.Site s) { this.a = a; this.s = s; d = new System.Random(s.seed); (cx, cy) = a.Corner; }
        float F(float lo, float hi) => lo + (hi - lo) * (float)d.NextDouble(); int I(int lo, int hi) => d.Next(lo, Math.Max(lo, hi) + 1); bool Yes(float p) => d.NextDouble() < p; T Any<T>(params T[] l) => l[d.Next(l.Length)];
        // a point of the map in cells of the window: the left end of it, or its foot
        int X(float px) => (int)((px + .5f) * P) - cx; int Y(float py) => (int)(py * P) - cy;
        bool Stands(int x, int y) => a.Ground_(x, y);
        int Floor(int x, int y) { for (int n = 0; n < 500 && !Stands(x, y - 1); n++) y--; for (int n = 0; n < 200 && Stands(x, y); n++) y++; return y; }
        int Roof(int x, int y) { for (int n = 0; n < 500 && !Stands(x, y); n++) y++; return y; }

        Deco Put(string kind, int n, int x, int y, bool? flip = null, Deco.How how = Deco.How.Fixed) { int many = Decor.Many(kind); if (many == 0) return null; var o = new Deco { kind = kind, look = n < 0 ? d.Next(many) : n % many, x = x + cx, y = y + cy, flip = flip ?? Yes(.5f), how = how }; a.level.decos.Add(o); return o; }
        // on the ground under (x, y), as low as the lowest of what is under it but never deep in it; and not upon another, but in the nearest place there is on the same ground
        Deco Set(string kind, int n, int x, int y, bool? flip = null)
        {
            int many = Decor.Many(kind); if (many == 0) return null; if (n < 0) n = d.Next(many); var p = Decor.Of(kind, n); bool way = flip ?? Yes(.5f); int near = Floor(x, y); if (!Spot(ref x, y, p.w, p.h, near, p, way)) return null; return Put(kind, n, x, Feet(p, way, x, Floor(x, y), out _), way, Deco.How.Rests);
        }
        // where its foot is for all that it stands on to be on the ground, or in it; and how deep in it the rest goes for that
        int Feet(Decor.Pic p, bool flip, int x, int y, out int deep) { int low = int.MaxValue, high = int.MinValue; foreach (var (u, v) in p.feet) { int at = Floor(flip ? x - p.ax - 1 - u : x + p.ax + u, y + 6) - Math.Max(0, v + p.ay); low = Math.Min(low, at); high = Math.Max(high, at); } deep = high - low; return low; }
        bool Spot(ref int x, int y, int w, int h, int near, Decor.Pic p = null, bool flip = false)
        {
            if (!learnt) { learnt = true; foreach (var o in a.level.decos) if (o.how == Deco.How.Rests && Math.Abs(o.x - cx - x) < 1300 && Math.Abs(o.y - cy - y) < 500 && o.Pic is Decor.Pic q) taken.Add((o.x - cx, q.w, o.y - cy)); }      // (what others put there before)
            bool Free(int u) { int g = Floor(u, y); foreach (var (q, wide, f) in taken) if (Math.Abs(q - u) < (w + wide) * .5f + 2 && Math.Abs(f - g) < 40) return false; return Math.Abs(g - near) < 26 && !Stands(u, g + Math.Max(3, h * 2 / 3)) && Math.Abs(Floor(u - w / 3, g + 6) - g) < 9 && Math.Abs(Floor(u + w / 3, g + 6) - g) < 9; }
            for (int turn = p == null ? 1 : 0; turn < 2; turn++) for (int k = 0; k < 130; k++) { int u = x + (k % 2 == 0 ? k : -k) * 2; if (!Free(u) || p != null && (Feet(p, flip, u, Floor(u, y), out int deep) < 0 || deep > (turn == 0 ? Math.Clamp(h / 6, 3, 6) : Math.Clamp(h / 3, 5, 11)))) continue; x = u; taken.Add((x, w, Floor(x, y))); return true; } return false;
        }
        // from the roof over (x, y), or as near as it is even enough: all of its root is in the rock, by the highest of the roof over it. With no such place, nothing
        Deco Hang(string kind, int n, int x, int y, bool? flip = null)
        {
            int many = Decor.Many(kind); if (many == 0) return null; if (n < 0) n = d.Next(many); var p = Decor.Of(kind, n); bool way = flip ?? Yes(.5f); int bx = 0, by = 0, least = Math.Clamp(p.h / 3, 5, 16) + 8;
            for (int k = 0; k < 25 && least > 4; k++) { int u = x + (k % 2 == 0 ? 1 : -1) * ((k + 1) / 2) * 5; if (Stands(u, y)) continue; int at = Tops(p, way, u, y, out int deep); if (deep + k / 3 < least) (least, bx, by) = (deep + k / 3, u, at); } return by == 0 ? null : Put(kind, n, bx, by, way, Deco.How.Hangs);
        }
        int Tops(Decor.Pic p, bool flip, int x, int y, out int deep)
        {
            int low = int.MaxValue, high = int.MinValue; deep = 9999; for (int k = 0; k < p.tops.Count; k++) { var (u, v) = p.tops[k]; int X = flip ? x - p.ax - 1 - u : x + p.ax + u; if (Stands(X, y)) return 0; int up = Roof(X, y); if (up > y + 480) return 0; up -= v; low = Math.Min(low, up); high = Math.Max(high, up); if (high - low > 24) return 0; } deep = high - low; return high - p.ay + 1;
        }
        bool Lamp(string name, int x, int y) { var p = Prop.Any(name); if (p.mount == Prop.Mount.None) y = Floor(x, y) + 8; return a.bodies.Hang(new Vector2(x, y), p) != null; }
        // an object like any other, on its foot
        void Thing(Prop p, int x, int y) { var pic = p.kind == null ? null : Decor.Of(p.kind, 0); int w = pic?.w ?? 20, h = pic?.h ?? 20; if (Spot(ref x, y, w, h, Floor(x, y))) a.bodies.Drop(new Vector2(x, Floor(x, y) + h / 2 + 3), p); }
        Actor Who(string id, int x, int y, bool flies = false) { var c = a.actors.Add(ActorType.Of(id), new Vector2(x, flies ? y : Floor(x, y) + 1)); return c; }
        void Crates(int x, int y, int many) { if (many < 1) return; int wide = Math.Min(3, many) * 22; if (!Spot(ref x, y, wide, 30, Floor(x, y))) return; int f = Floor(x, y); for (int i = 0; i < many; i++) a.bodies.Drop(new Vector2(x + (i % 3 - (Math.Min(3, many) - 1) * .5f) * 22 + I(-1, 1), f + 11 + i / 3 * 21), Yes(.7f) ? Prop.Crate : Prop.Made[0]); }

        // ---- what one takes: weapons by how good they are, and parts; the common ones, or any there is
        static readonly Part[] Common = { Module.Two, Module.Faster, Module.Harder, Module.Quick, Module.Bounce, Module.Longer, Module.Focus, Projectile.Trigger, Projectile.Timed, Projectile.Ball, Projectile.Pellets, Projectile.Digger, Projectile.Bomb, Projectile.Fire, Projectile.Saw };
        void Arm(int x, int y, bool good) { var o = new Deco(); Holds(o, good, good ? .5f : .15f); if (Set("arma", Look((Weapon)o.holds), x, y) is Deco d_) d_.holds = o.holds; }
        void Holds(Deco o, bool good, float rare) { var type = WeaponType.Found(d, a.level.number, good); var w = Weapon.Born(type, d); int n = (good ? I(2, 3) : I(1, 2)) + type.level / 2; for (int k = 0; k < n; k++) w.slots[d.Next(w.slots.Length)] = Piece(rare); o.holds = w; }
        Part Piece(float rare) { Part p = !Yes(rare) ? Any(Common) : Yes(.35f) ? Module.Found(d) : Any(Projectile.All); return p is Projectile { of: not null } one && Yes(.6f) ? one.of : p; }      // (there are as many that carry as of all the rest)
        void Parts(int x, int y, int many, float rare) { for (int k = 0; k < many; k++) { var p = Piece(rare); if (Set("modulo", Look(p), x + k * 10, y) is Deco o) o.holds = p; } }

        public void All()
        {
            if (s.meets != null) { Meeting(s.meets); return; } switch (s.kind) { case "capsula": Capsule(); break; case "mina": Mine(); break; case "nido": Nest(); break; case "puesto": Post(); break; case "campamento": Camp(); break; case "derrumbe": CaveIn(); break; case "deposito": Store(); break; case "laboratorio": Laboratory(); break; case "portal": Threshold(); break; case "taller": Workshop(); break; }
        }

        // of the stone of the portal: a module on the narrow ones, a weapon on the wide
        public void Altar(int px, int py, bool large)
        {
            int x = X(px), y = Y(py) + 12; if (Set("altar", I(0, 2) + (large ? 3 : 0), x, y) is not Deco o) return; if (!large) { o.holds = Piece(.4f); return; }
            var type = WeaponType.Found(d, a.level.number, Yes(.25f)); var w = Weapon.Born(type, d); for (int k = I(1, 2) + type.level / 2; k > 0; k--) w.slots[d.Next(w.slots.Length)] = Piece(.25f); o.holds = w;
        }

        // of the last two layers (see Layers.cs): one thing of no use, and a group of creatures, each where it has room to stand or to fly
        public void Grow(int px, int py, Map.Growth g, int sort)
        {
            int x = X(px) + I(-3, 3), y = Y(py) + 6, many = Decor.Many(g.kind); if (many == 0 || Stands(x, y)) return; int n = sort < 0 ? d.Next(many) : sort * (many / 3) + d.Next(many / 3); if (g.hangs) Hang(g.kind, n, x, y); else Set(g.kind, n, x, y);
        }
        public void Shine(int px, int py, Map.Glow_ g)
        {
            int x = X(px), y = Y(py) + (g.hangs ? 2 : 6); if (Stands(x, y)) return; if (g.lamp) { Lamp(g.kind, x, y); return; } void One(int[] of, int u) { int n = of == null ? -1 : Any(of); if (g.hangs) Hang(g.kind, n, u, y); else Set(g.kind, n, u, y); }
            One(g.looks, x); if (g.small != null) for (int k = I(0, 2); k > 0; k--) One(g.small, x + Any(-1, 1) * I(26, 58));
        }
        public void Herd(int px, int py, Map.Herd h)
        {
            int x = X(px), y = Y(py) + 12, f = Floor(x, y), k = 0; foreach (var (who, least, most) in h.of) for (int n = I(least, most); n > 0; n--, k++)
            {
                int u = x + (k + 1) / 2 * (k % 2 == 0 ? 1 : -1) * I(20, 32), up = h.flies ? I(30, 60) : 0; if (Stands(u, f + 14) || Math.Abs(Floor(u, f + 14) - f) > 40) u = x + I(-4, 4); while (up > 0 && Stands(u, f + up + 14)) up -= 8; Who(who, u, f + Math.Max(14, up), up > 0);
            }
        }

        void Capsule()
        {
            int dir = s.side, x1 = X(s.spots[0].x), up = Y(s.y1) + 160, len = (s.x1 - s.x0) * P, x0 = x1 - dir * (len - 40), kind = I(0, 3); bool open = kind % 2 == 0; Set("capsula", kind, x1, up, dir < 0); if (Yes(.75f)) Set("tobera", -1, x0 + dir * (int)(len * F(.15f, .5f)), up); if (open) Set("asiento", -1, x1 + dir * I(80, 130), up); int bits = I(3, 8); for (int i = 0; i < bits; i++) Set("resto", -1, x0 + dir * (int)(len * F(-.1f, .8f)), up);
            int away = open ? I(70, 130) : I(66, 86), ex = x1 + dir * away; Set("ingeniero", open ? I(1, 5) : Any(0, 5, 7), ex, up); if (away > 90) for (int k = 58; k < away; k += 26) if (Yes(.6f)) Put("mancha", Any(0, 1), x1 + dir * k, Floor(x1 + dir * k, up) - 9); Arm(ex + dir * I(24, 40), up, false); Parts(ex + dir * 50, up, I(0, 2), .1f); if (Yes(.6f)) Set("mochila", -1, ex - dir * 20, up); if (Yes(.6f)) Set("caja-herramientas", -1, ex + dir * 62, up); if (Yes(.5f)) Set("linterna", -1, ex - dir * 30, up);
            if (Yes(.7f)) Lamp("Baliza de aterrizaje", x0 + dir * I(-40, 20), up - 60); if (Yes(.5f)) Lamp("Barra luminosa", ex + dir * 14, up); Crates(x0 + dir * (len / 3), up, I(0, 2)); int far = x1 + dir * I(210, 270); if (Yes(.33f)) Who("acechador", far, up); else if (Yes(.5f)) for (int i = I(4, 6); i > 0; i--) Who("acaro", far + i * 24 * dir - 50, up); else for (int i = I(2, 3); i > 0; i--) Who("sabueso", far + i * 40 * dir - 40, up);
        }

        void Mine()
        {
            const int h = 61; int x0 = X(s.a), x1 = X(s.b); int Base(int x) => Floor(x, Y(s.floor((x + cx) / (float)P - .5f)) + 22); var shafts = new List<int>(); foreach (var (px, up) in s.spots) { int x = X(px), b = Y(s.floor(px)); shafts.Add(x); if (up > 0) { if (Yes(.5f)) Put("escalera", -1, x - 6, b + h - 6); for (int k = 0; k < 2; k++) Hang("tela", I(2, 4), x + I(-6, 6), b + h - 10); Set("huesos", -1, x + I(-20, 20), b + 22); } else Put("pasarela", 3, x, b - 2); }
            bool Shaft(int x, int r) => shafts.Exists(q => Math.Abs(q - x) < r); bool steel = Yes(.4f); var ore = Map.Ore(s, X(s.a) + cx); int end = s.side > 0 ? x0 : x1, mouth = s.side > 0 ? x1 : x0, o = s.side;
            for (int x = x0 + 30; x < x1 - 20; x += 60) if (!Yes(.08f) && !(Shaft(x, 34) && Stands(x, Base(x) - 3) == false)) Put("riel", Yes(.7f) ? 0 : -1, x, Base(x) - 1, false, Deco.How.Rests); int every = I(84, 118); for (int x = x0 + I(24, 50); x < x1 - 24; x += every + I(-8, 8)) { int b = Base(x); if (Shaft(x, 40) || Math.Abs(b - Base(x + 20)) + Math.Abs(b - Base(x - 20)) > 12) continue; if (steel) Put("puntal-acero", Shaft(x, 80) ? 2 : -1, x, b, null, Deco.How.Rests); else Put("puntal", Shaft(x, 80) && Yes(.6f) ? I(3, 4) : I(0, 2), x, b, null, Deco.How.Rests); if (Yes(.4f) && !Shaft(x + every / 2, 60)) Hang("tablas", -1, x + every / 2, b + 30); }
            for (int x = x0 + 60; x < x1 - 30; x += I(88, 124)) { int b = Base(x); if (Shaft(x, 70) || Yes(.12f)) { if (Yes(.5f)) Hang("lampara-rota", Any(0, 1, 3), x, b + 30); else Set("lampara-rota", 2, x, b + 20); } else Lamp("Lámpara de mina", x, b + 40); if (Yes(.4f)) Hang("cable", -1, x + 45, b + 30); }
            for (int i = I(1, 3); i > 0; i--) { int x = I(x0 + 60, x1 - 60); if (!Shaft(x, 60)) Thing(Prop.Made[1], x, Base(x) + 20); } for (int i = I(2, 5); i > 0; i--) { int x = I(x0 + 60, x1 - 60); if (!Shaft(x, 70)) Crates(x, Base(x) + 20, I(1, 4)); }
            Set("pila-mineral", ore == Mat.Gold ? Any(0, 4) : ore == Mat.Copper ? 1 : 2, end + o * 30, Base(end + o * 30) + 20); Set("herramienta", 3, end + o * 66, Base(end + o * 66) + 20); for (int i = I(1, 3); i > 0; i--) { int x = I(x0 + 40, x1 - 40); Set("herramienta", I(0, 2), x, Base(x) + 20); x = I(x0 + 40, x1 - 40); Set("pila-mineral", -1, x, Base(x) + 20); } Set("cartel-mina", -1, mouth - o * 44, Base(mouth - o * 44) + 20, false);
            if (Yes(.6f)) { int x = mouth - o * I(90, 150); Set("ventilador", -1, x, Base(x) + 20, false); int look = I(0, 1); for (int k = 0; k < I(2, 4); k++) { int u = x - o * (40 + k * 62); if (!Shaft(u, 50)) Hang("conducto", look, u, Base(u) + 30, false); } }
            // (gold to take, at the face of it: it comes to him as he goes by)
            for (int v = 0; v < 8; v++) for (int u = -9; u <= 9; u++) { int x = end + o * 22 + u, y = Base(end + o * 22) + v; if (Math.Abs(u) < 10 - v && a.grid.In(x, y) && a.grid.Get(x, y) == Mat.Air) a.grid.Set(x, y, Mat.GoldDust); }
            foreach (int q in shafts) for (int i = I(1, 2); i > 0; i--) Who(Yes(.85f) ? "acaro" : Any("acaro_acido", "acaro_chispa"), q + I(-10, 10), Base(q) + 24); if (Yes(.7f)) { int x = shafts[0] + 40; Set("ingeniero", -1, x, Base(x) + 20); Arm(x + 30, Base(x) + 20, false); } else Parts(end + o * 90, Base(end + o * 90) + 20, I(1, 2), .15f);
        }

        void Nest()
        {
            int x0 = X(s.a), x1 = X(s.b), w = x1 - x0, ox = (x0 + x1) / 2, oy = Y(s.mid) + 6; bool large = s.large; int At(float t) => ox + (int)(w * t); for (int k = 0; k < Decor.Many("columna"); k++) { int tall = Decor.Of("columna", k).h; for (int t = 0; t < 50; t++) { int x = I(x0, x1), f = Floor(x, oy); if (Roof(x, f + 2) - f is int gap && gap > tall - 9 && gap < tall + 1) { Put("columna", k, x, f - 2, null, Deco.How.Rests); taken.Add((x, 14, f)); break; } } }
            int dead = large ? I(3, 4) : I(1, 2); for (int i = 0; i < dead; i++) { int x = At(((i + F(.2f, .8f)) / dead - .5f) * .8f); Set("ingeniero", -1, x, oy); if (i == 0) { if (large) Arm(x + 30, oy, true); else if (Yes(.5f)) Arm(x + 30, oy, false); Parts(x + 46, oy, large ? 2 : 1, large ? .35f : .15f); } else if (Yes(.5f)) Parts(x + 26, oy, 1, .2f); if (Yes(.3f)) Set("mochila", -1, x - 24, oy); if (Yes(.25f)) Set("linterna", -1, x + 18, oy); }
            for (int i = large ? I(6, 10) : I(3, 5); i > 0; i--) Set("huevos", I(0, 6) is int e && e > 3 && Yes(.4f) ? e : I(0, 3), At(F(-.46f, .46f)), oy); for (int i = large ? I(4, 7) : I(2, 3); i > 0; i--) Hang("saco", -1, At(F(-.45f, .45f)), oy); for (int i = large ? I(2, 5) : I(1, 2); i > 0; i--) { int x = At(F(-.4f, .4f)); if (Roof(x, oy) - Floor(x, oy) > 90) Hang("capullo", I(0, 2), x, oy); else Set("capullo", I(3, 4), x, oy); } for (int i = large ? I(6, 10) : I(3, 5); i > 0; i--) Hang("tela", I(2, 4), At(F(-.5f, .5f)), oy);
            foreach (var (px, py) in s.spots) { int x = X(px), y = Y(py); Hang("tela", I(2, 4), x, y); if (Yes(.4f)) Set("huevos", I(0, 2), x + I(-20, 20), y); if (Yes(.5f)) Set("huesos", -1, x, y); for (int i = I(1, 2); i > 0; i--) Who(Yes(.75f) ? "acaro" : Any("acaro_acido", "acaro_chispa"), x + i * 22, y); } for (int i = I(1, 3); i > 0; i--) { Set("muda", -1, At(F(-.45f, .45f)), oy); Set("huesos", -1, At(F(-.45f, .45f)), oy); }
            for (int i = I(3, 6); i > 0; i--) Lamp("Hongos luminosos", At(F(-.5f, .5f)), oy + I(-20, 40)); if (Yes(.5f)) Lamp("Farol portátil", At(F(-.3f, .3f)), oy); for (int i = large ? I(9, 13) : I(4, 6); i > 0; i--) Who("larva", At(F(-.46f, .46f)), oy); foreach (var (px, py) in s.pits) Who("acaro", X(px), Y(py)); if (large) for (int i = 0; i < 2; i++) Who("acaro", At(F(-.3f, .3f)), oy);
        }

        void Post()
        {
            int x0 = s.parts[0].x0 * P - cx, x1 = (s.parts[^1].x1 + 1) * P - cx, y0 = Y(s.floor(0)), yy = y0 + 20; string lamp = Any("Panel de techo", "Tubo de techo", "Foco industrial"); foreach (var o in s.doors) { int x = X(o.x); int side = x < x0 ? -1 : 1; Set("sacos-arena", -1, x + side * 70, yy); Thing(Prop.Made[3], side < 0 ? x0 + 34 : x1 - 34, yy); }
            // the high part has a floor half way up, and a way up to it
            foreach (var (px0, py0, px1, py1) in s.parts)
            {
                int l = px0 * P - cx, r = (px1 + 1) * P - cx, top = (py1 + 1) * P - cy, high = top - y0, up = y0 + high / 2; bool two = high > 140; if (two) { int gap = Yes(.5f) ? l + 26 : r - 66; for (int x = l; x < r; x++) if (x < gap || x > gap + 40) for (int v = 0; v < 6; v++) a.grid.Set(x, up + v, Mat.Plating); Put("escalera", 1, gap + 20, up - 46, false); Put("escalera", 1, gap + 20, y0, false); for (int k = 0; k < 9; k++) a.grid.Set(gap + (l + 26 == gap ? 34 : 6) + k - 4, up - 34, Mat.Plating); }
                for (int x = l + 40; x < r - 20; x += I(84, 124)) { if (Yes(.2f)) Hang("lampara-rota", 3, x, y0 + 40); else Lamp(lamp, x, (two ? up : top) - 14); if (two && Yes(.8f)) Lamp(lamp, x + 20, top - 12); }
                var of = new List<(string k, int n)> { ("taquilla", -1), ("generador", -1), ("mesa", -1), ("bandera", -1), ("antena", -1) }; if (Yes(.5f)) of.Add(("bandera", -1)); if (Yes(.5f)) of.Add(("tablero", -1)); if (Yes(.5f)) of.Add(("taquilla", -1)); for (int i = of.Count - 1; i > 0; i--) { int j = d.Next(i + 1); (of[i], of[j]) = (of[j], of[i]); } int n = I(3, 5); for (int i = 0; i < n && i < of.Count; i++) Set(of[i].k, of[i].n, l + 40 + (r - l - 80) * i / Math.Max(1, n - 1), two && Yes(.4f) ? up + 20 : yy, false);
                Crates(I(l + 40, r - 40), yy, I(1, 4)); if (Yes(.6f)) Thing(Prop.Made[0], I(l + 40, r - 40), two ? up + 20 : yy); if (two) { Arm(I(l + 40, r - 40), up + 20, true); Parts(I(l + 40, r - 40), up + 20, I(1, 2), .25f); Who(Any("soldado", "recluta"), I(l + 60, r - 60), up + 20); } Hang("cable", -1, (l + r) / 2, (two ? up : top) - 20); if (Yes(.4f)) Put("mancha", I(0, 1), I(l + 40, r - 40), y0 + 20);
            }
            Lamp("Luz de emergencia", x0 + 8, y0 + 74); if (Yes(.7f)) Lamp("Reflector de obra", X(s.doors[0].x) + 14, y0 + 20); for (int i = I(2, 3); i > 0; i--) Who(i == 1 && Yes(.6f) ? Any("soldado_escopeta", "soldado_quimico") : Yes(.5f) ? "soldado" : "recluta", I(x0 + 50, x1 - 50), yy); if (Yes(.4f)) Who("vigia", (x0 + x1) / 2, y0 + 62, true); if (Yes(.4f)) Set("ingeniero", -1, I(x0 + 60, x1 - 60), yy);
        }

        void Camp()
        {
            int x0 = X(s.a), x1 = X(s.b), w = x1 - x0, ox = (x0 + x1) / 2, oy = Y(s.mid) + 4; int At(float t) => ox + (int)(w * .5f * t); int fires = w > 440 ? 2 : 1; for (int i = 0; i < fires; i++) Set("fogata", -1, At(fires == 1 ? F(-.15f, .15f) : i == 0 ? F(-.45f, -.2f) : F(.2f, .45f)), oy, false); int tents = w > 460 ? I(2, 3) : I(1, 2); var spots = new List<float> { -.68f, -.42f, .3f, .56f, .72f }; for (int i = 0; i < tents; i++) { int k = d.Next(spots.Count); Set("carpa", -1, At(spots[k] + F(-.04f, .04f)), oy); spots.RemoveAt(k); }
            for (int i = I(1, 2); i > 0; i--) Set("chatarra", -1, At(Any(-1, 1) * F(.3f, .84f)), oy); Set("totem", -1, At(-.86f), oy); if (Yes(.7f)) Set("totem", -1, At(.86f), oy); for (int i = I(2, 5); i > 0; i--) Hang("trapos", -1, At(F(-.7f, .7f)), oy + 10); for (int i = I(1, 2); i > 0; i--) Set("botin", -1, At(F(-.65f, .65f)), oy); Crates(At(F(-.5f, .5f)), oy, I(1, 4)); if (Yes(.6f)) Arm(At(F(-.3f, .5f)), oy, Yes(.3f)); Parts(At(F(-.5f, .3f)), oy, I(1, 2), .2f);
            if (Yes(.5f)) Set("huesos", -1, At(F(-.4f, .4f)), oy); if (Yes(.4f)) Set("ingeniero", -1, At(F(-.6f, .6f)), oy); if (Yes(.4f)) Thing(Prop.Made[0], At(F(-.6f, .6f)), oy); for (int i = I(1, 2); i > 0; i--) Lamp("Farol portátil", At(F(-.7f, .7f)), oy); if (Yes(.5f)) Lamp("Guirnalda de lamparitas", At(F(-.4f, .4f)), oy + 20); int men = w > 440 ? I(4, 5) : I(2, 3); for (int i = 0; i < men; i++) Who(Yes(.65f) ? "carronero" : "saqueador", At((i + F(.1f, .9f)) / men * 1.5f - .75f), oy);
        }

        void CaveIn()
        {
            int x0 = X(s.a), x1 = X(s.b), px = X(s.spots[0].x), half = (int)(s.spots[0].y * P), y = Y(s.mid) + 8, ex = (px + half + x1) / 2 + 6; Set("ingeniero", Any(3, 5, 7), ex, y, false); Arm(ex + 26, y, Yes(.4f)); Parts(ex + 44, y, I(0, 2), .2f); Set("linterna", -1, ex - 26, y, true); Lamp(Any("Farol portátil", "Barra luminosa"), ex - 8, y); if (Yes(.5f)) Set("mochila", -1, ex - 16, y);
            int l = px - half; Set("derrumbe", -1, l - 24, y); if (Yes(.6f)) Set("derrumbe", -1, l - 90, y); if (Yes(.7f)) Set("puntal", I(3, 4), l - 60, y); if (Yes(.5f)) Set("puntal", I(0, 2), l - 140, y); if (Yes(.6f)) Set("caja-herramientas", -1, l - 110, y); if (Yes(.6f)) Set("herramienta", I(0, 2), l - 44, y); if (Yes(.4f)) Set("cartel-mina", 3, l - 170, y, false); if (Yes(.4f)) Thing(Prop.Made[1], l - 190, y); if (Yes(.6f)) Lamp("Lámpara de mina", l - 180, y); if (Yes(.3f)) Who("golem", l - 130, y); else for (int i = I(1, 2); i > 0; i--) Who(Yes(.6f) ? "infectado" : "acaro", l - 130 - i * 30, y);
        }

        void Store()
        {
            int x0 = s.parts[0].x0 * P - cx, x1 = (s.parts[^1].x1 + 1) * P - cx, door = Y(s.floor(0)); int Top(int x) { foreach (var p in s.parts) if (x + cx >= p.x0 * P && x + cx < (p.x1 + 1) * P) return (p.y1 + 1) * P - cy; return door + 80; } int Foot(int x) { foreach (var p in s.parts) if (x + cx >= p.x0 * P && x + cx < (p.x1 + 1) * P) return p.y0 * P - cy; return door; }
            // what one walks on, over it; and what stands in it
            bool other = s.doors.Count > 1; int ledge = I(24, 60); for (int v = 1; v <= 5; v++) { for (int x = x0; x < x0 + ledge; x++) a.grid.Set(x, door - v, s.wall); if (other) for (int x = x1 - ledge; x < x1; x++) a.grid.Set(x, door - v, s.wall); } for (int x = x0 + ledge + 34; x < x1 - (other ? ledge : 20) - 30; x += 64) if (!Yes(.22f)) { Put("pasarela", I(0, 2), x, door - 3, false); for (int u = -32; u < 32; u++) for (int v = 2; v <= 3; v++) if (a.grid.In(x + u, door - v)) a.grid.Set(x + u, door - v, Mat.Metal); }
            int tanks = x1 - x0 > 520 ? I(3, 4) : I(2, 3); for (int i = 0; i < tanks; i++) { int x = x0 + 40 + (int)((x1 - x0 - 80) * ((i + F(.25f, .75f)) / tanks)); Put("tanque", door - Foot(x) > 70 ? I(0, 4) : I(3, 4), x, Foot(x), false, Deco.How.Rests); } for (int x = x0 + 32; x < x1 - 30; x += 60) if (Yes(.8f)) Put("canio", I(0, 2), x, Math.Min(Top(x - 28), Top(x + 28)) - 16, false); for (int i = I(1, 3); i > 0; i--) { int x = I(x0 + 20, x1 - 30); Put("canio", I(3, 5), x, Top(x) - 60); } { int x = I(x0 + 40, x1 - 40); Put("bomba", -1, x, Foot(x), false, Deco.How.Rests); } for (int i = I(1, 2); i > 0; i--) Put("tablero", -1, I(x0 + 30, x1 - 30), door + 8, false);
            for (int i = I(2, 5); i > 0; i--) { int x = I(x0 + 24, x1 - 24); a.bodies.Drop(new Vector2(x, Foot(x) + 14 + i % 2 * 24), s.liquid == Mat.Acid ? Prop.Acid : Any(Prop.Barrel, Prop.Barrel, Prop.Cold)); } if (s.liquid != Mat.Acid) for (int i = I(1, 3); i > 0; i--) a.bodies.Drop(new Vector2(I(x0 + ledge + 14, x1 - 24), door - 24), Prop.Crate);
            Set("ingeniero", -1, x0 + 22, door + 10); int far = other ? x1 - 24 : x1 - I(50, 90); Arm(far, door + 12, true); Parts(far - 20, door + 12, I(1, 3), .3f); for (int x = x0 + 46; x < x1 - 20; x += I(96, 150)) if (Yes(.34f)) Hang("lampara-rota", 3, x, door + 40); else Lamp(s.seed % 2 == 0 ? "Foco industrial" : "Tubo de techo", x, door + 44); Lamp("Luz de emergencia", x0 + 8, door + 44); if (s.liquid == Mat.Water) Who("medusa", (x0 + x1) / 2, door + 40, true); else if (s.liquid == Mat.Acid) { Who("acaro_acido", x0 + 40, door + 8); Who("acaro_acido", x1 - 40, door + 8); } else Who("dron_fuego", (x0 + x1) / 2, door + 40, true);
        }

        void Laboratory()
        {
            int y0 = Y(s.floor(0)), yy = y0 + 20; bool power = Yes(.65f); for (int i = 0; i < s.parts.Count; i++)
            {
                var p = s.parts[i]; int x = p.x0 * P - cx, r = (p.x1 + 1) * P - cx, top = (p.y1 + 1) * P - cy; if (i > 0) for (int v = 57; y0 + v < top; v++) for (int u = -6; u < 8; u++) a.grid.Set(x + u, y0 + v, Mat.Tile); Put("puerta", i == 0 ? 1 : I(1, 3) == 3 ? 2 : 1, x + (i == 0 ? -10 : 1), y0, false);
                int a0 = x + 24, a1 = r - 16, at = a0, kind = i == 1 ? 0 : i == 0 ? I(1, 2) : I(0, 2);      // 0: what grows in glass, 1: desks, 2: beds
                while (at < a1 - 30) { string k = kind switch { 0 => Yes(.93f) ? "tubo" : "consola", 1 => Yes(.6f) ? "consola" : Yes(.5f) ? "taquilla" : "tablero", _ => Yes(.7f) ? "camilla" : "consola" }; int n = k == "tubo" ? !power && Yes(.6f) ? I(3, 4) : -1 : k == "taquilla" ? 0 : -1, step = k == "tubo" ? 30 : k == "tablero" ? 24 : 42; if (at + step > a1) break; if (Yes(.82f)) Set(k, n, at + step / 2, yy, false); at += step + I(0, 14); }
                for (int q = I(1, 2); q > 0; q--) Put("mancha", -1, I(a0, a1 - 14), y0 + I(6, 34)); if (Yes(.4f)) Set("ingeniero", -1, I(a0, a1 - 10), yy); int lamp = (a0 + a1) / 2; if (power && !Yes(.25f)) { Lamp(Yes(.6f) ? "Tubo de techo" : "Panel de techo", lamp - 30, top - 12); if (r - x > 180) Lamp("Tubo de techo", lamp + 50, top - 12); } else { Hang("lampara-rota", 3, lamp, top - 12); Lamp("Luz de emergencia", a0 - 8, y0 + 52); } if (Yes(.4f)) Lamp("Cartel de salida", a0 - 8, y0 + 62);
                for (int q = i == 0 ? I(0, 1) : I(1, 2); q > 0; q--) Who(Yes(.6f) ? "infectado" : Any("hinchado", "infectado_blindado", "infectado_ardiente"), I(a0 + 8, a1 - 20), yy); if (i == s.parts.Count - 1) { Arm(a1 - 40, yy, true); Parts(a1 - 60, yy, I(2, 3), .6f); }
            }
        }

        // a pod that still works, and what is left of who saw to it
        void Workshop()
        {
            int x = X(s.spots[0].x), y = Y(s.spots[0].y) + 20, x0 = s.parts[0].x0 * P - cx, x1 = (s.parts[^1].x1 + 1) * P - cx, f = Floor(x, y); taken.Add((x, 88, f)); Set("caja-herramientas", -1, x + s.side * 60, y); if (Yes(.7f)) Set("mesa", -1, x - s.side * 74, y); if (Yes(.6f)) Set("taquilla", -1, I(x0 + 20, x1 - 20), y); Set("chatarra", -1, I(x0 + 20, x1 - 20), y); if (Yes(.6f)) Set("chatarra", -1, I(x0 + 20, x1 - 20), y); if (Yes(.55f)) Set("ingeniero", -1, x + s.side * I(56, 90), y);
            for (int k = I(1, 3); k > 0; k--) { int u = I(x0 + 24, x1 - 24); if (Math.Abs(u - x) > 46) Hang("cable", -1, u, y + 20); } for (int k = I(1, 2); k > 0; k--) { int u = I(x0 + 24, x1 - 24); if (Math.Abs(u - x) > 40) Hang("lampara-rota", Any(0, 1, 3), u, y); } if (Yes(.7f)) Lamp("Farol portátil", x + s.side * 48, y); if (Yes(.4f)) Hang("tela", -1, x0 + 20, y); Crates(I(x0 + 30, x1 - 30), y, I(0, 3)); for (int k = 0; k < 2; k++) if (Yes(.6f)) Put("mancha", Any(3, 4, 5), I(x0 + 30, x1 - 30), f - 8); if (Yes(.4f)) Parts(I(x0 + 24, x1 - 24), y, 1, .2f);
            if (Yes(.35f)) Who(Any("soldador", "torreta", "acechador"), s.side > 0 ? x1 - 40 : x0 + 40, y); else if (Yes(.4f)) for (int k = I(2, 3); k > 0; k--) Who("acaro", (s.side > 0 ? x1 - 30 : x0 + 30) + k * 9, y);
        }

        // nothing lives in it. What was there before anyone, and what those who came to look at it left
        void Threshold()
        {
            int x0 = X(s.a), x1 = X(s.b), px = X(s.spots[0].x), y = Y(s.spots[0].y), arch = I(0, 2); int Low(int x) => Floor(x, Y(s.floor((x + cx) / (float)P - .5f)) + 24); Put("arco", arch, px, y - 1, false); taken.Add((px, 74, y)); taken.Add((X(s.spots[1].x), Map.PodsWide * P, Low(X(s.spots[1].x)))); { int gx = X(s.spots[2].x), gy = Low(gx); Put("idolo", 0, gx, gy - 3, false); taken.Add((gx, 76, gy)); } foreach (var (vx, vy) in s.veils) { Put("umbral", -1, X(vx), Y(vy), null); taken.Add((X(vx), 60, Low(X(vx)))); }
            int pillars = I(3, 5); for (int i = 0; i < pillars; i++) { int side = i % 2 == 0 ? -1 : 1, x = px + side * I(56, Math.Max(60, (side < 0 ? px - x0 : x1 - px) - 40)); Set("pilar", -1, x, Low(x) + 20); } for (int i = I(1, 2); i > 0; i--) { int side = i == 2 ? -1 : Any(-1, 1), x = px + side * I(52, 120); Set("guardian", -1, x, Low(x) + 20, side > 0); } for (int i = I(1, 3); i > 0; i--) { int x = I(x0 + 40, x1 - 40); Set("losa", -1, x, Low(x) + 20); }
            for (int i = I(6, 10); i > 0; i--) { int x = I(x0 + 20, x1 - 20); Set("cristal", -1, x, Low(x) + 20); } if (Yes(.75f)) { int x = Mathf.Clamp(px + Any(-1, 1) * I(60, 150), x0 + 60, x1 - 60); Set("sensor", -1, x, Low(x) + 20, x > px); if (Yes(.6f)) Set("sensor", -1, x + I(-40, 40), Low(x) + 20, x > px); if (Yes(.5f)) Set("mesa", -1, Mathf.Clamp(x + I(-70, 70), x0 + 50, x1 - 50), Low(x) + 20, false); } for (int i = I(1, 3); i > 0; i--) { int x = px + I(-90, 90); Set("ofrenda", -1, x, Low(x) + 20); }
            for (int i = I(8, 13); i > 0; i--) { int x = I(x0 + 14, x1 - 14); Hang("raiz", -1, x, Low(x) + 40); } for (int i = I(5, 9); i > 0; i--) { int x = px + I(-105, 105); Put("piedra-flotante", -1, x, y + I(Math.Abs(x - px) < 40 ? 92 : 44, 104), null, Deco.How.Floats) .own = d.Next(1000); } if (Yes(.5f)) { int x = px + Any(-1, 1) * I(50, 130); Set("ingeniero", Any(4, 6, 7), x, Low(x) + 20, x > px); if (Yes(.5f)) Set("linterna", -1, x + 20, Low(x) + 20); }
        }
    }
}
