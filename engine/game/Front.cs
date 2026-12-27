using System;
using System.Collections.Generic;
using Core;
using Engine;

// What there is before the game and over it: the title, the pause, the options and the keys. While any of it shows the room stands still
public class Front
{
    public enum Page { None, Title, Pause, Options, Sure, Over }
    public Page page = Page.Title; Page back; readonly App app; int chosen; KeyCode? asked; string says = ""; bool well, reports; public string reported; Vector2 was; int dragged = -1; bool changed;
    static readonly (KeyCode key, string name)[] Doing = { (KeyCode.A, "Ir a la izquierda"), (KeyCode.D, "Ir a la derecha"), (KeyCode.Space, "Saltar y volar"), (KeyCode.S, "Agacharse o hundirse"), (KeyCode.F, "Patear"), (KeyCode.LeftControl, "Dibujar o disparar"), (KeyCode.Tab, "Inventario"), (KeyCode.E, "Levantar"), (KeyCode.M, "Ver el mapa"), (KeyCode.Z, "Ver más lejos") };
    static readonly string[] Tabs = { "Juego", "Imagen", "Sonido", "Controles", "Debug" }; int tab;
    sealed class Row { public string name, about; public bool faint; public Func<string> value; public Action does; public Action<int> turns; public Func<float> share; public Action<float> set; }
    readonly Texture2D white = new Texture2D(1, 1); readonly GUIStyle style = new GUIStyle();
    const float Wide = 620, Tall = 58;
    static float Scale => Mathf.Min(Screen.width / 1920f, Screen.height / 1080f);

    public Front(App app) { this.app = app; white.SetPixel(0, 0, Color.white); white.Apply(); }
    public bool Shows => page != Page.None;
    public void Go(Page to) { page = to; chosen = 0; asked = null; dragged = -1; says = ""; well = false; Sound.Music(to == Page.None ? "juego" : to == Page.Title ? "titulo" : null); if (changed) { changed = false; Options.Keep(); } }

