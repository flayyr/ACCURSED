#ifndef ILLUSION_FIELD_INCLUDED
#define ILLUSION_FIELD_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "IF_Common.hlsl"
#include "IF_Ripple.hlsl"
#include "IF_Gravity.hlsl"
#include "IF_Grayscale.hlsl"
#include "IF_Smear.hlsl"

TEXTURE2D(_CameraSortingLayerTexture);
SAMPLER(sampler_CameraSortingLayerTexture);

TEXTURE2D(_MainTex);
SAMPLER(sampler_MainTex);

CBUFFER_START(UnityPerMaterial)
    float4 _MainTex_ST;

    float _RippleWidth;
    float _RippleStrength;
    float _RippleAmplitudeAtMax;
    float _RippleFalloff;
    float _RippleHighlight;
    float _RippleShadow;
    float _RippleCastShadow;
    float _RippleCastDistance;

    float4 _LightDirection;
    float4 _HighlightColor;
    float4 _ShadowColor;

    float _GravityStrength;

    float _GrayAmount;
    float4 _GrayTint;
    float _GrayContrast;
    float _GrayLag;
    float _GraySoftness;

    float _BandWidth;
    float _BandSoftness;
    float _SmearAngle;
    float _SmearStreaks;
    float _SmearStreakDetail;
    float _SmearDrift;
    float _ChromaStrength;
    float _ChromaShimmer;

    float4 _DebugColor;
    float _DebugThickness;

    float _EdgeRadius;
    float _WorldRadius;
    float _Radius;
    float _Active;
    float _UseGravity;
    float _UseGrayscale;
    float _UseChroma;
    float _Seed;
    float _ShowDebug;
CBUFFER_END

struct Attributes
{
    float4 positionOS : POSITION;
    float2 uv : TEXCOORD0;
    float4 color : COLOR;
};

struct Varyings
{
    float4 positionHCS : SV_POSITION;
    float2 uv : TEXCOORD0;
    float4 screenPos : TEXCOORD1;
    float4 color : COLOR;
};

Varyings IllusionFieldVert(Attributes input)
{
    Varyings output;
    output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
    output.uv = input.uv;
    output.screenPos = ComputeScreenPos(output.positionHCS);
    output.color = input.color;
    return output;
}

half4 IllusionFieldFrag(Varyings input) : SV_Target
{
    float2 p = input.uv * 2.0 - 1.0;
    float r = max(length(p), 1e-4);
    float2 n = p / r;
    float s = r / _EdgeRadius;
    float2 l = normalize(_LightDirection.xy + float2(1e-5, 0.0));

    float amplitude = IF_RippleAmplitude(_Radius, _RippleAmplitudeAtMax, _RippleFalloff) * _Active;
    float rippleSlope = IF_RippleSlope(s, _Radius, _RippleWidth, amplitude);
    float rippleHeight = IF_RippleHeight(s, _Radius, _RippleWidth, amplitude);
    float unveil = IF_Unveil(s, _Radius, _RippleWidth) * _Active;

    float gravity = _UseGravity * _GravityStrength * IF_GravityWell(s) * unveil;
    float2 offset = n * (rippleSlope * _RippleStrength + gravity);

    float2 viewSize = max(unity_OrthoParams.xy * 2.0, 1e-4);
    float2 screenUV = input.screenPos.xy / input.screenPos.w + offset / viewSize;

    float grayEdge = max(_Radius - _GrayLag, 0.0);
    float grow = smoothstep(0.0, 0.1, _Radius) * _Active;

    float streak = IF_StreakLength(n, _SmearStreaks, _SmearStreakDetail, _SmearDrift, _Seed, _Time.y);
    float smear;
    float chroma;
    IF_SmearProfile(s, grayEdge, _GraySoftness, _BandWidth * grow * streak, _BandSoftness, smear, chroma);
    smear *= grow * _UseChroma;
    chroma *= grow * _UseChroma;

    half3 color;
    if (smear + chroma > 0.001)
    {
        float2 worldOffset = p * (_WorldRadius / _EdgeRadius);
        float worldDistance = max(length(worldOffset), 1e-3);
        float shimmer = 1.0 - _ChromaShimmer + _ChromaShimmer * IF_Noise(n * 9.0 + _Seed + _Time.y * 1.3);
        float smearAngle = radians(_SmearAngle) * smear;
        float chromaAngle = _ChromaStrength * chroma * shimmer / worldDistance;
        color = IF_SampleSmear(TEXTURE2D_ARGS(_CameraSortingLayerTexture, sampler_CameraSortingLayerTexture), screenUV, worldOffset, viewSize, smearAngle, chromaAngle);
    }
    else
    {
        color = SAMPLE_TEXTURE2D(_CameraSortingLayerTexture, sampler_CameraSortingLayerTexture, screenUV).rgb;
    }

    if (_UseGrayscale > 0.5)
    {
        float grayMask = IF_GrayscaleMask(s, grayEdge, _GraySoftness) * _Active;
        color = IF_Grayscale(color, _GrayAmount * grayMask, _GrayTint.rgb, _GrayContrast);
    }

    float lit = -dot(n, l) * rippleSlope;
    float2 castPoint = p + l * _RippleCastDistance * _EdgeRadius;
    float cast = IF_RippleHeight(length(castPoint) / _EdgeRadius, _Radius, _RippleWidth, amplitude) * (1.0 - saturate(rippleHeight));

    color = lerp(color, _ShadowColor.rgb, saturate(_ShadowColor.a * (_RippleCastShadow * cast + _RippleShadow * saturate(-lit))));
    color = lerp(color, _HighlightColor.rgb, saturate(_HighlightColor.a * _RippleHighlight * saturate(lit)));

    float debugRing = 1.0 - smoothstep(_DebugThickness * 0.5, _DebugThickness, abs(s - 1.0));
    color = lerp(color, _DebugColor.rgb, _DebugColor.a * debugRing * _ShowDebug);

    float quadEdge = 1.0 / _EdgeRadius;
    float mask = 1.0 - smoothstep(quadEdge * 0.94, quadEdge, s);

    return half4(color, mask * input.color.a);
}

#endif
