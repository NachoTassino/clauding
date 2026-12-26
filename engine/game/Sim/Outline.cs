using System;
using System.Collections.Generic;

namespace Core
{
    // What a drawing collides with, for Box2D, that knows of nothing but convex pieces of up to eight corners. Rows that follow one another are taken together for as long
    // as a straight line goes along each of their two sides, no further than `Off` from the pixels; and pieces one on another whose corners all point outwards are one.
    // So a slope is a slope and not a stair, and a ball with a bite out of it is a few pieces and not a hundred. What stands on straight sides, as a crate, stays exact
    public static class Outline
    {
        public const float Off = .7f;                        // cells
        const int Looks = 10;                                // rows it goes on for past one that did not fit: a line may take in more than its beginning

        // the corners of each piece, in pixels of the drawing from its bottom left, going round to the left
        public static List<(float x, float y)[]> Pieces(Shape s)
        {
            var exact = Shape.Cover(s.Has, 0, 0, s.W - 1, s.H - 1); var few = new List<(float x, float y)[]>(); foreach (var (from, left, right) in Columns(s)) Along(from, left, right, few);
            if (few.Count < exact.Count) return few; few.Clear(); foreach (var r in exact) few.Add(new[] { ((float)r.x, (float)r.y), (r.x + r.w, r.y), (r.x + r.w, r.y + r.h), (r.x, r.y + r.h) }); return few;
        }

        // stretches of a row that lie one on another, each on one alone and under one alone: where they part or meet, others begin
        static List<(int from, List<int> left, List<int> right)> Columns(Shape s)
        {
            var all = new List<(int, List<int>, List<int>)>(); var under = new List<(int a, int b, int column)>(); var now = new List<(int a, int b)>();
            for (int y = 0; y < s.H; y++)
            {
                now.Clear(); for (int x = 0; x < s.W; x++) if (s.full[y * s.W + x]) { int a = x; while (x + 1 < s.W && s.full[y * s.W + x + 1]) x++; now.Add((a, x + 1)); }
                var next = new List<(int a, int b, int column)>();
                foreach (var (a, b) in now)
                {
                    int below = 0, on = -1; for (int k = 0; k < under.Count; k++) if (under[k].a < b && under[k].b > a) { below++; on = k; }
                    int beside = 0; if (below == 1) foreach (var (c, d) in now) if (c < under[on].b && d > under[on].a) beside++;
                    int column; if (below == 1 && beside == 1) column = under[on].column; else { column = all.Count; all.Add((y, new List<int>(), new List<int>())); }
                    all[column].Item2.Add(a); all[column].Item3.Add(b); next.Add((a, b, column));
                }
                under = next;
            }
            return all;
        }

        static void Along(int from, List<int> left, List<int> right, List<(float x, float y)[]> into)
        {
            int n = left.Count; float l = left[0], r = right[0]; var L = new List<(float x, float y)>(); var R = new List<(float x, float y)>(); bool goesOn = false;
            for (int s = 0; s < n;)
            {
                int end = s; float l1 = left[s], r1 = right[s]; for (int e = s, missed = 0; e < n && missed < Looks; e++) if (Ends(left, s, e, l, out float a) && Ends(right, s, e, r, out float b)) { (end, l1, r1) = (e, a, b); missed = 0; } else missed++;
                // on the one below when there is no step between them, and no corner of the two would point inwards
                int high = end + 1 - s; float kl = (l1 - l) / high, kr = (r1 - r) / high;
                if (!goesOn || L.Count > 3 || Slope(L) > kl + .001f || Slope(R) < kr - .001f) { Close(L, R, into); L.Add((l, from + s)); R.Add((r, from + s)); }
                L.Add((l1, from + end + 1)); R.Add((r1, from + end + 1)); s = end + 1; if (s == n) break;
                float l2 = Smooth(left, s) ? (left[s - 1] + left[s]) * .5f : left[s], r2 = Smooth(right, s) ? (right[s - 1] + right[s]) * .5f : right[s]; goesOn = l2 == l1 && r2 == r1; (l, r) = (goesOn ? l1 : l1 == l2 ? l1 : left[s], goesOn ? r1 : r1 == r2 ? r1 : right[s]);
            }
            Close(L, R, into);
        }
        static float Slope(List<(float x, float y)> l) => (l[^1].x - l[^2].x) / (l[^1].y - l[^2].y);
        static void Close(List<(float x, float y)> L, List<(float x, float y)> R, List<(float x, float y)[]> into) { if (L.Count > 1) { var all = new List<(float x, float y)>(R); for (int k = L.Count - 1; k >= 0; k--) all.Add(L[k]); into.Add(all.ToArray()); } L.Clear(); R.Clear(); }

        // whether a line from `begins`, at the foot of row s, goes along that side up to the head of row e; and where it ends: half way to the next row, on a slope, or where this one does
        static bool Ends(List<int> side, int s, int e, float begins, out float at)
        {
            if (e + 1 < side.Count && Smooth(side, e + 1)) { at = (side[e] + side[e + 1]) * .5f; if (Fits(side, s, e, begins, at)) return true; }
            at = side[e]; return Fits(side, s, e, begins, at);
        }
        static bool Fits(List<int> side, int s, int e, float a, float b)
        {
            float k = (b - a) / (e + 1 - s), most = Off * MathF.Sqrt(1 + k * k); for (int i = s; i <= e; i++) if (MathF.Abs(a + k * (i + .5f - s) - side[i]) > most) return false; return true;
        }
        // from row i - 1 to row i that side goes on along a slope or a curve; or it is a step, as that of a stair
        static bool Smooth(List<int> side, int i)
        {
            int step = side[i] - side[i - 1]; if (Math.Abs(step) < 3) return true; bool Like(int j) => j > 0 && j < side.Count && (side[j] - side[j - 1]) * step > 0 && Math.Abs(side[j] - side[j - 1]) * 4 >= Math.Abs(step); return Like(i - 1) || Like(i + 1);
        }
    }
}
