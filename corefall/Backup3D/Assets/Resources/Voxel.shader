Shader "Corefall/Voxel" {
  SubShader { Tags { "RenderType"="Opaque" }
    CGPROGRAM
    #pragma surface surf Standard vertex:vert addshadow fullforwardshadows
    #pragma target 3.5
    float4 _Accent, _Tint;
    struct Input { float4 color : COLOR; float3 wp; float3 wn; float cls; };

    void vert(inout appdata_full v, out Input o) {
      UNITY_INITIALIZE_OUTPUT(Input, o);
      float3 t = normalize(cross(v.normal, abs(v.normal.y) < .9 ? float3(0,1,0) : float3(1,0,0)));
      v.tangent = float4(t, 1);
      o.wp = mul(unity_ObjectToWorld, v.vertex).xyz; o.wn = v.normal; o.cls = v.texcoord.x;
    }
    float hash(float3 p) { p = frac(p * .3183099 + .1); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
    float noise(float3 x) {
      float3 i = floor(x), f = frac(x); f = f * f * (3 - 2 * f);
      return lerp(lerp(lerp(hash(i), hash(i + float3(1,0,0)), f.x), lerp(hash(i + float3(0,1,0)), hash(i + float3(1,1,0)), f.x), f.y),
                  lerp(lerp(hash(i + float3(0,0,1)), hash(i + float3(1,0,1)), f.x), lerp(hash(i + float3(0,1,1)), hash(i + float3(1,1,1)), f.x), f.y), f.z);
    }
    float rough(float3 p) { return noise(p * 2.3) * .6 + noise(p * 7) * .28 + noise(p * 21) * .12; }

    void surf(Input IN, inout SurfaceOutputStandard o) {
      float3 p = IN.wp, n = normalize(IN.wn), an = abs(n);
      float2 uv = an.x > an.y && an.x > an.z ? p.zy : an.y > an.z ? p.xz : p.xy;
      float layer = dot(p, an.x > an.y && an.x > an.z ? float3(1,0,0) : an.y > an.z ? float3(0,1,0) : float3(0,0,1));
      int cls = (int)(IN.cls + .5);
      float3 col = IN.color.rgb, glow = 0, bump = float3(0,0,1);
      float metal = .12, smooth = .34;

      if (cls == 1 || cls == 3) {                  // hull plating and fuel tanks: seams, rivets, paint
        float size = cls == 3 ? .5 : 1;
        float2 g = frac(uv / size), edge = min(g, 1 - g) * size;
        float seam = step(min(edge.x, edge.y), .014);
        float id = hash(floor(float3(uv / size, layer * .5)));
        metal = .75; smooth = .62;
        if (cls == 1) {
          if (id > .91) { col = _Accent.rgb * .8; metal = .2; }
          else if (id > .86) col = step(.5, frac((uv.x + uv.y) * 3)) * float3(.75,.72,.65) + .006;
          else col *= .8 + .3 * hash(floor(float3(uv * 2, layer)));
          float rivet = step(length(edge - .075), .022);
          col = lerp(col, col * 1.9 + .05, rivet);
          if (id < .14 && g.y > .2 && g.y < .34 && g.x > .16 && g.x < .7) col = step(.45, hash(floor(float3(uv.x * 34, 1, 1)))) * .7;   // barcode
          if (id > .14 && id < .2) glow = _Accent.rgb * 3 * step(abs(g.y - .5), .018) * step(abs(g.x - .5), .34);                    // light slit
        } else {
          col = step(.5, frac((uv.x - uv.y) * 2.2)) > .5 && g.y < .35 ? float3(.004,.004,.006) : col;
          metal = .35;
        }
        float2 tilt = (g - .5) * 2;
        bump = float3((abs(tilt.x) > .93 ? sign(tilt.x) : 0) * .55, (abs(tilt.y) > .93 ? sign(tilt.y) : 0) * .55, 1);
        col *= 1 - seam * .85;
        col *= .9 + .2 * noise(p * 9);
      } else {
        float3 t = normalize(cross(n, abs(n.y) < .9 ? float3(0,1,0) : float3(1,0,0))), b = cross(n, t);
        float e = .04, h = rough(p);
        float k = cls == 4 ? 1.2 : cls == 7 ? .8 : cls == 2 ? 0 : 2.6;
        bump = normalize(float3((h - rough(p + t * e)) * k, (h - rough(p + b * e)) * k, 1));
        col *= .55 + .9 * noise(p * .9) * (.6 + .8 * h);
        if (cls == 0) {                            // survey lines across bare rock
          col *= _Tint.rgb;
          float c = frac(p.y * .55 + noise(p * .35) * 1.7);
          float ln = 1 - smoothstep(.006, .016, abs(c - .5));
          col = lerp(col, _Accent.rgb * .5, ln * .9);
          glow = _Accent.rgb * ln * .35;
          float speck = step(.93, noise(p * 14));
          col += speck * .015; smooth = .25 + speck * .2;
        }
        if (cls == 2) { smooth = .9; metal = .1; col = IN.color.rgb * (.5 + .5 * noise(p * 6)); }
        if (cls == 4) { smooth = .86; metal = .25; col = IN.color.rgb * (.75 + .35 * noise(p * 1.7)); col += step(abs(noise(p * 2.6) - .5), .012) * .25; }
        if (cls == 5) { smooth = .55; col = IN.color.rgb * (.35 + 1.3 * noise(p * 5)); }
        if (cls == 6) { metal = 1; smooth = .75; col = IN.color.rgb; }
        if (cls == 8) { float hot = noise(p * 1.8 + float3(0, _Time.y * .25, 0)); col = IN.color.rgb * smoothstep(.25, .75, hot); smooth = .3; }
      }
      o.Albedo = col; o.Normal = normalize(bump);
      o.Metallic = metal; o.Smoothness = smooth;
      o.Emission = glow + col * IN.color.a;
    }
    ENDCG
  }
}
