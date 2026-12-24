using System.Collections.Generic;
using Box2D.NET;
using Engine;
using static Box2D.NET.B2Bodies;
using static Box2D.NET.B2Geometries;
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
    public struct PolygonGeometry { internal B2Polygon p; public static PolygonGeometry CreateBox(Vector2 size, float radius, PhysicsTransform at, bool _) => new PolygonGeometry { p = b2MakeOffsetRoundedBox(size.x / 2, size.y / 2, at.position.B(), PhysicsRotate.identity.r, radius) }; }
    public struct PhysicsShapeDefinition { public float density; public bool hitEvents; public static PhysicsShapeDefinition defaultDefinition => new PhysicsShapeDefinition { density = 1 }; }
    public struct PhysicsBodyDefinition
    {
        public PhysicsBody.BodyType type; public Vector2 position, linearVelocity; public PhysicsRotate rotation; public float angularVelocity; public bool fastCollisionsAllowed;
        public static PhysicsBodyDefinition defaultDefinition => new PhysicsBodyDefinition { type = PhysicsBody.BodyType.Static, rotation = PhysicsRotate.identity };
    }

    public struct PhysicsShape { internal B2ShapeId id; public bool isValid => b2Shape_IsValid(id); public PhysicsBody body => new PhysicsBody { id = b2Shape_GetBody(id) }; }

    public struct PhysicsBody
    {
        public enum BodyType { Static, Kinematic, Dynamic }
        internal B2BodyId id;
        public bool isValid => b2Body_IsValid(id);
        public Vector2 position { get => b2Body_GetPosition(id).U(); set => b2Body_SetTransform(id, value.B(), b2Body_GetRotation(id)); }
        public PhysicsRotate rotation { get => new PhysicsRotate { r = b2Body_GetRotation(id) }; set => b2Body_SetTransform(id, b2Body_GetPosition(id), value.r); }
        public Vector2 linearVelocity { get => b2Body_GetLinearVelocity(id).U(); set => b2Body_SetLinearVelocity(id, value.B()); }
        public float angularVelocity { get => b2Body_GetAngularVelocity(id) * Mathf.Rad2Deg; set => b2Body_SetAngularVelocity(id, value * Mathf.Deg2Rad); }
        public float linearDamping { set => b2Body_SetLinearDamping(id, value); }
        public float angularDamping { set => b2Body_SetAngularDamping(id, value); }
        public float mass => b2Body_GetMass(id);
        public float inertia => b2Body_GetRotationalInertia(id);
        public bool awake { get => b2Body_IsAwake(id); set => b2Body_SetAwake(id, value); }
        public Vector2 GetLocalPoint(Vector2 p) => b2Body_GetLocalPoint(id, p.B()).U();
        public Vector2 GetWorldPoint(Vector2 p) => b2Body_GetWorldPoint(id, p.B()).U();
        public Vector2 GetWorldPointVelocity(Vector2 p) => b2Body_GetWorldPointVelocity(id, p.B()).U();
        public void ApplyForce(Vector2 f, Vector2 at, bool wake) => b2Body_ApplyForce(id, f.B(), at.B(), wake);
        public void ApplyForceToCenter(Vector2 f, bool wake) => b2Body_ApplyForceToCenter(id, f.B(), wake);
        public void ApplyTorque(float t, bool wake) => b2Body_ApplyTorque(id, t, wake);
        public PhysicsShape CreateShape(PolygonGeometry g) => CreateShape(g, PhysicsShapeDefinition.defaultDefinition);
        public PhysicsShape CreateShape(PolygonGeometry g, PhysicsShapeDefinition d) { var def = b2DefaultShapeDef(); def.density = d.density; def.enableHitEvents = d.hitEvents; return new PhysicsShape { id = b2CreatePolygonShape(id, ref def, ref g.p) }; }
        public void Destroy() { if (isValid) b2DestroyBody(id); }
        static long Key(B2BodyId i) => (long)i.index1 << 32 | (long)i.world0 << 16 | i.generation;
        public static bool operator ==(PhysicsBody a, PhysicsBody b) => Key(a.id) == Key(b.id); public static bool operator !=(PhysicsBody a, PhysicsBody b) => !(a == b);
        public override bool Equals(object o) => o is PhysicsBody b && this == b; public override int GetHashCode() => Key(id).GetHashCode();
    }

    public sealed class PhysicsWorld
    {
        public enum SimulationType { Script }
        public struct Hit { public PhysicsShape shapeA, shapeB; public Vector2 point; public float approachSpeed; }
        static PhysicsWorld one; public static PhysicsWorld defaultWorld => one ??= new PhysicsWorld();
        readonly B2WorldId id;
        PhysicsWorld() { var def = b2DefaultWorldDef(); id = b2CreateWorld(ref def); }
        public SimulationType simulationType { set { } }
        public Vector2 gravity { set => b2World_SetGravity(id, value.B()); }
        public float contactHitEventThreshold { set => b2World_SetHitEventThreshold(id, value); }
        public PhysicsBody CreateBody(PhysicsBodyDefinition d)
        {
            var def = b2DefaultBodyDef(); def.type = d.type == PhysicsBody.BodyType.Static ? B2BodyType.b2_staticBody : d.type == PhysicsBody.BodyType.Dynamic ? B2BodyType.b2_dynamicBody : B2BodyType.b2_kinematicBody;
            def.position = d.position.B(); def.rotation = d.rotation.r; def.linearVelocity = d.linearVelocity.B(); def.angularVelocity = d.angularVelocity * Mathf.Deg2Rad; def.isBullet = d.fastCollisionsAllowed;
            return new PhysicsBody { id = b2CreateBody(id, ref def) };
        }
        public void Simulate(float dt) => b2World_Step(id, dt, 4);
        public IEnumerable<Hit> contactHitEvents
        {
            get { var e = b2World_GetContactEvents(id); for (int i = 0; i < e.hitCount; i++) { var h = e.hitEvents[i]; yield return new Hit { shapeA = new PhysicsShape { id = h.shapeIdA }, shapeB = new PhysicsShape { id = h.shapeIdB }, point = h.point.U(), approachSpeed = h.approachSpeed }; } }
        }
    }
}
