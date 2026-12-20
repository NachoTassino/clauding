using System;
using System.Collections.Generic;
using UnityEngine;

public partial class Game
{
    static readonly Color Acid = new Color(.753f, .988f, .016f), Pink = new Color(.918f, .008f, .494f), Viol = new Color(.322f, 0f, 1f),
        Orng = new Color(1f, .333f, 0f), Ink = new Color(.039f, .039f, .047f), Bone = new Color(.91f, .902f, .871f);

    Font wide, mono, dot, jp;
    void LoadFonts()
    {
        wide = Resources.Load<Font>("Fonts/Wide"); mono = Resources.Load<Font>("Fonts/Mono");
        dot = Resources.Load<Font>("Fonts/Dot"); jp = Resources.Load<Font>("Fonts/Jp");
    }

    static readonly Dictionary<(Color, float, float, float), Material> materials = new Dictionary<(Color, float, float, float), Material>();
    static Material Paint(Color c, float glow = 0, float metal = 0, float smooth = .45f)
    {
        if (materials.TryGetValue((c, glow, metal, smooth), out var m)) return m;
        m = new Material(Resources.Load<Shader>("Thing")) { color = c };
        m.SetFloat("_Glow", glow); m.SetFloat("_Metal", metal); m.SetFloat("_Smooth", smooth);
        return materials[(c, glow, metal, smooth)] = m;
    }
    static Material Chrome(Color c) => Paint(c, 0, .92f, .82f);
    static Material Lit(Color c, float glow = 2.5f) => Paint(c, glow);
    static Material Rubber => Paint(new Color(.07f, .07f, .09f), 0, .1f, .25f);
    static Material Black => Paint(Ink, 0, .6f, .68f);

    static readonly Dictionary<Color, Material> glows = new Dictionary<Color, Material>();
    static Material Glow(Color c)
    {
        if (glows.TryGetValue(c, out var m)) return m;
        return glows[c] = new Material(Resources.Load<Shader>("Glow")) { color = c };
    }

    static Mesh shard;
    static GameObject Shard(Material m)
    {
        if (!shard)
        {
            shard = new Mesh
            {
                vertices = new[] { Vector3.right * .5f, Vector3.left * .5f, Vector3.up * .5f, Vector3.down * .5f, Vector3.forward * .5f, Vector3.back * .5f },
                triangles = new[] { 2, 4, 0, 2, 0, 5, 2, 5, 1, 2, 1, 4, 3, 0, 4, 3, 5, 0, 3, 1, 5, 3, 4, 1 },
            };
            shard.colors = new[] { Color.white, Color.white, Color.white, Color.white, Color.white, Color.white };
            shard.RecalculateNormals();
        }
        var go = new GameObject("shard", typeof(MeshFilter), typeof(MeshRenderer));
        go.GetComponent<MeshFilter>().sharedMesh = shard;
        var r = go.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go;
    }

    static Transform Node(Transform parent, Vector3 at, Quaternion? rot = null)
    {
        var t = new GameObject("n").transform;
        t.SetParent(parent, false); t.localPosition = at; t.localRotation = rot ?? Quaternion.identity;
        return t;
    }
    static Quaternion Rot(float x, float y = 0, float z = 0) => Quaternion.Euler(x, y, z);
    static readonly Quaternion AlongZ = Quaternion.Euler(90, 0, 0), AlongX = Quaternion.Euler(0, 0, 90);
    static Vector3 V(float x, float y, float z = 0) => new Vector3(x, y, z);
    static Vector2 R(float radius, float height) => new Vector2(radius, height);
    static Vector4 S(float y, float x, float z, float forward = 0) => new Vector4(y, x, z, forward);   // one loft cross-section
    static float Wave(float a) => Mathf.Sin(a * Mathf.PI * 2);

    // a ring of thin angled blades around the local y axis
    static void Rotor(Forge f, Material m, int count, float inner, float outer, float width)
    {
        for (int i = 0; i < count; i++)
        {
            var rot = Rot(0, i * 360f / count);
            f.Box(m, rot * V(0, 0, (inner + outer) / 2), V(width, .012f, outer - inner), .004f, rot * Rot(0, 0, 32));
        }
    }

    static void Bolts(Forge f, Material m, float r, params Vector3[] at) { foreach (var p in at) f.Ball(m, p, Vector3.one * r, 8); }

    // ---------- skeleton parts ----------
    // a run of bones, each hanging a fixed step below the last: antennae, tentacles, arms
    static Transform[] Chain(Forge f, Transform parent, Vector3 at, int count, float length, Quaternion? rot = null)
    {
        var bones = new Transform[count];
        for (int i = 0; i < count; i++) bones[i] = f.Joint(i == 0 ? parent : bones[i - 1], i == 0 ? at : V(0, -length), i == 0 ? rot : null);
        return bones;
    }

    static Quaternion[] Rest(Transform[] bones) => Array.ConvertAll(bones, b => b.localRotation);

    // a travelling wave down a chain, dragged by how the body moves
    static void Flex(Transform[] bones, Quaternion[] rest, float time, float amount, float pace, float dragX, float dragZ)
    {
        for (int i = 0; i < bones.Length; i++)
            bones[i].localRotation = rest[i] * Rot(Mathf.Sin(time * pace - i * .9f) * amount + dragX, 0, Mathf.Cos(time * pace * .73f - i * .7f) * amount * .8f + dragZ);
    }

    // fingers of two joints each, set around a palm
    static (Transform[] bones, Quaternion[] rest) Fingers(Forge f, Transform hand, float size, int count, Material skin, Material tip)
    {
        var all = new List<Transform>();
        for (int i = 0; i <= count; i++)
        {
            bool thumb = i == count;
            float x = thumb ? 0 : (i / (count - 1f) - .5f) * size * .85f;
            var a = f.Joint(hand, thumb ? V(0, -size * .35f, size * .42f) : V(x, -size * .95f, 0), thumb ? Rot(-35) : Rot(0, 0, x / size * 18));
            var b = f.Joint(a, V(0, -size * .52f));
            f.On(a).Ball(tip, default, Vector3.one * size * .3f, 8).Box(skin, V(0, -size * .26f), V(size * .22f, size * .46f, size * .24f), size * .08f);
            f.On(b).Ball(tip, default, Vector3.one * size * .24f, 8).Box(skin, V(0, -size * .2f), V(size * .18f, size * .38f, size * .2f), size * .07f);
            all.Add(a); all.Add(b);
        }
        var bones = all.ToArray();
        return (bones, Rest(bones));
    }

    static void Curl((Transform[] bones, Quaternion[] rest) hand, float degrees)
    {
        int n = hand.bones.Length;
        for (int i = 0; i < n; i++) hand.bones[i].localRotation = hand.rest[i] * Rot((i >= n - 2 ? 1 : -1) * degrees * (i % 2 == 0 ? .7f : 1));
    }

    // ---------- the two-legged frame shared by the runner and the walking robots ----------
    class Body
    {
        public Transform hips, spine, chest, neck, head, shoulderL, elbowL, handL, shoulderR, elbowR, handR, thighL, shinL, footL, thighR, shinR, footR;
        public Vector3 hipsRest; public float arm, scale;
    }

    static Body Frame(Forge f, float scale, float hipY, float hipX, float hipDrop, float thigh, float shin, float spine, float chest, float neck, float head, float shoulderX, float shoulderY, float arm)
    {
        var b = new Body { arm = arm, scale = scale, hipsRest = V(0, hipY) };
        b.hips = f.Joint(null, b.hipsRest); b.spine = f.Joint(b.hips, V(0, spine)); b.chest = f.Joint(b.spine, V(0, chest));
        b.neck = f.Joint(b.chest, V(0, neck)); b.head = f.Joint(b.neck, V(0, head));
        b.shoulderL = f.Joint(b.chest, V(-shoulderX, shoulderY)); b.elbowL = f.Joint(b.shoulderL, V(0, -arm)); b.handL = f.Joint(b.elbowL, V(0, -arm));
        b.shoulderR = f.Joint(b.chest, V(shoulderX, shoulderY)); b.elbowR = f.Joint(b.shoulderR, V(0, -arm)); b.handR = f.Joint(b.elbowR, V(0, -arm));
        b.thighL = f.Joint(b.hips, V(-hipX, -hipDrop)); b.shinL = f.Joint(b.thighL, V(0, -thigh)); b.footL = f.Joint(b.shinL, V(0, -shin));
        b.thighR = f.Joint(b.hips, V(hipX, -hipDrop)); b.shinR = f.Joint(b.thighR, V(0, -thigh)); b.footR = f.Joint(b.shinR, V(0, -shin));
        return b;
    }

    static void Legs(Rig rig, Body b, float thigh, float shin, float ankle, float spread)
    {
        rig.legs.Add(new Limb { upper = b.thighL, lower = b.shinL, end = b.footL, l1 = thigh, l2 = shin, home = V(-spread, ankle), pole = Vector3.forward, offset = 0 });
        rig.legs.Add(new Limb { upper = b.thighR, lower = b.shinR, end = b.footR, l1 = thigh, l2 = shin, home = V(spread, ankle), pole = Vector3.forward, offset = .5f });
    }

    // weight shifting through the hips and up the spine
    static void Carry(Rig r, Body b, float hunch)
    {
        float s = Wave(r.phase), breathe = Mathf.Sin(r.t * 2.1f);
        b.hips.localPosition = b.hipsRest + V(s * .028f * r.move, Mathf.Cos(r.phase * Mathf.PI * 4) * -.035f * r.move + breathe * .006f * (1 - r.move) + r.land.x * .5f - r.crouch * .26f) * b.scale;
        b.hips.localRotation = Rot(r.lean.x * .45f + r.crouch * 8, s * 10 * r.move, r.roll.x * .6f + s * 3.5f * r.move);
        b.spine.localRotation = Rot(hunch * .5f + r.lean.x * .4f + r.crouch * 20 - r.land.x * 30 - r.flinch.x * 14, -s * 9 * r.move, r.roll.x * .35f - s * 2 * r.move);
        b.chest.localRotation = Rot(hunch * .5f + breathe * 1.8f + r.aim * .2f - r.recoil.x * 9 - r.flinch.x * 10, -s * 9 * r.move, 0);
        b.neck.localRotation = Rot(-hunch * .5f - r.lean.x * .5f - r.crouch * 16, s * 5 * r.move, -r.roll.x * .5f);
        b.head.localRotation = Rot(-hunch * .4f + r.aim * .45f - breathe * 1.2f + r.flinch.x * 18, Mathf.Sin(r.t * .6f) * 16 * (1 - r.move) * (1 - Mathf.Abs(r.aim) / 90), 0);
    }

    static void Reach(Rig r, Body b, bool right, Vector3 offset, Vector3 pole)
    {
        var shoulder = right ? b.shoulderR : b.shoulderL;
        var target = r.transform.InverseTransformPoint(shoulder.position) + offset;
        Rig.IK(shoulder, right ? b.elbowR : b.elbowL, b.arm, b.arm, r.transform.TransformPoint(target), r.transform.TransformDirection(pole));
    }

