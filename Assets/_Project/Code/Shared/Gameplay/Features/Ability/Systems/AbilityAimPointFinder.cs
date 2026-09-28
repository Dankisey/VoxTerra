using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Ability.Systems
{
    /// <summary>Куда смотрит способность: точка и направление, из которых вылетает её снаряд.</summary>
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

    /// <summary>Находит точку под перекрестием — ту же, в которую летит стрела.</summary>
    /// <remarks>
    /// «По прицелу» значит «в точку перекрестия», а не «вдоль взгляда»: камера стоит у плеча,
    /// и снаряд вдоль взгляда из руки уходил бы левее и ниже. Точку присылает клиент, а сервер
    /// её проверяет (<see cref="ClaimedAimPoint"/>). Луч идёт по взгляду в тик применения,
    /// а не по курсу, запомненному на нажатии: точку клиент искал по экрану этого тика.
    /// Дальность отмеряется от персонажа, а не от камеры, поэтому луч пускается с запасом
    /// на расстояние до камеры и потом обрезается.
    ///
    /// Считает это одна функция <see cref="AimOf(IWorld, CombatAimParams, float3, InputCommand, float)"/>:
    /// её зовёт и сервер по запросу способности, и владелец, показывающий снаряд сразу.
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

        /// <summary>Точка под перекрестием команды, не дальше <paramref name="maxDistance"/> от ступней.</summary>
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

        /// <summary>Та же точка для способности по её targeting — так, как её увидит сервер.</summary>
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
            if (targeting is AimedTargetCombatTargetingData)
            {
                result = default(AbilityAim);

                return false;
            }

            if (TryGetAimReach(targeting, out float reach))
            {
                result = AimOf(world, aim, casterFeet, command, reach);

                return true;
            }

            result = new AbilityAim(casterFeet, BowMath.AimDirection(lockedYaw, command.Pitch));

            return true;
        }

        /// <summary>На какую дальность targeting ищет точку под перекрестием; <c>false</c> — он её не ищет.</summary>
        public static bool TryGetAimReach(CombatTargetingData targeting, out float reach)
        {
            switch (targeting)
            {
                case DirectionCombatTargetingData direction:
                    reach = direction.Distance;
                    return true;

                case AimPointCombatTargetingData aimPoint:
                    reach = aimPoint.MaxDistance;
                    return true;

                case PointFromAimCombatTargetingData pointFromAim:
                    reach = pointFromAim.MaxDistance;
                    return true;

                default:
                    reach = 0f;
                    return false;
            }
        }

        public void Find(AbilityUsageRequestComponent usage, float3 origin, float maxDistance, ref AbilityTargetBuffer targets)
        {
            AbilityAim result = AimOf(_world, _catalog.Aim, origin, CommandOf(usage), maxDistance);

            targets.Point = result.Point;
            targets.Direction = result.Direction;
        }

        private static CombatAimRay CrosshairRayOf(CombatAimParams aim, float3 casterFeet, InputCommand command)
        {
            float3 rayOrigin = CombatAimOrigin.Of(casterFeet, aim, command);
            float3 rayDirection = BowMath.AimDirection(command.Yaw, command.Pitch);

            return new CombatAimRay(rayOrigin, rayDirection);
        }

        /// <remarks>
        /// Команды у запроса уже нет — собрать её обратно проще, чем заводить второй способ считать
        /// прицел. Курс в ней — взгляда в тик применения, а не запомненный на нажатии.
        /// </remarks>
        private static InputCommand CommandOf(AbilityUsageRequestComponent usage)
        {
            return new InputCommand(
                usage.Tick,
                float2.zero,
                usage.AimYaw,
                usage.Pitch,
                false,
                PlayerInputButtons.None,
                PlayerInputButtons.None,
                usage.CombatZoom,
                usage.RequestId,
                usage.Tick,
                usage.CameraPosition,
                usage.AimPoint
            );
        }
    }
}
