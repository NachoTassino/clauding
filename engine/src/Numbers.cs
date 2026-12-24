using System;

// Vectors, colours, turns and dice, with the names and the ways the game already uses: those of Unity, where it began
namespace UnityEngine
{
    public static class Mathf
    {
        public const float PI = (float)Math.PI, Deg2Rad = PI / 180, Rad2Deg = 180 / PI;
        public static float Min(float a, float b) => a < b ? a : b;
        public static float Max(float a, float b) => a > b ? a : b;
        public static int Min(int a, int b) => a < b ? a : b;
        public static int Max(int a, int b) => a > b ? a : b;
        public static float Abs(float v) => MathF.Abs(v);
        public static int Abs(int v) => Math.Abs(v);
        public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
        public static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v;
        public static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float Sin(float v) => MathF.Sin(v);
        public static float Cos(float v) => MathF.Cos(v);
        public static float Atan2(float y, float x) => MathF.Atan2(y, x);
        public static float Sqrt(float v) => MathF.Sqrt(v);
        public static float Exp(float v) => MathF.Exp(v);
        public static float Pow(float v, float p) => MathF.Pow(v, p);
        public static float Sign(float v) => v >= 0 ? 1 : -1;
        public static float Floor(float v) => MathF.Floor(v);
        public static float Ceil(float v) => MathF.Ceiling(v);
        public static float Round(float v) => MathF.Round(v);
        public static int FloorToInt(float v) => (int)MathF.Floor(v);
        public static int CeilToInt(float v) => (int)MathF.Ceiling(v);
        public static int RoundToInt(float v) => (int)MathF.Round(v);
        public static float Repeat(float t, float length) => Clamp(t - MathF.Floor(t / length) * length, 0, length);
        public static float DeltaAngle(float a, float b) { float d = Repeat(b - a, 360); return d > 180 ? d - 360 : d; }
        public static float MoveTowards(float a, float b, float most) => Abs(b - a) <= most ? b : a + Sign(b - a) * most;
        public static float SmoothStep(float a, float b, float t) { t = Clamp01(t); t = t * t * (3 - 2 * t); return b * t + a * (1 - t); }

        // Perlin's own, brought to 0..1
        static readonly byte[] order = { 151,160,137,91,90,15,131,13,201,95,96,53,194,233,7,225,140,36,103,30,69,142,8,99,37,240,21,10,23,190,6,148,247,120,234,75,0,26,197,62,94,252,219,203,117,35,11,32,57,177,33,
            88,237,149,56,87,174,20,125,136,171,168,68,175,74,165,71,134,139,48,27,166,77,146,158,231,83,111,229,122,60,211,133,230,220,105,92,41,55,46,245,40,244,102,143,54,65,25,63,161,1,216,80,73,209,76,132,187,208,
            89,18,169,200,196,135,130,116,188,159,86,164,100,109,198,173,186,3,64,52,217,226,250,124,123,5,202,38,147,118,126,255,82,85,212,207,206,59,227,47,16,58,17,182,189,28,42,223,183,170,213,119,248,152,2,44,154,163,
            70,221,153,101,155,167,43,172,9,129,22,39,253,19,98,108,110,79,113,224,232,178,185,112,104,218,246,97,228,251,34,242,193,238,210,144,12,191,179,162,241,81,51,145,235,249,14,239,107,49,192,214,31,181,199,106,157,
            184,84,204,176,115,121,50,45,127,4,150,254,138,236,205,93,222,114,67,29,24,72,243,141,128,195,78,66,215,61,156,180 };
        public static float PerlinNoise(float x, float y)
        {
            x = Abs(x); y = Abs(y); int X = (int)x & 255, Y = (int)y & 255; x -= (int)x; y -= (int)y;
            int P(int i) => order[i & 255];
            float Fade(float t) => t * t * t * (t * (t * 6 - 15) + 10);
            float Grad(int h, float a, float b) { h &= 15; float u = h < 8 ? a : b, v = h < 4 ? b : h == 12 || h == 14 ? a : 0; return ((h & 1) == 0 ? u : -u) + ((h & 2) == 0 ? v : -v); }
            float fu = Fade(x), fv = Fade(y); int A = P(X) + Y, B = P(X + 1) + Y;
            float low = Grad(P(P(A)), x, y) + fu * (Grad(P(P(B)), x - 1, y) - Grad(P(P(A)), x, y)), high = Grad(P(P(A + 1)), x, y - 1) + fu * (Grad(P(P(B + 1)), x - 1, y - 1) - Grad(P(P(A + 1)), x, y - 1));
            return (low + fv * (high - low) + .69f) / 1.483f;
        }
    }

