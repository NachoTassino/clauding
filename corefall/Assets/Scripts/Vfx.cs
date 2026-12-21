using System.Collections.Generic;
using UnityEngine;

// Pixel effects. Particles are drawn by Pixels.cs at one art pixel per cell, in two kinds (pixelfx's two buffers):
// light, added on top and glowing (sparks, flashes, fire), and matter, solid pixels that dither away as they fade (smoke,
// debris). Every effect is a recipe in Recipes: a list of emitters. To change how something looks, edit its numbers there;
// to add one, add a recipe and call Play(name, ...).
public class Vfx : MonoBehaviour
{
    // dark to bright: a particle walks down its ramp as it ages (bright when born, darkest when it dies)
    public static readonly Color[] Fire = { H(0x2a0a12), H(0x7a1a12), H(0xd8461a), H(0xffa030), H(0xfff0b0), H(0xffffff) };
    public static readonly Color[] Plasma = { H(0x120a3a), H(0x2a2aa0), H(0x3a8cff), H(0x8cf0ff), H(0xffffff) };
    public static readonly Color[] Volt = { H(0x1a2a5a), H(0x4a7aff), H(0xb0e0ff), H(0xffffff) };
    public static readonly Color[] Smoke = { H(0x0c0c10), H(0x1e1e24), H(0x34343c), H(0x4c4c56) };
    public static readonly Color[] Steel = { H(0x1c1e24), H(0x3a3e48), H(0x6a707c), H(0xa8b0bc) };

    public class Emitter
    {
        public int count = 1;
        public float speed, speed2, life = .3f, life2 = .3f, size = 1, size2 = 1;   // size in art pixels
        public float spread = 360;           // degrees around the direction
        public float gravity, drag, grow;   // grow: size change over a lifetime (-1 shrinks to nothing)
        public float jitter;                 // spawn scatter, metres
        public bool light = true, streak;    // streaks stretch along their velocity
        public Color[] ramp;                 // null: built from the effect's tint
    }

    public class Recipe
    {
        public Emitter[] emitters;
        public float flash, flashRange;      // a short light in the light map (multiplied by the tint for tinted recipes)
        public Color flashColor = Color.white;
    }

    public static readonly Dictionary<string, Recipe> Recipes = new Dictionary<string, Recipe>
    {
        // a gun going off: a hard white core and a few short streaks along the barrel
        ["muzzle"] = new Recipe { emitters = new[] {
            new Emitter { count = 1, life = .05f, life2 = .05f, size = 3, size2 = 3, grow = -1 },
            new Emitter { count = 4, speed = 4, speed2 = 9, life = .05f, life2 = .1f, spread = 30, streak = true } } },
        // a shot striking rock: a one-frame white hit, sparks thrown back and a few crumbs of matter
        ["hit"] = new Recipe { emitters = new[] {
            new Emitter { count = 1, life = .04f, life2 = .04f, size = 3, size2 = 3 },
            new Emitter { count = 6, speed = 3, speed2 = 8, life = .1f, life2 = .25f, spread = 140, gravity = 9, streak = true },
            new Emitter { count = 3, speed = 1, speed2 = 4, life = .3f, life2 = .6f, spread = 160, gravity = 14, light = false, ramp = Steel } } },
        // a creature hit: sparks of its own colour
        ["hurt"] = new Recipe { emitters = new[] {
            new Emitter { count = 5, speed = 2, speed2 = 6, life = .12f, life2 = .3f, spread = 120, gravity = 9, streak = true } } },
        // a creature dies: a burst of light and chunks of it that fall and fade
        ["death"] = new Recipe { emitters = new[] {
            new Emitter { count = 1, life = .08f, life2 = .08f, size = 6, size2 = 6, grow = -1 },
            new Emitter { count = 10, speed = 3, speed2 = 8, life = .3f, life2 = .7f, gravity = 9, streak = true },
            new Emitter { count = 8, speed = 2, speed2 = 6, life = .6f, life2 = 1.1f, size = 1, size2 = 2, gravity = 14, light = false } } },
        // the blast: white core, a shrinking fireball, sparks, rising smoke and debris
        ["explosion"] = new Recipe { flash = 1, flashRange = 10, flashColor = new Color(1f, .6f, .25f), emitters = new[] {
            new Emitter { count = 1, life = .1f, life2 = .1f, size = 14, size2 = 14, grow = -1, ramp = Fire },
            new Emitter { count = 16, speed = 1, speed2 = 6, life = .25f, life2 = .55f, size = 4, size2 = 8, drag = 4, grow = -1, jitter = .3f, ramp = Fire },
            new Emitter { count = 18, speed = 8, speed2 = 17, life = .25f, life2 = .6f, gravity = 9, drag = 1, streak = true, ramp = Fire },
            new Emitter { count = 10, speed = .5f, speed2 = 2.5f, life = .9f, life2 = 1.8f, size = 4, size2 = 7, gravity = -1.5f, drag = 2, grow = .6f, jitter = .5f, light = false, ramp = Smoke },
            new Emitter { count = 10, speed = 4, speed2 = 11, life = .6f, life2 = 1.2f, gravity = 14, light = false, ramp = Steel } } },
        // current arcing: cold blue streaks
        ["shock"] = new Recipe { emitters = new[] {
            new Emitter { count = 3, speed = 1, speed2 = 4, life = .08f, life2 = .2f, streak = true, ramp = Volt } } },
        // a kick landing
        ["kick"] = new Recipe { emitters = new[] {
            new Emitter { count = 1, life = .05f, life2 = .05f, size = 4, size2 = 4, grow = -1 },
            new Emitter { count = 5, speed = 2, speed2 = 5, life = .1f, life2 = .2f, spread = 70, streak = true } } },
    };

