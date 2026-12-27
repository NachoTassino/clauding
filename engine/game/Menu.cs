using System;
using System.Collections.Generic;
using Core;
using Engine;

// What he carries, on the screen, laid out as in Noita: along the top his weapons and the items at hand; with the menu
// open, the backpack too, and the weapons one under another with their slots, to move things about; and all about a weapon beside the pointer when it
// is over one. At the right, the catalogue of the sandbox: all there is, to take as much of it as wanted. Places are in a window 1920 wide, and shrink with it
public class Menu
{
    readonly App app;
    public bool open;
    public Spot? dragged;
    internal Deco swap;                                                // the weapon he is to leave one of his for, while he chooses which: see Choosing in Arms.cs
    const float Side = 54, Step = 60, Left = 60, Wide = 440;
    static float Scale => Screen.width / 1920f * small; static float small = 1;      // small: while the card of what lies before him is drawn
    // what goes along the top is laid out in dots (see Hud), so that it is as large as the panel at the other side; the rest keeps clear of it
    internal const int Edge = 3; const int Well = 22, Pace_ = 24, Four = 4 * Pace_ + 6, High = 35, Pack_ = Edge + 2 * Four + 4;
    // (the backpack goes in one row up to his life: in a narrow window its wells are closer and smaller)
    static int Close => Mathf.Clamp((Hud.Wide - App.Panel_ - 2 * Edge - Pack_ - 6) / 16, 16, Pace_);
    static Rect Dots(float x, float y, float w, float h) => new Rect(x * Hud.T / Scale, y * Hud.T / Scale, w * Hud.T / Scale, h * Hud.T / Scale);
    static float Down => Mathf.Max(0, (Edge + High + 14) * Hud.T / Scale + 14 - 156); static Rect Low(Rect r) => new Rect(r.x, r.y + Down, r.width, r.height);
    readonly Texture2D white;
    readonly Dictionary<string, Texture2D> pictures = new Dictionary<string, Texture2D>();
    GUIStyle text;

    public Menu(App app) { this.app = app; white = new Texture2D(1, 1); white.SetPixel(0, 0, Color.white); white.Apply(); Stock(); }

    // (a weapon of many slots has them smaller, or four of those would not go in the window)
    static bool Crowded(Weapon w) => w.slots.Length > 14; static float Slots(Weapon w) => Crowded(w) ? (w.slots.Length + 11) / 12 * 35 + 4 : (w.slots.Length + 6) / 7 * Step;
    // the weapon's piece of the panel; empty when there is none
    Rect Card(int k)
    {
        float y = 156 + Down;
        for (int i = 0; i < k; i++) if (app.pack.arms[i] != null) y += 96 + Slots(app.pack.arms[i]);
        return app.pack.arms[k] == null ? default : new Rect(Left - 2, y, Wide, 90 + Slots(app.pack.arms[k]));
    }

    public IEnumerable<(Spot spot, Rect at)> Spots()
    {
        for (int i = 0; i < app.pack.arms.Length; i++) yield return (new Spot(Place.Arm, i), Dots(Edge + 4 + i * Pace_, Edge + 4, Well, Well));
        for (int i = 0; i < app.pack.items.Length; i++) yield return (new Spot(Place.Item, i), Dots(Edge + Four + 6 + i * Pace_, Edge + 4, Well, Well));
        if (!open) yield break;
        for (int i = 0; app.Tools && i < shelf.Count; i++) if (shelf[i].page == page) yield return (new Spot(Place.Shelf, i), Low(shelf[i].at));
        for (int i = 0; i < app.pack.bag.Length; i++) yield return (new Spot(Place.Bag, i), Dots(Pack_ + 4 + i * Close, Edge + (High - Close + 3) / 2, Close - 2, Close - 2));
        for (int k = 0; k < app.pack.arms.Length; k++)
        {
            var card = Card(k);
            for (int i = 0; app.pack.arms[k] != null && i < app.pack.arms[k].slots.Length; i++) yield return (new Spot(Place.Slot, i, k), Crowded(app.pack.arms[k]) ? new Rect(card.x + 12 + i % 12 * 35, card.y + 82 + i / 12 * 35, 31, 31) : new Rect(card.x + 12 + i % 7 * Step, card.y + 82 + i / 7 * Step, Side, Side));
        }
    }

