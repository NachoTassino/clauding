using System.Threading.Tasks;
using Core;
using Engine;

// What is inside a liquid is seen through it. A body pushes the liquid out of its cells, so there is none there to draw: here
// its colour is laid over whatever stands below the surface, more of it the thicker the liquid. Only the picture changes.
public class Veil
{
    readonly Cells grid;
    readonly Color32[] tones;
    const int Near = 400;                      // objects so far out of the picture count for those in it
    const int Deep = 48;                       // rows into a bed of sand until the liquid over it no longer shows
    public static readonly Texture2D rows = new Texture2D(Figure.W, Figure.H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
    public readonly Color32[] over = new Color32[Figure.H];       // the same, over each row of the player's model
    readonly Color32[] laidOver = new Color32[Figure.W * Figure.H];      // and with the powder on him, cell by cell

    public Veil(Cells grid, Color32[] tones) { this.grid = grid; this.tones = tones; laid = new byte[grid.W * grid.H]; owner = new int[grid.W * grid.H]; }

    // how much of what is inside each liquid hides
    static readonly float[] hides = System.Array.ConvertAll(Core.Material.All, m => m.hides);

    int frame;                                 // taken before the threads begin: it is to be the same for them all

    // the grain of the liquid stands still over what moves in it
    public Canvas behind;                       // the backdrop, if there is one: what is seen where he is and no liquid
    Color32 Tone(int liquid, int i)
    {
        if (liquid == 0 && behind != null) return behind[i];
        if (Skin.Has(liquid)) return tones[liquid << 8 | Skin.Flow(liquid, i % grid.W, i / grid.W, frame)];
        uint h = (uint)i * 2654435761u; h ^= h >> 15; h *= 2246822519u;
        return tones[liquid << 8 | (int)(h >> 24)];
    }

    // The one rule of what is in a liquid, for objects and for the player: what a row of it has at that side. A liquid only when there
    // is a body of it, some cells thick or shut in by something solid: a drop or a film running down does not count.
    // 0: air; -1: something solid, which says nothing; otherwise the liquid
    const int Thick = 4;
    int Side(int x, int y, int way, bool him = false) => Side(x, y, way, him, out _, out _);
    int Side(int x, int y, int way, bool him, out int node, out bool past)      // `node`: which body of liquid it is (see Cells.Joined); `past`: seen past another object
    {
        node = 0; past = false; int from = x;
        for (int bubbles = 0; grid.In(x, y); x += way)
        {
            int i = y * grid.W + x; byte m = grid.mat[i];
            if (him && grid.held[i]) return -1;                                 // (beside him, an object is a wall like any other)
            if (grid.held[i])
            {
                // past other objects, each whole, with what it holds. But one that stands on both sides is a tank, and this its wall
                int whose = owner[i]; if (whose >= ends.Length || ends[whose].first == null) return -1; var (low, first, last) = ends[whose];
                // (one so far off that it was not gone through has the number of another here, as they do not keep their order: it says nothing)
                if (y < low || y - low >= first.Length || x < first[y - low] || x > last[y - low]) return -1;
                if (first[y - low] < from && last[y - low] > from) return -1;
                x = way < 0 ? first[y - low] : last[y - low]; past = true; continue;
            }
            if (m == (byte)Mat.Actor) continue;                                 // and past him
            var kind = Core.Material.All[m].kind;
            if (kind == Kind.Static || kind == Kind.Powder) return -1;
            if (kind == Kind.Gas && ++bubbles <= 6) continue;                    // bubbles in it, as when it eats something
            if (kind != Kind.Liquid) return 0;
            node = grid.NodeAt(x, y);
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

    // which object each held cell is of, and where each row of an object begins and ends, from its lowest
    readonly int[] owner;
    (int low, int[] first, int[] last)[] ends;

    const float Soaks = 30, Steep = 30;      // steps it takes an object to be seen wholly wet, and how much faster at the end than at the start; it dries twice as fast

    // which liquid was laid over each cell in the last picture: for the self-test
    public readonly byte[] laid;

    void Tint(Canvas pixels, int i, int liquid, float much)
    {
        laid[i] = (byte)liquid;
        pixels[i] = Color32.Lerp(pixels[i], Tone(liquid, i), hides[liquid] * much);
    }

    // whether there is air under the middle of it
    bool Hangs(Bodies.Body b, int n) { int x = (ends[n].first[0] + ends[n].last[0]) / 2, y = b.y0 - 1; return grid.In(x, y) && grid.KindAt(x, y) is Kind.Empty or Kind.Gas; }

    public void Lay(Canvas pixels, Bodies bodies, int from, int to, int low, int top)
    {
        for (int y = low; y < top; y++) System.Array.Clear(laid, y * grid.W, grid.W); frame = Time.frameCount;
        // objects, row by row: in the liquid when it stands at both ends of the row, or at one and a wall at the other. With air at one
        // end, or with two liquids it keeps apart, it is a dam, and is seen as it is. (By its ends, so that a boat is wet outside though it is dry within)
        ends = new (int, int[], int[])[bodies.list.Count];
        for (int n = 0; n < ends.Length; n++)
        {
            var b = bodies.list[n]; if (b.cells.Count == 0 || b.y1 < low - Near || b.y0 >= top + Near || b.x1 < from - Near || b.x0 >= to + Near) continue;
            int rows = b.y1 - b.y0 + 1; var first = new int[rows]; var last = new int[rows]; ends[n] = (b.y0, first, last);
            for (int r = 0; r < rows; r++) { first[r] = int.MaxValue; last[r] = int.MinValue; }
            foreach (var (x, y) in b.cells) { int r = y - b.y0; owner[y * grid.W + x] = n; if (x < first[r]) first[r] = x; if (x > last[r]) last[r] = x; }
        }
        for (int n = 0; n < ends.Length; n++)
        {
            var b = bodies.list[n];
            if (b.cells.Count == 0 || b.x1 < from || b.x0 >= to || b.y1 < low || b.y0 >= top) continue;
            int rows = b.y1 - b.y0 + 1; var (_, first, last) = ends[n]; var left = new int[rows]; var right = new int[rows];
            for (int r = rows - 1; r >= 0; r--)
            {
                if (first[r] > last[r]) { if (r < rows - 1) (left[r], right[r]) = (left[r + 1], right[r + 1]); continue; }
                int at = b.y0 + r, l = Side(first[r] - 1, at, -1, false, out int one, out bool pastOne), t = Side(last[r] + 1, at, 1, false, out int other, out bool pastOther);
                // against the wall of a tank made of several, the air outside it says nothing
                if (l == 0 && pastOne && t > 0 && !pastOther) l = t; else if (t == 0 && pastOther && l > 0 && !pastOne) t = l;
                // two liquids that nowhere touch: it is the wall between them
                if (l > 0 && t > 0 && l != t && (one == 0 || other == 0 || grid.Joined(one, grid.H) != grid.Joined(other, grid.H))) l = t = 0;
                if (l == -1 && t == -1)
                {
                    // hemmed in at both: it is in what is over it
                    if (r < rows - 1) (l, t) = (left[r + 1], right[r + 1]);
                    else
                    {
                        // past what lies on it; and over air it is the floor of a tank
                        int over = 0, x = (first[r] + last[r]) / 2, up = at + 1; while (grid.In(x, up) && grid.held[up * grid.W + x]) up++;
                        while (over < Thick && grid.KindAt(x, up + over) == Kind.Liquid) over++;
                        l = t = over == Thick && !Hangs(b, n) ? (int)grid.Get(x, up) : 0;
                    }
                }
                else if (l == -1) l = t; else if (t == -1) t = l;
                if (l == 0 || t == 0) l = t = 0;
                left[r] = l; right[r] = t;
            }
            // a row or two dry between wet ones is only a ripple, or froth
            for (int r = 1; r < rows - 1; r++)
                if (left[r] == 0 && left[r - 1] != 0)
                    for (int up = 1; up <= 4 && r + up < rows; up++) if (left[r + up] != 0) { (left[r], right[r]) = (left[r - 1], right[r - 1]); break; }
            // the colour comes little by little, and ever faster: a row that a wave wets for a moment is hardly seen
            if (b.soaked == null) { b.soaked = new float[grid.H]; b.dyes = new byte[2 * grid.H]; b.seen = b.age; }
            float passed = (b.age - b.seen) / Soaks; b.seen = b.age;
            for (int y = 0; y < grid.H; y++)
            {
                int r = y - b.y0; bool wet = r >= 0 && r < rows && left[r] != 0;
                b.soaked[y] = Mathf.Clamp01(b.soaked[y] + (wet ? passed : -2 * passed));
                if (wet) { b.dyes[2 * y] = (byte)left[r]; b.dyes[2 * y + 1] = (byte)right[r]; }
            }
            foreach (var (x, y) in b.cells)
            {
                int r = y - b.y0, i = y * grid.W + x, liquid = b.dyes[2 * y + (x - first[r] <= last[r] - x ? 0 : 1)]; if (left[r] != 0) laid[i] = (byte)liquid;
                float much = (Mathf.Pow(Steep, b.soaked[y]) - 1) / (Steep - 1);
                if (much > 0) pixels[i] = Color32.Lerp(pixels[i], Tone(liquid, i), hides[liquid] * much);
            }
        }
        // loose grains, column by column from the top: as deep as there is liquid over them to tell, four rows for each of it, so
        // that a film does not dye a whole bank. In strips, to go along the rows
        const int strip = 64;
        Parallel.For(from / strip, (to + strip - 1) / strip, s =>
        {
            int x0 = s * strip, wide = Mathf.Min(strip, grid.W - x0);
            var liquid = new byte[wide]; var over = new int[wide]; var depth = new int[wide];
            for (int y = Mathf.Min(grid.H, top + Deep) - 1; y >= low; y--)
                for (int k = 0, i = y * grid.W + x0; k < wide; k++, i++)
                {
                    byte m = grid.mat[i];
                    if (m == 0) { liquid[k] = 0; continue; }
                    var kind = Core.Material.All[m].kind;
                    if (kind == Kind.Liquid) { over[k] = liquid[k] == m && depth[k] == 0 ? over[k] + 1 : 1; liquid[k] = m; depth[k] = 0; }
                    else if (kind != Kind.Powder) { if (grid.held[i] ? laid[i] == 0 : m != (byte)Mat.Actor) liquid[k] = 0; }          // what lies under an object in the liquid, or under him, is as deep as it; a dry one is a floor
                    else if (liquid[k] != 0)
                    {
                        int most = Mathf.Min(Deep, over[k] * 4);
                        if (depth[k] < most) Tint(pixels, i, liquid[k], 1 - depth[k]++ / (float)most);
                    }
                }
        });
    }

    // how many cells there are beside him, up to six, before a wall: gas and flames behind one are not with him
    int Free(int x, int y, int way) { int n = 0; while (n < 6 && grid.In(x + way * n, y) && grid.KindAt(x + way * n, y) is not (Kind.Static or Kind.Powder)) n++; return n; }

    // the liquid beside him at each row of his box: what he is in, or 0. He is no dam: one side is enough
    int Beside(Player he, int y)
    {
        int l = Side(he.Cx - 1, y, -1, true), r = Side(he.Cx + Player.Wide, y, 1, true);
        return l > 0 ? l : r > 0 ? r : 0;
    }

    // lying on the ground he is not in the grid, and the liquid is there, where he is: over him goes what each cell has, and before an object the liquid laid over that
    void Under(Canvas pixels, Player he)
    {
        for (int row = 0; row < Figure.H; row++)
        {
            Color32 most = default; int y = he.Cy + row - Figure.Below;
            for (int k = 0; k < Figure.W; k++)
            {
                int x = he.Cx + Player.Wide / 2 - Figure.W / 2 + k, i = y * grid.W + x; Color32 lies = default;
                if (grid.In(x, y))
                {
                    var kind = grid.KindAt(x, y); bool floor = kind == Kind.Static && !grid.held[i]; var on = floor ? grid.KindAt(x, y + 1) : kind;
                    if (on == Kind.Liquid) { if (floor) i += grid.W; kind = on; }      // (his outline, on the bottom)
                    int of = grid.held[i] ? laid[i] : kind is Kind.Liquid or Kind.Gas ? grid.mat[i] : 0;
                    if (of != 0) { lies = tones[of << 8 | 128]; lies.a = (byte)(255 * (kind == Kind.Gas ? .2f : hides[of])); }
                    else if (floor && on == Kind.Powder) { lies = pixels[i]; lies.a = 255; }
                    else if (kind == Kind.Powder) { lies = pixels[i]; lies.a = (byte)(255 * hides[grid.mat[i]]); }
                }
                laidOver[row * Figure.W + k] = lies; if (lies.a > most.a) most = lies;
            }
            over[row] = most;
        }
        rows.SetPixels32(laidOver);
        rows.Apply(false);
    }

    // his box is not drawn: round the model shows the liquid he is in, or the air; and over the model, the same liquid
    public void Wet(Canvas pixels, Player he)
    {
        if (he.Down) { Under(pixels, he); return; }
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
                int left = Free(he.Cx - 1, y, -1), right = Free(he.Cx + Player.Wide, y, 1);
                for (int x = he.Cx; x < he.Cx + Player.Wide; x++)                 {
                    if (grid.Get(x, y) != Mat.Actor) continue;
                    int i = y * grid.W + x;
                    pixels[i] = Tone(liquid, i);
                    if (liquid != 0) continue;
                    // in smoke or flames, the same goes on behind him: a mirror of what there is at that side
                    int k = x - he.Cx, from = k < Player.Wide / 2 ? he.Cx - 1 - k : he.Cx + Player.Wide + (Player.Wide - 1 - k);
                    if (from < he.Cx ? he.Cx - from > left : from - he.Cx - Player.Wide >= right) continue;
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
                    for (int side = -1; side <= 1; side += 2)
                        for (int d = 1, free = Free(side < 0 ? he.Cx - 1 : he.Cx + Player.Wide, v, side); d <= free; d++)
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
