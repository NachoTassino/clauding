// The model's small picture laid over the room: hard pixels, and a dark outline one cell wide around it.
Shader "Core/Outline" {
  Properties { _MainTex ("Model", 2D) = "black" {} _Veil ("Liquid over each row", 2D) = "black" {} }
  SubShader { Tags { "Queue"="Transparent" } Pass {
    ZTest Always ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
    CGPROGRAM
    #pragma vertex vert
    #pragma fragment frag
    #include "UnityCG.cginc"
    sampler2D _MainTex, _Veil; float4 _MainTex_TexelSize;
    struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
    v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; return o; }
    float4 frag(v2f i) : SV_Target {
      float4 c = tex2D(_MainTex, i.uv);
      float4 veil = tex2D(_Veil, float2(.5, i.uv.y));
      if (c.a > .5) return float4(lerp(c.rgb, veil.rgb, veil.a), 1);
      float2 t = _MainTex_TexelSize.xy;
      float near = max(max(tex2D(_MainTex, i.uv + float2(t.x, 0)).a, tex2D(_MainTex, i.uv - float2(t.x, 0)).a),
                       max(tex2D(_MainTex, i.uv + float2(0, t.y)).a, tex2D(_MainTex, i.uv - float2(0, t.y)).a));
      clip(near - .5);
      return float4(lerp(float3(.03, .025, .045), veil.rgb, veil.a), 1);
    }
    ENDCG
  } }
}
