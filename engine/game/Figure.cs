using System;
using System.Collections.Generic;
using Engine;

// The player's model: the astronaut of the frozen game. A 3D figure built in code, moved by how the player
// moves, and drawn small, one pixel per cell. It is only how he looks: what he collides with is his box, in Player.
public class Figure
{
    public const int Layer = 8;
    public const int W = 64, H = 56, Below = 12;       // the picture, in cells, and how many of its rows are under his feet
    const float Metre = 15;                             // cells: he is 1.85 m, antenna and all
    public readonly RenderTexture picture;
    public readonly Material outline;
    readonly Camera eye;
    readonly Transform root;

    // ---- how he moves: worked out from his speed, and eased by springs, which is what stops it looking mechanical
    struct Spring
    {
        public float x, v;
        public void Step(float target, float hz, float damping, float dt)
        {
            float w = hz * Mathf.PI * 2; int n = Mathf.Max(1, Mathf.CeilToInt(dt * hz * 30)); float h = dt / n;
            for (int i = 0; i < n; i++) { v += (w * w * (target - x) - 2 * damping * w * v) * h; x += v * h; }
        }
    }
    class Leg { public Transform thigh, shin, foot; public Vector3 home, at; public float offset, ground, away; }
    const float Thigh = .39f, Shin = .4f, Arm = .27f, Stride = 1.15f, Lift = .26f, Duty = .45f;
    readonly List<Leg> legs = new List<Leg>();
    public float Facing => facing;
    float time, phase, move, air, swim, fall, facing = 1, yaw = 120, forward, hurt;
    public Vector2? aim;                                // which way he looks and points what he holds; null: nothing
    public bool gunned, stoned;                         // what that is: a gun, or a rock
    public int falls, rising;                           // thrown to the ground, and which way his head fell (0: on his feet); steps until he stands again
    public bool shoved;                                 // something has pushed him, and his legs do not hold him yet
    public float Lying => lie;                          // 0 on his feet, 1 flat on the ground
    public void Upright() { lie = drop = stagger = 0; falls = 0; }
    Transform gun, stone;
    Spring lean, land, flinch, sway;
    Transform hips, spine, chest, neck, head, shoulderL, elbowL, handL, shoulderR, elbowR, handR;
    Transform[] antenna;
    static readonly Vector3 Hips = new Vector3(0, .92f);

    public Figure()
    {
        root = Build();
        picture = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        outline = new Material(Resources.Load<Shader>("Outline"));
        eye = new GameObject("eye").AddComponent<Camera>();
        eye.enabled = false; eye.orthographic = true; eye.orthographicSize = H / Metre / 2; eye.aspect = W / (float)H; eye.cullingMask = 1 << Layer;
        eye.clearFlags = CameraClearFlags.SolidColor; eye.backgroundColor = Color.clear; eye.allowHDR = false; eye.allowMSAA = false;
        eye.targetTexture = picture; eye.transform.position = new Vector3(0, (H / 2f - Below) / Metre, -5); eye.nearClipPlane = .1f; eye.farClipPlane = 10;
    }

