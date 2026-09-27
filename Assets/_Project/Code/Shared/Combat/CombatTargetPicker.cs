using System;
using System.Collections.Generic;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Кто попал в объём: одна выборка на способности, зоны и всё, что придёт следом.</summary>
    /// <remarks>
    /// Правила общие — сторона по команде, видимость сквозь воксели и порядок «ближние первыми,
    /// равных разводит <c>NetworkId</c>»: разойдясь по механикам, они разойдутся молча.
    /// Буферы свои, поэтому система создаёт выборщик один раз: он работает каждый тик без аллокаций.
    /// </remarks>
    public sealed class CombatTargetPicker
    {
        private const int INITIAL_BUFFER_CAPACITY = 32;
        private const byte WHOLE_BODY_ZONE = 0;
        private const float NORMAL_DAMAGE = 1f;
        private const uint NO_SOURCE = 0u;

        private readonly IWorld _world;
        private readonly List<CombatHitShape> _zones = new List<CombatHitShape>(1);
        private readonly List<PickedTarget> _picked = new List<PickedTarget>(INITIAL_BUFFER_CAPACITY);
        private readonly Comparison<PickedTarget> _byDistance = PickedTarget.Compare;

        public CombatTargetPicker(IWorld world)
        {
            _world = world;
        }

        /// <summary>Складывает в буфер тех, кого объём накрыл, до лимита определения.</summary>
        /// <remarks>
        /// Источник добавляется первым и лимиту не подчиняется: способность «себе и трём соседям»
        /// не должна терять собственный бафф из-за того, что рядом стояли четверо.
        /// </remarks>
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
            bool isSourceTaken = includesSource && sourceNetworkId != NO_SOURCE;

            if (isSourceTaken)
                targets.TryAdd(sourceNetworkId);

            CollectHitCandidates(shape, source, sourceNetworkId, side, candidates);
            _picked.Sort(_byDistance);
            TakeNearest(maxTargets, ref targets);
        }

        private void CollectHitCandidates(
            in CombatHitShape shape,
            GameEntity source,
            uint sourceNetworkId,
            CombatTargetSide side,
            List<GameEntity> candidates
        )
        {
            _picked.Clear();

            for (int index = 0; index < candidates.Count; index++)
            {
                GameEntity candidate = candidates[index];
                bool isSource = candidate.networkId.Value == sourceNetworkId;

                if (isSource || TeamRelation.Matches(source, candidate, side) == false)
                    continue;

                if (IsHitAndVisible(shape, candidate) == false)
                    continue;

                float distanceSquared = math.distancesq(candidate.position.Value, shape.Position);
                _picked.Add(new PickedTarget(candidate.networkId.Value, distanceSquared));
            }
        }

        private bool IsHitAndVisible(in CombatHitShape shape, GameEntity candidate)
        {
            _zones.Clear();
            _zones.Add(CombatHitShape.Capsule(
                candidate.position.Value,
                candidate.capsuleShape.Radius,
                candidate.capsuleShape.Height,
                WHOLE_BODY_ZONE,
                NORMAL_DAMAGE
            ));

            HitboxPose pose = new HitboxPose(candidate.networkId.Value, _zones);

            if (CombatHitQuery.TryHit(shape, pose, out CombatHitResult hit) == false)
                return false;

            return CombatHitQuery.HasVoxelVisibility(_world, shape, hit);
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
