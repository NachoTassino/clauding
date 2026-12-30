using System.Collections.Generic;
using Box2D.NET;
using Engine;
using static Box2D.NET.B2Bodies;
using static Box2D.NET.B2Geometries;
using static Box2D.NET.B2Hulls;
using static Box2D.NET.B2Joints;
using static Box2D.NET.B2RevoluteJoints;
using static Box2D.NET.B2Shapes;
using static Box2D.NET.B2Types;
using static Box2D.NET.B2Worlds;

// Box2D, by the names the game uses. Turning speeds are in degrees a second on this side
namespace Engine
{
    static class Of
    {
        public static B2Vec2 B(this Vector2 v) => new B2Vec2(v.x, v.y);
        public static Vector2 U(this B2Vec2 v) => new Vector2(v.X, v.Y);
    }

    public struct PhysicsRotate { internal B2Rot r; public float cos => r.c; public float sin => r.s; public float degrees => Mathf.Atan2(r.s, r.c) * Mathf.Rad2Deg; public static PhysicsRotate identity => new PhysicsRotate { r = new B2Rot(1, 0) }; public static PhysicsRotate FromRadians(float a) => new PhysicsRotate { r = new B2Rot(Mathf.Cos(a), Mathf.Sin(a)) }; }
    public struct PhysicsTransform { public Vector2 position; public PhysicsTransform(Vector2 at) => position = at; }
    public struct PolygonGeometry { internal B2Polygon p; public static PolygonGeometry CreateBox(Vector2 size, float radius, PhysicsTransform at, bool _) => new PolygonGeometry { p = b2MakeOffsetRoundedBox(size.x / 2, size.y / 2, at.position.B(), PhysicsRotate.identity.r, radius) };
        // a convex one, of up to eight corners; false when it is too thin to be one
        public static bool Create(System.ReadOnlySpan<Vector2> corners, out PolygonGeometry made) { made = default; var l = new B2Vec2[corners.Length]; for (int i = 0; i < l.Length; i++) l[i] = corners[i].B(); var hull = b2ComputeHull(l, l.Length); if (hull.count == 0) return false; made.p = b2MakePolygon(ref hull, 0); return true; } }
    public struct PhysicsShapeDefinition { public float density, drag; public bool hitEvents, soft;      // soft: of what lies dead, that strikes the terrain and the objects but not its like
        public static PhysicsShapeDefinition defaultDefinition => new PhysicsShapeDefinition { density = 1 }; }
    public struct PhysicsBodyDefinition
    {
        public PhysicsBody.BodyType type; public Vector2 position, linearVelocity; public PhysicsRotate rotation; public float angularVelocity; public bool fastCollisionsAllowed;
        public static PhysicsBodyDefinition defaultDefinition => new PhysicsBodyDefinition { type = PhysicsBody.BodyType.Static, rotation = PhysicsRotate.identity };
    }

    public struct PhysicsShape { internal B2ShapeId id; public bool isValid => b2Shape_IsValid(id); public bool soft => b2Shape_GetFilter(id).categoryBits == 2; public PhysicsBody body => new PhysicsBody { id = b2Shape_GetBody(id) }; }

    // one held to another by a pin, about which it turns so far and no farther
    public struct PhysicsJoint { internal B2JointId id; public bool isValid => id.index1 != 0 && b2Joint_IsValid(id); public void Destroy() { if (isValid) b2DestroyJoint(id, true); id = default; } }

