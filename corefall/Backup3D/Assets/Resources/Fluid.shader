Shader "Corefall/Fluid" {
  SubShader { Tags { "RenderType"="Transparent" "Queue"="Transparent" }
    CGPROGRAM
    #pragma surface surf Standard alpha:fade vertex:vert
    #pragma target 3.0
    struct Input { float4 color : COLOR; float glow; float3 worldPos; };
    void vert(inout appdata_full v, out Input o) { UNITY_INITIALIZE_OUTPUT(Input, o); o.glow = v.texcoord.x; }
    void surf(Input IN, inout SurfaceOutputStandard o) {
      float3 p = IN.worldPos;
      float ripple = sin(p.x * 5 + _Time.y * 2) * sin(p.z * 4.3 - _Time.y * 1.6);
      o.Albedo = IN.color.rgb;
      o.Metallic = .1; o.Smoothness = IN.glow > 2 ? 0 : .93;
      o.Emission = IN.color.rgb * IN.glow * (1 + ripple * .35);
      o.Alpha = IN.color.a;
    }
    ENDCG
  }
}
