using System;
using System.Collections.Generic;
using UnityEngine;

// Every icon is drawn here from signed distances, so it is crisp at any size. Coordinates run -1..1, y up.
public static class Icons
{
    const int N = 128;
    static readonly Color Acid = new Color(.753f, .988f, .016f), Pink = new Color(.918f, .008f, .494f), Viol = new Color(.45f, .16f, 1f),
        Orng = new Color(1f, .333f, 0f), Ink = new Color(.039f, .039f, .047f), Bone = new Color(.91f, .902f, .871f), Sky = new Color(.25f, .65f, 1f), Steel = new Color(.55f, .56f, .66f);

    static readonly Dictionary<string, Texture2D> made = new Dictionary<string, Texture2D>();
    static readonly Dictionary<string, Action<Art>> drawings = new Dictionary<string, Action<Art>>();

    public static bool Has(string key) => drawings.ContainsKey(key);

    // draw them all at start, so opening a menu never stalls
    public static void Prepare() { foreach (var key in drawings.Keys) Get(key); }

    public static Texture2D Get(string key)
    {
        if (made.TryGetValue(key, out var t)) return t;
        var art = new Art();
        if (drawings.TryGetValue(key, out var draw)) draw(art); else art.Ring(0, 0, .5f, .12f, Bone);
        t = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
        t.SetPixels(art.px); t.Apply(true);
        return made[key] = t;
    }

    public class Art
    {
        public readonly Color[] px = new Color[N * N];

        public Art Shape(Func<Vector2, float> distance, Color c)
        {
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                var p = new Vector2((x + .5f) / N * 2 - 1, (y + .5f) / N * 2 - 1);
                float far = distance(p) * N / 2;               // in pixels; nothing nearer than this along the row
                if (far >= .5f) { x += Mathf.Max(0, (int)(far - .5f)); continue; }
                float a = Mathf.Clamp01(.5f - far) * c.a;
                var under = px[y * N + x];
                float total = a + under.a * (1 - a);
                var mixed = (c * a + under * under.a * (1 - a)) / total; mixed.a = total;
                px[y * N + x] = mixed;
            }
            return this;
        }

