using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    /// <summary>Откуда и с какой скоростью уходит стрела лука.</summary>
    /// <remarks>
    /// Одна формула на стрелу, которую владелец видит сразу, и на серверную: две формулы уже
    /// разводили их траектории, и показанная стрела перескакивала на другую дугу.
    /// </remarks>
    public readonly struct ArrowLaunch
    {
        public readonly float3 Position;
        public readonly float3 Velocity;

        private ArrowLaunch(float3 position, float3 velocity)
        {
            Position = position;
            Velocity = velocity;
        }

        /// <param name="shooterFeet">Ступни стрелка сразу после шага команды выпуска.</param>
        /// <param name="drawStartedAtTick">Тик, с которого тянули тетиву.</param>
        /// <param name="releaseInput">Команда, которая отпустила тетиву.</param>
        public static ArrowLaunch Of(
            IWorld world,
            CombatAimParams aim,
            BowWeaponDefinition bow,
            ProjectileDefinition arrow,
            float3 shooterFeet,
            float shooterHeight,
            uint drawStartedAtTick,
            InputCommand releaseInput
        )
        {
            float speed = BowMath.Speed(bow, drawStartedAtTick, releaseInput.ClaimedTick);
            float3 position = ProjectileLaunchPoint.AtChestOf(shooterFeet, shooterHeight);
            float lifetimeDistance = speed * arrow.LifetimeTicks * SimulationTime.TICK_DELTA;
            float sightDistance = ProjectileAim.SightDistance(speed, arrow.Gravity, lifetimeDistance);
            float3 aimPoint = ProjectileAim.PointOf(world, aim, shooterFeet, releaseInput, sightDistance);
            float3 velocity = ProjectileAim.VelocityToward(position, aimPoint, speed, arrow.Gravity);

            return new ArrowLaunch(position, velocity);
        }
    }
}
