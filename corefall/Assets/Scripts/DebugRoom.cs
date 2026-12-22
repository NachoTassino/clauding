using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The debug room (F1): a basin or a capsule of every material, to watch how they act on each other, and a gun that sprays any loose one.
// It is laid out from the material table, so a new material shows up by itself. Its walls are hull plating: nothing breaks or eats it.
// Liquids, powders and solids sit in pits in the floors; gases (and what would float away) in thin glass you can shoot open.
public partial class Game
{
    public bool inLab;
    Flask kept;                                                    // the flask whose slot the gun takes, given back on leaving
    public readonly List<(Vector2 at, Mat m)> labNames = new List<(Vector2, Mat)>();
    readonly List<(int x0, int y0, int x1, int y1, Mat m)> capsules = new List<(int, int, int, int, Mat)>();
    float refill;

    const int PerRow = 11;
    const float Slot = 4.4f, Pit = 3, RowH = 7, Slab = 2.4f;

    static bool Caged(Mat m) => World.Info[(int)m].kind == Kind.Gas || World.Info[(int)m].kind == Kind.Fire || World.Info[(int)m].density < 0;
    // what the gun can spray: everything that is not rigid
    public static IEnumerable<Mat> Loose() => ((Mat[])Enum.GetValues(typeof(Mat))).Where(m => World.Info[(int)m].kind != Kind.Solid && m != Mat.Air);

    public void LoadLab()
    {
        Clear();
        var all = ((Mat[])Enum.GetValues(typeof(Mat))).Where(m => m != Mat.Air && m != Mat.Hull).ToList();
        var groups = new[] { all.Where(m => World.Info[(int)m].kind == Kind.Solid), all.Where(m => World.Info[(int)m].kind == Kind.Liquid && !Caged(m)),
            all.Where(m => World.Info[(int)m].kind == Kind.Powder), all.Where(Caged) };
        var rows = new List<List<Mat>>(); int start = 0;
        for (int g = 0; g < groups.Length; g++)
        {
            var list = groups[g].ToList();
            if (g == 1) start = rows.Count;                        // you arrive beside the liquids
            for (int i = 0; i < list.Count; i += PerRow) rows.Add(list.GetRange(i, Mathf.Min(PerRow, list.Count - i)));
        }
        float wide = 5 + PerRow * Slot + 1, high = rows.Count * RowH + 1;
        var w = world = new World(Cell(wide), Cell(high), rng.Next());
        inLab = true; inDeck = false; surface = 0;
        w.TankLit = p => litTanks.Add(p);
        w.Blast = (p, r) => blasts.Add((p, r));
        w.Thud = (k, v) => PlayAt(v > 8 ? Sound.Boom : Sound.Hit, new Vector3(k.Centre.x, k.Centre.y, Plane));
        w.Fill(0, 0, 0, w.W - 1, w.H - 1, 0, Mat.Hull);
        labNames.Clear(); capsules.Clear();
        float Top(int r) => Slab + r * RowH;                       // the floor of row r
        for (int r = 0; r < rows.Count; r++)
        {
            float top = Top(r);
            Block(.6f, top, wide - .6f, top + RowH - Slab, Mat.Air);
            for (int i = 0; i < rows[r].Count; i++)
            {
                var m = rows[r][i]; float x = 5 + i * Slot;
                if (Caged(m))
                {
                    Block(x, top, x + Pit, top + 2.6f, Mat.Glass);
                    Block(x + .2f, top + .2f, x + Pit - .2f, top + 2.4f, m);
                    capsules.Add((Cell(x), Cell(top), Cell(x + Pit), Cell(top + 2.6f), m));
                    labNames.Add((new Vector2(x + Pit / 2, top + 3), m));
                }
                else
                {
                    Block(x, top - 2, x + Pit, top, m);
                    labNames.Add((new Vector2(x + Pit / 2, top + .5f), m));
                }
            }
            for (float x = 7; x < wide; x += 2 * Slot) AddLight(P(x, top + 3.6f), Bone, 11, 1.6f);
        }
        Block(.6f, Top(0), 3.6f, Top(rows.Count - 1) + RowH - Slab, Mat.Air);       // the shaft between the floors (fly up it)
        Ambience(new Color(.06f, .05f, .12f), Acid, 0);
        w.WakeAll();

        kept = player.flasks[0];
        player.flasks[0] = new Flask { mat = Mat.Water, amount = 100, gun = true };
        player.selected = 4;
        player.pos = P(4.2f, Top(start) + .05f); player.vel = Vector3.zero; player.burning = 0; aimAt = player.pos + new Vector3(4, 1.2f);
        Say("Debug room. LMB sprays, RMB picks the material. Fly the shaft on the left to change floors. F1 to leave.", 9);
    }

