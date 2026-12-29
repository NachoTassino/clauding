using System;
using System.Buffers;
using System.Collections.Generic;
using Core;
using Engine;
using Random = Engine.Random;
using Vector2 = Engine.Vector2;
using Vector3 = Engine.Vector3;

// What the stones and liquids of the four kinds of place do beyond the grid (what they do in it is in Sim/Places.cs), and how those that are not still look: eyes that open, signs that light up, veins that beat, stars that go at another pace.
// All of it by the cells there are of each: where there are none, nothing is done
public partial class App
{
    readonly List<(int x, int y, int at)> healing = new List<(int, int, int)>(); int heals; readonly List<(int x, int y, int seed, int at)> marks = new List<(int, int, int, int)>(); readonly List<(int x, int y, int at, bool twitch)> flares = new List<(int, int, int, bool)>();      // in the world: skin that is missing, and since when; signs of dried ink; and where a sign was struck, or a muscle
    int lymph, cried, lured; const int Closes = 260, Reads = 3600;

    void Settles()
    {
        var (cx, cy) = Corner;
        if (grid.cries.Count > 0) { var (x, y) = grid.cries[0]; if (steps - cried > 25) { cried = steps; actors.Noise(new Vector2(x, y), 2.6f, null); Noise("enemigo_alerta", new Vector2(x, y), 1.3f); shots.Ring(new Vector2(x, y), 60, 0xd8d4d0); } grid.cries.Clear(); }
        foreach (var (x, y) in grid.hatched) { int many = 0; foreach (var a in actors.list) if (!a.Dead && a.type.id == "larva" && Mathf.Abs(a.x - x) < 500) many++; if (many < 10 && actors.Add(ActorType.Of("larva"), new Vector2(x, y)) is Actor born) { born.held = 14; Noise("impacto", new Vector2(x, y), .6f); } } grid.hatched.Clear();
        foreach (int i in grid.wounds) if (healing.Count < 20000) healing.Add((i % W + cx, i / W + cy, steps)); grid.wounds.Clear(); Heals(cx, cy);
        if (grid.severed.Count > 0) Severed();
        foreach (var (x, y) in grid.dried) if (!marks.Exists(m => Mathf.Abs(m.x - x - cx) < 9 && Mathf.Abs(m.y - y - cy) < 11)) { if (marks.Count > 160) marks.RemoveAt(0); marks.Add((x + cx, y + cy, Random.Range(1, 9999), steps)); } grid.dried.Clear(); marks.RemoveAll(m => steps - m.at > Reads);
        foreach (var (at, of) in shots.met)
        {
            if (of is not (Mat.Muscle or Mat.Rune) || flares.Count > 40) continue; flares.Add((Mathf.FloorToInt(at.x) + cx, Mathf.FloorToInt(at.y) + cy, steps, of == Mat.Muscle)); if (of != Mat.Muscle) continue;
            // the muscle draws in, and throws off whoever is on it
            var he = new Vector2(player.X + Player.Wide * .5f, player.Y); var d = he - at; if (!player.Dead && d.magnitude < 40 && Fleshy(he)) player.Thrust(Mathf.Sign(d.x) * .8f, 2.2f); foreach (var a in actors.list) if (!a.Dead && a.Off(at) < 40 && Fleshy(new Vector2(a.x, a.y))) { a.vy += 2.4f; a.held = Mathf.Max(a.held, 14); }
        }
        flares.RemoveAll(f => steps - f.at > (f.twitch ? 26 : 200));
        // lymph closes his wounds, and is spent in it
        if (player.stains.bathed > 0 && !player.Dead && player.Health < player.Most && steps % 20 == 0) { for (int v = -1; v <= player.High && lymph < 12; v++) for (int u = -2; u < Player.Wide + 2 && lymph < 12; u++) if (grid.Get(player.Cx + u, player.Cy + v) == Mat.Lymph) { grid.Set(player.Cx + u, player.Cy + v, Mat.Air); lymph++; } if (lymph >= 12) { lymph = 0; player.Whole(1); exhaust.Spark(Heart, new Color(1, .85f, .4f), new Color(.6f, .4f, .1f)); } }
        if (player.stains.sticks > 0 && !player.Dead && steps - lured > 90) { lured = steps; actors.Lure(Heart, 520); }
    }
    bool Fleshy(Vector2 feet) { for (int v = 0; v < 5; v++) if (grid.Get(Mathf.FloorToInt(feet.x), Mathf.FloorToInt(feet.y) - v) == Mat.Muscle) return true; return false; }

