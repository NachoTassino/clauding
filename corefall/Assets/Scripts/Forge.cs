using System.Collections.Generic;
using UnityEngine;

// Builds hard-surface models from bevelled boxes, lofted shells, turned profiles, tubes and lettering.
// With a skeleton (Skeleton + Joint + On) the same parts become one skinned mesh per material, so joints bend.
public class Forge
{
    class Part { public List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public List<int> t = new List<int>(); public List<BoneWeight> w = new List<BoneWeight>(); }
    readonly Dictionary<Material, Part> parts = new Dictionary<Material, Part>();
    readonly List<(Transform bone, Vector3 pos, Quaternion rot, string text, float height, Color color, Font font)> words = new List<(Transform, Vector3, Quaternion, string, float, Color, Font)>();
    readonly List<(Transform bone, Vector3 pos, Quaternion rot, float size, Texture2D tex)> decals = new List<(Transform, Vector3, Quaternion, float, Texture2D)>();

    GameObject skin;                                   // root of a skinned model
    readonly List<Transform> bones = new List<Transform>();
    Matrix4x4 space = Matrix4x4.identity; int bone; Transform current;

    Part For(Material m) { if (!parts.TryGetValue(m, out var p)) parts[m] = p = new Part(); return p; }

    // ---------- skeleton ----------
    public static Forge Skeleton(string name)
    {
        var f = new Forge { skin = new GameObject(name) };
        f.On(f.Joint(f.skin.transform, Vector3.zero));
        return f;
    }

    // a new bone, placed relative to its parent (null = the model's root)
    public Transform Joint(Transform parent, Vector3 at, Quaternion? rot = null)
    {
        var t = new GameObject("b").transform;
        t.SetParent(parent ? parent : skin.transform, false);
        t.localPosition = at; t.localRotation = rot ?? Quaternion.identity;
        bones.Add(t);
        return t;
    }

    // everything added from here on is in this bone's space and moves with it
    public Forge On(Transform t)
    {
        current = t; bone = bones.IndexOf(t);
        space = skin.transform.worldToLocalMatrix * t.localToWorldMatrix;
        return this;
    }

    public Vector3 In(Transform t, Vector3 local) => skin.transform.InverseTransformPoint(t.TransformPoint(local));

    void Vert(Part p, Vector3 v, Vector3 n)
    {
        p.v.Add(space.MultiplyPoint3x4(v)); p.n.Add(space.MultiplyVector(n).normalized);
        if (skin) p.w.Add(new BoneWeight { boneIndex0 = bone, weight0 = 1 });
    }

    void Blended(Part p, Vector3 v, Vector3 n, int a, int b, float toB)
    {
        p.v.Add(v); p.n.Add(n);
        p.w.Add(new BoneWeight { boneIndex0 = a, weight0 = 1 - toB, boneIndex1 = b, weight1 = toB });
    }

    // a ribbed sleeve over a joint, weighted across the two bones so it bends instead of breaking
    public Forge Sleeve(Material m, Transform above, Transform below, Vector3 centre, float radius, float length, int ribs = 4, Vector3? axis = null)
    {
        var part = For(m); int a = bones.IndexOf(above), b = bones.IndexOf(below);
        Vector3 c = In(below, centre), d = skin.transform.InverseTransformDirection(below.TransformDirection(axis ?? Vector3.down)).normalized;
        var u = Vector3.Cross(d, Mathf.Abs(d.y) < .9f ? Vector3.up : Vector3.right).normalized; var w = Vector3.Cross(d, u);
        int rings = ribs * 4, sides = 16, start = part.v.Count;
        for (int i = 0; i <= rings; i++)
        {
            float s = i / (float)rings, rib = 1 + Mathf.Abs(Mathf.Sin(s * ribs * Mathf.PI)) * .16f;
            for (int j = 0; j <= sides; j++)
            {
                float ang = j * Mathf.PI * 2 / sides;
                var n = u * Mathf.Cos(ang) + w * Mathf.Sin(ang);
                Blended(part, c + d * ((s - .5f) * length) + n * radius * rib, n, a, b, Mathf.SmoothStep(0, 1, s));
            }
        }
        for (int i = 0; i < rings; i++)
            for (int j = 0; j < sides; j++) { int q = start + i * (sides + 1) + j; Quad(part, q, q + 1, q + sides + 2, q + sides + 1, false); }
        return this;
    }

