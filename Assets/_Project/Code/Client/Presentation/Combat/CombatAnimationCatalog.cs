using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Визуальный ответ на анимацию из симуляции. Этот каталог не входит в хэш боевой симуляции.</summary>
    /// <remarks>
    /// Связь с симуляцией — один номер анимации. Боевой каталог знает, что у первого удара катаны
    /// анимация номер 1; что именно показать на этот номер, знает только клиент, и поменять клип
    /// можно не трогая ни одного числа боя.
    /// </remarks>
    [CreateAssetMenu(fileName = "CombatAnimationCatalog", menuName = "CubePG/Combat/Animation Catalog")]
    public sealed class CombatAnimationCatalog : ScriptableObject
    {
        [Tooltip("What to show for every animation of the combat catalog.")]
        [SerializeField] private List<CombatAnimation> _animations = new List<CombatAnimation>();
        [Tooltip("How a landed hit reads on screen: hit stop, camera kick, damage numbers and the flash.")]
        [SerializeField] private CombatFeedbackSettings _feedback = new CombatFeedbackSettings();

        public IReadOnlyList<CombatAnimation> Animations => _animations;
        public CombatFeedbackSettings Feedback
        {
            get
            {
                if (_feedback == null)
                    _feedback = new CombatFeedbackSettings();

                return _feedback;
            }
        }

        /// <summary>Находит запись по ссылке из боевого каталога.</summary>
        /// <remarks>
        /// Ключ здесь всё равно номер: клиентская запись не имеет права ссылаться на данные
        /// симуляции в обратную сторону, а номер обе стороны видят одинаково. Перегрузка
        /// нужна затем, чтобы вызывающий код не разворачивал ссылку в номер сам и не путал
        /// пустую ссылку с номером ноль.
        /// </remarks>
        public bool TryGetAnimation(CombatAnimationDefinition definition, out CombatAnimation animation)
        {
            return TryGetAnimation(CombatDefinition.IdOf(definition), out animation);
        }

        public bool TryGetAnimation(ushort id, out CombatAnimation animation)
        {
            for (int i = 0; i < _animations.Count; i++)
            {
                if (_animations[i].Id != id)
                    continue;

                animation = _animations[i];

                return true;
            }

            animation = null;

            return false;
        }

        /// <summary>Подменяет весь список. Только для авторинга и тестов.</summary>
        public void ApplyAnimationsForAuthoring(IEnumerable<CombatAnimation> animations)
        {
            _animations = animations == null ? new List<CombatAnimation>() : new List<CombatAnimation>(animations);
        }
    }

    /// <summary>Только клиентские длительности и амплитуды обратной связи от попадания.</summary>
    [System.Serializable]
    public sealed class CombatFeedbackSettings
    {
        [Tooltip("How long the attacker freezes on a landed hit, in seconds.")]
        [Min(0f)] [SerializeField] private float _hitStopSeconds = 0.05f;

        [Tooltip("How far the camera of the victim kicks, in degrees.")]
        [Min(0f)] [SerializeField] private float _cameraKickDegrees = 1.75f;

        [Tooltip("How long the camera kick takes to settle, in seconds.")]
        [Min(0f)] [SerializeField] private float _cameraKickSeconds = 0.14f;

        [Tooltip("How long a damage number stays on screen, in seconds.")]
        [Min(0.001f)] [SerializeField] private float _damageNumberLifetimeSeconds = 0.9f;

        [Tooltip("How far a damage number floats up over its life, in meters.")]
        [Min(0f)] [SerializeField] private float _damageNumberRise = 0.45f;

        [Tooltip("How long the body of the victim reacts to a hit, in seconds.")]
        [Min(0.001f)] [SerializeField] private float _reactionSeconds = 0.3f;

        [Tooltip("How far the body of the victim leans away from a hit, in degrees.")]
        [Min(0f)] [SerializeField] private float _reactionLeanDegrees = 9f;

        [Tooltip("Strength of the colour flash on a hit. One is a full flash.")]
        [Range(0f, 1f)] [SerializeField] private float _flashPeak = 1f;

        [Tooltip("Colour the character flashes when hit.")]
        [SerializeField] private Color _flashColor = new Color(1f, 0.05f, 0.02f, 1f);

        public float HitStopSeconds => _hitStopSeconds;
        public float CameraKickDegrees => _cameraKickDegrees;
        public float CameraKickSeconds => _cameraKickSeconds;
        public float DamageNumberLifetimeSeconds => _damageNumberLifetimeSeconds;
        public float DamageNumberRise => _damageNumberRise;
        public float ReactionSeconds => _reactionSeconds;
        public float ReactionLeanDegrees => _reactionLeanDegrees;
        public float FlashPeak => _flashPeak;
        public Color FlashColor => _flashColor;
    }

    /// <summary>Клип, модель и эффект существуют только на клиенте и не могут менять правила боя.</summary>
    /// <remarks>
    /// <b>Клип задаётся именем состояния в контроллере, а не ссылкой на <c>AnimationClip</c>.</b>
    /// Позицию внутри клипа ведём мы сами, а сэмплирует её аниматор — и просят его о позе
    /// через <c>Animator.Play(имя состояния)</c>. Ссылка на сам клип рядом остаётся, но
    /// служит не игре, а проверке: по ней тест сверяет длину клипа с длиной действия
    /// в тиках, а человек в инспекторе видит, о каком клипе речь.
    /// </remarks>
    [System.Serializable]
    public sealed class CombatAnimation
    {
        [Tooltip("Animation from the combat catalog this entry draws.")]
        [SerializeField] private CombatAnimationDefinition _definition;

        [Tooltip("State name in the character animator controller. Leave empty when the pose is computed in code.")]
        [SerializeField] private string _animatorStateName;
        [Tooltip("The clip itself. The game plays it by state name, not by this reference; it is here so a test can check the length and a human can see which clip is meant.")]
        [SerializeField] private AnimationClip _clip;

        /// <remarks>
        /// Движение удара, заданное числами по фазам. Если оно заполнено, клип не нужен вовсе:
        /// кисть и клинок ведёт код. Клип остаётся для того, что удобнее нарисовать целиком —
        /// жестов, эмоций, смерти.
        /// </remarks>
        [Tooltip("Strike movement written as numbers per phase. When it is filled the clip is not needed at all: the hand and the blade are driven by code.")]
        [SerializeField] private StrikeMotionData _motion = new StrikeMotionData();

        /// <remarks>
        /// Движение лука по своим фазам. Отдельным полем, а не тем же <see cref="_motion"/>:
        /// у лука фазы другие (натяжение, удержание, выпуск, отход) и кистей две, а поля
        /// с чужими именами — прямой путь к каталогу, в котором «замах» держит натяжение.
        /// </remarks>
        [Tooltip("Bow movement written as numbers per phase. Separate from the strike movement because the phases differ and the second hand does work of its own.")]
        [SerializeField] private BowMotionData _bowMotion = new BowMotionData();

        [Tooltip("Effect spawned when this animation plays.")]
        [SerializeField] private GameObject _effectPrefab;

        [Tooltip("Sound played when this animation plays.")]
        [SerializeField] private AudioClip _sound;

        [Tooltip("Whether this strike draws the weapon out of its sheath. A property of the strike, not of the weapon: only the first strike of the katana combo draws.")]
        [SerializeField] private bool _drawsFromSheath;

        [Tooltip("Whether the second hand joins the grip on this strike.")]
        [SerializeField] private bool _isTwoHandedGrip;

        [Tooltip("Whether this strike puts the weapon back into its sheath while holding the final pose.")]
        [SerializeField] private bool _sheathesOnFinish;

        public CombatAnimation()
        {
        }

        public CombatAnimation(CombatAnimationDefinition definition, string animatorStateName, AnimationClip clip = null)
        {
            _definition = definition;
            _animatorStateName = animatorStateName;
            _clip = clip;
        }

        public CombatAnimation(CombatAnimationDefinition definition, StrikeMotionData motion)
        {
            _definition = definition;
            _motion = motion;
        }

        public CombatAnimation(CombatAnimationDefinition definition, BowMotionData bowMotion)
        {
            _definition = definition;
            _bowMotion = bowMotion;
        }

        /// <summary>Определение, которое эта запись рисует.</summary>
        public CombatAnimationDefinition Definition => _definition;

        /// <summary>Номер определения. Ключ поиска: сущность знает номер, а не ссылку.</summary>
        public ushort Id => CombatDefinition.IdOf(_definition);

        /// <summary>Имя состояния в контроллере персонажа. Пустое означает «клипа на эту анимацию нет».</summary>
        public string AnimatorStateName => _animatorStateName;

        public AnimationClip Clip => _clip;
        public GameObject EffectPrefab => _effectPrefab;
        public AudioClip Sound => _sound;

        /// <summary>Есть ли у анимации клип, который вообще можно проиграть.</summary>
        public bool HasClip => string.IsNullOrEmpty(_animatorStateName) == false;

        /// <summary>Движение удара, посчитанное кодом. Приоритетнее клипа.</summary>
        public StrikeMotionData Motion => _motion;

        /// <summary>Задано ли у анимации процедурное движение удара.</summary>
        public bool HasMotion => _motion != null && _motion.IsFilled;

        /// <summary>Движение лука, посчитанное кодом.</summary>
        public BowMotionData Bow => _bowMotion;

        /// <summary>Задано ли у анимации процедурное движение лука.</summary>
        public bool HasBowMotion => _bowMotion != null && _bowMotion.IsFilled;

        /// <summary>
        /// Вынимает ли этот удар оружие из ножен.
        /// </summary>
        /// <remarks>
        /// Пока идёт замах такого удара, клинок ещё лежит в ножнах, а кисть держит рукоять;
        /// наружу он выходит в активной фазе. Свойство удара, а не оружия: у катаны из ножен
        /// бьёт только первый удар связки, остальные начинаются уже с обнажённым клинком.
        /// </remarks>
        public bool DrawsFromSheath => _drawsFromSheath;

        /// <summary>
        /// Кладётся ли на этом ударе вторая кисть на рукоять.
        /// </summary>
        /// <remarks>
        /// У катаны первые два удара одноручные — левая кисть в это время остаётся на ножнах, —
        /// и двуручным становится только третий. Раньше вторая кисть приезжала на рукоять
        /// всегда: оружие считалось двуручным целиком, без разбора по ударам.
        /// </remarks>
        public bool IsTwoHandedGrip => _isTwoHandedGrip;

        /// <summary>
        /// Убирает ли этот удар клинок в ножны на своей фиксации.
        /// </summary>
        /// <remarks>
        /// Свойство последнего удара связки: его отход и есть ното — кисть уводит клинок
        /// к бедру, а фиксация держит уже боевую стойку с убранным клинком. Поэтому конец
        /// связки совпадает с её началом, и перезапуск не выглядит рваным.
        ///
        /// Момент переезда модели в ножны отдельным числом не задаётся: он совпадает
        /// с началом фиксации, а довести кисть до ножен обязан отход. Второе число тут
        /// разошлось бы с первым.
        /// </remarks>
        public bool SheathesOnFinish => _sheathesOnFinish;
    }
}