    // `speed` in cells a second; `submerged`, the share of him in liquid; `solid`, whether there is ground at a cell counted from his feet
    public void Pose(float dt, Vector2 speed, bool grounded, float submerged, float pain, Func<int, int, bool> solid)
    {
        if (dt > 0)
        {
            time += dt;
            speed /= Metre;
            bool lies = falls != 0;
            if (lies) { way = falls; speed.y = 0; grounded = true; submerged = 0; }
            // (on the ground, he lies face down to crawl; and on his back to aim past his feet)
            if (aim != null) { if (Mathf.Abs(aim.Value.x) > .05f) facing = Mathf.Sign(aim.Value.x); }
            else if (lies) { if (Mathf.Abs(speed.x) > .1f) facing = way; }
            else if (Mathf.Abs(speed.x) > .8f && stagger == 0 && !shoved) facing = Mathf.Sign(speed.x);
            yaw = Mathf.Lerp(yaw, facing * Mathf.Lerp(120, 105, lie), 1 - Mathf.Exp(-14 * dt));
            Fall(dt, lies, speed.x);
            float was = forward;
            forward = Mathf.Lerp(forward, speed.x * facing, 1 - Mathf.Exp(-14 * dt));
            bool afloat = submerged > .5f && !grounded;
            if (grounded && air > .6f && !afloat) land.v -= Mathf.Clamp(fall, 2, 18) * .16f;
            fall = -speed.y;
            air = Mathf.MoveTowards(air, grounded ? 0 : 1, dt * 7);
            swim = Mathf.MoveTowards(swim, afloat ? 1 : 0, dt * 4);
            float pace = Mathf.Abs(forward);
            move = Mathf.MoveTowards(move, Mathf.Clamp01(pace / 1.5f) * (1 - air) * (lies ? 0 : 1 - stagger), dt * 6);
            if (move > .01f) phase += dt * Mathf.Clamp(pace * Duty / Stride, .8f, 2.8f);            // a real stride at this speed would be a blur
            lean.Step(Mathf.Clamp(forward * 1.7f + (forward - was) / dt * .2f, -20, 20), 2.6f, .55f, dt);
            land.Step(0, 2.4f, .45f, dt);
            if (pain > hurt + .3f) flinch.v += 8;
            hurt = pain;
            flinch.Step(0, 4, .35f, dt);
        }
        root.rotation = Quaternion.Euler(0, yaw, 0); root.position = default;
        if (lie > 0 || stagger > 0) Survey(solid);
        Body(dt);
        Walk(dt, solid);
        eye.Render();
    }

    // ---- pushed, thrown to the ground, and up again. All of it hangs from `lie`: his hips come down where he stood, his head goes one way and his feet the other
    const float Half = 14;                              // cells from his hips to either end of him
    const int Edge = 24;
    readonly float[] ground = new float[2 * Edge + 1];  // how high it is under him, in cells from his feet, column by column from Edge to the left
    int roomL, roomR; bool held;                        // cells until a wall, and whether there is ground under him at all
    float lie, drop, pace, rises, stagger, crawl, tilt, aside, bend = 1, rest, way = 1;
    bool wasRising;

    static float Ease(float from, float to, float x) => Mathf.SmoothStep(0, 1, (x - from) / (to - from));

    void Fall(float dt, bool lies, float along)
    {
        bool up = !lies || rising > 0;
        if (!up) { drop += dt * 16; lie = Mathf.Min(1, lie + drop * dt); if (lie == 1) drop = 0; }
        else
        {
            if (rising > 0 && !wasRising) pace = lie * 60 / rising; else if (!lies) pace = Mathf.Max(pace, 4);
            drop = 0; lie = Mathf.MoveTowards(lie, 0, dt * pace); if (lie == 0) pace = 0;
        }
        wasRising = rising > 0;
        rises = Mathf.MoveTowards(rises, up ? 1 : 0, dt * 8);
        crawl = Mathf.MoveTowards(crawl, lies && !up && Mathf.Abs(along) > .1f ? 1 : 0, dt * 5);
        if (crawl > 0) phase += dt * Mathf.Clamp(Mathf.Abs(along) * 1.6f, .5f, 2);
        stagger = Mathf.MoveTowards(stagger, shoved && !lies ? 1 : 0, dt * (shoved ? 12 : 4));
        sway.Step(shoved && !lies ? Mathf.Clamp(along * 7, -24, 24) : 0, 2.8f, .7f, dt);
    }

    // the ground under him, from his middle to each side, until a wall; how it leans, and where there is room for the length of him
    void Survey(Func<int, int, bool> solid)
    {
        int h = 9; while (h > -Half && !(solid(0, h - 1) && !solid(0, h))) h--;
        ground[Edge] = h; roomL = roomR = Edge;
        for (int side = -1; side <= 1; side += 2)
        {
            int y = h;
            for (int k = 1; k <= Edge; k++)
            {
                int x = k * side, was = y;
                if (k < (side < 0 ? roomL : roomR))
                {
                    if (solid(x, y)) { while (y <= was + 9 && solid(x, y)) y++; if (y > was + 9) { y = was; if (side < 0) roomL = k; else roomR = k; } }
                    else while (y > -Half && !solid(x, y - 1)) y--;
                }
                ground[Edge + x] = y;
            }
        }
        held = false; for (int x = -Core.Player.Wide / 2; x < Core.Player.Wide / 2; x++) held |= ground[Edge + x] >= 0;
    }
    float Ground(float x) => ground[Mathf.Clamp(Mathf.FloorToInt(x * Metre), -Edge, Edge) + Edge] / Metre;

