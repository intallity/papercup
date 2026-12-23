Shader "papercup/Retro Particle"
{
 Properties { _MainTex("Particle",2D)="white"{} }
 SubShader
 {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
  Pass
  {
   Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
   struct Attributes {float4 position:POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
   struct Varyings {float4 position:SV_POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;float fog:TEXCOORD1;};
   Varyings vert(Attributes i)
   {
    Varyings o;
    o.position=TransformObjectToHClip(i.position.xyz);
    o.uv=i.uv; o.color=i.color; o.fog=ComputeFogFactor(o.position.z);
    return o;
   }
   half4 frag(Varyings i):SV_Target
   {
    half4 col=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv)*i.color;
    return half4(MixFog(col.rgb,i.fog),col.a);
   }
   ENDHLSL
  }
 }
}

