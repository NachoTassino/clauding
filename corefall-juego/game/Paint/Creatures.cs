using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Engine;
using Vector3 = Engine.Vector3;
using P = Clay.Paint;
using F = Clay.Feel;

// How each of those who act looks, and moves: modelled in Clay.cs and painted once into art/actors/<id>.png, one row for each way it aims and a last one of how it
// dies, by `Corefall.exe --creatures art/actors [--only acaro,golem]`. They may be painted over by hand; what is of alpha 250 shines in the dark
public static class Creatures
{
    public enum Act { Rest, Move, Strike, Die }
    public struct Pose { public Act act; public float t, aim; public bool Moves => act == Act.Move; public float Turn => t * Mathf.PI * 2; public float Hit => act != Act.Strike ? 0 : t < .4f ? -t / .4f : t < .6f ? Mathf.Lerp(-1, 1, (t - .4f) / .2f) : 1 - (t - .6f) / .4f; }      // Hit: drawn back, -1, and then forward, 1
    public const int Rests = 4, Moves = 8, Strikes = 5, Dies = 8, Across = Rests + Moves + Strikes;

    static Vector3 V(float x, float y, float z = 0) => new Vector3(x, y, z);
    static float Sin(float a) => Mathf.Sin(a); static float Cos(float a) => Mathf.Cos(a);
    static Vector3 Way(float deg) => V(Cos(deg * Mathf.Deg2Rad), Sin(deg * Mathf.Deg2Rad));
    static Vector3 Up(Vector3 d) => V(-d.y, d.x);
    // where the joint between two bones goes: `bend`, to which side
    static Vector3 Joint(Vector3 a, Vector3 b, float l, float m, Vector3 bend)
    {
        var d = b - a; float far = Mathf.Clamp(d.magnitude, Mathf.Abs(l - m) + .1f, l + m - .05f); var w = d.normalized; float x = (l * l + far * far - m * m) / (2 * far); var side = Vector3.ProjectOnPlane(bend, w).normalized; return a + w * x + side * Mathf.Sqrt(Mathf.Max(0, l * l - x * x));
    }

    // ---- paints
    static P Glow(uint c) => new P(c, F.Glow);
    static readonly P Black = new P(0x23242a, F.Metal), Iron = new P(0x5b6066, F.Metal), Steel = new P(0x8b9298, F.Metal), Rusty = new P(0x7a4a2c, F.Rust), Rag = new P(0x5a4c3c, F.Cloth), Dark = new P(0x2c2723, F.Cloth), Leather = new P(0x4a3324, F.Cloth),
        Skin = new P(0x9a7868, F.Flesh), Pale = new P(0x9c988a, F.Flesh), Raw = new P(0x7e2c28, F.Flesh), Gore = new P(0x4c1518, F.Flesh), Bone = new P(0xb8ab8c, F.Bone), Horn = new P(0x54483a, F.Bone), Chitin = new P(0x4a2a2e, F.Slime), Red = Glow(0xff3a24), Amber = Glow(0xffa12e), Ice = Glow(0x9fe9ff), Green = Glow(0x9dff4a), Violet = Glow(0xc77dff), White = Glow(0xfff2d0), Cyan = Glow(0x52e0ff);