    // a flexible cable or tentacle threaded through several bones; tapers from r0 to r1
    public Forge Hose(Material m, float r0, float r1, params (Transform bone, Vector3 at)[] pts)
    {
        var part = For(m);
        var p = new Vector3[pts.Length]; var id = new int[pts.Length];
        for (int i = 0; i < pts.Length; i++) { p[i] = In(pts[i].bone, pts[i].at); id[i] = bones.IndexOf(pts[i].bone); }
        const int steps = 7, sides = 8;
        int count = (pts.Length - 1) * steps + 1, start = part.v.Count;
        Vector3 At(int k)
        {
            int i = Mathf.Min(k / steps, p.Length - 2); float t = (k - i * steps) / (float)steps;
            return Spline(p, i, t);
        }
        var u = Vector3.zero;
        for (int k = 0; k < count; k++)
        {
            var dir = (At(Mathf.Min(count - 1, k + 1)) - At(Mathf.Max(0, k - 1))).normalized;
            u = k == 0 ? Vector3.Cross(dir, Mathf.Abs(dir.y) < .9f ? Vector3.up : Vector3.right).normalized : Vector3.ProjectOnPlane(u, dir).normalized;
            var w = Vector3.Cross(dir, u);
            int seg = Mathf.Min(k / steps, p.Length - 2); float along = (k - seg * steps) / (float)steps, r = Mathf.Lerp(r0, r1, k / (count - 1f));
            for (int j = 0; j <= sides; j++)
            {
                float a = j * Mathf.PI * 2 / sides; var n = u * Mathf.Cos(a) + w * Mathf.Sin(a);
                Blended(part, At(k) + n * r, n, id[seg], id[seg + 1], Mathf.SmoothStep(0, 1, along));
            }
        }
        for (int k = 0; k < count - 1; k++)
            for (int j = 0; j < sides; j++) { int c = start + k * (sides + 1) + j; Quad(part, c, c + 1, c + sides + 2, c + sides + 1, false); }
        return this;
    }

