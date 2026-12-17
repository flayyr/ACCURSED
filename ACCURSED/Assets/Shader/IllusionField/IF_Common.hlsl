#ifndef IF_COMMON_INCLUDED
#define IF_COMMON_INCLUDED

float IF_Hash(float2 p)
{
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}

float IF_Noise(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    float2 u = f * f * (3.0 - 2.0 * f);
    float a = IF_Hash(i);
    float b = IF_Hash(i + float2(1.0, 0.0));
    float c = IF_Hash(i + float2(0.0, 1.0));
    float d = IF_Hash(i + float2(1.0, 1.0));
    return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
}

float IF_Gauss(float x)
{
    return exp(-x * x);
}

#endif
