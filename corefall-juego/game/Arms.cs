using System.Collections.Generic;
using Core;
using Engine;

// What he does with what he carries, and the two ways of using the mouse in the sandbox: to draw, or to shoot.
public partial class App
{
    public bool armed;                               // the mouse shoots; otherwise it draws
    public readonly Pack pack = new Pack();
    public Weapon[] arms => pack.arms;
    public int held;                                 // what is in his hands: a weapon, or past them one of the items
    public Menu menu;
    Item Handy => held < arms.Length ? null : pack.items[held - arms.Length];
    Weapon Gun => held < arms.Length ? arms[held] : null;
    public Shots shots = new Shots();
    public Vector2 target;                           // the cell he aims at
    public bool firing;                              // the trigger is down
    public bool limitless;                           // the weapons never lack energy: for the sandbox
    Toolbar draws, guns;                             // the bar of each
    public static System.Random Dice = SelfTest.Wanted ? new System.Random(1) : new System.Random();
    const float Muzzle = 13;                         // cells from his shoulder

    public const int Chest = 23, Low = 13;             // how high what he holds is, over his feet; and with his knees bent
    Vector2 Shoulder => player.Down ? new Vector2(player.X + Player.Wide * .5f + player.Falls * 5, player.Y + 6) : new Vector2(player.X + Player.Wide * .5f, player.Y + (player.Over ? player.High - (player.Ducked ? Low : Chest) : player.Ducked ? Low : Chest));
    internal Vector2 Aim { get { var way = target - Shoulder; return way.magnitude < 1 ? new Vector2(figure.Facing, 0) : way.normalized; } }

    public static readonly string[] Drawings =
    {
        "............/............/............/..#########./..#++++++##./..######..../..##+......./..##......../..##......../............/............/............",
        "............/............/............/.########.../##++++++####/############/..##+#+#..../..##.#.#..../..##...#..../............/............/............",
        "............/............/..........##/..########../##+++++++.##/..########../##+++++++.##/..########../..##......##/..##......../............/............",
        "............/....####..../....#..#..../............/############/##++++++++../######....../##.#......../............/............/............/............",
        "............/............/...######.../...#++++#.../.##########./.#++++++####/.##########./..##.####.../..##.#++#.../.....####.../............/............",
        "............/............/............/############/#++++++++++#/######.##.../.##..####.../.##..#++#.../......#++#../......####../............/............",
    };

    void Arsenal()
    {
        draws = bar;
        guns = new Toolbar { low = true };
        menu = new Menu(this);
        guns.Label("Modo"); Switch(guns);
        guns.Space();
        guns.Label("Poner en la mano un arma nueva");
        // a button for each family: click after click, from the plainest of it to the best
        for (int i = 0; i < WeaponType.Families.Length; i++)
        {
            var kin = WeaponType.Of((Family)i); var family = (Family)i; string head = WeaponType.Families[i] + ": cada clic, la que sigue";
            var piece = guns.Add(Toolbar.Icon(Drawings[i]), head, () => { if (held >= arms.Length) held = Mathf.Max(0, System.Array.IndexOf(arms, null)); arms[held] = Weapon.Born(kin[(kin.IndexOf(Gun?.type) + 1) % kin.Count], Dice); });
            piece.lit = () => Gun?.type.family == family;
        }
        Kit(); Switch(draws);
    }

    // what he begins with
    public void Kit()
    {
        menu.swap = null; perks.Clear(); vigor = 0; run = new Run(); player?.stains.Clear(); carried = null;
        for (int i = 0; i < arms.Length; i++) arms[i] = Weapon.Born(WeaponType.All[i], Dice);
        System.Array.Clear(pack.items, 0, pack.items.Length); System.Array.Clear(pack.bag, 0, pack.bag.Length); held = 0;
        dust.Clear(); motes.Clear(); blown.Clear(); pack.items[0] = Item.Vacuum; pack.items[1] = Item.Rock; pack.bag[0] = Item.Rock; { int at = 1; foreach (var part in new Part[] { Module.Two, Module.Faster, Module.Homing, Projectile.Trigger, Projectile.Ball, Projectile.Orb, Projectile.Digger, Projectile.Bomb }) pack.bag[at++] = part; }
    }

