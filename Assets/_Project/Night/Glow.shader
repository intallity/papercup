Shader "papercup/Glow"
{
 Properties { [HDR] _EmissionColor ("Light", Color) = (1,1,1,1) }
 SubShader {
 Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
 Pass {
 Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float4 _EmissionColor;
 CBUFFER_END
 struct V {float4 pos:SV_POSITION; float fog:TEXCOORD0;};
 V vert(float4 vertex:POSITION) {
    V o;
    o.pos=TransformObjectToHClip(vertex.xyz);
    o.fog=ComputeFogFactor(o.pos.z);
    return o;
 }
 half4 frag(V i):SV_Target {return half4(MixFog(_EmissionColor.rgb,i.fog),1);}
 ENDHLSL
 }
}
}