    List<Row> Rows()
    {
        var o = Options.now; var l = new List<Row>(); void Do(string name, Action does) => l.Add(new Row { name = name, does = does });
        void Bar(string name, Func<float> of, Action<float> set) => l.Add(new Row { name = name, value = () => Mathf.RoundToInt(of() * 100) + "%", share = of, set = v => { set(Mathf.Round(Mathf.Clamp01(v) * 20) / 20); changed = true; }, turns = by => { set(Mathf.Clamp01(Mathf.Round(of() * 20 + by) / 20)); changed = true; } });
        void Flip(string name, Func<bool> of, Action<bool> set, string about = null, bool faint = false) => l.Add(new Row { name = name, about = about, faint = faint, value = () => of() ? "Sí" : "No", turns = _ => { set(!of()); Options.Apply(); changed = true; } });
        switch (page)
        {
            case Page.Title:
                if (App.Saved) Do("Continuar", () => { bool read = app.Load(); if (read) { app.settled = -1; Program.Slim(); } Go(Page.None); if (!read) { Go(Page.Title); says = "No se pudo leer la partida guardada"; } });
                Do("Partida nueva", () => { if (App.Saved) Ask(Page.Title, Begin); else Begin(); }); Do("Sala de pruebas", () => { if (App.Saved) Ask(Page.Title, Hall); else Hall(); }); Do("Opciones", () => Open(Page.Options)); Do("Reportar un problema", () => reports = true); Do("Salir", () => Application.Quit()); break;
            case Page.Over: Do("Empezar otra partida", Begin); Do("Volver al título", () => { app.Kit(); app.Reset(); Go(Page.Title); }); break;
            case Page.Sure: Do("No, volver", () => Go(back)); Do("Sí, empezar de nuevo", sure); break;
            case Page.Pause: Do("Seguir", () => Go(Page.None)); Do("Opciones", () => Open(Page.Options)); Do("Reportar un problema", () => reports = true); Do("Guardar y volver al título", () => { if (!app.Save(true)) { Refused(); return; } app.Reset(); Go(Page.Title); }); Do("Guardar y salir", () => { if (app.Leave()) Application.Quit(); }); break;
            case Page.Options:
                switch (tab)
                {
                    case 0:
                        l.Add(new Row { name = "Idioma", value = () => Lang.now == "es" ? "Español" : Lang.Of("(nombre del idioma)"), turns = by => { var all = Lang.All; o.language = all[((all.IndexOf(Lang.now) + by) % all.Count + all.Count) % all.Count]; Options.Apply(); changed = true; } });
                        Flip("Modo debug (F10)", () => o.debug, v => o.debug = v, "Muestra lo que el juego hace por detrás. Se elige qué en la solapa Debug"); break;
                    case 1:
                        Flip("Pantalla completa", () => o.full, v => o.full = v, "También con F11"); Flip("Sincronizar con la pantalla", () => o.sync, v => o.sync = v, "Evita que la imagen se corte al moverse");
                        if (Card.able) Flip("Dibujar con la placa", () => o.card, v => o.card = v, "Más liviano para el procesador. Se ve igual"); Flip("Panel de rendimiento (F9)", () => o.panel, v => o.panel = v, "Cuadros por segundo, y lo que se usa de la computadora"); break;
                    case 2: Bar("Volumen", () => o.all, v => o.all = v); Bar("Efectos", () => o.effects, v => o.effects = v); Bar("Música", () => o.music, v => o.music = v); break;
                    case 3:
                        foreach (var (key, name) in Doing) l.Add(new Row { name = name, value = () => asked == key ? "apretá una tecla" : Input.Name(key), does = () => asked = key });
                        Do("Como al principio", () => { o.keys.Clear(); Options.Apply(); changed = true; }); break;
                    case 4:
                        Flip("Modo debug (F10)", () => o.debug, v => o.debug = v, "Todo lo de abajo se ve solo con esto prendido");
                        foreach (var s in App.Signs_) { var one = s; Flip(one.name, () => o.seen.Contains(one.id), v => { if (v) o.seen.Add(one.id); else o.seen.Remove(one.id); }, one.about, !o.debug); }
                        Flip("Todo el mundo activo", () => o.everywhere, v => o.everywhere = v, "Lo lejano también avanza siempre. Gasta más: sirve para comparar", !o.debug); break;
                }
                Do("Volver", () => Go(back)); break;
        }
        return l;
    }
    // it could not be saved: he stays where he was, and is told
    public void Refused() { Go(Page.Pause); says = "No se pudo guardar: puede que el disco esté lleno. Para salir sin guardar, elegí de nuevo Guardar y salir"; }
    void Open(Page to) { var from = page; Go(to); back = from; }
    // what is played is saved over what there was: he is asked first
    void Ask(Page from, Action then) { Go(Page.Sure); back = from; sure = then; } Action sure;
    void Hall() { app.plan = app.Station; app.endless = app.immortal = true; app.Reset(); for (int k = 0; k < 100; k++) app.Settle(); Begin(); app.plan = app.LevelOne; }
    void Begin() { app.Kit(); if (app.settled < 0) app.Reset(); if (app.level != null) app.immortal = app.limitless = false; if (app.armed != (app.level != null)) app.Arm(); app.settled = -1; Go(Page.None); Program.Slim(); }

    // the key for what was asked. One that did something else of these changes places with it
    void Take(int at)
    {
        var keys = Options.now.keys; int old = Input.Place(asked.Value); foreach (var (key, _) in Doing) if (key != asked && Input.Place(key) == at) keys[key.ToString()] = old;
        keys[asked.Value.ToString()] = at; asked = null; changed = true; Options.Apply();
    }

