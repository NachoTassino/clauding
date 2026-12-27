using System;
using Core;
using Engine;

// How the newer projectiles are seen: each kind has a shape of its own, so that they are told apart by it and not only by their colour; and what each ray is made of
public partial class Shots
{
    delegate void Put(int x, int y, Color c, float much, bool over = false);
    static bool Glows(Projectile p) => p.spills == Mat.Air || Core.Material.All[(int)p.spills].shines != 0;
    static Color Shade(Color c, float by) => by < 0 ? Color.Lerp(c, Color.black, -by) : Color.Lerp(c, Color.white, by);

    // what goes off by its time winks, the faster the nearer that is; a mine, slowly, once it is awake
    static bool Wink(Shot s, Projectile p, int size, Put dot, Action<Vector2, Color, float> lamp)
    {
        if (!p.waits && p.blast == 0) return false; int cx = Mathf.FloorToInt(s.at.x), cy = Mathf.FloorToInt(s.at.y); bool on = p.feels > 0 ? s.age > 40 && s.age % 50 < 6 : s.age / Mathf.Max(3, (s.life - s.age) / 10) % 2 == 0; if (!on) return false; dot(cx, cy + size, Color.white, 1); dot(cx, cy + size + 1, new Color(1, .5f, .1f), 1); lamp(s.at, new Color(1, .4f, .1f), 1.2f); return true;
    }

