#ifndef IF_GRAVITY_INCLUDED
#define IF_GRAVITY_INCLUDED

float IF_GravityWell(float s)
{
    float t = saturate(s);
    float k = 1.0 - t * t;
    return 3.494 * t * k * k;
}

#endif