    void LeaveLab()
    {
        inLab = false; matter = null;
        if (player?.flasks[0] == null || !player.flasks[0].gun) return;
        player.flasks[0] = kept;
        if (player.selected == 4 && kept == null) player.selected = 0;
    }

    // what fades on its own (smoke, steam, fire, plasma) is topped up while its glass is whole
    void UpdateLab(float dt)
    {
        if (!inLab || (refill -= dt) > 0) return;
        refill = 1;
        foreach (var (x0, y0, x1, y1, m) in capsules)
        {
            bool whole = true; int wall = Cell(.2f);
            for (int x = x0; x < x1 && whole; x++) whole = world.Get(x, y0, 0) == Mat.Glass && world.Get(x, y1 - 1, 0) == Mat.Glass;
            for (int y = y0; y < y1 && whole; y++) whole = world.Get(x0, y, 0) == Mat.Glass && world.Get(x1 - 1, y, 0) == Mat.Glass;
            if (!whole) continue;
            for (int x = x0 + wall; x < x1 - wall; x++) for (int y = y0 + wall; y < y1 - wall; y++) if (world.Get(x, y, 0) == Mat.Air) world.Set(x, y, 0, m);
        }
    }

    // the names over the basins, and the gun's menu
    void LabNames(float W, float H)
    {
        foreach (var (at, m) in labNames)
        {
            var v = cam.WorldToViewportPoint(new Vector3(at.x, at.y, Plane));
            if (v.x < 0 || v.x > 1 || v.y < 0 || v.y > 1) continue;
            Label(new Rect(v.x * W - 60, (1 - v.y) * H - 8, 120, 16), MatName(m), Sized(text, TextAnchor.MiddleCenter, 11), Bone);
        }
    }

    void MatterMenu(float W)
    {
        var list = matter != null ? RoomMaterials.ToList() : Loose().ToList();      // the physics room has its own
        var p = new Rect(W / 2 - 330, 110, 660, 20 + (list.Count + 3) / 4 * 40);
        Box(p, A(Ink, .95f)); Box(new Rect(p.x, p.y - 44, p.width, 44), Acid);
        Label(new Rect(p.x + 18, p.y - 44, 400, 44), "MATERIAL GUN", Sized(head, TextAnchor.MiddleLeft, 24), Ink);
        Label(new Rect(p.x + 390, p.y - 44, 250, 44), "RMB / ESC to close", Sized(text, TextAnchor.MiddleRight, 13), Ink);
        var gun = player.flasks[0];
        for (int i = 0; i < list.Count; i++)
        {
            var r = new Rect(p.x + 12 + i % 4 * 160, p.y + 12 + i / 4 * 40, 156, 34);
            if (GUI.Button(r, "    " + MatName(list[i]), button)) { gun.mat = list[i]; state = State.Playing; }
            var c = World.Info[(int)list[i]].color; c.a = 1;
            Box(new Rect(r.x + 7, r.y + 10, 14, 14), c);
            if (gun.mat == list[i]) Frame(r, Acid, 3);
        }
    }
}
