using Core;
using Engine;

// The passive modules: they work while the weapon that has them is in his hands, from any slot, without firing
public partial class App
{
    float guard = 1; bool guarded; int haunts;        // the energy of the shield, whether it is up, and the steps until the ghost fires again
    Vector2 ghost;                                    // where it floats
    bool Worn(Module m) => armed && !player.Dead && Gun != null && Gun.Has(m);
    Vector2 Tip { get { var way = Aim; float far = 0; while (far < Muzzle && !Shots.Stops(grid, Shoulder.x + way.x * (far + 1), Shoulder.y + way.y * (far + 1))) far++; return Shoulder + way * far; } }

    void Accompany()
    {
        bool fire = Worn(Module.Torch), spark = Worn(Module.SparkTorch);
        if (fire || spark)
        {
            // it takes to what is within its reach. (Nothing of it is loose in the room, or it would burn him)
            var tip = Tip; int cx = Mathf.FloorToInt(tip.x), cy = Mathf.FloorToInt(tip.y);
            for (int k = 0; k < 6; k++)
            {
                int x = cx + Random.Range(-4, 5), y = cy + Random.Range(-4, 5);
                if (fire) grid.Ignite(x, y); if (spark) grid.Electrify(x, y);
            }
            if (fire) exhaust.Spark(tip, new Color(1, .6f, .15f), new Color(.6f, .15f, .02f)); if (spark && Random.value < .6f) exhaust.Spark(tip, new Color(.6f, .85f, 1), new Color(.2f, .3f, .9f));
        }
        // the shield fills in four seconds, the one in front in two
        bool round = Worn(Module.Shield), front = !round && Worn(Module.FrontShield);
        if (guarded) guard = player.Guard;                  // what is left after the blows of this step
        guarded = round || front; guard = Mathf.Min(1, guard + (front ? .5f : .25f) / 60);
        player.Guard = guarded ? guard : 0; var aim = Aim; (player.GuardX, player.GuardY) = front ? (aim.x, aim.y) : (0, 0);

        if (!Worn(Module.Ghost)) { ghost = Vector2.zero; return; }
        var over = new Vector2(player.X + Player.Wide * .5f - figure.Facing * 9, player.Y + player.High + 9 + Mathf.Sin(Time.frameCount * .05f) * 1.5f);
        ghost = ghost == Vector2.zero ? over : Vector2.Lerp(ghost, over, .12f);
        if (--haunts > 0 || !(Shots.Nearest(bodies, ghost, 200, null, actors) is Vector2 goal) || !Sees(ghost, goal)) return;
        haunts = 25; shots.Launch(grid, ghost, Quaternion.Euler(0, 0, Random.Range(-8f, 8f)) * (goal - ghost).normalized, 0, Projectile.Bolt, .75f);
    }

    // whether nothing stands between, but what lives where it looks
    bool Sees(Vector2 from, Vector2 to)
    {
        float far = (to - from).magnitude; var way = (to - from) / Mathf.Max(1, far);
        for (float d = 0; d < far; d++) { var at = from + way * d; if (Shots.Stops(grid, at.x, at.y)) { var on = bodies.Holding(Mathf.FloorToInt(at.x), Mathf.FloorToInt(at.y)); return on != null && on.Lives; } }
        return true;
    }

    static readonly string[] Spook = { "wwo...oww", "..o...o..", ".ooooooo.", "oowwwwwoo", "owkkrkkwo", ".owwwwwo.", "..ooooo..", "....w...." };
    void Companions()
    {
        void Dot(int x, int y, Color c, float much) { if (grid.In(x, y) && !Shots.Stops(grid, x, y)) { int i = y * W + x; pixels[i] = Color32.Lerp(pixels[i], c, much); } }
        void Lamp(Vector2 at, Vector3 c) { int x = Mathf.FloorToInt(at.x), y = Mathf.FloorToInt(at.y); if (grid.In(x, y)) glow.Lamp(x, y, c); }
        // a torch lights all round it, not only where it is
        void Light(Vector3 c) { var tip = Tip; Lamp(tip, c * 3); for (int k = 0; k < 8; k++) for (int r = 22; r <= 66; r += 22) Lamp(tip + new Vector2(Mathf.Cos(k * .785f), Mathf.Sin(k * .785f)) * r, c * (22f / r) * Random.Range(.85f, 1f)); }
        if (Worn(Module.Torch)) Light(new Vector3(1, .62f, .25f)); if (Worn(Module.SparkTorch)) Light(new Vector3(.4f, .7f, 1));
        if (guarded && !player.Dead)
        {
            var middle = new Vector2(player.X + Player.Wide * .5f, player.Y + player.High * .5f); var aim = new Vector2(player.GuardX, player.GuardY); bool works = guard >= .2f; var hue = aim == Vector2.zero ? new Color(.35f, .8f, 1) : new Color(.4f, .95f, .8f);
            for (int v = -22; v <= 22; v++)
                for (int u = -22; u <= 22; u++)
                {
                    float far = Mathf.Sqrt(u * u + v * v); if (far > 21.5f || far < 14 || aim != Vector2.zero && (u * aim.x + v * aim.y) / far < .087f) continue;
                    Dot(Mathf.FloorToInt(middle.x) + u, Mathf.FloorToInt(middle.y) + v, hue, (far > 20 ? .75f : .12f * (far - 14) / 7) * (works ? .35f + .65f * guard : .15f));
                }
        }
        if (ghost != Vector2.zero)
        {
            int gx = Mathf.FloorToInt(ghost.x) - 4, gy = Mathf.FloorToInt(ghost.y) + 4;
            for (int r = 0; r < Spook.Length; r++) for (int c = 0; c < 9; c++) { char k = Spook[r][c]; if (r == 0 && (Time.frameCount / 2 + c) % 3 == 0) k = '.'; if (k != '.') Dot(gx + c, gy - r, k == 'w' ? new Color(.74f, .79f, .82f) : k == 'k' ? new Color(.07f, .09f, .12f) : k == 'r' ? new Color(.4f, .95f, 1) : new Color(.36f, .41f, .46f), 1); }
            Lamp(ghost, new Vector3(.25f, .6f, .7f));
        }
    }
}
