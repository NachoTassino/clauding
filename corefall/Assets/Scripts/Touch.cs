using UnityEngine;

// Phone controls: a move stick under the left thumb, an aim-and-fire stick under the right, and a few buttons.
public partial class Game
{
    public static bool Mobile => Application.isMobilePlatform || Application.platform == RuntimePlatform.WebGLPlayer;

    const float StickReach = 60, DeadZone = 18;                    // in HUD units
    int moveFinger = -1, aimFinger = -1;
    Vector2 moveFrom, moveTo, aimFrom, aimTo;
    bool jetWas, fireWas, altWas;
    float frame = 1f / 60;                                         // smoothed, for the counter

    // the HUD is drawn taller-than-life on a phone so it can be read; menus need the full 720
    float HudHeight => Mobile && state == State.Playing ? 560 : 720;
    float HudScale => Screen.height / HudHeight;

    // buttons, in HUD units from the top left
    Rect Button(int i)
    {
        float W = Screen.width / HudScale, H = HudHeight;
        switch (i)
        {
            case 0: return new Rect(W - 96, H - 262, 76, 62);      // jet
            case 1: return new Rect(W - 180, H - 252, 76, 52);     // throw flask
            case 2: return new Rect(W - 264, H - 232, 76, 52);     // kick
            case 3: return new Rect(W - 290, H - 160, 76, 52);     // use
            case 4: return new Rect(W / 2 - 84, 8, 80, 40);        // bag
            default: return new Rect(W / 2 + 4, 8, 80, 40);        // pause
        }
    }
    static readonly string[] ButtonNames = { "JET", "THROW", "KICK", "USE", "BAG", "II" };
    static Rect Slot(int i) => new Rect(14 + i * 52 + (i >= 4 ? 14 : 0), 28, 48, 48);

    void ReadTouch()
    {
        float k = HudScale, W = Screen.width / k;
        frame = Mathf.Lerp(frame, Time.unscaledDeltaTime, .05f);
        bool playing = state == State.Playing, jet = false, alt = false;
        bool moving = false, aiming = false;

        foreach (var t in Input.touches)
        {
            var p = new Vector2(t.position.x / k, (Screen.height - t.position.y) / k);
            bool began = t.phase == TouchPhase.Began, ended = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;
            if (ended)
            {
                if (!Screen.fullScreen) Screen.fullScreen = true;   // browsers only allow this after a touch
                if (t.fingerId == moveFinger) moveFinger = -1;
                if (t.fingerId == aimFinger) aimFinger = -1;
                continue;
            }
            if (began && Button(4).Contains(p)) { state = playing ? State.Inventory : state == State.Inventory ? State.Playing : state; DropHeld(); continue; }
            if (began && Button(5).Contains(p)) { state = playing ? State.Paused : state == State.Paused || state == State.Inventory ? State.Playing : state; DropHeld(); continue; }
            if (!playing) continue;

            if (t.fingerId == moveFinger) { moveTo = p; moving = true; continue; }
            if (t.fingerId == aimFinger) { aimTo = p; aiming = true; continue; }
            if (Button(0).Contains(p)) { jet = true; continue; }
            if (Button(1).Contains(p)) { alt = true; continue; }
            if (Button(2).Contains(p)) { input.kick |= began; continue; }
            if (Button(3).Contains(p)) { input.interact |= began; continue; }
            if (!began) continue;
            bool slot = false;
            for (int i = 0; i < 8; i++) if (Slot(i).Contains(p)) { input.select = i; slot = true; }
            if (slot) continue;
            if (p.x < W * .45f && moveFinger < 0) { moveFinger = t.fingerId; moveFrom = moveTo = p; moving = true; }
            else if (p.x > W * .55f && aimFinger < 0) { aimFinger = t.fingerId; aimFrom = aimTo = p; aiming = true; }
        }
        if (!moving) moveFinger = -1;
        if (!aiming) aimFinger = -1;

        var move = moving ? moveTo - moveFrom : Vector2.zero;      // y grows downwards
        float dir = Mathf.Abs(move.x) > DeadZone ? Mathf.Sign(move.x) : 0;
        input.move = new Vector2(dir, 0);
        input.crouch = move.y > DeadZone * 2;
        jet |= move.y < -DeadZone * 2;
        input.jump = jet; input.jumpDown |= jet && !jetWas;

        var aim = aiming ? aimTo - aimFrom : Vector2.zero;
        bool fire = aim.magnitude > DeadZone;
        input.fire = fire; input.fireDown |= fire && !fireWas;
        input.alt = alt; input.altDown |= alt && !altWas;
        jetWas = jet; fireWas = fire; altWas = alt;

        if (!playing) return;
        // aim where the right stick points; otherwise look the way you walk
        if (fire) aimAt = (Vector3)((Vector2)Chest + new Vector2(aim.x, -aim.y).normalized * 6) + Vector3.forward * Plane;
        else aimAt = Chest + Vector3.right * (dir != 0 ? dir : facing) * 6;
    }

    void DrawTouch(float W, float H)
    {
        for (int i = state == State.Playing ? 0 : 4; i < 6; i++)
        {
            if ((state == State.Dead || state == State.Won) && i >= 4) continue;
            var r = Button(i);
            Box(r, A(Ink, .55f)); Frame(r, A(Bone, .5f), 2);
            Label(r, ButtonNames[i], Sized(head, TextAnchor.MiddleCenter, 15), Bone);
        }
        if (state == State.Playing)
        {
            Stick(moveFinger >= 0, moveFrom, moveTo, new Vector2(110, H - 110), "MOVE");
            Stick(aimFinger >= 0, aimFrom, aimTo, new Vector2(W - 110, H - 110), "AIM");
        }
        Label(new Rect(W / 2 - 40, 52, 80, 16), Mathf.RoundToInt(1 / frame) + " FPS", pix, A(Bone, .7f));
        if (Screen.height > Screen.width) Tag(new Rect(W / 2 - 110, H / 2 - 20, 220, 40), "TURN YOUR PHONE", Acid, Ink, Sized(head, TextAnchor.MiddleCenter, 16));
    }

    void Stick(bool held, Vector2 from, Vector2 to, Vector2 rest, string name)
    {
        var at = held ? from : rest;
        var knob = held ? from + Vector2.ClampMagnitude(to - from, StickReach) : rest;
        Frame(new Rect(at.x - StickReach, at.y - StickReach, StickReach * 2, StickReach * 2), A(Bone, held ? .5f : .25f), 2);
        Box(new Rect(knob.x - 22, knob.y - 22, 44, 44), A(held ? Acid : Bone, .45f));
        if (!held) Label(new Rect(at.x - 40, at.y - 10, 80, 20), name, pix, A(Bone, .8f));
    }
}
