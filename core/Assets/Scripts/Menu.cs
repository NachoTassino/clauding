using System;
using System.Collections.Generic;
using Core;
using UnityEngine;

// What he carries, on the screen, laid out as in Noita: along the top his weapons and the items at hand; with the menu
// open, the backpack too, and the weapons one under another with their slots, to move things about; and all about a weapon beside the pointer when it
// is over one. At the right, the catalogue of the sandbox: all there is, to take as much of it as wanted. Places are in a window 1920 wide, and shrink with it
public class Menu
{
    readonly App app;
    public bool open;
    public Spot? dragged;
    const float Side = 54, Step = 60, Left = 60, Top = 62, Wide = 440;
    static float Scale => Screen.width / 1920f;
    readonly Texture2D white;
    readonly Dictionary<string, Texture2D> pictures = new Dictionary<string, Texture2D>();
    GUIStyle text;

    public Menu(App app) { this.app = app; white = new Texture2D(1, 1); white.SetPixel(0, 0, Color.white); white.Apply(); Stock(); }

    static int Rows(Weapon w) => (w.slots.Length + 6) / 7;
    // the weapon's piece of the panel; empty when there is none
    Rect Card(int k)
    {
        float y = 156;
        for (int i = 0; i < k; i++) if (app.pack.arms[i] != null) y += 96 + Rows(app.pack.arms[i]) * Step;
        return app.pack.arms[k] == null ? default : new Rect(Left - 2, y, Wide, 90 + Rows(app.pack.arms[k]) * Step);
    }

    public IEnumerable<(Spot spot, Rect at)> Spots()
    {
        for (int i = 0; i < app.pack.arms.Length; i++) yield return (new Spot(Place.Arm, i), new Rect(Left + i * Step, Top, Side, Side));
        for (int i = 0; i < app.pack.items.Length; i++) yield return (new Spot(Place.Item, i), new Rect(Left + 260 + i * Step, Top, Side, Side));
        if (!open) yield break;
        for (int i = 0; i < shelf.Count; i++) yield return (new Spot(Place.Shelf, i), shelf[i].at);
        for (int i = 0; i < app.pack.bag.Length; i++) yield return (new Spot(Place.Bag, i), new Rect(Left + 512 + i * Step, Top, Side, Side));
        for (int k = 0; k < app.pack.arms.Length; k++)
        {
            var card = Card(k);
            for (int i = 0; app.pack.arms[k] != null && i < app.pack.arms[k].slots.Length; i++) yield return (new Spot(Place.Slot, i, k), new Rect(card.x + 12 + i % 7 * Step, card.y + 82 + i / 7 * Step, Side, Side));
        }
    }

    // ---- the catalogue
    readonly List<(object thing, Rect at)> shelf = new List<(object, Rect)>();
    readonly List<(string text, float y)> heads = new List<(string, float)>();
    readonly List<(string text, Rect at, Action does, Func<bool> lit)> buttons = new List<(string, Rect, Action, Func<bool>)>();
    const float Aisle = 1180, Broad = 12 * Step + 12;
    float foot;                                                        // where it ends
    string says = "";                                                  // what the last click could not do

    void Stock()
    {
        float y = 200; var dice = new System.Random(3);
        void Row(string head, IEnumerable<object> things)
        {
            heads.Add((head, y)); y += 28; int n = 0;
            foreach (var t in things) { shelf.Add((t, new Rect(Aisle + 12 + n % 12 * Step, y + n / 12 * Step, Side, Side))); n++; }
            y += (n + 11) / 12 * Step + 14;
        }
        Row("PROYECTILES", Projectile.All);
        Row("MÓDULOS", Array.FindAll(Module.All, m => m.draws == 1)); Row("DISPARO MÚLTIPLE", Array.FindAll(Module.All, m => m.draws > 1));
        Row("ARMAS", Array.ConvertAll(WeaponType.All, t => new Weapon(t, dice))); Row("ÍTEMS", new object[] { Item.Rock });
        float x = Aisle + 12; y += 4;
        void Button(string text, float wide, Action does, Func<bool> lit = null) { buttons.Add((text, new Rect(x, y, wide, 34), does, lit)); x += wide + 12; }
        Button("Energía infinita", 170, () => app.limitless = !app.limitless, () => app.limitless);
        Button("Vaciar mochila", 160, () => Array.Clear(app.pack.bag, 0, app.pack.bag.Length));
        Button("Vaciar arma en mano", 200, () => { if (app.held < app.pack.arms.Length && app.pack.arms[app.held] != null) { var w = app.pack.arms[app.held]; Array.Clear(w.slots, 0, w.slots.Length); w.Changed(); } });
        foot = y + 46;
    }
    public Vector2 Middle(string button) => buttons.Find(b => b.text == button).at.center * Scale;      // for the self-test
    public Spot On(object thing) => new Spot(Place.Shelf, shelf.FindIndex(e => e.thing == thing || thing is WeaponType t && e.thing is Weapon w && w.type == t));

