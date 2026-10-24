using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Ability.Systems;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    public sealed class ProjectileLaunchCreator
    {
        private const float MIN_AIM_DISTANCE_SQUARED = 0.01f;
        private const float MIN_AIM_FORWARD_DOT = 0.1f;
        private readonly float3 _forward = new float3(0f, 0f, 1f);
        private readonly AbilityAimCalculator _abilityAimCalculator;
        private readonly ChargedShots _chargedShots;
        private readonly LookDirection _lookDirection;
        private readonly ProjectileAim _projectileAim;
        private readonly ProjectileLaunchPoint _projectileLaunchPoint;
        public ProjectileLaunchCreator(
            ChargedShots chargedShotsDependency,
            LookDirection lookDirectionDependency,
            ProjectileAim projectileAimDependency,
            ProjectileLaunchPoint projectileLaunchPointDependency,
            AbilityAimCalculator abilityAimCalculatorDependency
        )
        {
            _abilityAimCalculator = abilityAimCalculatorDependency;
            _chargedShots = chargedShotsDependency;
            _lookDirection = lookDirectionDependency;
            _projectileAim = projectileAimDependency;
            _projectileLaunchPoint = projectileLaunchPointDependency;
        }

        public ProjectileLaunch FromBody(
            IWorld world,
            ProjectileDefinition projectile,
            float3 feet,
            float bodyHeight,
            float3 aimPoint,
            float3 aimDirection,
            float speed
        )
        {
            float3 chest = _projectileLaunchPoint.AtChestOf(feet, bodyHeight);
            float3 forward = AimForwardOf(chest, aimPoint, aimDirection);
            float3 position = _projectileLaunchPoint.Of(world, projectile, feet, bodyHeight, forward);
            return Toward(position, aimPoint, forward, speed);
        }

        public ProjectileLaunch Toward(float3 position, float3 aimPoint, float3 aimDirection, float speed)
        {
            float3 direction = math.normalizesafe(aimDirection, _forward);
            bool isAimPointUsable = IsAimPointUsable(position, aimPoint, direction);
            float3 flight = isAimPointUsable ? math.normalize(aimPoint - position) : direction;
            return new ProjectileLaunch(position, flight * speed);
        }

        public ProjectileLaunch OfChargedShot(
            IWorld world,
            CombatAimParams aim,
            ChargedShotCombatEffectData shot,
            float charge,
            float3 shooterFeet,
            float shooterHeight,
            InputCommand releaseInput
        )
        {
            ProjectileDefinition projectile = shot.Projectile;
            float speed = _chargedShots.SpeedOf(shot, charge);
            float lifetimeDistance = speed * projectile.LifetimeTicks * SimulationTime.TICK_DELTA;
            float3 aimPoint = _projectileAim.PointOf(world, aim, shooterFeet, releaseInput, lifetimeDistance);
            float3 aimDirection = _lookDirection.Of(releaseInput.Yaw, releaseInput.Pitch);
            return FromBody(world, projectile, shooterFeet, shooterHeight, aimPoint, aimDirection, speed);
        }

        public bool TryOfAction(
            IWorld world,
            CombatAimParams aim,
            CombatTargetingData targeting,
            ProjectileDefinition projectile,
            float3 casterFeet,
            float casterHeight,
            float lockedYaw,
            InputCommand command,
            out ProjectileLaunch launch
        )
        {
            launch = default(ProjectileLaunch);
            bool hasAim = _abilityAimCalculator.TryAimOf(world, aim, targeting, casterFeet, lockedYaw, command, out AbilityAim abilityAim);
            if (hasAim == false)
                return false;
            launch = FromBody(world, projectile, casterFeet, casterHeight, abilityAim.Point, abilityAim.Direction, projectile.Speed);
            return true;
        }

        public float3 AimForwardOf(float3 chest, float3 aimPoint, float3 aimDirection)
        {
            float3 direction = math.normalizesafe(aimDirection, _forward);
            bool isAimPointUsable = IsAimPointUsable(chest, aimPoint, direction);
            return isAimPointUsable ? math.normalize(aimPoint - chest) : direction;
        }

        private bool IsAimPointUsable(float3 from, float3 aimPoint, float3 direction)
        {
            float3 offset = aimPoint - from;
            float length = math.length(offset);
            bool isAimPointTooClose = length * length <= MIN_AIM_DISTANCE_SQUARED;
            if (isAimPointTooClose)
                return false;
            bool isAimPointAhead = math.dot(offset / length, direction) >= MIN_AIM_FORWARD_DOT;
            return isAimPointAhead;
        }
    }
}