    // ---------- the runner ----------
    GameObject BuildAstronaut()
    {
        var suit = Paint(Bone, 0, .15f, .5f); var chrome = Chrome(new Color(.72f, .72f, .78f)); var black = Black;
        var rubber = Rubber; var pink = Paint(Pink, 0, .4f, .65f); var acid = Lit(Acid, 2); var orange = Paint(Orng, 0, .3f, .6f);
        var f = Forge.Skeleton("Runner");
        var b = Frame(f, 1, .92f, .11f, .05f, .39f, .4f, .09f, .17f, .2f, .12f, .27f, .09f, .27f);
        var rotorL = f.Joint(b.chest, V(-.1f, -.02f, -.3f), AlongZ); var rotorR = f.Joint(b.chest, V(.1f, -.02f, -.3f), AlongZ);
        var antenna = Chain(f, b.head, V(-.228f, .13f, -.03f), 3, -.07f);

        // pelvis and belt
        f.On(b.hips).Loft(black, default, 3, null, S(-.11f, .085f, .085f), S(-.05f, .165f, .12f), S(.04f, .165f, .115f), S(.08f, .13f, .1f));
        f.Loft(chrome, default, 3, null, S(.04f, .178f, .128f), S(.075f, .178f, .128f));
        f.Box(pink, V(0, .058f, .13f), V(.075f, .05f, .02f), .008f).Box(suit, V(0, -.05f, .11f), V(.1f, .12f, .04f), .02f);
        foreach (float x in new[] { -1f, 1f }) f.Box(black, V(x * .185f, .01f, -.02f), V(.055f, .11f, .12f), .018f).Box(x < 0 ? orange : suit, V(x * .216f, .035f, -.02f), V(.012f, .03f, .09f), .004f);
        // bellows waist
        f.Sleeve(rubber, b.hips, b.spine, V(0, .01f), .112f, .14f, 4, Vector3.up);
        f.Sleeve(rubber, b.spine, b.chest, V(0, -.02f), .118f, .13f, 3, Vector3.up);
        f.On(b.spine).Loft(black, V(0, .02f, .09f), 3.5f, null, S(-.05f, .05f, .025f), S(.01f, .085f, .042f), S(.07f, .065f, .03f));
        f.Box(acid, V(0, .02f, .134f), V(.05f, .01f, .004f), .001f);

        // chest armour
        f.On(b.chest).Loft(suit, default, 3.2f, null, S(-.09f, .145f, .11f), S(-.04f, .19f, .135f, .005f), S(.09f, .235f, .155f, .012f), S(.16f, .222f, .13f), S(.2f, .14f, .09f, -.01f));
        f.Loft(black, V(0, .02f, .125f), 4, null, S(-.075f, .07f, .025f), S(-.02f, .13f, .045f), S(.085f, .15f, .042f), S(.115f, .1f, .022f));
        f.Box(acid, V(0, .07f, .17f), V(.17f, .012f, .006f), .002f).Box(pink, V(-.09f, -.015f, .167f), V(.045f, .045f, .01f), .003f);
        f.Loft(chrome, V(0, .175f), 2.6f, null, S(-.02f, .185f, .128f), S(.015f, .17f, .118f), S(.032f, .12f, .09f));
        for (int i = 0; i < 4; i++) f.Box(rubber, V(.075f + i * .016f, -.02f, .166f), V(.007f, .05f, .012f), .002f, Rot(0, 0, -18));
        Bolts(f, chrome, .016f, V(-.125f, .085f, .163f), V(.125f, .085f, .163f), V(-.105f, -.045f, .158f), V(.105f, -.045f, .158f));
        f.Text(V(.05f, .015f, .175f), Rot(0, 180), "07", .065f, Bone, wide);
        foreach (float x in new[] { -1f, 1f }) f.Tube(pink, .016f, V(x * .13f, -.06f, .13f), V(x * .17f, .1f, .15f), V(x * .15f, .2f, .02f), V(x * .13f, .16f, -.14f));

        // turbine pack
        f.Loft(black, V(0, -.02f, -.2f), 5, null, S(-.17f, .14f, .055f), S(-.11f, .2f, .085f), S(.11f, .2f, .09f), S(.175f, .14f, .06f));
        f.Box(suit, V(0, .16f, -.22f), V(.3f, .09f, .13f), .035f).Box(orange, V(0, -.175f, -.22f), V(.3f, .045f, .12f), .015f);
        foreach (float x in new[] { -.1f, .1f })
        {
            f.Ring(chrome, V(x, -.02f, -.29f), AlongZ, .08f, .019f, 28).Ring(Lit(Pink, 3), V(x, -.02f, -.306f), AlongZ, .064f, .005f, 28);
            f.Cyl(Lit(Orng, 1.6f), V(x, -.02f, -.278f), AlongZ, .06f, .012f);
            f.Box(acid, V(x * 1.78f, 0, -.268f), V(.014f, .24f, .01f), .003f);
            f.Lathe(chrome, V(x * 1.4f, -.2f, -.21f), Quaternion.identity, 16, false, Vector3.one, R(.05f, -.07f), R(.035f, -.02f), R(.045f, .02f));
        }
        f.Text(V(0, .162f, -.287f), Quaternion.identity, "KAIROS", .036f, Ink, wide);
        f.Text(V(0, .095f, -.293f), Quaternion.identity, "07", .045f, Bone, dot);
        f.On(rotorL); Rotor(f, chrome, 9, .014f, .058f, .022f); f.Ball(pink, default, Vector3.one * .032f, 10);
        f.On(rotorR); Rotor(f, chrome, 9, .014f, .058f, .022f); f.Ball(pink, default, Vector3.one * .032f, 10);

        // neck and sealed helmet
        f.Sleeve(rubber, b.chest, b.neck, V(0, .01f), .095f, .11f, 3, Vector3.up);
        f.On(b.neck).Ring(chrome, V(0, .05f), Quaternion.identity, .108f, .02f, 28);
        var helm = V(0, .085f);
        f.On(b.head).Lathe(chrome, helm, Quaternion.identity, 40, true, Vector3.one, R(.07f, -.18f), R(.14f, -.15f), R(.19f, -.09f), R(.207f, -.035f));
        f.Lathe(black, helm, Quaternion.identity, 40, false, Vector3.one, R(.207f, -.035f), R(.196f, -.03f), R(.196f, .045f), R(.208f, .052f));
        f.Lathe(chrome, helm, Quaternion.identity, 40, true, Vector3.one, R(.208f, .052f), R(.205f, .09f), R(.18f, .145f), R(.12f, .188f), R(0, .205f));
        f.Ring(black, helm + V(0, .1f), Quaternion.identity, .202f, .003f, 40).Ring(black, helm + V(0, -.095f), Quaternion.identity, .186f, .003f, 40);
        var line = new Vector3[6];
        for (int i = 0; i < line.Length; i++) { float a = (-10 + i * 11) * Mathf.Deg2Rad; line[i] = helm + V(Mathf.Sin(a) * .2f, .008f, Mathf.Cos(a) * .2f); }
        f.Tube(Lit(new Color(1f, .1f, .2f), 4), .005f, line);
        for (int i = 0; i < 3; i++) f.Ring(Lit(Viol, 3), helm + V(-.07f + i * .028f, .008f, .19f - i * .002f), AlongZ, .012f, .003f, 14);
        for (int i = 0; i < 4; i++) foreach (float s in new[] { -1f, 1f }) f.Box(black, helm + V(s * (.06f + i * .022f), -.1f, .17f - i * .012f), V(.009f, .06f, .02f), .002f, Rot(0, s * (20 + i * 9), s * 18));
        f.Box(pink, helm + V(0, .207f, -.02f), V(.1f, .025f, .06f), .006f);
        f.Box(black, helm + V(0, .14f, .155f), V(.08f, .025f, .03f), .008f).Box(Lit(Bone, 4), helm + V(0, .14f, .173f), V(.05f, .012f, .004f), .001f);
        f.Tube(rubber, .009f, helm + V(.2f, -.03f, .02f), helm + V(.16f, -.11f, .15f), helm + V(.06f, -.13f, .18f));
        for (int s = -1; s <= 1; s += 2)
        {
            var ear = helm + V(s * .208f, 0, -.01f);
            f.Cyl(black, ear, AlongX, .075f, .05f, 8).Ring(chrome, ear + V(s * .028f, 0), AlongX, .045f, .009f, 24).Ball(Lit(Viol, 2), ear + V(s * .02f, 0), V(.05f, .05f, .05f), 14);
        }
        f.Hose(chrome, .009f, .005f, (antenna[0], default), (antenna[1], default), (antenna[2], default), (antenna[2], V(0, .07f)));
        f.On(antenna[2]).Ball(Lit(Pink, 4), V(0, .075f), Vector3.one * .028f, 8);
        f.Hose(pink, .013f, .013f, (b.chest, V(-.15f, .11f, -.25f)), (b.chest, V(-.28f, .24f, -.2f)), (b.neck, V(-.25f, .1f, -.08f)), (b.head, V(-.2f, .06f)));
        f.Hose(black, .02f, .02f, (b.chest, V(.16f, .1f, -.27f)), (b.chest, V(.24f, .22f, -.24f)), (b.neck, V(.12f, .09f, -.14f)), (b.head, V(.07f, -.02f, -.15f)));

        // arms
        var cuff = new (Transform s, Transform e, Transform h, float x)[] { (b.shoulderL, b.elbowL, b.handL, -1), (b.shoulderR, b.elbowR, b.handR, 1) };
        foreach (var (sh, el, hand, x) in cuff)
        {
            f.On(sh).Ball(rubber, default, Vector3.one * .12f, 16);
            f.Loft(chrome, V(x * .012f, 0), 2.6f, Rot(0, 0, -x * 14), S(-.05f, .07f, .1f), S(.02f, .083f, .105f), S(.072f, .045f, .07f));
            f.Box(pink, V(x * .052f, .055f), V(.03f, .022f, .12f), .008f, Rot(0, 0, -x * 34));
            f.Loft(suit, default, 2.4f, null, S(-.23f, .044f, .048f), S(-.13f, .06f, .064f), S(-.05f, .052f, .056f));
            f.Ring(pink, V(0, -.16f), Quaternion.identity, .056f, .009f, 24);
            f.Sleeve(rubber, sh, el, default, .045f, .12f, 3);
            f.On(el).Cyl(black, V(x * .048f, 0), AlongX, .032f, .02f, 12);
            f.Loft(suit, default, 3, null, S(-.245f, .046f, .05f), S(-.17f, .062f, .07f), S(-.05f, .046f, .05f));
            f.Box(black, V(x * .058f, -.14f), V(.022f, .14f, .07f), .008f).Box(acid, V(x * .071f, -.14f), V(.004f, .11f, .012f), .001f);
            f.On(hand).Ring(chrome, V(0, -.005f), Quaternion.identity, .042f, .012f, 20).Box(rubber, V(0, -.05f), V(.075f, .08f, .055f), .022f).Box(black, V(x * .034f, -.045f), V(.02f, .055f, .05f), .008f);
        }
        var fingers = Fingers(f, b.handL, .085f, 3, rubber, chrome);

        // the NS-4 rod, held along the right hand
        f.On(b.handR);
        for (int i = 0; i < 3; i++) f.Box(rubber, V(0, -.07f - i * .022f, .028f), V(.085f, .018f, .028f), .008f);
        f.Box(black, V(0, -.06f, .0f), V(.05f, .12f, .065f), .016f, Rot(16));
        f.Box(black, V(0, .03f, .07f), V(.075f, .095f, .28f), .025f).Box(chrome, V(0, .085f, .05f), V(.05f, .03f, .18f), .01f).Box(chrome, V(0, .015f, -.09f), V(.055f, .07f, .09f), .02f);
        f.Box(acid, V(.042f, .045f, .07f), V(.006f, .012f, .22f), .001f).Box(acid, V(-.042f, .045f, .07f), V(.006f, .012f, .22f), .001f);
        f.Cyl(Lit(Acid, 2.5f), V(0, -.035f, .13f), AlongZ, .024f, .09f, 10).Box(pink, V(0, .115f, .12f), V(.016f, .035f, .016f), .004f);
        f.Cyl(chrome, V(0, .03f, .28f), AlongZ, .028f, .18f);
        for (int i = 0; i < 3; i++) f.Ring(Lit(Viol, 3), V(0, .03f, .235f + i * .045f), AlongZ, .043f, .008f, 22);
        f.Ball(Lit(Pink, 4), V(0, .03f, .385f), Vector3.one * .05f, 12);
        f.Text(V(.046f, .012f, .07f), Rot(0, -90), "NS-4", .03f, Bone, wide);
        f.Hose(pink, .011f, .011f, (b.chest, V(.13f, -.09f, -.28f)), (b.shoulderR, V(.1f, -.1f, -.08f)), (b.elbowR, V(.085f, -.05f, -.05f)), (b.handR, V(.02f, .02f, -.13f)));

        // legs
        foreach (var (thigh, shin, foot, x) in new[] { (b.thighL, b.shinL, b.footL, -1f), (b.thighR, b.shinR, b.footR, 1f) })
        {
            f.On(thigh).Ball(chrome, default, Vector3.one * .13f, 16);
            f.Loft(suit, default, 2.7f, null, S(-.34f, .055f, .062f), S(-.24f, .072f, .083f), S(-.11f, .085f, .097f, .004f), S(-.03f, .07f, .08f));
            f.Box(black, V(x * .082f, -.16f), V(.025f, .17f, .09f), .01f).Box(x < 0 ? pink : orange, V(x * .096f, -.14f), V(.006f, .09f, .03f), .002f);
            f.Sleeve(rubber, thigh, shin, default, .056f, .14f, 4);
            f.On(shin).Cyl(black, default, AlongX, .05f, .15f).Box(pink, V(0, .0f, .075f), V(.09f, .115f, .04f), .018f);
            f.Loft(suit, default, 3, null, S(-.37f, .048f, .053f), S(-.3f, .058f, .064f), S(-.13f, .079f, .09f, -.012f), S(-.05f, .062f, .068f));
            f.Box(black, V(0, -.17f, -.092f), V(.075f, .19f, .03f), .012f).Box(acid, V(0, -.19f, .072f), V(.012f, .15f, .006f), .002f);
            f.Tube(chrome, .012f, V(x * .058f, -.02f, -.045f), V(x * .075f, -.2f, -.05f), V(x * .055f, -.37f, -.04f));
            f.On(foot).Ring(chrome, V(0, .005f), Quaternion.identity, .058f, .018f, 20);
            f.Loft(rubber, V(0, -.035f, .035f), 4, null, S(-.045f, .08f, .14f), S(.0f, .078f, .132f), S(.045f, .062f, .082f, -.035f));
            f.Box(acid, V(0, -.076f, .035f), V(.172f, .012f, .27f), .004f).Box(orange, V(0, -.04f, .165f), V(.1f, .05f, .035f), .012f).Box(black, V(0, -.02f, -.1f), V(.09f, .07f, .03f), .01f);
        }

        var go = f.Build("Runner");
        var rig = go.AddComponent<Rig>();
        Legs(rig, b, .39f, .4f, .092f, .13f);
        rig.kicker = rig.legs[1];
        rig.stride = 1.05f; rig.lift = .24f;
        rig.spin.Add((rotorL, 500)); rig.spin.Add((rotorR, -500));
        var rest = Rest(antenna); float curl = 20;
        rig.pose = dt =>
        {
            Carry(rig, b, 3);
            var aim = Rot(rig.aim);
            float recoil = rig.recoil.x;
            Reach(rig, b, true, V(-.015f, -.075f) + aim * V(0, .02f, .34f - recoil * .2f), V(.7f, -1, -.4f));
            b.handR.rotation = rig.transform.rotation * Rot(rig.aim - recoil * 26);

            float swing = -Mathf.Cos(rig.phase * Mathf.PI * 2);
            var off = V(-.07f, -.51f, .04f + Mathf.Sin(rig.t * 1.7f) * .012f);
            off = Vector3.Lerp(off, V(-.1f, -.34f + Mathf.Abs(swing) * .05f, .06f + swing * .26f), rig.move);
            off = Vector3.Lerp(off, V(-.3f, -.3f, -.08f), rig.air);
            if (rig.toss > 0)
            {
                float u = 1 - rig.toss;
                var throwing = Vector3.Lerp(V(-.18f, .12f, -.26f), V(.04f, .08f, .5f), Mathf.SmoothStep(0, 1, u * 1.7f));
                off = Vector3.Lerp(off, throwing, Mathf.Sin(Mathf.PI * Mathf.Sqrt(u)));
            }
            if (rig.kick > 0) off = Vector3.Lerp(off, V(-.36f, -.2f, -.2f), Mathf.Sin(Mathf.PI * (1 - rig.kick)));
            Reach(rig, b, false, off, V(-.5f, -.2f, -1));
            b.handL.localRotation = Rot(-12 - rig.move * 10, 0, 0);
            curl = Mathf.Lerp(curl, 18 + rig.move * 35 - rig.air * 14 - rig.toss * 30 + Mathf.Sin(rig.t * 1.3f) * 6, dt * 8);
            Curl(fingers, curl);

            Flex(antenna, rest, rig.t, 3 + rig.move * 6, 7, -rig.local.z * 2.5f - rig.land.v * 4 - rig.recoil.v * .6f, rig.local.x * 2.5f);
        };
        return go;
    }

