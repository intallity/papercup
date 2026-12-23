Shader "papercup/RetroTail"
{
 Properties { _EmissionMap("Lamp mask",2D)="black" {} [HDR] _EmissionColor("Lamp light",Color)=(1,.1,.03,1) }
 SubShader {
 Tags { "Queue"="AlphaTest+15" "RenderType"="TransparentCutout" "RenderPipeline"="UniversalPipeline" }
 Pass {
 ZWrite Off Cull Off Offset -1,-1
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 TEXTURE2D(_EmissionMap); SAMPLER(sampler_EmissionMap);
 CBUFFER_START(UnityPerMaterial)
 float4 _EmissionColor;
 CBUFFER_END
 struct A {float4 position:POSITION; float2 uv:TEXCOORD0;};
 struct V {float4 position:SV_POSITION;float2 uv:TEXCOORD0;};
 V vert(A i){V o;o.position=TransformObjectToHClip(i.position.xyz);o.uv=i.uv;return o;}
 half4 frag(V i):SV_Target {half mask=SAMPLE_TEXTURE2D(_EmissionMap,sampler_EmissionMap,i.uv).r;clip(mask-.5);return half4(_EmissionColor.rgb,1);}
 ENDHLSL
 }
 }
}