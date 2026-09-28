using System;
using System.Collections.Generic;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Держит ссылки на арматуру: кости по слотам описания и позу покоя, снятую до первого движения.</summary>
    /// <remarks>
    /// Логики нет: кости правит <c>CharacterRigDriver</c>, а вью даёт ему кости по номеру слота без обхода
    /// иерархии. Раскладку держит <see cref="CreatureRigDefinition"/>, а не аватар — аватар бывает только
    /// у двуногих. Поза покоя снимается сразу при привязке: снятая позже, во время движения, повернула бы
    /// части на случайный угол. Вью висит на обёртке-графическом объекте, а не на FBX: оси брать отсюда.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class CharacterRigView : MonoBehaviour
    {
        private const float FULL_WEIGHT = 1f;

        private readonly Dictionary<Transform, Quaternion> _restLocalRotations = new Dictionary<Transform, Quaternion>();

        [Tooltip("Rig this character is built on. Says which bone of the hierarchy fills which slot.")]
        [SerializeField] private CreatureRigDefinition _rig;

        private Transform[] _bones = Array.Empty<Transform>();
        private Quaternion[] _restRotations = Array.Empty<Quaternion>();
        private Vector3[] _restPositions = Array.Empty<Vector3>();
        private float _torsoRestLength;
        private float _ankleHeight;
        private float _armRestLength;
        private Vector3 _restHipsPosition;
        private Vector3 _restShoulderPosition;

        public CreatureRigDefinition Definition => _rig;

        /// <summary>Длина отрезка <c>Hips</c>→<c>UpperChest</c> в позе покоя. По ней тянется торс.</summary>
        public float TorsoRestLength => _torsoRestLength;

        /// <summary>Высота щиколотки над ступнями в позе покоя: шагатель ищет грунт, а ставит кость на высоту стопы выше.</summary>
        public float AnkleHeight => _ankleHeight;

        /// <summary>Таз в позе покоя: присед считается от него, а не от прошлого кадра, иначе копился бы.</summary>
        public Vector3 RestHipsPosition => _restHipsPosition;

        /// <summary>Левый плечевой сустав в позе покоя: кисть подвешена к плечу, а не к корню.</summary>
        public Vector3 RestShoulderPosition => _restShoulderPosition;

        /// <summary>Длина руки от плечевого сустава до кисти в позе покоя.</summary>
        public float ArmRestLength => _armRestLength;

        private void Awake()
        {
            if (_rig != null)
                BindRig();
        }

        /// <summary>Привязывает вью к арматуре, собранной кодом после его создания, — до первого движения костей.</summary>
        /// <remarks>Существам: вью вешается на пустой объект, и в его <c>Awake</c> арматуры внутри ещё нет.</remarks>
        public void Bind(CreatureRigDefinition rig)
        {
            _rig = rig;
            BindRig();
        }

        /// <summary>Возвращает позвоночник и грудь к позе, которую им оставляет цепочка от таза.</summary>
        /// <remarks>
        /// Удар задаёт им абсолютные повороты, и смешивать спад надо от покоя, а не от прошлого кадра:
        /// иначе обе стороны смеси — финальная поза удара, и спина не возвращается.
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

        /// <summary>Поворот кости относительно этого объекта в позе покоя: им смещения каталога переводятся в оси кости.</summary>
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

        /// <summary>Поворачивает кость от её локальной позы покоя вокруг оси, заданной в осях существа.</summary>
        /// <remarks>
        /// Поворот кладётся поверх покоя, а не прошлого кадра, поэтому не копится. Ось переводится в оси
        /// кости её позой покоя: у родителя в покое это ровно поворот вокруг оси существа, а повёрнутый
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

            CaptureRestPose();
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

        private void CaptureRestPose()
        {
            CaptureBoneRests();
            CaptureBodySizes();
        }

        private void CaptureBoneRests()
        {
            _restLocalRotations.Clear();

            Quaternion inverseRoot = Quaternion.Inverse(transform.rotation);

            for (int index = 0; index < _bones.Length; index++)
            {
                Transform boneTransform = _bones[index];

                if (boneTransform == null)
                    continue;

                _restRotations[index] = inverseRoot * boneTransform.rotation;
                _restPositions[index] = transform.InverseTransformPoint(boneTransform.position);
                _restLocalRotations[boneTransform] = boneTransform.localRotation;
            }
        }

        /// <remarks>Длины — в осях этого объекта: масштаб корня выводится из высоты формы, и мировая длина уехала бы с ним.</remarks>
        private void CaptureBodySizes()
        {
            Transform hips = BoneOf(CreatureBone.Hips);
            Transform upperChest = BoneOf(CreatureBone.UpperChest);

            if (hips == null || upperChest == null)
                return;

            Vector3 hipsLocal = transform.InverseTransformPoint(hips.position);
            Vector3 chestLocal = transform.InverseTransformPoint(upperChest.position);
            _torsoRestLength = Vector3.Distance(hipsLocal, chestLocal);

            Transform foot = BoneOf(CreatureBone.LeftFoot);

            if (foot != null)
                _ankleHeight = transform.InverseTransformPoint(foot.position).y;

            _restHipsPosition = hipsLocal;

            Transform shoulder = BoneOf(CreatureBone.LeftUpperArm);
            Transform hand = BoneOf(CreatureBone.LeftHand);

            if (shoulder == null || hand == null)
                return;

            _restShoulderPosition = transform.InverseTransformPoint(shoulder.position);
            _armRestLength = Vector3.Distance(_restShoulderPosition, transform.InverseTransformPoint(hand.position));
        }
    }
}