    // ---------- creatures ----------
    GameObject BuildEnemy(EnemyType t)
    {
        GameObject go = t == EnemyType.Mite ? BuildMite(t) : t == EnemyType.Drifter ? BuildDrifter(t) : t == EnemyType.Popper ? BuildPopper(t)
            : t == EnemyType.Spitter ? BuildSpitter(t) : t == EnemyType.Warden ? BuildWarden(t) : BuildWalker(t);
        go.GetComponent<Rig>().seed = UnityEngine.Random.value * 20;
        return go;
    }

    GameObject BuildMite(EnemyType t)
    {
        var shell = Paint(t.color, 0, .55f, .7f); var black = Black; var chrome = Chrome(new Color(.55f, .55f, .62f)); var eye = Lit(Pink, 5);
        var f = Forge.Skeleton(t.name);
        var body = f.Joint(null, V(0, .28f));
        var head = f.Joint(body, V(0, -.01f, .21f));
        var jawL = f.Joint(head, V(-.075f, -.035f, .08f)); var jawR = f.Joint(head, V(.075f, -.035f, .08f));
        var tail = f.Joint(body, V(0, .02f, -.17f));
        var feelerL = Chain(f, head, V(-.06f, .06f, .06f), 3, .09f, Rot(-130, -18)); var feelerR = Chain(f, head, V(.06f, .06f, .06f), 3, .09f, Rot(-130, 18));
        var legs = new List<(Transform hip, Transform knee, float x, float z, float offset)>();
        for (int i = 0; i < 6; i++)
        {
            float x = i % 2 == 0 ? -1 : 1, z = (i / 2 - 1) * .15f;
            var hip = f.Joint(body, V(x * .15f, -.01f, z)); var knee = f.Joint(hip, V(0, -.21f));
            legs.Add((hip, knee, x, z, (i + i / 2) % 2 * .5f));
        }

        f.On(body).Loft(black, default, 2.8f, null, S(-.09f, .12f, .19f), S(-.03f, .19f, .25f), S(.05f, .17f, .23f), S(.09f, .09f, .15f));
        f.Loft(shell, V(0, .06f, -.02f), 2.4f, null, S(0, .165f, .19f), S(.045f, .13f, .16f), S(.075f, .05f, .09f));
        for (int i = 0; i < 4; i++) f.Box(chrome, V(0, .135f - Mathf.Abs(i - 1.5f) * .008f, -.11f + i * .062f), V(.07f, .014f, .022f), .005f);
        foreach (float x in new[] { -1f, 1f }) { f.Box(Lit(Pink, 3), V(x * .178f, .005f), V(.008f, .016f, .26f), .002f); Bolts(f, chrome, .03f, V(x * .15f, .065f, .09f), V(x * .15f, .065f, -.1f)); }
        f.Text(V(0, .146f, -.02f), AlongZ, "M-30", .045f, Bone, dot);
        f.On(head).Loft(shell, default, 2.6f, null, S(-.07f, .07f, .06f), S(-.01f, .11f, .095f, .01f), S(.055f, .08f, .07f));
        f.Box(black, V(0, .005f, .09f), V(.17f, .06f, .04f), .018f);
        for (int i = -2; i <= 2; i++) f.Ball(eye, V(i * .033f, .012f + (i % 2) * .016f, .112f), Vector3.one * (i == 0 ? .034f : .024f), 10);
        foreach (var (jaw, x) in new[] { (jawL, -1f), (jawR, 1f) })
            f.On(jaw).Ball(black, default, Vector3.one * .04f, 8).Tube(chrome, .016f, default, V(x * .045f, -.015f, .075f), V(-x * .01f, -.035f, .15f)).Ball(eye, V(-x * .01f, -.035f, .15f), Vector3.one * .018f, 8);
        f.On(tail).Loft(black, V(0, 0, -.1f), 2.2f, AlongZ, S(-.14f, .05f, .04f), S(-.07f, .13f, .09f), S(.03f, .145f, .1f), S(.1f, .1f, .07f));
        for (int i = 0; i < 3; i++) f.Ring(Lit(Orng, 2.5f), V(0, 0, -.06f - i * .055f), AlongZ, .128f - i * .024f, .006f, 24);
        f.Cyl(chrome, V(0, 0, -.25f), AlongZ, .025f, .06f, 8);
        f.Sleeve(Rubber, body, tail, V(0, 0, -.02f), .085f, .08f, 2, Vector3.back);
        foreach (var feeler in new[] { feelerL, feelerR }) f.Hose(chrome, .009f, .004f, (feeler[0], default), (feeler[1], default), (feeler[2], default), (feeler[2], V(0, -.09f)));
        foreach (var (hip, knee, x, z, _) in legs)
        {
            f.On(hip).Ball(shell, default, Vector3.one * .085f, 12).Loft(black, default, 2, null, S(-.19f, .022f, .022f), S(-.1f, .034f, .034f), S(-.02f, .028f, .028f));
            f.Box(shell, V(0, -.1f, .028f), V(.03f, .12f, .016f), .006f);
            f.On(knee).Ball(chrome, default, Vector3.one * .06f, 10).Loft(chrome, default, 2, null, S(-.27f, .004f, .004f), S(-.13f, .022f, .022f), S(-.02f, .026f, .026f));
        }

        var go = f.Build(t.name);
        var rig = go.AddComponent<Rig>();
        foreach (var (hip, knee, x, z, offset) in legs)
            rig.legs.Add(new Limb { upper = hip, lower = knee, l1 = .21f, l2 = .27f, home = V(x * .42f, .02f, z * 2.1f), pole = V(x * .35f, 1, 0), offset = offset });
        rig.stride = .34f; rig.lift = .13f; rig.duty = .55f;
        Quaternion[] restL = Rest(feelerL), restR = Rest(feelerR);
        rig.pose = dt =>
        {
            float lunge = Mathf.Sin(Mathf.PI * (1 - rig.attack)) * (rig.attack > 0 ? 1 : 0), breathe = Mathf.Sin(rig.t * 3);
            body.localPosition = V(0, .28f + Mathf.Sin(rig.phase * Mathf.PI * 4) * .016f * rig.move + breathe * .007f + rig.land.x * .25f + lunge * .1f, lunge * .22f - rig.flinch.x * .08f);
            body.localRotation = Rot(-lunge * 28 - rig.flinch.x * 20 + rig.lean.x * .4f, Wave(rig.phase) * 5 * rig.move, rig.roll.x * .6f);
            head.localRotation = Rot(rig.aim * .5f + Mathf.Sin(rig.t * 2.3f) * 5, Mathf.Sin(rig.t * 1.1f) * 14 * (1 - rig.move), 0);
            float bite = 9 + Mathf.Max(0, Mathf.Sin(rig.t * 7)) * 14 + lunge * 38;
            jawL.localRotation = Rot(0, -bite); jawR.localRotation = Rot(0, bite);
            tail.localRotation = Rot(breathe * 5 - rig.lean.x * .5f + lunge * 25, Wave(rig.phase + .25f) * 11 * rig.move, 0);
            Flex(feelerL, restL, rig.t, 9, 6, rig.local.z * 3, 0); Flex(feelerR, restR, rig.t + 1.4f, 9, 6, rig.local.z * 3, 0);
        };
        return go;
    }

