using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

// The little there is in three dimensions, the player's model: bones, a skin over them, and a camera that draws it small, on the processor
namespace UnityEngine
{
    public class Object { public string name; public static implicit operator bool(Object o) => o is object; public static void Destroy(Object o) { if (o is Texture t) t.Free(); } }
    public class Component : Object { public GameObject gameObject; public Transform transform => gameObject.transform; }
    public class MonoBehaviour : Component { }

    public class GameObject : Object
    {
        public readonly Transform transform; public int layer; readonly List<Component> parts = new List<Component>();
        public GameObject(string name = "") { this.name = name; transform = new Transform { gameObject = this }; }
        public T AddComponent<T>() where T : Component, new() { var c = new T { gameObject = this }; parts.Add(c); if (c is MonoBehaviour m) Program.Begin(m); if (c is SkinnedMeshRenderer s) SkinnedMeshRenderer.all.Add(s); return c; }
        public T[] GetComponentsInChildren<T>(bool _) where T : Component => transform.Below().SelectMany(t => t is T me ? new[] { me } : t.gameObject.parts.OfType<T>()).ToArray();
    }

    public class Transform : Component
    {
        Transform parent; readonly List<Transform> children = new List<Transform>();
        public Vector3 localPosition, localScale = Vector3.one; public Quaternion localRotation = Quaternion.identity;
        public void SetParent(Transform p, bool _) { parent?.children.Remove(this); parent = p; p?.children.Add(this); }
        internal IEnumerable<Transform> Below() { yield return this; foreach (var c in children) foreach (var d in c.Below()) yield return d; }
        public Matrix4x4 localToWorldMatrix { get { var m = Matrix4x4.TRS(localPosition, localRotation, localScale); return parent == null ? m : parent.localToWorldMatrix * m; } }
        public Matrix4x4 worldToLocalMatrix => localToWorldMatrix.inverse;
        public Quaternion rotation { get => parent == null ? localRotation : parent.rotation * localRotation; set => localRotation = parent == null ? value : parent.rotation.Back * value; }
        public Vector3 position { get => parent == null ? localPosition : parent.TransformPoint(localPosition); set => localPosition = parent == null ? value : parent.InverseTransformPoint(value); }
        public Vector3 forward => rotation * Vector3.forward;
        public Vector3 TransformPoint(Vector3 p) => localToWorldMatrix.MultiplyPoint3x4(p);
        public Vector3 InverseTransformPoint(Vector3 p) => worldToLocalMatrix.MultiplyPoint3x4(p);
        public Vector3 TransformDirection(Vector3 d) => rotation * d;
    }

    public struct BoneWeight { public int boneIndex0, boneIndex1; public float weight0, weight1; }
    public struct Bounds { public void Expand(float _) { } }
    public class Mesh : Object
    {
        internal Vector3[] v, n; internal int[] t; public BoneWeight[] boneWeights; public Matrix4x4[] bindposes; public Rendering.IndexFormat indexFormat; public Bounds bounds;
        public void SetVertices(List<Vector3> l) => v = l.ToArray(); public void SetNormals(List<Vector3> l) => n = l.ToArray(); public void SetTriangles(List<int> l, int _) => t = l.ToArray(); public void SetUVs(int _, List<Vector3> l) { }
    }
    namespace Rendering { public enum IndexFormat { UInt32 } }
    public class MeshFilter : Component { public Mesh sharedMesh; }
    public class MeshRenderer : Component { public Material sharedMaterial; }
    public class SkinnedMeshRenderer : Component { internal static readonly List<SkinnedMeshRenderer> all = new List<SkinnedMeshRenderer>(); public Mesh sharedMesh; public Transform[] bones; public Transform rootBone; public Material sharedMaterial; public bool updateWhenOffscreen; public Bounds localBounds; internal Vector3[] seen, lit; }

    public class Shader : Object { }
    public static class Resources { public static T Load<T>(string name) where T : Object, new() => new T { name = name }; }
    public class Material : Object
    {
        public Color color; internal float glow; internal Texture2D veil;
        public Material(Shader _) { }
        public void SetFloat(string _, float v) => glow = v;
        public void SetTexture(string _, Texture2D t) => veil = t;
    }

    public enum CameraClearFlags { SolidColor }
    public class Camera : Component
    {
        public bool enabled, orthographic, allowHDR, allowMSAA; public float orthographicSize, aspect, nearClipPlane, farClipPlane; public int cullingMask; public CameraClearFlags clearFlags; public Color backgroundColor; public RenderTexture targetTexture;
        float[] depth;