    class P { public Vector2 pos, vel; public float age, life, size, grow, gravity, drag; public bool light, streak; public Color[] ramp; }

    readonly List<P> live = new List<P>();
    Mesh mesh; readonly List<Vector3> verts = new List<Vector3>(); readonly List<Color> cols = new List<Color>();
    readonly List<Vector2> uvs = new List<Vector2>(), corners = new List<Vector2>(); readonly List<int> tris = new List<int>();
    public System.Action<Vector2, Color, float> onFlash;      // the game turns a recipe's flash into a light-map lamp
    public int Count => live.Count;
    const int Most = 2500;

    void Awake()
    {
        mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.MarkDynamic();
        var go = new GameObject("vfx", typeof(MeshFilter), typeof(MeshRenderer)) { layer = Pixels.FxLayer };
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        go.GetComponent<MeshRenderer>().sharedMaterial = new Material(Resources.Load<Shader>("Vfx"));
    }

    // dir: which way the effect faces (its emitters spread around it); tint: colour for emitters without their own ramp
    // scale: 1 is the recipe as written; a bigger blast passes its radius over the recipe's own (more, bigger, faster)
    public void Play(string name, Vector3 at, Vector3 dir, Color tint, float scale = 1)
    {
        var r = Recipes[name];
        float baseAngle = dir.sqrMagnitude > 1e-4f ? Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg : 90;
        var tinted = Ramp(tint);
        foreach (var e in r.emitters)
            for (int i = 0, n = Mathf.Max(1, Mathf.RoundToInt(e.count * Mathf.Min(scale, 3))); i < n; i++)
            {
                float a = (baseAngle + Random.Range(-.5f, .5f) * e.spread) * Mathf.Deg2Rad;
                var v = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(e.speed, e.speed2) * Mathf.Sqrt(scale);
                Add((Vector2)at + Random.insideUnitCircle * e.jitter * scale, v, Random.Range(e.life, e.life2), Random.Range(e.size, e.size2) * Mathf.Sqrt(scale),
                    e.ramp ?? tinted, e.light, e.streak, e.gravity, e.drag, e.grow);
            }
        if (r.flash > 0) onFlash?.Invoke(at, r.flashColor * r.flash, r.flashRange * scale);
    }

    // one particle: the old Spark (a light streak of one colour)
    public void Spark(Vector3 at, Color c, Vector3 vel, float life, float sizeMetres) =>
        Add(at, vel, life, Mathf.Max(1, sizeMetres / Pixels.Cell * .5f), Ramp(c), true, vel.sqrMagnitude > 4, 9, 0, 0);

    void Add(Vector2 at, Vector2 vel, float life, float size, Color[] ramp, bool light, bool streak, float gravity, float drag, float grow)
    {
        if (live.Count >= Most) return;
        live.Add(new P { pos = at, vel = vel, life = life, size = size, ramp = ramp, light = light, streak = streak, gravity = gravity, drag = drag, grow = grow });
    }

    static readonly Dictionary<Color, Color[]> ramps = new Dictionary<Color, Color[]>();
    static Color[] Ramp(Color c)
    {
        if (ramps.TryGetValue(c, out var r)) return r;
        return ramps[c] = new[] { c * .25f, c * .6f, c, Color.Lerp(c, Color.white, .55f), Color.white };
    }

