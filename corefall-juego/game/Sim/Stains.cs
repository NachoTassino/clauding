using System;
using System.IO;

namespace Core
{
    // What someone is stained with, as in Noita: how much of him each liquid covers, all of it no more than the whole of him. Past a little of it, its effect is on him, all of it. What touches him covers what he had, so that water
    // washes him; it is shaken off as he moves, and fire dries it. The same for him and for every creature. A new one is a row of All and the materials it comes of
    public sealed class Stain
    {
        public string name, about; public uint hue; public float from = .01f, shakes = 1, dries; public bool wets;      // from: how much of it has an effect; shakes: how readily it goes as he moves, against water; dries: what of it goes in a step by itself; wets: no fire takes in it
        public int at; Stain(int at, string name, uint hue, string about) { this.at = at; this.name = name; this.hue = hue; this.about = about; }
        public static readonly Stain Wet = new Stain(0, "Mojado", 0x4a90d8, "No te prendés fuego. La electricidad te hace más daño") { wets = true }, Blood = new Stain(1, "Ensangrentado", 0xa01818, "No te prendés fuego. A veces un disparo tuyo pega cinco veces más") { wets = true },
            Oil = new Stain(2, "Aceitado", 0x4a3a20, "Resbalás, y ardés el triple de tiempo") { from = .2f }, Toxic = new Stain(3, "Intoxicado", 0x7ec820, "Perdés vida de a poco, nunca la última") { from = .15f, wets = true },
            Cold = new Stain(4, "Helado", 0xa8e4ff, "Vas más lento. Si además estás mojado, te congelás") { shakes = 3, dries = .0009f }, Mud = new Stain(5, "Embarrado", 0x8c8a80, "Vas más lento. No te prendés fuego") { wets = true }, Dizzy = new Stain(6, "Mareado", 0xc070d8, "Izquierda y derecha están al revés") { from = .12f, shakes = 2, dries = .0022f },
            Marked = new Stain(7, "Marcado", 0x4a3c78, "Los del abismo te ven desde más lejos") { from = .1f, shakes = .4f }, Hidden = new Stain(8, "Velado", 0x5cb8a8, "Te ven desde la mitad de distancia") { from = .25f, shakes = .8f }, Kin = new Stain(9, "Uno de ellos", 0xe050a8, "Los del nido no te atacan, si no los atacás") { from = .15f, dries = .0004f }, Venom = new Stain(10, "Envenenado", 0x86e02a, "Perdés vida hasta que se te vaya") { from = .05f, shakes = .3f };
        public static readonly Stain[] All = { Wet, Blood, Oil, Toxic, Cold, Mud, Dizzy, Marked, Hidden, Kin, Venom };
        // of which each material is, from 1; 0: of none
        public static readonly byte[] Of = Make(); static byte[] Make() { var of = new byte[256]; void Are(Stain s, params Mat[] all) { foreach (var m in all) of[(int)m] = (byte)(s.at + 1); } Are(Wet, Mat.Water, Mat.Brine, Mat.Holy); Are(Blood, Mat.Blood, Mat.OldBlood); Are(Oil, Mat.Oil, Mat.Tallow, Mat.Votive); Are(Toxic, Mat.Acid, Mat.Molecular, Mat.Mercury); Are(Cold, Mat.Freezing); Are(Mud, Mat.Cement); Are(Dizzy, Mat.FungusGas, Mat.Pollen, Mat.Bile); Are(Marked, Mat.Ichor); Are(Hidden, Mat.Veil); Are(Kin, Mat.Pheromone); Are(Venom, Mat.Venom); return of; }
    }

    // (pollen is thin, and each grain of it is worth many)
    public sealed class Stains
    {
        public readonly float[] much = new float[Stain.All.Length]; public readonly int[] near = new int[Stain.All.Length];      // the share of him under each; and the cells of each that touch him in this step
        public int thick, brood, holy, lymph, moult, bathed, moults, sticks; float slowed;      // the cells of what is thick, of holy water, of lymph and of moulting serum that touch him in this step; of the last step, for whoever asks: bathed, moults, sticks; and how much of him is in the first
        public void Near(byte m) { if (m >= (byte)Mat.Holy) switch ((Mat)m) { case Mat.Brood: brood++; thick++; break; case Mat.SlowAmber: thick++; break; case Mat.Holy: holy++; break; case Mat.Moult: moult++; break; } else if (m == (byte)Mat.Lymph) lymph++; byte s = Stain.Of[m]; if (s > 0) near[s - 1] += m == (byte)Mat.Pollen ? 10 : 1; }
        public int burning, stuck, frozen, spared, since, hot, live;      // steps he goes on burning; that he cannot move for, and of those, in ice; until he can be stunned again; in this step, the cells of fire and of electricity that touch him
        public const int Burns = 200, Oily = 600, Stun = 40, Ice = 120;
        public bool Has(Stain s) => much[s.at] >= s.from; public bool Any { get { foreach (float m in much) if (m > 0) return true; return burning > 0 || stuck > 0; } }
        public bool Wets { get { foreach (var s in Stain.All) if (s.wets && Has(s)) return true; return false; } }
        public void Clear() { Array.Clear(much); burning = stuck = frozen = 0; slowed = 0; }
        // more of one: what does not fit covers the others, each in proportion
        public void Add(Stain s, float more) { much[s.at] = Math.Min(1, much[s.at] + more); float others = 0; foreach (float m in much) others += m; others -= much[s.at]; float left = 1 - much[s.at]; if (others > left) for (int k = 0; k < much.Length; k++) if (k != s.at) much[k] *= left / others; }
        void Less(float by) { for (int k = 0; k < much.Length; k++) if ((much[k] -= by) < .002f) much[k] = 0; }

