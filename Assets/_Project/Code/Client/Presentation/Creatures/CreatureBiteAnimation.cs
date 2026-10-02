using _Project.Code.Client.Presentation.Combat;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Creatures
{
    /// <summary>Укус существа, посчитанный кодом: выпад тела, шея, голова и пасть по фазам действия.</summary>
    /// <remarks>
    /// Тот же принцип, что у ударов персонажа: поза — отдельный ассет на боевое действие, на него
    /// ссылается запись клиентского каталога отображения, а симуляция про него не знает. Длительности
    /// фаз принадлежат бою; здесь только то, куда тело приходит к концу каждой фазы.
    ///
    /// Замах — подобраться: тело назад, плечи и голова вниз, пасть раскрыта. Активная фаза — бросок
    /// вперёд с захлопнутой пастью. Отход и фиксация возвращают в стойку, иначе следующий укус
    /// начинался бы рывком из чужой позы.
    /// </remarks>
    [CreateAssetMenu(fileName = "CreatureBite", menuName = "CubePG/Combat/Animation/Creature Bite")]
    public sealed class CreatureBiteAnimation : ActionAnimation
    {
        private const float MIN_EASE = 0.25f;
        private const float MAX_EASE = 4f;
        private const float EVEN_EASE = 1f;
        private const float MAX_HOLD_SHARE = 0.9f;

        [Tooltip("Wind up: the creature gathers itself. Body back, shoulders and head down, mouth wide open.")]
        [SerializeField] private CreatureBitePhase _windup = new CreatureBitePhase(
            new CreatureActionPose(
                bodyForward: -0.15f,
                chestPitchDegrees: 12f,
                neckPitchDegrees: -5f,
                headPitchDegrees: -8f,
                jawOpenDegrees: 38f
            ),
            ease: 0.6f
        );

        [Tooltip("Active phase: the throw of the head. The body lunges, the neck reaches forward and the jaws snap shut.")]
        [SerializeField] private CreatureBitePhase _active = new CreatureBitePhase(
            new CreatureActionPose(
                bodyForward: 0.4f,
                chestPitchDegrees: 4f,
                neckPitchDegrees: 25f,
                headPitchDegrees: -20f,
                jawOpenDegrees: 0f
            ),
            ease: 0.5f
        );

        [Tooltip("Recovery: the head comes back part of the way, the mouth slightly open.")]
        [SerializeField] private CreatureBitePhase _recovery = new CreatureBitePhase(
            new CreatureActionPose(
                bodyForward: 0.2f,
                chestPitchDegrees: 2f,
                neckPitchDegrees: 10f,
                headPitchDegrees: -8f,
                jawOpenDegrees: 4f
            ),
            ease: 0.8f
        );

        [Tooltip("Finish: shape of the return to the stance. The stance itself is fixed, so the next bite starts from it.")]
        [SerializeField, Range(MIN_EASE, MAX_EASE)] private float _finishEase = EVEN_EASE;

        [Tooltip("Share of the finish the recovered pose holds before the return to the stance starts.")]
        [SerializeField, Range(0f, MAX_HOLD_SHARE)] private float _finishHoldShare = 0.35f;

        public CreatureBitePhase Windup => _windup;
        public CreatureBitePhase Active => _active;
        public CreatureBitePhase Recovery => _recovery;

        /// <summary>Форма возврата в стойку на фиксации. Сама фиксация всегда кончается стойкой.</summary>
        public float FinishEase => _finishEase < MIN_EASE ? EVEN_EASE : _finishEase;

        public float FinishHoldShare => _finishHoldShare <= 0f ? 0f : Mathf.Min(_finishHoldShare, MAX_HOLD_SHARE);

        /// <summary>Пустой ассет — замах и бросок в стойке — рисовать нечем.</summary>
        public override bool HasMotion
        {
            get
            {
                bool hasPhases = _windup != null && _active != null && _recovery != null;

                return hasPhases && (_windup.To.IsStance == false || _active.To.IsStance == false);
            }
        }

        /// <summary>Собирает укус в памяти — для тестов.</summary>
        public static CreatureBiteAnimation Create(CreatureBitePhase windup, CreatureBitePhase active, CreatureBitePhase recovery)
        {
            CreatureBiteAnimation animation = CreateInstance<CreatureBiteAnimation>();
            animation._windup = windup;
            animation._active = active;
            animation._recovery = recovery;

            return animation;
        }
    }
}