    static Color H(int rgb) => new Color((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f);

    public void Clear() { live.Clear(); cells.Clear(); }

    // one solid pixel of matter for this frame only (thrown sand and liquid, which the world moves itself)
    readonly List<(Vector2 at, Color c)> cells = new List<(Vector2, Color)>();
    public void Cell(Vector2 at, Color c) => cells.Add((at, c));

    void LateUpdate()
    {
        float dt = Mathf.Min(Time.deltaTime, 1f / 20);
        verts.Clear(); cols.Clear(); uvs.Clear(); corners.Clear(); tris.Clear();
        float cell = Pixels.Cell, z = World.S * .5f;
        for (int i = live.Count - 1; i >= 0; i--)
        {
            var p = live[i];
            p.age += dt;
            if (p.age >= p.life) { live[i] = live[live.Count - 1]; live.RemoveAt(live.Count - 1); continue; }
            p.vel += (Vector2)Rig.Down(p.pos) * p.gravity * dt;          // towards a planetoid's core
            p.vel *= 1 / (1 + p.drag * dt);
            p.pos += p.vel * dt;
            float t = p.age / p.life;
            // bright when born, down the ramp as it dies; matter fades by dithering, light by dimming
            float heat = (1 - t) * (1 - t) * (1 - t);                // white only in the first instants: the hottest core
            var c = p.ramp[Mathf.Clamp(Mathf.FloorToInt(heat * p.ramp.Length), 0, p.ramp.Length - 1)];
            float fade = 1 - t * t;
            float size = Mathf.Max(1, p.size * (1 + p.grow * t)) * cell;
            Vector2 along = p.streak ? p.vel * .03f : Vector2.zero;
            if (along.sqrMagnitude < cell * cell) along = p.streak ? (p.vel.sqrMagnitude > 0 ? p.vel.normalized * cell : Vector2.zero) : Vector2.zero;
            Vector2 side = p.streak && p.vel.sqrMagnitude > 0 ? new Vector2(-p.vel.y, p.vel.x).normalized * cell * .5f : new Vector2(size * .5f, 0);
            Vector2 up = p.streak ? along * .5f : new Vector2(0, size * .5f);
            int b = verts.Count;
            verts.Add(new Vector3(p.pos.x - side.x - up.x, p.pos.y - side.y - up.y, z)); verts.Add(new Vector3(p.pos.x + side.x - up.x, p.pos.y + side.y - up.y, z));
            verts.Add(new Vector3(p.pos.x + side.x + up.x, p.pos.y + side.y + up.y, z)); verts.Add(new Vector3(p.pos.x - side.x + up.x, p.pos.y - side.y + up.y, z));
            c = c.linear; c.a = fade;                                 // ramps are authored as seen; the project renders in linear
            // uv: x is the kind (0 light, 1 matter), y says round (blobs) or square (streaks); uv2 is the corner, for the disc
            var kind = new Vector2(p.light ? 0 : 1, p.streak ? 0 : 1);
            for (int k = 0; k < 4; k++) { cols.Add(c); uvs.Add(kind); }
            corners.Add(new Vector2(-1, -1)); corners.Add(new Vector2(1, -1)); corners.Add(new Vector2(1, 1)); corners.Add(new Vector2(-1, 1));
            tris.Add(b); tris.Add(b + 2); tris.Add(b + 1); tris.Add(b); tris.Add(b + 3); tris.Add(b + 2);
        }
        foreach (var (at, col) in cells)
        {
            int b = verts.Count; float h = cell * .5f;
            verts.Add(new Vector3(at.x - h, at.y - h, z)); verts.Add(new Vector3(at.x + h, at.y - h, z)); verts.Add(new Vector3(at.x + h, at.y + h, z)); verts.Add(new Vector3(at.x - h, at.y + h, z));
            var c = col.linear; c.a = 1;
            for (int k = 0; k < 4; k++) { cols.Add(c); uvs.Add(new Vector2(1, 0)); }
            corners.Add(new Vector2(-1, -1)); corners.Add(new Vector2(1, -1)); corners.Add(new Vector2(1, 1)); corners.Add(new Vector2(-1, 1));
            tris.Add(b); tris.Add(b + 2); tris.Add(b + 1); tris.Add(b); tris.Add(b + 3); tris.Add(b + 2);
        }
        cells.Clear();
        mesh.Clear();
        mesh.SetVertices(verts); mesh.SetColors(cols); mesh.SetUVs(0, uvs); mesh.SetUVs(1, corners); mesh.SetTriangles(tris, 0);
        mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 100000);
    }
}
