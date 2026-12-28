using System;
using System.Collections.Generic;
using Engine;

// The player's model: the body made in the workshop (taller/jugador.js), moved here by how the player
// moves, and drawn small, one pixel per cell. It is only how he looks: what he collides with is his box, in Player.
public class Figure
{
    public const int W = 64, H = 56, Below = 12;       // the picture, in cells, and how many of its rows are under his feet
    const float Metre = Core.Player.Tall / 1.8667f;     // cells: he is 1.87 m
    public readonly RenderTexture picture;
    public readonly Material outline;
    readonly Camera eye; internal Camera Eye => eye;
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
    readonly float Thigh, Shin, Upper, Fore, Ankle;     // how long each bone is, and how high his ankles are over his soles
    const float Stride = 1.15f, Lift = .26f, Duty = .45f;
    readonly List<Leg> legs = new List<Leg>();
    public float Facing => facing;
    float time, phase, move, air, swim, fall, facing = 1, yaw = 120, forward, hurt;
    public Vector2? aim;                                // which way he looks and points what he holds; null: nothing
    public bool gunned, stoned;                         // what that is: a gun, or a rock
    public int falls, rising;                           // thrown to the ground, and which way his head fell (0: on his feet); steps until he stands again
    public bool ducked; public float kick; float duck;      // with his knees bent; and how much is left of a kick, from 1 to 0
    public bool shoved;                                 // something has pushed him, and his legs do not hold him yet
    public float Lying => lie;                          // 0 on his feet, 1 flat on the ground
    public void Upright() { lie = drop = stagger = 0; falls = 0; }
    Transform gun, stone;
    Spring lean, land, flinch, sway;
    Transform hips, spine, chest, neck, head, shoulderL, elbowL, handL, shoulderR, elbowR, handR;
    Transform kneeL, kneeR, padL, padR;              // the kneepads, that turn half of what the knee does, and the shoulder pads
    readonly Vector3 Hips; readonly float Chest; readonly Body body = new Body(System.IO.Path.Combine(AppContext.BaseDirectory, "art", "actors", "jugador.bin"));

    public Figure()
    {
        var J = body.joints; float Far(string a, string b) => (J[a] - J[b]).magnitude;
        Hips = V(0, J["hip"].y); Chest = J["chest"].y - Hips.y; Thigh = Far("hip", "knee"); Shin = Far("knee", "ankle"); Upper = Far("shoulder", "elbow"); Fore = Far("elbow", "wrist"); Ankle = J["ankle"].y;
        root = Joint(null, default); hips = Joint(root, Hips); spine = Joint(hips, J["waist"] - Hips); chest = Joint(spine, J["chest"] - J["waist"]); neck = Joint(chest, J["neck"] - J["chest"]); head = Joint(neck, J["head"] - J["neck"]); gun = Joint(root, V(0, 1.2f, .3f)); stone = Joint(root, V(0, 1.2f, .3f));
        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 Out(Vector3 v) => V(v.x * side, v.y, v.z); var thigh = Joint(hips, Out(J["hip"] - Hips)); var shin = Joint(thigh, V(0, -Thigh)); var foot = Joint(shin, V(0, -Shin)); var knee = Joint(thigh, V(0, -Thigh));
            legs.Add(new Leg { thigh = thigh, shin = shin, foot = foot, home = V(side * .11f, Ankle), offset = side < 0 ? 0 : .5f });
            var shoulder = Joint(chest, Out(J["shoulder"]) - J["chest"]); var elbow = Joint(shoulder, V(0, -Upper)); var hand = Joint(elbow, V(0, -Fore)); var pad = Joint(chest, shoulder.localPosition);
            if (side < 0) (shoulderL, elbowL, handL, kneeL, padL) = (shoulder, elbow, hand, knee, pad); else (shoulderR, elbowR, handR, kneeR, padR) = (shoulder, elbow, hand, knee, pad);
        }
        body.bones = Array.ConvertAll(body.names, n => n switch
        {
            "hips" => hips, "spine" => spine, "chest" => chest, "neck" => neck, "head" => head, "gun" => gun, "stone" => stone, "uL" => shoulderL, "uR" => shoulderR, "fL" => elbowL, "fR" => elbowR, "hL" => handL, "hR" => handR, "padL" => padL, "padR" => padR,
            "kL" => kneeL, "kR" => kneeR, "tL" => legs[0].thigh, "tR" => legs[1].thigh, "cL" => legs[0].shin, "cR" => legs[1].shin, "bL" => legs[0].foot, "bR" => legs[1].foot, _ => root
        });
        picture = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        outline = new Material(Resources.Load<Shader>("Outline"));
        eye = new GameObject("eye").AddComponent<Camera>();
        eye.orthographicSize = H / Metre / 2; eye.body = body; eye.targetTexture = picture; eye.transform.position = new Vector3(0, (H / 2f - Below) / Metre, -5); eye.nearClipPlane = .1f;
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
            swim = Mathf.MoveTowards(swim, afloat ? 1 : 0, dt * 4); duck = Mathf.MoveTowards(duck, ducked && !lies ? 1 : 0, dt * 8);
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
    const float Half = Core.Player.Tall / 2;                              // cells from his hips to either end of him
    const int Edge = 28;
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
        float ahead = way > 0 ? roomR - to : roomL + to, most = ahead >= Half ? 1 : MathF.Asin(Mathf.Clamp01((ahead - Half * .32f) / (Half * .63f))) / (Mathf.PI / 2);
        if (lie < .1f) { aside = to; bend = most; tilt = held && lack == 0 ? Slope(Mathf.RoundToInt(to)) : 0; }
        aside = Mathf.Lerp(aside, to, soon); bend = Mathf.Lerp(bend, most, soon);
        tilt = Mathf.Lerp(tilt, held && lack == 0 ? Slope(Mathf.RoundToInt(aside)) : 0, soon);

