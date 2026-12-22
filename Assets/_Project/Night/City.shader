Shader "papercup/City"
{
SubShader {
 Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct V {float4 pos:SV_POSITION; float3 w:TEXCOORD0; float3 n:TEXCOORD1;};
 V vert(float4 vertex:POSITION,float3 normal:NORMAL) {
    V o;
    o.w=TransformObjectToWorld(vertex.xyz);
    o.pos=TransformWorldToHClip(o.w);
    o.n=TransformObjectToWorldNormal(normal);
    return o;
 }
 float hash(float2 p) {
    float3 q=frac(p.xyx*.1031);
    q+=dot(q,q.yzx+33.33);
    return frac((q.x+q.y)*q.z);
 }
 half4 frag(V i):SV_Target {
    float side=abs(i.n.x);
    float seed=hash(floor(lerp(i.w.z,i.w.x,side)+.01).xx);
    float2 p=float2(lerp(i.w.x,i.w.z,side)/(1.65+seed),i.w.y/3.5);
    float2 cell=floor(p);
    float2 edge=abs(frac(p)-.5);
    float2 aa=clamp(fwidth(p),.001,.65)*.5;
    float2 pane=1-smoothstep(float2(.31,.185)-aa,float2(.31,.185)+aa,edge);
    float light=hash(cell+seed*100);
    float story=hash(float2(cell.y,seed));
    float3 col=float3(.003,.006,.017)*(1+.7*side+seed);
    float3 tint=lerp(float3(.34,.61,1),float3(1,.55,.24),smoothstep(.43,.82,seed+story*.2));
    col+=tint*pane.x*pane.y*step(.81,light+.19*story)*(.11+story*story*.98)*(1-abs(i.n.y));
    float signBand=1-smoothstep(.04,.16,abs(frac(p.y)-.91));
    float architecture=step(.73,seed)*step(.89,story);
    col+=lerp(float3(.024,.46,.74),float3(1,.15,.035),step(.88,seed))*signBand*architecture;
    col*=lerp(.54,1.,smoothstep(0,16,i.w.y));
    return half4(lerp(col,float3(.044,.054,.127),smoothstep(80,560,distance(i.w,_WorldSpaceCameraPos))*.88),1);
 }
 ENDHLSL
 }
}
}
