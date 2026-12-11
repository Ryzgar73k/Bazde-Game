Shader "Bazde/AtmosphericFog"
{
    // Distance-based atmospheric fog for the labyrinth sections.
    //
    // Why distance and not height: the courses climb, so a height-based fog
    // would blind the player at the top. This one is anchored to the viewer:
    // a clear bubble around the character, mist thickening outward, so the
    // effect works the same on the ground floor and on the highest platform.
    //
    //  - Clear radius (_BazdeFogNear): nearby geometry stays readable.
    //  - Soft ramp out to _BazdeFogRadius: the "narrow" part of the look.
    //  - Two drifting noise layers: mist banks, not a flat wash.
    //  - Sun in-scattering: looking toward the light brightens the mist.
    //  - Mild upward taper relative to the camera, so sky and high ground
    //    do not turn into a white wall.
    //  - Dithered blend to avoid banding.
    //
    // Globals are driven by LabyrinthFog.cs; _BazdeFogAmount = 0 makes this a no-op.
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off

        Pass
        {
            Name "AtmosphericFog"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            // ---- globally driven parameters (see LabyrinthFog.cs) ----
            float4 _BazdeFogColor;
            float  _BazdeFogAmount;
            float  _BazdeFogDensity;
            float  _BazdeFogNear;
            float  _BazdeFogRadius;
            float  _BazdeFogUpTaper;
            float  _BazdeFogNoise;
            float  _BazdeFogSunBoost;

            // Cheap value noise. Two octaves at most: this runs fullscreen.
            float Hash21(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p.yx + 19.19);
                return frac((p.x + p.y) * p.x);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1, 0));
                float c = Hash21(i + float2(0, 1));
                float d = Hash21(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                half4 color = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);

                if (_BazdeFogAmount <= 0.001) return color;

                float rawDepth = SampleSceneDepth(uv);

                // Sky / nothing drawn: leave it alone, the skybox already reads as air.
                if (rawDepth >= 0.99999) return color;

                float3 worldPos = ComputeWorldSpacePosition(uv, rawDepth, UNITY_MATRIX_I_VP);
                float3 camPos = GetCameraPositionWS();
                float3 toPixel = worldPos - camPos;
                float dist = length(toPixel);

                // ---------------------------------------------------------- distance
                // Zero inside the clear bubble, then ease up to full strength.
                float near = max(_BazdeFogNear, 0.01);
                float radius = max(_BazdeFogRadius, near + 0.01);
                float outside = max(0.0, dist - near);
                float ramp = saturate(outside / (radius - near));
                ramp = ramp * ramp * (3.0 - 2.0 * ramp);

                // Beyond the radius the mist keeps thickening, gently.
                float tau = _BazdeFogDensity * radius * ramp
                          + _BazdeFogDensity * outside * 0.25 * ramp;

                // ---------------------------------------------------------- height
                // Only relative to the viewer: above the camera the air thins out,
                // so standing on a tall platform still lets you see the sky.
                float up = worldPos.y - camPos.y;
                tau *= exp(-max(0.0, up) * _BazdeFogUpTaper);
                tau = max(0.0, tau);

                // ---------------------------------------------------------- mist
                float t = _Time.y;
                float n1 = ValueNoise(worldPos.xz * 0.045 + float2(t * 0.020, t * 0.013));
                float n2 = ValueNoise(worldPos.xz * 0.140 - float2(t * 0.031, t * 0.022));
                float mist = n1 * 0.65 + n2 * 0.35;
                tau *= lerp(1.0, lerp(0.40, 1.70, mist), _BazdeFogNoise);

                float fog = saturate(1.0 - exp(-tau));
                fog *= _BazdeFogAmount;

                // Sun in-scattering: the mist glows when you look toward the light.
                float3 viewDir = normalize(toPixel);
                float sunAmt = saturate(dot(viewDir, -_MainLightPosition.xyz));
                half3 fogColor = _BazdeFogColor.rgb * (1.0 + sunAmt * _BazdeFogSunBoost);

                // Dither the blend to kill banding across big smooth gradients.
                float dither = (Hash21(uv * _ScreenParams.xy + t) - 0.5) * (1.0 / 255.0);
                fog = saturate(fog + dither);

                color.rgb = lerp(color.rgb, fogColor, (half)fog);
                return color;
            }
            ENDHLSL
        }
    }
    Fallback Off
}
