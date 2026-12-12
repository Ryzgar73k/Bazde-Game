// Su varyasyonlari - tek shader, materyal basina davranis ayarlari.
// Flat-shaded low-poly: her ucgen yuzeyi ddx/ddy ile kesin duz normal alir; renk ve isik
// bantlara ayrilir. Bulanik smooth normal / yumusak gradyan KULLANILMAZ.
//
// Var01 Sakin / Var04 Firtina / Var05 Kristal: _WATER_DEPTH_FX kapali olabilir (sahne kamerasina bagli).
// Var02 Kiyi Kopugu / Var03 Derin Lagun: _WATER_DEPTH_FX acik -> _CameraDepthTexture kullanir.
//
// Not: Depth kullanan materyaller seffaf kuyrugunda cizilir (depth texture o zaman hazir).
// Kamera bazli requiresDepthTexture, RP asset'teki global m_RequireDepthTexture yerine kullanilir.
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
        _NormalStrength ("Facet Slope Contrast", Range(0.5, 4.0)) = 2.2
        _PatternScale ("Pattern World Scale", Range(0.005, 0.2)) = 0.045
        _FoamThreshold ("Foam Threshold", Range(0.2, 0.98)) = 0.80

        // --- Varyasyon davranis parametreleri ---
        _WaveChop ("Wave Chop (0=yuvarlak, 1=dik tepeli)", Range(0, 1)) = 0.24
        _FoamIntensity ("Foam Intensity", Range(0, 2)) = 1.0
        _CausticStrength ("Caustic Strength", Range(0, 0.5)) = 0.16
        _SparkleStrength ("Sparkle Strength", Range(0, 3)) = 1.0
        _SubsurfaceStrength ("Subsurface Glow", Range(0, 1)) = 0.0

        // --- Low-poly faset kalitesi ---
        _FacetBands ("Color/Light Bands", Range(2, 6)) = 3
        _FoamSharpness ("Foam Edge Sharpness", Range(0, 1)) = 0.86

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
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                float crest : TEXCOORD1;
                float fogFactor : TEXCOORD2;
                float viewDepth : TEXCOORD3;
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
                float _FacetBands;
                float _FoamSharpness;
                float _DepthFoamDistance;
                float _ShoreFoamPower;
                float _DepthShallowStart;
                float _DepthDeepEnd;
                float _ZWriteMode;
            CBUFFER_END

            // Low-poly faset icin dalga boylari mesh hucresiyle uyumlu tutulur (>= ~20 m).
            // Kisa dalgalar vertex'te orneklenemeyip moire/piksellesme yapar; bu yuzden yok.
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

                float s = _WaveScale;
                // Ucgen hucresi ~8-9 m; bu nedenle dalga boylari hucresel faset uretecek
                // sekilde secilir. Flat normal sayesinde kisa dalgalar alias yerine
                // net low-poly kirilma verir.
                EvalWave(xz, float2(0.86, 0.51), 2.20 * s, 0.46 * _WaveAmplitude, 1.00, t, h, dhdx, dhdz);
                EvalWave(xz, float2(-0.42, 0.91), 1.85 * s, 0.30 * _WaveAmplitude, 1.24, t, h, dhdx, dhdz);
                EvalWave(xz, float2(0.28, -0.96), 1.50 * s, 0.18 * _WaveAmplitude, 1.56, t, h, dhdx, dhdz);
                EvalWave(xz, float2(-0.92, -0.39), 1.15 * s, 0.11 * _WaveAmplitude, 1.88, t, h, dhdx, dhdz);

                worldPos.y += h;

                OUT.worldPos = worldPos;
                OUT.crest = saturate((h / max(0.05, _WaveAmplitude)) * 0.5 + 0.5);
                OUT.positionCS = TransformWorldToHClip(worldPos);
                OUT.viewDepth = -TransformWorldToView(worldPos).z;
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // Gercek flat-shading: ekran uzayindaki turevlerden ucgen yuzey normali.
                float3 dpx = ddx(IN.worldPos);
                float3 dpy = ddy(IN.worldPos);
                float3 N = normalize(cross(dpx, dpy));

                float3 V = SafeNormalize(GetWorldSpaceViewDir(IN.worldPos));
                // Kameraya donuk yuzey normali (winding'e gore isaret duzeltmesi).
                if (dot(N, V) < 0.0) N = -N;

                Light mainLight = GetMainLight();
                float3 L = normalize(mainLight.direction);

                float bands = max(2.0, floor(_FacetBands));

                // Bantli difuz: her ucgen faseti net isik kademesi alir.
                float ndotl = saturate(dot(N, L));
                float qLight = floor(ndotl * bands + 0.001) / bands;
                qLight = lerp(0.42, 1.18, qLight);

                // Renk tabani biyom paletidir; faset egimi (N.x/N.z yonu) hafif ton kaydirir.
                // (Genis dalga boyu + bantli tepeden renk = buyuk lekeler; bu yuzden kullanilmaz.)
                float slope = saturate(1.0 - N.y);
                float faceTint = saturate(0.5 + 0.5 * dot(N.xz, normalize(float2(0.6, 0.8))));
                half baseMix = (half)(0.24 + slope * 1.5 + (faceTint - 0.5) * 0.12);
                half3 baseWater = lerp(_DeepColor.rgb, _ShallowColor.rgb, baseMix) * (half)qLight;

                // Keskin fresnel bandi (yumusak sis yok).
                float fres = pow(1.0h - saturate((half)dot(N, V)), (half)_FresnelPower);
                fres = smoothstep(0.34, 0.52, fres);
                half3 color = lerp(baseWater, _FresnelColor.rgb, (half)(fres * 0.55));

                // Toon specular: faset uzerinde tek, keskin parlak nokta.
                float t = _Time.y * _WaveSpeed;
                float2 uvA = IN.worldPos.xz * _PatternScale + float2(0.032, 0.021) * t;
                float2 uvB = IN.worldPos.xz * (_PatternScale * 1.47) + float2(-0.025, 0.034) * t;
                half texA = SAMPLE_TEXTURE2D(_WaveTex, sampler_WaveTex, uvA).r;
                half texB = SAMPLE_TEXTURE2D(_WaveTex, sampler_WaveTex, uvB).r;
                // Yumusak esik: sert saturate() kenarlari uzak fasetlerde 1 piksellik
                // beyaz noktalara (speckle) donusur; smoothstep bunu engeller.
                float pA = smoothstep(0.80, 0.95, (float)texA);
                float pB = smoothstep(0.80, 0.95, (float)texB);

                // Uzaklikla sonen detay maskesi: pattern hucresi ekranda 1 pikselin
                // altina dustugunde moire/speckle yerine duz faset kalir.
                float detailFade = 1.0 - smoothstep(60.0, 130.0, IN.viewDepth);

                float3 H = SafeNormalize(L + V);
                float spec = pow(saturate(dot(N, H)), _SpecPower);
                spec = smoothstep(0.55, 0.72, spec) * _SpecIntensity;
                color += (half3)mainLight.color * _SpecColorSea.rgb * (half)spec;

                // Keskin caustic cizgileri: yuksek frekansli ornekleme ile ince cizgi,
                // boylece uzakta buyuk bulanik lekeler yerine ince desen okunur.
                // Not: 5.5x ornekleme uzakta aliasing yapar; detailFade ile soner.
                float2 uvC = IN.worldPos.xz * (_PatternScale * 5.5f) + float2(0.055, -0.041) * t;
                half texC = SAMPLE_TEXTURE2D(_WaveTex, sampler_WaveTex, uvC).r;
                float pC = smoothstep(0.80, 0.95, (float)texC);
                float causticLine = step(0.72, pC * pA) * _CausticStrength * detailFade;
                color += _ShallowColor.rgb * (half)causticLine;

                // Dalga tepesi kopugu: dar smoothstep -> keskin kenar. Yalnizca gercek
                // tepelerde, kucuk parcalar halinde (acik denizde dev beyaz leke yok).
                float crestNoise = (pA - 0.5) * 0.10;
                float crestFoam = smoothstep(_FoamThreshold + 0.006, _FoamThreshold + 0.028, IN.crest + crestNoise);
                // Tepenin genisligi yerine noktasal kirilma: yuksek frekansli modulasyon
                // yerine alçak frekansli pA kullanilir (pC uzakta speckle uretiyordu).
                crestFoam *= smoothstep(0.30, 0.60, pA) * detailFade;

                float shoreFoam = 0.0;
            #ifdef _WATER_DEPTH_FX
                // Ekran uzayindan sahne derinligi -> suyun altindaki gercek derinlik (metre).
                float2 screenUV = GetNormalizedScreenSpaceUV(IN.positionCS);
                float rawDepth = SampleSceneDepth(screenUV);
                float sceneEye = LinearEyeDepth(rawDepth, _ZBufferParams);
                float waterDepth = max(0.0, sceneEye - IN.viewDepth);

                // Kiyi / kaya / sutun dibi: dar, hareketli, keskin kopuk seridi.
                float shoreT = saturate(1.0 - waterDepth / max(0.5, _DepthFoamDistance));
                shoreT = pow(shoreT, max(0.5, _ShoreFoamPower));
                float wobble = (pB - 0.5) * 0.14;
                float band = smoothstep(0.66, 0.76, shoreT + wobble);
                // Su hattina yapisik ince beyaz cizgi (yumusak sis degil, bant).
                float waterline = 1.0 - smoothstep(0.35, 0.85, waterDepth);
                shoreFoam = saturate(band * 1.35 + waterline) * _FoamIntensity;

                // Var03: derinlige gore renk gecisi + sig suda alttan parlayan isik.
                // Uzak/sig gecisinde ekran derinligi kaba oldugu icin yalnizca cok yakin
                // mesafede tint uygulanir; boylece uzak duzlemde leke/piksellesme olmaz.
                float depthT = saturate((waterDepth - _DepthShallowStart) /
                                        max(0.01, _DepthDeepEnd - _DepthShallowStart));
                depthT = smoothstep(0.0, 0.30, depthT);
                color = lerp(color, color * 0.90h, (half)(depthT * 0.60h));
                color += _ShallowColor.rgb * (half)(shoreT * shoreT * _SubsurfaceStrength);
            #endif

                float foamValue = saturate(crestFoam + shoreFoam);
                // Kopuk kenarini keskinlestir: _FoamSharpness yuksek -> step'e yakin.
                float softness = lerp(0.30, 0.02, saturate(_FoamSharpness));
                float foamMask = smoothstep(0.5 - softness, 0.5 + softness, foamValue);
                color = lerp(color, _FoamColor.rgb, (half)foamMask);

                color = MixFog(color, IN.fogFactor);
                return half4(color, 1.0h);
            }
            ENDHLSL
        }
    }

    Fallback "Universal Render Pipeline/Lit"
}
