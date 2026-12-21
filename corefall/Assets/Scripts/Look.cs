using UnityEngine;

// Camera effects (bloom, filmic tone).
public class Look : MonoBehaviour
{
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
        Graphics.Blit(src, dst, post, 3);
        foreach (var t in chain) RenderTexture.ReleaseTemporary(t);
    }
}
