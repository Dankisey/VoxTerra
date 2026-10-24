using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Actions
{
    public sealed class BowAim
    {
        private const float FULL_CHARGE = 1f;
        private const float MIN_HORIZONTAL_SPEED = 0.0001f;
        private const float MIN_DIRECTION_SQUARED = 0.000001f;
        private readonly ActionCharge _actionCharge;
        private readonly BowMotion _bowMotion;
        private readonly ChargedShots _chargedShots;
        private readonly ProjectileAim _projectileAim;
        private readonly ProjectileLaunchCreator _projectileLaunchCreator;
        private readonly ProjectileLaunchPoint _projectileLaunchPoint;

        public BowAim(
            ActionCharge actionChargeDependency,
            BowMotion bowMotionDependency,
            ChargedShots chargedShotsDependency,
            ProjectileAim projectileAimDependency,
            ProjectileLaunchCreator projectileLaunchCreatorDependency,
            ProjectileLaunchPoint projectileLaunchPointDependency
        )
        {
            _actionCharge = actionChargeDependency;
            _bowMotion = bowMotionDependency;
            _chargedShots = chargedShotsDependency;
            _projectileAim = projectileAimDependency;
            _projectileLaunchCreator = projectileLaunchCreatorDependency;
            _projectileLaunchPoint = projectileLaunchPointDependency;
        }

        public bool TryGetShotPoint(
            IWorld world,
            CombatAimParams aim,
            CombatActionDefinition shotAction,
            CombatActionState action,
            float3 feet,
            InputCommand command,
            out float3 point,
            out ProjectileDefinition projectile
        )
        {
            point = float3.zero;
            projectile = null;

            ChargedShotCombatEffectData shot = ChargedShotOf(shotAction);

            if (shot == null || shot.Projectile == null)
                return false;

            float charge = _actionCharge.IsCharging(action)
                ? FULL_CHARGE
                : _chargedShots.ChargeAtRelease(shotAction, action);
            float speed = _chargedShots.SpeedOf(shot, charge);
            float lifetimeDistance = speed * shot.Projectile.LifetimeTicks * SimulationTime.TICK_DELTA;

            point = _projectileAim.PointOf(world, aim, feet, command, lifetimeDistance);
            projectile = shot.Projectile;

            return true;
        }

        public float3 LaunchDirectionOf(IWorld world, float3 feet, float height, float3 aimPoint, float3 forward, ProjectileDefinition projectile)
        {
            float3 chest = _projectileLaunchPoint.AtChestOf(feet, height);
            float3 direction = aimPoint - chest;

            if (math.lengthsq(direction) < MIN_DIRECTION_SQUARED)
                direction = forward;

            if (projectile == null)
                return direction;

            ProjectileLaunch launch = _projectileLaunchCreator.FromBody(world, projectile, feet, height, aimPoint, direction, projectile.Speed);

            return launch.Velocity;
        }

        public float PitchOf(float3 direction)
        {
            return -math.atan2(direction.y, math.max(math.length(direction.xz), MIN_HORIZONTAL_SPEED));
        }

        public float YawOf(float3 direction)
        {
            return math.atan2(direction.x, direction.z);
        }

        public Quaternion AimRotationOf(in BowSample sample, float yaw, float pitch)
        {
            Quaternion yawRotation = Quaternion.AngleAxis(math.degrees(yaw), Vector3.up);
            Quaternion launchRotation = yawRotation * Quaternion.AngleAxis(math.degrees(pitch), Vector3.right);
            Vector3 wanted = launchRotation * Vector3.forward;
            Vector3 authored = yawRotation * (Vector3)_bowMotion.AimDirection(sample);

            return Quaternion.FromToRotation(authored, wanted) * yawRotation;
        }

        private ChargedShotCombatEffectData ChargedShotOf(CombatActionDefinition shotAction)
        {
            if (shotAction == null)
                return null;

            foreach (ActionInstructionData instruction in shotAction.Instructions)
            {
                if (instruction == null)
                    continue;

                foreach (CombatEffectData effect in instruction.Effects)
                {
                    if (effect is ChargedShotCombatEffectData shot)
                        return shot;
                }
            }

            return null;
        }
    }
}
