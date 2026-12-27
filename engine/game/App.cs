using Core;
using Engine;
using System.Collections.Generic;
using System.Threading.Tasks;

// The sandbox: a room (see Room), seen through a window of 854 x 484 (Noita's picture, twice as wide and as tall)
// that follows him, and painted with the mouse. The window, the input and Box2D are in ../src.
public partial class App : Script
{
    public static int W = 5400, H = 484;            // of the room there is now: see Sized
    public const int Wide = 4288, High = 3392;      // of the one he plays in: seven windows tall, three over the one he begins in and three under it
    public const int WideView = 854, HighView = 484; // the cells the window shows
    public const float CellsPerMetre = 10;          // for Box2D, which likes objects of about a metre

    public Cells grid;
    public Player player;
    public bool jumped;                              // the jump key went down since the last step
    public bool immortal = true;                     // the player cannot die: how the sandbox starts
    public bool lines;                               // a grid over the room, to count cells
    (Vector2Int from, Vector2Int to)? measured;      // the two cells the ruler goes between, until it measures again or is put away
    public bool dark; public Sight sight;            // what he does not look at is not seen: see Sight. For the self-test, off
    public bool vitals = true;                       // the life of the objects that have one shows over them
    public bool endless = true;                      // his jetpack never runs out: also how the sandbox starts
    public Exhaust exhaust = new Exhaust();
    public Bolts bolts = new Bolts();
    public Glow glow;
    public Figure figure; bool gone;
    public Veil veil; Cells veiled;
    public Color32 Seen(int x, int y) => pixels[y * W + x];      // for the self-test
    Texture2D picture;
    public Bodies bodies;
    public Actors actors;                            // those who act by themselves
    public bool hunted = true;                       // they go after him; in the sandbox he can ask them not to
    public ActorType summon;                         // what a click leaves with Tool.Place, in place of an object
    // whether he looks at one of them now
    public bool Watched(Actor a) { if (player.Dead) return false; if (dark && sight != null) { for (int k = 1; k < 4; k++) if (sight.Looks(Mathf.FloorToInt(a.x), Mathf.FloorToInt(a.y + a.H * k / 4f), true, false) > .12f) return true; return false; } var d = a.Middle - Shoulder; return d.magnitude < 430 && Vector2.Dot(d.normalized, armed ? Aim : new Vector2(figure.Facing, 0)) > .17f && actors.Clear(Shoulder, a.Middle); }
    internal Canvas pixels;
    float clock;
    bool drawn;                                      // the picture shows the last step: a faster screen need not draw it again
    public Mat brush = Mat.Water;
    public int radius = 12;
    public enum Tool { Draw, Hand, Eraser, Place, Ruler }
    public Tool tool;
    public Prop placing = Prop.Crate;                // what a click leaves with Tool.Place
    static readonly Canvas nothing = new Canvas(new Color32[0]); readonly Canvas over = new Canvas(new Color32[0]); Color32[] mask, points; byte[] airs; readonly float[] says = new float[88]; (int from, int to, int low, int top) seen; bool redo;      // for the card (see Card): that it is seen through, what goes over the dark, what he sees, and what shines
    Canvas behind;                                    // the backdrop, as it is lit in this picture
    readonly Painted painted = new Painted(); readonly List<int> owned = new List<int>();
    byte[] own = new byte[W * H];           // the cells of ready-made objects, which have colours of their own
    public bool loose;                               // a solid drawn is an object rather than terrain
    public enum Clean { Objects, Material, All }
    public Clean clean;
    public readonly Dictionary<(int x, int y), byte> sketch = new Dictionary<(int x, int y), byte>();      // the object being drawn, not yet there
    Mat sketched;
    Vector2? last;                                   // where the pointer was in the step before, while a button is down
    Bodies.Body grabbed; Vector2 grip;               // what the hand holds, and by which point of the drawing
    public Toolbar bar;
    public Vector2? pointer;                         // for the self-test: where the mouse is, in place of the real one
    const int Crate = 32;                            // cells

    public static PhysicsWorld Physics => PhysicsWorld.defaultWorld;

    void Start()
    {
        Application.targetFrameRate = 60;
        if (!SelfTest.Wanted)
        {
            Sound.Load(System.IO.Path.Combine(System.AppContext.BaseDirectory, "sounds")); Sound.Open();
            // a window of whole pixels per cell, as large as the screen takes with room for the title and task bars
            int fit = Mathf.Max(1, Mathf.Min(Display.main.systemWidth / WideView, (Display.main.systemHeight - 80) / HighView));
            Screen.SetResolution(WideView * fit, HighView * fit, false); Options.Load();
        }
        Skin.Make(); Sized(W, H); if (SelfTest.Wanted) Weapon.Luck = 0; if (!SelfTest.Wanted) { plan = LevelOne; if (int.TryParse(Program.Said(System.Environment.GetCommandLineArgs(), "--seed"), out int s)) (seed, chosen) = (s, true); }
        if (!SelfTest.Wanted) Backdrop.Chosen = Options.now.backdrop;
        figure = new Figure();

        var world = Physics;
        world.simulationType = PhysicsWorld.SimulationType.Script;
        world.gravity = new Vector2(0, -350 / CellsPerMetre);      // Noita's pull, 350 cells/s2
        Bar();
        Arsenal();
        Reset();
        if (SelfTest.Wanted) gameObject.AddComponent<SelfTest>().app = this; else { dark = true; front = new Front(this); }
    }
    public Front front;                              // the title, the pause and the options; for the self-test, none
    float unsaved;                                   // seconds since it was last saved by itself
    // on the way out: what was being played is kept
    // False when it could not be kept, the first time: he is told, and goes if he insists
    bool told;
    public bool Leave() { if (front != null && front.page is not (Front.Page.Title or Front.Page.Sure or Front.Page.Over)) { bool kept = Save(true), knew = told; told = !kept; if (!kept && !knew) { front.Refused(); return false; } } writing?.Wait(); return true; }

    public System.Action plan;                       // what builds the room, for the self-test, which has its own; otherwise Gallery
    // what is as large as the room, made again when it is another size
    internal void Sized(int w, int h)
    {
        if (picture != null && w == W && h == H) return; (picture as Texture)?.Free(); glow?.picture.Free(); (W, H) = (w, h);
        pixels = new Canvas(new Color32[0]); own = new byte[W * H]; owned.Clear(); behind = null; glow = new Glow(W, H); picture = new Texture2D(1, 1) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; int all = Mathf.Min(H, 484); pixels.Over(0, all, W); picture.Show(pixels.all, W, all, 0, W, 0, all);
    }

    Cells peopled; System.Action peoples;            // the room they are in, and what puts them there once it is made
    public void Reset()
    {
        level = null; painted.Forget(); Fit(); if (plan == Station) Sized(Wide, High); else if (plan == LevelOne) Sized(Level.W, Level.H); else if (plan == null) Sized(5400, 484);
        bodies?.Clear(); signs.Clear(); kept.Clear();
        sketch.Clear(); grabbed = null; last = null; measured = null; shots = new Shots(); waves.Clear();
        grid = new Cells(W, H, 7);
        (plan ?? Gallery)(); actors ??= new Actors(this); if (peopled != grid) { actors = new Actors(this); } peopled = grid; peoples?.Invoke(); peoples = null;
        eye = null; settled = 0; sight = new Sight(W, H); glow.Out();
    }
    // a new room comes to rest behind the title, a step a frame: all its pools at once would hold up the first half second of the game
    public int settled = -1;                         // steps it has had since it was made; less than nothing, it is being played
    public void Settle() { if (settled < 0 || settled > 240) return; settled++; bodies.Step(null); grid.Step(); Keep(); drawn = false; }

    public Bodies.Body DropBox(Vector2 cell, Mat mat = Mat.Wood) => bodies.Drop(cell, Crate, Crate, mat);

    static bool Solid(Mat m) => Core.Material.All[(int)m].kind == Kind.Static;
    static string NameOf(Mat m) { var n = Core.Material.All[(int)m].name; return char.ToUpper(n[0]) + n.Substring(1); }

