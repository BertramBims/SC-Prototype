Shader "Custom/ToonLitTextured"
{
    // Same lighting as Custom/ToonLit, but albedo comes from a texture (e.g. KenneyNL colormap.png).
    // _BaseMap / _BaseColor use the same names as URP/Lit, so swapping a URP/Lit material
    // to this shader keeps its texture and tint automatically.
    Properties
    {
        [MainTexture] _BaseMap ("Base Map (Colormap)", 2D) = "white" {}
        [MainColor] _BaseColor ("Base Color (Tint)", Color) = (1, 1, 1, 1)

        // Palette System.
        _HighlightColor ("Highlight Color", Color) = (1, 1, 1, 1)
        _MidtoneColor ("Midtone Color", Color) = (0.7, 0.7, 0.7, 1)
        _ShadowColor ("Shadow Color", Color) = (0.3, 0.3, 0.4, 1)
        [Toggle] _UsePalette ("Use Palette", Float) = 0

        _Cuts ("Cuts", Range(1, 8)) = 3
        _Steepness ("Steepness", Range(1, 8)) = 1.0
        _Wrap ("Wrap", Range(-2.0, 2.0)) = 0.0

        _ThresholdGradientSize ("Threshold Gradient Size", Range(0.0, 1.0)) = 0.2

        // Dithering.
        [Toggle] _UseDither ("Use Dither", Float) = 0
        _DitherStrength ("Dither Strength", Range(0.0, 1.0)) = 0.1

        // Patch System (off by default - it would overwrite the texture colors).
        [Toggle] _UsePatches ("Use Patches", Float) = 0
        _Color2 ("Color 2 (Patch)", Color) = (0.3, 0.5, 0.2, 1)
        _Noise2 ("Noise 2", 2D) = "white" {}
        _Noise2Scale ("Noise 2 Scale", Range(0.0, 1.0)) = 0.005
        _Noise2Threshold ("Noise 2 Threshold", Range(0.0, 1.0)) = 0.604

        _Color3 ("Color 3 (Patch)", Color) = (0.25, 0.45, 0.15, 1)
        _Noise3 ("Noise 3", 2D) = "white" {}
        _Noise3Scale ("Noise 3 Scale", Range(0.0, 0.1)) = 0.003
        _Noise3Threshold ("Noise 3 Threshold", Range(0.0, 1.0)) = 0.661
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        // Shared by every pass so the CBUFFER layout is identical (required for SRP Batcher).
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _HighlightColor;
            half4 _MidtoneColor;
            half4 _ShadowColor;
            float _UsePalette;

            float _Cuts;
            float _Steepness;
            float _Wrap;
            float _ThresholdGradientSize;
            float _UseDither;
            float _DitherStrength;

            float _UsePatches;
            half4 _Color2;
            float _Noise2Scale;
            float _Noise2Threshold;

            half4 _Color3;
            float _Noise3Scale;
            float _Noise3Threshold;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile _ _FORWARD_PLUS

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Assets/Shaders/ToonLighting/RoomVisibility.hlsl"
            #include "Assets/Shaders/ToonLighting/BloodStains.hlsl"
            #include "Assets/Shaders/ToonLighting/GlowLights.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS  : TEXCOORD0;
                float3 normalWS    : TEXCOORD1;
                float2 uv          : TEXCOORD2;
            };

            TEXTURE2D(_BaseMap);
            // Inline point/clamp sampler: no bleeding between Kenney's colour swatches,
            // regardless of the texture's import filter settings.
            SamplerState my_point_clamp_sampler;

            sampler2D _Noise2;
            sampler2D _Noise3;

            // Cloud Shadows Global Parameters.
            sampler2D _CloudNoise;
            float _CloudScale;
            float _CloudWorldY;
            float _CloudSpeed;
            float _CloudContrast;
            float _CloudThreshold;
            float4 _CloudDirection;
            float _CloudShadowMin;
            float _CloudDivergeAngle;
            float4 _CloudLightDirection;
            float _CloudPower;

            float4 _GlobalAmbientColor;

            float GLSLMod(float x, float y)
            {
                return x - y * floor(x / y);
            }

            float2 RotateVec2(float2 v, float angleDeg)
            {
                float rad = radians(angleDeg);
                float c = cos(rad);
                float s = sin(rad);
                return float2(v.x * c - v.y * s, v.x * s + v.y * c);
            }

            float GetCloudNoise(float3 worldPos)
            {
                // Guard: avoid division by zero when the light is at the horizon.
                if (abs(_CloudLightDirection.y) < 0.05f) return 1.0f;

                float t = (_CloudWorldY - worldPos.y) / _CloudLightDirection.y;
                float3 hitPos = worldPos + t * _CloudLightDirection.xyz;
                float invScale = 1.0 / _CloudScale;

                float2 cloudDir1 = RotateVec2(_CloudDirection.xy, _CloudDivergeAngle);
                float2 cloudDir2 = RotateVec2(_CloudDirection.xy, -_CloudDivergeAngle);
                float2 cloudTimeDir1 = _Time.y * _CloudSpeed * normalize(cloudDir1);
                float2 cloudTimeDir2 = _Time.y * _CloudSpeed * normalize(cloudDir2);
                float sample1 = tex2D(_CloudNoise, hitPos.xz * invScale + cloudTimeDir1).r;
                float sample2 = tex2D(_CloudNoise, hitPos.xz * (invScale * 0.8) + (cloudTimeDir2 * 0.89 * 1.047)).r;
                float cloudSample = sample1 * sample2;
                float lightValue = saturate(cloudSample + _CloudThreshold);
                lightValue = (lightValue - 0.5) * _CloudContrast + 0.5;
                lightValue = clamp(lightValue + _CloudThreshold, _CloudShadowMin, 1.0);
                lightValue = pow(lightValue, _CloudPower);
                return lightValue;
            }

            // 4x4 Bayer matrix for pixel art dithering.
            float BayerDither(float2 screenPos)
            {
                int x = int(fmod(screenPos.x, 4.0));
                int y = int(fmod(screenPos.y, 4.0));

                static const float bayer[16] = {
                     0.0,  8.0,  2.0, 10.0,
                    12.0,  4.0, 14.0,  6.0,
                     3.0, 11.0,  1.0,  9.0,
                    15.0,  7.0, 13.0,  5.0
                };
                return bayer[y * 4 + x] / 16.0;
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionHCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // Albedo from the texture (mip 0 so swatches never blur together at distance).
                half3 albedo = SAMPLE_TEXTURE2D_LOD(_BaseMap, my_point_clamp_sampler, input.uv, 0).rgb * _BaseColor.rgb;

                if (_UsePatches > 0.5)
                {
                    float noise2Val = tex2D(_Noise2, input.positionWS.xz * _Noise2Scale).r;
                    float noise3Val = tex2D(_Noise3, input.positionWS.xz * _Noise3Scale).r;
                    if (noise2Val > _Noise2Threshold) albedo = _Color2.rgb;
                    if (noise3Val > _Noise3Threshold) albedo = _Color3.rgb;
                }

                float3 normalWS = normalize(input.normalWS);
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                float diffuseAmount = dot(normalWS, mainLight.direction) + _Wrap;
                diffuseAmount *= _Steepness;

                float cloudLight = GetCloudNoise(input.positionWS);
                diffuseAmount = min(diffuseAmount, cloudLight);

                if (_UseDither > 0.5)
                {
                    float2 screenPos = input.positionHCS.xy;
                    float bayerVal = BayerDither(screenPos);
                    diffuseAmount = clamp(diffuseAmount + (bayerVal - 0.5) * _DitherStrength * 0.25, 0.0, 1.0);
                }

                float cuts = max(1.0, round(_Cuts));
                float cut = 1.0 / cuts;

                float originalIndex = ceil(diffuseAmount * cuts);
                float originalStepped = saturate(originalIndex * cut);
                float diffuseStepped = saturate(diffuseAmount + GLSLMod(1.0 - diffuseAmount, cut));

                if (_ThresholdGradientSize > 0.0)
                {
                    float nearestK = floor(diffuseAmount / cut + 0.5);
                    float threshold = nearestK * cut;

                    if (nearestK >= 0.0 && nearestK <= cuts)
                    {
                        float halfWidth = 0.5 * cut * _ThresholdGradientSize;
                        float low = max(0.0, threshold - halfWidth);
                        float high = min(1.0, threshold + halfWidth);

                        float blend = (high > low) ? smoothstep(low, high, diffuseAmount)
                                                   : step(threshold, diffuseAmount);
                        float leftValue = threshold;
                        float rightValue = min(threshold + cut, 1.0);
                        diffuseStepped = saturate(lerp(leftValue, rightValue, blend));
                    }
                    else
                    {
                        diffuseStepped = originalStepped;
                    }
                }

                float shadow = mainLight.distanceAttenuation * mainLight.shadowAttenuation;
                float lit = diffuseStepped * shadow;
                half3 finalColor;

                if (_UsePalette > 0.5)
                {
                    finalColor = albedo * lerp(_ShadowColor.rgb, _HighlightColor.rgb, lit);
                }
                else
                {
                    float3 finalLighting = diffuseStepped * mainLight.color * shadow;
                    float3 ambient = _GlobalAmbientColor.rgb;
                    finalColor = albedo * (finalLighting + ambient);
                }

                return half4(ApplyRoomVisibility(ApplyBloodStains(ApplyGlows(finalColor, input.positionWS, normalWS), input.positionWS), input.positionWS), 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
            };

            float3 _LightDirection;

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.positionHCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, _LightDirection));
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 normalWS    : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 normal = normalize(input.normalWS);
                // Same encoding as ToonLit.shader. Alpha 0 = outlined.
                // Change to 1.0 for a no-outline variant (like ToonLitNoOutline).
                return half4(normal * 0.5 + 0.5, 0.0);
            }
            ENDHLSL
        }
    }
}
