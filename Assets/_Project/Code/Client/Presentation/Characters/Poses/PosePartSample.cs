using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Часть тела на заданной доле фазы: ключ, уже пройденный по дуге и ходу фазы.</summary>
    public readonly struct PosePartSample
    {
        public readonly bool IsPosed;
        public readonly PoseSpace Space;
        public readonly float3 Point;
        public readonly float LeanDegrees;
        public readonly float TwistDegrees;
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
            PosePartMotion motion = null,
            float3 worldPointAddition = default,
            float3 worldLegsAddition = default,
            float partWeight = 1f,
            PosePartGeometry? geometry = null,
            bool usesPlacedBase = false,
            float pointShare = 0f,
            float3 fromPoint = default,
            float3? fromPointContribution = null
        )
        {
            IsPosed = true;
            Space = space;
            Point = point;
            LeanDegrees = leanDegrees;
            TwistDegrees = twistDegrees;
            WeaponDirection = weaponDirection;
            WeaponRollDegrees = weaponRollDegrees;
            HeightShare = heightShare;
            HasReachLimit = hasReachLimit;
            KeepsWalkerStance = keepsWalkerStance;
            Motion = motion;
            WorldPointAddition = worldPointAddition;
            WorldLegsAddition = worldLegsAddition;
            PartWeight = partWeight;
            Geometry = geometry ?? PosePartGeometry.Of(motion);
            UsesPlacedBase = usesPlacedBase;
            PointShare = pointShare;
            FromPoint = fromPoint;
            FromPointContribution = fromPointContribution ?? fromPoint * (1f - pointShare);
        }

        public PosePartSample WithPartWeight(float partWeight, bool? usesPlacedBase = null)
        {
            return new PosePartSample(
                Space, Point, LeanDegrees, TwistDegrees, WeaponDirection, WeaponRollDegrees, HeightShare,
                HasReachLimit, KeepsWalkerStance, Motion, WorldPointAddition, WorldLegsAddition, partWeight, Geometry,
                usesPlacedBase ?? UsesPlacedBase, PointShare, FromPoint, FromPointContribution
            );
        }

        public PosePartSample WithLeanDegrees(float degrees)
        {
            if (IsPosed == false)
                return default;

            return new PosePartSample(
                Space, Point, degrees, TwistDegrees, WeaponDirection, WeaponRollDegrees, HeightShare,
                HasReachLimit, KeepsWalkerStance, Motion, WorldPointAddition, WorldLegsAddition, PartWeight, Geometry,
                UsesPlacedBase, PointShare, FromPoint, FromPointContribution
            );
        }
    }
}