    public static class Random
    {
        static uint x, y, z, w;
        static Random() => InitState(Environment.TickCount);
        public static void InitState(int seed) { x = (uint)seed; y = 1812433253u * x + 1; z = 1812433253u * y + 1; w = 1812433253u * z + 1; }
        static uint Next() { uint t = x ^ x << 11; x = y; y = z; z = w; return w = w ^ w >> 19 ^ t ^ t >> 8; }
        public static float value => (Next() & 0x7fffff) / 8388607f;
        public static float Range(float a, float b) { float v = value; return a * v + b * (1 - v); }
        public static int Range(int a, int b) => b <= a ? a : a + (int)(Next() % (uint)(b - a));
        public static Vector2 insideUnitCircle { get { float a = value * 2 * Mathf.PI, r = Mathf.Sqrt(value); return new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r); } }
    }

    public struct Vector2 : IEquatable<Vector2>
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero => default; public static Vector2 one => new Vector2(1, 1);
        public static Vector2 up => new Vector2(0, 1); public static Vector2 down => new Vector2(0, -1); public static Vector2 left => new Vector2(-1, 0); public static Vector2 right => new Vector2(1, 0);
        public float sqrMagnitude => x * x + y * y; public float magnitude => MathF.Sqrt(x * x + y * y);
        public Vector2 normalized { get { float m = magnitude; return m > 1e-5f ? new Vector2(x / m, y / m) : default; } }
        public static float Dot(Vector2 a, Vector2 b) => a.x * b.x + a.y * b.y;
        public static float Distance(Vector2 a, Vector2 b) => (a - b).magnitude;
        public static Vector2 Lerp(Vector2 a, Vector2 b, float t) { t = Mathf.Clamp01(t); return new Vector2(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t); }
        public static Vector2 ClampMagnitude(Vector2 v, float most) => v.sqrMagnitude > most * most ? v.normalized * most : v;
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y);
        public static Vector2 operator -(Vector2 a) => new Vector2(-a.x, -a.y);
        public static Vector2 operator *(Vector2 a, float k) => new Vector2(a.x * k, a.y * k);
        public static Vector2 operator *(float k, Vector2 a) => a * k;
        public static Vector2 operator *(Vector2 a, Vector2 b) => new Vector2(a.x * b.x, a.y * b.y);
        public static Vector2 operator /(Vector2 a, float k) => new Vector2(a.x / k, a.y / k);
        public static bool operator ==(Vector2 a, Vector2 b) => (a - b).sqrMagnitude < 9.99999944e-11f;
        public static bool operator !=(Vector2 a, Vector2 b) => !(a == b);
        public static implicit operator Vector3(Vector2 v) => new Vector3(v.x, v.y, 0);
        public static implicit operator Vector2(Vector3 v) => new Vector2(v.x, v.y);
        public bool Equals(Vector2 o) => x == o.x && y == o.y; public override bool Equals(object o) => o is Vector2 v && Equals(v); public override int GetHashCode() => HashCode.Combine(x, y);
        public override string ToString() => FormattableString.Invariant($"({x:0.00}, {y:0.00})");
    }

    public struct Vector2Int : IEquatable<Vector2Int>
    {
        public int x, y;
        public Vector2Int(int x, int y) { this.x = x; this.y = y; }
        public static Vector2Int one => new Vector2Int(1, 1);
        public static Vector2Int Min(Vector2Int a, Vector2Int b) => new Vector2Int(Math.Min(a.x, b.x), Math.Min(a.y, b.y));
        public static Vector2Int Max(Vector2Int a, Vector2Int b) => new Vector2Int(Math.Max(a.x, b.x), Math.Max(a.y, b.y));
        public static Vector2Int operator +(Vector2Int a, Vector2Int b) => new Vector2Int(a.x + b.x, a.y + b.y);
        public static Vector2Int operator -(Vector2Int a, Vector2Int b) => new Vector2Int(a.x - b.x, a.y - b.y);
        public static bool operator ==(Vector2Int a, Vector2Int b) => a.Equals(b); public static bool operator !=(Vector2Int a, Vector2Int b) => !a.Equals(b);
        public bool Equals(Vector2Int o) => x == o.x && y == o.y; public override bool Equals(object o) => o is Vector2Int v && Equals(v); public override int GetHashCode() => HashCode.Combine(x, y);
    }

    public struct Vector3 : IEquatable<Vector3>
    {
        public float x, y, z;
        public Vector3(float x, float y, float z = 0) { this.x = x; this.y = y; this.z = z; }
        public float this[int i] { get => i == 0 ? x : i == 1 ? y : z; set { if (i == 0) x = value; else if (i == 1) y = value; else z = value; } }
        public static Vector3 zero => default; public static Vector3 one => new Vector3(1, 1, 1);
        public static Vector3 up => new Vector3(0, 1, 0); public static Vector3 down => new Vector3(0, -1, 0); public static Vector3 right => new Vector3(1, 0, 0); public static Vector3 forward => new Vector3(0, 0, 1);
        public float sqrMagnitude => x * x + y * y + z * z; public float magnitude => MathF.Sqrt(sqrMagnitude);
        public Vector3 normalized { get { float m = magnitude; return m > 1e-5f ? this / m : default; } }
        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static Vector3 Scale(Vector3 a, Vector3 b) => new Vector3(a.x * b.x, a.y * b.y, a.z * b.z);
        public static Vector3 Min(Vector3 a, Vector3 b) => new Vector3(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Min(a.z, b.z));
        public static Vector3 Max(Vector3 a, Vector3 b) => new Vector3(Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y), Mathf.Max(a.z, b.z));
        public static Vector3 ProjectOnPlane(Vector3 v, Vector3 n) { float d = Dot(n, n); return d < 1e-12f ? v : v - n * (Dot(v, n) / d); }
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) { t = Mathf.Clamp01(t); return new Vector3(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, a.z + (b.z - a.z) * t); }
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator -(Vector3 a) => new Vector3(-a.x, -a.y, -a.z);
        public static Vector3 operator *(Vector3 a, float k) => new Vector3(a.x * k, a.y * k, a.z * k);
        public static Vector3 operator *(float k, Vector3 a) => a * k;
        public static Vector3 operator /(Vector3 a, float k) => new Vector3(a.x / k, a.y / k, a.z / k);
        public static bool operator ==(Vector3 a, Vector3 b) => (a - b).sqrMagnitude < 9.99999944e-11f; public static bool operator !=(Vector3 a, Vector3 b) => !(a == b);
        public bool Equals(Vector3 o) => x == o.x && y == o.y && z == o.z; public override bool Equals(object o) => o is Vector3 v && Equals(v); public override int GetHashCode() => HashCode.Combine(x, y, z);
    }

    public struct Vector4 { public float x, y, z, w; public Vector4(float x, float y, float z, float w = 0) { this.x = x; this.y = y; this.z = z; this.w = w; } }

    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1, 1, 1); public static Color black => new Color(0, 0, 0); public static Color clear => default; public static Color gray => new Color(.5f, .5f, .5f); public static Color red => new Color(1, 0, 0);
        public static Color Lerp(Color p, Color q, float t) { t = Mathf.Clamp01(t); return new Color(p.r + (q.r - p.r) * t, p.g + (q.g - p.g) * t, p.b + (q.b - p.b) * t, p.a + (q.a - p.a) * t); }
        public static Color operator *(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a * k);
        public static Color operator *(Color c, Color d) => new Color(c.r * d.r, c.g * d.g, c.b * d.b, c.a * d.a);
        public static Color operator +(Color c, Color d) => new Color(c.r + d.r, c.g + d.g, c.b + d.b, c.a + d.a);
        public static implicit operator Vector4(Color c) => new Vector4(c.r, c.g, c.b, c.a);
    }

    public struct Color32
    {
        public byte r, g, b, a;
        public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color32 Lerp(Color32 p, Color32 q, float t) { t = Mathf.Clamp01(t); return new Color32((byte)(p.r + (q.r - p.r) * t), (byte)(p.g + (q.g - p.g) * t), (byte)(p.b + (q.b - p.b) * t), (byte)(p.a + (q.a - p.a) * t)); }
        static byte By(float v) => (byte)MathF.Round(Mathf.Clamp01(v) * 255);
        public static implicit operator Color32(Color c) => new Color32(By(c.r), By(c.g), By(c.b), By(c.a));
        public static implicit operator Color(Color32 c) => new Color(c.r / 255f, c.g / 255f, c.b / 255f, c.a / 255f);
    }

    public struct Rect
    {
        public float x, y, width, height;
        public Rect(float x, float y, float width, float height) { this.x = x; this.y = y; this.width = width; this.height = height; }
        public Rect(Vector2 at, Vector2 size) : this(at.x, at.y, size.x, size.y) { }
        public float xMin => x; public float yMin => y; public float xMax => x + width; public float yMax => y + height;
        public Vector2 center => new Vector2(x + width / 2, y + height / 2); public Vector2 size => new Vector2(width, height); public Vector2 position => new Vector2(x, y);
        public bool Contains(Vector2 p) => p.x >= x && p.x < xMax && p.y >= y && p.y < yMax;
        public bool Overlaps(Rect o) => o.xMax > x && o.x < xMax && o.yMax > y && o.y < yMax;
        public override string ToString() => FormattableString.Invariant($"(x:{x:0.00}, y:{y:0.00}, width:{width:0.00}, height:{height:0.00})");
    }

    public struct Quaternion
    {
        public float x, y, z, w;
        public Quaternion(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static Quaternion identity => new Quaternion(0, 0, 0, 1);
        public static Quaternion Euler(float x, float y, float z)
        {
            Quaternion About(float a, int k) { a *= Mathf.Deg2Rad / 2; float s = Mathf.Sin(a); return new Quaternion(k == 0 ? s : 0, k == 1 ? s : 0, k == 2 ? s : 0, Mathf.Cos(a)); }
            return About(y, 1) * About(x, 0) * About(z, 2);
        }
        public static Quaternion LookRotation(Vector3 ahead, Vector3 up)
        {
            var f = ahead.normalized; if (f == Vector3.zero) return identity;
            var r = Vector3.Cross(up, f).normalized; if (r == Vector3.zero) r = Vector3.Cross(Mathf.Abs(f.y) < .9f ? Vector3.up : Vector3.right, f).normalized;
            var u = Vector3.Cross(f, r); float t = r.x + u.y + f.z;
            if (t > 0) { float s = Mathf.Sqrt(t + 1) * 2; return new Quaternion((u.z - f.y) / s, (f.x - r.z) / s, (r.y - u.x) / s, s / 4); }
            if (r.x > u.y && r.x > f.z) { float s = Mathf.Sqrt(1 + r.x - u.y - f.z) * 2; return new Quaternion(s / 4, (u.x + r.y) / s, (f.x + r.z) / s, (u.z - f.y) / s); }
            if (u.y > f.z) { float s = Mathf.Sqrt(1 + u.y - r.x - f.z) * 2; return new Quaternion((u.x + r.y) / s, s / 4, (f.y + u.z) / s, (f.x - r.z) / s); }
            { float s = Mathf.Sqrt(1 + f.z - r.x - u.y) * 2; return new Quaternion((f.x + r.z) / s, (f.y + u.z) / s, s / 4, (r.y - u.x) / s); }
        }
        public Quaternion Back => new Quaternion(-x, -y, -z, w);
        public static Quaternion operator *(Quaternion a, Quaternion b) => new Quaternion(a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y, a.w * b.y + a.y * b.w + a.z * b.x - a.x * b.z, a.w * b.z + a.z * b.w + a.x * b.y - a.y * b.x, a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z);
        public static Vector3 operator *(Quaternion q, Vector3 v) { var u = new Vector3(q.x, q.y, q.z); var t = 2 * Vector3.Cross(u, v); return v + q.w * t + Vector3.Cross(u, t); }
    }

    // three rows of a turn with a scale, and where it is put
    public struct Matrix4x4
    {
        public Vector3 a, b, c, at;                 // where each axis goes, and the origin
        public static Matrix4x4 identity => new Matrix4x4 { a = Vector3.right, b = Vector3.up, c = Vector3.forward };
        public static Matrix4x4 Scale(Vector3 s) => new Matrix4x4 { a = new Vector3(s.x, 0), b = new Vector3(0, s.y), c = new Vector3(0, 0, s.z) };
        public static Matrix4x4 TRS(Vector3 at, Quaternion q, Vector3 s) => new Matrix4x4 { a = q * Vector3.right * s.x, b = q * Vector3.up * s.y, c = q * Vector3.forward * s.z, at = at };
        public Vector3 MultiplyVector(Vector3 v) => a * v.x + b * v.y + c * v.z;
        public Vector3 MultiplyPoint3x4(Vector3 v) => MultiplyVector(v) + at;
        public static Matrix4x4 operator *(Matrix4x4 m, Matrix4x4 n) => new Matrix4x4 { a = m.MultiplyVector(n.a), b = m.MultiplyVector(n.b), c = m.MultiplyVector(n.c), at = m.MultiplyPoint3x4(n.at) };
        public Matrix4x4 inverse
        {
            get
            {
                var u = Vector3.Cross(b, c); var v = Vector3.Cross(c, a); var w = Vector3.Cross(a, b); float d = Vector3.Dot(a, u); if (d == 0) return default; u = u / d; v = v / d; w = w / d;
                return new Matrix4x4 { a = new Vector3(u.x, v.x, w.x), b = new Vector3(u.y, v.y, w.y), c = new Vector3(u.z, v.z, w.z), at = new Vector3(-Vector3.Dot(u, at), -Vector3.Dot(v, at), -Vector3.Dot(w, at)) };
            }
        }
    }
}
