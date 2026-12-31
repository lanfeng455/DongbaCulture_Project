Shader "Dongba/ReelSnapshotFade" {
Properties { [PerRendererData] _MainTex("Camera image",2D)="white" {}
    _PathReveal("Path reveal",Range(0,1))=0
}
SubShader { Tags {"Queue"="Transparent" "RenderType"="Transparent"} Cull Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
Pass {CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
sampler2D _MainTex;
float _PathReveal;
struct app {float4 vertex:POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};struct v2f {float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
v2f vert(app v){v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;return o;}
fixed4 frag(v2f i):SV_Target {fixed4 c=tex2D(_MainTex,i.uv)*i.color;float edge=min(min(i.uv.x,1-i.uv.x),min(i.uv.y,1-i.uv.y));c.a*=smoothstep(0,.025,edge);
    // A soft band follows the trail east. Keep both forests from doubling across the entire page.
    if (_PathReveal>0) {
        float front=lerp(1.2,-.2,_PathReveal);
        float path=i.uv.x+.045*sin(i.uv.y*6.283);
        c.a*=1-smoothstep(front-.15,front+.15,path);
    }
    return c;}
ENDCG }
}}
