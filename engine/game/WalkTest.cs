using System;
using System.Collections.Generic;
using Core;
using Engine;

// His own way about: over stairs, rough ground and round things, past corners, and on what moves
partial class SelfTest
{
    static float Across(Bodies.Body b) => b.physics.position.x * 10;
    void Walking()
    {
        app.bodies.Clear(); Cells g = null; Bodies bodies = null; Player he = null;
        void New(int w, int h, Func<int, float> high = null) { bodies?.Clear(); g = Box(w, h); bodies = new Bodies(g); if (high != null) for (int x = 1; x < w - 1; x++) Fill(g, Mat.Rock, x, 1, x, (int)high(x)); }
        void Go(int steps, int walk = 0, int jump = -1, Action each = null) { for (int i = 0; i < steps; i++) { he?.Step(walk, i == jump, false); bodies.Step(he); g.Step(); each?.Invoke(); } }
        void Disc(int cx, int cy, int r, Mat m) { var d = new Dictionary<(int x, int y), byte>(); for (int y = -r; y <= r; y++) for (int x = -r; x <= r; x++) if (x * x + y * y <= r * (r + 1)) d[(cx + x, cy + y)] = 0; bodies.Adopt(d, m); }
        int Noise(int k) { uint n = (uint)k * 2654435761u; n ^= n >> 15; n *= 2246822519u; n ^= n >> 13; return (int)(n & 0xffff); }

        // up rough ground of 42 degrees on the whole, and down stairs of 4 without leaving them
        New(700, 650, x => Mathf.Min(600, 5 + Mathf.Max(0, x - 60) * .9f + Noise(x) % 4)); he = new Player(g, 40, 9); Go(180, 1); float rough = he.X;
        New(700, 650, x => x < 60 ? 600 : Mathf.Max(0, 600 - (x - 60) / 14 * 4 - 4)); he = new Player(g, 40, 601); int loose = 0, drop = 0, last = 601; Go(88, 1, -1, () => { if (!he.Grounded) loose++; drop = Mathf.Max(drop, last - he.Cy); last = he.Cy; });
        Add("he walks up rough ground and down low stairs on his feet", rough > 450 && loose < 30 && drop <= 4 && he.X < 306, "up 42 degrees of rough ground to x " + rough.ToString("0") + " in 3 s; down stairs of 4, " + loose + " of 88 steps off the ground, at most " + drop + " down in one");

        // a corner over his head, a jump asked for just after the edge and just before the ground
        float Jumps(int over) { New(200, 200); Fill(g, Mat.Rock, 110 - over, 40, 150, 45); he = new Player(g, 100, 1); float top = 0; Go(40, 0, 2, () => top = Mathf.Max(top, he.Y)); return top; }
        float past = Jumps(3), held = Jumps(5);
        New(300, 200, x => x < 100 ? 60 : 5); he = new Player(g, 80, 61); int off = 0; while (he.Cy == 61 && off++ < 60 && he.X < 101) Go(1, 1); Go(2, 1); float late = 0; Go(25, 1, 0, () => late = Mathf.Max(late, he.Y));
        float Pressed(int before) { New(200, 200); he = new Player(g, 80, 40); int land = 0; while (he.Cy > 1) { Go(1); land++; } he = null; New(200, 200); he = new Player(g, 80, 40); Go(land, 0, land - before); float top = 0; Go(30, 0, -1, () => top = Mathf.Max(top, he.Y)); return top; }
        float early = Pressed(4), long_ago = Pressed(12);
        Add("a corner lets his head past, and a jump a little late or early still is one", past > 25 && held < 20 && late > 80 && early > 25 && long_ago < 2, "under a corner of 3 cells he gets to " + past.ToString("0") + ", of 5 to " + held.ToString("0") + "; past the edge he jumps to " + late.ToString("0") + " from 61; asked 4 steps before the ground " + early.ToString("0") + ", 12 before " + long_ago.ToString("0"));

        // round things: no footing on their side, and no step; and a crate goes evenly before him
        he = null; New(500, 200); Disc(150, 34, 33, Mat.Rock); Go(30); he = new Player(g, 169, 72); Go(150); bool slid = he.Cy == 1;
        he = null; New(500, 200); Disc(150, 34, 33, Mat.Rock); Go(30); he = new Player(g, 145, 72); Go(150); bool stands = he.Cy > 60;
        he = null; New(500, 200); Disc(150, 9, 8, Mat.Rock); Go(30); he = new Player(g, 60, 1); int most = 0; Go(120, 1, -1, () => most = Mathf.Max(most, he.Cy)); float ball = Across(bodies.list[0]);
        he = null; New(500, 200); var crate = bodies.Drop(new Vector2(150, 11), 20, 20); Go(30); he = new Player(g, 60, 1); Go(50, 1); int halts = 0, was = he.Cx; Go(60, 1, -1, () => { if (he.Cx == was) halts++; was = he.Cx; });
        Add("he slips off the side of a ball, pushes a small one and does not climb it, and a crate goes evenly before him", slid && stands && most == 1 && ball > 170 && halts < 5, (slid ? "off its side" : "HE STAYS ON ITS SIDE") + (stands ? ", on top he stands" : ", ON TOP HE FALLS TOO") + "; the small one goes to " + ball.ToString("0") + " and he is never above " + most + "; pushing a crate he halts in " + halts + " of 60 steps");

        // (needs Meet to call Ride)
        he = null; New(900, 200); Fill(g, Mat.Mercury, 1, 1, 898, 30); var raft = bodies.Drop(new Vector2(150, 40), 80, 16); Go(200); he = new Player(g, 145, 45); Go(20); float on = he.X - Across(raft); Go(90, 0, -1, () => raft.physics.linearVelocity = new Vector2(6, 0)); float slips = he.X - Across(raft) - on;
        Add("what he stands on carries him", Mathf.Abs(slips) < 3 && Across(raft) > 220, "on a raft at 6 m/s he slides " + slips.ToString("0.0") + " cells over it in a second and a half, while it goes to " + Across(raft).ToString("0"));

        // the same things done to him standing and lying: what he loses, and his air
        (int lost, float air) Suffer(bool lies, int way, int steps, Action<Cells> with) { he = null; New(300, 200); he = new Player(g, 150, 1) { Immortal = true }; Go(5); if (lies) he.Fell(way); for (int i = 0; i < steps; i++) { with(g); if (lies) he.Pressed = .01f; he.Step(0, false, false); } return (he.Took, he.Air); }
        void Lay(Cells c, Mat m, int x0, int x1, int y0, int y1) { for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) if (c.Get(x, y) == Mat.Air) c.Set(x, y, m); }
        var told = new List<string>(); bool alike = true;
        foreach (var (name, steps, with) in new (string, int, Action<Cells>)[] { ("a pool of acid 6 deep", 60, c => Lay(c, Mat.Acid, 100, 200, 1, 6)), ("a blast 40 to his left", 1, c => c.blasts.Add((110, 6, 80, 1))), ("one 30 to his right", 1, c => c.blasts.Add((190, 6, 80, 1))) })
        { int up = Suffer(false, 1, steps, with).lost, down = Suffer(true, 1, steps, with).lost; alike &= up > 0 && down > 0 && down < up * 2.2f && up < down * 2.2f; told.Add(name + " takes " + up + " standing, " + down + " lying"); }
        int above = Suffer(true, 1, 60, c => Lay(c, Mat.Acid, 140, 170, 21, 23)).lost;
        float Air(bool lies, int way, int x0, int x1, int deep) => Suffer(lies, way, 300, c => Lay(c, Mat.Water, x0, x1, 1, deep)).air;
        float stood = Air(false, 1, 100, 200, 7), lain = Air(true, 1, 100, 200, 7), film = Air(true, 1, 100, 200, 2), headIn = Air(true, 1, 158, 200, 7), feetIn = Air(true, -1, 158, 200, 7);
        Add("lying, he is hurt and breathes where he lies", alike && above == 0 && stood == 1 && lain < .9f && film == 1 && headIn < .9f && feetIn == 1, string.Join("; ", told) + "; acid 20 above him lying " + above + "; air left after 5 s in water of 7: standing " + stood.ToString("0.00") + ", lying " + lain.ToString("0.00") + ", in water of 2 " + film.ToString("0.00") + ", only his head in it " + headIn.ToString("0.00") + ", only his feet " + feetIn.ToString("0.00"));
        bodies.Clear();
    }
}
