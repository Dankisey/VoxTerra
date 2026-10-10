// Общая часть невидимости персонажа: её зовут три прохода CharacterVertexColor.shader —
// цветной, теневой и глубинный. Держать три копии одной формулы нельзя: разойдутся —
// и у призрака останется полная тень при дырявом теле.
#ifndef CUBEPG_CHARACTER_GHOST_INCLUDED
#define CUBEPG_CHARACTER_GHOST_INCLUDED

// Сколько пикселей выбрасывается при полной невидимости. Не единица нарочно: полностью
// пропавший персонаж не читается как «спрятался», он читается как «его нет». Игрок обязан
// видеть себя, а противник — замечать призрака, если присмотрится.
#define CUBEPG_GHOST_MAX_CUT 0.62

// Шум по экранным координатам (interleaved gradient noise). Он мелкий и без видимой сетки,
// поэтому дырки не собираются в полосы при движении камеры.
float CubePGGhostNoise(float2 pixel)
{
    return frac(52.9829189 * frac(dot(pixel, float2(0.06711056, 0.00583715))));
}

// Выбрасывает часть пикселей: так сделана прозрачность без смены очереди рендера.
void ClipByGhost(float2 pixel, half ghost)
{
    if (ghost <= 0.0)
        return;

    clip(CubePGGhostNoise(pixel) - ghost * CUBEPG_GHOST_MAX_CUT);
}

// Уводит цвет в серый: вместе с дырками это и читается как «призрак», а не как «мигает».
half3 GrayedByGhost(half3 color, half ghost)
{
    half gray = dot(color, half3(0.299, 0.587, 0.114));

    return lerp(color, half3(gray, gray, gray), ghost);
}

#endif
