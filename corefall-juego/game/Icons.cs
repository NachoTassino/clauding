using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Core;
using Engine;
using Module = Core.Module;

/// The icon of every projectile and module: a square of 40 in art/icons.png, painted by taller/iconos/iconos.js. art/icons.txt says which is which, by the name of its field
public static class Icons
{
    public const int Side = 40, Badge = 17;
    static readonly Dictionary<(Part, bool), Texture2D> made = new Dictionary<(Part, bool), Texture2D>();
    static Color32[] all; static int wide, high; static string[] names; static readonly Dictionary<object, string> named = Named();

    static Dictionary<object, string> Named()
    {
        var o = new Dictionary<object, string>(); foreach (var kind in new[] { typeof(Projectile), typeof(Module) }) foreach (var f in kind.GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)) if (f.GetValue(null) is Part p) o[p] = p == Module.Heavy ? "Heavy+" : f.Name;
        return o;
    }
    static Color32[] Cut(string name)
    {
        if (all == null) { string art = Path.Combine(AppContext.BaseDirectory, "art", "icons"); var t = Texture2D.Load(art + ".png") ?? throw new FileNotFoundException(art + ".png"); (all, wide, high) = (t.GetPixels32(), t.width, t.height); names = File.ReadAllLines(art + ".txt"); }
        int k = Array.IndexOf(names, name); var o = new Color32[Side * Side]; if (k < 0) throw new KeyNotFoundException("no icon of " + name); int x = k * Side % wide, y = high - Side - k * Side / wide * Side;
        for (int v = 0; v < Side; v++) Array.Copy(all, (y + v) * wide + x, o, v * Side, Side); return o;
    }
    // smaller, each dot the mean of those it covers
    static Color32[] Shrunk(Color32[] from, int to)
    {
        var o = new Color32[to * to]; float step = Side / (float)to;
        for (int y = 0; y < to; y++) for (int x = 0; x < to; x++)
        {
            float r = 0, g = 0, b = 0, a = 0; for (int v = (int)(y * step); v < (y + 1) * step; v++) for (int u = (int)(x * step); u < (x + 1) * step; u++) { float part = (Math.Min(v + 1, (y + 1) * step) - Math.Max(v, y * step)) * (Math.Min(u + 1, (x + 1) * step) - Math.Max(u, x * step)); var c = from[v * Side + u]; float w = part * c.a; r += c.r * w; g += c.g * w; b += c.b * w; a += w; }
            if (a > 0) o[y * to + x] = new Color32((byte)(r / a), (byte)(g / a), (byte)(b / a), (byte)(a / (step * step)));
        }
        return o;
    }

    // `half`: 20 to a side, for a narrow window and for the ground
    public static Texture2D Of(Part p, bool half = false)
    {
        if (made.TryGetValue((p, half), out var ready)) return ready;
        var plain = p == Projectile.Trigger || p == Projectile.Timed ? Projectile.Bolt : p is Projectile { of: not null } c ? c.of : p; var dots = Cut(named[plain]);
        // one that carries has a badge in the corner
        if (plain != p) { var badge = Shrunk(Cut(p == Projectile.Timed || p is Projectile { timer: > 0 } ? "badge-timer" : "badge-trigger"), Badge); for (int v = 0; v < Badge; v++) for (int u = 0; u < Badge; u++) { var b = badge[v * Badge + u]; ref var d = ref dots[(Side - Badge + v) * Side + Side - Badge + u]; float a = b.a / 255f; d = new Color32((byte)Mathf.Lerp(d.r, b.r, a), (byte)Mathf.Lerp(d.g, b.g, a), (byte)Mathf.Lerp(d.b, b.b, a), Math.Max(d.a, b.a)); } }
        int side = half ? Side / 2 : Side; var picture = new Texture2D(side, side); picture.SetPixels32(half ? Shrunk(dots, side) : dots); picture.Apply(); return made[(p, half)] = picture;
    }
}
