Shader "UI/EllipseMask"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        // 遮罩参数（由 DynamicMask.cs 每帧上传）
        _MaskCenter ("遮罩中心（Canvas 像素，原点在中心）", Vector) = (960, 540, 0, 0)
        _MaskRadius ("遮罩外圈半径（像素，全黑）", Vector) = (300, 300, 0, 0)
        _InnerRadius ("内圈半径（像素，完全透明 = 最亮）", Vector) = (100, 100, 0, 0)
        _MaskEnabled ("遮罩启用（0=不遮全白，1=遮罩）", Float) = 1
        _CanvasSize ("Canvas 尺寸（像素）", Vector) = (1920, 1080, 0, 0)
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
                float4 worldPosition : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            fixed4 _Color;
            float4 _Traveller;
            float4 _MaskCenter;    // xy = 中心（Canvas 像素，原点在中心）
            float4 _MaskRadius;    // xy = 外圈（椭圆完全变黑的半径，像素）
            float4 _InnerRadius;   // xy = 内圈（椭圆完全透明的半径，像素）
            float  _MaskEnabled;
            float4 _CanvasSize;     // xy = Canvas 宽高（像素）

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.worldPosition = v.vertex;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 col = i.color;

                if (_MaskEnabled < 0.5)
                {
                    return col;
                }

                float2 uv = i.uv;
                float2 canvasPixelPos = uv * _CanvasSize.xy;
                float2 centerPos = canvasPixelPos - _CanvasSize.xy * 0.5;

                float2 delta = centerPos - _MaskCenter.xy;

                // 按外圈半径归一化的距离（0=中心, 1=外圈边界, >1=外圈外）
                float2 scaledOuter = delta / max(_MaskRadius.xy, float2(0.001, 0.001));
                float distOuter = length(scaledOuter);

                // 内圈和外圈的半径比值（标量）
                float innerRatio = length(_InnerRadius.xy) / max(length(_MaskRadius.xy), 0.001);

                if (distOuter <= innerRatio)
                {
                    // 内圈内：完全透明 = 火堆最亮区
                    col.a = 0;
                }
                else if (distOuter >= 1.0)
                {
                    // 外圈外：全黑
                    col.a = 1;
                }
                else
                {
                    // 内圈边界 → 外圈边界：smoothstep 过渡
                    // alpha 从 0 渐增到 1，像点光源的衰减
                    float t = (distOuter - innerRatio) / (1.0 - innerRatio);
                    col.a = smoothstep(0.0, 1.0, saturate(t));
                }

                // Keep the walker legible beyond the hearth without moving the firelight.
                float d = length(canvasPixelPos - _Traveller.xy) / max(1.0, _Traveller.z);
                col.a = min(col.a, 1.0 - _Traveller.w * 0.65 * (1.0 - smoothstep(0.24, 1.0, d)));
                return col;
            }
            ENDCG
        }
    }
}
