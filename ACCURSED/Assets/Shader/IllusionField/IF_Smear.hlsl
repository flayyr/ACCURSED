#ifndef IF_SMEAR_INCLUDED
#define IF_SMEAR_INCLUDED

#include "IF_Common.hlsl"

#define IF_SMEAR_SAMPLES 8

float2 IF_RotateVector(float2 v, float angle)
{
    float s = sin(angle);
    float c = cos(angle);
    return float2(c * v.x - s * v.y, s * v.x + c * v.y);
}

float IF_StreakLength(float2 direction, float irregularity, float detail, float drift, float seed, float time)
{
    float2 d = IF_RotateVector(direction, time * drift);
    float a = IF_Noise(d * detail + seed);
    float b = IF_Noise(d * detail * 3.1 + seed * 2.3);
    float wave = (a * 0.65 + b * 0.35) * 2.0 - 1.0;
    return max(1.0 + irregularity * wave, 0.05);
}

void IF_SmearProfile(float s, float edge, float innerSoftness, float width, float outerSoftness, out float smear, out float chroma)
{
    float x = (s - edge) / max(width, 1e-4);
    float fadeIn = smoothstep(edge - innerSoftness, edge, s);
    float soft = outerSoftness / max(width, 1e-4);
    float tail = 1.0 - smoothstep(0.0, 1.0 + soft, x);
    smear = fadeIn * tail * tail;
    chroma = fadeIn * smoothstep(0.35, 0.75, x) * (1.0 - smoothstep(0.75, 1.0 + soft, x));
}

half3 IF_SampleSmear(TEXTURE2D_PARAM(tex, samplerTex), float2 uv, float2 worldOffset, float2 viewSize, float angle, float chromaAngle)
{
    half3 sum = half3(0.0, 0.0, 0.0);

    [unroll]
    for (int i = 0; i < IF_SMEAR_SAMPLES; i++)
    {
        float t = i / (float)(IF_SMEAR_SAMPLES - 1);
        float a = -angle * t;
        float2 baseShift = (IF_RotateVector(worldOffset, a) - worldOffset) / viewSize;
        float2 redShift = (IF_RotateVector(worldOffset, a - chromaAngle) - worldOffset) / viewSize;
        float2 blueShift = (IF_RotateVector(worldOffset, a + chromaAngle) - worldOffset) / viewSize;
        sum.r += SAMPLE_TEXTURE2D(tex, samplerTex, uv + redShift).r;
        sum.g += SAMPLE_TEXTURE2D(tex, samplerTex, uv + baseShift).g;
        sum.b += SAMPLE_TEXTURE2D(tex, samplerTex, uv + blueShift).b;
    }

    return sum / IF_SMEAR_SAMPLES;
}

#endif
