using System;
using Core;
using Engine;

// How he is, at the top right: his life, the plasma of the jet, the energy of what he holds or what is in the vacuum, his air when it goes down, and his gold. Under it, what he is better with and what he is stained with.
// Of the same plates as his weapons and items, at the top left (see Menu); the pieces are in Hud
public partial class App
{
    const string Cross_ = "..###../..#+#../####+##/#+++++#/##+####/..#+#../..###..", Flame_ = "...#.../..##.../..###../.####../.##+##./.#+++#./..#+#..", Bolt_ = "....##./...##../..##.../.#####./...##../..##.../.##....", Bubble_ = "..###../.#...#./#..#..#/#.#...#/#.....#/.#...#./..###..", Coin_ = "..###../.#####./##+++##/##+#+##/##+++##/.#####./..###..", Endless_ = "..##...##../.#..#.#..#./.#...#...#./.#..#.#..#./..##...##..", Nozzle_ = "##...../###..../.###.../..###../...####/....###/.....##";
    internal const int Panel_ = 132; float hurt_ = 1, rich; int coins;      // the life that is still shown in white after a blow; and how lately he found gold
    // under what goes along the top when he draws
    int Under_ => Mathf.CeilToInt(bar.Foot / Hud.T) + 6;

    void Vitals()
    {
        int x = Hud.Wide - Panel_ - 6, y = Under_, row = y + 7; bool air = player.Air < 1 && !player.Dead; float dt = Time.deltaTime, life = player.Dead ? 0 : player.Health / (float)player.Most; hurt_ = life > hurt_ ? life : Mathf.Max(life, hurt_ - dt * .35f); if (player.Gold != coins) { if (player.Gold > coins) rich = 1; coins = player.Gold; } rich = Mathf.Max(0, rich - dt * 2);
        Hud.Plate(x, y, Panel_, 54 + (air ? 9 : 0), 5); float beat = life < .3f ? .62f + .38f * Mathf.Sin(Time.frameCount * .16f) : 1;
        void Row(string figure, uint hue, float share, int tall, float lost = 0, float glow = 1, bool faint = false) { Hud.Figure(figure, x + 8, row + tall / 2 - 3, faint ? Hud.Dim : Color.Lerp(Hud.Of(hue), Color.white, .25f)); Hud.Tube(x + 19, row, 82, tall, share, hue, tall > 6 ? 5 : 3, lost, glow); }
        Row(Cross_, 0xe2432f, life, 11, hurt_, beat); if (immortal) Hud.Figure(Endless_, x + Panel_ - 20, row + 3, Hud.Pale); else Hud.Say(player.Dead ? "0" : player.Health.ToString(), x + Panel_ - 8, row + 1, life < .3f ? Color.Lerp(Hud.Bad, Hud.Pale, 1 - beat) : Hud.Pale, true); row += 15;
        Row(Flame_, 0x9a6cf0, player.Fuel, 5, 0, player.Flying ? .85f + .15f * Mathf.Sin(Time.frameCount * .9f) : 1); if (endless) Hud.Figure(Endless_, x + Panel_ - 20, row, Hud.Dim); row += 9;
        if (Sucks) { uint hue = Dust_(); Row(Nozzle_, hue, dust.Count / (float)Fullest, 5); Hud.Number(firing || erasing ? (dust.Count + 9) / 10 * 10 : dust.Count, x + Panel_ - 9, row, Hud.Pale, true); }
        else if (armed && Gun != null) { bool slow = Gun.reload > 0; Row(Bolt_, slow ? 0xffb03au : 0x4fb6e8, slow ? Mathf.Clamp01(1 - Gun.reload / (float)Gun.recharge) : Gun.energy / Gun.most, 5); Hud.Number(Mathf.FloorToInt(Gun.energy), x + Panel_ - 9, row, Hud.Pale, true); }
        else Row(Bolt_, 0x4fb6e8, 0, 5, 0, 1, true); row += 9; if (air) { Row(Bubble_, player.Air < .3f ? 0xe2432fu : 0x86d8d0, player.Air, 5, 0, player.Air < .3f ? .6f + .4f * Mathf.Sin(Time.frameCount * .3f) : 1); row += 9; }
        Hud.Figure(Coin_, x + 8, row + 1, Color.Lerp(Hud.Of(0xe0b040), Color.white, rich)); Hud.Say(player.Gold.ToString(), x + 20, row, Color.Lerp(Hud.Of(0xf0cc70), Color.white, rich)); if (level != null) { string at = "Nivel " + level.number; Hud.Say(at, x + Panel_ - 8, row, Hud.Of(0xaeb4b2), true); }
        int low = Worn(x, y + 57 + (air ? 9 : 0)); Tell(x, low);
    }
    internal (float, uint) Vacuumed => (dust.Count / (float)Fullest, Dust_());
    // the colour of what there is most of in the vacuum
    uint Dust_()
    {
        if (dust.Count == 0) return 0x6a6a6a; Span<int> all = stackalloc int[256]; all.Clear(); foreach (byte m in dust) all[m]++; int most = 0; for (int m = 1; m < 256; m++) if (all[m] > all[most]) most = m; return Core.Material.All[most].color;
    }

    // each thing he is better with: its figure in a well, and all about it when he points at it. How low they come
    int Worn(int x, int y)
    {
        int n = 0; Perk told = null; foreach (var p in perks.order)
        {
            int u = x + 1 + n % 9 * 14 + 2, v = y + n / 9 * 15; n++; var m = Pointer / Hud.T; bool on = m.x >= u && m.y >= v && m.x < u + 14 && m.y < v + 14; if (on) told = p; Hud.Well(u, v, 14, 14, 0, on ? 2 : 0); Hud.Figure(p.icon, u + 2, v + 2, Hud.Of(p.hue)); if (perks[p] > 1) Hud.Number(perks[p], u + 13, v + 8, Hud.Pale, true);
        }
        int low = n == 0 ? y : y + ((n - 1) / 9 + 1) * 15 + 2; if (told != null) { float at = (x - 8) * Hud.T, s = bar.Scale; bar.Sign(new Vector2(at - 170 * s, (y + 5) * Hud.T), told.name, true); bar.Sign(new Vector2(at - 170 * s, (y + 5) * Hud.T + 18 * s), told.about + (told.cost == "" ? "" : ". Contra: " + told.cost), false); } return low;
    }
}
