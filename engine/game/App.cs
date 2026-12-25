using Core;
using Engine;
using System.Collections.Generic;
using System.Threading.Tasks;

// The sandbox: a room of 5400 x 484 cells (see Room), seen through a window of 854 x 484 (Noita's picture, twice as wide and as tall)
// that follows him, and painted with the mouse. The window, the input and Box2D are in ../src.
public partial class App : Script
{
    public const int W = 5400, H = 484;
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
    public Figure figure;
    public Veil veil; Cells veiled;
    public Color32 Seen(int x, int y) => pixels[y * W + x];      // for the self-test
    Texture2D picture;
    public Bodies bodies;
    internal Color32[] pixels;
    float clock;
    bool drawn;                                      // the picture shows the last step: a faster screen need not draw it again
    public Mat brush = Mat.Water;
    public int radius = 12;
    public enum Tool { Draw, Hand, Eraser, Place, Ruler }
    public Tool tool;
    public Prop placing = Prop.Crate;                // what a click leaves with Tool.Place
    Color32[] behind;                                // the backdrop, as it is lit in this picture
    readonly byte[] own = new byte[W * H];           // the cells of ready-made objects, which have colours of their own
    public bool loose;                               // a solid drawn is an object rather than terrain
    public enum Clean { Objects, Material, All }
    public Clean clean;
    public readonly Dictionary<(int x, int y), byte> sketch = new Dictionary<(int x, int y), byte>();      // the object being drawn, not yet there
    Mat sketched;
    Vector2? last;                                   // where the pointer was in the step before, while a button is down
    Bodies.Body grabbed; Vector2 grip;               // what the hand holds, and by which point of the drawing
    public Toolbar bar;
    public Vector2? pointer;                         // for the self-test: where the mouse is, in place of the real one
    static readonly (KeyCode key, string name, Mat mat)[] Keys =
    {
        (KeyCode.Alpha1, "1", Mat.Rock), (KeyCode.Alpha2, "2", Mat.Sand), (KeyCode.Alpha3, "3", Mat.Water), (KeyCode.Alpha4, "4", Mat.Oil),
        (KeyCode.Alpha5, "5", Mat.Wood), (KeyCode.Alpha6, "6", Mat.Lava), (KeyCode.Alpha7, "7", Mat.Fire), (KeyCode.Alpha8, "8", Mat.Acid),
        (KeyCode.Alpha9, "9", Mat.Gunpowder), (KeyCode.Alpha0, "0", Mat.Ice), (KeyCode.M, "M", Mat.Metal), (KeyCode.V, "V", Mat.Fumes),
        // the newer ones, in the order they came
        (KeyCode.F1, "F1", Mat.Spark), (KeyCode.F2, "F2", Mat.Mercury), (KeyCode.F3, "F3", Mat.Crystal), (KeyCode.F4, "F4", Mat.Glass), (KeyCode.F5, "F5", Mat.Magnet),
        (KeyCode.F6, "F6", Mat.Frost), (KeyCode.F7, "F7", Mat.Freezing), (KeyCode.F8, "F8", Mat.Salt), (KeyCode.F9, "F9", Mat.Sodium), (KeyCode.F10, "F10", Mat.Cement),
        (KeyCode.J, "J", Mat.Coal), (KeyCode.K, "K", Mat.Thermite), (KeyCode.L, "L", Mat.Oxygen), (KeyCode.O, "O", Mat.Heavy), (KeyCode.P, "P", Mat.AcidVapour), (KeyCode.U, "U", Mat.Molecular),
    };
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
        picture = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        pixels = new Color32[W * H];
        Skin.Make();
        glow = new Glow(W, H); if (!SelfTest.Wanted) Backdrop.Chosen = Options.now.backdrop;
        figure = new Figure();
        var cam = new GameObject("Camera").AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.cullingMask = 0;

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
    public void Leave() { if (front != null && front.page != Front.Page.Title && front.page != Front.Page.Sure) Save(true); writing?.Wait(); }