    static void Shape(Shot s, Projectile p, Color hue, Action<int, int, Color, float> dot)
    {
        int size = p.size, wide = size * 2 + 4; var way = s.speed.magnitude < .05f ? Vector2.right : s.speed.normalized; float spin = s.age * .16f;
        // along the way it goes, and across it
        void Each(int far, Func<float, float, float, (Color c, float much)> of) { for (int v = -far; v <= far; v++) for (int u = -far; u <= far; u++) { float a = u * way.x + v * way.y, b = -u * way.y + v * way.x; var (c, much) = of(a, b, Mathf.Sqrt(u * u + v * v)); if (much > 0) dot(u, v, c, much); } }
        switch (p.look)
        {
            // a thin stroke of light with a sharp point, longer the larger it is
            case Projectile.Look.Lance:
                float len = Mathf.Min(s.gone + 3, 4 + size * 5), half = .5f + size * .26f; Each((int)len + 2, (a, b, _) => { if (a > 3 + size * .8f || a < -len) return (hue, 0); float edge = half * (a > 0 ? 1 - a / (3 + size * .8f) : 1 + a / len * .75f); b = Mathf.Abs(b); return b > edge + .9f ? (hue, 0) : (b < edge * .5f ? Color.Lerp(Color.white, hue, -a / len * .8f) : hue, b > edge ? .3f : 1 + a / len * .8f); }); break;
            // a drop of what it carries, that trembles, with a gleam
            case Projectile.Look.Blob:
                Each(size + 2, (a, b, far) => { float t = Mathf.Atan2(b, a), edge = size + Mathf.Sin(t * 3 + spin * 1.6f) * .7f + Mathf.Sin(t * 2 - spin) * .5f - (a < 0 ? 0 : a * .05f); if (far > edge) return (hue, 0); int u = Mathf.RoundToInt(a * way.x - b * way.y), v = Mathf.RoundToInt(a * way.y + b * way.x); Color c = App.Colour((byte)p.spills, (byte)(Skin.Hash(u + 40, v + 40, 9) * 255)); c = Color.Lerp(c, hue, .35f); float light = (v - u) / (float)size * .28f; if (far > edge - 1.2f) light -= .4f; if (Mathf.Abs(u + size * .35f) < 1.2f && Mathf.Abs(v - size * .4f) < 1.2f) light = .75f; return (Shade(c, light), 1); }); break;
            // a splinter with its faces, that turns as it flies
            case Projectile.Look.Shard:
                Each(size * 2 + 1, (a, b, _) => { float roll = Mathf.Cos(spin) * .35f; float at = Mathf.Abs(a) / (size * 1.9f) + Mathf.Abs(b) / (size * .85f); if (at > 1) return (hue, 0); return (Shade(hue, at > .8f ? -.45f : b > roll * size ? .55f : a > 0 ? .15f : -.25f), 1); }); break;
            // a hoop, with a little light within
            case Projectile.Look.Ring:
                bool lies = p.waits; Each(size + 2, (a, b, far) => { float t = Mathf.Repeat(Mathf.Atan2(b, a) / (2 * Mathf.PI) * 2 - (lies ? 0 : spin * .6f), 1); if (Mathf.Abs(far - size) < 1.3f) return (lies ? Shade(new Color(.4f, .42f, .48f), t < .5f ? .2f : -.3f) : Color.Lerp(hue, Color.white, t), 1); return far > size + 2.4f ? (hue, 0) : far < size ? (lies ? far < 1.6f ? hue : new Color(.12f, .12f, .15f) : hue, lies ? 1 : .22f) : (hue, lies ? 0 : .25f); }); break;
            // points that go round a white heart
            case Projectile.Look.Star:
                Each(size + 2, (a, b, far) => { float t = Mathf.Atan2(b, a) + spin, edge = size * (.34f + .66f * Mathf.Pow(Mathf.Abs(Mathf.Cos(t * 2.5f)), 3)); if (far > edge + .6f) return (hue, 0); return (far < size * .3f ? Color.Lerp(Color.white, hue, .2f) : Shade(hue, far > edge - .8f ? -.25f : .15f), 1); }); break;
            // a small sun and three that go round it
            case Projectile.Look.Orbit:
                float heart = size * .5f; Each(size * 2 + 1, (a, b, far) => { if (far <= heart + .4f) return (Color.Lerp(Color.white, hue, far / heart), 1); for (int k = 0; k < 3; k++) { float t = spin * 1.4f + k * 2.094f, x = Mathf.Cos(t) * size * 1.6f, y = Mathf.Sin(t) * size * 1.6f, d = Mathf.Sqrt((a - x) * (a - x) + (b - y) * (b - y)); if (d <= Mathf.Max(.8f, size * .2f)) return (Shade(hue, .35f), 1); } return Mathf.Abs(far - size * 1.6f) < .5f ? (hue, .16f) : far < size ? (hue, .3f * (1 - far / size)) : (hue, 0); }); break;
            // an edge as wide as it goes, that thins out behind
            case Projectile.Look.Crescent:
                Each(size + 1, (a, b, far) => { float back = size * .95f, dx = a + size * .55f, inner = Mathf.Sqrt(dx * dx + b * b); if (far > size + .4f || inner < back) return a > -size * .6f && far < size && Mathf.Abs(b) < size * .8f ? (hue, .07f) : (hue, 0); return (far > size - 1.3f ? Color.white : hue, .95f); }); break;
            // a tin with a band of the colour of what it has inside, end over end
            case Projectile.Look.Canister:
                float turn = p.waits && s.speed.magnitude < .3f ? 0 : -s.age * .14f, ca = Mathf.Cos(turn), sa = Mathf.Sin(turn), hl = size * 1.35f + .4f, hw = size * .8f + .3f; for (int v = -wide; v <= wide; v++) for (int u = -wide; u <= wide; u++) { float a = u * ca + v * sa, b = -u * sa + v * ca; if (Mathf.Abs(a) > hl || Mathf.Abs(b) > hw) { if (a > hl && a < hl + 1.6f && Mathf.Abs(b) < 1) dot(u, v, new Color(.75f, .76f, .8f), 1); continue; } var c = Mathf.Abs(a) < hl * .45f ? hue : new Color(.36f, .39f, .44f); dot(u, v, Shade(c, Mathf.Abs(a) > hl - 1 ? -.5f : b > hw * .35f ? .35f : b < -hw * .4f ? -.4f : 0), 1); }
                break;
            // a drill: a cone with its thread going round, and its body behind
            case Projectile.Look.Bore:
                Each(size * 2, (a, b, _) => { float edge = a > 0 ? size * (1 - a / (size * 1.5f)) : size * .8f; if (a < -size * 1.2f || a > size * 1.5f || Mathf.Abs(b) > edge) return (hue, 0); float light = b / size * .4f; if (a > 0) return (Shade(new Color(.72f, .74f, .8f), light + (Mathf.Repeat(a * .33f + b * .22f - s.age * .3f, 1) < .4f ? -.45f : .1f)), 1); return (Shade(Mathf.Repeat(a * .25f, 1) < .3f ? new Color(.12f, .12f, .14f) : hue, light), 1); }); break;
            // a burning head, and behind it a mane of flames
            case Projectile.Look.Comet:
                float mane = Mathf.Min(s.gone, size * 7); Each((int)mane + size, (a, b, far) => { if (far <= size) return (Color.Lerp(Color.white, hue, far / size), 1); if (a > 0 || a < -mane) return (hue, far < size + 1.5f ? .3f : 0); float t = -a / mane, edge = size * (1 - t) + Mathf.Sin(a * .6f + s.age * .9f) * 1.6f * t; if (Mathf.Abs(b) > edge) return (hue, 0); return (Color.Lerp(new Color(1, .95f, .6f), new Color(.8f, .12f, .05f), t + Mathf.Abs(b) / size * .4f), (1 - t) * .9f); }); break;
        }
    }

