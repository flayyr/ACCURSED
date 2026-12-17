#ifndef IF_GRAYSCALE_INCLUDED
#define IF_GRAYSCALE_INCLUDED

float IF_GrayscaleMask(float s, float edge, float softness)
{
    return 1.0 - smoothstep(edge - softness, edge, s);
}

half3 IF_Grayscale(half3 color, float amount, half3 tint, float contrast)
{
    float luminance = dot(color, half3(0.2126, 0.7152, 0.0722));
    luminance = saturate((luminance - 0.5) * contrast + 0.5);
    return lerp(color, luminance * tint, amount);
}

#endif
