using System;
using System.Threading.Tasks;
using Core;
using Engine;

// What is seen behind the room, where there is nothing: only a picture, darker and softer than what one can touch. Each is a place in space
// of the stuff the ground there is made of: a sky, the land far off in flat black shapes on its haze, and the land near by. Nothing in the sky is an object. Two sheets as wide as Skin's
// textures: the near one, the rock at the back of the cave, stands still with the room and lets the far one through its holes; the far one, the sky,
// goes along with the view, and so looks far away. Lights fall on both. A new one is a row in `All`.
public static class Backdrop
{
    public const int W = 1024, H = 512;
    const float Follows = .72f;                 // how much of the way of the view the sky goes with it
    public class Look { public string name, file; public float takes = 1;       // how much of the light that falls on it is seen
         public Color32[] near, far; }

    public static readonly Look[] All =
    {
        new Look { name = "Sin fondo" },
        new Look { name = "Asteroide", file = "asteroid" },
        new Look { name = "Luna gris", file = "moon", takes = 1.7f },
        new Look { name = "Basalto", file = "basalt" },
        new Look { name = "Luna de hielo", file = "ice" },
        new Look { name = "Geoda", file = "geode" },
        new Look { name = "Desierto de óxido", file = "rust" },
    };
    // read apart, the first time it is asked for; until then the one before is seen
    static int chosen, shown; static Task painting;
    public static int Chosen
    {
        get => chosen;
        set
        {
            chosen = (value % All.Length + All.Length) % All.Length; var l = All[chosen]; if (l.near != null || l.file == null) { shown = chosen; return; } var before = painting;
            painting = Task.Run(() => { before?.Wait(); if (l.near != null) return; var far = Of(l.file + "-far"); var near = Of(l.file + "-near"); if (far == null || near == null) return; l.far = far; System.Threading.Volatile.Write(ref l.near, near); });
        }
    }
    static Color32[] Of(string name) { string file = System.IO.Path.Combine(AppContext.BaseDirectory, "art", "backdrops", name + ".png"); var t = Texture2D.Load(file); if (t != null && t.width == W && t.height == H) return t.GetPixels32(); Program.Log("no backdrop of 1024 x 512: " + file); return null; }
    public static void Wait() { painting?.Wait(); if (All[chosen].near != null || All[chosen].file == null) shown = chosen; }
    public static bool Shows { get { if (shown != chosen && All[chosen].near != null) shown = chosen; return All[shown].near != null; } }

    // the row y of it, from the column `from` on; what light falls on each cell brightens it
    public static void Row(Color32[] into, int start, int y, int from, int count, Glow glow)
    {
        var l = All[shown]; int shift = Mathf.FloorToInt(from * Follows), row = (y & H - 1) * W; var light = new Glow.Ray(glow, from, y);
        for (int k = 0; k < count; k++)
        {
            int x = from + k; var c = l.near[row + (x & W - 1)]; if (c.a == 0) c = l.far[row + (x - shift & W - 1)];
            var g = light.Next(); if (g.x + g.y + g.z > .02f) c = new Color32(Lit(c.r, g.x, l.takes), Lit(c.g, g.y, l.takes), Lit(c.b, g.z, l.takes), 255);
            into[start + k] = c;
        }
    }
    static byte Lit(byte c, float by, float takes) { int v = (int)(c * (1 + by * takes) + by * 7); return (byte)(v > 255 ? 255 : v); }
}