    public struct PhysicsBody
    {
        public enum BodyType { Static, Kinematic, Dynamic }
        internal B2BodyId id;
        public bool isValid => b2Body_IsValid(id);
        public Vector2 position { get => b2Body_GetPosition(id).U() - PhysicsWorld.Origin; set => b2Body_SetTransform(id, (value + PhysicsWorld.Origin).B(), b2Body_GetRotation(id)); }
        public PhysicsRotate rotation { get => new PhysicsRotate { r = b2Body_GetRotation(id) }; set => b2Body_SetTransform(id, b2Body_GetPosition(id), value.r); }
        public Vector2 linearVelocity { get => b2Body_GetLinearVelocity(id).U(); set => b2Body_SetLinearVelocity(id, value.B()); }
        public float angularVelocity { get => b2Body_GetAngularVelocity(id) * Mathf.Rad2Deg; set => b2Body_SetAngularVelocity(id, value * Mathf.Deg2Rad); }
        public float linearDamping { set => b2Body_SetLinearDamping(id, value); }
        public float angularDamping { set => b2Body_SetAngularDamping(id, value); }
        public bool still { set => b2Body_SetType(id, value ? B2BodyType.b2_staticBody : B2BodyType.b2_dynamicBody); }
        // out of the world, and back into it as it was
        public bool held { set { if (value) b2Body_Disable(id); else { var m = b2Body_GetMassData(id); b2Body_Enable(id); b2Body_SetMassData(id, m); } } }
        // what it weighs, about the middle of it, and how hard it is to turn: told, and not by what its shapes come to
        public void Weigh(float mass, float inertia) => b2Body_SetMassData(id, new B2MassData { mass = mass, center = new B2Vec2(0, 0), rotationalInertia = inertia });
        public float mass => b2Body_GetMass(id);
        internal Vector2 Middle => b2Body_GetLocalCenterOfMass(id).U();      // from where its place is
        public float inertia => b2Body_GetRotationalInertia(id);
        public bool awake { get => b2Body_IsAwake(id); set => b2Body_SetAwake(id, value); }
        public Vector2 GetLocalPoint(Vector2 p) => b2Body_GetLocalPoint(id, (p + PhysicsWorld.Origin).B()).U();
        public Vector2 GetWorldPoint(Vector2 p) => b2Body_GetWorldPoint(id, p.B()).U() - PhysicsWorld.Origin;
        public Vector2 GetWorldPointVelocity(Vector2 p) => b2Body_GetWorldPointVelocity(id, (p + PhysicsWorld.Origin).B()).U();
        public void ApplyForce(Vector2 f, Vector2 at, bool wake) => b2Body_ApplyForce(id, f.B(), (at + PhysicsWorld.Origin).B(), wake);
        public void ApplyForceToCenter(Vector2 f, bool wake) => b2Body_ApplyForceToCenter(id, f.B(), wake);
        public void ApplyTorque(float t, bool wake) => b2Body_ApplyTorque(id, t, wake);
        public PhysicsShape CreateShape(PolygonGeometry g) => CreateShape(g, PhysicsShapeDefinition.defaultDefinition);
        // a disc. `drag` is how much it resists rolling: the slope, as a tangent, on which it just does not roll
        public PhysicsShape CreateBall(Vector2 centre, float radius, PhysicsShapeDefinition d) { var def = b2DefaultShapeDef(); def.density = d.density; def.enableHitEvents = d.hitEvents; def.material.rollingResistance = d.drag; if (d.soft) { def.filter.categoryBits = 2; def.filter.maskBits = 1; def.material.friction = .7f; }  var disc = new B2Circle(centre.B(), radius); return new PhysicsShape { id = b2CreateCircleShape(id, ref def, ref disc) }; }
        public PhysicsShape CreateShape(PolygonGeometry g, PhysicsShapeDefinition d) { var def = b2DefaultShapeDef(); def.density = d.density; def.enableHitEvents = def.enablePreSolveEvents = d.hitEvents; if (d.soft) { def.filter.categoryBits = 2; def.filter.maskBits = 1; def.material.friction = .7f; } return new PhysicsShape { id = b2CreatePolygonShape(id, ref def, ref g.p) }; }
        // the corners of each of its shapes, where they now are; of a disc, its middle and its radius
        public IEnumerable<(Vector2[] points, float radius)> Outlines()
        {
            int n = b2Body_GetShapeCount(id); var all = new B2ShapeId[n]; b2Body_GetShapes(id, all, n); var at = position; var r = b2Body_GetRotation(id); Vector2 Of(B2Vec2 v) => new Vector2(at.x + r.c * v.X - r.s * v.Y, at.y + r.s * v.X + r.c * v.Y);
            foreach (var s in all) { if (b2Shape_GetType(s) == B2ShapeType.b2_circleShape) { var c = b2Shape_GetCircle(s); yield return (new[] { Of(c.center) }, c.radius); } else if (b2Shape_GetType(s) == B2ShapeType.b2_polygonShape) { var p = b2Shape_GetPolygon(s); var l = new Vector2[p.count]; for (int i = 0; i < l.Length; i++) l[i] = Of(p.vertices[i]); yield return (l, 0); } }
        }
        public void Destroy() { if (isValid) b2DestroyBody(id); }
        static long Key(B2BodyId i) => (long)i.index1 << 32 | (long)i.world0 << 16 | i.generation;
        public static bool operator ==(PhysicsBody a, PhysicsBody b) => Key(a.id) == Key(b.id); public static bool operator !=(PhysicsBody a, PhysicsBody b) => !(a == b);
        public override bool Equals(object o) => o is PhysicsBody b && this == b; public override int GetHashCode() => Key(id).GetHashCode();
    }

