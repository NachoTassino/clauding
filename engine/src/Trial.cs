using System;
using System.Collections.Generic;
using Core;
using UnityEngine;

// --try-input: keys and mouse sent through the window's own queue, with the window hidden, and what the game made of them, in the log
static class Trial
{
    public static readonly List<double> took = new List<double>(); static double began = -1; static int stage, water, bodies, shots; static float x0; static bool good = true;
    static void Key(uint code, bool down) { var e = new Sdl.Event { type = down ? Sdl.KeyDown : Sdl.KeyUp, scancode = code }; Sdl.SDL_PushEvent(ref e); }
    static void Mouse(uint type, float x, float y, byte button = 0) { var e = new Sdl.Event { type = type, x = x, y = y }; if (type != Sdl.Motion) e.button = button; Sdl.SDL_PushEvent(ref e); }
    static void Say(string what, bool right, string how) { good &= right; Program.Log((right ? "good  " : "WRONG ") + what + ": " + how); }

    public static void Step(App app)
    {
        double now = Environment.TickCount64 / 1000.0; if (app.player == null) return; if (began < 0) began = now; double t = now - began; float mx = Screen.width * .5f, my = Screen.height * .3f;
        bool At(double when) { if (t < when) return false; stage++; return true; }
        switch (stage)
        {
            case 0: if (At(.5)) { took.Clear(); x0 = app.player.X; Key(7, true); } break;                                                                                       // D
            case 1: if (At(1.5)) { Key(7, false); Say("D walks", app.player.X > x0 + 20, (app.player.X - x0) + " cells"); x0 = app.player.Y; Key(44, true); } break;             // space
            case 2: if (At(2)) { Key(44, false); Say("space flies", app.player.Y > x0 + 10, (app.player.Y - x0) + " cells up"); water = app.grid.Count(Mat.Water); Mouse(Sdl.Motion, mx, my); Mouse(Sdl.ButtonDown, mx, my, 1); } break;
            case 3: if (At(2.5)) { Mouse(Sdl.ButtonUp, mx, my, 1); Say("the left button pours water", app.grid.Count(Mat.Water) > water + 100, (app.grid.Count(Mat.Water) - water) + " cells"); bodies = app.bodies.list.Count; Key(5, true); Key(5, false); } break;      // B
            case 4: if (At(2.7)) { Say("B leaves a crate", app.bodies.list.Count == bodies + 1, bodies + " to " + app.bodies.list.Count); Key(43, true); Key(43, false); } break;       // tab
            case 5: if (At(3)) { Say("tab opens the menu", app.menu.open && app.armed, "open " + app.menu.open); app.player.MoveTo(20, 60); Key(43, true); Key(43, false); Mouse(Sdl.Motion, mx + 200, my); Mouse(Sdl.ButtonDown, mx + 200, my, 1); } break;
            case 6: shots = Math.Max(shots, app.shots.Count); if (At(3.3)) { Say("the button shoots", shots > 0, shots + " in the air, open " + app.menu.open + ", held " + app.held + ", firing " + app.firing + ", target " + app.target); Mouse(Sdl.ButtonUp, mx + 200, my, 1); } break;
            case 7: if (At(5)) { took.Sort(); Say("frames", took[took.Count / 2] < 10, took.Count + ", half under " + took[took.Count / 2].ToString("0.0") + " ms, one in a hundred over " + took[took.Count * 99 / 100].ToString("0.0")); Application.Quit(good ? 0 : 1); } break;
        }
    }
}
