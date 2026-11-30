#ifndef STILLCURSED_ROOM_VISIBILITY_INCLUDED
#define STILLCURSED_ROOM_VISIBILITY_INCLUDED

// Darkens and greys out whatever lies inside a room the player isn't in.
// InteriorView (C#) fills these globals; with _RoomCount at 0 nothing changes.
#define MAX_ROOMS 32

float4 _RoomMin[MAX_ROOMS]; // xyz = box corner, w = brightness
float4 _RoomMax[MAX_ROOMS]; // xyz = box corner, w = colour saturation
float _RoomCount;

half3 ApplyRoomVisibility(half3 color, float3 positionWS)
{
    int count = min((int)_RoomCount, MAX_ROOMS);
    for (int i = 0; i < count; i++)
    {
        if (all(positionWS >= _RoomMin[i].xyz) && all(positionWS <= _RoomMax[i].xyz))
        {
            half grey = dot(color, half3(0.2126, 0.7152, 0.0722));
            return lerp(grey.xxx, color, _RoomMax[i].w) * _RoomMin[i].w;
        }
    }

    return color;
}

#endif
