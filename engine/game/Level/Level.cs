using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;
using Core;

// A level in play: its map, which part of it is in the grid, and what he has changed of the rest. The grid is a window of 8 x 7 zones (4096 x 3584 cells) that goes along
// with him. What comes into it is made out of the map, or, where something was moved, burnt or left, brought back as he left it; and it is made ready beforehand, one zone
// further than the window on every side, by whichever cores are free. So it takes the same memory however large the level
public sealed class Level
{
    public const int Across = 8, Down = 7, W = Across * Cells.Zone, H = Down * Cells.Zone, ZonesWide = Map.Wide / Cells.Zone, ZonesHigh = Map.High / Cells.Zone;
    public readonly Map map; public readonly int number; public int zx, zy;      // the zone at the bottom left of the window
    readonly Dictionary<int, byte[]> kept = new Dictionary<int, byte[]>(), known = new Dictionary<int, byte[]>(), things = new Dictionary<int, byte[]>();      // by zone, packed: its cells, what he has seen of it, and the objects and creatures in it
    readonly Dictionary<int, Task<byte[]>> ready = new Dictionary<int, Task<byte[]>>(), packing = new Dictionary<int, Task<byte[]>>(), seeing = new Dictionary<int, Task<byte[]>>();
    public readonly HashSet<int> furnished = new HashSet<int>(); public List<Deco> decos = new List<Deco>();      // which of the structures of the map have what goes in them; and what there is of it that is not in the grid, by its place in the world
    public int Kept => kept.Count + packing.Count;

    public Level(Map map, int number = 1) { this.map = map; this.number = number; var (x, y) = Cell(map.start); (zx, zy) = About(x, y); }
    // a whole one, with all that its window begins with, on a core of its own and behind all else: while he plays the one before
    public static Task<Level> Ready(int seed, int number)
    {
        var done = new TaskCompletionSource<Level>(); new System.Threading.Thread(() =>
        {
            try { var l = new Level(new Map(seed), number); for (int y = l.zy; y < l.zy + Down; y++) for (int x = l.zx; x < l.zx + Across; x++) l.ready[Key(x, y)] = Task.FromResult(l.map.Detail(x, y)); done.SetResult(l); }
            catch (Exception e) { Program.Log("the next level is not ready: " + e.Message); done.SetResult(null); }
        }) { IsBackground = true, Priority = System.Threading.ThreadPriority.BelowNormal, Name = "next level" }.Start(); return done.Task;
    }
    public static (int x, int y) Cell((int x, int y) point) => (point.x * Map.Point + Map.Point / 2, point.y * Map.Point);
    // the window with that cell of the world in the middle, as far as there is world
    public static (int zx, int zy) About(int x, int y) => (Math.Clamp((x - W / 2 + Cells.Zone / 2) / Cells.Zone, 0, ZonesWide - Across), Math.Clamp((y - H / 2 + Cells.Zone / 2) / Cells.Zone, 0, ZonesHigh - Down));
    static int Key(int x, int y) => y * ZonesWide + x;

    // the lists of a zone are large, and one goes and another comes all the time: they are used again. What is in them is of the last
    static readonly System.Collections.Concurrent.ConcurrentBag<byte[]> large = new System.Collections.Concurrent.ConcurrentBag<byte[]>(), small = new System.Collections.Concurrent.ConcurrentBag<byte[]>();
    public static byte[] Room(int size) => (size == Cells.Complete ? large : small).TryTake(out var b) && b.Length == size ? b : new byte[size];
    public static void Done(byte[] b) { var to = b.Length == Cells.Complete ? large : b.Length == Cells.Plain ? small : null; if (to != null && to.Count < (to == large ? 9 : 24)) to.Add(b); }

    static byte[] Pack(byte[] b) { var m = new MemoryStream(); using (var z = new DeflateStream(m, CompressionLevel.Fastest, true)) z.Write(b); return m.ToArray(); }
    static byte[] Unpack(byte[] b, int size) { var all = Room(size); using var z = new DeflateStream(new MemoryStream(b), CompressionMode.Decompress); z.ReadExactly(all); return all; }