    void Switch(Toolbar on)
    {
        var swap = on.Add(Toolbar.Icon("............/.....##...../...##++##.../..#..++..#../.#...##...#./.#+######+#./.#+######+#./.#...##...#./..#..++..#../...##++##.../.....##...../............"), "Cambiar entre dibujar y disparar  (Control)", Arm, 104);
        swap.caption = () => armed ? "Disparar" : "Dibujar"; swap.lit = () => armed;
    }

    public void Arm() { Finish(); measured = null; armed = !armed; firing = false; menu.open = false; menu.dragged = null; bar = armed ? guns : draws; }

    // one step: the weapons gain energy, the one in his hands fires, and what is in the air goes on
    void Shoot()
    {
        for (int k = 0; k < arms.Length; k++) if (arms[k] is Weapon w) w.Step(.5f * perks[Perk.Overload] + (reaped > 0 ? w.most / 60 : 0), k == held); if (reaped > 0) reaped--;
        if (armed && firing && !player.Dead && player.stains.stuck == 0 && Gun != null)
        {
            var out_ = new List<Thrown>();
            // (enough for anything, and what is left of it is not kept)
            if (limitless) Gun.energy = 1e6f;
            if (Gun.Fire(out_, Dice)) { if (perks[Perk.Overload] > 0) Gun.Hurry(perks[Perk.Overload]); Gun.wait += 2 * perks[Perk.Focused]; } if (perks.Any) Better(out_);
            if (limitless) Gun.energy = Gun.most;
            if (Gun.bled > 0) { player.Bleed(Gun.bled); Gun.bled = 0; }
            float angle = Mathf.Atan2(Aim.y, Aim.x);
            float back = 0; foreach (var o in out_) { shots.Launch(grid, Shoulder, angle, Muzzle, o); actors.Heard(Shoulder, angle, o); back += o.what.Recoil * Mathf.Cos(o.turn * Mathf.Deg2Rad); } if (back > 0) player.Recoil(-Aim.x * Mathf.Min(4, back), -Aim.y * Mathf.Min(4, back)); if (out_.Count > 0 && Gun.type.kick > 0) player.Thrust(-Aim.x * Gun.type.kick, -Aim.y * Gun.type.kick + (Gun.type.kick > 3 ? 1.5f : 0));
            bool hush = out_.TrueForAll(o => o.what.twist.hush); if (!hush) actors.Noise(Shoulder, 1, null); if (out_.Count > 0) Noise(out_[0].what.look == Projectile.Look.Beam ? "laser" : out_[0].what.look == Projectile.Look.Drop ? "chorro" : "disparo", Shoulder, hush ? .2f : .8f);
        }
        Vacuums(); Accompany(); shots.actors = actors; shots.veiled = level == null && shut.Count == 0 ? null : Veiled;
        shots.aim = target; shots.fit = player.Health / (float)player.Most; Bend(); shots.Step(grid, bodies, exhaust);
        foreach (var (at, wide) in shots.struck) Noise(wide > 3 ? "estallido" : "impacto", at, wide > 3 ? .8f : .4f); shots.struck.Clear();
    }

    // the wheel goes over what there is, and passes what is empty
    public void Turn(int by)
    {
        int all = arms.Length + pack.items.Length;
        for (int k = 1; k <= all && by != 0; k++)
        {
            int at = ((held + by * k) % all + all) % all;
            if (at < arms.Length ? arms[at] != null : pack.items[at - arms.Length] != null) { held = at; return; }
        }
    }

    const float Throwing = 23;                       // m/s
    // the item in his hands flies where he aims, as an object like any other
    public void Throw()
    {
        if (Handy == null || Handy == Item.Vacuum || player.Dead) return;
        var way = Aim; float far = 0;
        while (far < 14 && !Shots.Stops(grid, Shoulder.x + way.x * (far + 5), Shoulder.y + way.y * (far + 5))) far++;
        var b = bodies.Drop(Shoulder + way * far, Prop.Of(Handy));
        b.physics.linearVelocity = way * Throwing + new Vector2(player.Vx, player.Vy) * 30 / CellsPerMetre;      // and half of his own speed
        b.physics.angularVelocity = Random.Range(-500f, 500f); Noise("tirar", Shoulder);
        pack.items[held - arms.Length] = null;
    }

