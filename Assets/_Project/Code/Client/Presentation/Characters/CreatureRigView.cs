using System;
using System.Collections.Generic;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <remarks>
    /// Поза покоя снимается сразу при привязке: снятая во время движения, она повернула бы части на случайный угол.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class CreatureRigView : MonoBehaviour
    {
        private const float FULL_WEIGHT = 1f;

        private readonly Dictionary<Transform, Quaternion> _restLocalRotations = new Dictionary<Transform, Quaternion>();
        private readonly Dictionary<Transform, Vector3> _restLocalPositions = new Dictionary<Transform, Vector3>();

        [Tooltip("Rig this creature is built on. Says which bone of the hierarchy fills which slot.")]
        [SerializeField] private CreatureRigDefinition _rig;

        private Transform[] _bones = Array.Empty<Transform>();
        private Quaternion[] _restRotations = Array.Empty<Quaternion>();
        private Vector3[] _restPositions = Array.Empty<Vector3>();

        public CreatureRigDefinition Definition => _rig;

        /// <summary>Во сколько раз арматура меньше этого объекта: у гоблина уменьшена сама арматура, а не вью.</summary>
        /// <remarks>Снимается при привязке вместе с покоем: масштаб вью меняется потом по высоте формы, а отношение — нет.</remarks>
        public float ArmatureScale { get; private set; } = 1f;

        private void Awake()
        {
            if (_rig != null)
                BindRig();
        }

        /// <remarks>
        /// Для арматуры, собранной кодом: вью вешается на пустой объект, и в его <c>Awake</c> арматуры внутри ещё нет.
        /// Звать до первого движения костей.
        /// </remarks>
        public void Bind(CreatureRigDefinition rig)
        {
            _rig = rig;
            BindRig();
        }

        /// <remarks>
        /// Смешивать спад удара надо от покоя, а не от прошлого кадра: иначе обе стороны смеси — финальная поза удара,
        /// и спина не возвращается.
        /// </remarks>
        public void RestoreTorso(float weight)
        {
            RestoreLocalRotation(CreatureBone.Spine, weight);
            RestoreLocalRotation(CreatureBone.Chest, weight);
        }

        /// <summary>Трансформ кости в слоте. <c>null</c>, если у этого вида слота нет.</summary>
        public Transform BoneOf(CreatureBone bone)
        {
            return CreatureRigBinder.BoneOf(_bones, bone);
        }

        /// <summary>Поворот кости относительно этого объекта в позе покоя.</summary>
        public Quaternion RestRotationOf(CreatureBone bone)
        {
            int index = (int)bone;
            bool hasSlot = index >= 0 && index < _restRotations.Length;

            return hasSlot ? _restRotations[index] : Quaternion.identity;
        }

        /// <summary>Положение кости в позе покоя в осях этого объекта. У вида без слота — ноль.</summary>
        public Vector3 RestPositionOf(CreatureBone bone)
        {
            int index = (int)bone;
            bool hasSlot = index >= 0 && index < _restPositions.Length;

            return hasSlot ? _restPositions[index] : Vector3.zero;
        }

        /// <summary>Положение кости в позе покоя в осях родителя. У вида без слота — ноль.</summary>
        public Vector3 RestLocalPositionOf(CreatureBone bone)
        {
            Transform target = BoneOf(bone);

            if (target == null || _restLocalPositions.TryGetValue(target, out Vector3 position) == false)
                return Vector3.zero;

            return position;
        }

        /// <summary>Ставит кость в её позу покоя в осях родителя. Кость без слота остаётся как есть.</summary>
        public void PlaceAtLocalRest(CreatureBone bone)
        {
            Transform target = BoneOf(bone);

            if (target == null || _restLocalRotations.TryGetValue(target, out Quaternion rotation) == false)
                return;

            target.SetLocalPositionAndRotation(_restLocalPositions[target], rotation);
        }

        /// <summary>Поворачивает кость от её локальной позы покоя вокруг оси, заданной в осях существа.</summary>
        /// <remarks>
        /// Поворот кладётся поверх покоя, поэтому не копится. Ось переводится в оси кости её позой покоя: повёрнутый
        /// родитель уносит ось с собой — так крыло гнётся в своей плоскости, а не в плоскости тела.
        /// </remarks>
        public void TurnFromRest(CreatureBone bone, Quaternion turnInCreatureAxes)
        {
            Transform target = BoneOf(bone);

            if (target == null || _restLocalRotations.TryGetValue(target, out Quaternion rest) == false)
                return;

            Quaternion boneRest = RestRotationOf(bone);
            Quaternion turnInBoneAxes = Quaternion.Inverse(boneRest) * turnInCreatureAxes * boneRest;

            target.localRotation = rest * turnInBoneAxes;
        }

        private void BindRig()
        {
            _bones = CreatureRigBinder.Bind(transform, _rig);
            _restRotations = new Quaternion[_bones.Length];
            _restPositions = new Vector3[_bones.Length];

            for (int index = 0; index < _restRotations.Length; index++)
                _restRotations[index] = Quaternion.identity;

            CaptureBoneRests();
        }

        private void RestoreLocalRotation(CreatureBone bone, float weight)
        {
            Transform target = BoneOf(bone);

            if (target == null || _restLocalRotations.TryGetValue(target, out Quaternion rest) == false)
                return;

            target.localRotation = weight >= FULL_WEIGHT
                ? rest
                : Quaternion.Slerp(target.localRotation, rest, Mathf.Clamp01(weight));
        }

        private void CaptureBoneRests()
        {
            _restLocalRotations.Clear();
            _restLocalPositions.Clear();

            Transform hips = BoneOf(CreatureBone.Hips);
            ArmatureScale = hips != null ? hips.lossyScale.y / transform.lossyScale.y : 1f;

            Quaternion inverseRoot = Quaternion.Inverse(transform.rotation);

            for (int index = 0; index < _bones.Length; index++)
            {
                Transform boneTransform = _bones[index];

                if (boneTransform == null)
                    continue;

                _restRotations[index] = inverseRoot * boneTransform.rotation;
                _restPositions[index] = transform.InverseTransformPoint(boneTransform.position);
                _restLocalRotations[boneTransform] = boneTransform.localRotation;
                _restLocalPositions[boneTransform] = boneTransform.localPosition;
            }
        }
    }
}