    // (a long list goes closer together)
    Rect At(int i, int all) { float pitch = Mathf.Min(Tall, 720f / all), x = 1920 / 2f - Wide / 2, y = page == Page.Options ? 250 : 1080 / 2f - all * pitch / 2 + 60; return new Rect(x, y + i * pitch, Wide, pitch - Mathf.Min(10, pitch * .16f)); }
    static Rect Leaf(int i) => new Rect(1920 / 2f - Tabs.Length * 96 + i * 192, 176, 184, 46);
    void Turn(int to) { tab = (to + Tabs.Length) % Tabs.Length; chosen = 0; asked = null; Sound.Play("menu_pasar", .5f); }
    Vector2 Inside(Vector2 mouse) => new Vector2((mouse.x - (Screen.width - 1920 * Scale) / 2) / Scale, (mouse.y - (Screen.height - 1080 * Scale) / 2) / Scale);
    public Vector2 Middle(string name) { var l = Rows(); int i = l.FindIndex(r => r.name == name), leaf = page == Page.Options ? Array.IndexOf(Tabs, name) : -1; var c = leaf >= 0 ? Leaf(leaf).center : At(i, l.Count).center; if (leaf >= 0) i = 0; return i < 0 ? default : new Vector2(c.x * Scale + (Screen.width - 1920 * Scale) / 2, c.y * Scale + (Screen.height - 1080 * Scale) / 2); }

    // true while it is this, and not the game, that the keys and the mouse are for
    public bool Update(Vector2 mouse)
    {
        if (page == Page.None) { if (!Input.GetKeyDown(KeyCode.Escape)) return false; if (app.menu.open) { app.menu.open = false; app.menu.dragged = null; return true; } Go(Page.Pause); return true; }
        app.Settle(); if (asked != null) { if (Input.GetKeyDown(KeyCode.Escape)) asked = null; else if (Input.last > 3) Take(Input.last); return true; }
        if (page == Page.Options && Input.GetKeyDown(KeyCode.Tab)) { Turn(tab + 1); return true; }
        var rows = Rows(); chosen = Mathf.Clamp(chosen, 0, rows.Count - 1); int over = -1; var at = Inside(mouse); for (int i = 0; i < rows.Count; i++) if (At(i, rows.Count).Contains(at)) over = i;
        if (mouse != was && over >= 0 && over != chosen) { chosen = over; Sound.Play("menu_pasar", .5f); } was = mouse;
        if (Input.GetKeyDown(KeyCode.DownArrow)) { chosen = (chosen + 1) % rows.Count; Sound.Play("menu_pasar", .5f); } if (Input.GetKeyDown(KeyCode.UpArrow)) { chosen = (chosen + rows.Count - 1) % rows.Count; Sound.Play("menu_pasar", .5f); }
        bool click = Input.GetMouseButton(0), goes = click && !held; held = click; if (!click) dragged = -1; if (goes && over >= 0) dragged = over; if (goes && page == Page.Options) for (int i = 0; i < Tabs.Length; i++) if (Leaf(i).Contains(at)) { Turn(i); return true; }
        if (dragged >= 0 && dragged < rows.Count && rows[dragged].set != null) { var bar = Slide(At(dragged, rows.Count)); if (goes ? bar.Contains(at) : true) rows[dragged].set((at.x - bar.x) / bar.width); return true; }
        var row = rows[chosen]; int by = Input.GetKeyDown(KeyCode.RightArrow) ? 1 : Input.GetKeyDown(KeyCode.LeftArrow) ? -1 : 0;
        if (by != 0 && row.turns != null) { row.turns(by); Sound.Play("menu_elegir", .7f); return true; }
        if (goes && over >= 0 || Input.GetKeyDown(KeyCode.Return)) { Sound.Play("menu_elegir", .7f); if (row.does != null) row.does(); else row.turns(1); return true; }
        if (Input.GetKeyDown(KeyCode.Escape)) switch (page) { case Page.Pause: Go(Page.None); break; case Page.Options: case Page.Sure: Go(back); break; }
        return true;
    }
    bool held;
    static Rect Slide(Rect r) => new Rect(r.x + 300, r.y + r.height / 2 - 12, 220, 24);

