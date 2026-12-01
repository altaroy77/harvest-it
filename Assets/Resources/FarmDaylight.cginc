#ifndef HARVEST_FARM_DAYLIGHT
#define HARVEST_FARM_DAYLIGHT

float3 _FarmSunDirection;

half3 FarmDiffuse(half3 normal, half visibility)
{
    half skyExposure = saturate(normal.y * .57 + .43);
    half3 ambient = lerp(half3(.46,.456,.446),half3(.63,.664,.697),skyExposure);
    half sunlight = saturate(dot(normal,_FarmSunDirection)) * visibility;
    return ambient + half3(.53,.48,.41) * sunlight;
}

#endif