        float over = Mathf.Min(Pitched, bend);
        root.rotation = Rot(0, 0, -way * 90 * over + tilt * lie - sway.x * (1 - lie)) * Rot(0, yaw);
        var middle = V(aside / Metre * Mathf.Sin(Pitched * Mathf.PI / 2) + Mathf.Sin(sway.x * Mathf.Deg2Rad) * .35f * (1 - lie), Hips.y * Hipped - .06f * stagger * (1 - lie) + (held ? -.4f * lie : 0));
        root.position = middle - root.rotation * Hips;
        if (lie == 0) return;
        touches ??= new[] { (hips, V(0, 0), .2f), (chest, V(0, -.03f, .02f), .18f), (chest, V(0, .14f, -.05f), .2f), (head, V(0, -.03f, -.02f), .15f), (shoulderL, V(0, .02f), .16f), (shoulderR, V(0, .02f), .16f) };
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
        var from = shoulder.position; var at = from + root.TransformDirection(Vector3.Lerp(V(side * .16f, -.62f, -.1f), V(side * .1f, .34f + .18f * turn, .1f), Prone));
        at = Vector3.Lerp(at, V(from.x + way * .06f, Ground(from.x), from.z), rises * Prone);
        at.x = Mathf.Clamp(at.x, .14f - roomL / Metre, roomR / Metre - .14f); at.y = Mathf.Max(at.y, Ground(at.x) + .19f);
        return at;
    }

    static readonly Vector3[] Sole = { V(0, -.12f, .22f), V(0, -.12f, -.1f), V(0, -.02f, .12f) };
    // the same of a foot; and braced apart against a push
    void Plant(Leg leg, float dt, ref Vector3 to, ref Vector3 pole, ref Quaternion turn)
    {
        var from = leg.thigh.position; int side = leg.offset > 0 ? 1 : -1;
        float much = stagger * (1 - lie) * (1 - air);
        if (much > 0)
        {
            var at = V(from.x + side * .27f, 0, from.z); at.y = Mathf.Min(Ground(at.x), 5 / Metre) + Ankle;
            to = Vector3.Lerp(to, at, much); if (lie == 0) turn = Rot(0, yaw);
        }
        if (lie == 0) return;
        float Reaches = (Thigh + Shin) * .985f;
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
        hips.localPosition = Hips + V(s * .028f * move, Mathf.Cos(phase * Mathf.PI * 4) * -.035f * move + breathe * .006f * still + land.x * .5f * up - .5f * duck, -.2f * duck);
        hips.localRotation = Rot(lean.x * .45f * up + swim * 8, s * 10 * move, s * 3.5f * move);
        spine.localRotation = Rot(1.5f + 34 * duck - 14 * Kicked + lean.x * .4f * up - land.x * 30 * up - flinch.x * 14, -s * 9 * move, -s * 2 * move);
        chest.localRotation = Rot(1.5f + 14 * duck + breathe * 1.8f - flinch.x * 10, -s * 9 * move, 0);
        neck.localRotation = Rot(-1.5f - 34 * duck - lean.x * .5f * up - Mathf.Lerp(-8, 26, Prone) * lie, s * 5 * move, 0);
        head.localRotation = Rot(-1.2f - breathe * 1.2f + flinch.x * 18 - swim * 10 - (aim?.y ?? 0) * 28 - 24 * lie * Prone, Mathf.Sin(time * .6f) * 16 * still * (1 - air) * up, 0);
        if (lie > 0 || stagger > 0) Rest(dt);

        // the gun: before his chest, on the side that is seen, with both hands on it
        bool points = aim != null && gunned, lifts = aim != null && stoned;
        gun.localScale = points ? Vector3.one : Vector3.zero; stone.localScale = lifts ? Vector3.one : Vector3.zero;
        if (points || lifts)
        {
            var way = new Vector3(aim.Value.x, Mathf.Lerp(aim.Value.y, Mathf.Max(aim.Value.y, -.1f), lie)).normalized;
            var on = root.position + V(0, App.Chest / Metre + (chest.position.y - root.position.y - Hips.y - Chest), -.3f);
            if (lie > 0) on = Vector3.Lerp(on, V(chest.position.x, chest.position.y + .06f, -.3f) + way * .22f * Prone, Mathf.Clamp01(lie * 2));
            gun.position = on + way * .3f;
            if (lie > 0) gun.position += V(0, Mathf.Max(0, Ground(gun.position.x) + .14f - gun.position.y) * lie);
            stone.position = gun.position + way * .1f;
            gun.rotation = Quaternion.LookRotation(way, V(-way.y * facing, Mathf.Abs(way.x) + .001f));
        }
        for (int side = -1; side <= 1; side += 2)
        {
            float swing = -Mathf.Cos(phase * Mathf.PI * 2) * -side, x = side;
            var hand = V(x * .1f, -.665f, .07f + Mathf.Sin(time * 1.7f + side) * .012f);
            hand = Vector3.Lerp(hand, V(x * .08f, -.6f + Mathf.Abs(swing) * .1f, .1f + swing * .32f), move);
            hand = Vector3.Lerp(hand, V(x * .3f, -.44f + Mathf.Clamp(fall, -6, 8) * .045f, .1f), air);               // out to the sides, up as he falls
            float stroke = time * 5 + side * .8f;
            hand = Vector3.Lerp(hand, V(x * (.2f + .14f * Mathf.Sin(stroke)), -.34f + .14f * Mathf.Cos(stroke), .34f + .16f * Mathf.Cos(stroke)), swim);
            var shoulder = side < 0 ? shoulderL : shoulderR;
            hand = Vector3.Lerp(hand, V(x * .5f, -.34f, .12f), stagger * up);                                      // out, for his balance
            var target = root.TransformPoint(root.InverseTransformPoint(shoulder.position) + hand);
            if (lie > 0) target = Vector3.Lerp(target, Palm(shoulder, side), Ease(.1f, .55f, lie));
            Reach(shoulder, side < 0 ? elbowL : elbowR, Upper, Fore, !points && !(lifts && side > 0) ? target : lifts ? stone.position - gun.forward * .12f : gun.TransformPoint(side < 0 ? V(0, -.07f, .2f) : V(0, -.08f, -.02f)), Vector3.Lerp(root.TransformDirection(V(x * .5f, -.2f, -1)), root.TransformDirection(V(x, 0)) + V(0, .8f), Mathf.Clamp01(lie * 2)));
            (side < 0 ? handL : handR).localRotation = Rot(-12 - move * 10);
        }
        // a shoulder pad goes a little with its arm
        foreach (var (pad, shoulder) in new[] { (padL, shoulderL), (padR, shoulderR) }) pad.localRotation = Rot(-Mathf.Clamp(-(shoulder.localRotation * Vector3.up).z, -.6f, 1) * 24);
    }

    float Kicked => Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Clamp01(kick), 1.6f));      // out at once, and back slowly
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
            float reach = Thigh + Shin;
            var tuck = leg.home + V(0, reach * (.14f + leg.offset * .26f), (leg.offset - .3f) * reach * .35f - Mathf.Clamp(forward, -8, 8) * reach * .02f);
            var kick = leg.home + V(0, reach * .12f + Mathf.Abs(Mathf.Sin(time * 4 + leg.offset * 6)) * .05f, Mathf.Sin(time * 4 + leg.offset * Mathf.PI * 2) * .2f - .06f);
            target = Vector3.Lerp(target, Vector3.Lerp(tuck, kick, swim), air);
            if (this.kick > 0 && leg.offset > 0) target = Vector3.Lerp(target, V(leg.home.x, duck > .5f ? .4f : .78f, .95f), Kicked);
            leg.at = leg.at == default ? target : Vector3.Lerp(leg.at, target, 1 - Mathf.Exp((this.kick > 0 && leg.offset > 0 ? -70 : -32) * dt));
            Vector3 to = root.TransformPoint(leg.at), pole = root.forward; var turn = root.rotation * Rot(down ? Mathf.Lerp(-10, 14, p / Duty) * move : Mathf.Lerp(22, -18, swing) * move + air * 22);
            if (lie > 0 || stagger > 0) Plant(leg, dt, ref to, ref pole, ref turn);
            Reach(leg.thigh, leg.shin, Thigh, Shin, to, pole); var bent = leg.shin.localRotation; (leg.offset > 0 ? kneeR : kneeL).localRotation = Quaternion.LookRotation(Vector3.forward + bent * Vector3.forward, Vector3.up + bent * Vector3.up);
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

    static Vector3 V(float x, float y, float z = 0) => new Vector3(x, y, z);
    static Quaternion Rot(float x, float y = 0, float z = 0) => Quaternion.Euler(x, y, z);
    static Transform Joint(Transform parent, Vector3 at) { var t = new GameObject().transform; t.SetParent(parent, false); t.localPosition = at; return t; }
}
