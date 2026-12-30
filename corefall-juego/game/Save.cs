using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading.Tasks;
using Core;
using Engine;

// What is written in it is kept in pieces, and what is large is taken as it is, not copied: the game waits for this
public class Sheaf : MemoryStream
{
    readonly List<(int upto, byte[] piece, int n)> taken = new List<(int upto, byte[] piece, int n)>();
    public static void Put(BinaryWriter w, byte[] piece, int n) { if (w.BaseStream is Sheaf s) { w.Flush(); s.taken.Add(((int)s.Length, piece, n)); } else w.Write(piece, 0, n); }
    public void Into(Stream to) { int at = 0; foreach (var (upto, piece, n) in taken) { to.Write(GetBuffer(), at, upto - at); to.Write(piece, 0, n); at = upto; } to.Write(GetBuffer(), at, (int)Length - at); }
}

// The game as it stands, in a file, and back: the grid, him and what he carries, and the objects. What is in the air at that moment, shots
// and sparks, is not kept. Materials, parts and ready-made objects go by name, so that a later version, with others or in another order, still reads it
public partial class App
{
    const string Mark = "COREFALL"; const int Format = 18; public const string Slot = "partida.sav";
    public static bool Saved => File.Exists(Path.Combine(Game.Folder, Slot)) || File.Exists(Path.Combine(Game.Folder, Slot + ".bak"));
    Task writing;

    public void Write(BinaryWriter w)
    {
        w.Write(Mark); w.Write(Format); w.Write(Core.Material.All.Length); for (int i = 0; i < Core.Material.All.Length; i++) w.Write(((Mat)i).ToString());
        // of a level, only what is not as its map has it
        w.Write(level != null); if (level != null) { level.Write(w); w.Write(steps); for (int y = 0; y < Level.Down; y++) for (int x = 0; x < Level.Across; x++) { bool worked = grid.WorkedZone(x, y); w.Write(worked); if (worked) { var all = grid.Take(x, y); Sheaf.Put(w, all, all.Length); } } } else grid.Write(w);
        player.Write(w); bodies.Write(w);
        foreach (var a in arms) { w.Write(a != null); a?.Write(w); }
        foreach (var i in pack.items) w.Write(i?.name ?? ""); foreach (var b in pack.bag) w.Write(b is Part p ? p.name : b is Item i ? i.name : "");
        w.Write(held); w.Write(armed); w.Write(immortal); w.Write(endless); w.Write(limitless); w.Write(vitals); w.Write(brush.ToString()); w.Write(radius); w.Write(steps);
        w.Write(kept.Count); foreach (var (m, x0, y0, x1, y1) in kept) { w.Write(m.ToString()); w.Write(x0); w.Write(y0); w.Write(x1); w.Write(y1); }
        w.Write(signs.Count); foreach (var (x, y, text) in signs) { w.Write(x); w.Write(y); w.Write(text); }
        w.Write(dark); var seen = (byte[])sight.known.Clone(); Sheaf.Put(w, seen, seen.Length); w.Write(hunted); actors.Write(w); actors.Bury(w); w.Write(vigor); run.Write(w); player.stains.Write(w); w.Write(dust.Count + blown.Count); w.Write(dust.ToArray()); foreach (var g in blown) w.Write(g.m); perks.Write(w); if (level != null) pods.Write(w); w.Write(rites.Count); foreach (var o in rites) o.Write(w, actors.list); w.Write(rifts.Count); foreach (var f in rifts) { w.Write(f.x); w.Write(f.y); w.Write(f.won); w.Write(f.age); }
        w.Write(Mark);
    }

