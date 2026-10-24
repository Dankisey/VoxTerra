using System;
using System.Collections.Generic;
using _Project.Code.Shared.AI;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.World;
using Entitas;
using Unity.Mathematics;
using _Project.Code.Shared.Gameplay.Features.MobBehaviour;

namespace _Project.Code.Shared.Gameplay.Features.MobBehaviour.Systems
{
    public sealed class SenseMobTargetsSystem : IExecuteSystem
    {
        private const float EYE_HEIGHT_SHARE = 0.8f;

        private const float BODY_MIDDLE_SHARE = 0.5f;

        private const float FULL_CIRCLE_DEGREES = 360f;
        private const int INITIAL_BUFFER_CAPACITY = 32;

        // Multiple heights keep ledges, beams, and low walls from hiding the whole target.
        private readonly float[] _lookHeightShares = { 0.9f, 0.6f, 0.15f };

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
        private readonly CombatInvisibility _combatInvisibility;
        private readonly LivingEntityFinder _livingEntityFinder;
        private readonly MobAttackerHistory _mobAttackerHistory;
        private readonly MobChaseRange _mobChaseRange;
        private readonly MobTargetMemory _mobTargetMemory;
        private readonly TeamRelation _teamRelation;
        private readonly VoxelRaycast _voxelRaycast;

        public SenseMobTargetsSystem(Contexts contexts, IWorld world, MobSettings settings, MobBrain brain, CombatCatalog catalog,
            CombatInvisibility combatInvisibilityDependency,
            LivingEntityFinder livingEntityFinderDependency,
            MobAttackerHistory mobAttackerHistoryDependency,
            MobChaseRange mobChaseRangeDependency,
            MobTargetMemory mobTargetMemoryDependency,
            TeamRelation teamRelationDependency,
            VoxelRaycast voxelRaycastDependency
        )
        {
            _combatInvisibility = combatInvisibilityDependency;
            _livingEntityFinder = livingEntityFinderDependency;
            _mobAttackerHistory = mobAttackerHistoryDependency;
            _mobChaseRange = mobChaseRangeDependency;
            _mobTargetMemory = mobTargetMemoryDependency;
            _teamRelation = teamRelationDependency;
            _voxelRaycast = voxelRaycastDependency;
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

            GameEntity seen = _livingEntityFinder.Find(_game, mob.mobSight.NetworkId);
            bool hasTargetMemory = mob.hasMobTarget && mob.mobTarget.NetworkId == mob.mobSight.NetworkId;
            bool isPreviousLife = hasTargetMemory && _mobTargetMemory.CanRemember(seen, mob.mobTarget.LastSeenTick) == false;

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
                bool hasAttacked = _mobAttackerHistory.TryFind(mob, candidate, out _);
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
            bool isEnemy = _teamRelation.AreEnemies(mob, candidate);

            if (isEnemy == false || _combatInvisibility.IsHidden(candidate, _definitions, tick))
                return false;

            if (_mobChaseRange.IsWithinDistance(mob, candidate, behaviour) == false)
                return false;

            float3 eye = EyeOf(mob);
            bool isKnownTarget = mob.hasMobTarget && candidate.networkId.Value == mob.mobTarget.NetworkId
                && _mobTargetMemory.CanRemember(candidate, mob.mobTarget.LastSeenTick);

            if (isKnownTarget == false)
            {
                float3 towardsMiddle = PointOn(candidate, BODY_MIDDLE_SHARE) - eye;
                float distance = math.length(towardsMiddle);

                if (distance > behaviour.SightDistance)
                    return false;

                if (IsInView(mob, towardsMiddle, distance, behaviour.SightAngleDegrees) == false)
                    return false;
            }

            foreach (float share in _lookHeightShares)
            {
                float3 towardsPoint = PointOn(candidate, share) - eye;
                bool isBlocked = _voxelRaycast.TryFirstSolid(_world, eye, towardsPoint, math.length(towardsPoint), out _);

                if (isBlocked == false)
                    return true;
            }

            return false;
        }

        private bool IsInView(GameEntity mob, float3 towardsCandidate, float distance, float angleDegrees)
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

        private float3 EyeOf(GameEntity entity)
        {
            return PointOn(entity, EYE_HEIGHT_SHARE);
        }

        private float3 PointOn(GameEntity entity, float heightShare)
        {
            return entity.position.Value + new float3(0f, entity.capsuleShape.Height * heightShare, 0f);
        }
    }
}
