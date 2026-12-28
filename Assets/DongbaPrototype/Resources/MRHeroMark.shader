Shader "Dongba/MRHeroMark" {
Properties { _MainTex("Glyph",2D)="white" {} }
SubShader {
Tags {"Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "DisableBatching"="True"}
Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
Pass {
HLSLPROGRAM
#pragma vertex Vert
#pragma fragment Frag
#pragma multi_compile_instancing
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
CBUFFER_START(UnityPerMaterial)
float4 _Rect, _Shape, _Panel;
float _Table;
CBUFFER_END
struct Input {float4 positionOS:POSITION;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
struct Output {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float3 world:TEXCOORD1;UNITY_VERTEX_OUTPUT_STEREO};
Output Vert(Input v){
    Output o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.world=TransformObjectToWorld(v.positionOS.xyz);
    o.pos=TransformWorldToHClip(o.world);o.uv=v.uv;return o;
}
half Mask(float2 p){
    float2 uv=p*_Shape.yz/float2(_Shape.x,1)+.5;
    float2 edge=min(uv,1-uv);
    return SAMPLE_TEXTURE2D_LOD(_MainTex,sampler_MainTex,_Rect.xy+saturate(uv)*_Rect.zw,0).a*step(0,min(edge.x,edge.y));
}
half4 Frag(Output i):SV_Target {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float2 p=(i.uv-.5)*_Panel.xy+float2(0,_Panel.z);
    float a=_Shape.w;
    if(_Table>.5)a*=smoothstep(0,.85,min(46-abs(i.world.x),21-abs(i.world.z)));
    half3 paper=half3(1,.90,.61);
    // Small seal with a pointed lower tip. Breathing motion stays in world space.
    float2 k=(p-float2(0,.56))/_Panel.w-float2(0,.238+.014*sin(_Time.y*3.1));
    float d=abs(k.x)+max(k.y*1.42,-k.y*.76);
    float aa=clamp(fwidth(d)*.55,.005,.05);
    if(p.y>.56){
        float rim=1-smoothstep(.152-aa,.152+aa,d);
        half3 tint=lerp(half3(.83,.045,.009),paper,smoothstep(.112-aa,.112+aa,d));
        return half4(tint,rim*a);
    }
    if(abs(p.x)>.5*_Shape.x+.07)return 0;
    float2 u=float2(.036,0),v=float2(.0255,.0255);
    half m=max(max(Mask(p+u),Mask(p-u)),max(Mask(p+u.yx),Mask(p-u.yx)));
    m=max(m,max(max(Mask(p+v),Mask(p-v)),max(Mask(p+float2(v.x,-v.y)),Mask(p-float2(v.x,-v.y)))));
    return half4(paper,m*a*.94);
}
ENDHLSL
}
}
}
