using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Ability.Systems
{
    /// <summary>Проверяет цель, которую исполнитель назвал на старте, и кладёт её в буфер, если она годится.</summary>
    /// <remarks>
    /// Цель выбирает клиент лучом из своей камеры, и это намерение, а не результат: сервер сам
    /// смотрит, что цель жива, нужной стороны, в дальности и видна. Позицию цели он откатывает
    /// историей к заявленному тику, как у катаны и стрелы: клиент видел её там, а не здесь.
    /// </remarks>
    public sealed class AimedTargetFinder
    {
        /// <summary>
        /// Клиент видит цель в другом месте, чем сервер, и свою дальность уже проверил сам.
        /// Здесь отсекается только грубый обман, а не полметра между двумя взглядами на мир.
        /// </summary>
        private const float REACH_TOLERANCE = 1f;

        private const float BODY_MIDDLE_SHARE = 0.5f;

        /// <summary>Макушка чуть ниже роста: луч ровно в верхнюю грань коробки задевает соседний блок.</summary>
        private const float HEAD_SHARE = 0.9f;

        private readonly GameContext _game;
        private readonly IWorld _world;
        private readonly CombatCatalog _catalog;
        private readonly ICombatHistory _history;

        public AimedTargetFinder(GameContext game, IWorld world, CombatCatalog catalog, ICombatHistory history)
        {
            _game = game;
            _world = world;
            _catalog = catalog;
            _history = history;
        }

        public void Find(
            AbilityUsageRequestComponent usage,
            GameEntity source,
            AimedTargetCombatTargetingData targeting,
            ref AbilityTargetBuffer targets
        )
        {
            GameEntity target = LivingEntityFinder.Find(_game, usage.TargetNetworkId);

            if (IsEligible(source, target, targeting.Side) == false)
                return;

            CombatHistoryPose pose = PoseOf(target, usage.Tick);
            float3 casterFeet = source.position.Value;
            float3 nearestBodyPoint = NearestBodyPoint(pose, casterFeet);
            float reach = targeting.MaxDistance + REACH_TOLERANCE;

            if (AimedTargetRules.IsWithinReach(casterFeet, nearestBodyPoint, reach) == false)
                return;

            float3 aimOrigin = CombatAimOrigin.Of(casterFeet, _catalog.Aim, InputOf(usage));

            if (IsVisibleFrom(aimOrigin, pose) == false)
                return;

            targets.TryAdd(target.networkId.Value);
            targets.Point = BodyPoint(pose, BODY_MIDDLE_SHARE);
        }

        private static bool IsEligible(GameEntity source, GameEntity target, CombatTargetSide side)
        {
            bool isCharacter = target != null && target.hasPosition && target.hasCapsuleShape && target.hasHealth;

            if (isCharacter == false || target == source)
                return false;

            return TeamRelation.Matches(source, target, side);
        }

        /// <remarks>Без истории (в тестах), вне окна отката и без кадра на этот тик берётся нынешнее положение.</remarks>
        private CombatHistoryPose PoseOf(GameEntity target, uint tick)
        {
            uint serverTick = (uint)_game.simulationTick.Value;
            bool canRewind = CombatHistory.CanUsePastPoses(_history, serverTick, tick);

            if (canRewind && _history.TryGetPose(tick, target.networkId.Value, out CombatHistoryPose pastPose))
                return pastPose;

            return new CombatHistoryPose
            {
                NetworkId = target.networkId.Value,
                Position = target.position.Value,
                Radius = target.capsuleShape.Radius,
                Height = target.capsuleShape.Height,
                IsAlive = true
            };
        }

        /// <summary>Точка коробки цели, ближайшая к исполнителю: та же коробка, в которую упирается луч прицела.</summary>
        private static float3 NearestBodyPoint(CombatHistoryPose pose, float3 point)
        {
            float3 minimum = new float3(pose.Position.x - pose.Radius, pose.Position.y, pose.Position.z - pose.Radius);
            float3 maximum = new float3(pose.Position.x + pose.Radius, pose.Position.y + pose.Height, pose.Position.z + pose.Radius);

            return math.clamp(point, minimum, maximum);
        }

        /// <remarks>
        /// Видимость — от камеры, откуда игрок и смотрел, а не от ступней: луч от ступней режется
        /// любой ступенькой, поверх которой цель видна. Двух точек тела хватает, чтобы цель за
        /// низкой кочкой, у которой видна одна голова, тоже считалась видимой.
        /// </remarks>
        private bool IsVisibleFrom(float3 origin, CombatHistoryPose pose)
        {
            bool isMiddleVisible = IsSeen(origin, BodyPoint(pose, BODY_MIDDLE_SHARE));

            return isMiddleVisible || IsSeen(origin, BodyPoint(pose, HEAD_SHARE));
        }

        private bool IsSeen(float3 origin, float3 point)
        {
            float3 offset = point - origin;
            float distance = math.length(offset);
            bool hasWall = VoxelRaycast.TryFirstSolid(_world, origin, offset, distance, out _);

            return hasWall == false;
        }

        private static float3 BodyPoint(CombatHistoryPose pose, float heightShare)
        {
            return pose.Position + new float3(0f, pose.Height * heightShare, 0f);
        }

        /// <remarks>
        /// Та же сборка команды, что в <see cref="AbilityAimPointFinder"/>: у запроса команды уже нет,
        /// а точке прицела нужны курс и камера.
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
                usage.CameraPosition
            );
        }
    }
}