    object At(Spot s) => s.place == Place.Shelf ? shelf[s.index].thing : app.pack[s];
    // off the shelf there is always another: of a weapon, one with numbers of its own
    static object Another(object thing) => thing is Weapon w ? new Weapon(w.type, new System.Random()) : thing;

    // where the pointer (in pixels of the window) is
    public Spot? Under(Vector2 mouse) { foreach (var (spot, at) in Spots()) if (at.Contains(mouse / Scale)) return spot; return null; }
    public Vector2 Middle(Spot s) { foreach (var (spot, at) in Spots()) if (spot.Is(s)) return at.center * Scale; return default; }      // for the self-test

    // the button goes down on something and is let go over where it is to go; let go where it was, it is taken in his hands, or off the
    // shelf into the first place that suits it
    public void Press(Vector2 mouse)
    {
        says = "";
        foreach (var (_, at, does, _) in buttons) if (open && at.Contains(mouse / Scale)) { does(); return; }
        var s = Under(mouse); dragged = s != null && At(s.Value) != null ? s : null;
    }
    public void Release(Vector2 mouse)
    {
        if (dragged == null) return;
        var from = dragged.Value; var to = Under(mouse); dragged = null;
        if (to == null) return;
        if (from.place == Place.Shelf)
        {
            var thing = Another(At(from));
            if (to.Value.place != Place.Shelf) app.pack.Put(thing, to.Value); else if (from.Is(to.Value) && !app.pack.Stow(thing)) says = thing is Weapon ? "Ya tenés cuatro armas: arrastrala sobre una" : "No hay lugar en la mochila";
        }
        else if (to.Value.place == Place.Shelf) return;
        else if (!from.Is(to.Value)) app.pack.Move(from, to.Value);
        else if (from.place == Place.Arm) app.held = from.index;
        else if (from.place == Place.Item) app.held = app.pack.arms.Length + from.index;
    }
    // the other button takes out what is there, for good: it is a sandbox, and there is more on the shelf
    public void Empty(Vector2 mouse) { var s = Under(mouse); if (open && s != null && s.Value.place != Place.Shelf) app.pack.Put(null, s.Value); }

