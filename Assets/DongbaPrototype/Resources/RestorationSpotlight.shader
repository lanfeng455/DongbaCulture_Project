Shader "Dongba/RestorationSpotlight"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _MaskCenter ("玩家光圈中心（Canvas 像素，原点屏幕中心）", Vector) = (0,0,0,0)
        _MaskRadius ("玩家光圈外圈半径（像素，全暗）", Vector) = (400,400,0,0)
        _InnerRadius ("玩家光圈内圈半径（像素，全亮）", Vector) = (160,160,0,0)
        _CanvasSize ("Canvas 尺寸（像素）", Vector) = (1920,1080,0,0)
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            fixed4 _Color;
            float4 _MaskCenter;
            float4 _MaskRadius;
            float4 _InnerRadius;
            float4 _CanvasSize;
            float4 _ExtraLights[16]; // xy = 中心像素（屏幕中心原点），z = 内圈像素，w = 外圈像素（<=0 忽略）

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }

            // 单盏光的遮罩 alpha：0 = 完全照亮（透明），1 = 完全变暗
            float LightAlpha(float2 pos, float2 center, float innerPx, float outerPx)
            {
                float outer = max(outerPx, 0.001);
                float inner = clamp(innerPx / outer, 0.0, 0.98);
                float dist = length(pos - center) / outer;
                if (dist <= inner) return 0.0;
                if (dist >= 1.0) return 1.0;
                float t = (dist - inner) / (1.0 - inner);
                return smoothstep(0.0, 1.0, saturate(t));
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 col = i.color;
                float baseAlpha = col.a;

                float2 canvasPixelPos = i.uv * _CanvasSize.xy;
                float2 pos = canvasPixelPos - _CanvasSize.xy * 0.5;

                float alpha = LightAlpha(pos, _MaskCenter.xy, _InnerRadius.x, _MaskRadius.x);
                for (int k = 0; k < 16; k++)
                {
                    float4 light = _ExtraLights[k];
                    if (light.w > 0.001)
                        alpha = min(alpha, LightAlpha(pos, light.xy, light.z, light.w));
                }

                col.a = alpha * baseAlpha;
                return col;
            }
            ENDCG
        }
    }
}