    // ---- the catalogue
    // in pages, or there would be no room
    readonly List<(object thing, Rect at, int page)> shelf = new List<(object, Rect, int)>(); internal int page; internal static readonly string[] Pages = { "Disparos", "Con gatillo", "Con temporizador", "Campos y materia", "Módulos", "Armas" };
    readonly List<(string text, string about, Rect at, uint ground, int page)> heads = new List<(string, string, Rect, uint, int)>();
    readonly List<(string text, Rect at, Action does, Func<bool> lit)> buttons = new List<(string, Rect, Action, Func<bool>)>();
    const float Aisle = 1180, Broad = 732, Small = 46, Pace = 50; const int Across = 14;
    float foot;                                                        // where it ends
    string says = "";                                                  // what the last click could not do

    void Stock()
    {
        const float Near = Aisle + 18; float y = 0, low = 0; int leaf = 0; var dice = new System.Random(3);
        // one kind along the whole width, or two side by side
        void Row(float x, int across, string head, string about, uint ground, object[] things)
        {
            int rows = (things.Length + across - 1) / across; heads.Add((head, about, new Rect(x - 4, y, across * Pace + 4, 26 + rows * Pace), ground, leaf));
            for (int n = 0; n < things.Length; n++) shelf.Add((things[n], new Rect(x + n % across * Pace, y + 24 + n / across * Pace, Small, Small), leaf)); y += 34 + rows * Pace; low = Mathf.Max(low, y);
        }
        void Page(int which) { leaf = which; y = 240; }
        void Kind(Sort sort, Predicate<Part> which = null) { var (name, about, ground) = Part.Sorts[(int)sort]; Row(Near, Across, name, about, ground, Array.FindAll(Part.All, p => p.sort == sort && (which == null || which(p)))); }
        
        bool Plain(Part p) => p is not Projectile { of: not null }; bool Trigger(Part p) => p is Projectile { of: not null, timer: 0 }; bool Timer(Part p) => p is Projectile { of: not null, timer: > 0 };
        Page(0); Kind(Sort.Projectile, Plain); for (int k = 1; k < 3; k++) { Page(k); foreach (var sort in new[] { Sort.Projectile, Sort.Static, Sort.Matter }) if (Array.Exists(Part.All, p => p.sort == sort && (k == 1 ? Trigger(p) : Timer(p)))) Kind(sort, k == 1 ? Trigger : Timer); }
        Page(3); Kind(Sort.Static, Plain); Kind(Sort.Matter, Plain); Page(4); foreach (var sort in new[] { Sort.Modifier, Sort.Multiple, Sort.Utility, Sort.Other, Sort.Passive }) Kind(sort);
        Page(5); var byLevel = new List<WeaponType>(WeaponType.All); byLevel.Sort((a, b) => a.level != b.level ? a.level - b.level : a.family - b.family); Row(Near, Across, "ARMAS", "por nivel, del 1 al 8", 0x22222a, byLevel.ConvertAll(t => (object)new Weapon(t, dice)).ToArray()); Row(Near, Across, "ÍTEMS", "", 0x22222a, Array.ConvertAll(Item.All, i => (object)i));
        float x = Aisle + 12; y = 196;
        void Button(string text, float wide, Action does, Func<bool> lit = null) { buttons.Add((text, new Rect(x, y, wide, 34), does, lit)); x += wide + 12; }
        for (int k = 0; k < Pages.Length; k++) { int to = k; Button(Pages[k], new[] { 92, 112, 154, 158, 88, 70 }[k], () => page = to, () => page == to); x -= 6; }
        x = Aisle + 12; y = low + 6;
        Button("Energía infinita", 170, () => app.limitless = !app.limitless, () => app.limitless);
        Button("Vaciar mochila", 160, () => Array.Clear(app.pack.bag, 0, app.pack.bag.Length));
        Button("Vaciar arma en mano", 200, () => { if (app.held < app.pack.arms.Length && app.pack.arms[app.held] != null) { var w = app.pack.arms[app.held]; Array.Clear(w.slots, 0, w.slots.Length); w.Changed(); } });
        foot = y + 46;
    }
    public Vector2 Middle(string button) => Low(buttons.Find(b => b.text == button).at).center * Scale;      // for the self-test
    // (and turns to its page)
    public Spot On(object thing) { int k = shelf.FindIndex(e => e.thing == thing || thing is WeaponType t && e.thing is Weapon w && w.type == t); if (k >= 0) page = shelf[k].page; return new Spot(Place.Shelf, k); }

