using UnityEngine;

// The on-screen display, set like a poster: ink blocks, loud colour, wide type and technical labels.
public partial class Game
{
    GUIStyle text, small, center, right, head, huge, pix, kana, button;
    Slot held;
    string tip = "";

    void DropHeld()
    {
        if (held == null || player == null) return;
        int free = player.bag.IndexOf(null);
        if (free >= 0) { player.bag[free] = held; held = null; }
    }

    static void Box(Rect r, Color c) { GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = Color.white; }
    static void Frame(Rect r, Color c, float t = 2)
    {
        Box(new Rect(r.x, r.y, r.width, t), c); Box(new Rect(r.x, r.yMax - t, r.width, t), c);
        Box(new Rect(r.x, r.y, t, r.height), c); Box(new Rect(r.xMax - t, r.y, t, r.height), c);
    }
    static void Label(Rect r, string s, GUIStyle style, Color c) { style.normal.textColor = c; GUI.Label(r, s, style); }
    static Color A(Color c, float a) => new Color(c.r, c.g, c.b, a);
    static void Barcode(float x, float y, float w, float h, Color c)
    {
        for (float at = 0; at < w;) { float t = Mathf.Abs(Mathf.Sin(at * 7.3f)) > .6f ? 4 : 1.5f; Box(new Rect(x + at, y, t, h), c); at += t + 2; }
    }
    void Tag(Rect r, string s, Color bg, Color fg, GUIStyle style) { Box(r, bg); Label(r, s, style, fg); }
    static void Icon(Rect r, string key, float alpha = 1) { GUI.color = new Color(1, 1, 1, alpha); GUI.DrawTexture(r, Icons.Get(key), ScaleMode.ScaleToFit); GUI.color = Color.white; }

    void Bar(float x, float y, float fill, Color c, string name, string jpName, string icon)
    {
        Box(new Rect(x - 176, y - 3, 170, 19), A(Ink, .85f));
        Icon(new Rect(x - 174, y - 4, 21, 21), icon);
        Label(new Rect(x - 92, y - 3, 86, 18), name, pix, Bone);
        Box(new Rect(x, y - 3, 214, 18), A(Ink, .72f));
        int n = 30, lit = Mathf.CeilToInt(Mathf.Clamp01(fill) * n);
        for (int i = 0; i < n; i++) Box(new Rect(x + 4 + i * 6.9f, y + 1, 5, 10), i < lit ? c : A(Bone, .09f));
        Label(new Rect(x - 150, y - 3, 54, 18), jpName, kana, A(c, .9f));
    }

