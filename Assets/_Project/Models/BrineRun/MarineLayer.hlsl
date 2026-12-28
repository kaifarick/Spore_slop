// Coastal daylight in linear colour. The sky, the sea and distant cliffs share one sun.
#ifndef SPORESLOP_SEA_AIR
#define SPORESLOP_SEA_AIR
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
TEXTURE2D(_Chop);
SAMPLER(sampler_Chop);

float3 Chop(float2 uv)
{
    return SAMPLE_TEXTURE2D(_Chop, sampler_Chop, uv).rgb;
}

half3 Horizon(float facing)
{
    return lerp(half3(.52,.70,.79), half3(1.05,.826,.571), pow(saturate(facing), 3.0));
}

half3 MarineLayer(half3 col, float3 viewRay, float distance, float height)
{
    float facing = dot(viewRay, _MainLightPosition.xyz);
    float haze = exp2(-max(0,distance - 3) * .020);
    // Cold slate in the middle distance, then a pale layer of sea spray at the waterline.
    half3 air = lerp(half3(.149,.298,.387), Horizon(facing),
        saturate(.12 + .0033 * distance - .0065 * height + .17 * max(facing,0)));
    return lerp(air, col, haze);
}
#endif
