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
    /// Разное у механик только то, откуда смотрят и в какой момент стоят цели (<see cref="CombatTargetQuery"/>).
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

        /// <summary>Складывает в буфер тех, кого объём накрыл сейчас, глядя из начала фигуры.</summary>
        /// <remarks>Так выбирают зоны: их никто не наводил, откатывать нечего, а начало фигуры — точка на земле.</remarks>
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

        /// <summary>Складывает в буфер тех, кого объём накрыл, до лимита определения.</summary>
        /// <remarks>
        /// Источник добавляется первым и лимиту не подчиняется: способность «себе и трём соседям»
        /// не должна терять собственный бафф из-за того, что рядом стояли четверо.
        /// </remarks>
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

                if (isSource || TeamRelation.Matches(query.Source, candidate, query.Side) == false)
                    continue;

                CombatHistoryPose pose = PoseOf(query, candidate);

                if (IsHitAndVisible(query, pose) == false)
                    continue;

                float distanceSquared = math.distancesq(pose.Position, query.Shape.Position);
                _picked.Add(new PickedTarget(pose.NetworkId, distanceSquared));
            }
        }

        /// <remarks>
        /// Кадра на этот тик может не быть — история ещё не записала его или уже затёрла, — и тогда
        /// цель берётся там, где стоит. Живость решает нынешнее состояние: кандидаты уже без мёртвых.
        /// </remarks>
        private static CombatHistoryPose PoseOf(in CombatTargetQuery query, GameEntity candidate)
        {
            uint networkId = candidate.networkId.Value;
            bool hasHistory = query.History != null;

            if (hasHistory && query.History.TryGetPose(query.PoseTick, networkId, out CombatHistoryPose pastPose))
                return pastPose;

            return new CombatHistoryPose
            {
                NetworkId = networkId,
                Position = candidate.position.Value,
                Radius = candidate.capsuleShape.Radius,
                Height = candidate.capsuleShape.Height,
                IsAlive = true
            };
        }

        private bool IsHitAndVisible(in CombatTargetQuery query, CombatHistoryPose pose)
        {
            _zones.Clear();
            _zones.Add(CombatHitShape.Capsule(
                pose.Position,
                pose.Radius,
                pose.Height,
                WHOLE_BODY_ZONE,
                NORMAL_DAMAGE
            ));

            HitboxPose hitbox = new HitboxPose(pose.NetworkId, _zones);

            if (CombatHitQuery.TryHit(query.Shape, hitbox, out CombatHitResult hit) == false)
                return false;

            return CombatHitQuery.HasVoxelVisibility(_world, query.SightOrigin, hit.TargetPoint);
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
