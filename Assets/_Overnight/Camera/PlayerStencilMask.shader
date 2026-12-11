// Oyuncu stencil maskesi (1. asama).
// Yalnizca kameradan dogrudan gorunen oyuncu piksellerini Stencil = 1 olarak isaretler.
// Renk yazmaz, derinlik yazmaz. Render Objects feature'i AfterRenderingOpaques'ta calisir.
Shader "Bazde/PlayerStencilMask"
{
    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Geometry+10"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "PlayerStencilMask"
            Tags { "LightMode" = "UniversalForward" }

            ColorMask 0
            ZWrite Off
            ZTest LEqual
            Cull Back
            Blend Off
            // Kenar piksellerinde siluetle ayni derinlik payini kullan: z-fighting kaynakli
            // tek piksellik sizintilari onler.
            Offset -1, -1

            Stencil
            {
                Ref 1
                Comp Always
                Pass Replace
            }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                return half4(0, 0, 0, 0);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
