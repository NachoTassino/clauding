using System.Threading.Tasks;
using Core;
using Engine;

// What is inside a liquid is seen through it. A body pushes the liquid out of its cells, so there is none there to draw: here
// its colour is laid over whatever stands below the surface, more of it the thicker the liquid. Only the picture changes.
public class Veil
{
    readonly Cells grid;
    readonly Color32[] tones;
    const int Deep = 48;                       // rows into a bed of sand until the liquid over it no longer shows
    public static readonly Texture2D rows = new Texture2D(Figure.W, Figure.H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
    public readonly Color32[] over = new Color32[Figure.H];       // the same, over each row of the player's model
    readonly Color32[] laidOver = new Color32[Figure.W * Figure.H];      // and with the powder on him, cell by cell

    public Veil(Cells grid, Color32[] tones) { this.grid = grid; this.tones = tones; laid = new byte[grid.W * grid.H]; }

    // how much of what is inside each liquid hides
    static readonly float[] hides = System.Array.ConvertAll(Core.Material.All, m => m.hides);

    int frame;                                 // taken before the threads begin: it is to be the same for them all

    // the grain of the liquid stands still over what moves in it
    Color32 Tone(int liquid, int i)
    {
        if (Skin.Has(liquid)) return tones[liquid << 8 | Skin.Flow(liquid, i % grid.W, i / grid.W, frame)];
        uint h = (uint)i * 2654435761u; h ^= h >> 15; h *= 2246822519u;
        return tones[liquid << 8 | (int)(h >> 24)];
    }

    // The one rule of what is in a liquid, for objects and for the player: what a row of it has at that side. A liquid only when there
    // is a body of it, some cells thick or shut in by something solid: a drop or a film running down does not count.
    // 0: air; -1: something solid, which says nothing; otherwise the liquid
    const int Thick = 4;
    int Side(int x, int y, int way, bool him = false)
    {
        for (int bubbles = 0; grid.In(x, y); x += way)
        {
            int i = y * grid.W + x; byte m = grid.mat[i];
            if (him && grid.held[i]) return -1;                                 // (beside him, an object is a wall like any other)
            if (grid.held[i] || m == (byte)Mat.Actor) continue;                 // past other objects, and him
            var kind = Core.Material.All[m].kind;
            if (kind == Kind.Static || kind == Kind.Powder) return -1;
            if (kind == Kind.Gas && ++bubbles <= 6) continue;                    // bubbles in it, as when it eats something
            if (kind != Kind.Liquid) return 0;
            for (int n = 1; n < Thick + bubbles; n++)
            {
                kind = grid.KindAt(x + way * n, y);
                if (kind == Kind.Gas && ++bubbles <= 6) continue;
                if (kind == Kind.Static || kind == Kind.Powder) return m;
                if (kind != Kind.Liquid) return 0;
            }
            return m;
        }
        return -1;
    }

    // which liquid was laid over each cell in the last picture: for the self-test
    public readonly byte[] laid;

    void Tint(Color32[] pixels, int i, int liquid, float much)
    {
        laid[i] = (byte)liquid;
        pixels[i] = Color32.Lerp(pixels[i], Tone(liquid, i), hides[liquid] * much);
    }

    public void Lay(Color32[] pixels, Bodies bodies, int from, int to)
    {
        System.Array.Clear(laid, 0, laid.Length); frame = Time.frameCount;
        // loose grains, column by column from the top: as deep as there is liquid over them to tell, four rows for each of it, so
        // that a film does not dye a whole bank. In strips, to go along the rows
        const int strip = 64;
        Parallel.For(from / strip, (to + strip - 1) / strip, s =>
        {
            int x0 = s * strip, wide = Mathf.Min(strip, grid.W - x0);
            var liquid = new byte[wide]; var over = new int[wide]; var depth = new int[wide];
            for (int y = grid.H - 1; y >= 0; y--)
                for (int k = 0, i = y * grid.W + x0; k < wide; k++, i++)
                {
                    byte m = grid.mat[i];
                    if (m == 0) { liquid[k] = 0; continue; }
                    var kind = Core.Material.All[m].kind;
                    if (kind == Kind.Liquid) { over[k] = liquid[k] == m && depth[k] == 0 ? over[k] + 1 : 1; liquid[k] = m; depth[k] = 0; }
                    else if (kind != Kind.Powder) { if (!grid.held[i] && m != (byte)Mat.Actor) liquid[k] = 0; }          // what lies under an object, or under him, is as deep as it
                    else if (liquid[k] != 0)
                    {
                        int most = Mathf.Min(Deep, over[k] * 4);
                        if (depth[k] < most) Tint(pixels, i, liquid[k], 1 - depth[k]++ / (float)most);
                    }
                }
        });
        // objects, row by row: in the liquid when it stands at both ends of the row, or at one and a wall at the other. With air at one
        // end it is a dam, and is seen as it is. (By its ends, so that a boat is wet outside though it is dry within)
        foreach (var b in bodies.list)
        {
            if (b.cells.Count == 0 || b.x1 < from || b.x0 >= to) continue;
            int rows = b.y1 - b.y0 + 1;
            var first = new int[rows]; var last = new int[rows]; var left = new int[rows]; var right = new int[rows];
            for (int r = 0; r < rows; r++) { first[r] = int.MaxValue; last[r] = int.MinValue; }
            foreach (var (x, y) in b.cells) { int r = y - b.y0; if (x < first[r]) first[r] = x; if (x > last[r]) last[r] = x; }
            for (int r = rows - 1; r >= 0; r--)
            {
                if (first[r] > last[r]) { if (r < rows - 1) (left[r], right[r]) = (left[r + 1], right[r + 1]); continue; }
                int at = b.y0 + r, l = Side(first[r] - 1, at, -1), t = Side(last[r] + 1, at, 1);
                if (l == -1 && t == -1)
                {
                    // hemmed in at both: it is in what is over it
                    if (r < rows - 1) (l, t) = (left[r + 1], right[r + 1]);
                    else { int over = 0, x = (first[r] + last[r]) / 2; while (over < Thick && grid.KindAt(x, at + 1 + over) == Kind.Liquid) over++; l = t = over == Thick ? (int)grid.Get(x, at + 1) : 0; }
                }
                else if (l == -1) l = t; else if (t == -1) t = l;
                if (l == 0 || t == 0) l = t = 0;
                left[r] = l; right[r] = t;
            }
            // a row or two dry between wet ones is only a ripple, or froth
            for (int r = 1; r < rows - 1; r++)
                if (left[r] == 0 && left[r - 1] != 0)
                    for (int up = 1; up <= 4 && r + up < rows; up++) if (left[r + up] != 0) { (left[r], right[r]) = (left[r - 1], right[r - 1]); break; }
            foreach (var (x, y) in b.cells)
            {
                int r = y - b.y0;
                if (left[r] != 0) Tint(pixels, y * grid.W + x, x - first[r] <= last[r] - x ? left[r] : right[r], 1);
            }
        }
    }

    // the liquid beside him at each row of his box: what he is in, or 0. He is no dam: one side is enough
    int Beside(Player he, int y)
    {
        int l = Side(he.Cx - 1, y, -1, true), r = Side(he.Cx + Player.Wide, y, 1, true);
        return l > 0 ? l : r > 0 ? r : 0;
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
            for (int k = 0; k < Figure.W; k++)
            {
                // what sticks out of his box, arms and pack, only when he is in it: beside a bank he stands before it
                int x = he.Cx + Player.Wide / 2 - Figure.W / 2 + k; bool within = box && x >= he.Cx && x < he.Cx + Player.Wide;
                Color32 lies = over[row];
                if ((within || he.Sunk >= 4) && grid.KindAt(x, y) == Kind.Powder) { lies = pixels[y * grid.W + x]; lies.a = (byte)(255 * hides[(int)grid.Get(x, y)]); }
                else if (he.Sunk >= 4 && y < he.Cy && grid.In(x, y)) { lies = pixels[y * grid.W + x]; lies.a = 255; }      // nor his outline on the ground
                laidOver[row * Figure.W + k] = lies;
            }
        }
        rows.SetPixels32(laidOver);
        rows.Apply(false);
    }
}