    // ---- on two legs
    enum Head { Visor, Hood, Skull, Mask, Slit, Sunk, Long, Open, Split } enum Holds { Pistol, Rifle, Shotgun, Flamer, Long, Launcher, Heavy, Sprayer, Torch, Claws, Fists, Blades, Drill, Nothing }
    class Biped
    {
        public float leg = 12, trunk = 10, wide = 4.2f, limb = 1.5f, lean = 1, neck = 3, arm = 6.2f, skull = 2.7f, belly = 0, step = 5.5f, drag = 0, pads = 0; public Head head = Head.Visor; public Holds holds = Holds.Rifle;
        public P body = Dark, plate = Iron, skin = Skin, dark = Black, glow = Red; public int armour = 1, tanks = 0; public bool pack, coat, spikes; public Action<Clay, Pose, Vector3, Vector3> more;      // (from its hips and its chest)
    }
    static void Two(Clay c, Pose p, Biped s)
    {
        float turn = p.Turn, go = p.Moves ? 1 : 0, breath = Sin(turn) * (p.act == Act.Rest ? .35f : 0), hit = p.Hit; bool guns = s.holds < Holds.Claws;
        float bob = Mathf.Abs(Cos(turn)) * .9f * go * s.leg / 12, low = guns || p.act != Act.Strike ? 0 : -hit * .8f;
        var hips = V(low, s.leg * .96f - bob + 1.2f); var chest = hips + V(s.lean + (guns ? 0 : hit * 2.2f) + go * .8f, s.trunk * .72f + breath * .5f); var top = chest + V(s.lean * .5f + (guns ? 0 : hit), s.trunk * .3f + s.neck + breath);
        c.middle = (s.leg + s.trunk) * .9f;
        for (int i = 0; i < 2; i++)
        {
            float z = i == 0 ? s.wide * .52f : -s.wide * .52f, a = turn + i * Mathf.PI, lift = Mathf.Max(0, Cos(a)) * 3.4f * go * (i == 0 ? 1 : 1 - s.drag); var hip = hips + V(0, -.6f, z); var foot = V(Sin(a) * s.step * go * (i == 1 ? 1 - s.drag * .5f : 1) + (1 - go) * (i == 0 ? -2 : 1.8f) - s.lean * .2f, 1.4f + lift, z * 1.15f);
            var knee = Joint(hip, foot, s.leg * .52f, s.leg * .5f, V(1, 0, 0)); float thick = s.limb;
            c.Limb(s.body, hip, knee, thick * 1.35f, thick * 1.05f, 1).Limb(s.armour > 0 ? s.plate : s.body, knee + V(0, -.4f), foot, thick * 1.1f, thick * .85f, .6f).Block(s.dark, foot + V(thick * .55f, -.3f), V(thick * 1.7f, thick * .75f, thick * 1.05f), lift * 5, .6f);
            if (s.armour > 0) c.Ball(s.plate, knee + V(thick * .7f, 0), V(thick * .8f, thick * 1.1f, thick), 0, .2f); if (s.armour > 1) c.Block(s.plate, (hip + knee) * .5f + V(thick * .5f, 0, z > 0 ? 0 : -.5f), V(thick * 1.1f, s.leg * .2f, thick * 1.2f), Mathf.Atan2(hip.x - knee.x, hip.y - knee.y) * -Mathf.Rad2Deg, .5f);
        }
        // the trunk
        c.Ball(s.body, hips, V(s.wide * .72f, s.wide * .6f, s.wide * .85f), 0, 1.5f).Limb(s.body, hips, chest, s.wide * .72f, s.wide * .85f, 1.5f); if (s.belly > 0) c.Ball(s.skin, (hips + chest) * .5f + V(s.belly * .45f, -.5f), V(s.belly, s.belly * 1.1f, s.belly * 1.05f), 0, 2);
        if (s.armour > 0) c.Block(s.plate, chest + V(.6f, -.4f), V(s.wide * .78f, s.trunk * .29f, s.wide * .92f), -4 * s.lean, 1.2f, .3f).Block(s.dark, hips + V(0, .8f), V(s.wide * .82f, .8f, s.wide * .92f), 0, .4f); else c.Ball(s.body, chest, V(s.wide * .85f, s.trunk * .33f, s.wide), 0, 1.5f);
        if (s.armour > 1) c.Block(s.plate, chest + V(s.wide * .5f, .6f), V(s.wide * .5f, s.trunk * .2f, s.wide * .7f), -8, .7f).Block(s.dark, (hips + chest) * .5f + V(s.wide * .45f, 0), V(s.wide * .4f, s.trunk * .14f, s.wide * .7f), 0, .4f);
        if (s.coat) for (int k = 0; k < 2; k++) c.Limb(s.body, hips + V(-1.4f, 0, k == 0 ? 1.6f : -1.6f), hips + V(-2.6f - go * 1.6f + Sin(turn + k) * go * 1.4f, -s.leg * .62f, k == 0 ? 2 : -2), 2.3f, 1.7f, 1);
        if (s.pack) c.Block(s.dark, chest + V(-s.wide * 1.05f, -.3f), V(s.wide * .55f, s.trunk * .36f, s.wide * .75f), 0, .7f).Block(s.plate, chest + V(-s.wide * 1.5f, 1), V(.5f, 1.4f, s.wide * .5f), 0, .3f);
        for (int k = 0; k < s.tanks; k++) { var at = chest + V(-s.wide * 1.25f, -.4f, s.tanks == 1 ? 0 : k == 0 ? 1.9f : -1.9f); c.Limb(Rusty, at + V(0, -s.trunk * .32f), at + V(0, s.trunk * .32f), 1.8f, 1.8f, 0).Ball(Steel, at + V(0, s.trunk * .32f + 1.6f), .8f, 0).Block(s.glow, at + V(-1.6f, 0), V(.5f, .9f, .5f), 0, .2f); }
        if (s.spikes) for (int k = 0; k < 4; k++) { var at = chest + V(-s.wide * .7f, s.trunk * (.25f - k * .2f)); c.Limb(s.dark, at, at + V(-3.4f + k * .5f, 2.6f - k * .7f), 1, .3f, .5f); }
        s.more?.Invoke(c, p, hips, chest);
        // the head
        float r = s.skull; c.Limb(s.head is Head.Skull or Head.Open or Head.Long or Head.Split ? s.skin : s.dark, chest + V(.4f, s.trunk * .2f), top, r * .55f, r * .6f, 1); float nod = Sin(turn) * (p.act == Act.Rest ? 3 : 0) + (guns ? p.aim * .35f : -hit * 8); var look = Way(nod); var over = Up(look);
        switch (s.head)
        {
            case Head.Visor: c.Ball(s.plate, top, V(r, r * .98f, r * .95f), nod, .2f).Block(s.dark, top + look * r * .62f + over * .1f, V(r * .5f, r * .42f, r * .8f), nod, .4f).Block(s.glow, top + look * r * .98f + over * .2f, V(r * .24f, r * .17f, r * .62f), nod, .1f).Block(s.plate, top + over * r * .72f, V(r * .95f, r * .2f, r * .5f), nod, .3f); break;
            case Head.Hood: c.Ball(s.body, top - look * r * .1f, V(r * 1.12f, r * 1.12f, r * 1.05f), nod, .6f).Ball(s.dark, top + look * r * .6f - over * r * .1f, V(r * .62f, r * .7f, r * .7f), nod, .1f).Block(s.plate, top + look * r * 1.0f - over * r * .45f, V(r * .4f, r * .3f, r * .5f), nod, .4f); foreach (float z in new[] { -.42f, .42f }) c.Ball(s.glow, top + look * r * 1.1f + over * r * .16f + V(0, 0, z * r), r * .24f, 0); break;
            case Head.Mask: c.Ball(s.plate, top, V(r, r, r * .95f), nod, .3f).Ball(s.dark, top + look * r * .55f, V(r * .65f, r * .75f, r * .8f), nod, .1f).Limb(Iron, top + look * r * .8f - over * r * .4f, top + look * r * 1.5f - over * r * .75f, r * .34f, r * .4f, 0).Ball(s.glow, top + look * r * 1.05f + over * r * .2f + V(0, 0, -.4f * r), V(r * .3f, r * .34f, r * .34f), nod, 0); break;
            case Head.Slit: c.Ball(s.plate, top, V(r * 1.05f, r * 1.1f, r), nod, .2f).Block(s.plate, top + look * r * .55f - over * r * .1f, V(r * .55f, r * 1.0f, r * .8f), nod, .5f).Block(s.glow, top + look * r * 1.08f + over * r * .22f, V(r * .14f, r * .18f, r * .62f), nod, .1f); break;
            case Head.Sunk: c.Ball(s.dark, top - V(0, r * .3f), V(r, r * .85f, r), nod, .8f).Block(s.glow, top + look * r * .85f - over * r * .25f, V(r * .24f, r * .2f, r * .7f), nod, .1f); break;
            case Head.Skull: c.Ball(s.skin, top, V(r * 1.02f, r * .95f, r * .82f), nod, .6f).Limb(s.skin, top + look * r * .3f - over * r * .5f, top + look * r * .85f - over * r * (.95f + .3f * Mathf.Max(0, hit)), r * .5f, r * .34f, .6f).Ball(s.dark, top + look * r * .72f + over * r * .12f + V(0, 0, -r * .45f), V(r * .34f, r * .32f, r * .3f), nod, 0).Ball(s.glow, top + look * r * .9f + over * r * .12f + V(0, 0, -r * .5f), r * .17f, 0); break;
            case Head.Open: c.Ball(s.skin, top - look * r * .15f, V(r * .85f, r * .85f, r * .8f), nod, .6f); for (int k = -1; k <= 1; k++) { var d = Way(nod + k * (34 + 16 * Mathf.Max(0, hit)) + 8); c.Limb(Raw, top, top + d * r * 1.75f, r * .5f, r * .16f, .8f).Limb(Bone, top + d * r * .9f, top + d * r * 1.55f + Up(d) * -k * .8f, .4f, .16f, 0); } c.Ball(s.glow, top + look * r * .5f, r * .28f, 0); break;
            case Head.Long: c.Ball(s.skin, top + V(0, r * .6f), V(r * .72f, r * 1.65f, r * .7f), nod - 6, .6f).Limb(s.dark, top + look * r * .6f - over * r * .2f, top + look * r * .55f - over * r * (1.1f + .5f * Mathf.Max(0, hit)), r * .3f, r * .22f, 0).Ball(s.glow, top + look * r * .62f + over * r * .75f + V(0, 0, -r * .5f), r * .24f, 0).Ball(s.dark, top + look * r * .5f - over * r * .1f + V(0, 0, -r * .4f), V(r * .3f, r * (.5f + .5f * Mathf.Max(0, hit)), r * .3f), nod, 0); break;
            case Head.Split: c.Limb(s.skin, top, top + V(r * .8f, r * 1.5f), r * .62f, r * .3f, .6f).Limb(s.skin, top, top + V(-r * .6f, r * 1.4f), r * .62f, r * .3f, .6f).Ball(s.glow, top + V(r * .15f, r * .5f, -r * .3f), r * .3f, 0); break;
        }
        // the arms, and what they hold
        var shoulders = new[] { chest + V(-.2f, s.trunk * .16f, s.wide * .98f), chest + V(-.2f, s.trunk * .16f, -s.wide * .98f) }; float al = s.arm; var hands = new Vector3[2]; var d0 = Way(p.aim);
        if (guns)
        {
            float back = p.act == Act.Strike ? Mathf.Max(0, 1 - p.t * 1.6f) * 1.8f : 0, bobs = Sin(turn * 2) * .5f * go; bool shoulder = s.holds is Holds.Launcher or Holds.Heavy; var grip = chest + V(0, s.trunk * (shoulder ? .05f : .1f) + bobs, -s.wide * .55f) + d0 * (al * (s.holds == Holds.Pistol ? 1.45f : .72f) - back) - Up(d0) * (s.holds == Holds.Heavy ? 2.4f : .4f);
            float fore = s.holds switch { Holds.Pistol => .3f, Holds.Long => 5.4f, Holds.Shotgun => 4.6f, Holds.Heavy => 3.6f, _ => 4 }; hands[1] = grip - Up(d0) * .7f; hands[0] = s.holds == Holds.Torch ? chest + V(2, -3 + bobs, s.wide) : grip + d0 * fore - Up(d0) * .5f; Gun(c, s, grip, p.aim, p.act == Act.Strike && p.t < .3f);
        }
        else if (s.holds == Holds.Nothing) { for (int i = 0; i < 2; i++) hands[i] = shoulders[i] + V(Sin(turn + i * Mathf.PI + Mathf.PI) * 2 * go + 1, -al * 1.75f); }
        else for (int i = 0; i < 2; i++)
        {
            float swing = Sin(turn + (i == 0 ? Mathf.PI : 0)) * go, a = (s.holds == Holds.Blades ? -6 : s.head == Head.Long ? -72 : s.holds is Holds.Fists or Holds.Drill ? -62 : -40) + swing * 22 + breath * 6 + (i == 0 ? 10 : 0); if (p.act == Act.Strike) a = Mathf.Lerp(a, hit < 0 ? 105 : -18, Mathf.Abs(hit)) - (i == 0 ? 12 : 0); float far = al * (p.act == Act.Strike ? 1.55f + .3f * Mathf.Max(0, hit) : s.holds == Holds.Blades ? 1.15f : 1.62f); hands[i] = shoulders[i] + Way(a) * far;
        }
        for (int i = 0; i < 2; i++)
        {
            var elbow = Joint(shoulders[i], hands[i], al, al * .95f, guns || s.holds == Holds.Nothing ? V(-.3f, -1, i == 0 ? .4f : -.4f) : V(-.6f, -.7f, i == 0 ? .5f : -.5f)); float t = s.limb * (s.holds == Holds.Fists ? 1.35f : .92f);
            c.Limb(s.body, shoulders[i], elbow, t * 1.1f, t * .9f, .8f).Limb(s.armour > 0 ? s.plate : s.skin, elbow, hands[i], t * (s.holds == Holds.Fists ? 1.05f : .95f), t * (s.holds == Holds.Fists ? 1.2f : .8f), .6f); if (s.pads > 0) c.Ball(s.plate, shoulders[i] + V(0, .7f), V(s.pads, s.pads * .82f, s.pads), 0, .2f);
            var way = (hands[i] - elbow).normalized; float deg = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg;
            if (guns || s.holds == Holds.Nothing) c.Ball(s.dark, hands[i], t * 1.05f, .3f);
            else if (s.holds == Holds.Fists) c.Block(s.plate, hands[i] + way * 1.5f, V(t * 1.15f, t * 1.2f, t * 1.2f), deg, 1, .5f);
            else if (s.holds == Holds.Claws) for (int k = -1; k <= 1; k++) { var w = Way(deg + k * 22 - 8); c.Limb(s.dark, hands[i], hands[i] + w * 3.2f + V(0, 0, k * .7f), .6f, .22f, .3f); }
            else if (s.holds == Holds.Blades) { var w = Way(deg - 62 + (p.act == Act.Strike ? 48 * Mathf.Max(0, hit) : 0)); c.Limb(s.skin, hands[i], hands[i] + w * 3, 1.1f, .9f, .6f).Limb(Bone, hands[i] + w * 2, hands[i] + w * 11 + Up(w) * 1.6f, 1.15f, .2f, .4f); }
            else if (s.holds == Holds.Drill) { if (i == 1) { c.Limb(Iron, hands[i] - way, hands[i] + way * 3, 2.3f, 2.3f, 0).Limb(Steel, hands[i] + way * 3, hands[i] + way * 9, 2, .3f, 0); for (int k = 0; k < 3; k++) c.Block(Black, hands[i] + way * (4 + k * 1.6f), V(.35f, 1.9f - k * .45f, 1.7f - k * .4f), deg + 25, .2f); } else c.Block(Iron, hands[i] + way * 1.4f, V(1.8f, 1.8f, 1.8f), deg, .5f).Block(s.glow, hands[i] + way * 3.2f, V(.6f, 1, 1), deg, .3f); }
        }
    }
    static void Gun(Clay c, Biped s, Vector3 g, float deg, bool fires)
    {
        var d = Way(deg); var u = Up(d); float end; Vector3 A(float x, float y, float z = 0) => g + d * x + u * y + V(0, 0, z);
        switch (s.holds)
        {
            case Holds.Pistol: c.Block(Black, A(1.4f, .7f), V(2.2f, .7f, .6f), deg, .2f).Block(Iron, A(0, -.4f), V(.6f, 1.1f, .5f), deg, .2f); end = 3.8f; break;
            case Holds.Shotgun: c.Block(Black, A(1, .5f), V(3, 1.1f, .8f), deg, .3f).Limb(Steel, A(3, 1), A(9, 1), .8f, .8f, 0).Limb(Black, A(3, -.1f), A(7, -.1f), .75f, .75f, 0).Block(Leather, A(-3, -.3f), V(2, 1, .7f), deg - 10, .4f); end = 9.4f; break;
            case Holds.Flamer: c.Block(Black, A(1, .3f), V(3, 1.3f, 1), deg, .4f).Limb(Iron, A(3, .5f), A(8.5f, .5f), .9f, 1, 0).Block(Amber, A(9.6f, .5f), V(.6f, .8f, .8f), deg, .3f).Limb(Rusty, A(.5f, -1.6f), A(4, -1.6f), 1, 1, 0); end = 10.5f; break;
            case Holds.Long: c.Block(Black, A(.8f, .4f), V(3.4f, 1, .7f), deg, .3f).Limb(Steel, A(4, .7f), A(15, .7f), .62f, .55f, 0).Limb(Black, A(0, 2.2f), A(3.6f, 2.2f), .7f, .9f, 0).Ball(s.glow, A(4.2f, 2.2f), .55f, 0).Block(Black, A(-3.4f, -.1f), V(1.8f, 1, .6f), deg, .3f); end = 15.6f; break;
            case Holds.Launcher: c.Limb(s.plate, A(-6, 2), A(8, 2), 1.7f, 1.7f, 0).Limb(Black, A(7, 2), A(9.4f, 2), 2.1f, 2.1f, 0).Block(Black, A(1, .2f), V(1, 1.2f, .7f), deg, .3f).Block(s.glow, A(-6.4f, 2), V(.4f, .9f, .9f), deg, .2f); end = 10; break;
            case Holds.Heavy: c.Block(Black, A(1, 1), V(4.2f, 2, 1.7f), deg, .5f).Limb(Iron, A(4, 1.6f), A(12, 1.6f), .7f, .7f, 0).Limb(Steel, A(4, .4f, -.7f), A(12, .4f, -.7f), .7f, .7f, 0).Limb(Iron, A(4, .4f, .7f), A(12, .4f, .7f), .7f, .7f, 0).Block(Black, A(9, .8f), V(.6f, 1.7f, 1.6f), deg, .3f).Block(s.glow, A(-1, 2.9f), V(1.4f, .35f, .6f), deg, .1f); end = 12.6f; break;
            case Holds.Sprayer: c.Block(Black, A(1, .3f), V(2.6f, 1.1f, .9f), deg, .3f).Limb(Iron, A(3, .4f), A(8, .4f), .7f, 1.4f, 0).Ball(s.glow, A(1, 2), V(1.7f, 1.2f, 1.1f), deg, 0); end = 9; break;
            case Holds.Torch: c.Block(Iron, A(1.5f, 0), V(3, 1.6f, 1.4f), deg, .5f).Limb(Rusty, A(4, 0), A(8, 0), 1.2f, .7f, 0).Ball(s.glow, A(8.8f, 0), .95f, 0); end = 9.4f; break;
            default: c.Block(Black, A(1, .5f), V(3.4f, 1.05f, .8f), deg, .3f).Limb(Iron, A(4, .8f), A(9, .8f), .65f, .6f, 0).Block(Iron, A(1.4f, -1.3f), V(.7f, 1.5f, .5f), deg + 12, .2f).Block(Black, A(-3, .1f), V(1.9f, 1, .6f), deg, .3f).Block(s.glow, A(2, 1.8f), V(1, .3f, .4f), deg, .1f); end = 9.8f; break;
        }
        if (fires) c.Ball(s.holds == Holds.Sprayer ? s.glow : White, A(end + 1.4f, s.holds == Holds.Launcher ? 2 : .7f), V(2.2f, 1.3f, 1.3f), deg, 0);
    }

