#ifndef STILLCURSED_GLOW_LIGHTS_INCLUDED
#define STILLCURSED_GLOW_LIGHTS_INCLUDED

// Warm light from lanterns and fires, in toon-style steps.
// GlowLight (C#) fills these globals; with _GlowCount at 0 nothing changes.
#define MAX_GLOWS 24

float4 _GlowPositions[MAX_GLOWS]; // xyz = position, w = radius
float4 _GlowColors[MAX_GLOWS];    // rgb = colour times intensity
float _GlowCount;

half3 ApplyGlows(half3 color, float3 positionWS, float3 normalWS)
{
    int count = min((int)_GlowCount, MAX_GLOWS);
    half3 glow = 0;

    for (int i = 0; i < count; i++)
    {
        float3 toLight = _GlowPositions[i].xyz - positionWS;
        float distanceToLight = length(toLight);
        float reach = _GlowPositions[i].w;

        if (distanceToLight < reach)
        {
            // Four bands from the centre outwards, to match the toon look.
            float falloff = ceil((1.0 - distanceToLight / reach) * 4.0) / 4.0;
            // Surfaces turned away get little, so lanterns under the eaves don't light the roofs.
            float facing = saturate(dot(normalWS, toLight / max(distanceToLight, 0.001)) * 0.8 + 0.2);
            glow += _GlowColors[i].rgb * (falloff * falloff * facing);
        }
    }

    // Mostly brightens the surface's own colour, with a faint warm haze on very dark ones.
    return color * (1.0 + glow) + glow * 0.012;
}

#endif