    void Box(Rect r, Color c) { GUI.color = c; GUI.DrawTexture(r, white); GUI.color = Color.white; }
    void Say(Rect r, string text, int size, Color c, TextAnchor to = TextAnchor.MiddleCenter) { style.fontSize = size; style.alignment = to; style.normal.textColor = c; GUI.Label(r, text, style); }
    public void Draw()
    {
        if (!Shows) return;
        // (before the menu is laid over it: the picture is of the game)
        if (reports) { reports = false; reported = Report.Make(app, ScreenCapture.CaptureScreenshotAsTexture(), null, SelfTest.Tried ? Game.Folder : null); well = reported != null; says = well ? "Reporte guardado en el escritorio: mandá ese archivo y contá qué pasó" : "No se pudo guardar el reporte"; if (well && !SelfTest.Tried) Report.Show(reported); }
        Box(new Rect(0, 0, Screen.width, Screen.height), new Color(.03f, .03f, .06f, page == Page.Title ? .8f : page == Page.Over ? .82f : .7f));
        var keep = GUI.matrix; GUI.matrix = Matrix4x4.TRS(new Vector2((Screen.width - 1920 * Scale) / 2, (Screen.height - 1080 * Scale) / 2), Quaternion.identity, new Vector3(Scale, Scale, 1));
        var rows = Rows(); chosen = Mathf.Clamp(chosen, 0, rows.Count - 1); float top = At(0, rows.Count).y;
        Say(new Rect(0, page == Page.Options ? 70 : top - 170, 1920, 90), page switch { Page.Title => Game.Name.ToUpperInvariant(), Page.Pause => "Pausa", Page.Options => "Opciones", Page.Over => "Moriste", _ => "La partida guardada se va a perder" }, page == Page.Title ? 96 : page == Page.Sure ? 40 : 56, Color.white);
        if (page == Page.Over) { var told = app.run.Told(app.player); for (int i = 0; i < told.Count; i++) Say(new Rect(0, At(rows.Count - 1, rows.Count).yMax + 40 + i * 34, 1920, 32), told[i], i == 0 ? 26 : 22, i == 0 ? new Color(1, .5f, .48f) : new Color(.75f, .77f, .85f)); }
        if (page == Page.Options)
        {
            for (int i = 0; i < Tabs.Length; i++) { var t = Leaf(i); bool on = i == tab; Box(t, on ? new Color(.2f, .19f, .16f) : new Color(.09f, .09f, .13f)); Box(new Rect(t.x, t.yMax - 3, t.width, 3), on ? new Color(1, .78f, .25f) : new Color(.3f, .3f, .38f)); Say(t, Tabs[i], 22, on ? new Color(1, .78f, .25f) : new Color(.75f, .76f, .83f)); }
            Say(new Rect(0, 990, 1920, 34), rows[chosen].about ?? "", 22, new Color(.75f, .77f, .85f));
        }
        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i]; var r = At(i, rows.Count); bool on = i == chosen; var ink = on ? new Color(1, .78f, .25f) : row.faint ? new Color(.45f, .46f, .52f) : new Color(.85f, .86f, .92f);
            Box(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), on ? new Color(1, .78f, .25f) : new Color(.3f, .3f, .38f)); Box(r, new Color(.09f, .09f, .13f));
            if (row.value == null) { Say(r, row.name, 24, ink); continue; }
            Say(new Rect(r.x + 24, r.y, 400, r.height), row.name, 22, ink, TextAnchor.MiddleLeft);
            if (row.share != null) { var bar = Slide(r); Box(bar, new Color(.2f, .2f, .27f)); Box(new Rect(bar.x, bar.y, bar.width * row.share(), bar.height), ink); }
            Say(new Rect(r.x + 24, r.y, r.width - 48, r.height), row.value(), 22, Color.white, TextAnchor.MiddleRight);
        }
        if (says != "") Say(new Rect(0, top - 70, 1920, 40), says, 22, well ? new Color(.55f, .88f, .6f) : new Color(1, .5f, .48f));
        if (page == Page.Title) Say(new Rect(20, 1040, 600, 30), Game.Version + "  ·  " + Game.Build, 18, new Color(.6f, .61f, .68f), TextAnchor.MiddleLeft);
        GUI.matrix = keep;
    }
}
