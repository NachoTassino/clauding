using System.Collections.Generic;
using UnityEngine;

public class Controls
{
    public Vector2 move;
    public bool jump, jumpDown, crouch, fire, fireDown, alt, altDown, kick, interact;
    public int select = -1, scroll;
}

public class Actor
{
    public Vector3 pos, vel;                  // pos = feet
    public float half = .3f, height = 1.7f;
    public float hp = 100, maxHp = 100;
    public float air = 5, sinceHurtSound;
    public readonly float[] stat = new float[5];                 // seconds left of each Status (Status.cs)
    public float this[Status s] { get => stat[(int)s]; set => stat[(int)s] = value; }
    public float burning { get => stat[(int)Status.Burning]; set => stat[(int)Status.Burning] = value; }
    public float wet { get => stat[(int)Status.Wet]; set => stat[(int)Status.Wet] = value; }
    public float oiled { get => stat[(int)Status.Oiled]; set => stat[(int)Status.Oiled] = value; }
    public float bloody { get => stat[(int)Status.Bloody]; set => stat[(int)Status.Bloody] = value; }
    public float chilled { get => stat[(int)Status.Chilled]; set => stat[(int)Status.Chilled] = value; }
    public bool onGround, blocked, inLiquid, headUnder, flies, dead;
    public GameObject model;
    public Rig rig;
    // gravity is straight down: a body's up is the world's up
    public Vector3 up => Vector3.up;
    public Vector3 right => Vector3.right;
    public Vector3 Mid => pos + up * height * .5f;
    public Vector3 Head => pos + up * (height - .2f);
    public Vector3 Local(Vector3 w) => new Vector3(w.x, w.y, 0);
    public Vector3 ToWorld(Vector3 l) => new Vector3(l.x, l.y, 0);
    public void Push(Vector3 world) => vel += Local(world);

    public bool Collides(World w, Vector3 p)
    {
        int x0 = World.C(p.x - half), x1 = World.C(p.x + half), y0 = World.C(p.y + .01f), y1 = World.C(p.y + height), z0 = 0, z1 = 0;
        for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) for (int z = z0; z <= z1; z++)
            if (w.Blocks(x, y, z)) return true;
        return false;
    }

    // as close to `hit` as the body goes from `free` without touching (halving the gap a few times)
    Vector3 Touch(World w, Vector3 free, Vector3 hit)
    {
        for (int k = 0; k < 7; k++) { var m = (free + hit) * .5f; if (Collides(w, m)) hit = m; else free = m; }
        return free;
    }

    public void Move(World w, float dt)
    {
        blocked = false;
        bool wasGround = onGround; onGround = false;
        // overlapped (a settled piece, sand, cooled lava): step out to the nearest free spot; buried deeper than that, dig up slowly
        if (Collides(w, pos))
        {
            vel = Vector3.zero;
            for (float r = World.S; r <= 1.6f; r += World.S)
                foreach (var side in new[] { up, -right, right, up - right, up + right, -up })
                    if (!Collides(w, pos + side * r)) { pos += side * r; return; }
            pos += up * dt * 3; return;
        }
        Vector3 d = vel * dt;
        int n = Mathf.Max(1, Mathf.CeilToInt(d.magnitude / .2f));
        d /= n;
        for (int i = 0; i < n; i++)
        {
            if (d.x != 0)
            {
                var p = pos + right * d.x;
                if (!Collides(w, p)) pos = p;
                else
                {
                    bool climbed = false;                               // walk up ledges as high as half a metre
                    for (float h = World.S + .01f; h <= .53f && !climbed && (wasGround || inLiquid); h += World.S)
                        if (!Collides(w, p + up * h) && !Collides(w, pos + up * h)) { pos = p + up * h; climbed = true; }
                    if (!climbed) { blocked = true; vel.x = 0; d.x = 0; }
                }
            }
            if (d.y != 0)
            {
                var p = pos + up * d.y;
                if (!Collides(w, p)) pos = p;
                else
                {
                    if (d.y < 0) { onGround = true; pos = Touch(w, pos, p); }
                    vel.y = 0; d.y = 0;
                }
            }
        }
        // stay planted when walking down small steps
        if (!onGround && wasGround && vel.y <= 0 && !flies && !inLiquid)
            for (float h = World.S; h <= .53f; h += World.S)
                if (Collides(w, pos - up * h)) { pos = Touch(w, pos - up * (h - World.S), pos - up * h); onGround = true; break; }
        if (!onGround && vel.y <= 0 && Collides(w, pos - up * .05f)) onGround = true;
    }
}