    // he rests as a plank would: on the two highest places at either side of his middle
    float Slope(int middle)
    {
        float best = float.MinValue, slope = 0;
        for (int i = -(int)Half; i <= 0; i++)
            for (int j = 1; j <= Half; j++)
            {
                float a = ground[Mathf.Clamp(middle + i, -Edge, Edge) + Edge], b = ground[Mathf.Clamp(middle + j, -Edge, Edge) + Edge], s = (b - a) / (j - i), over = a - s * i;
                if (over > best) (best, slope) = (over, s);
            }
        return Mathf.Clamp(Mathf.Atan2(slope, 1) * Mathf.Rad2Deg, -40, 40);
    }

    // what of him touches the ground: balls about these points
    (Transform bone, Vector3 at, float r)[] touches;
    float Prone => Mathf.Clamp01(.5f + .6f * Mathf.Sin(yaw * Mathf.Deg2Rad) * way);      // 1 face down, 0 on his back
    float Hipped => Mathf.Lerp(Mathf.Cos(lie * Mathf.PI / 2), Mathf.Lerp(Ease(.4f, 1, 1 - lie), Ease(.12f, .95f, 1 - lie), Prone), rises);      // how high his hips are, falling or getting up
    float Pitched => Mathf.Lerp(lie, 1 - Mathf.Lerp(Ease(0, .55f, 1 - lie), Ease(.4f, 1, 1 - lie), Prone), rises);                            // how far over his back is
    float Spread => Mathf.Lerp(1 - .12f * Mathf.Sin(lie * Mathf.PI), Mathf.Lerp(Mathf.Max(1 - Ease(.15f, .6f, 1 - lie), .45f * (1 - Hipped)), 1 - Ease(.05f, .55f, 1 - lie), Prone), rises);      // how straight his legs are, away from his head

    // puts the whole of him where he lies, once his back is bent as it will be
    void Rest(float dt)
    {
        float soon = 1 - Mathf.Exp(-16 * dt), lack = Mathf.Max(0, 2 * Half - roomL - roomR);
        float to = lack > 0 ? (roomR - roomL) * .5f : roomL < Half ? Half - roomL : roomR < Half ? roomR - Half : 0;
        // where there is no room for the length of him he sits against the wall
        float ahead = way > 0 ? roomR - to : roomL + to, most = ahead >= Half ? 1 : MathF.Asin(Mathf.Clamp01((ahead - 4.5f) / 8.8f)) / (Mathf.PI / 2);
        if (lie < .1f) { aside = to; bend = most; tilt = held && lack == 0 ? Slope(Mathf.RoundToInt(to)) : 0; }
        aside = Mathf.Lerp(aside, to, soon); bend = Mathf.Lerp(bend, most, soon);
        tilt = Mathf.Lerp(tilt, held && lack == 0 ? Slope(Mathf.RoundToInt(aside)) : 0, soon);

        float over = Mathf.Min(Pitched, bend);
        root.rotation = Rot(0, 0, -way * 90 * over + tilt * lie - sway.x * (1 - lie)) * Rot(0, yaw);
        var middle = V(aside / Metre * Mathf.Sin(Pitched * Mathf.PI / 2) + Mathf.Sin(sway.x * Mathf.Deg2Rad) * .35f * (1 - lie), Hips.y * Hipped - .06f * stagger * (1 - lie) + (held ? -6 / Metre * lie : 0));
        root.position = middle - root.rotation * Hips;
        if (lie == 0) return;
        touches ??= new[] { (hips, V(0, 0), .18f), (chest, V(0, .03f), .19f), (chest, V(0, .16f), .2f), (chest, V(0, .2f, -.34f), .12f), (chest, V(0, -.12f, -.3f), .13f), (head, V(0, .085f), .22f), (shoulderL, V(0, 0), .13f), (shoulderR, V(0, 0), .1f) };
        float lift = 0;
        foreach (var (bone, at, r) in touches)
        {
            var p = bone.TransformPoint(at);
            for (float d = -r + 1 / Metre / 2; d < r; d += 1 / Metre) lift = Mathf.Max(lift, Ground(p.x + d) - p.y + Mathf.Sqrt(r * r - d * d));
        }
        // up at once, or he would be in the ground; down, softly
        float y = middle.y + lift; rest = lie < .1f ? y : Mathf.Max(y, Mathf.Lerp(rest, y, 1 - Mathf.Exp(-40 * dt)));
        root.position += V(0, rest - middle.y);
    }

