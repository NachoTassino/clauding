// The effects' low-resolution picture laid over the world and the models: premultiplied, so light adds and matter covers.
Shader "Corefall/PixelsFx" {
  Properties { _MainTex ("Effects", 2D) = "black" {} }
  SubShader { Tags { "Queue"="Transparent" "RenderType"="Transparent" }
    Pass {
      Blend One OneMinusSrcAlpha ZWrite Off Cull Off
      CGPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      #include "UnityCG.cginc"
      sampler2D _MainTex;
      struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
      v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; return o; }
      float4 frag(v2f i) : SV_Target { return tex2D(_MainTex, i.uv); }
      ENDCG
    }
  }
}