    public System.Action plan;                       // what builds the room, for the self-test, which has its own; otherwise Gallery
    public void Reset()
    {
        bodies?.Clear(); signs.Clear(); kept.Clear();
        sketch.Clear(); grabbed = null; last = null; measured = null; shots = new Shots();
        grid = new Cells(W, H, 7);
        (plan ?? Gallery)();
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
        bar = new Toolbar();
        string Tip(Mat m) { var k = System.Array.Find(Keys, e => e.mat == m); return NameOf(m) + (k.name != null ? "  (" + k.name + ")" : ""); }
        void Choose(Mat m) { brush = m; if (tool != Tool.Draw) Take(Tool.Draw); }
        bool Chosen(Mat m) => brush == m;
        bar.Category("Sólidos", k => k == Kind.Static, Tip, Choose, Chosen);
        bar.Category("Líquidos", k => k == Kind.Liquid, Tip, Choose, Chosen);
        bar.Category("Polvos", k => k == Kind.Powder, Tip, Choose, Chosen);
        bar.Category("Gases", k => k == Kind.Gas, Tip, Choose, Chosen);
        bar.Category("Energías", k => k == Kind.Energy, Tip, Choose, Chosen);

        bar.Label("Objetos");
        foreach (var prop in Prop.All)
        {
            var piece = bar.Add(prop.Icon(), (prop.still ? prop.name : prop.name + " de " + Core.Material.All[(int)prop.mat].name) + ": cada clic pone uno" + (prop == Prop.Crate ? "  (B)" : ""), () => { placing = prop; Take(Tool.Place); });
            piece.lit = () => tool == Tool.Place && placing == prop;
        }
        var pulse = bar.Add(Toolbar.Icon("............/............/############/#++++++++++#/#++++++....#/#++++++....#/#++++++....#/#++++++++++#/############/............/............/............"),
            "Ver la vida de los objetos, y cuánta pierden por segundo  (Q)", () => vitals = !vitals);
        pulse.lit = () => vitals;
        var night = bar.Add(Toolbar.Icon("............/......#...../.....#....../....##....../...###....../...###....../...####...../...######..#/....#######./.....#####../............/............"),
            "Oscuridad: se ve lo que mirás y lo que ya exploraste  (Y)", () => dark = !dark);
        night.lit = () => dark;
        bar.Space();
        bar.Many("Luces", System.Array.ConvertAll(Prop.Lamps, lamp => (lamp.Icon(), lamp.name + (lamp.mount switch { Prop.Mount.Ceiling => ": se cuelga del techo", Prop.Mount.Wall => ": se fija a la pared", Prop.Mount.Floor => ": se para en el piso", Prop.Mount.Any => ": crece en cualquier superficie", _ => ": queda suelta" }), (System.Action)(() => { placing = lamp; Take(Tool.Place); }), (System.Func<bool>)(() => tool == Tool.Place && placing == lamp))));
        bar.Label("Fondo");
        var back = bar.Add(Toolbar.Icon("............/############/#..........#/#.+......#.#/#.....+....#/#..#.......#/#...++....+#/#..++++..++#/#.+++++++++#/#++++++++++#/############/............"),
            "Cambiar el fondo. No afecta el juego  (F, clic derecho: el anterior)", () => Behind(1), 156);
        back.right = () => Behind(-1); back.caption = () => Backdrop.All[Backdrop.Chosen].name; back.lit = () => Backdrop.Shows;
        bar.Space();
        bar.Label("Jugador");
        var forever = bar.Add(Toolbar.Icon("............/..##....##../.####..####./.##########./.##########./.##########./..########../...######.../....####..../.....##...../............/............"),
            "Inmortal: el daño se ve, pero no le baja la vida  (I)", () => immortal = !immortal, 104);
        forever.caption = () => immortal ? "Inmortal" : "Mortal"; forever.lit = () => immortal;
        var jet = bar.Add(Toolbar.Icon("............/...######.../...#++++#.../...#++++#.../...#++++#.../...#++++#.../...######.../....#..#..../....#..#..../....+..+..../....+..+..../............"),
            "Jetpack de plasma infinito: no gasta el tanque  (N)", () => endless = !endless, 100);
        jet.caption = () => endless ? "Infinito" : "Limitado"; jet.lit = () => endless;
        bar.Label("Dibujar como");
        var kind = bar.Add(Toolbar.Icon("............/............/....####..../...#++++#.../..#++++++#../..#++++++#../..#++++++#../..#++++++#../...#++++#.../....####..../............/............"),
            "Los sólidos: terreno fijo u objeto suelto  (T)", () => loose = !loose, 96);
        kind.caption = () => loose ? "Objeto" : "Terreno"; kind.lit = () => loose && Solid(brush); kind.dim = () => !Solid(brush);
        bar.Label("Herramientas");
        var hand = bar.Add(Toolbar.Icon("....##....../....##.##.../....##.##.##/.##.##.##.##/.##.##.##.##/.##.########/.##########+/..#########+/..#########+/...#######+./...######+../............"),
            "Mano: arrastrar y lanzar objetos  (H)", () => Take(tool == Tool.Hand ? Tool.Draw : Tool.Hand));
        hand.lit = () => tool == Tool.Hand;
        var rubber = bar.Add(Toolbar.Icon("............/.......###../......#####./.....#######/....########/...#######+./..+######+../.+++####+.../.++++##+..../..++++....../...++......./............"),
            "Goma: borra y corta  (E, o clic derecho)", () => Take(tool == Tool.Eraser ? Tool.Draw : Tool.Eraser));
        rubber.lit = () => tool == Tool.Eraser;
        var ruler = bar.Add(Toolbar.Icon("............/............/............/############/#+#+#+#+#+##/#+#+#+#+#+##/#++++#++++##/############/............/............/............/............"),
            "Regla: mantené el clic y arrastrá para medir en celdas  (R)", () => Take(tool == Tool.Ruler ? Tool.Draw : Tool.Ruler));
        ruler.lit = () => tool == Tool.Ruler;
        var net = bar.Add(Toolbar.Icon("............/..#..#..#.../..#..#..#.../###########./..#..#..#.../..#..#..#.../###########./..#..#..#.../..#..#..#.../###########./..#..#..#.../............"),
            "Grilla: una línea cada 10 celdas, más marcada cada 50  (X)", () => lines = !lines);
        net.lit = () => lines;
        var whole = bar.Add(Toolbar.Icon("............/####....####/#..........#/#..........#/#...####...#/....#++#..../....#++#..../#...####...#/#..........#/#..........#/####....####/............"),
            "Ver toda la sala, o seguir al jugador  (Z)", () => far = !far);
        whole.lit = () => far;
        var trash = bar.Add(Toolbar.Icon(".....##...../..########../............/..########../..#+#++#+#../..#+#++#+#../..#+#++#+#../..#+#++#+#../..#+#++#+#../..#+#++#+#../...######.../............"),
            "Borrar  (clic derecho: cambia qué)", Wipe, 104);
        trash.right = () => clean = (Clean)(((int)clean + 1) % 3);
        trash.caption = () => clean == Clean.Objects ? "Objetos" : clean == Clean.Material ? "Material" : "Todo";
        bar.Add(Toolbar.Icon("............/....#####.../...#.....#../..#.......#./..#........./..#......#../..#.....###./..#....#####/...#.....#../....#####.../............/............"),
            "Reiniciar la sala  (C)", Reset);
    }

