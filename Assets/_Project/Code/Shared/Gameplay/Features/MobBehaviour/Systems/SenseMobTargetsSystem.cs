using System;
using System.Collections.Generic;
using _Project.Code.Shared.AI;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.World;
using Entitas;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.MobBehaviour.Systems
{
    /// <summary>Смотрит глазами существ, которым пора решать: кого из врагов видно.</summary>
    /// <remarks>
    /// Нового врага замечает в пределах дальности и конуса обзора. Текущую цель удерживает открытым лучом
    /// до головы, груди или ног, без конуса, в пределах горизонтальной дальности погони.
    /// Невидимого не видно вовсе — проверка до выбора
    /// (<see cref="CombatInvisibility.IsHidden"/>).
    /// Сначала берёт ближайшего из тех, кто его бил после полного лечения, затем ближайшего обычного врага.
    /// Равные расстояния — меньший <c>NetworkId</c>.
    /// Смотрит только к сроку решения: луч по вокселям — самое дорогое в поведении.
    /// </remarks>
    public sealed class SenseMobTargetsSystem : IExecuteSystem
    {
        /// <summary>Глаза существа на этой доле его роста.</summary>
        private const float EYE_HEIGHT_SHARE = 0.8f;

        /// <summary>Доля роста, от которой меряется дальность и конус: середина тела.</summary>
        private const float BODY_MIDDLE_SHARE = 0.5f;

        private const float FULL_CIRCLE_DEGREES = 360f;
        private const int INITIAL_BUFFER_CAPACITY = 32;

        /// <summary>
        /// Куда существо смотрит на враге — доли его роста: голова, грудь, ноги. Виден, если открыт хоть один луч.
        /// </summary>
        /// <remarks>
        /// Одного луча в глаза мало: кромка уступа закрывала стоящего на нём игрока, и волк, стоя у подножия,
        /// терял его и уходил (отзыв КП3 2026-10-05). Ноги видны из-под балки, голова — над низкой стеной.
        /// </remarks>
        private static readonly float[] LookHeightShares = { 0.9f, 0.6f, 0.15f };

        private readonly List<GameEntity> _mobBuffer = new(INITIAL_BUFFER_CAPACITY);
        private readonly List<GameEntity> _candidateBuffer = new(INITIAL_BUFFER_CAPACITY);
        private readonly Comparison<GameEntity> _byNetworkId = (left, right) => left.networkId.Value.CompareTo(right.networkId.Value);
        private readonly GameContext _game;
        private readonly IWorld _world;
        private readonly MobSettings _settings;
        private readonly MobBrain _brain;
        private readonly CombatCatalogData _definitions;
        private readonly IGroup<GameEntity> _mobs;
        private readonly IGroup<GameEntity> _candidates;

        public SenseMobTargetsSystem(Contexts contexts, IWorld world, MobSettings settings, MobBrain brain, CombatCatalog catalog)
        {
            _game = contexts.game;
            _world = world;
            _settings = settings;
            _brain = brain;
            _definitions = catalog.Definitions;
            _mobs = _game.GetGroup(GameMatcher.AllOf(
                    GameMatcher.Mob,
                    GameMatcher.MobSpeciesId,
                    GameMatcher.MobBehaviourState,
                    GameMatcher.Position,
                    GameMatcher.Rotation,
                    GameMatcher.CapsuleShape
                )
                .NoneOf(GameMatcher.Dead)
            );
            _candidates = _game.GetGroup(GameMatcher.AllOf(
                    GameMatcher.NetworkId,
                    GameMatcher.Position,
                    GameMatcher.CapsuleShape
                )
                .NoneOf(GameMatcher.Dead)
            );
        }

        public void Execute()
        {
            uint tick = (uint)_game.simulationTick.Value;
            List<GameEntity> mobs = _mobs.GetEntities(_mobBuffer);
            bool hasCandidatesSorted = false;

            foreach (GameEntity mob in mobs)
            {
                ForgetInvalidSight(mob);
                bool isDue = tick >= mob.mobBehaviourState.NextDecisionTick;

                if (isDue == false)
                    continue;

                if (hasCandidatesSorted == false)
                {
                    _candidates.GetEntities(_candidateBuffer).Sort(_byNetworkId);
                    hasCandidatesSorted = true;
                }

                Look(mob, tick);
            }
        }

        private void ForgetInvalidSight(GameEntity mob)
        {
            if (mob.hasMobSight == false)
                return;

            GameEntity seen = LivingEntityFinder.Find(_game, mob.mobSight.NetworkId);
            bool hasTargetMemory = mob.hasMobTarget && mob.mobTarget.NetworkId == mob.mobSight.NetworkId;
            bool isPreviousLife = hasTargetMemory && MobTargetMemory.CanRemember(seen, mob.mobTarget.LastSeenTick) == false;

            if (seen == null || isPreviousLife)
                mob.RemoveMobSight();
        }

        private void Look(GameEntity mob, uint tick)
        {
            MobBehaviourDefinition behaviour = _settings.SpeciesById(mob.mobSpeciesId.Value)?.Behaviour;
            bool isBlind = behaviour == null || _brain.IgnoresEnemies(behaviour, mob.mobBehaviourState.StateIndex);
            GameEntity seen = isBlind ? null : FindSeenEnemy(mob, behaviour, tick);

            if (seen == null)
            {
                if (mob.hasMobSight)
                    mob.RemoveMobSight();

                return;
            }

            mob.ReplaceMobSight(seen.networkId.Value, seen.position.Value);
        }

        private GameEntity FindSeenEnemy(GameEntity mob, MobBehaviourDefinition behaviour, uint tick)
        {
            bool hasIgnored = mob.hasMobIgnoredTarget && tick < mob.mobIgnoredTarget.UntilTick;
            uint ignoredId = hasIgnored ? mob.mobIgnoredTarget.NetworkId : 0u;
            GameEntity nearest = null;
            float nearestDistanceSquared = float.MaxValue;
            bool nearestHasAttacked = false;

            foreach (GameEntity candidate in _candidateBuffer)
            {
                bool isIgnored = hasIgnored && candidate.networkId.Value == ignoredId;

                if (isIgnored || IsSeen(mob, candidate, behaviour, tick) == false)
                    continue;

                float distanceSquared = math.distancesq(mob.position.Value, candidate.position.Value);
                bool hasAttacked = MobAttackerHistory.TryFind(mob, candidate, out _);
                bool isLowerPriority = nearest != null && nearestHasAttacked && hasAttacked == false;
                bool isSamePriority = nearest != null && nearestHasAttacked == hasAttacked;
                bool isFartherAtSamePriority = isSamePriority && distanceSquared >= nearestDistanceSquared;

                if (isLowerPriority || isFartherAtSamePriority)
                    continue;

                nearest = candidate;
                nearestDistanceSquared = distanceSquared;
                nearestHasAttacked = hasAttacked;
            }

            return nearest;
        }

        private bool IsSeen(GameEntity mob, GameEntity candidate, MobBehaviourDefinition behaviour, uint tick)
        {
            bool isEnemy = TeamRelation.AreEnemies(mob, candidate);

            if (isEnemy == false || CombatInvisibility.IsHidden(candidate, _definitions, tick))
                return false;

            if (MobChaseRange.IsWithinDistance(mob, candidate, behaviour) == false)
                return false;

            float3 eye = EyeOf(mob);
            bool isKnownTarget = mob.hasMobTarget && candidate.networkId.Value == mob.mobTarget.NetworkId
                && MobTargetMemory.CanRemember(candidate, mob.mobTarget.LastSeenTick);

            if (isKnownTarget == false)
            {
                float3 towardsMiddle = PointOn(candidate, BODY_MIDDLE_SHARE) - eye;
                float distance = math.length(towardsMiddle);

                if (distance > behaviour.SightDistance)
                    return false;

                if (IsInView(mob, towardsMiddle, distance, behaviour.SightAngleDegrees) == false)
                    return false;
            }

            foreach (float share in LookHeightShares)
            {
                float3 towardsPoint = PointOn(candidate, share) - eye;
                bool isBlocked = VoxelRaycast.TryFirstSolid(_world, eye, towardsPoint, math.length(towardsPoint), out _);

                if (isBlocked == false)
                    return true;
            }

            return false;
        }

        /// <remarks>Конус меряется по горизонтали: враг над головой в пределах дальности виден, если стоит перед мордой.</remarks>
        private static bool IsInView(GameEntity mob, float3 towardsCandidate, float distance, float angleDegrees)
        {
            bool seesAllAround = angleDegrees >= FULL_CIRCLE_DEGREES;
            float3 flat = new float3(towardsCandidate.x, 0f, towardsCandidate.z);
            float flatLength = math.length(flat);

            if (seesAllAround || flatLength <= math.EPSILON || distance <= math.EPSILON)
                return true;

            float3 forward = math.mul(mob.rotation.Value, math.forward());
            float3 flatForward = math.normalizesafe(new float3(forward.x, 0f, forward.z));
            float cosine = math.dot(flatForward, flat / flatLength);
            float halfAngleCosine = math.cos(math.radians(angleDegrees * 0.5f));

            return cosine >= halfAngleCosine;
        }

        private static float3 EyeOf(GameEntity entity)
        {
            return PointOn(entity, EYE_HEIGHT_SHARE);
        }

        private static float3 PointOn(GameEntity entity, float heightShare)
        {
            return entity.position.Value + new float3(0f, entity.capsuleShape.Height * heightShare, 0f);
        }
    }
}