    // ---- how it looks
    static readonly Color Line = new Color(.36f, .36f, .45f), Ground = new Color(.07f, .07f, .1f, .9f), Gold = new Color(1, .78f, .25f), Faint = new Color(.66f, .67f, .74f), Good = new Color(.5f, .95f, .55f), Bad = new Color(1, .5f, .48f);
    // the drawing of each part, in its own colour; 'w' is white
    static readonly Dictionary<Part, string> Looks = new Dictionary<Part, string>
    {
        [Projectile.Bolt] = "............/........###./.......#ww##/......#www##/.....##ww##./....+#####../...+++##..../..+++......./.++........./++........../............/............",
        [Projectile.Trigger] = "............/........###./.......#ww##/......#www##/.....##ww##./....+#####../...+++##..../..+++......./.++......w../++......w#w./.........w../............",
        [Projectile.Timed] = "............/........###./.......#ww##/......#www##/.....##ww##./....+#####../...+++##..../..+++......./.++.....www./++......w#w./........www./............",
        [Projectile.Ball] = "............/.+........../..+.....###./...+...#ww##/....+..#ww##/.....+.####./.....+.+##../......+...../............/############/............/............",
        [Projectile.Sphere] = "............/.....++...../...++##++.../..+######+../..+##ww##+../.+##wwww##+./.+##wwww##+./..+##ww##+../..+######+../...++##++.../.....++...../............",
        [Projectile.Orb] = ".....++...../...++++++.../..+######+../.+########+./.+##wwww##+./++##wwww##++/++##wwww##++/.+##wwww##+./.+########+./..+######+../...++++++.../.....++.....",
        [Projectile.Heavy] = "............/.......####./......#wwww#/.....##wwww#/....###wwww#/...++######./..++++####../.++++++...../.++++......./++++......../++........../............",
        [Projectile.Saw] = "......w...../...w..ww..../..wwwwww.w../...w####www./.ww######w../www##++##w../..w##++##www/..w######ww./.www####w.../..w.wwwwww../....ww..w.../.....w......",
        [Projectile.Pellets] = "............/.........##./.......+#w#./.....++.##../...++......./.........##./.....+++#w#./.........##./...++......./.....++.##../.......+#w#./.........##.",
        [Projectile.Digger] = "............/......####../....###..##./...##.....#./..#...##..#./.....##...../....##....../...##......./..##......../.##........./............/............",
        [Projectile.Blaster] = "............/..########../.##......##./.#........#./.....ww...../....#ww#..../....####..../....+##+..../....+##+..../....+##+..../.....++...../............",
        [Projectile.Drill] = "............/............/............/............/...#######../wwwwwwwwwww./wwwwwwwwwwww/...#######../............/............/............/............",
        [Projectile.Fire] = "......+...../.....+#...../..+..##..+../..##.###+#../.+#######+../.########+../.##wwww##+../##wwwwww##../##wwwwww##../.##wwww##.../..######..../............",
        [Projectile.Rocket] = "............/......#####./.....##www#./....#wwwww#./...##ww#ww#./.####wwww##./.#..#####.../...+.###..../..+++.#...../.+++..#...../.++........./............",
        [Projectile.Dynamite] = "........w.../.......+..../......+...../..####+##.../..#.##.##.../..#.##.##.../..wwwwwww.../..#.##.##.../..#.##.##.../..#.##.##.../..#######.../............",
        [Projectile.Bomb] = "........ww../.......+..w./......++..../....####..../...######.../..##w#####../..#ww#####../..########../..########../...######.../....####..../............",
        [Projectile.Acid] = "............/.....#....../....##....../....###...../...#####..../..#######.../.##w######../.#ww######../.#ww######../.#########../..#######.../....###.....",
        [Projectile.Ice] = ".....#....../..#..#..#.../...#.#.#..../....###...../.#..###..#../..##www##.../...#www#..../..##www##.../.#..###..#../....###...../...#.#.#..../..#..#..#...",
        [Projectile.Lightning] = "............/.......###../......###.../.....###..../....###...../...#######../......###.../.....##...../....##....../...##......./..#........./............",
        [Projectile.Void] = "............/.....##.#.../..###kk###../.##kkkkkk##./.##kkkkkk##./##kkkkkkkk#./##kkkkkkkk#./..#kkkkkk#../..#kkkkkk#../...##kk##.../....#####.../.....##.....",
        [Module.Faster] = "............/............/.##..##...../..##..##..../...##..##.../....##..##../....##..##../...##..##.../..##..##..../.##..##...../............/............",
        [Module.Slower] = "............/............/.....##..##./....##..##../...##..##.../..##..##..../..##..##..../...##..##.../....##..##../.....##..##./............/............",
        [Module.Homing] = "....#..../..##.##../.#.....#./.#..w..#./#..www..#/.#..w..#./.#.....#./..##.##../....#....",
        [Module.Magnet] = "........./....#..../...#.#.../..#...#../.#..w..#./..#...#../...#.#.../....#..../.........",
        [Module.Pierce] = "....#..../....#..../....#..w./....#..ww/wwwwwwwww/....#..ww/....#..w./....#..../....#....",
        [Module.Bounce] = "......#../.....#.#./#...#...#/#...#..../.#.#...../.#.#...../..#....../wwwwwwwww/.........",
        [Module.Harder] = "....#..../...###.../..#####../.#######./...###.../...###.../...###.../...###.../.........",
        [Module.Heavy] = "...###.../...#.#.../..#####../.#######./.#######./#########/#########/#########/.........",
        [Module.Quick] = "..####.#./.#....##./#....###./#......../#...w..../#...ww..#/.#.....#./..#####../.........",
        [Module.Focus] = "#.......#/.#.....#./..#...#../...#.#.../....w..../....w..../....w..../....w..../....w....",
        [Module.Longer] = "..#####../.#..w..#./#...w...#/#...w...#/#...www.#/#.......#/#.......#/.#.....#./..#####..",
        [Module.Bursting] = "#...#...#/.#..#..#./..#.#.#../...www.../###www###/...www.../..#.#.#../.#..#..#./#...#...#",
        [Module.Giver] = "....#..../...###.../..##w##../.###w###./.#wwwww#./.###w###./.###w###./..#####../.........",
        [Module.Burning] = "...#...../...##..../..###..#./.####.##./.#######./##www####/##wwww##./.##ww##../..####...",
        [Module.Dripping] = "..#....../.###...../.###...#./..#...###/......###/..#....#./.###...../.###...../..#......",
        [Module.Two] = ".......##/.....##../...##..../###....../#......../###....../...##..../.....##../.......##",
        [Module.Three] = ".....####/...##..../.##....../#......../#########/#......../.##....../...##..../.....####",
        [Module.Four] = "....#####/..##...../##....###/##.###.../###....../##.###.../##....###/..##...../....#####",
    };
    static Color Hue(Part p) => new Color((p.colour >> 16) / 255f, (p.colour >> 8 & 255) / 255f, (p.colour & 255) / 255f);
    public static Texture2D Look(Part p) => Toolbar.Icon(Looks[p], Hue(p));

