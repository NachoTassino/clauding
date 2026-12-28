using System;
using Core;
using Engine;
using Random = Engine.Random;

// How he is, at the top right: his life, the plasma of the jet, the energy of what he holds or what is in the vacuum, his air when it goes down, and his gold. Under it, what he is better with and what he is stained with.
// Of the same plates as his weapons and items, at the top left (see Menu); the pieces are in Hud
public partial class App
{
    const string Cross_ = "..###../..#+#../####+##/#+++++#/##+####/..#+#../..###..", Flame_ = "...#.../..##.../..###../.####../.##+##./.#+++#./..#+#..", Battery_ = "..###../.#####./.##+##./.#++##./.##++#./.##+##./.#####.", Bubble_ = "..###../.#...#./#..#..#/#.#...#/#.....#/.#...#./..###..", Coin_ = "..###../.#####./##+++##/##+#+##/##+++##/.#####./..###..", Endless_ = "..##...##../.#..#.#..#./.#...#...#./.#..#.#..#./..##...##..";
    internal const int Panel_ = 132; internal const uint Charge = 0xe0c83a; float rich; int coins;      // the colour of what the weapons go on; and how lately he found gold
    // under what goes along the top when he draws
    int Under_ => Mathf.CeilToInt(bar.Foot / Hud.T) + Menu.Edge;

    // how badly he has just been hurt: the edges of the window redden, and he bleeds, as much as it took from him
    static Texture2D edges_; float wound; int whole_;
    void Wounded()
    {
        int lost = whole_ - player.Health; whole_ = player.Health; if (lost > 1 && !player.Dead) { wound = Mathf.Min(1, Mathf.Max(wound, .3f) + lost / 30f); for (int k = 0; k < Mathf.Min(24, lost * 2); k++) exhaust.Drop(Heart, new Vector2(Random.Range(-1.8f, 1.8f), Random.Range(-.2f, 2f)), new Color(.55f, .05f, .05f)); }
        wound = Mathf.Max(0, wound - Time.deltaTime * 1.5f); if (wound <= 0) return;
        if (edges_ == null) { const int N = 64; edges_ = new Texture2D(N, N); for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float u = Mathf.Abs(x - N / 2 + .5f) / (N / 2), v = Mathf.Abs(y - N / 2 + .5f) / (N / 2), far = Mathf.Max(u, v) * .7f + Mathf.Sqrt(u * u + v * v) * .3f; edges_.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01((far - .72f) / .35f))); } edges_.Apply(); }
        GUI.color = new Color(.75f, .03f, .02f, .8f * wound); GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), edges_); GUI.color = Color.white;
    }

    void Vitals()
    {
        int x = Hud.Wide - Panel_ - Menu.Edge, y = Under_, row = y + 7; bool air = player.Air < 1 && !player.Dead; float dt = Time.deltaTime, life = player.Dead ? 0 : player.Health / (float)player.Most; if (player.Gold != coins) { if (player.Gold > coins) rich = 1; coins = player.Gold; } rich = Mathf.Max(0, rich - dt * 2);
        Hud.Plate(x, y, Panel_, 54 + (air ? 9 : 0), 5); float beat = life < .3f ? .62f + .38f * Mathf.Sin(Time.frameCount * .16f) : 1;
        void Row(string figure, uint hue, float share, int tall, float glow = 1, bool faint = false) { Hud.Figure(figure, x + 8, row + tall / 2 - 3, faint ? Hud.Dim : Color.Lerp(Hud.Of(hue), Color.white, .25f)); Hud.Tube(x + 19, row, 82, tall, share, hue, tall > 6 ? 5 : 3, glow); }
        Row(Cross_, 0xe2432f, life, 11, beat); if (immortal) Hud.Figure(Endless_, x + Panel_ - 20, row + 3, Hud.Pale); else Hud.Say(player.Dead ? "0" : player.Health.ToString(), x + Panel_ - 8, row + 1, life < .3f ? Color.Lerp(Hud.Bad, Hud.Pale, 1 - beat) : Hud.Pale, true); row += 15;
        Row(Flame_, 0x9a6cf0, player.Fuel, 5, player.Flying ? .85f + .15f * Mathf.Sin(Time.frameCount * .9f) : 1); if (endless) Hud.Figure(Endless_, x + Panel_ - 20, row, Hud.Dim); row += 9;
        // the battery of the weapon in his hands; with something else there, it is off
        bool gun = armed && Gun != null; Row(Battery_, Charge, gun ? Gun.energy / Gun.most : 0, 5, 1, !gun); if (gun) Hud.Number(Mathf.FloorToInt(Gun.energy), x + Panel_ - 9, row, Hud.Pale, true); row += 9; if (air) { Row(Bubble_, player.Air < .3f ? 0xe2432fu : 0x86d8d0, player.Air, 5, player.Air < .3f ? .6f + .4f * Mathf.Sin(Time.frameCount * .3f) : 1); row += 9; }
        Hud.Figure(Coin_, x + 8, row + 1, Color.Lerp(Hud.Of(0xe0b040), Color.white, rich)); Hud.Say(player.Gold.ToString(), x + 20, row, Color.Lerp(Hud.Of(0xf0cc70), Color.white, rich));
        int low = Worn(x, y + 57 + (air ? 9 : 0)); Tell(x, low);
    }
    internal (float, uint) Vacuumed => (dust.Count / (float)Fullest, Dust_());
    // the colour of what there is most of in the vacuum
    uint Dust_()
    {
        if (dust.Count == 0) return 0x6a6a6a; Span<int> all = stackalloc int[256]; all.Clear(); foreach (byte m in dust) all[m]++; int most = 0; for (int m = 1; m < 256; m++) if (all[m] > all[most]) most = m; return Core.Material.All[most].color;
    }

    // something told at the left of the panel
    void Beside(int x, int y, string name, string about) { float at = (x - 8) * Hud.T, s = bar.Scale; bar.Sign(new Vector2(at - 170 * s, (y + 5) * Hud.T), name, true); bar.Sign(new Vector2(at - 170 * s, (y + 5) * Hud.T + 18 * s), about, false); }

    // each thing he is better with: its figure in a well, and all about it when he points at it. How low they come
    int Worn(int x, int y)
    {
        int n = 0; Perk told = null; foreach (var p in perks.order)
        {
            int u = x + 1 + n % 9 * 14 + 2, v = y + n / 9 * 15; n++; var m = Pointer / Hud.T; bool on = m.x >= u && m.y >= v && m.x < u + 14 && m.y < v + 14; if (on) told = p; Hud.Well(u, v, 14, 14, 0, on ? 2 : 0); Hud.Figure(p.icon, u + 2, v + 2, Hud.Of(p.hue)); if (perks[p] > 1) Hud.Number(perks[p], u + 13, v + 8, Hud.Pale, true);
        }
        int low = n == 0 ? y : y + ((n - 1) / 9 + 1) * 15 + 2; if (told != null) Beside(x, y, told.name, told.about); return low;
    }
}
