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

        public PosePartSample(
            PoseSpace space,
            float3 point,
            float leanDegrees,
            float twistDegrees,
            float3 weaponDirection,
            float weaponRollDegrees,
            float heightShare,
            bool hasReachLimit,
            bool keepsWalkerStance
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
        }
    }
}