    // ---- on many legs
    static void Legs(Clay c, Pose p, P upper, P lower, int pairs, float high, float from, float to, float broad, float reach, float thick, float splay = 1, float step = 2.4f)
    {
        for (int i = 0; i < pairs; i++) for (int k = 0; k < 2; k++)
        {
            float along = pairs == 1 ? .5f : i / (pairs - 1f), x = Mathf.Lerp(from, to, along), side = k == 0 ? 1 : -1, a = p.Turn + ((i + k) % 2) * Mathf.PI, go = p.Moves ? 1 : 0; float hit = p.act == Act.Strike && i == pairs - 1 ? p.Hit : 0;
            var hip = V(x, high, side * broad); float fx = Mathf.Lerp(-1, 1, along) * reach * .7f * splay + x; var foot = V(fx + Sin(a) * step * go + hit * reach * .5f, .6f + Mathf.Max(0, Cos(a)) * step * .9f * go + Mathf.Abs(hit) * reach * .4f, side * (broad + reach * .75f)); if (c.gone > 0) foot = Vector3.Lerp(foot, V(x * .6f, high * .7f, side * broad), c.gone);
            float len = (foot - hip).magnitude * .62f + reach * .18f; var knee = Joint(hip, foot, len, len, V(Mathf.Lerp(-.5f, .5f, along), 1, side * .5f)); c.Limb(upper, hip, knee, thick * 1.1f, thick * .85f, .6f).Limb(lower, knee, foot, thick * .8f, thick * .3f, .3f);
        }
    }
    static void Mite(Clay c, Pose p, P shell, P under, P eye, P tail)
    {
        c.end = Clay.End.Curls; c.middle = 7; float y = 4.4f + Sin(p.Turn * 2) * (p.Moves ? .3f : .2f), hit = p.Hit; Legs(c, p, shell, under, 3, y, -3, 3, 1.8f, 4.6f, .8f);
        c.Ball(under, V(-.5f, y - .5f), V(5.4f, 1.9f, 2.8f), 0, 1).Ball(shell, V(-2.8f, y + .9f), V(3.7f, 2.5f, 3), 8, .5f).Ball(shell, V(1.5f, y + .7f), V(2.9f, 2.2f, 2.7f), -8, .5f); for (int k = 0; k < 3; k++) c.Limb(Horn, V(-4.6f + k * 2.2f, y + 2.9f), V(-5.6f + k * 2.2f, y + 4.4f), .55f, .18f, .4f);
        var h = V(5 + hit * 2.2f, y - .1f); c.Ball(shell, h, V(1.8f, 1.5f, 1.7f), 0, .6f).Block(eye, h + V(1.2f, .5f), V(.5f, .4f, 1.1f), 0, .2f); foreach (float z in new[] { -.9f, .9f }) c.Limb(Bone, h + V(1.2f, -.7f, z), h + V(3.4f - Mathf.Abs(hit) * .4f, -1.3f + hit, z * .3f), .5f, .16f, .2f); c.Ball(tail, V(-6.2f, y + .6f), V(.9f, .7f, .7f), 0, 0);
    }
    static void Stalker(Clay c, Pose p, P skin, P limb, P eye)
    {
        c.end = Clay.End.Curls; c.middle = 13; float y = 8 + Sin(p.Turn * 2) * .4f, hit = p.Hit; Legs(c, p, limb, limb, 4, y, -4, 4, 2, 11, 1, 1.25f, 4); c.Ball(skin, V(-6, y + 1.4f), V(5.4f, 3.9f, 3.9f), 14, 1.5f).Limb(skin, V(-2, y), V(5, y + .4f), 2.6f, 2.1f, 1.5f);
        for (int k = 0; k < 5; k++) c.Limb(Bone, V(-9 + k * 2.6f, y + 4.2f - k * .5f), V(-10.2f + k * 2.6f, y + 6.6f - k * .7f), .6f, .2f, .5f); var h = V(7.4f + hit * 2.5f, y + .2f); c.Ball(skin, h, V(2.8f, 2.1f, 2), -10, 1.2f); for (int k = 0; k < 4; k++) c.Ball(eye, h + V(1.5f + (k % 2) * .8f, 1 - (k / 2) * .9f, -1.1f), .42f, 0);
        foreach (float z in new[] { -1.1f, 1.1f }) c.Limb(limb, h + V(1.4f, -1, z), h + V(4.6f, -2.2f + hit * 1.6f, z * .5f), .7f, .2f, .3f);
    }
    static void Hound(Clay c, Pose p, P skin, P flesh, P eye, float k, bool alpha)
    {
        c.end = Clay.End.Sinks; c.middle = 11 * k; float a = p.Turn, go = p.Moves ? 1 : 0, y = 9.6f * k + Sin(a * 2) * go * .9f, hit = p.Hit, rock = Sin(a) * go * 1.4f;
        for (int i = 0; i < 4; i++)
        {
            bool front = i < 2; float z = (i % 2 == 0 ? 1 : -1) * 2 * k, f = a + (front ? 0 : 2.6f) + (i % 2) * .7f; var hip = V((front ? 6 : -6) * k, y - .6f + (front ? rock : -rock), z); var foot = V(hip.x + Sin(f) * 5 * k * go + (front ? 1.2f : -.8f) + (1 - go) * (i % 2 == 0 ? 1.7f : -1.3f) + (front ? hit * 3 : 0), .9f + Mathf.Max(0, Cos(f)) * 3 * k * go + (front ? Mathf.Abs(hit) * 3 : 0), z);
            var knee = Joint(hip, foot, 5.2f * k, 5.4f * k, V(front ? -1 : 1, 0)); c.Limb(flesh, hip, knee, 1.9f * k, 1.1f * k, 1).Limb(skin, knee, foot, 1 * k, .7f * k, .6f).Ball(Horn, foot + V(.7f, -.2f), V(1.2f * k, .6f * k, .8f * k), 0, .3f);
        }
        c.Limb(flesh, V(-6 * k, y - rock), V(6 * k, y + .5f + rock), 2.6f * k, 3.3f * k, 1.5f); for (int i = 0; i < 6; i++) c.Limb(Bone, V((4.8f - i * 1.7f) * k, y + 2.2f * k, -1.4f * k), V((4.4f - i * 1.7f) * k, y - 1.8f * k, -2.7f * k), .42f, .3f, .1f);
        for (int i = 0; i < 5; i++) c.Limb(alpha ? Horn : Bone, V((5.5f - i * 2.6f) * k, y + 2.8f * k), V((4.5f - i * 2.6f) * k, y + (alpha ? 6.6f : 4.6f) * k - i * .3f), .7f, .2f, .5f); c.Limb(skin, V(-7.6f * k, y - rock), V(-13 * k, y + 2.5f * k + Sin(a) * 1.4f), 1.1f * k, .3f, .8f);
        var h = V(11.5f * k + hit * 2.5f, y + 2.4f * k + rock); c.Limb(flesh, V(6 * k, y + 1), h, 2.3f * k, 1.8f * k, 1.2f).Ball(skin, h + V(.6f, .3f), V(2.7f * k, 1.9f * k, 1.8f * k), -8, .8f); float jaw = 10 + 16 * Mathf.Abs(hit) + go * 6; c.Limb(skin, h + V(1.4f * k, .2f), h + V(1.4f * k, .2f) + Way(2) * 4.4f * k, 1.2f * k, .7f * k, .6f).Limb(skin, h + V(1, -.8f * k), h + V(1, -.8f * k) + Way(-jaw - 12) * 4.2f * k, .9f * k, .5f * k, .5f);
        for (int i = 0; i < 3; i++) c.Limb(Bone, h + V((2.6f + i * 1.2f) * k, -.3f * k, -.8f), h + V((2.6f + i * 1.2f) * k, -1.5f * k, -.8f), .36f, .12f, 0); c.Ball(eye, h + V(1.6f * k, 1.1f * k, -1.4f * k), .55f * k, 0); if (alpha) c.Ball(eye, h + V(.4f * k, 1.5f * k, -1.5f * k), .4f * k, 0);
    }
    static void Spitter(Clay c, Pose p, P hide, P dark, P glow, P pods)
    {
        c.end = Clay.End.Sinks; c.middle = 12; float hit = p.Hit, full = p.act == Act.Strike ? Mathf.Max(0, -hit) : 0, y = 9.5f + Sin(p.Turn * 2) * .4f; Legs(c, p, hide, dark, 2, y - 1.5f, -4, 4.5f, 3, 6.5f, 1.7f, .9f, 3); c.Ball(hide, V(-1, y), V(7.6f, 5.4f + full, 5.4f), 6, 1.5f);
        foreach (var (x, v, z, r) in new[] { (-5.5f, 4.4f, -1f, 2f), (-2f, 5.6f, -2f, 2.4f), (1.6f, 5f, 0f, 1.9f), (-4f, 5.2f, 2f, 1.8f), (3.6f, 3.6f, -2.2f, 1.4f) }) c.Ball(dark, V(x, y + v - 1.2f, z), V(r * 1.05f, r * .8f, r), 0, .6f).Ball(pods, V(x, y + v, z), r * .72f, .1f);
        var h = V(7.6f + hit * 1.5f, y + .4f); var up = Way(p.aim * .6f + 18 + 16 * Mathf.Max(0, hit)); var down = Way(p.aim * .6f - 22 - 24 * Mathf.Max(0, hit)); c.Ball(glow, h + V(-.5f, -2.8f), V(2.6f + full * 1.3f, 2.1f + full, 2.2f), 0, 0).Limb(dark, h, h + up * 5.6f, 2.5f, 1.3f, 1).Limb(dark, h + V(0, -1), h + V(0, -1) + down * 5, 2, .9f, 1).Ball(glow, h + V(1.6f, -.4f), 1.2f, 0);
        for (int k = 0; k < 4; k++) c.Limb(Bone, h + up * (2.4f + k) - V(0, .8f, .8f), h + up * (2.4f + k) - V(0, 2.4f, .8f), .4f, .13f, 0); c.Ball(glow, h + up * 1.6f + V(0, 2.1f, -1), .6f, 0);
        foreach (float z in new[] { -1.5f, 1.5f }) { var a = V(-7.5f, y + 1, z); var b = V(-12, y + 5 + Sin(p.Turn + z) * 1.5f, z * 2); c.Limb(dark, a, b, 1.1f, .7f, .8f).Limb(dark, b, b + V(-2.6f, 3 + Cos(p.Turn + z)), .7f, .3f, .5f); }
    }

