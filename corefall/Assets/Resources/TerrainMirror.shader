// Flat reflections: liquid and metal surfaces show what stands above them, models included.
// Drawn after everything solid, from a copy of the picture so far; the models stay in front.
Shader "Corefall/TerrainMirror" {
  SubShader { Tags { "Queue"="Transparent-10" "RenderType"="Transparent" }
    GrabPass { "_MirrorGrab" }
    Pass {
      Blend SrcAlpha OneMinusSrcAlpha ZWrite Off
      CGPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      #pragma target 3.5
      #include "Terrain.cginc"
      sampler2D _MirrorGrab;

      struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
      v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; return o; }

      float3 Seen(float2 p) {
        float4 g = ComputeGrabScreenPos(UnityWorldToClipPos(float3(p * _CellSize, _Depth)));
        return tex2Dlod(_MirrorGrab, float4(g.xy / g.w, 0, 0)).rgb;
      }

      float4 frag(v2f i) : SV_Target {
        float2 p = _View.xy + i.uv * _View.zw;
        float2 f = Face(p, FRONT), fw = f + Warp(f), lw = p + LiquidWarp(p) * .8;
        float below, reach, strength, ripple = 0, blur = 0;
        float3 tint = 1;
        if (Shape(fw).r > .5) {                                   // built surfaces and ice; rock is too rough to mirror
          int m = (int)(Cell(fw).r + .5);
          if (m < 3 || m > 5) discard;
          below = Below(fw); reach = 26;                        // as tall as a runner
          strength = m == 3 ? .68 : m == 5 ? .65 : .45;
          ripple = (Noise(f / 40).g - .4) * 2.2;
          blur = .6 + below * .25;
          tint = lerp(1, _MatCol[m].rgb + .25, .5);
        } else if (Shape(lw).g > .5) {
          int m = (int)(Cell(lw).g + .5);
          if (m == 14) discard;                                   // lava makes its own light
          below = Below(lw); reach = 30;
          strength = m == 12 ? .7 : .55;
          ripple = sin(below * 1.5 - _Now * 4 + p.x * .07) * (.5 + below * .09) + (Noise(float2(p.x / 60, below / 14 - _Now * .25)).r - .5) * below * .7;
          blur = below * .08;
          tint = lerp(1, _MatCol[m].rgb * 1.3 + .2, .55);
        } else discard;
        if (below >= reach) discard;

        float2 m2 = float2(p.x + ripple, p.y + below * 2);
        float3 c = (Seen(m2) + Seen(m2 + float2(blur, 0)) + Seen(m2 - float2(blur, 0))) / 3;
        float fade = 1 - below / reach;
        fade *= saturate((_View.y + _View.w - 2 - m2.y) / 12);       // nothing to show past the top of the screen
        return float4(c * tint, strength * fade);
      }
      ENDCG
    }
    // whatever stands in liquid is seen through it: this draws only where something is nearer than the terrain
    Pass {
      Blend SrcAlpha OneMinusSrcAlpha ZWrite Off ZTest Greater
      CGPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      #pragma target 3.5
      #include "Terrain.cginc"

      struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
      v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; return o; }

      float4 frag(v2f i) : SV_Target {
        float2 p = _View.xy + i.uv * _View.zw, lw = p + LiquidWarp(p) * .8;
        float liquid = smoothstep(.42, .56, Shape(lw).g);
        if (liquid <= 0) discard;
        int m = (int)(Cell(lw).g + .5);
        float below = Below(lw);
        float3 light = tex2Dlod(_LightTex, float4((p - _View.xy) / _View.zw, 0, 0)).rgb;
        float ripple = Noise(float2(p.x / 34 + _Now * .09, p.y / 22)).g;
        float3 c = _MatCol[m].rgb * (.4 + ripple * .7) * (.45 + light * .5) + (below < 1.3 ? .16 : 0);
        float alpha = saturate(_MatCol[m].a * (.55 + saturate(below / 14) * .45));
        return float4(GammaToLinearSpace(saturate(c)), alpha * liquid);
      }
      ENDCG
    }
  }
}
