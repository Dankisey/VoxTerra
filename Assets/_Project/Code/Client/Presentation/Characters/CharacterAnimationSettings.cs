using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Настройки процедурной анимации персонажа, разложенные по четырём частям тела.</summary>
    /// <remarks>
    /// Сам ассет чисел не держит, он называет четыре других: восемьдесят полей в одном списке
    /// были нечитаемы. Точка внедрения при этом одна — код спрашивает нужную часть:
    /// <c>settings.Legs.MaxStepsPerSecond</c>. Причины чисел — в <c>locomotion-debug-log.md</c>.
    /// </remarks>
    [CreateAssetMenu(fileName = "CharacterAnimationSettings", menuName = "CubePG/Characters/Animation/Character Animation")]
    public sealed class CharacterAnimationSettings : ScriptableObject
    {
        [Tooltip("Stance, steps, foot swing, ground search and toe angle.")]
        [SerializeField] private LegAnimationSettings _legs;

        [Tooltip("Hand pose while standing, while running and while airborne.")]
        [SerializeField] private ArmAnimationSettings _arms;

        [Tooltip("Torso sway and lean, head aim, breathing and landing crouch.")]
        [SerializeField] private BodyAnimationSettings _body;

        [Tooltip("Dodge pose, strike release and archer stance.")]
        [SerializeField] private CombatPoseSettings _pose;

        public LegAnimationSettings Legs => _legs;
        public ArmAnimationSettings Arms => _arms;
        public BodyAnimationSettings Body => _body;
        public CombatPoseSettings Pose => _pose;

        /// <summary>Набор со значениями по умолчанию — только для тестов и авторинга.</summary>
        /// <remarks>
        /// В игре пустая ссылка — недоделанный конфиг, а не «возьми умолчания»: подставь их молча,
        /// и человек будет искать, почему инспектор ни на что не влияет.
        /// </remarks>
        public static CharacterAnimationSettings CreateDefault()
        {
            CharacterAnimationSettings settings = CreateInstance<CharacterAnimationSettings>();
            settings._legs = CreateInstance<LegAnimationSettings>();
            settings._arms = CreateInstance<ArmAnimationSettings>();
            settings._body = CreateInstance<BodyAnimationSettings>();
            settings._pose = CreateInstance<CombatPoseSettings>();

            return settings;
        }
    }
}
