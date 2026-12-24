using System.Collections.Generic;
using Core;
using UnityEngine;

// The projectiles in the air. They are not in the grid: each goes along its way cell by cell, and strikes the first thing that stands,
// terrain, powder or object. Gas and flames they go through, and liquid, which slows them.
public class Shots
{
    struct Shot { public Vector2 at, speed; public int age, life; public float gone, began; public int bounced; public Projectile kind; }
    readonly List<Shot> list = new List<Shot>();
    readonly List<(Vector2 at, int r, int age, Color hue)> rings = new List<(Vector2, int, int, Color)>();      // of those that go off
    public int Count => list.Count;
    public float Reached { get { float x = 0; foreach (var s in list) x = Mathf.Max(x, s.at.x); return x; } }      // the furthest to the right: for the self-test
    public float Height => list.Count == 0 ? 0 : list[0].at.y;
    const float Wet = .1f;                     // the share of its speed it loses in a step inside a liquid

    public static bool Stops(Cells grid, float x, float y)
    {
        int X = Mathf.FloorToInt(x), Y = Mathf.FloorToInt(y); var kind = grid.KindAt(X, Y);
        return (kind == Kind.Static || kind == Kind.Powder) && grid.Get(X, Y) != Mat.Actor;
    }

    // from his shoulder to the muzzle first: with a wall in between, it strikes that
    public void Launch(Cells grid, Vector2 shoulder, Vector2 way, float muzzle, Projectile kind, float faster)
    {
        float far = 0; while (far < muzzle && !Stops(grid, shoulder.x + way.x * (far + 1), shoulder.y + way.y * (far + 1))) far++;
        float fast = Random.Range(kind.slowest, kind.fastest) * faster;
        list.Add(new Shot { at = shoulder + way * far, speed = way * fast, began = fast, life = kind.life + Random.Range(-kind.more, kind.more + 1), kind = kind });
    }

    public void Step(Cells grid, Bodies bodies, Exhaust exhaust)
    {
        // all of them move before any of them breaks something, so that those that come together strike the same thing
        var hits = new List<(Shot s, int x, int y, Bodies.Body on)>();
        for (int i = list.Count - 1; i >= 0; i--)
        {
            var s = list[i];
            s.speed *= 1 - s.kind.drag - (grid.KindAt(Mathf.FloorToInt(s.at.x), Mathf.FloorToInt(s.at.y)) == Kind.Liquid ? Wet : 0); s.speed.y -= s.kind.falls;
            int hops = Mathf.Max(1, Mathf.CeilToInt(s.speed.magnitude)); bool ends = false;
            for (int k = 0; k < hops && !ends; k++)
            {
                var to = s.at + s.speed / hops;
                if (!Stops(grid, to.x, to.y)) { s.at = to; s.gone += s.speed.magnitude / hops; continue; }
                int x = Mathf.FloorToInt(to.x), y = Mathf.FloorToInt(to.y);
                hits.Add((s, x, y, bodies.Holding(x, y))); ends = s.bounced == s.kind.bounces;
                if (ends) break;
                s.bounced++; s.speed = Off(grid, s.at, s.speed) * s.kind.keeps; s.gone = 0;
            }
            if (!ends && ++s.age < s.life && s.speed.magnitude > .08f) { list[i] = s; continue; }
            list.RemoveAt(i);
            // out in the air: those that go off do so just the same
            if (!ends && s.kind.hole > 0) hits.Add((s, Mathf.FloorToInt(s.at.x), Mathf.FloorToInt(s.at.y), null));
        }
        foreach (var (s, x, y, on) in hits)
        {
            Burst(exhaust, s, s.kind.bounces > 0 ? 2 : 4, Hue(s.kind));
            if (grid.In(x, y) && Stops(grid, x, y)) Burst(exhaust, s, 2, App.Colour((byte)grid.Get(x, y), 128));         // and of what it strikes
            if (s.kind.hole > 3) { rings.Add((s.at, s.kind.hole, 0, Hue(s.kind))); Burst(exhaust, s, 10, Hue(s.kind)); }
            bodies.Shot(s.at, x, y, s.speed.normalized, s.kind, s.kind.harm * (s.kind.fades ? s.speed.magnitude / s.began : 1), on);
        }
        for (int i = rings.Count - 1; i >= 0; i--) { var g = rings[i]; g.age++; if (g.age > 9) rings.RemoveAt(i); else rings[i] = g; }
    }

    // the way it goes on after striking what is before it: which way that faces is told by the cells round it that stand
    static Vector2 Off(Cells grid, Vector2 at, Vector2 speed)
    {
        int x = Mathf.FloorToInt(at.x), y = Mathf.FloorToInt(at.y); var faces = Vector2.zero;
        for (int v = -3; v <= 3; v++) for (int u = -3; u <= 3; u++) if (u * u + v * v <= 10 && Stops(grid, x + u, y + v)) faces -= new Vector2(u, v);
        faces = faces.normalized; float into = Vector2.Dot(speed, faces);
        return faces == Vector2.zero || into >= 0 ? -speed : speed - 2 * into * faces;
    }

    static Color Hue(Projectile p) => new Color((p.colour >> 16) / 255f, (p.colour >> 8 & 255) / 255f, (p.colour & 255) / 255f);
    static void Burst(Exhaust exhaust, Shot s, int sparks, Color hue) { for (int k = 0; k < sparks; k++) exhaust.Spark(s.at, hue, hue * .4f); }

