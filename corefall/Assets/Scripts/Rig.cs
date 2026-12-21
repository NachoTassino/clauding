using System;
using System.Collections.Generic;
using UnityEngine;

// A damped spring: overshoots and settles, which is what stops motion looking mechanical.
public struct Spring
{
    public float x, v;
    public float Step(float target, float hz, float damping, float dt)
    {
        float w = hz * Mathf.PI * 2;
        int n = Mathf.Max(1, Mathf.CeilToInt(dt * hz * 30));
        float h = dt / n;
        for (int i = 0; i < n; i++) { v += (w * w * (target - x) - 2 * damping * w * v) * h; x += v * h; }
        return x;
    }
}

// Two bones and a foot, solved every frame so the foot lands where it should.
public class Limb
{
    public Transform upper, lower, end;
    public float l1, l2, offset, lift = 1;
    public Vector3 home, pole, foot;         // root space
    public float ground; public bool planted = true;
}

// Procedural animation: walking, leaning, landing, recoil, flinching and whatever a model adds in `pose`.
public class Rig : MonoBehaviour
{
    public static Func<Vector3, bool> Solid;       // the voxel world, so feet find the ground
    public static Func<Vector3, Vector3> Down = p => Vector3.down;      // which way is down at a point (towards a planetoid's core)

    public float aim, crouch, charge, seed;
    public bool grounded = true;
    public float stride = .9f, lift = .18f, duty = .45f;
    public Action onStep, onLand;
    public Action<float> pose;                     // the model's own motion, run before the legs are solved
    public readonly List<Limb> legs = new List<Limb>();
    public readonly List<(Transform t, float speed)> spin = new List<(Transform, float)>();

    // measured from how the model actually moves
    public float t, phase, speed, move, air, turn;
    public Vector3 local;                          // velocity in the model's own frame
    public Spring lean, roll, land, recoil, flinch;
    public float attack, kick, toss;               // run from 1 down to 0
    public Limb kicker;

    Vector3 last, vel; float lastYaw, flash;
    Renderer[] skins; MaterialPropertyBlock block;

    void Start() { last = transform.position; lastYaw = transform.eulerAngles.y; t = seed; }

    public void Shoot() { recoil.v += 9; }
    public void Flinch() { flinch.v += 8; flash = 1; }
    public void Attack() { attack = 1; }
    public void Kick() { kick = 1; }
    public void Toss() { toss = 1; }

    void LateUpdate()
    {
        float dt = Mathf.Min(Time.deltaTime, 1f / 20);
        if (dt <= 0) return;
        t += dt;
        var v = (transform.position - last) / dt; last = transform.position;
        if (v.sqrMagnitude > 1600) v = Vector3.zero;                          // teleported
        float fall = Vector3.Dot(vel, -transform.up);
        var before = vel;
        vel = Vector3.Lerp(vel, v, 1 - Mathf.Exp(-14 * dt));
        local = transform.InverseTransformDirection(vel);
        speed = Mathf.Min(9, new Vector2(local.x, local.z).magnitude);
        turn = Mathf.Lerp(turn, Mathf.DeltaAngle(lastYaw, transform.eulerAngles.y) / dt, 1 - Mathf.Exp(-8 * dt)); lastYaw = transform.eulerAngles.y;

        if (grounded && air > .6f) { land.v -= Mathf.Clamp(fall, 2, 18) * .16f; onLand?.Invoke(); }
        air = Mathf.MoveTowards(air, grounded ? 0 : 1, dt * 7);
        move = Mathf.MoveTowards(move, Mathf.Clamp01(speed / 1.5f) * (1 - air), dt * 6);
        float step = stride * Mathf.Clamp(speed / 4, .4f, 1);
        if (move > .01f) phase += dt * Mathf.Max(speed * duty / step, .8f);

        var push = transform.InverseTransformDirection(vel - before) / dt;
        lean.Step(Mathf.Clamp(local.z * 2.2f + push.z * .35f, -22, 22), 2.6f, .55f, dt);
        roll.Step(Mathf.Clamp(-local.x * 2.2f - push.x * .3f - turn * .03f, -18, 18), 2.6f, .55f, dt);
        land.Step(0, 2.4f, .45f, dt);
        recoil.Step(0, 4.5f, .55f, dt);
        flinch.Step(0, 4f, .35f, dt);
        attack = Mathf.MoveTowards(attack, 0, dt * 2.6f);
        kick = Mathf.MoveTowards(kick, 0, dt * 2.8f);
        toss = Mathf.MoveTowards(toss, 0, dt * 2.4f);

        foreach (var (s, rate) in spin) s.Rotate(0, rate * dt, 0, Space.Self);
        pose?.Invoke(dt);
        Walk(dt, step);
        Glow(dt);
    }