    object At(Spot s) => s.place == Place.Shelf ? shelf[s.index].thing : app.pack[s];
    // off the shelf there is always another: of a weapon, one with numbers of its own
    static object Another(object thing) => thing is Weapon w ? Weapon.Born(w.type, new System.Random()) : thing;

    // where the pointer (in pixels of the window) is
    public Spot? Under(Vector2 mouse) { foreach (var (spot, at) in Spots()) if (at.Contains(mouse / Scale)) return spot; return null; }
    public Vector2 Middle(Spot s) { foreach (var (spot, at) in Spots()) if (spot.Is(s)) return at.center * Scale; return default; }      // for the self-test

    // the button goes down on something and is let go over where it is to go; let go where it was, it is taken in his hands, or off the
    // shelf into the first place that suits it
    public void Press(Vector2 mouse)
    {
        says = "";
        foreach (var (_, at, does, _) in buttons) if (open && app.Tools && Low(at).Contains(mouse / Scale)) { does(); return; }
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
    // the number of the weapon in his hands, over a projectile or a module: it goes into the first empty slot of that weapon. Off the shelf, another like it. False when
    // there is nothing there that a weapon takes
    public bool Fit(Vector2 mouse)
    {
        var s = Under(mouse); if (s == null || dragged != null || At(s.Value) is not Part || app.held >= app.pack.arms.Length || app.pack.arms[app.held] is not Weapon w) return false; if (s.Value.place == Place.Slot && s.Value.of == app.held) return true;
        int at = Array.IndexOf(w.slots, null); if (at < 0) { says = "No quedan ranuras libres en esa arma"; return true; } says = ""; var to = new Spot(Place.Slot, at, app.held); if (s.Value.place == Place.Shelf) app.pack.Put(At(s.Value), to); else app.pack.Move(s.Value, to); return true;
    }
    // the other button takes out what is there: in a level it is left on the ground; in the sandbox it is gone, as there is more on the shelf. While he drags
    // something it only lets go of it
    public void Empty(Vector2 mouse) { if (dragged != null) { dragged = null; return; } var s = Under(mouse); if (open && s != null && s.Value.place != Place.Shelf && At(s.Value) != Item.Vacuum && (app.level == null || app.Lay(At(s.Value)))) app.pack.Put(null, s.Value); }

    // ---- how it looks
    static readonly Color Line = new Color(.36f, .36f, .45f), Ground = new Color(.07f, .07f, .1f, .9f), Gold = new Color(1, .69f, .23f), Faint = new Color(.66f, .67f, .74f), Good = new Color(.5f, .95f, .55f), Bad = new Color(1, .5f, .48f);
    void Box(Rect r, Color c) { GUI.color = c; GUI.DrawTexture(r, white); GUI.color = Color.white; }
    static (int x, int y, int w, int h) In(Rect r) { float s = Scale / Hud.T; int x = Mathf.RoundToInt(r.x * s), y = Mathf.RoundToInt(r.y * s); return (x, y, Mathf.RoundToInt(r.xMax * s) - x, Mathf.RoundToInt(r.yMax * s) - y); }
    // a screen let into a plate, to read on; and a well for one thing
    static void Panel(Rect r, bool lit = false, int how = 0) { var (x, y, w, h) = In(r); Hud.Plate(x - 4, y - 4, w + 8, h + 8, how); Hud.Fill(x, y, w, h, new Color(0, 0, 0, .55f)); Hud.Fill(x + 1, y + 1, w - 2, h - 2, new Color(.035f, .04f, .055f, .95f)); if (lit) { Hud.Fill(x, y, w, 1, Hud.Amber); Hud.Fill(x, y, 1, h, Hud.Amber); Hud.Fill(x, y + h - 1, w, 1, Hud.Amber); Hud.Fill(x + w - 1, y, 1, h, Hud.Amber); } }
    static void Pit(Rect r, object thing, int how = 0) { var (x, y, w, h) = In(r); Hud.Well(x, y, w, h, thing is Part p ? Part.Sorts[(int)p.sort].colour : 0, how); }
    // the letters of the suit, for names; what is to be read is in the others
    static void Name_(string what, Rect r, float x, float y, Color c) { var (u, v, _, _) = In(new Rect(r.x + x, r.y + y, 0, 0)); Hud.Say(what, u, v, c); }
    GUIStyle Letters(int size) { text ??= new GUIStyle(GUI.skin.label) { padding = new RectOffset(), wordWrap = false, alignment = TextAnchor.UpperLeft }; text.fontSize = size; return text; }
    void Say(float x, float y, string what, Color colour, int size = 18) { Letters(size).normal.textColor = colour; GUI.Label(new Rect(x, y, 900, 40), what, text); }
    float Width(string what, int size) { return Letters(size).CalcSize(new GUIContent(what)).x; }

    Texture2D Picture(string drawing) => pictures.TryGetValue(drawing, out var p) ? p : pictures[drawing] = Toolbar.Icon(drawing);
    Texture2D Picture(object thing)
    {
        if (thing is Item item) return pictures.TryGetValue(item.name, out var p) ? p : pictures[item.name] = item == Item.Vacuum ? Drawn("aspiradora", 0) : Lit(Prop.Of(item).Icon());
        return Icons.Of((Part)thing);
    }
    // as it is seen on the ground, a little lighter: it is over the dark of a well
    static Texture2D Drawn(string kind, int look)
    {
        var p = Decor.Of(kind, look); if (p == null) return new Texture2D(1, 1); var t = new Texture2D(p.w, p.h) { filterMode = FilterMode.Point }; var all = (Color32[])p.p.Clone(); for (int i = 0; i < all.Length; i++) { ref var c = ref all[i]; if (c.a < 128) { c = default; continue; } byte Up(byte v) => (byte)Mathf.Min(255, v * 1.35f + 38); c = c.a == 254 ? new Color32(c.r, c.g, c.b, 255) : new Color32(Up(c.r), Up(c.g), Up(c.b), 255); } t.SetPixels32(all); t.Apply(); return t;
    }
    static Texture2D Lit(Texture2D t) { var all = t.GetPixels32(); for (int i = 0; i < all.Length; i++) { ref var c = ref all[i]; if (c.a > 0) c = new Color32((byte)Mathf.Min(255, c.r * 1.7f + 24), (byte)Mathf.Min(255, c.g * 1.7f + 24), (byte)Mathf.Min(255, c.b * 1.7f + 24), c.a); } t.SetPixels32(all); t.Apply(); return t; }
    static Color Of(uint c) => new Color((c >> 16) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f);
    // what is under the pointer is a module, and this a projectile it does nothing to; or the other way round
    static bool Strangers(object a, object b) => a is Module m && b is Projectile p ? !m.Helps(p) : b is Module n && a is Projectile q && !n.Helps(q);
    void Thing(object thing, Rect at, float faded = 1)
    {
        // (guns and the vacuum are of dots: whole ones, and as large for one as for another)
        if (thing is Weapon && !pictures.ContainsKey("arma " + (int)((Weapon)thing).type.family)) pictures["arma " + (int)((Weapon)thing).type.family] = Drawn("icono-arma", (int)((Weapon)thing).type.family);
        var p = thing is Weapon gun ? pictures["arma " + (int)gun.type.family] : thing is Part part ? Icons.Of(part, at.width * Scale < 30) : Picture(thing); bool dotted = thing is Weapon || thing == (object)Item.Vacuum || at.width * Scale >= 2 * (p.width + 2); float s = dotted ? Mathf.Max(1, Mathf.Floor(at.width * Scale / (thing is Weapon || thing == (object)Item.Vacuum ? 21 : Mathf.Max(p.width, p.height) + 2))) / Scale : (at.width - (at.width < 50 ? 6 : 8)) / Mathf.Max(p.width, p.height), w = p.width * s, h = p.height * s; if (dotted) at = new Rect(Mathf.Round((at.center.x - w / 2) * Scale) / Scale, Mathf.Round((at.center.y - h / 2) * Scale) / Scale, w, h);
        // (an icon is painted for one size: near it, or twice it, it is shown dot by dot)
        if (thing is Part) { float room = at.width * Scale - 2; int whole = Mathf.Max(1, (int)(room / p.width)); s = room > p.width * .7f && room - whole * p.width < 12 ? whole / Scale : room / p.width / Scale; w = h = p.width * s; at = new Rect(Mathf.Round((at.center.x - w / 2) * Scale) / Scale, Mathf.Round((at.center.y - h / 2) * Scale) / Scale, w, h); }
        GUI.color = new Color(1, 1, 1, faded); GUI.DrawTexture(new Rect(at.center.x - w / 2, at.center.y - h / 2, w, h), p); GUI.color = Color.white;
    }

    public void Draw(Vector2 mouse)
    {
        var keep = GUI.matrix; GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1));
        var at = mouse / Scale; var pack = app.pack; var over = swap == null ? Under(mouse) : null; object seen = over != null ? At(over.Value) : null;
        Hud.Plate(Edge, Edge, Four, High, 1); Hud.Plate(Edge + Four + 2, Edge, Four, High, 2);
        if (open)
        {
            const int Low_ = Edge + High + 5; Hud.Say("Armas", Edge + 4, Low_, Hud.Pale); Hud.Say("Ítems", Edge + Four + 6, Low_, Hud.Pale); Hud.Plate(Pack_, Edge, 16 * Close + 6, High, 3); Hud.Say("Mochila", Pack_ + 4, Low_, Hud.Pale);
        }