        // straight ahead, with no perspective: each pixel is lit from above in hard steps, like the ramp of a pixel artist; what glows stays bright
        public void Render()
        {
            int W = targetTexture.width, H = targetTexture.height; var into = targetTexture.pixels; float by = H / 2f / orthographicSize; var eye = transform.position;
            depth ??= new float[W * H]; Array.Fill(depth, float.MaxValue); Array.Clear(into, 0, into.Length);
            foreach (var r in SkinnedMeshRenderer.all)
            {
                var mesh = r.sharedMesh; var skin = new Matrix4x4[r.bones.Length]; for (int i = 0; i < skin.Length; i++) skin[i] = r.bones[i].localToWorldMatrix * mesh.bindposes[i];
                r.seen ??= new Vector3[mesh.v.Length]; r.lit ??= new Vector3[mesh.v.Length]; var p = r.seen; var n = r.lit;
                Parallel.For(0, (p.Length + 511) / 512, part =>
                {
                    for (int i = part * 512; i < Math.Min(p.Length, part * 512 + 512); i++)
                    {
                        var w = mesh.boneWeights[i]; ref var a = ref skin[w.boneIndex0]; var v = a.MultiplyPoint3x4(mesh.v[i]) * w.weight0; var m = a.MultiplyVector(mesh.n[i]) * w.weight0;
                        if (w.weight1 > 0) { ref var b = ref skin[w.boneIndex1]; v += b.MultiplyPoint3x4(mesh.v[i]) * w.weight1; m += b.MultiplyVector(mesh.n[i]) * w.weight1; }
                        p[i] = new Vector3((v.x - eye.x) * by + W / 2f, (v.y - eye.y) * by + H / 2f, v.z - eye.z); n[i] = m;
                    }
                });
                for (int k = 0; k < mesh.t.Length; k += 3)
                {
                    int i = mesh.t[k], j = mesh.t[k + 1], l = mesh.t[k + 2]; var a = p[i]; var b = p[j]; var c = p[l];
                    float area = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x); if (area >= 0) continue;      // seen from behind, or on edge
                    int x0 = Math.Max(0, (int)MathF.Ceiling(MathF.Min(a.x, MathF.Min(b.x, c.x)) - .5f)), x1 = Math.Min(W - 1, (int)MathF.Floor(MathF.Max(a.x, MathF.Max(b.x, c.x)) - .5f));
                    int y0 = Math.Max(0, (int)MathF.Ceiling(MathF.Min(a.y, MathF.Min(b.y, c.y)) - .5f)), y1 = Math.Min(H - 1, (int)MathF.Floor(MathF.Max(a.y, MathF.Max(b.y, c.y)) - .5f));
                    for (int y = y0; y <= y1; y++)
                        for (int x = x0; x <= x1; x++)
                        {
                            float px = x + .5f, py = y + .5f, u = ((b.x - px) * (c.y - py) - (b.y - py) * (c.x - px)) / area, v = ((c.x - px) * (a.y - py) - (c.y - py) * (a.x - px)) / area, w = 1 - u - v;
                            if (u < 0 || v < 0 || w < 0) continue;
                            float z = a.z * u + b.z * v + c.z * w; int at = y * W + x; if (z >= depth[at] || z < nearClipPlane || z > farClipPlane) continue;
                            depth[at] = z; into[at] = Shade(r.sharedMaterial, (n[i] * u + n[j] * v + n[l] * w).normalized);
                        }
                }
            }
        }

        static readonly Vector3 Light = new Vector3(-.52f, .76f, -.55f).normalized;
        static Color32 Shade(Material m, Vector3 n)
        {
            var c = m.color; if (m.glow > 0) return new Color(c.r, c.g, c.b);
            float Steps(float v, float k) => MathF.Floor(v * k + .35f) / k;
            float s = .1f * Steps(.62f + .45f * n.y, 2) + .8f * (.5f + 1.1f * Steps(Mathf.Clamp01(Vector3.Dot(n, Light)), 3));
            return new Color(Mathf.Max(c.r * s, .1f + c.r * .05f), Mathf.Max(c.g * s, .1f + c.g * .05f), Mathf.Max(c.b * s, .14f + c.b * .05f));
        }
    }
}