    // the nearest thing he can take, within reach
    public Bodies.Body Near()
    {
        Bodies.Body found = null; float least = 26; var he = new Vector2(player.X + Player.Wide * .5f, player.Y + player.High * .4f);
        foreach (var b in bodies.list)
        {
            if (b.prop?.item == null) continue;
            float far = (b.physics.position * CellsPerMetre - he).magnitude;
            if (far < least) (found, least) = (b, far);
        }
        return found;
    }
    // left at his feet, to be taken again: what is lost for good is lost by him. False when he cannot now
    internal static int Look(object thing) => thing is Weapon w ? Mathf.Max(0, (int)w.type.family - 1) : thing is Projectile p ? p.energy > 60 ? 3 : 2 : ((Part)thing).sort == Sort.Passive ? 1 : 0;
    public bool Lay(object thing)
    {
        if (player.Dead || Inside || thing == null || thing == Item.Vacuum) return false; var at = new Vector2(player.X + Player.Wide * .5f + Random.Range(-7f, 7f), player.Y + 3);
        if (thing is Item item) bodies.Drop(at + new Vector2(0, 6), Prop.Of(item)); else { var (cx, cy) = Corner; decos.Add(new Deco { kind = thing is Weapon ? "arma" : "modulo", look = Look(thing), x = (int)at.x + cx, y = (int)at.y + cy, how = Deco.How.Rests, loose = true, holds = thing }); }
        Noise("tirar", Shoulder); return true;
    }
    // what lies about in the level: a part to the backpack; a weapon with the others, or, with no room for it, in place of the one of his he chooses, that stays there
    bool Take(Deco d)
    {
        if (player.Dead || !Room_(d.holds)) return false; if (d.holds is Weapon && System.Array.IndexOf(arms, null) < 0) { menu.swap = d; menu.open = false; menu.dragged = null; return true; }
        if (!pack.Stow(d.holds)) return false; if (d.Altar) d.holds = null; else decos.Remove(d); Noise("levantar", Shoulder); return true;
    }
    // while he chooses which of the four to leave, all stands still and the keys and the mouse are for that. True until it is over. `number`: the one he presses, from 0, or less than that
    public bool Choosing(Vector2 at, int number, bool leftDown, bool rightDown, bool never)
    {
        if (menu.swap == null) return false; var d = menu.swap; if (player.Dead || decos?.Contains(d) != true || d.holds is not Weapon w) { menu.swap = null; return false; }
        if (leftDown && !left) number = menu.Over(at); never |= rightDown && !right; (left, right) = (leftDown, rightDown); pressed = erasing = firing = false; if (never) menu.swap = null; if (never || number < 0) return true;
        menu.swap = null; (arms[number], d.holds) = (w, arms[number]); if (!d.Altar) d.look = Look(d.holds); Noise("levantar", Shoulder); return true;
    }
    // over the nearest thing that lies there, or floats over an altar, and over his head, what it is; and over that, its card. Where that is, when there is one
    internal Rect? Finds()
    {
        if (!armed || menu.swap != null || Near() != null || Found() is not Deco found) return null;
        var (x, y, scale) = View(); var (ox, oy) = Corner; var he = HeAt(); float at = x + (found.x - ox) * scale, foot = y + (H - found.y + oy) * scale, over = Mathf.Min(foot - (found.Altar ? 54 : 16) * scale, y + (H - he.y - player.High - 7) * scale); var said = bar.Sign(new Vector2(at, over), Room_(found.holds) ? "E  " + Called(found.holds) : Called(found.holds) + ": no hay lugar", true);
        if (menu.open || player.Dead) return null; float left = Mathf.Min(Mathf.Min(said.x, at - 14 * scale), x + he.x * scale), right = Mathf.Max(Mathf.Max(said.xMax, at + 14 * scale), x + (he.x + Player.Wide) * scale), top = Mathf.Min(said.y, y + (H - he.y - player.High) * scale); return menu.Lying(found.holds, new Rect(left, top, right - left, Mathf.Max(foot, y + (H - he.y) * scale) - top));
    }
    public bool Pick() { var b = Near(); if (b == null && Found() is Deco d) return Take(d); if (b == null || player.Dead || !pack.Stow(b.prop.item)) return false; bodies.Remove(b); Noise("levantar", Shoulder); return true; }
}