        if (open && app.Tools)
        {
            var all = Low(new Rect(Aisle, 156, Broad, foot - 156)); Panel(all, false, 4); float d = Down;
            Name_("Catálogo", all, 12, 10, Hud.Pale); Say(Aisle + 26 + Hud.Width("Catálogo") * Hud.T / Scale, 169 + d, says, Bad, 15);
            foreach (var (head, about, at_, ground, on) in heads) if (on == page) { var c = Of(ground); var r = Low(at_); Box(r, new Color(c.r, c.g, c.b, .3f)); Say(r.x + 5, r.y + 3, head, Color.white, 14); Say(r.x + 15 + Width(head, 14), r.y + 4, about, Faint, 13); }
            foreach (var (label, at_, _, lit) in buttons) { bool on = lit != null && lit(); var r = Low(at_); Pit(r, null, on ? 1 : r.Contains(at) ? 2 : 0); Say(r.x + (r.width - Width(label, 17)) / 2, r.y + 7, label, on ? Gold : Color.white, 17); }
        }
        if (open)
            for (int k = 0; k < pack.arms.Length; k++)
            {
                var w = pack.arms[k]; if (w == null) continue;
                var card = Card(k); Panel(card, k == app.held, 5 + k);
                Thing(w, new Rect(card.x + 3, card.y + 6, 98, 70));
                Name_(w.type.name, card, 108, 9, k == app.held ? Hud.Amber : Hud.Pale); Say(card.x + 108, card.y + 36, "Por disparo", Faint); Say(card.x + 300, card.y + 36, w.shots.ToString(), Color.white);
                Say(card.x + 108, card.y + 56, "Energía", Faint); Say(card.x + 300, card.y + 56, Mathf.FloorToInt(w.energy) + " / " + w.most, Color.white);
                if (w.fixed_ != null) { var own = new Rect(card.xMax - 48, card.y + 10, 36, 36); Pit(own, w.fixed_, 1); Thing(w.fixed_, own); }
                if (over == null && dragged == null && card.Contains(at)) seen = w;
            }

