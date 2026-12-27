using System;
using System.Collections.Generic;
using Core;

// The ways through the room, for whoever acts in it: looked for on a coarse map of it, of 8 x 8 cells to a square, that is brought up to date as it is asked for
public class Nav
{
    public const int N = 8; const int Stale = 40, Most = 7000;
    readonly Cells g; readonly int w, h; readonly byte[] full; readonly int[] seen; int now = 1000;
    readonly float[] cost; readonly int[] from, mark, known; readonly byte[] air; int tour; readonly PriorityQueue<int, float> open = new PriorityQueue<int, float>();
    public Nav(Cells g) { this.g = g; w = g.W / N; h = g.H / N; int n = w * h; full = new byte[n]; seen = new int[n]; cost = new float[n]; from = new int[n]; mark = new int[n]; known = new int[n]; air = new byte[n]; }
    public Func<float, float, bool> barred; public Func<float, float, float> dread;      // where nobody goes; and where all would rather not, from 0 to 1
    public void Tick() { now++; spent = 0; }
    public int spent;                                 // squares gone through in this step, by all that have asked for a way: the rest wait when there are many
    // whether there is something to hold on to beside that cell, for what crawls
    public bool Clings(int x, int y) { x /= N; y /= N; for (int k = 0; k < 9; k++) if (k != 4 && Full(x + k % 3 - 1, y + k / 3 - 1) != 0) return true; return false; }
    public void Forget() => now += Stale;             // all of it is looked at again

    // how hard it is to dig: 1, what is soft (earth, and all that is loose), whoever digs does; 2, stone, only a drill; 3, nobody
    public static int Hard(Mat m) => m is Mat.Granite or Mat.Obsidian ? 2 : Material.All[(int)m].tough > 10 ? 3 : Material.All[(int)m].kind == Kind.Powder || Material.All[(int)m].tough < 10 ? 1 : 2;
    // 0: free; otherwise something stands there, and how hard it is
    int Full(int x, int y)
    {
        if (x < 0 || y < 0 || x >= w || y >= h) return 3; int i = y * w + x; if (now - seen[i] < Stale) return full[i]; seen[i] = now; if (barred != null) for (int u = 1; u < N; u += 3) for (int v = 1; v < N; v += 3) if (barred(x * N + u, y * N + v)) return full[i] = 3; int n = 0, hard = 0, never = 0;
        for (int v = 0; v < N; v += 2) for (int u = (v >> 1) & 1; u < N; u += 2) { byte m = g.mat[(y * N + v) * g.W + x * N + u]; if (m == 0 || m == (byte)Mat.Actor) continue; var k = Material.All[m].kind; if (k != Kind.Static && k != Kind.Powder) continue; n++; int how = Hard((Mat)m); if (how == 3) never++; else if (how == 2) hard++; }
        return full[i] = (byte)(n < 3 ? 0 : never > 2 ? 3 : hard > 2 ? 2 : 1);
    }