    void SpellIcon(Rect r, Slot s)
    {
        Box(r, A(Ink, .88f));
        Frame(r, A(Bone, .35f), 1);
        if (s == null) { Box(new Rect(r.center.x - 4, r.center.y - .5f, 8, 1), A(Bone, .25f)); Box(new Rect(r.center.x - .5f, r.center.y - 4, 1, 8), A(Bone, .25f)); return; }
        Icon(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4), s.spell.tag, s.uses == 0 ? .25f : 1);
        if (s.uses >= 0) Tag(new Rect(r.xMax - 17, r.yMax - 14, 16, 13), s.uses.ToString(), Ink, Bone, pix);
        if (r.Contains(Event.current.mousePosition)) tip = Describe(s.spell);
    }

    static string Describe(Spell s)
    {
        string t = s.name.ToUpperInvariant() + "\nMana " + s.mana + (s.uses > 0 ? "   Uses " + s.uses : "");
        if (s.type == SpellType.Shot) t += "\nDamage " + s.damage + "   Speed " + s.speed + (s.radius >= 1.5f ? "   Blast " + s.radius + " m" : "");
        else if (s.type == SpellType.Multi) t += "\nCasts the next " + s.draws + " spells together";
        else t += "\nChanges the spells cast with it" + (s.damage != 0 ? "\nDamage +" + s.damage : "");
        return t + "\nCast delay " + s.delay.ToString("+0.00;-0.00;0") + " s";
    }

    void Styles()
    {
        GUIStyle S(Font f, int size, TextAnchor at, bool wrap = false)
        {
            var s = new GUIStyle { font = f, fontSize = size, alignment = at, wordWrap = wrap, clipping = TextClipping.Overflow };
            s.normal.textColor = Color.white;
            return s;
        }
        text = S(mono, 14, TextAnchor.UpperLeft, true); small = S(mono, 12, TextAnchor.UpperLeft, true);
        center = S(mono, 13, TextAnchor.UpperCenter, true); right = S(mono, 13, TextAnchor.MiddleRight);
        head = S(wide, 18, TextAnchor.MiddleLeft); huge = S(wide, 62, TextAnchor.MiddleCenter);
        pix = S(dot, 11, TextAnchor.MiddleCenter); kana = S(jp, 13, TextAnchor.MiddleRight);
        button = S(wide, 15, TextAnchor.MiddleCenter);
        button.normal.background = Solid(Bone); button.hover.background = button.active.background = Solid(Acid);
        button.normal.textColor = button.hover.textColor = button.active.textColor = Ink;
    }

    static Texture2D Solid(Color c)
    {
        var t = new Texture2D(1, 1); t.SetPixel(0, 0, c); t.Apply();
        return t;
    }

    void OnGUI()
    {
        if (player == null) return;
        if (text == null) Styles();
        float k = Screen.height / 720f, W = Screen.width / k, H = 720;
        GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1));
        tip = "";
        if (pending != null)
        {
            Box(new Rect(0, 0, W, H), Ink);
            Label(new Rect(0, H / 2 - 50, W, 80), "GENERATING", huge, Acid);
            Label(new Rect(0, H / 2 + 40, W, 26), "carving the planetoid - a few seconds", center, Bone);
            return;
        }

        // damage numbers
        foreach (var n in popups)
        {
            var s = cam.WorldToScreenPoint(n.pos);
            if (s.z > 0) Tag(new Rect(s.x / k - 18, H - s.y / k - 9, 36, 16), n.text, n.mine ? Pink : Ink, n.mine ? Ink : Acid, pix);
        }
        if (state == State.Playing)
        {
            var c = Event.current.mousePosition;
            foreach (var d in new[] { Vector2.up, Vector2.down, Vector2.left, Vector2.right })
                Box(new Rect(c.x + d.x * 9 - (d.x != 0 ? 4 : 1), c.y + d.y * 9 - (d.y != 0 ? 4 : 1), d.x != 0 ? 8 : 2, d.y != 0 ? 8 : 2), Acid);
            Box(new Rect(c.x - 1, c.y - 1, 2, 2), Bone);
        }

        // top left: four emitters, then four flasks
        Tag(new Rect(14, 9, 206, 17), "RODS // 武器 ", Acid, Ink, kana);
        Tag(new Rect(236, 9, 206, 17), "FLASKS // 液体 ", Pink, Ink, kana);
        for (int i = 0; i < 8; i++)
        {
            var r = new Rect(14 + i * 52 + (i >= 4 ? 14 : 0), 28, 48, 48);
            bool on = i == player.selected;
            Box(r, on ? A(Bone, .95f) : A(Ink, .8f));
            Frame(r, on ? Acid : A(Bone, .28f), on ? 3 : 1);
            var fg = on ? Ink : Bone;
            Label(new Rect(r.x + 3, r.y + 3, 12, 12), (i + 1).ToString(), pix, A(fg, .8f));
            if (i < 4 && player.emitters[i] != null)
            {
                var e = player.emitters[i];
                if (on) Box(new Rect(r.x + 4, r.y + 12, 40, 26), Ink);
                Icon(new Rect(r.x + 4, r.y + 5, 40, 40), Icons.Rod(e));
                for (int j = 0; j < e.slots.Length; j++) if (e.slots[j] != null) Box(new Rect(r.x + 6 + j * 5, r.y + 40, 4, 5), e.slots[j].spell.color);
            }
            else if (i >= 4 && player.flasks[i - 4] != null)
            {
                var f = player.flasks[i - 4];
                var c = World.Info[(int)f.mat].color; c.a = 1;
                if (on) Box(new Rect(r.x + 9, r.y + 6, 30, 38), Ink);
                float h = 18 * f.amount / 100;
                Box(new Rect(r.x + 15, r.y + 39 - h, 18, h), c);
                if (h > 1) Box(new Rect(r.x + 15, r.y + 39 - h, 18, 1.5f), A(Bone, .8f));
                Icon(new Rect(r.x + 5, r.y + 5, 38, 40), "flask");
            }
        }

        // top right: health, jet, air, mana, delays, credits, status
        float x = W - 228;
        Tag(new Rect(W - 164, 12, 150, 40), Mathf.CeilToInt(player.hp).ToString(), Pink, Ink, Sized(head, TextAnchor.MiddleCenter, 30));
        Box(new Rect(W - 302, 12, 134, 40), A(Ink, .82f));
        Label(new Rect(W - 300, 14, 128, 18), "VITALS 生命", kana, Bone);
        Label(new Rect(W - 300, 32, 128, 18), "/ " + Mathf.CeilToInt(player.maxHp), right, A(Bone, .75f));
        Bar(x, 62, player.hp / player.maxHp, Pink, "HEALTH", "体力", "hp");
        Bar(x, 84, player.flight / player.flightMax, Acid, "JET", "噴射", "jet");
        float y = 106;
        if (player.air < 5) { Bar(x, y, player.air / 5, new Color(.3f, .7f, 1f), "AIR", "空気", "air"); y += 22; }
        if (player.selected < 4 && player.emitters[player.selected] is Emitter wand)
        {
            Bar(x, y, wand.mana / wand.manaMax, new Color(.55f, .3f, 1f), "MANA", "電力", "mana"); y += 22;
            bool re = wand.rechargeLeft > 0;
            Bar(x, y, re ? wand.rechargeLeft / wand.rechargeFull : wand.delayLeft / wand.delayFull, re ? Orng : Bone, re ? "RECHARGE" : "DELAY", "", re ? "recharge" : "delay"); y += 22;
        }
        Tag(new Rect(W - 164, y + 2, 150, 24), "   " + player.gold, Orng, Ink, Sized(head, TextAnchor.MiddleCenter, 14));
        Icon(new Rect(W - 160, y + 3, 22, 22), "coin");
        y += 32;
        for (int s = 0; s < player.stat.Length; s++)
            if (player.stat[s] > 0 && States[s].icon != null) { Tag(new Rect(W - 114, y + 4, 100, 18), States[s].name, States[s].color, Ink, pix); Icon(new Rect(W - 142, y, 26, 26), States[s].icon); y += 28; }
        foreach (var p in Perks) if (player.perks.Contains(p.id)) { Tag(new Rect(W - 164, y + 4, 150, 18), p.name.ToUpperInvariant(), A(Ink, .85f), Acid, pix); Icon(new Rect(W - 194, y, 26, 26), "perk:" + p.id); y += 28; }

        // bottom left: where you are
        string place = (matter != null ? "PHYSICS ROOM" : inLab ? "DEBUG ROOM" : inDeck ? "SAFE DECK" : LayerNames[depth].ToUpperInvariant());
        int metres = Mathf.RoundToInt(DepthHere);                                 // under this planetoid's ground
        Box(new Rect(14, H - 94, 274, 48), Acid);
        Label(new Rect(24, H - 90, 260, 22), place, head, Ink);
        Label(new Rect(24, H - 66, 150, 16), "DEPTH " + metres + " M", Sized(pix, TextAnchor.MiddleLeft, 11), Ink);
        Label(new Rect(150, H - 66, 56, 16), "深度", kana, Ink);
        Barcode(216, H - 65, 64, 14, Ink);
        if (state == State.Playing && Under(aimAt) is string under)
        {
            var style = Sized(head, TextAnchor.MiddleCenter, 13);
            Tag(new Rect(14, H - 38, style.CalcSize(new GUIContent(under)).x + 20, 24), under, A(Ink, .85f), Bone, style);
        }
        if (state == State.Playing && !inDeck && !inLab)
        {
            var to = Loc(exitPos) - player.Mid;
            string way = (to.y < -3 ? "DOWN " : to.y > 3 ? "UP " : "") + (to.x > 3 ? "RIGHT" : to.x < -3 ? "LEFT" : "");
            var style = Sized(pix, TextAnchor.MiddleLeft, 11);
            Tag(new Rect(14, H - 120, 274, 20), (depth == 3 ? "CORE " : "GOAL LINE ") + Mathf.RoundToInt(to.magnitude) + " M  " + way.Trim(), A(Ink, .85f), Acid, style);
        }
        Tag(new Rect(W - 190, H - 34, 176, 20), "COREFALL // RUN 07", A(Ink, .8f), Bone, pix);

        if (message_t > 0)
        {
            float a = Mathf.Clamp01(message_t);
            var style = Sized(center, TextAnchor.UpperCenter, 12);
            float tall = Mathf.Max(26, style.CalcHeight(new GUIContent(message), 620) + 10);
            var r = new Rect(W / 2 - 330, H - 82 - tall, 660, tall);
            Box(r, A(Ink, .82f * a)); Box(new Rect(r.x, r.y, 34, r.height), A(Acid, a));
            Label(new Rect(r.x, r.y + 5, 34, 16), ">>", pix, A(Ink, a));
            Label(new Rect(r.x + 36, r.y + 5, 620, tall - 8), message, style, A(Bone, a));
        }

        foreach (var e in enemies)
        {
            if (e.type != EnemyType.Warden || !e.alert) continue;
            var r = new Rect(W / 2 - 260, 96, 520, 14);
            Box(r, A(Ink, .85f)); Box(new Rect(r.x + 3, r.y + 3, 514 * e.hp / e.maxHp, 8), Orng);
            Tag(new Rect(r.x, r.yMax, 190, 22), e.type.name.ToUpperInvariant(), Pink, Ink, Sized(head, TextAnchor.MiddleCenter, 13));
        }

        if (near != null && state == State.Playing)
            Prompt(new Rect(92, 140, 460, 112), near);
        if (state == State.Inventory) Inventory(W);
        if (state == State.Paused) PauseMenu(W);
        if (state == State.Debug) DebugPanel(W);
        if (inLab && state == State.Playing) LabNames(W, H);
        if (state == State.Matter) MatterMenu(W);
        if (state == State.Dead || state == State.Won) EndScreen(W, H);
        if (tip != "")
        {
            var m = Event.current.mousePosition;
            var r = new Rect(Mathf.Min(m.x + 14, W - 270), Mathf.Min(m.y + 14, H - 120), 260, 108);
            Box(r, Ink); Frame(r, Acid, 1);
            Label(new Rect(r.x + 9, r.y + 8, r.width - 14, r.height), tip, small, Bone);
        }
        if (held != null) SpellIcon(new Rect(Event.current.mousePosition.x - 22, Event.current.mousePosition.y - 22, 44, 44), held);
        hudDrawn = true;
    }

    readonly System.Collections.Generic.Dictionary<(GUIStyle, TextAnchor, int), GUIStyle> sized = new System.Collections.Generic.Dictionary<(GUIStyle, TextAnchor, int), GUIStyle>();
    GUIStyle Sized(GUIStyle from, TextAnchor at, int size)
    {
        if (!sized.TryGetValue((from, at, size), out var s)) sized[(from, at, size)] = s = new GUIStyle(from) { alignment = at, fontSize = size };
        return s;
    }

    // what the cursor is over, in words; null over empty space
    public string Under(Vector2 at)
    {
        bool On(Actor a) { var l = a.Local((Vector3)at - a.pos); return Mathf.Abs(l.x) < a.half + .15f && l.y > -.1f && l.y < a.height + .15f; }
        if (On(player)) return "you";
        foreach (var e in enemies)
            if (e.type == EnemyType.Warden ? Vector2.Distance(at, e.pos + e.up * 1.3f) < 1.6f : On(e)) return e.type.name.ToLowerInvariant();
        foreach (var k in pickups)
            if (Vector2.Distance(at, k.pos) < (k.type == Pick.Portal ? 1.2f : .5f)) return PickupName(k).ToLowerInvariant();
        foreach (var (a, b, reach, name) in scenery)
        {
            var along = b - a;
            if (Vector2.Distance(at, a + along * Mathf.Clamp01(Vector2.Dot(at - a, along) / along.sqrMagnitude)) < reach) return name;
        }
        var m = world.At(new Vector3(at.x, at.y, Plane));
        return m == Mat.Air ? null
            : m == Mat.Regolith ? "moon soil" : m == Mat.Hull ? "hull plating" : m == Mat.Tank ? "hydrazine tank" : MatName(m);
    }

    static string MatName(Mat m) =>
        m == Mat.LooseRock ? "loose rock" : m == Mat.Lava ? "molten slag" : m == Mat.O2Tank ? "oxygen tank" : m == Mat.CryoTank ? "cryo tank" : m == Mat.CO2 ? "carbon dioxide"
        : m == Mat.Lift ? "lift gel" : m == Mat.DryIce ? "dry ice" : m == Mat.MethaneIce ? "methane ice" : m == Mat.RadOre ? "radioactive ore"
        : m == Mat.Cryo ? "cryo coolant" : m.ToString().ToLowerInvariant();

    string PickupName(Pickup k) =>
        k.type == Pick.Gold ? "credits" : k.type == Pick.Heart ? "heart cell (+25 health)" : k.type == Pick.Restore ? "restore station"
        : k.type == Pick.Portal ? (inDeck ? "lift down" : "exit gate") : k.type == Pick.Arrival ? "arrival gate (closing)" : k.type == Pick.CoreHeart ? "core heart"
        : k.type == Pick.Perk ? System.Array.Find(Perks, p => p.id == k.perk).name
        : k.type == Pick.Spell ? "spell: " + k.spell.name : k.emitter.name;

    void Prompt(Rect r, Pickup k)
    {
        string title = k.type == Pick.Portal ? (inDeck ? "RIDE THE LIFT" : "ENTER THE GATE")
            : k.type == Pick.CoreHeart ? "TAKE THE CORE HEART"
            : k.type == Pick.Perk ? System.Array.Find(Perks, p => p.id == k.perk).name
            : k.type == Pick.Spell ? k.spell.name
            : k.type == Pick.Emitter ? k.emitter.name : null;
        if (title == null) return;
        string body = k.type == Pick.Portal ? (inDeck ? "Down to the next layer." : "To the safe deck: restore, shop and rebuild.")
            : k.type == Pick.Perk ? System.Array.Find(Perks, p => p.id == k.perk).text + ". Choose one."
            : k.type == Pick.Spell ? "Goes into your spell bag."
            : k.type == Pick.Emitter ? Stats(k.emitter) + (k.emitter.shuffle ? "   Shuffles" : "") + "\n" + string.Join(" ", System.Array.ConvertAll(k.emitter.slots, q => q == null ? "-" : q.spell.tag))
            : "The run is won.";
        Box(r, A(Ink, .9f));
        string art = k.type == Pick.Perk ? "perk:" + k.perk : k.type == Pick.Spell ? k.spell.tag : k.type == Pick.Emitter ? Icons.Rod(k.emitter) : null;
        if (art != null) { Box(new Rect(r.x - 78, r.y, 76, 76), A(Ink, .9f)); Icon(new Rect(r.x - 74, r.y + 4, 68, 68), art); }
        Tag(new Rect(r.x, r.y, 42, 28), "E", Acid, Ink, Sized(head, TextAnchor.MiddleCenter, 16));
        Label(new Rect(r.x + 52, r.y + 3, r.width - 130, 24), title.ToUpperInvariant(), Sized(head, TextAnchor.MiddleLeft, 14), Bone);
        if (k.price > 0) Tag(new Rect(r.xMax - 80, r.y, 80, 28), "CR " + k.price, Orng, Ink, Sized(head, TextAnchor.MiddleCenter, 13));
        Label(new Rect(r.x + 10, r.y + 38, r.width - 20, r.height - 40), body, small, A(Bone, .9f));
    }

    static string Stats(Emitter e) => "Delay " + e.castDelay.ToString("0.00") + " s   Recharge " + e.recharge.ToString("0.00") + " s   Mana " + e.manaMax + " (+" + e.manaRegen + "/s)   Spread " + e.spread;

    void Inventory(float W)
    {
        bool can = inDeck || player.perks.Contains("tinker");
        float left = W / 2 - 390;
        var panel = new Rect(left, 100, 780, 560);
        Box(panel, A(Ink, .95f)); Frame(panel, A(Bone, .3f), 1);
        Box(new Rect(left, 66, 780, 34), can ? Acid : Orng);
        Label(new Rect(left + 16, 66, 300, 34), "LOADOUT", head, Ink);
        Label(new Rect(left + 210, 75, 440, 20), can ? "Click a spell to lift it, click a slot to place it." : "You can only rebuild rods in a safe deck.", small, Ink);
        Label(new Rect(left + 700, 66, 64, 34), "装備", kana, Ink);
        for (int i = 0; i < 4; i++)
        {
            float y = 110 + i * 100;
            var e = player.emitters[i];
            Tag(new Rect(left + 16, y, 26, 22), (i + 1).ToString(), i == player.selected ? Pink : Bone, Ink, pix);
            if (e != null) Icon(new Rect(left + 690, y - 4, 54, 54), Icons.Rod(e));
            Label(new Rect(left + 52, y, 700, 22), e == null ? "EMPTY" : e.name.ToUpperInvariant() + (e.shuffle ? "  /  SHUFFLES" : ""), Sized(head, TextAnchor.MiddleLeft, 14), e == null ? A(Bone, .4f) : Bone);
            Box(new Rect(left + 16, y + 93, 748, 1), A(Bone, .15f));
            if (e == null) continue;
            Label(new Rect(left + 52, y + 24, 700, 18), Stats(e) + "   Capacity " + e.capacity, small, A(Bone, .65f));
            for (int j = 0; j < e.slots.Length; j++)
            {
                var r = new Rect(left + 52 + j * 50, y + 42, 46, 46);
                SpellIcon(r, e.slots[j]);
                if (can && GUI.Button(r, GUIContent.none, GUIStyle.none)) { (held, e.slots[j]) = (e.slots[j], held); e.Changed(); Play(Sound.Click); }
            }
        }
        Label(new Rect(left + 16, 512, 300, 20), "SPELL BAG", Sized(head, TextAnchor.MiddleLeft, 14), Acid);
        for (int i = 0; i < 16; i++)
        {
            var r = new Rect(left + 16 + i * 47, 540, 44, 44);
            SpellIcon(r, player.bag[i]);
            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { var t = held; held = player.bag[i]; player.bag[i] = t; Play(Sound.Click); }
        }
        string flasks = "Flasks:";
        foreach (var f in player.flasks) flasks += "   " + (f == null ? "none" : f.amount < 1 ? "empty" : f.mat + " " + Mathf.RoundToInt(f.amount) + "%");
        Label(new Rect(left + 16, 606, 560, 20), flasks, text, A(Bone, .8f));
        Barcode(left + 620, 604, 144, 24, A(Bone, .5f));
    }

    void PauseMenu(float W)
    {
        var p = new Rect(W / 2 - 190, 196, 380, 310);
        Box(p, A(Ink, .95f)); Box(new Rect(p.x, p.y - 56, p.width, 56), Acid);
        Label(new Rect(p.x + 18, p.y - 56, 280, 56), "PAUSED", Sized(head, TextAnchor.MiddleLeft, 30), Ink);
        Label(new Rect(p.x + 300, p.y - 56, 62, 56), "停止", kana, Ink);
        if (GUI.Button(new Rect(p.x + 40, p.y + 30, 300, 40), "CONTINUE", button)) state = State.Playing;
        if (GUI.Button(new Rect(p.x + 40, p.y + 80, 300, 40), "NEW RUN", button)) NewRun();
        if (Application.platform != RuntimePlatform.WebGLPlayer && GUI.Button(new Rect(p.x + 40, p.y + 130, 300, 40), "QUIT", button)) Application.Quit();
        Label(new Rect(p.x + 40, p.y + 196, 320, 100), "A D  move          W / SPACE  jump, jet\nS  crouch             mouse  aim and fire\nRMB  throw flask   F  kick\nE  use                 TAB  inventory", text, Bone);
    }

    // ---------- debug panel (F1): jump to any layer and map kind, or to the safe deck, without playing there ----------
    State beforeDebug;
    int debugLayer, debugKind = -1;

    void DebugPanel(float W)
    {
        var p = new Rect(W / 2 - 300, 110, 600, 604);
        Box(p, A(Ink, .95f)); Box(new Rect(p.x, p.y - 44, p.width, 44), Pink);
        Label(new Rect(p.x + 18, p.y - 44, 400, 44), "DEBUG", Sized(head, TextAnchor.MiddleLeft, 24), Ink);
        Label(new Rect(p.x + 330, p.y - 44, 250, 44), "F1 / ESC to close", Sized(text, TextAnchor.MiddleRight, 13), Ink);
        Label(new Rect(p.x + 20, p.y + 12, 560, 20), "Now: " + (inDeck ? "safe deck after layer " + (depth + 1) : "layer " + (depth + 1) + " " + LayerNames[depth] + " - " + KindNames[(int)mapKind] + (mod == Mod.None ? "" : " (" + ModName + ")")), text, Bone);

        Label(new Rect(p.x + 20, p.y + 44, 200, 20), "LAYER", Sized(head, TextAnchor.MiddleLeft, 14), Acid);
        for (int i = 0; i < 4; i++)
        {
            var r = new Rect(p.x + 20 + i * 142, p.y + 68, 134, 34);
            if (GUI.Button(r, (i + 1) + "  " + LayerNames[i], button)) debugLayer = i;
            if (i == debugLayer) Frame(r, Acid, 3);
        }

        Label(new Rect(p.x + 20, p.y + 118, 560, 20), "MAP KIND", Sized(head, TextAnchor.MiddleLeft, 14), Acid);
        for (int i = -1; i < KindNames.Length; i++)
        {
            int n = i + 1;
            var r = new Rect(p.x + 20 + n % 4 * 142, p.y + 142 + n / 4 * 40, 134, 34);
            if (GUI.Button(r, i < 0 ? "Random" : KindNames[i], button)) debugKind = i;
            if (i == debugKind) Frame(r, Acid, 3);
        }
        var unlocked = new System.Collections.Generic.List<string>();
        if (debugKind >= 0) foreach (var t in Themes[debugKind].fauna) if (t.minLayer <= debugLayer) unlocked.Add(t.name);
        Label(new Rect(p.x + 20, p.y + 262, 560, 18), debugKind < 0 ? "Pick a kind to see its creatures on this layer." : "Creatures here on layer " + (debugLayer + 1) + ": " + string.Join(", ", unlocked) + (debugLayer == 3 ? " + the Core Warden" : ""), text, A(Bone, .8f));

        if (GUI.Button(new Rect(p.x + 20, p.y + 290, 276, 44), "BUILD LEVEL", button)) DebugJump(debugLayer, debugKind, false);
        if (GUI.Button(new Rect(p.x + 304, p.y + 290, 276, 44), "SAFE DECK AFTER LAYER", button)) DebugJump(debugLayer, debugKind, true);
        Label(new Rect(p.x + 20, p.y + 350, 560, 110), "BUILD LEVEL makes a fresh level (a new seed every press) for the layer and kind picked above.\n"
            + "SAFE DECK goes to the rest stop after the picked layer; its lift leads to the next one.\n"
            + "Either way you arrive alive and at full health; your gear is kept.", text, A(Bone, .8f));

        Label(new Rect(p.x + 20, p.y + 462, 560, 20), "TEST OPTIONS", Sized(head, TextAnchor.MiddleLeft, 14), Acid);
        var god = new Rect(p.x + 20, p.y + 484, 276, 30); var jet = new Rect(p.x + 304, p.y + 484, 276, 30);
        if (GUI.Button(god, "IMMORTAL: " + (godMode ? "ON" : "OFF"), button)) godMode = !godMode;
        if (GUI.Button(jet, "INFINITE JETPACK: " + (infiniteJet ? "ON" : "OFF"), button)) infiniteJet = !infiniteJet;
        if (GUI.Button(new Rect(p.x + 20, p.y + 522, 560, 32), "DEBUG ROOM: every material, and a gun that sprays them", button))
        { player.dead = false; player.hp = player.maxHp; deathCause = ""; state = State.Playing; LoadLab(); }
        if (GUI.Button(new Rect(p.x + 20, p.y + 560, 560, 32), "PHYSICS ROOM (prototype): speed, air and heat", button))
        { player.dead = false; player.hp = player.maxHp; deathCause = ""; state = State.Playing; LoadPhysicsRoom(); }
        if (godMode) Frame(god, Acid, 3);
        if (infiniteJet) Frame(jet, Acid, 3);
    }
    public bool godMode, infiniteJet;                          // debug panel: no damage to the player; the jetpack never runs out (until switched off)

    // kind -1 is a random kind from the layer's list
    public void DebugJump(int layer, int kind, bool deck)
    {
        depth = layer;
        player.dead = false; player.hp = player.maxHp; deathCause = "";
        if (deck) LoadDeck();
        else Generate(() => { forceKind = kind; LoadLevel(); forceKind = -1; });
        state = State.Playing;
    }
    public bool InDeck => inDeck;

    void EndScreen(float W, float H)
    {
        bool won = state == State.Won;
        var tint = won ? Acid : Pink;
        Box(new Rect(0, 0, W, H), A(Ink, .84f));
        Box(new Rect(0, 130, W, 130), tint);
        Label(new Rect(0, 140, W, 80), won ? "CORE TAKEN" : "SIGNAL LOST", huge, Ink);
        Label(new Rect(0, 222, W, 26), won ? "勝利  //  RUN 07 COMPLETE" : "信号喪失  //  RUN 07 TERMINATED", Sized(kana, TextAnchor.MiddleCenter, 16), Ink);
        string s = (won ? "" : "Cause of death: " + deathCause + "\n") + "Layer: " + LayerNames[depth] + "\nCreatures killed: " + player.kills + "\nCredits: " + player.gold + "\nTime: " + Mathf.FloorToInt(runTime / 60) + ":" + Mathf.FloorToInt(runTime % 60).ToString("00");
        Label(new Rect(0, 296, W, 140), s, Sized(center, TextAnchor.UpperCenter, 17), Bone);
        Barcode(W / 2 - 120, 440, 240, 22, A(Bone, .6f));
        if (GUI.Button(new Rect(W / 2 - 140, 490, 280, 46), "NEW RUN  [R]", button)) NewRun();
    }
}
