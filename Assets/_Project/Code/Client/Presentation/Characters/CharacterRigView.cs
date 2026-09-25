using System;
using System.Collections.Generic;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>
    /// Держатель ссылок на арматуру персонажа: кости по слотам описания и поза покоя,
    /// снятая до того, как кости кто-либо трогал.
    /// </summary>
    /// <remarks>
    /// Логики здесь нет. Кости правит сервис-шагатель (<c>CharacterRigDriver</c>), а вью
    /// существует затем, чтобы он и сборщик нашли нужные трансформы за один вызов, а не
    /// обходили иерархию по именам каждый кадр.
    ///
    /// <b>Раскладку костей держит <see cref="CreatureRigDefinition"/>, а не аватар Unity.</b>
    /// Аватар бывает только у двуногих, и на четвероногом весь этот путь отображения
    /// не работал бы вовсе. Иерархия обходится один раз при сборке, дальше кость берётся
    /// из таблицы по номеру слота.
    ///
    /// <b>Поза покоя снимается в <c>Awake</c>, и это важно.</b> Смещения частей в каталоге
    /// заданы в осях персонажа, а вешаются части на кости, у которых свои оси. Перевод одного
    /// в другое считается по позе покоя — а она доступна только пока ни аниматор, ни шагатель
    /// ещё не тронули кости. Снять её позже — значит однажды пересобрать персонажа во время
    /// движения и получить голову, повёрнутую на случайный угол.
    ///
    /// <b>Объект этого вью — не сам FBX.</b> Вью висит на чистом объекте-обёртке с единичным
    /// поворотом, а FBX лежит внутри: обёртка — это графический объект сглаживания
    /// предсказания, и двигается она отдельно от корня. Систему координат для шагателя надо
    /// брать отсюда, а не с объекта арматуры.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class CharacterRigView : MonoBehaviour
    {
        private readonly Dictionary<Transform, Quaternion> _restLocalRotations = new Dictionary<Transform, Quaternion>();
        private readonly Dictionary<Transform, Vector3> _restLocalPositions = new Dictionary<Transform, Vector3>();

        [Tooltip("Rig this character is built on. Says which bone of the hierarchy fills which slot.")]
        [SerializeField] private CreatureRigDefinition _rig;

        [SerializeField] private Animator _animator;

        private Transform[] _bones = Array.Empty<Transform>();
        private Quaternion[] _restRotations = Array.Empty<Quaternion>();
        private float _torsoRestLength;
        private float _ankleHeight;
        private float _armRestLength;
        private Vector3 _restHipsPosition;
        private Vector3 _restShoulderPosition;

        /// <summary>Описание арматуры: какие у существа кости и какие конечности.</summary>
        public CreatureRigDefinition Definition => _rig;

        /// <summary>Аниматор арматуры. Остался ради отладочного проигрывателя клипа.</summary>
        public Animator Animator => _animator;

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
            BindRig();

            // Аниматор выключен до первого клипа, и это не мелочь. Включённый он пишет позу
            // каждый кадр — и успевает записать нулевой кадр клипа раньше, чем шагатель его
            // выключит. Кости, которых процедурный слой не касается вовсе — позвоночник,
            // плечи, предплечья, — так и остаются в этой позе: замер на живом персонаже
            // до всякого клипа показывал уход от позы покоя на 8-11° в позвоночнике и на 50°
            // в плече. Снаружи это выглядит как перекрученное набок тело.
            if (_animator != null)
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
            RestoreLocalRotation(CreatureBone.Spine, weight);
            RestoreLocalRotation(CreatureBone.Chest, weight);
        }

        /// <summary>Трансформ кости в слоте. Возвращает <c>null</c>, если у этого вида слота нет.</summary>
        public Transform BoneOf(CreatureBone bone)
        {
            return CreatureRigBinder.BoneOf(_bones, bone);
        }

        /// <summary>
        /// Поворот кости относительно этого объекта в позе покоя. Через него смещения
        /// из каталога переводятся из осей персонажа в оси кости.
        /// </summary>
        public Quaternion RestRotationOf(CreatureBone bone)
        {
            int index = (int)bone;

            if (index < 0 || index >= _restRotations.Length)
                return Quaternion.identity;

            return _restRotations[index];
        }

        /// <summary>Находит кости по описанию и снимает позу покоя. Зовётся один раз, из <c>Awake</c>.</summary>
        private void BindRig()
        {
            _bones = CreatureRigBinder.Bind(transform, _rig);
            _restRotations = new Quaternion[_bones.Length];

            for (int index = 0; index < _restRotations.Length; index++)
                _restRotations[index] = Quaternion.identity;

            CaptureRestPose();
        }

        private void RestoreLocalRotation(CreatureBone bone, float weight)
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
            _restLocalRotations.Clear();
            _restLocalPositions.Clear();

            Quaternion inverseRoot = Quaternion.Inverse(transform.rotation);

            for (int index = 0; index < _bones.Length; index++)
            {
                Transform boneTransform = _bones[index];

                if (boneTransform == null)
                    continue;

                _restRotations[index] = inverseRoot * boneTransform.rotation;
                _restLocalRotations[boneTransform] = boneTransform.localRotation;
                _restLocalPositions[boneTransform] = boneTransform.localPosition;
            }

            Transform hips = BoneOf(CreatureBone.Hips);
            Transform upperChest = BoneOf(CreatureBone.UpperChest);

            if (hips == null || upperChest == null)
                return;

            // Длина считается в осях этого объекта, а не в мировых: масштаб корня выводится
            // из высоты формы, и мировая длина уехала бы вместе с ним.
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