    // ---- in the air
    static void Bell(Clay c, Pose p, P skin, P dark, P glow, float k, int arms, float longs, bool eyed)
    {
        c.end = Clay.End.Sinks; c.middle = 14 * k; float beat = Sin(p.Turn), y = longs + 5 * k + Cos(p.Turn) * .9f, hit = Mathf.Max(0, p.Hit); for (int i = 0; i < arms; i++) { float z = (i % 3 - 1) * 2.2f * k, x = (i / (arms - 1f) - .5f) * 8.4f * k, s = p.Turn + i * 1.3f; var a = V(x, y - 1.4f * k, z); for (int n = 0; n < 4; n++) { var b = a + V(Sin(s - n * .8f) * 1.3f - (p.Moves ? 1.1f : 0) + hit * 3, -longs / 4); c.Limb(dark, a, b, (.95f - n * .16f) * k, (.8f - n * .17f) * k, .3f); a = b; } c.Ball(glow, a, .7f * k, 0); }
        c.Ball(skin, V(0, y + 1.6f * k), V((6.4f + beat * .45f) * k, (5.2f - beat * .5f) * k, 5.8f * k), 0, 1).Ball(dark, V(0, y - 1.6f * k), V(5.6f * k, 2.2f * k, 5 * k), 0, .8f); for (int i = 0; i < 7; i++) c.Ball(glow, V((i - 3) * 1.9f * k, y - .2f * k - Mathf.Abs(i - 3) * .14f, -5.4f * k + Mathf.Abs(i - 3) * .75f), .5f * k, 0);
        if (eyed) c.Ball(dark, V(3.7f * k, y + 1.6f * k, -3 * k), 2.3f * k, .3f).Ball(glow, V(4.7f * k, y + 1.6f * k + p.aim * .02f, -3.9f * k), 1.5f * k, 0).Limb(Black, V(5.7f * k, y + 2.6f * k, -5 * k), V(5.7f * k, y + .6f * k, -5 * k), .34f * k, .34f * k, 0);
    }
    static void Drone(Clay c, Pose p, P body, P dark, P glow, int kind)
    {
        c.end = Clay.End.Breaks; c.middle = 9; float y = 6.5f + Sin(p.Turn) * .7f, t = p.aim; var d = Way(t);
        c.Ball(body, V(0, y), V(4.5f, 3.7f, 4.1f), t * .3f, .3f).Block(dark, V(0, y - .2f), V(4.7f, .8f, 4.2f), t * .3f, .4f); foreach (float s in new[] { -1f, 1f }) { float z = s * 4.8f, x = -1.5f; c.Limb(dark, V(0, y + 1, s * 2), V(x, y + 3.2f, z), .8f, .6f, 0).Limb(dark, V(x, y + 3, z), V(x, y + 4.6f, z), .6f, .5f, 0); float w = 4.4f * Mathf.Abs(Cos(p.Turn * 3 + s)) + .8f; c.Block(Steel, V(x, y + 4.7f, z), V(w, .28f, .5f), 0, .1f); }
        c.Ball(dark, V(3.1f, y) + d * .4f, 2.1f, 0).Ball(glow, V(3.3f, y, -1) + d * 1.5f, 1.25f, 0);
        if (kind == 1) { c.Ball(Rusty, V(-.5f, y - 3.6f), V(2.4f, 1.9f, 2), 0, .2f); for (int k = 0; k < 3; k++) c.Limb(Black, V(-2 + k * 2, y - 4.6f), V(-2.4f + k * 2.2f, y - 6.4f), .5f, .2f, .2f); c.Ball(glow, V(-.5f, y - 3.4f, -2), .7f, 0); }
        else if (kind == 2) { var g = V(1, y - 3.6f); c.Block(dark, g, V(1.6f, 1.2f, 1.2f), t, .3f).Limb(Iron, g + d * 1.4f, g + d * 6.4f, .75f, .6f, 0).Ball(glow, g + d * 6.6f, p.act == Act.Strike && p.t < .3f ? 1.5f : .5f, 0); }
        else if (kind == 3) { foreach (float z in new[] { -3.4f, 3.4f }) { var g = V(-.5f, y - 2.4f, z); c.Block(Iron, g, V(3.4f, 1.5f, 1.3f), t, .3f); foreach (float v in new[] { -.55f, .55f }) c.Ball(Amber, g + d * 3.3f + Up(d) * v, .5f, 0); } }
        else if (kind == 0) { c.Limb(Iron, V(-2, y - 3), V(-2, y - 5.4f), .4f, .3f, 0).Ball(glow, V(-2, y - 5.6f), .5f, 0).Limb(dark, V(-3, y + 3), V(-5, y + 6.4f), .35f, .2f, 0); }
        else { var g = V(.5f, y - 3.4f); c.Limb(kind == 4 ? Rusty : Steel, g + V(-2.4f, 0), g + V(1.4f, 0), 1.7f, 1.7f, 0).Limb(dark, g + V(1, 0), g + V(1, 0) + d * 4.4f, .8f, 1.2f, 0).Ball(kind == 4 ? Amber : Ice, g + V(1, 0) + d * 4.9f, .8f, 0); }
    }

