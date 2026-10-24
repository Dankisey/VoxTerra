

#ifndef VOXTERRA_CHARACTER_GHOST_INCLUDED
#define VOXTERRA_CHARACTER_GHOST_INCLUDED

#define VOXTERRA_GHOST_MAX_CUT 0.62

float VoxTerraGhostNoise(float2 pixel)
{
    return frac(52.9829189 * frac(dot(pixel, float2(0.06711056, 0.00583715))));
}

void ClipByGhost(float2 pixel, half ghost)
{
    if (ghost <= 0.0)
        return;

    clip(VoxTerraGhostNoise(pixel) - ghost * VOXTERRA_GHOST_MAX_CUT);
}

half3 GrayedByGhost(half3 color, half ghost)
{
    half gray = dot(color, half3(0.299, 0.587, 0.114));

    return lerp(color, half3(gray, gray, gray), ghost);
}

#endif
