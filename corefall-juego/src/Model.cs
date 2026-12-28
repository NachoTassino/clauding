using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

// The little there is in three dimensions, the player's model: bones, the parts that hang from them, and a camera that draws it small, on the processor
namespace Engine
{
    public class Object { public string name; public static implicit operator bool(Object o) => o is object; public static void Destroy(Object o) { if (o is Texture t) t.Free(); } }
    public class Component : Object { public GameObject gameObject; public Transform transform => gameObject.transform; }
    public class Script : Component { }

    public class GameObject : Object
    {
        public readonly Transform transform;
        public GameObject(string name = "") { this.name = name; transform = new Transform { gameObject = this }; }
        public T AddComponent<T>() where T : Component, new() { var c = new T { gameObject = this }; if (c is Script m) Program.Begin(m); return c; }
    }

    public class Transform : Component
    {
        Transform parent;
        public Vector3 localPosition, localScale = Vector3.one; public Quaternion localRotation = Quaternion.identity;
        public void SetParent(Transform p, bool _) => parent = p;
        public Matrix4x4 localToWorldMatrix { get { var m = Matrix4x4.TRS(localPosition, localRotation, localScale); return parent == null ? m : parent.localToWorldMatrix * m; } }
        public Matrix4x4 worldToLocalMatrix => localToWorldMatrix.inverse;
        public Quaternion rotation { get => parent == null ? localRotation : parent.rotation * localRotation; set => localRotation = parent == null ? value : parent.rotation.Back * value; }
        public Vector3 position { get => parent == null ? localPosition : parent.TransformPoint(localPosition); set => localPosition = parent == null ? value : parent.InverseTransformPoint(value); }
        public Vector3 forward => rotation * Vector3.forward;
        public Vector3 TransformPoint(Vector3 p) => localToWorldMatrix.MultiplyPoint3x4(p);
        public Vector3 InverseTransformPoint(Vector3 p) => worldToLocalMatrix.MultiplyPoint3x4(p);
        public Vector3 TransformDirection(Vector3 d) => rotation * d;
    }

    public class Shader : Object { }
    public static class Resources { public static T Load<T>(string name) where T : Object, new() => new T { name = name }; }
    public class Material : Object
    {
        internal Texture2D veil;
        public Material(Shader _) { }
        public void SetTexture(string _, Texture2D t) => veil = t;
    }

