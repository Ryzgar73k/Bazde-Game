// Karakter duvar arkasinda kaldiginda gorunurluk icin URP siluet shader'i.
// Render Objects feature ZTest Greater ile cizer: yalnizca duvarla ortusen pikseller.
// Iki varyant tek shader: _Dither 0 = duz siluet, 1 = 4x4 taramali (stipple) siluet.
Shader "Bazde/PlayerSilhouette"
{
    Properties
    {
        _Color ("Siluet Rengi", Color) = (1.0, 0.82, 0.25, 1.0)
        _RimPower ("Kenar Parlakligi", Range(0.5, 8.0)) = 2.2
        _Dither ("Tarama Modu", Range(0.0, 1.0)) = 0.0
        _DitherScale ("Tarama Olcegi", Range(0.5, 4.0)) = 1.0
        _DitherCoverage ("Tarama Yogunlugu", Range(0.2, 0.95)) = 0.72
    }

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
            Name "Silhouette"
            Tags { "LightMode" = "UniversalForward" }

            // Duvarla ortusen piksellerde derinlik testi GECER -> siluet duvarin ustune cizilir.
            ZTest Greater
            ZWrite Off
            Cull Back
            Blend Off
            Offset -1, -1

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _RimPower;
                float _Dither;
                float _DitherScale;
                float _DitherCoverage;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS   : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }

            // 4x4 Bayer matrisi (klasik, temiz tarama deseni). HLSL'de yerel dizi yerine sabit indeksleme.
            float orderedDither(float2 px)
            {
                int2 p = int2(fmod(floor(px), 4.0));
                int idx = p.y * 4 + p.x;
                float m[16] = {
                     0.0,  8.0,  2.0, 10.0,
                    12.0,  4.0, 14.0,  6.0,
                     3.0, 11.0,  1.0,  9.0,
                    15.0,  7.0, 13.0,  5.0
                };
                float value = 0.0;
                [unroll] for (int i = 0; i < 16; i++)
                    value = (i == idx) ? m[i] : value;
                return value / 16.0;
            }

            float4 frag(Varyings i) : SV_Target
            {
                float3 viewDir = normalize(_WorldSpaceCameraPos - i.positionWS);
                float3 n = normalize(i.normalWS);
                float rim = 1.0 - saturate(dot(n, viewDir));
                float3 col = _Color.rgb * (0.82 + 0.45 * pow(rim, max(0.5, _RimPower)));

                if (_Dither > 0.5)
                {
                    float threshold = orderedDither(i.positionCS.xy * max(0.5, _DitherScale));
                    clip(threshold - (1.0 - _DitherCoverage));
                }

                return float4(col, 1.0);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
