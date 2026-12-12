Shader "SevenYearPact/LiquidGlassUI"
{
    Properties
    {
        _MainTex ("Sprite / Base Texture", 2D) = "white" {}
        _TintColor ("Glass Tint", Color) = (1, 1, 1, 0.12)
        _RimColor ("Specular Rim Color", Color) = (1, 1, 1, 0.85)
        _CornerRadius ("Corner Radius (UV)", Range(0.0, 0.5)) = 0.14
        _BezelWidth ("Refraction Bezel Width", Range(0.01, 0.25)) = 0.08
        _Refraction ("Snell Refraction Strength", Range(0.0, 0.08)) = 0.025
        _Chromatic ("Prism Chromatic Dispersion", Range(0.0, 0.02)) = 0.004
        _LightAngle ("Pointer Light Angle (Rad)", Float) = 2.356
        _RimIntensity ("Rim Highlight Intensity", Range(0.0, 2.0)) = 1.0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            Name "LiquidGlassRefraction"
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 screenPos : TEXCOORD1;
                float4 color : COLOR;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _TintColor;
                float4 _RimColor;
                float _CornerRadius;
                float _BezelWidth;
                float _Refraction;
                float _Chromatic;
                float _LightAngle;
                float _RimIntensity;
            CBUFFER_END

            // Signed Distance Field for rounded rectangle (squircle-like bezel profile)
            float sdRoundedBox(float2 p, float2 b, float r)
            {
                float2 q = abs(p) - b + r;
                return min(max(q.x, q.y), 0.0) + length(max(q, 0.0)) - r;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                OUT.screenPos = ComputeScreenPos(OUT.positionHCS);
                OUT.color = IN.color;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 centered = IN.uv - 0.5;
                float sdf = sdRoundedBox(centered, float2(0.5, 0.5), _CornerRadius);
                float alphaMask = 1.0 - smoothstep(-0.004, 0.004, sdf);
                if (alphaMask <= 0.001) discard;

                // Edge-only Snell's-law refraction band (P0 optimization: zero displacement inside flat center)
                float bezelMask = smoothstep(-_BezelWidth, 0.0, sdf);
                float2 grad = normalize(centered + 1e-5);
                float2 screenUV = IN.screenPos.xy / max(IN.screenPos.w, 1e-5);
                float2 refractOffset = grad * (bezelMask * bezelMask * _Refraction);

                // Clamp UVs to [0,1] to prevent edge sampling wrap artifacts on Android Adreno/Mali GPUs
                float2 uvR = saturate(screenUV - refractOffset * (1.0 + _Chromatic * 20.0));
                float2 uvG = saturate(screenUV - refractOffset);
                float2 uvB = saturate(screenUV - refractOffset * (1.0 - _Chromatic * 20.0));

                // 3-channel chromatic dispersion on rim (Prism preset)
                half r = SampleSceneColor(uvR).r;
                half g = SampleSceneColor(uvG).g;
                half b = SampleSceneColor(uvB).b;
                half3 refracted = half3(r, g, b);

                // Pointer-lit directional hairline specular rim
                float2 lightDir = float2(cos(_LightAngle), sin(_LightAngle));
                float rimBand = smoothstep(-0.018, -0.002, sdf) * alphaMask;
                float directional = saturate(dot(grad, lightDir) * 0.5 + 0.5);
                float specular = (pow(directional, 2.2) * 0.8 + pow(1.0 - directional, 3.0) * 0.35) * rimBand * _RimIntensity;

                half3 col = lerp(refracted, _TintColor.rgb, _TintColor.a);
                col += _RimColor.rgb * specular * _RimColor.a;

                return half4(col, alphaMask * IN.color.a);
            }
            ENDHLSL
        }
    }
}
