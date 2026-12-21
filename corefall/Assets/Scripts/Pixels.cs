using UnityEngine;

// Draws the models and the effects at the terrain's resolution: one art pixel per world cell, snapped to the same grid as
// the rock. Two passes: models (Layer, everything Forge builds) get a one-pixel outline (Pixels.shader); effects (FxLayer:
// Vfx particles, shots and their trails) are laid on top, light added and matter covering (PixelsFx.shader).
// Put it on any camera that should see them; that camera stops seeing both layers itself.
public class Pixels : MonoBehaviour
{
    public const int Layer = 8, FxLayer = 9;
    public static float Cell = World.S;                       // world size of one art pixel

    class Pass { public Camera eye; public RenderTexture rt; public Transform screen; public Material composite; public float z; }

    Camera host; Pass[] passes;

    void Awake()
    {
        host = GetComponent<Camera>();
        host.cullingMask &= ~(1 << Layer | 1 << FxLayer);
        float plane = World.S * .5f;
        // models' picture just behind where they stand (in front of the rock); effects' picture in front of everything
        passes = new[] { Make(Layer, "Pixels", plane + 1), Make(FxLayer, "PixelsFx", plane - 1.5f) };
        Camera.onPreCull += Draw;
    }

    static Pass Make(int layer, string shader, float z)
    {
        var p = new Pass { z = z };
        p.eye = new GameObject("pixel eye " + layer).AddComponent<Camera>();
        p.eye.enabled = false; p.eye.orthographic = true; p.eye.cullingMask = 1 << layer;
        p.eye.clearFlags = CameraClearFlags.SolidColor; p.eye.backgroundColor = new Color(0, 0, 0, 0);
        p.eye.allowHDR = true; p.eye.allowMSAA = false; p.eye.renderingPath = RenderingPath.Forward;
        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(quad.GetComponent<Collider>());
        quad.name = "pixel screen " + layer;
        p.composite = new Material(Resources.Load<Shader>(shader));
        quad.GetComponent<MeshRenderer>().sharedMaterial = p.composite;
        p.screen = quad.transform;
        return p;
    }

    void OnDestroy()
    {
        Camera.onPreCull -= Draw;
        foreach (var p in passes)
        {
            if (p.rt) Destroy(p.rt);
            if (p.screen) Destroy(p.screen.gameObject);
            if (p.eye) Destroy(p.eye.gameObject);
        }
    }

    // just before the host draws: render each layer small, on the cell grid, and lay that picture over the view
    void Draw(Camera c)
    {
        if (c != host) return;
        float s = Cell, halfH = host.orthographicSize, halfW = halfH * host.aspect;
        // a turned view (the planetoid's camera rolls) is covered by its box on the world's axes: the picture stays on the cell grid
        float roll = host.transform.eulerAngles.z * Mathf.Deg2Rad, cs = Mathf.Abs(Mathf.Cos(roll)), sn = Mathf.Abs(Mathf.Sin(roll));
        (halfW, halfH) = (halfW * cs + halfH * sn, halfW * sn + halfH * cs);
        var at = host.transform.position;
        int w = Mathf.CeilToInt(halfW * 2 / s) + 2, h = Mathf.CeilToInt(halfH * 2 / s) + 2;
        float x0 = Mathf.Floor((at.x - halfW) / s) * s, y0 = Mathf.Floor((at.y - halfH) / s) * s;
        var centre = new Vector3(x0 + w * s * .5f, y0 + h * s * .5f, at.z);
        foreach (var p in passes)
        {
            if (!p.rt || p.rt.width != w || p.rt.height != h)
            {
                if (p.rt) Destroy(p.rt);
                p.rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGBHalf) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                p.eye.targetTexture = p.rt; p.composite.mainTexture = p.rt;
            }
            p.eye.transform.SetPositionAndRotation(centre, Quaternion.identity);
            p.eye.orthographicSize = h * s * .5f; p.eye.nearClipPlane = host.nearClipPlane; p.eye.farClipPlane = host.farClipPlane;
            p.eye.Render();
            p.screen.position = new Vector3(centre.x, centre.y, p.z);
            p.screen.localScale = new Vector3(w * s, h * s, 1);
        }
    }
}
