using System.Collections.Generic;
using Core;
using UnityEngine;

// The weapons he carries, and the two ways of using the mouse in the sandbox: to draw, or to shoot.
public partial class App
{
    public bool armed;                               // the mouse shoots; otherwise it draws
    public readonly Weapon[] arms = new Weapon[4];
    public int held;                                 // which of them is in his hands
    public Shots shots = new Shots();
    public Vector2 target;                           // the cell he aims at
    public bool firing;                              // the trigger is down
    Toolbar draws, guns;                             // the bar of each
    static readonly System.Random Dice = new System.Random();
    const float Muzzle = 13;                         // cells from his shoulder

    Vector2 Shoulder => new Vector2(player.X + Player.Wide * .5f, player.Y + 19);
    Vector2 Aim { get { var way = target - Shoulder; return way.magnitude < 1 ? new Vector2(figure.Facing, 0) : way.normalized; } }

    static readonly string[] Drawings =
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
        guns = new Toolbar();
        guns.Label("Modo"); Switch(guns);
        guns.Space();
        guns.Label("Poner en la mano un arma nueva");
        for (int i = 0; i < WeaponType.All.Length; i++)
        {
            var type = WeaponType.All[i];
            var piece = guns.Add(Toolbar.Icon(Drawings[i]), type.name + ": " + type.about, () => arms[held] = new Weapon(type, Dice));
            piece.lit = () => arms[held].type == type;
            if (i < arms.Length) arms[i] = new Weapon(type, Dice);
        }
        Switch(draws);
    }

    void Switch(Toolbar on)
    {
        var swap = on.Add(Toolbar.Icon("............/.....##...../...##++##.../..#..++..#../.#...##...#./.#+######+#./.#+######+#./.#...##...#./..#..++..#../...##++##.../.....##...../............"), "Cambiar entre dibujar y disparar  (Tab)", Arm, 104);
        swap.caption = () => armed ? "Disparar" : "Dibujar"; swap.lit = () => armed;
    }

    public void Arm() { Finish(); measured = null; armed = !armed; firing = false; bar = armed ? guns : draws; }

    // one step: the weapons gain energy, the one in his hands fires, and what is in the air goes on
    void Shoot()
    {
        foreach (var w in arms) w.Step();
        if (armed && firing && !player.Dead)
        {
            var out_ = new List<(Projectile what, float turn)>();
            arms[held].Fire(out_, Dice);
            float angle = Mathf.Atan2(Aim.y, Aim.x);
            foreach (var (what, turn) in out_) { float a = angle + turn * Mathf.Deg2Rad; shots.Launch(grid, Shoulder, new Vector2(Mathf.Cos(a), Mathf.Sin(a)), Muzzle, what, arms[held].speed); }
        }
        shots.Step(grid, bodies, exhaust);
    }
}