    void Bar()
    {
        bar = new Toolbar(); string Tip(Mat m) => NameOf(m);
        void Choose(Mat m) { brush = m; if (tool != Tool.Draw) Take(Tool.Draw); }
        bool Chosen(Mat m) => brush == m && tool == Tool.Draw;
        void Category(string name, string key, Kind kind, string icon) { bar.Open(name, key, icon); bar.Category(k => k == kind, Tip, Choose, Chosen, Facts); }
        Category("Sólidos", "F1", Kind.Static, "............/.####.#####./.#++#.#+++#./.####.#####./............/.######.###./.#++++#.#+#./.######.###./............/.###.######./.#+#.#++++#./.###.######.");
        Category("Líquidos", "F2", Kind.Liquid, ".....##...../.....##...../....####..../....####..../...######.../..###+####../..##+#####../.###+######./.##+#######./.##########./..########../....####....");
        Category("Polvos", "F3", Kind.Powder, "............/............/.....#....../...#...#..../.....##...../....#++#..../...#+##+#.../..##+#+###../..#+###+##../.##+##+#+##./.#+##+##+##./############");
        Category("Gases", "F4", Kind.Gas, "............/....###...../...#+++#.##./..#+++++#++#/..#+++++++#./...#++++##../..##++++#.../.#++#++++#../.#+++++++#../..#++++##.../...####...../............");
        Category("Energías", "F5", Kind.Energy, "......###.../.....##...../....##....../...##......./..########../.....###..../....##....../...##......./..##......../..#........./.#........../............");

        bar.Open("Objetos", "F6", "............/.##########./.#+#++++#+#./.#++#++#++#./.#+++##+++#./.#+++##+++#./.#++#++#++#./.#+#++++#+#./.##########./............/............/............");
        void Leaves(object thing, Texture2D icon, string name, string about, System.Action take, System.Func<bool> lit, System.Func<List<(string, string)>> facts) => bar.Thing(thing, icon, name, take, lit, name, about, facts);
        bar.Head("Para romper, empujar y tirar"); foreach (var prop in System.Linq.Enumerable.Concat(Prop.All, Prop.Made)) { var one = prop; Leaves(one, one.Icon(), one.name + (one.still ? "" : " de " + Core.Material.All[(int)one.mat].name), "Cada clic pone uno", () => { placing = one; summon = null; Take(Tool.Place); }, () => tool == Tool.Place && summon == null && placing == one, () => Facts(one)); }
        bar.Head("Luces"); foreach (var lamp in Prop.Lamps) { var one = lamp; Leaves(one, one.Icon(), one.name, one.mount switch { Prop.Mount.Ceiling => "Se cuelga del techo", Prop.Mount.Wall => "Se fija a la pared", Prop.Mount.Floor => "Se para en el piso", Prop.Mount.Any => "Crece en cualquier superficie", _ => "Queda suelta" }, () => { placing = one; summon = null; Take(Tool.Place); }, () => tool == Tool.Place && summon == null && placing == one, () => Facts(one)); }

        bar.Open("Criaturas", "F7", "............/...######.../..#++++++#../.#++++++++#./.#.##++##.#./.#.##++##.#./.#+++##+++#./..#++++++#../...######.../...#.##.#.../...#.##.#.../............");
        for (int level = 1; level <= 5; level++) { bar.Head("Nivel " + level); foreach (var type in ActorType.All) { if (type.level != level) continue; var one = type; Leaves(one, Actors.Icon(one), one.name, one.about, () => { summon = one; Take(Tool.Place); }, () => tool == Tool.Place && summon == one, () => Facts(one)); } }

        // the room and he: how they are now is said on each button
        bar.Open("Sala", "F8", "............/....##.##.../..#.######.#/.####++++###/..##+....+##/.##+.....+##/.##+.....+##/..##+....+##/.####++++###/..#.######.#/....##.##.../............"); const float Broad = 210;
        bar.Head("Jugador");
        var forever = bar.Add(Toolbar.Icon("............/..##....##../.####..####./.##########./.##########./.##########./..########../...######.../....####..../.....##...../............/............"), "Inmortal: el daño se ve, pero no le baja la vida  (I)", () => immortal = !immortal, Broad); forever.caption = () => immortal ? "Inmortal" : "Mortal"; forever.lit = () => immortal;
        var jet = bar.Add(Toolbar.Icon("............/...######.../...#++++#.../...#++++#.../...#++++#.../...#++++#.../...######.../....#..#..../....#..#..../....+..+..../....+..+..../............"), "Jetpack de plasma infinito: no gasta el tanque  (N)", () => endless = !endless, Broad); jet.caption = () => endless ? "Jetpack infinito" : "Jetpack limitado"; jet.lit = () => endless;
        bar.Head("Criaturas");
        var prey = bar.Add(Toolbar.Icon("............/....####..../..##....##../.#...##...#./.#...##...#./#..######..#/#..######..#/.#...##...#./.#...##...#./..##....##../....####..../............"), "Si te atacan a vos, o solo entre ellas  (O)", () => hunted = !hunted, Broad); prey.caption = () => hunted ? "Te atacan" : "Te ignoran"; prey.lit = () => hunted;
        var folk = bar.Add(Toolbar.Icon("............/............/..##....##../.####..####./.####..####./..##....##../.####..####./######.#####/######.#####/############/............/............"), "Criaturas en las cuevas al reiniciar la sala", () => populated = !populated, Broad); folk.caption = () => populated ? "Cuevas pobladas" : "Cuevas vacías"; folk.lit = () => populated;
        bar.Head("Qué se ve");
        var night = bar.Add(Toolbar.Icon("............/......#...../.....#....../....##....../...###....../...###....../...####...../...######..#/....#######./.....#####../............/............"), "Oscuridad: se ve lo que mirás y lo que ya exploraste  (Y)", () => dark = !dark, Broad); night.caption = () => dark ? "A oscuras" : "Todo a la vista"; night.lit = () => dark;
        var pulse = bar.Add(Toolbar.Icon("............/............/############/#++++++++++#/#++++++....#/#++++++....#/#++++++....#/#++++++++++#/############/............/............/............"), "Ver la vida de los objetos y las criaturas  (Q)", () => vitals = !vitals, Broad); pulse.caption = () => "Barras de vida"; pulse.lit = () => vitals;
        var net = bar.Add(Toolbar.Icon("............/..#..#..#.../..#..#..#.../###########./..#..#..#.../..#..#..#.../###########./..#..#..#.../..#..#..#.../###########./..#..#..#.../............"), "Grilla: una línea cada 10 celdas, más marcada cada 50  (X)", () => lines = !lines, Broad); net.caption = () => "Grilla"; net.lit = () => lines;
        var whole = bar.Add(Toolbar.Icon("............/####....####/#..........#/#..........#/#...####...#/....#++#..../....#++#..../#...####...#/#..........#/#..........#/####....####/............"), "Ver el doble de sala, o de cerca  (Z)", () => far = !far, Broad); whole.caption = () => "Ver más lejos"; whole.lit = () => far;
        var back = bar.Add(Toolbar.Icon("............/############/#..........#/#.+......#.#/#.....+....#/#..#.......#/#...++....+#/#..++++..++#/#.+++++++++#/#++++++++++#/############/............"), "Cambiar el fondo. No afecta el juego  (F, clic derecho: el anterior)", () => Behind(1), Broad); back.caption = () => Backdrop.All[Backdrop.Chosen].name; back.lit = () => Backdrop.Shows; back.right = () => Behind(-1);
        bar.Head("Volver a empezar");
        bar.Add(Toolbar.Icon("............/....#####.../...#.....#../..#.......#./..#........./..#......#../..#.....###./..#....#####/...#.....#../....#####.../............/............"), "Reiniciar la sala  (C)", Reset, Broad).caption = () => "Reiniciar la sala";
        bar.Close();

        // the tools, at the right end
        bar.Right(6 + 32 * 3 + 104 + 100 + 5 * 6 + 104);
        var kind = bar.Add(Toolbar.Icon("............/............/....####..../...#++++#.../..#++++++#../..#++++++#../..#++++++#../..#++++++#../...#++++#.../....####..../............/............"), "Los sólidos: terreno fijo u objeto suelto  (T)", () => loose = !loose, 100); kind.caption = () => loose ? "Objeto" : "Terreno"; kind.lit = () => loose && Solid(brush); kind.dim = () => !Solid(brush);
        var hand = bar.Add(Toolbar.Icon("....##....../....##.##.../....##.##.##/.##.##.##.##/.##.##.##.##/.##.########/.##########+/..#########+/..#########+/...#######+./...######+../............"), "Mano: arrastrar y lanzar objetos  (H)", () => Take(tool == Tool.Hand ? Tool.Draw : Tool.Hand)); hand.lit = () => tool == Tool.Hand;
        var rubber = bar.Add(Toolbar.Icon("............/.......###../......#####./.....#######/....########/...#######+./..+######+../.+++####+.../.++++##+..../..++++....../...++......./............"), "Goma: borra y corta  (E, o clic derecho)", () => Take(tool == Tool.Eraser ? Tool.Draw : Tool.Eraser)); rubber.lit = () => tool == Tool.Eraser;
        var ruler = bar.Add(Toolbar.Icon("............/............/............/############/#+#+#+#+#+##/#+#+#+#+#+##/#++++#++++##/############/............/............/............/............"), "Regla: mantené el clic y arrastrá para medir en celdas  (R)", () => Take(tool == Tool.Ruler ? Tool.Draw : Tool.Ruler)); ruler.lit = () => tool == Tool.Ruler;
        var trash = bar.Add(Toolbar.Icon(".....##...../..########../............/..########../..#+#++#+#../..#+#++#+#../..#+#++#+#../..#+#++#+#../..#+#++#+#../..#+#++#+#../...######.../............"), "Borrar  (clic derecho: cambia qué)", Wipe, 104); trash.right = () => clean = (Clean)(((int)clean + 1) % 3); trash.caption = () => clean == Clean.Objects ? "Objetos" : clean == Clean.Material ? "Material" : "Todo";
        bar.Hand(Mat.Rock, Mat.Sand, Mat.Water, Mat.Oil, Mat.Wood, Mat.Lava, Mat.Fire, Mat.Acid, Mat.Gunpowder, Mat.Ice);
    }

