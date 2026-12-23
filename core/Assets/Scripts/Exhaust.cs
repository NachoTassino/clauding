using System.Collections.Generic;
using Core;
using UnityEngine;

// The flames of the jetpack. Only drawn, with their light: they are not fire in the grid, so they burn nothing and nobody.
public class Exhaust
{
    struct Spark { public Vector2 at, speed; public int age, life; }
    readonly List<Spark> sparks = new List<Spark>();
    public int Count => sparks.Count;

    // one step of 1/60 s: two nozzles at his back while he flies
    public void Step(Cells grid, Player he, float facing)
    {
        if (he.Flying)
            for (int i = 0; i < 4; i++)
                sparks.Add(new Spark
                {
                    at = new Vector2(he.X + Player.Wide * .5f - facing * (3 + i % 2 * 3), he.Y + 11),
                    speed = new Vector2(he.Vx * .5f + Random.Range(-.35f, .35f), he.Vy * .4f - Random.Range(1.6f, 3f)), life = Random.Range(8, 20)
                });
        for (int i = sparks.Count - 1; i >= 0; i--)
        {
            var s = sparks[i];
            var next = s.at + s.speed;
            var kind = grid.KindAt(Mathf.FloorToInt(next.x), Mathf.FloorToInt(next.y));
            bool his = grid.Get(Mathf.FloorToInt(next.x), Mathf.FloorToInt(next.y)) == Mat.Actor;
            // against the ground it spreads to the sides; a liquid puts it out
            if (!his && (kind == Kind.Static || kind == Kind.Powder)) s.speed = new Vector2(Random.Range(-2.2f, 2.2f), Random.Range(0, .4f));
            else s.at = next;
            s.speed *= .95f;
            if (++s.age >= s.life || kind == Kind.Liquid) { sparks.RemoveAt(i); continue; }
            sparks[i] = s;
        }
    }

    public void Draw(Color32[] pixels, Cells grid, Glow glow)
    {
        foreach (var s in sparks)
        {
            int x0 = Mathf.FloorToInt(s.at.x), y0 = Mathf.FloorToInt(s.at.y);
            if (!grid.In(x0, y0)) continue;
            float old = s.age / (float)s.life;
            var c = old < .35f ? Color.Lerp(new Color(1, .97f, .8f), new Color(1, .75f, .25f), old / .35f) : Color.Lerp(new Color(1, .75f, .25f), new Color(.75f, .2f, .08f), (old - .35f) / .65f);
            // thick where it comes out, thin at the end
            int size = old < .5f ? 2 : 1;
            for (int y = y0; y < y0 + size; y++)
                for (int x = x0; x < x0 + size; x++)
                {
                    var kind = grid.KindAt(x, y);
                    if (kind == Kind.Empty || kind == Kind.Gas || kind == Kind.Energy || grid.Get(x, y) == Mat.Actor) pixels[y * grid.W + x] = c;
                }
            glow.Lamp(x0, y0, new Vector3(1, .55f, .18f) * (1 - old));
        }
    }
}
