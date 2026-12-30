using System;
using System.Collections.Generic;
using System.IO;
using Core;
using Engine;
using Vector2 = Engine.Vector2;

// The stones, liquids and fixed things of the four kinds of place: that each does what it is there for (CLASES.md says what). What all materials go through they go through by themselves, in the sections that cross them
public partial class SelfTest
{
    void Kinds_() { Poured_(); Stones_(); Stained_(); Fixed_(); Eyed_(); Halls_(); }

    static Cells Tub(int w = 120, int h = 90, uint seed = 3) { var g = new Cells(w, h, seed); for (int x = 0; x < w; x++) { g.Set(x, 0, Mat.Rock); g.Set(x, h - 1, Mat.Rock); } for (int y = 0; y < h; y++) { g.Set(0, y, Mat.Rock); g.Set(w - 1, y, Mat.Rock); } return g; }

    void Poured_()
    {
        var wrong = new List<string>(); var told = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); } void Go(Cells c, int n) { for (int i = 0; i < n; i++) c.Step(); }
        // charged light is plasma, and charged living gold stands, and goes back
        var g = Tub(); Fill(g, Mat.LiquidLight, 1, 1, 118, 12); g.Set(60, 14, Mat.Spark); int most = 0; for (int i = 0; i < 200; i++) { g.Step(); most = Math.Max(most, g.Count(Mat.Plasma)); } Is("liquid light gives " + most + " of plasma", most > 300);
        g = Tub(); Fill(g, Mat.LiveGold, 1, 1, 118, 12); int gold = g.Count(Mat.LiveGold); Go(g, 200); Is("living gold sets by itself", g.Count(Mat.GoldSet) == 0); g.Electrify(60, 12); int set = 0; for (int i = 0; i < 120; i++) { g.Step(); set = Math.Max(set, g.Count(Mat.GoldSet)); } Go(g, 2400); Is("living gold set " + set + " of " + gold + ", after 40 s " + g.Count(Mat.GoldSet) + " still, " + g.Count(Mat.LiveGold), set > 200 && g.Count(Mat.GoldSet) == 0 && g.Count(Mat.LiveGold) == gold); told.Add("gold set " + set);
        // marrow makes flesh of the ground, until it is spent; gastric juice eats flesh and not stone
        g = Tub(); Fill(g, Mat.Rock, 1, 1, 118, 20); Fill(g, Mat.Marrow, 1, 21, 118, 26); int marrow = g.Count(Mat.Marrow); Go(g, 6000); int made = g.Count(Mat.LivingRock); Is("marrow made " + made + ", " + g.Count(Mat.Marrow) + " of " + marrow + " left", made > 300 && g.Count(Mat.Marrow) < marrow / 2); told.Add("marrow " + marrow + " made " + made);
        g = Tub(); Fill(g, Mat.Rock, 1, 1, 60, 12); Fill(g, Mat.Muscle, 61, 1, 118, 12); int meat = g.Count(Mat.Muscle), rock = g.Count(Mat.Rock); Fill(g, Mat.Gastric, 1, 13, 118, 24); Go(g, 1500); Is("gastric juice ate " + (meat - g.Count(Mat.Muscle)) + " of flesh, " + (rock - g.Count(Mat.Rock)) + " of rock", meat - g.Count(Mat.Muscle) > 150 && g.Count(Mat.Rock) == rock);
        // fat melts at a flame, and sets again on what is cold
        g = Tub(); Fill(g, Mat.Fat, 20, 1, 100, 12); int fat = g.Count(Mat.Fat); for (int i = 0; i < 300; i++) { for (int x = 20; x < 100; x += 3) if (g.Get(x, 13) == Mat.Air) g.Set(x, 13, Mat.Fire); g.Step(); } Is("fat melted " + (fat - g.Count(Mat.Fat)), fat - g.Count(Mat.Fat) > 60);
        g = Tub(); Fill(g, Mat.Ice, 1, 1, 118, 6); Fill(g, Mat.Tallow, 1, 7, 118, 12); Go(g, 1200); Is("tallow on ice sets " + g.Count(Mat.Fat), g.Count(Mat.Fat) > 100); g = Tub(); Fill(g, Mat.Tallow, 1, 1, 118, 8); int tallow = g.Count(Mat.Tallow); Go(g, 600); Is("tallow does not keep", g.Count(Mat.Tallow) == tallow); g.Ignite(60, 8); int lasts = 0; while (lasts < 6000 && g.Count(Mat.Tallow) > 100) { g.Step(); lasts++; } Is("tallow burns out in " + lasts, lasts > 700); told.Add("tallow burns " + lasts / 60 + " s");
        // old blood and ink dry where they are thin; spit sets into silk
        g = Tub(); Fill(g, Mat.Folded, 1, 1, 118, 8); Fill(g, Mat.OldBlood, 1, 9, 118, 9); Go(g, 2400); Is("old blood leaves " + g.Count(Mat.Resin) + " of crust", g.Count(Mat.Resin) > 40); g = Tub(); Fill(g, Mat.Folded, 1, 1, 118, 8); Fill(g, Mat.Ink, 1, 9, 118, 9); Go(g, 1800); Is("ink left " + g.Count(Mat.Ink) + ", " + g.dried.Count + " signs", g.Count(Mat.Ink) < 40 && g.dried.Count > 0);
        g = Tub(); Fill(g, Mat.Spit, 1, 1, 118, 8); int spit = g.Count(Mat.Spit); Go(g, 1500); Is("spit sets " + g.Count(Mat.Silk) + " of " + spit, g.Count(Mat.Silk) == spit);
        // the votive flame lights nothing else, and burns nobody
        g = Tub(); Fill(g, Mat.Wood, 1, 1, 118, 6); Fill(g, Mat.Votive, 1, 7, 118, 12); g.Ignite(60, 12); int lit = 0, fire = 0; for (int i = 0; i < 900; i++) { g.Step(); int n = 0; for (int k = 0; k < g.mat.Length; k++) if (g.mat[k] == (byte)Mat.Votive && g.OnFire(k)) n++; lit = Math.Max(lit, n); fire = Math.Max(fire, g.Count(Mat.Fire)); } bool wood = false; for (int k = 0; k < g.mat.Length; k++) wood |= g.mat[k] == (byte)Mat.Wood && g.OnFire(k); Is("the votive flame takes " + lit + ", throws " + fire + " of fire, wood alight: " + wood, lit > 110 && fire == 0 && !wood); Is("it burns who touches it", g.Harm(60, 10) == 0);
        End_("what pours does what it is there for", wrong, string.Join("; ", told));
    }
    void End_(string name, List<string> wrong, string how) => Add(name, wrong.Count == 0, wrong.Count == 0 ? how : "WRONG: " + string.Join(", ", wrong));

    void Stones_()
    {
        var wrong = new List<string>(); var told = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); } var g = app.grid; void Set_() { Bare(); g = app.grid; app.actors = new Actors(app); app.hunted = false; app.immortal = true; app.player.MoveTo(20, 12); Engine.Random.InitState(5); } void Go(int n) { for (int i = 0; i < n; i++) app.Step(); }
        // living rock bleeds; the singing stone calls; the hatching stone lets out larvae
        Set_(); Fill(g, Mat.LivingRock, 300, 12, 400, 90); g.Detonate(350, 90, 26, Mat.Air, 0, Mat.Fire); Go(60); Is("living rock gives " + g.Count(Mat.Blood) + " of blood", g.Count(Mat.Blood) > 60);
        Set_(); Fill(g, Mat.Singing, 300, 12, 360, 60); var who = app.actors.Add(ActorType.Of("infectado"), new Vector2(760, 13)); who.state = Actor.State.Wanders; app.shots.Launch(g, new Vector2(280, 40), Vector2.right, 0, Projectile.Drill, 1); Go(40); g.Detonate(330, 60, 14, Mat.Air, 0, Mat.Fire); Go(10); Is("nobody hears the singing stone", who.state == Actor.State.Looks);
        Set_(); Fill(g, Mat.Hatchery, 300, 12, 460, 110); g.Detonate(380, 110, 46, Mat.Air, 0, Mat.Fire); Go(20); int larvae = app.actors.list.FindAll(a => a.type.id == "larva").Count; Is("nothing hatches", larvae > 0); Is("no slime comes out", g.Count(Mat.Brood) > 60); told.Add(larvae + " larvae");
        // skin closes; not over him. What was cut loose of the stone that hangs stays up
        Set_(); Fill(g, Mat.Skin, 300, 12, 420, 100); int skin = g.Count(Mat.Skin); for (int k = 0; k < 6; k++) g.Chip(360, 40 + k * 8, new Projectile { hole = 6, digs = 9 }, 0, 1); int hole = skin - g.Count(Mat.Skin); Go(200); Is("skin closes at once", skin - g.Count(Mat.Skin) >= hole - 2); Go(3000); int left = skin - g.Count(Mat.Skin); Is("of " + hole + " of skin " + left + " are missing after 53 s", hole > 200 && left < hole / 10); told.Add("skin closes " + hole);
        Set_(); Fill(g, Mat.Rock, 300, 12, 308, 160); Fill(g, Mat.Hover, 309, 120, 380, 150); g.Slice(320, 100, 320, 170, 2, 99); Go(3); Is("no piece comes loose: " + app.bodies.list.Count, app.bodies.list.Count == 1); if (app.bodies.list.Count > 0) { float at = app.bodies.list[0].physics.position.y; Go(400); Is("it falls by " + (at - app.bodies.list[0].physics.position.y), Mathf.Abs(at - app.bodies.list[0].physics.position.y) < 1); app.player.MoveTo(346, 152); Go(120); Is("it does not hold him, at " + app.player.Cy, app.player.Cy > 100); }
        // guano goes off, a lump after another; silk stops a shot and stays whole; cartilage sends it back
        Set_(); Fill(g, Mat.Guano, 300, 12, 380, 60); int guano = g.Count(Mat.Guano), booms = 0; g.Ignite(300, 60); for (int i = 0; i < 1200; i++) { app.Step(); booms += g.blasts.Count; } Is("guano goes off " + booms + " times, " + g.Count(Mat.Guano) + " of " + guano + " left", booms > 5 && g.Count(Mat.Guano) < guano / 2); told.Add("guano " + booms + " explosions");
        foreach (var (m, name) in new[] { (Mat.Silk, "silk"), (Mat.Cartilage, "cartilage") }) { Set_(); Fill(g, m, 300, 12, 330, 100); int was = g.Count(m); app.shots.Launch(g, new Vector2(250, 50), Vector2.right, 0, Projectile.Bolt, 1); float far = 0, back = 999; for (int i = 0; i < 60; i++) { app.Step(); foreach (var (_, to, _) in app.shots.paths) { if (to.x < far) back = Mathf.Min(back, to.x); far = Mathf.Max(far, to.x); } } Is(name + ": the shot got to " + far + ", back to " + back + ", " + (was - g.Count(m)) + " broken", g.Count(m) == was && (m == Mat.Silk ? far is > 301 and < 325 : back < 280)); }
        // sacred stone hurts those of the abyss and no others; holy water, those of the plague
        foreach (var (m, hurts, spares) in new[] { (Mat.Sacred, "espera", "infectado"), (Mat.Holy, "infectado", "espera") }) { float[] lost = new float[2]; for (int k = 0; k < 2; k++) { Set_(); Fill(g, m, 300, 6, 520, m == Mat.Holy ? 26 : 11); if (m == Mat.Holy) { Fill(g, Mat.Rock, 295, 12, 299, 40); Fill(g, Mat.Rock, 521, 12, 525, 40); } var a = app.actors.Add(ActorType.Of(k == 0 ? hurts : spares), new Vector2(410, 12)); float life = a.life; for (int i = 0; i < 150 && !a.Dead; i++) { a.x = 410; app.Step(); } lost[k] = a.Dead ? life : life - a.life; } Is(m + " takes " + lost[0] + " from " + hurts + " and " + lost[1] + " from " + spares, lost[0] > 8 && lost[1] < lost[0] / 4); }
        End_("each stone does what it is there for", wrong, string.Join("; ", told));
    }

    void Stained_()
    {
        var wrong = new List<string>(); var told = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); } var g = app.grid; void Set_() { Bare(); g = app.grid; app.actors = new Actors(app); app.hunted = true; app.immortal = false; app.player.MoveTo(300, 12); app.player.stains.Clear(); app.player.Whole(999); Engine.Random.InitState(5); } void Go(int n) { for (int i = 0; i < n; i++) app.Step(); }
        // how far off he is seen from, as he is, marked and veiled
        bool Seen(string id, float off, Stain with) { Set_(); app.immortal = true; if (with != null) app.player.stains.Add(with, 1); var a = app.actors.Add(ActorType.Of(id), new Vector2(300 + off, ActorType.Of(id).gait == Gait.Flies ? 40 : 13)); if (a == null) return false; for (int i = 0; i < 40; i++) { a.x = 300 + off; a.facing = -1; app.Step(); if (a.him) return true; } return false; }
        float sees = ActorType.Of("eco").sees; Is("one of the abyss does not see him near", Seen("eco", sees * .6f, null)); Is("it sees him veiled", !Seen("eco", sees * .7f, Stain.Hidden)); Is("it sees him too far off", !Seen("eco", sees * 1.35f, null)); Is("it does not see him marked", Seen("eco", sees * 1.35f, Stain.Marked)); Is("the plague minds the mark", !Seen("infectado", ActorType.Of("infectado").sees * 1.35f, Stain.Marked));
        Is("a mite does not go for him", Seen("acaro", 120, null)); Is("a mite goes for one of its own", !Seen("acaro", 120, Stain.Kin)); Is("an infected takes him for one of them", Seen("infectado", 120, Stain.Kin));
        // venom kills, water washes it; lymph heals and is spent; amber slows him
        Set_(); app.player.stains.Add(Stain.Venom, 1); int life = app.player.Health; Go(600); Is("venom took " + (life - app.player.Health), life - app.player.Health is > 5 and < 30); Set_(); app.player.stains.Add(Stain.Venom, 1); app.player.stains.Add(Stain.Oil, .3f); Fill(g, Mat.Rock, 290, 12, 292, 60); Fill(g, Mat.Rock, 318, 12, 320, 60); Fill(g, Mat.Holy, 293, 12, 317, 50); Go(90); Is("holy water does not wash", !app.player.stains.Has(Stain.Venom) && !app.player.stains.Has(Stain.Oil));
        Set_(); Go(1); app.player.Struck(60, 0, 0); life = app.player.Health; Fill(g, Mat.Rock, 280, 12, 282, 60); Fill(g, Mat.Rock, 328, 12, 330, 60); Fill(g, Mat.Lymph, 283, 12, 327, 34); int lymph = g.Count(Mat.Lymph); Go(600); Is("lymph heals " + (app.player.Health - life) + " for " + (lymph - g.Count(Mat.Lymph)), app.player.Health - life > 10 && lymph - g.Count(Mat.Lymph) >= 12 * (app.player.Health - life)); told.Add("lymph +" + (app.player.Health - life));
        float[] walks = new float[2]; for (int k = 0; k < 2; k++) { Set_(); if (k == 1) { Fill(g, Mat.Rock, 260, 12, 262, 60); Fill(g, Mat.SlowAmber, 263, 12, 620, 30); Fill(g, Mat.Rock, 621, 12, 623, 60); } Go(30); float x = app.player.X; for (int i = 0; i < 60; i++) app.Step(1); walks[k] = app.player.X - x; } Is("in amber he goes " + walks[1] + ", out of it " + walks[0], walks[1] < walks[0] * .7f && walks[1] > 5);
        Set_(); app.hunted = false; var larva = app.actors.Add(ActorType.Of("larva"), new Vector2(420, 13)); Fill(g, Mat.Rock, 380, 12, 382, 40); Fill(g, Mat.Rock, 458, 12, 460, 40); Fill(g, Mat.Moult, 383, 12, 457, 20); Go(60); Is("the larva is still one", larva.type.id == "acaro" || larva.Dead);
        // nothing floats in the void
        Set_(); Fill(g, Mat.Rock, 380, 12, 384, 90); Fill(g, Mat.Rock, 460, 12, 464, 90); Fill(g, Mat.Void, 385, 12, 459, 70); app.bodies.Drop(new Vector2(420, 90), 18, 18, Mat.Wood); Go(400); Is("wood floats in the void", app.bodies.list.Count == 1 && app.bodies.Middle(app.bodies.list[0]).y < 30);
        End_("what stains him does what it says", wrong, string.Join("; ", told));
    }

    void Fixed_()
    {
        var wrong = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); } var g = app.grid; void Go(int n) { for (int i = 0; i < n; i++) app.Step(); }
        Deco Put(string kind, int look = 0, float he = 40) { Bare(); g = app.grid; app.actors = new Actors(app); app.hunted = false; app.immortal = true; app.player.MoveTo((int)he, 12); Engine.Random.InitState(5); var d = new Deco { kind = kind, look = look, x = 420, y = 12, how = kind is "venas" or "saco-madre" or "pulmones" ? Deco.How.Fixed : kind is "corazon" or "ojo-enterrado" or "criadero" ? Deco.How.Fixed : Deco.How.Rests }; if (d.how == Deco.How.Fixed) d.y = 60; app.hall = new List<Deco> { d }; return d; }
        void Fires(Deco d, int n, int up) { for (int k = 0; k < n; k++) { app.shots.Launch(g, new Vector2(d.x - 120, d.y + up), Vector2.right, 0, Projectile.Bolt, 1); Go(14); } }
        var t = Put("tentaculos"); Go(30); Is("the tentacles hide from nobody", t.sunk == 0); app.player.MoveTo(400, 12); Go(40); Is("the tentacles do not hide", t.sunk > .9f);
        var v = Put("valvula"); Go(10); Is("the valve is open", v.look == 0 && app.Veiled(420, 40)); var mob = app.actors.Add(ActorType.Of("infectado"), new Vector2(520, 13)); app.player.MoveTo(395, 12); Go(40); Is("the valve does not open for him", v.look == 2 && !app.Veiled(420, 40));
        var h = Put("corazon"); Go(10); Fires(h, 40, 31); Is("the heart does not break", h.spent && h.look == 2 && g.Count(Mat.Blood) > 60); var b = Put("brasero"); Go(20); Is("the brazier is lit", !b.spent); app.player.MoveTo(380, 12); Go(5); Is("the brazier is not lit", b.spent && b.look > 0); app.player.MoveTo(40, 12); Go(5); Is("it goes out", b.look > 0);
        var c = Put("criadero"); Go(5); Is("the brood is dark", c.look == 0); app.player.MoveTo(400, 60); Go(3); Is("the brood goes on shining", c.look == 2); var p = Put("puerta-ciega"); Go(3); bool asleep = p.look == 0; app.player.MoveTo(400, 12); Go(3); Is("the door does not wake", asleep && p.look == 1);
        var f = Put("flor-manos"); Go(3); app.shots.Launch(g, new Vector2(300, 50), Vector2.right, 0, Projectile.Bolt, 1); Go(30); Is("the flower does not close", f.look == 2); var s = Put("saco-madre"); Fires(s, 60, 60); Is("the sac does not burst", s.spent && s.look == 2 && app.actors.list.Exists(a => a.type.id == "larva")); var e = Put("ojo-enterrado"); Fires(e, 1, 2); Go(8); Is("the eye does not shut", e.look == 2);
        var n = Put("venas"); Fires(n, 6, 24); Is("the veins do not bleed", g.Count(Mat.Blood) > 20); var l = Put("pulmones"); int steam = 0; for (int i = 0; i < 480; i++) { app.Step(); steam = Math.Max(steam, g.Count(Mat.Steam)); } Is("the lungs give " + steam + " of steam", steam > 5); app.hall = null;
        foreach (var row in new[] { "tentaculos", "ojo-enterrado", "vertebras", "flor-manos", "grieta-cielo", "absorbidos", "corazon", "dentadura", "valvula", "costillar", "pulmones", "venas", "coloso", "anillos", "brasero", "mural", "arco-roto", "puerta-ciega", "saco-madre", "termitero", "caparazon", "despensa", "criadero", "embudo" }) Is("no " + row, Decor.Many(row) > 0);
        End_("what is fixed in them does what it is there for", wrong, "twenty-four kinds");
    }

    // the eyes of the eye basalt: shut nearly always, whoever goes by; and only near him do they see him
    void Eyed_()
    {
        var wrong = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); } var g = app.grid; void Go(int n, int walk = 0) { for (int i = 0; i < n; i++) app.Step(walk); }
        long open = 0, all = 0; int turns = 0; for (int k = 0; k < 40; k++) { bool was = false; for (int s = 0; s < 20000; s += 5) { var p = App.Peace((k % 3, k % 5, k), s); all++; if (p.open > .06f) open++; if (p.open > .06f && !was) turns++; was = p.open > .06f; Is("it looks past its edge", Mathf.Abs(p.gx) <= 1 && Mathf.Abs(p.gy) <= 1); } } float share = open / (float)all; Is("at peace open " + share.ToString("0.00") + " of the time", share is > .08f and < .25f); float each = 40 * 20000f / 60 / turns;
        void Wall(int x, int from = 200) { Bare(); g = app.grid; app.actors = new Actors(app); app.hunted = false; app.immortal = true; Fill(g, Mat.EyeBasalt, from, 64, 820, 400); app.player.MoveTo(x, 12); app.upset.Clear(); app.sight_ = App.Range; app.Follow(10); }
        Wall(60); Go(120); Is("they see him from afar: " + app.upset.Count, app.upset.Count == 0); app.Draw(); int calm = 0; for (int i = 0; i < 40; i++) { Go(30); app.Draw(); calm = Math.Max(calm, app.Open_); } Is("none opens by itself", calm > 0);
        Wall(20, 420); Go(5); app.player.MoveTo(600, 12); Go(50); int minds = 0, told = 0; foreach (var u in app.upset.Values) if (u.sees) minds += u.x > .9f ? 1 : 0; else told += u.x > .1f ? 1 : 0; Is("near him " + minds + " see him, and in a moment " + told + " were told", minds > 0 && told == 0); app.Draw(); Is("those that see him are not open", app.Open_ >= minds);
        // those about them take it, one after another, more and more of them and further and further, and none past the widest
        var took = new List<int>(); int last = 0, half = 0; float farthest = 0; for (int s = 0; s < 900; s++) { app.Step(); int n = 0; foreach (var (key, u) in app.upset) if (!u.sees && u.x > .8f) { n++; farthest = Mathf.Max(farthest, (app.Where(key) - app.Heart).magnitude); } if (n > last) { took.Add(s + 50); last = n; } if (s == 240) half = last; }
        Is(last + " are told, at " + string.Join(", ", took), last > 8 && took.Count > 5 && took[0] > 60 && half < last); Is("one is told at " + farthest, farthest is > 2 * App.Range and <= App.Widest + 2); Is("they see as far as " + app.sight_, app.sight_ == App.Widest);
        // further off than one at peace would see him they do not let him go; out of the sight of all, they do
        app.player.MoveTo(300, 12); Go(120); Is("they let him go at once", app.upset.Count > 0 && app.sight_ == App.Widest); app.player.MoveTo(20, 12); Go(100); Is("they do not calm down: " + app.upset.Count, app.upset.Count == 0 && app.sight_ == App.Range); app.player.MoveTo(300, 12); Go(60); Is("at peace they see him as far as when upset", app.upset.Count == 0);
        Fill(g, Mat.Air, 200, 64, 820, 400); Go(5); app.Draw(); Is("where there is no stone there are eyes", app.Open_ == 0);
        // how long all those of the screen take, upset
        Wall(500); Go(500); for (int i = 0; i < 20; i++) app.Draw(); var clock = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 60; i++) app.Draw(); double with = clock.Elapsed.TotalMilliseconds / 60; Fill(g, Mat.Folded, 200, 64, 820, 400); for (int i = 0; i < 20; i++) app.Draw(); clock.Restart(); for (int i = 0; i < 60; i++) app.Draw(); double none = clock.Elapsed.TotalMilliseconds / 60; Is("they take " + (with - none).ToString("0.0") + " ms a picture", with - none < 3);
        if (Program.Said(Environment.GetCommandLineArgs(), "--halls") is string into)
        {
            // for whoever wants to see it: him going by, a picture every four steps, as bare colours
            Directory.CreateDirectory(into); foreach (bool dark in new[] { false, true })
            {
                Wall(290); app.dark = dark; app.sight = new Sight(App.W, App.H); app.zoned = false; Go(1); const int Cw = 450, Ch = 240; using var file = File.Create(Path.Combine(into, dark ? "ojos-oscuro.raw" : "ojos.raw")); for (int n = 0; n < 250; n++)
                {
                    int walk = n is < 14 ? 0 : n < 32 ? 1 : n < 190 ? 0 : n < 216 ? 1 : 0; for (int s = 0; s < 4; s++) { app.target = new Vector2(app.player.X + 200, 60); app.Step(walk); app.Follow(1 / 60f); } app.Pose(4 / 60f); var shot = app.Seen_(n == 0 ? 40 : 1); var (vx, vy, scale) = app.View(); var p = shot.GetPixels32(); var fig = app.figure.picture.pixels; int hx = (int)app.player.X + Player.Wide / 2 - Figure.W / 2, hy = (int)app.player.Y - Figure.Below; var row = new byte[Cw * Ch * 3];
                    for (int y = 0; y < Ch; y++) for (int x = 0; x < Cw; x++) { int X = 350 + x, Y = 2 + Ch - 1 - y; int px = (int)vx + X * scale + scale / 2, py = Screen.height - 1 - ((int)vy + (App.H - 1 - Y) * scale + scale / 2); var c = (uint)px < (uint)Screen.width && (uint)py < (uint)Screen.height ? p[py * Screen.width + px] : default; int u = X - hx, v = Y - hy; if ((uint)u < Figure.W && (uint)v < Figure.H && fig[v * Figure.W + u].a > 127) c = fig[v * Figure.W + u]; int i = (y * Cw + x) * 3; row[i] = c.r; row[i + 1] = c.g; row[i + 2] = c.b; }
                    file.Write(row);
                }
                app.dark = false;
            }
        }
        End_("the eyes are shut nearly always, and only near do they see him", wrong, "open " + share.ToString("0.00") + " of the time, every " + each.ToString("0") + " s; " + minds + " see him and " + last + " are told, the first at " + (took.Count > 0 ? took[0] / 60f : 0).ToString("0.0") + " s, the last at " + (took.Count > 0 ? took[^1] / 60f : 0).ToString("0.0") + "; " + App.Widest.ToString("0") + " cells at the most; " + (with - none).ToString("0.0") + " ms a picture");
    }

    // the four halls of the room: whole after a while, and with nobody in them the game goes at its pace. `--halls <folder>`: with pictures
    void Halls_()
    {
        var wrong = new List<string>(); void Is(string what, bool right) { if (!right) wrong.Add(what); } var (w, h) = (App.W, App.H); app.plan = app.Station; app.populated = false; app.Reset(); app.immortal = app.endless = true; app.hunted = false; int foot = 1508 + 600 + 46; string into = Program.Said(Environment.GetCommandLineArgs(), "--halls"); double worst = 0; app.zoned = true;
        for (int k = 0; k < 4; k++)
        {
            for (int side = 0; side < 3; side++)
            {
                int x = 8 + k * 1068 + new[] { 215, 512, 800 }[side]; app.player.MoveTo(x + (side == 1 ? 40 : 0), foot + 60); app.Follow(10); var clock = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 90; i++) { app.Step(); if (i % 6 == 0) app.Draw(); } worst = Math.Max(worst, clock.Elapsed.TotalMilliseconds / 90); if (into == null || side == 1) continue;
                Directory.CreateDirectory(into); File.WriteAllBytes(Path.Combine(into, "sala-" + k + "-" + side + ".png"), app.Seen_().EncodeToPNG()); if (side == 0) continue; app.dark = true; app.sight = new Sight(App.W, App.H); app.player.MoveTo(8 + k * 1068 + 585, foot); app.target = new Vector2(8 + k * 1068 + 800, foot + 40); app.Follow(10); for (int i = 0; i < 60; i++) { app.Step(); app.Draw(); } File.WriteAllBytes(Path.Combine(into, "oscuro-" + k + ".png"), app.Seen_().EncodeToPNG()); app.dark = false;
            }
        }
        var had = new Dictionary<Mat, int>(); foreach (Mat m in Enum.GetValues<Mat>()) if (m >= Mat.EyeBasalt && m != Mat.GoldSet) Is("no " + m, app.grid.Count(m) > 800); Is("the halls have " + app.hall.Count, app.hall.Count >= App.Fixed_); InFolder(() => { app.Save(true); app.hall = null; Is("read", app.Load()); Is("the halls are empty when read", app.hall?.Count > 40); });
        app.populated = true; app.zoned = false; app.plan = TestRoom; app.Sized(w, h); app.Reset(); End_("the four halls keep, and are there when read", wrong, "at the worst " + worst.ToString("0.0") + " ms a step");
    }
}
