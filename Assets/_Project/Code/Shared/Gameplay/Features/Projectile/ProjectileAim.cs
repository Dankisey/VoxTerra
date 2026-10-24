using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    public sealed class ProjectileAim
    {
        private readonly ClaimedAimPoint _claimedAimPoint;
        private readonly CombatAimOrigin _combatAimOrigin;
        private readonly LookDirection _lookDirection;

        public ProjectileAim(
            ClaimedAimPoint claimedAimPointDependency,
            CombatAimOrigin combatAimOriginDependency,
            LookDirection lookDirectionDependency
        )
        {
            _claimedAimPoint = claimedAimPointDependency;
            _combatAimOrigin = combatAimOriginDependency;
            _lookDirection = lookDirectionDependency;
        }

        public float3 PointOf(
            IWorld world,
            CombatAimParams aim,
            float3 feet,
            InputCommand input,
            float maximumDistance
        )
        {
            float3 rayOrigin = _combatAimOrigin.Of(feet, aim, input);
            float3 rayDirection = _lookDirection.Of(input.Yaw, input.Pitch);
            CombatAimRay ray = new CombatAimRay(rayOrigin, rayDirection);

            return _claimedAimPoint.Resolve(world, ray, maximumDistance, input.AimPoint);
        }
    }
}
