using System.Collections.Generic;
using System.Threading.Tasks;
using Core;
using Engine;

// The objects: pixel drawings, each of one solid material, that Box2D moves. Every step they push and are pushed, and are then
// written back into the grid, moving the loose matter they cover out of the way. They are not the terrain: a solid that belongs
// to no object stands still, and objects collide with it and with bedded sand.
public partial class Bodies
{
    public class Body
    {
        public PhysicsBody physics;
        public Shape shape;
        public Mat mat;
        public Prop prop;                                                   // what it is a piece of, if it came ready made: how it looks
        internal int owed = Cells.Rest;                                     // of the harm that what does not die is told of: see Cells.Due
        public Barrel barrel;                                               // its life, if it has one
        public List<(int x, int y)> cells = new List<(int x, int y)>();      // the ones it holds in the grid
        public List<int> pixels = new List<int>();                        // which pixel of the shape each of those is
        public int x0 = int.MaxValue, x1 = int.MinValue, y0 = int.MaxValue, y1 = int.MinValue;       // the box around them
        public bool Still => prop != null && prop.still;
        public bool Lives => Still || barrel != null;                       // what is hurt, rather than broken
        internal (Vector2 p, float cos, float sin) placed; internal bool whole;      // where it was last written, and whether every pixel found its cell
        public float wet;                                                   // the share of it under liquid
        internal readonly List<(int x, int y, int pixel)> cover = new List<(int, int, int)>();      // where its pixels fall in this step; kept, as for something large it is a lot of memory to throw away sixty times a second
        internal int joined;                                                // what it is joined to, in the last survey of the grid
        internal int age;                                                   // steps since it was made
        internal Vector2 before;                                            // its speed before the last step of Box2D
        internal float load;                                                // what lay on it in the last step
        internal float beyond;                                              // how much more it is under than the cells it holds say
        internal readonly Dictionary<Mat, float> levels = new Dictionary<Mat, float>();     // where each liquid around it stands
    }

    const float Unit = App.CellsPerMetre;
    const float Gravity = 350 / Unit;          // m/s2
    const float Shove = 1100;                  // the player's push: moves a crate his own height, not one twice that
    const float ShoveSpeed = 6;                // m/s, and no faster than this
    const int Crumb = 24;                      // a cut-off part smaller than this turns to dust
    const float Shock = 600, Budge = 2.5f, Fling = 24;      // an explosion gives the same push to all, so the heavier goes slower; one it would move slower than the second (m/s) it does not move at all
    const float Upright = 50;                  // how hard the liquid turns a crate flat: enough to hold it, not to ignore a player on its edge

    public readonly List<Body> list = new List<Body>();
    public readonly Harms harms = new Harms();
    readonly Cells grid;
    readonly Dictionary<int, PhysicsBody> ground = new Dictionary<int, PhysicsBody>();
    // for each set of joined liquid (see Cells.Joined): what the objects in it put aside beyond their cells, how wide they are
    // together, and where the lowest of their tops and the highest of their bottoms are
    readonly Dictionary<int, (float more, float wide, float top, float bottom)> beyond = new Dictionary<int, (float, float, float, float)>();
    readonly int[] mark;                       // the write in which each cell was last an object's: before it, and after it
    int turn;
    readonly HashSet<int> changed = new HashSet<int>();      // the blocks where the terrain is not as it was
    const int Edge = -1;                       // the key in `ground` of the walls around the world
    readonly bool[] solid;                     // the terrain: what stands still
    static readonly Kind[] Kinds = System.Array.ConvertAll(Core.Material.All, m => m.kind);

    public Bodies(Cells grid) { this.grid = grid; var world = App.Physics; world.contactHitEventThreshold = Least; solid = new bool[grid.W * grid.H]; mark = new int[grid.W * grid.H]; }

    public void Clear()
    {
        foreach (var b in list) { Lift(b); b.physics.Destroy(); }
        list.Clear();
        foreach (var g in ground.Values) g.Destroy();
        ground.Clear();
    }

