using System.Collections.Generic;
using Core;
using Engine;

// His kick: whatever is before him goes flying, each thing as fast as its weight lets it. An object, one that lives, what is left of one that did
public partial class App
{
    const int Kicks = 26, Foot = 15; const float Kick_ = 900, Fastest_ = 42;      // steps from one to the next, cells it reaches; its force, against a crate of wood of 26; and m/s
    int kicking;
    public bool Kick()
    {
        if (kicking > 0 || player.Dead || player.Down || Inside || player.stains.stuck > 0) return false; kicking = Kicks;
        int way = figure.Facing < 0 ? -1 : 1, x0 = way > 0 ? player.Cx + Player.Wide - 2 : player.Cx + 1 - Foot, y0 = player.Cy - 1, high = player.Ducked ? 14 : 24; var hit = new HashSet<Bodies.Body>();
        for (int y = y0; y < y0 + high; y++) for (int x = x0; x <= x0 + Foot; x++) if (grid.Holds(x, y) && bodies.Holding(x, y) is Bodies.Body b && !b.Still && !b.hung) hit.Add(b);
        foreach (var b in hit) { float fast = Mathf.Min(Fastest_, Kick_ / b.physics.mass); b.physics.linearVelocity += new Vector2(way, .5f) * fast; b.physics.angularVelocity += -way * Random.Range(40f, 160f) * Mathf.Min(1, fast / 8); b.physics.awake = true; }
        bool any = actors.Kicked(new Rect(x0, y0, Foot, high), way) || hit.Count > 0; Noise(any ? "impacto" : "tirar", new Vector2(x0 + Foot / 2, y0 + 10), any ? .8f : .4f); return any;
    }
}
