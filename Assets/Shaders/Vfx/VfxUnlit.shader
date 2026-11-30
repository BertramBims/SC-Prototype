// Flat, see-through colour for particles and trails. Uses the colour each particle carries.
Shader "Custom/VfxUnlit"
{
    Properties
    {
        _Color ("Tint", Color) = (1, 1, 1, 1)
        // OneMinusSrcAlpha covers what is behind; One adds light to it, for flames and embers.
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Blend With Background", Float) = 10
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }

        Pass
        {
            Name "Vfx"
            Tags { "LightMode" = "UniversalForward" }

            ZWrite Off
            Cull Off
            Blend SrcAlpha [_DstBlend]

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/Shaders/ToonLighting/RoomVisibility.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.color = input.color * _Color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // Effects in rooms you can't see are dimmed like everything else there.
                return half4(ApplyRoomVisibility(input.color.rgb, input.positionWS), input.color.a);
            }
            ENDHLSL
        }
    }
}
