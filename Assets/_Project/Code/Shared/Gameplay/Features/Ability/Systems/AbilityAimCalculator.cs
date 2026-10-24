using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Targeting;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Ability.Systems
{
    public sealed class AbilityAimCalculator
    {
        private const float MIN_DISTANCE = 0.0001f;
        private readonly ClaimedAimPoint _claimedAimPoint;
        private readonly CombatTargetingModules _modules;
        private readonly LookDirection _lookDirection;
        private readonly CombatAimOrigin _aimOrigin;
        public AbilityAimCalculator(
            ClaimedAimPoint claimedAimPoint,
            CombatTargetingModules modules,
            LookDirection lookDirection,
            CombatAimOrigin aimOrigin
        )
        {
            _claimedAimPoint = claimedAimPoint;
            _modules = modules;
            _lookDirection = lookDirection;
            _aimOrigin = aimOrigin;
        }

        public AbilityAim AimOf(IWorld world, CombatAimParams aim, float3 casterFeet, InputCommand command, float maxDistance)
        {
            CombatAimRay ray = CrosshairRayOf(aim, casterFeet, command);
            float reach = math.max(MIN_DISTANCE, maxDistance);
            float reachFromCamera = reach + math.distance(ray.Origin, casterFeet);
            float3 point = _claimedAimPoint.Resolve(world, ray, reachFromCamera, command.AimPoint);
            float3 offset = point - casterFeet;
            float length = math.length(offset);
            if (length > reach)
            {
                point = casterFeet + offset / length * reach;
                offset = point - casterFeet;
                length = reach;
            }

            bool hasDirection = length > MIN_DISTANCE;
            float3 direction = hasDirection ? offset / length : ray.Direction;
            return new AbilityAim(point, direction);
        }

        public bool TryAimOf(
            IWorld world,
            CombatAimParams aim,
            CombatTargetingData targeting,
            float3 casterFeet,
            float lockedYaw,
            InputCommand command,
            out AbilityAim result
        )
        {
            CombatTargetingModule module = null;
            bool hasModule = targeting != null && _modules.TryGet(targeting.GetType(), out module);
            if (hasModule == false || module.CanPredictAim == false)
            {
                result = default(AbilityAim);
                return false;
            }

            if (module.TryGetAimReach(targeting, out float reach))
            {
                result = AimOf(world, aim, casterFeet, command, reach);
                return true;
            }

            result = new AbilityAim(casterFeet, _lookDirection.Of(lockedYaw, command.Pitch));
            return true;
        }

        public bool TryGetAimReach(CombatTargetingData targeting, out float reach)
        {
            reach = 0f;
            CombatTargetingModule module = null;
            bool hasModule = targeting != null && _modules.TryGet(targeting.GetType(), out module);
            return hasModule && module.TryGetAimReach(targeting, out reach);
        }

        private CombatAimRay CrosshairRayOf(CombatAimParams aim, float3 casterFeet, InputCommand command)
        {
            float3 rayOrigin = _aimOrigin.Of(casterFeet, aim, command);
            float3 rayDirection = _lookDirection.Of(command.Yaw, command.Pitch);
            return new CombatAimRay(rayOrigin, rayDirection);
        }
    }
}