    static Mat Of(string name) => Enum.TryParse<Mat>(name, out var m) ? m : Mat.Air;
    static object Thing(string name) => name == "" ? null : Array.Find(Item.All, i => i.name == name) is Item it ? it : Array.Find(Part.All, p => p.name == name);
    public void Read(BinaryReader r)
    {
        if (r.ReadString() != Mark) throw new InvalidDataException("not a saved game"); int format = r.ReadInt32(); if (format < 4 || format > Format) throw new InvalidDataException("saved by another version: " + format);
        var mats = new byte[256]; int n = r.ReadInt32(); if (n < 0 || n > 256) throw new InvalidDataException("materials"); for (int i = 0; i < n; i++) mats[i] = (byte)Of(r.ReadString());
        bodies?.Clear(); signs.Clear(); kept.Clear(); sketch.Clear(); grabbed = null; last = null; measured = null; shots = new Shots(); exhaust = new Exhaust(); bolts = new Bolts();
        // (one of before the room was tall opens in a room as it was then)
        level = null; if (format > 6 && r.ReadBoolean()) { if (format < 17) throw new InvalidDataException("a level of another shape"); level = Level.Read(r, mats, format < 9, format > 12, format > 17); coming = null; stayed = 0; } if (level != null) { Sized(Level.W, Level.H); grid = new Cells(W, H, 7); level.All(); r.ReadInt32(); for (int y = 0; y < Level.Down; y++) for (int x = 0; x < Level.Across; x++) { bool worked = r.ReadBoolean(); var made = worked ? r.ReadBytes(Cells.Complete) : level.Bring(level.zx + x, level.zy + y); if (made.Length < Cells.Plain || worked && made.Length < Cells.Complete) throw new EndOfStreamException(); grid.Put(x, y, made, worked ? mats : null); } } Fit(); if (level != null) goto made_;
        long at = r.BaseStream.Position; int wide = r.ReadInt32(), high = r.ReadInt32(); r.BaseStream.Position = at; if (high == 484 && wide <= 5400) Sized(5400, 484); else if (wide == Wide && high == High) Sized(wide, high); else throw new InvalidDataException("a room of another size");
        grid = new Cells(W, H, 7); grid.Read(r, mats, format);
        made_: player = new Player(grid, Home.x, Home.y, r); bodies = new Bodies(grid) { opens = Opens }; bodies.Read(r, mats);
        for (int i = 0; i < arms.Length; i++) arms[i] = r.ReadBoolean() ? Weapon.Read(r, format > 12) : null;
        for (int i = 0; i < pack.items.Length; i++) pack.items[i] = Thing(r.ReadString()) as Item; for (int i = 0; i < pack.bag.Length; i++) pack.bag[i] = Thing(r.ReadString());
        held = Mathf.Clamp(r.ReadInt32(), 0, arms.Length + pack.items.Length - 1); bool shoots = r.ReadBoolean(); immortal = r.ReadBoolean(); endless = r.ReadBoolean(); limitless = r.ReadBoolean(); vitals = r.ReadBoolean(); brush = Of(r.ReadString()); radius = Mathf.Clamp(r.ReadInt32(), 1, 61); steps = r.ReadInt32();
        for (int k = r.ReadInt32(); k > 0; k--) { var m = Of(r.ReadString()); int x0 = r.ReadInt32(), y0 = r.ReadInt32(), x1 = r.ReadInt32(), y1 = r.ReadInt32(); if (m != Mat.Air) kept.Add((m, x0, y0, x1, y1)); }
        for (int k = r.ReadInt32(); k > 0; k--) signs.Add((r.ReadSingle(), r.ReadSingle(), r.ReadString()));
        // (before there was the dark, nothing was said of what he had seen)
        glow.Out(); sight = new Sight(W, H); if (format > 4) { dark = r.ReadBoolean(); (format < 9 ? Sight.Halved(r.ReadBytes(W * H), W, H) : r.ReadBytes(sight.known.Length)).CopyTo(sight.known, 0); }
        actors = new Actors(this); peopled = grid; if (format > 5) { hunted = r.ReadBoolean(); actors.Read(r); if (format > 9) actors.Unbury(r, format > 15); } perks.Clear(); pods = null; (vigor, run) = format > 13 ? (r.ReadInt32(), new Run(r)) : (0, new Run()); player.Vigor = vigor; dust.Clear(); motes.Clear(); blown.Clear(); if (format > 13) { player.stains.Read(r); foreach (byte m in r.ReadBytes(Math.Clamp(r.ReadInt32(), 0, Fullest))) if (Core.Material.All[mats[m]].kind == Kind.Powder) dust.Add(mats[m]); } if (format > 11) { perks.Read(r); if (level != null) { if (format < 14) throw new InvalidDataException("pods of another kind"); pods = new Pods(r); } } rites.Clear(); rifts.Clear(); flecks.Clear(); if (format > 16) for (int k = Math.Clamp(r.ReadInt32(), 0, 999); k > 0; k--) rites.Add(Rite.Read(r, actors.list)); if (format > 17) for (int k = Math.Clamp(r.ReadInt32(), 0, 999); k > 0; k--) rifts.Add(new Rift { x = r.ReadInt32(), y = r.ReadInt32(), won = Math.Clamp(r.ReadInt32(), 1, Rite.Waves), age = r.ReadInt32() }); player.has = perks;
        if (r.ReadString() != Mark) throw new InvalidDataException("cut short");
        hall = null; if (level == null && W == Wide && H == High) HallsHung(); Furnish(); if (armed != shoots) Arm(); menu.open = false; menu.swap = null; firing = false; eye = null; drawn = false;
    }