        foreach (var (spot, r) in Spots())
        {
            var thing = At(spot); bool mine = spot.place == Place.Arm && spot.index == app.held || spot.place == Place.Item && pack.arms.Length + spot.index == app.held;
            bool takes = dragged != null && spot.place != Place.Shelf && (dragged.Value.place == Place.Shelf ? Pack.Fits(At(dragged.Value), spot.place) && (spot.place != Place.Slot || pack.arms[spot.of] != null) : pack.May(dragged.Value, spot));
            Pit(r, thing, takes ? 3 : mine ? 1 : over != null && over.Value.Is(spot) ? 2 : 0); bool hand = spot.place is Place.Arm or Place.Item;
            if (thing != null) Thing(thing, r, dragged != null && dragged.Value.Is(spot) && spot.place != Place.Shelf || dragged == null && Strangers(seen, thing) ? .22f : 1);
            var (dx, dy, dw, _) = In(r); if (hand) Hud.Number(spot.index + 1 + (spot.place == Place.Item ? pack.arms.Length : 0), dx + 2, dy + 2, mine ? Hud.Amber : Hud.Dim);
            if (thing is Weapon one && (spot.place == Place.Shelf || open)) Hud.Number(one.type.level, dx + dw - 2, dy + 2, one.type.level == 8 ? Hud.Amber : Hud.Dim, true);
            // under each, what it has left: of a weapon its energy, or how its recharge goes; of the vacuum, how full it is
            if (hand) { var (share, hue) = thing is Weapon w ? w.reload > 0 ? (Mathf.Clamp01(1 - w.reload / (float)w.recharge), 0xe8602cu) : (w.energy / w.most, App.Charge) : thing == (object)Item.Vacuum ? app.Vacuumed : (0f, 0u); Hud.Tube(dx, dy + Well + 1, Well, 5, share, hue, 3); }
        }

