using Core;
using Engine;

// What is heard of the game: after each step, what has changed since the one before. The names are those of the files, see ../sounds/LEEME.md
public partial class App
{
    bool stood = true, wet, dead, down, reeling; float fell; int hurt; int bits = 1;

    // louder the nearer to the middle of the window, and at its side
    public void Noise(string name, Vector2 cell, float volume = 1)
    {
        if (SelfTest.Wanted) return; var off = cell - (eye ?? new Vector2(player.X, player.Y)); Sound.Play(name, volume * Mathf.Clamp01(1.3f - off.magnitude / WideView * 1.3f), off.x / WideView * 1.6f);
    }

    void Hear()
    {
        var he = new Vector2(player.X + Player.Wide * .5f, player.Y + Player.Tall * .5f); bool wades = player.Submerged > .3f;
        if (player.Dead && !dead) Noise("muerte", he); else if (!player.Dead)
        {
            if (stood && !player.Grounded && player.Vy > 1.5f && !wades) Noise("salto", he, .7f);
            if (!stood && player.Grounded && fell < -2.2f) Noise("caida", he, Mathf.Clamp01(-fell / 8 + .2f));
            if (wades && !wet) Noise("chapuzon", he, Mathf.Clamp01(.3f - fell / 6));
            // a hard blow: it throws him down, or he keeps his feet. And under a weight he does not cry out all the time
            if (player.Down && !down) Noise("golpe", he); else if (player.Staggers && !reeling && Mathf.Abs(player.Vx) > .8f) Noise("golpe", he, .5f);
            if (player.Pain == 1 && hurt <= 0) { Noise("dolor", he); hurt = player.Down ? 90 : 24; }
            if (player.Taken.Count > 0) Noise("oro", he, .5f);
            if (player.Flying) Sound.Loop("jetpack", .8f); if (player.Submerged > .9f) Sound.Loop("bajo_liquido", .8f);
        }
        hurt--; stood = player.Grounded; fell = player.Vy; wet = wades; dead = player.Dead; down = player.Down; reeling = player.Staggers;
        foreach (var b in grid.blasts) Noise("explosion", new Vector2(b.x, b.y), Mathf.Clamp01(.4f + b.r / 80f));
        foreach (var at in bodies.shattered) Noise("vidrio", at);
        if (bodies.list.Exists(b => b.barrel != null && b.barrel.hurt && b.barrel.life > 0 && b.cells.Count > 0 && Mathf.Abs(b.physics.position.x * CellsPerMetre - he.x) < WideView / 2)) Sound.Loop("barril_pierde", .6f);
        // fire, by how much of it there is about him: looked at now and then
        if (++bits % 15 == 0) { burns = 0; int cx = (int)he.x, cy = (int)he.y; for (int y = cy - 120; y <= cy + 120; y += 4) for (int x = cx - 200; x <= cx + 200; x += 4) if (grid.In(x, y) && (grid.Get(x, y) == Mat.Fire || grid.OnFire(y * W + x))) burns++; }
        if (burns > 3) Sound.Loop("fuego", Mathf.Clamp01(burns / 60f));
    }
    int burns;
}
