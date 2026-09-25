using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Net;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    /// <summary>Чистая математика натяжения лука, одинаковая у сервера и предсказания владельца.</summary>
    public static class BowMath
    {
        /// <summary>Число тиков, которое действие провело в натяжении, с жёсткой верхней границей.</summary>
        public static uint DrawTicks(BowWeaponDefinition bow, uint startedAtTick, uint tick)
        {
            if (bow == null || tick <= startedAtTick)
                return 0u;

            uint elapsed = tick - startedAtTick;
            uint maximum = (uint)math.max(0, bow.MaxDrawTicks);

            return math.min(elapsed, maximum);
        }

        /// <summary>Нормализованное натяжение от минимально допустимого до полного.</summary>
        public static float Charge01(BowWeaponDefinition bow, uint startedAtTick, uint tick)
        {
            if (bow == null)
                return 0f;

            uint drawn = DrawTicks(bow, startedAtTick, tick);
            uint minimum = (uint)math.max(0, bow.MinDrawTicks);
            uint maximum = (uint)math.max(bow.MinDrawTicks, bow.MaxDrawTicks);

            if (drawn <= minimum || maximum == minimum)
                return drawn >= maximum ? 1f : 0f;

            return math.saturate((drawn - minimum) / (float)(maximum - minimum));
        }

        public static bool IsReleasedEarly(BowWeaponDefinition bow, uint startedAtTick, uint tick)
        {
            return bow == null || DrawTicks(bow, startedAtTick, tick) < (uint)math.max(0, bow.MinDrawTicks);
        }

        public static float Speed(BowWeaponDefinition bow, uint startedAtTick, uint tick)
        {
            return bow == null ? 0f : math.lerp(bow.MinSpeed, bow.MaxSpeed, Charge01(bow, startedAtTick, tick));
        }

        public static float DamageMultiplier(BowWeaponDefinition bow, uint startedAtTick, uint tick)
        {
            return bow == null ? 0f : math.lerp(
                bow.MinDamageMultiplier,
                bow.MaxDamageMultiplier,
                Charge01(bow, startedAtTick, tick));
        }

        /// <summary>Направление выстрела из углов намерения: положительный pitch смотрит вниз.</summary>
        public static float3 AimDirection(float yaw, float pitch)
        {
            quaternion yawRotation = quaternion.RotateY(yaw);
            quaternion pitchRotation = quaternion.RotateX(pitch);

            return math.mul(yawRotation, math.mul(pitchRotation, new float3(0f, 0f, 1f)));
        }

    }
}