    // what was being packed when it was wanted has come to be
    void Settle() { List<int> done = null; foreach (var (k, t) in packing) if (t.IsCompleted) (done ??= new List<int>()).Add(k); if (done != null) foreach (int k in done) { if (packing[k].Result is byte[] b) kept[k] = b; packing.Remove(k); }
        done = null; foreach (var (k, t) in seeing) if (t.IsCompleted) (done ??= new List<int>()).Add(k); if (done != null) foreach (int k in done) { known[k] = seeing[k].Result; seeing.Remove(k); } }
    Task<byte[]> Ask(int x, int y)
    {
        int k = Key(x, y); if (ready.TryGetValue(k, out var t)) return t; if (packing.TryGetValue(k, out var p)) t = p.ContinueWith(q => q.Result is byte[] c ? Unpack(c, Cells.Complete) : map.Detail(x, y)); else if (kept.TryGetValue(k, out var b)) t = Task.Run(() => Unpack(b, Cells.Complete)); else t = Task.Run(() => map.Detail(x, y)); return ready[k] = t;
    }
    // the zones about the window, a few at a time, the nearest side to him first; and those that are far again are let go
    public void Ahead(int towardsX, int towardsY)
    {
        Settle(); int begun = 0; for (int side = 0; side < 2; side++) for (int y = zy - 1; y <= zy + Down; y++) for (int x = zx - 1; x <= zx + Across; x++)
        {
            if (x >= zx && x < zx + Across && y >= zy && y < zy + Down || x < 0 || y < 0 || x >= ZonesWide || y >= ZonesHigh || ready.ContainsKey(Key(x, y))) continue; bool first = x < zx && towardsX < 0 || x >= zx + Across && towardsX > 0 || y < zy && towardsY < 0 || y >= zy + Down && towardsY > 0; if (first == (side == 0) && begun < 3) { begun++; Ask(x, y); }
        }
        if (ready.Count > 44) foreach (int k in new List<int>(ready.Keys)) { int x = k % ZonesWide, y = k / ZonesWide; if (x < zx - 2 || y < zy - 2 || x > zx + Across + 1 || y > zy + Down + 1) ready.Remove(k); }
    }
    // he will come back there: what the window will hold, a few at a time
    public void Expect(int cx, int cy) { Settle(); var (tx, ty) = About(cx, cy); int begun = 0; for (int y = ty; y < ty + Down; y++) for (int x = tx; x < tx + Across; x++) if (begun < 3 && !(x >= zx && x < zx + Across && y >= zy && y < zy + Down) && !ready.ContainsKey(Key(x, y))) { begun++; Ask(x, y); } }
    public byte[] Bring(int x, int y) { var b = Ask(x, y).Result; ready.Remove(Key(x, y)); return b; }
    public void All() { for (int y = zy; y < zy + Down; y++) for (int x = zx; x < zx + Across; x++) Ask(x, y); }

    // what leaves the window; `cells`, nothing when nobody touched it, and then it is made again out of the map
    public void Leave(int x, int y, byte[] cells, byte[] seen, byte[] left)
    {
        int k = Key(x, y); ready.Remove(k); if (cells != null) { kept.Remove(k); packing[k] = Task.Run(() => { bool same = As(cells, x, y); var b = same ? null : Pack(cells); Done(cells); return b; }); } if (seen != null) seeing[k] = Task.Run(() => Pack(seen)); if (left != null) things[k] = left; else things.Remove(k);
    }
    // where he only went by, nothing is other than the map has it: that need not be kept
    bool As(byte[] cells, int x, int y)
    {
        const int All = Cells.Zone * Cells.Zone; if (cells.AsSpan(2 * All, 3 * All).IndexOfAnyExcept((byte)0) >= 0 || cells.AsSpan(17 * All).IndexOfAnyExcept((byte)0) >= 0) return false; var was = map.Detail(x, y); bool same = was.AsSpan(0, All).SequenceEqual(cells.AsSpan(0, All)); Done(was); return same;
    }
    public byte[] Seen(int x, int y) => seeing.TryGetValue(Key(x, y), out var t) ? Unpack(t.Result, Sight.Z * Sight.Z) : known.TryGetValue(Key(x, y), out var b) ? Unpack(b, Sight.Z * Sight.Z) : null;
    readonly HashSet<int> old = new HashSet<int>(); byte[] mats;      // what was left there is told with the materials of another version
    public byte[] Left(int x, int y, out byte[] mats) { mats = null; if (!things.Remove(Key(x, y), out var b)) return null; if (old.Remove(Key(x, y))) mats = this.mats; return b; }

    // ---- to a file and back: the seed, where the window is, and what is not as the map has it
    public void Write(BinaryWriter w)
    {
        foreach (var t in packing.Values) t.Wait(); foreach (var t in seeing.Values) t.Wait(); Settle(); w.Write(map.seed); w.Write(number); w.Write(zx); w.Write(zy);
        foreach (var all in new[] { kept, known, things }) { w.Write(all.Count); foreach (var (k, b) in all) { w.Write(k); w.Write(b.Length); Sheaf.Put(w, b, b.Length); } }
        w.Write(furnished.Count); foreach (int k in furnished) w.Write(k); Decor.Write(w, decos);
    }
    // `mats`: what each number was a material of, when it was saved
    // `halve`: what he has seen was kept cell by cell
    public static Level Read(BinaryReader r, byte[] mats, bool halve, bool fixed_ = true)
    {
        int seed = r.ReadInt32(); var l = new Level(new Map(seed), r.ReadInt32()); l.zx = r.ReadInt32(); l.zy = r.ReadInt32(); if (l.zx < 0 || l.zy < 0 || l.zx > ZonesWide - Across || l.zy > ZonesHigh - Down) throw new InvalidDataException("a window off the level");
        foreach (var all in new[] { l.kept, l.known, l.things }) for (int n = r.ReadInt32(); n > 0; n--) { int k = r.ReadInt32(), size = r.ReadInt32(); if (k < 0 || k >= ZonesWide * ZonesHigh || size < 0 || size > 1 << 25) throw new InvalidDataException("a zone of " + size); all[k] = r.ReadBytes(size); }
        for (int n = r.ReadInt32(); n > 0; n--) l.furnished.Add(r.ReadInt32()); l.decos = Decor.Read(r, fixed_);
        if (halve) foreach (int k in new List<int>(l.known.Keys)) l.known[k] = Pack(Sight.Halved(Unpack(l.known[k], Cells.Zone * Cells.Zone), Cells.Zone, Cells.Zone));
        bool other = false; for (int i = 0; i < Core.Material.All.Length; i++) other |= mats[i] != i; if (other) { foreach (int k in new List<int>(l.kept.Keys)) { var b = Unpack(l.kept[k], Cells.Complete); Cells.Translate(b, mats); l.kept[k] = Pack(b); } l.old.UnionWith(l.things.Keys); l.mats = mats; } return l;
    }
}
