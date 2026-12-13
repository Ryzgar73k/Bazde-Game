// Oyuncu duvar arkasi silueti (2. asama).
// Stencil = 1 olan (kameradan dogrudan gorunen) pikselleri KESINLIKLE boyamaz;
// yalnizca stencil 0 kalan ve derinlik testinde duvarin arkasinda kalan pikselleri boyar.
// Boylece karakterin kendi on uzuvlarinin arka yuzeyleri sizinti yapmaz.
Shader "Bazde/PlayerOccludedSilhouette"
{
    Properties
    {
        _Color ("Siluet Rengi", Color) = (1.0, 0.82, 0.25, 1.0)
        _RimPower ("Kenar Parlakligi", Range(0.5, 8.0)) = 2.2
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Geometry+11"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "PlayerOccludedSilhouette"
            Tags { "LightMode" = "UniversalForward" }

            // Duvar arkasi pikseller: sahne derinligi oyuncudan yakin -> ZTest Greater gecer.
            ZTest Greater
            ZWrite Off
            Cull Back
            Blend Off
            Offset -1, -1

            // Maskede isaretlenen (dogrudan gorunen) pikselleri koru.
            Stencil
            {
                Ref 1
                Comp NotEqual
                Pass Keep
            }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _RimPower;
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

            float4 frag(Varyings i) : SV_Target
            {
                float3 viewDir = normalize(_WorldSpaceCameraPos - i.positionWS);
                float3 n = normalize(i.normalWS);
                float rim = 1.0 - saturate(dot(n, viewDir));
                float3 col = _Color.rgb * (0.82 + 0.45 * pow(rim, max(0.5, _RimPower)));
                return float4(col, 1.0);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