    public sealed class PhysicsWorld
    {
        // where nothing is, for the game, in the places Box2D has: these are of the world, and stay as they are when the window on it goes along (see Level)
        public static Vector2 Origin;
        public enum SimulationType { Script }
        public struct Hit { public PhysicsShape shapeA, shapeB; public Vector2 point; public float approachSpeed; }
        static PhysicsWorld one; public static PhysicsWorld defaultWorld => one ??= new PhysicsWorld();
        readonly B2WorldId id;
        // (contacts that push back softer than Box2D has them, 10: with what weighs thirty times more on top, a light thing threw it back up like a trampoline)
        PhysicsWorld() { var def = b2DefaultWorldDef(); def.contactDampingRatio = 3; id = b2CreateWorld(ref def); b2World_SetPreSolveCallback(id, (a, b, point, normal, _) => Face(a, b, normal) > .025f, null); }
        // How much of the two faces that touch lies one before the other, in metres. A thing sinks a hair into the floor it slides on, and where one block of
        // floor joins the next that hair was a step to trip on: faces that meet by less than a quarter of a cell are none, what lies above and below holds
        static float Face(B2ShapeId a, B2ShapeId b, B2Vec2 normal)
        {
            if (b2Shape_GetType(a) != B2ShapeType.b2_polygonShape || b2Shape_GetType(b) != B2ShapeType.b2_polygonShape) return 1;
            var (low, high) = Along(a, normal); var (from, to) = Along(b, normal); return Mathf.Min(high, to) - Mathf.Max(low, from);
        }
        static (float, float) Along(B2ShapeId s, B2Vec2 normal)
        {
            var p = b2Shape_GetPolygon(s); var body = b2Shape_GetBody(s); var at = b2Body_GetPosition(body); var turn = b2Body_GetRotation(body); float low = float.MaxValue, high = float.MinValue;
            for (int i = 0; i < p.count; i++) { var v = p.vertices[i]; float k = (at.Y + turn.s * v.X + turn.c * v.Y) * normal.X - (at.X + turn.c * v.X - turn.s * v.Y) * normal.Y; low = Mathf.Min(low, k); high = Mathf.Max(high, k); }
            return (low, high);
        }
        public SimulationType simulationType { set { } }
        public Vector2 gravity { set => b2World_SetGravity(id, value.B()); }
        public float contactHitEventThreshold { set => b2World_SetHitEventThreshold(id, value); }
        public PhysicsBody CreateBody(PhysicsBodyDefinition d)
        {
            var def = b2DefaultBodyDef(); def.type = d.type == PhysicsBody.BodyType.Static ? B2BodyType.b2_staticBody : d.type == PhysicsBody.BodyType.Dynamic ? B2BodyType.b2_dynamicBody : B2BodyType.b2_kinematicBody;
            def.position = (d.position + Origin).B(); def.rotation = d.rotation.r; def.linearVelocity = d.linearVelocity.B(); def.angularVelocity = d.angularVelocity * Mathf.Deg2Rad; def.isBullet = d.fastCollisionsAllowed;
            return new PhysicsBody { id = b2CreateBody(id, ref def) };
        }
        // `on` and `at`: where the pin is, from the middle of each; how far the second turns from how the first is, in degrees; and how stiff it is
        public PhysicsJoint Join(PhysicsBody a, PhysicsBody b, Vector2 on, Vector2 at, float lo, float hi, float stiff)
        {
            var def = b2DefaultRevoluteJointDef(); def.@base.bodyIdA = a.id; def.@base.bodyIdB = b.id; def.@base.localFrameA = new B2Transform(on.B(), PhysicsRotate.identity.r); def.@base.localFrameB = new B2Transform(at.B(), PhysicsRotate.identity.r); def.enableLimit = true; def.lowerAngle = lo * Mathf.Deg2Rad; def.upperAngle = hi * Mathf.Deg2Rad; def.enableMotor = true; def.maxMotorTorque = stiff; return new PhysicsJoint { id = b2CreateRevoluteJoint(id, ref def) };
        }
        public void Simulate(float dt) => b2World_Step(id, dt, 4);
        public IEnumerable<Hit> contactHitEvents
        {
            get { var e = b2World_GetContactEvents(id); for (int i = 0; i < e.hitCount; i++) { var h = e.hitEvents[i]; yield return new Hit { shapeA = new PhysicsShape { id = h.shapeIdA }, shapeB = new PhysicsShape { id = h.shapeIdB }, point = h.point.U() - Origin, approachSpeed = h.approachSpeed }; } }
        }
    }
}