    GameObject BuildDrifter(EnemyType t)
    {
        var shell = Chrome(t.color); var black = Black; var chrome = Chrome(new Color(.6f, .6f, .68f));
        var f = Forge.Skeleton(t.name);
        var core = f.Joint(null, V(0, .55f));
        var bell = f.Joint(core, V(0, .03f));
        var eye = f.Joint(core, V(0, .02f, .3f));
        var fins = new Transform[4];
        for (int i = 0; i < 4; i++) fins[i] = f.Joint(core, Rot(0, i * 90 + 45) * V(0, .02f, .38f), Rot(0, i * 90 + 45));
        var tails = new Transform[6][];
        for (int i = 0; i < 6; i++) tails[i] = Chain(f, core, Rot(0, i * 60 + 30) * V(0, -.08f, .2f), 5, .13f, Rot(0, i * 60 + 30));

        f.On(bell).Lathe(shell, default, Quaternion.identity, 40, true, Vector3.one, R(.34f, -.03f), R(.43f, .025f), R(.37f, .17f), R(.23f, .28f), R(0, .32f));
        f.Ring(Lit(Pink, 3), V(0, .005f), Quaternion.identity, .405f, .016f);
        for (int i = 0; i < 8; i++) { var r = Rot(0, i * 45); f.Tube(black, .012f, r * V(0, .318f, .02f), r * V(0, .275f, .24f), r * V(0, .17f, .38f), r * V(0, .03f, .43f)); }
        for (int i = 0; i < 16; i++) f.Ball(Lit(i % 2 == 0 ? Acid : Viol, 3), Rot(0, i * 22.5f + 11) * V(0, .09f, .39f), Vector3.one * .022f, 8);
        f.Cyl(chrome, V(0, .31f), Quaternion.identity, .07f, .05f, 12).Ball(Lit(Acid, 3), V(0, .345f), V(.08f, .05f, .08f), 12);
        f.On(core).Lathe(black, default, Quaternion.identity, 32, false, Vector3.one, R(0, -.17f), R(.16f, -.15f), R(.2f, -.09f), R(.34f, 0));
        f.Ring(chrome, V(0, -.1f), Quaternion.identity, .2f, .025f);
        f.On(eye).Cyl(chrome, default, AlongZ, .125f, .09f).Cyl(black, V(0, 0, .035f), AlongZ, .1f, .04f).Ring(Lit(Orng, 3), V(0, 0, .058f), AlongZ, .082f, .012f);
        f.Ball(Lit(Acid, 3), V(0, 0, .05f), V(.105f, .105f, .07f), 18).Ball(black, V(0, 0, .086f), V(.03f, .07f, .012f), 10);
        for (int i = 0; i < 4; i++) f.On(fins[i]).Loft(shell, V(0, 0, .06f), 2, Rot(100), S(-.05f, .07f, .012f), S(.04f, .05f, .009f), S(.13f, .008f, .004f));
        for (int i = 0; i < 6; i++)
        {
            var c = tails[i];
            f.Hose(black, .032f, .008f, (c[0], default), (c[1], default), (c[2], default), (c[3], default), (c[4], default), (c[4], V(0, -.13f)));
            for (int k = 1; k < 4; k++) f.On(c[k]).Ring(chrome, default, Quaternion.identity, .03f - k * .004f, .009f, 12);
            f.On(c[4]).Ball(Lit(i % 2 == 0 ? Viol : Pink, 4), V(0, -.14f), V(.05f, .085f, .05f), 8);
        }

        var go = f.Build(t.name);
        var rig = go.AddComponent<Rig>();
        var rest = Array.ConvertAll(tails, Rest); var finRest = Rest(fins);
        rig.pose = dt =>
        {
            float pulse = Mathf.Sin(rig.t * 4.2f), hit = rig.flinch.x;
            core.localPosition = V(0, .55f + Mathf.Sin(rig.t * 2.1f) * .06f + pulse * .02f, -rig.recoil.x * .09f);
            core.localRotation = Rot(rig.lean.x * .9f - hit * 30 + rig.attack * 30, Mathf.Sin(rig.t * .8f) * 8, rig.roll.x);
            bell.localScale = new Vector3(1 + pulse * .07f + rig.charge * .12f, 1 - pulse * .1f + rig.charge * .08f, 1 + pulse * .07f + rig.charge * .12f);
            eye.localRotation = Rot(rig.aim, Mathf.Sin(rig.t * 1.7f) * 10 * (1 - rig.charge), 0);
            eye.localScale = Vector3.one * (1 + rig.charge * .35f - rig.recoil.x * .2f);
            for (int i = 0; i < 4; i++) fins[i].localRotation = finRest[i] * Rot(Mathf.Sin(rig.t * 6 + i * 1.6f) * 18);
            for (int i = 0; i < 6; i++)
            {
                var face = Quaternion.Inverse(Rot(0, i * 60 + 30)) * rig.local;
                Flex(tails[i], rest[i], rig.t + i * .7f, 11 - rig.speed, 4.2f, face.z * 5 - pulse * 7 - rig.attack * 30 - rig.charge * 14, -face.x * 5);
            }
        };
        return go;
    }

    GameObject BuildPopper(EnemyType t)
    {
        var body = Paint(t.color, 0, .55f, .65f); var black = Black; var chrome = Chrome(new Color(.6f, .6f, .68f));
        var f = Forge.Skeleton(t.name);
        var core = f.Joint(null, V(0, .35f));
        var iris = f.Joint(core, V(0, 0, .15f));
        var cage = f.Joint(core, default);
        var arms = new Transform[3]; var fans = new Transform[3];
        for (int i = 0; i < 3; i++)
        {
            arms[i] = f.Joint(core, default, Rot(0, i * 120));
            fans[i] = f.Joint(arms[i], V(0, .1f, -.4f));
        }
        var hooks = new[] { Chain(f, core, V(-.08f, -.14f), 3, .08f), Chain(f, core, V(.08f, -.14f), 3, .08f) };

        f.On(core).Ball(black, default, V(.33f, .3f, .33f), 28);
        f.Ring(body, default, AlongZ, .175f, .032f).Ring(body, default, Quaternion.identity, .17f, .022f);
        f.Loft(body, V(0, .11f), 2, null, S(0, .11f, .11f), S(.045f, .08f, .08f), S(.065f, .02f, .02f));
        for (int i = 0; i < 6; i++) f.Box(Lit(Orng, 2.5f), Rot(0, i * 60 + 30) * V(0, -.06f, .158f), V(.04f, .012f, .012f), .003f, Rot(0, i * 60 + 30));
        f.Text(V(0, -.095f, -.162f), Quaternion.identity, "DANGER", .04f, Acid, dot);
        f.On(iris).Ring(chrome, default, AlongZ, .085f, .02f).Ball(Lit(Pink, 5), default, V(.13f, .13f, .07f), 18).Ball(black, V(0, 0, .033f), V(.028f, .075f, .012f), 10);
        f.On(cage).Ring(chrome, default, AlongZ, .29f, .016f).Ring(Lit(Orng, 3), V(0, 0, .02f), AlongZ, .27f, .005f);
        for (int i = 0; i < 8; i++) { var r = Rot(0, 0, i * 45); f.Box(i % 2 == 0 ? body : black, r * V(0, .31f), V(.055f, .05f, .05f), .015f, r); }
        for (int i = 0; i < 3; i++)
        {
            f.On(arms[i]).Tube(chrome, .022f, V(0, 0, -.14f), V(0, .1f, -.26f), V(0, .065f, -.4f)).Ball(body, V(0, .06f, -.4f), V(.085f, .07f, .085f), 14);
            f.Ring(black, V(0, .1f, -.4f), Quaternion.identity, .17f, .012f, 36).Ring(Lit(Acid, 2), V(0, .115f, -.4f), Quaternion.identity, .17f, .004f, 36);
            f.On(fans[i]); Rotor(f, chrome, 3, .02f, .155f, .045f); f.Ball(Lit(Pink, 3), V(0, .015f), Vector3.one * .03f, 8);
        }
        foreach (var hook in hooks)
        {
            f.Hose(black, .016f, .007f, (hook[0], default), (hook[1], default), (hook[2], default), (hook[2], V(0, -.08f)));
            f.On(hook[2]).Tube(chrome, .008f, V(0, -.06f), V(0, -.11f, .025f), V(0, -.09f, .055f));
        }

        var go = f.Build(t.name);
        var rig = go.AddComponent<Rig>();
        for (int i = 0; i < 3; i++) rig.spin.Add((fans[i], 1900 + i * 140));
        var rest = Array.ConvertAll(hooks, Rest); var armRest = Rest(arms);
        rig.pose = dt =>
        {
            float buzz = Mathf.Sin(rig.t * 23) * .008f, near = .5f + .5f * Mathf.Sin(rig.t * (rig.aim != 0 ? 14 : 5));
            core.localPosition = V(0, .35f + Mathf.Sin(rig.t * 3.3f) * .045f + buzz, 0);
            core.localRotation = Rot(rig.lean.x * 1.4f - rig.flinch.x * 40 + rig.aim * .5f, Mathf.Sin(rig.t * 1.4f) * 9, rig.roll.x * 1.6f + rig.flinch.x * 25);
            iris.localScale = Vector3.one * (1 + near * .22f);
            cage.localRotation = Rot(Mathf.Sin(rig.t * 1.9f) * 10, 0, rig.t * (rig.aim != 0 ? 190 : 60));
            for (int i = 0; i < 3; i++) arms[i].localRotation = armRest[i] * Rot(Mathf.Sin(rig.t * 3 + i * 2.1f) * 6 - rig.attack * 25);
            for (int i = 0; i < 2; i++) Flex(hooks[i], rest[i], rig.t + i, 12, 5, rig.local.z * 7, -rig.local.x * 7 + (i == 0 ? -1 : 1) * (8 + rig.attack * 25));
        };
        return go;
    }