    public Body Drop(Vector2 centre, int w, int h, Mat mat = Mat.Wood)
    {
        var shape = new Shape(w, h);
        int skinX = Random.Range(0, Skin.W), skinY = Random.Range(0, Mathf.Max(1, Skin.H - h));          // each its own piece of the texture
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++) shape.Add(x, y, Skin.Has((int)mat) ? Skin.At((int)mat, skinX + x, skinY + y) : (byte)Random.Range(0, 256));
        shape.Weigh();
        return Create(shape, mat, centre, PhysicsRotate.identity, Vector2.zero, 0);
    }

    public Body Drop(Vector2 centre, Prop prop)
    {
        var b = Create(prop.Draw(), prop.mat, centre, PhysicsRotate.identity, Vector2.zero, 0, prop);
        if (prop.life > 0) b.barrel = new Barrel { life = prop.life, was = prop.life * 60 - Cells.Rest, left = prop.full };
        return b;
    }

    // a drawing comes to life where it was made: it pushes out what was loose there, and leaves out what had nowhere to go or was
    // solid already. Each part that hangs together is an object
    public void Adopt(Dictionary<(int x, int y), byte> drawing, Mat mat)
    {
        var cells = new List<(int x, int y)>();
        int now = ++turn, x0 = int.MaxValue, x1 = int.MinValue, y0 = int.MaxValue, y1 = int.MinValue;
        foreach (var (x, y) in drawing.Keys)
            if (grid.In(x, y) && grid.KindAt(x, y) != Kind.Static) { cells.Add((x, y)); mark[y * grid.W + x] = now; x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); }
        if (cells.Count == 0) return;
        cells.Sort((a, b) => a.y != b.y ? a.y.CompareTo(b.y) : a.x.CompareTo(b.x));
        grid.MakeRoom(cells, (x, y) => grid.In(x, y) && mark[y * grid.W + x] == now, new List<(int x, int y)>(), (x0 + x1) / 2, 0, true);
        cells.RemoveAll(c => { var kind = grid.KindAt(c.x, c.y); return kind == Kind.Liquid || kind == Kind.Powder; });
        if (cells.Count == 0) return;
        x0 = int.MaxValue; x1 = int.MinValue;
        foreach (var (x, y) in cells) { x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y); }
        var whole = new Shape(x1 - x0 + 1, y1 - y0 + 1);
        foreach (var c in cells) whole.Add(c.x - x0, c.y - y0, drawing[c]);
        foreach (var (part, px, py) in whole.Parts())
            if (part.Count >= Crumb) Write(Create(part, mat, new Vector2(x0 + px + part.Mx, y0 + py + part.My), PhysicsRotate.identity, Vector2.zero, 0));
    }

    public void Remove(Body b) { Lift(b); b.physics.Destroy(); list.Remove(b); }

    // the eraser takes pixels out of the bodies; what is no longer joined goes its own way. So does a projectile, but only of those no
    // tougher than it `digs`, and never of a barrel, which has its life
    public void Cut(Vector2 at, float radius, int digs = int.MaxValue)
    {
        for (int i = list.Count - 1; i >= 0; i--)
        {
            var b = list[i];
            if (digs < int.MaxValue && (b.Lives || Core.Material.All[(int)b.mat].tough > digs)) continue;
            var pose = Pose(b);
            var shape = b.shape;
            if ((pose.p - at).magnitude > Reach(shape) + radius) continue;
            bool cut = false;
            for (int v = 0; v < shape.H; v++)
                for (int u = 0; u < shape.W; u++)
                {
                    if (!shape.Has(u, v) || (World(pose, shape, u + .5f, v + .5f) - at).sqrMagnitude > (radius + .5f) * (radius + .5f)) continue;
                    if (digs < int.MaxValue && radius > 3) { var c = World(pose, shape, u + .5f, v + .5f); if (!grid.Reaches(Mathf.FloorToInt(at.x), Mathf.FloorToInt(at.y), Mathf.FloorToInt(c.x), Mathf.FloorToInt(c.y), digs)) continue; }
                    if (b.Still) { cut = true; continue; }                          // whole, or not at all
                    Lose(b, u, v); cut = true;
                }
            if (cut && b.Still) Remove(b); else if (cut) Remake(i, true);
        }
    }

    // a body that has lost pixels, to the eraser or to fire: each part still joined becomes a body of its own, moving as it was
    void Remake(int i, bool erased = false)
    {
        var b = list[i];
        var pose = Pose(b);
        var shape = b.shape;
        Torn(b);
        Lift(b);
        list.RemoveAt(i);
        float spin = b.physics.angularVelocity;
        var turn = b.physics.rotation;
        var parts = shape.Parts();
        int most = 0; foreach (var p in parts) most = Mathf.Max(most, p.part.Count);
        foreach (var (part, px, py) in parts)
        {
            if (part.Count < Crumb) continue;
            var centre = World(pose, shape, px + part.Mx, py + part.My);
            var piece = Create(part, b.mat, centre, turn, b.physics.GetWorldPointVelocity(centre / Unit), spin, b.prop);
            if (b.barrel == null || part.Count < most) continue;
            // its life stays with the largest piece; the rest is scrap
            piece.barrel = b.barrel; b.barrel = null;
            for (int k = 0; k < piece.barrel.holes.Count; k++) { var h = piece.barrel.holes[k]; piece.barrel.holes[k] = (h.u - px, h.v - py, h.du, h.dv); }
        }
        if (b.barrel != null && !erased) GoOff(b);                          // nothing left of it to go on losing life
        b.physics.Destroy();
    }

    // what the grid did to a body's cells since the last step: fire spreading over them, and eating some
    void Scorch()
    {
        for (int i = list.Count - 1; i >= 0; i--)
        {
            var b = list[i];
            if (b.Still) { foreach (var (x, y) in b.cells) if (grid.mat[y * grid.W + x] != (byte)b.mat) { b.whole = false; break; } continue; }      // what was eaten of it comes back
            bool lost = false;
            for (int k = 0; k < b.cells.Count; k++)
            {
                var (x, y) = b.cells[k];
                int pixel = b.pixels[k];
                int i0 = y * grid.W + x;
                if (grid.mat[i0] == (byte)b.mat) { b.shape.burn[pixel] = grid.life[i0]; b.shape.charge[pixel] = grid.charge[i0]; b.shape.warmth[pixel] = grid.warmth[i0]; if (grid.made[i0] != 0) b.shape.made[pixel] = grid.made[i0]; }
                else { Lose(b, pixel % b.shape.W, pixel / b.shape.W); lost = true; }
            }
            if (lost) Remake(i);
        }
    }

    Body Create(Shape shape, Mat mat, Vector2 centre, PhysicsRotate turn, Vector2 velocity, float spin, Prop prop = null)
    {
        var def = PhysicsBodyDefinition.defaultDefinition;
        def.type = prop != null && prop.still ? PhysicsBody.BodyType.Static : PhysicsBody.BodyType.Dynamic;
        def.position = centre / Unit;
        def.rotation = turn;
        def.linearVelocity = velocity;
        def.angularVelocity = spin;
        def.fastCollisionsAllowed = true;                 // or a fast one goes through a floor one cell thick
        var body = new Body { physics = App.Physics.CreateBody(def), shape = shape, mat = mat, prop = prop };
        var of = PhysicsShapeDefinition.defaultDefinition;
        of.density = Core.Material.All[(int)mat].density;
        of.hitEvents = true;
        foreach (var r in Shape.Cover(shape.Has, 0, 0, shape.W - 1, shape.H - 1))
        {
            var offset = new Vector2(r.x + r.w * .5f - shape.Mx, r.y + r.h * .5f - shape.My) / Unit;
            body.physics.CreateShape(PolygonGeometry.CreateBox(new Vector2(r.w, r.h) / Unit, 0, new PhysicsTransform(offset), false), of);
        }
        list.Add(body);
        return body;
    }

    static (Vector2 p, float cos, float sin) Pose(Body b) => (b.physics.position * Unit, b.physics.rotation.cos, b.physics.rotation.sin);

    // where in the grid a point of the drawing is
    static Vector2 World((Vector2 p, float cos, float sin) pose, Shape s, float u, float v)
    {
        float dx = u - s.Mx, dy = v - s.My;
        return new Vector2(pose.p.x + pose.cos * dx - pose.sin * dy, pose.p.y + pose.sin * dx + pose.cos * dy);
    }

    // how far from its centre of mass the drawing reaches
    static float Reach(Shape s)
    {
        float x = Mathf.Max(s.Mx, s.W - s.Mx), y = Mathf.Max(s.My, s.H - s.My);
        return Mathf.Sqrt(x * x + y * y) + 1;
    }

    // the cells whose middle falls inside the drawing where the body now is
    List<(int x, int y, int pixel)> Cover(Body b) => Cover(b.shape, Pose(b));
    List<(int x, int y, int pixel)> Cover(Shape s, (Vector2 p, float cos, float sin) pose, List<(int x, int y, int pixel)> found = null)
    {
        var (p, cos, sin) = pose;
        float reach = Reach(s);
        if (found == null) found = new List<(int, int, int)>(s.Count + 64); else found.Clear();
        int x0 = Mathf.Max(0, Mathf.FloorToInt(p.x - reach)), x1 = Mathf.Min(grid.W - 1, Mathf.FloorToInt(p.x + reach));
        int y0 = Mathf.Max(0, Mathf.FloorToInt(p.y - reach)), y1 = Mathf.Min(grid.H - 1, Mathf.FloorToInt(p.y + reach));
        for (int y = y0; y <= y1; y++)
        {
            float dy = y + .5f - p.y, across = sin * dy + s.Mx, up = cos * dy + s.My;
            for (int x = x0; x <= x1; x++)
            {
                float dx = x + .5f - p.x, fu = cos * dx + across, fv = up - sin * dx;
                if (fu < 0 || fv < 0) continue;                 // and so the cast is a floor, much cheaper than calling it
                int u = (int)fu, v = (int)fv;
                if (s.Has(u, v)) found.Add((x, y, v * s.W + u));
            }
        }
        return found;
    }

    public void Step(Player player)
    {
        Scorch();
        if (list.Count > 0) Ground();
        // the grid moves water by whole cells and an object moves smoothly: what each really puts aside, beyond its cells
        beyond.Clear();
        Parallel.For(0, list.Count, i => list[i].joined = Afloat(list[i]));
        foreach (var b in list)
        {
            if (b.joined == 0) continue;
            int root = grid.Joined(b.joined, grid.H);
            if (!beyond.TryGetValue(root, out var sum)) sum.top = float.MaxValue;
            beyond[root] = (sum.more + b.beyond, sum.wide + b.x1 - b.x0 + 1, Mathf.Min(sum.top, b.y1 + 1), Mathf.Max(sum.bottom, b.y0));
        }
        foreach (var b in list) if (!b.Still) Float(b);
        var bears = new (float net, float turn, float load)[list.Count]; var middles = new float[list.Count];
        for (int i = 0; i < bears.Length; i++) middles[i] = Pose(list[i]).p.x;
        Parallel.For(0, bears.Length, i => bears[i] = Bears(list[i], middles[i]));
        for (int i = 0; i < bears.Length; i++) if (!list[i].Still) Carry(list[i], bears[i]);
        Blasted();
        foreach (var (x, y, n) in grid.gems) if (n >= 8) Gem(new Vector2(x + .5f, y + .5f), n);
        Barrels();
        Dummies();
        Attracted();
        if (player != null) { Meet(player); Smash(player); }
        foreach (var b in list) { b.age++; b.before = b.physics.linearVelocity; }
        App.Physics.Simulate(1f / 60);
        Struck();
        // where each now lies is worked out for all at once; writing them, one after another
        var poses = new (Vector2 p, float cos, float sin)[list.Count]; var covers = new List<(int x, int y, int pixel)>[list.Count];
        for (int i = 0; i < poses.Length; i++) poses[i] = Pose(list[i]);
        // (what lies still, all of it in its place, is left as it is)
        Parallel.For(0, poses.Length, i => { if (!list[i].whole || list[i].placed != poses[i]) covers[i] = Cover(list[i].shape, poses[i], list[i].cover); });
        for (int i = 0; i < covers.Length; i++)
            if (covers[i] != null) { Write(list[i], covers[i]); list[i].placed = poses[i]; list[i].whole = list[i].cells.Count == covers[i].Count; }
        grid.spared.Clear();
        foreach (var b in list) if (b.Lives) foreach (var (x, y) in b.cells) grid.spared.Add(y * grid.W + x);
    }

    // takes it out of the grid; or, with `stay`, only out of the cells without that mark
    void Lift(Body b, int stay = 0)
    {
        for (int k = 0; k < b.cells.Count; k++)
        {
            var (x, y) = b.cells[k];
            int i = y * grid.W + x;
            bool there = grid.mat[i] == (byte)b.mat;
            if (there) { b.shape.burn[b.pixels[k]] = grid.life[i]; b.shape.charge[b.pixels[k]] = grid.charge[i]; b.shape.warmth[b.pixels[k]] = grid.warmth[i]; if (grid.made[i] != 0) b.shape.made[b.pixels[k]] = grid.made[i]; }
            if (stay != 0 && mark[i] == stay) continue;
            grid.held[i] = false;
            if (there) grid.Set(x, y, Mat.Air);
        }
        b.cells.Clear(); b.pixels.Clear();
        b.x0 = b.y0 = int.MaxValue; b.x1 = b.y1 = int.MinValue;
    }

    void Write(Body b) => Write(b, Cover(b));
    readonly List<(int x, int y)> taken = new List<(int x, int y)>(); List<int> pixels = new List<int>();        // of Write alone
    void Write(Body b, List<(int x, int y, int pixel)> cover)
    {
        int mine = ++turn;
        foreach (var (x, y) in b.cells) mark[y * grid.W + x] = mine;
        taken.Clear(); pixels.Clear();
        foreach (var (x, y, pixel) in cover)
        {
            int i = y * grid.W + x;
            var kind = Kinds[grid.mat[i]];
            if (kind == Kind.Static && mark[i] != mine) continue;       // the terrain, the player, or another object
            if (kind == Kind.Powder && solid[i]) continue;        // the bedded sand it rests on stays
            taken.Add((x, y)); pixels.Add(pixel);
        }
        if (taken.Count == b.cells.Count)
        {
            bool same = true;
            for (int i = 0; i < taken.Count && same; i++) same = taken[i] == b.cells[i] && grid.Get(taken[i].x, taken[i].y) == b.mat;
            if (same) { (b.pixels, pixels) = (pixels, b.pixels); return; }                            // unmoved: leave the water around it asleep
        }

        int now = ++turn;
        foreach (var (x, y) in taken) mark[y * grid.W + x] = now;
        var left = new List<(int x, int y)>();
        foreach (var c in b.cells) if (mark[c.y * grid.W + c.x] != now) left.Add(c);
        Lift(b, now);
        var (p, _, _) = Pose(b);
        float hit = -b.physics.linearVelocity.y * Unit / 60;
        var fresh = new List<(int x, int y)>();
        foreach (var (x, y) in taken) if (!grid.Holds(x, y)) fresh.Add((x, y));
        grid.MakeRoom(fresh, (x, y) => grid.In(x, y) && mark[y * grid.W + x] == now, left, (int)p.x, hit, true);
        for (int i = 0; i < taken.Count; i++)
        {
            var (x, y) = taken[i];
            byte tone = b.shape.tone[pixels[i]], burn = b.shape.burn[pixels[i]];
            int at = y * grid.W + x;
            if (grid.held[at]) grid.shade[at] = tone;                           // it was there already: only another pixel of it
            else if (grid.mat[at] == (byte)Mat.Air) grid.Set(x, y, b.mat, tone);
            else continue;                                                      // there was nowhere to put it: better a gap
            if (grid.life[at] != burn) grid.SetLife(x, y, burn);
            grid.warmth[at] = b.shape.warmth[pixels[i]];
            if (b.shape.made[pixels[i]] != 0) grid.made[at] = b.shape.made[pixels[i]];
            byte charge = b.shape.charge[pixels[i]];
            if (grid.charge[at] != charge) { grid.charge[at] = charge; grid.Wake(x, y); }
            grid.held[at] = true;
            b.cells.Add((x, y)); b.pixels.Add(pixels[i]);
            if (x < b.x0) b.x0 = x; if (x > b.x1) b.x1 = x; if (y < b.y0) b.y0 = y; if (y > b.y1) b.y1 = y;
        }
    }

    // Archimedes: each pixel below the level of the liquid the body is joined to is pushed up by the weight of what it has put aside
    void Float(Body b)
    {
        int x0 = b.x0, x1 = b.x1, y1 = b.y1, joined = b.joined;
        (float more, float wide, float top, float bottom) all = (0, 0, 0, 0);
        if (b.joined != 0) beyond.TryGetValue(grid.Joined(b.joined, grid.H), out all);
        b.wet = 0; b.beyond = 0;
        var found = new Dictionary<Mat, (float near, int nearColumns, float all, int columns, float loose)>();
        // what lies on top of objects counts only when there is no other surface: then they are under it, all of them
        for (int pass = 0; pass < 2 && joined != 0 && !Open(found); pass++)
        {
            found.Clear();
            int root = grid.Joined(joined, y1 + 1);       // with what lies on it too
            foreach (var f in grid.surfaces)
            {
                if (grid.Joined(f.node, y1 + 1) != root) continue;
                found.TryGetValue(f.what, out var sum);
                if (f.above && pass == 0 || f.below) { sum.loose += f.loose; found[f.what] = sum; continue; }
                sum.all += f.level * f.columns.Count; sum.columns += f.columns.Count;
                // the surface close by, so that it rides the waves
                foreach (var (x, top) in f.columns) if (x >= x0 - 24 && x <= x1 + 24) { sum.near += top + 1; sum.nearColumns++; }
                found[f.what] = sum;
            }
        }
        foreach (var what in new List<Mat>(found.Keys)) if (found[what].columns == 0) found.Remove(what);
        foreach (var what in new List<Mat>(b.levels.Keys)) if (!found.ContainsKey(what)) b.levels.Remove(what);
        foreach (var pair in found)
        {
            var sum = pair.Value;
            // by volume: what there is of it, what is on its way, and what the objects in it really put aside
            float level = (sum.nearColumns > x1 - x0 ? sum.near / sum.nearColumns : sum.all / sum.columns);
            // in the gaps alone while it is beside the objects; over them, or under them, across their width too
            float extra = (sum.loose + all.more) / sum.columns, room = extra > 0 ? Mathf.Max(0, all.top - level) : Mathf.Min(0, all.bottom - level);
            level += Mathf.Abs(extra) <= Mathf.Abs(room) ? extra : room + (extra - room) * sum.columns / (sum.columns + all.wide);
            b.levels[pair.Key] = b.levels.TryGetValue(pair.Key, out var was) ? Mathf.Lerp(was, level, .3f) : level;
        }

        if (found.Count > 0)
        {
            // the heaviest liquid lies lowest: a pixel is in the heaviest one whose level it is under
            var liquids = new List<(float level, float weight)>();
            foreach (var pair in b.levels) liquids.Add((pair.Value, Core.Material.All[(int)pair.Key].density));
            liquids.Sort((p, q) => q.weight.CompareTo(p.weight));
            var pose = Pose(b);
            var s = b.shape;
            float under = 0, force = 0;
            var at = Vector2.zero;
            float highest = 0;
            foreach (var liquid in liquids) highest = Mathf.Max(highest, liquid.level);
            for (int v = 0; v < s.H; v++)
            {
                float start = pose.p.y - pose.sin * s.Mx + pose.cos * (v + .5f - s.My);
                if (Mathf.Min(start, start + pose.sin * s.W) - 1 > highest) continue;            // all of this row is over the liquid
                for (int u = 0; u < s.W; u++)
                {
                    if (!s.Has(u, v)) continue;
                    float y = pose.p.y + pose.sin * (u + .5f - s.Mx) + pose.cos * (v + .5f - s.My);
                    float part = 0, lift = 0;
                    for (int k = 0; k < liquids.Count; k++)
                    {
                        float reaches = liquids[k].level - (y - .5f);
                        if (reaches > 1) reaches = 1;
                        if (reaches <= part) continue;
                        lift += (reaches - part) * liquids[k].weight; part = reaches;
                    }
                    if (part == 0) continue;
                    under += part; force += lift;
                    at.x += (pose.p.x + pose.cos * (u + .5f - s.Mx) - pose.sin * (v + .5f - s.My)) * lift; at.y += y * lift;
                }
            }
            if (force > 0)
            {
                b.wet = under / s.Count;
                float level = liquids[0].level;
                foreach (var liquid in liquids) level = Mathf.Max(level, liquid.level);
                b.beyond = under;
                foreach (var (_, y) in b.cells) if (y + 1 <= level) b.beyond--; else if (y < level) b.beyond -= level - y;
                b.physics.ApplyForce(new Vector2(0, force / (Unit * Unit) * Gravity), at / force / Unit, true);
            }
        }
        else if (Sealed(b))
        {
            // it closes the vessel like a piston: the liquid under it has nowhere to go, and so holds it up
            b.wet = .5f;
            b.physics.ApplyForceToCenter(new Vector2(0, b.physics.mass * Gravity), true);
        }
        b.physics.linearDamping = 2.5f * b.wet;
        // bobbing dies down fast, but the brake is capped, so it takes little from a plunge
        // it is stronger where the liquid has only narrow gaps to get by through
        int open = 0;
        foreach (var sum in found.Values) open += sum.columns;
        float narrow = Mathf.Clamp(4f * (x1 - x0 + 1) / Mathf.Max(1, open), 1, 3.5f);
        if (b.wet > 0) b.physics.ApplyForceToCenter(new Vector2(0, -Mathf.Clamp(b.physics.linearVelocity.y, -1, 1) * b.physics.mass * 14 * narrow * b.wet), true);
        b.physics.angularDamping = .05f + 4 * b.wet;
        if (b.wet > 0 && Floats(b)) Right(b);
    }

    // What lies on it presses on it, column by column, each cell by the weight of its material. And where it keeps the liquid
    // around it out, as a boat does, what is below that level lifts it, be it air or cargo
    // (looked up for all the objects at once, and applied one after another)
    (float net, float turn, float load) Bears(Body b, float middle)
    {
        int sea = b.joined == 0 ? 0 : grid.Joined(b.joined, grid.H);
        float net = 0, turn = 0, load = 0;
        foreach (var (x, y) in b.cells)
        {
            if (grid.Holds(x, y + 1)) continue;
            float column = 0; bool lies = true;             // still one on another, down to the object
            for (int v = y + 1; v < grid.H; v++)
            {
                var what = grid.Get(x, v);
                var kind = grid.KindAt(x, v);
                if (kind == Kind.Static)
                {
                    // he weighs through the sand he stands on; right on the object, see Meet
                    if (what == Mat.Actor && lies && v > y + 1) column -= Player.Load / Player.Wide;
                    break;
                }
                float outside = 0;
                foreach (var pair in b.levels) outside = Mathf.Max(outside, Mathf.Clamp01(pair.Value - v) * Core.Material.All[(int)pair.Key].density);
                int n = kind == Kind.Liquid ? grid.NodeAt(x, v) : 0;
                if (kind == Kind.Liquid && sea != 0 && (n != 0 ? grid.Joined(n, grid.H) == sea : b.levels.ContainsKey(what))) continue;      // the sea itself, over it
                lies &= kind == Kind.Powder || kind == Kind.Liquid;
                if (!lies && outside == 0) break;
                column += outside;
                if (lies) column -= Core.Material.All[(int)what].density;
            }
            net += column; turn += column * (x + .5f - middle); load += Mathf.Abs(column);
        }
        return (net, turn, load);
    }

    static void Carry(Body b, (float net, float turn, float load) bears)
    {
        var (net, turn, load) = bears;
        bool changed = Mathf.Abs(load - b.load) > 1;
        b.load = load;
        if (load == 0) return;
        b.physics.ApplyForceToCenter(new Vector2(0, net / (Unit * Unit) * Gravity), changed);
        b.physics.ApplyTorque(turn / (Unit * Unit * Unit) * Gravity, changed);
    }

    // the liquid it is in: the one that touches most of its underside and flanks, not what it carries
    int Afloat(Body b)
    {
        var votes = new Dictionary<int, (int count, int node)>();
        void Touch(int x, int y, int weight)
        {
            int n = grid.NodeAt(x, y);
            if (n == 0) return;
            int root = grid.Joined(n, grid.H);
            votes.TryGetValue(root, out var v); votes[root] = (v.count + weight, n);
        }
        // only from outside: what it holds inside, between its own walls, is its load and not its sea. And with liquid at one side and air at the
        // other it is a dam, which nothing lifts
        int wide = b.x1 - b.x0 + 1, tall = b.y1 - b.y0 + 1; var foot = new int[wide]; var first = new int[tall]; var last = new int[tall]; System.Array.Fill(foot, int.MaxValue); System.Array.Fill(first, int.MaxValue); System.Array.Fill(last, int.MinValue);
        foreach (var (x, y) in b.cells) { ref int f = ref foot[x - b.x0]; if (y < f) f = y; ref int l = ref first[y - b.y0]; if (x < l) l = x; ref int r = ref last[y - b.y0]; if (x > r) r = x; }
        for (int k = 0; k < wide; k++) if (foot[k] != int.MaxValue) Touch(b.x0 + k, foot[k] - 1, 4);
        for (int k = 0; k < tall; k++)
        {
            if (first[k] > last[k]) continue; int y = b.y0 + k; var l = grid.KindAt(first[k] - 1, y); var r = grid.KindAt(last[k] + 1, y);
            if (l == Kind.Liquid && r != Kind.Empty && r != Kind.Gas) Touch(first[k] - 1, y, 1); if (r == Kind.Liquid && l != Kind.Empty && l != Kind.Gas) Touch(last[k] + 1, y, 1);
        }
        int best = 0, most = 0;
        foreach (var v in votes.Values) if (v.count > most) { most = v.count; best = v.node; }
        return best;
    }

    static bool Open(Dictionary<Mat, (float near, int nearColumns, float all, int columns, float loose)> found)
    {
        foreach (var sum in found.Values) if (sum.columns > 0) return true;
        return false;
    }

    bool Floats(Body b)
    {
        foreach (var what in b.levels.Keys) if (Core.Material.All[(int)what].density > Core.Material.All[(int)b.mat].density) return true;
        return false;
    }

    // liquid under most of its underside, and no open surface joined to it
    bool Sealed(Body b)
    {
        int below = 0, wet = 0;
        foreach (var (x, y) in b.cells)
        {
            if (grid.Holds(x, y - 1)) continue;
            below++;
            if (grid.KindAt(x, y - 1) == Kind.Liquid) wet++;
        }
        return wet * 2 > below;
    }

    // Left to Archimedes a square of wood this light floats corner up. Here it is helped to lie flat, as one expects of a crate:
    // a turn towards the nearest flat side, or for something long towards its long side, only while it is in a liquid
    void Right(Body b)
    {
        var s = b.shape;
        bool wide = s.W * 2 >= s.H * 3, tall = s.H * 2 >= s.W * 3;
        float every = wide || tall ? Mathf.PI : Mathf.PI / 2, from = tall ? Mathf.PI / 2 : 0;
        float angle = Mathf.Atan2(b.physics.rotation.sin, b.physics.rotation.cos);
        float off = Mathf.Repeat(angle - from + every / 2, every) - every / 2;
        float inertia = b.physics.mass * (s.W * s.W + s.H * s.H) / (12 * Unit * Unit);
        float spin = b.physics.angularVelocity * Mathf.Deg2Rad;
        b.physics.ApplyTorque(inertia * Mathf.Clamp01(2 * b.wet) * (-Upright * off - 8 * spin), true);
    }

    // explosions knock the objects about; the wood they break off is already gone from the grid
    void Blasted()
    {
        foreach (var blast in grid.blasts)
            foreach (var b in list)
            {
                if (b.Still) continue;
                var (x0, y0, x1, y1) = Around(b);
                float power = grid.Power(blast, x0, y0, x1, y1);
                if (power <= 0) continue;
                var away = (Pose(b).p - new Vector2(blast.x, blast.y)).normalized + new Vector2(0, .6f);
                float gains = Shock * Cells.Punch(blast.force) * power / b.physics.mass;
                if (gains < Budge) continue;
                b.physics.linearVelocity = Vector2.ClampMagnitude(b.physics.linearVelocity + away * gains, Fling);
                b.physics.angularVelocity += Random.Range(-30f, 30f) * Mathf.Min(gains, Fling);
                b.physics.awake = true;
            }
    }

    // a diamond of about so many cells, cut: a flat table, the widest a little under it, and a point below
    void Gem(Vector2 centre, int n)
    {
        Shape best = null; int skinX = Random.Range(0, Skin.W), skinY = Random.Range(0, Skin.H);
        for (float wide = 3; wide < 2 * Mathf.Sqrt(n) + 4; wide += .5f)
        {
            float crown = .22f * wide, tall = .77f * wide; var s = new Shape(Mathf.CeilToInt(wide), Mathf.CeilToInt(tall));
            for (int y = 0; y < s.H; y++)
            {
                float down = s.H - y - .5f, half = wide / 2 * (down < crown ? .6f + .4f * down / crown : Mathf.Max(0, (s.H - down) / (s.H - crown)));
                for (int x = 0; x < s.W; x++) if (Mathf.Abs(x + .5f - s.W * .5f) <= Mathf.Max(half, .5f)) s.Add(x, y, Skin.At((int)Mat.Diamond, skinX + x, skinY + y));
            }
            if (best == null || Mathf.Abs(s.Count - n) < Mathf.Abs(best.Count - n)) best = s;
        }
        best.Weigh(); Create(best, Mat.Diamond, centre, PhysicsRotate.FromRadians(Random.Range(-.5f, .5f)), Vector2.zero, 0);
    }

    // the box round it where it now is, in cells: also for a piece just made, which holds none yet
    static (int x0, int y0, int x1, int y1) Around(Body b)
    {
        var (p, cos, sin) = Pose(b);
        float w = (Mathf.Abs(cos) * b.shape.W + Mathf.Abs(sin) * b.shape.H) * .5f, h = (Mathf.Abs(sin) * b.shape.W + Mathf.Abs(cos) * b.shape.H) * .5f;
        return (Mathf.FloorToInt(p.x - w), Mathf.FloorToInt(p.y - h), Mathf.CeilToInt(p.x + w) - 1, Mathf.CeilToInt(p.y + h) - 1);
    }

    // a magnetic field pulls metal objects, the nearer the harder, and holds them once they are there
    void Attracted()
    {
        foreach (var (x, y, strength) in grid.poles)
            foreach (var b in list)
            {
                if (!Core.Material.All[(int)b.mat].magnetic) continue;
                var (p, _, _) = Pose(b);
                var way = new Vector2(x, y) - p;
                float far = Mathf.Max(0, way.magnitude - Mathf.Min(b.shape.W, b.shape.H) * .5f), pull = Cells.Tug(strength, far);
                if (pull < .02f) continue;
                // no harder than three times its weight, and in proportion over the last cells, so that it stops there
                float a = Mathf.Min(pull / Cells.Pull, 3) * Gravity;
                b.physics.ApplyForceToCenter(way.normalized * Mathf.Min(1, way.magnitude / 12) * a * b.physics.mass, true);
                if (way.magnitude < 40) b.physics.linearVelocity *= .92f;
            }
    }

    // the player is not in Box2D, where he would be something no wood can move and would drag whatever he stands on. Instead:
    // he shoves what blocks his way, weighs on what he stands on, and what comes down on him or runs into him stops there
    void Meet(Player player)
    {
        var centre = new Vector2(player.Cx + Player.Wide * .5f, player.Cy + Player.Tall * .5f);
        Body under = null;
        int held = 0; float feet = 0;
        for (int dx = 0; dx < Player.Wide; dx++)
        {
            var b = Holding(player.Cx + dx, player.Cy - 1);
            if (b == null || under != null && b != under) continue;
            under = b; held++; feet += player.Cx + dx + .5f;
        }
        if (under != null)
            under.physics.ApplyForce(new Vector2(0, -Player.Load / (Unit * Unit) * Gravity), new Vector2(feet / held, player.Cy) / Unit, true);

        if (player.Push != 0)
        {
            var b = Holding(player.PushX, player.PushY);
            if (b != null && b != under && !b.Still && b.physics.linearVelocity.x * player.Push < ShoveSpeed)
                b.physics.ApplyForceToCenter(new Vector2(player.Push * Shove, 0), true);
        }

        foreach (var b in list)
        {
            int depth = b == under || b.Still ? 0 : Depth(b, player);          // how far up from its feet the object reaches into him
            if (depth == 0) continue;
            var (p, _, _) = Pose(b);
            var v = b.physics.linearVelocity;
            if (p.y > centre.y + Player.Tall * .5f)
            {
                // it rests on his head: he carries its weight
                if (v.y < 0) v.y = 0;
                b.physics.position += new Vector2(0, (Player.Tall - depth + 1) / Unit);        // back out of the head
                b.physics.ApplyForceToCenter(new Vector2(0, b.physics.mass * Gravity), true);
            }
            else if (v.x * (centre.x - p.x) > 0) v.x = 0;
            b.physics.linearVelocity = v;
        }
    }

    // 0 when it is not inside him; otherwise 1 + the lowest row of his it reaches
    int Depth(Body b, Player player)
    {
        int lowest = 0;
        var (p, _, _) = Pose(b);
        float reach = Reach(b.shape);
        if (p.x + reach < player.Cx || p.x - reach > player.Cx + Player.Wide || p.y + reach < player.Cy || p.y - reach > player.Cy + Player.Tall) return 0;
        foreach (var (x, y, _) in Cover(b))
            if (x >= player.Cx && x < player.Cx + Player.Wide && y >= player.Cy && y < player.Cy + Player.Tall)
                lowest = lowest == 0 ? y - player.Cy + 1 : Mathf.Min(lowest, y - player.Cy + 1);
        return lowest;
    }

    public Body Holding(int x, int y)
    {
        if (!grid.Holds(x, y)) return null;
        foreach (var b in list) if (b.cells.Contains((x, y))) return b;
        return null;
    }

    // rock and bedded sand near the bodies, as rectangles for Box2D, rebuilt block by block only when they change
    void Ground()
    {
        // from the bottom up, straight over the array, by strips a block wide, all at once: this runs every step
        int w = grid.W, across = (w + Cells.Block - 1) / Cells.Block;
        var mat = grid.mat; var held = grid.held;
        var touched = new bool[(grid.H + Cells.Block - 1) / Cells.Block * across];
        Parallel.For(0, across, strip =>
        {
            for (int y = 0; y < grid.H; y++)
                for (int i = y * w + strip * Cells.Block, end = Mathf.Min(i + Cells.Block, (y + 1) * w); i < end; i++)
                {
                    byte m = mat[i];
                    var kind = Kinds[m];
                    bool now = kind == Kind.Static ? m != (byte)Mat.Actor && !held[i]
                        : kind == Kind.Powder && (i < w || solid[i - w]);       // a powder holds only if it stands on something that does
                    if (now == solid[i]) continue;
                    solid[i] = now;
                    touched[y / Cells.Block * across + strip] = true;
                }
        });
        changed.Clear();
        for (int k = 0; k < touched.Length; k++) if (touched[k]) changed.Add(k / across * 1000 + k % across);
        if (!ground.ContainsKey(Edge))
        {
            // the edge of the world stops objects as it stops matter, even where the floor has been eaten away
            var edge = PhysicsBodyDefinition.defaultDefinition;
            edge.type = PhysicsBody.BodyType.Static;
            var around = App.Physics.CreateBody(edge);
            void Wall(float x, float y, float wide, float tall) => around.CreateShape(PolygonGeometry.CreateBox(new Vector2(wide, tall) / Unit, 0, new PhysicsTransform(new Vector2(x, y) / Unit), false));
            Wall(w / 2f, -50, w + 200, 100); Wall(w / 2f, grid.H + 50, w + 200, 100);
            Wall(-50, grid.H / 2f, 100, grid.H); Wall(w + 50, grid.H / 2f, 100, grid.H);
            ground[Edge] = around;
        }
        const int B = Cells.Block;
        for (int by = 0; by * B < grid.H; by++)
            for (int bx = 0; bx * B < grid.W; bx++)
            {
                int x0 = bx * B, y0 = by * B, x1 = Mathf.Min(x0 + B, grid.W) - 1, y1 = Mathf.Min(y0 + B, grid.H) - 1;
                int key = by * 1000 + bx;
                if (ground.TryGetValue(key, out var old)) { if (!changed.Contains(key)) continue; old.Destroy(); }
                var def = PhysicsBodyDefinition.defaultDefinition;
                def.type = PhysicsBody.BodyType.Static;
                var body = App.Physics.CreateBody(def);
                foreach (var r in Shape.Cover((x, y) => solid[y * grid.W + x], x0, y0, x1, y1))
                {
                    var middle = new Vector2(r.x + r.w * .5f, r.y + r.h * .5f) / Unit;
                    body.CreateShape(PolygonGeometry.CreateBox(new Vector2(r.w, r.h) / Unit, 0, new PhysicsTransform(middle), false));
                }
                ground[key] = body;
            }
    }
}
