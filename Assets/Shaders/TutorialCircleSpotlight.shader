Shader "UI/TutorialCircleSpotlight"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _DimColor ("Dim Color", Color) = (0.03, 0.05, 0.10, 0.64)
        _RingColor ("Ring Color", Color) = (1.0, 0.88, 0.35, 0.96)
        _CanvasSize ("Canvas Size", Vector) = (1920, 1080, 0, 0)
        _HoleCenter ("Hole Center (Canvas Local)", Vector) = (0, 0, 0, 0)
        _HoleHalfSize ("Hole Half Size", Vector) = (150, 150, 0, 0)
        _CornerRadius ("Corner Radius", Float) = 150
        _Feather ("Edge Feather", Float) = 4.0
        _RingWidth ("Ring Width", Float) = 8.0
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
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            fixed4 _Color;
            fixed4 _DimColor;
            fixed4 _RingColor;
            float4 _CanvasSize;
            float4 _HoleCenter;
            float4 _HoleHalfSize;
            float _CornerRadius;
            float _Feather;
            float _RingWidth;

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.texcoord = IN.texcoord;
                OUT.color = IN.color * _Color;
                return OUT;
            }

            // Rounded-box SDF: when _CornerRadius == min(halfSize.x, halfSize.y) and halfSize.x == halfSize.y,
            // this evaluates to an exact circle of radius halfSize.x!
            float sdRoundedBox(float2 p, float2 b, float r)
            {
                float2 q = abs(p) - b + r;
                return min(max(q.x, q.y), 0.0) + length(max(q, 0.0)) - r;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                // Convert UV [0..1] to canvas-local coordinates centered at (0, 0)
                float2 localPos = (IN.texcoord - 0.5) * _CanvasSize.xy;
                float2 p = localPos - _HoleCenter.xy;

                float r = min(_CornerRadius, min(_HoleHalfSize.x, _HoleHalfSize.y));
                float d = sdRoundedBox(p, _HoleHalfSize.xy, r);

                float feather = max(_Feather, 1.0);
                // 0 inside hole, 1 outside hole
                float dimMask = smoothstep(-feather, feather, d);

                // Crisp glowing ring right along the cutout border (d ~ 0.._RingWidth)
                float ringOuter = 1.0 - smoothstep(_RingWidth - feather, _RingWidth + feather, d);
                float ringInner = smoothstep(-feather, feather, d);
                float ringMask = saturate(ringOuter * ringInner);

                // Soft outer halo glow
                float halo = exp(-max(d, 0.0) * 0.045) * smoothstep(-feather, feather, d) * 0.35;

                fixed4 col = _DimColor;
                col.a *= dimMask;

                float glowMix = saturate(ringMask + halo);
                col.rgb = lerp(col.rgb, _RingColor.rgb, glowMix);
                col.a = max(col.a, glowMix * _RingColor.a);

                // Respect CanvasGroup alpha via vertex color alpha
                col.a *= IN.color.a;
                return col;
            }
            ENDCG
        }
    }
}