    void Box(Rect r, Color c) { GUI.color = c; GUI.DrawTexture(r, white); GUI.color = Color.white; }
    void Frame(Rect r, Color edge, Color inside, float thick = 2) { Box(new Rect(r.x - thick, r.y - thick, r.width + 2 * thick, r.height + 2 * thick), edge); Box(r, inside); }
    void Say(float x, float y, string what, Color colour, int size = 18)
    {
        text ??= new GUIStyle(GUI.skin.label) { padding = new RectOffset(), wordWrap = false, alignment = TextAnchor.UpperLeft };
        text.fontSize = size; text.normal.textColor = colour; GUI.Label(new Rect(x, y, 900, 40), what, text);
    }
    float Width(string what, int size) { text.fontSize = size; return text.CalcSize(new GUIContent(what)).x; }

    Texture2D Picture(string drawing) => pictures.TryGetValue(drawing, out var p) ? p : pictures[drawing] = Toolbar.Icon(drawing);
    Texture2D Picture(object thing)
    {
        if (thing is Weapon w) return Picture(App.Drawings[Array.IndexOf(WeaponType.All, w.type)]);
        if (thing is Item item) return pictures.TryGetValue(item.name, out var p) ? p : pictures[item.name] = Prop.Of(item).Icon();
        var part = (Part)thing; return pictures.TryGetValue(part.name, out var q) ? q : pictures[part.name] = Look(part);
    }
    // the modules lie on blue, to tell them from the projectiles
    static Color Bed(object thing) => thing is Module ? new Color(.12f, .19f, .34f) : new Color(.13f, .13f, .17f);
    void Thing(object thing, Rect at, float faded = 1)
    {
        var p = Picture(thing); float s = (at.width - 12) / Mathf.Max(p.width, p.height), w = p.width * s, h = p.height * s;
        GUI.color = new Color(1, 1, 1, faded); GUI.DrawTexture(new Rect(at.center.x - w / 2, at.center.y - h / 2, w, h), p); GUI.color = Color.white;
    }