    // skin closes again from its edges, some seconds after; not over him, nor over anybody
    void Heals(int cx, int cy)
    {
        for (int n = Mathf.Min(healing.Count, 300); n > 0; n--)
        {
            if (healing.Count == 0) return; heals = (heals + 1) % healing.Count; var (X, Y, at) = healing[heals]; int x = X - cx, y = Y - cy; if (steps - at < Closes) continue; if (steps - at > 7200) { Gone(); continue; } if (!grid.In(x, y)) continue; if (grid.KindAt(x, y) == Kind.Static && grid.Get(x, y) != Mat.Actor) { Gone(); continue; }
            if (grid.KindAt(x, y) != Kind.Empty || !(grid.Get(x - 1, y) == Mat.Skin || grid.Get(x + 1, y) == Mat.Skin || grid.Get(x, y - 1) == Mat.Skin || grid.Get(x, y + 1) == Mat.Skin) || Random.value > .06f) continue; if (x > player.X - 12 && x < player.X + Player.Wide + 12 && y > player.Y - 12 && y < player.Y + Player.Tall + 12 || actors.At(new Vector2(x, y), 6) != null) continue;
            bool held = false; for (int v = -2; v <= 2; v += 2) for (int u = -2; u <= 2; u += 2) held |= grid.Holds(x + u, y + v); if (held) continue; grid.Set(x, y, Mat.Skin); Gone();
        }
        void Gone() { healing[heals] = healing[^1]; healing.RemoveAt(healing.Count - 1); }
    }

    // of the stone that hangs in the air, what no longer touches the rest of the ground is an object from then on, and stays up there
    void Severed()
    {
        const int Most = 2600; var seen = new HashSet<int>(); int tries = 0; foreach (int i in grid.severed) for (int k = 0; k < 4 && tries < 30; k++)
        {
            int x0 = i % W + (k == 0 ? 1 : k == 1 ? -1 : 0), y0 = i / W + (k == 2 ? 1 : k == 3 ? -1 : 0); bool Stone_(int x, int y) => grid.In(x, y) && grid.KindAt(x, y) == Kind.Static && grid.Get(x, y) != Mat.Actor && !grid.Holds(x, y); if (!Stone_(x0, y0) || grid.Get(x0, y0) != Mat.Hover || seen.Contains(y0 * W + x0)) continue; tries++;
            var piece = new List<(int x, int y)> { (x0, y0) }; var own_ = new HashSet<int> { y0 * W + x0 }; bool fast = false;
            for (int n = 0; n < piece.Count && !fast; n++) for (int v = -1; v <= 1 && !fast; v++) for (int u = -1; u <= 1; u++) { int x = piece[n].x + u, y = piece[n].y + v; if (!Stone_(x, y) || own_.Contains(y * W + x)) continue; if (grid.Get(x, y) != Mat.Hover || piece.Count > Most || seen.Contains(y * W + x)) { fast = true; break; } own_.Add(y * W + x); piece.Add((x, y)); }
            seen.UnionWith(own_); if (fast) continue; var off = new Dictionary<(int x, int y), byte>(); foreach (var (x, y) in piece) off[(x, y)] = Skin.At((int)Mat.Hover, x, y); foreach (var (x, y) in piece) grid.Set(x, y, Mat.Air); if (piece.Count >= 24) bodies.Adopt(off, Mat.Hover);
        }
        grid.severed.Clear();
    }