    // where a hand is while he lies: before his head, or at his sides; it goes on by turns as he crawls, and pushes the ground away as he gets up
    Vector3 Palm(Transform shoulder, int side)
    {
        float turn = Mathf.Sin(phase * Mathf.PI * 2) * side * crawl;
        var from = shoulder.position; var at = from + root.TransformDirection(Vector3.Lerp(V(side * .12f, -.3f, -.2f), V(side * .1f, .24f + .2f * turn, .1f), Prone));
        at = Vector3.Lerp(at, V(from.x + way * .06f, Ground(from.x), from.z), rises * Prone);
        at.x = Mathf.Clamp(at.x, .14f - roomL / Metre, roomR / Metre - .14f); at.y = Mathf.Max(at.y, Ground(at.x) + .12f);
        return at;
    }

    static readonly Vector3[] Sole = { V(0, -.1f, .19f), V(0, -.1f, -.1f), V(0, .01f, .18f) };
    // the same of a foot; and braced apart against a push
    void Plant(Leg leg, float dt, ref Vector3 to, ref Vector3 pole, ref Quaternion turn)
    {
        var from = leg.thigh.position; int side = leg.offset > 0 ? 1 : -1;
        float much = stagger * (1 - lie) * (1 - air);
        if (much > 0)
        {
            var at = V(from.x + side * .27f, 0, from.z); at.y = Mathf.Min(Ground(at.x), 5 / Metre) + .092f;
            to = Vector3.Lerp(to, at, much); if (lie == 0) turn = Rot(0, yaw);
        }
        if (lie == 0) return;
        const float Reaches = (Thigh + Shin) * .985f;
        float straight = Spread * (1 - (crawl * (.5f + .5f * Mathf.Sin(phase * Mathf.PI * 2) * side) + .3f * leg.offset) * .35f);
        float sole = Mathf.Lerp(.12f, .08f, Prone), room = Mathf.Max(0, way > 0 ? from.x + roomL / Metre - .28f : roomR / Metre - from.x - .28f), off = 0;
        for (int k = 0; k < 3; k++) { float deep = from.y - Ground(from.x - way * off) - sole; off = Mathf.Min(room, Mathf.Sqrt(Mathf.Max(0, Reaches * Reaches - deep * deep)) * straight); }
        off = leg.away = lie < .05f ? off : Mathf.Lerp(leg.away, off, 1 - Mathf.Exp(-22 * dt));
        var flat = V(from.x - way * off, Ground(from.x - way * off) + sole, from.z); float now = Mathf.Clamp01(lie * 12);
        for (float part = .35f; part < 1; part += .1f) flat.y = Mathf.Max(flat.y, from.y + (Ground(from.x - way * off * part) + .08f - from.y) / part);      // over the edge of a step
        to = Vector3.Lerp(to, flat, now);
        // (face down, a knee bends out to its side, not into the ground; on his back, upwards)
        pole = Vector3.Lerp(root.forward, root.TransformDirection(V(side, 0)), Prone * Ease(.7f, .35f, from.y - flat.y)) + V(0, (1 - Prone) * now);
        float over = Mathf.Min(Pitched, Spread);
        turn = Rot(0, 0, -way * 90 * over + tilt * lie) * Rot(0, yaw) * Rot(75 * Prone * over);
        // no toe nor heel in the ground
        foreach (var end in Sole) { var p = to + turn * end; to.y += Mathf.Max(0, Ground(p.x) - p.y) * now; }
    }

