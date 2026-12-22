using UnityEngine;

// The physics room (F1): a closed chamber run by the prototype simulation (Matter.cs) instead of the cell rules. What it holds is
// copied into the world's cells, so it is drawn, lit and stood on like any other level.
public partial class Game
{
    public Matter matter;                       // set while the player is in the physics room
    int roomX, roomY;                           // where the chamber's first cell is in the world
    float matterClock, boomWait;

    public static readonly Mat[] RoomMaterials = { Mat.Water, Mat.Oil, Mat.Lava, Mat.Sand, Mat.Snow, Mat.Smoke, Mat.Steam, Mat.Fire };

    public void LoadPhysicsRoom()
    {
        Clear();
        const int W = 560, H = 240;
        roomX = roomY = 24;
        var w = world = new World(W + 48, H + 48, rng.Next());
        inLab = true; inDeck = false; surface = 0;
        w.TankLit = p => litTanks.Add(p);
        w.Blast = (p, r) => blasts.Add((p, r));
        w.Fill(0, 0, 0, w.W - 1, w.H - 1, 0, Mat.Hull);
        w.Fill(roomX, roomY, 0, roomX + W - 1, roomY + H - 1, 0, Mat.Air);
        labNames.Clear(); capsules.Clear();

        var m = matter = new Matter(W, H, rng.Next());
        void Box(int x0, int y0, int x1, int y1, Mat what) { for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) m.Set(x, y, what); }
        Box(0, 0, W - 1, 5, Mat.Hull);                                                   // the floor
        Box(0, 0, 3, H - 1, Mat.Hull); Box(W - 4, 0, W - 1, H - 1, Mat.Hull); Box(0, H - 4, W - 1, H - 1, Mat.Hull);
        Box(120, 6, 125, 60, Mat.Hull); Box(270, 6, 275, 60, Mat.Hull); Box(126, 6, 269, 50, Mat.Water);    // the pool
        Box(30, 6, 100, 30, Mat.Sand); Box(45, 31, 85, 45, Mat.Sand);                    // a sand heap
        Box(290, 6, 295, 30, Mat.Hull); Box(360, 6, 365, 30, Mat.Hull); Box(296, 6, 359, 22, Mat.Oil);
        Box(400, 6, 405, 34, Mat.Hull); Box(520, 6, 525, 34, Mat.Hull); Box(406, 6, 519, 20, Mat.Lava);
        Box(410, 110, 470, 125, Mat.Ice);                                                // ice over the slag: it drips
        Box(140, 100, 200, 103, Mat.Hull); Box(150, 104, 190, 118, Mat.Snow);
        Box(4, 90, 90, 94, Mat.Hull);                                                    // the ledge you start on
        Sync();

        Ambience(new Color(.06f, .05f, .12f), Acid, 0);
        for (int x = 40; x < W; x += 90) AddLight(P((roomX + x) * World.S, (roomY + 170) * World.S), Bone, 14, 1.7f);

        kept = player.flasks[0];
        player.flasks[0] = new Flask { mat = Mat.Water, amount = 100, gun = true };
        player.selected = 4;
        player.pos = P((roomX + 60) * World.S, (roomY + 96) * World.S); player.vel = Vector3.zero; player.burning = 0; aimAt = player.pos + new Vector3(4, 0);
        matterClock = 0;
        Say("Physics room (prototype). LMB sprays, RMB picks, F blows up at the cursor. Jump in the pool. F1 to leave.", 9);
    }

    // what the simulation holds, into the world's cells
    void Sync()
    {
        for (int y = 0; y < matter.H; y++)
            for (int x = 0; x < matter.W; x++)
            {
                var m = matter.type[y * matter.W + x];
                if (world.Get(roomX + x, roomY + y, 0) != m) world.Set(roomX + x, roomY + y, 0, m);
            }
    }

    // two steps of the simulation for every 1/30 s, the player in the middle of it
    void UpdateMatter(float dt)
    {
        boomWait -= dt;
        matterClock += dt;
        int steps = 0;
        for (; matterClock >= 1f / 60 && steps < 3; steps++)
        {
            matterClock -= 1f / 60;
            float cells = 1 / World.S / 60;                                 // metres a second to cells a step
            int x0 = World.C(player.pos.x - player.half) - roomX, x1 = World.C(player.pos.x + player.half) - roomX;
            int y0 = World.C(player.pos.y) - roomY, y1 = World.C(player.pos.y + player.height) - roomY;
            var drift = matter.Body(x0, y0, x1, y1, player.vel.x * cells, player.vel.y * cells);
            if (drift.sqrMagnitude > .1f) player.vel += new Vector3(drift.x, drift.y) / cells * .02f;      // a current or a blast carries you
            matter.Step();
        }
        if (matterClock > .1f) matterClock = 0;
        if (steps > 0) Sync();
    }

    // the gun: a stream of particles with the speed it leaves with
    void Pump(Mat m)
    {
        float cell = 1 / World.S;
        var from = Muzzle; var dir = AimDir;
        for (int n = 0; n < 8; n++)
        {
            int x = Mathf.RoundToInt(from.x * cell + Random.Range(-2f, 2f)) - roomX, y = Mathf.RoundToInt(from.y * cell + Random.Range(-2f, 2f)) - roomY;
            if (matter.Get(x, y) != Mat.Air) continue;
            matter.Set(x, y, m, dir.x * 3 + Random.Range(-.25f, .25f), dir.y * 3 + Random.Range(-.25f, .25f));
        }
    }

    void RoomBlast()
    {
        if (boomWait > 0) return;
        boomWait = .3f;
        matter.Blast(World.C(aimAt.x) - roomX, World.C(aimAt.y) - roomY, 34);
        PlayAt(Sound.Boom, aimAt);
        vfx.Play("explosion", aimAt, Vector3.up, Color.white, .8f);
    }
}
