using System.Collections.Generic;
using Core;
using UnityEngine;

// The projectiles in the air. They are not in the grid: each goes along its way cell by cell, and strikes the first thing that stands,
// terrain, powder or object. Gas and flames they go through, and liquid, which slows them.
public class Shots
{
    struct Shot { public Vector2 at, speed; public int age, life; public float gone; public Projectile kind; }
    readonly List<Shot> list = new List<Shot>();
    public int Count => list.Count;
    public float Reached { get { float x = 0; foreach (var s in list) x = Mathf.Max(x, s.at.x); return x; } }      // the furthest to the right: for the self-test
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
        list.Add(new Shot { at = shoulder + way * far, speed = way * Random.Range(kind.slowest, kind.fastest) * faster, life = kind.life + Random.Range(-kind.more, kind.more + 1), kind = kind });
    }

    public void Step(Cells grid, Bodies bodies, Exhaust exhaust)
    {
        // all of them move before any of them breaks something, so that those that come together strike the same thing
        var hits = new List<(Shot s, int x, int y, Bodies.Body on)>();
        for (int i = list.Count - 1; i >= 0; i--)
        {
            var s = list[i];
            s.speed *= 1 - s.kind.drag - (grid.KindAt(Mathf.FloorToInt(s.at.x), Mathf.FloorToInt(s.at.y)) == Kind.Liquid ? Wet : 0); s.speed.y -= s.kind.falls;
            int hops = Mathf.Max(1, Mathf.CeilToInt(s.speed.magnitude)); bool struck = false;
            for (int k = 0; k < hops && !struck; k++)
            {
                var to = s.at + s.speed / hops;
                if (struck = Stops(grid, to.x, to.y)) { int x = Mathf.FloorToInt(to.x), y = Mathf.FloorToInt(to.y); hits.Add((s, x, y, bodies.Holding(x, y))); }
                else { s.at = to; s.gone += s.speed.magnitude / hops; }
            }
            if (!struck && ++s.age < s.life) { list[i] = s; continue; }
            list.RemoveAt(i);
            if (!struck) Burst(exhaust, s, 3, Hue(s.kind));
        }
        foreach (var (s, x, y, on) in hits)
        {
            Burst(exhaust, s, 4, Hue(s.kind));
            if (grid.In(x, y)) Burst(exhaust, s, 2, App.Colour((byte)grid.Get(x, y), 128));         // and of what it strikes
            bodies.Shot(s.at, x, y, s.speed.normalized, s.kind, on);
        }
    }

    static Color Hue(Projectile p) => new Color((p.colour >> 16) / 255f, (p.colour >> 8 & 255) / 255f, (p.colour & 255) / 255f);
    static void Burst(Exhaust exhaust, Shot s, int sparks, Color hue) { for (int k = 0; k < sparks; k++) exhaust.Spark(s.at, hue, hue * .4f); }

    // a white head, and a tail of its colour as long as what it has just gone
    public void Draw(Color32[] pixels, Cells grid, Glow glow)
    {
        foreach (var s in list)
        {
            var hue = Hue(s.kind); var back = -s.speed.normalized; float tail = Mathf.Min(s.gone, 5 + s.speed.magnitude * 1.3f);
            for (int side = -1; side <= 1; side++)
                for (float d = 0; d <= tail; d++)
                {
                    if (side != 0 && d > 5) break;                                             // the head is three wide
                    var p = s.at + back * d + new Vector2(-back.y, back.x) * side; int x = Mathf.FloorToInt(p.x), y = Mathf.FloorToInt(p.y);
                    if (!grid.In(x, y) || Stops(grid, p.x, p.y)) continue;
                    var c = side == 0 ? Color.Lerp(new Color(1, .97f, .9f), hue, d / 7) : hue; int i = y * grid.W + x;
                    pixels[i] = Color32.Lerp(pixels[i], c, side == 0 ? 1 - .85f * d / tail : .7f - d * .1f);
                }
            int gx = Mathf.FloorToInt(s.at.x), gy = Mathf.FloorToInt(s.at.y);
            if (grid.In(gx, gy)) glow.Lamp(gx, gy, new Vector3(hue.r, hue.g, hue.b) * .9f);
        }
    }
}

public partial class Bodies
{
    // A projectile strikes at the cell (x, y), of the object `on` or of the terrain. It pushes the object, and takes life from a barrel; what
    // is brittle cracks, and what is soft enough loses a bite
    public void Shot(Vector2 at, int x, int y, Vector2 way, Projectile p, Body on)
    {
        if (on != null && list.Contains(on))
        {
            on.physics.linearVelocity += way * Mathf.Min(p.shoves / on.physics.mass, 5); on.physics.awake = true;
            if (on.barrel != null) { Hurt(on, on.barrel, p.harm, Local(on, x + .5f, y + .5f), Facing(on, -way.x, -way.y)); return; }
            if (Snap(on, at, p.blow)) return;
        }
        else if (on == null && Pane(x, y) && SnapRoom(way * 6, at, p.blow)) return;
        grid.Chip(x, y, p, way.x, way.y);
        Cut(new Vector2(x + .5f, y + .5f), p.hole, p.digs);
    }
}
