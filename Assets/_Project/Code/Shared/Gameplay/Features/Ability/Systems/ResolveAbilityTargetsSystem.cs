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
    /// Кого накрыл объём, решает общий <see cref="CombatTargetPicker"/> — тот же, что у зон:
    /// правила отбора обязаны быть одни на весь бой. Способность при этом смотрит глазами
    /// исполнителя, а цели берёт там, где их видел игрок в заявленный тик: у удалённого клиента
    /// между этим и нынешним положением цели пинг и интерполяция.
    /// </remarks>
    public sealed class ResolveAbilityTargetsSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 32;
        private const float BODY_MIDDLE_SHARE = 0.5f;

        private readonly List<GameEntity> _requestBuffer = new(INITIAL_BUFFER_CAPACITY);
        private readonly List<GameEntity> _candidateBuffer = new(INITIAL_BUFFER_CAPACITY);
        private readonly Comparison<GameEntity> _byNetworkId = (left, right) => left.networkId.Value.CompareTo(right.networkId.Value);
        private readonly GameContext _game;
        private readonly CombatCatalog _catalog;
        private readonly CombatTargetPicker _picker;
        private readonly AbilityAimPointFinder _aimPoints;
        private readonly AimedTargetFinder _aimedTargets;
        private readonly ICombatHistory _history;
        private readonly IGroup<GameEntity> _requests;
        private readonly IGroup<GameEntity> _candidates;

        public ResolveAbilityTargetsSystem(Contexts contexts, IWorld world, CombatCatalog catalog, ICombatHistory history = null)
        {
            _game = contexts.game;
            _catalog = catalog;
            _picker = new CombatTargetPicker(world);
            _aimPoints = new AbilityAimPointFinder(world, catalog);
            _aimedTargets = new AimedTargetFinder(_game, world, catalog, history);
            _history = history;
            _requests = _game.GetGroup(GameMatcher.AllOf(GameMatcher.AbilityUsageRequest, GameMatcher.AbilityUsageValidated)
                .NoneOf(GameMatcher.AbilityTargets)
            );
            _candidates = _game.GetGroup(GameMatcher.AllOf(GameMatcher.NetworkId, GameMatcher.Position, GameMatcher.CapsuleShape, GameMatcher.Health)
                .NoneOf(GameMatcher.Dead)
            );
        }

        public void Execute()
        {
            List<GameEntity> requests = _requests.GetEntities(_requestBuffer);

            if (requests.Count == 0)
                return;

            List<GameEntity> candidates = _candidates.GetEntities(_candidateBuffer);
            candidates.Sort(_byNetworkId);

            foreach (GameEntity request in requests)
                Resolve(request, candidates);
        }

        private void Resolve(GameEntity request, List<GameEntity> candidates)
        {
            AbilityUsageRequestComponent usage = request.abilityUsageRequest;
            AbilityDefinition definition = _catalog.Definitions.AbilityById(usage.AbilityId);
            GameEntity source = _game.GetEntityWithNetworkId(usage.SourceNetworkId);
            bool canResolve = definition != null && source != null && source.hasPosition;

            if (canResolve == false)
                return;

            AbilityTargetBuffer targets = PickTargets(definition.Targeting, source, usage, candidates);
            request.AddAbilityTargets(targets);
        }

        private AbilityTargetBuffer PickTargets(
            CombatTargetingData targeting,
            GameEntity source,
            AbilityUsageRequestComponent usage,
            List<GameEntity> candidates
        )
        {
            float3 origin = source.position.Value;
            AbilityTargetBuffer targets = default;
            targets.Point = origin;
            targets.Direction = AbilityAimPointFinder.AimDirectionOf(usage);

            switch (targeting)
            {
                case SelfCombatTargetingData _:
                    targets.TryAdd(usage.SourceNetworkId);
                    break;

                case DirectionCombatTargetingData direction:
                    _aimPoints.Find(usage, origin, direction.Distance, ref targets);
                    break;

                case AimPointCombatTargetingData aimPoint:
                    _aimPoints.Find(usage, origin, aimPoint.MaxDistance, ref targets);
                    break;

                case PointFromAimCombatTargetingData pointFromAim:
                    _aimPoints.Find(usage, origin, pointFromAim.MaxDistance, ref targets);
                    break;

                case RadialAroundSelfCombatTargetingData radial:
                    CombatHitShape sphere = SphereAroundBody(source, origin, radial.Radius);
                    CombatTargetQuery aroundSelf = new CombatTargetQuery(sphere, source, usage.SourceNetworkId, radial.Side, radial.IncludesSelf, radial.MaxTargets);
                    _picker.Pick(AsSeenByCaster(aroundSelf, usage, origin), candidates, ref targets);
                    break;

                case TargetsInVolumeCombatTargetingData volume when volume.Volume != null:
                    CombatHitShape shape = volume.Volume.ToWorld(origin, usage.Yaw);
                    CombatTargetQuery inVolume = new CombatTargetQuery(shape, source, usage.SourceNetworkId, volume.Side, volume.IncludesSelf, volume.MaxTargets);
                    _picker.Pick(AsSeenByCaster(inVolume, usage, origin), candidates, ref targets);
                    break;

                case AimedTargetCombatTargetingData aimedTarget:
                    _aimedTargets.Find(usage, source, aimedTarget, ref targets);
                    break;
            }

            return targets;
        }

        /// <remarks>
        /// Исполнитель стоит там, где стоит сейчас: его позицию сервер и так считает по его же
        /// командам. Откатываются только цели — их игрок видел в прошлом.
        /// </remarks>
        private CombatTargetQuery AsSeenByCaster(CombatTargetQuery query, AbilityUsageRequestComponent usage, float3 casterFeet)
        {
            float3 eye = EyeOf(casterFeet, usage.Yaw);

            return query.SeenFrom(eye).WithPosesAt(_history, usage.Tick);
        }

        /// <remarks>Та же точка, из которой без камеры выходит луч прицела (<see cref="CombatAimOrigin"/>).</remarks>
        private float3 EyeOf(float3 feet, float yaw)
        {
            float3 eyeOffset = _catalog.Aim.PivotOffset;

            return feet + math.mul(quaternion.RotateY(yaw), eyeOffset);
        }

        /// <summary>Вокруг середины роста: от ступней волна не достала бы стоящих выше.</summary>
        private static CombatHitShape SphereAroundBody(GameEntity source, float3 origin, float radius)
        {
            float height = source.hasCapsuleShape ? source.capsuleShape.Height : 0f;
            float3 center = origin + new float3(0f, height * BODY_MIDDLE_SHARE, 0f);

            return new CombatHitShape(CombatHitShapeType.Sphere, center, 0f, radius, 0f, 0f, 0, 1f);
        }
    }
}