    public void Draw(Vector2 mouse)
    {
        var keep = GUI.matrix; GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1));
        var at = mouse / Scale; var pack = app.pack; var over = Under(mouse); object seen = over != null ? At(over.Value) : null;
        Say(Left, 24, "ARMAS", Color.white, 22); Say(Left + 260, 24, "ÍTEMS", Color.white, 22);
        Frame(new Rect(Left - 6, Top - 6, Step * 4 + 6, Step + 6), Line, Ground); Frame(new Rect(Left + 254, Top - 6, Step * 4 + 6, Step + 6), Line, Ground);
        if (open) { Say(Left + 512, 24, "MOCHILA", Color.white, 22); Frame(new Rect(Left + 506, Top - 6, Step * 16 + 6, Step + 6), Line, Ground); }

        if (open)
        {
            Frame(new Rect(Aisle, 156, Broad, foot - 156), Line, Ground);
            Say(Aisle + 12, 166, "CATÁLOGO", Color.white, 20); Say(Aisle + 130, 169, says != "" ? says : "clic: a la mochila     arrastrar: a su lugar     clic derecho sobre lo tuyo: sacarlo", says != "" ? Bad : Faint, 15);
            foreach (var (head, y) in heads) Say(Aisle + 12, y + 4, head, Faint, 15);
            foreach (var (label, r, _, lit) in buttons) { bool on = lit != null && lit(); Frame(r, on ? Gold : r.Contains(at) ? Faint : Line, new Color(.16f, .16f, .21f)); Say(r.x + (r.width - Width(label, 17)) / 2, r.y + 7, label, on ? Gold : Color.white, 17); }
        }
        if (open)
            for (int k = 0; k < pack.arms.Length; k++)
            {
                var w = pack.arms[k]; if (w == null) continue;
                var card = Card(k); Frame(card, k == app.held ? Gold : Line, Ground);
                Thing(w, new Rect(card.x + 10, card.y + 6, 76, 70));
                Say(card.x + 104, card.y + 8, w.type.name, Color.white, 20); Say(card.x + 104, card.y + 32, "Por disparo", Faint); Say(card.x + 300, card.y + 32, w.shots.ToString(), Color.white);
                Say(card.x + 104, card.y + 52, "Energía", Faint); Say(card.x + 300, card.y + 52, Mathf.FloorToInt(w.energy) + " / " + w.most, Color.white);
                if (over == null && dragged == null && card.Contains(at)) seen = w;
            }

        foreach (var (spot, r) in Spots())
        {
            var thing = At(spot); bool mine = spot.place == Place.Arm && spot.index == app.held || spot.place == Place.Item && pack.arms.Length + spot.index == app.held;
            bool takes = dragged != null && spot.place != Place.Shelf && (dragged.Value.place == Place.Shelf ? Pack.Fits(At(dragged.Value), spot.place) && (spot.place != Place.Slot || pack.arms[spot.of] != null) : pack.May(dragged.Value, spot));
            Frame(r, takes ? Good : mine ? Gold : over != null && over.Value.Is(spot) ? Faint : new Color(.24f, .24f, .31f), Bed(thing));
            if (thing != null) Thing(thing, r, dragged != null && dragged.Value.Is(spot) && spot.place != Place.Shelf ? .25f : 1);
            if (spot.place == Place.Arm || spot.place == Place.Item) Say(r.x + 4, r.y + 1, (spot.index + 1 + (spot.place == Place.Item ? pack.arms.Length : 0)).ToString(), Faint, 13);
            if (spot.place == Place.Arm && thing is Weapon w)
            {
                // its energy, and over it how its recharge goes
                Box(new Rect(r.x, r.yMax - 5, r.width * w.energy / w.most, 5), new Color(.3f, .6f, .95f));
                if (w.reload > 0) Box(new Rect(r.x, r.yMax - 10, r.width * (1 - w.reload / (float)w.recharge), 4), new Color(.95f, .55f, .25f));
            }
        }

        if (dragged != null) Thing(At(dragged.Value), new Rect(at.x - Side / 2, at.y - Side / 2, Side, Side));
        else if (seen is Weapon about) Detail(about, at);
        else if (seen != null) Name(seen, at);
        GUI.matrix = keep;
    }

    void Name(object thing, Vector2 at)
    {
        var lines = new List<string>(); string name;
        if (thing is Part part)
        {
            string Signed(int steps) => (steps < 0 ? "−" : "+") + (Mathf.Abs(steps) / 60f).ToString("0.00") + " s";
            name = part.name; lines.Add(part.about); lines.Add("Energía  " + (part.energy < 0 ? "devuelve " + -part.energy : part.energy.ToString()));
            if (part is Projectile p) { if (p.harm + p.splash > 0) lines.Add("Daño  " + (p.harm + p.splash) + (p.count > 1 ? " cada uno" : "") + (p.splash > 0 && p.hole > 3 ? ", y " + p.splash + " alrededor" : "") + (p.fades ? ", menos si pierde velocidad" : "")); if (p.slowest > 0) lines.Add("Velocidad  " + Mathf.Round((p.slowest + p.fastest) * 30) + " celdas/s"); if (p.blast > 0) lines.Add("Explosión  " + p.blast + " celdas de radio"); }
            if (part is Module m)
            {
                if (m.speed != 1) lines.Add("Velocidad  ×" + m.speed); if (m.harm != 0) lines.Add("Daño  " + (m.harm < 0 ? "−" : "+") + Mathf.Abs(m.harm));
                if (m.wide != 0) lines.Add("Radio  +" + m.wide + " celdas, y +" + m.splash + " de daño alrededor"); if (m.bounces != 0) lines.Add("Rebotes  +" + m.bounces); if (m.life != 0) lines.Add("Duración  +" + (m.life / 60f).ToString("0.00") + " s");
            }
            if (part.delay != 0) lines.Add("Tiempo de disparo  " + Signed(part.delay)); if (part.recharge != 0) lines.Add("Tiempo de recarga  " + Signed(part.recharge));
            if (part.spread != 0) lines.Add("Dispersión  " + (part.spread < 0 ? "−" : "+") + Mathf.Abs(part.spread) + "°");
        }
        else { var item = (Item)thing; name = item.name; lines.Add(item.about); }
        float wide = Width(name, 20); foreach (var line in lines) wide = Mathf.Max(wide, Width(line, 18)); wide += 32;
        var r = new Rect(Mathf.Min(at.x + 18, 1912 - wide), Mathf.Min(at.y + 22, Screen.height / Scale - 54 - lines.Count * 23), wide, 46 + lines.Count * 23);
        Frame(r, Line, new Color(.05f, .05f, .07f, .97f)); Say(r.x + 16, r.y + 8, name, Color.white, 20);
        for (int i = 0; i < lines.Count; i++) Say(r.x + 16, r.y + 36 + i * 23, lines[i], i == 0 ? Faint : Color.white);
    }

    // all of its numbers. In green what is better than in the weapon in his hands, in red what is worse
    static readonly (string icon, string name, Func<Weapon, float> of, Func<Weapon, string> says, int better)[] Numbers =
    {
        ("....#####/....#...#/#####...#/#...#...#/#...#####/#...#..../#...#..../#####..../.........", "Por disparo", w => w.shots, w => w.shots.ToString(), 1),
        ("........./........./........./........./##.##.##./##.##.##./........./........./.........", "Tiempo de disparo", w => w.delay, w => (w.delay / 60f).ToString("0.00") + " s", -1),
        ("..####.#./.#....##./#....###./#......../#......../#.......#/.#.....#./..#####../.........", "Tiempo de recarga", w => w.recharge, w => (w.recharge / 60f).ToString("0.00") + " s", -1),
        ("....#..../....#..../...###.../..#####../.#######./.#######./.#######./..#####../.........", "Energía máxima", w => w.most, w => w.most.ToString("0"), 1),
        (".....##../....##.../...##..../..######./.....##../....##.../...##..../...#...../.........", "Carga de energía", w => w.charge, w => w.charge.ToString("0") + "/s", 1),
        ("#########/#.......#/#.#.#.#.#/#.......#/#########/#.......#/#.#.#.#.#/#.......#/#########", "Ranuras", w => w.slots.Length, w => w.slots.Length.ToString(), 1),
        (".......##/.....##../...##..../.##....../#......../.##....../...##..../.....##../.......##", "Dispersión", w => w.spread, w => w.spread.ToString("0.0") + "°", -1),
    };

    void Detail(Weapon w, Vector2 at)
    {
        int rows = (w.slots.Length + 7) / 8; float wide = 400, tall = 82 + Numbers.Length * 25 + rows * 44 + 10; var hand = app.held < app.pack.arms.Length ? app.pack.arms[app.held] : null;
        var r = new Rect(Mathf.Min(at.x + 20, 1912 - wide), Mathf.Min(at.y + 24, Screen.height / Scale - tall - 8), wide, tall);
        Frame(r, Line, new Color(.05f, .05f, .07f, .97f));
        Say(r.x + 18, r.y + 12, w.type.name.ToUpper(), Color.white, 22); Say(r.x + 18, r.y + 38, w.type.about, Faint, 16);
        float y = r.y + 70;
        foreach (var (icon, name, of, says, better) in Numbers)
        {
            GUI.DrawTexture(new Rect(r.x + 18, y + 1, 18, 18), Picture(icon)); Say(r.x + 48, y, name, Faint);
            float more = hand == null ? 0 : (float)Math.Round(of(w) - of(hand), 2) * better;
            Say(r.x + 230, y, says(w), more > 0 ? Good : more < 0 ? Bad : Color.white); y += 25;
        }
        Thing(w, new Rect(r.x + 306, r.y + 100, 84, 84));
        for (int i = 0; i < w.slots.Length; i++)
        {
            var s = new Rect(r.x + 20 + i % 8 * 45, y + 10 + i / 8 * 44, 36, 36);
            Frame(s, new Color(.24f, .24f, .31f), Bed(w.slots[i])); if (w.slots[i] != null) Thing(w.slots[i], s);
        }
    }
}