    // ---- without feet
    static void Worm(Clay c, Pose p, P skin, P plate, P glow, int rings, float thick, bool legs)
    {
        c.end = Clay.End.Curls; c.middle = thick * 3; float hit = p.Hit; var last = V(0, 0); for (int i = 0; i < rings; i++)
        {
            float k = i / (rings - 1f), s = p.Turn - i * .75f, r = thick * (.62f + .38f * Sin(Mathf.PI * Mathf.Clamp01(k * .8f + .25f))), x = (k - .5f) * rings * thick * 1.05f, y = r + .3f + (p.Moves ? Mathf.Max(0, Sin(s)) * thick * .75f : Sin(s) * .15f) + (k > .8f ? (k - .8f) * 5 * thick * (.7f + Mathf.Max(0, -hit)) : 0) + (i == rings - 1 ? hit * 1.2f : 0); var at = V(x + (k > .7f ? hit * thick : 0), y);
            c.Ball(skin, at, V(thick * .85f, r, r), 0, 1); if (plate != null) c.Ball(plate, at + V(-.2f, r * .38f), V(thick * .62f, r * .82f, r * .95f), 8, .2f); if (glow != null && i % 2 == 1) c.Ball(glow, at + V(0, r * .1f, -r), r * .2f, 0);
            if (legs) foreach (float z in new[] { -1f, 1f }) { float a = p.Turn * 2 - i * 1.1f + z; c.Limb(Horn, at + V(0, -r * .4f, z * r * .8f), V(x + Sin(a) * 1.4f * (p.Moves ? 1 : .2f), Mathf.Max(.3f, y - r - 1.2f), z * (r + 2.2f)), .6f, .22f, .3f); } last = at;
        }
        float open = 24 + 26 * Mathf.Abs(hit); foreach (float a in new[] { open, -open }) c.Limb(legs ? Horn : Bone, last + V(thick * .5f, 0, 0), last + V(thick * .5f, 0) + Way(a) * thick * 1.5f, thick * .3f, .2f, .3f); c.Ball(glow ?? Red, last + V(thick * .55f, thick * .45f, -thick * .5f), thick * .2f, 0);
    }
    static void Turret(Clay c, Pose p, P body, P glow, bool laser)
    {
        c.end = Clay.End.Breaks; c.middle = 10; foreach (var (x, z) in new[] { (-6f, -4f), (6f, -4f), (0f, 5.5f) }) c.Limb(Iron, V(0, 6.5f), V(x, .8f, z), 1.2f, .9f, .3f).Block(Black, V(x, .6f, z), V(1.6f, .6f, 1.3f), 0, .3f); c.Limb(Black, V(0, 6), V(0, 9), 1.8f, 1.5f, 0); var d = Way(p.aim); var u = Up(d); var g = V(0, 11.5f) - d * (p.act == Act.Strike ? Mathf.Max(0, 1 - p.t * 2) * 1.6f : 0);
        c.Block(body, g, V(4.4f, 2.7f, 2.9f), p.aim, .6f).Block(Black, g - d * 3.6f + u * .4f, V(1.8f, 2.1f, 2.4f), p.aim, .4f).Block(glow, g + d * 3.9f + u * 1.4f - V(0, 0, 1.4f), V(.7f, .5f, .8f), p.aim, .2f); if (laser) c.Limb(Steel, g + d * 4, g + d * 10, 1.7f, 1.1f, 0).Ball(glow, g + d * 10.4f, 1, 0).Block(glow, g + u * 2.7f, V(2.2f, .3f, .7f), p.aim, .1f);
        else foreach (float z in new[] { -1.2f, 1.2f }) c.Limb(Iron, g + d * 4 + V(0, 0, z), g + d * 11 + V(0, 0, z), .75f, .65f, 0); if (p.act == Act.Strike && p.t < .3f) c.Ball(laser ? glow : White, g + d * 12, V(2.2f, 1.4f, 1.4f), p.aim, 0);
    }

