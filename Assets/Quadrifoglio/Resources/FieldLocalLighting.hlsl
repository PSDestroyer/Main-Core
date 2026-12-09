#ifndef QUADRIFOGLIO_FIELD_LOCAL_LIGHTING
#define QUADRIFOGLIO_FIELD_LOCAL_LIGHTING
// These two painted surfaces keep their own daylight shading. Use the URP
// light list for headlights so the lane and the vegetation receive the same pool.
float _FarmNightfall;
half3 FieldLocalLighting(float3 world, half3 normal, float4 positionCS)
{
    half3 illumination=0;
    #if defined(_ADDITIONAL_LIGHTS)
        InputData inputData=(InputData)0;
        inputData.positionWS=world;
        inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(positionCS);
        uint count=GetAdditionalLightsCount();
        LIGHT_LOOP_BEGIN(count)
            Light lamp=GetAdditionalLight(lightIndex,world,half4(1,1,1,1));
            illumination+=lamp.color*lamp.distanceAttenuation*lamp.shadowAttenuation*saturate(dot(normal,lamp.direction));
        LIGHT_LOOP_END
    #endif
    return illumination;
}
#endif
