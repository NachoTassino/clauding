using System.Collections.Generic;
using Core;
using Engine;

// The jets of the jetpack: plasma it throws out of its own tank, so that it pushes in vacuum as well as in air. Two thin straight
// beams, from white through cyan to violet. Only drawn, with their light: they are not in the grid, and burn nothing and nobody.
// And the sparks of a barrel about to go, which are the same but for their colours and their weight. And the jet out of a leaking
// one: the liquid itself is in the grid, loose drops of it; this joins them into a stream.
public class Exhaust
{
    struct Ion { public Vector2 at, speed; public int age, life; public bool hot, wet; public Color hue, dying; }      // hot: a spark, which falls
    readonly List<Ion> ions = new List<Ion>();
    public void Slide(Vector2 by) { for (int k = 0; k < ions.Count; k++) { var i = ions[k]; i.at -= by; ions[k] = i; } }
    public int Count => ions.Count;
    static readonly Color White = new Color(.95f, 1, 1), Cyan = new Color(.35f, .85f, 1), Violet = new Color(.5f, .25f, 1), Last = new Color(.28f, .1f, .5f);

    // one step of 1/60 s: two nozzles at his back while he flies, turned a little against the way he goes
    public void Step(Cells grid, Player he, float facing)
    {
        for (int i = ions.Count - 1; i >= 0; i--)
        {
            var s = ions[i];
            if (s.hot || s.wet) s.speed.y -= .097f;
            if (s.wet) s.speed.x *= .97f;                                        // as the drops lose it
            var next = s.at + s.speed;
            // cell by cell to the first solid one, or it would go through a thin floor
            int x = 0, y = 0, far = Mathf.Max(1, Mathf.CeilToInt(s.speed.magnitude)); var kind = Kind.Empty;
            for (int k = 1; k <= far; k++)
            {
                var p = Vector2.Lerp(s.at, next, k / (float)far); x = Mathf.FloorToInt(p.x); y = Mathf.FloorToInt(p.y); kind = grid.KindAt(x, y);
                if ((kind == Kind.Static || kind == Kind.Powder) && grid.Get(x, y) != Mat.Actor) break;
            }
            if (s.wet && (kind == Kind.Liquid && s.age > 2 && grid.KindAt(x, y - 1) != Kind.Empty || (kind == Kind.Static || kind == Kind.Powder) && grid.Get(x, y) != Mat.Actor)) { ions.RemoveAt(i); continue; }
            // against something solid it splashes to the sides; in a liquid it does not get far
            if ((kind == Kind.Static || kind == Kind.Powder) && grid.Get(x, y) != Mat.Actor) { s.speed = new Vector2(Random.Range(-3f, 3f), Random.Range(0, .6f)); s.age += 2; }
            else s.at = next;
            s.age += kind == Kind.Liquid && !s.wet ? 3 : 1;
            if (s.age >= s.life) ions.RemoveAt(i); else ions[i] = s;
        }
        if (!he.Flying) return;
        for (int nozzle = 0; nozzle < 2; nozzle++)
            for (int k = 0; k < 2; k++)
                ions.Add(new Ion
                {
                    at = new Vector2(he.X + Player.Wide * .5f - facing * (4 + nozzle * 2), he.Y + 24 - k * 2),
                    speed = new Vector2(he.Vx * .65f + Random.Range(-.12f, .12f), he.Vy * .5f - 4.2f - Random.Range(0, .6f)), life = Random.Range(6, 11)
                });
    }

    // the jets of whoever else flies on them, one nozzle
    public void Thrust(Vector2 at, float vx, float vy) { for (int k = 0; k < 2; k++) ions.Add(new Ion { at = at - new Vector2(0, k * 2), speed = new Vector2(vx * .65f + Random.Range(-.15f, .15f), vy * .5f - 3.4f - Random.Range(0, .6f)), life = Random.Range(5, 9), hot = true, hue = new Color(1, .62f, .25f), dying = new Color(.5f, .12f, .02f) }); }

    public void Jet(Vector2 at, Vector2 speed, Mat of)
    {
        for (int k = 0; k < 3; k++)
            ions.Add(new Ion { at = at + speed * (k / 3f), speed = speed, life = 240, wet = true, hue = App.Colour((byte)of, (byte)Random.Range(0, 256)) });
    }

    // a drop of what someone has in him
    public void Drop(Vector2 at, Vector2 speed, Color hue) => ions.Add(new Ion { at = at, speed = speed, life = Random.Range(24, 70), wet = true, hue = hue });

    public void Spark(Vector2 at, Color hue, Color dying)
    {
        float angle = Random.Range(.15f, Mathf.PI - .15f), fast = Random.Range(1f, 2.6f);
        ions.Add(new Ion { at = at, speed = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * fast, life = Random.Range(10, 26), hot = true, hue = hue, dying = dying });
    }

    public void Draw(Canvas pixels, Cells grid, Glow glow)
    {
        foreach (var s in ions)
        {
            if (s.wet)
            {
                int wx = Mathf.FloorToInt(s.at.x), wy = Mathf.FloorToInt(s.at.y);
                if (grid.In(wx, wy) && grid.KindAt(wx, wy) != Kind.Static && grid.KindAt(wx, wy) != Kind.Powder) pixels[wy * grid.W + wx] = s.hue;
                continue;
            }
            float old = s.age / (float)s.life;
            var c = old < .25f ? Color.Lerp(White, Cyan, old * 4) : old < .6f ? Color.Lerp(Cyan, Violet, (old - .25f) / .35f) : Color.Lerp(Violet, Last, (old - .6f) / .4f);
            if (s.hot) c = old < .4f ? Color.Lerp(White, s.hue, old * 2.5f) : Color.Lerp(s.hue, s.dying, (old - .4f) / .6f);
            // a streak as long as what it goes in a step, so that they join into a beam; past half its way it breaks up
            int long_ = Mathf.Max(1, Mathf.CeilToInt(s.speed.magnitude * (old < .5f ? 1 : .5f)));
            for (int k = 0; k < long_; k++)
            {
                var p = s.at - s.speed * (k / (float)long_);
                int x = Mathf.FloorToInt(p.x), y = Mathf.FloorToInt(p.y);
                var kind = grid.KindAt(x, y);
                if (grid.In(x, y) && (kind != Kind.Static && kind != Kind.Powder || grid.Get(x, y) == Mat.Actor)) pixels[y * grid.W + x] = Color32.Lerp(pixels[y * grid.W + x], c, 1 - old * .5f);
            }
            int gx = Mathf.FloorToInt(s.at.x), gy = Mathf.FloorToInt(s.at.y);
            if (grid.In(gx, gy)) glow.Lamp(gx, gy, (s.hot ? new Vector3(s.hue.r, s.hue.g * .8f, s.hue.b * .8f) : new Vector3(.42f, .5f, 1)) * (1 - old));
        }
    }
}