        // a step, once `near`, `hot` and `live` say what touches him, out of `all` cells. How wet he is, 0 to 1; and what does nothing to him
        public void Step(int all, float speed, float deep, bool noFire, bool noShock, bool noCold, bool noToxic)
        {
            // (no more of him than what is in it: his feet, little; all of him, all)
            all = Math.Max(1, all); for (int k = 0; k < near.Length; k++) if (near[k] > 0) { var s = Stain.All[k]; float share = Math.Min(1, near[k] / (float)all), room = share - much[k]; if (room > 0 && !(s == Stain.Cold && noCold || (s == Stain.Toxic || s == Stain.Venom) && noToxic)) Add(s, Math.Min(room, share * .04f)); near[k] = 0; }
            slowed += (Math.Min(1, thick * 3f / all) - slowed) * .2f; if (slowed < .02f) slowed = 0; if (holy * 6 > all) for (int k = 0; k < much.Length; k++) if (k != Stain.Wet.at) much[k] = Math.Max(0, much[k] - .03f); (bathed, moults, sticks) = (lymph, moult, brood); thick = holy = lymph = moult = brood = 0;
            float moves = Math.Min(1, speed / 3); foreach (var s in Stain.All) if (much[s.at] > 0) { much[s.at] -= .00012f + s.dries + .0014f * s.shakes * moves; if (much[s.at] < .002f) much[s.at] = 0; }
            // fire: what wets him it dries first, and only then it takes
            if (hot > 0) { if (Wets) Less(.012f); else if (!noFire) burning = Math.Max(burning, Has(Stain.Oil) ? Oily : Burns); } if (burning > 0) { burning--; Less(.0033f); if (deep > .33f || Wets || noFire) burning = 0; }
            // electricity, and ice: for a moment he can do nothing; and then for another it does not take again
            if (spared > 0) spared--; if (stuck > 0) stuck--; if (frozen > 0) frozen--; if (stuck == 0 && spared == 0)
            {
                if (live > 0 && !noShock) { stuck = Stun; spared = Stun + (Has(Stain.Wet) ? 60 : 110); } else if (!noCold && much[Stain.Cold.at] > .06f && much[Stain.Wet.at] > .06f) { stuck = frozen = Ice; spared = Ice + 90; much[Stain.Cold.at] = much[Stain.Wet.at] = 0; }
            }
            hot = live = 0; since++;
        }
        public float Slows => 1 - (Has(Stain.Cold) ? .15f + .25f * much[Stain.Cold.at] : 0) - (Has(Stain.Mud) ? .15f + .25f * much[Stain.Mud.at] : 0) - .5f * slowed;
        public float Shocks => Has(Stain.Wet) ? 1.5f : 1;
        public bool Kills => since % 45 == 0 && Has(Stain.Venom);
        public bool Poisons => since % 90 == 0 && Has(Stain.Toxic);
        // the colour that is over a dot of him, `n` being one of its own from 0 to 1; false when it is as it was
        public bool Over(float n, out uint hue, out float thick)
        {
            if (frozen > 0) { hue = n < .5f ? 0xc8f0ffu : 0x8cc8ecu; thick = .72f; return true; } float at = 0; foreach (var s in Stain.All) if ((at += much[s.at]) > n) { hue = s.hue; thick = s == Stain.Wet ? .34f : .56f; return true; } hue = 0; thick = 0; return false;
        }
        public void Write(BinaryWriter w) { w.Write(much.Length); foreach (float m in much) w.Write(m); w.Write(burning); w.Write(stuck); w.Write(frozen); w.Write(spared); }
        public void Read(BinaryReader r) { for (int k = 0, n = r.ReadInt32(); k < n; k++) { float m = r.ReadSingle(); if (k < much.Length) much[k] = m >= 0 && m <= 1 ? m : 0; } burning = Math.Clamp(r.ReadInt32(), 0, Oily); stuck = Math.Clamp(r.ReadInt32(), 0, Ice); frozen = Math.Clamp(r.ReadInt32(), 0, Ice); spared = Math.Clamp(r.ReadInt32(), 0, 999); }
    }
}
