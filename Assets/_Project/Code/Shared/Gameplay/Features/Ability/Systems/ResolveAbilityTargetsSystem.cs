using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Net;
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
                    ResolveAimPoint(source, usage, origin, direction.Distance, candidates, ref targets);

                    break;

                case AimPointCombatTargetingData aimPoint:
                    ResolveAimPoint(source, usage, origin, aimPoint.MaxDistance, candidates, ref targets);

                    break;

                case PointFromAimCombatTargetingData pointFromAim:
                    ResolveAimPoint(source, usage, origin, pointFromAim.MaxDistance, candidates, ref targets);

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

        /// <summary>
        /// Точка под виртуальным прицелом: та же геометрия, по которой летит стрела.
        /// </summary>
        /// <remarks>
        /// Ею пользуется и направленный targeting: «по прицелу» означает «в точку, которую
        /// показывает перекрестие», а не «вдоль взгляда персонажа». Луч взгляда выходит
        /// из середины камеры, а камера стоит у плеча и выше руки — снаряд, пущенный вдоль
        /// взгляда из руки, уходил левее и ниже перекрестия ровно на это смещение.
        ///
        /// Дальность targeting работает пределом: дальше неё способность не бросает, и точка
        /// прицела обрезается по ней же.
        /// </remarks>
        private void ResolveAimPoint(
            GameEntity source,
            AbilityUsageRequestComponent usage,
            float3 origin,
            float maxDistance,
            List<GameEntity> candidates,
            ref AbilityTargetBuffer targets)
        {
            CombatAimRay ray = new CombatAimRay(
                CombatAimOrigin.Of(origin, _catalog.Aim, InputOf(usage)),
                BowMathDirection(usage));

            // Дальность способности отмеряется от персонажа, а не от камеры: камера висит
            // в двух-шести метрах позади, и луч, обрезанный её дальностью, ставил бы точку
            // вдвое ближе заявленного. Поэтому луч сначала пускается с запасом на это
            // расстояние, а результат уже подрезается по настоящему пределу.
            float reach = math.max(MIN_DISTANCE, maxDistance);
            float distance = CombatAimRayCast.DistanceToFirstBlocker(
                _world,
                ray,
                reach + math.distance(ray.Origin, origin),
                candidates,
                usage.SourceNetworkId);

            float3 point = ray.Origin + ray.Direction * distance;
            float3 offset = point - origin;
            float length = math.length(offset);

            if (length > reach)
            {
                point = origin + offset / length * reach;
                offset = point - origin;
                length = reach;
            }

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

        /// <summary>Часть намерения, из которой считается прицел: углы взгляда и камера.</summary>
        /// <remarks>
        /// Запрос способности несёт эти поля отдельно — самой команды ввода у него нет,
        /// она к моменту применения уже сменилась. Собрать их обратно в команду дешевле,
        /// чем заводить второй способ спросить «откуда смотрит прицел».
        /// </remarks>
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
                usage.CameraPosition);
        }

        private static float3 BowMathDirection(AbilityUsageRequestComponent usage)
        {
            return Projectile.BowMath.AimDirection(usage.Yaw, usage.Pitch);
        }
    }
}