    // ---- what the panel tells of each thing: the first line is what kind of thing it is
    static readonly string[] Heats = { "con cualquier llama", "con lava o metal derretido", "con termita", "solo con plasma" };
    static List<(string, string)> Facts(Mat mat)
    {
        var m = Core.Material.All[(int)mat]; var all = new List<(string, string)>(); void Is(string what, string is_) => all.Add((what, is_)); string Low(Mat o) => Core.Material.All[(int)o].name;
        Is("", m.kind switch { Kind.Static => "Sólido", Kind.Liquid => "Líquido", Kind.Powder => "Polvo", Kind.Gas => "Gas", _ => "Energía" }); if (m.kind == Kind.Energy) { if (m.harm > 0) Is("Daño al tocarlo", m.harm + " por segundo"); if (m.shines != 0) Is("Luz", "propia"); return all; }
        var water = Core.Material.All[(int)Mat.Water]; if (m.kind != Kind.Gas) Is("Peso", m.density.ToString("0.#") + (m.kind == Kind.Liquid && mat != Mat.Water || m.kind == Kind.Static ? m.density < water.density ? ", flota en agua" : m.density > water.density ? ", se hunde en agua" : "" : ""));
        if (m.kind == Kind.Static) Is("Dureza", m.tough + (m.tough > 10 ? ", casi nada lo rompe" : m.tough > 7 ? ", lo rompe un disparo fuerte" : ", lo rompe cualquier disparo")); if (m.snaps > 0) Is("Golpes", "es frágil"); if (m.kind == Kind.Liquid) Is("Fluidez", m.viscosity < .1f ? "corre como el agua" : m.viscosity < .4f ? "espeso" : "muy espeso");
        Is("Fuego", m.burns > 0 ? "arde" : "no arde"); if (m.melts != Mat.Air) Is("Se derrite", Heats[Mathf.Clamp(m.melting, 0, 3)] + ": " + Low(m.melts)); if (m.sets != Mat.Air) Is("Al enfriarse", Low(m.sets)); if (m.resists > 0) Is("Electricidad", "la conduce"); if (m.kind == Kind.Static || m.kind == Kind.Powder) Is("Ácido", m.eaten > 0 ? "lo corroe" : "lo resiste");
        if (m.harm > 0) Is("Daño al tocarlo", m.harm + " por segundo"); if (m.magnetic) Is("Imán", "lo atrae"); if (m.mirror) Is("Láser", "lo refleja"); if (m.shines != 0) Is("Luz", "propia"); if (m.kind == Kind.Static && m.loosens != Mat.Air) Is("Al romperse", Low(m.loosens)); return all;
    }
    static List<(string, string)> Facts(Prop p)
    {
        var all = new List<(string, string)> { ("", p.Lamp ? "Luz" : p.still ? "Blanco para probar" : "Objeto") }; if (p.still) { all.Add(("Vida", "no se rompe")); return all; } all.Add(("Material", Core.Material.All[(int)p.mat].name)); if (p.life > 0) all.Add(("Vida", p.life.ToString())); if (p.holds != Mat.Air) all.Add(("Adentro", Core.Material.All[(int)p.holds].name)); if (p.item != null) all.Add(("Se lleva", "en la mochila")); return all;
    }
    static List<(string, string)> Facts(ActorType t)
    {
        var all = new List<(string, string)> { ("", ActorType.Sides[(int)t.side] + ", nivel " + t.level), ("Vida", t.life.ToString()), ("Anda", (t.gait switch { Gait.Walks => "a pie", Gait.Crawls => "por paredes y techos", Gait.Flies => "volando", _ => "fijo" }) + (t.speed > 0 ? ", " + t.speed + " celdas/s" : "")) }; void Is(string what, string is_) => all.Add((what, is_));
        if (t.bite > 0 && !t.Fires || t.bite > 9) Is("Golpe", t.bite.ToString()); if (t.Fires) Is("Dispara", (t.shot.harm + t.shot.splash) + (t.salvo > 1 ? " × " + t.salvo : "") + ", a " + t.range + " celdas"); if (t.blast > 0) Is("Explota", t.blast + " celdas de radio"); if (t.shock > 0) Is("Descarga", "a " + t.shock + " celdas"); if (t.spills != Mat.Air) Is("Al morir suelta", Core.Material.All[(int)t.spills].name);
        if (t.digs) Is("Terreno", "lo cava"); if (t.proof != Proof.None) { var o = new List<string>(); if ((t.proof & Proof.Heat) != 0) o.Add("fuego"); if ((t.proof & Proof.Acid) != 0) o.Add("ácido"); if ((t.proof & Proof.Shock) != 0) o.Add("electricidad"); if ((t.proof & Proof.Cold) != 0) o.Add("frío"); Is("Resiste", string.Join(", ", o)); } var foes = new List<string>(); foreach (Faction f in System.Enum.GetValues(typeof(Faction))) if (ActorType.Foes(t.side, f)) foes.Add(ActorType.Sides[(int)f]); Is("Pelea con", t.wary ? "quien la moleste" : foes.Count > 4 ? "todos los demás" : string.Join(", ", foes)); return all;
    }

    void Behind(int by) { Backdrop.Chosen += by; if (!SelfTest.Wanted) { Options.now.backdrop = Backdrop.Chosen; Options.Keep(); } drawn = false; }

    // what there is in a cell, for the label in the corner; null when it is air
    public string Named(int x, int y)
    {
        if (actors.At(new Vector2(x, y), 2) is Actor a) return a.type.name + "   (" + ActorType.Sides[(int)a.type.side] + ", nivel " + a.type.level + ")   vida " + Mathf.CeilToInt(a.life) + " / " + a.type.life;
        var m = grid.In(x, y) ? grid.Get(x, y) : Mat.Air;
        if (m == Mat.Air) return null;
        var body = bodies.Holding(x, y); var prop = body?.prop;
        if (prop != null && prop.still) return prop.name + "  (inmortal)";
        if (prop != null && !body.dead) return prop.name + " de " + Core.Material.All[(int)m].name + "  (objeto)" + (body.barrel != null ? "   vida " + body.barrel.life + "%" : prop.life > 0 ? "   chatarra" : "");
        if (m == Mat.Alloy || m == Mat.Slag || m == Mat.SlagDust) return NameOf(m) + Mixed(x, y);
        return NameOf(m) + (Solid(m) && m != Mat.Actor ? grid.Holds(x, y) ? "  (objeto)" : "  (terreno)" : "");
    }

    // the colour of a metal when it is molten
    static Color32 Molten(byte metal) => metal == (byte)Mat.Coal ? new Color32(70, 48, 44, 255) : tones[(int)Core.Material.All[metal].melts << 8 | 128];

    // what a pool of alloy or a piece of slag is made of, the most first, and what comes of it as it is
    readonly int[] parts = new int[Core.Material.All.Length];
    public string Mixed(int x, int y)
    {
        int all = grid.Contents(x, y, parts, out int left); if (all == 0) return "";
        var found = new List<int>(); for (int k = 1; k < parts.Length; k++) if (parts[k] > 0) found.Add(k); found.Sort((a, b) => parts[b].CompareTo(parts[a]));
        string s = ""; for (int n = 0; n < found.Count; n++) { float share = parts[found[n]] * 100f / all; s += (n == 0 ? "   " : "  +  ") + Core.Material.All[found[n]].name + " " + (share < 10 ? share.ToString("0.0") : share.ToString("0")) + "%"; }
        s += "   →  " + Core.Material.All[(int)Alloy.Judge(parts, all)].name; return grid.Get(x, y) != Mat.Alloy ? s : left > 0 ? s + ", en " + Mathf.CeilToInt(left / 60f) + " s" : s + "  (caliente)";
    }

    // ...what the pointer is on: a swatch of the bar, or else the room
    string Pointed()
    {
        if (bar.Covers(Pointer)) { var b = bar.Under(Pointer); return b != null && b.mat != Mat.Air ? NameOf(b.mat) : null; }
        var cell = MouseCell(); if (!Tells(Mathf.FloorToInt(cell.x), Mathf.FloorToInt(cell.y))) return null;
        return Named(Mathf.FloorToInt(cell.x), Mathf.FloorToInt(cell.y));
    }

    public void Take(Tool t) { Finish(); tool = t; measured = null; }

