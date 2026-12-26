using System;
using System.Collections.Generic;
using System.Linq;
using Core;
using Engine;
using Random = Engine.Random;
using Vector2 = Engine.Vector2;

// What a drawing collides with is a few slanted pieces, and no longer its very pixels (see Outline): that they are as good, for all there is in the game
public partial class SelfTest
{
    static readonly Dictionary<string, Func<int, int, bool>> Drawn_ = new Dictionary<string, Func<int, int, bool>>
    {
        ["bitten ball"] = (x, y) => D(x, y, 40, 40) <= 40 && D(x, y, 66, 58) > 17, ["half ball"] = (x, y) => D(x, y, 40, 0) <= 40, ["dome upside down"] = (x, y) => D(x, y, 40, 40) <= 40 && y < 40, ["ring"] = (x, y) => D(x, y, 40, 40) <= 40 && D(x, y, 40, 40) > 27,
        ["wedge"] = (x, y) => x < 80 && y < 40 - x / 2, ["leaning bar"] = (x, y) => y < 70 && x >= y * .7f && x < y * .7f + 14, ["stairs"] = (x, y) => x < 72 && y < 48 - x / 12 * 8, ["crate"] = (x, y) => x < 32 && y < 32, ["pot"] = (x, y) => x < 60 && y < 40 && (y < 6 || x < 6 || x >= 54),
        ["flat egg"] = (x, y) => (x - 40) * (x - 40) / 1600f + (y - 14) * (y - 14) / 196f <= 1, ["splinter"] = (x, y) => y < 60 && Mathf.Abs(x - 20 - 8 * Mathf.Sin(y * .13f)) < 5 - y * .07f,
    };
    static float D(int x, int y, float a, float b) => Mathf.Sqrt((x + .5f - a) * (x + .5f - a) + (y + .5f - b) * (y + .5f - b));
    static Shape Cut(Func<int, int, bool> of, int w = 90, int h = 90) { var s = new Shape(w, h); for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (of(x, y)) s.Add(x, y, 100); return s.Parts().OrderByDescending(p => p.part.Count).First().part; }
    // that one at (x, y), its bottom left
    Bodies.Body Of(string which, Mat m, int x, int y) { var d = new Dictionary<(int x, int y), byte>(); var is_ = Drawn_[which]; for (int v = 0; v < 90; v++) for (int u = 0; u < 90; u++) if (is_(u, v)) d[(x + u, y + v)] = 100; int n = app.bodies.list.Count; app.bodies.Adopt(d, m); return app.bodies.list.Count > n ? app.bodies.list[n] : null; }