    GameObject BuildSpitter(EnemyType t)
    {
        var hide = Paint(t.color, 0, .3f, .78f); var black = Black; var chrome = Chrome(new Color(.55f, .55f, .62f));
        var f = Forge.Skeleton(t.name);
        var body = f.Joint(null, V(0, .56f));
        var head = f.Joint(body, V(0, .03f, .34f));
        var upper = f.Joint(head, V(0, .02f, .06f)); var lower = f.Joint(head, V(0, -.06f, .04f));
        var sac = f.Joint(body, V(0, -.16f, .25f));
        var pods = new Transform[5];
        for (int i = 0; i < 5; i++) pods[i] = f.Joint(body, Rot(0, i * 72 + 36) * V(0, .27f, .2f), Rot(0, i * 72 + 36) * Rot(24));
        var whips = new[] { Chain(f, body, V(-.16f, .14f, -.33f), 5, .11f, Rot(65, 18)), Chain(f, body, V(.16f, .14f, -.33f), 5, .11f, Rot(65, -18)) };
        var legs = new List<(Transform hip, Transform knee, Transform foot, float x, float z, float offset)>();
        for (int i = 0; i < 4; i++)
        {
            float x = i % 2 == 0 ? -1 : 1, z = i < 2 ? 1 : -1;
            var hip = f.Joint(body, V(x * .3f, -.14f, z * .22f)); var knee = f.Joint(hip, V(0, -.3f)); var foot = f.Joint(knee, V(0, -.35f));
            legs.Add((hip, knee, foot, x, z, (i + i / 2) % 2 * .5f));
        }

        f.On(body).Loft(hide, default, 2.3f, null, S(-.26f, .16f, .2f), S(-.16f, .37f, .4f), S(.03f, .43f, .45f), S(.21f, .32f, .34f), S(.33f, .1f, .12f));
        for (int i = 0; i < 3; i++) f.Ring(black, V(0, -.12f + i * .16f), Quaternion.identity, .405f - Mathf.Abs(i - 1) * .045f, .022f, 48);
        for (int i = 0; i < 6; i++) f.Box(chrome, V(0, .32f - i * i * .011f, .1f - i * .1f), V(.07f, .05f, .06f), .016f, Rot(-i * 9));
        foreach (float x in new[] { -.34f, .34f }) f.Tube(Rubber, .035f, V(x, .3f, -.12f), V(x * 1.4f, .14f, -.22f), V(x * 1.3f, -.08f, -.2f), V(x * .9f, -.18f, 0));
        for (int i = 0; i < 5; i++)
        {
            f.On(pods[i]).Lathe(chrome, default, Quaternion.identity, 16, false, Vector3.one, R(.075f, -.04f), R(.05f, .06f), R(.075f, .09f));
            f.Ball(Lit(Acid, 2), V(0, .14f), V(.16f, .2f, .16f), 16).Ball(Lit(new Color(.9f, 1f, .4f), 3), V(.04f, .2f, .04f), Vector3.one * .045f, 8);
        }
        f.On(head).Loft(black, default, 2.4f, AlongZ, S(-.06f, .2f, .17f), S(.06f, .19f, .155f), S(.1f, .15f, .12f));
        foreach (float x in new[] { -.13f, .13f }) { f.Ball(chrome, V(x, .13f, .06f), Vector3.one * .085f, 14).Ball(Lit(Pink, 4), V(x, .14f, .095f), Vector3.one * .048f, 10); }
        f.On(upper).Loft(hide, V(0, .03f, .05f), 2.6f, null, S(-.02f, .15f, .12f), S(.035f, .12f, .1f), S(.065f, .05f, .06f));
        f.On(lower).Loft(hide, V(0, -.035f, .06f), 2.6f, null, S(-.055f, .06f, .06f), S(-.02f, .12f, .11f), S(.015f, .14f, .12f));
        foreach (var (jaw, y, dir) in new[] { (upper, .01f, -1f), (lower, -.02f, 1f) })
        {
            f.On(jaw);
            for (int i = -3; i <= 3; i++) f.Lathe(Paint(Bone, 0, .2f, .7f), V(i * .037f, y + dir * .025f, .165f - i * i * .006f), dir > 0 ? Quaternion.identity : Rot(180), 8, false, Vector3.one, R(.014f, -.03f), R(0, .035f));
        }
        f.On(sac).Ball(Lit(Acid, 1.1f), default, V(.3f, .24f, .26f), 24);
        for (int i = 0; i < 3; i++) f.Ring(black, V(0, 0, .02f), Rot(0, i * 60), .135f, .008f, 28);
        foreach (var w in whips)
        {
            f.Hose(Rubber, .045f, .014f, (w[0], default), (w[1], default), (w[2], default), (w[3], default), (w[4], default), (w[4], V(0, -.11f)));
            f.On(w[4]).Ball(Lit(Acid, 3), V(0, -.12f), V(.07f, .1f, .07f), 10);
        }
        foreach (var (hip, knee, foot, x, z, _) in legs)
        {
            f.On(hip).Ball(chrome, default, Vector3.one * .15f, 16).Loft(hide, default, 2.2f, null, S(-.27f, .045f, .05f), S(-.14f, .085f, .095f), S(-.03f, .065f, .07f));
            f.Sleeve(Rubber, hip, knee, default, .05f, .12f, 3);
            f.On(knee).Cyl(black, default, AlongX, .05f, .11f, 14).Loft(black, default, 2.6f, null, S(-.33f, .025f, .03f), S(-.2f, .05f, .058f), S(-.04f, .042f, .048f));
            f.Tube(chrome, .012f, V(0, -.04f, -.055f), V(0, -.18f, -.075f), V(0, -.32f, -.035f));
            f.On(foot).Ball(chrome, default, Vector3.one * .07f, 12);
            for (int i = -1; i <= 1; i++) f.Tube(black, .022f, default, V(i * .06f, -.02f, .07f), V(i * .1f, -.055f, .13f));
        }

        var go = f.Build(t.name);
        var rig = go.AddComponent<Rig>();
        foreach (var (hip, knee, foot, x, z, offset) in legs)
            rig.legs.Add(new Limb { upper = hip, lower = knee, end = foot, l1 = .3f, l2 = .35f, home = V(x * .6f, .065f, z * .36f), pole = V(x, 1.3f, 0), offset = offset });
        rig.stride = .5f; rig.lift = .17f; rig.duty = .6f;
        var rest = Array.ConvertAll(whips, Rest); var podRest = Rest(pods);
        float open = 6;
        rig.pose = dt =>
        {
            float breathe = Mathf.Sin(rig.t * 2), lunge = rig.attack > 0 ? Mathf.Sin(Mathf.PI * (1 - rig.attack)) : 0;
            body.localPosition = V(0, .56f + Mathf.Abs(Wave(rig.phase)) * .04f * rig.move + breathe * .012f + rig.land.x * .4f - rig.charge * .06f, lunge * .2f - rig.recoil.x * .14f);
            body.localRotation = Rot(rig.lean.x * .5f - rig.charge * 12 + lunge * 16 - rig.flinch.x * 14 - rig.recoil.x * 10, 0, rig.roll.x * .5f + Wave(rig.phase) * 5 * rig.move);
            body.localScale = new Vector3(1 + breathe * .012f, 1 - breathe * .016f, 1 + breathe * .012f);
            head.localRotation = Rot(rig.aim * .7f + Mathf.Sin(rig.t * 1.3f) * 4, Mathf.Sin(rig.t * .9f) * 12 * (1 - rig.charge), 0);
            open = Mathf.Lerp(open, 6 + rig.charge * 26 + lunge * 32 + Mathf.Max(0, rig.recoil.x) * 60, dt * 14);
            upper.localRotation = Rot(-open * .6f); lower.localRotation = Rot(open);
            sac.localScale = Vector3.one * (1 + Mathf.Sin(rig.t * 5) * .06f + rig.charge * .55f - rig.recoil.x * .3f);
            for (int i = 0; i < 5; i++) { pods[i].localRotation = podRest[i] * Rot(Mathf.Sin(rig.t * 3 + i * 1.3f) * 7 - rig.lean.x, 0, Mathf.Cos(rig.t * 2.4f + i) * 7); pods[i].localScale = Vector3.one * (1 + Mathf.Sin(rig.t * 4 + i * 2) * .05f); }
            for (int i = 0; i < 2; i++) Flex(whips[i], rest[i], rig.t + i * 2, 13, 3.5f, -rig.local.z * 3 + rig.charge * 16, rig.local.x * 3);
        };
        return go;
    }

