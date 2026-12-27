using System;

namespace Core
{
    // What a blow does: by the mass of what strikes and how fast it comes (the masses and metres a second of Box2D: a wooden crate of 32 x 32 is 25.6)
    public static class Blows
    {
        public const int Most = 60;                      // no single blow takes more: it is neared little by little, so a heavier or faster one is always worse
        const float Soft = 4;                            // m/s: a contact slower than this hurts nobody

        public static int Harm(float mass, float speed)
        {
            if (speed <= Soft || mass <= 0) return 0;
            float raw = .11f * (float)Math.Pow(mass, .6) * (speed - Soft);
            return raw < 1 ? 0 : (int)Math.Ceiling(Most * (1 - Math.Exp(-raw / Most)));      // (less than a point is a splinter)
        }

        // points a second under what lies on him: 1.5 for a wooden crate of 32 x 32, 4 for a ball of rock of radius 33. The blow is what costs, and not the two seconds of crawling out
        public static float Press(float mass) => mass < 5 ? 0 : Math.Min(5, .45f * (float)Math.Pow(mass, .38));

        // how much higher than at first all may fall before it is harmed, him and things alike; and the same as speed, which goes as the root of the height
        const float Higher = 1.3f; public static readonly float Falls = (float)Math.Sqrt(Higher);
        // a fall of his, by the speed he comes down at in cells a step: 4.4 is some 100 cells, and he falls no faster than 8
        public static int Fall(float fast) { float least = 4.4f * Falls; return fast <= least ? 0 : (int)Math.Ceiling(Math.Min(1, (fast - least) / (8 - least)) * 35); }
    }

    // One blow counts once, though the contact be told of again and again, and a shower of splinters or a pile is not the sum of all:
    // for half a second after a blow another only takes what it has over the first, which fades meanwhile
    public sealed class Sore
    {
        const int Fades = 30;                            // steps
        int worst, since;
        public int Take(int harm, int now)
        {
            int past = now - since, left = past < 0 || past >= Fades ? 0 : (worst * (Fades - past) + Fades - 1) / Fades;
            if (harm <= left) return 0;
            worst = harm; since = now; return harm - left;
        }
    }

    public sealed partial class Cells { public int Now => steps; }

    public sealed partial class Player
    {
        readonly Sore sore = new Sore();

        // struck by an object: `harm` as Blows.Harm says. It may be told at every step of the contact
        public void Strike(int harm) { if (harm <= 0 || Dead || (harm = sore.Take(harm, grid.Now)) == 0) return; Pain = 1; Cause = "un golpe"; Lose(harm); }

        // he comes down on something solid, `fast` in cells a step
        void Land(float fast) { int was = Took; Strike(Blows.Fall(fast)); if (Took > was) Cause = "una caída"; }
    }
}