        if (swap != null) Choice(at);
        else if (dragged != null) Thing(At(dragged.Value), new Rect(at.x - Side / 2, at.y - Side / 2, Side, Side));
        else if (seen is Weapon about) { var size = Size(about); Detail(about, By(at, size.x, size.y), Hand); }
        else if (seen != null) Name(seen, (w, h) => By(at, w, h));
        GUI.matrix = keep;
    }

    // ---- where the card of a thing goes: by the pointer
    static Rect By(Vector2 at, float wide, float tall) => new Rect(Mathf.Min(at.x + 20, 1912 - wide), Mathf.Min(at.y + 24, Screen.height / Scale - tall - 8), wide, tall);
    // or at a side of what is not to be covered, between what goes along the top and his life; and if neither side has room, under it or over it
    static Rect Clear(Rect of, float wide, float tall)
    {
        float dot = Hud.T / Scale, low = (Edge + High + 6) * dot, most = Screen.height / Scale - tall - 12, x = of.xMax + 18, y = Mathf.Max(low, Mathf.Min(of.center.y - tall / 2, most)); if (x + wide <= (Hud.Wide - App.Panel_ - 3 * Edge) * dot) return new Rect(x, y, wide, tall); if (of.x - 18 - wide >= 12) return new Rect(of.x - 18 - wide, y, wide, tall);
        return new Rect(Mathf.Clamp(of.center.x - wide / 2, 12, 1908 - wide), of.yMax + 18 <= most ? of.yMax + 18 : Mathf.Max(low, of.y - 18 - tall), wide, tall);
    }
    // the card of what lies before him, a fifth smaller than in the menu, over `of`; both in pixels of the window
    static Rect Above(Rect of, float wide, float tall) => new Rect(Mathf.Clamp(of.center.x - wide / 2, 12, Screen.width / Scale - 12 - wide), Mathf.Max(12, of.y - 14 - tall), wide, tall);
    internal Rect Lying(object thing, Rect of)
    {
        small = .8f; var keep = GUI.matrix; GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1)); of = new Rect(of.position / Scale, of.size / Scale); Rect r;
        if (thing is Weapon w) { var size = Size(w); Detail(w, r = Above(of, size.x, size.y), Hand); } else r = Name(thing, (w, h) => Above(of, w, h)); GUI.matrix = keep; r = new Rect(r.position * Scale, r.size * Scale); small = 1; return r;
    }

    // ---- four weapons, and one more: the new one, and at its side the four, each with its number, to choose which stays
    const float Held_ = 540; static float Tall(Weapon w) => 124 + (w.slots.Length + 11) / 12 * 42 + 8;
    internal (Rect fresh, Rect[] held) Chosen()
    {
        var a = app.pack.arms; var size = Size((Weapon)swap.holds); float up = Mathf.Max(Tall(a[0]), Tall(a[1])), down = Mathf.Max(Tall(a[2]), Tall(a[3])), all = Mathf.Max(size.y, up + 24 + down), x = (1920 - size.x - 2 * Held_ - 64) / 2, y = (Screen.height / Scale - all) / 2 + 24; var held = new Rect[4];
        for (int k = 0; k < 4; k++) held[k] = new Rect(x + size.x + 40 + k % 2 * (Held_ + 24), k < 2 ? y : y + up + 24, Held_, k < 2 ? up : down); return (new Rect(x, y, size.x, size.y), held);
    }
    // which of the four the pointer is on; and for the self-test, where each is
    public int Over(Vector2 mouse) => Array.FindIndex(Chosen().held, r => r.Contains(mouse / Scale)); public Vector2 Middle(int k) => Chosen().held[k].center * Scale;
    void Choice(Vector2 at)
    {
        var (fresh, held) = Chosen(); var w = (Weapon)swap.holds; int on = Over(at * Scale); var other = on >= 0 ? app.pack.arms[on] : Hand; Hud.Fill(0, 0, Hud.Wide + 1, Hud.High + 1, new Color(.02f, .02f, .035f, .78f));
        const string Title = "Reemplazar un arma"; var (x, y, _, _) = In(fresh); int wide = Hud.Width(Title); Hud.Plate(x - 4, y - 26, wide + 16, 17, 6); Hud.Say(Title, x + 4, y - 22, Hud.Pale); Detail(w, fresh, other);
        for (int k = 0; k < 4; k++)
        {
            var one = app.pack.arms[k]; var r = held[k]; Panel(r, k == on, 5 + k); var number = new Rect(r.x + 12, r.y + 12, 40, 40); Pit(number, null, k == on ? 1 : 0); var (u, v, wide_, high) = In(number); Hud.Say((k + 1).ToString(), u + (wide_ - 5) / 2, v + (high - 9) / 2, k == on ? Hud.Amber : Hud.Pale);
            Name_(one.type.name, r, 66, 14, one == Hand ? Hud.Amber : Hud.Pale); Say(r.x + 66, r.y + 38, About(one), Gold, 16); Thing(one, new Rect(r.xMax - 92, r.y + 6, 84, 52)); if (one.fixed_ != null) { var own = new Rect(r.xMax - 136, r.y + 14, 36, 36); Pit(own, one.fixed_, 1); Thing(one.fixed_, own); }
            for (int n = 0; n < Numbers.Length; n++) { var (icon, _, of, says, better) = Numbers[n]; float left = r.x + 16 + n % 4 * 130, top = r.y + 66 + n / 4 * 26; GUI.DrawTexture(new Rect(left, top + 1, 18, 18), Picture(icon)); Say(left + 28, top, says(one), one == other ? Against(of, one, w, better) : Color.white); }
            for (int i = 0; i < one.slots.Length; i++) { var s = new Rect(r.x + 16 + i % 12 * 43, r.y + 124 + i / 12 * 42, 36, 36); Pit(s, one.slots[i]); if (one.slots[i] != null) Thing(one.slots[i], s); }
        }
    }

    Rect Name(object thing, Func<float, float, Rect> place)
    {
        var lines = new List<string>(); string name;
        if (thing is Part part)
        {
            string Signed(int steps) => (steps < 0 ? "−" : "+") + (Mathf.Abs(steps) / 60f).ToString("0.00") + " s";
            name = part.name; lines.Add(part.about); var kind = Part.Sorts[(int)part.sort].name; lines.Add("Categoría  " + kind[0] + kind.Substring(1).ToLower()); lines.Add("Energía  " + (part.energy < 0 ? "devuelve " + -part.energy : part.energy.ToString()));
            if (part is Projectile p) { if (p.harm + p.splash > 0) lines.Add("Daño  " + (p.harm + p.splash) + (p.count > 1 ? " cada uno" : "") + (p.splash > 0 && p.hole > 3 ? ", y " + p.splash + " alrededor" : "") + (p.fades ? ", menos si pierde velocidad" : "")); if (p.slowest > 0) lines.Add("Velocidad  " + Mathf.Round((p.slowest + p.fastest) * 30) + " celdas/s"); if (p.field > 0) lines.Add("Alcance  " + p.field + " celdas"); if (p.blast > 0) lines.Add("Explosión  " + p.blast + " celdas de radio"); }
            if (part is Module m)
            {
                if (m.speed != 1) lines.Add("Velocidad  ×" + m.speed); if (m.harm != 0) lines.Add("Daño  " + (m.harm < 0 ? "−" : "+") + Mathf.Abs(m.harm));
                if (m.wide != 0) lines.Add("Radio  " + (m.wide < 0 ? "−" : "+") + Mathf.Abs(m.wide) + " celdas" + (m.splash > 0 ? ", y +" + m.splash + " de daño alrededor" : "")); if (m.bounces != 0) lines.Add("Rebotes  +" + m.bounces); if (m.life != 0) lines.Add("Duración  +" + (m.life / 60f).ToString("0.00") + " s");
            }
            if (part is Projectile one) { var likes = new List<string>(); foreach (var (trait, tells, _) in Part.Traits) if ((one.Traits & trait) != 0) likes.Add(tells); lines.Add("Atributos  " + (likes.Count == 0 ? "ninguno: los modificadores no le hacen nada" : string.Join(" · ", likes))); }
            else if (((Module)part).Needs != Trait.None) { var needs = new List<string>(); foreach (var (trait, _, needed) in Part.Traits) if ((((Module)part).Needs & trait) != 0) needs.Add(needed); lines.Add("Sirve con  " + string.Join(", o ", needs)); }
            if (part.delay != 0) lines.Add("Tiempo de disparo  " + Signed(part.delay)); if (part.recharge != 0) lines.Add("Tiempo de recarga  " + Signed(part.recharge));
            if (part.spread != 0) lines.Add("Dispersión  " + (part.spread < 0 ? "−" : "+") + Mathf.Abs(part.spread) + "°");
        }
        else { var item = (Item)thing; name = item.name; lines.Add(item.about); }
        float wide = Hud.Width(name) * Hud.T / Scale; foreach (var line in lines) wide = Mathf.Max(wide, Width(line, 18)); wide += 32;
        var r = place(wide, 46 + lines.Count * 23);
        Panel(r, false, 3); Name_(name, r, 16, 12, Hud.Amber);
        for (int i = 0; i < lines.Count; i++) Say(r.x + 16, r.y + 36 + i * 23, lines[i], i == 0 ? Faint : Color.white); return r;
    }

    // all of its numbers. In green what is better than in the other weapon, mostly the one in his hands, in red what is worse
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

    static Color Against(Func<Weapon, float> of, Weapon w, Weapon other, int better) { float more = other == null ? 0 : (float)Math.Round(of(w) - of(other), 2) * better; return more > 0 ? Good : more < 0 ? Bad : Color.white; }
    static string About(Weapon w) => "Nivel " + w.type.level + "  ·  " + WeaponType.Families[(int)w.type.family]; Weapon Hand => app.held < app.pack.arms.Length ? app.pack.arms[app.held] : null;
    Vector2 Size(Weapon w) => new Vector2(Mathf.Max(400, 36 + Mathf.Max(Width(w.type.about, 16), w.type.cost == "" ? 0 : Width("Contra: " + w.type.cost, 16))), 104 + (w.type.cost == "" ? 0 : 20) + (w.fixed_ == null ? 0 : 24) + Numbers.Length * 25 + (w.slots.Length + 7) / 8 * 44 + 10);
    void Detail(Weapon w, Rect r, Weapon other)
    {
        Panel(r, false, 4);
        Name_(w.type.name, r, 18, small < 1 ? 9 : 14, Hud.Amber); Say(r.x + 18, r.y + 39, About(w), Gold, 16); Say(r.x + 18, r.y + 60, w.type.about, Faint, 16);
        float y = r.y + 92; if (w.type.cost != "") { Say(r.x + 18, r.y + 80, "Contra: " + w.type.cost, Bad, 16); y += 20; } if (w.fixed_ != null) { Thing(w.fixed_, new Rect(r.x + 16, y - 6, 24, 24)); Say(r.x + 46, y - 4, "Módulo fijo: " + w.fixed_.name, Gold, 17); y += 24; }
        foreach (var (icon, name, of, says, better) in Numbers)
        {
            GUI.DrawTexture(new Rect(r.x + 18, y + 1, 18, 18), Picture(icon)); Say(r.x + 48, y, name, Faint);
            Say(r.x + 230, y, says(w), Against(of, w, other, better)); y += 25;
        }
        Thing(w, new Rect(r.x + 306, y - 90, 84, 84));
        for (int i = 0; i < w.slots.Length; i++)
        {
            var s = new Rect(r.x + 20 + i % 8 * 45, y + 10 + i / 8 * 44, 36, 36);
            Pit(s, w.slots[i]); if (w.slots[i] != null) Thing(w.slots[i], s);
        }
    }
}