    // scavver, welder and golem
    GameObject BuildWalker(EnemyType t)
    {
        bool welder = t == EnemyType.Welder, golem = t == EnemyType.Golem, scav = !welder && !golem;
        var black = Black; var chrome = Chrome(new Color(.55f, .55f, .62f)); var body = Paint(t.color, 0, .55f, .62f); var rubber = Rubber; var bone = Paint(Bone, 0, .2f, .5f);
        var eye = Lit(golem ? Orng : welder ? Acid : Pink, 5);
        float s = t.size, h = t.height, limb = golem ? 1.35f : welder ? 1.15f : .8f, arm = h * (golem ? .2f : .18f);
        var f = Forge.Skeleton(t.name);
        var b = Frame(f, h / 1.7f, h * .46f, s * .5f, h * .03f, h * .2f, h * .2f, h * .07f, h * .11f, h * .15f, h * .06f, s * (golem ? 1.15f : 1.05f), h * .09f, arm);
        var core = golem ? f.Joint(b.chest, V(0, 0, s * .45f)) : null;
        var cape = scav ? new[] { Chain(f, b.chest, V(-s * .42f, h * .1f, -s * .72f), 4, h * .11f, Rot(6)), Chain(f, b.chest, V(s * .42f, h * .1f, -s * .72f), 4, h * .11f, Rot(6)) } : null;
        var feeler = scav ? Chain(f, b.chest, V(s * .5f, h * .16f, -s * .75f), 4, -h * .09f, Rot(-8)) : null;

        // trunk
        f.On(b.hips).Loft(black, default, 3, null, S(-h * .07f, s * .35f, s * .3f), S(-h * .02f, s * .62f, s * .45f), S(h * .04f, s * .55f, s * .4f));
        f.Loft(chrome, default, 3, null, S(h * .015f, s * .66f, s * .48f), S(h * .035f, s * .66f, s * .48f));
        f.Box(body, V(0, -h * .03f, s * .46f), V(s * .4f, h * .08f, s * .12f), s * .04f);
        f.Sleeve(rubber, b.hips, b.spine, V(0, h * .01f), s * .38f, h * .1f, 4, Vector3.up);
        f.Sleeve(rubber, b.spine, b.chest, V(0, -h * .02f), s * .42f, h * .08f, 3, Vector3.up);
        float wide_ = golem ? 1.18f : scav ? .85f : 1;
        f.On(b.chest).Loft(body, default, 3.4f, null, S(-h * .07f, s * .52f * wide_, s * .4f), S(-h * .03f, s * .74f * wide_, s * .55f), S(h * .07f, s * .9f * wide_, s * .66f), S(h * .12f, s * .75f * wide_, s * .5f), S(h * .14f, s * .35f, s * .3f));
        f.Loft(black, V(0, h * .02f, s * .5f), 4, null, S(-h * .06f, s * .32f, s * .1f), S(-h * .02f, s * .5f, s * .18f), S(h * .06f, s * .52f, s * .18f), S(h * .08f, s * .36f, s * .1f));
        Bolts(f, chrome, s * .1f, V(-s * .62f, h * .08f, s * .55f), V(s * .62f, h * .08f, s * .55f), V(-s * .5f, -h * .03f, s * .5f), V(s * .5f, -h * .03f, s * .5f));
        f.Text(V(0, h * .03f, -s * .68f), Quaternion.identity, welder ? "W-02" : golem ? "SLAG" : "09", s * .27f, Bone, wide);
        f.Sleeve(rubber, b.chest, b.neck, V(0, -h * .01f), s * .24f, h * .07f, 3, Vector3.up);

        // head
        f.On(b.head);
        if (scav)
        {
            f.Loft(black, default, 2.2f, null, S(-h * .05f, s * .28f, s * .3f), S(0, s * .44f, s * .46f), S(h * .055f, s * .36f, s * .4f), S(h * .075f, s * .12f, s * .2f));
            f.Loft(body, V(0, h * .005f, -s * .08f), 2.4f, null, S(-h * .01f, s * .52f, s * .5f), S(h * .06f, s * .44f, s * .48f), S(h * .095f, s * .1f, s * .22f, -s * .08f));
            f.Box(body, V(0, h * .068f, s * .36f), V(s * .62f, h * .018f, s * .32f), s * .03f, Rot(12));
            foreach (var (x, y, r) in new[] { (-.17f, .0f, .24f), (.16f, .012f, .17f), (.04f, -.022f, .11f) })
                f.Cyl(chrome, V(s * x, h * y, s * .45f), AlongZ, s * r * .5f, s * .12f, 16).Ball(eye, V(s * x, h * y, s * .52f), Vector3.one * s * r * .65f, 12);
            f.Tube(rubber, s * .07f, V(-s * .2f, -h * .03f, s * .35f), V(-s * .5f, -h * .06f, s * .15f), V(-s * .42f, -h * .09f, -s * .3f));
        }
        else if (welder)
        {
            f.Ball(chrome, default, V(s * .8f, s * .8f, s * .8f), 24);
            f.Loft(body, V(0, 0, s * .2f), 3.2f, null, S(-h * .07f, s * .25f, s * .2f, s * .06f), S(-h * .02f, s * .44f, s * .34f), S(h * .065f, s * .42f, s * .32f), S(h * .085f, s * .2f, s * .18f));
            f.Box(black, V(0, h * .012f, s * .53f), V(s * .6f, h * .045f, s * .08f), s * .025f).Box(eye, V(0, h * .012f, s * .575f), V(s * .5f, h * .014f, s * .02f), .003f);
            foreach (float x in new[] { -.46f, .46f }) f.Cyl(black, V(s * x, h * .03f, s * .18f), AlongX, s * .12f, s * .1f, 12).Ring(chrome, V(s * x * 1.12f, h * .03f, s * .18f), AlongX, s * .07f, s * .02f, 16);
            f.Lathe(Lit(Orng, 3), V(0, h * .098f), Quaternion.identity, 14, false, Vector3.one, R(s * .1f, -h * .008f), R(s * .1f, h * .008f), R(0, h * .022f));
        }
        else
        {
            f.Loft(black, default, 3, null, S(-h * .04f, s * .28f, s * .28f), S(h * .02f, s * .36f, s * .34f), S(h * .06f, s * .22f, s * .24f));
            f.Box(eye, V(0, h * .012f, s * .36f), V(s * .42f, h * .018f, s * .03f), .004f);
            foreach (float x in new[] { -1f, 1f }) f.Tube(chrome, s * .06f, V(x * s * .28f, h * .04f, 0), V(x * s * .55f, h * .09f, s * .05f), V(x * s * .48f, h * .15f, s * .22f));
            f.Box(body, V(0, -h * .03f, s * .24f), V(s * .5f, h * .035f, s * .2f), s * .05f);
        }

        // shoulders, arms and hands
        foreach (var (sh, el, hand, x) in new[] { (b.shoulderL, b.elbowL, b.handL, -1f), (b.shoulderR, b.elbowR, b.handR, 1f) })
        {
            f.On(sh).Ball(rubber, default, Vector3.one * s * .5f * limb, 16);
            float pad = golem ? 1.5f : welder ? 1.1f : .85f;
            f.Loft(x < 0 ? body : black, V(x * s * .12f, h * .012f), golem ? 3 : 2.6f, Rot(0, 0, -x * 16), S(-h * .035f, s * .3f * pad, s * .4f * pad), S(h * .025f, s * .36f * pad, s * .42f * pad), S(h * .06f * pad, s * .16f * pad, s * .24f * pad));
            f.Box(bone, V(x * s * .2f, h * .068f * pad), V(s * .3f, s * .05f, s * .5f), .008f, Rot(0, 0, -x * 26));
            if (golem) for (int i = 0; i < 3; i++) f.Lathe(chrome, V(x * s * (.12f + i * .17f), h * (.095f - i * .022f), -s * .08f * i), Rot(0, 0, -x * (15 + i * 22)), 8, false, Vector3.one, R(s * .09f, -s * .08f), R(0, s * .25f));
            f.Loft(black, default, 2.4f, null, S(-arm * .9f, s * .13f * limb, s * .14f * limb), S(-arm * .5f, s * .19f * limb, s * .2f * limb), S(-arm * .15f, s * .14f * limb, s * .15f * limb));
            f.Tube(chrome, s * .035f, V(x * s * .2f * limb, -arm * .2f), V(x * s * .26f * limb, -arm * .55f, -s * .08f), V(x * s * .18f * limb, -arm * .95f));
            f.Sleeve(rubber, sh, el, default, s * .15f * limb, arm * .34f, 3);
            f.On(el).Cyl(chrome, default, AlongX, s * .14f * limb, s * .42f * limb, 14);
            f.Loft(body, default, golem ? 3 : 3.6f, null, S(-arm * .97f, s * .2f * limb, s * .2f * limb), S(-arm * .62f, s * .27f * limb, s * .28f * limb), S(-arm * .15f, s * .15f * limb, s * .16f * limb));
            f.Box(eye, V(x * s * .285f * limb, -arm * .6f), V(s * .02f, arm * .34f, s * .06f), .003f);
        }

        // left hand: claw, wrench grip or slag fist
        f.On(b.handL).Box(black, V(0, -s * .12f), Vector3.one * s * (golem ? .55f : .32f), s * .1f);
        var fingers = Fingers(f, b.handL, s * (golem ? .5f : welder ? .34f : .3f), golem ? 4 : 3, golem ? body : black, chrome);

        // right hand: weapon
        f.On(b.handR).Box(black, V(0, -s * .05f), V(s * .34f, s * .34f, s * .34f), s * .1f);
        if (scav)
        {
            f.Box(black, V(0, 0, s * .5f), V(s * .24f, s * .28f, s * 1.3f), s * .06f).Box(body, V(0, s * .17f, s * .35f), V(s * .18f, s * .1f, s * .7f), s * .03f);
            f.Cyl(chrome, V(0, 0, s * 1.4f), AlongZ, s * .07f, s * .8f, 12).Box(chrome, V(0, -s * .2f, s * .55f), V(s * .12f, s * .28f, s * .2f), s * .04f);
            for (int i = 0; i < 4; i++) f.Ring(Lit(Viol, 2.5f), V(0, 0, s * (1.15f + i * .17f)), AlongZ, s * .12f, s * .022f, 16);
            f.Cyl(black, V(0, s * .29f, s * .4f), AlongZ, s * .09f, s * .4f, 12).Ball(eye, V(0, s * .29f, s * .62f), Vector3.one * s * .12f, 8);
        }
        else if (welder)
        {
            f.Cyl(black, V(0, 0, s * .4f), AlongZ, s * .2f, s * .7f, 16).Cyl(chrome, V(0, 0, s * .95f), AlongZ, s * .11f, s * .5f, 16);
            f.Lathe(chrome, V(0, 0, s * 1.3f), AlongZ, 16, false, Vector3.one, R(s * .12f, -s * .1f), R(s * .2f, s * .14f));
            f.Ball(Lit(Orng, 4), V(0, 0, s * 1.4f), V(s * .2f, s * .2f, s * .34f), 12);
            for (int i = 0; i < 3; i++) f.Ring(Lit(Orng, 2.5f), V(0, 0, s * (.55f + i * .22f)), AlongZ, s * .21f, s * .025f, 18);
        }
        else
        {
            f.Box(black, V(0, s * .05f, s * .5f), V(s * .8f, s * .7f, s * .9f), s * .16f);
            for (int i = 0; i < 6; i++)
            {
                var at = V((i % 3 - 1) * s * .24f, s * (.19f - i / 3 * .28f), s * .98f);
                f.Cyl(chrome, at, AlongZ, s * .11f, s * .14f, 14).Ring(Lit(Orng, 3), at + V(0, 0, s * .075f), AlongZ, s * .07f, s * .018f, 14);
            }
            f.Box(body, V(0, s * .46f, s * .45f), V(s * .5f, s * .14f, s * .7f), s * .05f);
        }

        // extras
        if (welder)
        {
            foreach (float x in new[] { -.42f, .42f })
            {
                f.On(b.chest).Lathe(Paint(Orng, 0, .5f, .72f), V(x * s, -h * .01f, -s * .9f), Quaternion.identity, 20, true, Vector3.one, R(0, -h * .17f), R(s * .24f, -h * .15f), R(s * .28f, -h * .1f), R(s * .28f, h * .09f), R(s * .2f, h * .13f), R(0, h * .15f));
                f.Ring(black, V(x * s, h * .05f, -s * .9f), Quaternion.identity, s * .29f, s * .04f).Ring(black, V(x * s, -h * .07f, -s * .9f), Quaternion.identity, s * .29f, s * .04f);
                f.Cyl(chrome, V(x * s, h * .17f, -s * .9f), Quaternion.identity, s * .07f, h * .05f, 10);
            }
            f.Hose(rubber, s * .075f, s * .075f, (b.chest, V(.42f * s, h * .18f, -s * .9f)), (b.shoulderR, V(s * .45f, h * .08f, -s * .3f)), (b.elbowR, V(s * .34f, 0, -s * .3f)), (b.handR, V(s * .1f, s * .16f, s * .2f)));
            f.Hose(Paint(Orng, 0, .2f, .5f), s * .05f, s * .05f, (b.chest, V(-.42f * s, h * .18f, -s * .9f)), (b.chest, V(-s * .1f, h * .24f, -s * .7f)), (b.shoulderR, V(-s * .1f, h * .06f, -s * .4f)), (b.elbowR, V(-s * .28f, 0, -s * .2f)), (b.handR, V(-s * .14f, s * .1f, s * .3f)));
        }
        else if (golem)
        {
            f.On(core).Ball(Lit(Orng, 2.4f), default, V(s * .55f, s * .55f, s * .35f), 24);
            for (int i = 0; i < 4; i++) f.On(b.chest).Tube(chrome, s * .065f, V(-s * .55f, h * (.055f - i * .034f), s * .55f), V(0, h * (.04f - i * .034f), s * .82f), V(s * .55f, h * (.055f - i * .034f), s * .55f));
            for (int i = -1; i <= 1; i++)
            {
                var at = V(i * s * .48f, h * .14f, -s * .62f);
                f.Cyl(black, at, Rot(-26, 0, -i * 12), s * .17f, s * .85f).Ring(Lit(Orng, 3), at + Rot(-26, 0, -i * 12) * V(0, s * .43f), Rot(-26, 0, -i * 12), s * .14f, s * .028f, 16);
            }
            foreach (var (x, y, z, r) in new[] { (-.55f, .08f, -.4f, .5f), (.6f, .03f, -.45f, .42f), (.1f, -.02f, -.62f, .46f) })
                f.Loft(body, V(x * s, y * h, z * s), 2.8f, Rot(x * 40, y * 300, z * 50), S(-s * r * .5f, s * r * .25f, s * r * .2f), S(0, s * r * .55f, s * r * .45f), S(s * r * .45f, s * r * .15f, s * r * .2f));
        }
        else
        {
            f.On(b.chest).Loft(black, V(0, h * .02f, -s * .78f), 4, null, S(-h * .09f, s * .38f, s * .18f), S(-h * .03f, s * .5f, s * .26f), S(h * .1f, s * .45f, s * .22f));
            f.Box(Lit(Acid, 2), V(s * .25f, h * .06f, -s * 1.05f), V(s * .1f, h * .07f, .01f), .003f);
            f.Hose(chrome, s * .04f, s * .02f, (feeler[0], default), (feeler[1], default), (feeler[2], default), (feeler[3], default), (feeler[3], V(0, h * .09f)));
            f.On(feeler[3]).Ball(eye, V(0, h * .095f), Vector3.one * s * .14f, 8);
            foreach (var c in cape)
                for (int i = 0; i < 4; i++)
                {
                    f.On(c[i]).Box(i % 2 == 0 ? body : Paint(t.color * .55f, 0, .1f, .3f), V(0, -h * .055f), V(s * (.72f - i * .05f), h * .12f, s * .07f), s * .03f);
                    if (i == 3) f.Box(Paint(Orng), V(0, -h * .1f, -s * .045f), V(s * .5f, h * .012f, s * .02f), .003f);
                }
        }

        // legs
        foreach (var (thigh, shin, foot, x) in new[] { (b.thighL, b.shinL, b.footL, -1f), (b.thighR, b.shinR, b.footR, 1f) })
        {
            f.On(thigh).Ball(chrome, default, Vector3.one * s * .46f * limb, 16);
            f.Loft(body, default, 3, null, S(-h * .17f, s * .17f * limb, s * .19f * limb), S(-h * .09f, s * .27f * limb, s * .3f * limb, s * .03f), S(-h * .02f, s * .2f * limb, s * .22f * limb));
            f.Sleeve(rubber, thigh, shin, default, s * .17f * limb, h * .075f, 3);
            f.On(shin).Cyl(black, default, AlongX, s * .17f * limb, s * .5f * limb, 16).Box(bone, V(0, 0, s * .2f * limb), V(s * .26f * limb, h * .06f, s * .12f), s * .05f);
            f.Loft(black, default, 2.8f, null, S(-h * .185f, s * .14f * limb, s * .16f * limb), S(-h * .1f, s * .25f * limb, s * .28f * limb, -s * .04f), S(-h * .03f, s * .17f * limb, s * .19f * limb));
            f.Tube(chrome, s * .045f, V(x * s * .1f, -h * .02f, -s * .22f * limb), V(x * s * .12f, -h * .1f, -s * .32f * limb), V(x * s * .08f, -h * .19f, -s * .16f * limb));
            f.On(foot).Ball(chrome, default, Vector3.one * s * .24f * limb, 12);
            f.Loft(black, V(0, -h * .03f, s * .14f), 4, null, S(-h * .022f, s * .3f * limb, s * .48f), S(h * .006f, s * .27f * limb, s * .42f), S(h * .028f, s * .18f * limb, s * .24f, -s * .14f));
            f.Box(body, V(0, -h * .028f, s * .58f), V(s * .4f * limb, h * .032f, s * .14f), s * .04f);
        }

        var go = f.Build(t.name);
        var rig = go.AddComponent<Rig>();
        Legs(rig, b, h * .2f, h * .2f, h * .052f, s * (golem ? .72f : .6f));
        rig.stride = golem ? 1.05f : welder ? .75f : .95f; rig.lift = golem ? .24f : .2f; rig.duty = golem ? .6f : .48f;
        Quaternion[][] capeRest = cape == null ? null : Array.ConvertAll(cape, Rest); var feelerRest = feeler == null ? null : Rest(feeler);
        float curl = 25;
        rig.pose = dt =>
        {
            Carry(rig, b, scav ? 17 : golem ? 9 : 4);
            float swing = -Mathf.Cos(rig.phase * Mathf.PI * 2), strike = rig.attack > 0 ? 1 - rig.attack : 0;
            var aim = Rot(rig.aim);
            var gun = V(.02f * h, -h * .12f) + aim * V(0, 0, h * (.19f - rig.charge * .06f - rig.recoil.x * .1f));
            var claw = Vector3.Lerp(V(-s * .25f, -arm * 1.85f, s * .25f + Mathf.Sin(rig.t * 1.6f) * .02f), V(-s * .25f, -arm * 1.6f, swing * h * .16f), rig.move);
            claw = Vector3.Lerp(claw, V(-s * .9f, -arm, -s * .2f), rig.air);
            if (rig.attack > 0)
            {
                // wind back, then haul over the top
                var hit = strike < .35f ? Vector3.Lerp(claw, V(-s * .5f, arm * .9f, -arm * .5f), Mathf.SmoothStep(0, 1, strike / .35f))
                    : Vector3.Lerp(V(-s * .5f, arm * .9f, -arm * .5f), V(s * .5f, -arm * .7f, arm * 1.7f), Mathf.SmoothStep(0, 1, (strike - .35f) / .3f));
                claw = Vector3.Lerp(hit, claw, Mathf.SmoothStep(0, 1, (strike - .7f) / .3f));
            }
            Reach(rig, b, true, gun, V(.8f, -1, -.4f));
            b.handR.rotation = rig.transform.rotation * Rot(rig.aim - rig.recoil.x * 24);
            Reach(rig, b, false, claw, V(-.8f, -.3f, -1));
            b.handL.localRotation = Rot(-15);
            curl = Mathf.Lerp(curl, rig.attack > 0 ? (strike < .5f ? -10 : 55) : 28 + Mathf.Sin(rig.t * 2.2f) * 14, dt * 16);
            Curl(fingers, curl);
            if (golem) core.localScale = Vector3.one * (1 + Mathf.Sin(rig.t * 3) * .08f + rig.charge * .45f);
            if (scav)
            {
                for (int i = 0; i < 2; i++) Flex(cape[i], capeRest[i], rig.t + i * 1.3f, 3 + rig.speed * 1.2f, 4 + rig.speed, Mathf.Clamp(rig.local.z * 4.5f, -4, 17), rig.roll.x * .3f);
                Flex(feeler, feelerRest, rig.t, 2 + rig.move * 4, 6, -rig.local.z * 1.8f - rig.land.v * 3, rig.local.x * 1.8f);
            }
        };
        return go;
    }

