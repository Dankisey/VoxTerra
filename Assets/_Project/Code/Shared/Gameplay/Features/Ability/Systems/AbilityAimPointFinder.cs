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
    public readonly struct AbilityAim
    {
        public readonly float3 Point;
        public readonly float3 Direction;

        public AbilityAim(float3 point, float3 direction)
        {
            Point = point;
            Direction = direction;
        }
    }

    /// <remarks>
    /// Луч идёт по взгляду в тик применения, а не по курсу нажатия: точку клиент искал по экрану этого тика.
    /// Дальность отмеряется от персонажа, поэтому луч из камеры длиннее на расстояние до неё и потом обрезается.
    /// Статика: ту же точку считают сервер и владелец, показывающий снаряд сразу.
    /// </remarks>
    public sealed class AbilityAimPointFinder
    {
        private const float MIN_DISTANCE = 0.0001f;

        private readonly IWorld _world;
        private readonly CombatCatalog _catalog;

        public AbilityAimPointFinder(IWorld world, CombatCatalog catalog)
        {
            _world = world;
            _catalog = catalog;
        }

        public static AbilityAim AimOf(IWorld world, CombatAimParams aim, float3 casterFeet, InputCommand command, float maxDistance)
        {
            CombatAimRay ray = CrosshairRayOf(aim, casterFeet, command);
            float reach = math.max(MIN_DISTANCE, maxDistance);
            float reachFromCamera = reach + math.distance(ray.Origin, casterFeet);

            float3 point = ClaimedAimPoint.Resolve(world, ray, reachFromCamera, command.AimPoint);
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

        /// <returns>
        /// <c>false</c>, если точку знает только сервер: у способности с целью под прицелом она
        /// лежит на теле цели, а тело цели владелец видит не там, где сервер.
        /// </returns>
        public static bool TryAimOf(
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
            bool hasModule = targeting != null && CombatTargetingModules.Default.TryGet(targeting.GetType(), out module);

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

            result = new AbilityAim(casterFeet, LookDirection.Of(lockedYaw, command.Pitch));

            return true;
        }

        public static bool TryGetAimReach(CombatTargetingData targeting, out float reach)
        {
            reach = 0f;
            CombatTargetingModule module = null;
            bool hasModule = targeting != null && CombatTargetingModules.Default.TryGet(targeting.GetType(), out module);

            return hasModule && module.TryGetAimReach(targeting, out reach);
        }

        public void Find(InputCommand command, float3 origin, float maxDistance, ref AbilityTargetBuffer targets)
        {
            AbilityAim result = AimOf(_world, _catalog.Aim, origin, command, maxDistance);

            targets.Point = result.Point;
            targets.Direction = result.Direction;
        }

        private static CombatAimRay CrosshairRayOf(CombatAimParams aim, float3 casterFeet, InputCommand command)
        {
            float3 rayOrigin = CombatAimOrigin.Of(casterFeet, aim, command);
            float3 rayDirection = LookDirection.Of(command.Yaw, command.Pitch);

            return new CombatAimRay(rayOrigin, rayDirection);
        }
    }
}