    // ---- the great ones
    static void Tank(Clay c, Pose p)
    {
        c.end = Clay.End.Breaks; c.middle = 20; P arm = new P(0x4d5348, F.Metal, .7f); float y = 15 + Sin(p.Turn * 2) * .6f; Legs(c, p, arm, Black, 2, y - 2, -9, 9, 5, 15, 2.6f, 1.1f, 6); c.Block(arm, V(0, y), V(13, 4.4f, 7.4f), 0, 1.6f).Block(Black, V(0, y - 3.4f), V(10.5f, 1.8f, 6.4f), 0, .6f).Block(Rusty, V(-9, y + 1, -6.8f), V(3, 2.4f, 1.4f), 0, .4f); for (int k = 0; k < 4; k++) c.Block(Black, V(-3 + k * 3.4f, y + .3f, -7.6f), V(.5f, 2.6f, .5f), 0, .2f);
        var d = Way(p.aim); var u = Up(d); float kick = p.act == Act.Strike ? Mathf.Max(0, 1 - p.t * 1.5f) * 4 : 0; var g = V(0, y + 7.6f); c.Block(arm, g, V(7.6f, 3.9f, 5.6f), p.aim * .25f, 1.4f).Block(Iron, g + V(-6.5f, .4f), V(3, 2.9f, 4.4f), 0, .6f).Limb(Black, g + d * 5, g + d * (12 - kick), 2.4f, 2.1f, 0).Limb(Iron, g + d * (11 - kick), g + d * (22 - kick), 1.6f, 1.4f, 0).Limb(Black, g + d * (21 - kick), g + d * (24 - kick), 2.1f, 2.1f, 0);
        c.Block(Red, g + V(5.6f, 2, -3.6f), V(1.6f, .55f, 1.3f), 0, .2f).Block(Red, V(12.6f, y + .6f, -3), V(.7f, .7f, 2), 0, .2f).Limb(Black, g + V(-5, 3), g + V(-6.5f, 11), .35f, .2f, 0); if (p.act == Act.Strike && p.t < .3f) c.Ball(White, g + d * 25.5f, V(4.2f, 2.6f, 2.6f), p.aim, 0);
    }
    static void Mother(Clay c, Pose p)
    {
        c.end = Clay.End.Sinks; c.middle = 24; float b = Sin(p.Turn), hit = p.Hit, y = 15 + b * .6f; P sac = new P(0x8a4a44, F.Flesh, .55f), egg = Glow(0xd8c25a); Legs(c, p, Chitin, Horn, 3, y - 4, 2, 12, 4, 12, 1.8f, 1, 4); c.Ball(sac, V(-10, y + .5f), V(15 + b * .5f, 11.5f + b * .6f, 10), 10, 3);
        foreach (var (x, v, r) in new[] { (-20f, 2f, 2.6f), (-15f, 7.4f, 3f), (-8.6f, 9.6f, 2.7f), (-14f, -1f, 3.3f), (-7f, 3.4f, 3f), (-19f, -4.4f, 2.2f), (-2f, 7.4f, 2f), (-9f, -5.4f, 2.4f) }) c.Ball(Gore, V(x, y + v, -7.6f + Mathf.Abs(x + 10) * .32f), r * 1.15f, 1.4f).Ball(egg, V(x + .3f, y + v + .2f, -9.2f + Mathf.Abs(x + 10) * .34f), r * .62f, 0);
        c.Limb(Chitin, V(-2, y + 1), V(12, y + 3), 7.4f, 6, 2.5f).Limb(Chitin, V(11, y + 3), V(17 + hit * 3, y + 4), 5.4f, 4, 2); var h = V(20 + hit * 4, y + 3.6f); c.Ball(Chitin, h, V(5.4f, 4.2f, 4.4f), -10, 1.6f); for (int k = 0; k < 5; k++) c.Limb(Horn, h + V(-2.4f - k * 2.6f, 3.2f + k * .4f, (k % 2) * 3 - 1.5f), h + V(-6 - k * 2.8f, 7.6f + k * .5f, (k % 2) * 5 - 2.5f), 1.2f, .25f, .8f); foreach (float a in new[] { 12f, -34f }) c.Limb(Horn, h + V(3, -.6f), h + V(3, -.6f) + Way(a - (a < 0 ? 24 : -10) * Mathf.Abs(hit)) * 6, 1.1f, .25f, .4f); for (int k = 0; k < 4; k++) c.Ball(Red, h + V(1.4f + k % 2 * 1.4f, 1.3f - k / 2 * 1.2f, -2.4f), .6f, 0);
        foreach (float z in new[] { -4f, 4f }) { float a = 24 + z * 3 + (hit < 0 ? 60 * -hit : -46 * hit); var s = V(11, y + 5, z * 1.4f); var e = s + Way(a + 40) * 8; c.Limb(Chitin, s, e, 1.8f, 1.3f, .8f).Limb(Bone, e, e + Way(a - 48) * 13, 1.3f, .22f, .3f); }
    }
    static void Choir(Clay c, Pose p)
    {
        c.end = Clay.End.Sinks; c.middle = 20; float hit = Mathf.Max(0, p.Hit), y = 21 + Sin(p.Turn) * 1.2f; P skin = new P(0x8f8578, F.Flesh); for (int i = 0; i < 6; i++) { var a = V((i - 2.5f) * 2.6f, y - 7, (i % 2) * 3 - 1.5f); for (int n = 0; n < 4; n++) { var b = a + V(Sin(p.Turn + i - n * .7f) * 1.5f, -3.6f); c.Limb(Gore, a, b, 1.3f - n * .25f, 1.05f - n * .25f, .5f); a = b; } } c.Ball(Raw, V(0, y), V(9, 8, 7), 0, 2);
        foreach (var (x, v, z, r, s) in new[] { (6f, 2f, -4f, 3.6f, 0f), (-1f, 5f, -5f, 3.8f, 1.4f), (-6.6f, 0f, -4f, 3.5f, 2.6f), (2f, -3.6f, -5.4f, 3.4f, 3.8f), (-3f, -5.4f, -3f, 2.8f, 5f), (5f, 7.4f, -1f, 2.9f, .8f) }) { var h = V(x, y + v, z); float open = .5f + .5f * Sin(p.Turn + s) * .5f + hit * .9f; c.Ball(skin, h, V(r * .88f, r * 1.1f, r * .8f), 0, .8f).Ball(Black, h + V(.5f, -r * .45f, -r * .66f), V(r * .3f, r * .26f * (1 + open), r * .3f), 0, 0); foreach (float e in new[] { -.1f, .52f }) c.Ball(Black, h + V(r * e, r * .28f, -r * .7f), V(r * .2f, r * .24f, r * .2f), 0, 0); if (hit > .2f) c.Ball(Violet, h + V(.5f, -r * .45f, -r * .95f), r * .16f, 0); }
    }
    static void Eye(Clay c, Pose p)
    {
        c.end = Clay.End.Sinks; c.middle = 26; float y = 22 + Sin(p.Turn) * 1.4f, hit = p.Hit; var d = Way(p.aim); P skin = new P(0x3d2f45, F.Flesh, .6f), white = new P(0xa79f92, F.Slime, .5f); for (int i = 0; i < 9; i++) { float a = 100 + i * 20 + Sin(p.Turn + i) * 7; var at = V(0, y, (i % 3 - 1) * 4) + Way(a) * 10; for (int n = 0; n < 4; n++) { var b = at + Way(a + Sin(p.Turn - n * .9f + i * 1.7f) * 32 + n * 4) * (4.6f - n * .5f); c.Limb(skin, at, b, 2 - n * .42f, 1.6f - n * .42f, .8f); at = b; } }
        c.Ball(skin, V(-1, y), V(12, 11.4f, 11), 0, 1.5f).Ball(white, V(2.6f, y, -4) + d * 2, V(9, 8.8f, 7.4f), 0, .5f); var i0 = V(5.6f, y, -8) + d * 3.4f; float r = 4.4f - Mathf.Max(0, -hit) * 1.4f; c.Ball(Violet, i0, V(r, r, 3), 0, 0).Ball(Black, i0 + V(.7f, 0, -2.6f), V(1.1f, r * .72f, 1.4f), 0, 0); if (hit > 0) c.Ball(White, i0 + V(1, 0, -4), 1.6f, 0); for (int k = 0; k < 7; k++) { float a = 60 + k * 40; c.Limb(Horn, V(1, y) + Way(a) * 11, V(1, y) + Way(a - 14) * 14.4f, 1, .25f, .6f); }
    }

    // the stones that walk: each of its own stone
    static Biped Stone(uint c, F feel, P glow, uint dark, float k = 1, Action<Clay, Pose, Vector3, Vector3> more = null) => new Biped { leg = 14 * k, trunk = 17 * k, wide = 8 * k, limb = 2.9f * k, lean = 2.4f, neck = 1.5f, arm = 9.5f * k, skull = 3.6f * k, step = 6 * k, pads = 4.4f * k, head = Head.Sunk, holds = Holds.Fists, body = new P(dark, F.Stone, .7f), plate = new P(c, feel, .7f), skin = new P(c, feel), dark = new P(dark, F.Stone), glow = glow, armour = 1, more = more };
    static void Heart(Clay c, P glow, Vector3 chest, float k = 1) { c.Ball(glow, chest + V(5.4f * k, 0, -4.6f * k), V(1.8f, 2.6f, 1.8f) * k, 0, 0); foreach (var (x, y) in new[] { (1f, 3f), (3f, -5f), (-2f, 7f), (-5f, -9f) }) c.Block(glow, chest + V(x, y, -8.1f) * k, V(.42f, 1.8f, .6f) * k, x * 30, .2f); }
    static void Shards(Clay c, P m, P glow, Vector3 chest, int n, float longs) { for (int i = 0; i < n; i++) { float a = 62 + i * (110f / n); var at = chest + V(-2.4f, 3) + Way(a) * 4; c.Limb(i % 3 == 1 ? glow : m, at + V(0, 0, (i % 3 - 1) * 3), at + Way(a + 6) * (longs + i % 2 * 3) + V(0, 0, (i % 3 - 1) * 5), 1.9f, .3f, 0); } }

