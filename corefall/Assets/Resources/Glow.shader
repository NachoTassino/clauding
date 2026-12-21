Shader "Corefall/Glow" {
  Properties { _Color ("Color", Color) = (1,1,1,1) _Glow ("Glow", Float) = 2 }
  SubShader { Tags { "Queue"="Transparent" "RenderType"="Transparent" }
    Pass {
      Blend One One ZWrite Off Cull Off
      CGPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      #include "UnityCG.cginc"
      fixed4 _Color; float _Glow;
      struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; };
      v2f vert(appdata_base v, float4 color : COLOR) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.color = color; return o; }
      float4 frag(v2f i) : SV_Target { return float4(_Color.rgb * _Glow * i.color.a, 0); }     // pure light: alpha 0 in the effects picture
      ENDCG
    }
  }
}
