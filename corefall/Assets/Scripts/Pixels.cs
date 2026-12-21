using UnityEngine;

// Draws every model (Forge builds them on Layer) at the terrain's resolution: one art pixel per world cell, snapped to the
// same grid as the rock, with a one-pixel outline. Put it on any camera that should see the models; that camera must not
// see Layer itself. Tune the look in Thing.shader (light steps) and Pixels.shader (outline).
public class Pixels : MonoBehaviour
{
    public const int Layer = 8;
    public static float Cell = World.S;                       // world size of one art pixel

    Camera host, eye; RenderTexture rt; Transform screen; Material composite;

    void Awake()
    {
        host = GetComponent<Camera>();
        host.cullingMask &= ~(1 << Layer);
        eye = new GameObject("pixel eye").AddComponent<Camera>();
        eye.enabled = false; eye.orthographic = true; eye.cullingMask = 1 << Layer;
        eye.clearFlags = CameraClearFlags.SolidColor; eye.backgroundColor = new Color(0, 0, 0, 0);
        eye.allowHDR = true; eye.allowMSAA = false; eye.renderingPath = RenderingPath.Forward;
        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(quad.GetComponent<Collider>());
        quad.name = "pixel screen";
        composite = new Material(Resources.Load<Shader>("Pixels"));
        quad.GetComponent<MeshRenderer>().sharedMaterial = composite;
        screen = quad.transform;
        Camera.onPreCull += Draw;
    }

    void OnDestroy()
    {
        Camera.onPreCull -= Draw;
        if (rt) Destroy(rt);
        if (screen) Destroy(screen.gameObject);
        if (eye) Destroy(eye.gameObject);
    }

    // just before the host draws: render the models small, on the cell grid, and lay that picture where they stand
    void Draw(Camera c)
    {
        if (c != host) return;
        float s = Cell, halfH = host.orthographicSize, halfW = halfH * host.aspect;
        var p = host.transform.position;
        int w = Mathf.CeilToInt(halfW * 2 / s) + 2, h = Mathf.CeilToInt(halfH * 2 / s) + 2;
        float x0 = Mathf.Floor((p.x - halfW) / s) * s, y0 = Mathf.Floor((p.y - halfH) / s) * s;
        if (!rt || rt.width != w || rt.height != h)
        {
            if (rt) Destroy(rt);
            rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGBHalf) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            eye.targetTexture = rt; composite.mainTexture = rt;
        }
        var centre = new Vector3(x0 + w * s * .5f, y0 + h * s * .5f, p.z);
        eye.transform.SetPositionAndRotation(centre, host.transform.rotation);
        eye.orthographicSize = h * s * .5f; eye.nearClipPlane = host.nearClipPlane; eye.farClipPlane = host.farClipPlane;
        eye.Render();
        screen.position = new Vector3(centre.x, centre.y, World.S * .5f + 1);   // just behind where models stand, in front of the rock
        screen.localScale = new Vector3(w * s, h * s, 1);
    }
}