    // the weight shifting through the hips and up the back; the arms swing against the legs, or paddle
    void Body(float dt)
    {
        float s = Mathf.Sin(phase * Mathf.PI * 2), breathe = Mathf.Sin(time * 2.1f), still = 1 - move, up = 1 - lie;
        hips.localPosition = Hips + V(s * .028f * move, Mathf.Cos(phase * Mathf.PI * 4) * -.035f * move + breathe * .006f * still + land.x * .5f * up);
        hips.localRotation = Rot(lean.x * .45f * up + swim * 8, s * 10 * move, s * 3.5f * move);
        spine.localRotation = Rot(1.5f + lean.x * .4f * up - land.x * 30 * up - flinch.x * 14, -s * 9 * move, -s * 2 * move);
        chest.localRotation = Rot(1.5f + breathe * 1.8f - flinch.x * 10, -s * 9 * move, 0);
        neck.localRotation = Rot(-1.5f - lean.x * .5f * up - Mathf.Lerp(-8, 26, Prone) * lie, s * 5 * move, 0);
        head.localRotation = Rot(-1.2f - breathe * 1.2f + flinch.x * 18 - swim * 10 - (aim?.y ?? 0) * 28 - 24 * lie * Prone, Mathf.Sin(time * .6f) * 16 * still * (1 - air) * up, 0);
        if (lie > 0 || stagger > 0) Rest(dt);

        // the gun: before his chest, on the side that is seen, with both hands on it
        bool points = aim != null && gunned, lifts = aim != null && stoned;
        gun.localScale = points ? Vector3.one : Vector3.zero; stone.localScale = lifts ? Vector3.one : Vector3.zero;
        if (points || lifts)
        {
            var way = new Vector3(aim.Value.x, Mathf.Lerp(aim.Value.y, Mathf.Max(aim.Value.y, -.1f), lie)).normalized;
            var on = root.position + V(0, 19 / Metre + (chest.position.y - root.position.y - Hips.y - .26f), -.3f);
            if (lie > 0) on = Vector3.Lerp(on, V(chest.position.x, chest.position.y + .06f, -.3f) + way * .22f * Prone, Mathf.Clamp01(lie * 2));
            gun.position = on + way * .3f;
            if (lie > 0) gun.position += V(0, Mathf.Max(0, Ground(gun.position.x) + .14f - gun.position.y) * lie);
            stone.position = gun.position + way * .1f;
            gun.rotation = Quaternion.LookRotation(way, V(-way.y * facing, Mathf.Abs(way.x) + .001f));
        }
        for (int side = -1; side <= 1; side += 2)
        {
            float swing = -Mathf.Cos(phase * Mathf.PI * 2) * -side, x = side;
            var hand = V(x * .07f, -.5f, .04f + Mathf.Sin(time * 1.7f + side) * .012f);
            hand = Vector3.Lerp(hand, V(x * .08f, -.34f + Mathf.Abs(swing) * .06f, .06f + swing * .3f), move);
            hand = Vector3.Lerp(hand, V(x * .3f, -.24f + Mathf.Clamp(fall, -6, 8) * .03f, -.02f), air);               // out to the sides, up as he falls
            float stroke = time * 5 + side * .8f;
            hand = Vector3.Lerp(hand, V(x * (.2f + .14f * Mathf.Sin(stroke)), -.2f + .1f * Mathf.Cos(stroke), .24f + .12f * Mathf.Cos(stroke)), swim);
            var shoulder = side < 0 ? shoulderL : shoulderR;
            hand = Vector3.Lerp(hand, V(x * .42f, -.16f, .08f), stagger * up);                                      // out, for his balance
            var target = root.TransformPoint(root.InverseTransformPoint(shoulder.position) + hand);
            if (lie > 0) target = Vector3.Lerp(target, Palm(shoulder, side), Ease(.1f, .55f, lie));
            Reach(shoulder, side < 0 ? elbowL : elbowR, Arm, Arm, !points && !(lifts && side > 0) ? target : lifts ? stone.position - gun.forward * .12f : gun.TransformPoint(side < 0 ? V(0, -.04f, .2f) : V(0, -.06f, -.02f)), root.TransformDirection(V(x * .5f, -.2f, -1)));
            (side < 0 ? handL : handR).localRotation = Rot(-12 - move * 10);
        }
        for (int i = 0; i < antenna.Length; i++)
            antenna[i].localRotation = Rot(Mathf.Sin(time * 7 - i * .9f) * (3 + move * 6) - forward * 2 - land.v * 4, 0, Mathf.Cos(time * 5.1f - i * .7f) * 3);
    }

