using System.Collections.Generic;
using Core;
using Unity.U2D.Physics;
using UnityEngine;

// The objects made of wood: pixel drawings that Box2D moves. Every step they push and are pushed, and are then written back into
// the grid as Mat.Wood, moving the loose matter they cover out of the way. They are not the terrain: wood that belongs to no
// object stands still, like rock, and objects collide with it, with rock and with bedded sand.
public class Bodies
{
    public class Body
    {
        public PhysicsBody physics;
        public Shape shape;
        public List<(int x, int y)> cells = new List<(int x, int y)>();      // the ones it holds in the grid
        internal List<int> pixels = new List<int>();                        // which pixel of the shape each of those is
        public float wet;                                                   // the share of it under liquid
        internal float level = float.NaN;                                   // where it takes the surface around it to be
    }

    const float Unit = App.CellsPerMetre;
    const float Gravity = 350 / Unit;          // m/s2
    const float Shove = 1100;                  // the player's push: moves a crate his own height, not one twice that
    const float ShoveSpeed = 6;                // m/s, and no faster than this
    const int Crumb = 24;                      // a cut-off part smaller than this turns to dust
    const float BlastPush = 1.2f, BlastTop = 9;       // m/s that one grain's explosion adds, and no body is thrown faster than the second
    const float Upright = 50;                  // how hard the liquid turns a crate flat: enough to hold it, not to ignore a player on its edge

    public readonly List<Body> list = new List<Body>();
    readonly Cells grid;
    readonly Dictionary<int, (PhysicsBody body, long hash)> ground = new Dictionary<int, (PhysicsBody, long)>();
    const int Edge = -1;                       // the key in `ground` of the walls around the world
    readonly bool[] solid;                     // the terrain: what stands still
    readonly bool[] owned;                     // the wood that is an object's, not the terrain's

    public Bodies(Cells grid) { this.grid = grid; solid = new bool[grid.W * grid.H]; owned = new bool[grid.W * grid.H]; }

    public void Clear()
    {
        foreach (var b in list) { Lift(b); b.physics.Destroy(); }
        list.Clear();
        foreach (var g in ground.Values) g.body.Destroy();
        ground.Clear();
    }