    static Biped Trooper(Holds holds, uint cloth, P glow, int armour = 1) => new Biped { holds = holds, body = new P(cloth, F.Cloth), plate = new P(0x666d72, F.Metal), glow = glow, armour = armour, pads = armour > 1 ? 2.7f : 2, pack = true };
    static Biped Host(uint cloth, Head head = Head.Skull) => new Biped { holds = Holds.Claws, head = head, body = new P(cloth, F.Cloth), skin = Pale, plate = Iron, dark = Gore, armour = 0, lean = 2.4f, drag = .55f, step = 4, arm = 6.8f, neck = 2.4f, glow = Glow(0xffd8a0), more = (c, p, hips, chest) => c.Ball(Raw, chest + V(1.6f, -2.4f, -3), V(1.7f, 2.4f, 1.6f), 20, .6f).Ball(Gore, hips + V(1.4f, -3, -2.6f), V(1.2f, 1.8f, 1.2f), -10, .5f).Limb(Bone, chest + V(2.2f, -1.6f, -4), chest + V(.6f, -2.2f, -4.4f), .4f, .3f, 0).Limb(Bone, chest + V(2.2f, -3.2f, -4), chest + V(.6f, -3.8f, -4.4f), .4f, .3f, 0) };

    // ---- all of them
    public static readonly (string id, bool aims, Action<Clay, Pose> model)[] All =
    {
        // the seven of the first game
        ("acaro", false, (c, p) => Mite(c, p, new P(0x8c2f26, F.Slime), Gore, Glow(0xff5a5a), Glow(0xff5a5a))),
        ("deriva", true, (c, p) => Bell(c, p, new P(0x5b3d73, F.Slime), new P(0x2b2036, F.Flesh), Glow(0xb47dff), 1.1f, 6, 12, true)),
        ("carronero", true, (c, p) => Two(c, p, new Biped { holds = Holds.Rifle, head = Head.Hood, body = new P(0x6b5a34, F.Cloth), plate = Rusty, dark = Leather, glow = Glow(0xff8a3c), armour = 0, coat = true, pack = true, lean = 1.8f })),
        ("petardo", false, (c, p) => { Drone(c, p, new P(0x8f3a22, F.Rust), Black, Amber, 1); }),
        ("soldador", true, (c, p) => Two(c, p, new Biped { holds = Holds.Torch, head = Head.Slit, leg = 11, trunk = 12, wide = 5.4f, limb = 1.9f, skull = 3.3f, body = new P(0x39393c, F.Metal), plate = new P(0xa86a24, F.Rust), glow = Glow(0xffc25a), armour = 1, tanks = 2, pads = 3 }) ),
        ("escupidor", true, (c, p) => Spitter(c, p, new P(0x4f6330, F.Flesh), new P(0x26301c, F.Flesh), Green, Green)),
        ("golem", false, (c, p) => { c.end = Clay.End.Breaks; Two(c, p, Stone(0x5c4a44, F.Stone, Glow(0xff7a24), 0x2e2523, 1, (k, q, hips, chest) => Heart(k, Glow(0xff7a24), chest))); }),
        // the first level
        ("infectado", false, (c, p) => Two(c, p, Host(0x4e5a5e))),
        ("larva", false, (c, p) => Worm(c, p, new P(0x9a8468, F.Slime), null, null, 6, 2, false)),
        ("recluta", true, (c, p) => { var s = Trooper(Holds.Pistol, 0x47505a, Glow(0xffb84a)); s.pack = false; s.armour = 0; s.pads = 0; Two(c, p, s); }),
        ("vigia", true, (c, p) => Drone(c, p, new P(0x6c757c, F.Metal), Black, Red, 0)),
        ("sabueso", false, (c, p) => Hound(c, p, Raw, new P(0x8a3a34, F.Flesh), Glow(0xffe27a), .92f, false)),
        // the second
        ("soldado", true, (c, p) => Two(c, p, Trooper(Holds.Rifle, 0x343d48, Cyan))),
        ("acechador", false, (c, p) => Stalker(c, p, new P(0x3a3440, F.Slime), new P(0x241f28, F.Slime), Red)),
        ("medusa", false, (c, p) => Bell(c, p, new P(0x2f6474, F.Slime), new P(0x1b3a48, F.Slime), Cyan, 1, 7, 16, false)),
        ("torreta", true, (c, p) => Turret(c, p, new P(0x5f6652, F.Rust), Red, false)),
        ("hinchado", false, (c, p) => { var s = Host(0x3a3638); s.belly = 6.6f; s.wide = 5; s.skin = new P(0x877468, F.Slime, .7f); s.glow = Green; s.lean = 1; s.more = (k, q, hips, chest) => { foreach (var (x, y, r) in new[] { (3f, -2f, 1.2f), (6f, -4.5f, 1f), (1f, -6.4f, .8f), (5.4f, 0f, .7f) }) k.Ball(Gore, chest + V(x, y, -4.8f), r * 1.5f, .8f).Ball(Glow(0xb8c83a), chest + V(x, y, -6), r * .75f, 0); }; s.leg = 10; s.step = 3; Two(c, p, s); }),
        // the third
        ("demoledor", true, (c, p) => { var s = Trooper(Holds.Launcher, 0x3a3430, Glow(0xff8a2a), 2); s.wide = 5.6f; s.limb = 1.9f; s.trunk = 12; s.leg = 12.5f; s.pads = 3.3f; s.head = Head.Slit; Two(c, p, s); }),
        ("segador", false, (c, p) => Two(c, p, new Biped { holds = Holds.Blades, head = Head.Open, leg = 15, trunk = 11, wide = 3.7f, limb = 1.3f, lean = 3.6f, arm = 8, neck = 3.4f, step = 7, body = new P(0x7c4038, F.Flesh), skin = new P(0x8d5146, F.Flesh), dark = Gore, plate = Horn, glow = Glow(0xffd24a), armour = 0, spikes = true })),
        ("ciempies", false, (c, p) => Worm(c, p, Gore, new P(0x5a3a30, F.Slime), Glow(0xff6a3a), 11, 3.4f, true)),
        ("minero", false, (c, p) => { c.end = Clay.End.Breaks; Two(c, p, new Biped { holds = Holds.Drill, head = Head.Slit, leg = 13, trunk = 16, wide = 7.4f, limb = 2.5f, arm = 8.6f, skull = 3.4f, neck = 1, step = 5.5f, pads = 4, tanks = 2, body = Black, plate = new P(0xa8822c, F.Rust, .7f), dark = Black, glow = Glow(0xffe9a8), armour = 1 }); }),
        ("coro", false, Choir),
        // the fourth
        ("verdugo", true, (c, p) => { var s = Trooper(Holds.Heavy, 0x1f2126, Red, 2); s.leg = 15; s.trunk = 15; s.wide = 7; s.limb = 2.4f; s.arm = 8; s.skull = 3.3f; s.pads = 4.6f; s.plate = new P(0x3b3e46, F.Metal, .8f); s.tanks = 1; s.step = 6; Two(c, p, s); }),
        ("madre", false, Mother),
        ("espera", false, (c, p) => { var s = new Biped { holds = Holds.Claws, head = Head.Long, leg = 26, trunk = 17, wide = 3.6f, limb = 1.15f, lean = 3, arm = 15, skull = 3.2f, neck = 5, step = 8, body = new P(0x23202a, F.Flesh), skin = new P(0x6f6a72, F.Flesh), dark = Black, glow = White, armour = 0 }; Two(c, p, s); }),
        ("tanque", true, Tank),
        ("ojo", true, Eye),
        // others of the same kinds
        ("golem_cristal", false, (c, p) => { c.end = Clay.End.Breaks; P m = new P(0x6a5fa8, F.Crystal), g = Glow(0xc4a8ff); Two(c, p, Stone(0x6a5fa8, F.Crystal, g, 0x2a2838, 1, (k, q, hips, chest) => { Shards(k, m, g, chest, 7, 8); Heart(k, g, chest); })); }),
        ("golem_hielo", false, (c, p) => { c.end = Clay.End.Breaks; P m = new P(0x8fc4d8, F.Crystal), g = Ice; Two(c, p, Stone(0x7fb0c4, F.Crystal, g, 0x35505e, .92f, (k, q, hips, chest) => Shards(k, m, g, chest, 5, 6))); }),
        ("golem_magma", false, (c, p) => { c.end = Clay.End.Breaks; P g = Glow(0xffb02e); Two(c, p, Stone(0x3a2622, F.Stone, g, 0x1c1210, 1.16f, (k, q, hips, chest) => { Heart(k, g, chest, 1.2f); foreach (var (x, y) in new[] { (-4f, 7f), (2f, 8f), (-7f, 1f), (0f, -8f) }) k.Ball(g, chest + V(x, y, -6), V(1.6f, .8f, 1.4f), x * 9, .2f); })); }),
        ("golem_uranio", false, (c, p) => { c.end = Clay.End.Breaks; P m = new P(0x5c7a3a, F.Crystal), g = Green; Two(c, p, Stone(0x4e5a3a, F.Stone, g, 0x23291c, 1.06f, (k, q, hips, chest) => { Shards(k, m, g, chest, 6, 6); Heart(k, g, chest); })); }),
        ("soldado_escopeta", true, (c, p) => { var s = Trooper(Holds.Shotgun, 0x4a3a34, Glow(0xff6a3a), 2); s.head = Head.Mask; Two(c, p, s); }),
        ("soldado_llamas", true, (c, p) => { var s = Trooper(Holds.Flamer, 0x5a4326, Amber); s.pack = false; s.tanks = 2; s.head = Head.Mask; s.plate = new P(0x6a4e36, F.Rust); Two(c, p, s); }),
        ("soldado_franco", true, (c, p) => { var s = Trooper(Holds.Long, 0x3c4238, Red, 0); s.coat = true; s.head = Head.Hood; s.dark = Black; Two(c, p, s); }),
        ("soldado_quimico", true, (c, p) => { var s = Trooper(Holds.Sprayer, 0x6a6a3a, Green); s.pack = false; s.tanks = 1; s.head = Head.Mask; s.plate = new P(0x77784a, F.Plain); Two(c, p, s); }),
        ("dron_fuego", true, (c, p) => Drone(c, p, new P(0x5a3a2a, F.Rust), Black, Amber, 4)),
        ("dron_hielo", true, (c, p) => Drone(c, p, new P(0x6a8894, F.Metal), Black, Ice, 5)),
        ("dron_asedio", true, (c, p) => Drone(c, p, new P(0x4a5044, F.Metal), Black, Red, 3)),
        ("acaro_acido", false, (c, p) => Mite(c, p, new P(0x5b6a2c, F.Slime), new P(0x2a321a, F.Flesh), Green, Green)),
        ("acaro_chispa", false, (c, p) => Mite(c, p, new P(0x3a5470, F.Metal), Black, Cyan, Cyan)),
        ("escupidor_brasa", true, (c, p) => Spitter(c, p, new P(0x5c3428, F.Stone), new P(0x241614, F.Flesh), Amber, Glow(0xff6a1e))),
        ("infectado_blindado", false, (c, p) => { var s = Host(0x343d48, Head.Visor); s.armour = 2; s.pads = 2.6f; s.plate = new P(0x59605e, F.Rust); s.glow = Red; s.dark = Black; s.drag = .3f; Two(c, p, s); }),
        ("infectado_ardiente", false, (c, p) => { var s = Host(0x2a2220); s.skin = new P(0x4a2c24, F.Stone); s.glow = Amber; s.drag = .2f; s.step = 5.5f; s.more = (k, q, hips, chest) => { foreach (var (x, y) in new[] { (1f, 1f), (-1.6f, -3f), (2f, -5f) }) k.Ball(Glow(0xff7a24), chest + V(x, y, -4), V(.7f, 1.2f, .6f), x * 20, 0); }; Two(c, p, s); }),
        ("sabueso_alfa", false, (c, p) => Hound(c, p, new P(0x3c2a2c, F.Slime), new P(0x5c2b2c, F.Flesh), Red, 1.35f, true)),
        ("acechador_velo", false, (c, p) => Stalker(c, p, new P(0x9aa2a4, F.Crystal), new P(0x6f7a80, F.Crystal), Ice)),
        ("torreta_laser", true, (c, p) => Turret(c, p, new P(0x4b5560, F.Metal), Cyan, true)),
        ("saqueador", false, (c, p) => Two(c, p, new Biped { holds = Holds.Claws, head = Head.Mask, body = new P(0x5c3a2a, F.Cloth), plate = Rusty, dark = Leather, glow = Amber, skin = Leather, armour = 0, pads = 2.2f, lean = 2, pack = true, more = (k, q, hips, chest) => { for (int i = 0; i < 4; i++) k.Limb(Glow(0xc43c26), chest + V(3.6f, 2 - i * 1.6f, -2.6f), chest + V(3.6f, 2 - i * 1.6f, .4f), .62f, .62f, 0); } })),
    };

