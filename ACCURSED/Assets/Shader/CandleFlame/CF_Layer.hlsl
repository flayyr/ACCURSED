#ifndef CF_LAYER_INCLUDED
#define CF_LAYER_INCLUDED

#define CF_MAX_TIPS 8

struct FlameLayer
{
    float tips;
    float spread;
    float width;
    float height;
    float yOffset;
    float centerBias;
    float fan;
    float roundness;
    float tipSharpness;
    float softness;
    float flicker;
    float flickerSpeed;
    float sway;
    float swaySpeed;
    float lick;
    float lickSpeed;
};

float CF_Hash(float n)
{
    return frac(sin(n) * 43758.5453);
}

float CF_Noise1(float x)
{
    float i = floor(x);
    float f = frac(x);
    float u = f * f * (3.0 - 2.0 * f);
    return lerp(CF_Hash(i), CF_Hash(i + 1.0), u);
}

float CF_Noise2(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    float2 u = f * f * (3.0 - 2.0 * f);
    float a = CF_Hash(dot(i, float2(1.0, 57.0)));
    float b = CF_Hash(dot(i + float2(1.0, 0.0), float2(1.0, 57.0)));
    float c = CF_Hash(dot(i + float2(0.0, 1.0), float2(1.0, 57.0)));
    float d = CF_Hash(dot(i + float2(1.0, 1.0), float2(1.0, 57.0)));
    return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
}

float CF_Signed(float n)
{
    return n * 2.0 - 1.0;
}

float CF_HalfWidth(float y, FlameLayer layer)
{
    float below = saturate(-y / layer.roundness);
    float bottom = sqrt(saturate(1.0 - below * below));
    float above = saturate(y);
    float top = pow(1.0 - above, layer.tipSharpness) * (1.0 + 1.2 * above * (1.0 - above));
    return layer.width * bottom * top;
}

float CF_TongueDistance(float2 uv, FlameLayer layer, float wick, float slot, float t, float seed, float taper, out float edge)
{
    float flicker = CF_Signed(CF_Noise1(t * layer.flickerSpeed + seed));
    float height = layer.height * (1.0 - layer.centerBias * abs(slot)) * (1.0 + layer.flicker * flicker);
    height = max(height, 1e-3);

    float y = (uv.y - wick - layer.yOffset) / height;
    float lean = saturate(y);

    float x = uv.x - 0.5 - slot * layer.spread * 0.5;
    x -= slot * layer.fan * lean * height * 0.5;

    float sway = CF_Signed(CF_Noise1(t * layer.swaySpeed + seed + 31.7));
    float wave = CF_Signed(CF_Noise2(float2(y * 3.0 - t * layer.swaySpeed, seed)));
    x -= layer.width * layer.sway * pow(lean, 1.5) * (sway * 0.7 + wave * 0.5);

    float lick = CF_Signed(CF_Noise2(float2(y * 6.0 - t * layer.lickSpeed, x * 20.0 + seed)));
    float lickScale = 1.0 + layer.lick * lick * lean;
    float halfWidth = CF_HalfWidth(y, layer) * lickScale;

    float d = abs(x) / max(halfWidth, 1e-4);
    float valid = step(-layer.roundness, y) * step(y, 1.0);

    float yTop = clamp(y, 0.0, 1.0);
    float yAbove = min(yTop + 0.01, 1.0);
    float yBelow = max(yTop - 0.01, 0.0);
    float topWidth = CF_HalfWidth(yTop, layer) * lickScale;
    float slope = (CF_HalfWidth(yAbove, layer) - CF_HalfWidth(yBelow, layer)) * lickScale / max((yAbove - yBelow) * height, 1e-5);
    float topInRange = step(y, 1.0);
    float horizontal = (abs(x) - topWidth) * lerp(1.0, rsqrt(1.0 + slope * slope), topInRange);
    float vertical = max(y - 1.0, 0.0) * height;
    float topEdge = length(float2(max(horizontal, 0.0), vertical)) + min(horizontal, 0.0);

    float2 radii = float2(max(layer.width * lickScale, 1e-4), max(layer.roundness * height, 1e-4));
    float2 local = float2(abs(x), y * height);
    float k0 = length(local / radii);
    float k1 = length(local / (radii * radii));
    float bottomEdge = k0 * (k0 - 1.0) / max(k1, 1e-5);

    float signedEdge = y < 0.0 ? bottomEdge : topEdge;
    float yClamped = yTop;
    edge = signedEdge / max(1.0 - taper * saturate(yClamped), 0.05);

    return lerp(1e4, d, valid);
}

float CF_LayerCoverage(float2 uv, FlameLayer layer, float wick, float t, float seed, float taper, out float nearestEdge)
{
    float nearest = 1e4;
    nearestEdge = 1e4;
    int count = clamp((int)round(layer.tips), 1, CF_MAX_TIPS);

    [loop]
    for (int i = 0; i < CF_MAX_TIPS; i++)
    {
        if (i >= count) break;
        float slot = count > 1 ? (i / (float)(count - 1)) * 2.0 - 1.0 : 0.0;
        float tipSeed = seed + i * 7.13 + CF_Hash(seed + i) * 13.0;
        float edge;
        nearest = min(nearest, CF_TongueDistance(uv, layer, wick, slot, t, tipSeed, taper, edge));
        nearestEdge = min(nearestEdge, edge);
    }

    return 1.0 - smoothstep(1.0 - layer.softness, 1.0, nearest);
}

float CF_Outline(float edge, float width, float softness)
{
    float blur = max(fwidth(edge), softness);
    return (1.0 - smoothstep(width - blur, width, edge)) * step(0.0001, width);
}

#endif