    void Behind(int by) { Backdrop.Chosen += by; if (!SelfTest.Wanted) { Options.now.backdrop = Backdrop.Chosen; Options.Keep(); } drawn = false; }

    // what there is in a cell, for the label in the corner; null when it is air
    public string Named(int x, int y)
    {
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
    public void Step(int walk = 0, bool swim = false, bool dive = false)
    {
        drawn = false;
        player.Immortal = immortal; player.Endless = endless;
        player.Step(walk, jumped, swim, dive);
        jumped = false;
        for (int k = 0; k < Mathf.Min(3, player.Taken.Count); k++) { var (x, y) = player.Taken[Random.Range(0, player.Taken.Count)]; exhaust.Spark(new Vector2(x + .5f, y + .5f), new Color(1, .85f, .3f), new Color(.7f, .4f, .05f)); }
        exhaust.Step(grid, player, figure.Facing);
        Shoot();
        bodies.Step(player.Dead ? null : player);
        bodies.Show(exhaust);
        if (player.Took > 0) { var he = player; bodies.harms.Add(he, he.Took, () => he.Dead ? (Vector2?)null : new Vector2(he.X + Player.Wide * .5f, he.Y + Player.Tall * (1 - .6f * figure.Lying))); he.Took = 0; }
        bodies.harms.Step();
        grid.Step();
        bolts.Step(grid, player, glow.loaded);
        Keep();
        if (!SelfTest.Wanted) Hear();
    }

    void Update()
    {
        if (SelfTest.Wanted) return;
        var at = Pointer;
        if (front.page == Front.Page.None) Report.Frame(Time.deltaTime);
        if (front.Update(at)) { pressed = erasing = firing = false; left = right = true; return; }      // (a button still down when it closes does nothing in the room)
        settled = -1;
        if ((unsaved += Time.deltaTime) > 120) { unsaved = 0; Save(false); }
        var cell = MouseCell();
        if (Input.GetKeyDown(KeyCode.LeftControl) || Input.GetKeyDown(KeyCode.RightControl)) Arm();
        if (Input.GetKeyDown(KeyCode.Tab)) { if (!armed) Arm(); menu.open = !menu.open; menu.dragged = null; }
        // the numbers and the wheel choose what he holds when he shoots, and a material or the size of the brush when it draws
        int wheel = Input.mouseScrollDelta.y == 0 ? 0 : (int)Mathf.Sign(Input.mouseScrollDelta.y);
        if (armed)
        {
            for (int k = 0; k < arms.Length + pack.items.Length; k++) if (Input.GetKeyDown(KeyCode.Alpha1 + k)) held = k;
            Turn(-wheel);
            if (Input.GetKeyDown(KeyCode.E)) Pick();
        }
        else
        {
            foreach (var k in Keys) if (Input.GetKeyDown(k.key)) { brush = k.mat; Take(Tool.Draw); }
            if (Input.GetKeyDown(KeyCode.T)) loose = !loose;
            if (Input.GetKeyDown(KeyCode.R)) Take(tool == Tool.Ruler ? Tool.Draw : Tool.Ruler);
            if (Input.GetKeyDown(KeyCode.H)) Take(tool == Tool.Hand ? Tool.Draw : Tool.Hand);
            if (Input.GetKeyDown(KeyCode.E)) Take(tool == Tool.Eraser ? Tool.Draw : Tool.Eraser);
            radius = Mathf.Clamp(radius + wheel * 4, 1, 61);
        }
        target = cell; Click(at, Input.GetMouseButton(0), Input.GetMouseButton(1));
        if (Input.GetKeyDown(KeyCode.I)) immortal = !immortal;
        if (Input.GetKeyDown(KeyCode.N)) endless = !endless;
        if (Input.GetKeyDown(KeyCode.Q)) vitals = !vitals;
        if (Input.GetKeyDown(KeyCode.Y)) dark = !dark;
        if (Input.GetKeyDown(KeyCode.X)) lines = !lines;
        if (Input.GetKeyDown(KeyCode.F)) Behind(1);
        if (Input.GetKeyDown(KeyCode.Z)) far = !far;
        if (Input.GetKeyDown(KeyCode.B) && Free(cell)) { if (Solid(brush) && brush != Mat.Wood) DropBox(cell, brush); else bodies.Drop(cell, Prop.Crate); }
        if (Input.GetKeyDown(KeyCode.C)) Reset();
        if (Input.GetKeyDown(KeyCode.G)) player.MoveTo(Mathf.Clamp((int)cell.x - Player.Wide / 2, 4, W - 4 - Player.Wide), Mathf.Clamp((int)cell.y, 12, H - Player.Tall));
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
            Step(walk, swim, dive);
        }
        if (!pressed && !erasing) Finish();
    }
    bool pressed, erasing;                           // a button went down in the room, not on the bar nor the menu, and is still down
    bool left, right;                                // the buttons, as they were the last time

