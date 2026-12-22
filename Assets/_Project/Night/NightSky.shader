Shader "papercup/Night Sky"
{
SubShader {
 Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
 Cull Off ZWrite Off
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct V {float4 pos:SV_POSITION; float3 ray:TEXCOORD0;};
 V vert(float4 vertex:POSITION) {
    V o;
    o.pos=TransformObjectToHClip(vertex.xyz);
    o.ray=vertex.xyz;
    return o;
 }
 float hash(float2 p) {
    float3 q=frac(p.xyx*.1031);
    q+=dot(q,q.yzx+33.33);
    return frac((q.x+q.y)*q.z);
 }
 float noise(float2 p) {
    float2 i=floor(p),u=frac(p);
    u=u*u*(3-2*u);
    return lerp(lerp(hash(i),hash(i+float2(1,0)),u.x),
        lerp(hash(i+float2(0,1)),hash(i+1),u.x),u.y);
 }
 half4 frag(V i):SV_Target {
    float3 d=normalize(i.ray);
    float h=max(0,d.y);
    float3 sky=lerp(float3(.003,.005,.021),float3(.047,.062,.157),exp(-h*7));
    float2 p=d.xz/max(h,.025)*1.45;
    float n=noise(p)*.54+noise(p*2.2)*.28+noise(p*5)*.12+noise(p*12)*.06;
    sky+=float3(.023,.017,.041)*smoothstep(.42,.78,n)*smoothstep(.01,.14,h);
    float r=distance(d,normalize(float3(-.113,.267,1)));
    sky+=float3(.43,.58,.96)*(.10*exp(-r*14)+.46*exp(-r*73)+2.5*(1-smoothstep(.023,.0245,r)));
    return half4(sky,1);
 }
 ENDHLSL
 }
}
}
