using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.World;
using Entitas;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Ability.Systems
{
    /// <summary>Считает точку, направление и цели способности по её targeting-данным.</summary>
    /// <remarks>
    /// Targeting отделён от эффектов сознательно: любая новая способность собирается из уже
    /// существующего способа выбрать цель и уже существующих эффектов, без единой строки кода.
    ///
    /// <b>Лимит целей срезает дальних, а не случайных.</b> Попавшие в объём сортируются
    /// по расстоянию до исполнителя, и только равные расстояния разводятся по <c>NetworkId</c>.
    /// Раньше отбор шёл прямо в порядке номеров, и способность с одной целью била в того,
    /// кто раньше подключился, а не в того, на кого смотрят. Оба ключа детерминированы,
    /// поэтому переигранный тик даёт тот же набор в том же порядке.
    /// </remarks>
    public sealed class ResolveAbilityTargetsSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 32;
        private const float MIN_DISTANCE = 0.0001f;

        private readonly GameContext _game;
        private readonly IWorld _world;
        private readonly CombatCatalog _catalog;
        private readonly IGroup<GameEntity> _requests;
        private readonly IGroup<GameEntity> _candidates;
        private readonly List<GameEntity> _requestBuffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly List<GameEntity> _candidateBuffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly List<CombatHitShape> _zones = new List<CombatHitShape>(1);
        private readonly List<PickedTarget> _picked = new List<PickedTarget>(INITIAL_BUFFER_CAPACITY);
        private readonly Comparison<PickedTarget> _byDistance = PickedTarget.Compare;
        private readonly Comparison<GameEntity> _byNetworkId =
            (left, right) => left.networkId.Value.CompareTo(right.networkId.Value);

        public ResolveAbilityTargetsSystem(Contexts contexts, IWorld world, CombatCatalog catalog)
        {
            _game = contexts.game;
            _world = world;
            _catalog = catalog;
            _requests = _game.GetGroup(GameMatcher.AllOf(GameMatcher.AbilityUsageRequest, GameMatcher.AbilityUsageValidated)
                .NoneOf(GameMatcher.AbilityTargets));
            _candidates = _game.GetGroup(GameMatcher.AllOf(
                GameMatcher.NetworkId,
                GameMatcher.Position,
                GameMatcher.CapsuleShape,
                GameMatcher.Health).NoneOf(GameMatcher.Dead));
        }

        public void Execute()
        {
            List<GameEntity> requests = _requests.GetEntities(_requestBuffer);

            if (requests.Count == 0)
                return;

            List<GameEntity> candidates = _candidates.GetEntities(_candidateBuffer);
            candidates.Sort(_byNetworkId);

            for (int index = 0; index < requests.Count; index++)
                Resolve(requests[index], candidates);
        }

        private void Resolve(GameEntity request, List<GameEntity> candidates)
        {
            AbilityUsageRequestComponent usage = request.abilityUsageRequest;
            AbilityDefinition definition = _catalog.Definitions.AbilityById(usage.AbilityId);
            GameEntity source = _game.GetEntityWithNetworkId(usage.SourceNetworkId);

            if (definition == null || source == null || source.hasPosition == false)
                return;

            float3 origin = source.position.Value;
            float3 forward = BowMathDirection(usage);
            AbilityTargetBuffer targets = default(AbilityTargetBuffer);

            switch (definition.Targeting)
            {
                case SelfCombatTargetingData _:
                    targets.Point = origin;
                    targets.Direction = forward;
                    targets.TryAdd(usage.SourceNetworkId);

                    break;

                case DirectionCombatTargetingData direction:
                    targets.Direction = forward;
                    targets.Point = origin + forward * direction.Distance;

                    break;

                case AimPointCombatTargetingData aimPoint:
                    ResolveAimPoint(source, usage, origin, aimPoint.MaxDistance, ref targets);

                    break;

                case PointFromAimCombatTargetingData pointFromAim:
                    ResolveAimPoint(source, usage, origin, pointFromAim.MaxDistance, ref targets);

                    break;

                case RadialAroundSelfCombatTargetingData radial:
                    targets.Point = origin;
                    targets.Direction = forward;
                    AddTargetsInShape(
                        SphereAround(source, origin, radial.Radius),
                        source,
                        radial.MaxTargets,
                        radial.Side,
                        radial.IncludesSelf,
                        candidates,
                        ref targets);

                    break;

                case TargetsInVolumeCombatTargetingData volume:
                    targets.Point = origin;
                    targets.Direction = forward;

                    if (volume.Volume != null)
                    {
                        AddTargetsInShape(
                            volume.Volume.ToWorld(origin, usage.Yaw),
                            source,
                            volume.MaxTargets,
                            volume.Side,
                            volume.IncludesSelf,
                            candidates,
                            ref targets);
                    }

                    break;
            }

            request.AddAbilityTargets(targets);
        }

        /// <summary>Точка под виртуальным прицелом: та же геометрия, по которой летит стрела.</summary>
        private void ResolveAimPoint(
            GameEntity source,
            AbilityUsageRequestComponent usage,
            float3 origin,
            float maxDistance,
            ref AbilityTargetBuffer targets)
        {
            CombatCameraPose desired = CombatCameraMath.DesiredPose(
                origin,
                usage.Yaw,
                usage.Pitch,
                usage.CombatZoom,
                _catalog.Aim);
            CombatCameraPose camera = CombatCameraMath.ResolveCollision(_world, desired, _catalog.Aim.CollisionMargin);
            CombatAimRay ray = CombatCameraMath.AimRayOf(camera);
            float distance = math.max(MIN_DISTANCE, maxDistance);

            if (VoxelRaycast.TryFirstSolid(_world, ray.Origin, ray.Direction, distance, out float wallDistance))
                distance = wallDistance;

            float3 point = ray.Origin + ray.Direction * distance;
            float3 offset = point - origin;
            float length = math.length(offset);

            targets.Point = point;
            targets.Direction = length > MIN_DISTANCE ? offset / length : ray.Direction;
        }

        /// <summary>Кладёт в буфер тех, кто попал в объём: сначала ближних, до лимита definition.</summary>
        /// <remarks>
        /// Исполнитель добавляется первым и лимиту не подчиняется: способность, которая
        /// усиливает себя и трёх соседей, не должна терять собственный бафф из-за того,
        /// что рядом стояли четверо.
        /// </remarks>
        private void AddTargetsInShape(
            CombatHitShape shape,
            GameEntity source,
            int maxTargets,
            CombatTargetSide side,
            bool includesSelf,
            List<GameEntity> candidates,
            ref AbilityTargetBuffer targets)
        {
            uint sourceNetworkId = source.networkId.Value;

            if (includesSelf)
                targets.TryAdd(sourceNetworkId);

            _picked.Clear();

            for (int index = 0; index < candidates.Count; index++)
            {
                GameEntity candidate = candidates[index];

                if (candidate.networkId.Value == sourceNetworkId)
                    continue;

                if (TeamRelation.Matches(source, candidate, side) == false)
                    continue;

                _zones.Clear();
                _zones.Add(CombatHitShape.Capsule(
                    candidate.position.Value,
                    candidate.capsuleShape.Radius,
                    candidate.capsuleShape.Height,
                    0,
                    1f));

                HitboxPose pose = new HitboxPose(candidate.networkId.Value, _zones);

                if (CombatHitQuery.TryHit(shape, pose, out CombatHitResult hit) == false)
                    continue;

                if (CombatHitQuery.HasVoxelVisibility(_world, shape, hit) == false)
                    continue;

                _picked.Add(new PickedTarget(
                    candidate.networkId.Value,
                    math.distancesq(candidate.position.Value, shape.Position)));
            }

            _picked.Sort(_byDistance);

            int count = math.min(_picked.Count, maxTargets);

            for (int index = 0; index < count; index++)
            {
                if (targets.TryAdd(_picked[index].NetworkId) == false)
                    return;
            }
        }

        /// <summary>Сфера вокруг середины роста источника: от ступней волна не достала бы стоящих выше.</summary>
        private static CombatHitShape SphereAround(GameEntity source, float3 origin, float radius)
        {
            float height = source.hasCapsuleShape ? source.capsuleShape.Height : 0f;

            return new CombatHitShape(
                CombatHitShapeType.Sphere,
                origin + new float3(0f, height * 0.5f, 0f),
                0f,
                radius,
                0f,
                0f,
                0,
                1f);
        }

        private static float3 BowMathDirection(AbilityUsageRequestComponent usage)
        {
            return Projectile.BowMath.AimDirection(usage.Yaw, usage.Pitch);
        }

        /// <summary>Попавшая цель вместе с ключом сортировки.</summary>
        private readonly struct PickedTarget
        {
            public readonly uint NetworkId;
            public readonly float DistanceSquared;

            public PickedTarget(uint networkId, float distanceSquared)
            {
                NetworkId = networkId;
                DistanceSquared = distanceSquared;
            }

            /// <summary>Ближе — раньше; на равном расстоянии решает номер, а не порядок группы.</summary>
            public static int Compare(PickedTarget left, PickedTarget right)
            {
                int comparison = left.DistanceSquared.CompareTo(right.DistanceSquared);

                return comparison != 0 ? comparison : left.NetworkId.CompareTo(right.NetworkId);
            }
        }
    }
}
