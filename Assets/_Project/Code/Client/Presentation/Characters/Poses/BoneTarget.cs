using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    public readonly struct BoneTarget
    {
        public const float FULL_WEIGHT = 1f;

        public BoneTarget(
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
    }
    }
