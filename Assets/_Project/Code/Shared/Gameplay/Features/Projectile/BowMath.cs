using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    /// <summary>Чистая математика натяжения лука, одинаковая у сервера и предсказания владельца.</summary>
    public static class BowMath
    {
        private const float MIN_AIM_DISTANCE = 0.0001f;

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

        /// <summary>Направление от точки выпуска к точке под виртуальным прицелом.</summary>
        /// <remarks>
        /// Камера стоит у плеча и может быть сокращена вокселями; пускать стрелу просто по
        /// её forward нельзя — при боковом ракурсе она улетит мимо перекрестия. Луч строится
        /// одинаково на сервере и у владельца, а его дальность ограничена реальным временем
        /// жизни стрелы, чтобы не выбирать точку за пределами возможного полёта.
        /// </remarks>
        public static float3 DirectionFromAimRay(
            IWorld world,
            CombatAimParams aim,
            float3 feet,
            float3 launchPosition,
            InputCommand input,
            float maximumDistance)
        {
            CombatCameraPose desired = CombatCameraMath.DesiredPose(
                feet,
                input.Yaw,
                input.Pitch,
                input.CombatZoom,
                aim);
            CombatCameraPose camera = CombatCameraMath.ResolveCollision(world, desired, aim.CollisionMargin);
            CombatAimRay ray = CombatCameraMath.AimRayOf(camera);
            float distance = math.max(MIN_AIM_DISTANCE, maximumDistance);

            if (VoxelRaycast.TryFirstSolid(world, ray.Origin, ray.Direction, distance, out float wallDistance))
                distance = wallDistance;

            float3 offset = ray.Origin + ray.Direction * distance - launchPosition;
            float offsetLength = math.length(offset);

            return offsetLength > MIN_AIM_DISTANCE ? offset / offsetLength : ray.Direction;
        }
    }
}