    // ---- how they look
    static readonly SearchValues<byte> Lively = SearchValues.Create(new[] { (byte)Mat.EyeBasalt, (byte)Mat.Rune, (byte)Mat.VoidGlass, (byte)Mat.LivingRock, (byte)Mat.Muscle, (byte)Mat.StarIron, (byte)Mat.Hemolymph });
    readonly List<(int x, int y, bool dead)> hearts = new List<(int, int, bool)>();
    void Placed(int from, int to, int low, int top)
    {
        var mat = grid.mat; var he = Heart; var (cx, cy) = Corner; var view = eye ?? he; int sx = Mathf.RoundToInt((view.x + cx) * .45f), sy = Mathf.RoundToInt((view.y + cy) * .45f); float beat = steps * .098f;
        Crew.For(low, top, y =>
        {
            var row = new ReadOnlySpan<byte>(mat, y * W + from, to - from); for (int at = 0; at < row.Length; at++)
            {
                int next = row[at..].IndexOfAny(Lively); if (next < 0) return; at += next; int x = from + at, i = y * W + x; if (grid.held[i]) continue; int t = (y & 511) << 9 | x & 511;
                switch ((Mat)row[at])
                {
                    case Mat.EyeBasalt:
                    {
                        // they open as he comes near, and look at him
                        float dx = he.x - x, dy = he.y - y, far = Mathf.Sqrt(dx * dx + dy * dy), open = Mathf.Clamp01((150 - far) / 26); if (open <= 0 || player.Dead) break; int gx = far < 1 ? 0 : Mathf.RoundToInt(dx / far), gy = far < 1 ? 0 : Mathf.RoundToInt(dy / far); var eyes = Skin.Also("EyeBasaltOpen"); var c = eyes[t]; if (c.g < 60) break; var g = eyes[(y - gy & 511) << 9 | x - gx & 511]; if (g.g >= 60 || g.r + g.g + g.b < 20) c = g;
                        pixels[i] = Color32.Lerp(pixels[i], c, open); break;
                    }
                    case Mat.Rune: { float lit = Mathf.Clamp01((95 - Mathf.Sqrt((he.x - x) * (he.x - x) + (he.y - y) * (he.y - y))) / 60); foreach (var f in flares) if (!f.twitch) { float a = f.x - cx - x, b = f.y - cy - y; lit = Mathf.Max(lit, Mathf.Clamp01((70 - Mathf.Sqrt(a * a + b * b)) / 30) * (1 - (steps - f.at) / 200f)); } if (lit > 0) pixels[i] = Color32.Lerp(pixels[i], Skin.Also("RuneLit")[t], lit); break; }
                    case Mat.VoidGlass: { var c = Skin.Colour((int)Mat.VoidGlass, Skin.At((int)Mat.VoidGlass, x + sx + 77, y + sy + 191)); if (c.r + c.g + c.b > 330) pixels[i] = Color32.Lerp(pixels[i], c, .9f); break; }
                    case Mat.LivingRock:
                    {
                        var c = pixels[i]; if (c.r < 92 || c.r < c.g * 2) break; float near = 1e9f, much = 1; foreach (var h in hearts) { float d = Mathf.Sqrt((h.x - x) * (h.x - x) + (h.y - y) * (h.y - y)); if (d < near) { near = d; much = h.dead && d < 420 ? 0 : 1; } } if (near > 1e8f) near = (x + y) * .5f;
                        float p = Mathf.Max(0, Mathf.Sin(beat - near * .03f)); p *= p * p * much; float by = much == 0 ? .55f : .82f + .75f * p; pixels[i] = new Color32((byte)Mathf.Min(255, c.r * by + 30 * p), (byte)Mathf.Min(255, c.g * by), (byte)Mathf.Min(255, c.b * by), 255); break;
                    }
                    case Mat.Muscle: foreach (var f in flares) if (f.twitch) { float a = f.x - cx - x, b = f.y - cy - y, d = Mathf.Sqrt(a * a + b * b), wave = (steps - f.at) * 3.4f; float k = Mathf.Max(0, 1 - Mathf.Abs(d - wave) / 9) * Mathf.Max(0, 1 - d / 90); if (k > 0) pixels[i] = Color32.Lerp(pixels[i], new Color32(255, 150, 120, 255), .5f * k); } break;
                    case Mat.StarIron: case Mat.Hemolymph: if (grid.charge[i] != 0) pixels[i] = Color32.Lerp(pixels[i], row[at] == (byte)Mat.StarIron ? new Color32(190, 130, 255, 255) : new Color32(150, 220, 255, 255), .45f * grid.Strength(i)); break;
                }
            }
        });
        // the light of the signs that are lit, and the signs that ink left
        for (int y = low & ~15; y < top; y += 16) for (int x = Mathf.Max(from, (int)he.x - 96) & ~15; x < Mathf.Min(to, he.x + 96); x += 16) if (grid.Get(x, y) == Mat.Rune) { float lit = 1 - (new Vector2(x, y) - he).magnitude / 95; if (lit > 0) glow.Lamp(x, y, new Vector3(.62f, .32f, 1) * (.5f * lit)); }
        foreach (var f in flares) if (!f.twitch) { int x = f.x - cx, y = f.y - cy; if (grid.In(x, y)) glow.Lamp(x, y, new Vector3(.7f, .4f, 1) * (1.6f * (1 - (steps - f.at) / 200f))); }
        foreach (var m in marks)
        {
            int x = m.x - cx, y = m.y - cy - 6; float much = Mathf.Clamp01((steps - m.at) / 40f) * Mathf.Clamp01((Reads - steps + m.at) / 600f) * (.8f + .2f * Mathf.Sin(frames * .04f + m.seed)); if (x < from + 8 || x >= to - 8 || y < low + 8 || y >= top - 8) continue; glow.Lamp(x, y, new Vector3(.6f, .35f, 1) * (.55f * much));
            for (int v = -5; v <= 5; v++) for (int u = -4; u <= 4; u++) { int i = (y + v) * W + x + u; if (grid.KindAt(x + u, y + v) != Kind.Static || mat[i] == (byte)Mat.Actor) continue; float d = Textures.Sign(u, v, m.seed, 3, 77); if (d < 1.1f) pixels[i] = Color32.Lerp(pixels[i], new Color32(206, 150, 255, 255), much * (d < .6f ? 1 : .45f)); }
        }
    }
}
