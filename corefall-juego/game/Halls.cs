using System;
using System.Collections.Generic;
using Core;
using Engine;

// In the room where he tries things, over the shelves: a hall of each of the four kinds of place, built of its own stones, with a pool of each of its liquids and all that is fixed in it. One comes in from below, by a hole in the floor of each
public partial class App
{
    const int HallWide = 1068, HallFloor = 46, HallHigh = 250; static int HallFoot => Ground + 600 + HallFloor;
    sealed record Hall_(string name, Mat wall, Mat[] stones, Mat[] pours, (string kind, int look, Deco.How how, int x, int y)[] has);
    static readonly Hall_[] Halls =
    {
        new Hall_("Abismo", Mat.Folded, new[] { Mat.EyeBasalt, Mat.Lightless, Mat.Folded, Mat.Singing, Mat.VoidGlass, Mat.StarIron }, new[] { Mat.Ichor, Mat.Void, Mat.LiquidLight, Mat.Veil }, new[]
            { ("ojo-enterrado", 0, Deco.How.Fixed, 130, 150), ("grieta-cielo", 0, Deco.How.Fixed, 300, 100), ("grieta-cielo", 2, Deco.How.Fixed, 420, 110), ("tentaculos", 1, Deco.How.Rests, 580, 0), ("absorbidos", 2, Deco.How.Rests, 670, 0), ("flor-manos", 0, Deco.How.Rests, 760, 0), ("absorbidos", 0, Deco.How.Rests, 838, 0), ("tentaculos", 0, Deco.How.Rests, 920, 0), ("tentaculos", 3, Deco.How.Rests, 1010, 0), ("vertebras", 0, Deco.How.Hangs, 700, 0), ("vertebras", 2, Deco.How.Hangs, 930, 0) }),
        new Hall_("Carne", Mat.LivingRock, new[] { Mat.LivingRock, Mat.Muscle, Mat.Bone, Mat.Fat, Mat.Cartilage, Mat.Skin }, new[] { Mat.Lymph, Mat.Bile, Mat.Tallow, Mat.OldBlood, Mat.Marrow, Mat.Gastric }, new[]
            { ("corazon", 0, Deco.How.Fixed, 250, 90), ("venas", 1, Deco.How.Hangs, 90, 0), ("pulmones", 0, Deco.How.Hangs, 400, 0), ("venas", 3, Deco.How.Hangs, 500, 0), ("dentadura", 0, Deco.How.Rests, 590, 0), ("dentadura", 2, Deco.How.Hangs, 600, 0), ("valvula", 0, Deco.How.Rests, 690, 0), ("costillar", 0, Deco.How.Rests, 800, 0), ("dentadura", 1, Deco.How.Rests, 915, 0), ("venas", 0, Deco.How.Hangs, 730, 0), ("dentadura", 3, Deco.How.Hangs, 920, 0), ("costillar", 2, Deco.How.Rests, 1000, 0) }),
        new Hall_("Antiguos", Mat.Temple, new[] { Mat.Temple, Mat.Sacred, Mat.Rune, Mat.Procession, Mat.Jade, Mat.Hover }, new[] { Mat.Holy, Mat.LiveGold, Mat.Ink, Mat.Votive, Mat.SlowAmber }, new[]
            { ("mural", 0, Deco.How.Fixed, 90, 70), ("mural", 1, Deco.How.Fixed, 240, 70), ("mural", 2, Deco.How.Fixed, 390, 70), ("coloso", 0, Deco.How.Rests, 620, 0), ("brasero", 0, Deco.How.Rests, 716, 0), ("anillos", 0, Deco.How.Rests, 780, 0), ("puerta-ciega", 0, Deco.How.Rests, 886, 0), ("arco-roto", 0, Deco.How.Rests, 990, 0) }),
        new Hall_("Nidos", Mat.Mud, new[] { Mat.Hatchery, Mat.Chitin, Mat.Mud, Mat.Silk, Mat.Nacre, Mat.Guano }, new[] { Mat.Brood, Mat.Moult, Mat.Hemolymph, Mat.Spit, Mat.Pheromone, Mat.Venom }, new[]
            { ("criadero", 0, Deco.How.Fixed, 90, 80), ("embudo", 0, Deco.How.Fixed, 200, 90), ("criadero", 1, Deco.How.Fixed, 310, 80), ("embudo", 2, Deco.How.Fixed, 430, 90), ("termitero", 0, Deco.How.Rests, 590, 0), ("caparazon", 0, Deco.How.Rests, 750, 0), ("termitero", 2, Deco.How.Rests, 920, 0), ("termitero", 1, Deco.How.Rests, 1010, 0), ("saco-madre", 0, Deco.How.Hangs, 660, 0), ("despensa", 0, Deco.How.Hangs, 760, 0), ("despensa", 1, Deco.How.Hangs, 820, 0), ("despensa", 2, Deco.How.Hangs, 880, 0), ("saco-madre", 1, Deco.How.Hangs, 990, 0) }),
    };
    internal static int Fixed_ => Array.ConvertAll(Halls, h => h.has.Length) is var n ? n[0] + n[1] + n[2] + n[3] : 0;
    void Halled()
    {
        int foot = HallFoot, roof = foot + HallHigh; void Fill(int x0, int y0, int x1, int y1, Mat m) { for (int y = y0; y <= y1; y++) for (int x = Math.Max(0, x0); x <= Math.Min(W - 1, x1); x++) grid.Found(x, y, m); }
        for (int k = 0; k < Halls.Length; k++)
        {
            var h = Halls[k]; int x0 = 8 + k * HallWide, x1 = x0 + HallWide - 1; Fill(x0, foot - HallFloor, x1, roof + 24, h.wall); Fill(x0 + 12, foot, x1 - 12, roof - 1, Mat.Air); for (int s = 0; s < 6; s++) { Fill(x0 + 536 + s * 86, foot - 28, x0 + 621 + s * 86, foot - 1, h.stones[s]); Fill(x0 + 12 + s * 174, roof, x0 + 185 + s * 174, roof + 15, h.stones[s]); signs.Add((x0 + 579 + s * 86, foot - 10, NameOf(h.stones[s]))); }
            for (int n = 0; n < h.pours.Length; n++) { int at = x0 + 22 + n * 78; var m = h.pours[n]; Fill(at - 4, foot - 36, at + 65, foot - 1, m == Mat.Gastric ? Mat.Bone : h.wall); Fill(at, foot - 32, at + 61, foot - 1, Mat.Air); Fill(at, foot - 32, at + 61, foot - 4, m); for (int y = foot - 32; y < foot - 3; y++) for (int x = at; x < at + 62; x++) grid.Wake(x, y); if (m is Mat.Spit or Mat.OldBlood or Mat.Ink) kept.Add((m, at, foot - 32, at + 61, foot - 4)); signs.Add((at + 31, foot + 14 + n % 2 * 12, NameOf(m))); }
            if (k == 0) Fill(x0 + 12, roof - 58, x0 + 480, roof - 1, Mat.EyeBasalt);      // (enough of it to see its eyes)
            // in from below, and from one to the next
            Fill(x0 + 494, foot - HallFloor, x0 + 529, foot - 1, Mat.Air); if (k > 0) Fill(x0 - 12, foot, x0 + 11, foot + 60, Mat.Air); signs.Add((x0 + 512, foot - HallFloor - 14, h.name));
        }
        signs.Add((W / 2, Ground + 150, "Subir a las cuatro clases")); HallsHung();
    }
    // what is fixed in them: by the table, so that it need not be saved
    void HallsHung()
    {
        hall = new List<Deco>(); for (int k = 0; k < Halls.Length; k++) foreach (var (kind, look, how, x, y) in Halls[k].has) { if (Decor.Of(kind, look) is not Decor.Pic p) continue; hall.Add(new Deco { kind = kind, look = look, how = how, x = 8 + k * HallWide + x, y = how == Deco.How.Hangs ? HallFoot + HallHigh - p.ay - p.h + 3 : HallFoot + y, own = x * 7 % 997 }); }
    }
}