    // the copy is made at once and packed and written while the game goes on; with `wait`, before anything else
    // False when it could not be: what there was before is as it was
    public bool unsaved_;
    public bool Save(bool wait)
    {
        if (Ended) return true; writing?.Wait(); Finish(); var copy = new Sheaf(); var w = new BinaryWriter(copy); Write(w); w.Flush();
        writing = Task.Run(() => { try { Game.Write(Slot, s => { using var z = new GZipStream(s, CompressionLevel.Fastest, true); copy.Into(z); }); unsaved_ = false; } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { unsaved_ = true; Program.Log("game not saved: " + e.Message); } });
        if (wait) writing.Wait(); return !unsaved_;
    }

    // what was saved last, or, if that does not read, what was before it. False when neither does: then the room is as new
    public bool Load()
    {
        writing?.Wait();
        foreach (var file in new[] { Slot, Slot + ".bak" })
        {
            string at = Path.Combine(Game.Folder, file); if (!File.Exists(at)) continue;
            try { using var z = new GZipStream(File.OpenRead(at), CompressionMode.Decompress); var all = new MemoryStream(); z.CopyTo(all); all.Position = 0; Read(new BinaryReader(all)); return true; }
            catch (Exception e) when (!(e is OutOfMemoryException)) { Program.Log("not read: " + file + ": " + e.Message); }
        }
        Reset(); return false;
    }
}

public partial class Bodies
{
    // `from`: where their places are told from
    public void Write(BinaryWriter w, List<Body> of = null, Vector2 from = default)
    {
        var all = (of ?? list).FindAll(b => b.shape.Count > 0); w.Write(all.Count);
        foreach (var b in all)
        {
            var s = b.shape; var p = b.physics; w.Write((byte)b.mat); w.Write(b.prop?.name ?? ""); w.Write(s.W); w.Write(s.H); w.Write(s.Mx); w.Write(s.My);
            foreach (bool f in s.full) w.Write(f); w.Write(s.tone); w.Write(s.burn); w.Write(s.charge); w.Write(s.made);
            var at = p.position - from / Unit; w.Write(at.x); w.Write(at.y); w.Write(p.rotation.cos); w.Write(p.rotation.sin); var v = p.linearVelocity; w.Write(v.x); w.Write(v.y); w.Write(p.angularVelocity); w.Write(b.prop != null && b.prop.Lamp ? Kept(b) : b.owed);
            var k = b.barrel; bool hot = s.warmth.AsSpan().IndexOfAnyExcept(0f) >= 0; w.Write((byte)((k != null ? 1 : 0) | (hot ? 2 : 0))); if (hot) foreach (float t in s.warmth) w.Write(t); if (k == null) continue;
            w.Write(k.life); w.Write(k.left); w.Write(k.owed); w.Write(k.hurt); w.Write(k.since); w.Write(k.tick); w.Write(k.fuse); w.Write(k.holes.Count); foreach (var (hu, hv, du, dv) in k.holes) { w.Write(hu); w.Write(hv); w.Write(du); w.Write(dv); }
        }
    }

    // of a lamp, in one number: fixed or loose and which way round (as it was before they broke), whether it is broken, its angle, and the harm it stands still
    static int Kept(Body b) => (b.hung ? b.turned ? 2 : 1 : b.turned ? 3 : 0) + (b.dead ? 4 : 0) + 8 * (Mathf.RoundToInt(b.lean * Mathf.Rad2Deg + 720) % 360) + 8 * 360 * Mathf.Max(0, b.hp);
    void Recall(Body b, int k) { int way = k & 3, hp = k / (8 * 360); b.turned = way >= 2; b.dead = (k & 4) != 0; b.lean = k / 8 % 360 * Mathf.Deg2Rad; if (hp > 0 || b.dead) b.hp = hp; if (way == 1 || way == 2) Fix(b); }

