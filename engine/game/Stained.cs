using System.Collections.Generic;
using Core;
using Engine;

// How what he is stained with is seen: over his picture, and told with its share over his life. What it does is in Sim/Stains, Player and Actors
public partial class App
{
    readonly HashSet<string> learnt_ = new HashSet<string>(); (string name, string about, int until) lesson;      // what has been explained in this run, and what is now
    static readonly (string name, string about) Burning_ = ("En llamas", "Arder te saca vida. El agua lo apaga"), Shocked_ = ("Electrocutado", "Por un momento no podés moverte"), Frozen_ = ("Congelado", "Por un momento no podés moverte");
    void Tint()
    {
        var s = player.stains; if (player.Dead || !s.Any) return; var p = figure.picture.pixels; for (int i = 0; i < p.Length; i++) { if (p[i].a < 128) continue; int u = i % Figure.W, v = i / Figure.W; if (!s.Over(Blot(u, v), out uint hue, out float thick)) continue; p[i] = Dyed(p[i], hue, thick); }
    }
    static float Blot(int u, int v) => Mathf.Clamp01(.6f * Skin.Hash(u / 3, v / 3, 51) + .4f * Skin.Hash(u, v, 52));
    // (as light as it was, in the colour of the stain)
    internal static Color32 Dyed(Color32 c, uint hue, float thick) { float light = .35f + 1.1f * (c.r * .3f + c.g * .59f + c.b * .11f) / 255; byte One(byte was, uint of) => (byte)Mathf.Clamp(was + (Mathf.Min(255, (of & 255) * light) - was) * thick, 0, 255); return new Color32(One(c.r, hue >> 16), One(c.g, hue >> 8), One(c.b, hue), c.a); }
    internal static bool Over_(Stains s, int u, int v, ref Color32 c) { if (!s.Over(Blot(u, v), out uint hue, out float thick)) return false; c = Dyed(c, hue, thick); return true; }

    // each step: what burns lights him, what drips falls
    void Stained()
    {
        var s = player.stains; if (player.Dead) { s.Clear(); return; } if (!s.Any) return; var he = Heart; if (s.burning > 0) { for (int k = 0; k < 2; k++) exhaust.Spark(he + new Vector2(Random.Range(-5f, 5f), Random.Range(-15f, 15f)), new Color(1, .72f, .25f), new Color(.7f, .16f, .03f)); int x = Mathf.FloorToInt(he.x) + Random.Range(-5, 5), y = player.Cy + Player.Tall + 2; if (Random.value < .07f && grid.Get(x, y) == Mat.Air) grid.Set(x, y, Mat.Fire); glow.Lamp((int)he.x, (int)he.y, new Vector3(1, .5f, .15f)); }
        foreach (var one in Stain.All) if (s.much[one.at] > .3f && one != Stain.Dizzy && Random.value < s.much[one.at] * .06f) exhaust.Drop(he + new Vector2(Random.Range(-5f, 5f), Random.Range(-15f, 8f)), new Vector2(player.Vx * .3f, -.2f), Rgb(one.hue));
        foreach (var one in Stain.All) if (s.Has(one)) Learn((one.name, one.about)); if (s.burning > 0) Learn(Burning_); if (s.frozen > 0) Learn(Frozen_); else if (s.stuck > 0) Learn(Shocked_);
    }
    void Learn((string name, string about) what) { if (steps < lesson.until && steps > lesson.until - 9999 || !learnt_.Add(what.name)) return; lesson = (what.name, what.about, steps + 300); }

    // under how he is, one after another: its name, and how much of him it covers, or of its time is left
    void Tell(int x, int y)
    {
        var s = player.stains; if (player.Dead) return; void One(string name, float share, uint hue) { Hud.Fill(x + 1, y, Panel_ - 2, 14, new Color(.03f, .035f, .05f, .78f)); Hud.Fill(x + 1, y + 12, Panel_ - 2, 2, new Color(0, 0, 0, .6f)); Hud.Fill(x + 1, y + 12, Mathf.Max(1, Mathf.Round((Panel_ - 2) * share)), 2, Hud.Of(hue)); Hud.Lamp(x + 6, y + 5, hue, 1); Hud.Say(name, x + 13, y + 1, Hud.Pale); Hud.Number(Mathf.Max(1, Mathf.RoundToInt(share * 100)), x + Panel_ - 5, y + 4, Hud.Pale, true, true); y += 16; }
        if (s.frozen > 0) One(Frozen_.name, s.frozen / (float)Stains.Ice, 0x8cc8ec); else if (s.stuck > 0) One(Shocked_.name, s.stuck / (float)Stains.Stun, 0x58c8ff); if (s.burning > 0) One(Burning_.name, Mathf.Min(1, s.burning / (float)Stains.Burns), 0xff7a20); foreach (var one in Stain.All) if (s.Has(one)) One(one.name, s.much[one.at], Bright(one.hue));
        if (steps < lesson.until) { bar.Sign(new Vector2(Screen.width / 2f, 104 * bar.Scale), lesson.name, true); bar.Sign(new Vector2(Screen.width / 2f, 124 * bar.Scale), lesson.about, false); }
    }
    // (oil and blood are too dark to be seen as a line)
    static uint Bright(uint c) { float r = c >> 16 & 255, g = c >> 8 & 255, b = c & 255, most = Mathf.Max(r, Mathf.Max(g, b)); if (most >= 190) return c; float by = 190 / most; return (uint)(r * by) << 16 | (uint)(g * by) << 8 | (uint)(b * by); }
}
