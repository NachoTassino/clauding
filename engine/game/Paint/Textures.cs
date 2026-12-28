using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Core;
using Engine;
using static Brush;

// All of the textures by their material, and how they are painted into files: see Brush.cs
public static partial class Textures
{
    public static readonly Dictionary<Mat, Func<Sheet>> Recipes = new Dictionary<Mat, Func<Sheet>>
    {
        [Mat.Rock] = Rock, [Mat.Coal] = Coal, [Mat.Granite] = Granite, [Mat.Marble] = Marble, [Mat.Obsidian] = Obsidian, [Mat.Dirt] = Dirt, [Mat.Clay] = Clay, [Mat.Ice] = Ice, [Mat.Crystal] = Crystal, [Mat.Diamond] = Diamond, [Mat.Uranium] = Uranium, [Mat.Slag] = Slag, [Mat.Fungus] = Fungus,
        [Mat.Metal] = Metal, [Mat.Steel] = Steel, [Mat.Gold] = Gold, [Mat.Silver] = Silver, [Mat.Copper] = Copper, [Mat.Tin] = Tin, [Mat.Zinc] = Zinc, [Mat.Lead] = Lead, [Mat.Nickel] = Nickel, [Mat.Bronze] = Bronze, [Mat.Brass] = Brass, [Mat.RoseGold] = RoseGold, [Mat.Sterling] = Sterling, [Mat.Electrum] = Electrum, [Mat.Cupronickel] = Cupronickel, [Mat.Solder] = Solder,
        [Mat.Wood] = Wood, [Mat.Glass] = Glass,
        [Mat.Resin] = Nest, [Mat.Plating] = Plating, [Mat.Concrete] = Concrete, [Mat.Rusted] = Corroded, [Mat.Tile] = Tiles, [Mat.Hewn] = Hewn, [Mat.Glazed] = Glazed, [Mat.Sill] = Sill,
    };

    static Textures() { foreach (var (m, of) in Poured) Recipes[m] = of; }

    static Texture2D Image(Color32[] p, int w, int h) { var t = new Texture2D(w, h); t.SetPixels32(p); return t; }
    // `--paint <folder> [Rock,Coal...]`: each into its file; and, to look at, sheet.png: of each a piece of 200 x 130 cells, at twice its size
    public static void Paint(string folder, string only)
    {
        Directory.CreateDirectory(folder); var names = only == null ? null : new HashSet<string>(only.Split(',')); var of = new List<(string name, Func<Sheet> how)>(); foreach (var (m, how) in Recipes) if (names == null || names.Contains(m.ToString())) of.Add((m.ToString(), how)); foreach (var (name, how) in Classes) if (names == null || names.Contains(name)) of.Add((name, how)); var made = new Color32[of.Count][]; var clock = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < of.Count; i++) { made[i] = of[i].how().Done(); File.WriteAllBytes(Path.Combine(folder, of[i].name + ".png"), Image(made[i], S, S).EncodeToPNG()); } Program.Log(of.Count + " textures in " + clock.ElapsedMilliseconds + " ms");
        const int Z = 2, w = 230, h = 150, gap = 4; int across = Math.Min(3, of.Count), down = (of.Count + across - 1) / Math.Max(1, across); if (of.Count == 0) return; var sheet = new Color32[across * (w * Z + gap) * down * (h * Z + gap)]; int W = across * (w * Z + gap), H = down * (h * Z + gap);
        for (int i = 0; i < of.Count; i++) for (int y = 0; y < h * Z; y++) for (int x = 0; x < w * Z; x++) sheet[(H - (i / across + 1) * (h * Z + gap) + y) * W + i % across * (w * Z + gap) + x] = made[i][(y / Z + 180) * S + x / Z + 140]; File.WriteAllBytes(Path.Combine(folder, "sheet.png"), Image(sheet, W, H).EncodeToPNG());
    }

    // `--shifted <folder of textures> --only Rock,Ice`: each moved by 255 both ways, so that its edges meet in the middle, and laid two by two: where there is a seam it is seen. Into shifted.png
    public static void Shifted(string folder, string only)
    {
        var names = only.Split(','); int n = names.Length; var p = new Color32[n * (2 * S + 6) * 2 * S]; int W = n * (2 * S + 6); for (int k = 0; k < n; k++) { var t = Texture2D.Load(Path.Combine(folder, names[k] + ".png")).GetPixels32(); for (int y = 0; y < 2 * S; y++) for (int x = 0; x < 2 * S; x++) p[y * W + k * (2 * S + 6) + x] = t[(y + 255 & M) * S + (x + 255 & M)]; } File.WriteAllBytes(Path.Combine(folder, "..", "..", "Logs", "shifted.png"), Image(p, W, 2 * S).EncodeToPNG());
    }

    // `--skies <folder> [asteroid,rust...]`: the backdrops
    public static void PaintSkies(string folder, string only)
    {
        Directory.CreateDirectory(folder); var names = only?.Split(','); foreach (var (file, of) in Skies.All) { if (names != null && Array.IndexOf(names, file) < 0) continue; var (near, far) = of(); File.WriteAllBytes(Path.Combine(folder, file + "-near.png"), Image(near, 1024, 512).EncodeToPNG()); File.WriteAllBytes(Path.Combine(folder, file + "-far.png"), Image(far, 1024, 512).EncodeToPNG()); }
    }

    // `--layers <folder> [moon...]`: the backdrops in layers, see Vistas.cs
    public static void PaintLayers(string folder, string only) { Directory.CreateDirectory(folder); var names = only?.Split(','); foreach (var (file, of) in Skies.Layered) { if (names != null && Array.IndexOf(names, file) < 0) continue; foreach (var (name, w, p) in of()) File.WriteAllBytes(Path.Combine(folder, file + "-layer-" + name + ".png"), Image(p, w, p.Length / w).EncodeToPNG()); } }
}
