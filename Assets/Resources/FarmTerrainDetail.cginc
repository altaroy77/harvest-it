#ifndef HARVEST_FARM_TERRAIN_DETAIL
#define HARVEST_FARM_TERRAIN_DETAIL

sampler2D _GroundDetail;

float TerrainHash(float2 p)
{
    float3 v = frac(float3(p.xyx) * .1031);
    v += dot(v, v.yzx + 33.33);
    return frac((v.x + v.y) * v.z);
}

float TerrainNoise(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3 - 2 * f);
    float value = lerp(lerp(TerrainHash(i), TerrainHash(i + float2(1,0)), f.x),
        lerp(TerrainHash(i + float2(0,1)), TerrainHash(i + float2(1,1)), f.x), f.y);
    return lerp(value, .5, saturate(max(length(ddx(p)), length(ddy(p))) - .35));
}

float4 GroundSurface(float2 p,float variation)
{
    float2 rotated = float2(dot(p,float2(.8,.6)),dot(p,float2(-.6,.8)));
    float4 a = tex2D(_GroundDetail,p*.49);
    float4 b = tex2D(_GroundDetail,rotated*.405 + float2(.27,.58));
    return lerp(a,b,smoothstep(.22,.78,variation));
}

#endif