    void Walk(float dt, float step)
    {
        var dir = speed > .1f ? new Vector3(local.x, 0, local.z).normalized : Vector3.forward;
        foreach (var l in legs)
        {
            float p = Mathf.Repeat(phase + l.offset, 1), along, up = 0, swing = 0;
            bool down = p < duty;
            if (down) along = Mathf.Lerp(.5f, -.5f, p / duty);
            else { swing = (p - duty) / (1 - duty); along = Mathf.SmoothStep(-.5f, .5f, swing); up = Mathf.Sin(Mathf.PI * swing) * lift * l.lift; }
            if (down && !l.planted && move > .6f) onStep?.Invoke();
            l.planted = down;

            var target = l.home + (dir * (along * step) + Vector3.up * up) * move;

            // rest on whatever the ground is doing under this foot
            float found = 0;
            if (Solid != null && grounded)
            {
                var w = transform.TransformPoint(new Vector3(target.x, 0, target.z));
                for (float h = .42f; h >= -.42f; h -= .12f)
                    if (Solid(w + transform.up * (h - .02f))) { found = Mathf.Clamp(h + .08f, -.35f, .35f); break; }
            }
            l.ground = Mathf.Lerp(l.ground, found, 1 - Mathf.Exp(-16 * dt));
            target.y += l.ground * (1 - air);

            // tucked and trailing while airborne
            float reach = l.l1 + l.l2;
            var tuck = l.home + new Vector3(0, reach * (.16f + l.offset * .28f), (l.offset - .3f) * reach * .35f - Mathf.Clamp(local.z, -8, 8) * reach * .025f);
            tuck.y += Mathf.Sin(t * 5 + l.offset * 6) * reach * .03f;
            target = Vector3.Lerp(target, tuck, air);
            if (l == kicker && kick > 0)
                target = Vector3.Lerp(target, l.home + new Vector3(-.06f, reach * .62f, reach * .85f), Mathf.Sin(Mathf.PI * Mathf.Sqrt(1 - kick)));

            l.foot = l.foot == default ? target : Vector3.Lerp(l.foot, target, 1 - Mathf.Exp(-32 * dt));
            IK(l.upper, l.lower, l.l1, l.l2, transform.TransformPoint(l.foot), transform.TransformDirection(l.pole));
            if (l.end) l.end.rotation = transform.rotation * Quaternion.Euler(down ? Mathf.Lerp(-10, 14, p / duty) * move : Mathf.Lerp(22, -18, swing) * move + air * 22, 0, 0);
        }
    }

    // bend two bones (each hanging down its own -y) so the tip reaches the target, elbow toward the pole
    public static void IK(Transform a, Transform b, float l1, float l2, Vector3 target, Vector3 pole)
    {
        var h = a.position; var d = target - h;
        float dist = Mathf.Clamp(d.magnitude, Mathf.Abs(l1 - l2) + .01f, (l1 + l2) * .999f);
        var dir = d.sqrMagnitude > 1e-6f ? d.normalized : Vector3.down;
        var side = Vector3.ProjectOnPlane(pole, dir).normalized;
        float cos = Mathf.Clamp((l1 * l1 + dist * dist - l2 * l2) / (2 * l1 * dist), -1, 1);
        var knee = h + dir * (l1 * cos) + side * (l1 * Mathf.Sqrt(1 - cos * cos));
        var normal = Vector3.Cross(dir, side);
        a.rotation = Along(knee - h, Vector3.Cross(normal, knee - h));
        var rest = h + dir * dist - knee;
        b.rotation = Along(rest, Vector3.Cross(normal, rest));
    }

    public static Quaternion Along(Vector3 down, Vector3 face) => Quaternion.LookRotation(down, face) * Quaternion.Euler(-90, 0, 0);

    // hit flash
    void Glow(float dt)
    {
        if (flash <= 0) return;
        flash = Mathf.Max(0, flash - dt * 6);
        if (skins == null) { skins = GetComponentsInChildren<SkinnedMeshRenderer>(); block = new MaterialPropertyBlock(); }
        block.SetFloat("_Flash", flash);
        foreach (var r in skins) r.SetPropertyBlock(block);
    }
}

// What is left of a creature: it goes limp, falls, topples and sinks away.
public class Corpse : MonoBehaviour
{
    public Vector3 vel;
    Transform[] bones; Quaternion[] from, to;
    Quaternion start, fallen; float age, rest = -1; Vector3 size;

    void Start()
    {
        var skin = GetComponentInChildren<SkinnedMeshRenderer>();
        bones = skin ? skin.bones : new Transform[0];
        from = new Quaternion[bones.Length]; to = new Quaternion[bones.Length];
        for (int i = 0; i < bones.Length; i++)
        {
            from[i] = bones[i].localRotation;
            to[i] = from[i] * Quaternion.Euler(UnityEngine.Random.Range(-38f, 38), UnityEngine.Random.Range(-20f, 20), UnityEngine.Random.Range(-38f, 38));
        }
        start = transform.rotation;
        var axis = UnityEngine.Random.value < .5f ? Vector3.forward : Vector3.back;      // topple within the side view
        fallen = Quaternion.AngleAxis(UnityEngine.Random.Range(65f, 95), axis) * start;
        size = transform.localScale;
    }

    void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, 1f / 20);
        age += dt;
        var down = Rig.Down(transform.position);
        vel += down * 22 * dt;
        var next = transform.position + vel * dt;
        if (Rig.Solid != null && Rig.Solid(next - down * .12f))
        {
            if (rest < 0) rest = age;
            float into = Vector3.Dot(vel, down);                     // bounces a little off the ground, slides to a stop along it
            vel = (vel - down * into) * .5f - down * Mathf.Max(0, into * .18f);
        }
        else transform.position = next;
        float limp = 1 - Mathf.Exp(-age * 7);
        for (int i = 1; i < bones.Length; i++) if (bones[i]) bones[i].localRotation = Quaternion.Slerp(from[i], to[i], limp);
        float topple = Mathf.Clamp01(age * 2.2f);
        transform.rotation = Quaternion.Slerp(start, fallen, topple * topple);
        if (age > 2.6f) { transform.localScale = size * Mathf.Clamp01((3.2f - age) / .6f); transform.position += Rig.Down(transform.position) * dt * .5f; }
        if (age > 3.2f) Destroy(gameObject);
    }
}
