using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    /// <summary>Плывёт ли тело и его вертикальная скорость в воде — общие для шага игрока и мобов.</summary>
    /// <remarks>
    /// Состояние выводится из глубины каждый тик и нигде не хранится. В воде гравитации нет:
    /// тело всплывает к глубине покоя, пробел поднимает, нырок опускает. Падение в воду гасится сразу —
    /// иначе с разбега тело уходило бы на дно на несколько метров.
    /// </remarks>
    public static class SwimStep
    {
        /// <summary>Насколько глубже покоя тело ещё считается у поверхности: всплытие доводит ровно до неё, но не точнее float.</summary>
        private const float SURFACE_TOLERANCE = 0.01f;

        /// <returns><c>false</c> и без настроек плавания: тогда глубокую воду проходят по дну.</returns>
        public static bool IsSwimming(SwimSettings settings, float waterDepth, float bodyHeight)
        {
            return settings != null && waterDepth > bodyHeight * settings.SwimDepthShare;
        }

        /// <summary>Тело всплыло к глубине покоя: отсюда выпрыгивают из воды и всходят на берег.</summary>
        public static bool IsAtSurface(SwimSettings settings, float waterDepth, float bodyHeight)
        {
            return waterDepth <= FloatDepthOf(settings, bodyHeight) + SURFACE_TOLERANCE;
        }

        /// <param name="wantsRise">Пробел: вверх, пока не у поверхности; у поверхности им прыгают.</param>
        /// <param name="wantsDive">Нырок: вниз.</param>
        public static float VerticalSpeedOf(
            float verticalSpeed,
            float waterDepth,
            float bodyHeight,
            bool wantsRise,
            bool wantsDive,
            SwimSettings settings
        )
        {
            bool isRising = wantsRise && wantsDive == false && IsAtSurface(settings, waterDepth, bodyHeight) == false;
            bool isDiving = wantsDive && wantsRise == false;

            if (isRising)
                return settings.RiseSpeed;

            if (isDiving)
                return -settings.DiveSpeed;

            float slowedSpeed = math.clamp(verticalSpeed, -settings.DiveSpeed, settings.RiseSpeed);
            float distanceUp = waterDepth - FloatDepthOf(settings, bodyHeight);

            return HeightSeeker.SpeedToward(distanceUp, slowedSpeed, settings.RiseSpeed, settings.BuoyancyAcceleration);
        }

        private static float FloatDepthOf(SwimSettings settings, float bodyHeight)
        {
            return bodyHeight * settings.FloatDepthShare;
        }
    }
}
