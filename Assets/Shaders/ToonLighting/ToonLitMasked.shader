Shader "Custom/ToonLitMasked"
{
    // Same lighting as Custom/ToonLitTextured, but the albedo is built from colour masks, so every
    // region (cloth, leather, metal, skin...) gets its own swatch. The mask layout and the property
    // names follow Polytope Studio's armor shader, so a material keeps its textures and colours
    // when switched over to this one.
    Properties
    {
        [Header(Cloth)]
        _CLOTH1COLOR ("Cloth 1", Color) = (0.5, 0.5, 0.5, 1)
        _CLOTH2COLOR ("Cloth 2", Color) = (0.5, 0.5, 0.5, 1)
        _CLOTH3COLOR ("Cloth 3", Color) = (0.5, 0.5, 0.5, 1)
        _COATOFARMSCOLOR ("Coat Of Arms", Color) = (0.5, 0.5, 0.5, 1)

        [Header(Leather)]
        _LEATHER1COLOR ("Leather 1", Color) = (0.4, 0.3, 0.2, 1)
        _LEATHER2COLOR ("Leather 2", Color) = (0.4, 0.3, 0.2, 1)
        _LEATHER3COLOR ("Leather 3", Color) = (0.4, 0.3, 0.2, 1)

        [Header(Metal)]
        _METAL1COLOR ("Metal 1", Color) = (0.5, 0.5, 0.5, 1)
        _METAL2COLOR ("Metal 2", Color) = (0.5, 0.5, 0.5, 1)
        _METAL3COLOR ("Metal 3", Color) = (0.5, 0.5, 0.5, 1)

        [Header(Feathers and gems)]
        _FEATHERS1COLOR ("Feathers 1", Color) = (0.5, 0.5, 0.5, 1)
        _FEATHERS2COLOR ("Feathers 2", Color) = (0.5, 0.5, 0.5, 1)
        _FEATHERS3COLOR ("Feathers 3", Color) = (0.5, 0.5, 0.5, 1)
        _GEMS1COLOR ("Gems 1", Color) = (0.5, 0.5, 0.5, 1)
        _GEMS2COLOR ("Gems 2", Color) = (0.5, 0.5, 0.5, 1)
        _GEMS3COLOR ("Gems 3", Color) = (0.5, 0.5, 0.5, 1)

        [Header(Body)]
        _SKINCOLOR ("Skin", Color) = (1, 0.7, 0.4, 1)
        _HAIRCOLOR ("Hair", Color) = (0.15, 0.1, 0.05, 1)
        _EYESCOLOR ("Eyes", Color) = (0.1, 0.1, 0.3, 1)
        _SCLERACOLOR ("Eye Whites", Color) = (0.9, 0.85, 0.85, 1)
        _LIPSCOLOR ("Lips", Color) = (0.8, 0.35, 0.3, 1)
        _SCARSCOLOR ("Scars", Color) = (0.85, 0.5, 0.4, 1)

        [Header(Textures)]
        [NoScaleOffset] _Texture2 ("Base Shading", 2D) = "white" {}
        [NoScaleOffset] _Texture0 ("Mask: Skin Hair Eyes", 2D) = "white" {}
        [NoScaleOffset] _Texture1 ("Mask: Sclera Lips Scars", 2D) = "white" {}
        [NoScaleOffset] _Texture6 ("Mask: Metal", 2D) = "white" {}
        [NoScaleOffset] _Texture3 ("Mask: Leather", 2D) = "white" {}
        [NoScaleOffset] _Texture5 ("Mask: Cloth", 2D) = "white" {}
        [NoScaleOffset] _Texture4 ("Mask: Feathers", 2D) = "white" {}
        [NoScaleOffset] _Texture7 ("Mask: Gems", 2D) = "white" {}
        [NoScaleOffset] _COATOFARMSMASK ("Mask: Coat Of Arms", 2D) = "black" {}

        [Header(Toon lighting)]
        _Cuts ("Cuts", Range(1, 8)) = 3
        _Steepness ("Steepness", Range(1, 8)) = 1.0
        _Wrap ("Wrap", Range(-2.0, 2.0)) = 0.0
        _ThresholdGradientSize ("Threshold Gradient Size", Range(0.0, 1.0)) = 0.2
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
            half4 _CLOTH1COLOR;
            half4 _CLOTH2COLOR;
            half4 _CLOTH3COLOR;
            half4 _COATOFARMSCOLOR;
            half4 _LEATHER1COLOR;
            half4 _LEATHER2COLOR;
            half4 _LEATHER3COLOR;
            half4 _METAL1COLOR;
            half4 _METAL2COLOR;
            half4 _METAL3COLOR;
            half4 _FEATHERS1COLOR;
            half4 _FEATHERS2COLOR;
            half4 _FEATHERS3COLOR;
            half4 _GEMS1COLOR;
            half4 _GEMS2COLOR;
            half4 _GEMS3COLOR;
            half4 _SKINCOLOR;
            half4 _HAIRCOLOR;
            half4 _EYESCOLOR;
            half4 _SCLERACOLOR;
            half4 _LIPSCOLOR;
            half4 _SCARSCOLOR;

            float _Cuts;
            float _Steepness;
            float _Wrap;
            float _ThresholdGradientSize;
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
            #include "Assets/Shaders/ToonLighting/GlowLights.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                float2 uv1        : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS  : TEXCOORD0;
                float3 normalWS    : TEXCOORD1;
                float4 uv          : TEXCOORD2; // xy = main UVs, zw = coat of arms UVs
            };

            // Point sampling: no bleeding between mask regions, crisp for pixel art.
            SamplerState sampler_point_repeat;

            TEXTURE2D(_Texture0);
            TEXTURE2D(_Texture1);
            TEXTURE2D(_Texture2);
            TEXTURE2D(_Texture3);
            TEXTURE2D(_Texture4);
            TEXTURE2D(_Texture5);
            TEXTURE2D(_Texture6);
            TEXTURE2D(_Texture7);
            TEXTURE2D(_COATOFARMSMASK);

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

            // A mask channel marks its region where it is (nearly) black.
            half3 ApplyRegion(half3 current, half3 base, half4 regionColor, half maskChannel)
            {
                const half maskCutoff = 0.0577; // 0.1 / sqrt(3), matching the source shader
                return maskChannel <= maskCutoff ? base * regionColor.rgb : current;
            }

            half3 BuildAlbedo(float2 uv, float2 coatUv)
            {
                half3 base = SAMPLE_TEXTURE2D(_Texture2, sampler_point_repeat, uv).rgb;
                half3 skin = SAMPLE_TEXTURE2D(_Texture0, sampler_point_repeat, uv).rgb;
                half3 face = SAMPLE_TEXTURE2D(_Texture1, sampler_point_repeat, uv).rgb;
                half3 leather = SAMPLE_TEXTURE2D(_Texture3, sampler_point_repeat, uv).rgb;
                half3 feathers = SAMPLE_TEXTURE2D(_Texture4, sampler_point_repeat, uv).rgb;
                half3 cloth = SAMPLE_TEXTURE2D(_Texture5, sampler_point_repeat, uv).rgb;
                half3 metal = SAMPLE_TEXTURE2D(_Texture6, sampler_point_repeat, uv).rgb;
                half3 gems = SAMPLE_TEXTURE2D(_Texture7, sampler_point_repeat, uv).rgb;

                // Order matters: later regions win where masks overlap.
                half3 color = 0;
                color = ApplyRegion(color, base, _GEMS3COLOR, gems.b);
                color = ApplyRegion(color, base, _GEMS2COLOR, gems.g);
                color = ApplyRegion(color, base, _GEMS1COLOR, gems.r);
                color = ApplyRegion(color, base, _FEATHERS3COLOR, feathers.b);
                color = ApplyRegion(color, base, _FEATHERS2COLOR, feathers.g);
                color = ApplyRegion(color, base, _FEATHERS1COLOR, feathers.r);
                color = ApplyRegion(color, base, _CLOTH3COLOR, cloth.b);
                color = ApplyRegion(color, base, _CLOTH2COLOR, cloth.g);
                color = ApplyRegion(color, base, _CLOTH1COLOR, cloth.r);
                color = ApplyRegion(color, base, _LEATHER3COLOR, leather.b);
                color = ApplyRegion(color, base, _LEATHER2COLOR, leather.g);
                color = ApplyRegion(color, base, _LEATHER1COLOR, leather.r);
                color = ApplyRegion(color, base, _METAL3COLOR, metal.b);
                color = ApplyRegion(color, base, _METAL2COLOR, metal.g);
                color = ApplyRegion(color, base, _METAL1COLOR, metal.r);
                color = ApplyRegion(color, base, _SCARSCOLOR, face.b);
                color = ApplyRegion(color, base, _LIPSCOLOR, face.g);
                color = ApplyRegion(color, base, _SCLERACOLOR, face.r);
                color = ApplyRegion(color, base, _EYESCOLOR, skin.b);
                color = ApplyRegion(color, base, _HAIRCOLOR, skin.g);
                color = ApplyRegion(color, base, _SKINCOLOR, skin.r);

                half coat = SAMPLE_TEXTURE2D(_COATOFARMSMASK, sampler_point_repeat, coatUv).a;
                half inverse = 1.0 - coat;
                half3 coatColor = lerp(_COATOFARMSCOLOR.rgb, inverse.xxx, saturate(2.0 * inverse - 1.6));
                return lerp(color, coatColor, coat);
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionHCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = float4(input.uv, input.uv1);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half3 albedo = BuildAlbedo(input.uv.xy, input.uv.zw);

                float3 normalWS = normalize(input.normalWS);
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                float diffuseAmount = dot(normalWS, mainLight.direction) + _Wrap;
                diffuseAmount *= _Steepness;

                float cloudLight = GetCloudNoise(input.positionWS);
                diffuseAmount = min(diffuseAmount, cloudLight);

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
                float3 lighting = diffuseStepped * mainLight.color * shadow;
                half3 finalColor = albedo * (lighting + _GlobalAmbientColor.rgb);

                return half4(ApplyRoomVisibility(ApplyGlows(finalColor, input.positionWS, normalWS), input.positionWS), 1.0);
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
                return half4(normal * 0.5 + 0.5, 0.0);
            }
            ENDHLSL
        }
    }
}