    void Walk(float dt, Func<int, int, bool> solid)
    {
        foreach (var leg in legs)
        {
            float p = Mathf.Repeat(phase + leg.offset, 1), along, up = 0, swing = 0; bool down = p < Duty;
            if (down) along = Mathf.Lerp(.5f, -.5f, p / Duty);
            else { swing = (p - Duty) / (1 - Duty); along = Mathf.SmoothStep(-.5f, .5f, swing); up = Mathf.Sin(Mathf.PI * swing) * Lift; }
            var target = leg.home + V(0, up, along * Stride * Mathf.Sign(forward)) * move;

            // each foot rests on the ground under it, on a slope or a step
            float found = 0; var w = root.TransformPoint(target);
            if (air < 1)
                for (int c = 5; c >= -5; c--) if (solid(Mathf.FloorToInt(w.x * Metre), c - 1)) { found = c / Metre; break; }
            leg.ground = Mathf.Lerp(leg.ground, found, 1 - Mathf.Exp(-16 * dt));
            target.y += leg.ground * (1 - air);

            // tucked and trailing in the air; kicking in a liquid
            const float reach = Thigh + Shin;
            var tuck = leg.home + V(0, reach * (.14f + leg.offset * .26f), (leg.offset - .3f) * reach * .35f - Mathf.Clamp(forward, -8, 8) * reach * .02f);
            var kick = leg.home + V(0, reach * .12f + Mathf.Abs(Mathf.Sin(time * 4 + leg.offset * 6)) * .05f, Mathf.Sin(time * 4 + leg.offset * Mathf.PI * 2) * .2f - .06f);
            target = Vector3.Lerp(target, Vector3.Lerp(tuck, kick, swim), air);
            leg.at = leg.at == default ? target : Vector3.Lerp(leg.at, target, 1 - Mathf.Exp(-32 * dt));
            Vector3 to = root.TransformPoint(leg.at), pole = root.forward; var turn = root.rotation * Rot(down ? Mathf.Lerp(-10, 14, p / Duty) * move : Mathf.Lerp(22, -18, swing) * move + air * 22);
            if (lie > 0 || stagger > 0) Plant(leg, dt, ref to, ref pole, ref turn);
            Reach(leg.thigh, leg.shin, Thigh, Shin, to, pole);
            leg.foot.rotation = turn;
        }
    }

    // bends two bones, each hanging down its own -y, so that the tip reaches the target, the joint towards the pole
    static void Reach(Transform a, Transform b, float l1, float l2, Vector3 target, Vector3 pole)
    {
        var h = a.position; var d = target - h;
        float far = Mathf.Clamp(d.magnitude, Mathf.Abs(l1 - l2) + .01f, (l1 + l2) * .999f);
        var dir = d.sqrMagnitude > 1e-6f ? d.normalized : Vector3.down;
        var side = Vector3.ProjectOnPlane(pole, dir).normalized;
        float cos = Mathf.Clamp((l1 * l1 + far * far - l2 * l2) / (2 * l1 * far), -1, 1);
        var joint = h + dir * (l1 * cos) + side * (l1 * Mathf.Sqrt(1 - cos * cos));
        var normal = Vector3.Cross(dir, side); var rest = h + dir * far - joint;
        a.rotation = Along(joint - h, Vector3.Cross(normal, joint - h));
        b.rotation = Along(rest, Vector3.Cross(normal, rest));
    }
    static Quaternion Along(Vector3 down, Vector3 face) => Quaternion.LookRotation(down, face) * Quaternion.Euler(-90, 0, 0);