    void Outlines()
    {
        var wrong = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); } void End(string name, string how) { Add(name, wrong.Count == 0, wrong.Count == 0 ? how : "WRONG: " + string.Join("; ", wrong.Take(8))); wrong.Clear(); }
        void Steps(int n) { for (int i = 0; i < n; i++) app.Step(); } void Clear() { Bare(); app.player.MoveTo(20, 12); app.immortal = true; } float X(Bodies.Body b) => b.physics.position.x * 10; float Y(Bodies.Body b) => b.physics.position.y * 10;
        int Lost() { int n = 0; foreach (var b in app.bodies.list) n += b.shape.Count - b.cells.Count; return n; }
        // each cell held is of one object and only one, and all of its material
        void Whole(string when) { int held = 0, own = 0; foreach (bool h in app.grid.held) if (h) held++; var seen = new HashSet<(int, int)>(); foreach (var b in app.bodies.list) foreach (var c in b.cells) { own++; if (!seen.Add(c)) { Is(when + ": two objects in one cell", false); return; } } Is(when + ": " + held + " cells held, " + own + " of objects", held == own); }

        // ---- the pieces themselves: near the pixels all along, convex, few; over shapes drawn by hand and others broken by chance
        var dice = new System.Random(4); int before = 0, after = 0, tried = 0; float worst = 0, area = 0; string where = "";
        IEnumerable<(string, Shape)> All()
        {
            foreach (var (name, is_) in Drawn_) yield return (name, Cut(is_));
            for (int k = 0; k < 300; k++) { var bites = Enumerable.Range(0, dice.Next(1, 9)).Select(_ => (x: dice.Next(80), y: dice.Next(80), r: dice.Next(3, 26))).ToArray(); int r = dice.Next(8, 41), rough = dice.Next(3), tall = dice.Next(20, 80); bool round = dice.Next(3) > 0; uint seed = (uint)dice.Next(); bool Of_(int x, int y) => (round ? D(x, y, 40, 40) <= r : x > 6 && x < 6 + r * 2 && y < tall) && bites.All(b => D(x, y, b.x, b.y) > b.r - (rough == 0 ? 0 : ((uint)(x * 374761 + y * 668265) ^ seed) * 2654435761u >> 30)); int any = 0; for (int y = 0; y < 90; y++) for (int x = 0; x < 90; x++) if (Of_(x, y)) any++; if (any > 12) yield return ("broken " + k, Cut(Of_)); }
        }
        foreach (var (name, s) in All())
        {
            var pieces = Core.Outline.Pieces(s); tried++; before += Shape.Cover(s.Has, 0, 0, s.W - 1, s.H - 1).Count; after += pieces.Count; float sum = 0;
            bool In((float x, float y)[] p, float x, float y, float by) { for (int k = 0; k < p.Length; k++) { var a = p[k]; var b = p[(k + 1) % p.Length]; float l = Mathf.Sqrt((b.x - a.x) * (b.x - a.x) + (b.y - a.y) * (b.y - a.y)); if (l > .001f && ((b.x - a.x) * (y - a.y) - (b.y - a.y) * (x - a.x)) / l < -by) return false; } return true; }
            foreach (var p in pieces)
            {
                Is(name + ": a piece of " + p.Length + " corners", p.Length is >= 3 and <= 8); float a = 0; for (int k = 0; k < p.Length; k++) { var u = p[k]; var v = p[(k + 1) % p.Length]; var w = p[(k + 2) % p.Length]; a += (u.x * v.y - v.x * u.y) / 2; Is(name + ": a piece with a corner inwards", (v.x - u.x) * (w.y - v.y) - (v.y - u.y) * (w.x - v.x) > -.2f); } sum += a; Is(name + ": a piece of " + a, a > 0);
                Is(name + ": a piece Box2D does not take", PolygonGeometry.Create(p.Select(c => new Vector2(c.x, c.y) / 10).ToArray(), out _));
            }
            // no pixel's middle further than a cell out of them, and nothing of them further than a cell from a pixel
            for (int y = 0; y < s.H; y++) for (int x = 0; x < s.W; x++) if (s.Has(x, y)) { float far = 0; while (far < 3 && !pieces.Exists(p => In(p, x + .5f, y + .5f, far))) far += .1f; if (far > worst) (worst, where) = (far, name); }
            for (float y = -1.75f; y < s.H + 2; y += .5f) for (float x = -1.75f; x < s.W + 2; x += .5f) if (pieces.Exists(p => In(p, x, y, 0))) { bool near = false; for (int v = -1; v <= 1; v++) for (int u = -1; u <= 1; u++) near |= s.Has(Mathf.FloorToInt(x + u), Mathf.FloorToInt(y + v)); Is(name + ": it is solid where it has nothing, at " + x + "," + y, near); }
            area = Mathf.Max(area, s.Count > 150 ? Mathf.Abs(sum / s.Count - 1) : 0);
        }
        Is("a pixel " + worst.ToString("0.0") + " cells out, in " + where, worst <= 1); Is("the area is " + (area * 100).ToString("0") + "% off", area < .08f); Is("they are not fewer: " + after + " of " + before, after * 2 < before); Is("a crate of " + Core.Outline.Pieces(Cut(Drawn_["crate"])).Count, Core.Outline.Pieces(Cut(Drawn_["crate"])).Count == 1); int ball = Core.Outline.Pieces(Cut(Drawn_["bitten ball"])).Count; Is("a bitten ball of " + ball, ball <= 14);
        End("what an object collides with goes along its edge, in few pieces", tried + " drawings: " + after + " pieces, not " + before + "; a pixel at most " + worst.ToString("0.0") + " cells out; a bitten ball in " + ball);

        // ---- it weighs, and turns, as its pixels do; also after waiting far off, or hanging
        Clear(); foreach (var name in Drawn_.Keys)
        {
            Bare(); var b = Of(name, Mat.Rock, 300, 60); var s = b.shape; float d = Core.Material.All[(int)Mat.Rock].density; double turns = 0; for (int y = 0; y < s.H; y++) for (int x = 0; x < s.W; x++) if (s.Has(x, y)) turns += (x + .5 - s.Mx) * (x + .5 - s.Mx) + (y + .5 - s.My) * (y + .5 - s.My) + 1 / 6.0;
            void Right(string when) { Is(name + when + " weighs " + b.physics.mass + " of " + d * s.Count / 100, Mathf.Abs(b.physics.mass / (d * s.Count / 100) - 1) < .001f); Is(name + when + " turns like " + b.physics.inertia + " of " + d * turns / 1e4, Math.Abs(b.physics.inertia / (d * turns / 1e4) - 1) < .001); Is(name + when + " has its middle elsewhere", (b.physics.GetWorldPoint(Vector2.zero) - b.physics.position).magnitude < .001f && b.physics.Middle.magnitude < .001f); }
            Right(""); b.physics.held = true; b.physics.held = false; Right(", back from afar,"); app.bodies.Fix(b); app.bodies.Loosen(b); Right(", let go,");
        }
        End("it weighs and turns as its pixels do", Drawn_.Count + " drawings, also after waiting far off and after hanging");

        // ---- with one another: a heap comes to rest, none in another, and loses nothing; and it rests on its flat side
        Clear(); Ground(Mat.Rock, (300, 12, 312, 260), (620, 12, 632, 260)); int k_ = 0; foreach (var name in Drawn_.Keys.Concat(Drawn_.Keys)) { Of(name, k_ % 3 == 0 ? Mat.Rock : k_ % 3 == 1 ? Mat.Wood : Mat.Obsidian, 320 + k_ * 83 % 200, 270); k_++; Steps(45); } int most = app.bodies.list.Count, all_ = app.bodies.list.Sum(b => b.shape.Count); Whole("as they fall"); int rest = 0; while (rest < 1500 && app.bodies.list.Exists(b => b.physics.awake)) { app.Step(); rest++; }
        float moving = app.bodies.list.Max(b => b.physics.linearVelocity.magnitude); Whole("at rest"); int gone = Lost(); Is("still moving at " + moving.ToString("0.00"), moving < .3f); Is(gone + " cells of " + all_ + " find no place", gone < all_ / 40); Is("out of the pit", app.bodies.list.TrueForAll(b => b.x0 > 290 && b.x1 < 642 && b.y0 >= 11));
        Clear(); foreach (var (name, flat) in new[] { ("half ball", true), ("dome upside down", false) }) { var b = Of(name, Mat.Rock, flat ? 300 : 500, 14); Steps(500); float lean = Mathf.Abs(b.physics.rotation.degrees); Is(name + " leans " + lean.ToString("0.0"), lean < 2); Is(name + " moves", b.physics.linearVelocity.magnitude < .05f); Is(name + " stands " + (b.y0 - 12) + " over the floor", b.y0 == 12); }
        End("a heap of broken things comes to rest, with nothing in anything else", most + " objects at rest in " + rest + " steps, " + gone + " of " + all_ + " cells with no place");

        // ---- on a slope what is flat stays if it is not steep, and slides without catching if it is
        Clear(); for (int x = 300; x < 700; x++) Fill(app.grid, Mat.Rock, x, 12, x, 12 + (int)((700 - x) * .7f)); var slid = Of("wedge", Mat.Wood, 340, 270); float from = X(slid); Steps(200); Is("it stopped after " + (X(slid) - from).ToString("0"), X(slid) - from > 40); End("a broken thing goes down a slope", "wood, " + (X(slid) - from).ToString("0") + " cells in 200 steps");

        // ---- liquids: each floats as deep as it weighs, or sinks; the liquid is all there, and none is left in it
        string told = "";
        foreach (var (name, m, sea) in new[] { ("bitten ball", Mat.Wood, Mat.Water), ("half ball", Mat.Ice, Mat.Water), ("wedge", Mat.Wood, Mat.Water), ("bitten ball", Mat.Rock, Mat.Water), ("half ball", Mat.Rock, Mat.Mercury), ("flat egg", Mat.Wood, Mat.Oil) })
        {
            Clear(); Ground(Mat.Rock, (300, 12, 306, 200), (560, 12, 566, 200)); Fill(app.grid, sea, 307, 12, 559, 110); var b = Of(name, m, 390, 115); int had = app.grid.Count(sea); Steps(700); float light = Core.Material.All[(int)m].density / Core.Material.All[(int)sea].density; int under = 0, line = 0, n = 0; for (int x = 310; x < 556; x += 4) if (app.grid.Get(x, 12) == sea) { int y = 12; while (app.grid.Get(x, y + 1) == sea) y++; if (x < 370 || x > 500) { line += y; n++; } }
            float level = n == 0 ? 0 : line / (float)n; foreach (var (_, y) in b.cells) if (y <= level) under++; float share = under / (float)b.cells.Count; Is(name + " of " + m + " in " + sea + " is " + share.ToString("0.00") + " under, of " + light.ToString("0.00"), light >= 1 ? b.y0 <= 14 : Mathf.Abs(share - light) < .09f); Is(name + " of " + m + ": " + app.grid.Count(sea) + " of " + had + " " + sea, Mathf.Abs(app.grid.Count(sea) - had) <= had / 500); Is(name + " of " + m + " bobs at " + b.physics.linearVelocity.magnitude.ToString("0.00"), b.physics.linearVelocity.magnitude < .35f); Whole(name); told += (told == "" ? "" : ", ") + m + " " + share.ToString("0.00") + "/" + Mathf.Min(1, light).ToString("0.00");
        }
        End("broken things float as deep as they weigh, and sink if they weigh more", told);

        // ---- gases and powders go round it, and are all there after
        Clear(); Ground(Mat.Rock, (300, 12, 306, 220), (480, 12, 486, 220), (300, 221, 486, 226)); var stone = Of("half ball", Mat.Rock, 350, 13); Steps(30); Fill(app.grid, Mat.Heavy, 310, 120, 470, 140); int gas = app.grid.Count(Mat.Heavy); Steps(400); Is(app.grid.Count(Mat.Heavy) + " of " + gas + " of gas", app.grid.Count(Mat.Heavy) == gas); int low = 0; for (int x = 307; x < 345; x++) if (app.grid.Get(x, 14) == Mat.Heavy) low++; Is("the gas does not come down beside it: " + low, low > 20);
        Fill(app.grid, Mat.Sand, 370, 150, 410, 190); int sand = app.grid.Count(Mat.Sand); Steps(400); Is(app.grid.Count(Mat.Sand) + " of " + sand + " of sand", app.grid.Count(Mat.Sand) == sand); int hung = 0; for (int x = 308; x < 479; x++) for (int y = 13; y < 200; y++) if (app.grid.Get(x, y) == Mat.Sand && app.grid.KindAt(x, y - 1) is Kind.Empty or Kind.Gas && app.grid.Get(x, y) == Mat.Sand) hung++; Is(hung + " grains hang", hung == 0); Whole("under sand"); Is("the stone moved", stone.physics.linearVelocity.magnitude < .1f);
        End("gas and sand go round a broken thing, and none is lost", gas + " cells of gas and " + sand + " of sand");

        // ---- the player: he stands on it, walks over it, pushes a small one, is hit by it; and is never in it
        foreach (var name in new[] { "half ball", "bitten ball", "wedge", "flat egg", "ring", "splinter" })
        {
            Clear(); var b = Of(name, Mat.Rock, 400, 13); Steps(120); int top = 0; int mid = (b.x0 + b.x1) / 2; for (int y = b.y0; y <= b.y1; y++) if (app.grid.held[y * App.W + mid]) top = y; app.player.MoveTo(mid - 5, top + 20); Steps(60); int into = 0; bool falls = false;
            for (int i = 0; i < 260; i++) { app.Step(i < 130 ? 1 : -1, i % 40 == 0); if (!app.player.Down && His(app.grid, app.player) < Player.Wide * Player.Tall - 12) into++; falls |= app.player.Dead; } Is("he is in the " + name + " for " + into + " steps", into < 6); Is("he dies on the " + name, !falls); Whole("he on the " + name);
        }
        Clear(); app.player.MoveTo(300, 12); var small = Of("half ball", Mat.Wood, 330, 13); Steps(60); from = X(small); for (int i = 0; i < 150; i++) app.Step(1); float pushed = X(small) - from; Clear(); app.immortal = false; app.player.Immortal = false; app.player.MoveTo(400, 12); int health = app.player.Health; Of("bitten ball", Mat.Rock, 365, 200); Steps(90); int hurt = health - app.player.Health; Is("a ball of rock on his head does " + hurt, hurt > 0 || app.player.Dead || app.player.Down); app.immortal = true;
        End("the player stands on broken things, goes over them and is hit by them", "six kinds, never inside one; half a ball of wood pushed " + pushed.ToString("0") + " cells; a ball of rock on his head does " + hurt);

        // ---- the creatures: one that walks comes over it or stays before it, but never goes in; and what falls on one hurts it
        int inside = 0, overs = 0; float furthest = 0; for (int seed = 1; seed <= 6; seed++)
        {
            Clear(); Random.InitState(seed); app.actors = new Actors(app); app.hunted = true; Of("half ball", Mat.Rock, 380, 13); Steps(40); app.player.MoveTo(560, 12); var hound = app.actors.Add(ActorType.Of("sabueso"), new Vector2(330, 14)); hound.him = true; hound.state = Actor.State.Hunts; float far = 0;
            for (int i = 0; i < 700 && far < 500 && !hound.Dead; i++) { if (i % 100 == 0) app.actors.Noise(new Vector2(560, 20), 9, null); app.Step(); int n = 0; for (int y = (int)hound.y + 2; y < hound.y + hound.H - 1; y++) for (int x = (int)hound.X0 + 2; x < hound.X0 + hound.W - 2; x++) if (app.grid.In(x, y) && app.grid.held[y * App.W + x]) n++; if (n > hound.W * hound.H / 8) inside++; far = Mathf.Max(far, hound.x); } if (far > 470) overs++; furthest = Mathf.Max(furthest, far); told += seed == 1 ? "|" + far.ToString("0") : " " + far.ToString("0");
        }
        Is("it is in the rock for " + inside + " steps", inside < 12); Is("it gets over it " + overs + " times of 6:" + told.Substring(told.LastIndexOf('|') + 1), overs >= 5);
        Clear(); app.actors = new Actors(app); app.hunted = false; var prey = app.actors.Add(ActorType.Of("sabueso"), new Vector2(400, 14)); Steps(20); float life = prey.life; Of("bitten ball", Mat.Rock, (int)prey.x - 40, 230); int struck = 0; float fastest = 0; for (int i = 0; i < 120; i++) { app.Step(); fastest = Mathf.Max(fastest, app.bodies.list[0].physics.linearVelocity.magnitude); if (prey.life < life && struck == 0) struck = i; } Is("what falls on it at " + fastest.ToString("0") + " m/s does nothing; it at " + prey.x.ToString("0") + "," + prey.y.ToString("0") + ", the ball " + app.bodies.list[0].x0 + "-" + app.bodies.list[0].x1 + "," + app.bodies.list[0].y0, prey.life < life || prey.Dead); app.actors = new Actors(app);
        End("creatures go over broken things and are hurt by them", "hounds over half a ball " + overs + " times of 6" + "; a ball of rock on one takes " + (prey.Dead ? "its life" : (life - prey.life).ToString("0")));

        // ---- each projectile there is, against its slope: it does not go through as if it were not there, nor stop where there is nothing
        int kinds = 0; foreach (var p in Projectile.All)
        {
            Clear(); var b = Of("half ball", Mat.Rock, 400, 13); Steps(40); Vector2 start = new Vector2(340, 34); app.shots = new Shots { actors = app.actors }; app.shots.Launch(app.grid, start, Vector2.right, 0, p, 1); kinds++; int edge = 0; for (int x = 340; x < 500 && edge == 0; x++) if (app.grid.held[34 * App.W + x]) edge = x; float reached = 340; int cells = b.shape.Count;
            for (int i = 0; i < 200; i++) { app.Step(); foreach (var s in app.shots.list) if (s.at.y > 20 && s.at.y < 48 && s.at.x < 440) reached = Mathf.Max(reached, s.at.x); if (app.shots.list.Count == 0 && i > 3) break; } Whole(p.name); Is(p.name + " passes it by, to " + reached.ToString("0") + " with its edge at " + edge, reached < edge + 4 || p.pierces || p.hole > 0 || p.cuts > 0 || p.ghost || app.bodies.list.Sum(q => q.shape.Count) < cells);
        }
        app.shots = new Shots { actors = app.actors }; End("every projectile meets a broken thing where it is seen", kinds + " kinds");

        // ---- it breaks, burns and melts into others, that are right in turn
        Clear(); Of("bitten ball", Mat.Ice, 400, 60); Of("half ball", Mat.Glass, 520, 60); Steps(60); int had_ = app.bodies.list.Sum(b => b.shape.Count); for (int i = 0; i < 6; i++) { app.grid.Detonate(420 + i * 30, 30, 16, Mat.Air, 0, Mat.Air); Steps(30); Whole("broken " + i); } int parts = app.bodies.list.Count; Is("they are still " + parts, parts > 4); Is("more of them than there was", app.bodies.list.Sum(b => b.shape.Count) <= had_);
        foreach (var b in app.bodies.list) if (!Bodies.Ball(b.shape, out _)) Is("a piece of " + b.shape.Count + " weighs " + b.physics.mass, Mathf.Abs(b.physics.mass / (b.shape.Count * Core.Material.All[(int)b.mat].density / 100) - 1) < .001f);
        Clear(); Of("half ball", Mat.Wood, 400, 13); Fill(app.grid, Mat.Lava, 385, 12, 399, 40); Steps(500); Whole("burnt"); Clear(); Of("half ball", Mat.Metal, 400, 13); Fill(app.grid, Mat.Acid, 420, 55, 460, 80); Steps(400); Whole("eaten"); End("it breaks, burns and is eaten into others as good", parts + " pieces of two");

        // ---- saved with the rest, and read as it was
        Clear(); Of("bitten ball", Mat.Rock, 400, 13); Of("wedge", Mat.Wood, 520, 13); Steps(200); var was = app.bodies.list.ConvertAll(b => (b.physics.position, b.physics.rotation.degrees, b.physics.mass, b.physics.inertia));
        InFolder(() => { app.Save(true); app.Reset(); Is("read", app.Load()); Is(app.bodies.list.Count + " of " + was.Count, app.bodies.list.Count == was.Count); for (int i = 0; i < Math.Min(was.Count, app.bodies.list.Count); i++) { var b = app.bodies.list[i].physics; var (at, turn, mass, turns) = was[i]; Is("one is " + (b.position - at).magnitude + " m off", (b.position - at).magnitude < .02f && Mathf.Abs(b.rotation.degrees - turn) < .5f); Is("it weighs " + b.mass + " of " + mass, Mathf.Abs(b.mass / mass - 1) < .001f && Mathf.Abs(b.inertia / turns - 1) < .001f); } Steps(60); for (int i = 0; i < Math.Min(was.Count, app.bodies.list.Count); i++) Is("it moves once read, " + (app.bodies.list[i].physics.position - was[i].position).magnitude, (app.bodies.list[i].physics.position - was[i].position).magnitude < .1f); });
        End("it is saved and read as it was", was.Count + " objects"); app.Reset(); app.bodies.Clear();
    }
}
