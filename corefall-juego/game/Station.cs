using System;
using System.Collections.Generic;
using Core;
using Engine;
using Random = Engine.Random;
using Vector2 = Engine.Vector2;

// The room he plays in: he begins in the middle of it, with nothing about him. To his left, a sample of every material, close together on their shelves; to his right,
// what they do to one another. Over him three windows of open air with islands of rock, and under him three of caves, where those who act live: the deeper, the worse
public partial class App
{
    const int Oven = 5000;                               // where the furnace is told to be, as another work has its place
    const int Hole = 30;                                 // half the width of the shafts that go down
    internal void Station()
    {
        moved.Clear(); int g = Ground, mid = W / 2;
        void Fill(int x0, int y0, int x1, int y1, Mat m) { var (dx, dy) = Moved(x0); for (int y = y0 + dy; y <= y1 + dy; y++) for (int x = x0 + dx; x <= x1 + dx; x++) grid.Set(x, y, m); }
        void Box(int x0, int y0, int x1, int y1, Mat m, int thick) { Fill(x0, y0, x1, y0 + thick - 1, m); Fill(x0, y1 - thick + 1, x1, y1, m); Fill(x0, y0, x0 + thick - 1, y1, m); Fill(x1 - thick + 1, y0, x1, y1, m); }
        void Sign(float x, float y, string text) { var (dx, dy) = Moved((int)x); signs.Add((x + dx, y + dy, text)); }
        void Found(int x0, int y0, int x1, int y1, Mat m) { for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) grid.Found(x, y, m); }

        // the caves, one over another, and the ground he stands on
        const int Floors = 4; veins = Random.Range(1, 1 << 20); int deep = (g - 64) / Floors; for (int k = 0; k < Floors; k++) Cave(4, 4 + k * deep, W - 5, 3 + (k + 1) * deep);
        Found(0, 0, W - 1, 11, Mat.Rock); for (int y = 4 + Floors * deep; y < g; y++) for (int x = 4; x < W - 4; x++) grid.Found(x, y, y > g - 12 ? Mat.Rock : Stone(Vein(x, y, veins))); veins = -1; Found(0, 0, 3, H - 1, Mat.Rock); Found(W - 4, 0, W - 1, H - 1, Mat.Rock); Found(0, H - 4, W - 1, H - 1, Mat.Rock);
        player = new Player(grid, Home.x, Home.y); bodies = new Bodies(grid);
        // two shafts go down through all of them, with ledges to rest on
        foreach (int side in new[] { -1, 1 })
        {
            float x = mid + side * 330; for (int y = g + 1; y > 40; y--) { x += (Skin.Value(y, side * 40, 90, 90, 5) - .5f) * 1.6f; int half = Hole + (int)((Skin.Value(y, 9, 17, 17, 3 + side) - .5f) * 14); for (int u = -half; u <= half; u++) grid.Found((int)x + u, y, Mat.Air); if (y < g - 60 && y % 150 < 7) { int way = y / 150 % 2 == 0 ? -1 : 1; for (int u = 2; u < half + 6; u++) grid.Found((int)x + way * u, y, Mat.Rock); } }
            Sign(mid + side * 330, g + 34, "Bajar a las cuevas");
        }
        Islands(g); Halled();
        Samples(Fill, Sign);

        // the works, on three floors to his right
        int left = mid + 470; void Floor(int n) { for (int x = left - 20; x < W - 4; x++) if (x < left + 1560 || x > left + 1620) for (int y = 0; y < 6; y++) grid.Found(x, g + n * 132 - 6 + y, Mat.Rock); }
        Floor(1); Floor(2); void From(int x0, int x1, int x, int floor) => moved.Add((x0, x1, x - x0, g + floor * 132 - Second));
        From(466, 1140, left, 0); From(1186, 1680, left + 700, 0); From(2860, 3330, left + 1190, 0);
        From(1736, 2290, left, 1); From(2336, 2830, left + 580, 1); From(4100, 4460, left + 1090, 1);
        From(3420, 4060, left, 2); Works(Fill, Sign); Doings(Fill, Box, Sign); moved.Add((Oven, Oven + 70, left + 680 - Oven, g + 264 - First)); moved.Add((4495, 4615, left + 780 - 4495, g + 264 - First)); Crucibles(Fill, Sign);

