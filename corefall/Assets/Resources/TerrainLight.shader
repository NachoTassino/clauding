// Light reaching every cell on screen: each lamp casts three rays at it, so shadow edges are soft and widen with distance.
Shader "Corefall/TerrainLight" {
  SubShader { Cull Off ZWrite Off ZTest Always
    Pass {
      CGPROGRAM
      #pragma vertex vert_img
      #pragma fragment frag
      #pragma target 3.5
      #include "Terrain.cginc"

      // what is left of a ray from p to the lamp. Leaving the rock you start in costs little, so surfaces fade inward;
      // hitting rock again after that costs a lot, so it casts a shadow.
      float Reach(float2 p, float2 to, float jitter) {
        float len = length(to - p), tau = 0, out_ = 0;
        float steps = clamp(len / 2.5, 6, 30), stride = len / steps;
        [loop] for (float i = 0; i < steps; i++) {
          float2 q = lerp(p, to, (i + jitter) / steps);
          float occ = smoothstep(.25, .75, Shape(q).r);
          if (occ < .5) out_ = 1;
          tau += occ * stride * (out_ > .5 ? .3 : .055);
          if (tau > 5) break;
        }
        return exp(-tau);
      }

      float4 frag(v2f_img i) : SV_Target {
        float2 p = _View.xy + i.uv * _View.zw, start = p + Warp(p);
        float jitter = Hash(floor(p));
        float3 sum = 0;
        [loop] for (int n = 0; n < _Lamps; n++) {
          float2 v = _Lamp[n].xy - start;
          float d = length(v), a = saturate(1 - d / _Lamp[n].z);
          if (a <= 0) continue;
          float2 side = float2(-v.y, v.x) / (d + .001) * 7;
          float seen = (Reach(start, _Lamp[n].xy, jitter) + Reach(start, _Lamp[n].xy + side, frac(jitter + .33)) + Reach(start, _Lamp[n].xy - side, frac(jitter + .66))) / 3;
          sum += _LampCol[n].rgb * a * a * 2.1 * seen;
        }
        // open sky: the planet's light slants down into the surface and its shafts
        if (_Surface > 0 && Rise(p) > -170) {
          float2 u = Upward(p), t = float2(u.y, -u.x);                // up and along the ground, wherever that is
          float2 dir = normalize(u * .83 + t * .55);
          float seen = (Reach(start, start + dir * 70, jitter) + Reach(start, start + normalize(u * .92 + t * .4) * 70, frac(jitter + .5))) / 2;
          sum += float3(.24, .26, .34) * seen * smoothstep(-170, -20, Rise(p));
        }
        return float4(sum, 1);
      }
      ENDCG
    }
  }
}
