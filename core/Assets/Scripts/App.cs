using Core;
using Unity.U2D.Physics;
using UnityEngine;
using System.Collections.Generic;

// The sandbox: one screen of 427 x 242 cells (Noita's picture), painted with the mouse. Unity gives the window, the input and Box2D.
public class App : MonoBehaviour
{
    public const int W = 427, H = 242;
    public const float CellsPerMetre = 10;          // for Box2D, which likes objects of about a metre

    public Cells grid;
    public Player player;
    bool jumped;
    Texture2D picture;
    public Bodies bodies;
    Color32[] pixels;
    float clock;
    Mat brush = Mat.Water;
    int radius = 6;
    const int Crate = 12;                            // cells

    public static PhysicsWorld Physics => PhysicsWorld.defaultWorld;

    void Start()
    {
        Application.targetFrameRate = 60;
        picture = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        pixels = new Color32[W * H];
        var cam = new GameObject("Camera").AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.cullingMask = 0;

        var world = Physics;
        world.simulationType = PhysicsWorld.SimulationType.Script;
        world.gravity = new Vector2(0, -350 / CellsPerMetre);      // Noita's pull, 350 cells/s2
        Reset();
        if (SelfTest.Wanted) gameObject.AddComponent<SelfTest>().app = this;
    }

    // a floor, walls, two basins and two ledges; on the left, a puddle and a bank of sand up to the pool
    public void Reset()
    {
        bodies?.Clear();
        grid = new Cells(W, H, 7);
        void Fill(int x0, int y0, int x1, int y1, Mat m) { for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) grid.Set(x, y, m); }
        Fill(0, 0, W - 1, 11, Mat.Rock); Fill(0, 0, 3, H - 1, Mat.Rock); Fill(W - 4, 0, W - 1, H - 1, Mat.Rock);
        Fill(120, 12, 127, 70, Mat.Rock); Fill(258, 12, 265, 70, Mat.Rock); Fill(128, 12, 257, 60, Mat.Water);
        Fill(330, 12, 335, 45, Mat.Rock); Fill(336, 12, 422, 30, Mat.Oil);
        Fill(4, 120, 90, 125, Mat.Rock); Fill(200, 160, 300, 165, Mat.Rock); Fill(220, 166, 280, 195, Mat.Sand);
        Fill(32, 12, 33, 14, Mat.Rock); Fill(67, 12, 68, 14, Mat.Rock); Fill(34, 12, 66, 14, Mat.Water);
        for (int x = 70; x < 120; x++) Fill(x, 12, x, Mathf.Min(x - 58, 61), Mat.Sand);
        player = new Player(grid, 14, 12);