    // each takes the cells it had, which were saved as empty
    public void Read(BinaryReader r, byte[] mats, Vector2 from = default)
    {
        for (int n = r.ReadInt32(); n > 0; n--)
        {
            var mat = (Mat)mats[r.ReadByte()]; string name = r.ReadString(); int w = r.ReadInt32(), h = r.ReadInt32(); if (w < 1 || h < 1 || w > App.W || h > App.W) throw new InvalidDataException("an object of " + w + " x " + h);
            float mx = r.ReadSingle(), my = r.ReadSingle(); var s = new Shape(w, h); var full = r.ReadBytes(w * h); var tone = r.ReadBytes(w * h); for (int i = 0; i < full.Length; i++) if (full[i] != 0) s.Add(i % w, i / w, tone[i]);
            r.ReadBytes(w * h).CopyTo(s.burn, 0); r.ReadBytes(w * h).CopyTo(s.charge, 0); r.ReadBytes(w * h).CopyTo(s.made, 0); for (int i = 0; i < s.made.Length; i++) s.made[i] = mats[s.made[i]]; s.Mx = mx; s.My = my;
            var at = new Vector2(r.ReadSingle(), r.ReadSingle()) + from / Unit; float cos = r.ReadSingle(), sin = r.ReadSingle(); var turn = PhysicsRotate.FromRadians(MathF.Atan2(sin, cos));
            var speed = new Vector2(r.ReadSingle(), r.ReadSingle()); float spin = r.ReadSingle(); int owed = r.ReadInt32(); Barrel k = null;
            byte with = r.ReadByte(); if ((with & 2) != 0) for (int i = 0; i < s.warmth.Length; i++) { float t = r.ReadSingle(); s.warmth[i] = float.IsFinite(t) ? t : 0; }      // (before there was their heat, this only said whether it was a barrel)
            if ((with & 1) != 0) { k = new Barrel { life = r.ReadInt32(), left = r.ReadSingle(), owed = r.ReadInt32(), hurt = r.ReadBoolean(), since = r.ReadInt32(), tick = r.ReadInt32(), fuse = r.ReadInt32() }; k.was = k.life * 60 - k.owed; for (int i = r.ReadInt32(); i > 0; i--) k.holes.Add((r.ReadSingle(), r.ReadSingle(), r.ReadInt32(), r.ReadInt32())); }
            if (mat == Mat.Air || s.Count == 0) continue;
            var prop = name == "" ? null : Prop.Any(name); if (prop == null) k = null;
            var b = Create(s, mat, at * Unit, turn, speed, spin, prop); b.barrel = k; if (prop != null && prop.Lamp) Recall(b, owed); else b.owed = owed; Write(b); if (b.hung) b.grip = Mathf.Max(1, Grip(b));
        }
        Behind();
    }
}

namespace Core
{
    public sealed partial class Cells
    {
        // the cells of him and of the objects go as empty: they take them again
        public void Write(BinaryWriter w)
        {
            w.Write(W); w.Write(H); w.Write(seed); w.Write(frame);
            // block by block, and of those with nothing but air only that: a large room is for the most part empty. Each list by itself, all at once: the game waits for this
            var some = new byte[bw * bh]; System.Threading.Tasks.Parallel.For(0, some.Length, b => { foreach (var (i, n) in Strips(b)) { if (mat.AsSpan(i, n).IndexOfAnyExcept((byte)0) < 0) continue; for (int k = i; k < i + n; k++) if (Own(k)) { some[b] = 1; return; } } });
            w.Write(some); int full = 0; foreach (byte b in some) full += b; var lists = Lists(); var parts = new MemoryStream[lists.Length];
            System.Threading.Tasks.Parallel.For(0, lists.Length, l =>
            {
                var all = lists[l]; var to = parts[l] = new MemoryStream(full * (Block * Block * (l is 6 or 7 ? 4 : 1) + 1));
                for (int b = 0; b < some.Length; b++) if (some[b] != 0) { bool any = false; foreach (var (i, n) in Strips(b)) if (any = all(i, n).IndexOfAnyExcept((byte)0) >= 0) break; to.WriteByte(any ? (byte)1 : (byte)0); if (any) foreach (var (i, n) in Strips(b)) to.Write(all(i, n)); }
            });
            foreach (var p in parts) Sheaf.Put(w, p.GetBuffer(), (int)p.Length);
            w.Write(due.Count); foreach (var d in due) { w.Write(d.x); w.Write(d.y); w.Write(d.r); w.Write((byte)d.holds); w.Write(d.amount); w.Write((byte)d.energy); }
        }

