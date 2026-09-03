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
    /// Кого именно накрыл объём, считает общий <see cref="CombatTargetPicker"/> — тот же,
    /// которым пользуются зоны: правила отбора (сторона, видимость сквозь воксели, ближние
    /// первыми) обязаны быть одни на весь бой, а разойдясь, разошлись бы молча.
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
        private readonly CombatTargetPicker _picker;
        private readonly Comparison<GameEntity> _byNetworkId =
            (left, right) => left.networkId.Value.CompareTo(right.networkId.Value);

        public ResolveAbilityTargetsSystem(Contexts contexts, IWorld world, CombatCatalog catalog)
        {
            _game = contexts.game;
            _world = world;
            _catalog = catalog;
            _picker = new CombatTargetPicker(world);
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
                    _picker.Pick(
                        SphereAround(source, origin, radial.Radius),
                        source,
                        usage.SourceNetworkId,
                        radial.Side,
                        radial.IncludesSelf,
                        radial.MaxTargets,
                        candidates,
                        ref targets);

                    break;

                case TargetsInVolumeCombatTargetingData volume:
                    targets.Point = origin;
                    targets.Direction = forward;

                    if (volume.Volume != null)
                    {
                        _picker.Pick(
                            volume.Volume.ToWorld(origin, usage.Yaw),
                            source,
                            usage.SourceNetworkId,
                            volume.Side,
                            volume.IncludesSelf,
                            volume.MaxTargets,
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
    }
}
