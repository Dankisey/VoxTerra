using _Project.Code.Shared.Combat;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    /// <summary>Натяжение лука, одинаковая у сервера и предсказания владельца.</summary>
    public static class BowDraw
    {
        /// <summary>Сколько тиков действие провело в натяжении, не больше полного натяжения.</summary>
        public static uint DrawTicks(BowWeaponDefinition bow, uint startedAtTick, uint tick)
        {
            bool hasNotStartedDrawing = bow == null || tick <= startedAtTick;

            if (hasNotStartedDrawing)
                return 0u;

            uint elapsed = tick - startedAtTick;
            uint maximum = (uint)math.max(0, bow.MaxDrawTicks);

            return math.min(elapsed, maximum);
        }

        /// <summary>Натяжение от минимально допустимого (0) до полного (1).</summary>
        public static float Charge01(BowWeaponDefinition bow, uint startedAtTick, uint tick)
        {
            if (bow == null)
                return 0f;

            uint drawn = DrawTicks(bow, startedAtTick, tick);
            uint minimum = (uint)math.max(0, bow.MinDrawTicks);
            uint maximum = (uint)math.max(bow.MinDrawTicks, bow.MaxDrawTicks);
            bool hasNoChargeRange = drawn <= minimum || maximum == minimum;

            if (hasNoChargeRange)
                return drawn >= maximum ? 1f : 0f;

            return math.saturate((drawn - minimum) / (float)(maximum - minimum));
        }

        public static bool IsReleasedEarly(BowWeaponDefinition bow, uint startedAtTick, uint tick)
        {
            if (bow == null)
                return true;

            uint drawn = DrawTicks(bow, startedAtTick, tick);
            uint minimum = (uint)math.max(0, bow.MinDrawTicks);

            return drawn < minimum;
        }

        public static float Speed(BowWeaponDefinition bow, uint startedAtTick, uint tick)
        {
            if (bow == null)
                return 0f;

            float charge = Charge01(bow, startedAtTick, tick);

            return math.lerp(bow.MinSpeed, bow.MaxSpeed, charge);
        }

        public static float DamageMultiplier(BowWeaponDefinition bow, uint startedAtTick, uint tick)
        {
            if (bow == null)
                return 0f;

            float charge = Charge01(bow, startedAtTick, tick);

            return math.lerp(bow.MinDamageMultiplier, bow.MaxDamageMultiplier, charge);
        }
    }
}