    // the button: every object; or all there is of the material chosen, terrain and objects; or everything but the floor and walls
    public void Wipe()
    {
        Finish();
        foreach (var b in new List<Bodies.Body>(bodies.list)) if (clean != Clean.Material || b.mat == brush) bodies.Remove(b);
        if (clean != Clean.Material) actors.Forget(a => true);
        if (clean == Clean.Objects) return;
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                var there = grid.Get(x, y);
                bool room = x < 4 || x >= W - 4 || y < 12;
                if (clean == Clean.Material ? there == brush && !(room && there == Mat.Rock) : there != Mat.Air && there != Mat.Actor && !(room && there == Mat.Rock)) grid.Set(x, y, Mat.Air);
            }
    }

    // one step of 1/60 s: the player first, then the objects and Box2D, then the grid
    public bool zoned;                               // the self-test too goes by zones: it does not, but where it says so
    public void Step(int walk = 0, bool swim = false, bool dive = false)
    {
        drawn = false;
        if (!SelfTest.Wanted || zoned) { if (Options.now.everywhere && Options.now.debug || eye == null) grid.Everywhere(); else { float w = Mathf.Max(WideView * 1.5f, Screen.width * .5f / View().scale + 128), h = Mathf.Max(HighView * 1.5f, Screen.height * .5f / View().scale + 128); grid.Focus((int)(player.X - w), (int)(player.Y - h), (int)(player.X + w), (int)(player.Y + h)); } }
        Attend(ref walk, ref swim, ref dive); player.Immortal = immortal; player.Endless = endless; player.Vigor = vigor; player.Ends = level != null; if (level != null && !player.Dead) run.steps++; Over(); var from = new Vector2(player.X, player.Y);
        player.Step(walk, jumped, swim, dive); Went(from);
        jumped = false;
        for (int k = 0; k < Mathf.Min(3, player.Taken.Count); k++) { var (x, y) = player.Taken[Random.Range(0, player.Taken.Count)]; exhaust.Spark(new Vector2(x + .5f, y + .5f), new Color(1, .85f, .3f), new Color(.7f, .4f, .05f)); }
        exhaust.Step(grid, player, figure.Facing);
        actors.Step(); Bettered(); Stained(); Shoot();
        bodies.Step(player.Dead ? null : player);
        bodies.Show(exhaust);
        if (player.Took > 0) { Repay(player.Took); var he = player; bodies.harms.Add(he, he.Took, () => he.Dead ? (Vector2?)null : new Vector2(he.X + Player.Wide * .5f, he.Y + Player.Tall * (1 - .6f * figure.Lying))); he.Took = 0; }
        bodies.harms.Step();
        grid.Step(); Waves();
        Decorate(); Booms(); bolts.Step(grid, player, glow.loaded);
        if (player.Dead && !gone) actors.Fell(player.Vx, player.Vy, (int)Mathf.Sign(figure.Facing)); gone = player.Dead;
        Keep(); Along();
        if (!SelfTest.Wanted) Hear();
    }

    // what the game is tried with (to draw, the keys that change the rules, the catalogue): in the room for that, and in a level only with the debug mode on
    internal bool Tools => level == null || Options.now.debug;
    void Update()
    {
        if (SelfTest.Wanted) return;
        var at = Pointer;
        if (front.page == Front.Page.None) Report.Frame(Time.deltaTime);
        if (!armed && bar.open >= 0 && front.page == Front.Page.None && Input.GetKeyDown(KeyCode.Escape)) { bar.open = -1; return; }      // (first the panel closes)
        if (front.Update(at)) { pressed = erasing = firing = false; left = right = true; return; }      // (a button still down when it closes does nothing in the room)
        settled = -1;
        if ((unsaved += Time.deltaTime) > 120) { unsaved = 0; Save(false); }
        var cell = MouseCell();
        bar.bare = !Tools; if (!Tools ? !armed : Input.GetKeyDown(KeyCode.LeftControl) || Input.GetKeyDown(KeyCode.RightControl)) Arm(); bar.bare = !Tools;
        if (Input.GetKeyDown(KeyCode.Tab)) { if (!armed) Arm(); menu.open = !menu.open; menu.dragged = null; }
        // the numbers and the wheel choose what he holds when he shoots, and a material or the size of the brush when it draws
        int wheel = Input.mouseScrollDelta.y == 0 ? 0 : (int)Mathf.Sign(Input.mouseScrollDelta.y);
        if (armed)
        {
            // (over a part of the open menu, the number of the weapon in his hands puts it in there)
            for (int k = 0; k < arms.Length + pack.items.Length; k++) if (Input.GetKeyDown(KeyCode.Alpha1 + k) && !(menu.open && k == held && menu.Fit(at))) held = k;
            Turn(-wheel);
            if (Input.GetKeyDown(KeyCode.E) && !AtPortal && AtPod < 0 && !AtIdol && !Inside) Pick();
        }
        else
        {
            for (int k = 0; k < 10; k++) if (Input.GetKeyDown(k == 9 ? KeyCode.Alpha0 : KeyCode.Alpha1 + k)) bar.Number(k, at);
            for (int k = 0; k < 8; k++) if (Input.GetKeyDown(KeyCode.F1 + k)) bar.open = bar.open == k ? -1 : k;
            if (Input.GetKeyDown(KeyCode.T)) loose = !loose;
            if (Input.GetKeyDown(KeyCode.R)) Take(tool == Tool.Ruler ? Tool.Draw : Tool.Ruler);
            if (Input.GetKeyDown(KeyCode.H)) Take(tool == Tool.Hand ? Tool.Draw : Tool.Hand);
            if (Input.GetKeyDown(KeyCode.E) && !AtPortal && AtPod < 0 && !AtIdol && !Inside) Take(tool == Tool.Eraser ? Tool.Draw : Tool.Eraser);
            if (!bar.Covers(at)) radius = Mathf.Clamp(radius + wheel * 4, 1, 61);
        }
        target = cell; Click(at, Input.GetMouseButton(0), Input.GetMouseButton(1));
        if (Tools)
        {
            if (Input.GetKeyDown(KeyCode.I)) immortal = !immortal;
            if (Input.GetKeyDown(KeyCode.N)) endless = !endless;
            if (Input.GetKeyDown(KeyCode.O)) hunted = !hunted;
            if (Input.GetKeyDown(KeyCode.Y)) dark = !dark;
            if (Input.GetKeyDown(KeyCode.X)) lines = !lines;
            if (Input.GetKeyDown(KeyCode.F)) Behind(1);
            if (Input.GetKeyDown(KeyCode.B) && Free(cell)) { if (Solid(brush) && brush != Mat.Wood) DropBox(cell, brush); else bodies.Drop(cell, Prop.Crate); }
            if (Input.GetKeyDown(KeyCode.C) && !Ended) Again();
            if (Input.GetKeyDown(KeyCode.G) && !Ended) player.MoveTo(Mathf.Clamp((int)cell.x - Player.Wide / 2, 4, W - 4 - Player.Wide), Mathf.Clamp((int)cell.y, 12, H - Player.Tall));
        }
        if (Input.GetKeyDown(KeyCode.Q)) vitals = !vitals;
        if (Input.GetKeyDown(KeyCode.F9)) { Options.now.panel = !Options.now.panel; Options.Keep(); }
        if (Input.GetKeyDown(KeyCode.M)) mapped = !mapped; if (Input.GetKeyDown(KeyCode.E) && AtPod >= 0) Climb(AtPod); if (Input.GetKeyDown(KeyCode.E) && AtIdol) Offer(); if (Input.GetKeyDown(KeyCode.E) && AtPortal && !Inside) { Cross(); return; }
        if (Input.GetKeyDown(KeyCode.F10)) { Options.now.debug = !Options.now.debug; Options.Keep(); }
        if (Input.GetKeyDown(KeyCode.Z)) far = !far;
        int walk = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1 : 0) - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1 : 0);
        jumped |= Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow);
        bool swim = Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
        bool dive = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);

        clock = Mathf.Min(clock + Time.deltaTime, 3f / 60);
        while (clock >= 1f / 60)
        {
            clock -= 1f / 60;
            // once a step, not once a frame, or a faster screen would pour more
            straight = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            if (armed) { } else if (erasing) Use(cell, Tool.Eraser); else if (pressed) Use(cell, tool);
            double from = Meter.Now; Step(walk, swim, dive); Meter.Stepped(from);
        }
        if (!pressed && !erasing) Finish();
    }
    internal bool pressed, erasing;                           // a button went down in the room, not on the bar nor the menu, and is still down
    bool left, right;                                // the buttons, as they were the last time

    // what the buttons of the mouse do where the pointer is: the bar first, then the menu, then the weapon in his hands
    public void Click(Vector2 at, bool leftDown, bool rightDown)
    {
        bool onBar = bar.Covers(at), goes = leftDown && !left, clears = rightDown && !right, up = left && !leftDown; (left, right) = (leftDown, rightDown);
        if ((goes || clears) && !onBar) bar.open = -1; if (goes) pressed = !onBar && !menu.open; if (clears) erasing = !onBar;
        pressed &= leftDown; erasing &= rightDown;
        if (onBar) { var b = bar.Under(at); if (goes) b?.left?.Invoke(); if (clears) b?.right?.Invoke(); }
        else if (armed && menu.open) { if (goes) menu.Press(at); if (clears) menu.Empty(at); }
        else if (armed && clears) Throw();
        if (armed && up) menu.Release(at);
        firing = armed && pressed && !menu.open;
    }

    // With Shift held a stroke is straight: along the way it sets out, level, upright or aslant, until Shift or the button is let go
    public bool straight;                            // Shift is down
    Vector2? anchor; Vector2 along;                  // where the straight part began, and its way: zero until it is clear which
    Vector2 Straight(Vector2 cell)
    {
        anchor ??= last ?? cell;
        var gone = cell - anchor.Value;
        if (along == Vector2.zero)
        {
            if (gone.magnitude < 5) return anchor.Value;
            float eighth = Mathf.Round(Mathf.Atan2(gone.y, gone.x) / (Mathf.PI / 4)) * Mathf.PI / 4;
            along = new Vector2(Mathf.Cos(eighth), Mathf.Sin(eighth));
        }
        return anchor.Value + along * Vector2.Dot(gone, along);
    }

    // one step of a tool with the button down at `cell`. A fast stroke is filled in from where it was the step before
    public void Use(Vector2 cell, Tool with)
    {
        if (with == Tool.Hand) { Drag(cell); return; }
        if (with == Tool.Ruler)
        {
            var here = new Vector2Int(Mathf.Clamp(Mathf.FloorToInt(cell.x), 0, W - 1), Mathf.Clamp(Mathf.FloorToInt(cell.y), 0, H - 1));
            measured = (last == null || measured == null ? here : measured.Value.from, here);
            last = cell; return;
        }
        if (with == Tool.Place) { if (last == null && Free(cell)) { if (summon != null) actors.Add(summon, cell); else Put(cell, placing); } last = cell; return; }      // one for each click, in the room
        if (straight) cell = Straight(cell); else (anchor, along) = (null, Vector2.zero);
        var from = last ?? cell;
        int hops = Mathf.Max(1, Mathf.CeilToInt((cell - from).magnitude / Mathf.Max(1, Mathf.Min(radius * .5f, 2 * Mathf.Sqrt(radius)))));
        for (int i = 1; i <= hops; i++)
        {
            var at = Vector2.Lerp(from, cell, (float)i / hops);
            if (with == Tool.Eraser) Paint(at, Mat.Air, 1);
            else if (loose && Solid(brush)) Sketch(at);
            else Paint(at, brush, Solid(brush) ? 1f : .35f);
        }
        if (with == Tool.Eraser) { bodies.Cut(cell, radius, from: from); actors.Forget(a => a.Off(cell) < radius); }
        last = cell;
    }

    // inside the terrain an object would be stuck for good, and not be seen
    bool Free(Vector2 cell) { int x = Mathf.FloorToInt(cell.x), y = Mathf.FloorToInt(cell.y); return grid.In(x, y) && (grid.KindAt(x, y) != Kind.Static || grid.Holds(x, y) || grid.Get(x, y) == Mat.Actor); }

    // a ready-made object where it is asked for. One that never moves would shut him in: he steps out of its way, to the side there is room
    public Bodies.Body Put(Vector2 cell, Prop prop)
    {
        if (prop.Lamp) return bodies.Hang(cell, prop);
        var b = bodies.Drop(cell, prop); int half = b.shape.W / 2 + 1, left = (int)cell.x - half - Player.Wide, right = (int)cell.x + half + 1;
        if (!prop.still || player.Cx + Player.Wide < cell.x - half || player.Cx > cell.x + half || player.Cy > cell.y + b.shape.H / 2 + 1 || player.Cy + Player.Tall < cell.y - b.shape.H / 2 - 1) return b;
        bool Room(int x) { for (int y = player.Cy; y < player.Cy + Player.Tall; y++) for (int k = 0; k < Player.Wide; k++) if (Shots.Stops(grid, x + k, y)) return false; return true; }
        player.MoveTo(Room(left) ? left : right, player.Cy);
        return b;
    }

    // what the ruler says, both ends counted: wide and high, and straight from one to the other; null when it measures nothing
    public string Measure()
    {
        if (measured == null) return null;
        var d = measured.Value.to - measured.Value.from; int w = Mathf.Abs(d.x) + 1, h = Mathf.Abs(d.y) + 1;
        return w + " × " + h + "  ·  " + Mathf.RoundToInt(Mathf.Sqrt(w * w + h * h)) + (w * h == 1 ? " celda" : " celdas");
    }

    // the button is up: what was drawn as an object comes to life, and what the hand held goes on as it was moving
    public void Finish()
    {
        last = null; grabbed = null; anchor = null; along = Vector2.zero;
        if (sketch.Count == 0) return;
        bodies.Adopt(sketch, sketched);
        sketch.Clear();
    }

    void Sketch(Vector2 at)
    {
        sketched = brush;
        int cx = Mathf.FloorToInt(at.x), cy = Mathf.FloorToInt(at.y);
        for (int y = -radius; y <= radius; y++)
            for (int x = -radius; x <= radius; x++)
            {
                var c = (cx + x, cy + y);
                if (x * x + y * y > radius * (radius + 1) || !grid.In(cx + x, cy + y) || sketch.ContainsKey(c) || grid.KindAt(cx + x, cy + y) == Kind.Static) continue;
                sketch[c] = Skin.Has((int)brush) ? Skin.At((int)brush, cx + x, cy + y) : (byte)Random.Range(0, 256);
            }
    }

    // the hand pulls the point it took towards the pointer
    void Drag(Vector2 cell)
    {
        if (last == null)
        {
            grabbed = bodies.Holding(Mathf.FloorToInt(cell.x), Mathf.FloorToInt(cell.y));
            if (grabbed != null) { bodies.Loosen(grabbed); grip = grabbed.physics.GetLocalPoint(cell / CellsPerMetre); }
        }
        last = cell;
        if (grabbed == null || !bodies.list.Contains(grabbed)) return;           // nothing there, or it broke
        var held = grabbed.physics.GetWorldPoint(grip);
        grabbed.physics.linearVelocity = Vector2.ClampMagnitude((cell / CellsPerMetre - held) * 12, 25);
        grabbed.physics.angularVelocity *= .9f;
        grabbed.physics.awake = true;
    }

    // a round brush; thin matter is sprinkled, so it pours
    public void Paint(Vector2 at, Mat m, float density)
    {
        int cx = Mathf.FloorToInt(at.x), cy = Mathf.FloorToInt(at.y);
        for (int y = -radius; y <= radius; y++)
            for (int x = -radius; x <= radius; x++)
            {
                if (x * x + y * y > radius * (radius + 1) || Random.value > density) continue;
                var there = grid.Get(cx + x, cy + y);
                if (m == Mat.Air ? there != Mat.Air && there != Mat.Actor : there == Mat.Air) grid.Set(cx + x, cy + y, m);
                else if (m == Mat.Fire) grid.Ignite(cx + x, cy + y);          // the torch lights what it touches
                else if (m == Mat.Spark) grid.Electrify(cx + x, cy + y);
                else if (m == Mat.Frost) grid.Chill(cx + x, cy + y);
                else if (m == Mat.Plasma) grid.Sear(cx + x, cy + y);
                else if (m == Mat.Radiation) grid.Irradiate(cx + x, cy + y);
                if (m == Mat.Air) grid.Wake(cx + x, cy + y);
            }
    }

    public bool far;                                 // twice as much of the room, smaller
    Vector2? eye;                                    // the cell in the middle of the window; null: go straight to him

    // he is kept in the middle, softly, but the window never looks past the walls
    public void Follow(float dt)
    {
        var he = HeAt() + new Vector2(Player.Wide * .5f, Player.Tall * .5f);
        eye = eye == null ? he : Vector2.Lerp(eye.Value, he, 1 - Mathf.Exp(-7 * dt));
    }

    // Where he is seen: between where he was before the last step and where he is after it, as far as the clock has gone on since, and not by whole cells.
    // A step up on the ground is gone up little by little
    Vector2 before, after; float lift; bool walked;
    void Went(Vector2 from) { before = from; after = new Vector2(player.X, player.Y); bool far_ = (after - before).magnitude > 12; if (far_) before = after; lift *= .72f; if (!far_ && walked && player.Grounded && Mathf.Abs(after.y - before.y) > .5f) { lift += after.y - before.y; before.y = after.y; } walked = player.Grounded; }
    public Vector2 HeAt() { var now = new Vector2(player.X, player.Y); return SelfTest.Wanted || (now - after).magnitude > .01f ? now : Vector2.Lerp(before, after, clock * 60) - new Vector2(0, lift); }

    // where the top left of the room is in the window, and how many pixels a cell is: whole ones
    public (float x, float y, int scale) View() { var (x, y, scale) = Seen(); return (Mathf.Round(x), Mathf.Round(y), scale); }
    // the same, not to whole pixels: what goes along with the view, as he does, is placed by it, or it would shake against the ground
    (float x, float y, int scale) Seen()
    {
        int scale = far ? Mathf.Max(1, Mathf.Min(Screen.width / W, Screen.height / H)) : Mathf.Max(1, Mathf.Min(Screen.width / WideView, Screen.height / HighView));
        // along each side: in the middle when all of it fits, or else about him
        float Along(int window, int room, float middle) => room <= window ? (window - room) / 2 : -Mathf.Clamp(middle - window * .5f, 0, room - window);
        var at = eye ?? new Vector2(W, H) * .5f;
        return (Along(Screen.width, W * scale, at.x * scale), Along(Screen.height, H * scale, (H - at.y) * scale), scale);
    }

    // the columns of the room that the window shows, and some more; for the self-test, all
    (int from, int to) Shown()
    {
        if (H <= 484 && (SelfTest.Wanted || far) || eye == null) return (0, W);
        var (x, _, scale) = View();
        return (Mathf.Clamp((int)(-x / scale) - 40, 0, W), Mathf.Clamp((int)((Screen.width - x) / scale) + 40, 0, W));
    }

    (int low, int top) Rows()
    {
        if (H <= 484 && (SelfTest.Wanted || far) || eye == null) return (0, H);
        var (_, y, scale) = View();
        return (Mathf.Clamp((int)(H - (Screen.height - y) / scale) - 40, 0, H), Mathf.Clamp((int)(H + y / scale) + 40, 0, H));
    }

    // the cells whose light is worked out: nine windows, the one shown in the middle, as far as there is room; for the self-test, all
    (int x0, int y0, int x1, int y1) About()
    {
        if (H <= 484 && (SelfTest.Wanted || far) || eye == null) return (0, 0, W, H);
        var (x, y, scale) = View(); int wide = Screen.width / scale + 1, high = Screen.height / scale + 1, left = Mathf.FloorToInt(-x / scale), low = Mathf.FloorToInt(H - (Screen.height - y) / scale);
        if (far) return (Mathf.Clamp(left, 0, W), Mathf.Clamp(low, 0, H), Mathf.Clamp(left + wide, 0, W), Mathf.Clamp(low + high, 0, H));      // (it is twice as much already)
        return (Mathf.Clamp(left - wide, 0, W), Mathf.Clamp(low - high, 0, H), Mathf.Clamp(left + 2 * wide, 0, W), Mathf.Clamp(low + 2 * high, 0, H));
    }

    internal Vector2 MouseCell()
    {
        var (x, y, scale) = View();
        var at = Pointer;
        return new Vector2((at.x - x) / scale, H - (at.y - y) / scale);
    }
    // the mouse from the top left of the window, as the GUI counts
    Vector2 Pointer => pointer ?? new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);

    // every material in every tone, worked out once
    public static Color32[] tones;

    public static Color32 Colour(byte mat, byte shade)
    {
        var m = Core.Material.All[mat]; if (Skin.Has(mat)) return m.kind == Kind.Gas ? Color32.Lerp(Colour(0, 128), Skin.Colour(mat, shade), m.hides) : Skin.Colour(mat, shade);
        int tone = m.grain == 0 ? 0 : shade % m.grain - m.grain / 2;
        var c = new Color32((byte)Mathf.Clamp((int)(m.color >> 16) + tone, 0, 255), (byte)Mathf.Clamp((int)(m.color >> 8 & 255) + tone, 0, 255),
            (byte)Mathf.Clamp((int)(m.color & 255) + tone, 0, 255), 255);
        if (Skin.Grains(mat, shade) is Color32 grain) return grain;
        return m.kind == Kind.Gas ? Color32.Lerp(Colour(0, shade), c, m.hides) : c;      // the air behind it is seen through
    }

    // a solid is lit along its top and dark along its foot, where it ends or meets another thing
    Color32 Edge(int i, int x, int y, Color32 c)
    {
        byte m = grid.mat[i]; bool held = grid.held[i];
        // well inside, as most are
        if (x > 0 && y > 0 && x < W - 1 && y < H - 2 && Same(i + W) && Same(i - W) && Same(i + 2 * W) && Same(i + 1) && Same(i - 1)) return c;
        bool Same(int j) => grid.mat[j] == m && grid.held[j] == held;
        bool Ends(int u, int v) { if (!grid.In(u, v)) return false; int j = v * W + u; return grid.mat[j] != m || grid.held[j] != held; }
        if (Ends(x, y + 1)) return Color32.Lerp(c, new Color32(196, 200, 196, 255), .2f);
        if (Ends(x, y - 1)) return Color32.Lerp(c, new Color32(2, 2, 4, 255), .55f);
        if (Ends(x, y + 2)) return Color32.Lerp(c, new Color32(196, 200, 196, 255), .07f);
        if (Ends(x + 1, y)) return Color32.Lerp(c, new Color32(2, 2, 4, 255), .36f);
        if (Ends(x - 1, y)) return Color32.Lerp(c, new Color32(196, 200, 196, 255), .08f);
        return c;
    }

    // a crystal, the fuller the brighter: every tone of it by as much, so that its points are still told apart
    static Color32 Lit(Color32 c, float full)
    {
        float by = 1 + .75f * full;
        return new Color32((byte)Mathf.Min(255, c.r * by + 10 * full), (byte)Mathf.Min(255, c.g * by + 8 * full), (byte)Mathf.Min(255, c.b * by * .92f + 14 * full), 255);
    }

    // the top of a liquid catches the light, in broken strokes that shift slowly: more on water, which is clear
    Color32 Surface(int i, int x, Color32 c)
    {
        byte above = grid.mat[i + W], m = grid.mat[i];
        if (above == m || grid.mat[i - W] != m || Core.Material.All[above].kind == Kind.Liquid || Core.Material.All[above].kind == Kind.Static) return c;      // (nor under his feet: he stands in it, it is no surface)
        bool clear = m == (byte)Mat.Water || m == (byte)Mat.Brine;
        uint h = ((uint)(x >> 2) * 2654435761u ^ (uint)(frames >> 5) * 2246822519u) * 3266489917u;
        return Color32.Lerp(c, new Color32(150, 168, 164, 255), (h >> 28 < 5 ? .5f : .24f) * (clear ? 1 : .45f));
    }
    static readonly bool[] Hides = System.Array.ConvertAll(Core.Material.All, m => m.kind == Kind.Static || m.kind == Kind.Powder); static App() { Hides[(int)Mat.Actor] = false; }
    int rounds; const int Turns = 8;
    int frames;                                       // frames drawn, for the threads that paint

    public void Draw()
    {
        if (tones == null)
        {
            tones = new Color32[Core.Material.All.Length * 256];
            for (int i = 0; i < tones.Length; i++) tones[i] = Colour((byte)(i >> 8), (byte)i);
        }
        var (from, to) = Shown(); var (low, top) = Rows(); var (x0, y0, x1, y1) = About(); (from, low, to, top) = (from & ~1, low & ~1, Mathf.Min(W, to + 1 & ~1), Mathf.Min(H, top + 1 & ~1));      // (what he sees goes by twos: see Sight)
        // (out of the picture the light is worked out by turns, a side of it every other time, so that no picture takes much longer than another; and learnt a row in eight)
        bool whole = H <= 484; int round = ++rounds % Turns;
        const int B = Cells.Block; int bx0 = from / B, by0 = low / B, bx1 = (to + B - 1) / B, by1 = (top + B - 1) / B, left = bx0 * B, right = Mathf.Min(W, bx1 * B), foot = by0 * B, head = Mathf.Min(H, by1 * B);
        foreach (int i in owned) own[i] = 0; owned.Clear();
        foreach (var b in bodies.list) if (b.prop != null && b.x1 >= left && b.x0 < right) { byte sheet = b.prop.sheet > 0 ? b.prop.sheet : (byte)(b.prop.Lamp ? 2 : 1); foreach (var (cx, cy) in b.cells) if (cx >= left && cx < right) { own[cy * W + cx] = sheet; owned.Add(cy * W + cx); } }
        // by rows, on every core; so its flicker comes from a sum, not from the dice, which only one thread may throw
        frames = Time.frameCount;
        uint now = (uint)frames * 2654435761u;
        bool card = Card.on, backed = Backdrop.Shows, layered = H > 484 && Backdrop.Layered, holes = card && backed && layered; int rows = Mathf.Min(H, Card.Across(head - foot)), foot_ = Mathf.Min(foot, H - rows); pixels.Over(foot_, rows, W); if (backed && !holes) (behind ??= new Canvas(new Color32[0])).Over(foot_, rows, W); var air = tones[128];
        var (viewX, viewY, zoom) = View(); int sky = Mathf.FloorToInt(H - (Screen.height - viewY) / zoom), edge = Mathf.FloorToInt(-viewX / zoom); float shows = Screen.width / (float)zoom, step = shows > 900 ? 880 / shows : 1;
        var back = holes ? nothing : backed ? behind : null; bool Buried(int i, int n) { for (int end = i + n; i < end; i++) if (grid.held[i] || !Hides[grid.mat[i]]) return false; return true; }
        void Paint(int y, int from, int to)
        {
          // (in layers, only where the ground does not hide it, by stretches of a row)
          if (backed && !layered) Backdrop.Row(behind.all, y * W + from - behind.from, y, from, to - from, glow, H > 484 ? Ground - 56 : 0, sky, edge, step);
          else if (backed && !holes) for (int x = from; x < to;)
          {
              int begins = x; while (x < to && !Buried(y * W + x, Mathf.Min(32, to - x))) x += 32; int ends = Mathf.Min(x, to); x += 32;
              if (ends > begins) Backdrop.Row(behind.all, y * W + begins - behind.from, y, begins, ends - begins, glow, Ground, sky, edge, step);
          }
          for (int i = y * W + from, end = y * W + to; i < end; i++)
          {
            byte m = grid.mat[i];
            // (where somebody built, there is a wall behind)
            Color32 paper = default; if (level != null && own[i] == 0 && (m == 0 || Core.Material.All[m].kind == Kind.Gas) && Papered(i - y * W, y) is var wall && wall != Mat.Air && Skin.Has((int)wall)) { paper = tones[(int)wall << 8 | Skin.At((int)wall, i - y * W, y)]; paper = new Color32((byte)(paper.r * .33f), (byte)(paper.g * .33f), (byte)(paper.b * .35f), 255); if (m == 0 && grid.charge[i] == 0) { pixels[i] = paper; continue; } }
            if (m == 0 && own[i] == 0 && grid.charge[i] == 0) { pixels[i] = holes ? default : backed ? back[i] : tones[grid.shade[i]]; continue; }      // air: most of the room, and nothing below is for it
            float flicker = ((uint)i * 2246822519u ^ now) * 3266489917u / 4294967296f;
            pixels[i] = own[i] > 0 ? Prop.Sheet(own[i])[grid.shade[i]] : tones[m << 8 | (!Skin.Has(m) || grid.held[i] || Core.Material.All[m].kind == Kind.Powder ? grid.shade[i] : Core.Material.All[m].kind != Kind.Static ? Skin.Flow(m, i - y * W, y, frames) : Skin.At(m, i - y * W, y))];
            if (m == (byte)Mat.Alloy) pixels[i] = Color32.Lerp(pixels[i], Molten(grid.made[i]), .6f);      // what goes into it is seen in it, until it has stirred
            if (backed && own[i] == 0 && (m == 0 || Core.Material.All[m].kind == Kind.Gas))
            {
                // (the tone of a gas has the plain air behind it in it already: that goes, and this comes)
                float through = m == 0 ? 1 : 1 - Core.Material.All[m].hides; var c = pixels[i]; var b = paper.a > 0 ? paper : back[i]; if (m == 0) c = air;
                if (holes && paper.a == 0) pixels[i] = new Color32((byte)Mathf.Clamp(c.r - (int)(air.r * through), 0, 255), (byte)Mathf.Clamp(c.g - (int)(air.g * through), 0, 255), (byte)Mathf.Clamp(c.b - (int)(air.b * through), 0, 255), (byte)(255 * (1 - through) + .5f)); else
                pixels[i] = new Color32((byte)Mathf.Clamp(c.r + (int)((b.r - air.r) * through), 0, 255), (byte)Mathf.Clamp(c.g + (int)((b.g - air.g) * through), 0, 255), (byte)Mathf.Clamp(c.b + (int)((b.b - air.b) * through), 0, 255), 255);
            }
            bool liquid = grid.KindAt(i - y * W, y) == Kind.Liquid;
            if (Skin.Has(m) && Core.Material.All[m].kind == Kind.Static) pixels[i] = Edge(i, i - y * W, y, pixels[i]);
            else if (y > 0 && y < H - 1 && liquid) pixels[i] = Surface(i, i - y * W, pixels[i]);
            // red hot, and then orange
            if (grid.warmth[i] > 45 && Cells.Glowing(m)) { float t = grid.warmth[i]; pixels[i] = Color32.Lerp(pixels[i], Color32.Lerp(new Color32(150, 20, 8, 255), new Color32(255, 150, 40, 255), (t - 70) / 120), Mathf.Clamp01((t - 45) / 190)); }
            if (grid.life[i] != 0 && grid.OnFire(i)) pixels[i] = Color32.Lerp(pixels[i], new Color32(255, 140, 30, 255), .4f + .6f * flicker);      // glowing embers
            if (grid.mat[i] == (byte)Mat.Cement) pixels[i] = Color32.Lerp(tones[(int)Mat.Rock << 8 | Skin.At((int)Mat.Rock, i - y * W, y)], pixels[i], grid.life[i] / 255f);      // greyer as it sets
            if (grid.charge[i] != 0 && m != (byte)Mat.Crystal) pixels[i] = Color32.Lerp(pixels[i], new Color32(190, 235, 255, 255), (.1f + .06f * flicker) * Mathf.Min(1, grid.charge[i] / 10f) * (.3f + .7f * grid.Strength(i)));      // electrified: the bolts are in Bolts
            else if (m == (byte)Mat.Crystal) pixels[i] = Lit(pixels[i], grid.life[i] / (float)Cells.Full);
            else if (m == (byte)Mat.Diamond && grid.life[i] != 0) pixels[i] = Lit(pixels[i], grid.life[i] / 255f);
          }
        }
        // (by the card, a block that is as it was when it was last painted, and has nothing in it that changes by itself, is not painted again)
        if (!holes) Parallel.For(low, top, y => Paint(y, from, to));
        else { var (cx, cy) = Corner; Parallel.For(0, (bx1 - bx0) * (by1 - by0), n => { int bx = bx0 + n % (bx1 - bx0), by = by0 + n / (bx1 - bx0); painted.Block(grid, pixels, bx, by, bx + cx / B, by + cy / B, Paint); }); }
        Decorated(pixels, from, to, low, top); Cabins(from, to, low, top); if (motes.Count > 0) Motes((x, y, c, much) => { if (x >= from && x < to && y >= low && y < top && grid.In(x, y)) pixels[y * W + x] = c; });
        if (veil == null || veiled != grid) veil = new Veil(veiled = grid, tones);
        bodies.Shine(pixels, glow, from, to);
        veil.behind = back; veil.Lay(pixels, bodies, from, to, low, top);
        if (!player.Dead) veil.Wet(pixels, player);
        bolts.Draw(pixels, grid, glow);
        exhaust.Draw(pixels, grid, glow);
        if (dark && sight != null)
        {
            sight.Work(grid, EyeCell.x, EyeCell.y, bodies.list, glow, from, to, low, top);
            foreach (var b in bodies.list) if (b.Actor && b.x1 >= from && b.x0 < to) Hide(b, back);
            actors.Draw(pixels, sight, glow, from, to, low, top, false);
            int across = Card.Across(to - from), up = Card.Across(top - low); if (mask == null || mask.Length != across * up) { mask = new Color32[across * up]; airs = new byte[across * up]; }
            sight.Mask(glow, from, to, low, top, mask, across); if (card) sight.Airs(grid, from, to, low, top, airs, across); else sight.Lay(pixels, grid, glow, from, to, low, top, mask, across); sight.Learn(glow, x0, y0, x1, y1, from, to, low, top, whole ? 0 : round, whole ? 1 : Turns);
        }
        else actors.Draw(pixels, null, glow, from, to, low, top, false);
        // (what the dark does not touch: the card lays it over the rest)
        var last_ = pixels; if (card) { over.Over(foot_, rows, W); for (int y = low; y < top; y++) System.Array.Clear(over.all, y * W + from - over.from, to - from); pixels = over; }
        actors.Draw(pixels, dark ? sight : null, glow, from, to, low, top, true);
        shots.Draw(pixels, grid, glow, dark ? sight : null);
        blaze.Draw(pixels, grid, glow, dark ? sight : null); Gate(); Veils(); Companions();
        foreach (var c in sketch) pixels[c.Key.y * W + c.Key.x] = tones[(int)sketched << 8 | c.Value];
        if (measured != null)
        {
            var (a, b) = measured.Value; int far = Mathf.Max(1, Mathf.Max(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y)));
            for (int k = 0; k <= far; k++) pixels[Mathf.RoundToInt(Mathf.Lerp(a.y, b.y, k / (float)far)) * W + Mathf.RoundToInt(Mathf.Lerp(a.x, b.x, k / (float)far))] = new Color32(255, 217, 76, 255);
        }
        if (card) { pixels = last_; Give(from, to, low, top, edge, sky, step, layered && backed); } else picture.Show(pixels.all, W, rows, from, to, low - foot_, top - foot_);
        if (whole) { glow.Work(grid, x0, y0, x1, y1, dark ? sight : null); return; }
        const int Beyond = 120, Over = 60; int l = from - Over, r = to + Over, d = low - Over, u = top + Over;      // (over what is shown it is always up to date; and what is worked out reads that much more about it)
        var (sx0, sy0, sx1, sy1) = (round & 1) != 0 ? default : (round >> 1) switch { 0 => (x0, u, x1, y1), 1 => (x0, y0, x1, d), 2 => (x0, d, l, u), _ => (r, d, x1, u) };
        if (sx1 > sx0 && sy1 > sy0) glow.Work(grid, Mathf.Max(0, sx0 - Beyond), Mathf.Max(0, sy0 - Beyond), Mathf.Min(W, sx1 + Beyond), Mathf.Min(H, sy1 + Beyond), dark ? sight : null, Beyond, true);
        glow.Work(grid, Mathf.Max(0, l - Beyond), Mathf.Max(0, d - Beyond), Mathf.Min(W, r + Beyond), Mathf.Min(H, u + Beyond), dark ? sight : null, Beyond);
    }

    // the picture to the card, that does the rest
    void Give(int from, int to, int low, int top, int left, int foot, float step, bool layered)
    {
        seen = (from, to, low, top); var (pw, ph) = glow.Size; int px = Mathf.Max(0, from / 4 - 1), py = Mathf.Max(0, low / 4 - 1), wide = Card.Across(to - from) / 4 + 4, high = Card.Across(top - low) / 4 + 4; if (points == null || points.Length != wide * high) points = new Color32[wide * high]; glow.Points(points, px, py, wide);
        says[2] = from; says[3] = low; says[4] = step; says[5] = left; says[6] = foot; says[7] = Ground; says[8] = dark && sight != null ? 1 : 0; says[9] = layered ? 1 : 0; says[10] = Time.frameCount >> 4; says[16] = px; says[17] = py; says[84] = (to - from) / 2 - 1; says[85] = (top - low) / 2 - 1; says[18] = pw - 1; says[19] = ph - 1;
        try { says[15] = 0; if (layered) Backdrop.Give(says, left, foot); Card.Put(pixels.all, over.all, low * W + from - pixels.from, W, to - from, top - low, says[8] > 0 ? mask : null, airs, points, wide, says); }
        catch (System.InvalidOperationException e) { Card.on = Card.able = false; redo = Window.broken = true; Program.Log("the card no longer puts the room together: " + e.Message); }      // (it is drawn again as it was before there was one)
    }

    bool apart;
    void Picture(float x, float y, int scale)
    {
        // (between two pictures the window goes on: what is behind goes with it, to the pixel, each layer at its pace)
        if (Card.on && says[9] > 0 && !apart) { says[5] = -x / scale; says[6] = H - (Screen.height - y) / scale; says[15] = 1; Backdrop.Give(says, says[5], says[6]); Card.Say(says); }
        if (Card.on) Card.Show(new Rect(x + seen.from * scale, y + (H - seen.top) * scale, (seen.to - seen.from) * scale, (seen.top - seen.low) * scale), seen.to - seen.from, seen.top - seen.low);
        else GUI.DrawTexture(new Rect(x, y + (H - pixels.from / W - picture.height) * scale, W * scale, picture.height * scale), picture);
    }
    // for the trial: the room alone, by the card and without it, as it is now; how far apart they are, out of 255, and how many in a thousand are far
    public (float mean, float far) Apart()
    {
        Color32[] Of(bool card) { bool was = Card.on; Card.on = card; Draw(); var (x, y, scale) = View(); Picture(x, y, scale); var p = ScreenCapture.CaptureScreenshotAsTexture().GetPixels32(); Card.on = was; return p; }
        apart = true; for (int i = 0; i < 30; i++) Draw(); var a = Of(true); var b = Of(false); float sum = 0; int far_ = 0; for (int i = 0; i < a.Length; i++) { int d = Mathf.Max(Mathf.Abs(a[i].r - b[i].r), Mathf.Max(Mathf.Abs(a[i].g - b[i].g), Mathf.Abs(a[i].b - b[i].b))); sum += d; if (d > 20) far_++; }
        apart = false; return (sum / a.Length, far_ * 1000f / a.Length);
    }

    // for the trial: how many cells of the picture, and points of the light, are not as they would be if nothing of them had been kept from one picture to the next
    public (int cells, int points) Stale()
    {
        Draw(); var was = (Color32[])pixels.all.Clone(); var lit = (Vector3[])glow.Given.Clone(); var sure = glow.Sure; painted.Forget(); glow.Forget(); Draw(); int cells = 0, points = 0; for (int i = 0; i < was.Length; i++) if (!was[i].Equals(pixels.all[i])) cells++; for (int i = 0; i < lit.Length; i++) if (sure[i] && lit[i] != glow.Given[i]) points++; return (cells, points);
    }

    // his eyes; lying down, by the ground
    Vector2Int EyeCell => new Vector2Int(player.Cx + Player.Wide / 2, player.Cy + (player.Down ? 6 : Player.Tall - 5));
    // where an actor stands that he does not see there is what is behind it: the backdrop, or the liquid it is in
    void Hide(Bodies.Body b, Canvas back)
    {
        foreach (var (x, y) in b.cells)
        {
            if (sight.Shown(x, y, sight.Seen(x, y))) continue; int i = y * W + x, side = y * W + Mathf.Max(0, b.x0 - 1);
            pixels[i] = Core.Material.All[grid.mat[side]].kind == Kind.Liquid ? pixels[side] : back != null ? back[i] : tones[128];
        }
    }
    // whether what is there can be told about: its name, its life, a sign
    public bool Tells(int x, int y, Actor who) => !dark || sight == null || sight.Seen(x, y) > .3f && !(who.type.veiled && who.strike == 0 && who.pounced < 150);
    bool Tells(int x, int y) => !dark || sight == null || sight.Known(x, y) > .5f && (bodies.Holding(x, y) is not { Actor: true } || sight.Seen(x, y) > .3f);

    // the model moves as he does, and is drawn small, before the frame is put together
    void LateUpdate() { if (picture != null) { Pose(Mathf.Min(Time.deltaTime, .05f)); Follow(Mathf.Min(Time.deltaTime, .05f)); } }

    public void Pose(float dt)
    {
        if (player.Dead) { figure.Upright(); sight?.Look(new Vector2(figure.Facing, 0), false, dt); return; }
        // (what lies on him is no ground to him)
        bool Solid(int x, int y) { if (player.Down && (grid.Holds(player.Cx + Player.Wide / 2 + x, player.Cy + y) || player.Sunk >= 2 && y >= 0 && grid.KindAt(player.Cx + Player.Wide / 2 + x, player.Cy + y) == Kind.Powder)) return false; var kind = grid.KindAt(player.Cx + Player.Wide / 2 + x, player.Cy + y); return (kind == Kind.Static || kind == Kind.Powder) && grid.Get(player.Cx + Player.Wide / 2 + x, player.Cy + y) != Mat.Actor; }
        figure.aim = armed ? Aim : (Vector2?)null; figure.gunned = Gun != null || Handy == Item.Vacuum; figure.stoned = Handy != null && Handy != Item.Vacuum;
        figure.falls = player.Down ? player.Falls < 0 ? -1 : 1 : 0; figure.rising = player.Rising; figure.shoved = player.Staggers;
        sight?.Look(armed ? Aim : new Vector2(figure.Facing, 0), !player.Dead, dt);
        figure.Pose(dt, new Vector2(player.Vx, player.Vy) * 60, player.Grounded, player.Submerged, player.Pain, Solid); Tint();
    }

    void OnGUI()
    {
        if (picture == null) return;
        var (x, y, scale) = View();
        if (Event.current.type == EventType.Repaint)
        {
            if (Card.turned) { Card.turned = false; drawn = false; }
            if (!drawn) { double from = Meter.Now; Draw(); if (redo) { redo = false; Draw(); } Meter.Drew(from); }
            drawn = !SelfTest.Wanted;
            Picture(x, y, scale);
            if (!player.Dead && veil != null)
            {
                figure.outline.SetTexture("_Veil", Veil.rows);
                if (dark) { float seen = Mathf.Min(1, .75f + glow.Most(player.Cx + 5, player.Cy + 14)); GUI.color = new Color(seen * .97f, seen * .98f, seen); }
                var he = HeAt(); var (fx, fy, _) = Seen(); Graphics.DrawTexture(new Rect(Mathf.Round(fx + (he.x + Player.Wide / 2 - Figure.W / 2) * scale), Mathf.Round((player.Grounded ? y : fy) + (H - he.y + Figure.Below - Figure.H) * scale), Figure.W * scale, Figure.H * scale), figure.picture, figure.outline); if (Inside) Before(x, y, scale); GUI.color = Color.white;
            }
            // the light, over it; what of it falls outside the picture is cut off
            GUI.BeginClip(new Rect(x, y, W * scale, H * scale));
            var reach = glow.Reach * scale;
            GUI.DrawTexture(new Rect(0, H * scale - reach.y, reach.x, reach.y), glow.picture);
            GUI.EndClip();
            if (front != null && front.Shows) { front.Draw(); return; }      // alone over the room
            Points(x, y, scale); foreach (var (sx, sy, text) in signs) if (Tells((int)sx, (int)sy)) bar.Sign(new Vector2(x + sx * scale, y + (H - sy) * scale), text, scale > 1);
            Debugs(x, y, scale); if (AtPortal) { var (gx, gy) = Portal; bar.Sign(new Vector2(x + gx * scale, y + (H - gy - 92) * scale), Input.Name(KeyCode.E) + "  Cruzar el portal", true); } Told(x, y, scale);
            if (lines) bar.Grid(x, y + H * scale, scale, W, H);
            if (vitals)
                foreach (var b in bodies.list)
                    if (b.barrel != null && b.cells.Count > 0 && Tells((b.x0 + b.x1) / 2, (b.y0 + b.y1) / 2)) bar.Life(new Vector2(x + (b.x0 + b.x1 + 1) * .5f * scale, y + (H - b.y1 - 1) * scale), 14 * scale, b.barrel.life, b.barrel.pace);
            if (vitals) foreach (var (over, wide, life) in actors.Lives()) bar.Life(new Vector2(x + over.x * scale, y + (H - over.y) * scale), wide * scale, life, 0);
            foreach (var o in bodies.harms.all)
            {
                if (o.who is Actor struck && !struck.Dead && !Tells(Mathf.FloorToInt(struck.x), Mathf.FloorToInt(struck.y + struck.H * .5f), struck)) continue;
                if (o.who != player && o.who is not Actor && (o.who as Bodies.Body ?? bodies.list.Find(b => b.barrel != null && b.barrel == o.who)) is { cells.Count: > 0 } him && !Tells((him.x0 + him.x1) / 2, (him.y0 + him.y1) / 2)) continue;
                // over the bar of its life, if it shows one
                float gone = Mathf.Max(0, o.since - Harms.Window) / (float)Harms.Fading; bool bar_ = vitals && o.who is Bodies.Barrel;
                bar.Harm(new Vector2(x + o.over.x * scale, y + (H - o.over.y) * scale - (bar_ ? 46 : 14) - gone * 26 - Mathf.Round(o.pop * 3) * scale), o.sum, Mathf.Max(2, scale * 3 / 2), 1 - gone);
            }
            if (measured != null)
            {
                var (a, b) = measured.Value; var low = Vector2Int.Min(a, b); var high = Vector2Int.Max(a, b) + Vector2Int.one;
                bar.Measure(new Rect(x + low.x * scale, y + (H - high.y) * scale, (high.x - low.x) * scale, (high.y - low.y) * scale), new Vector2(x + (b.x + .5f) * scale, y + (H - b.y - .5f) * scale), Measure());
            }
        }
        if (armed && Near() == null && Found() is Deco found)
        {
            var (ox, oy) = Corner; bar.Sign(new Vector2(x + (found.x - ox) * scale, y + (H - found.y + oy - (found.Altar ? 54 : 16)) * scale), Room_(found.holds) ? "E  " + Called(found.holds) + (found.holds is Weapon && System.Array.IndexOf(pack.arms, null) < 0 ? " (cambia la que tenés en la mano)" : "") : Called(found.holds) + ": no hay lugar", true);
        }
        if (armed && Near() is Bodies.Body near)
        {
            var on = near.physics.position * CellsPerMetre; bool room = System.Array.IndexOf(pack.items, null) >= 0 || System.Array.IndexOf(pack.bag, null) >= 0;
            bar.Sign(new Vector2(x + on.x * scale, y + (H - on.y - 14) * scale), room ? "E  " + near.prop.name : near.prop.name + ": no hay lugar", true);
        }
        if (Event.current.type == EventType.Repaint) Chart();
        if (unsaved_ && Event.current.type == EventType.Repaint) bar.Sign(new Vector2(Screen.width / 2f, 74 * bar.Scale), "No se pudo guardar la partida: revisá el espacio en el disco", true);
        if (Options.now.panel && !(armed && menu.open) && Event.current.type == EventType.Repaint) bar.Panel(Meter.rows);
        bar.Draw(Pointer, armed ? "Clic disparar   Clic derecho tirar el ítem   1 a 8 o rueda elegir   " + Input.Name(KeyCode.E) + " levantar   " + Input.Name(KeyCode.Tab) + " inventario" + (Tools ? "   " + Input.Name(KeyCode.LeftControl) + " dibujar" : "") + "     " + Input.Name(KeyCode.A) + " " + Input.Name(KeyCode.D) + " caminar   " + Input.Name(KeyCode.Space) + " saltar, y mantenido volar   " + Input.Name(KeyCode.S) + " hundirse" + (level != null ? "   " + Input.Name(KeyCode.M) + " mapa" : "") + "   Z ver más lejos" + (Tools ? "   G jugador al mouse   C reiniciar" : "") + "   ESC pausa" : "" + Input.Name(KeyCode.LeftControl) + " disparar   " + Input.Name(KeyCode.Tab) + " inventario   1 a 0 lo que está a mano   F1 a F8 categorías   Rueda pincel   SHIFT trazo recto" + (level != null ? "   " + Input.Name(KeyCode.M) + " mapa" : "") + "   Z ver más lejos     " + Input.Name(KeyCode.A) + " " + Input.Name(KeyCode.D) + " caminar   " + Input.Name(KeyCode.Space) + " saltar, y mantenido volar   " + Input.Name(KeyCode.S) + " hundirse   G jugador al mouse   B caja   ESC pausa", Pointed(), armed ? null : tool == Tool.Place ? summon?.name ?? placing.name : tool == Tool.Eraser ? "Goma  ·  " + radius : tool == Tool.Draw ? NameOf(brush) + "  ·  " + radius : null);
        if (armed && Gun != null) bar.Gauge(2, Gun.energy / Gun.most, "Energía " + Mathf.FloorToInt(Gun.energy) + " / " + Gun.most, new Color(.2f, .25f, .45f), new Color(.2f, .5f, .8f));
        if (Sucks) Dusty(2); if (player.Air < 1 && !player.Dead) bar.Gauge(armed && (Gun != null || Sucks) ? 3 : 2, player.Air, "Aire " + Mathf.CeilToInt(player.Air * 100) + "%", new Color(.6f, .2f, .2f), new Color(.2f, .6f, .75f));
        if (player.Gold > 0) bar.Gauge(2 + (armed && (Gun != null || Sucks) ? 1 : 0) + (player.Air < 1 && !player.Dead ? 1 : 0), 1, "Oro " + player.Gold, new Color(.5f, .35f, .08f), new Color(.62f, .43f, .1f));
        Tell(2 + (armed && (Gun != null || Sucks) ? 1 : 0) + (player.Air < 1 && !player.Dead ? 1 : 0) + (player.Gold > 0 ? 1 : 0)); bar.Gauge(1, player.Fuel, "Plasma " + Mathf.CeilToInt(player.Fuel * 100) + "%" + (endless ? "  (infinito)" : ""), new Color(.4f, .2f, .65f), new Color(.3f, .45f, .85f));
        bar.Gauge(0, player.Health / (float)player.Most, player.Dead ? "Muerto" : "Vida " + player.Health + (immortal ? "  (inmortal)" : ""), new Color(.75f, .15f, .15f), new Color(.2f, .55f, .25f));
        if (perks.Any && Event.current.type == EventType.Repaint) Worn();
        if (armed) menu.Draw(Pointer);
    }
}
