// Effect particles, drawn small by Pixels.cs into a premultiplied picture: light adds (alpha 0), matter is solid where a
// 4x4 Bayer pattern says so, so fading smoke and debris dither away in hard pixels instead of going see-through.
Shader "Corefall/Vfx" {
  SubShader { Tags { "Queue"="Transparent" "RenderType"="Transparent" }
    Pass {
      Blend One OneMinusSrcAlpha ZWrite Off ZTest Always Cull Off
      CGPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      #include "UnityCG.cginc"
      struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 kind : TEXCOORD0; float2 corner : TEXCOORD1; };
      v2f vert(appdata_full v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.color = v.color; o.kind = v.texcoord.xy; o.corner = v.texcoord1.xy; return o; }
      static const float bayer[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
      float Bayer(float2 p) {
        int2 q = int2(fmod(p, 4));
        return (bayer[q.y * 4 + q.x] + .5) / 16;
      }
      float4 frag(v2f i) : SV_Target {
        if (i.kind.y > .5) clip(1.05 - length(i.corner));                       // blobs are discs, streaks stay lines
        if (i.kind.x < .5) return float4(i.color.rgb * i.color.a, 0);
        clip(i.color.a - Bayer(floor(i.pos.xy)));
        return float4(i.color.rgb, 1);
      }
      ENDCG
    }
  }
}