        // things to push, break and shoot at, near him but out of his way
        moved.Clear(); void Drop(float x, float up, Prop p) => bodies.Drop(new Vector2(x, g + up), p); Drop(mid - 60, 4, Prop.Of(Item.Rock)); Drop(mid - 74, 4, Prop.Of(Item.Rock)); Drop(mid + 118, 13.5f, Prop.Dummy); foreach (var (x, y) in new[] { (0, 0), (22, 0), (11, 20) }) Drop(mid + 170 + x, 10 + y, Prop.Crate); foreach (var (x, p) in new[] { (214, Prop.Barrel), (236, Prop.Cold), (258, Prop.Acid) }) Drop(mid + x, 9, p);
        for (int k = 0; k < Floors; k++) bodies.Strew(30, 14 + k * deep, W - 30, (k + 1) * deep - 10, Prop.Lamps, 26);
        for (int k = 0; k < Floors; k++) Sign(mid - 330, 60 + (Floors - 1 - k) * deep + deep / 2, "Nivel " + (k + 1));
        peoples = () => People(Floors, deep);
    }

    // islands in the air over him, some with a light on them; right over him there is none
    void Islands(int g)
    {
        int mid = W / 2; var made = new List<(float x, float y, float w, float h)>();
        for (int n = 0; n < 400 && made.Count < 34; n++)
        {
            float w = Random.Range(46f, 150f), h = Random.Range(13f, 34f), x = Random.Range(w + 20, W - w - 20), y = Random.Range(g + 1010f, H - 90f); if (Mathf.Abs(x - mid) < w + 120 || made.Exists(m => Mathf.Abs(m.x - x) < m.w + w + 46 && Mathf.Abs(m.y - y) < m.h + h + 58)) continue; made.Add((x, y, w, h));
            var stone = Random.value < .55f ? Mat.Rock : Random.value < .5f ? Mat.Granite : Mat.Obsidian; for (int v = -(int)h * 2; v <= 8; v++) for (int u = -(int)w; u <= w; u++) { float a = u / w, top = 3 * Skin.Value(x + u, y, 24, 24, 8), foot = h * 1.9f * (1 - a * a) * (.45f + .75f * Skin.Value(x + u, y + v * .3f, 26, 60, 9)); if (Mathf.Abs(a) < 1 && v <= top * (1 - a * a * a * a) && v >= -foot) grid.Found((int)x + u, (int)y + v, stone); }
        }
        bodies.Strew(20, g + 960, W - 20, H - 40, Prop.Lamps, 16);
    }

    // one of everything, on shelves: what stands in blocks, what is loose or runs in cups, and gas shut in glass
    void Samples(Action<int, int, int, int, Mat> Fill, Action<float, float, string> Sign)
    {
        const int Cell = 46, Tall = 74, Deep = 24, Wide = 34; int g = Ground, right = W / 2 - 470, across = (right - 24) / Cell, x = 0, row = 0;
        void Shelf(int n) { if (n > 0) for (int y = 0; y < 6; y++) for (int u = 10; u < right + 14; u++) if (u < 60 || u > 104) grid.Found(u, g + n * Tall - 6 + y, Mat.Rock); }
        (int x, int y) Next() { if (x == across - 2) { x = 0; Shelf(++row); } return (right - ++x * Cell, g + row * Tall); }
        void Group(Kind kind, Action<Mat, int, int> put, params Mat[] but) { for (int i = 1; i < Core.Material.All.Length; i++) { var m = (Mat)i; if (m == Mat.Actor || m == Mat.Alloy || Core.Material.All[i].kind != kind || Array.IndexOf(but, m) >= 0) continue; var (sx, sy) = Next(); put(m, sx, sy); Sign(sx + Wide / 2, sy + (x % 2 == 0 ? 44 : 56), kind == Kind.Gas && m == Mat.Fumes ? "Inflamable" : kind == Kind.Gas && m == Mat.Heavy ? "Pesado" : NameOf(m)); } }
        // (a cup that what is in it neither eats nor melts)
        void Cup(Mat m, int sx, int sy) { var of = m is Mat.Acid or Mat.Molecular ? Mat.Glass : Mat.Granite; Fill(sx, sy, sx + Wide - 1, sy + 3, of); Fill(sx, sy, sx + 3, sy + Deep + 7, of); Fill(sx + Wide - 4, sy, sx + Wide - 1, sy + Deep + 7, of); }
        Group(Kind.Static, (m, sx, sy) => { Fill(sx, sy, sx + 27, sy + 27, m); });
        x = across - 2; Group(Kind.Powder, (m, sx, sy) => { Cup(m, sx, sy); if (m == Mat.Phosphorus) { Fill(sx + 4, sy + 4, sx + Wide - 5, sy + 16, m); Fill(sx + 4, sy + 17, sx + Wide - 5, sy + Deep + 2, Mat.Water); } else Fill(sx + 4, sy + 4, sx + Wide - 5, sy + Deep, m); });
        x = across - 2; Group(Kind.Liquid, (m, sx, sy) => { Cup(m, sx, sy); Fill(sx + 4, sy + 4, sx + Wide - 5, sy + Deep, m); if (Core.Material.All[(int)m].life > 0 || m == Mat.Freezing || Core.Material.All[(int)m].sets != Mat.Air) kept.Add((m, sx + 4, sy + 4, sx + Wide - 5, sy + Deep)); });
        Group(Kind.Gas, (m, sx, sy) => { Fill(sx, sy, sx + Wide - 1, sy + 33, Mat.Glass); Fill(sx + 3, sy + 3, sx + Wide - 4, sy + 30, m); kept.Add((m, sx + 3, sy + 3, sx + Wide - 4, sy + 30)); });
    }

    // who lives where: the caves in stretches, each of one side, and so many together; and some of those that fly among the islands
    void People(int floors, int deep)
    {
        if (!populated) return; var sides = new[] { Faction.Company, Faction.Plague, Faction.Machines, Faction.Abyss, Faction.Scavengers, Faction.Stones }; const int Stretch = 520;
        for (int k = 0; k < floors; k++)
        {
            int level = floors - k, y0 = 14 + k * deep, y1 = (k + 1) * deep - 12;
            for (int x0 = 30, n = Random.Range(0, 6); x0 + Stretch < W; x0 += Stretch, n++) { var all = Array.FindAll(ActorType.All, t => t.side == sides[n % 6] && t.level <= level && t.level >= level - 1); if (all.Length == 0) all = Array.FindAll(ActorType.All, t => t.level == level); for (int i = Mathf.Max(1, 4 - level / 2); i > 0; i--) Settle(all[Random.Range(0, all.Length)], x0, y0, x0 + Stretch, y1); }
        }
        var flies = Array.FindAll(ActorType.All, t => t.gait == Gait.Flies && t.level < 3); for (int i = 0; i < 9; i++) Settle(flies[Random.Range(0, flies.Length)], 60, Ground + 700, W - 60, H - 60);
    }
    public bool populated = true;
    // where there is room for it, on the ground if it does not fly
    void Settle(ActorType t, int x0, int y0, int x1, int y1)
    {
        for (int n = 0; n < 200; n++)
        {
            int x = Random.Range(x0, x1), y = Random.Range(y0, y1); bool Free(int X, int Y) { for (int v = 0; v < t.box.h; v += 3) for (int u = -t.box.w / 2; u <= t.box.w / 2; u += 3) if (grid.KindAt(X + u, Y + v) != Kind.Empty) return false; return true; }
            if (!Free(x, y)) continue; if (t.gait != Gait.Flies) { while (y > y0 && Free(x, y - 1)) y--; if (y <= y0) continue; } if ((new Vector2(x, y) - new Vector2(Home.x, Home.y)).magnitude < 520) continue; if (actors.Add(t, new Vector2(x, y)) != null) return;
        }
    }
}
