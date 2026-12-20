using System.Collections.Generic;
using UnityEngine;

// Surface-nets mesher: the voxels stay the game's truth, but are drawn as smooth, bevelled surfaces.
public partial class World
{
    const int P = 3, N = CH + 2 * P;
    static readonly bool[] occ = new bool[N * N * N];
    static readonly float[] den = new float[N * N * N];
    static readonly Mat[] local = new Mat[N * N * N];
    static readonly int[] vid = new int[N * N * N];
    static readonly int[] Stride = { 1, N * N, N };          // x, y, z

    readonly List<Vector3> verts = new List<Vector3>(), norms = new List<Vector3>();
    readonly List<Color> cols = new List<Color>();
    readonly List<Vector2> uvs = new List<Vector2>();
    readonly List<int> tris = new List<int>();
    Mesh[] solidMesh, fluidMesh;
    GameObject root;
    int cursor;

    static bool Opaque(Mat m) => m != Mat.Air && Info[(int)m].color.a >= 1;
    static bool Fluid(Mat m) => Info[(int)m].kind == Kind.Liquid && Info[(int)m].color.a < 1;

    // which pattern the terrain shader paints
    static float Surface(Mat m) => m == Mat.Metal || m == Mat.Hull ? 1 : m == Mat.Crystal ? 2 : m == Mat.Tank ? 3 : m == Mat.Ice ? 4 : m == Mat.Fungus ? 5 : m == Mat.Ore ? 6 : m == Mat.Sand ? 7 : m == Mat.Lava ? 8 : 0;

    public void BuildView(Material solid, Material fluid)
    {
        root = new GameObject("World");
        solidMesh = new Mesh[dirty.Length]; fluidMesh = new Mesh[dirty.Length];
        for (int i = 0; i < dirty.Length; i++)
        {
            solidMesh[i] = MakeChunk(solid); fluidMesh[i] = MakeChunk(fluid);
            dirty[i] = 3;
        }
        Remesh(dirty.Length);
    }

