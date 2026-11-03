using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    public readonly struct PosePartSample
    {
        public readonly bool IsPosed;
        public readonly PoseSpace Space;
        public readonly float3 Point;
        public readonly float LeanDegrees;
        public readonly float TwistDegrees;
        public readonly float RollDegrees;
        public readonly float3 WeaponDirection;
        public readonly float WeaponRollDegrees;
        public readonly float HeightShare;
        public readonly bool HasReachLimit;
        public readonly bool KeepsWalkerStance;
        public readonly PosePartMotion Motion;
        public readonly float3 WorldPointAddition;
        public readonly float3 WorldLegsAddition;
        public readonly float PartWeight;
        public readonly PosePartGeometry Geometry;
        public readonly bool UsesPlacedBase;
        public readonly float PointShare;
        public readonly float3 FromPoint;
        public readonly float3 FromPointContribution;
        private readonly PosePartGeometryFactory _posePartGeometryFactory;

        public PosePartSample(
            PoseSpace space,
            float3 point,
            float leanDegrees,
            float twistDegrees,
            float3 weaponDirection,
            float weaponRollDegrees,
            float heightShare,
            bool hasReachLimit,
            bool keepsWalkerStance,
            PosePartGeometryFactory posePartGeometryFactoryDependency,
            PosePartMotion motion = null,
            float3 worldPointAddition = default,
            float3 worldLegsAddition = default,
            float partWeight = 1f,
            PosePartGeometry? geometry = null,
            bool usesPlacedBase = false,
            float pointShare = 0f,
            float3 fromPoint = default,
            float3? fromPointContribution = null,
            float rollDegrees = 0f
        )
        {
            _posePartGeometryFactory = posePartGeometryFactoryDependency;
            IsPosed = true;
            Space = space;
            Point = point;
            LeanDegrees = leanDegrees;
            TwistDegrees = twistDegrees;
            RollDegrees = rollDegrees;
            WeaponDirection = weaponDirection;
            WeaponRollDegrees = weaponRollDegrees;
            HeightShare = heightShare;
            HasReachLimit = hasReachLimit;
            KeepsWalkerStance = keepsWalkerStance;
            Motion = motion;
            WorldPointAddition = worldPointAddition;
            WorldLegsAddition = worldLegsAddition;
            PartWeight = partWeight;
            Geometry = geometry ?? _posePartGeometryFactory.Of(motion);
            UsesPlacedBase = usesPlacedBase;
            PointShare = pointShare;
            FromPoint = fromPoint;
            FromPointContribution = fromPointContribution ?? fromPoint * (1f - pointShare);
        }

        public PosePartSample WithPartWeight(float partWeight, bool? usesPlacedBase = null)
        {
            return new PosePartSample(
                space: Space,
                point: Point,
                leanDegrees: LeanDegrees,
                twistDegrees: TwistDegrees,
                weaponDirection: WeaponDirection,
                weaponRollDegrees: WeaponRollDegrees,
                heightShare: HeightShare,
                hasReachLimit: HasReachLimit,
                keepsWalkerStance: KeepsWalkerStance,
                motion: Motion,
                worldPointAddition: WorldPointAddition,
                worldLegsAddition: WorldLegsAddition, partWeight: partWeight,
                geometry: Geometry,
                usesPlacedBase: usesPlacedBase ?? UsesPlacedBase,
                pointShare: PointShare,
                fromPoint: FromPoint,
                fromPointContribution: FromPointContribution,
                posePartGeometryFactoryDependency: _posePartGeometryFactory,
                rollDegrees: RollDegrees
            );
        }

        public PosePartSample WithLeanDegrees(float degrees)
        {
            if (IsPosed == false)
                return default;

            return new PosePartSample(
                space: Space,
                point: Point,
                leanDegrees: degrees,
                twistDegrees: TwistDegrees,
                weaponDirection: WeaponDirection,
                weaponRollDegrees: WeaponRollDegrees,
                heightShare: HeightShare,
                hasReachLimit: HasReachLimit,
                keepsWalkerStance: KeepsWalkerStance,
                motion: Motion,
                worldPointAddition: WorldPointAddition,
                worldLegsAddition: WorldLegsAddition,
                partWeight: PartWeight,
                geometry: Geometry,
                usesPlacedBase: UsesPlacedBase,
                pointShare: PointShare,
                fromPoint: FromPoint,
                fromPointContribution: FromPointContribution,
                posePartGeometryFactoryDependency: _posePartGeometryFactory,
                rollDegrees: RollDegrees
            );
        }
    }
}
