using System.Collections.Generic;
using Core;
using Unity.U2D.Physics;
using UnityEngine;

// The rigid bodies of wood: pixel drawings that Box2D moves. Every step they push and are pushed, and are then written back into
// the grid as Mat.Wood, moving the loose matter they cover out of the way. Rock and bedded sand are what they collide with.
public class Bodies
{
    public class Body
    {
        public PhysicsBody physics;
        public Shape shape;
        public List<(int x, int y)> cells = new List<(int x, int y)>();      // the ones it holds in the grid
        public float wet;                                                   // the share of it under liquid
        internal float level = float.NaN;                                   // where it takes the surface around it to be
    }

    const float Unit = App.CellsPerMetre;
    const float Gravity = 350 / Unit;          // m/s2
    const float Shove = 150;                   // the player's push: moves a small crate, not a big one
    const float ShoveSpeed = 5;                // m/s, and no faster than this
    const int Crumb = 6;                       // a cut-off part smaller than this turns to dust

    public readonly List<Body> list = new List<Body>();
    readonly Cells grid;
    readonly Dictionary<int, (PhysicsBody body, long hash)> ground = new Dictionary<int, (PhysicsBody, long)>();
    readonly bool[] solid;
    PhysicsBody actor;                         // the player, so that wood cannot go through him
    bool hasActor;

    public Bodies(Cells grid) { this.grid = grid; solid = new bool[grid.W * grid.H]; }

    public void Clear()
    {
        foreach (var b in list) { Lift(b); b.physics.Destroy(); }
        list.Clear();
        foreach (var g in ground.Values) g.body.Destroy();
        ground.Clear();
        if (hasActor) actor.Destroy();
        hasActor = false;
    }