    public Body Drop(Vector2 centre, int w, int h)
    {
        var shape = new Shape(w, h);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++) shape.Add(x, y, (byte)Random.Range(0, 256));
        shape.Weigh();
        return Create(shape, centre, PhysicsRotate.identity, Vector2.zero, 0);
    }

    // the eraser takes pixels out of the bodies; what is no longer joined goes its own way
    public void Cut(Vector2 at, float radius)
    {
        for (int i = list.Count - 1; i >= 0; i--)
        {
            var b = list[i];
            var pose = Pose(b);
            var shape = b.shape;
            bool cut = false;
            for (int v = 0; v < shape.H; v++)
                for (int u = 0; u < shape.W; u++)
                {
                    if (!shape.Has(u, v) || (World(pose, shape, u + .5f, v + .5f) - at).sqrMagnitude > (radius + .5f) * (radius + .5f)) continue;
                    shape.Remove(u, v); cut = true;
                }
            if (cut) Remake(i);
        }
    }

    // a body that has lost pixels, to the eraser or to fire: each part still joined becomes a body of its own, moving as it was
    void Remake(int i)
    {
        var b = list[i];
        var pose = Pose(b);
        var shape = b.shape;
        Lift(b);
        list.RemoveAt(i);
        float spin = b.physics.angularVelocity;
        var turn = b.physics.rotation;
        foreach (var (part, px, py) in shape.Parts())
        {
            if (part.Count < Crumb) continue;
            var centre = World(pose, shape, px + part.Mx, py + part.My);
            Create(part, centre, turn, b.physics.GetWorldPointVelocity(centre / Unit), spin);
        }
        b.physics.Destroy();
    }

    // what the grid did to a body's cells since the last step: fire spreading over them, and eating some
    void Scorch()
    {
        for (int i = list.Count - 1; i >= 0; i--)
        {
            var b = list[i];
            bool lost = false;
            for (int k = 0; k < b.cells.Count; k++)
            {
                var (x, y) = b.cells[k];
                int pixel = b.pixels[k];
                if (grid.Get(x, y) == Mat.Wood) b.shape.burn[pixel] = (byte)grid.Life(x, y);
                else { b.shape.Remove(pixel % b.shape.W, pixel / b.shape.W); lost = true; }
            }
            if (lost) Remake(i);
        }
    }

    Body Create(Shape shape, Vector2 centre, PhysicsRotate turn, Vector2 velocity, float spin)
    {
        var def = PhysicsBodyDefinition.defaultDefinition;
        def.type = PhysicsBody.BodyType.Dynamic;
        def.position = centre / Unit;
        def.rotation = turn;
        def.linearVelocity = velocity;
        def.angularVelocity = spin;
        def.fastCollisionsAllowed = true;                 // or a fast one goes through a floor one cell thick
        var body = new Body { physics = App.Physics.CreateBody(def), shape = shape };
        var of = PhysicsShapeDefinition.defaultDefinition;
        of.density = Core.Material.All[(int)Mat.Wood].density;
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
    List<(int x, int y, int pixel)> Cover(Body b)
    {
        var (p, cos, sin) = Pose(b);
        var s = b.shape;
        float reach = Reach(s);
        var found = new List<(int, int, int)>();
        for (int y = Mathf.FloorToInt(p.y - reach); y <= p.y + reach; y++)
            for (int x = Mathf.FloorToInt(p.x - reach); x <= p.x + reach; x++)
            {
                float dx = x + .5f - p.x, dy = y + .5f - p.y;
                int u = Mathf.FloorToInt(cos * dx + sin * dy + s.Mx), v = Mathf.FloorToInt(-sin * dx + cos * dy + s.My);
                if (grid.In(x, y) && s.Has(u, v)) found.Add((x, y, v * s.W + u));
            }
        return found;
    }

    public void Step(Player player)
    {
        Scorch();
        if (list.Count > 0) Ground();
        foreach (var b in list) Float(b);
        Blasted();
        if (player != null) Meet(player);
        App.Physics.Simulate(1f / 60);
        foreach (var b in list) Write(b);
    }

    void Lift(Body b)
    {
        for (int k = 0; k < b.cells.Count; k++)
        {
            var (x, y) = b.cells[k];
            owned[y * grid.W + x] = false;
            if (grid.Get(x, y) != Mat.Wood) continue;
            b.shape.burn[b.pixels[k]] = (byte)grid.Life(x, y);
            grid.Set(x, y, Mat.Air);
        }
        b.cells.Clear(); b.pixels.Clear();
    }

    void Write(Body b)
    {
        var mine = new HashSet<(int, int)>(b.cells);
        var taken = new List<(int x, int y)>();
        var pixels = new List<int>();
        foreach (var (x, y, pixel) in Cover(b))
        {
            var kind = grid.KindAt(x, y);
            if (kind == Kind.Static && !mine.Contains((x, y))) continue;       // the terrain, the player, or another object
            if (kind == Kind.Powder && solid[y * grid.W + x]) continue;        // the bedded sand it rests on stays
            taken.Add((x, y)); pixels.Add(pixel);
        }
        if (taken.Count == b.cells.Count)
        {
            bool same = true;
            for (int i = 0; i < taken.Count && same; i++) same = taken[i] == b.cells[i] && grid.Get(taken[i].x, taken[i].y) == Mat.Wood;
            if (same) { b.pixels = pixels; return; }                            // unmoved: leave the water around it asleep
        }

        var now = new HashSet<(int, int)>(taken);
        var left = new List<(int x, int y)>();
        foreach (var c in b.cells) if (!now.Contains(c)) left.Add(c);
        Lift(b);
        var (p, _, _) = Pose(b);
        float hit = -b.physics.linearVelocity.y * Unit / 60;
        grid.MakeRoom(taken, (x, y) => now.Contains((x, y)), left, (int)p.x, hit);
        for (int i = 0; i < taken.Count; i++)
        {
            var (x, y) = taken[i];
            if (grid.Get(x, y) != Mat.Air) continue;                            // there was nowhere to put it: better a gap
            grid.Set(x, y, Mat.Wood, b.shape.tone[pixels[i]]);
            grid.SetLife(x, y, b.shape.burn[pixels[i]]);
            owned[y * grid.W + x] = true;
            b.cells.Add((x, y)); b.pixels.Add(pixels[i]);
        }
    }

    // Archimedes: each pixel below the surface around the body is pushed up by the weight of the liquid it has put aside
    void Float(Body b)
    {
        int x0 = int.MaxValue, x1 = int.MinValue, y0 = int.MaxValue, y1 = int.MinValue;
        foreach (var (x, y, _) in Cover(b)) { x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y); }

        // the surface is read a little way off both ends: right against the body the water is what the body is moving
        float sum = 0, weights = 0; int columns = 0;
        for (int i = 0; i < 4 && x1 >= x0; i++)
        {
            int x = i < 2 ? x0 - 2 - i * 4 : x1 + 2 + (i - 2) * 4, y = y0;
            while (y <= y1 && grid.KindAt(x, y) != Kind.Liquid) y++;
            if (y > y1) continue;
            float weight = Core.Material.All[(int)grid.Get(x, y)].density;
            while (y <= y1 + 1 && grid.KindAt(x, y) == Kind.Liquid) y++;
            sum += y; weights += weight; columns++;
        }

        if (columns > 0) grid.Balance(x0 - 1, x1 + 1, y0);
        b.wet = 0;
        if (columns == 0) b.level = float.NaN;
        else
        {
            float found = sum / columns, weight = weights / columns;
            b.level = float.IsNaN(b.level) ? found : Mathf.Lerp(b.level, found, .15f);
            var pose = Pose(b);
            var s = b.shape;
            float under = 0;
            var at = Vector2.zero;
            for (int v = 0; v < s.H; v++)
                for (int u = 0; u < s.W; u++)
                {
                    if (!s.Has(u, v)) continue;
                    var w = World(pose, s, u + .5f, v + .5f);
                    float part = Mathf.Clamp01(b.level - (w.y - .5f));
                    under += part; at += w * part;
                }
            if (under > 0)
            {
                b.wet = under / s.Count;
                b.physics.ApplyForce(new Vector2(0, under * weight / (Unit * Unit) * Gravity), at / under / Unit, true);
            }
        }
        b.physics.linearDamping = 2.5f * b.wet;
        // bobbing dies down fast, but the brake is capped, so it takes little from a plunge
        if (b.wet > 0) b.physics.ApplyForceToCenter(new Vector2(0, -Mathf.Clamp(b.physics.linearVelocity.y, -1, 1) * b.physics.mass * 14 * b.wet), true);
        b.physics.angularDamping = .05f + 4 * b.wet;
        if (b.wet > 0) Right(b);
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
        foreach (var (x, y, r) in grid.blasts)
            foreach (var b in list)
            {
                var (p, _, _) = Pose(b);
                var away = p - new Vector2(x, y);
                if (away.magnitude > 2 * r + Mathf.Max(b.shape.W, b.shape.H) * .5f) continue;
                var v = b.physics.linearVelocity + (away.normalized + new Vector2(0, .6f)) * BlastPush;
                b.physics.linearVelocity = Vector2.ClampMagnitude(v, BlastTop);
                b.physics.awake = true;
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
            if (b != null && b != under && b.physics.linearVelocity.x * player.Push < ShoveSpeed)
                b.physics.ApplyForceToCenter(new Vector2(player.Push * Shove, 0), true);
        }

        foreach (var b in list)
        {
            int depth = b == under ? 0 : Depth(b, player);          // how far up from its feet the object reaches into him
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
        if (grid.Get(x, y) != Mat.Wood) return null;
        foreach (var b in list) if (b.cells.Contains((x, y))) return b;
        return null;
    }

    // rock and bedded sand near the bodies, as rectangles for Box2D, rebuilt block by block only when they change
    void Ground()
    {
        // row by row from the bottom, straight over the array: this runs every step
        int w = grid.W;
        for (int i = 0; i < solid.Length; i++)
        {
            var m = (Mat)grid.mat[i];
            var kind = Core.Material.All[(int)m].kind;
            solid[i] = kind == Kind.Static && m != Mat.Actor && !owned[i]
                || kind == Kind.Powder && (i < w || solid[i - w]);       // a powder holds only if it stands on something that does
        }
        if (!ground.ContainsKey(Edge))
        {
            // the edge of the world stops objects as it stops matter, even where the floor has been eaten away
            var edge = PhysicsBodyDefinition.defaultDefinition;
            edge.type = PhysicsBody.BodyType.Static;
            var around = App.Physics.CreateBody(edge);
            void Wall(float x, float y, float wide, float tall) => around.CreateShape(PolygonGeometry.CreateBox(new Vector2(wide, tall) / Unit, 0, new PhysicsTransform(new Vector2(x, y) / Unit), false));
            Wall(w / 2f, -50, w + 200, 100); Wall(w / 2f, grid.H + 50, w + 200, 100);
            Wall(-50, grid.H / 2f, 100, grid.H); Wall(w + 50, grid.H / 2f, 100, grid.H);
            ground[Edge] = (around, 0);
        }
        const int B = Cells.Block;
        for (int by = 0; by * B < grid.H; by++)
            for (int bx = 0; bx * B < grid.W; bx++)
            {
                int x0 = bx * B, y0 = by * B, x1 = Mathf.Min(x0 + B, grid.W) - 1, y1 = Mathf.Min(y0 + B, grid.H) - 1;
                long hash = 17;
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++) hash = hash * 31 + (solid[y * grid.W + x] ? 1 : 2);
                int key = by * 1000 + bx;
                if (ground.TryGetValue(key, out var old)) { if (old.hash == hash) continue; old.body.Destroy(); }
                var def = PhysicsBodyDefinition.defaultDefinition;
                def.type = PhysicsBody.BodyType.Static;
                var body = App.Physics.CreateBody(def);
                foreach (var r in Shape.Cover((x, y) => solid[y * grid.W + x], x0, y0, x1, y1))
                {
                    var middle = new Vector2(r.x + r.w * .5f, r.y + r.h * .5f) / Unit;
                    body.CreateShape(PolygonGeometry.CreateBox(new Vector2(r.w, r.h) / Unit, 0, new PhysicsTransform(middle), false));
                }
                ground[key] = (body, hash);
            }
    }
}