        bodies = new Bodies(grid);
        bodies.Drop(new Vector2(296, 12 + Crate / 2), Crate, Crate);       // one to push
        bodies.Drop(new Vector2(190, 63), 44, 5);                          // a plank on the pool, to stand on or cut
        bodies.Drop(new Vector2(40, 126 + Crate / 2), Crate, Crate);
    }

    public Bodies.Body DropBox(Vector2 cell) => bodies.Drop(cell, Crate, Crate);

    // one step of 1/60 s: the player first, then the grid around it, then Box2D
    public void Step(int walk = 0, bool swim = false, bool dive = false)
    {
        player.Step(walk, jumped, swim, dive);
        jumped = false;
        bodies.Step(player);
        grid.Step();
    }

    void Update()
    {
        if (SelfTest.Wanted) return;
        var cell = MouseCell();
        if (Input.GetMouseButton(0)) Paint(cell, brush, brush == Mat.Rock || brush == Mat.Wood ? 1f : .35f);
        if (Input.GetMouseButton(1)) { Paint(cell, Mat.Air, 1); bodies.Cut(cell, radius); }
        if (Input.GetKeyDown(KeyCode.Alpha1)) brush = Mat.Rock;
        if (Input.GetKeyDown(KeyCode.Alpha2)) brush = Mat.Sand;
        if (Input.GetKeyDown(KeyCode.Alpha3)) brush = Mat.Water;
        if (Input.GetKeyDown(KeyCode.Alpha4)) brush = Mat.Oil;
        if (Input.GetKeyDown(KeyCode.Alpha5)) brush = Mat.Wood;
        if (Input.GetKeyDown(KeyCode.Alpha6)) brush = Mat.Lava;
        if (Input.GetKeyDown(KeyCode.Alpha7)) brush = Mat.Fire;
        if (Input.GetKeyDown(KeyCode.B)) DropBox(cell);
        if (Input.GetKeyDown(KeyCode.C)) Reset();
        if (Input.GetKeyDown(KeyCode.G)) player.MoveTo(Mathf.Clamp((int)cell.x - Player.Wide / 2, 4, W - 4 - Player.Wide), Mathf.Clamp((int)cell.y, 12, H - Player.Tall));
        int walk = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1 : 0) - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1 : 0);
        jumped |= Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow);
        bool swim = Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
        bool dive = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
        radius = Mathf.Clamp(radius + (int)Mathf.Sign(Input.mouseScrollDelta.y) * (Input.mouseScrollDelta.y == 0 ? 0 : 2), 1, 30);

        clock = Mathf.Min(clock + Time.deltaTime, 3f / 60);
        while (clock >= 1f / 60) { clock -= 1f / 60; Step(walk, swim, dive); }
    }

    // a round brush; thin matter is sprinkled, so it pours
    public void Paint(Vector2 at, Mat m, float density)
    {
        int cx = Mathf.FloorToInt(at.x), cy = Mathf.FloorToInt(at.y);
        for (int y = -radius; y <= radius; y++)
            for (int x = -radius; x <= radius; x++)
            {
                if (x * x + y * y > radius * radius || Random.value > density) continue;
                var there = grid.Get(cx + x, cy + y);
                if (m == Mat.Air ? there != Mat.Air && there != Mat.Actor : there == Mat.Air) grid.Set(cx + x, cy + y, m);
                else if (m == Mat.Fire) grid.Ignite(cx + x, cy + y);          // the torch lights what it touches
                if (m == Mat.Air) grid.Wake(cx + x, cy + y);
            }
    }

    // where the picture sits in the window: whole pixels, as large as fits
    (float x, float y, int scale) View()
    {
        int scale = Mathf.Max(1, Mathf.Min(Screen.width / W, Screen.height / H));
        return ((Screen.width - W * scale) / 2, (Screen.height - H * scale) / 2, scale);
    }

    Vector2 MouseCell()
    {
        var (x, y, scale) = View();
        return new Vector2((Input.mousePosition.x - x) / scale, (Input.mousePosition.y - y) / scale);
    }

    static Color32 Colour(byte mat, byte shade)
    {
        var m = Core.Material.All[mat];
        int tone = m.grain == 0 ? 0 : shade % m.grain - m.grain / 2;
        return new Color32((byte)Mathf.Clamp((int)(m.color >> 16) + tone, 0, 255), (byte)Mathf.Clamp((int)(m.color >> 8 & 255) + tone, 0, 255),
            (byte)Mathf.Clamp((int)(m.color & 255) + tone, 0, 255), 255);
    }

    void Draw()
    {
        for (int i = 0; i < pixels.Length; i++)
        {
            pixels[i] = Colour(grid.mat[i], grid.shade[i]);
            if (grid.OnFire(i)) pixels[i] = Color32.Lerp(pixels[i], new Color32(255, 140, 30, 255), Random.Range(.4f, 1f));      // glowing embers
        }
        picture.SetPixels32(pixels);
        picture.Apply(false);
    }

    void OnGUI()
    {
        if (picture == null) return;
        var (x, y, scale) = View();
        if (Event.current.type == EventType.Repaint)
        {
            Draw();
            GUI.DrawTexture(new Rect(x, y, W * scale, H * scale), picture);
        }
        GUI.Label(new Rect(x + 8, y + 6, W * scale - 16, 44),
            "A D walk  SPACE jump / swim up  S swim down  G player to mouse   |   1 rock  2 sand  3 water  4 oil  5 wood  6 lava  7 fire  LMB paint  RMB erase / cut  wheel size   |   B crate  C reset\nbrush: " + Core.Material.All[(int)brush].name + " (" + radius + ")");
    }
}
