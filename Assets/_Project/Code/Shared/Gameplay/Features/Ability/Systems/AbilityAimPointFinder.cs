using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Ability.Systems
{
    /// <summary>Находит точку под перекрестием — ту же, в которую летит стрела.</summary>
    /// <remarks>
    /// «По прицелу» значит «в точку перекрестия», а не «вдоль взгляда»: камера стоит у плеча,
    /// и снаряд вдоль взгляда из руки уходил бы левее и ниже. Дальность отмеряется от персонажа,
    /// а не от камеры, поэтому луч пускается с запасом на расстояние до камеры и потом обрезается.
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

        public static float3 AimDirectionOf(AbilityUsageRequestComponent usage)
        {
            return BowMath.AimDirection(usage.Yaw, usage.Pitch);
        }

        public void Find(
            AbilityUsageRequestComponent usage,
            float3 origin,
            float maxDistance,
            List<GameEntity> candidates,
            ref AbilityTargetBuffer targets
        )
        {
            float3 rayOrigin = CombatAimOrigin.Of(origin, _catalog.Aim, InputOf(usage));
            CombatAimRay ray = new(rayOrigin, AimDirectionOf(usage));
            float reach = math.max(MIN_DISTANCE, maxDistance);
            float reachFromCamera = reach + math.distance(ray.Origin, origin);
            float distance = CombatAimRayCast.DistanceToFirstBlocker(_world, ray, reachFromCamera, candidates, usage.SourceNetworkId);

            float3 point = ray.Origin + ray.Direction * distance;
            float3 offset = point - origin;
            float length = math.length(offset);

            if (length > reach)
            {
                point = origin + offset / length * reach;
                offset = point - origin;
                length = reach;
            }

            bool hasDirection = length > MIN_DISTANCE;

            targets.Point = point;
            targets.Direction = hasDirection ? offset / length : ray.Direction;
        }

        /// <remarks>Команды у запроса уже нет — собрать её обратно проще, чем заводить второй способ считать прицел.</remarks>
        private static InputCommand InputOf(AbilityUsageRequestComponent usage)
        {
            return new InputCommand(
                usage.Tick,
                float2.zero,
                usage.Yaw,
                usage.Pitch,
                false,
                PlayerInputButtons.None,
                PlayerInputButtons.None,
                usage.CombatZoom,
                usage.RequestId,
                usage.Tick,
                usage.CameraPosition
            );
        }
    }
}
