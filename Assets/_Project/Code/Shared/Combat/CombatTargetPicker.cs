using System;
using System.Collections.Generic;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Кто попал в объём: одна выборка на способности, зоны и всё, что придёт следом.</summary>
    /// <remarks>
    /// Правила выбора одни и те же, и повторять их в каждой механике нельзя: разойдутся они
    /// молча, а поймать это можно будет только по жалобе «ловушка бьёт своих». Здесь их три —
    /// сторона по команде, видимость сквозь воксели и порядок.
    ///
    /// <b>Порядок — сначала ближние, номер сети разводит равных.</b> Оба ключа детерминированы,
    /// поэтому переигранный тик даёт тот же набор в том же порядке; отбор прямо по номеру,
    /// как было раньше, означал бы «бьём в того, кто раньше подключился».
    ///
    /// Класс держит свои буферы и потому создаётся системой один раз, а не на каждый вызов:
    /// выборка идёт каждый тик, и аллокации здесь недопустимы.
    /// </remarks>
    public sealed class CombatTargetPicker
    {
        private const int INITIAL_BUFFER_CAPACITY = 32;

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
        /// Источник добавляется первым и лимиту не подчиняется: способность, которая усиливает
        /// себя и трёх соседей, не должна терять собственный бафф из-за того, что рядом
        /// стояли четверо.
        /// </remarks>
        public void Pick(
            in CombatHitShape shape,
            GameEntity source,
            uint sourceNetworkId,
            CombatTargetSide side,
            bool includesSource,
            int maxTargets,
            List<GameEntity> candidates,
            ref AbilityTargetBuffer targets)
        {
            if (includesSource && sourceNetworkId != 0u)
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
