using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Combat.Targeting
{
    public sealed class CombatTargetPicker
    {
        private const int INITIAL_BUFFER_CAPACITY = 32;
        private const uint NO_SOURCE = 0u;

        private readonly IWorld _world;
        private readonly List<CombatHitShape> _zones = new List<CombatHitShape>(1);
        private readonly List<PickedTarget> _picked = new List<PickedTarget>(INITIAL_BUFFER_CAPACITY);
        private readonly Comparison<PickedTarget> _byDistance;
        private readonly CombatHitQuery _combatHitQuery;
        private readonly CombatPoseGeometry _combatPoseGeometry;
        private readonly CombatPoseReader _combatPoseReader;
        private readonly TeamRelation _teamRelation;

        public CombatTargetPicker(IWorld world,
            CombatHitQuery combatHitQueryDependency,
            CombatPoseGeometry combatPoseGeometryDependency,
            CombatPoseReader combatPoseReaderDependency,
            TeamRelation teamRelationDependency
        )
        {
            _combatHitQuery = combatHitQueryDependency;
            _combatPoseGeometry = combatPoseGeometryDependency;
            _combatPoseReader = combatPoseReaderDependency;
            _teamRelation = teamRelationDependency;
            _byDistance = CompareTargets;
            _world = world;
        }

        public void Pick(
            in CombatHitShape shape,
            GameEntity source,
            uint sourceNetworkId,
            CombatTargetSide side,
            bool includesSource,
            int maxTargets,
            List<GameEntity> candidates,
            ref AbilityTargetBuffer targets
        )
        {
            CombatTargetQuery query = new CombatTargetQuery(shape, source, sourceNetworkId, side, includesSource, maxTargets);

            Pick(query, candidates, ref targets);
        }

        public void Pick(in CombatTargetQuery query, List<GameEntity> candidates, ref AbilityTargetBuffer targets)
        {
            bool isSourceTaken = query.IncludesSource && query.SourceNetworkId != NO_SOURCE;

            if (isSourceTaken)
                targets.TryAdd(query.SourceNetworkId);

            CollectHitCandidates(query, candidates);
            _picked.Sort(_byDistance);
            TakeNearest(query.MaxTargets, ref targets);
        }

        private void CollectHitCandidates(in CombatTargetQuery query, List<GameEntity> candidates)
        {
            _picked.Clear();

            for (int index = 0; index < candidates.Count; index++)
            {
                GameEntity candidate = candidates[index];
                bool isSource = candidate.networkId.Value == query.SourceNetworkId;

                if (isSource || _teamRelation.Matches(query.Source, candidate, query.Side) == false)
                    continue;

                if (_combatPoseReader.TryReadPose(candidate, query.PoseTime, out CombatHistoryPose pose) == false)
                    continue;

                if (IsHitAndVisible(query, pose) == false)
                    continue;

                float distanceSquared = math.distancesq(pose.Position, query.Shape.Position);
                _picked.Add(new PickedTarget(pose.NetworkId, distanceSquared));
            }
        }

        private bool IsHitAndVisible(in CombatTargetQuery query, CombatHistoryPose pose)
        {
            HitboxPose hitbox = _combatPoseGeometry.ToHitboxPose(pose.NetworkId, pose, _zones);

            if (_combatHitQuery.TryHit(query.Shape, hitbox, out CombatHitResult hit) == false)
                return false;

            return _combatHitQuery.HasVoxelVisibility(_world, query.SightOrigin, hit.TargetPoint);
        }

        private void TakeNearest(int maxTargets, ref AbilityTargetBuffer targets)
        {
            int count = math.min(_picked.Count, maxTargets);

            for (int index = 0; index < count; index++)
            {
                if (targets.TryAdd(_picked[index].NetworkId) == false)
                    return;
            }
        }

        private int CompareTargets(PickedTarget left, PickedTarget right)
            {
                int comparison = left.DistanceSquared.CompareTo(right.DistanceSquared);

                return comparison != 0 ? comparison : left.NetworkId.CompareTo(right.NetworkId);
            }

        private readonly struct PickedTarget
        {
            public readonly uint NetworkId;
            public readonly float DistanceSquared;

            public PickedTarget(uint networkId, float distanceSquared)
            {
                NetworkId = networkId;
                DistanceSquared = distanceSquared;
            }
    }
}
}
