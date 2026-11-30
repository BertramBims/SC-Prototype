// A flat, see-through shape drawn on top of everything, for guards sensed behind walls and roofs.
Shader "Custom/GuardSilhouette"
{
    Properties
    {
        _Color ("Colour", Color) = (0.95, 0.45, 0.2, 0.6)
    }

    SubShader
    {
        // Queue 2455: after the scenery and the grass (2450), but before the player's material (2460),
        // so a silhouette shows over both and never paints over the player.
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Geometry+455" }

        Pass
        {
            Name "Silhouette"
            Tags { "LightMode" = "UniversalForward" }

            // ZTest Always ignores what is in front, which is what lets it show through walls.
            ZTest Always
            ZWrite Off
            Cull Back
            Blend SrcAlpha OneMinusSrcAlpha

            // Paint each pixel only once, so overlapping limbs and armour don't stack into blotches.
            Stencil
            {
                Ref 1
                ReadMask 1
                WriteMask 1
                Comp NotEqual
                Pass Replace
            }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return _Color;
            }
            ENDHLSL
        }
    }
}