    // a way from one cell to another for a box so wide and tall, as cells to go through; the nearest it gets to it, if it does not get there
    // `climbs`: on foot, up whatever wall is beside it (Claws), or by jets, through the air (Jets); of what crawls, how many squares it leaps from one wall to another
    public const int Claws = 1, Jets = 2;
    public List<(int x, int y)> Way(Gait gait, int wide, int tall, float leap, int digs, int x0, int y0, int x1, int y1, int climbs = 0)
    {
        bool crawls = gait == Gait.Crawls; int nw = crawls ? 1 : Math.Max(1, wide / N), nh = crawls ? 1 : Math.Max(1, (tall - 2) / N),      // (what crawls is no wider than its middle)
            up = (int)(leap / N), side = (nw - 1) / 2; tour++; open.Clear();
        bool Fits(int x, int y)      // (asked for from every side: worked out once in each search)
        {
            if (x < 0 || y < 0 || x >= w || y >= h) return false; int i = y * w + x; if (known[i] >> 1 == tour) return (known[i] & 1) != 0; bool so = true; for (int v = 0; v < nh && so; v++) for (int u = 0; u < nw && so; u++) so = Full(x - side + u, y + v) <= digs; known[i] = tour * 2 + (so ? 1 : 0); return so;
        }
        bool Digs(int x, int y) { if (digs == 0) return false; for (int v = 0; v < nh; v++) for (int u = 0; u < nw; u++) if (Full(x - side + u, y + v) != 0) return true; return false; }
        bool Stands(int x, int y) { for (int u = 0; u < nw; u++) if (Full(x - side + u, y - 1) != 0) return true; return false; }
        bool Clings(int x, int y) { for (int u = -1; u <= nw; u++) if (Full(x - side + u, y - 1) != 0 || Full(x - side + u, y + nh) != 0) return true; for (int v = 0; v < nh; v++) if (Full(x - side - 1, y + v) != 0 || Full(x - side + nw, y + v) != 0) return true; return false; }
        bool Walled(int x, int y) { for (int v = 0; v < nh; v++) if (Full(x - side - 1, y + v) != 0 || Full(x - side + nw, y + v) != 0) return true; return false; }
        int sx = x0 / N, sy = y0 / N, gx = x1 / N, gy = y1 / N; if (crawls) { (sx, sy) = Beside(sx, sy, false); if (Full(gx, gy) == 0 || Full(gx, gy) > digs) (gx, gy) = Beside(gx, gy, true); }
        // the nearest that is free: against a wall the middle of it may be in a square that the wall fills in part. `holds`: and with something to hold on to, or it would look for a way to fall on him from the ceiling
        (int, int) Beside(int x, int y, bool holds) { for (int d = 0; d < (holds ? 6 : 4); d++) for (int v = -d; v <= d; v++) for (int u = -d; u <= d; u++) if (Math.Max(Math.Abs(u), Math.Abs(v)) == d && Full(x + u, y + v) == 0 && (!holds || Clings(x + u, y + v))) return (x + u, y + v); return (x, y); }
        // (beside a wall, or on a floor that fills part of it, the square it is in may be taken: from the nearest that is not, and to the nearest)
        bool Free(ref int x, ref int y) { for (int d = 0; d < 4; d++) for (int v = d; v >= -d; v--) for (int u = -d; u <= d; u++) if (Math.Max(Math.Abs(u), Math.Abs(v)) == d && Fits(x + u, y + v) && !Digs(x + u, y + v)) { x += u; y += v; return true; } return Fits(x, y); }
        if (!crawls && !Free(ref sx, ref sy) || !Fits(sx, sy)) return null; if (!crawls) Free(ref gx, ref gy);
        float Far(int x, int y) { int a = Math.Abs(x - gx), b = Math.Abs(y - gy); return Math.Max(a, b) + .4f * Math.Min(a, b); }
        int start = sy * w + sx, best = start; float least = Far(sx, sy); cost[start] = 0; from[start] = -1; mark[start] = tour; air[start] = 0; open.Enqueue(start, least);
        int looked = 0; for (; open.Count > 0 && looked < Most; looked++)
        {
            int i = open.Dequeue(), x = i % w, y = i / w; float so = cost[i], far = Far(x, y); if (far < least) (best, least) = (i, far); if (far < 1) break; bool stands = gait == Gait.Crawls ? Clings(x, y) : gait != Gait.Walks || Stands(x, y) || climbs == Jets || climbs == Claws && Walled(x, y); int rose = stands ? 0 : air[i];
            for (int k = 0; k < 8; k++)
            {
                int dx = k < 2 ? 1 - 2 * k : k < 4 ? 0 : k % 2 == 0 ? 1 : -1, dy = k < 2 ? 0 : k == 2 || k > 5 ? 1 : -1, X = x + dx, Y = y + dy, then = rose; if (X < 0 || Y < 0 || X >= w || Y >= h) continue;
                if (gait == Gait.Walks)
                {
                    // up a step as he walks; higher, only so far as he jumps, and then down
                    if (dy > 0) { if (dx != 0 && stands) then = Math.Max(1, up > 0 ? 1 : 0); else then = rose + 1; if (then > up && !(dx != 0 && stands)) continue; }
                    else if (dy < 0) then = up + 1; else if (!stands) { then = rose + 1; if (then > up + 1 && !Stands(X, Y)) continue; }
                }
                if (!Fits(X, Y) || dx != 0 && dy != 0 && !(Fits(x, Y) || Fits(X, y))) continue; bool open_ = crawls && !Clings(X, Y); if (crawls) { then = open_ ? rose + 1 : 0; if (open_ && dy >= 0 && then > climbs) continue; }
                int j = Y * w + X; float c = so + (dx != 0 && dy != 0 ? 1.4f : 1) + (Digs(X, Y) ? crawls ? 0 : 7 : crawls && digs > 0 ? 2 : 0) + (gait == Gait.Walks && dy > 0 ? .8f : 0) + (gait == Gait.Flies && Stands(X, Y) ? .5f : 0) + (open_ && dy >= 0 ? 1.2f : 0) + (climbs == Jets && !crawls && !Stands(X, Y) ? .7f : 0) + (dread != null ? 9 * dread(X * N, Y * N) : 0); if (mark[j] == tour && cost[j] <= c) continue; mark[j] = tour; cost[j] = c; from[j] = i; air[j] = (byte)Math.Min(250, then); open.Enqueue(j, c + Far(X, Y) * 1.15f);
            }
        }
        spent += looked; var way = new List<(int x, int y)>(); for (int i = best; i >= 0; i = from[i]) way.Add((i % w * N + N / 2, i / w * N)); way.Reverse(); return way;
    }
}
