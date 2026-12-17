#ifndef IF_RIPPLE_INCLUDED
#define IF_RIPPLE_INCLUDED

#include "IF_Common.hlsl"

float IF_RippleAmplitude(float radius, float amplitudeAtMax, float falloff)
{
    float fadeFromCenter = smoothstep(0.0, 0.06, radius);
    return lerp(1.0, amplitudeAtMax, pow(saturate(radius), falloff)) * fadeFromCenter;
}

float IF_RippleHeight(float s, float radius, float width, float amplitude)
{
    return IF_Gauss((s - radius) / width) * amplitude;
}

float IF_RippleSlope(float s, float radius, float width, float amplitude)
{
    float x = (s - radius) / width;
    return (-2.0 * x * IF_Gauss(x)) / 0.8578 * amplitude;
}

float IF_Unveil(float s, float radius, float width)
{
    return 1.0 - smoothstep(radius - width, radius + width, s);
}

#endif
