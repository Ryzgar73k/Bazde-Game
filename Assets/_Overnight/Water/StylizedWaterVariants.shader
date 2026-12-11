// Su varyasyonlari - tek shader, materyal basina davranis ayarlari.
// Var01 Sakin / Var04 Firtina / Var05 Kristal: _WATER_DEPTH_FX KAPALI -> depth texture istemez.
// Var02 Kiyi Kopugu / Var03 Derin Lagun: _WATER_DEPTH_FX ACIK -> _CameraDepthTexture kullanir.
//
// Maliyet notu: depth kullanan iki varyant, renderer'da "Depth Texture" acik olmasini gerektirir
// (mobilde tam ekran depth kopyasi). Diger uc varyantta depth kodu derlenmez (shader_feature_local).
Shader "Bazde/StylizedWaterVariants"
{
    Properties
    {
        _WaveTex ("Wave Pattern", 2D) = "white" {}
        _DeepColor ("Deep Color", Color) = (0.015, 0.12, 0.30, 1)
        _ShallowColor ("Shallow Color", Color) = (0.04, 0.42, 0.62, 1)
        _FoamColor ("Foam Color", Color) = (0.92, 0.97, 1.0, 1)
        _FresnelColor ("Fresnel Sky Color", Color) = (0.20, 0.58, 0.82, 1)
        _FresnelPower ("Fresnel Power", Range(1, 8)) = 3.5
        _SpecColorSea ("Specular Tint", Color) = (1, 0.97, 0.88, 1)
        _SpecPower ("Specular Power", Range(8, 160)) = 72
        _SpecIntensity ("Specular Intensity", Range(0, 2)) = 0.90
        _WaveAmplitude ("Wave Amplitude", Range(0, 3.0)) = 1.15
        _WaveSpeed ("Wave Speed", Range(0, 4)) = 1.45
        _WaveScale ("Wave Frequency Scale", Range(0.02, 0.6)) = 0.24
        _NormalStrength ("Wave Slope Contrast", Range(0.5, 4.0)) = 2.2
        _PatternScale ("Pattern World Scale", Range(0.005, 0.2)) = 0.045
        _FoamThreshold ("Foam Threshold", Range(0.2, 0.98)) = 0.80

        // --- Varyasyon davranis parametreleri ---
        _WaveChop ("Wave Chop (0=yuvarlak, 1=dik tepeli)", Range(0, 1)) = 0.24
        _FoamIntensity ("Foam Intensity", Range(0, 2)) = 1.0
        _CausticStrength ("Caustic Strength", Range(0, 0.5)) = 0.16
        _SparkleStrength ("Sparkle Strength", Range(0, 3)) = 1.0
        _SubsurfaceStrength ("Subsurface Glow", Range(0, 1)) = 0.0

        // --- Depth (yalnizca _WATER_DEPTH_FX acikken okunur) ---
        _DepthFoamDistance ("Shore Foam Distance (m)", Range(0.5, 40)) = 12
        _ShoreFoamPower ("Shore Foam Power", Range(0.5, 6)) = 1.6
        _DepthShallowStart ("Depth Tint Start (m)", Range(0, 10)) = 1.5
        _DepthDeepEnd ("Depth Tint End (m)", Range(1, 60)) = 22

        // Depth kullanan varyantlar seffaf kuyrugunda cizilir (depth texture o zaman hazir olur),
        // bu yuzden kendi derinliklerini yazmazlar. Digerleri opak kalir.
        [Enum(Off, 0, On, 1)] _ZWriteMode ("ZWrite", Float) = 1
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite [_ZWriteMode]

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma shader_feature_local _WATER_DEPTH_FX

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #ifdef _WATER_DEPTH_FX
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #endif

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float crest : TEXCOORD2;
                float fogFactor : TEXCOORD3;
                float viewDepth : TEXCOORD4;
            };

            TEXTURE2D(_WaveTex);
            SAMPLER(sampler_WaveTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _WaveTex_ST;
                half4 _DeepColor;
                half4 _ShallowColor;
                half4 _FoamColor;
                half4 _FresnelColor;
                half4 _SpecColorSea;
                float _FresnelPower;
                float _SpecPower;
                float _SpecIntensity;
                float _WaveAmplitude;
                float _WaveSpeed;
                float _WaveScale;
                float _NormalStrength;
                float _PatternScale;
                float _FoamThreshold;
                float _WaveChop;
                float _FoamIntensity;
                float _CausticStrength;
                float _SparkleStrength;
                float _SubsurfaceStrength;
                float _DepthFoamDistance;
                float _ShoreFoamPower;
                float _DepthShallowStart;
                float _DepthDeepEnd;
                float _ZWriteMode;
            CBUFFER_END

            void EvalWave(
                float2 xz,
                float2 dir,
                float freq,
                float amp,
                float speed,
                float t,
                inout float h,
                inout float dhdx,
                inout float dhdz)
            {
                float phase = dot(xz, dir) * freq + t * speed;
                float s = sin(phase);
                float c = cos(phase);
                // _WaveChop: 0 -> yuvarlak sinus, 1 -> dik tepeli trokoidal profil
                float chop = lerp(0.10, 0.55, saturate(_WaveChop));
                h += (s + chop * (s * s - 0.5)) * amp;
                float d = c * (1.0 + 2.0 * chop * s) * amp * freq;
                dhdx += d * dir.x;
                dhdz += d * dir.y;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 worldPos = TransformObjectToWorld(IN.positionOS.xyz);
                float2 xz = worldPos.xz;
                float t = _Time.y * _WaveSpeed;

                float h = 0.0;
                float dhdx = 0.0;
                float dhdz = 0.0;

                EvalWave(xz, float2(0.86, 0.51), 1.00 * _WaveScale, 0.40 * _WaveAmplitude, 1.00, t, h, dhdx, dhdz);
                EvalWave(xz, float2(-0.42, 0.91), 1.37 * _WaveScale, 0.26 * _WaveAmplitude, 1.24, t, h, dhdx, dhdz);
                EvalWave(xz, float2(0.28, -0.96), 2.00 * _WaveScale, 0.16 * _WaveAmplitude, 1.56, t, h, dhdx, dhdz);
                EvalWave(xz, float2(-0.92, -0.39), 2.75 * _WaveScale, 0.11 * _WaveAmplitude, 1.88, t, h, dhdx, dhdz);
                EvalWave(xz, float2(0.62, -0.78), 3.70 * _WaveScale, 0.07 * _WaveAmplitude, 2.20, t, h, dhdx, dhdz);

                worldPos.y += h;

                OUT.worldPos = worldPos;
                OUT.normalWS = normalize(float3(-dhdx * _NormalStrength, 1.0, -dhdz * _NormalStrength));
                OUT.crest = saturate((h / max(0.05, _WaveAmplitude)) * 0.5 + 0.5);
                OUT.positionCS = TransformWorldToHClip(worldPos);
                OUT.viewDepth = -TransformWorldToView(worldPos).z;
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 V = SafeNormalize(GetWorldSpaceViewDir(IN.worldPos));

                float t = _Time.y * _WaveSpeed;
                float2 uvA = IN.worldPos.xz * _PatternScale + float2(0.032, 0.021) * t;
                float2 uvB = IN.worldPos.xz * (_PatternScale * 1.47) + float2(-0.025, 0.034) * t;

                half texA = SAMPLE_TEXTURE2D(_WaveTex, sampler_WaveTex, uvA).r;
                half texB = SAMPLE_TEXTURE2D(_WaveTex, sampler_WaveTex, uvB).r;

                // StylizedWaterPattern [0.85..1.0] araligini [0..1] araligina ac
                float pA = saturate(((float)texA - 0.85) / 0.15);
                float pB = saturate(((float)texB - 0.85) / 0.15);
                float causticLine = pow(saturate(pA * pB * 1.8), 2.2);

                float sparkle = (pA - pB) * 0.16 * _SparkleStrength;
                float3 N = normalize(IN.normalWS + float3(sparkle, 0.0, -sparkle));

                Light mainLight = GetMainLight();
                float3 L = normalize(mainLight.direction);
                float ndotl = saturate(dot(N, L));

                float3 H = SafeNormalize(L + V);
                float spec = pow(saturate(dot(N, H)), _SpecPower) * _SpecIntensity;

                float shoulder = smoothstep(0.18, 0.88, IN.crest);
                half3 baseWater = lerp(_DeepColor.rgb, _ShallowColor.rgb, (half)shoulder);
                baseWater *= lerp(0.54h, 1.28h, (half)ndotl);

                half fresnel = pow(1.0h - saturate((half)dot(N, V)), (half)_FresnelPower) * 0.22h;
                half3 color = lerp(baseWater, _FresnelColor.rgb, fresnel);

                color += _ShallowColor.rgb * (half)(causticLine * _CausticStrength);
                color += (half3)mainLight.color * _SpecColorSea.rgb * (half)spec;

                // Kopuk: dalga tepeleri (her varyantta) + kiyiya yakin derinlik (Var02)
                float foamMask = smoothstep(_FoamThreshold, 0.98, IN.crest + (pA - 0.5) * 0.18) * _FoamIntensity;

            #ifdef _WATER_DEPTH_FX
                // Ekran uzayindan sahne derinligi -> suyun altindaki gercek derinlik (metre)
                float2 screenUV = GetNormalizedScreenSpaceUV(IN.positionCS);
                float rawDepth = SampleSceneDepth(screenUV);
                float sceneEye = LinearEyeDepth(rawDepth, _ZBufferParams);
                float waterDepth = max(0.0, sceneEye - IN.viewDepth);

                // Var02: kiyi/sahil kopugu - su sig oldugu yerlerde kopuk bandi
                float shore = 1.0 - saturate(waterDepth / max(0.5, _DepthFoamDistance));
                shore = pow(shore, max(0.5, _ShoreFoamPower));
                float shoreNoise = saturate(pA * 0.6 + pB * 0.4);
                foamMask += saturate(shore * (0.45 + 0.85 * shoreNoise) * _FoamIntensity);

                // Var03: derinlige gore renk gecisi + sig suda alttan parlayan isik
                float depthT = saturate((waterDepth - _DepthShallowStart) /
                                        max(0.01, _DepthDeepEnd - _DepthShallowStart));
                color = lerp(color, color * lerp(1.06h, 0.82h, (half)depthT), 0.55h);
                color += _ShallowColor.rgb * (half)(shore * _SubsurfaceStrength);
            #endif

                color = lerp(color, _FoamColor.rgb, saturate(foamMask));

                color = MixFog(color, IN.fogFactor);
                return half4(color, 1.0h);
            }
            ENDHLSL
        }
    }

    Fallback "Universal Render Pipeline/Lit"
}
