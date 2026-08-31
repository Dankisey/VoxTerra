using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>
    /// Держатель ссылок на арматуру персонажа: аниматор, кости вне гуманоидной схемы
    /// и поза покоя, снятая до того, как кости кто-либо трогал.
    /// </summary>
    /// <remarks>
    /// Логики здесь нет. Кости правит сервис-шагатель (<c>CharacterRigDriver</c>, шаг 7
    /// плана 06), а вью существует затем, чтобы он и сборщик нашли нужные трансформы
    /// за один вызов, а не обходили иерархию по именам каждый кадр.
    ///
    /// Гуманоидные кости берутся у <see cref="Animator"/> через <see cref="BoneOf"/>:
    /// раскладку по слотам держит аватар, и дублировать её двумя десятками полей в инспекторе
    /// значило бы завести второй источник истины, который однажды разойдётся с первым.
    ///
    /// <b>Поза покоя снимается в <c>Awake</c>, и это важно.</b> Смещения частей в каталоге
    /// заданы в осях персонажа, а вешаются части на кости, у которых свои оси. Перевод одного
    /// в другое считается по позе покоя — а она доступна только пока ни аниматор, ни шагатель
    /// ещё не тронули кости. Снять её позже — значит однажды пересобрать персонажа во время
    /// движения и получить голову, повёрнутую на случайный угол.
    ///
    /// <b>Объект этого вью — не сам FBX.</b> Blender вешает на корень FBX поворот -90° по X,
    /// и убрать его нельзя: локальные координаты костей заданы относительно него. Поэтому
    /// вью висит на чистом объекте-обёртке с единичным поворотом, а FBX лежит внутри.
    /// Систему координат для шагателя надо брать отсюда, а не с объекта арматуры.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class CharacterRigView : MonoBehaviour
    {
        private readonly Dictionary<HumanBodyBones, Quaternion> _restRotations = new Dictionary<HumanBodyBones, Quaternion>();
        private readonly Dictionary<Transform, Quaternion> _restLocalRotations = new Dictionary<Transform, Quaternion>();
        private readonly Dictionary<Transform, Vector3> _restLocalPositions = new Dictionary<Transform, Vector3>();

        [SerializeField] private Animator _animator;
        [SerializeField] private Transform _weaponSocket;

        private float _torsoRestLength;
        private float _ankleHeight;
        private float _armRestLength;
        private Vector3 _restHipsPosition;
        private Vector3 _restShoulderPosition;

        /// <summary>Аниматор арматуры. Держит аватар, через него же находятся гуманоидные кости.</summary>
        public Animator Animator => _animator;

        /// <summary>Точка крепления оружия — ребёнок правой кисти. Понадобится в вехе M5.</summary>
        public Transform WeaponSocket => _weaponSocket;

        /// <summary>Длина отрезка <c>Hips</c>→<c>UpperChest</c> в позе покоя. По ней тянется торс.</summary>
        public float TorsoRestLength => _torsoRestLength;

        /// <summary>
        /// Высота щиколотки над ступнями в позе покоя, в осях этого объекта.
        /// </summary>
        /// <remarks>
        /// Шагателю она нужна затем, что он ищет грунт, а ставит кость: точка щиколотки лежит
        /// не на грунте, а на высоту стопы выше. Число арт-производное — его задаёт арматура,
        /// а не настройки, — поэтому снимается с позы покоя, а не пишется руками.
        /// </remarks>
        public float AnkleHeight => _ankleHeight;

        /// <summary>Положение таза в позе покоя, в осях этого объекта.</summary>
        /// <remarks>
        /// Вторичное движение опускает таз относительно покоя, а не относительно того, где
        /// он оказался в прошлом кадре: иначе присед накапливался бы и персонаж уезжал
        /// в землю.
        /// </remarks>
        public Vector3 RestHipsPosition => _restHipsPosition;

        /// <summary>Положение левого плечевого сустава в позе покоя, в осях этого объекта.</summary>
        /// <remarks>
        /// Кисть подвешена к плечу, а не к корню персонажа: маятник считается от сустава,
        /// иначе кисть при наклоне и приседе остаётся висеть на месте и заходит в торс.
        /// </remarks>
        public Vector3 RestShoulderPosition => _restShoulderPosition;

        /// <summary>Длина руки от плечевого сустава до кисти в позе покоя.</summary>
        public float ArmRestLength => _armRestLength;

        private void Awake()
        {
            CaptureRestPose();

            // Аниматор выключен до первого клипа, и это не мелочь. Включённый он пишет позу
            // каждый кадр — и успевает записать нулевой кадр клипа раньше, чем шагатель его
            // выключит. Кости, которых процедурный слой не касается вовсе — позвоночник,
            // плечи, предплечья, — так и остаются в этой позе: замер на живом персонаже
            // до всякого клипа показывал уход от позы покоя на 8-11° в позвоночнике и на 50°
            // в плече. Снаружи это выглядит как перекрученное набок тело.
            _animator.enabled = false;
        }

        /// <summary>
        /// Возвращает все кости в позу покоя.
        /// </summary>
        /// <remarks>
        /// Зовётся, когда кончился клип: он владеет и теми костями, которых процедурный слой
        /// не касается, и без возврата персонаж остаётся стоять в последнем кадре клипа.
        /// Пишутся <b>локальные</b> трансформы, а не мировые: поза покоя — это ровно они,
        /// и восстановление получается точным, без накопления ошибки от кадра к кадру.
        /// </remarks>
        public void ResetPose()
        {
            foreach (KeyValuePair<Transform, Quaternion> pair in _restLocalRotations)
                pair.Key.localRotation = pair.Value;

            foreach (KeyValuePair<Transform, Vector3> pair in _restLocalPositions)
                pair.Key.localPosition = pair.Value;
        }

        /// <summary>Возвращает позвоночник и грудь к позе, которую им оставляет цепочка от таза.</summary>
        /// <remarks>
        /// Удар задаёт этим костям абсолютные мировые повороты. Когда его вес падает,
        /// смешивать надо от позы покоя, а не от прошлого кадра удара: иначе обе стороны
        /// интерполяции остаются одной и той же финальной позой и спина не возвращается.
        /// Локальный покой сохраняет наклон и курс таза, потому что кости наследуют их
        /// обычным образом по иерархии.
        /// </remarks>
        public void RestoreTorso(float weight)
        {
            RestoreLocalRotation(HumanBodyBones.Spine, weight);
            RestoreLocalRotation(HumanBodyBones.Chest, weight);
        }

        /// <summary>Трансформ гуманоидной кости. Возвращает <c>null</c>, если слот не размечен в аватаре.</summary>
        public Transform BoneOf(HumanBodyBones bone)
        {
            return _animator.GetBoneTransform(bone);
        }

        /// <summary>
        /// Поворот кости относительно этого объекта в позе покоя. Через него смещения
        /// из каталога переводятся из осей персонажа в оси кости.
        /// </summary>
        public Quaternion RestRotationOf(HumanBodyBones bone)
        {
            if (_restRotations.TryGetValue(bone, out Quaternion rotation))
                return rotation;

            return Quaternion.identity;
        }

        private void RestoreLocalRotation(HumanBodyBones bone, float weight)
        {
            Transform target = BoneOf(bone);

            if (target == null || _restLocalRotations.TryGetValue(target, out Quaternion rest) == false)
                return;

            target.localRotation = weight >= 1f
                ? rest
                : Quaternion.Slerp(target.localRotation, rest, Mathf.Clamp01(weight));
        }

        private void CaptureRestPose()
        {
            _restRotations.Clear();
            _restLocalRotations.Clear();
            _restLocalPositions.Clear();

            Quaternion inverseRoot = Quaternion.Inverse(transform.rotation);

            for (int i = 0; i < (int)HumanBodyBones.LastBone; i++)
            {
                HumanBodyBones bone = (HumanBodyBones)i;
                Transform boneTransform = BoneOf(bone);

                if (boneTransform == null)
                    continue;

                _restRotations[bone] = inverseRoot * boneTransform.rotation;
                _restLocalRotations[boneTransform] = boneTransform.localRotation;
                _restLocalPositions[boneTransform] = boneTransform.localPosition;
            }

            Transform hips = BoneOf(HumanBodyBones.Hips);
            Transform upperChest = BoneOf(HumanBodyBones.UpperChest);

            if (hips == null || upperChest == null)
                return;

            // Длина считается в осях этого объекта, а не в мировых: масштаб корня выводится
            // из высоты формы, и мировая длина уехала бы вместе с ним.
            Vector3 hipsLocal = transform.InverseTransformPoint(hips.position);
            Vector3 chestLocal = transform.InverseTransformPoint(upperChest.position);

            _torsoRestLength = Vector3.Distance(hipsLocal, chestLocal);

            Transform foot = BoneOf(HumanBodyBones.LeftFoot);

            if (foot != null)
                _ankleHeight = transform.InverseTransformPoint(foot.position).y;

            _restHipsPosition = hipsLocal;

            Transform shoulder = BoneOf(HumanBodyBones.LeftUpperArm);
            Transform hand = BoneOf(HumanBodyBones.LeftHand);

            if (shoulder == null || hand == null)
                return;

            _restShoulderPosition = transform.InverseTransformPoint(shoulder.position);
            _armRestLength = Vector3.Distance(_restShoulderPosition, transform.InverseTransformPoint(hand.position));
        }
    }
}