public class Player : Actor
{
    public const float RunSpeed = 6f, AccelGround = .15f, AccelAir = .1f, Gravity = 35f, JumpSpeed = 9.5f,
        FlyUp = 9.5f, MaxFall = 18f, FlyTime = 3f, RechargeGround = 6f, RechargeAir = .4f, RechargeAirDelay = 44f / 60f;
    public float flight = FlyTime, flightMax = FlyTime, airTime;
    public Emitter[] emitters = new Emitter[4];
    public Flask[] flasks = new Flask[4];
    public List<Slot> bag = new List<Slot>();
    public HashSet<string> perks = new HashSet<string>();
    public int selected, gold, kills;
}

public class Flask { public Mat mat; public float amount; public bool gun; }      // gun: the debug room's, never empties

public class EnemyType
{
    public string name; public float hp, speed, melee, size, height, shotDamage, shotSpeed, interval;
    public bool flies, explodes, fireProof, acidProof; public Color color; public string shot;
    public int minLayer;                     // the first layer (0-based) it can turn up on: deeper layers unlock tougher creatures

    static EnemyType T(string name, float hp, float speed, float melee, float size, float height, Color c, bool flies = false) =>
        new EnemyType { name = name, hp = hp, speed = speed, melee = melee, size = size, height = height, color = c, flies = flies };
    EnemyType Gun(string tag, float dmg, float speed, float every) { shot = tag; shotDamage = dmg; shotSpeed = speed; interval = every; return this; }
    EnemyType From(int layer) { minLayer = layer; return this; }

    public static readonly EnemyType Mite = T("Hull Mite", 8, 4.2f, 10, .3f, .6f, new Color(.75f, .24f, .2f));
    public static readonly EnemyType Drifter = T("Drifter", 15, 2.6f, 12, .4f, .8f, new Color(.6f, .3f, .9f), true);
    public static readonly EnemyType Scav = T("Scavver", 22, 3f, 8, .35f, 1.6f, new Color(.55f, .5f, .2f)).Gun("PIN", 8, 16, 1.4f);
    public static readonly EnemyType Popper = new EnemyType { name = "Popper Drone", hp = 10, speed = 4.5f, melee = 5, size = .35f, height = .7f, color = new Color(.9f, .25f, .1f), flies = true, explodes = true }.From(1);
    public static readonly EnemyType Welder = new EnemyType { name = "Welder Bot", hp = 45, speed = 2.2f, melee = 12, size = .45f, height = 1.6f, color = new Color(.9f, .55f, .1f), fireProof = true }.Gun("EMB", 8, 14, 1.1f).From(1);
    public static readonly EnemyType Spitter = new EnemyType { name = "Bloom Spitter", hp = 40, speed = 2f, melee = 14, size = .5f, height = 1.1f, color = new Color(.35f, .75f, .15f), acidProof = true }.Gun("ACID", 10, 14, 2.2f).From(2);
    public static readonly EnemyType Golem = new EnemyType { name = "Slag Golem", hp = 110, speed = 1.8f, melee = 30, size = .65f, height = 2f, color = new Color(.46f, .22f, .16f), fireProof = true }.Gun("RKT", 25, 14, 3f).From(3);
    public static readonly EnemyType Warden = new EnemyType { name = "Core Warden", hp = 900, speed = 3f, melee = 35, size = 1.3f, height = 2.6f, color = new Color(.8f, .65f, .2f), flies = true, fireProof = true, acidProof = true }.Gun("SPK", 14, 20, .8f).From(3);
}

public class Enemy : Actor
{
    public EnemyType type; public bool alert, frozen; public float think, cooldown = 1, wander, yaw;
    public Vector3 wanderDir;
}