    // what the buttons of the mouse do where the pointer is: the bar first, then the menu, then the weapon in his hands
    public void Click(Vector2 at, bool leftDown, bool rightDown)
    {
        bool onBar = bar.Covers(at), goes = leftDown && !left, clears = rightDown && !right, up = left && !leftDown; (left, right) = (leftDown, rightDown);
        if (goes) pressed = !onBar && !menu.open; if (clears) erasing = !onBar;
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
        if (with == Tool.Place) { if (last == null && Free(cell)) Put(cell, placing); last = cell; return; }      // one for each click, in the room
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
        if (with == Tool.Eraser) bodies.Cut(cell, radius, from: from);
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

    public bool far;                                 // the whole room at once, small, instead of the part he is in
    Vector2? eye;                                    // the cell in the middle of the window; null: go straight to him

    // he is kept in the middle, softly, but the window never looks past the walls
    public void Follow(float dt)
    {
        var he = new Vector2(player.X + Player.Wide * .5f, player.Y + Player.Tall * .5f);
        eye = eye == null ? he : Vector2.Lerp(eye.Value, he, 1 - Mathf.Exp(-9 * dt));
    }

    // where the top left of the room is in the window, and how many pixels a cell is: whole ones
    public (float x, float y, int scale) View()
    {
        int scale = far ? Mathf.Max(1, Mathf.Min(Screen.width / W, Screen.height / H)) : Mathf.Max(1, Mathf.Min(Screen.width / WideView, Screen.height / HighView));
        // along each side: in the middle when all of it fits, or else about him
        float Along(int window, int room, float middle) => room <= window ? (window - room) / 2 : -Mathf.Clamp(Mathf.Round(middle - window * .5f), 0, room - window);
        var at = eye ?? new Vector2(W, H) * .5f;
        return (Along(Screen.width, W * scale, at.x * scale), Along(Screen.height, H * scale, (H - at.y) * scale), scale);
    }

    // the columns of the room that the window shows, and some more; for the self-test, all
    (int from, int to) Shown()
    {
        if (SelfTest.Wanted || far || eye == null) return (0, W);
        var (x, _, scale) = View();
        return (Mathf.Clamp((int)(-x / scale) - 40, 0, W), Mathf.Clamp((int)((Screen.width - x) / scale) + 40, 0, W));
    }

    // the cells whose light is worked out: nine windows, the one shown in the middle, as far as there is room; for the self-test, all
    (int x0, int y0, int x1, int y1) About()
    {
        if (SelfTest.Wanted || far || eye == null) return (0, 0, W, H);
        var (x, y, scale) = View(); int wide = Screen.width / scale + 1, high = Screen.height / scale + 1, left = Mathf.FloorToInt(-x / scale), low = Mathf.FloorToInt(H - (Screen.height - y) / scale);
        return (Mathf.Clamp(left - wide, 0, W), Mathf.Clamp(low - high, 0, H), Mathf.Clamp(left + 2 * wide, 0, W), Mathf.Clamp(low + 2 * high, 0, H));
    }

    Vector2 MouseCell()
    {
        var (x, y, scale) = View();
        var at = Pointer;
        return new Vector2((at.x - x) / scale, (Screen.height - at.y - y) / scale);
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
    int frames;                                       // frames drawn, for the threads that paint

    public void Draw()
    {
        if (tones == null)
        {
            tones = new Color32[Core.Material.All.Length * 256];
            for (int i = 0; i < tones.Length; i++) tones[i] = Colour((byte)(i >> 8), (byte)i);
        }
        var (from, to) = Shown(); var (x0, y0, x1, y1) = About();
        for (int y = 0; y < H; y++) System.Array.Clear(own, y * W + from, to - from);
        foreach (var b in bodies.list) if (b.prop != null && b.x1 >= from && b.x0 < to) { byte sheet = (byte)(b.prop.Lamp ? 2 : 1); foreach (var (cx, cy) in b.cells) if (cx >= from && cx < to) own[cy * W + cx] = sheet; }
        // by rows, on every core; so its flicker comes from a sum, not from the dice, which only one thread may throw
        frames = Time.frameCount;
        uint now = (uint)frames * 2654435761u;
        bool backed = Backdrop.Shows; if (backed) behind ??= new Color32[W * H]; var air = tones[128];
        Parallel.For(0, H, y =>
        {
          if (backed) Backdrop.Row(behind, y * W + from, y, from, to - from, glow);
          for (int i = y * W + from, end = y * W + to; i < end; i++)
          {
            byte m = grid.mat[i];
            if (m == 0 && own[i] == 0 && grid.charge[i] == 0) { pixels[i] = backed ? behind[i] : tones[grid.shade[i]]; continue; }      // air: most of the room, and nothing below is for it
            float flicker = ((uint)i * 2246822519u ^ now) * 3266489917u / 4294967296f;
            pixels[i] = own[i] == 1 ? Prop.Palette[grid.shade[i]] : own[i] == 2 ? Prop.LampPalette[grid.shade[i]] : tones[m << 8 | (!Skin.Has(m) || grid.held[i] || Core.Material.All[m].kind == Kind.Powder ? grid.shade[i] : Core.Material.All[m].kind != Kind.Static ? Skin.Flow(m, i - y * W, y, frames) : Skin.At(m, i - y * W, y))];
            if (m == (byte)Mat.Alloy) pixels[i] = Color32.Lerp(pixels[i], Molten(grid.made[i]), .6f);      // what goes into it is seen in it, until it has stirred
            if (backed && own[i] == 0 && (m == 0 || Core.Material.All[m].kind == Kind.Gas))
            {
                // (the tone of a gas has the plain air behind it in it already: that goes, and this comes)
                float through = m == 0 ? 1 : 1 - Core.Material.All[m].hides; var c = pixels[i]; var b = behind[i]; if (m == 0) c = air;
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
        });
        if (veil == null || veiled != grid) veil = new Veil(veiled = grid, tones);
        bodies.Shine(pixels, glow, from, to);
        veil.behind = backed ? behind : null; veil.Lay(pixels, bodies, from, to);
        if (!player.Dead) veil.Wet(pixels, player);
        bolts.Draw(pixels, grid, glow);
        exhaust.Draw(pixels, grid, glow);
        if (dark && sight != null)
        {
            sight.Work(grid, EyeCell.x, EyeCell.y, bodies.list, glow, from, to);
            foreach (var b in bodies.list) if (b.Actor && b.x1 >= from && b.x0 < to) Hide(b, backed);
            sight.Lay(pixels, grid, glow, from, to); sight.Learn(glow, x0, y0, x1, y1, from, to);
        }
        shots.Draw(pixels, grid, glow, dark ? sight : null);
        Companions();
        foreach (var c in sketch) pixels[c.Key.y * W + c.Key.x] = tones[(int)sketched << 8 | c.Value];
        if (measured != null)
        {
            var (a, b) = measured.Value; int far = Mathf.Max(1, Mathf.Max(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y)));
            for (int k = 0; k <= far; k++) pixels[Mathf.RoundToInt(Mathf.Lerp(a.y, b.y, k / (float)far)) * W + Mathf.RoundToInt(Mathf.Lerp(a.x, b.x, k / (float)far))] = new Color32(255, 217, 76, 255);
        }
        picture.Show(pixels, from, to);
        glow.Work(grid, x0, y0, x1, y1, dark ? sight : null);
    }

    // his eyes; lying down, by the ground
    Vector2Int EyeCell => new Vector2Int(player.Cx + Player.Wide / 2, player.Cy + (player.Down ? 6 : Player.Tall - 5));
    // where an actor stands that he does not see there is what is behind it: the backdrop, or the liquid it is in
    void Hide(Bodies.Body b, bool backed)
    {
        foreach (var (x, y) in b.cells)
        {
            if (sight.Shown(x, y, sight.Seen(x, y))) continue; int i = y * W + x, side = y * W + Mathf.Max(0, b.x0 - 1);
            pixels[i] = Core.Material.All[grid.mat[side]].kind == Kind.Liquid ? pixels[side] : backed ? behind[i] : tones[128];
        }
    }
    // whether what is there can be told about: its name, its life, a sign
    bool Tells(int x, int y) => !dark || sight == null || sight.Known(x, y) > .5f && (bodies.Holding(x, y) is not { Actor: true } || sight.Seen(x, y) > .3f);

    // the model moves as he does, and is drawn small, before the frame is put together
    void LateUpdate() { if (picture != null) { Pose(Mathf.Min(Time.deltaTime, .05f)); Follow(Mathf.Min(Time.deltaTime, .05f)); } }

    public void Pose(float dt)
    {
        if (player.Dead) { figure.Upright(); sight?.Look(new Vector2(figure.Facing, 0), false, dt); return; }
        // (what lies on him is no ground to him)
        bool Solid(int x, int y) { if (player.Down && (grid.Holds(player.Cx + Player.Wide / 2 + x, player.Cy + y) || player.Sunk >= 2 && y >= 0 && grid.KindAt(player.Cx + Player.Wide / 2 + x, player.Cy + y) == Kind.Powder)) return false; var kind = grid.KindAt(player.Cx + Player.Wide / 2 + x, player.Cy + y); return (kind == Kind.Static || kind == Kind.Powder) && grid.Get(player.Cx + Player.Wide / 2 + x, player.Cy + y) != Mat.Actor; }
        figure.aim = armed ? Aim : (Vector2?)null; figure.gunned = Gun != null; figure.stoned = Handy != null;
        figure.falls = player.Down ? player.Falls < 0 ? -1 : 1 : 0; figure.rising = player.Rising; figure.shoved = player.Staggers;
        sight?.Look(armed ? Aim : new Vector2(figure.Facing, 0), !player.Dead, dt);
        figure.Pose(dt, new Vector2(player.Vx, player.Vy) * 60, player.Grounded, player.Submerged, player.Pain, Solid);
    }

    void OnGUI()
    {
        if (picture == null) return;
        var (x, y, scale) = View();
        if (Event.current.type == EventType.Repaint)
        {
            if (!drawn) Draw();
            drawn = !SelfTest.Wanted;
            GUI.DrawTexture(new Rect(x, y, W * scale, H * scale), picture);
            if (!player.Dead && veil != null)
            {
                figure.outline.SetTexture("_Veil", Veil.rows);
                if (dark) { float seen = Mathf.Min(1, .75f + glow.Most(player.Cx + 5, player.Cy + 14)); GUI.color = new Color(seen * .97f, seen * .98f, seen); }
                Graphics.DrawTexture(new Rect(x + (player.Cx + Player.Wide / 2 - Figure.W / 2) * scale, y + (H - player.Cy + Figure.Below - Figure.H) * scale, Figure.W * scale, Figure.H * scale), figure.picture, figure.outline); GUI.color = Color.white;
            }
            // the light, over it; what of it falls outside the picture is cut off
            GUI.BeginClip(new Rect(x, y, W * scale, H * scale));
            var reach = glow.Reach * scale;
            GUI.DrawTexture(new Rect(0, H * scale - reach.y, reach.x, reach.y), glow.picture);
            GUI.EndClip();
            if (front != null && front.Shows) { front.Draw(); return; }      // alone over the room
            foreach (var (sx, sy, text) in signs) if (Tells((int)sx, (int)sy)) bar.Sign(new Vector2(x + sx * scale, y + (H - sy) * scale), text, scale > 1);
            if (lines) bar.Grid(x, y + H * scale, scale, W, H);
            if (vitals)
                foreach (var b in bodies.list)
                    if (b.barrel != null && b.cells.Count > 0 && Tells((b.x0 + b.x1) / 2, (b.y0 + b.y1) / 2)) bar.Life(new Vector2(x + (b.x0 + b.x1 + 1) * .5f * scale, y + (H - b.y1 - 1) * scale), 14 * scale, b.barrel.life, b.barrel.pace);
            foreach (var o in bodies.harms.all)
            {
                if (o.who != player && (o.who as Bodies.Body ?? bodies.list.Find(b => b.barrel != null && b.barrel == o.who)) is { cells.Count: > 0 } him && !Tells((him.x0 + him.x1) / 2, (him.y0 + him.y1) / 2)) continue;
                // over the bar of its life, if it shows one
                float gone = Mathf.Max(0, o.since - Harms.Window) / (float)Harms.Fading; bool bar_ = vitals && o.who is Bodies.Barrel;
                bar.Harm(new Vector2(x + o.over.x * scale, y + (H - o.over.y) * scale - (bar_ ? 46 : 14) - gone * 26), o.says, 20 + Mathf.Min(10, o.sum / 20f) + o.pop * 7, 1 - gone);
            }
            if (measured != null)
            {
                var (a, b) = measured.Value; var low = Vector2Int.Min(a, b); var high = Vector2Int.Max(a, b) + Vector2Int.one;
                bar.Measure(new Rect(x + low.x * scale, y + (H - high.y) * scale, (high.x - low.x) * scale, (high.y - low.y) * scale), new Vector2(x + (b.x + .5f) * scale, y + (H - b.y - .5f) * scale), Measure());
            }
        }
        if (armed && Near() is Bodies.Body near)
        {
            var on = near.physics.position * CellsPerMetre; bool room = System.Array.IndexOf(pack.items, null) >= 0 || System.Array.IndexOf(pack.bag, null) >= 0;
            bar.Sign(new Vector2(x + on.x * scale, y + (H - on.y - 14) * scale), room ? "E  " + near.prop.name : near.prop.name + ": no hay lugar", true);
        }
        bar.Draw(Pointer, armed ? "Clic disparar   Clic derecho tirar el ítem   1 a 8 o rueda elegir   " + Input.Name(KeyCode.E) + " levantar   " + Input.Name(KeyCode.Tab) + " inventario   " + Input.Name(KeyCode.LeftControl) + " dibujar     " + Input.Name(KeyCode.A) + " " + Input.Name(KeyCode.D) + " caminar   " + Input.Name(KeyCode.Space) + " saltar, y mantenido volar   " + Input.Name(KeyCode.S) + " hundirse   Z ver toda la sala   G jugador al mouse   C reiniciar   ESC pausa" : "" + Input.Name(KeyCode.LeftControl) + " disparar   " + Input.Name(KeyCode.Tab) + " inventario   Pincel " + radius + "  (rueda)   SHIFT trazo recto   Z ver toda la sala     " + Input.Name(KeyCode.A) + " " + Input.Name(KeyCode.D) + " caminar   " + Input.Name(KeyCode.Space) + " saltar, y mantenido volar   " + Input.Name(KeyCode.S) + " hundirse   G jugador al mouse   B caja   ESC pausa", Pointed());
        if (armed && Gun != null) bar.Gauge(2, Gun.energy / Gun.most, "Energía " + Mathf.FloorToInt(Gun.energy) + " / " + Gun.most, new Color(.2f, .25f, .45f), new Color(.2f, .5f, .8f));
        if (player.Air < 1 && !player.Dead) bar.Gauge(armed && Gun != null ? 3 : 2, player.Air, "Aire " + Mathf.CeilToInt(player.Air * 100) + "%", new Color(.6f, .2f, .2f), new Color(.2f, .6f, .75f));
        if (player.Gold > 0) bar.Gauge(2 + (armed && Gun != null ? 1 : 0) + (player.Air < 1 && !player.Dead ? 1 : 0), 1, "Oro " + player.Gold, new Color(.5f, .35f, .08f), new Color(.62f, .43f, .1f));
        bar.Gauge(1, player.Fuel, "Plasma " + Mathf.CeilToInt(player.Fuel * 100) + "%" + (endless ? "  (infinito)" : ""), new Color(.4f, .2f, .65f), new Color(.3f, .45f, .85f));
        bar.Gauge(0, player.Health / (float)Player.Full, player.Dead ? "Muerto" : "Vida " + player.Health + (immortal ? "  (inmortal)" : ""), new Color(.75f, .15f, .15f), new Color(.2f, .55f, .25f));
        if (armed) menu.Draw(Pointer);
    }
}
