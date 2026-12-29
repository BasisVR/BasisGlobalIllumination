#ifndef BASIS_GLOBAL_ILLUMINATION_DRAWN_LIGHT_INCLUDED
#define BASIS_GLOBAL_ILLUMINATION_DRAWN_LIGHT_INCLUDED

#include "./BasisGlobalIlluminationDepth.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

TEXTURE2D_X(_BasisGINormals);
float4 _BasisGIDrawnTexelSize;
float _BasisGIDrawnNormals;
float _BasisGILightmapMaskForce;

struct DrawnAttributes
{
    float4 positionOS : POSITION;
    float3 normalOS : NORMAL;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct DrawnVaryings
{
    float4 positionCS : SV_POSITION;
    float3 normalWS : TEXCOORD0;
    float3 positionWS : TEXCOORD1;
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

DrawnVaryings DrawnVert(DrawnAttributes input)
{
    DrawnVaryings output = (DrawnVaryings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
    output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
    output.positionCS = TransformWorldToHClip(output.positionWS);
    output.normalWS = TransformObjectToWorldNormal(input.normalOS);
    return output;
}

/// The light a surface's own draw took from its probe or the world's ambient, before its colour, and in alpha one for a surface that
/// receives and zero for a lightmapped one. Cleared to no light and one: what this does not draw is lit as if the pass did not exist.
float4 DrawnFrag(DrawnVaryings input, bool front : SV_IsFrontFace) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    float2 uv = input.positionCS.xy * _BasisGIDrawnTexelSize.xy;
    float sceneEye = BasisGISampleEyeDepth(uv);
    float fragmentEye = BasisGILinearEyeDepth(input.positionCS.z, uv);
    if (abs(fragmentEye - sceneEye) > sceneEye * 0.002 + 0.003 + fwidth(fragmentEye)) { discard; }
    if (_BasisGILightmapMaskForce >= 0.0) { return float4(0.0, 0.0, 0.0, saturate(_BasisGILightmapMaskForce)); }
#if defined(LIGHTMAP_ON)
    return 0.0;
#else
    float3 normal = input.normalWS * (front ? 1.0 : -1.0);
    if (_BasisGIDrawnNormals > 0.5)
    {
        float3 shaded = SAMPLE_TEXTURE2D_X_LOD(_BasisGINormals, sampler_PointClamp, UnityStereoTransformScreenSpaceTex(uv), 0).xyz;
        if (dot(shaded, shaded) > 1e-6) { normal = shaded; }
    }
    normal = SafeNormalize(normal);
#if defined(PROBE_VOLUMES_L1) || defined(PROBE_VOLUMES_L2)
    float3 light = SampleProbeVolumePixel(half3(0.0, 0.0, 0.0), GetAbsolutePositionWS(input.positionWS), normal, GetWorldSpaceNormalizeViewDir(input.positionWS), input.positionCS.xy);
#else
    float3 light = SHEvalLinearL0L1(normal, unity_SHAr, unity_SHAg, unity_SHAb) + SHEvalLinearL2(normal, unity_SHBr, unity_SHBg, unity_SHBb, unity_SHC);
#endif
    return float4(max(light, 0.0), 1.0);
#endif
}

#endif