    public Body Drop(Vector2 centre, int w, int h)
    {
        var shape = new Shape(w, h);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++) shape.Add(x, y, (byte)Random.Range(0, 256));
        shape.Weigh();
        return Create(shape, centre, PhysicsRotate.identity, Vector2.zero, 0);
    }

    // wood painted in the grid becomes bodies, one for each connected part
    public void Adopt(ICollection<(int x, int y)> painted)
    {
        int x0 = int.MaxValue, y0 = int.MaxValue, x1 = -1, y1 = -1;
        foreach (var (x, y) in painted)
        {
            if (grid.Get(x, y) != Mat.Wood) continue;
            x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y);
        }
        if (x1 < 0) return;
        var all = new Shape(x1 - x0 + 1, y1 - y0 + 1);
        foreach (var (x, y) in painted)
            if (grid.Get(x, y) == Mat.Wood) all.Add(x - x0, y - y0, grid.Tone(x, y));
        foreach (var (part, px, py) in all.Parts())
        {
            if (part.Count < Crumb)
            {
                for (int y = 0; y < part.H; y++)
                    for (int x = 0; x < part.W; x++) if (part.Has(x, y)) grid.Set(x0 + px + x, y0 + py + y, Mat.Air);
                continue;
            }
            var body = Create(part, new Vector2(x0 + px + part.Mx, y0 + py + part.My), PhysicsRotate.identity, Vector2.zero, 0);
            for (int y = 0; y < part.H; y++)
                for (int x = 0; x < part.W; x++) if (part.Has(x, y)) body.cells.Add((x0 + px + x, y0 + py + y));
        }
    }

    // the eraser takes pixels out of the bodies; what is no longer joined goes its own way
    public void Cut(Vector2 at, float radius)
    {
        for (int i = list.Count - 1; i >= 0; i--)
        {
            var b = list[i];
            var (p, cos, sin) = Pose(b);
            var shape = b.shape;
            bool cut = false;
            for (int v = 0; v < shape.H; v++)
                for (int u = 0; u < shape.W; u++)
                {
                    if (!shape.Has(u, v)) continue;
                    float dx = u + .5f - shape.Mx, dy = v + .5f - shape.My;
                    var w = new Vector2(p.x + cos * dx - sin * dy, p.y + sin * dx + cos * dy);
                    if ((w - at).sqrMagnitude <= (radius + .5f) * (radius + .5f)) { shape.Remove(u, v); cut = true; }
                }
            if (!cut) continue;
            Lift(b);
            list.RemoveAt(i);
            float spin = b.physics.angularVelocity;
            var turn = b.physics.rotation;
            foreach (var (part, px, py) in shape.Parts())
            {
                if (part.Count < Crumb) continue;
                float dx = px + part.Mx - shape.Mx, dy = py + part.My - shape.My;
                var centre = new Vector2(p.x + cos * dx - sin * dy, p.y + sin * dx + cos * dy);
                Create(part, centre, turn, b.physics.GetWorldPointVelocity(centre / Unit), spin);
            }
            b.physics.Destroy();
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

    // the cells whose middle falls inside the drawing where the body now is
    List<(int x, int y, byte tone)> Cover(Body b)
    {
        var (p, cos, sin) = Pose(b);
        var s = b.shape;
        float reach = Mathf.Sqrt(s.W * s.W + s.H * s.H);
        var found = new List<(int, int, byte)>();
        for (int y = Mathf.FloorToInt(p.y - reach); y <= p.y + reach; y++)
            for (int x = Mathf.FloorToInt(p.x - reach); x <= p.x + reach; x++)
            {
                float dx = x + .5f - p.x, dy = y + .5f - p.y;
                int u = Mathf.FloorToInt(cos * dx + sin * dy + s.Mx), v = Mathf.FloorToInt(-sin * dx + cos * dy + s.My);
                if (grid.In(x, y) && s.Has(u, v)) found.Add((x, y, s.tone[v * s.W + u]));
            }
        return found;
    }

    public void Step(Player player)
    {
        if (list.Count > 0) Ground();
        foreach (var b in list) Float(b);
        if (player != null) Meet(player);
        App.Physics.Simulate(1f / 60);
        foreach (var b in list) Write(b);
    }

    void Lift(Body b)
    {
        foreach (var (x, y) in b.cells) if (grid.Get(x, y) == Mat.Wood) grid.Set(x, y, Mat.Air);
        b.cells.Clear();
    }

    void Write(Body b)
    {
        var mine = new HashSet<(int, int)>(b.cells);
        var taken = new List<(int x, int y)>();
        var tones = new List<byte>();
        foreach (var (x, y, tone) in Cover(b))
        {
            var there = grid.Get(x, y);
            if (there == Mat.Rock || there == Mat.Actor) continue;
            if (there == Mat.Wood && !mine.Contains((x, y))) continue;          // another body's
            if (there == Mat.Sand && grid.Bedded(x, y)) continue;              // what it rests on stays
            taken.Add((x, y)); tones.Add(tone);
        }
        if (taken.Count == b.cells.Count)
        {
            bool same = true;
            for (int i = 0; i < taken.Count && same; i++) same = taken[i] == b.cells[i] && grid.Get(taken[i].x, taken[i].y) == Mat.Wood;
            if (same) return;                                                   // unmoved: leave the water around it asleep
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
            grid.Set(x, y, Mat.Wood, tones[i]);
            b.cells.Add((x, y));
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

        b.wet = 0;
        if (columns == 0) b.level = float.NaN;
        else
        {
            float found = sum / columns, weight = weights / columns;
            b.level = float.IsNaN(b.level) ? found : Mathf.Lerp(b.level, found, .15f);
            var (p, cos, sin) = Pose(b);
            var s = b.shape;
            float under = 0;
            var at = Vector2.zero;
            for (int v = 0; v < s.H; v++)
                for (int u = 0; u < s.W; u++)
                {
                    if (!s.Has(u, v)) continue;
                    float dx = u + .5f - s.Mx, dy = v + .5f - s.My;
                    var w = new Vector2(p.x + cos * dx - sin * dy, p.y + sin * dx + cos * dy);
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
    }

    // the player: wood stops against him, he shoves what he walks into and weighs on what he stands on
    void Meet(Player player)
    {
        var target = new Vector2(player.Cx + Player.Wide * .5f, player.Cy + Player.Tall * .5f) / Unit;
        if (!hasActor)
        {
            var def = PhysicsBodyDefinition.defaultDefinition;
            def.type = PhysicsBody.BodyType.Kinematic;
            def.position = target;
            actor = App.Physics.CreateBody(def);
            actor.CreateShape(PolygonGeometry.CreateBox(new Vector2(Player.Wide - 1, Player.Tall - 1) / Unit, 0, false));
            hasActor = true;
        }
        var move = target - actor.position;
        if (move.sqrMagnitude > 1) { actor.position = target; move = Vector2.zero; }       // it was carried there, not walked
        actor.linearVelocity = move * 60;

        if (player.Push != 0)
        {
            var b = Holding(player.PushX, player.PushY);
            if (b != null && b.physics.linearVelocity.x * player.Push < ShoveSpeed)
                b.physics.ApplyForceToCenter(new Vector2(player.Push * Shove, 0), true);
        }
        for (int dx = 0; dx < Player.Wide; dx++)
        {
            var b = Holding(player.Cx + dx, player.Cy - 1);
            if (b == null) continue;
            var press = new Vector2(0, -Player.Weight * Player.Wide * Player.Tall / (Unit * Unit) * Gravity);
            b.physics.ApplyForce(press, new Vector2(player.Cx + dx + .5f, player.Cy) / Unit, true);
            break;
        }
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
        for (int x = 0; x < grid.W; x++)
        {
            bool under = true;
            for (int y = 0; y < grid.H; y++)
            {
                var m = grid.Get(x, y);
                under = m == Mat.Rock || m == Mat.Sand && under;
                solid[y * grid.W + x] = under;
            }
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