        public Art Disc(float x, float y, float r, Color c) => Shape(p => (p - new Vector2(x, y)).magnitude - r, c);
        public Art Ring(float x, float y, float r, float w, Color c) => Shape(p => Mathf.Abs((p - new Vector2(x, y)).magnitude - r) - w / 2, c);
        public Art Line(float ax, float ay, float bx, float by, float w, Color c)
        {
            Vector2 a = new Vector2(ax, ay), ab = new Vector2(bx - ax, by - ay);
            return Shape(p => (p - a - ab * Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-5f, ab.sqrMagnitude))).magnitude - w / 2, c);
        }
        // a stroke through x,y pairs
        public Art Path(float w, Color c, params float[] v) { for (int i = 0; i + 3 < v.Length; i += 2) Line(v[i], v[i + 1], v[i + 2], v[i + 3], w, c); return this; }
        // a filled polygon from x,y pairs
        public Art Poly(Color c, params float[] v) => Shape(p =>
        {
            int n = v.Length / 2; float d = 1e9f, sign = 1;
            for (int i = 0, j = n - 1; i < n; j = i, i++)
            {
                Vector2 vi = new Vector2(v[i * 2], v[i * 2 + 1]), vj = new Vector2(v[j * 2], v[j * 2 + 1]), e = vj - vi, w = p - vi;
                var b = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / e.sqrMagnitude);
                d = Mathf.Min(d, b.sqrMagnitude);
                bool above = p.y >= vi.y, below = p.y < vj.y, left = e.x * w.y > e.y * w.x;
                if (above && below && left || !above && !below && !left) sign = -sign;
            }
            return sign * Mathf.Sqrt(d);
        }, c);
        public Art Box(float x, float y, float hx, float hy, float round, Color c) => Shape(p =>
        {
            var q = new Vector2(Mathf.Abs(p.x - x) - hx + round, Mathf.Abs(p.y - y) - hy + round);
            return new Vector2(Mathf.Max(q.x, 0), Mathf.Max(q.y, 0)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0) - round;
        }, c);
        public Art Ngon(float x, float y, float r, int sides, float turn, Color c)
        {
            var v = new float[sides * 2];
            for (int i = 0; i < sides; i++) { float a = (turn + i * 360f / sides) * Mathf.Deg2Rad; v[i * 2] = x + Mathf.Cos(a) * r; v[i * 2 + 1] = y + Mathf.Sin(a) * r; }
            return Poly(c, v);
        }
        public Art Star(float x, float y, float outer, float inner, int points, float turn, Color c)
        {
            var v = new float[points * 4];
            for (int i = 0; i < points * 2; i++) { float a = (turn + i * 180f / points) * Mathf.Deg2Rad, r = i % 2 == 0 ? outer : inner; v[i * 2] = x + Mathf.Cos(a) * r; v[i * 2 + 1] = y + Mathf.Sin(a) * r; }
            return Poly(c, v);
        }
        public Art Drop(float x, float y, float r, Color c) { Disc(x, y - r * .35f, r, c); return Poly(c, x - r * .88f, y + r * .12f, x, y + r * 1.5f, x + r * .88f, y + r * .12f); }
        public Art Flame(float x, float y, float s, Color outer, Color inner)
        {
            Poly(outer, x - .5f * s, y - .2f * s, x - .42f * s, y + .25f * s, x - .2f * s, y + .05f * s, x - .08f * s, y + .75f * s, x + .28f * s, y + .25f * s, x + .36f * s, y + .42f * s, x + .52f * s, y - .1f * s, x + .36f * s, y - .5f * s, x, y - .65f * s, x - .36f * s, y - .5f * s);
            return Poly(inner, x - .22f * s, y - .35f * s, x, y + .2f * s, x + .24f * s, y - .3f * s, x + .12f * s, y - .52f * s, x - .1f * s, y - .52f * s);
        }
        public Art Bolt(float s, Color c) => Poly(c, .12f * s, .8f * s, -.42f * s, -.06f * s, -.04f * s, -.02f * s, -.14f * s, -.8f * s, .44f * s, .14f * s, .05f * s, .1f * s);
        public Art Arrow(float ax, float ay, float bx, float by, float w, Color c)
        {
            var d = new Vector2(bx - ax, by - ay).normalized; var n = new Vector2(-d.y, d.x); float h = w * 2.1f;
            Line(ax, ay, bx - d.x * h * .7f, by - d.y * h * .7f, w, c);
            return Poly(c, bx + d.x * w * .4f, by + d.y * w * .4f, bx - d.x * h + n.x * h * .75f, by - d.y * h + n.y * h * .75f, bx - d.x * h - n.x * h * .75f, by - d.y * h - n.y * h * .75f);
        }
        // an arc of dots from one angle to another, degrees
        public Art Arc(float x, float y, float r, float from, float to, float w, Color c)
        {
            const int n = 24;
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Lerp(from, to, i / (float)n) * Mathf.Deg2Rad, b = Mathf.Lerp(from, to, (i + 1) / (float)n) * Mathf.Deg2Rad;
                Line(x + Mathf.Cos(a) * r, y + Mathf.Sin(a) * r, x + Mathf.Cos(b) * r, y + Mathf.Sin(b) * r, w, c);
            }
            return this;
        }
    }

    // spell badges: the outline says what kind it is (cut square = shot, hexagon = modifier, diamond = multicast)
    static void Badge(Art a, Color c, int kind)
    {
        var dark = Color.Lerp(Ink, c, .22f);
        if (kind == 0) a.Poly(c, -.96f, -.68f, -.68f, -.96f, .96f, -.96f, .96f, .68f, .68f, .96f, -.96f, .96f).Poly(dark, -.86f, -.64f, -.64f, -.86f, .86f, -.86f, .86f, .64f, .64f, .86f, -.86f, .86f);
        else if (kind == 1) a.Ngon(0, 0, 1f, 6, 30, c).Ngon(0, 0, .88f, 6, 30, dark);
        else a.Ngon(0, 0, 1f, 4, 0, c).Ngon(0, 0, .86f, 4, 0, dark);
        a.Box(.6f, -.72f, .14f, .025f, 0, c).Box(-.66f, .72f, .025f, .1f, 0, c);
    }

    static void Shield(Art a) => a.Poly(Bone, -.72f, .7f, 0, .9f, .72f, .7f, .62f, -.25f, 0, -.9f, -.62f, -.25f).Poly(Ink, -.56f, .56f, 0, .72f, .56f, .56f, .48f, -.2f, 0, -.7f, -.48f, -.2f);
    static void Hex(Art a, Color c) => a.Ngon(0, 0, 1, 6, 30, c).Ngon(0, 0, .86f, 6, 30, Ink).Ngon(0, 0, .79f, 6, 30, Color.Lerp(Ink, c, .35f));

    static Icons()
    {
        void Spell(string tag, int kind, Color tint, Action<Art> glyph) => drawings[tag] = a => { Badge(a, tint, kind); glyph(a); };

        Color violet = new Color(.82f, .5f, 1), rose = new Color(1, .4f, .8f), mint = new Color(.5f, 1, .6f), ice = new Color(.4f, .9f, 1), olive = new Color(.62f, .72f, .35f), gold = new Color(1, .82f, .3f), lime = new Color(.55f, 1, .15f), pale = new Color(.6f, .8f, 1), cream = new Color(1, .9f, .5f);
        Spell("SPK", 0, violet, a => a.Star(.08f, .08f, .68f, .17f, 4, 0, Bone).Star(.08f, .08f, .34f, .1f, 4, 45, violet).Line(-.62f, -.62f, -.3f, -.3f, .09f, violet).Line(-.66f, -.3f, -.46f, -.18f, .06f, violet));
        Spell("TRG", 0, rose, a => a.Path(.1f, Bone, -.4f, .58f, -.62f, .58f, -.62f, -.58f, -.4f, -.58f).Path(.1f, Bone, .4f, .58f, .62f, .58f, .62f, -.58f, .4f, -.58f).Star(0, 0, .46f, .13f, 6, 90, rose).Disc(0, 0, .11f, Bone));
        Spell("PIN", 0, mint, a => a.Path(.08f, mint, -.66f, .5f, -.28f, -.5f, .08f, .2f, .3f, -.14f).Disc(.42f, -.28f, .27f, Bone).Disc(.34f, -.2f, .08f, mint).Box(0, -.68f, .66f, .045f, .02f, Bone));
        Spell("RAIL", 0, ice, a => a.Line(-.62f, -.62f, .5f, .5f, .12f, Bone).Poly(Bone, .72f, .72f, .24f, .56f, .56f, .24f).Path(.08f, ice, -.5f, -.1f, -.16f, -.16f, -.1f, -.5f).Path(.08f, ice, -.18f, .22f, .16f, .16f, .22f, -.18f));
        Spell("FRAG", 0, olive, a => a.Disc(-.04f, -.14f, .46f, Bone).Box(-.04f, .36f, .17f, .1f, .03f, Steel).Path(.09f, Steel, .06f, .46f, .36f, .52f, .46f, .24f).Ring(-.34f, .48f, .14f, .07f, Orng).Box(-.04f, -.14f, .45f, .045f, 0, olive).Box(-.04f, -.14f, .045f, .45f, 0, olive));
        Spell("RKT", 0, Orng, a => a.Poly(Bone, .66f, .66f, .6f, .16f, -.1f, -.54f, -.54f, -.1f, .16f, .6f).Poly(Orng, -.06f, .36f, -.5f, .3f, -.38f, -.02f).Poly(Orng, .36f, -.06f, .3f, -.5f, -.02f, -.38f).Disc(.22f, .22f, .13f, Ink).Flame(-.48f, -.46f, .42f, Orng, gold));
        Spell("BORE", 0, gold, a => a.Poly(Bone, .72f, 0, -.12f, .5f, -.12f, -.5f).Box(-.3f, 0, .17f, .5f, .04f, Steel).Box(-.6f, 0, .12f, .28f, .04f, gold).Path(.07f, gold, .02f, .42f, .14f, -.36f).Path(.07f, gold, .26f, .27f, .36f, -.2f));
        Spell("EMB", 0, Orng, a => a.Flame(0, -.02f, 1.08f, Orng, gold).Disc(.5f, .46f, .08f, gold).Disc(-.52f, .42f, .06f, Orng));
        Spell("ACID", 0, lime, a => a.Drop(-.08f, -.04f, .42f, lime).Disc(-.2f, -.26f, .1f, Ink).Disc(.04f, -.1f, .06f, Ink).Disc(.46f, .4f, .14f, Bone).Disc(.56f, -.02f, .08f, lime).Disc(.34f, .66f, .06f, lime));
        Spell("H2O", 0, Sky, a => a.Drop(0, .06f, .4f, Sky).Arc(-.02f, -.08f, .24f, 190, 260, .08f, Bone).Path(.09f, Bone, -.66f, -.62f, -.33f, -.5f, 0, -.62f, .33f, -.5f, .66f, -.62f));
        Spell("OIL", 0, new Color(.75f, .58f, .35f), a => a.Box(0, -.04f, .42f, .58f, .1f, Steel).Box(0, .3f, .48f, .06f, .03f, Bone).Box(0, -.38f, .48f, .06f, .03f, Bone).Drop(0, -.08f, .17f, Ink).Disc(.14f, .66f, .11f, Ink));
        Spell("ARC", 0, pale, a => a.Bolt(.92f, Bone).Path(.06f, pale, -.66f, .3f, -.4f, .42f, -.5f, .62f).Path(.06f, pale, .66f, -.24f, .42f, -.4f, .54f, -.62f));
        Spell("BLNK", 0, new Color(.3f, 1, 1), a => a.Ring(-.32f, -.3f, .28f, .09f, Steel).Ring(.32f, .3f, .28f, .09f, Bone).Disc(.32f, .3f, .11f, new Color(.3f, 1, 1)).Arrow(-.34f, .14f, .0f, .5f, .09f, new Color(.3f, 1, 1)));
        Spell("NULL", 0, new Color(.55f, .2f, .9f), a => a.Disc(0, 0, .62f, Viol).Disc(0, 0, .5f, Ink).Arc(0, 0, .36f, 20, 210, .07f, Bone).Arc(0, 0, .22f, 200, 390, .07f, Viol).Line(-.74f, -.2f, .74f, .2f, .05f, Bone));
        Spell("THRM", 0, Orng, a => a.Disc(-.34f, -.34f, .24f, Bone).Disc(.34f, -.34f, .24f, Bone).Disc(0, .1f, .24f, Bone).Star(0, .66f, .28f, .1f, 4, 0, gold).Disc(0, -.34f, .1f, Orng));
        Spell("GEL", 0, new Color(.55f, 1, .9f), a => a.Drop(0, -.2f, .4f, new Color(.55f, 1, .9f)).Disc(-.12f, -.3f, .08f, Bone).Arrow(0, -.7f, 0, .74f, .08f, Bone));
        Spell("O2", 0, Sky, a => a.Ring(-.14f, .04f, .44f, .14f, Bone).Disc(.5f, -.42f, .13f, Sky).Disc(.5f, -.42f, .06f, Ink));
        Spell("H2", 0, new Color(.95f, .95f, 1), a => a.Line(-.46f, -.5f, -.46f, .5f, .13f, Bone).Line(.04f, -.5f, .04f, .5f, .13f, Bone).Line(-.46f, 0, .04f, 0, .13f, Bone).Disc(.5f, -.42f, .13f, Sky));
        Spell("DMG+", 1, Pink, a => a.Poly(Bone, 0, .66f, .46f, .1f, .18f, .1f, .18f, -.2f, -.18f, -.2f, -.18f, .1f, -.46f, .1f).Box(0, -.44f, .42f, .11f, .03f, Pink));
        Spell("SPD+", 1, ice, a => a.Path(.14f, Bone, -.48f, -.44f, -.04f, 0, -.48f, .44f).Path(.14f, ice, .02f, -.44f, .46f, 0, .02f, .44f));
        Spell("AIM", 1, mint, a => a.Ring(0, 0, .42f, .09f, Bone).Disc(0, 0, .11f, mint).Line(0, .26f, 0, .68f, .09f, Bone).Line(0, -.26f, 0, -.68f, .09f, Bone).Line(.26f, 0, .68f, 0, .09f, Bone).Line(-.26f, 0, -.68f, 0, .09f, Bone));
        Spell("HOME", 1, rose, a => a.Ring(.22f, .2f, .3f, .08f, Bone).Disc(.22f, .2f, .11f, rose).Arc(.12f, -.02f, .56f, 190, 285, .1f, rose).Arrow(.14f, -.57f, .42f, -.36f, .1f, rose));
        Spell("FAST", 1, lime, a => a.Arc(0, 0, .46f, 110, 400, .13f, Bone).Poly(lime, .18f, .66f, .68f, .34f, .2f, .18f).Path(.09f, lime, 0, .22f, 0, 0, .2f, -.12f));
        Spell("BOOM", 1, Orng, a => a.Star(0, 0, .72f, .36f, 8, 0, Orng).Star(0, 0, .46f, .24f, 8, 22, gold).Disc(0, 0, .15f, Bone));
        Spell("BNC", 1, mint, a => a.Box(-.56f, 0, .06f, .6f, .02f, Steel).Path(.11f, Bone, .42f, .56f, -.4f, .04f, .1f, -.28f).Arrow(.1f, -.28f, .48f, -.54f, .11f, Bone).Disc(-.4f, .04f, .11f, mint));
        Spell("HEAT", 1, Orng, a => a.Flame(.28f, .18f, .62f, Orng, gold).Line(-.62f, -.6f, -.1f, -.16f, .14f, gold).Line(-.6f, -.22f, -.26f, .06f, .09f, Orng).Line(-.24f, -.62f, .06f, -.38f, .09f, Orng));
        Spell("X2", 2, cream, a => a.Arrow(0, -.44f, -.34f, .34f, .11f, Bone).Arrow(0, -.44f, .34f, .34f, .11f, Bone).Disc(0, -.44f, .13f, cream));
        Spell("X3", 2, cream, a => a.Arrow(0, -.42f, -.4f, .14f, .1f, Bone).Arrow(0, -.42f, 0, .5f, .1f, Bone).Arrow(0, -.42f, .4f, .14f, .1f, Bone).Disc(0, -.42f, .13f, cream));

        // perks
        drawings["perk:fireproof"] = a => { Hex(a, Pink); Shield(a); a.Flame(0, -.02f, .72f, Orng, gold); };
        drawings["perk:acidproof"] = a => { Hex(a, Pink); Shield(a); a.Drop(0, -.06f, .25f, lime); };
        drawings["perk:blastproof"] = a => { Hex(a, Pink); Shield(a); a.Star(0, .02f, .42f, .2f, 8, 0, Orng).Disc(0, .02f, .1f, Bone); };
        drawings["perk:tinker"] = a => { Hex(a, Pink); a.Line(-.42f, -.42f, .14f, .14f, .2f, Bone).Disc(.26f, .26f, .28f, Bone).Line(.26f, .26f, .58f, .58f, .19f, Color.Lerp(Ink, Pink, .35f)).Disc(-.42f, -.42f, .06f, Ink); };
        drawings["perk:tank"] = a => { Hex(a, Pink); foreach (float x in new[] { -.24f, .24f }) a.Box(x, -.08f, .18f, .44f, .17f, Bone).Box(x, .42f, .07f, .07f, .02f, Steel).Box(x, -.06f, .18f, .07f, 0, Acid); };
        drawings["perk:vampire"] = a => { Hex(a, Pink); a.Box(0, .36f, .5f, .09f, .05f, Bone).Poly(Bone, -.42f, .32f, -.16f, .32f, -.29f, -.14f).Poly(Bone, .42f, .32f, .16f, .32f, .29f, -.14f).Drop(0, -.34f, .17f, Pink); };
        drawings["perk:spare"] = a => { Hex(a, Pink); Heart(a, -.12f, .06f, .5f, Steel); Heart(a, .14f, -.1f, .58f, Bone); a.Box(.14f, -.05f, .05f, .17f, 0, Pink).Box(.14f, -.05f, .17f, .05f, 0, Pink); };
        drawings["perk:greed"] = a => { Hex(a, Pink); foreach (var (x, y) in new[] { (-.24f, -.36f), (-.24f, -.14f), (-.24f, .08f), (.24f, -.36f), (.24f, -.14f), (.24f, .08f), (.24f, .3f) }) a.Box(x, y, .22f, .085f, .05f, gold); };
        drawings["perk:infinite"] = a => { Hex(a, Pink); a.Ring(-.28f, 0, .26f, .13f, Bone).Ring(.28f, 0, .26f, .13f, Acid); };

        // the body's state and the gauges
        drawings["hp"] = a => { Heart(a, 0, 0, .95f, Pink); a.Path(.09f, Bone, -.62f, .02f, -.22f, .02f, -.08f, .3f, .1f, -.24f, .22f, .02f, .62f, .02f); };
        drawings["jet"] = a => a.Poly(Bone, -.34f, .8f, .34f, .8f, .46f, .2f, .28f, -.08f, -.28f, -.08f, -.46f, .2f).Box(0, .4f, .32f, .06f, 0, Acid).Flame(0, -.46f, .66f, Acid, Bone);
        drawings["mana"] = a => a.Ngon(0, 0, .94f, 6, 90, Viol).Ngon(0, 0, .72f, 6, 90, Ink).Bolt(.68f, Bone);
        drawings["air"] = a => a.Ring(-.2f, -.22f, .44f, .12f, Sky).Ring(.42f, .3f, .24f, .1f, Sky).Ring(-.04f, .62f, .15f, .08f, Bone).Disc(-.38f, -.04f, .09f, Bone);
        drawings["delay"] = a => a.Ring(0, 0, .72f, .13f, Bone).Path(.11f, Bone, 0, .46f, 0, 0, .32f, -.18f);
        drawings["recharge"] = a => a.Arc(0, 0, .62f, 60, 340, .16f, Orng).Poly(Orng, .28f, .86f, .86f, .42f, .24f, .28f);
        drawings["coin"] = a => a.Ngon(0, 0, .96f, 6, 30, gold).Ngon(0, 0, .7f, 6, 30, Ink).Ngon(0, 0, .56f, 6, 30, gold).Box(0, 0, .09f, .34f, .02f, Ink);
        drawings["fire"] = a => a.Flame(0, -.02f, 1.3f, Orng, gold);
        drawings["wet"] = a => a.Drop(-.14f, -.06f, .46f, Sky).Drop(.54f, .26f, .2f, Sky).Disc(-.3f, -.3f, .09f, Bone);
        drawings["oiled"] = a => a.Drop(0, -.06f, .52f, new Color(.75f, .58f, .35f)).Drop(0, -.06f, .34f, Ink).Disc(-.15f, -.26f, .08f, Bone);
        drawings["bloody"] = a => a.Disc(-.06f, -.1f, .44f, Pink).Disc(.46f, .36f, .18f, Pink).Disc(-.54f, .42f, .12f, Pink).Disc(.56f, -.4f, .11f, Pink).Line(-.06f, -.1f, .46f, .36f, .1f, Pink).Disc(-.2f, .04f, .09f, Bone);

        // the glass of a flask; the liquid is painted behind it
        drawings["flask"] = a => a.Path(.09f, Bone, -.2f, .6f, -.2f, .28f, -.54f, -.12f, -.54f, -.74f, -.4f, -.86f, .4f, -.86f, .54f, -.74f, .54f, -.12f, .2f, .28f, .2f, .6f).Box(0, .72f, .28f, .11f, .04f, Steel).Line(-.36f, -.2f, -.36f, -.66f, .06f, new Color(1, 1, 1, .5f));

        // the four rods, by family: pistol, lance, welder, staff
        drawings["rod0"] = a => a.Box(-.05f, .12f, .6f, .2f, .08f, Bone).Box(.68f, .12f, .24f, .08f, .02f, Steel).Poly(Ink, -.44f, -.06f, -.12f, -.06f, -.3f, -.66f, -.62f, -.66f).Poly(Steel, -.4f, -.08f, -.17f, -.08f, -.33f, -.6f, -.57f, -.6f).Box(-.1f, .12f, .3f, .04f, 0, Acid).Disc(.92f, .12f, .09f, Pink);
        drawings["rod1"] = a => a.Box(-.3f, 0, .36f, .2f, .06f, Orng).Box(.4f, .04f, .52f, .07f, .02f, Steel).Poly(Steel, -.6f, -.16f, -.34f, -.16f, -.5f, -.62f, -.74f, -.62f).Box(-.14f, .3f, .26f, .08f, .03f, Ink).Disc(.08f, .3f, .08f, Acid).Ring(.34f, .04f, .14f, .07f, Viol).Ring(.6f, .04f, .14f, .07f, Viol).Disc(.9f, .04f, .09f, Pink);
        drawings["rod2"] = a => a.Box(-.16f, .08f, .5f, .28f, .1f, Viol).Box(.5f, .08f, .2f, .2f, .06f, Steel).Poly(Bone, .68f, .3f, .94f, .46f, .94f, -.3f, .68f, -.14f).Poly(Steel, -.5f, -.18f, -.2f, -.18f, -.34f, -.66f, -.64f, -.66f).Box(-.16f, .08f, .3f, .06f, 0, Acid).Disc(-.46f, .44f, .14f, Steel);
        drawings["rod3"] = a => a.Line(-.72f, -.72f, .28f, .28f, .15f, Steel).Ring(.46f, .46f, .28f, .11f, Bone).Disc(.46f, .46f, .13f, Pink).Line(-.5f, -.34f, -.34f, -.5f, .12f, Acid).Line(-.12f, .04f, .04f, -.12f, .12f, Acid);
    }

    static void Heart(Art a, float x, float y, float s, Color c) =>
        a.Disc(x - .36f * s, y + .2f * s, .42f * s, c).Disc(x + .36f * s, y + .2f * s, .42f * s, c).Poly(c, x - .74f * s, y + .02f * s, x, y - .76f * s, x + .74f * s, y + .02f * s, x, y + .3f * s);

    public static string Rod(Emitter e) => "rod" + Mathf.Abs((e?.name ?? "").GetHashCode()) % 4;
}
