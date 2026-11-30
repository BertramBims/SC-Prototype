#ifndef STILLCURSED_BLOOD_STAINS_INCLUDED
#define STILLCURSED_BLOOD_STAINS_INCLUDED

// Paints blood onto whatever lies inside one of the stain circles.
// BloodStains (C#) fills these globals; with _BloodCount at 0 nothing changes.
#define MAX_BLOOD_STAINS 96

// How far above or below a stain a surface may be and still be painted, in metres.
#define BLOOD_HEIGHT 0.45

float4 _BloodStains[MAX_BLOOD_STAINS]; // xyz = centre, w = radius
float _BloodCount;
float4 _BloodColor;                    // a = strength

half3 ApplyBloodStains(half3 color, float3 positionWS)
{
    int count = min((int)_BloodCount, MAX_BLOOD_STAINS);
    if (count == 0)
    {
        return color;
    }

    // Blocky noise on a 1/12 m grid, so the edges look splattered instead of perfectly round.
    float2 cell = floor(positionWS.xz * 12.0);
    float ragged = 0.55 + 0.7 * frac(sin(dot(cell, float2(12.9898, 78.233))) * 43758.5453);

    for (int i = 0; i < count; i++)
    {
        float3 offset = positionWS - _BloodStains[i].xyz;
        float reach = _BloodStains[i].w * ragged;

        if (abs(offset.y) < BLOOD_HEIGHT && dot(offset.xz, offset.xz) < reach * reach)
        {
            // Keep some of the surface's own light and shade.
            half light = dot(color, half3(0.2126, 0.7152, 0.0722));
            return lerp(color, _BloodColor.rgb * (0.55 + light), _BloodColor.a);
        }
    }

    return color;
}

#endif