    // a model made in the workshop (taller/, `node foto.mjs body`): its parts, each on one bone, what they are painted with, and the few colours it ends in
    public class Body
    {
        public struct Paint { public Vector3 hue; public bool lit; public float shines; public bool polished; }
        public class Part { public int bone, paint; public byte id; public Vector3[] v, n; public ushort[] t; internal Vector3[] seen, lit; internal bool shown; internal float low, top; }
        public string[] names; public Paint[] paints; public Color32[] near; public Part[] parts; public Transform[] bones; public readonly Dictionary<string, Vector3> joints = new Dictionary<string, Vector3>();
        public Body(string file)
        {
            using var r = new BinaryReader(File.OpenRead(file)); Vector3 Three() => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); T[] Many<T>(int n, Func<T> one) { var a = new T[n]; for (int i = 0; i < n; i++) a[i] = one(); return a; }
            names = Many(r.ReadByte(), r.ReadString); paints = Many(r.ReadByte(), () => new Paint { hue = Three(), lit = r.ReadSingle() > 0, shines = r.ReadSingle(), polished = r.ReadSingle() > 0 }); near = Many(r.ReadByte(), () => new Color32(r.ReadByte(), r.ReadByte(), r.ReadByte(), 255));
            for (int k = r.ReadByte(); k > 0; k--) { string name = r.ReadString(); joints[name] = Three(); }
            parts = Many(r.ReadUInt16(), () => { var p = new Part { bone = r.ReadByte(), paint = r.ReadByte(), id = r.ReadByte() }; int points = r.ReadUInt16(), faces = r.ReadUInt16(); p.v = Many(points, () => new Vector3(r.ReadInt16(), r.ReadInt16(), r.ReadInt16()) / 10000); p.n = Many(points, () => new Vector3(r.ReadSByte(), r.ReadSByte(), r.ReadSByte()).normalized); p.t = Many(faces * 3, r.ReadUInt16); p.seen = new Vector3[points]; p.lit = new Vector3[points]; return p; });
        }
    }

    public class Camera : Component
    {
        public float orthographicSize, nearClipPlane; public RenderTexture targetTexture; public Body body;
        const int S = 4;                                    // how many times larger it is drawn, each way, before it is made into cells
        const float Before = .17f;                          // metres one part has to be before another for a dark line to go between them
        float[] depth, deep; short[] which; Vector3[] face; byte[] ids; Vector3[] hues;

        // straight ahead, with no perspective, and to cells as the workshop does it (`pixels` in taller/pagina.html): each has the paint of what is most of it, a dark edge where one part passes before another, and one of a few colours
        public void Render()
        {
            int W = targetTexture.width, H = targetTexture.height, w = W * S, h = H * S; var into = targetTexture.pixels; float by = h / 2f / orthographicSize; var eye = transform.position;
            depth ??= new float[w * h]; which ??= new short[w * h]; face ??= new Vector3[w * h]; ids ??= new byte[W * H]; deep ??= new float[W * H]; hues ??= new Vector3[W * H]; Array.Fill(depth, float.MaxValue); Array.Fill(which, (short)-1); Array.Clear(into, 0, into.Length);
            var bones = Array.ConvertAll(body.bones, b => b.localToWorldMatrix); int top = -1, low = h;
            foreach (var part in body.parts)
            {
                ref var m = ref bones[part.bone]; var p = part.seen; var n = part.lit; part.shown = m.a != Vector3.zero; if (!part.shown) continue; part.low = float.MaxValue; part.top = float.MinValue;
                for (int i = 0; i < p.Length; i++) { var v = m.MultiplyPoint3x4(part.v[i]); p[i] = new Vector3((v.x - eye.x) * by + w / 2f, (v.y - eye.y) * by + h / 2f, v.z - eye.z); n[i] = m.MultiplyVector(part.n[i]); part.low = MathF.Min(part.low, p[i].y); part.top = MathF.Max(part.top, p[i].y); } low = Math.Min(low, (int)part.low); top = Math.Max(top, (int)part.top);
            }
            low = Math.Max(0, low); top = Math.Min(h - 1, top); const int Bands = 24;
            Crew.For(0, Bands, band =>
            {
              int first = low + (top + 1 - low) * band / Bands, last = low + (top + 1 - low) * (band + 1) / Bands - 1;
              for (int q = 0; q < body.parts.Length; q++)
              {
                var part = body.parts[q]; if (!part.shown || part.top < first || part.low > last + 1) continue; var p = part.seen; var n = part.lit;
                for (int k = 0; k < part.t.Length; k += 3)
                {
                    int i = part.t[k], j = part.t[k + 1], l = part.t[k + 2]; var a = p[i]; var b = p[j]; var c = p[l]; if (a.y < first && b.y < first && c.y < first || a.y > last + 1 && b.y > last + 1 && c.y > last + 1) continue;
                    float area = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x); if (area == 0) continue;
                    int x0 = Math.Max(0, (int)MathF.Ceiling(MathF.Min(a.x, MathF.Min(b.x, c.x)) - .5f)), x1 = Math.Min(w - 1, (int)MathF.Floor(MathF.Max(a.x, MathF.Max(b.x, c.x)) - .5f));
                    int y0 = Math.Max(first, (int)MathF.Ceiling(MathF.Min(a.y, MathF.Min(b.y, c.y)) - .5f)), y1 = Math.Min(last, (int)MathF.Floor(MathF.Max(a.y, MathF.Max(b.y, c.y)) - .5f)); if (y0 > y1 || x0 > x1) continue;
                    // (how much each corner counts goes evenly along a row and up a column)
                    float per = 1 / area, ux = (b.y - c.y) * per, uy = (c.x - b.x) * per, vx = (c.y - a.y) * per, vy = (a.x - c.x) * per, u0 = ((b.x - x0 - .5f) * (c.y - y0 - .5f) - (b.y - y0 - .5f) * (c.x - x0 - .5f)) * per, v0 = ((c.x - x0 - .5f) * (a.y - y0 - .5f) - (c.y - y0 - .5f) * (a.x - x0 - .5f)) * per;
                    for (int y = y0; y <= y1; y++, u0 += uy, v0 += vy)
                    {
                        float u = u0, v = v0; for (int x = x0, at = y * w + x0; x <= x1; x++, at++, u += ux, v += vx)
                        {
                            float o = 1 - u - v; if (u < 0 || v < 0 || o < 0) continue; float z = a.z * u + b.z * v + c.z * o; if (z >= depth[at] || z < nearClipPlane) continue;
                            depth[at] = z; which[at] = (short)q; face[at] = n[i] * u + n[j] * v + n[l] * o;
                        }
                    }
                }
              }
            });
            Array.Clear(ids, 0, ids.Length); low /= S; top /= S;
            int rows = top - low + 1; Crew.For(0, (rows + 3) / 4, four =>
            {
                Span<int> votes = stackalloc int[256]; votes.Clear(); for (int y = low + four * 4; y <= Math.Min(top, low + four * 4 + 3); y++) for (int x = 0; x < W; x++)
                {
                    int all = 0, most = 0; byte id = 0; for (int k = 0; k < S * S; k++) { int q = which[(y * S + k / S) * w + x * S + k % S]; if (q < 0) continue; all++; var part = body.parts[q]; int n = votes[part.id] += body.paints[part.paint].lit ? 4 : 1; if (n > most) { most = n; id = part.id; } }
                    if (all >= 6)
                    {
                        var sum = Vector3.zero; float far = 0; int n = 0; for (int k = 0; k < S * S; k++) { int at = (y * S + k / S) * w + x * S + k % S, q = which[at]; if (q < 0 || body.parts[q].id != id) continue; var now = body.paints[body.parts[q].paint]; if (now.lit) { sum += now.hue; far += depth[at]; n++; continue; } if ((k + k / S) % 2 != 0 && n > 0) continue; sum += Lit(now, face[at].normalized, depth[at] + eye.z); far += depth[at]; n++; }      // (one in two of them is enough to tell its light)
                        ids[y * W + x] = id; hues[y * W + x] = sum / n; deep[y * W + x] = far / n;
                    }
                    for (int k = 0; k < S * S && all > 0; k++) { int q = which[(y * S + k / S) * w + x * S + k % S]; if (q >= 0) votes[body.parts[q].id] = 0; }
                }
            });
            for (int y = low; y <= top; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x; if (ids[i] == 0) continue; bool Behind(int j) => ids[j] != 0 && ids[j] != ids[i] && deep[i] - deep[j] > Before;
                    float dark = x > 0 && Behind(i - 1) || x < W - 1 && Behind(i + 1) || y > 0 && Behind(i - W) || y < H - 1 && Behind(i + W) ? .42f : 1;
                    var c = hues[i]; float grey = (c.x + c.y + c.z) / 3, much = c.x > c.z ? 1.12f : 1.4f; c = Vector3.one * grey + (c - Vector3.one * grey) * much; into[i] = Nearest(c * (1.3f * 255 * dark * (.72f + .62f * (c.x * .3f + c.y * .5f + c.z * .2f))));
                }
        }

        // the light of the workshop: its paint (`paint` in taller/comun.js) without what is lost when seen so small
        static readonly Vector3 Light = new Vector3(-.35f, .85f, -.55f).normalized, Gleam = (Light + new Vector3(0, 0, -1)).normalized, Under = new Vector3(.6f, -.5f, -.3f);
        static float Ease(float a, float b, float v) { v = Mathf.Clamp01((v - a) / (b - a)); return v * v * (3 - 2 * v); }
        static Vector3 Lit(Body.Paint p, Vector3 n, float z)
        {
            if (p.lit) return p.hue; if (n.z > 0) n = n * -1; float key = Ease(-.25f, .95f, Vector3.Dot(n, Light)); key *= key; var light = new Vector3(.16f, .19f, .25f) + new Vector3(.92f, .86f, .78f) * key + new Vector3(.16f, .1f, .2f) * Mathf.Max(0, Vector3.Dot(n, Under));
            float edge = 1 + n.z; edge *= edge * edge; var c = Vector3.Scale(p.hue, light) + new Vector3(.8f, .88f, .84f) * (MathF.Pow(Mathf.Max(0, Vector3.Dot(n, Gleam)), p.polished ? 90 : 22) * p.shines * .75f) + new Vector3(.13f, .19f, .21f) * (edge * (.4f + .6f * Mathf.Max(0, n.y)));
            return c * Mathf.Lerp(.5f, 1, Ease(.67f, .04f, z));      // (what is far from us, darker)
        }
        readonly Color32[] known = new Color32[1 << 15];      // of each colour in steps of 8, which it ends in
        Color32 Nearest(Vector3 c)
        {
            int I(float v) => (int)Mathf.Min(255, v) >> 3; ref var it = ref known[I(c.x) << 10 | I(c.y) << 5 | I(c.z)]; if (it.a != 0) return it;
            float r = I(c.x) * 8 + 4, g = I(c.y) * 8 + 4, b = I(c.z) * 8 + 4, least = float.MaxValue; Color32 best = default; foreach (var p in body.near) { float R = (r + p.r) / 2, x = r - p.r, y = g - p.g, z = b - p.b, d = (2 + R / 256) * x * x + 4 * y * y + (2 + (255 - R) / 256) * z * z; if (d < least) { least = d; best = p; } }
            return it = best;
        }
    }
}
