using _Project.Code.Shared.Combat.Hitboxes;
using Unity.Mathematics;

namespace _Project.Code.Shared.Combat.Targeting
{
    public readonly struct CombatTargetQuery
    {
        public readonly CombatHitShape Shape;
        public readonly GameEntity Source;
        public readonly uint SourceNetworkId;
        public readonly CombatTargetSide Side;
        public readonly bool IncludesSource;
        public readonly int MaxTargets;
        public readonly float3 SightOrigin;

        public readonly CombatPoseTime PoseTime;

        public CombatTargetQuery(
            CombatHitShape shape,
            GameEntity source,
            uint sourceNetworkId,
            CombatTargetSide side,
            bool includesSource,
            int maxTargets
        )
            : this(shape, source, sourceNetworkId, side, includesSource, maxTargets, shape.Position, CombatPoseTime.AtPresent(0u))
        {
        }

        private CombatTargetQuery(
            CombatHitShape shape,
            GameEntity source,
            uint sourceNetworkId,
            CombatTargetSide side,
            bool includesSource,
            int maxTargets,
            float3 sightOrigin,
            CombatPoseTime poseTime
        )
        {
            Shape = shape;
            Source = source;
            SourceNetworkId = sourceNetworkId;
            Side = side;
            IncludesSource = includesSource;
            MaxTargets = maxTargets;
            SightOrigin = sightOrigin;
            PoseTime = poseTime;
        }

        public CombatTargetQuery SeenFrom(float3 sightOrigin)
        {
            return new CombatTargetQuery(Shape, Source, SourceNetworkId, Side, IncludesSource, MaxTargets, sightOrigin, PoseTime);
        }

        public CombatTargetQuery WithPosesAt(ICombatHistory history, uint serverTick, uint tick)
        {
            CombatPoseTime time = CombatPoseTime.AtTick(history, serverTick, tick);

            return new CombatTargetQuery(Shape, Source, SourceNetworkId, Side, IncludesSource, MaxTargets, SightOrigin, time);
        }
    }
}