    // a white head, and a tail of its colour as long as what it has just gone
    public void Draw(Color32[] pixels, Cells grid, Glow glow)
    {
        foreach (var s in list)
        {
            var hue = Hue(s.kind); int size = s.kind.size; var back = -s.speed.normalized; float tail = Mathf.Min(s.gone, 5 + s.speed.magnitude * 1.3f);
            // a round one is a ball of light; its tail is behind it
            if (size > 1)
                for (int v = -size - 2; v <= size + 2; v++)
                    for (int u = -size - 2; u <= size + 2; u++)
                    {
                        float far = Mathf.Sqrt(u * u + v * v); int x = Mathf.FloorToInt(s.at.x) + u, y = Mathf.FloorToInt(s.at.y) + v;
                        if (far > size + 2 || !grid.In(x, y) || Stops(grid, x, y)) continue;
                        int i = y * grid.W + x; pixels[i] = Color32.Lerp(pixels[i], Color.Lerp(Color.white, hue, far / size), far <= size ? 1 : .35f);
                    }
            for (int side = -1; side <= 1; side++)
                for (float d = 0; d <= tail; d++)
                {
                    if (side != 0 && d > 5 || size > 1 && d < size) { if (side != 0) break; continue; }                                             // the head is three wide
                    var p = s.at + back * d + new Vector2(-back.y, back.x) * side; int x = Mathf.FloorToInt(p.x), y = Mathf.FloorToInt(p.y);
                    if (!grid.In(x, y) || Stops(grid, p.x, p.y)) continue;
                    var c = side == 0 ? Color.Lerp(new Color(1, .97f, .9f), hue, d / 7) : hue; int i = y * grid.W + x;
                    pixels[i] = Color32.Lerp(pixels[i], c, side == 0 ? 1 - .85f * d / tail : .7f - d * .1f);
                }
            int gx = Mathf.FloorToInt(s.at.x), gy = Mathf.FloorToInt(s.at.y);
            if (grid.In(gx, gy)) glow.Lamp(gx, gy, new Vector3(hue.r, hue.g, hue.b) * (size > 1 ? 1.8f : .9f));
        }
        foreach (var (at, r, age, hue) in rings)
        {
            // a disc that opens to where it reaches, and thins out
            float edge = r * Mathf.Sqrt((age + 1) / 10f), old = age / 10f; int cx = Mathf.FloorToInt(at.x), cy = Mathf.FloorToInt(at.y);
            for (int v = -r; v <= r; v++)
                for (int u = -r; u <= r; u++)
                {
                    float far = Mathf.Sqrt(u * u + v * v); int x = cx + u, y = cy + v;
                    if (far > edge || !grid.In(x, y) || Stops(grid, x, y)) continue;
                    int i = y * grid.W + x; pixels[i] = Color32.Lerp(pixels[i], Color.Lerp(hue, Color.white, far > edge - 2 ? .6f : 0), (far > edge - 2 ? .9f : .45f) * (1 - old));
                }
            if (grid.In(cx, cy)) glow.Lamp(cx, cy, new Vector3(hue.r, hue.g, hue.b) * 5 * (1 - old));
        }
    }
}

public partial class Bodies
{
    // A projectile strikes at the cell (x, y), of the object `on` or of the terrain, or goes off there in the air. It pushes the object, and
    // takes life from a barrel; what is brittle cracks, and what is soft enough loses a bite. One that goes off does it to all within its reach
    public void Shot(Vector2 at, int x, int y, Vector2 way, Projectile p, float harm, Body on)
    {
        int cx = Mathf.FloorToInt(at.x), cy = Mathf.FloorToInt(at.y);
        if (p.splash > 0)
            foreach (var b in list)
            {
                if (b == on) continue;
                var (x0, y0, x1, y1) = Around(b); int nx = Mathf.Clamp(cx, x0, x1), ny = Mathf.Clamp(cy, y0, y1); float far = new Vector2(nx - cx, ny - cy).magnitude;
                if (far >= p.hole || !grid.Reaches(cx, cy, nx, ny, p.digs)) continue;
                b.physics.linearVelocity += (Pose(b).p - at).normalized * Mathf.Min(p.shoves * (1 - far / p.hole) / b.physics.mass, 5); b.physics.awake = true;
                if (b.barrel != null) Hurt(b, b.barrel, p.splash, Local(b, nx + .5f, ny + .5f), Facing(b, cx - nx, cy - ny));
            }
        bool cracked = false;
        if (on != null && list.Contains(on))
        {
            on.physics.linearVelocity += way * Mathf.Min(p.shoves / on.physics.mass, 5); on.physics.awake = true;
            if (on.barrel != null) Hurt(on, on.barrel, harm, Local(on, x + .5f, y + .5f), Facing(on, -way.x, -way.y));
            else cracked = Snap(on, at, p.blow);
        }
        else if (on == null) cracked = Pane(x, y) && SnapRoom(way * 6, at, p.blow);
        if (p.hole == 0 || p.hole <= 3 && (cracked || on?.barrel != null)) return;
        // (a wide one from the last free cell, as from inside the wall it would reach nothing)
        if (p.hole > 3) (x, y) = (cx, cy);
        grid.Chip(x, y, p, way.x, way.y);
        Cut(new Vector2(x + .5f, y + .5f), p.hole, p.digs);
    }
}