    static Vector3 Spline(Vector3[] pts, int i, float t)
    {
        Vector3 a = pts[Mathf.Max(0, i - 1)], b = pts[i], c = pts[i + 1], d = pts[Mathf.Min(pts.Length - 1, i + 2)];
        return .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);
    }

    // ---------- shapes ----------
    public Forge Box(Material m, Vector3 pos, Vector3 size, float bevel = .03f, Quaternion? rot = null)
    {
        var part = For(m); var r = rot ?? Quaternion.identity;
        Vector3 half = size * .5f;
        bevel = Mathf.Min(bevel, Mathf.Min(half.x, Mathf.Min(half.y, half.z)) * .98f);
        var inner = half - Vector3.one * bevel;
        for (int a = 0; a < 3; a++) for (int s = -1; s <= 1; s += 2)
        {
            int u = (a + 1) % 3, w = (a + 2) % 3, start = part.v.Count;
            float[] us = { -half[u], -inner[u], inner[u], half[u] }, ws = { -half[w], -inner[w], inner[w], half[w] };
            for (int j = 0; j < 4; j++) for (int i = 0; i < 4; i++)
            {
                var p = Vector3.zero; p[a] = s * half[a]; p[u] = us[i]; p[w] = ws[j];
                var q = Vector3.Max(-inner, Vector3.Min(inner, p));
                var n = (p - q).normalized;
                Vert(part, pos + r * (q + n * bevel), r * n);
            }
            for (int j = 0; j < 3; j++) for (int i = 0; i < 3; i++)
            {
                int c = start + j * 4 + i;
                Quad(part, c, c + 1, c + 5, c + 4, s < 0);
            }
        }
        return this;
    }

    static void Quad(Part p, int a, int b, int c, int d, bool flip)
    {
        if (flip) { p.t.Add(a); p.t.Add(c); p.t.Add(b); p.t.Add(a); p.t.Add(d); p.t.Add(c); }
        else { p.t.Add(a); p.t.Add(b); p.t.Add(c); p.t.Add(a); p.t.Add(c); p.t.Add(d); }
    }

    // a sculpted shell: cross-sections listed bottom to top as (height, half width, half depth, forward offset).
    // square: 2 is an ellipse, 4 and up a rounded rectangle. Sharp changes of slope stay crisp.
    public Forge Loft(Material m, Vector3 pos, float square, Quaternion? rot, params Vector4[] sec)
    {
        var part = For(m); var r = rot ?? Quaternion.identity; const int sides = 28; float e = 2 / square;
        Vector3 Pt(int i, int j)
        {
            float a = j * Mathf.PI * 2 / sides, c = Mathf.Cos(a), s = Mathf.Sin(a);
            return new Vector3(Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), e) * sec[i].y, sec[i].x, Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), e) * sec[i].z + sec[i].w);
        }
        Vector3 Face(int i, int j) => Vector3.Cross(Pt(i + 1, j) + Pt(i + 1, j + 1) - Pt(i, j) - Pt(i, j + 1), Pt(i, j + 1) - Pt(i, j - 1) + Pt(i + 1, j + 1) - Pt(i + 1, j - 1)).normalized;
        for (int i = 0; i < sec.Length - 1; i++)
        {
            int start = part.v.Count;
            for (int j = 0; j <= sides; j++)
                for (int k = 0; k < 2; k++)
                {
                    int ring = i + k, other = k == 0 ? i - 1 : i + 1;
                    var n = (Face(i, j) + Face(i, j - 1)).normalized;
                    if (other >= 0 && other < sec.Length - 1)
                    {
                        var o = (Face(other, j) + Face(other, j - 1)).normalized;
                        if (Vector3.Dot(n, o) > .78f) n = (n + o).normalized;
                    }
                    Vert(part, pos + r * Pt(ring, j), r * n);
                }
            for (int j = 0; j < sides; j++) { int c = start + j * 2; Quad(part, c, c + 1, c + 3, c + 2, false); }
        }
        foreach (int i in new[] { 0, sec.Length - 1 })
        {
            int start = part.v.Count; var n = r * (i == 0 ? Vector3.down : Vector3.up);
            Vert(part, pos + r * new Vector3(0, sec[i].x, sec[i].w), n);
            for (int j = 0; j <= sides; j++) Vert(part, pos + r * Pt(i, j), n);
            for (int j = 0; j < sides; j++)
            {
                part.t.Add(start); part.t.Add(start + 1 + (i == 0 ? j : j + 1)); part.t.Add(start + 1 + (i == 0 ? j + 1 : j));
            }
        }
        return this;
    }

    // profile points are (radius, height), listed bottom to top; turned around the local y axis
    public Forge Lathe(Material m, Vector3 pos, Quaternion rot, int sides, bool smooth, Vector3 scale, params Vector2[] profile)
    {
        var part = For(m);
        var segN = new Vector2[profile.Length - 1];
        for (int i = 0; i < segN.Length; i++) { var d = profile[i + 1] - profile[i]; segN[i] = new Vector2(d.y, -d.x).normalized; }
        for (int i = 0; i < segN.Length; i++)
        {
            var na = smooth && i > 0 ? (segN[i - 1] + segN[i]).normalized : segN[i];
            var nb = smooth && i < segN.Length - 1 ? (segN[i] + segN[i + 1]).normalized : segN[i];
            int start = part.v.Count;
            for (int j = 0; j <= sides; j++)
            {
                float a = j * Mathf.PI * 2 / sides, cos = Mathf.Cos(a), sin = Mathf.Sin(a);
                foreach (var (p, n) in new[] { (profile[i], na), (profile[i + 1], nb) })
                {
                    var nn = new Vector3(n.x * cos / scale.x, n.y / scale.y, n.x * sin / scale.z);
                    Vert(part, pos + rot * Vector3.Scale(scale, new Vector3(p.x * cos, p.y, p.x * sin)), rot * nn.normalized);
                }
            }
            for (int j = 0; j < sides; j++) { int c = start + j * 2; Quad(part, c, c + 1, c + 3, c + 2, false); }
        }
        return this;
    }

    public Forge Cyl(Material m, Vector3 pos, Quaternion rot, float radius, float length, int sides = 20)
    {
        float h = length / 2, b = Mathf.Min(radius, h) * .18f;
        return Lathe(m, pos, rot, sides, false, Vector3.one,
            new Vector2(0, -h), new Vector2(radius - b, -h), new Vector2(radius, -h + b), new Vector2(radius, h - b), new Vector2(radius - b, h), new Vector2(0, h));
    }

    public Forge Ring(Material m, Vector3 pos, Quaternion rot, float radius, float thick, int sides = 40)
    {
        var profile = new Vector2[13];
        for (int i = 0; i < profile.Length; i++) { float a = -Mathf.PI / 2 + i / 12f * Mathf.PI * 2; profile[i] = new Vector2(radius + Mathf.Cos(a) * thick, Mathf.Sin(a) * thick); }
        return Lathe(m, pos, rot, sides, true, Vector3.one, profile);
    }

    public Forge Ball(Material m, Vector3 pos, Vector3 size, int sides = 24)
    {
        var profile = new Vector2[13];
        for (int i = 0; i < profile.Length; i++) { float a = -Mathf.PI / 2 + i / 12f * Mathf.PI; profile[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * .5f; }
        return Lathe(m, pos, Quaternion.identity, sides, true, size, profile);
    }

    // a rigid cable or pipe along a smooth curve through the points
    public Forge Tube(Material m, float radius, params Vector3[] pts)
    {
        var part = For(m);
        var path = new List<Vector3>();
        for (int i = 0; i < pts.Length - 1; i++)
            for (int s = 0; s < 8; s++) path.Add(Spline(pts, i, s / 8f));
        path.Add(pts[pts.Length - 1]);
        const int sides = 8;
        int start = part.v.Count;
        for (int i = 0; i < path.Count; i++)
        {
            var dir = (path[Mathf.Min(path.Count - 1, i + 1)] - path[Mathf.Max(0, i - 1)]).normalized;
            var u = Vector3.Cross(dir, Mathf.Abs(dir.y) < .9f ? Vector3.up : Vector3.right).normalized;
            var w = Vector3.Cross(dir, u);
            for (int j = 0; j <= sides; j++)
            {
                float a = j * Mathf.PI * 2 / sides;
                var n = u * Mathf.Cos(a) + w * Mathf.Sin(a);
                Vert(part, path[i] + n * radius, n);
            }
        }
        for (int i = 0; i < path.Count - 1; i++)
            for (int j = 0; j < sides; j++) { int c = start + i * (sides + 1) + j; Quad(part, c, c + 1, c + sides + 2, c + sides + 1, false); }
        return this;
    }

    // reads correctly when looking along rot's forward axis
    public Forge Text(Vector3 pos, Quaternion rot, string text, float height, Color color, Font font) { words.Add((current, pos, rot, text, height, color, font)); return this; }

    // a flat printed picture, facing the same way as Text
    public Forge Decal(Vector3 pos, Quaternion rot, float size, Texture2D tex) { decals.Add((current, pos, rot, size, tex)); return this; }

    // ---------- finishing ----------
    public GameObject Build(string name, Transform parent = null, Vector3 at = default)
    {
        var root = skin ? skin : new GameObject(name);
        if (parent) root.transform.SetParent(parent, false);
        var binds = new Matrix4x4[bones.Count];
        for (int i = 0; i < binds.Length; i++) binds[i] = bones[i].worldToLocalMatrix * root.transform.localToWorldMatrix;
        root.transform.localPosition = at;
        foreach (var kv in parts)
        {
            var go = new GameObject("m");
            go.transform.SetParent(root.transform, false);
            var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(kv.Value.v); mesh.SetNormals(kv.Value.n); mesh.SetTriangles(kv.Value.t, 0);
            mesh.SetUVs(0, kv.Value.v);                      // resting position, so surface detail stays put while bones move
            if (skin)
            {
                mesh.boneWeights = kv.Value.w.ToArray(); mesh.bindposes = binds;
                var r = go.AddComponent<SkinnedMeshRenderer>();
                r.sharedMesh = mesh; r.bones = bones.ToArray(); r.rootBone = root.transform; r.sharedMaterial = kv.Key;
                var b = mesh.bounds; b.Expand(1.6f); r.localBounds = b;
            }
            else
            {
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = kv.Key;
            }
            go.AddComponent<OwnedMesh>().mesh = mesh;
        }
        foreach (var w in words)
        {
            if (w.height < Pixels.Cell * 3) continue;          // under three art pixels tall it only reads as specks
            var go = new GameObject("t", typeof(MeshRenderer), typeof(TextMesh));
            go.transform.SetParent(w.bone ? w.bone : root.transform, false);
            go.transform.localPosition = w.pos; go.transform.localRotation = w.rot;
            var t = go.GetComponent<TextMesh>();
            t.font = w.font; t.text = w.text; t.fontSize = 72; t.characterSize = w.height * 10 / 72; t.anchor = TextAnchor.MiddleCenter; t.color = w.color;
            go.GetComponent<MeshRenderer>().sharedMaterial = Ink(w.font);
        }
        foreach (var d in decals)
        {
            var go = new GameObject("d", typeof(MeshRenderer), typeof(MeshFilter));
            go.transform.SetParent(d.bone ? d.bone : root.transform, false);
            go.transform.localPosition = d.pos; go.transform.localRotation = d.rot; go.transform.localScale = Vector3.one * d.size;
            go.GetComponent<MeshFilter>().sharedMesh = Card();
            go.GetComponent<MeshRenderer>().sharedMaterial = Print(d.tex);
        }
        foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Pixels.Layer;   // drawn pixelated
        return root;
    }

    static Mesh card;
    static Mesh Card()
    {
        if (card) return card;
        card = new Mesh
        {
            vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(-.5f, .5f), new Vector3(.5f, .5f), new Vector3(.5f, -.5f) },
            uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) },
            colors = new[] { Color.white, Color.white, Color.white, Color.white },
            triangles = new[] { 0, 1, 2, 0, 2, 3 },
        };
        return card;
    }

    static readonly Dictionary<Texture2D, Material> prints = new Dictionary<Texture2D, Material>();
    static Material Print(Texture2D tex)
    {
        if (prints.TryGetValue(tex, out var m)) return m;
        m = prints[tex] = new Material(Resources.Load<Shader>("Text")) { mainTexture = tex };
        m.SetFloat("_Glow", 1.2f); m.SetFloat("_Full", 1);
        return m;
    }

    static readonly Dictionary<Font, Material> inks = new Dictionary<Font, Material>();
    static Material Ink(Font f)
    {
        if (inks.TryGetValue(f, out var m)) return m;
        m = inks[f] = new Material(Resources.Load<Shader>("Text")) { mainTexture = f.material.mainTexture };
        m.SetFloat("_Glow", 1.3f);
        Font.textureRebuilt += rebuilt => { if (rebuilt == f) m.mainTexture = f.material.mainTexture; };
        return m;
    }
}

// generated meshes are freed with the object that shows them
public class OwnedMesh : MonoBehaviour
{
    public Mesh mesh;
    void OnDestroy() { if (mesh) Destroy(mesh); }
}
