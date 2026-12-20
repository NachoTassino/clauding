Shader "Corefall/Thing" {
  Properties { _Color ("Color", Color) = (1,1,1,1) _Glow ("Glow", Float) = 0 _Metal ("Metal", Float) = 0 _Smooth ("Smooth", Float) = 0.5 }
  SubShader { Tags { "RenderType"="Opaque" }
    CGPROGRAM
    #pragma surface surf Standard vertex:vert addshadow fullforwardshadows
    #pragma target 3.0
    struct Input { float3 worldNormal; float3 viewDir; float3 rest; };
    fixed4 _Color; float _Glow, _Metal, _Smooth, _Flash;
    void vert(inout appdata_full v, out Input o) { UNITY_INITIALIZE_OUTPUT(Input, o); o.rest = v.texcoord.xyz; }
    float hash(float3 p) { return frac(sin(dot(p, float3(12.9, 78.2, 37.7))) * 43758.5); }
    void surf(Input IN, inout SurfaceOutputStandard o) {
      float3 n = normalize(IN.worldNormal);
      // coloured studio rim light: pink from one side, acid from the other, violet below
      float rim = pow(1 - saturate(dot(normalize(IN.viewDir), n)), 3);
      float3 tint = float3(.85, .0, .22) * saturate(dot(n, float3(-.9, .25, -.35))) + float3(.5, .95, .0) * saturate(dot(n, float3(.95, .1, .3))) * .6
                  + float3(.09, .0, 1) * saturate(dot(n, float3(.1, -.8, -.6)));
      // panel plates, seams, scuffs and grain, fixed to the resting shape so they ride along with the bones
      float3 cell = IN.rest * float3(11, 8, 11) + .37;
      float3 edge = min(frac(cell), 1 - frac(cell)) / max(fwidth(cell), 1e-4);
      float seam = 0;
      seam = max(seam, saturate(1.2 - edge.y) * step(.45, hash(floor(cell * float3(.5, 1, .5) + .5))));
      seam = max(seam, saturate(1.2 - edge.x) * step(.72, hash(floor(cell * float3(1, .5, .5) + .5) + 9)));
      float plate = hash(floor(cell)), grain = hash(floor(IN.rest * 240)), scuff = step(.93, hash(floor(IN.rest * float3(70, 340, 70))));
      float solid = _Glow > 0 ? 0 : 1;
      o.Albedo = _Color.rgb * (1 + solid * ((plate - .5) * .16 + (grain - .5) * .1 - seam * .7) ) + solid * scuff * .025;
      o.Metallic = _Metal; o.Smoothness = saturate(_Smooth + solid * ((plate - .5) * .22 - seam * .4 + scuff * .15));
      o.Emission = _Color.rgb * _Glow + tint * rim * 1.1 * solid + float3(1, .55, .7) * _Flash * 1.6;
    }
    ENDCG
  }
}
