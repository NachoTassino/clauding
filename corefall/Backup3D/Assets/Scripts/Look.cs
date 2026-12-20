using UnityEngine;

// Camera effects (fog, bloom, filmic tone) and the coloured studio the chrome reflects.
public class Look : MonoBehaviour
{
    public Color fog; public float fogNear = 14, fogFar = 48;
    Material post;

    void Awake() => post = new Material(Resources.Load<Shader>("Post"));

    void OnRenderImage(RenderTexture src, RenderTexture dst)
    {
        var chain = new RenderTexture[5];
        int w = src.width, h = src.height;
        RenderTexture prev = src;
        for (int i = 0; i < chain.Length; i++)
        {
            w = Mathf.Max(2, w / 2); h = Mathf.Max(2, h / 2);
            chain[i] = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.DefaultHDR);
            Graphics.Blit(prev, chain[i], post, i == 0 ? 0 : 1);
            prev = chain[i];
        }
        for (int i = chain.Length - 1; i > 0; i--) Graphics.Blit(chain[i], chain[i - 1], post, 2);
        post.SetTexture("_Bloom", chain[0]);
        post.SetColor("_FogCol", fog); post.SetFloat("_FogNear", fogNear); post.SetFloat("_FogFar", fogFar);
        Graphics.Blit(src, dst, post, 3);
        foreach (var t in chain) RenderTexture.ReleaseTemporary(t);
    }

    // a dark room with pink, violet, acid and white light strips
    public static Cubemap Studio()
    {
        const int n = 64;
        var cube = new Cubemap(n, TextureFormat.RGBAHalf, true);
        var px = new Color[n * n];
        for (int f = 0; f < 6; f++)
        {
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float u = (x + .5f) / n * 2 - 1, v = (y + .5f) / n * 2 - 1;
                var d = (f == 0 ? new Vector3(1, -v, -u) : f == 1 ? new Vector3(-1, -v, u) : f == 2 ? new Vector3(u, 1, v) : f == 3 ? new Vector3(u, -1, -v) : f == 4 ? new Vector3(u, -v, 1) : new Vector3(-u, -v, -1)).normalized;
                var c = new Color(.012f, .01f, .022f);
                float Lamp(Vector3 to, float tight) => Mathf.Pow(Mathf.Max(0, Vector3.Dot(d, to.normalized)), tight);
                c += new Color(1.6f, .02f, .45f) * Lamp(new Vector3(-1, .15f, .2f), 10);
                c += new Color(.18f, .01f, 1.5f) * Lamp(new Vector3(.1f, -.25f, -1), 6);
                c += new Color(.8f, 1.5f, .02f) * Lamp(new Vector3(1, .1f, .25f), 24);
                c += new Color(1.6f, 1.55f, 1.45f) * Lamp(new Vector3(.2f, 1, -.3f), 16);
                c += new Color(1.2f, .25f, .0f) * Lamp(new Vector3(.3f, -.1f, 1), 18);
                px[y * n + x] = c;
            }
            cube.SetPixels(px, (CubemapFace)f);
        }
        cube.Apply(true);
        return cube;
    }
}