    // a ray, or lightning: how wide, whether it is straight, and of what
    static void Rayed(Flash b, Put dot, Action<Vector2, Color, float> lamp)
    {
        var (from, to, age, hue) = (b.from, b.to, b.age, b.hue); float far = (to - from).magnitude, old = age / 9f; var way = (to - from) / Mathf.Max(1, far); var across = new Vector2(-way.y, way.x); const float Joint = 7; var p = b.of; int thick = p?.thick ?? 1; var ray = p?.ray ?? Projectile.Ray.Clean; bool stops = p != null; float now = Time.frameCount * .35f;
        float Bent(int joint, int strand) => !b.bent || joint == 0 || joint * Joint >= far ? 0 : (Mathf.Repeat(Mathf.Sin(joint * 12.9f + strand * 41 + age / 2 * 78.2f + from.x + (p == null ? 0 : (int)now)) * 43758.5f, 1) - .5f) * 13;
        float shown = stops && p.sprays ? .75f : 1 - old; int strands = ray == Projectile.Ray.Arc ? 2 : 1; for (int strand = 0; strand < strands; strand++) for (float d = 0; d <= far; d += .5f)
        {
            int joint = (int)(d / Joint); float off = Mathf.Lerp(Bent(joint, strand), Bent(joint + 1, strand), d / Joint - joint), n = Skin.Hash((int)(d - now * 6), thick, 3); if (ray == Projectile.Ray.Heat) off += Mathf.Sin(d * .22f - now * 2) * (thick > 1 ? 1.4f : .8f); var q = from + way * d + across * off; void At(float side, Color c, float much) => dot(Mathf.FloorToInt(q.x + across.x * side), Mathf.FloorToInt(q.y + across.y * side), c, much * shown, stops);
            switch (ray)
            {
                // white within, and round it the air trembles
                case Projectile.Ray.Heat: for (int side = -thick - 2; side <= thick + 2; side++) { int s = Mathf.Abs(side); At(side, s == 0 ? new Color(1, 1, .9f) : hue, s == 0 ? 1 : s <= thick ? .7f : .16f + .2f * n); } break;
                // the very matter, that runs
                case Projectile.Ray.Liquid: var of = p.spills != Mat.Air ? p.spills : p.fills; float wave = thick * (.8f + .3f * Mathf.Sin(d * .35f - now * 3)); for (float side = -wave; side <= wave; side++) { Color c = App.Colour((byte)of, (byte)(Skin.Hash((int)(d - now * 9), (int)side + 20, 9) * 255)); At(side, Shade(Color.Lerp(c, hue, .3f), side > wave * .4f ? .3f : side < -wave * .5f ? -.35f : 0), 1); } break;
                // pale, with needles that come out of it at both sides
                case Projectile.Ray.Frost: for (int side = -thick; side <= thick; side++) At(side, side == 0 ? Color.white : hue, side == 0 ? 1 : .6f); if ((int)(d * 2) % 9 == 0) for (int k = 1; k < 2 + n * 5; k++) { At(thick + k, Color.Lerp(hue, Color.white, .5f), .8f - k * .12f); At(-thick - k, Color.Lerp(hue, Color.white, .5f), .8f - k * .12f); } break;
                // grains, thicker in the middle, that go along it
                case Projectile.Ray.Dust: for (int side = -thick - 1; side <= thick + 1; side++) { float grain = Skin.Hash((int)(d - now * 8), side + 9, 5), full = 1 - Mathf.Abs(side) / (thick + 1.6f); if (grain < full * .75f) At(side, Shade(hue, grain * .9f - .25f), .9f); } break;
                default: for (int side = -thick; side <= thick; side++) { int s = Mathf.Abs(side); At(side, s * 2 < thick || s == 0 ? Color.white : hue, s == 0 ? 1 : s == thick && thick > 1 ? .45f : .75f); } break;
            }
            if ((int)(d * 2) % 30 == 0 && strand == 0) lamp(q, hue, 1.6f * shown);
        }
    }
}