    Mesh MakeChunk(Material m)
    {
        var go = new GameObject("chunk", typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.parent = root.transform;
        var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        go.GetComponent<MeshRenderer>().sharedMaterial = m;
        return mesh;
    }

    public void Destroy()
    {
        if (!root) return;
        foreach (var m in solidMesh) Object.Destroy(m);
        foreach (var m in fluidMesh) Object.Destroy(m);
        Object.Destroy(root);
    }

    public void Remesh(int budget)
    {
        for (int n = 0; n < dirty.Length && budget > 0; n++)
        {
            cursor = (cursor + 1) % dirty.Length;
            int bits = dirty[cursor];
            if (bits == 0) continue;
            dirty[cursor] = 0; budget--;
            int X = cursor % cx * CH, Z = cursor / cx % cz * CH, Y = cursor / (cx * cz) * CH;
            if ((bits & 1) != 0) { Clear(); Net(X, Y, Z, false); Apply(solidMesh[cursor]); }
            if ((bits & 2) != 0) { Clear(); Net(X, Y, Z, true); Puffs(X, Y, Z); Apply(fluidMesh[cursor]); }
        }
    }

    void Clear() { verts.Clear(); norms.Clear(); cols.Clear(); uvs.Clear(); tris.Clear(); }

    void Apply(Mesh mesh)
    {
        mesh.Clear();
        if (verts.Count == 0) return;
        mesh.SetVertices(verts); mesh.SetNormals(norms); mesh.SetColors(cols); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
    }

    void Net(int X0, int Y0, int Z0, bool fluid)
    {
        bool any = false, all = true;
        for (int j = 0, i = 0; j < N; j++)
        {
            int y = Mathf.Clamp(Y0 - P + j, 0, H - 1);
            for (int k = 0; k < N; k++)
            {
                int z = Mathf.Clamp(Z0 - P + k, 0, D - 1);
                for (int x = 0; x < N; x++, i++)
                {
                    var m = cells[Id(Mathf.Clamp(X0 - P + x, 0, W - 1), y, z)];
                    local[i] = m;
                    bool o = fluid ? Fluid(m) || Opaque(m) : Opaque(m);
                    occ[i] = o; vid[i] = -1;
                    any |= fluid ? Fluid(m) : o; all &= o;
                }
            }
        }
        if (!any || all) return;

        // the centre weight stays above one half, so the drawn surface never disagrees with collision
        for (int i = N * N + N + 1; i < N * N * N - N * N - N - 1; i++)
            den[i] = (occ[i] ? .58f : 0) + .07f * ((occ[i - 1] ? 1 : 0) + (occ[i + 1] ? 1 : 0) + (occ[i - N] ? 1 : 0) + (occ[i + N] ? 1 : 0) + (occ[i - N * N] ? 1 : 0) + (occ[i + N * N] ? 1 : 0));

        int ex = Mathf.Min(CH, W - X0), ey = Mathf.Min(CH, H - Y0), ez = Mathf.Min(CH, D - Z0);
        var quad = new int[4];
        for (int y = 0; y < ey; y++) for (int z = 0; z < ez; z++) for (int x = 0; x < ex; x++)
        {
            int i = ((y + P) * N + z + P) * N + x + P;
            for (int a = 0; a < 3; a++)
            {
                int n = i + Stride[a];
                if (occ[i] == occ[n]) continue;
                if (fluid && !Fluid(local[occ[i] ? i : n])) continue;
                int u = Stride[(a + 1) % 3], w = Stride[(a + 2) % 3];
                quad[0] = Vertex(i - u - w, X0, Y0, Z0, fluid); quad[1] = Vertex(i - w, X0, Y0, Z0, fluid);
                quad[2] = Vertex(i, X0, Y0, Z0, fluid); quad[3] = Vertex(i - u, X0, Y0, Z0, fluid);
                if (occ[i]) { tris.Add(quad[0]); tris.Add(quad[1]); tris.Add(quad[2]); tris.Add(quad[0]); tris.Add(quad[2]); tris.Add(quad[3]); }
                else { tris.Add(quad[0]); tris.Add(quad[2]); tris.Add(quad[1]); tris.Add(quad[0]); tris.Add(quad[3]); tris.Add(quad[2]); }
            }
        }
    }

    static readonly int[] Corner = { 0, 1, N, N + 1, N * N, N * N + 1, N * N + N, N * N + N + 1 };   // bit0 x, bit1 z, bit2 y
    static readonly int[,] Edges = { { 0, 1 }, { 2, 3 }, { 4, 5 }, { 6, 7 }, { 0, 2 }, { 1, 3 }, { 4, 6 }, { 5, 7 }, { 0, 4 }, { 1, 5 }, { 2, 6 }, { 3, 7 } };

    // the vertex inside the cube whose lowest corner is voxel i
    int Vertex(int i, int X0, int Y0, int Z0, bool fluid)
    {
        if (vid[i] >= 0) return vid[i];
        Vector3 sum = Vector3.zero, grad = Vector3.zero;
        int crossings = 0, best = -1; float bd = 0;
        for (int e = 0; e < 12; e++)
        {
            int a = Edges[e, 0], b = Edges[e, 1], ia = i + Corner[a], ib = i + Corner[b];
            if (occ[ia] == occ[ib]) continue;
            float t = (den[ia] - .5f) / (den[ia] - den[ib]);
            sum += Vector3.Lerp(new Vector3(a & 1, a >> 2, a >> 1 & 1), new Vector3(b & 1, b >> 2, b >> 1 & 1), t);
            crossings++;
        }
        for (int c = 0; c < 8; c++)
        {
            int q = i + Corner[c];
            grad += new Vector3(den[q + 1] - den[q - 1], den[q + N * N] - den[q - N * N], den[q + N] - den[q - N]);
            if (occ[q] && den[q] > bd && (!fluid || Fluid(local[q]))) { bd = den[q]; best = q; }
        }
        int x = i % N, z = i / N % N, y = i / (N * N);
        var pos = new Vector3(X0 - P + x + .5f, Y0 - P + y + .5f, Z0 - P + z + .5f) + (crossings > 0 ? sum / crossings : Vector3.one * .5f);
        var m = local[best < 0 ? i : best];
        var info = Info[(int)m];
        float ao = 1;
        if (!fluid)
        {
            int filled = 0;
            for (int c = 0; c < 8; c++)
                if (occ[i + ((c & 1) != 0 ? 3 : -2) + ((c & 2) != 0 ? 3 : -2) * N + ((c & 4) != 0 ? 3 : -2) * N * N]) filled++;
            ao = 1 - Mathf.Clamp01((filled / 8f - .3f) * 1.15f);
        }
        var col = info.color.linear * ao;
        col.a = fluid ? info.color.a : info.glow;
        verts.Add(pos * S); norms.Add(-grad.normalized); cols.Add(col);
        uvs.Add(new Vector2(fluid ? m == Mat.Acid ? .9f : m == Mat.Water ? .25f : .04f : Surface(m), 0));
        return vid[i] = verts.Count - 1;
    }

    static readonly Vector3[] Oct = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
    static readonly int[] OctTris = { 2, 4, 0, 2, 0, 5, 2, 5, 1, 2, 1, 4, 3, 0, 4, 3, 5, 0, 3, 1, 5, 3, 4, 1 };

    // flames and gas are scattered shards rather than solid volumes
    void Puffs(int X0, int Y0, int Z0)
    {
        for (int y = Y0; y < Mathf.Min(Y0 + CH, H); y++)
        for (int z = Z0; z < Mathf.Min(Z0 + CH, D); z++)
        for (int x = X0; x < Mathf.Min(X0 + CH, W); x++)
        {
            var m = cells[Id(x, y, z)];
            var info = Info[(int)m];
            bool fire = info.kind == Kind.Fire;
            if (!fire && info.kind != Kind.Gas) continue;
            int h = (x * 73856093 ^ y * 19349663 ^ z * 83492791) & 0x7fffffff;
            if (!fire && h % 3 != 0) continue;
            var c = new Vector3(x + (h % 7) / 7f, y + (h / 7 % 7) / 7f, z + (h / 49 % 7) / 7f);
            float r = fire ? .35f + h % 5 * .09f : .9f;
            var col = info.color.linear; col.a = fire ? .85f : info.color.a * .5f;
            int b = verts.Count;
            for (int k = 0; k < 6; k++)
            {
                var d = Oct[k];
                verts.Add((c + new Vector3(d.x * r * .55f, d.y * r * (fire ? 1.7f : .8f), d.z * r * .55f)) * S);
                norms.Add(Vector3.up); cols.Add(col); uvs.Add(new Vector2(fire ? 3.5f : .05f, 0));
            }
            foreach (int t in OctTris) tris.Add(b + t);
        }
    }
}
