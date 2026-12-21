Shader "Corefall/Post" {
  Properties { _MainTex ("", 2D) = "black" {} }
  CGINCLUDE
  #include "UnityCG.cginc"
  sampler2D _MainTex, _Bloom; float4 _MainTex_TexelSize;
  struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
  v2f vert(appdata_img v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord; return o; }
  float3 box(float2 uv, float r) {
    float2 t = _MainTex_TexelSize.xy * r;
    return (tex2D(_MainTex, uv + t).rgb + tex2D(_MainTex, uv - t).rgb + tex2D(_MainTex, uv + float2(t.x, -t.y)).rgb + tex2D(_MainTex, uv + float2(-t.x, t.y)).rgb) * .25;
  }
  ENDCG
  SubShader { Cull Off ZWrite Off ZTest Always
    Pass { CGPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      float4 frag(v2f i) : SV_Target { float3 c = min(box(i.uv, 1), 8); float m = max(c.r, max(c.g, c.b)); return float4(c * max(0, m - 1.15) / max(m, .001), 1); }
      ENDCG }
    Pass { CGPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      float4 frag(v2f i) : SV_Target { return float4(box(i.uv, 1), 1); }
      ENDCG }
    Pass { Blend One One
      CGPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      float4 frag(v2f i) : SV_Target { return float4(box(i.uv, .5), 1); }
      ENDCG }
    Pass { CGPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      #pragma target 3.0
      float3 aces(float3 x) { return saturate(x * (2.51 * x + .03) / (x * (2.43 * x + .59) + .14)); }
      float4 frag(v2f i) : SV_Target {
        float2 d = i.uv - .5;
        float4 src = tex2D(_MainTex, i.uv);
        float3 c = src.rgb + tex2D(_Bloom, i.uv).rgb * .13;
        // drain the colour, except from things bright enough to be light sources themselves, and from the models (alpha 0,
        // written by Pixels.shader): creatures and the runner have to stand out against the grey rock
        float grey = dot(c, float3(.299, .587, .114));
        float shining = saturate(max(c.r, max(c.g, c.b)) - .65), model = saturate(1 - src.a * 2);
        c = lerp(grey * float3(.94, .99, 1.07), c, lerp(lerp(.4, .85, shining), .92, model));
        c = aces(c * .9);
        c = lerp(c, c * c * (3 - 2 * c), .3);   // deeper shadows
        c *= 1 - dot(d, d) * .85;        // the dark closes in at the edges
        return float4(max(c, 0), 1);
      }
      ENDCG }
  }
}
