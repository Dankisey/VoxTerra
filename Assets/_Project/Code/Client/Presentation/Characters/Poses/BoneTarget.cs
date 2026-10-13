using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Цель одной кости в мире или в осях родителя, либо добавка к собранной позе.</summary>
    /// <remarks>
    /// Добавка не заменяет поворот, а прибавляет свой поверх собранного под ней: так корпус отклоняется от удара,
    /// в какой бы позе он ни был.
    /// </remarks>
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

        /// <summary>Единица — кость точно в цели, и нижние слои для неё не спрашиваются.</summary>
        public float Weight { get; }

        public bool IsAddition { get; }

        /// <summary>Добавка задана в осях самой кости, а не мира.</summary>
        public bool IsInBoneAxes { get; }

        /// <summary>Точка и абсолютный поворот заданы в осях родителя; добавка поворота — в осях самой кости.</summary>
        public bool IsInParentAxes { get; }

        /// <summary>Закрывает ли цель точку кости целиком: тогда нижним слоям её точку не задать.</summary>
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

        /// <summary>Сдвиг в осях родителя и поворот в осях кости поверх собранной локальной позы.</summary>
        public static BoneTarget AddInLocalPose(Vector3 offsetInParent, Quaternion turnInBone)
        {
            return new BoneTarget(offsetInParent, true, turnInBone, true, FULL_WEIGHT, true, true, true);
        }

        /// <param name="turn">Мировой поворот, который ляжет перед уже собранным.</param>
        public static BoneTarget AddTurn(Quaternion turn)
        {
            return new BoneTarget(Vector3.zero, false, turn, true, FULL_WEIGHT, true);
        }

        /// <param name="turn">Поворот в осях кости, который ляжет после уже собранного.</param>
        public static BoneTarget AddTurnInBoneAxes(Quaternion turn)
        {
            return new BoneTarget(Vector3.zero, false, turn, true, FULL_WEIGHT, true, true);
        }
    }
}
