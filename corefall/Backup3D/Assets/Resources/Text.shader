Shader "Corefall/Text" {
  Properties { _MainTex ("Font", 2D) = "white" {} _Glow ("Glow", Float) = 1 _Full ("Full colour", Float) = 0 }
  SubShader { Tags { "Queue"="Transparent" "RenderType"="Transparent" }
    Pass {
      Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Back
      Offset -1, -1
      CGPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      #include "UnityCG.cginc"
      sampler2D _MainTex; float _Glow, _Full;
      struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
      v2f vert(appdata_full v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.color = v.color; o.uv = v.texcoord.xy; return o; }
      float4 frag(v2f i) : SV_Target {
        float4 t = tex2D(_MainTex, i.uv);      // a font carries only alpha; an icon carries colour too
        return float4(GammaToLinearSpace(i.color.rgb) * lerp(1, t.rgb, _Full) * _Glow, i.color.a * t.a);
      }
      ENDCG
    }
  }
}
