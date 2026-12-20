// A round bead of liquid for the falling and splashing particles.
Shader "Corefall/Drop" {
  SubShader { Tags { "Queue"="Transparent" "RenderType"="Transparent" }
    Pass {
      Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
      CGPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      #include "UnityCG.cginc"
      struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
      v2f vert(float4 vertex : POSITION, float4 color : COLOR, float2 uv : TEXCOORD0) {
        v2f o; o.pos = UnityObjectToClipPos(vertex); o.color = color; o.uv = uv; return o;
      }
      float4 frag(v2f i) : SV_Target {
        float2 d = i.uv * 2 - 1;
        float a = saturate((1 - length(d)) * 2.2);
        float shine = saturate(1 - length(d - float2(-.25, .3)) * 2.6);
        float3 c = GammaToLinearSpace(i.color.rgb);
        return float4(c * (1.6 + shine * 3) + shine * .02, a * i.color.a);
      }
      ENDCG
    }
  }
}
