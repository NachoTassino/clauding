// The player's model, drawn one pixel per cell: lit from above in hard steps, like a pixel artist's ramp. Its glowing parts stay bright.
Shader "Core/Figure" {
  Properties { _Color ("Color", Color) = (1,1,1,1) _Glow ("Glow", Float) = 0 }
  SubShader { Pass {
    CGPROGRAM
    #pragma vertex vert
    #pragma fragment frag
    #include "UnityCG.cginc"
    fixed4 _Color; float _Glow, _Pain;
    struct v2f { float4 pos : SV_POSITION; float3 n : TEXCOORD0; };
    v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.n = UnityObjectToWorldNormal(v.normal); return o; }
    float Steps(float x, float n) { return floor(x * n + .35) / n; }
    float4 frag(v2f i) : SV_Target {
      float3 n = normalize(i.n), l = normalize(float3(-.52, .76, -.55));
      float3 c = _Color.rgb * (.1 * Steps(.62 + .45 * n.y, 2) + .8 * (.5 + 1.1 * Steps(saturate(dot(n, l)), 3)));
      c = max(c, float3(.1, .1, .14) + _Color.rgb * .05);
      if (_Glow > 0) c = _Color.rgb;
      return float4(lerp(saturate(c), float3(.95, .15, .15), _Pain), 1);
    }
    ENDCG
  } }
}