        void Blocks(BinaryReader r, int wide)
        {
            int across = (wide + Block - 1) / Block; IEnumerable<(int i, int n)> Strips(int b) { int x = b % across * Block, y0 = b / across * Block; for (int y = y0; y < Math.Min(H, y0 + Block); y++) yield return (y * W + x, Math.Min(Block, wide - x)); }      // (as it was then, if the room was narrower)
            var some = r.ReadBytes(across * bh); if (some.Length < across * bh) throw new EndOfStreamException(); var row = new byte[Block * 4];
            void Into(int one, Action<int, byte[], int> put) { for (int b = 0; b < some.Length; b++) if (some[b] != 0 && r.ReadBoolean()) foreach (var (i, n) in Strips(b)) { if (r.Read(row, 0, n * one) < n * one) throw new EndOfStreamException(); put(i, row, n); } }
            foreach (var a in new[] { mat, shade, life, charge, made, roamed }) Into(1, (i, from, n) => Array.Copy(from, 0, a, i, n));  foreach (var a in new[] { vx, vy }) Into(4, (i, from, n) => Buffer.BlockCopy(from, 0, a, i * 4, n * 4));
            Into(1, (i, from, n) => { for (int k = 0; k < n; k++) side[i + k] = (sbyte)from[k]; }); foreach (var a in new[] { alone, calm }) Into(1, (i, from, n) => { for (int k = 0; k < n; k++) a[i + k] = from[k] != 0; });
        }

        // the rows of a block, each by its first cell and its length; and every one of the lists that are saved, a piece at a time
        IEnumerable<(int i, int n)> Strips(int b) { int x = b % bw * Block, y0 = b / bw * Block; for (int y = y0; y < Math.Min(H, y0 + Block); y++) yield return (y * W + x, Math.Min(Block, W - x)); }
        bool Own(int i) => mat[i] != 0 && !held[i] && mat[i] != (byte)Mat.Actor;
        delegate ReadOnlySpan<byte> Piece(int i, int n);
        Piece[] Lists()
        {
            byte[] m = new byte[Block], tone = new byte[Block]; var all = new List<Piece> { (i, n) => { for (int k = 0; k < n; k++) m[k] = Own(i + k) ? mat[i + k] : (byte)0; return m.AsSpan(0, n); }, (i, n) => { for (int k = 0; k < n; k++) tone[k] = mat[i + k] == 0 || Own(i + k) ? shade[i + k] : (byte)0; return tone.AsSpan(0, n); } };
            foreach (var a in new[] { life, charge, made, roamed }) all.Add((i, n) => a.AsSpan(i, n)); foreach (var a in new[] { vx, vy }) all.Add((i, n) => System.Runtime.InteropServices.MemoryMarshal.AsBytes(a.AsSpan(i, n)));
            all.Add((i, n) => System.Runtime.InteropServices.MemoryMarshal.AsBytes(side.AsSpan(i, n))); foreach (var a in new[] { alone, calm }) all.Add((i, n) => System.Runtime.InteropServices.MemoryMarshal.AsBytes(a.AsSpan(i, n))); return all.ToArray();
        }

        public void Read(BinaryReader r, byte[] mats, int format = 6)
        {
            int wide = r.ReadInt32(); if (wide > W || wide < 100 || r.ReadInt32() != H) throw new InvalidDataException("a room of another size"); seed = r.ReadUInt32() | 1; frame = r.ReadByte(); int n = W * H;
            void Into(Span<byte> all) { int one = all.Length / n; for (int y = 0; y < H; y++) Some(all.Slice(y * W * one, wide * one)); }      // (row by row: it may be of when the room was narrower)
            void Some(Span<byte> a) { while (a.Length > 0) { int got = r.Read(a); if (got == 0) throw new EndOfStreamException(); a = a.Slice(got); } }
            if (format > 5) Blocks(r, wide); else {
            Into(mat); Into(shade); Into(life); Into(charge); Into(made); Into(roamed); foreach (var a in new[] { vx, vy }) Into(System.Runtime.InteropServices.MemoryMarshal.AsBytes(a.AsSpan())); Into(System.Runtime.InteropServices.MemoryMarshal.AsBytes(side.AsSpan()));
            var flags = new byte[n]; Into(flags); for (int i = 0; i < n; i++) alone[i] = flags[i] != 0; Into(flags); for (int i = 0; i < n; i++) calm[i] = flags[i] != 0; }
            for (int i = 0; i < n; i++) { mat[i] = mats[mat[i]]; made[i] = Keeps[mat[i]] ? mats[made[i]] : (byte)0; if (mat[i] == 0) life[i] = charge[i] = 0; if (!float.IsFinite(vx[i])) vx[i] = 0; if (!float.IsFinite(vy[i])) vy[i] = 0; }
            for (int k = r.ReadInt32(); k > 0; k--) due.Add((r.ReadInt32(), r.ReadInt32(), r.ReadInt32(), (Mat)mats[r.ReadByte()], r.ReadInt32(), (Mat)mats[r.ReadByte()]));
            for (int y = 0; y < H && wide < W; y++) for (int x = wide - 4; x < W; x++) Set(x, y, y < 56 || x >= W - 4 ? Mat.Rock : Mat.Air);      // (what is new of it: ground, and the wall at the far end)
            Mark(0, 0, W - 1, H - 1);
        }
    }

