Shader "Bazde/ZagrosLandscape"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Input { float3 pos:POSITION; float3 normal:NORMAL; half4 tint:COLOR; };
            struct Output {
                float4 clip:SV_POSITION;
                half4 tint:COLOR;
                half3 light:TEXCOORD0;
                half fog:TEXCOORD1;
            };

            Output Vert(Input v)
            {
                Output o;
                o.clip = TransformObjectToHClip(v.pos);
                half3 n = TransformObjectToWorldNormal(v.normal);
                Light sun = GetMainLight();
                half diffuse = saturate(dot(n, sun.direction) * .67h + .33h);
                half3 sky = clamp(SampleSH(n), .08h, .55h);
                o.light = sky * (.67h + .33h * n.y) + min(sun.color, 2.0h) * diffuse * .63h;
                o.tint = v.tint;
                o.fog = ComputeFogFactor(o.clip.z);
                return o;
            }

            half4 Frag(Output i):SV_Target
            {
                // Interpolate the snow field before thresholding so the edge crosses facets.
                half aa = max(.003h, fwidth(i.tint.a));
                half ice = smoothstep(.43h-aa, .46h+aa, i.tint.a);
                half snow = smoothstep(.50h-aa, .51h+aa, i.tint.a);
                half3 albedo = lerp(i.tint.rgb, half3(.42h,.60h,.76h), ice);
                albedo = lerp(albedo, half3(.93h,.97h,1.h), snow);
                return half4(MixFog(albedo * i.light, i.fog), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
