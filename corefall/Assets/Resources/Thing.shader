// Models, drawn small by Pixels.cs: lit by the same lamps and rock shadows as the terrain (its light map), in hard steps
// like a pixel artist's ramp. Glow parts stay bright; _Flash is the hit flash. _StudioLight 1 lights them evenly instead
// (the --lineup photos, which stand far from any level light).
Shader "Corefall/Thing" {
  Properties { _Color ("Color", Color) = (1,1,1,1) _Glow ("Glow", Float) = 0 _Metal ("Metal", Float) = 0 _Smooth ("Smooth", Float) = 0.5 }
  SubShader { Tags { "RenderType"="Opaque" }
    Pass {
      CGPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      #pragma target 3.0
      #include "UnityCG.cginc"
      fixed4 _Color; float _Glow, _Metal, _Smooth, _Flash;
      sampler2D _LightTex; float4 _View, _Ambient, _Lamp[16], _LampCol[16]; int _Lamps; float _CellSize, _StudioLight;
      struct v2f { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 w : TEXCOORD1; };
      v2f vert(appdata_base v) {
        v2f o; o.pos = UnityObjectToClipPos(v.vertex);
        o.n = UnityObjectToWorldNormal(v.normal); o.w = mul(unity_ObjectToWorld, v.vertex).xyz;
        return o;
      }
      // which way most of the light comes from (the terrain's own sum)
      float2 LightFrom(float2 p) {
        float2 sum = float2(0, .02);
        [loop] for (int n = 0; n < _Lamps; n++) {
          float2 v = _Lamp[n].xy - p; float d = length(v), a = saturate(1 - d / _Lamp[n].z);
          sum += v / (d + 4) * a * a * dot(_LampCol[n].rgb, .33);
        }
        return sum / (length(sum) + .02);
      }
      float Steps(float x, float n) { return floor(x * n + .35) / n; }
      float4 frag(v2f i) : SV_Target {
        float3 n = normalize(i.n);
        float2 p = i.w.xy / _CellSize;
        float3 light, sky; float2 from;
        if (_StudioLight > .5) { light = float3(.95, .95, 1); from = float2(-.55, .8); sky = float3(.1, .1, .12); }
        else {
          light = tex2Dlod(_LightTex, float4((p - _View.xy) / _View.zw, 0, 0)).rgb;
          from = LightFrom(p); sky = _Ambient.rgb;
        }
        // the camera looks along +z, so towards the viewer is -z
        float3 l = normalize(float3(from * .95, -.55)), toEye = float3(0, 0, -1);
        float diffuse = Steps(saturate(dot(n, l)), 3);
        // a hard highlight on metal only: on small matte parts it is just a lone white speck
        float spec = step(.6, pow(saturate(dot(n, normalize(l + toEye))), lerp(6, 40, _Smooth))) * saturate(_Metal * 2 - 1);
        float3 body = _Color.rgb * (1 - .35 * _Metal);
        // the shadow step stays at half the base colour, as a pixel artist's ramp does: a darker one turns every hue to grey
        float3 c = body * (sky * Steps(.62 + .45 * n.y, 2) + light * (.5 + 1.1 * diffuse)) + light * spec;
        c = max(c, float3(.045, .045, .06) + _Color.rgb * .05);     // only the outline is black, so dark parts keep their shape
        c += _Color.rgb * _Glow + float3(1, .55, .7) * _Flash * 1.6;
        return float4(c, 1);
      }
      ENDCG
    }
  }
}