    static IEnumerable<(int column, int row, Pose p)> Frames(bool aims)
    {
        for (int r = 0; r < (aims ? 5 : 1); r++)
        {
            float a = aims ? 60 - r * 30 : 0; int x = 0; for (int i = 0; i < Rests; i++) yield return (x++, r, new Pose { act = Act.Rest, t = i / (float)Rests, aim = a }); for (int i = 0; i < Moves; i++) yield return (x++, r, new Pose { act = Act.Move, t = i / (float)Moves, aim = a }); for (int i = 0; i < Strikes; i++) yield return (x++, r, new Pose { act = Act.Strike, t = (i + .5f) / Strikes, aim = a });
        }
        for (int i = 0; i < Dies; i++) yield return (i, aims ? 5 : 1, new Pose { act = Act.Die, t = (i + 1f) / Dies });
    }

    // each into its sheet, and what their sizes are into actors.txt: id, width and height of a picture, and where the middle of its feet is in it
    public static void Make(string folder, string only)
    {
        Directory.CreateDirectory(folder); var names = only?.Split(','); string list = Path.Combine(folder, "actors.txt"); var sizes = new SortedDictionary<string, string>(StringComparer.Ordinal); if (File.Exists(list)) foreach (var l in File.ReadAllLines(list)) if (l.Contains(' ')) sizes[l.Substring(0, l.IndexOf(' '))] = l; var clock = System.Diagnostics.Stopwatch.StartNew();
        foreach (var (id, aims, model) in All)
        {
            if (names != null && Array.IndexOf(names, id) < 0) continue; const int W = 136, H = 104, X = 66, Y = 13; var all = new List<(int column, int row, Color32[] p)>(); int x0 = W, x1 = 0, y0 = H, y1 = 0;
            foreach (var (column, row, pose) in Frames(aims))
            {
                var clay = new Clay(); if (pose.act == Act.Die) { model(new Clay(), pose); clay.gone = pose.t; } model(clay, pose); var p = clay.Draw(W, H, X, Y); all.Add((column, row, p));
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) if (p[y * W + x].a > 0) { x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y); }
            }
            int w = x1 - x0 + 1, h = y1 - y0 + 1, rows = aims ? 6 : 2; var sheet = new Texture2D(w * Across, h * rows); var px = new Color32[w * Across * h * rows]; foreach (var (column, row, p) in all) for (int y = 0; y < h; y++) Array.Copy(p, (y + y0) * W + x0, px, ((rows - 1 - row) * h + y) * w * Across + column * w, w);
            sheet.SetPixels32(px); File.WriteAllBytes(Path.Combine(folder, id + ".png"), sheet.EncodeToPNG()); sizes[id] = id + " " + w + " " + h + " " + (X - x0) + " " + (Y - y0);
        }
        File.WriteAllLines(list, sizes.Values); Program.Log("creatures in " + clock.ElapsedMilliseconds + " ms");
    }

    // to look at them: each at rest, moving, striking and dead, `zoom` times its size, over a dark ground
    public static void Show(string folder, string to, string only, int zoom)
    {
        var names = only?.Split(','); var of = new List<(string, int, int, int, int, Texture2D)>(); foreach (var l in File.ReadAllLines(Path.Combine(folder, "actors.txt"))) { var s = l.Split(' '); if (names == null || Array.IndexOf(names, s[0]) >= 0) of.Add((s[0], int.Parse(s[1]), int.Parse(s[2]), int.Parse(s[3]), int.Parse(s[4]), Texture2D.Load(Path.Combine(folder, s[0] + ".png")))); }
        if (names != null) of.Sort((a, b) => Array.IndexOf(names, a.Item1) - Array.IndexOf(names, b.Item1)); const int Most = 1800; int px = 0, py = 0, tall = 0; var put = new List<(int x, int y, int i, int frame, int row)>(); for (int i = 0; i < of.Count; i++) { var (id, w, h, _, _, t) = of[i]; int rows = t.height / h; int need = w * 4 * zoom + 24; if (px + need > Most) { px = 0; py += tall + 14; tall = 0; } foreach (var (f, r) in new[] { (0, rows / 2 - (rows > 2 ? 1 : 1)), (6, rows > 2 ? 2 : 0), (14, rows > 2 ? 1 : 0), (7, rows - 1) }) { put.Add((px, py, i, f, r)); px += w * zoom; } px += 24; tall = Math.Max(tall, h * zoom); }
        int H = py + tall; var o = new Texture2D(Most, H); for (int k = 0; k < Most * H; k++) o.SetPixel(k % Most, k / Most, new Color(.2f, .2f, .23f)); foreach (var (x, y, i, f, r) in put) { var (_, w, h, _, _, t) = of[i]; for (int v = 0; v < h * zoom; v++) for (int u = 0; u < w * zoom; u++) { var c = t.GetPixel(f * w + u / zoom, t.height - (r + 1) * h + v / zoom); if (c.a > 0) o.SetPixel(x + u, H - 1 - y - (h * zoom - 1 - v), new Color(c.r, c.g, c.b, 1)); } } File.WriteAllBytes(to, o.EncodeToPNG());
    }
}
