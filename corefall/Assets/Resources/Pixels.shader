// The models' low-resolution picture laid over the world: hard pixels, and a one-pixel dark outline around every shape.
Shader "Corefall/Pixels" {
  Properties { _MainTex ("Models", 2D) = "black" {} _Outline ("Outline", Color) = (.012, .01, .018, 1) }
  SubShader { Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
    Pass {
      ZWrite On Cull Off
      CGPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      #include "UnityCG.cginc"
      sampler2D _MainTex; float4 _MainTex_TexelSize; fixed4 _Outline;
      struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
      v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; return o; }
      float4 frag(v2f i) : SV_Target {
        float4 c = tex2D(_MainTex, i.uv);
        if (c.a > .5) return float4(c.rgb, 0);     // alpha 0 tells Post.shader this pixel is a model: it keeps its colour
        float2 t = _MainTex_TexelSize.xy;
        float near = max(max(tex2D(_MainTex, i.uv + float2(t.x, 0)).a, tex2D(_MainTex, i.uv - float2(t.x, 0)).a),
                         max(tex2D(_MainTex, i.uv + float2(0, t.y)).a, tex2D(_MainTex, i.uv - float2(0, t.y)).a));
        clip(near - .5);
        return _Outline;
      }
      ENDCG
    }
  }
}
