using System.Threading.Tasks;
using Core;
using UnityEngine;

// What is inside a liquid is seen through it. A body pushes the liquid out of its cells, so there is none there to draw: here
// its colour is laid over whatever stands below the surface, more of it the thicker the liquid. Only the picture changes.
public class Veil
{
    readonly Cells grid;
    readonly Color32[] tones;
    const int Deep = 48;                       // rows into a bed of sand until the liquid over it no longer shows
    public readonly Texture2D rows = new Texture2D(1, Figure.H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
    public readonly Color32[] over = new Color32[Figure.H];       // the same, over each row of the player's model

    public Veil(Cells grid, Color32[] tones) { this.grid = grid; this.tones = tones; }

    // how much of what is inside each liquid hides
    static readonly float[] hides = System.Array.ConvertAll(Core.Material.All, m => m.kind == Kind.Liquid ? .58f : 0);
    static Veil()
    {
        hides[(int)Mat.Acid] = .66f; hides[(int)Mat.Molecular] = .7f; hides[(int)Mat.Oil] = .8f;
        foreach (var m in new[] { Mat.Lava, Mat.Molten, Mat.MoltenGlass, Mat.Mercury, Mat.Cement }) hides[(int)m] = .88f;
    }

    // the grain of the liquid stands still over what moves in it
    Color32 Tone(int liquid, int i)
    {
        uint h = (uint)i * 2654435761u; h ^= h >> 15; h *= 2246822519u;
        return tones[liquid << 8 | (int)(h >> 24)];
    }

    public void Lay(Color32[] pixels, Bodies bodies)
    {
        // loose grains, column by column from the top: under liquid once there is some over them. In strips, to go along the rows
        const int strip = 64;
        Parallel.For(0, (grid.W + strip - 1) / strip, s =>
        {
            int x0 = s * strip, wide = Mathf.Min(strip, grid.W - x0);
            var liquid = new byte[wide]; var depth = new int[wide];
            for (int y = grid.H - 1; y >= 0; y--)
                for (int k = 0, i = y * grid.W + x0; k < wide; k++, i++)
                {
                    byte m = grid.mat[i];
                    if (m == 0) { liquid[k] = 0; continue; }
                    var kind = Core.Material.All[m].kind;
                    if (kind == Kind.Liquid) { liquid[k] = m; depth[k] = 0; }
                    else if (kind != Kind.Powder) { if (!grid.held[i]) liquid[k] = 0; }          // what lies under an object is as deep as it
                    else if (liquid[k] != 0 && depth[k] < Deep) pixels[i] = Color32.Lerp(pixels[i], Tone(liquid[k], i), hides[liquid[k]] * (1 - depth[k]++ / (float)Deep));
                }
        });
        // objects: by the levels they float by. Where two liquids stand one on the other, the lower one is the heavier
        foreach (var b in bodies.list)
        {
            if (b.levels.Count == 0)
            {
                // it lies on the bottom, over a pocket of its own: what is over each of its columns covers it, from the top down
                if (b.cells.Count == 0) continue;
                var over = new byte[b.x1 - b.x0 + 1];
                for (int k = b.cells.Count - 1; k >= 0; k--)
                {
                    var (x, y) = b.cells[k];
                    if (!grid.Holds(x, y + 1)) over[x - b.x0] = grid.KindAt(x, y + 1) == Kind.Liquid ? (byte)grid.Get(x, y + 1) : (byte)0;
                    byte m = over[x - b.x0];
                    if (m != 0) pixels[y * grid.W + x] = Color32.Lerp(pixels[y * grid.W + x], Tone(m, y * grid.W + x), hides[m]);
                }
                continue;
            }
            foreach (var (x, y) in b.cells)
            {
                int within = 0; float weight = 0;
                foreach (var pair in b.levels)
                    if (pair.Value > y + .5f && Core.Material.All[(int)pair.Key].density > weight) { within = (int)pair.Key; weight = Core.Material.All[within].density; }
                int i = y * grid.W + x;
                if (within != 0) pixels[i] = Color32.Lerp(pixels[i], Tone(within, i), hides[within]);
            }
        }
    }

    // the liquid beside him at each row of his box: what he is in, or 0. A drop that flies past is not enough
    int Beside(Player he, int y)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            int x = side < 0 ? he.Cx - 1 : he.Cx + Player.Wide;
            if (grid.KindAt(x, y) == Kind.Liquid && (grid.KindAt(x + side, y) == Kind.Liquid || grid.KindAt(x + side, y) == Kind.Static)) return (int)grid.Get(x, y);
        }
        return 0;
    }

    // his box is not drawn: round the model shows the liquid he is in, or the air; and over the model, the same liquid
    public void Wet(Color32[] pixels, Player he)
    {
        int above = 0;
        for (int row = Figure.H - 1; row >= 0; row--)
        {
            int y = he.Cy + row - Figure.Below, liquid;
            bool box = y >= he.Cy && y < he.Cy + Player.Tall;
            if (box)
            {
                liquid = Beside(he, y);
                // hemmed in on both sides, he is in what is over him
                if (liquid == 0 && grid.KindAt(he.Cx - 1, y) == Kind.Static && grid.KindAt(he.Cx + Player.Wide, y) == Kind.Static) liquid = above;
                for (int x = he.Cx; x < he.Cx + Player.Wide; x++)                 {
                    if (grid.Get(x, y) != Mat.Actor) continue;
                    int i = y * grid.W + x;
                    pixels[i] = Tone(liquid, i);
                    if (liquid != 0) continue;
                    // in smoke or flames, the same goes on behind him: a mirror of what there is at that side
                    int k = x - he.Cx, from = k < Player.Wide / 2 ? he.Cx - 1 - k : he.Cx + Player.Wide + (Player.Wide - 1 - k);
                    var kind = grid.KindAt(from, y);
                    if (kind == Kind.Gas || kind == Kind.Energy) pixels[i] = pixels[y * grid.W + from];
                }
            }
            else liquid = y < he.Cy ? above : grid.KindAt(he.Cx + Player.Wide / 2, y) == Kind.Liquid ? (int)grid.Get(he.Cx + Player.Wide / 2, y) : 0;
            above = liquid;
            Color c = tones[liquid << 8 | 128]; c.a = hides[liquid];
            // gas is only a breath over him, the more the thicker it is around
            if (liquid == 0)
            {
                int gas = 0, n = 0;
                for (int v = y - 1; v <= y + 1; v++)
                    for (int d = 1; d <= 6; d++)
                        for (int side = -1; side <= 1; side += 2)
                        {
                            int x = side < 0 ? he.Cx - d : he.Cx + Player.Wide - 1 + d;
                            if (grid.KindAt(x, v) == Kind.Gas) { gas = (int)grid.Get(x, v); n++; }
                        }
                if (n > 0) { c = tones[gas << 8 | 128]; c.a = .3f * n / 36; }
            }
            over[row] = c;
        }
        rows.SetPixels32(over);
        rows.Apply(false);
    }
}