    // ---- what he is made of
    static Vector3 V(float x, float y, float z = 0) => new Vector3(x, y, z);
    static Vector4 S(float y, float x, float z) => new Vector4(y, x, z);                     // a cross-section of a lofted shell
    static Quaternion Rot(float x, float y = 0, float z = 0) => Quaternion.Euler(x, y, z);
    static Material Paint(float r, float g, float b, float glow = 0)
    {
        var m = new Material(Resources.Load<Shader>("Figure")) { color = new Color(r, g, b) };
        m.SetFloat("_Glow", glow);
        return m;
    }

    Transform Build()
    {
        Material suit = Paint(.74f, .7f, .6f), plate = Paint(.2f, .21f, .22f), dark = Paint(.07f, .07f, .08f), rust = Paint(.72f, .36f, .14f), tank = Paint(.42f, .47f, .38f),
            visor = Paint(.45f, .95f, 1, 1), lamp = Paint(1, .97f, .88f, 1), tip = Paint(1, .45f, .1f, 1);
        var f = Forge.Skeleton("Astronaut");
        hips = f.Joint(null, Hips); spine = f.Joint(hips, V(0, .09f)); chest = f.Joint(spine, V(0, .17f)); neck = f.Joint(chest, V(0, .2f)); head = f.Joint(neck, V(0, .12f));
        shoulderL = f.Joint(chest, V(-.27f, .09f)); elbowL = f.Joint(shoulderL, V(0, -Arm)); handL = f.Joint(elbowL, V(0, -Arm));
        shoulderR = f.Joint(chest, V(.27f, .09f)); elbowR = f.Joint(shoulderR, V(0, -Arm)); handR = f.Joint(elbowR, V(0, -Arm));
        foreach (float x in new[] { -1f, 1f })
        {
            var thigh = f.Joint(hips, V(x * .11f, -.05f)); var shin = f.Joint(thigh, V(0, -Thigh)); var foot = f.Joint(shin, V(0, -Shin));
            legs.Add(new Leg { thigh = thigh, shin = shin, foot = foot, home = V(x * .13f, .092f), offset = x < 0 ? 0 : .5f });
        }
        antenna = new Transform[3];
        for (int i = 0; i < 3; i++) antenna[i] = f.Joint(i == 0 ? head : antenna[i - 1], i == 0 ? V(-.228f, .13f, -.03f) : V(0, .07f));

        // a stubby carbine: a dark body, a rust stripe, and a muzzle that glows
        gun = f.Joint(null, V(0, 1.2f, .3f));
        f.On(gun).Box(dark, V(0, 0, .1f), V(.09f, .13f, .44f), .02f).Box(plate, V(0, .05f, .16f), V(.1f, .07f, .5f), .015f).Box(rust, V(0, .01f, .02f), V(.11f, .07f, .1f), .01f);
        f.Box(plate, V(0, -.11f, -.02f), V(.07f, .14f, .08f), .015f).Box(tip, V(0, .05f, .45f), V(.07f, .07f, .1f), .01f);
        stone = f.Joint(null, V(0, 1.2f, .3f)); f.On(stone).Ball(Paint(.42f, .4f, .47f), default, V(.36f, .3f, .32f), 8);
        // a belt with pouches
        f.On(hips).Loft(suit, default, 3, null, S(-.12f, .12f, .1f), S(-.04f, .17f, .13f), S(.06f, .16f, .12f));
        f.Box(dark, V(0, .03f), V(.36f, .07f, .28f), .02f).Box(rust, V(.21f, -.03f, -.06f), V(.06f, .1f, .07f), .015f);
        foreach (float x in new[] { -1f, 1f }) f.Box(plate, V(x * .18f, -.03f, .03f), V(.08f, .13f, .13f), .02f);
        f.On(spine).Ball(suit, V(0, .03f), V(.3f, .17f, .23f), 12);
        // a plate over the canvas, with a hazard stripe
        f.On(chest).Loft(suit, default, 3, null, S(-.1f, .15f, .12f), S(.04f, .2f, .15f), S(.14f, .21f, .14f), S(.2f, .14f, .1f));
        f.Box(plate, V(0, .05f, .1f), V(.32f, .2f, .09f), .03f).Box(rust, V(0, .17f, .13f), V(.3f, .045f, .06f), .01f);
        // the pack: a dark frame and an olive tank
        f.Box(plate, V(0, .03f, -.2f), V(.36f, .38f, .18f), .04f).Box(dark, V(0, -.19f, -.25f), V(.32f, .08f, .26f), .02f);
        f.Cyl(tank, V(0, .06f, -.34f), Quaternion.identity, .11f, .4f, 12).Box(rust, V(0, .28f, -.34f), V(.13f, .05f, .13f), .02f);
        // a round helmet, a wide visor, a headlamp, an ear radio and its antenna, and a hose to the pack
        f.On(neck).Cyl(plate, V(0, .05f), Quaternion.identity, .13f, .08f, 12);
        var helm = V(0, .085f);
        f.On(head).Ball(suit, helm, V(.42f, .4f, .44f), 16).Box(plate, helm + V(0, .13f, .02f), V(.4f, .07f, .4f), .03f);
        f.Box(dark, helm + V(0, -.005f, .13f), V(.4f, .15f, .2f), .03f).Box(visor, helm + V(0, 0, .15f), V(.42f, .1f, .16f), .02f);
        f.Box(dark, helm + V(0, .17f, .1f), V(.1f, .06f, .08f), .01f).Box(lamp, helm + V(0, .17f, .145f), V(.08f, .04f, .02f), .005f);
        f.Cyl(plate, helm + V(-.21f, -.02f, -.02f), Rot(0, 0, 90), .07f, .06f, 10);
        f.Hose(dark, .022f, .022f, (antenna[0], default), (antenna[1], default), (antenna[2], default), (antenna[2], V(0, .07f)));
        f.On(antenna[2]).Ball(tip, V(0, .075f), Vector3.one * .05f, 8);
        f.Hose(dark, .03f, .03f, (chest, V(.12f, .14f, -.22f)), (neck, V(.15f, .05f, -.1f)), (head, V(.16f, .02f, -.06f)));
        // canvas sleeves, a pad on the left shoulder, gauntlets
        foreach (var (shoulder, elbow, hand, x) in new[] { (shoulderL, elbowL, handL, -1f), (shoulderR, elbowR, handR, 1f) })
        {
            f.On(shoulder).Ball(suit, default, Vector3.one * .15f, 12).Loft(suit, default, 2.4f, null, S(-.25f, .065f, .07f), S(-.13f, .075f, .08f), S(-.03f, .07f, .075f));
            if (x < 0) f.Box(plate, V(x * .03f, .06f), V(.2f, .09f, .22f), .03f, Rot(0, 0, 22)).Box(rust, V(x * .1f, .07f), V(.03f, .07f, .2f), .01f, Rot(0, 0, 22));
            f.On(elbow).Ball(plate, default, Vector3.one * .11f, 10).Loft(suit, default, 3, null, S(-.24f, .06f, .065f), S(-.15f, .075f, .08f), S(-.04f, .065f, .07f));
            f.Box(plate, V(0, -.17f), V(.15f, .1f, .15f), .03f);
            f.On(hand).Box(dark, V(0, -.07f), V(.1f, .15f, .1f), .03f);
        }
        // canvas legs, a pocket on each thigh, knee pads, heavy boots
        for (int i = 0; i < 2; i++)
        {
            float x = i * 2 - 1;
            f.On(legs[i].thigh).Loft(suit, default, 2.7f, null, S(-.36f, .07f, .075f), S(-.22f, .09f, .1f), S(-.04f, .085f, .09f)).Box(plate, V(x * .09f, -.19f), V(.05f, .12f, .12f), .02f);
            f.On(legs[i].shin).Loft(suit, default, 3, null, S(-.36f, .06f, .065f), S(-.2f, .075f, .085f), S(-.04f, .07f, .075f)).Box(plate, V(0, -.02f, .05f), V(.14f, .13f, .09f), .03f);
            f.On(legs[i].foot).Box(dark, V(0, -.035f, .04f), V(.15f, .1f, .28f), .03f).Box(plate, V(0, -.085f, .04f), V(.16f, .035f, .3f), .01f);
        }
        return f.Build("Astronaut").transform;
    }
}