    GameObject BuildWarden(EnemyType t)
    {
        var black = Black; var chrome = Chrome(new Color(.55f, .55f, .62f)); var gold = Chrome(t.color); var pink = Paint(Pink, 0, .5f, .65f);
        var f = Forge.Skeleton(t.name);
        var core = f.Joint(null, V(0, 1.3f));
        var eye = f.Joint(core, V(0, 0, .12f));
        var outer = f.Joint(core, default); var inner = f.Joint(core, default);
        var fan = f.Joint(core, default, AlongZ);
        var pods = new Transform[4];
        for (int i = 0; i < 4; i++) pods[i] = f.Joint(core, default, Rot(0, 0, i * 90 + 45));
        float[] around = { 62, 122, -62, -122 };
        var arms = new Transform[4][];
        for (int i = 0; i < 4; i++) arms[i] = Chain(f, core, Rot(0, 0, around[i]) * V(0, -1.2f, -.15f), 4, .34f, Rot(0, 0, around[i]));

        f.On(core).Ball(Chrome(new Color(.2f, .2f, .25f)), default, V(.7f, .7f, .74f), 40);
        for (int i = 0; i < 6; i++) f.Box(black, Rot(0, 0, i * 60) * V(0, .36f), V(.16f, .11f, .3f), .04f, Rot(0, 0, i * 60));
        f.Ring(black, V(0, 0, -.2f), AlongZ, .33f, .06f);
        for (int i = 0; i < 3; i++) f.Tube(chrome, .03f, Rot(0, 0, i * 120) * V(0, .3f, -.2f), Rot(0, 0, i * 120 + 25) * V(0, .75f, -.3f), Rot(0, 0, i * 120 + 40) * V(0, 1.3f, -.12f));
        f.On(eye).Ring(Lit(Orng, 4), V(0, 0, .25f), AlongZ, .2f, .024f).Ring(gold, V(0, 0, .23f), AlongZ, .245f, .03f);
        f.Ball(Lit(new Color(1f, .05f, .1f), 4), V(0, 0, .22f), V(.27f, .27f, .17f), 24).Ball(black, V(0, 0, .305f), V(.055f, .17f, .02f), 14);
        f.On(outer).Ring(black, default, AlongZ, 1.32f, .15f, 72).Ring(Lit(Orng, 2), V(0, 0, -.12f), AlongZ, 1.45f, .025f, 72);
        for (int i = 0; i < 36; i++) f.Cyl(chrome, Rot(0, 0, i * 10) * V(0, 1.33f, .15f), AlongZ, .032f, .05f, 6);
        for (int i = 0; i < 12; i++) { var r = Rot(0, 0, i * 30 + 15); f.Box(i % 3 == 0 ? pink : gold, r * V(0, 1.46f), V(.22f, .1f, .24f), .03f, r); }
        f.Text(V(0, -1.33f, .17f), Rot(0, 180), "TC-34 // WARDEN", .11f, Acid, dot);
        f.On(inner).Ring(gold, V(0, 0, .1f), AlongZ, 1.14f, .055f, 72).Ring(Lit(Pink, 3), V(0, 0, .165f), AlongZ, 1.04f, .022f, 72);
        for (int i = 0; i < 24; i++) { var r = Rot(0, 0, i * 15); f.Box(Lit(Viol, 3), r * V(0, 1.14f, .16f), V(.02f, .07f, .012f), .004f, r); }
        f.On(fan); Rotor(f, Chrome(new Color(.45f, .4f, .45f)), 34, .34f, 1.0f, .14f);
        for (int i = 0; i < 4; i++)
        {
            f.On(pods[i]).Loft(pink, V(0, 1.55f), 4, null, S(-.13f, .14f, .14f), S(-.05f, .24f, .19f), S(.07f, .22f, .17f), S(.13f, .13f, .12f));
            f.Box(black, V(0, 1.71f), V(.26f, .08f, .22f), .02f).Tube(black, .045f, V(0, .4f), V(0, .9f, -.22f), V(0, 1.42f));
            foreach (float x in new[] { -.11f, .11f }) f.Cyl(black, V(x, 1.55f, .19f), AlongZ, .075f, .08f, 14).Ring(Lit(Orng, 3), V(x, 1.55f, .235f), AlongZ, .05f, .012f, 16);
        }
        for (int i = 0; i < 4; i++)
        {
            var c = arms[i];
            f.Hose(Rubber, .085f, .055f, (c[0], default), (c[1], default), (c[2], default), (c[3], default), (c[3], V(0, -.3f)));
            for (int k = 0; k < 4; k++) f.On(c[k]).Cyl(k % 2 == 0 ? gold : chrome, V(0, -.04f), Quaternion.identity, .11f - k * .012f, .1f, 16).Ring(Lit(Viol, 2.5f), V(0, -.1f), Quaternion.identity, .09f - k * .01f, .012f, 20);
            f.On(c[3]).Ball(chrome, V(0, -.3f), Vector3.one * .17f, 16);
            for (int k = 0; k < 3; k++) { var r = Rot(0, k * 120); f.Tube(black, .03f, V(0, -.3f), V(0, -.4f) + r * V(0, 0, .13f), V(0, -.55f) + r * V(0, 0, .08f)).Ball(Lit(Pink, 4), V(0, -.56f) + r * V(0, 0, .075f), Vector3.one * .05f, 8); }
        }

        var go = f.Build(t.name);
        var rig = go.AddComponent<Rig>();
        var rest = Array.ConvertAll(arms, Rest);
        float whirl = 0, gape = 0;
        rig.pose = dt =>
        {
            gape = Mathf.Lerp(gape, rig.charge * .2f + Mathf.Max(0, rig.recoil.x) * .5f + rig.attack * .25f, dt * 12);
            whirl += dt * (140 + rig.charge * 700);
            core.localPosition = V(0, 1.3f + Mathf.Sin(rig.t * 1.5f) * .08f, -rig.recoil.x * .12f);
            core.localRotation = Rot(rig.lean.x * .6f + rig.aim * .4f - rig.flinch.x * 7, 0, rig.roll.x * .8f + rig.flinch.x * 4);
            eye.localRotation = Rot(rig.aim * .6f, Mathf.Sin(rig.t * 1.2f) * 9 * (1 - rig.charge), 0);
            eye.localScale = Vector3.one * (1 + rig.charge * .25f);
            fan.localRotation = AlongZ * Rot(0, whirl);
            outer.localRotation = Rot(0, 0, rig.t * 11); inner.localRotation = Rot(0, 0, -rig.t * (24 + rig.charge * 90));
            for (int i = 0; i < 4; i++)
            {
                pods[i].localRotation = Rot(0, 0, i * 90 + 45 + Mathf.Sin(rig.t * .7f) * 8);
                pods[i].localPosition = pods[i].localRotation * V(0, gape + Mathf.Sin(rig.t * 2 + i * 1.5f) * .03f);
                Flex(arms[i], rest[i], rig.t + i * 1.7f, 11, 2.2f, -rig.attack * 32 - rig.charge * 15 + rig.local.z * 5, -rig.local.x * 4);
            }
        };
        return go;
    }

    // ---------- pickups ----------
    GameObject BuildPickup(Pick type, Spell spell = null, string perk = null, Emitter emitter = null)
    {
        var black = Black; var chrome = Chrome(new Color(.78f, .78f, .84f));
        var f = new Forge();
        GameObject go; Rig rig;
        void Printed(string icon, float z, float size, float y = 0)
        {
            f.Decal(V(0, y, -z), Quaternion.identity, size, Icons.Get(icon)).Decal(V(0, y, z), Rot(0, 180), size, Icons.Get(icon));
        }
        Transform Spinner(Forge part, Quaternion tilt, Transform parent, float speed, Rig r)
        {
            var t = part.Build("ring", Node(parent, default, tilt)).transform;
            r.spin.Add((t, speed));
            return t;
        }
        switch (type)
        {
            case Pick.Gold:
                f.Cyl(Paint(new Color(1f, .72f, .1f), 1.1f, .6f, .8f), default, AlongZ, .09f, .03f, 6).Ring(black, default, AlongZ, .09f, .012f, 6);
                foreach (float z in new[] { -.022f, .022f }) f.Ring(Lit(Bone, 1.5f), V(0, 0, z), AlongZ, .045f, .006f, 6).Box(black, V(0, 0, z), V(.018f, .055f, .008f), .002f);
                return f.Build("credit");
            case Pick.Heart:
            {
                var red = Lit(Pink, 2.4f);
                foreach (float x in new[] { -.065f, .065f }) f.Ball(red, V(x, .05f), V(.17f, .17f, .13f));
                f.Lathe(red, V(0, .04f), Quaternion.identity, 24, true, V(1, 1, .5f), R(0, -.18f), R(.11f, -.07f), R(.145f, .01f), R(.1f, .06f), R(0, .06f));
                for (int i = 0; i < 4; i++) f.Box(black, Rot(0, 0, i * 90 + 45) * V(0, .3f), V(.11f, .07f, .12f), .022f, Rot(0, 0, i * 90 + 45));
                f.Ring(chrome, default, AlongZ, .3f, .022f);
                f.Text(V(0, -.44f), Quaternion.identity, "HP+25", .09f, Pink, dot);
                go = f.Build("heart"); rig = go.AddComponent<Rig>();
                var ring = new Forge(); ring.Ring(Lit(Acid, 2), default, Quaternion.identity, .36f, .008f);
                Spinner(ring, Rot(24), go.transform, 120, rig);
                return go;
            }
            case Pick.Restore:
                f.Box(Lit(Acid, 2), default, V(.46f, .15f, .12f), .04f).Box(Lit(Acid, 2), default, V(.15f, .46f, .12f), .04f);
                f.Box(black, default, V(.52f, .08f, .08f), .02f).Box(black, default, V(.08f, .52f, .08f), .02f);
                f.Ring(chrome, default, AlongZ, .44f, .03f).Ring(black, default, AlongZ, .52f, .045f);
                for (int i = 0; i < 8; i++) f.Box(Lit(Bone, 2), Rot(0, 0, i * 45 + 22) * V(0, .52f, -.045f), V(.04f, .012f, .008f), .002f, Rot(0, 0, i * 45 + 22));
                f.Text(V(0, -.68f), Quaternion.identity, "RESTORE", .12f, Acid, wide);
                return f.Build("restore");
            case Pick.Emitter:
            {
                int kind = Mathf.Abs((emitter?.name ?? "").GetHashCode()) % 3;
                var shellColor = kind == 0 ? Bone : kind == 1 ? Orng : Viol;
                var shell = Paint(shellColor, 0, .35f, .65f);
                f.Box(shell, V(-.04f, 0), V(.44f, .14f, .1f), .045f).Box(black, V(-.18f, -.13f), V(.09f, .17f, .07f), .022f, Rot(0, 0, -18));
                f.Box(black, V(.03f, -.09f), V(.1f, .07f, .07f), .016f).Box(chrome, V(-.06f, .09f), V(.24f, .035f, .06f), .012f);
                f.Cyl(chrome, V(.34f, .0f), AlongX, .035f, .3f).Box(Lit(Acid, 2), V(-.04f, .03f, -.052f), V(.3f, .014f, .006f), .002f);
                for (int i = 0; i < 3 + kind; i++) f.Ring(Lit(kind == 1 ? Orng : Viol, 3), V(.24f + i * .058f, 0), AlongX, .058f - i * .004f, .01f, 20);
                f.Ball(Lit(Pink, 4), V(.52f, 0), Vector3.one * .085f, 14).Box(black, V(-.29f, 0), V(.09f, .19f, .11f), .025f);
                if (kind == 2) f.Cyl(Lit(Acid, 2.5f), V(.06f, .14f), AlongX, .032f, .18f, 10).Ring(black, V(.16f, .14f), AlongX, .036f, .008f, 14);
                if (kind == 1) f.Cyl(black, V(.05f, .14f), AlongX, .042f, .26f, 12).Ball(Lit(Acid, 3), V(.19f, .14f), Vector3.one * .045f, 8);
                f.Text(V(-.1f, -.035f, -.053f), Quaternion.identity, "NS-" + (4 + kind), .055f, Ink, wide);
                return f.Build("emitter");
            }
            case Pick.Spell:
                f.Cyl(black, default, Quaternion.identity, .17f, .46f, 6).Cyl(Lit(spell.color, 1.4f), default, Quaternion.identity, .176f, .07f, 6);
                foreach (float y in new[] { -.25f, .25f }) f.Cyl(chrome, V(0, y), Quaternion.identity, .125f, .07f, 6).Ring(Lit(spell.color, 2.5f), V(0, y * .86f), Quaternion.identity, .165f, .012f, 6);
                Printed(spell.tag, .19f, .3f);
                f.Text(V(0, -.4f), Quaternion.identity, spell.tag, .09f, Bone, dot);
                go = f.Build("spell"); rig = go.AddComponent<Rig>();
                var orbit = new Forge(); for (int i = 0; i < 3; i++) orbit.Ball(Lit(spell.color, 3), Rot(0, i * 120) * V(0, 0, .29f), Vector3.one * .045f, 8);
                Spinner(orbit, Rot(12), go.transform, 180, rig);
                return go;
            case Pick.Perk:
                f.Lathe(Paint(Pink, .5f, .6f, .8f), default, Quaternion.identity, 4, false, V(1, 1, .34f), R(0, -.4f), R(.33f, 0), R(0, .4f));
                Printed("perk:" + perk, .135f, .3f);
                go = f.Build("perk"); rig = go.AddComponent<Rig>();
                var a = new Forge(); a.Ring(Lit(Acid, 2), default, Quaternion.identity, .42f, .016f);
                var b = new Forge(); b.Ring(black, default, Quaternion.identity, .5f, .026f, 6);
                Spinner(a, Rot(70), go.transform, 90, rig); Spinner(b, Rot(108), go.transform, -55, rig);
                return go;
            case Pick.Portal:
                f.Ring(black, default, AlongZ, 1.05f, .14f, 56).Ring(Lit(Acid, 3), V(0, 0, -.12f), AlongZ, .93f, .022f, 56).Ring(Lit(Acid, 3), V(0, 0, .12f), AlongZ, .93f, .022f, 56);
                for (int i = 0; i < 24; i++) f.Cyl(chrome, Rot(0, 0, i * 15) * V(0, 1.06f, -.15f), AlongZ, .03f, .04f, 6);
                for (int i = 0; i < 4; i++) { var r = Rot(0, 0, i * 90 + 45); f.Box(Paint(Bone, 0, .4f, .6f), r * V(0, 1.2f), V(.36f, .2f, .3f), .05f, r).Box(Lit(Pink, 3), r * V(0, 1.31f), V(.2f, .03f, .1f), .01f, r); }
                f.Box(black, V(0, -1.22f), V(1.3f, .2f, .6f), .06f).Text(V(0, 1.45f), Quaternion.identity, "GATE//04", .22f, Acid, dot);
                go = f.Build("gate"); rig = go.AddComponent<Rig>();
                var blades = new Forge(); Rotor(blades, Paint(Viol, 1.2f, .5f, .7f), 18, .25f, .86f, .09f);
                Spinner(blades, AlongZ, go.transform, 80, rig);
                var back = new Forge(); Rotor(back, Paint(Pink, 1.6f, .5f, .7f), 7, .1f, .6f, .05f);
                Spinner(back, AlongZ, go.transform, -200, rig);
                return go;
            default:
                f.Ball(Lit(new Color(1f, .75f, .3f), 3), default, Vector3.one * .5f);
                go = f.Build("core"); rig = go.AddComponent<Rig>();
                for (int i = 0; i < 4; i++)
                {
                    var ring = new Forge(); ring.Ring(Chrome(i == 0 ? Acid : i == 1 ? Pink : i == 2 ? Viol : Orng), default, AlongZ, .44f + i * .14f, .028f);
                    for (int k = 0; k < 4; k++) ring.Box(black, Rot(0, 0, k * 90) * V(0, .44f + i * .14f), V(.09f, .07f, .09f), .02f, Rot(0, 0, k * 90));
                    Spinner(ring, Rot(i * 45, 0, i * 30), go.transform, 60 + i * 45, rig);
                }
                return go;
        }
    }

