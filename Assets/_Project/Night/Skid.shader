Shader "papercup/Tyre rubber"
{
 SubShader {
 Tags { "Queue"="Transparent-20" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
 Pass {
 Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 Offset -1,-1
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct V {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float2 world:TEXCOORD1;};
 V vert(float4 vertex:POSITION,float2 uv:TEXCOORD0) {
    V o;
    o.pos=TransformObjectToHClip(vertex.xyz);
    o.uv=uv;
    o.world=vertex.xz;
    return o;
 }
 half4 frag(V i):SV_Target {
    float x=i.uv.x;
    float grain=frac(52.982*frac(dot(floor(i.world*94),float2(.06711,.005837))));
    float alpha=smoothstep(.0,.13,min(x,1-x))*(.67+.28*grain);
    alpha*=.72+.28*smoothstep(.015,.07,abs(frac(x*4)-.5));
    alpha*=1-smoothstep(18,34,_Time.y-i.uv.y);
    return half4(.001,.001,.002,alpha);
 }
 ENDHLSL
 }
}
}