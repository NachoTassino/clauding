using Engine;

// A picture of the room as it is worked on: by the same number for each cell as the grid, but only the rows about the window are kept. What is drawn off them is let go
public sealed class Canvas
{
    public Color32[] all; public int from; Color32 none;      // `from`: the first cell it keeps
    public Canvas(Color32[] all, int from = 0) { this.all = all; this.from = from; }
    public ref Color32 this[int i] { get { uint k = (uint)(i - from); if (k < (uint)all.Length) return ref all[k]; none = default; return ref none; } }
    public static implicit operator Canvas(Color32[] all) => new Canvas(all);
    public void Clear(int i, int count) { int a = System.Math.Max(0, i - from), z = System.Math.Min(all.Length, i - from + count); if (z > a) System.Array.Clear(all, a, z - a); }
    // from now on these rows, of so many cells
    public void Over(int low, int rows, int wide) { if (all.Length != rows * wide) all = new Color32[rows * wide]; from = low * wide; }
}