    // ---------- scenery (not solid) ----------
    // the anti-gravity racer that dropped you off
    void BuildCraft(Vector3 at, float yawDeg)
    {
        var hull = Chrome(new Color(.1f, .1f, .13f)); var pod = Chrome(new Color(.82f, .7f, .74f)); var pink = Paint(Pink, 0, .5f, .65f); var acid = Lit(Acid, 3);
        var f = new Forge();
        f.Lathe(hull, default, AlongZ, 28, true, V(1, 1, .62f), R(0, -1.6f), R(.34f, -1.5f), R(.46f, -.6f), R(.42f, .4f), R(.2f, 1.5f), R(0, 2.6f));
        f.Ball(Chrome(Viol * .5f), V(0, .24f, .25f), V(.34f, .26f, 1.1f));
        f.Ring(pink, V(0, 0, -1.62f), AlongZ, .24f, .05f).Ring(pink, V(0, 0, -1.74f), AlongZ, .2f, .04f).Cyl(Lit(Orng, 3), V(0, 0, -1.6f), AlongZ, .17f, .05f);
        foreach (float x in new[] { -.95f, .95f })
        {
            f.Lathe(pod, V(x, -.05f, -.35f), AlongZ, 22, false, Vector3.one, R(0, -.9f), R(.2f, -.9f), R(.23f, -.3f), R(.22f, .55f), R(0, 1.45f));
            for (int i = 0; i < 4; i++) f.Ring(pink, V(x, -.05f, -1.27f - i * .07f), AlongZ, .17f - i * .008f, .022f);
            f.Cyl(Lit(Orng, 3), V(x, -.05f, -1.27f), AlongZ, .14f, .02f);
            for (int i = 0; i < 6; i++) f.Ring(hull, V(x, -.05f, -.55f + i * .06f), AlongZ, .228f, .008f);
            f.Box(acid, V(x, .185f, -.15f), V(.03f, .012f, .75f), .004f).Box(pink, V(x, .45f, -.95f), V(.035f, .55f, .34f), .012f, Rot(-28));
            f.Box(hull, V(x * .6f, -.08f, -.5f), V(Mathf.Abs(x) * .7f, .06f, .5f), .02f);
            f.Text(V(x + Mathf.Sign(x) * .235f, -.05f, .1f), Rot(0, x > 0 ? -90 : 90), "07 KAIROS", .14f, Ink, wide);
        }
        foreach (float x in new[] { -.1f, .1f }) f.Box(acid, V(x, .27f, -.75f), V(.025f, .012f, .5f), .004f);
        f.Box(Lit(Pink, 3), V(0, 0, 2.75f), V(.012f, .012f, .5f), .002f);
        var go = f.Build("racer", levelRoot, at);
        go.transform.localRotation = Rot(-3, yawDeg, 4);
    }

    // a hanging poster panel in the game's graphic style
    void BuildSign(Vector3 at, float yawDeg, float w, float h, Color bg, string title, string sub, string kana)
    {
        var f = new Forge();
        bool dark = bg == Ink || bg == Viol; var ink = dark ? Bone : Ink;
        f.Box(Paint(bg, bg == Ink ? 0 : .55f, 0, .3f), default, V(w, h, .06f), .012f).Box(Chrome(new Color(.3f, .3f, .34f)), V(0, 0, .06f), V(w + .1f, h + .1f, .06f), .02f);
        f.Text(V(0, h * .14f, -.034f), Quaternion.identity, title, h * .26f, dark ? Acid : ink, wide);
        f.Text(V(-w * .18f, -h * .2f, -.034f), Quaternion.identity, sub, h * .11f, ink, dot);
        f.Text(V(w * .3f, -h * .2f, -.034f), Quaternion.identity, kana, h * .2f, ink, jp);
        var bar = Paint(ink);
        for (float x = -w * .46f; x < w * .46f;) { float t = .008f + (Mathf.Abs(Mathf.Sin(x * 91)) > .5f ? .022f : 0); f.Box(bar, V(x, -h * .39f, -.032f), V(t, h * .09f, .004f), .001f); x += t + .014f; }
        foreach (float x in new[] { -w * .4f, w * .4f }) f.Cyl(Paint(Ink, 0, .8f, .5f), V(x, h * .5f + .5f, .06f), Quaternion.identity, .012f, 1f, 6);
        var go = f.Build("sign", levelRoot, at);
        go.transform.localRotation = Rot(0, yawDeg);
    }

    void BuildBeacon(Vector3 at, Color c)
    {
        var f = new Forge();
        var black = Paint(Ink, 0, .7f, .6f);
        f.Cyl(black, V(0, .06f), Quaternion.identity, .16f, .12f, 8).Cyl(Chrome(new Color(.6f, .6f, .66f)), V(0, .55f), Quaternion.identity, .035f, .95f, 10);
        for (int i = 0; i < 3; i++) f.Ring(black, V(0, .7f + i * .09f), Quaternion.identity, .06f, .018f, 16);
        f.Ball(Lit(c, 4), V(0, 1.08f), V(.13f, .17f, .13f), 14).Box(Lit(c, 2), V(0, .13f, .16f), V(.1f, .012f, .012f), .002f);
        f.Build("beacon", levelRoot, at);
    }

    void BuildCable(Vector3 a, Vector3 b, float sag, Color c)
    {
        var mid = (a + b) / 2 + Vector3.down * sag;
        var f = new Forge();
        f.Tube(Paint(c, 0, .4f, .6f), .035f, a, Vector3.Lerp(a, mid, .55f) + Vector3.down * sag * .3f, mid, Vector3.Lerp(mid, b, .45f) + Vector3.down * sag * .3f, b);
        foreach (var end in new[] { a, b }) f.Box(Paint(Ink, 0, .7f, .6f), end, V(.16f, .1f, .16f), .03f);
        f.Build("cable", levelRoot);
    }

    // ---------- effects ----------
    void Spark(Vector3 p, Color c, Vector3 vel, float life, float size)
    {
        if (particles.Count > 450) return;
        var go = spare.Count > 0 ? spare.Pop() : Shard(Glow(c));
        go.SetActive(true);
        go.transform.position = p; go.transform.localScale = new Vector3(size * .5f, size * .5f, size * 2.4f);
        if (vel.sqrMagnitude > .01f) go.transform.rotation = Quaternion.LookRotation(vel);
        go.GetComponent<MeshRenderer>().sharedMaterial = Glow(c);
        particles.Add(new Particle { go = go, vel = vel, life = life });
    }

    void BuildSky()
    {
        sky = new GameObject("Sky").transform;
        var shader = Resources.Load<Shader>("Sky");
        var white = new[] { new Material(shader) { color = Color.white }, new Material(shader) { color = new Color(.45f, .35f, .8f) }, new Material(shader) { color = Pink * .7f } };
        var r = new System.Random(3);
        for (int i = 0; i < 900; i++)
        {
            var dir = new Vector3((float)r.NextDouble() - .5f, (float)r.NextDouble() * .6f - .06f, (float)r.NextDouble() - .5f).normalized;
            var star = Shard(white[r.Next(8) == 0 ? 2 : r.Next(3) == 0 ? 1 : 0]);
            star.transform.SetParent(sky, false); star.transform.localPosition = dir * 300; star.transform.localScale = Vector3.one * (.45f + (float)r.NextDouble() * .9f);
        }
        var f = new Forge();
        f.Ball(Paint(new Color(.5f, .1f, .28f), .04f, .1f, .25f), default, Vector3.one * 90, 72);
        for (int i = 0; i < 5; i++) f.Ring(Paint(i % 2 == 0 ? Orng : Viol, .5f), default, Rot(18, 0, -14), 58 + i * 4.5f, i == 2 ? 1.1f : .4f, 96);
        f.Build("planet", sky, new Vector3(-95, 110, 245));
    }

    void MoveSky() { sky.position = cam.transform.position; sky.gameObject.SetActive(depth == 0 && !inDeck); }
}