    public sealed partial class Player
    {
        public void Write(BinaryWriter w) { foreach (float f in new[] { X, Y, Vx, Vy, Fuel, Air, Sunk, Ease, foul, current }) w.Write(f); foreach (int i in new[] { atX, atY, Health, owed, holding, aloft, drowning, waiting, Gold }) w.Write(i); w.Write((byte)((wading ? 1 : 0) | (Down ? 2 : 0) | (Falls > 0 ? 4 : 0))); w.Write(flung); }
        public Player(Cells grid, int homeX, int homeY, BinaryReader r)
        {
            this.grid = grid; this.homeX = homeX; this.homeY = homeY; X = r.ReadSingle(); Y = r.ReadSingle(); Vx = r.ReadSingle(); Vy = r.ReadSingle(); Fuel = r.ReadSingle(); Air = r.ReadSingle(); Sunk = r.ReadSingle(); Ease = r.ReadSingle(); foul = r.ReadSingle(); current = r.ReadSingle();
            int x = r.ReadInt32(), y = r.ReadInt32(); Health = Math.Max(0, Math.Min(4 * Full, r.ReadInt32())); owed = r.ReadInt32(); holding = r.ReadInt32(); aloft = r.ReadInt32(); drowning = r.ReadInt32(); waiting = r.ReadInt32(); Gold = Math.Max(0, r.ReadInt32()); byte lay = r.ReadByte(); wading = (lay & 1) != 0; flung = r.ReadBoolean();
            atX = x; atY = y; if ((lay & 2) != 0 && !Dead && grid.In(x, y)) { Down = true; Falls = (lay & 4) != 0 ? 1 : -1; } else if (!Dead) Write(x, y, 0);      // (he lies as he lay; a game saved before that stands him up)
        }
    }

    public sealed partial class Weapon
    {
        public void Write(BinaryWriter w) { w.Write(type.name); w.Write(most); w.Write(charge); w.Write(spread); w.Write(delay); w.Write(recharge); w.Write(energy); w.Write(next); w.Write(wait); w.Write(reload); w.Write(extra); w.Write(slots.Length); foreach (var s in slots) w.Write(s?.name ?? ""); w.Write(fixed_?.name ?? ""); }
        public static Weapon Read(BinaryReader r, bool own = true) { string name = r.ReadString(); var w = new Weapon(Array.Find(WeaponType.All, t => t.name == name) ?? WeaponType.Starter, r); if (own) { string m = r.ReadString(); w.fixed_ = Array.Find(Module.All, p => p.name == m); } return w; }
        Weapon(WeaponType type, BinaryReader r)
        {
            this.type = type; shots = type.shots; most = r.ReadSingle(); charge = r.ReadSingle(); spread = r.ReadSingle(); delay = r.ReadInt32(); recharge = r.ReadInt32(); energy = r.ReadSingle(); next = r.ReadInt32(); wait = r.ReadInt32(); reload = r.ReadInt32(); extra = r.ReadInt32();
            int n = r.ReadInt32(); if (n < 1 || n > 64) throw new InvalidDataException("a weapon of " + n + " slots"); slots = new Part[n]; for (int i = 0; i < n; i++) { string s = r.ReadString(); slots[i] = s == "" ? null : Array.Find(Part.All, p => p.name == s); } next = Math.Max(0, Math.Min(n, next));
        }
    }
}
