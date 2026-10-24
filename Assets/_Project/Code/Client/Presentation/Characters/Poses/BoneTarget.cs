using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    public readonly struct BoneTarget
    {
        public const float FULL_WEIGHT = 1f;

        private BoneTarget(
            Vector3 position,
            bool hasPosition,
            Quaternion rotation,
            bool hasRotation,
            float weight,
            bool isAddition,
            bool isInBoneAxes = false,
            bool isInParentAxes = false
        )
        {
            Position = position;
            HasPosition = hasPosition;
            Rotation = rotation;
            HasRotation = hasRotation;
            Weight = weight;
            IsAddition = isAddition;
            IsInBoneAxes = isInBoneAxes;
            IsInParentAxes = isInParentAxes;
        }

        public Vector3 Position { get; }

        public bool HasPosition { get; }

        public Quaternion Rotation { get; }

        public bool HasRotation { get; }

        public float Weight { get; }

        public bool IsAddition { get; }

        public bool IsInBoneAxes { get; }

        public bool IsInParentAxes { get; }

        public bool CoversPosition => HasPosition && IsAddition == false && Weight >= FULL_WEIGHT;

        public bool CoversRotation => HasRotation && IsAddition == false && Weight >= FULL_WEIGHT;

        public static BoneTarget Place(Vector3 position, Quaternion rotation, float weight)
        {
            return new BoneTarget(position, true, rotation, true, weight, false);
        }

        public static BoneTarget Move(Vector3 position, float weight)
        {
            return new BoneTarget(position, true, Quaternion.identity, false, weight, false);
        }

        public static BoneTarget Turn(Quaternion rotation, float weight)
        {
            return new BoneTarget(Vector3.zero, false, rotation, true, weight, false);
        }

        public static BoneTarget PlaceInParent(Vector3 position, Quaternion rotation, float weight)
        {
            return new BoneTarget(position, true, rotation, true, weight, false, isInParentAxes: true);
        }

        public static BoneTarget TurnInParent(Quaternion rotation, float weight)
        {
            return new BoneTarget(Vector3.zero, false, rotation, true, weight, false, isInParentAxes: true);
        }

        public static BoneTarget AddInLocalPose(Vector3 offsetInParent, Quaternion turnInBone)
        {
            return new BoneTarget(offsetInParent, true, turnInBone, true, FULL_WEIGHT, true, true, true);
        }

        public static BoneTarget AddTurn(Quaternion turn)
        {
            return new BoneTarget(Vector3.zero, false, turn, true, FULL_WEIGHT, true);
        }

        public static BoneTarget AddTurnInBoneAxes(Quaternion turn)
        {
            return new BoneTarget(Vector3.zero, false, turn, true, FULL_WEIGHT, true, true);
        }
    }
}
