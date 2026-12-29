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
        public bool Actor => prop != null && prop.still && !dead;             // one that acts, or stands for one: seen only while he looks at it (see Sight)
        internal bool waits;                              // it is in a zone that does not go: see Step
        internal bool sound;                              // it had lost nothing when it was last looked at (see Scorch)
        public bool Still => hung || prop != null && prop.still;
        internal bool hung;                                                 // a lamp, fixed to the terrain: see Hangs
        internal bool dead; public bool Lit => prop != null && prop.Lamp && !dead; internal int hp, grip; internal float lean;      // a lamp: broken, the harm it stands still, how much ground held it, and at what angle it was drawn
        internal bool turned; static int made; internal readonly int id = ++made * 7919;      // (drawn the other way round; and what sets it apart from the rest)
        public bool Lives => Still || barrel != null || Lit;                       // what is hurt, rather than broken
        internal (Vector2 p, float cos, float sin) placed; internal bool whole;      // where it was last written, and whether every pixel found its cell
        public float wet;                                                   // the share of it under liquid
        internal readonly List<(int x, int y, int pixel)> cover = new List<(int, int, int)>();      // where its pixels fall in this step; kept, as for something large it is a lot of memory to throw away sixty times a second
        internal int joined;                                                // what it is joined to, in the last survey of the grid
        internal readonly List<int> layers = new List<int>();               // and the other liquids it is in, over that one or under it
        internal bool shut;                                                 // it closes a vessel, and what is under it cannot get out
        internal float[] soaked; internal byte[] dyes; internal int seen;      // for Veil: how long each row of the room it is in has been wet, with what at each side, and its age when that was last looked at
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
    readonly Dictionary<int, HashSet<int>> lying = new Dictionary<int, HashSet<int>>();      // for each set of joined liquid, the lighter ones that lie on it, as oil on water
    readonly int[] mark;                       // the write in which each cell was last an object's: before it, and after it
    int turn;
    readonly HashSet<int> changed = new HashSet<int>();      // the blocks where the terrain is not as it was
    // the window on the level goes along: all of them with it, but for their place in the world, that the physics keep. What is of the terrain is by the number of its block
    public void Slide(int dx, int dy)
    {
        Cells.Slide(solid, dy * grid.W + dx); var by = new Vector2(dx, dy); int bx = dx / Cells.Block, by_ = dy / Cells.Block, across = (grid.W + Cells.Block - 1) / Cells.Block, down = (grid.H + Cells.Block - 1) / Cells.Block;
        foreach (var b in list)
        {
            // (of one that lies across the edge there are only the cells inside: once the rest of its place is here, it is written again whole)
            if (b.cells.Count > 0 && Cut(b)) b.whole = false; int n = 0, count = b.cells.Count; b.x0 = b.y0 = int.MaxValue; b.x1 = b.y1 = int.MinValue; b.placed.p -= by; b.sound = false;
            for (int k = 0; k < count; k++)
            {
                int x = b.cells[k].x - dx, y = b.cells[k].y - dy; if (!grid.In(x, y)) { b.whole = false; continue; }
                b.cells[n] = (x, y); b.pixels[n++] = b.pixels[k]; if (x < b.x0) b.x0 = x; if (x > b.x1) b.x1 = x; if (y < b.y0) b.y0 = y; if (y > b.y1) b.y1 = y;
            }
            b.cells.RemoveRange(n, count - n); b.pixels.RemoveRange(n, count - n);
            foreach (var m in new List<Mat>(b.levels.Keys)) b.levels[m] -= dy; if (b.soaked != null && dy != 0) { var wet = new float[grid.H]; var dyes = new byte[2 * grid.H]; for (int y = 0; y < grid.H; y++) if (y + dy >= 0 && y + dy < grid.H) { wet[y] = b.soaked[y + dy]; dyes[2 * y] = b.dyes[2 * (y + dy)]; dyes[2 * y + 1] = b.dyes[2 * (y + dy) + 1]; } b.soaked = wet; b.dyes = dyes; }
        }
        foreach (var o in harms.all) o.over -= by; was -= by; for (int k = 0; k < shattered.Count; k++) shattered[k] -= by;
        var all = new List<KeyValuePair<int, PhysicsBody>>(ground); ground.Clear(); foreach (var (key, g) in all) { int x = key % 1000 - bx, y = key / 1000 - by_; if (key == Edge || x < 0 || y < 0 || x >= across || y >= down) g.Destroy(); else ground[y * 1000 + x] = g; }
        var late = new List<int>(); foreach (int key in came) { int x = key % 1000 - bx, y = key / 1000 - by_; if (x >= 0 && y >= 0 && x < across && y < down) late.Add(y * 1000 + x); } came.Clear(); foreach (int key in late) came.Add(key); Behind();
    }
    // a square of the terrain is another now
    public void Came(int x0, int y0, int side) { for (int y = y0 / Cells.Block; y < (y0 + side) / Cells.Block; y++) for (int x = x0 / Cells.Block; x < (x0 + side) / Cells.Block; x++) { fresh.Add(y * 1000 + x); if (ground.Remove(y * 1000 + x, out var g)) g.Destroy(); } }
    readonly HashSet<int> fresh = new HashSet<int>(), came = new HashSet<int>();      // the blocks that have just been brought; and those the physics have not been told of yet
    const int Apace = 14;                       // of them in a step: they are a long way off, and all at once would hold up the game
    public IEnumerable<PhysicsBody> Grounds => ground.Values;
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
        // (a dot of the smallest brush, all there is of the drawing, is an object too)
        var parts = whole.Parts();
        foreach (var (part, px, py) in parts)
            if (part.Count >= (parts.Count == 1 ? 6 : Crumb)) Write(Create(part, mat, new Vector2(x0 + px + part.Mx, y0 + py + part.My), PhysicsRotate.identity, Vector2.zero, 0));
    }

    public void Remove(Body b) { Lift(b); b.physics.Destroy(); list.Remove(b); }

    // the eraser takes pixels out of the bodies; what is no longer joined goes its own way. So does a projectile, but only of those no
    // tougher than it `digs`, and never of a barrel, which has its life
    // (the eraser, all the way `from` where it was to `at`: a large object is made again once, and not at every hop of a quick stroke)
    public void Cut(Vector2 at, float radius, int digs = int.MaxValue, bool rubble = false, Vector2? from = null)
    {
        var bits = new List<(int x, int y, byte made)>();
        Vector2 way = (from ?? at) - at; float length = way.sqrMagnitude;
        Vector2 Off(Vector2 p) => p - at - way * (length == 0 ? 0 : Mathf.Clamp01(Vector2.Dot(p - at, way) / length));
        for (int i = list.Count - 1; i >= 0; i--)
        {
            var b = list[i];
            if (digs < int.MaxValue && (b.Lives || Core.Material.All[(int)b.mat].tough > digs)) continue;
            var pose = Pose(b);
            var shape = b.shape;
            if (Off(pose.p).magnitude > Reach(shape) + radius) continue;
            bool cut = false;
            for (int v = 0; v < shape.H; v++)
                for (int u = 0; u < shape.W; u++)
                {
                    if (!shape.Has(u, v) || Off(World(pose, shape, u + .5f, v + .5f)).sqrMagnitude > (radius + .5f) * (radius + .5f)) continue;
                    if (digs < int.MaxValue) { var c = World(pose, shape, u + .5f, v + .5f); if (!grid.Reaches(Mathf.FloorToInt(at.x), Mathf.FloorToInt(at.y), Mathf.FloorToInt(c.x), Mathf.FloorToInt(c.y), digs)) continue; }
                    if (b.Still) { cut = true; continue; }                          // whole, or not at all
                    if (rubble && Random.value < .3f) { var c = World(pose, shape, u + .5f, v + .5f); bits.Add((Mathf.FloorToInt(c.x), Mathf.FloorToInt(c.y), shape.made[v * shape.W + u])); }
                    Lose(b, u, v); cut = true;
                }
            if (cut && b.Still) Remove(b); else if (cut) { if (b.Lit && digs == int.MaxValue) b.dead = true; Remake(i, true); }
            // some of it is left as what it comes apart into, as of the terrain: see Cells.Chip
            foreach (var (x, y, made) in bits) if (Core.Material.Rubble(b.mat) != Mat.Air && grid.Get(x, y) == Mat.Air) { grid.Set(x, y, Core.Material.Rubble(b.mat)); if (made != 0) grid.Recall(x, y, (Mat)made); }
            bits.Clear();
        }
    }

    // a body that has lost pixels, to the eraser or to fire: each part still joined becomes a body of its own, moving as it was
    void Remake(int i, bool erased = false, bool grains = false)
    {
        var b = list[i]; Break(b);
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
            if (part.Count < Crumb) { if (grains) Grains(b.mat, part, pose, shape, px, py); continue; }
            var centre = World(pose, shape, px + part.Mx, py + part.My);
            var piece = Create(part, b.mat, centre, turn, b.physics.GetWorldPointVelocity(centre / Unit), spin, b.prop); Write(piece); foreach (var l in b.levels) piece.levels[l.Key] = l.Value; piece.turned = b.turned; piece.dead = b.dead; piece.lean = b.lean; piece.seen = b.seen - b.age; piece.soaked = (float[])b.soaked?.Clone(); piece.dyes = (byte[])b.dyes?.Clone();      // (in its cells at once, or nothing would hold it up in this step)
            if (b.barrel == null || part.Count < most) continue;
            // its life stays with the largest piece; the rest is scrap
            piece.barrel = b.barrel; b.barrel = null;
            for (int k = 0; k < piece.barrel.holes.Count; k++) { var h = piece.barrel.holes[k]; piece.barrel.holes[k] = (h.u - px, h.v - py, h.du, h.dv); }
        }
        if (b.barrel != null && !erased) GoOff(b);                          // nothing left of it to go on losing life
        b.physics.Destroy();
    }

    // too small to be an object, but no less matter: what it comes apart into, as hot, and of the same metals
    void Grains(Mat mat, Shape part, (Vector2 p, float cos, float sin) pose, Shape whole, int px, int py)
    {
        var into = Core.Material.All[(int)mat].loosens; if (into is Mat.Air or Mat.Sand or Mat.Gravel or Mat.Soil) return;      // (stone and earth leave no rubble)
        for (int v = 0; v < part.H; v++)
            for (int u = 0; u < part.W; u++)
            {
                if (!part.Has(u, v)) continue; var c = World(pose, whole, px + u + .5f, py + v + .5f); int x = Mathf.FloorToInt(c.x), y = Mathf.FloorToInt(c.y), k = v * part.W + u;
                if (grid.Get(x, y) != Mat.Air) continue;
                grid.Set(x, y, into); if (Kinds[(int)into] == Kind.Powder) grid.warmth[y * grid.W + x] = part.warmth[k]; if (part.made[k] != 0) grid.Recall(x, y, (Mat)part.made[k]);
            }
    }

    // what a pixel of it is: of what the whole is, but for what the heat has made another solid of (see Shape.made, which only slag has another use for)
    static byte Own(Body b, int pixel) => b.mat != Mat.Slag && b.shape.made[pixel] != 0 ? b.shape.made[pixel] : (byte)b.mat;

    // what the grid did to a body's cells since the last step: fire spreading over them, and eating some
    void Scorch()
    {
        // (what has lost nothing, nearly all of them, is read at once)
        var sound = new bool[list.Count];
        Crew.For(0, list.Count, i =>
        {
            var b = list[i]; if (b.whole && (b.sound || b.Still) && b.cells.Count > 0 && grid.Calm(b.x0, b.y0, b.x1, b.y1)) { sound[i] = true; return; }
            b.sound = false; if (b.Still) return; var s = b.shape; foreach (var (x, y) in b.cells) { int at = y * grid.W + x; if (!grid.held[at] || Kinds[grid.mat[at]] != Kind.Static || grid.mat[at] == (byte)Mat.Actor) return; }
            for (int k = 0; k < b.cells.Count; k++)
            {
                var (x, y) = b.cells[k]; int pixel = b.pixels[k], at = y * grid.W + x; if (grid.mat[at] != (byte)b.mat) s.made[pixel] = grid.mat[at];
                s.burn[pixel] = grid.life[at]; s.charge[pixel] = grid.charge[at]; s.warmth[pixel] = grid.warmth[at]; if (grid.made[at] != 0) s.made[pixel] = grid.made[at];
            }
            sound[i] = b.sound = true;
        });
        for (int i = list.Count - 1; i >= 0; i--)
        {
            if (sound[i]) continue; var b = list[i];
            if (b.Still) { foreach (var (x, y) in b.cells) if (grid.mat[y * grid.W + x] != (byte)b.mat) { b.whole = false; break; } continue; }      // what was eaten of it comes back
            bool lost = false;
            for (int k = 0; k < b.cells.Count; k++)
            {
                var (x, y) = b.cells[k];
                int pixel = b.pixels[k];
                int i0 = y * grid.W + x;
                bool solid = grid.held[i0] && Kinds[grid.mat[i0]] == Kind.Static && grid.mat[i0] != (byte)Mat.Actor; if (solid && grid.mat[i0] != (byte)b.mat) b.shape.made[pixel] = grid.mat[i0];      // clay baked into stone: still part of it
                if (solid) { b.shape.burn[pixel] = grid.life[i0]; b.shape.charge[pixel] = grid.charge[i0]; b.shape.warmth[pixel] = grid.warmth[i0]; if (grid.made[i0] != 0) b.shape.made[pixel] = grid.made[i0]; }
                else { Lose(b, pixel % b.shape.W, pixel / b.shape.W); lost = true; }
            }
            if (lost) Remake(i, false, true);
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
        var body = new Body { physics = App.Physics.CreateBody(def), shape = shape, mat = mat, prop = prop, hp = prop?.frail ?? 0 };
        var of = PhysicsShapeDefinition.defaultDefinition;
        of.density = Core.Material.All[(int)mat].density;
        of.hitEvents = true;
        if (Ball(shape, out float radius))
        {
            // (it weighs what its pixels do; and it rolls as over ground that gives a cell, so it comes to a stop: the smaller, the sooner)
            of.density *= shape.Count / (Mathf.PI * radius * radius); of.drag = 1 / radius; body.physics.CreateBall(new Vector2(shape.W * .5f - shape.Mx, shape.H * .5f - shape.My) / Unit, radius / Unit, of);
        }
        else
        {
            foreach (var piece in Outline.Pieces(shape)) { System.Span<Vector2> corners = stackalloc Vector2[piece.Length]; for (int k = 0; k < corners.Length; k++) corners[k] = new Vector2(piece[k].x - shape.Mx, piece[k].y - shape.My) / Unit; if (PolygonGeometry.Create(corners, out var made)) body.physics.CreateShape(made, of); }
            Weigh(body);
        }
        list.Add(body);
        return body;
    }

    // it weighs what its pixels do, and turns about the middle of them, whatever the pieces it collides with
    static void Weigh(Body b)
    {
        var s = b.shape; if (b.Still || Ball(s, out _)) return; double about = 0; for (int v = 0; v < s.H; v++) for (int u = 0; u < s.W; u++) if (s.full[v * s.W + u]) { double x = u + .5 - s.Mx, y = v + .5 - s.My; about += x * x + y * y + 1 / 6.0; }
        float density = Core.Material.All[(int)b.mat].density; b.physics.Weigh(density * s.Count / (Unit * Unit), (float)(density * about / System.Math.Pow(Unit, 4)));
    }

    // Whether it is round, but for a nick or two. Such a one is a true disc: by the steps of its pixels it would go like a wheel with corners
    internal static bool Ball(Shape s, out float radius)
    {
        radius = (s.W + s.H) / 4f; if (Mathf.Abs(s.W - s.H) > 1 + s.W / 40 || s.W < 6) return false;
        int gone = 0;
        for (int v = 0; v < s.H; v++)
            for (int u = 0; u < s.W; u++)
            {
                float dx = u + .5f - s.W * .5f, dy = v + .5f - s.H * .5f, far = Mathf.Sqrt(dx * dx + dy * dy);
                if (s.full[v * s.W + u]) { if (far > radius + .5f) return false; } else if (far < radius - 1) gone++;
            }
        return gone <= s.Count / 25;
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

    // the objects of the zones that wait (see Zones), out of all this until their turn
    readonly List<Body> away = new List<Body>();
    public void Step(Player player)
    {
        foreach (var b in list) if (!Live(b)) away.Add(b);
        if (away.Count > 0) { list.RemoveAll(b => !Live(b)); foreach (var b in away) if (!b.waits) { b.waits = true; b.physics.held = true; } }
        foreach (var b in list) if (b.waits) { b.waits = false; b.physics.held = false; }
        try { Go(player); } finally { list.AddRange(away); away.Clear(); }
    }
    bool Live(Body b) => b.x1 < b.x0 || !(Cut(b) || Awaits(b)) && grid.Live(b.x0, b.y0, b.x1, b.y1);
    // the physics have not been told yet of the ground about it: it would sink into that
    bool Awaits(Body b)
    {
        if (fresh.Count + came.Count == 0) return false; const int B = Cells.Block;
        for (int y = Mathf.Max(0, b.y0 / B - 1); y <= b.y1 / B + 1; y++) for (int x = Mathf.Max(0, b.x0 / B - 1); x <= b.x1 / B + 1; x++) if (fresh.Contains(y * 1000 + x) || came.Contains(y * 1000 + x)) return true; return false;
    }
    // on which sides the grid is a window on something larger: what touches such an edge may go on beyond it, and waits as what is far does
    public (bool left, bool right, bool down, bool up) opens;
    bool Cut(Body b) => opens.left && b.x0 <= 0 || opens.down && b.y0 <= 0 || opens.right && b.x1 >= grid.W - 1 || opens.up && b.y1 >= grid.H - 1;
    // where the middle of it is, also of one that has no cell in the grid
    public Vector2 Middle(Body b) => b.cells.Count > 0 ? new Vector2((b.x0 + b.x1) * .5f, (b.y0 + b.y1) * .5f) : Pose(b).p;

    int Off(int key) => Mathf.Abs(key % 1000 * Cells.Block - about.x) + Mathf.Abs(key / 1000 * Cells.Block - about.y); (int x, int y) about;
    void Go(Player player)
    {
        if (player != null) about = (player.Cx, player.Cy);
        shattered.Clear(); Hangs();
        Scorch();
        Ground();      // (with no object too: what changes meanwhile would never be known to the first that comes)
        // the grid moves water by whole cells and an object moves smoothly: what each really puts aside, beyond its cells
        beyond.Clear(); lying.Clear();
        foreach (var f in grid.surfaces)
        {
            int last = 0;
            foreach (var (x, top) in f.columns)
            {
                int n = grid.NodeAt(x, top + 1); if (n == 0 || n == last) continue;
                last = n; int sea = grid.Joined(f.node, grid.H); n = grid.Joined(n, grid.H);
                if (!lying.TryGetValue(sea, out var on)) lying[sea] = on = new HashSet<int>();
                if (n != sea) on.Add(n);
            }
        }
        Crew.For(0, list.Count, i => list[i].joined = Afloat(list[i]));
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
        Crew.For(0, bears.Length, i => bears[i] = Bears(list[i], middles[i]));
        for (int i = 0; i < bears.Length; i++) if (!list[i].Still) Carry(list[i], bears[i]);
        Blasted();
        foreach (var (x, y, n) in grid.gems) if (n >= 8) Gem(new Vector2(x + .5f, y + .5f), n);
        Barrels();
        Dummies();
        Attracted();
        if (player != null) { Meet(player); Smash(player); }
        foreach (var b in list) { b.age++; b.before = b.physics.linearVelocity; }
        var stood = new float[list.Count]; for (int i = 0; i < stood.Length; i++) stood[i] = list[i].physics.position.y;
        App.Physics.Simulate(1f / 60);
        // what is shut in under a piston does not give way, whatever weighs on it
        for (int i = 0; i < stood.Length; i++) if (list[i].shut) { var p = list[i].physics; var v = p.linearVelocity; if (v.y < 0) p.linearVelocity = new Vector2(v.x, 0); if (p.position.y < stood[i]) p.position = new Vector2(p.position.x, stood[i]); }
        // nothing goes out by where the room ends: a small piece with a lot on it can be pressed through the one cell of rock there is, and would stay under it for good
        foreach (var b in list)
        {
            var p = b.physics.position * Unit; var to = new Vector2(Mathf.Clamp(p.x, opens.left ? float.MinValue : 1.5f, opens.right ? float.MaxValue : grid.W - 1.5f), opens.down ? p.y : Mathf.Max(p.y, 1.5f)); if (to == p) continue;
            b.physics.position = to / Unit; var v = b.physics.linearVelocity; if (to.x != p.x) v.x = 0; if (to.y != p.y) v.y = 0; b.physics.linearVelocity = v;
        }
        Struck();
        // where each now lies is worked out for all at once; writing them, one after another
        var poses = new (Vector2 p, float cos, float sin)[list.Count]; var covers = new List<(int x, int y, int pixel)>[list.Count];
        for (int i = 0; i < poses.Length; i++) poses[i] = Pose(list[i]);
        // (what lies still, all of it in its place, is left as it is)
        Crew.For(0, poses.Length, i => { if (!list[i].whole || Moved(list[i], poses[i]) > (list[i].wet > 0 ? .1f : 0)) covers[i] = Cover(list[i].shape, poses[i], list[i].cover); });
        for (int i = 0; i < covers.Length; i++)
            if (covers[i] != null) { Between(list[i], poses[i]); Write(list[i], covers[i]); list[i].placed = poses[i]; list[i].whole = list[i].cells.Count == covers[i].Count; }
        Behind(); grid.spared.Clear();
        foreach (var b in list) if (b.Lives) foreach (var (x, y) in b.cells) grid.spared.Add(y * grid.W + x);
    }

    // how far, in cells, it is from where it was last written: at the most, at its far end. Less than a tenth of one is not worth writing: afloat it would
    // go on for ever between one row and the next
    static float Moved(Body b, (Vector2 p, float cos, float sin) to) => (to.p - b.placed.p).magnitude + (Mathf.Abs(to.cos - b.placed.cos) + Mathf.Abs(to.sin - b.placed.sin)) * Reach(b.shape);

    // what goes more than a cell in a step passes through the liquid cell by cell: in one leap a wall thinner than that would leave it on its other side
    void Between(Body b, (Vector2 p, float cos, float sin) to)
    {
        var from = b.placed; if (from.cos == 0 && from.sin == 0) return;
        int n = Mathf.CeilToInt(Moved(b, to));
        if (n < 2) return;
        var (x0, y0, x1, y1) = Around(b); x0 = Mathf.Min(x0, b.x0); y0 = Mathf.Min(y0, b.y0); x1 = Mathf.Max(x1, b.x1); y1 = Mathf.Max(y1, b.y1);
        bool wet = false; for (int y = y0; y <= y1 && !wet; y++) for (int x = x0; x <= x1 && !wet; x++) wet = grid.KindAt(x, y) == Kind.Liquid;
        for (int k = 1; k < n && wet; k++)
        {
            float t = k / (float)n, cos = Mathf.Lerp(from.cos, to.cos, t), sin = Mathf.Lerp(from.sin, to.sin, t), one = Mathf.Sqrt(cos * cos + sin * sin);
            if (one > .1f) Write(b, Cover(b.shape, (Vector2.Lerp(from.p, to.p, t), cos / one, sin / one)));
        }
    }

    // takes it out of the grid; or, with `stay`, only out of the cells without that mark
    void Lift(Body b, int stay = 0)
    {
        for (int k = 0; k < b.cells.Count; k++)
        {
            var (x, y) = b.cells[k];
            int i = y * grid.W + x;
            bool there = grid.held[i] && Kinds[grid.mat[i]] == Kind.Static && grid.mat[i] != (byte)Mat.Actor;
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
            for (int i = 0; i < taken.Count && same; i++) same = taken[i] == b.cells[i] && grid.mat[taken[i].y * grid.W + taken[i].x] == Own(b, pixels[i]);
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
            byte own = Own(b, pixels[i]);
            if (grid.held[at] && grid.mat[at] == own) grid.shade[at] = tone;                           // it was there already: only another pixel of it
            else if (grid.held[at] && grid.mat[at] != (byte)Mat.Actor || grid.mat[at] == (byte)Mat.Air) grid.Set(x, y, (Mat)own, tone);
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
        b.wet = 0; b.beyond = 0; b.shut = false; float push = 0;
        var found = new Dictionary<Mat, (float near, int nearColumns, float all, int columns, float loose)>();
        // what lies on top of objects counts only when there is no other surface: then they are under it, all of them.
        // And if there is none either, the one in the hollow under another object: it is in a jar with a lid
        void Look(int sea, Dictionary<Mat, (float near, int nearColumns, float all, int columns, float loose)> found)
        {
        for (int pass = 0; pass < 3 && sea != 0 && !Open(found); pass++)
        {
            found.Clear();
            int root = grid.Joined(sea, y1 + 1);       // with what lies on it too
            foreach (var f in grid.surfaces)
            {
                if (grid.Joined(f.node, y1 + 1) != root) continue;
                found.TryGetValue(f.what, out var sum);
                if (f.above && pass == 0 || f.below && (pass < 2 || !f.columns.Exists(c => c.x < x0 || c.x > x1))) { sum.loose += f.loose; found[f.what] = sum; continue; }
                sum.all += f.level * f.columns.Count; sum.columns += f.columns.Count;
                // the surface close by, so that it rides the waves
                foreach (var (x, top) in f.columns) if (x >= x0 - 24 && x <= x1 + 24) { sum.near += top + 1; sum.nearColumns++; }
                found[f.what] = sum;
            }
        }
        }
        Look(joined, found); var main = new HashSet<Mat>(found.Keys);
        foreach (int sea in b.layers) { var more = new Dictionary<Mat, (float near, int nearColumns, float all, int columns, float loose)>(); Look(sea, more); foreach (var m in more) if (!found.TryGetValue(m.Key, out var had) || !main.Contains(m.Key) && had.columns < m.Value.columns) found[m.Key] = m.Value; }
        foreach (var what in new List<Mat>(found.Keys)) if (found[what].columns == 0) found.Remove(what);
        foreach (var what in new List<Mat>(b.levels.Keys)) if (!found.ContainsKey(what)) b.levels.Remove(what);
        foreach (var pair in found)
        {
            var sum = pair.Value;
            // by volume: what there is of it, what is on its way, and what the objects in it really put aside
            float level = (sum.nearColumns > x1 - x0 ? sum.near / sum.nearColumns : sum.all / sum.columns);
            // in the gaps alone while it is beside the objects; over them, or under them, across their width too
            float extra = (sum.loose + (main.Contains(pair.Key) ? all.more : 0)) / sum.columns, room = extra > 0 ? Mathf.Max(0, all.top - level) : Mathf.Min(0, all.bottom - level);
            level += Mathf.Abs(extra) <= Mathf.Abs(room) ? extra : room + (extra - room) * sum.columns / (sum.columns + all.wide);
            b.levels[pair.Key] = b.levels.TryGetValue(pair.Key, out var was) ? Mathf.Lerp(was, level, .3f * (b.age < 300 ? 1 : Mathf.Clamp01(1.5f * sum.columns / (x1 - x0 + 1)))) : level;      // (in a narrow gap it leaps by rows with each one it sinks: read slower there once it has come to its place, or it would never rest)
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
                b.wet = under / s.Count; push = force / (Unit * Unit);
                float level = liquids[0].level;
                foreach (var liquid in liquids) level = Mathf.Max(level, liquid.level);
                b.beyond = under;
                foreach (var (_, y) in b.cells) if (y + 1 <= level) b.beyond--; else if (y < level) b.beyond -= level - y;
                b.physics.ApplyForce(new Vector2(0, force / (Unit * Unit) * Gravity), at / force / Unit, true);
            }
        }
        else if (Over(b) is var over && over != Mat.Air)
        {
            // the vessel is full, without a surface anywhere, and it is all in it
            b.wet = 1;
            b.physics.ApplyForceToCenter(new Vector2(0, b.physics.mass * Gravity * Core.Material.All[(int)over].density / Core.Material.All[(int)b.mat].density), true);
        }
        else if (Sealed(b))
        {
            // it closes the vessel like a piston: the liquid under it has nowhere to go, and so holds it up
            b.wet = .5f;
            b.shut = b.joined != 0 && Tight(b);
            b.physics.ApplyForceToCenter(new Vector2(0, b.physics.mass * Gravity), true);
        }
        // of the stone that hangs in the air: nothing pulls it down, and it comes to rest where it is
        if (b.mat == Mat.Hover && !b.Still && !b.hung) { b.physics.ApplyForceToCenter(new Vector2(0, b.physics.mass * Gravity), false); b.physics.linearVelocity *= .97f; b.physics.angularVelocity *= .96f; }
        // what is much lighter than the liquid is braked by the liquid it puts aside, not by the little it weighs, or it would bob for ever: as much as wood in water
        float brake = Mathf.Max(b.wet, push / b.physics.mass / 1.6f);
        b.physics.linearDamping = 2.5f * brake;
        // bobbing dies down fast, but the brake is capped, so it takes little from a plunge
        // it is stronger where the liquid has only narrow gaps to get by through
        int open = 0;
        foreach (var sum in found.Values) open += sum.columns;
        float narrow = Mathf.Clamp(4f * (x1 - x0 + 1) / Mathf.Max(1, open), 1, 3.5f);
        if (b.wet > 0) b.physics.ApplyForceToCenter(new Vector2(0, -Mathf.Clamp(b.physics.linearVelocity.y, -1, 1) * b.physics.mass * Mathf.Min(14 * narrow * brake, 50)), true);
        b.physics.angularDamping = .05f + 4 * b.wet;
        if (b.wet > 0 && Floats(b)) Right(b);
    }

    // What lies on it presses on it, column by column, each cell by the weight of its material. And where it keeps the liquid
    // around it out, as a boat does, what is below that level lifts it, be it air or cargo
    // (looked up for all the objects at once, and applied one after another)
    (float net, float turn, float load) Bears(Body b, float middle)
    {
        int sea = b.joined == 0 ? 0 : grid.Joined(b.joined, grid.H);
        bool In(int n) { n = grid.Joined(n, grid.H); if (n == sea) return true; foreach (int k in b.layers) if (grid.Joined(k, grid.H) == n) return true; return false; }
        float net = 0, turn = 0, load = 0;
        // the sea is kept out only between its own walls, or those of a well it fills: over a shard in a wave there is air too, lower than the level round it
        int[] first = null, last = null;
        if (b.levels.Count > 0 && b.cells.Count > 0)
        {
            first = new int[b.y1 - b.y0 + 1]; last = new int[first.Length]; System.Array.Fill(first, int.MaxValue); System.Array.Fill(last, int.MinValue);
            foreach (var (x, y) in b.cells) { ref int f = ref first[y - b.y0]; if (x < f) f = x; ref int l = ref last[y - b.y0]; if (x > l) l = x; }
        }
        bool Stands(int x, int v) { for (int k = 0; k < 4; k++) if (grid.KindAt(x + k, v) == Kind.Static) return true; return false; }
        bool Shut(int x, int v) => v <= b.y1 && x > first[v - b.y0] && x < last[v - b.y0] || Stands(b.x0 - 3, v) && Stands(b.x1, v);
        var pose = Pose(b); var s = b.shape;
        for (int k = 0; k < b.cells.Count; k++)
        {
            var (x, y) = b.cells[k];
            if (grid.Holds(x, y + 1)) continue;
            // how much higher it really is than the cell it is written in: counted by whole rows, a hull would never come to rest
            float over = pose.p.y + pose.sin * (b.pixels[k] % s.W + .5f - s.Mx) + pose.cos * (b.pixels[k] / s.W + .5f - s.My) - y - .5f;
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
                if (v == y + 1) outside *= 1 - over;
                int n = kind == Kind.Liquid ? grid.NodeAt(x, v) : 0;
                if (kind == Kind.Liquid && sea != 0 && (n != 0 ? In(n) : b.levels.ContainsKey(what))) break;      // the sea itself, over it: and what floats on that rests on the sea
                lies &= kind == Kind.Powder || kind == Kind.Liquid;
                if (!lies && (outside == 0 || !Shut(x, v))) break;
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
        // the liquid brakes a hull by all it keeps out, as Float does by its walls alone; or it would bounce on the water like a ball
        float v = b.physics.linearVelocity.y; if (net > 0) b.physics.ApplyForceToCenter(new Vector2(0, -Mathf.Sign(v) * Mathf.Min(net / (Unit * Unit) * (2.5f * Mathf.Abs(v) + 14 * Mathf.Min(Mathf.Abs(v), 1)), 30 * b.physics.mass * Mathf.Abs(v))), false);
    }

    // the liquid it is in: the one that touches most of its underside and flanks, not what it carries
    int Afloat(Body b)
    {
        b.layers.Clear(); if (!grid.Wet(b.x0, b.y0, b.x1, b.y1)) return 0;      // (most of them)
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
        int dry = 0, under = 0;          // a plug in a hole, with the liquid over it and air below, is not lifted either
        for (int k = 0; k < wide; k++) if (foot[k] != int.MaxValue) { bool Bare(int d) { var kind = grid.KindAt(b.x0 + k, foot[k] - d); return kind == Kind.Empty || kind == Kind.Gas; } if (grid.KindAt(b.x0 + k, foot[k] - 1) == Kind.Liquid) under++; else if (Bare(1) && Bare(2) && Bare(3)) dry++; Touch(b.x0 + k, foot[k] - 1, 4); }
        if (dry > under) return 0;
        for (int k = 0; k < tall; k++)
        {
            if (first[k] > last[k]) continue; int y = b.y0 + k; var l = grid.KindAt(first[k] - 1, y); var r = grid.KindAt(last[k] + 1, y);
            if (l == Kind.Liquid && r != Kind.Empty && r != Kind.Gas) Touch(first[k] - 1, y, 1); if (r == Kind.Liquid && l != Kind.Empty && l != Kind.Gas) Touch(last[k] + 1, y, 1);
        }
        int best = 0, most = 0;
        int cast = 0; foreach (var v in votes.Values) { cast += v.count; if (v.count > most) { most = v.count; best = v.node; } }
        foreach (var v in votes.Values) if (v.node != best && v.count * 10 > cast) b.layers.Add(v.node);
        if (best != 0) { b.layers.Insert(0, best); for (int k = 0; k < b.layers.Count; k++) if (lying.TryGetValue(grid.Joined(b.layers[k], grid.H), out var on)) foreach (int n in on) if (!b.layers.Exists(l => grid.Joined(l, grid.H) == n)) b.layers.Add(n); b.layers.RemoveAt(0); }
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

    // the liquid it is in, when that lies on most of its top too; Air when not
    Mat Over(Body b)
    {
        if (b.joined == 0) return Mat.Air;
        int sea = grid.Joined(b.joined, grid.H);
        int above = 0, wet = 0; var what = Mat.Air;
        foreach (var (x, y) in b.cells)
        {
            if (grid.Holds(x, y + 1)) continue;
            above++;
            if (grid.NodeAt(x, y + 1) is var n && n != 0 && grid.Joined(n, grid.H) == sea && grid.KindAt(x, y + 1) == Kind.Liquid) { wet++; what = grid.Get(x, y + 1); }
        }
        return wet * 2 > above ? what : Mat.Air;
    }

    // something solid against both ends of its lowest row: the liquid has no gap to rise by
    bool Tight(Body b)
    {
        int first = int.MaxValue, last = int.MinValue; foreach (var (x, y) in b.cells) if (y == b.y0) { first = Mathf.Min(first, x); last = Mathf.Max(last, x); }
        return grid.KindAt(first - 1, b.y0) == Kind.Static && grid.KindAt(last + 1, b.y0) == Kind.Static;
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
        if (grid.blasts.Count == 0) return;
        foreach (var b in list)
        {
            if (b.Still) continue;
            // all those of a step together: of ten small ones each might be too little to move it
            var push = Vector2.zero;
            foreach (var blast in grid.blasts)
            {
                float power = Reached(blast, b);
                if (power > 0) push += ((Pose(b).p - new Vector2(blast.x, blast.y)).normalized + new Vector2(0, .6f)) * (Shock * Cells.Punch(blast.force) * power / b.physics.mass);
            }
            if (push.magnitude < Budge) continue;
            b.physics.linearVelocity = Vector2.ClampMagnitude(b.physics.linearVelocity + push, Fling);
            b.physics.angularVelocity += Random.Range(-30f, 30f) * Mathf.Min(push.magnitude, Fling);
            b.physics.awake = true;
        }
    }

    // the wave, that goes further than what is broken: what it finds is thrown as it gets there. (What is within what it breaks has been already, see Blasted)
    public void Blown((int x, int y, int r, float force) wave, float from, float to)
    {
        foreach (var b in list)
        {
            if (b.Still || b.hung || b.cells.Count == 0) continue; var d = Pose(b).p - new Vector2(wave.x, wave.y); float far = d.magnitude; if (far < from || far >= to || far < wave.r * .36f) continue; var (x0, y0, x1, y1) = Around(b); float power = grid.Power(wave, x0, y0, x1, y1); if (power <= 0) continue;
            var push = (d / Mathf.Max(1, far) + new Vector2(0, .45f)) * (.26f * Shock * Cells.Punch(wave.force) * power / b.physics.mass); if (push.magnitude < .5f) continue; b.physics.linearVelocity = Vector2.ClampMagnitude(b.physics.linearVelocity + push, Mathf.Max(Fling, b.physics.linearVelocity.magnitude)); b.physics.angularVelocity += Random.Range(-20f, 20f) * Mathf.Min(push.magnitude, 8); b.physics.awake = true;
        }
    }

    // The roofs about there come down: whole rocks, each wider at its foot so that it comes free, and no more than so many. Of one material each, as every object is; what belongs to objects or is too tough stays
    const int Rocks = 14;
    public void Quake(int cx, int cy, int r, int tough)
    {
        int many = 0; for (int x = cx - r; x <= cx + r && many < Rocks;)
        {
            int half = Random.Range(7, 14), tall = Random.Range(9, 20), mid = x + half; x += 2 * half + Random.Range(2, 9); int far = (int)Mathf.Sqrt(Mathf.Max(0, r * r - (mid - cx) * (mid - cx))), foot = -1; bool hollow = false;
            for (int y = cy - far; y <= cy + far && foot < 0; y++) { var kind = grid.KindAt(mid, y); if (kind is Kind.Empty or Kind.Gas) hollow = true; else if (hollow && kind == Kind.Static && !grid.Holds(mid, y) && grid.Get(mid, y) != Mat.Actor) foot = y; else hollow = false; }
            if (foot < 0) continue; var mat = grid.Get(mid, foot); if (Core.Material.All[(int)mat].tough > tough || mat is Mat.Sill or Mat.Barrier) continue;
            // (from as low as the roof hangs beside it)
            int low = foot - 6; var s = new Shape(2 * half + 1, tall + 6); for (int v = 0; v < s.H; v++) for (int u = -half; u <= half; u++) { int X = mid + u, Y = low + v; float up = (v - 6) / (float)tall, wide = half * Mathf.Sqrt(Mathf.Max(0, 1 - Mathf.Max(0, up))) * (.86f + .28f * Mathf.PerlinNoise(mid * .7f + 5, Y * .23f)); if (Mathf.Abs(u) <= wide && grid.In(X, Y) && grid.Get(X, Y) == mat && !grid.Holds(X, Y)) { s.Add(u + half, v, Skin.At((int)mat, X, Y)); int i = Y * grid.W + X, k = v * s.W + u + half; s.made[k] = grid.made[i]; s.warmth[k] = grid.warmth[i]; } }
            foreach (var (part, px, py) in s.Parts()) { if (part.Count < 60) continue; for (int v = 0; v < part.H; v++) for (int u = 0; u < part.W; u++) if (part.Has(u, v)) grid.Set(mid - half + px + u, low + py + v, Mat.Air); for (int v = -1; v <= part.H; v++) for (int u = -1; u <= part.W; u++) { int X = mid - half + px + u, Y = low + py + v; if (!part.Has(u, v) && (part.Has(u - 1, v) || part.Has(u + 1, v) || part.Has(u, v - 1) || part.Has(u, v + 1)) && grid.In(X, Y) && !grid.Holds(X, Y) && grid.Get(X, Y) == mat) grid.Set(X, Y, Mat.Air); } part.Weigh(); Create(part, mat, new Vector2(mid - half + px + part.Mx, low + py + part.My), PhysicsRotate.identity, new Vector2(Random.Range(-.6f, .6f), -2), Random.Range(-20f, 20f)); many++; }      // (with a crack round it, or it would hold)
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

    // how near an explosion is to the object itself: the box round a leaning plank, an arch or a pot is mostly air, and it may even go off in there
    float Reached((int x, int y, int r, float force) blast, Body b)
    {
        var (x0, y0, x1, y1) = Around(b); float power = grid.Power(blast, x0, y0, x1, y1);
        if (power <= 0 || b.cells.Count == 0) return power;
        var (x, y) = Nearest(b, blast.x, blast.y);
        return blast.x >= x0 && blast.x <= x1 && blast.y >= y0 && blast.y <= y1 ? grid.Power(blast, x, y, x, y) : Mathf.Min(power, 1 - new Vector2(x - blast.x, y - blast.y).magnitude / blast.r);
    }
    static (int x, int y) Nearest(Body b, int x, int y)
    {
        long least = long.MaxValue; var at = (x, y);
        foreach (var (X, Y) in b.cells) { long d = (long)(X - x) * (X - x) + (long)(Y - y) * (Y - y); if (d < least) (least, at) = (d, (X, Y)); }
        return at;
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

    public Body Holding(int x, int y)
    {
        if (!grid.Holds(x, y)) return null;
        foreach (var b in list) if (x >= b.x0 && x <= b.x1 && y >= b.y0 && y <= b.y1 && b.cells.Contains((x, y))) return b;
        return null;
    }

    // rock and bedded sand near the bodies, as rectangles for Box2D, rebuilt block by block only when they change
    bool surveyed;                             // it has gone over all of it once
    void Ground()
    {
        // from the bottom up, straight over the array, by strips a block wide, all at once: this runs every step
        int w = grid.W, across = (w + Cells.Block - 1) / Cells.Block;
        var mat = grid.mat; var held = grid.held;
        bool brought = fresh.Count > 0; var touched = new bool[(grid.H + Cells.Block - 1) / Cells.Block * across];
        Crew.For(0, across, strip =>
        {
            // (only where something has changed; and what is over that, as a powder is held by what is under it)
            bool under = false;
            for (int by = 0; by * Cells.Block < grid.H; by++)
            {
              if (surveyed && !under && !grid.Stirred(by * across + strip) && !(brought && fresh.Contains(by * 1000 + strip))) continue;
              for (int y = by * Cells.Block, y1 = Mathf.Min(y + Cells.Block, grid.H); y < y1; y++)
                for (int i = y * w + strip * Cells.Block, end = Mathf.Min(i + Cells.Block, (y + 1) * w); i < end; i++)
                {
                    byte m = mat[i];
                    var kind = Kinds[m];
                    bool now = kind == Kind.Static ? m != (byte)Mat.Actor && !held[i]
                        : kind == Kind.Powder && (i < w || solid[i - w]);       // a powder holds only if it stands on something that does
                    if (now == solid[i]) continue;
                    solid[i] = now;
                    touched[by * across + strip] = true;
                }
              under = touched[by * across + strip];
            }
        });
        surveyed = true;
        changed.Clear();
        for (int k = 0; k < touched.Length; k++) if (touched[k]) { int key = k / across * 1000 + k % across; if (fresh.Contains(key)) came.Add(key); else { changed.Add(key); came.Remove(key); } }
        if (brought) { foreach (int key in fresh) came.Add(key); fresh.Clear(); }
        // (at once when all of it has just come; and the nearest first, by where he is)
        if (came.Count > 0) { var next = new List<int>(came); if (ground.Count == 0) { } else if (next.Count > Apace) { next.Sort((a, b) => Off(a).CompareTo(Off(b))); next.RemoveRange(Apace, next.Count - Apace); } foreach (int key in next) { changed.Add(key); came.Remove(key); } }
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
                if (came.Contains(key)) continue; if (ground.TryGetValue(key, out var old)) { if (!changed.Contains(key)) continue; old.Destroy(); }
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
